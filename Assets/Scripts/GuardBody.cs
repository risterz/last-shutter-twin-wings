using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastShutter
{
    // The FBX importer is not needed at runtime. Each TWG2 packet contains a
    // Blender rest mesh, artist-authored normals & UVs, four influences, the
    // skeleton in world bind space and the one sRGB albedo atlas. Meshes are
    // reused between identical selections. Animation is a visual client only:
    // no colliders, gameplay input, controllers, camera or extra network traffic.
    internal sealed class GuardBody
    {
        internal const int JointCount = 17;
        static readonly string[] Names = {
            "hips","spine","chest","neck","head",
            "upperarm.L","forearm.L","hand.L","thigh.L","shin.L","foot.L",
            "upperarm.R","forearm.R","hand.R","thigh.R","shin.R","foot.R"
        };
        static readonly int[] Parents = {-1,0,1,2,3, 2,5,6,0,8,9, 2,11,12,0,14,15};
        static readonly int LensOn = Shader.PropertyToID("_LensOn");

        sealed class Skin
        {
            internal readonly Mesh geometry, leftSleeve;
            internal readonly Vector3 crankAnchor;
            internal readonly bool winding;
            internal readonly Texture2D atlas;
            internal readonly Vector3[] bind = new Vector3[JointCount];
            internal readonly Vector3 lens, aim;

            static Vector3 V(BinaryReader reader) =>
                new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());

            internal Skin(string kind)
            {
                string key = "TwinGuard" + (kind == "female" ? "Female" : "Male");
                var file = Resources.Load<TextAsset>(key);
                if (!file) throw new InvalidDataException("Missing guard data: "+key);
                byte[] bytes = file.bytes;
                using var stream = new MemoryStream(bytes,false);
                using var r = new BinaryReader(stream);
                if (r.ReadUInt32()!=0x32475754) throw new InvalidDataException("Guard format: "+key);
                int count = r.ReadInt32(), faces = r.ReadInt32(), imageBytes = r.ReadInt32();
                const int header = 16 + 24 * (JointCount + 1);
                if (count<100 || count>500000 || faces<100 || faces>300000 ||
                    imageBytes<0 || imageBytes>16777216 ||
                    header+count*40+faces*12+imageBytes!=bytes.Length)
                    throw new InvalidDataException("Corrupt guard file: "+key);

                var poses = new Matrix4x4[JointCount];
                for (int n=0;n<JointCount;++n)
                {
                    bind[n]=V(r);
                    V(r); // Tail retained in the source skeleton for diagnostics.
                    poses[n]=Matrix4x4.Translate(-bind[n]);
                }
                lens=V(r); aim=(V(r)-lens).normalized;
                if (aim.sqrMagnitude<.98f || bind[11].x<=bind[5].x)
                    throw new InvalidDataException("Invalid guard orientation: "+key);

                var vertices = new Vector3[count];
                var normals = new Vector3[count];
                var uv = new Vector2[count];
                var surface = new List<Vector4>(count);
                var color = new Color32[count];
                var weights = new BoneWeight[count];
                for (int i=0;i<count;++i)
                {
                    vertices[i]=V(r);
                    normals[i]=new Vector3(r.ReadInt16(),r.ReadInt16(),r.ReadInt16())*(1f/32767f);
                    uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    color[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255);
                    int tag=r.ReadByte();
                    surface.Add(new Vector4(r.ReadByte()/255f,r.ReadByte()/255f,
                        (tag & 128)!=0 ? 1f : 0f, tag & 127));
                    var w=new BoneWeight {
                        boneIndex0=r.ReadByte(), boneIndex1=r.ReadByte(),
                        boneIndex2=r.ReadByte(), boneIndex3=r.ReadByte(),
                        weight0=r.ReadByte()/255f, weight1=r.ReadByte()/255f,
                        weight2=r.ReadByte()/255f, weight3=r.ReadByte()/255f
                    };
                    if (w.boneIndex0>=JointCount || w.boneIndex1>=JointCount ||
                        w.boneIndex2>=JointCount || w.boneIndex3>=JointCount ||
                        Mathf.Abs(w.weight0+w.weight1+w.weight2+w.weight3-1f)>.0001f)
                        throw new InvalidDataException("Invalid guard skin: "+key);
                    weights[i]=w;
                }
                var triangles = new int[faces*3];
                Buffer.BlockCopy(bytes,(int)stream.Position,triangles,0,triangles.Length*4);
                stream.Position+=triangles.Length*4;
                if (imageBytes>0)
                {
                    atlas = new Texture2D(2,2,TextureFormat.RGBA32,true,false)
                    {
                        name=key+" Atlas", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Trilinear,
                        anisoLevel=2
                    };
                    // LoadImage changes dimensions and imports pixels into a
                    // colour texture, then releases the CPU copy on success.
                    if (!atlas.LoadImage(r.ReadBytes(imageBytes),true))
                        throw new InvalidDataException("Guard atlas decode: "+key);
                }
                else atlas=Texture2D.whiteTexture;
                geometry=new Mesh {name="TwinGuard "+kind,
                    indexFormat=count>65535 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                    vertices=vertices,normals=normals,uv=uv,colors32=color,
                    bindposes=poses,boneWeights=weights,triangles=triangles};
                geometry.SetUVs(1,surface);
                winding=WinchGrip.Read(kind,count,weights,out crankAnchor,out var delta,out var normalsDelta);
                if (winding)
                {
                    geometry.AddBlendShapeFrame(WinchGrip.BlendName,100f,delta,normalsDelta,null);
                    leftSleeve=LeftSleeve(vertices,normals,uv,surface,color,weights,poses,triangles,delta,normalsDelta);
                }
                geometry.RecalculateBounds();
                geometry.UploadMeshData(true);
            }
            static Mesh LeftSleeve(Vector3[] v,Vector3[] n,Vector2[] uv,List<Vector4> surface,
                Color32[] rgb,BoneWeight[] w,Matrix4x4[] bindPose,int[] t,Vector3[] d,Vector3[] dn)
            {
                // Geometry only, not a second guard. One reusable compact
                // sleeve/hand batch is shown to the winding user's camera.
                // Layers on the ordinary guard and the v8 torch stay unchanged.
                var map=new int[v.Length];
                for(int i=0;i<map.Length;++i)map[i]=-1;
                var av=new List<Vector3>(2000);
                var an=new List<Vector3>(2000);
                var au=new List<Vector2>(2000);
                var ash=new List<Vector4>(2000);
                var ac=new List<Color32>(2000);
                var aw=new List<BoneWeight>(2000);
                var ap=new List<Vector3>(2000);
                var amd=new List<Vector3>(2000);
                var ai=new List<int>(4200);
                for(int i=0;i<t.Length;i+=3)
                {
                    if(WinchGrip.Left(w[t[i]])<.33f ||
                       WinchGrip.Left(w[t[i+1]])<.33f ||
                       WinchGrip.Left(w[t[i+2]])<.33f) continue;
                    for(int j=0;j<3;++j)
                    {
                        int k=t[i+j];
                        if(map[k]<0)
                        {
                            map[k]=av.Count;
                            av.Add(v[k]); an.Add(n[k]); au.Add(uv[k]); ash.Add(surface[k]);
                            ac.Add(rgb[k]); aw.Add(w[k]); ap.Add(d[k]); amd.Add(dn[k]);
                        }
                        ai.Add(map[k]);
                    }
                }
                if(av.Count<400 || av.Count>14000 || ai.Count<1200)
                    throw new InvalidDataException("Invalid original left sleeve subset");
                var m=new Mesh {name="B1 / Winding sleeve",bindposes=bindPose};
                m.SetVertices(av);
                m.boneWeights=aw.ToArray();
                m.SetNormals(an);
                m.SetUVs(0,au);
                m.SetUVs(1,ash);
                m.SetColors(ac);
                m.SetTriangles(ai,0);
                m.AddBlendShapeFrame(WinchGrip.BlendName,100f,ap.ToArray(),amd.ToArray(),null);
                m.RecalculateBounds();
                m.UploadMeshData(true);
                return m;
            }
        }

        static readonly Skin[] Cache = new Skin[2];
        readonly Skin skin;
        readonly Quaternion gripToDown, sourceLeftHand;
        readonly SkinnedMeshRenderer surfaceRenderer, windingSleeve;
        Vector3 crankCenter, crankAxis, lastCrankShoulder, lastCrankAxis;
        int crankFrame=-1;
        float crankAmount;
        bool crankEngaged, crankTracking;
        WinchGrip.Fit lastCrank;
        readonly Transform root;
        readonly Transform[] joints=new Transform[JointCount];
        readonly Material fabric;
        readonly Quaternion[] align=new Quaternion[JointCount];
        readonly Vector3[] axis=new Vector3[JointCount];
        Vector3 gait = Vector3.forward;
        float hurt, aimWeight;
        bool lit;
        internal Transform LeftFoot => joints[10];
        internal Transform RightFoot => joints[16];
        internal Transform Hand => joints[13];
        internal Vector3 LensOffset => skin.lens-skin.bind[13];
        internal Quaternion BeamAxis => Quaternion.LookRotation(skin.aim,Vector3.forward);

        internal GuardBody(Transform parent,int layer,string character,bool host,Material material)
        {
            root=parent;
            fabric=material;
            int choice=character=="female" ? 1 : 0;
            var loaded=Cache[choice];
            if (loaded==null || !loaded.geometry || !loaded.atlas)
                Cache[choice]=loaded=new Skin(choice==0 ? "male" : "female");
            skin=loaded;
            gripToDown=Quaternion.FromToRotation(skin.aim,Vector3.down);
            for (int n=0;n<JointCount;++n)
            {
                int p=Parents[n];
                var t=new GameObject(Names[n]) {layer=layer}.transform;
                t.SetParent(p<0 ? root : joints[p],false);
                t.localPosition=skin.bind[n]-(p<0 ? Vector3.zero : skin.bind[p]);
                joints[n]=t;
                if (p>=0)
                {
                    axis[p]=t.localPosition;
                    // Align the A-pose segment to point vertically down
                    // without rolling the sleeve around its own axis.
                    align[p]=Quaternion.FromToRotation(t.localPosition,Vector3.down);
                }
            }
            var surface = new GameObject(skin.geometry.name) {layer=layer};
            surface.transform.SetParent(root,false);
            var renderer=surface.AddComponent<SkinnedMeshRenderer>();
            surfaceRenderer=renderer;
            sourceLeftHand=Quaternion.LookRotation(axis[6],Vector3.forward);
            renderer.rootBone=root;
            renderer.bones=joints;
            renderer.sharedMesh=skin.geometry;
            renderer.localBounds=new Bounds(new Vector3(0,1,.06f),new Vector3(1.9f,2.2f,2.25f));
            renderer.quality=SkinQuality.Bone4;
            renderer.updateWhenOffscreen=false;
            renderer.skinnedMotionVectors=false;
            renderer.shadowCastingMode=ShadowCastingMode.On;
            renderer.receiveShadows=true;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            fabric.SetTexture("_MainTex",skin.atlas);
            fabric.SetColor("_RoleColor",host ? (Color)new Color32(255,207,41,255) : new Color32(38,204,230,255));
            fabric.SetFloat("_GuardNumber",host ? 1 : 2);
            fabric.SetFloat(LensOn,0f);
            renderer.sharedMaterial=fabric;
            if (layer==30 && skin.leftSleeve)
            {
                var arm=new GameObject("First person / free left arm") {layer=2};
                arm.transform.SetParent(root,false);
                windingSleeve=arm.AddComponent<SkinnedMeshRenderer>();
                windingSleeve.rootBone=root;
                windingSleeve.bones=joints;
                windingSleeve.sharedMesh=skin.leftSleeve;
                windingSleeve.sharedMaterial=fabric;
                windingSleeve.localBounds=renderer.localBounds;
                windingSleeve.quality=SkinQuality.Bone4;
                windingSleeve.skinnedMotionVectors=false;
                windingSleeve.shadowCastingMode=ShadowCastingMode.Off;
                windingSleeve.receiveShadows=true;
                windingSleeve.lightProbeUsage=LightProbeUsage.Off;
                windingSleeve.reflectionProbeUsage=ReflectionProbeUsage.Off;
                windingSleeve.enabled=false;
            }
            Pose(0f,0f,false,false,false,0f,Vector3.zero,0f);
        }

        internal void SetCrankGrip(bool active,Vector3 center,Vector3 axis,Vector3 tangent)
        {
            // A display hook only. A stale frame (pause, map, cutscene, link
            // recovery, rematch, or player leaving E) cannot leave a live grip.
            crankFrame=active?Time.frameCount:-1;
            crankCenter=center;
            crankAxis=axis;
            // Tangent describes wheel travel, NOT roll on its independent
            // sleeve. The short companion parameter intentionally does not
            // drive bones: sleeve centre and axle suffice for a power grip.
        }

        internal void ClearCrank()
        {
            if (crankAmount<=0f && crankFrame<0) return;
            crankFrame=-1;
            crankAmount=0f;
            crankEngaged=false;
            crankTracking=false;
            if (skin.winding) surfaceRenderer.SetBlendShapeWeight(0,0f);
            if (windingSleeve) windingSleeve.enabled=false;
        }

        internal bool CrankPresentation(out float blend,out Vector3 wrist,
                                         out Vector3 heldCenter,out Vector3 heldAxis)
        {
            blend=crankAmount;
            wrist=joints[7].position;
            heldCenter=joints[7].TransformPoint(skin.crankAnchor);
            heldAxis=joints[7].TransformDirection(Vector3.forward);
            return crankEngaged;
        }

        void WindLeftArm(float dt,bool downed)
        {
            if (!skin.winding) return;
            if (downed) { ClearCrank(); return; }
            var relaxedShoulder=joints[5].position;
            WinchGrip.Fit candidate=default;
            bool fresh=crankFrame==Time.frameCount && dt>0f;
            var shoulder=fresh?WinchGrip.ShoulderAt(relaxedShoulder,crankCenter,crankAxis):relaxedShoulder;
            // Only the tilt continuity budget may catch up on a slow rendered
            // frame. Never extend the fresh-pose gate or accelerate release.
            float solveDt=Mathf.Clamp(Time.unscaledDeltaTime,dt,.16f);
            bool reaches=fresh && WinchGrip.Solve(shoulder,root.position,root.right,root.forward,
                    crankCenter,crankAxis,sourceLeftHand,skin.crankAnchor,
                    axis[5].magnitude,axis[6].magnitude,crankTracking,lastCrank.tilt,solveDt,
                    out candidate,lastCrank.elbow);
            if(reaches)
            {
                lastCrank=candidate;
                lastCrankShoulder=shoulder;
                lastCrankAxis=crankAxis.normalized;
                crankTracking=true;
            }
            crankEngaged=reaches;
            if(!reaches && (relaxedShoulder-lastCrankShoulder).sqrMagnitude>.17f && crankAmount>0f)
            {
                ClearCrank();
                return;
            }
            float normalBefore=crankAmount;
            crankAmount=Mathf.MoveTowards(crankAmount,reaches?1f:0f,dt*(reaches?5.56f:4.55f));
            if(crankAmount<=0f)
            {
                crankTracking=false;
                if(normalBefore>0f)
                {
                    surfaceRenderer.SetBlendShapeWeight(0,0f);
                    if (windingSleeve) windingSleeve.enabled=false;
                }
                return;
            }

            // The pivot path is solved in world metres, not by waving the
            // forearm through the rim. At full engagement use the direct fit.
            Quaternion baseShoulder=joints[5].rotation,baseElbow=joints[6].rotation,baseHand=joints[7].rotation;
            Quaternion hand=lastCrank.hand, upperReference=root.rotation,lowerReference=hand;
            Vector3 setShoulder=lastCrankShoulder,elbow=lastCrank.elbow,wrist=lastCrank.wrist;
            if (crankAmount<1f)
            {
                WinchGrip.Transfer(crankAmount,lastCrankAxis,relaxedShoulder,joints[6].position,
                    joints[7].position,baseHand,lastCrankShoulder,lastCrank,axis[5].magnitude,axis[6].magnitude,
                    out var reach,out hand,out setShoulder,out elbow,out wrist);
                upperReference=Quaternion.Slerp(baseShoulder,root.rotation,reach);
                lowerReference=Quaternion.Slerp(baseElbow,hand,reach);
            }
            joints[5].position=setShoulder;
            joints[5].rotation=Quaternion.FromToRotation(upperReference*axis[5],elbow-setShoulder)*upperReference;
            joints[6].rotation=Quaternion.FromToRotation(lowerReference*axis[6],wrist-elbow)*lowerReference;
            joints[7].rotation=hand;
            float close=Mathf.SmoothStep(0f,100f,Mathf.InverseLerp(.06f,.46f,crankAmount));
            surfaceRenderer.SetBlendShapeWeight(0,close);
            if (windingSleeve)
            {
                windingSleeve.SetBlendShapeWeight(0,close);
                windingSleeve.enabled=true;
            }
        }

        // Solve both legs analytically. The planted foot travels backwards
        // exactly as the actor root advances; the other clears the floor and
        // swings forward. Turning, strafing and walking backwards use the
        // observed movement vector rather than turning the head to match it.
        internal static float StepSpan(bool running) => running ? 1.03f : .76f;

        void Leg(int j,float phase,float reach,float support,float lift,float motion,float kneeBend,
                 Quaternion rootRotation,Vector3 travel)
        {
            // Each complete cycle covers two footstep spans. During contact
            // the sole moves back by exactly the root's forward displacement.
            // Match that tangent on both ends of the airborne Hermite swing.
            float u=Mathf.Repeat(phase/(Mathf.PI*2f)-.25f+.5f*support,1f);
            bool planted=u<support;
            float t=planted ? u/support : (u-support)/(1f-support);
            float step=planted ? .5f-t : Mathf.SmoothStep(0f,1f,t)-.5f
                       - (1f-support)/support*t*(1f-t)*(1f-2f*t);
            float clearance=planted ? 0 : Mathf.Sin(t*Mathf.PI);
            var ankle=skin.bind[j+2]+travel*(step*reach*motion)
                +Vector3.up*(clearance*lift*motion)
                +Vector3.forward*((j==8 ? .105f : -.10f)*hurt);
            var hip=root.InverseTransformPoint(joints[j].position);
            Vector3 delta=ankle-hip;
            float a=axis[j].magnitude,b=axis[j+1].magnitude;
            float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.001f,a+b-.0001f);
            Vector3 down=delta.normalized;
            Vector3 pole=Vector3.forward+Vector3.right*(j==8 ? -.11f : .11f);
            Vector3 forward=Vector3.ProjectOnPlane(pole,down).normalized;
            float along=(a*a-b*b+distance*distance)/(2f*distance);
            Vector3 knee=down*along+forward*Mathf.Sqrt(Mathf.Max(0f,a*a-along*along));
            joints[j].rotation=rootRotation*Quaternion.FromToRotation(axis[j],knee);
            joints[j+1].rotation=rootRotation*Quaternion.FromToRotation(axis[j+1],down*distance-knee);
            float toe=clearance*(.5f-t)*kneeBend*motion;
            joints[j+2].rotation=rootRotation*Quaternion.Euler(toe,0,0);
        }

        // The glove, its grip and the lens are one rigid hand-space assembly.
        // Solve the arm by angles in the guard's pitch plane: shoulder flexion
        // lifts the elbow, and lateral abduction clears the hip on a low carry.
        // Both segments keep their real lengths; no elbow flip at full reach.
        // Pitch is already interpolated by RemoteGuardAvatar's playback cursor.
        static void TorchArmAngles(float pitch, float pump, float raise, float hurt, float kneeOut,
                                   out float upper, out float spread, out float point,
                                   out float flex, out float inward, out float roll)
        {
            float p = Mathf.Clamp(pitch, -78f, 78f);
            float low = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(12f, 68f, p));
            // Lift the humerus progressively on an upward look. At the bottom
            // of the arc, stop the elbow beside the hip, not behind the torso.
            float aimUpper = -16f + p * (.60f - .004f * p);
            upper = Mathf.Lerp(Mathf.Lerp(5f - .42f * pump, aimUpper, raise), -19f, hurt);
            spread = Mathf.Lerp(Mathf.Lerp(29f, Mathf.Lerp(16f, 29f, low), raise), 30f, hurt);
            point = Mathf.Lerp(Mathf.Lerp(77f - .47f * pump, p, raise), 62f, hurt);
            // The hand's middle knuckles project along the new glove's -Y
            // bind direction. Keep the forearm within ten degrees of it and
            // use the SAME pronation on sleeve and hand, rather than twisting
            // a cuff around an independently animated wrist.
            flex = Mathf.Lerp(Mathf.Lerp(-3f, Mathf.Lerp(6f, -5f, low), raise), -4f, hurt);
            inward = Mathf.Lerp(Mathf.Lerp(-1f, Mathf.Lerp(-7f, -1f, low), raise), 1f, hurt);
            roll = Mathf.Lerp(Mathf.Lerp(-4f, Mathf.Lerp(4f, -2f, low), raise), -4f, hurt);

            // Only ease the arm further out on low carries, following the
            // knee so a sidestep cannot pull the light through a cargo pocket.
            float outer = Mathf.InverseLerp(.015f, .225f, kneeOut);
            float clearance = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 64f, point)) * (1f - hurt);
            spread += (2.5f + 18f * outer) * clearance;
            inward += (3.5f + 5.5f * outer) * clearance;
        }

        internal void Pose(float phase,float motion,bool running,bool downed,bool torch,float pitch,Vector3 step,float dt)
        {
            hurt=Mathf.MoveTowards(hurt,downed?1f:0f,dt*4.8f);
            // The longer low-to-overhead arc needs more draw time than a
            // small adjustment. Reversing the toggle is continuous.
            float drawSeconds = .24f + .00145f * Mathf.Clamp(-pitch, 0f, 78f);
            aimWeight=Mathf.MoveTowards(aimWeight,torch?1f:0f,dt/drawSeconds);
            if (torch!=lit)
            {
                lit=torch;
                fabric.SetFloat(LensOn,lit ? 1f : 0f);
            }
            if (step.x*step.x+step.z*step.z>.000001f)
                gait=Vector3.Lerp(gait,root.InverseTransformDirection(new Vector3(step.x,0,step.z)).normalized,
                                1f-Mathf.Exp(-17f*dt));
            Quaternion basis=root.rotation;
            float swing=Mathf.Cos(phase)*motion, sway=Mathf.Sin(phase)*motion;
            float breath=Mathf.Sin(Time.time*2.65f);
            float lean=Mathf.Lerp((running ? 9f : 3f)*motion,34f,hurt);
            float duck=hurt*(skin.bind[0].y*.39f);
            // Two small vertical oscillations per complete cycle; the pelvis
            // drops around toe-off and contact to keep the soles on the tiles.
            float bob = motion*((running ? .093f : .057f)*swing*swing+.034f);
            joints[0].localPosition=skin.bind[0]+new Vector3(-sway*.026f,-duck-bob,-hurt*.08f);
            joints[0].localRotation=Quaternion.Euler(0,swing*(running?10f:6f),-sway*2f);
            joints[1].localRotation=Quaternion.Euler(lean*.55f,-swing*5f,0);
            joints[2].localRotation=Quaternion.Euler(lean*.45f+breath*.65f,-swing*6f,sway*1.1f);
            float nod=Mathf.Lerp(Mathf.Clamp(pitch,-64f,68f)*.69f-lean*.72f,21f,hurt);
            joints[3].localRotation=Quaternion.Euler(nod*.35f,0,0);
            joints[4].localRotation=Quaternion.Euler(nod*.65f-breath*.34f,swing*2f,0);

            // Derive the safe contact window from the actual hip height. No
            // change to the player controller or the sound cue cadence.
            float reach=(running ? .748f : .65f)*Mathf.Sqrt(skin.bind[8].y/.945f);
            float support=reach/(2f*StepSpan(running));
            Leg(8,phase,reach,support,running ? .145f : .094f,motion,55f,basis,gait);
            Leg(14,phase+Mathf.PI,reach,support,running ? .145f : .094f,motion,55f,basis,gait);

            // Arm swing is opposite the lead leg. The torch wrist rotates
            // about its anatomical joint; the light socket is on the glass.
            float pump = swing*(running ? 33f : 21f)*gait.z;
            float left=Mathf.Lerp(pump-3f,-38f,hurt);
            if (skin.winding) joints[5].localPosition=skin.bind[5]-skin.bind[Parents[5]];
            joints[5].rotation=basis*Quaternion.Euler(left,0,-9f)*align[5];
            joints[6].rotation=basis*Quaternion.Euler(left-Mathf.Lerp(15f,62f,running ? motion : 0f),0,-3f)*align[6];
            joints[7].rotation=basis*Quaternion.Euler(left-16f-(running ? 42f*motion : 0f),0,-5f)*align[6];
            float raised = aimWeight * aimWeight * (3f - 2f * aimWeight);
            float kneeOut = Vector3.Dot(joints[15].position - joints[14].position, root.right);
            TorchArmAngles(pitch, pump, raised, hurt, kneeOut, out float upper, out float spread,
                           out float point, out float flex, out float inward, out float roll);
            Quaternion twist = Quaternion.AngleAxis(roll, Vector3.down);
            joints[11].rotation = basis * Quaternion.Euler(upper, 0f, spread) * align[11];
            joints[12].rotation = basis * Quaternion.Euler(point - 90f + flex, 0f, inward) * twist * align[12];
            joints[13].rotation = basis * Quaternion.AngleAxis(point - 90f, Vector3.right) * twist * gripToDown;
            WindLeftArm(dt,downed);
        }
    }
}
