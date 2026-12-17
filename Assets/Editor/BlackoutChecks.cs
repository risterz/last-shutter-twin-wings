#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastShutter.EditorTools
{
    /// <summary>
    /// Batch proof of the real fuse-triggered emergency circuit. No progression,
    /// emergency light, AI, or timer state is injected; input is routed through the same
    /// move, interact and modal handlers used by the game.
    /// </summary>
    public static partial class FullMallSmoke
    {
        const string BlackoutDeadline = "LastShutter.Editor.BlackoutDeadline";
        static string BlackoutPrefs => Path.GetFullPath(Path.Combine(Application.dataPath,"../Library/LastShutter-Blackout-QA.restore"));
        static IEnumerator<int> blackoutScript;
        static BlackoutWatch observedBlackout;
        static int blackoutFrame;
        static bool naturalReveal;

        public static void RunBlackout()
        {
            Need(Application.isBatchMode && SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null,
                "Blackout QA needs graphics-enabled Unity batch without -quit or -nographics.");
            Need(StaticKey("NightUnlockKey")==ReplayKey && StaticKey("NightSeedKey")==ReplaySeedKey,
                "Refusing to touch a non-Editor profile.");
            PharmacySetup.Prepare();
            RestoreBlackoutPrefs();
            bool owned=false;
            try
            {
                var old=new string[TestKeys.Length];
                for(int i=0;i<old.Length;i++)
                    old[i]=PlayerPrefs.HasKey(TestKeys[i])?PlayerPrefs.GetInt(TestKeys[i]).ToString():"absent";
                File.WriteAllLines(BlackoutPrefs,old);
                owned=true;
                foreach(string key in TestKeys)PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                SessionState.SetFloat(BlackoutDeadline,(float)EditorApplication.timeSinceStartup+1110f);
                ResumeBlackout();
                EditorApplication.EnterPlaymode();
            }
            catch
            {
                SessionState.SetFloat(BlackoutDeadline,0f);
                if(owned)RestoreBlackoutPrefs();
                throw;
            }
        }

        static void RestoreBlackoutPrefs()
        {
            if(!File.Exists(BlackoutPrefs))return;
            var saved=File.ReadAllLines(BlackoutPrefs);
            Need(saved.Length==TestKeys.Length,"Invalid Blackout QA restore file, refusing to overwrite settings.");
            var values=new int?[saved.Length];
            for(int i=0;i<saved.Length;i++)
                if(saved[i]!="absent")values[i]=int.Parse(saved[i]);
            for(int i=0;i<saved.Length;i++)
                if(values[i].HasValue)PlayerPrefs.SetInt(TestKeys[i],values[i].Value);
                else PlayerPrefs.DeleteKey(TestKeys[i]);
            PlayerPrefs.Save();
            File.Delete(BlackoutPrefs);
        }

        [InitializeOnLoadMethod]
        static void ResumeBlackout()
        {
            if(!Application.isBatchMode || SessionState.GetFloat(BlackoutDeadline,0f)<=0f)return;
            Application.logMessageReceived-=Record;
            Application.logMessageReceived+=Record;
            EditorApplication.update-=BlackoutUpdate;
            EditorApplication.update+=BlackoutUpdate;
        }

        static void FinishBlackout(int result)
        {
            SessionState.SetFloat(BlackoutDeadline,0f);
            Application.logMessageReceived-=Record;
            EditorApplication.update-=BlackoutUpdate;
            try { blackoutScript?.Dispose(); }
            catch(Exception e)
            {
                Debug.LogError("BLACKOUT_QA iterator cleanup failure: "+e);
                result=1;
            }
            try { RestoreBlackoutPrefs(); }
            catch(Exception e)
            {
                Debug.LogError("BLACKOUT_QA preference cleanup failure: "+e);
                result=1;
            }
            if(result==0)Debug.Log("BLACKOUT_QA PASS: all 4 cabinets, both real timed routes, frozen contexts, manual torch, steady circuit, loss/retry/restart and safe restore.");
            EditorApplication.Exit(result);
        }

        static void BlackoutUpdate()
        {
            try
            {
                double now=EditorApplication.timeSinceStartup;
                Need(now<SessionState.GetFloat(BlackoutDeadline,0f),"Blackout QA deadline exceeded.");
                if(!Application.isPlaying || Time.frameCount<15 || Time.frameCount==blackoutFrame || Time.unscaledTime<.4f)return;
                blackoutFrame=Time.frameCount;
                Need(failure==null,failure);
                if(blackoutScript==null)blackoutScript=BlackoutCases().GetEnumerator();
                else Need(now-phaseTime<130,"Timed out in "+phase);
                observedBlackout?.Observe();
                // Main runs preserve the original verified timing of the two
                // timed escape drivers. A focused case lets the reveal finish.
                if(director && director.Filming && !naturalReveal)
                {
                    Need(hero.Paused && ghost.Paused,"A film lost input exclusivity during blackout.");
                    if(Film.Seconds<.33f)return;
                    Invoke(director,"SkipFilm");
                    Need(!director.Filming && !hero.Paused && !ghost.Paused,"Film skip left live controls frozen.");
                }
                bool more=blackoutScript.MoveNext();
                observedBlackout?.Observe();
                Need(failure==null,failure);
                if(!more)FinishBlackout(0);
            }
            catch(Exception e)
            {
                string state=director&&hero&&ghost?$" mode={director.NightSeed} feet={Here} actor={ghost.transform.position} stage={Stage} darkness={director.BlackoutDarkness:F3}": "";
                Debug.LogError("BLACKOUT_QA FAIL "+phase+state+": "+e);
                FinishBlackout(1);
            }
        }

        static Transform EmergencyRoot()
        {
            var root=director.transform.Find("Emergency Return Circuit");
            Need(root,"The authored emergency-light hierarchy is missing.");
            return root;
        }
        static Light Torch => (Light)Field(hero,"flash");
        static void InactiveCircuit()
        {
            var root=EmergencyRoot();
            Need(!director.BlackoutActive && director.BlackoutDarkness==0f && !root.gameObject.activeSelf,
                "A restored/unused blackout is still dimming or drawing emergency lighting.");
        }
        static void CheckElapsed(float oldTime,float newTime)
        {
            Need(newTime>=oldTime && newTime-oldTime<=.101f,
                $"Blackout time jumped instead of advancing once per live frame ({oldTime:F4} to {newTime:F4}).");
        }

        sealed class BlackoutWatch
        {
            readonly SliceDemo owner;
            readonly Transform circuit;
            readonly Light[] lights;
            readonly float[] command;
            readonly float torchIntensity,torchRange;
            readonly LightShadows torchShadows;
            readonly Color torchColor;
            readonly Color ambient, sky, horizon, ground;
            readonly Light[] mains;
            readonly float[] mainPower;
            readonly bool[] mainEnabled;
            readonly ReflectionProbe[] indoor;
            readonly float[] indoorPower;
            readonly Material fixtures;
            readonly Color fixturePower;
            readonly float ambientIntensity,reflection;
            int elapsedFrame=-1;
            float lastElapsed,lastDarkness,maximum,hold,lastSample;
            bool previous,seenFadeIn,seenFadeOut,restored,primed,wasFilm;
            bool measuredFull;
            public int Activations, RevealFrames, HeldFrames;
            public float FirstPickupSeconds=-1f;
            readonly bool detailed;

            public BlackoutWatch(bool detailed=false)
            {
                this.detailed=detailed;
                owner=director;
                circuit=EmergencyRoot();
                lights=circuit.GetComponentsInChildren<Light>(true);
                command=new float[lights.Length];
                Need(lights.Length==10,"Expected several authored emergency lights, not a bare exposure change.");
                foreach(var light in lights)
                    Need(light && light.shadows==LightShadows.None,"An emergency bulb added a shadow cost or vanished.");
                Need(circuit.GetComponentsInChildren<Collider>(true).Length==0,"Emergency art blocks physical navigation.");
                var torch=Torch;
                torchIntensity=torch.intensity;
                torchRange=torch.range;
                torchShadows=torch.shadows;
                torchColor=torch.color;
                ambient=RenderSettings.ambientLight;
                sky=RenderSettings.ambientSkyColor;
                horizon=RenderSettings.ambientEquatorColor;
                ground=RenderSettings.ambientGroundColor;
                var mall=owner.GetComponentsInChildren<Light>(true);
                mains=Array.FindAll(mall,l=>l.name=="Stores / work lamp" || l.name=="Gallery / front" ||
                    l.name=="Balcony return" || l.name=="Concourse downlight" || l.name=="Moon pool");
                Need(mains.Length>=5 && Array.Exists(mains,l=>l.name=="Stores / work lamp") &&
                    Array.Exists(mains,l=>l.name=="Moon pool"),"Missing representative L2/G mains lights.");
                mainPower=Array.ConvertAll(mains,l=>l.intensity);
                mainEnabled=Array.ConvertAll(mains,l=>l.enabled);
                indoor=Array.FindAll(owner.GetComponentsInChildren<ReflectionProbe>(true),
                    p=>p.name=="Storefront reflections" || p.name=="Atrium cubemap • static architecture");
                Need(indoor.Length==3,"Missing the three existing indoor reflection samples.");
                indoorPower=Array.ConvertAll(indoor,p=>p.intensity);
                int emission=Shader.PropertyToID("_EmissionColor");
                var emit=Array.Find(owner.GetComponentsInChildren<MeshRenderer>(true),
                    r=>r.sharedMaterial && r.sharedMaterial.name=="Building Services / fixture atlas");
                Need(emit && emit.sharedMaterial.HasProperty(emission),"Missing the original fixture emissive atlas.");
                fixtures=emit.sharedMaterial;
                fixturePower=fixtures.GetColor(emission);
                ambientIntensity=RenderSettings.ambientIntensity;
                reflection=RenderSettings.reflectionIntensity;
                InactiveCircuit();
            }

            public void Beam()
            {
                var torch=Torch;
                Need(torch && torch.intensity==torchIntensity && torch.range==torchRange &&
                    torch.shadows==torchShadows && torch.color==torchColor,
                    "Blackout modified the authored hand-torch intensity, range, tint or shadow state.");
            }

            void AmbientUnchanged()
            {
                Need(RenderSettings.ambientLight==ambient && RenderSettings.ambientSkyColor==sky &&
                    RenderSettings.ambientEquatorColor==horizon && RenderSettings.ambientGroundColor==ground &&
                    Mathf.Abs(RenderSettings.ambientIntensity-ambientIntensity)<.001f &&
                    Mathf.Abs(RenderSettings.reflectionIntensity-reflection)<.001f,
                    "Blackout globally changed ambient, sky, or exterior reflections.");
            }

            public void Observe()
            {
                if(!owner || owner!=director)return; // the old watch is finalized before a reload
                Beam();
                float darkness=owner.BlackoutDarkness,time=owner.BlackoutElapsed;
                bool active=owner.BlackoutActive;
                Need(darkness>=0f && darkness<=1.0001f && time>=0f,"Blackout exposed a negative/NaN or overbright state.");
                if(active&&!previous)
                {
                    Activations++;
                    Need(Activations==1 && Stage=="Breaker" && !spare.gameObject.activeInHierarchy &&
                        owner.RevealSeen && Ticket.Available,"Blackout started without a real upstairs fuse or ran twice.");
                    FirstPickupSeconds=RunTime;
                }
                if(!active)
                {
                    InactiveCircuit();
                    if(previous)
                    {
                        restored=true;
                        if(detailed && Stage=="Breaker")
                            Need(maximum>.995f && seenFadeIn && seenFadeOut && hold>19.1f &&
                                lastElapsed>21.48f && lastElapsed<=21.81f,
                                $"Incomplete steady hold or recovery: peak={maximum:F3}, hold={hold:F2}, duration={lastElapsed:F2}.");
                    }
                    previous=false;
                    return;
                }
                Need(!restored,"A spent module cannot retrigger in the same scene.");
                previous=true;
                if(elapsedFrame==Time.frameCount)return;
                elapsedFrame=Time.frameCount;
                if(owner.Filming)
                {
                    RevealFrames++;
                    if(!primed)Need(time<.001f && darkness<.001f && !circuit.gameObject.activeSelf,
                        "The reveal borrowed an already blacked-out frame.");
                    if(wasFilm)Need(time==lastElapsed && darkness==lastDarkness,"A borrowed-camera film advanced a live outage.");
                }
                wasFilm=owner.Filming;
                if(!owner.Filming && time>0f)primed=true;
                if((bool)Field(owner,"paused") || owner.ReadingRecord || (bool)Field(owner,"mapOpen"))
                {
                    HeldFrames++;
                    Need(Mathf.Abs(lastElapsed-time)<.00005f && Mathf.Abs(lastDarkness-darkness)<.00005f,
                        "A paused/reading/map frame changed the after-fuse clock.");
                }
                maximum=Mathf.Max(maximum,darkness);
                if(!measuredFull && darkness>.995f)
                {
                    AmbientUnchanged();
                    for(int i=0;i<mains.Length;i++)
                        Need(mains[i].intensity<mainPower[i]*.8f,"Mains kept normal output in blackout: "+mains[i].name);
                    for(int i=0;i<indoor.Length;i++)
                        Need(indoor[i].intensity<indoorPower[i]*.6f,"Indoor probe did not dim.");
                    foreach(var lamp in lights)
                        Need(lamp.intensity>0f && lamp.isActiveAndEnabled,"A local emergency lamp did not come on: "+lamp.name);
                    Need(fixtures.GetColor("_EmissionColor").maxColorComponent < fixturePower.maxColorComponent*.22f,
                        "Normal lamp lenses remained lit or tinted the wrong shader.");
                    measuredFull=true;
                }
                if(detailed)
                {
                    CheckElapsed(lastElapsed,time);
                    float dt=time-lastElapsed;
                    float delta=darkness-lastDarkness;
                    Need(Mathf.Abs(delta)<.32f,"A frame flashed rather than fading the blackout.");
                    if(darkness>lastDarkness+.00003f)seenFadeIn=true;
                    if(darkness<lastDarkness-.00003f)seenFadeOut=true;
                    if(darkness>.995f && lastDarkness>.995f && circuit.gameObject.activeSelf)
                    {
                        if(lastSample>0)
                            for(int i=0;i<lights.Length;i++)
                                Need(Mathf.Abs(lights[i].intensity-command[i])<.0001f,
                                    "An illuminated emergency lamp flickered during the steady hold: "+lights[i].name);
                        for(int i=0;i<lights.Length;i++)command[i]=lights[i].intensity;
                        lastSample=time;
                        hold+=dt;
                    }
                }
                lastElapsed=time;
                lastDarkness=darkness;
            }
            public void Restore(string label,bool natural)
            {
                Observe();
                InactiveCircuit();
                Need(Activations==1 && RevealFrames>0 && restored && maximum>.95f,
                    $"Missing activation, reveal freeze, steady blackout or restore at {label}.");
                if(natural)Need(seenFadeIn && seenFadeOut && hold>19.1f,
                    "Timed repair did not show both gentle fades and the steady hold.");
                AmbientUnchanged();
                for(int i=0;i<mains.Length;i++)
                    Need(Mathf.Abs(mains[i].intensity-mainPower[i])<.001f && mains[i].enabled==mainEnabled[i],
                        "Mains did not recover exactly: "+mains[i].name);
                for(int i=0;i<indoor.Length;i++)
                    Need(Mathf.Abs(indoor[i].intensity-indoorPower[i])<.001f,"Indoor probe did not recover: "+indoor[i].name);
                Need(fixtures.GetColor("_EmissionColor")==fixturePower,"Original lens emission did not return.");
                foreach(var lamp in lights)Need(lamp.intensity==0f,"A restored backup lamp is still drawing.");
                Need(measuredFull,"No steady live emergency-light sample at "+label);
                Beam();
                Debug.Log($"BLACKOUT_LIFECYCLE PASS {label}: one pickup at {FirstPickupSeconds:F2}s, peak={maximum:F3}, heldFrames={HeldFrames}, finalPhase={lastElapsed:F3}.");
            }
        }

        static void StartBlackoutNight(int seed)
        {
            InactiveCircuit();
            Need(Stage=="Title" && Unlocked && Persisted && (bool)Invoke(director,"StartNightShift",seed) &&
                director.NightSeed==seed,"Night Shift was not earned or selected correctly.");
            BindRun(false);
            ProbeNight();
        }

        static IEnumerable<int> OpenFuse()
        {
            Phase("Reach the assigned live fuse, no premature outage");
            Need(Stage=="Cabinet" && Ticket.Available && KnowsOrder,"Pass/hint state was lost.");
            Go(Approach());
            Face(director.FuseTarget);
            Reject("Cartridge");
            InactiveCircuit();
            Touch("Cabinet","Fuse");
            foreach(int i in Live(.74f))yield return i;
            Face(director.FuseTarget);
            InactiveCircuit();
            Need(Nearby().ToString()=="Cartridge" && spare.gameObject.activeInHierarchy,
                "A hinged cabinet did not reveal its real fuse.");
        }

        static IEnumerable<int> PickBlackoutFuse(bool playReveal,bool pauseReveal=false)
        {
            Phase("Physical fuse pickup, one blackout after the film");
            var real=Nearby();
            Need(real.ToString()=="Cartridge","No real fuse to take.");
            bool torch=Torch.enabled;
            naturalReveal=playReveal;
            Touch("Cartridge","Breaker");
            Need(director.Filming && director.RevealSeen && !director.ChaseSeen && director.BlackoutActive &&
                director.BlackoutElapsed<.001f && director.BlackoutDarkness<.001f &&
                !spare.gameObject.activeInHierarchy && !EmergencyRoot().gameObject.activeSelf,
                "Pickup, reveal, removed fuse or queued dark onset disagreed.");
            float started=Time.unscaledTime;
            bool held=false;
            while(director.Filming)
            {
                Need(Time.unscaledTime-started<18f && director.BlackoutActive && director.BlackoutElapsed<.001f &&
                    director.BlackoutDarkness<.001f && !EmergencyRoot().gameObject.activeSelf,
                    "A borrowed-camera reveal advanced or illuminated the blackout.");
                if(pauseReveal && !held && Film.Seconds>.17f)
                {
                    float previous=Film.Seconds;
                    Invoke(director,"Pause",true);
                    for(int i=0;i<4;i++)yield return 0;
                    Need(Film.Seconds==previous && director.Filming && hero.Paused && ghost.Paused &&
                        director.BlackoutElapsed==0f,"The paused reveal or blackout advanced.");
                    Invoke(director,"Pause",false);
                    held=true;
                }
                yield return 0;
            }
            naturalReveal=false;
            Need((!pauseReveal || held) && director.BlackoutActive && !hero.Paused && !ghost.Paused &&
                 !ghost.CanSeePlayer && Torch.enabled==torch && (bool)Field(ghost,"armed"),
                "Returning from the reveal lost blackout, movement, torch setting or the pursuer.");
            float elapsed=director.BlackoutElapsed;
            Invoke(director,"Interact",real);
            Need(Stage=="Breaker" && director.BlackoutElapsed==elapsed && !director.Filming &&
                !spare.gameObject.activeInHierarchy,"A repeated E retriggered the real pickup.");
        }

        static IEnumerable<int> HoldBlackout()
        {
            float until=Time.unscaledTime+6f;
            while(director.BlackoutDarkness<.9995f)
            {
                Need(director.BlackoutActive && Time.unscaledTime<until,"Timed fade never reached steady emergency light.");
                yield return 0;
            }
            Need(EmergencyRoot().gameObject.activeSelf,"Darkness has no emergency route artwork.");
        }

        static IEnumerable<int> FreezeBlackout(string state)
        {
            float elapsed=director.BlackoutElapsed, darkness=director.BlackoutDarkness, clock=RunTime;
            Vector3 feet=Here, actor=ghost.transform.position;
            Need(hero.Paused && ghost.Paused && director.BlackoutActive,"Controls were not suspended in "+state);
            for(int i=0;i<5;i++)
            {
                yield return 0;
                Need(hero.Paused && ghost.Paused && director.BlackoutElapsed==elapsed && director.BlackoutDarkness==darkness &&
                    RunTime==clock && Here==feet && ghost.transform.position==actor,
                    "World, blackout, player or pursuer advanced behind "+state);
            }
        }

        // Set just the two values the legacy F key would set. This is test
        // setup only; preserve the actual hidden/film/torch implementations.
        static void TorchSetting(bool lit)
        {
            Need(!hero.Hidden && !director.Filming,"Cannot set an obscured torch for this fixture.");
            var setting=typeof(SlicePlayer).GetField("flashOn",Members);
            Need(setting!=null,"Missing flashlight's user toggle.");
            setting.SetValue(hero,lit);
            Torch.enabled=lit;
        }

        static Color32[] BlackoutPixels(string label)
        {
            StoryPhoto("Blackout-"+label,1280,720);
            var data=new Texture2D(2,2,TextureFormat.RGB24,false);
            try
            {
                Need(data.LoadImage(File.ReadAllBytes(Path.Combine(Dir,"Unity-Blackout-"+label+".png"))) &&
                    data.width==1280 && data.height==720,"Missing actual Unity blackout camera sample.");
                return data.GetPixels32();
            }
            finally { Object.DestroyImmediate(data); }
        }

        static int LightDifference(Color32[] bright,Color32[] dark)
        {
            Need(bright.Length==dark.Length,"Mismatched captured frame sizes.");
            int changed=0;
            for(int i=0;i<bright.Length;i++)
            {
                var a=bright[i]; var b=dark[i];
                int l=54*(a.r-b.r)+183*(a.g-b.g)+19*(a.b-b.b);
                if(l>8*256)changed++;
            }
            return changed;
        }

        static Color32[] ObserverLightPhoto(string label,Vector3 at,Vector3 toward)
        {
            Vector3 old=camera.transform.position;
            Quaternion orientation=camera.transform.rotation;
            float fov=camera.fieldOfView, aspect=camera.aspect;
            Texture2D image=null;
            try
            {
                image=Render(at,toward,66f,1280,960);
                Save(image,"Unity-Blackout-"+label+".png");
                return image.GetPixels32();
            }
            finally
            {
                camera.transform.SetPositionAndRotation(old,orientation);
                camera.fieldOfView=fov;
                camera.aspect=aspect;
                if(image)Object.DestroyImmediate(image);
            }
        }

        static IEnumerable<int> SteadyBlackout()
        {
            StartBlackoutNight(1);
            Invoke(director,"SetComfort",true);
            Need(hero.ReducedMotion,"Reduced motion setting failed.");
            observedBlackout=new BlackoutWatch(true);
            foreach(int t in FindPass(false,2))yield return t;
            foreach(int t in OpenFuse())yield return t;
            Vector3 lensTarget=Upper(0,44)+Up*1.64f;
            Face(lensTarget);
            TorchSetting(false);
            var normal=BlackoutPixels("01-L2-Normal-Torch-Off");
            var lens=camera.transform.position;
            var treadEye=new Vector3(5f,2.13f+SlicePlayer.EyeHeight,24.75f);
            var treadAim=new Vector3(4.25f,1.29f,16.65f);
            var litStair=ObserverLightPhoto("06-East-Treads-Normal",treadEye,treadAim);
            var heading=camera.transform.rotation;
            Face(director.FuseTarget);
            foreach(int t in PickBlackoutFuse(true,true))yield return t;
            Need(!Torch.enabled,"Blackout forcibly switched on a disabled torch.");
            bool ramp=false;
            foreach(int t in HoldBlackout())
            {
                if(!ramp && director.BlackoutDarkness>.20f)
                {
                    ObserverLightPhoto("07-East-Treads-Fading",treadEye,treadAim);
                    ramp=true;
                }
                yield return t;
            }
            var darkStair=ObserverLightPhoto("08-East-Treads-Blackout",treadEye,treadAim);
            ObserverLightPhoto("09-L2-Return-Blackout",Upper(5.12f,36)+Up*SlicePlayer.EyeHeight,
                Upper(5f,29.34f)+Up*1.15f);
            int stairDelta=LightDifference(litStair,darkStair);
            Need(ramp && stairDelta>=litStair.Length/100,"The actual east treads did not show a visible, graded outage.");
            Debug.Log($"BLACKOUT_TREADS PASS matched 1280x960, {stairDelta} darker pixels; real comb and full 3/4 L2 return captured.");
            Phase("Freeze blackout behind map, journal, pause, and focus loss");
            Invoke(director,"SetMap",true);
            foreach(int t in FreezeBlackout("map"))yield return t;
            Invoke(director,"SetMap",false);
            Invoke(director,"OpenJournal");
            Need(director.ReadingRecord && director.RecordsFound==2,"Existing journal did not open in darkness.");
            CheckDocument(0);
            foreach(int t in FreezeBlackout("journal"))yield return t;
            Invoke(director,"OnApplicationFocus",false);
            Need(!director.ReadingRecord && (bool)Field(director,"paused"),"Focus loss left the record overlay above the pause screen.");
            foreach(int t in FreezeBlackout("focus/pause"))yield return t;
            Invoke(director,"OnApplicationFocus",true);
            Need((bool)Invoke(director,"PauseInput",true,false,false,Vector3.zero,1440,810),
                "Resume was unavailable with the blackout held.");
            Need(!hero.Paused && !ghost.Paused && !director.ReadingRecord,"Pause failed to return active controls.");
            float onset=director.BlackoutElapsed, level=director.BlackoutDarkness;
            Invoke(director,"SetComfort",false);
            Need(!hero.ReducedMotion && director.BlackoutElapsed==onset && director.BlackoutDarkness==level,
                "Switching comfort changed the current light envelope.");
            Invoke(director,"SetComfort",true);
            Need(hero.ReducedMotion && director.BlackoutElapsed==onset && director.BlackoutDarkness==level,
                "Restoring comfort replayed the blackout.");
            Face(lensTarget);
            Need((camera.transform.position-lens).magnitude<.02f && Quaternion.Angle(camera.transform.rotation,heading)<.35f,
                "Before/blackout camera did not return to a matched pose.");
            var dark=BlackoutPixels("02-L2-Hold-Torch-Off");
            TorchSetting(true);
            observedBlackout.Beam();
            var torch=BlackoutPixels("03-L2-Hold-Torch-On");
            int lost=LightDifference(normal,dark), regained=LightDifference(torch,dark);
            Need(lost>=normal.Length/100 && regained>=normal.Length/200,
                $"Rendered scene did not darken or retain the live torch: darker={lost}, torch={regained}.");
            Debug.Log($"BLACKOUT_PIXELS PASS matched 1280x720: {lost} darker by >8/255, {regained} brighter by real torch.");

            Phase("Steady normal-motion circuit and timed restoration");
            Invoke(director,"SetComfort",false);
            float cutoff=Time.unscaledTime+33f;
            while(director.BlackoutActive)
            {
                Need(Time.unscaledTime<cutoff && Stage=="Breaker" && !director.Filming && Torch.enabled,
                    "Blackout stuck or changed a lit player torch outside a shot.");
                yield return 0;
            }
            observedBlackout.Restore("Night 1 natural expiry",true);
            Need(observedBlackout.HeldFrames>=12 && Torch.enabled,"Insufficient frozen-frame checks or torch changed.");
            Invoke(director,"SetComfort",true);
            TorchSetting(false);
            Face(lensTarget);
            var returned=BlackoutPixels("04-L2-Restored-Torch-Off");
            Need(LightDifference(returned,dark)>=normal.Length/100 &&
                LightDifference(normal,returned)<Mathf.Max(lost/2,normal.Length/100),
                "Timed recovery did not actually bring back the original light in the matched view.");
            observedBlackout=null;
            var old=EmergencyRoot();
            foreach(int t in ReloadStory("SceneProbe",true))yield return t;
            Need(!old && Torch.enabled,"Full reload left previous lamps or the test torch setting in the new shift.");
            InactiveCircuit();
        }

        static IEnumerable<int> LossBlackout()
        {
            StartBlackoutNight(2);
            Phase("Night Stores riser, live darkness before a real loss");
            Invoke(director,"SetComfort",false);
            observedBlackout=new BlackoutWatch();
            var aim=director.FuseTarget;
            string patrol=PatrolTrace(false);
            foreach(int t in FindPass(false,2))yield return t;
            foreach(int t in OpenFuse())yield return t;
            foreach(int t in PickBlackoutFuse(false))yield return t;
            Go(DownApproach);
            foreach(int t in Ride(false,false))yield return t;
            Need(director.BlackoutActive && director.BlackoutDarkness>.95f,"Blackout did not follow the player down a live escalator.");
            Face(XZ(0,15)+Up*1.54f);
            StoryPhoto("Blackout-05-G-Hold",1280,720);
            Go(Locks[0]);
            Face((Vector3)Invoke(Field(director,"props"),"LockerTarget",0));
            bool torch=Torch.enabled;
            float before=director.BlackoutElapsed;
            Touch("Locker","Breaker");
            Need(hero.Hidden && !Torch.enabled && director.BlackoutActive,"Hiding broke the emergency circuit or exposed the beam.");
            for(int i=0;i<4;i++)yield return 0;
            Need(director.BlackoutElapsed>before && hero.Hidden && !Torch.enabled,"A hidden player froze the clock or relit the beam.");
            Touch("Leave","Breaker");
            Need(!hero.Hidden && Torch.enabled==torch && director.BlackoutActive,"Leaving a locker changed the torch or blackout state.");

            Phase("Real capture must stop emergency lighting before C retry");
            Go(Arcade);
            PlaceActor(XZ(0,4.55f),Vector3.back);
            bool chased=false,castOff=false;
            float deadline=Time.unscaledTime+17f;
            while(Stage!="Caught")
            {
                Need(Time.unscaledTime<deadline,"Deliberate live capture did not occur.");
                chased|=ghost.CanSeePlayer && ghost.StateLabel=="CHASE";
                if(Stage=="Scare")
                {
                    float matte=(float)Field(director,"transition");
                    if(matte<1f)Need(director.BlackoutActive,"The scene flashed before the existing scare matte.");
                    if(!director.BlackoutActive)castOff=true;
                }
                else Need(director.BlackoutActive,"Outage expired before we could test restoration from real contact.");
                yield return 0;
            }
            Need(chased && (castOff || !director.BlackoutActive) && director.ChaseSeen && director.CanRetryDispatch && Ticket.Available &&
                !director.SecretEnding && Unlocked && Persisted,"Blackout changed actual capture or the checkpoint.");
            observedBlackout.Restore("Night 2 capture",false);
            observedBlackout=null;
            var old=EmergencyRoot();
            foreach(int t in ReloadStory("RetryDispatch",true))yield return t;
            Need(!old && director.NightSeed==2 && director.NightShift && director.Practice &&
                 (director.FuseTarget-aim).magnitude<.01f && PatrolTrace(false)==patrol && director.RecordsFound==0,
                 "C retry leaked previous blackout, layout, records or patrol.");
            InactiveCircuit();
            CheckWorld();
            observedBlackout=new BlackoutWatch();
            foreach(int t in OpenFuse())yield return t;
            foreach(int t in PickBlackoutFuse(false))yield return t;
            foreach(int t in HoldBlackout())yield return t;
            Need(observedBlackout.Activations==1 && director.Practice,"A genuine practice pickup did not re-arm exactly once.");
            Phase("Wrong feeds do not dim; completed relay restores smoothly before the timer");
            Go(DownApproach);
            foreach(int t in Ride(false,false))yield return t;
            Go(Breaker);
            Need(director.BlackoutActive && director.BlackoutDarkness>.995f && director.BlackoutElapsed<16f,
                "The early-power fixture missed the steady window.");
            Touch("Switch","Sequence");
            float level=director.BlackoutDarkness, at=director.BlackoutElapsed;
            Relay(2,1);
            Relay(1,0);
            Need(director.BlackoutDarkness==level && director.BlackoutElapsed==at && Ticket.Available,
                "A wrong contact started restoration or erased the checkpoint.");
            Relay(2,1);
            foreach(int t in Live(.24f))yield return t;
            Relay(3,2);
            foreach(int t in Live(.24f))yield return t;
            Need(director.BlackoutDarkness==level,"A partial correct order started restoration.");
            float begin=director.BlackoutElapsed;
            Invoke(director,"EnterRelay",1);
            Need(Stage=="Keycard" && RelayStep==3 && director.BlackoutDarkness==level &&
                (bool)Field(Field(director,"props"),"powered"),
                "A completed relay gated progression, failed to power on, or popped the lamps.");
            float last=level;
            while(director.BlackoutDarkness>.50f)
            {
                yield return 0;
                Need(director.BlackoutActive && director.BlackoutElapsed-begin<.85f &&
                    director.BlackoutDarkness<=last+.0001f && last-director.BlackoutDarkness<.18f,
                    "Early relay restoration stalled or flashed.");
                last=director.BlackoutDarkness;
            }
            Need(director.BlackoutDarkness>.2f,"Early restoration was discontinuous.");
            var practice=EmergencyRoot();
            Invoke(director,"Pause",true);
            foreach(int t in FreezeBlackout("practice pause"))yield return t;
            observedBlackout=null;
            foreach(int t in ReloadStory("PracticeLeave",true))yield return t;
            Need(!practice && !director.Practice && !director.NightShift && Unlocked && Persisted,
                "R during a held practice outage left a live effect or wrong campaign.");
            InactiveCircuit();
            Debug.Log("BLACKOUT_RETRY PASS: G descent, locker beam, actual contact, cleanup, C preserved layout and new fuse, R returned clean title.");
        }

        static IEnumerable<int> BlackoutCases()
        {
            Phase("Fresh locked title, no blackout");
            Directory.CreateDirectory(Dir);
            Bind();
            CheckTitle(false);
            InactiveCircuit();
            StandardStart(false);
            Invoke(director,"SetComfort",false);
            observedBlackout=new BlackoutWatch();
            foreach(int t in EscapeStory(true,false,2,false))yield return t;
            observedBlackout.Restore("ordinary timed south",false);
            Need(!director.SecretEnding && !ExtraWin && Persisted && Unlocked,"Blackout affected the normal ending or earned unlock.");
            observedBlackout=null;
            foreach(int t in ReloadStory("Restart",true))yield return t;

            Phase("Existing verified timed Night Shift B1 route and full clue ending");
            StartBlackoutNight(6);
            Invoke(director,"SetComfort",false);
            observedBlackout=new BlackoutWatch();
            foreach(int t in EscapeStory(true,true,3,false))yield return t;
            observedBlackout.Restore("Night 6 timed B1 secret",false);
            Need(director.SecretEnding && !director.EpilogueActive && ExtraWin && Persisted,
                "Blackout broke the natural signed-record epilogue or B1 route.");
            observedBlackout=null;
            foreach(int t in ReloadStory("Restart",true))yield return t;
            foreach(int t in SteadyBlackout())yield return t;
            foreach(int t in LossBlackout())yield return t;
        }
    }
}
#endif
