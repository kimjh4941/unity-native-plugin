#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Share
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The shares the C ABI has accepted and not completed, by the number passed as <c>user_data</c>: the operation, the
    /// service name and the caller's callback (artifact/macos/share, C ABI design v3, D-1).
    /// </summary>
    /// <remarks>
    /// The manager's destruction drops the callbacks only (1.x dropped its stored callbacks too); the operation and the
    /// name stay until the completion, so its result and message are right (review v1, R-1 and C-1). Numbers are never
    /// reused. Shares may come from any thread and completions on the main thread, so the table is locked. No Unity
    /// API: EditMode checks it.
    /// </remarks>
    internal sealed class MacShareCalls
    {
        /// <summary>What a number stands for.</summary>
        internal readonly struct Call
        {
            internal Call(string operation, string? serviceName, Action<MacShareResult>? callback)
            {
                Operation = operation;
                ServiceName = serviceName;
                Callback = callback;
            }

            internal string Operation { get; }
            internal string? ServiceName { get; }
            internal Action<MacShareResult>? Callback { get; }
        }

        private readonly object _lock = new();
        private readonly Dictionary<long, Call> _calls = new();
        private long _last;

        internal int Count
        {
            get
            {
                lock (_lock) return _calls.Count;
            }
        }

        /// <summary>Registers a share before it is passed to the C ABI; the number is never 0.</summary>
        internal long Add(string operation, string? serviceName, Action<MacShareResult>? callback)
        {
            lock (_lock)
            {
                long number = ++_last;
                if (number == 0) number = ++_last;
                _calls[number] = new Call(operation, serviceName, callback);
                return number;
            }
        }

        /// <summary>The call of a completion, taken out of the table; false for a number it does not hold.</summary>
        internal bool TryTake(long number, out Call call)
        {
            lock (_lock)
            {
                if (!_calls.TryGetValue(number, out call)) return false;
                _calls.Remove(number);
                return true;
            }
        }

        /// <summary>Drops a share the C ABI did not accept.</summary>
        internal void Remove(long number)
        {
            lock (_lock) _calls.Remove(number);
        }

        /// <summary>The manager was destroyed: its callers' callbacks go, the operations and names stay (D-1).</summary>
        internal void DropCallbacks()
        {
            lock (_lock)
            {
                foreach (long number in new List<long>(_calls.Keys))
                {
                    Call call = _calls[number];
                    _calls[number] = new Call(call.Operation, call.ServiceName, null);
                }
            }
        }
    }
}
#endif
