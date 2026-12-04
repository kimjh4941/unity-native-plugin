# Unity Native Toolkit (Unity 6)

[English](index.md) | [Korean](index.ko.md) | [Japanese](index.ja.md)

- Unity 6+에서 네이티브 기능을 제공하는 툴킷입니다.
- 패키지에는 Android/iOS/Windows/macOS용 네이티브 플러그인과 샘플 씬이 포함되며, 다이얼로그·알림·공유 등의 네이티브 기능을 싱글톤 API로 사용할 수 있습니다.
- Android에서는 네이티브 라이브러리와 그 Gradle 의존성을 빌드가 자동으로 추가합니다. iOS에서는 Unity가 네이티브 라이브러리를 자동으로 링크하고 임베드합니다. macOS에서는 내보낸 Xcode 프로젝트에 빌드가 네이티브 라이브러리를 자동으로 링크하고 임베드합니다.

# 버전

## 1.15.0

# 지원 OS 버전

- Android 12 이상
- iOS 18 이상
- Windows 11 이상
- macOS 15 이상

## Android 요구 사항

- Unity: 6000.0.61f1, 6000.3.1f1, 6000.4.1f1 이상. 네이티브 라이브러리의 AndroidX 의존성에 Android Gradle Plugin 8.9.1이 필요합니다.
- Minimum API Level: 31(Android 12).
- Scripting Backend: IL2CPP. Mono는 지원하지 않습니다(Unity의 Android용 Mono는 ARMv7만 빌드할 수 있습니다).
- Target Architectures: ARM64(x86_64도 동작합니다). ARMv7(32비트)도 포함하는 빌드는 Gradle이 실행되기 전에 메시지를 표시하고 중단됩니다.
- Gradle: 설정할 것이 없습니다. 네이티브 라이브러리의 실행 시 의존성은 빌드가 `unityLibrary/build.gradle`에 추가합니다.
- 초기화: 네이티브 라이브러리는 앱이 시작될 때 AndroidX App Startup(`androidx.startup.InitializationProvider`. 네이티브 라이브러리가 merged manifest에 추가합니다)으로 자동 초기화됩니다. 제거하지 마세요. 앱에서 App Startup을 제거하면, 라이브러리를 직접 초기화할 때까지 모든 호출이 실패합니다. 첫 호출 전에 `new AndroidJavaClass("com.jonghyunkim.nativetoolkit.capi.NativeToolkitCApi").GetStatic<AndroidJavaObject>("INSTANCE").Call<AndroidJavaObject>("init", activity)`를 호출해 주세요.

## 1.13.0 변경 사항 (Android)

1.13.0부터 Android의 모든 기능이 native-toolkit의 C ABI 2.0.0으로 동작합니다. Android 타입은 `JonghyunKim.NativeToolkit.Runtime.<Feature>`에서 `JonghyunKim.NativeToolkit.Runtime.Android.<Feature>`로 옮겨졌고, `Android` 접두사가 없던 Android 타입은 이름이 바뀌었습니다. 1.x 네이티브 라이브러리와 "Configure Gradle Project"는 제거되었습니다. Unity는 스크립트를 자동으로 고쳐 주지 않습니다. 기능별 수정 방법: [다이얼로그](dialog.ko.md#1130-변경-사항), [알림](notification.ko.md#1130-변경-사항), [공유](share.ko.md#1130-변경-사항), [클립보드](clipboard.ko.md#1130-변경-사항).

## iOS 요구 사항

- 최소 iOS: 18.0. Player Settings > Other Settings > Target minimum iOS Version(또는 활성 Build Profile의 같은 항목)을 18.0 이상으로 설정해 주세요. 그보다 낮으면 빌드가 가장 먼저 메시지를 표시하고 중단됩니다.
- Xcode 프로젝트: 설정할 것이 없습니다. Unity가 `ios-native-toolkit-2.0.0.xcframework`와 `ios-native-toolkit-capi-2.0.0.xcframework`를 링크하고 앱에 임베드합니다. 내보내기가 끝나면 빌드는 두 XCFramework가 링크되고 임베드되었는지 확인하고, 하나가 빠졌거나 프로젝트가 여전히 1.x XCFramework를 참조하고 있으면 메시지를 표시하고 중단됩니다. 1.13.0 이전에 내보낸 Xcode 프로젝트에 "Append"로 빌드하면 이렇게 됩니다. "Replace"로 빌드해 주세요.
- 알림: 빌드는 UnityFramework에 네이티브 파일(`NtkNotificationInstaller.mm`)을 추가하고, 이 파일이 앱이 시작될 때 알림을 받을 준비를 합니다. 제외하는 방법과 다른 알림 패키지와 함께 쓰는 방법: [알림](notification.ko.md).

## 1.14.0 변경 사항 (iOS)

1.14.0부터 iOS의 모든 기능이 native-toolkit의 C ABI 2.0.0으로 동작합니다. iOS 타입은 `JonghyunKim.NativeToolkit.Runtime.<Feature>`에서 `JonghyunKim.NativeToolkit.Runtime.iOS.<Feature>`로 옮겨졌고, 접두사가 없던 알림 페이로드 타입 5개는 iOS에서 `Ios`가 붙은 타입으로 바뀌었습니다. `IosShareJsonBuilder`와 `IosClipboardJsonBuilder`, `IosDialogManager` 안의 사용되지 않는 델리게이트 타입 6개, 1.x 네이티브 라이브러리, iOS의 "Configure Xcode Project"는 제거되었습니다. Unity는 스크립트를 자동으로 고쳐 주지 않습니다. 기능별 수정 방법: [다이얼로그](dialog.ko.md#1140-변경-사항), [알림](notification.ko.md#1140-변경-사항), [공유](share.ko.md#1140-변경-사항), [클립보드](clipboard.ko.md#1140-변경-사항).

## macOS 요구 사항

- 최소 macOS: 15.0. Player Settings > Other Settings > Minimum macOS Version(또는 활성 Build Profile의 같은 항목)을 15.0 이상으로 설정해 주세요. 그보다 낮으면 빌드가 가장 먼저 메시지를 표시하고 중단됩니다.
- Create Xcode Project: 필수입니다. Build Profiles > macOS의 Create Xcode Project를 켜고 내보낸 다음, 내보낸 Xcode 프로젝트에서 Xcode로 앱을 빌드해 주세요. macOS Editor에서는 꺼져 있으면 macOS 기능을 쓰지 않는 앱이라도 빌드가 가장 먼저 메시지를 표시하고 중단됩니다. Test Runner가 macOS Player에서 테스트를 실행하기 위해 하는 빌드도, 꺼져 있으면 마찬가지로 중단됩니다(코드에서 읽은 것이며, Test Runner로는 확인하지 않았습니다). Windows Editor에서는 빌드가 중단되지 않습니다(다음 항목 참고).
- macOS Editor에서 빌드해 주세요. Create Xcode Project 확인과 내보내기 후 처리는 macOS Editor에서만 동작합니다. Windows Editor에서 macOS를 빌드하면 빌드는 중단되지 않고 앱이 만들어지지만, 그 앱에는 네이티브 라이브러리가 들어 있지 않아 macOS 기능은 모두 '사용할 수 없음' 실패가 됩니다(Windows Editor에서의 빌드는 확인하지 않았습니다).
- Xcode 프로젝트: 설정할 것이 없습니다. 내보낼 때마다 내보내기 후 처리가 `mac-native-toolkit-2.0.0.xcframework`와 `mac-native-toolkit-capi-2.0.0.xcframework`를 링크하여 앱에 임베드하고, `Main.cpp`에 알림 준비를 추가합니다(IL2CPP에서는 `GameAssembly`의 링크에 라이브러리를 넘기는 지정도 추가합니다). 1.14.0 이전에 내보낸, 1.x 라이브러리를 여전히 참조하는 프로젝트에 "Append"로 빌드하면 중단되므로 "Replace"로 빌드해 주세요.
- 알림: `Main.cpp`에 추가하는 처리는 앱이 시작될 때 알림 delegate를 설정합니다(화면에는 아무것도 표시되지 않습니다). 제외하는 방법과 다른 알림 패키지와 함께 쓰는 방법: [알림](notification.ko.md).
- 서명과 Hardened Runtime: Hardened Runtime을 켜려면 앱과 두 라이브러리를 같은 Team의 인증서로 서명해 주세요. 이때 `com.apple.security.cs.disable-library-validation`은 필요 없습니다. ad-hoc 서명인 채로 Hardened Runtime을 켜면 `disable-library-validation`이 없을 때 라이브러리를 불러오지 못하고 앱이 시작 직후 종료됩니다. Mono 빌드에는 `com.apple.security.cs.allow-jit`가 필요합니다(IL2CPP에는 필요 없습니다).
- App Sandbox: 파일 열기·저장 패널([다이얼로그](dialog.ko.md))을 쓰려면 `com.apple.security.files.user-selected.read-write`(Xcode의 Signing & Capabilities > App Sandbox > User Selected File)를 추가해 주세요.
- 아키텍처: 두 라이브러리는 Apple silicon과 Intel을 모두 포함합니다. 앱의 아키텍처는 Build Profile의 Architecture를 따릅니다(패키지는 바꾸지 않습니다). Intel Mac에서 실행하려면 Architecture를 Intel 64-bit나 Intel 64-bit + Apple silicon으로 설정해 주세요. 샘플의 macOS Profile은 Apple silicon 전용입니다. Intel 64-bit 앱은 macOS 15·26 VM의 Rosetta에서 모든 기능을 확인했습니다.
- Unity: 6000.0 이상. 6000.4.2f1에서 모든 기능을, 6000.0.44f1에서 설치·빌드·실행을 확인했습니다.

## 1.15.0 변경 사항 (macOS)

1.15.0부터 macOS의 모든 기능이 native-toolkit의 C ABI 2.0.0으로 동작합니다. macOS 타입은 `JonghyunKim.NativeToolkit.Runtime.<Feature>`에서 `JonghyunKim.NativeToolkit.Runtime.macOS.<Feature>`로 옮겨졌습니다. 접두사가 없던 macOS 타입(`DialogButton`, `DialogOptions`, `IconConfiguration`과 알림 페이로드 타입 4개)은 함께 `Mac`이 붙은 이름이 되었습니다. 이전 네임스페이스(`Runtime.Dialog`, `Runtime.Notification`, `Runtime.Share`, `Runtime.Clipboard`)는 제거되었으므로, Mac 타입을 쓰지 않는 코드에 남은 이전 `using` 줄도 지워 주세요. `DialogButtonsWrapper`, `LocationTriggerPayload`, `MacShareJsonBuilder`, `MacClipboardJsonBuilder`, 1.x 네이티브 라이브러리(`UnityMacPlugin.framework`), macOS의 "Configure Xcode Project"는 제거되었습니다. macOS 빌드에는 Create Xcode Project와 macOS 15.0 이상이 필요합니다([macOS 요구 사항](#macos-요구-사항)). Unity는 스크립트를 자동으로 고쳐 주지 않습니다. 기능별 수정 방법: [다이얼로그](dialog.ko.md#1150-변경-사항), [알림](notification.ko.md#1150-변경-사항), [공유](share.ko.md#1150-변경-사항), [클립보드](clipboard.ko.md#1150-변경-사항).

# 기능

## Android

- 다이얼로그 기능
  - 기본 다이얼로그
  - 확인 다이얼로그
  - 단일 선택 다이얼로그
  - 다중 선택 다이얼로그
  - 입력 다이얼로그
  - 로그인 다이얼로그

- 알림 기능
  - 즉시 알림
  - 예약 알림
  - 진행률 포그라운드 서비스
  - 알림 작업
  - 전체 화면 알림
  - 사용자 정의 보기 알림

- 공유 기능
  - 텍스트 / URL 공유
  - 이미지 / 다중 이미지 공유
  - 파일 / 다중 파일 공유
  - 커스텀 Chooser 액션 (API 34+)
  - 리치 프리뷰
  - 다이렉트 공유 타겟 등록
  - 콜백 포함 공유
  - 대기 중 콜백 취소

- 클립보드 기능
  - 일반 텍스트 / HTML 텍스트 / URI / 다중 텍스트 복사
  - 민감한 콘텐츠 미리보기 억제 (Android 13+)
  - 클립보드 읽기 / 클립 존재 여부 확인 / 본문에 접근하지 않는 메타데이터 조회
  - 클립보드 변경 관찰
  - 게임 활용 사례: 초대 코드, 코드 붙여넣기, 스크린샷 복사

## iOS

- 다이얼로그 기능
  - 기본 다이얼로그
  - 확인 다이얼로그
  - 파괴적 다이얼로그
  - 액션 시트
  - 입력 다이얼로그
  - 로그인 다이얼로그
- 알림 기능
  - 알림 권한 요청 / 권한 상태 확인 / 알림 설정 화면 이동
  - 즉시 알림 (첨부 파일 알림 샘플 포함)
  - 예약 알림 (시간 간격 / 캘린더 / 위치 기반)
  - 알림 업데이트 / 취소 / 전달 완료 알림 삭제 / 상태 조회
  - 배지 개수 설정
  - 카테고리 등록 / 액션 / 텍스트 입력 액션
- 공유 기능
  - 텍스트 / URL / 프리뷰 포함 URL 공유
  - 이미지 / 다중 이미지 공유
  - 파일 / 다중 파일 공유
  - 텍스트와 URL 동시 공유
  - 제목 포함 공유
  - 공유 시트에서 특정 액티비티 제외
- 클립보드 기능
  - 일반 텍스트 / HTML 텍스트 / URL / 이미지 파일 / 이미지 데이터 / 색상 / 커스텀 데이터 복사
  - 다중 텍스트·다중 표현 아이템 복사
  - 복사 옵션: 로컬 전용 및 만료
  - 내용을 교체하지 않는 아이템 추가
  - 아이템 읽기, 타입 지정 원시 데이터 읽기, 내용을 읽지 않는 스냅샷
  - 텍스트 / URL / 이미지 / 파일로 아이템 로드 및 실행 중 로드 취소
  - 페이스트보드 텍스트의 데이터 패턴 감지와 값 감지
  - 이름 있는 / 고유 페이스트보드 생성·사용·삭제
  - 클립보드 변경 관찰과 포그라운드 복귀 시 변경 확인

## Windows

- 다이얼로그 기능
  - 기본 다이얼로그
  - 파일 선택 다이얼로그
  - 다중 파일 선택 다이얼로그
  - 폴더 선택 다이얼로그
  - 다중 폴더 선택 다이얼로그
  - 파일 저장 다이얼로그

- 알림 기능
  - 즉시 알림
  - 예약 알림
  - 예약 알림 취소
  - 진행률 바 알림 표시 및 업데이트
  - 태그 지정 또는 전체 알림 삭제
  - 알림 권한 설정 쿼리
  - 시스템 알림 설정 열기
  - 알림 활성화 이벤트 수신 (콜드 스타트 포함)

- 클립보드 기능
  - 일반 텍스트 / HTML / 파일 / 이미지 / 커스텀 포맷 복사
  - 여러 포맷을 한 번에 복사
  - 클립보드 기록·클라우드 클립보드에서 제외 (개별 또는 둘 다)
  - 일반 텍스트 / HTML / 파일 / 이미지 / 커스텀 포맷 붙여넣기
  - 사용 가능한 포맷, 우선 포맷, 특정 포맷의 존재 여부 확인
  - 지연 렌더링 (포맷별 공급자를 넘기고 요청 시 바이트 생성)
  - 클립보드 기록 읽기·복원·삭제·고정되지 않은 항목 비우기·요청 취소
  - 클립보드 및 기록 변경 이벤트

## macOS

- 다이얼로그 기능
  - 기본 다이얼로그
  - 파일 선택 다이얼로그
  - 다중 파일 선택 다이얼로그
  - 폴더 선택 다이얼로그
  - 다중 폴더 선택 다이얼로그
  - 파일 저장 다이얼로그

- 알림 기능
  - 알림 권한 요청 / 권한 상태 확인 / 시스템 알림 설정 열기
  - 즉시 알림
  - 예약 알림 (시간 간격 / 캘린더)
  - 알림 업데이트 / 취소 / 전달된 알림 삭제
  - 예약된 알림 및 전달된 알림 목록 조회
  - 배지 카운트 관리
  - 카테고리 등록 / 액션 / 텍스트 입력 액션

- 공유 기능
  - 텍스트 / URL 공유
  - 이미지 / 다중 이미지 공유
  - 파일 / 다중 파일 공유
  - 텍스트와 URL 동시 공유
  - 서비스 제외 공유
  - 지정 서비스 경유 공유 (Mail 등)

- 클립보드 기능
  - 일반 텍스트 / HTML / URL / 사용자 정의 데이터 복사
  - 여러 항목과 여러 표현 복사
  - 소유권을 사용한 추가
  - 클립보드 읽기, 타입 지정 읽기, 페이로드를 읽지 않는 스냅샷
  - 패턴 / 값 / 메타데이터 감지 (macOS 15.4 이상)
  - 이름 있는 페이스트보드와 고유 페이스트보드
  - 클립보드 변경 감시와 전면 복귀 시 변경 확인
  - Universal Clipboard로 나가지 않는 로컬 전용 복사

# 시작하기

## 설치

- Unity 6을 실행합니다.
- Window -> Package Manager를 선택합니다.
- "install from Git URL..."을 선택합니다.
- Native Toolkit 패키지의 Git URL을 입력합니다.
  - https://github.com/kimjh4941/unity-native-plugin.git?path=/Packages/com.jonghyunkim.nativetoolkit#1.15.0
- "install"을 클릭합니다.
- 요구 사항:
  - Unity 6 이상 (Android: 6000.0.61f1, 6000.3.1f1, 6000.4.1f1 이상)
  - 의존 패키지: Localization, Addressables, Input System

## 샘플

- Unity 6을 실행합니다.
- Window -> Package Manager를 선택합니다.
- Unity Package Manager -> Native Toolkit -> Samples -> Import를 선택합니다.
- Tools -> Native Toolkit -> Sample을 선택합니다.
  <p align="center">
    <img src="images/editor/NativeToolkitSample.png" alt="NativeToolkitSample" width="720" />
  </p>

- Android 샘플
  - Game 뷰에 샘플 화면이 표시됩니다.
  - Build Profiles에서 "Android Profile" -> Export를 실행합니다.
  - Android Studio에서 샘플 앱을 설치합니다.
    - <a href="https://developer.android.com/studio" target="_blank" rel="noopener noreferrer">참고</a>

- iOS 샘플
  - Game 뷰에 샘플 화면이 표시됩니다.
  - Build Profiles에서 "iOS Profile" -> Build를 실행합니다. 빌드된 Xcode 프로젝트에는 NativeToolkit 라이브러리가 이미 링크되고 임베드되어 있습니다.
  - Xcode에서 샘플 앱을 설치합니다.
    - <a href="https://developer.apple.com/xcode" target="_blank" rel="noopener noreferrer">참고</a>

- Windows 샘플
  - Game 뷰에 샘플 화면이 표시됩니다.
  - Build Profiles에서 "Windows Profile" -> Build를 실행합니다.
  - 빌드 출력 폴더의 "Unity NativeToolkit.exe"를 실행합니다.

- macOS 샘플
  - Game 뷰에 샘플 화면이 표시됩니다.
  - Build Profiles에서 "macOS Profile" -> Build를 실행합니다(Create Xcode Project가 켜져 있습니다). 빌드된 Xcode 프로젝트에는 NativeToolkit 라이브러리가 이미 링크되고 임베드되어 있습니다.
  - Xcode에서 샘플 앱을 빌드하고 실행합니다.
    - <a href="https://developer.apple.com/xcode" target="_blank" rel="noopener noreferrer">참고</a>

# API 사용법

- [다이얼로그](dialog.ko.md)
- [알림](notification.ko.md)
- [공유](share.ko.md)
- [클립보드](clipboard.ko.md)
