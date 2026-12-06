# macOS の C ABI 移行の段 3-S（切り替え）の設計 v3

## 0. v2 からの変更（レビュー v2）

[サブエージェント](../reviews/2026-12-02-macos-c-abi-3s-switch-design-review-v2-subagent.md)の結果は A1 0、A2 0、B 4、C 8。Codex は利用上限に当たり、レビューを書く前に止まった（このラウンドはサブエージェントだけで決めた）。A1 が 0 なのでレビューはここで止め、中心の契約に関わる B と、事実の誤りだけを直した。

- **R2-2**: Notification の仮の経路で `NotificationOperationCompleted` が来るのは、1.x と同じく SimpleCallback の 8 つだけ。`HasPermission` と JSON を返す 3 つは受け手だけ（`MacNotificationManager.cs` 580〜651 行）
- **R2-3**: IL2CPP の組み方。アプリの scheme だけで組む形を最初に試し、だめなら他の形を試す。`.app` の場所は xcodebuild から読む
- **R2-4**: 「IL2CPP は arm64 だけ」を合否の条件から外し、記録にする
- **R2-1**: Clipboard と Share の仮の経路の呼び直しは、今の Editor の経路と同じ振る舞いだと書いた（直さない）
- **R2-6**: commit は 40 桁
- **R2-7**: 6 章の R-21〜27 の行を正した

他の C（R2-5・8〜12）は実装の中で扱う。

## 0.1 v1 からの変更（レビュー v1）

[サブエージェント](../reviews/2026-12-02-macos-c-abi-3s-switch-design-review-v1-subagent.md)（A1 0、A2 3、B 17）、[Codex](../reviews/2026-12-02-macos-c-abi-3s-switch-design-review-v1-codex.md)（A1 1、B 4）。主な直し: Notification の仮の経路は、受け手の中から同じ API を呼び直しても次のフレームに回す（C-1）。IL2CPP の書き出しは `.xcodeproj` が 2 つ（R-5）。宣言の照合はソースの文字も見る（R-13）。ハーネスから版を読む口（R-17）。`.meta` は 1.3.0 と同じ macOS だけ有効（R-1、C-2）。dist を写さない形（`Test macOS Profile`）でも確かめる（R-2）。`VERSION.txt` に `verified_native_toolkit_commit`（R-3）。IL2CPP の組み方とスクリプトの `--backend`（R-4、C-4）。段 1 から申し送られた確かめ（R-6）。メニューの経路も IL2CPP と Append（C-3、R-8）。Notification と Dialog の仮の経路を全部書いた（R-9、C-5、R-10）。3-R の C# の確かめの項目は残す（R-11）。最小 macOS の読み方と順（R-14）。入れない設定の Profile（R-15）。install の delegate のクラス名（R-16）。利用者の形の起動（R-18）。移行の注（R-19）。framework が無いときの `IsAvailable`（R-20）。一覧は 6 章。

## 基本情報

| 項目 | 内容 |
|---|---|
| 親 | [artifact/topics/macos-c-abi-2](../README.md)。[2c-plan-design-v2](2026-12-01-macos-c-abi-2c-plan-design-v2.md) の 3 章の 3-S の行と、MU-1〜MU-6・MU-10・MU-12〜MU-14 |
| 目的 | パッケージの macOS を native-toolkit の C ABI `2.0.0`（`dist/1.15.0/mac`、`b9eabeb2`）に切り替える。4 機能は「使えない」に落とす。どのコミットでも macOS の書き出しが組めて起動する（MU-10） |
| 手本 | iOS の段 3-S の設計 [v3](../../ios-c-abi-2/designs/2026-11-15-ios-c-abi-3s-switch-design-v3.md) |
| 前提 | 段 1 の結果（口は `NativeToolkit.Editor` の pre・post で作れ、git の URL の利用者でも動く。install は `Main.cpp` の形 2。IL2CPP は `--compile-cpp` の直後の `--linker-flags`。`targetOSVersion` は公開）。段 2・3-R の結果 |

## 1. 変えるもの

### 1.1 xcframework と版の固定（MU-4）

- `Plugins/macOS/` の `unity-mac-native-toolkit-1.3.0.xcframework` と `.meta` を消し、`dist/1.15.0/mac` の `mac-native-toolkit-2.0.0.xcframework`（`MacLibrary`）と `mac-native-toolkit-capi-2.0.0.xcframework`（`MacLibraryCApi`）を `ditto` で置く。framework の中の symlink（各 5 本）は symlink のまま commit する（`git ls-files -s` で mode 120000）
- 2 つの `.meta` は **1.3.0 と同じく macOS（`OSXUniversal`）だけ有効**（v1 の「どれも無効」は誤り。R-1、C-2）。`PreBuildProcessor` の写しも macOS を有効にして保存する（`PreBuildProcessor.cs` 675〜681 行）。段 1 のスパイクはこの形で、口が写した framework と Unity の扱いがぶつからないことを確かめた（framework 2、リンク 2、Embed 2）
- `VERSION.txt`: `dist_version: 1.15.0`、`xcframeworks: mac-native-toolkit-2.0.0.xcframework, mac-native-toolkit-capi-2.0.0.xcframework`、`verified_native_toolkit_commit: b9eabeb2bf371f5aea01011bf7eebf745d4f797e`（40 桁。iOS・Android と同じ。MU-4。R-3、R2-6）。頭のコメントを今の形に
- `PreBuildProcessor` の dist からの写しは開発の道具として残す。ただし dist は native-toolkit の作業のブランチにあり組み直されうる（`cc4221ac` → `b9eabeb2`。R-2）ので、確かめは**写さない形**（`Test macOS Profile`。build steps が無い）でも流し、commit した framework そのもので組めることを見る（V-2）

### 1.2 書き出しの口（MU-1・MU-2・MU-3）

段 1 の `MacXcodeProjectSetup.cs`・`MacMainCppPatch.cs` を製品にする。

- `Editor/macOS/MacXcodeProjectSetup.cs`（`NativeToolkit.Editor`、`#if UNITY_EDITOR_OSX`）。pre と post を別のクラスにし、pre の `callbackOrder` は `PreBuildProcessor` より前（-100）、post は `PostBuildProcessor` より後（R-7）:
  - **pre**: macOS のビルドで「Create Xcode Project」が切れていれば `BuildFailedException`（`PreBuildProcessor` が写す前に止まることを V-5 で見る）
  - **post**: `MacXcodeProjectFrameworks.Apply`（2 つの framework を写し、symlink を作り直し、アプリの target のリンクと Embed と run path）。**`.xcodeproj` は `GameAssembly.xcodeproj` を除いて 1 つ**（IL2CPP の書き出しは 2 つある。今の `MacXcodeProjectFrameworks.cs` 51〜56 行は 2 つで投げるので直す。R-5）。`Main.cpp` に install（`MacMainCppPatch`。入れない設定 `NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL` なら外す）。IL2CPP なら `GameAssembly` の il2cpp の呼び出しの各 `--compile-cpp` の直後に capi の framework の実体の道を `--linker-flags` で 1 つ（印で冪等）。数をログに出す。`MacMainCppPatch` の `InvalidOperationException`（利用者が `Main.cpp` を書き換えていた時など）は `BuildFailedException` に包み、分かる文言にする（R-7）
  - 1.x の framework（`unity-mac-native-toolkit-*`、`UnityMacPlugin.framework`）の参照が残っていれば止める。書き出し直しでは pbxproj が作り直されて起きない（計画書 F-6）ので、効くのは**メニューで 1.x の書き出しに後から入れる**場合（V-9。R-8）
  - 判定と `Main.cpp` の書き換えは純粋な関数にし、EditMode で確かめる
- **メニュー「Configure Xcode Project」**（`MacFrameworkPatcher`）は post と同じ処理を全部呼ぶ: framework、`Main.cpp`、IL2CPP の `--linker-flags`（C-3）
- `PostBuildProcessor` の macOS の部分（1.x の Embed）は消す

### 1.3 共通部と版の確かめ（MU-6）

- 宣言の置き場所の決まり（段 3 の各機能も）: C ABI の宣言は `#if UNITY_STANDALONE_OSX || UNITY_EDITOR` のファイルの、`!UNITY_EDITOR` の外
- `Runtime/macOS/Common/MacNativeToolkitCApi.cs`: `[DllImport("__Internal")] uint ntk_version()`。`IsAvailable` は macOS の Player で `ntk_version() >> 16 == 2`、それ以外は false。`EntryPointNotFoundException`・`DllNotFoundException` は false にして 1 回だけ `LogWarning`（framework が無い時。Mono。R-20）。一度だけ読んで覚える
- ハーネスが読めるように、`Runtime/AssemblyInfo.cs` に `InternalsVisibleTo("NativeToolkit.MacHarness")`（R-17。テストの集まりと同じ扱い）

### 1.4 宣言の照合（MU-12）

- EditMode の `MacCApiDeclarationTests`: (1) リフレクション: 名前空間が `JonghyunKim.NativeToolkit.Runtime.macOS` で始まる型の `DllImport("__Internal")` の集合がちょうど `{ntk_version}`、各名前が `Plugins/macOS/<capi>/macos-arm64_x86_64/MacLibraryCApi.framework/Versions/A/Headers/NativeToolkitC/*.h` に `NTK_CALL <名前>(` としてある。(2) **ソースの文字**: `Runtime/macOS/**/*.cs` の `DllImport(` の行を数え、`ntk_` で始まる名前のもの以外が 0（`#if !UNITY_EDITOR`・`#if UNITY_STANDALONE_OSX` の中の旧い宣言はリフレクションで見えないため。R-13）
- 型・構造体の欄・定数の照合（MU-12 の残り）は、その宣言を足す段 3 の各機能で足す（3-S の宣言は `ntk_version` だけ。R-12）

### 1.5 最小 macOS（MU-5）

- `PlayerSettings.macOS.targetOSVersion` を 15.0 にする。macOS の Build Profile に上書きがあればそれも
- `Editor/macOS/MacMinimumVersionCheck.cs`（`IPreprocessBuildWithReport`、`callbackOrder` -100、`#if UNITY_EDITOR_OSX`）: 値を `System.Version` で 15.0 と比べる。メジャーだけ（`15`）は `.0` を補う。読めない値と低い値は止める。比べる関数は EditMode で（`14.6` < `15.0`、`15` = `15.0`、`15.0.1` ≥、空・読めない値は止める）。V-5 で Player Settings と Profile の上書きの両方（R-14）

### 1.6 ブリッジの宣言を消し、4 機能を「使えない」に落とす（MU-10）

旧い `DllImport` は **44**（Clipboard 15、Dialog 6、Notification 21、Share 2）。どれも消し、ネイティブの呼び出し（`Awake`・`Initialize`・`OnDestroy` の中を含む）も消す。

| 機能 | 3-S の後の macOS の Player |
|---|---|
| Clipboard | 今の Editor の経路（ブリッジが無い）と同じ: `BridgeUnavailable`（9002）、共通のイベント → 受け手の順に次の `Update` で 1 回ずつ（今の `DispatchRejectedResult`）。引数の確かめ（プラットフォームより前）は今のまま |
| Share | 今の macOS 以外の経路と同じ文で、`ShareCompleted` → 受け手の順に次の `Update` で 1 回ずつ（今の `FireShareResult`）。項目なし・null・サービスの名前の確かめは今のまま |
| Dialog | 6 つの `Show*` は、今の C# の確かめ（題、ボタン、既定のボタン、**`ValidateDialogOptions` の結果を見る**、`allowedContentTypes` の null の要素〈今はマーシャリングの中にあるのを外に出す〉）の後、各イベントを `(null…, -1, …, false, "Dialog is not available yet on this build.")` で**同じ呼び出しの中で 1 回**。確かめで失敗したものは、その失敗の 1 回だけ（`ValidateDialogOptions` の失敗の後に「使えない」を重ねない。R-10） |
| Notification | 結果を返す 12 の API（`RequestPermission`・`HasPermission`・`GetAuthorizationStatus`・`OpenSettings`・`ShowNotification`・`ScheduleNotification`・`UpdateNotification`・`GetScheduledNotifications`・`GetDeliveredNotifications`・`RegisterCategory`・`RemoveCategory`・`SetBadgeCount`）に仮の経路。**呼び出しごとに受け手を写し、次の `Update` で 1 回返す**。ただし `UnityMainThreadDispatcher` は空になるまで回す（`UnityMainThreadDispatcher.cs` 55〜61 行）ので、受け手の中から同じ API を呼び直すと同じ `Update` で回り続ける。**Manager が自分の待ち行列を持ち、`Update` の初めに取り出した分だけを返す**（その間に足されたものは次の `Update`。C-1）。値: `MacNotificationResult.Failure(<操作>, -1, "Notification is not available yet on this build.")`、`HasPermission` は false、`GetAuthorizationStatus`・一覧は `MacNotificationJsonResult.Failure(<操作>, -1, 同じ文)`。`NotificationOperationCompleted` が来るのは、1.x と同じく `MacNotificationResult` を返す 8 つ（`RequestPermission`・`OpenSettings`・`ShowNotification`・`ScheduleNotification`・`UpdateNotification`・`RegisterCategory`・`RemoveCategory`・`SetBadgeCount`）だけ。順は「受け手 → `NotificationOperationCompleted`」（`MacNotificationManager.cs` 415〜416 行の形）。受け手が無い呼び出しでも 1 回来る（C-5、R-9）。`HasPermission` と JSON を返す 3 つ（`GetAuthorizationStatus`・`GetScheduledNotifications`・`GetDeliveredNotifications`）は受け手だけで、イベントは来ない（1.x の 580〜651 行と同じ。R2-2）。取り消し・消去・`Initialize` は何もしない |

文言は仮のもので、段 3 で各機能を移すときに消える。

Clipboard と Share は `UnityMainThreadDispatcher` を通るので、受け手の中から同じ API を呼び直すと、同じ `Update` が回り続ける。これは今の Editor の経路（ブリッジが無い時）と同じ振る舞いで、3-S では直さない。段 3 で各機能をネイティブの経路に戻すときに消える（R2-1）。

### 1.7 テスト

- **定義**: `MacHarnessBuild` が `extraScriptingDefines` に `NTK_MAC_CABI_SWITCHED` を足す。機能を移す段で `NTK_MAC_CABI_2_<FEATURE>` を足す
- **VM のハーネス**:
  - 3-R の手順のうち、**ネイティブに届くもの**は `NTK_MAC_CABI_SWITCHED && !NTK_MAC_CABI_2_<FEATURE>` の間は組まない。**C# の確かめだけの項目は残して流す**（MD-20・21・21b・22・25、MS-20・21・22・26、MC-13・41・46・47。iOS のレビューの R-12 と同じ。R-11）。段 2 の既定の手順も、その間は Dialog・Share・Notification の手順を外す
  - 足す手順: `cabi-version`（`ntk_version() == 0x020000`、`IsAvailable`）、`cabi-install`（`UNUserNotificationCenter.currentNotificationCenter.delegate` のクラス名を objc の実行時〈`objc_getClass`・`sel_registerName`・`objc_msgSend`・`class_getName`〉で読む。install が入れた delegate は Swift のクラスで `_TtC10MacLibrary25NotificationDelegateProxy` の見込み〈VM で確かめて決める〉。入れない設定では install の delegate でないこと。R-16）、`<feature>-unavailable`（1.6 の値を全文で、回数・順・時点も。Notification は受け手の中から呼び直しても次の `Update` に回ること〈C-1〉、受け手なしでもイベントが来ること〈C-5〉）
  - コールドスタートは Notification を移すまで流せない
- **スクリプト**（`verify_unity_mac.sh`）: `--backend mono|il2cpp`（`MacHarnessBuild` へ渡す。R-4、C-4）。IL2CPP の組み方（R2-3）:
  - 段 1 の `il2cpp.sh` は `GameAssembly` の scheme を先に組む。この順だと、アプリの scheme が `GameAssembly` を組み直して `.o.tmp` の誤りが出た。だからまずアプリの scheme だけを組む形（`xcodebuild -project <アプリ>.xcodeproj -scheme <product>`。`GameAssembly` は依存として組まれる）を試す
  - だめなら、新しい `-derivedDataPath` で 1 回だけ組む形などを試す。どの形で組んだかは結果に書く
  - `.app` の場所は決め打ちしない。`xcodebuild -showBuildSettings` の `BUILT_PRODUCTS_DIR` から読む（今の `$EXPORT/build/Release`〈`verify_unity_mac.sh` 413 行〉は Mono の形）`--profile <macOS Profile|Test macOS Profile|…>`（R-2・R-15）。層 0 は `MacLibrary.framework`・`MacLibraryCApi.framework`（1.x の `UnityMacPlugin.framework` の確かめを替える）、symlink、`codesign --verify --deep --strict`、`Main.cpp` の install の塊と守りの順、IL2CPP なら `GameAssembly.dylib` の `LC_RPATH`（段 1 の G-7・申し送り。R-6）。`GameAssembly.dylib` のアーキテクチャは合否に使わず、`lipo -archs` の値を記録する（R2-4）
- **入れない設定**: `NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL` は Editor のコンパイルの `#if` なので `extraScriptingDefines` では届かない。`Test macOS SkipInstall Profile`（Scripting Define に入れた Profile）を足し、`--profile` で選ぶ（iOS の `Test iOS SkipInstall Profile` と同じ。R-15）
- **EditMode と Editor の PlayMode**: `MacCApiDeclarationTests`、口の判定と `MacMainCppPatch`、`MacMinimumVersionCheck`、`MacXcframeworkPinTests` の 2.0.0 の名前、`MacXcodeProjectFrameworks` の `.xcodeproj` の選び方（`GameAssembly` を除く）、Notification の仮の経路の待ち行列（受け手の中の呼び直しが次の `Update`）

## 2. 確かめ

| # | 確かめること | どこで |
|---|---|---|
| V-1 | EditMode、Editor の PlayMode が通り、1.7 のテストが組まれて流れた。iOS・Android の Profile のコンパイルが通り、`MacCApiDeclarationTests` が iOS の Profile の EditMode でも通る | この Mac |
| V-2 | macOS の書き出しと xcodebuild（Mono と IL2CPP、`macOS Profile` と `Test macOS Profile`）。口のログで framework 2・リンク 2・Embed 2・`Main.cpp` 1・（IL2CPP）`--linker-flags` 1。IL2CPP は `GameAssembly.dylib` の `LC_RPATH`。アーキテクチャは記録する（R2-4）。arm64 だけなら、それが Profile の `platformArchitecture` によるかを見る。Intel Mac で動くかは段 4 の移行の注に書く。書き出しの道に空白を含む形も 1 回 | この Mac |
| V-3 | VM のハーネス: `cabi-version`・`cabi-install`・4 機能の `unavailable`・残した C# の確かめの項目。15 と 26、Mono と IL2CPP | VM |
| V-4 | `Test macOS SkipInstall Profile` で書き出すと `Main.cpp` の塊 0、`cabi-install` は install の delegate でない。その後ふつうの Profile で同じ出力先に Append すると塊が 1 に戻る | この Mac と VM |
| V-5 | 最小 macOS を 14.0 にすると止まる（Player Settings と Profile の上書きの両方。戻す）。Create Xcode Project を切ると、`PreBuildProcessor` の写しの前に止まる | この Mac |
| V-6 | Append: 同じ出力先に 2 回書き出しても塊・framework・`--linker-flags` が 1 | この Mac |
| V-7 | MU-14: 使い捨てのプロジェクトに `git+file:///<このリポジトリ>?path=Packages/com.jonghyunkim.nativetoolkit#<3-S のコミット>` で入れ、コンパイル、書き出し、framework・symlink・`Main.cpp`、xcodebuild。VM で起動し、10 秒後もプロセスが生きていてクラッシュの記録が無いこと（ハーネスはパッケージに無いので版は読まない。R-18） | この Mac と VM |
| V-8 | iOS・Android・Windows のビルドの処理に影響が無い | この Mac |
| V-9 | 1.x で書き出したプロジェクトに、メニュー「Configure Xcode Project」で入れると止まる（R-8） | この Mac |

## 3. コミットの分け方

- 3-S は 1 つのコミット（xcframework を替えると旧い宣言はリンクできない）。文書は別
- その前に、xcframework に関わらない足し物（`MacMainCppPatch` と判定の純粋な関数とテスト、`MacXcodeProjectFrameworks` の `.xcodeproj` の選び方、スクリプトの `--backend`・`--profile`、`Test macOS SkipInstall Profile`）を前のコミットにしてよい。最小 15.0 と口の有効化は 3-S のコミットで

## 4. 決めないこと・後で決めること

| もの | どこで |
|---|---|
| 各機能の写し方（MU-7・MU-8、3-R の既知の差分の扱い） | 段 3 の機能ごとの設計 |
| 型・構造体・定数の照合 | 段 3 の各機能（その宣言を足す時） |
| 接頭辞の無い 9 型の改名 | 段 4 |

## 5. 段 4 に送るもの（移行の注。R-19）

- macOS の機能を使わない利用者も、macOS のビルドは「Create Xcode Project」が要り、最小 15.0 になる
- Windows の Editor から macOS を組むと口が動かず（`#if UNITY_EDITOR_OSX`）、framework の無いアプリになる。macOS の Editor で組むこと
- install は、すべてのアプリで起動の初めに通知の delegate を入れる（画面には何も出さない）。入れたくなければ `NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL`（Player Settings か Profile の Scripting Define）
- 利用者が自分で `Main.cpp` を書き換える post-process を持っていると、口が止まることがある（文言で知らせる）
- IL2CPP の書き出しのアーキテクチャ（V-2 で記録した値。arm64 だけなら Intel Mac で動かない）と、その設定の仕方（R2-4）
- 1.x で書き出した Xcode のプロジェクトには Append せず作り直す。Test Runner の macOS の Player のビルドは止まる

## 6. v1 からの変更の一覧

| 指摘 | 変更 |
|---|---|
| Codex C-1 | Notification の仮の経路は Manager の待ち行列で、取り出した分だけを返す |
| R-1、C-2 | `.meta` は macOS だけ有効 |
| R-2 | `Test macOS Profile` でも確かめる |
| R-3 | `verified_native_toolkit_commit` |
| R-4、C-4 | `--backend`、IL2CPP の組み方 |
| R-5 | `.xcodeproj` は `GameAssembly` を除いて 1 つ |
| R-6 | arm64 だけ、`LC_RPATH`、道の空白 |
| R-7 | pre と post を分けた順、`BuildFailedException` に包む |
| R-8、C-3 | メニューも全部の処理、V-9 はメニューで |
| R-9、C-5 | Notification の 12 の API、番号 -1、順、受け手なしのイベント |
| R-10 | Dialog は `ValidateDialogOptions` の結果を見る、null の要素の確かめを外に出す |
| R-11 | C# の確かめの項目は残す |
| R-12 | 型の照合は段 3 で |
| R-13 | ソースの文字の照合 |
| R-14 | 最小 macOS の読み方、順、V-5 |
| R-15 | SkipInstall の Profile |
| R-16 | delegate のクラス名と読み方 |
| R-17 | `InternalsVisibleTo` |
| R-18 | V-7 の起動の確かめ方 |
| R-19 | 移行の注 |
| R-20 | framework が無いときの `IsAvailable` |
| R-21〜27（C） | R-24・R-25 は直した。R-21・22・23・26・27 は直していない（C は設計に直し込まない決まり。v2 の「書き方を直した」は誤りで、v3 で正した。R2-7） |
