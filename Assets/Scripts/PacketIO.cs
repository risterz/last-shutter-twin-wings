// Twin Wings: retain the existing packets byte-for-byte on every platform.
// Browsers have an HTTP StreamingAssets URL, not a local filesystem.
using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LastShutter
{

    // No gameplay, lighting, geometry or HUD is disabled by this preset.
    // Main camera only: preserve full-size local CCTV render targets.
    internal static class TwinWebQuality
    {
        internal static bool Low { get; private set; }
        internal static bool SelectLow(string url, string renderer)
        {
            if (!String.IsNullOrEmpty(url))
            {
                int start=url.IndexOf('?'), end=url.IndexOf('#');
                if (end<0) end=url.Length;
                if (start>=0 && start<end)
                    foreach (var part in url.Substring(start+1,end-start-1).Split('&'))
                    {
                        if (String.Equals(part,"quality=low",StringComparison.OrdinalIgnoreCase)) return true;
                        if (String.Equals(part,"quality=high",StringComparison.OrdinalIgnoreCase)) return false;
                    }
            }
            string name=(renderer??String.Empty).ToLowerInvariant();
            return name.Contains("swiftshader") || name.Contains("llvmpipe") ||
                name.Contains("softpipe") || name.Contains("lavapipe") ||
                name.Contains("software rasterizer") || name.Contains("software renderer") ||
                name.Contains("microsoft basic render driver");
        }
        static bool software;
        static int lastW, lastH;

        // A larger window must not multiply the CPU raster cost. Only the
        // scene is scaled; native-font HUD and menu dimensions never change.
        internal static float Budget(int w, int h)
        {
            const double pixels=384d*216d;
            return (float)Math.Max(.1,Math.Min(.60,Math.Sqrt(pixels/Math.Max(1d,(double)w*h))));
        }
        internal static void Resize()
        {
            if (!software) return;
            int w=Screen.width, h=Screen.height;
            if ((w==lastW && h==lastH) || w<1 || h<1) return;
            var asset=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (asset==null) return;
            lastW=w; lastH=h;
            asset.renderScale=Budget(w,h);
        }
        internal static void Select()
        {
            Low=SelectLow(Application.absoluteURL,SystemInfo.graphicsDeviceName);
            software=Low && SelectLow(null,SystemInfo.graphicsDeviceName);
            Debug.Log("TWINS_VIDEO "+(Low?"low":"high"));
        }
        internal static void MainCamera(Camera camera)
        {
            if (!Low)
            {
                // llvmpipe can saturate the entire HDR post buffer on forced
                // High with ANGLE EGL. Keep all detail, probes, shadows and scale,
                // but bypass the problematic HDR resolves on that CPU only.
                string device=SystemInfo.graphicsDeviceName??String.Empty;
                if(device.IndexOf("llvmpipe",StringComparison.OrdinalIgnoreCase)>=0)
                {
                    camera.allowHDR=false;
                    camera.allowMSAA=false;
                    camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
                    Debug.Log("TWINS_VIDEO_LDR llvmpipe");
                    return;
                }
                // Fine louvres, fabric and hair should not shimmer in motion.
                // Apply to the scene only: preserve native HUD and CCTV pixels.
                camera.GetUniversalAdditionalCameraData().antialiasing =
                    AntialiasingMode.FastApproximateAntialiasing;
                return;
            }
            camera.allowHDR=false;
            camera.allowMSAA=false;
            var urp=camera.GetUniversalAdditionalCameraData();
            urp.renderShadows=false;
            urp.renderPostProcessing=false;
        }
    }

    public static class PacketIO
    {
        public const string Prefix = "TwinWingPackets/";
        public static string ResourceKey(string relative)
        {
            string key = relative.Replace('\\','/').TrimStart('/');
            if (key.Contains("..") || key.Contains(":"))
                throw new InvalidDataException("Invalid mall packet key: " + key);
            // NightCity/District has both a PNG and a binary of the same name.
            return Prefix + key.Replace('.', '_');
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        static TextAsset Packet(string relative)
        {
            var packet = Resources.Load<TextAsset>(ResourceKey(relative));
            if (!packet) throw new FileNotFoundException("Missing bundled mall packet.", relative);
            return packet;
        }

        internal static Stream OpenPacket(string relative) =>
            new MemoryStream(ReadBytes(relative), false);

        internal static byte[] ReadBytes(string relative)
        {
            var data = Packet(relative).bytes;
            Debug.Log("TWINS_PACKET " + relative + " " + data.Length);
            return data;
        }

        internal static bool SmallPrint(string relative) =>
            Resources.Load<TextAsset>(ResourceKey(relative)) is TextAsset art && art.bytes.Length < 1048576;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void BrowserDefaults()
        {
            TwinWebQuality.Select();
            Application.runInBackground = true;
            Application.targetFrameRate = -1;
            WebGLInput.captureAllKeyboardInput = false;
            WebGLInput.stickyCursorLock = false;
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as
                UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            if (pipeline != null)
            {
                pipeline.additionalLightsShadowmapResolution = 1024;
                pipeline.msaaSampleCount = 1;
                pipeline.shadowDistance = TwinWebQuality.Low ? 0f : 23f;
                pipeline.renderScale = TwinWebQuality.Low ? .60f : .9f;
            }
        }
#else
        internal static Stream OpenPacket(string relative) =>
            File.OpenRead(Path.Combine(Application.streamingAssetsPath, relative));
        internal static byte[] ReadBytes(string relative) =>
            File.ReadAllBytes(Path.Combine(Application.streamingAssetsPath, relative));
        internal static bool SmallPrint(string relative)
        {
            var path = Path.Combine(Application.streamingAssetsPath, relative);
            return File.Exists(path) && new FileInfo(path).Length < 1048576;
        }
#endif
    }
}
