# テスト戦略

このファイルはテストの**層モデルとツール選定**を定義する。
「修正後に既存テストを確認する」といった TDD の規律は `./common.md` を参照すること。

---

## 1. テスト層モデル

Unity プラグインは「Unity 内部の挙動」と「OS 側の実際の状態」の 2 つを検証する必要があり、
両者は必要な実行環境もツールも異なる。次の 4 層に分けて考える。

| 層 | 検証対象 | 実行環境 | デバイス要否 | 前例 |
|---|---|---|---|---|
| **1. EditMode** | ネイティブ非依存の純粋ロジック | Unity Editor | 不要 | あり（多数） |
| **2a. PlayMode（Editor 内）** | プレイヤーループが必要な経路、非実機フォールバック | Unity Editor | 不要 | あり（iOS / mac Share） |
| **2b. PlayMode（Player 上）** | UI → Manager → ネイティブ → callback の全経路 | 実機 / エミュレータ | **必要** | Windows Clipboard（7 節） |
| **3. OS 境界** | クリップボード実内容、共有シート、ネイティブダイアログ | 実機 + 外部ハーネス | **必要** | Windows のクリップボードの読み取り（7 節） |

### 層 0: Player ビルド（コンパイルゲート）

**層 1 と層 2a は、どちらも `UNITY_EDITOR` が定義された状態でしか走らない。**
したがって次のコードは、どちらの層でも**一度もコンパイルされない**。

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    // P/Invoke 宣言、MonoPInvokeCallback の実体、アパートメント判定、
    // ネイティブ呼び出しの本体
#endif
```

つまり **層 1・層 2a がすべて緑でも、出荷される構成がコンパイルできない状態はあり得る。**
実際に起きた: メソッド改名で内側ガードの `nameof` が取り残され、
3 ラウンドのレビューが「コンパイルエラー 0」と報告し続けたまま、
Windows Player は `CS0103` で失敗していた（2026-09-07、Windows Clipboard）。

**Player ビルドは層 2b とは別物である。** 層 2b は実機で「動くか」を見る。
層 0 は実機なしで「コンパイルできるか」だけを見る。デバイスも署名もいらず、
1 コマンドで済み、それでいて内側ガードのコードを唯一検査する手段である。

| 層 | `UNITY_EDITOR` | 内側ガードを検査するか | デバイス |
|---|---|---|---|
| 1. EditMode | 定義される | **しない** | 不要 |
| 2a. PlayMode（Editor 内） | 定義される | **しない** | 不要 |
| **0. Player ビルド** | 定義されない | **する（コンパイルのみ）** | **不要** |
| 2b. PlayMode（Player 上） | 定義されない | する（実行まで） | 必要 |

**ネイティブ境界を持つコードを変更したら、テストと同時に Player ビルドを通すこと。**
Windows は次で 3 ゲートをまとめて実行できる。

```bash
scripts/verify_unity_windows.sh
```

Android は `scripts/verify_unity_android.sh`、iOS は次の 3 本（2026-11-22 時点。7 節）。macOS は下の 2 つ（2026-12-06 時点。7 節）。

```bash
scripts/verify_unity_ios.sh            # EditMode、Editor の PlayMode、iOS の Player のテスト（UI の手伝い役つき）
scripts/test_ios_ui.sh                 # XCUITest のハーネスの UI テスト（システムの画面）
scripts/verify_unity_ios_git_url.sh    # git の URL で入れた利用者の形（I-17）
```

```bash
scripts/verify_unity_mac.sh --where vm|vm26 [--backend il2cpp] [--arch x86_64] [--build-only]
                                       # 書き出し・署名・.app の照らし（層 0）と、VM の Player のテスト（UI の手伝い役つき）
artifact/topics/macos-c-abi-2/probe-mu14/mu14.sh <Unity の版> <commit>
                                       # git の URL で入れた利用者の形。起動は verify_unity_mac.sh --launch-app で VM の中
```

macOS の EditMode・PlayMode は、この 2 つに入っていない。`Test macOS Profile` で Unity の `-runTests` を直接流す（`-activeBuildProfile "Assets/Settings/Build Profiles/Test macOS Profile.asset"`）。

### 層 2b と層 3 のコスト関係

**デバイス調達・接続・署名・配布の基盤は共有できるが、テストハーネスは別コストである。**

| 要素 | 層 2b | 層 3 | 共有可否 |
|---|---|---|---|
| 実機 / エミュレータ、接続、署名 | 要 | 要 | **共有できる** |
| テストハーネス | Unity Test Framework（Player テスト） | Appium / XCTest / PowerShell | **別実装・別保守** |

したがって**層 2b を先行導入する意味がある**。層 3 の外部ハーネスを持たなくても、
層 2b だけで JNI / P/Invoke / IL2CPP の検証価値が得られる。

導入順序は「基盤が共有されるか」ではなく、**各層が検出する障害の種類と、追加で必要になる依存**で判断する。

### 層 1: EditMode

**対象:** ネイティブ呼び出しから分離された純粋ロジック。

- JSON builder / parser、結果型の不変条件、dispatch helper（例: `InvokeInOrder`）
- UXML と Controller の name 不一致を検出する wiring test（`*SampleSceneWiringTests`）
- `InternalsVisibleTo("NativeToolkit.Runtime.Tests")` により `internal` 型も直接検証できる

**Manager 本体の扱い:** Manager の `Awake` / `Initialize` は `AndroidJavaObject` / `DllImport` に触れるため、
**Manager インスタンスを生成するテストは層 1 では書かない**。
Manager の dispatch 順序などを検証したい場合は、`internal static` の純粋関数として切り出して層 1 で検証する
（clipboard の `AndroidClipboardManager.InvokeInOrder` がこの形）。
Manager 全体の初期化・イベント購読を通す検証は層 2a 以降で行う。

### 層 2a: PlayMode（Editor 内）

`UnityMainThreadDispatcher` は実際のプレイヤーループ（`Update`）がないとキューを flush しないため、
**EditMode では通らない経路**がある。この層はそこを埋める。

検証できるもの:

- dispatcher 経由で共通 event → per-call callback の順序が保たれること
- 非実機プラットフォームでの失敗経路（`"{operation} could not be started."` 等）
- イベントが発火しない契約（例: `StartObserving` は event を発火しない）

検証できないもの: JNI / P/Invoke の実際の解決、IL2CPP でのマーシャリング。これらは層 2b。

**実行前提:** 対象 Manager が現在の active build target でコンパイルされている必要がある（3 節参照）。

### 層 2b: PlayMode（Player 上）

サンプルシーンの UI Toolkit ボタンをテストコードから操作し、Player 上で実行する。
テストが Unity プロセス内で動くため、**外部ドライバによるオブジェクト探索が不要**になる
（外部ドライバを採らない理由は 4 節）。

この層でしか捕まえられないもの:

- JNI のメソッド解決失敗（引数 0 個呼び出し等）
- IL2CPP での `AndroidJavaProxy` / `MonoPInvokeCallback` の動作
- ネイティブ側から返る実際のエラー文言

#### 実行契約（必須）

**IL2CPP 固有の不具合を捕捉したい場合、IL2CPP で実行することを明示的に保証しなければならない。**
`-buildTarget Android` は active build target を選ぶだけで、Scripting Backend を指定しない。

| 項目 | 要求 |
|---|---|
| Scripting Backend | **IL2CPP**（Mono で実行した場合、IL2CPP 固有の保証は得られない） |
| Target architecture | 対象を明示（例: ARM64） |
| Build 種別 | Player テストのため Development Build を使う場合はその旨を記録 |
| 結果回収 | XML 結果の回収方法、異常終了・タイムアウト時の扱いを定義 |
| 端末選択 | 実機 / エミュレータの別、OS バージョン範囲 |

Mono での高速 smoke test と IL2CPP での契約テストを分ける場合は、**それぞれの保証範囲を明示する**。
「Player 上で通った」だけでは IL2CPP を検証したことにならない。

#### UI 操作の規約

UI Toolkit の `Button.clicked` は `Clickable` マニピュレータがポインタイベント列に反応して発火する。
**擬似クリック方法がテストごとにばらつくと、UI 経路を通したつもりで Controller を通していない事故が起きる。**

- 共通の UI 操作 helper を 1 つ用意し、全テストがそれを使う（各テストが独自の擬似クリックを実装しない）
- scene fixture（シーンのロード、`UIDocument` の取得、Navigator 経由の画面遷移）も共通化する
- 非同期 callback の待機は**固定フレーム待ちにしない**。結果 event の受信または timeout で待つ
- 手動確認の操作列を再生するときは、**手動確認と同じ順で押し、OS 側の状態が追いつくのを待つ**。
  結果を待つだけでは足りないことがある。Windows のクリップボード履歴は、すぐ置き換えられた内容をほとんど残さない
  （経緯と待ち時間の根拠は `artifact/topics/cross-platform-testing/README.md`）
- **前面を前提とする API は、テストが自分のウィンドウを前面に出してから呼ぶ。** Windows のテスト用 Player は裏で起動され、
  誰も触らなければ前面にならない。`Application.isFocused` は前面の判定に使えない（前面でなくても `True` になる）

具体的なイベント種別・helper の実装方針は層 2b 着手時に確定する（7 節「未定義事項」）。

### 層 3: OS 境界

Unity プロセスの外側の状態を検証する。ツールはプラットフォームごとに異なる（2 節）。

---

## 2. OS 境界層のプラットフォーム別ツール

**クロスプラットフォームの統一ツール（Appium 一本化）は採らない。**
各プラットフォームの制約に適した native backend または公式 API を選ぶ
（結果として Android / Windows では Appium を薄い wrapper として使い、iOS / macOS では OS API を直接叩く）。

| プラットフォーム | UI 操作ツール | クリップボード読み書き | 制約 |
|---|---|---|---|
| **Android** | **ダイアログ・Sharesheet・システムの画面は、ホストの補助 `scripts/android_ui_driver.py`**（adb の `uiautomator dump` と `input`。テストが logcat で依頼し、補助が `run-as` のファイルで答える。Sharesheet の命令は失敗でも閉じ、画面の構造を残さない。通知のシェード・権限のダイアログ・設定の画面の命令と、権限の付与・正確なアラームの許可の命令もある。HELLO はパッケージで検査する。設計は `artifact/topics/android-c-abi-2/designs/2026-10-12-android-ui-driver-design-v15.md`。2026-10-12）。Appium + UiAutomator2 は、クリップボードの層 3 など補助で足りないときに使う | Appium: `mobile: getClipboard` / `setClipboard` | Android 10+ のフォアグラウンド制限。既定 IME の変更を伴う（下記）。補助は実行の間、アニメーションと自動入力を切り、画面を点けたままにし、終わりに戻す |
| **iOS** | XCTest（XCUITest） | `UIPasteboard.general` に**テストプロセスから API 経由でアクセス可能** | 他アプリ由来データの読み取りは pasteboard privacy の影響を受ける（下記） |
| **macOS** | XCTest、ネイティブダイアログ操作は `osascript`（System Events） | `NSPasteboard.general` に**API 経由でアクセス可能** | macOS 15.4+ は `NSPasteboard.AccessBehavior` による許可状態に依存（下記） |
| **Windows** | Appium + `appium-windows-driver`（Microsoft の現行推奨）。UI 操作が不要ならツール不要。**アプリが出す Win32 のダイアログを操作するだけなら**、PowerShell から Win32 のメッセージを送る（コントロール ID で探し、クリックと同じ `WM_COMMAND`、入力は `WM_SETTEXT`。インストール不要。`artifact/windows/dialog/designs/2026-09-26-windows-dialog-ui-test-plan-v1.md` 2 章）。PowerShell の UI Automation（managed クライアント）は Win32 のボタンを押せなかった | PowerShell の `Get-Clipboard` / `Set-Clipboard` | 現状、特筆すべき許可制約は確認していない |

**「API を呼べること」と「無人 CI で常に無操作・無許可で読めること」は別である。**
以下の制約は、実機 / Simulator、対話セッション / CI セッションで挙動が変わりうる。

### Android: 既定 IME の変更を伴う

Android 10+ (API 29+) は、**フォーカスのあるアプリまたは既定 IME 以外**からのクリップボードアクセスを禁止する
（Android 公式ドキュメントおよび native 側 `ClipboardChangeMonitor` の KDoc、5 節で出典確認済み）。

Appium はこの制限を回避するため、`io.appium.settings/.AppiumIME` を**既定 IME に設定して**
クリップボードを取得する方式を採る（`adb shell ime set io.appium.settings/.AppiumIME`）。
したがって主な副作用は、

- **端末全体の既定キーボードが変更される**
- IME 状態の復元が必要で、復元漏れは後続テストや端末状態に波及する

運用契約:

- `finally` 相当で**必ず元の IME を復元する**
- **復元失敗はテスト失敗として扱う**（握り潰さない）
- 採用する Appium / UiAutomator2 driver / `io.appium.settings` のバージョンを固定する

### iOS: pasteboard privacy

自アプリが書いた pasteboard の読み取りは問題ないが、**他アプリ由来のデータを読む場合**は
システムの貼り付け許可（ユーザー操作）が介在しうる。
「他アプリでコピー → 自アプリで読む」形のテストは、無人 CI で無条件に通る前提を置かないこと。

### macOS: `NSPasteboard.AccessBehavior`（macOS 15.4+）

`NSPasteboardAccessBehavior` / `accessBehavior` は **`API_AVAILABLE(macos(15.4))`** であり、
プログラムからの general pasteboard アクセスに ask / allow / deny の許可状態が適用される。

Xcode 26.3 付属の `MacOSX26.2.sdk` にある `NSPasteboard.h` で availability を確認済み
（5 節参照）。

`common.md` の Minimum Versions は macOS 15 以降だが、15.0〜15.3 ではこの API を利用できない。

- テストコードから `accessBehavior` を参照する場合は **availability check を必須**とする
- OS バージョン別の許可ダイアログ処理、初期状態、cleanup をテスト前提として定義する
- macOS 15.0〜15.3 と 15.4 以降の実挙動は対象 OS で実測して確定させる（7 節「未定義事項」）

### Android では層 3 を狭くできる

アプリ自身がフォアグラウンドにいる限り、テストから `Read()` を呼んでクリップボードを読める。
`CopyPlainText` の結果検証に `Read()` を使えば Appium 不要で層 2b 内に閉じる
（`Read()` 自体のテストには使えないが、copy 系の検証には有効）。

Appium が本当に必要なのは、他アプリ起点の操作、貼り付け先での実際の見え方、機微フラグのプレビュー抑制確認に限られる。

---

## 3. Manager ごとのコンパイルガード差異

**判定基準は「Editor に型が存在するか」ではなく「現在の active build target で型がコンパイルされるか」。**

Manager のプラットフォームガードは統一されておらず、`|| UNITY_EDITOR` を持つものと持たないものが混在する。

### A. `|| UNITY_EDITOR` あり（どの build target でもコンパイルされる）

| Manager | ガード |
|---|---|
| `IosShareManager` | `#if UNITY_IOS \|\| UNITY_EDITOR`（C ABI 2.0.0 に移した後もこの形。Editor では、payload が null か `items` が null・空なら `No shareable items were provided.`、それ以外は要素が null や未知の `type` でも、次の `Update` に `iOS share is only available on an iOS device.`。1.x と同じ。`IosShareManagerEditorTests` はネイティブの呼び出しを偽にして、拒み・例外・完了・破棄の後の扱いを確かめる。2026-11-15） |
| `IosClipboardManager` | `#if UNITY_IOS \|\| UNITY_EDITOR`（C ABI 2.0.0 に移した後もこの形。Editor では、引数の検査に通った呼び出しが次の `Update` に `CLIPBOARD_BRIDGE_UNAVAILABLE`。1.x と同じ。`IosClipboardManagerIntegrationTests` は `BridgeAvailableOverrideForTests` で呼び出しを待たせ、`RejectAtEntryForTests`・`Complete*ForTests` で、呼び出しの中で決まった結果を後のフレームに配ること・監視の状態・U+0000 の検査を確かめる。2026-11-15） |
| `MacShareManager` | `#if UNITY_STANDALONE_OSX \|\| UNITY_EDITOR` |
| `WindowsNotificationManager` | `#if UNITY_STANDALONE_WIN \|\| UNITY_EDITOR` |
| `WindowsDialogManager` | `#if UNITY_STANDALONE_WIN \|\| UNITY_EDITOR`（C ABI 2.0.0 への移行で B 群から移った。Editor では全呼び出しが `PlatformUnavailable`） |
| `AndroidDialogManager` | `#if UNITY_ANDROID \|\| UNITY_EDITOR`（C ABI 2.0.0 への移行で B 群から移った。2026-10-11。Editor では検査に通った呼び出しが `LogWarning` だけでイベントを出さない。1.x と同じ） |
| `AndroidShareManager` | `#if UNITY_ANDROID \|\| UNITY_EDITOR`（C ABI 2.0.0 への移行で B 群から移った。2026-10-12。Editor では null の引数（`ArgumentNullException`）を除き、どの呼び出しも入力によらず、呼び出しの後に `<op> could not be started.` を返す。1.x と同じ） |
| `AndroidClipboardManager` | `#if UNITY_ANDROID \|\| UNITY_EDITOR`（C ABI 2.0.0 への移行で B 群から移った。2026-10-12。Editor では null の引数を除き、非同期の 6 つが呼び出しの後に `<op> could not be started.`、`Read` / `GetDescription` が `CLIPBOARD_BRIDGE_UNAVAILABLE`、`HasClip` が `false`、`StartObserving` が警告だけ。1.x と同じ） |
| `AndroidNotificationManager` | `#if UNITY_ANDROID \|\| UNITY_EDITOR`（C ABI 2.0.0 への移行で B 群から移った。2026-10-12。結果の型 3 つも同じ。Editor では、操作が JSON を読む前に、呼び出しの後に `<op> could not be started.`、問い合わせが `false`、`RequestPermission` が何もしない。1.x と同じ） |

### B. `|| UNITY_EDITOR` なし（該当 build target でのみコンパイルされる）

| Manager | ガード |
|---|---|
| `IosDialogManager` / `IosNotificationManager` | `#if UNITY_IOS`（Dialog は C ABI 2.0.0 に移した後もこの形。宣言と変換の `IosDialogCApi` は `#if UNITY_IOS \|\| UNITY_EDITOR`。iOS のターゲットの Editor では、検査に通った呼び出しが呼び出しの中で `Failed to <関数名>: the native library is not available.` を 1 回返す。`IosDialogManagerEditorTests`。2026-11-15。Notification も C ABI 2.0.0 に移した後もこの形で、変換の `IosNotificationCApi`・`IosNotificationRequests`・`IosNotificationUserInfo`・`IosNotificationPendingCalls` と共通の `IosNextFrameQueue` は `#if UNITY_IOS \|\| UNITY_EDITOR`〈iOS だけの型を使わない〉。iOS のターゲットの Editor では、結果を返す呼び出しが後のフレームに `Notification is not available yet on this build.`・false・`Unknown`・`"[]"`。`IosNotificationManagerEditorTests` は完了の芯と待ち行列を照らす。2026-11-15） |
| `MacDialogManager` / `MacNotificationManager` | `#if UNITY_STANDALONE_OSX` |

**Android 固有の問題ではない。** 12 個中 4 個が B 群であり、iOS / macOS の
Dialog と Notification は build target 切り替えが必要になる（Windows の 2 つと Android の 4 つ〈Dialog、Share、Clipboard、Notification〉は A 群）。

### ルール

- **層 1 / 層 2a のテスト対象 Manager が B 群なら、対応する build target へ切り替えないとテストが存在しない扱いになる**
- CI の target 切り替え要否は、Android 固有ルールではなく**対象 Manager のガードから決定する**
- バッチ実行時は `-buildTarget <target>` を明示する
- **終了後の復元は実行環境で分ける**
  - ローカル / 永続 workspace: **元の target へ戻す**（開発 workspace に生成物・設定差分を残さないため）
  - 使い捨て CI workspace: 復元不要（破棄されるため、再 import のコストだけが増える）
- 既存 PlayMode テストが iOS / mac Share のみなのは、両者が A 群である（= 追加設定なしで Editor から到達できる）ことと整合する

---

## 4. 採用しない選択肢

### AltTester（旧 AltUnityTester）

**採用しない。ただし「技術的に不可能だから」ではない。**

不採用の理由は次の 3 点であり、いずれも AltTester の機能有無に依存しない。

1. **層 2b で要求を満たせる。** Unity プロセス内で動く PlayMode テストなら、
   外部からのオブジェクト探索そのものが不要になる。追加の SDK も外部サーバーも要らない
2. **Player への instrumentation が必要になる。** AltTester SDK をビルドに組み込む必要があり、
   本リポジトリは UPM パッケージとして配布されるため、`Runtime` アセンブリに入れると
   利用者の依存関係になる。組み込むならサンプル / テスト専用プロジェクトに限定する制約が付く
3. **外部サーバー・ライセンス・CI 依存が増える。** 現時点の要求（JNI / IL2CPP の検証）に対して
   得られるものが層 2b と重複する

**AltTester の UI Toolkit 対応について（一次資料で確認済み、5 節）:**

AltTester 2.2 は Unity の UI Toolkit 対応を追加しており、UI Toolkit 要素の探索・クリック・テキスト取得が可能である。
ただしこれは **non-GPL の AltTester Unity SDK に含まれ、Pro / Enterprise ライセンス向け**である。

したがって**「UI Toolkit を探索できない」を不採用の根拠にしてはならない**。
技術的には可能であり、不採用の理由は上記 3 点（層 2b で足りる / instrumentation / ライセンス・依存）にある。

再評価するとすれば、層 2b の UI 操作 helper（1 節）の実装コストが想定を大きく超えた場合に、
ライセンス費用と instrumentation の制約を含めて比較する。

### Appium への一本化

**採用しない。**

Appium は内部で各 OS のネイティブ機構をラップしている。
iOS / macOS / Windows ではクリップボードに OS API 経由で直接アクセスできるため、
XCTest や PowerShell の方が依存が少ない。Appium は Android を第一とし、
Windows は UI 操作が必要な場合に限って使う。

---

## 5. 外部ツール情報の鮮度管理

**外部ツールの挙動・OS の許可仕様は変化する。**
Appium の実装方式、Apple の pasteboard privacy、Windows の UI automation 推奨、AltTester の対応範囲は
いずれも実際に変化してきた領域であり、過去にこのファイルでも誤った断定が発生している。

### ルール

1. **本文へ外部仕様を追加・更新した時点で、対象バージョン・一次資料・確認日を併記する**
   （「着手時に確認する」では、正本の中に古い判断が残り続ける）
2. 層 3 着手時には、初回確認とは別に**再検証ゲート**として全項目を洗い直す
3. 記述と実挙動が食い違った場合、**実挙動を正とし、このファイルを更新する**

### 出典と検証状況

「初回確認」は本文へ記載した時点の確認、「層 3 再確認」は層 3 着手時の再検証ゲート（別管理）。

#### リポジトリ内で検証したもの

| 主張 | 記載箇所 | 検証方法 | 初回確認 | 層 3 再確認 |
|---|---|---|---|---|
| Manager のコンパイルガード A / B 群分類 | 3 節 | 全 12 Manager の `#if` を確認 | 2026-07-26 | 不要 |
| `UIElements.Button` は GameObject ではない | 4 節 | サンプルの UI 実装を確認 | 2026-07-26 | 不要 |
| 層 1 の機能別カバレッジ | 7 節 | `Tests/` 配下の実ファイルを確認 | 2026-07-26 | 都度更新 |
| Dialog の層 1 対象は Windows・Android・iOS・macOS の Bridge（macOS は 2026-12-02 の C ABI への移行から） | 7 節 | `Runtime/Dialog/` と `Runtime/Windows/Dialog/` の構成を確認 | 2026-07-26（Windows は 2026-09-27 に更新） | 都度更新 |

#### 外部一次資料で確認したもの

| 主張 | 記載箇所 | 一次資料 | 初回確認 | 層 3 再確認 |
|---|---|---|---|---|
| Android 10+ は「フォーカスのあるアプリまたは既定 IME」以外の clipboard アクセスを禁止 | 2 節 | [Android 10 privacy changes](https://developer.android.com/about/versions/10/privacy/changes)（"Unless your app is the default input method editor (IME) or is the app that currently has focus, your app cannot access clipboard data on Android 10 or higher."） | 2026-07-26 | 要 |
| Appium は `io.appium.settings/.AppiumIME` を既定 IME に設定して clipboard を取得する | 2 節 | [`io.appium.settings` 7.1.11](https://www.npmjs.com/package/io.appium.settings) の公式 README（Android Q 以降は requester を既定 IME に設定し、`adb shell ime set io.appium.settings/.AppiumIME` を実行） | 2026-07-26 | 要 |
| iOS 16+ は、他アプリが書いた pasteboard item の値へユーザー意図なしでアクセスすると modal prompt を表示する | 2 節 | [Apple `UIPasteboard`](https://developer.apple.com/documentation/uikit/uipasteboard) / [WWDC22: What's new in privacy](https://developer.apple.com/videos/play/wwdc2022/10096/) | 2026-07-26 | 要 |
| `NSPasteboardAccessBehavior` / `accessBehavior` は macOS 15.4+ | 2 節 | Xcode 26.3 / `MacOSX26.2.sdk` の `AppKit.framework/Headers/NSPasteboard.h`（`API_AVAILABLE(macos(15.4))`） / [Apple `NSPasteboard.AccessBehavior`](https://developer.apple.com/documentation/appkit/nspasteboard/accessbehavior-swift.enum) | 2026-07-26 | 要 |
| WinAppDriver は非 active development、`appium-windows-driver` が後継 | 2 節 | [Microsoft Learn: Test apps built with the Windows App SDK](https://learn.microsoft.com/en-us/windows/apps/develop/testing/)（"WinAppDriver ... is no longer under active development. The recommended successor is Appium with the Windows Application Driver plugin (appium-windows-driver)."、ページ更新日 2026-07-22） | 2026-07-26 | 要 |
| AltTester 2.2 が Unity の UI Toolkit 対応を追加、Pro / Enterprise 向けの非 GPL SDK | 4 節 | [AltTester 2.2 release](https://alttester.com/alttester-2-2-release-ui-toolkit-support-for-unreal-engine/)（"The UI Toolkit support is part of the new non-GPL AltTester Unity SDK – that is available for AltTester Pro and AltTester Enterprise."） | 2026-07-26 | 要 |

Apple の API 契約は初回確認済みだが、許可 UI、無人 CI、Simulator / 実機での差は未実測である。
これらは層 3 着手時に再確認し、実挙動を確定する。

---

## 6. 機微情報の取り扱い

clipboard / notification など、**本文が機微情報になりうる機能をテストする場合**、
実装側のログ秘匿（`common.md` / 各機能の設計に準拠）だけでは不十分である。

CI 成果物にも残さないこと。

### テストの分類とログ規約

| 分類 | 扱う値 | ログ規約 |
|---|---|---|
| **サンプル値のみを扱うテスト** | テストが自分で書き込んだ既知の値（例: `NTK-7F3A-92QX`） | 通常のアサーションでよい。値がログに出ても実害がない |
| **実データを扱いうるテスト** | 他アプリ由来のクリップボード内容など（主に層 3） | 下記の redaction 規約に従う |

### 実データを扱うテストの規約

**NUnit の等値アサーション（`Assert.AreEqual` 等）は失敗時に expected / actual を自動出力する。**
「本文を出さない」という禁止だけでは不十分で、比較方法自体を変える必要がある。

- **最優先ルール: 実データをテストへ持ち込まない。** サンプル値で代替できないか先に検討する
- **実値を直接比較しない。** 次のいずれかで検証する（上ほど安全）
  - 長さ（`Assert.AreEqual(expectedLength, actual.Length)`）
  - 型 / 形式（正規表現マッチの**真偽のみ**をアサートし、値もパターンも出力しない）
  - redacted matcher（失敗メッセージに値を含めないカスタム制約）
  - digest 比較（**下記の条件付き**）
- **digest を使う場合の条件:**
  - **digest 自体もログへ出力しない。** OTP・招待コードなど**低エントロピー値の digest は総当たりで元値を復元できる**ため、
    「digest ならログに出してよい」は成立しない
  - 低エントロピー値には**ランダム salt 付き MAC**、または長さ・形式・一致の真偽だけを返す比較を優先する
- 失敗時スクリーンショットを取得する場合、機微値を表示した状態のものを成果物として保存しない
- 実装側のログ秘匿（`common.md` / 各機能の設計）に加えて、**CI 成果物側でも同じ基準を適用する**

---

## 7. 適用状況（2026-09-29 時点。iOS は 2026-11-22、macOS は 2026-12-06 に追記）

**この節は現状のロードマップであり、上記の層モデル・ツール選定（1〜6 節）とは性質が異なる。**
実装が進んだら更新すること。

| 層 | 状況 |
|---|---|
| **0. Player ビルド** | **Windows と Android と iOS**（`scripts/verify_unity_windows.sh`、`scripts/verify_unity_android.sh`、`scripts/verify_unity_ios.sh`。Android と iOS は PlayMode のテスト用 Player のビルドが層 0 を兼ねる。iOS は `--as-package-user` で Test iOS Profile〈ビルドの段なし〉、`--skip-install` で通知の delegate を入れない define の付いたプロファイルでも組む。git の URL で入れた利用者の形は `scripts/verify_unity_ios_git_url.sh`〈組み立て、iOS の書き出し、Release のアーカイブの署名し直し、Android のビルド、Player Settings の define〉）。**macOS**（2026-12-06）: `scripts/verify_unity_mac.sh` が書き出し・xcodebuild・署名の後に .app を照らす（層 0。2 つの framework とその symlink、`Main.cpp` の install、entitlements、アーキテクチャ。`--build-only` はここで止まる）。Mono・IL2CPP、arm64・x86_64、Hardened Runtime、通知の install を外す define の付いたプロファイルでも組む。git の URL で入れた利用者の形は `artifact/topics/macos-c-abi-2/probe-mu14/mu14.sh` |
| 1. EditMode | **部分的**（下表参照） |
| 2a. PlayMode（Editor 内） | **部分的**。Clipboard（Android / iOS / macOS / Windows。Windows は `WindowsClipboardManagerIntegrationTests` 66 本）、Share（iOS / macOS）、Dialog（Windows。`WindowsDialogManagerEditorTests` 23 本。引数の拒否、Editor で `-5`、イベント 1 回の契約。Android。`AndroidDialogManagerEditorTests` 16 本。ネイティブを呼ぶ前の検査、Editor では警告だけでイベントなし、購読者の例外、`AndroidNativeCallbackQueue` を通した配送〈`Post` の中では出さない、無効・壊れた Manager、取り出し口が壊された・無効にされた・GameObject ごと非アクティブにされたときの `LogError` と作り直し、別のスレッドからの `EnsureCreated`〉。2026-10-11）、Share（iOS。`IosShareManagerEditorTests`。ネイティブの呼び出しを偽にして、拒み・例外・完了〈呼び出しが戻る前のものも〉・本当の破棄の後の扱い。2026-11-15）、Clipboard（iOS。`IosClipboardManagerIntegrationTests` に C ABI 2.0.0 の 23 本: 呼び出しの中で決まった結果を呼び出しのフレームでは配らず、その間は BUSY、受け手の中から呼び直しても同じフレームでは配らない、ネイティブの結果が後ろに並ぶ、先にディスパッチャーに積まれた変化が先に出る、Manager を無効にしても配られる、拒まれた start の受け手に後から変化が届かない〈ほかの登録には届いた時の登録に届く〉、破棄で呼び出しの中で決まった結果は捨ててネイティブの結果は届く〈リセットをまたぐと捨てる〉、ネイティブの呼び出しの例外〈`NativeCallThrowsForTests`〉、ディスパッチャーが壊れたとき、監視の状態〈start の成功の前と stop の結果の後の変化は出ない、BUSY の stop と入口で拒まれた start は状態を変えない〉、U+0000〈名前と画像の道〉、範囲外の模様。2026-11-15）、Notification（iOS。`IosNotificationManagerEditorTests`。後のフレームに出す待ち行列〈受け手の中から呼び直しても同じフレームでは配らない、ネイティブの結果が待ちの後ろに並ぶ、主スレッドの外から積んだもの、ディスパッチャーが壊れた後〉、完了の芯〈Manager を壊しても待っている呼び出しの受け手が呼ばれる、権限と状態の写し方、イベントと Manager がいないとき〉。2026-11-15）、Dialog（iOS。`IosDialogManagerEditorTests`。iOS のターゲットの Editor で、検査に通った呼び出しが呼び出しの中で 1 回失敗すること、選択肢の null、購読者の例外〈呼び出しの中と dispatcher の経路〉。2026-11-15）、Notification（Windows。`WindowsNotificationManagerEditorTests` 5 本。Editor ではどのメソッドも何も報告しない）、Share（Android。`AndroidShareManagerEditorTests` 20 本。Editor の失敗が呼び出しの後に出ること、per-call の枠を取り出す時点、完了・`release`・選択・Chooser Action の受け口、`user_data` の表、生きている Manager への配送、2 つ目の Manager。2026-10-12）、Clipboard（Android。`AndroidClipboardManagerEditorTests` 30 本。Editor の結果、呼び出しごとの per-call、null の引数、生きている Manager への配送、監視の印と世代と変更の受け口、開始の受け付け・拒否・例外と別のスレッドの停止、リスナーを 1 回だけ登録することとやり直し、破棄で監視を止める条件、読み取りのハンドルを 1 回だけ解放すること。継ぎ目で登録・開始・停止を差し替える。2026-10-12）、Notification（Android。`AndroidNotificationManagerEditorTests` 24 本。Editor の全メソッドの結果、JSON を読む前の判定、生きている Manager への配送と作り直し、操作のイベント・shown・設定の完了の受け口、`ScheduleWithFallback` の呼び直し、2 種類のリスナーを種類ごとに 1 回だけ登録することとやり直し、イベントのハンドルを 1 回だけ解放すること。2026-10-12） |
| 2b. PlayMode（Player 上） | **Android**（2026-10-11）: `scripts/verify_unity_android.sh` が実機（Pixel 6a、IL2CPP）で流す。C ABI の共通部 2 本（`AndroidNativeToolkitCApiPlayerTests`）、Clipboard 40 本（`AndroidClipboardManagerIntegrationTests`。補助を使わない。設計 `artifact/android/clipboard/designs/2026-10-12-android-clipboard-design-v4.md` の 7.3 の AC-01〜AC-34。1.x と C ABI で違う所は継ぎ目の有無で期待を分ける。C ABI の版だけの 3 本〈ほかの利用者の監視、`extern` の署名、ネイティブの監視が止まること〉は `UNITY_ANDROID && !UNITY_EDITOR` の中。2026-10-12）、Dialog 36 本（`AndroidDialogPlayerTests`。ホストの補助でダイアログを押す。後片付けで、要求とイベントの数、イベントが UnityMain で出たことを照らす。UI テスト計画 `artifact/android/dialog/designs/2026-10-11-android-dialog-ui-test-plan-v2.md`）、Notification 43 本（`AndroidNotificationPlayerTests`。新しいインストールの状態を使う 7 本はメソッドの `[Order]` で先に流す。シェードで通知を探して押し・払い、権限のダイアログを押し、設定の画面を閉じる。「出ない」は後に出したアンカーの通知が現れてから見る。UI テスト計画 `artifact/android/notification/designs/2026-10-12-android-notification-ui-test-plan-v5.md`）と保持のテスト 1 本（`AndroidNotificationRetentionTests`。Manager を作る前のタップが後で届くこと。Manager を作っていないプロセスが要るので、スクリプトがカテゴリ `AndroidNotificationRetention` だけの実機の実行で流し、ほかの実行から外す。2026-10-12）、Share 45 本（`AndroidSharePlayerTests` 29 本はホストの補助で Sharesheet を押し・読み・閉じる。`AndroidShareManagerPlayerTests` 16 本は補助を使わない。後片付けで `Op` / `Selected` / `Action` の数、イベントが UnityMain で出たこと、完了待ちの呼び出しが 0 に戻ることを照らす。UI テスト計画 `artifact/android/share/designs/2026-10-11-android-share-ui-test-plan-v6.md`。2026-10-12）。Sharesheet はアプリを名前だけで並べるので、スクリプトは実機のテストの前に、同じ名前のサンプルアプリ（Android™ Profile の `applicationIdentifier`）を確認なしでアンインストールし、終わりにテスト用の Player もアンインストールする（後から手動の確認でサンプルアプリを入れたとき、同じ名前のアプリが並ばないように）。Notification のテストが新しいインストールの状態を使うので、実機の実行の前ごとにもテスト用の Player をアンインストールする。パッケージの利用者の条件（Test Android™ Profile）でも流せる（`--as-package-user`。サンプル画面のテスト〈カテゴリ `AndroidSampleScreen`〉だけが Ignore になり、ほかの `AndroidUiDriver` のテストの skip は落とす）。**Windows、95 本**（既定の実行は 54 本）。`Tests/PlayMode/WindowsClipboardPlayerTests.cs`（往復 1 本、Clipboard の手動確認ブロック D〈異常系〉8 本、9 章〈履歴の Await〉6 本、S-7〈別スレッドからの呼び出し〉1 本、C ABI 2.0.0 への移行を確かめる 11 本〈1.x で記録した 10 本: 不正な base64、空白を含む base64、空のバイト列、DIB と base64 の誤りの順、セッションが無いときの `CanShutdownNow`、要求を待たせた `TryShutdown`、終了後の作り直し。と `extern` の結び付け〉）、サンプル画面を操作する `WindowsClipboardSampleScreenPlayerTests.cs`（S-1、S-5 / S-6 の 2 本）、手動確認と同じ順で全ボタンを押す `WindowsClipboardSampleRunPlayerTests.cs`（S-2 のブロック A / B / C〈2 本〉/ D の 5 本）、予約したまま Quit する `WindowsClipboardSampleQuitPlayerTests.cs`（M-19。Player を終了させるので単独の実行で走らせ、スクリプトが終了後に判定する）、Dialog のサンプルを外からダイアログを閉じて操作する `WindowsDialogSamplePlayerTests.cs`（D-01〜D-14 の 14 本と、Manager を直接呼ぶ 12 本〈フィルタの読み方、`def_ext`、J-1 / J-2 / J-4 でダイアログが出ないこと、非 ASCII の往復と題名・本文、版の確認〉。計画書 `artifact/windows/dialog/designs/2026-09-26-windows-dialog-ui-test-plan-v2.md`）、Notification のサンプルを操作して通知センターで確かめる `WindowsNotificationSamplePlayerTests.cs`（W-01〜W-11 の 11 本〈W-04 / W-11 のボタンのクリックは C ABI 2.0.0 で通るようになった〉と、Manager を直接呼ぶ 22 本〈全キーの fixture 4 本、エラーコード、非パッケージで 8 の 3 API、per-call の例外、移行後だけの 7 / 3、`extern` の結び付け〉）、Manager を破棄して作り直す `WindowsNotificationRecreatePlayerTests.cs`（1 本。失敗すると Manager が未初期化で残るので、カテゴリ `RecreatesTheNotificationManager` で本体から除き、スクリプトが別の Player の実行で流す）。計画書 `artifact/windows/notification/designs/2026-09-27-windows-notification-ui-test-plan-v2.md`。9 章の Clear Unpinned、全ボタンの 5 本、Notification の 34 本は `Destructive` カテゴリで、`--include-destructive` のときだけ走る。`scripts/verify_unity_windows.sh` がテスト用 Player で実行する。**`--il2cpp` を付けると、同じ Player テスト（本体と作り直し）と S-2 の照合を IL2CPP の Player で流す**（M-19 と層 3 は Mono だけ）。IL2CPP の Player は `System.Diagnostics.Process` の `Start` / `MainModule` に対応しないので、テストが PowerShell を起動するときや Player の exe を調べるときは `Tests/PlayMode/WindowsTestProcess.cs`（kernel32 を直接呼ぶ）を使う。2026-09-29 に Mono と IL2CPP の両方で本体 93 / 93、作り直し 1 / 1（`artifact/windows/clipboard/results/2026-09-29-windows-clipboard-implementation-feature-result-v7.md` 5 章）。**iOS**（2026-11-15〜22）: `scripts/verify_unity_ios.sh` がシミュレーター（既定は iPhone 16 / iOS 18.3。`SIM_RUNTIME="iOS 26.2"` で iOS 26）と実機（承認つき。`--device --dry-run` → `--device --approved <ID>`）で流す。Player のテスト（カテゴリ `IosPlayer`）と、新しいインストールの Notification のサンプルの回（`IosNotificationSample`）。サンプルの画面のテスト（`IosSampleScreen`。ボタンを C# から押し、システムの画面は XCUITest の UI の手伝い役〈`Tools~/IosUiTests/NtkUiTests/DriverUITests.swift`、127.0.0.1〉が押す）と配置のテスト（`IosSampleLayout`。セーフエリア、ボタン、文字のはみ出し、結果の欄）を含む。`--category <name>` で 1 つのカテゴリだけ、`--skip-install` で通知の opt-out（`IosNotificationOptOut`）だけを流す。macOS は未着手 **macOS**（2026-12-06）: `scripts/verify_unity_mac.sh` が macOS 15・26 の VM（tart）でテスト用の Player（`Assets/NativeToolkitMacHarness`）を動かし、各項目の結果を期待の全文と照らす（Dialog・Share・Clipboard の既定の手順、Notification は `--steps`。記録は `artifact/topics/macos-c-abi-2/results/2026-12-02-macos-c-abi-stage4-matrix-v1.md`）。この Mac では流さない |
| 3. OS 境界 | **Windows と Android（Dialog、Share、Notification）と iOS、最小限**。iOS は `scripts/test_ios_ui.sh` が XCUITest のハーネス（`Tools~/IosUiTests`）でアラート、共有のシート、通知の許可・バナー、設定の画面、ペーストの許可を押して読む（シミュレーターは全件、実機は `Tools~/IosUiTests/DeviceRequirements.json` の承認の対象だけ。通知の一部は `--keep-installed` の回）。テストが `[NTK-REPORT]` で始まる行を出すと、実機の回でもその行だけを結果に出す（ログは消す）。Android の Notification は、補助がシェードを開いて題名で通知を探し、本文・ボタンを押し、払って消し、押した後にアプリが前面に来たかを答える。権限のダイアログの「許可」「許可しない」を押し、設定の画面の Activity の名前を返して閉じる（AN-02〜AN-55、AN-01）。Android は、ホストの補助 `scripts/android_ui_driver.py` が `uiautomator dump` でダイアログの題名・本文・項目・ボタンを読み、押し、入力する（Dialog の AD-01〜AD-37。AD-35 は欠番）。Sharesheet では、このアプリ自身・Chooser Action・Direct Share の共有先を探して押し、プレビューの文言が在ること・捨てたアクションが無いことを確かめ、閉じる（Share の AS-01〜AS-53。補助の動作確認 V-1〜V-16 は `artifact/topics/android-c-abi-2/designs/2026-10-11-android-ui-driver-design-v11.md`）。Windows は、`verify_unity_windows.sh` が Player テストの後に PowerShell の `Get-Clipboard` で OS のクリップボードを読む。テストの中からも別プロセスの `Get-Clipboard` で読む（Restore、M-18、終了後の M-19）。ネイティブダイアログは、テストが PowerShell から Win32 のメッセージを送って操作し、題名・本文・ファイルの種類の数を読む（Dialog の D-01〜D-14 と追加の 12 本）。通知は、テストが PowerShell から通知センターを開き、UI Automation で読んで確かめる（Notification の W-01〜W-11 と全キーの fixture。W-04 / W-11 は通知のボタンを押し、クリックが Player に届くことを確かめる） **macOS**（2026-12-06）: VM の中の XCUITest の手伝い役（`Tools~/MacUiTests`）がアラート・開く／保存のパネル・共有のピッカー・通知の許可とバナーを押して読む。VM は native-toolkit と共用で、排他は `~/.tart/ntk-vm.lock` |

層 2b / 3 の経緯と、無人で回すための前提（ファイアウォールの規則、テスト用 Player の出力先の固定、
Editor 専用のテストフックの扱い）は `artifact/topics/cross-platform-testing/README.md` にある。

**検証を流している間の決まり（エージェントも同じ）:** 作業ツリーに書かない（バッチモードの Editor が再コンパイルし、Player テストが結果ファイルを残さずに終わる。後片付けは、実行の前に無かった未追跡のファイルを消す）。クリップボード・前面のウィンドウ・通知センターに触らない。並行で動かすサブエージェントや Codex には、ファイルだけでなくクリップボードとデスクトップにも触らないよう、はっきり伝える。前提の一覧と、崩れたときに実際に起きたことは、同じ README の「検証を流すときの前提」にある。

### 判定の定義

機能名だけで「実装済み」と集約しない。層 1 は純粋ロジックが対象のため、
**そもそも対象が存在しない機能**と**対象があるのにテストが無い機能**を区別する。

| 判定 | 意味 |
|---|---|
| 実装済み | 層 1 対象の純粋ロジックが存在し、テストがある |
| **未実装** | 層 1 対象の純粋ロジックが存在するのに**テストが無い**（= 埋めるべき欠落） |
| **N/A** | 層 1 対象の純粋ロジックがそもそも存在しない（= 欠落ではない） |
| 対象外 | その機能自体がそのプラットフォームに存在しない |

注意: 「テストファイルが 1 つ存在する」ことと「対象契約を網羅した」ことは別である。
下表の「実装済み」は前者のみを意味し、網羅性は保証していない（網羅性の完了条件は本節「未定義事項」）。

### 層 1 の機能・プラットフォーム別状況（2026-09-07、`Tests/` 配下の実ファイルで確認）

| 機能 | Android | iOS | macOS | Windows |
|---|---|---|---|---|
| **Clipboard** | 実装済み（Bridge の変換 / dispatch / wiring。C ABI 2.0.0 の移行で parser を消し、Bridge の変換〈options の位置、引数、文言とコード、読み取りの正規化〉を足した。2026-10-12。段 4 で使われなくなった builder を消した。2026-10-17） | 実装済み（parser / reader / dispatch / result / wiring。C ABI 2.0.0 の移行で Bridge の変換〈4 つの構造体の大きさと全項目の位置、要求の組み立て、模様の表、U+0000、期限の秒、エラーの写し方と文言、ハンドルから読んだ値から結果を作る純粋な部分〉を足した。`IosClipboardCApiTests`。2026-11-15。段 4 で使われなくなった builder を消した。2026-11-21） | 実装済み（reader / dispatch / result / 検出の値の parser。C ABI 2.0.0 の移行で Bridge の変換を足し〈`MacClipboardCApiTests`〉、段 4 で builder を消した。2026-12-02） | 実装済み（Bridge の変換 / builder / result / payload / request table / dispatch / sample fixture / sample result / wiring。C ABI 2.0.0 の移行で parser を消し、Bridge の変換〈構造体の位置、base64、Timestamp、読み出しの結果、履歴の項目、描画、例外の変換〉を足した。2026-09-29） |
| **Share** | 実装済み（wiring / coordinator / result。C ABI 2.0.0 の移行で Bridge の変換〈構造体の位置、要求の ID が 64 ビット、組み立て、検査の文言、空白の判定、アイコンの Base64 と画像の印、Chooser Action の整え方、取り消す ID の一覧、エラーの文言〉を足した。2026-10-12。段 4 で使われなくなった builder を消した。2026-10-17） | 実装済み（Bridge の変換〈構造体の大きさと全項目の位置、1.x と同じ整え、組み立て、文言、警告に値を出さないこと、呼び出しの表〉。C ABI 2.0.0 の移行で足した。`IosShareCApiTests`。2026-11-15） | 実装済み（dispatch / result / wiring。C ABI 2.0.0 の移行で Bridge の変換を足し〈`MacShareCApiTests`〉、段 4 で builder を消した。2026-12-02） | 対象外 |
| **Notification** | 実装済み（builder。C ABI 2.0.0 の移行で JSON リーダー、1.x の規則のマッピング、Bridge の変換〈構造体の位置、全エラー値の文言、イベントの action ID、予約の options、アクション〉を足した。2026-10-12） | 実装済み（Bridge の変換〈4 つの構造体の大きさと全項目の位置、エラーの文言、状態の名前、一覧の JSON とエスケープ、1.x と同じ JSON の読み方〈全か無か、Swift の型の橋渡し、1.x では通り 2.0.0 で拒まれる値の直し、U+0000〉、イベントの userInfo の平らな読み手〉。C ABI 2.0.0 の移行で足した。`IosNotificationCApiTests`。2026-11-15。builder〈iOS の 5 型の既定値と全項目の JSON、`IsSerializable`〉は段 4 で足した。`IosNotificationJsonBuilderTests`。2026-11-21） | 実装済み（C ABI 2.0.0 の移行で Bridge の変換を足した。`MacNotificationCApiTests`、`MacNotificationTests`。2026-12-02） | 実装済み（result / builder。C ABI 2.0.0 の移行で JSON リーダー、JSON → builder の呼び出し、構造体の位置、判定の順、GetAll の JSON を追加。2026-09-27） |
| **Dialog** | 実装済み（Bridge の変換 / 構造体の位置 / 要求の ID が 64 ビット / 検査の文言 / 結果の写し / 共通部の版判定と UTF-8。C ABI 2.0.0 の移行で足した。2026-10-11） | 実装済み（Bridge の変換 / 構造体の大きさと全項目の位置 / 検査の文言 / 結果の写し / 共通部の UTF-8。C ABI 2.0.0 の移行で足した。`IosDialogCApiTests`。2026-11-15） | 実装済み（Bridge の変換 / 検査の文言 / 結果の写し。C ABI 2.0.0 の移行で足した。`MacDialogCApiTests`。2026-12-02） | 実装済み（Bridge の変換 / 構造体の位置 / 共通部の版判定と UTF-8。2026-09-27） |

- **Dialog は、C ABI への移行で層 1 ができた**（Android は 2026-10-11、iOS は 2026-11-15、macOS は 2026-12-02）。移る前は `Runtime/Dialog/` は各 Manager で構成されており、
  **層 1 で検証すべき振る舞いを持つ純粋ロジックが無かった**（JsonBuilder・結果型・`internal static` のいずれも存在しなかった）。
  そのため Dialog の振る舞いは層 2a 以降で確かめていた
- **Windows の Dialog は C ABI 2.0.0 への移行で層 1 ができた**（2026-09-27）。`WindowsDialogCApiTests`（構造体の大きさと全フィールドの位置、
  MessageBox のフラグの分解、結果の対応、フィルタの読み方、エラーと例外の変換、Editor の stub）と
  `WindowsNativeToolkitCApiTests`（共通部の版判定、UTF-8 の入出力）。`Win32MessageBox` の定数の値そのものは、
  単体テストで複製しても OS 仕様との整合は保証されないため、実装レビューまたは静的確認の対象とする
- **Android の Dialog も C ABI 2.0.0 への移行で層 1 ができた**（2026-10-11）。`AndroidDialogCApiTests`（6 つの要求の構造体の大きさと全フィールドの位置、
  要求の ID が 64 ビットのまま届くこと、要求の組み立て、検査の文言、結果からイベントの引数への写し、エラーの文言）と
  `AndroidNativeToolkitCApiTests`（共通部の版判定、使えないことを表す例外、UTF-8 の入出力、NULL と空文字の区別、文字列の配列）
- **Android の Share は C ABI 2.0.0 への移行で層 1 を足した**（2026-10-12）。`AndroidShareCApiTests`（3 つの構造体の大きさと全フィールドの位置、
  選択の要求の ID が 64 ビット、構造体の組み立て、検査の文言、Kotlin の `isBlank` と同じ空白の判定、アイコンの Base64 と画像の印、
  Chooser Action の整え方、取り消す ID の一覧、エラーの文言）
- **Android の Clipboard は C ABI 2.0.0 への移行で parser を消し、層 1 を足した**（2026-10-12）。`AndroidClipboardJsonParserTests` を消し、`AndroidClipboardCApiTests`（コピーの options の大きさと全フィールドの位置、変更のコールバックの形、
  options の組み立てと空白のラベル、null を `""` で渡すこと、エラー値から 1.x の文言とコードへの写し、読み取りの結果の正規化）を足した
- **iOS Notification のみが真の欠落。** ここだけは層 1 で埋められる
- **macOS Clipboard に wiring が無いのは欠落ではない。** サンプルシーンをまだ設計していないため、
  `*SampleSceneWiringTests` の対象が存在しない。`design-sample-scene` の完了時に追加する
- **Windows Clipboard の wiring は 2026-09-08 のサンプルシーンで追加済み**（`WindowsClipboardSampleSceneWiringTests`）
- **Windows の 3 機能は C ABI 2.0.0 への移行で層 1 が変わった**（2026-09-27〜29）。Clipboard は `WindowsClipboardJsonParserTests` を消し、`WindowsClipboardCApiTests`（81 本）を足した。`WindowsClipboardManagerDispatchTests` は 1.x の 2 回呼び出しと 2 段の描画を見るテストを消して 60 本になった。消したもの・移したものの一覧は Clipboard の実装結果 v7 の 2.4
- **Windows Clipboard は層 2a を持つ最初の Windows 機能。** `WindowsClipboardManagerIntegrationTests`
  が拒否経路・配送・ライフサイクル・teardown を Editor 内で検証する。Editor は Windows player ではないため、
  ネイティブ境界に届く経路は原理的に検証できない。**そこは層 2b と実機確認の担当**であり、
  層 2a のテストが緑であることをネイティブ動作の保証と読んではならない

### 推奨する導入順序

4 プラットフォーム分のデバイス CI を最初から組むのは、本パッケージの規模に対して過剰投資となる。

0. **層 1 の欠落（iOS Notification）を埋める**（最も安く、既存パターンの流用で済む）
1. **層 2a を埋める**（デバイス不要、前例あり、コストほぼゼロ）
   - 「event を発火しない契約」は Windows Clipboard で初めて検証した（`TryShutdown` が
     共通 event も callback も発火しないこと）。**他機能では依然として未検証**
   - Dialog（Windows を除く）は層 1 が N/A のため、**層 2a が最初の自動テストになる**
   - B 群 Manager（3 節）が対象の場合は build target 切り替えが要る点に注意
2. **層 2b を Android に限定して試す**
   - 未解消の要検証項目（JNI の引数 0 個解決、IL2CPP の `AndroidJavaProxy`）はこの層でしか捕まえられない
   - 着手時に「実行契約」（1 節）を確定させる
3. **価値が実証できてから層 3 と他プラットフォームへ展開**

### 未定義事項（着手時に定義する）

現時点で意図的に定義していない。憶測で埋めず、該当層に着手する際に実測に基づいて追加すること。

- 各プラットフォーム・各機能について、**どの層を必須とするか**のテストマトリクス
  （上表は「現状どうなっているか」であり、「どうあるべきか」は未定義）
- 「対象契約を網羅した」と判定する完了条件（テストファイルの存在だけでは不十分、上記「判定の定義」参照）
- CI での実行コマンド、端末選択、タイムアウト、再試行、ログ回収方法
- クリップボード・既定 IME・許可状態・通知をテスト前後に復元する cleanup 規約の具体手順
- Emulator / Simulator で許容する保証と、物理端末でのみ合格とする保証の区別
- flaky test の隔離・再実行・恒久対応基準
- 層 2b の UI 操作 helper / scene fixture の実装方針（1 節）
- macOS 15.0〜15.3 と 15.4 以降の pasteboard privacy 実測結果（2 節・5 節）
- iOS pasteboard privacy の実挙動（許可 UI の有無・条件）の実測結果（2 節・5 節）
- AltTester を技術面・ライセンス面・運用面で比較した結果（4 節、再評価が必要になった場合）
