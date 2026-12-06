# 다이얼로그

언어:

- 한국어（이 페이지）
- English: [dialog.md](dialog.md)
- 日本語: [dialog.ja.md](dialog.ja.md)

← [매뉴얼 상단으로 돌아가기](index.ko.md)

---

## 목차

- [Android](#android)
  - [1.13.0 변경 사항](#1130-변경-사항)
  - [AndroidDialogManager](#androiddialogmanager)
- [iOS](#ios)
  - [1.14.0 변경 사항](#1140-변경-사항)
  - [IosDialogManager](#iosdialogmanager)
- [Windows](#windows)
  - [1.12.0 변경 사항](#1120-변경-사항)
  - [WindowsDialogManager](#windowsdialogmanager)
- [macOS](#macos)
  - [1.15.0 변경 사항](#1150-변경-사항)
  - [MacDialogManager](#macdialogmanager)

---

## Android

### 1.13.0 변경 사항

1.13.0부터 Android 다이얼로그는 native-toolkit의 C ABI 2.0.0(`libntk.so`)으로 동작합니다. 메서드, 이벤트, 인수와 기본값은 바뀌지 않았습니다. 1.12.0과 다른 점은 다음과 같습니다.

#### 코드 수정 방법

- Android 코드의 `using JonghyunKim.NativeToolkit.Runtime.Dialog;`를 `using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;`로 바꿔 주세요. macOS 코드의 줄은 그대로 두세요(해당 타입은 옮겨지지 않았습니다). macOS 타입도 1.15.0에서 옮겨졌습니다([1.15.0 변경 사항](#1150-변경-사항) 참고). iOS 타입은 1.14.0에서 옮겨졌습니다([1.14.0 변경 사항](#1140-변경-사항) 참고).
- Dialog 타입은 이름이 바뀌지 않았으므로, 고칠 것은 위의 `using` 줄뿐입니다. Unity는 자동으로 고쳐 주지 않습니다. API Updater는 이 패키지의 타입에 대한 참조를 다시 쓰지 않으므로, 1.12.0의 이름을 그대로 쓰는 스크립트는 컴파일에 실패합니다. 이 페이지의 예처럼 `#if UNITY_ANDROID && !UNITY_EDITOR` 안에 작성한 코드는 Editor에서 컴파일되지 않으므로, 오류는 Android Player를 빌드할 때 처음 나타납니다.

#### Android 전체 기능에 공통인 호환성이 깨지는 변경

- **1.x 네이티브 라이브러리를 더 이상 포함하지 않습니다.** `android-native-toolkit-1.3.0.aar`와 `unity-android-native-toolkit-1.3.0.aar`를 제거했습니다. 패키지에 포함된 것은 `android-native-toolkit-2.0.0.aar`와 `android-native-toolkit-capi-2.0.0.aar`(native-toolkit의 C ABI 2.0.0)입니다. 이 라이브러리의 클래스(`android.unity.*`, `android.library.*`)를 직접 호출하던 코드는 동작하지 않습니다.
- **"Configure Gradle Project"가 없어졌습니다.** 메뉴 Tools > Native Toolkit > Android > Configure Gradle Project와 그 창을 삭제했습니다. 실행 시 필요한 라이브러리(`kotlin-stdlib` 2.2.21, `kotlinx-coroutines-core` 1.9.0을 포함한 7개)는 빌드가 `unityLibrary/build.gradle`에 직접 추가합니다. Kotlin Gradle 플러그인은 더 이상 적용하지 않습니다. 직접 만든 Gradle 템플릿이나 EDM4U를 사용한다면 버전이 충돌하지 않는지 확인해 주세요.
- **64비트와 IL2CPP만 지원합니다.** ARMv7(32비트)도 포함하는 빌드는 메시지를 표시하고 중단됩니다. Mono는 지원하지 않습니다. [Android 요구 사항](index.ko.md#android-요구-사항)을 참고해 주세요.

#### 다이얼로그 동작의 차이

| 상황 | 1.12.0 | 1.13.0 |
| --- | --- | --- |
| 단일 선택·다중 선택 다이얼로그를 뒤로가기나 바깥 터치로 닫음 | `checkedItem` / `checkedItems`에 그 시점의 선택이 들어 있었음 | 둘 다 `null`입니다. `buttonText = "Cancel"`, `isSuccess = true`, `errorMessage = ""`는 그대로입니다 |
| `checkedItem`이 -1보다 작거나 항목 수 이상 | 아무것도 선택되지 않은 다이얼로그가 표시되고, 긍정 버튼을 누르면 전달한 값이 그대로 반환됨 | 다이얼로그는 표시되지 않고, 바로 `"checkedItem is out of range."` 이벤트가 발생합니다. Editor에서도 같습니다. `-1`(선택 없음)은 지금처럼 사용할 수 있습니다 |
| `checkedItems`가 항목보다 김 | 전달한 길이 그대로 반환됨 | 항목 수에 맞춰 자릅니다 |
| `checkedItems`가 항목보다 짧음 | 지원하지 않음(Android 메인 스레드에서 예외가 나서 앱이 종료되는 것으로 보임) | 모자란 부분을 `false`로 채웁니다 |
| `singleChoiceItems` / `multiChoiceItems`에 `null` 요소가 있음 | 그대로 Android에 전달했고, 앱이 종료될 수 있었음. Editor에서는 경고만 표시하고 통과 | 다이얼로그는 표시되지 않고, 바로 `"singleChoiceItems cannot contain null."` / `"multiChoiceItems cannot contain null."` 이벤트가 발생합니다. Editor에서도 같습니다 |
| 문자열 중간의 U+0000 | 그대로 전달 | 그 위치에서 잘립니다 |
| 문자열 안의 짝이 맞지 않는 서로게이트 | 그대로 | 전달하는 문자열과 돌아오는 문자열 모두 U+FFFD로 바뀝니다 |
| 앱이 전면에 없을 때 호출 | `"Failed to <method>: <예외 메시지>"` | `"Failed to <method>: the app is not in the foreground."` |
| 시스템이 다이얼로그를 닫음(호스트나 Activity가 종료됨) | 이벤트가 발생하지 않았음 | 실패 이벤트 `"Failed to <method>: the dialog was closed by the system."`이 발생합니다 |
| 전면 Activity가 `FragmentActivity`가 아님 | `"Failed to cast context to FragmentActivity"` | 투명한 호스트 Activity에 다이얼로그를 표시합니다. Unity의 Activity는 `FragmentActivity`이므로 보통은 해당하지 않습니다 |
| 오류 메시지 | 예외 메시지를 포함했음 | 아래 표의 정해진 문구입니다 |
| 로그 | 검사 실패는 오류로 출력. 입력·사용자 이름·비밀번호를 그대로 출력 | 검사 실패는 경고로 출력합니다. 입력·사용자 이름·비밀번호는 길이만 출력합니다. 샘플 씬도 비밀번호는 길이만 표시합니다 |
| `Initialize()` | 네이티브 브리지에 연결 | 네이티브 라이브러리를 사용할 수 있는지 로그로 출력할 뿐입니다. 호출하지 않아도 됩니다 |

`errorMessage`의 문구는 다음과 같습니다. `<method>`에는 1.12.0과 같은 이름(`showDialog`, `showConfirmDialog`, `showSingleChoiceItemDialog`, `showMultiChoiceItemDialog`, `showTextInputDialog`, `showLoginDialog` 중 하나)이 들어갑니다. "바로"는 `Show*` 메서드가 반환되기 전에, "나중"은 반환된 뒤에 이벤트가 발생한다는 뜻입니다.

| 원인 | 시점 | `errorMessage` |
| --- | --- | --- |
| 제목·메시지·선택 항목이 비어 있음(변경 없음) | 바로 | `"Title cannot be null or empty."` / `"Message cannot be null or empty."` / `"singleChoiceItems cannot be null or empty."` / `"multiChoiceItems cannot be null or empty."` |
| `null` 요소 | 바로 | `"singleChoiceItems cannot contain null."` / `"multiChoiceItems cannot contain null."` |
| `checkedItem`이 범위를 벗어남 | 바로 | `"checkedItem is out of range."` |
| 네이티브 라이브러리를 사용할 수 없음(1.12.0에서는 `"pluginInstance is null"`) | 바로 | `"Failed to <method>: the native library is not available (libntk.so ships for arm64-v8a and x86_64 only)."` |
| 네이티브 라이브러리가 아직 초기화되지 않음 | 바로 | `"Failed to <method>: the native library is not initialized yet."` |
| 라이브러리가 요청을 거부함(이 패키지의 결함) | 바로 | `"Failed to <method>: the request was rejected (INVALID_PARAMETER)."`(또는 `NOT_SUPPORTED`) |
| 라이브러리가 그 밖의 이유로 호출을 받지 않음 | 바로 | `"Failed to <method>: <name>."`(`<name>`은 오류 이름. `OUT_OF_MEMORY`, `UNKNOWN` 등) |
| 앱이 전면에 없음 | 나중 | `"Failed to <method>: the app is not in the foreground."` |
| 다이얼로그 호스트를 시작할 수 없음 | 나중 | `"Failed to <method>: the dialog host could not be started."` |
| 다이얼로그를 표시할 수 없음 | 나중 | `"Failed to <method>: the dialog could not be shown."` |
| 시스템이 다이얼로그를 닫음 | 나중 | `"Failed to <method>: the dialog was closed by the system."` |
| 호출이 받아들여진 뒤의 그 밖의 실패 | 나중 | `"Failed to <method>: <name>."` |
| C#의 예외(변경 없음) | 바로 | `"Internal error: <예외 메시지>"` |

### AndroidDialogManager

#### ShowDialog - 기본 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.DialogResult += OnDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
// 제목 (필수)
string title = "Hello from Unity";
// 메시지 (필수)
string message = "This is a native Android dialog!";
// 버튼 텍스트 (기본값: "OK")
string buttonText = "OK";
// 바깥 터치로 닫기 허용 (기본값: true)
bool cancelableOnTouchOutside = false;
// 뒤로가기 등으로 취소 허용 (기본값: true)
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
- 결과는 이벤트로 받습니다.

```csharp
// buttonText: 누른 버튼 텍스트. 오류 시 null.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

private void OnDialogResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowConfirmDialog - 확인 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.ConfirmDialogResult += OnConfirmDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
// 제목 (필수)
string title = "Confirmation";
// 메시지 (필수)
string message = "Do you want to proceed with this action?";
// 부정 버튼 텍스트 (기본값: "No")
string negativeButtonText = "No";
// 긍정 버튼 텍스트 (기본값: "Yes")
string positiveButtonText = "Yes";
// 바깥 터치로 닫기 허용 (기본값: true)
bool cancelableOnTouchOutside = false;
// 뒤로가기 등으로 취소 허용 (기본값: true)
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
- 결과는 이벤트로 받습니다.

```csharp
// buttonText: 누른 버튼 텍스트. 오류 시 null.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

private void OnConfirmDialogResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowSingleChoiceDialog - 단일 선택 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.SingleChoiceItemDialogResult += OnSingleChoiceItemDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
// 제목 (필수)
string title = "Please select one";
// 선택 항목 (필수)
string[] singleChoiceItems = { "Option 1", "Option 2", "Option 3" };
// 기본 선택 index (기본값: 0)
int checkedItem = 0;
// 부정 버튼 텍스트 (기본값: "Cancel")
string negativeButtonText = "Cancel";
// 긍정 버튼 텍스트 (기본값: "OK")
string positiveButtonText = "OK";
// 바깥 터치로 닫기 허용 (기본값: true)
bool cancelableOnTouchOutside = false;
// 뒤로가기 등으로 취소 허용 (기본값: true)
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
- 결과는 이벤트로 받습니다.

```csharp
// buttonText: 누른 버튼 텍스트. 오류 시 null.
// checkedItem: 선택된 index. 오류, 부정 버튼, 선택 없음, 뒤로가기나 바깥 터치로 닫은 경우 null.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

private void OnSingleChoiceItemDialogResult(
  string? buttonText,
  int? checkedItem,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowMultiChoiceDialog - 다중 선택 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.MultiChoiceItemDialogResult += OnMultiChoiceItemDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
// 제목 (필수)
string title = "Multiple Selection";
// 선택 항목 (필수)
string[] multiChoiceItems = { "Item 1", "Item 2", "Item 3", "Item 4" };
// 기본 선택 상태 (기본값: 모두 false)
bool[] checkedItems = { false, true, false, true };
// 부정 버튼 텍스트 (기본값: "Cancel")
string negativeButtonText = "Cancel";
// 긍정 버튼 텍스트 (기본값: "OK")
string positiveButtonText = "OK";
// 바깥 터치로 닫기 허용 (기본값: true)
bool cancelableOnTouchOutside = false;
// 뒤로가기 등으로 취소 허용 (기본값: true)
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
- 결과는 이벤트로 받습니다.

```csharp
// buttonText: 누른 버튼 텍스트. 오류 시 null.
// checkedItems: 선택 상태. 오류, 부정 버튼, 뒤로가기나 바깥 터치로 닫은 경우 null.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

private void OnMultiChoiceItemDialogResult(
  string? buttonText,
  bool[]? checkedItems,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowInputDialog - 입력 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.TextInputDialogResult += OnTextInputDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
// 제목 (필수)
string title = "Text Input";
// 메시지 (필수)
string message = "Please enter your name";
// 플레이스홀더 (기본값: 빈 문자열)
string placeholder = "Enter here...";
// 부정 버튼 텍스트 (기본값: "Cancel")
string negativeButtonText = "Cancel";
// 긍정 버튼 텍스트 (기본값: "OK")
string positiveButtonText = "OK";
// 입력이 비어있어도 긍정 버튼 활성화 (기본값: false)
bool enablePositiveButtonWhenEmpty = false;
// 바깥 터치로 닫기 허용 (기본값: true)
bool cancelableOnTouchOutside = false;
// 뒤로가기 등으로 취소 허용 (기본값: true)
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
- 결과는 이벤트로 받습니다.

```csharp
// buttonText: 누른 버튼 텍스트. 오류 시 null.
// inputText: 입력된 텍스트. 오류 시 null.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

private void OnTextInputDialogResult(
  string? buttonText,
  string? inputText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowLoginDialog - 로그인 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.LoginDialogResult += OnLoginDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: Android (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
// 제목 (필수)
string title = "Login";
// 메시지 (필수)
string message = "Please enter your credentials";
// 사용자명 힌트 (기본값: "Username")
string usernameHint = "Username";
// 비밀번호 힌트 (기본값: "Password")
string passwordHint = "Password";
// 부정 버튼 텍스트 (기본값: "Cancel")
string negativeButtonText = "Cancel";
// 긍정 버튼 텍스트 (기본값: "Login")
string positiveButtonText = "Login";
// 입력이 비어있어도 긍정 버튼 활성화 (기본값: false)
bool enablePositiveButtonWhenEmpty = false;
// 바깥 터치로 닫기 허용 (기본값: true)
bool cancelableOnTouchOutside = false;
// 뒤로가기 등으로 취소 허용 (기본값: true)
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
- 결과는 이벤트로 받습니다.

```csharp
// buttonText: 누른 버튼 텍스트. 오류 시 null.
// username: 입력된 사용자명. 오류 시 null.
// password: 입력된 비밀번호. 오류 시 null.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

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

### 1.14.0 변경 사항

1.14.0부터 iOS 다이얼로그는 1.x의 Unity용 브리지가 아니라 native-toolkit의 C ABI 2.0.0(`ios-native-toolkit-capi-2.0.0.xcframework`)으로 동작합니다. 메서드, 이벤트, 인수와 기본값은 바뀌지 않았습니다. 1.13.0과 다른 점은 다음과 같습니다.

#### 코드 수정 방법

- iOS 코드의 `using JonghyunKim.NativeToolkit.Runtime.Dialog;`를 `using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;`로 바꿔 주세요. macOS 코드의 줄은 그대로 두세요(`MacDialogManager`는 옮겨지지 않았습니다). macOS 타입도 1.15.0에서 옮겨졌습니다([1.15.0 변경 사항](#1150-변경-사항) 참고).
- Dialog 타입은 이름이 바뀌지 않았으므로, 아래의 제거된 델리게이트 타입을 쓰고 있지 않다면 고칠 것은 위의 `using` 줄뿐입니다. Unity는 자동으로 고쳐 주지 않습니다. API Updater는 이 패키지의 타입에 대한 참조를 다시 쓰지 않으므로, 1.13.0의 네임스페이스를 그대로 쓰는 스크립트는 컴파일에 실패합니다. 이 페이지의 예처럼 `#if UNITY_IOS && !UNITY_EDITOR` 안에 작성한 코드는 Editor에서 컴파일되지 않으므로, 오류는 iOS Player를 빌드할 때 처음 나타납니다.
- `IosDialogManager` 안의 델리게이트 타입 6개(`DialogCallback`, `ConfirmDialogCallback`, `DestructiveDialogCallback`, `ActionSheetCallback`, `TextInputDialogCallback`, `LoginDialogCallback`)는 제거되었습니다. 1.x 브리지의 콜백 타입으로, C ABI로 옮긴 뒤로는 패키지 어디에서도 쓰이지 않았습니다. 결과는 이 페이지의 예처럼 `IosDialogManager`의 이벤트로 받아 주세요.

#### iOS 전체 기능에 공통인 호환성이 깨지는 변경

- **1.x 네이티브 라이브러리를 더 이상 포함하지 않습니다.** `ios-native-toolkit-1.3.0.xcframework`와 `unity-ios-native-toolkit-1.3.0.xcframework`를 제거했습니다. 패키지에 포함된 것은 `ios-native-toolkit-2.0.0.xcframework`와 `ios-native-toolkit-capi-2.0.0.xcframework`(native-toolkit의 C ABI 2.0.0)입니다. 1.x의 Unity용 브리지(`UnityIosPlugin`)를 직접 호출하던 코드는 동작하지 않습니다. 1.13.0으로 내보낸 Xcode 프로젝트에는 덧붙여 내보낼(Append) 수 없습니다. 1.x XCFramework를 계속 참조하는 프로젝트에서는 빌드가 중단되므로, 새 폴더로 내보내 주세요(Replace).
- **"Configure Xcode Project"가 없어졌습니다.** 메뉴 Tools > Native Toolkit > iOS > Configure Xcode Project와 그 창을 삭제했습니다. XCFramework의 링크와 임베드는 `.meta` 설정에 따라 Unity가 직접 합니다. 빌드 후 처리가 내보낸 Xcode 프로젝트를 확인하고, 빠진 것이 있으면 빌드를 중단합니다.
- **iOS 18.0 이상이 필요합니다.** Player Settings > Other Settings > Target minimum iOS Version(또는 사용 중인 빌드 프로필의 같은 설정)이 18.0보다 낮으면 빌드는 메시지를 표시하고 중단됩니다. native-toolkit 2.0.0은 iOS 18.0용으로 빌드되어 있어, iOS 17 이하에서는 앱이 시작 직후에 종료됩니다. [iOS 요구 사항](index.ko.md#ios-요구-사항)을 참고해 주세요.

#### 1.13.0과의 동작 차이

| 상황 | 1.13.0 | 1.14.0 |
| --- | --- | --- |
| 앱이 전면에 있지만 활성 상태가 아닐 때(scene이 `foregroundInactive`) 호출 | 다이얼로그는 표시되지 않고, `"Failed to get root view controller"` 이벤트가 1회 발생했음 | 다이얼로그가 표시되고, 누른 버튼이 평소처럼 이벤트로 돌아옵니다 |
| 앱이 백그라운드에 있을 때 호출 | 실패 `"Failed to get root view controller"` | 실패 `"Failed to <method>: the app is not in the foreground."` |
| 표시된 뒤 버튼을 누르지 않았는데 다이얼로그가 사라짐 | 이벤트가 발생하지 않았음 | 다이얼로그가 해제될 때 실패 `"Failed to <method>: the dialog was closed by the system."`이 발생합니다. 아직 무언가가 다이얼로그를 붙잡고 있는 동안에는 발생하지 않습니다 |
| 닫히는 중인 화면 위에 표시 | UIKit이 거부해서 다이얼로그도 이벤트도 없었음 | 닫히는 중인 화면을 건너뛰고, 한 번 기다린 뒤 다이얼로그를 표시합니다. 그래도 표시할 수 없으면 `"Failed to <method>: the dialog could not be shown."` 이벤트가 발생합니다 |
| `ShowActionSheet`의 `options`에 `null` 요소가 있음 | 바로 `"Internal error: <예외 메시지>"` | 바로 `"Options cannot contain null."` |
| Editor(빌드 타깃이 iOS)에서 호출 | `"Internal error: <예외 메시지>"`(네이티브 함수를 찾지 못함)와 오류 로그 | `"Failed to <method>: the native library is not available."`와 경고 로그 |
| 바로 발생하는 실패(빈 제목 등)의 이벤트에서 핸들러가 예외를 던짐 | 예외가 `Show*`를 호출한 코드까지 전달되었음 | `"<이벤트 이름> callback error: <예외 메시지>"`(예: `DialogResult callback error: ...`)로 오류 로그에 출력하고, 호출한 쪽에는 전달되지 않습니다. 나중에 도착하는 결과의 핸들러는 1.13.0에서도 이렇게 처리되었습니다 |
| iPad 액션 시트(팝오버로 표시)의 기준점 | 루트 뷰 전체 | 최상위 화면의 중앙. iPad에서는 확인하지 않았습니다 |

`errorMessage`의 문구는 다음과 같습니다. `<method>`에는 `showDialog`, `showConfirmDialog`, `showDestructiveDialog`, `showActionSheet`, `showTextInputDialog`, `showLoginDialog` 중 하나가 들어갑니다. "바로"는 `Show*` 메서드가 반환되기 전에, "나중"은 반환된 뒤에 이벤트가 발생한다는 뜻입니다.

| 원인 | 시점 | `errorMessage` |
| --- | --- | --- |
| 제목·메시지가 비어 있음(변경 없음) | 바로 | `"Title cannot be null or empty."` / `"Message cannot be null or empty."` |
| `options`가 `null`이거나 비어 있음(변경 없음) | 바로 | `"Options cannot be null or empty."` |
| `options`에 `null` 요소가 있음 | 바로 | `"Options cannot contain null."` |
| 네이티브 라이브러리를 사용할 수 없음(Editor 등) | 바로 | `"Failed to <method>: the native library is not available."` |
| 라이브러리가 요청을 거부함(이 패키지의 결함) | 바로 | `"Failed to <method>: the request was rejected (<name>)."`(`<name>`은 오류 이름. `INVALID_PARAMETER` 등) |
| C#의 예외(변경 없음) | 바로 | `"Internal error: <예외 메시지>"` |
| 앱이 전면에 없음 | 나중 | `"Failed to <method>: the app is not in the foreground."` |
| 다이얼로그를 표시할 수 없음 | 나중 | `"Failed to <method>: the dialog could not be shown."` |
| 시스템이 다이얼로그를 닫음 | 나중 | `"Failed to <method>: the dialog was closed by the system."` |
| 호출이 받아들여진 뒤의 그 밖의 실패 | 나중 | `"Failed to <method>: <name>."` |

바뀌지 않은 것: 메서드, 이벤트와 그 인수, 기본값. 각 다이얼로그가 돌려주는 버튼 문구(액션 시트에서는 고른 선택 항목이나 취소 버튼의 문구). 텍스트 입력과 로그인 다이얼로그에서 취소 버튼을 누르면 입력란의 값이 `null`이 되고, 비운 채로 확정하면 `""`가 되는 것. `enableConfirmWhenEmpty` / `enableLoginWhenEmpty`가 `false`이면 입력이 비어 있는 동안 버튼을 누를 수 없는 것. 다이얼로그가 표시된 동안 호출하면 그 위에 겹쳐 표시되는 것. 앱이 백그라운드로 가도 다이얼로그가 남아 있고, 돌아온 뒤 응답할 수 있는 것. 제목·메시지·선택 항목의 검사와 그 문구. 응답한 다이얼로그는 응답한 뒤의 `Update`에서 이벤트를 1회 발생시키는 것.

### IosDialogManager

#### ShowDialog - 기본 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.DialogResult += OnDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
// 제목 (필수)
string title = "Hello from Unity";
// 메시지 (필수)
string message = "This is a native iOS dialog!";
// 버튼 텍스트 (기본값: "OK")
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
- 결과는 이벤트로 받습니다.

```csharp
// buttonText: 누른 버튼 텍스트. 오류 시 null.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

private void OnDialogResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowConfirmDialog - 확인 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.ConfirmDialogResult += OnConfirmDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
// 제목 (필수)
string title = "Confirm Action";
// 메시지 (필수)
string message = "Are you sure you want to proceed?";
// 확인 버튼 텍스트 (기본값: "OK")
string confirmButtonText = "Yes";
// 취소 버튼 텍스트 (기본값: "Cancel")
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
- 결과는 이벤트로 받습니다.

```csharp
// buttonText: 누른 버튼 텍스트. 오류 시 null.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

private void OnConfirmDialogResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowDestructiveDialog - 파괴적 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.DestructiveDialogResult += OnDestructiveDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
// 제목 (필수)
string title = "Delete File";
// 메시지 (필수)
string message = "This action cannot be undone. Are you sure?";
// 파괴적 버튼 텍스트 (기본값: "Delete")
string destructiveButtonText = "Delete";
// 취소 버튼 텍스트 (기본값: "Cancel")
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
- 결과는 이벤트로 받습니다.

```csharp
// buttonText: 누른 버튼 텍스트. 오류 시 null.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

private void OnDestructiveDialogResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowActionSheet - 액션 시트

- 네임스페이스를 임포트합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.ActionSheetResult += OnActionSheetResult;
#endif
```

- 액션 시트를 표시합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
// 제목 (필수)
string title = "Select Source";
// 메시지 (필수)
string message = "Choose where to get the file from";
// 옵션 (필수)
string[] options = { "Camera", "Photo Library", "Documents" };
// 취소 버튼 텍스트 (기본값: "Cancel")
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
- 결과는 이벤트로 받습니다.

```csharp
// buttonText: 누른 버튼 텍스트. 오류 시 null.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

private void OnActionSheetResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowTextInputDialog - 입력 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.TextInputDialogResult += OnTextInputDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
// 제목 (필수)
string title = "Enter Name";
// 메시지 (필수)
string message = "Please enter your name";
// 플레이스홀더 (기본값: 빈 문자열)
string placeholder = "Your name here";
// 확인 버튼 텍스트 (기본값: "OK")
string confirmButtonText = "OK";
// 취소 버튼 텍스트 (기본값: "Cancel")
string cancelButtonText = "Cancel";
// 입력이 비어있어도 확인 버튼 활성화 (기본값: false)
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
- 결과는 이벤트로 받습니다.

```csharp
// buttonText: 누른 버튼 텍스트. 오류 시 null.
// inputText: 입력된 텍스트. 오류 시나 취소 버튼을 누른 경우 null.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

private void OnTextInputDialogResult(
  string? buttonText,
  string? inputText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowLoginDialog - 로그인 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.LoginDialogResult += OnLoginDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: iOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_IOS && !UNITY_EDITOR
// 제목 (필수)
string title = "Login Required";
// 메시지 (필수)
string message = "Please enter your credentials";
// 사용자명 플레이스홀더 (기본값: "Username")
string usernamePlaceholder = "Username";
// 비밀번호 플레이스홀더 (기본값: "Password")
string passwordPlaceholder = "Password";
// 로그인 버튼 텍스트 (기본값: "Login")
string loginButtonText = "Login";
// 취소 버튼 텍스트 (기본값: "Cancel")
string cancelButtonText = "Cancel";
// 입력이 비어있어도 로그인 버튼 활성화 (기본값: false)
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
- 결과는 이벤트로 받습니다.

```csharp
// buttonText: 누른 버튼 텍스트. 오류 시 null.
// username: 입력된 사용자명. 오류 시나 취소 버튼을 누른 경우 null.
// password: 입력된 비밀번호. 오류 시나 취소 버튼을 누른 경우 null.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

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

### 1.12.0 변경 사항

1.12.0부터 Windows 대화상자는 native-toolkit의 C ABI 2.0.0(`windows-native-toolkit-capi-2.0.0.dll`)으로 동작합니다. 메서드, 이벤트, 인수는 바뀌지 않았습니다. 1.11.0과 다른 점은 다음과 같습니다.

- **네임스페이스.** `WindowsDialogManager`, `Win32MessageBox`, `WindowsDialogErrorCodes`는 `JonghyunKim.NativeToolkit.Runtime.Windows.Dialog`에 있습니다. Windows 코드의 `using JonghyunKim.NativeToolkit.Runtime.Dialog;`를 바꿔 주세요. iOS / macOS 타입의 네임스페이스는 그대로입니다(macOS 타입은 1.15.0에서 옮겨졌습니다. [1.15.0 변경 사항](#1150-변경-사항) 참고). Android 타입은 1.13.0에서 옮겨졌습니다([1.13.0 변경 사항](#1130-변경-사항) 참고).
- **Editor.** Windows 타입은 Editor에서도 컴파일됩니다. Editor에서 호출하면 대화상자는 표시되지 않고, 이벤트로 `-5`가 전달됩니다.
- **예약된 오류 코드.** `errorCode`에는 OS 값 외에 아래 값이 들어올 수 있습니다. OS의 `HRESULT`도 음수이므로, 부호가 아니라 상수와 비교해 주세요.

| 상수(`WindowsDialogErrorCodes`) | 값 | 의미 |
| --- | --- | --- |
| `Cancelled` | -1 | 파일·폴더 대화상자에서 사용자가 취소함(`isCancelled = true`, `isSuccess = true`) |
| `InvalidArgument` | -2 | 대화상자를 표시하기 전에 거부함(빈 제목·메시지, 사용할 수 없는 플래그, 패턴이 없는 필터) |
| `Unknown` | -3 | 더 자세히 설명할 수 없는 실패 |
| `NativeUnavailable` | -4 | 네이티브 라이브러리가 없거나, 함수가 없거나, 불러올 수 없거나, C ABI 2.x가 아님 |
| `PlatformUnavailable` | -5 | Windows Player가 아님(Editor 등). 대화상자는 표시되지 않음 |

| 상황 | 1.11.0 | 1.12.0 |
| --- | --- | --- |
| `bufferSize` | 버퍼 크기로 사용했고, 넘으면 실패 | 무시됩니다. 경로 하나는 1023자까지, 여러 개 선택은 전체 32768자까지이며, 넘으면 OS 오류 코드가 반환됩니다 |
| 빈 제목·메시지 | 빈 대화상자가 표시되고 이벤트가 최대 3번 | 대화상자는 표시되지 않고 `-2` 이벤트가 1번 |
| `MB_SYSTEMMODAL`, `MB_TASKMODAL`, `MB_RIGHT`, `MB_RTLREADING` | 그대로 Windows에 전달 | 대화상자는 표시되지 않고 `-2`. 사용할 수 있는 것은 버튼 7종, 아이콘 4종, 기본 버튼 4종, `MB_APPLMODAL`, `MB_TOPMOST`, `MB_HELP`(0x4000) |
| 패턴이 없는 필터 쌍 | 그대로 Windows에 전달 | `-2` |
| 패턴 안의 빈 요소(`"*.txt;;*.log"`) | 그대로 Windows에 전달 | `"*.txt;*.log"`로 정리 |
| 쌍이 없는 필터(`""`) | 빈 필터 | "모든 파일" 한 쌍 |
| `ShowSaveFileDialog`의 `defExt = ""` | 선택한 필터의 확장자를 Windows가 붙임(`new` → `new.txt`) | 입력한 이름 그대로 반환됩니다(`new` → `new`). 확장자가 필요하면 `defExt`를 전달해 주세요(기본값 `"txt"`이면 `new.txt`) |
| `ShowFolderDialog`의 `title = ""` | 빈 제목 | 시스템 제목 |
| 드라이브 루트에서 여러 파일 선택 | `C:\\a.txt` | `C:\a.txt` |
| 메시지 상자가 0을 반환하고 OS 오류도 없음 | `(0, true, null)` | `(0, false, -3)` |
| 네이티브 라이브러리가 없거나 불러올 수 없음 | 호출 시 예외 | 예외 없이 이벤트로 `-4` |
| 그 밖의 C# 쪽 예외 | 호출한 쪽으로 예외 | 예외 없이 이벤트로 `-3` |
| 문자열 안의 짝이 맞지 않는 서로게이트 | 그대로 | U+FFFD로 바뀜 |

### WindowsDialogManager

#### ShowDialog - 기본 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.AlertDialogResult += OnAlertDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// 제목 (필수)
string title = "Native Windows Dialog";
// 메시지 (필수)
string message = "This is a native Windows dialog!";
// 버튼: OK + Cancel (기본값: MB_OK)
uint buttons = Win32MessageBox.MB_OKCANCEL;
// 아이콘: 정보 (기본값: MB_ICONINFORMATION)
uint icon = Win32MessageBox.MB_ICONINFORMATION;
// 기본 버튼: 두번째 (기본값: MB_DEFBUTTON1)
uint defbutton = Win32MessageBox.MB_DEFBUTTON2;
// 옵션: 앱 모달 (기본값: MB_APPLMODAL)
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
- 결과는 이벤트로 받습니다.

```csharp
// result: 누른 버튼 식별자. 오류 시 null.
// isSuccess: 성공 시 true.
// errorCode: 오류 코드 (성공 시 null).

private void OnAlertDialogResult(
  int? result,
  bool isSuccess,
  int? errorCode
)
```

#### ShowFileDialog - 파일 선택 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.FileDialogResult += OnFileDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// 버퍼 크기 (기본값: 1024)
uint bufferSize = 1024;
// 필터 (기본값: "All Files\0*.*\0\0")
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
- 결과는 이벤트로 받습니다.

```csharp
// filePath: 선택된 경로. 취소/실패 시 null.
// isCancelled: 사용자가 취소했는지 여부.
// isSuccess: 성공 시 true.
// errorCode: 오류 코드 (성공 시 null).

private void OnFileDialogResult(
  string? filePath,
  bool isCancelled,
  bool isSuccess,
  int? errorCode
)
```

#### ShowMultiFileDialog - 다중 파일 선택 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.MultiFileDialogResult += OnMultiFileDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// 버퍼 크기 (기본값: 4096)
uint bufferSize = 4096;
// 필터 (기본값: "All Files\0*.*\0\0")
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
- 결과는 이벤트로 받습니다.

```csharp
// filePaths: 선택된 파일 경로들 (ArrayList). 취소/실패 시 null.
// isCancelled: 사용자가 취소했는지 여부.
// isSuccess: 성공 시 true.
// errorCode: 오류 코드 (성공 시 null).

private void OnMultiFileDialogResult(
  ArrayList? filePaths,
  bool isCancelled,
  bool isSuccess,
  int? errorCode
)
```

#### ShowFolderDialog - 폴더 선택 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.FolderDialogResult += OnFolderDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// 버퍼 크기 (기본값: 1024)
uint bufferSize = 1024;
// 제목 (기본값: "Select Folder")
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
- 결과는 이벤트로 받습니다.

```csharp
// folderPath: 선택된 경로. 취소/실패 시 null.
// isCancelled: 사용자가 취소했는지 여부.
// isSuccess: 성공 시 true.
// errorCode: 오류 코드 (성공 시 null).

private void OnFolderDialogResult(
  string? folderPath,
  bool isCancelled,
  bool isSuccess,
  int? errorCode
)
```

#### ShowMultiFolderDialog - 다중 폴더 선택 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.MultiFolderDialogResult += OnMultiFolderDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// 버퍼 크기 (기본값: 4096)
uint bufferSize = 4096;
// 제목 (기본값: "Select Folders")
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
- 결과는 이벤트로 받습니다.

```csharp
// folderPaths: 선택된 폴더 경로들 (ArrayList). 취소/실패 시 null.
// isCancelled: 사용자가 취소했는지 여부.
// isSuccess: 성공 시 true.
// errorCode: 오류 코드 (성공 시 null).

private void OnMultiFolderDialogResult(
  ArrayList? folderPaths,
  bool isCancelled,
  bool isSuccess,
  int? errorCode
)
```

#### ShowSaveFileDialog - 파일 저장 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.SaveFileDialogResult += OnSaveFileDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: Windows (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// 버퍼 크기 (기본값: 1024)
uint bufferSize = 1024;
// 필터 (기본값: "All Files\0*.*\0\0")
string filter = "All Files\0*.*\0\0";
// 기본 확장자 (기본값: "txt")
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
- 결과는 이벤트로 받습니다.

```csharp
// filePath: 저장된 경로. 취소/실패 시 null.
// isCancelled: 사용자가 취소했는지 여부.
// isSuccess: 성공 시 true.
// errorCode: 오류 코드 (성공 시 null).

private void OnSaveFileDialogResult(
  string? filePath,
  bool isCancelled,
  bool isSuccess,
  int? errorCode
)
```

---

## macOS

### 1.15.0 변경 사항

1.15.0부터 macOS 다이얼로그는 1.x의 Unity용 브리지가 아니라 native-toolkit의 C ABI 2.0.0(`mac-native-toolkit-capi-2.0.0.xcframework`)으로 동작합니다. 메서드와 이벤트, 인수의 순서와 기본값은 바뀌지 않았습니다. 네임스페이스와 인수로 쓰는 타입의 이름은 바뀌었습니다. 1.14.0과 다른 점은 다음과 같습니다.

#### 코드 수정 방법

- macOS 코드의 `using JonghyunKim.NativeToolkit.Runtime.Dialog;`를 `using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;`로 바꿔 주세요. `MacDialogManager`는 1.15.0에서 `JonghyunKim.NativeToolkit.Runtime.macOS.Dialog`로 옮겨졌습니다. 아이콘 때문에 `using JonghyunKim.NativeToolkit.Runtime.Common;`을 써 두었다면, `MacIconConfiguration`도 같은 `JonghyunKim.NativeToolkit.Runtime.macOS.Dialog`에 있으므로 다이얼로그를 위해서는 그 줄이 필요 없습니다.
- 다음 타입의 이름이 바뀌었습니다. 필드, 생성자, 중첩 enum(`MacDialogOptions.AlertStyle`, `MacIconConfiguration.IconType` 등), 기본값은 바뀌지 않았습니다.

  | 1.14.0 | 1.15.0 |
  | --- | --- |
  | `JonghyunKim.NativeToolkit.Runtime.Dialog.DialogButton` | `JonghyunKim.NativeToolkit.Runtime.macOS.Dialog.MacDialogButton` |
  | `JonghyunKim.NativeToolkit.Runtime.Dialog.DialogOptions` | `JonghyunKim.NativeToolkit.Runtime.macOS.Dialog.MacDialogOptions` |
  | `JonghyunKim.NativeToolkit.Runtime.Common.IconConfiguration` | `JonghyunKim.NativeToolkit.Runtime.macOS.Dialog.MacIconConfiguration` |

- `DialogButtonsWrapper`(1.x 브리지에 버튼을 JSON으로 넘기기 위한 타입)는 제거되었습니다. macOS에서 쓰는 곳이 없었습니다.
- 이전 네임스페이스 `JonghyunKim.NativeToolkit.Runtime.Dialog`는 제거되었습니다. 이전 `using` 줄은 어느 OS용 코드에서든 컴파일 오류가 됩니다. macOS 코드에서는 위와 같이 바꾸고, Mac 타입을 쓰지 않는 코드(1.13.0·1.14.0의 안내에 따라 Android·iOS·Windows 코드에 남겨 둔 줄 등)에서는 지워 주세요. 고쳐야 하는 것은 `using` 줄과 타입 이름입니다. Unity는 자동으로 고쳐 주지 않습니다. API Updater는 이 패키지의 타입에 대한 참조를 다시 쓰지 않으므로, 1.14.0의 타입 이름을 그대로 쓰는 스크립트는 컴파일에 실패합니다. 이 페이지의 예처럼 `#if UNITY_STANDALONE_OSX && !UNITY_EDITOR` 안에 작성한 코드는 macOS Player를 빌드할 때만 컴파일되므로, 오류도 그때 처음 나타납니다.
- `[SerializeReference]` 필드에 `IconConfiguration`으로 저장한 값은 `MacIconConfiguration`으로 읽힙니다.
- 오류 메시지 중 "IconConfiguration ..."으로 시작하는 것과 `MacIconConfiguration.ToString()`은 1.14.0과 마찬가지로 "IconConfiguration" 그대로입니다.

#### macOS 전체 기능에 공통인 호환성이 깨지는 변경

- **1.x 네이티브 라이브러리를 더 이상 포함하지 않습니다.** `UnityMacPlugin.framework`(1.x의 Unity용 브리지)를 제거했습니다. 패키지에 포함된 것은 `mac-native-toolkit-2.0.0.xcframework`와 `mac-native-toolkit-capi-2.0.0.xcframework`(native-toolkit의 C ABI 2.0.0)입니다. 1.x 브리지를 직접 호출하던 코드는 동작하지 않습니다. 1.14.0의 "Configure Xcode Project"를 적용한 프로젝트처럼 1.x 라이브러리(`unity-mac-native-toolkit-1.3.0.xcframework`)를 계속 참조하는 Xcode 프로젝트에 "Append"로 내보내면 빌드가 중단됩니다. "Replace"로 내보내거나 새 폴더로 내보내 주세요.
- **"Configure Xcode Project"가 없어졌습니다.** 메뉴 Tools > Native Toolkit > macOS > Configure Xcode Project와 그 창, 공개 `MacFrameworkPatcher`를 삭제했습니다. 내보낼 때마다 빌드 후 처리가 두 라이브러리의 링크와 임베드, 알림 준비(`Main.cpp`)를 합니다.
- **"Create Xcode Project"가 필요합니다.** macOS 빌드는 Build Profile(또는 Build Settings)의 Create Xcode Project를 켜고, 내보낸 Xcode 프로젝트에서 앱을 빌드해 주세요. macOS Editor에서는 꺼져 있으면 macOS 기능을 쓰지 않는 앱이라도 빌드가 처음에 메시지를 표시하고 중단됩니다. Test Runner가 macOS Player에서 테스트를 실행하기 위해 하는 빌드도 마찬가지입니다(코드에서 읽은 것이며, 확인하지 않았습니다). Windows Editor에서는 빌드가 중단되지 않지만, 만들어진 앱에서는 macOS 기능이 모두 '사용할 수 없음' 실패가 됩니다([macOS 요구 사항](index.ko.md#macos-요구-사항) 참고).
- **macOS 15.0 이상이 필요합니다.** Player Settings > Other Settings > Minimum macOS Version(또는 사용 중인 빌드 프로필의 같은 설정)이 15.0보다 낮으면 빌드는 메시지를 표시하고 중단됩니다. [macOS 요구 사항](index.ko.md#macos-요구-사항)을 참고해 주세요.

#### 1.14.0과의 동작 차이

| 상황 | 1.14.0 | 1.15.0 |
| --- | --- | --- |
| 앱이 전면에 없을 때(활성 상태가 아니거나, 창이 모두 최소화되었거나 다른 Space에 있음) 호출 | 다이얼로그가 표시되었음 | 다이얼로그는 표시되지 않고, `"Failed to <method>: the app is not in the foreground."` 이벤트가 1회 발생합니다. 전면인지는 호출할 때가 아니라 다이얼로그를 표시할 때 확인합니다. 따라서 앞의 다이얼로그가 표시된 동안 다른 앱으로 옮기면, 이어서 호출한 다이얼로그도 이렇게 됩니다. 백그라운드에서 호출한 경우는 확인했습니다. 창을 최소화한 경우와 다른 Space의 경우는 확인하지 않았습니다 |
| `keyEquivalent`가 `null`인 버튼에서 Escape·Return을 누름 | 동작하지 않았음(`null`을 `""`로 바꿔 넘겼음) | macOS 기본값대로 동작합니다. 제목이 `Cancel`인 버튼은 Escape로 눌리고, 기본 버튼이 없으면 첫 번째 버튼이 Return으로 눌립니다. 기본 버튼(`isDefault: true`)이 Return을 갖는 것은 1.14.0과 같습니다. 키를 붙이고 싶지 않은 버튼에는 `keyEquivalent: ""`를 넘겨 주세요 |
| 도움말 버튼을 눌렀을 때의 `suppressionState` | 눌렀을 때의 체크박스 상태 | 항상 `false` |
| 같은 프레임에서 `ShowDialog` 다음에 패널(`ShowFileDialog` 등)을 호출 | 얼럿(alert)은 다음 `Update`에서 표시했으므로 패널이 먼저 표시되었음 | 호출한 순서대로 표시됩니다(얼럿이 먼저). 확인하지 않았습니다 |
| `buttons`가 `null` | `NullReferenceException`이 호출한 쪽으로 전달되고, 이벤트는 발생하지 않았음 | 바로 `"No buttons provided for the dialog."`가 1회 |
| `buttons`에 `null` 요소가 있음 | `NullReferenceException`이 호출한 쪽으로 전달되었음 | 그 요소를 건너뛰고 표시합니다. 제목이 `null`인 버튼과 마찬가지로 `buttonIndex`는 건너뛴 뒤의 순서로 셉니다 |
| `options`가 `null` | 바로 `"No options provided for the dialog."`가 발생한 뒤, 기본 설정의 얼럿이 표시되고 누른 버튼으로 이벤트가 한 번 더 발생했음 | 바로 `"No options provided for the dialog."`가 1회 발생할 뿐이고, 얼럿은 표시되지 않습니다 |
| 아이콘 검사에 실패함(`SystemSymbol`인데 `value`가 비어 있음 등) | 바로 검사 메시지가 발생한 뒤, `ShowDialog`가 반환된 다음 `"Invalid dialog configuration: <같은 메시지>"`가 한 번 더 발생했음 | 바로 검사 메시지가 1회 발생할 뿐입니다 |
| 아이콘의 `colors`에 `null` 요소가 있음 | 색을 모두 버렸음(Palette에서는 나중에 실패했음) | `null` 요소만 버립니다. Palette 색의 수(1~3)는 버린 뒤의 수로 검사합니다 |
| `alertStyle`, 아이콘의 `type`·`mode`·`weight`·`scale`이 enum에 없는 값(캐스트로 만든 값), 아이콘의 `size`가 음수이거나 유한하지 않음 | 확인하지 않았습니다 | 바로 실패 이벤트가 1회 발생합니다(메시지는 아래 표) |
| 메시지(6개 메서드 모두)나 `ShowSaveFileDialog`의 `defaultFileName`이 `null`(패널의 `message`와 `defaultFileName`의 기본값은 `null`) | 앱이 종료되었음 | 종료되지 않습니다. 메시지나 이름 없이 표시됩니다 |
| 다이얼로그가 표시된 동안 가비지 컬렉션이 실행됨 | 결과 이벤트가 사라지는 경우가 있었음 | 사라지지 않습니다 |
| 앱의 다른 코드가 `NSApp.abortModal()`이나 `stopModal()`로 다이얼로그를 닫음 | 얼럿은 첫 번째 버튼을 누른 것과 같은 성공, 패널은 취소 | `"Failed to <method>: the dialog was closed by the system."`이 1회. 확인하지 않았습니다 |
| Editor에서 호출 | 빌드 타깃이 macOS일 때 네이티브 함수를 찾지 못하는 예외가 발생했음(얼럿은 이벤트가 발생하지 않고, 패널은 `"Internal error: <예외 메시지>"`). 다른 타깃에서는 `MacDialogManager`가 없어 참조하는 코드가 컴파일되지 않았음 | 빌드 타깃과 관계없이 컴파일되며, 바로 `"Failed to <method>: the native library is not available."`가 1회 발생합니다 |
| `ShowDialog` 버튼의 `title`·`keyEquivalent`, `suppressionButtonTitle`, 아이콘의 `value`·`colors` 문자열 중간에 있는 U+0000 | JSON으로 넘겼으므로 U+0000 뒤도 전달되었음 | 첫 U+0000 앞에서 잘립니다(C 문자열로 넘기기 때문). 코드에서 읽은 것이며, 실행해서 확인하지 않았습니다. 제목과 메시지, 패널의 인수는 1.14.0도 C 문자열로 넘겼으므로 바뀌지 않습니다 |

`errorMessage`의 문구는 다음과 같습니다. `<method>`에는 `showDialog`, `showFileDialog`, `showMultiFileDialog`, `showFolderDialog`, `showMultiFolderDialog`, `showSaveFileDialog` 중 하나가 들어갑니다. "바로"는 `Show*` 메서드가 반환되기 전에, "나중"은 반환된 뒤에 이벤트가 발생한다는 뜻입니다.

| 원인 | 시점 | `errorMessage` |
| --- | --- | --- |
| 제목이 비어 있음(변경 없음) | 바로 | `"Title cannot be null or empty."` |
| `buttons`가 `null`이거나 비어 있음, 또는 제목이 있는 버튼이 없음 | 바로 | `"No buttons provided for the dialog."` |
| 기본 버튼이 2개 이상(변경 없음) | 바로 | `"Multiple default buttons provided for the dialog."` |
| `options`가 `null`(변경 없음) | 바로 | `"No options provided for the dialog."` |
| 아이콘 설정이 부족함(변경 없음) | 바로 | `"IconConfiguration of type <type> requires a non-empty value."`, `"IconConfiguration of type SystemSymbol requires a rendering mode."`, `"IconConfiguration of type SystemSymbol with Palette mode requires at least one color."`, `"IconConfiguration of type SystemSymbol with Palette mode requires at most three colors."` |
| `alertStyle`이 enum에 없는 값 | 바로 | `"Unknown alert style."` |
| 아이콘의 enum 필드가 enum에 없는 값 | 바로 | `"IconConfiguration has an undefined <field> value."`(`<field>`는 `type`, `mode`, `weight`, `scale` 중 하나) |
| 아이콘의 `size`가 음수이거나 유한하지 않음 | 바로 | `"IconConfiguration size must be a positive number."` |
| `allowedContentTypes`에 `null` 요소가 있음(변경 없음) | 바로 | `"Internal error: <예외 메시지>"`(메시지에 `allowedContentTypes[<번호>] is null.`이 들어갑니다) |
| 네이티브 라이브러리를 사용할 수 없음(Editor 등) | 바로 | `"Failed to <method>: the native library is not available."` |
| 라이브러리가 요청을 거부함(이 패키지의 결함) | 바로 | `"Failed to <method>: the request was rejected (<name>)."`(`<name>`은 오류 이름. `INVALID_PARAMETER` 등) |
| 요청을 만드는 도중의 C# 예외 | 바로 | `"Internal error: <예외 메시지>"` |
| 앱이 전면에 없음 | 나중 | `"Failed to <method>: the app is not in the foreground."` |
| 다이얼로그를 표시할 수 없음 | 나중 | `"Failed to <method>: the dialog could not be shown."` |
| 다른 코드가 다이얼로그를 닫음 | 나중 | `"Failed to <method>: the dialog was closed by the system."` |
| 라이브러리가 요청 내용을 잘못되었다고 판단함 | 나중 | `"Failed to <method>: the request was invalid."` |
| 라이브러리가 다이얼로그를 취소함(`CANCELED`) | 나중 | `"Failed to <method>: the dialog was canceled."` |
| 호출이 받아들여진 뒤의 그 밖의 실패 | 나중 | `"Failed to <method>: <name>."` |

바뀌지 않은 것: 메서드, 이벤트와 그 인수, 기본값. 얼럿은 누른 버튼의 제목과 번호를 돌려주는 것(제목이 `null`인 버튼은 표시하지 않으며, 번호는 그것을 뺀 순서로 셉니다). 도움말 버튼을 눌러도 얼럿은 닫히지 않고, 누를 때마다 `AlertDialogResult`가 `helpButtonPressed`를 `true`, `buttonTitle`을 `null`, `buttonIndex`를 `-1`로 하여 발생하는 것. `showsSuppressionButton`이 `false`이면 `suppressionButtonTitle`은 무시되는 것. 패널을 선택하지 않고 닫으면 `isCancelled`가 `true`, 경로와 `directoryURL`이 `null`, 수가 `-1`이 되는 것. `allowedContentTypes`는 파일 이름의 확장자(`"txt"` 등)라는 것(1.x API 설명에 있던 "UTI"는 잘못이었습니다). 빈 `directoryPath`는 `null`과 마찬가지로 기본 위치에서 열리는 것. 다이얼로그가 표시된 동안 호출하면 앞의 다이얼로그가 닫힌 뒤에 표시되는 것. 응답한 다이얼로그는 응답한 뒤의 `Update`에서 이벤트를 1회 발생시키는 것. 나중에 도착하는 결과의 핸들러가 예외를 던지면 `"<이벤트 이름> callback error: <예외 메시지>"`(예: `AlertDialogResult callback error: ...`)로 오류 로그에 출력되는 것.

1.14.0 매뉴얼의 오류: 패널을 취소했을 때의 수는 `0`이 아니라 `-1`이고, `AlertDialogResult`의 인수는 5개가 아니라 6개(`helpButtonPressed` 포함)였습니다. 둘 다 1.14.0부터 같은 동작이며, 이 페이지의 예는 고쳐 두었습니다.

### MacDialogManager

#### ShowDialog - 기본 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.AlertDialogResult += OnAlertDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// 제목 (필수)
string title = "Hello from Unity";
// 메시지 (선택)
string message = "This is a native macOS dialog!";
// 버튼 (최소 1개 필요)
MacDialogButton[] buttons = {
  // title: 버튼 제목 (필수)
  // isDefault: 기본 버튼 지정 (하나만 가능)
  // keyEquivalent: 단축키 (옵션. null이면 macOS 기본값을 따름: 제목이 Cancel인 버튼은 Escape, 기본 버튼이 없으면 첫 번째 버튼이 Return. ""이면 단축키 없음. 기본 버튼은 Enter 사용)
  new MacDialogButton(title: "OK", isDefault: true),
  new MacDialogButton(title: "Cancel", keyEquivalent: "\u001b"),
  new MacDialogButton(title: "Delete", keyEquivalent: "d")
};
// 옵션 (필수)
MacDialogOptions options = new MacDialogOptions(
  // alertStyle: 다이얼로그 스타일 (필수)
  alertStyle: MacDialogOptions.AlertStyle.Informational,
  // showsHelp: 도움말 버튼 표시
  showsHelp: true,
  // showsSuppressionButton: 서프레션 체크박스 표시
  showsSuppressionButton: true,
  // suppressionButtonTitle: 서프레션 체크박스 타이틀 (옵션)
  suppressionButtonTitle: "Don't show this again",
  // icon: 아이콘 설정
  icon: new MacIconConfiguration(
    // 아이콘 타입별 예시는 아래 참고.
    ...
  )
);

// 예시: 시스템 심볼 아이콘
MacDialogOptions options = new MacDialogOptions(
  ...
  icon: new MacIconConfiguration(
    // type: 시스템 심볼 아이콘 (필수)
    type: MacIconConfiguration.IconType.SystemSymbol,
    // value: 심볼 이름 (필수)
    value: "info.square.fill",
    // mode: 렌더링 모드 (필수)
    mode: MacIconConfiguration.RenderingMode.Palette,
    // colors: Palette는 1~3색, Hierarchical은 1색
    colors: new List<string> { "white", "systemblue", "systemblue" },
    // size: 포인트 크기 (다이얼로그에서는 무시됨)
    size: 64f,
    // weight: 심볼 두께
    weight: MacIconConfiguration.Weight.Regular,
    // scale: 심볼 스케일 (다이얼로그에서는 무시됨)
    scale: MacIconConfiguration.Scale.Medium
  )
);

// 예시: 파일 경로 아이콘
MacDialogOptions options = new MacDialogOptions(
  ...
  icon: new MacIconConfiguration(
    // type: 파일 경로 아이콘 (필수)
    type: MacIconConfiguration.IconType.FilePath,
    // value: 파일 경로 (필수)
    value: "/Users/user/Downloads/test.png"
  )
);

// 예시: 이름 지정 이미지 아이콘
MacDialogOptions options = new MacDialogOptions(
  ...
  icon: new MacIconConfiguration(
    // type: 이름 지정 이미지 아이콘 (필수)
    type: MacIconConfiguration.IconType.NamedImage,
    // value: 이미지 이름 (필수)
    value: "test-image"
  )
);

// 예시: 앱 아이콘
MacDialogOptions options = new MacDialogOptions(
  ...
  icon: new MacIconConfiguration(
    // type: 앱 아이콘 (필수)
    type: MacIconConfiguration.IconType.AppIcon
  )
);

// 예시: 시스템 이미지 아이콘
MacDialogOptions options = new MacDialogOptions(
  ...
  icon: new MacIconConfiguration(
    // type: 시스템 이미지 아이콘 (필수)
    type: MacIconConfiguration.IconType.SystemImage,
    // value: 시스템 이미지 이름 (필수)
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
- 결과는 이벤트로 받습니다.

```csharp
// buttonTitle: 누른 버튼 제목. 오류 시 null.
// buttonIndex: 누른 버튼 index.
// suppressionState: 서프레션 체크박스 상태.
// helpButtonPressed: 도움말 버튼을 누르면 true. 이때 다이얼로그는 닫히지 않으며 buttonTitle은 null, buttonIndex는 -1.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

private void OnAlertDialogResult(
  string? buttonTitle,
  int buttonIndex,
  bool suppressionState,
  bool helpButtonPressed,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowFileDialog - 파일 선택 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.FileDialogResult += OnFileDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// 제목 (필수)
string title = "Select a file";
// 메시지 (선택)
string message = "Please select a file to open.";
// 허용 확장자 (기본값: OS 규정)
string[] allowedContentTypes = { "txt", "png" };
// 초기 디렉터리 (기본값: OS 규정)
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
- 결과는 이벤트로 받습니다.

```csharp
// filePaths: 선택된 파일 경로. 취소/오류 시 null.
// fileCount: 반환된 파일 수 (취소/오류 시 -1).
// directoryURL: 선택에 사용된 디렉터리 URL. 취소/오류 시 null.
// isCancelled: 사용자가 취소했는지 여부.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

private void OnFileDialogResult(
  string[]? filePaths,
  int fileCount,
  string? directoryURL,
  bool isCancelled,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowMultiFileDialog - 다중 파일 선택 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.MultiFileDialogResult += OnMultiFileDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// 제목 (필수)
string title = "Select files";
// 메시지 (선택)
string message = "Please select files to open.";
// 허용 확장자 (기본값: OS 규정)
string[] allowedContentTypes = { "txt", "png" };
// 초기 디렉터리 (기본값: OS 규정)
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
- 결과는 이벤트로 받습니다.

```csharp
// filePaths: 선택된 파일 경로. 취소/오류 시 null.
// fileCount: 반환된 파일 수 (취소/오류 시 -1).
// directoryURL: 선택에 사용된 디렉터리 URL. 취소/오류 시 null.
// isCancelled: 사용자가 취소했는지 여부.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

private void OnMultiFileDialogResult(
  string[]? filePaths,
  int fileCount,
  string? directoryURL,
  bool isCancelled,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowFolderDialog - 폴더 선택 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.FolderDialogResult += OnFolderDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// 제목 (필수)
string title = "Select a folder";
// 메시지 (선택)
string message = "Please select a folder to open.";
// 초기 디렉터리 (기본값: OS 규정)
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
- 결과는 이벤트로 받습니다.

```csharp
// folderPaths: 선택된 폴더 경로. 취소/오류 시 null.
// folderCount: 반환된 폴더 수 (취소/오류 시 -1).
// directoryURL: 선택에 사용된 디렉터리 URL. 취소/오류 시 null.
// isCancelled: 사용자가 취소했는지 여부.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

private void OnFolderDialogResult(
  string[]? folderPaths,
  int folderCount,
  string? directoryURL,
  bool isCancelled,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowMultiFolderDialog - 다중 폴더 선택 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.MultiFolderDialogResult += OnMultiFolderDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// 제목 (필수)
string title = "Select folders";
// 메시지 (선택)
string message = "Please select folders to open.";
// 초기 디렉터리 (기본값: OS 규정)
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
- 결과는 이벤트로 받습니다.

```csharp
// folderPaths: 선택된 폴더 경로. 취소/오류 시 null.
// folderCount: 반환된 폴더 수 (취소/오류 시 -1).
// directoryURL: 선택에 사용된 디렉터리 URL. 취소/오류 시 null.
// isCancelled: 사용자가 취소했는지 여부.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

private void OnMultiFolderDialogResult(
  string[]? folderPaths,
  int folderCount,
  string? directoryURL,
  bool isCancelled,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowSaveFileDialog - 파일 저장 다이얼로그

- 네임스페이스를 임포트합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- 이벤트를 등록합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.SaveFileDialogResult += OnSaveFileDialogResult;
#endif
```

- 다이얼로그를 표시합니다.

```csharp
// 가드: macOS (Player)만. Editor에서는 네이티브 호출을 피합니다.
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// 제목 (필수)
string title = "Save File";
// 메시지 (선택)
string message = "Choose a destination";
// 기본 파일명 (기본값: OS 규정)
string defaultFileName = "default.txt";
// 허용 확장자 (기본값: OS 규정)
string[] allowedContentTypes = { "txt" };
// 초기 디렉터리 (기본값: OS 규정)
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
- 결과는 이벤트로 받습니다.

```csharp
// filePath: 저장된 파일 경로. 취소/실패 시 null.
// fileCount: 반환된 경로 수 (성공 시 1, 취소/오류 시 -1).
// directoryURL: 저장에 사용된 디렉터리 URL. 취소/오류 시 null.
// isCancelled: 사용자가 취소했는지 여부.
// isSuccess: 성공 시 true.
// errorMessage: 오류 메시지 (성공 시 null).

private void OnSaveFileDialogResult(
  string? filePath,
  int fileCount,
  string? directoryURL,
  bool isCancelled,
  bool isSuccess,
  string? errorMessage
)
```
