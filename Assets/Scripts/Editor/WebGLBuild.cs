using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ReactUI.Editor
{
    /// <summary>
    /// Builds the Unity project for WebGL into the React app's public folder so Vite can serve it.
    ///
    /// Output directory (relative to project root):
    ///   react-ui/public/unity-build/
    ///
    /// This can be executed from the Unity menu or via CLI:
    ///   Unity -batchmode -quit -projectPath <path> -executeMethod ReactUI.Editor.WebGLBuild.BuildForReactOverlay
    /// </summary>
    public static class WebGLBuild
    {
        private const string OutputRelativePath = "react-ui/public/unity-build";
        private const string FallbackScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("React-UI/Build WebGL (React Overlay)")]
        public static void BuildForReactOverlayMenu()
        {
            BuildForReactOverlay();
        }

        /// <summary>
        /// CLI-friendly build entrypoint.
        /// </summary>
        public static void BuildForReactOverlay()
        {
            try
            {
                string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                string outputPath = Path.GetFullPath(Path.Combine(projectRoot, OutputRelativePath));

                Debug.Log($"[WebGLBuild] Project root: {projectRoot}");
                Debug.Log($"[WebGLBuild] Building WebGL output to: {outputPath}");

                Directory.CreateDirectory(outputPath);

                SwitchActiveBuildTargetToWebGL();
                ConfigureWebGLPlayerSettingsForVite();

                string[] scenes = GetScenesToBuild();
                Debug.Log($"[WebGLBuild] Scenes: {string.Join(", ", scenes)}");

                BuildPlayerOptions options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = outputPath,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None,
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;

                if (summary.result != BuildResult.Succeeded)
                {
                    Debug.LogError(
                        $"[WebGLBuild] Build failed. Result={summary.result}, Errors={summary.totalErrors}, Warnings={summary.totalWarnings}"
                    );
                    ExitWithCode(1);
                    return;
                }

                Debug.Log(
                    $"[WebGLBuild] Build succeeded. Output={outputPath}, Size={summary.totalSize} bytes, Warnings={summary.totalWarnings}"
                );

                ExitWithCode(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                ExitWithCode(1);
            }
        }

        private static void SwitchActiveBuildTargetToWebGL()
        {
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.WebGL) return;

            Debug.Log("[WebGLBuild] Switching active build target to WebGL…");

            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(
                BuildTargetGroup.WebGL,
                BuildTarget.WebGL
            );

            if (!switched)
            {
                throw new InvalidOperationException("[WebGLBuild] Failed to switch active build target to WebGL.");
            }
        }

        private static void ConfigureWebGLPlayerSettingsForVite()
        {
            // For local development, disable compression so Vite can serve the build without
            // special Content-Encoding headers for .br/.gz artifacts.
            //
            // For production hosting, you can re-enable Brotli and configure your server/CDN accordingly.
            if (PlayerSettings.WebGL.compressionFormat != WebGLCompressionFormat.Disabled)
            {
                Debug.Log("[WebGLBuild] Setting WebGL compression format: Disabled (dev-friendly)");
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            }

            // Don't ship the JS decompression fallback when compression is disabled.
            if (PlayerSettings.WebGL.decompressionFallback)
            {
                Debug.Log("[WebGLBuild] Disabling WebGL decompression fallback");
                PlayerSettings.WebGL.decompressionFallback = false;
            }
        }

        private static string[] GetScenesToBuild()
        {
            string[] enabledScenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .Where(p => string.IsNullOrWhiteSpace(p) == false)
                .ToArray();

            if (enabledScenes.Length > 0) return enabledScenes;

            if (File.Exists(FallbackScenePath))
            {
                Debug.LogWarning(
                    $"[WebGLBuild] No enabled scenes found in Build Settings. Falling back to: {FallbackScenePath}"
                );
                return new[] { FallbackScenePath };
            }

            throw new FileNotFoundException(
                "[WebGLBuild] No enabled scenes in Build Settings and fallback scene was not found.",
                FallbackScenePath
            );
        }

        private static void ExitWithCode(int exitCode)
        {
            // In batchmode builds, this controls the Unity process exit code.
            // In editor usage, it will request the editor to close; so only call it when running in batchmode.
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }
    }
}

