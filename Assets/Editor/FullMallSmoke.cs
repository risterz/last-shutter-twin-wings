using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LastShutter.EditorTools
{
    // Test-only driver. Enter Play Mode with graphics, no -quit, no -nographics:
    // -batchmode -executeMethod LastShutter.EditorTools.FullMallSmoke.Run
    // Walks the real CharacterController and invokes the same Nearby/Interact pair
    // used by E. Inputs are scripted; this is not a keyboard test or an FPS test.
    public static partial class FullMallSmoke
    {
        const string Deadline = "LastShutter.FullMallSmoke.Deadline";
        const int World = 1 << 8;
        const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly Vector3 Up = Vector3.up;
        static readonly Vector3 Arcade = XZ(0,-1.5f), Breaker = XZ(-22,29), Card = XZ(22,29), Gate = XZ(0,-10.5f);
        static readonly Vector3 PassDesk=Upper(-3,34.75f), SpareDesk=Upper(11.5f,53.75f);
        static readonly Vector3 UpApproach=XZ(-5,19.6f), DownApproach=Upper(5,30.3f);
        static readonly Vector3[] Locks = { XZ(4.15f,-3.5f), XZ(-26.15f,25), XZ(26.15f,25) };
        static readonly string[] WingKeys = {
            "Chagee","InsideScoop","GigiCoffee","JayaGrocer","ChickenRiceShop","SushiKing","GSC","Nandos",
            "Daiso","HarveyNorman","Sephora","AlIkhsan","SportsDirect","Machines","HM","Xiaomi"
        };
        static SliceDemo director;
        static SlicePlayer hero;
        static GhostPursuit ghost;
        static CharacterController capsule;
        static GhostRig rig;
        static Camera camera;
        static string failure;
        static Vector3 XZ(float x, float z) => new Vector3(x,0,z);
        static void Need(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
        static string Stage => Field(director,"stage").ToString();
        static object Field(object obj, string key) =>
            (obj.GetType().GetField(key, Members) ?? throw new MissingFieldException(obj.GetType().Name,key)).GetValue(obj);
        static object Invoke(object obj, string key, params object[] args) =>
            (obj.GetType().GetMethod(key, Members) ?? throw new MissingMethodException(obj.GetType().Name,key)).Invoke(obj,args);
        static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath,"../QA"));

        public static void Run()
        {
            Need(Application.isBatchMode && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null,
                "Full mall QA requires -batchmode and a graphics device.");
            PharmacySetup.Prepare();
            AudioSmoke.Run();
            SessionState.SetFloat(Deadline, (float)EditorApplication.timeSinceStartup + 800);
            Resume();
            EditorApplication.EnterPlaymode();
        }

        const string FlightOnly = "LastShutter.EscalatorProofOnly";
        public static void RunEscalatorProof()
        {
            Need(Application.isBatchMode && SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null,
                 "The escalator proof needs batch mode with real graphics.");
            PharmacySetup.Prepare();
            SessionState.SetBool(FlightOnly,true);
            SessionState.SetFloat(Deadline,(float)EditorApplication.timeSinceStartup+150f);
            Resume();
            EditorApplication.EnterPlaymode();
        }

        static IEnumerable<int> FlightProofEntry()
        {
            Phase("Fresh escalator proof scene");
            Bind();
            Directory.CreateDirectory(Dir);
            Begin();
            foreach(int t in EscalatorPressure()) yield return t;
        }

        [InitializeOnLoadMethod]
        static void Resume()
        {
            if (!Application.isBatchMode || SessionState.GetFloat(Deadline,0) <= 0) return;
            Application.logMessageReceived -= Record; Application.logMessageReceived += Record;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
        }
        static void Record(string message, string stack, LogType type)
        {
            // Same narrowly scoped editor-only Search startup defect as PharmacySmoke.
            if (type == LogType.Exception && Application.unityVersion == "6000.7.0f1" &&
                message.StartsWith("ArgumentOutOfRangeException:",StringComparison.Ordinal) &&
                stack.Contains("UnityEditor.Search.SearchDatabase") &&
                stack.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup") &&
                !stack.Contains("LastShutter.")) return;
            if (failure==null && (type==LogType.Error || type==LogType.Assert || type==LogType.Exception))
                failure = message + "\n" + stack;
        }
        static void Finish(int exit)
        {
            SessionState.SetFloat(Deadline,0);
            SessionState.SetBool(FlightOnly,false);
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= Record;
            EditorApplication.Exit(exit);
        }


        static IEnumerator<int> script;
        static double phaseTime;
        static int lastFrame, moved, rideCount, autoFrames;
        static string phase = "loading";
        static float travel;
        static MeshRenderer[] shells;
        static Transform curtain, spare, badge;
        static Vector3 park;
        static float RunTime => (float)Field(director,"elapsed");
        static Vector3 Here => hero.transform.position;
        static Vector3 Upper(float x,float z) => new Vector3(x,4,z);
        static Vector3 Flat(Vector3 at) => new Vector3(at.x,0,at.z);
        static int RelayStep => (int)Field(director,"relayStep");
        static string Hint => (string)typeof(SliceDemo).GetProperty("RelayHint",Members).GetValue(director);
        static bool KnowsOrder => !string.IsNullOrEmpty(Hint) && Hint.Replace(" ","").Contains("2/3/1");
        static void Phase(string name)
        {
            phase=name;
            phaseTime=EditorApplication.timeSinceStartup;
            Debug.Log("MALL_CHECK "+phase);
        }
        static bool testedCampaign;
        static void Tick()
        {
            try
            {
                double now=EditorApplication.timeSinceStartup;
                Need(now<SessionState.GetFloat(Deadline,0),"Play Mode deadline exceeded: "+phase);
                if (!Application.isPlaying || Time.frameCount<16 || Time.unscaledTime<.4f || Time.frameCount==lastFrame) return;
                lastFrame=Time.frameCount;
                Need(failure==null,failure);
                bool flightOnly=SessionState.GetBool(FlightOnly,false);
                if (script==null) script=(flightOnly?FlightProofEntry():Check()).GetEnumerator();
                else Need(now-phaseTime<90,"Phase timed out: "+phase);
                // Run framing checks instead of injecting gameplay input while
                // the live director has control, including mid-Drive cuts.
                if (director && CheckFilmFrame()) return;
                bool more=script.MoveNext();
                Need(failure==null,failure);
                if (more) return;
                if (flightOnly)
                {
                    Debug.Log("ESCALATOR_SMOKE PASS: live sight, both decks, obstacle routing, guarded connectors and actual contact.");
                    Finish(0);
                    return;
                }
                if (!testedCampaign)
                {
                    RequireFilmCoverage();
                    RequireShiftCoverage();
                    RequireArtCoverage();
                    RequireAtriumCoverage();
                    Need(surfaceSweepDone,"Native three-floor surface sweep did not run.");
                    testedCampaign=true;
                    script=EscalatorPressure().GetEnumerator();
                    return;
                }
                Debug.Log($"FULL_MALL_SMOKE PASS: three floors, {rideCount} live escalator trips, {autoFrames} coasting frames, " +
                          "upper pass, locked cabinet, spare, relay correction, badge, shop paths, CCTV, radio, both exits, defeat and retry.");
                Finish(0);
            }
            catch (Exception e)
            {
                string state = director && hero && ghost ? $" {Stage} at {Here}, AI {ghost.StateLabel} at {ghost.transform.position}" : "";
                Debug.LogError("FULL_MALL_SMOKE FAIL "+phase+state+": "+e);
                Finish(1);
            }
        }
        static IEnumerable<int> Check()
        {
            Phase("Scene, collision envelopes, directory, lens orientation");
            Bind();
            Directory.CreateDirectory(Dir);
            CheckWorld();
            AtriumAuditWorld();
            ArtSetup();
            // The title is an actual camera-attached world-space Canvas.
            // Isolate the old optical sign checks without changing their
            // pose, ticket/quest state or pixel orientation thresholds.
            var titleRoot=camera.transform.Find("LAST SHUTTER | title");
            Need(titleRoot && titleRoot.gameObject.activeSelf &&
                titleRoot.TryGetComponent<Canvas>(out var titleCanvas) &&
                titleCanvas.renderMode==RenderMode.WorldSpace && titleCanvas.worldCamera==camera,
                "Expected the original dedicated world-space title layer.");
            bool titleWasVisible=titleRoot.gameObject.activeSelf;
            try
            {
                titleRoot.gameObject.SetActive(false);
                CameraProof();
            }
            finally { titleRoot.gameObject.SetActive(titleWasVisible); }
            Need(titleRoot.gameObject.activeInHierarchy,"Sign proof did not restore the live title.");
            // Complete the title and compiler-frame GPU work first. Do not
            // stall a real, audio-synchronised opening on the stock audit.
            yield return 0;
            yield return 0;
            Begin();
            Phase("Opening locks and lockers");
            Need((Here-XZ(0,-7)).magnitude<.11f && (park-XZ(8,15.5f)).magnitude<.15f && Free(park),
                "Unexpected starting positions.");
            Need(Physics.Linecast(camera.transform.position,rig.EyeLine.position,World,QueryTriggerInteraction.Ignore),
                "Opening camera looks straight at the parked actor.");
            Need(Nearby().ToString()=="None","Unexpected spawn pickup.");
            Reject("Cartridge","Switch","Card","Gate");
            foreach (int t in ClosingChecks()) yield return t;
            foreach (int t in ArtQuietProof()) yield return t;
            Phase("Retail sightlines and every stock removal mask");
            StockSmoke.AuditCurrent(director,camera);
            SurfaceProof();
            Phase("Opening locks and lockers");
            Shot("Unity-ClearSpawn",camera.transform.position+camera.transform.forward);
            Locked(Arcade);
            Reject("Cartridge");
            Shot("Unity-ClearAisle",camera.transform.position+Vector3.forward);
            Locked(Gate);
            Locked(Breaker);
            Locked(Card);
            foreach (Vector3 target in Locks)
            {
                Go(target);
                Touch("Locker","Pass");
                Need(hero.Hidden && !capsule.enabled && (Here-target).magnitude<1.15f,"Bad locker entry at "+target);
                Touch("Leave","Pass");
                Need(!hero.Hidden && capsule.enabled && (Here-target).magnitude<.13f,"Bad locker exit at "+target);
            }
            Quiet();
            Debug.Log("MALL_START PASS: unarmed, no direct spawn or pharmacy pickup, all three lockers and late objectives tested.");
            Go(XZ(0,15.55f));
            Shot("Unity-Escalators",new Vector3(0,2.9f,24));
            foreach(int t in AtriumProof()) yield return t;
            Go(XZ(-5,16.5f));
            Shot("Unity-UpApproach",new Vector3(-5,3.22f,24));
            Go(UpApproach);
            foreach(int tick in Ride(true,true)) yield return tick;
            Go(Upper(-5,31));
            Shot("Unity-UpperLookingBack",new Vector3(-5,1.25f,20.5f));
            AtriumUpperProof();
            UpperProof();
            Go(Upper(-.7f,38));
            Shot("Unity-UpperGallery",new Vector3(-3,6,46));
            Go(Upper(4,43));
            Shot("Unity-UpperStores",new Vector3(11,6,49));
            Go(SpareDesk);
            Need(Nearby().ToString()!="Cartridge","Unsecured fuse before checkout.");
            Reject("Cabinet","Cartridge");
            Invoke(director,"LockedHint");
            Need(((string)Field(director,"notice")).Contains("Dispatch"),"Missing locked-cabinet clue.");
            Quiet();

            Phase("In-world clue, pass, cabinet, visible cartridge");
            Go(Upper(-4.65f,35));
            var notice=Station("Diagram","Notice");
            Need(notice && notice.enabled && notice.gameObject.activeInHierarchy,"Missing in-world relay diagram.");
            Visible("Unity-RelayClue",notice,14000);
            Go(PassDesk);
            Shot("Unity-UpperConsole",new Vector3(-3,5.25f,36));
            Touch("Pass","Cabinet");
            Need(KnowsOrder && ((string)Field(director,"notice")).Contains(Hint) &&
                !((Transform)Field(Field(director,"props"),"pass")).gameObject.activeInHierarchy,
                "Pass retained or feed order not shown to the player.");
            ConfirmDispatch();
            Reject("Pass","Cabinet","Cartridge");
            Go(Upper(11.5f,51.5f));
            Shot("Unity-CabinetApproach",new Vector3(11.5f,5.2f,55));
            Go(SpareDesk);
            Reject("Cartridge");
            Touch("Cabinet","Fuse");
            float unlock=RunTime;
            while (RunTime-unlock<.70f) { Quiet(); yield return 0; }
            Need(Nearby().ToString()=="Cartridge","The cabinet opened without a reachable cartridge.");
            Visible("Unity-UpperFuse",spare.GetComponentInChildren<MeshRenderer>(),300);
            Go(Upper(11.5f,51.5f));
            Reject("Cartridge");
            Go(SpareDesk);
            foreach(int clip in TakeFuse()) yield return clip;

            // Separate loss fixture: align the ground pursuer under the upstairs
            // player, then in a direct, unobstructed line of sight on the ground.
            // Only fixture positioning, never an AI state, hit or game-state edit.
            Phase("Cross-floor isolation");
            Go(Upper(0,34));
            PlaceActor(XZ(0,34),Vector3.back);
            float testStart=RunTime;
            while (RunTime-testStart<3.55f)
            {
                yield return 0;
                Need(Stage=="Breaker" && !ghost.CanSeePlayer && ghost.StateLabel!="CHASE" &&
                    Mathf.Abs(ghost.transform.position.y)<.1f && (bool)Field(ghost,"armed"),
                    "Ghost saw or caught the player through the upper slab.");
                Need((float)Field(director,"danger")<.01f,"False threat indicator through floor.");
            }
            Debug.Log("MALL_FLOORS PASS: isolated upper player from an armed ground ghost directly beneath them.");
            Go(DownApproach);
            Shot("Unity-DownApproach",new Vector3(5,1.6f,20.5f));
            foreach(int tick in Ride(false,true)) yield return tick;
            Phase("Wrong order, distance locks, paused input");
            Go(Arcade);
            Reject("Cartridge");
            Locked(Card);
            Go(Breaker);
            Relay(2,0,"Breaker");
            Touch("Switch","Sequence");
            Need(Nearby().ToString()=="Relay" && KnowsOrder,"Missing breaker panel or lost relay clue.");
            Go(XZ(-21.4f,28.25f));
            Shot("Unity-RelayPanel",new Vector3(-21.5f,1.28f,30));
            Go(Breaker);
            Relay(1,0); Relay(2,1); Relay(1,0);
            Relay(2,1);
            Go(XZ(-22,25)); Relay(3,1);
            Go(Breaker); Relay(1,0);
            Need((int)Field(Field(director,"props"),"contacts")==0,"Wrong relay left an energized switch.");
            Invoke(director,"SetMap",true);
            Need(hero.Paused && ghost.Paused,"Map failed to pause relay entry.");
            Relay(2,0);
            Invoke(director,"SetMap",false);
            Locked(Card);
            Relay(2,0);
            Locked(Gate);
            Need(badge && badge.gameObject.activeInHierarchy && curtain.localPosition.y<.05f,
                "Premature reward after incorrect or remote relay input.");
            Go(Breaker);
            Relay(2,1); Relay(3,2); Relay(3,0);
            Debug.Log("MALL_LOCKS PASS: wrong first/middle/final relay inputs recovered; out-of-reach, paused and stale actions rejected.");

            Phase("Direct pursuit across the arcade, then a detour around live seating");
            Go(Arcade);
            PlaceActor(XZ(0,4.55f),Vector3.back);
            bool chase=false;
            float began=RunTime;
            Vector3 previous=ghost.transform.position;
            while (ghost.transform.position.z>-.14f)
            {
                yield return 0;
                Vector3 p=ghost.transform.position;
                Need(Stage=="Sequence" && RunTime-began<14f && Mathf.Abs(p.x)<.5f,
                     "Ghost blocked or forced off the open aisle at "+p);
                Need((p-previous).magnitude<.48f && ClearActor(previous,p),"AI tunnel or abrupt jump at "+p);
                previous=p;
                if (!chase && ghost.CanSeePlayer && ghost.StateLabel=="CHASE")
                {
                    Need(!Physics.Linecast(camera.transform.position,rig.EyeLine.position,World,QueryTriggerInteraction.Ignore),
                        "Pursuer never visible to the player.");
                    Shot("Unity-Pursuit",rig.EyeLine.position-Up*.45f);
                    chase=true;
                }
            }
            Need(chase && director.ChaseSeen && !director.Filming,
                 "No visible pursuit across the aisle or first chase cut.");

            // Continue testing a true low obstacle: the Style wing banquette.
            // Sight must work above it even though a straight pursuit cannot.
            var stance=XZ(16.5f,23.5f);
            var start=XZ(16.5f,28.5f);
            Go(stance);
            PlaceActor(start,Vector3.back);
            Need(!Clear(start,stance) &&
                 !Physics.Linecast(camera.transform.position,rig.EyeLine.position,World,QueryTriggerInteraction.Ignore),
                 "Missing banquette collision or sightline.");
            bool detour=false, tracking=false, sawBodyReplan=false;
            previous=ghost.transform.position;
            began=RunTime;
            while (!detour || ghost.transform.position.z>25.05f)
            {
                yield return 0;
                Vector3 p=ghost.transform.position;
                Need(Stage=="Sequence" && RunTime-began<16f,"Could not circle banquette: "+p);
                Need((p-previous).magnitude<.48f && ClearActor(previous,p),"AI jump by banquette at "+p);
                previous=p;
                float dx=Mathf.Max(0,Mathf.Abs(p.x-16.6f)-1.75f), dz=Mathf.Max(0,Mathf.Abs(p.z-25.5f)-.43f);
                Need(dx*dx+dz*dz>=.275f*.275f,"Ghost penetrated the banquette.");
                detour |= Mathf.Abs(p.x-16.6f)>1.98f && Mathf.Abs(p.z-25.5f)<.42f;
                tracking |= ghost.CanSeePlayer && ghost.StateLabel=="CHASE";
                if (!sawBodyReplan && ghost.CanSeePlayer && ghost.Detouring)
                {
                    Shot("Shift-Bench",rig.EyeLine.position-Up*.45f);
                    sawBodyReplan=true;
                }
            }
            Need(tracking && detour && sawBodyReplan,"No sustained pursuit around a low obstacle.");
            Debug.Log("MALL_CHASE PASS: direct pursuit across the open aisle and collision-safe detour around a bench.");

            foreach(int t in TallWallChecks()) yield return t;
            foreach(int t in FootstepChecks()) yield return t;

            Phase("Witnessed locker entry, capture and real restart");
            Go(Locks[1]);
            Touch("Locker","Sequence");
            Need(hero.Hidden && ghost.StateLabel!="WITNESSED","The ghost saw through a wall.");
            // A shopper approaching an already occupied locker must not
            // learn its contents. Compare with the identical witnessed stance.
            PlaceActor(Locks[1]+Vector3.right*2,Vector3.left);
            float secret=RunTime;
            while(RunTime-secret<1.75f)
            {
                yield return 0;
                Need(Stage=="Sequence" && hero.Hidden && !ghost.CanSeePlayer &&
                    ghost.StateLabel!="WITNESSED" && ghost.StateLabel!="OPENING LOCKER" &&
                    !(bool)Field(director,"forcedOpen"),"Unseen locker exposed its occupant.");
            }
            Touch("Leave","Sequence");
            PlaceActor(Locks[1]+Vector3.right*2,Vector3.left);
            Touch("Locker","Sequence");
            Need(hero.Hidden && ghost.StateLabel=="WITNESSED","Directly witnessed entry was forgotten.");
            bool forced=false,scare=false;
            while (Stage!="Caught")
            {
                forced |= ghost.StateLabel=="OPENING LOCKER" && (float)Field(director,"doorProgress")>.18f;
                scare |= Stage=="Scare";
                yield return 0;
            }
            Need(forced && scare && hero.Paused && ghost.Paused,"Missing forced opening, scare or defeat.");
            Need(director.ChaseSeen && !director.Filming && filmChases==1,
                 "Locker entry replayed the film or concealed a lethal capture.");
            Debug.Log("MALL_LOCKER PASS: unseen entry safe, observed entry followed by forced door, scare, defeat.");
            Need(director.CanRetryDispatch && Ticket.Available,"No earned practice option after locker loss.");
            var prior=SceneManager.GetActiveScene();
            Invoke(director,"Restart");
            while (SceneManager.GetActiveScene()==prior || !Object.FindAnyObjectByType<SliceDemo>()) yield return 0;
            Bind();
            Begin();
            Need(capsule.enabled && !hero.Hidden && RelayStep==0 && !KnowsOrder && spare && badge.gameObject.activeInHierarchy,
                "Retry retained an item, clue, hidden state or puzzle progress.");
            Debug.Log("MALL_RETRY PASS: fresh scene, lives, items, objective, threat and relay reset.");
            foreach(int tick in TimedEscape()) yield return tick;
            foreach(int tick in ExtendedChecks()) yield return tick;
        }

        // In this run the actual pursuer, stamina, gravity, animation, damage and
        // interactions all run at normal game time. No fixture moves, controller
        // jumps, forced stages, time scaling or disabled AI are permitted here.
        static IEnumerable<int> TimedCard()
        {
            Phase("Timed replay: pharmacy to escalator");
            Need((Here-XZ(0,-7)).magnitude<.11f,"Not at the start of the aisle.");
            bool movesDuringPA=false;
            foreach(int t in Drive(XZ(0,13.6f)))
            {
                movesDuringPA|=Opening.Active && Here.z>-6.8f && !hero.Paused;
                Need(Mathf.Abs(Here.x)<.1f && Stage=="Pass" && Nearby().ToString()=="None",
                     "Deflected or prompted on the straight spawn route at "+Here);
                yield return t;
            }
            Need(Here.z>13.25f && movesDuringPA && Opening.Seconds>2 && Opening.GateHeight<.05f,
                 "Failed to cross the entry arch while the closing announcement was live.");
            movingOpenings++;
            Debug.Log($"SPAWN_WALK PASS: straight from (0,-7) to {Here} without pickups or detours.");
            foreach(int t in Drive(XZ(-5,17),UpApproach)) yield return t;
            foreach(int t in Ride(true,false)) yield return t;
            Phase("Timed replay: upper gallery and stores");
            foreach(int t in Drive(Upper(-5,31),PassDesk)) yield return t;
            Touch("Pass","Cabinet");
            Need(KnowsOrder,"Missing clue on replay.");
            foreach(int t in Drive(Upper(0,34),Upper(0,39.6f),Upper(11.5f,46),SpareDesk))
            yield return t;
            Touch("Cabinet","Fuse");
            float open=RunTime;
            while (RunTime-open<.7f) yield return 0;
            foreach(int clip in TakeFuse()) yield return clip;
            foreach(int t in Drive(Upper(11.5f,46),Upper(0,39.6f),Upper(0,34),Upper(5,32),DownApproach))
            yield return t;
            foreach(int t in Ride(false,false)) yield return t;
            Phase("Timed replay: west breaker, north link and east kiosk");
            foreach(int t in Drive(XZ(4,18.25f),XZ(-12,18.25f),XZ(-12,23),XZ(-22,23),Breaker))
            yield return t;
            Touch("Switch","Sequence");
            foreach(int key in new[]{2,3,1})
            {
                float delay=RunTime;
                while (RunTime-delay<.24f) yield return 0;
                if (key==1) Invoke(director,"EnterRelay",key);
                else Relay(key,key-1);
            }
            Need(Stage=="Keycard" && RelayStep==3 && (int)Field(Field(director,"props"),"contacts")==7 &&
                (bool)Field(Field(director,"props"),"powered"),"Relay did not restore power.");
            foreach(int t in Drive(XZ(-20,29),XZ(-20,33.4f),XZ(20,33.4f),XZ(20,29),Card))
            yield return t;
            Touch("Card","Exit");
            Need(!badge.gameObject.activeInHierarchy,"Badge mesh remained after pickup.");
        }

        static IEnumerable<int> TimedEscape()
        {
            float start=RunTime;
            int ticks=0;
            foreach(int t in TimedCard()) { ticks++; yield return t; }
            Need(!ExtraWin && !hero.BatteryBoost && !Shops.ShortcutOpen && !Cctv.Viewing &&
                 !Cctv.RadioOn && !director.InBasement,"Unrequested optional objective in the standard run.");
            Phase("Timed replay: active escape to the south shutter");
            foreach(int t in Drive(XZ(22,23),XZ(12,23),XZ(12,18),XZ(1,14.75f),XZ(0,12),Gate)) { ticks++; yield return t; }
            Touch("Gate","Escaping");
            while (Stage=="Escaping") yield return 0;
            Need(Stage=="Escaped" && !ExtraWin && !director.InBasement && curtain && curtain.localPosition.y>2.2f,"Shutter did not open into a true victory.");
            Need(!director.Filming && director.RevealSeen && !Cctv.Viewing,
                 "Front gate retained a camera lock or lost the reveal.");
            Need(rideCount==4 && autoFrames>40 && ticks>100 && RunTime-start>20,
                "Missing live movement samples in the winning playthrough.");
            Shot("Unity-OpenShutter",new Vector3(0,2.20f,-11.9f));
            Debug.Log($"MALL_ROUTE PASS: unmodified win, {ticks} gameplay frames, {RunTime-start:F2} game seconds. " +
                      $"Independent obstacle probes: {moved} capsule moves / {travel:F1} m.");
        }

        // Feed direction and sprint to the same movement routine that keyboard
        // input uses. Disable only its duplicate Update sampling while scripted;
        // restore Update before boarding so the free ride is entirely automatic.
        static IEnumerable<int> Drive(params Vector3[] route)
        {
            Need(hero.enabled && !hero.Paused && !ghost.Paused,"Inactive input at route start.");
            var move=typeof(SlicePlayer).GetMethod("MovePlayer",Members);
            Need(move!=null,"Missing normal player locomotion.");
            hero.enabled=false;
            try
            {
                for (int i=0;i<route.Length;i++)
                {
                    Vector3 target=route[i];
                    bool last=i==route.Length-1;
                    float legStart=RunTime;
                    float max=4f+Vector3.Distance(Here,target)/2f;
                    for (;;)
                    {
                        Vector3 delta=Flat(target-Here);
                        if (delta.magnitude<(last ? .18f : .44f)) break;
                        Need(!hero.Paused && !hero.Hidden && !ghost.Paused && capsule.enabled &&
                            Mathf.Abs(Here.y-target.y)<.21f && RunTime-legStart<max,"Blocked or caught en route to "+target);
                        hero.transform.rotation=Quaternion.LookRotation(delta.normalized);
                        float dt=Mathf.Min(.0667f,Time.deltaTime);
                        if(dt>0) move.Invoke(hero,new object[]{delta.normalized,delta.magnitude>1.35f,dt});
                        yield return 0;
                    }
                }
                // Release the controls before E, including residual braking.
                float stop=RunTime;
                while (RunTime-stop<.13f)
                {
                    Need(!hero.Paused && !ghost.Paused,"Interrupted while braking.");
                    float dt=Mathf.Min(.0667f,Time.deltaTime);
                    if (dt>0) move.Invoke(hero,new object[]{Vector3.zero,false,dt});
                    yield return 0;
                }
                Need((Here-route[route.Length-1]).magnitude<.29f,"Missed normal walking endpoint.");
            }
            finally { if (hero) hero.enabled=true; }
        }
        static IEnumerable<int> Ride(bool up,bool inspect)
        {
            Phase((inspect?"Fixture":"Timed replay")+(up?": west ascent":": east descent"));
            var machine=Escalator.Current;
            Vector3 entry=up?Escalator.UpBottom:Escalator.DownTop;
            Vector3 exit=up?Escalator.UpTop:Escalator.DownBottom;
            Vector3 forward=up?Vector3.forward:Vector3.back;
            float sign=up?1f:-1f;
            Need(machine && machine.Powered && machine.TreadMesh && !hero.Paused && !ghost.Paused && hero.enabled,
                "Escalator or rider not operational.");
            Need(Mathf.Abs(Here.x-entry.x)<.29f && Mathf.Abs(Here.y-entry.y)<.16f,
                "Not at the boarding lane: "+Here);
            // Only the short boarding approach is walked. No displacement is
            // applied from the first part of the slope through disembarkation.
            hero.transform.rotation=Quaternion.LookRotation(forward);
            float entered=RunTime;
            hero.enabled=false;
            try
            {
                while (Vector3.Dot(Here-entry,forward)<.32f)
                {
                    Need(RunTime-entered<2.8f && !hero.Paused,"Controller cannot step onto the lane.");
                    float dt=Mathf.Min(.0667f,Time.deltaTime);
                    if (dt>0) Invoke(hero,"MovePlayer",forward,false,dt);
                    yield return 0;
                }
            }
            finally { if (hero) hero.enabled=true; }
            Vector3 previous=Here;
            float start=RunTime;
            float originPhase=machine.Phase;
            bool paused=false, animated=false, midpoint=false;
            int samples=0;
            Vector3[] treadStart=machine.TreadMesh.vertices;
            while (Vector3.Dot(Here-exit,forward)<.20f)
            {
                yield return 0;
                Vector3 p=Here;
                float progress=Vector3.Dot(p-entry,forward);
                Need(hero.enabled && !hero.Paused && capsule.enabled && !ghost.Paused && RunTime-start<15,
                    "Unpowered, stalled or caught on escalator at "+p);
                Need((p-previous).magnitude<.5f && sign*(p.z-previous.z)>-.035f && sign*(p.y-previous.y)>-.11f &&
                    Mathf.Abs(p.x-entry.x)<.34f && Mathf.Abs(p.y-Escalator.Profile(p.z))<.24f,
                    "Jump, drop, drift or reverse travel: "+previous+" to "+p);
                previous=p; samples++;
                if (RunTime-start>.5f) Need(hero.GroundDistanceThisFrame<.0001f,"Free ride counted as walking.");
                if (up) Quiet();
                else if (p.y>1.25f)
                    Need(Stage=="Breaker" && (!ghost.CanSeePlayer ||
                         (GhostFlag("SeesRider") && RiderRay(p))),"False sight or capture on first descent.");
                if (!animated && Mathf.Abs(originPhase-machine.Phase)>.10f)
                {
                    Vector3[] treadNow=machine.TreadMesh.vertices;
                    int n=Math.Min(treadStart.Length,treadNow.Length);
                    for (int k=0;k<n;k++)
                        if ((treadNow[k]-treadStart[k]).sqrMagnitude>.00001f) { animated=true; break; }
                }
                if (!midpoint && progress>3.65f && progress<5.3f)
                {
                    midpoint=true;
                    if (inspect)
                    {
                        Shot(up?"Unity-UpRide":"Unity-DownRide",exit+Up*1.2f+forward*2);
                        float mark=machine.Phase, clock=RunTime;
                        Vector3 still=Here;
                        Invoke(director,up?"SetMap":"Pause",true);
                        for (int frame=0;frame<4;frame++)
                        {
                            yield return 0;
                            Need(hero.Paused && ghost.Paused && (Here-still).magnitude<.001f &&
                                Mathf.Abs(mark-machine.Phase)<.0001f && Mathf.Abs(RunTime-clock)<.001f,
                                "Opening map or pause did not freeze the ride.");
                        }
                        Invoke(director,up?"SetMap":"Pause",false);
                        Need(!hero.Paused && !ghost.Paused,"Could not resume on moving stairs.");
                        paused=true;
                    }
                }
            }
            Need(animated && midpoint && (!inspect || paused) && samples>=12 && Mathf.Abs(Here.y-exit.y)<.13f,
                "Incomplete ride, tread animation, freeze/resume or landing.");
            // Ensure the body actually leaves the ramp and rests on the deck.
            float settle=RunTime;
            while (RunTime-settle<.42f) yield return 0;
            Need(Vector3.Dot(Here-exit,forward)>.17f && Mathf.Abs(Here.y-exit.y)<.13f &&
                !Escalator.IsRiding(Here) && capsule.isGrounded,"No stable walk-off at "+Here);
            autoFrames+=samples; rideCount++;
            Debug.Log($"MALL_RIDE PASS: {(up?"UP":"DOWN")} {entry} to {Here}; {samples} hands-off frames / {RunTime-start:F2}s; " +
                      $"animated treads, settled on foot, freeze/resume={paused}.");
        }
        static void CheckBody(bool active)
        {
            Need(shells.Length==51 && !Array.Exists(shells,r=>!r ||
                (r.enabled && r.gameObject.activeInHierarchy && !r.forceRenderingOff)!=active),
                active ? "The complete Blender rig did not appear." : "An idle ghost mesh could be visible before the fuse.");
            Need(!rig.GetComponentInChildren<Collider>(),"Unexpected ghost collider.");
        }

        static bool GhostFlag(string name) => (bool)typeof(GhostPursuit).GetProperty(name,Members).GetValue(ghost);
        static Vector3 FlightFeet(float x,float z) => new Vector3(x,Escalator.Profile(z)+.021f,z);
        static bool RiderRay(Vector3 p)
        {
            Vector3 actor=ghost.transform.position;
            Vector3 eye=actor+Up*1.87f, d=p-actor;
            Vector3 shoulder=new Vector3(d.z,0,-d.x).normalized*.165f, chest=p+Up*1.46f;
            return !Physics.Linecast(eye,p+Up*SlicePlayer.EyeHeight,World,QueryTriggerInteraction.Ignore) ||
                   !Physics.Linecast(eye,chest+shoulder,World,QueryTriggerInteraction.Ignore) ||
                   !Physics.Linecast(eye,chest-shoulder,World,QueryTriggerInteraction.Ignore);
        }

        static void RiderFixture(Vector3 p)
        {
            capsule.enabled=false;
            hero.transform.SetPositionAndRotation(p,Quaternion.LookRotation(Vector3.back));
            capsule.enabled=true;
            Physics.SyncTransforms();
        }

        static void FlightStep(Vector3 earlier, int side)
        {
            Vector3 p=ghost.transform.position;
            Need((p-earlier).magnitude<.40f && ClearActor(earlier,p),
                "Pursuer clipped or warped on the track: "+earlier+" to "+p);
            if (GhostFlag("OnFlight"))
                Need(Mathf.Abs(p.x-side*Escalator.LaneX)<.04f &&
                     Mathf.Abs(p.y-Escalator.Profile(p.z))<.032f &&
                     // The lower comb is flat. The connector begins within
                     // .035m of its .24m ground approach, before real ascent.
                     p.z>=Escalator.BottomZ-.28f && p.z<=Escalator.TopZ+.47f,
                     "Body left its physical lane/support: "+p);
        }

        static void ContinuityStep(ref Vector3 prior, int lane)
        {
            FlightStep(prior,lane);
            prior=ghost.transform.position;
            Need(Stage=="Pass" && !director.ChaseSeen && !director.Filming,
                 "Escalator continuation started an early film or ignored the armed fixture's grace.");
        }

        static IEnumerable<int> EscalatorPressure()
        {
            Phase("Escalator sight: opaque screen and visible west rider");
            Need(Stage=="Pass" && !director.Practice && !director.Filming && !director.ChaseSeen,
                 "Final campaign reset did not leave a clean fixture.");
            // Establish a known sighting; from here the *ghost* is never
            // repositioned while following the real player over either comb.
            PlaceActor(XZ(-5,18.7f),Vector3.forward);
            ghost.SetArmed(true);
            hero.enabled=false;
            var panel=new GameObject("QA | solid landing screen"){layer=8};
            try
            {
                RiderFixture(FlightFeet(-5,24.7f));
                panel.transform.position=new Vector3(-5,2.70f,22.25f);
                panel.AddComponent<BoxCollider>().size=new Vector3(4.90f,5.40f,.22f);
                Physics.SyncTransforms();
                float began=RunTime;
                do
                {
                    yield return 0;
                    Need(Stage=="Pass" && !RiderRay(Here) && !ghost.CanSeePlayer && !GhostFlag("OnFlight"),
                         "Acquired a rider behind a solid screen.");
                } while (RunTime-began<.35f);

                panel.SetActive(false);
                PlaceActor(XZ(-5,18.7f),Vector3.forward);
                Need(RiderRay(Here),"Clear west escalator fixture has no sightline.");
                began=RunTime;
                Vector3 previous=ghost.transform.position;
                float westMax=previous.y;
                int climbingFrames=0;
                bool followed=false;
                while(ghost.transform.position.z<22.55f)
                {
                    yield return 0;
                    Vector3 old=previous;
                    ContinuityStep(ref previous,-1);
                    Need(RunTime-began<4f,"Visible rider did not draw pursuit.");
                    followed |= ghost.CanSeePlayer && GhostFlag("SeesRider") && ghost.StateLabel=="CHASE" &&
                        Vector3.Dot(ghost.transform.forward,Vector3.forward)>.85f && (ghost.LastKnown-Here).magnitude<.08f;
                    if(previous.y>old.y+.0001f) climbingFrames++;
                    westMax=Mathf.Max(westMax,previous.y);
                }
                Need(followed && climbingFrames>=4 && westMax>.55f && GhostFlag("OnFlight"),
                     "No sustained physical west ascent under visible pursuit.");
                Shot("Unity-Escalator-Pursuit",rig.EyeLine.position-Up*.16f);

                Phase("Escalator landing: live west rider dismounts, ghost continues into L2");
                float westRiderStart=Here.z;
                began=RunTime;
                bool topTrack=false, sawDismounted=false;
                int airborneBacktracks=0, upperFrames=0;
                while(previous.z<30.52f)
                {
                    // Feet move by the real controller and actual powered
                    // support; force no displacement, pose or input on AI.
                    if(Here.z<31.84f)
                        Escalator.Move(capsule,Vector3.forward*2.7f,Time.deltaTime);
                    yield return 0;
                    Vector3 old=previous;
                    ContinuityStep(ref previous,-1);
                    Need(RunTime-began<6.0f,"Ghost retreated or stalled at the west comb.");
                    topTrack |= GhostFlag("OnFlight") && previous.z>28.47f && previous.y>3.85f;
                    if(GhostFlag("OnFlight") && previous.z<old.z-.028f) airborneBacktracks++;
                    sawDismounted |= Here.z>Escalator.TopZ+.4f && ghost.CanSeePlayer &&
                        !GhostFlag("SeesRider") && (ghost.LastKnown-Here).magnitude<.075f;
                    if(!GhostFlag("OnFlight") && previous.y>3.95f) upperFrames++;
                }
                Need(topTrack && sawDismounted && airborneBacktracks==0 && upperFrames>=4 &&
                     Here.z-westRiderStart>6f && Mathf.Abs(Here.y-4f)<.12f &&
                     ghost.CanSeePlayer && ghost.StateLabel=="CHASE" && GhostFlag("GroundedWithPlayer") &&
                     Vector3.Dot(ghost.transform.forward,Vector3.forward)>.8f,
                     "The upper handoff lost a visible target or did not become real L2 pursuit.");
                Shot("Unity-Escalator-Landing-Chase",rig.EyeLine.position-Up*.10f);
                Debug.Log($"ESCALATOR_WEST PASS: opaque blocker rejected, {climbingFrames} rising frames, " +
                          $"rider dismounted at {Here}, continuous comb crossing and L2 chase at {previous}.");

                Phase("Level 2 pursuit: real furniture detour, corner memory and slab isolation");
                Vector3 left=Upper(-7.25f,45f), right=Upper(-.75f,45f);
                ghost.SetArmed(false);
                RiderFixture(right);
                PlaceActor(left,Vector3.right);
                ghost.SetArmed(true);
                Need(Free(right) && RiderRay(Here) && !ClearActor(left,right),
                     "L2 dais fixture did not present real visible low cover.");
                previous=left;
                bool detour=false;
                float north=0f;
                began=RunTime;
                while(previous.x < -1.70f)
                {
                    yield return 0;
                    ContinuityStep(ref previous,-1);
                    north=Mathf.Max(north,Mathf.Abs(previous.z-45f));
                    detour |= ghost.Detouring && ghost.CanSeePlayer;
                    Need(!GhostFlag("OnFlight") && Mathf.Abs(previous.y-4f)<.03f && RunTime-began<7.2f,
                         "Visible target could not draw a real L2 route around the dais.");
                }
                Need(detour && north>2.17f && ghost.CanSeePlayer,
                     "The L2 pursuer did not sweep a grounded path around the physical dais.");
                Shot("Unity-Upper-Pursuit",rig.EyeLine.position-Up*.10f);

                ghost.SetArmed(false);
                Vector3 visible=Upper(-4.5f,34.9f), aroundCorner=Upper(-4.5f,37.55f);
                RiderFixture(visible);
                PlaceActor(Upper(-4.5f,31.45f),Vector3.forward);
                ghost.SetArmed(true);
                began=RunTime;
                while(!ghost.CanSeePlayer)
                {
                    yield return 0;
                    Need(RunTime-began<.45f,"Dispatch memory fixture never acquired visible L2 player.");
                }
                Vector3 remembered=ghost.LastKnown;
                Need((remembered-visible).magnitude<.075f && Free(aroundCorner),
                     "Wrong live starting observation at the Dispatch partition.");
                RiderFixture(aroundCorner);
                previous=ghost.transform.position;
                Vector3 memoryStart=previous;
                began=RunTime;
                do
                {
                    yield return 0;
                    ContinuityStep(ref previous,-1);
                    Need(!RiderRay(Here) && !ghost.CanSeePlayer && (Here-previous).magnitude>.96f,
                         "Dispatch's opaque partition leaked sight or a reachable grab.");
                    Need((ghost.LastKnown-remembered).magnitude<.075f && (ghost.LastKnown-Here).magnitude>1.8f &&
                         ghost.StateLabel=="LAST SEEN",
                         "The last real sight was discarded or replaced by an unseen position.");
                } while(RunTime-began<.51f);
                Need(previous.z-memoryStart.z>.50f, "No movement toward remembered upper-floor evidence.");

                var opposite=XZ(Here.x,Here.z);
                RiderFixture(opposite);
                began=RunTime;
                do
                {
                    yield return 0;
                    ContinuityStep(ref previous,-1);
                    Need(!ghost.CanSeePlayer && !GhostFlag("CaptureSurface") && !GhostFlag("OnFlight") &&
                         Mathf.Abs(previous.y-4f)<.03f && (ghost.LastKnown-remembered).magnitude<.075f,
                         "The mall slab exposed the player or erased the upper investigation.");
                } while(RunTime-began<.33f);
                Debug.Log($"ESCALATOR_L2 PASS: {north:F2}m dais detour; Dispatch corner memory kept at {remembered}; " +
                          "opaque L2 deck did not leak ground position or contact.");

                Phase("Escalator return: east rider descends, ghost follows to the ground");
                ghost.SetArmed(false);
                RiderFixture(Upper(5,30.7f));
                var eastStart=Upper(5,32.75f);
                PlaceActor(eastStart,Vector3.back);
                ghost.SetArmed(true);
                began=RunTime;
                previous=eastStart;
                bool eastTrack=false, groundSight=false;
                int lowerFrames=0;
                while(previous.z>19.70f || Here.z>19.58f)
                {
                    if(Here.z>19.48f)
                        Escalator.Move(capsule,Vector3.back*2.12f,Time.deltaTime);
                    yield return 0;
                    ContinuityStep(ref previous,1);
                    Need(RunTime-began<8.2f,"Ghost lost the live east descent or failed the lower handoff.");
                    eastTrack |= GhostFlag("OnFlight") && GhostFlag("SeesRider") &&
                                 previous.y<3.1f && previous.y>.34f;
                    groundSight |= Here.z<Escalator.BottomZ-.42f && ghost.CanSeePlayer &&
                                  !GhostFlag("SeesRider");
                    if(!GhostFlag("OnFlight") && previous.y<.05f) lowerFrames++;
                }
                Need(eastTrack && groundSight && lowerFrames>=4 && ghost.CanSeePlayer &&
                     ghost.StateLabel=="CHASE" && GhostFlag("GroundedWithPlayer") &&
                     Here.z<19.59f && Mathf.Abs(Here.y)<.12f,
                     $"East handoff missing (lane sight={eastTrack}, ground sight={groundSight}, ground samples={lowerFrames}, " +
                     $"observation={ghost.StateLabel}, hero={Here}, ghost={previous}).");
                Debug.Log($"ESCALATOR_RETURN PASS: physical L2→G traversal, clear lower comb, pursuit continued at {previous}.");
            }
            finally
            {
                panel.SetActive(false);
                Object.Destroy(panel);
                hero.enabled=true;
            }

            Phase("Escalator contact: independent east lane, powered descent and real grab");
            ghost.SetArmed(false);
            RiderFixture(XZ(5,18.7f));
            PlaceActor(XZ(5,18.7f),Vector3.forward);
            ghost.SetArmed(true);
            // Wait out the real arming period at a known stable stance
            // before modeling a subsequent chase. The campaign exercised
            // the actual first cut and reaction grace without intervention.
            float ready=RunTime;
            while ((float)Field(ghost,"grace")>.005f)
            {
                yield return 0;
                Need(Stage=="Pass" && RunTime-ready<4.0f,"Arming head start stalled.");
            }
            Need((ghost.transform.position-XZ(5,18.7f)).magnitude<.035f,
                 "Pursuer moved before the live east boarding fixture.");
            typeof(GhostPursuit).GetProperty("FirstPursuit",Members).SetValue(ghost,null);
            RiderFixture(FlightFeet(5,24.7f));
            float start=RunTime, riderStart=Here.z;
            Vector3 prior=ghost.transform.position;
            bool sight=GhostFlag("SeesRider"), movedUp=GhostFlag("OnFlight") && prior.y>.18f;
            while(Stage=="Pass")
            {
                yield return 0;
                var p=ghost.transform.position;
                FlightStep(prior,1);
                prior=p;
                Need(RunTime-start<5.5f && Here.z>Escalator.BottomZ+.58f &&
                     Mathf.Abs(Here.y-Escalator.Profile(Here.z))<.18f,"No genuine east-lane contact during descent.");
                sight |= GhostFlag("SeesRider") && ghost.CanSeePlayer;
                movedUp |= GhostFlag("OnFlight") && p.y>.18f;
            }
            Need(Stage=="Scare" && sight && movedUp && riderStart-Here.z>.55f && ghost.StateLabel=="CAUGHT" &&
                 GhostFlag("CaptureSurface") && (Here-prior).magnitude<=.97f &&
                 Mathf.Abs(Here.y-prior.y)<=.435f && ClearActor(prior,Here) &&
                 !Physics.Linecast(prior+Up*.82f,Here+Up*.82f,World,QueryTriggerInteraction.Ignore),
                 "East-lane capture was not a genuine, reachable body contact.");
            float ride=riderStart-Here.z, gap=(Here-prior).magnitude;
            float since=Time.unscaledTime;
            while(Stage=="Scare")
            {
                yield return 0;
                Need(Time.unscaledTime-since<2.5f,"Escalator capture never reached the real loss screen.");
            }
            Need(Stage=="Caught" && hero.Paused && ghost.Paused,"Ride capture did not stop gameplay.");
            Debug.Log($"ESCALATOR_EAST PASS: rider coasted {ride:F2}m, pursuer climbed the same lane, " +
                      $"unobstructed {gap:F2}m contact and genuine game over.");
        }

        static void Bind(bool resume=false)
        {
            director = Object.FindAnyObjectByType<SliceDemo>();
            Need(director && director.Practice==resume && Stage==(resume ? "Cabinet" : "Title"),
                 "No fresh title/authorized practice scene or a setup fault.");
            camera = Camera.main;
            hero = director.GetComponentInChildren<SlicePlayer>();
            ghost = director.GetComponentInChildren<GhostPursuit>();
            rig = director.GetComponentInChildren<GhostRig>();
            Need(camera && hero && ghost && rig && rig.Ready && rig.EyeLine &&
                rig.GetComponentsInChildren<MeshRenderer>().Length == 51 &&
                GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset, "Incomplete live scene, FBX ghost, or URP.");
            capsule = hero.GetComponent<CharacterController>();
            Need(capsule && capsule.enabled && !hero.Hidden,"Missing player body.");
            curtain = Array.Find(director.GetComponentsInChildren<Transform>(),t=>t.name=="Roller curtain");
            Need(curtain && curtain.localPosition.y < .05f,"Closed shutter missing.");
            Physics.SyncTransforms();
        }
        static object Nearby() { Physics.SyncTransforms(); return Invoke(director,"Nearby"); }
        static void Touch(string expected, string next)
        {
            object point = Nearby();
            Need(point.ToString()==expected,$"{Stage}: expected {expected} at {hero.transform.position}, found {point}");
            Invoke(director,"Interact",point);
            Physics.SyncTransforms();
            Need(Stage == next,expected+" led to "+Stage+" instead of "+next);
            if(expected=="Gate" || expected=="LoadingExit")
                Need(!Ticket.Available && !director.CanRetryDispatch,"Escaping kept a dispatch ticket.");
        }
        static void Locked(Vector3 p)
        {
            Go(p);
            Need(Nearby().ToString()=="None",Stage+": a later objective unlocked early at "+p);
        }

        static MeshRenderer Station(string station,string part)
        {
            var root=Array.Find(director.GetComponentsInChildren<Transform>(true),
                t=>t.name=="Night Works | "+station);
            Need(root && root.Find(part),"Missing "+station+"/"+part);
            return root.Find(part).GetComponent<MeshRenderer>();
        }
        static void Begin()
        {
            ResetFilmChecks();
            Need(!director.Practice && !director.CanRetryDispatch && !Ticket.Available,
                 "Fresh title retained a checkpoint.");
            Invoke(director,"BeginRun");
            CheckOpeningStart();
            Need(Stage=="Pass" && !KnowsOrder && RelayStep==0,"Invalid first objective or leaked order.");
            var props=Field(director,"props");
            badge=(Transform)Field(props,"keycard");
            spare=(Transform)Field(props,"fuse");
            Need(spare && spare.position.y>4f && spare.position.z>50 && spare.gameObject.activeInHierarchy &&
                badge && badge.gameObject.activeInHierarchy && badge.GetComponentsInChildren<MeshRenderer>().Length>1,
                "Missing relocated fuse or keycard.");
            Need(!(bool)Field(props,"powered"),"Breaker already on at start.");
            foreach(var t in director.GetComponentsInChildren<Transform>())
                if (string.Equals(t.name,"fuse",StringComparison.OrdinalIgnoreCase))
                    Need(t.position.z>12.5f,"An active pharmacy fuse remains: "+t.position);
            park=ghost.transform.position;
            shells=rig.GetComponentsInChildren<MeshRenderer>(true);
            Invoke(director,"SetMap",true);
            Need((bool)Field(director,"mapOpen") && hero.Paused && ghost.Paused,"Map does not hold the chase.");
            Invoke(director,"SetMap",false);
            Need(!(bool)Field(director,"mapOpen") && !hero.Paused && !ghost.Paused,"Cannot resume from map.");
            Quiet();
        }
        static void Quiet()
        {
            Need((Stage=="Pass" || Stage=="Cabinet" || Stage=="Fuse") && !hero.Paused &&
                !ghost.Paused && ghost.StateLabel=="WAITING" && !ghost.CanSeePlayer &&
                !(bool)Field(ghost,"armed") && (float)Field(director,"danger")<.001f,
                "Early threat, audio or suspended simulation.");
            Need((ghost.transform.position-park).sqrMagnitude<.0001f && !ghost.GetComponent<AudioSource>().isPlaying,
                "Movement or pursuit audio before pickup.");
            CheckBody(false);
        }
        static IEnumerable<int> TakeFuse()
        {
            Quiet();
            Need(KnowsOrder,"Pass order lost before pickup.");
            Touch("Cartridge","Breaker");
            Need(director.Filming && director.RevealSeen && !director.ChaseSeen &&
                 !spare.gameObject.activeInHierarchy,"The actual fuse pickup failed to start the reveal.");
            yield return 0;
            Need(!director.Filming && !hero.Paused && !ghost.Paused && director.RevealSeen &&
                 !director.ChaseSeen,"Incomplete reveal or chase while on L2.");
            Need(!spare.gameObject.activeInHierarchy && (bool)Field(ghost,"armed") && !ghost.CanSeePlayer,
                "Pickup did not remove the spare and arm the ground threat.");
            Need((ghost.transform.position-park).magnitude<.01f,"Actor warped at pickup.");
            CheckBody(true);
            Reject("Cartridge","Switch");
            Debug.Log("MALL_PICKUP PASS: upper spare removed, distant ground pursuer armed without warp.");
        }
        static void Reject(params string[] actions)
        {
            object actual=Nearby();
            foreach (string action in actions)
            {
                string before=Stage;
                Need(actual.ToString()!=action,"Unlocked stale action "+action+" at "+Here);
                Invoke(director,"Interact",Enum.Parse(actual.GetType(),action));
                Need(Stage==before,"Stale "+action+" changed "+before+" to "+Stage);
            }
        }
        static void Relay(int number,int progress,string expect="Sequence")
        {
            Invoke(director,"EnterRelay",number);
            Need(Stage==expect && RelayStep==progress,$"Relay mismatch: {Stage} progress {RelayStep}, expected {expect} {progress}");
            Need(!(bool)Field(Field(director,"props"),"powered"),"Premature power-on.");
        }
        static void PlaceActor(Vector3 p,Vector3 face)
        {
            Need(Free(p),"Invalid loss-test actor stance "+p);
            ghost.transform.SetPositionAndRotation(p,Quaternion.LookRotation(face));
            Physics.SyncTransforms();
        }
        static bool ClearActor(Vector3 from,Vector3 to)
        {
            Vector3 delta=to-from;
            return !Physics.CheckCapsule(to+Up*.40f,to+Up*1.53f,.275f,World,QueryTriggerInteraction.Ignore) &&
                (delta.sqrMagnitude<.000001f || !Physics.CapsuleCast(from+Up*.40f,from+Up*1.53f,.275f,
                    delta.normalized,delta.magnitude,World,QueryTriggerInteraction.Ignore));
        }
        // Every POV proof is rendered from the real player's eye with the normal
        // field of view. Only aim is scripted, and restored immediately after.
        static Color32[] Shot(string file,Vector3 aim)
        {
            var eye=camera.transform;
            Vector3 at=eye.position;
            Quaternion look=eye.rotation;
            float fov=camera.fieldOfView, aspect=camera.aspect;
            RenderTexture target=camera.targetTexture;
            Need((at-Here-Up*SlicePlayer.EyeHeight).magnitude<.04f && Mathf.Abs(fov-66)<.1f,
                "Not a gameplay camera: "+file);
            Texture2D frame=null;
            try
            {
                frame=Render(at,aim,fov,1440,810);
                if (!string.IsNullOrEmpty(file))
                {
                    ArtObserve(file,frame.width,frame.height);
                    Save(frame,file+".png");
                }
                return frame.GetPixels32();
            }
            finally
            {
                if(frame) Object.DestroyImmediate(frame);
                eye.SetPositionAndRotation(at,look);
                camera.aspect=aspect; camera.targetTexture=target; camera.fieldOfView=fov;
            }
        }
        static void Visible(string file,MeshRenderer surface,int minimum)
        {
            Need(surface && surface.enabled && surface.gameObject.activeInHierarchy &&
                !surface.forceRenderingOff && surface.sharedMaterial.shader.isSupported,"Missing surface on "+file);
            Vector3 center=surface.bounds.center;
            var normal=Shot(file,center);
            Color32[] hidden;
            try { surface.forceRenderingOff=true; hidden=Shot(null,center); }
            finally { surface.forceRenderingOff=false; }
            int changed=0, darkest=765, brightest=0;
            for (int i=0;i<normal.Length;i++)
            {
                var a=normal[i]; var b=hidden[i];
                if (Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b)<=28) continue;
                changed++;
                darkest=Math.Min(darkest,Tone(a)); brightest=Math.Max(brightest,Tone(a));
            }
            Need(changed>=minimum && brightest-darkest>60,
                $"Missing, obscured or flat {file}: {changed} actual target pixels; contrast {brightest-darkest}.");
            Debug.Log($"MALL_VISIBLE PASS: {file} contributes {changed} pixels at normal FOV.");
        }

        // Independent half-metre capsule flood fills for both storeys. Neither
        // the guide path nor ghost data is reused for walking these probes.
        const int Width=133, Height=140, Count=Width*Height;
        static readonly bool[][] open={new bool[Count],new bool[Count]};
        static readonly int[] back=new int[Count], fifo=new int[Count];
        static readonly int[] delta={1,-1,Width,-Width};
        static Vector3 Node(int i,int level) => new Vector3((i%Width-66)*.5f,level*4,(i/Width-25)*.5f);
        static int Index(Vector3 p) => Mathf.RoundToInt(p.x*2)+66+(Mathf.RoundToInt(p.z*2)+25)*Width;
        static bool Free(Vector3 p) => Physics.Raycast(p+Up*.22f,Vector3.down,.34f,World,QueryTriggerInteraction.Ignore)
            && !Physics.CheckCapsule(p+Up*.38f,p+Up*1.48f,.322f,World,QueryTriggerInteraction.Ignore);
        static bool Clear(Vector3 a,Vector3 b)
        {
            var path=b-a;
            return path.sqrMagnitude<.00001f ||
                !Physics.CapsuleCast(a+Up*.38f,a+Up*1.48f,.31f,path.normalized,path.magnitude,World,QueryTriggerInteraction.Ignore);
        }
        static void CheckWorld()
        {
            for(int level=0;level<2;level++)
            for(int i=0;i<Count;i++)
            {
                var p=Node(i,level);
                if (level==0 ? p.z>38 : p.z<29.5f || Mathf.Abs(p.x)>16) continue;
                open[level][i]=Free(p);
            }
            foreach(float x in new[]{-27.75f,-12f,12f,27.75f})
                Need(Free(XZ(x,20)) && Clear(XZ(x,19),XZ(x,21)),"Blocked wing entrance x="+x);
            Need(Free(XZ(0,12.5f)) && Clear(XZ(0,11.5f),XZ(0,13.5f)),"Pharmacy-to-mall aperture blocked.");
            Need(Clear(XZ(-10,34),XZ(10,34)) && Free(XZ(0,34)),"Northern crossover blocked.");
            Need(!Clear(XZ(0,-10),XZ(0,-13)),"Shutter lacks a collider.");
            Need(Clear(XZ(0,-7),XZ(0,13.6f)) &&
                !Physics.CheckBox(new Vector3(0,.86f,0),new Vector3(2.12f,.84f,.68f),
                    Quaternion.identity,World,QueryTriggerInteraction.Collide),"Starting aisle obstructed.");
            foreach (var t in director.GetComponentsInChildren<Transform>(true))
                Need(t.name!="Pharmacy counter" && t.name!="Pharmacy - Counter stock",
                     "Obsolete fixture present: "+t.name);
            Need(Free(Upper(0,34)) && Clear(Upper(0,37),Upper(0,39.5f)) &&
                Physics.Linecast(XZ(0,34)+Up*1.7f, Upper(0,34)+Up*1.7f,World,QueryTriggerInteraction.Ignore),
                "No separated decks or obstructed upper threshold.");
            foreach(float side in new[]{-1f,1f})
            {
                Need(!Clear(XZ(side*4,6),XZ(side*8,6)),"Pharmacy outer wall leak.");
                Need(!Clear(XZ(side*30,29),XZ(side*35,29)),"Wing outer wall leak.");
                Need(!Clear(XZ(side*12,35),XZ(side*12,40)),"North wall leak.");
                Need(!Clear(Upper(side*5.8f,33),Upper(side*8,33)),"Open upper balcony edge.");
                Need(!Clear(Upper(side*15,46),Upper(side*17,46)),"Upper wing side leak.");
            }
            Need(!Clear(Upper(0,56),Upper(0,58)),"Upper rear boundary leak.");
            var invalid=new List<Vector3>{Arcade};
            Need(!GhostPursuit.TryMapRoute(Arcade,PassDesk,invalid) && invalid.Count==0,
                 "Map returned an impossible straight cross-floor route.");
            DirectoryLeg(XZ(0,-7),XZ(0,13.6f));
            DirectoryLeg(XZ(0,13.6f),UpApproach);
            DirectoryLeg(Upper(-5,30.3f),PassDesk);
            DirectoryLeg(PassDesk,SpareDesk);
            DirectoryLeg(SpareDesk,DownApproach);
            DirectoryLeg(XZ(5,19.6f),Breaker);
            DirectoryLeg(Breaker,Card);
            DirectoryLeg(Card,XZ(0,-10.9f));
            Debug.Log("MALL_WORLD PASS: sealed decks, upper threshold, four wing entrances, pharmacy portal, north link and eight same-storey map routes.");
        }
        static void DirectoryLeg(Vector3 from,Vector3 to)
        {
            var path=new List<Vector3>();
            Need(GhostPursuit.TryMapRoute(from,to,path) && path.Count>=2 &&
                (path[0]-from).magnitude<.05f && (path[path.Count-1]-to).magnitude<.30f,
                "No map route: "+from+" to "+to);
            for(int j=1;j<path.Count;j++)
                Need(Mathf.Abs(path[j].y-to.y)<.06f &&
                    !Physics.Linecast(path[j-1]+Up*.8f,path[j]+Up*.8f,World,QueryTriggerInteraction.Ignore),
                    "Map directs through a wall or another storey: "+path[j-1]+" to "+path[j]);
        }
        static void Go(Vector3 goal)
        {
            var here=Here;
            int level=goal.y>2 ? 1:0;
            Need(Mathf.Abs(here.y-goal.y)<.14f && capsule.enabled && !hero.Hidden,
                 "No flat walk from "+here+" to "+goal);
            here.y=goal.y;
            int start=Index(here), end=Index(goal);
            Need(start>=0 && start<Count && end>=0 && end<Count && open[level][start] && open[level][end] && Free(goal),
                "Blocked route endpoint "+here+" / "+goal);
            Array.Clear(back,0,Count);
            int take=0, put=1; fifo[0]=start; back[start]=-1;
            while(take<put && back[end]==0)
            {
                int n=fifo[take++];
                foreach(int d in delta)
                {
                    int v=n+d;
                    if(v<0 || v>=Count || !open[level][v] || back[v]!=0 || Mathf.Abs(v%Width-n%Width)>1 ||
                        !Clear(Node(n,level),Node(v,level))) continue;
                    back[v]=n+1; fifo[put++]=v;
                }
            }
            Need(back[end]!=0,"No capsule path from "+here+" to "+goal);
            var reverse=new List<Vector3>();
            for(int k=end;k!=start;k=back[k]-1) reverse.Add(Node(k,level));
            StepTo(Node(start,level));
            for(int i=reverse.Count-1;i>=0;i--) StepTo(reverse[i]);
            StepTo(goal);
            Physics.SyncTransforms();
        }
        static void StepTo(Vector3 target)
        {
            var at=Here;
            var path=Flat(target-at);
            if(path.sqrMagnitude<.0001f) return;
            int n=Mathf.CeilToInt(path.magnitude/.22f);
            for(int i=0;i<n;i++) { capsule.Move(path/n-Up*.02f); moved++; }
            Need(Mathf.Abs(Here.y-target.y)<.125f && Flat(Here-target).magnitude<.10f,
                 "CharacterController blocked from "+at+" towards "+target+" at "+Here);
            travel+=path.magnitude;
        }
        // Use exactly the in-scene URP Game camera. No Photoshop/texture-only
        // substitutes: orientation tests sample the output from SubmitRenderRequest.
        static void CameraProof()
        {
            Transform t=camera.transform;
            var position=t.position; var rotation=t.rotation;
            float fov=camera.fieldOfView, aspect=camera.aspect;
            var oldTarget=camera.targetTexture;
            try
            {
                var renderers=director.GetComponentsInChildren<MeshRenderer>();
                var exit=Array.Find(renderers,r=>r.name=="KELUAR");
                var sign=Resources.Load<Texture2D>("ExitWayfinding");
                Need(exit && exit.enabled && sign && exit.sharedMaterial.GetTexture("_BaseMap")==sign &&
                    exit.sharedMaterial.GetTexture("_EmissionMap")==sign, "KELUAR panel or front texture is missing.");
                var bound=exit.bounds;
                Need((bound.center-new Vector3(0,2.63f,-11.536f)).magnitude<.06f &&
                    Mathf.Abs(bound.size.x-1.23f)<.02f && Mathf.Abs(bound.size.y-.297f)<.02f, "Unexpected exit sign face.");
                var from=new Vector3(0,2.63f,-8.5f);
                var image=Render(from,bound.center,20,1440,810);
                try
                {
                    Save(image,"Unity-KELUAR.png");
                    CheckOrientation(image,sign,Vector3.Distance(from,bound.center),1.23f,.297f,20,"KELUAR",true);
                }
                finally { Object.DestroyImmediate(image); }
                Debug.Log("MALL_EXIT PASS: submitted +Z face, visible KELUAR matches upright non-mirrored artwork.");
                var wings=Array.FindAll(renderers,r=>r.name.StartsWith("Wing sign - ",StringComparison.Ordinal));
                Need(wings.Length==16,"Expected 16 new wing signs, found "+wings.Length);
                var arts = new HashSet<Texture2D>();
                // Check self-lit branding without the torch washing out close-ups.
                var flash=(Light)Field(hero,"flash");
                bool wasLit=flash.enabled;
                var sheet=new Texture2D(1696,1696,TextureFormat.RGB24,false);
                flash.enabled=false;
                try
                {
                    for (int i=0;i<16;i++)
                    {
                        int side=i<8?-1:1, row=i%8;
                        string key=WingKeys[i];
                        var face=Array.Find(wings,r=>r.name=="Wing sign - "+key);
                        var tex=Resources.Load<Texture2D>("WingStores/"+key);
                        Need(face && face.enabled && tex && arts.Add(tex) && tex.width==1200 && tex.height==256 &&
                             face.sharedMaterial.GetTexture("_BaseMap")==tex && face.sharedMaterial.shader.isSupported,
                             "Missing, distorted or mismatched wing art: "+key);
                        var center=row<5 ? new Vector3(side*(10+5*row),3.38f,37.76f)
                            : new Vector3(side*32.76f,3.38f,new[]{23.3f,29f,34.7f}[row-5]);
                        var inward=row<5 ? Vector3.back : Vector3.right*(-side);
                        Need((center-face.bounds.center).magnitude<.08f,"Wrong wing store bay: "+key);
                        // Third bay is behind a structural pylon. Keep the same
                        // framing from the clear aisle between the pylon and shop.
                        float distance=row==2 ? 1.22f : 4.42f;
                        float boardFoV=2*Mathf.Atan(4.42f*Mathf.Tan(8*Mathf.Deg2Rad)/distance)*Mathf.Rad2Deg;
                        var board=Render(center+inward*distance,center,boardFoV,848,212);
                        try
                        {
                            try { CheckOrientation(board,tex,distance,4.03f,.86f,boardFoV,key,false); }
                            catch { Save(board,"Debug-sign-"+key+".png"); throw; }
                            sheet.SetPixels32((i/8)*848,(7-row)*212,848,212,board.GetPixels32());
                        }
                        finally { Object.DestroyImmediate(board); }
                    }
                    sheet.Apply(false,false);
                    Save(sheet,"Unity-WingStores.png");
                }
                finally { flash.enabled=wasLit; Object.DestroyImmediate(sheet); }
                Debug.Log("MALL_STORES PASS: all 16 wing signs carry distinct source-matched images in their physical bays.");
                foreach (int side in new[]{-1,0,1})
                {
                    Vector3 start=side==0 ? new Vector3(0,1.7f,13.35f) : new Vector3(side*12,1.8f,21.4f);
                    Vector3 aim=side==0 ? new Vector3(0,2.5f,23.5f) : new Vector3(side*21,2.5f,32);
                    var scene=Render(start,aim,65,1440,810);
                    try { Save(scene,side<0?"Unity-CinemaWalk.png":side>0?"Unity-StyleAndTech.png":"Unity-Concourse.png"); }
                    finally { Object.DestroyImmediate(scene); }
                }
            }
            finally
            {
                t.SetPositionAndRotation(position,rotation);
                camera.fieldOfView=fov; camera.targetTexture=oldTarget; camera.aspect=aspect;
            }
        }
        static Texture2D Render(Vector3 at, Vector3 toward, float fov, int width, int height)
        {
            var old = RenderTexture.active;
            var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            try
            {
                camera.fieldOfView=fov;
                camera.aspect=(float)width/height;
                camera.transform.SetPositionAndRotation(at,Quaternion.LookRotation(toward-at,Up));
                var req=new RenderPipeline.StandardRequest{ destination=target };
                Need(RenderPipeline.SupportsRenderRequest(camera,req),"Active URP camera rejected render request.");
                RenderPipeline.SubmitRenderRequest(camera,req);
                RenderTexture.active=target;
                var result=new Texture2D(width,height,TextureFormat.RGB24,false);
                result.ReadPixels(new Rect(0,0,width,height),0,0);
                result.Apply(false,false);
                return result;
            }
            finally { RenderTexture.active=old; RenderTexture.ReleaseTemporary(target); }
        }
        static void Save(Texture2D image,string name)
        {
            string file=Path.Combine(Dir,name);
            File.WriteAllBytes(file,image.EncodeToPNG());
            var pixels=image.GetPixels32();
            int low=765, high=0, pink=0;
            for (int i=0;i<pixels.Length;i+=97)
            {
                var p=pixels[i]; int brightness=Tone(p);
                low=Math.Min(low,brightness); high=Math.Max(high,brightness);
                if(p.r>210 && p.b>210 && p.g<20) pink++;
            }
            Need(high-low>50 && pink<pixels.Length/1000,"Blank or broken shader in "+file);
        }
        static int Tone(Color32 p)=>p.r+p.g+p.b;
        static void CheckOrientation(Texture2D frame,Texture2D source,float distance,float width,float height,
                                     float fov,string label,bool strict)
        {
            var png=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                Need(ImageConversion.LoadImage(png,File.ReadAllBytes(AssetDatabase.GetAssetPath(source))),
                     "Unable to read "+label+" art");
                var targets=frame.GetPixels32(); var refs=png.GetPixels32();
                float px=frame.height/(2f*distance*Mathf.Tan(fov*.5f*Mathf.Deg2Rad));
                double x=0, y=0, xx=0, yy=0;
                var cross=new double[4];
                const int cols=180,rows=44,n=cols*rows;
                for(int j=0;j<rows;j++)
                for(int i=0;i<cols;i++)
                {
                    float u=(i+.5f)/cols,v=(j+.5f)/rows;
                    int a=(int)(png.width*u), b=(int)(png.height*v);
                    int c=(int)(frame.width*.5f+(u-.5f)*width*px);
                    int d=(int)(frame.height*.5f+(v-.5f)*height*px);
                    int sample=Tone(targets[d*frame.width+c]), original=Tone(refs[b*png.width+a]);
                    x+=sample; y+=original; xx+=sample*sample; yy+=original*original;
                    cross[0]+=sample*original;
                    cross[1]+=sample*Tone(refs[b*png.width+png.width-1-a]);
                    cross[2]+=sample*Tone(refs[(png.height-1-b)*png.width+a]);
                    cross[3]+=sample*Tone(refs[(png.height-1-b)*png.width+png.width-1-a]);
                }
                double scale=Math.Sqrt(Math.Max(0,xx-x*x/n)*Math.Max(0,yy-y*y/n));
                Need(scale>1,"No contrast in "+label);
                for(int k=0;k<4;k++) cross[k]=(cross[k]-x*y/n)/scale;
                double flip=Math.Max(cross[1],Math.Max(cross[2],cross[3]));
                Debug.Log($"MALL_PROJECTION {label}: upright {cross[0]:F3}, mirrored {cross[1]:F3}, inverted {cross[2]:F3}, rotated {cross[3]:F3}");
                Need(cross[0]>.80 && cross[0]>flip+(strict ? .05 : .015),
                     "Reversed, upside-down or obscured board: "+label);
            }
            finally { Object.DestroyImmediate(png); }
        }
    }
}

