using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace LastShutter.EditorTools
{
    public static class TitleSmoke
    {
        const string Token="LastShutter.TitleSmoke.Deadline";
        const string Quiet="LastShutter.AudioMuted", Comfort="LastShutter.ReducedMotion";
        const BindingFlags Members=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
        static IEnumerator<int> check;
        static int frame;
        static string problem;
        static void Need(bool value,string message) { if(!value)throw new InvalidOperationException(message); }
        static object Get(object o,string n) => (o.GetType().GetField(n,Members) ??
            throw new MissingFieldException(o.GetType().Name,n)).GetValue(o);
        static object Property(object o,string n) => (o.GetType().GetProperty(n,Members) ??
            throw new MissingMemberException(o.GetType().Name,n)).GetValue(o);
        static object Call(object o,string name,params object[] args) => (o.GetType().GetMethod(name,Members) ??
            throw new MissingMethodException(o.GetType().Name,name)).Invoke(o,args);
        static string Stage(SliceDemo d) => Get(d,"stage").ToString();

        public static void Run()
        {
            Need(Application.isBatchMode && SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null,
                "Title QA needs real batch graphics.");
            PharmacySetup.Prepare();
            SessionState.SetFloat(Token,(float)EditorApplication.timeSinceStartup+120f);
            Resume();
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Resume()
        {
            if(!Application.isBatchMode || SessionState.GetFloat(Token,0)<=0)return;
            Application.logMessageReceived-=CheckLog; Application.logMessageReceived+=CheckLog;
            EditorApplication.update-=Tick; EditorApplication.update+=Tick;
        }

        static void CheckLog(string message,string stack,LogType type)
        {
            if(type==LogType.Exception && Application.unityVersion=="6000.7.0f1" &&
               message.StartsWith("ArgumentOutOfRangeException:",StringComparison.Ordinal) &&
               stack.Contains("UnityEditor.Search.SearchDatabase") &&
               stack.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup") &&
               !stack.Contains("LastShutter."))return;
            if(problem==null && (type==LogType.Error || type==LogType.Exception || type==LogType.Assert))problem=message;
        }

        static void Tick()
        {
            try
            {
                Need(EditorApplication.timeSinceStartup<SessionState.GetFloat(Token,0),"Title QA exceeded deadline.");
                if(!Application.isPlaying || Time.frameCount<6 || frame==Time.frameCount)return;
                frame=Time.frameCount;
                Need(problem==null,problem);
                if(check==null)check=RunLive().GetEnumerator();
                if(check.MoveNext())return;
                Need(problem==null,problem);
                Debug.Log("TITLE_SMOKE PASS: camera layer at three sizes, single target, both begin controls and persisted preferences.");
                Finish(0);
            }
            catch(Exception ex)
            {
                Debug.LogError("TITLE_SMOKE FAIL: "+ex);
                Finish(1);
            }
        }
        static void Finish(int code)
        {
            SessionState.SetFloat(Token,0);
            Application.logMessageReceived-=CheckLog;
            EditorApplication.update-=Tick;
            EditorApplication.Exit(code);
        }

        static IEnumerable<int> RunLive()
        {
            var demo=Object.FindAnyObjectByType<SliceDemo>();
            var menu=Get(demo,"title");
            var eye=Camera.main;
            var ghost=(GhostPursuit)Get(demo,"ghost");
            Need(demo && eye && menu!=null && Stage(demo)=="Title" &&
                 (bool)Property(menu,"HasOriginalArt") && (bool)Property(menu,"Visible") &&
                 !demo.RevealSeen && !demo.ChaseSeen && !demo.Filming &&
                 Mathf.Abs(eye.fieldOfView-66)<.02f && Mathf.Abs(eye.farClipPlane-110)<.02f,
                 "Game did not load the original title asset on the unchanged live camera.");
            foreach(var rr in ghost.GetComponentsInChildren<MeshRenderer>(true))
                Need(!rr.enabled,"Shopper appeared behind the title.");
            var host=(GameObject)Get(menu,"host");
            var overlay=host.GetComponent<Canvas>();
            Need(overlay && overlay.worldCamera==eye && !host.GetComponentInChildren<Camera>() &&
                !host.GetComponentInChildren<AudioListener>() &&
                ((string)Property(menu,"WarningText")).Contains("sudden scares"),
                "Scare warning missing or extra render/audio camera.");
            Need((string)Property(menu,"CreatorText")=="Made by Risterz" &&
                 (string)Property(menu,"OwnerText")=="GAME OWNER","Missing exact maker/owner credit.");
            string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../QA"));
            Directory.CreateDirectory(dir);
            foreach(var d in new[]{new Vector2Int(1440,810),new Vector2Int(1280,800),new Vector2Int(860,960)})
            {
                int w=d.x,h=d.y;
                Call(menu,"Resize",w,h);
                Rect c=(Rect)Property(menu,"PrimaryPixels");
                Rect credit=(Rect)Property(menu,"CreditPixels");
                var author=(Text)Get(menu,"maker"); var owner=(Text)Get(menu,"owner");
                Need(credit.xMin>=20&&credit.xMax<w-20&&credit.yMin>c.yMax+8&&
                     credit.yMax<(float)Property(menu,"FooterPixels")-7&&
                     author.preferredWidth<author.rectTransform.rect.width&&owner.preferredWidth<owner.rectTransform.rect.width,
                     "The maker or owner credit clips or intrudes on the title controls at "+d);
                var y=h-c.center.y;
                Need(c.xMin>=20 && c.xMax<w-20 && c.yMin>145 && c.yMax<h-155 &&
                     c.height>=55 && c.width>270,"CTA missing or outside safe layout: "+c);
                Need(!Accept(demo,false,true,new Vector3(2,2),w,h) &&
                     !Accept(demo,false,true,new Vector3(c.xMin-6,y),w,h) &&
                     !Accept(demo,false,false,new Vector3(c.center.x,y),w,h) &&
                     !Accept(demo,false,true,new Vector3(credit.center.x,h-credit.center.y),w,h) &&
                     Stage(demo)=="Title","Non-primary click or hover started the game.");
                string name=w==1440?"Unity-Title-Risterz.png":w==1280?"Unity-Title-Risterz-16x10.png":"Unity-Title-Risterz-Narrow.png";
                Render(eye,menu,host,d,c,Path.Combine(dir,name));
                yield return 0;
            }
            bool q0=PlayerPrefs.HasKey(Quiet),h0=PlayerPrefs.HasKey(Comfort);
            // Use the real preference keys; restore both the values and
            // their previous absent/present state before yielding a frame.
            int originalQuiet=PlayerPrefs.GetInt(Quiet,0),originalComfort=PlayerPrefs.GetInt(Comfort,0);
            bool muted=(bool)Get(demo,"muted"),reduce=(bool)Property(Get(demo,"hud"),"ReducedMotion");
            try
            {
                Call(demo,"ToggleSoundPreference");
                Call(demo,"ToggleMotionPreference");
                Call(menu,"Update",1440,810,Vector3.zero,!muted,!reduce);
                Need((bool)Get(demo,"muted")!=muted && (bool)Property(Get(demo,"hud"),"ReducedMotion")!=reduce &&
                     PlayerPrefs.GetInt(Quiet,-1)==(muted?0:1) &&
                     PlayerPrefs.GetInt(Comfort,-1)==(reduce?0:1) &&
                     (string)Property(menu,"SoundText")==(!muted?"SOUND OFF":"SOUND ON") &&
                     (string)Property(menu,"MotionText")==(!reduce?"REDUCED MOTION ON":"REDUCED MOTION OFF"),
                     "Settings shortcuts failed to update stored settings and the live labels.");
            }
            finally
            {
                if(q0)PlayerPrefs.SetInt(Quiet,originalQuiet);else PlayerPrefs.DeleteKey(Quiet);
                if(h0)PlayerPrefs.SetInt(Comfort,originalComfort);else PlayerPrefs.DeleteKey(Comfort);
                PlayerPrefs.Save();
                Call(demo,"SetMuted",muted);
                Call(demo,"SetComfort",reduce);
            }
            Need(Stage(demo)=="Title","Changing preferences started the game.");
            Call(menu,"Resize",860,960);
            Rect center=(Rect)Property(menu,"PrimaryPixels");
            Need(Accept(demo,false,true,new Vector3(center.center.x,960-center.center.y),860,960),
                 "Only primary click did not reach normal BeginRun.");
            Started(demo,menu);
            var old=demo;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            while(!demo || demo==old){yield return 0;demo=Object.FindAnyObjectByType<SliceDemo>();}
            yield return 0;
            menu=Get(demo,"title");
            Need(demo && Stage(demo)=="Title" && menu!=null && (bool)Property(menu,"Visible") &&
                 (bool)Get(demo,"muted")==muted && (bool)Property(Get(demo,"hud"),"ReducedMotion")==reduce,
                 "Fresh loading title did not restore saved settings.");
            Need(Accept(demo,true,false,Vector3.zero,1280,800),
                "Return/Keypad Enter action did not reach normal BeginRun.");
            Started(demo,menu);
            Call(demo,"SetMap",true);
            Need((bool)Get(demo,"mapOpen"),"Gameplay map no longer works after beginning.");
            Call(demo,"SetMap",false);
            Debug.Log("TITLE_CONTROLS PASS: narrow primary click, Return action, one shot, live map, both preference toggles restored.");
            // The current game uses an independent security pause layer.
            Call(demo,"Pause",true);
            var pause=Get(demo,"pauseScreen");
            Need(pause!=null&&(bool)Property(pause,"Visible")&&
                 (string)Property(pause,"ObjectiveText")=="Take the west escalator up"&&
                 ((SlicePlayer)Get(demo,"player")).Paused&&((GhostPursuit)Get(demo,"ghost")).Paused,
                 "The current security pause or its live objective regressed after Begin Shift.");
            Need((bool)Call(demo,"PauseInput",true,false,false,Vector3.zero,1440,810)&&
                 !(bool)Property(pause,"Visible")&&!((SlicePlayer)Get(demo,"player")).Paused,
                 "Resume did not restore gameplay after the title credit.");
            Debug.Log("RISTERZ_PAUSE PASS: current security pause, live objective and Resume unchanged.");
        }

        static bool Accept(SliceDemo d,bool key,bool click,Vector3 pos,int w,int h) =>
            (bool)Call(d,"TitleInput",key,click,pos,w,h);

        static void Started(SliceDemo d,object menu)
        {
            Need(Stage(d)=="Pass" && Get(d,"title")==null && !(bool)Property(menu,"Visible") &&
                 !((SlicePlayer)Get(d,"player")).Paused && !(bool)Get(d,"mapOpen") &&
                 (bool)Property(Get(d,"opening"),"Active") && !d.ChaseSeen && !d.RevealSeen &&
                 !Accept(d,true,true,Vector3.zero,1440,810),
                 "Title input changed opening progression or reached the game twice.");
        }

        static void Render(Camera cam,object menu,GameObject overlay,Vector2Int size,Rect click,string output)
        {
            RenderTexture old=cam.targetTexture,active=RenderTexture.active;
            float aspect=cam.aspect;
            var target=RenderTexture.GetTemporary(size.x,size.y,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            Texture2D ui=null;
            try
            {
                cam.aspect=(float)size.x/size.y;
                Call(menu,"Resize",size.x,size.y);
                Canvas.ForceUpdateCanvases();
                var rq=new RenderPipeline.StandardRequest {destination=target};
                Need(RenderPipeline.SupportsRenderRequest(cam,rq),"Game renderer cannot provide title proof.");
                RenderPipeline.SubmitRenderRequest(cam,rq);
                RenderTexture.active=target;
                ui=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);
                ui.ReadPixels(new Rect(0,0,size.x,size.y),0,0);
                ui.Apply(false,false);
                // Pixel proof that the current camera actually painted this
                // Canvas, and not merely a non-empty view of the 3D hall.
                int warm=0,white=0,creatorInk=0,ownerInk=0;
                var creatorBox=(Rect)Property(menu,"MakerPixels");
                var ownerBox=(Rect)Property(menu,"OwnerPixels");
                var pixels=ui.GetPixels32();
                for(int y=0;y<size.y;y+=2)
                for(int x=0;x<size.x;x+=2)
                {
                    var p=pixels[(size.y-1-y)*size.x+x];
                    var point=new Vector2(x,y);
                    if(click.Contains(point) && p.r>120 && p.g>89 && p.r>p.b+28)warm++;
                    if(creatorBox.Contains(point)&&p.r>160&&p.g>150&&p.b>117&&p.r-p.g<28)creatorInk++;
                    if(ownerBox.Contains(point)&&p.r>136&&p.g>95&&p.r-p.b>34)ownerInk++;
                    if(x>size.x*.035f && x<size.x*.61f && y>size.y*.13f && y<click.yMin &&
                        p.r>140 && p.g>130 && p.b>112 && Mathf.Abs(p.r-p.g)<34)white++;
                }
                Need(warm>1900 && white>3400 && overlay.activeInHierarchy,
                     $"Missing native menu layer/glyphs ({warm}/{white} samples) at {size.x}x{size.y}.");
                Need(creatorInk>100&&ownerInk>28,
                     $"The real title renderer did not paint both credits at {size}: {creatorInk}/{ownerInk}.");
                File.WriteAllBytes(output,ui.EncodeToPNG());
                Debug.Log($"RISTERZ_FRAME PASS {size.x}x{size.y}: exact label and byline, {ownerInk}/{creatorInk} native ink samples.");
                Debug.Log($"TITLE_FRAME PASS {size.x}x{size.y}: {warm} action / {white} wordmark samples, {Path.GetFileName(output)}");
            }
            finally
            {
                if(ui)Object.DestroyImmediate(ui);
                cam.aspect=aspect;cam.targetTexture=old;
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(target);
            }
        }
    }
}

