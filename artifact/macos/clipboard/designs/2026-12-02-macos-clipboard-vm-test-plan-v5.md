# macOS Clipboard の VM のテストの項目の表 v5

**v4 からの変更（Clipboard を C ABI `2.0.0` に移した段 3。[写し方の設計 v5](2026-12-02-macos-clipboard-cabi-design-v5.md)）:** 1〜4 章の `2.0.0` の列の「写し方の設計で決める」は設計の決定で決まった（9 章の 1 つ目の表）。**全項目の `2.0.0` の `detail` の全文は 9 章**（ハーネスの `MacHarnessSteps.Clipboard2.cs` の期待と同じ。change count は回ごとに違うので `$n`〈どの数でも〉と `$A`・`$B`〈項目の中で同じ数〉で書く）。`2.0.0` だけの項目 MC-50〜53（U+0000 と列挙に無いパターン。設計 v5 の 3 章の既知の差分）を足した。1.x の記録（7 章）はそのまま。

## 基本情報

| 項目 | 内容 |
|---|---|
| 対象 | `MacClipboardManager`（`Runtime/macOS/Clipboard/MacClipboardManager.cs`）の 15 の操作と、そのイベント（`OwnershipChanged`・`ReadCompleted`・`ClipboardChanged` ほか 10、計 13） |
| 目的 | macOS の C ABI `2.0.0` への移行（[artifact/topics/macos-c-abi-2](../../../topics/macos-c-abi-2/README.md)）の段 3-R。**1.x のまま 15 と 26 の VM で流して記録**し、段 3 で Clipboard を移した後に同じ項目を流す |
| 実行 | `scripts/verify_unity_mac.sh --where vm|vm26 --steps …`。ほとんどの項目は Player の手順だけで流す（システムの画面を出さない）。「ほかのアプリが書いた」場面は、VM の中の手伝い役（別のプロセス）が一般の貼り付け板に書く |
| 1.x の出どころ | C#（`Runtime/macOS/Clipboard/`）と、出荷物 `unity-mac-native-toolkit-1.3.0`（native-toolkit `8f06a8a1`）の `UnityMacPlugin/Clipboard/`・`MacLibrary/Clipboard/`。**1.x の実機の確かめ 32 項目**（[2026-09-05 の結果 v5](../results/2026-09-05-macos-clipboard-implementation-feature-result-v5.md) の 2 章と 5 章。macOS 26.3、この Mac）を予想の元にする |
| `2.0.0` との差 | native-toolkit 第 2 部の 6.1（型と操作の表、受け手の登録の状態）・11.3（エラー）・16 章（OS ごとに持つもの。`check_foreground_change` の最初の値は macOS で 1） |
| 手本 | iOS の Clipboard の表 [v4](../../../ios/clipboard/designs/2026-11-14-ios-clipboard-ui-test-plan-v4.md) と、その 1.x の記録（Player のテスト 35 件） |
| 1.x の既知の不具合との関係 | Clipboard のコールバックは静的な delegate と `MonoPInvokeCallback`（Dialog の K-1 は無い。GC を止めずに流す。レビュー v1 の R-26） |
| レビュー | v1: [サブエージェント](../reviews/2026-12-02-macos-clipboard-vm-test-plan-review-v1-subagent.md)（A1 2）、[Codex](../reviews/2026-12-02-macos-clipboard-vm-test-plan-review-v1-codex.md)（A1 1。R-1 と重なる）。v2（差分）: [サブエージェント](../reviews/2026-12-02-macos-clipboard-vm-test-plan-review-v2-subagent.md)（A1 1）、[Codex](../reviews/2026-12-02-macos-clipboard-vm-test-plan-review-v2-codex.md)（A1 1）。v3（差分）: [サブエージェント](../reviews/2026-12-02-macos-clipboard-vm-test-plan-review-v3-subagent.md)、[Codex](../reviews/2026-12-02-macos-clipboard-vm-test-plan-review-v3-codex.md)。**v3 で 2 人とも A1 が 0 になり、止めた**（v4 は B と C の直しで、レビューしていない） |

**v1 からの変更（レビュー v1）:** 検出のビットの順が 1.x の C# の列挙と `2.0.0` で違うので、1 つの型だけを求める項目と、片側の型だけを含む文字列を足した（MC-25〜27。R-1、C-1）。`localOnly` と `not_local_only` の向きの反転を既知の差分にし、EditMode の写しの試しで確かめる（D-1。R-2）。MC-31 の 1.x の予想を「記録する」に直した（復帰の時に 1 回比べる。R-3、C-3）。MC-22 の `2.0.0` は `READ_NOT_ALLOWED`（R-4）、MC-5・MC-40 の `2.0.0` は `NONE` で `NULL`（R-5・6、C-2）、MC-24 は VM で値が違いうる（R-7）、MC-32 は `2.0.0` が受け手を複数持てる（R-8）に直した。失敗した再開始で前の監視が残ること（MC-33b。C-6）、開始と停止の単一の実行（MC-38。C-7）、停止の完了（MC-34。C-8）、名前の貼り付け板での初回の確かめ（MC-35。C-9）、ある型の `ReadData`（MC-15。C-10）、正しくない UTI の書き込み（MC-45。C-11）、C# の 9003・9004・9005（MC-46〜48。C-12）を足した。MC-44 は公開 API から渡せないので消した（C-4）。直さなかった指摘は 8 章。

**v3 からの変更（レビュー v3。止めた後の直し）:** D-2・D-3 の表の行の崩れと、D-3 の 1.x の扱いを直した（R3-1・2）。MC-49 の 1.x を 1302 と書き、MC-48 より前に流す（R3-3）。MC-36b に開始の完了と各確かめの完了を待つことを書いた（R3-5）。MC-33b の B の番号（R3-6）、MC-16 の `Copy` の結果（R3-7）、8 章の R-10 の書き方（R3-4）を直した。入口で断られた後の同じフレームの `Copy`（MC-14b。C3-1、R2-5）を足した。

**v2 からの変更（レビュー v2）:** D-1 の EditMode の試しを 3 つにした（既定の null、`Create(true)`、`Create(false)`。既定だけでは向きの取り違えを捕まえない。R2-1）。`DetectValues` も 1 つの型だけで求める（MC-25〜27 に足した。C2-1、R2-6）。MC-36 を「poll が先に取る」（MC-36）と「確かめが先に取る」（MC-36b）に分けた（R2-2、C2-2）。MC-26 の金額の検出は実機の根拠が無いので、記録して決める形にし、取れなければ別の文字列にする（R2-3）。MC-33b は開始の完了を待ち、別の登録で失敗させ、前の登録のコールバックに届くことを見る（C2-3）。MC-48 は回の最後に流す（R2-4）。`ReadData(null)`（MC-49）と大きさ 0 の表現（MC-16）を足した（R2-7・8）。D-2 の一覧を足した。

## 0. 移行の差分の一覧（項目にしないもの）

| # | 中身 | 扱い |
|---|---|---|
| D-1 | 1.x の C# の `localOnly`（既定 `true`）と、`2.0.0` の `not_local_only`（0 がこの Mac の中だけ）は向きが逆（`Clipboard.h` 179〜186 行） | Universal Clipboard は VM で確かめられない。**写し方の設計で EditMode の写しの試しを 3 つ必須にする**: 既定（options が null）→ `NULL` か 0、`PrivacyPreservingDefault`・`Create(true)` → 0、`Create(false)` → 1（`MacClipboardPayloads.cs` 323・330 行。既定だけでは向きの取り違えが 0 のまま通る。R-2、R2-1） |
| D-2 | `2.0.0` は入口で断ると完了を呼ばない（戻る前に `release`）。1.x は空の絞り・空のパターン・空の内容・空の表現・正しくない間隔・null の UTI を完了で返す | 各項目の `2.0.0` の列で、C# が失敗の結果を 1 回作るかを写し方の設計で決める。表は「C# の包みが 1 回だけ返す」を期待にする（C-5） |
| D-3 | C# の検出の列挙に無い値（例 99）: 1.x は C# の辞書の引きで例外になり、単一の実行の印を取る前に、ネイティブに届かずに 9002 を返す（`MacClipboardPayloads.cs` 471〜472 行、`MacClipboardManager.cs` 1635〜1646・1710〜1721 行）。`1u << (int)pattern` で写すと `99 & 31 = 3` で黙って `LINK` になる | 写し方の設計で、列挙に無い値を入口で断ることを決める（R-14 の注、R3-2） |

結果の書き方: Player の項目の `detail` に、受けたイベントとコールバックを順に `[<operation> success=<0|1> code=<n> changeCount=<n> …]` で並べる。貼り付け板の中身は、テストが書いた決まった文字列のときだけそのまま書き、ほかは件数と型の数だけ書く（VM の一般の貼り付け板。ほかのアプリの中身は書かない）。

## 1. 書く・読む・消す

| ID | Player の呼び出し | 手伝い役 | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|---|
| MC-1 | `Copy`（テキスト `NTK MC-1` を 1 項目） | なし | `OwnershipChanged` → 呼び出しのコールバック。`success=1 changeCount=<n>`（実機 #1） | 同じ（`copy_async` の完了の change count） | 15・26 |
| MC-2 | MC-1 の直後に `Append`（テキスト） | なし | `success=1`、changeCount は変わらない（実機 #2） | 同じ | 15・26 |
| MC-3 | `Copy` の後、手伝い役がほかのアプリとしてテキストを書き、`Append` | `pasteboard-write <b64 テキスト>`（**命令を足す**） | `success=0 code=1511`（`OwnershipLost`。実機 #3） | **既知の差分の候補**: `OWNERSHIP_LOST`。C# の番号に写すかは写し方の設計で決める | 15・26 |
| MC-4 | `Copy` HTML（2 表現）→ `Read` | なし | `items=1 types=2`（書いた型の数のまま。実機 #4、5.1） | 同じ | 15・26 |
| MC-5 | `Copy` の後、`ReadData` を無い UTI（`com.example.none`）と、正しくない UTI（`not a uti`）で | なし | どちらも `success=1` でデータなし（実機 #5） | 同じ（どちらも `NONE` でデータ `NULL`。読み出しは型を確かめない。R-5、C-2） | 15・26 |
| MC-14b | 同じフレームで、項目 0 の `Copy`（入口で断られるもの）と、ふつうの `Copy`（`NTK MC-14b`）を続けて | なし | 1 つ目は `code=1501`、2 つ目は `code=9001`（1.x は項目 0 でも単一の実行の印を取り、Swift の処理は main actor の Task で後に走る。`MacClipboardManager.cs` 1048〜1066 行） | 写し方の設計で決める（C の同期の拒否で印をすぐ外せば 2 つ目は受け付けられる。1.x の 9001 を保つか。C3-1、R2-5） | 15・26 |
| MC-15 | `Copy` テキスト `NTK MC-15` → `ReadData("public.utf8-plain-text")` | なし | `success=1`、データは書いたバイトと一致 | 同じ（`ntk_bytes`。C-10） | 15・26 |
| MC-16 | `Copy` に大きさ 0 の表現（型 `com.example.empty`、バイト 0）→ `ReadData("com.example.empty")` | なし | 記録する（`Copy` の結果も書く: AppKit が空のデータを断れば 1504 の見込み。通れば `ReadData` が空の配列か null か。R3-7） | **既知の差分の候補**: 空のデータはサイズ 0 の `ntk_bytes`（無いのとは別。6.1 の OP-04）。C# が空の配列に写すかを写し方の設計で（R2-8） | 15・26 |
| MC-6 | `Snapshot` を絞らずに、型 1 つで絞って | なし | items と totalTypes は同じ、matching が 2 → 1（実機 #6） | 同じ | 15・26 |
| MC-7 | `Snapshot` を空の型の配列で | なし | `success=0 code=1512`（`emptyTypeFilter`。実機 #7） | 同じ意味で `INVALID_PARAMETER`（6.1 の OP-05）。C# の番号に写すかは写し方の設計で決める | 15・26 |
| MC-8 | `Clear` → `Read` | なし | `items=0`（実機 #8） | 同じ | 15・26 |
| MC-9 | unique の貼り付け板を作り、書き、`RemovePasteboard`、その名前で `Read` | なし | `success=1 items=0`（解放後も空として読める。1507 ではない。実機 #9、5.3） | 記録して比べる | 15・26 |
| MC-10 | `RemovePasteboard(General)` | なし | `success=0 code=1508`（実機 #10） | `CANNOT_REMOVE_GENERAL`。番号の写しは写し方の設計で | 15・26 |
| MC-11 | 名前の貼り付け板（`ntk.mc11`）を作り、書き、読む | なし | 書いた文字列が読める | 同じ | 15・26 |
| MC-12 | `Copy` に日本語・絵文字・サロゲートペアの文字列 → `Read` | なし | 往復で一致（実機 #25） | 同じ | 15・26 |
| MC-13 | 32 MiB を超える `Copy` | なし | `success=0 code=9007`（C# で断る。実機 #23） | 同じ（C# の確かめを保つ） | 15・26 |
| MC-14 | 同じフレームで `Copy` を 2 回 | なし | 記録する（1.x の C# は同じ操作の実行中に `Busy` 9001 を返す見込み。`MacClipboardManager.cs` の進行中の印） | 1.x の単一の実行を C# で保つか（iOS の Clipboard の写し方の設計と同じ判断）を写し方の設計で決める | 15・26 |

## 2. 検出

検出に使う文字列: `https://example.com/ntk 03-1234-5678 ntk@example.com 2026-12-24 10:00`（URL・電話・メール・日時を含む）。

| ID | Player の呼び出し | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|
| MC-20 | `DetectPatterns`（11 の型をすべて求める） | `success=1`、一致した型の名前の集合を記録（実機 #11 は 11 → 9） | 同じ集合 | 15・26 |
| MC-25 | 貼り付け板にメールの文字列だけ（`ntk@example.com`。Player が `Copy` で書く）を置き、`DetectPatterns` と `DetectValues` を、それぞれ `EmailAddresses` だけで、次に `PhoneNumbers` だけで（C2-1） | `EmailAddresses` だけの要求で `{EmailAddresses}`（`DetectValues` はメールの値 1 つ）、`PhoneNumbers` だけの要求で `{}`（値なし） | 同じ。**C# の列挙（1.x の順: 電話が先）から C のビット（iOS の順: メールが先）への写しの取り違えを捕まえる**（`MacClipboardPayloads.cs` 340〜374 行、`Clipboard.h` 99〜111 行、17.5。R-1、C-1） | 15・26 |
| MC-26 | 金額だけの文字列（`$12.34`）で `DetectPatterns`・`DetectValues` を `MoneyAmounts` だけ、`FlightNumbers` だけ、`ShipmentTrackingNumbers` だけ | 記録する（`MoneyAmounts` だけ一致の見込み。金額の検出は実機で確かめていない。15 と 26 のどちらでも `MoneyAmounts` が取れなければ、便名（`JL123`）か荷物の番号の文字列に替えて、循環の 3 つのうち取れる 1 つで同じ形にする。R2-3） | 同じ（ずれている 3 つの循環を捕まえる） | 15・26 |
| MC-27 | 電話の文字列だけで `DetectPatterns`・`DetectValues` を `PhoneNumbers` だけ・`EmailAddresses` だけ | `PhoneNumbers` だけ一致 | 同じ | 15・26 |
| MC-21 | `DetectValues`（同じ） | `success=1`、JSON を鍵を並べ替えて記録。**確認のダイアログは出ない**（実機 #12。VM でも出ない見込み。出たら回は時間切れで失敗し、原因を記録する） | 同じ JSON（6.1 の「鍵は並べ替えて出す」「1.x のブリッジと同じ」） | 15・26 |
| MC-22 | `DetectMetadata`（plain text） | `success=0 code=1515`（`detectionFailed`。実機 #13） | **既知の差分の候補**: エラー 67587 は `detectionDenied` に写り `READ_NOT_ALLOWED`（10）（R-4）。C# の番号の写しは写し方の設計で | 15・26 |
| MC-23 | `DetectPatterns` に空の集まり | `success=0 code=1503`（実機 #17b） | `EMPTY_PATTERNS`。番号の写しは写し方の設計で | 15・26 |
| MC-24 | `GetAccessBehavior` | 記録する（この Mac の 26.3 は `AlwaysAllow`。native-toolkit の VM の 1a-11 では 26 で 0〈既定〉、15 で 1。VM の設定に依る。R-7） | 同じ値（15.4 より前は `UNAVAILABLE`） | 15・26 |

## 3. 監視と前面の変化

| ID | Player の呼び出し | 手伝い役 | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|---|
| MC-30 | `StartObserving`（間隔 0.5 秒）→ 手伝い役が書く → 2 秒待つ | `pasteboard-write …` | `startObserving` の完了 1 回、`ClipboardChanged` が 1 回（Player は前面のまま。実機 #15 は前面に戻ったときに配信） | 同じ（`add_change_listener_async` の完了 → イベント。完了は最初のイベントより前。6.1 の状態の表） | 15・26 |
| MC-31 | MC-30 のまま、手伝い役が Player を背景にし、2 回書き、前面に戻す。手伝い役は書くたびに change count を答えに返す | `background`、`pasteboard-write` を 2 回、`front` | 記録する: 1.x の出荷物は非活性で poll を止め、復帰の時に今の count と 1 回比べるので **1 回**の見込み（`ClipboardChangeMonitor.swift` 12〜15・117〜166 行）。実機 5.4 の 2 回とは食い違うので、この回で決める（R-3、C-3） | 記録して比べる | 15・26 |
| MC-32 | 別のコールバックで `StartObserving` をもう一度 | `pasteboard-write …` | 旧の登録は止まり、二重に届かない（実機 #16） | 同じ（`2.0.0` は受け手を複数持てるので、C# が旧の受け手を外す。外してから足すと間の変化を落としうる。写し方の設計で順を決める。R-8） | 15・26 |
| MC-33 | `StartObserving` を間隔 0・61・負・NaN で | なし | 4 つとも `success=0 code=1523`（実機 #17） | **既知の差分**: 0 は既定（0.5 秒）で受け付ける。61・負・NaN は入口で `INVALID_PARAMETER`（6.1 の OP-15）。C# で 1.x の断り方を保つかを写し方の設計で決める | 15・26 |
| MC-33b | 登録 A（コールバック A）で `StartObserving` し、開始の完了を待つ（B の失敗の番号は 1.x 1523、`2.0.0` は入口で `INVALID_PARAMETER` を C# が写したもの。R3-6）。別の登録 B（コールバック B）で間隔 61 の `StartObserving`（失敗）→ 手伝い役が書く | `pasteboard-write …` | B は失敗 1523。その後も A の監視が生きていて、`ClipboardChanged` と**コールバック A** が 1 回ずつ、B は 0 回（確かめの後にだけ前を止め、成功のときだけ差し替える。`ClipboardChangeMonitor.swift` 72〜85 行、`MacClipboardManager.cs` 2703〜2712 行。C2-3） | 同じ（失敗した再開始で前の受け手を外さない。C-6） | 15・26 |
| MC-34 | `StopObserving` → 完了を受ける → 手伝い役が書く → もう一度 `StopObserving` | `pasteboard-write …` | 停止の完了 `success=1` が 1 回、イベント 0（実機 #18）、2 回目の停止も `success=1` の見込み（記録する） | 同じ公開の完了（`2.0.0` の外しは `void` なので、C# が完了を作る。C-8） | 15・26 |
| MC-38 | 同じフレームで `StartObserving` と `StopObserving` | なし | 停止は `success=0 code=9001`（開始と停止は同じ単一の実行の鍵。`MacClipboardConstants.cs` 63〜68 行）、開始は完了 1 回 | 写し方の設計で決める（`2.0.0` は開始の前に外せ、開始が `CANCELED`。C# が 1.x の鍵を保つか。C-7） | 15・26 |
| MC-35 | まだ使っていない名前の貼り付け板（`ntk.mc35`）を作り、その scope で `CheckForegroundChange` を 2 回（一般の貼り付け板は MC-30〜34 で基準ができているので使わない。C-9） | なし | 1 回目 True、2 回目 False（実機 #19） | 同じ（macOS の最初の確かめは 1。16 章） | 15・26 |
| MC-36 | 監視中（間隔 0.5 秒）に手伝い役が書き、手伝い役が返した change count の `ClipboardChanged` が届くのを待ってから、`CheckForegroundChange` を 2 回 | `pasteboard-write …` | 両方 False（poll が先に取った。実機 #20） | 同じ（poll と確かめは同じ基準。C-9、C2-2） | 15・26 |
| MC-36b | 前の監視を止めて停止の完了を待ち、間隔 60 秒で監視を始めて開始の完了を待つ。手伝い役が書いた直後に `CheckForegroundChange` を 1 回、その完了を待ってもう 1 回（同じフレームの 2 回目は 9001）、さらに 65 秒待つ（R3-5） | `pasteboard-write …` | 1 回目 True、2 回目 False、待っても `ClipboardChanged` は来ない（確かめが先に取り、poll は同じ変化を二度知らせない） | 同じ（C2-2、R2-2） | 15・26 |
| MC-37 | コールバックのスレッド | なし | main（実機 #28） | 同じ | 15・26 |

## 4. 引数の確かめ（画面なし）

| ID | 呼ぶもの | 1.x の予想 | `2.0.0` の期待 |
|---|---|---|---|
| MC-40 | `ReadData` に空の UTI | `success=0 code=1302`（`contractViolation`。ネイティブのブリッジで断る。実機 #17c） | **既知の差分**: C の入口は `NULL` だけを断るので、空は `NONE` で `NULL`（R-6、C-2）。C# で 1.x の断り方を保つかを写し方の設計で決める |
| MC-41 | `MacPasteboardScope.Named(" ")` | `ArgumentException`（結果ではない。実機 #17d） | 同じ（C#） |
| MC-42 | `Copy` に項目 0 | `success=0 code=1501` | `EMPTY_CONTENT`（入口。D-2） |
| MC-43 | `Copy` に表現 0 の項目 | `success=0 code=1502` | `EMPTY_ITEMS`（入口。D-2） |
| MC-45 | `Copy` に正しくない UTI（`not a uti`）の表現 | `success=0 code=1504`（`invalidTypeIdentifier`。`ClipboardContentValidator.swift` 49〜57 行） | 完了で `INVALID_TYPE`。番号の写しは写し方の設計で（C-11） |
| MC-46 | main で取った `Instance` を使い、worker のスレッドから `Copy` | `success=0 code=9003`（C# の確かめ） | 同じ（C# の確かめを保つ。C は任意のスレッドを許す。C-12） |
| MC-47 | `Copy(null)` | `success=0 code=9005` | 同じ（C#） |
| MC-49 | `ReadData(null)`（**MC-48 より前に流す**） | `success=0 code=1302`（C# は型を確かめず、ブリッジが NULL を nil にし、Swift が `contractViolation`。`MacClipboardManager.cs` 1263〜1265 行、`UnityMacClipboardManagerBridge.m` 13〜15 行、`UnityMacClipboardManager.swift` 182 行。R3-3） | C の入口の `NULL` は `INVALID_PARAMETER`。C# が 1.x の番号を保つかを写し方の設計で |
| MC-48 | Manager を破棄した後に `Read`（**その回の最後に流す**: 破棄の後、そのプロセスでは Clipboard が二度と使えない。`s_isTerminated`。R2-4） | `success=0 code=9004` | 同じ（C#） |

## 5. 確かめないもの

| もの | 理由 |
|---|---|
| ほかのアプリが 32 MiB を超えるデータを置いたときの `Read`（実機 #24 は 9006） | 既知の乖離 V-14（iOS は `CONTENT_TOO_LARGE`）。`2.0.0` の扱いを写し方の設計で決める |
| 10 MiB を超える項目を読まずに終わるとデータが失われること（実機 #21、5.2） | プロセスの終わりの振る舞いで、VM の回の形に合わない。1.x と 2.0.0 で同じ AppKit の振る舞い |
| Universal Clipboard（実機 #26） | 別の端末が要る |
| `notLocalOnly` の選択肢 | 同上。向きの反転（D-1）は EditMode で確かめる |
| 同じ項目の中の同じ型（C の `INVALID_PARAMETER`） | 公開の C# の表現は型を鍵にした辞書で、同じ型を 2 つ渡せない（C-4。v1 の MC-44 は消した） |
| ログに中身が出ないこと（実機 #27） | 写し方の設計の確かめ（ログの検査）で扱う |

## 6. 実装の作業

- 手伝い役に `pasteboard-write <b64 テキスト>`（一般の貼り付け板に書き、書いた後の change count を答えに返す。VM の中だけ。行の 4096 バイトに収まる長さ）を足す
- Player の手順に MC-1〜49 を足す。検出の文字列は Player が `Copy` で書く。Player に `EnablePasteboardPrivacyDeveloperPreview` は入れない（既定の状態で記録する）
- 1.x の記録は 15 と 26 で 1 回ずつ流した `detail` を 7 章に写す

## 7. 1.x の記録

2026-12-02、1.x（`unity-mac-native-toolkit-1.3.0`、Unity 6000.4.2f1、Mono）。15.8.3（`C15`）と 26.6.2（`C26`）で、change count の数のほかは**全項目が同じ結果**。予想と違ったものは **太字**。

| ID | 15・26 | 予想との照らし |
|---|---|---|
| MC-1 | `copy success=1`、`read items=1 types=1 text-match=1` | 予想どおり |
| MC-2 | `append success=1`、change count は変わらない | 予想どおり |
| MC-3 | `append success=0 code=1511` | 予想どおり |
| MC-4 | `read items=1 types=2` | 予想どおり |
| MC-5 | 無い UTI も正しくない UTI も `success=1 bytes=<null>` | 予想どおり |
| MC-6 | 絞らず: `items=1 totalTypes=2 matching=1`、HTML で絞る: 同じ | 予想どおり（項目 1 つ） |
| MC-7 | `success=0 code=1512` | 予想どおり |
| MC-8 | `clear success=1`、`read items=0` | 予想どおり |
| MC-9 | unique を作り、書き、消した後の `read` は `success=1 items=0` | 予想どおり |
| MC-10 | `success=0 code=1508` | 予想どおり |
| MC-11 | 名前の貼り付け板の読み書き | 予想どおり |
| MC-12 | 日本語・絵文字・サロゲートペアの往復で一致 | 予想どおり |
| MC-13 | `success=0 code=9007` | 予想どおり |
| MC-14 | 2 つ目は `code=9001` | 予想どおり |
| MC-14b | 項目 0 は `code=1501`、同じフレームのふつうの `Copy` は `code=9001` | 予想どおり |
| MC-15 | `bytes=9 match=1` | 予想どおり |
| MC-16 | `copy success=1`、`readData success=1 bytes=0`（空の配列） | 記録（予想の候補の一方） |
| MC-20 | 11 を求め、`{CalendarEvents,EmailAddresses,Links,PhoneNumbers,ProbableWebUrl}` の 5 つ | 記録 |
| MC-21 | 同じ 5 つ、`url=https://example.com/ntk`、links・phones・emails・events が 1 つずつ。確認のダイアログは出ない | 予想どおり |
| MC-22 | `success=0 code=1515` | 予想どおり |
| MC-23 | `success=0 code=1503` | 予想どおり |
| MC-24 | `AlwaysAllow`（15・26 とも） | 記録 |
| MC-25 | メールだけの文字列: `EmailAddresses` を求めて `{EmailAddresses}`（値 1）、`PhoneNumbers` を求めて `{}` | 予想どおり |
| MC-26 | `$12.34`: `MoneyAmounts` が取れた（値 1）、`FlightNumbers`・`ShipmentTrackingNumbers` は `{}` | 予想どおり（金額の検出は使える） |
| MC-27 | 電話だけ: `PhoneNumbers` だけ | 予想どおり |
| MC-30 | 開始の完了 → `changed` 1 回 → 停止 | 予想どおり |
| MC-31 | 背景で 2 回書いて前面に戻ると、`changed` は **1 回**（最後の count） | 予想どおり（出荷物のコード。実機の 5.4 の 2 回とは違う） |
| MC-32 | 2 つ目の開始の後は `callback-b` だけ | 予想どおり |
| MC-33 | 0・61・負・NaN とも `code=1523` | 予想どおり |
| MC-33b | B は `1523`、A の監視が生きていて `changed` と `callback-a` | 予想どおり |
| MC-34 | 停止 `success=1`、停止の後はイベントなし、2 回目の停止も `success=1` | 予想どおり |
| MC-35 | 名前の貼り付け板の初回の確かめ: 1 回目 `changed=1`、2 回目 `changed=0` | 予想どおり |
| MC-36 | poll が先に取った後の確かめは 2 回とも `changed=0` | 予想どおり |
| MC-36b | 確かめが先: 1 回目 `changed=1`、2 回目 `0`、65 秒待っても `changed` は来ない | 予想どおり |
| MC-37 | コールバックは main | 予想どおり |
| MC-38 | 同じフレームの停止は `code=9001` | 予想どおり |
| MC-40・49 | 空の UTI・null の UTI とも `code=1302` | 予想どおり |
| MC-41 | `ArgumentException` | 予想どおり |
| MC-42 | `code=1501` | 予想どおり |
| MC-43 | `code=1502` | 予想どおり |
| MC-45 | `code=1504` | 予想どおり |
| MC-46 | worker から `code=9003` | 予想どおり |
| MC-47 | `code=9005` | 予想どおり |
| MC-48 | 破棄の後 `code=9004`、`IsTerminated` は真 | 予想どおり |

## 8. レビュー v1 で直さなかったもの

| 指摘 | 区分 | 理由 | どこで扱うか |
|---|---|---|---|
| V-14 の基準（ほかのアプリが 32 MiB を超えて置く）を大きさを渡す命令で記録する案 | B | 1.x は 9006（実機 #24）、iOS との乖離として既に追っている。手伝い役の 1 行に大きなデータは載らず、別の書き方が要る | Clipboard の写し方の設計（V-14 の扱いを決める時） |
| 名前の貼り付け板での `Append` の持ち主・変化のイベントの scope | B | MC-11・MC-35 で名前の貼り付け板の読み書きと初回の確かめは見る。持ち主と scope の写しは C の構造体の欄で、写し方の設計の単体の試しで | 写し方の設計 |
| パターンの列挙の定義外の値 | B | C# の公開の列挙に無い値を作るのは利用者の誤り。写し方の設計で入口の扱いを決める | 写し方の設計 |
| R-9〜26 の一部（B と C） | B・C | v3 で直した範囲のほかは記録の時に直す。R2-11（5 章の #21 の理由）は「`MacLibrary` の遅延の提供者の振る舞いで、VM の回の形に合わない」と読み替える | 7 章 |

## 9. `2.0.0` の期待（全文）と記録

### 9.1 設計 v5 で決まったこと（1〜4 章の「写し方の設計で決める」）

| 項目 | 決定 | 設計 |
|---|---|---|
| MC-3 | `OWNERSHIP_LOST` → 1511 | D-3 |
| MC-7 | 空の絞りは C# が 1512 を後で出す（C の入口に渡さない） | D-4 (c)・D-5 |
| MC-10 | General を構造体で渡し、`CANNOT_REMOVE_GENERAL` → 1508 | D-6 |
| MC-14 | 単一の実行を C# で保つ（9001） | D-1 |
| MC-14b | 項目 0 は印を持ったまま 1501 を後で出すので、同じフレームの 2 つ目は 9001 | D-5 |
| MC-16 | サイズ 0 の `ntk_bytes` は空の配列 | D-7 |
| MC-22 | 67587 は `READ_NOT_ALLOWED` → **1514**（1.x は 1515。既知の差分） | D-3、3 章 |
| MC-23 | 空のパターンは C# が 1503 を後で出す | D-4 (c) |
| MC-32 | 新しい受け手を足し、その `done` と内部の確かめの後に前の受け手を外す。基準は今の count に戻る | D-8 |
| MC-33 | 0・61・負・NaN とも C# が 1523 を後で出す（0 も 1.x と同じく断る） | D-4 (c) |
| MC-33b | 失敗した再開始は新しい受け手だけを外す | D-8 |
| MC-34 | 停止は受け手を外し、成功を後で出す。2 回目も成功 | D-8 |
| MC-38 | 開始と停止は同じ単一の実行の鍵（9001） | D-1 |
| MC-40・49 | null・空（U+0000 の前まで）の型は C# が 1302 を後で出す | D-4 (c)・(f) |
| MC-42・43・45 | 1501・1502・1504 を 1.x の項目の順で C# が後で出す | D-4 (a) |

### 9.2 `2.0.0` だけの項目

| ID | Player の呼び出し | `2.0.0` の期待 | 1.x |
|---|---|---|---|
| MC-50 | `Read(Named("ntk.mc50\0x"))` と `CreatePasteboard(Named("ntk.mc50\0x"))` | どちらも 1505（すぐ。印を取らない） | 名前の全文で通った（既知の差分。設計 v5 の 3 章） |
| MC-51 | `DetectPatterns`・`DetectValues` に `Links` と列挙に無い 99 | どちらも 9005（すぐ） | 9002（既知の差分） |
| MC-52 | テキストを書き、`Snapshot` を `["public.utf8-plain-text\0x"]` と `["public.html\0x", "public.utf8-plain-text"]` で | 1 つ目は型と count は返り一致なし、2 つ目は一致 1 | 測っていない（既知の差分の候補。C4-2） |
| MC-53 | テキストを書き、`ReadData("public.utf8-plain-text\0x")` | U+0000 の前の型で読め、書いたバイトと一致 | 同じ（C の文字列で NUL で切れた。D-4 (f)） |

### 9.3 期待の全文

| ID | `2.0.0` の `detail` |
|---|---|
| MC-1 | `[copy success=1 changeCount=$n] [read success=1 items=1 types=1 text-match=1]` |
| MC-2 | `[copy success=1 changeCount=$A] [append success=1 changeCount=$A]` |
| MC-3 | `[copy success=1 changeCount=$n] [append success=0 code=1511]` |
| MC-4 | `[copy success=1 changeCount=$n] [read success=1 items=1 types=2]` |
| MC-5 | `[copy success=1 changeCount=$n] [readData success=1 bytes=<null>] [readData success=1 bytes=<null>]` |
| MC-6 | `[copy success=1 changeCount=$n] [snapshot filter=none success=1 items=1 totalTypes=2 matching=1] [snapshot filter=html success=1 items=1 totalTypes=2 matching=1]` |
| MC-7 | `[snapshot success=0 code=1512]` |
| MC-8 | `[copy success=1 changeCount=$n] [clear success=1] [read success=1 items=0 types=]` |
| MC-9 | `[create success=1 kind=Unique] [copy success=1 changeCount=$n] [remove success=1] [read success=1 items=0 types=]` |
| MC-10 | `[remove success=0 code=1508]` |
| MC-11 | `[create success=1 name=ntk.mc11] [copy success=1 changeCount=$n] [read success=1 items=1 types=1 text-match=1]` |
| MC-12 | `[copy success=1 changeCount=$n] [read success=1 items=1 types=1 text-match=1]` |
| MC-13 | `[copy success=0 code=9007 changeCount=<null>]` |
| MC-14 | `[copy1 success=1] [copy2 success=0 code=9001]` |
| MC-14B | `[copy-empty success=0 code=1501] [copy success=0 code=9001]` |
| MC-15 | `[copy success=1 changeCount=$n] [readData success=1 bytes=9 match=1]` |
| MC-16 | `[copy success=1 changeCount=$n] [readData success=1 bytes=0]` |
| MC-20 | `[copy success=1 changeCount=$n] [patterns want={CalendarEvents,EmailAddresses,FlightNumbers,Links,MoneyAmounts,Number,PhoneNumbers,PostalAddresses,ProbableWebSearch,ProbableWebUrl,ShipmentTrackingNumbers} success=1 found={CalendarEvents,EmailAddresses,Links,PhoneNumbers,ProbableWebUrl}]` |
| MC-21 | `[copy success=1 changeCount=$n] [values want={CalendarEvents,EmailAddresses,FlightNumbers,Links,MoneyAmounts,Number,PhoneNumbers,PostalAddresses,ProbableWebSearch,ProbableWebUrl,ShipmentTrackingNumbers} success=1 patterns={CalendarEvents,EmailAddresses,Links,PhoneNumbers,ProbableWebUrl} url=https://example.com/ntk search=<null> number=<null> links=1 phones=1 emails=1 postal=0 events=1 shipments=0 flights=0 money=0]` |
| MC-22 | `[copy success=1 changeCount=$n] [metadata success=0 code=1514]` |
| MC-23 | `[copy success=1 changeCount=$n] [patterns want={} success=0 code=1503 found=<null>]` |
| MC-24 | `[access success=1 behavior=AlwaysAllow]` |
| MC-25 | `[copy success=1 changeCount=$n] [patterns want={EmailAddresses} success=1 found={EmailAddresses}] [copy success=1 changeCount=$n] [values want={EmailAddresses} success=1 patterns={EmailAddresses} url=<null> search=<null> number=<null> links=0 phones=0 emails=1 postal=0 events=0 shipments=0 flights=0 money=0] [copy success=1 changeCount=$n] [patterns want={PhoneNumbers} success=1 found={}] [copy success=1 changeCount=$n] [values want={PhoneNumbers} success=1 patterns={} url=<null> search=<null> number=<null> links=0 phones=0 emails=0 postal=0 events=0 shipments=0 flights=0 money=0]` |
| MC-26 | `[copy success=1 changeCount=$n] [patterns want={MoneyAmounts} success=1 found={MoneyAmounts}] [copy success=1 changeCount=$n] [values want={MoneyAmounts} success=1 patterns={MoneyAmounts} url=<null> search=<null> number=<null> links=0 phones=0 emails=0 postal=0 events=0 shipments=0 flights=0 money=1] [copy success=1 changeCount=$n] [patterns want={FlightNumbers} success=1 found={}] [copy success=1 changeCount=$n] [values want={FlightNumbers} success=1 patterns={} url=<null> search=<null> number=<null> links=0 phones=0 emails=0 postal=0 events=0 shipments=0 flights=0 money=0] [copy success=1 changeCount=$n] [patterns want={ShipmentTrackingNumbers} success=1 found={}] [copy success=1 changeCount=$n] [values want={ShipmentTrackingNumbers} success=1 patterns={} url=<null> search=<null> number=<null> links=0 phones=0 emails=0 postal=0 events=0 shipments=0 flights=0 money=0]` |
| MC-27 | `[copy success=1 changeCount=$n] [patterns want={PhoneNumbers} success=1 found={PhoneNumbers}] [copy success=1 changeCount=$n] [values want={PhoneNumbers} success=1 patterns={PhoneNumbers} url=<null> search=<null> number=<null> links=0 phones=1 emails=0 postal=0 events=0 shipments=0 flights=0 money=0] [copy success=1 changeCount=$n] [patterns want={EmailAddresses} success=1 found={}] [copy success=1 changeCount=$n] [values want={EmailAddresses} success=1 patterns={} url=<null> search=<null> number=<null> links=0 phones=0 emails=0 postal=0 events=0 shipments=0 flights=0 money=0]` |
| MC-30 | `[start success=1] [changed count=$n] [stop success=1]` |
| MC-31 | `[start success=1] [wrote count=$A] [wrote count=$B] [front] [changed count=$B] [stop success=1]` |
| MC-32 | `[start-a success=1] [start-b success=1] [changed count=$n] [callback-b] [stop success=1]` |
| MC-33 | `[start-0 success=0 code=1523] [start-61 success=0 code=1523] [start--1 success=0 code=1523] [start-NaN success=0 code=1523]` |
| MC-33B | `[start-a success=1] [start-b success=0 code=1523] [changed count=$n] [callback-a] [stop success=1]` |
| MC-34 | `[start success=1] [stop success=1] [stop success=1]` |
| MC-35 | `[create success=1] [check success=1 changed=1] [check success=1 changed=0]` |
| MC-36 | `[start success=1] [changed count=$n] [check success=1 changed=0] [check success=1 changed=0] [stop success=1]` |
| MC-36B | `[stop success=1] [start success=1] [check success=1 changed=1] [check success=1 changed=0] [stop success=1]` |
| MC-37 | `[copy main=1]` |
| MC-38 | `[start success=1] [stop success=0 code=9001] [stop success=1]` |
| MC-40 | `[readData success=0 code=1302 bytes=<null>]` |
| MC-41 | `[named threw ArgumentException]` |
| MC-42 | `[copy success=0 code=1501]` |
| MC-43 | `[copy success=0 code=1502]` |
| MC-45 | `[copy success=0 code=1504]` |
| MC-46 | `[copy success=0 code=9003]` |
| MC-47 | `[copy success=0 code=9005]` |
| MC-49 | `[readData success=0 code=1302 bytes=<null>]` |
| MC-50 | `[read success=0 code=1505 items=<null> types=<null>] [create success=0 code=1505]` |
| MC-51 | `[patterns success=0 code=9005] [values success=0 code=9005]` |
| MC-52 | `[copy success=1 changeCount=$n] [snapshot filter=nul success=1 items=1 totalTypes=$n matching=0] [snapshot filter=nul+text success=1 items=1 totalTypes=$n matching=1]` |
| MC-53 | `[copy success=1 changeCount=$n] [readData success=1 bytes=9 match=1]` |
| MC-48 | `[read success=0 code=9004] [terminated=1]` |

流す順は `scripts/verify_unity_mac.sh` の `DEFAULT_STEPS`（Dialog・Share の後、`notification-unavailable` の後に MC-1〜53、最後に MC-48）。

### 9.4 記録

2026-12-02、`2.0.0`（`dist/1.15.0/mac` `31514fd5`、Unity 6000.4.2f1）。15 と 26 の Mono・IL2CPP の 4 回とも、**MC-1〜53 の全項目が 9.3 の期待と一致**した（Dialog・Share の全項目と同じ回。15 は 123 項目、26 は MS-14 を足して 124 項目）。

| 項目 | 15・26 の値 | 照らし |
|---|---|---|
| MC-22 | `code=1514` | 設計どおりの既知の差分（1.x は 1515） |
| MC-24 | `AlwaysAllow`（4 回とも） | 1.x と同じ |
| MC-31 | `changed` は 1 回で、2 つ目の `wrote` の count | 1.x と同じ |
| MC-50・51 | 1505・9005 | 設計どおりの既知の差分 |
| MC-52 | U+0000 だけの絞り: `items=1 totalTypes=1 matching=0`、混ぜた絞り: `matching=1` | 設計の見込みどおり（1.x は測っていない） |
| MC-53 | `bytes=9 match=1` | 1.x と同じく NUL の前の型で読める |
