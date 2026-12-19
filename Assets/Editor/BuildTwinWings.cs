// Unity -batchmode -quit -buildTarget WebGL -executeMethod BuildTwinWings.Build
// Optional -twinQA enables localhost-only automation; never ship that build.
using System;
using System.IO;
using System.Linq;
using LastShutter;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildTwinWings
{
    internal const string Scene = "Assets/Scenes/Pharmacy.unity";
    const string SceneGuid = "8f53ac1b27ac540e7345ded14718e4f0";
    const string BootstrapPath = "Assets/Scripts/SliceDemo.cs";
    const string BootstrapGuid = "678bbf0d0943fa8eacb5e2f214459b14";
    const long MonoScriptFileId = 11500000;
    const string Target = "Builds/WebGL";
    const string Packets = "Assets/Resources/" + PacketIO.Prefix;
    static readonly string[] Inputs = {
        "AtriumClock.bytes", "AtriumFountain.bytes", "ClosingShift.bytes", "ClosingShiftBM.bytes", "MallFixtures.bytes",
        "NightCity/District.bytes", "NightCity/District.png", "NightCity/Petronas.bytes",
        "RealMallSurfaces.bytes", "ShopAccess.bytes", "Lif17.png"
    };

    static bool QA => Array.Exists(Environment.GetCommandLineArgs(), s =>
        String.Equals(s, "-twinQA", StringComparison.OrdinalIgnoreCase));

    // RC1 player boot exposed a startup failure not caught by
    // the editor's successful build report. Validate the imported asset and the
    // actual enabled component that starts the game, not just their YAML bytes.
    static void VerifyBootstrapImport()
    {
        const ImportAssetOptions refresh = ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport;
        AssetDatabase.ImportAsset(BootstrapPath, refresh);
        AssetDatabase.ImportAsset(Scene, refresh);
        var script = AssetDatabase.LoadAssetAtPath<MonoScript>(BootstrapPath);
        if (!script || script.GetClass() != typeof(SliceDemo) ||
            AssetDatabase.GetAssetPath(script) != BootstrapPath ||
            AssetDatabase.AssetPathToGUID(BootstrapPath) != BootstrapGuid ||
            AssetDatabase.GUIDToAssetPath(BootstrapGuid) != BootstrapPath ||
            !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(script, out string guid, out long localId) ||
            guid != BootstrapGuid || localId != MonoScriptFileId ||
            AssetDatabase.AssetPathToGUID(Scene) != SceneGuid ||
            AssetDatabase.GUIDToAssetPath(SceneGuid) != Scene)
            throw new BuildFailedException("Pharmacy scene has an invalid or unresolved SliceDemo MonoScript reference.");

        var scene = SceneManager.GetSceneByPath(Scene);
        bool openedForVerification = !scene.IsValid() || !scene.isLoaded;
        if (openedForVerification) scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Additive);
        try
        {
            if (scene.isDirty)
                throw new BuildFailedException("Save Pharmacy scene changes before verifying the player entry point.");
            VerifyBootstrapScene(scene);
            Debug.Log("TW22_BOOTSTRAP_PREFLIGHT_OK script=LastShutter.SliceDemo guid=" + BootstrapGuid +
                " localId=" + MonoScriptFileId + " root=1 missing=0");
        }
        finally
        {
            if (openedForVerification && !EditorSceneManager.CloseScene(scene, true))
                throw new BuildFailedException("Unable to close the temporarily opened Pharmacy scene.");
        }
    }

    internal static void VerifyBootstrapScene(UnityEngine.SceneManagement.Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded || scene.path != Scene)
            throw new BuildFailedException("Unable to verify player entry point for " + scene.path);
        GameObject[] roots = scene.GetRootGameObjects();
        int bootstrapCount = 0;
        foreach (var root in roots)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                var obj = child.gameObject;
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(obj) != 0 ||
                    Array.Exists(obj.GetComponents<Component>(), component => !component))
                    throw new BuildFailedException("Component missing from Pharmacy scene object: " + obj.name);
                var instances = obj.GetComponents<SliceDemo>();
                if (instances.Length == 0) continue;
                bootstrapCount += instances.Length;
                var bootstrap = obj.GetComponent<SliceDemo>();
                if (obj != root || obj.name != "Last Shutter - Pharmacy" || !obj.activeInHierarchy ||
                    !bootstrap || !bootstrap.enabled ||
                    AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(bootstrap)) != BootstrapPath)
                    throw new BuildFailedException("Pharmacy scene bootstrap must be a valid enabled SliceDemo on its active root.");
            }
        }
        if (bootstrapCount != 1)
            throw new BuildFailedException("Expected exactly one Pharmacy scene bootstrap; found " + bootstrapCount);
    }

    // Verify imported size, plus the written artwork bytes, before native WebGL packaging.
    static void VerifyTenants()
    {
        string[] records = {
            "Assets/Resources/StorefrontBrands/FamilyMart.png|426ba6d75d0d591cef8195800508807f1c8a5e4a788135b2d62ed17fe8436d20",
            "Assets/Resources/StorefrontBrands/MrDiy.png|1c2fb2e5d0b8e14a218729c425ad1ea40a622edefbb04e9692df4c310aa582d0",
            "Assets/Resources/StorefrontBrands/Padini.png|be7b991cd894d7cc16930a698363470d56950296af3895f4f3e7ac59cb5d5087",
            "Assets/Resources/StorefrontBrands/Popular.png|a2e67c1539a6f3511694c869650931bc2612955e44478223c79f7de0cfe67d06",
            "Assets/Resources/StorefrontBrands/SecretRecipe.png|058cf74a23028df5c1791f3945c512cd3ddb6302402648b702508a545c0605cf",
            "Assets/Resources/StorefrontBrands/Tealive.png|e77c66214ca25bc33687f211a85fc92e5322f3f78cc80f0792f1dd8c44e2905e",
            "Assets/Resources/StorefrontBrands/Watsons.png|aa90810c51af572cff056fe40ee1631000633225b04ce4301b6f18e9dff780dd",
            "Assets/Resources/StorefrontBrands/ZusCoffee.png|07b438534e0737b998244e41b7612a79f71f30503b9de17111248a3548b1f7ee",
            "Assets/Resources/WingStores/AlIkhsan.png|e2d5f6dd4e22e585064e11d6c7d61e4b72d29635280928537ffdd868b715ad74",
            "Assets/Resources/WingStores/Chagee.png|46e5238351a4b4143b004ab85d16772bee01a7e615037648286742ed01b6b945",
            "Assets/Resources/WingStores/ChickenRiceShop.png|25fc3bb5853742b58becdf7963aa2d848d0eee9a8ca99f7434b5254d683aa5a9",
            "Assets/Resources/WingStores/Daiso.png|179477f66f04649106cfccf7ac3d97fcb0d90e8603b86e9c01725607e97cfbce",
            "Assets/Resources/WingStores/GSC.png|e31417fd6dc0eb3a8ac83961b4790fd1ac2ed1ac47b4377a159f30df2576af58",
            "Assets/Resources/WingStores/GigiCoffee.png|e522c252e705bf8e6dc4dacf994ca6208f2619a8ccf3f8135b13625218278709",
            "Assets/Resources/WingStores/HM.png|781dd50c93837f60e70d26ca4c034949caa60eb6ef7b7046892fe220a236baee",
            "Assets/Resources/WingStores/HarveyNorman.png|47dec65c054831b920d1ca0dad58cfca2a0749eb73f8554feef3a02aba703c90",
            "Assets/Resources/WingStores/InsideScoop.png|e9009e192cd9e4392e96c1642a44090119857cec671c929ec64500d443b15854",
            "Assets/Resources/WingStores/JayaGrocer.png|012db62d66ff0662cad00083fe01c798ce9389a575ccde3a3c9b0baaff25061a",
            "Assets/Resources/WingStores/Machines.png|b7a09d33802e31502ca2bb8d81a8ad10376731e547c40e9f95fadefaaaa24d99",
            "Assets/Resources/WingStores/Nandos.png|ad6b256ba2d3511ebfbc212779bbcaf033196c7b39c3410038621ec1ac214601",
            "Assets/Resources/WingStores/Sephora.png|57e4b1dce96383d1092782b3be445f66da36983ac3dd61d35336f39f1f4f372f",
            "Assets/Resources/WingStores/SportsDirect.png|3459b5e59127f1f53d553ea4f10ebe026c747f0e6396dfad2d5ac981ddd9a429",
            "Assets/Resources/WingStores/SushiKing.png|08a5e579c7a1baf5141726cf0c3b6f0e3c5c1cbb8d58ef739691ad5fc8ce68ad",
            "Assets/Resources/WingStores/Xiaomi.png|45c1345a78a65aefcb3b08aad121847fc401fc91097dd10f3270d26b69197d29"
        };
        using (var digest = System.Security.Cryptography.SHA256.Create())
            foreach (var record in records)
            {
                var cols = record.Split('|');
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(cols[0]);
                var actual = BitConverter.ToString(digest.ComputeHash(File.ReadAllBytes(cols[0]))).Replace("-","").ToLowerInvariant();
                if (!texture || texture.width!=1200 || texture.height!=256 || actual!=cols[1])
                    throw new BuildFailedException("Tenant sign import mismatch: "+cols[0]);
            }
        Debug.Log("TW16_FRONTAGES_OK count="+records.Length);
    }
    static void VerifyNightCases()
    {
        foreach (var spec in new[] { "GuardArchive17/Plot|2000|198", "GuardArchive17/Clinic|2000|198", "Screening17/FilmFrames|1280|800" })
        {
            var parts=spec.Split('|'); var tex=Resources.Load<Texture2D>(parts[0]);
            if(!tex || tex.width != int.Parse(parts[1]) || tex.height != int.Parse(parts[2]))
                throw new BuildFailedException("Invalid optional strip import: "+parts[0]);
        }
        var clip=Resources.Load<AudioClip>("Screening17/FilmMotor");
        if(!clip || Mathf.Abs(clip.length-4f)>.025f || clip.channels!=1)
            throw new BuildFailedException("CSG spatial motor loop not imported intact.");
        foreach(var key in new[] { "K35Mesh", "K35MeshLow", "Coating", "Satin", "Grain" })
        {
            var src=Resources.Load<TextAsset>("TwinQuestArt/"+key);
            if(!src || src.bytes.Length<8192) throw new BuildFailedException("Missing prop bank "+key);
            if(key.StartsWith("K35Mesh") && (src.bytes[0]!=31 || src.bytes[1]!=139))
                throw new BuildFailedException("Damaged projector packet: "+key);
        }
        Debug.Log("TW17_CASE_IMPORT_OK strips=3 banks=5 motor=4s");
    }

    static void Validate18()
    {
        foreach(var k in new[]{"High","Low","Finishes","FinishS","FinishN","Slab","SlabN","SlabS"})
        {var b=Resources.Load<TextAsset>("CarPark18/"+k);if(!b || b.bytes.Length<1000)throw new BuildFailedException("B2 archive missing: "+k);}
        foreach(var k in new[]{"Props","PropsLow","Fabric","Finish"})
        {var b=Resources.Load<TextAsset>("Bag18/"+k);if(!b || b.bytes.Length<300)throw new BuildFailedException("Bag archive missing: "+k);}
        foreach(var k in new[]{"Message0","Message1"})
        {var a=Resources.Load<AudioClip>("Bag18/"+k);if(!a || a.channels!=1 || a.length<2f)throw new BuildFailedException("Bag answerphone clip missing: "+k);}
        Debug.Log("TW18_EXPANSION_IMPORT_OK parks=8 bag=4 calls=2");
    }

    [MenuItem("Last Shutter/Build WebGL Prototype")]
    static void ValidateLastCall23()
    {
        var station=Resources.Load<TextAsset>("TwinWings23/GS-Intercom23");
        if(!station || station.bytes.Length!=582812) throw new BuildFailedException("Last Call intercom packet not imported intact");
        foreach(var name in new[]{"BrokenLine","RecoveredLine","Ring"}) {
            var clip=Resources.Load<AudioClip>("LastCall23/"+name);
            if(!clip || clip.channels!=1 || clip.length<.25f) throw new BuildFailedException("Invalid Last Call clip "+name);
        }
        foreach(var name in new[]{"ClockRoll","RelayTest"}) {
            var t=Resources.Load<Texture2D>("LastCall23/"+name);
            if(!t || t.width<128 || t.height<64) throw new BuildFailedException("Invalid Last Call document "+name);
        }
        Debug.Log("TW23_LAST_CALL_IMPORT_OK station=1 slips=2 clips=3");
    }
    public static void Build()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            throw new BuildFailedException("WebGLSupport is not available in this Unity editor.");
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            throw new BuildFailedException("Switch to Web in Build Profiles or use -buildTarget WebGL.");
        if (!File.Exists(Scene)) throw new BuildFailedException("Missing " + Scene);
        VerifyBootstrapImport();
        if (QA) LastShutter.GhostPursuit.VerifyTwinPursuit();
        LastShutter.SeleraWashSet.VerifyForBuild();
        LastShutter.TwinFittingsImport.Verify();
        string generated = Packets.TrimEnd('/');
        if (Directory.Exists(generated) || File.Exists(generated + ".meta"))
            throw new BuildFailedException("Reserved temporary packet directory already exists: " + generated);
        foreach (string name in Inputs)
            if (!File.Exists("Assets/StreamingAssets/" + name))
                throw new BuildFailedException("Missing input " + name);

        VerifyTenants();
        VerifyNightCases(); Validate18(); ValidateLastCall23();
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
                options = BuildOptions.CleanBuildCache,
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

// Check again on the build pipeline's actual scene instance before it is
// serialized into player data. The editor preflight alone cannot cover this.
public sealed class TwinWingsBootstrapBuildCheck22 : IProcessSceneWithReport
{
    public int callbackOrder => int.MaxValue;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report == null || report.summary.platform != BuildTarget.WebGL || scene.path != BuildTwinWings.Scene)
            return;
        BuildTwinWings.VerifyBootstrapScene(scene);
        Debug.Log("TW22_BOOTSTRAP_PLAYER_SCENE_OK root=1 missing=0");
    }
}
