// LAST SHUTTER | West food counters. Units: metres. All geometry is local to
// the display, facing +Z. Repeated stock is batched by product, not by piece.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LastShutter
{
    public static class ShopStockWestOuter
    {
        public static bool Build(Transform parent, string key)
        {
            bool cinema = key == "Gsc" || key == "GSC";
            if (!cinema && key != "SushiKing" && key != "Nandos") return false;
            var print = Resources.Load<Texture2D>("ShopStock/WestOuter/FoodPrint");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!parent || !shader || !print) throw new InvalidOperationException("Incomplete food display: " + key);
            var owned = new List<Object>(10);
            var sceneId = parent.gameObject.scene.handle;
            void Release(Scene scene)
            {
                if (scene.handle != sceneId) return;
                SceneManager.sceneUnloaded -= Release;
                foreach (var asset in owned) if (asset) Object.Destroy(asset);
                owned.Clear();
            }
            SceneManager.sceneUnloaded += Release;
            var display = new Counter(parent, key, shader, print, owned);
            if (cinema) display.Cinema();
            else if (key == "SushiKing") display.Sushi();
            else display.Grill();
            return true;
        }

        sealed class Counter
        {
            const float Top = .875f, Rail = 1.125f, Front = .162f, Back = -.182f;
            const float Tau = 2f * Mathf.PI;
            readonly Transform parent;
            readonly List<Object> owned;
            readonly Material mat, glaze;
            readonly List<Vector3> pos = new List<Vector3>(8192);
            readonly List<Vector3> norm = new List<Vector3>(8192);
            readonly List<Vector2> uv = new List<Vector2>(8192);
            readonly List<int> idx = new List<int>(12288);
            readonly System.Random rng = new System.Random(93042);
            float Rand(float low, float high) => low + (float)rng.NextDouble() * (high - low);
            static Vector3 P(float x, float y, float z) => new Vector3(x,y,z);

            public Counter(Transform parent, string key, Shader shader, Texture2D print, List<Object> owned)
            {
                this.parent = parent;
                this.owned = owned;
                mat = new Material(shader) { name = key + " | paper, timber and dry stock" };
                mat.SetTexture("_BaseMap", print);
                mat.SetColor("_BaseColor", Color.white);
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", print);
                mat.SetColor("_EmissionColor", Color.white * .115f);
                mat.SetFloat("_Smoothness", .28f);
                glaze = new Material(mat) { name = key + " | glazed ceramics and bottles" };
                glaze.SetFloat("_Smoothness", .57f);
                owned.Add(mat); owned.Add(glaze);
            }
            void Emit(string title, bool glossy = false)
            {
                var mesh = new Mesh { name = title };
                owned.Add(mesh);
                mesh.SetVertices(pos); mesh.SetNormals(norm); mesh.SetUVs(0, uv);
                mesh.SetTriangles(idx,0);
                var go = new GameObject(title) { layer = 8 };
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = glossy ? glaze : mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                mesh.UploadMeshData(true);
                pos.Clear(); norm.Clear(); uv.Clear(); idx.Clear();
            }

            // FoodPrint has 4 rows of 16 pigments and 6 rows of 4 wrapper designs.
            static Vector2 Ink(int k) => new Vector2((k%16+.5f)/16f, 1f-(k/16+.5f)/16f);
            static Vector2 Print(int k, float u, float v) =>
                new Vector2((k%4*256+4+248*u)/1024f, 1f-(256+k/4*128+124-120*v)/1024f);
            void Add(Vector3 p, Vector3 n, Vector2 t)
            {
                idx.Add(pos.Count); pos.Add(p); norm.Add(n); uv.Add(t);
            }
            void Close()
            {
                int i = pos.Count-4;
                idx.Add(i); idx.Add(i+2);
            }
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int k)
            {
                Vector3 n = (Vector3.Cross(b-a,d-a)*1000f).normalized;
                var t = Ink(k);
                Add(a,n,t); Add(b,n,t); Add(c,n,t); Add(d,n,t); Close();
            }
            void Tri(Vector3 a, Vector3 b, Vector3 c, int k)
            {
                var n = (Vector3.Cross(b-a,c-a)*1000f).normalized;
                var t = Ink(k);
                Add(a,n,t); Add(b,n,t); Add(c,n,t);
            }
            // +X is screen left for a camera looking down -Z. The UV's first
            // column goes on that edge, including on the curved paper sleeves.
            void Card(Vector3 p, float width, float height, int k)
            {
                var x = Vector3.right * (width*.5f);
                var y = Vector3.up * (height*.5f);
                var n = Vector3.forward;
                Add(p+x-y,n,Print(k,0,0)); Add(p+x+y,n,Print(k,0,1));
                Add(p-x+y,n,Print(k,1,1)); Add(p-x-y,n,Print(k,1,0)); Close();
            }
            void Box(Vector3 p, float w, float h, float d, int k, float roll=0, float yaw=0)
            {
                var q = Quaternion.Euler(0,yaw,roll);
                var x = q * P(.5f*w,0,0);
                var y = q * P(0,.5f*h,0);
                var z = q * P(0,0,.5f*d);
                Quad(p-x-y+z,p+x-y+z,p+x+y+z,p-x+y+z,k);
                Quad(p+x-y-z,p-x-y-z,p-x+y-z,p+x+y-z,k);
                Quad(p+x-y+z,p+x-y-z,p+x+y-z,p+x+y+z,k);
                Quad(p-x-y-z,p-x-y+z,p-x+y+z,p-x+y-z,k);
                Quad(p-x+y+z,p+x+y+z,p+x+y-z,p-x+y-z,k);
                Quad(p-x-y-z,p+x-y-z,p+x-y+z,p-x-y+z,k);
            }
            static Vector3 Rad(float a) => P(Mathf.Sin(a),0,Mathf.Cos(a));
            void Sleeve(Vector3 p, float r, float rt, float h, int print, float arc=1.18f)
            {
                for (int i=0;i<10;i++)
                {
                    float a = (float)i/10, b = (i+1f)/10;
                    var l = Rad(arc*(1-2*a)); var m = Rad(arc*(1-2*b));
                    Add(p+l*r,l,Print(print,a,0)); Add(p+l*rt+Vector3.up*h,l,Print(print,a,1));
                    Add(p+m*rt+Vector3.up*h,m,Print(print,b,1)); Add(p+m*r,m,Print(print,b,0)); Close();
                }
            }
            // Radius/height profiles; inward slopes make visible lips and wells.
            void Turn(Vector3 p, int sides, int k, params float[] profile)
            {
                var t = Ink(k);
                for (int j=0;j<profile.Length-2;j+=2)
                {
                    float r=profile[j], y=profile[j+1], s=profile[j+2], h=profile[j+3];
                    for (int i=0;i<sides;i++)
                    {
                        var a = Rad(i*Tau/sides); var b = Rad((i+1)*Tau/sides);
                        var u = Vector3.up;
                        var an=(a*(h-y)+u*(r-s)).normalized;
                        var bn=(b*(h-y)+u*(r-s)).normalized;
                        Add(p+a*r+u*y,an,t);
                        if (r>0) Add(p+b*r+u*y,bn,t);
                        Add(p+b*s+u*h,bn,t);
                        if (s>0) Add(p+a*s+u*h,an,t);
                        if (s>0 && r>0) Close();
                    }
                }
            }
            // Elliptical surfaces with smooth, inverse-scale-correct normals.
            void Oval(Vector3 p, float x, float y, float z, int k, int sides=10, int rows=5, float yaw=0)
            {
                var q = Quaternion.Euler(0,yaw,0); var t = Ink(k);
                void V(int i, int j)
                {
                    float phi = (j/(float)rows-.5f)*Mathf.PI;
                    var d = Rad(i*Tau/sides)*Mathf.Cos(phi)+Vector3.up*Mathf.Sin(phi);
                    Add(p+q*P(d.x*x,d.y*y,d.z*z), q*P(d.x/x,d.y/y,d.z/z).normalized,t);
                }
                for (int j=0;j<rows;j++) for (int i=0;i<sides;i++)
                {
                    V(i,j); if (j>0) V(i+1,j);
                    V(i+1,j+1); if (j<rows-1) V(i,j+1);
                    if (j>0 && j<rows-1) Close();
                }
            }
            void Plate(Vector3 p, int k, int accent)
            {
                Turn(p,24,k, .089f,0, .094f,.006f, .138f,.022f, .138f,.027f, .094f,.013f, 0,.013f);
                Turn(p,24,accent, .135f,.0264f, .1382f,.0274f);
            }
            void Furniture(int brand, int body, int trim, int fluting, int topcoat, int[] cards)
            {
                Box(P(0,.127f,0),2.98f,.11f,.59f,0);
                Box(P(0,.50f,0),3.02f,.65f,.63f,body);
                for (int i=-16;i<=16;i++)
                    Box(P(i*.09f,.497f,.321f),.052f,.603f,.012f,fluting);
                Box(P(0,.20f,.328f),3.02f,.012f,.012f,trim);
                Box(P(0,.74f,.329f),3.02f,.013f,.012f,trim);
                Box(P(0,.465f,.338f),.682f,.344f,.018f,trim);
                Card(P(0,.465f,.348f),.658f,.323f,brand);
                Box(P(0,.8305f,0),3.08f,.061f,.70f,1);
                Box(P(0,.868f,0),3.09f,.014f,.71f,topcoat);
                Box(P(0,.989f,Back),2.98f,.228f,.286f,body);
                Box(P(0,1.114f,Back),3.02f,.022f,.31f,trim);
                for (int i=0;i<5;i++)
                {
                    float x=(2-i)*.56f;
                    Box(P(x,.781f,.351f),.249f,.126f,.012f,0);
                    Card(P(x,.781f,.358f),.24f,.117f,cards[i]);
                }
                Emit("Counter - " + mat.name);
            }

            // KAITEN: rice is built up with separate grains along its silhouette.
            void Nigiri(Vector3 p, bool egg, bool sample=false)
            {
                Oval(p+P(0,.019f,0),.048f,.021f,.026f,9,9,4);
                if (!sample)
                {
                    for (int i=0;i<12;i++)
                    {
                        float a = i*Tau/12;
                        var g = Rad(a);
                        Oval(p+P(.046f*g.x,Rand(.013f,.025f),.024f*g.z),.005f,.004f,.003f,i%3==0?4:8,4,2,-a*Mathf.Rad2Deg);
                    }
                }
                if (egg)
                {
                    Box(p+P(0,.043f,0),.098f,.021f,.052f,26);
                    Box(p+P(0,.053f,0),.096f,.007f,.050f,23);
                    Box(p+P(0,.030f,0),.021f,.055f,.054f,13);
                }
                else
                {
                    // Curved salmon topping with diagonal pale fat seams.
                    Oval(p+P(0,.037f,0),.055f,.011f,.029f,10,12,6);
                    for(int i=-2;i<=2;i++)
                    {
                        Vector3 Seam(int j, float e)
                        {
                            float v = j*.008f, u=i*.014f+v*.38f+e;
                            float w = Mathf.Sqrt(Mathf.Max(0,1-u*u/.003025f-v*v/.000841f));
                            return p+P(u,.0374f+.011f*w,v);
                        }
                        for(int j=-2;j<2;j++)
                            Quad(Seam(j,-.0015f),Seam(j+1,-.0015f),Seam(j+1,.0015f),Seam(j,.0015f),11);
                    }
                }
            }
            void Roll(Vector3 p, int filling)
            {
                Turn(p,12,13,.029f,0,.03f,.055f,.026f,.055f);
                Turn(p,12,8,.026f,.055f,.013f,.055f);
                Turn(p,8,filling,.013f,.055f,.013f,.057f,0,.057f);
                Box(p+P(.006f,.057f,.004f),.008f,.004f,.011f,15,0,14);
                for(int i=0;i<6;i++)
                    Oval(p+Rad(i*Tau/6)*.020f+P(0,.055f,0),.0034f,.002f,.002f,9,4,2,i*33f);
            }
            void TeaTin(Vector3 p)
            {
                Turn(p,14,51,.05f,0,.053f,.006f,.053f,.155f,.051f,.171f,0,.171f);
                Turn(p,14,20,.054f,.145f,.054f,.161f,.05f,.169f,0,.169f);
                Sleeve(p+P(0,.045f,0),.054f,.054f,.064f,5);
            }
            public void Sushi()
            {
                Furniture(0,25,20,2,4,new[]{1,2,3,4,5});
                foreach (int type in new[]{0,1,2})
                {
                    var p=P(1.12f-.56f*type,Top,Front);
                    Plate(p,type==0?16:type==1?24:18,8);
                    for (int i=0;i<4;i++)
                    {
                        if (type==1)
                            Roll(p+P((i%2-.5f)*.067f,.013f,(i/2-.5f)*.069f),i%2==0?10:14);
                        else
                            Nigiri(p+P((i%2-.5f)*.111f,.013f,(i/2-.5f)*.063f),type==2);
                    }
                    // Off-centre rosette of pickled ginger and a dab of wasabi.
                    for (int i=0;i<4;i++)
                        Oval(p+P(-.035f+i*.012f,.023f,-.09f+i*.003f),.016f,.006f,.011f,52,6,3,i*24);
                    Oval(p+P(.047f,.023f,-.08f),.016f,.012f,.016f,15,8,4);
                    for(int j=0;j<2;j++) Box(p+P(.194f+j*.015f,.005f,0),.009f,.009f,.237f,4,0,7);
                    Emit(type==0 ? "Product - Salmon nigiri" : type==1 ? "Product - Cucumber and salmon maki" : "Product - Tamago nigiri",true);
                }
                for(int i=-1;i<=1;i++)
                {
                    var p=P(-.56f+i*.129f,Top,Front+(i==0?.025f:-.022f));
                    Turn(p,14,21,.045f,0,.055f,.013f,.054f,.075f,.029f,.137f,.028f,.158f);
                    Turn(p,14,24,.03f,.15f,.043f,.16f,.043f,.177f,.03f,.182f,0,.182f);
                    Box(p+P(0,.17f,0),.11f,.013f,.018f,24);
                    Sleeve(p+P(0,.018f,0),.056f,.0555f,.053f,4);
                }
                Emit("Product - Shoyu table dispensers",true);
                for(int i=-1;i<=1;i++)
                {
                    TeaTin(P(-1.12f+.119f*i, Top, Front-.014f));
                    TeaTin(P(-1.12f+.119f*i, Rail, Back));
                }
                Emit("Product - Matcha tins",true);
                for (int i=0;i<3;i++)
                {
                    var p=P((i-1)*.515f,Rail,Back);
                    Box(p+P(0,.008f,0),.39f,.016f,.238f,0);
                    for(int j=-1;j<=1;j+=2)
                    {
                        Box(p+P(j*.19f,.029f,0),.01f,.048f,.235f,25);
                        Box(p+P(0,.029f,j*.115f),.372f,.048f,.009f,25);
                    }
                    Box(p+P(.065f,.027f,0),.007f,.04f,.222f,25);
                    Box(p+P(.129f,.026f,0),.114f,.04f,.007f,25);
                    Nigiri(p+P(-.119f,.016f,.032f),true,true);
                    Nigiri(p+P(-.002f,.016f,.032f),false,true);
                    for (int j=0;j<3;j++) Roll(p+P(-.133f+j*.074f,.016f,-.049f),10+j*2);
                    Turn(p+P(.125f,.016f,.056f),10,8,.032f,0,.047f,.034f,.041f,.034f);
                    Turn(p+P(.125f,.016f,.056f),10,21,.041f,.034f,0,.034f);
                    Oval(p+P(.129f,.03f,-.049f),.04f,.02f,.039f,15,8,4);
                    for(int j=0;j<2;j++) Box(p+P(-.033f,.059f,.096f-j*.012f),.275f,.009f,.009f,4);
                }
                Emit("Product - Bento assortment with soy dip",true);
                for(int i=-1;i<=1;i++)
                {
                    var p=P(1.12f+.147f*i,Rail,Back);
                    Turn(p,16,25,.036f,0,.037f,.013f,.060f,.038f,.069f,.078f,.064f,.081f);
                    Turn(p,16,40,.064f,.081f,0,.081f);
                    for(int j=0;j<6;j++) Box(p+Rad(j*Tau/6)*.035f+P(0,.082f,0),.019f,.009f,.015f,j%2==0?9:14,0,j*23);
                }
                Emit("Product - Miso soup with tofu",true);
            }

            void Popcorn(Vector3 p)
            {
                // Scalloped caramel mound, irregularly split kernels, rolled lip.
                Turn(p,24,24,.077f,0,.102f,.212f,.098f,.216f);
                Turn(p,24,25,.098f,.216f,0,.216f);
                for (int i=0;i<24;i+=2)
                {
                    var a=Rad(i*Tau/24); var b=Rad((i+1)*Tau/24); var h=P(0,.212f,0);
                    Quad(p+a*.078f,p+b*.078f,p+h+b*.103f,p+h+a*.103f,8);
                }
                Turn(p,24,8,.102f,.206f,.106f,.209f,.106f,.217f,.099f,.218f);
                Sleeve(p+P(0,.059f,0),.087f,.098f,.093f,7,1.02f);
                Oval(p+P(0,.212f,0),.099f,.042f,.099f,25,14,4);
                for (int i=0;i<66;i++)
                {
                    float d = Mathf.Sqrt((i+.5f)/66);
                    var a=Rad(i*2.4f);
                    var g=p+a*(d*.095f)+P(0,.222f+.035f*Mathf.Sqrt(1-d*d)+Rand(-.005f,.005f),0);
                    int shade = i%5==0 ? 27 : i%3==0 ? 63 : 28;
                    Oval(g,.017f,.015f,.015f,shade,4,2,i*37);
                    Oval(g+a*.009f+P(0,.005f,0),.010f,.012f,.010f,i%4==0?31:28,4,2,i*19);
                }
            }
            void Soda(Vector3 p, float lean)
            {
                Turn(p,16,25,.042f,0,.044f,.004f,.059f,.183f,.063f,.19f);
                Sleeve(p+P(0,.052f,0),.0495f,.0545f,.06f,8);
                Turn(p,16,24,.045f,.011f,.046f,.022f);
                Turn(p,16,8,.062f,.182f,.065f,.185f,.065f,.193f,.055f,.195f,.052f,.201f,0,.201f);
                Turn(p,8,24,.005f,.196f,.005f,.256f,0,.256f);
                Box(p+P(-Mathf.Sin(lean*Mathf.Deg2Rad)*.026f,.277f,0),.009f,.053f,.009f,8,lean);
            }
            public void Cinema()
            {
                Furniture(6,7,53,1,5,new[]{7,8,9,10,11});
                Popcorn(P(.998f,Top,Front)); Popcorn(P(1.241f,Top,Front-.018f));
                Popcorn(P(1.12f,Rail,Back));
                Emit("Product - Caramel popcorn tubs");
                for(int i=-1;i<=1;i++)
                {
                    Soda(P(.56f+i*.14f,Top,Front+i%2*.027f),26+11*i);
                    Soda(P(-1.12f+i*.15f,Rail,Back),-38+8*i);
                }
                Emit("Product - Lidded cola cups with bent straws",true);
                Box(P(0,Top+.006f,Front),.392f,.012f,.243f,25);
                for(int i=-1;i<=1;i+=2)
                {
                    Box(P(.19f*i,Top+.037f,Front),.009f,.065f,.243f,24);
                    Box(P(0,Top+.037f,Front+i*.118f),.38f,.065f,.009f,24);
                }
                Card(P(0,Top+.036f,Front+.124f),.118f,.056f,9);
                for (int j=0;j<2;j++) for(int i=0;i<6;i++)
                {
                    var p=P(-.147f+i*.04f,Top+.012f,Front+(j-.5f)*.09f);
                    var t=Quaternion.Euler(Rand(-26,26),Rand(-27,27),Rand(-16,16));
                    var a=p+t*P(-.037f,0,0); var b=p+t*P(.038f,0,0); var c=p+t*P(.006f,Rand(.096f,.134f),0);
                    var d=t*P(0,0,.004f);
                    int color=(i+j)%2==0?26:23;
                    Tri(a+d,b+d,c+d,color); Tri(c,b,a,31);
                    Quad(a,b,b+d,a+d,39); Quad(b,c,c+d,b+d,39); Quad(c,a,a+d,c+d,39);
                }
                var dip=P(.121f,Top+.012f,Front);
                Turn(dip,16,8,.043f,0,.059f,.072f,.052f,.072f);
                Turn(dip,16,35,.052f,.072f,0,.072f);
                Emit("Product - Nachos and cheese dip");
                for(int j=0;j<3;j++) for(int i=0;i<3;i++)
                {
                    var p=P(-.56f+(i-1)*.141f,Top+.04f+j*.082f,Front-.015f+j*.015f);
                    Box(p,.135f,.081f,.096f,21); Card(p+P(0,0,.049f),.129f,.064f,10);
                    Box(p+P(0,.036f,0),.136f,.007f,.097f,26);
                }
                Emit("Product - Chocolate crunch boxes");
                for(int j=-1;j<=1;j+=2)
                {
                    var p=P(-1.12f,Top,Front+.068f*j);
                    Box(p+P(0,.005f,0),.300f,.01f,.124f,4);
                    foreach(int s in new[]{-1,1})
                    {
                        Box(p+P(0,.022f,s*.061f),.301f,.039f,.005f,24);
                        Oval(p+P(0,.045f,s*.026f),.134f,.039f,.031f,27,14,6);
                    }
                    Oval(p+P(0,.065f,0),.144f,.026f,.025f,44,14,6);
                    for(int i=-6;i<=6;i++)
                    {
                        float u = i*.017f;
                        Box(p+P(u,.092f-.012f*i*i/36f,0),.038f,.005f,.006f,26,0,i%2==0?60:-60);
                    }
                }
                Emit("Product - Mustard hot dogs");
                for(int i=-2;i<=2;i++)
                {
                    var p=P(.52f+i*.104f,Rail,Back);
                    Turn(p,12,18,.038f,0,.046f,.012f,.043f,.063f,.044f,.161f,.04f,.18f,.022f,.2f,.018f,.216f);
                    Turn(p,12,16,.021f,.209f,.021f,.228f,0,.228f);
                    Sleeve(p+P(0,.062f,0),.045f,.046f,.06f,22);
                }
                Emit("Product - Mineral water bottles",true);
                for(int i=0;i<3;i++)
                {
                    var p=P(-.623f+i*.284f,Rail,Back);
                    Box(p+P(0,.07f,0),.265f,.14f,.216f,0);
                    Box(p+P(0,.136f,0),.27f,.012f,.221f,26);
                    Card(p+P(0,.072f,.109f),.218f,.106f,6);
                    for(int j=-1;j<=1;j+=2)
                        Box(p+P(.045f*j,.175f,0),.013f,.084f,.021f,26,j*33f);
                    Box(p+P(0,.209f,0),.054f,.013f,.021f,26);
                }
                Emit("Product - Cinema combo packs");
            }

            void Sauce(Vector3 p, int flavour)
            {
                int color=flavour==0?59:flavour==1?39:32;
                int lid=flavour==0?24:flavour==1?36:26;
                Turn(p,16,color,.033f,0,.042f,.009f,.042f,.137f,.038f,.153f,.022f,.177f,.017f,.19f,.017f,.222f);
                Turn(p,16,lid,.021f,.208f,.022f,.213f,.022f,.232f,.019f,.236f,0,.236f);
                Turn(p,16,4,.0223f,.211f,.0223f,.216f);
                Sleeve(p+P(0,.041f,0),.043f,.043f,.067f,13+flavour,1.37f);
                Turn(p,16,lid,.0425f,.023f,.0425f,.035f);
            }
            void Carry(Vector3 p)
            {
                Box(p+P(0,.065f,0),.272f,.13f,.212f,3);
                Box(p+P(0,.13f,0),.28f,.015f,.22f,4);
                Card(p+P(0,.063f,.107f),.206f,.1f,12);
                for(int i=-1;i<=1;i+=2)
                    Box(p+P(.036f*i,.168f,0),.011f,.074f,.028f,3,i*28);
                Box(p+P(0,.2f,0),.052f,.013f,.028f,3);
            }
            void Chicken(Vector3 p)
            {
                // Rounded thigh, drumstick and bone. Char lines follow the
                // cooked skin instead of floating on a rectangular decal.
                Oval(p+P(-.023f,.043f,0),.089f,.044f,.081f,41,16,8);
                Oval(p+P(.044f,.048f,.02f),.073f,.036f,.043f,42,12,6,24);
                Oval(p+P(.097f,.043f,-.006f),.03f,.014f,.013f,9,8,4,24);
                for(int i=-1;i<=1;i+=2)
                    Oval(p+P(.122f,.044f,-.016f+i*.008f),.013f,.01f,.011f,4,8,4);
                for(int j=-2;j<=2;j++)
                {
                    Vector3 Char(int i, float drift)
                    {
                        float x=j*.023f+.004f*i+drift+Mathf.Sin(i*1.7f+j)*.0014f, z=i*.018f;
                        float y=Mathf.Sqrt(Mathf.Max(0,1-x*x/.007921f-z*z/.006561f));
                        return p+P(x-.023f,.044f+.044f*y,z);
                    }
                    for(int i=-3;i<3;i++)
                        Quad(Char(i,-.0035f),Char(i+1,-.0035f),Char(i+1,.0035f),Char(i,.0035f),j%2==0?43:40);
                }
                for(int i=0;i<11;i++)
                {
                    var a=Rad(i*Tau/11);
                    Oval(p+P(.102f*a.x,.021f,.092f*a.z),.021f,.012f,.013f,i%2==0?36:37,6,3,i*47);
                }
            }
            public void Grill()
            {
                Furniture(12,34,29,47,4,new[]{16,17,13,18,19});
                var entree=P(1.12f,Top,Front);
                Plate(entree,4,51);
                Chicken(entree+P(0,.013f,0));
                Emit("Product - Flame grilled chicken quarter",true);
                foreach (int j in new[]{-1,1})
                {
                    var p=P(.56f+j*.104f, Top, Front);
                    Box(p+P(0,.065f,0),.161f,.13f,.106f,59);
                    Box(p+P(0,.12f,-.049f),.16f,.082f,.008f,24);
                    Card(p+P(0,.071f,.054f),.14f,.068f,17);
                    for(int i=0;i<22;i++)
                    {
                        float x=(i%7-3)*.019f;
                        float h=Rand(.105f,.179f);
                        Box(p+P(x,.088f+h*.5f,-.037f+(i/7)*.023f),.016f,h,.016f,i%3==0?27:60,
                            -x*165+Rand(-8,8),Rand(-16,16));
                    }
                }
                Emit("Product - Peri salted chips");
                for(int i=0;i<3;i++)
                {
                    Sauce(P(.118f-i*.118f,Top,Front),i);
                    Sauce(P(1.242f-i*.119f,Rail,Back),i);
                    Sauce(P(.671f-i*.12f,Rail,Back),i);
                    Emit(i==0?"Product - Hot peri-peri sauce":i==1?"Product - Lemon and herb peri-peri":"Product - Garlic peri-peri",true);
                }
                var plate=P(-.56f,Top,Front);
                Plate(plate,4,36);
                for(int j=0;j<2;j++)
                {
                    var p=plate+P(0,.051f,j==0?-.043f:.043f);
                    Oval(p,.102f,.034f,.034f,27,12,5);
                    for(int k=0;k<10;k++) for(int i=0;i<9;i++)
                    {
                        // The underside sits against the plate; omit both buried rows.
                    if (i==4 || i==5) continue;
                    float a=(i+k*.045f)*Tau/9;
                        var c=p+P((k-4.5f)*.019f,Mathf.Cos(a)*.031f,Mathf.Sin(a)*.031f);
                        int ink=(k+3*i+j)%13==0?40:(k+i)%3==0?60:26;
                        Oval(c,.011f,.011f,.011f,ink,5,3);
                    }
                }
                Emit("Product - Charred sweetcorn cobs");
                Carry(P(-1.12f,Top,Front));
                Carry(P(-1.25f,Rail,Back)); Carry(P(-.94f,Rail,Back));
                Emit("Product - Chicken takeaway cartons");
                for(int i=0;i<5;i++)
                {
                    var p=P(-.643f+i*.177f,Rail,Back);
                    Turn(p,14,51,.047f,0,.058f,.172f,.061f,.177f);
                    Turn(p,14,4,.062f,.171f,.063f,.182f,.057f,.185f,0,.185f);
                    Turn(p,8,36,.005f,.179f,.005f,.258f,0,.258f);
                    Sleeve(p+P(0,.047f,0),.051f,.055f,.062f,23);
                }
                Emit("Product - Iced lemon tea");
            }
        }
    }
}
