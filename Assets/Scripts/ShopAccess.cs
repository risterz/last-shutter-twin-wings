// BM world art: selected locally before scene load. Asset IDs stay stable.
// LAST SHUTTER | Optional walk-in shops. No new scene-script binding is required.
// The stock windows, their thresholds, and the service spur are all real geometry.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    public sealed class ShopAccess : IDisposable
    {
        internal const float WestMin=.43f, WestMax=2.03f;   // Watsons, x = -6
        internal const float EastMin=20.82f, EastMax=22.24f; // Machines, x = 33
        internal const float BackMin=2.15f, BackMax=4.05f;
        public const int Cell=1, Lever=2, LeftDock=3, RightDock=4;
        const float LiftSeconds=.29f, SlideSeconds=.72f, Reach=2.35f;
        const int World=1<<8;
        readonly Transform root;
        readonly List<Object> owned = new List<Object>(24);
        readonly Transform[] parts = new Transform[10];
        readonly Material[] materials = new Material[3];
        static readonly string[] Labels = {
            "Machines | repair desk", "Watsons | dispensary",
            "G / West | staff passage", "Pocket door", "Torch cell",
            "Latched", "Released", "Pull handle", "Charging", "Ready"
        };
        bool sliding, released, disposed;
        float slide, lift;
        BoxCollider backDoor;

        public bool ShortcutOpen { get; private set; }
        public bool BatteryTaken { get; private set; }
        public bool CellReleased => released;
        public Vector3 BatteryPoint => root.TransformPoint(P(35.85f,1.10f,24.43f));
        public Vector3 ShortcutPoint => root.TransformPoint(P(-9.14f,1.27f,4.45f));
        public Vector3 LeftPoint => root.TransformPoint(P(35.77f,1.06f,24.86f));
        public Vector3 RightPoint => root.TransformPoint(P(35.77f,1.06f,24.00f));
        static Vector3 P(float x,float y,float z) => new Vector3(x,y,z);

        public static ShopAccess Build(Transform parent)
        {
            var access = new ShopAccess(parent);
            try
            {
                access.Envelope();
                access.Read();
                access.parts[6].gameObject.SetActive(false);
                access.parts[9].gameObject.SetActive(false);
                return access;
            }
            catch { access.Dispose(); throw; }
        }

        ShopAccess(Transform parent)
        {
            root=Node(parent,"G | Walk-in shops");
            for(int i=0;i<parts.Length;i++) parts[i]=Node(root,Labels[i]);
        }

        static Transform Node(Transform parent,string label)
        {
            var tr=new GameObject(label){layer=8}.transform;
            tr.SetParent(parent,false);
            return tr;
        }

        // End coordinates, not centres. This mirrors the opening schedule used
        // by the shipped CAD mesh, the pursuit grid and the clearance audit.
        BoxCollider Body(string name,float x0,float x1,float z0,float z1,float bottom,float top)
        {
            var col=Node(root,name).gameObject.AddComponent<BoxCollider>();
            col.center=P((x0+x1)*.5f,(bottom+top)*.5f,(z0+z1)*.5f);
            col.size=P(x1-x0,top-bottom,z1-z0);
            return col;
        }

        void Envelope()
        {
            // Heights of threshold headers are fixed by CorridorArt and
            // MallExpansion; neither threshold contains a raised collision lip.
            Body("Machines / floor",33,36.45f,20.55f,26.05f,-.20f,0);
            Body("Machines / lid",33,36.45f,20.55f,26.05f,2.86f,3);
            Body("Machines / south",33,36.45f,20.48f,20.56f,0,2.86f);
            Body("Machines / north",33,36.45f,26.04f,26.12f,0,2.86f);
            Body("Machines / back",36.45f,36.58f,20.55f,26.05f,0,2.86f);
            Body("Machines / media bench",35.66f,36.45f,20.72f,25.88f,0,.955f);
            Body("Machines / stock",33.52f,34.36f,22.75f,25.65f,0,1.89f);
            Body("Machines / radio pedestal",33.54f,34.42f,22.29f,22.71f,0,1.10f);
            Body("Watsons / floor",-9.45f,-6,.075f,6.175f,-.20f,0);
            Body("Watsons / lid",-9.45f,-6,.075f,6.175f,2.86f,3);
            Body("Watsons / south",-9.45f,-6,.005f,.085f,0,2.86f);
            Body("Watsons / north",-9.45f,-6,6.165f,6.245f,0,2.86f);
            Body("Watsons / stock",-7.36f,-6.52f,2.675f,5.575f,0,1.89f);
            Body("Watsons / storage south",-9.45f,-8.96f,.21f,1.89f,0,2.18f);
            Body("Watsons / storage north",-9.45f,-8.96f,4.94f,6.04f,0,2.18f);
            Body("Watsons / back south",-9.62f,-9.45f,.075f,BackMin,0,2.86f);
            Body("Watsons / back north",-9.62f,-9.45f,BackMax,6.175f,0,2.86f);
            Body("Watsons / lintel",-9.62f,-9.45f,BackMin,BackMax,2.40f,2.86f);
            // The lever is walled off separately; the LOS target is on its face.
            Body("Watsons / release box",-9.45f,-9.205f,4.22f,4.68f,.95f,1.68f);
            backDoor=Body("Watsons / shutter",-9.61f,-9.45f,BackMin,BackMax,0,2.40f);

            Body("Staff / west floor",-15.05f,-9.45f,BackMin,BackMax,-.20f,0);
            Body("Staff / north floor",-15.05f,-13.15f,BackMax,12.50f,-.20f,0);
            Body("Staff / west ceiling",-15.05f,-9.45f,BackMin,BackMax,2.45f,2.62f);
            Body("Staff / north ceiling",-15.05f,-13.15f,BackMax,12.50f,2.45f,2.62f);
            Body("Staff / south return",-15.20f,-9.45f,2,BackMin,0,2.45f);
            Body("Staff / north return",-13.15f,-9.45f,BackMax,4.20f,0,2.45f);
            Body("Staff / west wall",-15.20f,-15.05f,BackMin,12.5f,0,2.45f);
            Body("Staff / east wall",-13.15f,-13,BackMax,12.5f,0,2.45f);
        }

        static bool OnPoint(Vector3 eye, Vector3 forward, Vector3 target,
                            float size, ref float best)
        {
            Vector3 ray=target-eye;
            float along=Vector3.Dot(ray,forward);
            if (along<=.01f || ray.sqrMagnitude>Reach*Reach) return false;
            float miss=(ray-forward*along).sqrMagnitude;
            float slack=size+along*.065f;
            if (miss>=slack*slack || miss>=best ||
                Physics.Linecast(eye,target,World,QueryTriggerInteraction.Ignore)) return false;
            best=miss; return true;
        }

        public bool TryFind(Vector3 eye,Vector3 forward,out int id,out string hint)
        {
            id=0; hint=null;
            if(disposed || forward.sqrMagnitude<.0001f) return false;
            Vector3 p=root.InverseTransformPoint(eye);
            if(p.y<.50f || p.y>2.10f) return false;
            float best=float.MaxValue;
            forward.Normalize();
            // A one-way release: seeing the back of the shutter from the
            // service route must not allow it to be operated from that side.
            if(!sliding && !ShortcutOpen && p.x>-9.14f && p.x< -6f && p.z>.075f && p.z<6.175f &&
               OnPoint(eye,forward,ShortcutPoint,.24f,ref best))
            {
                id=Lever; hint=L10n.T("Release the staff door", "Buka pintu staf"); return true;
            }
            if(BatteryTaken || p.x<=33f || p.x>=35.77f || p.z<=20.55f || p.z>=26.05f) return false;
            if(released)
            {
                if(lift>=1f && OnPoint(eye,forward,BatteryPoint,.205f,ref best))
                { id=Cell; hint=L10n.T("Take the spare torch cell", "Ambil bateri ganti"); }
            }
            else
            {
                if(OnPoint(eye,forward,LeftPoint,.143f,ref best))
                { id=LeftDock; hint=L10n.T("Test dock A  /  circle", "Uji slot A  /  bulatan"); }
                if(OnPoint(eye,forward,RightPoint,.143f,ref best))
                { id=RightDock; hint=L10n.T("Test dock B  /  double diamond", "Uji slot B  /  dua belah ketupat"); }
            }
            return id!=0;
        }

        // The director owns the one E edge, audio, pause and ghost state.
        // All four actions are idempotent, including a held or stale input.
        public string Use(int id)
        {
            if (disposed) return string.Empty;
            if(id==Lever && !sliding && !ShortcutOpen)
            {
                sliding=true;
                return L10n.T("Staff door released. Follow the green stripe to Cinema Walk.", "Pintu staf terbuka. Ikut jalur hijau ke Cinema Walk.");
            }
            if(id==LeftDock && !released && !BatteryTaken)
                return L10n.T("Dock A is empty. Match the symbol on the spare cell.", "Slot A kosong. Padankan simbol bateri ganti.");
            if(id==RightDock && !released && !BatteryTaken)
            {
                released=true;
                parts[8].gameObject.SetActive(false);
                parts[9].gameObject.SetActive(true);
                return L10n.T("Cell released. Take it from the charger.", "Bateri dilepaskan. Ambil di pengecas.");
            }
            if(id==Cell && released && lift>=1f && !BatteryTaken)
            {
                BatteryTaken=true;
                parts[4].gameObject.SetActive(false);
                parts[9].gameObject.SetActive(false);
                return L10n.T("Spare cell fitted. Brighter torch and faster stamina recovery.", "Bateri dipasang. Lampu lebih terang, stamina lebih cepat pulih.");
            }
            return string.Empty;
        }

        // The host resolves equipment ownership and release. Apply the same
        // result to both physical shops, including their door colliders. This
        // also clears a previous shift when a rematch reuses the mall.
        internal void CoopSync(bool watsonsOpen, bool batteryTaken)
        {
            if (disposed) return;
            if (ShortcutOpen != watsonsOpen || sliding)
            {
                sliding = false;
                slide = watsonsOpen ? 1f : 0f;
                parts[7].localPosition = Vector3.down * (.121f * slide);
                parts[3].localPosition = Vector3.forward * (1.983f * slide);
                parts[3].gameObject.SetActive(!watsonsOpen);
                parts[5].gameObject.SetActive(!watsonsOpen);
                parts[6].gameObject.SetActive(watsonsOpen);
                backDoor.enabled = !watsonsOpen;
                ShortcutOpen = watsonsOpen;
                Physics.SyncTransforms();
            }
            if (!released || BatteryTaken != batteryTaken)
            {
                released = true;
                lift = 1f;
                BatteryTaken = batteryTaken;
                parts[4].localPosition = Vector3.up * .112f;
                parts[4].gameObject.SetActive(!batteryTaken);
                parts[8].gameObject.SetActive(false);
                parts[9].gameObject.SetActive(!batteryTaken);
            }
        }

        public void Tick(float dt)
        {
            if (disposed || dt<=0f) return;
            if (released && lift<1f)
            {
                lift=Mathf.Min(1f,lift+dt/LiftSeconds);
                parts[4].localPosition=Vector3.up*(.112f*Mathf.SmoothStep(0f,1f,lift));
            }
            if (!sliding) return;
            slide=Mathf.Min(1f,slide+dt/SlideSeconds);
            parts[7].localPosition=Vector3.down*(.121f*Mathf.SmoothStep(0f,1f,slide*4f));
            // Keep the static blocker in place until the moving panel has
            // cleared the entire aperture. Then resample navigation exactly once.
            parts[3].localPosition=Vector3.forward*(1.983f*Mathf.SmoothStep(0f,1f,(slide-.16f)/.84f));
            if(slide<1f) return;
            parts[3].gameObject.SetActive(false);
            parts[5].gameObject.SetActive(false);
            parts[6].gameObject.SetActive(true);
            backDoor.enabled=false;
            Physics.SyncTransforms();
            sliding=false; ShortcutOpen=true;
        }

        void Read()
        {
            string path="ShopAccess.bytes";
            using var file=PacketIO.OpenPacket(path);
            if(file.Length<512 || file.Length>4194304) throw new InvalidDataException("Bad shop asset size.");
            using var stream=new GZipStream(file,CompressionMode.Decompress);
            using var rd=new BinaryReader(stream);
            if(rd.ReadUInt32()!=0x31504153) throw new InvalidDataException("Unknown shop model.");
            const int w=1024,h=512;
            int size=rd.ReadInt32();
            if(size<256 || size>1024*1024) throw new InvalidDataException("Bad shop atlas.");
            var png=rd.ReadBytes(size);
            if(png.Length!=size) throw new EndOfStreamException("Shop atlas cut short.");
            if(L10n.BM)
            {
                // Keep the SAP1 stream and UVs intact. Only the printed words
                // change: icons, labels' footprints and all 41 swatches match.
                var ms=Resources.Load<TextAsset>("ShopLabelsBM");
                if(!ms) throw new InvalidDataException("Missing BM shop decals.");
                png=ms.bytes;
                Resources.UnloadAsset(ms);
            }
            var atlas=new Texture2D(2,2,TextureFormat.RGBA32,true);
            owned.Add(atlas);
            if(!ImageConversion.LoadImage(atlas,png,false) || atlas.width!=w || atlas.height!=h)
                throw new InvalidDataException("Invalid shop surface atlas.");
            if(atlas.mipmapCount<2)
            {
                var pixels=atlas.GetPixels32();
                atlas=new Texture2D(w,h,TextureFormat.RGBA32,true);
                owned.Add(atlas);
                atlas.SetPixels32(pixels);
            }
            atlas.Apply(true,true);
            atlas.name="Staff corridor / enamel signage";
            atlas.wrapMode=TextureWrapMode.Clamp;
            atlas.filterMode=FilterMode.Trilinear;
            atlas.anisoLevel=2;
            var lit=Shader.Find("Universal Render Pipeline/Lit");
            if (!lit) throw new InvalidOperationException("Shop access requires URP Lit.");
            for(int i=0;i<materials.Length;i++)
            {
                var mat=new Material(lit){name=i==0?"Painted enamel":i==1?"Signal light":"Brushed steel"};
                materials[i]=mat; owned.Add(mat);
                mat.SetColor("_BaseColor",Color.white);
                mat.SetTexture("_BaseMap",atlas);
                mat.SetFloat("_Metallic",i==2?.62f:.026f);
                mat.SetFloat("_Smoothness",i==2?.55f:.37f);
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap",atlas);
                mat.SetColor("_EmissionColor",Color.white*(i==1?1.31f:i==2?.082f:.158f));
            }
            int groups=rd.ReadByte(), mask=0, total=0;
            if(groups<parts.Length || groups>parts.Length*3) throw new InvalidDataException("Incomplete shops.");
            for(int i=0;i<groups;i++)
            {
                int rig=rd.ReadByte(), finish=rd.ReadByte(), count=rd.ReadUInt16();
                total+=count;
                if(rig>=parts.Length || finish>=materials.Length || count<1 || count>12000 || total>24000)
                    throw new InvalidDataException("Invalid shop mesh span.");
                ReadMesh(rd,parts[rig],materials[finish],count);
                mask|=1<<rig;
            }
            if(mask!=(1<<parts.Length)-1 || stream.ReadByte()!=-1)
                throw new InvalidDataException("Missing or trailing shop parts.");
        }

        void ReadMesh(BinaryReader rd,Transform group,Material material,int count)
        {
            int n=count*4;
            var points=new Vector3[n]; var normals=new Vector3[n]; var tangents=new Vector4[n];
            var uv=new Vector2[n]; var tris=new int[count*6];
            for(int i=0;i<n;i++)
            {
                var p=P(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle());
                if(!(p.sqrMagnitude<3000f)) throw new InvalidDataException("Invalid shop point.");
                points[i]=p;
                uv[i]=new Vector2(rd.ReadUInt16()/65535f,rd.ReadUInt16()/65535f);
            }
            for(int f=0;f<count;f++)
            {
                int i=f*4,j=f*6;
                Vector3 side=points[i+3]-points[i],up=points[i+1]-points[i];
                var normal=Vector3.Cross(up,side).normalized;
                var across=side.normalized;
                var tangent=new Vector4(across.x,across.y,across.z,-1f);
                for(int v=i;v<i+4;v++) { normals[v]=normal; tangents[v]=tangent; }
                tris[j]=i; tris[j+1]=i+1; tris[j+2]=i+2;
                tris[j+3]=i; tris[j+4]=i+2; tris[j+5]=i+3;
            }
            var mesh=new Mesh{name=group.name+" / "+material.name};
            owned.Add(mesh);
            mesh.vertices=points; mesh.normals=normals; mesh.tangents=tangents;
            mesh.uv=uv; mesh.SetTriangles(tris,0,true);
            var go=Node(group,mesh.name).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Simple;
            mesh.UploadMeshData(true);
        }

        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            if(root) { root.gameObject.SetActive(false); Release(root.gameObject); }
            foreach(var asset in owned) if(asset) Release(asset);
            owned.Clear();
        }

        static void Release(Object asset)
        {
            if(Application.isPlaying) Object.Destroy(asset); else Object.DestroyImmediate(asset);
        }
    }
}

