# macOS Dialog の VM のテストの項目の表 v2 のレビュー（サブエージェント、2 回目）

- 記録日: 2026-12-02
- 対象: [../designs/2026-12-02-macos-dialog-vm-test-plan-v2.md](../designs/2026-12-02-macos-dialog-vm-test-plan-v2.md)（以下「表」）。v1 との差分だけを見た
- 範囲: (a) レビュー v1 の指摘（[サブエージェント](2026-12-02-macos-dialog-vm-test-plan-review-v1-subagent.md) の R-1〜R-21、[Codex](2026-12-02-macos-dialog-vm-test-plan-review-v1-codex.md) の C-1〜C-8）が v2 で正しく直ったか。(b) v2 で変えた・足した所（0 章の K-2・D-1・D-2、MD-4b・5b・6・8・9・9b・14・16・26・31・32・21b・23・24・27、2 章の道の決まり）。変わっていない所は見ていない
- レビュアー: サブエージェント（general-purpose）。ファイルを読み、git と grep を使っただけ。Unity・xcodebuild・tart・ssh・アプリは動かしていない
- 区分: A1 = 1.x の予想の具体的な誤りか、1.x と `2.0.0` の差分の見落としで、一次ソースの根拠があり、予定の回では見つからない。A2 = 予定の回で見つかる。B = 網羅・契約の抜け。C = 書き方

## 0. 根拠の略号

| 略号 | 中身 |
|---|---|
| `C#` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Dialog/MacDialogManager.cs` |
| `Types` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/Dialog/DialogTypes.cs` |
| `Disp` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/Common/UnityMainThreadDispatcher.cs` |
| `Br` | native-toolkit `git show 8f06a8a1:mac/UnityMacPlugin/UnityMacPlugin/Dialog/UnityMacDialogManagerBridge.m` |
| `UMDM` | 同じコミットの `mac/UnityMacPlugin/UnityMacPlugin/Dialog/UnityMacDialogManager.swift` |
| `ML130` | 同じコミットの `mac/MacLibrary/MacLibrary/Dialog/MacDialogManager.swift` |
| `ML130-Icon` | 同じコミットの `mac/MacLibrary/MacLibrary/Dialog/IconConfiguration.swift` |
| `NPH130` | 同じコミットの `mac/MacLibrary/MacLibrary/Notification/Presentation/Permission/NotificationPermissionHelper.swift` |
| `H` | native-toolkit `dist/1.15.0/mac/include/NativeToolkitC/Dialog.h` |
| `Map`・`Recv` | native-toolkit `mac/MacLibraryCApi/MacLibraryCApi/Dialog/DialogMapping.swift`・`DialogReceiver.swift` |
| `ML2` | native-toolkit HEAD の `mac/MacLibrary/MacLibrary/Dialog/`（`MacDialogManager.swift`、`Presentation/AlertPresenter.swift`・`DialogResponseMapper.swift`・`PanelPresenter.swift`） |
| `SUI`・`Drv` | `Tools~/MacUiTests/NtkMacUiTests/SystemUI.swift`・`DriverUITests.swift` |
| `NT-UI` | native-toolkit `mac/MacLibraryCApiUITests/DialogCApiUITests.swift`、`Support/CApiApp.swift` |
| `Plan` | `artifact/topics/macos-c-abi-2/designs/2026-12-01-macos-c-abi-2c-plan-design-v2.md` |
| `1a9` | `artifact/topics/macos-c-abi-handoff/results/2026-11-23-macos-c-abi-1a9-results.md`（M-8: `runModal` の間の Unity のループ） |

## 1. レビュー v1 の指摘の扱い

| 指摘 | v1 の要点 | 判定 | 根拠・残り |
|---|---|---|---|
| R-1 | 背景からの呼び出しの `NOT_FOREGROUND` | 直った | MD-9（表 43 行）。`Recv`:29 で 3 つの受け口とも `.foreground` 固定なので、`2.0.0` の差分はアラート 1 つで足りる。パネルの 1.x の背景の振る舞いは記録されないが、R-1 の要（差分を回で出す）は満たす。流し方の書き方は R2-6 |
| R-2 | 既定でないボタンの key equivalent（null → `""`） | 一部 | MD-4b（表 37 行）で Escape は直った。行番号（`UMDM`:93、`ML130`:656-662、`ML2` `AlertPresenter.swift`:76-82）も合う。R-2 の MD-2c（既定なしで Return）と、同じ仕組みの Cmd-D（題 `Don't Save`）は差分の一覧にも無い（R2-2） |
| R-3 | 欄なしで抑止の題 | 直った | MD-5b（表 39 行）。`H`:170-176、`Map`:85-87 と合う。1.x は `ML130` の `suppressionButton?.title` の設定だけで欄を出さない |
| R-4 | 空の `directoryPath` | 一部 | 開くパネルは MD-26（表 65 行）で直った（`Br`:105-109、`H`:191-193・207-209、`Map`:215-220 と合う）。保存のパネルは「MD-26s」と名前だけで、行が無い。名前の既定の null のまま書くと 1.x が落ちる（R2-3） |
| R-5 | 保存の名前の NULL | 直った | K-2 に `Br`:333 を足し、MD-32（表 67 行）を足した。`Map`:202 で `2.0.0` は名前なしとして受ける。native-toolkit への知らせは書いていない（`d600b523` の記録は message の NULL だけ）。直すかは利用者の判断でよいが、K-2 の行に「知らせたか」を書くと追いやすい |
| R-6 | 1.x のヘルプはアラートを閉じない | 直った | MD-6（表 40 行）。`ML130`:327（`helpButtonHandler = completion`）、821-835（`alertShowHelp` は `true` を返す）、`Br`:56-58（`callback(NULL, -1, …, YES, YES, NULL)`）と合う |
| R-7 | ヘルプを押す命令が無い | 直った | 5 章に `alert-help`。ただし引数にアラートの本文が無い（R2-6） |
| R-8 | MD-23 はアラートが出る | 直った | 表 79 行。`C#`:144-148・362・367、`UMDM`:101-103（`"null"` は辞書にならず既定のまま）、`ML130`:316-320 と合う。GC の停止は 5 章で全項目（MD-30 のほか） |
| R-9 | MD-24 はアラートが出ず、2 回目は後で | 直った | 表 80 行。`ML130-Icon`:94-147（値が無くても `IconConfiguration` を返す）、151-157（同じ文言）、`ML130`:316-318・787-814（同期の失敗）と合う。「次のフレーム」の言い方は R2-11 |
| R-10 | 取り消しの `_directory` | 直った | MD-10・17・19 に `""` と native-toolkit への問いを書いた。開くパネルの根拠の行が違う（R2-5） |
| R-11 | `/tmp` と `/private/tmp` | 直った | 2 章（表 51 行）。C# でどう解くかが無い（R2-8） |
| R-12 | MD-8 のボタンの題、順の予想、MD-8b | 一部 | ボタン `OK-a`・`OK-b`、a → b の予想、b が出ていないことの確かめは直った（`ML130`:320・666 と `1a9` M-8 の A の形で、main queue の block の中の `runModal` の間は次の block が走らない）。R-12 の MD-8b（a を出している間に b を呼ぶ）は足しておらず、7 章にも理由が無い |
| R-13 | `abortModal` の 1.x | 直った | D-1（表 24 行）と 4 章。`ML130`:687-699（`max(0, index)` で 0）、`ML2` `DialogResponseMapper.swift`:47-48・59・72 と `Map`:277（1306 → 7）と合う |
| R-14 | 複数の選択で 2 つ選ぶ | 直った | MD-14・16 と `panel-choose-many`。フォルダーの選択はまだ誰も VM で押していない（R2-4） |
| R-15 | K-2 の確かめを 6 つの `Show*` に | 直った | MD-31（表 66 行）。`Br`:40・96・159・218・269・332 と `Map`:89・195・201 が合う |
| R-16 | ボタンの題の null、`buttons` の null | 直った | MD-21b（`C#`:329 の `buttons.Length` で NRE）、MD-27（`UMDM`:91 で捨てる、`Map`:110 で入口の拒否）、MD-20 にボタンを書いた。MD-21b の手順の書き方は R2-9 |
| R-17 | ダイアログの間の main queue の待ち | 直った（1.x の側） | D-2 と MD-9b。1.x の予想は `NPH130`:49-52（完了を `DispatchQueue.main.async`）と `1a9`:163-174（Unity のループは `runModal` の間も回り、GCD の中の形では main queue の仕事が閉じた後にまとめて来た）で裏が取れる。`2.0.0` の側は Dialog の段では比べられない（R2-1） |
| R-18 | 1.x の出どころ | 直った | 基本情報の `8f06a8a1`、`MacLibrary/Dialog` を足した |
| R-19 | 書き方の揺れ | 一部 | `paths=` にそろい、MD-24 の手伝い役も無くなった。残り: MD-19（表 64 行）は今も「見込み（実測で直す）」だが `Br`:361-363 で決まる。MD-20（表 75 行）はパネルのイベントもアラートの形（`title=… index=…`）で書いている（`C#`:408・511・615・674・741 はパネルの形 `count=-1 paths=<null> dir=<null> cancelled=0 success=0`）。MD-21・22・25 は `detail` の形でない。7 章の「v2 で書き方をそろえた」は言い過ぎ |
| R-20 | 題・本文・ボタンの並び | 直った | 29 行の「本文は ID ごとに」と MD-4 のボタンの並び |
| R-21 | MD-25 の文言と 3 つの `Show*` | 一部 | 文言を実測で書くのは妥当（`ArgumentNullException(string)` の Message は実行環境で形が違う）。`ShowMultiFileDialog`・`ShowSaveFileDialog`（`C#`:528・758）への広げは触れておらず、7 章にも無い |
| C-1 | = R-6 | 直った | 同上 |
| C-2 | = R-8 | 直った | 同上 |
| C-3 | = R-3 | 直った | 同上 |
| C-4 | = R-4 | 一部 | 同上（保存のパネルの行が無い） |
| C-5 | = R-5 | 直った | 同上 |
| C-6 | ヘルプの通知を別に数える | 直った | MD-6 の `2.0.0` の列（`H`:227-229）。29 行の数え方も「ヘルプは完了とは別のイベント」 |
| C-7 | MD-8 を呼び出しごとに数える | 直った | 同 R-12 |
| C-8 | 複数の選択 | 直った | 同 R-14 |

## 2. 新しい指摘

| ID | 区分 | 該当の ID | 内容 | 根拠 | 直し方の案 |
|---|---|---|---|---|---|
| R2-1 | B | MD-9b、D-2 | `2.0.0` の列（「閉じる前に完了が来る見込み」）は、Dialog の段では空振りになる。段 3 の順は Dialog → Share → Clipboard → Notification で、3-S の後、まだ移していない機能は「使えない」で完了する。Dialog を移した回では `GetAuthorizationStatus` は「使えない」で（アラートと関係なく）すぐ完了するので、`2.0.0` が main queue を塞がないことを何も確かめない。Share も代わりにならない（`2.0.0` では Dialog と Share の画面が同じ待ち行列に並ぶ）。また「完了が来る時」を何で測るかが無い | `Plan`:151・154・155、`ML2` `MacDialogManager.swift`:15-21、`NPH130`:49-52、`ML130`:320-337（1.x はアラートの完了を `runModal` の直後に同じ block の中で呼ぶ）、`1a9`:163-174 | 観測の形を「2 つのイベントの順」にする（1.x: `AlertDialogResult` → Notification の完了。`2.0.0`: Notification の完了 → `AlertDialogResult`）。`2.0.0` の列は「Dialog の段では Notification が使えないので比べない。Notification を移した段で流す」に直し、その段の表に申し送る |
| R2-2 | B | MD-4b、0 章 | null → `""` の写しで消えるのは Escape だけではない。既定のボタンが無いアラートでは、1.x は 1 つ目のボタンにも `""` を設定して AppKit の自動の Return を消す。題 `Don't Save` の Cmd-D も同じ。`2.0.0` は `NULL` を設定しないので残る。MD-4b は Escape の 1 つしか差分の候補に書いておらず、写し方の設計で「`NULL` をそのまま渡し、Escape を既知の差分にする」と決めると、Return と Cmd-D の差分が一覧から漏れる | `Types`:34-41（既定でないボタンは null のまま）、`UMDM`:93、`ML130`:658-662、`ML2` `AlertPresenter.swift`:78-82、`H`:143-144 | MD-4b の `2.0.0` の列を「既定でないボタンの key equivalent の null の扱い全体（Escape・Return・Cmd-D）」と書き、0 章に D-3 として載せる。回で確かめるなら MD-4c（`A`・`B`、既定なし、Return を押す）を足す |
| R2-3 | A2 | MD-26 | 「保存のパネルも同じ（MD-26s）」は行が無い。`ShowSaveFileDialog` の名前の既定は null なので、`ShowSaveFileDialog("NTK MD-26s", "m", directoryPath: "")` の形で書くと、1.x は K-2（`Br`:333）で落ち、その回の残りが流れない | `C#`:734・798、`Br`:333、表 65 行 | MD-26s の行を立て、`ShowSaveFileDialog("NTK MD-26s", "m", "out.txt", null, "")` → `panel-cancel`、1.x `count=-1 cancelled=1`、`2.0.0` は MD-26 と同じ、と書く |
| R2-4 | A2 | MD-16（MD-15 も） | フォルダーを選ぶ押し方は、native-toolkit でも、このリポジトリでも、まだ VM で押していない（native-toolkit の VM の試験はファイルの `a.txt` だけ）。`panel-choose` は確定の前に、場所のポップアップが fixture であることを求める（R7）。フォルダーの開くパネルの列の表示でフォルダーを選ぶと、その中身の列が開き、ポップアップがそのフォルダーに変わる見込みがあり、そうなると `wrong-folder` で止まる。`dir` も fixture でなく選んだフォルダーになりうる（1.x・`2.0.0` とも `panel.directoryURL`） | `NT-UI` `DialogCApiUITests.swift`:125-145（CD7 は `a.txt` だけ）、`SUI`:344・351（確定の前の `requireFixture`）・362-366、`ML130`:765、`ML2` `PanelPresenter.swift`:52-55 | 5 章に「フォルダーの選択は未経験。最初の回で R7 の振る舞いを見て、要れば確定の前の確かめを『fixture か fixture/<項目>』にする」と書く。MD-15・16 の `dir` は「記録する」にする |
| R2-5 | C | MD-10・17 | 開くパネルの取り消しの `_directory` の `""` の根拠に `Map`:244 を挙げているが、244 行は保存のパネルの行。開くパネルの `""` は `MacLibrary` の `DialogResponseMapper.swift`:58。また `Map`:225-227 の注は「as 1.x said」と書くが、1.x のブリッジは取り消しで `NULL` を渡す（`Br`:132・363。`""` は `ML130`:593・776 の層まで） | `Map`:225-227・244、`ML2` `DialogResponseMapper.swift`:58・71、`Br`:132・363 | MD-10 の根拠を `DialogResponseMapper.swift` 58 行に直す。native-toolkit への問いに「1.x の C の層は NULL だった」を添える |
| R2-6 | C | 5 章、MD-4b・5・6・9 | 足す命令の `alert-key escape`・`alert-check <題>`・`alert-help` に、アラートを探す本文の引数が無い。R2（ちょうど 1 つ）は本文で探す前提で、native-toolkit の `pressHelp` も本文で見つけたアラートの上で押す。`alert-key` は鍵を送るので、`picker-escape` と同じく前面の確かめ（R8）が要る。「3 秒後に残っていれば」（MD-4b・9）は、今の命令では `alert-absent 3000 <本文>` の失敗で表すことになる | `SUI`:265-268・271-273、`SUI`:451-457（R8）、`NT-UI` `CApiApp.swift`:540-544、`Drv`:213-217 | `alert-key <本文> escape`、`alert-check <本文> <題>`、`alert-help <本文>` にし、`alert-key` に R8 を付ける。MD-4b・9 の流れを「`alert-absent 3000 <本文>` → 失敗なら `front`・`alert-tap`」と書く |
| R2-7 | C | MD-14・16 | `paths=a.txt,b.txt` は順を前提にしているが、`panel.urls` の順は約束されていない（1.x も `2.0.0` も同じ `urls`） | `ML130`:759-760、`ML2` `PanelPresenter.swift`:54 | `paths` は並べ替えてから書き、受けた順は別に記録する |
| R2-8 | C | 2 章 | 「両側の symlink を解く」を C# でどうするかが無い。保存のパネルの道（`out.txt`）はまだ無いファイルで、Unity の Mono の .NET には道の途中の symlink を解く API が無い | 表 51 行、`NT-UI` `DialogCApiUITests.swift`:149-154（native-toolkit は Swift の `resolvingSymlinksInPath`） | 「先頭の `/tmp/` を `/private/tmp/` に替えてから比べる」と決めて書く（fixture は `/private/tmp/ntk-uitest-` に限られる。`SUI`:424-431） |
| R2-9 | C | MD-21b | 1.x は呼び出し側に例外が出るので、手順が捕まえないとコルーチンが止まり、その項目が pass/fail を返さない | `C#`:329 | 5 章に「MD-21b は呼び出しを try/catch で包み、例外の型を `detail` に書く」と足す |
| R2-10 | C | MD-8 | 「**命令を足す**: `alert-absent` の本文あり、既にある」は矛盾した書き方。`alert-absent <ms> <本文>` は既にある | `Drv`:213-217 | 「命令を足す」を消す |
| R2-11 | C | MD-24 | 「次のフレーム」は、ネイティブの呼び出し自体が dispatcher に積まれ（`C#`:370）、その中の同期の失敗が同じ dispatcher の回で処理される（`Disp`:59-62 は積まれた物も同じ回で流す）ことから来る。ハーネスのコルーチンから呼べば次のフレームだが、要は「`ShowDialog` から戻った後」 | `C#`:370-386、`Disp`:55-64、`ML130`:316-318 | 「`ShowDialog` から戻った後（dispatcher の回。コルーチンからなら次のフレーム）」と書く |

## 3. 確かめて問題が無かったもの（v2 で変えた所）

- K-2 の行番号 40・96・159・218・269・332・333（`Br`）と、C# の既定の null（`C#`:401・504・609・668・734）
- D-1 の 1.x（`ML130`:687-699）と `2.0.0`（`DialogResponseMapper.swift`:47-48・59・72、`Map`:277）
- D-2 の 1.x と `2.0.0` の書き方（`ML2` `MacDialogManager.swift`:15-21）。MD-9b の 1.x の前提（Player が 1 秒後に呼べる）は `1a9` M-8 で Unity のループが `runModal` の間も回ることから成り立つ
- MD-5b の `2.0.0`（`H`:174、`Map`:86）
- MD-6 の 1.x の 3 回と `2.0.0` のヘルプのコールバック（`H`:227-229、`Recv`:96-103）
- MD-8 の a → b（`ML130`:320・666、`1a9`:168、`H`:231）
- MD-9 の `2.0.0`（`Recv`:29、`ML2` `MacDialogManager.swift`:55-56）。ハーネスは `runInBackground` を立てる（`MacHarnessRunner.cs`:38）ので、背景でも 1.x の `ShowDialog` は呼ばれる
- MD-23 の 2 回（`C#`:144-148・362-386、`UMDM`:101-103）
- MD-24 の文言（`ML130`:24-25 の `Invalid dialog configuration: ` と `ML130-Icon`:156）
- MD-27 の 1.x（`UMDM`:90-96、`ML130`:666-680 の番号は渡したボタンの並び）と `2.0.0`（`Map`:110、`H`:172）
- MD-31・32 の `2.0.0`（`Map`:89・195・201-202）
