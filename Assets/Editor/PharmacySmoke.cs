using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace LastShutter.EditorTools
{
    // Optional, batch-only. Omit -quit and -nographics: this method needs a real
    // render device and exits the editor itself after Play Mode has started.
    public static class PharmacySmoke
    {
        const string Deadline = "LastShutter.PharmacySmoke.Deadline";
        static string failure;

        public static void Run()
        {
            if (!Application.isBatchMode || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("Run only via -batchmode with graphics enabled.");
            PharmacySetup.Prepare();
            SessionState.SetFloat(Deadline, (float)EditorApplication.timeSinceStartup + 180f);
            Resume();
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Resume()
        {
            // The normal Play Mode domain reload clears static delegates.
            if (!Application.isBatchMode || SessionState.GetFloat(Deadline, 0f) <= 0f) return;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Application.logMessageReceived -= Record;
            Application.logMessageReceived += Record;
        }

        static void Record(string message, string stack, LogType type)
        {
            // Unity 6000.7.0f1 can throw from its delayed Search indexing callback
            // in batch Play Mode. It is unrelated to scene, runtime, or rendering.
            // Keep the original exception in the Editor log; exclude only this stack.
            if (type == LogType.Exception && Application.unityVersion == "6000.7.0f1" &&
                message.StartsWith("ArgumentOutOfRangeException:", StringComparison.Ordinal) &&
                stack.Contains("UnityEditor.Search.SearchDatabase") &&
                stack.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup") &&
                !stack.Contains("LastShutter."))
                return;
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                failure ??= message + "\n" + stack;
        }

        static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > SessionState.GetFloat(Deadline, 0f))
                    throw new TimeoutException("Pharmacy never reached its first playable frames.");
                if (!Application.isPlaying || Time.frameCount < 16 || Time.unscaledTime < .4f) return;
                if (failure != null) throw new InvalidOperationException(failure);
                var demo = Object.FindAnyObjectByType<SliceDemo>();
                var camera = Camera.main;
                if (!demo || !camera || !demo.GetComponentInChildren<SlicePlayer>() ||
                    !demo.GetComponentInChildren<GhostPursuit>() ||
                    !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
                    throw new InvalidOperationException("Missing gameplay component, active camera or URP.");
                var rig = demo.GetComponentInChildren<GhostRig>();
                if (!rig || !rig.Ready || !rig.EyeLine || rig.GetComponentsInChildren<MeshRenderer>().Length != 51)
                    throw new InvalidOperationException("The painted FBX rig is incomplete.");

                var surfaces = demo.GetComponentsInChildren<MeshRenderer>();
                bool stone = false, glow = false;
                foreach (var surface in surfaces)
                {
                    var mesh = surface.GetComponent<MeshFilter>();
                    var mat = surface.sharedMaterial;
                    if (!mesh || !mesh.sharedMesh || mesh.sharedMesh.vertexCount < 3 ||
                        !mat || !mat.shader || !mat.shader.isSupported || !mat.shader.name.StartsWith("Universal Render Pipeline/"))
                        throw new InvalidOperationException("Invalid geometry or shader on " + surface.name);
                    stone |= mat.IsKeywordEnabled("_NORMALMAP") && mat.IsKeywordEnabled("_METALLICSPECGLOSSMAP");
                    glow |= mat.IsKeywordEnabled("_EMISSION");
                }
                if (!stone || !glow) throw new InvalidOperationException("Missing floor or emissive material.");
                string path = Capture(camera);
                string storefronts = CaptureStorefronts(camera, surfaces);
                if (failure != null) throw new InvalidOperationException(failure);
                Debug.Log($"STOREFRONT_SMOKE PASS: 8 correct bays, 8 unique 1200x256 lit signs, {storefronts}");
                Debug.Log($"PHARMACY_SMOKE PASS: Play Mode, URP, 51 FBX shells, {surfaces.Length} mesh renderers, {path}");
                Finish(0);
            }
            catch (Exception error)
            {
                Debug.LogError("PHARMACY_SMOKE FAIL: " + error);
                Finish(1);
            }
        }

        static string Capture(Camera camera)
        {
            const int w = 1440, h = 810;
            var old = RenderTexture.active;
            var target = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var image = new Texture2D(w, h, TextureFormat.RGB24, false);
            try
            {
                var request = new RenderPipeline.StandardRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request))
                    throw new InvalidOperationException("The active renderer rejected a URP camera request.");
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                image.Apply(false, false);
                var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../QA/Unity-Pharmacy.png"));
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, image.EncodeToPNG());

                var pixels = image.GetPixels32();
                int min = 765, max = 0, pink = 0;
                for (int i = 0; i < pixels.Length; i += 101)
                {
                    var p = pixels[i];
                    int sum = p.r + p.g + p.b;
                    min = Math.Min(min, sum);
                    max = Math.Max(max, sum);
                    if (p.r > 200 && p.b > 200 && p.g < 15) pink++;
                }
                if (max - min < 45 || pink > pixels.Length / 1010)
                    throw new InvalidOperationException("Blank or shader-error frame. Inspect " + path);
                return path;
            }
            finally
            {
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(image);
            }
        }

        // The opening frame cannot show all eight shops. Shoot the real scene head-on,
        // west on the left and east on the right, south to north from the top down.
        static string CaptureStorefronts(Camera camera, MeshRenderer[] surfaces)
        {
            const int w = 1000, h = 250;
            string[] keys = { "Popular", "Tealive", "ZusCoffee", "FamilyMart",
                              "Watsons", "Padini", "SecretRecipe", "MrDiy" };
            const string prefix = "Storefront - ";
            var boards = Array.FindAll(surfaces, r => r.name.StartsWith(prefix, StringComparison.Ordinal));
            if (boards.Length != keys.Length)
                throw new InvalidOperationException($"Expected {keys.Length} storefronts, got {boards.Length}.");
            var unique = new System.Collections.Generic.HashSet<Texture2D>();
            var oldPosition = camera.transform.position;
            var oldRotation = camera.transform.rotation;
            float oldFov = camera.fieldOfView, oldAspect = camera.aspect;
            var oldTarget = camera.targetTexture;
            var oldActive = RenderTexture.active;
            var sheet = new Texture2D(2*w, 4*h, TextureFormat.RGB24, false);
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            try
            {
                camera.fieldOfView = 16f;
                camera.aspect = (float)w / h;
                var request = new RenderPipeline.StandardRequest { destination = rt };
                if (!RenderPipeline.SupportsRenderRequest(camera, request))
                    throw new InvalidOperationException("Storefront camera render request is unsupported.");
                for (int i = 0; i < keys.Length; i++)
                {
                    string key = keys[i];
                    int row = i / 2, column = i % 2, side = column == 0 ? -1 : 1;
                    var expected = new Vector3(side*5.719f, 3.394f, (row-1.5f)*6.25f);
                    var panel = Array.Find(boards, r => r.name == prefix + key);
                    var tex = Resources.Load<Texture2D>("StorefrontBrands/" + key);
                    if (!panel || !panel.enabled || !tex || !unique.Add(tex) || tex.width != 1200 || tex.height != 256)
                        throw new InvalidOperationException(key + ": missing, duplicate or rescaled 1200 x 256 sign.");
                    var mat = panel.sharedMaterial;
                    if (mat.GetTexture("_BaseMap") != tex || mat.GetTexture("_EmissionMap") != tex ||
                        !mat.IsKeywordEnabled("_EMISSION"))
                        throw new InvalidOperationException(key + ": mismatched artwork on face or backlight.");
                    var bounds = panel.bounds;
                    if (Vector3.Distance(bounds.center, expected) > .01f ||
                        Vector3.Distance(bounds.size, new Vector3(0, .86f, 4.03f)) > .01f ||
                        Mathf.Abs(bounds.size.z / bounds.size.y - (float)tex.width / tex.height) > .01f)
                        throw new InvalidOperationException(key + ": wrong bay or distorted sign geometry.");

                    camera.transform.SetPositionAndRotation(new Vector3(side*1.3f, expected.y, expected.z),
                        Quaternion.LookRotation(Vector3.right * side, Vector3.up));
                    RenderPipeline.SubmitRenderRequest(camera, request);
                    RenderTexture.active = rt;
                    // ReadPixels has a bottom-left origin, as does Unity's PNG encoder.
                    sheet.ReadPixels(new Rect(0, 0, w, h), column*w, (3-row)*h, false);
                }
                sheet.Apply(false, false);
                var path = Path.GetFullPath(Path.Combine(Application.dataPath, "../QA/Unity-Storefronts.png"));
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, sheet.EncodeToPNG());
                var pixels = sheet.GetPixels32();
                // Sample the visible board only, not the steel bezel or dark shutter.
                // Compare structure rather than brightness: lighting/ACES changes colour.
                float px = h / (2f * (5.719f - 1.3f) * Mathf.Tan(8f * Mathf.Deg2Rad));
                for (int i = 0; i < keys.Length; i++)
                {
                    string key = keys[i];
                    var tex = Resources.Load<Texture2D>("StorefrontBrands/" + key);
                    var png = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    try
                    {
                        if (!ImageConversion.LoadImage(png, File.ReadAllBytes(AssetDatabase.GetAssetPath(tex))))
                            throw new InvalidOperationException(key + ": source PNG could not be decoded.");
                        var original = png.GetPixels32();
                        int cx = (i%2)*w + w/2, cy = (3-i/2)*h + h/2;
                        int count = 0, pink = 0, low = 765, high = 0;
                        double total = 0, normal = 0, reversed = 0, upsideDown = 0;
                        for (int y = 0; y < 48; y++)
                        for (int x = 0; x < 224; x++)
                        {
                            float u = (x+.5f)/224f, v = (y+.5f)/48f;
                            int sx = (int)(u * png.width), sy = (int)(v * png.height);
                            int dx = (int)(cx + (u-.5f) * 4.03f * px), dy = (int)(cy + (v-.5f) * .86f * px);
                            var rendered = pixels[dy * 2*w + dx];
                            int tone = Tone(rendered), src = Tone(original[sy*png.width + sx]);
                            low = Math.Min(low, tone);
                            high = Math.Max(high, tone);
                            if (rendered.r > 210 && rendered.b > 210 && rendered.g < 25) pink++;
                            total += tone;
                            normal += tone * src;
                            reversed += tone * Tone(original[sy*png.width + png.width-1-sx]);
                            upsideDown += tone * Tone(original[(png.height-1-sy)*png.width + sx]);
                            count++;
                        }
                        // A large advantage for a flipped template indicates mirrored lettering.
                        double tolerance = total * 8;
                        if (high-low < 45 || pink > count/10 || Math.Max(reversed, upsideDown) > normal + tolerance)
                            throw new InvalidOperationException(key + ": blank, pink or flipped panel. Inspect " + path);
                    }
                    finally { Object.DestroyImmediate(png); }
                }
                return path;
            }
            finally
            {
                camera.transform.SetPositionAndRotation(oldPosition, oldRotation);
                camera.targetTexture = oldTarget;
                camera.fieldOfView = oldFov;
                camera.aspect = oldAspect;
                RenderTexture.active = oldActive;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(sheet);
            }
        }

        static int Tone(Color32 pixel) => pixel.r + pixel.g + pixel.b;


        static void Finish(int code)
        {
            SessionState.SetFloat(Deadline, 0f);
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= Record;
            EditorApplication.Exit(code);
        }
    }
}
