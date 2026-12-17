using System;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace LastShutter
{
    // A static security-desk plate on the one real game camera. It owns no
    // EventSystem, extra lens, physics, animation, sound, or game state.
    internal sealed class PauseScreen : IDisposable
    {
        internal enum Action { None, Resume, Sound, Motion, LeavePractice }

        internal readonly struct Layout
        {
            internal readonly float Width, Height, Scale;
            internal readonly Rect Plate, Word, Objective, Resume, Sound, Motion, Leave;
            internal readonly bool Practice;
            internal Layout(int px, int py, bool practice)
            {
                px = Mathf.Max(1, px); py = Mathf.Max(1, py);
                Practice = practice;
                bool wide = (float)px / py >= 1.33f;
                Scale = Mathf.Min(px/(wide ? 1090f : 622f), py/(practice ? 700f : 640f));
                Width = px / Scale; Height = py / Scale;
                float w = Mathf.Min(532f, Width - 74f), h = practice ? 505f : 443f;
                float x = wide ? Mathf.Clamp(Width * .071f, 48f, 105f) : (Width - w) * .5f;
                float y = (Height - h) * .5f;
                Plate = new Rect(x, y, w, h);
                Word = new Rect(x + 26f, y + 49f, L10n.BM ? 218f : 327f, 72f);
                Objective = new Rect(x + 25f, y + 147f, w - 50f, 77f);
                Resume = new Rect(x + 25f, y + 243f, w - 50f, 57f);
                float half = (w - 62f) * .5f;
                Sound = new Rect(x + 25f, y + 315f, half, 56f);
                Motion = new Rect(Sound.xMax + 12f, Sound.y, half, Sound.height);
                Leave = practice ? new Rect(x + 25f, y + 384f, w - 50f, 45f) : Rect.zero;
            }
            internal Rect Pixels(Rect rect) =>
                new Rect(rect.x*Scale, rect.y*Scale, rect.width*Scale, rect.height*Scale);
            internal Action Hit(Vector3 pointer, int pxHeight)
            {
                var at = new Vector2(pointer.x/Scale, (pxHeight-pointer.y)/Scale);
                if (Resume.Contains(at)) return Action.Resume;
                if (Sound.Contains(at)) return Action.Sound;
                if (Motion.Contains(at)) return Action.Motion;
                if (Practice && Leave.Contains(at)) return Action.LeavePractice;
                return Action.None;
            }
        }

        static readonly Color Paper = new Color32(238, 232, 213, 255);
        static readonly Color Quiet = new Color32(199, 197, 177, 255);
        static readonly Color Brass = new Color32(200, 166, 111, 255);
        static readonly Color Rim = new Color32(118, 91, 58, 255);
        static readonly Color Rail = new Color32(69, 61, 46, 255);
        static readonly Color Ink = new Color32(20, 20, 16, 255);
        static readonly Color Teal = new Color32(139, 203, 180, 255);
        static readonly Color Slate = new Color32(31, 37, 32, 255);
        static readonly Color Card = new Color32(30, 34, 29, 255);
        static readonly Color CardHover = new Color32(48, 51, 39, 255);
        static readonly Color CardRim = new Color32(77, 75, 56, 255);
        static readonly Color Button = new Color32(223, 187, 129, 255);
        static readonly Color ButtonHover = new Color32(247, 213, 158, 255);
        const float NearReserve = .007f;
        readonly Camera eye;
        readonly GameObject host;
        readonly RectTransform plane;
        readonly Font font;
        readonly Texture2D shade, metal, lettering;
        readonly RawImage vignette, shadow, frame, plate, top, bar, splitter, marker, brand,
            objectiveBack, objectiveEdge, primaryBack, primaryEdge, primaryKey, lowerLine, practiceBack, practiceEdge,
            soundBack, soundFrame, soundKey, motionBack, motionFrame, motionKey;
        readonly RawImage[] screws = new RawImage[8], grooves = new RawImage[3], chapter = new RawImage[7];
        readonly Text masthead, station, context, pausedLabel, objectiveLabel, objectiveText, step,
            resume, resumeKey, resumeArrow, sound, soundState, shortcutV, motion, motionState, shortcutH,
            practiceLabel, practiceKey, footer, status;
        Layout page;
        int width, height;
        bool isPractice;
        float fov, near;

        internal bool Visible => host && host.activeInHierarchy;
        internal Rect ResumePixels => page.Pixels(page.Resume);
        internal Rect SoundPixels => page.Pixels(page.Sound);
        internal Rect MotionPixels => page.Pixels(page.Motion);
        internal Rect LeavePixels => page.Pixels(page.Leave);
        internal Rect BoardPixels => page.Pixels(page.Plate);
        internal Rect WordPixels => page.Pixels(page.Word);
        internal Rect ObjectivePixels => page.Pixels(page.Objective);
        internal string ObjectiveText => objectiveText.text;
        internal string StageText => step.text;
        internal string SoundText => soundState.text;
        internal string MotionText => motionState.text;
        internal string FooterText => footer.text;

        internal static Action Hit(Vector3 pointer, int w, int h, bool practice) =>
            new Layout(w,h,practice).Hit(pointer,h);

        internal PauseScreen(Camera eye)
        {
            this.eye = eye;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (!font) throw new InvalidOperationException("Built-in pause typeface is unavailable.");
            host = new GameObject("GALERI SERI | security pause", typeof(RectTransform), typeof(Canvas));
            plane = (RectTransform)host.transform;
            plane.SetParent(eye.transform,false);
            plane.localPosition = Vector3.forward * (eye.nearClipPlane + NearReserve);
            var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = eye;
            canvas.sortingOrder = 215;
            shade = Shade(); metal = Metal(); lettering = Wordmark();

            vignette = Image("Unmoving night vignette",shade,Color.white);
            shadow = Image("Backing shadow",null,new Color32(0,0,0,116));
            frame = Image("Anodized frame",null,Rim);
            plate = Image("Dark brushed security plate",metal,Color.white);
            top = Image("Brass top joint",null,Brass);
            bar = Image("Masthead rail",null,Rail);
            for (int i=0;i<grooves.Length;i++) grooves[i]=Image("Shutter seam "+i,null,Rail);
            for (int i=0;i<screws.Length;i++)
                screws[i]=Image("Countersunk fitting "+i,null,i<4?new Color32(108,89,61,255):new Color32(39,34,26,255));
            marker = Image("Static held indicator",null,Teal);
            masthead = Label("GALERI SERI",15,Paper,true);
            station = Label(L10n.T("NIGHT SECURITY", "PENGAWAL MALAM"),12,Brass,true,TextAnchor.MiddleRight);
            brand = Image("Original PAUSED stencil",lettering,Color.white);
            status = Label(L10n.T("SHIFT HELD", "SYIF DIJEDA"),12,Teal,true,TextAnchor.MiddleRight);
            pausedLabel = Label(L10n.T("PAUSED", "JEDA"),61,Paper,true);
            pausedLabel.enabled = !lettering; // readable fallback, never duplicate the stencil
            context = Label("",14,Quiet,false);
            splitter = Image("Brass divider",null,Rim);
            objectiveBack = Image("Objective well",null,new Color32(19,24,20,255));
            objectiveEdge = Image("Objective accent",null,Brass);
            objectiveLabel = Label(L10n.T("CURRENT OBJECTIVE", "TUGAS SEMASA"),12,Brass,true);
            objectiveText = Label("",24,Paper,true);
            if (L10n.BM)
            {
                // A single line for the task, including a shuffled cabinet.
                objectiveText.resizeTextMinSize=16;
                objectiveText.resizeTextMaxSize=24;
                objectiveText.resizeTextForBestFit=true;
            }
            step = Label("",12,Quiet,true,TextAnchor.MiddleRight);
            for(int i=0;i<chapter.Length;i++) chapter[i]=Image("Seven-stage bar "+i,null,Rail);

            primaryBack = Image("Resume button",null,Button);
            primaryEdge = Image("Resume upper light",null,new Color32(255,222,161,255));
            resumeArrow = Label("›",34,Ink,true,TextAnchor.MiddleCenter);
            resume = Label(L10n.T("Resume shift", "Sambung syif"),25,Ink,true);
            primaryKey = Image("Resume keycap",null,new Color32(54,44,29,255));
            resumeKey = Label("ESC / P",12,Paper,true,TextAnchor.MiddleCenter);

            soundFrame=Image("Sound edge",null,CardRim); soundBack=Image("Sound button",null,Card);
            soundKey=Image("Sound keycap",null,Slate);
            shortcutV=Label("V",15,Paper,true,TextAnchor.MiddleCenter);
            sound=Label(L10n.T("Sound", "Bunyi"),16,Paper,true);
            soundState=Label("",11,Teal,true);
            motionFrame=Image("Motion edge",null,CardRim); motionBack=Image("Motion button",null,Card);
            motionKey=Image("Motion keycap",null,Slate);
            shortcutH=Label("H",15,Paper,true,TextAnchor.MiddleCenter);
            motion=Label(L10n.T("Reduced motion", "Kurangkan gerakan"),16,Paper,true);
            motionState=Label("",11,Teal,true);

            practiceBack=Image("Practice restart button",null,Card);
            practiceEdge=Image("Practice mark",null,Brass);
            practiceLabel=Label(L10n.T("Leave practice", "Tamatkan latihan"),16,Paper,true);
            practiceKey=Label(L10n.T("R  /  FULL RESET", "R  /  MULA SEMULA"),11,Brass,true,TextAnchor.MiddleRight);
            lowerLine=Image("Footer divider",null,Rail);
            footer=Label("",13,Quiet,false);
            host.SetActive(false);
        }

        RawImage Image(string name, Texture tex, Color tint)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
            go.transform.SetParent(plane,false);
            var r=go.GetComponent<RawImage>();r.color=tint;r.texture=tex?tex:Texture2D.whiteTexture;
            r.raycastTarget=false;
            return r;
        }

        Text Label(string value, int size, Color tint, bool bold, TextAnchor align=TextAnchor.MiddleLeft)
        {
            var go=new GameObject("Pause | "+value,typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));
            go.transform.SetParent(plane,false);
            var t=go.GetComponent<Text>();
            t.font=font;t.text=value;t.fontSize=size;t.color=tint;
            t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;t.alignment=align;
            t.supportRichText=false;t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
            return t;
        }

        static void At(Graphic ui, Rect r)
        {
            var t=ui.rectTransform;
            t.anchorMin=t.anchorMax=t.pivot=new Vector2(0,1);
            t.sizeDelta=r.size;
            t.anchoredPosition=new Vector2(r.x,-r.y);
        }
        static void At(Graphic ui,float x,float y,float w,float h)=>At(ui,new Rect(x,y,w,h));
        static void Line(Text t,string value)
        {
            if(t.text!=value)t.text=value;
        }
        static void State(Text t,bool on)
        {
            Line(t,on?L10n.T("ON", "HIDUP"):L10n.T("OFF", "MATI"));
            t.color=on?Teal:Quiet;
        }

        internal void Resize(int w,int h,bool practice)
        {
            if(width==w&&height==h&&isPractice==practice&&Mathf.Abs(fov-eye.fieldOfView)<.001f&&
                Mathf.Abs(near-eye.nearClipPlane)<.0001f)return;
            width=w;height=h;isPractice=practice;fov=eye.fieldOfView;near=eye.nearClipPlane;
            page=new Layout(w,h,practice);
            var p=page;
            plane.sizeDelta=new Vector2(p.Width,p.Height);
            // Keep this functional menu in front of close lockers and film
            // scenery: the plane sits a few millimetres past the real near clip.
            float depth=near+NearReserve;
            plane.localPosition=Vector3.forward*depth;
            plane.localScale=Vector3.one*(2f*depth*Mathf.Tan(fov*.5f*Mathf.Deg2Rad)/Mathf.Max(1f,p.Height));
            At(vignette,-1,-1,p.Width+2,p.Height+2);
            var b=p.Plate;float x=b.x,y=b.y,ww=b.width;
            At(shadow,x+8,y+10,ww+3,b.height+4);
            At(frame,b);
            At(plate,x+1,y+1,ww-2,b.height-2);
            At(top,x+1,y+1,ww-2,2);
            At(bar,x+25,y+42,ww-50,1);
            for(int i=0;i<grooves.Length;i++)At(grooves[i],x+ww-107,y+71+6*i,76,1);
            for(int i=0;i<4;i++)
            {
                float xx=i%2==0?x+8:b.xMax-13,yy=i<2?y+12:b.yMax-14;
                At(screws[i],xx,yy,5,5);At(screws[i+4],xx+1,yy+2,3,1);
            }
            At(marker,x+26,y+23,5,5);
            At(masthead,x+41,y+13,204,25);
            At(station,b.xMax-183,y+13,158,25);
            At(brand,p.Word);
            At(pausedLabel,p.Word);
            At(status,b.xMax-152,y+87,120,22);
            At(context,x+26,y+116,ww-52,24);
            At(splitter,x+25,y+142,ww-50,1);

            var a=p.Objective;
            At(objectiveBack,a);
            At(objectiveEdge,a.x,a.y,3,a.height);
            At(objectiveLabel,a.x+15,a.y+7,a.width-130,23);
            At(step,a.xMax-112,a.y+7,97,23);
            At(objectiveText,a.x+15,a.y+28,a.width-30,31);
            float segment=(a.width-30f-18f)/7f;
            for(int i=0;i<7;i++)At(chapter[i],a.x+15+i*(segment+3f),a.yMax-12,segment,2f);

            a=p.Resume;
            At(primaryBack,a);At(primaryEdge,a.x,a.y,a.width,1);
            At(resumeArrow,a.x+12,a.y-2,26,a.height);
            At(resume,a.x+43,a.y,a.width-161,a.height);
            At(primaryKey,a.xMax-87,a.y+16,70,25);
            At(resumeKey,a.xMax-87,a.y+16,70,25);
            Choice(p.Sound,soundFrame,soundBack,soundKey,shortcutV,sound,soundState);
            Choice(p.Motion,motionFrame,motionBack,motionKey,shortcutH,motion,motionState);

            a=p.Leave;
            At(practiceBack,a);At(practiceEdge,a.x,a.y,2,a.height);
            At(practiceLabel,a.x+13,a.y,201,a.height);
            At(practiceKey,a.xMax-146,a.y,133,a.height);
            practiceBack.enabled=practiceEdge.enabled=practiceLabel.enabled=practiceKey.enabled=practice;
            At(lowerLine,x+25,b.yMax-48,ww-50,1);
            At(footer,x+25,b.yMax-40,ww-50,25);
        }

        static void Choice(Rect a,RawImage rim,RawImage back,RawImage key,Text letter,Text label,Text state)
        {
            At(rim,a);At(back,a.x+1,a.y+1,a.width-2,a.height-2);
            At(key,a.x+12,a.y+14,27,27);At(letter,a.x+12,a.y+14,27,27);
            At(label,a.x+50,a.y+6,a.width-58,24);
            At(state,a.x+50,a.y+30,a.width-58,18);
        }

        internal void Present(int w,int h,Vector3 pointer,bool muted,bool reduced,bool practice,
                              int job,string objective,string location,bool inFilm,bool hidden,bool dock,bool open)
        {
            if(!host.activeSelf)host.SetActive(true);
            Resize(w,h,practice);
            Action hover=page.Hit(pointer,h);
            primaryBack.color=hover==Action.Resume?ButtonHover:Button;
            soundBack.color=hover==Action.Sound?CardHover:Card;
            motionBack.color=hover==Action.Motion?CardHover:Card;
            practiceBack.color=hover==Action.LeavePractice?CardHover:Card;
            Line(objectiveText,objective);
            Line(context,inFilm?L10n.T("SCENE ON HOLD   /   ", "BABAK DIJEDA   /   ")+location:practice?L10n.T("DISPATCH PRACTICE   /   ", "LATIHAN DISPATCH   /   ")+location:location);
            Line(status,inFilm?L10n.T("PLAYBACK HELD", "BABAK DIJEDA"):L10n.T("SHIFT HELD", "SYIF DIJEDA"));
            Line(resume,inFilm?L10n.T("Resume scene", "Sambung babak"):L10n.T("Resume shift", "Sambung syif"));
            job=Mathf.Clamp(job,0,6);
            Line(step,$"{job+1:00} / 07");
            for(int i=0;i<chapter.Length;i++)chapter[i].color=i==job?Teal:i<job?Brass:Rail;
            State(soundState,!muted);State(motionState,reduced);
            Line(footer,inFilm?L10n.T("SPACE   Skip after resuming", "SPACE   Langkau selepas sambung"):hidden?L10n.T("IN GAME   /   E   Leave locker", "KAWALAN   /   E   Keluar dari loker"):
                dock&&!open?L10n.T("IN GAME   /   Hold E to crank     Release to move", "KAWALAN   /   Tahan E untuk memutar. Lepaskan untuk bergerak."):
                L10n.T("IN GAME   /   WASD   Move     E   Use     F   Torch     M   Map", "KAWALAN   /   WASD   Gerak     E   Guna     F   Lampu suluh     M   Peta"));
        }

        internal void Hide() { if(host)host.SetActive(false); }

        static Texture2D Shade()
        {
            const int w=112,h=64;
            var p=new Color32[w*h];
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                float u=x/(w-1f),v=y/(h-1f);
                float weight=.18f+.26f*(1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.21f,.76f,u)))+
                    .17f*Mathf.Pow(Mathf.Abs(v-.51f)*1.97f,2f);
                p[y*w+x]=new Color32(0,0,0,(byte)Mathf.RoundToInt(weight*255f));
            }
            return Texture("Pause viewport shade",w,h,p);
        }

        static Texture2D Metal()
        {
            const int w=240,h=180;
            var p=new Color32[w*h];
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                int grain=(int)(Noise(x,y)%7)-3;
                float cap=Mathf.InverseLerp(.55f,1f,y/(h-1f));
                float line=y%9==0?-1.5f:0f;
                float amber=1f-x/(float)w;
                p[y*w+x]=new Color32((byte)Mathf.RoundToInt(18+7*cap+2*amber+grain+line),
                    (byte)Mathf.RoundToInt(23+3*cap+grain+line),(byte)Mathf.RoundToInt(21+2*cap+grain+line),255);
            }
            return Texture("Dark brushed brass with enamel",w,h,p);
        }

        static uint Noise(int x,int y)
        {
            unchecked
            {
                uint n=(uint)(x*374761393+y*668265263+1013904223);
                n=(n^(n>>13))*1274126177u;
                return n^(n>>16);
            }
        }

        // Deliberately original machine-cut block outlines, in a 62×80 cell.
        static readonly int[][] Cuts =
        {
            new[]{0,0,46,0,59,13,59,40,47,52,15,52,15,80,0,80},
            new[]{18,0,43,0,62,80,46,80,40,57,21,57,15,80,0,80},
            new[]{0,0,15,0,15,60,21,66,41,66,46,60,46,0,61,0,61,66,47,80,14,80,0,66},
            new[]{13,0,57,0,57,14,20,14,15,20,15,30,20,35,47,35,60,47,60,66,46,80,1,80,1,66,40,66,45,61,45,54,40,49,13,49,0,37,0,13},
            new[]{0,0,58,0,58,14,15,14,15,33,50,33,50,47,15,47,15,66,60,66,60,80,0,80},
            new[]{0,0,44,0,61,15,61,65,44,80,0,80},
            // Original J, cut at the same stem width and angles as PAUSED.
            new[]{17,0,61,0,61,65,46,80,13,80,0,67,0,49,15,49,15,60,21,66,39,66,46,59,46,14,17,14}
        };
        static readonly int[][] Holes =
        {
            new[]{15,14,39,14,44,20,44,32,39,38,15,38},
            new[]{30,16,39,43,22,43}, null,null,null,
            new[]{15,14,38,14,46,22,46,58,38,66,15,66}, null
        };

        static bool Inside(int[] outline,float x,float y)
        {
            if(outline==null)return false;
            bool inside=false;
            for(int i=0,j=outline.Length-2;i<outline.Length;j=i,i+=2)
            {
                float ay=outline[i+1],by=outline[j+1];
                if((ay>y)!=(by>y)&&x<(outline[j]-outline[i])*(y-ay)/(by-ay)+outline[i])inside=!inside;
            }
            return inside;
        }

        static Texture2D Wordmark()
        {
            const int h=132;
            int[] word = L10n.BM ? new[]{6,4,5,1} : new[]{0,1,2,3,4,5};
            int w=L10n.BM ? 403 : 604;
            var p=new Color32[w*h];
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                float a=x*(word.Length*71f)/w-3f,b=(h-1-y)*94f/h-7f;
                int n=Mathf.FloorToInt(a/71f);
                if(n<0||n>=word.Length||b<-.7f||b>81f)continue;
                float u=a-n*71f;
                int count=0;
                for(int sy=0;sy<2;sy++)
                for(int sx=0;sx<2;sx++)
                {
                    float fx=u+.36f*sx,fy=b+.36f*sy;
                    if(Inside(Cuts[word[n]],fx,fy)&&!Inside(Holes[word[n]],fx,fy))count++;
                }
                if(count==0)continue;
                int grain=(int)(Noise(x,y)%13)-6;
                float patina=13*Mathf.Clamp01(b/80);
                float scratch=(y+3*x)%97==0?10f:0f;
                p[y*w+x]=new Color32((byte)Mathf.RoundToInt(244-patina+grain-scratch),
                    (byte)Mathf.RoundToInt(235-patina+grain-scratch),(byte)Mathf.RoundToInt(207-patina+grain-scratch),
                    (byte)(count*255/4));
            }
            return Texture(L10n.T("Original cut-metal PAUSED", "JEDA"),w,h,p);
        }

        static Texture2D Texture(string name,int w,int h,Color32[] pixels)
        {
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false,true){name=name};
            t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;
            t.SetPixels32(pixels);t.Apply(false,true);
            return t;
        }

        public void Dispose()
        {
            Hide();
            if(host)Object.Destroy(host);
            if(shade)Object.Destroy(shade);
            if(metal)Object.Destroy(metal);
            if(lettering)Object.Destroy(lettering);
        }
    }
}

