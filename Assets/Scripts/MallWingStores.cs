// LAST SHUTTER | Cinema Walk and Style & Tech. SI units; no network fetches.
// Original illustrated Galeri Seri tenant signs are mounted
// without rescaling one axis. The three rows share one finished-room builder;
// the wing and central shells still own all movement and sight-line colliders.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace LastShutter
{
    public static class MallWingStores
    {
        static readonly string[] Keys = {
            "Chagee", "InsideScoop", "GigiCoffee", "JayaGrocer", "ChickenRiceShop", "SushiKing", "GSC", "Nandos",
            "Daiso", "HarveyNorman", "Sephora", "AlIkhsan", "SportsDirect", "Machines", "HM", "Xiaomi"
        };
        static readonly string[] Labels = {
            "Cha Lagi", "Cedok Senyap", "Kopi Geraham", "Sayurday", "Nasi Ayam Lari", "Sushi Queen", "CSG", "Pedas Panik",
            "Aiyo Ada", "Bayar Esok", "Bedak Berani", "Kaki Bangku", "Pecut Sikit", "ManjaTek", "Habis Saiz", "Fon Bawang"
        };
        public static string Label(int side, int index) => Labels[(side < 0 ? 0 : 8) + index];

        public static void Build(Transform parent)
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (!lit) throw new InvalidOperationException("Mall storefronts need URP Lit.");
            new Row(parent, lit, -1).Build();
            new Row(parent, lit, 1).Build();
        }

        // High preset only: use the same three pane batches and existing
        // moving door leaves. The original mesh lifetime, collider, tint-first
        // fallback and co-op index buffer swaps remain owned by their builders.
        internal static void BindGlazing(Transform root, RealMallSurfaces surfaces)
        {
            if (TwinWebQuality.Low || surfaces == null) return;
            var shader = Resources.Load<Shader>("ArcadeGlazing");
            var film = Resources.Load<Texture2D>("ArcadeWipe");
            if (!shader || !shader.isSupported || !film)
            {
                Debug.LogWarning("GS_GLAZING unavailable; the existing clear panes remain in use.");
                return;
            }
            int panes = 0, doors = 0;
            var glass = new Dictionary<string, Material>(3);
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool door = r.name == "Door | tinted glass";
                if (!door && r.name != "Clear shopfront glazing") continue;
                string zone = null;
                for (var t = r.transform.parent; t && t != root && zone == null; t = t.parent)
                    zone = t.name switch
                    {
                        // Movable leaves are siblings of the three tenant roots.
                        "MR.DIY | Sliding glass" => "Arcade",
                        "FamilyMart | Sliding glass" => "Arcade",
                        "POPULAR | Sliding glass" => "Arcade",
                        "GSC | Sliding glass" => "Cinema",
                        "G–04  •  Farmasi" => "Arcade",
                        "Cinema Walk | Tenants" => "Cinema",
                        "Style & Tech | Tenants" => "Style",
                        _ => null
                    };
                if (zone == null) continue;
                if (!glass.TryGetValue(zone, out var finish))
                {
                    finish = new Material(shader) { name = "Laminated low-iron glass / " + zone };
                    if (!surfaces.BindRadiance(finish, zone))
                    {
                        UnityEngine.Object.Destroy(finish);
                        continue;
                    }
                    finish.SetTexture("_Wipe", film);
                    glass.Add(zone, finish);
                }
                r.sharedMaterial = finish;
                if (door) doors++; else panes++;
            }
            var owner = root.gameObject.scene.handle;
            void Release(Scene scene)
            {
                if (scene.handle != owner) return;
                SceneManager.sceneUnloaded -= Release;
                foreach (var mat in glass.Values) if (mat) UnityEngine.Object.Destroy(mat);
                glass.Clear();
            }
            SceneManager.sceneUnloaded += Release;
            Debug.Log("GS_GLAZING rows=" + panes + " doors=" + doors + " rooms=" + glass.Count);
        }

        // Combine fittings by finish, leaving just the dedicated sign faces
        // separate. Identity UVs and explicit tangent/normal on both wall axes.
        sealed class Batch
        {
            readonly Material mat;
            readonly List<Vector3> positions = new List<Vector3>();
            readonly List<Vector3> normals = new List<Vector3>();
            readonly List<Vector4> tangents = new List<Vector4>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly CoopStores.FacesForMode indices = new CoopStores.FacesForMode();
            public Batch(Shader shader, string label, int hex, float metal, float gloss, float glow, Texture2D art = null)
            {
                mat = new Material(shader) { name = label };
                Color tint = new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
                mat.SetColor("_BaseColor", tint);
                mat.SetFloat("_Metallic", metal); mat.SetFloat("_Smoothness", gloss);
                if (art) mat.SetTexture("_BaseMap", art);
                if (glow > 0f)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor",tint.linear * glow);
                    if (art) mat.SetTexture("_EmissionMap", art);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                }
            }
            public void ClearGlass()
            {
                // Add a faint reflection, never a solid fill. This uses the
                // existing Lit variant even in builds with alpha variants stripped.
                mat.SetOverrideTag("RenderType","Transparent");
                mat.renderQueue=(int)RenderQueue.Transparent;
                mat.SetInt("_SrcBlend",(int)BlendMode.One);
                mat.SetInt("_DstBlend",(int)BlendMode.One);
                mat.SetInt("_SrcBlendAlpha",(int)BlendMode.Zero);
                mat.SetInt("_DstBlendAlpha",(int)BlendMode.One);
                mat.SetInt("_ZWrite",0);
                mat.SetShaderPassEnabled("DepthOnly",false);
                mat.SetShaderPassEnabled("ShadowCaster",false);
            }
            public void Face(Vector3 centre, Vector3 across, Vector3 up, float sx=1f, float sy=1f)
            {
                var p = centre - (across + up) * .5f;
                Quad(p, p+up, p+up+across, p+across, sx, sy);
            }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float sx=1f, float sy=1f)
            {
                int i = positions.Count;
                var n=Vector3.Cross(b-a,d-a).normalized;
                var t=(d-a).normalized;
                positions.Add(a); positions.Add(b); positions.Add(c); positions.Add(d);
                for (int j=0;j<4;j++) { normals.Add(n); tangents.Add(new Vector4(t.x,t.y,t.z,-1f)); }
                uv.Add(Vector2.zero); uv.Add(new Vector2(0,sy)); uv.Add(new Vector2(sx,sy)); uv.Add(new Vector2(sx,0));
                indices.Quad(i);
            }
            public void Emit(Transform root)
            {
                if (positions.Count == 0) { UnityEngine.Object.Destroy(mat); return; }
                var mesh = new Mesh { name = mat.name };
                if (positions.Count>65535) mesh.indexFormat=IndexFormat.UInt32;
                mesh.SetVertices(positions); mesh.SetNormals(normals); mesh.SetTangents(tangents);
                mesh.SetUVs(0,uv); mesh.SetTriangles(indices.Solo,0); mesh.RecalculateBounds();
                var go = new GameObject(mat.name) { layer=8 };
                go.transform.SetParent(root,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=mat;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.reflectionProbeUsage=ReflectionProbeUsage.Simple;
                indices.Bind(go.GetComponent<MeshFilter>());
                mesh.UploadMeshData(true);
                // The level is recreated on restart. Release only owned objects,
                // never the imported brand art, tile textures or shader.
                var owner=root.gameObject.scene.handle;
                var material=mat;
                void Release(Scene scene)
                {
                    if(scene.handle!=owner) return;
                    SceneManager.sceneUnloaded-=Release;
                    if(mesh) UnityEngine.Object.Destroy(mesh);
                    if(material) UnityEngine.Object.Destroy(material);
                }
                SceneManager.sceneUnloaded+=Release;
            }
        }

        internal sealed class Row
        {
            readonly Transform root;
            readonly int side;
            readonly Shader shader;
            readonly List<Batch> batches = new List<Batch>();
            readonly Batch frame, glass, slat, brass, steel, ivory, wood, rose, jade, amber, wine, blue, warm, cold;
            readonly Batch pane, floor, lining, oak;
            const float Rear=3.45f;
            Vector3 origin, right, front;
            static readonly Vector3 U=Vector3.up;
            Batch Paint(string label, int color, float metal=0, float gloss=.39f, float glow=.04f, Texture2D tex=null)
            {
                var m=new Batch(shader,label,color,metal,gloss,glow,tex);
                batches.Add(m); return m;
            }
            internal Row(Transform parent, Shader lit, int side)
            {
                this.side=side; shader=lit;
                if(side==0) root=parent;
                else
                {
                    root=new GameObject(side<0?"Cinema Walk | Tenants":"Style & Tech | Tenants"){ layer=8 }.transform;
                    root.SetParent(parent,false);
                }
                frame=Paint("Dark aluminium",0x222327,.39f,.6f,.036f);
                glass=Paint("Smoked display backing",0x10202b,.35f,.83f,.08f);
                slat=Paint("Shop grille",0xc3c7cf,.38f,.53f,.095f,Resources.Load<Texture2D>("Corridor/Louvre"));
                brass=Paint("Brass nosing",0xca9c58,.65f,.6f,.075f);
                steel=Paint("Brushed return",0x98acb3,.65f,.54f,.076f);
                ivory=Paint("White porcelain",0xf3e7ce,.04f,.5f,.13f);
                wood=Paint("Oak joinery",0xa25e35,.04f,.40f,.14f);
                rose=Paint("Rose accents",0xd04f81,.06f,.46f,.18f);
                jade=Paint("Celadon tile",0x358574,.04f,.46f,.14f);
                amber=Paint("Saffron enamel",0xf68c2b,.04f,.46f,.24f);
                wine=Paint("Crimson enamel",0xb42024,.04f,.46f,.18f);
                blue=Paint("Cobalt lacquer",0x1759bd,.05f,.48f,.19f);
                warm=Paint("Amber cabinet LED",0xf0d0a5,.05f,.37f,.59f);
                cold=Paint("Opal cabinet LED",0xe3e8dc,.05f,.37f,.54f);
                pane=Paint("Clear shopfront glazing",0x172124,.38f,.44f,.008f);
                pane.ClearGlass();
                var mineral=Resources.Load<Texture2D>("Corridor/Mineral");
                floor=Paint("Interior slate floor",0x655953,.06f,.52f,.12f,Resources.Load<Texture2D>("Corridor/Stone"));
                lining=Paint("Satin shop lining",0x798286,.02f,.28f,.115f,mineral);
                oak=Paint("Walnut veneer",0x714132,.02f,.32f,.155f,mineral);
            }
            Vector3 At(float x,float y,float z) => origin+right*x+U*y+front*z;
            // Both faces are visible at the side of an open display room.
            void Box(Batch m,float x,float y,float z,float w,float h,float d)
            {
                var c=At(x,y,z); var r=right*w; var t=U*h; var n=front*d;
                m.Face(c+n*.5f,r,t); m.Face(c-n*.5f,-r,t);
                m.Face(c+r*.5f,-n,t); m.Face(c-r*.5f,n,t);
                m.Face(c+t*.5f,r,-n); m.Face(c-t*.5f,r,n);
            }
            void Circle(Batch m,float x,float y,float z,float radius)
            {
                var c=At(x,y,z);
                const int steps=16;
                Vector3 Pt(int j) => c+radius*(right*Mathf.Cos(j*2*Mathf.PI/steps)+U*Mathf.Sin(j*2*Mathf.PI/steps));
                for(int j=0;j<steps;j+=2)m.Quad(c,Pt(j+2),Pt(j+1),Pt(j));
            }
            public void Build()
            {
                for(int i=0;i<8;i++)
                {
                    bool corner = i>=5;
                    front=corner ? Vector3.left*side : Vector3.back;
                    right=Vector3.Cross(front,U);
                    origin=corner ? new Vector3(33*side,0,23.30f+(i-5)*5.70f) : new Vector3(side*(10+5*i),0,38);
                    Fit(i+(side<0?0:8),corner?5.50f:4.90f);
                }
                Emit();
            }
            public void Emit()
            {
                foreach(var b in batches) b.Emit(root);
            }
            Batch StoreFinish(string key)
            {
                int colour=key switch {
                    "Popular" => 0xB89252,
                    "Watsons" => 0xE79A7D,
                    "MrDiy" => 0xA2B9AB,
                    "FamilyMart" => 0xE8C385,
                    "JayaGrocer" => 0x433047,
                    "Daiso" => 0x46416A,
                    "SecretRecipe" => 0x623328,
                    "ZusCoffee" => 0x92664B,
                    "Tealive" => 0x253930,
                    "Chagee" => 0xAF8C50,
                    "InsideScoop" => 0x925D86,
                    "GigiCoffee" => 0x997A50,
                    "ChickenRiceShop" => 0x91473B,
                    "SushiKing" => 0xAE8665,
                    "GSC" => 0x81615B,
                    "Nandos" => 0xB86F53,
                    "Padini" => 0x356155,
                    "HM" => 0x502C40,
                    "AlIkhsan" => 0xFFAB65,
                    "SportsDirect" => 0x21424A,
                    "HarveyNorman" => 0xE8AD63,
                    "Machines" => 0x24505B,
                    "Xiaomi" => 0xEDAECC,
                    "Sephora" => 0xDAA4A2,
                    _ => throw new InvalidOperationException("No fictional shop finish: "+key)
                };
                return Paint("Tenant enamel / "+key,colour,.08f,.43f,.10f);
            }
            public void Central(string key,Vector3 wall,Vector3 inward)
            {
                front=inward; right=Vector3.Cross(front,U); origin=wall;
                Batch trim=StoreFinish(key);
                bool cool=key=="Watsons" || key=="ZusCoffee" || key=="FamilyMart" || key=="MrDiy";
                Room(key,6.10f,trim,cool?cold:warm,cool?steel:brass);
            }
            void Fit(int id,float w)
            {
                string key=Keys[id];
                Texture2D logo=Resources.Load<Texture2D>("WingStores/"+key);
                if(!logo || logo.width!=1200 || logo.height!=256)
                    throw new InvalidOperationException("Missing or resized shop sign: "+key);
                var sign=Paint("Wing sign - "+key,0xffffff,.015f,.35f,.57f,logo);
                const float sw=4.03f, sh=sw*256f/1200f;
                sign.Face(At(0,3.38f,.24f),right*sw,U*sh);
                Batch rim=side<0?brass:steel;
                Batch trim=StoreFinish(key);
                var light = side<0?warm:cold;
                float edge=w*.5f-.085f;
                Box(frame,0,3.415f,.09f,w,1.13f,.16f);
                Box(rim,0,3.38f,.20f,sw+.078f,sh+.066f,.068f);
                Box(trim,0,2.91f,.151f,w-.1f,.058f,.118f);
                if(key=="Machines")
                {
                    float end=origin.z-ShopAccess.EastMax;
                    Box(rim,(end-w*.5f)*.5f,.083f,.112f,end+w*.5f,.16f,.15f);
                }
                else
                {
                    CoopStores.Pass=key=="GSC"?1:0;
                    Box(rim,0,.083f,.112f,w,.16f,.15f);
                    CoopStores.Pass=0;
                }
                for(int k=-1;k<=1;k+=2)
                {
                    Box(frame,edge*k,1.49f,.112f,.17f,2.82f,.18f);
                    Box(trim,(edge-.08f)*k,1.52f,.208f,.036f,2.66f,.024f);
                    Box(rim,(edge-.033f)*k,3.40f,.19f,.042f,.965f,.075f);
                    Box(rim,(edge-.13f)*k,3.40f,.195f,.023f,.418f,.05f);
                }
                slat.Face(At(0,2.57f,.063f),right*(w-.27f),U*.64f,(w-.27f)/1.6f,.4f);
                for(int j=0;j<4;j++) Box(steel,0,2.30f+j*.15f,.071f,w-.30f,.009f,.014f);
                Room(key,w,trim,light,rim);
            }

            void Room(string key,float width,Batch trim,Batch light,Batch rim)
            {
                // Local +Z faces the hall. The original tall colliders now sit
                // exactly on the glass; everything for sale is on its far side.
                float half=width*.5f;
                bool compact=key=="FamilyMart";
                float scale=compact?.72f:1f, level=compact?.20f:0f;
                // The north end of the FamilyMart window clears the locker bank.
                bool pharmacy=key=="Watsons", walkIn=pharmacy || key=="Machines";
                // Original display meshes, scale and setback; only the two opened
                // shops move their stock sideways, entirely clear of the doorway.
                float shift=compact?-1.885f:pharmacy?1f:key=="Machines"?-.90f:0f;
                int twin=CoopStores.Index(key);
                float toe=level+.088f*scale;
                CoopStores.Pass=twin>=0?1:0;
                Box(frame,shift,toe*.5f,-ShopStockCatalog.Setback,2.84f*scale,toe,.525f*scale);
                if(compact) Box(rim,shift,.218f,-ShopStockCatalog.Setback,2.11f,.018f,.405f);
                ShopStockCatalog.Mount(root,key,At(shift,level,0),front,scale);
                if (twin>=0)
                {
                    CoopStores.RememberStock(twin,root,shift);
                    CoopStores.Pass=2;
                    float offset=CoopStores.StockOffset(twin);
                    Box(frame,offset,toe*.5f,-ShopStockCatalog.Setback,2.84f*scale,toe,.525f*scale);
                    if(compact) Box(rim,offset,.218f,-ShopStockCatalog.Setback,2.11f,.018f,.405f);
                    CoopStores.Pass=0;
                }

                // Full-height side returns, stone floor, ceiling and an opaque
                // rear wall. No line through one display into another or the mall.
                floor.Face(At(0,0,-Rear*.5f),right*width,-front*Rear,width/2,Rear/2);
                frame.Face(At(0,2.86f,-Rear*.5f),right*width,front*Rear);
                if (pharmacy)
                {
                    float a=ShopAccess.BackMin-origin.z,b=ShopAccess.BackMax-origin.z;
                    lining.Face(At((a-half)*.5f,1.43f,-Rear),right*(half+a),U*2.86f,(half+a)/1.5f,2);
                    lining.Face(At((b+half)*.5f,1.43f,-Rear),right*(half-b),U*2.86f,(half-b)/1.5f,2);
                    lining.Face(At((a+b)*.5f,2.63f,-Rear),right*(b-a),U*.46f,(b-a)/1.5f,.35f);
                }
                else lining.Face(At(0,1.43f,-Rear),right*width,U*2.86f,width/1.5f,2);
                for(int k=-1;k<=1;k+=2)
                {
                    lining.Face(At(k*half,1.43f,-Rear*.5f),front*(k*Rear),U*2.86f,Rear/1.5f,2);
                    Box(frame,k*(half-.02f),.105f,-Rear*.5f,.04f,.21f,Rear);
                    Box(trim,k*(half-.016f),2.19f,-Rear*.5f,.032f,.15f,Rear);
                    Box(rim,k*(half-.035f),2.096f,-Rear*.5f,.065f,.025f,Rear);
                    // Split headers and pendants reflect off the sill, but do
                    // not spend per-pixel lights or affect pursuit/visibility.
                    float x=k*(half-.97f);
                    Box(frame,x,2.793f,-1.57f,.32f,.126f,2.47f);
                    // Locked display shops retain one courtesy tube, not both.
                    Box(walkIn || k<0?light:ivory,x,2.722f,-1.57f,.21f,.019f,2.32f);
                }
                Box(frame,0,2.248f,.052f,width-.11f,.076f,.13f);
                Box(rim,0,2.209f,.083f,width-.17f,.021f,.089f);
                Box(walkIn?light:rim,0,2.191f,-.09f,width-.39f,.021f,.037f);
                if (walkIn)
                {
                    OpenRoom(pharmacy,half,trim,light,rim);
                    return;
                }
                if (twin>=0)
                {
                    CoopStores.Pass=2;
                    TwinRoom(twin,half,trim,light,rim);
                    CoopStores.Pass=1;
                }
                pane.Face(At(0,1.18f,0),right*(width-.1f),U*2.15f);
                // Keep the centre pane continuous. A locked side door and
                // a recessed sill read as glass, not an invisible walk-in opening.
                const float stile=1.62f;
                Box(frame,stile,1.17f,.019f,.068f,2.15f,.087f);
                Box(rim,stile,1.17f,.066f,.017f,2.13f,.014f);
                Box(rim,stile+.144f,1.08f,.11f,.034f,.53f,.04f);
                for(int k=-1;k<=1;k+=2)
                    Box(rim,stile+.144f,1.08f+k*.217f,.057f,.032f,.048f,.101f);
                Box(trim,0,.169f,-.012f,width-.16f,.063f,.082f);
                Box(frame,0,.077f,-.044f,width-.11f,.154f,.10f);
                Box(rim,0,.20f,-.018f,width-.14f,.023f,.073f);

                if(key=="GSC")
                {
                    // The ticket doors and kiosks belong behind the snack bar.
                    var window=origin;
                    origin=At(0,0,-Rear);
                    Cinema(half-.085f);
                    origin=window;
                }
                else if(key=="ZusCoffee" || key=="Tealive" || key=="Chagee" || key=="GigiCoffee" ||
                        key=="InsideScoop" || key=="SushiKing" || key=="SecretRecipe" ||
                        key=="ChickenRiceShop" || key=="Nandos")
                    Refreshments(key,half,trim,light);
                else if(key=="Padini" || key=="HM" || key=="AlIkhsan" || key=="SportsDirect")
                    Apparel(key,half,trim,light);
                else if(key=="HarveyNorman" || key=="Machines" || key=="Xiaomi")
                    Electronics(half,trim,light);
                else
                    Shelving(key,half,trim,light);
                CoopStores.Pass=0;
            }

            // Co-op-only fixed panes, open pass-through and sliding track.
            // Keep shop stock on its own side of the glass and split the rear
            // shelves around an open mounting bay for the session's interactables.
            void TwinRoom(int id,float half,Batch trim,Batch light,Batch rim)
            {
                float center=CoopStores.Offset(id), left=center-CoopStores.HalfDoor, rightEdge=center+CoopStores.HalfDoor;
                for(int k=-1;k<=1;k+=2)
                {
                    float start=k<0?-half+.04f:rightEdge+.055f;
                    float end=k<0?left-.055f:half-.04f;
                    float span=end-start,x=(start+end)*.5f;
                    pane.Face(At(x,1.15f,0),right*span,U*2.12f);
                    Box(frame,x,.071f,-.018f,span,.142f,.125f);
                    Box(rim,x,.157f,.021f,span-.007f,.025f,.082f);
                    Box(trim,x,.936f,.011f,span-.003f,.021f,.015f);
                    Box(rim,x,.991f,.009f,span-.005f,.03f,.012f);
                    // Rear returns are properly split so no cabinet hides a pickup.
                    float w=half-1.375f, mid=k*(half+1.125f)*.5f;
                    var cabinet=id==3?oak:id==2?wine:frame;
                    Box(cabinet,mid,1.18f,-3.403f,w,2.32f,.069f);
                    Box(rim,mid,.345f,-3.225f,w-.018f,.69f,.428f);
                    Box(cabinet,mid,.351f,-3.005f,w-.081f,.586f,.021f);
                    Box(steel,mid,.55f,-2.98f,.19f,.025f,.034f);
                    if(id==2)
                    {
                        // Left/right self-service ticket kiosks.
                        Box(brass,mid,1.46f,-3.247f,w-.028f,1.58f,.226f);
                        Box(frame,mid,1.46f,-3.105f,w-.124f,1.48f,.066f);
                        Box(glass,mid,1.67f,-3.055f,w-.219f,.812f,.04f);
                        for(int j=0;j<4;j++)
                            Box(j==0?warm:wine,mid,1.87f-.134f*j,-3.024f,w-.443f,.059f,.015f);
                        Box(brass,mid,1.14f,-3.046f,.478f,.066f,.079f);
                        Box(warm,mid,.94f,-3.039f,.236f,.027f,.072f);
                        for(int j=0;j<7;j++) Circle(warm,mid+k*(w-.154f)*.5f,.92f+.186f*j,-3.04f,.022f);
                    }
                    else
                    {
                        // Book spines, grocery packs, or tool boxes in brand colours.
                        for(int row=0;row<4;++row)
                        {
                            float bottom=.72f+.494f*row;
                            Box(cabinet,mid,bottom,-3.214f,w,.045f,.407f);
                            if (row>0) Box(light,mid,bottom-.032f,-3.054f,w-.025f,.012f,.041f);
                            if(row==3) break;
                            int n=id==3?9:id==1?6:4;
                            float pitch=(w-.1f)/n;
                            for(int j=0;j<n;j++)
                            {
                                if ((2*j+row+id)%11==0) continue;
                                var wrap=((j+row+id)%5) switch {0=>ivory,1=>jade,2=>blue,_=>trim};
                                float h=(id==3?.269f:id==1?.188f:.169f)+.033f*((j*3+row)%4);
                                float p=mid+(j-(n-1)*.5f)*pitch;
                                Box(wrap,p,bottom+.024f+h*.5f,-3.174f,pitch*.86f,h,.224f);
                                Box(wrap==ivory?frame:ivory,p,bottom+.024f+h*.64f,-3.056f,pitch*.68f,.021f,.009f);
                            }
                        }
                    }
                    float edge=k<0?left-.039f:rightEdge+.039f;
                    Box(frame,edge,1.085f,.044f,.078f,2.17f,.177f);
                    Box(rim,edge,1.088f,.139f,.037f,2.151f,.014f);
                    Box(light,edge,1.733f,.152f,.025f,.146f,.009f);
                }
                Box(frame,center,2.18f,.021f,1.61f,.059f,.193f);
                Box(light,center,2.153f,.133f,1.543f,.018f,.019f);
                // Batches below are dedicated to the moving leaf, independent
                // from the static sill/glass renderer and from collision.
                CoopStores.Pass=0;
                var leaf=CoopStores.MakeLeaf(id);
                var sash=new Batch(shader,"Door | anodised rail",0x6c6557,.51f,.53f,.11f);
                var etched=new Batch(shader,"Door | frosted safety stripe",0xb9bdaf,.14f,.33f,.24f);
                var window=new Batch(shader,"Door | tinted glass",0x18272c,.18f,.50f,.015f);
                window.ClearGlass();
                window.Face(At(center,1.094f,-.188f),right*1.57f,U*2.01f);
                window.Face(At(center,1.094f,-.191f),-right*1.57f,U*2.01f);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(sash,center+s*.775f,1.074f,-.19f,.052f,2.103f,.071f);
                    Box(sash,center,1.073f+s*1.01f,-.19f,1.49f,.082f,.073f);
                    Box(etched,center,.981f+s*.038f,-.186f,1.494f,s>0?.039f:.013f,.017f);
                }
                Box(sash,center+Mathf.Sign(center)*.672f,1.055f,-.124f,.034f,.52f,.035f);
                Box(etched,center,1.542f,-.185f,.192f,.056f,.018f);
                for (int n=0;n<4;n++)
                    Box(etched,center+Mathf.Sign(center)*(.119f+.018f*n),1.54f,-.185f,
                        .014f,.158f-.036f*n,.018f);
                sash.Emit(leaf); etched.Emit(leaf); window.Emit(leaf);
            }

            // The open bay still owns exactly one continuous pane. Its bottom
            // rail, film, jambs and shop closure stop short of the real opening.
            void OpenRoom(bool pharmacy,float half,Batch trim,Batch light,Batch rim)
            {
                float from=pharmacy?ShopAccess.WestMin-origin.z:origin.z-ShopAccess.EastMax;
                float to=pharmacy?ShopAccess.WestMax-origin.z:origin.z-ShopAccess.EastMin;
                float left=pharmacy?to:-half+.05f, rightEdge=pharmacy?half-.05f:from;
                float w=rightEdge-left, x=(left+rightEdge)*.5f;
                pane.Face(At(x,1.18f,0),right*w,U*2.15f);
                // End the Watsons trims at successively recessed joints.
                // The former butt ends, upright and neighbouring sill shared z=2.03.
                float footOffset=pharmacy?.011f:0f, footInset=pharmacy?.004f:0f;
                float tileOffset=pharmacy?.021f:0f, tileInset=pharmacy?.013f:0f;
                float capOffset=pharmacy?.032f:0f, capInset=pharmacy?.025f:0f;
                Box(trim,x+(tileOffset-tileInset)*.5f,.169f,-.012f,w-tileOffset-tileInset,.063f,.082f);
                Box(frame,x+(footOffset-footInset)*.5f,.077f,-.044f,w-footOffset-footInset,.154f,.10f);
                Box(rim,x+(capOffset-capInset)*.5f,.20f,-.018f,w-capOffset-capInset,.023f,.073f);
                Box(rim,x+footOffset*.5f,.991f,.003f,w-footOffset,.025f,.012f);
                Box(trim,x+tileOffset*.5f,.938f,.003f,w-tileOffset,.012f,.012f);
                float cap=pharmacy?half+from:half-to;
                // The closure fills behind the jambs; leave a reveal rather
                // than stacking its end faces against the jamb and return.
                Box(frame,pharmacy?-half+cap*.5f:half-cap*.5f,1.122f,.01f,cap-(pharmacy?.024f:0f),2.244f,.12f);
                for(int side=-1;side<=1;side+=2)
                {
                    float edge=side<0?from-.043f:to+.043f;
                    Box(frame,edge,1.095f,.028f,.086f,2.19f,.168f);
                    Box(rim,edge,1.107f,.117f,.035f,2.11f,.018f);
                    Box(rim,edge,1.735f,.13f,.018f,.315f,.008f);
                }
                Box(frame,(from+to)*.5f,2.202f,.025f,to-from,.064f,.192f);
                Box(light,(from+to)*.5f,2.186f,.13f,to-from,.026f,.018f);
                if (!pharmacy) Electronics(half,trim,light);
                // In the dispensary the rear storage and release are modelled
                // around a working service door, not a wall of display racks.
            }

            void BaseUnits(float half,Batch finish,Batch top)
            {
                float span=2*half-.42f;
                float unit=span/6;
                Box(frame,0,.45f,-3.078f,span,.90f,.656f);
                Box(top,0,.927f,-3.078f,span+.07f,.054f,.73f);
                for(int i=0;i<6;i++)
                {
                    float x=(i-2.5f)*unit;
                    Box(finish,x,.474f,-2.736f,unit-.018f,.78f,.037f);
                    Box(steel,x,.771f,-2.696f,.169f,.025f,.045f);
                }
            }

            // Back bar with inset menus, canopy, fluted pilasters and
            // low pendant shades. Only the original hand-authored food sits up front.
            void Refreshments(string key,float half,Batch trim,Batch light)
            {
                bool cafe=key=="Chagee" || key=="GigiCoffee" || key=="ZusCoffee" || key=="Tealive";
                bool sweet=key=="InsideScoop" || key=="SecretRecipe";
                var joinery=sweet?ivory:oak;
                BaseUnits(half,joinery,ivory);
                Box(trim,0,1.26f,-3.402f,2*half-.20f,.70f,.077f);
                Box(frame,0,2.46f,-3.184f,2*half-.12f,.257f,.5f);
                int menus=cafe?3:4;
                float pitch=(2*half-1.23f)/menus;
                for(int i=0;i<menus;i++)
                {
                    float x=(i-(menus-1)*.5f)*pitch;
                    Box(steel,x,1.91f,-3.354f,pitch-.059f,.766f,.09f);
                    Box(glass,x,1.91f,-3.303f,pitch-.112f,.716f,.023f);
                    Box(trim,x,2.173f,-3.287f,pitch-.168f,.11f,.013f);
                    for(int j=0;j<4;j++)
                    {
                        float y=2.015f-j*.112f;
                        float length=pitch*(.32f+.066f*((i+j*2)%4));
                        Box(ivory,x-.35f*pitch+length*.5f,y,-3.285f,length,.024f,.015f);
                        Box(j==0?light:ivory,x+.302f*pitch,y,-3.285f,.083f,.022f,.015f);
                    }
                }
                for(int k=-1;k<=1;k+=2)
                {
                    for(int i=0;i<5;i++)
                        Box(joinery,(half-.162f-i*.081f)*k,1.657f,-3.253f,.047f,1.43f,.297f);
                    float x=(half-.73f)*k;
                    Box(frame,x,2.52f,-1.891f,.021f,.626f,.021f);
                    Box(trim,x,2.19f,-1.891f,.212f,.169f,.212f);
                    Box(joinery,x,2.10f,-1.891f,.39f,.099f,.39f);
                    Box(light,x,2.04f,-1.891f,.33f,.029f,.33f);
                    if(!cafe) continue;
                    Box(frame,x,1.163f,-3.048f,.65f,.413f,.43f);
                    Box(steel,x,1.272f,-2.813f,.59f,.146f,.054f);
                    for(int j=-1;j<=1;j++)
                        Circle(j==0?light:trim,x+.149f*j,1.27f,-2.782f,.029f);
                }
                Box(light,0,2.324f,-2.976f,2*half-.24f,.015f,.054f);
            }

            void Apparel(string key,float half,Batch trim,Batch light)
            {
                bool sport=key=="SportsDirect" || key=="AlIkhsan";
                float span=2*half-.58f;
                // Give the central display backing a visible end reveal
                // around the inset base and crown rather than coincident caps.
                Box(oak,0,1.335f,-3.385f,span+(side==0?.024f:0f),2.46f,.104f);
                Box(frame,0,.268f,-3.084f,span,.515f,.65f);
                Box(steel,0,2.184f,-3.02f,span,.038f,.04f);
                Box(trim,0,2.504f,-3.149f,span,.133f,.529f);
                Box(light,0,2.424f,-2.952f,span-.09f,.038f,.047f);
                int count=half>2.65f?7:6;
                for(int i=0;i<count;i++)
                {
                    float x=(i-(count-1)*.5f)*span/count;
                    Batch fabric=i%3==0?trim:i%3==1?ivory:sport?blue:frame;
                    Batch piping=fabric==ivory?trim:ivory;
                    Box(steel,x,2.093f,-3.02f,.012f,.174f,.015f);
                    // Folded shoulder seam, a collar and two short sleeves.
                    Box(fabric,x,1.692f,-3.02f,.393f,.61f,.082f);
                    for(int k=-1;k<=1;k+=2)
                        Box(fabric,x+k*.247f,1.875f,-3.02f,.133f,.194f,.085f);
                    Box(piping,x,1.978f,-2.969f,.142f,.047f,.021f);
                    if(sport)
                    {
                        Box(piping,x,1.85f,-2.969f,.388f,.058f,.021f);
                        Box(piping,x,1.754f,-2.969f,.388f,.014f,.021f);
                    }
                    for(int j=0;j<3;j++)
                        Box(j==1?piping:fabric,x,.57f+j*.091f,-3.084f,.465f,.086f,.407f);
                }
                for(int k=-1;k<=1;k+=2)
                    Box(steel,k*(span*.5f-.024f),1.46f,-3.023f,.044f,1.943f,.044f);
            }

            void Electronics(float half,Batch trim,Batch light)
            {
                BaseUnits(half,frame,ivory);
                Box(trim,0,1.887f,-3.38f,half*2-.28f,1.768f,.098f);
                for(int i=-1;i<=1;i++)
                {
                    float x=(half-.32f)*i*.673f;
                    float w=(half-.32f)*.603f;
                    Box(frame,x,1.83f,-3.228f,w+.08f,w*.57f+.08f,.102f);
                    Box(glass,x,1.83f,-3.17f,w,w*.57f,.017f);
                    Circle(i==0?warm:cold,x+.20f*w,1.83f+.078f*w,-3.156f,w*.105f);
                    for(int step=0;step<9;step++)
                    {
                        float h=w*(.09f+.088f*(1+Mathf.Sin(step*.794f+i)));
                        float x0=x+(step-4)*w*.106f;
                        Box(step%3==0?jade:blue,x0,1.83f-.271f*w+h*.5f,-3.146f,.104f*w,h,.012f);
                    }
                    Box(light,x,1.83f-w*.285f-.021f,-3.166f,.024f,.01f,.027f);
                }
            }

            void Shelving(string key,float half,Batch trim,Batch light)
            {
                bool books=key=="Popular", beauty=key=="Watsons" || key=="Sephora";
                Batch joinery=books?oak:beauty?frame:lining;
                BaseUnits(half,joinery,trim);
                float span=2*half-.46f, column=span/4;
                Box(joinery,0,1.70f,-3.39f,span,1.67f,.081f);
                for(int i=-2;i<=2;i++)
                    Box(steel,i*column,1.747f,-3.15f,.044f,1.64f,.43f);
                for(int row=0;row<4;row++)
                {
                    float bottom=1.014f+row*.493f;
                    Box(beauty?ivory:joinery,0,bottom,-3.151f,span+.042f,.051f,.47f);
                    if(row>0) Box(light,0,bottom-.036f,-2.97f,span,.014f,.034f);
                    if(row==3) break;
                    for(int i=0;i<4;i++)
                    {
                        int n=books?7:beauty?5:4;
                        float pitch=(column-.167f)/n;
                        for(int j=0;j<n;j++)
                        {
                            if((i+j+row*3)%13==0) continue;
                            float x=(i-1.5f)*column+(j-(n-1)*.5f)*pitch;
                            int tone=(row+2*i+j)%5;
                            Batch wrap=tone<2?trim:tone==2?ivory:tone==3?jade:wood;
                            float h=(books?.248f:beauty?.159f:.201f)+((i+j*3+row)%4)*.037f;
                            Box(wrap,x,bottom+.026f+h*.5f,-3.112f,pitch*(beauty?.68f:.94f),h,.242f);
                        }
                    }
                }
            }

            void Cinema(float edge)
            {
                for(int k=-1;k<=1;k+=2)
                {
                    float x=k*.61f;
                    Box(wine,x,1.495f,.087f,1.184f,2.695f,.064f);
                    Box(glass,x,1.897f,.128f,.82f,1.243f,.02f);
                    Box(brass,x,.378f,.132f,1.16f,.239f,.032f);
                    Box(brass,x,1.85f,.146f,.881f,.025f,.025f);
                    Box(brass,k*.136f,1.072f,.175f,.047f,.557f,.096f);
                    Box(brass,k*1.25f,1.50f,.12f,.073f,2.77f,.134f);
                    for(int j=0;j<10;j++)Circle(warm,1.365f*k,.44f+j*.244f,.193f,.024f);
                    // Fitted brass ticket kiosks with reader slot, receipt and keypad.
                    x=k*(1.425f+edge)*.5f;
                    Box(brass,x,1.21f,.094f,.858f,1.535f,.084f);
                    Box(frame,x,1.21f,.144f,.803f,1.48f,.025f);
                    Box(glass,x,1.501f,.167f,.660f,.712f,.032f);
                    Box(warm,x,1.725f,.19f,.397f,.032f,.012f);
                    for(int j=0;j<3;j++)Box(wine,x,1.59f-j*.119f,.19f,.56f,.066f,.012f);
                    Box(steel,x,.88f,.185f,.512f,.054f,.073f);
                    Box(ivory,x,.818f,.198f,.263f,.081f,.005f);
                }
                for(int j=0;j<27;j++)Circle(warm,(j-13)*.186f,2.867f,.225f,.016f);
            }
        }
    }
}
