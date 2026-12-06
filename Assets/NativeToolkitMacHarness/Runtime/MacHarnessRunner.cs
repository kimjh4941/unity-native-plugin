#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace JonghyunKim.NativeToolkit.MacHarness
{
    /// <summary>
    /// The test player's scene object (VM test harness design v3): reads the run's config, refuses outside a VM
    /// (HM-8), takes the next process generation, listens for the helper, runs this generation's steps and writes
    /// results-&lt;run&gt;.json in the container (HM-4). Only the harness scene holds it, and only
    /// MacHarnessBuild exports that scene.
    /// </summary>
    /// <remarks>
    /// Files, in &lt;persistentDataPath&gt;/ntk-harness (the host deletes the folder before the first launch of a run):
    /// ntk-test-config.txt (the config a cold start reads), ntk-generation, results-&lt;run&gt;.lines (append-only)
    /// and results-&lt;run&gt;.json (rewritten after every line). Exit codes: 0 done or handed over, 2 config,
    /// 3 refused by the guard, 4 bind failed, 5 generation not written.
    /// </remarks>
    public sealed class MacHarnessRunner : MonoBehaviour
    {
        private const string LogTag = "[NTK-MAC-HARNESS]";
        private const string BundleId = "com.jonghyunkim.nativetoolkit.mactest";

        private readonly List<string> _screen = new();
        private string _folder = "";
        private string? _run;

        private IEnumerator Start()
        {
#if !UNITY_STANDALONE_OSX || UNITY_EDITOR
            Show("The harness runs in the exported macOS test player only.");
            yield break;
#else
            Application.runInBackground = true;
            _folder = Path.Combine(Application.persistentDataPath, "ntk-harness");

            MacHarnessConfig config;
            string source;
            try
            {
                Directory.CreateDirectory(_folder);
                config = ReadConfig(out source);
            }
            catch (Exception e)
            {
                Show($"config: {e.Message}");
                Quit(2);
                yield break;
            }
            _run = config.Run;

            // HM-8: nothing below runs outside a VM, before any manager is touched.
            int? hv = MacHarnessNative.HvVmmPresent();
            string? model = MacHarnessNative.HardwareModel();
            string? refusal = MacHarnessGuard.RefusalReason(MacHarnessGuard.IsVirtualMac(hv, model), config, MacHarnessNative.BundleToken());
            if (refusal != null)
            {
                Show($"refused: {refusal}");
                Append(MacHarnessResults.ItemLine("guard", 1, MacHarnessResults.Fail, refusal));
                Append(MacHarnessResults.DoneLine);
                Quit(3);
                yield break;
            }

            int generation;
            try
            {
                generation = NextGeneration();
            }
            catch (Exception e)
            {
                Show($"generation: {e.GetType().Name}");
                Quit(5);
                yield break;
            }
            int pid = MacHarnessNative.Pid();
            Append(MacHarnessResults.GenerationLine(generation, pid, source));
            Show($"run {config.Run.Substring(0, 8)} gen {generation} source {source} model {model}");

            string hello = MacHarnessProtocol.Hello(config.Run, generation, BundleId, pid, MacHarnessNative.AppPath(), config.Token);
            using var link = new MacHarnessLink(config.Run, generation, hello);
            if (!link.Listen(config.Port))
            {
                Append(MacHarnessResults.ItemLine("bind", generation, MacHarnessResults.Fail, "bind-failed"));
                Append(MacHarnessResults.DoneLine);
                Quit(4);
                yield break;
            }
            Show("waiting for the helper");
            yield return link.WaitForHelper(MacHarnessProtocol.HelperWaitSeconds);
            Show(link.Ready ? "helper ready" : "no helper");

            bool handsOver = false;
            foreach (MacHarnessStep step in config.Steps)
            {
                if (step.Generation != generation) continue;
                if (!MacHarnessSteps.Exists(step.Name))
                {
                    Append(MacHarnessResults.ItemLine(step.Name, generation, MacHarnessResults.Fail, "unknown-step"));
                    continue;
                }
                if (MacHarnessSteps.NeedsHelper(step.Name) && !link.Ready)
                {
                    // Not a failure of the step, but the gate fails a skip (HM-4).
                    yield return link.WaitForHelper(10f);
                    if (!link.Ready)
                    {
                        Append(MacHarnessResults.ItemLine(step.Name, generation, MacHarnessResults.Skip, "no-helper"));
                        continue;
                    }
                }
                Show($"step {step.Name}");
                var context = new MacHarnessStepContext(config, generation, source, link);
                yield return MacHarnessSteps.Run(step.Name, context);
                Append(MacHarnessResults.ItemLine(step.Name, generation, context.Outcome, context.Detail));
                Show($"step {step.Name}: {context.Outcome} {context.Detail}");
                handsOver = context.HandsOver && context.Outcome == MacHarnessResults.Pass;
                if (handsOver) break;
            }

            if (generation < config.LastGeneration)
            {
                if (handsOver)
                {
                    // The helper clicks the banner once this process is gone; the next generation goes on.
                    Show("handing over to the next generation");
                    Quit(0);
                    yield break;
                }
                Append(MacHarnessResults.ItemLine("hand-over", generation, MacHarnessResults.Fail, "no-hand-over"));
            }
            Append(MacHarnessResults.DoneLine);
            bool byeOk = false;
            yield return link.Bye(ok => byeOk = ok);
            Show($"done bye={byeOk}");
            Quit(0);
#endif
        }

        private MacHarnessConfig ReadConfig(out string source)
        {
            string path = Path.Combine(_folder, "ntk-test-config.txt");
            MacHarnessConfig? fromArgs = MacHarnessConfig.FromArguments(Environment.GetCommandLineArgs());
            if (fromArgs != null)
            {
                WriteAll(path, fromArgs.ToFileText());
                source = "args";
                return fromArgs;
            }
            source = "file";
            return MacHarnessConfig.FromFileText(File.ReadAllText(path));
        }

        /// <summary>Reads ntk-generation, adds 1 and writes it back before HELLO (HM-1). Throws when it cannot.</summary>
        private int NextGeneration()
        {
            string path = Path.Combine(_folder, "ntk-generation");
            int previous = 0;
            if (File.Exists(path) && !int.TryParse(File.ReadAllText(path).Trim(), out previous))
                throw new FormatException("ntk-generation");
            int next = previous + 1;
            WriteAll(path, next.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (File.ReadAllText(path).Trim() != next.ToString(System.Globalization.CultureInfo.InvariantCulture))
                throw new IOException("ntk-generation was not written");
            return next;
        }

        private void Append(string line)
        {
            if (_run == null) return;
            try
            {
                string lines = Path.Combine(_folder, $"results-{_run}.lines");
                File.AppendAllText(lines, line + "\n");
                string json = MacHarnessResults.FromLines(_run, File.ReadAllText(lines)).ToJson();
                WriteAll(Path.Combine(_folder, $"results-{_run}.json"), json);
            }
            catch (Exception e)
            {
                Debug.LogError($"{LogTag} results not written: {e.GetType().Name}");
            }
        }

        /// <summary>Writes through a temporary file, so the host never reads half a file.</summary>
        private static void WriteAll(string path, string text)
        {
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, text);
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }

        private void Show(string line)
        {
            Debug.Log($"{LogTag} {line}");
            _screen.Add(line);
            if (_screen.Count > 30) _screen.RemoveAt(0);
        }

        private static void Quit(int code)
        {
            Debug.Log($"{LogTag} quit {code}");
            Application.Quit(code);
        }

        private void OnGUI()
        {
            GUI.Label(new Rect(10, 10, 980, 680), string.Join("\n", _screen));
        }
    }
}
