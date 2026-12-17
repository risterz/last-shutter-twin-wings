using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastShutter
{
    // The director creates one mix per run. Clips are imported assets, not
    // runtime-generated objects; only the emitters belong to this instance.
    internal sealed class SliceAudio : IDisposable
    {
        const string Root = "LastShutterAudio/";
        readonly System.Random random = new System.Random();
        readonly List<AudioSource> sources = new List<AudioSource>(12);
        readonly List<GameObject> anchors = new List<GameObject>(4);
        readonly AudioSource room, low, high, left, right, distant, voice, close, ending;
        readonly AudioSource[] props = new AudioSource[3];
        readonly AudioClip bed = Load("Ambience/MallBed"), tension = Load("Ambience/TensionLow"),
            pursuit = Load("Ambience/ThreatHigh");
        readonly AudioClip fuse = Load("Actions/Fuse"), breaker = Load("Actions/Breaker"),
            keycard = Load("Actions/Keycard"), unlock = Load("Actions/CardUnlock"),
            open = Load("Actions/LockerOpen"), shut = Load("Actions/LockerClose"),
            rattle = Load("Actions/LockerRattle"), shutter = Load("Actions/Shutter"), torch = Load("Actions/Torch");
        readonly AudioClip inhale = Load("Ghost/Breath01"), exhale = Load("Ghost/Breath02"),
            spotted = Load("Ghost/Spotted"), scare = Load("Ghost/Scare"), escape = Load("Ghost/Escaped");
        readonly StepSet walkSteps = new StepSet("Walk"), runSteps = new StepSet("Run"), ghostSteps = new StepSet("Ghost");
        int nextProp;
        AudioClip transmission;
        bool transmitting, onFilm;
        readonly AudioClip arrival = FilmTrack("ShopperArrival", 278400),
                           pursuitBeat = FilmTrack("ShopperPursuit", 129600);
        bool running, armed, muted, paused, restartLoops, rightFoot, ghostRight, secondBreath, forced;
        float stride = .25f, drag = .5f, duck, hold, intensity, fade, nextBreath, unseen = 3f, spotCooldown;
        float doorDelay;
        double cueTime;

        public Vector3 LockerPosition { private get; set; }
        public bool InSight { private get; set; }
        public bool Announcement { private get; set; }

        static AudioClip FilmTrack(string name, int samples)
        {
            var clip = Resources.Load<AudioClip>(name);
#if UNITY_WEBGL && !UNITY_EDITOR
            // TWINS_BROWSER_AAC: decoding is async and browser sample rates can differ.
            if (!clip || clip.loadState == AudioDataLoadState.Failed ||
                (clip.loadState == AudioDataLoadState.Loaded && clip.length > 0f &&
                 Mathf.Abs(clip.length - samples / 48000f) > .15f))
#else
            if (!clip || clip.frequency != 48000 || clip.channels != 2 || clip.samples != samples ||
                clip.loadState == AudioDataLoadState.Failed ||
                (clip.loadState == AudioDataLoadState.Unloaded && !clip.LoadAudioData()))
#endif
                throw new InvalidOperationException("Invalid cinematic audio: " + name + ".wav");
            return clip;
        }

        static AudioClip Load(string path)
        {
            var clip = Resources.Load<AudioClip>(Root + path);
#if UNITY_WEBGL && !UNITY_EDITOR
            // TWINS_BROWSER_AAC: decoding is async and browser sample rates can differ.
            if (!clip || clip.loadState == AudioDataLoadState.Failed)
#else
            if (!clip || clip.samples <= 0 || clip.loadState == AudioDataLoadState.Failed ||
                (clip.loadState == AudioDataLoadState.Unloaded && !clip.LoadAudioData()))
#endif
                throw new InvalidOperationException("Missing or unreadable audio: Assets/Resources/" + Root + path + ".wav");
            return clip;
        }

        // Odd takes are left feet, even takes right. Avoid repeating the
        // previous take even on the same foot, including after a gait change.
        sealed class StepSet
        {
            readonly AudioClip[] takes = new AudioClip[6];
            readonly int[] last = { -1, -1 };

            public StepSet(string name)
            {
                for (int i = 0; i < takes.Length; i++)
                    takes[i] = Load("Steps/" + name + (i + 1).ToString("00"));
            }

            public AudioClip Next(bool right, System.Random random)
            {
                int foot = right ? 1 : 0;
                int take = last[foot] < 0 ? random.Next(3) : (last[foot] + random.Next(1, 3)) % 3;
                last[foot] = take;
                return takes[2 * take + foot];
            }
        }

        public SliceAudio(GameObject listener, GameObject ghost)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // TWINS_BROWSER_AAC: decoding is async and browser sample rates can differ.
            if (tension.loadState == AudioDataLoadState.Loaded && pursuit.loadState == AudioDataLoadState.Loaded &&
                Mathf.Abs(tension.length - pursuit.length) > .10f)
#else
            if (tension.samples != pursuit.samples || tension.frequency != pursuit.frequency)
#endif
                throw new InvalidOperationException("LastShutterAudio: the two score stems must have matching loop lengths.");
            room = Source(listener);
            low = Source(listener);
            high = Source(listener);
            left = Source(listener);
            right = Source(listener);
            left.panStereo = -.065f;
            right.panStereo = .065f;
            close = Source(listener);
            ending = Source(listener);
            ending.priority = 16;
            distant = Source(ghost, 18f);
            voice = Source(Anchor("Shopper | breath", ghost.transform, 1.73f), 19f);
            for (int i = 0; i < props.Length; i++)
                props[i] = Source(Anchor("Mall | interaction " + i, ghost.transform.parent, 0f), 11f);
        }

        GameObject Anchor(string label, Transform parent, float height)
        {
            var go = new GameObject(label);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * height;
            anchors.Add(go);
            return go;
        }

        AudioSource Source(GameObject go, float range = 0f)
        {
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            if (range > 0f)
            {
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 2f;
                source.maxDistance = range;
            }
            sources.Add(source);
            return source;
        }

        public void Begin()
        {
            if (running) return;
            running = true;
            StartLoops();
        }

        void StartLoops()
        {
            // One DSP boundary keeps the two musical stems in phase. Neither is
            // restarted as the player goes in and out of the shopper's sight.
            cueTime = AudioSettings.dspTime + .08;
            Loop(room, bed);
            Loop(low, tension);
            Loop(high, pursuit);
        }

        void Loop(AudioSource source, AudioClip clip)
        {
            source.loop = true;
            source.volume = 0f;
            source.clip = clip;
            source.PlayScheduled(cueTime);
        }

        void Mix(float dt, float danger)
        {
            float urgency = armed ? Mathf.Max(danger, InSight ? .64f : .09f) : 0f;
            if (forced) urgency = 1f;
            intensity = Mathf.MoveTowards(intensity, urgency, dt * (urgency > intensity ? 1.45f : .38f));
            // Leave space for the closing PA without muting footsteps or
            // restarting the synchronized stems when the line cuts out.
            hold = Announcement ? Mathf.Max(hold, .12f) : Mathf.Max(0f, hold - dt);
            duck = Mathf.MoveTowards(duck, hold > 0f ? 1f : 0f, dt * (hold > 0f ? 22f : 2.5f));
            fade = Mathf.MoveTowards(fade, 1f, dt * 1.8f);
            float angle = intensity * (Mathf.PI * .5f);
            float score = fade * (1f - duck * .47f);
            room.volume = .50f * fade * (1f - .25f * duck - .17f * intensity);
            low.volume = .55f * score * Mathf.Max(0f, Mathf.Cos(angle));
            high.volume = .49f * score * Mathf.Sin(angle);
        }

        static void Play(AudioSource source, AudioClip clip, float gain, float pitch = 1f)
        {
            source.clip = clip;
            source.volume = gain;
            source.pitch = pitch;
            source.Play();
        }

        // Fixed anchors keep the tail of a switch or door at the object, not
        // on the moving camera. Repeated inputs cannot allocate extra voices.
        void At(AudioClip clip, Vector3 position, float gain, float duckSeconds)
        {
            int count = transmitting ? 2 : props.Length;
            if (nextProp >= count) nextProp = 0;
            var source = props[nextProp];
            nextProp = (nextProp + 1) % count;
            source.Stop();
            source.transform.position = position;
            Play(source, clip, gain);
            hold = Mathf.Max(hold, duckSeconds);
        }

        // Original shortwave station ident: fluttering carrier, three clipped
        // tones and a little detuned hiss. Keep the shipped sound bank intact.
        static AudioClip Station()
        {
            const int rate = 16000;
            float[] pcm = new float[rate * 29 / 20];
            var rng = new System.Random(207);
            float previous = 0f;
            for (int i = 0; i < pcm.Length; ++i)
            {
                float t = i / (float)rate;
                float carrier = t < .34f ? 495f : t < .68f ? 660f : 587f;
                float phase = t < .68f ? t % .34f : t - .68f;
                float length = t < .68f ? .29f : .61f;
                float env = Mathf.Clamp01(Mathf.Min(phase, length - phase) * 28f);
                float tone = carrier * (2f * Mathf.PI * phase + .00046f * Mathf.Sin(58f * t));
                float hiss = (float)rng.NextDouble() - .5f;
                float edge = Mathf.Clamp01(Mathf.Min(i, pcm.Length - 1 - i) / 170f);
                pcm[i] = edge * ((hiss - previous) * .095f +
                    env * (.30f * Mathf.Sin(tone) + .105f * Mathf.Sin(tone * 1.997f)) +
                    .038f * Mathf.Sin(2f * Mathf.PI * 147f * t));
                previous = hiss;
            }
            var station = AudioClip.Create("Machines | after-hours transmission", pcm.Length, 1, rate, false);
            station.SetData(pcm, 0);
            return station;
        }

        public void Radio(Vector3 at, bool on)
        {
            if (transmitting == on) return;
            AudioSource speaker = props[2];
            speaker.Stop();
            speaker.loop = transmitting = on;
            speaker.maxDistance = on ? 39f : 11f;
            if (!on) { speaker.clip = null; return; }
            if (!transmission) transmission = Station();
            speaker.transform.position = at;
            Play(speaker, transmission, .60f);
        }

        public void ShopAction(Vector3 at, int id)
        {
            At(id == ShopAccess.Lever ? unlock : id == ShopAccess.Cell ? fuse :
                id == ShopAccess.LeftDock ? rattle : torch, at, .51f, .26f);
        }

        public void Lift(Vector3 at)
        {
            // Stop lingering ground-floor footfalls when the two landings
            // overlap vertically. Both steps and breath resume on real sight.
            distant.Stop();
            voice.Stop();
            At(unlock, at, .56f, .40f);
            At(shut, at, .37f, .32f);
        }

        public void Ratchet(Vector3 at) => At(rattle, at, .47f, .32f);
        public void Stairs() => Play(close, open, .54f, .80f);
        public void DockOpen(Vector3 at) => At(shutter, at, .73f, .66f);
        public void DockEscape(Vector3 at)
        {
            StopAll();
            At(unlock, at + Vector3.up, .65f, 0f);
            ending.clip = escape;
            ending.volume = .78f;
            ending.PlayScheduled(AudioSettings.dspTime + .34);
        }

        internal Vector3 FusePosition { get; set; } = SliceProps.Fuse;

        public void Pickup()
        {
            At(fuse, FusePosition, .71f, .47f);
            armed = true;
            nextBreath = 2.4f;
        }

        // All new effects use the same fixed pool, mute preference and pause
        // state as the old interaction set. Only taking the fuse wakes her.
        public void TakePass() => At(keycard, SliceProps.Pass, .58f, .35f);
        public void OpenStores()
        {
            At(unlock, FusePosition, .60f, .28f);
            At(open, FusePosition, .38f, .30f);
        }
        public void FitFuse() => At(shut, SliceProps.Relay, .45f, .26f);
        public void Contact(bool valid) => At(valid ? torch : rattle, SliceProps.Relay,
                                              valid ? .61f : .78f, valid ? .09f : .55f);
        public void Relay() => At(breaker, SliceProps.Breaker, .74f, .75f);
        public void CardRelease() => At(keycard, SliceProps.Keycard, .72f, .48f);
        public void Torch(bool on) => Play(close, torch, .50f, on ? 1.025f : .965f);

        public void Locker()
        {
            forced = false;
            At(open, LockerPosition, .63f, .45f);
            // The close take hits 100 ms in; land it at the end of the .43 s swing.
            doorDelay = .325f;
        }

        public void Rattle()
        {
            forced = true;
            At(rattle, LockerPosition, .76f, .65f);
            doorDelay = .26f;
        }

        // The same non-spatial voice used for the final sting takes over the
        // edit. Both cues include their own room tone. Preserve the phase of
        // the synchronized stems and a live radio, not stale one-shot tails.
        public void BeginFilm(bool chase)
        {
            if (onFilm || paused || !running) return;
            onFilm = true;
            foreach (var source in sources)
            {
                if (source == room || source == low || source == high ||
                    (transmitting && source == props[2])) source.Pause();
                else source.Stop();
            }
            Play(ending, chase ? pursuitBeat : arrival, .87f);
        }

        public void EndFilm(bool chase)
        {
            if (!onFilm) return;
            ending.Stop();
            ending.clip = null;
            onFilm = false;
            if (chase)
            {
                // The recognition cry is already in the film. Do not replay
                // the same accent in the first frame of the resumed pursuit.
                spotCooldown = 4.5f;
                unseen = 0f;
                nextBreath = 2.25f;
            }
            if (paused) return;
            room.UnPause();
            low.UnPause();
            high.UnPause();
            if (transmitting) props[2].UnPause();
        }

        public void ListeningBreath()
        {
            if (!armed || !running || paused || onFilm || forced || voice.isPlaying) return;
            Play(voice, exhale, .49f, .92f);
            nextBreath = Mathf.Max(nextBreath, 2.25f);
        }

        public void Caught()
        {
            StopAll();
            Play(ending, scare, .84f);
        }

        public void Escaped()
        {
            StopAll();
            At(unlock, SliceProps.Exit + new Vector3(1.43f, 1.39f, .15f), .65f, 0f);
            At(shutter, SliceProps.Exit + Vector3.up * 1.8f, .65f, 0f);
            ending.clip = escape;
            ending.volume = .78f;
            ending.PlayScheduled(AudioSettings.dspTime + .57);
        }

        public void Mute(bool value)
        {
            muted = value;
            foreach (var source in sources) source.mute = muted || paused;
        }

        public void Pause(bool value)
        {
            if (paused == value) return;
            paused = value;
            // Opening the map immediately after Begin may precede the DSP cue.
            // Cancel that cue rather than letting it elapse behind the map.
            if (paused && running && AudioSettings.dspTime < cueTime)
            {
                restartLoops = true;
                room.Stop();
                low.Stop();
                high.Stop();
            }
            foreach (var source in sources)
            {
                source.mute = muted || paused;
                if (paused) source.Pause();
                else if (!onFilm || source == ending) source.UnPause();
            }
            if (!paused && restartLoops)
            {
                restartLoops = false;
                StartLoops();
            }
        }

        public void Tick(float dt, float walk, float stalk, bool sprint, float threat)
        {
            if (!running || paused || onFilm || dt <= 0f) return;
            float danger = Mathf.Clamp01(threat);
            if (doorDelay > 0f && (doorDelay -= dt) <= 0f)
                At(forced ? open : shut, LockerPosition, forced ? .52f : .64f, .24f);

            // SlicePlayer uses this same phase per metre. Downbeats coincide with
            // the troughs of its vertical bob even if comfort mode hides the bob.
            // Retain fractional phase and reject wall jitter and teleport deltas.
            if (walk > dt * .08f && walk < dt * 7f + .02f)
            {
                stride += walk * (sprint ? 2.62f : 3.12f) / Mathf.PI;
                if (stride >= 1f)
                {
                    stride -= 1f;
                    var take = (sprint ? runSteps : walkSteps).Next(rightFoot, random);
                    float gain = (sprint ? .46f : .37f) * Range(.93f, 1.04f);
                    Play(rightFoot ? right : left, take, gain, Range(.982f, 1.018f));
                    rightFoot = !rightFoot;
                }
            }
            if (armed) Shopper(dt, stalk, danger);
            Mix(dt, danger);
        }

        void Shopper(float dt, float distance, float danger)
        {
            if (distance > dt * .06f && distance < dt * 7f + .02f)
            {
                float chase = Mathf.InverseLerp(1.34f, 3.2f, distance / dt);
                drag += distance * Mathf.Lerp(4.38f, 2.73f, chase) / Mathf.PI;
                if (drag >= 1f)
                {
                    drag -= 1f;
                    distant.PlayOneShot(ghostSteps.Next(ghostRight, random), Mathf.Lerp(.57f, .72f, chase));
                    ghostRight = !ghostRight;
                }
            }

            spotCooldown -= dt;
            nextBreath -= dt;
            bool sees = InSight && (room.transform.position - distant.transform.position).sqrMagnitude < 16f * 16f;
            if (!sees) unseen += dt;
            else
            {
                if (unseen >= 1.4f && spotCooldown <= 0f)
                {
                    Play(voice, spotted, .80f);
                    hold = Mathf.Max(hold, .88f);
                    spotCooldown = 5f;
                    nextBreath = 2.45f;
                }
                unseen = 0f;
            }
            if (nextBreath <= 0f && danger > .08f && !forced && hold <= 0f)
            {
                Play(voice, secondBreath ? exhale : inhale, .75f, Range(.98f, 1.02f));
                secondBreath = !secondBreath;
                nextBreath = Range(4.7f, 7.6f);
                hold = .42f;
            }
        }

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        void StopAll()
        {
            onFilm = running = armed = restartLoops = false;
            doorDelay = 0f;
            foreach (var source in sources) if (source) source.Stop();
        }

        public void Dispose()
        {
            StopAll();
            foreach (var source in sources)
                if (source && !anchors.Contains(source.gameObject)) UnityEngine.Object.Destroy(source);
            foreach (var anchor in anchors) if (anchor) UnityEngine.Object.Destroy(anchor);
            if (transmission) UnityEngine.Object.Destroy(transmission);
            sources.Clear();
            anchors.Clear();
        }
    }
}
