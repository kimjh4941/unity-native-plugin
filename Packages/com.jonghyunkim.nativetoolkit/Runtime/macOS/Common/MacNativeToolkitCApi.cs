#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Common
{
    using System;
    using System.Runtime.InteropServices;
    using UnityEngine;

    /// <summary>
    /// The part of native-toolkit's C ABI that every macOS feature uses: the version check
    /// (artifact/topics/macos-c-abi-2, MU-6; 3-S design v3, 1.3).
    /// </summary>
    /// <remarks>
    /// On macOS the C ABI is linked into the app (MacLibraryCApi.framework, embedded by the export hook, and
    /// with IL2CPP also linked into GameAssembly), so the functions are found with <c>__Internal</c>. The
    /// declarations compile in the Editor too (outside <c>!UNITY_EDITOR</c>), so that the EditMode check
    /// compares them with the headers; they are called on a macOS player only. Each feature keeps its own
    /// <c>ntk_&lt;feature&gt;_*</c> declarations in a file with the same <c>#if</c> (the rule for every
    /// feature in stage 3).
    /// </remarks>
    internal static class MacNativeToolkitCApi
    {
        /// <summary>Functions linked into the app itself.</summary>
        internal const string LibraryName = "__Internal";

        /// <summary>The C ABI major version these bindings are written against.</summary>
        internal const uint SupportedMajor = 2;

        private static bool? s_isAvailable;

        /// <summary>
        /// Whether a packed <c>NTK_VERSION</c> (<c>(major &lt;&lt; 16) | (minor &lt;&lt; 8) | patch</c>)
        /// has the major version these bindings speak.
        /// </summary>
        internal static bool IsSupportedVersion(uint packedVersion) => (packedVersion >> 16) == SupportedMajor;

        /// <summary>
        /// Whether the C ABI can be called: a macOS player whose linked native-toolkit reports major version
        /// 2. Read once. A mismatch, or a player without the framework (a build the export hook did not
        /// reach), is logged once and counts as unavailable (3-S design v3, R-20).
        /// </summary>
        internal static bool IsAvailable
        {
            get
            {
                if (s_isAvailable is bool known) return known;
                bool available = false;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
                try
                {
                    uint version = ntk_version();
                    available = IsSupportedVersion(version);
                    if (!available)
                        Debug.LogWarning($"[{nameof(MacNativeToolkitCApi)}] native-toolkit C ABI version 0x{version:X6} is not major {SupportedMajor}; the macOS features are unavailable.");
                }
                catch (Exception ex) when (ex is EntryPointNotFoundException || ex is DllNotFoundException)
                {
                    Debug.LogWarning($"[{nameof(MacNativeToolkitCApi)}] native-toolkit's C ABI is not in this app ({ex.GetType().Name}); the macOS features are unavailable. Build with \"Create Xcode Project\" from a macOS Editor.");
                }
#endif
                s_isAvailable = available;
                return available;
            }
        }

        /// <summary><c>uint32_t ntk_version(void)</c> (Common.h): the packed version of the linked C ABI.</summary>
        [DllImport(LibraryName)]
        internal static extern uint ntk_version();
    }
}
#endif
