using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastShutter
{
    // A pair of in-engine inserts. No stand-in shopper, second camera, post
    // stack or duplicate listener. SliceDemo owns the simulation clock and
    // pauses the actual player, shopper, and interactions during both edits.
    public sealed class ShopperFilm : IDisposable
    {
        public const float RevealDuration = 5.8f, ChaseDuration = 2.7f;
        public const float DoorCut = 1.58f, TurnCut = 3.86f, ReachCut = 1.10f;
        const int Walls = 1 << 8;
        const float Matte = .095f;

        public bool Active { get; private set; }
        public bool Chase { get; private set; }
        public bool Reduced { get; private set; }
        public int Shot { get; private set; }
        public float Seconds { get; private set; }
        public float Duration => Chase ? ChaseDuration : RevealDuration;
        public float Progress => Mathf.Clamp01(Seconds / Duration);
        public Camera CinematicCamera { get; private set; }
        public Vector3 Focus { get; private set; }
        public float Lens { get; private set; }
        public bool ClearSight { get; private set; }
        public Vector3 SavedLocalPosition { get; private set; }
        public Quaternion SavedLocalRotation { get; private set; }
        public Transform SavedParent { get; private set; }
        public float SavedFov { get; private set; }
        public float SavedNear { get; private set; }
        public bool SavedTorch { get; private set; }

        readonly GhostRig rig;
        readonly GhostPursuit shopper;
        readonly Transform hero;
        readonly Light torch, fill, rim;
        readonly GameObject lamps;
        readonly Transform lens;
        GUIStyle label;
        double time;
        bool disposed;
        Vector3 playerEye, actor, axis;
        Vector3 railA, railB, fixedAim;
        float fixedLens;
        int railShot, transitionShot;
        Vector3 switchPosition, switchFocus;
        float switchLens, switchTime;

        public static ShopperFilm Build(Transform parent,Camera main,SlicePlayer player,
                                       GhostPursuit ghost,GhostRig rig,ShopperAlcove alcove)
        {
            if (!parent || !main || !player || !ghost || !rig || alcove == null)
                throw new ArgumentException("Film requires the mall, main camera, actors and lift.");
            return new ShopperFilm(parent,main,player,ghost,rig);
        }

        ShopperFilm(Transform parent,Camera main,SlicePlayer player,GhostPursuit ghost,GhostRig rig)
        {
            this.rig = rig;
            shopper = ghost;
            hero = player.transform;
            CinematicCamera = main;
            lens = main.transform;
            var hand = lens.Find("Hand torch");
            torch = hand ? hand.GetComponent<Light>() : null;
            lamps = new GameObject("Shopper | portrait lights");
            lamps.transform.SetParent(parent,false);
            lamps.SetActive(false);
            fill = Lamp("Service bounce",new Color(.76f,.935f,1f),2.45f);
            rim = Lamp("Brake light",new Color(1f,.392f,.208f),2.25f);
        }

        Light Lamp(string name,Color tint,float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(lamps.transform,false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = tint;
            light.range = range;
            light.shadows = LightShadows.None;
            // Do not light the whole concourse, or brighten a dark stairwell
            // behind a wall, when the film is cut in the middle of a chase.
            light.cullingMask = 1 << rig.gameObject.layer;
            return light;
        }

        public void Play(bool chase,bool reduced) => PlayFrom(chase, reduced, hero.position);

        internal void PlayFrom(bool chase, bool reduced, Vector3 guardFeet)
        {
            if (disposed || Active) return;
            Chase = chase; Reduced = reduced;
            Seconds = 0f; time = 0; transitionShot = Shot = railShot = 0;
            SavedParent = lens.parent;
            SavedLocalPosition = lens.localPosition;
            SavedLocalRotation = lens.localRotation;
            SavedNear = CinematicCamera.nearClipPlane;
            SavedFov = CinematicCamera.fieldOfView;
            SavedTorch = torch && torch.enabled;
            playerEye = guardFeet + Vector3.up * SlicePlayer.EyeHeight;
            actor = shopper.transform.position;
            axis = playerEye - actor;
            axis.y = 0f;
            axis = axis.sqrMagnitude < .0001f ? shopper.transform.forward : axis.normalized;

            Active = true;
            try
            {
                if (torch) torch.enabled = false;
                lens.SetParent(null,true);
                CinematicCamera.nearClipPlane = Mathf.Min(.026f,SavedNear);
                lamps.SetActive(true);
                // The first rendered frame must already be at the lift, even
                // if the caller just made the hidden shopper visible.
                Sample();
            }
            catch { Finish(); throw; }
        }

        public void SetComfort(bool reduced)
        {
            if (Reduced == reduced) return;
            Reduced = reduced;
            if (!Active) return;
            // Keep the last fully rendered frame while paused; ease out of a
            // dolly on resume. Never interpolate between different cuts.
            switchPosition = lens.position;
            switchFocus = Focus;
            switchLens = Lens;
            switchTime = Seconds;
            transitionShot = Shot;
            railShot = 0;
        }

        public float NextProgress(float dt)
        {
            if (!Active || !Valid(dt)) return Progress;
            return Mathf.Clamp01((float)((time + dt) / Duration));
        }
        static bool Valid(float dt) => dt > 0f && !float.IsInfinity(dt);

        public void Tick(float dt)
        {
            if (!Active || !Valid(dt)) return;
            time += dt;
            if (time >= Duration - .000001) { Finish(); return; }
            Seconds = (float)time;
            try { Sample(); }
            catch { Finish(); throw; }
        }

        // One exit for natural end, skip, scene teardown or interrupted shot.
        // The hand torch's prior switch state belongs to the player, not us.
        public void Finish()
        {
            if (!Active) return;
            Active = false;
            Seconds = Duration;
            try
            {
                if (rig) rig.FinishFilm(Chase);
            }
            finally
            {
                if (lamps) lamps.SetActive(false);
                if (lens)
                {
                    lens.SetParent(SavedParent ? SavedParent : null,false);
                    lens.localPosition = SavedLocalPosition;
                    lens.localRotation = SavedLocalRotation;
                }
                if (CinematicCamera)
                {
                    CinematicCamera.nearClipPlane = SavedNear;
                    CinematicCamera.fieldOfView = SavedFov;
                }
                if (torch) torch.enabled = SavedTorch;
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Finish();
            if (!lamps) return;
            if (Application.isPlaying) Object.Destroy(lamps); else Object.DestroyImmediate(lamps);
        }

        static float Ease(float a,float b,float t) => Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,t));
        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        static Vector3 Mix(Vector3 a,Vector3 b,float t) => Vector3.Lerp(a,b,t);

        void Sample()
        {
            if (Chase) rig.ChasePose(Seconds,playerEye);
            else rig.RevealPose(Seconds);
            if (Chase) Acquisition(); else Emergence();

            // Soft cool bounce on the glaze, warm oblique edge on the coat.
            // No strobe, motion blur, camera shake, or post-volume overrides.
            Vector3 eye = rig.EyeLine.position;
            Vector3 front = lens.position - eye;
            front.y = 0f;
            front.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up,front);
            float on = Chase ? 1f : .22f + .78f * Ease(.43f,1.75f,Seconds);
            fill.transform.position = eye + front*.927f - side*.528f + Vector3.up*.194f;
            rim.transform.position = eye - front*.541f + side*.657f + Vector3.up*.028f;
            fill.intensity = on * (Chase ? 1.42f : 1.16f);
            rim.intensity = on * (Chase ? 1.84f : 1.33f);
        }

        static bool Visible(Vector3 from,Vector3 to) =>
            !Physics.Linecast(from,to,Walls,QueryTriggerInteraction.Ignore);

        static bool Free(Vector3 at) =>
            !Physics.CheckSphere(at,.115f,Walls,QueryTriggerInteraction.Ignore);

        void Frame(Vector3 position,Vector3 aim,float vertical)
        {
            if (transitionShot == Shot && Seconds < switchTime + .20f)
            {
                float u = Ease(switchTime,switchTime+.20f,Seconds);
                Vector3 p = Mix(switchPosition,position,u), center = Mix(switchFocus,aim,u);
                if (Free(p) && (Chase ? Visible(p,center) : LiftSight(p,center)))
                {
                    position = p;
                    aim = center;
                    vertical = Mathf.Lerp(switchLens,vertical,u);
                }
            }
            Focus = aim;
            Lens = vertical;
            lens.SetPositionAndRotation(position,Quaternion.LookRotation(aim-position,Vector3.up));
            CinematicCamera.fieldOfView = vertical;
            ClearSight = Free(position) && (Chase ? Visible(position,aim) : LiftSight(position,aim));
        }

        // The original G floor retains its immutable perimeter collider and
        // reader guard across the reveal. Through this one moving aperture,
        // test the visible opening instead, never ignoring nearer obstacles.
        bool LiftSight(Vector3 from,Vector3 target)
        {
            if (target.z >= 12.86f) return Visible(from,target);
            float opening = Ease(.42f,1.60f,Seconds);
            var front = Mix(from,target,Mathf.InverseLerp(from.z,target.z,12.86f));
            var back = Mix(from,target,Mathf.InverseLerp(from.z,target.z,12.30f));
            float west = 10.85f - 1.040f * opening, east = 10.85f + 1.340f * opening;
            return Mathf.Min(front.x,back.x) > west && Mathf.Max(front.x,back.x) < east &&
                   Mathf.Min(front.y,back.y) > .014f && Mathf.Max(front.y,back.y) < 2.43f &&
                   Visible(from,front);
        }

        void Emergence()
        {
            // Geography first, low three-quarter crossing second, then let
            // the shopper herself walk the last two metres into the close-up.
            float t = Seconds;
            Vector3 root = shopper.transform.position;
            if (t < DoorCut)
            {
                Shot = 1;
                float u = Ease(0f,DoorCut,t);
                if (Reduced)
                {
                    Frame(V(11f,1.412f,16.78f),V(11f,1.443f,12.92f),44f);
                    return;
                }
                var camera = Mix(V(11.27f,1.348f,16.97f),V(10.985f,1.536f,16.14f),u);
                var center = Mix(V(11f,1.376f,12.94f),V(11f,1.521f,11.76f),Ease(.91f,DoorCut,t));
                Frame(camera,center,Mathf.Lerp(44f,37.5f,u));
            }
            else if (t < TurnCut)
            {
                Shot = 2;
                if (Reduced)
                {
                    Frame(V(8.13f,.978f,18.51f),V(10.463f,1.105f,13.955f),47f);
                    return;
                }
                float u = Ease(DoorCut,TurnCut,t);
                var camera = Mix(V(10.316f,.602f,16.961f),V(7.024f,.907f,18.507f),u);
                var center = root + V(-.074f*u,1.086f+.089f*u,.077f);
                Frame(camera,center,Mathf.Lerp(43f,45.4f,u));
            }
            else
            {
                Shot = 3;
                if (Reduced)
                {
                    Frame(V(6.136f,1.618f,16.59f),V(8.364f,1.699f,15.54f),36f);
                    return;
                }
                float u = Ease(TurnCut,RevealDuration,t);
                var camera = Mix(V(6.08f,1.495f,17.113f),V(6.425f,1.739f,16.384f),u);
                var portrait = Mix(rig.ShoulderPoint,rig.EyeLine.position,.705f);
                var center = Mix(root + V(-.113f,1.582f,.02f),portrait,Ease(TurnCut,4.90f,t));
                Frame(camera,center,Mathf.Lerp(31.7f,29.5f,u));
            }
        }

        // The second insert can start anywhere: the main avenue, a narrow
        // shop bypass, a desk, a locker corner or below ground. The actor and
        // player stay exactly where perception joined them. Choose a clear
        // rail on their sight axis, checking both ends and the space between.
        static readonly float[] Angles = { 0f, -1f, 1f, -29f, 29f, -49f, 49f, -69f, 69f, -87f, 87f, -114f, 114f };
        static readonly float[] Fits = { 1f, .83f, .679f, .55f };

        bool Usable(Vector3 point,Vector3 aim)
        {
            if (!Free(point) || !Visible(point,aim) || !Visible(point,rig.EyeLine.position)) return false;
            Vector3 toward = aim - point;
            return !Physics.SphereCast(point,.062f,toward.normalized,out _,toward.magnitude,
                                       Walls,QueryTriggerInteraction.Ignore);
        }

        static float Aperture(float span,float distance)
        {
            return Mathf.Clamp(2f * Mathf.Rad2Deg * Mathf.Atan(span / Mathf.Max(.1f,2f*distance)),27f,82f);
        }

        bool PlanRail(Vector3 aim,bool close)
        {
            // Try the chosen side of the actor, then the reverse and finally
            // shorter or elevated positions. This search runs on cuts only.
            float bias = close ? -16f : 6f;
            foreach (float offset in Angles)
            {
                float yaw = offset == 0f ? bias : offset == -1f ? -bias : offset == 1f ? 0f : offset;
                var away = Quaternion.Euler(0f,yaw,0f) * axis;
                for (int raised=0;raised<=1;raised++)
                {
                    foreach (float scale in Fits)
                    {
                        float a = (close ? 1.841f : 1.927f) * scale;
                        float b = (close ? 1.539f : 2.418f) * scale;
                        var from = actor + away*a + Vector3.up*(raised!=0 ? 2.12f : close ? 1.765f : 1.505f);
                        var to = actor + away*b + Vector3.up*(raised!=0 ? 2.12f : close ? 1.72f : 1.392f);
                        if (Reduced) from = to = Mix(from,to,close ? .37f : .69f);
                        if (!Usable(from,aim) || (!Reduced && (!Usable(to,aim) ||
                            !Usable(Mix(from,to,.5f),aim) || !Visible(from,to)))) continue;
                        railA = from;
                        railB = to;
                        return true;
                    }
                }
            }
            return false;
        }

        // Last resort at a jammed corner: keep the camera on the perception
        // ray that really saw the player. A shoulder can be seen around a post
        // even when a direct line to the center of the player's mask is blocked.
        void TightFrame()
        {
            var eye = actor + Vector3.up * 1.87f;
            var side = Vector3.Cross(Vector3.up,axis);
            var toward = playerEye;
            if (!Visible(eye,toward))
            {
                toward = playerEye - Vector3.up*.16f + side*.165f;
                if (!Visible(eye,toward)) toward -= side*.33f;
            }
            Vector3 delta = toward - eye;
            var spot = eye + delta.normalized * Mathf.Min(1.274f,delta.magnitude);
            if (!Free(spot) || (spot-eye).sqrMagnitude < .50f)
            {
                // This also covers a near-contact acquisition. Search over the
                // actor's open footprint rather than cutting to a wall or void.
                for (int i=0;i<16;i++)
                {
                    float yaw = ((i+1)/2) * (i%2==0 ? -22.5f : 22.5f);
                    var trial = eye + Quaternion.Euler(0f,yaw,0f)*axis*.821f + Vector3.up*.34f;
                    if (Free(trial) && Visible(trial,eye)) { spot=trial; break; }
                }
            }
            railA = railB = spot;
            fixedAim = eye;
            fixedLens = Aperture(1.371f,Vector3.Distance(spot,eye));
        }

        void Acquisition()
        {
            bool close = Seconds < ReachCut;
            Shot = close ? 1 : 2;
            float slide = close ? Ease(0f,ReachCut,Seconds) : Ease(ReachCut,ChaseDuration,Seconds);
            if (railShot != Shot)
            {
                railShot = Shot;
                fixedAim = actor + axis*(close ? .208f : .247f) + Vector3.up*(close ? 1.748f : 1.487f);
                if (PlanRail(fixedAim,close))
                    fixedLens = Aperture(close ? 1.19f : 1.956f,Vector3.Distance(railA,fixedAim));
                else TightFrame();
            }
            var position = Mix(railA,railB,slide);
            var target = fixedAim;
            float fov = fixedLens;
            if (!Reduced)
            {
                // The movement of the real porcelain mask drives the close-up.
                // Let its snap outpace the lens so it reads as a head turn,
                // not a screen shake. Then cut wider to the reaching fingers.
                var portrait = Mix(rig.ShoulderPoint,rig.EyeLine.position,close ? .72f : .36f);
                target = Mix(fixedAim,portrait,close ? .51f : .29f);
                float span = close ? Mathf.Lerp(1.09f,.91f,slide) : Mathf.Lerp(1.55f,1.82f,slide);
                fov = Aperture(span,Vector3.Distance(position,fixedAim));
            }
            if (!Visible(position,target)) target = fixedAim;
            if (!Free(position) || !Visible(position,target))
            {
                TightFrame();
                position = railA; target = fixedAim; fov = fixedLens;
            }
            Frame(position,target,fov);
        }

        // Raw screen coordinates make this independent of the gameplay HUD's
        // reference resolution. Clean photography mode suppresses the copy.
        public void Draw(bool clean)
        {
            if (!Active || Event.current.type != EventType.Repaint) return;
            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            try
            {
                GUI.matrix = Matrix4x4.identity;
                float w = Screen.width, h = Screen.height, bar = Mathf.Round(h*Matte);
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(0,0,w,bar),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0,h-bar,w,bar),Texture2D.whiteTexture);
                if (clean) return;
                if (label == null)
                    label = new GUIStyle(GUI.skin.label) {
                        padding = new RectOffset(0,0,0,0), richText = false,
                        wordWrap = false, clipping = TextClipping.Clip
                    };
                float size = Mathf.Min(h/640f,w/1024f);
                label.fontSize = Mathf.Clamp(Mathf.RoundToInt(size*13f),10,29);
                label.alignment = TextAnchor.MiddleRight;
                label.fontStyle = FontStyle.Normal;
                label.normal.textColor = new Color32(213,215,207,255);
                GUI.color = Color.white;
                GUI.Label(new Rect(w*.34f,h-bar,w*.633f,bar),CoopNetClient.Active ? (CoopNetClient.Host ? L10n.T("SPACE   Skip for both", "SPACE   Langkau untuk berdua") : L10n.T("Shared feed   /   Host controls skip", "Hos sahaja boleh melangkau")) : L10n.T("SPACE   Skip    •    ESC   Pause", "SPACE   Langkau    •    ESC   Jeda"),label);

                if (!Chase && Seconds < 2.37f)
                {
                    float alpha = 1f - Ease(2.061f,2.37f,Seconds);
                    GUI.color = new Color(.95f,.706f,.39f,alpha);
                    GUI.DrawTexture(new Rect(w*.028f,h-bar*.63f,Mathf.Max(2f,size*2.5f),bar*.26f),Texture2D.whiteTexture);
                    label.normal.textColor = new Color32(247,229,192,255);
                    label.alignment = TextAnchor.MiddleLeft;
                    label.fontStyle = FontStyle.Bold;
                    GUI.color = new Color(1f,1f,1f,alpha);
                    GUI.Label(new Rect(w*.039f,h-bar,w*.295f,bar),L10n.T("G   /   SERVICE LIFT", "G   /   LIF SERVIS"),label);
                }
            }
            finally { GUI.color = oldColor; GUI.matrix = oldMatrix; }
        }
    }
}

