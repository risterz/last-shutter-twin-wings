using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace LastShutter.EditorTools
{
    // A clean checkout contains a playable scene, not a template scene. URP generates
    // its assets through the installed package so no package-internal GUIDs are guessed.
    public static class PharmacySetup
    {
        const string ScenePath = "Assets/Scenes/Pharmacy.unity";
        const string SettingsDir = "Assets/PharmacySettings";
        const string RendererPath = SettingsDir + "/PharmacyRenderer.asset";
        const string PipelinePath = SettingsDir + "/PharmacyURP.asset";
        const string ShaderDir = "Assets/Resources/PharmacyShaders";
        const string Executable = "Builds/Windows/Last Shutter.exe";
        const string PrepareMenu = "Last Shutter/Prepare Pharmacy Prototype";

        [InitializeOnLoadMethod]
        static void AfterDomainLoad()
        {
            // Batch users can call Prepare or BuildWindows directly with -executeMethod.
            if (!Application.isBatchMode)
                EditorApplication.delayCall += PrepareOnFirstImport;
        }

        static void PrepareOnFirstImport()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += PrepareOnFirstImport;
                return;
            }

            var current = SceneManager.GetActiveScene();
            bool untitled = SceneManager.sceneCount == 1 && current.IsValid() &&
                string.IsNullOrEmpty(current.path) && !current.isDirty;
            bool installed = GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset &&
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath) &&
                AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath) &&
                AssetDatabase.LoadAssetAtPath<Material>(ShaderDir + "/StoneLit.mat");

            if (!installed) Configure();
            // Never close a named scene or discard unsaved work on import/recompile.
            if (untitled) EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (untitled || current.path == ScenePath) CheckRoot();
        }

        [MenuItem(PrepareMenu)]
        public static void Prepare()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before preparing the pharmacy.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Configure();
            if (SceneManager.GetActiveScene().path != ScenePath || SceneManager.sceneCount != 1)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            CheckRoot();
            Debug.Log("Last Shutter: Pharmacy scene, URP, lights, shader references and build scene ready. Press Play.");
        }

        static void CheckRoot()
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.TryGetComponent<SliceDemo>(out var demo) && demo.enabled && root.activeSelf)
                    return;
            }
            throw new InvalidOperationException("Pharmacy.unity requires its active LastShutter.SliceDemo root.");
        }

        static void Configure()
        {
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                throw new FileNotFoundException("Missing the pharmacy scene.", ScenePath);
            if (LayerMask.NameToLayer("Level") != 8)
                throw new InvalidOperationException("Restore Level to layer 8 in Project Settings / Tags and Layers.");

            Folder("Assets", "PharmacySettings");
            Folder("Assets", "Resources");
            Folder("Assets/Resources", "PharmacyShaders");

            // Same renderer initialization sequence as the URP 17.3 asset menu:
            // load package post-processing data, create the renderer, then hydrate resources.
            string package = UniversalRenderPipelineAsset.packagePath;
            var post = AssetDatabase.LoadAssetAtPath<PostProcessData>(package + "/Runtime/Data/PostProcessData.asset");
            if (!post) throw new InvalidOperationException("URP post-processing data is missing. Restore URP 17.3.0.");
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (!renderer)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.postProcessData = post;
                Create(renderer, RendererPath);
            }
            renderer.postProcessData = post;
            renderer.renderingMode = RenderingMode.Forward;
            ResourceReloader.ReloadAllNullIn(renderer, package);
            EditorUtility.SetDirty(renderer);

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (!pipeline)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                Create(pipeline, PipelinePath);
            }
            pipeline.supportsHDR = true;
            pipeline.msaaSampleCount = 2;
            pipeline.maxAdditionalLightsCount = 8;
            pipeline.additionalLightsShadowmapResolution = 2048;
            pipeline.shadowDistance = 30f;

            // These values are Inspector fields with internal C# setters in URP 17.3.
            using (var settings = new SerializedObject(pipeline))
            {
                var renderers = Field(settings, "m_RendererDataList");
                if (renderers.arraySize == 0) renderers.arraySize = 1;
                renderers.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
                Field(settings, "m_DefaultRendererIndex").intValue = 0;
                Field(settings, "m_AdditionalLightsRenderingMode").intValue = (int)LightRenderingMode.PerPixel;
                Field(settings, "m_AdditionalLightShadowsSupported").boolValue = true;
                Field(settings, "m_AnyShadowsSupported").boolValue = true;
                Field(settings, "m_SoftShadowsSupported").boolValue = true;
                Field(settings, "m_ReflectionProbeBoxProjection").boolValue = true;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(pipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            QualitySettings.realtimeReflectionProbes = true;

            // All scene geometry is created at runtime. Keep material variants explicitly
            // referenced in player builds without including every possible URP/Lit variant.
            KeepMaterial("PlainLit", "Lit", false, false);
            KeepMaterial("GlowLit", "Lit", true, false);
            KeepMaterial("StoneLit", "Lit", false, true);
            KeepMaterial("GlowStoneLit", "Lit", true, true);
            KeepMaterial("Flat", "Unlit", false, false);

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            if (GraphicsSettings.defaultRenderPipeline != pipeline || QualitySettings.renderPipeline != pipeline ||
                !pipeline.supportsAdditionalLightShadows || !pipeline.supportsSoftShadows ||
                pipeline.maxAdditionalLightsCount < 6 || !pipeline.reflectionProbeBoxProjection ||
                pipeline.additionalLightsRenderingMode != LightRenderingMode.PerPixel)
                throw new InvalidOperationException("URP configuration did not persist. Run " + PrepareMenu + ".");
        }

        static void Folder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name) &&
                string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, name)))
                throw new IOException("Could not create " + parent + "/" + name);
        }

        static void Create(UnityEngine.Object asset, string path)
        {
            if (File.Exists(path)) throw new IOException("Refusing to overwrite an incompatible asset at " + path);
            AssetDatabase.CreateAsset(asset, path);
        }

        static SerializedProperty Field(SerializedObject settings, string key)
        {
            return settings.FindProperty(key) ??
                throw new InvalidOperationException("Missing URP setting " + key + ". Use Unity 6.3 with URP 17.3.");
        }

        static void KeepMaterial(string name, string shaderName, bool emission, bool surfaceMaps)
        {
            string path = ShaderDir + "/" + name + ".mat";
            var shader = Shader.Find("Universal Render Pipeline/" + shaderName);
            if (!shader) throw new InvalidOperationException("Missing URP shader: " + shaderName);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(shader) { name = name };
                Create(material, path);
            }
            material.shader = shader;
            if (emission)
            {
                material.SetColor("_EmissionColor", Color.white);
                material.EnableKeyword("_EMISSION");
            }
            if (surfaceMaps)
            {
                var relief = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Corridor/StoneRelief.png");
                var finish = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Corridor/StoneFinish.png");
                if (!relief || !finish) throw new InvalidOperationException("Missing pharmacy surface textures.");
                material.SetTexture("_BumpMap", relief);
                material.SetTexture("_MetallicGlossMap", finish);
                material.EnableKeyword("_NORMALMAP");
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            EditorUtility.SetDirty(material);
        }

        [MenuItem("Last Shutter/Build Windows Prototype")]
        public static void BuildWindows()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new BuildFailedException("Exit Play Mode before building the Windows player.");
            const BuildTarget target = BuildTarget.StandaloneWindows64;
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new BuildFailedException("Windows Build Support is not installed for this editor.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Configure();
            Directory.CreateDirectory("Builds/Windows");
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Executable,
                target = target,
                options = BuildOptions.None
            });
            if (result == null || result.summary.result != BuildResult.Succeeded || !File.Exists(Executable))
                throw new BuildFailedException("Windows player build failed; see the preceding Unity build log.");
            Debug.Log("Last Shutter: built " + Path.GetFullPath(Executable));
        }
    }
}
