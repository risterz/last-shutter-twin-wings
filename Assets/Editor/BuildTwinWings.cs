// Unity -batchmode -quit -buildTarget WebGL -executeMethod BuildTwinWings.Build
// Optional -twinQA enables localhost-only automation; never ship that build.
using System;
using System.IO;
using System.Linq;
using LastShutter;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildTwinWings
{
    const string Scene = "Assets/Scenes/Pharmacy.unity";
    const string Target = "Builds/WebGL";
    const string Packets = "Assets/Resources/" + PacketIO.Prefix;
    static readonly string[] Inputs = {
        "AtriumClock.bytes", "AtriumFountain.bytes", "ClosingShift.bytes", "ClosingShiftBM.bytes", "MallFixtures.bytes",
        "NightCity/District.bytes", "NightCity/District.png", "NightCity/Petronas.bytes",
        "RealMallSurfaces.bytes", "ShopAccess.bytes", "Lif17.png"
    };

    static bool QA => Array.Exists(Environment.GetCommandLineArgs(), s =>
        String.Equals(s, "-twinQA", StringComparison.OrdinalIgnoreCase));

    [MenuItem("Last Shutter/Build WebGL Prototype")]
    public static void Build()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            throw new BuildFailedException("WebGLSupport is not available in this Unity editor.");
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            throw new BuildFailedException("Switch to Web in Build Profiles or use -buildTarget WebGL.");
        if (!File.Exists(Scene)) throw new BuildFailedException("Missing " + Scene);
        if (QA) LastShutter.GhostPursuit.VerifyTwinPursuit();
        LastShutter.SeleraWashSet.VerifyForBuild();
        LastShutter.TwinFittingsImport.Verify();
        string generated = Packets.TrimEnd('/');
        if (Directory.Exists(generated) || File.Exists(generated + ".meta"))
            throw new BuildFailedException("Reserved temporary packet directory already exists: " + generated);
        foreach (string name in Inputs)
            if (!File.Exists("Assets/StreamingAssets/" + name))
                throw new BuildFailedException("Missing input " + name);

        bool background = PlayerSettings.runInBackground;
        var format = PlayerSettings.WebGL.compressionFormat;
        bool fallback = PlayerSettings.WebGL.decompressionFallback;
        bool hashes = PlayerSettings.WebGL.nameFilesAsHashes;
        try
        {
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            Directory.CreateDirectory(Packets + "NightCity");
            foreach (string name in Inputs)
                File.Copy("Assets/StreamingAssets/" + name, "Assets/Resources/" + PacketIO.ResourceKey(name) + ".bytes");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            long size = 0;
            foreach (string name in Inputs)
            {
                var file = "Assets/Resources/" + PacketIO.ResourceKey(name) + ".bytes";
                var packet = AssetDatabase.LoadAssetAtPath<TextAsset>(file);
                byte[] original = File.ReadAllBytes("Assets/StreamingAssets/" + name);
                if (!packet || !original.SequenceEqual(packet.bytes))
                    throw new BuildFailedException("Import did not preserve " + name);
                size += original.Length;
            }
            Debug.Log($"TWINS_PACKETS_OK count={Inputs.Length} bytes={size} QA={QA}");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { Scene }, locationPathName = Target, target = BuildTarget.WebGL,
                options = BuildOptions.None,
                extraScriptingDefines = QA ? new[] { "TWINS_QA" } : Array.Empty<string>()
            });
            if (report == null || report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Twin Wings WebGL build failed. See Player build log.");
            // The exact eleven assets are already imported in the data archive.
            // Only prune verified duplicate output files in the new Web export.
            foreach (string name in Inputs)
            {
                string exported = Target + "/StreamingAssets/" + name;
                if (File.Exists(exported) && File.ReadAllBytes(exported).SequenceEqual(
                      File.ReadAllBytes("Assets/StreamingAssets/" + name))) File.Delete(exported);
            }
            foreach (string file in new[] { "loader.js", "framework.js.gz", "wasm.gz", "data.gz" })
            {
                string output = Target + "/Build/WebGL." + file;
                if (!File.Exists(output)) throw new BuildFailedException("Missing generated output " + output);
                Debug.Log("TWINS_WEB_FILE " + output + " " + new FileInfo(output).Length);
            }
            Debug.Log($"TWINS_WEB_OK QA={QA} size={report.summary.totalSize} time={report.summary.totalTime}");
        }
        finally
        {
            PlayerSettings.runInBackground = background;
            PlayerSettings.WebGL.compressionFormat = format;
            PlayerSettings.WebGL.decompressionFallback = fallback;
            PlayerSettings.WebGL.nameFilesAsHashes = hashes;
            if (AssetDatabase.IsValidFolder(generated) && !AssetDatabase.DeleteAsset(generated))
                Debug.LogWarning("Could not remove temporary imports: " + generated);
            AssetDatabase.SaveAssets();
        }
    }
}
