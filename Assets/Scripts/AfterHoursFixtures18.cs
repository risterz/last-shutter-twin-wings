using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastShutter
{
    // Small static scene packets: one unskinned mesh per closure, a single box
    // for movement, no live lights. The two rolled-down leaves fit EXISTING
    // W1/W2/E1/E2 shop arcade jambs. World-space letters read from both sides.
    internal sealed class AfterHoursFixtures18 : MonoBehaviour
    {
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly GameObject[] gates=new GameObject[4];
        Material[] finishes;
        Font face;
        TextMesh docket;
        int previous=-1;

        sealed class Shell
        {
            internal readonly List<Vector3> v=new List<Vector3>(1800);
            readonly List<Vector3> n=new List<Vector3>(1800);
            readonly List<Vector2> uv=new List<Vector2>(1800);
            readonly List<int>[] tris={new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>()};
            internal void Quad(int mat,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int s=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                Vector3 norm=Vector3.Cross(b-a,c-a).normalized;
                for(int k=0;k<4;k++)n.Add(norm);
                uv.Add(Vector2.zero);uv.Add(Vector2.up);uv.Add(Vector2.one);uv.Add(Vector2.right);
                var t=tris[mat];t.Add(s);t.Add(s+1);t.Add(s+2);t.Add(s);t.Add(s+2);t.Add(s+3);
            }
            internal void Box(int mat,float x,float y,float z,float w,float h,float d)
            {
                Vector3 o=new Vector3(x,y,z),r=new Vector3(w*.5f,0,0),u=new Vector3(0,h*.5f,0),f=new Vector3(0,0,d*.5f);
                Quad(mat,o-r-u-f,o-r+u-f,o+r+u-f,o+r-u-f);
                Quad(mat,o+r-u+f,o+r+u+f,o-r+u+f,o-r-u+f);
                Quad(mat,o-r-u+f,o-r+u+f,o-r+u-f,o-r-u-f);
                Quad(mat,o+r-u-f,o+r+u-f,o+r+u+f,o+r-u+f);
                Quad(mat,o-r+u-f,o-r+u+f,o+r+u+f,o+r+u-f);
                Quad(mat,o-r-u+f,o-r-u-f,o+r-u-f,o+r-u+f);
            }
            internal Mesh Finish(string name)
            {
                var m=new Mesh{name=name};m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.subMeshCount=6;
                for(int i=0;i<6;i++)m.SetTriangles(tris[i],i,false);
                m.RecalculateBounds();m.UploadMeshData(true);return m;
            }
        }

        Material Paint(Shader shader,string title,Color c,float metal,float gloss)
        {
            Material m=new Material(shader){name=title};
            m.SetColor("_BaseColor",c);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",gloss);
            return m;
        }
        static GameObject Node(string name,Transform parent,Vector3 at)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=at;return go;
        }
        void Mount(Transform t,Shell b)
        {
            var m=b.Finish(t.name);meshes.Add(m);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterials=finishes;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;
        }
        TextMesh Letter(Transform parent,string text,Vector3 at,float size,bool back,Color tint,TextAnchor anchor=TextAnchor.MiddleCenter)
        {
            var go=Node("Printed legend",parent,at);
            if(back)go.transform.localRotation=Quaternion.Euler(0,180,0);
            var g=go.AddComponent<TextMesh>();g.font=face;g.text=text;g.fontSize=64;g.characterSize=size;
            g.anchor=anchor;g.alignment=TextAlignment.Center;g.lineSpacing=1.0f;g.color=tint;
            var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=face.material;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            return g;
        }
        internal void Build()
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            finishes=new[]{
                Paint(shader,"AH / enamelled graphite",new Color32(48,60,61,255),.48f,.42f),
                Paint(shader,"AH / galvanized steel",new Color32(150,159,153,255),.58f,.42f),
                Paint(shader,"AH / inspection amber",new Color32(220,157,65,255),.27f,.37f),
                Paint(shader,"AH / rubber toe",new Color32(30,35,35,255),.04f,.3f),
                Paint(shader,"AH / docket paper",new Color32(225,213,176,255),.06f,.36f),
                Paint(shader,"AH / dark clamping bead",new Color32(101,112,112,255),.52f,.4f)};
            face=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var sign=Node("Punch-in / shift docket",transform,new Vector3(2.15f,0,-5.55f)).transform;
            var b=new Shell();
            b.Box(3,0,.035f,.045f,.89f,.07f,.48f);
            for(int i=-1;i<=1;i+=2){
                b.Box(5,i*.275f,.49f,.10f,.047f,.91f,.065f);
                b.Box(1,i*.275f,.12f,.10f,.067f,.11f,.083f);
            }
            b.Box(0,0,1.17f,.025f,1.16f,.98f,.09f);
            b.Box(2,0,1.595f,-.025f,1.1f,.11f,.025f);
            b.Box(4,0,1.133f,-.031f,.95f,.72f,.016f);
            b.Box(1,0,1.474f,-.047f,.25f,.05f,.022f);
            for(int i=-1;i<=1;i+=2) {
                b.Box(1,i*.523f,1.44f,-.025f,.024f,.024f,.017f);
                b.Box(1,i*.523f,.766f,-.025f,.024f,.024f,.017f);
            }
            Mount(sign,b);
            Letter(sign,"GALERI SERI  /  G-04",new Vector3(0,1.596f,-.042f),.0125f,false,new Color32(43,43,40,255));
            Letter(sign,L10n.T("AFTER HOURS","SYIF LEWAT"),new Vector3(0,1.33f,-.049f),.024f,false,new Color32(48,51,46,255));
            docket=Letter(sign,"",new Vector3(0,1.084f,-.051f),.013f,false,new Color32(48,64,58,255));
            Letter(sign,L10n.T("MAINTENANCE REGISTER","DAFTAR SELENGGARA"),new Vector3(0,.825f,-.05f),.0095f,false,new Color32(77,75,64,255));
        }
        void MakeGate(int i)
        {
            float w=AfterHoursOrder18.Width(i),half=w*.5f;
            var g=Node("After Hours / shutter "+AfterHoursOrder18.Gate(i),transform,new Vector3(AfterHoursOrder18.Centre(i),0,20f));
            g.layer=8;
            var c=g.AddComponent<BoxCollider>();c.center=new Vector3(0,1.8f,0);c.size=new Vector3(w+.035f,3.6f,.164f);
            var b=new Shell();
            b.Box(0,0,1.82f,0,w+.015f,3.54f,.066f);
            // Interlocking rolled sheet: faceted crowns plus a shadowed bead, not black stripes painted on a flat plane.
            for(int row=0;row<31;row++)
            {
                float y=.155f+row*.109f;
                for(int side=-1;side<=1;side+=2)
                {
                    float sign=side,edge=side*.042f,rib=side*.073f;
                    Vector3 la=new Vector3(-half,y-.042f,edge),ra=new Vector3(half,y-.042f,edge),
                        lb=new Vector3(-half,y-.010f,rib),rb=new Vector3(half,y-.010f,rib),
                        lc=new Vector3(-half,y+.029f,rib),rc=new Vector3(half,y+.029f,rib),
                        ld=new Vector3(-half,y+.056f,edge),rd=new Vector3(half,y+.056f,edge);
                    if(sign<0){ b.Quad(1,la,lb,rb,ra); b.Quad(1,lb,lc,rc,rb); b.Quad(5,lc,ld,rd,rc); }
                    else { b.Quad(1,ra,rb,lb,la); b.Quad(1,rb,rc,lc,lb); b.Quad(5,rc,rd,ld,lc); }
                }
            }
            b.Box(3,0,.046f,0,w-.018f,.088f,.132f);b.Box(5,0,.12f,0,w,.093f,.153f);
            for(int side=-1;side<=1;side+=2){
                b.Box(0,side*(half-.038f),1.80f,0,.09f,3.60f,.189f);
                b.Box(2,side*(half-.040f),.22f,0,.094f,.21f,.196f);
                b.Box(0,0,1.56f,side*.088f,1.76f,.50f,.033f);
                b.Box(2,0,1.765f,side*.109f,1.67f,.045f,.011f);
                for(int d=-1;d<=1;d+=2)b.Box(1,d*.819f,1.385f,side*.109f,.024f,.024f,.014f);
                string other=AfterHoursOrder18.Gate(i^1);
                Letter(g.transform,AfterHoursOrder18.Gate(i)+L10n.T("  /  CLOSED","  /  DITUTUP"),new Vector3(0,1.63f,side*.113f),.024f,side>0,new Color32(252,228,166,255));
                Letter(g.transform,L10n.T("USE ","GUNA ")+other,new Vector3(0,1.443f,side*.113f),.019f,side>0,new Color32(224,231,219,255));
            }
            Mount(g.transform,b);gates[i]=g;
        }
        internal void SetOrder(int order)
        {
            if(order==previous)return;
            int west=AfterHoursOrder18.Closed(order,false),east=AfterHoursOrder18.Closed(order,true);
            for(int i=0;i<4;i++)
            {
                bool on=i==west || i==east;
                if(on&&!gates[i])MakeGate(i);
                if(gates[i])gates[i].SetActive(on);
            }
            docket.text=order==0?L10n.T("STANDARD SHIFT\n[I] SIGN BEFORE ROUNDS","SYIF BIASA\n[I] DAFTAR SEBELUM RONDAAN"):
                L10n.T("ACTIVE ROSTER ","SYIF AKTIF ")+order.ToString("00")+"\n"+
                L10n.T("USE ","GUNA ")+AfterHoursOrder18.Gate(west^1)+" / "+AfterHoursOrder18.Gate(east^1);
            previous=order;
        }
        void OnDestroy()
        {
            if(finishes!=null)foreach(var m in finishes)if(m)Destroy(m);
            foreach(var m in meshes)if(m)Destroy(m);
        }
    }
}
