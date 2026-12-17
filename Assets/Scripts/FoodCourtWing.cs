// BM world art: selected locally before scene load. Asset IDs stay stable.
// LAST SHUTTER: Twin Wings | G / Medan Selera Seri
// One switched, on-demand camera per active observer. The roller leaves
// protect the stamp trays, never an aisle, an exit, or the other guard.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace LastShutter
{
    internal sealed class FoodCourtWing : MonoBehaviour
    {
        static readonly Vector3 X=Vector3.right, Y=Vector3.up, Z=Vector3.forward;
        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        static Color32 Tone(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        static readonly Vector3[] stamps = { V(14.52f,1.16f,4.85f), V(20.65f,1.16f,-9.18f), V(33.48f,1.16f,4.85f) };
        static readonly Vector3[] desks = { V(20.5f,1.30f,11.24f), V(28.6f,1.30f,-10.64f) };
        static readonly Vector3[] faces = { X,Z,-X };
        static readonly string[] names = { "NASI LEMAK","MI KARI","KOPI TARIK" };
        internal static Vector3 Stamp(int index) => stamps[index];
        internal static Vector3 Monitor(int index) => desks[index];
        internal static Vector3 Stand(int index)
        {
            if(index<2) return desks[index] - Y*1.30f + (index==0 ? -Z:Z);
            return stamps[index-2] - Y*1.16f + faces[index-2];
        }

        static Vector3 Eye(int i) => Stand(i+2) + 2.97f*Y + 3.68f*faces[i] + 1.28f*Vector3.Cross(faces[i],Y);
        static Vector3 Sight(int i) => Stand(i+2) - faces[i]*.55f + 1.31f*Y;
        static FoodCourtWing active;
        readonly List<Object> owned=new List<Object>(42);
        readonly Transform[] curtain=new Transform[3];
        readonly float[] opening=new float[3];
        readonly MeshRenderer[] stampStatus=new MeshRenderer[3], deskStatus=new MeshRenderer[2];
        readonly GameObject[] screens=new GameObject[2], readout=new GameObject[3];
        Material waiting, live, sealedInk, dark, image, controlFinish;
        readonly SeriCctvControl[] controls=new SeriCctvControl[2];
        Camera lens;
        RenderTexture surface;
        UniversalRenderPipeline.SingleCameraRequest request;
        int feed=-1;
        float nextFrame;
        bool noVideo;
        T Own<T>(T thing) where T:Object { owned.Add(thing); return thing; }
        static GameObject Child(Transform root,string name,int layer=8)
        {
            var g=new GameObject(name) { layer=layer };
            g.transform.SetParent(root,false);
            return g;
        }

        internal static void Build(Transform parent)
        {
            var owner=Child(parent,"G / Medan Selera Seri").AddComponent<FoodCourtWing>();
            var art=new Workshop(owner);
            art.Build();
            active=owner;
        }

        void OnEnable() { active=this; }
        void OnDisable()
        {
            if(active==this) active=null;
            Standby();
        }
        void OnDestroy()
        {
            if(active==this) active=null;
            foreach(var obj in owned) if(obj) Object.Destroy(obj);
            owned.Clear();
        }

        // These values are only a view of the host's authoritative permissions.
        // No physics decision, input, or progress mutation is made by the art.
        internal static void PaintFood(int collected,int liveCamera,int localCamera)
        {
            var a=active;
            if(!a || !a.isActiveAndEnabled) return;
            a.SetState(Mathf.Clamp(collected,0,3),liveCamera,localCamera);
        }
        void SetState(int collected,int liveCamera,int localCamera)
        {
            float dt=Mathf.Clamp(Time.unscaledDeltaTime,0f,.14f);
            for(int i=0;i<3;i++)
            {
                bool done=i<collected, on=i==liveCamera && !done;
                var tint=done ? sealedInk : on ? live : i==collected ? waiting : dark;
                if(stampStatus[i].sharedMaterial!=tint) stampStatus[i].sharedMaterial=tint;
                float next=Mathf.MoveTowards(opening[i],on?1f:0,dt/.68f);
                if(opening[i]==next) continue;
                opening[i]=next;
                curtain[i].localPosition=Y*Mathf.SmoothStep(0,1.165f,next);
            }
            for(int i=0;i<2;i++)
            {
                bool ready=i==0 ? collected<2 : collected==2;
                Material tint=ready ? (liveCamera>=0?live:waiting) : (i==0?collected>=2:collected==3)?sealedInk:dark;
                if(deskStatus[i].sharedMaterial!=tint) deskStatus[i].sharedMaterial=tint;
            }
            if((uint)localCamera<3 && localCamera==liveCamera && collected<3) Capture(localCamera);
            else if(feed!=-1) Standby();
        }

        // No second AudioListener. At most one 384x216 render every 1/8 s while
        // holding a console. Both faces and the channel labels use layer 2, so
        // the little screen can never sample its own reflection.
        void Standby()
        {
            feed=-1;
            if(lens) { lens.enabled=false; lens.targetTexture=null; }
            if(image) image.SetTexture("_EmissionMap",null);
            if(request!=null) request.destination=null;
            if(surface && surface.IsCreated()) surface.Release();
            foreach(var screen in screens) if(screen && screen.activeSelf) screen.SetActive(false);
            foreach(var tag in readout) if(tag && tag.activeSelf) tag.SetActive(false);
            for(int i=0;i<2;i++) controls[i]?.Paint(0,false);
        }
        void Capture(int index)
        {
            if(feed!=index)
            {
                feed=index;
                foreach(var s in screens) if(s.activeSelf) s.SetActive(false);
                for(int i=0;i<3;i++) readout[i].SetActive(i==index);
                for(int i=0;i<2;i++) controls[i]?.Paint(i==(index==2?1:0) ? 7+index : 0,false);
                nextFrame=0;
            }
            if(noVideo || Time.unscaledTime<nextFrame) return;
            nextFrame=Time.unscaledTime+.125f;
            // The label and the hardware status strip are independent of video,
            // including on a device lacking render-to-texture support.
            try
            {
                if(!lens)
                {
                    lens=Child(transform,"Stall relay / switched lens",0).AddComponent<Camera>();
                    lens.enabled=false;
                    lens.allowMSAA=false; lens.allowHDR=false;
                    lens.clearFlags=CameraClearFlags.SolidColor;
                    lens.backgroundColor=Tone(0x152226);
                    lens.cullingMask=~(1<<2);
                    lens.nearClipPlane=.065f; lens.farClipPlane=13f;
                    lens.aspect=16f/9; lens.fieldOfView=51f;
                    var urp=lens.GetUniversalAdditionalCameraData();
                    urp.renderShadows=false; urp.renderPostProcessing=false;
                    urp.requiresColorTexture=false; urp.requiresDepthTexture=false;
                    request=new UniversalRenderPipeline.SingleCameraRequest();
                    surface=Own(new RenderTexture(384,216,16,RenderTextureFormat.ARGB32) {
                        name="G / Stall return",useMipMap=false,autoGenerateMips=false,
                        filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
                    });
                }
                if(!surface.IsCreated() && !surface.Create()) { noVideo=true; return; }
                lens.transform.localPosition=Eye(index);
                lens.transform.localRotation=Quaternion.LookRotation(Sight(index)-Eye(index),Y);
                request.destination=surface;
                if(!RenderPipeline.SupportsRenderRequest(lens,request)) { noVideo=true; return; }
                RenderPipeline.SubmitRenderRequest(lens,request);
                image.SetTexture("_EmissionMap",surface);
                var g=screens[index==2?1:0];
                if(!g.activeSelf) g.SetActive(true);
                controls[index==2?1:0]?.Paint(7+index,true);
            }
            catch(Exception e) when(e is UnityException || e is InvalidOperationException || e is NotSupportedException || e is ArgumentException)
            {
                noVideo=true;
                Debug.LogWarning("Food court video offline; channel and controls remain live. "+e.Message,this);
            }
        }

        // The static architecture is batched by finish/section. The coloured
        // furniture, plates, menu letters, pipes and lamp shades share one tiny
        // palette atlas and have no individual GameObjects or mesh colliders.
        sealed class Workshop
        {
            const int Halo=0x1000000;
            const int charcoal=0x192127, ink=0x0b1014, iron=0x4e5757, rim=0x959b91,
                nickel=0xb7b7a7, brass=0xb68649, gold=0xecbd76, oak=0x865233, teak=0x5c3827,
                cream=0xf0dfb7, butter=0xdec695, jade=0x1d6055, moss=0x19453a,
                tile=0x477269, patina=0x324540, orange=0xbb572f, red=0x9c3929,
                plum=0x51282a, paper=0xe3ddc8, celadon=0x6c9979, marine=0x2a536b,
                ice=0x96b2bd, navy=0x19333f, leaf=0x468358, leaf2=0x276042,
                white=Halo|0xffedc6, sun=Halo|0xfcb555, mint=Halo|0x66d2aa, pearl=Halo|0xf9f7e5,
                warning=Halo|0xef7741, dim=Halo|0x68746e, amber=Halo|0x956335;
            readonly FoodCourtWing owner;
            readonly Transform root;
            readonly Shader shader;
            readonly Dictionary<int,int> chips=new Dictionary<int,int>();
            readonly List<Vector3> v=new List<Vector3>(18000), n=new List<Vector3>(18000);
            readonly List<Vector4> t=new List<Vector4>(18000);
            readonly List<Vector2> uv=new List<Vector2>(18000);
            readonly List<int> tris=new List<int>(27000);
            readonly Material enamel, grit, mineral;
            Vector3 baseAt, across=X, front=-Z;
            public Workshop(FoodCourtWing host)
            {
                owner=host; root=host.transform;
                shader=Shader.Find("Universal Render Pipeline/Lit");
                if(!shader) throw new InvalidOperationException("Food court requires URP Lit");
                enamel=Finish("Selera / enamel and timber",0xffffff,.105f,.365f);
                grit=Finish("Selera / stone",0xf4e5ca,.04f,.78f);
                WingDetail.Slab(grit,"WingTerrazzo",.96f,.71f);
                mineral=Finish("Selera / warm plaster",0xc7bcaa,.02f,.25f);
                mineral.SetTexture("_BaseMap",Resources.Load<Texture2D>("Corridor/Mineral"));
                owner.waiting=Finish("Lamp / standby",0xffb655,.03f,.35f,1.0f);
                owner.live=Finish("Lamp / release",0x7be6b4,.03f,.35f,1.75f);
                owner.sealedInk=Finish("Lamp / complete",0x629c92,.03f,.35f,.46f);
                owner.dark=Finish("Lamp / locked",0x213537,.08f,.37f);
                owner.image=Finish("CCTV / stall witness",0x071211,.015f,.08f);
                owner.image.SetColor("_EmissionColor",new Color(1.38f,1.49f,1.37f));
                owner.image.EnableKeyword("_EMISSION");
            }
            Material Finish(string name,int paint,float metal,float gloss,float glow=0)
            {
                var m=owner.Own(new Material(shader) { name=name });
                Color c=Tone(paint);
                m.SetColor("_BaseColor",c); m.SetFloat("_Metallic",metal); m.SetFloat("_Smoothness",gloss);
                if(glow>0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",c.linear*glow); }
                return m;
            }
            // A palette entry contains its own mitred edge, satin response and
            // grain. A four-texel inset and three mip levels keep the luminous
            // lettering out of adjacent panels even at CCTV distance.
            void Atlas()
            {
                const int size=512, cell=32;
                var paints=new Color32[size*size];
                var lights=new Color32[paints.Length];
                var finishes=new Color32[paints.Length];
                uint seed=80436;
                float Noise()
                {
                    seed=unchecked(1664525u*seed+1013904223u);
                    return (seed>>24)/255f-.5f;
                }
                foreach(var kv in chips)
                {
                    int sw=kv.Key;
                    int start=(kv.Value/16)*size*cell+(kv.Value%16)*cell;
                    Color32 rgb=Tone(sw);
                    bool emit=(sw&Halo)!=0;
                    bool timber=sw==oak || sw==teak || sw==butter || sw==ochre;
                    bool steel=sw==nickel || sw==iron || sw==rim || sw==brass || sw==gold;
                    bool cotton=sw==paper || sw==cream;
                    float metal=steel?.59f:timber?.018f:cotton?.032f:.115f;
                    float polish=steel?.61f:timber?.34f:cotton?.29f:.475f;
                    for(int y=0;y<cell;y++)
                    {
                        float brush=Noise()*(steel?.145f:.025f);
                        for(int x=0;x<cell;x++)
                        {
                            int k=start+y*size+x;
                            float edge=Mathf.Min(Mathf.Min(x,y),Mathf.Min(cell-1-x,cell-1-y));
                            float grain=timber ? .058f*Mathf.Sin(1.52f*x+.43f*Mathf.Sin(.32f*y))+
                                .049f*Mathf.Cos(.45f*x+.037f*y) : 0f;
                            float wear=Noise();
                            float fade=edge<=4f ? .748f : (edge==5f ? 1.048f : .966f);
                            float value=emit ? 1f : fade+grain+brush+wear*(cotton?.042f:.07f);
                            byte Channel(byte a) => (byte)Mathf.Clamp(a*value+.5f,0f,255f);
                            paints[k]=new Color32(Channel(rgb.r),Channel(rgb.g),Channel(rgb.b),255);
                            if(emit) lights[k]=rgb;
                            finishes[k]=new Color32((byte)(255*metal),0,0,
                                (byte)(255*Mathf.Clamp01(polish+wear*.112f+brush*.5f)));
                        }
                    }
                }
                Texture2D Apply(string name,Color32[] pixels,bool linear=false)
                {
                    var tex=owner.Own(new Texture2D(size,size,TextureFormat.RGBA32,3,linear) {
                        name=name, wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Trilinear
                    });
                    tex.SetPixels32(pixels); tex.Apply(true,true); return tex;
                }
                enamel.SetTexture("_BaseMap",Apply("Medan Selera / laminates",paints));
                enamel.SetTexture("_EmissionMap",Apply("Medan Selera / lights",lights));
                enamel.SetTexture("_MetallicGlossMap",Apply("Medan Selera / polished edges",finishes,true));
                enamel.SetFloat("_Smoothness",1f);
                enamel.SetColor("_EmissionColor",Color.white*1.06f);
                enamel.EnableKeyword("_EMISSION");
                enamel.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            Vector2 Chip(int px)
            {
                if(!chips.TryGetValue(px,out int slot))
                {
                    slot=chips.Count;
                    if(slot>=256) throw new InvalidOperationException("Food court palette is full");
                    chips.Add(px,slot);
                }
                return new Vector2((2*(slot%16)+1)/32f,(2*(slot/16)+1)/32f);
            }
            MeshRenderer Bake(string name,Material m=null,int layer=8)
            {
                var mesh=owner.Own(new Mesh {name=name});
                if(v.Count>65534) mesh.indexFormat=IndexFormat.UInt32;
                mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTangents(t); mesh.SetUVs(0,uv);
                mesh.SetTriangles(tris,0); mesh.RecalculateBounds();
                var g=Child(root,name,layer);
                g.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=g.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=m?m:enamel;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.reflectionProbeUsage=ReflectionProbeUsage.Simple;
                mesh.UploadMeshData(true);
                v.Clear(); n.Clear(); t.Clear(); uv.Clear(); tris.Clear();
                return renderer;
            }
            // Each quad uses its physical surface normal and tangent. A negative
            // swatch selects UV-mapped finishes (tile or live screen), not ink.
            void Face(int mat,Vector3 a,Vector3 b,Vector3 c,Vector3 d,float us=1,float vs=1)
            {
                Vector3 dir=(d-a).normalized;
                Vector3 normal=Vector3.Cross((b-a).normalized,dir).normalized;
                var tg=new Vector4(dir.x,dir.y,dir.z,-1f);
                int k=v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                for(int i=0;i<4;i++) { n.Add(normal); t.Add(tg); }
                if(mat<0)
                {
                    uv.Add(Vector2.zero); uv.Add(new Vector2(0,vs)); uv.Add(new Vector2(us,vs)); uv.Add(new Vector2(us,0));
                }
                else
                {
                    var u=Chip(mat);
                    // Keep tiny marks, metal tube facets and type crisp.
                    float x=(d-a).sqrMagnitude>.0025f ? 11.5f/512f : 0f;
                    float y=(b-a).sqrMagnitude>.0025f ? 11.5f/512f : 0f;
                    uv.Add(u-new Vector2(x,y)); uv.Add(u+new Vector2(-x,y));
                    uv.Add(u+new Vector2(x,y)); uv.Add(u+new Vector2(x,-y));
                }
                tris.Add(k); tris.Add(k+1); tris.Add(k+2); tris.Add(k); tris.Add(k+2); tris.Add(k+3);
            }
            void Quad(int mat,Vector3 at,Vector3 r,Vector3 up,float s=1,float h=1)
            {
                var low=at-(r+up)*.5f;
                Face(mat,low,low+up,low+up+r,low+r,s,h);
            }
            void Box(int mat,Vector3 c,Vector3 r,Vector3 u,Vector3 f)
            {
                Quad(mat,c-f*.5f,r,u); Quad(mat,c+f*.5f,-r,u);
                Quad(mat,c-r*.5f,-f,u); Quad(mat,c+r*.5f,f,u);
                Quad(mat,c+u*.5f,r,f); Quad(mat,c-u*.5f,r,-f);
            }
            void Body(string label,Vector3 c,Vector3 size)
            {
                var b=Child(root,label).AddComponent<BoxCollider>();
                b.center=c; b.size=size;
            }
            void Block(string label,float x,float y,float z,float w,float h,float d)
                => Body(label,V(x,y,z),V(w,h,d));
            void Set(Vector3 p,Vector3 normal)
            {
                baseAt=V(p.x,0,p.z);
                front=normal; across=Vector3.Cross(normal,Y);
            }
            Vector3 P(float x,float y,float d) => baseAt+x*across+Y*y+front*d;
            void B(int color,float x,float y,float z,float w,float h,float d)
                => Box(color,V(x,y,z),X*w,Y*h,Z*d);
            void C(int color,float x,float y,float d,float w,float h,float depth)
                => Box(color,P(x,y,d),across*w,Y*h,-front*depth);
            void F(int color,float x,float y,float d,float w,float h)
                => Quad(color,P(x,y,d),across*w,Y*h);
            void Rod(int color,Vector3 from,Vector3 to,float width)
            {
                var f=to-from;
                var r=Vector3.Cross(Mathf.Abs(f.normalized.y)>.97f?Z:Y,f).normalized;
                Box(color,(from+to)*.5f,r*width,Vector3.Cross(f,r).normalized*width,f);
            }
            void Turn(int color,Vector3 low,float r1,float r2,float h,int sides=12,bool cap=true)
            {
                Vector3 At(int i)
                {
                    float a=2*Mathf.PI*i/sides;
                    return X*Mathf.Cos(a)+Z*Mathf.Sin(a);
                }
                for(int i=0;i<sides;i++)
                {
                    var a=At(i); var b=At(i+1);
                    var top=low+Y*h;
                    Face(color,low+a*r1,top+a*r2,top+b*r2,low+b*r1);
                    if(cap && (i&1)==0) Face(color,top,top+At(i+2)*r2,top+b*r2,top+a*r2);
                }
            }
            void Text(string line,int color,float x,float y,float z,float height,float maxWidth,float weight=1)
            {
                float pitch=Mathf.Min(height*.92f,maxWidth/line.Length);
                float width=pitch*.72f, stroke=Mathf.Min(height*.107f,pitch*.14f)*weight;
                for(int i=0;i<line.Length;i++)
                {
                    if(!Alphabet.TryGetValue(line[i],out var glyph)) continue;
                    Vector3 origin=P(x+pitch*(i-(line.Length-1)*.5f)-width*.5f,y+height*.5f,z);
                    Vector3 last=Vector3.zero;
                    bool connect=false;
                    for(int j=0;j<glyph.Length;)
                    {
                        if(glyph[j]==' ') { j++; connect=false; continue; }
                        Vector3 to=origin+across*((glyph[j++]-'0')*width*.2f)-Y*((glyph[j++]-'0')*height/7f);
                        if(connect)
                        {
                            Vector3 dir=(to-last).normalized;
                            Quad(color,(to+last)*.5f,to-last+dir*stroke*.84f,Vector3.Cross(dir,front)*stroke);
                        }
                        last=to; connect=true;
                    }
                }
            }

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

            // All static nav blockers are authored in metres in just one place.
            // The stretch beneath the moving shutters remains a solid counter.
            // Character radius is accounted for by each mover, never twice.
            void Collision()
            {
                Block("Selera / floor",24,-.1f,.3f,24,.2f,24);
                Block("Selera / roof",24,4.70f,.3f,24,.20f,24);
                Block("Selera / west",12.08f,2.3f,.3f,.16f,4.6f,23.68f);
                Block("Selera / east",35.92f,2.3f,.3f,.16f,4.6f,23.68f);
                Block("Selera / rear",24,2.3f,-11.62f,24,4.6f,.16f);
                Block("Selera / return west",12.6f,2.3f,12.22f,1.2f,4.6f,.16f);
                Block("Selera / return centre",22.25f,2.3f,12.22f,12.9f,4.6f,.16f);
                Block("Selera / return east",33.65f,2.3f,12.22f,4.7f,4.6f,.16f);
                Block("Selera / lintel west",14.5f,3.875f,12.22f,2.6f,1.45f,.16f);
                Block("Selera / lintel east",30,3.875f,12.22f,2.6f,1.45f,.16f);
                Block("A / stall row",13.31f,1.69f,.55f,2.30f,3.38f,14.4f);
                Block("B / kitchen",20.65f,1.69f,-10.405f,5.8f,3.38f,2.27f);
                Block("C / stall row",34.69f,1.69f,.55f,2.30f,3.38f,14.4f);
                Block("CCTV 1 / desk",20.5f,.93f,11.74f,2.84f,1.86f,.8f);
                Block("CCTV 2 / desk",28.6f,.93f,-11.14f,2.84f,1.86f,.8f);
                Block("Selera / ice machines",14.54f,1.02f,-11f,2.48f,2.04f,1.08f);
                Block("Selera / return cart",33.12f,.8f,-11f,2.16f,1.6f,1.08f);
                Block("Tables / 01",19.5f,.46f,4.45f,3.08f,.92f,3.22f);
                Block("Tables / 02",28.5f,.46f,4.45f,3.08f,.92f,3.22f);
                Block("Tables / 03",19.5f,.46f,-3.85f,3.08f,.92f,3.22f);
                Block("Tables / 04",28.5f,.46f,-3.85f,3.08f,.92f,3.22f);
                Block("Planter / north",24,1.18f,4.45f,1.25f,2.36f,3.2f);
                Block("Planter / south",24,1.18f,-3.85f,1.25f,2.36f,3.2f);
            }
            void Shell()
            {
                // One floor surface, no overlapping floor plates or cutoff seams.
                Quad(-1,V(24,0,.3f),X*24,Z*24,1f,1f);
                Bake("Selera / honed terrazzo",grit);
                Quad(-1,V(24,4.6f,.3f),X*24,-Z*24,12,12);
                Quad(-1,V(12.16f,2.3f,.3f),Z*23.68f,Y*4.6f,11.84f,2.3f);
                Quad(-1,V(35.84f,2.3f,.3f),-Z*23.68f,Y*4.6f,11.84f,2.3f);
                Quad(-1,V(24,2.3f,-11.54f),-X*23.68f,Y*4.6f,11.84f,2.3f);
                void Wall(float x,float w,float h=4.6f)
                {
                    Quad(-1,V(x,4.6f-h*.5f,12.14f),X*w,Y*h,w*.5f,h*.5f);
                }
                Wall(12.68f,1.04f); Wall(22.25f,12.9f); Wall(33.57f,4.54f);
                Wall(14.5f,2.6f,1.45f); Wall(30,2.6f,1.45f);
                Bake("Selera / lime plaster",mineral);
                // Existing return portals, facing the mall. They retain their
                // full 2.6 m clear width and 3.15 m clear height.
                foreach(float x in new[]{14.5f,30f})
                {
                    Set(V(x,0,12.14f),-Z);
                    foreach(int side in new[]{-1,1})
                    {
                        C(iron,side*1.352f,1.577f,-.046f,.104f,3.146f,.218f);
                        C(brass,side*1.351f,1.575f,.073f,.021f,3.13f,.027f);
                    }
                    C(charcoal,0,3.24f,-.046f,2.8f,.18f,.218f);
                    C(moss,0,3.56f,.128f,2.52f,.48f,.14f);
                    F(celadon,0,3.56f,.201f,2.448f,.424f);
                    F(moss,0,3.56f,.208f,2.425f,.394f);
                    Text("KELUAR",white,0,3.56f,.214f,.246f,1.47f,1.4f);
                    Text("<",mint,-.97f,3.56f,.214f,.224f,.26f,1.4f);
                    Text(">",mint,.97f,3.56f,.214f,.224f,.26f,1.4f);
                    for(int k=-7;k<=7;k++)
                        C(k%2==0 ? gold : charcoal,k*.16f,.007f,-.024f,.157f,.013f,.186f);
                }
                // Three materials, reflected ceiling grid and cleaning rails.
                foreach(int side in new[]{-1,1})
                {
                    Set(V(24+side*11.84f,0,.3f),-X*side);
                    Wainscot(23.68f);
                }
                Set(V(24,0,-11.54f),Z); Wainscot(23.68f);
                Set(V(12.68f,0,12.14f),-Z); Wainscot(1.02f);
                Set(V(22.25f,0,12.14f),-Z); Wainscot(12.88f);
                Set(V(33.57f,0,12.14f),-Z); Wainscot(4.52f);
                for(int i=-9;i<=9;i++)
                {
                    B(iron,24+i*1.2f,4.579f,.3f,.032f,.041f,23.64f);
                    B(iron,24,4.573f,.3f+i*1.2f,23.64f,.045f,.032f);
                }
                // Twin timber trusses terminate in the tiled stall headers.
                foreach(float z in new[]{-7.4f,.3f,8f})
                {
                    B(teak,24,4.38f,z,23.66f,.32f,.27f);
                    B(oak,24,4.205f,z,23.65f,.044f,.29f);
                    B(brass,24,4.192f,z,23.62f,.022f,.083f);
                    for(int i=-5;i<=5;i++)
                        B(iron,24+i*2f,4.342f,z,.096f,.33f,.315f);
                }
                foreach(float x in new[]{18f,30f})
                foreach(float z in new[]{-5.7f,6.3f})
                    Lamp(x,z,true);
                foreach(float x in new[]{15.6f,21.6f,26.4f,32.4f})
                    Lamp(x,.3f,false);
                // Square return grilles with perimeter stop, folded louvres
                // and a dark recess rather than painted fake vents.
                foreach(float x in new[]{15f,23.4f,33f})
                foreach(float z in new[]{-8.7f,9.3f})
                {
                    B(rim,x,4.53f,z,1.03f,.09f,.76f);
                    B(ink,x,4.48f,z,.954f,.021f,.675f);
                    for(int k=-4;k<=4;k++) B(iron,x,4.453f,z+k*.067f,.917f,.036f,.028f);
                }
                // Inlaid borders define the central dining islands, leaving
                // the cross aisle and the two CCTV lines clear.
                foreach(float x in new[]{19.5f,28.5f})
                foreach(float z in new[]{-3.85f,4.45f})
                {
                    foreach(int side in new[]{-1,1})
                    {
                        B(ochre,x+side*1.82f,.002f,z,.083f,.007f,3.724f);
                        B(ochre,x,.002f,z+side*1.82f,3.547f,.007f,.083f);
                    }
                }
                Set(V(24,0,12.14f),-Z);
                C(teak,0,3.27f,.098f,6.99f,1.085f,.175f);
                C(brass,0,3.27f,.193f,6.83f,.984f,.035f);
                C(moss,0,3.27f,.22f,6.726f,.914f,.031f);
                Text("MEDAN SELERA",white,0,3.39f,.252f,.36f,5.48f,1.15f);
                Text(L10n.T("FOOD COURT    /    G", "ARAS BAWAH    /    G"),sun,0,2.99f,.252f,.135f,4.6f);
                Bake("Selera / doors, rails and ceiling");
            }
            const int ochre=0x9c7549;
            void Wainscot(float width)
            {
                C(patina,0,.54f,.014f,width,1.08f,.024f);
                C(iron,0,.09f,.038f,width,.178f,.027f);
                C(brass,0,1.093f,.026f,width-.018f,.042f,.038f);
                C(tile,0,.613f,.029f,width-.028f,.817f,.013f);
                int n=Mathf.CeilToInt(width/.58f);
                for(int k=1;k<n;k++) F(patina,width*(k/(float)n-.5f),.613f,.04f,.009f,.817f);
            }
            void Lamp(float x,float z,bool lit)
            {
                B(iron,x,4.013f,z,2.105f,.132f,.58f);
                B(nickel,x,3.937f,z,2.052f,.043f,.529f);
                B(charcoal,x,3.908f,z,1.974f,.031f,.473f);
                foreach(float s in new[]{-.126f,.126f})
                    B(lit?pearl:rim,x,3.875f,z+s,1.89f,.048f,.11f);
                for(int i=-4;i<=4;i++) B(iron,x+i*.201f,3.867f,z,.016f,.051f,.469f);
                foreach(float s in new[]{-.88f,.88f}) B(iron,x+s,4.32f,z,.027f,.518f,.027f);
                if(!lit) return;
                var lamp=Child(root,"Selera / opal lamp").AddComponent<Light>();
                lamp.transform.localPosition=V(x,3.78f,z);
                lamp.transform.localRotation=Quaternion.Euler(90,0,0);
                lamp.type=LightType.Spot; lamp.spotAngle=121f; lamp.innerSpotAngle=83f;
                lamp.range=8.6f; lamp.intensity=22.4f; lamp.shadows=LightShadows.None;
                lamp.color=Tone(z<0?0xffefd9:0xfff3df);
            }


            // Camera housings and the rendered view share their optical centre.
            // Keep the hood and the mounting hardware BEHIND that point.
            void Watcher(int i)
            {
                Vector3 p=Eye(i), f=(Sight(i)-p).normalized;
                Vector3 r=Vector3.Cross(f,Y).normalized, up=Vector3.Cross(r,f).normalized;
                Vector3 joint=p-f*.32f+up*.106f;
                Rod(iron,joint,V(joint.x,4.54f,joint.z),.036f);
                B(iron,joint.x,4.532f,joint.z,.206f,.063f,.206f);
                Box(iron,joint,r*.135f,up*.114f,-f*.113f);
                Box(nickel,p-f*.235f,r*.246f,up*.184f,-f*.369f);
                Box(charcoal,p-f*.052f,r*.218f,up*.16f,-f*.04f);
                Box(ink,p-f*.023f,r*.124f,up*.111f,-f*.038f);
                Box(marine,p-f*.002f,r*.078f,up*.068f,-f*.004f);
                Box(paper,p-f*.225f+up*.105f,r*.275f,up*.032f,-f*.435f);
                Box(warning,p-f*.026f-r*.082f+up*.045f,r*.019f,up*.019f,-f*.014f);
            }

            static readonly int[] paint={moss,plum,navy}, trim={jade,red,marine}, edge={celadon,orange,ice};
            static readonly string[] dishes={"SAMBAL / TELUR","LAKSA / BIHUN","KOPI / TEH"};
            static readonly string[] codes={"A","B","C"};
            static readonly string[] menu={"NASI","TELUR","AYAM","MI","LAKSA","TAUHU","KOPI","TEH","AIS"};
            static readonly string[] rates={"4","1","6","7","8","2","2","3","1"};

            // Recessed joins, ogee counters, inlaid signboards and enamel price
            // cards. The front plane here is the face of the ink stamp itself.
            void Fascia(float width,int i,float y,float h,float d)
            {
                C(teak,0,y,d-.155f,width,h,.31f);
                C(brass,0,y,d+.009f,width-.08f,h-.076f,.026f);
                C(paint[i],0,y,d+.028f,width-.127f,h-.132f,.024f);
                foreach(int side in new[]{-1,1})
                {
                    F(edge[i],0,y+side*(h*.5f-.113f),d+.045f,width-.267f,.018f);
                    C(gold,side*(width*.5f-.151f),y,d+.046f,.024f,h-.277f,.013f);
                }
            }
            void Card(int i)
            {
                const float x=-2.167f;
                C(teak,x,1.6f,-.128f,1.15f,1.194f,.084f);
                F(cream,x,1.6f,-.076f,1.076f,1.125f);
                F(paint[i],x,2.021f,-.068f,1.013f,.216f);
                Text("MENU / RM",white,x,2.017f,-.062f,.102f,.9f);
                for(int j=0;j<3;j++)
                {
                    float y=1.76f-j*.263f;
                    Text(menu[3*i+j],paint[i],x-.13f,y,-.068f,.122f,.623f,1.28f);
                    Text(rates[3*i+j],red,x+.378f,y,-.068f,.132f,.174f,1.4f);
                    F(brass,x,y-.122f,-.071f,.926f,.011f);
                }
            }
            // Three different hand-drawn silhouettes on enamel tiles: a banana
            // leaf rice packet, a steaming bowl, and a kopi glass with a handle.
            void Illustration(int i,float x,float y,float d)
            {
                F(cream,x,y,d,1.024f,.97f); F(trim[i],x,y,d+.006f,.961f,.913f);
                void Line(int color,float x1,float y1,float x2,float y2,float width)
                {
                    float z=color==cream ? d+.013f : d+.016f;
                    var a=P(x+x1,y+y1,z);
                    var b=P(x+x2,y+y2,z);
                    Quad(color,(a+b)*.5f,b-a,Vector3.Cross((b-a).normalized,front)*width);
                }
                if(i==0)
                {
                    Line(cream,-.31f,-.21f,.02f,.283f,.038f);
                    Line(cream,.02f,.283f,.294f,-.194f,.038f);
                    Line(cream,.294f,-.194f,-.31f,-.21f,.033f);
                    Line(butter,.014f,.237f,-.041f,-.166f,.034f);
                    Line(butter,-.192f,-.096f,.097f,.081f,.03f);
                    Line(butter,.191f,-.087f,-.085f,.059f,.03f);
                }
                else
                {
                    if(i==1)
                    {
                        Line(cream,-.341f,.022f,.341f,.022f,.051f);
                        foreach(int side in new[]{-1,1})
                        {
                            Line(cream,side*.326f,.015f,side*.202f,-.175f,.042f);
                            Line(butter,side*.202f,-.175f,side*.103f,-.222f,.041f);
                        }
                        Line(cream,-.16f,-.238f,.16f,-.238f,.046f);
                    }
                    else
                    {
                        Line(cream,-.254f,.025f,.139f,.025f,.048f);
                        Line(cream,-.242f,.026f,-.206f,-.27f,.042f);
                        Line(cream,.129f,.026f,.093f,-.27f,.042f);
                        Line(cream,-.221f,-.27f,.109f,-.27f,.046f);
                        Line(butter,.156f,-.038f,.296f,-.038f,.034f);
                        Line(butter,.284f,-.036f,.268f,-.16f,.034f);
                        Line(butter,.266f,-.16f,.135f,-.16f,.034f);
                    }
                    for(int j=-1;j<=1;j++)
                    {
                        float a=j*.112f-(i==2?.047f:0);
                        Line(butter,a,.1f,a-.035f,.2f,.032f);
                        Line(butter,a-.035f,.19f,a+.016f,.301f,.032f);
                    }
                }
            }
            void Counter(float w,int i)
            {
                C(ink,0,.073f,-1.215f,w-.205f,.146f,2.06f);
                C(paint[i],0,.502f,-1.232f,w-.02f,.745f,2.106f);
                int n=Mathf.FloorToInt(w/.174f);
                for(int k=0;k<n;k++)
                {
                    float x=(k-(n-1)*.5f)*.174f;
                    C(k%3==0?oak:teak,x,.505f,-.152f,.124f,.722f,.064f);
                }
                C(brass,0,.178f,-.108f,w-.067f,.056f,.044f);
                C(iron,0,.882f,-1.19f,w-.031f,.069f,2.157f);
                C(nickel,0,.943f,-1.19f,w-.018f,.09f,2.219f);
                C(brass,0,.949f,-.075f,w-.046f,.031f,.02f);
            }
            void Seal(int i)
            {
                C(ink,0,1.156f,-.351f,1.089f,.334f,.563f);
                C(brass,0,1.157f,-.055f,1.034f,.256f,.031f);
                F(paint[i],0,1.157f,-.034f,.99f,.213f);
                Text(L10n.T("STAMP ", "COP ")+codes[i],white,0,1.157f,-.015f,.136f,.82f,1.29f);
                C(iron,0,1.33f,-.344f,.631f,.037f,.462f);
                C(cream,0,1.355f,-.327f,.581f,.018f,.402f);
                for(int k=0;k<3;k++)
                    C(k==i?red:iron,(k-1)*.15f,1.367f,-.206f,.109f,.006f,.04f);
                Turn(brass,P(0,1.369f,-.394f),.119f,.119f,.054f,16);
                Turn(teak,P(0,1.423f,-.394f),.083f,.044f,.138f);
                Turn(red,P(0,1.56f,-.394f),.044f,.083f,.076f);
                Turn(orange,P(0,1.636f,-.394f),.083f,.062f,.052f);
                // Stacked ceramics on one side; steel tea urns, a rice steamer
                // or a stock pot on the other. There is room for the stamp.
                for(int k=0;k<4;k++)
                    Turn(k==1?edge[i]:paper,P(-.94f,.988f+k*.06f,-.469f),.145f,.205f,.06f);
                float h=i==2?.668f:i==1?.354f:.447f;
                var pot=P(.92f,.988f,-.501f);
                Turn(i==0?cream:iron,pot,.228f,.264f,h,16);
                Turn(nickel,pot+Y*h,.279f,.279f,.039f,16);
                Turn(rim,pot+Y*(h+.039f),.255f,.113f,.098f,16);
                Turn(ink,pot+Y*(h+.137f),.054f,.064f,.055f);
                foreach(int side in new[]{-1,1}) C(charcoal,.92f+side*.269f,.935f+h,-.501f,.122f,.062f,.18f);
                if(i==2)
                {
                    C(nickel,.92f,1.176f,-.226f,.044f,.052f,.102f);
                    C(ink,.92f,1.165f,-.164f,.088f,.092f,.038f);
                    C(red,.92f,1.257f,-.164f,.044f,.101f,.036f);
                }
            }
            // Permanent fittings are local to the two fixed cheeks outside the
            // shutter run. Objects in the kitchen are well behind the stamp.
            void OpenKitchen(int stall)
            {
                int label=paint[stall], enamelEdge=edge[stall];
                // Stitched scalloped valance under the stripe. Each folded
                // panel has its own rolled piping and a finished lower return.
                for(int k=-9;k<=9;k++)
                {
                    float x=.301f*k;
                    int cloth=k%2==0?trim[stall]:butter;
                    int hem=k%2==0?enamelEdge:gold;
                    for(int j=0;j<6;j++)
                    {
                        float left=x-.147f+j*.049f, right=left+.049f;
                        float low=2.067f-.072f*Mathf.Sin(j*Mathf.PI/6);
                        float high=2.067f-.072f*Mathf.Sin((j+1)*Mathf.PI/6);
                        var a=P(left,low,.443f);
                        var b=P(right,high,.443f);
                        Face(cloth,a,P(left,2.092f,.443f),P(right,2.092f,.443f),b);
                        var c=a-Y*.013f-front*.004f;
                        var d=b-Y*.013f-front*.004f;
                        Face(hem,c,a,b,d);
                        Face(label,c-front*.023f,c,d,d-front*.023f);
                    }
                }
                // Laminated menu under a bolted brass keeper. Side-wall cutouts
                // are small enough to fit the service frieze, never the rolling leaf.
                foreach(int end in new[]{-1,1})
                {
                    var x=-2.167f+end*.534f;
                    C(brass,x,1.603f,-.071f,.021f,1.147f,.027f);
                    C(iron,-2.167f,1.6f+end*.563f,-.065f,1.085f,.026f,.02f);
                    C(nickel,-2.167f+end*.33f,2.115f,-.039f,.113f,.112f,.033f);
                    C(iron,-2.167f+end*.33f,2.127f,-.017f,.082f,.034f,.019f);
                    for(int j=0;j<3;j++)
                        F(ink,x,1.14f+.453f*j,-.053f,.012f,.012f);
                    var side=end*2.662f;
                    C(teak,side,.543f,-.102f,.233f,.619f,.066f);
                    C(brass,side,.54f,-.06f,.184f,.534f,.021f);
                    F(label,side,.54f,-.045f,.149f,.497f);
                    for(int j=0;j<3;j++)
                    {
                        float y=.39f+j*.15f;
                        foreach(int s in new[]{-1,1})
                        {
                            Rod(enamelEdge,P(side,y+.064f,-.034f),P(side+.064f*s,y,-.034f),.013f);
                            Rod(enamelEdge,P(side,y-.064f,-.034f),P(side+.064f*s,y,-.034f),.013f);
                        }
                    }
                }
                // A low customer-facing card terminal is bolted to the right
                // side shelf. The register itself is on the kitchen side.
                C(teak,2.145f,.956f,-.005f,1.15f,.07f,.196f);
                C(brass,2.145f,.974f,.097f,1.09f,.021f,.016f);
                C(charcoal,2.399f,1.006f,.009f,.193f,.036f,.116f);
                C(iron,2.399f,1.058f,-.024f,.054f,.115f,.057f);
                var pivot=P(2.399f,1.105f,.008f);
                var up=(Y-front*.31f).normalized;
                var n=(front+Y*.31f).normalized;
                Box(ink,pivot,.176f*across,.222f*up,-.051f*n);
                Box(iron,pivot+.023f*n,.163f*across,.206f*up,-.016f*n);
                Quad(navy,pivot+up*.045f+n*.032f,across*.145f,up*.095f);
                Quad(tile,pivot+up*.075f+n*.034f,across*.128f,up*.011f);
                for(int j=0;j<3;j++)
                for(int k=0;k<4;k++)
                    Box(k==3?(j==0?red:j==1?brass:jade):rim,pivot+across*((k-1.5f)*.036f)
                        +up*(-.023f-j*.029f)+n*.033f,.029f*across,.018f*up,-.009f*n);
                // Paper takeaway packs occupy the other end. A greaseproof
                // fold, string and two-tone band curve away from the front.
                for(int j=0;j<3;j++)
                {
                    float y=.99f+j*.044f;
                    C(j==1?paper:butter,1.83f,y+.019f,.002f,.287f,.042f,.144f);
                    C(cream,1.83f,y+.035f,.002f,.309f,.012f,.153f);
                    C(label,1.825f,y+.018f,.079f,.058f,.031f,.008f);
                    C(brass,1.903f,y+.02f,.084f,.015f,.04f,.008f);
                }
                // Split cooking line: dark exhaust underneath the heat lamp,
                // suspended utensils, tiled splashback and clean cup shelves.
                C(iron,0,1.503f,-2.108f,2.715f,.993f,.102f);
                for(int k=-5;k<=5;k++)
                    for(int row=0;row<4;row++)
                        F((row+k)%3==1?rim:enamelEdge,.243f*k,1.119f+row*.236f,-2.054f,.237f,.23f);
                C(charcoal,0,2.031f,-1.787f,2.695f,.169f,.727f);
                C(rim,0,2.047f,-1.396f,2.642f,.176f,.057f);
                C(ink,0,1.993f,-1.36f,2.534f,.064f,.036f);
                for(int k=-8;k<=8;k++) C(iron,k*.145f,1.993f,-1.336f,.072f,.05f,.023f);
                for(int shelf=0;shelf<2;shelf++)
                {
                    float y=1.133f+.374f*shelf;
                    C(iron,-.736f,y,-1.848f,1.12f,.057f,.418f);
                    C(nickel,-.736f,y,-1.639f,1.142f,.036f,.031f);
                    for(int k=0;k<4;k++)
                    {
                        var p=P(-1.119f+.25f*k,y+.029f,-1.821f);
                        Turn(k%2==0?cream:label,p,.088f,.066f,.166f,10);
                        Turn(enamelEdge,p+Y*.166f,.065f,.055f,.015f,10);
                        Turn(rim,p+Y*.181f,.056f,.056f,.018f,10);
                    }
                }
                C(iron,.599f,1.819f,-1.851f,1.163f,.047f,.044f);
                foreach(int side in new[]{-1,1}) C(iron,.599f+.52f*side,1.819f,-1.961f,.038f,.038f,.227f);
                for(int k=0;k<4;k++)
                {
                    float x=.196f+.252f*k;
                    Rod(nickel,P(x,1.84f,-1.826f),P(x,1.456f-.027f*k,-1.782f),.024f);
                    C(oak,x,1.696f,-1.806f,.038f,.135f,.041f);
                    var bottom=P(x,1.398f-.027f*k,-1.785f);
                    Turn(nickel,bottom,.021f,.08f,.079f,10,false);
                    Turn(iron,bottom+Y*.075f,.081f,.081f,.009f,10);
                }
            }
            // A laminated section number was already on each island. Its
            // padded backrest now has stitched channels and brass corner clips.
            void TableService(float x,float z,int index)
            {
                float sign=index==0?-1:1;
                float a=x+sign*.402f;
                int glaze=index==1||index==2?navy:jade;
                B(teak,a,.808f,z,.414f,.038f,.199f);
                foreach(int side in new[]{-1,1})
                {
                    B(oak,a,.845f,z+.097f*side,.409f,.064f,.013f);
                    B(oak,a+.2f*side,.845f,z,.013f,.058f,.19f);
                    B(brass,a,.87f,z+.104f*side,.39f,.015f,.009f);
                    float q=z+side*1.462f;
                    B(teak,x,.824f,q,3.018f,.01f,.015f);
                    B(oak,x,.817f,q-side*.008f,3.006f,.004f,.006f);
                    for(int k=-4;k<=4;k++)
                    {
                        B(teak,x+k*.303f,.691f,q,.011f,.236f,.01f);
                        B(brass,x+k*.303f,.732f,q-side*.008f,.015f,.015f,.015f);
                    }
                    foreach(int end in new[]{-1,1})
                    {
                        B(brass,x+1.52f*end,.716f,z+1.525f*side,.023f,.363f,.148f);
                        B(oak,x+1.516f*end,.484f,z+1.287f*side,.034f,.061f,.456f);
                    }
                }
                // Crock, deliberately uneven pairs of chopsticks and a spoon.
                var p=V(a+.116f,.827f,z);
                Turn(glaze,p,.059f,.07f,.143f,12);
                Turn(cream,p+Y*.143f,.071f,.07f,.014f,12);
                Turn(ink,p+Y*.157f,.061f,.059f,.002f,12);
                for(int k=0;k<13;k++)
                {
                    float theta=k*2.399963f+index;
                    var rad=(X*Mathf.Cos(theta)+Z*Mathf.Sin(theta))*Mathf.Sqrt((k+1)/14f);
                    var from=p+Y*.147f+rad*.047f;
                    var to=p+Y*(.284f+.008f*(k%5))+rad*.081f;
                    Rod(k%3==0?oak:butter,from,to,.009f);
                    Rod(red,to-(to-from)*.142f,to-(to-from)*.103f,.01f);
                }
                // Pair of squat sauce bottles with crimped collars.
                for(int k=0;k<2;k++)
                {
                    var b=V(a-.125f+.115f*k,.827f,z);
                    int body=k==0?plum:orange;
                    Turn(body,b,.044f,.051f,.096f,10);
                    Turn(cream,b+Y*.058f,.051f,.053f,.045f,10,false);
                    Turn(body,b+Y*.103f,.05f,.029f,.037f,10,false);
                    Turn(ink,b+Y*.14f,.027f,.027f,.023f,10);
                    Turn(k==0?jade:red,b+Y*.161f,.031f,.031f,.024f,10);
                    Turn(k==0?jade:red,b+Y*.185f,.019f,.009f,.044f,10);
                    B(k==0?moss:red,b.x,.908f,b.z+.052f,.034f,.019f,.005f);
                    B(k==0?moss:red,b.x,.908f,b.z-.052f,.034f,.019f,.005f);
                }
            }

            void WaterHardware(float x,int direction)
            {
                // Side mixing valves and rim of the pressed stainless basin.
                foreach(int side in new[]{-1,1})
                {
                    var at=P(x+side*.151f,1.001f,-.654f);
                    Turn(iron,at,.048f,.048f,.017f,12);
                    Turn(nickel,at+Y*.017f,.034f,.03f,.058f,12);
                    Turn(side==1?red:marine,at+Y*.075f,.025f,.025f,.007f,10);
                    C(nickel,x+side*.194f,1.064f,-.654f,.098f,.019f,.029f);
                    C(rim,x+side*.464f,1.006f,-.382f,.019f,.018f,.438f);
                    C(rim,x,1.006f,-.382f+side*.219f,.909f,.019f,.019f);
                }
                var spout=P(x,1.177f,-.414f);
                Turn(iron,spout,.034f,.037f,.031f,12);
                Turn(nickel,spout-Y*.011f,.028f,.032f,.011f,12);
                Turn(ink,P(x,1.005f,-.637f),.066f,.061f,.02f,12);
                for(int k=-2;k<=2;k++)
                    C(iron,x+.009f*k,1.035f,-.411f,.004f,.002f,.045f-.006f*Mathf.Abs(k));
                float edgeX=x+direction*.495f;
                C(iron,edgeX,1.213f,-.602f,.058f,.042f,.067f);
                C(ink,edgeX,1.194f,-.602f,.034f,.026f,.037f);
                C(jade,edgeX,1.469f,-.542f,.161f,.055f,.02f);
                C(cream,edgeX,1.47f,-.529f,.105f,.015f,.008f);
                C(nickel,x,.447f,-.08f,1.113f,.276f,.038f);
                for(int k=0;k<7;k++) C(iron,x,.348f+.033f*k,-.055f,.988f,.015f,.018f);
            }

            // Roll-formed cold display. Cans have a returned neck, printed
            // sleeves and an aluminium cap rather than a box on the shelf.
            void Chiller(int side)
            {
                float x=.621f*side;
                for(int j=0;j<3;j++)
                {
                    float y=.713f+j*.365f;
                    for(int k=-2;k<=2;k++)
                    {
                        var p=P(x+.175f*k,y,-.022f);
                        int color=(j+k)%2==0?celadon:(j==0?ice:orange);
                        int band=side==1?(j==0?plum:red):navy;
                        Turn(rim,p,.051f,.065f,.013f,10,false);
                        Turn(color,p+Y*.013f,.065f,.065f,.169f,10,false);
                        Turn(nickel,p+Y*.182f,.065f,.052f,.019f,10,false);
                        Turn(rim,p+Y*.201f,.055f,.055f,.009f,10);
                        Turn(iron,p+Y*.21f,.047f,.045f,.003f,10);
                        Turn(cream,p+Y*.061f,.067f,.067f,.066f,10,false);
                        Turn(band,p+Y*.049f,.067f,.067f,.012f,10,false);
                        C(band,x+.175f*k,y+.094f,.044f,.063f,.031f,.008f);
                        C(cream,x+.175f*k,y+.094f,.051f,.034f,.01f,.007f);
                    }
                    C(iron,x,.69f+j*.365f,-.012f,.982f,.046f,.182f);
                    F(amber,x,.686f+j*.365f,.086f,.915f,.012f);
                    for(int k=-2;k<=2;k++)
                    {
                        C(butter,x+k*.175f,.669f+j*.365f,.087f,.078f,.023f,.009f);
                        F(ink,x+k*.175f,.669f+j*.365f,.093f,.044f,.008f);
                    }
                }
                foreach(int j in new[]{-1,1})
                {
                    C(iron,x+j*.548f,1.224f,.031f,.063f,1.438f,.143f);
                    C(rim,x+j*.524f,1.221f,.11f,.019f,1.388f,.026f);
                    C(ice,x+j*.497f,1.214f,.052f,.018f,1.166f,.046f);
                }
                C(charcoal,x,.555f,.013f,1.116f,.151f,.084f);
                for(int k=-8;k<=8;k++)C(iron,x+k*.044f-.108f,.545f,.065f,.022f,.093f,.027f);
                C(nickel,x+.381f,.543f,.071f,.175f,.113f,.054f);
                C(ink,x+.381f,.554f,.102f,.086f,.017f,.016f);
                C(brass,x+.381f,.511f,.108f,.048f,.033f,.017f);
            }

            void MiKari(float x,float z)
            {
                var p=V(x-.087f,.847f,z);
                Turn(marine,p,.067f,.083f,.017f,16,false);
                Turn(cream,p+Y*.017f,.083f,.128f,.066f,16,false);
                Turn(marine,p+Y*.083f,.128f,.131f,.008f,16);
                Turn(orange,p+Y*.091f,.12f,.12f,.001f,16);
                // Broken arcs, deliberately not a regular pile of rings.
                for(int j=0;j<5;j++)
                {
                    float r=.029f+.009f*j;
                    var q=p+Y*(.093f+.0018f*j)-X*.023f;
                    var prev=q+X*r;
                    for(int k=1;k<=10;k++)
                    {
                        float theta=k*(.439f+.021f*j);
                        var next=q+X*(r*Mathf.Cos(theta))+Z*((r+.007f)*Mathf.Sin(theta));
                        Rod(j%2==0?butter:gold,prev,next,.005f);
                        prev=next;
                    }
                }
                for(int j=0;j<6;j++)
                {
                    var at=p+X*(.059f-.018f*j)+Z*.067f+Y*.095f;
                    var right=(X+Z*(.24f*j-.61f)).normalized;
                    Box(j%2==0?leaf:leaf2,at,right*.018f,Y*.012f,Vector3.Cross(right,Y)*.054f);
                }
                var egg=p+X*.065f+Y*.092f-Z*.034f;
                Turn(paper,egg,.028f,.037f,.014f);
                Turn(cream,egg+Y*.014f,.037f,.034f,.009f);
                Turn(gold,egg+Y*.023f,.018f,.018f,.005f);
                for(int j=0;j<3;j++)
                    Turn(red,p+X*(.036f-j*.021f)+Y*.1f-Z*(.058f+.007f*j),.01f,.008f,.006f,8);
                for(int j=0;j<2;j++)
                    Rod(oak,p+X*(-.078f+j*.009f)+Y*.099f-Z*.137f,p+X*(-.154f+j*.009f)+Y*.099f+Z*.104f,.007f);
            }
            void Kuih(float x,float z)
            {
                var p=V(x-.087f,.847f,z);
                // Pandan kuih with a coconut layer; one left on its folded leaf.
                Turn(leaf2,p,.104f,.105f,.002f,12);
                for(int k=0;k<2;k++)
                {
                    var q=p+X*(k==0?-.041f:.043f)+Z*(k==0?-.022f:.016f);
                    var r=(X+Z*(k==0?-.2f:.134f)).normalized;
                    var f=Vector3.Cross(r,Y);
                    Box(cream,q+Y*.014f,r*.066f,Y*.024f,f*.089f);
                    Box(celadon,q+Y*.038f,r*.064f,Y*.028f,f*.087f);
                    Box(leaf,q+Y*.053f,r*.067f,Y*.004f,f*.09f);
                    for(int j=0;j<4;j++)
                    {
                        var edge=q+Y*.056f+r*(.006f*j-.009f);
                        Rod(butter,edge+f*(.014f-.005f*j),edge+r*.007f+f*(.017f-.005f*j),.002f);
                    }
                }
                var cup=V(x+.197f,.814f,z+.052f);
                Turn(cream,cup,.073f,.081f,.01f,12);
                Turn(teak,cup+Y*.01f,.048f,.056f,.079f,12,false);
                Turn(paper,cup+Y*.089f,.059f,.059f,.009f,12);
                Turn(ochre,cup+Y*.098f,.051f,.05f,.003f,12);
                Turn(teak,cup+Y*.101f,.046f,.045f,.001f,12);
                var center=cup-X*.049f+Y*.055f;
                var prev=center+Y*.029f;
                for(int k=1;k<=8;k++)
                {
                    float angle=k*Mathf.PI*.125f;
                    var next=center+Y*(.029f*Mathf.Cos(angle))-X*(.025f*Mathf.Sin(angle));
                    Rod(cream,prev,next,.011f); prev=next;
                }
            }


            void Hawker(int i)
            {
                Set(stamps[i],faces[i]);
                // No display collision in front of the interaction pin; its
                // authoritative check is performed by the quest controller.
                C(teak,0,2.175f,-2.214f,5.789f,2.402f,.168f);
                C(ink,0,2.78f,-1.057f,5.792f,1.197f,2.015f);
                Counter(5.8f,i);
                foreach(int side in new[]{-1,1})
                {
                    C(paint[i],side*2.15f,1.637f,-1.181f,1.48f,1.298f,2.005f);
                    C(teak,side*2.831f,1.586f,-1.13f,.125f,1.194f,2.117f);
                    C(oak,side*1.419f,1.586f,-1.118f,.135f,1.194f,2.121f);
                    C(nickel,side*1.387f,1.64f,.038f,.084f,1.316f,.104f);
                    C(iron,side*1.387f,1.64f,.096f,.025f,1.316f,.017f);
                    for(int k=0;k<4;k++)
                        C(trim[i],side*2.118f,1.108f+k*.318f,-.164f,1.246f,.31f,.051f);
                }
                // Light-box inside the top valance makes the paper and seal
                // visible when the shutter opens.
                C(nickel,0,2.135f,-.684f,1.988f,.072f,.24f);
                C(white,0,2.095f,-.684f,1.821f,.029f,.14f);
                Fascia(5.8f,i,2.781f,1.207f,.389f);
                Text(names[i],white,.365f,2.918f,.454f,.357f,3.928f,1.26f);
                Text(dishes[i],sun,.365f,2.515f,.454f,.128f,3.42f,1.06f);
                F(brass,-2.145f,2.781f,.449f,.872f,.872f);
                F(trim[i],-2.145f,2.781f,.457f,.804f,.804f);
                Text(codes[i],white,-2.145f,2.781f,.468f,.53f,.58f,1.58f);
                for(int k=-9;k<=9;k++)
                {
                    float x=k*.301f;
                    C(k%2==0?edge[i]:cream,x,2.186f,.256f,.299f,.058f,.346f);
                    C(k%2==0?trim[i]:butter,x,2.122f,.42f,.3f,.076f,.03f);
                }
                Card(i); Illustration(i,2.126f,WingDetail.Fine?1.697f:1.596f,-.085f);
                if(WingDetail.Fine) OpenKitchen(i);
                Seal(i);
                C(paint[i],0,.559f,-.062f,2.058f,.413f,.113f);
                F(brass,0,.559f,.001f,1.998f,.363f);
                F(paint[i],0,.559f,.008f,1.966f,.333f);
                Text(i==2?"CCTV 2":"CCTV 1",white,0,.554f,.015f,.173f,1.59f,1.2f);
                Watcher(i);
                Bake(codes[i]+" / "+names[i]);
                // The retracting leaf only covers the service hatch. The top
                // rolls behind the fascia. No walkable region ever changes.
                C(iron,0,1.569f,.039f,2.705f,1.165f,.062f);
                for(int k=0;k<12;k++)
                {
                    C(k%3==0?rim:nickel,0,1.039f+k*.096f,.078f,2.687f,.085f,.03f);
                    F(iron,0,1.01f+k*.096f,.095f,2.665f,.012f);
                }
                C(charcoal,0,1.018f,.078f,2.71f,.066f,.098f);
                C(brass,0,1.05f,.127f,2.655f,.025f,.019f);
                F(paint[i],0,1.542f,.102f,1.188f,.285f);
                Text("TUTUP",white,0,1.548f,.11f,.135f,1.03f,1.19f);
                owner.curtain[i]=Bake("Shutter / "+codes[i]).transform;
                F(-1,0,.792f,-.053f,1.958f,.041f);
                F(-1,0,2.212f,.454f,2.63f,.048f);
                foreach(int side in new[]{-1,1}) F(-1,side*1.387f,1.63f,.109f,.043f,.84f);
                owner.stampStatus[i]=Bake("Latch / "+codes[i],owner.waiting);
            }


            void MonitorDesk(int id)
            {
                Set(desks[id],id==0?-Z:Z);
                // Rear plate bolted through the tile, a cabled monitor and an
                // offset microphone. Channel 3 is on the rear console only.
                C(charcoal,0,.08f,-.489f,2.627f,.153f,.676f);
                C(patina,0,.457f,-.484f,2.797f,.617f,.723f);
                C(ink,0,.758f,-.461f,2.84f,.081f,.778f);
                C(iron,0,.804f,-.449f,2.823f,.029f,.787f);
                C(brass,0,.778f,-.051f,2.781f,.027f,.02f);
                for(int j=-1;j<=1;j++)
                {
                    float x=j*.913f;
                    C(tile,x,.469f,-.112f,.883f,.554f,.037f);
                    C(rim,x,.633f,-.067f,.245f,.036f,.078f);
                    for(int k=0;k<4;k++) F(charcoal,x,.301f+k*.044f,-.088f,.6f,.017f);
                }
                for(int k=0;k<3;k++)
                {
                    C(iron,-.92f+k*.06f,1.52f,-.737f,.026f,1.715f,.024f);
                    C(iron,.86f+k*.05f,1.51f,-.715f,.027f,1.675f,.03f);
                }
                C(moss,0,2.362f,-.704f,2.71f,.663f,.247f);
                F(brass,0,2.362f,-.572f,2.623f,.566f);
                F(patina,0,2.362f,-.564f,2.586f,.534f);
                Text(id==0?"CCTV 1":"CCTV 2",white,0,2.404f,-.548f,.274f,2.32f,1.32f);
                Text(id==0?"A  /  B":"C",sun,0,2.173f,-.548f,.096f,1.76f);
                C(ink,0,1.342f,-.393f,1.392f,1.047f,.538f);
                C(iron,0,1.343f,-.108f,1.604f,1.046f,.128f);
                C(charcoal,0,1.344f,-.045f,1.553f,1.009f,.047f);
                F(ink,0,1.299f,-.018f,1.261f,.726f);
                F(0x18312f,0,1.30f,-.015f,1.22f,.68625f);
                // Active video overlays the standby chart rather than sharing
                // its plane. In low-power fallback, colour + channel text are
                // still sufficient to coordinate the release.
                foreach(int j in new[]{-1,1})
                {
                    foreach(int k in new[]{-1,1})
                    {
                        F(dim,j*.488f,1.30f+k*.289f,-.011f,.142f,.009f);
                        F(dim,j*.555f,1.30f+k*.245f,-.011f,.01f,.089f);
                    }
                    for(int k=0;k<10;k++)
                        F(ink,j*.701f,1.114f+k*.029f,-.016f,.084f,.012f);
                    C(rim,j*.698f,1.534f,-.011f,.064f,.064f,.025f);
                }
                Text(id==0?L10n.T("CAM / A+B", "CCTV / A+B"):L10n.T("CAM / C", "CCTV / C"),mint,0,1.351f,-.008f,.097f,1.024f);
                Text(L10n.T("HOLD E", "TAHAN E"),white,0,1.203f,-.008f,.075f,.72f);
                F(ink,0,1.764f,-.014f,1.354f,.161f);
                F(ink,0,.893f,-.014f,1.212f,.048f);
                bool detailed=SeriCctvControl.TryPlace(root,P(0,.8185f,-.051f),front,id==0 ? "Food1" : "Food2",
                    owner.image,ref owner.controlFinish,m=>owner.Own(m),out owner.controls[id]);
                if(!detailed)
                {
                    C(patina,1.127f,1.122f,-.272f,.434f,.606f,.372f);
                    F(ink,1.127f,1.303f,-.078f,.389f,.156f);
                    Text(L10n.T("RELAY", "GEGANTI"),sun,1.127f,1.303f,-.065f,.064f,.327f);
                    for(int i=0;i<3;i++)
                    for(int j=0;j<3;j++)
                        C(i==1&&j==2?orange:nickel,.998f+i*.13f,.913f+j*.117f,-.06f,.089f,.077f,.055f);
                    C(ink,-1.107f,.88f,-.391f,.427f,.118f,.414f);
                    Rod(iron,P(-1.107f,.9f,-.392f),P(-1.144f,1.23f,-.296f),.038f);
                    Rod(iron,P(-1.144f,1.23f,-.296f),P(-1.089f,1.348f,-.132f),.033f);
                    C(charcoal,-1.078f,1.375f,-.096f,.091f,.099f,.154f);
                    F(rim,-1.078f,1.375f,-.014f,.072f,.063f);
                }
                Bake("CCTV "+(id+1)+" / control desk");
                F(-1,0,.893f,-.008f,1.151f,.023f);
                if(!detailed) F(-1,1.127f,1.419f,-.078f,.31f,.026f);
                F(-1,0,2.676f,-.544f,2.525f,.027f);
                owner.deskStatus[id]=Bake("Desk status / "+(id+1),owner.waiting);
                F(-1,0,1.30f,0,1.22f,.68625f);
                owner.screens[id]=Bake("Desk video / "+(id+1),owner.image,2).gameObject;
                owner.screens[id].SetActive(false);
                for(int i=id*2;i<(id==0?2:3);i++)
                {
                    Text(codes[i]+" / "+names[i],mint,0,1.764f,-.006f,.091f,1.257f,1.073f);
                    owner.readout[i]=Bake("Desk channel / "+codes[i],null,2).gameObject;
                    owner.readout[i].SetActive(false);
                }
            }

            // Two padlocked kiosks and wash-up runs fill in the rest of the
            // side banks. The seals and CCTV colours are reserved for A/B/C.
            void WashRun(int side)
            {
                int i=side<0?0:2;
                float x=side<0?14.52f:33.48f;
                Set(V(x,0,-3.8f),faces[i]);
                Counter(5.674f,i);
                C(teak,0,2.173f,-1.215f,5.696f,2.358f,2.083f);
                C(iron,0,1.708f,-.142f,5.397f,1.442f,.112f);
                for(int j=0;j<14;j++)
                {
                    C(rim,0,1.054f+j*.098f,-.07f,5.386f,.086f,.028f);
                    F(iron,0,1.027f+j*.098f,-.05f,5.364f,.016f);
                }
                foreach(int s in new[]{-1,1})
                {
                    C(charcoal,s*2.723f,1.712f,-.105f,.114f,1.442f,.158f);
                    C(iron,s*1.801f,1.128f,-.028f,.08f,.21f,.047f);
                    C(brass,s*1.801f,1.089f,.012f,.138f,.107f,.062f);
                    C(ink,s*1.801f,1.093f,.048f,.018f,.049f,.014f);
                }
                Fascia(5.69f,1,2.876f,.954f,.308f);
                Text(side<0?"ROTI CANAI":"AIS KACANG",amber,0,2.872f,.372f,.318f,4.425f,1.31f);
                C(patina,0,1.68f,-.014f,1.095f,.353f,.066f);
                Text("TUTUP",paper,0,1.68f,.026f,.136f,.794f);
                foreach(int s in new[]{-1,1})
                    Rod(iron,P(s*.41f,1.858f,-.016f),P(0,2.143f,-.045f),.018f);
                Set(V(x,0,.50f),faces[i]);
                C(patina,0,1.686f,-1.56f,2.875f,3.355f,1.363f);
                // The worktop recess remains real geometry on both presets.
                // Both closed kiosks, the solid collision strip and all three
                // stamp/shutter assemblies are unchanged.
                if(SeleraWashSet.TryPlace(root,baseAt,front,side,m=>owner.Own(m)))
                {
                    Text("BASUH TANGAN",pearl,0,2.674f,-.202f,.161f,2.38f,1.139f);
                    return;
                }
                // Keep the original counter safe to walk around if an offline
                // import failed; release builds verify both models before export.
                C(charcoal,0,.119f,-.817f,2.633f,.239f,1.311f);
                C(iron,0,.531f,-.627f,2.809f,.769f,1.003f);
                C(nickel,0,.944f,-.585f,2.856f,.111f,1.011f);
                C(iron,0,1.584f,-.802f,2.86f,1.161f,.131f);
                C(tile,0,2.735f,-.622f,2.858f,1.14f,.797f);
                Text("BASUH TANGAN",dim,0,2.674f,-.202f,.161f,2.38f,1.139f);
                foreach(int s in new[]{-1,1})
                {
                    float a=s*.692f;
                    if(WingDetail.Fine) WaterHardware(a,s);
                    C(tile,a,.55f,-.119f,1.342f,.677f,.06f);
                    F(brass,a,.751f,-.079f,.21f,.026f);
                    C(ink,a,1.005f,-.382f,.939f,.015f,.43f);
                    C(iron,a,1.017f,-.381f,.846f,.013f,.373f);
                    C(nickel,a,1.015f,-.376f,.724f,.019f,.293f);
                    Turn(ink,P(a,1.025f,-.411f),.038f,.038f,.009f);
                    C(rim,a,1.155f,-.637f,.045f,.325f,.045f);
                    C(nickel,a,1.301f,-.523f,.049f,.048f,.245f);
                    C(nickel,a,1.247f,-.414f,.055f,.095f,.054f);
                    C(iron,a,1.77f,-.703f,1.073f,.676f,.087f);
                    F(ice,a,1.769f,-.649f,.965f,.574f);
                    F(marine,a,1.768f,-.641f,.907f,.52f);
                    C(cream,a+s*.495f,1.386f,-.615f,.206f,.316f,.132f);
                    F(iron,a+s*.495f,1.339f,-.539f,.145f,.088f);
                }
            }


            void Beverage(float x,float z,int lacquer,bool straw)
            {
                var p=V(x,.813f,z);
                Turn(lacquer,p,.045f,.057f,.141f,10);
                Turn(paper,p+Y*.141f,.063f,.061f,.019f,10);
                Turn(rim,p+Y*.16f,.049f,.047f,.008f,10);
                if(!straw) return;
                Rod(red,p+Y*.168f,p+Y*.258f+X*.009f,.01f);
                Rod(red,p+Y*.258f+X*.009f,p+Y*.271f+X*.048f,.01f);
            }

            // A single used tray tells the closing-time story. Glazed banana leaf,
            // a half portion of nasi lemak, garnishes and a loose receipt.
            void Supper(float x,float z,int glaze)
            {
                var p=V(x-.087f,.847f,z);
                Turn(leaf2,p,.097f,.102f,.002f,14);
                var rice=p-X*.019f-Z*.017f+Y*.002f;
                Turn(cream,rice,.062f,.056f,.021f,14);
                Turn(paper,rice+Y*.021f,.056f,.036f,.017f,14);
                Turn(paper,rice+Y*.038f,.036f,.021f,.006f,14);
                for(int i=0;i<52;i++)
                {
                    float a=i*2.399963f;
                    float dist=.059f*Mathf.Sqrt((i+1)/53f);
                    var ray=X*Mathf.Cos(a)+Z*Mathf.Sin(a);
                    var at=rice+ray*dist+Y*(.044f-.032f*Mathf.Pow(dist/.059f,2f));
                    Rod(i%4==2?cream:paper,at,at+ray*.0048f-Y*.0011f,.0026f);
                }
                var sambal=p+X*.062f-Z*.012f+Y*.002f;
                Turn(red,sambal,.032f,.027f,.013f,12);
                for(int k=0;k<9;k++)
                {
                    var at=sambal+Y*.013f+.016f*(X*Mathf.Cos(k*2.81f)+Z*Mathf.Sin(k*2.81f));
                    Turn(k%3==1?orange:plum,at,.005f,.003f,.003f,8);
                }
                for(int k=0;k<3;k++)
                {
                    var at=p+X*(-.046f+k*.024f)+Z*.068f+Y*(.002f+k*.007f);
                    Turn(leaf,at,.025f,.025f,.006f,12);
                    Turn(celadon,at+Y*.006f,.021f,.02f,.001f,12);
                    for(int j=0;j<3;j++)Turn(butter,at+Y*.007f+.009f*(X*Mathf.Cos(j*2.094f)+Z*Mathf.Sin(j*2.094f)),.002f,.002f,.001f,6);
                }
                var egg=p+X*.048f+Z*.052f+Y*.002f;
                Turn(paper,egg,.028f,.034f,.013f);
                Turn(cream,egg+Y*.013f,.034f,.026f,.005f);
                Turn(gold,egg+Y*.018f,.018f,.016f,.006f);
                for(int j=0;j<3;j++)Turn(glaze,V(x+.197f,.857f+j*.013f,z+.052f),.052f,.051f,.004f,10,false);
                var bill=V(x+.176f,.816f,z-.105f);
                Box(paper,bill,X*.075f+Z*.014f,Y*.004f,Z*.121f-X*.023f);
                for(int k=-4;k<=4;k++)
                {
                    var middle=bill+(Z*.009f-X*.0017f)*k+Y*.0024f;
                    Rod(k==4?glaze:iron,middle-X*.028f-Z*.005f,middle+X*(k%2==0?.016f:.028f)+Z*.005f,.0016f);
                }
            }

            void Tray(float x,float z,int c,int meal)
            {
                B(c,x,.797f,z,.578f,.014f,.398f);
                B(charcoal,x,.808f,z,.559f,.011f,.379f);
                foreach(int s in new[]{-1,1})
                {
                    B(c,x+s*.284f,.813f,z,.014f,.027f,.403f);
                    B(c,x,.813f,z+s*.197f,.554f,.026f,.013f);
                }
                Turn(paper,V(x-.087f,.814f,z),.102f,.156f,.028f,16);
                Turn(nickel,V(x-.087f,.842f,z),.112f,.126f,.003f,16);
                Turn(paper,V(x-.087f,.845f,z),.11f,.108f,.002f,16);
                B(nickel,x+.105f,.819f,z+.014f,.016f,.01f,.174f);
                Turn(nickel,V(x+.105f,.814f,z-.089f),.024f,.027f,.009f,8);
                if(!WingDetail.Fine || meal!=2) Beverage(x+.197f,z+.052f,c,true);
                if(WingDetail.Fine)
                {
                    if(meal==0) Supper(x,z,c);
                    else if(meal==1) MiKari(x,z);
                    else Kuih(x,z);
                }
            }
            void Booth(float x,float z,int index)
            {
                int lacquer=index%2==0?jade:red;
                // Two fixed banquet benches. The rails underneath connect the
                // benches to the island, matching the single low nav block.
                foreach(int side in new[]{-1,1})
                {
                    float q=z+side*1.299f;
                    B(ink,x,.367f,q,3.012f,.139f,.525f);
                    B(oak,x,.447f,q,3.069f,.073f,.563f);
                    B(lacquer,x,.487f,q,3.038f,.042f,.534f);
                    B(teak,x,.72f,z+side*1.554f,3.072f,.395f,.106f);
                    B(lacquer,x,.739f,z+side*1.489f,3.019f,.287f,.047f);
                    B(brass,x,.9f,z+side*1.554f,3.079f,.039f,.114f);
                    B(iron,x,.325f,z+side*.477f,2.287f,.063f,.065f);
                    foreach(int leg in new[]{-1,1})
                    {
                        float a=x+leg*1.17f;
                        B(iron,a,.202f,q,.112f,.332f,.215f);
                        B(iron,a,.452f,z+side*1.552f,.068f,.874f,.081f);
                        B(charcoal,a,.028f,q,.204f,.056f,.48f);
                        B(iron,a,.356f,z+side*.425f,.079f,.711f,.078f);
                        B(iron,a,.105f,z+side*.888f,.059f,.086f,.881f);
                        B(charcoal,a,.027f,z+side*.45f,.157f,.054f,.158f);
                    }
                }
                B(teak,x,.692f,z,2.422f,.088f,1.238f);
                B(brass,x,.741f,z,2.934f,.037f,1.366f);
                B(butter,x,.77f,z,2.961f,.04f,1.381f);
                foreach(int s in new[]{-1,1})
                {
                    B(oak,x+s*1.411f,.792f,z,.009f,.006f,1.27f);
                    B(oak,x,.792f,z+s*.636f,2.831f,.006f,.008f);
                }
                B(teak,x,.809f,z,.343f,.039f,.223f);
                B(iron,x-.042f,.884f,z,.2f,.115f,.113f);
                B(ink,x-.042f,.945f,z,.133f,.011f,.014f);
                B(paper,x-.042f,.971f,z,.110f,.052f,.008f);
                Turn(red,V(x+.106f,.829f,z),.037f,.034f,.149f,10);
                Turn(gold,V(x+.106f,.978f,z),.034f,.011f,.045f,10);
                foreach(int side in new[]{-1,1})
                {
                    Set(V(x,0,z),Z*side);
                    F(cream,0,.766f,.697f,.274f,.098f);
                    Text("0"+(index+1),ink,0,.766f,.701f,.061f,.219f,1.32f);
                }
                if(WingDetail.Fine) TableService(x,z,index);
                if(index==0 || index==3) Tray(x+.717f,z+.287f,lacquer,index==0?0:1);
                if(index==1 || index==3) Tray(x-.87f,z-.267f,marine,index==1?2:0);
                if(index==2)
                {
                    B(paper,x-.503f,.795f,z,.29f,.009f,.19f);
                    for(int k=0;k<3;k++) B(iron,x-.559f,.801f,z+k*.028f,.129f,.004f,.007f);
                }
                // A perforated timber shade with turned collars and a little
                // unlit opal bulb; actual illumination comes from the battens.
                B(iron,x,4.088f,z,.022f,.977f,.022f);
                Turn(charcoal,V(x,3.552f,z),.09f,.058f,.122f);
                Turn(ochre,V(x,3.17f,z),.391f,.137f,.346f,16,false);
                Turn(teak,V(x,3.128f,z),.396f,.394f,.051f,16,false);
                Turn(brass,V(x,3.514f,z),.14f,.069f,.057f);
                Turn(dim,V(x,3.112f,z),.085f,.127f,.171f);
                for(int k=0;k<12;k++)
                {
                    float angle=2*Mathf.PI*k/12;
                    Vector3 outward=X*Mathf.Cos(angle)+Z*Mathf.Sin(angle);
                    Rod(oak,V(x,3.159f,z)+outward*.395f,V(x,3.514f,z)+outward*.14f,.021f);
                }
            }
            void Planter(float z)
            {
                const float x=24;
                B(ink,x,.08f,z,1.09f,.151f,2.983f);
                B(tile,x,.438f,z,1.184f,.626f,3.117f);
                B(cream,x,.769f,z,1.245f,.11f,3.199f);
                B(teak,x,.829f,z,1.112f,.031f,3.068f);
                B(patina,x,1.557f,z,.087f,1.46f,2.845f);
                B(teak,x,2.317f,z,.173f,.085f,3.019f);
                foreach(int side in new[]{-1,1})
                {
                    B(oak,x,1.589f,z+side*1.461f,.131f,1.511f,.127f);
                    Set(V(x,0,z),X*side);
                    for(int k=-8;k<=8;k++) C(teak,k*.175f,.434f,.595f,.042f,.512f,.028f);
                    F(ochre,0,.659f,.615f,2.998f,.038f);
                    for(int k=-3;k<=3;k++)
                    {
                        float u=k*.389f;
                        C(oak,u,1.559f,.054f,.048f,1.415f,.052f);
                        for(int j=0;j<2;j++)
                        {
                            float y=1.311f+j*.611f;
                            Rod(brass,P(u-.192f,y,.079f),P(u,y+.253f,.079f),.026f);
                            Rod(brass,P(u,y+.253f,.079f),P(u+.192f,y,.079f),.026f);
                            Rod(brass,P(u+.192f,y,.079f),P(u,y-.253f,.079f),.026f);
                            Rod(brass,P(u,y-.253f,.079f),P(u-.192f,y,.079f),.026f);
                        }
                        // Folded, double-sided asplenium leaves. Alternating
                        // edges give small highlights as the torch moves.
                        for(int j=0;j<5;j++)
                        {
                            float angle=k*3.51f+j*1.257f;
                            Vector3 stem=P(u,.846f,.288f);
                            Vector3 drift=across*Mathf.Sin(angle)+front*Mathf.Cos(angle);
                            Vector3 w=Vector3.Cross(Y,drift)*.084f;
                            float grow=.44f+.098f*Mathf.Cos(1.7f*j+k);
                            Vector3 mid=stem+Y*grow+drift*.127f;
                            Vector3 tip=mid+Y*(.112f+.126f*Mathf.Sin(j*1.43f+k))+drift*.115f;
                            Vector3 baseW=w*.085f, tipW=w*.043f;
                            Face(leaf,stem+baseW,mid+w,mid-w,stem-baseW);
                            Face(leaf2,stem-baseW,mid-w,mid+w,stem+baseW);
                            Face(leaf,mid+w,tip+tipW,tip-tipW,mid-w);
                            Face(leaf2,mid-w,tip-tipW,tip+tipW,mid+w);
                        }
                    }
                }
            }
            void BackWall()
            {
                // Two aged water coolers with lit price rails and a separate
                // return cart. These sit outside the main escape loop.
                Set(V(14.54f,0,-10.46f),Z);
                foreach(int side in new[]{-1,1})
                {
                    float x=side*.621f;
                    C(charcoal,x,.08f,-.54f,1.096f,.155f,.907f);
                    if(WingDetail.Fine)
                    {
                        C(side<0?marine:red,x,1.081f,-.596f,1.219f,1.898f,.938f);
                        C(charcoal,x,1.921f,-.06f,1.089f,.214f,.084f);
                        C(side<0?marine:red,x,.326f,-.071f,1.089f,.395f,.092f);
                    }
                    else C(side<0?marine:red,x,1.081f,-.547f,1.219f,1.898f,1.036f);
                    F(ink,x,1.235f,WingDetail.Fine?-.117f:-.018f,1.089f,1.414f);
                    F(rim,x,1.886f,-.008f,1.038f,.111f);
                    Text(side<0?"AIR MINUM":"TEH AIS",ink,x,1.89f,.002f,.083f,.923f,1.29f);
                    if(WingDetail.Fine) Chiller(side);
                    else for(int j=0;j<3;j++)
                    {
                        for(int k=-2;k<=2;k++)
                        {
                            float a=x+.175f*k;
                            int tone=(k+j)%2==0?celadon:(j==0?ice:orange);
                            C(tone,a,.832f+j*.365f,.006f,.13f,.227f,.039f);
                            F(paper,a,.849f+j*.365f,.031f,.127f,.064f);
                            C(nickel,a,.955f+j*.365f,.006f,.122f,.023f,.042f);
                        }
                        C(iron,x,.69f+j*.365f,.018f,.982f,.046f,.066f);
                        F(amber,x,.686f+j*.365f,.055f,.915f,.012f);
                    }
                    C(iron,x,.342f,-.016f,.902f,.207f,.067f);
                    F(ink,x,.337f,.027f,.798f,.143f);
                }
                Set(V(33.12f,0,-10.46f),Z);
                C(ink,0,.092f,-.541f,1.976f,.18f,.951f);
                C(iron,0,.858f,-.827f,2.112f,1.368f,.46f);
                foreach(int side in new[]{-1,1})
                    C(rim,side*1.012f,.864f,-.542f,.114f,1.363f,1.044f);
                for(int i=0;i<4;i++)
                {
                    C(nickel,0,.199f+i*.323f,-.532f,1.946f,.043f,.963f);
                    for(int k=0;k<=i;k++)
                        C(k%2==0?jade:teak,.231f,.254f+i*.323f+k*.038f,-.336f,.705f,.036f,.46f);
                }
                C(teak,0,1.428f,-.481f,2.155f,.322f,.887f);
                Text("PULANGKAN DULANG",white,0,1.429f,-.021f,.112f,1.894f);
            }
            // Coloured end tiles are visible as soon as either door is
            // crossed. These wrap exposed sides, not the working hatch.
            void EndTiles(Vector3 anchor,Vector3 direction,int i,bool service)
            {
                Set(anchor,direction);
                C(teak,0,1.69f,.016f,2.247f,3.364f,.044f);
                C(paint[i],0,1.697f,.047f,2.123f,3.154f,.032f);
                foreach(int side in new[]{-1,1})
                {
                    C(brass,side*.979f,1.7f,.07f,.031f,3.027f,.025f);
                    C(brass,0,1.7f+side*1.506f,.07f,1.937f,.031f,.025f);
                }
                for(int k=-5;k<=5;k++)
                {
                    C(k%2==0?oak:teak,.171f*k,.617f,.071f,.129f,.758f,.033f);
                    C(k%2==0?oak:teak,.171f*k,2.992f,.071f,.129f,.339f,.033f);
                }
                if(service)
                {
                    Illustration(i,0,1.857f,.078f);
                    Text(codes[i]+" / "+names[i],white,0,2.57f,.081f,.138f,1.793f,1.22f);
                    Text("MEDAN SELERA",gold,0,1.17f,.081f,.087f,1.822f,1.11f);
                }
                else
                {
                    C(iron,0,1.93f,.075f,1.464f,1.037f,.029f);
                    F(ink,0,1.93f,.097f,1.395f,.953f);
                    for(int j=-4;j<=4;j++) C(rim,0,1.934f+j*.098f,.112f,1.339f,.034f,.051f);
                    Text("SERVIS",paper,0,1.181f,.092f,.092f,1.358f);
                }
            }
            void Wayfinding()
            {
                foreach(int side in new[]{-1,1})
                {
                    float x=side<0?16.3f:31.7f;
                    foreach(float z in new[]{8f,-7.4f})
                    {
                        Set(V(x,0,z),Z);
                        // Slim theatre-style directory hung above each aisle.
                        C(teak,0,2.939f,0,3.19f,.56f,.155f);
                        foreach(int cable in new[]{-1,1}) C(iron,1.24f*cable,3.724f,0,.031f,1.021f,.031f);
                        foreach(int facing in new[]{-1,1})
                        {
                            Set(V(x,0,z),Z*facing);
                            F(brass,0,2.937f,.081f,3.118f,.495f);
                            F(patina,0,2.937f,.087f,3.071f,.451f);
                            if(facing>0)
                            {
                                Text(z>0?(side<0?"A / NASI LEMAK >":"< C / KOPI TARIK"):(side<0?"< B / MI KARI":"B / MI KARI >"),
                                    white,0,2.942f,.094f,.153f,2.83f,1.134f);
                            }
                            else
                            {
                                Text(z>0?(side<0?"CCTV 1 >":"< CCTV 1"):"KELUAR / G",
                                    white,0,2.942f,.094f,.163f,2.807f,1.159f);
                            }
                        }
                    }
                }
            }
            public void Build()
            {
                Collision();
                Shell();
                for(int i=0;i<3;i++) Hawker(i);
                for(int i=0;i<2;i++) MonitorDesk(i);
                WashRun(-1); WashRun(1); BackWall();
                EndTiles(V(13.31f,0,7.75f),Z,0,true);
                EndTiles(V(34.69f,0,7.75f),Z,2,true);
                EndTiles(V(13.31f,0,-6.65f),-Z,0,false);
                EndTiles(V(34.69f,0,-6.65f),-Z,2,false);
                EndTiles(V(17.75f,0,-10.405f),-X,1,true);
                EndTiles(V(23.55f,0,-10.405f),X,1,true);
                Bake("Selera / wash stations and closed kitchens");
                Booth(19.5f,4.45f,0); Booth(28.5f,4.45f,1);
                Booth(19.5f,-3.85f,2); Booth(28.5f,-3.85f,3);
                Bake("Selera / dining booths");
                Planter(4.45f); Planter(-3.85f); Wayfinding();
                Bake("Selera / screens and aisle directions");
                Atlas();
                owner.SetState(0,-1,-1);
            }
        }
    }
}
