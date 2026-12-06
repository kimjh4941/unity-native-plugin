# macOS Dialog の VM のテストの項目の表 v4

**v3 からの変更（Dialog を C ABI `2.0.0` に移した段 3。[写し方の設計 v3](2026-12-02-macos-dialog-cabi-design-v3.md)）:** 1〜3 章の `2.0.0` の列の「候補」は、設計の決定で決まった。**全項目の `2.0.0` の `detail` の全文は 8 章**（ハーネスの `MacHarnessSteps.Dialog2.cs` の期待と同じ）。足した項目: MD-4d（`[Cancel, OK(既定)]` で Return）、MD-9p（背景からのパネル）、MD-30p（パネルを出している間の GC）。MD-30 は GC を止めずに、出している間に `GC.Collect` を呼んでから押す。MD-23 は `2.0.0` ではアラートを押さない。パネルの `detail` にはイベント名を付ける（`file[…]` など）。1.x の記録（6 章）はそのまま。


## 基本情報

| 項目 | 内容 |
|---|---|
| 対象 | `MacDialogManager`（`Runtime/macOS/Dialog/MacDialogManager.cs`）の 6 つの `Show*` と 6 つのイベント |
| 目的 | macOS の C ABI `2.0.0` への移行（[artifact/topics/macos-c-abi-2](../../../topics/macos-c-abi-2/README.md)）の段 3-R。**1.x のまま 15 と 26 の VM で流して記録**し、段 3 で Dialog を移した後に同じ項目を流して、1.x と同じか、既知の差分かを確かめる |
| 実行 | `scripts/verify_unity_mac.sh --where vm|vm26 --steps …`。Player の手順（`MacHarnessSteps.cs`）が Manager を呼び、VM の中の手伝い役（`Tools~/MacUiTests`、`SystemUI.swift`）がシステムの画面を押す |
| 仕組み | [VM のテストの仕組みの設計 v3](../../../topics/macos-c-abi-2/designs/2026-12-01-macos-vm-test-harness-design-v3.md)、[段 2 の結果](../../../topics/macos-c-abi-2/results/2026-12-02-macos-vm-harness-stage2-result-v1.md) |
| 1.x の出どころ | 出荷物 `unity-mac-native-toolkit-1.3.0`（`dist/1.14.0`。`VERSION.txt`）は native-toolkit **`8f06a8a1`** から組まれた。ブリッジ `UnityMacPlugin/Dialog/UnityMacDialogManagerBridge.m`・`UnityMacDialogManager.swift` と、その下の `MacLibrary/Dialog/MacDialogManager.swift`（`runModal`）をこの版で読む（v1 の `498e22bd` は誤り。レビュー v1 の R-18） |
| `2.0.0` との差 | native-toolkit `artifact/topics/macos-c-abi/designs/2026-11-29-macos-c-abi-c-abi-design-part2.md` の 6.2・8.3・11.1・16 章、`dist/1.15.0/mac/include/NativeToolkitC/Dialog.h`、`mac/MacLibraryCApi/MacLibraryCApi/Dialog/`（`DialogMapping.swift`・`DialogReceiver.swift`） |
| 移行前の基準 | 無い。1.x の列は上の出どころからの予想で、実測が違えばこの列を直す |
| レビュー | v1: [サブエージェント](../reviews/2026-12-02-macos-dialog-vm-test-plan-review-v1-subagent.md)（A1 5）、[Codex](../reviews/2026-12-02-macos-dialog-vm-test-plan-review-v1-codex.md)（A1 3、重なり 3）。v2（差分）: [サブエージェント](../reviews/2026-12-02-macos-dialog-vm-test-plan-review-v2-subagent.md)、[Codex](../reviews/2026-12-02-macos-dialog-vm-test-plan-review-v2-codex.md)。**v2 で 2 人とも A1 が 0 になり、止めた**（v3 は A2 と中心の B の直しで、レビューしていない） |

**v2 からの変更（レビュー v2 を受けて。止めた後の直し）:** MD-26s の行を足した（名前を渡す。R2-3）。MD-15・16 はフォルダーを選ぶ押し方が未確かめなので、最初の回で確かめる注を書いた（R2-4）。MD-9b の観測を 2 つのイベントの順にし、`2.0.0` の側は Notification の段で流す（R2-1）。MD-4c（既定のボタンが無いときの Return）を足し、MD-4b の `detail` に Escape だけで閉じたかを残す（R2-2、C2-2）。MD-9 の後は必ず `front` する（C2-1）。MD-8b（1 つ目を出している間に 2 つ目を呼ぶ）を足した（R-12）。MD-19 の 1.x をブリッジから確定した（R-19）。MD-25 を 3 つの `Show*` に広げた（R-21）。引用の誤りと C を直した（R2-5〜11）。

**v1 からの変更（レビュー v1）:** 1.x の出どころを `8f06a8a1` に直した。A1 の 5 つ（背景からの呼び出しの `NOT_FOREGROUND`〈R-1〉、既定でないボタンの key equivalent〈R-2〉、抑止の欄が無いのに題がある〈R-3、C-3〉、空の `directoryPath`〈R-4、C-4〉、保存の名前の null〈R-5、C-5〉）を項目にした。MD-6 のヘルプは 1.x でもアラートを閉じず結果 2 回（R-6、C-1）、MD-23 はアラートが出る（R-8、C-2）、MD-24 は出ず 2 回目のイベントが次のフレーム（R-9）に直した。取り消しの `dir`（R-10）、`/tmp` の道（R-11）、MD-8 のボタンの題を分けた（R-12、C-7）、複数の選択で 2 つ選ぶ（R-14、C-8）、K-2 を 6 つの `Show*` と保存の名前に広げた（R-15、C-5）、ボタンの題の null と `buttons` の null（R-16）、`abortModal` の 1.x（R-13）。直さなかった指摘は 7 章。

## 0. 1.x で分かっている不具合と、移行の差分の一覧

| # | 中身 | この表での扱い |
|---|---|---|
| K-1 | `MacDialogManager` がネイティブに渡すコールバックを、参照を持たないクロージャーの delegate にしている。ダイアログを開いている間に GC が走ると結果が失われる | 押す項目は 1.x では **GC を止めて**流す（`WithoutGc`）。MD-30 だけ GC を止めずに流して K-1 を記録する。`2.0.0` は全部 GC を止めずに流す |
| K-2 | `UnityMacPlugin` のブリッジが、6 つの `Show*` の message の NULL と、保存のパネルの名前（`defaultFileName`）の NULL で、アプリを落とす（`stringWithUTF8String:NULL`。`UnityMacDialogManagerBridge.m` 40・96・159・218・269・332・333 行）。C# の公開 API はパネルの message と保存の名前の既定が null | 1.x では流さない。MD-31・MD-32 は `2.0.0` だけ |
| D-1 | ホストの `abortModal`・`stopModal`: 1.x はアラートで**1 つ目のボタンを押した成功**（`MacDialogManager.swift` の `getButtonIndex` の既定の枝 `max(0, …)`）、パネルは取り消し。`2.0.0` は `CANCELED_BY_SYSTEM`（7） | VM で起こす口が無い。既知の差分として写し方の設計に申し送る |
| D-2 | 1.x はダイアログを開いている間、main queue の他の仕事が閉じるまで待つ（`runModal` を `DispatchQueue.main.async` の中で）。`2.0.0` は待たない | MD-9b で、アラートを出したまま別の機能の完了が来る時を記録する |

## 1. アラート（`ShowDialog` と `AlertDialogResult`）

結果の書き方: Player の項目の `detail` に、受けたイベントを順に `[title=<値> index=<n> suppression=<0|1> help=<0|1> success=<0|1> error=<値>]` で並べる（null は `<null>`、空文字は `""`）。押した後 3 秒待って、**イベントの数**を数える。数の期待は各行に書く（`2.0.0` の完了は呼び出しごとにちょうど 1 回。ヘルプは完了とは別のイベント）。アラートの本文（`messageText`）は ID ごとに変え（`NTK MD-1` など）、手伝い役は本文で探す。

| ID | Player の呼び出し | 手伝い役 | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|---|
| MD-1 | `ShowDialog("NTK MD-1", "m", [OK(既定), Cancel], Informational)` | `alert-tap … OK` | 1 回: `title=OK index=0 suppression=0 help=0 success=1 error=<null>` | 同じ | 15・26 |
| MD-2 | 同じ形、本文 `NTK MD-2` | `Cancel` | 1 回: `title=Cancel index=1 …`（取り消しのボタンも成功で題を返す） | 同じ | 15・26 |
| MD-3 | ボタン `A`(既定)・`B`・`C`、`Warning` | `C` | 1 回: `title=C index=2` | 同じ | 15・26 |
| MD-4 | `Critical`、ボタン `OK`(既定)・`Esc`（`keyEquivalent` に `\u001b`） | `Esc` を押す | 1 回: `title=Esc index=1` | 同じ | 15・26 |
| MD-4b | ボタン `OK`(既定)・`Cancel`（`keyEquivalent` は null） | Escape の鍵を押す（**命令を足す**: `alert-key <本文> escape`。押す前に `picker-escape` と同じ前面の確かめ）。3 秒後にアラートが残っていれば `Cancel` を押す。`detail` の頭に `escape-closed=<0|1>` を書く（C2-2） | 記録する: 1.x は既定でないボタンの null を `""` に変えて設定するので（`UnityMacDialogManager.swift` 93 行、`MacDialogManager.swift` 656〜662 行）、AppKit の自動の Escape が外れ、**Escape では閉じない**見込み → `Cancel` で 1 回 | **既知の差分の候補**: `NULL` は AppKit の既定のまま（`AlertPresenter.swift` 76〜81 行）で、題 `Cancel` のボタンに Escape が付き、Escape で 1 回 `title=Cancel index=1`（レビュー v1 の R-2） | 15・26 |
| MD-4c | ボタン `Yes`・`No`（どちらも既定でなく、`keyEquivalent` は null） | Return の鍵（`alert-key <本文> return`）。3 秒後に残っていれば `No`。`return-closed=<0|1>` を書く | 記録する: 1.x は null を `""` に変えて設定するので、AppKit が 1 つ目のボタンに付ける Return も外れ、**Return では閉じない**見込み → `No` で 1 回 | **既知の差分の候補**: 1 つ目のボタン（`Yes`）に Return が付き、Return で 1 回 `title=Yes index=0`（R2-2。`Don't Save` の ⌘D も同じ理屈だが、題に依るので項目にしない） | 15・26 |
| MD-5 | `showsSuppressionButton: true`、題 `Don't ask` | 抑止の欄に印（**命令を足す**: `alert-check <題>`）、`OK` | 1 回: `title=OK index=0 suppression=1` | 同じ | 15・26 |
| MD-5b | `showsSuppressionButton: false`、`suppressionButtonTitle: "Don't ask"` | `OK` | 1 回: `title=OK index=0 suppression=0`（欄を出さずに表示を続ける） | **既知の差分**: 入口で `INVALID_PARAMETER`、完了なし、アラートなし（`Dialog.h` 170〜176 行、`DialogMapping.swift` 85〜87 行）。C# で題を捨てて 1.x に合わせるかを写し方の設計で決める（レビュー v1 の R-3、C-3） | 15・26 |
| MD-6 | `showsHelp: true` | ヘルプのボタンを 2 回押し（**命令を足す**: `alert-help`。native-toolkit の `pressHelp` を写す）、`OK` | 3 回: ヘルプのたびに `title=<null> index=-1 help=1 success=1`、最後に `title=OK index=0 help=0`。ヘルプはアラートを閉じない（`MacDialogManager.swift` 327・820〜835 行。レビュー v1 の R-6、C-1） | **既知の差分**: 完了は `OK` の 1 回だけ。ヘルプは完了でなく `help` のコールバックで 2 回（`Dialog.h` 227〜233 行）。C# のどのイベントに写すかは写し方の設計で決め、ヘルプと完了を別に数える（C-6） | 15・26 |
| MD-7 | アイコン `SystemSymbol("star.fill", Hierarchical)` | `OK` | 1 回: `title=OK index=0` | 同じ | 15・26 |
| MD-8 | 同じフレームで `ShowDialog` を 2 回（本文 `NTK MD-8a`・ボタン `OK-a`、`NTK MD-8b`・`OK-b`） | `MD-8a` が出ていて `MD-8b` が出ていないことを見て（`alert-absent <ms> <本文>`。既にある）`OK-a`、次に `OK-b` | `a` の後に `b` が出る（`runModal` を main queue の中で順に。`MacDialogManager.swift` 320〜337 行）。`title=OK-a` 1 回、`title=OK-b` 1 回 | 同じ（`2.0.0` も 1 つずつ。`Dialog.h` 222〜233 行） | 15・26 |
| MD-8b | `MD-8a` を出し、1 秒後に Player が `MD-8b` を呼ぶ（`runModal` の間も Unity のループは進む。1a-9 の M-8） | `MD-8a` の `OK-a`、次に `OK-b` | 記録する（1.x は main queue の上で `a` を閉じた後に `b` が出る見込み。各 1 回） | 同じ（先の Dialog の後に出る。`Dialog.h` 222〜233 行） | 15・26 |
| MD-9 | 手伝い役が Player を背景にした後（`background`）、`ShowDialog("NTK MD-9", …)` | 3 秒後にアラートがあれば `front` して `OK`。**無くても必ず `front`** して前面に戻ったことを確かめてから次の項目へ（C2-1） | 記録する（1.x は前面を見ない。アラートが出て、押せば 1 回 `title=OK`） | **既知の差分**: アラートなしで 1 回 `success=0 error=…`（`NOT_FOREGROUND` 8。C の受け口は常に前面を求める。`DialogReceiver.swift` 29 行、第 1 部 MP1-11。レビュー v1 の R-1） | 15・26 |
| MD-9b | アラート（MD-1 の形）を出したまま、Player が 1 秒後に `MacNotificationManager.GetAuthorizationStatus` を呼ぶ | 3 秒後に `OK` | 記録する: 2 つのイベントの**順**（D-2: 1.x はアラートを閉じるまで状態の完了が来ず、`alert` → `status` の見込み） | 記録する（`status` → `alert` の見込み）。**`2.0.0` の側は Notification を移す段で流す**（段 3 は Dialog を先に移し、その間 Notification は「使えない」で即座に完了するので、Dialog の段では比べられない。R2-1） | 15・26 |
| MD-30 | MD-1 を **GC を止めずに** | `OK` | **K-1**: 0 回（`AlertDialogResult callback error`。段 2 の回 8 の実測） | 1 回（MD-1 と同じ） | 15・26 |

## 2. パネル（5 つの `Show*File/Folder*Dialog` とイベント）

fixture: ホストが VM の中に `/private/tmp/ntk-uitest-<run>` を作り、`a.txt`・`b.txt`・`note.md`・`pic.png`・`dirA/`・`dirB/`・`default.txt` を置く（`SystemUI.PanelFixture`）。Player は `directoryPath` に fixture を渡す。

結果の書き方: `count=<n> paths=<相対の道を並べ替えて , でつなぐ> dir=<相対> cancelled=<0|1> success=<0|1> error=<値>`。保存のパネルも同じ形で、`paths` に 1 つの道を書く。相対にする前に、頭の `/tmp/` を `/private/tmp/` に替える（保存のパネルは `/tmp/…` で返すことがある。レビュー v1 の R-11、v2 の R2-8）。解いても fixture の外なら `paths=<outside>` と書き、道そのものは書かない。

| ID | Player の呼び出し | 手伝い役 | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|---|
| MD-10 | `ShowFileDialog("NTK MD-10", "m", null, <fixture>)` | `panel-cancel` | 1 回: `count=-1 paths=<null> dir=<null> cancelled=1 success=1`（`UnityMacDialogManagerBridge.m` 130〜132 行） | **既知の差分の候補**: `NONE` で件数 0、`_directory` は `""`（開くパネルは `DialogResponseMapper.swift` 58 行、保存は `DialogMapping.swift` 244 行）。C# が -1 と null に写すかを写し方の設計で決める（R-10）。ヘッダーの `_directory` の文言（閉じたときの場所）と実装の `""` の食い違いは native-toolkit に確かめる | 15・26 |
| MD-11 | 同じ | `panel-choose <fixture> a.txt` | 1 回: `count=1 paths=a.txt dir=. cancelled=0 success=1` | 同じ | 15・26 |
| MD-12 | `ShowFileDialog(…, allowedContentTypes: ["txt"], <fixture>)` | `panel-choose … a.txt` | 1 回: `count=1 paths=a.txt` | 同じ | 15・26 |
| MD-13 | 同じ（`["txt"]`） | `pic.png` が選べないこと（**命令を足す**: `panel-disabled <fixture> pic.png`）。`panel-cancel` | 記録する（淡色で押せない見込み） | 同じ | 15・26 |
| MD-14 | `ShowMultiFileDialog("NTK MD-14", "m", null, <fixture>)` | `a.txt` と `b.txt` を選ぶ（**命令を足す**: `panel-choose-many <fixture> a.txt,b.txt`。⌘ を押しながら選ぶ） | 1 回: `count=2`、`paths` は並べ替えて `a.txt,b.txt`（`MultiFileDialogResult`） | 同じ（`allows_multiple` を写すことの確かめ。C-8、R-14） | 15・26 |
| MD-15 | `ShowFolderDialog("NTK MD-15", "m", <fixture>)` | `panel-choose … dirA` | 1 回: `count=1 paths=dirA`、`dir` は記録する（fixture か `dirA` か） | 同じ | 15・26（**フォルダーを選ぶ押し方は native-toolkit でも未確かめ**。最初の回で、選んだ後の場所の確かめ〈R7〉が通るかを見る。通らなければ押し方を直してから記録する。R2-4） |
| MD-16 | `ShowMultiFolderDialog("NTK MD-16", "m", <fixture>)` | `panel-choose-many … dirA,dirB` | 1 回: `count=2`、`paths` は並べ替えて `dirA,dirB`（パネルの `urls` の順は約束されない。R2-7） | 同じ | 15・26（MD-15 と同じ注） |
| MD-17 | `ShowFolderDialog` | `panel-cancel` | 1 回: `count=-1 … cancelled=1` | MD-10 と同じ扱い | 15・26 |
| MD-18 | `ShowSaveFileDialog("NTK MD-18", "m", "out.txt", null, <fixture>)` | 名前の欄のまま確定（**命令を足す**: `panel-confirm`） | 1 回: `count=1 paths=out.txt dir=. cancelled=0 success=1` | 同じ（`_save_path`） | 15・26 |
| MD-19 | 同じ | `panel-cancel` | 1 回: `count=-1 paths=<null> dir=<null> cancelled=1 success=1`（`UnityMacDialogManagerBridge.m` 361〜363 行） | MD-10 と同じ扱い（パス `NULL`、`_directory` は `""`） | 15・26 |
| MD-26 | `ShowFileDialog("NTK MD-26", "m", null, "")`（空の `directoryPath`） | `panel-cancel` | 1 回: `count=-1 cancelled=1`（ブリッジは空を既定の場所として扱う。`UnityMacDialogManagerBridge.m` 105〜109 行） | **既知の差分**: 入口で `INVALID_PARAMETER`、パネルなし（`Dialog.h` 191〜193・207〜209 行、`DialogMapping.swift` 215〜220 行）。C# で null に揃えるかを写し方の設計で決める（R-4、C-4）。保存のパネルも同じ（MD-26s） | 15・26 |
| MD-26s | `ShowSaveFileDialog("NTK MD-26s", "m", "out.txt", null, "")`（空の `directoryPath`。名前は渡す: 名前の null は K-2） | `panel-cancel` | 1 回: `count=-1 cancelled=1`（ブリッジは空を既定の場所として扱う。342〜346 行） | MD-26 と同じ（入口で `INVALID_PARAMETER`） | 15・26 |
| MD-31 | 6 つの `Show*` を message の null で（パネルは既定の null。アラートは `ShowDialog(title, null, …)`） | アラートは `OK`、パネルは `panel-cancel` | **K-2**: アプリが落ちる（流さない） | 落ちない。各 1 回（`NULL` は「message なし」。`DialogMapping.swift` 89・195・201 行） | `2.0.0` だけ |
| MD-32 | `ShowSaveFileDialog("NTK MD-32", "m", null, null, <fixture>)`（名前の null） | `panel-cancel` | **K-2**: アプリが落ちる（流さない。R-5、C-5） | 落ちない。1 回 `cancelled=1` | `2.0.0` だけ |

## 3. 画面を出さない項目と、確かめで止まる項目

1.x の C# は、引数の確かめで失敗したとき、同じ呼び出しの中でイベントを出す（`MacDialogManager.cs` の各 `Show*` の初めと `ValidateDialogOptions`）。

| ID | 呼ぶもの | 手伝い役 | 1.x の予想 | `2.0.0` の期待 |
|---|---|---|---|---|
| MD-20 | 6 つの `Show*` を空の `title` で（`ShowDialog` は `[OK]` のボタンで） | なし | 各イベントが同じ呼び出しの中で 1 回、`error=Title cannot be null or empty.`（アラートは 1 章の形で `title=<null> index=-1 success=0`、パネルは 2 章の形で `count=-1 paths=<null> dir=<null> cancelled=0 success=0`）。画面は出ない | 同じ（C# の確かめを保つ） |
| MD-21 | `ShowDialog` をボタン 0 で | なし | 1 回 `"No buttons provided for the dialog."` | 同じ |
| MD-21b | `ShowDialog` を `buttons: null` で（手順は例外を捕まえて `detail` に型を書く。R2-9） | なし | 記録する: `buttons.Length` で `NullReferenceException` が呼び出し側に出て、イベントは来ない見込み（R-16） | 写し方の設計で決める（失敗のイベント 1 回が約束に合う） |
| MD-22 | `ShowDialog` を既定のボタン 2 つで | なし | 1 回 `"Multiple default buttons provided for the dialog."` | 同じ |
| MD-23 | `ShowDialog` を `options: null` で | 出たアラートの `OK` | 2 回: 同じ呼び出しの中で `"No options provided for the dialog."`、続いてアラートが既定の設定で**出て**、`OK` で `title=OK index=0`（`ValidateDialogOptions` の戻り値を見ずに続け、ブリッジは読めない JSON を既定の設定にする。R-8、C-2） | **既知の差分の候補**: 失敗の 1 回だけでアラートは出さない（写し方の設計で決める） |
| MD-24 | `ShowDialog` を値の無い `SystemSymbol` のアイコンで | なし（アラートは出ない） | 2 回: 同じ呼び出しの中で `"IconConfiguration of type SystemSymbol requires a non-empty value."`、`ShowDialog` が戻った後（dispatcher を通る）に `success=0 error=Invalid dialog configuration: IconConfiguration of type SystemSymbol requires a non-empty value.`（`MacLibrary` も同じ確かめを持つ。R-9） | **既知の差分の候補**: 1 回だけ（C の入口は kind の範囲だけを見て、値の空は完了で `INVALID_PARAMETER`） |
| MD-25 | `ShowFileDialog`・`ShowMultiFileDialog`・`ShowSaveFileDialog` を `allowedContentTypes` に null の要素を入れて（R-21） | なし | 各 1 回 `"Internal error: …"`（`ArgumentNullException` を捕まえる。`MacDialogManager.cs` の各 `Show*`。文の残りは実測で書く） | 同じ（C# の確かめを保つ） |
| MD-27 | `ShowDialog` をボタン `[A, (題 null), C]` で | 出たアラートの `C` | 記録する: 1.x は題の無いボタンを黙って捨てる（`UnityMacDialogManager.swift` 91 行）ので、2 つのボタンのアラートで `C` は `index=1` の見込み（R-16） | **既知の差分**: 入口で `INVALID_PARAMETER`（ボタンの題の `NULL`。`DialogMapping.swift` 110 行）。C# で先に断るかを写し方の設計で決める |

## 4. 確かめないもの

| もの | 理由 |
|---|---|
| アイコンの見た目（色・大きさ・描き方） | 手伝い役は押すだけ。`2.0.0` の写しは C の構造体の欄を Dialog の写し方の設計の単体の試しで確かめる |
| ホストの `abortModal`・`stopModal`（D-1）、取り消し（OP-20） | VM で起こす口が無い。D-1 は既知の差分として写し方の設計に申し送る |
| サンプルの画面（`MacDialogManagerExampleController`） | 段 4 |

## 5. 実装の作業（この表を流すために）

- 手伝い役に `alert-key <本文> escape|return`、`alert-check <本文> <題>`、`alert-help <本文>`（どれも本文でアラートを 1 つに絞る。R2-6）、`panel-disabled <fixture> <項目>`、`panel-choose-many <fixture> <項目,…>`、`panel-confirm` を足す（native-toolkit `CApiApp.swift` の押し方を写し、写した元を記録する）。押す前の確かめは `SystemUI` の R1〜R7 と同じ
- ホストが fixture を作り（pass の準備。`/private/tmp/ntk-uitest-<run>`、run の後に消す）、Player に道を渡す（設定に足す）
- Player の手順に MD-1〜32 の名前で足す。`detail` は上の書き方。数える待ちは 3 秒。1.x では K-1 のため、MD-30 のほかは GC を止める
- 1.x の記録は、15 と 26 で 1 回ずつ流した `detail` を、この文書の 6 章に写す

## 6. 1.x の記録

2026-12-02、1.x（`unity-mac-native-toolkit-1.3.0`、Unity 6000.4.2f1、Mono）。15.8.3: `20261201T184431Z-vm`（全項目）と `D15b`（MD-15・16・18・23・27・30・9 の流し直し。最初の回は MD-15 の押し方の失敗で開いたままのパネルが後の項目を止めた。手伝い役を直した `c3640cf`）。26.6.2: `D26`（全項目、MD-23 は別の回）。予想と違ったものは **太字**。

| ID | 15 | 26 | 予想との照らし |
|---|---|---|---|
| MD-1 | `title=OK index=0 success=1` 1 回 | 同じ | 予想どおり |
| MD-2 | `title=Cancel index=1` 1 回 | 同じ | 予想どおり |
| MD-3 | `title=C index=2` | 同じ | 予想どおり |
| MD-4 | `title=Esc index=1` | 同じ | 予想どおり |
| MD-4b | `escape-closed=0`、`Cancel` で 1 回 | 同じ | 予想どおり（Escape で閉じない） |
| MD-4c | `return-closed=0`、`No` で 1 回 | 同じ | 予想どおり（Return で閉じない） |
| MD-5 | `suppression=1` | 同じ | 予想どおり |
| MD-5b | `suppression=0` で 1 回（欄なしで表示） | 同じ | 予想どおり |
| MD-6 | 3 回: ヘルプ 2 回（`title=<null> index=-1 help=1 success=1`）と `OK` | 同じ | 予想どおり（ヘルプで閉じない） |
| MD-7 | `title=OK index=0` | 同じ | 予想どおり |
| MD-8 | `b-while-a=absent`、`OK-a`・`OK-b` 各 1 回 | 同じ | 予想どおり（順に出る） |
| MD-8b | 同じ | 同じ | 予想どおり |
| MD-9 | `alert=shown`、`front` の後に押して 1 回 | 同じ | 予想どおり（1.x は背景でもアラートを出す） |
| MD-9b | `alert` → `status` の順 | 同じ | 予想どおり（D-2） |
| MD-10 | `count=-1 paths=<null> dir=<null> cancelled=1 success=1` | 同じ | 予想どおり |
| MD-11 | `count=1 paths=a.txt dir=.` | 同じ | 予想どおり |
| MD-12 | `count=1 paths=a.txt` | 同じ | 予想どおり |
| MD-13 | `pic.png` は `disabled`、取り消し | 同じ | 予想どおり |
| MD-14 | `count=2 paths=a.txt,b.txt dir=.` | 同じ | 予想どおり |
| MD-15 | `count=1 paths=dirA` **`dir=dirA`** | 同じ | `dir` は選んだフォルダー |
| MD-16 | `count=2 paths=dirA,dirB dir=.` | 同じ | 予想どおり |
| MD-17 | `count=-1 cancelled=1` | 同じ | 予想どおり |
| MD-18 | `count=1 paths=out.txt dir=.` | 同じ | 予想どおり |
| MD-19 | `count=-1 paths=<null> dir=<null> cancelled=1 success=1` | 同じ | 予想どおり |
| MD-26・26s | `count=-1 cancelled=1`（空の場所でもパネルが出る） | 同じ | 予想どおり |
| MD-20 | 6 つとも同じ呼び出しの中で 1 回ずつ `Title cannot be null or empty.` | 同じ | 予想どおり |
| MD-21 | `No buttons provided for the dialog.` 1 回 | 同じ | 予想どおり |
| MD-21b | `NullReferenceException` が呼び出し側に出て、イベントなし | 同じ | 予想どおり |
| MD-22 | `Multiple default buttons provided for the dialog.` 1 回 | 同じ | 予想どおり |
| MD-23 | 2 回: `No options provided for the dialog.`、続いて既定の設定のアラートで `title=OK` | 同じ | 予想どおり |
| MD-24 | 2 回: C# の `IconConfiguration of type SystemSymbol requires a non-empty value.` と、後から `Invalid dialog configuration: …`。アラートなし | 同じ | 予想どおり |
| MD-25 | 3 つとも `Internal error: Value cannot be null.`（改行）`Parameter name: allowedContentTypes[1] is null.` | 同じ | 予想どおり（文の残りを確定） |
| MD-27 | `title=C index=1`（題の null のボタンは捨てられる） | 同じ | 予想どおり |
| MD-30 | **0 回**（K-1。GC で結果が失われた） | **1 回届いた** | K-1 は GC の時機に依る。15 では失われ、26 では届いた。どちらでも起こりうる不具合として扱う |

最初の 15 の回で、MD-15 の押し方が失敗してパネルが開いたまま残り、後の MD-16・23・27・30・9 の画面が出なかった。これは手伝い役の不具合で、1.x の振る舞いではない（流し直しで MD-23 などは予想どおり）。

## 7. レビュー v1 で直さなかったもの

| 指摘 | 区分 | 理由 | どこで扱うか |
|---|---|---|---|
| R-19〜21（C の記述の揺れ） | C | v2 で書き方をそろえた（`paths=` に統一、本文を ID ごとに） | - |
| R-17 の残り（他の機能での待ちの影響） | B | MD-9b で Dialog の側は記録する。他の機能の表で同じ場面を足すかは、その表で決める | Share・Notification の表 |
| MD-25 の文の残り | C | 実測で書く | 6 章 |
| v2 の R2-2 の ⌘D（`Don't Save`） | B | 題に依る AppKit の振る舞いで、表の項目にしない。理屈は MD-4c と同じ | 写し方の設計で、null の key equivalent を `""` に変えないことを決めれば一緒に直る |

## 8. `2.0.0` の期待（全文）と記録

`2.0.0` の列の決定（[設計 v3](2026-12-02-macos-dialog-cabi-design-v3.md) の 3 章）:

- 1.x と同じ: MD-1〜5b、6（ヘルプは `AlertDialogResult` に 1.x の形で 2 回。D-7）、7、8、8b、10〜19、20〜22、25、26、26s（空の場所は既定の場所。D-8）、27（題の null のボタンは捨てる。D-4 (b)）。取り消しのパネルは 1.x の形 `count=-1 paths=<null> dir=<null> cancelled=1`（D-12）
- 既知の差分: MD-4b・4c（Escape・Return が AppKit の既定どおり。D-6）、MD-9・9p（前面でないと出ない。F-5）、MD-21b（例外でなく失敗 1 回）、MD-23・24（失敗 1 回だけ）、MD-9b（`status` が先。項目の表 v3 の D-2）
- 直ったもの: MD-30・30p（K-1）、MD-31・32（K-2）

期待の全文（`detail`。`Ok` は `suppression=0 help=0 success=1 error=<null>]`、`取消` は `[count=-1 paths=<null> dir=<null> cancelled=1 success=1 error=<null>]`）:

| ID | 期待 |
|---|---|
| MD-1 | `[title=OK index=0 Ok` |
| MD-2 | `[title=Cancel index=1 Ok` |
| MD-3 | `[title=C index=2 Ok` |
| MD-4 | `[title=Esc index=1 Ok` |
| MD-4b | `escape-closed=1 [title=Cancel index=1 Ok` |
| MD-4c | `return-closed=1 [title=Yes index=0 Ok` |
| MD-4d | `return-closed=1 [title=OK index=1 Ok` |
| MD-5 | `[title=OK index=0 suppression=1 help=0 success=1 error=<null>]` |
| MD-5b | `[title=OK index=0 Ok` |
| MD-6 | `[title=<null> index=-1 suppression=0 help=1 success=1 error=<null>]` を 2 回、`[title=OK index=0 Ok` |
| MD-7 | `[title=OK index=0 Ok` |
| MD-8 | `b-while-a=absent [title=OK-a index=0 Ok [title=OK-b index=0 Ok` |
| MD-8b | 記録（15・26 とも MD-8 と同じ） |
| MD-9 | `[title=<null> index=-1 suppression=0 help=0 success=0 error=Failed to showDialog: the app is not in the foreground.] alert=absent` |
| MD-9p | `file[count=-1 paths=<null> dir=<null> cancelled=0 success=0 error=Failed to showFileDialog: the app is not in the foreground.]` |
| MD-9b | 記録（15・26 とも `status[success=0] alert[title=OK …]`。`status` は Notification がまだ「使えない」ため `success=0`。Notification を移す段で流し直す） |
| MD-10・26 | `file取消` |
| MD-11・12 | `file[count=1 paths=a.txt dir=. cancelled=0 success=1 error=<null>]` |
| MD-13 | `helper panel-disabled ok disabled file取消` |
| MD-14 | `multi-file[count=2 paths=a.txt,b.txt dir=. cancelled=0 success=1 error=<null>]` |
| MD-15 | `folder[count=1 paths=dirA dir=dirA cancelled=0 success=1 error=<null>]` |
| MD-16 | `multi-folder[count=2 paths=dirA,dirB dir=. cancelled=0 success=1 error=<null>]` |
| MD-17 | `folder取消` |
| MD-18 | `save[count=1 paths=out.txt dir=. cancelled=0 success=1 error=<null>]` |
| MD-19・26s・32 | `save取消` |
| MD-20 | 6 つとも 1.x の記録と同じ全文（`… in-call=6`） |
| MD-21・21b | `[title=<null> index=-1 suppression=0 help=0 success=0 error=No buttons provided for the dialog.]` |
| MD-22 | `[… success=0 error=Multiple default buttons provided for the dialog.]` |
| MD-23 | `[… success=0 error=No options provided for the dialog.]` |
| MD-24 | `[… success=0 error=IconConfiguration of type SystemSymbol requires a non-empty value.]` |
| MD-25 | 1.x の記録と同じ全文（3 つとも `Internal error: Value cannot be null.`（改行）`Parameter name: allowedContentTypes[1] is null.`） |
| MD-27 | `[title=C index=1 Ok` |
| MD-30 | `gc=done [title=OK index=0 Ok` |
| MD-30p | `gc=done file取消` |
| MD-31 | `alert[title=OK index=0 Ok`、`file`・`multi-file`・`folder`・`multi-folder`・`save` の `取消` |

記録（2026-12-02、dist `31514fd5`、Unity 6000.4.2f1）: 15 の Mono・IL2CPP、26 の Mono・IL2CPP の 4 回とも、全項目が期待の全文と一致した（ゲートを通った）。
