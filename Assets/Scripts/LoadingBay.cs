// BM world art: selected locally before scene load. Asset IDs stay stable.
// GALERI SERI / below the concourse.  All coordinates passed to SliceDemo
// are in mall space; fabrication below the lift uses metres above the B1 slab.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter
{
    public sealed class LoadingBay : IDisposable
    {
        public Vector3 HallCall    => V(11f, 1.35f, 12.87f);
        public Vector3 UpArrival   => V(11f, 0f, 14.35f);
        public Vector3 DownArrival => V(0f, Deck, 14f);
        public Vector3 ReturnCall  => V(0f, Deck + 1.35f, 12.25f);
        public Vector3 CrankPoint  => V(-2.83f, Deck + 1.22f, 31.25f);
        public Vector3 EscapePoint => V(0f, Deck, 33.5f);
        public Vector3 BreachPoint => V(-5f, Deck, 14.5f);
        public float Progress { get; private set; }
        public bool Open => Progress >= 1f;
        const float Deck = -6f;
        const double WindingTime = 7.0;
        static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        static Color RGB(int v) => new Color32((byte)(v >> 16),(byte)(v >> 8),(byte)v,255);

        readonly List<Object> assets = new List<Object>();
        Transform root, cellar, wheel, foot, stairsDoor, instructions;
        BoxCollider interlock;
        B1MechanismArt mechanism;
        float wheelDisplay, curtainRise;
#if TWINS_QA
        internal float CrankVisualPhase => wheelDisplay;
        internal float CurtainVisualRise => curtainRise;
#endif
        // Contact is read from the rendered sleeve, not a simulated player
        // hand or an independent timer. Old models remain a safe fallback.
        internal bool TryCrankGrip(out Vector3 center, out Vector3 axis, out Vector3 tangent)
        {
            if (mechanism != null && !disposed) return mechanism.TryGrip(out center, out axis, out tangent);
            center = axis = tangent = Vector3.zero;
            return false;
        }
        Light dockLamp, stairLamp;
        Material beacon;
        bool occupied, breached, disposed, shared;
        double seconds;
        float doorTravel;
        public bool InBasement
        {
            get => occupied;
            set
            {
                if (disposed || occupied == value) return;
                occupied = value;
                // Occupancy is local; the other guard and the Shopper may
                // still need the collision slab after this player rides up.
                cellar.gameObject.SetActive(value || shared);
                if (!value && !shared)
                {
                    Breached = false;
                    doorTravel = 0f;
                    stairsDoor.localPosition = V(-5.82f,0f,13.70f);
                }
                // The pursuit graph is sampled immediately after the lift ride.
                Physics.SyncTransforms();
            }
        }

        public bool Breached
        {
            get => breached;
            set
            {
                if (disposed || breached == value) return;
                breached = value;
                stairLamp.enabled = value;
            }
        }

        static Transform Node(Transform parent,string label,Vector3 at)
        {
            var go = new GameObject(label) { layer = 8 };
            go.transform.SetParent(parent,false);
            go.transform.localPosition = at;
            return go.transform;
        }

        public static LoadingBay Build(Transform parent)
        {
            var bay = new LoadingBay();
            try
            {
                bay.root = Node(parent,"Service lift  /  G + B1",Vector3.zero);
                bay.cellar = Node(bay.root,"B1 / Receiving dock",Y * Deck);
                bay.cellar.gameObject.SetActive(false);
                bay.mechanism = B1MechanismArt.TryBuild(bay.cellar, asset => bay.Own(asset));
                new Workshop(bay).Build();
                return bay;
            }
            catch { bay.Dispose(); throw; }
        }

        LoadingBay() { }
        T Own<T>(T asset) where T : Object { assets.Add(asset); return asset; }
        static void Release(Object asset)
        {
            if (!asset) return;
            if (Application.isPlaying) Object.Destroy(asset);
            else Object.DestroyImmediate(asset);
        }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (root) root.gameObject.SetActive(false);
            Release(root ? root.gameObject : null);
            foreach (var asset in assets) Release(asset);
            assets.Clear();
        }

        // A non-return pawl holds the exact height between pulls and lift trips.
        // The director supplies unpaused simulation time and owns reach, audio,
        // noise investigation and the ending. No separate Update/input loop.
        public void Tick(float dt,bool cranking)
        {
            if (!occupied || disposed || !(dt > 0f) || float.IsInfinity(dt)) return;
            MoveStairDoor(dt);
            if (!cranking || Open) return;
            seconds += dt;
            SetTravel(seconds >= WindingTime - .000001 ? 1f : (float)(seconds / WindingTime));
        }

        // Separate local floor/visibility state from the shared hatch and winch.
        // A late snapshot can establish any travel, including a previously opened
        // door, without replaying 20 seconds of winding on the guest.
        internal void OpenCoop()
        {
            if (disposed || shared) return;
            shared = true;
            cellar.gameObject.SetActive(true);
            Physics.SyncTransforms();
        }

        internal void TickCoop(float dt, float progress, bool breached, bool easeWheel = false)
        {
            if (disposed) return;
            OpenCoop();
            Breached = breached;
            if (dt > 0f && !float.IsInfinity(dt)) MoveStairDoor(dt);
            if (float.IsNaN(progress) || float.IsInfinity(progress)) return;
            float target = Mathf.Clamp01(progress);
            if (target != Progress) SetTravel(target,easeWheel);
            if (mechanism != null && easeWheel && !Open && dt > 0f && !float.IsInfinity(dt) && wheelDisplay != Progress)
            {
                // The guest receives winding samples at ~7.7 Hz. Ease just
                // the visible hand-wheel; collapse a large or final reconcile.
                float alpha = 1f - Mathf.Exp(-22f * Mathf.Min(.12f,dt));
                wheelDisplay = Mathf.Abs(wheelDisplay-Progress) < .00001f ? Progress :
                    Mathf.Lerp(wheelDisplay,Progress,alpha);
                mechanism.Pose(wheelDisplay,curtainRise);
            }
        }

        void MoveStairDoor(float dt)
        {
            float target = breached ? 1f : 0f;
            if (target != doorTravel)
            {
                doorTravel = Mathf.MoveTowards(doorTravel,target,dt);
                stairsDoor.localPosition = V(-5.82f - Mathf.SmoothStep(0f,1.76f,doorTravel),0f,13.70f);
            }
        }

        void SetTravel(float target,bool easeWheel=false)
        {
            bool wasOpen = Open;
            float previous = Progress;
            Progress = target;
            // The counterweight takes up the last part of the travel as the
            // retaining pin clears. Nothing traversable until the final latch.
            float rise = 1.69f * Progress + .91f * Mathf.SmoothStep(0f,1f,(Progress - .946f) / .054f);
            if (mechanism != null)
            {
                curtainRise = rise;
                if (!easeWheel || Progress < previous || Progress - previous > .07f || Open)
                    wheelDisplay = Progress;
                mechanism.Pose(wheelDisplay,curtainRise);
            }
            else
            {
                wheel.localRotation = Quaternion.Euler(0f,0f,-1800f * Progress);
                foot.localPosition = Y * rise;
                Fold(rise);
            }
            if (Open == wasOpen) return;
            interlock.enabled = !Open;
            instructions.gameObject.SetActive(!Open);
            Color signal = RGB(Open ? 0x54ffac : 0xff9239);
            beacon.SetColor("_BaseColor",signal);
            beacon.SetColor("_EmissionColor",signal.linear * (Open ? 2.9f : 2.65f));
            dockLamp.color = Open ? signal : RGB(0xff9535);
            Physics.SyncTransforms();
        }

        // A pressed-steel sectional door bends through its guide and retracts
        // over the *inside* of the ramp, never into the floor of the mall above.
        const int Slats = 28, VerticesPerSlat = 24;
        const float Pitch = .11f, Drum = .44f, Spring = 2.84f;
        readonly Vector3[] skin = new Vector3[Slats * VerticesPerSlat];
        readonly Vector3[] normals = new Vector3[Slats * VerticesPerSlat];
        Mesh curtain;
        static Vector3 Guide(float distance,float offset)
        {
            float s = distance - Spring;
            if (s <= 0f) return V(0f,distance,31.8f - offset);
            float bend = Mathf.PI * Drum * .5f;
            if (s >= bend) return V(0f,Spring + Drum + offset,31.8f + Drum + s - bend);
            return V(0f,Spring + (Drum + offset) * Mathf.Sin(s / Drum),
                      31.8f + Drum - (Drum + offset) * Mathf.Cos(s / Drum));
        }

        void Sheet(ref int k,Vector3 start,Vector3 end,Vector3 right)
        {
            var normal = Vector3.Cross(end - start,right).normalized;
            skin[k] = start - right; normals[k++] = normal;
            skin[k] = end   - right; normals[k++] = normal;
            skin[k] = end   + right; normals[k++] = normal;
            skin[k] = start + right; normals[k++] = normal;
        }

        void Fold(float height)
        {
            int k = 0;
            Vector3 width = X * 2.28f;
            for (int i = 0; i < Slats; i++)
            {
                float h = height + i * Pitch;
                for (int side = -1; side <= 1; side += 2)
                {
                    var a = Guide(h,.013f * side);
                    var b = Guide(h + .018f,.030f * side);
                    var c = Guide(h + .098f,.030f * side);
                    var d = Guide(h + Pitch,.013f * side);
                    Sheet(ref k,a,b,width * side);
                    Sheet(ref k,b,c,width * side);
                    Sheet(ref k,c,d,width * side);
                }
            }
            curtain.SetVertices(skin,0,skin.Length,MeshUpdateFlags.DontRecalculateBounds);
            curtain.SetNormals(normals,0,normals.Length,MeshUpdateFlags.DontRecalculateBounds);
        }

        void MakeCurtain(Material steel)
        {
            curtain = Own(new Mesh { name = "B1 | articulated shutter" });
            curtain.MarkDynamic();
            Fold(0f);
            int[] indices = new int[skin.Length / 4 * 6];
            for (int i = 0,k = 0; i < skin.Length; i += 4)
            {
                indices[k++] = i; indices[k++] = i + 1; indices[k++] = i + 2;
                indices[k++] = i; indices[k++] = i + 2; indices[k++] = i + 3;
            }
            curtain.triangles = indices;
            curtain.bounds = new Bounds(V(0f,1.75f,33.1f),V(4.7f,3.7f,3f));
            var node = Node(cellar,curtain.name,Vector3.zero);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = curtain;
            node.gameObject.AddComponent<MeshRenderer>().sharedMaterial = steel;
        }

        // Static parts are collected by finish in short lighting sectors. No
        // per-rail, per-louvre, per-crate or moving-slat GameObjects.
        sealed class Batch
        {
            readonly List<Vector3> pos = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> tri = new List<int>();
            public void Quad(Vector3 c,Vector3 r,Vector3 u,bool slab=false)
            {
                var p = c - (r + u) * .5f;
                int i = pos.Count;
                pos.Add(p); pos.Add(p + u); pos.Add(p + u + r); pos.Add(p + r);
                float x = Vector3.Dot(p,r.normalized) * .48f, y = Vector3.Dot(p,u.normalized) * .48f;
                float w = r.magnitude * .48f, h = u.magnitude * .48f;
                if(slab) { x=0f;y=0f;w=1f;h=1f; }
                uv.Add(new Vector2(x,y)); uv.Add(new Vector2(x,y+h));
                uv.Add(new Vector2(x+w,y+h)); uv.Add(new Vector2(x+w,y));
                tri.Add(i); tri.Add(i+1); tri.Add(i+2);
                tri.Add(i); tri.Add(i+2); tri.Add(i+3);
            }
            public void Cap(Vector3 a,Vector3 b,Vector3 c)
            {
                int i = pos.Count;
                pos.Add(a); pos.Add(b); pos.Add(c);
                uv.Add(new Vector2(0,0)); uv.Add(new Vector2(1,0)); uv.Add(new Vector2(0,1));
                tri.Add(i); tri.Add(i+1); tri.Add(i+2);
            }
            public void Bake(LoadingBay bay, Transform parent, Material mat)
            {
                var mesh = bay.Own(new Mesh {name = mat.name});
                if (pos.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(pos); mesh.SetUVs(0,uv); mesh.SetTriangles(tri,0);
                mesh.RecalculateNormals();
                if(mat.IsKeywordEnabled("_NORMALMAP")) mesh.RecalculateTangents();
                var node = Node(parent,mat.name,Vector3.zero);
                node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var render = node.gameObject.AddComponent<MeshRenderer>();
                render.sharedMaterial = mat;
                if (mat.IsKeywordEnabled("_EMISSION")) render.shadowCastingMode = ShadowCastingMode.Off;
                mesh.UploadMeshData(true);
            }
        }

        sealed class Workshop
        {
            readonly LoadingBay bay;
            readonly Shader lit;
            readonly Dictionary<Material,Batch> groups = new Dictionary<Material,Batch>();
            Transform part;
            readonly Material concrete, wet, ink, steel, bright, teal, oxide, ochre, wood, tape;
            readonly Material ice, milk, gold, red, jade, rubber;

            Material Paint(string name,int rgb,float metal,float smooth,float glow=0,string tile=null)
            {
                var c = RGB(rgb);
                var mat = bay.Own(new Material(lit) { name = "Receiving | " + name });
                mat.SetColor("_BaseColor",c);
                mat.SetFloat("_Metallic",metal);
                mat.SetFloat("_Smoothness",smooth);
                if (tile != null)
                {
                    var tex = Resources.Load<Texture2D>("Corridor/" + tile);
                    if (tex) mat.SetTexture("_BaseMap",tex);
                }
                if (glow > 0f)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor",c.linear * glow);
                }
                return mat;
            }
            public Workshop(LoadingBay bay)
            {
                this.bay = bay;
                lit = Shader.Find("Universal Render Pipeline/Lit");
                if (!lit) throw new InvalidOperationException("Loading bay requires the mall's URP Lit shader.");
                concrete = Paint("Poured concrete",0xaaa9a2,.01f,.28f,0,"Mineral");
                wet = Paint("Damp screed",0x737e81,.07f,.68f,0,"Mineral");
                ink = Paint("Gunmetal",0x29333a,.42f,.42f);
                steel = Paint("Folded steel",0x77868d,.56f,.43f);
                bright = Paint("Nickel",0xb0bfc2,.62f,.60f);
                rubber = Paint("Rubber buffers",0x151b21,.01f,.31f);
                teal = Paint("Petrol enamel",0x136368,.19f,.45f);
                oxide = Paint("Vermilion",0xbb472e,.19f,.40f);
                ochre = Paint("Safety yellow",0xffb535,.25f,.48f);
                wood = Paint("Ply",0xac7750,.01f,.28f,0,"Mineral");
                tape = Paint("Waxed carton",0xd8b17d,.01f,.26f,0,"Mineral");
                WingDetail.Slab(wet,"WingDock",1f,.85f);
                WingDetail.Patina(ink,"WingBrush"); WingDetail.Patina(steel,"WingBrush");
                WingDetail.Patina(bright,"WingBrush"); WingDetail.Patina(rubber,"WingEnamel");
                WingDetail.Patina(teal,"WingEnamel"); WingDetail.Patina(oxide,"WingEnamel");
                WingDetail.Patina(ochre,"WingEnamel"); WingDetail.Patina(wood,"WingPly");
                WingDetail.Patina(tape,"WingPly");
                ice = Paint("Fluorescent tubes",0xdfe5dd,0,.40f,.98f);
                milk = Paint("Ivory transfer",0xfff4d8,0,.28f,1.16f);
                gold = Paint("Amber markers",0xf0bb70,0,.32f,1.21f);
                red = Paint("Stairwell pilot",0xff5947,0,.29f,1.65f);
                jade = Paint("Return pilot",0x32e5ac,0,.29f,1.52f);
                bay.beacon = Paint("Interlock lamp",0xff9239,0,.32f,2.65f);
            }

            Batch Group(Material m)
            {
                if (!groups.TryGetValue(m,out var data)) groups.Add(m,data = new Batch());
                return data;
            }
            void Sector(Transform next)
            {
                foreach (var pair in groups) pair.Value.Bake(bay,part,pair.Key);
                groups.Clear();
                part = next;
            }
            void Q(Material m,Vector3 c,Vector3 r,Vector3 u) => Group(m).Quad(c,r,u);
            void Box(Material m,Vector3 c,Vector3 r,Vector3 u,Vector3 f)
            {
                Q(m,c-f*.5f,r,u); Q(m,c+f*.5f,-r,u);
                Q(m,c+r*.5f,f,u); Q(m,c-r*.5f,-f,u);
                Q(m,c+u*.5f,r,f); Q(m,c-u*.5f,r,-f);
            }
            void Box(Material m,float x,float y,float z,float w,float h,float d)
                => Box(m,V(x,y,z),X*w,Y*h,Z*d);
            BoxCollider Solid(string label,float x,float y,float z,float w,float h,float d)
            {
                var col = Node(part,label,V(x,y,z)).gameObject.AddComponent<BoxCollider>();
                col.size = V(w,h,d);
                return col;
            }
            Light Lamp(string label,Vector3 p,int tint,float intensity,float range,bool spot=false)
            {
                var t = Node(part,label,p);
                var light = t.gameObject.AddComponent<Light>();
                light.color = RGB(tint); light.intensity = intensity;
                light.range = range; light.shadows = LightShadows.None;
                light.type = spot ? LightType.Spot : LightType.Point;
                if (spot)
                {
                    t.localRotation = Quaternion.Euler(90f,0f,0f);
                    light.spotAngle = 119f; light.innerSpotAngle = 71f;
                }
                return light;
            }

            // Sealed rods and ring segments share the same local basis. The
            // end caps are true fans, not narrow or degenerate quadrilaterals.
            void Rod(Material m,Vector3 a,Vector3 b,float radius,int facets=10,bool caps=true)
            {
                var axis = (b-a).normalized;
                var p = Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f ? X : Y).normalized * radius;
                var q = Vector3.Cross(axis,p);
                Vector3 prev = p;
                var g = Group(m);
                for (int i=1; i<=facets; ++i)
                {
                    float phase = i * (2f*Mathf.PI/facets);
                    var v = i==facets ? p : p * Mathf.Cos(phase) + q * Mathf.Sin(phase);
                    g.Quad((a+b+prev+v)*.5f,b-a,v-prev);
                    if (caps) { g.Cap(a,a+v,a+prev); g.Cap(b,b+prev,b+v); }
                    prev=v;
                }
            }

            // Match the concourse single-stroke sign alphabet on both lift stops.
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
            void Text(string line,Vector3 c,Vector3 right,float height,float maxWidth,Material paint,bool layered=false)
            {
                float pitch=Mathf.Min(height*.9f,maxWidth/line.Length);
                float drawing=pitch*.74f;
                float stroke=Mathf.Min(.106f*height,pitch*.145f);
                var axis=Vector3.Cross(Y,right);
                for(int index=0;index<line.Length;index++)
                {
                    if(!Alphabet.TryGetValue(line[index],out var path))continue;
                    Vector3 origin=c+right*((index-(line.Length-1)*.5f)*pitch-drawing*.5f)+Y*(height*.5f);
                    for(int j=0;j<path.Length;)
                    {
                        Vector3 prev=Vector3.zero;
                        bool has=false;
                        while(j<path.Length && path[j]!=' ')
                        {
                            Vector3 pt=origin+right*((path[j++]-'0')*.2f*drawing)-Y*((path[j++]-'0')*height/7);
                            if(has && (pt-prev).sqrMagnitude>.0000001f)
                            {
                                var tangent=(pt-prev).normalized;
                                var perp=Vector3.Cross(tangent,axis).normalized;
                                Q(paint,(pt+prev)*.5f+axis*(layered?j*.00009f:0f),pt-prev+tangent*(stroke*.76f),perp*stroke);
                            }
                            prev=pt;has=true;
                        }
                        j++;
                    }
                }
            }

            void Board(string title,string small,Vector3 p,Vector3 right,float width,float height,Material accent)
            {
                var n = Vector3.Cross(Y,right);
                Box(ink,p,right*width,Y*height,-n*.075f);
                Q(teal,p+n*.039f,right*(width-.058f),Y*(height-.052f));
                Q(rubber,p+n*.041f,right*(width-.077f),Y*(height-.071f));
                Q(accent,p+n*.043f-right*(width*.46f),right*.029f,Y*(height*.66f));
                Q(accent,p+n*.043f+right*(width*.46f),right*.029f,Y*(height*.66f));
                Text(title,p+n*.045f+Y*(height*.124f),right,height*.35f,width*.82f,milk);
                Text(small,p+n*.046f-Y*(height*.237f),right,height*.155f,width*.79f,accent);
            }

            void Reader(float x,float z,bool down)
            {
                // The visible center reader, not a tiny side switch, is the aim point.
                Box(ink,x,1.35f,z,.35f,.49f,.09f);
                Box(steel,x,1.35f,z+.046f,.30f,.444f,.015f);
                Box(rubber,x,1.35f,z+.056f,.259f,.40f,.012f);
                Text(down?"B1":"G",V(x,1.443f,z+.065f),-X,.093f,.215f,down?gold:jade);
                float slope = down ? .062f : -.062f;
                for (int s=-1;s<=1;s+=2)
                {
                    Vector3 r = X*.082f + Y*(slope*s);
                    Q(down?gold:jade,V(x+s*.037f,1.317f,z+.066f),r,Vector3.Cross(r,Z).normalized*.019f);
                }
                Q(down?gold:jade,V(x,1.197f,z+.066f),-X*.14f,Y*.014f);
                for (int i=-1;i<=1;i+=2)
                {
                    Box(ink,x+i*1.18f,.59f,z-.056f,.058f,1.18f,.045f);
                    Box(down?gold:jade,x+i*1.18f,.64f,z-.027f,.032f,.86f,.018f);
                }
            }

            void GroundLanding()
            {
                // The G badge reader travels with the centre leaf of the lift
                // in ShopperAlcove. The guard, hall target and sill stay fixed.
                Board(L10n.T("B1 / LOADING BAY", "B1 / DOK"),L10n.T("LIF SERVIS   /   STAFF ONLY", "LIF SERVIS   /   STAF SAHAJA"),V(11f,3.61f,12.72f),-X,3.32f,.72f,gold);
                Solid("Service lift | G reader guard",11f,1.39f,12.57f,3.18f,2.78f,.25f);
                for (int s=-1;s<=1;s+=2)
                {
                    Box(ink,11f+s*1.53f,1.39f,12.821f,.082f,2.78f,.063f);
                    Box(bright,11f+s*1.53f,1.46f,12.858f,.022f,2.54f,.017f);
                }
                // A projecting blade faces travellers coming from the security desk.
                Board("B1",L10n.T("LIFT", "LIF"),V(12.55f,3.61f,13.405f),-Z,1.14f,.72f,gold);
                Board("B1",L10n.T("LIFT", "LIF"),V(12.63f,3.61f,13.405f),Z,1.14f,.72f,gold);
                Box(ink,12.59f,3.61f,12.779f,.146f,.29f,.22f);
                Q(ochre,V(11f,.005f,13.04f),X*3.16f,Z*.060f);
                for (int i=-5;i<=5;i++)
                    Q(ochre,V(11f+i*.274f,.005f,12.91f),X*.10f,Z*.158f+X*.083f);
            }

            void LowerLanding()
            {
                Box(ink,0,1.58f,12.043f,3.54f,3.16f,.076f);
                for (int s=-1;s<=1;s+=2)
                {
                    Box(steel,.648f*s,1.31f,12.102f,1.279f,2.62f,.042f);
                    Box(ink,1.36f*s,1.39f,12.113f,.124f,2.78f,.14f);
                    Box(bright,1.342f*s,1.36f,12.185f,.065f,2.72f,.015f);
                    Box(jade,1.51f*s,1.42f,12.112f,.035f,2.57f,.06f);
                    for (int k=0;k<4;k++)
                        Box(ink,.65f*s,.167f+k*.105f,12.13f,1.18f,.033f,.017f);
                }
                Box(steel,0,2.72f,12.112f,2.79f,.17f,.11f);
                Box(ink,0,3.21f,12.25f,3.76f,.16f,.58f);
                Box(ice,0,3.115f,12.411f,2.63f,.038f,.11f);
                Text("B1",V(0,2.952f,12.10f),-X,.169f,.61f,jade);
                Board(L10n.T("G / MALL", "G / GALERI"),L10n.T("RETURN LIFT", "LIF KE G"),V(0,2.13f,12.165f),-X,1.75f,.657f,jade);
                Reader(0f,12.155f,false);
                Board(L10n.T("G / CONCOURSE", "G / RUANG UTAMA"),L10n.T("LIF SERVIS   /   RETURN", "LIF SERVIS   /   KEMBALI"),V(0,3.803f,12.093f),-X,3.63f,.74f,jade);
                Solid("B1 lift reveal",0,1.41f,12.06f,3.46f,2.82f,.23f);
                Q(ochre,V(0,.006f,12.61f),X*3.55f,Z*.065f);
                for (int i=-6;i<=6;i++)
                    Q(ochre,V(i*.257f,.006f,12.414f),X*.081f,Z*.226f+X*.132f);
            }

            void Stairs()
            {
                // The partly recessed stair run is a stage entrance for the
                // shopper, not an unmarked second way out of the basement.
                Box(rubber,-5f,1.61f,12.047f,2.55f,3.22f,.083f);
                for (int j=0;j<7;j++)
                {
                    float y = .17f*(j+1);
                    // Below the folded nosing, not another material on its top plane.
                    float core = y - .004f;
                    Box(ink,-5f,core*.5f,13.23f-j*.173f,1.72f,core,.173f);
                    Box(steel,-5f,y-.022f,13.244f-j*.173f,1.73f,.044f,.18f);
                }
                for (int s=-1;s<=1;s+=2)
                {
                    Box(concrete,-5f+s*1.05f,1.61f,12.775f,.39f,3.22f,1.49f);
                    Box(oxide,-5f+s*.896f,1.35f,13.537f,.108f,2.70f,.119f);
                    Box(ink,-5f+s*1.076f,.404f,13.532f,.31f,.808f,.059f);
                }
                Box(concrete,-5f,2.988f,12.775f,1.72f,.464f,1.49f);
                Box(oxide,-5f,2.7f,13.538f,1.896f,.124f,.12f);
                Board("TANGGA",L10n.T("STAIRS   /   03", "STAF   /   03"),V(-5f,3.007f,13.59f),-X,2.15f,.55f,red);
                Box(ink,-5f,3.396f,12.81f,2.71f,.35f,1.82f);
                Box(red,-5f,3.294f,13.735f,.42f,.057f,.059f);
                Solid("Stair enclosure",-5.835f,1.77f,12.938f,3.705f,3.54f,1.905f);
                bay.stairLamp = Lamp("Stairwell | breach",V(-5f,2.28f,13.82f),0xff412d,9f,4.2f);
                bay.stairLamp.enabled = false;

                Box(ink,-5.835f,2.631f,13.755f,3.58f,.119f,.239f);
                bay.stairsDoor = Node(bay.cellar,"B1 | sliding stair door",V(-5.82f,0,13.70f));
                Sector(bay.stairsDoor);
                Box(teal,.827f,1.32f,0,1.652f,2.627f,.084f);
                for (int s=-1;s<=1;s+=2)
                {
                    Box(ink,.82f,1.91f,s*.042f,.698f,.702f,.044f);
                    for (int k=0;k<5;k++)
                        Box(steel,.82f,1.66f+k*.121f,s*.069f,.525f,.049f,.028f);
                    Box(bright,.818f,.165f,s*.044f,1.52f,.225f,.021f);
                    Box(ink,.939f,1.04f,s*.091f,1.255f,.146f,.124f);
                    Box(oxide,.939f,1.04f,s*.163f,1.077f,.079f,.039f);
                }
                // The sliding leaf never swings through the approach path.
            }

            void RetainingWall(int s,float lo,float hi)
            {
                float z=(lo+hi)*.5f, length=hi-lo;
                Q(concrete,V(s*9f,2.3f,z),-Z*(length*s),Y*4.6f);
                Q(teal,V(s*8.991f,.79f,z),-Z*(length*s),Y*1.58f);
                Q(ochre,V(s*8.988f,1.62f,z),-Z*(length*s),Y*.058f);
                Box(ink,s*8.96f,.18f,z,.08f,.36f,length);
                if(lo==12f) lo-=.2f;
                if(hi==37f) hi+=.2f;
                Solid("B1 retaining wall",s*9.1f,2.3f,(hi+lo)*.5f,.2f,4.6f,hi-lo);
            }

            void PlantBoundary(bool paired)
            {
                const float half=CoopWingLayout.Half, head=CoopWingLayout.Head, door=CoopWingLayout.Door;
                const float south=CoopWingLayout.PlantSouth, north=CoopWingLayout.PlantNorth;
                Sector(Node(bay.cellar,paired?"B1 / Plant access":"B1 / East lining",Vector3.zero));
                CoopStores.WingWall(part,paired);
                if(!paired) { RetainingWall(1,12f,37f); return; }
                RetainingWall(1,12f,south-half);
                RetainingWall(1,south+half,north-half);
                RetainingWall(1,north+half,37f);
                for(int i=0;i<2;++i)
                {
                    float z=i==0?south:north;
                    float h=4.6f-head;
                    Solid("Plant / lintel",9.1f,head+h*.5f,z,.2f,h,door);
                    Q(concrete,V(9,head+h*.5f,z),-Z*door,Y*h);
                    Q(steel,V(9.1f,head,z),X*.2f,-Z*door);
                    // The original continuous landing already carries both
                    // crossings up to x=9.20. Only its top finish was shorter.
                    Q(steel,V(9.1f,0,z),X*.2f,Z*door);
                    Box(ink,8.941f,head+.065f,z,.107f,.13f,door+.28f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        float jamb=z+(half+.07f)*side;
                        Box(steel,9.0375f,head*.5f,jamb,.325f,head,.14f);
                        Box(rubber,8.859f,.604f,jamb,.044f,1.208f,.139f);
                        for(int k=0;k<4;++k)
                            Q(ochre,V(8.832f,.227f+k*.239f,jamb),-Z*.138f+Y*(side*.071f),Y*.116f);
                    }
                    Box(gold,8.875f,head+.048f,z,.026f,.035f,door);
                    Board(L10n.T("PLANT ROOM", "BILIK LOJI"),i==0?L10n.T("BILIK LOJI / 01", "PINTU / 01"):L10n.T("BILIK LOJI / 02", "PINTU / 02"),
                        V(8.862f,3.613f,z),-Z,2.92f,.692f,gold);
                }
            }

            void Structure()
            {
                // Watertight slab and tunnel. Floors and trims remain separate;
                // the character only rides this flat slab and the large proxies.
                Group(wet).Quad(V(0,0,24.5f),X*18f,Z*25f,true);
                Q(concrete,V(0,4.6f,24.5f),X*18f,-Z*25f);
                Solid("B1 / continuous landing",0,-.1f,24.5f,18.4f,.2f,25.4f);
                Solid("B1 ceiling",0,4.69f,24.5f,18.4f,.18f,25.4f);
                for (int s=-1;s<=1;s+=2)
                {
                    if(s<0) RetainingWall(s,12f,37f);
                    float z=24.5f+s*12.5f;
                    Q(concrete,V(0,2.3f,z),X*(18f*s),Y*4.6f);
                    Q(teal,V(0,.79f,z-s*.011f),X*(18f*s),Y*1.58f);
                    Q(ochre,V(0,1.62f,z-s*.011f),X*(18f*s),Y*.058f);
                    Solid("B1 end wall",0,2.3f,z+s*.10f,18.4f,4.6f,.20f);
                    // Split dock wall: an actual 4.50 m x 3 m aperture.
                    Box(concrete,s*5.625f,2.3f,31.84f,6.75f,4.6f,.29f);
                    Solid("Dock wall",s*5.625f,2.3f,31.84f,6.75f,4.6f,.29f);
                    Q(teal,V(s*5.625f,.83f,31.692f),X*6.75f,Y*1.66f);
                    Q(ochre,V(s*5.625f,1.7f,31.691f),X*6.75f,Y*.060f);
                    Box(ink,s*5.625f,.175f,31.646f,6.75f,.35f,.099f);
                }
                Box(concrete,0,3.8f,31.62f,4.5f,1.60f,.175f);
                Solid("Shutter lintel",0,3.8f,31.62f,4.5f,1.60f,.175f);
                for (int i=0;i<5;i++)
                {
                    float z=15.25f+i*4.0f;
                    Box(concrete,0,4.335f,z,18,.53f,.36f);
                    Box(ink,0,4.073f,z,18,.042f,.431f);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Box(concrete,s*8.76f,2.03f,z,.48f,4.061f,.48f);
                        Box(teal,s*8.733f,.823f,z,.543f,1.646f,.525f);
                        Box(ochre,s*8.73f,1.678f,z,.562f,.064f,.546f);
                        Solid("Perimeter pier",s*8.75f,2f,z,.5f,4f,.54f);
                        Box(steel,s*4.78f,3.987f,z,.066f,.189f,.074f);
                        Box(steel,s*6.09f,3.834f,z,.066f,.48f,.074f);
                        Box(steel,s*5.433f,3.598f,z,1.45f,.057f,.125f);
                    }
                }
                for (int s=-1;s<=1;s+=2)
                {
                    Rod(oxide,V(s*5.16f,3.821f,12.01f),V(s*5.16f,3.821f,31.688f),.132f,12);
                    Rod(steel,V(s*5.643f,3.781f,12.01f),V(s*5.643f,3.781f,31.688f),.094f);
                    Rod(ochre,V(s*5.91f,3.781f,12.01f),V(s*5.91f,3.781f,31.688f),.044f,8);
                    Box(steel,s*2.81f,3.978f,21.72f,1.08f,.37f,19.43f);
                    Box(ink,s*2.81f,3.782f,21.72f,.924f,.041f,19.43f);
                    for (int j=0;j<10;j++)
                    {
                        float z=13f+j*2f;
                        Box(bright,s*2.81f,3.949f,z,1.128f,.46f,.048f);
                        Rod(ink,V(s*5.16f,3.821f,z),V(s*5.16f,3.821f,z+.116f),.165f,12);
                        Box(steel,s*2.81f,4.324f,z,.07f,.413f,.07f);
                    }
                }
            }

            void LightAndMarkings()
            {
                for (int j=0;j<4;j++)
                {
                    float z=14.78f+j*4.17f;
                    bool sodium = j==1 || j==3;
                    float x = j==1 ? -1.6f : j==2 ? 1.6f : 0f;
                    for (int s=-1;s<=1;s+=2)
                    {
                        Box(steel,x+s*1.28f,4.119f,z,.035f,.95f,.032f);
                        Box(ink,x+s*1.47f,3.586f,z,.129f,.18f,.563f);
                    }
                    Box(ink,x,3.62f,z,2.942f,.13f,.53f);
                    Box(bright,x,3.552f,z,2.79f,.061f,.454f);
                    for (int i=-1;i<=1;i++)
                    {
                        var mat=(i==1 && j==1)?steel:sodium?gold:ice;
                        Rod(mat,V(x-1.38f,3.494f,z+i*.136f),V(x+1.38f,3.494f,z+i*.136f),.036f,8);
                    }
                    for (int k=-4;k<=4;k++)
                        Box(ink,x+k*.313f,3.45f,z,.017f,.017f,.54f);
                    Lamp("Pool / dock strip",V(x,3.381f,z),
                        sodium?0xffc47b:0x9fe5f4,j==1?18f:29f,8.8f,true);
                }
                Lamp("Cold spill / storage",V(-6.71f,2.93f,21.12f),0x69caec,9f,5.1f);
                Lamp("Tail / forklift",V(5.73f,2.84f,19.06f),0xff7f3d,9f,5f);
                for (int s=-1;s<=1;s+=2)
                {
                    Q(ochre,V(s*2.081f,.005f,22.24f),X*.084f,Z*18.77f);
                    Q(ink,V(s*2.217f,.005f,22.24f),X*.033f,Z*18.77f);
                    Q(tape,V(s*4.971f,.003f,22f),X*.055f,Z*12.95f);
                    for (int i=0;i<8;i++)
                        Q(ochre,V(s*2.327f,.006f,14.44f+i*2.127f),X*.26f,Z*.07f);
                    for (int i=0;i<7;i++)
                        Q(tape,V(s*6.862f,.004f,14.69f+i*2.56f),X*3.47f,Z*.045f);
                }
                foreach (float z in new[]{16.31f,21.64f,27.20f})
                {
                    Q(ochre,V(0,.005f,z),X*.195f,Z*1.44f);
                    for (int s=-1;s<=1;s+=2)
                        Q(ochre,V(s*.327f,.006f,z+.335f),X*.73f-Z*(s*.836f),Z*.284f);
                }
                foreach (float z in new[]{18.95f,29.11f})
                {
                    Q(rubber,V(0,.007f,z),X*9.54f,Z*.245f);
                    for (int i=-42;i<=42;i++)
                        Q(steel,V(i*.111f,.009f,z),X*.055f,Z*.207f);
                    for (int i=-1;i<=1;i++)
                        Q(ink,V(0,.012f,z+.081f*i),X*9.55f,Z*.019f);
                }
            }


            // Each crate has a readable face under direct torch light. Full
            // detail is baked into the same batches as the cardboard and rack.
            void Inbound(float x,float z,int rows)
            {
                for(int i=-1;i<=1;i++)
                    for(int side=-1;side<=1;side+=2)
                    {
                        var centre=V(x+i*.545f,.078f,z+side*.58f);
                        Rod(ink,centre-Z*(side*.002f),centre+Z*(side*.006f),.024f,8);
                        Rod(steel,centre+Z*(side*.005f),centre+Z*(side*.01f),.013f,6);
                    }
                for(int r=0;r<rows;r++)
                    foreach(int s in new[]{-1,1})
                    {
                        float y=.42f+.46f*r;
                        float px=x+s*.313f;
                        // Two paper-board end protectors plus tension tape.
                        foreach(int e in new[]{-1,1})
                        {
                            Box(wood,px+s*.303f,y,z+e*.496f,.021f,.448f,.055f);
                            Box(wood,px+s*.281f,y,z+e*.519f,.068f,.446f,.011f);
                            Box(rubber,px+s*.311f,y,z+.278f*e,.008f,.456f,.028f);
                            Box(rubber,px,y+.228f,z+.278f*e,.612f,.005f,.029f);
                            var face=V(px,y,z+e*.516f);
                            var lateral=-X*e;
                            var normal=Z*e;
                            var at=face+normal*.011f-lateral*.154f-Y*.066f;
                            Q(tape,at,lateral*.156f,Y*.171f);
                            for(int side=-1;side<=1;side+=2)
                            {
                                var q=at+lateral*(side*.036f)+normal*.004f;
                                Q(ink,q,lateral*.013f,Y*.1f);
                                Q(ink,q+Y*.029f-lateral*.012f,lateral*.014f,Y*.043f+lateral*.027f);
                                Q(ink,q+Y*.029f+lateral*.012f,lateral*.014f,Y*.043f-lateral*.027f);
                            }
                            Q(ink,at-Y*.057f+normal*.004f,lateral*.119f,Y*.009f);
                            if(r+1==rows)
                            {
                                var stamp=face+normal*.012f+Y*.145f+lateral*.131f;
                                Q(ink,stamp,lateral*.162f,Y*.068f);
                                Text(s<0?"KUL":"GS",stamp+normal*.005f,lateral,.044f,.139f,tape,true);
                            }
                        }
                        var sideLabel=V(px+s*.317f,y-.056f,z+.041f);
                        var sideR=Z*s;
                        Q(concrete,sideLabel,sideR*.29f,Y*.136f);
                        for(int k=0;k<17;k++)
                            Q(ink,sideLabel+X*(s*.004f)+sideR*(k*.014f-.112f),sideR*(k%4==0?.009f:.005f),Y*.067f);
                    }
            }

            void Stanchion(float x,float z)
            {
                float s=Mathf.Sign(x);
                var n=-X*s;var right=-Z*s;
                for(int j=-1;j<=1;j++)
                {
                    var a=V(x-s*.655f,0,z+j*2.24f);
                    // Punched slots in the uprights and a riveted base shoe.
                    for(int k=0;k<24;k++)
                    {
                        float h=.667f+k*.096f;
                        if(Mathf.Abs(h-1.24f)<.1f || Mathf.Abs(h-2.367f)<.1f)continue;
                        var p=a+n*.058f+Y*h;
                        Q(ink,p,right*.024f,Y*.047f);
                        Q(steel,p+Y*.023f+n*.002f,right*.03f,Y*.005f);
                    }
                    foreach(float h in new[]{.28f,.468f,1.239f,2.367f})
                    {
                        var pos=a+Y*h+n*(h<.5f?.082f:.063f);
                        Rod(ink,pos-n*.002f,pos+n*.01f,.032f,10);
                        Rod(bright,pos+n*.009f,pos+n*.022f,.02f,6);
                    }
                }
                for(int j=0;j<3;j++)for(int k=0;k<4;k++)
                {
                    float y=.113f+j*1.127f;float cz=z+(k-1.5f)*1.08f;
                    var label=V(x-s*.696f,y,cz)+right*.197f;
                    Q(tape,label,right*.422f,Y*.121f);
                    var strip=label-right*.119f;
                    Q(teal,strip+n*.005f,right*.158f,Y*.106f);
                    Text(j==0?"A":j==1?"B":"C",strip+n*.009f,right,.065f,.103f,tape,true);
                    for(int d=0;d<12;d++)
                    {
                        var line=label+n*.006f+right*(.006f+d*.014f);
                        Q(ink,line,right*(d%4==2?.009f:.004f),Y*.073f);
                    }
                }
                // Side bracing on the end planes, not in the retrievable bays.
                foreach(int side in new[]{-1,1})
                    for(int j=0;j<2;j++)
                    {
                        var centre=V(x,.698f+1.127f*j,z+side*2.302f);
                        var a=V(1.281f,(j%2==0?1:-1)*1.112f,0);
                        var b=Vector3.Cross(Z,a).normalized;
                        Box(steel,centre,a,b*.069f,Z*.025f);
                        foreach(int e in new[]{-1,1})
                        {
                            var pin=centre+a*(e*.491f);
                            Rod(ink,pin-Z*(side*.027f),pin+Z*(side*.021f),.033f,9);
                            Rod(bright,pin+Z*(side*.019f),pin+Z*(side*.026f),.022f,6);
                        }
                    }
            }

            void DriverConsole(float x,float z)
            {
                // Angled three-spoke wheel with a knurled rim. Its column
                // intersects at the centre, not at the lower edge.
                var c=V(x,1.31f,z+.497f);
                var n=(Y*.973f+Z*.232f).normalized;
                var b=Vector3.Cross(n,X);
                var last=c+X*.197f;
                for(int k=1;k<=24;k++)
                {
                    float phase=k*Mathf.PI/12f;
                    var radial=X*Mathf.Cos(phase)+b*Mathf.Sin(phase);
                    var next=c+radial*.197f;
                    Rod(rubber,last,next,.021f,8,false);
                    if(k%8==0)Rod(ink,c+radial*.037f,c+radial*.2f,.018f,8);
                    if(k==6)Rod(ochre,last,next,.022f,8,false);
                    last=next;
                }
                Rod(ink,c-n*.031f,c+n*.023f,.058f,16);
                Rod(ochre,c+n*.022f,c+n*.031f,.04f,12);
                // A short circular speed gauge, two rubber pedals and bellows.
                var dash=V(x-.278f,1.172f,z+.67f);
                Box(ink,dash,X*.304f,Y*.214f,Z*.13f);
                Rod(steel,dash-Z*.055f,dash-Z*.076f,.089f,16);
                Rod(rubber,dash-Z*.074f,dash-Z*.081f,.075f,16);
                for(int k=-4;k<=4;k++)
                {
                    float angle=k*.506f;
                    var rad=X*Mathf.Sin(angle)+Y*Mathf.Cos(angle);
                    var tangent=X*Mathf.Cos(angle)-Y*Mathf.Sin(angle);
                    Q(bright,dash-Z*.085f+rad*.059f,tangent*.005f,rad*.012f);
                }
                Q(oxide,dash-Z*.088f-X*.017f-Y*.009f,X*.045f+Y*.025f,Y*.008f-X*.004f);
                foreach(int side in new[]{-1,1})
                {
                    var p=V(x+.176f*side,.755f,z+.578f);
                    Rod(steel,p-Z*.006f,p+Z*.11f-Y*.139f,.017f,8);
                    Box(rubber,p,X*.117f,Y*.132f+Z*.079f,Z*.032f-Y*.019f);
                    for(int k=-2;k<=2;k++)
                        Box(ink,p+(Y*.022f+Z*.013f)*k-Z*.018f,X*.096f,Y*.008f,Z*.012f);
                }
                // Brushed-metal warning beacon skirt.
                for(int step=0;step<4;step++)
                {
                    float h=2.556f+.032f*step;
                    Rod(ochre,V(x+.55f,h,z-.617f),V(x+.55f,h+.009f,z-.617f),.087f,16,false);
                }
            }

            void DockIron()
            {
                foreach(int s in new[]{-1,1})
                {
                    float x=s*.665f;
                    for(int i=0;i<3;i++)
                    {
                        var p=V(s*1.269f,.327f+i*.861f,36.722f);
                        Box(steel,p,X*.092f,Y*.188f,Z*.049f);
                        Rod(bright,p+Y*.116f-Z*.038f,p-Y*.116f-Z*.038f,.019f,9);
                        for(int j=-1;j<=1;j+=2)
                            Rod(ink,p+Y*(j*.063f)-Z*.019f-X*(s*.027f),p+Y*(j*.063f)-Z*.031f-X*(s*.027f),.009f,6);
                    }
                    var basePlate=V(x,.241f,36.724f);
                    foreach(int side in new[]{-1,1})
                        for(int k=-2;k<=2;k++)
                        {
                            var pin=basePlate+X*(k*.266f)+Y*(side*.127f);
                            Rod(bright,pin,pin-Z*.009f,.013f,8);
                        }
                    // Glass seal, woven backing and a labelled panic bar.
                    for(int j=-1;j<=1;j+=2)
                    {
                        Box(rubber,x+j*.193f,1.787f,36.655f,.017f,.89f,.04f);
                        Box(rubber,x,1.787f+j*.427f,36.652f,.391f,.014f,.04f);
                    }
                    for(int j=-7;j<=7;j++)
                        Q(steel,V(x,1.787f+.052f*j,36.644f),X*.344f,Y*.005f);
                    Text("TEKAN",V(x,1.044f,36.541f),X,.065f,.52f,ink,true);
                    var closer=V(x+s*.282f,2.321f,36.703f);
                    Box(steel,closer,X*.359f,Y*.096f,Z*.091f);
                    Rod(ink,closer-Z*.046f,closer-Z*.074f,.025f,8);
                    Rod(ink,closer-Z*.073f,closer-X*(.193f*s)+Y*.09f-Z*.132f,.014f,7);
                    Rod(bright,closer-X*(.193f*s)+Y*.09f-Z*.132f,closer-X*(.501f*s)+Y*.099f-Z*.074f,.013f,7);
                }
            }

            void Pallet(float x,float z,int rows)
            {
                if(WingDetail.Fine)Inbound(x,z,rows);
                for (int i=-1;i<=1;i++)
                    Box(wood,x+i*.545f,.071f,z,.119f,.142f,1.16f);
                for (int i=0;i<6;i++)
                    Box(tape,x,.164f,z-.492f+i*.197f,1.345f,.052f,.156f);
                for (int r=0;r<rows;r++)
                    for (int s=-1;s<=1;s+=2)
                    {
                        float y=.42f+.46f*r;
                        Box((r+1==rows && s>0)?wood:tape,x+s*.313f,y,z,.617f,.455f,1.03f);
                        Box(ink,x+s*.313f,y,z,.055f,.459f,1.038f);
                        Box(wood,x+s*.313f,y+.063f,z,.621f,.084f,1.036f);
                        Q(concrete,V(x+s*.313f+.146f,y-.032f,z-.522f),X*.177f,Y*.117f);
                        for(int k=0;k<3;k++)
                            Q(ink,V(x+s*.313f+.108f+k*.026f,y-.044f,z-.525f),X*.009f,Y*.05f);
                    }
            }

            void Rack(float x,float z,bool tall)
            {
                float sign = Mathf.Sign(x);
                if(WingDetail.Fine)Stanchion(x,z);
                Solid("Storage / racks",x,1.48f,z,1.49f,2.96f,4.67f);
                for(int s=-1;s<=1;s+=2)
                {
                    for(int j=-1;j<=1;j++)
                    {
                        Box(teal,x+s*.655f,1.54f,z+j*2.24f,.11f,3.08f,.114f);
                        Box(ochre,x+s*.655f,.286f,z+j*2.24f,.165f,.572f,.165f);
                        Box(ink,x+s*.655f,.09f,z+j*2.24f,.186f,.18f,.184f);
                    }
                }
                for(int j=0;j<3;j++)
                {
                    float y=.113f+j*1.127f;
                    Box(steel,x,y,z,1.27f,.092f,4.57f);
                    for(int s=-1;s<=1;s+=2)
                        Box(oxide,x+s*.644f,y,z,.094f,.152f,4.55f);
                    for(int k=0;k<4;k++)
                    {
                        if ((j==2 && !tall && k!=0) || (j==1 && k==2)) continue;
                        float cz=z+(k-1.5f)*1.08f;
                        float h=(j==2?.425f:.590f)+.092f*((j*7+k*3+(x<0?1:2))%4);
                        Material cardboard=(j+k)%3==0 ? wood : tape;
                        Box(cardboard,x,y+.053f+.5f*h,cz,1.157f,h,.952f);
                        Box((k%2)==1?ink:teal,x,y+.055f+.5f*h,cz,1.168f,h+.007f,.065f);
                        Box(wood,x,y+.092f+.68f*h,cz,1.169f,.076f,.963f);
                        Q(concrete,V(x-sign*.59f,y+.31f,cz+.23f),-Z*(sign*.214f),Y*.142f);
                        for(int b=0;b<5;b++)
                            Q(ink,V(x-sign*.592f,y+.306f,cz+.18f+b*.017f),-Z*(sign*.008f),Y*.073f);
                    }
                }
            }


            // Tread blocks, interleaved hub recesses and the star of wheel nuts
            // share the wheel's own axis. No silhouettes exceed the collision rig.
            void ServiceTruck(float x,float z)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 outboard=X*s;
                    for(int i=-1;i<=1;i+=2)
                    {
                        float r=i==1?.424f:.354f;
                        var centre=V(x+.723f*s,r,z+.969f*i);
                        var cap=centre+outboard*.234f;
                        for(int k=0;k<24;++k)
                        {
                            float a=(k+.5f)*(Mathf.PI/12);
                            var rad=Z*Mathf.Sin(a)+Y*Mathf.Cos(a);
                            var d=Z*Mathf.Cos(a)-Y*Mathf.Sin(a);
                            // Shoulder blocks, central ribs and swept channels.
                            if(Mathf.Cos(a)>-.96f)
                                foreach(int j in new[]{-1,1})
                                {
                                    var longAxis=X*.172f+d*(.033f*j);
                                    var shortAxis=d*(.123f*r)-X*(.024f*r*j);
                                    Box(rubber,centre+rad*(r-.008f)+X*(j*.103f),longAxis,rad*.038f,shortAxis);
                                }
                            if(k%3!=0)continue;
                            Rod(ink,cap-outboard*.002f+rad*r*.502f,cap+outboard*.004f+rad*r*.502f,r*.086f,9);
                            var nut=cap+(rad*.992f+d*.118f)*(r*.355f);
                            Rod(steel,nut-outboard*.002f,nut+outboard*.022f,.023f,6);
                            Rod(ink,nut+outboard*.021f,nut+outboard*.025f,.011f,6);
                        }
                        Rod(ochre,centre+outboard*.275f,centre+outboard*.285f,r*.15f,12);
                    }
                    // Clamped lines, hydraulic ram and rear safety lamps.
                    var hx=x+.273f*s;
                    Rod(ink,V(hx,.384f,z+1.242f),V(hx,1.245f,z+1.242f),.071f,12);
                    Rod(steel,V(hx,1.224f,z+1.242f),V(hx,2.607f,z+1.242f),.038f,12);
                    for(int k=0;k<6;k++)
                        Rod(ochre,V(hx,.537f+k*.124f,z+1.242f),V(hx,.56f+k*.124f,z+1.242f),.077f,12);
                    Vector3 prev=V(hx,.427f,z+1.167f);
                    for(int k=1;k<=20;k++)
                    {
                        float u=k*.05f;
                        var next=V(hx+.16f*s*Mathf.Sin(u*Mathf.PI),.427f+u*2.17f,z+1.168f-.053f*Mathf.Sin(u*2f*Mathf.PI));
                        Rod(rubber,prev,next,.019f,7,false);prev=next;
                    }
                    for(int k=0;k<6;k++)
                        Box(steel,x+s*(.546f+.031f*k),1.117f,z-1.487f,.006f,.092f,.007f);
                    Box(ink,x+s*.568f,1.116f,z-1.453f,.102f,.151f,.056f);
                    Box(ice,x+s*.568f,1.115f,z-1.484f,.076f,.082f,.01f);
                    // Inside wheel arch inspection plate; retain aisle clearance.
                    Box(steel,x+.824f*s,.973f,z-.571f,.011f,.226f,.337f);
                    for(int k=0;k<5;k++)Box(ink,x+.831f*s,.901f+k*.033f,z-.568f,.005f,.018f,k==0?.095f:.251f);
                    Rod(ink,V(x+.742f*s,1.836f,z+.56f),V(x+.89f*s,2.066f,z+.436f),.019f,8);
                    Box(ink,x+.895f*s,2.071f,z+.428f,.137f,.198f,.052f);
                    Box(steel,x+.895f*s,2.071f,z+.399f,.112f,.157f,.011f);
                }
                // Padded seat, pedals and distinct levers with moulded grips.
                for(int k=-3;k<=3;k++)
                {
                    Box(ink,x+k*.086f,1.105f,z+.138f,.064f,.018f,.487f);
                    Box(rubber,V(x+k*.086f,1.385f,z-.14f),X*.062f,Y*.536f-Z*.075f,Z*.021f);
                }
                for(int k=0;k<3;k++)
                {
                    Vector3 v=V(x+.301f+.109f*k,.744f,z+.512f);
                    Vector3 d=Y*(.494f+k*.043f)-Z*(.076f+k*.033f);
                    Rod(steel,v,v+d,.014f,7);
                    Rod(k==0?oxide:rubber,v+d-Y*.034f,v+d+Y*.039f,.036f,10);
                    for(int j=0;j<5;j++)Rod(ink,v+Y*(j*.02f),v+Y*(j*.02f+.017f),.054f-.004f*j,8);
                }
                // Grille recesses and stamped ribs on the two panels.
                for(int i=-4;i<=4;i++)
                {
                    Box(ink,x+i*.102f,1.128f,z-1.443f,.069f,.177f,.014f);
                    Box(steel,x+i*.102f,1.137f,z-1.452f,.018f,.163f,.01f);
                }
            }


            void Pressing(Material m,float x,float y,float z,float w,float h,float d,float radius,float lip)
            {
                if(!WingDetail.Fine){Box(m,x,y,z,w,h,d);return;}
                // Rolled edge with rounded corners. The four loops share the
                // same angular division, so the mitres meet without pinholes.
                const int step=6, count=4*(step+1);
                Vector3 Corner(int index,int level)
                {
                    int quadrant=index/(step+1), k=index%(step+1);
                    float angle=(quadrant+k/(float)step)*Mathf.PI*.5f;
                    float sx=(quadrant==0||quadrant==3)?1:-1;
                    float sz=quadrant<2?1:-1;
                    float rad=radius-((level==0||level==3)?lip:0);
                    float depth=level==0?-h*.5f:level==1?-h*.5f+lip:level==2?h*.5f-lip:h*.5f;
                    return V(x+sx*(w*.5f-radius)+rad*Mathf.Cos(angle),y+depth,z+sz*(d*.5f-radius)+rad*Mathf.Sin(angle));
                }
                var g=Group(m);
                for(int i=0;i<count;i++)
                {
                    int j=(i+1)%count;
                    g.Cap(V(x,y-h*.5f,z),Corner(i,0),Corner(j,0));
                    g.Cap(V(x,y+h*.5f,z),Corner(j,3),Corner(i,3));
                    for(int stepY=0;stepY<3;stepY++)
                    {
                        var a=Corner(i,stepY);var b=Corner(i,stepY+1);
                        var u=Corner(j,stepY+1);var v=Corner(j,stepY);
                        g.Cap(a,b,u);g.Cap(a,u,v);
                    }
                }
            }

            void Forklift()
            {
                // Parked with its forks down, in a separate lane to the right.
                const float x=5.72f,z=21.25f;
                if(WingDetail.Fine)ServiceTruck(x,z);
                Solid("Counterbalance truck",x,1.27f,z,2.02f,2.54f,3.13f);
                Solid("Lowered forks",x,.118f,z+2.138f,1.15f,.236f,1.37f);
                Pressing(ink,x,.441f,z,1.566f,.355f,2.63f,.11f,.023f);
                Pressing(ochre,x,.899f,z-.748f,1.642f,.727f,1.385f,.152f,.052f);
                Pressing(ink,x,1.262f,z-.756f,1.591f,.092f,1.306f,.164f,.029f);
                Pressing(rubber,x,.546f,z-1.414f,1.74f,.274f,.168f,.076f,.032f);
                Box(ink,x,.834f,z-1.46f,.913f,.313f,.06f);
                Text("GS / 09",V(x,.837f,z-1.493f),X,.147f,.827f,milk);
                for (int s=-1;s<=1;s+=2)
                {
                    Box(red,x+s*.627f,1.117f,z-1.453f,.228f,.097f,.065f);
                    Pressing(ochre,x+s*.73f,.783f,z+.088f,.17f,.291f,1.466f,.071f,.027f);
                    if(WingDetail.Fine)
                    {
                        // Grab rail bolted to the driver's side frame.
                        var anchor=V(x+s*.746f,1.658f,z-.64f);
                        var handle=anchor+X*(s*.157f);
                        Rod(ink,handle-Y*.344f,handle+Y*.344f,.024f,10);
                        foreach(int sign in new[]{-1,1})
                        {
                            Rod(steel,anchor+Y*(sign*.419f),handle+Y*(sign*.339f),.018f,9);
                            Rod(steel,anchor+Y*(sign*.419f),anchor+Y*(sign*.419f)+X*(s*.021f),.037f,8);
                        }
                        for(int j=0;j<4;j++)
                        {
                            var edge=V(x+s*.827f,1.286f,z-.609f+j*.141f);
                            Q(ochre,edge+Y*.025f-X*(s*.133f),X*.164f,Z*.051f);
                        }
                    }
                    Box(ink,x+s*.704f,1.695f,z-.64f,.102f,1.591f,.103f);
                    Box(ink,V(x+s*.704f,1.627f,z+.721f),X*.095f,Y*1.68f-Z*.372f,Z*.121f);
                    Box(ink,x+s*.722f,2.442f,z-.029f,.106f,.102f,1.62f);
                    Box(bright,x+s*.711f,2.396f,z+.872f,.224f,.135f,.128f);
                    Box(ink,x+s*.580f,1.443f,z+1.364f,.135f,2.786f,.194f);
                    Box(steel,x+s*.441f,1.397f,z+1.423f,.1f,2.632f,.115f);
                    Box(steel,x+s*.37f,.465f,z+1.532f,.109f,.845f,.079f);
                    Box(ink,x+s*.37f,.09f,z+2.13f,.14f,.086f,1.397f);
                    for (int i=-1;i<=1;i+=2)
                    {
                        float r=i>0?.424f:.354f;
                        var p=V(x+s*(WingDetail.Fine?.723f:.753f),r,z+i*.969f);
                        Rod(rubber,p-X*.212f,p+X*.212f,r,WingDetail.Fine?32:16);
                        if(WingDetail.Fine)
                        {
                            var n=X*s;
                            Rod(rubber,p+n*.211f,p+n*.216f,r*.928f,32);
                            Rod(ink,p+n*.215f,p+n*.218f,r*.807f,32);
                            Rod(rubber,p+n*.217f,p+n*.222f,r*.778f,32);
                            Rod(steel,p+n*.22f,p+n*.225f,r*.668f,24);
                        }
                        Rod(steel,p+s*.212f*X,p+s*.234f*X,r*.64f,WingDetail.Fine?24:12);
                        Rod(ink,p+s*.234f*X,p+s*.276f*X,r*.25f,8);
                    }
                }
                for(int i=-2;i<=2;i++)
                    Box(ink,x+i*.26f,2.458f,z-.011f,.096f,.061f,1.635f);
                Box(ink,x,2.438f,z-.787f,1.52f,.145f,.144f);
                Box(ochre,x,2.438f,z+.757f,1.52f,.145f,.144f);
                Box(ink,x,2.708f,z+1.366f,1.283f,.165f,.151f);
                for (int i=0;i<4;i++) Box(steel,x,.266f+i*.193f,z+1.521f,1.47f,.082f,.072f);
                Pressing(rubber,x,1.015f,z+.077f,.712f,.166f,.634f,.087f,.039f);
                Box(rubber,V(x,1.357f,z-.22f),X*.712f,Y*.743f-Z*.104f,Z*.143f);
                Rod(ink,V(x,.743f,z+.756f),V(x,1.312f,z+.50f),.046f);
                if(WingDetail.Fine)DriverConsole(x,z);
                else Rod(ink,V(x,1.31f,z+.49f),V(x,1.337f,z+.567f),.195f,12);
                Rod(ink,V(x+.55f,2.455f,z-.617f),V(x+.55f,2.54f,z-.617f),.106f);
                Rod(gold,V(x+.55f,2.54f,z-.617f),V(x+.55f,2.676f,z-.617f),.085f,12);
            }

            void Storage()
            {
                Rack(-7.32f,18.41f,true); Rack(-7.32f,24.46f,false);
                Rack(7.32f,27.82f,true);
                Pallet(-6.89f,28.698f,3);
                Solid("Manifest / timber skid",-6.89f,.799f,28.698f,1.38f,1.598f,1.19f);
                Pallet(5.72f,24.818f,2);
                Solid("Manifest / bonded goods",5.72f,.563f,24.818f,1.38f,1.126f,1.19f);
                for(int s=-1;s<=1;s+=2)
                {
                    float x = s*6.04f;
                    Board(s==-1?L10n.T("STORES", "STOR"):L10n.T("RECEIVING", "PENERIMAAN"),"B1  /  01",V(x,3.13f,30.52f),X,2.65f,.574f,gold);
                    Box(steel,x,3.774f,30.52f,.059f,.796f,.061f);
                }
                // Wall paint large enough to read from the return lift.
                Text("B1",V(5.17f,2.571f,12.035f),-X,1.645f,3.61f,teal);
                Text(L10n.T("LOADING BAY", "DOK PEMUNGGAHAN"),V(5.17f,1.03f,12.036f),-X,.294f,3.72f,milk);
                for (int j=0;j<3;j++)
                {
                    float x=3.95f+1.66f*j;
                    Pallet(x,14.47f,1+(j%2));
                    Solid("Lift / inbound pallet",x,j%2==0?.328f:.56f,14.47f,1.38f,j%2==0?.656f:1.12f,1.19f);
                }
                Forklift();
            }

            void ExitRun()
            {
                // The delivery lane continues well beyond the completion sensor:
                // a lit fire exit to the street, never a view outside the level.
                for(int s=-1;s<=1;s+=2)
                {
                    Box(concrete,s*2.394f,2.30f,34.48f,.288f,4.60f,5.04f);
                    Solid("Outbound guide",s*2.394f,2.30f,34.48f,.288f,4.60f,5.04f);
                    // Set the three painted returns on separate end planes.
                    Box(teal,s*2.232f,.72f,34.48f,.052f,1.44f,5.032f);
                    Box(ochre,s*2.221f,1.451f,34.48f,.074f,.064f,5.04f);
                    Box(ink,s*2.178f,.321f,34.48f,.121f,.391f,5.048f);
                    Box(steel,s*2.129f,3.256f,33.739f,.109f,.171f,3.249f);
                    Q(ochre,V(s*1.661f,.006f,34.49f),X*.083f,Z*4.98f);
                    for(int j=0;j<6;j++)
                    {
                        float z=32.35f+j*.79f;
                        Box(ink,s*2.17f,.758f,z,.135f,.334f,.178f);
                        Box(jade,s*2.091f,.758f,z,.032f,.132f,.069f);
                    }
                }
                Box(ink,0,3.805f,35.062f,4.5f,.34f,3.734f);
                for(int j=0;j<5;j++)
                    Box(ice,0,3.615f,33.667f+j*.682f,2.897f,.056f,.079f);
                Board("KELUAR",L10n.T("PRESS E   /   STREET", "TEKAN E   /   JALAN"),V(0f,2.93f,36.76f),X,3.275f,.725f,jade);
                Box(ink,0f,1.274f,36.895f,2.86f,2.548f,.162f);
                Box(bright,0f,2.426f,36.803f,2.66f,.048f,.039f);
                Box(bright,0f,1.183f,36.803f,.023f,2.38f,.039f);
                for (int s=-1;s<=1;s+=2)
                {
                    float x = s*.665f;
                    Box(teal,x,1.212f,36.791f,1.298f,2.369f,.095f);
                    Box(steel,x,.241f,36.741f,1.228f,.352f,.031f);
                    Box(ink,x,1.787f,36.718f,.477f,.954f,.081f);
                    Box(bright,x,1.787f,36.667f,.362f,.847f,.031f);
                    for(int j=-2;j<=2;j++)
                        Box(steel,x+j*.069f,1.787f,36.641f,.009f,.851f,.024f);
                    Box(ink,x,1.044f,36.675f,1.071f,.223f,.131f);
                    Box(ochre,x,1.044f,36.579f,.954f,.115f,.065f);
                    Box(steel,s*1.334f,1.212f,36.736f,.077f,2.434f,.141f);
                    Box(ink,s*1.842f,.673f,36.742f,.742f,.216f,.213f);
                    for (int j=-1;j<=1;j++)
                        Q(ochre,V(s*1.842f+j*.196f,.671f,36.625f),X*.103f,Y*.179f+X*.081f);
                    Q(jade,V(s*.28f,.006f,33.478f),X*.626f-Z*(s*.665f),Z*.183f);
                }
                Q(jade,V(0,.005f,33.101f),X*.156f,Z*1.041f);
                if(WingDetail.Fine)DockIron();
                Solid("B1 / street egress",0,1.26f,36.787f,4.5f,2.52f,.487f);
                Lamp("Street / blue spill",V(0,2.918f,34.11f),0x89defc,24f,6.45f);
            }

            // Static steel guide, strike plate, bollards and the lit indicator.
            void Portal()
            {
                bay.interlock = Solid("B1 / shutter interlock",0,1.5f,31.8f,4.50f,3f,.20f);
                Box(ink,0,3.557f,31.425f,4.96f,1.09f,.365f);
                Board("KELUAR / EXIT",L10n.T("01   /   LOADING BAY", "01   /   DOK PEMUNGGAHAN"),V(0,3.62f,31.18f),X,4.67f,.802f,jade);
                // The fascia's folded end caps sit outside the painted housing.
                Box(steel,0,3.031f,31.419f,4.968f,.116f,.424f);
                Box(bay.beacon,0,2.96f,31.276f,4.198f,.048f,.084f);
                bay.dockLamp = Lamp("Door 01 | interlock",V(-2.69f,2.39f,30.631f),0xff9535,4.22f,3.72f);
                for (int s=-1;s<=1;s+=2)
                {
                    if (bay.mechanism == null)
                    {
                        Box(ink,s*2.327f,1.491f,31.636f,.193f,2.982f,.221f);
                        Box(steel,s*2.247f,1.489f,31.597f,.068f,2.978f,.212f);
                        Box(ink,s*2.324f,1.513f,31.969f,.17f,3.026f,.167f);
                        for (int i=0;i<8;i++)
                            Q(ochre,V(s*2.34f,.203f+i*.356f,31.515f),X*.14f-Y*(s*.086f),Y*.173f);
                    }
                    Box(ink,s*2.284f,1.85f,31.438f,.225f,.41f,.143f);
                    Box(bay.beacon,s*2.284f,1.85f,31.358f,.125f,.293f,.034f);
                    for (int j=0;j<2;j++)
                    {
                        float x=s*(5.793f+j*2.21f);
                        Rod(ink,V(x,.002f,30.594f),V(x,.161f,30.594f),.223f);
                        Rod(ochre,V(x,.161f,30.594f),V(x,.922f,30.594f),.103f);
                        for (int i=0;i<2;i++)
                            Rod(ink,V(x,.403f+i*.226f,30.594f),V(x,.513f+i*.226f,30.594f),.108f);
                        Rod(steel,V(x,.923f,30.594f),V(x,.962f,30.594f),.104f);
                        Solid("Steel bollard",x,.488f,30.594f,.315f,.976f,.315f);
                    }
                }
                Text("01",V(4.779f,2.464f,31.677f),X,1.193f,2.09f,teal);
                Text("B1",V(-5.537f,2.463f,31.677f),X,1.19f,2.109f,teal);
                Board(L10n.T("< EXIT", "< KELUAR"),L10n.T("SHUTTER OPEN", "PINTU TERBUKA"),V(3.924f,1.22f,31.639f),X,2.147f,.577f,jade);
                // Vents flank the marker. The header and wall lamps turn green on release.
                for (int s=-1;s<=1;s+=2)
                {
                    Box(ink,s*7.64f,2.088f,31.646f,1.57f,1.783f,.149f);
                    for (int k=0;k<12;k++)
                        Box(steel,s*7.64f,1.405f+k*.121f,31.523f,1.394f,.056f,.152f);
                }
            }

            static Vector3 Rim(Vector3 radial,int index)
            {
                float a = (index % 8) * (Mathf.PI * .25f);
                return radial * (.314f + .033f * Mathf.Cos(a)) + Z * (.033f * Mathf.Sin(a));
            }

            void Winch()
            {
                // Machine fixed to the left return, within sight of the shutter.
                // Its collision stop remains behind the E target, clear of rays.
                const float x=-2.83f,y=1.22f;
                Box(ink,x,1.23f,31.58f,.781f,1.48f,.211f);
                Box(ochre,x,1.24f,31.475f,.742f,1.401f,.043f);
                Box(ink,x,1.21f,31.45f,.682f,1.192f,.063f);
                Box(steel,x,.569f,31.595f,.587f,1.136f,.214f);
                Box(rubber,x,.106f,31.525f,.747f,.212f,.289f);
                Solid("B1 / winch body",x,.984f,31.493f,.773f,1.968f,.35f);
                Board(L10n.T("OPEN", "BUKA"),L10n.T("EXIT >", "KELUAR >"),V(x,2.148f,31.51f),X,1.085f,.443f,jade);
                Text("01",V(x,.712f,31.403f),X,.105f,.38f,milk);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(steel,x+s*.18f,2.62f,31.61f,.083f,1.673f,.147f);
                    for (int t=-1;t<=1;t+=2)
                        Rod(bright,V(x+s*.289f,y+t*.528f,31.402f),V(x+s*.289f,y+t*.528f,31.427f),.022f,6);
                }
                Box(steel,-2.587f,3.182f,31.564f,.978f,.184f,.166f);
                Rod(steel,V(x,y,31.362f),V(x,y,31.436f),.266f,24);
                Rod(rubber,V(x,y,31.349f),V(x,y,31.367f),.235f,24);
                Rod(bright,V(x,y,31.283f),V(x,y,31.36f),.097f,16);

                if (bay.mechanism != null) return;
                bay.wheel = Node(bay.cellar,"B1 / five turns",V(x,y,31.312f));
                Sector(bay.wheel);
                Vector3 prev=X;
                for(int k=1;k<=32;k++)
                {
                    float angle=k*Mathf.PI/16f;
                    var r=k==32 ? X : X*Mathf.Cos(angle)+Y*Mathf.Sin(angle);
                    var ring=Group(k<=3?bright:ochre);
                    for(int j=0;j<8;j++)
                    {
                        var a=Rim(prev,j); var b=Rim(r,j);
                        var c=Rim(r,j+1); var d=Rim(prev,j+1);
                        ring.Cap(a,b,c); ring.Cap(a,c,d);
                    }
                    if (k%4==0)
                    {
                        Rod(ink,r*.042f+Z*.013f,r*.294f,.026f,8);
                        Rod(bright,r*.276f,r*.324f,.039f,8);
                    }
                    if (k%2==0)
                        Box(ochre,r*.169f+Z*.021f,r*.076f,Vector3.Cross(Z,r)*.035f,Z*.021f);
                    prev=r;
                }
                Rod(ochre,Z*-.041f,Z*.036f,.094f,16);
                Rod(steel,Z*-.059f,Z*-.041f,.054f,6);
                var handle = X*.259f;
                Rod(bright,handle-Z*.183f,handle+Z*.024f,.022f);
                Rod(rubber,handle-Z*.168f,handle-Z*.042f,.039f,12);
                Rod(ochre,handle-Z*.188f,handle-Z*.165f,.041f,12);
                for (int j=0;j<4;j++)
                    Rod(ink,handle-Z*(.071f+j*.022f),handle-Z*(.078f+j*.022f),.041f,12);
            }

            void Curtain()
            {
                if (bay.mechanism != null) return;
                bay.MakeCurtain(steel);
                bay.foot = Node(bay.cellar,"B1 / moving safety shoe",Vector3.zero);
                Sector(bay.foot);
                Box(ink,0,.117f,31.8f,4.49f,.183f,.134f);
                Box(rubber,0,.026f,31.8f,4.46f,.052f,.102f);
                Box(bright,0,.209f,31.8f,4.467f,.031f,.148f);
                for (int j=-8;j<=8;j++)
                    Q(ochre,V(j*.25f,.114f,31.726f),X*.126f,Y*.134f+X*.089f);
            }

            public void Build()
            {
                Sector(bay.root);
                GroundLanding();
                Sector(Node(bay.cellar,"B1 / receiving hall",Vector3.zero));
                Structure();
                LightAndMarkings();
                Storage();
                LowerLanding();
                Stairs();
                Sector(Node(bay.cellar,"B1 / exit lane",Vector3.zero));
                ExitRun();
                Portal();
                Winch();
                Curtain();
                bay.instructions = Node(bay.cellar,"Dock | crank prompts",Vector3.zero);
                Sector(bay.instructions);
                Board(L10n.T("< CRANK", "< ENGKOL"),L10n.T("RELEASE SHUTTER", "BUKA PINTU GULUNG"),V(3.924f,1.22f,31.56f),X,2.152f,.584f,gold);
                Board(L10n.T("HOLD E", "TAHAN E"),L10n.T("WIND CRANK", "PUTAR ENGKOL"),V(-2.83f,2.148f,31.43f),X,1.087f,.446f,gold);
                PlantBoundary(false);
                PlantBoundary(true);
                Sector(null);
            }
        }
    }
}

