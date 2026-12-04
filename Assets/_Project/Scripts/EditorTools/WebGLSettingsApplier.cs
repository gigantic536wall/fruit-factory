using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEditor.WebGL;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FruitFactory.Editor
{
    /// <summary>
    /// Tools → Apply WebGL Settings: применяет настройки WebGL, URP и встроенных модулей из раздела 15 плана.
    /// Повторный запуск безопасен: существующие ассеты обновляются, а не создаются заново.
    /// </summary>
    internal static class WebGLSettingsApplier
    {
        private const string SettingsFolder = "Assets/_Project/Settings";
        private const string RendererPath = SettingsFolder + "/Renderer2D.asset";
        private const string HighPath = SettingsFolder + "/URP-High.asset";
        private const string LowPath = SettingsFolder + "/URP-Low.asset";

        private const int MaximumMemoryMb = 256;
        private const float LowRenderScale = 0.85f;

        // Встроенные модули и пакеты, которые не нужны игре (раздел 15).
        private static readonly string[] PackagesToRemove =
        {
            "com.unity.ai.navigation",
            "com.unity.modules.ai",
            "com.unity.modules.cloth",
            "com.unity.modules.physics",
            "com.unity.modules.physics2d",
            "com.unity.modules.terrain",
            "com.unity.modules.terrainphysics",
            "com.unity.modules.unityanalytics",
            "com.unity.modules.vehicles",
            "com.unity.modules.video",
            "com.unity.modules.xr",
        };

        private static AddAndRemoveRequest _packagesRequest;

        [MenuItem("Tools/Apply WebGL Settings")]
        public static void Apply()
        {
            ApplyPlayerSettings();
            ApplyRenderPipeline();
            AssetDatabase.SaveAssets();
            Debug.Log("[WebGLSettingsApplier] Настройки WebGL и URP применены.");
            RemoveUnusedPackages();
        }

        private static void ApplyPlayerSettings()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            // Имена файлов по хешу содержимого: новая сборка не берётся из кэша браузера (IndexedDB, HTTP).
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.maximumMemorySize = MaximumMemoryMb;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.runInBackground = false;

            // Логотип заставки Unity — 2,7 МБ в данных; у Яндекса свой экран загрузки.
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;

            // WebGL 2.0 без WebGPU.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });

            // Шаблон плагина грузит /sdk.js Яндекса (D16); без плагина остаётся шаблон Unity.
            if (System.IO.Directory.Exists("Assets/WebGLTemplates/YandexGames"))
                PlayerSettings.WebGL.template = "PROJECT:YandexGames";

            // Релизное значение; BuildScript переключает Dev-сборки на BuildTimes.
            UserBuildSettings.codeOptimization = WasmCodeOptimization.DiskSizeLTO;
        }

        private static void ApplyRenderPipeline()
        {
            EnsureFolder(SettingsFolder);
            var renderer = LoadOrCreateRenderer();
            var high = LoadOrCreatePipeline(HighPath, renderer);
            var low = LoadOrCreatePipeline(LowPath, renderer);

            ConfigurePipeline(high, 1f);
            ConfigurePipeline(low, LowRenderScale);

            GraphicsSettings.defaultRenderPipeline = high;
            AssignQualityLevels(high, low);
        }

        private static Renderer2DData LoadOrCreateRenderer()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }

            // Sprite-Unlit по умолчанию: 2D-освещение не используем.
            var so = new SerializedObject(renderer);
            var materialType = so.FindProperty("m_DefaultMaterialType");
            var unlitIndex = materialType != null ? System.Array.IndexOf(materialType.enumNames, "Unlit") : -1;
            if (unlitIndex >= 0)
                materialType.enumValueIndex = unlitIndex;
            else
                Debug.LogError("[WebGLSettingsApplier] У Renderer2DData не найден m_DefaultMaterialType = Unlit.");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(renderer);
            return renderer;
        }

        private static UniversalRenderPipelineAsset LoadOrCreatePipeline(string path, Renderer2DData renderer)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (asset != null)
                return asset;

            asset = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void ConfigurePipeline(UniversalRenderPipelineAsset asset, float renderScale)
        {
            asset.supportsHDR = false;
            asset.msaaSampleCount = 1;
            asset.renderScale = renderScale;
            EditorUtility.SetDirty(asset);
        }

        private static void AssignQualityLevels(RenderPipelineAsset high, RenderPipelineAsset low)
        {
            var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels = quality.FindProperty("m_QualitySettings");
            for (var i = 0; i < levels.arraySize; i++)
            {
                var level = levels.GetArrayElementAtIndex(i);
                var name = level.FindPropertyRelative("name").stringValue;
                var pipeline = name == "PC" ? high : name == "Mobile" ? low : null;
                if (pipeline == null)
                {
                    Debug.LogWarning($"[WebGLSettingsApplier] Уровень качества «{name}» пропущен: ожидаются Mobile и PC.");
                    continue;
                }

                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = pipeline;
            }

            quality.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void RemoveUnusedPackages()
        {
            if (_packagesRequest != null && !_packagesRequest.IsCompleted)
            {
                Debug.LogWarning("[WebGLSettingsApplier] Удаление модулей уже идёт.");
                return;
            }

            var installed = new HashSet<string>();
            foreach (var package in UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages())
            {
                if (package.isDirectDependency)
                    installed.Add(package.name);
            }

            var toRemove = new List<string>();
            foreach (var name in PackagesToRemove)
            {
                if (installed.Contains(name))
                    toRemove.Add(name);
            }

            if (toRemove.Count == 0)
            {
                Debug.Log("[WebGLSettingsApplier] Лишних модулей в manifest.json нет.");
                return;
            }

            _packagesRequest = Client.AddAndRemove(null, toRemove.ToArray());
            EditorApplication.update += PollPackagesRequest;
        }

        private static void PollPackagesRequest()
        {
            if (!_packagesRequest.IsCompleted)
                return;

            EditorApplication.update -= PollPackagesRequest;
            if (_packagesRequest.Status == StatusCode.Success)
                Debug.Log("[WebGLSettingsApplier] Лишние модули удалены из manifest.json. Physics и Physics 2D остаются зависимостями uGUI.");
            else
                Debug.LogError($"[WebGLSettingsApplier] Не удалось удалить модули: {_packagesRequest.Error?.message}");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            var slash = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
