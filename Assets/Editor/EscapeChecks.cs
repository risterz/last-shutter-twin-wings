using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Editor only. Run through FullMallSmoke.Run with -batchmode and graphics.
// A fixture may use Go/PlaceActor to create an adverse condition. The two
// complete escape runs never move an actor, force a flag or skip a mission leg.
namespace LastShutter.EditorTools
{
    public static partial class FullMallSmoke
    {
        static SecurityCctv Cctv => (SecurityCctv)Field(director,"cctv");
        static ShopAccess Shops => (ShopAccess)Field(director,"shops");
        static LoadingBay Bay => (LoadingBay)Field(director,"bay");
        static bool ExtraWin => (bool)Field(director,"bayEscaped");
        static float Cooldown => (float)Field(director,"lureCooldown");
        static readonly Vector3 ScreenPad=XZ(23.58f,28.64f), LiftPad=XZ(11,14.35f);
        static readonly Vector3 RadioPad=XZ(33.98f,21.54f), BatteryPad=XZ(35.05f,24.43f);
        static readonly Vector3 LatchPad=XZ(-8.15f,4.45f), LatchLook=new Vector3(-9.14f,1.27f,4.45f);
        static Vector3 B1(float x,float z) => new Vector3(x,-6f,z);
        static readonly Vector3 BasementPad=B1(0,14), WheelPad=B1(-2.83f,30), LoadingPad=B1(0,33.5f);
        static void Face(Vector3 point)
        {
            hero.transform.rotation=Quaternion.LookRotation(Flat(point-Here));
            camera.transform.rotation=Quaternion.LookRotation(point-camera.transform.position);
            Physics.SyncTransforms();
        }
        static IEnumerable<int> Live(float interval)
        {
            float until=RunTime+interval;
            while (RunTime<until)
            {
                Need(!ghost.Paused && Stage!="Scare" && Stage!="Caught","Interrupted live wait "+phase);
                yield return 0;
            }
        }
        static void Monitor(int direction=0,bool radio=false,bool close=false) =>
            Invoke(director,"MonitorInput",direction,radio,close);
        static void Crank(float dt,bool held) => Invoke(director,"TickCrank",dt,held);

        static IEnumerable<int> FreshScene(string reason)
        {
            Phase("Reload: "+reason);
            Need(Stage=="Caught" || Stage=="Escaped" ||
                (director.Practice && Stage=="Breaker" && (bool)Field(director,"paused")),
                "Invalid restart point");
            var oldScene=SceneManager.GetActiveScene();
            var oldEye=camera;
            var oldLens=Cctv.Lens;
            var oldSurface=Cctv.Surface;
            Invoke(director,"Restart");
            while (SceneManager.GetActiveScene()==oldScene || !Object.FindAnyObjectByType<SliceDemo>()) yield return 0;
            yield return 0;
            Bind(); Begin();
            Need(!oldEye && !oldLens && (!oldSurface || !oldSurface.IsCreated()),"Previous-scene lens or target survived retry.");
            Need(!ExtraWin && !director.InBasement && !ghost.InBasement && !hero.BatteryBoost &&
                 !Shops.BatteryTaken && !Shops.ShortcutOpen && !Bay.Open && Bay.Progress==0f &&
                 !Cctv.Viewing && !Cctv.RadioOn && Cooldown<=0f,"Leaked shop, radio, monitor or loading state.");
            // B1 is culled (including its colliders) while unoccupied. Check
            // its actual interlock object here; sweep it again after travel.
            var gate=(BoxCollider)Field(Bay,"interlock");
            Need(!Clear(XZ(-8.15f,3.10f),XZ(-10.4f,3.10f)) && gate && gate.enabled &&
                 !gate.gameObject.activeInHierarchy,
                "Retry left a shortcut or loading shutter open.");
            Cameras(false);
            Debug.Log("ESCAPE_RESET PASS: "+reason);
        }

        static void Cameras(bool openFeed)
        {
            var listeners=director.GetComponentsInChildren<AudioListener>(true);
            Need(camera && Camera.main==camera && camera.enabled && !camera.targetTexture &&
                 listeners.Length==1 && listeners[0].enabled && listeners[0].gameObject==camera.gameObject,
                 "CCTV stole the main output or created a second audio listener.");
            var feed=Cctv;
            Need(feed.Viewing==openFeed,"CCTV ownership mismatch.");
            foreach (var cam in director.GetComponentsInChildren<Camera>(true))
                Need(cam==camera || (cam==feed.Lens && !cam.enabled && !cam.CompareTag("MainCamera") &&
                    !cam.GetComponent<AudioListener>()),"Unexpected active, tagged or listening extra camera.");
            if(openFeed)
                Need(hero.Paused && !ghost.Paused && capsule.enabled && !hero.Hidden && feed.Lens &&
                     feed.Surface && feed.Surface.IsCreated() && feed.Surface.width==512 && feed.Surface.height==288,
                     "Camera mode paused the chase, unlocked motion or did not create its dedicated target.");
            else
                Need((!feed.Lens || !feed.Lens.targetTexture) && (!feed.Surface || !feed.Surface.IsCreated()),
                    "Closed camera retained a target.");
        }

        // Inspect pixels submitted by the running monitor itself. The test
        // never calls Lens.Render, Feed.Tick, SubmitRenderRequest or Open.
        static Color32[] emptyShop;
        static Color32[] MonitorFrame(int index)
        {
            Cameras(true);
            var old=RenderTexture.active;
            var rt=Cctv.Surface;
            Texture2D snapshot=null;
            try
            {
                RenderTexture.active=rt;
                snapshot=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                snapshot.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                snapshot.Apply(false,false);
                Save(snapshot,"Unity-CCTV-"+index+".png");
                return snapshot.GetPixels32();
            }
            finally { RenderTexture.active=old; if(snapshot)Object.DestroyImmediate(snapshot); }
        }
        static IEnumerable<int> MonitorChecks()
        {
            Phase("Live camera channels, cycle, comfort, map and focus interlocks");
            Go(ScreenPad);
            bool reduced=hero.ReducedMotion;
            Invoke(director,"SetComfort",true);
            Face(Cctv.EyePoint);
            var origin=Here;
            var lens=Cctv;
            int first=lens.Samples;
            Touch("Cctv","Pass");
            Cameras(true);
            var channel=lens.Channel;
            var rt=lens.Surface;
            var input=lens.Lens;
            var labels=new HashSet<string>();
            var prior=new List<Color32[]>();
            for(int i=0;i<6;i++)
            {
                if(i>0) { first=lens.Samples; Monitor(1); }
                Need(labels.Add(lens.Channel) && !string.IsNullOrWhiteSpace(lens.Channel),"Duplicate or missing channel.");
                float start=RunTime;
                while(lens.Samples<=first)
                {
                    Need(RunTime-start<1.4f,"Live CCTV channel did not render: "+lens.Channel);
                    yield return 0;
                }
                Need(lens.Lens==input && lens.Surface==rt && (Here-origin).sqrMagnitude<.0001f,
                     "Cycling spawned another camera, another render target, or moved the operator.");
                var frame=MonitorFrame(i);
                Need(!lens.SubjectVisible,"Dormant actor leaked into CCTV.");
                if(lens.ChannelIndex==1) emptyShop=frame;
                foreach(var other in prior)
                {
                    int changed=0;
                    for(int j=0;j<frame.Length;j+=13)
                        if(Math.Abs(Tone(frame[j])-Tone(other[j]))>18) changed++;
                    Need(changed>frame.Length/13/100,"Repeated static CCTV image: "+lens.Channel);
                }
                prior.Add(frame);
            }
            Monitor(1);
            Need(lens.Channel==channel,"Forward channel wrap failed.");
            Monitor(-1); Need(lens.Channel!=channel,"Reverse channel wrap failed.");
            Monitor(1); Need(lens.Channel==channel,"Could not return to original channel.");
            Invoke(director,"SetMap",true);
            Need(!(bool)Field(director,"mapOpen") && lens.Viewing && !ghost.Paused,"Map hid a live monitor.");
            first=lens.Samples;
            float at=RunTime;
            foreach(int t in Live(.85f)) yield return t;
            int calls=lens.Samples-first;
            Need(calls>=2 && calls<=Mathf.CeilToInt((RunTime-at)*8)+1,"Bad camera sampling cadence: "+calls);
            Monitor(close:true);
            Cameras(false);
            Need((!rt || !rt.IsCreated()) && !hero.Paused && !ghost.Paused,"Monitor did not release its texture or controls.");
            first=lens.Samples;
            foreach(int t in Live(.34f)) yield return t;
            Need(first==lens.Samples,"Closed monitor still rendering.");
            Face(lens.EyePoint);
            Touch("Cctv","Pass");
            Invoke(director,"OnApplicationFocus",false);
            Cameras(false);
            Need(hero.Paused && ghost.Paused,"Focus loss left a monitor active or player exposed.");
            Invoke(director,"OnApplicationFocus",true);
            Invoke(director,"Pause",false);
            Invoke(director,"SetComfort",reduced);
            Quiet();
            Shot("Unity-Security",lens.EyePoint);
            Debug.Log("ESCAPE_CCTV PASS: six live distinct target readbacks, cycle/wrap, capped sampling, one listener, focus-safe return, no closed rendering.");
        }

        static void ShopAction(int id,Vector3 aim)
        {
            Face(aim);
            Need(Nearby().ToString()=="Shop" && (int)Field(director,"shopId")==id,"Missing shop action "+id+" from "+Here);
            Touch("Shop","Pass");
        }
        static IEnumerable<int> ShopChecks()
        {
            Phase("Two optional rooms and the staff passage");
            Reject("Cctv","Radio","Shop","Lift","ReturnLift","Crank","LoadingExit");
            Go(LiftPad);
            Reject("Lift","ReturnLift","LoadingExit");
            Need(!director.InBasement,"Lift available before the card.");
            Go(XZ(-10.60f,3.10f)); Face(LatchLook);
            Reject("Shop");
            Need(!Shops.ShortcutOpen,"Staff corridor opened from the wrong side.");
            Go(XZ(-4.60f,1.25f));
            foreach(var t in Drive(XZ(-8.15f,1.25f))) yield return t;
            foreach(var t in Drive(LatchPad)) yield return t;
            var inside=XZ(-8.15f,3.10f); var outside=XZ(-10.60f,3.10f);
            Need(!Clear(inside,outside) && !Shops.ShortcutOpen,"Missing closed back door.");
            Shot("Unity-Watsons",LatchLook);
            Face(LatchLook); Invoke(director,"SetMap",true); Reject("Shop");
            Need(!Shops.ShortcutOpen,"Used shop latch through map.");
            Invoke(director,"SetMap",false);
            ShopAction(2,LatchLook);
            foreach(var t in Live(.95f)) yield return t;
            Physics.SyncTransforms();
            Need(Shops.ShortcutOpen && Clear(inside,outside),"Opened staff door still blocks the player.");
            DirectoryLeg(inside,XZ(-14.1f,14));
            foreach(var t in Drive(inside)) yield return t;
            Shot("Unity-Shortcut",XZ(-14.10f,3.1f)+Up*1.35f);
            foreach(var t in Drive(XZ(-14.10f,3.10f))) yield return t;
            foreach(var t in Drive(XZ(-14.10f,14f))) yield return t;
            Quiet();

            Go(XZ(31.70f,21.54f));
            foreach(var t in Drive(RadioPad)) yield return t;
            Face(Cctv.RadioPoint);
            Touch("Radio","Pass");
            Need(Cctv.RadioOn && Cooldown>0f,"Radio failed at the source.");
            foreach(var t in Live(.24f)) yield return t;
            Quiet();
            Face(Cctv.RadioPoint); Touch("Radio","Pass");
            Need(!Cctv.RadioOn && Cooldown>0f,"Radio cannot be muted.");
            Face(Cctv.RadioPoint);
            if(Nearby().ToString()=="Radio") Touch("Radio","Pass");
            Need(!Cctv.RadioOn,"Bypassed radio cooldown.");
            foreach(var t in Drive(XZ(35.05f,21.54f))) yield return t;
            foreach(var t in Drive(BatteryPad)) yield return t;
            var pack=new Vector3(35.85f,1.10f,24.43f);
            Shot("Unity-Machines",pack);
            var flash=(Light)Field(hero,"flash");
            float strength=flash.intensity;
            ShopAction(3,new Vector3(35.77f,1.06f,24.86f));
            Need(!Shops.CellReleased && !Shops.BatteryTaken && !hero.BatteryBoost,"Wrong coupler gave the battery.");
            foreach(var t in Live(.45f)) yield return t;
            ShopAction(4,new Vector3(35.77f,1.06f,24f));
            Need(Shops.CellReleased && !Shops.BatteryTaken && !hero.BatteryBoost,"Unlocking the battery picked it up automatically.");
            foreach(var t in Live(.52f)) yield return t;
            ShopAction(1,pack);
            Need(Shops.BatteryTaken && hero.BatteryBoost && flash.intensity>strength,"No actual flashlight benefit.");
            var after=flash.intensity;
            Face(pack); Reject("Shop");
            Need(Mathf.Abs(flash.intensity-after)<.001f,"Duplicate battery boost.");
            foreach(var t in Drive(XZ(35.05f,21.54f))) yield return t;
            foreach(var t in Drive(XZ(31.70f,21.54f))) yield return t;
            Quiet();
            Debug.Log("ESCAPE_SHOPS PASS: two actual entrances, one-way latch unlock, passage to concourse, battery mistake/correction/benefit, physical radio cooldown.");
        }

        // Trigger the ordinary interactions in a separate loss fixture. There is
        // no stage/armed write: both floor changes use the real moving flights.
        static IEnumerable<int> SurveillanceLoss()
        {
            Phase("Wake shopper and authorize staff access");
            Go(UpApproach);
            foreach(int t in Ride(true,false)) yield return t;
            Go(PassDesk); Touch("Pass","Cabinet");
            Go(SpareDesk); Touch("Cabinet","Fuse");
            foreach(var t in Live(.70f)) yield return t;
            foreach(int clip in TakeFuse()) yield return clip;
            Go(DownApproach);
            foreach(int t in Ride(false,false)) yield return t;
            Go(Breaker); Touch("Switch","Sequence");
            Relay(2,1); Relay(3,2); Invoke(director,"EnterRelay",1);
            Need(Stage=="Keycard","Missing keycard leg in independent fixture.");
            Go(LiftPad); Reject("Lift","ReturnLift");
            Go(Card); Touch("Card","Exit");
            Go(LiftPad);
            Phase("Basement isolation and unconditional return");
            Touch("Lift","Exit");
            Need(director.InBasement && !ghost.InBasement && capsule.enabled &&
                 (Here-BasementPad).magnitude<.13f,"Bad basement arrival.");
            // Align their XZ coordinates. Physical separation must hold past the
            // surge and landing grace periods even with the shopper armed.
            PlaceActor(XZ(0,14),Vector3.forward);
            float since=RunTime;
            while(RunTime-since<3.60f)
            {
                yield return 0;
                Need(Stage=="Exit" && !ghost.InBasement && !ghost.CanSeePlayer &&
                    (float)Field(director,"danger")<.01f,"Ground threat leaked into B1.");
            }
            Reject("Lift","Crank","LoadingExit","Gate","Shop","Cctv","Radio");
            Crank(.05f,true);
            Need(Bay.Progress==0f,"Remote winding accepted.");
            var bad=new List<Vector3>{LiftPad};
            Need(!GhostPursuit.TryMapRoute(LiftPad,BasementPad,bad) && bad.Count==0,
                "Map drew a direct route through the floor.");
            DirectoryLeg(BasementPad,WheelPad);
            Face(Bay.ReturnCall);
            Touch("ReturnLift","Exit");
            Need(!director.InBasement && !ghost.InBasement && capsule.enabled && (Here-LiftPad).magnitude<.15f,
                "Couldn't return to the main route.");
            Go(Gate);
            Need(Nearby().ToString()=="Gate","Lift return consumed the original exit card.");
            Debug.Log("ESCAPE_LIFT PASS: keycard gate, cross-floor threat isolation, ground return, south exit preserved.");

            Phase("Active lure from monitor, live chase and involuntary camera exit");
            Go(ScreenPad);
            PlaceActor(XZ(30.7f,21.54f),Vector3.right);
            Face(Cctv.EyePoint);
            Touch("Cctv","Exit");
            Cameras(true);
            Need(!Cctv.RadioOn && Cooldown<=0f && !ghost.CanSeePlayer,"Radio not ready for independent lure fixture.");
            if(Cctv.ChannelIndex!=1) Monitor(1);
            Need(Cctv.ChannelIndex==1 && emptyShop!=null,"No Machines channel control frame.");
            Monitor(radio:true);
            Need(Cctv.RadioOn && (float)Field(director,"lureTime")>0f && Cooldown>0f &&
                ghost.SearchingRadio && (ghost.LastKnown-Cctv.LurePoint).magnitude<.08f,
                "R did not target the real shop location.");
            var fixedSpot=Here;
            float distance=Vector3.Distance(ghost.transform.position,Cctv.LurePoint);
            float mark=RunTime;
            bool inShopFeed=false;
            while(RunTime-mark<.89f)
            {
                yield return 0;
                inShopFeed|=Cctv.SubjectVisible;
                Need(Cctv.Viewing && hero.Paused && !ghost.Paused && (Here-fixedSpot).magnitude<.001f,
                     "The camera blocked world updates or the operator walked off.");
            }
            Need(distance-Vector3.Distance(ghost.transform.position,Cctv.LurePoint)>1.00f,
                "Radio sounded but did not move the actual pursuer.");
            Need(inShopFeed,"Camera missed the shopper approaching the lure.");
            var activeShop=MonitorFrame(6);
            int changed=0;
            for(int j=0;j<activeShop.Length;j++)
                if(Math.Abs(Tone(activeShop[j])-Tone(emptyShop[j]))>18) changed++;
            Need(changed>activeShop.Length/300,"Live shop feed pixels never changed from the dormant control.");
            emptyShop=null;
            Monitor(radio:true);
            Need(!Cctv.RadioOn && Cooldown>0f,"Manual remote silence failed.");
            Monitor(radio:true);
            Need(!Cctv.RadioOn,"Remote retrigger bypassed cooldown.");
            Need(!director.Filming && !director.ChaseSeen,"CCTV granted knowledge through a wall.");
            foreach(int t in RecoverRadio()) yield return t;
            waitingMonitor=true;
            var target=Cctv.Surface;
            PlaceActor(XZ(23.58f,27.94f),Vector3.forward);
            bool sawScare=false;
            float limit=Time.realtimeSinceStartup+12f;
            while(Stage!="Caught")
            {
                Need(Time.realtimeSinceStartup<limit,"Being on CCTV prevented an unobstructed capture.");
                if(Stage=="Scare")
                {
                    sawScare=true;
                    Need(!Cctv.Viewing && !Cctv.RadioOn,"Camera or lure survived a scare.");
                }
                yield return 0;
            }
            Cameras(false);
            Need(director.ChaseSeen && !director.Filming && filmedOnMonitor,
                 "Live monitor chase did not preempt the screen exactly once.");
            Need(sawScare && hero.Paused && ghost.Paused && (!target || !target.IsCreated()),
                "Incomplete camera capture or leaked texture.");
            Debug.Log("ESCAPE_LURE PASS: physical sound source, moving shopper, manual silence, cooldown, monitored capture.");
        }

        static IEnumerable<int> TimedDock()
        {
            // A second uninterrupted win from spawn, no optional power-up,
            // radio, fixture placement, overwrite or alternate clock.
            float start=RunTime;
            int steps=0;
            foreach(int t in TimedCard()) { steps++; yield return t; }
            Phase("Timed replay: keycard to the staff lift");
            foreach(int t in Drive(XZ(22,23),XZ(12,23),XZ(12,18),LiftPad)) { steps++; yield return t; }
            Touch("Lift","Exit");
            Need(director.InBasement && !ghost.InBasement && (Here-BasementPad).magnitude<.14f &&
                 !Bay.Open && Bay.Progress==0f && !hero.BatteryBoost && !Shops.ShortcutOpen,
                "Bad unassisted B1 entry.");
            Reject("LoadingExit","Gate","Crank");
            Shot("Unity-B1",WheelPad+Up*1.24f);
            foreach(int t in Drive(WheelPad)) { steps++; yield return t; }
            Phase("Real-time shutter: release, map, pause, breach and passage");
            var near=B1(0,31); var far=B1(0,32.6f);
            Need(Nearby().ToString()=="Crank" && !Clear(near,far),
                "Unreachable wheel or missing shutter collision.");
            Shot("Unity-B1-Crank",Bay.CrankPoint);
            Reject("LoadingExit","ReturnLift");
            Touch("Crank","Exit");
            Need(!Bay.Open && Bay.Progress==0f,"Single E tap bypassed the winding timer.");
            float held=0f, first=RunTime, breachTime=-1f;
            bool interrupted=false, heard=false, sawBreach=false;
            Vector3 entry=Vector3.zero;
            while(!Bay.Open)
            {
                Need(Stage=="Exit" && !hero.Paused && !ghost.Paused && RunTime-first<9f,
                    "Crank stalled or player caught prematurely.");
                if(!interrupted && held>=.55f)
                {
                    float recorded=Bay.Progress;
                    foreach(var t in Live(.22f)) yield return t;
                    Need(Mathf.Abs(Bay.Progress-recorded)<.0001f && !Bay.Open && !Clear(near,far),
                        "Winding continued on release or progress lost.");
                    foreach(var menu in new[]{"SetMap","Pause"})
                    {
                        Invoke(director,menu,true);
                        float frozen=RunTime, alarm=(float)Field(director,"bayAlarm");
                        for(int j=0;j<4;j++)
                        {
                            Crank(.05f,true);
                            yield return 0;
                            Need(hero.Paused && ghost.Paused && Mathf.Abs(RunTime-frozen)<.0001f &&
                                Mathf.Abs(Bay.Progress-recorded)<.0001f &&
                                Mathf.Abs((float)Field(director,"bayAlarm")-alarm)<.0001f,
                                "Time, ratchet or entry warning advanced behind "+menu);
                        }
                        Invoke(director,menu,false);
                        Need(!hero.Paused && !ghost.Paused && Nearby().ToString()=="Crank",
                            "Failed to resume winding from "+menu);
                    }
                    interrupted=true;
                }
                float dt=Mathf.Min(Time.deltaTime,.0667f);
                if(dt>0f)
                {
                    // Normal Update polls a released key in batch; only this
                    // call contributes held input. Alarms use the real Update.
                    Crank(dt,true);
                    held+=dt;
                    Physics.SyncTransforms();
                    Need(Mathf.Abs(Bay.Progress-Mathf.Clamp01(held/7f))<.012f,"Incorrect amount of mechanical travel.");
                    if(!Bay.Open) Need(!Clear(near,far),"Walkable opening before the interlock released.");
                }
                heard|=Bay.Breached && !ghost.InBasement;
                if(!ghost.InBasement)
                    Need(!ghost.CanSeePlayer && (float)Field(director,"danger")<.01f,
                        "Ghost noticed the player through the slab.");
                else if(!sawBreach)
                {
                    sawBreach=true; entry=ghost.transform.position; breachTime=RunTime-first;
                    Need((entry-Bay.BreachPoint).magnitude<.65f && Mathf.Abs(entry.y+6f)<.1f,
                        "Shopper did not enter through the service stair.");
                }
                yield return 0;
            }
            Physics.SyncTransforms();
            Need(interrupted && heard && sawBreach && breachTime>=5.28f && breachTime<5.72f &&
                held>=6.99f && held<7.09f && Clear(near,far) && ghost.InBasement &&
                (ghost.transform.position-entry).magnitude>1f,"Missing timed shutter, warning or live pursuit.");
            Need(Nearby().ToString()!="LoadingExit","E allowed exit from wrong side.");
            for(float z=32;z<=36;z+=.25f)
            for(float x=-1.5f;x<=1.5f;x+=.5f)
            {
                var feet=B1(x,z);
                Need((feet-Bay.EscapePoint).magnitude<4f &&
                     !Physics.Linecast(feet+Up*SlicePlayer.EyeHeight,Bay.EscapePoint+Up*1.28f,World,
                         QueryTriggerInteraction.Ignore),"Blocked exit sightline in the tunnel at "+feet);
            }
            Shot("Unity-B1-Shutter",LoadingPad+Up*1.18f);
            foreach(int t in Drive(B1(-1.35f,30.8f),LoadingPad)) { steps++; yield return t; }
            Need(!director.Filming && director.ChaseSeen && director.RevealSeen,
                 "Two-storey plus B1 route never saw a genuine chase.");
            Need(Here.z>32f && hero.enabled && !ghost.Paused && !hero.Paused,"Player did not cross the opening.");
            Touch("LoadingExit","Escaping");
            while(Stage=="Escaping") yield return 0;
            Need(Stage=="Escaped" && ExtraWin && director.InBasement && curtain.localPosition.y<.05f &&
                steps>100 && RunTime-start>20f && rideCount==8,"Dock ending not distinct from front shutter.");
            Debug.Log($"ESCAPE_ROUTE PASS: second complete run, {RunTime-start:F2}s, {held:F2}s held, stair entry {breachTime:F2}s, loading escape.");
        }
        static IEnumerable<int> ExtendedChecks()
        {
            foreach(int t in FreshScene("after the ordinary exit")) yield return t;
            foreach(int t in ShopChecks()) yield return t;
            foreach(int t in MonitorChecks()) yield return t;
            foreach(int t in SurveillanceLoss()) yield return t;
            foreach(int t in RetryChecks()) yield return t;
            foreach(int t in FreshScene("full restart from practice pause")) yield return t;
            foreach(int t in TimedDock()) yield return t;
            foreach(int t in FreshScene("after loading escape")) yield return t;
        }
    }
}

