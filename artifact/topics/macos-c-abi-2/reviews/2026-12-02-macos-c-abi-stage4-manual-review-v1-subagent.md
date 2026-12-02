# macOS の段 4 のマニュアル（1.15.0 の macOS の部分）v1 のレビュー（サブエージェント）

- 対象: `030f55a`（`git diff 35c9185 030f55a -- manual/1.15.0`）。ja を全部、en・ko は index・dialog・notification の要所を見本で照らした
- 照らしたもの: `git show 1.14.0:<path>`（1.14.0 の Runtime と Editor）、今の `Packages/com.jonghyunkim.nativetoolkit`（`Runtime/macOS/*`、`Editor/macOS/*`、`Runtime/UI/macOS/*/*ExampleController.cs`、`Plugins/macOS/VERSION.txt` と C ABI の `Notification.h`）、`Assets/Settings/Build Profiles/macOS Profile.asset`、4 機能の設計（dialog・share・notification の cabi-design-v3、clipboard の v5）の 3 章と「段 4 に送るもの」、4 機能の cabi の結果、`artifact/topics/macos-c-abi-2/results/`（3s-switch・3e・stage4-rename・stage4-matrix）、3-S の設計 v3 の 5 章、改名の設計 v3 の 5 章、段 4 の計画 v1、native-toolkit の `NotificationDelegateRouter.swift`・`NotificationDelegateProxy.swift`（読むだけ）
- しなかったこと: Unity の起動、VM、ビルド。`Runtime.Share`・`Runtime.Clipboard` の目印の型は足される前提で読んだ（依頼のとおり）
- 分類: A1 = 開発者のアプリやビルドを壊す・誤動作させる誤り／A2 = 同じことが起きにくい道で起きる／B = 大事な抜け・誤解を招く／C = 書き方

## 確かめて問題が無かったこと

| 観点 | 確かめたこと | 結果 |
|---|---|---|
| 公開 API | 1.14.0 の `Runtime/{Clipboard,Share,Dialog,Notification,Common}` の公開の型名と、今の `Runtime/macOS`・`Runtime/Common` を突き合わせた。消えた公開の型は `DialogButton`・`DialogOptions`・`DialogButtonsWrapper`・`IconConfiguration`・4 つのペイロード・`LocationTriggerPayload`・`MacShareJsonBuilder`・`MacClipboardJsonBuilder` だけ。4 つの Manager の公開メンバーは 1.14.0 と同じ（`ShowDialog` の引数の型名だけが変わる） | index・各ページの一覧と合う |
| 型の名前の表 | dialog の 3 行、notification の 5 行を `MacDialogTypes.cs`・`MacIconConfiguration.cs`・`MacNotificationContentPayloads.cs` の `[MovedFrom]` と照らした。欄・既定値・コンストラクターも同じ | 合う |
| 古い名前空間 | `Runtime/Dialog/MacDialogLegacyNamespace.cs`・`Runtime/Notification/MacNotificationLegacyNamespace.cs`（`#if` なし）、`Runtime.Common` は `UnityMainThreadDispatcher` で残る | 「残る」は合う（Share・Clipboard は依頼のとおり前提） |
| 他 OS で使っていたか | 1.14.0 の iOS・Android・Windows のコードは改名した 7 型を使っていない | 他 OS の利用者は壊れない |
| Dialog の文言 | エラーの表の全行を `MacDialogCApi.cs`（`CheckOptions`・`CheckAlert`・`CheckPanel`・`NativeUnavailableMessage`・`EntryFailureMessage`・`CompletionFailureMessage`）と照らした。「タイトルのあるボタンが無い」は `ShowDialog` の `shown.Length == 0` で `NoButtons` | 合う（R-14 の 1 つを除く） |
| Dialog の動作の違い | 設計 v3 の 3 章の既知の差分（MD-4b・4c、MD-9・9p、F-5、ヘルプの抑止、同じフレームの順、colors の null、未定義の enum、MD-21b、MD-23、MD-24、MD-30、MD-31・32、abortModal、Editor）はすべて表にある。null の要素の `buttons` は `ShownButtons` が落とす。空の `directoryPath` は `AllocDirectory` で NULL（MD-26 の 2.0.0 の入口の拒みを C# が避ける） | 向き・中身とも合う |
| Dialog のコメントの直し | `fileCount` などの `-1`、`directoryURL` の null は `ToOpenPanelArgs`・`ToSavePanelArgs` と合う。`helpButtonPressed` の引数は 1.14.0 のイベントにもあった（1.14.0 のマニュアルの例が漏らしていた） | 合う |
| Share の文言 | 2 つの表の 1.15.0 の列を `MacShareCApi.CompletionFailureMessage` ほかと照らした。`NOT_FOREGROUND` が `Share` では `No key window…`、`ShareViaService` では `The app is not in the foreground.` | 合う |
| Share の動作の違い | 設計 v3 の 3 章の既知の差分は全部ある（MS-11 系、11b、11e、16、16b、報告しないサービス、しまった窓、modal、U+0000、整える項目の警告） | 合う |
| Notification の文言 | `MacNotificationCApi.Message`（1001〜1205、1999）と `UnavailableMessage`（-1）。Editor の -1 は次のフレーム（`EnqueueDecided`）、`HasPermission` は false | 合う |
| Notification の install | `MacMainCppPatch`（`return PlayerMain(argc, argv);` の直前、印で囲む）、`MacXcodeProjectSetup`（`NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL` で足さず、前の塊を外す）、`Initialize()`（主スレッドで install と受け手）、`Awake`（受け手だけ）。受け手が無い間の応答は 32 件まで（`Notification.h`）。購読は `Instance` の直後で間に合う（届けるのは `EnqueueArrived` で次のフレーム） | 合う |
| Clipboard の文言 | 1.15.0 の `Message` の表を `MacClipboardCApi.cs` 369〜388 行と `MacClipboardManager.UndefinedPatternMessage` と照らした。`READ_NOT_ALLOWED`→1514。1301 を返す道は無い | 合う |
| Clipboard の動作の違い | 設計 v5 の 3 章の既知の差分（67587→1514、未定義のパターン 9005、固定の文言、名前の U+0000、絞りの U+0000、同じフレームの再開始） | 合う |
| 要件（Editor の処理） | 最小 15.0（`MacMinimumVersionCheck`、主の版だけなら `.0`、読めない値も止まる）、Create Xcode Project（`MacXcodeProjectRequirement`、`UNITY_EDITOR_OSX`）、2 つの xcframework のリンクと埋め込み、`Main.cpp`、IL2CPP の `--linker-flags`、1.x を参照する pbxproj で止まる（`LegacyProblem`） | 合う（R-3 の Windows を除く） |
| 署名・Hardened Runtime | 3-E の結果の 2 章の 3 点と同じ中身 | 合う |
| サンプルの手順 | `macOS Profile.asset` は `m_CreateXcodeProject: 1`、`macOSTargetOSVersion: 15.0` | 合う |
| コードの例 | dialog の `MacDialogButton(title: "Cancel", keyEquivalent: "\u001b")`・`defaultFileName = "default.txt"`、notification の `MacNotificationContentPayload`・`MacTimeIntervalTriggerPayload`・`MacCalendarTriggerPayload`、share・clipboard の `using …macOS.<Feature>` を `*ExampleController.cs` と照らした | 合う |
| アンカー | ja・en・ko の目次と、index から各ページの `#1150-での変更`・`#changes-in-1150`・`#1150-변경-사항`、`index.ja.md#macos-の要件` などを見出しから計算して照らした。今回足した・直したリンクはすべて解ける（目次の notification の番号の付け直しも合う） | 合う |
| en・ko | index の要件、dialog の表と文言、notification の install・1002・SKIP の段落を見本で比べた | 意味のずれは見つからない |

## 指摘

### R-1（A2）notification.ja.md:1525 — SKIP の定義のとき、`Initialize()` を呼ぶまで前面での通知のバナーが出なくなることを書いていない

- 問題: SKIP の段落は「`Initialize()` を呼ぶまで `NotificationActionReceived` と `NotificationTextInputActionReceived` が発生しない」とだけ書き、`Initialize()` を呼ぶ時点を「このパッケージで通知のクリックを受け取る時点になったら」としている。読み手は「クリックのイベントを使わないなら `Initialize()` は要らない」と取る。だが、`UNUserNotificationCenter` に delegate が無いと、アプリが前面にある間に出した通知は表示されない（Apple の決まり）。1.14.0 は `Awake` の `Initialize()` が毎回 delegate を入れていたので、前面でもバナーが出た。SKIP を付けて `Initialize()` を呼ばない（または遅く呼ぶ）アプリは、`ShowNotification` が成功を返すのに、前面では何も出ない。ほかの通知のパッケージと併用しない形で起きる。
- 根拠: native-toolkit の `NotificationDelegateProxy.swift:42` の `libraryPresentationOptions: [.list, .banner, .sound, .badge]` と `NotificationDelegateRouter.swift:190-212`（このパッケージの通知の `willPresent` はライブラリが決める）。`MacNotificationManager.cs:110-126`（1.15.0 の `Awake` は受け手だけ）、1.14.0 の `MacNotificationManager.cs:199-214`（`Awake` が `Initialize()`）。
- 直し: SKIP の段落に「`Initialize()` を呼ぶまで（ほかの delegate が無ければ）アプリが前面にある間の通知は表示されません。通知を出す前に呼んでください」を足し、呼ぶ時点を「通知を出す前、またはクリックを受け取る前」にする。確かめていないなら「見込み」と書く。

### R-2（A2）notification.ja.md:1426・1494 — 「1.14.0 と同じ規則で読みます」「その読み方は変わらない」は、設計 v3 の 3 章の既知の差分と食い違う

- 問題: 冒頭と「変わらないもの」は、JSON の読み方が 1.14.0 と同じと言い切る。設計 v3 の 3 章は「JSON の読みの境界（BOM、64 段を超える入れ子、使わないキーの読めない数、int32 を超える整数）: 1.x は読めた → 1301・1101・1102 になりうる」と「題・本文の長さが Swift と C# で数え方の違う文字で上限を超え、trigger か権限も誤り: 1101 → 1102 か 1002 が先」を既知の差分にしている。`MacNotificationJsonBuilder` を使わず手で組んだ JSON（BOM の付いたファイルから読んだ JSON など）を渡すアプリは、1.15.0 で通知が出なくなる。表にも無い。
- 根拠: `artifact/macos/notification/designs/2026-12-02-macos-notification-cabi-design-v3.md` の 3 章の末尾 3 行（「JSON の読みの境界」「題・本文の長さ」）。
- 直し: 冒頭を「`MacNotificationJsonBuilder` が書き出す JSON は 1.14.0 と同じ規則で読みます」に狭め、動作の違いの表に「BOM で始まる JSON、64 段を超える入れ子、使わないキーの読めない数、int32 を超える整数 | 読めた | 1301・1101・1102 になることがある（確かめていません）」を足す。「変わらないもの」の「その読み方」も Builder の JSON に限る。

### R-3（B）index.ja.md:46-47 と各ページの共通の破壊的変更 — Windows の Editor では Create Xcode Project の確かめが走らず、ビルドは止まらない

- 問題: 「無効のままだと、ビルドは最初にメッセージを出して止まります」は macOS の Editor でだけ正しい（`MacXcodeProjectRequirement` は `#if UNITY_EDITOR_OSX` の中）。Windows の Editor からの macOS のビルドは止まらず、`.app` ができ、起動はするが 4 機能はすべて「使えない」の失敗（Dialog は `the native library is not available.`、Notification は -1 など）になる。47 行は「ネイティブライブラリの入っていないプロジェクトになります」と書くが、Windows の Editor は Xcode プロジェクトを書き出さず、できるのはアプリ。CI を Windows で回す利用者が、壊れたアプリを黙って出荷しうる。
- 根拠: `Editor/macOS/MacXcodeProjectSetup.cs:3`（`#if UNITY_EDITOR_OSX`）と 26-38 行、`MacMinimumVersionCheck.cs`（こちらは `#if` なしで Windows でも走る）、`Runtime/macOS/Common/MacNativeToolkitCApi.cs:51-62`（見つからなければ警告を出して使えない扱い）。3-S の設計 v3 の 5 章「Windows の Editor から macOS を組むと口が動かず、framework の無いアプリになる」。
- 直し: 47 行を「Windows の Editor でビルドしても止まりませんが、できるアプリにはネイティブライブラリが入っておらず、macOS の機能はすべて『使えない』の失敗になります」にする。46 行と共通の破壊的変更の「止まります」に「（macOS の Editor で）」を足す。

### R-4（B）notification.ja.md:794-797 ほか — 1.15.0 のマニュアルの中の古い節が「macOS の型は移っていない」「古い型は macOS 用に残る」と言い、改名の設計 v3 の R-9 を書いていない

- 問題: 1.14.0 の iOS の節（notification.ja.md:796-797）は「古い型は macOS 用にそのまま残っています」「名前が変わった 5 つの型には `[MovedFrom]` がありません（古い型が macOS 用に残っているため）。古い型として保存したデータは、新しい型には移りません」と言う。1.15.0 では古い型は無く、古い名前で保存した値は `Mac*` の型として読まれ（`LocationTriggerPayload` は消えたので読めない）、iOS の `Ios*` には移らない。改名の設計 v3 の 5 章はこれを「iOS の移行ガイドにも」書くよう送っているが、どこにも無い。1.13.0 以前から 1.15.0 へ上げる iOS の利用者は、この節に従っても `[SerializeReference]` の iOS の値が `Mac*` の値に化けることを知らない。同じく dialog.ja.md:38・513、notification.ja.md:72・794、share.ja.md:72・550、clipboard.ja.md:125・685 の「macOS のコードの行はそのままにしてください（型は移っていません）」は、1.15.0 の版では誤り。
- 根拠: `artifact/topics/macos-c-abi-2/designs/2026-12-02-macos-c-abi-stage4-rename-design-v3.md` の 5 章（R-9）、`MacNotificationContentPayloads.cs` の 4 つの `[MovedFrom(false, … "Runtime.Notification", …)]`。
- 直し: 古い節の該当の文の後に「（1.15.0 で macOS の型も移りました: [1.15.0 での変更](#1150-での変更)）」を足す。notification の 1.14.0 の節の 797 行に「1.15.0 から、古い名前で保存した値は `MacNotification*` の型として読まれます（iOS の型にはなりません）。`LocationTriggerPayload` の値は読めません」を足す。

### R-5（B）clipboard.ja.md:2184 — 「追いつきは 1 件にまとまります」と 1.14.0 のマニュアルの「まとめられません」を、違いとしても誤りの訂正としても書いていない

- 問題: 1.14.0 のマニュアルは「追いつきは 1 件にまとめられません。…3 件のイベントが届きます。クリップボード履歴のような機能でも取りこぼしません」と約束していた。1.15.0 は逆を書くが、「1.14.0 との動作の違い」の表に無く、変更の理由も無い。1.14.0 の記述に頼って履歴の機能を作った開発者は、取りこぼしに気づかない。記録では、VM の 1.x も 1 回（MC-31、1.x の出荷物のコードも復帰で 1 回比べる）なので動作は変わっておらず、1.14.0 の記述が誤り（実機 5.4 の 2 回の記録とは食い違ったまま）。
- 根拠: clipboard の設計 v5 の 3 章「MC-31 | 1 回 | 1 回（F-9） | 同じ」、VM の項目の表 v5 の 76・150・273 行、`artifact/macos/clipboard/results/2026-09-05-macos-clipboard-implementation-feature-result-v4/v5` の 5.4。
- 直し: 1.15.0 での変更の節に「1.14.0 のマニュアルは追いつきが 1 件にまとまらないと書いていましたが、誤りでした。1.14.0 も 1 件です（macOS 15・26 の VM で確かめました）」を足す。

### R-6（B）index.ja.md:46 — Create Xcode Project が要ることで、Test Runner の macOS の Player のテストが組めなくなることを書いていない

- 問題: 3-S の設計 v3 の 5 章は移行の注に「Test Runner の macOS の Player のビルドは止まる」を送っている。マニュアルにはこれが無い。Create Xcode Project を切れば `MacXcodeProjectRequirement` で止まり、入れれば Test Runner が走らせられる `.app` ができない。CI で macOS の Player の PlayMode テストを回している利用者は、更新した途端に CI が落ちる。
- 根拠: `artifact/topics/macos-c-abi-2/designs/2026-12-02-macos-c-abi-3s-switch-design-v3.md` の 5 章の最後の行。`MacXcodeProjectSetup.cs:26-38`。
- 直し: macOS の要件の Create Xcode Project の項に「Unity Test Framework の macOS の Player でのテスト（Run on macOS Player）は、このパッケージを入れたプロジェクトではビルドが止まります」を足す。

### R-7（B）index.ja.md:53 — 「Unity: 6000.0 以降」を macOS の C ABI で確かめていない

- 問題: 通しの表の G-3 は「Unity 6000.0（package の最小）は macOS の C ABI では流していない」で、項目 6（6000.0.44f1 の使い捨てのプロジェクトでの書き出しと起動）は記録が無い。段 1 で 6000.0 の il2cpp の書き方（`"$IL2CPP" --compile-cpp …` を直に、アーキテクチャごと）を見ただけで、4 機能の入った形のコンパイル・書き出し・起動は無い。Android の要件は版を細かく書いているのに、macOS は確かめていない最小をそのまま書いている。
- 根拠: `artifact/topics/macos-c-abi-2/results/2026-12-02-macos-c-abi-stage4-matrix-v1.md` の 3 章の G-3、段 4 の計画 v1 の項目 6。
- 直し: リリースまでに G-3 を流して記録するか、流せないなら「6000.0 以降（macOS は 6000.4.2f1 で確かめました）」のように確かめた版を書く。

### R-8（C）index.ja.md:52 — アーキテクチャの項は、Intel のアプリを動かしていないことを書いていない

- 問題: 「アプリのアーキテクチャは Build Profile の Architecture に従います」は、`401c783` の build-only（x86_64 の Mono・IL2CPP）で裏づけられる。ただし G-2（Rosetta での全項目）はまだ埋まっておらず、Intel のアプリと Universal の書き出しは動かしていない。サンプルの `macOS Profile` は `m_Architecture: 1`（Apple silicon だけ）なので、そのまま組むと Intel の Mac では動かないことも書いていない（3-S の設計 v3 の 5 章が送った R2-4）。
- 直し: 「Intel の Mac で動かすには Architecture を Intel か Universal にしてください。サンプルの macOS Profile は Apple silicon だけです。Intel での動作は確かめていません」を足す。

### R-9（C）各ページの共通の破壊的変更「1.14.0 で書き出した Xcode プロジェクトには追加の書き出し（Append）ができません。…新しいフォルダーに書き出してください（Replace）」

- 問題: (1) 止まるのは pbxproj が 1.x の xcframework を参照しているとき（1.14.0 でメニューを当てたプロジェクト）だけで、「1.14.0 で書き出したプロジェクト」すべてではない。(2)「新しいフォルダー」と「Replace」は別の操作。止めるときの文言は `build into a new folder`。(3) 利用者のプロジェクトに見えるのは `unity-mac-native-toolkit-1.3.0.xcframework` で、`UnityMacPlugin.framework` はその中。index.ja.md:48 の書き方（「1.x のライブラリを参照したままのプロジェクトに Append…Replace で」）の方が正しい。
- 根拠: `MacXcodeProjectPlan.cs` の `Legacy` と `LegacyProblem`。
- 直し: 「1.14.0 で Configure Xcode Project を当てた Xcode プロジェクトは、1.x の `unity-mac-native-toolkit-1.3.0.xcframework` を参照しているので、Append ではビルドが止まります。Replace か新しいフォルダーに書き出してください」に揃える。

### R-10（C）index.ja.md:48・notification.ja.md:1519 — ほかのビルドの処理が `Main.cpp` を書き換えると止まることを書いていない

- 問題: 3-S の設計 v3 の 5 章は「利用者が自分で `Main.cpp` を書き換える post-process を持っていると、口が止まることがある（文言で知らせる）」を送っている。止める文言（`MacXcodeProjectSetup.cs:83-88`）は直し方を言うので害は小さいが、要件の「設定は要りません」だけでは予想できない。
- 直し: 通知のデリゲートの節に「ほかのビルドの処理が `Main.cpp` を書き換える場合は、`return PlayerMain(argc, argv);` を 1 つだけ残してください。残らないとビルドは止まります（`NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL` でも避けられます）」を足す。

### R-11（C）notification.ja.md:1525 — 「Scripting Define Symbols（macOS）」

- 問題: Player Settings のタブは macOS ではなく Standalone（Windows・Linux と共通）。そこに書いた定義は Windows・Linux の Player にも付く（害は無い）。
- 直し: 「Scripting Define Symbols（Standalone のタブ）」にする。en・ko も同じ。

### R-12（C）notification.ja.md:1426・1494 — 「エラーの番号は変わらず」

- 問題: 1.15.0 で -1（`Notification is not available yet on this build.`）が増えた（同じページの表にある）。
- 直し: 「1.14.0 の番号は変わらず（使えないときの -1 が増えました）」。

### R-13（C）dialog.ja.md:1583 ほか・1520・1528 — 1.14.0 のマニュアルの誤りを黙って直している

- 問題: `fileCount` のコメントを「キャンセル時は 0」から「-1」に、`OnAlertDialogResult` に `helpButtonPressed` を足したが、どちらも 1.14.0 から同じ動き・同じイベント（1.14.0 の `MacDialogManager.cs` の `Action<string?, int, bool, bool, bool, string?>`、設計 D-12）。「変わらないもの」にも入っているが、1.14.0 のマニュアルの例をそのまま写した開発者は、ハンドラーの引数が 5 つでコンパイルできなかったはず。直したことを一言書くと、表の「変わらない」と矛盾して見えない。
- 直し: 1.15.0 での変更の節の末に「1.14.0 のマニュアルの誤り: キャンセルの数は 0 ではなく -1、`AlertDialogResult` の引数は 6 つ（`helpButtonPressed` を含む）でした」を足す。

### R-14（C）dialog.ja.md の `errorMessage` の表 — `CANCELED` の文が無い

- 問題: `CompletionFailureMessage` は `ErrorCanceled` を `the dialog was canceled.` にする。表の「受け付けた後のそのほかの失敗 → `Failed to <method>: <name>.`」に当たらない行が 1 つある（出る道は薄い）。
- 直し: 表に 1 行足すか、「そのほか」の行に「`CANCELED` は `the dialog was canceled.`」を添える。

### R-15（C）clipboard.ja.md:1605 — コンパイルの条件

- 問題: 「macOS スタンドアロンのビルドターゲットが選択されていればコンパイルされます。エディタでも同様です」は、`#if UNITY_STANDALONE_OSX || UNITY_EDITOR` を正しく言っていない（Editor ではビルドターゲットに関わらず組まれる）。share.ja.md は同じ段落を今回直した。
- 直し: share.ja.md の新しい段落と同じ書き方にする。

## 数

| 区分 | 数 |
|---|---|
| A1 | 0 |
| A2 | 2（R-1、R-2） |
| B | 5（R-3〜R-7） |
| C | 8（R-8〜R-15） |
