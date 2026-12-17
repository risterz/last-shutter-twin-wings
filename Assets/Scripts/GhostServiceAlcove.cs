// BM world art: selected locally before scene load. Asset IDs stay stable.
// LAST SHUTTER  |  The goods car at G / B1.
// Continuous real-time scenery. All dimensions are in the mall's metres.
// The existing guard and south perimeter stay solid and no gameplay agent
// enters the lift: only the cutscene's keyed rig crosses the plane.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    public sealed class ShopperAlcove : IDisposable
    {
        static readonly Vector3 X=Vector3.right, Y=Vector3.up, Z=Vector3.forward;
        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        static Color32 Tone(int c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        public Vector3 Start => V(11f,0f,11.40f);
        public Vector3 End => V(8f,0f,15.50f);
        public float OpenFraction { get; private set; }
        public bool Lighting => key && key.enabled;
        readonly List<Object> owned=new List<Object>(16);
        Transform root, innerWest, innerEast, returnWest, returnEast, drive, cabin;
        Light key, rim;
        ServiceLiftArt service;
        bool disposed;

        ShopperAlcove() { }
        T Keep<T>(T item) where T:Object { owned.Add(item); return item; }
        static GameObject Node(Transform parent,string name)
        {
            var go=new GameObject(name){layer=8};
            go.transform.SetParent(parent,false); return go;
        }

        Light Practical(string name,Vector3 p,Vector3 aim,int tint,float range,float angle)
        {
            var l=Node(root,name).AddComponent<Light>();
            l.enabled=false;
            l.transform.localPosition=p;
            l.transform.localRotation=Quaternion.LookRotation(aim-p,Z);
            l.type=LightType.Spot; l.range=range;
            l.spotAngle=angle; l.innerSpotAngle=angle*.58f;
            l.color=Tone(tint); l.shadows=LightShadows.None;
            return l;
        }

        public static ShopperAlcove Build(Transform parent)
        {
            if(!parent) throw new ArgumentNullException(nameof(parent));
            var s=new ShopperAlcove();
            try
            {
                var lit=Shader.Find("Universal Render Pipeline/Lit");
                if(!lit) throw new InvalidOperationException("The lift requires URP Lit.");
                s.root=Node(parent,"G / L-04 | Freight car").transform;
                s.service=ServiceLiftArt.TryCreate(s.root);
                new Fittings(s,lit).Build();
                // An opal strip over the sill picks up her face. The second
                // practical outlines the shoulders against the unlit returns.
                s.key=s.Practical("Sill / tungsten",V(11.52f,2.39f,12.86f),V(10.85f,1.23f,11.92f),0xffdcaa,3.65f,114f);
                s.rim=s.Practical("Car / cold tube",V(10.59f,2.32f,10.50f),V(11.18f,1.04f,11.84f),0x88e7ec,4.45f,109f);
                s.Pose(0);
                return s;
            }
            catch { s.Dispose(); throw; }
        }

        // Absolute seconds, never accumulated. Seeking, skipping and replaying
        // the caller's first frame all produce the same contact positions.
        static float Ease(float t,float a,float b) =>
            Mathf.SmoothStep(0f,1f,Mathf.Clamp01((t-a)/(b-a)));

        public void Pose(float seconds)
        {
            if(disposed || !root) return;
            float t=Mathf.Clamp(seconds,0f,5.8f);
            float p=Ease(t,.42f,1.60f)-Ease(t,3.95f,5.20f);
            OpenFraction=p;
            service?.Pose(t,p);
            // Each leading leaf draws its return behind the faceplate at
            // half speed. The slightly offset seam leaves the reader at x11.
            innerWest.localPosition=-X*(1.040f*p);
            returnWest.localPosition=-X*(.520f*p);
            innerEast.localPosition=X*(1.340f*p);
            returnEast.localPosition=X*(.670f*p);
            drive.localRotation=Quaternion.AngleAxis(-1008f*p,Z);
            bool reveal=p>.0001f;
            if(cabin.gameObject.activeSelf!=reveal) cabin.gameObject.SetActive(reveal);
            bool live=t>.15f && t<5.39f;
            key.enabled=live;
            rim.enabled=reveal;
            if(live)
            {
                float warm=Ease(t,.15f,.60f)-Ease(t,4.96f,5.39f);
                // A single ballast sag rather than a strobe.
                float sag=Ease(t,1.24f,1.45f)-Ease(t,1.47f,1.84f);
                key.intensity=warm*(2.10f-.85f*sag);
                rim.intensity=p*(3.8f-1.46f*sag);
            }
        }

        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            service?.Dispose(); service=null;
            if(root) { root.gameObject.SetActive(false); Release(root.gameObject); }
            foreach(var item in owned) if(item) Release(item);
            owned.Clear();
            root=innerEast=innerWest=returnEast=returnWest=drive=cabin=null;
            key=rim=null; OpenFraction=0;
        }

        static void Release(Object item)
        {
            if(Application.isPlaying) Object.Destroy(item); else Object.DestroyImmediate(item);
        }

        // One painted and illuminated atlas for the whole set. No new
        // shader variants, text renderer, animation controller or asset IO.
        sealed class Fittings
        {
            const int Cells=8, Stride=32, Sheet=Cells*Stride;
            const int Glow=0x1000000, Grain=0x2000000;
            const int black=0x0d1519, rubber=0x1a2227, iron=Grain|0x364348,
                steel=Grain|0x667780, nickel=Grain|0xabb8b5, chalk=0xd8d0b7,
                basecoat=Grain|0x395757, teal=Grain|0x1c5659, pine=Grain|0x133438,
                brass=Grain|0xb6864e, ochre=Grain|0xe5ab4b, clay=Grain|0x894632,
                olive=Grain|0x657064, dirty=Grain|0x44493f, rust=Grain|0x643e2f,
                cream=Glow|0xffe4b4, mint=Glow|0x8edbda, red=Glow|0xd54025,
                amber=Glow|0xfeb55d, dim=Glow|0x84523a, jade=Glow|0x74d89b;
            readonly ShopperAlcove owner;
            readonly Shader shader;
            readonly Dictionary<int,int> swatches=new Dictionary<int,int>();
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Vector3> normals=new List<Vector3>();
            readonly List<Vector4> tangents=new List<Vector4>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> triangles=new List<int>();
            Material finish;

            public Fittings(ShopperAlcove owner,Shader shader)
            {
                this.owner=owner;
                this.shader=shader;
            }

            Texture2D Texture(string label,Color32[] pixels)
            {
                var t=owner.Keep(new Texture2D(Sheet,Sheet,TextureFormat.RGBA32,false) {
                    name=label,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
                });
                t.SetPixels32(pixels);
                t.Apply(false,true);
                return t;
            }

            static byte Shift(byte c,int k) => (byte)Mathf.Clamp((int)c+k,0,255);
            void Palette()
            {
                var enamel=new Color32[Sheet*Sheet];
                var lamps=new Color32[enamel.Length];
                foreach(var pair in swatches)
                {
                    int rgb=pair.Key;
                    bool lit=(rgb&Glow)!=0, textured=(rgb&Grain)!=0;
                    Color32 c=Tone(rgb);
                    int start=pair.Value%Cells*Stride + pair.Value/Cells*Stride*Sheet;
                    for(int row=0;row<Stride;row++)
                    for(int col=0;col<Stride;col++)
                    {
                        int i=start+row*Sheet+col;
                        int k=0;
                        if(textured)
                        {
                            // Fine longitudinal brushing, dark dirt edges and
                            // one irregular rub through the paint at the toe.
                            int seed=col*997+pair.Value*59;
                            k=((seed*seed>>5)&15)-7+((row*113+seed*13)%7)-3;
                            if(col<=1 || col>=30 || row>=30) k-=13;
                            if(row<2+(seed%4)) k-=(5-row)*3;
                        }
                        enamel[i]=new Color32(Shift(c.r,k),Shift(c.g,k),Shift(c.b,k),255);
                        lamps[i]=lit ? c : new Color32(0,0,0,255);
                    }
                }
                finish.SetTexture("_BaseMap",Texture("Freight / anodised finish",enamel));
                finish.SetTexture("_EmissionMap",Texture("Freight / opal and neon",lamps));
                finish.EnableKeyword("_EMISSION");
                finish.SetColor("_EmissionColor",Color.white*1.27f);
            }

            void Quad(int mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int n=vertices.Count;
                // Pre-normalize before crossing: millimetre dial marks can have
                // areas below Vector3.Normalize epsilon in square metres.
                Vector3 normal=Vector3.Cross((b-a).normalized,(d-a).normalized).normalized;
                Vector3 dir=(d-a).normalized;
                Vector4 t=new Vector4(dir.x,dir.y,dir.z,-1);
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                for (int i=0;i<4;i++) { normals.Add(normal); tangents.Add(t); }
                float u,v,span;
                {
                    if (!swatches.TryGetValue(mat,out int j))
                    {
                        j=swatches.Count;
                        if (j>=Cells*Cells) throw new InvalidOperationException("Freight paint overflow.");
                        swatches.Add(mat,j);
                    }
                    u=(j%Cells*Stride+1f)/Sheet;
                    v=(j/Cells*Stride+1f)/Sheet;
                    span=(Stride-2f)/Sheet;
                }
                uv.Add(new Vector2(u,v));uv.Add(new Vector2(u,v+span));
                uv.Add(new Vector2(u+span,v+span));uv.Add(new Vector2(u+span,v));
                triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);
                triangles.Add(n);triangles.Add(n+2);triangles.Add(n+3);
            }

            void Panel(int mat, Vector3 p, Vector3 r, Vector3 up)
            {
                Vector3 a=p-(r+up)*.5f;
                Quad(mat,a,a+up,a+up+r,a+r);
            }

            void Box(int mat, Vector3 p, Vector3 r, Vector3 u, Vector3 f)
            {
                Panel(mat,p-f*.5f,r,u); Panel(mat,p+f*.5f,-r,u);
                Panel(mat,p-r*.5f,-f,u); Panel(mat,p+r*.5f,f,u);
                Panel(mat,p+u*.5f,r,f); Panel(mat,p-u*.5f,r,-f);
            }

            void B(int mat,float x,float y,float z,float w,float h,float d) =>
                Box(mat,V(x,y,z),X*w,Y*h,Z*d);

            void Disk(int mat,Vector3 p,float radius,float depth,int sides=16)
            {
                Vector3 Rim(int i)
                {
                    float angle=i*(Mathf.PI*2/sides);
                    return p+V(Mathf.Sin(angle)*radius,Mathf.Cos(angle)*radius,0);
                }
                for (int j=0;j<sides;j++)
                {
                    Vector3 b=Rim(j),c=Rim(j+1);
                    Quad(mat,b,b+Z*depth,c+Z*depth,c);
                    if ((j&1)==0) Quad(mat,p+Z*depth,Rim(j+2)+Z*depth,c+Z*depth,b+Z*depth);
                }
            }

            Transform Bake(string name)
            {
                if(vertices.Count>65534 || vertices.Count==0)
                    throw new InvalidOperationException("Freight mesh size: "+name);
                var mesh=owner.Keep(new Mesh {name=name});
                mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetTangents(tangents);
                mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
                var g=Node(owner.root,name);
                g.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=g.AddComponent<MeshRenderer>();
                r.sharedMaterial=finish;
                r.shadowCastingMode=ShadowCastingMode.Off;
                r.reflectionProbeUsage=ReflectionProbeUsage.Simple;
                mesh.UploadMeshData(true);
                vertices.Clear(); normals.Clear(); tangents.Clear(); uv.Clear(); triangles.Clear();
                return g.transform;
            }

            // Use the same cut-brass stroke alphabet as the upper gallery.
            readonly Dictionary<char,string> Alphabet=new Dictionary<char,string>{
                {'A',"07104057 1444"}, {'B',"07004051524303 4354564707"},
                {'C',"501001061757"}, {'D',"07003051563707"}, {'E',"50000757 0343"},
                {'F',"500007 0343"}, {'G',"501001061747565343"}, {'H',"0007 5057 0353"},
                {'I',"1050 3037 1757"}, {'J',"00505647170605"}, {'K',"0007 5005 2357"},
                {'L',"000757"}, {'M',"0700235057"}, {'N',"07005750"}, {'O',"104051564717060110"},
                {'P',"07004051524303"}, {'Q',"104051564717060110 3457"}, {'R',"07004051524303 2357"},
                {'S',"50100102134354564707"}, {'T',"0050 3037"}, {'U',"000617475650"},
                {'V',"00273750"}, {'W',"00061723475650"}, {'X',"0057 0750"}, {'Y',"002450 2427"},
                {'Z',"00500757"}, {'0',"104051564717060110 0651"}, {'1',"123037 1757"}, {'2',"01104051520757"},
                {'3',"004051524333 4354564707"}, {'4',"400454 4047"}, {'5',"5000034354564707"},
                {'6',"40100106174756544303"}, {'7',"005017"}, {'8',"104051524313020110 134354564717060513"},
                {'9',"17475651401001021353"}, {'&',"574312112031320506174754"}, {'/',"0750"},
                {'-',"0353"}, {'<',"300337 0353"}, {'>',"205327 0353"}, {'+',"0353 3036"}
            };

            void Letter(string text,Vector3 c,Vector3 right,float h,float span,int mat)
            {
                float pitch=Mathf.Min(h*.89f,span/text.Length);
                float w=pitch*.73f, radius=Mathf.Min(h*.108f,pitch*.136f);
                var n=Vector3.Cross(Y,right);
                for(int i=0;i<text.Length;i++)
                {
                    if (!Alphabet.TryGetValue(text[i],out var glyph)) continue;
                    var a=c+right*((i-(text.Length-1)*.5f)*pitch-w*.5f)+Y*(h*.5f);
                    Vector3 last=Vector3.zero;
                    bool inked=false;
                    for(int j=0;j<glyph.Length;)
                    {
                        if(glyph[j]==' ') { j++; inked=false; continue; }
                        var b=a+right*((glyph[j++]-'0')*w*.2f)-Y*((glyph[j++]-'0')*h/7);
                        if(inked)
                        {
                            var v=(b-last).normalized;
                            Panel(mat,(b+last)*.5f,b-last+v*(radius*.85f),Vector3.Cross(v,n)*radius);
                        }
                        last=b; inked=true;
                    }
                }
            }

            void Front(int mat,float x,float y,float z,float w,float h) =>
                Panel(mat,V(x,y,z),-X*w,Y*h);

            void Track(float z)
            {
                // Separate the rail bed from the rubber sill beneath it.
                B(black,11f,.005f,z,2.365f,.010f,.039f);
                for(int sign=-1;sign<=1;sign+=2)
                    B(nickel,11f,.006f,z+.020f*sign,2.365f,.012f,.009f);
            }

            void Fixed()
            {
                // Cast reveal returns close the wall penetration behind the
                // tracks; a pocket, not a flat facade, accepts the folded pair.
                for(int s=-1;s<=1;s+=2)
                {
                    B(iron,11f+1.25f*s,1.225f,12.381f,.16f,2.45f,.237f);
                    B(black,11f+1.92f*s,1.22f,12.635f,.077f,2.44f,.29f);
                    B(iron,11f+1.563f*s,1.56f,12.78f,.786f,3.12f,.039f);
                    // The stainless edge folds past the enamel shoulder by 2 mm.
                    B(steel,11f+1.180f*s,1.243f,12.80f,.024f,2.486f,.026f);
                    B(brass,11f+1.233f*s,1.219f,12.815f,.074f,2.438f,.037f);
                    B(black,11f+1.284f*s,1.209f,12.813f,.018f,2.418f,.029f);
                    B(basecoat,11f+1.392f*s,1.22f,12.810f,.187f,2.44f,.021f);
                    B(nickel,11f+1.89f*s,1.505f,12.81f,.034f,3.01f,.034f);
                    B(black,11f+1.718f*s,1.246f,12.803f,.28f,2.437f,.012f);
                    B(pine,11f+1.718f*s,1.392f,12.812f,.243f,2.094f,.009f);
                    for(int i=0;i<13;i++)
                    {
                        float y=.52f+.122f*i;
                        Front(steel,11f+1.717f*s,y,12.823f,.18f,.033f);
                        Front(black,11f+1.717f*s,y-.01f,12.826f,.18f,.021f);
                    }
                    B(rubber,11f+1.551f*s,.152f,12.836f,.733f,.304f,.042f);
                    B(steel,11f+1.551f*s,.252f,12.856f,.72f,.018f,.013f);
                    foreach(float y in new[]{.33f,1.24f,2.30f})
                        Disk(nickel,V(11f+1.234f*s,y,12.832f),.012f,.006f,8);
                    B(black,11f+s*1.398f,2.134f,12.828f,.133f,.292f,.029f);
                    for(int i=0;i<3;i++)
                        Disk(i==0?jade:i==1?dim:rubber,V(11f+s*1.398f,2.206f-i*.072f,12.843f),.022f,.009f,12);
                }
                B(iron,11f,2.778f,12.597f,3.92f,.704f,.195f);
                B(rubber,11f,2.813f,12.74f,3.903f,.43f,.122f);
                B(steel,11f,3.084f,12.703f,3.923f,.15f,.436f);
                B(brass,11f,3.17f,12.712f,3.954f,.042f,.443f);
                B(black,11f,2.487f,12.743f,2.346f,.092f,.141f);
                B(iron,11f,2.455f,12.808f,2.346f,.045f,.198f);
                B(cream,11f,2.434f,12.864f,1.953f,.011f,.078f);
                B(brass,11f,2.469f,12.897f,2.366f,.017f,.033f);
                // A drive belt glimpsed through the missing inspection panel.
                B(black,11f,2.621f,12.79f,2.341f,.187f,.028f);
                foreach(float y in new[]{2.540f,2.701f})
                    B(steel,11f,y,12.825f,1.732f,.012f,.021f);
                Disk(iron,V(11.864f,2.62f,12.801f),.087f,.037f,20);
                Disk(nickel,V(11.864f,2.62f,12.838f),.035f,.009f,12);
                for(int s=-1;s<=1;s+=2)
                {
                    B(iron,11f+s*1.059f,2.617f,12.829f,.167f,.179f,.053f);
                    B(ochre,11f+s*1.059f,2.615f,12.866f,.098f,.119f,.036f);
                    B(black,11f+s*.817f,2.862f,12.818f,.641f,.204f,.059f);
                    for(int i=-3;i<=3;i++)
                        Front(steel,11f+s*.817f+i*.078f,2.865f,12.85f,.027f,.137f);
                }
                // The imported landing covers only the old indicator and sill.
                if(owner.service==null)
                {
                    B(steel,11f,2.872f,12.823f,.887f,.296f,.073f);
                    B(black,11f,2.872f,12.862f,.838f,.247f,.025f);
                    Letter("G",V(11f,2.87f,12.879f),-X,.164f,.19f,amber);
                    for(int s=-1;s<=1;s+=2)
                    {
                        var a=V(11f+.277f*s,2.889f,12.879f);
                        Front(amber,a.x,a.y,12.879f,.024f,.104f);
                        Panel(amber,a+V(.027f,-.031f,0),V(-.076f,-.077f,0),V(-.017f,.017f,0));
                        Panel(amber,a+V(-.027f,-.031f,0),V(-.076f,.077f,0),V(.017f,.017f,0));
                    }
                    B(rubber,11f,.004f,12.595f,2.358f,.008f,.376f);
                    Track(12.566f); Track(12.654f);
                    B(steel,11f,.006f,12.738f,2.348f,.012f,.109f);
                    B(brass,11f,.006f,12.80f,2.348f,.012f,.015f);
                }
            }

            void Drive()
            {
                Disk(iron,Vector3.zero,.086f,.024f,24);
                Disk(brass,Z*.024f,.069f,.005f,20);
                Disk(black,Z*.029f,.047f,.005f,16);
                Disk(nickel,Z*.034f,.017f,.006f,12);
                for(int i=0;i<4;i++)
                {
                    float a=i*Mathf.PI*.5f;
                    var axis=V(Mathf.Sin(a),Mathf.Cos(a),0);
                    Panel(nickel,axis*.04f+Z*.035f,Vector3.Cross(axis,Z)*-.015f,axis*.046f);
                }
                Front(ochre,0,.055f,.037f,.023f,.031f);
            }

            void Dials()
            {
                // Solid mounted swipe reader; centred on the former hall
                // interact point even though it rides the wider leading leaf.
                B(black,11f,1.35f,12.70f,.235f,.491f,.067f);
                B(brass,11f,1.35f,12.737f,.213f,.464f,.015f);
                B(rubber,11f,1.35f,12.749f,.184f,.433f,.014f);
                Letter("B1",V(11f,1.477f,12.758f),-X,.075f,.157f,amber);
                Front(steel,11f,1.344f,12.758f,.129f,.074f);
                Front(black,11f,1.344f,12.76f,.103f,.054f);
                Front(jade,11f,1.224f,12.759f,.107f,.012f);
                for(int s=-1;s<=1;s+=2)
                    Disk(nickel,V(11f+s*.069f,1.17f,12.756f),.007f,.003f,8);
            }

            void Leaf(int s,bool lead)
            {
                // Behind each leading plate, a narrower plane of tracks is
                // offset from the wall. The fully stacked leaves fit the return.
                float seam=10.85f, w=s>0?.67f:.52f;
                float x=seam+s*(lead?.5f:1.5f)*w;
                float z=lead?12.65f:12.563f;
                float front=z+.031f;
                B(iron,x,1.223f,z,w,2.419f,.062f);
                // A flexible 27 mm sweep closes the dogleg between the two
                // tracks. Without it, a grazing view can see between leaves.
                if(!lead)
                    B(rubber,x-s*(w*.5f-.001f),1.223f,12.6065f,.012f,2.419f,.027f);
                B(s<0?steel:basecoat,x,1.241f,front+.003f,w-.028f,2.324f,.006f);
                Front(lead?steel:basecoat,x,1.30f,front+.007f,w-.052f,2.123f);
                Front(lead?olive:teal,x,1.155f,front+.009f,w-.059f,.519f);
                Front(iron,x,1.146f,front+.010f,w-.068f,.451f);
                Front(brass,x,.875f,front+.010f,w-.062f,.012f);
                Front(nickel,x,1.438f,front+.010f,w-.062f,.012f);
                B(rubber,x,.122f,front+.008f,w-.032f,.18f,.015f);
                Front(steel,x,.132f,front+.017f,w-.069f,.111f);
                for(int i=0;i<5;i++)
                    Front(iron,x,.089f+i*.018f,front+.018f,w-.085f,.006f);
                for(int k=-1;k<=1;k+=2)
                {
                    Front(nickel,x+k*(w*.5f-.03f),1.254f,front+.011f,.011f,1.998f);
                    foreach(float y in new[]{.323f,.813f,1.65f,2.258f})
                        Disk(iron,V(x+k*(w*.5f-.065f),y,front+.008f),.0095f,.004f,8);
                }
                if(lead)
                {
                    B(rubber,seam+s*.009f,1.217f,front+.012f,.018f,2.403f,.014f);
                    Front(black,x,2.012f,front+.016f,w-.082f,.454f);
                    Front(ochre,x,2.012f,front+.017f,w-.099f,.423f);
                    Front(pine,x,2.012f,front+.018f,w-.119f,.398f);
                    Letter(s>0?"B":"1",V(x,2.013f,front+.021f),-X,.283f,.37f,cream);
                    if(s>0) Dials();
                    else
                    {
                        Front(black,x,1.217f,front+.016f,.343f,.18f);
                        Letter(L10n.T("STAFF", "STAF"),V(x,1.255f,front+.018f),-X,.052f,.282f,chalk);
                        Letter(L10n.T("ONLY", "SAHAJA"),V(x,1.173f,front+.018f),-X,.052f,.282f,amber);
                    }
                }
                else
                {
                    for(int i=0;i<6;i++)
                    {
                        Front(iron,x,2.214f-i*.073f,front+.011f,w*.68f,.048f);
                        Front(black,x,2.206f-i*.073f,front+.012f,w*.65f,.031f);
                    }
                    for(int j=-1;j<=1;j+=2)
                    {
                        var a=V(x-s*.04f,1.17f+j*.054f,front+.015f);
                        var r=V(-.142f,s*j*.116f,0);
                        Panel(ochre,a,r,Vector3.Cross(r,Z).normalized*.033f);
                    }
                }
                // Scuffing is sparse and asymmetric, not a repeated strip.
                for(int k=0;k<13;k++)
                {
                    float a=((k*11+(lead?3:5)+s*7+37)%29)*.029f-.40f;
                    float y=.303f+.043f*((k*7+13*s+25)%12);
                    Panel(k%4==0?rust:iron,V(x+w*a,y,front+.013f),
                        -X*(.028f+(k%3)*.023f)+Y*(.007f*((k%5)-2)),Y*.004f);
                }
            }

            void Cabin()
            {
                // Car plinth bridges the actual south edge of the concourse.
                // No floor mesh is laid over the mall's terrazzo.
                B(iron,11f,-.046f,11.277f,2.81f,.092f,2.445f);
                B(black,11f,1.233f,10.075f,2.82f,2.485f,.076f);
                B(black,11f,2.514f,11.235f,2.82f,.093f,2.385f);
                for(int i=-2;i<=2;i++)
                {
                    float x=11f+i*.546f;
                    B(i==1?basecoat:steel,x,1.231f,10.132f,.533f,2.405f,.031f);
                    Front(i%2==0?iron:basecoat,x,1.602f,10.15f,.471f,1.498f);
                    Front(i==0?steel:basecoat,x,1.621f,10.152f,.418f,1.417f);
                    B(nickel,x-.254f,1.206f,10.153f,.017f,2.19f,.011f);
                    for(int j=0;j<6;j++)
                        Front(black,x,2.283f-.04f*j,10.155f,.365f,.022f);
                    Front(rubber,x,.407f,10.151f,.476f,.63f);
                    B(teal,x,.423f,10.157f,.435f,.545f,.009f);
                    Panel(dirty,V(x,.001f,11.327f),X*.537f,Z*2.275f);
                    for(int k=0;k<5;k++)
                        Panel(iron,V(x-.21f+k*.105f,.002f,11.33f),X*.021f,Z*2.258f);
                }
                // A diagonal swept scuff across the floor connects the rear
                // wheels of the service trolley to the sill.
                for(int i=0;i<34;i++)
                {
                    float k=i*.053f;
                    Panel(i%4==2?steel:black,V(10.34f+.14f*k,.003f,10.524f+k),
                                X*.023f,V(.006f,0,.047f));
                }
                B(black,11f,.85f,10.17f,2.764f,.14f,.053f);
                B(nickel,11f,.899f,10.199f,2.76f,.018f,.019f);
                B(brass,11f,.78f,10.178f,2.769f,.012f,.024f);
                B(rubber,11f,.083f,10.174f,2.762f,.154f,.035f);
                B(black,11.935f,1.67f,10.169f,.509f,.345f,.026f);
                Front(ochre,11.935f,1.67f,10.185f,.469f,.295f);
                Letter("1200",V(11.935f,1.729f,10.187f),-X,.090f,.41f,black);
                Letter("KG",V(11.935f,1.608f,10.187f),-X,.063f,.326f,black);
                for(int s=-1;s<=1;s+=2)
                {
                    float x=11f+s*1.376f;
                    B(black,x,1.213f,11.25f,.056f,2.528f,2.435f);
                    for(int j=0;j<5;j++)
                    {
                        float z=10.35f+j*.446f;
                        B(j==3?steel:iron,x-s*.035f,1.225f,z,.027f,2.393f,.429f);
                        B(basecoat,x-s*.053f,1.60f,z,.019f,1.325f,.378f);
                        B(nickel,x-s*.058f,1.61f,z-.192f,.011f,1.337f,.014f);
                        B(steel,x-s*.053f,.431f,z,.019f,.658f,.387f);
                    }
                    B(rubber,x-s*.063f,.833f,11.238f,.049f,.146f,2.167f);
                    B(nickel,x-s*.089f,.899f,11.248f,.011f,.017f,2.142f);
                    B(brass,x-s*.066f,.764f,11.24f,.051f,.018f,2.18f);
                    B(rubber,x-s*.065f,.087f,11.24f,.056f,.168f,2.183f);
                    B(iron,11f+1.17f*s,1.675f,10.166f,.105f,1.432f,.071f);
                    B(mint,11f+1.17f*s,1.675f,10.208f,.048f,1.362f,.020f);
                    foreach(float y in new[]{1.10f,1.723f,2.28f})
                        B(black,11f+1.17f*s,y,10.225f,.091f,.022f,.019f);
                    B(steel,11f+.71f*s,2.447f,11.29f,.196f,.057f,2.009f);
                    B(mint,11f+.71f*s,2.414f,11.29f,.123f,.015f,1.946f);
                    for(int i=0;i<4;i++)
                        B(iron,11f+.71f*s,2.394f,10.545f+i*.49f,.216f,.024f,.025f);
                }
                for(int i=0;i<9;i++)
                    B(iron,11f,2.424f,10.45f+i*.22f,.923f,.083f,.018f);
                // Elevator controls use a red emergency button, printed
                // floor legends and a worn stainless backing plate.
                B(nickel,10.038f,1.555f,10.175f,.229f,.926f,.029f);
                Front(black,10.038f,1.835f,10.191f,.169f,.182f);
                Letter("G",V(10.038f,1.84f,10.194f),-X,.089f,.126f,amber);
                for(int i=0;i<3;i++)
                {
                    float y=1.626f-i*.165f;
                    Disk(black,V(10.038f,y,10.19f),.054f,.013f,12);
                    Disk(i==2?red:i==0?jade:steel,V(10.038f,y,10.203f),.038f,.013f,12);
                }
                // Stationary wheel chocks and wheeled parcel cage at the rear.
                // The central axis stays clear for the rig and trailing cloth.
                for(int i=0;i<2;i++)
                {
                    float x=11.724f+i*.414f;
                    Disk(rubber,V(x,.071f,10.533f),.070f,.038f,12);
                    Disk(steel,V(x,.071f,10.571f),.03f,.006f,12);
                    B(iron,x,.125f,10.536f,.048f,.144f,.067f);
                }
                B(iron,11.93f,.18f,10.41f,.604f,.064f,.393f);
                B(clay,11.923f,.368f,10.399f,.512f,.31f,.314f);
                Front(ochre,11.924f,.37f,10.558f,.055f,.295f);
                Front(chalk,11.80f,.408f,10.559f,.124f,.067f);
                for(int i=0;i<8;i++)
                    B(steel,11.66f+.077f*i,.532f,10.602f,.011f,.665f,.013f);
                foreach(float y in new[]{.318f,.483f,.65f,.863f})
                    B(nickel,11.93f,y,10.613f,.579f,.017f,.016f);
                for(int s=-1;s<=1;s+=2)
                {
                    B(steel,11.93f+s*.286f,.545f,10.391f,.019f,.713f,.025f);
                    B(steel,11.93f+s*.286f,.863f,10.425f,.016f,.023f,.396f);
                }
            }

            public void Build()
            {
                finish=owner.Keep(new Material(shader){name="G04 / freight enamel"});
                finish.SetColor("_BaseColor",Color.white);
                finish.SetFloat("_Metallic",.25f);
                finish.SetFloat("_Smoothness",.44f);
                Fixed(); Bake("Frame");
                Drive(); owner.drive=Bake("Drive");
                owner.drive.localPosition=V(10.25f,2.62f,12.81f);
                if(owner.service!=null)
                {
                    owner.innerWest=owner.service.Leaf(0);
                    owner.returnWest=owner.service.Leaf(1);
                    owner.innerEast=owner.service.Leaf(2);
                    owner.returnEast=owner.service.Leaf(3);
                }
                else
                {
                    Leaf(-1,true); owner.innerWest=Bake("InnerWest");
                    Leaf(-1,false); owner.returnWest=Bake("ReturnWest");
                    Leaf(1,true); owner.innerEast=Bake("InnerEast");
                    Leaf(1,false); owner.returnEast=Bake("ReturnEast");
                }
                Cabin(); owner.cabin=Bake("Cabin");
                Palette();
            }
        }
    }
}
