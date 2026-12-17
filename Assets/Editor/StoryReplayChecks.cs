using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Graphics-enabled batch, no -quit. RunStoryReplay runs both halves together.
// RunStoryUnlock followed by RunStoryReplaySaved in a SECOND Unity process
// additionally proves persistence after a cold restart. Campaign wins use the
// existing keyboard-equivalent Drive/Ride/Touch helpers. No stage, inventory,
// clue, AI or unlock flags are assigned by this fixture.
namespace LastShutter.EditorTools
{
    public static partial class FullMallSmoke
    {
        const string ReplayDeadline = "LastShutter.Editor.ReplayDeadline";
        const string ReplayPart = "LastShutter.Editor.ReplayPart";
        const string ReplayKey = "LastShutter.QA.NightShift.v1";
        const string ReplaySeedKey = "LastShutter.QA.NightSeed.v1";
        const BindingFlags ReplayStatics = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        static string ReplayBackup => Path.GetFullPath(Path.Combine(Application.dataPath,"../Library/LastShutter-Editor-QA.restore"));
        static string ReplayHandshake => ReplayBackup+".after-win";
        static string ReplayProcess
        {
            get
            {
                using(var process=System.Diagnostics.Process.GetCurrentProcess())
                    return process.Id+":"+process.StartTime.ToUniversalTime().Ticks;
            }
        }
        static object ReplayProp(object owner,string name) =>
            (owner.GetType().GetProperty(name,Members) ?? throw new MissingMemberException(name)).GetValue(owner);
        static string StaticKey(string name) =>
            (string)(typeof(SliceDemo).GetProperty(name,ReplayStatics) ?? throw new MissingMemberException(name)).GetValue(null);
        static bool Unlocked => director.NightShiftUnlocked;
        static bool Persisted => PlayerPrefs.GetInt(ReplayKey,0)==1;
        static bool StoryComplete => director.RecordsFound==3;
        static int Part => SessionState.GetInt(ReplayPart,0);
        static readonly string[] TestKeys = { ReplayKey, ReplaySeedKey };

        public static void RunStoryReplay() => LaunchReplay(0);
        public static void RunStoryUnlock() => LaunchReplay(1);
        public static void RunStoryReplaySaved() => LaunchReplay(2);

        static void ResetFixturePrefs()
        {
            if(!File.Exists(ReplayBackup))return;
            var lines=File.ReadAllLines(ReplayBackup);
            Need(lines.Length==TestKeys.Length,"Invalid Editor test backup; no preferences restored.");
            for(int k=0;k<lines.Length;k++)
                if(lines[k]=="absent")PlayerPrefs.DeleteKey(TestKeys[k]);
                else PlayerPrefs.SetInt(TestKeys[k],int.Parse(lines[k]));
            PlayerPrefs.Save();
            File.Delete(ReplayHandshake);
            File.Delete(ReplayBackup);
        }

        static void LaunchReplay(int part)
        {
            Need(Application.isBatchMode && SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null,
                 "Story & Night Shift regressions require graphics-enabled Unity batch, no -quit.");
            Need(StaticKey("NightUnlockKey")==ReplayKey && StaticKey("NightSeedKey")==ReplaySeedKey,
                 "Refusing to operate on any non-test profile.");
            PharmacySetup.Prepare();
            bool owned=false;
            try
            {
                if(part==2)
                {
                    Need(File.Exists(ReplayBackup) && File.Exists(ReplayHandshake),
                         "RunStoryUnlock has not completed in this project.");
                    owned=true;
                    Need(File.ReadAllText(ReplayHandshake)!=ReplayProcess && Persisted,
                         "The previous process did not save its earned unlock.");
                }
                else
                {
                    // Recover interrupted Editor runs, never consult the player's keys.
                    ResetFixturePrefs();
                    var old=new string[TestKeys.Length];
                    for(int i=0;i<TestKeys.Length;i++)old[i]=PlayerPrefs.HasKey(TestKeys[i])?
                        PlayerPrefs.GetInt(TestKeys[i]).ToString():"absent";
                    File.WriteAllLines(ReplayBackup,old);
                    owned=true;
                    foreach(string key in TestKeys)PlayerPrefs.DeleteKey(key);
                    PlayerPrefs.Save();
                }
                SessionState.SetInt(ReplayPart,part);
                SessionState.SetFloat(ReplayDeadline,(float)EditorApplication.timeSinceStartup+1050f);
                ResumeReplay();
                EditorApplication.EnterPlaymode();
            }
            catch
            {
                if(owned)ResetFixturePrefs();
                throw;
            }
        }

        [InitializeOnLoadMethod]
        static void ResumeReplay()
        {
            if(!Application.isBatchMode || SessionState.GetFloat(ReplayDeadline,0f)<=0f)return;
            Application.logMessageReceived-=Record;
            Application.logMessageReceived+=Record;
            EditorApplication.update-=ReplayTick;
            EditorApplication.update+=ReplayTick;
        }

        static void FinishReplay(int result)
        {
            SessionState.SetFloat(ReplayDeadline,0f);
            Application.logMessageReceived-=Record;
            EditorApplication.update-=ReplayTick;
            try
            {
                if(result==0 && Part==1)
                {
                    Need(Persisted,"Successful campaign did not persist.");
                    File.WriteAllText(ReplayHandshake,ReplayProcess);
                }
                else ResetFixturePrefs();
            }
            catch(Exception e)
            {
                Debug.LogError("STORY_REPLAY cleanup failure: "+e);
                result=1;
            }
            if(result==0)Debug.Log(Part==1?"STORY_UNLOCK PASS: locked, caught, practice, timed campaign win; awaiting cold restart.":
                "STORY_REPLAY PASS: records, both exits, persistence, retries, Night Shift patrols and normal shift restored.");
            EditorApplication.Exit(result);
        }

        static void ReplayTick()
        {
            try
            {
                double now=EditorApplication.timeSinceStartup;
                Need(now<SessionState.GetFloat(ReplayDeadline,0f),"Exceeded Story & Night Shift deadline.");
                if(!Application.isPlaying || Time.frameCount<15 || Time.frameCount==lastFrame || Time.unscaledTime<.4f)return;
                lastFrame=Time.frameCount;
                Need(failure==null,failure);
                if(script==null)script=PlayStoryReplay().GetEnumerator();
                else Need(now-phaseTime<120,"Timed out in "+phase);
                // Yield control to both real in-game films. Exercise the actual
                // skip handler and resume the driver in the exact frame of return.
                if(director && director.Filming)
                {
                    Need(hero.Paused && ghost.Paused && !director.ReadingRecord,"Film lost its exclusive input lock.");
                    if(Film.Seconds<.33f)return;
                    Invoke(director,"SkipFilm");
                    Need(!director.Filming && !hero.Paused && !ghost.Paused,"Film skip left the game frozen.");
                }
                bool more=script.MoveNext();
                Need(failure==null,failure);
                if(!more)FinishReplay(0);
            }
            catch(Exception e)
            {
                string context=director&&hero&&ghost ? $" {Stage} at {Here}, actor {ghost.StateLabel} at {ghost.transform.position}, "+
                    $"night={director.NightSeed}, count={director.RecordsFound}" : "";
                Debug.LogError("STORY_REPLAY FAIL "+phase+context+": "+e);
                FinishReplay(1);
            }
        }

        static void StoryPhoto(string label,int width=1440,int height=810)
        {
            Need(camera && camera==Camera.main && camera.enabled && !camera.targetTexture,"Not the active game camera.");
            var before=RenderTexture.active;
            float aspect=camera.aspect;
            var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            Texture2D picture=null;
            try
            {
                camera.aspect=(float)width/height;
                Canvas.ForceUpdateCanvases();
                var request=new RenderPipeline.StandardRequest{destination=target};
                Need(RenderPipeline.SupportsRenderRequest(camera,request),"Cannot capture the live URP lens.");
                RenderPipeline.SubmitRenderRequest(camera,request);
                RenderTexture.active=target;
                picture=new Texture2D(width,height,TextureFormat.RGB24,false);
                picture.ReadPixels(new Rect(0,0,width,height),0,0);
                picture.Apply(false,false);
                Save(picture,"Unity-"+label+".png");
                Debug.Log($"STORY_FRAME PASS Unity-{label}.png {width}x{height} {Stage} at {camera.transform.position}");
            }
            finally
            {
                if(picture)Object.DestroyImmediate(picture);
                camera.aspect=aspect;
                RenderTexture.active=before;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        static void CheckRoutePin(Vector3 feet,Vector3 target,int leg,float x,float z)
        {
            var hud=Field(director,"hud");
            var method=hud.GetType().GetMethod("RoutePin",ReplayStatics) ?? throw new MissingMethodException("RoutePin");
            var to=(Vector3)method.Invoke(null,new object[]{feet,target,leg});
            Need((to-new Vector3(x,target.y,z)).magnitude<.25f && Mathf.Abs(to.y-target.y)<.01f,
                 $"Route cue at {feet} points to {to} instead of {x}/{z}.");
            to.y=feet.y;
            Need(Clear(feet,to) && Free(to),"Pinned route first leg obstructed: "+feet+" to "+to);
        }

        static void ReplayDirections()
        {
            Vector3 cabinet=new Vector3(11.5f,5.54f,54.69f), east=new Vector3(5,5.45f,29), panel=new Vector3(-22,1.92f,30);
            CheckRoutePin(XZ(0,-7),new Vector3(-5,1.45f,20.5f),0,-1.95f,13.7f);
            CheckRoutePin(PassDesk,cabinet,1,-.65f,34.8f);
            CheckRoutePin(Upper(4,43),cabinet,1,11.5f,47.3f);
            CheckRoutePin(SpareDesk,east,3,11.5f,47.3f);
            CheckRoutePin(Upper(11.5f,47.3f),east,3,4.75f,39.8f);
            CheckRoutePin(XZ(5,20.14f),panel,3,4,17.4f);
            CheckRoutePin(XZ(4,17.4f),panel,3,-12,18.2f);
            var hud=Field(director,"hud");
            object[] test={Breaker,new Vector3(22f,1.48f,30f),5,Vector3.zero};
            Need(!Clear(Breaker,Card) && (bool)Invoke(hud,"TryGuide",test),"Missing obstruction or off-route guide.");
            Vector3 turn=(Vector3)test[3], bend=Flat(turn);
            Need(!Mathf.Approximately(turn.x,22f) && Flat(turn-Breaker).magnitude>.1f && Clear(Breaker,bend),
                $"Blocked fallback waypoint {turn} between relay and card.");
            object[] reset={XZ(0,-7),new Vector3(-5,1.45f,20.5f),0,Vector3.zero};
            Need((bool)Invoke(hud,"TryGuide",reset) && ((Vector3)reset[3]-new Vector3(-1.95f,1.45f,13.7f)).magnitude<.25f,
                "Cached corner survived a change of objective.");
            Debug.Log($"STORY_GUIDANCE PASS: seven clear first legs, off-path fallback {turn}, G-west, L2 threshold and G return.");
        }

        static readonly Vector3[] RecordFeet={Upper(-5.96f,34.94f),XZ(13.75f,13.95f),XZ(0,36.4f)};
        static readonly Vector3[] RecordAim={new Vector3(-5.64f,5.47f,36.42f),new Vector3(13.75f,1.47f,12.54f),new Vector3(0,1.47f,37.78f)};
        static readonly string[] RecordSpot={"Dispatch","Lift","Service"};
        static readonly bool[] FramedRecord=new bool[3];

        static void CheckDocument(int index)
        {
            object panel=Field(director,"recordPanel");
            var root=(GameObject)Field(panel,"root");
            var canvas=root.GetComponent<Canvas>();
            var headline=(UnityEngine.UI.Text)Field(panel,"heading");
            var body=(UnityEngine.UI.Text)Field(panel,"storyText");
            var sheet=(UnityEngine.UI.RawImage)Field(panel,"sheet");
            Need(root.activeInHierarchy && canvas && canvas.worldCamera==camera && canvas.renderMode==RenderMode.WorldSpace &&
                 root.transform.parent==camera.transform && !root.GetComponentInChildren<Collider>() &&
                 headline && headline.isActiveAndEnabled && !string.IsNullOrWhiteSpace(headline.text) &&
                 body && body.isActiveAndEnabled && body.text.Length>25 && sheet && sheet.isActiveAndEnabled &&
                 sheet.texture && sheet.texture.width==1280 && sheet.texture.height==448 &&
                 Mathf.Abs(sheet.uvRect.center.x-(index+.5f)*.25f)<.002f,
                 "Inactive lens layer, missing transcript or incorrect atlas page "+index);
            if(index<3)
                Need((int)ReplayProp(Field(director,"records"),"Page")==index,"Journal index diverged from the displayed sheet.");
            else Need(headline.text=="MARIAM","Signed record did not return at the end.");
        }

        static IEnumerable<int> ReadStory(int index)
        {
            Vector3 aim=RecordAim[index];
            int count=director.RecordsFound;
            string initial=Stage;
            Need(index>=0 && index<3 && (Here-RecordFeet[index]).magnitude<.3f && count<3,
                 "Record test missed its authored approach: "+index);
            Face(camera.transform.position*2-aim);
            Reject("Record");
            Face(aim);
            object point=Nearby();
            Need(point.ToString()=="Record" && (int)Field(director,"recordId")==index &&
                 !Physics.Linecast(camera.transform.position,aim,World,QueryTriggerInteraction.Ignore),
                 "Missing, wrong or occluded physical record: "+index);
            foreach(string modal in new[]{"SetMap","Pause"})
            {
                Invoke(director,modal,true);
                Invoke(director,"Interact",point);
                Need(!director.ReadingRecord && director.RecordsFound==count && Nearby().ToString()=="None",
                     "Stale E prompt bypassed "+modal);
                Invoke(director,modal,false);
            }
            Face(aim);
            if(!FramedRecord[index])
            {
                var holder=(GameObject)Field(Field(director,"recordFittings"),"holder");
                Need(holder && holder.transform.childCount==3,"Expected three distinct physical records.");
                var r=holder.transform.GetChild(index).GetComponent<MeshRenderer>();
                Need(r && (r.bounds.center-aim).magnitude<.15f,"Record visual and prompt diverged.");
                Visible("Story-"+RecordSpot[index],r,800);
            }
            Touch("Record",initial);
            float stamp=RunTime;
            var feet=Here;
            var actor=ghost.transform.position;
            Need(director.ReadingRecord && (bool)Field(director,"mapOpen") && hero.Paused && ghost.Paused &&
                 director.RecordsFound==count+1 && !director.SecretEnding && !director.EpilogueActive,
                 "Reading changed gameplay, counted incorrectly, or unlocked the ending immediately.");
            for(int frame=0;frame<4;frame++)yield return 0;
            Need(RunTime==stamp && feet==Here && actor==ghost.transform.position && Nearby().ToString()=="None",
                 "World, chase or clock advanced while reading.");
            CheckDocument(index);
            if(!FramedRecord[index])
            {
                StoryPhoto("Journal-"+RecordSpot[index],1440,Mathf.RoundToInt(1440f/Mathf.Max(.5f,camera.aspect)));
                FramedRecord[index]=true;
            }
            Invoke(director,"CloseRecord");
            Need(!director.ReadingRecord && !hero.Paused && !ghost.Paused && !(bool)Field(director,"mapOpen"),
                 "Closing a file left the camera or chase frozen.");
            Face(aim);
            Touch("Record",initial);
            Need(director.ReadingRecord && director.RecordsFound==count+1,"Duplicate E counted a record twice.");
            CheckDocument(index);
            Invoke(director,"SetMap",false);
            Need(!director.ReadingRecord && !hero.Paused && !ghost.Paused && Stage==initial,"Map close failed to leave the file.");
            if(StoryComplete)
            {
                Invoke(director,"OpenJournal");
                Need(director.ReadingRecord && hero.Paused && ghost.Paused,"Journal did not reopen from play.");
                int page=index;
                foreach(int step in new[]{1,1,1,-1,-1,-1})
                {
                    Invoke(director,"PageRecord",step);
                    page=(page+step+3)%3;
                    CheckDocument(page);
                }
                Need(director.ReadingRecord && StoryComplete && !director.SecretEnding,"Browsing the archive changed the campaign.");
                Invoke(director,"CloseRecord");
            }
            Debug.Log($"STORY_CLUE PASS: {RecordSpot[index]} from {Here}, sight, input locks, duplicate, clock and resume ({director.RecordsFound}/3).");
        }

        static Vector3 Approach()
        {
            Vector3 p=director.FuseTarget+director.FuseFront;
            return Upper(p.x,p.z);
        }
        static string PatrolTrace(bool probe)
        {
            var points=(Vector3[])ReplayProp(ghost,"PatrolPoints");
            Need(points!=null && points.Length>=4 && !ghost.InBasement && Mathf.Abs(ghost.transform.position.y)<.1f,
                 "Ground patrol missing at start.");
            var hops=new string[points.Length];
            for(int i=0;i<points.Length;i++)
            {
                var a=points[i];
                var b=points[(i+1)%points.Length];
                if(probe)
                {
                    Need(Mathf.Abs(a.y)<.01f && Free(a) && (a-b).magnitude>.4f,"Bad patrol anchor: "+a);
                    DirectoryLeg(a,b);
                }
                hops[i]=a.ToString("F2")+">"+b.ToString("F2");
            }
            // A cyclic rotation alone is NOT a new route. Compare directed
            // edges, not just the starting node or a displayed seed number.
            Array.Sort(hops,StringComparer.Ordinal);
            return string.Join(";",hops);
        }
        static string OriginalTrace;
        static void OriginalLayout()
        {
            Need(!director.NightShift && director.NightSeed==-1 && director.NightSite==-1 &&
                 (director.FuseTarget-new Vector3(11.5f,5.22f,54.69f)).magnitude<.025f &&
                 (director.FuseFront-Vector3.back).magnitude<.01f,"Default campaign inherited an alternate cabinet.");
            string route=PatrolTrace(false);
            if(OriginalTrace==null)OriginalTrace=route;
            Need(route==OriginalTrace,"A randomized patrol survived a standard restart.");
        }
        static void CheckSession(bool earned)
        {
            Need(director.RecordArtReady && !director.SecretEnding && !director.EpilogueActive && !director.ReadingRecord &&
                 director.RecordsFound==0 && !director.RevealSeen && !director.ChaseSeen && !director.Filming &&
                 director.NightShiftUnlocked==earned && Persisted==earned,"Wrong unlock, artwork, clues or movie flags at scene entry.");
            Need(!ExtraWin && !director.InBasement && !ghost.InBasement && !hero.BatteryBoost &&
                 !Shops.BatteryTaken && !Shops.ShortcutOpen && !Bay.Open && !Cctv.RadioOn && !Cctv.Viewing,
                 "Inventory or escape state leaked across loads.");
        }

        static void CheckTitle(bool earned)
        {
            CheckSession(earned);
            OriginalLayout();
            var menu=Field(director,"title");
            Need(Stage=="Title" && !director.Practice && !Ticket.Available && (bool)ReplayProp(menu,"Visible") &&
                 (string)ReplayProp(menu,"CreatorText")=="Made by Risterz" &&
                 (string)ReplayProp(menu,"OwnerText")=="GAME OWNER" && (bool)ReplayProp(menu,"HasOriginalArt"),
                 "Title, credit, checkpoint or creator changed.");
            foreach(var s in new[]{new Vector2Int(1440,810),new Vector2Int(1280,800),new Vector2Int(860,960)})
            {
                Invoke(menu,"Resize",s.x,s.y);
                var primary=(Rect)ReplayProp(menu,"PrimaryPixels");
                var night=(Rect)ReplayProp(menu,"NightPixels");
                var credit=(Rect)ReplayProp(menu,"CreditPixels");
                Need(night.width>100 && night.height>22 && night.xMin>0 && night.xMax<s.x && night.yMin>0 &&
                     night.yMax<s.y && !night.Overlaps(primary) && !night.Overlaps(credit),
                    "Night Shift layout overlaps controls at "+s+": "+night);
                var pointer=new Vector3(night.center.x,s.y-night.center.y,0f);
                Need(!(bool)Invoke(director,"NightInput",false,false,pointer,s.x,s.y) &&
                     !(bool)Invoke(director,"NightInput",false,true,Vector3.one,s.x,s.y),
                     "Night mode started on hover or backdrop click.");
                if(!earned)
                    Need(!(bool)Invoke(director,"NightInput",false,true,pointer,s.x,s.y) &&
                         !(bool)Invoke(director,"NightInput",true,false,Vector3.zero,s.x,s.y) &&
                         !(bool)Invoke(director,"StartNightShift",0) && !Persisted && !PlayerPrefs.HasKey(ReplaySeedKey) &&
                         Stage=="Title","Night mode or seed accepted while locked.");
                if(s.x!=1280)StoryPhoto("Night-"+(earned?"Unlocked-":"Locked-")+s.x,s.x,s.y);
            }
            Invoke(menu,"Resize",1440,810);
            Debug.Log($"STORY_TITLE PASS: {(earned?"unlocked":"locked")}, three aspect ratios; base art and owner intact.");
        }
        static void BindRun(bool practice)
        {
            Need(director.Practice==practice && Stage==(practice?"Cabinet":"Pass") &&
                 !hero.Paused && !ghost.Paused && !hero.Hidden && capsule.enabled && KnowsOrder==practice &&
                 Ticket.Available==practice && RelayStep==0 && !director.CanRetryDispatch,"Wrong shift start.");
            if(!practice)CheckOpeningStart();
            var props=Field(director,"props");
            badge=(Transform)Field(props,"keycard");
            spare=(Transform)Field(props,"fuse");
            park=ghost.transform.position;
            shells=rig.GetComponentsInChildren<MeshRenderer>(true);
            Need(spare && spare.gameObject.activeInHierarchy && badge && badge.gameObject.activeInHierarchy &&
                 !(bool)Field(props,"powered") && Flat(spare.position-director.FuseTarget).magnitude<.65f,
                 "Cabinet moved without its physical fuse or HUD/inventory disagrees.");
            Quiet();
        }
        static void StandardStart(bool earned)
        {
            CheckSession(earned);
            Need((bool)Invoke(director,"TitleInput",true,false,Vector3.zero,1440,810),"Enter no longer starts an ordinary shift.");
            BindRun(false);
            OriginalLayout();
            Need(!(bool)Invoke(director,"StartNightShift",1) && !director.NightShift,
                 "A running normal shift accepted a mode switch.");
            Reject("Record","Cabinet","Cartridge","LoadingExit","Gate");
            Invoke(director,"OpenJournal");
            Need(!director.ReadingRecord && !hero.Paused && director.RecordsFound==0,"Empty journal produced a collectible or locked input.");
        }
        static IEnumerable<int> ReloadStory(string command,bool earned)
        {
            bool retry=command=="RetryDispatch";
            var scene=SceneManager.GetActiveScene();
            var lastDirector=director;
            if(command=="SceneProbe")SceneManager.LoadScene(scene.buildIndex);
            else if(command=="PracticeLeave")
                Need((bool)Invoke(director,"PauseInput",false,false,true,Vector3.zero,1440,810),
                     "Practice R did not request a full restart.");
            else Invoke(director,command);
            while(SceneManager.GetActiveScene()==scene || !Object.FindAnyObjectByType<SliceDemo>())yield return 0;
            yield return 0;
            Bind(retry);
            Need(!lastDirector,"Previous director survived a reload.");
            CheckSession(earned);
            if(retry)BindRun(true);
            else OriginalLayout();
        }

        static readonly Vector3[] CabinetWalls={Upper(-14.10f,38.95f),Upper(8.55f,48.35f),Upper(13.6f,55)};
        static string ProbeNight()
        {
            int site=director.NightSite;
            Need(director.NightShift && Unlocked && Persisted && site>=0 && site<3 &&
                 director.NightSeed%3==site && director.NightSeed==PlayerPrefs.GetInt(ReplaySeedKey,-1),
                 "Chosen night differs from the displayed, earned or saved night.");
            Vector3 n=site==0?Vector3.forward:Vector3.back;
            Vector3 at=CabinetWalls[site], front=Approach();
            Need((director.FuseFront-n).magnitude<.01f && (director.FuseTarget-(at+n*.31f+Up*1.22f)).magnitude<.025f &&
                 Free(front) && !Free(at) && Free(SpareDesk) && Free(Upper(11.5f,55)) &&
                 !Physics.Linecast(front+Up*SlicePlayer.EyeHeight,director.FuseTarget,World,QueryTriggerInteraction.Ignore),
                 "Old blocker, unsupported cabinet, blocked aisle, or stale aim at "+at);
            DirectoryLeg(PassDesk,front);
            DirectoryLeg(front,DownApproach);
            var hud=Field(director,"hud");
            var name=(string)ReplayProp(hud,"NightRoom");
            Need((int)Field(hud,"NightSite")==site && !string.IsNullOrWhiteSpace(name) &&
                 ((string)Invoke(hud,"ShiftObjective",PassDesk,1,false,false)).Contains(name) &&
                 ((string)Invoke(hud,"ShiftObjective",front,2,false,false)).Contains(name),
                 "The route marker and Shift objective name refer to different lockers.");
            string path=PatrolTrace(true);
            Need(path!=OriginalTrace,"Night Shift reused the standard directed circuit.");
            return path;
        }

        static IEnumerable<int> FindPass(bool timed,int wanted)
        {
            Phase("Find physical clues, then earn Dispatch");
            bool existingUnlock=Unlocked;
            Need(Stage=="Pass" && !director.Practice && !StoryComplete,"Missing standard entry.");
            // A timed win always moves using the live player controller. Only
            // the matrix and defeat probes use the independent Go capsule walks.
            if(!timed)CheckWorld();
            if(timed)
            {
                foreach(int t in Drive(XZ(0,13.6f)))yield return t;
                if(wanted>0)
                    foreach(int t in Drive(XZ(1,14.75f),XZ(12,15.5f),RecordFeet[1]))yield return t;
            }
            else if(wanted>0)Go(RecordFeet[1]);
            if(wanted>0)foreach(int t in ReadStory(1))yield return t;
            if(wanted==3)
            {
                if(timed)
                {
                    foreach(int t in Drive(XZ(12,18),XZ(12,23),XZ(20,23),XZ(20,33.4f),XZ(0,33.4f),RecordFeet[2]))yield return t;
                }
                else Go(RecordFeet[2]);
                foreach(int t in ReadStory(2))yield return t;
                if(timed)
                    foreach(int t in Drive(XZ(0,33.4f),XZ(-20,33.4f),XZ(-20,23),XZ(-12,23),XZ(-12,18.25f)))yield return t;
            }
            else if(timed && wanted>0)
                foreach(int t in Drive(XZ(12,16.5f),XZ(0,16.5f)))yield return t;
            if(timed)
            {
                foreach(int t in Drive(XZ(-5,17),UpApproach))yield return t;
            }
            else Go(UpApproach);
            foreach(int t in Ride(true,false))yield return t;
            if(wanted>=2)
            {
                if(timed)
                {
                    foreach(int t in Drive(Upper(-5,31),RecordFeet[0]))yield return t;
                }
                else Go(RecordFeet[0]);
                foreach(int t in ReadStory(0))yield return t;
            }
            if(timed)
            {
                foreach(int t in Drive(PassDesk))yield return t;
            }
            else
            {
                Go(Approach());
                Reject("Cabinet","Cartridge");
                Invoke(director,"LockedHint");
                Need(((string)Field(director,"notice")).Contains("Dispatch"),"Cabinet missing its pass interlock hint.");
                Go(PassDesk);
            }
            Need(director.RecordsFound==wanted && !director.SecretEnding && !director.EpilogueActive &&
                 !KnowsOrder && Stage=="Pass","Clues granted a pass, ending, or feed solution.");
            Touch("Pass","Cabinet");
            ConfirmDispatch();
            Need(KnowsOrder && director.RecordsFound==wanted && !director.SecretEnding,"Pass lost records or its relay combination.");
            Need(Unlocked==existingUnlock && Persisted==existingUnlock,"Entry or checkpoint altered the permanent unlock.");
            var goal=(Vector3)ReplayProp(director,"Goal");
            Need((goal-director.FuseTarget-Up*.32f).magnitude<.01f,"HUD not pointing to this shift's fuse.");
        }

        static Vector3[] ArchivePath()
        {
            var nodes=new List<Vector3>{Upper(0,34),Upper(0,39.6f)};
            if(director.NightSite==0)nodes.Add(Upper(-14.10f,40.75f));
            else if(director.NightSite==1)nodes.Add(Upper(8.55f,46));
            else
            {
                nodes.Add(Upper(11.5f,46));
                if(director.NightSite==2)nodes.Add(Upper(11.5f,50.85f));
            }
            nodes.Add(Approach());
            return nodes.ToArray();
        }
        static IEnumerable<int> RecoverCartridge(bool timed)
        {
            Phase("Reach the assigned cabinet, take the fuse and ride down");
            Need(Stage=="Cabinet" && Ticket.Available && KnowsOrder,"Missing pass, checkpoint or relay hint.");
            var route=ArchivePath();
            if(timed)
            {
                foreach(int t in Drive(route))yield return t;
            }
            else Go(Approach());
            Face(director.FuseTarget);
            Reject("Cartridge");
            Touch("Cabinet","Fuse");
            foreach(int t in Live(.72f))yield return t;
            Face(director.FuseTarget);
            Need(Nearby().ToString()=="Cartridge" && spare.gameObject.activeInHierarchy,"Open cabinet failed to expose its fuse.");
            if(director.NightShift && !director.Practice)
                Visible("Night-Cabinet-"+director.NightSite,spare.GetComponentInChildren<MeshRenderer>(),300);
            foreach(int t in TakeFuse())yield return t;
            if(director.NightSite==2 && !director.Practice)
            {
                float start=RunTime, walked=0f;
                while(walked<.8f)
                {
                    var before=ghost.transform.position;
                    yield return 0;
                    Need(RunTime-start<30f && !ghost.CanSeePlayer && Stage=="Breaker",
                         "Assigned patrol never resumed after the alarm.");
                    if(ghost.StateLabel=="PATROL")
                    {
                        Vector3 here=ghost.transform.position;
                        Need(ClearActor(before,here),"Ground patrol crossed a collider.");
                        walked+=(here-before).magnitude;
                    }
                }
                Debug.Log($"STORY_PATROL PASS: real patrol resumed after the alarm, moved {walked:F2}m with no sight through L2.");
            }
            if(timed)
            {
                var descend=new List<Vector3>();
                for(int j=route.Length-2;j>=0;j--)descend.Add(route[j]);
                descend.Add(Upper(5,32)); descend.Add(DownApproach);
                foreach(int t in Drive(descend.ToArray()))yield return t;
            }
            else Go(DownApproach);
            foreach(int t in Ride(false,false))yield return t;
            Need(Stage=="Breaker" && director.RevealSeen && !director.SecretEnding,"Cabinet sequence interrupted.");
        }

        static IEnumerable<int> GetCredential(bool timed)
        {
            Phase("Restore real feeds and retrieve the card");
            if(timed)
            {
                foreach(int t in Drive(XZ(4,18.25f),XZ(-12,18.25f),XZ(-12,23),XZ(-22,23),Breaker))yield return t;
            }
            else Go(Breaker);
            Touch("Switch","Sequence");
            if(!timed)
            {
                Relay(2,1); Relay(1,0);
                Need(Ticket.Available,"A wrong relay erased the earned checkpoint.");
            }
            foreach(int key in new[]{2,3,1})
            {
                if(timed)foreach(int t in Live(.24f))yield return t;
                if(key==1)Invoke(director,"EnterRelay",1);
                else Relay(key,key-1);
            }
            Need(Stage=="Keycard" && RelayStep==3 && (int)Field(Field(director,"props"),"contacts")==7 &&
                 (bool)Field(Field(director,"props"),"powered"),"Relay never switched all contacts.");
            if(timed)
            {
                foreach(int t in Drive(XZ(-20,29),XZ(-20,33.4f),XZ(20,33.4f),XZ(20,29),Card))yield return t;
            }
            else Go(Card);
            Touch("Card","Exit");
            Need(!badge.gameObject.activeInHierarchy && !director.SecretEnding && !director.EpilogueActive,
                 "Card handed out a finish without an exit.");
        }

        static IEnumerable<int> ReachDoor(bool timed,bool dock)
        {
            Phase(dock?"B1 manual shutter escape":"South gate escape");
            if(!dock)
            {
                if(timed)
                {
                    foreach(int t in Drive(XZ(22,23),XZ(12,23),XZ(12,18),XZ(1,14.75f),XZ(0,12),Gate))yield return t;
                }
                else Go(Gate);
                Need(Nearby().ToString()=="Gate" && !director.InBasement,"No south exit.");
                yield break;
            }
            if(timed)
            {
                foreach(int t in Drive(XZ(22,23),XZ(12,23),XZ(12,18),LiftPad))yield return t;
            }
            else Go(LiftPad);
            Touch("Lift","Exit");
            Need(director.InBasement && !ghost.InBasement && !Bay.Open && (Here-BasementPad).magnitude<.15f,
                 "Credential lift did not arrive in the sealed bay.");
            foreach(int t in Drive(WheelPad))yield return t;
            Touch("Crank","Exit");
            Need(!Bay.Open && Bay.Progress==0f && !Clear(B1(0,31),B1(0,32.6f)),"B1 shutter already released.");
            float held=0;
            while(!Bay.Open)
            {
                Need(Stage=="Exit" && !hero.Paused && !ghost.Paused && held<7.1f,"Interrupted B1 winding.");
                float dt=Mathf.Min(Time.deltaTime,.0667f);
                if(dt>0){Crank(dt,true);held+=dt;}
                yield return 0;
            }
            Physics.SyncTransforms();
            Need(held>=6.99f && held<7.1f && ghost.InBasement && Clear(B1(0,31),B1(0,32.6f)),
                 "Missing real-time hold, stair breach, or passable B1 shutter.");
            foreach(int t in Drive(B1(-1.35f,30.8f),LoadingPad))yield return t;
            Need(Here.z>32 && Nearby().ToString()=="LoadingExit","Failed to cross the shutter.");
        }

        static IEnumerable<int> VerifyEnding(bool dock,int wanted,bool skip,bool timed)
        {
            bool prior=Unlocked;
            bool secret=wanted==3, practice=director.Practice;
            Need(Stage=="Exit" && !director.SecretEnding && !director.EpilogueActive &&
                 director.RecordsFound==wanted && prior==Persisted,"Unexpected pre-exit reward.");
            var mount=camera.transform.parent;
            var position=camera.transform.localPosition;
            var rotation=camera.transform.localRotation;
            float fov=camera.fieldOfView;
            bool torch=((Light)Field(hero,"flash")).enabled;
            string route=dock?"B1":"South";
            Touch(dock?"LoadingExit":"Gate","Escaping");
            int frames=0;
            while(Stage=="Escaping")
            {
                Need(!director.SecretEnding && !director.EpilogueActive && Unlocked==prior && Persisted==prior &&
                     !Ticket.Available && !director.CanRetryDispatch,"Reward before an actual escape.");
                frames++;
                yield return 0;
            }
            Need(frames>=11 && Stage=="Escaped" && ExtraWin==dock && director.InBasement==dock &&
                 (dock?curtain.localPosition.y<.05f:curtain.localPosition.y>2.2f) && hero.Paused && ghost.Paused &&
                 !director.Filming && director.SecretEnding==secret && director.EpilogueActive==secret,
                 "Missing, premature or wrong ending through "+route);
            Need(Unlocked==(prior||!practice) && Persisted==Unlocked,"Wrong permanent reward for the completed shift.");
            float start=Time.unscaledTime, settled=RunTime;
            bool framed=false, signed=false;
            if(secret)
            {
                var cue=(AudioSource)Field(director,"returnSound");
                Need(cue && cue.clip && cue.clip.frequency==24000 && cue.clip.samples==144000 &&
                     cue.mute==(bool)Field(director,"muted"),"Missing ending chime, duration or mute binding.");
                Need((camera.transform.position-new Vector3(11f,1.412f,16.78f)).magnitude<.02f &&
                     !((Light)Field(hero,"flash")).enabled && Mathf.Abs(Alcove.OpenFraction-(hero.ReducedMotion?1f:0f))<.02f,
                     "Ending did not use the service lift, or reduced motion was not applied.");
                Invoke(director,"OnApplicationFocus",false);
                float stamp=(float)Field(director,"endingTime");
                for(int i=0;i<5;i++)yield return 0;
                Need((bool)Field(director,"heldEnding") && stamp==(float)Field(director,"endingTime"),
                     "The lift epilogue continued behind a focus hold.");
                Invoke(director,"OnApplicationFocus",true);
                Need((bool)Invoke(director,"EpilogueInput",true) && !(bool)Field(director,"heldEnding") && director.EpilogueActive,
                     "Return failed to resume the held lift scene.");
            }
            while(director.EpilogueActive)
            {
                float age=Time.unscaledTime-start;
                Need(age<29f && Stage=="Escaped" && RunTime==settled && !director.CanRetryDispatch &&
                     director.RecordsFound==wanted && ghost.Paused && hero.Paused && !director.ReadingRecord,
                     "The secret scene reopened play or stalled.");
                float stamp=(float)Field(director,"endingTime");
                if(!signed && stamp>=5.82f)
                {
                    CheckDocument(3);
                    StoryPhoto("Register-"+route,1440,Mathf.RoundToInt(1440f/Mathf.Max(.5f,camera.aspect)));
                    signed=true;
                }
                if(!framed && stamp>=(skip?1.20f:5.27f))
                {
                    Need(Alcove.OpenFraction>.99f,"Physical service doors never opened.");
                    StoryPhoto("Epilogue-"+route+(skip?"-Reduced":""),1440,Mathf.RoundToInt(1440f/Mathf.Max(.5f,camera.aspect)));
                    framed=true;
                    if(skip)
                    {
                        Invoke(director,"SkipEpilogue");
                        Need(!director.EpilogueActive,"Epilogue skip did not release the scene.");
                    }
                }
                yield return 0;
            }
            Need(!secret || (framed && (skip || (signed && (float)Field(director,"endingTime")>=9.19f))),
                 "The secret scene ended before its full proof or signed record.");
            Need(Alcove.OpenFraction<.01f && !Array.Exists(shells,r=>r.forceRenderingOff),
                 "Ending left the lift open or the shopper force-hidden.");
            Need(camera==Camera.main && camera.transform.parent==mount &&
                 Vector3.Distance(camera.transform.localPosition,position)<.01f &&
                 Quaternion.Angle(camera.transform.localRotation,rotation)<.2f &&
                 Mathf.Abs(camera.fieldOfView-fov)<.02f && ((Light)Field(hero,"flash")).enabled==torch &&
                 Stage=="Escaped" && !director.CanRetryDispatch && !director.ReadingRecord,
                 "The ending did not restore the original gameplay lens.");
            Debug.Log($"STORY_EXIT PASS: {route}, records={wanted}, ending={(secret?(skip?"secret-skip":"secret-natural"):"regular")}, "+
                $"mode={(director.NightShift?"Night":"Original")}, practice={practice}, unlock={Unlocked}, "+
                $"timed={timed}, time={settled:F2}s, epilogue={Time.unscaledTime-start:F2}s.");
        }

        static IEnumerable<int> EscapeStory(bool timed,bool dock,int wanted,bool skip)
        {
            int trips=rideCount;
            int startFrame=Time.frameCount;
            bool practice=director.Practice;
            if(!practice)foreach(int t in FindPass(timed,wanted))yield return t;
            else CheckWorld();
            foreach(int t in RecoverCartridge(timed))yield return t;
            foreach(int t in GetCredential(timed))yield return t;
            foreach(int t in ReachDoor(timed,dock))yield return t;
            Need(rideCount-trips==(practice?1:2) && director.RevealSeen && (!timed ||
                 (Time.frameCount-startFrame>100 && RunTime>40f && !hero.BatteryBoost && !Shops.ShortcutOpen)),
                 "The campaign missed a powered flight, true pickup or timed movement.");
            foreach(int t in VerifyEnding(dock,wanted,skip,timed))yield return t;
        }

        static IEnumerable<int> CaptureAndRetry(bool night)
        {
            int seed=director.NightSeed;
            string trace=PatrolTrace(false);
            var aim=director.FuseTarget;
            foreach(int t in FindPass(false,3))yield return t;
            foreach(int t in RecoverCartridge(false))yield return t;
            Phase("Deliberate loss: real contact, C restart and reset");
            Go(Arcade);
            // Only this loss fixture places a pursuer, in the open aisle.
            // Normal AI must acquire sight, run, make contact and cause defeat.
            PlaceActor(XZ(0,4.55f),Vector3.back);
            bool sawScare=false, chased=false;
            double until=Time.unscaledTimeAsDouble+19;
            while(Stage!="Caught")
            {
                sawScare|=Stage=="Scare";
                chased|=ghost.CanSeePlayer && ghost.StateLabel=="CHASE";
                Need(Time.unscaledTimeAsDouble<until && !director.SecretEnding && !director.EpilogueActive &&
                     Unlocked==night && Persisted==night,"Defeat was avoided or granted a reward.");
                yield return 0;
            }
            Need(sawScare && chased && director.ChaseSeen && director.CanRetryDispatch && Ticket.Available &&
                 !director.SecretEnding && !director.EpilogueActive && Persisted==night && Unlocked==night,
                 "Real contact did not leave a clean Dispatch choice.");
            foreach(int t in ReloadStory("RetryDispatch",night))yield return t;
            Need(director.Practice && director.NightShift==night && director.NightSeed==seed &&
                 (director.FuseTarget-aim).magnitude<.01f && PatrolTrace(false)==trace &&
                 Stage=="Cabinet" && !director.CanRetryDispatch && !director.SecretEnding &&
                 director.RecordsFound==0 && !director.ReadingRecord && !director.Filming,
                 "Checkpoint lost assignment or retained a record, film, reward or chase.");
            Debug.Log($"STORY_RETRY PASS: live capture after 3/3, no secret, C retained pass and assignment {seed}, cleared all records.");
        }

        static IEnumerable<int> UnlockStory()
        {
            Phase("Fresh locked profile, route markers and test isolation");
            CheckTitle(false);
            StandardStart(false);
            ReplayDirections();
            foreach(int t in CaptureAndRetry(false))yield return t;
            foreach(int t in EscapeStory(false,false,0,false))yield return t;
            Need(!Unlocked && !Persisted && Stage=="Escaped","Practice win unlocked Night Shift.");
            foreach(int t in ReloadStory("Restart",false))yield return t;
            CheckTitle(false);
            StandardStart(false);
            foreach(int t in EscapeStory(true,false,2,false))yield return t;
            Need(Unlocked && Persisted && !director.SecretEnding,"First full win did not give the ordinary ending and unlock.");
            foreach(int t in ReloadStory("Restart",true))yield return t;
            CheckTitle(true);
            Debug.Log("STORY_PROFILE PASS: first boot, pass, full-collection loss, C practice win and real 2/3 south victory; persistent only at full completion.");
        }

        static IEnumerable<int> ReplayStory()
        {
            Phase("Persisted unlock, keyboard, pointer and fresh random assignments");
            CheckTitle(true);
            if(Part==2)Debug.Log("STORY_COLD_BOOT PASS: new Unity process restored the previous process's real, fully earned escape.");
            Need(!(bool)Invoke(director,"StartNightShift",-1) && Stage=="Title","Invalid seed accepted as an alternate mode.");
            Need((bool)Invoke(director,"NightInput",true,false,Vector3.zero,1440,810),"N failed on an earned title.");
            BindRun(false);
            int last=director.NightSite;
            string first=ProbeNight();
            foreach(int t in ReloadStory("SceneProbe",true))yield return t;
            object title=Field(director,"title");
            Invoke(title,"Resize",860,960);
            var night=(Rect)ReplayProp(title,"NightPixels");
            Need((bool)Invoke(director,"TitleInput",false,true,new Vector3(night.center.x,960-night.center.y,0),860,960),
                "Real narrow-screen Night Shift click did not start a shift.");
            BindRun(false);
            Need(director.NightSite!=last && ProbeNight()!=first,"Consecutive title starts repeated a site or patrol.");
            Debug.Log("STORY_RANDOM PASS: N and primary pointer dispatcher, new cabinet and patrol on consecutive starts.");
            foreach(int t in ReloadStory("SceneProbe",true))yield return t;

            var sites=new HashSet<int>();
            var patterns=new HashSet<string>();
            var pairs=new HashSet<string>();
            for(int seed=0;seed<9;seed++)
            {
                Phase("Night Shift assignment "+seed);
                Need((bool)Invoke(director,"StartNightShift",seed) && director.NightSeed==seed,
                     "Earned deterministic title launch rejected: "+seed);
                BindRun(false);
                string trace=ProbeNight();
                sites.Add(director.NightSite);
                patterns.Add(trace);
                Need(pairs.Add(director.NightSite+":"+trace),"Repeated cabinet + directed circuit in 3x3 assignment space.");
                Debug.Log($"STORY_ASSIGNMENT PASS seed={seed}, cabinet={director.FuseTarget}, distinct circuits={patterns.Count}, " +
                          $"reachable pairs={pairs.Count}; checked every ground patrol leg, approach and return.");
                if(seed==6 || seed==1)
                {
                    // A second 3/3 ending uses reduced motion and the other
                    // door. First physically play the alternate B1 route, then
                    // independently exercise the south ending and skip.
                    bool dock=seed==6;
                    Invoke(director,"SetComfort",!dock);
                    foreach(int t in EscapeStory(dock,dock,3,!dock))yield return t;
                    foreach(int t in ReloadStory("Restart",true))yield return t;
                }
                else if(seed==2)
                {
                    foreach(int t in CaptureAndRetry(true))yield return t;
                    CheckWorld();
                    Go(Approach());
                    Touch("Cabinet","Fuse");
                    Invoke(director,"Pause",true);
                    foreach(int t in ReloadStory("PracticeLeave",true))yield return t;
                }
                else foreach(int t in ReloadStory("SceneProbe",true))yield return t;
            }
            Need(sites.Count==3 && patterns.Count==3 && pairs.Count==9,"Incomplete Night Shift assignment matrix.");
            StandardStart(true);
            ReplayDirections();
            Need(Unlocked && Persisted && !director.NightShift && !director.Practice && director.RecordsFound==0,
                 "Enter left player in replay mode or erased a permanent reward.");
            Debug.Log("STORY_MATRIX PASS: 3 distinct reachable cabinets x 3 independent directed circuits; full restart and normal Enter preserved.");
            Invoke(director,"SetComfort",false);
            foreach(int t in EscapeStory(false,false,3,false))yield return t;
            foreach(int t in ReloadStory("Restart",true))yield return t;
            CheckTitle(true);
        }

        static IEnumerable<int> PlayStoryReplay()
        {
            Phase("Bind live camera, player and cold profile");
            Directory.CreateDirectory(Dir);
            Bind();
            if(Part!=2)foreach(int t in UnlockStory())yield return t;
            if(Part!=1)foreach(int t in ReplayStory())yield return t;
        }
    }
}
