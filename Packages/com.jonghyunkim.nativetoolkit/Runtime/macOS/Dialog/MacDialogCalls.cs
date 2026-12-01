#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Dialog
{
    using System.Collections.Generic;

    /// <summary>
    /// The dialogs the C ABI has accepted and not completed: the number passed as <c>user_data</c> to the manager
    /// that asked and the kind (artifact/macos/dialog, C ABI design v3, D-1).
    /// </summary>
    /// <remarks>
    /// A completion goes back to the manager that asked, as 1.x's closures did, even when that manager was
    /// destroyed and another made since (design v3, D-1; Codex review v1, C-2). The C ABI completes an accepted call exactly once, so each
    /// entry is taken exactly once. Shows may come from any thread and completions come on the main thread, so the
    /// table is locked. No Unity API: EditMode checks it (MacDialogCallsTests).
    /// </remarks>
    internal sealed class MacDialogCalls
    {
        /// <summary>What a number stands for.</summary>
        internal readonly struct Call
        {
            internal Call(object owner, MacDialogCApi.Kind kind)
            {
                Owner = owner;
                Kind = kind;
            }

            /// <summary>The manager that asked.</summary>
            internal object Owner { get; }

            internal MacDialogCApi.Kind Kind { get; }
        }

        private readonly object _lock = new();
        private readonly Dictionary<long, Call> _calls = new();
        private long _last;

        /// <summary>How many calls wait for their completion.</summary>
        internal int Count
        {
            get
            {
                lock (_lock) return _calls.Count;
            }
        }

        /// <summary>Registers a call before it is passed to the C ABI; the number is never 0.</summary>
        internal long Add(object owner, MacDialogCApi.Kind kind)
        {
            lock (_lock)
            {
                long number = ++_last;
                if (number == 0) number = ++_last;
                _calls[number] = new Call(owner, kind);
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

        /// <summary>The call of a help press; it stays in the table until its completion.</summary>
        internal bool TryPeek(long number, out Call call)
        {
            lock (_lock) return _calls.TryGetValue(number, out call);
        }

        /// <summary>Drops a call the C ABI did not accept (no completion comes for it).</summary>
        internal void Remove(long number)
        {
            lock (_lock) _calls.Remove(number);
        }
    }
}
#endif
