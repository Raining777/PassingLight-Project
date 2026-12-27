using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PassingLight.Editor
{
    public static class PreviewBuild
    {
        const string OutFolder = "Builds/JourneyPreview";
        const string WebGLOutFolder = "Builds/JourneyWebGL";

        [MenuItem("Passing Light/Build/Full Journey (Windows)")]
        public static void RunFromMenu()
        {
            Build();
        }

        [MenuItem("Passing Light/Build/Full Journey (WebGL)")]
        public static void RunWebGLFromMenu()
        {
            BuildWebGL();
        }

        public static void RunBatch()
        {
            BuildResult result = Build();
            if (result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }

        public static void RunWebGLBatch()
        {
            BuildResult result = BuildWebGL();
            if (result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }

        static BuildResult BuildWebGL()
        {
            // Force WebGL packaging settings in-process (batch mode does not always
            // pick up ProjectSettings.asset edits).
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.debugSymbols = false;
            // Keep all scene-referenced scripts in the player.
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.WebGL, ManagedStrippingLevel.Disabled);
            PlayerSettings.stripEngineCode = false;

            string[] scenes =
            {
                "Assets/Scenes/MainMenu.unity",
                "Assets/Scenes/Level01.unity",
                "Assets/Scenes/Level02.unity",
                "Assets/Scenes/Level03.unity",
            };

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = WebGLOutFolder,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("PREVIEWBUILD_WEBGL: result=" + report.summary.result +
                      " size=" + (report.summary.totalSize / (1024 * 1024)) + " MB" +
                      " output=" + report.summary.outputPath);
            if (report.summary.result == BuildResult.Succeeded)
            {
                var credits = Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs"));
                foreach (var file in new[] { "Scene-Replacements.md", "Chapter-Art-Credits.md", "Story-Art-Credits.md" })
                    File.Copy(Path.Combine(credits, file), Path.Combine(WebGLOutFolder, file), true);
                Debug.Log("PREVIEWBUILD_WEBGL_DONE");
            }
            return report.summary.result;
        }

        public static void RunDirectLevelBatch()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Level01.unity" },
                locationPathName = "Builds/Level01Direct/Passing Light.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("PREVIEWBUILD: direct-level result=" + report.summary.result);
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        static BuildResult Build()
        {
            string[] scenes =
            {
                "Assets/Scenes/MainMenu.unity",
                "Assets/Scenes/Level01.unity",
                "Assets/Scenes/Level02.unity",
                "Assets/Scenes/Level03.unity",
            };

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutFolder + "/Passing Light.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("PREVIEWBUILD: result=" + report.summary.result +
                      " size=" + (report.summary.totalSize / (1024 * 1024)) + " MB" +
                      " output=" + report.summary.outputPath);
            if (report.summary.result == BuildResult.Succeeded)
            {
                var credits = Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs"));
                foreach (var file in new[] { "Scene-Replacements.md", "Chapter-Art-Credits.md", "Story-Art-Credits.md" })
                    File.Copy(Path.Combine(credits, file), Path.Combine(OutFolder, file), true);
                Debug.Log("PREVIEWBUILD_DONE");
            }
            return report.summary.result;
        }
    }
}
