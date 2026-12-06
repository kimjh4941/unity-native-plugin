# macOS の C ABI 移行の段 3-S（切り替え）の設計 v2 のレビュー（サブエージェント、2 回目・差分）

- 記録日: 2026-12-02
- 対象: [../designs/2026-12-02-macos-c-abi-3s-switch-design-v2.md](../designs/2026-12-02-macos-c-abi-3s-switch-design-v2.md)（以下「v2」。行番号は v2 の行）。v1 と比べた
- 範囲: (a) 1 回目の指摘（[サブエージェント](2026-12-02-macos-c-abi-3s-switch-design-review-v1-subagent.md) R-1〜R-27、[Codex](2026-12-02-macos-c-abi-3s-switch-design-review-v1-codex.md) C-1〜C-5）が正しく直ったか、(b) v2 で変わった・足された所。変わっていない所は見直していない。ファイルは編集していない。Unity・xcodebuild・tart・ssh・アプリは動かしていない（読むだけ）
- 照らした一次資料: 計画 2c-plan-design-v2（70・125・132〜135・209 行）、段 1 の結果（32・46 行）と `probe-s1/scripts/il2cpp.sh`、パッケージ（`Runtime/macOS/Notification/MacNotificationManager.cs`・`Clipboard/MacClipboardManager.cs`・`Share/MacShareManager.cs`・`Dialog/MacDialogManager.cs`、`Runtime/Common/UnityMainThreadDispatcher.cs`、`Runtime/AssemblyInfo.cs`、`Editor/Build/PreBuildProcessor.cs`・`PostBuildProcessor.cs`・asmdef、`Editor/macOS/MacXcodeProjectFrameworks.cs`、`Plugins/{macOS,iOS,Android}/VERSION.txt`、`Tests/**`）、ハーネス（`MacHarnessBuild.cs`、`MacHarnessMainCppGuard.cs`、`MacHarnessSteps.*.cs`、asmdef）、`scripts/verify_unity_mac.sh`、Build Profiles、段 3-R の項目の表（Dialog v3、Share v4、Clipboard v4）、native-toolkit（`b9eabeb2` の全桁、`NotificationDelegateProxy.swift:32`、`dist/1.15.0/mac` の `MacLibrary` の文字列）
- 分類: A1 = 具体の壊れ方・file:line の根拠・設計の確かめ（V-1〜V-9）で捕まらない、の 3 つがそろうもの。A2 = 確かめで捕まる。B = 抜け。C = 記述

## 要約

| 分類 | 件数 | ID |
|---|---|---|
| A1 | 0 | - |
| A2 | 0 | - |
| B | 4 | R2-1〜R2-4（中心: R2-2） |
| C | 8 | R2-5〜R2-12 |

1 回目の 32 件: 直った 15、直さない理由が妥当 1（R-12）、一部 11（R-2・R-3・R-4・C-4・R-6・R-7・R-9・C-5・R-11・R-19・R-24）、直っていない 5（R-21・R-22・R-23・R-26・R-27。すべて C）。

A1 は無い。Codex の C-1（A1）は Notification について正しく直った。ただし同じ形（`UnityMainThreadDispatcher` が空になるまで回る）は、3-S の後の macOS の Player で Clipboard と Share にも出る（R2-1）。重いのは、Notification の仮の経路で `NotificationOperationCompleted` を出す API の範囲が 1.x と食い違って読めること（R2-2。C-5・R-9 の直しの残り）と、IL2CPP の組み方の手本に挙げた `il2cpp.sh` が、段 1 で誤りの出た順（`GameAssembly` を先に組む）そのものであること（R2-3）。6 章の「R-21〜27（C） 書き方を直した」は事実と合わない（R2-7）。

## 1. 1 回目の指摘の判定

| 指摘 | 判定 | 根拠・残り |
|---|---|---|
| R-1、C-2 | 直った | `.meta` は macOS（`OSXUniversal`）だけ有効（v2 21 行）。`ConfigureMacXcframeworkImporter` と同じ形（`PreBuildProcessor.cs:663-681`、`StandaloneOSX, true` は 675 行）で、引用の行も合う。`Test macOS Profile`（build steps なし）の V-2 で、commit した `.meta` の形も組まれる |
| R-2 | 一部 | (b) は V-2 だけに入った（v2 82 行）。V-3（VM）は Profile を書かず、今の既定は `macOS Profile`（`verify_unity_mac.sh:44`）で、dist の写しの上で流れる。(a)（写しの後に `Plugins/macOS` を HEAD と比べる）は採らず理由も無い。dist が組み直されると、VM の回は commit に無い binary を確かめる形のまま。V-3 の少なくとも 1 回（Mono、15）を `--profile "Test macOS Profile"` にするか、(a) の比べを入れるかを書く |
| R-3 | 一部 | 鍵は足した（v2 22 行）が値が短い `b9eabeb2`。iOS・Android は全桁（`Plugins/iOS/VERSION.txt:42`、`Plugins/Android/VERSION.txt:41`）で、R-3 の案も全桁。R2-6 |
| R-4、C-4 | 一部 | `--backend` は足した（v2 73 行）。組み方は「段 1 の `il2cpp.sh` の形で `xcodebuild -scheme <product> -derivedDataPath`」だが、`il2cpp.sh:21-23` は `GameAssembly` の scheme を先に組んでからアプリの scheme を組む形で、段 1 の結果 32 行の「`.o.tmp` の名前の変更の誤り」が出た順そのもの。R2-3 |
| R-5 | 直った | 「`GameAssembly.xcodeproj` を除いて 1 つ」と EditMode のテスト（v2 31・75 行）。今の投げる所は `MacXcodeProjectFrameworks.cs:48-56`（v2 の「51〜56 行」は判定の行で、合っている） |
| R-6 | 一部 | (c) 道の空白は V-2 に入った。(a) は「arm64 だけであること」を合格の条件にした（v2 73・82 行）が、段 1 の問い（アーキテクチャの設定によるか、Intel の Mac で動くか。段 1 の結果 46 行）に答えていない（R2-4）。(b) `LC_RPATH` は見るが期待の値が無く（R2-5）、IL2CPP で入れない設定の回（R-6 (b) の後半）は V-4 に無い |
| R-7 | 一部 | (a) pre と post を分け、pre は -100（v2 29 行）、(b) `BuildFailedException` に包む、(c) V-5 で「写しの前に止まる」は直った。(d)（「Create Xcode Project」を API で切るか Profile の `m_CreateXcodeProject` で切るか）は書かれていない。なお「post は `PostBuildProcessor` より後」は、`PostBuildProcessor` が `[PostProcessBuild]`（`PostBuildProcessor.cs:37`）で、しかも build steps の定義があるときだけ組まれ（`NativeToolkit.BuildProcessors.Editor.asmdef` の `defineConstraints`）、macOS の部分は 3-S で消すので、意味を持たない（害はない） |
| R-8、C-3 | 直った | メニューも framework・`Main.cpp`・IL2CPP の `--linker-flags` を呼ぶ（v2 34 行）。1.x の参照の確かめは「メニューで 1.x の書き出しに入れる場合」と書き直し、V-9 もメニュー（v2 89 行）。メニューの `MacFrameworkPatcher` は define の制約の無い `NativeToolkit.BuildTools.Editor` にあり、利用者にも届く |
| R-9、C-5 | 一部 | 12 の API・番号 -1・文言・受け手ごとの 1 回は入った（v2 62 行）。ただし「受け手 → `NotificationOperationCompleted`」「受け手が無くてもイベントは 1 回」を 12 の API すべてに読める書き方で、1.x と食い違う。R2-2 |
| R-10 | 直った | `ValidateDialogOptions` の結果を見る、null の要素の確かめを外に出す、失敗は 1 回だけ（v2 61 行）。外に出したときの文の保ち方は R2-9 |
| R-11 | 一部 | 残す項目の一覧（v2 70 行）は項目の表と合う（MD-20・21・21b・22・25、MS-20・21・22・26、MC-13・41・46・47 はどれも「同じ（C#）」。Clipboard は引数の確かめがプラットフォームより前: `MacClipboardManager.cs:733-756`）。ただし同じく「同じ（C#）」の MC-48（破棄の後の `Read` → 9004。Clipboard 表 v4 97 行）が抜けている。R2-10 |
| R-12 | 直さない理由が妥当 | 3-S の宣言は `ntk_version` だけで、型の照合は宣言を足す段で（v2 46 行、4 章）。iOS も署名の照合は後の段で足した。4 章に行き先がある |
| R-13 | 直った | ソースの文字の照合（v2 45 行）。数え方の書き方は R2-8 |
| R-14 | 直った | `.0` を補う、空・読めない値は止める、-100、V-5 で Player Settings と Profile の両方（v2 51・85 行） |
| R-15 | 直った | `Test macOS SkipInstall Profile` と `--profile`（v2 74 行）。Profile の `m_ScriptingDefines` は iOS（`Test iOS SkipInstall Profile.asset:27-28`）と同じ形。ハーネスの守り（`MacHarnessMainCppGuard.cs:57-58`）は install の塊が無いと `PlayerMain` の行の前に入り、層 0 の順の確かめ（`verify_unity_mac.sh:428-435`）も `i < 0` を許すので、入れない設定でも通る。R-15 の案の「V-4 で `cabi-version` も」は入っていない（小さい） |
| R-16 | 直った | クラス名と読み方（v2 71 行）。`NotificationDelegateProxy.swift:32` は `final class NotificationDelegateProxy`（`@objc` の名前なし）、dist の `MacLibrary` の中に `_TtC10MacLibrary25NotificationDelegateProxy` の文字列があることを確かめた |
| R-17 | 直った | `InternalsVisibleTo("NativeToolkit.MacHarness")`（v2 41 行）。ハーネスの asmdef の名前は `NativeToolkit.MacHarness` で合う |
| R-18 | 直った | V-7 は 10 秒後の生存とクラッシュの記録で見る（v2 87 行）。同じ bundle id の別のコピー（F-16）は書かれていないが、使い捨てのプロジェクトはハーネスと別の id になるので小さい |
| R-19 | 一部 | 5 章に (a)〜(e) の事実は入った。(b)（Windows の Editor で組むと framework の無いアプリが黙ってできる）は「macOS の Editor で組むこと」とだけあり、R-19 の案の「止めるか警告か」は決めていない |
| R-20 | 直った | 2 つの例外を false にして 1 回 `LogWarning`（v2 40 行）。v1 にあった「版が食い違えば 1 回 `LogWarning`」が消えた（R2-12） |
| R-21 | 直っていない | 公開の delegate 型と使われなくなるイベント（`NotificationActionReceived`・`NotificationTextInputActionReceived`、`MacNotificationManager.cs:61-64`）を残し CS0067 を抑える、が v2 に無い。R2-7 |
| R-22 | 直っていない | 時点は「次の `Update` で 1 回」のまま（v2 59〜62 行）。R2-7 |
| R-23 | 直っていない | Clipboard・Share の文を全文で書いていない。Player の上では事実と違う文（`MacClipboardManager.cs:668-669` の `… is only available on a macOS Standalone player.`、`MacShareManager.cs:150, 200`）になることの注も無い。R2-7 |
| R-24 | 一部 | V-8 の古い括弧は消えた。`PostBuildProcessor` を消すか残すか、`MacXcodeProjectFrameworks.cs:20-21`・`MacFrameworkPatcher.cs:13-16` の説明の直しは書かれていない（`VERSION.txt` の頭は v2 22 行で直す） |
| R-25 | 直った | 前のコミットから最小の確かめを外し、「最小 15.0 と口の有効化は 3-S のコミットで」（v2 94 行） |
| R-26 | 直っていない | VM の確かめがコミットの後になること（`verify_unity_mac.sh:389-390`）と、直しのコミットの扱いが 3 章に無い。R2-7 |
| R-27 | 直っていない | 層 0 に pbxproj の数と `otool -L`（計画 125 行）が無い（v2 73 行）。R2-7 |
| C-1 | 直った（Notification） | Manager の待ち行列で、`Update` の初めに取り出した分だけを返す（v2 62 行）。根拠の `UnityMainThreadDispatcher.cs:55-61`（`while` は 59 行、`Dequeue().Invoke()` は 61 行）も正しく、`MacNotificationManager` は MonoBehaviour（18 行）で `Instance` が GameObject を作る（37〜49 行）ので `Update` を持てる。再入の確かめも 1.7 と V-3 に入った。同じ形が Clipboard・Share に残る: R2-1 |

## 2. 新しい指摘

| # | 区分 | 内容 | 根拠 | 直し方の案 |
|---|---|---|---|---|
| R2-1 | B | **C-1 の形が Clipboard と Share に残る**。3-S の後の macOS の Player では、Clipboard の全呼び出しが `DispatchRejectedResult`（`dispatcher.Enqueue`）に、Share の全呼び出しが `FireShareResult`（`UnityMainThreadDispatcher.Instance.Enqueue`）に落ちる。受け手の中で同じ API を呼び直すと、`UnityMainThreadDispatcher.Update` の `while` が足された物も同じ回で流すので、C-1 と同じく `Update` から戻らない。1.x の Player では成功の経路はネイティブの完了を経たので、この形は引数の誤りなどの断りの時だけだった。3-S は全呼び出しを断りにする。V-3 の `clipboard-unavailable`・`share-unavailable` は単発の呼び出しだけで、再入を照らさない。Editor の経路では今も同じ形（既存）なので、A1 にはしない | `UnityMainThreadDispatcher.cs:59-61`、`MacClipboardManager.cs:584-598`（`DispatchRejectedResult`）・`:748-756`（プラットフォームの断り）、`MacShareManager.cs:224-238`、v2 59・60・71 行 | C-1 と同じ扱いにするか（Manager の待ち行列。共有の dispatcher は他の OS に効くので触らない）、「既存の Editor の経路と同じで、段 3 で各機能を移すと消える」と理由を書いて残すかを 1.6 に書く。残すなら 5 章にも |
| R2-2 | B（中心） | **`NotificationOperationCompleted` を出す API の範囲が 1.x と食い違って読める**。v2 62 行は 12 の API を並べた後に「順は 1.x と同じ『受け手 → `NotificationOperationCompleted`』…受け手が無い呼び出しでも `NotificationOperationCompleted` は 1 回来る」と書く。1.x でイベントを出すのは SimpleCallback の 8 つ（`RequestPermission`・`OpenSettings`・`Show`・`Schedule`・`Update`・`SetBadgeCount`・`RegisterCategory`・`RemoveCategory`）だけで、`HasPermission`（bool）と JSON の 3 つ（`GetAuthorizationStatus`・`GetScheduled`・`GetDelivered`）は受け手だけ。イベントの型は `MacNotificationResult` で、bool や JSON の結果は載らない。また受け手を省けるのは 8 つだけ（他の 4 つの `onResult` は必須の引数）。`notification-unavailable` の期待はこの行から書くので、12 すべてにイベントを出す実装と期待がそろって通ってしまい、V-3 では捕まらない | `MacNotificationManager.cs:55-58`（イベントの説明は 8 つ）、`:415-416` ほか 8 つの `On*Result`（`:437-438`〜`:569-570`）、`:580-591`・`:601-612`・`:622-633`・`:643-651`（イベントなし）、`:246-393`（受け手の省略は `?` の付く 8 つ）、Codex C-5 の案（「SimpleCallback 系は」） | 行を 2 つに分ける: 8 つは「受け手 → イベント」を各 1 回、受け手を省いてもイベント 1 回。4 つは受け手だけ 1 回（`HasPermission` は false、JSON は `Failure(<操作>, -1, 文)`、`Json` は null）。`HasPermission` の操作名の定数が無いことも書く |
| R2-3 | B | **IL2CPP の組み方の手本が、段 1 で誤りの出た順**。v2 73 行は「段 1 の `il2cpp.sh` の形で `xcodebuild -scheme <product> -derivedDataPath`」とするが、`il2cpp.sh` は 21 行で `GameAssembly` の scheme を先に組み、23 行で同じ `-derivedDataPath` でアプリの scheme を組む。段 1 の結果は、この順で「アプリの scheme が `GameAssembly` をもう一度組み、`.o.tmp` の名前の変更の誤り」が出たと記録し、組み方を 3-S に送った。アプリの scheme だけで組む形は段 1 でも流していない。V-2 で失敗は出る（A2 相当）が、設計として決まっていない。あわせて、`-derivedDataPath` で組むと `.app` は `<dd>/Build/Products/Release/` にでき（`il2cpp.sh:27`）、今のスクリプトの `APP="$EXPORT/build/Release/$PRODUCT.app"`（`verify_unity_mac.sh:413`、`SYMROOT` 前提）と合わない | `probe-s1/scripts/il2cpp.sh:21-23, 27`、段 1 の結果 32 行、`verify_unity_mac.sh:407-413`、v2 73 行 | 「アプリの scheme だけを組む（`GameAssembly` を先に組まない）」と明記し、それで誤りが出たときの次の手（並列を切る `-parallelizeTargets` なし、`-jobs 1` など）か、IL2CPP を 3-E に送る逃げ道を書く。`.app` の場所の扱いもスクリプトの変更に入れる |
| R2-4 | B | **「IL2CPP は arm64 だけ」を合格の条件にした**（v2 73・82 行）。段 1 の申し送りは「arm64 だけなのは Player Settings の macOS のアーキテクチャの設定によるかを 3-S で見る」で、答えは出ていない。`macOS Profile`・`Test macOS Profile` は `platformArchitecture: {}` で設定を持たず、配る xcframework は `macos-arm64_x86_64`（計画 F-2）。既定のまま arm64 だけになるなら、IL2CPP の利用者のアプリは Intel の Mac で起動しない（1.x と違う見込み）が、5 章の移行の注にも無い。問いを確かめずに今の結果を期待にすると、設定で直せる差を固定してしまう | 段 1 の結果 46 行、計画 31 行（F-2）、`macOS Profile.asset:871`・`Test macOS Profile.asset:851`（`platformArchitecture: {}`）、v2 73・82・104〜110 行 | V-2 の IL2CPP で `UserBuildSettings.architecture`（か Profile の値）を記録し、Universal にした回の `lipo -info` も 1 回取る。arm64 だけを受け入れるなら 5 章に「IL2CPP は既定で Apple silicon だけ」と書く |
| R2-5 | C | V-2・層 0 の「`GameAssembly.dylib` の `LC_RPATH`」に期待の値が無い。計画 70 行は「`GameAssembly` に `LC_RPATH` が無くても解けた（G-7）ことを確かめ直す」で、期待は「無い、かつ起動できる」 | 計画 70 行、`il2cpp.sh:31`、v2 73・82 行 | 「`LC_RPATH` は無い（記録）、V-3 の IL2CPP で起動する」と書く |
| R2-6 | C | `verified_native_toolkit_commit: b9eabeb2` は 8 桁。iOS・Android は 40 桁で、鍵の説明を頭のコメントに持つ。全桁は `b9eabeb2bf371f5aea01011bf7eebf745d4f797e`（native-toolkit で確かめた） | `Plugins/iOS/VERSION.txt:29, 42`、`Plugins/Android/VERSION.txt:18, 41`、v2 22 行 | 全桁にし、頭のコメントに鍵の説明を足す |
| R2-7 | C | 6 章の「R-21〜27（C） 書き方を直した」が事実と合わない。R-21・R-22・R-23・R-26・R-27 は v2 に跡が無く、R-24 は一部（1 章の表） | v2 137 行、1 章の表 | 直すか、直さない理由を 6 章に書く。特に R-23（全文）は `<feature>-unavailable` の期待を書くのに要る |
| R2-8 | C | ソースの文字の照合（v2 45 行）の「`DllImport(` の行を数え、`ntk_` で始まる名前のもの以外が 0」は、名前が `DllImport` の行に無い形（属性の次の行の `static extern … <名前>(`）を考えていない。`EntryPoint =` を使う形もありうる | `MacClipboardManager.cs:243-244`、`MacShareManager.cs:63-64`、v2 45 行 | 「属性と次の `extern` の宣言を組にして名前（`EntryPoint` があればその値）を取る」と書く。名前空間の絞りは R-13 の案どおり `…Runtime.macOS.`（点まで）か、そのものとの一致に |
| R2-9 | C | Dialog の null の要素の確かめを「外に出す」（v2 61 行）と、MD-25 の文（`Internal error: Value cannot be null.`〈改行〉`Parameter name: allowedContentTypes[1] is null.`）が変わりうる。今の文はマーシャリングの `catch` が `Internal error: ` を付けたもの。MD-25 は残す項目なので V-3 で出る | `MacDialogManager.cs:423-425, 483-495`、Dialog 表 v3 86 行、v2 61・70 行 | 「文は今のまま（`Internal error: ` + `ArgumentNullException` の文）」と書く |
| R2-10 | C | 残す C# の確かめの一覧（v2 70 行）に MC-48（破棄の後の `Read` → 9004。「その回の最後に流す」）が無い。破棄の確かめもプラットフォームより前（`MacClipboardManager.cs:721-729`） | Clipboard 表 v4 97 行、v2 70 行 | MC-48 を足すか、外す理由を書く |
| R2-11 | C | 「Editor の PlayMode で Notification の仮の経路の待ち行列」（v2 75 行）は、そのままでは組めない見込み。`MacNotificationManager` は `#if UNITY_STANDALONE_OSX`（3 行）で、仮の経路は「macOS の Player」だけ（今の API は `Application.platform != OSXPlayer` で戻る。250 行ほか）。Clipboard の `BridgeAvailableOverrideForTests` のような口が要る。再入の形そのものは V-3 で照らすので重くはない | `MacNotificationManager.cs:3, 250`、`MacClipboardManager.cs:562-571`、v2 62・75 行 | 待ち行列を純粋なクラスにして EditMode で確かめるか、テスト用の口を書く |
| R2-12 | C | v1 の「`ntk_version` の版が食い違えば 1 回だけ `LogWarning`」が v2 で消えた（例外の時だけ `LogWarning`）。意図して消したかが分からない | v1 36 行、v2 40 行 | 版の食い違い（メジャーが 2 でない）でも 1 回 `LogWarning` を出すかを書く |

## 3. 確かめて問題が無かったこと（v2 で変わった所）

- `InternalsVisibleTo("NativeToolkit.MacHarness")` は、ハーネスの asmdef の名前（`NativeToolkit.MacHarness`、`UNITY_EDITOR || NTK_MAC_HARNESS`）と合う。既存の `Runtime/AssemblyInfo.cs` は 2 つのテストのアセンブリだけ
- `Test macOS Profile` は `scriptingDefineSymbols: Standalone:`（空）で `PreBuildProcessor`（`NativeToolkit.BuildProcessors.Editor`、`NATIVETOOLKIT_ENABLE_BUILD_STEPS` の制約）が組まれず、`macOSTargetOSVersion: 15.0`、`m_CreateXcodeProject: 1`。dist を写さない形の V-2 に使える
- 段 3-R の残す項目（MD-20・21・21b・22・25、MS-20・21・22・26、MC-13・41・46・47）は、どれもハーネスの手順が別（`md-20` ほか、`MacHarnessSteps.Dialog.cs:77-86`、`MacHarnessSteps.Share.cs:53-59`）で、手順ごとに残せる
- Clipboard の確かめの順（主スレッド → 破棄 → 引数 → プラットフォーム。`MacClipboardManager.cs:710-756`）なので、MC-13（9007）・MC-46（9003）・MC-47（9005）は 3-S の後も同じ値になる
- `_TtC10MacLibrary25NotificationDelegateProxy` は名前の長さ（10・25）も合い、dist の `MacLibrary` に実在する
- メニュー（`MacFrameworkPatcher`・`MacConfigureProjectWindow`）は `NativeToolkit.BuildTools.Editor`（define の制約なし。`NativeToolkit.Editor` の internal が見える）にあり、口の処理を呼べる
- 入れない設定の回でも、ハーネスの VM の守りは `PlayerMain` の前に入り（`MacHarnessMainCppGuard.cs:57-58`）、層 0 の順の確かめも通る（`verify_unity_mac.sh:434`）
- V-1 の「`MacCApiDeclarationTests` が iOS の Profile でも通る」は、宣言のファイルが `UNITY_STANDALONE_OSX || UNITY_EDITOR` で、ヘッダーはパッケージの `Plugins/macOS` から読むので成り立つ
