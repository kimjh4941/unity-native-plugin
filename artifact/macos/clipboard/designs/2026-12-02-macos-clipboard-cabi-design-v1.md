# macOS Clipboard の C ABI `2.0.0` への写し方の設計 v1

## 基本情報

| 項目 | 内容 |
|---|---|
| 親 | [artifact/topics/macos-c-abi-2](../../../topics/macos-c-abi-2/README.md) の段 3 の 3 つ目（Dialog・Share の後） |
| 目的 | `MacClipboardManager` を、3-S の仮の失敗の経路（`IsBridgeAvailable` が Player で false）から native-toolkit の C ABI `2.0.0`（`Clipboard.h`）の呼び出しに替える。公開の API（15 の操作、イベント、結果の型、`MacClipboardErrorCodes` の番号）は変えない |
| 一次ソース | パッケージの `…/Headers/NativeToolkitC/Clipboard.h`。native-toolkit（`31514fd5`）の `mac/MacLibraryCApi/MacLibraryCApi/Clipboard/{ClipboardReceiver,ClipboardMapping,ClipboardValuesJson}.swift`（エラーの表は `ClipboardMapping.swift` 269〜288 行）、`mac/MacLibrary/MacLibrary/Clipboard/`、`mac/MacLibraryCApiTests/StructLayoutTests.m` |
| 1.x の記録 | [項目の表 v4](2026-12-02-macos-clipboard-vm-test-plan-v4.md) の 7 章（15 と 26 で同じ） |
| 手本 | iOS の Clipboard の写し方 [v5](../../ios/clipboard/designs/2026-11-15-ios-clipboard-cabi-design-v5.md)、macOS の Dialog・Share の写し方 v3 |

## 1. C ABI の要点

| # | 事実 | 出典 |
|---|---|---|
| F-1 | 関数は 16（書く 2、読む 3、消す、作る・消す、検出 3、取り消し、読み方、前面の変化、受け手の足し・外し）と結果の読み 16。完了の型は 10 | `Clipboard.h` |
| F-2 | エラーの値は 1.x の `MacLibrary` の番号（1501〜1599）から写される。**多対一**: 1509・1510 → `WRITE_REJECTED`、1512・1523 → `INVALID_PARAMETER`。1513 → `NOT_SUPPORTED`、1514 → `READ_NOT_ALLOWED` | `ClipboardMapping.swift` 269〜288 行 |
| F-3 | 入口の拒み（完了なし）: 内容の項目 0（`EMPTY_CONTENT`）、表現 0（`EMPTY_ITEMS`）、パターン 0（`EMPTY_PATTERNS`）、知らないビット・NULL の型・空の絞りの配列・間隔の負・NaN・60 超・NULL の要求（`INVALID_PARAMETER`）。間隔 0 は既定の 0.5 秒 | `Clipboard.h` の各関数の説明 |
| F-4 | 検出のビットは iOS の順（4 がメール、5 が電話、8 が便名、9 が金額、10 が荷物）。1.x の C# の列挙は電話が先で、荷物・便名・金額の順が違う | `Clipboard.h` 99〜111 行、`MacClipboardPayloads.cs` の `MacClipboardDetectionPattern` |
| F-5 | `detect_values` の JSON は 1.x のブリッジの形（鍵は並べ替え、値の無い鍵も `null`・`[]`） | `ClipboardValuesJson.swift` |
| F-6 | 受け手: `add_change_listener_async` の `done` は受け付けた登録に 1 回、最初のイベントより前。`listener_remove` は受け付けた登録ごとに 1 回。外した後もイベントが来うるのは主スレッド以外から外したときだけ。前面の変化の確かめと受け手は同じ scope の基準を共有する | `Clipboard.h` の受け手の説明 |
| F-7 | 書く・消すの完了は change count、`append` は `ownership`（scope と change count）を要る | `Clipboard.h` |
| F-8 | `not_local_only` は 0 がこの Mac の中だけ（1.x の `localOnly` と向きが逆） | `Clipboard.h` の `write_options` |

## 2. 決めること

| # | 決定 | 理由 |
|---|---|---|
| D-1 | **今の Manager の骨組みはそのまま使う**: 主スレッドの確かめ（9003）、破棄の印（9004）、操作ごとの単一の実行（9001）、引数の確かめ（9005・9007 など）、`TryPassGuards`、`DispatchRejectedResult`、`InvokeNative`、`Fire*Result`（次の `Update`）。`IsBridgeAvailable()` は Player で `MacNativeToolkitCApi.IsAvailable`。`InvokeNative` に渡す呼び出しを C ABI に替える | 1.x の記録（MC-13・14・38・46・47・48）を保つ。iOS の D-1 と同じ |
| D-2 | `user_data` は使わない（0）。**静的なコールバックは C ABI の完了の型ごとに 1 つ**で、どの操作の完了かは単一の実行で決まる（同じ操作は同時に 1 つ）。done は RemovePasteboard だけ、change count は Copy・Append・Clear で、どれも別の操作なので **完了の型ごとに操作で分けた静的な関数を持つ**（Copy・Append・Clear の 3 つ、Read、ReadData、Snapshot、CreatePasteboard、RemovePasteboard、DetectPatterns、DetectValues、DetectMetadata、AccessBehavior、CheckForegroundChange、受け手の done、受け手の change）。delegate は静的な欄 | 単一の実行で同じ操作の完了は 1 つ。K-1 の類の GC の失いを避ける |
| D-3 | **エラーの写し方（C → 1.x の番号）**: `EMPTY_CONTENT` 1501、`EMPTY_ITEMS` 1502、`EMPTY_PATTERNS` 1503、`INVALID_TYPE` 1504、`INVALID_NAME` 1505、`CONTENT_TOO_LARGE` 1506、`UNAVAILABLE` 1507、`CANNOT_REMOVE_GENERAL` 1508、`WRITE_REJECTED` は Copy・Clear で 1509・Append で 1510、`OWNERSHIP_LOST` 1511、`NOT_SUPPORTED` 1513、`READ_NOT_ALLOWED` 1514、`DETECTION_FAILED` 1515、`LOAD_FAILED` 1521、`TIMED_OUT` 1522、`CANCELED` 1524、`INVALID_PARAMETER` は Snapshot で 1512・StartObserving で 1523・ほか 1599、`UNKNOWN` とほか 1599。文言は `MacLibrary` の `ClipboardError` の `errorDescription`（番号ごとに固定）を C# に写す | F-2 の逆。1.x の記録は番号で照らしている |
| D-4 | **入口で C が断るものは C# が先に 1.x の番号で断る**（1.x は完了で返した。D-2 の表の 2.0.0 の列）: Snapshot の空の絞り 1512、StartObserving の間隔（0 以下・NaN・60 超）1523（**0 も 1.x と同じく断る**。MC-33）、ReadData の null・空の型 1302（MC-40・49）、DetectPatterns・DetectValues の空のパターン 1503、列挙に無いパターンは 9005（1.x は C# の辞書で例外になり 9002 だった。D-3 の表の 0 章。黙って別のビットにしない）。項目 0 の Copy・Append は 1501、表現 0 の項目は 1502 | 1.x の番号を保つ |
| D-5 | **C の入口の拒み（`NONE` 以外）と、D-4 の確かめのうち 1.x では完了で返したもの（1501・1502・1503・1512・1523・1302）は、単一の実行の印を持ったまま `UnityMainThreadDispatcher` に積み、次の `Update` で `Fire*Result`（そこで印を外す）**。同じフレームの 2 回目は 1.x と同じく 9001（MC-14b） | 1.x は印を取ってから完了で返した。印をすぐ外すと MC-14b が変わる |
| D-6 | **要求の写し方**: 内容は項目ごとに `representation` の配列（型は UTF-8、データは確保して `data`・`size`）。`options` は `not_local_only = localOnly ? 0 : 1`（null の options は NULL。**EditMode で 3 つを必須の試し**: null → NULL、`PrivacyPreservingDefault`・`Create(true)` → 0、`Create(false)` → 1。F-8）。scope は General → NULL、ただし RemovePasteboard は `kind = GENERAL` の構造体（NULL は入口で拒まれ、1.x の 1508 を保つ。MC-10）。ownership は scope と change count。作る要求は Named（名前）・Unique（NULL）。パターンは **表で写す**（F-4。`1u << (int)pattern` にしない） | F-4・F-8。iOS の D-8 |
| D-7 | **結果の写し方**: Read → 項目ごとに型の一覧と、型ごとに `read_result_data` で読んだバイト列の辞書、change count。ReadData → `ntk_bytes` が NULL なら `Data = null`、サイズ 0 なら空の配列（MC-16 の 1.x と同じ）。Snapshot → change count、項目ごとの型、絞ったときの一致の添字。CreatePasteboard → 要求の種類と返った名前。DetectPatterns → ビットを表で列挙に戻す（知らないビットは捨てる）。DetectValues → 今の `TryParseDetectedValues` で読む（F-5。読めなければ 9006）。DetectMetadata → `CONTENT_TYPE` のビットと型。AccessBehavior → 0〜4 をそのまま列挙に（`UNAVAILABLE` は 1.x の列挙の同じ位置）。CheckForegroundChange → `changed != 0`。変化 → scope の種類と名前、change count。結果は受けた回の中で読み、`_free` してから `Fire*` | 1.x の結果の型をそのまま作る |
| D-8 | **監視**: StartObserving は **新しい受け手を先に足し、その `done` が成功したら前の受け手を外す**（MC-32: 間の変化を落とさない）。`done` が失敗なら新しい受け手を外し、前の受け手はそのまま（MC-33b）。StopObserving は受け手を外し、C# が成功を作って次の `Update` に出す（`listener_remove` は完了を持たない。MC-34）。2 回目の停止も成功。変化のイベントは `ClipboardChanged` に 1 回、その時の登録のコールバックにも（1.x と同じ）。受け手の世代を持ち、外した後に来た変化は捨てる。`OnDestroy` は受け手を外し（主スレッド）、待っている検出を取り消す | 1.x の監視は 1 つ（MC-32・33b・34・38） |
| D-9 | `CheckForegroundChange` は C ABI をそのまま（基準は受け手と共有。MC-35・36・36b） | F-6 |
| D-10 | 宣言と変換は新しい `Runtime/macOS/Clipboard/MacClipboardCApi.cs`（`#if UNITY_STANDALONE_OSX \|\| UNITY_EDITOR`）。使う関数だけ宣言し、署名の表に足す。構造体は予約を明示の欄に（Dialog の D-3）。純粋な部分（エラーの写し、要求の組み立て、パターンの表、結果の組み立て）は Editor でも組み、EditMode で照らす | 3-S の決まり |
| D-11 | JSON の Builder は段 4 まで残す（使われなくなる）。Parser は `TryParseDetectedValues` だけ使う | 計画 MU-8 |
| D-12 | 1.x の `MacClipboardJsonReader`・Parser のテストはそのまま（DetectValues に使う） | 同上 |

## 3. 振る舞いの対応（1.x の記録と `2.0.0` の見込み）

| 場面 | 1.x（記録） | `2.0.0`（この設計） | 区分 |
|---|---|---|---|
| MC-1〜16、20、21、23〜27、30、32〜38、40〜49 | 記録の行 | 同じ（D-1〜D-8） | 同じ |
| MC-22（plain text の metadata） | 1515 | 1514（`READ_NOT_ALLOWED`。C ABI が 67587 を denied に写す） | 既知の差分 |
| MC-31（背景で 2 回書いて前面へ） | 1 回（最後の count） | 記録する（2.0.0 の監視が背景で止まるかで 1 回か 2 回） | 記録 |
| MC-33 の間隔 0 | 1523 | 同じ（C# が断る。D-4） | 同じ |
| 列挙に無いパターン | 9002（例外） | 9005（D-4） | 既知の差分 |
| 32 MiB を超えるほかのアプリのデータの Read | 9006 | 記録しない（項目の表 5 章） | — |
| 文言 | ネイティブの説明 | `ClipboardError` の固定の説明（D-3） | 同じ見込み（照らすのは番号） |

## 4. 変えるもの

| もの | 中身 |
|---|---|
| `Runtime/macOS/Clipboard/MacClipboardCApi.cs`（新） | 定数、構造体、10 の delegate、宣言、D-3 の表と文言、D-4 の確かめ、D-6 の組み立て、パターンの表、D-7 の結果の組み立て |
| `MacClipboardManager.cs` | `IsBridgeAvailable`、`InvokeNative` に渡す呼び出し、静的なコールバック（D-2）、D-5 の後で配る経路、監視（D-8）、`OnDestroy` |
| `Tests/Runtime`（EditMode） | 構造体と定数、D-3 の全行、D-4、D-6（`not_local_only` の 3 つ、RemovePasteboard の General、パターンの全 11）、D-7 の組み立て、宣言と署名 |
| `Tests/PlayMode`（Editor） | D-5（同じフレームの 2 回目が 9001、次の `Update` で 1 回）、監視の差し替えの順（偽の C ABI で） |
| VM のハーネス | `NTK_MAC_CABI_2_CLIPBOARD`。各手順を項目の表 v5 の 2.0.0 の全文と照らす（MC-31 は記録） |

## 5. 確かめ

| # | 確かめること | どこで |
|---|---|---|
| V-1 | EditMode と Editor の PlayMode。iOS・Android の Profile でも Clipboard の純粋な関数と宣言のテスト | この Mac |
| V-2 | VM の 15 と 26、Mono と IL2CPP で Clipboard の全項目、Dialog・Share の全項目も | VM |

## 6. 段 4 に送るもの

MC-22 の番号、列挙に無いパターンの番号、MC-31 の回数（記録の後に決める）、文言が固定になること。
