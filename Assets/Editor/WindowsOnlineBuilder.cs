using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TopDownGame.EditorTools
{
    /// <summary>Exports the Windows client used with the Android LAN development build.</summary>
    public static class WindowsOnlineBuilder
    {
        [MenuItem("Top Down Game/Windows/Build Online LAN Client")]
        public static void BuildLan()
        {
            TopDownProjectValidator.ValidateProjectAutomated();
            string configuredFolder = Environment.GetEnvironmentVariable("TOPDOWN_WINDOWS_ONLINE_OUTPUT");
            string folder = string.IsNullOrWhiteSpace(configuredFolder) ? "Builds/Windows-Online-LAN" : configuredFolder;
            Directory.CreateDirectory(folder);
            string playerPath = Path.Combine(folder, "VeThanRung.exe");
            InsecureHttpOption previousHttp = PlayerSettings.insecureHttpOption;
            try
            {
                PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
                BuildSummary summary = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                    locationPathName = playerPath,
                    target = BuildTarget.StandaloneWindows64,
                    extraScriptingDefines = new[] { "TOPDOWN_LAN_BUILD" },
                    options = BuildOptions.None
                }).summary;
                if (summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException($"Windows LAN build {summary.result} with {summary.totalErrors} errors.");
                Debug.Log("WINDOWS_ONLINE_BUILD_SUCCEEDED " + Path.GetFullPath(playerPath));
            }
            finally
            {
                PlayerSettings.insecureHttpOption = previousHttp;
            }
        }
    }
}
