using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace LastShutter {
 // Five single-draw static authored props. No case colliders / movable walls.
 internal sealed class Bag18Art : MonoBehaviour {
  Mesh[] meshes; Material material; Texture2D fabric,finish;
  internal readonly GameObject[] props=new GameObject[5];
  TextMesh receiptCode,keyCode;
  internal AudioSource phone; internal AudioClip[] calls=new AudioClip[2];
  static TextAsset Asset(string n) {var a=Resources.Load<TextAsset>("Bag18/"+n);if(!a)throw new InvalidDataException("Missing property office asset: "+n);return a;}
  static Texture2D Map(string n,bool linear) {
   var t=new Texture2D(2,2,TextureFormat.RGBA32,true,linear){name="Lost Property / "+n,wrapMode=TextureWrapMode.Clamp,anisoLevel=2};
   if(!ImageConversion.LoadImage(t,Asset(n).bytes,true))throw new InvalidDataException(n);return t;
  }
  internal void Build() {
   material=new Material(Resources.Load<Material>("PharmacyShaders/StoneLit")){name="Lost Property / cloth, brass and paper"};
   if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null) {
    fabric=Map("Fabric",false);finish=Map("Finish",true);material.SetTexture("_BaseMap",fabric);material.SetTexture("_MetallicGlossMap",finish);
   }
   material.SetColor("_BaseColor",Color.white);material.SetFloat("_Metallic",1);material.SetFloat("_Smoothness",1);
   material.SetTexture("_BumpMap",null);material.DisableKeyword("_NORMALMAP");material.EnableKeyword("_METALLICSPECGLOSSMAP");
   material.SetTextureScale("_BaseMap",Vector2.one);material.SetTextureOffset("_BaseMap",Vector2.zero);
   using(var stream=new GZipStream(new MemoryStream(Asset(TwinWebQuality.Low?"PropsLow":"Props").bytes),CompressionMode.Decompress))
   using(var r=new BinaryReader(stream)) {
    if(r.ReadUInt32()!=0x38474142 || r.ReadInt32()!=5)throw new InvalidDataException("Property office packet");
    meshes=new Mesh[5];
    for(int i=0;i<5;i++){int ln=r.ReadByte();string n=System.Text.Encoding.ASCII.GetString(r.ReadBytes(ln));int nv=r.ReadInt32(),ni=r.ReadInt32();
     if(nv<3||nv>65535||ni<3||ni%3!=0||ni>200000)throw new InvalidDataException(n);
     var p=new Vector3[nv];var z=new Vector3[nv];var u=new Vector2[nv];var tris=new int[ni];
     for(int j=0;j<nv;j++){p[j]=new Vector3(r.ReadInt16()*.0001f,r.ReadInt16()*.0001f,r.ReadInt16()*.0001f);
      z[j]=new Vector3(r.ReadInt16()/32767f,r.ReadInt16()/32767f,r.ReadInt16()/32767f);u[j]=new Vector2(r.ReadUInt16()/65535f,r.ReadUInt16()/65535f);}
     for(int j=0;j<ni;j++){int k=r.ReadUInt16();if(k>=nv)throw new InvalidDataException(n);tris[j]=k;}
     var mesh=meshes[i]=new Mesh{name="Lost Property / "+n};mesh.vertices=p;mesh.normals=z;mesh.uv=u;mesh.triangles=tris;mesh.RecalculateBounds();mesh.UploadMeshData(true);
     var o=props[i]=new GameObject("Lost Property / "+n);o.transform.SetParent(transform,false);
     o.AddComponent<MeshFilter>().sharedMesh=mesh;var rend=o.AddComponent<MeshRenderer>();rend.sharedMaterial=material;
     rend.shadowCastingMode=TwinWebQuality.Low?ShadowCastingMode.Off:ShadowCastingMode.On;
    }
    if(stream.ReadByte()!=-1)throw new InvalidDataException("Trailing office data");
   }
   phone=props[2].AddComponent<AudioSource>();phone.playOnAwake=false;phone.loop=false;phone.spatialBlend=1;phone.rolloffMode=AudioRolloffMode.Linear;
   phone.minDistance=1.7f;phone.maxDistance=7f;phone.dopplerLevel=0;phone.volume=.68f;
   for(int i=0;i<2;i++)calls[i]=Resources.Load<AudioClip>("Bag18/Message"+i);
   receiptCode=Label(props[0].transform,"A",new Vector3(.099f,.298f,.1342f),.008f);
   keyCode=Label(props[1].transform,"12",new Vector3(0,.0801f,0),.018f);
   keyCode.transform.localRotation=Quaternion.Euler(90,180,0);
   Label(props[3].transform,L10n.T("CLAIMS","TUNTUTAN"),new Vector3(0,.187f,.116f),.027f);
   Label(props[2].transform,"04   /   MSG",new Vector3(0,.001f,.106f),.013f);
   Label(props[4].transform,"D  /  04",new Vector3(0,-.068f,.193f),.022f);
  }
  internal void Stamp(int code){receiptCode.text=(code&1)==0?"TILL  A":"TILL  B";keyCode.text=(code&2)==0?"12":"27";}
  static TextMesh Label(Transform p,string s,Vector3 at,float size){var g=new GameObject(s);g.transform.SetParent(p,false);g.transform.localPosition=at;g.transform.localRotation=Quaternion.Euler(0,180,0);
   var t=g.AddComponent<TextMesh>();t.text=s;t.fontSize=48;t.characterSize=size*1.8f;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.color=new Color32(45,46,41,255);return t;}
  internal void Place(int i,Vector3 p,float yaw) {props[i].transform.localPosition=p;props[i].transform.localRotation=Quaternion.Euler(0,yaw,0);}
  void OnDestroy(){if(meshes!=null)foreach(var m in meshes)if(m)Destroy(m);if(material)Destroy(material);if(fabric)Destroy(fabric);if(finish)Destroy(finish);}
 }
}
