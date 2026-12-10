using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TopDownGame.EditorTools
{
    /// <summary>Creates a directly installable landscape APK and records its result across Android's domain reload.</summary>
    [InitializeOnLoad]
    public static class AndroidApkBuilder
    {
        private const string PendingKey = "TopDownGame.AndroidBuild.Pending";
        private const string OriginalNameKey = "TopDownGame.AndroidBuild.OriginalProductName";
        private const string LanDevelopmentKey = "TopDownGame.AndroidBuild.LanDevelopment";
        private const string ApplicationId = "com.topdowngame.eclipse.trial";
        private static bool lastBuildSucceeded;
        static AndroidApkBuilder() => EditorApplication.update += ResumeBuild;

        [MenuItem("Top Down Game/Android/Rebuild Content And Validate")]
        public static void QueueContent()
        {
            EnsureIdle();
            EditorApplication.delayCall += () =>
            {
                try
                {
                    RebuildContent();
                }
                catch (Exception error) { WriteStatus("CONTENT FAILED: " + error); Debug.LogException(error); }
            };
        }

        private static void RebuildContent()
        {
            TopDownGameBuilder.BuildCompleteMvpAutomated();
            Debug.Log("ANDROID_CONTENT_PASS_1");
            TopDownGameBuilder.BuildCompleteMvpAutomated();
            Debug.Log("ANDROID_CONTENT_PASS_2");
            TopDownProjectValidator.ValidateProjectAutomated();
            WriteStatus("Content validated after two builder passes.");
        }

        [MenuItem("Top Down Game/Android/Build Landscape APK")]
        public static void QueueBuild() => QueueBuild(lanDevelopment: false);

        [MenuItem("Top Down Game/Android/Build LAN Development APK")]
        public static void QueueLanBuild() => QueueBuild(lanDevelopment: true);

        private static void QueueBuild(bool lanDevelopment)
        {
            EnsureIdle();
            if (Path.GetFullPath(".").Any(character => character > 127))
                throw new BuildFailedException("Android requires an ASCII project path. Run Tools/Build-Android.ps1 to package an export copy.");
            TopDownProjectValidator.ValidateProjectAutomated();
            SessionState.SetString(OriginalNameKey, PlayerSettings.productName);
            SessionState.SetBool(LanDevelopmentKey, lanDevelopment);
            PlayerSettings.productName = "Tàn Tích Nhật Thực";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationId);
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.fullscreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.Android.requestedVisibleInsets = AndroidWindowInsetsType.None;
            PlayerSettings.Android.systemBarsBehavior = AndroidSystemBarsBehavior.ShowTransientBarsBySwipe;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ETC2;
            AssetDatabase.SaveAssets();
            SessionState.SetBool(PendingKey, true);
            WriteStatus("Preparing Android platform. Waiting for asset import and script compilation.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                !EditorUserBuildSettings.SwitchActiveBuildTargetAsync(BuildTargetGroup.Android, BuildTarget.Android))
            {
                SessionState.SetBool(PendingKey, false);
                RestoreBuildIdentity();
                throw new BuildFailedException("Could not switch Unity to Android.");
            }
        }

        private static void ResumeBuild()
        {
            if (!SessionState.GetBool(PendingKey, false) || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode || EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) return;
            SessionState.SetBool(PendingKey, false);
            EditorApplication.delayCall += BuildNow;
        }

        public static void BuildNow()
        {
            lastBuildSucceeded = false;
            bool lanDevelopment = SessionState.GetBool(LanDevelopmentKey, false);
            string buildName = lanDevelopment ? "Android-LAN" : "Android";
            string buildDirectory = "Builds/" + buildName;
            string apkPath = buildDirectory + "/TanTichNhatThuc-" + buildName + ".apk";
            var previousHttpOption = PlayerSettings.insecureHttpOption;
            try
            {
                ConfigureNdk();
                if (lanDevelopment) PlayerSettings.insecureHttpOption = InsecureHttpOption.DevelopmentOnly;
                Directory.CreateDirectory(buildDirectory);
                WriteStatus($"Building {buildName} APK (ARM64 + ARMv7, IL2CPP, ETC2, landscape).");
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                    locationPathName = apkPath,
                    target = BuildTarget.Android,
                    extraScriptingDefines = new[] { "APP_UI_EDITOR_ONLY" },
                    options = lanDevelopment ? BuildOptions.Development : BuildOptions.None
                });
                var summary = report.summary;
                string result = summary.result + "; errors=" + summary.totalErrors + "; warnings=" + summary.totalWarnings +
                    "; bytes=" + summary.totalSize + "; duration=" + summary.totalTime;
                WriteStatus(result);
                File.WriteAllText(buildDirectory + "/BuildSummary.txt", result);
                if (summary.result != BuildResult.Succeeded) throw new BuildFailedException(result);
                lastBuildSucceeded = true;
                Debug.Log("ANDROID_APK_SUCCEEDED " + Path.GetFullPath(apkPath));
            }
            catch (Exception error) { WriteStatus("BUILD FAILED: " + error); Debug.LogException(error); }
            finally
            {
                PlayerSettings.insecureHttpOption = previousHttpOption;
                RestoreBuildIdentity();
            }
        }

        /// <summary>Runs synchronously in an ASCII export workspace selected with -buildTarget Android.</summary>
        public static void BuildBatch() => BuildBatch(lanDevelopment: false);

        public static void BuildBatchLan() => BuildBatch(lanDevelopment: true);

        private static void BuildBatch(bool lanDevelopment)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Start Unity with -buildTarget Android before BuildBatch.");
            Type settings = AndroidToolsType();
            var previousPaths = new Dictionary<PropertyInfo, string>();
            try
            {
                foreach (string propertyName in new[] { "sdkRootPath", "jdkRootPath", "ndkRootPath", "gradlePath" })
                {
                    PropertyInfo property = settings?.GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public);
                    if (property == null) throw new BuildFailedException("Missing Android tool setting: " + propertyName);
                    previousPaths[property] = (string)property.GetValue(null);
                    string alias = propertyName == "ndkRootPath" ? FindNdk() :
                        Path.GetFullPath("Library/AndroidToolchain/" + propertyName);
                    if (Directory.Exists(alias)) property.SetValue(null, alias);
                }
                RebuildContent();
                QueueBuild(lanDevelopment);
                SessionState.SetBool(PendingKey, false);
                BuildNow();
                if (!lastBuildSucceeded) throw new BuildFailedException("Android batch packaging failed. See AndroidBuildStatus.txt.");
            }
            finally
            {
                foreach (var previous in previousPaths)
                {
                    // A stale editor preference can point to an already removed
                    // tool installation. Do not turn a valid APK into a failed job.
                    if (!Directory.Exists(previous.Value))
                    {
                        Debug.LogWarning("Android tool preference was unavailable; keeping export alias for " + previous.Key.Name);
                        continue;
                    }
                    previous.Key.SetValue(null, previous.Value);
                }
            }
        }

        private static Type AndroidToolsType() => AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType("UnityEditor.Android.AndroidExternalToolsSettings"))
            .FirstOrDefault(type => type != null);

        private static void RestoreBuildIdentity()
        {
            // Product name scopes desktop PlayerPrefs. Restore it after packaging the Android label.
            string originalName = SessionState.GetString(OriginalNameKey, null);
            if (originalName != null) PlayerSettings.productName = originalName;
            SessionState.EraseString(OriginalNameKey);
            SessionState.EraseBool(LanDevelopmentKey);
            AssetDatabase.SaveAssets();
        }

        private static string FindNdk()
        {
            string explicitPath = Environment.GetEnvironmentVariable("TOPDOWN_ANDROID_NDK_ROOT");
            if (!string.IsNullOrWhiteSpace(explicitPath)) return Path.GetFullPath(explicitPath);

            string local = Path.GetFullPath("Library/AndroidToolchain/android-ndk-r27c");
            return File.Exists(Path.Combine(local, "source.properties")) ? local :
                Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines/AndroidPlayer/NDK");
        }

        private static void ConfigureNdk()
        {
            string ndk = FindNdk();
            if (!File.Exists(Path.Combine(ndk, "source.properties"))) throw new BuildFailedException("Android NDK r27c missing: " + ndk);
            Type settings = AndroidToolsType();
            PropertyInfo property = settings?.GetProperty("ndkRootPath", BindingFlags.Static | BindingFlags.Public);
            if (property == null) throw new BuildFailedException("Android external tools settings are unavailable.");
            property.SetValue(null, ndk);
        }

        private static void EnsureIdle()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorSceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Stop Play Mode and save scene changes before Android packaging.");
        }

        private static void WriteStatus(string message)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/AndroidBuildStatus.txt", DateTime.UtcNow.ToString("O") + " " + message);
            Debug.Log("ANDROID_BUILD " + message);
        }
    }
}
