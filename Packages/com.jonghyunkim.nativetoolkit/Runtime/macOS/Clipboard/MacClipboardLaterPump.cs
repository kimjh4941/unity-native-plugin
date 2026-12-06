#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard
{
    using UnityEngine;

    /// <summary>
    /// Hands the clipboard results decided during a call to the Manager's completion path once the frame they were
    /// queued in has passed (artifact/macos/clipboard, C ABI design v5, D-5). It lives on a GameObject of its own, so
    /// it keeps running when the dispatcher or the Manager is destroyed; the queue is the Manager's static list, and a
    /// destroyed pump is created again at the next public operation.
    /// </summary>
    [AddComponentMenu("")]
    internal sealed class MacClipboardLaterPump : MonoBehaviour
    {
        // No entry log: it runs every frame and has nothing to do in most (csharp.md); DeliverLater logs when it
        // hands results over.
        private void Update() => MacClipboardManager.DeliverLater(Time.frameCount);
    }
}
#endif
