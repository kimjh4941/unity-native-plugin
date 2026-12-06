# Unity Native Toolkit (Unity 6)

[English](index.md) | [Korean](index.ko.md) | [Japanese](index.ja.md)

- A toolkit that provides native features for Unity 6+.
- The package includes native plugins and sample scenes for Android/iOS/Windows/macOS, and exposes native features such as dialogs, notifications, and sharing via singleton APIs per platform.
- On Android, the build adds the native libraries and their Gradle dependencies by itself. On iOS, Unity links and embeds the native libraries by itself. On macOS, the build links and embeds the native libraries in the exported Xcode project by itself.

# Version

## 1.15.0

# Supported OS Versions

- Android 12+
- iOS 18+
- Windows 11+
- macOS 15+

## Android requirements

- Unity: 6000.0.61f1, 6000.3.1f1, 6000.4.1f1 or later. The AndroidX dependencies of the native libraries need Android Gradle Plugin 8.9.1.
- Minimum API Level: 31 (Android 12).
- Scripting Backend: IL2CPP. Mono is not supported (Unity's Mono builds ARMv7 only on Android).
- Target Architectures: ARM64 (x86_64 also works). A build that also targets ARMv7 (32-bit) stops with a message before Gradle runs.
- Gradle: nothing to set up. The build adds the runtime dependencies of the native libraries to `unityLibrary/build.gradle`.
- Initialization: the native library initializes itself when the app starts, through AndroidX App Startup (`androidx.startup.InitializationProvider`, which the native libraries add to the merged manifest). Keep it. If your app removes App Startup, every call fails until you initialize the library yourself before the first call: `new AndroidJavaClass("com.jonghyunkim.nativetoolkit.capi.NativeToolkitCApi").GetStatic<AndroidJavaObject>("INSTANCE").Call<AndroidJavaObject>("init", activity)`.

## Changes in 1.13.0 (Android)

Since 1.13.0 every Android feature runs on native-toolkit's C ABI 2.0.0. The Android types moved from `JonghyunKim.NativeToolkit.Runtime.<Feature>` to `JonghyunKim.NativeToolkit.Runtime.Android.<Feature>`, the Android types without the `Android` prefix were renamed, and the 1.x native libraries and "Configure Gradle Project" were removed. Unity does not update your scripts for you. What to change, per feature: [Dialog](dialog.md#changes-in-1130), [Notification](notification.md#changes-in-1130), [Share](share.md#changes-in-1130), [Clipboard](clipboard.md#changes-in-1130).

## iOS requirements

- Minimum iOS: 18.0. Set Player Settings > Other Settings > Target minimum iOS Version (or the one in the active build profile) to 18.0 or later. A lower value stops the build with a message before anything else runs.
- Xcode project: nothing to set up. Unity links `ios-native-toolkit-2.0.0.xcframework` and `ios-native-toolkit-capi-2.0.0.xcframework` and embeds them in the app. After the export, the build checks that both are linked and embedded, and stops with a message when one is missing or when the project still refers to a 1.x XCFramework. This happens when you build with "Append" into an Xcode project exported with 1.13.0 or earlier: build with "Replace" instead.
- Notifications: the build adds a native file (`NtkNotificationInstaller.mm`) to UnityFramework, which sets up notification handling when the app starts. How to leave it out, and how it works with other notification packages: [Notification](notification.md).

## Changes in 1.14.0 (iOS)

Since 1.14.0 every iOS feature runs on native-toolkit's C ABI 2.0.0. The iOS types moved from `JonghyunKim.NativeToolkit.Runtime.<Feature>` to `JonghyunKim.NativeToolkit.Runtime.iOS.<Feature>`, the five notification payload types without a prefix were replaced on iOS by `Ios` types, `IosShareJsonBuilder`, `IosClipboardJsonBuilder` and the six unused delegate types nested in `IosDialogManager` were removed, and the 1.x native libraries and "Configure Xcode Project" for iOS were removed. Unity does not update your scripts for you. What to change, per feature: [Dialog](dialog.md#changes-in-1140), [Notification](notification.md#changes-in-1140), [Share](share.md#changes-in-1140), [Clipboard](clipboard.md#changes-in-1140).

## macOS requirements

- Minimum macOS: 15.0. Set Player Settings > Other Settings > Minimum macOS Version (or the one in the active build profile) to 15.0 or later. A lower value stops the build with a message before anything else runs.
- Create Xcode Project: required. Turn on Create Xcode Project in Build Profiles > macOS, export, and build the app from the exported Xcode project in Xcode. In the macOS Editor, with it off, the build stops with a message before anything else runs, even in an app that uses no macOS feature. A build that the Test Runner makes to run tests on a macOS Player also stops when it is off (read from the code; not tried with the Test Runner). The Windows Editor does not stop the build (see the next item).
- Build on a macOS Editor. The Create Xcode Project check and the post-export step run only in the macOS Editor. A macOS build from the Windows Editor does not stop and gives an app, but the app has no native libraries and every macOS feature fails as unavailable (a build from the Windows Editor was not tried).
- Xcode project: nothing to set up. On every export, the post-export step links `mac-native-toolkit-2.0.0.xcframework` and `mac-native-toolkit-capi-2.0.0.xcframework`, embeds them in the app, and adds the notification setup to `Main.cpp` (with IL2CPP it also passes the library to the link of `GameAssembly`). Building with "Append" into a project exported with 1.14.0 or earlier that still refers to the 1.x library stops the build: build with "Replace" instead.
- Notifications: the code added to `Main.cpp` sets the notification delegate when the app starts (nothing appears on screen). How to leave it out, and how it works with other notification packages: [Notification](notification.md).
- Signing and the Hardened Runtime: to turn on the Hardened Runtime, sign the app and both libraries with a certificate of the same team; `com.apple.security.cs.disable-library-validation` is then not needed. With an ad-hoc signature and the Hardened Runtime, the libraries do not load without `disable-library-validation`, and the app quits right after launch. A Mono build needs `com.apple.security.cs.allow-jit` (IL2CPP does not).
- App Sandbox: to use the open and save panels ([Dialog](dialog.md)), add `com.apple.security.files.user-selected.read-write` (Xcode: Signing & Capabilities > App Sandbox > User Selected File).
- Architecture: both libraries contain Apple silicon and Intel. The app's architecture follows Architecture in the build profile (the package does not change it). To run on an Intel Mac, set Architecture to Intel 64-bit or Intel 64-bit + Apple silicon; the sample's macOS Profile is Apple silicon only. An Intel 64-bit app was checked with every feature under Rosetta on macOS 15 and 26 VMs.
- Unity: 6000.0 or later. Every feature was checked with 6000.4.2f1; installing, building and launching were checked with 6000.0.44f1.

## Changes in 1.15.0 (macOS)

Since 1.15.0 every macOS feature runs on native-toolkit's C ABI 2.0.0. The macOS types moved from `JonghyunKim.NativeToolkit.Runtime.<Feature>` to `JonghyunKim.NativeToolkit.Runtime.macOS.<Feature>`. The macOS types without a prefix (`DialogButton`, `DialogOptions`, `IconConfiguration` and the four notification payload types) were also renamed with `Mac`. The old namespaces (`Runtime.Dialog`, `Runtime.Notification`, `Runtime.Share`, `Runtime.Clipboard`) were removed, so also delete any old `using` line left in code that does not use the Mac types. `DialogButtonsWrapper`, `LocationTriggerPayload`, `MacShareJsonBuilder`, `MacClipboardJsonBuilder`, the 1.x native library (`UnityMacPlugin.framework`) and "Configure Xcode Project" for macOS were removed. A macOS build needs Create Xcode Project and macOS 15.0 or later ([macOS requirements](#macos-requirements)). Unity does not update your scripts for you. What to change, per feature: [Dialog](dialog.md#changes-in-1150), [Notification](notification.md#changes-in-1150), [Share](share.md#changes-in-1150), [Clipboard](clipboard.md#changes-in-1150).

# Features

## Android

- Dialog features
  - Basic dialog
  - Confirmation dialog
  - Single choice dialog
  - Multi choice dialog
  - Text input dialog
  - Login dialog

- Notification features
  - Immediate notifications
  - Scheduled notifications
  - Progress foreground service
  - Notification actions
  - Full-screen notifications
  - Custom view notifications

- Share features
  - Share text / URL
  - Share image / multiple images
  - Share file / multiple files
  - Custom Chooser actions (API 34+)
  - Rich preview
  - Direct Share target registration
  - Share with callback
  - Cancel pending callback

- Clipboard features
  - Copy plain text / HTML text / URI / multiple text
  - Sensitive-content preview suppression (Android 13+)
  - Read clipboard content / check for a clip / get metadata without touching the clip body
  - Observe clipboard changes
  - Game use cases: invite codes, pasting a code, copying a screenshot

## iOS

- Dialog features
  - Basic dialog
  - Confirmation dialog
  - Destructive dialog
  - Action sheet
  - Text input dialog
  - Login dialog
- Notification features
  - Request permission / check authorization status / open notification settings
  - Immediate notifications (including attachment sample)
  - Scheduled notifications (time interval / calendar / location)
  - Update / cancel / remove delivered / fetch state
  - Badge count management
  - Category registration / actions / text input actions
- Share features
  - Share text / URL / URL with preview
  - Share image / multiple images
  - Share file / multiple files
  - Share text and URL together
  - Share with subject
  - Exclude specific activities from the share sheet
- Clipboard features
  - Copy plain text / HTML text / URL / image file / image data / color / custom data
  - Copy multiple text items and multi-representation items
  - Copy options: local only and expiration
  - Append items without replacing the content
  - Read items, read raw data by type, and take a snapshot without reading the content
  - Load an item as text, URL, image, or file, and cancel running loads
  - Detect data patterns and detected values in the pasteboard text
  - Named and unique pasteboards: create, use, and remove
  - Observe clipboard changes and check for a change on foreground return

## Windows

- Dialog features
  - Basic dialog
  - File picker dialog
  - Multi-file picker dialog
  - Folder picker dialog
  - Multi-folder picker dialog
  - Save file dialog

- Notification features
  - Immediate notifications
  - Scheduled notifications
  - Cancel scheduled notifications
  - Progress-bar notifications
  - Remove notifications by tag or remove all
  - Query notification permission setting
  - Open system notification settings
  - Notification activation events (including cold-start activation)

- Clipboard features
  - Copy plain text / HTML / files / image / custom format
  - Copy several formats in one write
  - Exclude a copy from clipboard history, from the cloud clipboard, or from both
  - Paste plain text / HTML / files / image / custom format
  - Inspect the available formats, the preferred one, and whether one is present
  - Deferred rendering: hand over a provider per format and build the bytes on demand
  - Clipboard history: read, restore, delete, clear unpinned, and cancel a request
  - Clipboard and history change events

## macOS

- Dialog features
  - Basic dialog
  - File picker dialog
  - Multi-file picker dialog
  - Folder picker dialog
  - Multi-folder picker dialog
  - Save file dialog

- Notification features
  - Request permission / check authorization status / open system notification settings
  - Immediate notifications
  - Scheduled notifications (time interval / calendar)
  - Update / cancel / remove delivered notifications
  - Fetch scheduled and delivered notification lists
  - Badge count management
  - Category registration / actions / text input actions

- Share features
  - Share text / URL
  - Share image / multiple images
  - Share file / multiple files
  - Share text and URL together
  - Share excluding services
  - Share via a named service (e.g. Mail)

- Clipboard features
  - Copy plain text / HTML / URL / custom data
  - Copy multiple items and multiple representations
  - Append to the clipboard with ownership
  - Read the clipboard, read one type, and take a snapshot without reading payloads
  - Detect patterns, values and metadata (macOS 15.4 or later)
  - Named and unique pasteboards
  - Observe clipboard changes and check for a change on foreground return
  - Local-only copies that stay off Universal Clipboard

# Getting Started

## Installation

- Open Unity 6.
- Window -> Package Manager.
- Select "install from Git URL...".
- Enter the Git URL for this package:
  - https://github.com/kimjh4941/unity-native-plugin.git?path=/Packages/com.jonghyunkim.nativetoolkit#1.15.0
- Click "install".
- Requirements:
  - Unity 6+ (Android: 6000.0.61f1, 6000.3.1f1, 6000.4.1f1 or later)
  - Dependencies: Localization, Addressables, Input System

## Samples

- Open Unity 6.
- Window -> Package Manager.
- Unity Package Manager -> Native Toolkit -> Samples -> Import.
- Tools -> Native Toolkit -> Sample.
  <p align="center">
    <img src="images/editor/NativeToolkitSample.png" alt="NativeToolkitSample" width="720" />
  </p>

- Android sample
  - The sample UI appears in the Game view.
  - From Build Profiles, run "Android Profile" -> Export.
  - Install the sample app from Android Studio.
    - <a href="https://developer.android.com/studio" target="_blank" rel="noopener noreferrer">Reference</a>

- iOS sample
  - The sample UI appears in the Game view.
  - From Build Profiles, run "iOS Profile" -> Build. The built Xcode project already links and embeds the NativeToolkit libraries.
  - Install the sample app from Xcode.
    - <a href="https://developer.apple.com/xcode" target="_blank" rel="noopener noreferrer">Reference</a>

- Windows sample
  - The sample UI appears in the Game view.
  - From Build Profiles, run "Windows Profile" -> Build.
  - Run "Unity NativeToolkit.exe" from the build output folder.

- macOS sample
  - The sample UI appears in the Game view.
  - From Build Profiles, run "macOS Profile" -> Build (Create Xcode Project is on). The built Xcode project already links and embeds the NativeToolkit libraries.
  - Build and run the sample app in Xcode.
    - <a href="https://developer.apple.com/xcode" target="_blank" rel="noopener noreferrer">Reference</a>

# API Usage

- [Dialog](dialog.md)
- [Notification](notification.md)
- [Share](share.md)
- [Clipboard](clipboard.md)
