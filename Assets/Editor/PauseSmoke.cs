using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace LastShutter.EditorTools
{
    public static class PauseSmoke
    {
        const string Key="LastShutter.PauseSmoke.Deadline";
        const string Sound="LastShutter.AudioMuted", Motion="LastShutter.ReducedMotion";
        const BindingFlags Members=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
        static IEnumerator<int> check;
        static int frame;
        static string failure;
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static object Field(object o,string n)=>(o.GetType().GetField(n,Members)??throw new MissingFieldException(n)).GetValue(o);
        static object Prop(object o,string n)=>(o.GetType().GetProperty(n,Members)??throw new MissingMemberException(n)).GetValue(o);
        static object Call(object o,string n,params object[] args)=>(o.GetType().GetMethod(n,Members)??throw new MissingMethodException(n)).Invoke(o,args);
        static string Stage(SliceDemo d)=>Field(d,"stage").ToString();
        static bool Paused(SliceDemo d)=>(bool)Field(d,"paused");
        static bool Shortcut(SliceDemo d,bool key,bool alternate)=>(bool)Call(d,"PauseShortcut",key,alternate);
        static bool Act(SliceDemo d,bool enter,bool click,bool restart,Vector3 pointer,int w,int h)=>
            (bool)Call(d,"PauseInput",enter,click,restart,pointer,w,h);
        static Vector3 Point(Rect button,int h)=>new Vector3(button.center.x,h-button.center.y,0);
        static void View(SliceDemo d,int w,int h,Vector3 cursor)=>Call(d,"UpdatePauseView",w,h,cursor);
        static bool Modal(object p)=>(bool)Prop(p,"Visible");
        static string Objective(object p)=>(string)Prop(p,"ObjectiveText");

        public static void Run()
        {
            Need(Application.isBatchMode&&SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null,"Use real Unity batch graphics; no -nographics or -quit.");
            PharmacySetup.Prepare();
            SessionState.SetFloat(Key,(float)EditorApplication.timeSinceStartup+145f);
            Resume();
            EditorApplication.EnterPlaymode();
        }
        [InitializeOnLoadMethod]
        static void Resume()
        {
            if(!Application.isBatchMode||SessionState.GetFloat(Key,0)<=0)return;
            Application.logMessageReceived-=Observe;Application.logMessageReceived+=Observe;
            EditorApplication.update-=Tick;EditorApplication.update+=Tick;
        }
        static void Observe(string message,string stack,LogType type)
        {
            if(type==LogType.Exception&&Application.unityVersion=="6000.7.0f1"&&
               message.StartsWith("ArgumentOutOfRangeException:",StringComparison.Ordinal)&&
               stack.Contains("UnityEditor.Search.SearchDatabase")&&stack.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup")&&
               !stack.Contains("LastShutter."))return;
            if(failure==null&&(type==LogType.Error||type==LogType.Assert||type==LogType.Exception))failure=message;
        }
        static void Finish(int status)
        {
            SessionState.SetFloat(Key,0);
            Application.logMessageReceived-=Observe;EditorApplication.update-=Tick;
            EditorApplication.Exit(status);
        }
        static void Tick()
        {
            try
            {
                Need(EditorApplication.timeSinceStartup<SessionState.GetFloat(Key,0),"Pause regression timed out.");
                if(!Application.isPlaying||Time.frameCount<12||Time.frameCount==frame||Time.unscaledTime<.26f)return;
                frame=Time.frameCount;
                Need(failure==null,failure);
                if(check==null)check=Check().GetEnumerator();
                if(check.MoveNext())return;
                Need(failure==null,failure);
                Debug.Log("PAUSE_SMOKE PASS: live camera/responsive UX, real pause/input path, shift timer, map, preferences, objectives, cinema, practice, preserved title.");
                Finish(0);
            }
            catch(Exception e){Debug.LogError("PAUSE_SMOKE FAIL: "+e);Finish(1);}
        }

        static void Use(SliceDemo d,SlicePlayer hero,Vector3 feet,string label,string state)
        {
            hero.Travel(feet);
            Physics.SyncTransforms();
            object item=Call(d,"Nearby");
            Need(item.ToString()==label,$"Expected existing E prompt {label} at {feet}, got {item}.");
            Call(d,"Interact",item);
            Need(Stage(d)==state,"Unexpected quest progression after "+label+".");
        }

        static IEnumerable<int> Check()
        {
            var d=Object.FindAnyObjectByType<SliceDemo>();
            Need(d&&Stage(d)=="Title"&&!d.Practice&&Field(d,"pauseScreen")==null,"Start title or lazy pause initialization changed.");
            var title=Field(d,"title");
            Need(title!=null&&(bool)Prop(title,"HasOriginalArt")&&Modal(title)&&
                ((string)Prop(title,"WarningText")).Contains("sudden scares"),"Original title screen/content warning changed.");
            var cam=Camera.main;
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../QA"));
            Need(cam&&Mathf.Abs(cam.fieldOfView-66)<.01f&&Mathf.Abs(cam.farClipPlane-110)<.01f,"Wrong gameplay camera.");
            Directory.CreateDirectory(folder);
            Need((bool)Call(d,"TitleInput",true,false,Vector3.zero,1440,810),"Normal title Return did not begin the shift.");
            Need(Stage(d)=="Pass"&&!Modal(title)&&!Paused(d),"Normal Begin Shift changed.");
            var hero=(SlicePlayer)Field(d,"player");
            var ghost=(GhostPursuit)Field(d,"ghost");
            var opening=Field(d,"opening");
            hero.Travel(new Vector3(-.25f,0f,-6.35f));
            hero.transform.rotation=Quaternion.Euler(0,-16f,0);
            cam.transform.localRotation=Quaternion.Euler(-2f,0,0);
            Need(Shortcut(d,true,false)&&Paused(d)&&hero.Paused&&ghost.Paused,"Escape did not freeze both movement and pursuit.");
            var m=Field(d,"pauseScreen");
            var host=(GameObject)Field(m,"host");
            var canvas=host.GetComponent<Canvas>();
            Need(Modal(m)&&canvas&&canvas.worldCamera==cam&&!(bool)Field(d,"mapOpen")&&
                !host.GetComponentInChildren<Camera>()&&!host.GetComponentInChildren<AudioListener>()&&
                !host.GetComponentInChildren<Collider>(),"Unexpected camera, input, or physics side effects.");
            Need(Objective(m)=="Take the west escalator up"&&(string)Prop(m,"StageText")=="01 / 07","Opening objective is stale.");
            float elapsed=(float)Field(d,"elapsed"),clock=(float)Prop(opening,"Seconds");
            Vector3 body=hero.transform.position, stalk=ghost.transform.position;
            Quaternion facing=cam.transform.rotation;
            double time=Time.unscaledTimeAsDouble;
            do{yield return 0;}while(Time.unscaledTimeAsDouble-time<.17);
            Need(Paused(d)&&elapsed==(float)Field(d,"elapsed")&&clock==(float)Prop(opening,"Seconds")&&
                 hero.transform.position==body&&ghost.transform.position==stalk&&cam.transform.rotation==facing,
                 "Pause did not hold the opening clock, feet, pursuer and real camera.");
            Call(d,"SetMap",true);
            Need(!(bool)Field(d,"mapOpen")&&Modal(m),"Map opened over an already-paused screen.");
            Debug.Log("PAUSE_FREEZE PASS: held real opening clock, player, ghost, camera and input.");

            foreach(var a in new[]{new Vector2Int(1440,810),new Vector2Int(1280,800),new Vector2Int(860,960),new Vector2Int(1920,720)})
            {
                int w=a.x,h=a.y;
                View(d,w,h,Vector3.zero);
                var panel=(Rect)Prop(m,"BoardPixels");
                var resume=(Rect)Prop(m,"ResumePixels");
                var sound=(Rect)Prop(m,"SoundPixels");
                var motion=(Rect)Prop(m,"MotionPixels");
                Need(panel.xMin>=22&&panel.xMax<w-22&&panel.yMin>=28&&panel.yMax<h-28&&
                     resume.width>=260&&resume.height>=43&&sound.width>117&&motion.width>117&&
                     !resume.Overlaps(sound)&&!resume.Overlaps(motion)&&!sound.Overlaps(motion)&&
                     (Rect)Prop(m,"LeavePixels")==Rect.zero,"Play controls clipped or overlap at "+a);
                Need(!Act(d,false,true,false,new Vector3(w-4,4),w,h)&&
                     !Act(d,false,false,false,Point(resume,h),w,h)&&
                     !Act(d,false,true,false,new Vector3(resume.xMin-3,h-resume.center.y),w,h)&&Paused(d),
                     "Backdrop click or hover resumed the game at "+a);
                Render(d,cam,m,a,Path.Combine(folder,
                    w==1440?"Unity-Pause-Security.png":w==1280?"Unity-Pause-16x10.png":w==860?"Unity-Pause-Narrow.png":"Unity-Pause-Wide.png"));
                yield return 0;
            }
            const int W=1440,H=810;
            View(d,W,H,Vector3.zero);
            bool oldMute=(bool)Field(d,"muted"), oldMotion=(bool)Prop(Field(d,"hud"),"ReducedMotion");
            bool hadMute=PlayerPrefs.HasKey(Sound),hadMotion=PlayerPrefs.HasKey(Motion);
            int muteValue=PlayerPrefs.GetInt(Sound),motionValue=PlayerPrefs.GetInt(Motion);
            try
            {
                Need(Act(d,false,true,false,Point((Rect)Prop(m,"SoundPixels"),H),W,H)&&
                     Act(d,false,true,false,Point((Rect)Prop(m,"MotionPixels"),H),W,H),"No click binding for Sound or Reduced motion.");
                View(d,W,H,Vector3.zero);
                Need(Paused(d)&&(bool)Field(d,"muted")!=oldMute&&(bool)Prop(Field(d,"hud"),"ReducedMotion")!=oldMotion&&
                     PlayerPrefs.GetInt(Sound,-1)==(oldMute?0:1)&&PlayerPrefs.GetInt(Motion,-1)==(oldMotion?0:1)&&
                     (string)Prop(m,"SoundText")==(oldMute?"ON":"OFF")&&(string)Prop(m,"MotionText")==(oldMotion?"OFF":"ON"),
                     "Live toggles did not persist the real preference or update their labels.");
                Call(d,"ToggleSoundPreference");Call(d,"ToggleMotionPreference");
                View(d,W,H,Vector3.zero);
                Need((bool)Field(d,"muted")==oldMute&&(bool)Prop(Field(d,"hud"),"ReducedMotion")==oldMotion,
                     "Existing V/H action path diverged from the buttons.");
            }
            finally
            {
                if(hadMute)PlayerPrefs.SetInt(Sound,muteValue);else PlayerPrefs.DeleteKey(Sound);
                if(hadMotion)PlayerPrefs.SetInt(Motion,motionValue);else PlayerPrefs.DeleteKey(Motion);
                PlayerPrefs.Save();
                Call(d,"SetMuted",oldMute);Call(d,"SetComfort",oldMotion);
            }
            Need(Act(d,false,true,false,Point((Rect)Prop(m,"ResumePixels"),H),W,H)&&
                 !Paused(d)&&!Modal(m)&&!hero.Paused&&!ghost.Paused,"Real Resume click did not restore simulation and hide the board.");
            yield return 0;
            Need((float)Field(d,"elapsed")>elapsed,"Gameplay timer did not continue after resume.");
            Call(d,"SetMap",true);
            Need((bool)Field(d,"mapOpen")&&hero.Paused&&!Modal(m),"Original map no longer opens without the pause screen.");
            Call(d,"Pause",true);
            Need(Paused(d)&&!(bool)Field(d,"mapOpen")&&Modal(m),"Pause did not take over the map.");
            Need(Shortcut(d,false,true)&&!Paused(d)&&!Modal(m)&&!hero.Paused&&!ghost.Paused,
                 "P did not resume and restore control.");
            Debug.Log("PAUSE_CONTROLS PASS: Escape/P, Resume hit target, background rejection, map exclusivity, V/H and stored settings.");

            var goal=new Vector3(-3f,4f,34.75f);
            Use(d,hero,goal,"Pass","Cabinet");
            Need(Shortcut(d,true,false)&&Objective(m)=="Unlock the Stores cabinet"&&(string)Prop(m,"StageText")=="02 / 07",
                 "The objective never changed after the real maintenance pass.");
            Render(d,cam,m,new Vector2Int(W,H),Path.Combine(folder,"Unity-Pause-Objective.png"));
            Need(Act(d,true,false,false,Vector3.zero,W,H)&&!Paused(d)&&!Modal(m),"Return did not resume from the current chapter.");

            var cabinet=new Vector3(11.5f,4f,53.75f);
            Use(d,hero,cabinet,"Cabinet","Fuse");
            Use(d,hero,cabinet,"Cartridge","Breaker");
            Need(d.Filming&&d.RevealSeen,"Real reveal didn't start at fuse pickup.");
            Need(Shortcut(d,false,true)&&Paused(d)&&Modal(m)&&Objective(m)=="Take the east escalator down"&&
                 ((string)Prop(m,"FooterText")).Contains("Skip after resuming"),"Film pause lost the real objective or skip hint.");
            var film=Field(d,"film");
            float stamp=(float)Prop(film,"Seconds");
            Render(d,cam,m,new Vector2Int(1280,800),null);
            time=Time.unscaledTimeAsDouble;
            do{yield return 0;}while(Time.unscaledTimeAsDouble-time<.12);
            Need(d.Filming&&Paused(d)&&(float)Prop(film,"Seconds")==stamp&&hero.Paused&&ghost.Paused,
                 "Paused cinematic or pursuit continued running.");
            Need(Act(d,true,false,false,Vector3.zero,W,H)&&d.Filming&&!Paused(d)&&!Modal(m)&&hero.Paused&&ghost.Paused,
                 "Resume incorrectly bypassed the live cinematic hold.");
            yield return 0;
            Need((float)Prop(film,"Seconds")>stamp,"Resumed cinematic did not proceed.");
            Call(d,"SkipFilm");
            Need(!d.Filming&&!Paused(d)&&!hero.Paused&&!ghost.Paused,"Original Space skip path failed to restore gameplay.");
            Debug.Log("PAUSE_CONTEXT PASS: live objective changes through 2 stages; first cinematic freeze/resume/skip preserved.");

            var old=d;
            var checkpoint=(DispatchCheckpoint)Field(d,"checkpoint");
            Need(checkpoint.Available&&checkpoint.TryQueue(true),"The real earned practice checkpoint could not queue.");
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            while(!d||d==old){yield return 0;d=Object.FindAnyObjectByType<SliceDemo>();}
            Need(d.Practice&&Stage(d)=="Cabinet"&&!d.Filming&&Field(d,"pauseScreen")==null,
                 "The existing practice scene did not start at Dispatch with its actual pass.");
            Need(Shortcut(d,true,false)&&Paused(d)&&Modal(Field(d,"pauseScreen")),"Cannot pause the real practice scene.");
            m=Field(d,"pauseScreen");
            View(d,W,H,Vector3.zero);
            Rect leave=(Rect)Prop(m,"LeavePixels"),board=(Rect)Prop(m,"BoardPixels");
            Need(leave.width>260&&leave.yMax<board.yMax-60&&
                 Act(d,false,true,false,Point(leave,H),W,H),"Practice-only Leave control is clipped or not bound to full restart.");
            old=d;
            while(!d||d==old){yield return 0;d=Object.FindAnyObjectByType<SliceDemo>();}
            Need(!d.Practice&&Stage(d)=="Title"&&Field(d,"pauseScreen")==null&&Modal(Field(d,"title")),
                 "Leave practice did not clear practice and restore the unchanged title.");
            Debug.Log("PAUSE_PRACTICE PASS: true Dispatch checkpoint, practice-only Leave control, real full reset.");
        }

        static void Render(SliceDemo d,Camera cam,object menu,Vector2Int size,string dest)
        {
            float aspect=cam.aspect;
            var previous=RenderTexture.active;
            var target=cam.targetTexture;
            var rt=RenderTexture.GetTemporary(size.x,size.y,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            Texture2D image=null;
            try
            {
                cam.aspect=(float)size.x/size.y;
                View(d,size.x,size.y,Vector3.zero);
                Canvas.ForceUpdateCanvases();
                var rq=new RenderPipeline.StandardRequest {destination=rt};
                Need(RenderPipeline.SupportsRenderRequest(cam,rq),"Main camera rejected native pause proof.");
                RenderPipeline.SubmitRenderRequest(cam,rq);
                RenderTexture.active=rt;
                image=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,size.x,size.y),0,0,false);
                image.Apply(false,false);
                var pixels=image.GetPixels32();
                var button=(Rect)Prop(menu,"ResumePixels");
                var word=(Rect)Prop(menu,"WordPixels");
                var obj=(Rect)Prop(menu,"ObjectivePixels");
                int bronze=0,title=0,objective=0;
                for(int y=0;y<size.y;y+=2)
                for(int x=0;x<size.x;x+=2)
                {
                    var k=pixels[(size.y-1-y)*size.x+x];
                    var point=new Vector2(x,y);
                    if(button.Contains(point)&&k.r>120&&k.g>86&&k.r>k.b+24)bronze++;
                    if(word.Contains(point)&&k.r>128&&k.g>117&&k.b>88&&k.r-k.g<34)title++;
                    if(obj.Contains(point)&&k.g>117&&k.b>95&&k.r-k.g<39)objective++;
                }
                Need(Modal(menu)&&bronze>2500&&title>1200&&objective>125,
                     $"Missing actual GPU-painted pause panel pixels at {size}: {bronze}/{title}/{objective}.");
                if(dest!=null)File.WriteAllBytes(dest,image.EncodeToPNG());
                Debug.Log($"PAUSE_FRAME PASS {size.x}x{size.y}: CTA {bronze}, lettering {title}, objective {objective} samples; {(dest==null?"cinematic layer":Path.GetFileName(dest))}");
            }
            finally
            {
                if(image)Object.DestroyImmediate(image);
                cam.aspect=aspect;cam.targetTexture=target;RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(rt);
            }
        }
    }
}

