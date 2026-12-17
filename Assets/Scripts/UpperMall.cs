// BM world art: selected locally before scene load. Asset IDs stay stable.
// LAST SHUTTER • Galeri Seri / Level 2
// The former clock balcony now leads to the old night gallery and maintenance stores.
// Dimensions are in metres relative to the upper slab. No update loop or runtime font.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    public sealed class UpperMall : MonoBehaviour
    {
        public const float Elevation = 4f;
        const float Hall = 5.45f;
        readonly List<Object> owned = new List<Object>();

        GameObject quarter;
        SlicePlayer viewer;

        // The street is entirely outside the building. Suppress its draws on
        // the enclosed ground floor, well before either window comes into view.
        void Start()
        {
            if (transform.parent) viewer = transform.parent.GetComponentInChildren<SlicePlayer>(true);
            RefreshVista();
        }

        void LateUpdate() => RefreshVista();

        void RefreshVista()
        {
            if (!quarter || !viewer) return;
            bool visible = viewer.transform.position.y > transform.position.y - 2.75f;
            if (quarter.activeSelf != visible) quarter.SetActive(visible);
        }

        public static void Build(Transform parent) => Build(parent, false);

        internal static void Build(Transform parent, bool fixturePack)
        {
            var floor = Child(parent, "GALERI SERI  /  LEVEL 2").AddComponent<UpperMall>();
            floor.transform.localPosition = Vector3.up * Elevation;
            new Gallery(floor, fixturePack).Build();
        }

        void OnDestroy()
        {
            foreach (var resource in owned)
                if (resource) Destroy(resource);
            owned.Clear();
        }

        static GameObject Child(Transform parent, string name)
        {
            var go = new GameObject(name) { layer = 8 };
            go.transform.SetParent(parent, false);
            return go;
        }

        static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static Color Hue(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        // All surfaces in one zone using the same finish share one draw. Separate
        // zones keep the forward pipeline's per-object light list spatially local.
        sealed class Finish
        {
            public Material material;
            public float repeat;
            public bool casts;
        }

        sealed class Buffer
        {
            readonly List<Vector3> vertices = new List<Vector3>(), normals = new List<Vector3>();
            readonly List<Vector4> tangents = new List<Vector4>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> triangles = new List<int>();

            public void Quad(Vector3 c, Vector3 across, Vector3 rise, float repeat)
            {
                int i = vertices.Count;
                Vector3 p = c - (across + rise) * .5f;
                Vector3 n = Vector3.Cross(rise, across).normalized, t = across.normalized;
                var tangent = new Vector4(t.x, t.y, t.z, -1);
                vertices.Add(p); vertices.Add(p + rise); vertices.Add(p + rise + across); vertices.Add(p + across);
                for (int j = 0; j < 4; ++j) { normals.Add(n); tangents.Add(tangent); }
                // Anchor texture phase to world positions, including across the landing seam.
                var a = new Vector2(Vector3.Dot(p, t), Vector3.Dot(p, rise.normalized)) / repeat;
                var b = new Vector2(across.magnitude / repeat, 0);
                var d = new Vector2(0, rise.magnitude / repeat);
                uv.Add(a); uv.Add(a + d); uv.Add(a + b + d); uv.Add(a + b);
                triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
                triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
            }

            public Mesh Bake(Transform parent, Finish finish)
            {
                var mesh = new Mesh { name = finish.material.name };
                if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetTangents(tangents);
                mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
                var go = Child(parent, mesh.name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = finish.material;
                renderer.shadowCastingMode = finish.casts ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Simple;
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        sealed class Gallery
        {
            readonly UpperMall owner;
            readonly bool fixturePack;
            readonly Shader shader;
            readonly Dictionary<Finish, Buffer> buckets = new Dictionary<Finish, Buffer>();
            readonly Finish floor, plaster, slate, brass, iron, jade, walnut, teal, louvre, paper, honey, mint, red;
            Transform zone;

            public Gallery(UpperMall owner, bool fixturePack)
            {
                this.owner = owner;
                this.fixturePack = fixturePack;
                shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) throw new InvalidOperationException("Level 2 requires URP Lit.");
                floor = Paint("Pearl terrazzo", 0xd3e4dc, .03f, .67f, 0, "Stone", 3.2f);
                plaster = Paint("Warm mineral", 0xabc4ba, 0, .33f, 0, "Mineral", 1.7f);
                slate = Paint("Night enamel", 0x152630, .23f, .43f);
                brass = Paint("Champagne bronze", 0xd4a563, .50f, .53f, .07f);
                iron = Paint("Brushed silver", 0x8397a1, .48f, .48f);
                jade = Paint("Jade inlay", 0x12635f, .12f, .54f);
                walnut = Paint("Oiled meranti", 0x995e43, 0, .35f, 0, "Mineral", .86f);
                teal = Paint("Prussian blue", 0x334756, .08f, .32f);
                louvre = Paint("Roll grille", 0xa8babe, .27f, .42f, 0, "Louvre", 1.62f);
                paper = Paint("Opal", 0xf3ebdb, .02f, .34f, .91f);
                honey = Paint("Lantern amber", 0xe7bd87, .02f, .32f, .79f);
                mint = Paint("Exit cyan", 0x9cd3b8, .02f, .35f, .95f);
                red = Paint("Ceramic vermilion", 0xc34b31, .02f, .39f, .18f);
            }

            Finish Paint(string title, int rgb, float metal, float gloss, float glow = 0,
                         string tile = null, float repeat = 1)
            {
                var m = new Material(shader) { name = "L2 / " + title };
                owner.owned.Add(m);
                var c = Hue(rgb);
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Metallic", metal);
                m.SetFloat("_Smoothness", gloss);
                if (tile != null)
                {
                    m.SetTexture("_BaseMap", Texture(tile));
                    if (tile != "Mineral")
                    {
                        m.SetTexture("_BumpMap", Texture(tile + "Relief"));
                        m.SetTexture("_MetallicGlossMap", Texture(tile + "Finish"));
                        m.SetFloat("_BumpScale", .8f);
                        m.EnableKeyword("_NORMALMAP");
                        m.EnableKeyword("_METALLICSPECGLOSSMAP");
                    }
                }
                if (glow > 0)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", c.linear * glow);
                }
                return new Finish { material = m, repeat = repeat, casts = glow < .5f };
            }

            static Texture2D Texture(string name)
            {
                var t = Resources.Load<Texture2D>("Corridor/" + name);
                if (!t) throw new InvalidOperationException("Missing Level 2 surface: " + name);
                return t;
            }

            void Zone(string title)
            {
                foreach (var pair in buckets) owner.owned.Add(pair.Value.Bake(zone, pair.Key));
                buckets.Clear();
                if (title != null) zone = Child(owner.transform, title).transform;
            }

            void Face(Finish f, Vector3 c, Vector3 right, Vector3 up)
            {
                if (!buckets.TryGetValue(f, out var b)) buckets.Add(f, b = new Buffer());
                b.Quad(c, right, up, f.repeat);
            }

            void Box(Finish f, float x, float y, float z, float w, float h, float d)
                => Box(f, P(x,y,z), X*w, Y*h, Z*d);
            void Box(Finish f, Vector3 c, Vector3 r, Vector3 u, Vector3 d)
            {
                Face(f, c - d*.5f, r,u); Face(f, c + d*.5f, -r,u);
                Face(f, c + r*.5f, d,u); Face(f, c - r*.5f, -d,u);
                Face(f, c + u*.5f, r,d); Face(f, c - u*.5f, r,-d);
            }

            void Body(string label, float x, float z, float w, float d, float h, float bottom = 0)
            {
                var col = Child(zone, label).AddComponent<BoxCollider>();
                col.center = P(x, bottom + h*.5f, z);
                col.size = P(w, h, d);
            }

            void Wall(string label, Finish f, float x, float z, float w, float d, float h)
            {
                Box(f, x,h*.5f,z, w,h,d);
                Body(label, x,z, w,d,h);
            }

            void Spot(string name, float x, float y, float z, int rgb, float power, float range)
            {
                var lamp = Child(zone, name).AddComponent<Light>();
                lamp.transform.localPosition = P(x,y,z);
                lamp.transform.localRotation = Quaternion.Euler(90,0,0);
                lamp.type = LightType.Spot;
                lamp.color = Hue(rgb);
                lamp.intensity = power; lamp.range = range;
                lamp.spotAngle = 121; lamp.innerSpotAngle = 62;
                lamp.shadows = LightShadows.None;
            }

            public void Build()
            {
                Zone("L2.01  /  Clock balcony");
                Landing();
                Zone("L2.02  /  Lantern court");
                Court();
                Zone("L2.03  /  Stores");
                Stores();
                Zone("L2.04  /  Kuala Lumpur");
                NightWindows();
                Zone(null);
            }

            // One-line brass cut lettering, not TextMesh: the existing wayfinding
            // style remains readable from both sides with no new fonts or canvases.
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

            void Script(string text, Vector3 c, Vector3 r, float height, float maxWidth, Finish f)
            {
                float step = Mathf.Min(height*.90f, maxWidth / text.Length);
                float width = step*.74f, weight = Mathf.Min(.103f*height, .14f*step);
                var n = Vector3.Cross(Y, r);
                for (int i = 0; i < text.Length; ++i)
                {
                    if (!Alphabet.TryGetValue(text[i], out var path)) continue;
                    var a = c + r*((i - .5f*(text.Length-1))*step - width*.5f) + Y*height*.5f;
                    Vector3 last = Vector3.zero;
                    bool stroke = false;
                    for (int j = 0; j < path.Length;)
                    {
                        if (path[j] == ' ') { ++j; stroke = false; continue; }
                        var b = a + r*((path[j++]-'0')*width*.2f) - Y*((path[j++]-'0')*height/7);
                        if (stroke)
                        {
                            var v = (b-last).normalized;
                            Face(f, (last+b)*.5f, b-last + v*(weight*.85f), Vector3.Cross(v,n)*weight);
                        }
                        last = b;
                        stroke = true;
                    }
                }
            }

            void Plate(string text, Vector3 p, Vector3 r, float length, float h, Finish accent)
            {
                var n = Vector3.Cross(Y,r);
                Box(slate, p, r*length, Y*h, -n*.072f);
                Face(accent, p + n*.04f - Y*h*.46f, r*(length-.05f), Y*.019f);
                Script(text, p+n*.044f, r, h*.50f, length-.18f, accent);
            }

            // A continuous guard collider behind each set of open balusters
            // leaves a view into the lower shops without gaps a capsule can enter.
            void Railing(Vector3 a, Vector3 b, bool joinsFront = false)
            {
                float width = Mathf.Abs(a.x-b.x), depth = Mathf.Abs(a.z-b.z);
                var mid = (a+b)*.5f;
                Body("Balcony guard", mid.x,mid.z, width+.105f,depth+.105f,1.11f);
                // Butt the rendered return layers against the short front
                // rail, not through it. Navigation keeps the continuous guard.
                void Rail(Finish f, float y, float widthPlus, float h)
                {
                    float butt = joinsFront ? widthPlus - (a.z - 29.063f) : 0f;
                    Box(f, mid.x,y,mid.z+butt*.5f, width+widthPlus,h,depth+widthPlus-butt);
                }
                Rail(slate,.084f,.12f,.168f);
                Rail(brass,.175f,.13f,.025f);
                Rail(iron,.91f,.04f,.032f);
                Rail(brass,1.055f,.081f,.058f);
                Rail(walnut,1.103f,.11f,.048f);
                int pieces = Mathf.CeilToInt((width+depth)/.32f);
                for (int i=joinsFront ? 1 : 0; i<=pieces; i++)
                {
                    var p = a+(b-a)*(i/(float)pieces);
                    bool thick = (i%4 == 0 || i==pieces);
                    float w = thick ? .061f : .024f;
                    Box(thick ? brass : iron, p.x,.593f,p.z, w,.89f,w);
                }
            }

            void Landing()
            {
                // Two clear apertures at x = -5/+5. The ramp mesh and its side
                // rails are separate from the slab; their top combs end at z = 29.
                WallSlab(0,33.65f,13.70f,9.30f);
                Face(slate, P(0,-.15f,29), X*13.70f,Y*.30f);
                Railing(P(-3.67f,0,29.063f), P(3.67f,0,29.063f));
                for (int s=-1; s<=1; s+=2)
                {
                    Railing(P(s*6.23f,0,29.063f), P(s*6.80f,0,29.063f));
                    Railing(P(s*6.80f,0,29.08f), P(s*6.80f,0,38.30f), true);
                    Box(slate,s*6.83f,-.144f,34.82f,.157f,.304f,6.65f);
                    Box(brass,s*6.887f,-.25f,34.82f,.057f,.027f,6.49f);
                    Box(jade,s*6.48f,.003f,33.71f,.228f,.006f,9.08f);
                    Box(brass,s*6.30f,.005f,33.71f,.043f,.01f,9.08f);
                    // Visible housings come from the fixture pack when available.
                    if(!fixturePack)
                    for (int j=0;j<2;j++)
                    {
                        float z=31.56f+4.90f*j;
                        Box(slate,s*4,2.443f,z,2.94f,.109f,.22f);
                        Box(j==1 && s>0 ? mint : paper, s*4,2.375f,z,2.72f,.027f,.128f);
                    }
                }
                Plate(L10n.T("LEVEL 2", "ARAS 2"),P(0,.62f,29.17f),-X,2.15f,.51f,paper);
                Plate(L10n.T("LEVEL 2", "ARAS 2"),P(0,.62f,28.965f),X,2.15f,.51f,honey);

                // The clue stand and pass desk sit in front of this recessed bay.
                Wall("Dispatch partition", jade,-4.15f,36.55f,4.9f,.17f,2.50f);
                Box(walnut,-4.15f,.166f,36.432f,4.88f,.33f,.076f);
                Box(brass,-4.15f,.342f,36.412f,4.892f,.036f,.052f);
                for (int i=0;i<2;i++)
                {
                    float x=-6.32f+4.35f*i;
                    for (int j=-2;j<=2;j++)
                        Box(walnut,x+j*.091f,1.381f,36.405f,.058f,1.968f,.108f);
                    Box(iron,x,1.26f,36.338f,.027f,1.556f,.029f);
                }
                Plate(L10n.T("L2  /  DISPATCH", "L2 / KAUNTER DISPATCH"), P(-4.15f,2.168f,36.289f),X,4.61f,.493f,honey);
                // Identify the actual collection bay, not the adjoining
                // notice stand. Keep the original sign and paper unobstructed.
                Plate(L10n.T("PASS", "PAS"),P(-3f,1.704f,36.432f),X,1.024f,.285f,paper);
                Script("GALERI SERI  /  1989",P(-4.15f,1.436f,36.648f),-X,.208f,4.03f,paper);
                // Exit signs have their own face for the return trip.
                Plate(L10n.T("STORES  >", "STOR  >"), P(1.12f,2.216f,37.718f),X,3.24f,.45f,honey);
                Plate(L10n.T("<  EAST DOWN", "< TURUN TIMUR"), P(1.12f,2.216f,37.814f),-X,3.24f,.45f,mint);
                for (int s=-1;s<=1;s+=2)
                    Box(brass,1.12f+s*1.29f,2.464f,37.765f,.027f,.072f,.05f);
                // A flush lane ribbon loops from the east return to the down comb.
                for (int j=0;j<3;j++) Chevron(P(5,.008f,30.1f+j*.63f),-Z,mint);
                for (int j=0;j<2;j++) Chevron(P(-5,.008f,30.7f+j*.63f),Z,honey);
                Spot("Dispatch reading light",-3.95f,2.29f,34.88f,0xffd29b,9.1f,4.65f);
                Spot("Balcony return",3.97f,2.30f,31.57f,0xa0eeff,8.45f,4.62f);
            }

            void WallSlab(float x, float z, float w, float d)
            {
                Body("L2 / load-bearing floor", x,z,w,d,.30f,-.30f);
                Face(floor,P(x,0,z),X*w,Z*d);
                Face(plaster,P(x,-.30f,z),X*w,-Z*d);
            }

            void Chevron(Vector3 p, Vector3 dir, Finish face)
            {
                var r = Vector3.Cross(Y,dir);
                for (int s=-1;s<=1;s+=2)
                {
                    var d = r*.34f - dir*(s*.23f);
                    Face(face,p+r*(s*.1575f),d,Vector3.Cross(d,Y).normalized*.068f);
                }
            }

            void Court()
            {
                WallSlab(0,43.65f,32,10.70f);
                WallSlab(-4.5f,53,23,8);
                // A deep lintel ties the old 6.5 m shell into a double-height
                // exhibition room. The only route south is the clock balcony.
                // The blue lintel begins at z=38.118. Stop the plaster
                // soffit at that joint instead of drawing both undersides.
                Face(plaster,P(0,2.5f,38.059f), X*13.7f,-Z*.118f);
                Box(teal,0,(Hall+2.5f)*.5f,38.209f,13.71f,Hall-2.5f,.182f);
                Box(brass,0,2.557f,38.331f,13.79f,.111f,.087f);
                Script(L10n.T("L E V E L   2", "A R A S   2"),P(0,3.901f,38.32f),-X,.694f,9.30f,paper);
                for (int s=-1;s<=1;s+=2)
                {
                    Wall("Gallery return",teal,s*11.425f,38.214f,9.15f,.172f,Hall);
                    Box(slate, s*11.425f,.235f,38.34f,9.136f,.47f,.084f);
                    Box(brass,s*11.425f,.484f,38.35f,9.156f,.044f,.110f);
                    for (int i=0; i<23; i++)
                    {
                        float x=s*(7.13f+i*.389f);
                        float h=1.89f+1.43f*Mathf.Sin(i*.285f);
                        Box(i%3==0 ? brass : walnut,x,.53f+h*.5f,38.372f,.077f,h,.134f);
                    }
                }
                Script("KELUAR  /  G",P(11.4f,4.30f,38.322f),-X,.41f,7.76f,mint);
                // A player leaving Stores faces this closed wall. First turn
                // west through the open gallery, then left into the east lane.
                Plate(L10n.T("EAST DOWN  >", "TURUN TIMUR >"),P(11.4f,1.612f,38.471f),-X,4.22f,.618f,mint);
                Script("DISPATCH",P(-11.4f,4.30f,38.322f),-X,.41f,7.76f,honey);
                Wall("Service east wall",plaster,16.11f,43.65f,.22f,10.70f,Hall);
                Box(slate,15.92f,.228f,43.66f,.178f,.456f,10.64f);
                Box(brass,15.91f,.47f,43.66f,.191f,.054f,10.64f);
                for (int i=0; i<3; i++)
                {
                    float z=40.32f+3.29f*i;
                    Box(slate,15.91f,1.75f,z,.18f,3.489f,2.904f);
                    Box(louvre,15.793f,1.50f,z,.092f,2.982f,2.64f);
                    Box(brass,15.709f,.11f,z,.076f,.147f,2.669f);
                    Script("B 0"+(i+1),P(15.797f,3.221f,z),-Z,.19f,2.5f,paper);
                }
                Body("Service bay frames",15.855f,43.61f,.29f,9.56f,3.50f);
                Plate(L10n.T("<  STORES", "<  STOR"),P(15.851f,4.298f,43.63f),-Z,5.39f,.757f,honey);
                // A skylight and cove fins rise away from the low balcony.
                Face(plaster,P(0,Hall,47.65f),X*32,-Z*18.70f);
                Body("Level 2 roof",0,47.65f,32,18.7f,.2f,Hall);
                for (int i=-5; i<=5; i++)
                {
                    float x=i*2.91f;
                    Box(slate,x,Hall-.133f,47.65f,.15f,.264f,18.686f);
                    Box(i%3==0 ? brass : iron,x,Hall-.287f,47.65f,.122f,.041f,18.66f);
                }
                for (int j=0;j<3;j++)
                {
                    float z=40.07f+7.20f*j;
                    float w=j==2?22.82f:31.97f;
                    float x=j==2?-4.5f:0;
                    Box(teal,x,4.967f,z,w,.351f,.43f);
                    Box(brass,x,4.782f,z,w-.04f,.047f,.446f);
                    for (int k=-2;k<=2;k++)
                        // Short opal lenses set into the slatted soffit. Most
                        // circuits have switched off, not changed to another hue.
                        Box((k+j)%3==0 ? paper : iron,x+k*(w*.20f),4.735f,z,w*.174f,.044f,.106f);
                }

                // Inlaid guide strips are rendering only: no ridges on the walk mesh.
                Stripe(P(-12,.005f,40.67f),P(13.80f,.005f,40.67f));
                Stripe(P(13.80f,.005f,40.84f),P(13.80f,.005f,48.81f));
                // Square-butt the west-to-north floor ribbon and each
                // of its two brass borders. No inlay runs under another.
                const float cornerX = -13.72f, cornerZ = 54.50f, inset = .115f;
                Inlay(jade,P(cornerX,.005f,40.67f),P(cornerX,.005f,cornerZ-inset),.23f);
                Inlay(jade,P(cornerX-inset,.005f,cornerZ),P(6.80f,.005f,cornerZ),.23f);
                for(int side=-1;side<=1;side+=2)
                {
                    float edgeX=cornerX+side*.15f, edgeZ=cornerZ-side*.15f;
                    float tip=edgeZ-side*.0125f;
                    Inlay(brass,P(edgeX,.005f,40.67f),P(edgeX,.005f,tip),.025f);
                    Inlay(brass,P(edgeX-side*.0125f,.005f,edgeZ),P(6.80f,.005f,edgeZ),.025f);
                }
                for(int i=0;i<3;i++) Chevron(P(11.5f,.008f,46.79f+i*.68f),Z,honey);
                for (int i=0;i<2;i++) Chevron(P(2.29f,.008f,39.11f+i*.56f),-Z,mint);
                Lantern();
                Bench(-10.6f,42.734f);
                Bench(-10.6f,50.136f);
                Bench(1.52f,53.155f);
                Spot("Gallery / lantern",-4,4.27f,44.82f,0xffbf75,24,7.09f);
                Spot("Gallery / front",4.13f,4.60f,41.49f,0xffdcb2,22.2f,7.80f);
                Spot("Gallery / night",-10.83f,4.57f,49.95f,0x8fcaff,25,8.82f);
                Spot("Gallery / north",1.48f,4.55f,53.74f,0x93d8ff,23,8.20f);
                Spot("Stores / threshold",11.39f,4.59f,46.65f,0xffcf9c,22.2f,7.3f);
            }

            void Inlay(Finish f,Vector3 a,Vector3 b,float w) =>
                Face(f,(a+b)*.5f,b-a,Vector3.Cross(b-a,Y).normalized*w);

            void Stripe(Vector3 a,Vector3 b)
            {
                var v=Vector3.Cross(b-a,Y).normalized;
                Inlay(jade,a,b,.23f);
                for(int s=-1;s<=1;s+=2) Inlay(brass,a+v*(s*.15f),b+v*(s*.15f),.025f);
            }

            void Bench(float x,float z)
            {
                Body("Gallery seat",x,z,3.3f,.795f,.49f);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(slate,x+s*1.263f,.197f,z,.278f,.394f,.636f);
                    Box(brass,x+s*1.263f,.101f,z,.294f,.107f,.65f);
                }
                Box(slate,x,.384f,z,3.212f,.085f,.766f);
                for(int j=-2;j<=2;j++)
                    Box(walnut,x,.455f,z+j*.159f,3.3f,.067f,.135f);
            }

            // Old exhibition piece: a hanging eight-petal brass flower,
            // surrounded by an octagonal plinth and a starburst in the terrazzo.
            void Lantern()
            {
                Body("Lantern dais",-4,45,4,4,.52f);
                Box(slate,-4,.136f,45,4,.272f,4);
                Box(brass,-4,.284f,45,3.948f,.033f,3.948f);
                Box(plaster,-4,.384f,45,3.871f,.172f,3.871f);
                Box(jade,-4,.495f,45,3.721f,.051f,3.721f);
                Script("BUNGA  /  1989",P(-4,.146f,42.991f),X,.138f,2.72f,paper);
                Vector3 centre=P(-4,0,45);
                for(int i=0;i<40;i++)
                {
                    float a=i*Mathf.PI/20f;
                    Vector3 ray=P(Mathf.Sin(a),0,Mathf.Cos(a));
                    Vector3 t=P(Mathf.Cos(a),0,-Mathf.Sin(a));
                    Face(brass,centre+ray*3.091f+Y*.006f,t*.477f,ray*.037f);
                    Face(i%5==0?brass:jade,centre+ray*3.308f+Y*.007f,t*.094f,ray*(i%5==0?.351f:.213f));
                    Box(brass,centre+ray*1.553f+Y*.56f,t*.248f,Y*.088f,ray*.056f);
                    Box(honey,centre+ray*1.51f+Y*.567f,t*.218f,Y*.041f,ray*.045f);
                    Box(brass,centre+ray*1.82f+Y*4.132f,t*.294f,Y*.145f,ray*.076f);
                    Box(honey,centre+ray*1.816f+Y*4.025f,t*.267f,Y*.069f,ray*.065f);
                    if (i%5!=0) continue;
                    Box(iron,centre+ray*1.82f+Y*4.81f,X*.025f,Y*1.30f,Z*.025f);
                    // Each petal changes width, radius and tilt along its profile.
                    for(int j=0;j<9;j++)
                    {
                        float q=j/8f;
                        float r=.36f+1.083f*Mathf.Sin(q*Mathf.PI*.78f);
                        float w=.165f+.584f*Mathf.Sin(q*Mathf.PI);
                        var u=Y*.249f + ray*(.34f*Mathf.Cos(q*Mathf.PI*.78f));
                        var d=Vector3.Cross(t,u).normalized;
                        var c=centre+Y*(1.35f+q*2.289f)+ray*r;
                        Box(j%3==1 ? honey : brass,c,t*w,u,d*.049f);
                        if (j!=8) Box(walnut,c+Y*.136f,t*w*.75f,Y*.033f,ray*.072f);
                    }
                    Box(iron, centre+ray*1.124f+Y*3.878f,X*.017f,Y*.50f,Z*.017f);
                    Box(brass,centre+ray*.392f+Y*1.24f,t*.115f,Y*.204f,ray*.085f);
                }
                Box(honey,-4,2.472f,45,.448f,2.241f,.448f);
                Box(brass,-4,3.858f,45,.089f,.61f,.089f);
                Box(brass,-4,1.062f,45,.062f,.67f,.062f);
            }

            void Stores()
            {
                WallSlab(11.5f,53,9,8);
                // No lock or invisible entrance gate. A 3 m door provides a
                // direct approach to the cabinet as well as room to back away.
                Wall("Stores / west",plaster,7,53,.196f,8,Hall);
                ArchiveRelief();
                Wall("Stores / east",plaster,16.11f,53,.22f,8,Hall);
                Wall("Stores / back",plaster,11.5f,57.11f,9,.22f,Hall);
                Wall("Stores / west jamb",teal,8.5f,49,3,.20f,Hall);
                Wall("Stores / east jamb",teal,14.5f,49,3,.20f,Hall);
                Box(teal,11.5f,4.125f,49,3,2.65f,.20f);
                Body("Stores / header",11.5f,49,3,.20f,2.65f,2.8f);
                Box(slate,11.5f,2.832f,49,3.30f,.184f,.38f);
                Box(iron,11.5f,2.733f,48.843f,3.1f,.028f,.057f);
                Plate(L10n.T("STORES", "STOR"),P(11.5f,3.655f,48.786f),X,5.38f,1.03f,honey);
                Script("STOR  /  L2",P(11.5f,4.506f,48.891f),X,.214f,4.667f,paper);
                Plate("KELUAR  /  G",P(11.5f,3.118f,49.183f),-X,3.73f,.51f,mint);
                Box(iron,11.5f,.005f,49,3.11f,.01f,.309f);
                for (int s=-1;s<=1;s+=2)
                {
                    float x=11.5f+1.53f*s;
                    Box(iron,x,1.37f,49,.11f,2.74f,.382f);
                    Box(brass,x,1.408f,48.795f,.036f,2.53f,.038f);
                    Box(walnut,11.5f+2.99f*s,.297f,48.862f,2.85f,.594f,.109f);
                    for (int j=-4;j<=4;j++)
                        Box(iron,11.5f+2.99f*s+j*.301f,1.762f,48.846f,.078f,2.22f,.132f);
                    Stripe(P(11.50f+s*1.445f,.006f,49.25f),P(11.50f+s*1.445f,.006f,54.94f));
                    // Painted steel stock racks with individually strapped cartons.
                    float rack=11.5f+3.795f*s;
                    Body("Stores / shelving",rack,53.33f,1.057f,5.921f,2.82f);
                    for(int side=-1;side<=1;side+=2)
                    for(int j=0;j<3;j++)
                        Box(iron,rack+side*.478f,1.399f,50.418f+j*2.908f,.079f,2.798f,.084f);
                    for(int row=0;row<4;row++)
                    {
                        float y=.133f+row*.809f;
                        Box(slate,rack,y,53.328f,1.025f,.101f,5.82f);
                        Box(row%2==0 ? red : brass,rack-s*.507f,y,53.328f,.044f,.092f,5.76f);
                        if(row==3) continue;
                        for(int j=0;j<7;j++)
                        {
                            if((s+j*3+row)%7==0) continue;
                            float z=50.929f+j*.784f, h=.338f+((j*7+row*5+3*s+3)%4)*.085f;
                            float mid=y+.054f+h*.5f;
                            Box((j+row)%5==0?teal:walnut,rack,mid,z,.838f,h,.681f);
                            Box(brass,rack,mid,z,.848f,h+.013f,.065f);
                            Face(plaster,P(rack-s*.424f,mid+.057f,z+.154f),-Z*s*.183f,Y*.097f);
                        }
                    }
                }
                Wall("Stores / power riser",slate,11.5f,56.26f,5,1.48f,3.432f);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(louvre,11.5f+1.648f*s,1.344f,55.487f,1.413f,2.401f,.077f);
                    Box(iron,11.5f+.733f*s,1.246f,55.476f,.088f,2.444f,.117f);
                    Box(red,11.5f+.729f*s,1.754f,55.403f,.106f,.289f,.045f);
                }
                Plate(L10n.T("ELECTRICAL", "ELEKTRIK"),P(11.5f,2.83f,55.422f),X,3.68f,.531f,paper);
                // A lower steel ceiling changes both the scale and light temperature.
                Box(iron,11.5f,3.587f,53.056f,8.78f,.14f,7.838f);
                for (int i=-2;i<=2;i++)
                    Box(slate,11.5f+i*1.721f,3.416f,53.056f,.095f,.202f,7.822f);
                if(!fixturePack)
                for(int i=0;i<2;i++)
                {
                    float z=50.905f+i*3.231f;
                    Box(slate,11.5f,3.296f,z,2.295f,.131f,.357f);
                    for(int s=-1;s<=1;s+=2)
                        Box(i==0 ? mint : paper,11.5f,3.218f,z+s*.088f,2.142f,.063f,.057f);
                }
                Spot("Stores / work lamp",11.5f,3.098f,53.737f,0xbbeefb,17,6.08f);
            }

            // The blind side of the service room is also the gallery's final
            // exhibit: cast-bronze city silhouettes with a sun of inlaid amber.
            void ArchiveRelief()
            {
                var centre=P(6.852f,2.23f,53);
                Box(brass,centre,.084f*X,Y*3.29f,Z*6.512f);
                Face(teal,centre-X*.048f,-Z*6.383f,Y*3.147f);
                var sun=centre+P(-.054f,.337f,.934f);
                for(int j=-13;j<=13;j++)
                {
                    float width=1.83f*Mathf.Sin(Mathf.PI*.5f+Mathf.PI*j/28f);
                    float y=.917f*Mathf.Sin(j*Mathf.PI/28f);
                    float dy=.094f*Mathf.Cos(j*Mathf.PI/28f);
                    Face(honey,sun+Y*y,-Z*width,Y*dy);
                }
                for (int i=-11;i<=11;i++)
                {
                    float h=.62f+.312f*Mathf.Sin(i*3.96f)+.213f*Mathf.Cos(i*1.71f);
                    if(i==4 || i==6) h=1.59f;
                    var p=centre+P(-.092f,h*.5f-.925f,i*.258f);
                    Box(i%3==0?walnut:slate,p,.049f*X,Y*h,Z*.238f);
                    Box(brass,p+P(-.009f,h*.5f+.018f,0),X*.046f,Y*.052f,Z*.248f);
                    if(i==4 || i==6)
                        Box(brass,p+P(-.01f,h*.5f+.177f,0),X*.036f,Y*.32f,Z*.028f);
                }
                Face(brass,centre+P(-.127f,-.946f,0),-Z*6.23f,Y*.043f);
                Script("KUALA LUMPUR  /  1989",centre+P(-.056f,-1.235f,0),-Z,.202f,5.85f,paper);
            }

            void NightWindows()
            {
                WindowBank(P(-4.5f,0,57.085f),X,23,11);
                // Start beyond z = 41.45: the G storefronts extend behind the
                // original wall. No exterior skyline can bleed into a display.
                Wall("Window return",teal,-16.085f,40.30f,.17f,4f,Hall);
                Plate("L2",P(-15.947f,2.53f,40.30f),Z,2.75f,1.39f,honey);
                WindowBank(P(-16.085f,0,49.65f),Z,14.70f,7);
                // Modelled in the same frame as both window banks. No new
                // collision, navigation, global lighting, audio or camera changes.
                owner.quarter = Child(owner.transform, "KUALA LUMPUR  /  Night quarter");
                Transform district = owner.quarter.transform;
                NightCityData.Atmosphere(district,owner.owned);
                var landmark=Child(district, "KLCC  /  Precinct").transform;
                landmark.localPosition=P(-4.50f,-5.35f,78.80f);
                landmark.localRotation=Quaternion.Euler(0f,-7f,0f);
                landmark.localScale=Vector3.one*.0382f;
                using (new NightCityData.Scope(owner.owned))
                {
                    KualaLumpurDistrict.Build(district);
                    PetronasLandmark.Build(landmark);
                }
            }

            void WindowBank(Vector3 c,Vector3 r,float span,int panes)
            {
                var n=Vector3.Cross(Y,r);
                Body("City glazing",c.x,c.z,Mathf.Abs(r.x)*span+.17f,Mathf.Abs(r.z)*span+.17f,Hall);
                Box(teal,c+Y*.306f,r*span,Y*.612f,-n*.17f);
                // The west window bands meet the north ones edge-to-edge.
                // Only two trim runs end here; city mullions and physics stay put.
                float sillCut = r.z != 0f ? .0885f : 0f;
                float headCut = r.z != 0f ? .0155f : 0f;
                Box(brass,c+Y*.638f+n*.043f-r*(sillCut*.5f),r*(span-sillCut),Y*.063f,-n*.261f);
                Box(slate,c+Y*(Hall-.497f),r*span,Y*.994f,-n*.17f);
                Box(brass,c+Y*4.435f-r*(headCut*.5f),r*(span-headCut),Y*.051f,-n*.201f);
                for(int j=0;j<=panes;j++)
                {
                    var p=c+r*((j/(float)panes-.5f)*span);
                    Box(slate,p+Y*2.542f,r*.119f,Y*3.861f,-n*.162f);
                    Box(iron,p+Y*2.542f+n*.089f,r*.047f,Y*3.861f,-n*.034f);
                }
            }
        }
    }
}
