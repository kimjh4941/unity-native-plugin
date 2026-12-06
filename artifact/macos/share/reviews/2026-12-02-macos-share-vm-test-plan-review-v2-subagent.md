# macOS Share の VM のテストの項目の表 v2 のレビュー v2（サブエージェント）

- 記録日: 2026-12-02
- 対象: [../designs/2026-12-02-macos-share-vm-test-plan-v2.md](../designs/2026-12-02-macos-share-vm-test-plan-v2.md)（以下「表」。行番号は v2 のもの）。v1 との差分と、レビュー v1（[サブエージェント](2026-12-02-macos-share-vm-test-plan-review-v1-subagent.md) R-1〜17、[Codex](2026-12-02-macos-share-vm-test-plan-review-v1-codex.md) C-1〜7）の直し方だけを見た。変わっていない行は見直していない
- レビュアー: サブエージェント（general-purpose）。ファイルを読み、git と grep を使っただけ。Unity・xcodebuild・tart・ssh・アプリは動かしていない
- 区分: A1 = 1.x の予想が具体的に誤っているか、1.x と `2.0.0` の差分を見落としていて、一次ソースの根拠があり、予定の回では見つからない。A2 = 予定の回で見つかる。B = 網羅・契約の抜け。C = 書き方

## 0. 根拠の略号

| 略号 | 中身 |
|---|---|
| `C#`・`JB` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Share/MacShareManager.cs`・`MacShareJsonBuilder.cs` |
| `Parser` | native-toolkit `8f06a8a1:mac/UnityMacPlugin/UnityMacPlugin/Share/UnityMacShareJsonParser.swift` |
| `ML-Mgr`・`ML-Repo`・`ML-Pres`・`ML-Err` | 同じコミットの `mac/MacLibrary/MacLibrary/Share/` の `MacShareManager.swift`・`Data/Repository/ShareRepositoryImpl.swift`・`Presentation/SharePickerPresenter.swift`・`Domain/Error/ShareError.swift` |
| `ML-Dlg` | 同じコミットの `mac/MacLibrary/MacLibrary/Dialog/MacDialogManager.swift` |
| `ML2-Mgr`・`ML2-Repo` | native-toolkit 作業木（`d600b523`）の `mac/MacLibrary/MacLibrary/Share/MacShareManager.swift`・`Data/Repository/ShareRepositoryImpl.swift`（`2.0.0`） |
| `CApi-Recv`・`CApi-Map`・`CApiStr` | 作業木の `mac/MacLibraryCApi/MacLibraryCApi/Share/ShareReceiver.swift`・`Share/ShareMapping.swift`・`Common/CApiString.swift` |
| `H` | `dist/1.15.0/mac/include/NativeToolkitC/Share.h` |
| `P2` | `artifact/topics/macos-c-abi/designs/2026-11-29-macos-c-abi-c-abi-design-part2.md` |
| `SUI`・`Drv` | `Tools~/MacUiTests/NtkMacUiTests/SystemUI.swift`・`DriverUITests.swift` |
| `DT3` | `artifact/macos/dialog/designs/2026-12-02-macos-dialog-vm-test-plan-v3.md` |

## 1. レビュー v1 の指摘の直し方

| 指摘 | 判定 | 確かめたこと |
|---|---|---|
| R-1 | 直った | MS-16 を足した。1.x の `performService` は進行中 → `NSSharingService(named:)` だけで前面も基点も見ない（`ML-Pres`:95-113）。文言 `Sharing service unavailable: com.example.unknown.`（`ML-Err`:67-68）。`2.0.0` は `PresenterResolver` が変換と名前の解決より先（`ML2-Repo`:75-85）で `NOT_FOREGROUND`（`CApi-Map`:131）。基本情報の `2.0.0` との差に MP2-20・OP-43 を足す案は入っていない（R2-6） |
| R-2 | 直った | MS-17・18 を足した。`JB`:51-63 が `[null]` を書き、`Parser`:50・52 の `as? [String] ?? []` が一覧を捨てる。`2.0.0` は `CApiStr`:55-56 の `required` で NULL 要素を断る（ピッカーは `CApi-Map`:68-70、名指しは 81-82。名前の確かめ 104 行の後、名前の解決より前）。3 章の `recipients` の行は直していない（R2-7） |
| R-3 | 直った | D-1 と 3 章を直し、MS-15 の `2.0.0` の列を「同じ」にした。`2.0.0` の「以後は受付の後の完了で `SHOW_FAILED`」は `H`:123-125、`ML2-Mgr`:42-43・249-251、`CApi-Map`:129 と合う。ただし D-1 の「以後の `Share`・`ShareViaService` は**すべて**」は 1.x で正しくない（R2-1） |
| R-4 | 直った | MS-6〜9・13・16・16b・18 が「結果を受けた後に `picker-absent`」。`picker-absent` は無ければすぐ返る（`SUI`:464-471、`Drv`:227-229 の 30 秒）。`picker-absent` が失敗したときの後片付け（`front` → `picker-escape`）は書いていない（小さい。R2-7 に含めた） |
| R-5 | 直った | MS-10・12・17 が「Player が結果の有無で `picker-escape` か `picker-absent` を選ぶ」形。ただし新しい MS-19 が同じ形になっていない（R2-3） |
| R-6 | 直った | MS-11b・11c を足した。MS-11b の 1.x（進行中の確かめが名前より先。`ML-Pres`:99-106。保存先は別。`C#`:76-77）と、MS-11c の 1.x（`Share(null)` が `s_onShare` を上書きして取り、閉じた結果は `event` だけ。`C#`:124-128, 224-229）は合う。MS-11b の `Share` を呼ぶ時機が決まっていない（R2-4） |
| R-7 | 直った | D-2 と MS-16b。1.x は変換が先（`ML-Repo`:31-33）、`2.0.0` は `ShareAnchorResolver.resolve` が `converter.convert` より先（`ML2-Repo`:46-53）。`2.0.0` 側の行が D-2 に無い（R2-6） |
| R-8 | 直さない理由が妥当でない | 6 章の「Dialog と Share は 1.x でも 2.0.0 でも別の機能」は `2.0.0` で誤り。R2-2 |
| R-9 | 一部 | 4 章に「各項目の前に `picker-absent`」「MS-14 を最後」を書いた。`picker-absent` は popover が無いことしか見ず、ピッカーの無い進行中（D-1 の形、MS-14 の Copy が報告しなかった時）は見つからない。MS-14 が最後なので実害は小さい。「項目の順を決めた」（16 行）は MS-14 だけ |
| R-10 | 一部 | 4 章 2 つ目に入口の拒否で C が完了を呼ばないことを書いた。ただし挙げたのは MS-17・18・19 だけで、`2.0.0` で同じく入口で断られる MS-10・23（種類が範囲外。`CApi-Map`:107）、MS-24（`value` が NULL。109 行）、MS-25（C# が捨てれば件数 0 で `EMPTY_CONTENT`。51-54 行）が抜けている。MS-23・25 の `2.0.0` の列（`INVALID_PARAMETER` か `EMPTY_CONTENT`）も直っていない |
| R-11 | 直さない理由が妥当 | MS-1 の「（段 2 の実測）」は残るが、5 章を埋める時に実測で置き換わる |
| R-12 | 直った | MS-11 の 1.x に全文・順・数（`event` 2、`call1` 0、`call2` 1）が入った。コードと合う（`ML-Err`:69-70、`C#`:124, 224-229, 248-253） |
| R-13 | 直さない理由が妥当 | MS-25 は記録で決まる。予想はコードから決まる（`JB`:36-39 → `{"items":[]}` → `noValidItems`）ので、書いておけば記録と比べられる |
| R-14 | 一部 | (a) MS-8 に「`<data>` は Player の container の `persistentDataPath`」と足したが、1 章の頭（27 行）は「container の道」のまま。(b) 失敗で省く欄は書いていない。(c) `<from>` の定義に `call1`・`call2` が無く、v2 は `call-share`・`call-service` を足した。(c) は 4 章で Player の手順を書く時に要るので、「記録の時に直す」（6 章）では遅い（R2-5） |
| R-15 | 一部 | D-2 が `ShareRepositoryImpl.swift` を挙げたが、基本情報の 1.x の出どころ（10 行）と `2.0.0` との差（11 行）は v1 のまま |
| R-16 | 一部 | 4 章に「押す前の題の確かめも写す」を足した。MS-14 の `service=Copy` は VM の言語で変わることを書いていない。`picker-choose-copy` を作る時（4 章）に要る |
| R-17 | 直さない理由が妥当 | MS-13 は v2 で手伝い役 `picker-absent` を使うので、手伝い役のある 1 章に置いてよい |
| C-1 | 直った | R-1 と同じ（MS-16） |
| C-2 | 直った | R-3 と同じ。MS-15 の 1.x に「Escape で閉じれば進行中は解ける」と書き、キャンセルの後の再利用であることが分かる |
| C-3 | 直った | R-2 と同じ（MS-17・18） |
| C-4 | 直った | MS-11 が順と「ピッカーを閉じる前に来たか」を書く。手伝い役の列は「出ているピッカーを閉じる」のままで、2 つ目の失敗を受けてから閉じることは Player の側の決めになる（MS-11b・11c の「結果を見てから」と同じ書き方にするとよい） |
| C-5 | 直った | MS-11b。呼ぶ時機は R2-4 |
| C-6 | 一部 | MS-19 で `[文字列, null, Text(null)]` を 1 行で見る。1.x の予想は合う（`JB`:36-39、`Parser`:38-40）。手伝い役が `picker-escape` だけで、`2.0.0` の回で止まる（R2-3） |
| C-7 | 一部 | 結果の後の `picker-absent` で、出て残ったピッカーは 30 秒で失敗として残る（`SUI`:464-471）。Codex の言う「呼び出しから結果までに一度も出ない」の検査とは違い、結果より後に出るピッカー（`2.0.0` の列の待ち）は見逃す。表はこの違いを書いていない（「出ないことを確かめる」16 行は言い過ぎ） |

## 2. 新しい指摘

| ID | 区分 | 該当の ID | 内容 | 根拠 | 直し方の案 |
|---|---|---|---|---|---|
| R2-1 | A1 | D-1、MS-11b、0 章 | **進行中の確かめと項目の変換の順が 1.x と `2.0.0` で逆で、D-1 の「すべて」が 1.x で誤り**。1.x は変換（URL・画像・ファイル）が presenter の進行中の確かめより先なので、ピッカーを出している間（または D-1 の残った進行中）に `Share`/`ShareViaService` へ `not a url` や無いファイルを渡すと `Invalid URL: not a url.` などで失敗し、`already in progress` にならない。`2.0.0` は進行中を受付（列に入れる時）で決め、変換は後なので `SHOW_FAILED`。D-2 は「前面と変換」の順だけを挙げ、この順は 0 章にも項目にも無い。予定の回はどれも「ピッカーの間に正しくない項目」を流さないので見つからない | 1.x: `ML-Repo`:31-32（変換）→ `ML-Pres`:77-80（進行中）、`ML-Repo`:38 → `ML-Pres`:99-102。`2.0.0`: `ML2-Mgr`:245-251（列に入れる時に `alreadyInProgress`）→ `ML2-Repo`:53, 85（変換）、`P2` 6.4（311 行「同時の 2 つ目」） | D-1 を「以後の `Share`・`ShareViaService` は、C# の確かめと項目の変換を通ったものが `A share operation is already in progress.`」に直す。0 章に D-3（進行中と変換の順）を足し、MS-11d を 1 行足す: `Share` のピッカーを出したまま `Share` に `not a url`。1.x は `call2` に `Invalid URL: not a url.`、`2.0.0` は `SHOW_FAILED`（**既知の差分**）。手伝い役は MS-11b と同じ「結果を見てから `picker-escape`」 |
| R2-2 | A1 | 6 章の R-8 の行、0 章 | **6 章の「Dialog と Share は 1.x でも 2.0.0 でも別の機能」は `2.0.0` で誤り**。`2.0.0` のピッカーはライブラリの表示の列で Dialog・パネルと並び、ピッカーを出している間に頼んだ Dialog はピッカーが閉じるまで待つ。1.x の Dialog は `DispatchQueue.main.async` の中ですぐ `runModal` するので、ピッカー（popover）が出ていても待たずに出る（popover がどうなるかは未確か）。「写し方の設計で確かめる」とあるが、`2.0.0` の振る舞いはソースで決まっていて、決まっていないのは 1.x の基準の方で、それは VM でしか取れない。0 章にも載っておらず、写し方の設計に差分として渡らない | `ML2-Mgr`:22-26（「a dialog requested while a picker is shown waits until the picker closed」）・30-31（app の modal の window の間は `noPresenter`）、`ML-Dlg`:320, 666（1.x は main.async の中で `alert.runModal()`）、`DT3`:27（D-2）・113（「Share の表で決める」） | 6 章の理由を直し、0 章に D-4 を足す（「ピッカーの間の Dialog: 1.x はすぐ出る、`2.0.0` はピッカーが閉じるまで待つ」）。1.x の基準を取るなら 1 項目: `Share` のピッカーを出したまま `ShowDialog`（MD-1 の形）。手伝い役は「`alert-absent` か `alert-tap` で出たかを見る → `picker-escape` → 残れば `alert-tap`」とし、2 つの結果の**順**とピッカーが残ったかを記録。流さないなら、その理由（1.x の基準を取らない）を 6 章に書き、Dialog の表 113 行の渡しを閉じる |
| R2-3 | A2 | MS-19 | 手伝い役が `picker-escape` だけ。`2.0.0` の期待は「入口で `INVALID_PARAMETER` の候補」でピッカーが出ないので、`2.0.0` の回で `picker-escape` が 60 秒待って失敗する（R-5 と同じ形。MS-17 は直したが MS-19 は直っていない） | 表 52 行、`Drv`:224-226、`SUI`:443-449 | MS-17 と同じく「結果がまだなら `picker-escape`、あれば `picker-absent`」にする |
| R2-4 | B | MS-11b（MS-11c も書き方を揃える） | **「ピッカーを出したまま」を Player が確かめる手段が無く、呼ぶ時機も決まっていない**。手伝い役にはピッカーが出たことを待つ読みだけの命令が無い（`picker-escape` は閉じてしまう）。1.x は両方の口が `Task { @MainActor }` から主でない async 関数（use case）を経て presenter に戻るので、同じフレームで呼ぶと `ShareViaService` が先に presenter に着くことがある。その時は進行中でないので `call-service` は `Sharing service unavailable: com.example.unknown.` になり、表の予想（`already in progress`）と違う結果が、競争のせいか振る舞いのせいか分からない形で記録される。`2.0.0` は `DispatchQueue.main.async` の順で決まるので起きない | 1.x: `ML-Mgr`:99-101, 123-125（Task と use case）、`ML-Pres`:77-80, 99-106。`2.0.0`: `ML2-Mgr`:245-251。命令の一覧: `Drv`:207-241 | 「Player は `Share` の後 N 秒（例 2 秒）待ってから呼ぶ」と書く。確かめたいなら、手伝い役に読みだけの `picker-present`（ちょうど 1 つの popover を待つ。押さない）を足し、それが `ok` を返してから呼ぶ |
| R2-5 | C | 1 章の頭、MS-11b・11c | `<from>` の定義（27 行）が `event`・`call` のままで、MS-11 の `call1`・`call2`、MS-11b の `call-share`・`call-service` が無い。MS-11c はラベルを決めていない。MS-11b・11c の 1.x に `event` の数（どちらも 2）が無い（コードから決まる: 失敗と閉じた結果の 2 回） | 表 27・41・46・47 行、`C#`:224-237 | 27 行に呼び出しのラベルの規則を足し、MS-11c は `call-share`・`call-null` とする。MS-11b・11c の 1.x に「`event` 2」を書く |
| R2-6 | C | 基本情報、D-1・D-2、MS-16 | 出典の行が足りない。D-1 は `SharePickerPresenter.swift` の行が無い（131-135・172-178・189-202）。D-2 は `2.0.0` の側の行（`ML2-Repo`:46-53・75-85）が無い。MS-16 の「名前を探す前に前面を見る」の根拠は `ShareReceiver.swift` 27〜28 行（`.foreground` を渡すだけ）ではなく `ML2-Repo`:75-85。基本情報の 11 行に MP2-20（`P2` 47 行）・OP-43（424 行）が無い | 各行 | 行を足す |
| R2-7 | C | 3 章・4 章・6 章 | (a) 3 章の `recipients`・`subject` の行は「MS-13 の『無いサービス』だけ流す」のままだが、v2 は MS-16・18 でも無いサービスを使い、MS-18 は `recipients` の null を見る。(b) 4 章に `picker-absent` が失敗した時の後片付け（`front` → `picker-escape`）と、その後の項目を止めるかが無い（R-4・R-9 の案）。(c) 6 章の「v2 で済ませた範囲（MS-13 の 1 章のまま、出典の行）」が何を直し何を残したか読めない | 表 71・77・92 行 | (a) 「MS-13・16・18 の無いサービスだけ流す」。(b) 4 章に 1 文足す。(c) R-11〜17 を 1 行ずつ「直した・残した」で書く |

件数: A1 = 2（R2-1、R2-2）、A2 = 1（R2-3）、B = 1（R2-4）、C = 3（R2-5〜7）。

## 3. 確かめて問題が無かったもの（変わった行）

- D-1 の `2.0.0`: 報告しないサービスは契約の外で、以後は受付の時点で `SHOW_FAILED`（`H`:123-125、`ML2-Mgr`:42-43、`P2` 309 行）
- MS-11 の 1.x: どちらの `Task` が先に presenter に着いても、先に届くのは断りの失敗なので `call2` が取る（`C#`:124, 226-227）。`2.0.0` は 2 つ目が受付の後の完了で `SHOW_FAILED`（`H`:128-131、`ML2-Mgr`:249-251）
- MS-11b の `2.0.0`: 進行中は列に入れる時に決まり、前面と名前の解決より先なので `SHOW_FAILED`（`ML2-Mgr`:245-251、`ML2-Repo`:75-87）
- MS-11c: 1.x は `call`（null の側）に `No shareable items were provided.`、閉じた結果は `event` だけ（`C#`:124-128, 224-229）
- MS-16b: 1.x は背景でも変換が先で `Invalid URL: not a url.`（`ML-Repo`:31-33、`ML-Err`:59-60）、`2.0.0` は基点の解決（前面）が先で `NOT_FOREGROUND`（`ML2-Repo`:46-53、`CApi-Map`:131）
- MS-17: 1.x は除く一覧が消えてピッカーが出る。`2.0.0` は C# が null をそのまま渡せば入口で `INVALID_PARAMETER`（`CApi-Map`:68-70、`CApiStr`:55-56）
- MS-18: 1.x は受け手が捨てられ名前で失敗（`Parser`:50、`ML-Pres`:103-106）。`2.0.0` は名前（`CApi-Map`:91-95）→ 項目 → 受け手（81-82）の順で、名前の解決（完了の側）より前に `INVALID_PARAMETER`
- MS-19 の 1.x: null の項目は `JB`:36-39 が捨て、`"value":null` は `Parser`:38 の `as? String` で落ち、文字列だけでピッカーが出る
- 4 章の「1.x の進行中はプロセス全体」: presenter は `MacShareManager.shared` の 1 つ（`ML-Mgr`:54, 63-65、`ML-Repo`:23）
