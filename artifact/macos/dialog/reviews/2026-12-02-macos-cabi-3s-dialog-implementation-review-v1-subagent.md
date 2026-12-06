# macOS の段 3-S と Dialog の C ABI 移行の実装レビュー v1（サブエージェント）

## 基本情報

| 項目 | 内容 |
|---|---|
| 対象 | `git diff de897f8 c583d7f -- Packages Assets scripts ProjectSettings`（XCFramework のバイナリを除く）。作業ツリーのコードは `c583d7f` と同じ（`5e656b5` は文書だけ） |
| 設計 | [3-S 設計 v3](../../../topics/macos-c-abi-2/designs/2026-12-02-macos-c-abi-3s-switch-design-v3.md)、[Dialog 設計 v3](../designs/2026-12-02-macos-dialog-cabi-design-v3.md) |
| 結果 | [3-S 結果 v1](../../../topics/macos-c-abi-2/results/2026-12-02-macos-c-abi-3s-switch-result-v1.md)、[Dialog 結果 v1](../results/2026-12-02-macos-dialog-cabi-result-v1.md) |
| 一次ソース | パッケージの `MacLibraryCApi.framework/Versions/A/Headers/NativeToolkitC/Dialog.h`・`Common.h`・`Notification.h`、native-toolkit `31514fd5` の `mac/MacLibraryCApi/MacLibraryCApi/Dialog/{DialogMapping,DialogReceiver}.swift`、`mac/MacLibrary/MacLibrary/Dialog/Presentation/AlertPresenter.swift`、iOS の `IosDialogManager.cs`・`IosNativeToolkitCApi.cs` |
| 規則 | `agent-rules/coding-rules/common.md`・`csharp.md`、`agent-rules/workflows/review-implementation-feature/workflow.md` の区分 |
| やらなかったこと | Unity・xcodebuild・tart・ssh・アプリの起動（読むだけ） |

## 結果の要約

| 区分 | 件数 | ID |
|---|---|---|
| A1 | 1 | R-1 |
| A2 | 0 | - |
| B | 7 | R-2〜R-8 |
| C | 11 | R-9〜R-19 |

A1 は 1 件。公開のフィールドで `isDefault` を後から立てたボタン（構築子を通らないので `keyEquivalent` が `"\r"` にならない）があると、C# は 1 つ目のボタンに NULL を渡し、AppKit の 1 つ目の Return と、MacLibrary が既定のボタンに付ける Return が重なる。設計 R-1・R2-1 が直したはずの重なりが、構築子を通らない形で残っている。テスト（構築子だけ）と VM の MD-4d（構築子だけ）では見つからない。

## 指摘

| ID | 区分 | 観点 | 内容 | 根拠（ファイル:行） | 直し方 |
|---|---|---|---|---|---|
| R-1 | A1 | 設計とヘッダーとの整合・1.x の振る舞い | `KeyEquivalent` は「2 つ目以降に `keyEquivalent == "\r"` のボタンがあるか」だけを見て、1 つ目の null を `""` にする。ところが MacLibrary は `is_default` が 1 のボタンに、`key_equivalent` に関係なく `"\r"` を付ける。`DialogButton` の欄は公開で書き換えられるので、`new[] { new DialogButton("Cancel"), new DialogButton("OK") { isDefault = true } }` や `new DialogButton("OK", true) { keyEquivalent = "o" }` では、C# は 1 つ目に NULL を渡し、AppKit が 1 つ目（Cancel）に付ける Return と、既定のボタンの Return が重なる（設計 R-1 の重なり）。1.x は null を `""` にして JSON で送っていたので、この形でも Return は既定のボタンだけだった。EditMode の `KeyEquivalent_FirstIsEmptyOnlyWhenALaterButtonHasReturn` も VM の MD-4d も構築子で作るので通る | `Runtime/macOS/Dialog/MacDialogCApi.cs:383-392`（389 行が `keyEquivalent` だけを見る）、`Runtime/Dialog/DialogTypes.cs:24-42`（公開の欄、`"\r"` は構築子だけが付ける）、native-toolkit `mac/MacLibrary/MacLibrary/Dialog/Presentation/AlertPresenter.swift:76-83`（`if button.isDefault { "\r" } else if let keyEquivalent …`）、`Tests/Runtime/MacDialogCApiTests.cs:195-208`、`Assets/NativeToolkitMacHarness/Runtime/MacHarnessSteps.Dialog2.cs:81-82` | 389 行を `if (buttons[i].isDefault \|\| buttons[i].keyEquivalent == "\r") return "";` にする（MacLibrary と同じ「Return を持つボタン」の定義）。EditMode に、構築子の後で `isDefault = true` にした形と、既定のボタンの `keyEquivalent` を書き換えた形の 2 つを足す。足したテストが直す前の実装で落ちることを確かめる |
| R-2 | B | 例外が漏れる・イベントの回数 | `ShowNative` は、拒まれた時（D-10 (b)）の `RaiseFailure` を `try` の中で出す。購読者が投げると同じ `try` の `catch` が捕まえ、表から外し直し、`"Internal error: <購読者の例外の文>"` でイベントをもう 1 回出す（2 回目の購読者の例外は呼び出し側へ漏れる）。iOS の手本はイベントを `try` の外で出し、`common.md` 200 行も「購読者の例外を catch の中に入れない」。今は C# の確かめで拒みに届かない見込み（D-4・D-5・D-8）なので B にした | `Runtime/macOS/Dialog/MacDialogManager.cs:342-365`（353 行の `RaiseFailure` が `try` の中、364 行で 2 回目）、`Runtime/iOS/Dialog/IosDialogManager.cs:229-250`、`agent-rules/coding-rules/common.md:200` | `try` の中では結果（受け付けた・拒みのコード・例外）だけを決め、`finally` の後でイベントを 1 回出す（iOS と同じ形） |
| R-3 | B | テストの網羅 | `ShowNative` の分かれ道（拒みで表から外す、受け付けの前の例外で外して `Internal error`、受け付けた後は外さない）を確かめるテストが無い。Editor では `IsAvailable` が false で最初に返るので届かない。設計 4 章の「呼び出しごとの表（…拒みで外れる）」は `MacDialogCalls.Remove` を直に呼ぶだけで、Manager がそれを呼ぶことは見ていない。R-2 もこの穴から来る | `Runtime/macOS/Dialog/MacDialogManager.cs:331-370`、`Tests/Runtime/MacDialogCApiTests.cs:374-407` | Clipboard の `BridgeAvailableOverrideForTests` と同じく、`#if UNITY_EDITOR` の差し替え口（使えるかの上書きと、`show` が返すコード・投げる例外）を置き、拒み・例外・受け付けで表の数とイベントの回数を確かめる |
| R-4 | B | テストの網羅（設計との差） | 設計 4 章に挙げたテストのうち 2 つが無い。(a) Editor の PlayMode で 6 つの `Show*` を呼び、1 秒待っても増えないこと（EditMode の `ShowInTheEditor_FailsWithinTheCallOnce` は呼んだ直後しか見ない）。(b) `MacNativeToolkitCApi` の部品（`AllocUtf8`・`AllocStringArray`・`ReadUtf8OrNull` の往復、NULL と空の区別、日本語、孤立したサロゲート）。結果ファイルにも書かれていない | `Tests/Runtime/MacDialogCApiTests.cs:449-478`、`Runtime/macOS/Common/MacNativeToolkitCApi.cs:73-156`、設計 v3 4 章の「Tests/Runtime」「Editor の PlayMode」の行 | 2 つを足す。足さないなら、結果ファイルの「確かめなかったこと」に理由を書く |
| R-5 | B | ハーネスが回帰を捕まえる力 | VM の Dialog の手順は、受け付けた後の完了とヘルプが「呼び出しの後のフレーム」に来ること（D-11）を記録しない（`AlertEntry`・`PanelEntry` に時点が無い。`in-call=` は MD-20 だけ）。`OnResult` がイベントをその場で出す形に崩れても全文は同じで通る。また D-1 の「呼んだ Manager に返す（作り直した Manager には出ない）」は EditMode の表の単体だけで、VM では一度も通らない（`Instance` に出す形に崩れても通る） | `Assets/NativeToolkitMacHarness/Runtime/MacHarnessSteps.Dialog.cs:148-178`、`MacHarnessSteps.Dialog2.cs:26-74`、`Runtime/macOS/Dialog/MacDialogManager.cs:474-475` | 完了の記録に「出したフレーム > 呼んだフレーム」の印を足す。アラートを出している間に `MacDialogManager` を壊して作り直し、古い Manager の購読者だけに 1 回来て新しい Manager に来ないことを見る手順を足す |
| R-6 | B | ハーネス・スクリプト | `verify_unity_mac.sh` は口の数のログ（framework ごとのリンク・Embed、`Main.cpp` の塊、il2cpp の flag）を印刷するだけで、値を照らさない。設計 V-2・V-6 の「各 1」は人が読んで判断しており、Append で Embed が 2 つになる回帰を見逃す。`.app` の検査は framework があることと symlink だけ | `scripts/verify_unity_mac.sh:453` | ログの行を読み、各 framework の `linked 1 embedded 1`、`install blocks: 1`（SkipInstall なら 0）、IL2CPP なら `C ABI linker flags: <il2cpp calls と同じ数>` でなければ `fail` にする |
| R-7 | B | 1.x の振る舞い・スレッド（Notification の仮の経路） | 仮の経路の「受け手に次の Update で 1 回返す」が守られない場合が 3 つある。(a) `OnDestroy` が待ち行列を空にし、受け手が二度と呼ばれない（1.x の受け手は static で、ディスパッチャーが破棄の後にも届けた。iOS の規則も「破棄でも空にしない」）。(b) 届けるのは Manager の `Update` なので、その GameObject を無効にすると届かない。(c) どの API も `Instance` の getter を通るので、主スレッド以外から呼ぶと GameObject を作ろうとして例外になる（1.x は static の欄とネイティブの呼び出しだけで、Unity の API に触らなかった）。段 3 で消える経路なので B | `Runtime/macOS/Notification/MacNotificationManager.cs:100-111`、`252`、`256-277`、`agent-rules/coding-rules/common.md:140` | (a) は破棄で空にしない（`ResetStaticState` だけで空にする）。(b) は iOS の `IosNextFrameQueue` のようにディスパッチャーの GameObject のポンプで回す。(c) は主スレッドでなければ 1.x と同じく受け手を保持して後で届ける形にするか、XML コメントと結果ファイルに既知の差分として書く |
| R-8 | B | ビルドの流れ（要確認） | `MacXcodeProjectRequirement` は StandaloneOSX のすべてのビルドを「Create Xcode Project」が無ければ止める。Dedicated Server（`StandaloneBuildSubtarget.Server`）の macOS ビルドで Xcode の書き出しが選べない版なら、パッケージを入れたプロジェクトのサーバーのビルドが常に止まる。設計 5 章の移行の注にも無い | `Editor/macOS/MacXcodeProjectSetup.cs:29-38` | Unity 6000.4 でサーバーの subtarget に Xcode の書き出しがあるかを確かめる。無ければ subtarget が Server のときは止めない（口の post も何もしない）か、移行の注に書く |
| R-9 | C | ビルドの流れ・コメント | `MacMinimumVersionCheck` のコメントは「他の手順より先に走るので、成り立たないビルドでは何も写さない」と言うが、3-S の結果で「Unity 6000.4 は `BuildFailedException` の後も後の preprocess を呼ぶ」と分かった。`PreBuildProcessor` は Create Xcode Project だけを自分で見るので、最小 macOS で止まったビルドでも dist から写す（開発用の手順だけ。中身は同じ） | `Editor/macOS/MacMinimumVersionCheck.cs:24`、`Editor/Build/PreBuildProcessor.cs:263-272` | コメントを事実に合わせる。`PreBuildProcessor` でも `MacMinimumVersionCheck.Check` が null でなければ何もしない |
| R-10 | C | 設計との整合 | 設計 1.5 は `MacMinimumVersionCheck` を `#if UNITY_EDITOR_OSX` にするとしたが、実装にガードが無い（Windows の Editor から macOS を組んでも止まる）。害は無いが、結果ファイルに書かれていない | `Editor/macOS/MacMinimumVersionCheck.cs:1-19`、3-S 設計 v3 1.5 | 結果ファイルの「設計と違ったこと」に理由（EditMode のテストをどの Editor でも組むため等）を書く |
| R-11 | C | 規則（ログ） | `MacDialogManager` は `LogTag` を持たず、`[{LogTag}][{nameof(…)}]` の形でない（`"Awake"`、`"ShowDialog called with …"`）。internal の `Raise`・`RaiseHelp` に入口のログが無い。D-10 (a)（使えない）の経路は何もログに出さない（iOS は `LogWarning`）。`OnResult` は完了の種類とエラーを出さないので、VM の記録で完了が来たかをログから追えない | `Runtime/macOS/Dialog/MacDialogManager.cs:130`、`202`、`237`、`333-337`、`406`、`433`、`455-485`、`agent-rules/coding-rules/csharp.md` の「ログ」 | `LogTag` を足して形を合わせる。使えない経路は iOS と同じく `LogWarning`。`OnResult` で番号・種類・エラーの名前を `Debug.Log` |
| R-12 | C | 規則（XML コメント） | `ShowMultiFileDialog`・`ShowFolderDialog`・`ShowMultiFolderDialog` の `<param>` が無くなった（変更前は `<param>` か `<inheritdoc>` があった）。`csharp.md` は「`<param>` は全パラメータを省略せず」 | `Runtime/macOS/Dialog/MacDialogManager.cs:241-270` | `<param>` を書き戻すか `<inheritdoc cref="ShowFileDialog"/>` を戻す |
| R-13 | C | 例外・不要なコード | `ShowNative` の `accepted` の分かれは届かない（`accepted = true` の直後に `return` し、その間に投げるものが無い）。XML コメントの「受け付けた後の例外はログだけ」も実際には起きず、受け付けた後に投げうるのは `finally` の `FreeAll` だけで、それは `catch` を通らず呼び出し側へ出る | `Runtime/macOS/Dialog/MacDialogManager.cs:325-370`（341、347、357-361、368） | 分かれを消してコメントを直すか、`FreeAll` を自分の `try/catch` で包む |
| R-14 | C | C へ漏れる例外 | `OnResult` の `finally` の `ntk_dialog_result_free` は `catch` の外。ここで投げると `[MonoPInvokeCallback]` から C へ例外が出る（IL2CPP では落ちる）。現実には投げない見込みで、iOS も同じ形 | `Runtime/macOS/Dialog/MacDialogManager.cs:481-484` | `finally` の中を `try { … } catch (Exception ex) { Debug.LogError(…); }` で包む |
| R-15 | C | コメント・不要なコード | `MacClipboardManager` の要約が「`UnityMacClipboardManager`（Swift）を C ABI のブリッジで包む」のまま。1.x の delegate 型 3 つが残り、使われていない。Share の仮の文は macOS の Player でも「macOS Standalone の Player でしか使えない」と言う（設計が選んだ文だが、利用者には誤り） | `Runtime/macOS/Clipboard/MacClipboardManager.cs:15`、`223-240`、`Runtime/macOS/Share/MacShareManager.cs:116`、`147` | 要約を今の形に直す。delegate 型は段 3 で使うまで消すか、その旨を残す。Share の文は段 3 で消えることを結果ファイルに書く |
| R-16 | C | ビルドの流れ | (a) `names.Single(n => n.Contains("-capi-"))` が `try` の外で、外れると `InvalidOperationException` のまま出る（他は `BuildFailedException` に包む）。(b) `--linker-flags` の値を単引用符で囲むので、書き出し先の道に `'` があると il2cpp の分け方が崩れる | `Editor/macOS/MacXcodeProjectSetup.cs:110`、`Editor/macOS/MacXcodeProjectPlan.cs:83` | (a) を `try` に入れる。(b) は道に `'` があれば分かる文で止める（`AddCApiLinkerFlags` で検査し、EditMode で確かめる） |
| R-17 | C | テストの網羅 | `Constants_MatchDialogH` は `ErrorName` が使う `NOT_INITIALIZED`・`NOT_SUPPORTED`・`OUT_OF_MEMORY`・`HOST_START_FAILED` を照らさない。enum の写しも端（ICON の SYSTEM_SYMBOL・APP_ICON・SYSTEM_IMAGE、weight の両端、scale の LARGE、rendering の PALETTE）だけで、FILE_PATH・NAMED_IMAGE・MONOCHROME・HIERARCHICAL・MULTICOLOR・SMALL・MEDIUM は見ない | `Tests/Runtime/MacDialogCApiTests.cs:100-124`、`Runtime/macOS/Dialog/MacDialogCApi.cs:39-49`、`370-376` | ヘッダーの全定数をループで照らす（各 C# の enum の値ごとに名前の表を持つ） |
| R-18 | C | 規則の文書 | `agent-rules/coding-rules/common.md` に macOS の C ABI の節が無い（Dialog 設計 v3 4 章の「文書」の行が求めた。3-S の宣言の置き場所の決まりも iOS の文だけ）。415 行は「macOS は `Runtime/<Feature>/` のまま」と書くが、実際は `Runtime/macOS/<Feature>/` | `agent-rules/coding-rules/common.md:113-143`、`415`、Dialog 設計 v3 4 章 | macOS の節を足す（`MacNativeToolkitCApi`、`#if UNITY_STANDALONE_OSX \|\| UNITY_EDITOR`、`MacDialogCalls` の番号の表、口と最小 15.0）。415 行を直す |
| R-19 | C | スレッド | `MacNativeToolkitCApi.IsAvailable` は `bool?` に lock も volatile も無しで覚える。`Show*` はどのスレッドからでも呼べるので、初回が 2 つのスレッドで重なると両方が `ntk_version` を読む（害は無い）。`Nullable<bool>` の 2 つの欄の書き込みの順は保証されないので、理屈では一度だけ誤った false を読みうる。iOS も同じ形 | `Runtime/macOS/Common/MacNativeToolkitCApi.cs:32`、`45-66` | `int` の 3 状態（未読・可・不可）を `Volatile.Read`/`Write` で持つ。iOS と一緒に直すなら記録だけでもよい |

## 確かめて問題が無かったこと

- 構造体 5 つの大きさと全項目の位置は `Dialog.h` の `pack(8)` と native-toolkit の `StructLayoutTests.m` に合う。旗は `byte`、予約のバイトは明示の欄で、`StructureToPtr` が 0 を書く。どれも blittable で `ref` で渡せる
- `extern` 12 個の型（`size_t*` → `out UIntPtr`、`uint64_t` → `ulong`、`int32_t` → `int`）とコールバック 2 つは `Dialog.h` に合い、`MacCApiDeclarationTests` が署名とソースの文字の両方で照らす
- 文字列・配列・構造体は呼び出しが返った直後に `finally` で解放し（F-1）、結果の handle は `OnResult` の `finally` で解放する。`Answer` は管理された値だけを次の `Update` に運ぶ
- コールバックは static readonly の delegate と `[MonoPInvokeCallback]` の static メソッド（D-2、K-1 を直す）。`user_data` は 0 でない番号で、表は lock で守り、呼ぶ前に登録するので、主スレッド以外から呼んで完了が先に来ても引ける
- 入口の拒みに届く値（NULL のボタンの題、`show_suppression` 0 の題、空の `directory`、色・型の NULL の要素、範囲外の enum と大きさ、不正な UTF-8）は C# が先に断るか直す。`CApiString.required` は空の文字列を通すので、題が `""` のボタンも拒まれない
- 完了の写し（パネルを選ばずに閉じた形・保存の取り消しを 1.x の `(null, -1, null, true, true, null)` に戻す）と、完了のエラーの文は D-12・D-13 どおり
- 口: `.xcodeproj` の選び方（`GameAssembly` を除く）、`Main.cpp` の塊の出し入れ（冪等、入れない設定で外す）、il2cpp の flag の取り替え（古い形を消してから足す）、1.x の参照で止めることは、純粋な関数と EditMode のテストで押さえてある。`ntk_notification_install` の宣言は `Notification.h` の `int32_t` 戻りに合う
- `NativeToolkit.Editor.asmdef` に `TestAssemblies` は無く、git URL の利用者でも口が組まれる（V-7 とも合う）
- Clipboard と Share の仮の経路は、設計 1.6 のとおり今の Editor の経路と同じ値・順・時点

## 総合

要修正（軽微）。A1 は R-1 の 1 件で、直しは 1 行とテスト 2 つ。B のうち中心の契約に関わるのは R-2（イベントは 1 回）と R-3（それを確かめる口）で、R-1 と一緒に直すのがよい。R-5・R-6 はハーネスが今の実装の正しさを捕まえ続けるための穴で、Share を移す前に足すと次の機能でも使える。R-7 は段 3 の Notification で消える経路なので、記録して先へでよい。
