using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TopDownGame.EditorTools
{
    /// <summary>Ships the webcam worker and its model with each Windows desktop build.</summary>
    public sealed class WindowsGestureRuntimeBuild : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneWindows64) return;

            string tools = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Tools", "HandGestures");
            string python = Path.Combine(tools, ".venv", "Scripts", "python.exe");
            if (!File.Exists(python))
                throw new BuildFailedException("Set up Tools/HandGestures on the build machine before building the Windows player.");

            string executable = Path.GetFullPath(report.summary.outputPath);
            string destination = Path.Combine(Path.GetDirectoryName(executable), "HandGestures");
            try
            {
                using var packager = Process.Start(new ProcessStartInfo
                {
                    FileName = python,
                    WorkingDirectory = tools,
                    Arguments = $"-B -u package_runtime.py \"{destination}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                });
                if (packager == null) throw new InvalidOperationException("The worker packager did not start.");
                var output = packager.StandardOutput.ReadToEndAsync();
                var errors = packager.StandardError.ReadToEndAsync();
                packager.WaitForExit();
                if (packager.ExitCode != 0)
                    throw new BuildFailedException($"Could not package the Windows webcam worker.\n{output.Result}\n{errors.Result}");
                UnityEngine.Debug.Log(output.Result);
            }
            catch (Exception exception) when (exception is Win32Exception || exception is InvalidOperationException)
            {
                throw new BuildFailedException($"Could not start Windows webcam packaging. {exception.Message}");
            }
        }
    }
}
