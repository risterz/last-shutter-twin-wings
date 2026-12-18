using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    // Authored in Blender. No per-instance geometry/material copies; the same mesh
    // is shared by every evidence pocket. No colliders, quest state or input here.
    public static class TwinQuestArt
    {
        const string Prefix = "TwinQuestArt/";
        sealed class Part { internal string name; internal Vector3 offset; internal Mesh mesh; }
        static readonly Dictionary<string,List<Part>>[] banks = new Dictionary<string,List<Part>>[2];
        static Material finish,hot;
        static readonly List<Object> owned = new List<Object>();

        static T Track<T>(T v) where T:Object {owned.Add(v);return v;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            for(int i=owned.Count-1;i>=0;i--) if(owned[i]) Object.Destroy(owned[i]);
            owned.Clear();banks[0]=null;banks[1]=null;finish=null;hot=null;
        }
        static string Name(BinaryReader r)
        {
            int len=r.ReadByte();if(len<1 || len>32)throw new InvalidDataException("K35 name");
            byte[] b=r.ReadBytes(len);if(b.Length!=len)throw new EndOfStreamException();return Encoding.ASCII.GetString(b);
        }
        static TextAsset Data(string name)
        {
            var data=Resources.Load<TextAsset>(Prefix+name);if(!data)throw new InvalidDataException("Missing CSG asset: "+name);return data;
        }
        static Texture2D Texture(string name,bool linear)
        {
            var tex=Track(new Texture2D(2,2,TextureFormat.RGBA32,true,linear){name="CSG / "+name,
                    filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,anisoLevel=2});
            if(!ImageConversion.LoadImage(tex,Data(name).bytes,true))throw new InvalidDataException("Unreadable CSG finish: "+name);
            return tex;
        }
        static void Materials()
        {
            if(finish && hot)return;
            var stone=Resources.Load<Material>("PharmacyShaders/StoneLit");var glow=Resources.Load<Material>("PharmacyShaders/GlowLit");
            if(!stone || !glow)throw new InvalidDataException("Missing gallery material family");
            var f=Track(new Material(stone){name="CSG / aged projection enamel, steel and paper"});
            var g=Track(new Material(glow){name="CSG / active lamp optical coating"});
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
            {
                f.SetTexture("_BaseMap",Texture("Coating",false));f.SetTexture("_MetallicGlossMap",Texture("Satin",true));
                f.SetTexture("_BumpMap",Texture("Grain",true));
            }
            f.SetColor("_BaseColor",Color.white);f.SetFloat("_Metallic",1f);f.SetFloat("_Smoothness",1f);
            f.SetFloat("_BumpScale",.37f);f.SetFloat("_SmoothnessTextureChannel",0f);
            f.SetTextureScale("_BaseMap",Vector2.one);f.SetTextureOffset("_BaseMap",Vector2.zero);
            g.SetColor("_BaseColor",new Color(.83f,.75f,.56f));g.SetColor("_EmissionColor",new Color(.72f,.55f,.28f));g.SetFloat("_Smoothness",.78f);
            finish=f;hot=g;
        }
        static Dictionary<string,List<Part>> Bank(bool low)
        {
            int index=low?1:0;if(banks[index]!=null)return banks[index];
            var arr=Data(low?"K35MeshLow":"K35Mesh").bytes;
            using(var ms=new MemoryStream(arr,false))
            using(var gz=new GZipStream(ms,CompressionMode.Decompress))
            using(var r=new BinaryReader(gz,Encoding.UTF8))
            {
                if(r.ReadUInt32()!=0x32475343 || r.ReadInt32()!=8)throw new InvalidDataException("Wrong K35 packet");
                var bank=new Dictionary<string,List<Part>>(StringComparer.Ordinal);
                for(int b=0;b<8;b++)
                {
                    var key=Name(r);var n=Name(r);var pivot=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    int count=r.ReadInt32(),countIx=r.ReadInt32();
                    if(count<3||count>65535||countIx<3||countIx%3!=0||countIx>256000)throw new InvalidDataException("K35 mesh limits");
                    var p=new Vector3[count];var normal=new Vector3[count];var tex=new Vector2[count];var ix=new int[countIx];
                    for(int i=0;i<count;i++)
                    {
                        p[i]=new Vector3(r.ReadInt16()*.0001f,r.ReadInt16()*.0001f,r.ReadInt16()*.0001f);
                        normal[i]=new Vector3(r.ReadInt16()/32767f,r.ReadInt16()/32767f,r.ReadInt16()/32767f);
                        tex[i]=new Vector2(r.ReadUInt16()/65535f,r.ReadUInt16()/65535f);
                    }
                    for(int i=0;i<countIx;i++){ix[i]=r.ReadUInt16();if(ix[i]>=count)throw new InvalidDataException("K35 triangle index");}
                    var mesh=Track(new Mesh {name="CSG / "+key+" / "+n,indexFormat=IndexFormat.UInt16});
                    mesh.vertices=p;mesh.normals=normal;mesh.uv=tex;mesh.triangles=ix;mesh.RecalculateBounds();
                    mesh.RecalculateTangents();mesh.UploadMeshData(true);
                    if(!bank.TryGetValue(key,out var list)){list=new List<Part>();bank.Add(key,list);}
                    list.Add(new Part{name=n,offset=pivot,mesh=mesh});
                }
                if(gz.ReadByte()!=-1||bank.Count!=5)throw new InvalidDataException("K35 trailing payload");
                banks[index]=bank;return bank;
            }
        }
        public static GameObject Spawn(string key,Transform parent,Vector3 localPosition,Quaternion localRotation)
        {
            var bank=Bank(TwinWebQuality.Low);if(!bank.TryGetValue(key,out var parts))throw new ArgumentException("Unknown CSG prop: "+key,nameof(key));
            Materials();var root=new GameObject("CSG / "+key);root.transform.SetParent(parent,false);
            root.transform.localPosition=localPosition;root.transform.localRotation=localRotation;
            root.layer=parent?parent.gameObject.layer:0;
            Transform supply=null,takeup=null;GameObject lamp=null;
            foreach(var a in parts)
            {
                var child=new GameObject(a.name){layer=root.layer};child.transform.SetParent(root.transform,false);child.transform.localPosition=a.offset;
                child.AddComponent<MeshFilter>().sharedMesh=a.mesh;var r=child.AddComponent<MeshRenderer>();bool isLamp=a.name=="HotLens";
                r.sharedMaterial=isLamp?hot:finish;r.shadowCastingMode=isLamp||TwinWebQuality.Low?ShadowCastingMode.Off:ShadowCastingMode.On;
                r.receiveShadows=!isLamp;r.lightProbeUsage=LightProbeUsage.BlendProbes;
                if(isLamp){lamp=child;child.SetActive(false);}else if(a.name=="Supply")supply=child.transform;else if(a.name=="Takeup")takeup=child.transform;
            }
            if(key=="projector")root.AddComponent<TwinQuestProjectorMotor>().Prepare(supply,takeup,lamp);
            return root;
        }
        public static void SetLamp(GameObject projector,bool lit)
        {
            if(projector && projector.TryGetComponent<TwinQuestProjectorMotor>(out var drive))drive.Lamp(lit);
        }
        public static void SetRunning(GameObject projector,bool running)
        {
            if(projector && projector.TryGetComponent<TwinQuestProjectorMotor>(out var drive))drive.Run(running);
        }
    }
}
