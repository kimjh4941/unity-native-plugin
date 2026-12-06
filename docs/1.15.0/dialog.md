# Dialog

Language:

- English (this page)
- 日本語: [dialog.ja.md](dialog.ja.md)
- 한국어: [dialog.ko.md](dialog.ko.md)

← [Back to manual top](index.md)

---

## Table of Contents

- [Android](#android)
  - [Changes in 1.13.0](#changes-in-1130)
  - [AndroidDialogManager](#androiddialogmanager)
- [iOS](#ios)
  - [Changes in 1.14.0](#changes-in-1140)
  - [IosDialogManager](#iosdialogmanager)
- [Windows](#windows)
  - [Changes in 1.12.0](#changes-in-1120)
  - [WindowsDialogManager](#windowsdialogmanager)
- [macOS](#macos)
  - [Changes in 1.15.0](#changes-in-1150)
  - [MacDialogManager](#macdialogmanager)

---

## Android

### Changes in 1.13.0

Since 1.13.0 the Android dialogs run on native-toolkit's C ABI 2.0.0 (`libntk.so`). The methods, the events, their parameters and the default values are unchanged. What differs from 1.12.0:

#### Updating your code

- Replace `using JonghyunKim.NativeToolkit.Runtime.Dialog;` with `using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;` in your Android code. Keep the old line in macOS code: its types did not move. The macOS types moved too in 1.15.0 (see [Changes in 1.15.0](#changes-in-1150)). The iOS types moved in 1.14.0 (see [Changes in 1.14.0](#changes-in-1140)).
- No Dialog type was renamed, so the `using` line above is the only edit your code needs. Unity does not do this for you: the API Updater does not rewrite references to this package's types, so a script that still uses the 1.12.0 names fails to compile. Code inside `#if UNITY_ANDROID && !UNITY_EDITOR` (as in the examples on this page) is not compiled in the Editor, so the errors appear only when you build the Android player.

#### Breaking changes shared by every Android feature

- **The 1.x native libraries are no longer bundled.** `android-native-toolkit-1.3.0.aar` and `unity-android-native-toolkit-1.3.0.aar` were removed. The package ships `android-native-toolkit-2.0.0.aar` and `android-native-toolkit-capi-2.0.0.aar` (native-toolkit's C ABI 2.0.0). Code that called their classes (`android.unity.*`, `android.library.*`) directly no longer works.
- **"Configure Gradle Project" is gone.** The menu Tools > Native Toolkit > Android > Configure Gradle Project and its window were removed. The build now adds the runtime dependencies to `unityLibrary/build.gradle` itself (7 libraries, including `kotlin-stdlib` 2.2.21 and `kotlinx-coroutines-core` 1.9.0) and no longer applies the Kotlin Gradle plugin. If you use your own Gradle templates or EDM4U, check them for conflicting versions.
- **64-bit and IL2CPP only.** A build that also targets ARMv7 (32-bit) stops with a message, and Mono is not supported. See [Android requirements](index.md#android-requirements).

#### Differences in the dialogs

| Case | 1.12.0 | 1.13.0 |
| --- | --- | --- |
| A single or multiple choice dialog closed by Back or an outside tap | `checkedItem` / `checkedItems` held the selection at that moment | Both are `null`. `buttonText = "Cancel"`, `isSuccess = true` and `errorMessage = ""` are unchanged |
| `checkedItem` below -1, or not less than the number of items | The dialog showed with nothing selected, and the positive button returned the value as passed | No dialog; the event reports `"checkedItem is out of range."` at once, in the Editor too. `-1` (nothing selected) still works |
| `checkedItems` longer than the items | Returned at the length passed | Cut to the number of items |
| `checkedItems` shorter than the items | Not supported (expected to throw on the Android main thread and end the app) | Padded with `false` |
| A `null` item in `singleChoiceItems` / `multiChoiceItems` | Passed to Android, where it could end the app. The Editor let it through with a warning only | No dialog; the event reports `"singleChoiceItems cannot contain null."` / `"multiChoiceItems cannot contain null."` at once, in the Editor too |
| U+0000 inside a string | Passed through | The string ends there |
| Unpaired surrogates in strings | Passed through | Replaced with U+FFFD, both in the strings you pass and in the strings that come back |
| Called while the app is not in the foreground | `"Failed to <method>: <exception message>"` | `"Failed to <method>: the app is not in the foreground."` |
| The system closed the dialog (its host or Activity ended) | No event | A failure: `"Failed to <method>: the dialog was closed by the system."` |
| The foreground Activity is not a `FragmentActivity` | `"Failed to cast context to FragmentActivity"` | The dialog shows in a transparent host Activity. Unity's Activity is a `FragmentActivity`, so this rarely applies |
| Error messages | Included the exception text | The fixed texts below |
| Logs | Failed checks were logged as errors; inputs, user names and passwords were logged as they are | Failed checks are logged as warnings; inputs, user names and passwords are logged by length only. The sample scene shows the password as its length too |
| `Initialize()` | Connected to the native bridge | Only logs whether the native library can be used. You do not need to call it |

The `errorMessage` texts are below. `<method>` is the same name as in 1.12.0: `showDialog`, `showConfirmDialog`, `showSingleChoiceItemDialog`, `showMultiChoiceItemDialog`, `showTextInputDialog` or `showLoginDialog`. "At once" means the event is raised before the `Show*` method returns; "later" means after it returns.

| Cause | When | `errorMessage` |
| --- | --- | --- |
| An empty title, message or item list (unchanged) | At once | `"Title cannot be null or empty."` / `"Message cannot be null or empty."` / `"singleChoiceItems cannot be null or empty."` / `"multiChoiceItems cannot be null or empty."` |
| A `null` item | At once | `"singleChoiceItems cannot contain null."` / `"multiChoiceItems cannot contain null."` |
| `checkedItem` out of range | At once | `"checkedItem is out of range."` |
| The native library cannot be used (1.12.0: `"pluginInstance is null"`) | At once | `"Failed to <method>: the native library is not available (libntk.so ships for arm64-v8a and x86_64 only)."` |
| The native library is not initialized yet | At once | `"Failed to <method>: the native library is not initialized yet."` |
| The library rejected the request (a defect in this package) | At once | `"Failed to <method>: the request was rejected (INVALID_PARAMETER)."` (or `NOT_SUPPORTED`) |
| The library refused the call for another reason | At once | `"Failed to <method>: <name>."` (`<name>` is the error's name, such as `OUT_OF_MEMORY` or `UNKNOWN`) |
| The app is not in the foreground | Later | `"Failed to <method>: the app is not in the foreground."` |
| The dialog host could not be started | Later | `"Failed to <method>: the dialog host could not be started."` |
| The dialog could not be shown | Later | `"Failed to <method>: the dialog could not be shown."` |
| The system closed the dialog | Later | `"Failed to <method>: the dialog was closed by the system."` |
| Any other failure after the call was accepted | Later | `"Failed to <method>: <name>."` |
| An exception in C# (unchanged) | At once | `"Internal error: <exception message>"` |

### AndroidDialogManager

#### ShowDialog - Basic dialog

- Import the namespace.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- Register events.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.DialogResult += OnDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
// Title (required).
string title = "Hello from Unity";
// Message (required).
string message = "This is a native Android dialog!";
// Button text (defaults to "OK").
string buttonText = "OK";
// Allow dismiss on touch outside (defaults to true).
bool cancelableOnTouchOutside = false;
// Allow cancel via back key, etc. (defaults to true).
bool cancelable = false;
AndroidDialogManager.Instance.ShowDialog(
  title,
  message,
  buttonText,
  cancelableOnTouchOutside,
  cancelable
);
#endif
```

<p align="center">
  <img src="images/android/dialog/Example_AndroidDialogManager_ShowDialog.png" alt="Example_AndroidDialogManager_ShowDialog" width="400" />
</p>
- Receive results via events.

```csharp
// buttonText: The pressed button text. Null on error.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnDialogResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowConfirmDialog - Confirmation dialog

- Import the namespace.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- Register events.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.ConfirmDialogResult += OnConfirmDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
// Title (required).
string title = "Confirmation";
// Message (required).
string message = "Do you want to proceed with this action?";
// Negative button text (defaults to "No").
string negativeButtonText = "No";
// Positive button text (defaults to "Yes").
string positiveButtonText = "Yes";
// Allow dismiss on touch outside (defaults to true).
bool cancelableOnTouchOutside = false;
// Allow cancel via back key, etc. (defaults to true).
bool cancelable = false;
AndroidDialogManager.Instance.ShowConfirmDialog(
  title,
  message,
  negativeButtonText,
  positiveButtonText,
  cancelableOnTouchOutside,
  cancelable
);
#endif
```

<p align="center">
  <img src="images/android/dialog/Example_AndroidDialogManager_ShowConfirmDialog.png" alt="Example_AndroidDialogManager_ShowConfirmDialog" width="400" />
</p>
- Receive results via events.

```csharp
// buttonText: The pressed button text. Null on error.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnConfirmDialogResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowSingleChoiceDialog - Single choice dialog

- Import the namespace.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- Register events.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.SingleChoiceItemDialogResult += OnSingleChoiceItemDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
// Title (required).
string title = "Please select one";
// Options (required).
string[] singleChoiceItems = { "Option 1", "Option 2", "Option 3" };
// Default selected index (defaults to 0).
int checkedItem = 0;
// Negative button text (defaults to "Cancel").
string negativeButtonText = "Cancel";
// Positive button text (defaults to "OK").
string positiveButtonText = "OK";
// Allow dismiss on touch outside (defaults to true).
bool cancelableOnTouchOutside = false;
// Allow cancel via back key, etc. (defaults to true).
bool cancelable = false;
AndroidDialogManager.Instance.ShowSingleChoiceItemDialog(
  title,
  singleChoiceItems,
  checkedItem,
  negativeButtonText,
  positiveButtonText,
  cancelableOnTouchOutside,
  cancelable
);
#endif
```

<p align="center">
  <img src="images/android/dialog/Example_AndroidDialogManager_ShowSingleChoiceItemDialog.png" alt="Example_AndroidDialogManager_ShowSingleChoiceItemDialog" width="400" />
</p>
- Receive results via events.

```csharp
// buttonText: The pressed button text. Null on error.
// checkedItem: Selected index. Null on error, on the negative button, when nothing is selected, or when the dialog is closed by Back or an outside tap.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnSingleChoiceItemDialogResult(
  string? buttonText,
  int? checkedItem,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowMultiChoiceDialog - Multi choice dialog

- Import the namespace.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- Register events.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.MultiChoiceItemDialogResult += OnMultiChoiceItemDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
// Title (required).
string title = "Multiple Selection";
// Options (required).
string[] multiChoiceItems = { "Item 1", "Item 2", "Item 3", "Item 4" };
// Default selection states (defaults to all false).
bool[] checkedItems = { false, true, false, true };
// Negative button text (defaults to "Cancel").
string negativeButtonText = "Cancel";
// Positive button text (defaults to "OK").
string positiveButtonText = "OK";
// Allow dismiss on touch outside (defaults to true).
bool cancelableOnTouchOutside = false;
// Allow cancel via back key, etc. (defaults to true).
bool cancelable = false;
AndroidDialogManager.Instance.ShowMultiChoiceItemDialog(
  title,
  multiChoiceItems,
  checkedItems,
  negativeButtonText,
  positiveButtonText,
  cancelableOnTouchOutside,
  cancelable
);
#endif
```

<p align="center">
  <img src="images/android/dialog/Example_AndroidDialogManager_ShowMultiChoiceItemDialog.png" alt="Example_AndroidDialogManager_ShowMultiChoiceItemDialog" width="400" />
</p>
- Receive results via events.

```csharp
// buttonText: The pressed button text. Null on error.
// checkedItems: Selection states. Null on error, on the negative button, or when the dialog is closed by Back or an outside tap.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnMultiChoiceItemDialogResult(
  string? buttonText,
  bool[]? checkedItems,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowInputDialog - Text input dialog

- Import the namespace.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- Register events.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.TextInputDialogResult += OnTextInputDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
// Title (required).
string title = "Text Input";
// Message (required).
string message = "Please enter your name";
// Placeholder (defaults to empty).
string placeholder = "Enter here...";
// Negative button text (defaults to "Cancel").
string negativeButtonText = "Cancel";
// Positive button text (defaults to "OK").
string positiveButtonText = "OK";
// Enable positive when empty (defaults to false).
bool enablePositiveButtonWhenEmpty = false;
// Allow dismiss on touch outside (defaults to true).
bool cancelableOnTouchOutside = false;
// Allow cancel via back key, etc. (defaults to true).
bool cancelable = false;
AndroidDialogManager.Instance.ShowTextInputDialog(
  title,
  message,
  placeholder,
  negativeButtonText,
  positiveButtonText,
  enablePositiveButtonWhenEmpty,
  cancelableOnTouchOutside,
  cancelable
);
#endif
```

<p align="center">
  <img src="images/android/dialog/Example_AndroidDialogManager_ShowTextInputDialog.png" alt="Example_AndroidDialogManager_ShowTextInputDialog" width="400" />
</p>
- Receive results via events.

```csharp
// buttonText: The pressed button text. Null on error.
// inputText: Entered text. Null on error.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnTextInputDialogResult(
  string? buttonText,
  string? inputText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowLoginDialog - Login dialog

- Import the namespace.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- Register events.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.LoginDialogResult += OnLoginDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: Android (Player) only. Avoid native calls in the Editor.
#if UNITY_ANDROID && !UNITY_EDITOR
// Title (required).
string title = "Login";
// Message (required).
string message = "Please enter your credentials";
// Username hint (defaults to "Username").
string usernameHint = "Username";
// Password hint (defaults to "Password").
string passwordHint = "Password";
// Negative button text (defaults to "Cancel").
string negativeButtonText = "Cancel";
// Positive button text (defaults to "Login").
string positiveButtonText = "Login";
// Enable positive when empty (defaults to false).
bool enablePositiveButtonWhenEmpty = false;
// Allow dismiss on touch outside (defaults to true).
bool cancelableOnTouchOutside = false;
// Allow cancel via back key, etc. (defaults to true).
bool cancelable = false;
AndroidDialogManager.Instance.ShowLoginDialog(
  title,
  message,
  usernameHint,
  passwordHint,
  negativeButtonText,
  positiveButtonText,
  enablePositiveButtonWhenEmpty,
  cancelableOnTouchOutside,
  cancelable
);
#endif
```

<p align="center">
  <img src="images/android/dialog/Example_AndroidDialogManager_ShowLoginDialog.png" alt="Example_AndroidDialogManager_ShowLoginDialog" width="400" />
</p>
- Receive results via events.

```csharp
// buttonText: The pressed button text. Null on error.
// username: Entered username. Null on error.
// password: Entered password. Null on error.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnLoginDialogResult(
  string? buttonText,
  string? username,
  string? password,
  bool isSuccess,
  string? errorMessage
)
```

---

## iOS

### Changes in 1.14.0

Since 1.14.0 the iOS dialogs run on native-toolkit's C ABI 2.0.0 (`ios-native-toolkit-capi-2.0.0.xcframework`) instead of the 1.x Unity bridge. The methods, the events, their parameters and the default values are unchanged. What differs from 1.13.0:

#### Updating your code

- Replace `using JonghyunKim.NativeToolkit.Runtime.Dialog;` with `using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;` in your iOS code. Keep the old line in macOS code: `MacDialogManager` did not move. The macOS types moved too in 1.15.0 (see [Changes in 1.15.0](#changes-in-1150)).
- No Dialog type was renamed, so the `using` line above is the only edit your code needs, unless it names one of the removed delegate types below. Unity does not do this for you: the API Updater does not rewrite references to this package's types, so a script that still uses the 1.13.0 namespace fails to compile. Code inside `#if UNITY_IOS && !UNITY_EDITOR` (as in the examples on this page) is not compiled in the Editor, so the errors appear only when you build the iOS player.
- The six delegate types nested in `IosDialogManager` (`DialogCallback`, `ConfirmDialogCallback`, `DestructiveDialogCallback`, `ActionSheetCallback`, `TextInputDialogCallback`, `LoginDialogCallback`) were removed. They were the callback types of the 1.x bridge, and nothing in the package has used them since the move to the C ABI. Receive the results through the events of `IosDialogManager`, as in the examples on this page.

#### Breaking changes shared by every iOS feature

- **The 1.x native libraries are no longer bundled.** `ios-native-toolkit-1.3.0.xcframework` and `unity-ios-native-toolkit-1.3.0.xcframework` were removed. The package ships `ios-native-toolkit-2.0.0.xcframework` and `ios-native-toolkit-capi-2.0.0.xcframework` (native-toolkit's C ABI 2.0.0). Code that called the 1.x Unity bridge (`UnityIosPlugin`) directly no longer works. An Xcode project exported with 1.13.0 cannot be appended to: the build stops while the project still references a 1.x XCFramework, so build into a new folder (Replace).
- **"Configure Xcode Project" is gone.** The menu Tools > Native Toolkit > iOS > Configure Xcode Project and its window were removed. Unity now links and embeds the XCFrameworks itself, as their `.meta` settings say. A step after the build checks the exported Xcode project and stops the build if one of them is missing.
- **iOS 18.0 or later.** The build stops with a message when Player Settings > Other Settings > Target minimum iOS Version (or the same setting in the active build profile) is below 18.0. native-toolkit 2.0.0 is built for iOS 18.0; on iOS 17 and earlier the app quits right after it starts. See [iOS requirements](index.md#ios-requirements).

#### Behavior differences from 1.13.0

| Case | 1.13.0 | 1.14.0 |
| --- | --- | --- |
| Called while the app is in the foreground but not active (its scene is `foregroundInactive`) | No dialog; the event reported `"Failed to get root view controller"` once | The dialog shows, and the event reports the pressed button as usual |
| Called while the app is in the background | A failure: `"Failed to get root view controller"` | A failure: `"Failed to <method>: the app is not in the foreground."` |
| The dialog went away without a button press after it was shown | No event | A failure, `"Failed to <method>: the dialog was closed by the system."`, when the dialog is released. No event while something still holds it |
| Shown over a screen that is being dismissed | UIKit refused it: no dialog and no event | The closing screen is skipped and the call waits once before showing the dialog. If it still cannot be shown, the event reports `"Failed to <method>: the dialog could not be shown."` |
| A `null` item in the `options` of `ShowActionSheet` | `"Internal error: <exception message>"` at once | `"Options cannot contain null."` at once |
| Called in the Editor (with the iOS build target) | `"Internal error: <exception message>"` (the native function was not found) and an error log | `"Failed to <method>: the native library is not available."` and a warning log |
| Your handler throws while a failure is reported at once (an empty title, for example) | The exception reached the code that called `Show*` | Logged as an error, `"<event> callback error: <exception message>"` (for example `DialogResult callback error: ...`), and does not reach the caller. Handlers of results that arrive later were already treated this way in 1.13.0 |
| The anchor of an action sheet on iPad (shown as a popover) | The whole root view | The center of the topmost screen. Not checked on an iPad |

The `errorMessage` texts are below. `<method>` is one of `showDialog`, `showConfirmDialog`, `showDestructiveDialog`, `showActionSheet`, `showTextInputDialog` or `showLoginDialog`. "At once" means the event is raised before the `Show*` method returns; "later" means after it returns.

| Cause | When | `errorMessage` |
| --- | --- | --- |
| An empty title or message (unchanged) | At once | `"Title cannot be null or empty."` / `"Message cannot be null or empty."` |
| `options` is `null` or empty (unchanged) | At once | `"Options cannot be null or empty."` |
| A `null` item in `options` | At once | `"Options cannot contain null."` |
| The native library cannot be used (in the Editor, for example) | At once | `"Failed to <method>: the native library is not available."` |
| The library rejected the request (a defect in this package) | At once | `"Failed to <method>: the request was rejected (<name>)."` (`<name>` is the error's name, such as `INVALID_PARAMETER`) |
| An exception in C# (unchanged) | At once | `"Internal error: <exception message>"` |
| The app is not in the foreground | Later | `"Failed to <method>: the app is not in the foreground."` |
| The dialog could not be shown | Later | `"Failed to <method>: the dialog could not be shown."` |
| The dialog was closed by the system | Later | `"Failed to <method>: the dialog was closed by the system."` |
| Any other failure after the call was accepted | Later | `"Failed to <method>: <name>."` |

Unchanged: the methods, the events and their arguments, and the default values; the button text each dialog returns (on an action sheet, the chosen option or the cancel button's text); the cancel button of the text input and login dialogs returns `null` for the fields, and a field left empty and confirmed returns `""`; with `enableConfirmWhenEmpty` / `enableLoginWhenEmpty` set to `false`, the button cannot be pressed while the input is empty; a dialog called while another is up shows on top of it; a dialog stays up while the app is in the background and can be answered when it returns; the checks of the title, message and options and their messages; an answered dialog raises its event once, in the `Update` after it was answered.

### IosDialogManager

#### ShowDialog - Basic dialog

- Import the namespace.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- Register events.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.DialogResult += OnDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
// Title (required).
string title = "Hello from Unity";
// Message (required).
string message = "This is a native iOS dialog!";
// Button text (defaults to "OK").
string buttonText = "OK";
IosDialogManager.Instance.ShowDialog(
  title,
  message,
  buttonText
);
#endif
```

<p align="center">
  <img src="images/ios/dialog/Example_IosDialogManager_ShowDialog.png" alt="Example_IosDialogManager_ShowDialog" width="400" />
</p>
- Receive results via events.

```csharp
// buttonText: The pressed button text. Null on error.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnDialogResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowConfirmDialog - Confirmation dialog

- Import the namespace.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- Register events.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.ConfirmDialogResult += OnConfirmDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
// Title (required).
string title = "Confirm Action";
// Message (required).
string message = "Are you sure you want to proceed?";
// Confirm button text (defaults to "OK").
string confirmButtonText = "Yes";
// Cancel button text (defaults to "Cancel").
string cancelButtonText = "No";
IosDialogManager.Instance.ShowConfirmDialog(
  title,
  message,
  confirmButtonText,
  cancelButtonText
);
#endif
```

<p align="center">
  <img src="images/ios/dialog/Example_IosDialogManager_ShowConfirmDialog.png" alt="Example_IosDialogManager_ShowConfirmDialog" width="400" />
</p>
- Receive results via events.

```csharp
// buttonText: The pressed button text. Null on error.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnConfirmDialogResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowDestructiveDialog - Destructive dialog

- Import the namespace.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- Register events.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.DestructiveDialogResult += OnDestructiveDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
// Title (required).
string title = "Delete File";
// Message (required).
string message = "This action cannot be undone. Are you sure?";
// Destructive button text (defaults to "Delete").
string destructiveButtonText = "Delete";
// Cancel button text (defaults to "Cancel").
string cancelButtonText = "Cancel";
IosDialogManager.Instance.ShowDestructiveDialog(
  title,
  message,
  destructiveButtonText,
  cancelButtonText
);
#endif
```

<p align="center">
  <img src="images/ios/dialog/Example_IosDialogManager_ShowDestructiveDialog.png" alt="Example_IosDialogManager_ShowDestructiveDialog" width="400" />
</p>
- Receive results via events.

```csharp
// buttonText: The pressed button text. Null on error.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnDestructiveDialogResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowActionSheet - Action sheet

- Import the namespace.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- Register events.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.ActionSheetResult += OnActionSheetResult;
#endif
```

- Show the action sheet.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
// Title (required).
string title = "Select Source";
// Message (required).
string message = "Choose where to get the file from";
// Options (required).
string[] options = { "Camera", "Photo Library", "Documents" };
// Cancel button text (defaults to "Cancel").
string cancelButtonText = "Cancel";
IosDialogManager.Instance.ShowActionSheet(
  title,
  message,
  options,
  cancelButtonText
);
#endif
```

<p align="center">
  <img src="images/ios/dialog/Example_IosDialogManager_ShowActionSheet.png" alt="Example_IosDialogManager_ShowActionSheet" width="400" />
</p>
- Receive results via events.

```csharp
// buttonText: The pressed button text. Null on error.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnActionSheetResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowTextInputDialog - Text input dialog

- Import the namespace.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- Register events.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.TextInputDialogResult += OnTextInputDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
// Title (required).
string title = "Enter Name";
// Message (required).
string message = "Please enter your name";
// Placeholder (defaults to empty).
string placeholder = "Your name here";
// Confirm button text (defaults to "OK").
string confirmButtonText = "OK";
// Cancel button text (defaults to "Cancel").
string cancelButtonText = "Cancel";
// Enable confirm when empty (defaults to false).
bool enableConfirmWhenEmpty = false;
IosDialogManager.Instance.ShowTextInputDialog(
  title,
  message,
  placeholder,
  confirmButtonText,
  cancelButtonText,
  enableConfirmWhenEmpty
);
#endif
```

<p align="center">
  <img src="images/ios/dialog/Example_IosDialogManager_ShowTextInputDialog.png" alt="Example_IosDialogManager_ShowTextInputDialog" width="400" />
</p>
- Receive results via events.

```csharp
// buttonText: The pressed button text. Null on error.
// inputText: Entered text. Null on error or when the cancel button is pressed.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnTextInputDialogResult(
  string? buttonText,
  string? inputText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowLoginDialog - Login dialog

- Import the namespace.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- Register events.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.LoginDialogResult += OnLoginDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: iOS (Player) only. Avoid native calls in the Editor.
#if UNITY_IOS && !UNITY_EDITOR
// Title (required).
string title = "Login Required";
// Message (required).
string message = "Please enter your credentials";
// Username placeholder (defaults to "Username").
string usernamePlaceholder = "Username";
// Password placeholder (defaults to "Password").
string passwordPlaceholder = "Password";
// Login button text (defaults to "Login").
string loginButtonText = "Login";
// Cancel button text (defaults to "Cancel").
string cancelButtonText = "Cancel";
// Enable login when empty (defaults to false).
bool enableLoginWhenEmpty = false;
IosDialogManager.Instance.ShowLoginDialog(
  title,
  message,
  usernamePlaceholder,
  passwordPlaceholder,
  loginButtonText,
  cancelButtonText,
  enableLoginWhenEmpty
);
#endif
```

<p align="center">
  <img src="images/ios/dialog/Example_IosDialogManager_ShowLoginDialog.png" alt="Example_IosDialogManager_ShowLoginDialog" width="400" />
</p>
- Receive results via events.

```csharp
// buttonText: The pressed button text. Null on error.
// username: Entered username. Null on error or when the cancel button is pressed.
// password: Entered password. Null on error or when the cancel button is pressed.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnLoginDialogResult(
  string? buttonText,
  string? username,
  string? password,
  bool isSuccess,
  string? errorMessage
)
```

---

## Windows

### Changes in 1.12.0

Since 1.12.0 the Windows dialogs run on the native-toolkit C ABI 2.0.0 (`windows-native-toolkit-capi-2.0.0.dll`). The methods, the events and their parameters are unchanged. What differs from 1.11.0:

- **Namespace.** `WindowsDialogManager`, `Win32MessageBox` and `WindowsDialogErrorCodes` are in `JonghyunKim.NativeToolkit.Runtime.Windows.Dialog`. Replace `using JonghyunKim.NativeToolkit.Runtime.Dialog;` in Windows code. The iOS and macOS types keep their namespace (the macOS types moved in 1.15.0; see [Changes in 1.15.0](#changes-in-1150)); the Android types moved in 1.13.0 (see [Changes in 1.13.0](#changes-in-1130)).
- **The Editor.** The Windows types also compile in the Editor. A call there shows nothing and reports `-5` through the event.
- **Reserved error codes.** Besides the OS value, `errorCode` can be one of the values below. Compare with the constants rather than checking the sign: an OS `HRESULT` is negative too.

| Constant (`WindowsDialogErrorCodes`) | Value | Meaning |
| --- | --- | --- |
| `Cancelled` | -1 | The user cancelled a file or folder dialog (`isCancelled = true`, `isSuccess = true`) |
| `InvalidArgument` | -2 | Refused before showing anything: an empty title or message, an unsupported flag, a filter without a pattern |
| `Unknown` | -3 | A failure that cannot be described more precisely |
| `NativeUnavailable` | -4 | The native library is missing, lacks a function, cannot be loaded, or is not C ABI 2.x |
| `PlatformUnavailable` | -5 | Not a Windows player (for example the Editor). No dialog is shown |

| Case | 1.11.0 | 1.12.0 |
| --- | --- | --- |
| `bufferSize` | Used as the buffer; a longer result failed | Ignored. One path can be up to 1023 characters and a multiple selection up to 32768 characters in total; beyond that the OS error code is returned |
| Empty title or message | An empty dialog, and up to three events | No dialog; one event with `-2` |
| `MB_SYSTEMMODAL`, `MB_TASKMODAL`, `MB_RIGHT`, `MB_RTLREADING` | Passed to Windows | No dialog; `-2`. Supported: the 7 button sets, 4 icons, 4 default buttons, `MB_APPLMODAL`, `MB_TOPMOST` and `MB_HELP` (0x4000) |
| A filter pair without a pattern | Passed to Windows | `-2` |
| Empty entries in a pattern (`"*.txt;;*.log"`) | Passed to Windows | Collapsed to `"*.txt;*.log"` |
| A filter with no pairs (`""`) | An empty filter | One "All files" pair |
| `ShowSaveFileDialog` with `defExt = ""` | Windows appended the selected filter's extension (`new` becomes `new.txt`) | The name is returned as typed (`new` stays `new`). Pass `defExt` to get an extension; the default `"txt"` gives `new.txt` |
| `ShowFolderDialog` with `title = ""` | An empty title | The system title |
| Multiple files selected at a drive root | `C:\\a.txt` | `C:\a.txt` |
| The message box returns 0 with no OS error | `(0, true, null)` | `(0, false, -3)` |
| The native library is missing or cannot be loaded | An exception at the call | No exception; the event reports `-4` |
| Any other exception in C# | Thrown to the caller | No exception; the event reports `-3` |
| Unpaired surrogates in strings | Passed through | Replaced with U+FFFD |

### WindowsDialogManager

#### ShowDialog - Basic dialog

- Import the namespace.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- Register events.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.AlertDialogResult += OnAlertDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// Title (required).
string title = "Native Windows Dialog";
// Message (required).
string message = "This is a native Windows dialog!";
// Buttons: OK + Cancel (defaults to MB_OK).
uint buttons = Win32MessageBox.MB_OKCANCEL;
// Icon: information (defaults to MB_ICONINFORMATION).
uint icon = Win32MessageBox.MB_ICONINFORMATION;
// Default button: second (defaults to MB_DEFBUTTON1).
uint defbutton = Win32MessageBox.MB_DEFBUTTON2;
// Options: application modal (defaults to MB_APPLMODAL).
uint options = Win32MessageBox.MB_APPLMODAL;
WindowsDialogManager.Instance.ShowDialog(
  title,
  message,
  buttons,
  icon,
  defbutton,
  options
);
#endif
```

<p align="center">
  <img src="images/windows/dialog/Example_WindowsDialogManager_ShowDialog.png" alt="Example_WindowsDialogManager_ShowDialog" width="300" />
</p>
- Receive results via events.

```csharp
// result: Pressed button identifier. Null on error.
// isSuccess: True on success.
// errorCode: Error code (null on success).

private void OnAlertDialogResult(
  int? result,
  bool isSuccess,
  int? errorCode
)
```

#### ShowFileDialog - File picker dialog

- Import the namespace.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- Register events.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.FileDialogResult += OnFileDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// Buffer size (defaults to 1024).
uint bufferSize = 1024;
// Filter (defaults to "All Files\0*.*\0\0").
string filter = "All Files\0*.*\0\0";
WindowsDialogManager.Instance.ShowFileDialog(
  bufferSize,
  filter
);
#endif
```

<p align="center">
  <img src="images/windows/dialog/Example_WindowsDialogManager_ShowFileDialog.png" alt="Example_WindowsDialogManager_ShowFileDialog" width="1000" />
</p>
- Receive results via events.

```csharp
// filePath: Selected path. Null if cancelled or failed.
// isCancelled: True if the user cancelled.
// isSuccess: True on success.
// errorCode: Error code (null on success).

private void OnFileDialogResult(
  string? filePath,
  bool isCancelled,
  bool isSuccess,
  int? errorCode
)
```

#### ShowMultiFileDialog - Multi-file picker dialog

- Import the namespace.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- Register events.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.MultiFileDialogResult += OnMultiFileDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// Buffer size (defaults to 4096).
uint bufferSize = 4096;
// Filter (defaults to "All Files\0*.*\0\0").
string filter = "All Files\0*.*\0\0";
WindowsDialogManager.Instance.ShowMultiFileDialog(
  bufferSize,
  filter
);
#endif
```

<p align="center">
  <img src="images/windows/dialog/Example_WindowsDialogManager_ShowMultiFileDialog.png" alt="Example_WindowsDialogManager_ShowMultiFileDialog" width="1000" />
</p>
- Receive results via events.

```csharp
// filePaths: Selected file paths (ArrayList). Null if cancelled or failed.
// isCancelled: True if the user cancelled.
// isSuccess: True on success.
// errorCode: Error code (null on success).

private void OnMultiFileDialogResult(
  ArrayList? filePaths,
  bool isCancelled,
  bool isSuccess,
  int? errorCode
)
```

#### ShowFolderDialog - Folder picker dialog

- Import the namespace.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- Register events.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.FolderDialogResult += OnFolderDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// Buffer size (defaults to 1024).
uint bufferSize = 1024;
// Title (defaults to "Select Folder").
string title = "Select Folder";
WindowsDialogManager.Instance.ShowFolderDialog(
  bufferSize,
  title
);
#endif
```

<p align="center">
  <img src="images/windows/dialog/Example_WindowsDialogManager_ShowFolderDialog.png" alt="Example_WindowsDialogManager_ShowFolderDialog" width="1000" />
</p>
- Receive results via events.

```csharp
// folderPath: Selected path. Null if cancelled or failed.
// isCancelled: True if the user cancelled.
// isSuccess: True on success.
// errorCode: Error code (null on success).

private void OnFolderDialogResult(
  string? folderPath,
  bool isCancelled,
  bool isSuccess,
  int? errorCode
)
```

#### ShowMultiFolderDialog - Multi-folder picker dialog

- Import the namespace.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- Register events.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.MultiFolderDialogResult += OnMultiFolderDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// Buffer size (defaults to 4096).
uint bufferSize = 4096;
// Title (defaults to "Select Folders").
string title = "Select Folders";
WindowsDialogManager.Instance.ShowMultiFolderDialog(
  bufferSize,
  title
);
#endif
```

<p align="center">
  <img src="images/windows/dialog/Example_WindowsDialogManager_ShowMultiFolderDialog.png" alt="Example_WindowsDialogManager_ShowMultiFolderDialog" width="1000" />
</p>
- Receive results via events.

```csharp
// folderPaths: Selected folder paths (ArrayList). Null if cancelled or failed.
// isCancelled: True if the user cancelled.
// isSuccess: True on success.
// errorCode: Error code (null on success).

private void OnMultiFolderDialogResult(
  ArrayList? folderPaths,
  bool isCancelled,
  bool isSuccess,
  int? errorCode
)
```

#### ShowSaveFileDialog - Save file dialog

- Import the namespace.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- Register events.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.SaveFileDialogResult += OnSaveFileDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: Windows (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// Buffer size (defaults to 1024).
uint bufferSize = 1024;
// Filter (defaults to "All Files\0*.*\0\0").
string filter = "All Files\0*.*\0\0";
// Default extension (defaults to "txt").
string defExt = "txt";
WindowsDialogManager.Instance.ShowSaveFileDialog(
  bufferSize,
  filter,
  defExt
);
#endif
```

<p align="center">
  <img src="images/windows/dialog/Example_WindowsDialogManager_ShowSaveFileDialog.png" alt="Example_WindowsDialogManager_ShowSaveFileDialog" width="1000" />
</p>
- Receive results via events.

```csharp
// filePath: Saved file path. Null if cancelled or failed.
// isCancelled: True if the user cancelled.
// isSuccess: True on success.
// errorCode: Error code (null on success).

private void OnSaveFileDialogResult(
  string? filePath,
  bool isCancelled,
  bool isSuccess,
  int? errorCode
)
```

---

## macOS

### Changes in 1.15.0

Since 1.15.0 the macOS dialogs run on native-toolkit's C ABI 2.0.0 (`mac-native-toolkit-capi-2.0.0.xcframework`) instead of the 1.x Unity bridge. The methods and events, the order of their parameters and the default values are unchanged. The namespace and the names of the types used as arguments changed. What differs from 1.14.0:

#### Updating your code

- Replace `using JonghyunKim.NativeToolkit.Runtime.Dialog;` with `using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;` in your macOS code. `MacDialogManager` moved to `JonghyunKim.NativeToolkit.Runtime.macOS.Dialog` in 1.15.0. If you wrote `using JonghyunKim.NativeToolkit.Runtime.Common;` for the icon, the dialog no longer needs that line: `MacIconConfiguration` is in `JonghyunKim.NativeToolkit.Runtime.macOS.Dialog` too.
- The types below were renamed. Their fields, constructors, nested enums (`MacDialogOptions.AlertStyle`, `MacIconConfiguration.IconType` and so on) and default values are unchanged.

  | 1.14.0 | 1.15.0 |
  | --- | --- |
  | `JonghyunKim.NativeToolkit.Runtime.Dialog.DialogButton` | `JonghyunKim.NativeToolkit.Runtime.macOS.Dialog.MacDialogButton` |
  | `JonghyunKim.NativeToolkit.Runtime.Dialog.DialogOptions` | `JonghyunKim.NativeToolkit.Runtime.macOS.Dialog.MacDialogOptions` |
  | `JonghyunKim.NativeToolkit.Runtime.Common.IconConfiguration` | `JonghyunKim.NativeToolkit.Runtime.macOS.Dialog.MacIconConfiguration` |

- `DialogButtonsWrapper` (the type that passed the buttons to the 1.x bridge as JSON) was removed. Nothing on macOS used it.
- The old namespace `JonghyunKim.NativeToolkit.Runtime.Dialog` was removed. An old `using` line fails to compile in code for any platform: change it as above in macOS code, and delete it in code that does not use the Mac types (for example a line kept in Android, iOS or Windows code as the 1.13.0 and 1.14.0 notes said). What you must change is the `using` lines and the type names. Unity does not do this for you: the API Updater does not rewrite references to this package's types, so a script that still uses the 1.14.0 type names fails to compile. Code inside `#if UNITY_STANDALONE_OSX && !UNITY_EDITOR` (as in the examples on this page) is compiled only when you build the macOS player, so the errors appear only then.
- Values saved as `IconConfiguration` in `[SerializeReference]` fields load as `MacIconConfiguration`.
- The error messages that start with "IconConfiguration ..." and `MacIconConfiguration.ToString()` still say "IconConfiguration", as in 1.14.0.

#### Breaking changes shared by every macOS feature

- **The 1.x native library is no longer bundled.** `UnityMacPlugin.framework` (the 1.x Unity bridge) was removed. The package ships `mac-native-toolkit-2.0.0.xcframework` and `mac-native-toolkit-capi-2.0.0.xcframework` (native-toolkit's C ABI 2.0.0). Code that called the 1.x bridge directly no longer works. Appending (Append) to an Xcode project that still references the 1.x library (`unity-mac-native-toolkit-1.3.0.xcframework`), such as one that 1.14.0's "Configure Xcode Project" was applied to, stops the build: build with Replace or into a new folder.
- **"Configure Xcode Project" is gone.** The menu Tools > Native Toolkit > macOS > Configure Xcode Project, its window and the public `MacFrameworkPatcher` were removed. On every export, a step after the build links and embeds the two libraries and sets up notifications (`Main.cpp`).
- **"Create Xcode Project" is required.** Build for macOS with Create Xcode Project turned on in the Build Profile (or Build Settings), and build the app from the exported Xcode project. In the macOS Editor, with it off, the build stops with a message at the start, even in an app that uses no macOS feature. So does a build that the Test Runner makes to run tests on a macOS Player (read from the code; not tried). The Windows Editor does not stop the build, but every macOS feature of the app it gives fails as unavailable (see [macOS requirements](index.md#macos-requirements)).
- **macOS 15.0 or later.** The build stops with a message when Player Settings > Other Settings > Minimum macOS Version (or the same setting in the active build profile) is below 15.0. See [macOS requirements](index.md#macos-requirements).

#### Behavior differences from 1.14.0

| Case | 1.14.0 | 1.15.0 |
| --- | --- | --- |
| Called while the app is not in the foreground (not active, or all its windows are minimized or on another Space) | The dialog showed | No dialog; the event reports `"Failed to <method>: the app is not in the foreground."` once. The foreground is checked when the dialog is about to be shown, not when it is called, so a dialog called after another one is also refused if the user switched to another app while the first was up. Checked for a call from the background; not checked for minimized windows or another Space |
| Escape or Return on a button whose `keyEquivalent` is `null` | No effect (`null` was passed as `""`) | Works as macOS defines: a button titled `Cancel` is pressed by Escape, and when there is no default button the first button is pressed by Return. The default button (`isDefault: true`) has Return, as in 1.14.0. To give a button no key, pass `keyEquivalent: ""` |
| `suppressionState` when the help button is pressed | The checkbox state at the press | Always `false` |
| `ShowDialog` and then a panel (`ShowFileDialog` and so on) in the same frame | The alert was shown in the next `Update`, so the panel came first | Shown in the order called (the alert first). Not checked |
| `buttons` is `null` | A `NullReferenceException` reached the caller and no event was raised | `"No buttons provided for the dialog."` once, at once |
| A `null` item in `buttons` | A `NullReferenceException` reached the caller | The item is skipped. As with a button whose title is `null`, `buttonIndex` counts in the order without it |
| `options` is `null` | `"No options provided for the dialog."` at once, then an alert with default settings showed and the pressed button raised a second event | Only `"No options provided for the dialog."` once, at once; no alert |
| An icon fails its check (`SystemSymbol` with an empty `value`, for example) | The check's message at once, then a second event after `ShowDialog` returned: `"Invalid dialog configuration: <the same message>"` | Only the check's message once, at once |
| A `null` item in the icon's `colors` | All colors were dropped (Palette then failed later) | Only the `null` items are dropped. The Palette color count (1 to 3) is checked after dropping them |
| `alertStyle` or the icon's `type`, `mode`, `weight` or `scale` holds a value its enum does not define (made with a cast), or the icon's `size` is negative or not finite | Not checked | A failure event once, at once (messages in the table below) |
| A `null` message (any of the six methods) or a `null` `defaultFileName` for `ShowSaveFileDialog` (the panels' `message` and `defaultFileName` default to `null`) | The app crashed | No crash; the dialog shows without the message or the name |
| A garbage collection runs while a dialog is up | The result event could be lost | Not lost |
| Other code in the app closes the dialog with `NSApp.abortModal()` or `stopModal()` | The alert reported success as if its first button was pressed; a panel reported a cancel | `"Failed to <method>: the dialog was closed by the system."` once. Not checked |
| Called in the Editor | With the macOS build target, an exception because the native function was not found (no event for the alert; `"Internal error: <exception message>"` for the panels). With other targets `MacDialogManager` did not exist, so code that referenced it did not compile | Compiles whatever the build target, and reports `"Failed to <method>: the native library is not available."` once, at once |
| U+0000 inside a string of a `ShowDialog` button's `title` or `keyEquivalent`, `suppressionButtonTitle`, or the icon's `value` or `colors` | Passed through JSON, so the part after U+0000 went through too | Cut at the first U+0000 (they are passed as C strings). Read from the code; not tried. The title, the message and the panel arguments were already passed as C strings in 1.14.0, so they do not change |

The `errorMessage` texts are below. `<method>` is one of `showDialog`, `showFileDialog`, `showMultiFileDialog`, `showFolderDialog`, `showMultiFolderDialog` or `showSaveFileDialog`. "At once" means the event is raised before the `Show*` method returns; "later" means after it returns.

| Cause | When | `errorMessage` |
| --- | --- | --- |
| An empty title (unchanged) | At once | `"Title cannot be null or empty."` |
| `buttons` is `null` or empty, or no button has a title | At once | `"No buttons provided for the dialog."` |
| More than one default button (unchanged) | At once | `"Multiple default buttons provided for the dialog."` |
| `options` is `null` (unchanged) | At once | `"No options provided for the dialog."` |
| The icon lacks a setting (unchanged) | At once | `"IconConfiguration of type <type> requires a non-empty value."`, `"IconConfiguration of type SystemSymbol requires a rendering mode."`, `"IconConfiguration of type SystemSymbol with Palette mode requires at least one color."`, `"IconConfiguration of type SystemSymbol with Palette mode requires at most three colors."` |
| `alertStyle` holds a value its enum does not define | At once | `"Unknown alert style."` |
| An enum field of the icon holds a value its enum does not define | At once | `"IconConfiguration has an undefined <field> value."` (`<field>` is `type`, `mode`, `weight` or `scale`) |
| The icon's `size` is negative or not finite | At once | `"IconConfiguration size must be a positive number."` |
| A `null` item in `allowedContentTypes` (unchanged) | At once | `"Internal error: <exception message>"` (the message contains `allowedContentTypes[<index>] is null.`) |
| The native library cannot be used (in the Editor, for example) | At once | `"Failed to <method>: the native library is not available."` |
| The library rejected the request (a defect in this package) | At once | `"Failed to <method>: the request was rejected (<name>)."` (`<name>` is the error's name, such as `INVALID_PARAMETER`) |
| An exception in C# while building the request | At once | `"Internal error: <exception message>"` |
| The app is not in the foreground | Later | `"Failed to <method>: the app is not in the foreground."` |
| The dialog could not be shown | Later | `"Failed to <method>: the dialog could not be shown."` |
| Other code closed the dialog | Later | `"Failed to <method>: the dialog was closed by the system."` |
| The library found the request's content invalid | Later | `"Failed to <method>: the request was invalid."` |
| The library canceled the dialog (`CANCELED`) | Later | `"Failed to <method>: the dialog was canceled."` |
| Any other failure after the call was accepted | Later | `"Failed to <method>: <name>."` |

Unchanged: the methods, the events and their arguments, and the default values; an alert returns the pressed button's title and index (a button whose title is `null` is not shown, and the index counts in the order without it); the help button does not close the alert, and each press raises `AlertDialogResult` with `helpButtonPressed` `true`, `buttonTitle` `null` and `buttonIndex` `-1`; with `showsSuppressionButton` set to `false`, `suppressionButtonTitle` is ignored; closing a panel without choosing sets `isCancelled` to `true`, the paths and `directoryURL` to `null` and the count to `-1`; `allowedContentTypes` are file name extensions such as `"txt"` (the "UTI" in the 1.x API documentation was wrong); an empty `directoryPath` opens the default location, as `null` does; a dialog called while another is up shows after the first one closes; an answered dialog raises its event once, in the `Update` after it was answered; when a handler of a result that arrives later throws, the exception is logged as an error, `"<event> callback error: <exception message>"` (for example `AlertDialogResult callback error: ...`).

Errors in the 1.14.0 manual: the count after a canceled panel is `-1`, not `0`, and `AlertDialogResult` has six arguments, not five (including `helpButtonPressed`). Both have behaved this way since 1.14.0; the examples on this page are fixed.

### MacDialogManager

#### ShowDialog - Basic dialog

- Import the namespace.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- Register events.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.AlertDialogResult += OnAlertDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// Title (required).
string title = "Hello from Unity";
// Message (optional).
string message = "This is a native macOS dialog!";
// Buttons (at least one required).
MacDialogButton[] buttons = {
  // title: Button title (required).
  // isDefault: True to mark default button (only one allowed).
  // keyEquivalent: Optional shortcut. Null follows the macOS default (Escape for a button titled Cancel; Return for the first button when there is no default button); "" means no shortcut. Default button uses Enter.
  new MacDialogButton(title: "OK", isDefault: true),
  new MacDialogButton(title: "Cancel", keyEquivalent: "\u001b"),
  new MacDialogButton(title: "Delete", keyEquivalent: "d")
};
// Options (required).
MacDialogOptions options = new MacDialogOptions(
  // alertStyle: Dialog style (required).
  alertStyle: MacDialogOptions.AlertStyle.Informational,
  // showsHelp: Show help button.
  showsHelp: true,
  // showsSuppressionButton: Show suppression checkbox.
  showsSuppressionButton: true,
  // suppressionButtonTitle: Optional title. Uses OS default when omitted.
  suppressionButtonTitle: "Don't show this again",
  // icon: Icon configuration.
  icon: new MacIconConfiguration(
    // Examples for each icon type are shown below.
    ...
  )
);

// Example: system symbol icon.
MacDialogOptions options = new MacDialogOptions(
  ...
  icon: new MacIconConfiguration(
    // type: System symbol icon (required).
    type: MacIconConfiguration.IconType.SystemSymbol,
    // value: Symbol name (required).
    value: "info.square.fill",
    // mode: Rendering mode (required).
    mode: MacIconConfiguration.RenderingMode.Palette,
    // colors: 1-3 colors for Palette, 1 color for Hierarchical.
    colors: new List<string> { "white", "systemblue", "systemblue" },
    // size: Point size (ignored by dialogs).
    size: 64f,
    // weight: Symbol weight.
    weight: MacIconConfiguration.Weight.Regular,
    // scale: Symbol scale (ignored by dialogs).
    scale: MacIconConfiguration.Scale.Medium
  )
);

// Example: file path icon.
MacDialogOptions options = new MacDialogOptions(
  ...
  icon: new MacIconConfiguration(
    // type: File path icon (required).
    type: MacIconConfiguration.IconType.FilePath,
    // value: File path (required).
    value: "/Users/user/Downloads/test.png"
  )
);

// Example: named image icon.
MacDialogOptions options = new MacDialogOptions(
  ...
  icon: new MacIconConfiguration(
    // type: Named image icon (required).
    type: MacIconConfiguration.IconType.NamedImage,
    // value: Image name (required).
    value: "test-image"
  )
);

// Example: app icon.
MacDialogOptions options = new MacDialogOptions(
  ...
  icon: new MacIconConfiguration(
    // type: App icon (required).
    type: MacIconConfiguration.IconType.AppIcon
  )
);

// Example: system image icon.
MacDialogOptions options = new MacDialogOptions(
  ...
  icon: new MacIconConfiguration(
    // type: System image icon (required).
    type: MacIconConfiguration.IconType.SystemImage,
    // value: System image name (required).
    value: "cautionName"
  )
);

MacDialogManager.Instance.ShowDialog(
  title,
  message,
  buttons,
  options
);
#endif
```

<p align="center">
  <img src="images/mac/dialog/Example_MacDialogManager_ShowDialog.png" alt="Example_MacDialogManager_ShowDialog" width="400" />
</p>
- Receive results via events.

```csharp
// buttonTitle: Pressed button title. Null on error.
// buttonIndex: Pressed button index.
// suppressionState: Suppression checkbox state.
// helpButtonPressed: True when the help button was pressed. The dialog stays open; buttonTitle is null and buttonIndex is -1.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnAlertDialogResult(
  string? buttonTitle,
  int buttonIndex,
  bool suppressionState,
  bool helpButtonPressed,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowFileDialog - File picker dialog

- Import the namespace.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- Register events.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.FileDialogResult += OnFileDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// Title (required).
string title = "Select a file";
// Message (optional).
string message = "Please select a file to open.";
// Allowed file extensions (defaults to OS values).
string[] allowedContentTypes = { "txt", "png" };
// Initial directory (defaults to OS value).
string? directoryPath = null;
MacDialogManager.Instance.ShowFileDialog(
  title,
  message,
  allowedContentTypes,
  directoryPath
);
#endif
```

<p align="center">
  <img src="images/mac/dialog/Example_MacDialogManager_ShowFileDialog.png" alt="Example_MacDialogManager_ShowFileDialog" width="1000" />
</p>
- Receive results via events.

```csharp
// filePaths: Selected file paths. Null when cancelled or on error.
// fileCount: Returned file count (-1 when cancelled or on error).
// directoryURL: Directory URL used for selection. Null when cancelled or on error.
// isCancelled: True if the user cancelled.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnFileDialogResult(
  string[]? filePaths,
  int fileCount,
  string? directoryURL,
  bool isCancelled,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowMultiFileDialog - Multi-file picker dialog

- Import the namespace.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- Register events.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.MultiFileDialogResult += OnMultiFileDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// Title (required).
string title = "Select files";
// Message (optional).
string message = "Please select files to open.";
// Allowed file extensions (defaults to OS values).
string[] allowedContentTypes = { "txt", "png" };
// Initial directory (defaults to OS value).
string? directoryPath = null;
MacDialogManager.Instance.ShowMultiFileDialog(
  title,
  message,
  allowedContentTypes,
  directoryPath
);
#endif
```

<p align="center">
  <img src="images/mac/dialog/Example_MacDialogManager_ShowMultiFileDialog.png" alt="Example_MacDialogManager_ShowMultiFileDialog" width="1000" />
</p>
- Receive results via events.

```csharp
// filePaths: Selected file paths. Null when cancelled or on error.
// fileCount: Returned file count (-1 when cancelled or on error).
// directoryURL: Directory URL used for selection. Null when cancelled or on error.
// isCancelled: True if the user cancelled.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnMultiFileDialogResult(
  string[]? filePaths,
  int fileCount,
  string? directoryURL,
  bool isCancelled,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowFolderDialog - Folder picker dialog

- Import the namespace.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- Register events.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.FolderDialogResult += OnFolderDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// Title (required).
string title = "Select a folder";
// Message (optional).
string message = "Please select a folder to open.";
// Initial directory (defaults to OS value).
string? directoryPath = null;
MacDialogManager.Instance.ShowFolderDialog(
  title,
  message,
  directoryPath
);
#endif
```

<p align="center">
  <img src="images/mac/dialog/Example_MacDialogManager_ShowFolderDialog.png" alt="Example_MacDialogManager_ShowFolderDialog" width="1000" />
</p>
- Receive results via events.

```csharp
// folderPaths: Selected folder paths. Null when cancelled or on error.
// folderCount: Returned folder count (-1 when cancelled or on error).
// directoryURL: Directory URL used for selection. Null when cancelled or on error.
// isCancelled: True if the user cancelled.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnFolderDialogResult(
  string[]? folderPaths,
  int folderCount,
  string? directoryURL,
  bool isCancelled,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowMultiFolderDialog - Multi-folder picker dialog

- Import the namespace.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- Register events.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.MultiFolderDialogResult += OnMultiFolderDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// Title (required).
string title = "Select folders";
// Message (optional).
string message = "Please select folders to open.";
// Initial directory (defaults to OS value).
string? directoryPath = null;
MacDialogManager.Instance.ShowMultiFolderDialog(
  title,
  message,
  directoryPath
);
#endif
```

<p align="center">
  <img src="images/mac/dialog/Example_MacDialogManager_ShowMultiFolderDialog.png" alt="Example_MacDialogManager_ShowMultiFolderDialog" width="1000" />
</p>
- Receive results via events.

```csharp
// folderPaths: Selected folder paths. Null when cancelled or on error.
// folderCount: Returned folder count (-1 when cancelled or on error).
// directoryURL: Directory URL used for selection. Null when cancelled or on error.
// isCancelled: True if the user cancelled.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnMultiFolderDialogResult(
  string[]? folderPaths,
  int folderCount,
  string? directoryURL,
  bool isCancelled,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowSaveFileDialog - Save file dialog

- Import the namespace.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- Register events.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.SaveFileDialogResult += OnSaveFileDialogResult;
#endif
```

- Show the dialog.

```csharp
// Guard: macOS (Player) only. Avoid native calls in the Editor.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// Title (required).
string title = "Save File";
// Message (optional).
string message = "Choose a destination";
// Default file name (defaults to OS value).
string defaultFileName = "default.txt";
// Allowed file extensions (defaults to OS values).
string[] allowedContentTypes = { "txt" };
// Initial directory (defaults to OS value).
string? directoryPath = null;
MacDialogManager.Instance.ShowSaveFileDialog(
  title,
  message,
  defaultFileName,
  allowedContentTypes,
  directoryPath
);
#endif
```

<p align="center">
  <img src="images/mac/dialog/Example_MacDialogManager_ShowSaveFileDialog.png" alt="Example_MacDialogManager_ShowSaveFileDialog" width="600" />
</p>
- Receive results via events.

```csharp
// filePath: Saved file path. Null if cancelled or failed.
// fileCount: Returned path count (1 on success, -1 when cancelled or on error).
// directoryURL: Directory URL used for saving. Null when cancelled or on error.
// isCancelled: True if the user cancelled.
// isSuccess: True on success.
// errorMessage: Error details (null on success).

private void OnSaveFileDialogResult(
  string? filePath,
  int fileCount,
  string? directoryURL,
  bool isCancelled,
  bool isSuccess,
  string? errorMessage
)
```
