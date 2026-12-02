#nullable enable

namespace JonghyunKim.NativeToolkit.Runtime.Notification
{
    // Keeps this namespace in the package. Only the macOS notification payloads declared it, and stage 4 of the macOS
    // C ABI move renamed and moved them (artifact/topics/macos-c-abi-2, rename design v3, D-8). A script that
    // still has the 1.x "using" of this namespace compiles on every platform. Internal and unguarded on
    // purpose (agent-rules/coding-rules/common.md); MacMovedFromTests checks that it stays internal.
    internal static class MacNotificationLegacyNamespace
    {
    }
}
