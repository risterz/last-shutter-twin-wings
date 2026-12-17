using System;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace LastShutter
{
    // The title is a real camera-space layer over the installed mall. It
    // owns no input module, additional camera, physics object or timed cue.
    // Disposed at the existing BeginRun transition before gameplay starts.
    internal sealed class TitleScreen : IDisposable
    {
        internal const string CreatorCredit = "Made by Risterz";
        internal const string OwnerCredit = "GAME OWNER";
        internal const string ContentWarning = "Content warning: sudden scares and loud audio.";
        static readonly Color Linen = new Color32(239,235,216,255);
        static readonly Color Quiet = new Color32(203,204,193,255);
        static readonly Color Worn = new Color32(189,139,99,255);
        static readonly Color Rust = new Color32(164,72,49,255);
        static readonly Color Ink = new Color32(20,20,17,255);
        static readonly Color KeyPlate = new Color32(44,37,29,255);
        static readonly Color Button = new Color32(200,163,120,255);
        static readonly Color ButtonHover = new Color32(226,190,140,255);
        const float Depth = .22f, ArtRatio = 465f / 1210f;

        internal readonly struct Layout
        {
            internal readonly float Width, Height, Scale, Gutter, Header, Footer;
            internal readonly Rect Art, Tag, Action, Night, Credit, Owner, Maker, Warning;
            internal readonly bool Wide;
            internal Layout(int px, int py)
            {
                px=Mathf.Max(1,px); py=Mathf.Max(1,py);
                Wide=(float)px/py>=1.42f;
                Scale=Mathf.Min(px/(Wide?1060f:600f),py/760f);
                Width=px/Scale; Height=py/Scale;
                Gutter=Mathf.Clamp(Width*.062f,33f,98f);
                Header=Mathf.Clamp(Height*.057f,35f,62f);
                float aw=Mathf.Min(Width*(Wide?.53f:.84f),650f);
                float ay=Height*.162f;
                Art=new Rect(Gutter-3,ay,aw,aw*ArtRatio);
                Tag=new Rect(Gutter,Art.yMax+24f,Width-Gutter*2,32f);
                Action=new Rect(Gutter,Tag.yMax+18f,Mathf.Min(Wide?352f:374f,Width-Gutter*2),62f);
                // Keep the existing primary action and maker credit untouched.
                float nx=Action.xMax+12f;
                Night=new Rect(nx,Action.y,Mathf.Min(251f,Width-Gutter-nx),Action.height);
                // Noninteractive credit below Begin Shift, before the existing controls.
                Credit=new Rect(Gutter,Action.yMax+16f,Action.width,32f);
                Owner=new Rect(Credit.x+11f,Credit.y,103f,Credit.height);
                Maker=new Rect(Credit.x+126f,Credit.y,Credit.width-126f,Credit.height);
                Footer=Height-166f;
                Warning=new Rect(Gutter,Height-48f,Width-2f*Gutter,26f);
            }
            internal bool Hit(Vector3 mouse, int screenHeight) =>
                Action.Contains(new Vector2(mouse.x/Scale,(screenHeight-mouse.y)/Scale));
        }

        readonly Camera eye;
        readonly GameObject host;
        readonly Canvas canvas;
        readonly RectTransform plane;
        readonly Font font;
        readonly Texture2D letter,shade;
        readonly RawImage backdrop,brand,headerDot,separator,primary,primaryEdge,confirmPlate,
                          keyV,keyH,line1,line2,line3,line4,creditTick,creditDivider;
        readonly Text masthead,serial,tagline,begin,enter,controls,move,use,
                      soundKey,motionKey,soundState,motionState,warning,owner,maker;
        readonly RawImage nightPlate,nightEdge,nightKey;
        readonly Text nightLabel,nightHint,nightShortcut;
        readonly bool nightUnlocked;
        bool nightHighlighted;
        static readonly Color NightBase = new Color32(37,34,28,247);
        static readonly Color NightHover = new Color32(75,58,40,255);
        readonly bool originalArt;
        Layout current;
        int width,height;
        bool highlighted, soundOff, comfort;

        internal bool HasOriginalArt => originalArt;
        internal bool Visible => host && host.activeInHierarchy;
        Rect Pixels(Rect box) => new Rect(box.x*current.Scale,box.y*current.Scale,
            box.width*current.Scale,box.height*current.Scale);
        internal Rect PrimaryPixels => Pixels(current.Action);
        internal Rect NightPixels => Pixels(current.Night);
        internal Rect CreditPixels => Pixels(current.Credit);
        internal Rect OwnerPixels => Pixels(current.Owner);
        internal Rect MakerPixels => Pixels(current.Maker);
        internal float FooterPixels => current.Footer*current.Scale;
        internal string CreatorText => maker && maker.enabled ? maker.text : "";
        internal string OwnerText => owner && owner.enabled ? owner.text : "";
        internal string WarningText => warning && warning.enabled ? warning.text : "";
        internal string SoundText => soundState ? soundState.text : "";
        internal string MotionText => motionState ? motionState.text : "";

        internal TitleScreen(Camera eye, bool nightAccess = false)
        {
            nightUnlocked=nightAccess;
            this.eye=eye;
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (!font) throw new InvalidOperationException("Built-in menu typeface unavailable.");
            host=new GameObject("LAST SHUTTER | title", typeof(RectTransform), typeof(Canvas));
            plane=(RectTransform)host.transform;
            plane.SetParent(eye.transform,false);
            plane.localPosition=Vector3.forward*Depth;
            canvas=host.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;
            canvas.worldCamera=eye;
            canvas.sortingOrder=210;
            shade=MakeShade();
            letter=new Texture2D(2,2,TextureFormat.RGBA32,false,false){name="LAST SHUTTER | original steel lettering"};
            var atlas=Resources.Load<TextAsset>("LastShutterTitle");
            originalArt=atlas && ImageConversion.LoadImage(letter,atlas.bytes,true) && letter.width==1210 && letter.height==465;
            letter.wrapMode=TextureWrapMode.Clamp;
            letter.filterMode=FilterMode.Bilinear;
            backdrop=Image("Practical-light vignette",shade,Color.white);
            headerDot=Image("Shift marker",null,Rust);
            masthead=Label("GALERI SERI   /   KUALA LUMPUR",15,Linen,true);
            serial=Label(L10n.T("NIGHT SECURITY   /   02:17", "PENGAWAL MALAM   /   02:17"),14,Quiet,true,TextAnchor.MiddleRight);
            separator=Image("Header hairline",null,new Color32(161,140,112,112));
            brand=Image("Hand-cut original logo",letter,Color.white);
            brand.enabled=originalArt;
            // Fail readable, not blank, if a hand-edited source project loses
            // the atlas. The package regression requires the original art.
            if(!originalArt)
            {
                var fallback=Label("LAST\nSHUTTER",81,Linen,true);
                Overlay(fallback,new Rect(44,130,550,240));
            }
            tagline=Label(L10n.T("THE MALL IS CLOSED. YOUR SHIFT ISN'T.", "KEDAI DAH TUTUP. SYIF ANDA BELUM TAMAT."),19,Linen,true);
            primary=Image("Begin Shift button",null,Button);
            primaryEdge=Image("Dark copper edge",null,Rust);
            begin=Label(L10n.T("BEGIN SHIFT", "MULA SYIF"),23,Ink,true);
            confirmPlate=Image("Enter key plate",null,KeyPlate);
            enter=Label("ENTER",13,Linen,true,TextAnchor.MiddleCenter);
            nightPlate=Image("Night Shift",null,NightBase);
            nightEdge=Image("Night Shift edge",null,nightUnlocked ? Button : Rust);
            nightLabel=Label(L10n.T("NIGHT SHIFT", "SYIF MALAM"),16,nightUnlocked ? Linen : Quiet,true);
            nightHint=Label("",13,nightUnlocked ? ButtonHover : Quiet,false);
            nightKey=Image("Night Shift key plate",null,Button);
            nightShortcut=Label("N",14,Ink,true,TextAnchor.MiddleCenter);
            creditTick=Image("Owner credit mark",null,Worn);
            creditDivider=Image("Owner credit divider",null,new Color32(156,131,98,155));
            owner=Label(L10n.T(OwnerCredit, "PEMILIK"),13,Worn,true);
            maker=Label(CreatorCredit,22,Linen,true);
            controls=Label(L10n.T("CONTROLS", "KAWALAN"),12,Worn,true);
            move=Label(L10n.T("WASD Move     Mouse Look     Shift Sprint", "WASD Gerak     Tetikus Pandang     Shift Pecut"),17,Linen,false);
            use=Label(L10n.T("E Interact     F Torch     M Map     Esc Pause", "E Guna     F Lampu suluh     M Peta     Esc Jeda"),17,Linen,false);
            keyV=Image("V key plate",null,KeyPlate);
            soundKey=Label("V",13,Linen,true,TextAnchor.MiddleCenter);
            soundState=Label(L10n.T("SOUND ON", "BUNYI HIDUP"),13,Quiet,true);
            keyH=Image("H key plate",null,KeyPlate);
            motionKey=Label("H",13,Linen,true,TextAnchor.MiddleCenter);
            motionState=Label(L10n.T("REDUCED MOTION OFF", "KURANGKAN GERAKAN: MATI"),13,Quiet,true);
            line1=Image("Warning mark top",null,Rust); line2=Image("Warning mark edge",null,Rust);
            line3=Image("Warning mark bottom",null,Rust); line4=Image("Warning point",null,Worn);
            warning=Label(L10n.T(ContentWarning, "Amaran: adegan mengejutkan dan bunyi kuat."),15,Quiet,false);
            Resize(Screen.width,Screen.height);
        }

        internal static bool Clicked(Vector3 mouse, int width, int height) =>
            new Layout(width,height).Hit(mouse,height);

        internal static bool NightClicked(Vector3 mouse, int width, int height)
        {
            var page = new Layout(width, height);
            return page.Night.Contains(new Vector2(mouse.x/page.Scale, (height-mouse.y)/page.Scale));
        }

        Texture2D MakeShade()
        {
            const int W=112,H=64;
            var tex=new Texture2D(W,H,TextureFormat.RGBA32,false,true){name="Title-only lens shade"};
            var pixels=new Color32[W*H];
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                float u=x/(W-1f),v=y/(H-1f);
                float left=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.20f,.77f,u));
                float floor=.14f*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.39f,v)));
                float cap=.13f*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.75f,1f,v));
                float far=.08f*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.82f,1f,u));
                byte a=(byte)Mathf.RoundToInt(255f*Mathf.Min(.965f,.19f+.71f*left+floor+cap+far));
                pixels[y*W+x]=new Color32(0,0,0,a);
            }
            tex.wrapMode=TextureWrapMode.Clamp;
            tex.filterMode=FilterMode.Bilinear;
            tex.SetPixels32(pixels); tex.Apply(false,true);
            return tex;
        }

        RawImage Image(string name, Texture image,Color tint)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
            go.transform.SetParent(plane,false);
            var view=go.GetComponent<RawImage>();
            view.texture=image?image:Texture2D.whiteTexture;
            view.color=tint;
            view.raycastTarget=false;
            return view;
        }

        Text Label(string value,int size,Color color,bool bold,TextAnchor align=TextAnchor.MiddleLeft)
        {
            var go=new GameObject("Title text",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));
            go.transform.SetParent(plane,false);
            var t=go.GetComponent<Text>();
            t.font=font;
            t.fontSize=size;
            t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            t.color=color;
            t.text=value;
            t.supportRichText=false;
            t.alignment=align;
            t.horizontalOverflow=HorizontalWrapMode.Overflow;
            t.verticalOverflow=VerticalWrapMode.Overflow;
            t.raycastTarget=false;
            return t;
        }

        static void Overlay(Graphic ui,Rect r)
        {
            var t=ui.rectTransform;
            t.anchorMin=t.anchorMax=t.pivot=new Vector2(0,1);
            t.sizeDelta=r.size;
            t.anchoredPosition=new Vector2(r.x,-r.y);
        }
        static void Place(Graphic ui,float x,float y,float w,float h)=>
            Overlay(ui,new Rect(x,y,w,h));

        internal void Resize(int w,int h)
        {
            if(w==width && h==height)return;
            width=w;height=h;
            current=new Layout(w,h);
            Layout p=current;
            plane.sizeDelta=new Vector2(p.Width,p.Height);
            plane.localScale=Vector3.one*(2f*Depth*Mathf.Tan(eye.fieldOfView*.5f*Mathf.Deg2Rad)/p.Height);
            float x=p.Gutter,y=p.Header;
            Place(backdrop,-1,-1,p.Width+2,p.Height+2);
            Place(headerDot,x,y+5,4,16);
            Place(masthead,x+14,y,380,26);
            serial.enabled=p.Wide;
            Place(serial,p.Width-x-285,y,285,26);
            Place(separator,x,y+36,p.Width-2*x,1);
            Overlay(brand,p.Art);
            Overlay(tagline,p.Tag);
            var a=p.Action;
            Overlay(primary,a);
            Place(primaryEdge,a.x,a.y,4,a.height);
            Place(begin,a.x+20,a.y,a.width-93,a.height);
            Place(confirmPlate,a.xMax-79,a.y+18,64,26);
            Place(enter,a.xMax-79,a.y+18,64,26);
            var n=p.Night;
            bool compact=n.width<215f;
            bool showKey=nightUnlocked && !compact;
            nightKey.enabled=nightShortcut.enabled=showKey;
            Overlay(nightPlate,n);
            Place(nightEdge,n.x,n.y,3,n.height);
            float left=compact?10f:16f;
            float textWidth=n.width-left-(showKey?50f:6f);
            nightLabel.fontSize=compact?13:16;
            // The smallest portrait layout reserves 124 units for this pill.
            if (L10n.BM && textWidth < 120f) nightLabel.fontSize=12;
            nightLabel.text=nightUnlocked && compact ? L10n.T("[N] NIGHT SHIFT", "[N] SYIF MALAM") : L10n.T("NIGHT SHIFT", "SYIF MALAM");
            nightHint.text=nightUnlocked ? (compact ? L10n.T("Shuffle run", "Mod rawak") : L10n.T("New fuse & patrols", "Fius & rondaan baharu")) :
                (compact ? L10n.T("Escape to unlock", "Tamatkan syif") : L10n.T("Finish a full run to unlock", "Tamatkan satu syif"));
            Place(nightLabel,n.x+left,n.y+8,textWidth,25);
            if (L10n.BM) nightHint.fontSize = compact ? 12 : 13;
            Place(nightHint,n.x+left,n.y+31,textWidth,22);
            Place(nightKey,n.xMax-42,n.y+18,26,26);
            Place(nightShortcut,n.xMax-42,n.y+18,26,26);
            var authorship=p.Credit;
            Place(creditTick,authorship.x,authorship.y+10f,2f,12f);
            Place(creditDivider,authorship.x+115f,authorship.y+7f,1f,18f);
            Overlay(owner,p.Owner);
            Overlay(maker,p.Maker);
            float f=p.Footer;
            Place(controls,x,f,240,17);
            Place(move,x,f+20,478,23);
            Place(use,x,f+45,478,23);
            Place(keyV,x,f+79,23,21);
            Place(soundKey,x,f+79,23,21);
            Place(soundState,x+31,f+78,124,23);
            Place(keyH,x+152,f+79,23,21);
            Place(motionKey,x+152,f+79,23,21);
            Place(motionState,x+183,f+78,285,23);
            var note=p.Warning;
            Place(line1,note.x,note.y+7,13,1); Place(line2,note.x,note.y+7,1,13);
            Place(line3,note.x,note.y+19,13,1); Place(line4,note.x+6,note.y+11,1,5);
            Place(warning,note.x+22,note.y,note.width-22,note.height);
        }

        internal void Update(int w,int h,Vector3 mouse,bool muted,bool reduce)
        {
            Resize(w,h);
            bool hover=current.Hit(mouse,h);
            if(hover!=highlighted)
            {
                highlighted=hover;
                primary.color=hover?ButtonHover:Button;
            }
            bool nightHover=nightUnlocked && current.Night.Contains(
                new Vector2(mouse.x/current.Scale,(h-mouse.y)/current.Scale));
            if(nightHover!=nightHighlighted)
            {
                nightHighlighted=nightHover;
                nightPlate.color=nightHover?NightHover:NightBase;
            }
            if(muted!=soundOff)
            {
                soundOff=muted;
                soundState.text=muted?L10n.T("SOUND OFF", "BUNYI MATI"):L10n.T("SOUND ON", "BUNYI HIDUP");
            }
            if(reduce!=comfort)
            {
                comfort=reduce;
                motionState.text=reduce?L10n.T("REDUCED MOTION ON", "KURANGKAN GERAKAN: HIDUP"):L10n.T("REDUCED MOTION OFF", "KURANGKAN GERAKAN: MATI");
            }
        }

        public void Dispose()
        {
            if(host){host.SetActive(false);Object.Destroy(host);}
            if(letter)Object.Destroy(letter);
            if(shade)Object.Destroy(shade);
        }
    }
}

