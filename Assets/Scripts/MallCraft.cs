// Galeri Seri • conserved G and L2 architectural work, authored in ArtSources/MallCraft.
// Passive render meshes only: no colliders, moving children, scene cameras, Update or light emitters.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    public sealed class MallCraft : MonoBehaviour
    {
        const int Atlas = 1024;
        readonly List<Object> owned = new List<Object>(24);
        T Own<T>(T asset) where T : Object { owned.Add(asset); return asset; }

        public static void Build(Transform parent)
        {
            if (!parent) throw new ArgumentNullException(nameof(parent));
            var asset = Resources.Load<TextAsset>("MallCraft");
            if (!asset) throw new InvalidDataException("Missing MallCraft fit-out packet.");
            var root = new GameObject("Galeri Seri / Conservation fit-out") { layer=8 };
            root.transform.SetParent(parent, false);
            var kit = root.AddComponent<MallCraft>();
            try
            {
                using var raw = new MemoryStream(asset.bytes, false);
                using var gz = new GZipStream(raw, CompressionMode.Decompress);
                using var clear = new MemoryStream(2700000);
                var chunk = new byte[16384];
                int size;
                while ((size=gz.Read(chunk,0,chunk.Length))>0)
                {
                    if (clear.Length+size>5200000) throw new InvalidDataException("Oversized MallCraft packet.");
                    clear.Write(chunk,0,size);
                }
                clear.Position = 0;
                using var rd = new BinaryReader(clear,Encoding.UTF8,true);
                if (rd.ReadUInt32()!=0x314d5347) throw new InvalidDataException("Unknown MallCraft packet.");
                var finish=kit.Surface(rd);
                int count=rd.ReadByte();
                if (count<1 || count>28) throw new InvalidDataException("Invalid MallCraft areas.");
                int triangles=0;
                for(int i=0;i<count;i++) triangles+=kit.Area(rd,finish,TwinWebQuality.Low);
                if (clear.Position!=clear.Length || triangles<500)
                    throw new InvalidDataException("Incomplete MallCraft fit-out.");
                Debug.Log("GS_CRAFT areas="+count+" triangles="+triangles+" preset="+(TwinWebQuality.Low?"low":"high"));
            }
            catch
            {
                root.SetActive(false);
                Destroy(root);
                throw;
            }
        }

        Texture2D SurfaceMap(BinaryReader rd, string purpose, bool linear)
        {
            int length=rd.ReadInt32();
            if(length<32 || length>1400000) throw new InvalidDataException("Invalid MallCraft "+purpose+" length.");
            var bytes=rd.ReadBytes(length);
            if (bytes.Length!=length || bytes[0]!=137 || bytes[1]!=80 || bytes[2]!=78 || bytes[3]!=71 ||
                ((bytes[16]<<24)|(bytes[17]<<16)|(bytes[18]<<8)|bytes[19])!=Atlas ||
                ((bytes[20]<<24)|(bytes[21]<<16)|(bytes[22]<<8)|bytes[23])!=Atlas)
                throw new InvalidDataException("Invalid MallCraft "+purpose+" atlas.");
            var tex=Own(new Texture2D(Atlas,Atlas,TextureFormat.RGBA32,true,linear) { name="GS_Craft_"+purpose });
            if(!ImageConversion.LoadImage(tex,bytes,true)) throw new InvalidDataException("Unreadable MallCraft "+purpose+" atlas.");
            tex.wrapMode=TextureWrapMode.Clamp;
            tex.filterMode=FilterMode.Trilinear;
            tex.anisoLevel=TwinWebQuality.Low ? 1 : 4;
            return tex;
        }

        Material Surface(BinaryReader rd)
        {
            var keeper=Resources.Load<Material>("PharmacyShaders/StoneLit");
            if(!keeper) throw new InvalidDataException("Missing URP MallCraft material.");
            var mat=Own(new Material(keeper){name="GS_Craft_Conservation"});
            mat.SetTexture("_BaseMap",SurfaceMap(rd,"Craftwork",false));
            mat.SetTexture("_MetallicGlossMap",SurfaceMap(rd,"Finish",true));
            mat.SetTexture("_BumpMap",SurfaceMap(rd,"Relief",true));
            mat.SetColor("_BaseColor",Color.white);
            mat.SetFloat("_Metallic",1f);
            mat.SetFloat("_Smoothness",1f);
            mat.SetFloat("_BumpScale",.82f);
            mat.SetTextureScale("_BaseMap",Vector2.one);
            mat.SetTextureOffset("_BaseMap",Vector2.zero);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.EnableKeyword("_NORMALMAP");
            return mat;
        }

        int Area(BinaryReader rd, Material finish, bool low)
        {
            var title=rd.ReadString();
            var pivot=new Vector3(rd.ReadSByte(),rd.ReadSByte(),rd.ReadSByte());
            int core=rd.ReadUInt16(), extra=rd.ReadUInt16(), count=core+extra;
            if (count<1 || count>16249) throw new InvalidDataException("Invalid MallCraft area.");
            int cap=low?core:count;
            var verts=new List<Vector3>(cap*4);
            var uv=new List<Vector2>(cap*4);
            var tris=new List<int>(cap*6);
            for(int i=0;i<count;i++)
            {
                int code=rd.ReadByte();
                if (((code&128)!=0)!=(i>=core)) throw new InvalidDataException("Unordered MallCraft detail.");
                int corners=(code&64)!=0 ? 3 : 4;
                if (i>=cap) { rd.BaseStream.Position+=6*corners; continue; }
                int start=verts.Count;
                int tx=code&7, ty=(code>>3)&7;
                for(int j=0;j<corners;j++)
                {
                    verts.Add(pivot+new Vector3(rd.ReadInt16(),rd.ReadInt16(),rd.ReadInt16())*.0005f);
                    uv.Add(new Vector2((tx*128+(j>=2?119:9))/(float)Atlas,
                                       1f-(ty*128+((j==1||j==2)?9:119))/(float)Atlas));
                }
                tris.Add(start); tris.Add(start+1); tris.Add(start+2);
                if(corners==4) { tris.Add(start); tris.Add(start+2); tris.Add(start+3); }
            }
            if(cap==0) return 0;
            var mesh=Own(new Mesh {name="GS_Craft_"+title});
            mesh.SetVertices(verts);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(tris,0,true);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.UploadMeshData(true);
            var go=new GameObject(title){layer=8};
            go.transform.SetParent(transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var mr=go.AddComponent<MeshRenderer>();
            mr.sharedMaterial=finish;
            mr.shadowCastingMode=low?ShadowCastingMode.Off:ShadowCastingMode.On;
            mr.receiveShadows=true;
            mr.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            return tris.Count/3;
        }

        void OnDestroy()
        {
            foreach(var item in owned) if(item) Destroy(item);
            owned.Clear();
        }
    }
}
