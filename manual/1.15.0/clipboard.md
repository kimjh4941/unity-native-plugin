# Clipboard Feature

Language:

- English (this page)
- 日本語: [clipboard.ja.md](clipboard.ja.md)
- 한국어: [clipboard.ko.md](clipboard.ko.md)

← [Back to manual top](index.md)

---

## Table of Contents

- [Android](#android)
  - [Changes in 1.13.0](#changes-in-1130)
  - [Setup](#setup)
  - [Copy Plain Text](#copy-plain-text)
  - [Copy Plain Text (Empty, Allowed)](#copy-plain-text-empty-allowed)
  - [Copy HTML Text](#copy-html-text)
  - [Copy HTML Text with Empty Plain Text Fallback](#copy-html-text-with-empty-plain-text-fallback)
  - [Copy URI](#copy-uri)
  - [Copy Multiple Text](#copy-multiple-text)
  - [Copy Sensitive Text](#copy-sensitive-text)
  - [Game Use Cases](#game-use-cases)
    - [Copy Invite Code](#copy-invite-code)
    - [Paste Code from Clipboard](#paste-code-from-clipboard)
    - [Copy Screenshot](#copy-screenshot)
  - [Read Clipboard](#read-clipboard)
  - [Has Clip](#has-clip)
  - [Get Description](#get-description)
  - [Clear Clipboard](#clear-clipboard)
  - [Start / Stop Observing](#start--stop-observing)
  - [Receive Events](#receive-events)
  - [Error Handling](#error-handling)
- [iOS](#ios)
  - [Changes in 1.14.0](#changes-in-1140)
  - [Setup](#setup-1)
  - [Pasteboard Scopes](#pasteboard-scopes)
  - [Copy Plain Text](#copy-plain-text-1)
  - [Copy HTML Text](#copy-html-text-1)
  - [Copy URL](#copy-url)
  - [Copy Image File](#copy-image-file)
  - [Copy Image Data](#copy-image-data)
  - [Copy Color](#copy-color)
  - [Copy Custom Data](#copy-custom-data)
  - [Copy Multiple Text](#copy-multiple-text-1)
  - [Copy Multi Representation](#copy-multi-representation)
  - [Copy Options: Local Only and Expiration](#copy-options-local-only-and-expiration)
  - [Append](#append)
  - [Read](#read)
  - [Read Data](#read-data)
  - [Snapshot](#snapshot)
  - [Load Item](#load-item)
  - [Cancel Loads](#cancel-loads)
  - [Detect Patterns](#detect-patterns)
  - [Detect Values](#detect-values)
  - [Observe Changes](#observe-changes)
  - [Check Foreground Change](#check-foreground-change)
  - [Clear](#clear)
  - [Concurrency and Busy Rejection](#concurrency-and-busy-rejection)
  - [Receive Events](#receive-events-1)
  - [Error Handling](#error-handling-1)
- [macOS](#macos)
  - [Changes in 1.15.0](#changes-in-1150)
  - [Setup](#setup-2)
  - [Pasteboard Scopes](#pasteboard-scopes-1)
  - [Copy Plain Text](#copy-plain-text-2)
  - [Copy HTML Text](#copy-html-text-2)
  - [Copy URL](#copy-url-1)
  - [Copy Custom Data](#copy-custom-data-1)
  - [Copy Multiple Items](#copy-multiple-items)
  - [Copy Multi Representation](#copy-multi-representation-1)
  - [Copy Options: Local Only](#copy-options-local-only)
  - [Append](#append-1)
  - [Read](#read-1)
  - [Read Data](#read-data-1)
  - [Snapshot](#snapshot-1)
  - [Detect Patterns](#detect-patterns-1)
  - [Detect Values](#detect-values-1)
  - [Detect Metadata](#detect-metadata)
  - [Access Behavior](#access-behavior)
  - [Observe Changes](#observe-changes-1)
  - [Check Foreground Change](#check-foreground-change-1)
  - [Clear](#clear-1)
  - [Size Limits](#size-limits)
  - [App Sandbox](#app-sandbox)
  - [Receive Events](#receive-events-2)
  - [Error Handling](#error-handling-2)
- [Windows](#windows)
  - [Changes in 1.12.0](#changes-in-1120)
  - [Setup](#setup-3)
  - [Copy Plain Text](#copy-plain-text-3)
  - [Copy HTML Text](#copy-html-text-3)
  - [Copy Files](#copy-files)
  - [Copy Image](#copy-image)
  - [Copy Custom Format](#copy-custom-format)
  - [Copy Multiple Formats](#copy-multiple-formats)
  - [Copy Options](#copy-options)
  - [Paste Plain Text](#paste-plain-text)
  - [Paste HTML Text](#paste-html-text)
  - [Paste Files](#paste-files)
  - [Paste Image](#paste-image)
  - [Paste Custom Format](#paste-custom-format)
  - [Inspect the Clipboard](#inspect-the-clipboard)
  - [Deferred Rendering](#deferred-rendering)
  - [Clipboard History](#clipboard-history)
  - [Awaitable Versions](#awaitable-versions)
  - [Receive Events](#receive-events-3)
  - [Clear](#clear-2)
  - [Error Handling](#error-handling-3)

---

## Android

Clipboard is implemented on Android, iOS, macOS and Windows. Each platform has its own manager and its own API rather than a shared abstraction, because the four clipboards do not agree on what a clipboard is: see [iOS](#ios), [macOS](#macos) and [Windows](#windows).

### Changes in 1.13.0

Since 1.13.0 the Android clipboard runs on native-toolkit's C ABI 2.0.0 (`android-native-toolkit-capi-2.0.0.aar`) instead of the 1.x Kotlin bridge. The methods of `AndroidClipboardManager`, the events, the `Operation*` values, the payload fields, the error codes, most error messages and the shape of the read results are unchanged. What you need to change, and what behaves differently from 1.12.0:

#### Updating your code

- Replace `using JonghyunKim.NativeToolkit.Runtime.Clipboard;` with `using JonghyunKim.NativeToolkit.Runtime.Android.Clipboard;` in your Android code. Keep the old line in macOS code: its types did not move. The macOS types moved too in 1.15.0 (see [Changes in 1.15.0](#changes-in-1150)). The iOS types moved in 1.14.0 (see [Changes in 1.14.0](#changes-in-1140)).
- Rename the types listed below in your code. Unity does not do this for you: the API Updater does not rewrite references to this package's types, so a script that still uses the 1.12.0 names fails to compile. Code inside `#if UNITY_ANDROID && !UNITY_EDITOR` (as in the examples on this page) is not compiled in the Editor, so the errors appear only when you build the Android player.
- Data you saved with `[SerializeReference]` under a 1.12.0 name loads as the new type with its values: each renamed type records its 1.12.0 name with `[MovedFrom]`.

#### Breaking changes shared by every Android feature

- **The 1.x native libraries are no longer bundled.** `android-native-toolkit-1.3.0.aar` and `unity-android-native-toolkit-1.3.0.aar` were removed. The package ships `android-native-toolkit-2.0.0.aar` and `android-native-toolkit-capi-2.0.0.aar` (native-toolkit's C ABI 2.0.0). Code that called their classes (`android.unity.*`, `android.library.*`) directly no longer works.
- **"Configure Gradle Project" is gone.** The menu Tools > Native Toolkit > Android > Configure Gradle Project and its window were removed. The build now adds the runtime dependencies to `unityLibrary/build.gradle` itself (7 libraries, including `kotlin-stdlib` 2.2.21 and `kotlinx-coroutines-core` 1.9.0) and no longer applies the Kotlin Gradle plugin. If you use your own Gradle templates or EDM4U, check them for conflicting versions.
- **64-bit and IL2CPP only.** A build that also targets ARMv7 (32-bit) stops with a message, and Mono is not supported. See [Android requirements](index.md#android-requirements).

#### Renamed and removed types

Every Android Clipboard type moved from `JonghyunKim.NativeToolkit.Runtime.Clipboard` to `JonghyunKim.NativeToolkit.Runtime.Android.Clipboard`. `AndroidClipboardManager` keeps its name; the other types gained the `Android` prefix. The macOS Clipboard types (`Mac*`) did not change. The iOS Clipboard types (`Ios*`) moved to `JonghyunKim.NativeToolkit.Runtime.iOS.Clipboard` in 1.14.0 (see [Changes in 1.14.0](#changes-in-1140)).

| 1.12.0 | 1.13.0 |
| --- | --- |
| `ClipboardOperationResult` | `AndroidClipboardOperationResult` |
| `ClipboardReadStatus` | `AndroidClipboardReadStatus` |
| `ClipItem` | `AndroidClipItem` |
| `ClipContents` | `AndroidClipContents` |
| `ClipboardReadResult` | `AndroidClipboardReadResult` |
| `ClipDescriptionInfo` | `AndroidClipDescriptionInfo` |
| `ClipboardDescriptionResult` | `AndroidClipboardDescriptionResult` |
| `CopyPlainTextPayload` | `AndroidCopyPlainTextPayload` |
| `CopyHtmlTextPayload` | `AndroidCopyHtmlTextPayload` |
| `CopyUriPayload` | `AndroidCopyUriPayload` |
| `CopyMultipleTextPayload` | `AndroidCopyMultipleTextPayload` |
| `AndroidClipboardManager` | `AndroidClipboardManager` (namespace only) |

- **`AndroidClipboardJsonBuilder` was removed.** The manager no longer builds JSON: it passes the payload fields to the C ABI. If your code called the builder, pass the payload to the `AndroidClipboardManager` method instead. There is no replacement that returns the JSON string.

#### Behavior differences from 1.12.0

| Case | 1.12.0 | 1.13.0 |
| --- | --- | --- |
| When a copy or `Clear` takes effect | Queued to the Android main thread and run later | Runs inside the call: the clipboard has changed when the method returns. The result still arrives later through `ClipboardOperationCompleted`. Called on Unity's main thread, the call takes a little longer |
| A copy right after `StartObserving` | Raised `ClipboardChanged`: the start and the copy ran in order on the Android main thread | May not raise `ClipboardChanged`. Observing starts later, on the Android main thread, with no guarantee of when. Do not rely on a change made in the same frame as `StartObserving` |
| A call from a thread other than Unity's main thread | Refused: asynchronous operations failed with `<operation> could not be started.`, `Read` and `GetDescription` with `CLIPBOARD_BRIDGE_UNAVAILABLE` | Accepted. Results and events still arrive on Unity's main thread. `AndroidClipboardManager.Instance` creates a GameObject the first time, so get it on Unity's main thread first |
| No current Activity | The operation failed with `<operation> could not be started.` | No Activity is needed: the library uses the application context |
| The same operation called again before its result | The later call's callback could receive the earlier call's result | Each call receives its own result |
| A null string in a payload | Passed as the string `"null"` (`text = null` copied the text `null`) | Passed as `""`: `text` and list elements copy an empty string, a null `htmlText` fails with `Clipboard content is empty. Please provide text or HTML.`, and a null `uri` fails with `Invalid URI: ` |
| A null payload or `texts` | `NullReferenceException` | `ArgumentNullException` |
| U+0000 inside a string | Copied as is | The string is cut at the first U+0000 |
| Unpaired surrogates | Copied as is | Become U+FFFD, both when copying and when reading |
| The `CLIPBOARD_SECURITY` message | `Security restriction while accessing clipboard: <exception message>` | `Security restriction while accessing clipboard.` |
| Other failure messages (for example `CLIPBOARD_UNKNOWN`) | `Failed: <exception message>` | `Failed: <error name>`, for example `Failed: UNKNOWN` or `Failed: OUT_OF_MEMORY` |
| Running out of memory in `Read` or `GetDescription` | `CLIPBOARD_BRIDGE_UNAVAILABLE` with the exception message (`HasClip` returned `false`) | `CLIPBOARD_UNKNOWN` with `Failed: OUT_OF_MEMORY` (`HasClip` still returns `false`) |
| A call right after the app starts | No such state | Can fail with `<operation> could not be started.` (`CLIPBOARD_BRIDGE_UNAVAILABLE` for `Read` and `GetDescription`) until native-toolkit has initialized |
| The `StopObserving` result | Always success, reported after observing had stopped | Success when the stop was handed to the Android main thread, reported before it takes effect. Failure when it could not be handed over |
| Changes after `StopObserving` | Changes until the stop took effect on the Android main thread were still raised | No `ClipboardChanged` is raised after the call returns, even for a change already queued. Called from another thread, a change being raised on Unity's main thread at that moment can still reach its subscribers |
| Observing together with native-toolkit's Kotlin API in the same app | Separate: the bridge had its own monitor | Shared by the process. `StopObserving`, and destroying the manager while Unity observes, also stop the Kotlin API's observing. Changes observed for the Kotlin API reach `ClipboardChanged` only after Unity calls `StartObserving`. The Kotlin API's `stopObserving()` stops `ClipboardChanged` too |
| Results and changes around destroying the manager | A result queued before the manager was destroyed went to the destroyed manager's event | Goes to the manager alive when it is delivered (a new one if you created it again); dropped if there is none |
| The frame a result arrives in | Results in the Editor and failures found on the C# side could arrive in the same loop as the call | Always after the method returns: in the same frame when called from an `Update` that runs before the package's result queue, otherwise in the next frame |
| The Editor | `AndroidClipboardManager` existed only when the Android build target was selected | Exists in the Editor on every build target, and every call fails there (`<operation> could not be started.`, `CLIPBOARD_BRIDGE_UNAVAILABLE`, `HasClip` returns `false`) |
| `Initialize()` | Fetched the bridge again and replaced the listener | Registers the change listener once per process. Calling it again does nothing |
| Log level | `LogError` when the plugin instance or the current Activity was missing | `LogWarning` when the native library is not available |

### Setup

#### Import the namespace

`AndroidClipboardManager` is compiled into Android players and into the Editor (on every build target). Other players do not have it.

```csharp
// Guard: AndroidClipboardManager exists only in Android players and in the Editor.
#if UNITY_ANDROID || UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Clipboard;
#endif
```

Call sites in your own scripts (for example a MonoBehaviour that also runs in the Editor) should additionally exclude the Editor at the call site, since the native library only exists on an Android device:

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.CopyPlainText(new AndroidCopyPlainTextPayload { text = "Hello" });
#endif
```

#### Synchronous vs. asynchronous APIs

- `Read`, `HasClip`, and `GetDescription` are synchronous: they return their result directly and never raise `ClipboardOperationCompleted`.
- `CopyPlainText`, `CopyHtmlText`, `CopyUri`, `CopyMultipleText`, `Clear`, and `StopObserving` are asynchronous: they report their result through the `ClipboardOperationCompleted` event, followed by an optional per-call callback.
- `StartObserving` reports no result at all, on success or failure. See [Start / Stop Observing](#start--stop-observing).

#### content:// URIs (required for Copy URI and Copy Screenshot)

The clipboard API takes a URI string but has no built-in way to build one. Use the FileProvider bundled in the native-toolkit AAR (the same FileProvider used by the Share feature). It is declared in the AAR manifest as `${applicationId}.native_toolkit.share.fileprovider`; no additional manifest entry is required in your app.

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
private static string CreateContentUri(string path)
{
    using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
    using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
    using var file = new AndroidJavaObject("java.io.File", path);
    string authority = $"{Application.identifier}.native_toolkit.share.fileprovider";
    using var fileProvider = new AndroidJavaClass("androidx.core.content.FileProvider");
    using var uri = fileProvider.CallStatic<AndroidJavaObject>("getUriForFile", activity, authority, file);
    return uri.Call<string>("toString");
}
#endif
```

> **Note:** The FileProvider authority is built from `Application.identifier`. If your Gradle template applies an `applicationIdSuffix`, verify the authority matches the merged manifest; otherwise `getUriForFile` throws `IllegalArgumentException`.

---

### Copy Plain Text

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.CopyPlainText(new AndroidCopyPlainTextPayload
{
    text = "Hello from Unity Native Toolkit",
    label = "sample"
});
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopyPlainText.png" alt="Example_AndroidClipboardManager_CopyPlainText" width="400" />
</p>

---

### Copy Plain Text (Empty, Allowed)

A blank `text` value is explicitly accepted by the native layer and does not fail, unlike `CopyHtmlText`'s `htmlText`.

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.CopyPlainText(new AndroidCopyPlainTextPayload
{
    text = ""
});
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopyEmptyPlainText.png" alt="Example_AndroidClipboardManager_CopyEmptyPlainText" width="400" />
</p>

---

### Copy HTML Text

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.CopyHtmlText(new AndroidCopyHtmlTextPayload
{
    plainText = "Hello",
    htmlText = "<b>Hello</b>"
});
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopyHtmlText.png" alt="Example_AndroidClipboardManager_CopyHtmlText" width="400" />
</p>

---

### Copy HTML Text with Empty Plain Text Fallback

`plainText` may be blank; only a blank `htmlText` fails (see [Error Handling](#error-handling)).

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.CopyHtmlText(new AndroidCopyHtmlTextPayload
{
    plainText = "",
    htmlText = "<b>Html only</b>"
});
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopyHtmlEmptyPlainText.png" alt="Example_AndroidClipboardManager_CopyHtmlEmptyPlainText" width="400" />
</p>

---

### Copy URI

Copies a `content://` URI, for example a reference to an image or file. See [content:// URIs](#content-uris-required-for-copy-uri-and-copy-screenshot) above for how to build the URI string.

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
string path = Path.Combine(Application.persistentDataPath, "clipboard_sample.txt");
File.WriteAllText(path, "Clipboard sample file content");
string uri = CreateContentUri(path);

AndroidClipboardManager.Instance.CopyUri(new AndroidCopyUriPayload
{
    uri = uri
});
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopyUri.png" alt="Example_AndroidClipboardManager_CopyUri" width="400" />
</p>

> **Note:** Whether the receiving app can read the pasted `content://` URI depends on the device and the target app; a plain-text receiver will not resolve it.

---

### Copy Multiple Text

Copies multiple plain-text items as one clip. Individual empty strings inside `texts` are accepted; only an empty array fails (see [Error Handling](#error-handling)).

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.CopyMultipleText(new AndroidCopyMultipleTextPayload
{
    texts = new[] { "First", "", "Third" }
});
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopyMultipleText.png" alt="Example_AndroidClipboardManager_CopyMultipleText" width="400" />
</p>

---

### Copy Sensitive Text

Set `isSensitive` to request preview suppression in the system clipboard UI. This hint only takes effect on Android 13 (API 33) or later; on earlier versions the clip is copied normally without suppression.

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.CopyPlainText(new AndroidCopyPlainTextPayload
{
    text = "P@ssw0rd-sample",
    isSensitive = true
});
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopySensitiveText.png" alt="Example_AndroidClipboardManager_CopySensitiveText" width="400" />
</p>

---

### Game Use Cases

Typical in-game clipboard flows: sharing an invite code, letting a player paste a code they received, and copying a screenshot to share elsewhere.

#### Copy Invite Code

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.CopyPlainText(new AndroidCopyPlainTextPayload
{
    text = "NTK-7F3A-92QX",
    label = "invite code"
});
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopyInviteCode.png" alt="Example_AndroidClipboardManager_CopyInviteCode" width="400" />
</p>

#### Paste Code from Clipboard

Reads the clipboard synchronously and extracts the first item's plain text. This does not fall back to a coerced/best-effort text: a clip that holds only a `content://` URI (such as one produced by [Copy Screenshot](#copy-screenshot)) reports that no text item was found, rather than displaying the URI as if it were a pasted code.

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
var result = AndroidClipboardManager.Instance.Read();
switch (result.Status)
{
    case AndroidClipboardReadStatus.HasContent:
        string? code = ExtractFirstText(result.Contents!);
        // code is null when the clip holds no plain-text item (for example a URI-only clip).
        break;
    case AndroidClipboardReadStatus.Empty:
        // Clipboard is empty. This is a normal outcome, not a failure.
        break;
    default:
        // result.ErrorCode / result.ErrorMessage describe the failure.
        break;
}

static string? ExtractFirstText(AndroidClipContents contents)
{
    foreach (var item in contents.Items)
    {
        if (!string.IsNullOrEmpty(item.Text)) return item.Text;
    }
    return null;
}
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_PasteCode.png" alt="Example_AndroidClipboardManager_PasteCode" width="400" />
</p>

> **Security note:** Never log the pasted value; it may be a coupon code or other sensitive data. Log only `result.Status` and `result.ErrorCode`.

#### Copy Screenshot

Captures the current frame and copies it as a `content://` URI. `ScreenCapture.CaptureScreenshotAsTexture` requires the frame to be fully rendered, so the capture must run inside a coroutine after `WaitForEndOfFrame`. Always destroy the captured `Texture2D` once its PNG bytes have been written, or it leaks.

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
private IEnumerator CaptureAndCopyScreenshot()
{
    yield return new WaitForEndOfFrame();

    string uri;
    Texture2D? screenshot = null;
    try
    {
        screenshot = ScreenCapture.CaptureScreenshotAsTexture();
        byte[] png = screenshot.EncodeToPNG();
        string path = Path.Combine(Application.persistentDataPath, "clipboard_screenshot.png");
        File.WriteAllBytes(path, png);
        uri = CreateContentUri(path);
    }
    finally
    {
        if (screenshot != null) Destroy(screenshot);
    }

    AndroidClipboardManager.Instance.CopyUri(new AndroidCopyUriPayload
    {
        uri = uri,
        label = "screenshot"
    });
}
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopyScreenshot.png" alt="Example_AndroidClipboardManager_CopyScreenshot" width="400" />
</p>

> **Note:** Whether the receiving app can read the pasted screenshot depends on the device and the target app, as with any `content://` clip.

---

### Read Clipboard

Synchronous. Returns clip content, an empty result, or a failure — an empty clipboard is a normal outcome, distinct from a failed read.

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
var result = AndroidClipboardManager.Instance.Read();
switch (result.Status)
{
    case AndroidClipboardReadStatus.HasContent:
        AndroidClipContents contents = result.Contents!;
        // contents.Label, contents.MimeTypes, contents.Items (Text / HtmlText / Uri / CoercedText per item)
        break;
    case AndroidClipboardReadStatus.Empty:
        // Normal outcome, not a failure.
        break;
    default:
        // result.ErrorCode / result.ErrorMessage describe the failure.
        break;
}
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_ReadClipboard.png" alt="Example_AndroidClipboardManager_ReadClipboard" width="400" />
</p>

> **Security note:** Clipboard content may hold passwords or tokens. Log only `result.Status` and `result.ErrorCode`; never log the clip content itself.

---

### Has Clip

Synchronous. Returns `false` both when the clipboard is genuinely empty and when the check itself could not be performed; the two cases are indistinguishable from C#.

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
bool hasClip = AndroidClipboardManager.Instance.HasClip();
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_HasClip.png" alt="Example_AndroidClipboardManager_HasClip" width="400" />
</p>

---

### Get Description

Synchronous. Reads clipboard metadata (label, MIME types, styled-text flag, classification status) without touching the clip body.

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
var result = AndroidClipboardManager.Instance.GetDescription();
switch (result.Status)
{
    case AndroidClipboardReadStatus.HasContent:
        AndroidClipDescriptionInfo info = result.Description!;
        // info.Label, info.MimeTypes, info.IsStyledText, info.ClassificationStatus (null below API 31)
        break;
    case AndroidClipboardReadStatus.Empty:
        break;
    default:
        break;
}
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_GetDescription.png" alt="Example_AndroidClipboardManager_GetDescription" width="400" />
</p>

---

### Clear Clipboard

Asynchronous; reports through `ClipboardOperationCompleted`.

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.Clear();
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_ClearClipboard.png" alt="Example_AndroidClipboardManager_ClearClipboard" width="400" />
</p>

---

### Start / Stop Observing

`StartObserving` reports no result at all, on either success or failure — do not display it as a success. Clipboard changes while observing are delivered through the `ClipboardChanged` event (see [Receive Events](#receive-events)). A second call while already observing is a no-op on the native side. Observing starts a little later, on the Android main thread, with no guarantee of when: a change made right after `StartObserving` (for example in the same frame) may not raise `ClipboardChanged`. Observation is only reliable while the app is in the foreground (an Android 10+ platform restriction).

`StopObserving` is asynchronous like the other operations and reports through `ClipboardOperationCompleted`. Call it in `OnDisable` so observation does not continue after your screen is hidden. No `ClipboardChanged` is raised after `StopObserving` returns. Observing is shared with native-toolkit's Kotlin API in the same app, so `StopObserving` stops its observing too.

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
// Start: no result is reported. Change the clipboard afterward to verify via ClipboardChanged.
AndroidClipboardManager.Instance.StartObserving();

// Stop: reports through ClipboardOperationCompleted, like Clear.
AndroidClipboardManager.Instance.StopObserving();
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_StartObserving.png" alt="Example_AndroidClipboardManager_StartObserving" width="400" />
</p>

---

### Receive Events

Subscribe to events on `OnEnable` and unsubscribe on `OnDisable`. Also call `StopObserving` on `OnDisable` so a hidden screen does not keep observing.

```csharp
private void OnEnable()
{
#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidClipboardManager.Instance.ClipboardOperationCompleted += OnClipboardOperationCompleted;
    AndroidClipboardManager.Instance.ClipboardChanged += OnClipboardChanged;
#endif
}

private void OnDisable()
{
#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidClipboardManager.Instance.ClipboardOperationCompleted -= OnClipboardOperationCompleted;
    AndroidClipboardManager.Instance.ClipboardChanged -= OnClipboardChanged;
    AndroidClipboardManager.Instance.StopObserving();
#endif
}

#if UNITY_ANDROID && !UNITY_EDITOR
private void OnClipboardOperationCompleted(AndroidClipboardOperationResult result)
{
    string status = result.IsSuccess ? "Success" : "Failed";
    Debug.Log($"[event] {result.Operation}: {status}");
    if (!string.IsNullOrEmpty(result.ErrorMessage))
        Debug.LogError(result.ErrorMessage);
}

private void OnClipboardChanged()
{
    Debug.Log("[event] Clipboard changed");
}
#endif
```

`ClipboardOperationCompleted` always fires before any per-call callback passed to `CopyPlainText`, `CopyHtmlText`, `CopyUri`, `CopyMultipleText`, `Clear`, or `StopObserving`. If both a subscriber to the event and a per-call callback throw, each exception is caught independently — one throwing does not prevent the other from being invoked.

---

### Error Handling

All asynchronous operations report success or failure via `ClipboardOperationCompleted`. `ErrorMessage` is non-null only when `IsSuccess` is `false`.

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
// Blank HTML text fails: CLIPBOARD_EMPTY_CONTENT.
// ErrorMessage: "Clipboard content is empty. Please provide text or HTML."
AndroidClipboardManager.Instance.CopyHtmlText(new AndroidCopyHtmlTextPayload
{
    plainText = "Hello",
    htmlText = ""
});

// Empty items array fails: CLIPBOARD_EMPTY_ITEMS.
// ErrorMessage: "No items provided for clipboard copy."
AndroidClipboardManager.Instance.CopyMultipleText(new AndroidCopyMultipleTextPayload
{
    texts = Array.Empty<string>()
});

// Blank URI fails: CLIPBOARD_INVALID_URI.
AndroidClipboardManager.Instance.CopyUri(new AndroidCopyUriPayload
{
    uri = ""
});

// http:// scheme is rejected; only content:// and file:// URIs are accepted: CLIPBOARD_INVALID_URI.
// ErrorMessage starts with "Invalid URI:".
AndroidClipboardManager.Instance.CopyUri(new AndroidCopyUriPayload
{
    uri = "http://example.com/x"
});
#endif
```

The full set of stable error codes reported through `ErrorCode`:

| Error Code | Meaning |
| --- | --- |
| `CLIPBOARD_EMPTY_CONTENT` | `CopyHtmlText` was called with a blank `htmlText`. |
| `CLIPBOARD_EMPTY_ITEMS` | `CopyMultipleText` was called with an empty `texts` array. |
| `CLIPBOARD_INVALID_URI` | `CopyUri` was called with a blank or malformed URI, or one whose scheme is neither `content://` nor `file://`. |
| `CLIPBOARD_READ_NOT_ALLOWED` | The native layer refused a read (for example, a focus/permission restriction). |
| `CLIPBOARD_SECURITY` | The native layer denied the operation for a security reason. |
| `CLIPBOARD_UNAVAILABLE` | The system `ClipboardManager` could not be obtained. |
| `CLIPBOARD_UNKNOWN` | An unrecognized failure, including the native layer running out of memory (`Failed: OUT_OF_MEMORY`). |

`Read` and `GetDescription` can additionally fail with `CLIPBOARD_BRIDGE_UNAVAILABLE` when the native library could not be called (not running on Android, the native library is not available because it ships for ARM64 and x86_64 only, native-toolkit is not initialized yet right after the app starts, or the call threw an exception) — this is a Unity-side error code, not one reported by the native layer.

---

## iOS

### Changes in 1.14.0

Since 1.14.0 the iOS clipboard runs on native-toolkit's C ABI 2.0.0 (`ios-native-toolkit-capi-2.0.0.xcframework`) instead of the 1.x Unity bridge. The type names, the methods and events of `IosClipboardManager`, the `Operation*` constants, the content, scope, option and result types, the error codes and the error messages are unchanged. What you need to change, and what behaves differently from 1.13.0:

#### Updating your code

- Replace `using JonghyunKim.NativeToolkit.Runtime.Clipboard;` with `using JonghyunKim.NativeToolkit.Runtime.iOS.Clipboard;` in your iOS code, and change fully qualified names the same way. Keep the old line in macOS code: the macOS types (`Mac*`) did not move. The macOS types moved too in 1.15.0 (see [Changes in 1.15.0](#changes-in-1150)). A script that uses both needs both lines.
- Unity does not do this for you: the API Updater does not rewrite references to this package's types, so a script that still uses the 1.13.0 namespace fails to compile. Code inside `#if UNITY_IOS || UNITY_EDITOR` (as in the examples on this page) is also compiled in the Editor, so the errors appear as soon as Unity compiles your scripts.
- Data you saved with `[SerializeReference]` under the 1.13.0 namespace loads as the same type with its values: each moved type records its 1.13.0 namespace with `[MovedFrom]`.

#### Breaking changes shared by every iOS feature

- **The 1.x native libraries are no longer bundled.** `ios-native-toolkit-1.3.0.xcframework` and `unity-ios-native-toolkit-1.3.0.xcframework` were removed. The package ships `ios-native-toolkit-2.0.0.xcframework` and `ios-native-toolkit-capi-2.0.0.xcframework` (native-toolkit's C ABI 2.0.0). Code that called the 1.x Unity bridge (`UnityIosPlugin`) directly no longer works. An Xcode project exported with 1.13.0 cannot be appended to: the build stops while the project still references a 1.x XCFramework, so build into a new folder (Replace).
- **"Configure Xcode Project" is gone.** The menu Tools > Native Toolkit > iOS > Configure Xcode Project and its window were removed. Unity now links and embeds the XCFrameworks itself, as their `.meta` settings say. A step after the build checks the exported Xcode project and stops the build if one of them is missing.
- **iOS 18.0 or later.** The build stops with a message when Player Settings > Other Settings > Target minimum iOS Version (or the same setting in the active build profile) is below 18.0. native-toolkit 2.0.0 is built for iOS 18.0; on iOS 17 and earlier the app quits right after it starts. See [iOS requirements](index.md#ios-requirements).

#### Clipboard changes

- **`IosClipboardJsonBuilder` was removed.** In 1.13.0 the manager used it to build the JSON it sent to the bridge. In 1.14.0 the manager passes the content, scope and options to the C ABI directly. If your code called the builder (`BuildCopyJson`, `BuildReadJson` and the like), pass the same `IosClipboardContent`, `IosPasteboardScope`, `IosClipboardCopyOptions`, `IosClipboardLoadRequest` or `IosPasteboardCreationRequest` to the matching `IosClipboardManager` method instead. There is no replacement that returns the JSON string.

#### Behavior differences from 1.13.0

| Case | 1.13.0 | 1.14.0 |
| --- | --- | --- |
| `Domain` and `NativeCode` of a failure | Set for some failures the system reported. For example, after the user denied pasting, `LoadItem` failed with `NSItemProviderErrorDomain` and `-1200`, and `DetectValues` with `PBErrorDomain` and `13` | Always `null`: the C ABI reports an error number only. `Code` and `Message` are the same as in 1.13.0, so branch on `Code` |
| Log when a read operation (`Read`, `LoadItem` and the like) fails | `Debug.LogError` with `[IosClipboardJsonParser][ReadErrorInfo] errorCode: ...` | No log. If a test expects that log with `LogAssert.Expect`, remove the expectation |
| Log when the native library rejects a request before starting it (for example `CLIPBOARD_EMPTY_ITEMS`) | None for `Copy` and the other operations that report only success or failure; the `LogError` above for read operations | One `LogWarning` line, `[IosClipboardManager] <operation> rejected: <code>`, which holds no values. As in 1.13.0, the failure arrives on a later frame and the operation stays busy until then |
| U+0000 inside a value you copy (text, HTML, URL, `texts` elements) | The whole string reached the native library | The native library receives the string up to the first U+0000, and a warning that names no value is logged. A value that becomes empty fails as empty content (for example `CLIPBOARD_EMPTY_CONTENT`) |
| U+0000 inside a pasteboard name, a type identifier or an image file path | Passed on to the native layer | Fails with `CLIPBOARD_INVALID_REQUEST` (`The request is invalid.`) without calling the native library |
| U+0000 in text read from the pasteboard | Returned as U+0000 | Returned as U+FFFD |
| Other native code in the same app replaces the observation | The manager's observation stopped without notice, and the other code's changes did not reach `ClipboardChanged` | The manager's observation still stops without notice. When the other code observes through native-toolkit's C ABI, its changes reach `ClipboardChanged` while the manager is observing (from a successful `StartObserving` until the result of `StopObserving`). When it uses native-toolkit's Swift library directly, they do not, as in 1.13.0 |

Unchanged: the values, counts and order of results and change events that the package's tests check on the iOS simulator and a device (for example, the `CancelLoads` result arrives before the cancelled `LoadItem` result, and one `Copy` to a named pasteboard raises `ClipboardChanged` twice); `CLIPBOARD_BUSY` for a second call of a running operation; the main-thread requirement; `CLIPBOARD_BRIDGE_UNAVAILABLE` in the Editor.

### Setup

#### Import the namespace

`IosClipboardManager` compiles in iOS players and in the Editor on every build target. Calling it in the Editor does not crash: every call with valid arguments fails with `CLIPBOARD_BRIDGE_UNAVAILABLE` (`<operation> is only available on an iOS device.`) without calling the native library, so the same code can stay in a scene that also runs in the Editor.

```csharp
#if UNITY_IOS || UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Clipboard;
#endif
```

The native libraries require iOS 18.0 or later. See [iOS requirements](index.md#ios-requirements).

#### Every operation is asynchronous

There is no synchronous API on iOS. Each call takes an optional per-call callback and also raises an event that fires for every call of that kind.

| Method | Callback result | Event |
| --- | --- | --- |
| `Copy`, `Append`, `Clear`, `RemovePasteboard`, `CancelLoads`, `StartObserving`, `StopObserving` | `IosClipboardOperationResult` | `ClipboardOperationCompleted` |
| `Read` | `IosClipboardReadResult` | `ReadCompleted` |
| `ReadData` | `IosClipboardReadDataResult` | `ReadDataCompleted` |
| `GetSnapshot` | `IosClipboardSnapshotResult` | `SnapshotCompleted` |
| `CreatePasteboard` | `IosPasteboardScopeResult` | `PasteboardCreated` |
| `DetectPatterns` | `IosClipboardDetectedPatternsResult` | `PatternsDetected` |
| `DetectValues` | `IosClipboardDetectedValuesResult` | `ValuesDetected` |
| `LoadItem` | `IosClipboardLoadedItemResult` | `ItemLoaded` |
| `CheckForegroundChange` | `IosClipboardForegroundChangeResult` | `ForegroundChangeChecked` |

The events carry no way to tell which call they belong to. Use the per-call callback whenever a result must be matched to a specific request, and the events only for logging or shared UI. Every result exposes `IsSuccess` and, on failure, `Error` (an `IosClipboardErrorInfo` with `Code` and `Message`; its `Domain` and `NativeCode` are always `null` since 1.14.0).

#### Main thread only

Every public API must be called from the Unity main thread. A call from any other thread is rejected with `CLIPBOARD_MAIN_THREAD_REQUIRED` and never reaches the native layer.

#### One call per operation at a time

Calls are serialized per operation: a second `LoadItem` issued while the first is still running is rejected with `CLIPBOARD_BUSY`, while a `Read` and a `GetSnapshot` do run concurrently. See [Concurrency and Busy Rejection](#concurrency-and-busy-rejection).

#### Manager lifetime

`IosClipboardManager.Instance` creates the manager on first access. The native library needs no initialization. Destroying and recreating the manager during a run is not supported: once it has been destroyed, `IosClipboardManager.IsTerminated` is `true` and every API returns `CLIPBOARD_MANAGER_DESTROYED`.

---

### Pasteboard Scopes

Every operation runs against a scope. Passing `null` (the default for the `scope` parameter) means the general pasteboard.

| Scope | Factory | Notes |
| --- | --- | --- |
| General | `IosPasteboardScope.General` | The system pasteboard shared with other apps. |
| Named | `IosPasteboardScope.Named(name)` | An app-defined pasteboard. Create it once with `CreatePasteboard`. |
| Unique | `IosPasteboardScope.Unique(name)` | A pasteboard whose name the system generates; obtain the name from `CreatePasteboard`. |

`Named` and `Unique` throw `ArgumentException` when the name is blank, so validate user input before constructing a scope.

```csharp
#if UNITY_IOS || UNITY_EDITOR
private IosPasteboardScope _scope = IosPasteboardScope.General;

// Create a named pasteboard and keep it as the active scope.
IosClipboardManager.Instance.CreatePasteboard(
    IosPasteboardCreationRequest.Named("com.jonghyunkim.nativetoolkit.example.sample"),
    result =>
    {
        if (!result.IsSuccess || result.Scope == null)
        {
            Debug.LogError($"CreatePasteboard failed: {result.Error?.Code}");
            return;
        }

        _scope = result.Scope;
    });

// A system-named pasteboard: the name is only known from the result.
IosClipboardManager.Instance.CreatePasteboard(
    IosPasteboardCreationRequest.Unique,
    result => _scope = result.IsSuccess && result.Scope != null ? result.Scope : _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CreateNamedPasteboard.png" alt="Example_IosClipboardManager_CreateNamedPasteboard" width="400" />
</p>

A named or unique pasteboard is removed with `RemovePasteboard`. The general pasteboard cannot be removed; that call fails with `CLIPBOARD_CANNOT_REMOVE_GENERAL`.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.RemovePasteboard(_scope, result =>
{
    if (result.IsSuccess)
    {
        _scope = IosPasteboardScope.General;
    }
});
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_RemoveActivePasteboard.png" alt="Example_IosClipboardManager_RemoveActivePasteboard" width="400" />
</p>

> **Note:** Reading a named or unique pasteboard after `RemovePasteboard` fails with `CLIPBOARD_UNAVAILABLE`. Reading does not create the pasteboard again.

---

### Copy Plain Text

`Copy` replaces the whole pasteboard content. An empty string is accepted and clears the text item rather than failing.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.Copy(
    IosClipboardContent.PlainText("Hello 日本語 \U0001F680 テスト"),
    _scope,
    options: null,
    onResult: result =>
    {
        if (!result.IsSuccess)
        {
            Debug.LogError($"Copy failed: {result.Error?.Code}");
        }
    });
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyPlainText.png" alt="Example_IosClipboardManager_CopyPlainText" width="400" />
</p>

---

### Copy HTML Text

Writes a plain-text representation and an HTML representation as one item.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.Copy(
    IosClipboardContent.HtmlText("Hello", "<b>Hello</b>"),
    _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyHtmlText.png" alt="Example_IosClipboardManager_CopyHtmlText" width="400" />
</p>

---

### Copy URL

The string must be a valid URL; otherwise the native layer returns `CLIPBOARD_INVALID_URL`.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.Copy(IosClipboardContent.Url("https://unity.com"), _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyUrl.png" alt="Example_IosClipboardManager_CopyUrl" width="400" />
</p>

---

### Copy Image File

Copies an image by path. Unlike Android, no FileProvider is involved: any readable path works. A missing path fails with `CLIPBOARD_FILE_NOT_FOUND`.

```csharp
#if UNITY_IOS || UNITY_EDITOR
string path = Path.Combine(Application.persistentDataPath, "ios_clipboard_sample_image.png");
File.WriteAllBytes(path, pngBytes);

IosClipboardManager.Instance.Copy(IosClipboardContent.ImageFile(path), _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyImageFile.png" alt="Example_IosClipboardManager_CopyImageFile" width="400" />
</p>

---

### Copy Image Data

Copies encoded image bytes together with their uniform type identifier.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.Copy(
    IosClipboardContent.ImageData(pngBytes, "public.png"),
    _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyImageData.png" alt="Example_IosClipboardManager_CopyImageData" width="400" />
</p>

> **Note:** `LoadItem` with `IosClipboardLoadRequest.Image` re-encodes the image, so the byte count it returns does not match the bytes that were copied. Use [Read Data](#read-data) when the exact bytes matter.

---

### Copy Color

Components must be finite; `IosClipboardContent.Color` throws `ArgumentException` for `NaN` or infinity before any call is made. Finite values outside `0.0...1.0` do reach the native layer and fail there with `CLIPBOARD_INVALID_COLOR`.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.Copy(IosClipboardContent.Color(0.2, 0.4, 0.8, 1.0), _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyColor.png" alt="Example_IosClipboardManager_CopyColor" width="400" />
</p>

> **Note:** A copied color is not visible in a plain-text receiver. Confirm it with [Snapshot](#snapshot), whose `HasColors` becomes `true`.

---

### Copy Custom Data

Copies raw bytes under any valid uniform type identifier. An invalid identifier fails with `CLIPBOARD_INVALID_TYPE`.

```csharp
#if UNITY_IOS || UNITY_EDITOR
byte[] payload = new byte[64];
payload.AsSpan().Fill(0x41);

IosClipboardManager.Instance.Copy(
    IosClipboardContent.CustomData(payload, "public.data"),
    _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyCustomData.png" alt="Example_IosClipboardManager_CopyCustomData" width="400" />
</p>

---

### Copy Multiple Text

Writes one text item per array element. Individual elements may be empty, but an empty array fails with `CLIPBOARD_EMPTY_ITEMS`.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.Copy(
    IosClipboardContent.MultipleText(new[] { "First", string.Empty, "Third" }),
    _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyMultipleText.png" alt="Example_IosClipboardManager_CopyMultipleText" width="400" />
</p>

---

### Copy Multi Representation

Writes a single item that carries several representations, so a receiving app can pick the type it understands. An empty dictionary fails with `CLIPBOARD_EMPTY_ITEMS`.

```csharp
#if UNITY_IOS || UNITY_EDITOR
var representations = new Dictionary<string, byte[]>
{
    { "public.utf8-plain-text", Encoding.UTF8.GetBytes("LOCALONLY-0001") },
    { "com.jonghyunkim.nativetoolkit.example.custom", payload }
};

IosClipboardManager.Instance.Copy(
    IosClipboardContent.MultiRepresentation(representations),
    _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyMultiRepresentation.png" alt="Example_IosClipboardManager_CopyMultiRepresentation" width="400" />
</p>

---

### Copy Options: Local Only and Expiration

`IosClipboardCopyOptions` applies to `Copy` only; `Append` has no options parameter.

- `LocalOnly` asks the system not to hand the content to nearby devices via Universal Clipboard.
- `ExpirationDate` must be in the future, otherwise the native layer returns `CLIPBOARD_INVALID_EXPIRATION`.
- `IosClipboardCopyOptions.PrivacyPreservingDefault` is `localOnly: true` with no expiration.

```csharp
#if UNITY_IOS || UNITY_EDITOR
// Keep the content on this device only.
IosClipboardManager.Instance.Copy(
    IosClipboardContent.PlainText("LOCALONLY-0001"),
    _scope,
    IosClipboardCopyOptions.Create(localOnly: true));

// Drop the content after 30 seconds.
IosClipboardManager.Instance.Copy(
    IosClipboardContent.PlainText("Hello 日本語 \U0001F680 テスト"),
    _scope,
    IosClipboardCopyOptions.Create(localOnly: false, DateTime.UtcNow.AddSeconds(30)));
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyExpiring.png" alt="Example_IosClipboardManager_CopyExpiring" width="400" />
</p>

> **Note:** Whether `localOnly` actually suppresses transfer to a nearby device cannot be confirmed from a single device. Treat it as a request to the system, not as a guarantee this package verifies.

---

### Append

`Append` adds an item instead of replacing the content. It takes no options.

```csharp
#if UNITY_IOS || UNITY_EDITOR
// A unique suffix per call, so the appended items can be told apart on Read.
string marker = "APPENDED-MARKER-" + Guid.NewGuid().ToString("N").Substring(0, 8);

IosClipboardManager.Instance.Append(
    IosClipboardContent.PlainText(marker),
    _scope,
    result => Debug.Log($"Append: {result.IsSuccess}"));
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_AppendPlainText.png" alt="Example_IosClipboardManager_AppendPlainText" width="400" />
</p>

---

### Read

Reads every item with its type identifiers and, where available, the text and URL representations.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.Read(_scope, result =>
{
    if (!result.IsSuccess)
    {
        Debug.LogError($"Read failed: {result.Error?.Code}");
        return;
    }

    foreach (IosClipboardItem item in result.Items)
    {
        // item.TypeIdentifiers, item.Text, item.UrlString, item.ImageDataUtType
        Debug.Log($"types: {item.TypeIdentifiers.Count}, hasText: {item.Text != null}");
    }
});
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_Read.png" alt="Example_IosClipboardManager_Read" width="400" />
</p>

> **Note:** On the general pasteboard, iOS shows the system paste-permission prompt the first time an app reads content it did not write. `Read`, `ReadData`, `LoadItem`, and the detection APIs read content and can trigger it; `GetSnapshot` does not, because it only reports which types are present.

---

### Read Data

Returns the raw bytes stored under one uniform type identifier. When no item carries that type the call still succeeds with `HasData == false`.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.ReadData("public.png", _scope, result =>
{
    if (!result.IsSuccess)
    {
        Debug.LogError($"ReadData failed: {result.Error?.Code}");
        return;
    }

    if (!result.HasData)
    {
        Debug.Log("No item carries public.png");
        return;
    }

    byte[] data = result.Data!;
    Debug.Log($"utType: {result.UtType}, bytes: {result.ByteCount}");
});
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_ReadDataPng.png" alt="Example_IosClipboardManager_ReadDataPng" width="400" />
</p>

> **Note:** Data larger than 64 MiB is rejected with `CLIPBOARD_CONTENT_TOO_LARGE` before it is copied into managed memory.

---

### Snapshot

Reports what the pasteboard holds without reading the content: item count, the type identifiers, and the `HasStrings` / `HasUrls` / `HasImages` / `HasColors` flags. Passing `matchingTypes` additionally fills `MatchingItemIndexes` with the indexes of the items that carry one of those types; without it, `MatchingItemIndexes` is `null`.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.GetSnapshot(_scope, matchingTypes: null, result =>
{
    if (!result.IsSuccess || result.Snapshot == null) return;

    IosClipboardSnapshot snapshot = result.Snapshot;
    Debug.Log($"items: {snapshot.NumberOfItems}, strings: {snapshot.HasStrings}, " +
              $"urls: {snapshot.HasUrls}, images: {snapshot.HasImages}, colors: {snapshot.HasColors}");
});

// Restrict the query to specific types.
IosClipboardManager.Instance.GetSnapshot(
    _scope,
    new[] { "public.utf8-plain-text", "public.png" },
    result =>
    {
        IReadOnlyList<int>? matching = result.Snapshot?.MatchingItemIndexes;
        Debug.Log($"matching items: {matching?.Count ?? 0}");
    });
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_Snapshot.png" alt="Example_IosClipboardManager_Snapshot" width="400" />
</p>

---

### Load Item

`LoadItem` asks the system to materialize one item as text, a URL, an image, or a file. It is the only API that can hand back a file on disk.

| Request | Result `Kind` | Populated members |
| --- | --- | --- |
| `IosClipboardLoadRequest.Text` | `Text` | `Text` |
| `IosClipboardLoadRequest.Url` | `Url` | `UrlString` |
| `IosClipboardLoadRequest.Image` | `ImageData` | `Data`, `UtType` |
| `IosClipboardLoadRequest.File(utType)` | `File` | `Path`, `UtType` |

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.LoadItem(IosClipboardLoadRequest.Text, _scope, result =>
{
    if (!result.IsSuccess || result.Item == null)
    {
        Debug.LogError($"LoadItem failed: {result.Error?.Code}");
        return;
    }

    Debug.Log($"kind: {result.Item.Kind}, textLength: {result.Item.Text?.Length ?? 0}");
});
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_LoadText.png" alt="Example_IosClipboardManager_LoadText" width="400" />
</p>

**The file returned by a `File` request is owned by the caller.** The native layer copies the item into a per-request temporary directory and never deletes it, so the app must delete that directory once it is done.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.LoadItem(IosClipboardLoadRequest.File("public.data"), _scope, result =>
{
    if (!result.IsSuccess || result.Item?.Path == null) return;

    string path = result.Item.Path;
    try
    {
        long size = new FileInfo(path).Length;
        Debug.Log($"loaded file size: {size}");
    }
    finally
    {
        // Delete the request directory the native layer created for this call.
        string? directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
});
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_LoadFile.png" alt="Example_IosClipboardManager_LoadFile" width="400" />
</p>

---

### Cancel Loads

`CancelLoads` aborts the loads that are still running. A cancelled load reports `CLIPBOARD_CANCELLED`, which is a normal outcome and not an error to alert on.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.LoadItem(IosClipboardLoadRequest.Image, _scope, result =>
{
    if (!result.IsSuccess && result.Error?.Code == "CLIPBOARD_CANCELLED")
    {
        Debug.Log("The load was cancelled on purpose.");
        return;
    }
});

IosClipboardManager.Instance.CancelLoads();
#endif
```

---

### Detect Patterns

Reports which of the requested patterns occur in the pasteboard text, without returning the values themselves. An empty pattern array fails with `CLIPBOARD_EMPTY_PATTERNS`.

```csharp
#if UNITY_IOS || UNITY_EDITOR
private static readonly IosClipboardDetectionPattern[] AllPatterns =
{
    IosClipboardDetectionPattern.ProbableWebUrl,
    IosClipboardDetectionPattern.ProbableWebSearch,
    IosClipboardDetectionPattern.Number,
    IosClipboardDetectionPattern.Link,
    IosClipboardDetectionPattern.EmailAddress,
    IosClipboardDetectionPattern.PhoneNumber,
    IosClipboardDetectionPattern.PostalAddress,
    IosClipboardDetectionPattern.CalendarEvent,
    IosClipboardDetectionPattern.FlightNumber,
    IosClipboardDetectionPattern.MoneyAmount,
    IosClipboardDetectionPattern.ShipmentTrackingNumber
};

IosClipboardManager.Instance.DetectPatterns(AllPatterns, _scope, result =>
{
    if (!result.IsSuccess) return;

    foreach (IosClipboardDetectionPattern pattern in result.Patterns)
    {
        Debug.Log($"detected: {pattern}");
    }
});
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_DetectPatterns.png" alt="Example_IosClipboardManager_DetectPatterns" width="400" />
</p>

> **Note:** `Number` and `ProbableWebSearch` are reported only when the whole text is a number or a search term. They do not appear for text that merely contains a number alongside other patterns.

---

### Detect Values

Returns the detected values themselves, grouped by category.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.DetectValues(AllPatterns, _scope, result =>
{
    if (!result.IsSuccess || result.Values == null) return;

    IosClipboardDetectedValues values = result.Values;
    Debug.Log($"patterns: {values.DetectedPatterns.Count}, emails: {values.EmailAddresses.Count}, " +
              $"phones: {values.PhoneNumbers.Count}, addresses: {values.PostalAddresses.Count}, " +
              $"events: {values.CalendarEvents.Count}, flights: {values.FlightNumbers.Count}, " +
              $"money: {values.MoneyAmounts.Count}, shipments: {values.ShipmentTrackingNumbers.Count}, " +
              $"links: {values.Links.Count}");
});
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_DetectValues.png" alt="Example_IosClipboardManager_DetectValues" width="400" />
</p>

> **Note:** Detected values are user content. Log counts, not values.

---

### Observe Changes

`StartObserving` subscribes to the system change notification for a scope and reports the outcome through its own callback. Changes then arrive on `ClipboardChanged`.

`StartObserving` and `StopObserving` share one single-flight key, so only one of them can be in flight; calling the other one meanwhile is rejected with `CLIPBOARD_BUSY`. Calling `StartObserving` again while already observing replaces the current observation, because the native layer stops the previous one first. Observing a named pasteboard that does not exist fails with `CLIPBOARD_UNAVAILABLE`.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.StartObserving(
    _scope,
    onChanged: null,
    onStarted: result =>
    {
        if (!result.IsSuccess)
        {
            Debug.LogError($"StartObserving failed: {result.Error?.Code}");
        }
    });

// Stop when the screen goes away.
IosClipboardManager.Instance.StopObserving(result => Debug.Log($"StopObserving: {result.IsSuccess}"));
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_StartObserving.png" alt="Example_IosClipboardManager_StartObserving" width="400" />
</p>

> **Note:** One `Copy` can raise `ClipboardChanged` twice: first with no added types, then with the types it added. This was observed on a named pasteboard.

> **Note:** A failed `StartObserving` leaves the app not observing. The native layer stops the previous observation before it tries to start the new one, so there is nothing left running to stop.

---

### Check Foreground Change

The system only posts change notifications while the app is in the foreground. A copy made by another app while this app is in the background never reaches `ClipboardChanged`. `CheckForegroundChange` compares the pasteboard change count and reports whether the content changed since the last check, so call it when the app returns to the foreground.

```csharp
#if UNITY_IOS || UNITY_EDITOR
private void OnApplicationPause(bool paused)
{
    if (paused) return;

    IosClipboardManager.Instance.CheckForegroundChange(_scope, result =>
    {
        if (result.IsSuccess && result.Changed)
        {
            Debug.Log("The clipboard changed while the app was in the background.");
        }
    });
}
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CheckForegroundChange.png" alt="Example_IosClipboardManager_CheckForegroundChange" width="400" />
</p>

---

### Clear

Removes every item from the scope.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.Clear(_scope, result => Debug.Log($"Clear: {result.IsSuccess}"));
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_ClearActiveScope.png" alt="Example_IosClipboardManager_ClearActiveScope" width="400" />
</p>

---

### Concurrency and Busy Rejection

Only calls of the *same* operation are serialized. A second call of an operation that is still running is rejected immediately with `CLIPBOARD_BUSY`; the first call is unaffected and still completes normally. Different operations run concurrently, so results can arrive out of order.

```csharp
#if UNITY_IOS || UNITY_EDITOR
// The second LoadItem is rejected with CLIPBOARD_BUSY while the first is still running.
IosClipboardManager.Instance.LoadItem(IosClipboardLoadRequest.Text, _scope, first =>
    Debug.Log($"first: {first.IsSuccess}"));

IosClipboardManager.Instance.LoadItem(IosClipboardLoadRequest.Text, _scope, second =>
    Debug.Log($"second: {second.Error?.Code}"));  // CLIPBOARD_BUSY
#endif
```

Because a callback cannot be identified from the result alone, keep the identity of the call on the closure that issues it when several calls can be in flight:

```csharp
#if UNITY_IOS || UNITY_EDITOR
int sequence = ++_sequence;
IosClipboardManager.Instance.Read(_scope, result =>
    Debug.Log($"#{sequence} read: {result.IsSuccess}"));
#endif
```

---

### Receive Events

Subscribe in `OnEnable` and unsubscribe in `OnDisable`. Also stop observing in `OnDisable` so a hidden screen does not keep receiving changes.

```csharp
private void OnEnable()
{
#if UNITY_IOS || UNITY_EDITOR
    var manager = IosClipboardManager.Instance;
    manager.ClipboardOperationCompleted += OnClipboardOperationCompleted;
    manager.ClipboardChanged += OnClipboardChanged;
#endif
}

private void OnDisable()
{
#if UNITY_IOS || UNITY_EDITOR
    var manager = IosClipboardManager.Instance;
    manager.StopObserving();
    manager.ClipboardOperationCompleted -= OnClipboardOperationCompleted;
    manager.ClipboardChanged -= OnClipboardChanged;
#endif
}

#if UNITY_IOS || UNITY_EDITOR
private void OnClipboardOperationCompleted(IosClipboardOperationResult result)
{
    Debug.Log($"[event] {result.Operation}: {result.IsSuccess}, code: {result.Error?.Code}");
}

private void OnClipboardChanged(IosClipboardChangeEvent changeEvent)
{
    // Kind: Changed, ChangedDetectedOnForeground, Removed, or Unknown.
    Debug.Log($"[event] {changeEvent.Kind}, added: {changeEvent.TypesAdded.Count}, " +
              $"removed: {changeEvent.TypesRemoved.Count}");
}
#endif
```

`IosClipboardManager.OperationCopy`, `OperationAppend`, `OperationClear`, `OperationRemovePasteboard`, `OperationCancelLoads`, `OperationStartObserving`, and `OperationStopObserving` are the constants that appear in `IosClipboardOperationResult.Operation`.

> **Note:** For a change this app makes itself, the change notification can arrive before the copy's own callback. If both write to the same UI element, the event can overwrite the result of the copy that caused it.

---

### Error Handling

Every failure carries an `IosClipboardErrorInfo`. `Code` is stable and safe to branch on; `Message` is for logs. `Domain` and `NativeCode` are always `null` since 1.14.0: the native library reports an error number only.

```csharp
#if UNITY_IOS || UNITY_EDITOR
// Empty items array: CLIPBOARD_EMPTY_ITEMS.
IosClipboardManager.Instance.Copy(
    IosClipboardContent.MultipleText(Array.Empty<string>()),
    _scope,
    options: null,
    onResult: result => Debug.Log(result.Error?.Code));

// Missing file: CLIPBOARD_FILE_NOT_FOUND.
IosClipboardManager.Instance.Copy(
    IosClipboardContent.ImageFile("/nonexistent/ios-clipboard-missing.png"), _scope);

// Malformed uniform type identifier: CLIPBOARD_INVALID_TYPE.
IosClipboardManager.Instance.Copy(
    IosClipboardContent.CustomData(payload, "not a uti"), _scope);

// Malformed URL: CLIPBOARD_INVALID_URL.
IosClipboardManager.Instance.Copy(IosClipboardContent.Url("not a valid url"), _scope);

// Finite but outside 0.0...1.0: CLIPBOARD_INVALID_COLOR.
IosClipboardManager.Instance.Copy(IosClipboardContent.Color(1.5, 0.0, 0.0, 1.0), _scope);

// The general pasteboard cannot be removed: CLIPBOARD_CANNOT_REMOVE_GENERAL.
IosClipboardManager.Instance.RemovePasteboard(IosPasteboardScope.General);

// Empty pattern array: CLIPBOARD_EMPTY_PATTERNS, returned before the native layer is reached.
IosClipboardManager.Instance.DetectPatterns(
    Array.Empty<IosClipboardDetectionPattern>(), _scope);
#endif
```

Codes reported by the native layer:

| Error Code | Meaning |
| --- | --- |
| `CLIPBOARD_EMPTY_CONTENT` | Empty text, data, or representation value. |
| `CLIPBOARD_EMPTY_ITEMS` | An empty `texts` array or an empty representation dictionary. |
| `CLIPBOARD_EMPTY_PATTERNS` | No detection patterns were specified. |
| `CLIPBOARD_INVALID_URL` | The URL string could not be parsed. |
| `CLIPBOARD_INVALID_TYPE` | A `utType` or representation key is not a valid uniform type identifier. |
| `CLIPBOARD_INVALID_NAME` | The pasteboard name is not usable. |
| `CLIPBOARD_INVALID_COLOR` | A color component is outside `0.0...1.0`. |
| `CLIPBOARD_INVALID_IMAGE_DATA` | The image data could not be decoded. |
| `CLIPBOARD_INVALID_EXPIRATION` | `ExpirationDate` is not in the future. |
| `CLIPBOARD_INVALID_REQUEST` | The request itself was rejected. The individual reason is not reported. |
| `CLIPBOARD_CONTENT_TOO_LARGE` | The content exceeds the configured size limit (64 MiB). |
| `CLIPBOARD_FILE_NOT_FOUND` | The image file path does not exist. |
| `CLIPBOARD_IMAGE_LOAD_FAILED` | The image could not be read. |
| `CLIPBOARD_IMAGE_ENCODE_FAILED` | The pasted image could not be encoded. |
| `CLIPBOARD_UNAVAILABLE` | The requested pasteboard does not exist. |
| `CLIPBOARD_CANNOT_REMOVE_GENERAL` | `RemovePasteboard` was called with the general scope. |
| `CLIPBOARD_NO_MATCHING_ITEM` | No item matches the requested type. |
| `CLIPBOARD_LOAD_FAILED` | The item could not be loaded. |
| `CLIPBOARD_UNEXPECTED_TYPE` | The item could not be converted to the requested type. |
| `CLIPBOARD_FILE_COPY_FAILED` | The pasted file could not be copied to the temporary directory. |
| `CLIPBOARD_CANCELLED` | The load was cancelled. This is a normal outcome, not a failure to alert on. |
| `CLIPBOARD_TIMED_OUT` | Detection, an item load, or image coding exceeded its time limit. |
| `CLIPBOARD_DETECTION_FAILED` | Pattern detection failed in the system. |
| `CLIPBOARD_UNKNOWN` | An unclassified system error. |

Codes produced on the Unity side, before or instead of a native call:

| Error Code | Meaning |
| --- | --- |
| `CLIPBOARD_BUSY` | The same operation is already in progress. |
| `CLIPBOARD_BRIDGE_UNAVAILABLE` | Not running on an iOS device (this includes the Editor), or the call into the native library threw (`<operation> could not be started.`). |
| `CLIPBOARD_MAIN_THREAD_REQUIRED` | The API was called from a thread other than the Unity main thread. |
| `CLIPBOARD_MANAGER_DESTROYED` | The manager was destroyed; it cannot be recreated during the run. |
| `CLIPBOARD_INVALID_REQUEST` | A required argument was `null`, a pasteboard name, type identifier or image file path contains U+0000, or a detection pattern is not one of the defined values. |
| `CLIPBOARD_EMPTY_PATTERNS` | An empty pattern array, rejected before the native call. |
| `CLIPBOARD_CONTENT_TOO_LARGE` | `ReadData` returned more than 64 MiB. |
| `CLIPBOARD_UNKNOWN` | A result could not be read from the native library, or the `DetectValues` result could not be parsed. |

Some inputs never reach a result at all: they throw from the factory that builds them. Validate user input before constructing these.

| Factory | Exception |
| --- | --- |
| `IosPasteboardScope.Named` / `Unique`, `IosPasteboardCreationRequest.Named` | `ArgumentException` when the name is blank |
| `IosClipboardContent.Color` | `ArgumentException` when a component is `NaN` or infinity |
| Every other `IosClipboardContent` factory, `IosClipboardLoadRequest.File` | `ArgumentNullException` for a `null` argument |

## macOS

### Changes in 1.15.0

Since 1.15.0 the macOS clipboard runs on native-toolkit's C ABI 2.0.0 (`mac-native-toolkit-capi-2.0.0.xcframework`) instead of the 1.x Unity bridge. The type names, the methods and events of `MacClipboardManager`, their arguments and defaults, the content, scope, option and result types, and the `MacClipboardErrorCodes` numbers are unchanged. The namespace of the types changed. What you need to change, and what behaves differently from 1.14.0:

#### Updating your code

- Replace `using JonghyunKim.NativeToolkit.Runtime.Clipboard;` with `using JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard;` in your macOS code, and change fully qualified names the same way. The type names (`MacClipboardManager`, `MacClipboardContent` and so on) do not change.
- The old namespace `JonghyunKim.NativeToolkit.Runtime.Clipboard` still exists, so an old `using` line still compiles on every OS. The macOS clipboard types are no longer in it, though: code that uses the `Mac*` types with only the old line fails to compile, so add the new line (you can delete the old one). The same goes for the line you kept for macOS next to the Android, iOS or Windows line, as the 1.13.0 and 1.14.0 notes said.
- **`MacClipboardJsonBuilder` was removed.** In 1.14.0 the manager used it to build the JSON it sent to the bridge. In 1.15.0 the manager passes the content, scope and options to the C ABI directly. If your code called the builder (`BuildContentJson`, `BuildScopeJson` and the like), pass the same `MacClipboardContent`, `MacPasteboardScope`, `MacClipboardCopyOptions`, `MacPasteboardOwnership`, `MacPasteboardCreationRequest`, type list or `MacClipboardDetectionPattern` values to the matching `MacClipboardManager` method instead. There is no replacement that returns the JSON string.
- Unity does not do this for you: the API Updater does not rewrite references to this package's types, so a script that still uses the 1.14.0 namespace fails to compile. Code inside `#if UNITY_STANDALONE_OSX || UNITY_EDITOR` (as in the examples on this page) is also compiled in the Editor, so the errors appear as soon as Unity compiles your scripts. Code inside `#if UNITY_STANDALONE_OSX && !UNITY_EDITOR` is compiled only when you build the macOS Player, so its errors appear only then.

#### Breaking changes shared by every macOS feature

- **The 1.x native library is no longer bundled.** `UnityMacPlugin.framework` (the 1.x Unity bridge) was removed. The package ships `mac-native-toolkit-2.0.0.xcframework` and `mac-native-toolkit-capi-2.0.0.xcframework` (native-toolkit's C ABI 2.0.0). Code that called the 1.x bridge directly no longer works. Appending (Append) to an Xcode project that still references the 1.x library (`unity-mac-native-toolkit-1.3.0.xcframework`), such as one that 1.14.0's "Configure Xcode Project" was applied to, stops the build: build with Replace or into a new folder.
- **"Configure Xcode Project" is gone.** The menu Tools > Native Toolkit > macOS > Configure Xcode Project, its window and the public `MacFrameworkPatcher` were removed. On every export, a step after the build links and embeds the two libraries and prepares notifications (`Main.cpp`).
- **"Create Xcode Project" is required.** Build for macOS with Create Xcode Project turned on in the Build Profile (or Build Settings), and build the app from the exported Xcode project. In the macOS Editor, with it off, the build stops with a message at the start, even in an app that uses no macOS feature. So does a build that the Test Runner makes to run tests on a macOS Player (read from the code; not tried). The Windows Editor does not stop the build, but every macOS feature of the app it gives fails as unavailable (see [macOS requirements](index.md#macos-requirements)).
- **macOS 15.0 or later.** The build stops with a message when Player Settings > Other Settings > Minimum macOS Version (or the same setting in the active build profile) is below 15.0. See [macOS requirements](index.md#macos-requirements).

#### Behavior differences from 1.14.0

| Case | 1.14.0 | 1.15.0 |
| --- | --- | --- |
| The system could not detect the content (for example `DetectMetadata` on plain text) | Failed with `DetectionFailed` (1515) | Fails with `DetectionDenied` (1514), even though the user denied nothing. `DetectPatterns` and `DetectValues` also give 1514 when they fail for the same reason, but only `DetectMetadata` on plain text has been checked |
| `DetectPatterns` or `DetectValues` gets a value outside `MacClipboardDetectionPattern` (for example `(MacClipboardDetectionPattern)99`) | Failed with `BridgeUnavailable` (9002) | Fails with `InvalidRequest` (9005). As in 1.14.0, the native library is not called and the operation is not marked as in progress |
| A pasteboard name contains U+0000 (an operation given a scope such as `MacPasteboardScope.Named("a\0b")`, and `CreatePasteboard` with `MacPasteboardCreationRequest.Named("a\0b")`) | Accepted, with the part after U+0000 kept in the name | Fails with `InvalidPasteboardName` (1505). The native library is not called and the operation is not marked as in progress |
| A type in the `matchingTypes` of `Snapshot` contains U+0000 | Not checked | That type is left out of the filter. When no type is left, the pasteboard is inspected without a filter: `ItemTypes` and `ChangeCount` are returned, and `MatchingItemIndexes` is empty |
| `Message` of a failure (1501-1599) | Built by the native library; it could contain values such as an item index, a type identifier or a pasteboard name | A fixed English sentence per code (table below), with no values. `Code` is the same as in 1.14.0, so branch on `Code` |
| In one frame, observation of the same scope is restarted with `StartObserving` and then `CheckForegroundChange` is called | The restart reset the baseline change count to the current value first, so `Changed` was `false` | The check inside the restart runs later, so `Changed` can be `true` when the pasteboard changed after the previous baseline. Neither 1.14.0 nor 1.15.0 has been checked by running it |

The 1.15.0 messages:

| `Code` | `Message` |
| --- | --- |
| 1302 | `Bridge contract violation: A required argument was missing.` (same as 1.14.0) |
| 1501 | `No clipboard content was provided.` |
| 1502 | `A clipboard item has no representations.` |
| 1503 | `No detection patterns were specified.` |
| 1504 | `Invalid uniform type identifier.` |
| 1505 | `Invalid pasteboard name.` |
| 1506 | `Clipboard content is too large.` |
| 1507 | `Pasteboard is unavailable.` |
| 1508 | `Standard pasteboard cannot be released.` |
| 1509 | `The pasteboard rejected the write operation.` |
| 1510 | `The pasteboard rejected the append operation.` |
| 1511 | `Pasteboard ownership was lost. Append is only possible while this app owns the pasteboard.` |
| 1512 | `The type filter must not be empty. Pass nil to disable filtering.` |
| 1513 | `Pasteboard detection requires macOS 15.4 or later.` |
| 1514 | `The user denied access to the pasteboard contents.` (also when the user denied nothing) |
| 1515 | `Pasteboard detection failed.` |
| 1523 | `Invalid configuration.` |
| 1599 | `An unknown clipboard error occurred.` |
| 9005 (a value outside the patterns) | `patterns contain a value outside MacClipboardDetectionPattern.` |

On the first `StartObserving` and on a restart for a different scope, a change made before the new observation takes effect may not reach `ClipboardChanged`. A change made after it takes effect can reach it even when it happens before the start result arrives. 1.14.0 did not promise this either.

The 1.14.0 manual said that the catch-up is not collapsed (three changes in the background give three events). That was wrong: 1.14.0 also delivers one event when the app comes back, with the change count of the last change (checked for both 1.14.0 and 1.15.0 on macOS 15 and 26 virtual machines). A clipboard history feature sees only the last change made while the app was not in front.

Unchanged: the values, counts and order of results and events that the package's tests check on macOS 15 and 26 virtual machines, apart from change count values and the rows above. For example, a successful `Append` keeps the change count; `Read` of a released pasteboard succeeds with zero items; `ReadData` of a missing or invalid type succeeds with `Data == null`; an empty `matchingTypes` gives 1512; an observation interval out of range (0 included) gives 1523; a failed restart keeps the previous observation running. Also unchanged: `Busy` (9001) for a second call of a running operation (a call that fails the content check, such as `Copy` with zero items, stays in progress until its result arrives); the main-thread requirement (9003); `BridgeUnavailable` (9002) in the Editor; the 32 MiB limits (9007, 9006); a `ReadData` type is used up to its first U+0000; the `Message` of 9001-9007. Not checked in 1.15.0: `Read` of content over 32 MiB placed by another app (the path to 9006 is checked by the Editor tests), and handoff through Universal Clipboard (the direction in which `localOnly` is passed to the C ABI is checked by the Editor tests).

### Setup

#### Import the namespace

`MacClipboardManager` is compiled for the macOS player and in the Editor (`UNITY_STANDALONE_OSX || UNITY_EDITOR`), so the examples on this page also compile in the Editor, whatever the build target. Calling it in the Editor does not crash: every operation returns an immediate `BridgeUnavailable` (9002) failure without touching the native library, so the same code can stay in a scene that also runs in the Editor.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard;
#endif
```

The native layer targets macOS 15 or later. Three operations need macOS 15.4; see [Detect Patterns](#detect-patterns-1).

#### Every operation is asynchronous

There is no synchronous API on macOS. Each call takes an optional per-call callback and also raises an event that fires for every call of that kind.

| Method | Callback result | Event |
| --- | --- | --- |
| `Copy`, `Append` | `MacClipboardOwnershipResult` | `OwnershipChanged` |
| `Read` | `MacClipboardReadResult` | `ReadCompleted` |
| `ReadData` | `MacClipboardReadDataResult` | `ReadDataCompleted` |
| `Snapshot` | `MacClipboardSnapshotResult` | `SnapshotCompleted` |
| `Clear` | `MacClipboardChangeCountResult` | `ClearCompleted` |
| `CreatePasteboard` | `MacPasteboardScopeResult` | `PasteboardCreated` |
| `RemovePasteboard`, `StartObserving`, `StopObserving` | `MacClipboardOperationResult` | `ClipboardOperationCompleted` |
| `DetectPatterns` | `MacClipboardDetectedPatternsResult` | `PatternsDetected` |
| `DetectValues` | `MacClipboardDetectedValuesResult` | `ValuesDetected` |
| `DetectMetadata` | `MacClipboardDetectedMetadataResult` | `MetadataDetected` |
| `GetAccessBehavior` | `MacClipboardAccessBehaviorResult` | `AccessBehaviorChecked` |
| `CheckForegroundChange` | `MacClipboardForegroundChangeResult` | `ForegroundChangeChecked` |
| (observation) | `MacClipboardChangeEvent` | `ClipboardChanged` |

The events carry no way to tell which call they belong to. Use the per-call callback whenever a result must be matched to a specific request, and the events only for logging or shared UI. Every result exposes `IsSuccess` and, on failure, `Error` (a `MacClipboardErrorInfo` with an `int Code` and a `string Message`).

#### Main thread only

Every public API must be called from the Unity main thread. A call from any other thread is rejected with `MainThreadRequired` (9003) and never reaches the native layer. Callbacks and events are always delivered on the main thread, so Unity APIs can be used inside them directly.

#### One call per operation at a time

Calls are serialized per operation: a second `Read` issued while the first is still running is rejected with `Busy` (9001), while a `Read` and a `Snapshot` do run concurrently. `StartObserving` and `StopObserving` share a single key, so one cannot start while the other is pending.

#### Manager lifetime

`MacClipboardManager.Instance` creates the manager on first access, and the native layer is initialized on the first call. Destroying and recreating the manager during a run is not supported: once it has been destroyed, `MacClipboardManager.IsTerminated` is `true` and every API returns `ManagerDestroyed` (9004).

---

### Pasteboard Scopes

Every operation runs against a scope. Passing `null` (the default for the `scope` parameter) means the general pasteboard.

| Scope | Factory | Notes |
| --- | --- | --- |
| General | `MacPasteboardScope.General` | The system pasteboard shared with other apps. |
| Named | `MacPasteboardScope.Named(name)` | An app-defined pasteboard. Create it once with `CreatePasteboard`. |
| Unique | `MacPasteboardScope.Unique(name)` | A pasteboard whose name the system generates; obtain the name from `CreatePasteboard`. |

`Named` and `Unique` throw `ArgumentException` when the name is blank or whitespace only. The native layer would accept such a name and operate on an unintended pasteboard, so this check exists only in C#: validate user input before constructing a scope. A scope whose name contains U+0000 is not an exception but an `InvalidPasteboardName` (1505) failure.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
private MacPasteboardScope _scope = MacPasteboardScope.General;

// Create a named pasteboard and keep it as the active scope.
MacClipboardManager.Instance.CreatePasteboard(
    MacPasteboardCreationRequest.Named("com.jonghyunkim.nativetoolkit.example.sample"),
    result =>
    {
        if (!result.IsSuccess || result.Scope == null)
        {
            Debug.LogError($"CreatePasteboard failed: {result.Error?.Code}");
            return;
        }

        _scope = result.Scope;
    });

// A system-named pasteboard: the name is only known from the result.
MacClipboardManager.Instance.CreatePasteboard(
    MacPasteboardCreationRequest.Unique,
    result => _scope = result.IsSuccess && result.Scope != null ? result.Scope : _scope);
#endif
```

<p align="center">
    <img src="images/mac/clipboard/Example_MacClipboardManager_CreateNamedPasteboard.png" alt="Example_MacClipboardManager_CreateNamedPasteboard" width="800" />
</p>

A named or unique pasteboard is removed with `RemovePasteboard`.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.RemovePasteboard(_scope, result =>
{
    if (result.IsSuccess)
    {
        _scope = MacPasteboardScope.General;
    }
});
#endif
```

> **Note:** `RemovePasteboard` discards the contents rather than the name. Reading a removed scope succeeds and returns no items, so treat an empty read as "gone" rather than waiting for an error.

The standard pasteboards cannot be removed. `general`, `font`, `ruler`, `find` and `drag` all fail with `CannotReleaseStandardPasteboard` (1508), and the check is by name: passing one of those five names as a `Unique` scope fails the same way.

Named and unique pasteboards outlive the process on the pasteboard server. Remove a unique pasteboard explicitly when it is no longer needed, and do not place confidential data on a named one.

---

### Copy Plain Text

`Copy` replaces the whole pasteboard content and returns a `MacPasteboardOwnership` that [Append](#append-1) needs.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
private MacPasteboardOwnership? _ownership;

MacClipboardManager.Instance.Copy(
    MacClipboardContent.PlainText("Hello macOS clipboard"),
    _scope,
    options: null,
    onResult: result =>
    {
        if (!result.IsSuccess)
        {
            Debug.LogError($"Copy failed: {result.Error?.Code}");
            return;
        }

        _ownership = result.Ownership;
    });
#endif
```

---

### Copy HTML Text

One item can carry several representations. `Html` writes `public.html` and, when a fallback is given, `public.utf8-plain-text` in the same item, so an app that cannot take HTML still gets readable text.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.Copy(
    MacClipboardContent.Single(MacClipboardContentItem.Html("<b>Hello</b>", "Hello")),
    _scope,
    options: null,
    onResult: result => _ownership = result.IsSuccess ? result.Ownership : _ownership);
#endif
```

---

### Copy URL

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.Copy(
    MacClipboardContent.Single(MacClipboardContentItem.Url("https://unity.com")),
    _scope,
    options: null,
    onResult: result => _ownership = result.IsSuccess ? result.Ownership : _ownership);
#endif
```

---

### Copy Custom Data

Raw bytes under an app-defined uniform type identifier. Other apps will not recognise the type, which is the point: use it to move data between your own scenes or processes.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
byte[] payload = System.Text.Encoding.UTF8.GetBytes("{\"level\":12}");

MacClipboardManager.Instance.Copy(
    MacClipboardContent.Single(MacClipboardContentItem.Data(
        "com.jonghyunkim.nativetoolkit.example.custom", payload)),
    _scope,
    options: null,
    onResult: result => _ownership = result.IsSuccess ? result.Ownership : _ownership);
#endif
```

---

### Copy Multiple Items

`Multiple` writes several items in order. What a receiving app does with them is its own decision: a rich text view reads all of them, while a single-line field usually takes the first.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.Copy(
    MacClipboardContent.Multiple(new[]
    {
        MacClipboardContentItem.PlainText("Hello macOS clipboard"),
        MacClipboardContentItem.Url("https://unity.com"),
    }),
    _scope,
    options: null,
    onResult: result => _ownership = result.IsSuccess ? result.Ownership : _ownership);
#endif
```

---

### Copy Multi Representation

Several representations of the same thing in one item. The receiving app picks the type it prefers.

`MacClipboardContentItem` has no public constructor. `FromRepresentations` is the general factory: it takes a type-to-bytes map and puts every entry in one item, which is how you combine types the named factories do not cover.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
var representations = new Dictionary<string, byte[]>
{
    [MacClipboardTypes.PlainText] = System.Text.Encoding.UTF8.GetBytes("Hello"),
    [MacClipboardTypes.Html] = System.Text.Encoding.UTF8.GetBytes("<b>Hello</b>"),
};

MacClipboardManager.Instance.Copy(
    MacClipboardContent.Single(MacClipboardContentItem.FromRepresentations(representations)),
    _scope,
    options: null,
    onResult: result => _ownership = result.IsSuccess ? result.Ownership : _ownership);
#endif
```

---

### Copy Options: Local Only

`MacClipboardCopyOptions` controls whether the write is offered to the user's other Apple devices through Universal Clipboard.

| Option | Meaning |
| --- | --- |
| `MacClipboardCopyOptions.PrivacyPreservingDefault` | `localOnly: true`. The write stays on this Mac. |
| `MacClipboardCopyOptions.Create(false)` | The write is offered to nearby Apple devices signed in to the same Apple Account. |
| `null` | The system default. |

Both behaviours were confirmed on hardware with 1.14.0: with `localOnly: false` the text appears on a second device, and with `localOnly: true` that device keeps whatever it had. 1.15.0 has not been checked with a second device.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
// Keep an access token on this Mac only.
MacClipboardManager.Instance.Copy(
    MacClipboardContent.PlainText("Hello macOS clipboard (localOnly true, local)"),
    _scope,
    MacClipboardCopyOptions.PrivacyPreservingDefault,
    result => _ownership = result.IsSuccess ? result.Ownership : _ownership);

// Let an invite code reach the user's iPhone.
MacClipboardManager.Instance.Copy(
    MacClipboardContent.PlainText("Hello macOS clipboard (localOnly false, shared)"),
    _scope,
    MacClipboardCopyOptions.Create(false),
    result => _ownership = result.IsSuccess ? result.Ownership : _ownership);
#endif
```

---

### Append

`Append` adds items without clearing what is already there, and it needs the `MacPasteboardOwnership` returned by the preceding `Copy`.

Two properties of `Append` differ from the other write path and matter in practice:

- **Ownership is enforced.** If another app copies in between, the append fails with `OwnershipLost` (1511) instead of being silently ignored.
- **A successful append leaves the change count untouched**, so the same ownership stays valid for the next append.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
if (_ownership != null)
{
    MacClipboardManager.Instance.Append(
        MacClipboardContent.PlainText("Hello macOS clipboard"),
        _ownership,
        result =>
        {
            if (!result.IsSuccess)
            {
                // 1511: another app took the pasteboard. Copy again to regain ownership.
                Debug.LogError($"Append failed: {result.Error?.Code}");
                return;
            }

            _ownership = result.Ownership;
        });
}
#endif
```

---

### Read

`Read` returns every item with all of its representations, plus the change count at the time of the read.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.Read(_scope, result =>
{
    if (!result.IsSuccess || result.Contents == null)
    {
        Debug.LogError($"Read failed: {result.Error?.Code}");
        return;
    }

    MacClipboardReadContents contents = result.Contents;
    Debug.Log($"items: {contents.Items.Count}, changeCount: {contents.ChangeCount}");

    foreach (MacClipboardItem item in contents.Items)
    {
        if (item.Representations.TryGetValue(MacClipboardTypes.PlainText, out byte[] bytes))
        {
            string text = System.Text.Encoding.UTF8.GetString(bytes);
            // Use the text.
        }
    }
});
#endif
```

<p align="center">
    <img src="images/mac/clipboard/Example_MacClipboardManager_Read.png" alt="Example_MacClipboardManager_Read" width="800" />
</p>

> **Note:** What comes back is not a mirror of what was written. An app that copies rich text declares extra flavors of its own, so a single item can carry `public.rtf`, `public.utf8-plain-text` and `public.utf16-external-plain-text` at once. Ask for the type you need and ignore the rest; never branch on the number of representations or on an exact match with what you wrote.

---

### Read Data

`ReadData` returns the bytes for one type. A type that is absent, and a type identifier that is not valid at all, are both a **success with `Data == null`** rather than a failure, so check `Data`, not `IsSuccess`.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.ReadData(MacClipboardTypes.PlainText, _scope, result =>
{
    if (!result.IsSuccess)
    {
        Debug.LogError($"ReadData failed: {result.Error?.Code}");
        return;
    }

    if (result.Data == null)
    {
        // The pasteboard holds no plain text. This is not an error.
        return;
    }

    string text = System.Text.Encoding.UTF8.GetString(result.Data);
});
#endif
```

<p align="center">
    <img src="images/mac/clipboard/Example_MacClipboardManager_ReadData.png" alt="Example_MacClipboardManager_ReadData" width="800" />
</p>

An empty `utType` is different: it fails with `ContractViolation` (1302).

---

### Snapshot

`Snapshot` reports which types are present without reading any payload. Use it to decide whether a paste is worth doing before pulling the bytes.

`matchingTypes` does not filter the reported types; it only fills `MatchingItemIndexes` with the items that carry at least one of them.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.Snapshot(
    new[] { MacClipboardTypes.PlainText, MacClipboardTypes.Html },
    _scope,
    result =>
    {
        if (!result.IsSuccess || result.Snapshot == null)
        {
            Debug.LogError($"Snapshot failed: {result.Error?.Code}");
            return;
        }

        MacClipboardSnapshot snapshot = result.Snapshot;
        Debug.Log($"items: {snapshot.ItemTypes.Count}, " +
                  $"matching: {snapshot.MatchingItemIndexes.Count}, " +
                  $"changeCount: {snapshot.ChangeCount}");
    });
#endif
```

<p align="center">
    <img src="images/mac/clipboard/Example_MacClipboardManager_Snapshot.png" alt="Example_MacClipboardManager_Snapshot" width="800" />
</p>

Passing an empty array is not "no filter": it fails with `EmptyTypeFilter` (1512). Pass `null` for no filter.

> **Note:** Skipping the payload is an optimisation, not a privacy guarantee. Neither `Snapshot` nor the detection APIs promise that the user is never notified about clipboard access.

---

### Detect Patterns

`DetectPatterns` reports which kinds of content the pasteboard holds, without returning the values.

**These three APIs need macOS 15.4.** `DetectPatterns`, `DetectValues` and `DetectMetadata` all fail with `DetectionUnavailable` (1513) below that version.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.DetectPatterns(
    new[]
    {
        MacClipboardDetectionPattern.ProbableWebUrl,
        MacClipboardDetectionPattern.Links,
        MacClipboardDetectionPattern.EmailAddresses,
        MacClipboardDetectionPattern.PhoneNumbers,
    },
    _scope,
    result =>
    {
        if (!result.IsSuccess)
        {
            // 1513 on macOS earlier than 15.4.
            Debug.LogError($"DetectPatterns failed: {result.Error?.Code}");
            return;
        }

        foreach (MacClipboardDetectionPattern pattern in result.Patterns)
        {
            Debug.Log($"matched: {pattern}");
        }
    });
#endif
```

<p align="center">
    <img src="images/mac/clipboard/Example_MacClipboardManager_DetectPatterns.png" alt="Example_MacClipboardManager_DetectPatterns" width="800" />
</p>

The result is the subset of the requested patterns that matched. An empty collection is rejected with `EmptyDetectionPatterns` (1503).

`ProbableWebUrl`, `ProbableWebSearch` and `Number` classify the content as a whole, while the rest find items inside a longer text. A paragraph that contains a URL matches `Links` but does not match `Number`, even when it also contains digits.

---

### Detect Values

`DetectValues` returns the detected values themselves.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.DetectValues(
    new[] { MacClipboardDetectionPattern.Links, MacClipboardDetectionPattern.EmailAddresses },
    _scope,
    result =>
    {
        if (!result.IsSuccess || result.Values == null)
        {
            Debug.LogError($"DetectValues failed: {result.Error?.Code}");
            return;
        }

        MacClipboardDetectedValues values = result.Values;
        Debug.Log($"links: {values.Links.Count}, emails: {values.EmailAddresses.Count}");

        foreach (MacClipboardDetectedLink link in values.Links)
        {
            Debug.Log($"url: {link.Url}");
        }
    });
#endif
```

<p align="center">
    <img src="images/mac/clipboard/Example_MacClipboardManager_DetectValues.png" alt="Example_MacClipboardManager_DetectValues" width="800" />
</p>

Reading values can require the user's permission. When it is refused, the call fails with `DetectionDenied` (1514). Since 1.15.0, 1514 is also returned when the system could not detect the content (see [Detect Metadata](#detect-metadata)). No prompt appeared on the tested machines, whose access behaviour was `AlwaysAllow`, so handle 1514 defensively rather than assuming it cannot happen.

---

### Detect Metadata

`DetectMetadata` reports the content type without reading the payload.

**Plain text fails with `DetectionDenied` (1514)** (it was `DetectionFailed` (1515) in 1.14.0). The native layer cannot distinguish "there is nothing to report" from "the report could not be produced", so a plain text pasteboard, which is the common case, always takes the failure path. It is 1514 even though the user denied nothing. Treat 1514 here as "no metadata available" rather than as an error worth surfacing.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.DetectMetadata(_scope, result =>
{
    if (!result.IsSuccess || result.Metadata == null)
    {
        // 1514 for plain text, 1513 below macOS 15.4.
        return;
    }

    Debug.Log($"contentType: {result.Metadata.ContentTypeIdentifier}");
});
#endif
```

---

### Access Behavior

`GetAccessBehavior` reports how the system treats this app's reads of another app's clipboard.

| Value | Meaning |
| --- | --- |
| `Default` | The system default. |
| `Ask` | The user is prompted. |
| `AlwaysAllow` | Reads proceed without a prompt. |
| `AlwaysDeny` | Reads are refused. |
| `Unavailable` | macOS is earlier than 15.4. This is a success, not a failure. |

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.GetAccessBehavior(_scope, result =>
{
    if (!result.IsSuccess)
    {
        Debug.LogError($"GetAccessBehavior failed: {result.Error?.Code}");
        return;
    }

    if (result.Behavior == MacClipboardAccessBehavior.AlwaysDeny)
    {
        // Hide the paste button rather than letting it fail.
    }
});
#endif
```

<p align="center">
    <img src="images/mac/clipboard/Example_MacClipboardManager_GetAccessBehavior.png" alt="Example_MacClipboardManager_GetAccessBehavior" width="800" />
</p>

---

### Observe Changes

`StartObserving` polls the pasteboard and raises `onChanged` (and the `ClipboardChanged` event) whenever the change count moves.

`intervalSeconds` must satisfy `0 < interval <= 60`; anything else, including `NaN`, fails with `InvalidConfiguration` (1523). The default is 0.5 seconds.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.StartObserving(
    _scope,
    intervalSeconds: 0.5,
    onChanged: change =>
    {
        Debug.Log($"clipboard changed: {change.ChangeCount}");
    },
    onStarted: result =>
    {
        if (!result.IsSuccess)
        {
            Debug.LogError($"StartObserving failed: {result.Error?.Code}");
        }
    });
#endif
```

Calling `StartObserving` again replaces the registration rather than adding a second one; the previous `onChanged` stops being called. `StopObserving` is idempotent.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.StopObserving(result =>
{
    // Safe to call even when nothing is being observed.
});
#endif
```

Two behaviours are specific to macOS (checked on macOS 15 and 26 VMs):

- **Polling stops while the app is not frontmost and catches up when it returns.** A change made in another app is reported when the user comes back, not at the moment it happens.
- **The catch-up is collapsed.** However many changes are made while the app is in the background, one event arrives when it comes back, with the change count of the last change. The contents in between cannot be read, so a clipboard history feature sees only the last change made while the app was not in front.

> **Note:** A failed restart leaves the previous observation running. `StartObserving` validates the interval and resolves the scope before touching the existing observation, so a call that fails with 1523 has not stopped anything.

---

### Check Foreground Change

`CheckForegroundChange` answers "has the pasteboard changed since I last asked" without running a poll. The first call after a change returns `true`, and the next returns `false`.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.CheckForegroundChange(_scope, result =>
{
    if (result.IsSuccess && result.Changed)
    {
        // Refresh the paste button.
    }
});
#endif
```

<p align="center">
    <img src="images/mac/clipboard/Example_MacClipboardManager_CheckForegroundChange.png" alt="Example_MacClipboardManager_CheckForegroundChange" width="800" />
</p>

> **Do not combine this with observation.** The two share the same baseline change count. While `StartObserving` is running its polling updates that baseline first, so `CheckForegroundChange` returns `false` almost every time. Pick one: observation for a screen that stays open, `CheckForegroundChange` for a check on demand.

---

### Clear

`Clear` empties the scope and returns the new change count.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.Clear(_scope, result =>
{
    if (result.IsSuccess)
    {
        Debug.Log($"cleared, changeCount: {result.ChangeCount}");
    }
});
#endif
```

---

### Size Limits

Both directions are capped at 32 MiB.

| Limit | Constant | Failure |
| --- | --- | --- |
| Write | `MacClipboardLimits.MaxRequestBytes` | `RequestTooLarge` (9007), raised in C# before the native call |
| Read, per representation | `MacClipboardLimits.MaxResponseBytesPerRepresentation` | `ResponseParseFailed` (9006) |

The write limit is the sum of every representation of every item. The read limit applies to each representation on its own, so many small representations can total more than 32 MiB and still be read.

**The read limit applies to content another app put there, which your app does not control.** A pasteboard holding a very large image or text makes `Read` fail with 9006, which is the same code a genuinely malformed response produces. Treat 9006 on `Read` as "this pasteboard is not usable" rather than as a bug, and fall back to `Snapshot`, which does not read payloads.

#### Large single items are written lazily

A **single** item larger than 10 MiB takes a different path in the native layer: the pasteboard is given the types, and the bytes are supplied only when a reader asks for them.

- **A successful `Copy` therefore does not mean the paste will work.** If the process exits before anything reads the data, the bytes are gone.
- **Once anything has pasted it, the bytes are materialised and survive the process.**
- The trigger is "one item **and** more than 10 MiB". Several items take the normal path regardless of total size.

If a large payload must survive the app closing, split it across two items.

---

### App Sandbox

The clipboard needs no entitlement beyond `com.apple.security.app-sandbox` itself. With App Sandbox enabled, copying, reading, and creating and removing named and unique pasteboards all work, so a Mac App Store build loses no operation.

One unrelated trap is worth knowing: **a sandboxed player cannot write outside its container.** Passing `-logFile /tmp/player.log` makes the player exit at startup with `Unable to open log file, exiting.` Use a path under `~/Library/Containers/<bundle id>/Data/` instead. The same applies to save files and any other output your game writes by absolute path.

---

### Receive Events

Every operation raises an event in addition to its callback. Events are useful for logging and shared UI; they cannot be matched to a specific call.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
private void OnEnable()
{
    MacClipboardManager.Instance.OwnershipChanged += OnOwnershipChanged;
    MacClipboardManager.Instance.ReadCompleted += OnReadCompleted;
    MacClipboardManager.Instance.ClipboardChanged += OnClipboardChanged;
}

private void OnDisable()
{
    MacClipboardManager.Instance.OwnershipChanged -= OnOwnershipChanged;
    MacClipboardManager.Instance.ReadCompleted -= OnReadCompleted;
    MacClipboardManager.Instance.ClipboardChanged -= OnClipboardChanged;
}

private void OnOwnershipChanged(MacClipboardOwnershipResult result)
{
    Debug.Log($"{result.Operation}: {result.IsSuccess}");
}

private void OnReadCompleted(MacClipboardReadResult result) { }

private void OnClipboardChanged(MacClipboardChangeEvent change)
{
    Debug.Log($"changeCount: {change.ChangeCount}");
}
#endif
```

Unsubscribe in `OnDisable`. The manager outlives individual scenes, so a subscription left behind keeps a destroyed object alive.

---

### Error Handling

Every failure comes back as a result, not an exception. The only exception is `MacPasteboardScope.Named("")` and its siblings, which throw `ArgumentException` for a blank name.

| Code | Constant | When |
| --- | --- | --- |
| 1301 | `ParseFailed` | Not returned in 1.15.0 (the code for a JSON request the 1.x bridge could not parse). |
| 1302 | `ContractViolation` | A required native argument was empty, such as an empty `utType`. |
| 1501 | `EmptyContent` | The content had no items. |
| 1502 | `EmptyRepresentations` | An item had no representations. |
| 1503 | `EmptyDetectionPatterns` | An empty pattern collection was passed. |
| 1504 | `InvalidTypeIdentifier` | The uniform type identifier was rejected. |
| 1505 | `InvalidPasteboardName` | The pasteboard name was rejected, including a name that contains U+0000. |
| 1506 | `ContentTooLarge` | The native layer refused the payload size. |
| 1507 | `PasteboardUnavailable` | The pasteboard could not be read. |
| 1508 | `CannotReleaseStandardPasteboard` | `general`, `font`, `ruler`, `find` or `drag` was passed to `RemovePasteboard`. |
| 1509 | `WriteRejected` | The write was refused. |
| 1510 | `AppendRejected` | The append was refused. |
| 1511 | `OwnershipLost` | Another app took the pasteboard before the append. |
| 1512 | `EmptyTypeFilter` | An empty array was passed to `Snapshot`. |
| 1513 | `DetectionUnavailable` | macOS is earlier than 15.4. |
| 1514 | `DetectionDenied` | The user refused the read, or the system could not detect the content (such as plain text metadata). |
| 1515 | `DetectionFailed` | Detection failed for another reason. Plain text metadata is 1514 in 1.15.0. |
| 1523 | `InvalidConfiguration` | The observation interval was outside `0 < interval <= 60`. |
| 1599 | `Unknown` | Unclassified native failure. |
| 9001 | `Busy` | The same operation is already running. |
| 9002 | `BridgeUnavailable` | Called in the Editor or on another platform. |
| 9003 | `MainThreadRequired` | Called off the Unity main thread. |
| 9004 | `ManagerDestroyed` | The manager was destroyed. |
| 9005 | `InvalidRequest` | A required argument was null, or a value outside `MacClipboardDetectionPattern` was passed as a pattern. |
| 9006 | `ResponseParseFailed` | The response could not be parsed, including a representation over 32 MiB. |
| 9007 | `RequestTooLarge` | The payload exceeded 32 MiB. |

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.Read(_scope, result =>
{
    if (result.IsSuccess)
    {
        return;
    }

    switch (result.Error?.Code)
    {
        case MacClipboardErrorCodes.ResponseParseFailed:
            // Includes a pasteboard too large to read. Fall back to Snapshot.
            break;
        case MacClipboardErrorCodes.Busy:
            // A Read is already running; ignore this one.
            break;
        default:
            Debug.LogError($"Read failed: {result.Error?.Code}");
            break;
    }
});
#endif
```

> **Note:** `Error.Message` is a fixed English sentence per code and holds no values such as a pasteboard name (in 1.14.0 it was built by the native layer and could hold them). Branch on `Code`, and show your own wording for each `Code` when the text could reach a user-visible surface.

---

## Windows

### Changes in 1.12.0

Since 1.12.0 the Windows clipboard runs on the native-toolkit C ABI 2.0.0 (`windows-native-toolkit-capi-2.0.0.dll`). The methods, the events, the `Operation*` values, the result types, the error code values, `WindowsClipboardJsonBuilder`, the payload types and the threading rules are unchanged. What differs from 1.11.0:

- **Namespace.** `WindowsClipboardManager` and its result, payload and builder types are in `JonghyunKim.NativeToolkit.Runtime.Windows.Clipboard`. Replace `using JonghyunKim.NativeToolkit.Runtime.Clipboard;` in Windows code. The macOS types keep their namespace (they moved in 1.15.0; see [Changes in 1.15.0](#changes-in-1150)); the iOS types moved to `JonghyunKim.NativeToolkit.Runtime.iOS.Clipboard` in 1.14.0 (see [Changes in 1.14.0](#changes-in-1140)), and the Android types moved to `JonghyunKim.NativeToolkit.Runtime.Android.Clipboard` in 1.13.0 (see [Changes in 1.13.0](#changes-in-1130)).

| Case | 1.11.0 | 1.12.0 |
| --- | --- | --- |
| History `Timestamp` | 100-nanosecond precision | Millisecond precision (the lower digits are 0). It is still a FILETIME tick count |
| `BufferTooSmall` (7) from a read | Returned when the content kept changing size during the read | Not returned: a read takes one call |
| `ResultParseFailed` (1007) from history, format lists and availability | Returned for a malformed native reply | Not returned. A failure while copying out history items is `OutOfMemory` (8) or `Unknown` (19), delivered once |
| Unpaired surrogates in strings | Passed as UTF-16 | Sent as UTF-8; text read back carries U+FFFD |
| `CopyMultipleFormats` with two or more mistakes | The first mistake in element order | All base64 is checked first, then the flags, then the elements. Visible only when an earlier element is `InvalidData` or the flags are invalid: an invalid DIB followed by malformed base64 was `InvalidData` and is now `InvalidParameter` |
| The first shutdown attempt with a request waiting | Never completed at once; a drain followed, during which `Initialize` was refused with `ShuttingDown` | Waiting requests are delivered as `Canceled` inside the call, and the first attempt can complete. A history request that is already running keeps the close `Busy`, and the drain runs as before |
| A native library that cannot be loaded | `Unknown`, or an exception from some APIs | `BridgeUnavailable` (1001) |

### Setup

#### Import the namespace

`WindowsClipboardManager` compiles whenever the Windows standalone build target is selected, including in the Editor. Calling it in the Editor does not crash: every operation that needs the native layer returns an immediate `PlatformUnavailable` (1000) failure, so the same code can stay in a scene that also runs in the Editor.

```csharp
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Clipboard;
#endif
```

Clipboard history needs Windows 10 October 2018 Update or later, and the user has to have turned it on. History is queried rather than assumed; see [Clipboard History](#clipboard-history).

#### Initialize before anything else

Nothing works until `Initialize` has run. Every other API returns `NotInitialized` (2) before it.

```csharp
WindowsClipboardResult result = WindowsClipboardManager.Instance.Initialize();
if (!result.IsSuccess)
{
    Debug.LogError($"Initialize failed: {result.ErrorCode} {result.ErrorMessage}");
}
```

`Initialize` takes `enableChangeEvents` (default `true`). Passing `false` sets the clipboard up without registering the change listener, which is the cheaper option when `ClipboardChanged` is not needed. `Initialize` is idempotent: calling it again while the manager is already running returns success without touching the native layer.

#### Synchronous result, callback, and event

Windows differs from the other platforms here. Most operations **return their result synchronously**, and also accept an optional per-call callback, and also raise an event.

```csharp
WindowsClipboardResult returned = WindowsClipboardManager.Instance.CopyPlainText(
    "hello", onResult: r => Debug.Log($"callback: {r.IsSuccess}"));
```

The history operations are the exception: they are genuinely asynchronous, return a `uint` request id rather than a result, and deliver through the callback and the event.

| Method | Returns | Callback result | Event |
| --- | --- | --- | --- |
| `Initialize`, `Clear`, `CopyPlainText`, `CopyHtml`, `CopyFiles`, `CopyImage`, `CopyCustomFormat`, `CopyMultipleFormats`, `CancelRequest`, `SetHistoryEventsEnabled`, `ReserveDeferredFormats`, `RecoverDeferredState`, `TryShutdown` | `WindowsClipboardResult` | `WindowsClipboardResult` | `ClipboardOperationCompleted` |
| `ShutdownWithDrain` | `void` | `WindowsClipboardResult` | `ClipboardOperationCompleted` |
| `CanShutdownNow` | `WindowsClipboardFlagResult` | `WindowsClipboardFlagResult` | `FlagChecked` |
| `PastePlainText`, `PasteHtml`, `GetPreferredFormat` | `WindowsClipboardTextResult` | `WindowsClipboardTextResult` | `TextReadCompleted` |
| `PasteFiles`, `GetFormats` | `WindowsClipboardStringListResult` | `WindowsClipboardStringListResult` | `StringListReadCompleted` |
| `PasteImage`, `PasteCustomFormat` | `WindowsClipboardBytesResult` | `WindowsClipboardBytesResult` | `BytesReadCompleted` |
| `HasFormat` | `WindowsClipboardFormatPresenceResult` | `WindowsClipboardFormatPresenceResult` | `FormatPresenceChecked` |
| `GetHistory` | `uint` request id | `WindowsClipboardHistoryResult` | `HistoryReadCompleted` |
| `GetHistoryAvailability` | `uint` request id | `WindowsClipboardAvailabilityResult` | `HistoryAvailabilityChecked` |
| `RestoreHistoryItem`, `DeleteHistoryItem`, `ClearUnpinnedHistory` | `uint` request id | `WindowsClipboardResult` | `ClipboardOperationCompleted` |

Every result exposes `IsSuccess`, `Operation`, `ErrorCode` (a `WindowsClipboardErrorCode`) and `ErrorMessage`. The events carry no request id, so use the per-call callback whenever a result has to be matched to a specific request, and the events for logging or shared UI.

The callback and the event are raised **outside** the caller's stack, after the method has already returned. Do not rely on a callback having run by the next line.

#### Main thread only

Every public API must be called from the Unity main thread. A call from any other thread is rejected with `MainThreadRequired` (1002) and never reaches the native layer.

```csharp
await Task.Run(() =>
{
    // Returns MainThreadRequired. It does not throw, and it does not touch the clipboard.
    WindowsClipboardResult result = WindowsClipboardManager.Instance.CopyPlainText("from a worker");
});
```

#### Manager lifetime and shutdown

`WindowsClipboardManager.Instance` creates the manager on first access and survives scene changes. Two shutdown paths exist because the clipboard can be busy:

```csharp
// Tries once. Requests still waiting are delivered as Canceled; completed says whether it finished.
WindowsClipboardResult immediate = WindowsClipboardManager.Instance.TryShutdown(out bool completed);

// Cancels outstanding requests and finishes across the following frames.
WindowsClipboardManager.Instance.ShutdownWithDrain(result =>
    Debug.Log($"shutdown: {result.IsSuccess} {result.ErrorCode}"));
```

`CanShutdownNow` asks the same question without acting on it. While a drain runs, `Initialize` is refused with `ShuttingDown` (1011). Once the manager has been destroyed, `WindowsClipboardManager.IsTerminated` is `true` and every API is rejected.

A drain that runs out of its budget (60 frames or 2 seconds) ends with `ShutdownTimeout` (1006), and the manager stays in a failed shutdown: `Initialize` keeps answering `ShuttingDown`, and the native session is kept rather than abandoned. Call `ShutdownWithDrain` or `TryShutdown` again later; once a close succeeds, `Initialize` works again. This happens when a history request is still running under heavy load.

---

### Copy Plain Text

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardResult result = WindowsClipboardManager.Instance.CopyPlainText(
    "NativeToolkit clipboard sample 1");

if (!result.IsSuccess)
{
    Debug.LogError($"CopyPlainText failed: {result.ErrorCode} {result.ErrorMessage}");
}
#endif
```

An empty string is a valid clipboard payload and is written as one. `null` is rejected with `InvalidArgument` (1005).

### Copy HTML Text

`CopyHtml` writes the `HTML Format` clipboard format and, unless `plainText` is null, a plain-text copy alongside it so that applications which cannot take HTML still receive something.

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardResult result = WindowsClipboardManager.Instance.CopyHtml(
    "<b>Hello</b> from NativeToolkit",
    "Hello from NativeToolkit");
#endif
```

Passing `null` for `plainText` writes the HTML alone. A reader that only asks for text then finds the clipboard empty.

### Copy Files

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// Absolute paths to files that already exist on disk.
string[] paths = { firstExportPath, secondExportPath };

WindowsClipboardResult result = WindowsClipboardManager.Instance.CopyFiles(paths);
#endif
```

The paths are written as `CF_HDROP`, which is what File Explorer pastes. They must be absolute; the manager does not resolve relative paths. An empty list is rejected with `InvalidArgument` (1005).

### Copy Image

`CopyImage` takes a device-independent bitmap (`CF_DIB`) as raw bytes: a `BITMAPINFOHEADER` followed by the pixel data, without the 14-byte `BITMAPFILEHEADER` that a `.bmp` file starts with.

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
byte[] dib = BuildDib();   // BITMAPINFOHEADER + BGRA pixels
WindowsClipboardResult result = WindowsClipboardManager.Instance.CopyImage(dib);
#endif
```

### Copy Custom Format

A custom format is registered by name. Any application that knows the same name can read the bytes back.

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
byte[] payload = Encoding.UTF8.GetBytes("native-toolkit-sample-payload");

WindowsClipboardResult result = WindowsClipboardManager.Instance.CopyCustomFormat(
    "NativeToolkitSample", payload);
#endif
```

A blank format name is rejected with `InvalidArgument` (1005).

### Copy Multiple Formats

One clipboard write can carry several formats at once, which is how a paste target picks the richest one it understands.

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
var items = new List<WindowsClipboardFormatPayload>
{
    WindowsClipboardFormatPayload.Text("CF_UNICODETEXT", "NativeToolkit clipboard sample 1"),
    WindowsClipboardFormatPayload.Bytes("NativeToolkitSample", payload),
};

WindowsClipboardResult result = WindowsClipboardManager.Instance.CopyMultipleFormats(items);
#endif
```

Naming the same format twice is rejected with `InvalidArgument` (1005), and so is an empty list.

### Copy Options

Every copy method takes a `WindowsClipboardWriteOptions`, which asks Windows to keep the content out of places it would otherwise go.

| Option | Effect |
| --- | --- |
| `None` | Default placement |
| `ExcludeHistory` | Keeps the content out of the clipboard history (Win+V) |
| `ExcludeRoaming` | Keeps the content out of the cloud clipboard |
| `Sensitive` | Both, for content such as passwords |

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardManager.Instance.CopyPlainText(
    userPassword, WindowsClipboardWriteOptions.Sensitive);
#endif
```

> **Note:** these are markers the operating system honours. The copy itself succeeds whether or not history or cloud clipboard are enabled, and no result field reports that the marker was acted on.

---

### Paste Plain Text

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardTextResult result = WindowsClipboardManager.Instance.PastePlainText();

if (result.IsSuccess && !result.IsEmpty)
{
    Debug.Log($"pasted {result.Text.Length} characters");
}
#endif
```

**An empty clipboard is a successful read, not a failure.** `IsSuccess` is `true`, `IsEmpty` is `true`, and `Text` is null. That is a different state from a clipboard holding an empty string, where `IsEmpty` is `false` and `Text` is `""`. Treating both as "nothing there" loses the difference.

### Paste HTML Text

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardTextResult result = WindowsClipboardManager.Instance.PasteHtml();
#endif
```

Returns the `HTML Format` payload. A clipboard holding only plain text reads as empty here rather than as a failure.

### Paste Files

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardStringListResult result = WindowsClipboardManager.Instance.PasteFiles();

if (result.IsSuccess)
{
    foreach (string path in result.Values)
    {
        Debug.Log(path);
    }
}
#endif
```

### Paste Image

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardBytesResult result = WindowsClipboardManager.Instance.PasteImage();

if (result.IsSuccess && !result.IsEmpty)
{
    Debug.Log($"{result.Data.Length} bytes of DIB");
}
#endif
```

The bytes come back in the same `CF_DIB` shape `CopyImage` takes, without a `BITMAPFILEHEADER`.

### Paste Custom Format

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardBytesResult result =
    WindowsClipboardManager.Instance.PasteCustomFormat("NativeToolkitSample");
#endif
```

A format name that no application has placed reads as an empty success, not as a failure.

---

### Inspect the Clipboard

Three operations answer what is on the clipboard without taking it.

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardStringListResult formats = WindowsClipboardManager.Instance.GetFormats();
Debug.Log($"{formats.Values.Count} formats available");
#endif
```

<p align="center">
    <img src="images/windows/clipboard/Example_WindowsClipboardManager_GetFormats.png" alt="Example_WindowsClipboardManager_GetFormats" width="800" />
</p>

`GetPreferredFormat` names the one a paste target would normally choose.

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardTextResult preferred = WindowsClipboardManager.Instance.GetPreferredFormat();
#endif
```

<p align="center">
    <img src="images/windows/clipboard/Example_WindowsClipboardManager_GetPreferredFormat.png" alt="Example_WindowsClipboardManager_GetPreferredFormat" width="800" />
</p>

An empty clipboard returns an empty string here rather than an `Empty` error.

`HasFormat` answers for one format by name.

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardFormatPresenceResult presence =
    WindowsClipboardManager.Instance.HasFormat("CF_UNICODETEXT");

Debug.Log($"present: {presence.Value}");
#endif
```

`Value` is independent of `IsSuccess`: a successful check of an absent format is `IsSuccess == true` with `Value == false`.

---

### Deferred Rendering

Large payloads do not have to be built at copy time. `ReserveDeferredFormats` claims the formats and hands Windows a provider per format, which runs only if something actually asks for that format.

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
var providers = new Dictionary<string, Func<byte[]>>
{
    ["CF_UNICODETEXT"] = () => Encoding.Unicode.GetBytes(BuildLargeText()),
    ["CF_DIB"] = () => BuildScreenshotDib(),
};

WindowsClipboardResult result =
    WindowsClipboardManager.Instance.ReserveDeferredFormats(providers);
#endif
```

Two rules decide whether this works:

- **A provider must not touch any Unity API.** It can be called on a thread Unity does not own, and while the manager is shutting down. Build the bytes from data captured beforehand.
- **Each provider is called at most once per format.** Windows asks for the size first and the content second, and the manager caches the first answer so the provider does not run twice.

If a reservation is left half-applied, `RecoverDeferredState` clears it. The shutdown drain calls it on its own; call it directly only when a reservation failed and the clipboard has to be usable again immediately.

---

### Clipboard History

History is the Win+V list. It is a Windows feature the user can switch off, so every history call can come back saying it is unavailable.

#### Availability

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardManager.Instance.GetHistoryAvailability(result =>
{
    if (!result.IsSuccess) return;
    Debug.Log($"history: {result.HistoryEnabled}, cloud: {result.RoamingEnabled}");
});
#endif
```

<p align="center">
    <img src="images/windows/clipboard/Example_WindowsClipboardManager_GetHistoryAvailability.png" alt="Example_WindowsClipboardManager_GetHistoryAvailability" width="800" />
</p>

#### Read

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
uint requestId = WindowsClipboardManager.Instance.GetHistory(result =>
{
    if (result.ErrorCode == WindowsClipboardErrorCode.HistoryDisabled)
    {
        Debug.Log("the user has clipboard history turned off");
        return;
    }

    foreach (WindowsClipboardHistoryItem item in result.Items)
    {
        Debug.Log($"{item.Id}: {item.Text?.Length ?? 0} characters");
    }
});
#endif
```

<p align="center">
    <img src="images/windows/clipboard/Example_WindowsClipboardManager_GetHistory.png" alt="Example_WindowsClipboardManager_GetHistory" width="800" />
</p>

The returned `requestId` is what `CancelRequest` takes. Items are newest first, and each carries an `Id` that the restore and delete operations use.

#### Restore, Delete, Clear

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardManager.Instance.RestoreHistoryItem(itemId, result =>
    Debug.Log($"restore: {result.IsSuccess} {result.ErrorCode}"));

WindowsClipboardManager.Instance.DeleteHistoryItem(itemId, result =>
    Debug.Log($"delete: {result.IsSuccess} {result.ErrorCode}"));

WindowsClipboardManager.Instance.ClearUnpinnedHistory(result =>
    Debug.Log($"clear: {result.IsSuccess} {result.ErrorCode}"));
#endif
```

Restoring puts the item back on the clipboard as the current content. An id that no longer exists comes back as `ItemDeleted` (11); a blank id is `InvalidArgument` (1005).

**Restore needs the foreground window.** Windows refuses it for a background application with `NotForeground` (17), so the game window has to be the active one at the moment of the call.

#### Cancel a Request

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
uint requestId = WindowsClipboardManager.Instance.GetHistory(HandleHistory);
WindowsClipboardManager.Instance.CancelRequest(requestId);
#endif
```

The cancelled request still completes, with `Canceled` (15). Cancelling an id that has already finished is rejected with `InvalidArgument` (1005).

#### History Events

`HistoryChanged`, `HistoryEnabledChanged` and `RoamingEnabledChanged` are off until asked for.

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardManager.Instance.SetHistoryEventsEnabled(true);
#endif
```

> **Note:** turn these off before changing the Windows history setting. A failed stop makes `MonitorRegisterFailed` (12) stick, and every later start is refused until the manager is reinitialized.

---

### Awaitable Versions

The five history operations also exist as `Awaitable` methods, for code that reads better in a straight line.

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardHistoryResult result =
    await WindowsClipboardManager.Instance.GetHistoryAsync(destroyCancellationToken);

if (result.ErrorCode == WindowsClipboardErrorCode.Canceled) return;

Debug.Log($"{result.Items.Count} items");
#endif
```

**Cancellation does not throw.** The await completes with `ErrorCode == Canceled` instead of raising `OperationCanceledException`, so the result type is the same whatever happens. Check for `Canceled` and return: a continuation that runs past a cancelled call can touch a destroyed `VisualElement`, which compiles and then fails at runtime.

---

### Receive Events

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
private void OnEnable()
{
    WindowsClipboardManager manager = WindowsClipboardManager.Instance;
    manager.ClipboardOperationCompleted += OnOperationCompleted;
    manager.TextReadCompleted += OnTextRead;
    manager.ClipboardChanged += OnClipboardChanged;
}

private void OnDisable()
{
    if (WindowsClipboardManager.IsTerminated) return;

    WindowsClipboardManager manager = WindowsClipboardManager.Instance;
    manager.ClipboardOperationCompleted -= OnOperationCompleted;
    manager.TextReadCompleted -= OnTextRead;
    manager.ClipboardChanged -= OnClipboardChanged;
}

private void OnClipboardChanged() => Debug.Log("the clipboard content changed");
#endif
```

`ClipboardChanged` fires for the application's own writes as well as for other applications', so a handler that reacts by copying will loop.

The `IsTerminated` check matters at quit: `Instance` builds a manager when none exists, and the manager is destroyed before the scene objects are, so an unguarded teardown creates one last object purely to unsubscribe from it.

---

### Clear

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardResult result = WindowsClipboardManager.Instance.Clear();
#endif
```

Empties the clipboard for every format at once. A read after this is an empty success.

---

### Error Handling

`ErrorCode` is a `WindowsClipboardErrorCode`. The ones a caller normally handles:

| Code | Value | Meaning |
| --- | --- | --- |
| `NotInitialized` | 2 | `Initialize` has not run |
| `Busy` | 3 | Another application holds the clipboard; retrying usually works |
| `FormatUnavailable` | 5 | The format asked for is not on the clipboard |
| `AccessDenied` | 9 | Windows refused the clipboard to this process |
| `HistoryDisabled` | 10 | The user has clipboard history turned off |
| `ItemDeleted` | 11 | The history item is gone |
| `Canceled` | 15 | `CancelRequest`, or a cancelled `Awaitable` |
| `NotForeground` | 17 | Restore needs the application to be in front |
| `PlatformUnavailable` | 1000 | Running in the Editor, or on another platform |
| `BridgeUnavailable` | 1001 | The native library is missing, cannot be loaded, or is not C ABI 2.x (`Initialize`) |
| `MainThreadRequired` | 1002 | Called from a thread other than Unity's main thread |
| `InvalidArgument` | 1005 | Null text, an empty list, a blank name, a duplicate format |
| `ShutdownTimeout` | 1006 | A shutdown drain ran out of its budget; see [Manager lifetime and shutdown](#manager-lifetime-and-shutdown) |
| `ShuttingDown` | 1011 | A shutdown drain is running |

**A failed call does not throw.** Every operation reports through its result, so a `try/catch` around clipboard code catches nothing the clipboard produces.

> **Note:** `ErrorMessage` is composed for diagnostics and can name a format or a path. Log `ErrorCode` and your own wording rather than the raw message when the text could reach a user-visible surface.
