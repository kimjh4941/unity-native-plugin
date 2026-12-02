#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Notification
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// The results <see cref="MacNotificationManager"/> owes its callers, delivered on a later frame
    /// (artifact/topics/macos-c-abi-2, 3-S design v3, 1.6, Codex C-1).
    /// </summary>
    /// <remarks>
    /// <see cref="RunPending"/> runs only what was queued before it started: a callback that calls the same API
    /// again queues a result for the next frame instead of the same one. UnityMainThreadDispatcher runs until
    /// its queue is empty, so such a callback would keep one Update from ever returning. Main thread only.
    /// </remarks>
    internal sealed class MacNotificationPendingQueue
    {
        private readonly Queue<Action> _pending = new();

        // Changed by Clear, so a run that a delivery cleared (the manager destroyed inside a callback) stops there.
        private int _generation;

        /// <summary>How many results are waiting.</summary>
        internal int Count => _pending.Count;

        /// <summary>Queues a delivery for the next <see cref="RunPending"/>.</summary>
        internal void Enqueue(Action delivery) => _pending.Enqueue(delivery);

        /// <summary>
        /// Runs the deliveries queued before this call, in order; one that throws is logged and the rest still
        /// run, unless one cleared the queue. Returns how many ran.
        /// </summary>
        internal int RunPending()
        {
            // Taken out first: what a delivery queues waits for the next run, and a Clear inside a delivery does not
            // pull the queue out from under this loop (implementation review v1, Codex C-2).
            Action[] batch = new Action[_pending.Count];
            for (int i = 0; i < batch.Length; i++) batch[i] = _pending.Dequeue();
            int generation = _generation;
            int count = 0;
            foreach (Action delivery in batch)
            {
                if (_generation != generation) break;
                count++;
                try
                {
                    delivery();
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[MacNotificationManager][{nameof(RunPending)}] {ex.Message}");
                }
            }
            return count;
        }

        /// <summary>Drops every waiting delivery, and the rest of a run in progress.</summary>
        internal void Clear()
        {
            _pending.Clear();
            _generation++;
        }
    }
}
#endif
