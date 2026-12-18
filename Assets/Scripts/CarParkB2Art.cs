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
    // Original Blender-authored B2 art. No network listeners, colliders, cameras, player input or state writes.
    // Coordinates are in mall-root space; caller owns the parent and supplies authoritative lamp and gate state.
    public sealed class CarParkB2Art : MonoBehaviour
    {
        const string Prefix = "CarPark18/";
        sealed class Part { public string name; public Vector3 pivot; public Mesh mesh; }
        static readonly Part[][] banks=new Part[2][];
        static Material slab,finish,hot,cold;
        static Cubemap ambient;
        static readonly List<Object> owned=new List<Object>();
        readonly Transform[] links=new Transform[3];
        readonly MeshRenderer[] lamps=new MeshRenderer[4];
        readonly Light[] pools=new Light[4];
        static readonly Vector3[] lightPos={new Vector3(4,2.95f,-8.5f),new Vector3(0,2.95f,-4.5f),new Vector3(-2,2.95f,-.5f),new Vector3(-1,2.95f,4.5f)};
        int mask=-1;float opening=-10;
#if TWINS_QA
        int reportedMask=-1,reportedGate=-99;
#endif
        static T Track<T>(T v) where T:Object{owned.Add(v);return v;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            for(int i=owned.Count-1;i>=0;--i)if(owned[i])Object.Destroy(owned[i]);
            owned.Clear();banks[0]=banks[1]=null;slab=finish=hot=cold=null;ambient=null;
        }
        static byte[] Bytes(string key)
        {
            var data=Resources.Load<TextAsset>(Prefix+key);
            if(!data)throw new InvalidDataException("Missing B2 asset: "+key);return data.bytes;
        }
        static Texture2D Tex(string key,bool linear)
        {
            var im=Track(new Texture2D(2,2,TextureFormat.RGBA32,true,linear){name="B2 / "+key,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,anisoLevel=2});
            if(!ImageConversion.LoadImage(im,Bytes(key),true))throw new InvalidDataException("Invalid B2 texture: "+key);
            return im;
        }
        static Material Coated(Material template,string label,string color,string metal,string normal)
        {
            var m=Track(new Material(template){name=label});m.SetColor("_BaseColor",Color.white);m.SetFloat("_BumpScale",.45f);m.SetFloat("_Smoothness",1f);m.SetFloat("_Metallic",1f);m.SetFloat("_SmoothnessTextureChannel",0f);
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null){
                m.SetTexture("_BaseMap",Tex(color,false));m.SetTexture("_MetallicGlossMap",Tex(metal,true));m.SetTexture("_BumpMap",Tex(normal,true));
            }
            m.SetTextureScale("_BaseMap",Vector2.one);m.SetTextureOffset("_BaseMap",Vector2.zero);return m;
        }
        static void Materials()
        {
            if(slab && finish && hot && cold)return;
            var lit=Resources.Load<Material>("PharmacyShaders/StoneLit");var glow=Resources.Load<Material>("PharmacyShaders/GlowLit");
            if(!lit||!glow)throw new InvalidDataException("Missing shared B2 render templates");
            slab=Coated(lit,"B2 / rain-darkened slab","Slab","SlabS","SlabN");
            finish=Coated(lit,"B2 / paint, alloy and drainage atlas","Finishes","FinishS","FinishN");
            hot=Track(new Material(glow){name="B2 / powered diffuser"});
            hot.SetColor("_BaseColor",new Color(.85f,.91f,.82f));hot.SetColor("_EmissionColor",new Color(1.28f,1.45f,1.25f));
            cold=Track(new Material(glow){name="B2 / unpowered diffuser"});
            cold.SetColor("_BaseColor",new Color(.29f,.34f,.31f));cold.SetColor("_EmissionColor",Color.black);
        }
        static Part[] Bank(bool low)
        {
            int q=low?1:0;if(banks[q]!=null)return banks[q];
            using(var raw=new MemoryStream(Bytes(low?"Low":"High"),false))
            using(var unzip=new GZipStream(raw,CompressionMode.Decompress))
            using(var br=new BinaryReader(unzip,Encoding.UTF8)){
                if(br.ReadUInt32()!=0x38313242u)throw new InvalidDataException("B2 packet signature");
                int count=br.ReadInt32();if(count!=16)throw new InvalidDataException("B2 packet groups");
                var bank=new Part[count];var names=new HashSet<string>(StringComparer.Ordinal);
                for(int i=0;i<count;i++){
                    int len=br.ReadByte();if(len<1||len>32)throw new InvalidDataException("B2 part name length");
                    string name=Encoding.ASCII.GetString(br.ReadBytes(len));if(!names.Add(name))throw new InvalidDataException("B2 duplicate group "+name);
                    var origin=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle());int num=br.ReadInt32(),ix=br.ReadInt32();
                    if(num<3||num>65535||ix<3||ix>280000||ix%3!=0)throw new InvalidDataException("B2 mesh limits: "+name);
                    var pos=new Vector3[num];var normals=new Vector3[num];var uv=new Vector2[num];var tris=new int[ix];
                    for(int j=0;j<num;j++){
                        pos[j]=new Vector3(br.ReadInt16()*.0005f,br.ReadInt16()*.0005f,br.ReadInt16()*.0005f);
                        normals[j]=new Vector3(br.ReadInt16()/32767f,br.ReadInt16()/32767f,br.ReadInt16()/32767f);
                        uv[j]=new Vector2(br.ReadUInt16()/65535f,br.ReadUInt16()/65535f);
                    }
                    for(int j=0;j<ix;j++){tris[j]=br.ReadUInt16();if(tris[j]>=num)throw new InvalidDataException("B2 triangle index");}
                    var mesh=Track(new Mesh{name="B2 "+name,indexFormat=IndexFormat.UInt16});mesh.vertices=pos;mesh.normals=normals;mesh.uv=uv;mesh.triangles=tris;mesh.RecalculateBounds();mesh.RecalculateTangents();mesh.UploadMeshData(true);
                    bank[i]=new Part{name=name,pivot=origin,mesh=mesh};
                }
                if(br.BaseStream.ReadByte()!=-1)throw new InvalidDataException("B2 trailing payload");
                banks[q]=bank;return bank;
            }
        }
        static void ArchitectureReflections(Transform root)
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
            if(!ambient){
                var cube=Track(new Cubemap(64,TextureFormat.RGBA32,true){name="B2 / offline six-face architectural radiance",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp});
                using(var ms=new MemoryStream(Bytes("AmbientCube"),false))
                using(var gz=new GZipStream(ms,CompressionMode.Decompress))
                using(var r=new BinaryReader(gz))
                {
                    for(int face=0;face<6;face++)for(int mip=0;mip<7;mip++){
                        int side=64>>mip;int size=side*side*4;var rgba=r.ReadBytes(size);
                        if(rgba.Length!=size)throw new EndOfStreamException("Truncated B2 room radiance");
                        cube.SetPixelData(rgba,mip,(CubemapFace)face);
                    }
                    if(gz.ReadByte()!=-1)throw new InvalidDataException("B2 room radiance trailer");
                }
                cube.Apply(false,true);ambient=cube;
            }
            var go=new GameObject("B2 / box-projected architecture"){layer=root.gameObject.layer};
            go.transform.SetParent(root,false);go.transform.localPosition=new Vector3(0,1.48f,0);
            var probe=go.AddComponent<ReflectionProbe>();probe.mode=ReflectionProbeMode.Custom;
            probe.customBakedTexture=ambient;probe.center=new Vector3(0,.195f,0);probe.size=new Vector3(24f,3.35f,25f);
            probe.boxProjection=true;probe.intensity=.87f;probe.importance=3;
        }
        static Light Pool(Transform root,string name,Vector3 pos,Color col,float intensity,float range)
        {
            var go=new GameObject(name){layer=root.gameObject.layer};go.transform.SetParent(root,false);go.transform.localPosition=pos;
            var l=go.AddComponent<Light>();l.type=LightType.Point;l.color=col;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;
            l.renderMode=LightRenderMode.Auto;return l;
        }
        public static CarParkB2Art Build(Transform parent)
        {
            Materials();bool low=TwinWebQuality.Low;var bank=Bank(low);
            var root=new GameObject("B2 / Parkir Malam"){layer=parent?parent.gameObject.layer:0};
            root.transform.SetParent(parent,false);root.transform.localPosition=new Vector3(-22f,-11f,25.5f);
            var art=root.AddComponent<CarParkB2Art>();
            foreach(var part in bank){
                var go=new GameObject(part.name){layer=root.layer};go.transform.SetParent(root.transform,false);go.transform.localPosition=part.pivot;
                go.AddComponent<MeshFilter>().sharedMesh=part.mesh;var mr=go.AddComponent<MeshRenderer>();bool glow=part.name.StartsWith("Glow",StringComparison.Ordinal);
                mr.sharedMaterial=glow?cold:part.name=="Floor"?slab:finish;
                mr.shadowCastingMode=!glow&&!low&&part.name!="Floor"?ShadowCastingMode.On:ShadowCastingMode.Off;mr.receiveShadows=!glow;mr.lightProbeUsage=LightProbeUsage.BlendProbes;
                if(glow){int i=part.name[4]-'0';art.lamps[i]=mr;}
                if(part.name.StartsWith("Boom",StringComparison.Ordinal)){art.links[part.name[4]-'0']=go.transform;}
            }
            for(int i=1;i<3;i++){
                if(!art.links[i]||!art.links[i-1])throw new InvalidDataException("Missing fold arm linkage");
                // Pose definitions and relative pivots remain correct for transformed mall roots.
                var delta=art.links[i].localPosition-art.links[0].localPosition-new Vector3((i-1)*(6.2f/3f),0,0);
                art.links[i].SetParent(art.links[i-1],false);art.links[i].localPosition=delta;
            }
            for(int i=0;i<4;i++){
                if(!art.lamps[i])throw new InvalidDataException("Missing B2 motion diffuser");
                art.pools[i]=Pool(root.transform,"B2 sensor pool "+i,lightPos[i],new Color(.78f,.88f,.84f),2.9f,5.75f);
            }
            Pool(root.transform,"Rain spill / B2 access",new Vector3(4,1.9f,-11.7f),new Color(.63f,.77f,.89f),2.7f,6.0f);
            Pool(root.transform,"Night ramp / amber return",new Vector3(-1,2.4f,11.5f),new Color(.97f,.67f,.39f),2.3f,5.8f);
            ArchitectureReflections(root.transform);art.Apply(0,0);return art;
        }
        public void Apply(int litMask,float gate01)
        {
            int m=litMask&15;if(mask!=m){mask=m;
                int powered=0;int budget=TwinWebQuality.Low?1:2;
                for(int i=3;i>=0;i--){bool on=(m&(1<<i))!=0;lamps[i].sharedMaterial=on?hot:cold;pools[i].enabled=on&&powered<budget;if(on)powered++;}
            }
            float f=Mathf.Clamp01(gate01);if(Mathf.Abs(opening-f)>.0002f){
                opening=f;float angle=86f*f;links[0].localRotation=Quaternion.AngleAxis(angle,Vector3.forward);
                links[1].localRotation=Quaternion.AngleAxis(-2f*angle,Vector3.forward);links[2].localRotation=Quaternion.AngleAxis(2f*angle,Vector3.forward);
            }
#if TWINS_QA
            int mark=f<=.002f?0:f>=.998f?4:Mathf.Clamp(1+Mathf.FloorToInt(f*3f),1,3);
            if(reportedMask!=m||reportedGate!=mark){reportedMask=m;reportedGate=mark;int seen=0;
                for(int i=0;i<lamps.Length;i++)if(lamps[i]&&lamps[i].sharedMaterial==hot&&lamps[i].sharedMaterial.GetColor("_EmissionColor").maxColorComponent>.5f)seen|=1<<i;
                float angle=Vector3.Angle(Vector3.right,links[0].localRotation*Vector3.right);
                Debug.Log("TWIN18_B2_ART lights="+seen+" angle="+angle.ToString("F2",System.Globalization.CultureInfo.InvariantCulture));
            }
#endif
        }
    }
}

