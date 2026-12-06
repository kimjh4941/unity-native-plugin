#nullable enable

using System;

namespace JonghyunKim.NativeToolkit.MacHarness.Editor
{
    /// <summary>
    /// The native VM guard of the test export (VM test harness design v3, HM-8): Main.cpp returns 3 before the
    /// notification install and before PlayerMain unless <c>kern.hv_vmm_present</c> is 1 and <c>hw.model</c> starts
    /// with "VirtualMac". Only MacHarnessBuild applies it; the product's Main.cpp never has it.
    /// </summary>
    public static class MacHarnessMainCppGuard
    {
        public const string IncludeBegin = "// native-toolkit test harness: VM guard includes (begin)";
        public const string IncludeEnd = "// native-toolkit test harness: VM guard includes (end)";
        public const string GuardBegin = "    // native-toolkit test harness: VM guard (begin)";
        public const string GuardEnd = "    // native-toolkit test harness: VM guard (end)";

        // The product's install block (MacMainCppPatch, stage 1); the guard goes before it when it is there.
        private const string InstallBegin = "    // native-toolkit: notification install (begin)";
        private const string PlayerMainCall = "return PlayerMain(argc, argv);";

        private static readonly string s_includes = string.Join("\n",
            IncludeBegin,
            "#include <string.h>",
            "#include <sys/sysctl.h>",
            IncludeEnd,
            "");

        private static readonly string s_guard = string.Join("\n",
            GuardBegin,
            "    {",
            "        int ntkVmm = 0;",
            "        size_t ntkVmmSize = sizeof(ntkVmm);",
            "        char ntkModel[256] = {0};",
            "        size_t ntkModelSize = sizeof(ntkModel) - 1;",
            "        if (sysctlbyname(\"kern.hv_vmm_present\", &ntkVmm, &ntkVmmSize, NULL, 0) != 0 || ntkVmm != 1 ||",
            "            sysctlbyname(\"hw.model\", ntkModel, &ntkModelSize, NULL, 0) != 0 ||",
            "            strncmp(ntkModel, \"VirtualMac\", 10) != 0)",
            "            return 3;",
            "    }",
            GuardEnd,
            "");

        /// <summary>
        /// Main.cpp with the guard. Idempotent. Throws <see cref="InvalidOperationException"/> when the file does
        /// not have exactly one PlayerMain call (a Unity template this was not written for).
        /// </summary>
        public static string Apply(string source)
        {
            if (source.Contains(GuardBegin)) return source;
            string text = source.Replace("\r\n", "\n");
            int call = text.IndexOf(PlayerMainCall, StringComparison.Ordinal);
            if (call < 0 || text.IndexOf(PlayerMainCall, call + 1, StringComparison.Ordinal) >= 0)
                throw new InvalidOperationException("Main.cpp does not have exactly one PlayerMain call.");

            int install = text.IndexOf(InstallBegin, StringComparison.Ordinal);
            int at = install >= 0 && install < call ? install : text.LastIndexOf('\n', call) + 1;
            text = text.Insert(at, s_guard);
            return s_includes + text;
        }
    }
}
