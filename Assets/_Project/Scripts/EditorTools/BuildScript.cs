using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.WebGL;
using UnityEngine;

namespace FruitFactory.Editor
{
    /// <summary>
    /// Tools → Build WebGL (Dev / Release): сборка в Builds/, размер сжатого билда в лог,
    /// проверка index.html и имён файлов, zip для загрузки в консоль Яндекс Игр.
    /// </summary>
    public static class BuildScript
    {
        private const string BuildsFolder = "Builds";
        private const long BudgetBytes = 12L * 1024 * 1024;

        // Имена файлов без пробелов и кириллицы: Яндекс Игры и CDN требуют латиницу.
        private static readonly Regex SafeFileName = new Regex("^[A-Za-z0-9._-]+$");

        [MenuItem("Tools/Build WebGL (Dev)")]
        public static void BuildDev() => Build(false);

        [MenuItem("Tools/Build WebGL (Release)")]
        public static void BuildRelease() => Build(true);

        private static void Build(bool release)
        {
            var config = release ? "Release" : "Dev";
            var outputPath = Path.Combine(BuildsFolder, "WebGL-" + config);
            var zipPath = Path.Combine(BuildsFolder, $"FruitFactory-{config}-{PlayerSettings.bundleVersion}.zip");

            var scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes);
            if (scenes.Length == 0)
            {
                Debug.LogError("[BuildScript] В Build Settings нет включённых сцен.");
                return;
            }

            if (Directory.Exists(outputPath))
                Directory.Delete(outputPath, true);

            var savedOptimization = UserBuildSettings.codeOptimization;
            var savedExceptions = PlayerSettings.WebGL.exceptionSupport;
            BuildReport report;
            try
            {
                UserBuildSettings.codeOptimization = release ? WasmCodeOptimization.DiskSizeLTO : WasmCodeOptimization.BuildTimes;
                PlayerSettings.WebGL.exceptionSupport = release
                    ? WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly
                    : WebGLExceptionSupport.FullWithStacktrace;

                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = outputPath,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None,
                });
            }
            finally
            {
                // Настройки проекта не меняются от того, какой билд собирали последним.
                UserBuildSettings.codeOptimization = savedOptimization;
                PlayerSettings.WebGL.exceptionSupport = savedExceptions;
            }

            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[BuildScript] {config}: сборка не удалась ({report.summary.result}, ошибок: {report.summary.totalErrors}).");
                return;
            }

            if (!Validate(outputPath))
                return;

            var buildBytes = FolderSize(outputPath);
            if (File.Exists(zipPath))
                File.Delete(zipPath);
            ZipFile.CreateFromDirectory(outputPath, zipPath, System.IO.Compression.CompressionLevel.Optimal, false);
            var zipBytes = new FileInfo(zipPath).Length;

            var message = $"[BuildScript] {config}: сжатый билд {ToMb(buildBytes)} МБ (бюджет {ToMb(BudgetBytes)}), " +
                          $"zip {ToMb(zipBytes)} МБ → {Path.GetFullPath(zipPath)}, время {report.summary.totalTime:mm\\:ss}.";
            if (buildBytes > BudgetBytes)
                Debug.LogWarning(message + " Бюджет превышен.");
            else
                Debug.Log(message);
        }

        private static bool Validate(string outputPath)
        {
            var ok = true;
            if (!File.Exists(Path.Combine(outputPath, "index.html")))
            {
                Debug.LogError("[BuildScript] В корне билда нет index.html.");
                ok = false;
            }

            foreach (var file in Directory.GetFiles(outputPath, "*", SearchOption.AllDirectories))
            {
                if (!SafeFileName.IsMatch(Path.GetFileName(file)))
                {
                    Debug.LogError($"[BuildScript] Недопустимое имя файла (пробелы или не латиница): {file}");
                    ok = false;
                }
            }

            return ok;
        }

        private static long FolderSize(string path)
        {
            long total = 0;
            foreach (var file in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
                total += new FileInfo(file).Length;
            return total;
        }

        private static string ToMb(long bytes) => (bytes / (1024f * 1024f)).ToString("0.00");
    }
}
