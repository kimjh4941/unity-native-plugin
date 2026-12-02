#nullable enable

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
namespace JonghyunKim.NativeToolkit.Runtime.macOS.Notification
{
    using System;
    using System.Collections.Generic;
    using System.Runtime.InteropServices;
    using JonghyunKim.NativeToolkit.Runtime.macOS.Common;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
    using AOT;
#endif

    /// <summary>
    /// What <see cref="MacNotificationManager"/> calls outside C#, as a table of replaceable functions
    /// (artifact/macos/notification, C ABI design v3, D-1): the C entry of each operation, the install, the interaction
    /// listener, the content builder, and the reading and freeing of lists and interactions. On a player they are the C
    /// ABI; the Editor's tests put fakes in, and <see cref="Reset"/> puts the defaults back. The player's callback entries
    /// only forward the raw values to the Manager's internal <c>Complete*</c> functions.
    /// </summary>
    internal static class MacNotificationNative
    {
        internal delegate int AddListenerFunction(out IntPtr listener);

        internal static Func<string, Func<int>, int> Enter = null!;
        internal static Func<int> Install = null!;
        internal static AddListenerFunction AddInteractionListener = null!;
        internal static MacNotificationCApi.IContentBuilder Builder = null!;
        internal static Func<IntPtr, List<MacNotificationCApi.ListEntry>> ReadList = null!;
        internal static Action<IntPtr> FreeList = null!;
        internal static Func<IntPtr, MacNotificationCApi.InteractionValues> ReadInteraction = null!;
        internal static Action<IntPtr> FreeInteraction = null!;

        internal static IntPtr OnDonePointer { get; private set; }
        internal static IntPtr OnBoolPointer { get; private set; }
        internal static IntPtr OnStatusPointer { get; private set; }
        internal static IntPtr OnListPointer { get; private set; }

#if !(UNITY_STANDALONE_OSX && !UNITY_EDITOR)
        static MacNotificationNative() => Reset();
#endif

        /// <summary>Puts the defaults back: the C ABI on a player, the inert Editor ones elsewhere.</summary>
        internal static void Reset()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            Enter = (_, call) => call();
            Install = MacNotificationCApi.ntk_notification_install;
            AddInteractionListener = (out IntPtr listener) =>
                MacNotificationCApi.ntk_notification_add_interaction_listener(s_onInteractionPointer, IntPtr.Zero, IntPtr.Zero, out listener);
            Builder = new NativeBuilder();
            ReadList = list => MacNotificationCApi.ReadList(new ListSource(list));
            FreeList = MacNotificationCApi.ntk_notification_list_free;
            ReadInteraction = ReadInteractionNative;
            FreeInteraction = MacNotificationCApi.ntk_notification_interaction_free;
#else
            // The Editor has no C ABI: a call is accepted and stays pending; the readers have nothing to read.
            long next = 0;
            Enter = (_, _) => MacNotificationCApi.ErrorNone;
            Install = () => MacNotificationCApi.ErrorNone;
            AddInteractionListener = (out IntPtr listener) =>
            {
                listener = new IntPtr(++next);
                return MacNotificationCApi.ErrorNone;
            };
            Builder = new InertBuilder();
            ReadList = _ => throw new NotSupportedException("no C ABI in the Editor");
            FreeList = _ => { };
            ReadInteraction = _ => throw new NotSupportedException("no C ABI in the Editor");
            FreeInteraction = _ => { };
#endif
        }

        /// <summary>The Editor's builder: accepts everything and hands out numbers.</summary>
        private sealed class InertBuilder : MacNotificationCApi.IContentBuilder
        {
            private long _next;

            public int Create(string id, string title, out IntPtr content)
            {
                content = new IntPtr(++_next);
                return MacNotificationCApi.ErrorNone;
            }

            public int SetBody(IntPtr content, string? body) => MacNotificationCApi.ErrorNone;
            public int SetSubtitle(IntPtr content, string? subtitle) => MacNotificationCApi.ErrorNone;
            public int SetCategory(IntPtr content, string? categoryId) => MacNotificationCApi.ErrorNone;
            public int AddUserInfo(IntPtr content, string key, string value) => MacNotificationCApi.ErrorNone;
            public int SetBadge(IntPtr content, int badge) => MacNotificationCApi.ErrorNone;
            public void Free(IntPtr content) { }
        }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        // The delegates live in static fields so the collector never moves or frees what the C ABI calls.
        private static readonly MacNotificationCApi.DoneCallback s_onDone = OnDone;
        private static readonly MacNotificationCApi.BoolCallback s_onBool = OnBool;
        private static readonly MacNotificationCApi.StatusCallback s_onStatus = OnStatus;
        private static readonly MacNotificationCApi.ListCallback s_onList = OnList;
        private static readonly MacNotificationCApi.InteractionCallback s_onInteraction = OnInteraction;
        private static readonly IntPtr s_onInteractionPointer = Marshal.GetFunctionPointerForDelegate(s_onInteraction);

        static MacNotificationNative()
        {
            Reset();
            OnDonePointer = Marshal.GetFunctionPointerForDelegate(s_onDone);
            OnBoolPointer = Marshal.GetFunctionPointerForDelegate(s_onBool);
            OnStatusPointer = Marshal.GetFunctionPointerForDelegate(s_onStatus);
            OnListPointer = Marshal.GetFunctionPointerForDelegate(s_onList);
        }

        [MonoPInvokeCallback(typeof(MacNotificationCApi.DoneCallback))]
        private static void OnDone(IntPtr userData, int error, uint systemCode) =>
            Forward(nameof(OnDone), () => MacNotificationManager.CompleteDone(userData.ToInt64(), error));

        [MonoPInvokeCallback(typeof(MacNotificationCApi.BoolCallback))]
        private static void OnBool(IntPtr userData, int error, uint systemCode, int value) =>
            Forward(nameof(OnBool), () => MacNotificationManager.CompleteBool(userData.ToInt64(), error, value));

        [MonoPInvokeCallback(typeof(MacNotificationCApi.StatusCallback))]
        private static void OnStatus(IntPtr userData, int error, uint systemCode, int status) =>
            Forward(nameof(OnStatus), () => MacNotificationManager.CompleteStatus(userData.ToInt64(), error, status));

        [MonoPInvokeCallback(typeof(MacNotificationCApi.ListCallback))]
        private static void OnList(IntPtr userData, int error, uint systemCode, IntPtr list) =>
            Forward(nameof(OnList), () => MacNotificationManager.CompleteList(userData.ToInt64(), error, list));

        [MonoPInvokeCallback(typeof(MacNotificationCApi.InteractionCallback))]
        private static void OnInteraction(IntPtr userData, IntPtr interaction) =>
            Forward(nameof(OnInteraction), () => MacNotificationManager.DeliverInteraction(interaction));

        private static void Forward(string entry, Action complete)
        {
            try
            {
                complete();
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[{nameof(MacNotificationNative)}][{entry}] {ex.Message}");
            }
        }

        /// <summary>The builder of Notification.h (D-17: the caller frees what it made).</summary>
        private sealed class NativeBuilder : MacNotificationCApi.IContentBuilder
        {
            private static int WithUtf8(string? value, Func<IntPtr, int> call)
            {
                var allocated = new List<IntPtr>();
                try
                {
                    return call(MacNativeToolkitCApi.AllocUtf8(value, allocated));
                }
                finally
                {
                    MacNativeToolkitCApi.FreeAll(allocated);
                }
            }

            public int Create(string id, string title, out IntPtr content)
            {
                var allocated = new List<IntPtr>();
                try
                {
                    return MacNotificationCApi.ntk_notification_content_create(
                        MacNativeToolkitCApi.AllocUtf8(id, allocated), MacNativeToolkitCApi.AllocUtf8(title, allocated), out content);
                }
                finally
                {
                    MacNativeToolkitCApi.FreeAll(allocated);
                }
            }

            public int SetBody(IntPtr content, string? body) => WithUtf8(body, p => MacNotificationCApi.ntk_notification_content_set_body(content, p));
            public int SetSubtitle(IntPtr content, string? subtitle) => WithUtf8(subtitle, p => MacNotificationCApi.ntk_notification_content_set_subtitle(content, p));
            public int SetCategory(IntPtr content, string? categoryId) => WithUtf8(categoryId, p => MacNotificationCApi.ntk_notification_content_set_category(content, p));

            public int AddUserInfo(IntPtr content, string key, string value)
            {
                var allocated = new List<IntPtr>();
                try
                {
                    return MacNotificationCApi.ntk_notification_content_add_user_info(
                        content, MacNativeToolkitCApi.AllocUtf8(key, allocated), MacNativeToolkitCApi.AllocUtf8(value, allocated));
                }
                finally
                {
                    MacNativeToolkitCApi.FreeAll(allocated);
                }
            }

            public int SetBadge(IntPtr content, int badge) => MacNotificationCApi.ntk_notification_content_set_badge(content, badge);
            public void Free(IntPtr content) => MacNotificationCApi.ntk_notification_content_free(content);
        }

        /// <summary>The accessors of <c>ntk_notification_list*</c>.</summary>
        private readonly struct ListSource : MacNotificationCApi.IListSource
        {
            private readonly IntPtr _list;

            internal ListSource(IntPtr list) => _list = list;

            public ulong Count() => MacNotificationCApi.ntk_notification_list_count(_list).ToUInt64();
            public IntPtr IdentifierAt(ulong index, out UIntPtr size) => MacNotificationCApi.ntk_notification_list_identifier_at(_list, (UIntPtr)index, out size);
            public IntPtr TitleAt(ulong index, out UIntPtr size) => MacNotificationCApi.ntk_notification_list_title_at(_list, (UIntPtr)index, out size);
            public IntPtr BodyAt(ulong index, out UIntPtr size) => MacNotificationCApi.ntk_notification_list_body_at(_list, (UIntPtr)index, out size);
            public long DateMillisAt(ulong index) => MacNotificationCApi.ntk_notification_list_date_millis_at(_list, (UIntPtr)index);
        }

        /// <summary>An interaction's values; a NULL notification or action id throws (D-14: dropped and freed).</summary>
        private static MacNotificationCApi.InteractionValues ReadInteractionNative(IntPtr interaction)
        {
            string notificationId = MacNativeToolkitCApi.ReadUtf8OrNull(MacNotificationCApi.ntk_notification_interaction_notification_id(interaction, out UIntPtr idSize), idSize)
                ?? throw new InvalidOperationException("an interaction without a notification id");
            string actionId = MacNativeToolkitCApi.ReadUtf8OrNull(MacNotificationCApi.ntk_notification_interaction_action_id(interaction, out UIntPtr actionSize), actionSize)
                ?? throw new InvalidOperationException("an interaction without an action id");
            string? userText = MacNativeToolkitCApi.ReadUtf8OrNull(MacNotificationCApi.ntk_notification_interaction_user_text(interaction, out UIntPtr textSize), textSize);
            string? userInfo = MacNativeToolkitCApi.ReadUtf8OrNull(MacNotificationCApi.ntk_notification_interaction_user_info_json(interaction, out UIntPtr infoSize), infoSize);
            return new MacNotificationCApi.InteractionValues(notificationId, actionId, userText, userInfo);
        }
#endif
    }
}
#endif
