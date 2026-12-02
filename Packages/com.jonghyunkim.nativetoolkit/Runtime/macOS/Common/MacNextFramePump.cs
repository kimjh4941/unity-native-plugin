#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Common
{
    using UnityEngine;

    /// <summary>Runs <see cref="MacNextFrameQueue.Pump"/> every frame, on a GameObject of its own.</summary>
    [AddComponentMenu("")]
    internal sealed class MacNextFramePump : MonoBehaviour
    {
        // No entry log: it runs every frame (csharp.md); the queue logs what it hands over.
        private void Update() => MacNextFrameQueue.Pump(Time.frameCount);
    }
}
#endif
