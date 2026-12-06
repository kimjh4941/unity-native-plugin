# 공유 기능

언어:

- [English](share.md)
- [日本語](share.ja.md)
- 한국어（이 페이지）

← [매뉴얼 상단으로 돌아가기](index.ko.md)

---

## 목차

- [Android](#android)
  - [1.13.0 변경 사항](#1130-변경-사항)
  - [설정](#설정)
  - [텍스트 공유](#텍스트-공유)
  - [URL 공유](#url-공유)
  - [커스텀 Chooser 액션 공유 (API 34+)](#커스텀-chooser-액션-공유-api-34)
  - [제목·주제 포함 공유](#제목주제-포함-공유)
  - [리치 프리뷰 공유](#리치-프리뷰-공유)
  - [이미지 공유](#이미지-공유)
  - [다중 이미지 공유](#다중-이미지-공유)
  - [파일 공유](#파일-공유)
  - [다중 파일 공유](#다중-파일-공유)
  - [다이렉트 공유 타겟](#다이렉트-공유-타겟)
  - [콜백 포함 공유](#콜백-포함-공유)
  - [대기 중 콜백 취소](#대기-중-콜백-취소)
  - [이벤트 수신](#이벤트-수신)
  - [에러 처리](#에러-처리)
- [iOS](#ios)
  - [1.14.0 변경 사항](#1140-변경-사항)
  - [설정](#설정-1)
  - [텍스트 공유](#텍스트-공유-1)
  - [URL 공유](#url-공유-1)
  - [프리뷰 포함 URL 공유](#프리뷰-포함-url-공유)
  - [이미지 공유](#이미지-공유-1)
  - [다중 이미지 공유](#다중-이미지-공유-1)
  - [파일 공유](#파일-공유-1)
  - [다중 파일 공유](#다중-파일-공유-1)
  - [텍스트와 URL 공유](#텍스트와-url-공유)
  - [제목 포함 공유](#제목-포함-공유)
  - [특정 액티비티 제외 공유](#특정-액티비티-제외-공유)
  - [결과 수신](#결과-수신)
  - [에러 처리](#에러-처리-1)
- [macOS](#macos)
  - [1.15.0 변경 사항](#1150-변경-사항)
  - [설정](#설정-2)
  - [텍스트 공유](#텍스트-공유-2)
  - [URL 공유](#url-공유-2)
  - [이미지 공유](#이미지-공유-2)
  - [파일 공유](#파일-공유-2)
  - [다중 이미지 공유](#다중-이미지-공유-2)
  - [다중 파일 공유](#다중-파일-공유-2)
  - [텍스트와 URL 공유](#텍스트와-url-공유-1)
  - [서비스 제외 공유](#서비스-제외-공유)
  - [지정 서비스 경유 공유 (Mail)](#지정-서비스-경유-공유-mail)
  - [결과 수신](#결과-수신-1)
  - [에러 처리](#에러-처리-2)

---

## Android

### 1.13.0 변경 사항

1.13.0부터 Android 공유 기능은 1.x의 Kotlin 브리지가 아니라 native-toolkit의 C ABI 2.0.0으로 동작합니다. `AndroidShareManager`의 메서드와 이벤트, Payload의 필드, 결과의 프로퍼티는 바뀌지 않았습니다. 올바른 입력으로 공유하면 이전과 같은 Sharesheet가 열립니다. 아래에서 설명하는 FileProvider와 다이렉트 공유 매니페스트 설정도 바뀌지 않았습니다. 고쳐야 할 부분과 1.12.0과 다른 점은 다음과 같습니다.

#### 코드 수정 방법

- Android 코드의 `using JonghyunKim.NativeToolkit.Runtime.Share;`를 `using JonghyunKim.NativeToolkit.Runtime.Android.Share;`로 바꿔 주세요. macOS 코드의 줄은 그대로 두세요(해당 타입은 옮겨지지 않았습니다). macOS 타입도 1.15.0에서 옮겨졌습니다([1.15.0 변경 사항](#1150-변경-사항) 참고). iOS 타입은 1.14.0에서 옮겨졌습니다([1.14.0 변경 사항](#1140-변경-사항) 참고).
- 아래 표의 타입 이름을 바꿔 주세요. Unity는 자동으로 고쳐 주지 않습니다. API Updater는 이 패키지의 타입에 대한 참조를 다시 쓰지 않으므로, 1.12.0의 이름을 그대로 쓰는 스크립트는 컴파일에 실패합니다. 이 페이지의 예처럼 `#if UNITY_ANDROID && !UNITY_EDITOR` 안에 작성한 코드는 Editor에서 컴파일되지 않으므로, 오류는 Android Player를 빌드할 때 처음 나타납니다.
- 1.12.0의 이름으로 `[SerializeReference]`에 저장한 데이터는 새 타입으로 값과 함께 불러와집니다. 이름이 바뀐 타입은 1.12.0의 이름을 `[MovedFrom]`으로 기록하고 있습니다.

Android 공유 기능의 타입은 모두 `JonghyunKim.NativeToolkit.Runtime.Share`에서 `JonghyunKim.NativeToolkit.Runtime.Android.Share`로 옮겨졌습니다. `AndroidShareManager`는 이름이 그대로이고, 나머지 타입은 이름이 바뀌었습니다.

| 1.12.0 | 1.13.0 |
| --- | --- |
| `ShareOperationResult` | `AndroidShareOperationResult` |
| `ShareCallbackResult` | `AndroidShareCallbackResult` |
| `ShareChooserActionResult` | `AndroidShareChooserActionResult` |
| `ShareChooserActionCallbackCoordinator` | `AndroidShareChooserActionCallbackCoordinator` |
| `ChooserActionPayload` | `AndroidChooserActionPayload` |
| `ShareTextPayload` | `AndroidShareTextPayload` |
| `ShareImagePayload` | `AndroidShareImagePayload` |
| `ShareImagesPayload` | `AndroidShareImagesPayload` |
| `ShareFilePayload` | `AndroidShareFilePayload` |
| `ShareFilesPayload` | `AndroidShareFilesPayload` |
| `DirectShareTargetPayload` | `AndroidDirectShareTargetPayload` |
| `RemoveDirectShareTargetsPayload` | `AndroidRemoveDirectShareTargetsPayload` |

#### Android 전체 기능에 공통인 호환성이 깨지는 변경

- **1.x 네이티브 라이브러리를 더 이상 포함하지 않습니다.** `android-native-toolkit-1.3.0.aar`와 `unity-android-native-toolkit-1.3.0.aar`를 제거했습니다. 패키지에 포함된 것은 `android-native-toolkit-2.0.0.aar`와 `android-native-toolkit-capi-2.0.0.aar`(native-toolkit의 C ABI 2.0.0)입니다. 이 라이브러리의 클래스(`android.unity.*`, `android.library.*`)를 직접 호출하던 코드는 동작하지 않습니다.
- **"Configure Gradle Project"가 없어졌습니다.** 메뉴 Tools > Native Toolkit > Android > Configure Gradle Project와 그 창을 삭제했습니다. 실행 시 필요한 라이브러리(`kotlin-stdlib` 2.2.21, `kotlinx-coroutines-core` 1.9.0을 포함한 7개)는 빌드가 `unityLibrary/build.gradle`에 직접 추가합니다. Kotlin Gradle 플러그인은 더 이상 적용하지 않습니다. 직접 만든 Gradle 템플릿이나 EDM4U를 사용한다면 버전이 충돌하지 않는지 확인해 주세요.
- **64비트와 IL2CPP만 지원합니다.** ARMv7(32비트)도 포함하는 빌드는 메시지를 표시하고 중단됩니다. Mono는 지원하지 않습니다. [Android 요구 사항](index.ko.md#android-요구-사항)을 참고해 주세요.

#### 공유 기능의 그 밖의 변경 사항

- **`AndroidShareJsonBuilder`를 삭제했습니다.** 1.12.0에서는 `AndroidShareManager`가 이 클래스로 Payload에서 JSON을 만들어 Kotlin 브리지에 전달했습니다. 이제는 Manager가 Payload를 그대로 네이티브 라이브러리에 전달하므로, 이 JSON을 사용하는 곳이 없습니다. 이 페이지의 예처럼 Payload 객체(`AndroidShareTextPayload` 등)를 `AndroidShareManager`의 메서드에 전달해 주세요. JSON 문자열을 대신하는 것은 없습니다.
- **알려진 차이.** 다음 경우에는 1.12.0과 동작이 다릅니다. 대부분은 올바르지 않은 입력, 다른 스레드에서의 호출, 연달아 하는 호출과 관련된 것입니다.

| 상황 | 1.12.0 | 1.13.0 |
| --- | --- | --- |
| Unity 메인 스레드가 아닌 스레드에서 호출 | 받아들이지 않았습니다. 오류 로그가 2줄 출력되고 `<op> could not be started.`로 실패했습니다 | 받아들입니다. 결과는 Unity 메인 스레드에서 전달됩니다. `AndroidShareManager.Instance`는 먼저 Unity 메인 스레드에서 가져와 주세요(처음 가져올 때 GameObject를 만듭니다) |
| 앱이 백그라운드에 있을 때 공유 | 측정하지 않았습니다 | `Failed to <op>: the app is not in the foreground.`로 실패합니다 |
| `RegisterDirectShareTarget`과 `RemoveDirectShareTargets` | Android 메인 스레드에서 비동기로 동작했습니다 | 호출한 스레드에서 동기로 동작하므로, 아이콘 디코딩과 시스템 호출만큼 호출이 길어집니다. 결과는 이전처럼 나중에 이벤트로 전달됩니다 |
| 서로 다른 호출의 결과 순서 | 호출한 순서 | 호출 시점에 정해지는 결과(검사 실패, 다이렉트 공유, `CancelPendingShareCallback`의 성공)가 먼저 호출한 공유의 결과보다 먼저 전달될 수 있습니다. 예를 들어 `ShareWithCallback`과 같은 프레임에 `CancelPendingShareCallback`을 호출하면, 취소의 성공이 `onStarted`보다 먼저 전달될 수 있습니다 |
| 호출 시점에 정해지는 결과의 호출별 콜백 | 같은 작업의 앞선 호출의 완료가 나중 호출의 콜백으로 전달될 수 있었습니다 | 그 호출에서 전달한 콜백으로 전달됩니다 |
| 사용자가 앱을 고르는 중의 `CancelPendingShareCallback` | 대기를 해제한 후에 성공을 보고했습니다 | 취소를 대기열에 넣은 시점(대기를 해제하기 전)에 성공을 보고합니다. 같은 순간에 선택된 앱은 그 후에 전달될 수 있습니다 |
| 공유 이벤트 핸들러나 콜백 안에서 호출하고 결과가 C#에서 정해지는 경우(Editor에서의 모든 호출과 기기에서의 검사 실패) | 같은 프레임에 결과가 전달되었습니다 | 다음 프레임 이후에 전달됩니다 |
| 여러 스레드에서 동시에 호출 | Android 메인 스레드에서 순서대로 처리했습니다 | 호출별 콜백, Chooser 액션 탭의 전달 대상, 취소가 호출한 순서와 다를 수 있습니다 |
| 이미지로 읽을 수 없는 Chooser 액션 아이콘 | 그 액션을 건너뛰었습니다 | 앞부분의 바이트가 이미지 형식과 맞지 않으면 그 액션을 건너뜁니다. 맞더라도 이미지가 손상되어 있으면 공유 전체가 `Failed to shareText: a chooser action icon could not be read as an image.`로 실패합니다. API 33 이하에서도 실패합니다 |
| PNG, JPEG, WebP, GIF, BMP, ICO, HEIF, AVIF 이외 형식(WBMP 등)의 Chooser 액션 아이콘 | 표시했습니다 | 그 액션을 건너뜁니다 |
| `intentAction`이 같은 Chooser 액션 | 모두 표시하고, 어느 것을 탭해도 같은 ID를 보고했습니다 | 첫 번째 것만 표시합니다 |
| 이전 `ShareText`의 Chooser 액션 | 다음 `ShareText`가 네이티브 측에 도달했을 때나 Manager를 파괴했을 때 멈췄습니다 | 다음 `ShareText`가 성공했을 때 멈춥니다. 다음 `ShareText`가 실패했을 때와 Manager를 다시 만든 후에는 이전 액션을 여전히 탭할 수 있으며, 현재의 `onChooserAction`으로 전달됩니다 |
| 오래된 Sharesheet에서 선택한 앱 | 보고했습니다(버그) | 보고하지 않습니다 |
| `AndroidShareManager` 파괴 전후에 도착하는 결과 | 파괴 전에 대기열에 들어간 결과는 파괴된 Manager로 전달되었고, 이후의 것은 버렸습니다 | 결과를 전달하는 시점에 살아 있는 Manager로 전달합니다(다시 만들었다면 새 Manager). 없으면 버립니다. Chooser 액션의 탭은 탭한 시점에 살아 있던 Manager의 구독자와 콜백에 한 번 전달됩니다 |
| 여러 파일(`ShareImages`, `ShareFiles`)의 오류 메시지 | 오류의 원인이 된 경로 | `File not found:`는 존재하지 않는 첫 번째 경로를, `File cannot be shared:`는 모든 경로를 나타냅니다 |
| 시스템이 받아들이지 않는 다이렉트 공유 타겟 | `Failed to register Direct Share target: <이유>` | `Failed to register Direct Share target: the system did not accept the shortcut.` |
| 네이티브 측의 보안 제한이나 그 밖의 예외 | `Security restriction while executing <op>: ...`처럼 예외 문구를 포함한 메시지 | `Failed to <op>: UNKNOWN.` 같은 고정된 메시지 |
| null인 Payload, 파일 목록, ID 목록, Chooser 액션 | `NullReferenceException` | `ArgumentNullException`. 아무것도 등록하지 않습니다 |
| `filePaths`나 `ids`의 null 요소 | `null`이라는 경로로 다뤘습니다(`File not found: null`) | `Failed to <op>: filePaths must not contain null`(`ids`라면 `ids must not contain null`)로 실패합니다 |
| 필수 문자열(`text`, `filePath`, `id` 등)의 null과 Chooser 액션의 `label`, `iconBase64`, `intentAction`의 null | 측정하지 않았습니다 | 빈 값과 같이 실패합니다(예: `Failed to <op>: text is required`). null 값을 가진 Chooser 액션은 버립니다 |
| Base64 아이콘(`iconBase64`) | Android의 `Base64.DEFAULT`로 읽었습니다 | 패딩이 있는 표준 Base64만 읽습니다. 앞뒤 공백은 무시합니다. `Convert.ToBase64String`의 출력은 읽을 수 있습니다 |
| 문자열 중간의 U+0000 | 그대로 전달했습니다 | 거기서 잘립니다(U+0000으로 시작하는 `text`는 `text is required`로 실패합니다) |
| 짝이 맞지 않는 서로게이트 | 그대로 전달했습니다 | U+FFFD로 바뀝니다 |
| Android 이외의 빌드 타깃의 Editor | `AndroidShareManager`가 없었습니다 | 있습니다. 모든 호출이 `<op> could not be started.`로 실패합니다 |
| 로그 | 본문과 Base64 아이콘을 포함한 JSON 전체 | 본문과 `subject`는 길이만 출력합니다 |
| `Initialize()` | 브리지를 가져오고 리스너를 등록했습니다 | 리스너를 등록하기만 합니다. 여러 번 호출해도 괜찮습니다 |

### 설정

#### 네임스페이스 가져오기

```csharp
// 가드: Android (Player) 전용. 에디터에서의 네이티브 호출을 방지합니다.
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Share;
#endif
```

#### AndroidManifest.xml (다이렉트 공유에 필요)

앱이 Android 공유 시트의 다이렉트 공유 타겟으로 나타나도록 하려면, Android 라이브러리 프로젝트 매니페스트(예: `Assets/Plugins/Android/<your-app>.androidlib/AndroidManifest.xml`)에 다음을 추가합니다. `RegisterDirectShareTarget`을 사용하는 경우에만 필요합니다.

```xml
<manifest xmlns:android="http://schemas.android.com/apk/res/android"
    package="com.example.your.androidlib">
    <application>
        <activity android:name="com.unity3d.player.UnityPlayerGameActivity" android:exported="true">
            <intent-filter>
                <action android:name="android.intent.action.SEND" />
                <category android:name="android.intent.category.DEFAULT" />
                <data android:mimeType="*/*" />
            </intent-filter>
            <meta-data
                android:name="android.app.shortcuts"
                android:resource="@xml/shortcuts" />
        </activity>
    </application>
</manifest>
```

동일한 Android 라이브러리 프로젝트에 `res/xml/shortcuts.xml`을 추가합니다:

```xml
<?xml version="1.0" encoding="utf-8"?>
<shortcuts xmlns:android="http://schemas.android.com/apk/res/android">
    <share-target android:targetClass="com.unity3d.player.UnityPlayerGameActivity">
        <data android:mimeType="*/*" />
        <category android:name="android.shortcut.conversation" />
    </share-target>
</shortcuts>
```

#### 이미지·파일 공유 시 파일 경로

`ShareImage`, `ShareImages`, `ShareFile`, `ShareFiles`에 전달하는 파일은 네이티브 FileProvider가 적용되는 디렉터리에 있어야 합니다. `Application.persistentDataPath`(외부 파일 디렉터리에 매핑되며, FileProvider 설정에서 `<external-files-path>`로 선언됨)를 사용하세요. `Application.temporaryCachePath`(외부 캐시 디렉터리)는 FileProvider 적용 대상이 아니므로 사용할 수 없습니다.

```csharp
string path = Path.Combine(Application.persistentDataPath, "my_image.png");
```

---

### 텍스트 공유

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidShareManager.Instance.ShareText(new AndroidShareTextPayload
{
    text = "Hello from Unity! 일반 텍스트 공유 샘플입니다."
});
#endif
```

<p align="center">
    <img src="images/android/share/Example_AndroidShareManager_ShareText.png" alt="Example_AndroidShareManager_ShareText" width="400" />
</p>

---

### URL 공유

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidShareManager.Instance.ShareText(new AndroidShareTextPayload
{
    text = "https://unity.com",
    mimeType = "text/plain"
});
#endif
```

<p align="center">
    <img src="images/android/share/Example_AndroidShareManager_ShareUrl.png" alt="Example_AndroidShareManager_ShareUrl" width="400" />
</p>

---

### 커스텀 Chooser 액션 공유 (API 34+)

커스텀 Chooser 액션은 Android 공유 Chooser 다이얼로그에 추가 버튼으로 표시됩니다. Android 14 (API 34) 이상이 필요합니다. 이전 API 레벨에서는 커스텀 액션 없이 공유가 진행됩니다.

각 액션에는 `label`, `iconBase64`(PNG나 JPEG 같은 이미지를 표준 Base64로 인코딩한 것), `intentAction`이 필요합니다. 하나라도 빠진 액션은 표시되지 않습니다. `intentAction`에는 액션마다 `android.intent.action.SEND` 이외의 고유한 값을 지정하세요. 같은 값을 가진 액션은 첫 번째 것만 표시되고, `SEND` 액션은 탭해도 보고되지 않습니다. 탭 이벤트는 `ShareChooserActionTapped`(전역 이벤트) 또는 `ShareText`의 `onChooserAction` 파라미터(호출별 콜백)로 받을 수 있습니다.

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
// Chooser 액션 탭을 수신하기 위해 전역 이벤트를 구독합니다.
AndroidShareManager.Instance.ShareChooserActionTapped += result =>
{
    Debug.Log($"Chooser 액션 탭됨: {result.ActionId}");
};

AndroidShareManager.Instance.ShareText(new AndroidShareTextPayload
{
    text = "커스텀 Chooser 액션 공유 (Android 14 / API 34+ 전용).",
    chooserActions = new[]
    {
        new AndroidChooserActionPayload
        {
            label = "저장",
            iconBase64 = iconBase64, // base64 인코딩된 PNG/JPEG
            intentAction = "com.jonghyunkim.nativetoolkit.SHARE_CUSTOM_ACTION_SAVE"
        },
        new AndroidChooserActionPayload
        {
            label = "열기",
            iconBase64 = iconBase64,
            intentAction = "com.jonghyunkim.nativetoolkit.SHARE_CUSTOM_ACTION_OPEN"
        }
    }
});
#endif
```

<p align="center">
    <img src="images/android/share/Example_AndroidShareManager_ShareCustomAction.png" alt="Example_AndroidShareManager_ShareCustomAction" width="400" />
</p>

> **주의:** Android가 표시하는 Chooser 액션은 최대 5개입니다. 6개 이상 전달하면 경고가 로그에 기록되고, 초과한 액션은 표시되지 않을 수 있습니다. `ShareWithCallback`은 Chooser 액션을 지원하지 않습니다. 대신 `ShareText`에 `chooserActions`를 지정하세요.

---

### 제목·주제 포함 공유

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidShareManager.Instance.ShareText(new AndroidShareTextPayload
{
    text = "Unity에서 제목과 주제를 포함하여 공유하는 샘플입니다.",
    title = "Unity 공유 샘플",
    subject = "샘플 주제",
    mimeType = "text/plain"
});
#endif
```

<p align="center">
    <img src="images/android/share/Example_AndroidShareManager_ShareWithSubjectTitle.png" alt="Example_AndroidShareManager_ShareWithSubjectTitle" width="400" />
</p>

---

### 리치 프리뷰 공유

Chooser에 프리뷰 제목과 썸네일 이미지를 표시합니다. 썸네일 경로는 FileProvider가 접근 가능한 디렉터리의 파일을 가리켜야 합니다. 그렇지 않으면 Chooser는 썸네일 없이 열립니다.

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
string thumbnailPath = Path.Combine(Application.persistentDataPath, "share_preview_thumbnail.png");
// ShareText를 호출하기 전에 thumbnailPath에 PNG 파일을 저장하세요.

AndroidShareManager.Instance.ShareText(new AndroidShareTextPayload
{
    text = "Unity에서의 리치 프리뷰 공유 샘플입니다!",
    previewTitle = "Unity 리치 프리뷰 샘플",
    previewThumbnailPath = thumbnailPath
});
#endif
```

<p align="center">
    <img src="images/android/share/Example_AndroidShareManager_ShareRichPreview.png" alt="Example_AndroidShareManager_ShareRichPreview" width="400" />
</p>

---

### 이미지 공유

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
string imagePath = Path.Combine(Application.persistentDataPath, "share_sample_image.png");
// ShareImage를 호출하기 전에 imagePath에 PNG 파일을 저장하세요.

AndroidShareManager.Instance.ShareImage(new AndroidShareImagePayload
{
    filePath = imagePath,
    mimeType = "image/png"
});
#endif
```

<p align="center">
    <img src="images/android/share/Example_AndroidShareManager_ShareImage.png" alt="Example_AndroidShareManager_ShareImage" width="400" />
</p>

---

### 다중 이미지 공유

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
string imagePath1 = Path.Combine(Application.persistentDataPath, "share_sample_image_1.png");
string imagePath2 = Path.Combine(Application.persistentDataPath, "share_sample_image_2.png");
// ShareImages를 호출하기 전에 각 경로에 PNG 파일을 저장하세요.

AndroidShareManager.Instance.ShareImages(new AndroidShareImagesPayload
{
    filePaths = new[] { imagePath1, imagePath2 }
});
#endif
```

<p align="center">
    <img src="images/android/share/Example_AndroidShareManager_ShareImages.png" alt="Example_AndroidShareManager_ShareImages" width="400" />
</p>

---

### 파일 공유

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
string filePath = Path.Combine(Application.persistentDataPath, "share_sample_file.txt");
File.WriteAllText(filePath, "Unity Native Toolkit에서 공유된 샘플 텍스트 파일입니다.");

AndroidShareManager.Instance.ShareFile(new AndroidShareFilePayload
{
    filePath = filePath
});
#endif
```

<p align="center">
    <img src="images/android/share/Example_AndroidShareManager_ShareFile.png" alt="Example_AndroidShareManager_ShareFile" width="400" />
</p>

---

### 다중 파일 공유

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
string filePath1 = Path.Combine(Application.persistentDataPath, "share_sample_file_1.txt");
string filePath2 = Path.Combine(Application.persistentDataPath, "share_sample_file_2.txt");
File.WriteAllText(filePath1, "Unity Native Toolkit 샘플 파일 1.");
File.WriteAllText(filePath2, "Unity Native Toolkit 샘플 파일 2.");

AndroidShareManager.Instance.ShareFiles(new AndroidShareFilesPayload
{
    filePaths = new[] { filePath1, filePath2 }
});
#endif
```

<p align="center">
    <img src="images/android/share/Example_AndroidShareManager_ShareFiles.png" alt="Example_AndroidShareManager_ShareFiles" width="400" />
</p>

---

### 다이렉트 공유 타겟

Android 공유 시트의 다이렉트 공유 행에 표시되는 단축키를 등록합니다. [설정](#설정)에서 설명한 매니페스트와 `shortcuts.xml` 설정이 필요합니다. OS 레벨 캐싱으로 인해 등록 직후에 단축키가 표시되지 않을 수 있습니다.

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidShareManager.Instance.RegisterDirectShareTarget(new AndroidDirectShareTargetPayload
{
    id = "native_toolkit_sample_target",
    label = "Unity 샘플 타겟",
    iconBase64 = iconBase64 // base64 인코딩된 PNG/JPEG, 작은 크기 권장 (64x64)
});
#endif
```

<p align="center">
    <img src="images/android/share/Example_AndroidShareManager_RegisterDirectShareTarget.png" alt="Example_AndroidShareManager_RegisterDirectShareTarget" width="400" />
</p>

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidShareManager.Instance.RemoveDirectShareTargets(new AndroidRemoveDirectShareTargetsPayload
{
    ids = new[] { "native_toolkit_sample_target" }
});
#endif
```

<p align="center">
    <img src="images/android/share/Example_AndroidShareManager_RemoveDirectShareTargets.png" alt="Example_AndroidShareManager_RemoveDirectShareTargets" width="400" />
</p>

> **주의:** 아이콘 비트맵은 Android Binder를 통해 전달됩니다. Binder 트랜잭션 크기 제한을 초과하지 않도록 작은 크기(64×64 픽셀 권장)로 유지하세요.

---

### 콜백 포함 공유

텍스트를 공유하고 사용자가 앱을 선택했을 때 콜백을 수신합니다. `onStarted`는 Chooser가 실행될 때(성공·실패 여부 무관) 발생합니다. `onSelected`는 사용자가 앱을 선택했을 때 발생합니다(취소·복사·편집 시에는 발생하지 않음).

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidShareManager.Instance.ShareWithCallback(
    new AndroidShareTextPayload
    {
        text = "Unity에서의 콜백 포함 공유 샘플입니다. 앱을 선택하면 선택 결과를 수신합니다."
    },
    onStarted: result =>
    {
        string status = result.IsSuccess ? "성공" : "실패";
        Debug.Log($"[onStarted] ShareWithCallback: {status}");
    },
    onSelected: result =>
    {
        string pkg = result.SelectedPackageName ?? "(알 수 없음)";
        Debug.Log($"[onSelected] 선택된 앱: {pkg}");
    });
#endif
```

<p align="center">
    <img src="images/android/share/Example_AndroidShareManager_ShareWithCallback.png" alt="Example_AndroidShareManager_ShareWithCallback" width="400" />
</p>

> **주의:** `ShareWithCallback`은 `chooserActions`를 지원하지 않습니다. 대신 `ShareText`에 `chooserActions`를 지정하세요.

---

### 대기 중 콜백 취소

`ShareWithCallback`으로 시작한 앱 선택 대기를 취소합니다. 예를 들어 공유 시트가 선택 없이 닫힌 후 `onSelected` 콜백을 받고 싶지 않을 때 호출합니다. Manager는 자동으로 호출하지 않습니다. 화면 전환 후 오래된 콜백이 남지 않도록 [이벤트 수신](#이벤트-수신)의 예처럼 `OnDisable`에서 호출하세요.

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidShareManager.Instance.CancelPendingShareCallback();
#endif
```

---

### 이벤트 수신

화면 전환 후 오래된 참조가 남지 않도록 `OnEnable`에서 이벤트를 구독하고 `OnDisable`에서 구독을 해제하세요. 모든 결과는 Unity 메인 스레드에서 이벤트, 호출별 콜백의 순서로 전달됩니다.

```csharp
private void OnEnable()
{
#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidShareManager.Instance.ShareOperationCompleted += OnShareOperationCompleted;
    AndroidShareManager.Instance.ShareCallbackReceived += OnShareCallbackReceived;
    AndroidShareManager.Instance.ShareChooserActionTapped += OnShareChooserActionTapped;
#endif
}

private void OnDisable()
{
#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidShareManager.Instance.ShareOperationCompleted -= OnShareOperationCompleted;
    AndroidShareManager.Instance.ShareCallbackReceived -= OnShareCallbackReceived;
    AndroidShareManager.Instance.ShareChooserActionTapped -= OnShareChooserActionTapped;
    AndroidShareManager.Instance.CancelPendingShareCallback();
#endif
}

#if UNITY_ANDROID && !UNITY_EDITOR
private void OnShareOperationCompleted(AndroidShareOperationResult result)
{
    string status = result.IsSuccess ? "성공" : "실패";
    Debug.Log($"[event] {result.Operation}: {status}");
    if (!string.IsNullOrEmpty(result.ErrorMessage))
        Debug.LogError(result.ErrorMessage);
}

private void OnShareCallbackReceived(AndroidShareCallbackResult result)
{
    string pkg = result.SelectedPackageName ?? "(알 수 없음)";
    Debug.Log($"[event] ShareCallback: {pkg} 선택됨");
}

private void OnShareChooserActionTapped(AndroidShareChooserActionResult result)
{
    Debug.Log($"[event] Chooser 액션 탭됨: {result.ActionId}");
}
#endif
```

---

### 에러 처리

모든 공유 작업은 `ShareOperationCompleted`(와 호출별 콜백)를 통해 성공·실패를 보고합니다. `IsSuccess`가 `false`인 경우 `ErrorMessage` 필드에 설명이 포함됩니다. null인 Payload, 파일 목록, ID 목록, Chooser 액션은 이 방법으로 보고되지 않고, 메서드가 `ArgumentNullException`을 던집니다.

공유 API에 전달하는 파일은 존재해야 하며, FileProvider가 접근 가능한 디렉터리에 있어야 합니다. 존재하지 않는 경로는 `File not found: <path>`로, 그 디렉터리 밖의 파일은 `File cannot be shared: <path>. Ensure the file is in a supported directory.`로 실패합니다.

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
// ShareOperationCompleted로 에러가 보고됩니다 (IsSuccess = false)
// ErrorMessage: "File not found: /invalid/path/that/does/not/exist/sample.txt"
AndroidShareManager.Instance.ShareFile(new AndroidShareFilePayload
{
    filePath = "/invalid/path/that/does/not/exist/sample.txt"
});
#endif
```

---

## iOS

### 1.14.0 변경 사항

1.14.0부터 iOS 공유 기능은 1.x의 Unity용 브리지가 아니라 native-toolkit의 C ABI 2.0.0으로 동작합니다. `IosShareManager`의 `Share` 메서드와 `ShareCompleted` 이벤트, Payload의 필드, 결과의 프로퍼티는 바뀌지 않았습니다. 올바른 입력으로 공유하면 이전과 같은 공유 시트가 열립니다. 고쳐야 할 부분과 1.13.0과 다른 점은 다음과 같습니다.

#### 코드 수정 방법

- iOS 코드의 `using JonghyunKim.NativeToolkit.Runtime.Share;`를 `using JonghyunKim.NativeToolkit.Runtime.iOS.Share;`로 바꿔 주세요. macOS 코드의 줄은 그대로 두세요(해당 타입은 옮겨지지 않았습니다). macOS 타입도 1.15.0에서 옮겨졌습니다([1.15.0 변경 사항](#1150-변경-사항) 참고).
- 타입 이름은 바뀌지 않았습니다. `IosShareManager`, `IosShareContentPayload`, `IosShareItem`, `IosShareResult`는 네임스페이스만 옮겨졌습니다. Unity는 `using`을 자동으로 고쳐 주지 않습니다. API Updater는 이 패키지의 타입에 대한 참조를 다시 쓰지 않으므로, 이전 네임스페이스를 그대로 쓰는 스크립트는 컴파일에 실패합니다. 이 페이지의 예처럼 `#if UNITY_IOS || UNITY_EDITOR` 안에 작성한 코드는 Editor에서도 컴파일되므로, 오류는 Unity가 스크립트를 컴파일할 때 바로 나타납니다.
- 이전 네임스페이스로 `[SerializeReference]`에 저장한 데이터는 같은 타입으로 값과 함께 불러와집니다. 옮겨진 타입은 이전 네임스페이스를 `[MovedFrom]`으로 기록하고 있습니다.

#### iOS 전체 기능에 공통인 호환성이 깨지는 변경

- **1.x 네이티브 라이브러리를 더 이상 포함하지 않습니다.** `ios-native-toolkit-1.3.0.xcframework`와 `unity-ios-native-toolkit-1.3.0.xcframework`를 제거했습니다. 패키지에 포함된 것은 `ios-native-toolkit-2.0.0.xcframework`와 `ios-native-toolkit-capi-2.0.0.xcframework`(native-toolkit의 C ABI 2.0.0)입니다. 1.x의 Unity용 브리지(`UnityIosPlugin`)를 직접 호출하던 코드는 동작하지 않습니다. 1.13.0으로 내보낸 Xcode 프로젝트에는 덧붙여 내보낼(Append) 수 없습니다. 1.x XCFramework를 계속 참조하는 프로젝트에서는 빌드가 중단되므로, 새 폴더로 내보내 주세요(Replace).
- **"Configure Xcode Project"가 없어졌습니다.** 메뉴 Tools > Native Toolkit > iOS > Configure Xcode Project와 그 창을 삭제했습니다. XCFramework의 링크와 임베드는 `.meta` 설정에 따라 Unity가 직접 합니다. 빌드 후 처리가 내보낸 Xcode 프로젝트를 확인하고, 빠진 것이 있으면 빌드를 중단합니다.
- **iOS 18.0 이상이 필요합니다.** Player Settings > Other Settings > Target minimum iOS Version(또는 사용 중인 빌드 프로필의 같은 설정)이 18.0보다 낮으면 빌드는 메시지를 표시하고 중단됩니다. native-toolkit 2.0.0은 iOS 18.0용으로 빌드되어 있어, iOS 17 이하에서는 앱이 시작 직후에 종료됩니다. [iOS 요구 사항](index.ko.md#ios-요구-사항)을 참고해 주세요.

#### 공유 기능의 변경 사항

- **`IosShareJsonBuilder`를 삭제했습니다.** 1.13.0에서는 `IosShareManager`가 이 클래스(`BuildShareContentJson`)로 Payload에서 JSON을 만들어 1.x 브리지에 전달했습니다. 이제는 Manager가 Payload를 그대로 네이티브 라이브러리에 전달하므로, 이 JSON을 사용하는 곳이 없습니다. 이 페이지의 예처럼 `IosShareContentPayload`를 `IosShareManager.Share`에 전달해 주세요. JSON 문자열을 대신하는 것은 없습니다.
- **결과는 해당 호출의 콜백에 전달됩니다.** 1.13.0은 호출별 콜백을 하나만 가지고 있었고, `Share`를 호출할 때마다 바꿔 넣었습니다. 이전 결과가 오기 전에 `Share`를 다시 호출하면 이전 콜백은 호출되지 않았고, 이전 결과가 나중 호출의 콜백에 전달되기도 했습니다. 이제는 호출마다 콜백을 따로 가집니다.
- **오류 메시지에 URL이나 경로가 들어가지 않습니다.** 네이티브 라이브러리는 오류의 종류만 돌려주므로, 올바르지 않은 URL, 없는 파일, 불러올 수 없는 이미지의 메시지가 짧아졌습니다(아래 표 참고).

#### 1.13.0과 다른 동작

| 상황 | 1.13.0 | 1.14.0 |
| --- | --- | --- |
| `IosShareItem.Url`이 올바른 URL이 아님 | `Invalid URL: <URL>.` | `Invalid URL.` |
| `IosShareItem.Image`를 이미지로 불러올 수 없음(파일이 없는 경우 포함) | `Failed to load image at path: <경로>.` | `Failed to load image.` |
| `IosShareItem.File`의 파일이 없음 | `File not found at path: <경로>.` | `File not found.` |
| 공유 시트를 표시할 수 없음 | `Failed to present the share sheet: <이유>.` | `Failed to present the share sheet.` |
| 사용자가 고른 액티비티가 실패함 | `Failed to present the share sheet: <이유>.` | `Failed to present the share sheet: the share activity failed.` |
| 사용자가 아니라 시스템이 공유 시트를 닫음 | 결과가 오지 않았습니다 | `The share sheet was dismissed without a result.`로 실패합니다 |
| 앱이 포그라운드에 있지만 비활성일 때(제어 센터를 연 상태 등) `Share` 호출 | `No root view controller available to present the share sheet.`로 실패했고, 시트는 나타나지 않았습니다 | 공유 시트가 나타납니다. 닫으면 `IsSuccess = true`, `Completed = false`가 전달됩니다 |
| 이전 결과가 오기 전에 `Share`를 다시 호출 | 나중 호출이 콜백을 바꿔 넣었습니다. 이전 콜백은 호출되지 않았고, 이전 결과가 나중 호출의 콜백에 전달되기도 했습니다 | 각 결과는 해당 호출에서 전달한 콜백에 전달됩니다 |
| 같은 프레임에서 `Share`를 2번 호출 | 공유 시트는 하나만 나타났습니다. 닫으면 결과가 `ShareCompleted`와 두 번째 호출의 콜백에 한 번씩 전달되었고, 첫 번째 호출의 콜백은 호출되지 않았습니다 | 지금도 공유 시트는 하나만 나타납니다. 나머지 호출은 시트가 표시된 뒤(늦어도 약 10초 뒤) `Failed to present the share sheet.`로 실패하고, 시트를 닫으면 그 결과는 시트를 띄운 호출에 전달됩니다. 두 호출 모두 결과를 정확히 한 번 받고, `ShareCompleted`도 두 번 발생합니다. 어느 쪽이 실패할지는 정해져 있지 않습니다 |
| null 아이템, `type`이 `text`·`url`·`image`·`file` 중 어느 것도 아닌 아이템, `value`가 null인 아이템 | 조용히 제외했습니다 | 똑같이 제외하고, 로그에 경고를 출력합니다. 경고에는 아이템의 수와 `type`만 나오고 값은 나오지 않습니다 |
| null을 포함한 `excludedActivityTypes` | 목록 전체를 조용히 무시했습니다 | 똑같이 목록 전체를 무시하고, 로그에 경고를 출력합니다 |
| 아이템의 `value`, `subject`, `previewTitle`, 제외할 액티비티 타입에 U+0000이 있음 | 전체가 전달되었습니다 | 그 문자에서 잘리고, 로그에 경고를 출력합니다 |

바뀌지 않은 것: payload가 null이거나 `items`가 비어 있으면 `No shareable items were provided.`로 실패하며, 위의 아이템을 제외하고 남는 것이 없을 때도 마찬가지입니다. 공백뿐인 `subject`나 `previewTitle`은 생략합니다. Editor에서는 모든 공유가 `iOS share is only available on an iOS device.`로 실패합니다. 앱이 백그라운드에 있을 때 호출한 공유는 앱이 포그라운드로 돌아온 뒤 `No root view controller available to present the share sheet.`로 실패합니다. 결과는 `Share`가 반환된 뒤에 `ShareCompleted`, 호출별 콜백 순으로 전달되며, 사용자의 취소는 `Completed = false`인 성공입니다.

### 설정

#### 네임스페이스 가져오기

`IosShareManager`는 iOS Player와 Editor(`UNITY_IOS || UNITY_EDITOR`)에서 컴파일되므로, 이 페이지의 예는 Editor에서도 컴파일됩니다. Editor에서는 `Share`가 아무것도 표시하지 않고 `iOS share is only available on an iOS device.` 실패가 전달됩니다([에러 처리](#에러-처리-1) 참조).

```csharp
#if UNITY_IOS || UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Share;
#endif
```

#### 이미지·파일 공유 시 경로

Android와 달리 iOS에는 FileProvider 제약이 없습니다. `Application.persistentDataPath` 아래의 파일은 그대로 공유할 수 있습니다.

```csharp
string path = Path.Combine(Application.persistentDataPath, "my_image.png");
```

---

### 텍스트 공유

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosShareManager.Instance.Share(new IosShareContentPayload
{
    items = new[] { IosShareItem.Text("Shared from Unity Native Toolkit") }
});
#endif
```

<p align="center">
    <img src="images/ios/share/Example_IosShareManager_ShareText.png" alt="Example_IosShareManager_ShareText" width="400" />
</p>

---

### URL 공유

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosShareManager.Instance.Share(new IosShareContentPayload
{
    items = new[] { IosShareItem.Url("https://unity.com") }
});
#endif
```

<p align="center">
    <img src="images/ios/share/Example_IosShareManager_ShareUrl.png" alt="Example_IosShareManager_ShareUrl" width="400" />
</p>

---

### 프리뷰 포함 URL 공유

`previewTitle`을 지정하면 공유 시트의 콘텐츠 프리뷰 영역에 표시되는 제목을 설정할 수 있습니다.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosShareManager.Instance.Share(new IosShareContentPayload
{
    items = new[] { IosShareItem.Url("https://unity.com") },
    previewTitle = "Unity"
});
#endif
```

<p align="center">
    <img src="images/ios/share/Example_IosShareManager_ShareUrlPreview.png" alt="Example_IosShareManager_ShareUrlPreview" width="400" />
</p>

---

### 이미지 공유

```csharp
#if UNITY_IOS || UNITY_EDITOR
string imagePath = Path.Combine(Application.persistentDataPath, "share_sample_image.png");
// Share를 호출하기 전에 imagePath에 PNG 파일을 작성해 두세요.

IosShareManager.Instance.Share(new IosShareContentPayload
{
    items = new[] { IosShareItem.Image(imagePath) }
});
#endif
```

<p align="center">
    <img src="images/ios/share/Example_IosShareManager_ShareImage.png" alt="Example_IosShareManager_ShareImage" width="400" />
</p>

---

### 다중 이미지 공유

```csharp
#if UNITY_IOS || UNITY_EDITOR
string imagePath1 = Path.Combine(Application.persistentDataPath, "share_sample_image_1.png");
string imagePath2 = Path.Combine(Application.persistentDataPath, "share_sample_image_2.png");
// Share를 호출하기 전에 각 경로에 PNG 파일을 작성해 두세요.

IosShareManager.Instance.Share(new IosShareContentPayload
{
    items = new[] { IosShareItem.Image(imagePath1), IosShareItem.Image(imagePath2) }
});
#endif
```

<p align="center">
    <img src="images/ios/share/Example_IosShareManager_ShareImages.png" alt="Example_IosShareManager_ShareImages" width="400" />
</p>

---

### 파일 공유

```csharp
#if UNITY_IOS || UNITY_EDITOR
string filePath = Path.Combine(Application.persistentDataPath, "share_sample_file.txt");
File.WriteAllText(filePath, "This is a sample text file shared from Unity Native Toolkit.");

IosShareManager.Instance.Share(new IosShareContentPayload
{
    items = new[] { IosShareItem.File(filePath) }
});
#endif
```

<p align="center">
    <img src="images/ios/share/Example_IosShareManager_ShareFile.png" alt="Example_IosShareManager_ShareFile" width="400" />
</p>

---

### 다중 파일 공유

```csharp
#if UNITY_IOS || UNITY_EDITOR
string filePath1 = Path.Combine(Application.persistentDataPath, "share_sample_file_1.txt");
string filePath2 = Path.Combine(Application.persistentDataPath, "share_sample_file_2.txt");
File.WriteAllText(filePath1, "Sample file 1 from Unity Native Toolkit.");
File.WriteAllText(filePath2, "Sample file 2 from Unity Native Toolkit.");

IosShareManager.Instance.Share(new IosShareContentPayload
{
    items = new[] { IosShareItem.File(filePath1), IosShareItem.File(filePath2) }
});
#endif
```

<p align="center">
    <img src="images/ios/share/Example_IosShareManager_ShareFiles.png" alt="Example_IosShareManager_ShareFiles" width="400" />
</p>

---

### 텍스트와 URL 공유

한 번의 `Share` 호출로 서로 다른 종류의 여러 아이템을 함께 공유할 수 있습니다.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosShareManager.Instance.Share(new IosShareContentPayload
{
    items = new[] { IosShareItem.Text("Check this out"), IosShareItem.Url("https://unity.com") }
});
#endif
```

<p align="center">
    <img src="images/ios/share/Example_IosShareManager_ShareMultiple.png" alt="Example_IosShareManager_ShareMultiple" width="400" />
</p>

---

### 제목 포함 공유

`subject`는 Mail 등의 액티비티에서 메시지 제목으로 사용됩니다.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosShareManager.Instance.Share(new IosShareContentPayload
{
    items = new[] { IosShareItem.Text("Body text") },
    subject = "Sample Subject"
});
#endif
```

<p align="center">
    <img src="images/ios/share/Example_IosShareManager_ShareWithSubject.png" alt="Example_IosShareManager_ShareWithSubject" width="400" />
</p>

---

### 특정 액티비티 제외 공유

`excludedActivityTypes`를 지정하면 공유 시트에서 지정한 액티비티 타입(raw identifier)을 숨길 수 있습니다.

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosShareManager.Instance.Share(new IosShareContentPayload
{
    items = new[] { IosShareItem.Url("https://unity.com") },
    excludedActivityTypes = new[]
    {
        "com.apple.UIKit.activity.CopyToPasteboard",
        "com.apple.UIKit.activity.PostToFacebook"
    }
});
#endif
```

<p align="center">
    <img src="images/ios/share/Example_IosShareManager_ShareExcludingActivities.png" alt="Example_IosShareManager_ShareExcludingActivities" width="400" />
</p>

> **참고:** 특정 액티비티 타입이 실제로 공유 시트에 표시되는지 여부는 기기와 설치된 앱에 따라 달라집니다. Facebook과 같은 서드파티 액티비티는 테스트 기기에 설치되어 있지 않을 수 있으므로, `com.apple.UIKit.activity.CopyToPasteboard`(복사)를 주요 확인 대상으로 삼으세요.

---

### 결과 수신

화면 전환 후 오래된 참조를 피하기 위해 `OnEnable`에서 `ShareCompleted`를 구독하고 `OnDisable`에서 해제합니다. `ShareCompleted`는 `Share`에 전달한 개별 콜백보다 항상 먼저 발생합니다.

```csharp
private void OnEnable()
{
#if UNITY_IOS || UNITY_EDITOR
    IosShareManager.Instance.ShareCompleted += OnShareCompleted;
#endif
}

private void OnDisable()
{
#if UNITY_IOS || UNITY_EDITOR
    IosShareManager.Instance.ShareCompleted -= OnShareCompleted;
#endif
}

#if UNITY_IOS || UNITY_EDITOR
private void OnShareCompleted(IosShareResult result)
{
    if (!result.IsSuccess)
    {
        Debug.LogError($"Share failed: {result.ErrorMessage}");
        return;
    }

    if (result.Completed)
    {
        Debug.Log($"Share completed: activityType={result.ActivityType}");
    }
    else
    {
        Debug.Log("Share cancelled by the user.");
    }
}
#endif
```

> **참고:** 사용자의 취소는 에러로 취급되지 않습니다. `IsSuccess`는 `true`, `Completed`는 `false`가 되며 `ActivityType`은 `null`이 됩니다.

---

### 에러 처리

모든 `Share` 호출 결과는 호출이 반환된 뒤 `ShareCompleted`(및 `Share`에 전달한 개별 콜백)를 통해 보고됩니다. 호출이 겹친 경우(같은 프레임에서 2번 호출한 경우 등)에는 시트가 하나만 나타나고, 다른 호출은 `Failed to present the share sheet.`로 실패합니다([1.13.0과 다른 동작](#1130과-다른-동작) 참조). `IsSuccess`가 `false`인 경우 `ErrorMessage`는 항상 non-null입니다. 메시지에는 전달한 URL이나 경로가 들어가지 않습니다.

```csharp
#if UNITY_IOS || UNITY_EDITOR
// 아이템 없음: 공유 시트를 표시하지 않고 실패합니다.
// ErrorMessage: "No shareable items were provided."
IosShareManager.Instance.Share(new IosShareContentPayload
{
    items = Array.Empty<IosShareItem>()
});

// 유효하지 않은 URL 문자열: 네이티브 유효성 검사 오류로 실패합니다.
// ErrorMessage: "Invalid URL."
IosShareManager.Instance.Share(new IosShareContentPayload
{
    items = new[] { IosShareItem.Url("not a valid url") }
});

// 파일 없음: 네이티브 레이어가 파일을 찾지 못하면 실패합니다.
// ErrorMessage: "File not found."
IosShareManager.Instance.Share(new IosShareContentPayload
{
    items = new[] { IosShareItem.File("/nonexistent/share-missing.txt") }
});

// 이미지 없음: 네이티브 레이어가 이미지를 로드하지 못하면 실패합니다.
// ErrorMessage: "Failed to load image."
IosShareManager.Instance.Share(new IosShareContentPayload
{
    items = new[] { IosShareItem.Image("/nonexistent/share-missing.png") }
});
#endif
```

---

## macOS

macOS 공유 기능은 `MacShareManager`를 통해 제공됩니다. 두 가지 진입점을 제공합니다. `Share`는 시스템 공유 서비스 피커(`NSSharingServicePicker`)를 표시하고, `ShareViaService`는 피커를 표시하지 않고 지정한 서비스 하나를 직접 실행합니다.

> **참고:** `Share`(피커)는 `NSSharingServicePicker.show(...)`가 `mouseDown` 이벤트 컨텍스트를 요구하므로, 버튼 클릭과 같은 사용자 시작 액션에서 호출해야 합니다. `ShareViaService`는 이 제약이 없으며, 결정적인 결과가 필요한 경우(예: 항상 Mail로 공유) 더 안정적인 방법입니다.

### 1.15.0 변경 사항

1.15.0부터 macOS 공유 기능은 1.x의 Unity용 브리지가 아니라 native-toolkit의 C ABI 2.0.0으로 동작합니다. `MacShareManager`의 `Share`·`ShareViaService` 메서드와 `ShareCompleted` 이벤트, 인수, Payload의 필드, `MacShareServiceNames`의 값, 결과의 프로퍼티는 바뀌지 않았습니다. 올바른 입력으로 공유하면 이전과 같은 피커가 열리고, 이름으로 지정한 서비스가 실행됩니다. 고쳐야 할 부분과 1.14.0과 다른 점은 다음과 같습니다.

#### 코드 수정 방법

- macOS 코드의 `using JonghyunKim.NativeToolkit.Runtime.Share;`를 `using JonghyunKim.NativeToolkit.Runtime.macOS.Share;`로 바꿔 주세요. 1.14.0의 iOS 변경 사항에서 "macOS 코드에서는 그대로 두라"고 안내한 줄입니다. 이전 네임스페이스 `JonghyunKim.NativeToolkit.Runtime.Share`는 제거되었습니다. 이전 `using` 줄은 어느 OS용 코드에서든 컴파일 오류가 됩니다. macOS 코드에서는 위와 같이 바꾸고, Mac 타입을 쓰지 않는 코드(1.13.0·1.14.0의 안내에 따라 Android·iOS·Windows 코드에 남겨 둔 줄 등)에서는 지워 주세요.
- 타입 이름은 바뀌지 않았습니다. `MacShareManager`, `MacShareContentPayload`, `MacShareItem`, `MacShareResult`, `MacShareServiceNames`는 네임스페이스만 옮겨졌고, 필드, 메서드, 기본값도 같습니다. Unity는 `using`을 자동으로 고쳐 주지 않습니다. API Updater는 이 패키지의 타입에 대한 참조를 다시 쓰지 않으므로, 이전 네임스페이스로 Mac 타입을 쓰는 스크립트는 컴파일에 실패합니다. 이 페이지의 예처럼 `#if UNITY_STANDALONE_OSX || UNITY_EDITOR` 안에 작성한 코드는 Editor에서도 컴파일되므로, 오류는 Unity가 스크립트를 컴파일할 때 바로 나타납니다. `#if UNITY_STANDALONE_OSX && !UNITY_EDITOR` 안에 작성한 코드는 macOS Player를 빌드할 때만 컴파일되므로, 오류도 그때 처음 나타납니다.
- 이전 네임스페이스로 `[SerializeReference]`에 저장한 데이터는 같은 타입으로 값과 함께 불러와집니다. 옮겨진 타입은 이전 네임스페이스를 `[MovedFrom]`으로 기록하고 있습니다.
- **`MacShareJsonBuilder`를 삭제했습니다.** 1.14.0에서는 `MacShareManager`가 이 클래스(`BuildShareContentJson`)로 Payload에서 JSON을 만들어 1.x 브리지에 전달했습니다. 이제는 Manager가 Payload를 그대로 네이티브 라이브러리에 전달하므로, 이 JSON을 사용하는 곳이 없습니다. 이 페이지의 예처럼 `MacShareContentPayload`를 `MacShareManager.Share`나 `ShareViaService`에 전달해 주세요. JSON 문자열을 대신하는 것은 없습니다.

#### macOS 전체 기능에 공통인 호환성이 깨지는 변경

- **1.x 네이티브 라이브러리를 더 이상 포함하지 않습니다.** `UnityMacPlugin.framework`(1.x의 Unity용 브리지)를 제거했습니다. 패키지에 포함된 것은 `mac-native-toolkit-2.0.0.xcframework`와 `mac-native-toolkit-capi-2.0.0.xcframework`(native-toolkit의 C ABI 2.0.0)입니다. 1.x 브리지를 직접 호출하던 코드는 동작하지 않습니다. 1.14.0의 "Configure Xcode Project"를 적용한 프로젝트처럼 1.x 라이브러리(`unity-mac-native-toolkit-1.3.0.xcframework`)를 계속 참조하는 Xcode 프로젝트에 "Append"로 내보내면 빌드가 중단됩니다. "Replace"로 내보내거나 새 폴더로 내보내 주세요.
- **"Configure Xcode Project"가 없어졌습니다.** 메뉴 Tools > Native Toolkit > macOS > Configure Xcode Project와 그 창, 공개된 `MacFrameworkPatcher`를 삭제했습니다. 내보낼 때마다 빌드 후 처리가 두 라이브러리의 링크와 임베드, 알림 준비(`Main.cpp`)를 수행합니다.
- **"Create Xcode Project"가 필요합니다.** macOS 빌드는 Build Profile(또는 Build Settings)의 Create Xcode Project를 켜고, 내보낸 Xcode 프로젝트에서 앱을 빌드해 주세요. macOS Editor에서는 꺼져 있으면 macOS 기능을 쓰지 않는 앱이라도 빌드가 처음에 메시지를 표시하고 중단됩니다. Test Runner가 macOS Player에서 테스트를 실행하기 위해 하는 빌드도 마찬가지입니다(코드에서 읽은 것이며, 확인하지 않았습니다). Windows Editor에서는 빌드가 중단되지 않지만, 만들어진 앱에서는 macOS 기능이 모두 '사용할 수 없음' 실패가 됩니다([macOS 요구 사항](index.ko.md#macos-요구-사항) 참고).
- **macOS 15.0 이상이 필요합니다.** Player Settings > Other Settings > Minimum macOS Version(또는 사용 중인 빌드 프로필의 같은 설정)이 15.0보다 낮으면 빌드는 메시지를 표시하고 중단됩니다. [macOS 요구 사항](index.ko.md#macos-요구-사항)을 참고해 주세요.

#### 1.14.0과 다른 동작

| 상황 | 1.14.0 | 1.15.0 |
| --- | --- | --- |
| 이전 결과가 오기 전에 `Share`를 다시 호출 | 나중 호출이 콜백을 바꿔 넣었습니다. 이전 콜백은 호출되지 않았고, 이전 결과는 `ShareCompleted`에만 전달되었습니다 | 각 결과는 해당 호출에서 전달한 콜백에 전달됩니다 |
| 피커가 표시된 동안 `Share`나 `ShareViaService`를 다시 호출 | 즉시 `A share operation is already in progress.`로 실패했습니다. 아이템의 URL이 올바르지 않으면 먼저 `Invalid URL: <URL>.`로 실패했습니다 | 피커를 닫기 전에 `A share operation is already in progress, or the sharing picker could not be shown.`로 실패합니다. 아이템의 URL이 올바르지 않아도 이 메시지입니다(payload가 null이거나 `items`가 비어 있으면 이전처럼 `No shareable items were provided.`입니다) |
| 결과를 보고하지 않는 서비스를 사용자가 고른 뒤 | 이후의 `Share`와 `ShareViaService`는 `A share operation is already in progress.`로 실패했습니다 | 이후에도 실패하며, 메시지는 `A share operation is already in progress, or the sharing picker could not be shown.`입니다. 확인하지 않았습니다 |
| 피커가 표시된 동안 `MacDialogManager.ShowDialog` 호출 | 알림창이 바로 나타났고, 나타날 때 피커가 닫혔습니다. 결과는 다이얼로그, 공유 순으로 전달되었습니다 | 알림창은 피커가 닫힐 때까지 나타나지 않습니다. 결과는 공유, 다이얼로그 순으로 전달됩니다 |
| 앱이 포그라운드에 없을 때 `ShareViaService` 호출 | 포그라운드인지 보지 않고 서비스를 실행했습니다(없는 서비스면 `Sharing service unavailable: <이름>.`) | `The app is not in the foreground.`로 실패합니다 |
| 앱이 포그라운드에 있지만 보이는 창이 없을 때 `ShareViaService` 호출 | 창을 보지 않고 서비스를 실행했습니다 | `The app is not in the foreground.`로 실패할 것으로 예상됩니다. 확인하지 않았습니다 |
| 앱이 포그라운드에 없을 때 올바르지 않은 URL 아이템으로 `Share` 호출 | `Invalid URL: <URL>.` | `No key window available to anchor the sharing picker.`(포그라운드인지를 먼저 확인합니다) |
| 창을 Dock으로 내렸을 때, 또는 창이 다른 Space에 있을 때 `Share` 호출 | 주 창이 남아 있으면 그 창을 기준으로 피커를 띄우려 했습니다 | 피커는 나타나지 않고 `No key window available to anchor the sharing picker.`로 실패합니다. 확인하지 않았습니다 |
| 앱 자신의 모달 창이 표시된 동안 `Share` 호출 | 피커를 띄웠습니다 | `A share operation is already in progress, or the sharing picker could not be shown.`로 실패할 것으로 예상됩니다. 확인하지 않았습니다 |
| `ShareCompleted`의 구독자가 예외를 던짐 | 예외를 로그에 출력하고, 해당 호출의 콜백은 호출되지 않았습니다 | 예외를 로그에 출력하고, 해당 호출의 콜백도 호출합니다 |
| 모든 아이템이 제외되는 공유(null 아이템만 있는 경우 등)를 호출하고, 결과가 오기 전에 `MacShareManager`를 파기한 뒤 다시 만듦 | 결과는 전달된 시점의 Manager의 `ShareCompleted`에 나왔습니다 | 결과는 호출한 시점의 Manager의 `ShareCompleted`에 나옵니다. 확인하지 않았습니다 |
| null 아이템, `type`이 `text`·`url`·`image`·`file` 중 어느 것도 아닌 아이템, `value`가 null인 아이템 | 조용히 제외했습니다 | 똑같이 제외하고, 로그에 경고를 출력합니다. 경고에는 아이템의 수와 `type`만 나오고 값은 나오지 않습니다 |
| null을 포함한 `excludedServiceTitles`나 `recipients` | 목록 전체를 조용히 무시했습니다 | 똑같이 목록 전체를 무시하고, 로그에 경고를 출력합니다 |
| 아이템의 `value`, `subject`, `excludedServiceTitles`, `recipients`, 서비스 이름에 U+0000이 있음 | 전체가 전달되었습니다 | 그 문자에서 잘리고, 로그에 경고를 출력합니다 |

실패했을 때의 `ErrorMessage` 메시지는 다음과 같이 바뀌었습니다.

| 상황 | 1.14.0 | 1.15.0 |
| --- | --- | --- |
| `MacShareItem.Url`이 올바른 URL이 아님 | `Invalid URL: <URL>.` | `Invalid URL.` |
| `MacShareItem.Image`를 이미지로 불러올 수 없음(파일이 없는 경우 포함) | `Failed to load image at path: <경로>.` | `Failed to load image.` |
| `MacShareItem.File`의 파일이 없음 | `File not found at path: <경로>.` | `File not found.` |
| 이전 공유가 끝나지 않았거나 피커를 띄울 수 없음 | `A share operation is already in progress.` | `A share operation is already in progress, or the sharing picker could not be shown.` |
| 사용자가 고른 서비스가 실패함 | `Failed to share: <이유>` | `Failed to share: the sharing service failed.` |
| 앱이 포그라운드에 없을 때의 `ShareViaService` | — | `The app is not in the foreground.` |
| 네이티브 라이브러리가 아이템을 받아들이지 않음 | — | `Invalid share item.` |
| 네이티브 라이브러리가 요청을 받아들이지 않음 | — | `Failed to share: the request was rejected (<오류 이름>).` |
| 그 밖의 오류 | — | `Failed to share: <오류 이름>.`(예: `Failed to share: UNKNOWN.`) |

"—"는 1.15.0에서 새로 생긴 메시지입니다. 네이티브 라이브러리는 오류의 종류만 돌려주므로, 전달한 URL이나 경로는 메시지에 들어가지 않습니다. 서비스 이름은 이전처럼 `Sharing service unavailable: <이름>.`에 들어갑니다.

바뀌지 않은 것: payload가 null이거나 `items`가 비어 있으면 `No shareable items were provided.`로 실패하며, 위의 아이템을 제외하고 남는 것이 없을 때도 마찬가지입니다. `ShareViaService`는 서비스 이름이 null이거나 비어 있으면 `Sharing service name must not be empty.`, 없는 서비스면 `Sharing service unavailable: <이름>.`로 실패합니다. 앱이 포그라운드에 없을 때의 `Share`는 `No key window available to anchor the sharing picker.`로 실패합니다. 공백뿐인 `subject`는 생략합니다. Editor에서는 모든 공유가 `macOS share is only available on a macOS Standalone player.`로 실패합니다. 결과는 `Share`나 `ShareViaService`가 반환된 뒤에 `ShareCompleted`, 호출별 콜백 순으로 전달되며, 사용자의 취소는 `Completed = false`, `ServiceName = null`인 성공입니다. 네이티브 라이브러리가 결과를 돌려주기 전에 `MacShareManager`를 파기하면 해당 호출의 콜백은 호출되지 않고, 결과는 돌아온 시점의 Manager의 `ShareCompleted`에 나옵니다(Manager가 없으면 나오지 않습니다). 결과가 돌아온 뒤 Unity가 다음 `Update`에서 전달하기 전에 파기한 경우에는, 돌아온 시점의 Manager(파기한 Manager)의 `ShareCompleted`와 해당 호출의 콜백이 모두 1회 호출됩니다. 다시 만든 Manager의 `ShareCompleted`에는 나오지 않습니다. Manager를 파기한 뒤에 호출되어도 문제가 없는 핸들러로 작성해 주세요.

### 설정

#### 네임스페이스 임포트

`MacShareManager`는 macOS Player와 Editor(`UNITY_STANDALONE_OSX || UNITY_EDITOR`)에서 컴파일되므로, 이 페이지의 예는 빌드 타겟과 관계없이 Editor에서도 컴파일할 수 있습니다. Editor에서 `Share`와 `ShareViaService`는 아무것도 표시하지 않고, `macOS share is only available on a macOS Standalone player.` 실패가 전달됩니다([에러 처리](#에러-처리-2) 참고).

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Share;
#endif
```

#### 이미지·파일 공유 시 경로

macOS에는 Android와 같은 FileProvider 제약이 없습니다. `Application.persistentDataPath` 아래의 모든 파일을 직접 공유할 수 있습니다.

```csharp
string path = Path.Combine(Application.persistentDataPath, "my_image.png");
```

---

### 텍스트 공유

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacShareManager.Instance.Share(new MacShareContentPayload
{
    items = new[] { MacShareItem.Text("Shared from Unity Native Toolkit") }
});
#endif
```

<p align="center">
    <img src="images/mac/share/Example_MacShareManager_ShareText.png" alt="Example_MacShareManager_ShareText" width="800" />
</p>

---

### URL 공유

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacShareManager.Instance.Share(new MacShareContentPayload
{
    items = new[] { MacShareItem.Url("https://unity.com") }
});
#endif
```

<p align="center">
    <img src="images/mac/share/Example_MacShareManager_ShareUrl.png" alt="Example_MacShareManager_ShareUrl" width="800" />
</p>

---

### 이미지 공유

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
string imagePath = Path.Combine(Application.persistentDataPath, "share_sample_image.png");
// Share를 호출하기 전에 imagePath에 PNG 파일을 씁니다.

MacShareManager.Instance.Share(new MacShareContentPayload
{
    items = new[] { MacShareItem.Image(imagePath) }
});
#endif
```

<p align="center">
    <img src="images/mac/share/Example_MacShareManager_ShareImage.png" alt="Example_MacShareManager_ShareImage" width="800" />
</p>

---

### 파일 공유

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
string filePath = Path.Combine(Application.persistentDataPath, "share_sample_file.txt");
File.WriteAllText(filePath, "This is a sample text file shared from Unity Native Toolkit.");

MacShareManager.Instance.Share(new MacShareContentPayload
{
    items = new[] { MacShareItem.File(filePath) }
});
#endif
```

<p align="center">
    <img src="images/mac/share/Example_MacShareManager_ShareFile.png" alt="Example_MacShareManager_ShareFile" width="800" />
</p>

---

### 다중 이미지 공유

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
string imagePath1 = Path.Combine(Application.persistentDataPath, "share_sample_image_1.png");
string imagePath2 = Path.Combine(Application.persistentDataPath, "share_sample_image_2.png");
// Share를 호출하기 전에 각 경로에 PNG 파일을 씁니다.

MacShareManager.Instance.Share(new MacShareContentPayload
{
    items = new[] { MacShareItem.Image(imagePath1), MacShareItem.Image(imagePath2) }
});
#endif
```

<p align="center">
    <img src="images/mac/share/Example_MacShareManager_ShareImages.png" alt="Example_MacShareManager_ShareImages" width="800" />
</p>

---

### 다중 파일 공유

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
string filePath1 = Path.Combine(Application.persistentDataPath, "share_sample_file_1.txt");
string filePath2 = Path.Combine(Application.persistentDataPath, "share_sample_file_2.txt");
File.WriteAllText(filePath1, "Sample file 1 from Unity Native Toolkit.");
File.WriteAllText(filePath2, "Sample file 2 from Unity Native Toolkit.");

MacShareManager.Instance.Share(new MacShareContentPayload
{
    items = new[] { MacShareItem.File(filePath1), MacShareItem.File(filePath2) }
});
#endif
```

<p align="center">
    <img src="images/mac/share/Example_MacShareManager_ShareFiles.png" alt="Example_MacShareManager_ShareFiles" width="800" />
</p>

---

### 텍스트와 URL 공유

서로 다른 종류의 여러 아이템을 하나의 `Share` 호출로 함께 공유할 수 있습니다.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacShareManager.Instance.Share(new MacShareContentPayload
{
    items = new[] { MacShareItem.Text("Check this out"), MacShareItem.Url("https://unity.com") }
});
#endif
```

<p align="center">
    <img src="images/mac/share/Example_MacShareManager_ShareTextAndUrl.png" alt="Example_MacShareManager_ShareTextAndUrl" width="800" />
</p>

---

### 서비스 제외 공유

`excludedServiceTitles`는 지정한 문자열과 일치하는 표시 제목을 가진 서비스를 숨깁니다(`NSSharingService.title`에 대한 베스트 에포트 매칭).

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacShareManager.Instance.Share(new MacShareContentPayload
{
    items = new[] { MacShareItem.Url("https://unity.com") },
    excludedServiceTitles = new[] { "Add to Reading List" }
});
#endif
```

<p align="center">
    <img src="images/mac/share/Example_MacShareManager_ShareExcludingServices.png" alt="Example_MacShareManager_ShareExcludingServices" width="800" />
</p>

---

### 지정 서비스 경유 공유 (Mail)

`ShareViaService`는 피커를 표시하지 않고 지정한 하나의 공유 서비스를 직접 실행합니다. `recipients`와 `subject`는 대상 서비스가 이를 지원하는 경우(예: Mail)에 적용됩니다. 알려진 raw 서비스 식별자는 `MacShareServiceNames`를 사용하세요.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacShareManager.Instance.ShareViaService(MacShareServiceNames.MailCompose, new MacShareContentPayload
{
    items = new[] { MacShareItem.Text("Body text") },
    recipients = new[] { "test@example.com" },
    subject = "Sample Subject"
});
#endif
```

<p align="center">
    <img src="images/mac/share/Example_MacShareManager_ShareViaMail.png" alt="Example_MacShareManager_ShareViaMail" width="800" />
</p>

> **참고:** `MacShareServiceNames`에는 `MailCompose`와 같이 잘 알려진 raw `NSSharingService.Name` 식별자가 정의되어 있습니다. 이는 `ShareViaService`에 전달하는 입력 식별자이며, `MacShareResult.ServiceName`으로 반환되는 표시 이름이 아닙니다.

---

### 결과 수신

화면 전환 후 오래된 참조를 방지하기 위해 `OnEnable`에서 `ShareCompleted`를 구독하고 `OnDisable`에서 해제하세요. `ShareCompleted`는 `Share`와 `ShareViaService` 모두에서 발생하며, 두 메서드에 전달한 개별 콜백보다 항상 먼저 발생합니다.

```csharp
private void OnEnable()
{
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
    MacShareManager.Instance.ShareCompleted += OnShareCompleted;
#endif
}

private void OnDisable()
{
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
    MacShareManager.Instance.ShareCompleted -= OnShareCompleted;
#endif
}

#if UNITY_STANDALONE_OSX || UNITY_EDITOR
private void OnShareCompleted(MacShareResult result)
{
    if (!result.IsSuccess)
    {
        Debug.LogError($"공유 실패: {result.ErrorMessage}");
        return;
    }

    if (result.Completed)
    {
        Debug.Log($"공유 완료: service={result.ServiceName}");
    }
    else
    {
        Debug.Log("사용자가 공유를 취소했습니다.");
    }
}
#endif
```

> **참고:** 사용자 취소는 에러가 아닙니다. `IsSuccess`는 `true`, `Completed`는 `false`이며 `ServiceName`은 `null`이 됩니다.

---

### 에러 처리

모든 `Share` / `ShareViaService` 호출은 `ShareCompleted`(및 선택적 개별 콜백)를 통해 결과를 전달합니다. `IsSuccess`가 `false`일 때 `ErrorMessage`는 항상 non-null입니다.

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
// 아이템 없음: 피커를 표시하지 않고 즉시 실패합니다.
// ErrorMessage: "No shareable items were provided."
MacShareManager.Instance.Share(new MacShareContentPayload
{
    items = Array.Empty<MacShareItem>()
});

// 잘못된 URL 문자열: 네이티브 검증 오류로 실패합니다.
// ErrorMessage: "Invalid URL."
MacShareManager.Instance.Share(new MacShareContentPayload
{
    items = new[] { MacShareItem.Url("not a valid url") }
});

// 파일 없음: 네이티브 레이어가 파일을 찾지 못하면 실패합니다.
// ErrorMessage: "File not found."
MacShareManager.Instance.Share(new MacShareContentPayload
{
    items = new[] { MacShareItem.File("/nonexistent/share-missing.txt") }
});

// 이미지 없음: 네이티브 레이어가 이미지를 로드하지 못하면 실패합니다.
// ErrorMessage: "Failed to load image."
MacShareManager.Instance.Share(new MacShareContentPayload
{
    items = new[] { MacShareItem.Image("/nonexistent/share-missing.png") }
});

// 알 수 없는 서비스: 지정한 서비스가 존재하지 않거나 실행할 수 없으면 실패합니다.
// ErrorMessage: "Sharing service unavailable: invalid.service."
MacShareManager.Instance.ShareViaService("invalid.service", new MacShareContentPayload
{
    items = new[] { MacShareItem.Text("Body text") }
});
#endif
```
