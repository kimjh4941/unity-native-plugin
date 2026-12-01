# macOS Dialog の VM のテストの項目の表 v1

## 基本情報

| 項目 | 内容 |
|---|---|
| 対象 | `MacDialogManager`（`Runtime/macOS/Dialog/MacDialogManager.cs`）の 6 つの `Show*` と 6 つのイベント |
| 目的 | macOS の C ABI `2.0.0` への移行（[artifact/topics/macos-c-abi-2](../../../topics/macos-c-abi-2/README.md)）の段 3-R。**1.x のまま 15 と 26 の VM で流して記録**し、段 3 で Dialog を移した後に同じ項目を流して、1.x と同じか、既知の差分かを確かめる |
| 実行 | `scripts/verify_unity_mac.sh --where vm|vm26 --steps …`。Player の手順（`Assets/NativeToolkitMacHarness/Runtime/MacHarnessSteps.cs`）が Manager を呼び、VM の中の手伝い役（`Tools~/MacUiTests`、`SystemUI.swift`）がシステムの画面を押す。画面を出さない項目は Player の手順だけで流す |
| 仕組み | [VM のテストの仕組みの設計 v3](../../../topics/macos-c-abi-2/designs/2026-12-01-macos-vm-test-harness-design-v3.md)、[段 2 の結果](../../../topics/macos-c-abi-2/results/2026-12-02-macos-vm-harness-stage2-result-v1.md) |
| `2.0.0` との差 | native-toolkit `artifact/topics/macos-c-abi/designs/2026-11-29-macos-c-abi-c-abi-design-part2.md` の 6.2（要求と結果の型）、8.3（ブリッジとの対応: `showDialog` → OP-17、4 つの開くパネル → OP-18、保存 → OP-19）、11.1（エラー）、16 章 |
| 移行前の基準 | 無い。macOS の Dialog の VM のテストは 1.x には無かった。1.x の列は 1.x のコード（C# と native-toolkit `498e22bd` の `UnityMacPlugin/Dialog`）と段 2 の VM の回からの予想で、実測が違えばこの列を直す |

## 0. 1.x で分かっている不具合（段 2 の VM の回）

| # | 中身 | この表での扱い |
|---|---|---|
| K-1 | `MacDialogManager` がネイティブに渡すコールバックを、参照を持たないクロージャーの delegate にしている。ダイアログを開いている間に GC が走ると結果が失われる（`… callback error: Object reference not set …`）。GC を止めると届く | 押す項目は**GC を止めて**流す（`WithoutGc`。1.x の結果の形を記録するため）。MD-30 だけ GC を止めずに流し、K-1 を記録する。`2.0.0` は静的な `MonoPInvokeCallback` に移すので、全部の項目を GC を止めずに流す |
| K-2 | native-toolkit の `UnityMacPlugin` の `showDialog` と 5 つのパネルが、message の NULL でアプリを落とす（`stringWithUTF8String:NULL`）。C# の公開 API はパネルの message の既定が null | 1.x では流さない（その回の残りが流れなくなる）。MD-31 は `2.0.0` だけで流す（NULL は「message なし」。`DialogMapping.swift` 89・195・201 行） |

## 1. アラート（`ShowDialog` と `AlertDialogResult`）

結果の書き方: Player の項目の `detail` に `title=<値> index=<n> suppression=<0|1> help=<0|1> success=<0|1> error=<値>` を書く（null は `<null>`、空文字は `""`）。どの項目も、押した後 3 秒待って、**その呼び出しの結果がちょうど 1 回**であることを数える（`Dialog.h` の「完了はちょうど 1 回」）。

| ID | Player の呼び出し | 手伝い役 | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|---|
| MD-1 | `ShowDialog("NTK MD-1", "m", [OK(既定), Cancel], Informational)` | `alert-tap <本文> OK` | `title=OK index=0 suppression=0 help=0 success=1 error=<null>` | 同じ（`_button_index` 0、`_button_title` OK） | 15・26 |
| MD-2 | 同じ | `Cancel` | `title=Cancel index=1 …`（取り消しのボタンも成功として題を返す見込み） | 同じ | 15・26 |
| MD-3 | ボタン 3 つ（`A`(既定)、`B`、`C`）、`Warning` | `C` | `title=C index=2` | 同じ | 15・26 |
| MD-4 | `Critical`、`keyEquivalent` を持つボタン（`Esc` に `\u001b`） | `Esc` の題を押す | `title=Esc index=1` | 同じ | 15・26 |
| MD-5 | `showsSuppressionButton: true`、題 `Don't ask` | 抑止の欄に印を付けてから `OK`（**手伝い役の命令を足す**: `alert-check <題>`） | `title=OK index=0 suppression=1` | 同じ（`_suppression_checked` 1） | 15・26 |
| MD-6 | `showsHelp: true` | ヘルプのボタン（`?`）を押し、アラートが残れば `OK` | 記録する（1.x はヘルプで完了を返す: `title=<null> index=-1 help=1 success=1`。アラートは閉じる見込み） | **既知の差分の候補**: ヘルプは完了でなくイベント（SW-8、MP2-5）。押した後もアラートが残り、`OK` で完了 1 回 | 15・26 |
| MD-7 | アイコン `SystemSymbol("star.fill", Hierarchical)` | `OK` | `title=OK index=0`（アイコンは見た目だけ。数えるのは結果） | 同じ | 15・26 |
| MD-8 | 同じフレームで `ShowDialog` を 2 回（本文 `MD-8a`、`MD-8b`） | 出ているアラートを順に `OK` で閉じ、3 秒後に結果を数える | 記録する（1.x は `runModal` か sheet かで変わる。2 つとも出て 2 回か、2 つ目が 1 つ目の後に出るか） | 記録して比べる（`2.0.0` は呼び出しごとに完了 1 回） | 15・26 |
| MD-30 | MD-1 を **GC を止めずに** | `OK` | **K-1**: 結果が届かない（`AlertDialogResult callback error`）。段 2 の回 8 で 15 の実測 | 届く（MD-1 と同じ） | 15・26 |

## 2. パネル（5 つの `Show*File/Folder*Dialog` とイベント）

fixture: ホストが VM の中に `/private/tmp/ntk-uitest-<run>` を作り、中に `a.txt`・`b.txt`・`note.md`・`pic.png`・`dirA/`・`dirB/`・`default.txt` を置く（`SystemUI.PanelFixture`。native-toolkit の fixture と同じ）。Player は `directoryPath` に fixture を渡す。結果の書き方: `count=<n> paths=<fixture からの相対の道を , でつなぐ> dir=<fixture からの相対> cancelled=<0|1> success=<0|1> error=<値>`（この Mac や VM の利用者の道は書かない）。

| ID | Player の呼び出し | 手伝い役 | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|---|
| MD-10 | `ShowFileDialog("NTK MD-10", "m", null, <fixture>)` | `panel-cancel` | `count=-1 paths=<null> dir=<null> cancelled=1 success=1`（ブリッジは取り消しで `fileCount` に -1 を渡す。`UnityMacDialogManagerBridge.m` 130〜132 行） | **既知の差分の候補**: `2.0.0` は `NONE` で件数 0（「1.x の `fileCount = -1` は写さない」6.2）。包みで -1 に写すか、差分にするかを Dialog の写し方の設計で決める | 15・26 |
| MD-11 | 同じ | `panel-choose <fixture> a.txt` | `count=1 paths=a.txt dir=. cancelled=0 success=1` | 同じ | 15・26 |
| MD-12 | `ShowFileDialog(…, allowedContentTypes: ["txt"], …)` | `panel-choose … a.txt` | `count=1 paths=a.txt` | 同じ | 15・26 |
| MD-13 | 同じ（`["txt"]`） | `pic.png` を選べないこと（**手伝い役の命令を足す**: `panel-disabled <fixture> pic.png`）。`panel-cancel` | 記録する（`pic.png` が淡色で押せない見込み） | 同じ | 15・26 |
| MD-14 | `ShowMultiFileDialog("NTK MD-14", "m", null, <fixture>)` | `panel-choose … b.txt` | `count=1 paths=b.txt`（`MultiFileDialogResult`） | 同じ | 15・26 |
| MD-15 | `ShowFolderDialog("NTK MD-15", "m", <fixture>)` | `panel-choose … dirA` | `count=1 paths=dirA`（`FolderDialogResult`） | 同じ | 15・26 |
| MD-16 | `ShowMultiFolderDialog("NTK MD-16", "m", <fixture>)` | `panel-choose … dirB` | `count=1 paths=dirB`（`MultiFolderDialogResult`） | 同じ | 15・26 |
| MD-17 | `ShowFolderDialog` | `panel-cancel` | `count=-1 … cancelled=1` | MD-10 と同じ扱い | 15・26 |
| MD-18 | `ShowSaveFileDialog("NTK MD-18", "m", "out.txt", null, <fixture>)` | 名前の欄をそのまま `Save`（**手伝い役の命令を足す**: `panel-confirm`） | `count=1 path=out.txt dir=. cancelled=0 success=1`（`SaveFileDialogResult` の第 1 引数は 1 つの道） | 同じ（`_save_path`） | 15・26 |
| MD-19 | 同じ | `panel-cancel` | `path=<null> count=-1 cancelled=1` の見込み（ブリッジの保存の取り消しの形は実測で直す） | **既知の差分の候補**: `NONE` でパス `NULL`。MD-10 と同じく写し方の設計で決める | 15・26 |
| MD-31 | `ShowFileDialog("NTK MD-31")`（message は既定の null） | `panel-cancel` | **K-2**: アプリが落ちる（流さない） | 落ちない。`cancelled=1`（`NULL` は「message なし」） | `2.0.0` だけ |

## 3. 画面を出さない項目（Player の手順だけ）

1.x の C# は、これらを同じ呼び出しの中でイベントにする（`MacDialogManager.cs` の各 `Show*` の初め、`ValidateDialogOptions`）。

| ID | 呼ぶもの | 1.x の予想 | `2.0.0` の期待 |
|---|---|---|---|
| MD-20 | 6 つの `Show*` を空の `title` で | 各イベントが同じ呼び出しの中で 1 回 `(null…, -1, …, success=0, "Title cannot be null or empty.")`。画面は出ない | 同じ（C# の確かめを保つ。C では空の題は完了で `INVALID_PARAMETER`） |
| MD-21 | `ShowDialog` をボタン 0 で | `"No buttons provided for the dialog."` 1 回 | 同じ（C は入口で `INVALID_PARAMETER`） |
| MD-22 | `ShowDialog` を既定のボタン 2 つで | `"Multiple default buttons provided for the dialog."` 1 回 | 同じ |
| MD-23 | `ShowDialog` を `options: null` で | 記録する（`ValidateDialogOptions` は `"No options provided for the dialog."` を出すが、戻り値を見ずに続ける（`ShowDialog` の `ValidateDialogOptions(options);`）。その後の JSON の変換か表示がどうなるかを記録） | 写し方の設計で決める（1 回だけ失敗にするのが約束に合う） |
| MD-24 | `ShowDialog` を、値の無い `SystemSymbol` のアイコンで | 記録する（MD-23 と同じく、失敗のイベントの後に**アラートも出る**見込み。出たら手伝い役が `OK` を押す。結果は 2 回の見込み） | **既知の差分の候補**: 1 回だけ（C は入口か完了で `INVALID_PARAMETER`） |
| MD-25 | `ShowFileDialog` を `allowedContentTypes` に null の要素を入れて | `"Internal error: …"` 1 回（`ArgumentNullException` を捕まえる） | 同じ（C# の確かめを保つ） |

## 4. 確かめないもの

| もの | 理由 |
|---|---|
| アイコンの見た目（色・大きさ・描き方） | 手伝い役は押すだけで、見た目は比べない。`2.0.0` の写しは C の構造体の欄で確かめる（Dialog の写し方の設計の単体の試し） |
| ホストの `abortModal`・`stopModal` の `CANCELED_BY_SYSTEM`、取り消し（OP-20） | 1.x に無い。`2.0.0` の振る舞いとして Dialog の写し方の設計で足すかを決める |
| 前面でないときの `NOT_FOREGROUND` | 段 2 の手伝い役は Player を背景にできる（`background`）。1.x は前面を見ない見込みで、写し方の設計で足すかを決める |
| サンプルの画面（`MacDialogManagerExampleController`） | 段 4 |

## 5. 実装の作業（この表を流すために）

- 手伝い役に `alert-check <題>`（抑止の欄）、`panel-disabled <fixture> <項目>`、`panel-confirm`（選ばずに OK・Save）を足す。押す前の確かめは `SystemUI` の R1〜R6・R7 と同じ
- ホストが fixture を作る（`verify_unity_mac.sh` の pass の準備。`/private/tmp/ntk-uitest-<run>`、run の後に消す）。Player に fixture の道を渡す（設定に足す）
- Player の手順に MD-1〜31 の名前で足す。結果の `detail` は上の書き方。数える待ちは 3 秒
- 1.x の記録は、全部の ID を 15 と 26 で 1 回ずつ流した `detail` を、この文書の 6 章に写す

## 6. 1.x の記録

（段 3-R の VM の回で埋める）
