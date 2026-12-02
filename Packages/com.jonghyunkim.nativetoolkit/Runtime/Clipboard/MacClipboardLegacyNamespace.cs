#nullable enable

namespace JonghyunKim.NativeToolkit.Runtime.Clipboard
{
    // Keeps this namespace in the package. In 1.14.0 only the macOS clipboard types declared it, and the macOS C ABI
    // move put them in Runtime.macOS.Clipboard (artifact/topics/macos-c-abi-2, stage 3-0; the anchor follows the
    // rename design v3, D-8, found missing for this namespace in stage 4). A script that still has the 1.x "using"
    // of this namespace compiles on every platform. Internal and unguarded on purpose
    // (agent-rules/coding-rules/common.md); MacMovedFromTests checks that it stays internal.
    internal static class MacClipboardLegacyNamespace
    {
    }
}
