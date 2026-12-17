// Render-only original B1 mechanism. Authored in Blender, sampled here at
// the real door height. This type owns no input, audio, collisions, or clock.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    public sealed class B1MechanismArt
    {
        const string ResourcesPath = "B1Mechanism/";
        const uint FileMagic = 0x324d3142; // B1M2
        const int Tracks = 0, Wheel = 1, Sleeve = 2, Foot = 3, Blade = 4;
        const int CurtainCount = 28;
        const float Pitch = .11f, Spring = 2.84f, Drum = .44f;
        static readonly Vector3 X = Vector3.right;
        static readonly Vector3 Y = Vector3.up;
        static readonly string[] Palettes = {"Powder","Galva","Polymer","Yellow","Dark"};
        static readonly int[] Tints = {0x55574f,0x90948f,0x31342e,0xc39c63,0x535750};
        static readonly float[] Smooth = {.89f,.87f,.85f,.93f,.88f};
        static readonly string[] Labels = {"Fixed guide & anchors","Cast web rotor","Free roller grip","Weighted safety edge","Interlocking blade"};
        static readonly Vector3 RotationCenter = new Vector3(-2.83f, 1.22f, 31.312f);
        static readonly Vector3 Spindle = new Vector3(.259f, 0f, -.112f);
        readonly Transform stage, rotor, grip, shoe;
        readonly Mesh skin;
        readonly Part profile;
        readonly Vector3[] positions, normals;
        readonly Vector4[] srcTangents, tangents;
        float previousRise = -1f;

        sealed class Part
        {
            internal readonly int group, role;
            internal readonly Vector3[] p, n;
            internal readonly Vector2[] uv;
            internal readonly int[] indices;
            internal Part(int group,int role,int count,int indexCount)
            {
                this.group=group; this.role=role;
                p=new Vector3[count]; n=new Vector3[count];
                uv=new Vector2[count]; indices=new int[indexCount];
            }
        }

        static T Load<T>(string key) where T:Object
        {
            var asset=Resources.Load<T>(key);
            if (!asset) throw new InvalidDataException("Missing B1 asset "+key);
            return asset;
        }

        static bool Number(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
        static float ReadScalar(BinaryReader read)
        {
            float f=read.ReadSingle();
            if(!Number(f) || Mathf.Abs(f)>128f) throw new InvalidDataException("Malformed B1 scalar.");
            return f;
        }
        static Vector3 V(BinaryReader read) => new Vector3(ReadScalar(read),ReadScalar(read),ReadScalar(read));

        static bool Fits(int group,Vector3 p)
        {
            switch(group)
            {
                case Tracks: return Mathf.Abs(p.x)>=2.249f && Mathf.Abs(p.x)<=2.525f &&
                    p.y>=.004f && p.y<=3.365f && p.z>=31.578f && p.z<=32.373f;
                case Wheel: return new Vector2(p.x,p.y).sqrMagnitude<.353f*.353f && p.z>=-.192f && p.z<=.046f;
                case Sleeve: return new Vector2(p.x,p.y).sqrMagnitude<.035f*.035f && p.z>=-.083f && p.z<=.079f;
                case Foot: return Mathf.Abs(p.x)<=2.248f && p.y>=.001f && p.y<=.221f && p.z>=31.676f && p.z<=31.88f;
                case Blade: return Mathf.Abs(p.x)<=2.281f && p.y>=-.006f && p.y<=.117f && Mathf.Abs(p.z)<.022f;
                default: return false;
            }
        }

        static Part[] Parts(bool low, out int staticTriangles, out int movingTriangles)
        {
            byte[] blob=Load<TextAsset>(ResourcesPath+(low?"B1MechanismLow":"B1MechanismHigh")).bytes;
            using var encoded = new MemoryStream(blob,false);
            using var gz = new GZipStream(encoded,CompressionMode.Decompress);
            using var r = new BinaryReader(gz);
            if (r.ReadUInt32()!=FileMagic) throw new InvalidDataException("Incorrect B1 asset schema.");
            int count=r.ReadUInt16(), mask=0, groups=0, profile=0;
            if (count!=17) throw new InvalidDataException("Unexpected B1 part count "+count);
            var values=new Part[count];
            staticTriangles=movingTriangles=0;
            for(int k=0;k<count;++k)
            {
                int g=r.ReadByte(), role=r.ReadByte(), size=r.ReadUInt16(), inds=r.ReadUInt16();
                if (g>4 || role>4 || size<4 || size>5000 ||
                    inds<6 || inds>20000 || inds%3!=0 ||
                    (mask&(1<<(5*g+role)))!=0)
                    throw new InvalidDataException("Invalid B1 mesh index or size.");
                mask|=1<<(5*g+role);
                groups|=1<<g;
                var p=new Part(g,role,size,inds);
                for(int i=0;i<size;++i)
                {
                    p.p[i]=V(r); p.n[i]=V(r);
                    p.uv[i]=new Vector2(ReadScalar(r),ReadScalar(r));
                    float normalLength=p.n[i].sqrMagnitude;
                    if(!Fits(g,p.p[i]) || normalLength<.94f || normalLength>1.06f)
                        throw new InvalidDataException("Invalid "+Labels[g]+" shape: "+p.p[i]);
                }
                for(int i=0;i<inds;++i)
                {
                    int j=r.ReadUInt16();
                    if (j>=size) throw new InvalidDataException("Out-of-range B1 index.");
                    p.indices[i]=j;
                }
                if(g==Blade)
                {
                    profile++; movingTriangles=inds/3*CurtainCount;
                    if(role!=1 || size*CurtainCount>6000)
                        throw new InvalidDataException("B1 profile too dense or wrong finish.");
                }
                else staticTriangles+=inds/3;
                values[k]=p;
            }
            if (groups!=31 || profile!=1 || gz.ReadByte()!=-1 ||
                staticTriangles+movingTriangles>(low?10000:16000))
                throw new InvalidDataException("Incomplete B1 body or over budget.");
            return values;
        }

        static Color ColorOf(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);

        static Material BindMaterial(int role, Func<Object,Object> own)
        {
            var retained=Load<Material>("PharmacyShaders/StoneLit");
            if(!retained.shader || !retained.shader.isSupported)
                throw new InvalidDataException("B1 steel requires retained URP Lit.");
            string stem = ResourcesPath + Palettes[role];
            var m=(Material)own(new Material(retained) {name="B1 fabricated / " + Palettes[role]});
            m.SetColor("_BaseColor",ColorOf(Tints[role]));
            m.SetTexture("_BaseMap",Load<Texture2D>(stem+"Base"));
            m.SetTexture("_BumpMap",Load<Texture2D>(stem+"Normal"));
            m.SetTexture("_MetallicGlossMap",Load<Texture2D>(stem+"Finish"));
            m.SetFloat("_BumpScale",role==1?.42f:.66f);
            m.SetFloat("_Smoothness",Smooth[role]);
            m.SetFloat("_SmoothnessTextureChannel",0f);
            m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.EnableKeyword("_NORMALMAP");
            return m;
        }

        static Transform Node(Transform parent,string label,Vector3 at)
        {
            var g = new GameObject(label) {layer=8};
            g.transform.SetParent(parent,false);
            g.transform.localPosition=at;
            return g.transform;
        }

        static void Place(Transform parent,string name,Mesh mesh,Material m)
        {
            var g=Node(parent,name,Vector3.zero).gameObject;
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=g.AddComponent<MeshRenderer>();
            r.sharedMaterial=m;
            r.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
        }

        static Mesh Make(Part source,string label,Func<Object,Object> own)
        {
            var mesh=(Mesh)own(new Mesh {name=label});
            mesh.vertices=source.p; mesh.normals=source.n;
            mesh.uv=source.uv; mesh.triangles=source.indices;
            mesh.RecalculateTangents();
            return mesh;
        }

        B1MechanismArt(Transform root, Part[] parts, Func<Object,Object> own)
        {
            stage=root;
            rotor=Node(stage,"B1 / Cast manual wheel",RotationCenter);
            grip=Node(rotor,"B1 / Bearing sleeve core",Spindle);
            shoe=Node(stage,"B1 / Bottom rail & gasket",Vector3.zero);
            var materials=new Material[Palettes.Length];
            foreach(var p in parts)
            {
                var mat=materials[p.role] ?? (materials[p.role]=BindMaterial(p.role,own));
                string name=Labels[p.group]+" / "+Palettes[p.role];
                if(p.group==Blade)
                {
                    profile=p;
                    // A single authored row supplies smooth normals and real
                    // tangent UVs. The 28 linked copies share one dynamic draw.
                    Mesh sample=Make(p,name+" template",own);
                    srcTangents=sample.tangents;
                    int n=p.p.Length;
                    if (srcTangents.Length!=n) throw new InvalidDataException("Missing B1 tangent space.");
                    for(int i=0;i<n;++i)
                    {
                        var a=srcTangents[i];
                        var q=new Vector3(a.x,a.y,a.z);
                        if (!Number(q.sqrMagnitude) || q.sqrMagnitude<.5f)
                            srcTangents[i]=new Vector4(1f,0f,0f,-1f);
                    }
                    skin=sample;
                    skin.name="B1 / 28 steel laths";
                    skin.Clear();
                    positions=new Vector3[n*CurtainCount];
                    normals=new Vector3[positions.Length];
                    tangents=new Vector4[positions.Length];
                    var uv=new Vector2[positions.Length];
                    var ix=new int[p.indices.Length*CurtainCount];
                    for(int i=0;i<CurtainCount;++i)
                    {
                        for(int j=0;j<n;++j)
                            uv[i*n+j]=p.uv[j]+new Vector2((i*19%31)*.031f,(i*7%13)*.019f);
                        for(int j=0;j<p.indices.Length;++j)
                            ix[i*p.indices.Length+j]=p.indices[j]+i*n;
                    }
                    skin.MarkDynamic();
                    Fold(0f);
                    skin.uv=uv; skin.SetTriangles(ix,0,false);
                    skin.bounds=new Bounds(new Vector3(0f,1.660f,33.0f),new Vector3(4.58f,3.338f,3.0f));
                    Place(stage,skin.name,skin,mat);
                }
                else
                {
                    var mesh=Make(p,name,own);
                    Place(p.group==Wheel?rotor:p.group==Sleeve?grip:p.group==Foot?shoe:stage,name,mesh,mat);
                    mesh.UploadMeshData(true);
                }
            }
        }

        internal static B1MechanismArt TryBuild(Transform cellar,Func<Object,Object> own)
        {
            var root=Node(cellar,"B1 / Fabricated shutter assembly",Vector3.zero);
            root.gameObject.SetActive(false);
            try
            {
                bool low=TwinWebQuality.Low;
                var parts=Parts(low,out int fixedTris,out int curtainTris);
                var art=new B1MechanismArt(root,parts,own);
                root.gameObject.SetActive(true);
                Debug.Log($"GS_B1_ART preset={(low?"low":"high")} parts={parts.Length} static={fixedTris} shutter={curtainTris}");
                return art;
            }
            catch(Exception e) when(e is IOException || e is InvalidDataException || e is UnityException || e is ArgumentException)
            {
                Object.Destroy(root.gameObject);
                Debug.LogWarning("GS_B1_ART_FALLBACK "+e.Message);
                return null;
            }
        }

        static Vector3 Guide(float dist)
        {
            float d=dist-Spring;
            if(d<=0f) return new Vector3(0f,dist,31.8f);
            float bend=Drum*Mathf.PI*.5f;
            if(d>=bend) return new Vector3(0f,Spring+Drum,31.8f+Drum+d-bend);
            return new Vector3(0f,Spring+Drum*Mathf.Sin(d/Drum),
                31.8f+Drum*(1f-Mathf.Cos(d/Drum)));
        }

        void Fold(float rise)
        {
            if(previousRise==rise) return;
            previousRise=rise;
            int k=0;
            for(int i=0;i<CurtainCount;++i)
            {
                Vector3 at=Guide(rise+i*Pitch), next=Guide(rise+(i+1)*Pitch), chord=next-at;
                Vector3 up=chord.normalized, rear=Vector3.Cross(X,up);
                float stretch=chord.magnitude/Pitch;
                for(int j=0;j<profile.p.Length;++j,++k)
                {
                    var p=profile.p[j]; var n=profile.n[j]; var t=srcTangents[j];
                    positions[k]=at+X*p.x+up*(p.y*stretch)+rear*p.z;
                    normals[k]=(X*n.x+up*(n.y/stretch)+rear*n.z).normalized;
                    Vector3 v=(X*t.x+up*(t.y*stretch)+rear*t.z).normalized;
                    tangents[k]=new Vector4(v.x,v.y,v.z,t.w);
                }
            }
            const MeshUpdateFlags flags=MeshUpdateFlags.DontRecalculateBounds;
            skin.SetVertices(positions,0,positions.Length,flags);
            skin.SetNormals(normals,0,normals.Length,flags);
            skin.SetTangents(tangents,0,tangents.Length,flags);
        }

        // Phase is already an accepted display value from LoadingBay. A
        // replica can ease its wheel *only* without changing shutter clearance.
        internal void Pose(float wheelPhase,float shutterRise)
        {
            if(!stage || !Number(wheelPhase) || !Number(shutterRise)) return;
            float angle=-1800f*Mathf.Clamp01(wheelPhase);
            rotor.localRotation=Quaternion.AngleAxis(angle,Vector3.forward);
            // The sleeve revolves on the axle; do not twist a holding hand.
            grip.localRotation=Quaternion.AngleAxis(-angle,Vector3.forward);
            float rise=Mathf.Clamp(shutterRise,0f,2.60f);
            shoe.localPosition=Y*rise;
            Fold(rise);
        }

        internal bool TryGrip(out Vector3 position,out Vector3 axis,out Vector3 tangent)
        {
            position=axis=tangent=Vector3.zero;
            if(!grip || !grip.gameObject.activeInHierarchy) return false;
            position=grip.position;
            axis=-grip.forward;
            tangent=Vector3.Cross(axis,rotor.right).normalized;
            return true;
        }

#if UNITY_EDITOR
        // Structural checks run even on Graphics Null Device; no scene,
        // Camera, GPU call or simulation side effect.
        public static void VerifyForBuild()
        {
            foreach(bool low in new[]{false,true})
            {
                Parts(low,out int fixedTris,out int curtainTris);
                Debug.Log($"GS_B1_IMPORT_OK preset={(low?"low":"high")} static={fixedTris} shutter={curtainTris}");
            }
            foreach(var family in Palettes)
            {
                Load<Texture2D>(ResourcesPath+family+"Base");
                Load<Texture2D>(ResourcesPath+family+"Normal");
                Load<Texture2D>(ResourcesPath+family+"Finish");
            }
        }
#endif
    }
}
