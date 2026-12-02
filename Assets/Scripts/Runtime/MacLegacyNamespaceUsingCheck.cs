#nullable enable

// The 1.x "using" lines of the two namespaces that only the macOS dialog types and notification payloads
// declared, and of Runtime.Common, where IconConfiguration was (UnityMainThreadDispatcher keeps that one).
// Stage 4 of the macOS C ABI move renamed those types and left an internal type in each of the two
// (artifact/topics/macos-c-abi-2, rename design v3, D-8). This file sits in Assembly-CSharp, which cannot see
// the package's internals, with no #if, so every Player build of this project checks that such a script
// still compiles.
using JonghyunKim.NativeToolkit.Runtime.Common;
using JonghyunKim.NativeToolkit.Runtime.Dialog;
using JonghyunKim.NativeToolkit.Runtime.Notification;

internal static class MacLegacyNamespaceUsingCheck
{
}
