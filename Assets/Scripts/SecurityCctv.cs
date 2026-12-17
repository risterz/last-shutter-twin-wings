// BM world art: selected locally before scene load. Asset IDs stay stable.
// LAST SHUTTER | Galeri Seri : Bilik Kawalan
// A single camera is sampled on demand into one low-resolution, reusable
// surface. No extra listener, secondary enabled camera or frame recorder.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace LastShutter
{
    public sealed class SecurityCctv : IDisposable
    {
        const int DisplayLayer = 2; // isolated CRT face, excluded only from its own feed
        const int Solids = 8;
        const int FeedWidth = 512, FeedHeight = 288;
        const float SamplePeriod = .125f;
        static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Color Tone(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        struct View
        {
            public readonly string Label, Floor, Number;
            public string DisplayLabel => L10n.BM ? Number switch
            {
                "01" => "Bilik Kawalan",
                "03" => "Air pancut",
                "05" => "Pintu selatan",
                // Machines, Cinema Walk and Dispatch match the mall signage.
                _ => Label
            } : Label;
            public readonly Vector3 From, Target, Support;
            public readonly float Fov, Distance;
            public View(string id, string name, string floor, Vector3 lens, Vector3 target,
                        Vector3 mount, float angle, float distance)
            {
                Number=id; Label=name; Floor=floor; From=lens; Target=target;
                Support=mount; Fov=angle; Distance=distance;
            }
        }

        // Lens centres sit in front of the visible housings, not inside a wall.
        static readonly View[] Channels = {
            new View("01","Security","G", V(21.26f,2.34f,30.28f),V(22.11f,1.08f,27.69f),
                    V(21.17f,2.557f,30.52f),76,17),
            new View("02","Machines","G", V(35.48f,2.45f,20.79f),V(33.46f,1.26f,21.94f),
                    V(35.70f,2.61f,20.55f),73,16),
            new View("03","Fountain","G", V(0,2.68f,26.88f),V(0,1.15f,19.83f),
                    V(0,2.88f,27.17f),67,29),
            new View("04","Cinema Walk","G", V(-21.51f,3.84f,34.95f),V(-21.72f,1.05f,28.36f),
                    V(-21.51f,3.99f,35.31f),65,25),
            new View("05","South exit","G", V(0,3.22f,12.08f),V(0,1.22f,1.66f),
                    V(0,3.65f,12.37f),57,28),
            new View("06","Dispatch","L2", V(-5.99f,6.15f,31.25f),V(-3.70f,5.03f,35.09f),
                    V(-6.12f,6.485f,31.05f),65,17)
        };

        public Vector3 EyePoint => V(23.58f,1.38f,29.62f);
        public Vector3 RadioPoint => V(33.98f,1.29f,22.34f);
        public Vector3 LurePoint => V(33.98f,0,21.54f);
        public Camera Lens { get; private set; }
        public RenderTexture Surface { get; private set; }
        public int Samples { get; private set; }
        public int ChannelIndex { get; private set; }
        public string Channel => Channels[ChannelIndex].Label;
        internal bool SignalAnchor(int channel, out Vector3 at)
        {
            if ((uint)channel >= (uint)Channels.Length) { at = default; return false; }
            at = Channels[channel].Target;
            return true;
        }
        public bool Viewing { get; private set; }
        public bool RadioOn { get; private set; }
        public bool SubjectVisible { get; private set; }
        internal int[] CoopContacts;
        internal bool CoopLive;
        internal string CoopMarker, CoopWorldTag;
        internal Vector3 CoopWorld;
        internal bool CoopAlert, CoopReduced;
        internal int CoopDigit => CoopLive && CoopContacts != null && Viewing && (signal || unavailable) &&
            ChannelIndex < 4 ? CoopContacts[ChannelIndex] : 0;

        CctvPremonitionScare premonition;
        int premonitionChannel = -1, premonitionCaptured = -1;
        float premonitionAge, premonitionFirstFrame=-1f;
        Vector3 premonitionAt;
        bool premonitionReduced;

        internal bool TryPremonition(int channel,Vector3 feet,float yaw,out Vector3 at)
        {
            at=default;
            if (!root || (uint)channel >= Channels.Length) return false;
            var v=Channels[channel];
            return CctvPremonitionScare.TryStage(root.TransformPoint(v.From),root.TransformPoint(v.Target),
                v.Fov,(float)FeedWidth/FeedHeight,v.Distance,feet,yaw,out at);
        }

        internal void StagePremonition(int channel,Vector3 at,float age,bool reduced,bool muted)
        {
            if (muted) premonition?.Silence();
            if (premonitionChannel!=channel)
            {
                premonitionCaptured=-1;
                premonitionFirstFrame=-1f;
            }
            premonitionChannel=channel;
            premonitionAt=at;
            premonitionAge=age;
            premonitionReduced=reduced;
        }

        internal bool PremonitionSampleSeen(int channel) => channel>=0 && premonitionCaptured==channel;

        internal void PlayPremonitionCue(Vector3 at,bool muted)
        {
            if (disposed || muted) return;
            (premonition ??= new CctvPremonitionScare()).Cue(root,at,muted);
        }

        internal void CancelPremonition()
        {
            premonitionChannel=premonitionCaptured=-1;
            premonitionFirstFrame=-1f;
            premonition?.Silence();
        }

        readonly List<Object> resources = new List<Object>();
        Transform root;
        GameObject onAir, active, standby;
        Material image, controlFinish;
        SeriCctvControl controls;
        Texture2D lines;
        GhostRig shopper;
        MeshRenderer shell;
        UniversalRenderPipeline.SingleCameraRequest request;
        float delay;
        bool signal, unavailable, disposed;
        GUIStyle style;
        string frameText = "";

        SecurityCctv() { }
        T Keep<T>(T asset) where T : Object { resources.Add(asset); return asset; }
        static GameObject Child(Transform parent, string label, int layer = Solids)
        {
            var g = new GameObject(label) { layer=layer };
            g.transform.SetParent(parent, false);
            return g;
        }

        public static SecurityCctv Build(Transform parent)
        {
            if (!parent) throw new ArgumentNullException(nameof(parent));
            var s = new SecurityCctv();
            try
            {
                s.root = Child(parent, "G / Security and radio link").transform;
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) throw new InvalidOperationException("Security desk requires URP/Lit.");
                new Detail(s,shader).Build();
                s.Lens = Child(s.root,"CCTV / single switched feed",0).AddComponent<Camera>();
                var c = s.Lens;
                c.enabled = false;
                c.clearFlags = CameraClearFlags.SolidColor;
                c.backgroundColor = Tone(0x0b171c);
                c.allowHDR = false;
                c.allowMSAA = false;
                c.cullingMask = ~(1 << DisplayLayer);
                c.nearClipPlane = .075f;
                c.aspect = (float)FeedWidth / FeedHeight;
                var urp = c.GetUniversalAdditionalCameraData();
                urp.renderShadows = false;
                urp.renderPostProcessing = false;
                urp.requiresColorTexture = false;
                urp.requiresDepthTexture = false;
                s.request = new UniversalRenderPipeline.SingleCameraRequest();
                s.Select();
                return s;
            }
            catch { s.Dispose(); throw; }
        }

        void Select()
        {
            var v = Channels[ChannelIndex];
            Lens.transform.localPosition = v.From;
            Lens.transform.localRotation = Quaternion.LookRotation(v.Target-v.From, Y);
            Lens.fieldOfView = v.Fov;
            Lens.farClipPlane = v.Distance;
            unavailable = false;
            ShowFrame(false);
        }

        void ShowFrame(bool value)
        {
            signal = value;
            if (!value) SubjectVisible = false;
            if (active && active.activeSelf != value) active.SetActive(value);
            if (standby && standby.activeSelf == value) standby.SetActive(!value);
            controls?.Paint(Viewing ? (unavailable ? 10 : ChannelIndex+1) : 0,value);
        }

        public void Open()
        {
            if (disposed || Viewing || !Lens) return;
            Viewing = true;
            delay = 0;
            Select();
            // The actor is spawned after this desk so the navigation grid can
            // include the walls. Bind only once, on first use, never per frame.
            if (!shopper && root && root.parent)
            {
                shopper = root.parent.GetComponentInChildren<GhostRig>(true);
                if (shopper) shell = shopper.GetComponentInChildren<MeshRenderer>(true);
            }
            if (!Surface)
                Surface = new RenderTexture(FeedWidth, FeedHeight, 24, RenderTextureFormat.ARGB32) {
                    name="Galeri Seri / CCTV", wrapMode=TextureWrapMode.Clamp,
                    filterMode=FilterMode.Bilinear, useMipMap=false, autoGenerateMips=false
                };
            if (!Surface.IsCreated() && !Surface.Create()) { unavailable=true; controls?.Paint(10,false); return; }
            request.destination = Surface;
            image.SetTexture("_EmissionMap",Surface);
            // No capture here: the existing director schedules one Tick per
            // game frame. Opening and cycling on the same frame cannot double it.
        }

        public void Close()
        {
            Viewing = false;
            ShowFrame(false);
            if (Lens) { Lens.enabled=false; Lens.targetTexture=null; }
            if (request != null) request.destination = null;
            if (image) image.SetTexture("_EmissionMap",null);
            if (Surface && Surface.IsCreated()) Surface.Release();
        }

        public void SetRadio(bool playing)
        {
            if (disposed) return;
            RadioOn = playing;
            if (onAir && onAir.activeSelf != playing) onAir.SetActive(playing);
        }

        public void Cycle(int direction)
        {
            if (disposed || !Viewing || direction == 0 || !Lens) return;
            ChannelIndex = (ChannelIndex + (direction > 0 ? 1 : -1) + Channels.Length) % Channels.Length;
            Select(); // immediately blank the previous picture and detection
        }

        bool InPicture(Vector3 at)
        {
            Vector3 uv = Lens.WorldToViewportPoint(at);
            return uv.z > Lens.nearClipPlane && uv.z < Lens.farClipPlane &&
                   uv.x > .005f && uv.x < .995f && uv.y > .005f && uv.y < .995f &&
                   !Physics.Linecast(Lens.transform.position, at, 1 << Solids, QueryTriggerInteraction.Ignore);
        }

        bool VisibleShopper()
        {
            if (!shopper || !shopper.Ready || !shell || !shell.enabled || !shell.gameObject.activeInHierarchy ||
                !shopper.EyeLine || (Lens.cullingMask & (1 << shell.gameObject.layer)) == 0) return false;
            // No map knowledge, inferred positions or floor-wide alarms. Test
            // the same active model whose ceramic shells are in this sample.
            return InPicture(shopper.EyeLine.position) || InPicture(shopper.transform.position+Y*1.08f);
        }

        public void Tick(float dt)
        {
            if (disposed || !Viewing || !Lens || !Surface) return;
            delay -= Mathf.Max(0f, dt);
            if (delay > 0) return;
            delay = SamplePeriod; // no catch-up loop on slow frames or after focus loss
            if (!Surface.IsCreated())
            {
                ShowFrame(false);
                if (!Surface.Create()) { unavailable=true; controls?.Paint(10,false); return; }
                request.destination = Surface;
                image.SetTexture("_EmissionMap",Surface);
            }
            if (!RenderPipeline.SupportsRenderRequest(Lens,request))
            {
                unavailable=true;
                ShowFrame(false);
                return;
            }
            bool preView=premonitionChannel==ChannelIndex && premonitionAge>=0f && premonitionAge<(premonitionFirstFrame<0f?.94f:premonitionFirstFrame+.88f)
                && !(shopper && shopper.Ready && shell && shell.enabled &&
                    shell.gameObject.activeInHierarchy && VisibleShopper());
            if (preView)
            {
                premonition ??= new CctvPremonitionScare();
                try
                {
                    bool staged=premonition.BeginSample(root,Lens,premonitionAt,
                        premonitionFirstFrame<0f?0f:premonitionAge-premonitionFirstFrame,premonitionReduced);
                    RenderPipeline.SubmitRenderRequest(Lens,request);
                    if (staged && premonitionCaptured!=ChannelIndex)
                    {
                        premonitionCaptured=ChannelIndex;
                        premonitionFirstFrame=premonitionAge;
#if TWINS_QA
                        Debug.Log(FormattableString.Invariant($"TWIN_QA SCARE_CCTV_FRAME age={premonitionAge:F3} channel={ChannelIndex} reduced={premonitionReduced}"));
#endif
                    }
                }
                finally { premonition.EndSample(); }
            }
            else RenderPipeline.SubmitRenderRequest(Lens,request);
            // SingleCameraRequest is synchronous. The marker, text and pixels
            // describe one instant, even if she moves between samples.
            unavailable = false;
            SubjectVisible = VisibleShopper();
            Samples++;
            frameText = Samples.ToString("D5");
            ShowFrame(true);
        }

        public void Dispose()
        {
            if (disposed) return;
            SetRadio(false);
            Close();
            disposed = true;
            premonition?.Dispose();
            premonition=null;
            if (Surface) Object.Destroy(Surface);
            Surface=null; Lens=null; request=null;
            if (root) { root.gameObject.SetActive(false); Object.Destroy(root.gameObject); }
            foreach (var o in resources) if (o) Object.Destroy(o);
            resources.Clear();
            image=null; shopper=null; shell=null;
        }

        static readonly Color Cream=Tone(0xf1edda), Sea=Tone(0x89e7c1), Gold=Tone(0xffbd79),
            Warning=Tone(0xff8569), Grey=Tone(0xa7b8b1), Rim=Tone(0x345056), Dark=Tone(0x081114);

        static void Rectangle(float x,float y,float w,float h,Color c)
        {
            GUI.color=c;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        }

        readonly GUIContent measure = new GUIContent();
        void Print(float x,float y,float w,float h,string text,int size,Color tint,bool bold=false)
        {
            style.fontSize=size;
            style.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
            if (L10n.BM)
            {
                measure.text = text;
                while (style.fontSize > 11 && style.CalcSize(measure).x > w-2f) --style.fontSize;
            }
            style.normal.textColor=tint;
            GUI.color=Color.white;
            GUI.Label(new Rect(x,y,w,h),text,style);
        }

        // View-space overlay: no canvas, font import, extra scene camera or
        // modified post-processing volume. Letterboxing preserves the lens aspect.
        public void Draw(float lureCooldown, bool lureAvailable)
        {
            if (!Viewing || disposed || Event.current.type != EventType.Repaint) return;
            var matrix=GUI.matrix;
            var color=GUI.color;
            try
            {
                if (style==null) style=new GUIStyle(GUI.skin.label) {
                    padding=new RectOffset(0,0,0,0), clipping=TextClipping.Clip,
                    wordWrap=false, richText=false, alignment=TextAnchor.MiddleLeft
                };
                float s=Mathf.Max(.001f,Mathf.Min(Screen.width/1152f,Screen.height/670f));
                float w=Screen.width/s,h=Screen.height/s;
                GUI.matrix=Matrix4x4.Scale(V(s,s,1));
                Rectangle(0,0,w,h,Dark);
                float x=(w-1120f)*.5f,y=(h-640f)*.5f;
                Rectangle(x,y,1120,3,Sea);
                Print(x+1,y+6,453,45,"GALERI SERI   /   KESELAMATAN",18,Cream,true);
                Print(x+488,y+6,250,45,L10n.T("CCTV   /   SWITCHER  03", "CCTV   /   PANEL  03"),14,Grey,true);
                Print(x+906,y+6,213,45,L10n.T("SHIFT STILL RUNNING", "SYIF MASIH BERJALAN"),15,Gold,true);
                float top=y+54;
                Rectangle(x-1,top-1,898,506,Rim);
                Rectangle(x,top,896,504,Tone(0x0c2024));
                if (signal && Surface && Surface.IsCreated())
                {
                    GUI.color=Color.white;
                    GUI.DrawTexture(new Rect(x,top,896,504),Surface);
                    GUI.DrawTexture(new Rect(x,top,896,504),lines);
                }
                else if (unavailable && CoopLive && CoopContacts != null)
                    Print(x+282,top+230,480,45,L10n.T("VIDEO OFFLINE   /   CONTACT DATA LIVE", "TIADA VIDEO   /   KOD MASIH AKTIF"),18,Gold,true);
                else Print(x+350,top+230,360,45,unavailable ? L10n.T("NO VIDEO SIGNAL", "TIADA ISYARAT VIDEO") : L10n.T("SYNCING FEED", "MENYELARAS SIARAN"),18,Gold,true);

                Rectangle(x+15,top+15,L10n.BM ? 125 : 102,29,Dark);
                Rectangle(x+27,top+25,9,9,signal?Sea:Gold);
                Print(x+45,top+15,L10n.BM ? 91 : 71,29,signal?L10n.T("LIVE", "LANGSUNG"):L10n.T("SYNC", "SELARAS"),14,Cream,true);
                Rectangle(x+783,top+15,98,29,Dark);
                Print(x+794,top+15,85,29,signal ? "# "+frameText : "# -----",14,Grey,true);
                var v=Channels[ChannelIndex];
                Rectangle(x+15,top+448,274,41,Dark);
                Print(x+28,top+448,249,41,v.Number+"  /  "+v.Floor+"   "+v.DisplayLabel,19,Cream,true);
                if (SubjectVisible)
                {
                    Rectangle(x+705,top+448,176,41,Warning);
                    Print(x+719,top+448,156,41,L10n.T("FIGURE IN VIEW", "KELIBAT DIKESAN"),16,Dark,true);
                }

                if (CoopContacts != null)
                {
                    int digit = CoopDigit;
                    string message = digit > 0 ? L10n.T("RELAY   0", "GEGANTI   0")+(ChannelIndex+1)+"   /   "+digit :
                        (CoopLive ? L10n.T("RELAY  /  VIEW 01 - 04", "GEGANTI  /  CCTV 01-04") : L10n.T("RELAY  /  STANDBY", "GEGANTI  /  SEDIA"));
                    Rectangle(x+314,top+15,261,36,Dark);
                    Print(x+330,top+15,230,36,message,18,digit > 0 ? Gold : Grey,true);
                    if (!string.IsNullOrEmpty(CoopMarker))
                    {
                        float pulse = CoopAlert && !CoopReduced ?
                            .5f + .5f*Mathf.Sin(SliceDemo.CoopClock*5.75f) : 0f;
                        Color tint = CoopAlert ? Color.Lerp(Warning,Gold,pulse) : Gold;
                        Rectangle(x+147,top+392,602,36,Dark);
                        Rectangle(x+147,top+392,4+4*pulse,36,tint);
                        Print(x+163,top+392,571,36,CoopMarker,16,tint,true);
                        if (signal && !string.IsNullOrEmpty(CoopWorldTag))
                        {
                            // Keep the zone strip even for an off-camera call.
                            // Put a reticle only over a real visible location.
                            Vector3 aim=Vector3.MoveTowards(CoopWorld,Lens.transform.position,.04f);
                            if (InPicture(aim))
                            {
                                Vector3 uv=Lens.WorldToViewportPoint(aim);
                                float a=x+896f*uv.x, b=top+504f*(1f-uv.y);
                                float radius=4f+pulse*3f;
                                Rectangle(a-radius,b-radius,radius*2,radius*2,tint);
                                float tagWidth=L10n.BM ? 189f : 114f;
                                float left=Mathf.Clamp(a-tagWidth*.5f,x+12f,x+884f-tagWidth);
                                float above=Mathf.Clamp(b-36f,top+58f,top+354f);
                                Rectangle(left,above,tagWidth,25,Dark);
                                Print(left+10,above,tagWidth-11,25,CoopWorldTag,14,tint,true);
                            }
                        }
                    }
                }
                float list=x+914;
                for (int i=0;i<Channels.Length;++i)
                {
                    var row=Channels[i]; bool selected=i==ChannelIndex;
                    float a=top+i*58;
                    Rectangle(list,a,206,54,selected ? Sea : Tone(0x14272b));
                    Print(list+11,a,28,54,row.Number,14,selected ? Dark : Gold,true);
                    Print(list+47,a,128,54,row.DisplayLabel,16,selected ? Dark : Cream,true);
                    Print(list+176,a,28,54,row.Floor,13,selected ? Dark : Grey);
                }
                Rectangle(list,top+358,206,146,Tone(0x14272b));
                Print(list+11,top+362,190,32,"MACHINES   /   G",14,Grey,true);
                Color state=RadioOn ? Warning : lureAvailable ? Sea : Gold;
                string caption=RadioOn ? L10n.T("Radio playing", "Radio berbunyi") : lureAvailable ? L10n.T("Radio ready", "Radio sedia") :
                    lureCooldown>0 ? L10n.T("Wait ", "Tunggu ")+Mathf.CeilToInt(lureCooldown)+"s" : L10n.T("Radio offline", "Radio terputus");
                Print(list+11,top+397,190,33,caption,19,state,true);
                Print(list+11,top+432,185,26,L10n.T("Sound draws her", "Bunyi radio menarik"),15,Cream);
                Print(list+11,top+454,185,26,L10n.T("toward the shop.", "dia ke kedai."),15,Cream);
                Rectangle(x,y+576,1120,1,Rim);
                Print(x+2,y+584,498,45,L10n.T("Q   /   LEFT   /   RIGHT   /   MOUSE WHEEL     Switch feed", "Q   /   KIRI   /   KANAN   /   RODA TETIKUS     Tukar kamera"),15,Cream,true);
                Print(x+509,y+584,310,45,RadioOn ? L10n.T("R     Mute shop radio", "R     Matikan radio kedai") : L10n.T("R     Play shop radio", "R     Pasang radio kedai"),16,state,true);
                Print(x+899,y+584,219,45,L10n.T("E   /   ESC     Leave CCTV", "E   /   ESC     Keluar CCTV"),16,Sea,true);
            }
            finally { GUI.color=color; GUI.matrix=matrix; }
        }

        // One generated swatch atlas, one ordinary URP material, spatially
        // separate static meshes. Brass trim, lettering, switches and the grille
        // bars are not additional renderers. Only working lamps/screens change.
        sealed class Detail
        {
            const int Sheet=64, Stride=4, Cells=Sheet/Stride;
            const int Glow=1<<24;
            const int ink=0x172129, rim=0x3b5056, bezel=0x222d30, glass=0x142a32,
                black=0x090f13, zinc=0x7c8986, jade=0x1c6865, tile=0x52635f,
                brass=0xb89257, oak=0x75523c, oxide=0x7b4137, enamel=0xc4c2ac,
                paper=0xe1d2ad, cream=Glow|0xffecd0, aqua=Glow|0x73e2c4,
                amber=Glow|0xffb35e, red=Glow|0xf05b42, darkGreen=0x2a4744;
            readonly SecurityCctv owner;
            readonly Shader shader;
            readonly Dictionary<int,int> swatches = new Dictionary<int,int>();
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Vector3> normals=new List<Vector3>();
            readonly List<Vector4> tangents=new List<Vector4>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> triangles=new List<int>();
            Material finish;
            Transform Root => owner.root;

            public Detail(SecurityCctv actor, Shader shader)
            {
                owner=actor; this.shader=shader;
            }

            Texture2D Texture(string label, int w, int h, Color32[] pixels)
            {
                var t=owner.Keep(new Texture2D(w,h,TextureFormat.RGBA32,false) {
                    name=label, filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp
                });
                t.SetPixels32(pixels);
                t.Apply(false,true);
                return t;
            }

            void Palette()
            {
                var baseMap=new Color32[Sheet*Sheet];
                var emission=new Color32[baseMap.Length];
                foreach(var pair in swatches)
                {
                    int rgb=pair.Key;
                    bool lit=(rgb&Glow)!=0;
                    Color32 c=Tone(rgb);
                    int start=pair.Value%Cells*Stride + pair.Value/Cells*Stride*Sheet;
                    for(int row=0;row<Stride;row++)
                    for(int col=0;col<Stride;col++)
                    {
                        int i=start+row*Sheet+col;
                        baseMap[i]=c;
                        emission[i]=lit ? c : new Color32(0,0,0,255);
                    }
                }
                finish.SetTexture("_BaseMap",Texture("Security / enamel",Sheet,Sheet,baseMap));
                finish.SetTexture("_EmissionMap",Texture("Security / low-voltage lamps",Sheet,Sheet,emission));
                finish.EnableKeyword("_EMISSION");
                finish.SetColor("_EmissionColor",Color.white*1.37f);
                var raster=new Color32[FeedHeight];
                for(int i=0;i<raster.Length;i++) raster[i]=new Color32(0,11,16,(byte)(i%2==0?26:0));
                owner.lines=Texture("Security / CRT raster",1,raster.Length,raster);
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
                float u=0,v=0,span=1;
                if (mat>=0)
                {
                    if (!swatches.TryGetValue(mat,out int j))
                    {
                        j=swatches.Count;
                        if (j>=Cells*Cells) throw new InvalidOperationException("Security paint overflow.");
                        swatches.Add(mat,j);
                    }
                    u=(j%Cells*Stride+1f)/Sheet;
                    v=(j/Cells*Stride+1f)/Sheet;
                    span=2f/Sheet;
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

            void Link(int mat, Vector3 a, Vector3 b, float width)
            {
                Vector3 f=b-a, r=Vector3.Cross(Mathf.Abs(f.normalized.y)>.91f?Z:Y,f).normalized;
                Box(mat,(a+b)*.5f,r*width,Vector3.Cross(f,r).normalized*width,f);
            }

            // Pressed metal shells with mitred edges, viewed from local south.
            void Case(int mat, Vector3 p, float w, float h, float d, float k)
            {
                float l=w*.5f,r=h*.5f;
                Vector3 a=p-Z*(d*.5f);
                Vector3[] rimPts={a+V(-l+k,r,0),a+V(l-k,r,0),a+V(l,r-k,0),a+V(l,-r+k,0),
                    a+V(l-k,-r,0),a+V(-l+k,-r,0),a+V(-l,-r+k,0),a+V(-l,r-k,0)};
                for(int j=0;j<8;j++)
                {
                    Vector3 b=rimPts[j],c=rimPts[(j+1)%8];
                    Quad(mat,b,b+Z*d,c+Z*d,c);
                }
                for(int j=0;j<3;j++)
                {
                    Vector3 b=rimPts[(7-j)],c=rimPts[(8-j)%8],
                            e=rimPts[j+1],f=rimPts[j+2];
                    Quad(mat,b,c,e,f);
                    Quad(mat,f+Z*d,e+Z*d,c+Z*d,b+Z*d);
                }
            }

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
                    if ((j&1)==0) Quad(mat,p,b,c,Rim(j+2));
                }
            }

            void Solid(string label, float x,float y,float z,float w,float h,float d)
            {
                var b=Child(Root,"Security / "+label).AddComponent<BoxCollider>();
                b.center=V(x,y,z); b.size=V(w,h,d);
            }

            GameObject Bake(string name,Material material=null,int layer=Solids)
            {
                if(vertices.Count>65534 || vertices.Count==0)
                    throw new InvalidOperationException("Security mesh size: "+name);
                var mesh=owner.Keep(new Mesh {name=name});
                mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetTangents(tangents);
                mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
                var g=Child(Root,name,layer);
                g.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=g.AddComponent<MeshRenderer>();
                r.sharedMaterial=material ? material : finish;
                r.shadowCastingMode=ShadowCastingMode.Off;
                r.reflectionProbeUsage=ReflectionProbeUsage.Simple;
                mesh.UploadMeshData(true);
                vertices.Clear(); normals.Clear(); tangents.Clear(); uv.Clear(); triangles.Clear();
                return g;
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

            // Fully enclosed rear and east walls. Wide south and west openings
            // keep both the old security return route and the alarm waypoint.
            void Wall(string label,Vector3 p,Vector3 right,float length)
            {
                Vector3 outwards=Vector3.Cross(Y,right);
                Solid(label,p.x,1.280f,p.z,Mathf.Abs(right.x)*length+Mathf.Abs(outwards.x)*.12f,
                    2.56f,Mathf.Abs(right.z)*length+Mathf.Abs(outwards.z)*.12f);
                Box(tile,p+Y*1.28f,right*length,Y*2.56f,-outwards*.12f);
                foreach(int side in new[]{-1,1})
                {
                    Vector3 n=outwards*side;
                    Box(ink,p+Y*.113f+n*.066f,right*length,Y*.226f,-outwards*.028f);
                    Box(jade,p+Y*.621f+n*.066f,right*length,Y*.79f,-outwards*.020f);
                    Box(brass,p+Y*1.043f+n*.072f,right*length,Y*.048f,-outwards*.034f);
                    Box(rim,p+Y*2.145f+n*.066f,right*length,Y*.075f,-outwards*.022f);
                    if (length<.55f) continue;
                    int count=Mathf.Max(1,Mathf.RoundToInt(length/.96f));
                    for(int i=0;i<count;i++)
                    {
                        var c=p+right*((i+.5f)/count-.5f)*length+n*.067f;
                        float w=length/count-.043f;
                        Box(darkGreen,c+Y*.61f,right*(w-.031f),Y*.614f,-outwards*.032f);
                        if (side<0 && (label=="Back" || label=="East")) continue;
                        Box(ink,c+Y*1.576f,right*w,Y*.993f,-outwards*.027f);
                        Box(glass,c+Y*1.579f+n*.014f,right*(w-.101f),Y*.873f,-outwards*.026f);
                        for(int k=0;k<8;k++)
                        {
                            var slat=c+Y*(1.326f+k*.106f)+n*.041f;
                            Box(k%4==0?zinc:rim,slat,right*(w-.083f),Y*.031f,-outwards*.041f);
                        }
                        for(int k=-1;k<=1;k+=2)
                            Box(brass,c+n*.067f+right*(w*.37f*k)+Y*1.68f,
                                right*.011f,Y*.853f,-outwards*.011f);
                    }
                }
            }

            void Room()
            {
                Wall("Back",V(22.86f,0,30.75f),-X,4.08f);
                Wall("East",V(24.84f,0,29f),Z,3.38f);
                Wall("West return",V(20.88f,0,30.225f),-Z,.930f);
                Wall("West jamb",V(20.88f,0,27.475f),-Z,.330f);
                Wall("Front jamb",V(20.95f,0,27.25f),X,.260f);
                Wall("Entry panel",V(24.23f,0,27.25f),X,1.34f);

                B(ink,22.86f,2.611f,29,4.172f,.102f,3.702f);
                B(enamel,22.86f,2.559f,29,3.823f,.026f,3.285f);
                Solid("Roof",22.86f,2.611f,29,4.172f,.102f,3.702f);
                B(ink,22.32f,2.367f,27.25f,2.48f,.386f,.148f);
                Solid("South lintel",22.32f,2.367f,27.25f,2.48f,.386f,.148f);
                B(ink,20.88f,2.367f,28.70f,.148f,.386f,2.12f);
                Solid("West lintel",20.88f,2.367f,28.70f,.148f,.386f,2.12f);

                foreach(float x in new[]{21.058f,23.582f})
                {
                    B(brass,x,1.101f,27.243f,.051f,2.194f,.193f);
                    B(aqua,x,1.601f,27.142f,.019f,.664f,.012f);
                }
                foreach(float z in new[]{27.62f,29.78f})
                    B(brass,20.88f,1.101f,z,.189f,2.194f,.041f);
                B(jade,22.32f,2.353f,27.156f,2.39f,.305f,.068f);
                B(aqua,22.32f,2.185f,27.135f,2.416f,.026f,.041f);
                Letter(L10n.T("CCTV / SECURITY", "CCTV / KAWALAN"),V(22.32f,2.351f,27.116f),X,.151f,2.196f,cream);
                B(jade,20.772f,2.353f,28.70f,.069f,.305f,2.035f);
                Letter("KAWALAN",V(20.731f,2.351f,28.70f),-Z,.174f,1.809f,cream);
                Letter(L10n.T("EXIT    /    G", "KELUAR   /   G"),V(22.32f,2.359f,27.331f),-X,.155f,1.901f,aqua);

                // Access reader, horizontal louvres, and physical steel base trim.
                Case(ink,V(23.743f,1.235f,27.062f),.180f,.304f,.094f,.024f);
                Case(zinc,V(23.743f,1.253f,27.011f),.151f,.238f,.022f,.016f);
                B(aqua,23.743f,1.326f,26.995f,.083f,.018f,.011f);
                for(int i=0;i<4;i++) B(black,23.743f,1.169f+.028f*i,26.994f,.113f,.011f,.013f);
                B(ink,24.035f,2.34f,27.16f,.488f,.329f,.074f);
                Letter("03",V(24.035f,2.343f,27.118f),X,.202f,.424f,amber);
                B(ink,22.86f,2.531f,28.554f,1.482f,.041f,.388f);
                for(int i=-1;i<=1;i++)
                    B(cream,22.86f,2.498f,28.554f+i*.112f,1.311f,.034f,.065f);

                // Entry mat is a thin finish, not a walking obstruction.
                B(bezel,22.331f,.011f,27.82f,2.303f,.008f,.89f);
                for(int i=0;i<23;i++) B(rim,22.331f,.016f,27.424f+i*.036f,2.244f,.003f,.018f);

                // A pinned handover ledger and key hooks beside the old card cradle.
                B(oak,21.86f,1.726f,30.654f,1.489f,.823f,.054f);
                B(0x966a43,21.86f,1.726f,30.622f,1.401f,.749f,.022f);
                for(int i=0;i<4;i++)
                {
                    float x=21.378f+i*.335f,h=1.701f+.071f*(i%2);
                    B(i==2?0xc7d8cd:paper,x,h,30.603f,.261f,.356f,.009f);
                    B(i%2==0?oxide:jade,x,h+.143f,30.593f,.206f,.031f,.008f);
                    for(int j=0;j<7;j++)
                        B(rim,x-.022f+(j%3)*.009f,h+.081f-j*.034f,30.595f,
                            .142f+.018f*(j%3),.005f,.006f);
                    Disk(red,V(x,h+.164f,30.579f),.013f,.016f,8);
                }
                B(ink,21.86f,2.272f,30.642f,1.42f,.229f,.067f);
                Letter(L10n.T("SHIFT B", "SYIF B"),V(21.86f,2.269f,30.602f),X,.109f,1.19f,amber);
                B(ink,24.743f,1.557f,28.474f,.064f,1.194f,1.363f);
                B(zinc,24.705f,1.565f,28.474f,.033f,1.079f,1.271f);
                for(int i=0;i<3;i++)
                for(int j=0;j<6;j++)
                {
                    float y=1.26f+i*.292f,z=28.015f+j*.18f;
                    B(bezel,24.665f,y,z,.053f,.04f,.036f);
                    if((i*3+j)%4==1) continue;
                    B(j%2==0?brass:enamel,24.661f,y-.052f,z,.022f,.097f,.049f);
                    B(j%2==0?enamel:brass,24.653f,y-.11f,z,.023f,.063f,.016f);
                }
                Letter(L10n.T("KEYS", "KUNCI"),V(24.671f,2.006f,28.47f),-Z,.102f,.876f,ink);
                Letter(L10n.T("SECURITY   /   03", "BILIK KAWALAN / 03"),V(22.86f,2.34f,30.841f),-X,.166f,3.26f,cream);
                Bake("G / Security room and handover board");
            }

            void Console()
            {
                float x=23.58f;
                Solid("Desk",x,.43f,30.117f,1.724f,.86f,.868f);
                Solid("CRT",x,1.274f,30.235f,1.119f,.812f,.651f);
                B(ink,x,.055f,30.166f,1.604f,.11f,.719f);
                B(jade,x,.445f,30.175f,1.576f,.675f,.693f);
                B(brass,x,.787f,30.117f,1.705f,.054f,.824f);
                B(oak,x,.833f,30.117f,1.724f,.053f,.868f);
                B(zinc,x,.822f,29.686f,1.724f,.021f,.017f);
                for(int i=0;i<3;i++)
                {
                    float y=.223f+i*.224f;
                    B(tile,x+.487f,y,29.818f,.51f,.198f,.039f);
                    B(rim,x+.487f,y+.028f,29.787f,.203f,.039f,.031f);
                    B(brass,x+.487f,y+.03f,29.769f,.154f,.013f,.016f);
                }
                B(darkGreen,x-.264f,.436f,29.819f,.912f,.608f,.038f);
                B(ink,x-.264f,.54f,29.791f,.778f,.171f,.025f);
                Letter("VHS / 03",V(x-.264f,.541f,29.773f),X,.084f,.655f,paper);
                for(int i=0;i<4;i++) B(ink,x-.264f,.232f+i*.043f,29.793f,.724f,.019f,.026f);

                // VHS deck with a real tape slot, transport controls and labels.
                Case(bezel,V(x,.94f,30.202f),1.024f,.151f,.565f,.018f);
                Case(rim,V(x,.941f,29.913f),.994f,.136f,.047f,.011f);
                B(black,x-.131f,.948f,29.886f,.49f,.057f,.022f);
                B(zinc,x-.131f,.951f,29.876f,.436f,.032f,.011f);
                for(int i=0;i<5;i++)
                    B(i==4?oxide:enamel,x+.191f+i*.056f,.947f,29.876f,.044f,.032f,.031f);
                B(amber,x-.432f,.938f,29.882f,.045f,.014f,.012f);

                // Lacquered deep-backed CRT, shadow gap, anodised bevel, glass.
                Case(bezel,V(x,1.362f,30.252f),1.041f,.654f,.563f,.058f);
                Case(zinc,V(x,1.359f,29.976f),1.111f,.677f,.11f,.047f);
                Case(ink,V(x,1.359f,29.921f),1.079f,.647f,.063f,.042f);
                Case(rim,V(x-.055f,1.371f,29.891f),.879f,.518f,.048f,.032f);
                Case(black,V(x-.055f,1.371f,29.863f),.827f,.479f,.021f,.024f);
                for(int i=0;i<2;i++)
                {
                    float y=1.25f+i*.177f;
                    Disk(zinc,V(x+.457f,y,29.855f),.051f,.041f);
                    Disk(bezel,V(x+.457f,y,29.837f),.041f,.019f);
                    B(enamel,x+.457f,y+.021f,29.833f,.006f,.028f,.01f);
                }
                for(int i=0;i<6;i++)
                    B(rim,x+.459f,1.104f+i*.013f,29.881f,.099f,.007f,.022f);
                B(aqua,x+.46f,1.596f,29.882f,.048f,.011f,.021f);
                Letter("SERI",V(x-.39f,1.083f,29.882f),X,.024f,.124f,paper);
                for(int i=0;i<9;i++)
                    B(black,x-.325f+i*.084f,1.691f,30.226f,.052f,.008f,.322f);
                owner.image=owner.Keep(new Material(shader) {name="CRT / live phosphor"});
                owner.image.SetColor("_BaseColor",new Color(.003f,.006f,.005f,1));
                owner.image.SetFloat("_Metallic",0);
                owner.image.SetFloat("_Smoothness",.20f);
                owner.image.EnableKeyword("_EMISSION");
                owner.image.SetColor("_EmissionColor",new Color(.91f,1.25f,1.07f,1));
                bool detailed=SeriCctvControl.TryPlace(Root,V(x,.8595f,29.706f),-Z,"03",owner.image,
                    ref owner.controlFinish,m=>owner.Keep(m),out owner.controls);
                if(!detailed)
                {
                    // Tabletop camera selector and a worn keyboard of separate keys.
                    Case(ink,V(x-.022f,.887f,29.79f),.785f,.051f,.184f,.009f);
                    for(int row=0;row<3;row++)
                    for(int col=0;col<13;col++)
                        B(col==12?oxide:col==0?zinc:enamel,x-.361f+.056f*col,.918f,
                            29.729f+.057f*row,.048f,.026f,.043f);
                    B(bezel,x-.599f,.901f,29.923f,.273f,.081f,.34f);
                    for(int i=0;i<6;i++)
                        B(i==1?amber:enamel,x-.642f+.09f*(i%2),.948f,
                            29.796f+.068f*(i/2),.075f,.025f,.047f);
                    B(black,x-.604f,.988f,30.031f,.024f,.108f,.024f);
                    Case(oxide,V(x-.604f,1.058f,30.03f),.061f,.067f,.059f,.012f);

                }
                // Rosewood speaker and a stack of incident files.
                B(oak,x+.692f,1.105f,30.173f,.248f,.488f,.344f);
                B(black,x+.692f,1.105f,29.996f,.207f,.45f,.034f);
                Disk(rim,V(x+.692f,1.031f,29.957f),.086f,.023f,20);
                Disk(ink,V(x+.692f,1.031f,29.95f),.062f,.011f);
                Disk(zinc,V(x+.692f,1.208f,29.96f),.04f,.019f);
                for(int i=0;i<13;i++) B(bezel,x+.692f,.908f+i*.032f,29.939f,.204f,.009f,.016f);
                if(!detailed)
                {
                    for(int i=0;i<3;i++)
                    {
                        B(i==0?oxide:jade,x+.618f,.87f+i*.027f,29.812f,.368f,.011f,.209f);
                        B(paper,x+.623f,.883f+i*.027f,29.815f,.355f,.016f,.2f);
                    }
                }
                B(ink,x,2.02f,30.625f,1.679f,.476f,.083f);
                B(jade,x,2.027f,30.575f,1.592f,.389f,.039f);
                Letter("BILIK KAWALAN",V(x,2.097f,30.548f),X,.112f,1.39f,cream);
                Letter("RADIO / MACHINES",V(x,1.916f,30.548f),X,.067f,1.382f,aqua);
                Bake("03 / CRT switcher and tape deck");

                const float w=.78f;
                var centre=V(x-.055f,1.371f,29.848f);
                Panel(glass,centre,X*w,Y*(w*.5625f));
                Letter("CCTV",centre-Z*.004f+Y*.043f,X,.105f,.55f,aqua);
                Letter(L10n.T("STANDBY", "SEDIA"),centre-Z*.004f-Y*.084f,X,.037f,.46f,cream);
                for(int k=0;k<6;k++)
                    Panel(k==1 ? amber : jade,centre+V((k-2.5f)*.061f,-.159f,-.004f),X*.053f,Y*.008f);
                owner.standby=Bake("CRT / standby card",null,DisplayLayer);
                Panel(-1,centre,X*w,Y*(w*.5625f));
                owner.active=Bake("CRT / received video",owner.image,DisplayLayer);
                owner.active.SetActive(false);
            }

            void Radio()
            {
                // Machines provides the counter; the stereo feet sit exactly
                // on its 1.10 m surface. The front faces the open south aisle.
                const float x=33.98f,z=22.5f;
                for(int i=-1;i<=1;i+=2) B(black,x+.201f*i,1.109f,z,.094f,.018f,.14f);
                Case(bezel,V(x,1.239f,z+.006f),.62f,.242f,.182f,.015f);
                Case(zinc,V(x,1.239f,z-.083f),.604f,.226f,.029f,.014f);
                Case(ink,V(x,1.229f,z-.099f),.575f,.173f,.017f,.011f);
                for(int k=-1;k<=1;k+=2)
                {
                    float cx=x+k*.202f;
                    Disk(zinc,V(cx,1.229f,z-.110f),.077f,.011f,24);
                    Disk(black,V(cx,1.229f,z-.113f),.071f,.012f,24);
                    Disk(rim,V(cx,1.229f,z-.114f),.057f,.005f,20);
                    Disk(glass,V(cx,1.229f,z-.116f),.031f,.003f);
                    for(int j=-8;j<=8;j++)
                    {
                        float dy=j*.0082f;
                        B(ink,cx,1.229f+dy,z-.118f,
                            2f*Mathf.Sqrt(.071f*.071f-dy*dy),.0034f,.0025f);
                    }
                    B(zinc,x+k*.179f,1.393f,z+.021f,.026f,.069f,.032f);
                    B(rim,x+k*.179f,1.365f,z+.021f,.056f,.012f,.051f);
                }
                // Taped grip, two spools and a calibrated tuning window.
                Case(black,V(x,1.424f,z+.021f),.385f,.028f,.042f,.005f);
                for(int i=0;i<5;i++) B(i%2==0?paper:brass,x+.051f+i*.011f,1.424f,z+.021f,.011f,.03f,.045f);
                Case(tile,V(x,1.211f,z-.108f),.213f,.116f,.016f,.009f);
                B(black,x,1.224f,z-.118f,.166f,.062f,.008f);
                for(int k=-1;k<=1;k+=2)
                {
                    Disk(paper,V(x+.047f*k,1.223f,z-.125f),.02f,.007f,12);
                    Disk(ink,V(x+.047f*k,1.223f,z-.127f),.011f,.005f,10);
                }
                B(brass,x,1.209f,z-.125f,.073f,.004f,.006f);
                Letter("RADIO",V(x,1.175f,z-.122f),X,.020f,.146f,cream);
                B(black,x,1.289f,z-.109f,.211f,.033f,.008f);
                for(int j=0;j<27;j++)
                    B(j==17?red:enamel,x-.095f+j*.0073f,1.29f,z-.115f,.0023f,j%5==0?.021f:.011f,.003f);
                B(amber,x+.025f,1.289f,z-.118f,.004f,.028f,.003f);
                B(oxide,x-.185f,1.331f,z-.102f,.148f,.009f,.008f);
                for(int i=0;i<6;i++)
                    B(i==0?oxide:zinc,x+(i-2.5f)*.029f,1.365f,z-.044f,.024f,.019f,.048f);
                for(int i=0;i<3;i++)
                    Disk(black,V(x+.147f+i*.052f,1.332f,z-.11f),.013f,.018f,12);
                // Hinged aerial, folded for storage along the rear edge.
                B(zinc,x-.006f,1.374f,z+.074f,.477f,.008f,.008f);
                B(black,x+.229f,1.374f,z+.074f,.023f,.016f,.016f);
                B(zinc,x-.236f,1.37f,z+.074f,.026f,.024f,.018f);
                Bake("Machines / portable radio cassette");
                for(int i=0;i<9;i++)
                    B(i<6?aqua:i==8?red:amber,x-.23f+i*.011f,1.331f,z-.11f,.007f,.011f,.006f);
                B(red,x-.128f,1.33f,z-.112f,.013f,.012f,.006f);
                owner.onAir=Bake("Machines / radio on-air LEDs");
                owner.onAir.SetActive(false);
            }

            void Mount(View v)
            {
                Vector3 forward=(v.Target-v.From).normalized;
                var right=Vector3.Cross(Y,forward).normalized;
                var up=Vector3.Cross(forward,right).normalized;
                Vector3 c=v.From-forward*.171f;
                Link(rim,v.Support,c-forward*.069f,.046f);
                Box(zinc,c,right*.16f,up*.124f,forward*.223f);
                Box(ink,c+up*.067f+forward*.031f,right*.178f,up*.016f,forward*.291f);
                Box(bezel,c+forward*.119f,right*.157f,up*.101f,forward*.029f);
                Box(black,c+forward*.141f,right*.076f,up*.077f,forward*.024f);
                Box(glass,c+forward*.155f,right*.048f,up*.048f,forward*.008f);
                Box(red,c+forward*.137f+right*.061f-up*.028f,right*.012f,up*.012f,forward*.012f);
                Bake("CCTV "+v.Number+" / "+v.Label);
            }

            public void Build()
            {
                finish=owner.Keep(new Material(shader) {name="Galeri Seri / security fittings"});
                finish.SetColor("_BaseColor",Color.white);
                finish.SetFloat("_Metallic",.17f);
                finish.SetFloat("_Smoothness",.45f);
                Room(); Console(); Radio();
                foreach(var v in Channels) Mount(v);
                Palette();
            }
        }
    }
}

