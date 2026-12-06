using UnityEditor;
using UnityEditor.Callbacks;
using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using UnityEditor.Build;

/// <summary>
/// Post-build processor that handles platform-specific setup after Unity builds complete.
/// macOS builds need none here: Editor/macOS/MacXcodeProjectSetup.cs copies, links and embeds the
/// XCFrameworks pinned by Plugins/macOS/VERSION.txt and adds the notification installer in every macOS
/// build, outside the NATIVETOOLKIT_ENABLE_BUILD_STEPS assembly (artifact/topics/macos-c-abi-2, stage 3-S).
/// iOS builds need none: Unity links the XCFrameworks in Plugins/iOS and embeds them through
/// AddToEmbeddedBinaries in their .meta, and Editor/iOS/IosXcodeProjectSetup.cs checks that and adds
/// the notification installer (artifact/topics/ios-c-abi-2, stage 3-S).
/// Windows builds need no post-processing: the DLLs are placed before the build by
/// PreBuildProcessor. (A development build used to copy a PDB from an absolute path in the
/// native-toolkit checkout; that path no longer resolved and dist publishes no PDB, so the copy
/// was removed.)
/// Android builds need none either. This used to apply the Kotlin Gradle plugin and kotlin-stdlib
/// 2.0.21 after the build, which was both too late for the dependency resolution of the build
/// itself and wrong for the 2.0.0 AARs (they need kotlin-stdlib 2.2 or later and no Kotlin
/// compilation). Their runtime dependencies are added before Gradle runs, by
/// Editor/Android/AndroidGradleDependencies.cs.
/// </summary>
public static class PostBuildProcessor
{
    /// <summary>
    /// Main entry point executed after the player build completes. Routes to platform-specific
    /// post-processing based on the build target.
    /// </summary>
    /// <param name="target">The build target platform.</param>
    /// <param name="pathToBuiltProject">Path to the built project.</param>
    [PostProcessBuild]
    public static void OnPostProcessBuild(BuildTarget target, string pathToBuiltProject)
    {
    }

    /// <summary>
    /// Executes a shell command and throws a <see cref="BuildFailedException"/> if the command fails.
    /// </summary>
    /// <param name="command">The shell command to execute.</param>
    private static void RunShellCommand(string command)
    {
        var process = new Process();
        process.StartInfo.FileName = "/bin/bash";
        process.StartInfo.Arguments = $"-c \"{command}\"";
        process.StartInfo.RedirectStandardOutput = true;
        process.StartInfo.RedirectStandardError = true;
        process.StartInfo.UseShellExecute = false;
        process.StartInfo.CreateNoWindow = true;
        process.Start();
        string output = process.StandardOutput.ReadToEnd();
        string error = process.StandardError.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            throw new BuildFailedException($"Command failed: {command}\n{error}");
        }
        else
        {
            UnityEngine.Debug.Log(output);
        }
    }
}