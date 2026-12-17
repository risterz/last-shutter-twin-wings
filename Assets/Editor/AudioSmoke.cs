using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastShutter.EditorTools
{
    // Synchronous: -batchmode -executeMethod LastShutter.EditorTools.AudioSmoke.Run -quit
    // Checks real bindings and dispatch, not keyboard input or speaker output.
    public static class AudioSmoke
    {
        const string Root = "LastShutterAudio/";
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        static void Check(bool ok, string cause)
        {
            if (!ok) throw new InvalidOperationException("AUDIO_SMOKE: " + cause);
        }

        static object Read(object o, string field)
        {
            return (o.GetType().GetField(field, Fields) ?? throw new MissingFieldException(field)).GetValue(o);
        }

        static object Call(object o, string name, params object[] args)
        {
            return (o.GetType().GetMethod(name, Fields) ?? throw new MissingMethodException(name)).Invoke(o, args);
        }

        static AudioSource Source(object mixer, string name) => (AudioSource)Read(mixer, name);
        static bool Assigned(AudioSource source, string name) => source.clip && source.clip.name == name;
        static void Step(object mixer, float walk, float ghost, bool run, float threat) =>
            Call(mixer, "Tick", .05f, walk, ghost, run, threat);

        public static void Run()
        {
            var paths = new List<string> {
                "Ambience/MallBed", "Ambience/TensionLow", "Ambience/ThreatHigh",
                "Actions/Fuse", "Actions/Breaker", "Actions/Keycard", "Actions/CardUnlock",
                "Actions/LockerOpen", "Actions/LockerClose", "Actions/LockerRattle", "Actions/Shutter", "Actions/Torch",
                "Ghost/Breath01", "Ghost/Breath02", "Ghost/Spotted", "Ghost/Scare", "Ghost/Escaped"
            };
            foreach (var bank in new[]{"Walk","Run","Ghost"})
                for (int i = 1; i <= 6; ++i) paths.Add("Steps/" + bank + i.ToString("00"));

            var clips = new HashSet<AudioClip>();
            foreach (string path in paths)
            {
                var clip = Resources.Load<AudioClip>(Root + path);
                Check(clip && clips.Add(clip), "Missing or duplicate " + path);
                bool stem = path.StartsWith("Ambience/", StringComparison.Ordinal);
                int channels = stem || path == "Ghost/Scare" || path == "Ghost/Escaped" ? 2 : 1;
                Check(clip.channels == channels && clip.frequency == 48000 && clip.samples > 4800, "Format " + path);
                if (stem) Check(clip.samples == (path == "Ambience/MallBed" ? 1392000 : 1152000), "Loop length " + path);
                var importer = AssetImporter.GetAtPath("Assets/Resources/" + Root + path + ".wav") as AudioImporter;
                Check(importer && !importer.forceToMono && !importer.loadInBackground, "Importer " + path);
                var settings = importer.defaultSampleSettings;
                Check(settings.compressionFormat == AudioCompressionFormat.PCM && settings.preloadAudioData &&
                    settings.loadType == AudioClipLoadType.DecompressOnLoad &&
                    settings.sampleRateSetting == AudioSampleRateSetting.PreserveSampleRate, "PCM settings " + path);
                if (clip.loadState == AudioDataLoadState.Unloaded) Check(clip.LoadAudioData(), "Load " + path);
                var data = new float[clip.samples * channels];
                Check(clip.GetData(data, 0), "Unreadable PCM " + path);
                float peak = 0;
                for (int i = 0; i < data.Length; ++i)
                {
                    float a = Mathf.Abs(data[i]);
                    Check(a < .99f, path);
                    if (a > peak) peak = a;
                }
                Check(peak > .01f, "Silent " + path);
                for (int c = 0; c < channels; ++c)
                    Check(Mathf.Abs(data[c] - data[data.Length - channels + c]) < .002f, "Boundary " + path);
            }
            Check(Resources.LoadAll<AudioClip>("LastShutterAudio").Length == 35, "Unexpected bank contents");
            var credits = Resources.Load<TextAsset>(Root + "Credits");
            Check(credits && credits.text.Contains("creativecommons.org/publicdomain/zero/1.0/"), "Missing credits");
            Debug.Log("AUDIO_RESOURCES PASS: 35 distinct 48 kHz PCM clips, 30 mono / 5 stereo; levels, boundaries, credits.");
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("Temporary audio QA");
                SceneManager.MoveGameObjectToScene(root, scene);
                var listener = new GameObject("Listener");
                listener.transform.SetParent(root.transform, false);
                var shopper = new GameObject("Shopper");
                shopper.transform.SetParent(root.transform, false);
                shopper.transform.localPosition = Vector3.forward * 5f;
                var type = typeof(SliceDemo).Assembly.GetType("LastShutter.SliceAudio", true);
                var mixer = Activator.CreateInstance(type, new object[]{listener, shopper});
                var sources = root.GetComponentsInChildren<AudioSource>(true);
                Check(sources.Length == 12, "Emitter count");
                foreach (var source in sources) Check(!source.playOnAwake && !source.clip, "Title audio");
                var room = Source(mixer, "room");
                var low = Source(mixer, "low");
                var high = Source(mixer, "high");
                var voice = Source(mixer, "voice");
                var left = Source(mixer, "left");
                var right = Source(mixer, "right");
                var props = (AudioSource[])Read(mixer, "props");
                var ending = Source(mixer, "ending");
                Call(mixer, "Begin");
                Check(Assigned(room, "MallBed") && Assigned(low, "TensionLow") && Assigned(high, "ThreatHigh") &&
                    room.loop && low.loop && high.loop, "Loop bindings");
                type.GetProperty("InSight").SetValue(mixer, true, null);
                for (int i=0; i<22; i++) Step(mixer, 0f, .16f, false, 1f);
                Check(!voice.clip && !(bool)Read(mixer, "ghostRight") && (float)Read(mixer, "drag") == .5f &&
                    !left.clip && !right.clip && room.volume > .4f && low.volume > .4f && high.volume < .001f,
                    "Ghost or footsteps before activation");
                for (int i=0; i<6; ++i) Step(mixer, .15f, 0f, false, 0f);
                Check(left.clip && left.clip.name.StartsWith("Walk") && !right.clip, "First walk");
                Call(mixer, "Pause", true);
                float phase = (float)Read(mixer, "stride");
                Step(mixer, .27f, 0f, true, 1f);
                Check(phase == (float)Read(mixer, "stride"), "Map did not freeze stride");
                foreach (var s in sources) Check(s.mute, "Pause leaked audio");
                Call(mixer, "Mute", true);
                Call(mixer, "Pause", false);
                foreach (var s in sources) Check(s.mute, "Resume lost mute");
                Call(mixer, "Mute", false);
                foreach (var s in sources) Check(!s.mute, "Muted after resume");
                for (int i=0; i<5; i++) Step(mixer, .27f, 0f, true, 0f);
                Check(right.clip && right.clip.name.StartsWith("Run"), "Sprint bank");
                Call(mixer, "Torch", true);
                Check(Assigned(Source(mixer, "close"), "Torch"), "Torch");
                Call(mixer, "Pickup");
                Check(Assigned(props[0], "Fuse"), "Pickup");
                Step(mixer, 0f, .16f, false, 1f);
                Check(Assigned(voice, "Spotted"), "Sight cue");
                for (int i=0; i<17; ++i) Step(mixer, 0f, .16f, false, 1f);
                Check(high.volume > .24f && low.volume < .001f && (float)Read(mixer, "drag") != .5f, "Pursuit mix");
                Call(mixer, "Relay");
                Call(mixer, "CardRelease");
                Check(Assigned(props[1],"Breaker") && Assigned(props[2],"Keycard"), "Relay/card");
                Call(mixer, "Locker");
                Check(Assigned(props[0],"LockerOpen"), "Locker opening");
                for (int i=0; i<8; ++i) Step(mixer, 0f, 0f, false, 0f);
                Check(Assigned(props[1],"LockerClose"), "Locker closing");
                Call(mixer, "Rattle");
                Check(Assigned(props[2],"LockerRattle"), "Locker rattle");
                Call(mixer, "Caught");
                Check(Assigned(ending, "Scare"), "Scare cue");
                Call(mixer, "Escaped");
                Check(Assigned(ending, "Escaped") && Assigned(props[0],"CardUnlock") && Assigned(props[1],"Shutter"), "Exit");
                Check(root.GetComponentsInChildren<AudioSource>(true).Length == 12, "Emitter growth");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
            Debug.Log("AUDIO_SMOKE PASS: resources, stems, stride, pursuit gate, pause/mute, actions and endings. Dispatch only.");
        }
    }
}
