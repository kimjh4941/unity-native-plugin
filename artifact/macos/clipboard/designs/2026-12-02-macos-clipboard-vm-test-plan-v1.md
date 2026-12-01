# macOS Clipboard の VM のテストの項目の表 v1

## 基本情報

| 項目 | 内容 |
|---|---|
| 対象 | `MacClipboardManager`（`Runtime/macOS/Clipboard/MacClipboardManager.cs`）の 15 の操作と、そのイベント（`OwnershipChanged`・`ReadCompleted`・`ClipboardChanged` ほか 13） |
| 目的 | macOS の C ABI `2.0.0` への移行（[artifact/topics/macos-c-abi-2](../../../topics/macos-c-abi-2/README.md)）の段 3-R。**1.x のまま 15 と 26 の VM で流して記録**し、段 3 で Clipboard を移した後に同じ項目を流す |
| 実行 | `scripts/verify_unity_mac.sh --where vm|vm26 --steps …`。ほとんどの項目は Player の手順だけで流す（システムの画面を出さない）。「ほかのアプリが書いた」場面は、VM の中の手伝い役（別のプロセス）が一般の貼り付け板に書く |
| 1.x の出どころ | C#（`Runtime/macOS/Clipboard/`）と、出荷物 `unity-mac-native-toolkit-1.3.0`（native-toolkit `8f06a8a1`）の `UnityMacPlugin/Clipboard/`・`MacLibrary/Clipboard/`。**1.x の実機の確かめ 32 項目**（[2026-09-05 の結果 v5](../results/2026-09-05-macos-clipboard-implementation-feature-result-v5.md) の 2 章と 5 章。macOS 26.3、この Mac）を予想の元にする |
| `2.0.0` との差 | native-toolkit 第 2 部の 6.1（型と操作の表、受け手の登録の状態）・11.3（エラー）・16 章（OS ごとに持つもの。`check_foreground_change` の最初の値は macOS で 1） |
| 手本 | iOS の Clipboard の表 [v4](../../ios/clipboard/designs/2026-11-14-ios-clipboard-ui-test-plan-v4.md) と、その 1.x の記録（Player のテスト 35 件） |
| 1.x の既知の不具合との関係 | Clipboard のコールバックは `MacClipboardManager` の中で持つ（Dialog の K-1 の形かは実装で確かめる。結果が失われたら K-1 と同じ扱い） |

結果の書き方: Player の項目の `detail` に、受けたイベントとコールバックを順に `[<operation> success=<0|1> code=<n> changeCount=<n> …]` で並べる。貼り付け板の中身は、テストが書いた決まった文字列のときだけそのまま書き、ほかは件数と型の数だけ書く（VM の一般の貼り付け板。ほかのアプリの中身は書かない）。

## 1. 書く・読む・消す

| ID | Player の呼び出し | 手伝い役 | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|---|
| MC-1 | `Copy`（テキスト `NTK MC-1` を 1 項目） | なし | `OwnershipChanged` → 呼び出しのコールバック。`success=1 changeCount=<n>`（実機 #1） | 同じ（`copy_async` の完了の change count） | 15・26 |
| MC-2 | MC-1 の直後に `Append`（テキスト） | なし | `success=1`、changeCount は変わらない（実機 #2） | 同じ | 15・26 |
| MC-3 | `Copy` の後、手伝い役がほかのアプリとしてテキストを書き、`Append` | `pasteboard-write <b64 テキスト>`（**命令を足す**） | `success=0 code=1511`（`OwnershipLost`。実機 #3） | **既知の差分の候補**: `OWNERSHIP_LOST`。C# の番号に写すかは写し方の設計で決める | 15・26 |
| MC-4 | `Copy` HTML（2 表現）→ `Read` | なし | `items=1 types=2`（書いた型の数のまま。実機 #4、5.1） | 同じ | 15・26 |
| MC-5 | `Copy` の後、`ReadData` を無い UTI（`com.example.none`）と、正しくない UTI（`not a uti`）で | なし | どちらも `success=1` でデータなし（実機 #5） | 無い UTI は `NONE` でデータ `NULL`（同じ）。**正しくない UTI は既知の差分の候補**: `INVALID_PARAMETER`（`ClipboardTypeIdentifierValidator`）の見込み | 15・26 |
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
| MC-20 | `DetectPatterns`（11 の型をすべて求める） | `success=1`、一致した型の名前の集合を記録（実機 #11 は 11 → 9） | 同じ集合（ビットの名前と順は 17.5 で iOS に揃えたが、C# の公開の列挙は変えない） | 15・26 |
| MC-21 | `DetectValues`（同じ） | `success=1`、JSON を鍵を並べ替えて記録。**確認のダイアログは出ない**（実機 #12） | 同じ JSON（6.1 の「鍵は並べ替えて出す」「1.x のブリッジと同じ」）。確認が出たら手伝い役が記録して閉じる | 15・26 |
| MC-22 | `DetectMetadata`（plain text） | `success=0 code=1515`（`detectionFailed`。実機 #13） | 記録して比べる | 15・26 |
| MC-23 | `DetectPatterns` に空の集まり | `success=0 code=1503`（実機 #17b） | `EMPTY_PATTERNS`。番号の写しは写し方の設計で | 15・26 |
| MC-24 | `GetAccessBehavior` | `AlwaysAllow`（実機 #14、26.3）。15 の値を記録する | 同じ（15.4 より前は `UNAVAILABLE`） | 15・26 |

## 3. 監視と前面の変化

| ID | Player の呼び出し | 手伝い役 | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|---|
| MC-30 | `StartObserving`（間隔 0.5 秒）→ 手伝い役が書く → 2 秒待つ | `pasteboard-write …` | `startObserving` の完了 1 回、`ClipboardChanged` が 1 回（Player は前面のまま。実機 #15 は前面に戻ったときに配信） | 同じ（`add_change_listener_async` の完了 → イベント。完了は最初のイベントより前。6.1 の状態の表） | 15・26 |
| MC-31 | MC-30 のまま、手伝い役が Player を背景にし、2 回書き、前面に戻す | `background`、`pasteboard-write` を 2 回、`front` | 戻った後に `ClipboardChanged` が **2 回**（畳み込まれない。実機 5.4） | 記録して比べる | 15・26 |
| MC-32 | 別のコールバックで `StartObserving` をもう一度 | `pasteboard-write …` | 旧の登録は止まり、二重に届かない（実機 #16） | 同じ | 15・26 |
| MC-33 | `StartObserving` を間隔 0・61・負・NaN で | なし | 4 つとも `success=0 code=1523`（実機 #17） | **既知の差分**: 0 は既定（0.5 秒）で受け付ける。61・負・NaN は入口で `INVALID_PARAMETER`（6.1 の OP-15）。C# で 1.x の断り方を保つかを写し方の設計で決める | 15・26 |
| MC-34 | `StopObserving` の後に手伝い役が書く | `pasteboard-write …` | イベント 0（実機 #18） | 同じ | 15・26 |
| MC-35 | 監視なしで `CheckForegroundChange` を 2 回 | なし | 1 回目 True、2 回目 False（実機 #19） | 同じ（macOS の最初の確かめは 1。16 章） | 15・26 |
| MC-36 | 監視中に `CheckForegroundChange` を 2 回 | なし | 両方 False（同じ基準を奪い合う。実機 #20） | 記録して比べる | 15・26 |
| MC-37 | コールバックのスレッド | なし | main（実機 #28） | 同じ | 15・26 |

## 4. 引数の確かめ（画面なし）

| ID | 呼ぶもの | 1.x の予想 | `2.0.0` の期待 |
|---|---|---|---|
| MC-40 | `ReadData` に空の UTI | `success=0 code=1302`（`contractViolation`。実機 #17c） | `INVALID_PARAMETER`（C# の確かめを保つかは写し方の設計で） |
| MC-41 | `MacPasteboardScope.Named(" ")` | `ArgumentException`（結果ではない。実機 #17d） | 同じ（C#） |
| MC-42 | `Copy` に項目 0 | `success=0 code=1501` | `EMPTY_CONTENT` |
| MC-43 | `Copy` に表現 0 の項目 | `success=0 code=1502` | `EMPTY_ITEMS` |
| MC-44 | `Copy` に同じ項目の中で同じ型を 2 つ | 記録する | `INVALID_PARAMETER`（6.1） |

## 5. 確かめないもの

| もの | 理由 |
|---|---|
| ほかのアプリが 32 MiB を超えるデータを置いたときの `Read`（実機 #24 は 9006） | 既知の乖離 V-14（iOS は `CONTENT_TOO_LARGE`）。`2.0.0` の扱いを写し方の設計で決める |
| 10 MiB を超える項目を読まずに終わるとデータが失われること（実機 #21、5.2） | プロセスの終わりの振る舞いで、VM の回の形に合わない。1.x と 2.0.0 で同じ AppKit の振る舞い |
| Universal Clipboard（実機 #26） | 別の端末が要る |
| `notLocalOnly` の選択肢 | 同上 |
| ログに中身が出ないこと（実機 #27） | 写し方の設計の確かめ（ログの検査）で扱う |

## 6. 実装の作業

- 手伝い役に `pasteboard-write <b64 テキスト>`（一般の貼り付け板に書く。VM の中だけ）を足す
- Player の手順に MC-1〜44 を足す
- 1.x の記録は 15 と 26 で 1 回ずつ流した `detail` を 7 章に写す

## 7. 1.x の記録

（段 3-R の VM の回で埋める）
