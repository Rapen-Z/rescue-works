using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RescueWorks.Editor
{
    /// <summary>One-shot project configuration: layers, player/WebGL settings, time, URP, scene.</summary>
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/RescueWorks/Scenes/Main.unity";
        public const string PostProcessPath = "Assets/RescueWorks/Settings/PostProcess.asset";

        [MenuItem("Rescue Works/0. Project Setup")]
        public static void Run()
        {
            SetupLayers();
            SetupPlayer();
            SetupTime();
            SetupRenderPipeline();
            KeepShadowOffVariants();
            EnsureScene();
            EnsureTmpResources();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] project setup complete");
        }

        /// <summary>Headless entry point: project setup followed by the art-kit import, in one Editor launch.</summary>
        public static void Bootstrap()
        {
            Run();
            ArtKitImporter.ImportAll();
            Debug.Log("[Bootstrap] project setup + art kit import finished");
        }

        public static readonly string[] GameLayers = { "Ground", "Vehicle", "Tool", "Prop" };

        private static void SetupLayers()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets.Length == 0)
            {
                Debug.LogError("[Setup] TagManager.asset could not be loaded; layers not set");
                return;
            }
            var so = new SerializedObject(assets[0]);
            // Unity 6000.3 serialises the list as "layers"; older versions used "m_Layers".
            // A missing property must be reported: with no layers every object sits on Default and
            // the cable's contact mask is empty, which silently breaks rope-over-rock physics.
            SerializedProperty layers = so.FindProperty("layers");
            if (layers == null)
            {
                layers = so.FindProperty("m_Layers");
            }
            if (layers == null || !layers.isArray)
            {
                Debug.LogError("[Setup] TagManager layer list not found; layers not set");
                return;
            }
            for (int i = 0; i < GameLayers.Length && 8 + i < layers.arraySize; i++)
            {
                SerializedProperty element = layers.GetArrayElementAtIndex(8 + i);
                if (element != null && element.propertyType == SerializedPropertyType.String)
                {
                    element.stringValue = GameLayers[i];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(assets[0]);
            AssetDatabase.SaveAssets();
            foreach (string layerName in GameLayers)
            {
                if (LayerMask.NameToLayer(layerName) < 0)
                {
                    Debug.LogError("[Setup] layer '" + layerName + "' was not saved to TagManager.asset");
                }
            }
        }

        /// <summary>
        /// Sets a static property by name through reflection. Unity renames WebGL player-settings
        /// members between minors; an unknown name is reported instead of breaking the build script.
        /// </summary>
        private static bool SetStatic(Type type, string property, object value)
        {
            PropertyInfo p = type.GetProperty(property, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (p == null || !p.CanWrite)
            {
                Debug.LogWarning("[Setup] " + type.Name + "." + property + " not found in this Unity version; left at default");
                return false;
            }
            try
            {
                p.SetValue(null, value, null);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Setup] " + type.Name + "." + property + " could not be set: " + e.Message);
                return false;
            }
        }

        /// <summary>Parses the first enum member name that exists on the property's own enum type.</summary>
        private static bool SetStaticEnum(Type type, string property, params string[] candidateNames)
        {
            PropertyInfo p = type.GetProperty(property, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (p == null || !p.CanWrite || !p.PropertyType.IsEnum)
            {
                Debug.LogWarning("[Setup] " + type.Name + "." + property + " is not an enum property in this Unity version; left at default");
                return false;
            }
            foreach (string name in candidateNames)
            {
                if (Enum.IsDefined(p.PropertyType, name))
                {
                    p.SetValue(null, Enum.Parse(p.PropertyType, name), null);
                    return true;
                }
            }
            Debug.LogWarning("[Setup] " + type.Name + "." + property + ": none of '" + string.Join("/", candidateNames)
                             + "' exist (has: " + string.Join(", ", Enum.GetNames(p.PropertyType)) + "); left at default");
            return false;
        }

        /// <summary>Writes every WebGL / splash setting the build needs and returns what was applied.</summary>
        public static List<string> ApplyWebGlSettings(bool release)
        {
            var applied = new List<string>();
            Type web = typeof(PlayerSettings.WebGL);

            PlayerSettings.companyName = "Rescue Works";
            PlayerSettings.productName = "Rescue Works";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            NamedBuildTarget target = NamedBuildTarget.WebGL;
            PlayerSettings.SetApplicationIdentifier(target, "com.rescueworks.game");
            PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.High);
            PlayerSettings.SetApiCompatibilityLevel(target, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            applied.Add("scripting=IL2CPP stripping=High api=.NET Standard 2.1");

            // CrazyGames only runs Brotli/Gzip builds; development (uncompressed) builds are rejected there.
            applied.Add(SetStaticEnum(web, "compressionFormat", release ? "Brotli" : "Gzip")
                ? "compression=" + (release ? "Brotli" : "Gzip") : "compression=(default)");
            applied.Add(SetStaticEnum(web, "exceptionSupport", "ExplicitlyThrownExceptionsOnly")
                ? "exceptions=ExplicitlyThrownExceptionsOnly" : "exceptions=(default)");
            // release builds ship without debug symbols; the dev build keeps them readable
            // (a bool in this Unity version, an enum in some others)
            string symbolsKey = SetStaticEnum(web, "debugSymbols", release ? "Off" : "External")
                ? "debugSymbols=" + (release ? "Off" : "External")
                : SetStatic(web, "debugSymbols", !release) ? "debugSymbols=" + !release : "debugSymbols=(default)";
            applied.Add(symbolsKey);
            if (SetStatic(web, "dataCaching", true)) applied.Add("dataCaching=true");
            if (SetStatic(web, "nameFilesAsHashes", true)) applied.Add("nameFilesAsHashes=true");
            if (SetStatic(web, "wasm2023", true)) applied.Add("webAssembly2023=true");
            if (SetStatic(web, "initialMemorySize", 64)) applied.Add("initialMemory=64MB");
            if (SetStatic(web, "maximumMemorySize", 768)) applied.Add("maximumMemory=768MB");
            // CrazyGames: avoid the quick-build code generation; optimise the IL2CPP output for size
            try
            {
                PlayerSettings.SetIl2CppCodeGeneration(target, Il2CppCodeGeneration.OptimizeSize);
                applied.Add("il2CppCodeGeneration=OptimizeSize");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Setup] SetIl2CppCodeGeneration failed: " + e.Message);
            }

            // splash: off for the shipped build (Unity 6 allows this on every licence), including the Unity logo
            Type splash = typeof(PlayerSettings.SplashScreen);
            if (SetStatic(splash, "show", !release)) applied.Add("splashScreen=" + (release ? "off" : "on"));
            if (SetStatic(splash, "showUnityLogo", !release)) applied.Add("unityLogo=" + (release ? "off" : "on"));

            // Our own page shell: the canvas fills the portal's iframe and there is no
            // fullscreen button (CrazyGames does not allow one). A missing template must stop
            // the build rather than fall back to Unity's default page.
            string templateDir = Path.Combine(Application.dataPath, "WebGLTemplates", WebTemplateName);
            if (!File.Exists(Path.Combine(templateDir, "index.html")))
            {
                throw new FileNotFoundException("WebGL template missing", Path.Combine(templateDir, "index.html"));
            }
            // "PROJECT:" marks a template in Assets/WebGLTemplates; "APPLICATION:" is Unity's built-in set.
            PlayerSettings.WebGL.template = "PROJECT:" + WebTemplateName;
            applied.Add("template=" + WebTemplateName);

            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets.Length > 0)
            {
                var so = new SerializedObject(assets[0]);
                // 0 = legacy Input Manager only (the game uses UnityEngine.Input + StandaloneInputModule)
                SerializedProperty handler = so.FindProperty("activeInputHandler");
                if (handler != null)
                {
                    handler.intValue = 0;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return applied;
        }

        public static void SetupPlayer()
        {
            foreach (string line in ApplyWebGlSettings(true))
            {
                Debug.Log("[Setup] WebGL: " + line);
            }
        }

        private static void SetupTime()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset");
            if (assets.Length == 0)
            {
                return;
            }
            var so = new SerializedObject(assets[0]);
            SerializedProperty fixedStep = so.FindProperty("m_FixedTimestep");
            SerializedProperty maxStep = so.FindProperty("m_MaximumAllowedTimestep");
            if (fixedStep != null)
            {
                fixedStep.floatValue = 0.02f;
            }
            if (maxStep != null)
            {
                maxStep.floatValue = 0.1f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupRenderPipeline()
        {
            var urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null)
            {
                Debug.LogWarning("[Setup] No URP asset active; rendering settings left as found");
                return;
            }
            urp.shadowDistance = 70f;
            urp.mainLightShadowmapResolution = 2048;
            urp.msaaSampleCount = 4;
            urp.supportsHDR = true;
            urp.supportsCameraDepthTexture = true;
            urp.supportsCameraOpaqueTexture = false;
            EditorUtility.SetDirty(urp);

            // CrazyGames common issues: URP on Mac renders black/flickering meshes unless Depth Priming is disabled
            SerializedObject pipeline = new SerializedObject(urp);
            SerializedProperty renderers = pipeline.FindProperty("m_RendererDataList");
            int disabled = 0, checkedCount = 0;
            if (renderers != null && renderers.isArray)
            {
                for (int i = 0; i < renderers.arraySize; i++)
                {
                    UnityEngine.Object data = renderers.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (data == null)
                    {
                        continue;
                    }
                    var rso = new SerializedObject(data);
                    SerializedProperty priming = rso.FindProperty("m_DepthPrimingMode");
                    checkedCount++;
                    if (priming != null && priming.intValue != 0)
                    {
                        priming.intValue = 0; // DepthPrimingMode.Disabled
                        rso.ApplyModifiedPropertiesWithoutUndo();
                        disabled++;
                    }
                }
            }
            EditorUtility.SetDirty(urp);
            Debug.Log("[Setup] URP: depth priming checked on " + checkedCount + " renderer data asset(s), disabled on " + disabled);
        }

        public const string WebTemplateName = "RescueWorks";

        /// <summary>
        /// Makes every renderer data asset in the project keep URP's shadows-off shader variants.
        /// The build reads the flags while it strips variants, so this has to run before
        /// BuildPlayer; the player repeats it at startup for the keyword decision.
        /// Returns how many assets keep them (0 means the Web build will render empty).
        /// </summary>
        public static int KeepShadowOffVariants()
        {
            var renderers = new List<ScriptableRendererData>();
            foreach (string guid in AssetDatabase.FindAssets("t:ScriptableRendererData"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path) is ScriptableRendererData data)
                {
                    renderers.Add(data);
                }
            }
            int kept = ShadowOffVariants.KeepAll(renderers);
            Debug.Log("[Setup] shadows-off variants kept on " + kept + " of " + renderers.Count + " renderer data asset(s)");
            return kept;
        }

        public const string GraphicsSettingsPath = "ProjectSettings/GraphicsSettings.asset";

        /// <summary>Unity's fog-variant stripping mode "manual": only the variants the keep flags name survive a build.</summary>
        public const int FogStrippingManual = 2;

        private static UnityEngine.Object GraphicsSettingsObject()
        {
            foreach (UnityEngine.Object loaded in AssetDatabase.LoadAllAssetsAtPath(GraphicsSettingsPath))
            {
                if (loaded is GraphicsSettings)
                {
                    return loaded;
                }
            }
            throw new Exception("Graphics settings not found at " + GraphicsSettingsPath);
        }

        /// <summary>
        /// The fog-variant policy as Unity stores it: stripping mode (0 automatic, 1 custom, 2 manual),
        /// then the keep flags for linear, exponential and exponential-squared fog (0 or 1).
        /// </summary>
        public static int[] FogVariantPolicy()
        {
            var settings = new SerializedObject(GraphicsSettingsObject());
            return new[]
            {
                settings.FindProperty("m_FogStripping").intValue,
                FlagValue(settings.FindProperty("m_FogKeepLinear")),
                FlagValue(settings.FindProperty("m_FogKeepExp")),
                FlagValue(settings.FindProperty("m_FogKeepExp2")),
            };
        }

        private static int FlagValue(SerializedProperty property)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.Boolean:
                    return property.boolValue ? 1 : 0;
                case SerializedPropertyType.Float:
                    return property.floatValue > 0.5f ? 1 : 0;
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.Enum:
                    return property.intValue != 0 ? 1 : 0;
                default:
                    throw new Exception(property.propertyPath + " is a " + property.propertyType + ", expected a flag");
            }
        }

        private static void SetFlag(SerializedProperty property, int value)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.Boolean:
                    property.boolValue = value != 0;
                    break;
                case SerializedPropertyType.Float:
                    property.floatValue = value;
                    break;
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.Enum:
                    property.intValue = value;
                    break;
                default:
                    throw new Exception(property.propertyPath + " is a " + property.propertyType + ", expected a flag");
            }
        }

        /// <summary>
        /// Makes player builds keep the linear-fog shader variants. The level switches its fog on at
        /// runtime (LevelBuilder.ApplyEnvironment) and no scene in the build has fog, so with Unity's
        /// default "automatic" fog stripping the build drops the FOG_LINEAR variants and renders without
        /// any fog (D-RENDER-2: in the browser the far cliff read exactly like an Editor render with the
        /// fog switched off). The exponential modes are not kept; the game only uses linear fog.
        /// </summary>
        public static void KeepLinearFogVariants()
        {
            var settings = new SerializedObject(GraphicsSettingsObject());
            settings.FindProperty("m_FogStripping").intValue = FogStrippingManual;
            SetFlag(settings.FindProperty("m_FogKeepLinear"), 1);
            SetFlag(settings.FindProperty("m_FogKeepExp"), 0);
            SetFlag(settings.FindProperty("m_FogKeepExp2"), 0);
            settings.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Setup] fog variants: stripping manual, linear kept, exponential and exp2 dropped ("
                      + string.Join("/", FogVariantPolicy()) + ")");
        }

        public static void EnsureScene()
        {
            ArtKitImporter.EnsureFolder("Assets/RescueWorks/Scenes");
            ArtKitImporter.EnsureFolder("Assets/RescueWorks/Settings");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var game = new GameObject("RescueWorks");
            game.AddComponent<GameBootstrap>();
            VolumeProfile profile = EnsurePostProcessProfile();
            var volumeGo = new GameObject("PostProcess", typeof(Volume));
            Volume volume = volumeGo.GetComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[Setup] scene saved: " + ScenePath);
        }

        private static VolumeProfile EnsurePostProcessProfile()
        {
            ArtKitImporter.EnsureFolder("Assets/RescueWorks/Settings");
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProcessPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, PostProcessPath);
            }
            try
            {
                Configure<Tonemapping>(profile, "Tonemapping", t =>
                {
                    t.mode.value = TonemappingMode.Neutral;
                    t.mode.overrideState = true;
                });
                Configure<ColorAdjustments>(profile, "ColorAdjustments", c =>
                {
                    c.postExposure.value = 0.12f;
                    c.postExposure.overrideState = true;
                    c.saturation.value = 8f;
                    c.saturation.overrideState = true;
                    c.contrast.value = 6f;
                    c.contrast.overrideState = true;
                });
                Configure<Vignette>(profile, "Vignette", v =>
                {
                    v.intensity.value = 0.26f;
                    v.intensity.overrideState = true;
                    v.smoothness.value = 0.5f;
                    v.smoothness.overrideState = true;
                });
                Configure<Bloom>(profile, "Bloom", b =>
                {
                    b.intensity.value = 0.18f;
                    b.intensity.overrideState = true;
                    b.threshold.value = 1.1f;
                    b.threshold.overrideState = true;
                    b.scatter.value = 0.55f;
                    b.scatter.overrideState = true;
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Setup] Post-processing profile partly skipped: " + e.Message);
            }
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void Configure<T>(VolumeProfile profile, string name, Action<T> apply) where T : VolumeComponent
        {
            T comp;
            if (!profile.TryGet(out comp) || comp == null)
            {
                comp = profile.Add<T>();
                comp.name = name;
                AssetDatabase.AddObjectToAsset(comp, profile); // persist as a sub-asset of the profile
            }
            apply(comp);
            EditorUtility.SetDirty(comp);
        }

        /// <summary>
        /// TextMeshPro needs its "Essential Resources" (TMP Settings, the default SDF font, the TMP
        /// shaders) inside Assets/ or text renders nothing. uGUI 2.x ships them as a unitypackage
        /// inside com.unity.ugui. In an interactive Editor this imports it; in batch mode
        /// AssetDatabase.ImportPackage does not land on disk, so the headless pipeline unpacks the
        /// package beforehand with tools/import_unitypackage.py.
        /// </summary>
        public static void EnsureTmpResources()
        {
            const string marker = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
            if (File.Exists(marker))
            {
                return;
            }
            string cache = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "PackageCache"));
            string packagePath = null;
            try
            {
                if (Directory.Exists(cache))
                {
                    foreach (string dir in Directory.GetDirectories(cache, "com.unity.ugui@*"))
                    {
                        string candidate = Path.Combine(dir, "Package Resources", "TMP Essential Resources.unitypackage");
                        if (File.Exists(candidate))
                        {
                            packagePath = candidate;
                            break;
                        }
                    }
                }
            }
            catch (IOException e)
            {
                Debug.LogWarning("[Setup] TMP package lookup failed: " + e.Message);
            }
            if (packagePath == null)
            {
                Debug.LogError("[Setup] TMP Essential Resources.unitypackage not found; UI text will not render");
                return;
            }
            if (Application.isBatchMode)
            {
                Debug.LogError("[Setup] TMP essential resources missing; run: python3 -I tools/import_unitypackage.py \"" + packagePath + "\" <project>");
                return;
            }
            AssetDatabase.ImportPackage(packagePath, false);
            Debug.Log("[Setup] TMP essential resources imported from " + packagePath + " (settings present: " + File.Exists(marker) + ")");
        }
    }

    /// <summary>Build entry points usable from the menu and from `unity run -executeMethod`.</summary>
    public static class BuildCommands
    {
        public static string ReleaseRoot
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "release")); }
        }

        public static string EvidenceRoot
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "evidence", "logs")); }
        }

        [MenuItem("Rescue Works/Build/WebGL (dev, Development + gzip)")]
        public static void BuildWebDev()
        {
            BuildWeb(false);
        }

        [MenuItem("Rescue Works/Build/WebGL (release, Brotli)")]
        public static void BuildWebRelease()
        {
            BuildWeb(true);
        }

        public static void BuildWeb(bool release)
        {
            string label = release ? "web" : "web-dev";
            string outDir = Path.Combine(ReleaseRoot, label);
            if (Directory.Exists(outDir))
            {
                Directory.Delete(outDir, true);
            }
            Directory.CreateDirectory(outDir);
            Directory.CreateDirectory(EvidenceRoot);

            List<string> settings = ProjectSetup.ApplyWebGlSettings(release);

            // The scene must be named explicitly: in batch mode the Editor starts on an untitled empty
            // scene and a null/empty scene list makes BuildPlayer try to build that one ("Cannot build
            // untitled scene").
            if (!File.Exists(ProjectSetup.ScenePath))
            {
                throw new Exception("Scene missing: " + ProjectSetup.ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ProjectSetup.ScenePath, true) };

            // decides which URP shader variants are stripped for this build
            int keptRenderers = ProjectSetup.KeepShadowOffVariants();
            settings.Add("shadowsOffVariantsKeptOn=" + keptRenderers + " renderers");

            // the level's fog is switched on at runtime: keep its shader variants in the build
            ProjectSetup.KeepLinearFogVariants();
            int[] fog = ProjectSetup.FogVariantPolicy();
            settings.Add("fogVariants=stripping " + fog[0] + " (2 = manual), keep linear " + fog[1] + " exp " + fog[2] + " exp2 " + fog[3]);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = release ? BuildOptions.None : BuildOptions.Development
            };
            DateTime started = DateTime.UtcNow;
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            long bundleBytes = 0;
            int fileCount = 0;
            var files = new List<string>();
            foreach (var f in Directory.GetFiles(outDir, "*", SearchOption.AllDirectories))
            {
                bundleBytes += new FileInfo(f).Length;
                fileCount++;
                files.Add(f.Substring(outDir.Length + 1) + " " + new FileInfo(f).Length);
            }
            var result = new BuildResultJson
            {
                target = "WebGL",
                configuration = label,
                compression = release ? "brotli" : "gzip",
                result = s.result.ToString(),
                errors = s.totalErrors,
                warnings = s.totalWarnings,
                seconds = (float)(DateTime.UtcNow - started).TotalSeconds,
                buildSeconds = (float)s.totalTime.TotalSeconds,
                // BuildSummary.totalSize counts only the entry page here (4,927 B for a 10.7 MB
                // bundle): the size that matters is what is on disk, measured above.
                unitySummarySizeBytes = s.totalSize,
                outputBytes = bundleBytes,
                fileCount = fileCount,
                outputDir = outDir,
                files = files.ToArray(),
                settings = settings.ToArray(),
                unityVersion = Application.unityVersion,
                productVersion = Application.version
            };
            string json = JsonUtility.ToJson(result, true);
            File.WriteAllText(Path.Combine(EvidenceRoot, "build_" + label + "_" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json"), json);
            Debug.Log("[Build] WebGL " + label + " result=" + s.result + " errors=" + s.totalErrors + " warnings=" + s.totalWarnings
                      + " size=" + (bundleBytes / 1024) + " KB files=" + fileCount + " -> " + outDir);
            if (s.result != BuildResult.Succeeded)
            {
                throw new Exception("WebGL build failed: " + s.result);
            }
        }

        [Serializable]
        public sealed class BuildResultJson
        {
            public string unityVersion;
            public string productVersion;
            public string target;
            public string configuration;
            public string compression;
            public string result;
            public int errors;
            public int warnings;
            public float seconds;
            public float buildSeconds;
            public ulong unitySummarySizeBytes;
            public long outputBytes;
            public int fileCount;
            public string outputDir;
            public string[] files;
            public string[] settings;
        }
    }
}
