using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastShutter
{
    // Movement updates first, interaction happens here, then GhostPursuit samples
    // the result. This ordering preserves witnessed entries on a single E press.
    [DisallowMultipleComponent, DefaultExecutionOrder(20)]
    public sealed partial class SliceDemo : MonoBehaviour
    {
        enum Stage { Title, Pass, Cabinet, Fuse, Breaker, Sequence, Keycard, Exit, Scare, Caught, Escaping, Escaped, Fault }
        enum ActionPoint { None, Cartridge, Switch, Gate, Locker, Leave, Card, Forced, Pass, Cabinet, Relay,
                           Cctv, Radio, Shop, Lift, ReturnLift, Crank, LoadingExit, Record, CallPhone23, CallClock23, CallTimer23 }
        static readonly int[] Circuit = { 2, 3, 1 };
        readonly DispatchCheckpoint checkpoint = new DispatchCheckpoint();
        ClosingShift opening;
        MallFixtures fixtures;
        AtriumFountain fountain;
        AtriumClock atriumClock;
        RealMallSurfaces surfaces;
        public bool Practice { get; private set; }
        public bool CanRetryDispatch => !reloading && stage == Stage.Caught && checkpoint.Available;
        bool heardStop, heardPause;
        float soundTime;
        string soundCaption;
        ShopperAlcove alcove;
        ShopperFilm film;
        int filmStartFrame;
        public bool Filming => film != null && film.Active;
        public bool RevealSeen { get; private set; }
        public bool ChaseSeen { get; private set; }
        SecurityCctv cctv;
        ShopAccess shops;
        LoadingBay bay;
        bool bayEscaped;
        float lureCooldown, lureTime, radioPulse, bayAlarm, ratchetTimer;
        int shopId;
        string shopHint;
        public bool InBasement => bay != null && bay.InBasement;
        int relayStep;
        string notice;
        float noticeTime;
        bool warning, passTaken;
        string RelayHint => passTaken ? "2  /  3  /  1" : "";
        const float NormalFov = 66f;
        Stage stage;
        ActionPoint available;
        SlicePlayer player;
        TitleScreen title;
        PauseScreen pauseScreen;
        CharacterController playerBody;
        GhostPursuit ghost;
        GhostRig rig;
        Camera view;
        Light flash, catchLight;
        VolumeProfile grade;
        SliceProps props;
        SliceAudio effects;
        readonly SliceDisplay hud = new SliceDisplay();
        bool paused, muted, reloading, forcedOpen, mapOpen;
        int activeLocker, nearbyLocker = -1;
        const string QuietPreference = "LastShutter.AudioMuted";
        const string ComfortPreference = "LastShutter.ReducedMotion";
        float elapsed, transition, lockerMotion, doorProgress, danger;
        Vector3 captureFrom, previousPlayer, previousGhost;
        Quaternion captureRotation;
        string error;
        bool Playing => stage == Stage.Pass || stage == Stage.Cabinet || stage == Stage.Fuse ||
                        stage == Stage.Breaker || stage == Stage.Sequence || stage == Stage.Keycard || stage == Stage.Exit;

        void Awake()
        {
            CursorMode(false);
            try
            {
                Practice = checkpoint.Consume(gameObject.scene.buildIndex);
                NightShiftUnlocked = PlayerPrefs.GetInt(NightUnlockKey, 0) == 1;
                if (Practice && NightShiftUnlocked) NightSeed = checkpoint.NightSeed;
                // Validate the replacement fittings once. The procedural
                // housings remain available when the model packet is missing.
                fixtures = MallFixtures.Build(transform);
                bool fixturePack = fixtures != null;
                fountain = AtriumFountain.Build(transform);
                atriumClock = AtriumClock.Build(transform);
                // The entire static level must exist before the ghost samples the navigation grid.
                CorridorArt.Build(transform, fixturePack);
                MallExpansion.Build(transform, fixturePack, fountain != null, atriumClock != null);
                UpperMall.Build(transform, fixturePack);
                Escalator.Build(transform);
                MallWingStores.Build(transform);
                props = new SliceProps(transform);
                opening = ClosingShift.Build(transform);
                var person = Child("Night shift", transform, new Vector3(0f, 0f, -7f));
                player = person.AddComponent<SlicePlayer>();
                view = Child("Main Camera", person.transform, Vector3.up * SlicePlayer.EyeHeight).AddComponent<Camera>();
                view.tag = "MainCamera";
                view.backgroundColor = new Color(.012f, .019f, .021f);
                view.clearFlags = CameraClearFlags.SolidColor;
                view.fieldOfView = NormalFov;
                view.nearClipPlane = .022f;
                // Keep the enclosing sky visible through the Level 2 windows.
                view.farClipPlane = 110f;
                view.allowHDR = true;
                view.allowMSAA = true;
                view.GetUniversalAdditionalCameraData().renderPostProcessing = true;
#if UNITY_WEBGL && !UNITY_EDITOR
                TwinWebQuality.MainCamera(view);
#endif
                view.gameObject.AddComponent<AudioListener>();
                var volume = Child("Night shift | optical grade", transform, Vector3.zero).AddComponent<Volume>();
                volume.isGlobal = true;
                grade = ScriptableObject.CreateInstance<VolumeProfile>();
                var bloom = grade.Add<Bloom>();
                bloom.threshold.Override(.94f);
                bloom.intensity.Override(.16f);
                grade.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
                volume.sharedProfile = grade;

                flash = Child("Hand torch", view.transform, new Vector3(.13f, -.105f, .10f)).AddComponent<Light>();
                flash.type = LightType.Spot;
                flash.color = new Color(1f, .947f, .82f);
                flash.spotAngle = 55f;
                flash.innerSpotAngle = 21f;
                flash.intensity = 14f;
                flash.range = 16f;
                flash.shadows = LightShadows.Soft;
                flash.shadowBias = .025f;
                flash.shadowNormalBias = .12f;
                flash.shadowNearPlane = .045f;
                catchLight = Child("Emergency reflection", view.transform, new Vector3(-.135f, .065f, .01f)).AddComponent<Light>();
                catchLight.type = LightType.Point;
                catchLight.range = 1.35f;
                catchLight.color = new Color(.84f, .94f, 1f);
                catchLight.enabled = false;
                player.Configure(view, flash);
                playerBody = player.GetComponent<CharacterController>();
                player.Paused = true;
                shops = ShopAccess.Build(transform);
                bay = LoadingBay.Build(transform);
                alcove = ShopperAlcove.Build(transform);
                cctv = SecurityCctv.Build(transform);
                surfaces = RealMallSurfaces.Apply(transform);
                MallWingStores.BindGlazing(transform, surfaces);
                MallCraft.Build(transform);
                LastShutterLighting.Apply(transform);
                BuildBlackoutLighting();
#if UNITY_WEBGL && !UNITY_EDITOR
                BindWebLamps();
#endif
                BuildRecords();

                // Floor staff keep to their own beat. The empty rig is hidden
                // until the upstairs locker loses its replacement fuse.
                var host = Child("The Last Shopper", transform, new Vector3(8f, 0f, 15.5f));
                host.transform.rotation = Quaternion.Euler(0f, -115f, 0f);
                rig = GhostRig.Attach(host);
                if (!rig || !rig.Ready) throw new InvalidOperationException("The Blender ghost did not load. Check the Unity Console.");
                rig.LockerDoor = props.LockerDoor;
                ghost = host.AddComponent<GhostPursuit>();
                Physics.SyncTransforms();
                ghost.Configure(player, rig, SliceProps.Approach, Caught);
                ghost.LockerDoorProgress = OnDoorForced;
                film = ShopperFilm.Build(transform, view, player, ghost, rig, alcove);
                ghost.FirstPursuit = OnFirstPursuit;
                ghost.Paused = true;
                effects = new SliceAudio(view.gameObject, host);
                SetMuted(PlayerPrefs.GetInt(QuietPreference, 0) != 0);
                SetComfort(PlayerPrefs.GetInt(ComfortPreference, 0) != 0);
                stage = Stage.Title;
                if (Practice) BeginRun();
                else
                {
                    title = new TitleScreen(view, NightShiftUnlocked);
                    title.Update(Screen.width, Screen.height, Input.mousePosition, muted, hud.ReducedMotion);
                    if (title.Visible && title.HasOriginalArt && title.CreatorText == TitleScreen.CreatorCredit)
                        Debug.Log("Last Shutter ready: live title, creator credit and mall loaded.");
                }
            }
            catch (Exception e)
            {
                EndBlackout();
                checkpoint.Clear();
                error = e.Message;
                stage = Stage.Fault;
                if (player) player.Paused = true;
                if (ghost) ghost.Paused = true;
                Debug.LogException(e, this);
            }
        }

        static GameObject Child(string label, Transform parent, Vector3 at)
        {
            var go = new GameObject(label);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            return go;
        }

        static void CursorMode(bool capture)
        {
            if (MobileInput19.Active) capture=false;
            CoopNetClient.WantsPointer(capture);
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
        }

        void SetComfort(bool enabled)
        {
            hud.ReducedMotion = enabled;
            player.ReducedMotion = enabled;
            props.ReducedMotion = enabled;
            if (Filming) film.SetComfort(enabled);
            TickOpening(0f);
        }

        void SetMuted(bool value)
        {
            muted = value;
            effects.Mute(value);
            TickOpening(0f);
        }

        // Keep captions on the PA clock even when a long frame requires a
        // shorter physics step. Pause and map still stop both together.
        void TickOpening(float dt)
        {
            if (opening == null || !opening.Active) return;
            opening.Tick(dt, muted, paused || mapOpen || Filming || reloading || !Playing, hud.ReducedMotion);
            effects.Announcement = opening.Active;
        }

        void BeginRun()
        {
            if (stage != Stage.Title || reloading) return;
            BuildLastCall23();
            if (NightShift) ApplyNightShift();
            title?.Dispose();
            title = null;
            paused = mapOpen = false;
            if (Practice)
            {
                // Restore only a previously earned pass. This new scene still
                // owns a locked cabinet, live spare, dormant shopper, untouched
                // shops, sealed lifts, both films and both escape sequences.
                opening.Finish();
                stage = Stage.Cabinet;
                passTaken = true;
                props.TakePass();
                player.Travel(DispatchCheckpoint.Spawn);
                player.transform.rotation = Quaternion.Euler(0f, DispatchCheckpoint.Yaw, 0f);
                Physics.SyncTransforms();
                Notify(NightShift ? L10n.T("Practice   /   Same locker: ", "Latihan   /   Loker yang sama: ") + hud.NightRoom + L10n.T("   /   [M] for route", "   /   Laluan [M]") :
                       L10n.T("Practice   /   Pass ready. Feed order saved on [M].", "Latihan   /   Pas tersedia. Urutan suis ada di [M]."), 4.2f);
            }
            else
            {
                stage = Stage.Pass;
                opening.Begin();
                TickOpening(0f);
            }
            player.Paused = ghost.Paused = false;
            previousPlayer = player.transform.position;
            previousGhost = ghost.transform.position;
            effects.Begin();
            CursorMode(true);
        }

        // Map and pause are mutually exclusive. Time, hearing, the locker hinge,
        // sprint regeneration and the pursuer all stop on the same game frame.
        void Suspend(bool value)
        {
            if (duo != null) { CoopControls(); return; }
            player.Paused = ghost.Paused = value || Filming;
            effects.Pause(value);
            TickOpening(0f);
            CursorMode(!value);
            if (!value)
            {
                previousPlayer = player.transform.position;
                previousGhost = ghost.transform.position;
                hud.SkipFrame();
            }
        }

        void SetMap(bool open)
        {
            if (!Playing || paused || Filming || cctv.Viewing || mapOpen == open) return;
            if (!open) PutAwayRecord();
            mapOpen = open;
            Suspend(open);
        }

        void Pause(bool value)
        {
            if (duo != null) { CoopPause(value); return; }
            if (!Playing || paused == value) return;
            if (value && cctv.Viewing) LeaveMonitor();
            bool alreadyFrozen = mapOpen;
            if (value) PutAwayRecord();
            mapOpen = false;
            paused = value;
            if (!alreadyFrozen || !value) Suspend(value);
            if (value) UpdatePauseView(Screen.width,Screen.height,Input.mousePosition);
            else pauseScreen?.Hide();
        }

        void UpdatePauseView(int width,int height,Vector3 pointer)
        {
            if (!paused || !Playing || reloading || !view || !player) return;
            if (pauseScreen == null) pauseScreen = new PauseScreen(view);
            Vector3 feet=player.transform.position;
            bool dock=InBasement;
            string location=dock?L10n.T("B1  /  LOADING BAY", "B1  /  DOK"):
                SliceDisplay.BetweenFloors(feet)?(feet.x<0?L10n.T("WEST ESCALATOR", "ESKALATOR BARAT"):L10n.T("EAST ESCALATOR", "ESKALATOR TIMUR")):
                feet.y>=2f?L10n.T("LEVEL 2", "ARAS 2"):L10n.T("GROUND FLOOR", "ARAS BAWAH");
            bool open=dock && bay.Open;
            pauseScreen.Present(width,height,pointer,muted,hud.ReducedMotion,Practice,Leg,
                hud.ShiftObjective(feet,Leg,dock,open),location,Filming,player.Hidden,dock,open);
        }

        bool PauseShortcut(bool escape,bool alternate)
        {
            if (!alternate && (!escape || cctv.Viewing)) return false;
            Pause(!paused);
            return true;
        }

        bool PauseInput(bool keyboard,bool clicked,bool restart,Vector3 pointer,int width,int height)
        {
            if(!paused || !Playing || reloading)return false;
            var target=clicked?PauseScreen.Hit(pointer,width,height,Practice):PauseScreen.Action.None;
            if(Practice && (restart || target==PauseScreen.Action.LeavePractice))Restart();
            else if(keyboard || target==PauseScreen.Action.Resume)Pause(false);
            else if(target==PauseScreen.Action.Sound)ToggleSoundPreference();
            else if(target==PauseScreen.Action.Motion)ToggleMotionPreference();
            else return false;
            return true;
        }

        void RetryDispatch()
        {
            if (!CanRetryDispatch || !checkpoint.TryQueue(stage == Stage.Caught)) return;
            Reload();
        }

        void Restart()
        {
            if (reloading || (stage != Stage.Caught && stage != Stage.Escaped &&
                !(Practice && Playing && paused))) return;
            checkpoint.Clear();
            Reload();
        }

        void Reload()
        {
            reloading = true;
            try { SceneManager.LoadScene(gameObject.scene.buildIndex); }
            catch
            {
                reloading = false;
                checkpoint.Clear();
                throw;
            }
        }

        void OnApplicationFocus(bool focus) { if (!focus) { HoldEpilogue(); Pause(true); } }
        void OnApplicationPause(bool value) { if (value) { HoldEpilogue(); Pause(true); } }

        void ToggleSoundPreference()
        {
            SetMuted(!muted);
            PlayerPrefs.SetInt(QuietPreference, muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        void ToggleMotionPreference()
        {
            SetComfort(!hud.ReducedMotion);
            PlayerPrefs.SetInt(ComfortPreference, hud.ReducedMotion ? 1 : 0);
            PlayerPrefs.Save();
        }

        bool TitleInput(bool keyboard,bool pressed,Vector3 mouse,int width,int height)
        {
            if (stage != Stage.Title || reloading) return false;
            if (!keyboard && !(pressed && TitleScreen.Clicked(mouse,width,height)))
                return NightInput(false, pressed, mouse, width, height);
            BeginRun();
            return true;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        // Only standalone light nodes are switched. Never override Light.enabled
        // (owned by the blackout, breach and interlock), meshes, or collision.
        readonly System.Collections.Generic.List<GameObject> farLamps = new System.Collections.Generic.List<GameObject>(3);
        readonly System.Collections.Generic.List<GameObject> dockLamps = new System.Collections.Generic.List<GameObject>(12);
        bool farLit=true, dockLit=true;
        void BindWebLamps()
        {
            foreach (var lamp in GetComponentsInChildren<Light>(true))
            {
                var node=lamp.gameObject;
                if (!node.activeSelf || node.transform.childCount!=0 || node.GetComponent<Renderer>() ||
                    node.GetComponent<Collider>() || node.GetComponent<AudioSource>()) continue;
                for (var t=node.transform.parent; t && t!=transform; t=t.parent)
                {
                    if (t.name=="B1 / Receiving dock") { dockLamps.Add(node); break; }
                    if (t.name=="GALERI SERI  /  LEVEL 2" && node.transform.position.z>=49.5f)
                    { farLamps.Add(node); break; }
                }
            }
            WebLampView();
#if TWINS_QA
            Debug.Log("TWIN_QA LIGHT_NODES north="+farLamps.Count+" dock="+dockLamps.Count);
#endif
        }
        void WebLampView()
        {
            if (!view) return;
            var eye=view.transform.position;
            // The far L2 lamps are beyond the 44 m fog wall in the south
            // entrance. Restore them before approach or any monitor view.
            bool far=eye.z>=-4f || (cctv!=null && cctv.Viewing);
            if (farLit!=far)
            {
                farLit=far;
                foreach (var node in farLamps) if(node) node.SetActive(far);
            }
            // B1 is sealed below a solid slab. None of the six CCTV feeds
            // looks there; a partner can still use the full dock downstairs.
            bool dock=InBasement || eye.y< -2f;
            if (dockLit!=dock)
            {
                dockLit=dock;
                foreach (var node in dockLamps) if(node) node.SetActive(dock);
            }
        }
#endif

        void Update()
        {
            Touch19Context();
            RouteFrame23();
            TickLastCall23();
            TwRead21();
            if (reloading || stage == Stage.Fault) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            TwinWebQuality.Resize();
#endif
            if (duo != null) { CoopUpdate(); PaintWinchGrip(); return; }
            if (!CoopNetClient.AllowGameplay) return;
            bool enter = MobileInput19.Down(KeyCode.Return) || MobileInput19.Down(KeyCode.KeypadEnter);
            bool click = Input.GetMouseButtonDown(0);
            bool confirm = enter || click;
            if (MobileInput19.Down(KeyCode.V)) ToggleSoundPreference();
            if (MobileInput19.Down(KeyCode.H) && (stage == Stage.Title || Playing)) ToggleMotionPreference();
            if (MobileInput19.Down(KeyCode.F3)) hud.Metrics = !hud.Metrics;
            if (MobileInput19.Down(KeyCode.F4)) hud.Clean = !hud.Clean;

            if (stage == Stage.Title)
            {
                var mouse=Input.mousePosition;
                title?.Update(Screen.width, Screen.height, mouse, muted, hud.ReducedMotion);
                if (enter || !MobileInput19.Down(KeyCode.N) ||
                    !NightInput(true, false, mouse, Screen.width, Screen.height))
                    TitleInput(enter, click, mouse, Screen.width, Screen.height);
                return;
            }
            if (SecretEnding && EpilogueInput(confirm)) return;
            if (stage == Stage.Caught || stage == Stage.Escaped)
            {
                if (CanRetryDispatch && (MobileInput19.Down(KeyCode.C) ||
                    (Input.GetMouseButtonDown(0) && SliceDisplay.OnSecondaryRow(Input.mousePosition))))
                    RetryDispatch();
                else if (MobileInput19.Down(KeyCode.R) || confirm) Restart();
                return;
            }
            if (!Playing) return;
            bool escape = MobileInput19.Down(KeyCode.Escape);
            if (ReadingRecord) { RecordInput(escape, confirm); return; }
            bool directory = MobileInput19.Down(KeyCode.M);
            if (mapOpen)
            {
                if (escape || directory) SetMap(false);
                else if (MobileInput19.Down(KeyCode.P)) Pause(true);
                return;
            }
            if (PauseShortcut(escape, MobileInput19.Down(KeyCode.P))) return;
            if (paused)
            {
                var pointer=Input.mousePosition;
                PauseInput(enter,click,MobileInput19.Down(KeyCode.R),pointer,Screen.width,Screen.height);
                UpdatePauseView(Screen.width,Screen.height,pointer);
                return;
            }
            // The main lens is on loan to the film. Input, doors, clocks,
            // cranking, radio repeats and all objectives resume together.
            if (Filming) return;
            if (directory && !cctv.Viewing) { SetMap(true); return; }
            if (MobileInput19.Down(KeyCode.J) && CanOpenJournal) { OpenJournal(); return; }
            if (!cctv.Viewing && !player.Hidden && MobileInput19.Down(KeyCode.F)) effects.Torch(flash.enabled);

            float dt = Mathf.Min(.0667f, Time.deltaTime);
            elapsed += dt;
            TickBlackout(dt);
            TickOpening(Mathf.Max(0f, Time.unscaledDeltaTime));
            hud.Sample(Time.unscaledDeltaTime, view.pixelWidth, view.pixelHeight);
            lockerMotion = Mathf.Max(0f, lockerMotion - dt);
            noticeTime = Mathf.Max(0f, noticeTime - dt);
            TickExtras(dt);
            Optional17Tick(dt);
            if (cctv.Viewing)
            {
                // The viewer owns these keys while the world keeps moving.
                float wheel = Input.mouseScrollDelta.y;
                int step = MobileInput19.Down(KeyCode.LeftArrow) || wheel < 0f ? -1 :
                    MobileInput19.Down(KeyCode.Q) || MobileInput19.Down(KeyCode.RightArrow) || wheel > 0f ? 1 : 0;
                MonitorInput(step, MobileInput19.Down(KeyCode.R), escape || MobileInput19.Down(KeyCode.E));
                if (cctv.Viewing) cctv.Tick(dt);
                return;
            }
            available = Nearby();
            if (twTap21 && twHit21.kind==1) UseSolo21();
            if (InBasement)
            {
                TickCrank(dt, MobileInput19.Held(KeyCode.E) || (twHold21 && twHit21.kind==1 && twHit21.id==(int)ActionPoint.Crank));
                if (available == ActionPoint.Crank)
                {
                    if (bay.Open) available = Nearby();
                    return;
                }
            }
            if (MobileInput19.Down(KeyCode.E))
            {
                if (available == ActionPoint.None) LockedHint();
                else Interact(available);
                available = Nearby();
            }
            else if (available == ActionPoint.Relay)
            {
                if (MobileInput19.Down(KeyCode.Alpha1) || MobileInput19.Down(KeyCode.Keypad1)) EnterRelay(1);
                else if (MobileInput19.Down(KeyCode.Alpha2) || MobileInput19.Down(KeyCode.Keypad2)) EnterRelay(2);
                else if (MobileInput19.Down(KeyCode.Alpha3) || MobileInput19.Down(KeyCode.Keypad3)) EnterRelay(3);
                if (stage != Stage.Sequence) available = Nearby();
            }
        }

        bool shortcutMapped;
        float liftFade;

        string SidePrompt()
        {
            switch (available)
            {
                case ActionPoint.Cctv: return L10n.T("Watch live CCTV", "Lihat CCTV secara langsung");
                case ActionPoint.Radio:
                    return cctv.RadioOn ? L10n.T("Silence the radio", "Matikan radio") : lureCooldown <= 0f ? L10n.T("Turn on radio lure", "Pasang radio sebagai umpan") :
                        L10n.T("Radio charging / ", "Radio sedang dicas / ") + Mathf.CeilToInt(lureCooldown) + " s";
                case ActionPoint.Shop: return shopHint;
                case ActionPoint.Lift: return L10n.T("Take lift to B1 / Loading", "Turun ke Dok B1 dengan lif");
                case ActionPoint.ReturnLift: return L10n.T("Return to the mall", "Kembali ke pusat beli-belah");
                case ActionPoint.Crank: return L10n.T("Hold to raise shutter", "Tahan untuk buka pintu gulung");
                case ActionPoint.LoadingExit: return L10n.T("Escape via loading bay", "Lari keluar melalui dok");
                case ActionPoint.CallPhone23: return CallPrompt23(0);
                case ActionPoint.CallClock23: return CallPrompt23(1);
                case ActionPoint.CallTimer23: return CallPrompt23(2);
                case ActionPoint.Record: return records.Prompt(recordId);
                default: return null;
            }
        }

        void LeaveMonitor()
        {
            cctv.Close();
            player.Paused = !Playing || paused || mapOpen;
            available = Nearby();
        }

        void MonitorInput(int direction, bool radio, bool close)
        {
            if (!Playing || paused || mapOpen || Filming || !cctv.Viewing) return;
            if (close || !Within(cctv.EyePoint, 1.54f)) { LeaveMonitor(); return; }
            if (direction != 0) cctv.Cycle(direction > 0 ? 1 : -1);
            if (radio) ToggleRadio();
        }

        void StopRadio()
        {
            if (!cctv.RadioOn) return;
            lureTime = radioPulse = 0f;
            cctv.SetRadio(false);
            effects.Radio(cctv.RadioPoint, false);
        }

        void ToggleRadio()
        {
            if (cctv.RadioOn) { StopRadio(); return; }
            if (lureCooldown > 0f) return;
            lureTime = 11f;
            lureCooldown = 20f;
            radioPulse = 1.45f;
            cctv.SetRadio(true);
            effects.Radio(cctv.RadioPoint, true);
            ghost.HearRadio(cctv.LurePoint, 86f);
            if (!cctv.Viewing) Notify(L10n.T("Radio broadcasting. Move away from the shop.", "Radio berbunyi. Jauhi kedai itu."), 3.6f, true);
        }

        void Transfer(bool down)
        {
            if (Filming || down == InBasement || (down && stage != Stage.Exit)) return;
            if (down)
            {
                // The lift's mechanical chime is on the ground floor. Once
                // below it, neither footsteps nor a grab can travel through it.
                StopRadio();
                ghost.InvestigateNoise(bay.UpArrival, 24f);
                bay.InBasement = true;
                player.Travel(bay.DownArrival);
                ghost.RefreshBasement();
                effects.Lift(bay.ReturnCall);
                Notify(bay.Open ? L10n.T("Shutter raised. Cross the dock to escape.", "Pintu terbuka. Lintas dok untuk keluar.") :
                    L10n.T("B1 / Hold E at the crank. Noise carries.", "B1 / Tahan E pada engkol. Bunyinya kuat."), 4.5f);
            }
            else
            {
                bay.Breached = false;
                bayAlarm = ratchetTimer = 0f;
                player.Travel(bay.UpArrival);
                ghost.ReturnToMall();
                bay.InBasement = false;
                effects.Lift(bay.HallCall);
                Notify(L10n.T("Back on G. Your keycard still opens KELUAR.", "Kembali ke G. Kad akses masih boleh buka pintu KELUAR."), 3.5f);
            }
            previousPlayer = player.transform.position;
            previousGhost = ghost.transform.position;
            danger = 0f;
            liftFade = .32f;
        }

        void TickExtras(float dt)
        {
            if (!Playing || paused || mapOpen || Filming || dt <= 0f) return;
            liftFade = Mathf.Max(0f, liftFade - dt);
            lureCooldown = Mathf.Max(0f, lureCooldown - dt);
            if (cctv.RadioOn)
            {
                lureTime = Mathf.Max(0f, lureTime - dt);
                radioPulse -= dt;
                if (lureTime <= 0f) StopRadio();
                else if (radioPulse <= 0f)
                {
                    // A moving shopper can hear the next broadcast, but a
                    // visible player always takes priority over a fixed lure.
                    radioPulse = 1.45f;
                    ghost.HearRadio(cctv.LurePoint, 86f);
                }
            }
            shops.Tick(dt);
            if (!shortcutMapped && shops.ShortcutOpen)
            {
                shortcutMapped = true;
                ghost.RefreshGround();
                ghost.InvestigateNoise(shops.ShortcutPoint + Vector3.right, 15f);
            }
            if (!InBasement) return;
            ratchetTimer = Mathf.Max(0f, ratchetTimer - dt);
            if (bayAlarm <= 0f || ghost.InBasement) return;
            bayAlarm = Mathf.Max(0f, bayAlarm - dt);
            if (bayAlarm <= 2f && !bay.Breached)
            {
                bay.Breached = true;
                effects.Stairs();
                Notify(L10n.T("The stair door just opened behind you.", "Pintu tangga baru terbuka di belakang anda."), 2.1f, true);
            }
            if (bayAlarm <= 0f)
            {
                if (!ghost.EnterBay(bay.BreachPoint, bay.CrankPoint + Vector3.back))
                {
                    bayAlarm = .01f; // Wait for her real mall connector back to G.
                    return;
                }
                previousGhost = ghost.transform.position;
                Notify(L10n.T("She's in the loading bay.", "Dia dah masuk ke dok."), 2.8f, true);
            }
        }

        void TickCrank(float dt, bool held)
        {
            if (!Playing || paused || mapOpen || Filming || !InBasement || dt <= 0f) return;
            bool opened = bay.Open;
            bool winding = held && !opened && Nearby() == ActionPoint.Crank;
            if (winding)
            {
                if (!ghost.InBasement && bayAlarm <= 0f)
                {
                    bayAlarm = 5.4f;
                    Notify(L10n.T("The ratchet echoes up the stairwell.", "Bunyi engkol bergema di ruang tangga."), 2.8f, true);
                }
                if (ratchetTimer <= 0f)
                {
                    effects.Ratchet(bay.CrankPoint);
                    ratchetTimer = .72f;
                    ghost.InvestigateNoise(bay.CrankPoint + Vector3.back, 33f);
                }
            }
            bay.Tick(dt, winding);
            if (!opened && bay.Open)
            {
                ghost.RefreshBasement();
                effects.DockOpen(bay.CrankPoint);
                Notify(L10n.T("Shutter clear. Run through and press E!", "Pintu dah terbuka. Lari keluar dan tekan E!"), 3.4f, true);
            }
        }

        void Notify(string text, float seconds = 3.5f, bool alarm = false)
        {
            notice = text;
            warning = alarm;
            noticeTime = seconds;
        }

        // Locked fixtures can explain what is missing but cannot change the
        // active objective. Notes and switches survive leaving the station.
        void LockedHint()
        {
            if (InBasement) return;
            if (stage != Stage.Exit && Within(bay.HallCall, 1.96f))
                Notify(L10n.T("B1 lift locked. Get the security card first.", "Lif B1 terkunci. Ambil kad akses dahulu."), 3.4f, true);
            else if (stage == Stage.Pass && Within(FuseTarget, 1.95f))
                Notify(NightShift ? L10n.T("Cabinet locked. Get the pass at Dispatch.", "Kabinet terkunci. Ambil pas di Dispatch.") :
                       L10n.T("Stores is locked. Get the pass at Dispatch.", "Stor terkunci. Ambil pas di Dispatch."), 3.6f, true);
            else if (!FuseRecovered && Within(SliceProps.Breaker + Vector3.back * .22f, 1.85f))
                Notify(NightShift ? (passTaken ? L10n.T("No fuse. Level 2: ", "Tiada fius. Aras 2: ") + hud.NightRoom + "." :
                       L10n.T("No fuse. Get the pass at Dispatch on Level 2.", "Tiada fius. Ambil pas di Dispatch, Aras 2.")) :
                       L10n.T("No fuse. Check Stores on Level 2.", "Tiada fius. Periksa stor di Aras 2."), 3.6f, true);
            else if (stage != Stage.Exit && Within(SliceProps.Keycard, 1.8f))
                Notify(L10n.T("No power. Restart the feeds in Cinema Walk.", "Tiada elektrik. Hidupkan suis di Cinema Walk."), 3.6f, true);
            else if (Within(SliceProps.Exit + new Vector3(0, 1.23f, .19f), 1.96f))
                Notify(L10n.T("The south shutter needs your security card.", "Pintu gulung selatan perlukan kad akses."), 3.6f, true);
        }

        bool FuseRecovered => stage == Stage.Breaker || stage == Stage.Sequence ||
                           stage == Stage.Keycard || stage == Stage.Exit;

        // Work on a copy so the static, immutable station coordinates are
        // never passed by address. Fixtures are approached from the aisle.
        static bool SouthOf(Vector3 feet, Vector3 fixture, float clearance = 0f) =>
            feet.z < fixture.z - clearance;

        ActionPoint Nearby()
        {
            nearbyLocker = -1;
            if (!Playing || paused || mapOpen || Filming || cctv.Viewing) return ActionPoint.None;
            if (player.Hidden) return ActionPoint.Leave;
            Vector3 p = player.transform.position;
            if (InBasement)
            {
                if (p.y >= -3f) return ActionPoint.None;
                if (Want21(ActionPoint.ReturnLift) && p.z > bay.ReturnCall.z && Within(bay.ReturnCall, 2.05f)) return ActionPoint.ReturnLift;
                if (stage != Stage.Exit) return ActionPoint.None;
                if (Want21(ActionPoint.Crank) && !bay.Open && p.z < bay.CrankPoint.z && Within(bay.CrankPoint, 1.72f))
                    return ActionPoint.Crank;
                if (Want21(ActionPoint.LoadingExit) && bay.Open && p.z > 31.90f && Mathf.Abs(p.x) < 2.25f &&
                    Within(bay.EscapePoint + Vector3.up * 1.28f, 4f))
                    return ActionPoint.LoadingExit;
                return ActionPoint.None;
            }
            for (int i=0; i<props.LockerCount; ++i)
            {
                if (!Want21(ActionPoint.Locker) || (twFilter21 && twSub21!=i)) continue;
                Vector3 centre = props.LockerHide(i);
                Vector3 front = props.LockerApproach(i) - centre;
                if (Vector3.Dot(p - centre, front) < .45f * front.magnitude ||
                    Mathf.Abs(p.z - centre.z) > .89f || !Within(props.LockerTarget(i), 1.42f)) continue;
                nearbyLocker = i;
                return ActionPoint.Locker;
            }
            if (Want21(ActionPoint.Pass) && stage == Stage.Pass && SouthOf(p, SliceProps.Pass) &&
                (Within(SliceProps.Pass, 1.76f) || Within(SliceProps.Diagram, 1.20f)))
                return ActionPoint.Pass;
            if (Want21(stage == Stage.Cabinet ? ActionPoint.Cabinet : ActionPoint.Cartridge) && (stage == Stage.Cabinet || stage == Stage.Fuse) &&
                Vector3.Dot(p - FuseTarget, FuseFront) > 0f && Within(FuseTarget, 1.72f))
                return stage == Stage.Cabinet ? ActionPoint.Cabinet : ActionPoint.Cartridge;
            if (Want21(stage == Stage.Breaker ? ActionPoint.Switch : ActionPoint.Relay) && (stage == Stage.Breaker || stage == Stage.Sequence) && SouthOf(p, SliceProps.Relay) &&
                (Within(SliceProps.Breaker + Vector3.back * .22f, 1.68f) || Within(SliceProps.Relay, 1.68f)))
                return stage == Stage.Breaker ? ActionPoint.Switch : ActionPoint.Relay;
            if (Want21(ActionPoint.Card) && stage == Stage.Keycard && SouthOf(p, SliceProps.Keycard, .12f) &&
                Within(SliceProps.Keycard, 1.62f)) return ActionPoint.Card;
            if (Want21(ActionPoint.Gate) && stage == Stage.Exit && SouthOf(SliceProps.Exit, p, .1f) &&
                Within(SliceProps.Exit + new Vector3(0, 1.23f, .19f), 1.82f)) return ActionPoint.Gate;
            if (Mathf.Abs(p.y) < .28f)
            {
                if (Want21(ActionPoint.Cctv) && p.z < cctv.EyePoint.z && Within(cctv.EyePoint, 1.54f)) return ActionPoint.Cctv;
                if (Want21(ActionPoint.Radio) && p.z < 22.28f && Within(cctv.RadioPoint, 1.44f)) return ActionPoint.Radio;
                if (Want21(ActionPoint.Shop) && shops.TryFind(view.transform.position, TwAim21, out shopId, out shopHint))
                    return ActionPoint.Shop;
                if (Want21(ActionPoint.Lift) && stage == Stage.Exit && p.z > bay.HallCall.z && Within(bay.HallCall, 1.95f))
                    return ActionPoint.Lift;
            }
            recordId = Want21(ActionPoint.Record)?FindRecord():-1;
            return recordId >= 0 ? ActionPoint.Record : CallNear23();
        }

        bool Within(Vector3 target, float radius)
        {
            Vector3 d = target - player.transform.position;
            // Never offer a pickup on another level, even through an open void.
            if (d.y < -.10f || d.y > 2.08f) return false;
            d.y = 0;
            return d.sqrMagnitude <= radius * radius &&
                   !Physics.Linecast(view.transform.position, target, 1 << 8, QueryTriggerInteraction.Ignore);
        }

        void Interact(ActionPoint point)
        {
            // Check both stage and reach again, so a stale prompt can never skip a leg.
            int expectedShop = shopId;
            int expectedRecord = recordId;
            if (point == ActionPoint.None || point != Nearby() ||
                (point == ActionPoint.Record && expectedRecord != recordId) ||
                (point == ActionPoint.Shop && expectedShop != shopId)) return;
            switch (point)
            {
                case ActionPoint.CallPhone23: UseLastCall23(0); break;
                case ActionPoint.CallClock23: UseLastCall23(1); break;
                case ActionPoint.CallTimer23: UseLastCall23(2); break;
                case ActionPoint.Record:
                    ReadRecord(recordId);
                    break;
                case ActionPoint.Cctv:
                    cctv.Open();
                    player.Paused = cctv.Viewing;
                    if (cctv.Viewing) cctv.Tick(0f);
                    break;
                case ActionPoint.Radio:
                    ToggleRadio();
                    break;
                case ActionPoint.Shop:
                    string result = shops.Use(shopId);
                    if (shops.BatteryTaken && !player.BatteryBoost) player.FitBattery();
                    effects.ShopAction(shopId == 2 ? shops.ShortcutPoint : shops.BatteryPoint, shopId);
                    if (!string.IsNullOrEmpty(result)) Notify(result, 3.4f);
                    break;
                case ActionPoint.Lift:
                    Transfer(true);
                    break;
                case ActionPoint.ReturnLift:
                    Transfer(false);
                    break;
                case ActionPoint.Crank:
                    // The ratchet is a continuous hold, never a single tap.
                    break;
                case ActionPoint.LoadingExit:
                    bayEscaped = true;
                    goto case ActionPoint.Gate;
                case ActionPoint.Pass:
                    stage = Stage.Cabinet;
                    passTaken = true;
                    props.TakePass();
                    checkpoint.Earn();
                    effects.TakePass();
                    Notify(NightShift ? L10n.T("Fuse: ", "Fius: ") + hud.NightRoom + L10n.T("    /    Feed ", "    /    Suis ") + RelayHint + "    /    [M]" :
                           L10n.T("Feed order   ", "Urutan suis   ") + RelayHint + L10n.T("     •     Saved to your map [M]", "     •     Disimpan dalam pelan [M]"), 5.2f);
                    break;
                case ActionPoint.Cabinet:
                    stage = Stage.Fuse;
                    props.UnlockStores();
                    effects.OpenStores();
                    Notify(L10n.T("Pass accepted. Take the cartridge.", "Pas diterima. Ambil fius."), 2.1f);
                    break;
                case ActionPoint.Cartridge:
                    stage = Stage.Breaker;
                    props.PickUp();
                    blackout.Trigger();
                    effects.Pickup();
                    ghost.SetArmed(true);
                    // Removing the spare trips the fixed security desk alarm.
                    // She investigates the east wing, not the player upstairs.
                    ghost.InvestigateNoise(new Vector3(22f, 0f, 29f), 34f);
                    Notify(L10n.T("The lift moved by itself. Take the east escalator down.", "Lif bergerak sendiri. Turun ikut eskalator timur."), 5f, true);
                    BeginFilm(false);
                    break;
                case ActionPoint.Switch:
                    stage = Stage.Sequence;
                    relayStep = 0;
                    props.InstallFuse();
                    effects.FitFuse();
                    ghost.InvestigateNoise(SliceProps.Relay + Vector3.back, 58f);
                    Notify(L10n.T("Fuse seated. Follow the feed order saved on [M].", "Fius terpasang. Ikut urutan suis di [M]."), 3f);
                    break;
                case ActionPoint.Relay:
                    Notify(L10n.T("Dispatch note     /     ", "Nota Dispatch     /     ") + RelayHint, 3.5f);
                    break;
                case ActionPoint.Card:
                    props.TakeKeycard();
                    stage = Stage.Exit;
                    effects.CardRelease();
                    Notify(L10n.T("Card ready. South exit or east lift to B1.", "Kad tersedia. Pilih pintu selatan atau lif timur ke B1."), 4.3f);
                    ghost.InvestigateNoise(SliceProps.Keycard + Vector3.back * .95f, 32f);
                    break;
                case ActionPoint.Gate:
                    BeginSoloEscape18();
                    break;
                case ActionPoint.Locker:
                    activeLocker = nearbyLocker;
                    props.SetActiveLocker(activeLocker);
                    rig.LockerDoor = props.LockerDoorAt(activeLocker);
                    Vector3 hide = props.LockerHide(activeLocker);
                    ghost.NotifyLockerEnter(props.LockerApproach(activeLocker), hide);
                    player.Hidden = true;
                    player.transform.SetPositionAndRotation(hide, LockerRotation(0));
                    LockerChange();
                    break;
                case ActionPoint.Leave:
                    // Move the disabled controller to clear floor before turning it back on.
                    player.transform.SetPositionAndRotation(props.LockerApproach(activeLocker), LockerRotation(0));
                    player.Hidden = false;
                    view.fieldOfView = NormalFov;
                    LockerChange();
                    break;
            }
        }

        void EnterRelay(int number)
        {
            // The three real switches are not a modal menu: the player may
            // run for cover, keep partial progress and return at any time.
            if (number < 1 || number > 3 || stage != Stage.Sequence || Nearby() != ActionPoint.Relay) return;
            if (number != Circuit[relayStep])
            {
                relayStep = 0;
                props.CloseContact(0);
                effects.Contact(false);
                ghost.InvestigateNoise(SliceProps.Relay + Vector3.back, 58f);
                SoloRelayTrip23();
                return;
            }
            noticeTime = 0f;
            props.CloseContact(number);
            ++relayStep;
            if (relayStep < Circuit.Length)
            {
                effects.Contact(true);
                return;
            }
            stage = Stage.Keycard;
            props.PowerOn();
            blackout.RestoreSoon();
            ghost.PowerSurge();
            ghost.InvestigateNoise(SliceProps.Breaker + Vector3.back * .95f, 58f);
            effects.Relay();
            Notify(L10n.T("Power restored. Security released your card.", "Elektrik pulih. Ambil kad di Bilik Kawalan."), 3.8f);
        }

        Quaternion LockerRotation(float pitch) => Quaternion.Euler(pitch, props.LockerYaw(activeLocker), 0f);

        void LockerChange()
        {
            doorProgress = 0;
            forcedOpen = false;
            lockerMotion = .43f;
            previousPlayer = player.transform.position;
            effects.LockerPosition = props.LockerTarget(activeLocker);
            effects.Locker();
        }

        void OnDoorForced(float value)
        {
            if (duo != null) { CoopForced(value); return; }
            if (!player.Hidden || !Playing) return;
            if (!forcedOpen) effects.Rattle();
            forcedOpen = true;
            doorProgress = Mathf.Clamp01(value);
        }

        void Caught()
        {
            if (duo != null) { CoopCaught(); return; }
            if (!Playing || mapOpen || paused || Filming || InBasement != ghost.InBasement ||
                !ghost.CaptureSurface) return;
            if (cctv.Viewing) LeaveMonitor();
            StopRadio();
            stage = Stage.Scare;
            transition = 0f;
            player.Paused = ghost.Paused = true;
            captureFrom = view.transform.position;
            captureRotation = view.transform.rotation;
            flash.enabled = false;
            catchLight.enabled = !hud.ReducedMotion;
            effects.Caught();
        }

        void OnFirstPursuit()
        {
            if (duo != null) { CoopFirstPursuit(); return; }
            // Called by the live pursuer only after she has seen the actual
            // player and stepped toward it. A sighting on a moving step
            // still starts pursuit, but delay the camera cut to stable feet.
            if (!RevealSeen || ChaseSeen || !ghost.CanSeePlayer || !playerBody.enabled ||
                player.Hidden || InBasement != ghost.InBasement ||
                Mathf.Abs(player.transform.position.y - ghost.transform.position.y) >= .28f ||
                ghost.OnFlight || Escalator.InLane(player.transform.position) ||
                Escalator.IsRiding(player.transform.position)) return;
            BeginFilm(true);
        }

        void BeginFilm(bool chase)
        {
            if (Filming || !Playing || paused || mapOpen || reloading || player.Hidden) return;
            if (chase)
            {
                if (!RevealSeen || ChaseSeen) return;
                ChaseSeen = true;
                ghost.FirstPursuit = null;
            }
            else
            {
                if (RevealSeen || stage != Stage.Breaker) return;
                RevealSeen = true;
            }
            if (opening.Active)
            {
                opening.Finish();
                effects.Announcement = false;
            }
            soundTime = 0f;
            // Restore the physical operator view before borrowing the lens.
            // The radio, unlike the screen, can still play after the cut.
            if (cctv.Viewing) LeaveMonitor();
            available = ActionPoint.None;
            player.Paused = ghost.Paused = true;
            filmStartFrame = Time.frameCount;
            try
            {
                if (!chase) alcove.Pose(0f);
                film.Play(chase, hud.ReducedMotion);
                if (film.Active) effects.BeginFilm(chase);
            }
            finally
            {
                if (!film.Active) ReturnControl(chase);
            }
        }

        void ReturnControl(bool chase)
        {
            if (chase) ghost.ResumeFirstPursuit();
            else alcove.Pose(ShopperFilm.RevealDuration);
            effects.EndFilm(chase);
            previousPlayer = player.transform.position;
            previousGhost = ghost.transform.position;
            hud.SkipFrame();
            player.Paused = ghost.Paused = paused || mapOpen || !Playing || reloading;
            available = Nearby();
        }

        void SkipFilm()
        {
            if (!Filming || !Playing || paused || mapOpen || reloading) return;
            bool chase = film.Chase;
            try { film.Finish(); }
            finally { ReturnControl(chase); }
        }

        void AdvanceFilm()
        {
            // Never skip the frame which entered the shot. An E or Space
            // already down on the triggering frame belongs to gameplay.
            if (Time.frameCount == filmStartFrame) return;
            if (MobileInput19.Down(KeyCode.Space)) { SkipFilm(); return; }
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, .10f);
            bool chase = film.Chase;
            try
            {
                if (!chase) alcove.Pose(film.NextProgress(dt) * ShopperFilm.RevealDuration);
                film.Tick(dt);
            }
            finally
            {
                if (!film.Active) ReturnControl(chase);
            }
        }

        void TickAtrium(float dt)
        {
            // Live CCTV leaves the world running. Pause, map, film, title,
            // ending and retry gates use the same flags as the campaign.
            if(!(dt > 0f) || !Playing || paused || mapOpen || Filming || reloading) return;
            float step = Mathf.Min(dt, .0667f);
            atriumClock?.Tick(step);
            if(!hud.ReducedMotion) fountain?.Tick(step);
        }

        void LateUpdate()
        {
            LateWorld();
            ScaresAfterWorld();
#if TWINS_QA && UNITY_WEBGL && !UNITY_EDITOR
            ScareQaSample();
#endif
        }

        void LateWorld()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            WebLampView();
#endif
            if (duo != null) { CoopLate(); return; }
            if (paused || mapOpen || reloading) return;
            if (EpilogueActive) { AdvanceEpilogue(Time.unscaledDeltaTime); return; }
            if (Filming) { AdvanceFilm(); return; }
            float dt = Mathf.Min(.0667f, Time.unscaledDeltaTime);
            if (stage == Stage.Scare)
            {
                transition += dt;
                rig.Pose(dt, 0f, true, false, true);
                // Comfort mode holds the final player view and fades to black.
                // The sound, capture and restart timing remain unchanged.
                if (!hud.ReducedMotion)
                {
                    Transform face = rig.EyeLine;
                    Vector3 target = face.position - ghost.transform.up * .045f;
                    Vector3 sight = ghost.transform.forward;
                    float pull = Mathf.SmoothStep(0f, 1f, transition / .195f);
                    float jolt = Mathf.Exp(-5.3f * transition) * Mathf.Sin(transition * 93f);
                    var close = target + sight * (.32f + .032f * jolt);
                    view.transform.SetPositionAndRotation(Vector3.Lerp(captureFrom, close, pull),
                        Quaternion.Slerp(captureRotation, Quaternion.LookRotation(-sight) * Quaternion.Euler(0, 0, 7f * jolt), pull));
                    view.fieldOfView = Mathf.Lerp(NormalFov, 49f, pull);
                    catchLight.intensity = .26f + .095f * jolt;
                }

                props.Tick(dt, doorProgress, false);
                // The timeline is frozen through the scare. Restore only
                // once the existing matte is opaque rather than pop the lights.
                if (transition >= 1f) EndBlackout();
                if (transition >= 1.04f) { stage = Stage.Caught; CursorMode(false); }
                return;
            }
            if (stage == Stage.Escaping)
            {
                transition += dt;
                props.Tick(dt, 0, !bayEscaped && !soloB2Escaped18);
                // Both doors share the same ending matte. The epilogue and
                // route card receive the unchanged pre-blackout lighting.
                if (transition >= .78f) EndBlackout();
                if (transition >= .79f)
                {
                    stage = Stage.Escaped;
                    CompleteNightShiftUnlock();
                    CursorMode(false);
                }
                if (SecretEnding) BeginEpilogue();
                return;
            }
            if (!Playing) return;

            TickAtrium(Time.deltaTime);
            float swing = Mathf.Sin(Mathf.PI * Mathf.Clamp01(lockerMotion / .43f));
            props.Tick(dt, Mathf.Max(doorProgress, swing), false);
            if (player.Hidden)
            {
                // The sealed Blender door has stamped louvers. Use an optical point
                // just outside one slit until the door has swung clear, then pull back.
                float reveal = hud.ReducedMotion ? 0f :
                    Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.52f, .89f, doorProgress));
                Vector3 centre = props.LockerHide(activeLocker);
                Vector3 direction = (props.LockerApproach(activeLocker) - centre).normalized;
                view.transform.SetPositionAndRotation(
                    centre + direction * Mathf.Lerp(.49f, .02f, reveal) + Vector3.up * 1.71f,
                    LockerRotation(hud.ReducedMotion ? 0f : 3f));
                view.fieldOfView = hud.ReducedMotion ? NormalFov : 61f;
            }

            var p = player.transform.position;
            var g = ghost.transform.position;
            float proximity = 1f - Mathf.InverseLerp(.8f, 9f, Vector3.Distance(g, p));
            bool sameFloor = ghost.GroundedWithPlayer;
            bool localThreat = sameFloor || ghost.CanSeePlayer;
            danger = Mathf.MoveTowards(danger, FuseRecovered && localThreat ? proximity : 0f, dt * 2f);
            Vector3 walk = p - previousPlayer, stalk = g - previousGhost;
            walk.y = stalk.y = 0f;
            bool grounded = !player.Hidden && playerBody && playerBody.enabled && playerBody.isGrounded;
            effects.InSight = ghost.CanSeePlayer;
            HearSearch(dt, sameFloor, stalk.sqrMagnitude > .000001f);
            float stride = Escalator.InLane(p) ? player.GroundDistanceThisFrame : walk.magnitude;
            effects.Tick(dt, grounded ? stride : 0f, localThreat ? stalk.magnitude : 0f, player.IsSprinting, danger);
            previousPlayer = p;
            previousGhost = g;
        }

        // Describe an actual nearby stop or resumption, never a remote
        // target or hidden state on another floor. Sound off keeps captions.
        void HearSearch(float dt, bool sameFloor, bool moving)
        {
            soundTime = Mathf.Max(0f, soundTime - dt);
            bool stopped = ghost.Listening, sweeping = ghost.Sweeping && moving;
            bool pauseCue = stopped && !heardStop, stepCue = sweeping && heardPause;
            heardStop = stopped;
            if (!stopped && !ghost.Sweeping) heardPause = false;
            if (!sameFloor || !FuseRecovered || ghost.CanSeePlayer)
            {
                soundTime = 0f;
                heardPause = false;
                return;
            }
            if (!pauseCue && !stepCue) return;
            heardPause = false;
            Vector3 source = ghost.transform.position + Vector3.up * 1.60f;
            Vector3 ear = view.transform.position;
            if ((ear - source).sqrMagnitude > 8.5f * 8.5f ||
                Physics.Linecast(ear, source, 1 << 8, QueryTriggerInteraction.Ignore)) return;
            if (pauseCue)
            {
                heardPause = true;
                effects.ListeningBreath();
            }
            soundCaption = pauseCue ? L10n.T("Her footsteps stop.", "Bunyi langkahnya terhenti.") : L10n.T("Her footsteps start again.", "Bunyi langkahnya kedengaran lagi.");
            soundTime = 1.35f;
        }

        int Leg => (int)stage - (int)Stage.Pass;

        Vector3 Goal
        {
            get
            {
                if (InBasement) return bay.Open ? bay.EscapePoint + Vector3.up * 1.55f : bay.CrankPoint;
                if (stage == Stage.Pass) return SliceProps.Pass + Vector3.up * .37f;
                if (stage == Stage.Cabinet || stage == Stage.Fuse) return FuseTarget + Vector3.up * .32f;
                if (stage == Stage.Breaker) return SliceProps.Breaker + Vector3.up * .69f;
                if (stage == Stage.Sequence) return SliceProps.Relay + Vector3.up * .53f;
                if (stage == Stage.Keycard) return SliceProps.Keycard + Vector3.up * .38f;
                return SliceProps.Exit + Vector3.up * 2.05f;
            }
        }

        void DrawOriginalHUD17()
        {
            if (duo != null) { CoopDraw(); return; }
            if (Event.current.type != EventType.Repaint || (paused && Playing)) return;
            if (ReadingRecord || EpilogueActive) return;
            if (Filming && !paused)
            {
                film.Draw(hud.Clean);
                return;
            }
            if (Playing && !mapOpen && !paused && cctv.Viewing)
            {
                cctv.Draw(lureCooldown, lureCooldown <= 0f || cctv.RadioOn);
                return;
            }
            hud.Begin();
            try
            {
                if (stage == Stage.Fault) { hud.Fault(error); return; }
                hud.Practice = Practice;
                hud.DispatchReady = CanRetryDispatch;
                hud.SoundCue = opening.Active ? opening.Caption : soundTime > 0f ? soundCaption : LastCallCaption23;
                hud.FilmPaused = paused && Filming;
                hud.Dock = InBasement;
                hud.DockProgress = bay.Progress;
                hud.DockOpen = bay.Open;
                hud.DockEscaped = bayEscaped; hud.ParkEscape18=soloB2Escaped18; hud.CaseReport18=Bag18Debrief();
                hud.DockAlarm = bayAlarm;
                hud.DockPursuit = ghost.InBasement;
                hud.RadioOn = cctv.RadioOn;
                hud.Boosted = player.BatteryBoost;
                hud.Shortcut = shops.ShortcutOpen;
                hud.SidePrompt = SidePrompt();
                hud.VisitorRecordCount = RecordsFound;
                if (mapOpen)
                {
                    DrawRouteMap23();
                    return;
                }
                if (stage == Stage.Title) return;
                if (stage == Stage.Caught || stage == Stage.Escaped)
                {
                    hud.Card(false, false, stage == Stage.Caught, elapsed, muted);
                    if (SecretEnding) hud.RecordResult();
                }
                else if (stage == Stage.Scare || stage == Stage.Escaping)
                {
                    bool scare = stage == Stage.Scare;
                    hud.Fade(Mathf.InverseLerp(scare ? (hud.ReducedMotion ? .05f : .65f) : .25f, scare ? 1f : .78f, transition));
                }
                else if (Playing)
                {
                    if (player.Hidden) hud.Slits(doorProgress);
                    if (lockerMotion > 0 && !hud.ReducedMotion) hud.Fade(Mathf.Clamp01(lockerMotion / .24f));
                    if (!hud.Clean)
                    {
                        int prompt = player.Hidden && forcedOpen ? (int)ActionPoint.Forced : (int)available;
                        hud.Play(view, Leg, Goal, prompt, player.Hidden, player.Stamina, danger, muted,
                                 player.transform.position, relayStep, noticeTime > 0f ? notice : null, warning);
                        if (CanOpenJournal && RecordsFound > 0) hud.RecordKey(RecordsFound);
                    }
                }

                if (Playing && !paused && liftFade > 0f && !hud.ReducedMotion)
                    hud.Fade(Mathf.Clamp01(liftFade / .32f));
                if (hud.Metrics && Playing && !paused)
                    hud.Stats(ghost.StateLabel, ghost.CanSeePlayer);
            }
            finally { hud.End(); }
        }

        void OnDestroy()
        {
            DisposeLastCall23();
            StopScares();
            CoopDispose();
            blackout.End();
            DisposeBlackoutLighting();
            CursorMode(false);
            if (ghost) ghost.FirstPursuit = null;
            title?.Dispose();
            DisposeRecords();
            pauseScreen?.Dispose();
            opening?.Dispose();
            film?.Dispose();
            alcove?.Dispose();
            cctv?.Dispose();
            shops?.Dispose();
            bay?.Dispose();
            effects?.Dispose();
            props?.Dispose();
            surfaces?.Dispose();
            fixtures?.Dispose();
            fountain?.Dispose();
            atriumClock?.Dispose();
            if (grade)
            {
                foreach (var component in grade.components) if (component) Destroy(component);
                Destroy(grade);
            }
        }
    }
}

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        // Unity QA can run both escape routes without changing a player's profile.
        static string NightPrefix => Application.isEditor || Application.isBatchMode ?
            "LastShutter.QA." : "LastShutter.";
        static string NightUnlockKey => NightPrefix + "NightShift.v1";
        static string NightSeedKey => NightPrefix + "NightSeed.v1";

        bool fullEscape;
        public bool NightShiftUnlocked { get; private set; }
        public int NightSeed { get; private set; } = -1;
        public bool NightShift => NightSeed >= 0;
        public int NightSite => NightShift ? NightSeed % 3 : -1;
        public Vector3 FuseTarget { get; private set; } = SliceProps.Fuse;
        public Vector3 FuseFront => NightSite == 0 ? Vector3.forward : Vector3.back;

        // All three are on the real upper slab, outside the public landing
        // and clear of the original side racks, floor inlay and bench legs.
        static readonly Vector3[] NightCabinets =
        {
            new Vector3(-14.10f, 4f, 38.95f), // West gallery, facing the aisle to the north.
            new Vector3(  8.55f, 4f, 48.35f), // To the left of the Stores entrance.
            new Vector3( 13.60f, 4f, 55.00f)  // East end of the Stores electrical riser.
        };

        // Nine combinations from three reversible circuits and three lockers.
        // No reads or writes to the simulation's random number generator.
        static int NightRoute(int seed) => 1 + ((seed % 3 + (seed / 3) % 3) % 3);

        static int FreshNightSeed(int previous)
        {
            int seed = Guid.NewGuid().GetHashCode() & 0x3fffffff;
            if (previous < 0) return seed;
            // Every span of nine consecutive seeds covers all nine combinations.
            while (seed % 3 == previous % 3 || NightRoute(seed) == NightRoute(previous)) ++seed;
            return seed;
        }

        bool SaveNightPreference(string key, int value)
        {
            try
            {
                PlayerPrefs.SetInt(key, value);
                PlayerPrefs.Save();
                return true;
            }
            catch (PlayerPrefsException e)
            {
                Debug.LogWarning("Night Shift preference could not be saved: " + e.Message, this);
                return false;
            }
        }

        void CompleteNightShiftUnlock()
        {
            if (stage != Stage.Escaped || !fullEscape || Practice || NightShift || NightShiftUnlocked) return;
            NightShiftUnlocked = SaveNightPreference(NightUnlockKey, 1);
            hud.NightResult = NightShiftUnlocked ?
                L10n.T("NIGHT SHIFT UNLOCKED    /    Press N on the title screen.", "SYIF MALAM DIBUKA    /    Tekan N di menu utama.") :
                L10n.T("Night Shift could not be saved. Check storage space.", "Syif Malam gagal disimpan. Semak ruang storan.");
        }

        bool NightInput(bool keyboard, bool pressed, Vector3 mouse, int width, int height)
        {
            if (stage != Stage.Title || reloading || !NightShiftUnlocked ||
                !(keyboard || (pressed && TitleScreen.NightClicked(mouse,width,height)))) return false;
            return StartNightShift(FreshNightSeed(PlayerPrefs.GetInt(NightSeedKey, -1)));
        }

        bool StartNightShift(int seed)
        {
            if (stage != Stage.Title || reloading || Practice || !NightShiftUnlocked || seed < 0) return false;
            NightSeed = seed;
            SaveNightPreference(NightSeedKey, seed);
            BeginRun();
            return true;
        }

        void ApplyNightShift()
        {
            checkpoint.NightSeed = NightSeed;
            hud.NightSite = NightSite;
            var cabinet = NightCabinets[NightSite];
            FuseTarget = cabinet + Vector3.up * 1.22f + FuseFront * .31f;
            props.PlaceNightCabinet(cabinet, NightSite == 0);
            effects.FusePosition = FuseTarget;
            Physics.SyncTransforms();
            ghost.SetNightPatrol(NightRoute(NightSeed));
        }
    }
}

// VISITOR 17  /  GALERI SERI
// Optional, per-attempt environmental story. The same three sheets can be
// found in any order. Nothing is serialized to a save or to a checkpoint.
namespace LastShutter
{
    using System.Collections.Generic;
    using System.IO;
    using UnityEngine.UI;
    using Object = UnityEngine.Object;

    internal sealed class VisitorLedger
    {
        static readonly string[] LabelsEn = { "visitor slip", "lift log", "closing report" };
        static readonly string[] LabelsMs = { "slip pelawat", "log lif", "laporan penutupan" };
        static string[] Labels => L10n.BM ? LabelsMs : LabelsEn;
        internal int Count { get; private set; }
        internal int Page { get; private set; }
        internal bool Complete => bits == 7;
        int bits;

        internal bool Has(int index) => (uint)index < 3u && (bits & (1 << index)) != 0;
        internal string Prompt(int index) => (uint)index >= 3u ? null :
            (Has(index) ? L10n.T("Reread ", "Baca semula ") : L10n.T("Read ", "Baca ")) + Labels[index] + "   /   17";

        internal bool Open(int index)
        {
            if ((uint)index >= 3u) return false;
            if (!Has(index))
            {
                bits |= 1 << index;
                ++Count;
            }
            Page = index;
            return true;
        }

        internal void Browse(int direction)
        {
            if (Count < 2 || direction == 0) return;
            int step = direction < 0 ? 2 : 1;
            for (int i = 1; i < 3; ++i)
            {
                int next = (Page + i * step) % 3;
                if (Has(next)) { Page = next; return; }
            }
        }
    }

    public sealed partial class SliceDemo
    {
        // Mounting planes come from the jade face, concourse south wall and
        // north passage slat. Probe points sit proud of the finished clips.
        static readonly Vector3[] RecordWalls = {
            new Vector3(-5.64f, 5.47f, 36.465f),
            new Vector3(13.75f, 1.47f, 12.500f),
            new Vector3(0f, 1.47f, 37.8235f)
        };
        static Vector3 RecordNormal(int id) => id == 1 ? Vector3.forward : Vector3.back;
        static Vector3 RecordFace(int id) =>
            (id==1 ? CoopStores.LiftLogPosition(RecordWalls[1]) : RecordWalls[id]) + RecordNormal(id) * .045f;
        readonly VisitorLedger records = new VisitorLedger();
        RecordFittings recordFittings;
        RecordPanel recordPanel;
        int recordId = -1;
        bool pageOpen;
        public int RecordsFound => records.Count;
        public bool ReadingRecord => pageOpen && mapOpen;
        public bool RecordArtReady => recordFittings != null && recordFittings.Printed;
        public bool SecretEnding => stage == Stage.Escaped && records.Complete;
        bool CanOpenJournal => Playing && !reloading && !paused && !mapOpen && !Filming &&
                               !cctv.Viewing && !player.Hidden && !forcedOpen;

        void BuildRecords()
        {
            recordFittings = new RecordFittings();
            recordFittings.Build(transform, RecordWalls);
        }

        int FindRecord()
        {
            if (!CanOpenJournal || InBasement) return -1;
            Vector3 eye = view.transform.position;
            for (int i = 0; i < 3; ++i)
            {
                Vector3 face = RecordFace(i), delta = face - eye;
                if (delta.sqrMagnitude > 4.52f || Vector3.Dot(RecordNormal(i), delta) >= -.05f ||
                    (twFilter21 && twSub21!=i) || Vector3.Dot(TwAim21, delta.normalized) < .76f) continue;
                if (Within(face, 1.85f)) return i;
            }
            return -1;
        }

        void ReadRecord(int index)
        {
            // A saved prompt alone never grants a record. Verify both its
            // identity and the physical hit before opening a paused reader.
            if (!CanOpenJournal || index < 0 || FindRecord() != index || !records.Open(index)) return;
            OpenJournal();
        }

        void OpenJournal()
        {
            if (!CanOpenJournal) return;
            if (records.Count == 0)
            {
                Notify(L10n.T("Look for cream notices marked 17. Press E to read.", "Cari nota berwarna krim bertanda 17. Tekan E untuk baca."), 3.4f);
                return;
            }
            if (recordPanel == null) recordPanel = new RecordPanel(view, recordFittings.Print);
            SetMap(true);
            if (!mapOpen) return;
            pageOpen = true;
            available = ActionPoint.None;
            recordPanel.Show(records);
        }

        void PageRecord(int direction)
        {
            if (!ReadingRecord) return;
            records.Browse(direction);
            recordPanel.Show(records);
        }

        void PutAwayRecord()
        {
            if (!pageOpen) return;
            pageOpen = false;
            recordPanel?.Hide();
        }

        void CloseRecord()
        {
            if (!ReadingRecord) return;
            SetMap(false);
            available = Nearby();
        }

        void RecordInput(bool escape, bool confirm)
        {
            if (MobileInput19.Down(KeyCode.P)) { Pause(true); return; }
            if (MobileInput19.Down(KeyCode.M)) { PutAwayRecord(); return; }
            if (Input.GetMouseButtonDown(0))
            {
                int tab = recordPanel.PointedRecord(Input.mousePosition);
                if (tab >= 0)
                {
                    // Tabs may suggest unvisited places, but never unlock them.
                    if (records.Has(tab)) { records.Open(tab); recordPanel.Show(records); }
                    return;
                }
            }
            if (escape || MobileInput19.Down(KeyCode.J) || MobileInput19.Down(KeyCode.E) || confirm)
            {
                CloseRecord();
                return;
            }
            float wheel = Input.mouseScrollDelta.y;
            if (MobileInput19.Down(KeyCode.RightArrow) || wheel < 0f) PageRecord(1);
            else if (MobileInput19.Down(KeyCode.LeftArrow) || wheel > 0f) PageRecord(-1);
            else recordPanel.Show(records);
        }

        // This tail runs on a completed shift, not on the chase clock. It
        // never decides whether to award an escape, a time or an unlock.
        const float EndingSeconds = 9.2f;
        bool showingEnding, heldEnding, restoredTorch;
        Vector3 restoredPosition;
        Quaternion restoredRotation;
        float restoredLens, endingTime;
        AudioSource returnSound;
        AudioClip returnChime;
        readonly List<Renderer> hiddenInEnding = new List<Renderer>();
        public bool EpilogueActive => showingEnding && SecretEnding;

        void BeginEpilogue()
        {
            if (!SecretEnding || showingEnding || reloading) return;
            restoredPosition = view.transform.localPosition;
            restoredRotation = view.transform.localRotation;
            restoredLens = view.fieldOfView;
            restoredTorch = flash.enabled;
            showingEnding = true;
            heldEnding = false;
            endingTime = 0f;
            // A different route may have left the pursuer in this exact
            // corridor. Hide only visible surfaces, never move the AI.
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
                if (!r.forceRenderingOff) { r.forceRenderingOff = true; hiddenInEnding.Add(r); }
            flash.enabled = false;
            if (recordPanel == null) recordPanel = new RecordPanel(view, recordFittings.Print);
            FrameEpilogue();
            PlayReturnChime();
        }

        void FrameEpilogue()
        {
            // The same static composition as the comfort-mode lift reveal.
            // This time the car is empty. A narrow view widens the lens.
            Vector3 eye = new Vector3(11f, 1.412f, 16.78f);
            view.transform.SetPositionAndRotation(eye,
                Quaternion.LookRotation(new Vector3(11f, 1.443f, 12.92f) - eye));
            float aspect = Mathf.Max(.5f, view.aspect);
            view.fieldOfView = Mathf.Max(44f, 2f * Mathf.Rad2Deg * Mathf.Atan(.39f / aspect));
            float t = hud.ReducedMotion ? 2.1f : Mathf.Clamp(endingTime - 3.52f, 0f, 2.1f);
            alcove.Pose(t);
            recordPanel.ShowEnding(endingTime, heldEnding, muted);
        }

        void AdvanceEpilogue(float seconds)
        {
            if (!EpilogueActive || reloading) return;
            if (returnSound) returnSound.mute = muted;
            if (!heldEnding && seconds > 0f) endingTime += Mathf.Min(seconds, .1f);
            if (endingTime >= EndingSeconds) { SkipEpilogue(); return; }
            FrameEpilogue();
        }

        void HoldEpilogue()
        {
            if (!EpilogueActive || heldEnding) return;
            heldEnding = true;
            if (returnSound) returnSound.Pause();
            FrameEpilogue();
        }

        bool EpilogueInput(bool confirm)
        {
            if (!EpilogueActive)
            {
                bool replay = Input.GetMouseButtonDown(0) && SliceDisplay.OnRecordReplay(Input.mousePosition);
                if (!MobileInput19.Down(KeyCode.J) && !replay) return false;
                BeginEpilogue();
                return true;
            }
            if (MobileInput19.Down(KeyCode.R)) { SkipEpilogue(); return false; }
            if (MobileInput19.Down(KeyCode.H)) ToggleMotionPreference();
            if (MobileInput19.Down(KeyCode.Space)) { SkipEpilogue(); return true; }
            bool toggle = MobileInput19.Down(KeyCode.P) || MobileInput19.Down(KeyCode.Escape);
            if (heldEnding && (toggle || confirm))
            {
                heldEnding = false;
                if (returnSound) returnSound.UnPause();
            }
            else if (toggle) HoldEpilogue();
            else if (confirm) SkipEpilogue();
            return true;
        }

        void SkipEpilogue()
        {
            if (!showingEnding) return;
            showingEnding = heldEnding = false;
            if (returnSound) returnSound.Stop();
            recordPanel?.Hide();
            foreach (var r in hiddenInEnding) if (r) r.forceRenderingOff = false;
            hiddenInEnding.Clear();
            alcove?.Pose(ShopperFilm.RevealDuration);
            if (view)
            {
                view.transform.localPosition = restoredPosition;
                view.transform.localRotation = restoredRotation;
                view.fieldOfView = restoredLens;
            }
            if (flash) flash.enabled = restoredTorch;
        }

        // Four impacts, the first pair damped by a palm, the answering
        // pair higher and fainter, then one soft two-tone lift bell.
        static float[] ReturnSamples(int rate)
        {
            var data = new float[rate * 6];
            void Strike(double start, double pitch, double gain, double decay, double duration)
            {
                int offset = (int)(rate * start);
                int n = Math.Min(data.Length - offset, (int)(duration * rate));
                double w = Math.PI * 2 * pitch;
                for (int j = 0; j < n; j++)
                {
                    double t = (double)j / rate;
                    double env = (1 - Math.Exp(-t * 720)) * Math.Exp(-t * decay) *
                                 Math.Min(1, (n - 1 - j) * 120.0 / rate);
                    double x = Math.Sin(t * w) + .34 * Math.Sin(t * w * 2.44) +
                               .17 * Math.Sin(t * w * 4.31);
                    data[offset+j] += (float)(gain * env * x);
                }
            }
            Strike(1.14, 111, .42, 18, .4);
            Strike(1.54, 116, .39, 17, .5);
            Strike(3.03, 184, .33, 13, .6);
            Strike(3.43, 182, .30, 14, .6);
            Strike(4.05, 659.255, .13, 4, 1.3);
            Strike(4.47, 493.883, .12, 3.7, 1.4);
            return data;
        }

        void PlayReturnChime()
        {
            if (!returnChime)
            {
                const int rate = 24000;
                var data = ReturnSamples(rate);
                returnChime = AudioClip.Create("Lif 04 | two knocks", data.Length, 1, rate, false);
                if (!returnChime || !returnChime.SetData(data, 0))
                {
                    if (returnChime) ReleaseRecord(returnChime);
                    returnChime = null;
                    Debug.LogWarning("Lift bell unavailable. The full caption is still shown.");
                    return;
                }
                returnSound = view.gameObject.AddComponent<AudioSource>();
                returnSound.playOnAwake = false;
                returnSound.spatialBlend = 0f;
                returnSound.dopplerLevel = 0f;
                returnSound.clip = returnChime;
                returnSound.volume = .62f;
            }
            returnSound.mute = muted;
            returnSound.Play();
        }

        static void ReleaseRecord(Object o)
        {
            if (!o) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        void DisposeRecords()
        {
            SkipEpilogue();
            if (returnSound) { returnSound.Stop(); returnSound.clip = null; ReleaseRecord(returnSound); }
            ReleaseRecord(returnChime);
            recordPanel?.Dispose();
            recordFittings?.Dispose();
        }

        // One small print atlas, three die-cut clips, three draws. These
        // are not pickup hitboxes; the mall's real walls own all collision.
        sealed class RecordFittings
        {
            readonly List<Mesh> meshes = new List<Mesh>();
            readonly List<Vector3> vertices = new List<Vector3>(), normals = new List<Vector3>();
            readonly List<Vector2> coordinates = new List<Vector2>();
            readonly List<int> indices = new List<int>();
            GameObject holder;
            Material finish;
            public bool Printed { get; private set; }
            public Texture2D Print { get; private set; }

            internal static Rect Cell(int i) =>
                new Rect((i * 320 + 2f) / 1280f, 9f / 448f, 316f / 1280f, 437f / 448f);
            static Rect Swatch(int i) => new Rect((i+.5f) * .25f, 3.5f / 448f, 0f, 0f);

            void ReadPrint()
            {
                Print = new Texture2D(2, 2, TextureFormat.RGB24, true) {
                    name = "Daftar pelawat | 17", wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Trilinear, anisoLevel = 3
                };
                try
                {
                    string path = "Lif17.png";
                    Printed = PacketIO.SmallPrint(path) &&
                        ImageConversion.LoadImage(Print, PacketIO.ReadBytes(path), false) &&
                        Print.width == 1280 && Print.height == 448;
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException ||
                                          e is UnityException || e is ArgumentException)
                {
                    Debug.LogWarning("Visitor register: " + e.Message);
                }
                if (Printed) { Print.Apply(true, true); return; }

                // Retain an identifiable red 17 at every position if the
                // external print was lost. All text still appears in the reader.
                Debug.LogWarning("Missing or unreadable Lif17.png. Using simple visitor labels.");
                ReleaseRecord(Print);
                Print = new Texture2D(1280, 448, TextureFormat.RGB24, true) {
                    name = "Visitor label | 17", wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Trilinear
                };
                var paper = new Color32(226, 210, 169, 255);
                var ink = new Color32(43, 51, 45, 255);
                var red = new Color32(136, 46, 29, 255);
                var data = new Color32[1280 * 448];
                for (int y = 0; y < 448; ++y)
                    for (int x = 0; x < 1280; ++x)
                    {
                        int u = x % 320;
                        Color32 c = paper;
                        if (y < 8) c = x < 320 ? ink : x < 960 ? paper : red;
                        else if (u >= 20 && u < 300 && y >= 232 && y < 396)
                        {
                            bool one = u >= 96 && u < 120;
                            bool seven = y > 345 && u >= 151 && u <= 236 ||
                                         Math.Abs(u - 164 - (y-260) * .58f) < 11;
                            c = y < 264 || y > 367 || !(one || seven) ? red : paper;
                        }
                        else if (u > 24 && u < 290 && y > 40 && y < 220 && y%31 < 3) c = ink;
                        data[y*1280+x] = c;
                    }
                Print.SetPixels32(data);
                Print.Apply(true, true);
            }

            public void Build(Transform parent, Vector3[] anchors)
            {
                ReadPrint();
                holder = Child("Archives | Night register 17", parent, Vector3.zero);
                finish = new Material(Shader.Find("Universal Render Pipeline/Lit")) {
                    name = "L17 | ink on foolscap"
                };
                finish.SetColor("_BaseColor", new Color(.89f, .89f, .89f));
                finish.SetTexture("_BaseMap", Print);
                finish.SetFloat("_Metallic", 0f);
                finish.SetFloat("_Smoothness", .17f);
                finish.EnableKeyword("_EMISSION");
                finish.SetTexture("_EmissionMap", Print);
                finish.SetColor("_EmissionColor", new Color(.23f, .218f, .203f));
                for (int i=0;i<3;i++) Sheet(i, anchors[i]);
            }

            void Quad(Vector3 center, Vector3 right, Vector3 up, Rect uv)
            {
                int i = vertices.Count;
                Vector3 p = center - (right + up) * .5f;
                Vector3 normal = Vector3.Cross(up, right).normalized;
                vertices.Add(p); vertices.Add(p+up); vertices.Add(p+up+right); vertices.Add(p+right);
                for (int j=0;j<4;j++) normals.Add(normal);
                coordinates.Add(uv.min); coordinates.Add(new Vector2(uv.xMin, uv.yMax));
                coordinates.Add(uv.max); coordinates.Add(new Vector2(uv.xMax, uv.yMin));
                indices.Add(i); indices.Add(i+1); indices.Add(i+2);
                indices.Add(i); indices.Add(i+2); indices.Add(i+3);
            }

            // Open back: never lay a second face over the wall, a 2 mm
            // stand-off covers the mounting tabs under the edge of the sheet.
            void Pad(float x, float y, float start, float end, float width, float height, int sample)
            {
                var c = new Vector3(x, y, -(start+end)*.5f);
                var r = Vector3.right*width;
                var u = Vector3.up*height;
                var d = Vector3.forward*(end-start);
                Rect uv = Swatch(sample);
                Quad(c-d*.5f,r,u,uv);
                Quad(c+r*.5f,d,u,uv); Quad(c-r*.5f,-d,u,uv);
                Quad(c+u*.5f,r,d,uv); Quad(c-u*.5f,r,-d,uv);
            }

            void Sheet(int id, Vector3 wall)
            {
                vertices.Clear(); normals.Clear(); coordinates.Clear(); indices.Clear();
                Pad(0,0,.002f,.016f,.417f,.581f,0);
                Pad(0,.003f,.016f,.019f,.409f,.564f,1);
                // Four adjoining, very gently curling strips form the page.
                float[] edge = { .267f, .112f, -.065f, -.209f, -.269f };
                float[] bow  = { .023f, .021f, .022f, .025f, .031f };
                Rect cell = Cell(id);
                for (int k=0;k<edge.Length-1;k++)
                {
                    var a = new Vector3(0,edge[k],-bow[k]);
                    var b = new Vector3(0,edge[k+1],-bow[k+1]);
                    float v = (edge[k+1] - edge[4]) / .536f;
                    float h = (edge[k] - edge[k+1]) / .536f;
                    Quad((a+b)*.5f,Vector3.right*.386f,a-b,
                        new Rect(cell.x,cell.y+v*cell.height,cell.width,h*cell.height));
                }
                Pad(0,.262f,.018f,.030f,.140f,.040f,0);
                Pad(0,.264f,.030f,.033f,.134f,.028f,2);
                Pad(0,.246f,.030f,.037f,.148f,.009f,1);
                for (int s=-1; s<=1; s+=2)
                    Pad(.054f*s,.265f,.033f,.035f,.009f,.009f,0);
                Pad(.133f,.280f,.016f,.025f,.060f,.032f,3);
                var mesh = new Mesh { name = "17 | " + (id == 0 ? "Daftar" : id == 1 ? "Lif" : "Rondaan") };
                meshes.Add(mesh);
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, coordinates);
                mesh.SetTriangles(indices,0);
                mesh.RecalculateBounds();
                var obj = Child(mesh.name, holder.transform, wall);
                obj.layer = 8;
                if (id == 1)
                {
                    obj.transform.localRotation = Quaternion.Euler(0f,180f,0f);
                    CoopStores.MountLiftLog(obj.transform);
                }
                obj.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = obj.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = finish;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                mesh.UploadMeshData(true);
            }

            public void Dispose()
            {
                if (holder) holder.SetActive(false);
                ReleaseRecord(holder);
                foreach (var mesh in meshes) ReleaseRecord(mesh);
                ReleaseRecord(finish);
                ReleaseRecord(Print);
            }
        }

        // A camera plane lets the player inspect the actual document at
        // any resolution. Printed Malay is paired with a larger transcript.
        // The camera never moves during reading and the world is held.
        sealed class RecordPanel
        {
            static readonly Color Paper = new Color32(247,238,213,255);
            static readonly Color Brass = new Color32(235,187,125,255);
            static readonly Color Muted = new Color32(197,203,182,255);
            static readonly Color Clear = new Color32(155,220,191,255);
            static readonly Color Metal = new Color32(31,34,29,255);
            static readonly Color Edge = new Color32(143,112,70,255);
            static readonly Color Black = new Color32(10,14,13,246);
            static readonly Color Rust = new Color32(156,58,39,255);
            static readonly string[] TimesEn = {
                "01:58     /     L2     DISPATCH", "02:17     /     G     STAFF LIFT", "02:26     /     G     SERVICE PASSAGE"
            };
            static readonly string[] TimesMs = {
                "01:58     /     ARAS 2     DISPATCH", "02:17     /     G     LIF STAF", "02:26     /     G     LALUAN SERVIS"
            };
            static string[] Times => L10n.BM ? TimesMs : TimesEn;
            static readonly string[] NamesEn = { "The visitor slip", "The lift call", "The final sweep" };
            static readonly string[] NamesMs = { "Slip pelawat", "Panggilan dari lif", "Rondaan terakhir" };
            static string[] Names => L10n.BM ? NamesMs : NamesEn;
            static readonly string[] BodyEn = {
                "Mariam came in after closing to collect a blue baju kurung for her daughter, Ina.\n\nI gave her pass 17 and sent her down in the staff lift.",
                "The car stopped between G and B1.\n\n\"Please tell Ina I'm here. I always knock twice so she knows it's me.\"\n\nTwo knocks. Then the line went dead.",
                "Sixteen staff in. Sixteen out. The guard put a zero in the visitors' column.\n\nThe box beside Lift 04 is still blank."
            };
            static readonly string[] BodyMs = {
                "Mariam datang selepas waktu tutup untuk mengambil baju kurung biru buat anaknya, Ina.\n\nSaya beri dia pas 17 dan suruh dia turun guna lif staf.",
                "Lif tersangkut antara G dengan B1.\n\n\"Tolong beritahu Ina saya di sini. Saya selalu ketuk dua kali supaya dia tahu itu saya.\"\n\nDua ketukan. Talian pun terputus.",
                "Enam belas staf masuk. Enam belas keluar. Pengawal mencatat sifar di ruang pelawat.\n\nPetak di sebelah Lif 04 masih kosong."
            };
            static string[] Body => L10n.BM ? BodyMs : BodyEn;
            static readonly string[] NotesEn = {
                "No one signed her out.",
                "The call came from inside Lift 04.",
                "In pencil: \"There's still someone in the lift.\""
            };
            static readonly string[] NotesMs = {
                "Tiada siapa merekodkan waktu dia keluar.",
                "Panggilan itu datang dari dalam Lif 04.",
                "Catatan pensel: \"Masih ada orang dalam lif.\""
            };
            static string[] Notes => L10n.BM ? NotesMs : NotesEn;
            static readonly string[] PlacesEn = { "L2    Dispatch", "G    Staff lift", "G    Service passage" };
            static readonly string[] PlacesMs = { "Aras 2    Dispatch", "G    Lif staf", "G    Laluan servis" };
            static string[] Places => L10n.BM ? PlacesMs : PlacesEn;
            static readonly string[] CountText = { "0 / 3", "1 / 3", "2 / 3", "3 / 3" };
            static readonly string[] EndCaptionsEn = {
                "Outside, you say her name and knock twice on the shutter.",
                "[Two softer knocks answer from the staff lift.]",
                "[The lift bell rings. The car is empty.]",
                "A name appears in the register. This time, no one follows you."
            };
            static readonly string[] EndCaptionsMs = {
                "Di luar, anda menyebut namanya dan mengetuk pintu gulung dua kali.",
                "[Dua ketukan perlahan membalas dari lif staf.]",
                "[Loceng lif berbunyi. Lif itu kosong.]",
                "Satu nama muncul dalam daftar. Kali ini, tiada siapa mengekori anda."
            };
            static string[] EndCaptions => L10n.BM ? EndCaptionsMs : EndCaptionsEn;
            readonly Camera eye;
            readonly GameObject root;
            readonly RectTransform plane;
            readonly Font font;
            readonly RawImage shade, back, frame, band, sheet, shadow, rule, line;
            readonly RawImage[] pins = new RawImage[3];
            readonly Text[] tabs = new Text[3];
            readonly Rect[] tabRects = new Rect[3];
            readonly Text head, code, heading, storyText, note, keys, pageStatus;
            int previousWidth, previousHeight, mode = -1, active = -1, seen = -1;
            float vertical;
            bool onHold, silent;

            public RecordPanel(Camera camera, Texture2D texture)
            {
                eye = camera;
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                root = new GameObject("Galeri Seri | Visitor 17",typeof(RectTransform),typeof(Canvas));
                plane = (RectTransform)root.transform;
                plane.SetParent(eye.transform,false);
                Canvas canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = eye;
                canvas.sortingOrder = 216;
                shade = Block("Ambient hold", Black);
                frame = Block("Aged edge", Edge);
                back = Block("Register cover", Metal);
                band = Block("Marker", Rust);
                rule = Block("Header rule", Edge);
                line = Block("Key rule", Edge);
                shadow = Block("Page shadow", Black);
                sheet = Block("Filing copy", Color.white);
                sheet.texture = texture;
                head = Type(15, Brass, true);
                code = Type(15, Muted, true, TextAnchor.MiddleRight);
                heading = Type(36, Paper, true);
                storyText = Type(21, Paper, false);
                note = Type(18, Brass, true);
                keys = Type(16, Muted, false);
                pageStatus = Type(16, Clear, true, TextAnchor.MiddleRight);
                for (int i=0; i<3; i++)
                {
                    pins[i] = Block("Register tab", Edge);
                    tabs[i] = Type(15, Muted, true);
                }
                Hide();
            }

            RawImage Block(string label, Color color)
            {
                var go = new GameObject(label,typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
                go.transform.SetParent(plane,false);
                var g = go.GetComponent<RawImage>();
                g.texture = Texture2D.whiteTexture;
                g.color = color;
                g.raycastTarget = false;
                return g;
            }
            Text Type(int size, Color color, bool bold, TextAnchor anchor = TextAnchor.MiddleLeft)
            {
                var go = new GameObject("Type",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));
                go.transform.SetParent(plane,false);
                var g = go.GetComponent<Text>();
                g.font = font;
                g.fontSize = size;
                g.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
                g.color = color;
                g.alignment = anchor;
                g.supportRichText = g.raycastTarget = false;
                g.horizontalOverflow = HorizontalWrapMode.Wrap;
                g.verticalOverflow = VerticalWrapMode.Truncate;
                g.resizeTextForBestFit = true;
                g.resizeTextMinSize = size - 3;
                g.resizeTextMaxSize = size;
                return g;
            }
            static void At(Graphic item,float x,float y,float width,float height)
            {
                var t = item.rectTransform;
                t.anchorMin = t.anchorMax = t.pivot = new Vector2(0,1);
                t.anchoredPosition = new Vector2(x,-y);
                t.sizeDelta = new Vector2(width,height);
                item.enabled = width > 0 && height > 0;
            }
            bool Size(int kind,int page,int count,bool held,bool muted,out float w,out float h,out bool narrow)
            {
                int px = Mathf.Max(1,Screen.width), py = Mathf.Max(1,Screen.height);
                narrow = (float)px/py < 1.28f;
                float scale = narrow ? Mathf.Min(px/646f,py/756f) : Mathf.Min(px/1000f,py/590f);
                w = px / scale; h = py / scale;
                if (mode == kind && active == page && seen == count && onHold == held && silent == muted &&
                    previousWidth == px && previousHeight == py && Mathf.Abs(vertical-eye.fieldOfView) < .001f)
                    return false;
                mode = kind; active = page; seen = count; onHold = held; silent = muted;
                previousWidth = px; previousHeight = py;
                vertical = eye.fieldOfView;
                float depth = eye.nearClipPlane + .007f;
                plane.localPosition = Vector3.forward * depth;
                plane.sizeDelta = new Vector2(w,h);
                plane.localScale = Vector3.one*(2*depth*Mathf.Tan(vertical*.5f*Mathf.Deg2Rad)/h);
                At(shade,-2,-2,w+4,h+4);
                if (!root.activeSelf) root.SetActive(true);
                return true;
            }

            public int PointedRecord(Vector3 pointer)
            {
                if (mode != 0 || !root.activeInHierarchy) return -1;
                Vector2 p = new Vector2(pointer.x*plane.sizeDelta.x/Mathf.Max(1,Screen.width),
                    (Screen.height-pointer.y)*plane.sizeDelta.y/Mathf.Max(1,Screen.height));
                for (int i=0;i<3;i++) if (tabRects[i].Contains(p)) return i;
                return -1;
            }

            public void Show(VisitorLedger file)
            {
                int i = file.Page;
                if (!Size(0,i,file.Count,false,false,out var w,out var h,out var slim)) return;
                float ww = slim ? 604 : 930, hh = slim ? 718 : 528;
                float x = (w-ww)*.5f, y = (h-hh)*.5f;
                shade.color = new Color32(3,6,5,182);
                At(frame,x,y,ww,hh); At(back,x+1,y+1,ww-2,hh-2);
                At(band,x+1,y+1,7,hh-2);
                At(head,x+29,y+11,ww-179,33);
                head.text = L10n.T("GALERI SERI    /    04 SEP 1998    /    VISITOR 17", "GALERI SERI    /    04 SEP 1998    /    PELAWAT 17");
                At(rule,x+29,y+54,ww-58,1);
                float photoW = slim ? 116 : 274, photoH = photoW*1.38f;
                float photoY = y + (slim ? 79 : 77);
                At(shadow,x+37,photoY+6,photoW+3,photoH+3);
                At(sheet,x+32,photoY,photoW,photoH);
                sheet.uvRect = RecordFittings.Cell(i);
                float xx = x + (slim ? 173 : 343);
                float tw = x+ww-29-xx;
                At(heading,xx,y+(slim ? 123 : 106),tw,54);
                heading.text = Names[i];
                At(pageStatus,xx,y+(slim ? 89 : 76),tw,28);
                pageStatus.alignment = TextAnchor.MiddleLeft;
                pageStatus.text = Times[i];
                pageStatus.color = Brass;
                float left = slim ? x+31 : xx;
                float width = x+ww-29-left;
                At(storyText,left,y+(slim ? 250 : 164),width,slim ? 224 : 182);
                storyText.alignment = TextAnchor.UpperLeft;
                storyText.text = Body[i];
                At(note,left,y+(slim ? 473 : 343),width,52);
                note.text = Notes[i];
                float row = y + hh - 122;
                float len = width / 3f;
                for (int j=0; j<3; j++)
                {
                    float cx = left + j*len;
                    tabRects[j] = new Rect(cx,row-3,len-8,49);
                    At(pins[j],cx,row,len-8,4);
                    pins[j].color = j==i ? Brass : file.Has(j) ? Clear : Edge;
                    At(tabs[j],cx,row+7,len-7,38);
                    tabs[j].color = j==i ? Brass : file.Has(j) ? Clear : Muted;
                    tabs[j].text = Places[j];
                }
                At(line,x+29,y+hh-60,ww-58,1);
                At(keys,x+30,y+hh-55,ww-117,48);
                keys.text = (file.Count > 1 ? L10n.T("Left / Right   Browse       ", "Kiri / Kanan   Selak       ") : "") +
                            L10n.T("E / Esc / J   Close       M   Map", "E / Esc / J   Tutup       M   Pelan");
                if (slim)
                {
                    // The count sits beside the smaller sheet on tall screens.
                    At(code,x+ww-130,y+11,100,33);
                    code.text = CountText[file.Count];
                }
                else
                {
                    At(code,x+ww-200,y+11,170,33);
                    code.text = L10n.T("RECORDS    ", "REKOD    ") + CountText[file.Count];
                }
            }

            public void ShowEnding(float seconds,bool hold,bool muted)
            {
                int phase = seconds < 2.86f ? 0 : seconds < 4.05f ? 1 : seconds < 5.55f ? 2 : 3;
                if (!Size(1,phase,3,hold,muted,out var w,out var h,out var slim)) return;
                bool signed = phase == 3;
                shade.color = new Color32(6,10,9,(byte)(signed ? 165 : 12));
                At(frame,0,0,0,0); At(rule,0,0,0,0); At(line,0,0,0,0);
                At(back,-1,-1,w+2,55);
                At(head,26,8,w-238,37);
                head.text = hold ? L10n.T("PLAYBACK HELD", "TAYANGAN DIJEDA") : L10n.T("GALERI SERI    /    LIFT 04", "GALERI SERI    /    LIF 04");
                At(code,w-233,8,204,37);
                code.text = hold ? L10n.T("P  /  ESC    Resume", "P  /  ESC    Sambung") : muted ? L10n.T("MUTED", "BISU") : L10n.T("AFTER CLOSING", "SELEPAS TUTUP");
                for (int j=0;j<3;j++) pins[j].enabled = tabs[j].enabled = false;
                At(band,0,h-126,w,126);
                band.color = Black;
                At(storyText,18,h-121,w-36,70);
                storyText.text = EndCaptions[phase];
                storyText.alignment = TextAnchor.MiddleCenter;
                At(keys,12,h-49,w-24,34);
                keys.alignment = TextAnchor.MiddleCenter;
                keys.text = L10n.T("Space   Skip       P   Pause       H   Reduced motion       V   Sound", "Space   Langkau      P   Jeda      H   Kurangkan gerakan      V   Bunyi");
                heading.enabled = pageStatus.enabled = note.enabled = signed;
                shadow.enabled = sheet.enabled = signed;
                if (!signed) return;
                float xx = w*.5f - (slim ? 275 : 326), yy = (h-71)*.5f;
                float sw = slim ? 175 : 212;
                At(shadow,xx+7, yy-.69f*sw+7, sw+1, 1.38f*sw);
                At(sheet,xx, yy-.69f*sw, sw, 1.38f*sw);
                sheet.uvRect = RecordFittings.Cell(3);
                float x = xx+sw+35;
                At(pageStatus,x,yy-83,330,31);
                pageStatus.alignment = TextAnchor.MiddleLeft;
                pageStatus.text = L10n.T("VISITOR   /   17", "PELAWAT   /   17");
                pageStatus.color = Clear;
                At(heading,x,yy-47,355,54);
                heading.text = "MARIAM";
                At(note,x,yy+20,338,41);
                note.text = L10n.T("PULANG    /    SIGNED OUT", "PULANG    /    REKOD LENGKAP");
            }
            public void Hide()
            {
                mode = -1;
                if (root) root.SetActive(false);
            }
            public void Dispose() { Hide(); ReleaseRecord(root); }
        }
    }

    internal sealed partial class SliceDisplay
    {
        public void RecordKey(int count)
        {
            string label = count >= 3 ? L10n.T("Journal   3 / 3", "Jurnal   3 / 3") : count == 2 ? L10n.T("Journal   2 / 3", "Jurnal   2 / 3") : L10n.T("Journal   1 / 3", "Jurnal   1 / 3");
            Fill(22,172,165,29,Ink);
            Key(26,175,22,"J",Gold);
            Text(56,173,124,27,label,14,Paper,true);
        }
        static Rect ReplayPanel(float width,float height) =>
            new Rect(width*.055f+494,(height-182)*.5f,392,182);

        public static bool OnRecordReplay(Vector3 mouse)
        {
            float scale = UiScale;
            return ReplayPanel(Screen.width/scale,Screen.height/scale)
                .Contains(new Vector2(mouse.x/scale,(Screen.height-mouse.y)/scale));
        }

        public void RecordResult()
        {
            Rect b = ReplayPanel(w,h);
            float x = b.x, y = b.y;
            bool hover = OnRecordReplay(Input.mousePosition);
            Fill(x,y,b.width,b.height,Night);
            Fill(x,y,4,182,Gold);
            Text(x+23,y+18,345,25,L10n.T("SECRET ENDING    /    VISITOR FILE", "PENGAKHIRAN RAHSIA    /    FAIL PELAWAT"),14,Gold,true);
            Text(x+22,y+44,345,45,L10n.T("VISITOR 17", "PELAWAT 17"),32,Paper,true);
            Text(x+24,y+91,345,25,L10n.T("Mariam's last visit is finally over.", "Akhirnya, Mariam dapat pulang."),16,Paper);
            Fill(x+20,y+129,351,33,hover ? Rim : Dim);
            Key(x+24,y+134,23,"J",Gold);
            Text(x+57,y+133,302,25,L10n.T("Replay the closing scene", "Tonton semula babak akhir"),15,Paper,true);
        }
    }
}

// END VISITOR 17

namespace LastShutter
{
    public sealed partial class SliceDemo
    {
        readonly EmergencyBlackout blackout = new EmergencyBlackout();
        BlackoutLighting blackoutLighting;

        public bool BlackoutActive => IsCoop ? coopDarkness > .001f : blackout.Active;
        public float BlackoutDarkness => IsCoop ? coopDarkness : blackout.Darkness;
        public float BlackoutElapsed => blackout.Elapsed;

        void BuildBlackoutLighting()
        {
            try { blackoutLighting = BlackoutLighting.Build(transform); }
            catch (Exception e)
            {
                // A bespoke lighting rig must not make a missing visual
                // effect into a failure to start the shift.
                Debug.LogWarning("Emergency blackout lighting unavailable: " + e.Message, this);
            }
        }

        void TickBlackout(float dt)
        {
            if (!blackout.Tick(dt)) return;
            if (blackoutLighting == null) return;
            try { blackoutLighting.Apply(blackout.Darkness); }
            catch (Exception e)
            {
                Debug.LogWarning("Emergency blackout lighting stopped: " + e.Message, this);
                DisposeBlackoutLighting();
            }
        }

        void EndBlackout()
        {
            if (!blackout.End() || blackoutLighting == null) return;
            try { blackoutLighting.Restore(); }
            catch (Exception e)
            {
                Debug.LogWarning("Emergency blackout lighting could not restore: " + e.Message, this);
                DisposeBlackoutLighting();
            }
        }

        void DisposeBlackoutLighting()
        {
            var lights = blackoutLighting;
            blackoutLighting = null;
            if (lights == null) return;
            try { lights.Dispose(); }
            catch (Exception e)
            {
                Debug.LogWarning("Emergency blackout lighting could not close: " + e.Message, this);
            }
        }
    }
}
