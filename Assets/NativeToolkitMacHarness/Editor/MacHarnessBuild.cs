#nullable enable

#if UNITY_EDITOR_OSX
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.iOS.Xcode;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JonghyunKim.NativeToolkit.MacHarness.Editor
{
    /// <summary>
    /// Exports the macOS test player (VM test harness design v3, HM-3, HM-4, HM-8), called by
    /// scripts/verify_unity_mac.sh:
    /// <c>-executeMethod JonghyunKim.NativeToolkit.MacHarness.Editor.MacHarnessBuild.Export
    /// -ntkHarnessOut &lt;dir&gt; -ntkHarnessToken &lt;32 hex&gt; [-ntkHarnessBackend mono|il2cpp]</c>.
    /// </summary>
    /// <remarks>
    /// An Xcode project of the harness scene, with NTK_MAC_HARNESS (the harness assembly is compiled into this
    /// build only), its own bundle id and product name, a 1000×700 window and runInBackground. Those Player
    /// Settings are restored before the method returns. After the export: the build token goes into Info.plist
    /// (NTKTestBuildToken), the native VM guard into Main.cpp, and &lt;out&gt;/ntk-harness.entitlements is written
    /// for xcodebuild (the sandbox, network.server so the player can listen for the helper (HM-1), and
    /// user-selected.read-write for the panels).
    /// </remarks>
    public static class MacHarnessBuild
    {
        public const string BundleId = "com.jonghyunkim.nativetoolkit.mactest";
        public const string ProductName = "NtkMacTest";
        private const string Root = "Assets/NativeToolkitMacHarness";
        private const string Scene = Root + "/MacHarness.unity";
        private const string LogTag = "[NTK-MAC-HARNESS-BUILD]";

        public static void Export()
        {
            int code = 1;
            try
            {
                code = Build() ? 0 : 1;
            }
            catch (Exception e)
            {
                Debug.LogError($"{LogTag} {e}");
            }
            EditorApplication.Exit(code);
        }

        /// <summary>Creates the harness scene (one object with MacHarnessRunner). Run once; the scene is committed.</summary>
        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            new GameObject("MacHarnessRunner").AddComponent<MacHarnessRunner>();
            EditorSceneManager.SaveScene(scene, Scene);
            Debug.Log($"{LogTag} scene saved");
        }

        private static bool Build()
        {
            string output = Argument("-ntkHarnessOut") ?? throw new ArgumentException("-ntkHarnessOut is required");
            string token = Argument("-ntkHarnessToken") ?? throw new ArgumentException("-ntkHarnessToken is required");
            if (!MacHarnessProtocol.IsHex32(token)) throw new ArgumentException("-ntkHarnessToken must be 32 lower-case hex digits");
            string backend = Argument("-ntkHarnessBackend") ?? "mono";
            if (backend != "mono" && backend != "il2cpp") throw new ArgumentException("-ntkHarnessBackend must be mono or il2cpp");
            // Stage 4 item 5 (the matrix, G-2): arm64 is what the profiles have; x86_64 is the Intel-only player the
            // VM runs under Rosetta.
            string arch = Argument("-ntkHarnessArch") ?? "arm64";
            if (arch != "arm64" && arch != "x86_64") throw new ArgumentException("-ntkHarnessArch must be arm64 or x86_64");
            if (!File.Exists(Scene)) throw new FileNotFoundException("The harness scene is missing", Scene);

            var target = NamedBuildTarget.Standalone;
            string oldId = PlayerSettings.GetApplicationIdentifier(target);
            string oldProduct = PlayerSettings.productName;
            FullScreenMode oldMode = PlayerSettings.fullScreenMode;
            int oldWidth = PlayerSettings.defaultScreenWidth;
            int oldHeight = PlayerSettings.defaultScreenHeight;
            bool oldResizable = PlayerSettings.resizableWindow;
            bool oldBackground = PlayerSettings.runInBackground;
            ScriptingImplementation oldBackend = PlayerSettings.GetScriptingBackend(target);
            bool oldXcode = UnityEditor.OSXStandalone.UserBuildSettings.createXcodeProject;
            OSArchitecture oldArch = UnityEditor.OSXStandalone.UserBuildSettings.architecture;
            BuildReport report;
            try
            {
                PlayerSettings.SetApplicationIdentifier(target, BundleId);
                PlayerSettings.productName = ProductName;
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                PlayerSettings.defaultScreenWidth = 1000;
                PlayerSettings.defaultScreenHeight = 700;
                PlayerSettings.resizableWindow = true;
                PlayerSettings.runInBackground = true;
                PlayerSettings.SetScriptingBackend(target, backend == "il2cpp" ? ScriptingImplementation.IL2CPP : ScriptingImplementation.Mono2x);
                UnityEditor.OSXStandalone.UserBuildSettings.createXcodeProject = true;
                UnityEditor.OSXStandalone.UserBuildSettings.architecture = arch == "x86_64" ? OSArchitecture.x64 : OSArchitecture.ARM64;
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { Scene },
                    locationPathName = output,
                    target = BuildTarget.StandaloneOSX,
                    options = BuildOptions.None,
                    // NTK_MAC_CABI_SWITCHED: the package is on native-toolkit 2.0.0 (stage 3-S); each feature adds
                    // NTK_MAC_CABI_2_<FEATURE> when stage 3 moves it (3-S design v3, 1.7).
                    extraScriptingDefines = new[] { "NTK_MAC_HARNESS", "NTK_MAC_CABI_SWITCHED", "NTK_MAC_CABI_2_DIALOG", "NTK_MAC_CABI_2_SHARE", "NTK_MAC_CABI_2_CLIPBOARD", "NTK_MAC_CABI_2_NOTIFICATION" },
                });
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(target, oldId);
                PlayerSettings.productName = oldProduct;
                PlayerSettings.fullScreenMode = oldMode;
                PlayerSettings.defaultScreenWidth = oldWidth;
                PlayerSettings.defaultScreenHeight = oldHeight;
                PlayerSettings.resizableWindow = oldResizable;
                PlayerSettings.runInBackground = oldBackground;
                PlayerSettings.SetScriptingBackend(target, oldBackend);
                UnityEditor.OSXStandalone.UserBuildSettings.createXcodeProject = oldXcode;
                UnityEditor.OSXStandalone.UserBuildSettings.architecture = oldArch;
            }
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"{LogTag} result={report.summary.result}");
                return false;
            }

            string plistPath = Path.Combine(output, ProductName, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetString("NTKTestBuildToken", token);
            plist.WriteToFile(plistPath);

            string mainPath = Path.Combine(output, ProductName, "Main.cpp");
            File.WriteAllText(mainPath, MacHarnessMainCppGuard.Apply(File.ReadAllText(mainPath)));

            File.WriteAllText(Path.Combine(output, "ntk-harness.entitlements"), string.Join("\n",
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>",
                "<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">",
                "<plist version=\"1.0\"><dict>",
                "<key>com.apple.security.app-sandbox</key><true/>",
                "<key>com.apple.security.network.server</key><true/>",
                // A sandboxed app shows the open and save panels only with this (native-toolkit C ABI design part 1;
                // implementation review v1, R-1).
                "<key>com.apple.security.files.user-selected.read-write</key><true/>",
                "</dict></plist>",
                ""));

            Debug.Log($"{LogTag} result=Succeeded backend={backend} arch={arch}");
            return true;
        }

        private static string? Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
#endif
