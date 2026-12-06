# macOS Clipboard の C ABI `2.0.0` への写し方の設計 v5

## 0. v4 からの変更（レビュー v4。ここで止めた）

[サブエージェント](../reviews/2026-12-02-macos-clipboard-cabi-design-review-v4-subagent.md)（A1 0、B 1、C 5）、[Codex](../reviews/2026-12-02-macos-clipboard-cabi-design-review-v4-codex.md)（変更が持ち込んだ欠陥は 0。3 回目から残った 2 件を A1 1・B 1 に整理）。Codex の A1（C4-1。サブエージェントの R3-8 の B と同じ）は、直し方がはっきりした局所的なもの（公開の操作の入口でポンプを作り直す）なので、v5 で直し、**5 回目は回さずに止める**。実装レビューで確かめる。

- C4-1・R3-8: 公開の操作の入口（主スレッドの確かめの後、単一の実行の確かめより前）で、ポンプが無ければ作り直す（D-5）
- R4-1: 監視の差し替えの例外の決まりを段ごとに書いた（D-8）
- C4-2・R3-7: Snapshot の絞りの U+0000 の 1.x の振る舞いは測っていない。D-4 (f) の「一致しなかった」は読みからの見込みで、既知の差分の候補として 3 章に書いた
- C（R4-2〜6）: 書き方を直した。D-5 から `ReadData` を外し、ディスパッチャーを取り直す所（`Dispatch` と `DispatchRejectedResult`、主スレッドの時だけ）を書いた

## 0.1 v3 からの変更（レビュー v3。4 回目を回した理由）

[サブエージェント](../reviews/2026-12-02-macos-clipboard-cabi-design-review-v3-subagent.md)（A1 1、A2 1、B 6、C 1）、[Codex](../reviews/2026-12-02-macos-clipboard-cabi-design-review-v3-codex.md)（A1 2、A2 1）。**3 回目でも A1 が残った**（どちらも U+0000 の端の場合: v3 で足した `ReadData` の特別な扱いが 1.x と違う〈R3-1・C3-1〉、Snapshot の置き換えの型が正しい型として一致しうる〈C3-2〉）。直し方は仕組みを減らす方向ではっきりしているので、v4 で直し、範囲を狭めた 4 回目の差分レビューを回す（任された範囲。feedback_macos_cabi_autonomy）。

- A1: `ReadData` の型は特別に扱わない（C の文字列として NUL で切れるのは 1.x と同じ。切った後が空なら 1302）。Snapshot の絞りの U+0000 を含む型は取り除き、残りが無ければ絞らずに呼んで一致を空にする（D-4 (f)）
- A2: 結果を出す時にディスパッチャーが壊れていれば取り直す（R3-3・C3-3、D-5）
- B: 待ちの世代は「足してから内部の確かめが終わるまで」。破棄はその間のどこでも、待ちの受け手を一度だけ外す（R3-2、D-2・D-8）。内部の確かめが入口で拒まれたときも失敗と同じく進む。`done` の本体の例外は新しい受け手を外して 1599 で開始を失敗にし、印を外す（R3-4、D-8）。同じフレームの再開始と利用者の確かめの差（R3-5、3 章）。試しの行と、差し替えの表に結果の読みも入れる（R3-6、4 章・D-10）。ポンプの GameObject が壊されても、列は静的で、次に積む時に作り直して出す（R3-8、D-5）

## 0.2 v2 からの変更（レビュー v2）

[サブエージェント](../reviews/2026-12-02-macos-clipboard-cabi-design-review-v2-subagent.md)（A1 0、B 5、C 5）、[Codex](../reviews/2026-12-02-macos-clipboard-cabi-design-review-v2-codex.md)（A1 2、B 3）。

- A1: 基準を戻す確かめの**完了を待ってから**、前の受け手を外して開始の成功を出す（Codex C2-1、R2-1。D-8）。`DetectMetadata` の型の NULL と `ReadData` の NULL は正しい形（Codex C2-3。D-9）
- B: 受け手の世代は「今」と「待ち」の 2 つ（R2-2、D-2・D-8）。内部の確かめは自分の受け口と番号を持ち、利用者の `CheckForegroundChange` に混ざらない（R2-3、D-8）。後で出す部品は自分の GameObject に持つ（R2-4、D-5）。名前の U+0000 の 1505 は既知の差分で、すぐ出す（R2-5、3 章）。`ReadData` の型と Snapshot の絞りの U+0000、`ReadData` の 32 MiB（R-11・R-12 の残り、Codex C2-2、D-4・D-7）。null の要素の確かめは項目の順の確かめより先（Codex C2-5、D-4）。外へ出す呼び出しを試しで数える口（Codex C2-4、R-14 の残り、D-10）
- 直さなかったもの: C（R2-6〜10）。実装で直す

## 0.3 v1 からの変更（レビュー v1）

[サブエージェント](../reviews/2026-12-02-macos-clipboard-cabi-design-review-v1-subagent.md)（A1 3、A2 1、B 11、C 11）、[Codex](../reviews/2026-12-02-macos-clipboard-cabi-design-review-v1-codex.md)（A1 3、B 2）。

- A1: 後で出す失敗は、積んだフレームより後の `Update` で出す（同じ `Update` で回り続けない。R-1、D-5）。null の要素は 1.x と同じ 9002（R-2、D-4）。`DetectPatterns` の結果は 1.x の生の名前の順（R-3、D-7）。内容の確かめは 1.x と同じ項目の順で、型の確かめも C# で（Codex C-1・C-2、D-4）。同じ scope の差し替えでは基準を今の count に戻す（Codex C-3・R-7、D-8）
- A2: 絞らない Snapshot の一致は全部の項目（R-4、D-7）
- B: 古い受け手は新しい `done` の中で外す、世代は `user_data`（R-5、D-2・D-8）。破棄の時の受け手（R-6、D-8）。文言は番号ごとの固定で、1.x の値入りの文とは違う（R-8、3 章）。67587 は 3 つの検出すべて（R-9、3 章）。コールバックの例外と解放と印（R-10、Codex C-5、D-9）。32 MiB を超える読み取り（R-11、D-7）。名前と型の U+0000（R-12、D-4）。後で出すものも破棄の後は捨てる（R-13、D-5）。試しの差し替え口（R-14、D-10）。D-3 の試しは表から写さない（R-15、4 章）
- C: 数と F-3、検出の完了の `request_id`、Clear は `WRITE_REJECTED` を返さない、Copy・Append・Clear の結果の行、MC-31 は 1 回に決める（R-16〜26 のうち実装に効くもの）

## 基本情報

| 項目 | 内容 |
|---|---|
| 親 | [artifact/topics/macos-c-abi-2](../../../topics/macos-c-abi-2/README.md) の段 3 の 3 つ目 |
| 目的 | `MacClipboardManager` を native-toolkit の C ABI `2.0.0`（`Clipboard.h`）の呼び出しに替える。公開の API（15 の操作、イベント、結果の型、`MacClipboardErrorCodes` の番号）は変えない |
| 一次ソース | `Clipboard.h`。native-toolkit（`31514fd5`）の `mac/MacLibraryCApi/MacLibraryCApi/Clipboard/*.swift`（エラーの表は `ClipboardMapping.swift` 269〜288 行）、`mac/MacLibrary/MacLibrary/Clipboard/`、`StructLayoutTests.m`。1.x は native-toolkit `8f06a8a1`（`ClipboardContentValidator.swift`・`ClipboardTypeIdentifierValidator.swift`・`ClipboardChangeMonitor.swift`） |
| 1.x の記録 | [項目の表 v4](2026-12-02-macos-clipboard-vm-test-plan-v4.md) の 7 章 |
| 手本 | iOS の Clipboard の写し方 [v5](../../ios/clipboard/designs/2026-11-15-ios-clipboard-cabi-design-v5.md)（特に D-12 の後で配る仕組み）、macOS の Dialog・Share の写し方 v3 と実装レビュー |

## 1. C ABI の要点

| # | 事実 | 出典 |
|---|---|---|
| F-1 | 関数 16、結果の読み 17、完了の型 11（done、change count、read、bytes、snapshot、scope、patterns、values、metadata、access behavior、bool）と受け手の change。**検出の 3 つの完了は 2 つ目の引数に `request_id`** | `Clipboard.h` |
| F-2 | エラーの値は 1.x の番号から写される。多対一: 1509・1510 → `WRITE_REJECTED`、1512・1523 → `INVALID_PARAMETER` | `ClipboardMapping.swift` 269〜288 行 |
| F-3 | 入口の拒み（完了なし）: NULL の要求・コールバック、`struct_size`・予約、内容の項目 0（`EMPTY_CONTENT`）、表現 0（`EMPTY_ITEMS`）、パターン 0（`EMPTY_PATTERNS`）、知らないビット、NULL の型、空の絞り、配列の NULL の要素、間隔の負・NaN・60 超、不正な UTF-8（`INVALID_PARAMETER`）。**内容は全部の項目の形を見てから**型の確かめに進む | `Clipboard.h`、`ClipboardMapping.swift` 114〜134 行 |
| F-4 | 検出のビットは iOS の順。1.x の C# の列挙と違う | `Clipboard.h` 99〜111 行 |
| F-5 | `detect_values` の JSON は 1.x のブリッジの形 | `ClipboardValuesJson.swift` |
| F-6 | 受け手の `done` は受け付けた登録に 1 回、最初のイベントより前。`listener_remove` は受け付けた登録ごとに**ちょうど 1 回**（2 回目は解放後の読み）。同じ scope の受け手と前面の変化の確かめは基準を共有し、**受け手を足しても基準は今の count に戻らない**（1.x の再開始は戻した） | `Clipboard.h`、`ClipboardChangeHub.swift` 74〜110 行、1.x `ClipboardChangeMonitor.swift` 78〜85 行 |
| F-7 | 書く・消すの完了は change count、`append` は ownership。Clear は `WRITE_REJECTED` を返さない | `Clipboard.h`、`ClipboardReceiver.swift` |
| F-8 | `not_local_only` は 0 がこの Mac の中だけ | `Clipboard.h` |
| F-9 | 2.0.0 の監視も背景では止まり、前面に戻った時に 1 回比べる（1.x と同じ） | `ClipboardChangeMonitor.swift` |

## 2. 決めること

| # | 決定 | 理由 |
|---|---|---|
| D-1 | **今の Manager の骨組みはそのまま使う**: 主スレッド（9003）、破棄（9004）、操作ごとの単一の実行（9001）、`TryPassGuards`、`DispatchRejectedResult`、`InvokeNative`、`Fire*Result`。`IsBridgeAvailable()` は Player で `MacNativeToolkitCApi.IsAvailable` | 1.x の記録を保つ。iOS の D-1 |
| D-2 | **静的なコールバックは操作ごとに 1 つ**（Copy・Append・Clear、Read、ReadData、Snapshot、CreatePasteboard、RemovePasteboard、DetectPatterns・DetectValues・DetectMetadata、AccessBehavior、CheckForegroundChange、受け手の done・change）。delegate は静的な欄。操作の完了の `user_data` は 0（単一の実行で 1 つ）。**受け手の `user_data` は登録の世代**（0 でない番号）。Manager は**今の世代**（イベントを出す受け手）と**待ちの世代**（足してから、その内部の確かめが終わって今の世代になるまでの受け手）を持ち、イベントは今の世代のものだけ、`done` と内部の確かめの完了は待ちの世代のものだけ受ける（R2-2、R3-2） | 単一の実行で同じ操作の完了は 1 つ。受け手は差し替えの間に 2 つありうる（R-5） |
| D-3 | **エラーの写し方（C → 1.x の番号）**: `EMPTY_CONTENT` 1501、`EMPTY_ITEMS` 1502、`EMPTY_PATTERNS` 1503、`INVALID_TYPE` 1504、`INVALID_NAME` 1505、`CONTENT_TOO_LARGE` 1506、`UNAVAILABLE` 1507、`CANNOT_REMOVE_GENERAL` 1508、`WRITE_REJECTED` は Copy で 1509・Append で 1510、`OWNERSHIP_LOST` 1511、`NOT_SUPPORTED` 1513、`READ_NOT_ALLOWED` 1514、`DETECTION_FAILED` 1515、`LOAD_FAILED` 1521、`TIMED_OUT` 1522、`CANCELED` 1524、`INVALID_PARAMETER` は Snapshot で 1512・StartObserving で 1523・ほか 1599、`UNKNOWN` とほか 1599。文言は番号ごとの固定の文（`MacLibrary` の `ClipboardError` の説明から、入力の値を除いたもの） | F-2 の逆。1.x の記録は番号で照らす |
| D-4 | **C# の先の確かめ（1.x の番号と順）**: 順は 9007（大きさ）→ (b) null の要素（9002）→ 9001（単一の実行）→ (a)・(c)（Codex C2-5）。(a) Copy・Append の内容は 1.x の `ClipboardContentValidator` と同じ順で: 項目 0 → 1501、**項目の順に**、その項目の表現 0 → 1502、その項目の型が 1.x の `ClipboardTypeIdentifierValidator` の規則（空、空白、**U+0000**、許されない文字など。C# に写す）に合わない → 1504。(b) 内容・型の配列・表現のバイト列の **null の要素は 9002**（1.x はビルダーが投げ、印を取る前に 9002。R-2）。(c) Snapshot の空の絞り 1512、StartObserving の間隔（0 以下・NaN・60 超）1523、ReadData の null・空の型 1302、DetectPatterns・DetectValues の空のパターン 1503、列挙に無いパターン 9005。(d) 貼り付け板の名前の U+0000 は 1505（R-12。すぐ出す）。(f) `ReadData` の型は特別に扱わない（1.x も C の文字列で渡して NUL で切れた。切った後が空なら 1302。R3-1・C3-1）。Snapshot の絞りの U+0000 を含む型は取り除いて渡し（1.x は JSON で全文を渡して一致しなかった。Codex C2-2）、残りが無ければ絞らずに呼んで一致の添字を空にする（置き換えの型は正しい型として一致しうる。C3-2）。(e) 32 MiB の要求の上限（9007）は今のまま | 1.x の番号と、複数の誤りのときの順（Codex C-1）を保つ。C の入口は形を先に見るので、C# が先に確かめる |
| D-5 | **後で出す経路**（iOS の D-12 と同じ）: C の入口の拒み（`NONE` 以外）と、D-4 のうち 1.x が完了で返したもの（1501・1502・1503・1504・1512・1523・1302）は、**単一の実行の印を持ったまま、積んだフレームの番号を付けて Manager の外の静的な列**に入れる（`ReadData` の型は特別に扱わない。D-4 (f)）。**自分の GameObject（`DontDestroyOnLoad`、無ければ作る）に付ける常駐の部品**（`MacClipboardLaterPump`。ディスパッチャーが壊されても止まらない。R2-4。部品の GameObject が壊されても列は静的で、**公開の操作の入口（主スレッドの確かめの後、単一の実行の確かめより前）で部品が無ければ作り直す**。C4-1・R3-8）の `Update` が、**積んだフレームより後の**ものだけを取り出して `Fire*Result`（印を外し、イベントを積む。**`Dispatch` と `DispatchRejectedResult` は、主スレッドで積む時にディスパッチャーが壊れていれば `UnityMainThreadDispatcher.Instance` で取り直して覚え直す**。主スレッドの外の `DispatchOffThreadRejection` は取り直さない。R3-3・C3-3、R4-4）。破棄の後とリセットの後は捨てる（R-13）。受け手の中から同じ失敗を呼び直しても、次のフレームに回る（R-1） | 1.x は Swift の Task で後の回に返した。dispatcher は空になるまで回すので、そのまま積むと回り続ける |
| D-6 | **要求の写し方**: 内容は項目ごとに `representation` の配列。`options` は `not_local_only = localOnly ? 0 : 1`（null の options は NULL。EditMode の必須の試し 3 つ: null → NULL、`PrivacyPreservingDefault`・`Create(true)` → 0、`Create(false)` → 1）。scope は General → NULL、RemovePasteboard だけ `kind = GENERAL` の構造体（1508 を保つ）。ownership は scope と change count。作る要求は Named（名前）・Unique（NULL）。パターンは表で写す（`1u << (int)pattern` にしない） | F-4・F-8 |
| D-7 | **結果の写し方**: Copy → `OwnershipChanged`・受け手に ownership（scope と change count）。Append → ownership（前の change count のまま。MC-2）。Clear → change count。Read → 項目ごとの型と、型ごとのバイト列（`read_result_data`）。**表現 1 つが 32 MiB（`MaxResponseBytesPerRepresentation`）を超えたら 9006**（1.x と同じ番号。R-11）。ReadData → NULL は `Data = null`、サイズ 0 は空の配列（MC-16）、32 MiB を超えたら 9006（1.x と同じ。R-11）。Snapshot → change count、項目ごとの型、**一致の添字（絞らないときは全部の項目。1.x と同じ。R-4）**。CreatePasteboard → 要求の種類と名前。DetectPatterns → ビットを表で列挙に戻し、**1.x の生の名前（`MacClipboardPayloads.cs` 446 行の表）の ordinal の順に並べる**（R-3）。DetectValues → `TryParseDetectedValues`（読めなければ 9006）。DetectMetadata → `CONTENT_TYPE` のビットと型。AccessBehavior → 0〜4 をそのまま。CheckForegroundChange → `changed != 0`。変化 → scope と change count | 1.x の結果の型と順をそのまま作る |
| D-8 | **監視**: StartObserving は新しい受け手を足し、それを待ちの世代にする。**その `done` の中で**: 成功なら、`check_foreground_change_async` を同じ scope で 1 回呼ぶ（**内部の確かめ**。`user_data` は待ちの世代、受け口は内部の確かめ専用で、利用者の `CheckForegroundChange` の単一の実行・イベントには触れない。R2-3）。**内部の確かめの完了で**（その時に基準は今の count に戻っている。1.x の再開始と同じ。Codex C2-1、R2-1）、待ちの世代を今の世代にし、前の受け手を外し、開始の成功を出す（結果の `changed` は捨てる）。内部の確かめが失敗しても、**入口で拒まれても**同じく進める（基準は戻らないが、監視は 1.x と同じく始まる。ログを出す）。**例外の決まり（段ごと。R3-4、R4-1）**: `done` の本体か内部の確かめの完了の本体が投げたら、(1) 新しい受け手が**まだ今の世代になっていなければ**、待ちの世代を空にして新しい受け手を一度だけ外し、前の受け手は残し、1599 で開始を失敗にして印を外す。(2) **既に今の世代になっていれば**、何も外さず、開始の成功がまだなら成功を出して印を外す（監視は動いている）。どちらも待ちの世代を空にするので、後から来る完了は受けない。**破棄**は、待ちの受け手を（`done` の前でも、内部の確かめの間でも）一度だけ外す。失敗なら新しい受け手を外し、前の受け手はそのまま（MC-33b）。StopObserving は受け手を外し、成功を後で出す経路（D-5）で出す。**破棄**では、今の受け手と `done` を待っている受け手を、それぞれ一度だけ外す（ハンドルは外したらすぐ 0 に。2 回外さない。R-6） | 1.x の監視は 1 つ、再開始は基準を戻した（MC-32・33b・34・38） |
| D-9 | **コールバックの約束**（R-10、Codex C-5）: 本体全体を `try/catch`（C へ出さない）。結果のハンドルは `finally` で必ず解放（破棄の後に捨てる経路でも）。読みが投げたら 1599 で完了し、単一の実行の印を外す。`NONE` なのに**必ずあるはずの**ハンドル（Read の結果、Snapshot、CreatePasteboard の名前、DetectValues の JSON）が NULL なら 1599。`ReadData` のデータと `DetectMetadata` の型の NULL は正しい形（Codex C2-3） | `Clipboard.h` 38 行。Dialog・Share の実装レビュー |
| D-10 | 宣言と変換は `Runtime/macOS/Clipboard/MacClipboardCApi.cs`（`#if UNITY_STANDALONE_OSX \|\| UNITY_EDITOR`）。**純粋な部分**（エラーの写し、D-4 の確かめ、型の規則、要求の組み立て、パターンの表と順、ハンドルから取った値から結果を作る部分）と、**コールバックの本体の生の値を受ける internal の関数**（Share の `CompleteFromNative` と同じ。R-14）は Editor でも組み、EditMode・Editor の PlayMode で照らす。**外へ出す呼び出し**（受け手の足し・外し、内部の確かめ、結果の読みと解放）は internal の差し替えられる関数の表（`MacClipboardNative`。Player では C ABI、試しでは偽で、呼ばれた回数を数え、失敗の値・受け手のハンドル・例外を返せる）を通す（Codex C2-4、R3-6） | 3-S の決まり |
| D-11 | JSON の Builder は段 4 まで残す。Parser は `TryParseDetectedValues` を使う | 計画 MU-8 |

## 3. 振る舞いの対応

| 場面 | 1.x（記録） | `2.0.0`（この設計） | 区分 |
|---|---|---|---|
| MC-1〜16、20、21、23〜27、30、32〜38、40〜49 | 記録の行 | 同じ番号と結果 | 同じ |
| MC-31（背景で 2 回書いて前面へ） | 1 回 | 1 回（F-9） | 同じ |
| 検出の 67587（MC-22 と、ほかの 2 つの検出） | 1515 | 1514（C ABI が denied に写す） | 既知の差分 |
| 列挙に無いパターン | 9002 | 9005 | 既知の差分 |
| エラーの文言 | 値を含む文（項目の番号、型、名前） | 番号ごとの固定の文 | 既知の差分（記録は番号で照らす） |
| 貼り付け板の名前の U+0000 | 1.x は空だけを断った（NUL の後を含む全文の名前） | 1505 | 既知の差分（R2-5） |
| Snapshot の絞りの U+0000 を含む型 | 1.x は JSON で全文を渡した。OS の型の解決が NUL をどう扱うかは測っていない（一致しなかった見込み） | 取り除く（D-4 (f)） | 既知の差分の候補（C4-2・R3-7。測っていない） |
| 同じフレームで、同じ scope の再開始と利用者の `CheckForegroundChange` | 1.x は再開始が先に基準を戻し、確かめは False | 内部の確かめが後に走るので、確かめが True のことがある | 既知の差分（R3-5） |
| 同じフレームの MC-14b の届く順 | 1.x の Task の順 | 後で出す経路の順（同じフレームの 2 回目の 9001 は保つ） | 記録 |

## 4. 変えるもの

| もの | 中身 |
|---|---|
| `MacClipboardCApi.cs`（新） | 定数、構造体、12 の delegate、宣言、D-3・D-4・D-6・D-7 |
| `MacClipboardLaterPump.cs`（新） | D-5 |
| `MacClipboardManager.cs` | `IsBridgeAvailable`、`InvokeNative` の呼び出し、コールバック（D-2・D-9）、監視（D-8）、`OnDestroy` |
| `Tests/Runtime`（EditMode） | 構造体と定数、`ReadData` の型の NUL の前で切れること（純粋な関数で。R4-5）、**D-3 の全行を表から写さずに書いた期待で**（R-15）、D-4（項目の順の複合の入力、型の規則、U+0000、null の要素）、D-6（`not_local_only` の 3 つ、General、パターンの全 11）、D-7（パターンの順、32 MiB、一致の添字）、宣言と署名 |
| `Tests/PlayMode`（Editor） | D-5（同じフレームの 2 回目が 9001、積んだフレームより後に 1 回、受け手の中から呼び直しても回り続けない、破棄の後は捨てる、ディスパッチャーを壊しても出る）、D-8（差し替えの順: 内部の確かめの完了の後に前を外す、待ちの世代のイベントは捨てる、失敗の差し替えで前のイベントが続く、内部の確かめが利用者の確かめに混ざらない、内部の確かめが拒まれても始まる、`done` の例外で印が外れる、破棄（`done` の前・内部の確かめの間）で一度だけ外す。偽の `MacClipboardNative` で回数を数える）、D-4 (f)（Snapshot: 文字列の項目に対し `"public.utf8-plain-text\0x"` だけの絞りは一致なしで型と count は返る、NUL の型と正しい型の混ざった絞り）、ポンプだけを壊した後の再開始（C4-1）、段ごとの例外（R4-1）、D-9（読みの例外、ハンドルの解放の回数） |
| VM のハーネス | `NTK_MAC_CABI_2_CLIPBOARD`。各手順を項目の表 v5 の 2.0.0 の全文と照らす |

## 5. 確かめ

| # | 確かめること | どこで |
|---|---|---|
| V-1 | EditMode と Editor の PlayMode。iOS・Android の Profile でも純粋な関数と宣言のテスト | この Mac |
| V-2 | VM の 15 と 26、Mono と IL2CPP で Clipboard の全項目、Dialog・Share の全項目も | VM |

## 6. 段 4 に送るもの

67587 の番号、列挙に無いパターンの番号、文言が固定になること。
