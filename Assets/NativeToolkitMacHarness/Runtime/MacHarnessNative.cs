#nullable enable

using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace JonghyunKim.NativeToolkit.MacHarness
{
    /// <summary>
    /// What the test player reads from the system: whether it runs in a VM (sysctl), its pid, the real path of its
    /// .app, and the build token in its Info.plist. libSystem only, so Mono and IL2CPP behave the same.
    /// </summary>
    internal static class MacHarnessNative
    {
        private const string LibSystem = "/usr/lib/libSystem.B.dylib";

        [DllImport(LibSystem)] private static extern int getpid();

        [DllImport(LibSystem, EntryPoint = "sysctlbyname")]
        private static extern int SysctlInt(string name, ref int value, ref UIntPtr size, IntPtr newValue, UIntPtr newSize);

        [DllImport(LibSystem, EntryPoint = "sysctlbyname")]
        private static extern int SysctlBytes(string name, byte[]? value, ref UIntPtr size, IntPtr newValue, UIntPtr newSize);

        [DllImport(LibSystem)] private static extern IntPtr realpath(byte[] path, byte[] resolved);

        internal static int Pid() => getpid();

        /// <summary><c>kern.hv_vmm_present</c>, or null when it cannot be read.</summary>
        internal static int? HvVmmPresent()
        {
            int value = 0;
            var size = new UIntPtr(sizeof(int));
            return SysctlInt("kern.hv_vmm_present", ref value, ref size, IntPtr.Zero, UIntPtr.Zero) == 0 ? value : null;
        }

        /// <summary><c>hw.model</c>, or null when it cannot be read.</summary>
        internal static string? HardwareModel()
        {
            var size = UIntPtr.Zero;
            if (SysctlBytes("hw.model", null, ref size, IntPtr.Zero, UIntPtr.Zero) != 0) return null;
            int length = (int)size.ToUInt32();
            if (length <= 0 || length > 256) return null;
            var buffer = new byte[length];
            if (SysctlBytes("hw.model", buffer, ref size, IntPtr.Zero, UIntPtr.Zero) != 0) return null;
            int end = Array.IndexOf(buffer, (byte)0);
            return Encoding.ASCII.GetString(buffer, 0, end >= 0 ? end : buffer.Length);
        }

        /// <summary>The .app this player runs from (Application.dataPath is &lt;app&gt;/Contents), symlinks resolved.</summary>
        internal static string AppPath()
        {
            string app = Path.GetDirectoryName(Application.dataPath.TrimEnd('/')) ?? Application.dataPath;
            var resolved = new byte[1025];
            IntPtr result = realpath(Encoding.UTF8.GetBytes(app + "\0"), resolved);
            if (result == IntPtr.Zero) return app;
            int end = Array.IndexOf(resolved, (byte)0);
            return Encoding.UTF8.GetString(resolved, 0, end >= 0 ? end : resolved.Length);
        }

        /// <summary>The build token in the app's Info.plist, or null.</summary>
        internal static string? BundleToken()
        {
            try
            {
                string plist = Path.Combine(Application.dataPath, "Info.plist");
                return File.Exists(plist) ? MacHarnessGuard.TokenInInfoPlist(File.ReadAllText(plist)) : null;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
