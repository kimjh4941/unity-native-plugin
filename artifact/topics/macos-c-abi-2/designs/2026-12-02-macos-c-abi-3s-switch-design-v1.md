# macOS の C ABI 移行の段 3-S（切り替え）の設計 v1

## 基本情報

| 項目 | 内容 |
|---|---|
| 親 | [artifact/topics/macos-c-abi-2](../README.md)。進め方は [2c-plan-design-v2](2026-12-01-macos-c-abi-2c-plan-design-v2.md) の 3 章の 3-S の行と、MU-1〜MU-6・MU-10・MU-12〜MU-14 |
| 目的 | パッケージの macOS を native-toolkit の C ABI `2.0.0`（`dist/1.15.0/mac`、`b9eabeb2`）に切り替える。4 機能はまだ移さず「使えない」に落とす。どのコミットでも macOS の書き出しが組めて起動する（MU-10）。段 3 で機能を 1 つずつ移す |
| 手本 | iOS の段 3-S の設計 [v3](../../ios-c-abi-2/designs/2026-11-15-ios-c-abi-3s-switch-design-v3.md)（同じ形で、macOS に無いものを外し、macOS だけのもの〈`Main.cpp`、IL2CPP の `GameAssembly`、Xcode を経由しないビルドを止める、framework を写して Embed する〉を足す） |
| 前提 | 段 1 のスパイクの結果（[results/2026-12-01-macos-c-abi-stage1-spike-result-v1.md](../results/2026-12-01-macos-c-abi-stage1-spike-result-v1.md)）: 口は `NativeToolkit.Editor` の `IPreprocessBuildWithReport`・`IPostprocessBuildWithReport` で作れ、git の URL の利用者でも動く。install は `Main.cpp` の形 2 で、コールドスタートが `is_launch=1`。IL2CPP は `--compile-cpp` の直後に `--linker-flags` を足せばリンクできる。`PlayerSettings.macOS.targetOSVersion` は公開。段 2 と 3-R の結果（VM のハーネスと 1.x の記録） |
| 1.x の記録 | 4 機能の項目の表の「1.x の記録」の章（段 3-R） |

## 1. 変えるもの

### 1.1 xcframework と版の固定（MU-4）

- `Plugins/macOS/` の `unity-mac-native-toolkit-1.3.0.xcframework` と `.meta` を消し、`dist/1.15.0/mac` の `mac-native-toolkit-2.0.0.xcframework`（`MacLibrary`）と `mac-native-toolkit-capi-2.0.0.xcframework`（`MacLibraryCApi`）を `ditto` で置く。framework の中の symlink（`Versions/Current` ほか）は symlink のまま commit する（`git ls-files -s` で mode 120000 を確かめる）
- 2 つの `.meta` は、今の 1.3.0 と同じく**どのプラットフォームも無効**（Unity にリンクさせず、書き出しの口が写してリンクと Embed をする。段 1）
- `VERSION.txt`: `dist_version: 1.15.0`、`xcframeworks: mac-native-toolkit-2.0.0.xcframework, mac-native-toolkit-capi-2.0.0.xcframework`。頭のコメント（1.x の Swift の library と Unity の bridge、symlink の注）を今の形に直す
- `PreBuildProcessor` の dist からの写しは開発の道具として残す（2 つの名前を完全一致で探す。`MacXcframeworkPinTests` に 2.0.0 の名前の例がある）

### 1.2 書き出しの口（MU-1・MU-2・MU-3）

段 1 のスパイクの `MacXcodeProjectSetup.cs`・`MacMainCppPatch.cs`（`artifact/topics/macos-c-abi-2/probe-s1/Editor/`）を製品にする。

- `Editor/macOS/MacXcodeProjectSetup.cs`（`NativeToolkit.Editor`、`#if UNITY_EDITOR_OSX`、`callbackOrder` は `PreBuildProcessor` より前）:
  - **前**: macOS のビルドで「Create Xcode Project」（`UserBuildSettings.createXcodeProject`）が切れていれば、`BuildFailedException` で止める。文言は「native-toolkit 2.0.0 の macOS は Xcode のプロジェクトの書き出しが要る（Build Settings の Create Xcode Project）」。`PreBuildProcessor` が写す前に止める（段 1 の M-n）
  - **後**: `MacXcodeProjectFrameworks.Apply`（2 つの framework を写し、symlink を作り直し、リンクと Embed と run path を足す。`.xcodeproj` は名前に依らず 1 つ、target は `PlayerSettings.productName`）。`Main.cpp` に install を差し込む（`MacMainCppPatch`。`NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL` があれば差し込まず、既にあれば外す）。IL2CPP なら `GameAssembly` の il2cpp の呼び出しの各 `--compile-cpp` の直後に、capi の framework の実体の道を `--linker-flags` として 1 つ足す（印で冪等。6000.4 の `ARGS=( --compile-cpp … )` の形）。前後の数（framework の写し・リンク・Embed、`Main.cpp` の塊、`--linker-flags`）をログに出す
  - 1.x の framework（`unity-mac-native-toolkit-*`、`UnityMacPlugin.framework`）の参照が残っていれば止める（1.x で書き出したプロジェクトに Append したとき。`MacLibrary.framework` の名前が重なる）
  - 判定（数から「足りている・止める・足す・外す」を決める部分）と `Main.cpp` の書き換えは純粋な関数にし、EditMode で確かめる
- `PostBuildProcessor` の macOS の部分（1.x の framework の Embed）は消す。メニュー「Configure Xcode Project」（`MacFrameworkPatcher`）は同じ処理（`MacXcodeProjectFrameworks.Apply` と `Main.cpp`）を呼ぶだけにして残す（書き出し済みのプロジェクトに後から入れる口。MU-1）

### 1.3 共通部と版の確かめ（MU-6）

- **宣言の置き場所の決まり**（段 3 の各機能も同じ）: C ABI の宣言は、`#if UNITY_STANDALONE_OSX || UNITY_EDITOR` のファイルの、`!UNITY_EDITOR` の外に置く（Editor でも組まれ、照合のテストが見られる。呼ぶのは macOS の Player だけ）
- `Runtime/macOS/Common/MacNativeToolkitCApi.cs`: `[DllImport("__Internal")] uint ntk_version()`。`IsAvailable` は macOS の Player で `ntk_version() >> 16 == 2`、それ以外は false。一度だけ読んで覚え、食い違えば 1 回だけ `LogWarning`
- 3-S の時点で使うのは版の確かめだけ

### 1.4 宣言の照合（MU-12）

- EditMode のテスト `MacCApiDeclarationTests`: 名前空間が `JonghyunKim.NativeToolkit.Runtime.macOS` か、それで始まる型の `DllImport("__Internal")` の宣言をリフレクションで集め、(1) 集合がちょうど `{ntk_version}`、(2) どの名前も、パッケージの `Plugins/macOS/<VERSION.txt の capi の名前>/macos-arm64_x86_64/MacLibraryCApi.framework/Versions/A/Headers/NativeToolkitC/*.h` に `NTK_CALL <名前>(` としてあることを照らす（iOS の `IosCApiDeclarationTests` と同じ形）
- 期待の集合は機能を移すたびに足す。macOS と iOS で同じ名前の宣言は値・型を揃えた（native-toolkit 第 2 部 17.5）が、関数の引数と構造体の欄は OS ごとに持つ（16 章）

### 1.5 最小 macOS（MU-5）

- Player Settings の macOS の最小（`PlayerSettings.macOS.targetOSVersion`）を 15.0 にする。macOS の Build Profile に上書きがあればそれも
- `Editor/macOS/MacMinimumVersionCheck.cs`（`IPreprocessBuildWithReport`、`#if UNITY_EDITOR_OSX`）: ビルドの時点の値を `System.Version` で 15.0 と比べ、低ければ「native-toolkit 2.0.0 は macOS 15.0 以上」の文言で止める（読めない値も止める）。比べる関数は EditMode で確かめる

### 1.6 ブリッジの宣言を消し、4 機能を「使えない」に落とす（MU-10）

旧いブリッジの `DllImport` の宣言は **44**（Clipboard 15、Dialog 6、Notification 21、Share 2。native-toolkit 第 2 部 8.3）。どれも消し、ネイティブの呼び出し（`Initialize`・`Awake`・`OnDestroy` の中を含む）も消す。

| 機能 | 3-S の後の macOS の Player の振る舞い |
|---|---|
| Clipboard | 今の Editor の経路（ブリッジが無い）と同じ。`BridgeUnavailable`（9002）で、共通のイベント → 受け手の順に次の `Update` で 1 回ずつ（今の `DispatchRejectedResult` のまま）。引数の確かめ（プラットフォームより前）は今のまま |
| Share | 今の macOS 以外の経路と同じ失敗の文で、`ShareCompleted` → 受け手の順に次の `Update` で 1 回ずつ（今の `FireShareResult` のまま）。項目なし・null の確かめは今のまま |
| Dialog | **仮の失敗の経路を足す**: 6 つの `Show*` は、今の C# の確かめの後、各イベントを `(null…, -1, …, false, "Dialog is not available yet on this build.")` で**同じ呼び出しの中で 1 回**出す（今の C# の確かめの失敗と同じ時点。MD-20〜22 の形）。後から何も来ない |
| Notification | **結果を返すすべての API に仮の経路を足す**。呼び出しごとに受け手を写し、次の `Update` に `UnityMainThreadDispatcher` で 1 回返す。値: 結果の型の API は失敗（`Notification is not available yet on this build.`）、`HasPermission` は false、`GetAuthorizationStatus` は失敗の JSON の結果、一覧は失敗。取り消し・消去・`Initialize` は何もしない（delegate は `Main.cpp` の install が入れる） |

文言は仮のもので、段 3 で各機能を移すときに消える。

### 1.7 テスト

- **定義**: `MacHarnessBuild` が `extraScriptingDefines` に `NTK_MAC_CABI_SWITCHED` を足す。機能を移す段で `NTK_MAC_CABI_2_<FEATURE>` を足す（iOS と同じ形。`Assets` の中なので利用者に配らない）
- **VM のハーネス**:
  - 3-R の記録の手順（`md-*`・`ms-*`・`mc-*`・`mn-*`）は、`NTK_MAC_CABI_SWITCHED && !NTK_MAC_CABI_2_<FEATURE>` の間は組まない（その機能を移したら 2.0.0 の期待で戻す）。段 2 の既定の手順も、その間は Dialog・Share・Notification の手順を外す
  - 足す手順: `cabi-version`（`ntk_version() == 0x020000`、`IsAvailable`）、`cabi-install`（`UNUserNotificationCenter.currentNotificationCenter.delegate` のクラス名を objc の実行時で読み、install が入れた delegate であること。入れない設定では入れていないこと）、`<feature>-unavailable`（1.6 の値を全文で照らし、回数・順・時点も照らす）
  - コールドスタート（`cold-arm` → 世代 2）は Notification を移すまで流せない（予約が「使えない」）。install の起動のきっかけは段 1 で確かめた
- **EditMode と Editor の PlayMode**: `MacCApiDeclarationTests`、`MacXcodeProjectSetup` の判定と `MacMainCppPatch` の書き換え、`MacMinimumVersionCheck` の比べる関数、`MacXcframeworkPinTests` の 2.0.0 の名前
- **層 0**（`verify_unity_mac.sh`）: `.app` の `Contents/Frameworks` に `MacLibrary.framework` と `MacLibraryCApi.framework`（1.x の `UnityMacPlugin.framework` の確かめを替える）、symlink、`codesign --verify --deep --strict`、`Main.cpp` の install の塊と守りの順

## 2. 確かめ

| # | 確かめること | どこで |
|---|---|---|
| V-1 | EditMode、Editor の PlayMode が通り、1.7 のテストが組まれて流れた。iOS・Android の Profile のコンパイルが通る | この Mac |
| V-2 | macOS の書き出し（Mono と IL2CPP）と xcodebuild が通り、口のログで framework 2・リンク 2・Embed 2・`Main.cpp` 1・（IL2CPP）`--linker-flags` 1 | この Mac |
| V-3 | VM のハーネス: `cabi-version`・`cabi-install`・4 機能の `unavailable`、15 と 26 で、Mono と IL2CPP | VM |
| V-4 | 入れない設定で書き出すと、`Main.cpp` の塊 0、`cabi-install` は delegate が入っていない | この Mac と VM |
| V-5 | 最小 macOS を 14.0 にすると止まる（戻す）。Xcode を経由しないビルドが止まる | この Mac |
| V-6 | Append: 同じ出力先に 2 回書き出しても塊・framework・`--linker-flags` が 1 | この Mac |
| V-7 | MU-14: 使い捨てのプロジェクトに `git+file:///<このリポジトリ>?path=Packages/com.jonghyunkim.nativetoolkit#<3-S のコミット>` で入れ、コンパイル、書き出し、framework と symlink と `Main.cpp`、xcodebuild、VM で起動（`cabi-version`） | この Mac と VM |
| V-8 | iOS・Android・Windows のビルドの処理に影響が無い（`PostBuildProcessor` の iOS の部分は 3-S で変えない） | この Mac |
| V-9 | 1.x で書き出したプロジェクトに Append すると口が止める | この Mac |

## 3. コミットの分け方

- 3-S は 1 つのコミットにする（xcframework を替えると旧い宣言はリンクできず、途中で組めない形を作らない）。文書は別のコミット
- その前に、xcframework に関わらない足し物（`MacMinimumVersionCheck` と最小 15.0、`MacMainCppPatch` と判定の純粋な関数とそのテスト）を前のコミットにしてもよい（1.x でも組める。ただし最小 15.0 は 1.x の利用者には変えない: 3-S のコミットで入れる）

## 4. 決めないこと・後で決めること

| もの | どこで |
|---|---|
| 各機能の写し方（MU-7・MU-8、3-R の既知の差分の扱い） | 段 3 の機能ごとの設計 |
| 接頭辞の無い 9 型の改名 | 段 4 |
| native-toolkit への結果の返し | 3-S の終わりに知らせる（計画書の 3 章） |

## 5. 段 4 に送るもの

- 移行ガイド: 1.x で書き出した Xcode のプロジェクトには Append せず、作り直す（口が止める）。macOS は「Create Xcode Project」が要る。最小 macOS は 15.0。Test Runner の macOS の Player のビルドは止まる（段 1）
