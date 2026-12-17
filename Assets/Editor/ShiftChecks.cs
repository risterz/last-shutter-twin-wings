using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace LastShutter.EditorTools
{
    // Editor-only additions to the regular graphics-enabled FullMallSmoke run.
    // Cases 1 and 3 set poses to measure individual senses; the two timed
    // wins use the same real player and movement path as the clear-aisle build.
    public static partial class FullMallSmoke
    {
        static ClosingShift Opening => (ClosingShift)Field(director,"opening");
        static DispatchCheckpoint Ticket => (DispatchCheckpoint)Field(director,"checkpoint");
        static object AudioMix => Field(director,"effects");
        static int freshOpenings,movingOpenings;
        static bool inspectedGate,inspectedViews,inspectedCover,inspectedSteps,inspectedRadio,inspectedCheckpoint;

        static void RequireShiftCoverage()
        {
            Need(freshOpenings==5 && movingOpenings==2 && inspectedGate && inspectedViews &&
                 inspectedCover && inspectedSteps && inspectedRadio && inspectedCheckpoint,
                 "Missing closing, live movement, occlusion, footsteps, radio, city or practice coverage.");
            Debug.Log("MALL_SHIFT PASS: five independent starts, two moving openings, paused/unmuted PA, " +
                      "wall memory, footsteps, radio release, real Dispatch retry and clean full restart.");
        }
        static void CheckOpeningStart()
        {
            Need(Opening!=null && Opening.Active && Opening.Seconds<.01f && Opening.GateHeight>1f &&
                 !hero.Paused && !ghost.Paused && capsule.enabled && Stage=="Pass" &&
                 !Ticket.Available && !director.Practice && !director.CanRetryDispatch &&
                 !(bool)Field(Field(director,"hud"),"Practice") &&
                 !(bool)Field(Field(director,"hud"),"DispatchReady") &&
                 !director.Filming && !director.RevealSeen && !director.ChaseSeen &&
                 Mathf.Abs(camera.farClipPlane-110f)<.02f,"New shift missing or previous run retained.");
            Invoke(director,"RetryDispatch");
            Need(!(bool)Field(director,"reloading") && !Ticket.Available && !director.Practice,
                 "C granted practice before a pass or a loss.");
            freshOpenings++;
        }
        static void ConfirmDispatch()
        {
            Need(Ticket.Available && !director.CanRetryDispatch && !director.Practice,
                 "Pass did not arm the checkpoint, or practice was offered too soon.");
            Invoke(director,"RetryDispatch");
            Need(!(bool)Field(director,"reloading") && Ticket.Available && Stage=="Cabinet",
                 "C skipped an unfinished, live run.");
        }

        static void InspectTrack(AudioSource audio,int length,string role)
        {
            Need(audio && !audio.playOnAwake && !audio.loop && audio.clip &&
                audio.clip.channels==1 && audio.clip.samples==length && audio.clip.frequency==24000 &&
                audio.volume>.25f && !audio.GetComponent<AudioListener>(),role+" not bound to its PCM.");
            var pcm=new float[length];
            Need(audio.clip.GetData(pcm,0),role+" did not load.");
            float max=0;
            foreach(float sample in pcm) max=Mathf.Max(max,Mathf.Abs(sample));
            Need(max>.03f && max<1,role+" silent or clipped.");
        }

        static IEnumerable<int> ClosingChecks()
        {
            Phase("Playable South Gate closing, PA, mute and pause");
            var opening=Opening;
            var motor=(AudioSource)Field(opening,"motor");
            var pa=(AudioSource)Field(opening,"pa");
            InspectTrack(pa,204000,"PA"); InspectTrack(motor,66000,"Gate motor");
            Need(pa!=motor && pa.clip!=motor.clip && motor.spatialBlend>.6f &&
                 (bool)Field(opening,"startedAudio") && !Opening.Caption.Equals(string.Empty) &&
                 (Here-XZ(0,-7)).magnitude<.12f && !Clear(XZ(0,-10),XZ(0,-13)),
                 "Opening without a distinct call, a gate or an intact boundary.");
            bool wasMuted=(bool)Field(director,"muted");
            var aim=new Vector3(0,1.44f,-11.75f);
            var raised=Shot("Shift-Gate-Raised",aim);
            bool front=false;
            double clock=0d;
            int count=0;
            bool part=false,froze=false,voiced=false;
            float lastWest=0, prior=opening.Seconds;
            var words=new HashSet<string>();
            Invoke(director,"SetMuted",true);
            while(opening.Active)
            {
                var t=opening.Seconds;
                Need(!hero.Hidden && !hero.Paused && !ghost.Paused && capsule.enabled &&
                     Stage=="Pass" && !director.Filming && camera.enabled && Camera.main==camera &&
                     !camera.targetTexture && !Ticket.Available && !director.Practice &&
                     t>=prior && t<8.57f && Math.Abs(t-clock)<.12d &&
                     Mathf.Abs(opening.GateHeight-curtain.localPosition.y)<.001f &&
                     !string.IsNullOrWhiteSpace(opening.Caption) && opening.WestLight+.0001f>=lastWest,
                     "Intro borrowed the player, paused time, lost its caption, or diverged from the real curtain.");
                Need(pa.mute && motor.mute && (bool)Field(director,"muted"),
                     "V mute missed the PA or the gate.");
                words.Add(opening.Caption);
                if(t>.25f && !front)
                {
                    Shot("Shift-Closing",new Vector3(0,1.9f,0));
                    front=true;
                }
                if(t>.82f && !part)
                {
                    Need(opening.GateHeight>.03f && opening.GateHeight<1.54f,
                         "Moving gate had no visible travel.");
                    Shot("Shift-Gate-Moving",aim);
                    part=true;
                }
                if(t>2.30f)
                    Need(opening.GateHeight<.01f && !Clear(XZ(0,-10),XZ(0,-13)) && Clear(XZ(0,-7),XZ(0,13.6f)),
                         "Shutter failed to latch or obstructed the playable aisle.");
                if(t>3.14f && !froze)
                {
                    string wordsNow=opening.Caption;
                    voiced=wordsNow.Contains("Attention");
                    foreach(string method in new[]{"Pause","SetMap"})
                    {
                        float stamp=RunTime;
                        Invoke(director,method,true);
                        for(int frame=0;frame<4;frame++)
                        {
                            yield return 0;
                            Need(pa.mute && motor.mute && (bool)Field(opening,"suspended") &&
                                opening.Caption==wordsNow && Mathf.Abs(opening.Seconds-t)<.0001f &&
                                Mathf.Abs(stamp-RunTime)<.0001f && hero.Paused && ghost.Paused,
                                "Announcement advanced or leaked while paused: "+method);
                        }
                        Invoke(director,method,false);
                        Need(!(bool)Field(opening,"suspended") && pa.mute && motor.mute &&
                             !hero.Paused && !ghost.Paused,"Opening lost mute or controls on resume.");
                    }
                    froze=true;
                }
                prior=t; lastWest=opening.WestLight; count++;
                double before=Time.unscaledTimeAsDouble;
                yield return 0;
                // Map/pause yields above deliberately contribute no time.
                // Account for Editor skips, including a frame with a screenshot.
                clock+=Time.unscaledTimeAsDouble-before;
            }
            var closed=Shot("Shift-Gate-Closed",aim);
            int changed=Region(raised,closed,480,220,960,660);
            Need(front && part && froze && voiced && count>30 && words.Count>=7 && changed>500 &&
                 clock>=8.45 && RunTime>0 && RunTime<=(float)clock+.08f &&
                 curtain.localPosition.y<.01f && !pa.isPlaying && !motor.isPlaying &&
                 Mathf.Abs(opening.Seconds-8.5f)<.02f && opening.WestLight>.98f &&
                 string.IsNullOrEmpty(opening.Caption) && !director.Filming,
                 "Missing shutter motion, PA lines, lighting, or complete return to play.");
            Invoke(director,"SetMuted",wasMuted);
            Need((bool)Field(director,"muted")==wasMuted && (bool)Field(AudioMix,"muted")==wasMuted,
                 "Opening failed to return the audio preference.");
            Go(XZ(0,10));
            Shot("Shift-West-Up",new Vector3(-4.35f,1.58f,20.85f));
            Go(XZ(0,-7));
            Quiet();
            inspectedGate=true;
            Debug.Log($"SHIFT_OPEN PASS: real shutter {changed} changed pixels, {words.Count} caption states with sound muted, pause and map, lit west path.");
        }

        static string CityDigest(string name)
        {
            using(var hash=SHA256.Create())
            using(var f=File.OpenRead(Path.Combine(Application.streamingAssetsPath,"NightCity",name)))
                return BitConverter.ToString(hash.ComputeHash(f)).Replace("-","").ToLowerInvariant();
        }

        static int Region(Color32[] shown, Color32[] hidden,int left,int top,int right,int bottom)
        {
            int changed=0;
            for(int y=top;y<bottom;++y)
            for(int x=left;x<right;++x)
            {
                int i=(809-y)*1440+x;
                Color32 a=shown[i],b=hidden[i];
                if(Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b)>22) changed++;
            }
            return changed;
        }
        static void UpperProof()
        {
            Phase("Live Level 2 visibility, guard rail and night precinct");
            Need(CityDigest("District.bytes")=="9f8f2f406c2ba40bce0f25c822f533f0f4f895e4d98664453daaf0c3db8391d7" &&
                 CityDigest("District.png")=="77081d4f6ec7d189b9672bbd74a61bee1b19913f9a917720ac5161dc8359cb50",
                 "Stale or mismatched Bank Layar / Hotel Nira district.");
            var painted=director.GetComponentsInChildren<MeshRenderer>();
            var dome=Array.Find(painted,r=>r.name=="Night atmosphere");
            var north=Array.Find(painted,r=>r.name=="North precinct");
            var outer=Array.Find(painted,r=>r.name=="Bukit Nanas and outer blocks");
            var sign=Array.Find(painted,r=>r.name=="Wing sign - HM");
            Need(dome && north && outer && sign && dome.enabled && north.enabled && outer.enabled &&
                 Mathf.Abs(camera.farClipPlane-110)<.05f &&
                 (dome.bounds.center-new Vector3(-4,5.62f,44)).magnitude<.1f &&
                 dome.bounds.extents.x>74 && dome.bounds.extents.z>74 &&
                 north.GetComponent<MeshFilter>().sharedMesh.vertexCount==7432*4 &&
                 outer.GetComponent<MeshFilter>().sharedMesh.vertexCount==8430*4,
                 "Old gray dome, near-clipped sky or stale scene meshes.");
            Go(Upper(6.10f,33.5f));
            // An actual floor-level shop must contribute pixels from the high
            // railing. A distant gray shell can satisfy ordinary LOS physics.
            Visible("Shift-Railing",sign,90);
            Go(Upper(2.15f,29.85f));
            Shot("Shift-Concourse",new Vector3(1,1.5f,16.25f));
            Go(Upper(-2.60f,54.20f));
            Vector3 toward=camera.transform.position+Quaternion.Euler(-1f,13.946f,0)*Vector3.forward;
            Color32[] window=Shot("Shift-Windows",toward);
            Color32[] omitted;
            Need(!north.forceRenderingOff && !outer.forceRenderingOff,"Disabled city sector.");
            try
            {
                north.forceRenderingOff=outer.forceRenderingOff=true;
                omitted=Shot(null,toward);
            }
            finally { north.forceRenderingOff=outer.forceRenderingOff=false; }
            // Two masks in the real 1440×810 player frame, top-left pixel
            // coordinates projected from the independent sign face vertices.
            int bank=Region(window,omitted,58,444,212,475);
            int hotel=Region(window,omitted,871,406,990,446);
            Need(bank>100 && hotel>100,"District occluded at the bank/hotel faces: "+bank+" / "+hotel);
            Debug.Log($"SHIFT_VISTA PASS: 110m lens, 75m shell, live store pixels, current night district, bank/hotel region masks {bank}/{hotel}.");
            inspectedViews=true;
        }

        static IEnumerable<int> TallWallChecks()
        {
            Phase("Last exposed spot versus a stationary player behind the solid partition");
            Vector3 witness=XZ(-20,22);
            Go(witness);
            PlaceActor(XZ(-20,24.5f),Vector3.back);
            yield return 0;
            Need(ghost.CanSeePlayer && ghost.StateLabel=="CHASE" && (ghost.LastKnown-witness).magnitude<.12f,
                 "Did not see the player before the corner.");
            Vector3 evidence=ghost.LastKnown;
            // Traverse only walkable cells around the end of the solid wall
            // between ticks. This isolates vision; no audibly sprinting proxy.
            Go(XZ(-20,17));
            Need(!Clear(witness,Here),"No solid partition between the two stances.");
            float since=RunTime,still=0,walked=0;
            int seenLegs=0;
            Vector3 prior=ghost.transform.position;
            do
            {
                yield return 0;
                var p=ghost.transform.position;
                float delta=(p-prior).magnitude;
                Need(Stage=="Sequence" && RunTime-since<14f && !ghost.CanSeePlayer &&
                    Physics.Linecast(p+Up*1.87f,camera.transform.position,World,QueryTriggerInteraction.Ignore) &&
                    (ghost.LastKnown-evidence).magnitude<.1f && !ghost.SearchingRadio &&
                    delta<.47f && ClearActor(prior,p),
                    "Bad cover, invisible tracking or blocked search. Last point "+ghost.LastKnown+", body "+p);
                if(ghost.Sweeping)
                {
                    seenLegs|=1<<ghost.SearchLeg;
                    walked+=delta;
                    Need((p-evidence).magnitude<3.53f,"Sweep left the local evidence area.");
                }
                if(ghost.Listening && delta<.001f) still+=Mathf.Min(.0667f,Time.deltaTime);
                prior=p;
            }
            while(ghost.StateLabel!="PATROL");
            Need(still>.35f && seenLegs==6 && walked>1.5f,"Did not listen and check two paths before resuming.");
            inspectedCover=true;
            Debug.Log($"SHIFT_MEMORY PASS: stationary behind solid wall, two search legs {walked:F2}m and {still:F2}s still; no through-wall retarget.");
        }

        static IEnumerable<int> FootstepChecks()
        {
            Phase("A genuine stop, a nearby sweep and the attached footstep channel");
            // Acquire her in the lit arcade, then stand *behind* her facing.
            // Unlike the blind-wall trial above, this ear has an acoustic ray.
            Go(XZ(0,-1));
            PlaceActor(XZ(0,-4.30f),Vector3.forward);
            yield return 0;
            Need(ghost.CanSeePlayer && ghost.StateLabel=="CHASE","No exposed sighting before the sound test.");
            Go(XZ(0,-7));
            var emitter=(AudioSource)Field(AudioMix,"distant");
            var bank=Field(AudioMix,"ghostSteps");
            var takes=(AudioClip[])Field(bank,"takes");
            Need(emitter && emitter.transform==ghost.transform && emitter.spatialBlend>.99f &&
                 emitter.maxDistance>=12 && takes.Length==6,"Search steps detached from the moving body.");
            bool stopped=false,restarted=false;
            float mark=RunTime,quiet=0f,span=0f;
            int dispatched=0;
            Vector3 earlier=ghost.transform.position;
            bool foot=(bool)Field(AudioMix,"ghostRight");
            while(!(stopped && restarted && dispatched>0 && span>.5f))
            {
                yield return 0;
                Vector3 at=ghost.transform.position;
                float d=(at-earlier).magnitude;
                bool other=(bool)Field(AudioMix,"ghostRight");
                string cue=(string)Field(director,"soundCaption");
                float time=(float)Field(director,"soundTime");
                Need(RunTime-mark<6 && Stage=="Sequence" && !ghost.CanSeePlayer && !ghost.SearchingRadio &&
                     !hero.Hidden,"Unjustified sighting or stale search audio.");
                if(ghost.Listening && d<.0001f)
                {
                    quiet+=Mathf.Min(.0667f,Time.deltaTime);
                    Need(other==foot,"A planted foot advanced the shopper sample bank.");
                    stopped|=time>0f && cue=="Her footsteps stop.";
                }
                if(ghost.Sweeping && d>.0001f)
                {
                    span+=d;
                    restarted|=stopped && time>0f && cue=="Her footsteps start again.";
                    if(other!=foot)
                    {
                        // SliceAudio flips ghostRight after the actual one-shot
                        // dispatch. Match the side, selected take and PCM asset.
                        int side=foot?1:0;
                        int take=((int[])Field(bank,"last"))[side];
                        Need(take>=0 && take<3,"No search take selected.");
                        var clip=takes[2*take+side];
                        Need(clip && clip.name=="Ghost"+(2*take+side+1).ToString("00") &&
                            clip.frequency==48000 && clip.channels==1,"Wrong or silent search bank.");
                        dispatched++;
                    }
                }
                earlier=at;foot=other;
            }
            Need(quiet>.22f,"Listening never included a still beat.");
            inspectedSteps=true;
            Debug.Log($"SHIFT_SOUND PASS: actual body held {quiet:F2}s, both accessibility cues, {dispatched} spatial footstep selections while moving.");
        }
        static IEnumerable<int> RecoverRadio()
        {
            float since=RunTime;
            bool listened=false;
            while(ghost.SearchingRadio)
            {
                yield return 0;
                Need(!Cctv.RadioOn && Cctv.Viewing && hero.Paused && !ghost.Paused &&
                    !ghost.CanSeePlayer && !director.Filming && RunTime-since<11f,
                    "Silent radio still broadcasting, operator detected through cover or investigation never ended.");
                listened|=ghost.Listening && (ghost.transform.position-Cctv.LurePoint).magnitude<.5f;
            }
            Need(listened && ghost.StateLabel=="PATROL" && Cooldown>0,"No arrival, investigation or return after radio.");
            inspectedRadio=true;
            Debug.Log("SHIFT_RADIO PASS: reached physical appliance, searched after switch-off, resumed patrol on live feed.");
        }

        static IEnumerable<int> RetryChecks()
        {
            Phase("Practice checkpoint after a real monitored capture");
            Need(Stage=="Caught" && director.CanRetryDispatch && Ticket.Available && !director.Practice,
                 "Earned checkpoint unavailable after death.");
            var old=SceneManager.GetActiveScene();
            var oldLens=Cctv.Lens; var oldMain=camera; var oldPlayer=hero;
            Invoke(director,"RetryDispatch");
            while(SceneManager.GetActiveScene()==old || !Object.FindAnyObjectByType<SliceDemo>()) yield return 0;
            yield return 0;
            Bind(true);
            float landed=RunTime;
            while(!capsule.isGrounded && RunTime-landed<.6f)
            {
                Need(!hero.Paused && !ghost.Paused,"Practice stuck above the deck.");
                yield return 0;
            }
            ResetFilmChecks();
            Need(!oldLens && !oldMain && !oldPlayer && Ticket.Available && !director.CanRetryDispatch &&
                 Stage=="Cabinet" && KnowsOrder && RelayStep==0 && !hero.Hidden &&
                 (Here-DispatchCheckpoint.Spawn).magnitude<.15f && Vector3.Dot(hero.transform.forward,Vector3.forward)>.995f,
                 "Practice did not load a clean, pass-only Dispatch stance.");
            var props=Field(director,"props");
            badge=(Transform)Field(props,"keycard"); spare=(Transform)Field(props,"fuse");
            park=ghost.transform.position; shells=rig.GetComponentsInChildren<MeshRenderer>(true);
            Need(!((Transform)Field(props,"pass")).gameObject.activeInHierarchy &&
                 !(bool)Field(props,"powered") && (int)Field(props,"contacts")==0 &&
                 !(bool)Field(props,"unlocked") && (float)Field(props,"openTravel")<.001f &&
                 !((Transform)Field(props,"installedFuse")).gameObject.activeInHierarchy &&
                 (bool)Field(director,"passTaken") && !hero.Paused && !ghost.Paused && capsule.isGrounded &&
                 camera.transform.parent==hero.transform && Mathf.Abs(camera.fieldOfView-66)<.01f &&
                 Mathf.Abs(camera.farClipPlane-110)<.01f && (float)Field(director,"soundTime")<=0f &&
                 badge && badge.gameObject.activeInHierarchy && spare && spare.gameObject.activeInHierarchy &&
                 !Opening.Active && string.IsNullOrEmpty(Opening.Caption) && Opening.GateHeight<.05f &&
                 Opening.WestLight>.97f && !director.InBasement && !ghost.InBasement &&
                 !Shops.BatteryTaken && !hero.BatteryBoost && !Shops.ShortcutOpen && !Bay.Open && Bay.Progress==0 &&
                 !Cctv.Viewing && !Cctv.RadioOn && Cooldown<=0f && !ghost.SearchingRadio &&
                 !ghost.Listening && !ghost.Sweeping && !(bool)Field(director,"forcedOpen") &&
                 !(bool)Field(director,"mapOpen") && !(bool)Field(director,"paused") &&
                 !(bool)Field(AudioMix,"onFilm") && !(bool)Field(AudioMix,"transmitting") &&
                 (float)Field(director,"lureTime")<=0 && (float)Field(director,"bayAlarm")<=0 &&
                 (float)Field(director,"doorProgress")<.001f,"Practice leaked a reward, cinematic, latch, radio or alarm.");
            Quiet(); Cameras(false);
            Need(!Clear(XZ(-8.15f,3.10f),XZ(-10.4f,3.10f)) &&
                 ((BoxCollider)Field(Bay,"interlock")).enabled,"Practice left an exit open.");
            Reject("Pass","Cartridge","Switch","Card","Gate","Lift","LoadingExit");
            Invoke(director,"SetMap",true);
            Need(hero.Paused && ghost.Paused && KnowsOrder,"Checkpoint lost its map clue.");
            Invoke(director,"SetMap",false);
            // Omit a screenshot of the relay solution from the public proofs.
            foreach(int i in Drive(Upper(0,34),Upper(0,39.6f),Upper(11.5f,46),SpareDesk)) yield return i;
            Reject("Cartridge"); Touch("Cabinet","Fuse");
            foreach(int i in Live(.70f)) yield return i;
            foreach(int i in TakeFuse()) yield return i;
            Need(director.RevealSeen && !director.ChaseSeen && !director.Filming && director.Practice,
                 "The practice fuse skipped the real encounter.");
            Invoke(director,"Pause",true);
            Need((bool)Field(director,"paused") && hero.Paused && ghost.Paused && !director.CanRetryDispatch,
                 "Practice pause did not permit full restart.");
            inspectedCheckpoint=true;
            Debug.Log("SHIFT_RETRY PASS: C after capture, pass-only restore, optional paths closed, real cabinet/fuse and fresh skippable reveal.");
        }
    }
}
