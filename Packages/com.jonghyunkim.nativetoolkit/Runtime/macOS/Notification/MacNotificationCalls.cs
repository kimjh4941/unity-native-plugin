#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Notification
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The calls waiting for their completion, by the number passed as <c>user_data</c> (artifact/macos/notification,
    /// C ABI design v3, D-2). A number is never used twice. The table is not emptied when the Manager is destroyed: 1.x's
    /// receivers were static and were called after a destroy. Any thread may use it.
    /// </summary>
    internal sealed class MacNotificationCalls
    {
        internal readonly struct Call
        {
            internal Call(string operation, Delegate? callback)
            {
                Operation = operation;
                Callback = callback;
            }

            internal string Operation { get; }

            /// <summary><c>Action&lt;MacNotificationResult&gt;</c>, <c>Action&lt;bool&gt;</c>, <c>Action&lt;MacNotificationJsonResult&gt;</c> or null.</summary>
            internal Delegate? Callback { get; }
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

        internal long Add(string operation, Delegate? callback)
        {
            lock (_lock)
            {
                long number = ++_last;
                if (number == 0) number = ++_last;
                _calls[number] = new Call(operation, callback);
                return number;
            }
        }

        /// <summary>Takes the call once: a second take of the same number is <c>false</c>.</summary>
        internal bool TryTake(long number, out Call call)
        {
            lock (_lock)
            {
                if (!_calls.TryGetValue(number, out call)) return false;
                _calls.Remove(number);
                return true;
            }
        }

        /// <summary>Empties the table and restarts the numbers (Play start and app launch, where no call is outstanding; tests).</summary>
        internal void Clear()
        {
            lock (_lock)
            {
                _calls.Clear();
                _last = 0;
            }
        }
    }
}
#endif
