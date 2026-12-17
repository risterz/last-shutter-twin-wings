// Last Shutter / a visual power grip on the B1 crank's freely spinning sleeve.
// Uses actual guard bind-lengths. This code never reads controls or writes
// game progression, proximity, position, time, camera or network state.
using System;
using System.IO;
using UnityEngine;

namespace LastShutter
{
    internal static class WinchGrip
    {
        const uint Magic = 0x32475243; // CRG2
        internal const string BlendName = "B1 / power grip";

        internal static bool Read(string kind, int count, BoneWeight[] weights,
            out Vector3 reach, out Vector3[] vertex, out Vector3[] normal)
        {
            reach = Vector3.zero;
            vertex = normal = null;
            var x = Resources.Load<TextAsset>("WinchGrip" + (kind == "female" ? "Female" : "Male"));
            // Compatibility with an older source opened without this visual pack.
            if (!x) return false;
            byte[] bytes=x.bytes;
            if (bytes.Length < 56) return false;
            using var stream=new MemoryStream(bytes,false);
            using var r=new BinaryReader(stream);
            if (r.ReadUInt32()!=Magic || r.ReadInt32()!=count) return false;
            int n=r.ReadInt32();
            if (n<120 || n>4096 || 56 + 16*n != bytes.Length) return false;
            reach = new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            float magnitude = reach.sqrMagnitude;
            if (!(magnitude > .0025f && magnitude < .018f)) return false;
            stream.Position=56; // Source SHA-256 is checked once by the editor gate.
            var dv=new Vector3[count];
            var dn=new Vector3[count];
            int last=-1;
            for (int j=0;j<n;++j)
            {
                int v=r.ReadInt32();
                if (v<=last || v>=count || Left(weights[v]) < .96f) return false;
                last=v;
                Vector3 at=Offset(r,.0001f);
                Vector3 ne=Offset(r,1f/16000f);
                if (at.sqrMagnitude > .025f || ne.sqrMagnitude > 4.34f) return false;
                dv[v]=at;
                dn[v]=ne;
            }
            vertex=dv;
            normal=dn;
            return true;
        }

        static Vector3 Offset(BinaryReader r,float m) =>
            new Vector3(r.ReadInt16()*m,r.ReadInt16()*m,r.ReadInt16()*m);
        internal static float Left(BoneWeight b) =>
            Portion(b.boneIndex0,b.weight0) + Portion(b.boneIndex1,b.weight1) +
            Portion(b.boneIndex2,b.weight2) + Portion(b.boneIndex3,b.weight3);
        static float Portion(int j,float w) => j>=5 && j<=7?w:0f;

        internal struct Fit
        {
            internal Quaternion hand;
            internal Vector3 wrist, elbow;
            internal float tilt, error, score;
        }

        struct Request
        {
            internal Vector3 center, axle, down, shoulder, grip, feet, front, right, previousElbow;
            internal Quaternion fromHand;
            internal float upper, lower, before, maxChange, prefer;
            internal bool continuing, trackElbow;
        }

        internal static Vector3 ShoulderAt(Vector3 bindShoulder,Vector3 sleeve,Vector3 axle)
        {
            // Small unilateral scapular motion follows a real shoulder girdle.
            // Follow a little of the orbit without moving head, feet or torch.
            Vector3 orbitPlane=Vector3.ProjectOnPlane(sleeve-bindShoulder,axle);
            // Retract the free shoulder when the sleeve passes right in front
            // of its blended shoulder seam, like pulling it back from a knob.
            float retract=.042f*(1f-Mathf.SmoothStep(0f,1f,
                Mathf.InverseLerp(.047f,.157f,orbitPlane.magnitude)));
            // On the outside arc let the clavicle follow up to 16 mm farther
            // along the wheel plane. The live player stands 25 mm above the
            // nominal deck; keep both bind lengths and the wrist limit exact.
            float follow=Mathf.SmoothStep(0f,.016f,Mathf.InverseLerp(.39f,.52f,orbitPlane.magnitude));
            Vector3 extension=orbitPlane.normalized*follow;
            float lift=Mathf.Clamp(orbitPlane.y*.18f,-.045f,.045f);
            orbitPlane.y=0f;
            if(orbitPlane.sqrMagnitude>.0378f)
                orbitPlane=orbitPlane.normalized*.194444f;
            return bindShoulder+extension+orbitPlane*.18f+Vector3.up*lift+axle.normalized*retract;
        }

        internal static bool Solve(Vector3 shoulder, Vector3 feet, Vector3 right, Vector3 front,
            Vector3 inside, Vector3 axisToward, Quaternion bindHand, Vector3 grip,
            float upper, float lower, bool continuing, float before, float dt, out Fit fit, Vector3 previousElbow=default)
        {
            fit=default;
            // No reaching through a monitor, wall or the operator's back.
            if (axisToward.sqrMagnitude < .93f || Vector3.Dot(front,-axisToward)<.34f ||
                (feet-inside).y>.12f || feet.y+2f<inside.y ||
                Vector3.Dot(feet-inside,axisToward)<.085f ||
                (inside-shoulder).sqrMagnitude>(upper+lower+.145f)*(upper+lower+.145f)) return false;
            Vector3 axis=axisToward.normalized;
            var zero=Vector3.ProjectOnPlane(Vector3.down,axis).normalized;
            if (zero.sqrMagnitude<.99f) return false;
            var h=new Request {
                center=inside, axle=axis, down=zero, shoulder=shoulder, grip=grip,
                feet=feet, front=front, right=right, fromHand=Quaternion.Inverse(bindHand),
                upper=upper, lower=lower, before=before, continuing=continuing,
                maxChange=Mathf.Max(7.7f,dt*430f), previousElbow=previousElbow,
                trackElbow=continuing && (previousElbow-shoulder).sqrMagnitude<.1764f,
                // Independent of the wheel or spin tangent. A side-facing
                // palm favours a low elbow instead of raising it to the face.
                prefer=-124f
            };
            Fit best=default;
            best.score=float.PositiveInfinity;
            // The axial position is fixed by the free-running sleeve. No
            // continuous rotation of the wrist with the wheel annulus.
            for (int tilt=-156;tilt<=156;tilt+=12)
                Grade(ref h,tilt,ref best);
            if (continuing)
            {
                Grade(ref h,before,ref best);
                Grade(ref h,before-h.maxChange*.9f,ref best);
                Grade(ref h,before+h.maxChange*.9f,ref best);
            }
            if (float.IsInfinity(best.score)) return false;
            float seed=best.tilt;
            for(int k=-5;k<=5;++k)
                if(k!=0) Grade(ref h,seed+k*1.8f,ref best);
            fit=best;
            return true;
        }

        // Pull the closed grasp forward off the free sleeve before we turn
        // the wrist or open the fingers. Interpolating three angles directly
        // from the rest pose can swing the forearm through the rotating rim.
        internal static void Transfer(float blend,Vector3 axle,
            Vector3 restShoulder,Vector3 restElbow,Vector3 restWrist,
            Quaternion restHand,Vector3 targetShoulder,Fit target,
            float upper,float lower,out float approaching,
            out Quaternion hand,out Vector3 shoulder,out Vector3 elbow,out Vector3 wrist)
        {
            approaching=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.50f,blend));
            float seating=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.50f,1f,blend));
            float howFar=.155f*(1f-seating);
            shoulder=Vector3.Lerp(restShoulder,targetShoulder+axle*(.018f*(1f-seating)),approaching);
            wrist=Vector3.Lerp(restWrist,target.wrist+axle*howFar,approaching);
            hand=Quaternion.Slerp(restHand,target.hand,approaching);
            // While raising/lowering the free hand, guide the elbow to the
            // aisle side before letting it settle toward the contact line.
            float keepClear=.24f*Mathf.Sin(Mathf.PI*approaching)*(1f-seating);
            Vector3 desired=Vector3.Lerp(restElbow,target.elbow+axle*(.45f*howFar),approaching)+axle*keepClear;
            var a=wrist-shoulder;
            if(a.sqrMagnitude<.00000001f) a=Vector3.down*.001f;
            var direction=a.normalized;
            float length=Mathf.Clamp(a.magnitude,Mathf.Abs(upper-lower)+.006f,upper+lower-.002f);
            wrist=shoulder+direction*length;
            var pole=Vector3.ProjectOnPlane(desired-shoulder,direction);
            if(pole.sqrMagnitude<.0000001f)
                pole=Vector3.ProjectOnPlane(restElbow-restShoulder,direction);
            if(pole.sqrMagnitude<.0000001f)
                pole=Vector3.ProjectOnPlane(Vector3.Cross(axle,Vector3.up),direction);
            if(pole.sqrMagnitude<.0000001f)
                pole=Vector3.ProjectOnPlane(Vector3.up,direction);
            float span=(upper*upper-lower*lower+length*length)/(2f*length);
            elbow=shoulder+direction*span+pole.normalized*Mathf.Sqrt(Mathf.Max(0f,upper*upper-span*span));
        }

        static void Grade(ref Request r,float angle,ref Fit best)
        {
            if (angle<-156f || angle>156f ||
                r.continuing && Mathf.Abs(angle-r.before)>r.maxChange) return;
            Vector3 distal=Quaternion.AngleAxis(angle,r.axle)*r.down;
            Quaternion hand=Quaternion.LookRotation(distal,r.axle)*r.fromHand;
            Vector3 wrist=r.center-hand*r.grip;
            var delta=wrist-r.shoulder;
            float d=delta.magnitude;
            float margin=r.upper+r.lower-d;
            if (!(margin>.002f && d>Mathf.Abs(r.upper-r.lower)+.014f)) return;
            Vector3 direction=delta/d;
            float span=(r.upper*r.upper-r.lower*r.lower+d*d)/(2f*d);
            float flex=Mathf.Sqrt(Mathf.Max(0f,r.upper*r.upper-span*span));
            Vector3 side=Vector3.ProjectOnPlane(-distal,direction);
            if (side.sqrMagnitude<.00025f) return;
            side.Normalize();
            // An analytic two-sphere elbow arc, with modest outward pole
            // choices so it doesn't flip inside the vest at a near-straight reach.
            for(int p=-4;p<=4;++p)
            {
                var pole=p==0?side:Quaternion.AngleAxis(p*13f,direction)*side;
                Vector3 elbow=r.shoulder+direction*span+pole*flex;
                // Keep the sleeve on the aisle side of the rotor.
                if (Vector3.Dot(elbow-r.center,r.axle)<.010f) continue;
                var fore=wrist-elbow;
                float relaxed=Vector3.Dot(distal,fore.normalized);
                if (relaxed<.5736f) continue; // 55° hard anatomical refusal.
                if (Buried(ref r,r.shoulder+ (elbow-r.shoulder)*.58f) ||
                    Buried(ref r,elbow) || Buried(ref r,elbow + fore*.34f)) continue;
                float bend=1f-relaxed;
                float fromPreferred=(angle-r.prefer)*.0174533f;
                float continuity=r.continuing?(angle-r.before)*.0174533f:0f;
                var inward=elbow-r.shoulder;
                // Avoid a second-turn branch that hikes the elbow to eye
                // level while the sleeve unwinds across the near rim.
                var unwind=Mathf.Max(0f,angle+65f)*.0174533f;
                float score=4.5f*unwind*unwind+
                     10f*Mathf.Max(0f,elbow.y-wrist.y-.055f)+
                     2.20f*bend*bend + .175f*fromPreferred*fromPreferred+
                     .33f*continuity*continuity+.00094f*p*p+
                     .25f*Mathf.Max(0f, Vector3.Dot(inward,r.right)-.042f)+
                     // Prefer the safe side of the cast rotor with both elbows.
                     9f*Mathf.Max(0f,.030f-Vector3.Dot(elbow-r.center,r.axle))+
                     6f*Mathf.Max(0f,inward.y-.045f)+
                     // Keep the elbow on the same pole as the free sleeve
                     // revolves, not just a similar wrist tilt.
                     (r.trackElbow ? 50f*(elbow-r.previousElbow).sqrMagnitude : 0f)+
                     .007f*Mathf.SmoothStep(0f,1f,1f-Mathf.InverseLerp(.009f,.063f,margin));
                if (score>=best.score) continue;
                best=new Fit {hand=hand,wrist=wrist,elbow=elbow,
                    tilt=angle,error=Mathf.Acos(Mathf.Clamp(relaxed,-1f,1f))*Mathf.Rad2Deg,score=score};
            }
        }

#if UNITY_EDITOR
        internal static void VerifyForBuild()
        {
            foreach (var sex in new[]{"Male","Female"})
            {
                var packet=Resources.Load<TextAsset>("TwinGuard"+sex);
                var morph=Resources.Load<TextAsset>("WinchGrip"+sex);
                if (!packet || !morph) throw new InvalidDataException("Missing left grip profile "+sex);
                byte[] a=packet.bytes,b=morph.bytes;
                using var stream=new MemoryStream(a,false);
                using var r=new BinaryReader(stream);
                if(r.ReadUInt32()!=0x32475754) throw new InvalidDataException("Invalid guard "+sex);
                int count=r.ReadInt32(), tris=r.ReadInt32(), atlas=r.ReadInt32();
                if(count<1000 || tris<1000 || atlas<6 || 448+40L*count+12L*tris+atlas!=a.LongLength || b.Length<56)
                    throw new InvalidDataException("Incompatible guard/grip geometry "+sex);
                using(var sha=System.Security.Cryptography.SHA256.Create())
                {
                    var exact=sha.ComputeHash(a);
                    for(int j=0;j<exact.Length;++j)
                        if(exact[j]!=b[24+j]) throw new InvalidDataException("Winch profile is for a different Blender bind mesh: "+sex);
                }
                var weights=new BoneWeight[count];
                for(int i=0;i<count;++i)
                {
                    int o=448+40*i+32;
                    weights[i]=new BoneWeight {boneIndex0=a[o],boneIndex1=a[o+1],boneIndex2=a[o+2],boneIndex3=a[o+3],
                        weight0=a[o+4]/255f,weight1=a[o+5]/255f,weight2=a[o+6]/255f,weight3=a[o+7]/255f};
                }
                if(!Read(sex.ToLowerInvariant(),count,weights,out var anchor,out var dv,out var dn))
                    throw new InvalidDataException("Damaged left hand calibration: "+sex);
                var wrist=new Vector3(BitConverter.ToSingle(a,184),BitConverter.ToSingle(a,188),BitConverter.ToSingle(a,192));
                var elbow=new Vector3(BitConverter.ToSingle(a,160),BitConverter.ToSingle(a,164),BitConverter.ToSingle(a,168));
                var along=(wrist-elbow).normalized;int moving=0;
                for(int i=0;i<count;++i)
                {
                    if(dv[i].sqrMagnitude==0f) continue;
                    int o=448+40*i;
                    var original=new Vector3(BitConverter.ToSingle(a,o),BitConverter.ToSingle(a,o+4),BitConverter.ToSingle(a,o+8));
                    if(!(Vector3.Dot(original-wrist,along)>=.03499f))
                        throw new InvalidDataException("Winch morph crosses the free-arm cuff");
                    ++moving;
                }
                if(moving<400 || !(anchor.sqrMagnitude>.0064f))
                    throw new InvalidDataException("Insufficient fingers over the crank sleeve: "+sex);
                Debug.Log("GS_WINCH_GRIP_IMPORT_OK character="+sex.ToLowerInvariant()+" offsets="+moving+
                          " bound="+count+" rightStable=true");
            }
        }
#endif

        static bool Buried(ref Request r,Vector3 p)
        {
            var v=p-r.feet;
            if (v.y<.82f || v.y>r.shoulder.y-r.feet.y+.10f) return false;
            float across=Vector3.Dot(v,r.right);
            float ahead=Vector3.Dot(v,r.front);
            return across>-.094f && across<.135f && ahead>-.18f && ahead<.153f;
        }
    }
}

