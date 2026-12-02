#nullable enable

// The 1.x "using" lines of the four namespaces that, in 1.14.0, only the macOS types declared (Clipboard, Dialog,
// Notification, Share), and of Runtime.Common, where IconConfiguration was (UnityMainThreadDispatcher keeps that one).
// The macOS C ABI move put those types in Runtime.macOS.<Feature> and left an internal type in each of the four
// (artifact/topics/macos-c-abi-2, rename design v3, D-8). This file sits in Assembly-CSharp, which cannot see
// the package's internals, with no #if, so every Player build of this project checks that such a script
// still compiles.
using JonghyunKim.NativeToolkit.Runtime.Clipboard;
using JonghyunKim.NativeToolkit.Runtime.Common;
using JonghyunKim.NativeToolkit.Runtime.Dialog;
using JonghyunKim.NativeToolkit.Runtime.Notification;
using JonghyunKim.NativeToolkit.Runtime.Share;

internal static class MacLegacyNamespaceUsingCheck
{
}
