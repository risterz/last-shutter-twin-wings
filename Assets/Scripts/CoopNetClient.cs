using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
#if UNITY_EDITOR
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
#endif

namespace LastShutter
{
    // One socket survives a rematch. A scene, its player, both avatar models and
    // its listeners never do. Only this object speaks the room control protocol.
    [Preserve, DefaultExecutionOrder(-450)]
    public sealed class CoopNetClient : MonoBehaviour
    {
        static CoopNetClient self;
        public static bool Active => self && self.active;
        public static bool Host => self && self.host;
        public static int Seed => self ? self.seed : 0;
        public static string Room => self ? self.room : "";
        public static string LocalCharacter => self ? self.CharacterFor(self.host) : "male";
        public static string RemoteCharacter => self ? self.CharacterFor(!self.host) : "male";
        public static string LocalName => self ? self.NameFor(self.host) : L10n.T("Guard 1", "Pengawal 1");
        public static string RemoteName => self ? self.NameFor(!self.host) : L10n.T("Guard 2", "Pengawal 2");
        public static bool AllowGameplay => !self || self.active || !self.inLobby;
        public static RemoteGuardAvatar Peer => self ? self.peer : null;
        internal static RemoteGuardAvatar LocalBody => self ? self.localGuard : null;
        public static event Action Started, Stopped, SyncRequired;
        public static event Action<bool> LinkChanged;
        public static bool LinkHeld => Active && self.held;
        public static event Action<string> Received;
        public static bool IsConnected => self && self.connected;

        // The relay serializes one, and only one, payload object per RELAY frame.
        [Serializable] sealed class Session
        {
            public string role = "", room = "", ws = "";
            public Profile profile = null;
        }
        [Serializable] sealed class Profile
        {
            public string name = "", character = "male";
        }
        [Serializable] sealed class RoomProfiles
        {
            public Profile host = null, guest = null;
        }
        // Bump together with public/lobby.js and server/relay.js on incompatible updates.
        const int RoomBuild = 20;
        const string ReloadShift = "Game versions don’t match. Reload both tabs and create a new shift.";
        [Serializable] sealed class CheckIn
        {
            public string type;
            public string code;
            public Profile profile;
            public int build = RoomBuild;
#if UNITY_EDITOR
            // WebGL adds the independently loaded lobby revision in the browser.
            public int lobbyBuild = RoomBuild;
#endif
        }
        [Serializable] sealed class ProfileUpdate
        {
            public string type = "SET_PROFILE", name = "", character = "male";
        }
        [Serializable] sealed class Envelope
        {
            public string type = "", role = "", code = "", reason = "", message = "";
            public int seed = 0, generation = 0, build = 0;
        }
        [Serializable] sealed class Header
        {
            public string type = "";
            public int seq = 0, rev = 0;
        }
        [Serializable] sealed class Pose
        {
            public string type = "P";
            public int seq, flags;
            public float x, y, z, yaw, pitch;
        }

        const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        const string MutedPref = "LastShutter.AudioMuted";
        readonly Queue<string> inbox = new Queue<string>();
        readonly Pose local = new Pose();
        Profile requested;
        RoomProfiles roster;
        string room = "", endpoint = "", closeReason, pendingSession;
        bool host, active, connected, connecting, inLobby, solo, reloading, rematchPending, startPending;
        int seed, lastPose, lastGhost, lastAction, lastEvent;
        double nextPose, lastHeard;
        RemoteGuardAvatar peer, localGuard;
        AudioSource mimic;
        AudioClip knock, foot;
        int mimicCount;
        bool hasPose, held, savedAudioPause;
        static bool pointer;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void LSNet_Connect(string url);
        [DllImport("__Internal")] static extern void LSNet_Send(string text);
        [DllImport("__Internal")] static extern void LSNet_Close();
        [DllImport("__Internal")] static extern void LSNet_State(string kind, string value);
        [DllImport("__Internal")] static extern int LSNet_HasLobby();
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear()
        {
            self = null;
            pointer = false;
            Started = Stopped = SyncRequired = null;
            LinkChanged = null;
            Received = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
#if UNITY_WEBGL || UNITY_EDITOR
            if (!self && UnityEngine.Object.FindAnyObjectByType<SliceDemo>())
                new GameObject("LastShutterNet").AddComponent<CoopNetClient>();
#endif
        }

        void Awake()
        {
            if (self && self != this) { Destroy(gameObject); return; }
            self = this;
            DontDestroyOnLoad(gameObject);
#if UNITY_WEBGL && !UNITY_EDITOR
            inLobby = LSNet_HasLobby() != 0;
            Application.runInBackground = true;
#endif
        }

        void Start()
        {
            if (self == this) State("boot");
        }

        void State(string kind, string value = "")
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            LSNet_State(kind, value);
#elif UNITY_EDITOR
            if (kind != "pointer" && kind != "boot")
            {
                editorStatus = kind == "left" ? value : kind + "  " + value;
                editorLobby = kind != "playing" && kind != "solo";
                if (kind == "left") editorLobby = inLobby = true;
            }
#endif
        }

        public static void WantsPointer(bool value)
        {
            pointer = value;
            if (self) self.State("pointer", value ? "on" : "off");
        }

        static bool ValidCode(string code)
        {
            if (code == null || code.Length != 4) return false;
            for (int i = 0; i < 4; ++i) if (Alphabet.IndexOf(code[i]) < 0) return false;
            return true;
        }

        static Profile CleanProfile(Profile profile)
        {
            string name = profile?.name ?? "";
            if (name.Length > 256) name = name.Substring(0, 256);
            var cleaned = new StringBuilder(40);
            bool space = false;
            for (int i = 0; i < name.Length;)
            {
                int width = char.IsSurrogatePair(name, i) ? 2 : 1;
                var category = CharUnicodeInfo.GetUnicodeCategory(name, i);
                char ch = name[i];
                bool valid = category == UnicodeCategory.UppercaseLetter || category == UnicodeCategory.LowercaseLetter ||
                    category == UnicodeCategory.TitlecaseLetter || category == UnicodeCategory.ModifierLetter ||
                    category == UnicodeCategory.OtherLetter || category == UnicodeCategory.DecimalDigitNumber ||
                    category == UnicodeCategory.LetterNumber || category == UnicodeCategory.OtherNumber ||
                    category == UnicodeCategory.NonSpacingMark || category == UnicodeCategory.SpacingCombiningMark ||
                    category == UnicodeCategory.EnclosingMark || ch == '.' || ch == '_' || ch == '-' || ch == '\'';
                if (cleaned.Length > 0 && (category == UnicodeCategory.SpaceSeparator ||
                    category == UnicodeCategory.LineSeparator || category == UnicodeCategory.ParagraphSeparator))
                    space = true;
                if (valid)
                {
                    if (space) cleaned.Append(' ');
                    space = false;
                    cleaned.Append(name, i, width);
                }
                i += width;
            }
            name = cleaned.ToString().Normalize(NormalizationForm.FormC);
            int end = 0, count = 0;
            while (end < name.Length && count++ < 24)
                end += char.IsSurrogatePair(name, end) ? 2 : 1;
            return new Profile
            {
                name = name.Substring(0, end).TrimEnd(),
                character = profile?.character == "female" ? "female" : "male"
            };
        }

        Profile ProfileFor(bool isHost)
        {
            var canonical = isHost ? roster?.host : roster?.guest;
            return canonical ?? (isHost == host ? requested : null);
        }

        string CharacterFor(bool isHost) => ProfileFor(isHost)?.character ?? (isHost ? "male" : "female");
        string NameFor(bool isHost)
        {
            string name = ProfileFor(isHost)?.name;
            return !string.IsNullOrEmpty(name) ? name : (isHost ? L10n.T("Guard 1", "Pengawal 1") : L10n.T("Guard 2", "Pengawal 2"));
        }

        void ReadRoomProfiles(string frame)
        {
            if (!ValidCode(room)) return;
            var pair = JsonUtility.FromJson<RoomProfiles>(frame);
            if (pair?.host == null) return;
            roster = new RoomProfiles
            {
                host = CleanProfile(pair.host),
                guest = seed > 0 && pair.guest != null ? CleanProfile(pair.guest) : null
            };
            // Render canonical server profiles as plain text in the wrapper.
            // Keep null seat identity on the wire; some Unity versions inflate
            // null nested serializables to their default field values.
            string guest = roster.guest == null ? "null" : JsonUtility.ToJson(roster.guest);
            State("profiles", "{\"host\":" + JsonUtility.ToJson(roster.host) + ",\"guest\":" + guest + "}");
        }

        [Preserve]
        public void UpdateProfile(string json)
        {
            if (!connected || active || reloading || !ValidCode(room) || json == null || json.Length > 512) return;
            try
            {
                var edited = JsonUtility.FromJson<Profile>(json);
                if (edited == null) return;
                requested = CleanProfile(edited);
                Raw(JsonUtility.ToJson(new ProfileUpdate { name = requested.name, character = requested.character }));
            }
            catch (ArgumentException) { State("profile-error", "BAD_PROFILE"); }
        }


        [Preserve]
        public void InitSession(string json)
        {
            if (reloading) { pendingSession = json; return; }
            if (active || solo || connecting || connected) return;
            Session request;
            try { request = JsonUtility.FromJson<Session>(json); }
            catch (ArgumentException) { State("left", "Invalid session."); return; }
            if (request == null) { State("left", "Invalid session."); return; }
            requested = request.profile == null ? null : CleanProfile(request.profile);
            roster = null;
            if (request.role == "solo")
            {
                inLobby = false;
                solo = true;
                State("solo");
                return;
            }
            host = request.role == "host";
            room = host ? "" : (request.room ?? "").Trim().ToUpperInvariant();
            if (!host && (request.role != "guest" || !ValidCode(room)))
            { State("left", "Invalid invite. Check the four-character room code."); return; }
            if (!Uri.TryCreate(request.ws, UriKind.Absolute, out var uri) ||
                (uri.Scheme != "wss" && uri.Scheme != "ws") || !string.IsNullOrEmpty(uri.UserInfo) ||
                uri.AbsolutePath != "/ws" || uri.Query.Length != 0 || uri.Fragment.Length != 0)
            { State("left", "Invalid room address."); return; }
            endpoint = request.ws;
            inLobby = connecting = true;
            closeReason = null;
            lastHeard = Time.realtimeSinceStartupAsDouble;
#if UNITY_WEBGL && !UNITY_EDITOR
            LSNet_Connect(endpoint);
#elif UNITY_EDITOR
            editorSocket = new EditorSocket();
            editorSocket.Connect(uri);
#else
            OnNetClose("Online shifts are available on the web.");
#endif
        }

        [Preserve]
        public void OnNetOpen(string unused)
        {
            if (!connecting) return;
            connecting = false;
            connected = true;
            lastHeard = Time.realtimeSinceStartupAsDouble;
            if (requested == null)
            {
                string build = RoomBuild.ToString(CultureInfo.InvariantCulture);
                string stamp = ",\"build\":" + build;
#if UNITY_EDITOR
                stamp += ",\"lobbyBuild\":" + build;
#endif
                Raw((host ? "{\"type\":\"CREATE_ROOM\"" :
                    "{\"type\":\"JOIN_ROOM\",\"code\":\"" + room + "\"") + stamp + "}");
            }
            else
                Raw(JsonUtility.ToJson(new CheckIn
                {
                    type = host ? "CREATE_ROOM" : "JOIN_ROOM", code = host ? "" : room, profile = requested
                }));
        }

        [Preserve]
        public void OnNetMessage(string message)
        {
            if (!connected || string.IsNullOrEmpty(message)) return;
            lastHeard = Time.realtimeSinceStartupAsDouble;
            if (message.Length > 16384 || inbox.Count >= 512)
            { OnNetClose("The connection fell behind. Rejoin the shift."); return; }
            // Defer scene work out of the WebGL callback and process in order.
            inbox.Enqueue(message);
        }

        [Preserve]
        public void OnNetClose(string reason)
        {
            if (connected || connecting)
                closeReason = string.IsNullOrEmpty(reason) ? "Connection lost." : reason;
        }

        [Preserve]
        public void BeginShift()
        {
            if (!host || !connected || active || reloading || seed <= 0 || startPending) return;
            startPending = true;
            Raw("{\"type\":\"START_SHIFT\",\"seed\":" + seed.ToString(CultureInfo.InvariantCulture) + "}");
        }

        [Preserve] public void ExitSession() => End("");
        public static void Leave() { if (self) self.End(""); }

        public static void Rematch()
        {
            if (!Active || !Host || self.held || self.rematchPending) return;
            self.rematchPending = true;
            self.Raw("{\"type\":\"REMATCH\"}");
        }

        void Raw(string text)
        {
            if (!connected || closeReason != null) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            LSNet_Send(text);
#elif UNITY_EDITOR
            editorSocket?.Send(text);
#endif
        }

        // Local WebGL presentation event, never a room packet. Keep the
        // route mask private to this browser. A held link is allowed here:
        // the guest may receive the completed state during resync.
        internal static void RecordEnding(int unlockMask)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!Active || !self.connected || self.solo || self.inLobby ||
                self.reloading || self.closeReason != null) return;
            if (unlockMask == 1 || unlockMask == 2 || unlockMask == 5 || unlockMask == 6 || unlockMask == 8 || unlockMask == 12)
                LSNet_State("ending-earned", unlockMask.ToString(CultureInfo.InvariantCulture));
#endif
        }

        public static void Send(string payloadJson)
        {
            if (!Active || string.IsNullOrEmpty(payloadJson) || payloadJson.Length > 7800) return;
            // Preserve ordering: an immediate guest interaction sees the same pose
            // on the host, even between normal 15 Hz samples.
            if (!Host && self.hasPose) self.FlushPose();
            self.Raw("{\"type\":\"RELAY\",\"payload\":" + payloadJson + "}");
        }

        public static void PublishPose(Vector3 pos, float yaw, float pitch, int flags)
        {
            if (!Active || !InBounds(pos) || !Finite(yaw) || !Finite(pitch)) return;
            var p = self.local;
            p.x = pos.x; p.y = pos.y; p.z = pos.z;
            p.yaw = Mathf.Repeat(yaw, 360f);
            p.pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, pitch), -90f, 90f);
            p.flags = flags & 63;
            self.hasPose = true;
            self.localGuard.Accept(pos, p.yaw, p.pitch, p.flags);
            if (Time.realtimeSinceStartupAsDouble >= self.nextPose) self.FlushPose();
        }

        static bool Finite(float x) => !float.IsNaN(x) && !float.IsInfinity(x);
        static bool InBounds(Vector3 p) => Mathf.Abs(p.x) <= 300f && Mathf.Abs(p.y) <= 300f && Mathf.Abs(p.z) <= 300f;

        void FlushPose()
        {
            ++local.seq;
            hasPose = false;
            double now = Time.realtimeSinceStartupAsDouble;
            nextPose = Math.Max(now - .033, Math.Min(nextPose, now)) + 1.0 / 15.0;
            Raw("{\"type\":\"RELAY\",\"payload\":" + JsonUtility.ToJson(local) + "}");
        }

        void Relay(string frame)
        {
            if (!active) return;
            int key = frame.IndexOf("\"payload\"", StringComparison.Ordinal);
            int start = key < 0 ? -1 : frame.IndexOf('{', key + 9);
            int end = frame.LastIndexOf('}');
            if (start < 0 || end <= start) throw new ArgumentException("Missing relay payload");
            string payload = frame.Substring(start, end - start);
            var h = JsonUtility.FromJson<Header>(payload);
            switch (h.type)
            {
                case "P":
                    if (h.seq <= lastPose) return;
                    var p = JsonUtility.FromJson<Pose>(payload);
                    var pos = new Vector3(p.x, p.y, p.z);
                    if (!InBounds(pos) || !Finite(p.yaw) || !Finite(p.pitch) || p.flags < 0 || p.flags > 63) return;
                    lastPose = h.seq;
                    peer.Accept(pos, p.yaw, p.pitch, p.flags);
                    return;
                case "G":
                    if (host || h.seq <= lastGhost) return;
                    lastGhost = h.seq; break;
                case "A":
                    if (!host || h.seq <= lastAction) return;
                    lastAction = h.seq; break;
                case "E":
                    if (host || h.rev <= lastEvent) return;
                    lastEvent = h.rev; break;
                default: return;
            }
            Received?.Invoke(payload);
        }

        // This is a network barrier, not the local P menu. Never reload or
        // reassign either guard: the host retains its complete live simulation.
        void HoldLink(bool freeze)
        {
            if (held == freeze) return;
            if (freeze) savedAudioPause = AudioListener.pause;
            AudioListener.pause = freeze || savedAudioPause;
            held = freeze;
            rematchPending = false;
            if (active) LinkChanged?.Invoke(freeze);
        }

        void Control(string frame)
        {
            var m = JsonUtility.FromJson<Envelope>(frame);
            if ((m.type == "ROOM_CREATED" || m.type == "ROOM_READY") && m.build != RoomBuild)
            {
                End(ReloadShift);
                return;
            }
            switch (m.type)
            {
                case "PING": Raw("{\"type\":\"PONG\"}"); return;
                case "PONG": return;
                case "ROOM_CREATED":
                    if (!host || m.role != "host" || !ValidCode(m.code)) throw new ArgumentException("Invalid room");
                    room = m.code;
                    State("room", room);
                    return;
                case "ROOM_READY":
                    if (m.code != room || m.role != (host ? "host" : "guest") || m.seed <= 0)
                        throw new ArgumentException("Invalid assignment");
                    if (seed == m.seed) return;
                    seed = m.seed;
                    startPending = false;
                    if (active)
                    {
                        State("rematch");
                        StopMatch();
                        StartCoroutine(Reload(true));
                    }
                    else
                    {
                        State("ready", room);
                        Acknowledge();
                    }
                    return;
                case "ROOM_PROFILES":
                    if (!active) ReadRoomProfiles(frame);
                    return;
                case "WAITING_READY": State("waiting"); return;
                case "START_SHIFT":
                    if (active || m.seed != seed || seed <= 0 || reloading) return;
                    StartMatch();
                    return;
                case "SHIFT_HOLD":
                    if (active && seed == m.seed) HoldLink(true);
                    return;
                case "SHIFT_SYNC":
                    if (!active || seed != m.seed || m.generation < 1) return;
                    HoldLink(true);
                    nextPose = 0;
                    SyncRequired?.Invoke();
                    Raw("{\"type\":\"SYNC_READY\",\"seed\":" + seed.ToString(CultureInfo.InvariantCulture) +
                        ",\"generation\":" + m.generation.ToString(CultureInfo.InvariantCulture) + "}");
                    return;
                case "SHIFT_RESUMED":
                    if (active && seed == m.seed) HoldLink(false);
                    return;
                case "RELAY": Relay(frame); return;
                case "PEER_DISCONNECTED":
                    End(m.reason == "RESUME_EXPIRED" ? "Reconnect window expired. Create a new shift." :
                        "Your partner left the shift. Create or join a new shift.");
                    return;
                case "ERROR":
                    if (m.reason == "PROFILE_LOCKED" || m.reason == "PROFILE_RATE_LIMIT" ||
                        (m.reason == "BAD_PROFILE" && ValidCode(room) && (seed > 0 || host)))
                    {
                        State("profile-error", m.reason);
                        return;
                    }
                    // Old in-flight poses can reach the relay after it rotates the seed.
                    if (m.reason == "STALE_PACKET" || (m.reason == "NOT_STARTED" && !active)) return;
                    if (m.reason == "RATE_LIMIT" && active && rematchPending)
                    { rematchPending = false; return; }
                    End(string.IsNullOrEmpty(m.message) ? "Room unavailable." : m.message);
                    return;
            }
        }

        void Acknowledge()
        {
            Raw("{\"type\":\"CLIENT_READY\",\"seed\":" + seed.ToString(CultureInfo.InvariantCulture) + "}");
        }

        void StartMatch()
        {
            lastPose = lastGhost = lastAction = lastEvent = local.seq = 0;
            nextPose = 0;
            hasPose = startPending = rematchPending = false;
            peer = RemoteGuardAvatar.Create(!host, false);
            localGuard = RemoteGuardAvatar.Create(host, true);
            active = true;
            inLobby = false;
            State("playing");
            Started?.Invoke();
            State("pointer", pointer ? "on" : "off");
        }

        void StopMatch()
        {
            if (!active) return;
            active = false;
            HoldLink(false);
            inLobby = true;
            WantsPointer(false);
            Stopped?.Invoke();
            if (peer) Destroy(peer.gameObject);
            if (localGuard) Destroy(localGuard.gameObject);
            if (mimic) Destroy(mimic.gameObject);
            peer = localGuard = null;
            mimic = null;
        }

        IEnumerator Reload(bool rematch)
        {
            reloading = true;
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0)
                yield return SceneManager.LoadSceneAsync(scene.buildIndex, LoadSceneMode.Single);
            else
                yield return SceneManager.LoadSceneAsync(scene.name, LoadSceneMode.Single);
            // New SliceDemo.Start subscriptions must be in place before acknowledging.
            yield return null;
            reloading = false;
            if (rematch && connected && seed > 0)
            {
                Acknowledge();
                if (host) BeginShift();
            }
            if (pendingSession != null)
            {
                string next = pendingSession;
                pendingSession = null;
                InitSession(next);
            }
        }

        void Close()
        {
            connected = connecting = false;
            closeReason = null;
            inbox.Clear();
#if UNITY_WEBGL && !UNITY_EDITOR
            LSNet_Close();
#elif UNITY_EDITOR
            editorSocket?.Dispose();
            editorSocket = null;
#endif
        }

        void End(string reason)
        {
            bool reset = active || solo;
            Close();
            pendingSession = null;
            StopMatch();
            host = solo = startPending = rematchPending = false;
            seed = 0;
            room = "";
            requested = null;
            roster = null;
            inLobby = true;
            State("left", reason);
            if (reset && !reloading) StartCoroutine(Reload(false));
        }

        void Update()
        {
#if UNITY_EDITOR
            editorSocket?.Poll(this);
            if (Input.GetKeyDown(KeyCode.F8) && !connected && !connecting && !active && !solo &&
                (editorLobby || GameObject.Find("LAST SHUTTER | title")))
                editorLobby = inLobby = !editorLobby;
            if ((connected || connecting) && Time.realtimeSinceStartupAsDouble - lastHeard > 50)
                OnNetClose("Connection timed out.");
#endif
            if (closeReason != null) { End(closeReason); return; }
            while (inbox.Count > 0)
            {
                string frame = inbox.Dequeue();
                try { Control(frame); }
                catch (ArgumentException ex)
                {
                    Debug.LogError("Twin Wings message rejected: " + ex.Message);
                    End("The shift could not synchronise. Join again.");
                    return;
                }
            }
        }

        internal static void Mimic(Vector3 worldPos, bool rescueKnock = false)
        {
            if (!Active || !InBounds(worldPos)) return;
            if (!self.mimic)
            {
                self.mimic = new GameObject("Visitor 17 | false echo").AddComponent<AudioSource>();
                self.mimic.playOnAwake = false;
                self.mimic.spatialBlend = 1f;
                self.mimic.dopplerLevel = 0f;
                self.mimic.rolloffMode = AudioRolloffMode.Linear;
                self.mimic.minDistance = 1.5f;
                self.mimic.maxDistance = 24f;
                self.knock = Resources.Load<AudioClip>("LastShutterAudio/Actions/LockerRattle");
                self.foot = Resources.Load<AudioClip>("LastShutterAudio/Steps/Ghost03");
            }
            self.StartCoroutine(self.FalseEcho(worldPos, rescueKnock));
        }

        IEnumerator FalseEcho(Vector3 worldPos, bool rescueKnock)
        {
            bool rattle = rescueKnock || (++mimicCount & 1) == 1;
            float amp = rescueKnock ? .85f : .47f;
            mimic.transform.position = worldPos;
            if (PlayerPrefs.GetInt(MutedPref, 0) == 0) mimic.PlayOneShot(rattle ? knock : foot, amp);
            yield return new WaitForSecondsRealtime(rattle ? .35f : .54f);
            if (mimic && active && PlayerPrefs.GetInt(MutedPref, 0) == 0)
                mimic.PlayOneShot(rattle ? knock : foot, amp * .83f);
        }

        void OnDestroy()
        {
            if (self != this) return;
            active = false;
            HoldLink(false);
            Close();
            self = null;
        }

#if UNITY_EDITOR
        // Desktop Editor uses exactly the same framing, role and seed handshake.
        // This opt-in panel is intentionally absent in the standalone player.
        EditorSocket editorSocket;
        bool editorLobby;
        string editorStatus = "", editorURL = "ws://127.0.0.1:8080/ws", editorRoom = "";
        void OnGUI()
        {
            if (!editorLobby || active) return;
            GUILayout.BeginArea(new Rect(24, 24, 350, 266), GUI.skin.box);
            GUILayout.Label(L10n.T("TWIN WINGS  /  Editor room test   ·   F8", "TWIN WINGS  /  Ujian bilik   ·   F8"));
            if (!connecting && !connected)
            {
                editorURL = GUILayout.TextField(editorURL);
                editorRoom = GUILayout.TextField(editorRoom, 4).ToUpperInvariant();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(L10n.T("Create Private Shift", "Cipta syif peribadi")))
                    InitSession(JsonUtility.ToJson(new Session { role = "host", ws = editorURL }));
                if (GUILayout.Button(L10n.T("Join Shift", "Sertai syif")))
                    InitSession(JsonUtility.ToJson(new Session { role = "guest", room = editorRoom, ws = editorURL }));
                GUILayout.EndHorizontal();
                if (GUILayout.Button(L10n.T("Back to solo", "Kembali ke mod solo"))) editorLobby = inLobby = false;
            }
            else
            {
                GUILayout.Label((host ? L10n.T("HOST  ", "HOS  ") : L10n.T("GUEST  ", "TETAMU  ")) + room);
                if (host && seed > 0 && !reloading && GUILayout.Button(L10n.T("Start Shift", "Mula syif"))) BeginShift();
                if (GUILayout.Button(L10n.T("Leave room", "Keluar dari bilik"))) Leave();
            }
            GUILayout.Label(editorStatus);
            GUILayout.EndArea();
        }

        sealed class EditorSocket : IDisposable
        {
            readonly ClientWebSocket socket = new ClientWebSocket();
            readonly CancellationTokenSource cancel = new CancellationTokenSource();
            readonly ConcurrentQueue<string> waiting = new ConcurrentQueue<string>();
            readonly ConcurrentQueue<byte[]> writes = new ConcurrentQueue<byte[]>();
            readonly SemaphoreSlim available = new SemaphoreSlim(0);
            volatile bool disposed;
            const string Open = "\u0001", Closed = "\u0002";

            public void Connect(Uri uri) { _ = Task.Run(() => Loop(uri)); }
            public void Poll(CoopNetClient owner)
            {
                while (!disposed && waiting.TryDequeue(out var msg))
                {
                    if (msg == Open) owner.OnNetOpen("");
                    else if (msg.StartsWith(Closed, StringComparison.Ordinal)) owner.OnNetClose(msg.Substring(1));
                    else owner.OnNetMessage(msg);
                }
            }
            public void Send(string text)
            {
                if (disposed) return;
                if (writes.Count > 256) { waiting.Enqueue(Closed + "Connection fell behind."); return; }
                writes.Enqueue(Encoding.UTF8.GetBytes(text));
                available.Release();
            }
            async Task WriteLoop(CancellationToken token)
            {
                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        await available.WaitAsync(token).ConfigureAwait(false);
                        if (writes.TryDequeue(out var data))
                            await socket.SendAsync(new ArraySegment<byte>(data), WebSocketMessageType.Text, true, token)
                                .ConfigureAwait(false);
                    }
                }
                catch (Exception ex)
                {
                    if (!disposed) waiting.Enqueue(Closed + ex.Message);
                }
            }

            async Task Loop(Uri endpoint)
            {
                var token = cancel.Token;
                Task writer = null;
                try
                {
                    await socket.ConnectAsync(endpoint, token).ConfigureAwait(false);
                    waiting.Enqueue(Open);
                    writer = WriteLoop(token);
                    var data = new byte[16384];
                    while (!token.IsCancellationRequested && socket.State == WebSocketState.Open)
                    {
                        int used = 0;
                        WebSocketReceiveResult result;
                        do
                        {
                            if (used >= data.Length) throw new InvalidOperationException("Room packet exceeded limit.");
                            result = await socket.ReceiveAsync(new ArraySegment<byte>(data, used, data.Length - used), token)
                                .ConfigureAwait(false);
                            if (result.MessageType != WebSocketMessageType.Text)
                            { waiting.Enqueue(Closed + "Room closed."); return; }
                            used += result.Count;
                        }
                        while (!result.EndOfMessage);
                        if (waiting.Count >= 512) throw new InvalidOperationException("Room connection fell behind.");
                        waiting.Enqueue(Encoding.UTF8.GetString(data, 0, used));
                    }
                }
                catch (Exception ex)
                {
                    if (!disposed) waiting.Enqueue(Closed + ex.Message);
                }
                finally
                {
                    cancel.Cancel();
                    if (writer != null) await writer.ConfigureAwait(false);
                    socket.Dispose();
                    if (!disposed) waiting.Enqueue(Closed + "Connection closed.");
                }
            }
            public void Dispose()
            {
                if (disposed) return;
                disposed = true;
                cancel.Cancel();
            }
        }
#endif
    }
}

