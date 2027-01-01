using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// Builds the game into a folder of its own for every version, next to the Assets folder: Builds/v0.11 and so on.
    /// The number is Project Settings > Player > Version. Raise it first, or the last build gets replaced.
    /// </summary>
    public static class WindowsBuild
    {
        private static string OutputPath => $"Builds/v{PlayerSettings.bundleVersion}/Billiards.exe";

        [MenuItem("Billiards/Build for Windows")]
        public static void Build()
        {
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;

            BuildReport report = BuildPipeline.BuildPlayer(
                new[] { SceneBuilder.ScenePath }, OutputPath, BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Build {report.summary.result} with {report.summary.totalErrors} errors, see the Console.");

            Debug.Log($"Built {OutputPath}, {report.summary.totalSize / (1024 * 1024)} MB.");
        }
    }
}
