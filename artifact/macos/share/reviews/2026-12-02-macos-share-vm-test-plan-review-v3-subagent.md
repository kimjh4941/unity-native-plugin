# macOS Share の VM のテストの項目の表 v3 のレビュー v3（サブエージェント）

- 記録日: 2026-12-02
- 対象: [../designs/2026-12-02-macos-share-vm-test-plan-v3.md](../designs/2026-12-02-macos-share-vm-test-plan-v3.md)（以下「表」。行番号は v3 のもの）。v2 との差分（D-1、D-3、D-4、MS-11b、MS-11d、MS-11e、MS-16 の根拠、MS-19、4 章、6 章）と、レビュー v2（[サブエージェント](2026-12-02-macos-share-vm-test-plan-review-v2-subagent.md) R2-1〜7、[Codex](2026-12-02-macos-share-vm-test-plan-review-v2-codex.md) C2-1・C2-2）の直し方だけを見た。変わっていない行は見直していない
- レビュアー: サブエージェント（general-purpose）。ファイルを読み、git・grep と `scripts/check_design_consistency.py` を使っただけ。Unity・xcodebuild・tart・ssh・アプリは動かしていない
- 区分: A1 = 1.x の予想が具体的に誤っているか、1.x と `2.0.0` の差分を見落としていて、一次ソースの根拠があり、予定の回では見つからない。A2 = 予定の回で見つかる。B = 網羅・契約の抜け。C = 書き方

## 0. 根拠の略号

| 略号 | 中身 |
|---|---|
| `C#` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Share/MacShareManager.cs` |
| `ML-Mgr`・`ML-Repo`・`ML-Pres`・`ML-UC` | native-toolkit `8f06a8a1` の `mac/MacLibrary/MacLibrary/Share/` の `MacShareManager.swift`・`Data/Repository/ShareRepositoryImpl.swift`・`Presentation/SharePickerPresenter.swift`・`Application/UseCase/ShareUseCases.swift` |
| `ML-Bridge` | 同じコミットの `mac/UnityMacPlugin/UnityMacPlugin/Share/UnityMacShareManager.swift` |
| `ML-Dlg` | 同じコミットの `mac/MacLibrary/MacLibrary/Dialog/MacDialogManager.swift` |
| `ML2-Mgr`・`ML2-Repo`・`ML2-Dlg` | native-toolkit HEAD（`d600b523`）の `mac/MacLibrary/MacLibrary/Share/MacShareManager.swift`・`Share/Data/Repository/ShareRepositoryImpl.swift`・`Dialog/MacDialogManager.swift` |
| `CApi-Map`・`CApi-Recv` | HEAD の `mac/MacLibraryCApi/MacLibraryCApi/Share/ShareMapping.swift`・`ShareReceiver.swift` |
| `H` | HEAD の `dist/1.15.0/mac/include/NativeToolkitC/Share.h` |
| `SUI`・`Drv` | `Tools~/MacUiTests/NtkMacUiTests/SystemUI.swift`・`DriverUITests.swift` |
| `DT3` | `artifact/macos/dialog/designs/2026-12-02-macos-dialog-vm-test-plan-v3.md` |
| `DR2` | `artifact/macos/dialog/reviews/2026-12-02-macos-dialog-vm-test-plan-review-v2-subagent.md` |

## 1. レビュー v2 の指摘の直し方

| 指摘 | 判定 | 確かめたこと |
|---|---|---|
| R2-1 | 直った | D-1 を「項目の変換を通ったものが `already in progress`」に直し、D-3 と MS-11d を足した。行の引用はどれも合う: 1.x は変換 `ML-Repo`:31・38 → 進行中 `ML-Pres`:77-80・99-102。`2.0.0` は `ML2-Mgr`:245-251 で列に入れる時に `alreadyInProgress`、変換は `ML2-Repo`:53・85。URL の正しさは C の入口で見ない（`CApi-Map`:46-48「What the values mean … the library decides in the completion」）ので、MS-11d の `2.0.0` の `SHOW_FAILED`（`CApi-Map`:129）も合う。D-1 の文はまだ狭い（R3-5） |
| R2-2 | 一部 | D-4 と MS-11e を足し、6 章の誤った理由を消した。D-4 の引用（`ML2-Mgr`:22-26、`ML-Dlg`:320・666）は合う。ただし MS-11e は「アラートが出るか」しか記録せず、Dialog の表 113 行が渡した「他の機能の完了の待ち」（Dialog の D-2）を記録しない。それで申し送りを「閉じる」と書いている（R3-1） |
| R2-3 | 直った | MS-19 の手伝い役を結果で分けた。ただし MS-10・17 と同じく、Player が「結果をまだ受けていない」と決める時（何秒待つか）が無い。`2.0.0` で C# の包みが断れば次のフレームに結果が来るので、呼んだ直後に決めると `picker-escape` に進み 60 秒で失敗する（`Drv`:224-226）。Codex の C2-1 の「待機期間・打切り条件も書く」の残り |
| R2-4 | 直った | MS-11b・11d・11e が `picker-present` で確かめてから呼ぶ。1.x はピッカーが見えた時点で continuation が入っている（`ML-Pres`:86-91 で continuation を入れてから `show`）ので、確かめとして足りる。`picker-present` は手伝い役にまだ無い（`Drv`:207-241）ことを 4 章 86 行が書いている。MS-11c は揃えていない（Share(null) は C# だけなので競争は起きず、実害は無い） |
| R2-5 | 一部 | 1 章の頭（31 行）に呼び出しの書き分けの規則を足した。MS-11c のラベル（`call-share`・`call-null`）と、MS-11b・11c・11d の `event` の数（1.x はどれも 2）は書いていない（R3-7） |
| R2-6 | 一部 | MS-16 の根拠を HEAD の `ShareRepositoryImpl.swift` 75〜85 行に直した。合う（`ML2-Repo`:75-83 で `PresenterResolver`、85 で変換、名前は presenter の中）。D-1 の `SharePickerPresenter.swift` の行（131-135・172-178・189-202）、D-2 の `2.0.0` の行（`ML2-Repo`:46-53）、基本情報の MP2-20・OP-43 は足していない |
| R2-7 | 一部 | (b) は 4 章 84 行の 2 文目（`picker-absent` が失敗したら Escape で閉じる）で直った。(a) 3 章 77 行の `recipients` の行は「MS-13 の『無いサービス』だけ流す」のまま、(c) 6 章 99 行の R-11〜17 の行も v2 のまま。どちらも 6 章に「直さない」と書いていない（R3-7） |
| C2-1 | 一部 | 手伝い役の分岐は R2-3 と同じく直った。null の項目と `value` が null の項目を分ける案は、MS-24（`value` null だけ）と MS-25（`[null]` だけ）が既にあるので要らない。待つ時間は R2-3 の欄のとおり残る |
| C2-2 | 直し方が誤り | 4 章 84 行に「項目の前に `Share` を呼び、結果が来ないまま 5 秒たったら残った進行中とみなす」を足したが、判定が逆（R3-2） |

## 2. 新しい指摘

| ID | 区分 | 該当の ID | 内容 | 根拠 | 直し方の案 |
|---|---|---|---|---|---|
| R3-1 | A1 | MS-11e、D-4 | **1.x はアラートを開いている間、Share の完了が来ない。MS-11e は完了の順を記録せず、`2.0.0` との順の逆転を見落とす**。1.x の Dialog は `main.async` の塊の中で `runModal` するので、閉じるまで main queue の他の仕事が進まない（Dialog の表の D-2。1.x の回で「閉じた後にまとめて来た」と実測済み）。1.x の Share の完了は `Task { @MainActor }` の中で await から戻って呼ばれるので main queue を要る。よって MS-11e の 1.x は、ピッカーが Escape でいつ閉じても、Share の `event`・`call` は**アラートの結果の後**に来る。`2.0.0` はアラートがピッカーの閉じた後に出る（D-4）ので、Share の結果が**先**、アラートの結果が後。表の 1.x の列は「アラートが出る見込み」、`2.0.0` の列は「閉じた後に出る」だけで、2 つの完了の順も Dialog の結果も `detail` に入らないので、予定の回はこの差を記録しない。それなのに D-4 は「Dialog の表 113 行の申し送りは、この項目で閉じる」と書く。113 行が渡したのは R-17 の残り（他の機能の完了が 1.x のダイアログの間待つこと）で、まさにこの順 | 1.x: `ML-Dlg`:320-337（`main.async` の中で `executeDialog`）・666（`runModal`）、`ML-Mgr`:99-107（完了は `Task { @MainActor }` の中）、`DT3`:27（D-2）・48（MD-9b）・113、`DR2`:49（実測で main queue の仕事が閉じた後に来た）。`2.0.0`: `ML2-Dlg`:15-20（「While it is open, other work queued on the main queue and on the main actor keeps running … before, it waited」）、`ML2-Mgr`:22-26 | MS-11e の `detail` に Dialog の結果（`[dialog title=… ]`）と Share の結果を受けた**順**で並べ、手伝い役の各手順の後の時点も残す。1.x の予想に「Share の `event`・`call` はアラートの結果の後（main queue が `runModal` の塊に塞がれる。Dialog の D-2）」、`2.0.0` の期待に「Share の結果が先、アラートは閉じた後に出て、その結果が後」と書く。D-4 にこの順を 1 文足す |
| R3-2 | A2 | 4 章 84 行（C2-2・R-9 の直し） | **残った進行中の確かめの判定が逆**。空いている時、有効な `Share` はピッカーを出して閉じるまで結果を返さないので、「結果が来ないまま 5 秒」は**空いている時に必ず**起き、毎回回を止める。残った進行中がある時は、1.x は変換の後すぐに `already in progress`（`ML-Pres`:77-80）、`2.0.0` は受付の直後に `SHOW_FAILED`（`ML2-Mgr`:245-251、`H`:128-130）で**すぐ結果が来る**ので見逃す。また、正しくない項目の `Share` を確かめに使うと、1.x は変換が先（D-3）なので進行中を見られない | `ML-Repo`:31-32、`ML-Pres`:77-91、`ML2-Mgr`:245-251、`H`:128-130 | Codex の C2-2 の案どおり、確かめは `ShareViaService("com.example.unknown", 文字列)` にする（画面を出さない）。空いていれば 1.x は `Sharing service unavailable: com.example.unknown.`（`ML-Pres`:99-106）、`2.0.0` は `NO_SHARE_TARGET`。`already in progress`・`SHOW_FAILED` なら回を止める。Player はこの確かめの `event` を項目の数に入れない（`ShareCompleted` は両方の口で鳴る。`C#`:228・236） |
| R3-3 | A2 | MS-11e の手伝い役 | (a) 1.x ではアラート（app modal）を出したまま `picker-escape` を送る順になっている。modal の間、Escape は popover に届かない見込みで、`pickerEscape` は押した後に閉じたかを見ない（`SUI`:443-461）ので `ok` のままピッカーが残り、後の項目の前の `picker-absent` で 30 秒止まる。transient の popover がアラートで先に閉じていれば、逆に `picker-escape` が 60 秒待って失敗する。(b) 「`alert-absent` で 0 ms かどうか」の 0 ms は引数の範囲外（500〜30000。`Drv`:213-217）で `bad-argument` になる | `SUI`:298-311（`alert-absent` は消えるまで待つだけ）、`SUI`:443-461、`Drv`:213-229 | 1.x の流れを「3 秒後に `alert-absent 500 NTK MS-11e`（`fail` ならアラートがある）→ あれば先に `alert-tap … OK` → `picker-absent` が通らなければ `picker-escape`」にする。`2.0.0` は「`alert-absent 500` が `ok` → `picker-escape` → `alert-tap … OK`」。どちらに分けるかは `alert-absent` の答えで決める |
| R3-4 | C | 基本情報（13〜16 行） | v3 の変更の段落（15 行）を表の行の間に入れたので、16 行の「1.x の既知の不具合との関係」の行が表から外れ、見出しの無い表の行として崩れて表示される（v2 では 13 行の直後の行だった） | 表 13〜16 行 | 15 行の段落を 16 行の後（v1 からの変更の段落の前）へ移す |
| R3-5 | C | D-1、D-3 | 1.x で presenter の進行中の確かめより先に来る失敗は変換だけではない。JSON の読みの失敗（`Invalid share content JSON.`。`ML-Bridge`:55-61・78-84）、use case の項目 0（パーサーが全部捨てた時の `No shareable items were provided.`。`ML-UC`:24-26・49-51）と空白だけの名前（`ML-UC`:52-54）も先。D-1 の「変換で失敗するものはその文」は、これらを含む書き方にしないと写し方の設計で漏れる | `ML-Bridge`:55-61・78-84、`ML-UC`:22-27・47-55 | D-1 を「パーサー・use case・変換の確かめを通ったものが `already in progress`（それ以前で失敗するものはその文。D-3）」にし、D-3 の 1.x の根拠に `ShareUseCases.swift` を足す |
| R3-6 | C | 4 章 85 行 | 「MS-23・25 は `EMPTY_CONTENT` もありうる」に MS-24 が無い。C# の包みが 1.x のパーサーに合わせて `value` が null の項目を捨てれば、MS-24 も件数 0 で `EMPTY_CONTENT`（`CApi-Map`:51-54）。捨てずに渡せば `INVALID_PARAMETER`（109 行）。MS-23・25 と同じ形 | `CApi-Map`:51-54・107-109 | 「MS-23・24・25」にする。MS-24 の `2.0.0` の列（68 行）も「`INVALID_PARAMETER` か `EMPTY_CONTENT`」に揃える |
| R3-7 | C | MS-11b・11c・11d、6 章 | (a) MS-11b は「`event` も数える」とだけあり、1.x の数（`event` 2、`call-share` 1、`call-service` 1）が無い。MS-11c・11d も `event` 2・各 `call` の数が無い（コードから決まる。`C#`:124・224-237）。MS-11c はラベルも決めていない。(b) 6 章は「レビュー v1 で直さなかったもの」のままで、R-8 の「直した」行が入り、レビュー v2 の残り（R2-6 の残り、R2-7 の (a)・(c)）が無い | 表 50〜52・94〜99 行 | (a) 各行の 1.x に数を書き、MS-11c を `call-share`・`call-null` にする。(b) 6 章を「直さなかったもの（レビュー v1・v2）」にし、R-8 の行を消して v2 の残りを足す |

件数: A1 = 1（R3-1）、A2 = 2（R3-2、R3-3）、B = 0、C = 4（R3-4〜7）。

## 3. 確かめて問題が無かったもの（変わった行）

- D-3 の `2.0.0`: 進行中は受付の時（`ML2-Mgr`:245-251）、前面・変換はその後（`ML2-Repo`:46-53・75-85）。C の入口は URL の中身を見ない（`CApi-Map`:46-48）ので、MS-11d の 2 つ目は `SHOW_FAILED`（`CApi-Map`:129）
- MS-11d の 1.x: `call2` に `Invalid URL: not a url.`（変換が進行中より先。`ML-Repo`:31、`ML-Pres`:77）。`s_onShare` は 2 つ目が上書きして失敗で取るので、閉じた結果は `event` にだけ（`C#`:124・226-227）
- MS-11b の 1.x: `picker-present` の後なら continuation が入っていて、名指しも `already in progress`（`ML-Pres`:99-102）。保存先は別（`C#`:76-77）なので `call-share` は閉じた結果を受ける
- D-4 の `2.0.0`: C の名指し・ピッカーはどちらも列を通る口を使う（`CApi-Recv`:26-28 → `ML2-Mgr`:207-213・226-233）。Dialog も同じ列（`ML2-Dlg`:15-17）
- MS-16 の根拠: HEAD の `ShareRepositoryImpl.swift` 75〜83 行で前面（`PresenterResolver`）、85 行で変換、名前の解決はその後の presenter
- 4 章 85 行: MS-10・17・18・19・23・25 が `2.0.0` で入口の拒否（完了なし）になりうることは `CApi-Map`:51-54・68-70・82・107-109、`H`:128-131 と合う
- `scripts/check_design_consistency.py` は v3 でも `cited sections exist` だけが `('2.0.0', 44)`・`('6.4', 45)` で FAIL（版と外部の文書の節で、本文の節の引用ではない。v2 の Codex のレビューと同じ）。ほかは OK か SKIP
