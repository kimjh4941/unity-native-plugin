# macOS Share の C ABI `2.0.0` への写し方の設計 v3

## 0. v2 からの変更（レビュー v2。ここで止めた）

[サブエージェント](../reviews/2026-12-02-macos-share-cabi-design-review-v2-subagent.md)（A1 0、A2 1、B 2、C 4）、[Codex](../reviews/2026-12-02-macos-share-cabi-design-review-v2-codex.md)（A1 0、B 2）。2 人とも A1 が 0 なので止め、A2 と中心の契約に関わる B を直した。

- R2-1: 4 章の Manager の行に残った「`OnDestroy` で表を空に」を D-1 に合わせた
- R2-7・C2-2: `ShareCompleted` は**完了のコールバックの時点の** `_instance?.ShareCompleted` を写し、次の `Update` でその写しを呼ぶ（1.x の `FireShareResult` と同じ）。破棄 → 作り直し → 完了は新しい Manager のイベント、完了 → 破棄 → 作り直し → `Update` は写したイベント、を PlayMode で確かめる
- C-1 の残り: 完了の配り `Complete(番号, error, completed, service_name)` は生の値を受け、表の操作と名前で `MacShareResult` を作る（破棄の後でも `Operation` と全文が正しい。PlayMode で確かめる）
- R2-3・C2-1: 窓をしまった・別の Space の行を既知の差分に直した。名指しも前面と窓を見る（1.x は見なかった）
- R2-2: 6 章に、自分の modal の窓、U+0000、`ACTIVITY_FAILED` の OS の理由、`UNKNOWN` の文を足した
- 直さなかったもの: C（R2-4〜6、R-10 の行の引用）

## 0.1 v1 からの変更（レビュー v1）

[サブエージェント](../reviews/2026-12-02-macos-share-cabi-design-review-v1-subagent.md)（A1 1、B 8、C 6）、[Codex](../reviews/2026-12-02-macos-share-cabi-design-review-v1-codex.md)（A1 2、B 1）。

- A1: 破棄で消すのは受け手と Manager だけ。操作と名前は完了まで表に残す（R-1・C-1、D-1）。値の途中の U+0000 は警告を出して切れる形を既知の差分にする（C-2・R-8、D-5）
- B: どの Manager の `ShareCompleted` に出すか（R-2、D-1）。静的な delegate（R-3、D-7）。C# の署名（R-4、D-9）。出す時点の試しは Editor の PlayMode（R-5、4・5 章）。前面でない場合と自分の modal の窓（R-6、3 章）。`Failed to share:` の前置き（R-7・C-3、D-8）。ハーネスの進行中の確かめ（R-9、4 章）
- 直さなかったもの: C（R-10〜14。行の引用、入口の拒みの網羅、文の細部）。実装の中で直せるものは直す。R-15（結果を報告しないサービスは受け手を持ち続ける）は既知の差分として 3 章に書いた


## 基本情報

| 項目 | 内容 |
|---|---|
| 親 | [artifact/topics/macos-c-abi-2](../../../topics/macos-c-abi-2/README.md) の段 3 の 2 つ目（Dialog の後） |
| 目的 | `MacShareManager` を、3-S の仮の失敗の経路から native-toolkit の C ABI `2.0.0`（`Share.h`）の呼び出しに替える。公開の API（`Share`・`ShareViaService`、`ShareCompleted`、`MacShareResult`、`MacShareItem`・`MacShareContentPayload`・`MacShareServiceNames`）は変えない |
| 一次ソース | パッケージの `Plugins/macOS/mac-native-toolkit-capi-2.0.0.xcframework/…/Headers/NativeToolkitC/Share.h`。native-toolkit（`31514fd5`）の `mac/MacLibraryCApi/MacLibraryCApi/Share/{ShareReceiver,ShareMapping}.swift`、`mac/MacLibrary/MacLibrary/Share/`、`mac/MacLibraryCApiTests/StructLayoutTests.m` 165〜187 行 |
| 1.x の記録 | [項目の表 v4](2026-12-02-macos-share-vm-test-plan-v4.md) の 5 章（15 と 26 で全項目が同じ） |
| 手本 | iOS の Share の写し方 [v3](../../ios/share/designs/2026-11-15-ios-share-cabi-design-v3.md)、macOS の Dialog の写し方 [v3](../../dialog/designs/2026-12-02-macos-dialog-cabi-design-v3.md) |

## 1. C ABI の要点（一次ソースから）

| # | 事実 | 出典 |
|---|---|---|
| F-1 | 要求の文字列・配列・構造体は呼び出しの中で写される。返った直後に解放してよい | `ShareMapping.swift`（`CApiString`・`StructReader` で写す） |
| F-2 | 入口の拒み（完了なし）: NULL のコールバック → `INVALID_PARAMETER`。`ntk_share_with_service_async` は次に名前（NULL・`""` → `INVALID_PARAMETER`）、それから要求。項目 0 → `EMPTY_CONTENT`（項目を読む前）。項目の kind の範囲外、`value` の NULL、`reserved*` の 0 でない値、除く一覧・受け手の一覧の NULL の要素・NULL で数が 1 以上、不正な UTF-8 → `INVALID_PARAMETER` | `Share.h` 143〜152 行、`ShareMapping.swift` |
| F-3 | 完了のエラー（`MacLibrary` の `ShareError` の番号から）: `EMPTY_CONTENT`（有効な項目が無い）、`INVALID_URI`、`IMAGE_LOAD_FAILED`、`FILE_NOT_FOUND`、`SHOW_FAILED`（基点が無い・**進行中**・表示役が無い）、`NO_SHARE_TARGET`（名前のサービスが無い）、`ACTIVITY_FAILED`、`INVALID_PARAMETER`（項目）、`NOT_FOREGROUND`、ほかは `UNKNOWN`。エラーのとき `result` は NULL | `ShareMapping.swift` `error(for:)` |
| F-4 | 進行中の共有がある間の呼び出しは、受け付けた（`NONE`）後に完了で `SHOW_FAILED`。背景では完了で `NOT_FOREGROUND`（名前を探す前に前面を見る）。取り消しの口は無い。結果を報告しないサービスでは進行中が残る | `Share.h` 136〜149 行 |
| F-5 | 結果: `completed`（1 は共有した、0 はピッカーを閉じた・サービスを取り消した）、`service_name`（選んだサービスの題。無ければ NULL） | `Share.h` 151〜154 行 |
| F-6 | 主スレッドで呼べば、完了は呼び出しの中では来ない。`release` は NULL でよい。`user_data` はそのまま返る | `Share.h` 26〜37 行 |
| F-7 | 構造体（`pack(8)`）: item 24（0/4/8/12/16）、request 40（0/4/8/16/24/32）、service request 48（0/4/8/16/24/32/40） | `StructLayoutTests.m` 165〜187 行 |
| F-8 | 2.0.0 の Share と Dialog は同じ列で、ピッカーを出している間に求めた Dialog はピッカーが閉じるまで待つ（項目の表 v4 の D-4） | 項目の表 v4 |

## 2. 決めること

| # | 決定 | 理由 |
|---|---|---|
| D-1 | **呼び出しごとに受け手を持つ**。`user_data` は呼び出しの番号（0 でない `long`）、`release` は NULL。番号から「操作（`share`・`shareViaService`）、名前（`ShareViaService` の）、受け手」を引く表（純粋な internal の型、`lock`）に、組み立てた後・呼ぶ前に入れ、完了で取り出す。拒み・受け付けの前の例外では自分で取り出す。受け付けた後の例外では取り出さない（完了が来る）。**`OnDestroy` では受け手だけを消し、操作と名前は完了まで残す**（1.x が `s_onShare` を消したのと同じ。操作ごとの文と `Operation` は 1.x と同じに作れる。R-1・C-1）。番号は戻さない。**`ShareCompleted` は完了のコールバックの時点の `_instance?.ShareCompleted` を写し、次の `Update` でその写しを呼ぶ**（1.x の `FireShareResult` と同じ。無ければイベントは出ない。`Instance` で作り直さない。R-2、R2-7、C2-2） | 1.x は受け手を種類ごとに 1 つ（後勝ち）で持ち、2 つ目の呼び出しで 1 つ目の受け手が失われた（MS-11・11c・11d）。iOS の D-1 と同じ。Dialog と違い、1.x の Share のイベントは呼んだ Manager でなく今の `_instance` に出ていた |
| D-2 | **項目は 1.x と同じに整える**: null の項目、`type` が `text`・`url`・`image`・`file` 以外の項目（ordinal で比べる）、`value` が null の項目を捨て、`Debug.LogWarning` を 1 行（件数と `type` だけ）。残りが 0 なら `"No shareable items were provided."` | 1.x は Builder と Swift のパーサーが黙って捨てた（MS-10・19・23・24・25 の記録）。2.0.0 は捨てずに入口で拒む（F-2）。iOS の D-2 と同じ |
| D-3 | **除く一覧・受け手の一覧に null の要素が 1 つでもあれば、一覧をまるごと捨てる**（`Debug.LogWarning`） | 1.x のパーサーの `as? [String]` が一覧を捨てた（MS-17・18 の記録） |
| D-4 | `subject` は `string.IsNullOrWhiteSpace` なら NULL | 1.x の Builder と同じ |
| D-5 | 種類: `text` → `TEXT`、`url` → `URL`、`image` → `IMAGE_FILE`、`file` → `FILE`。**値・`subject`・除く一覧・受け手・名前に U+0000 があれば `Debug.LogWarning` を出す（C の文字列はそこで切れる。値は出さない）**（C-2・R-8。iOS の D-5 と同じ。1.x は JSON で全文を渡した） | `Share.h` の項目の種類 |
| D-6 | **順は今の C# の確かめ（`ShareViaService` は名前の空、それから項目の空）→ `IsAvailable` → 整え（D-2〜D-4）→ 組み立て → 表に入れる → 呼ぶ**。C# で断った失敗・使えない・拒み・受け付けの前の例外は、今と同じく次の `Update` に出す（`ShareCompleted` → 受け手）。使えない（Editor など）→ 今の文 `"macOS share is only available on a macOS Standalone player."`。拒み → `"Failed to share: the request was rejected (<名前>)."` と `Debug.LogError`。例外 → `"Internal error: <ex.Message>"` | 1.x の時点（`FireShareResult` で次の `Update`）。整えの後なので拒みは起きない見込み |
| D-7 | **完了は主スレッドで読み、`ntk_share_result_free` で解放してから、次の `Update` に `ShareCompleted` → その呼び出しの受け手**。コールバックの本体全体を `try/catch`、`finally` で解放。`NONE` → `MacShareResult.Success(op, completed != 0, service_name)`。読めなければ `UNKNOWN` の失敗。**コールバックの delegate は静的な欄に持ち、その関数ポインターを渡す**（GC で失われない。R-3） | 1.x の時点と順（MS-1 の記録: イベントが先）。Dialog の D-11 と同じ |
| D-8 | **完了のエラーの文言は 1.x の文（記録）に合わせる**。入力の道は含めない（呼んだ側の値をそのまま返さない）が、サービスの名前は 1.x と同じく含める（呼び出しの表に持つ）: `INVALID_URI` → `Invalid URL.`、`IMAGE_LOAD_FAILED` → `Failed to load image.`、`FILE_NOT_FOUND` → `File not found.`、`NO_SHARE_TARGET` → `Sharing service unavailable: <名前>.`（1.x と同じ全文）、`NOT_FOREGROUND` → `share` は `No key window available to anchor the sharing picker.`（1.x の MS-12 と同じ全文）、`shareViaService` は `The app is not in the foreground.`、`SHOW_FAILED` → `A share operation is already in progress, or the sharing picker could not be shown.`（進行中と基点なしを C ABI が分けない）、`ACTIVITY_FAILED` → `Failed to share: the sharing service failed.`（1.x の前置きを保つ。1.x は OS の理由を続けた。R-7・C-3）、`EMPTY_CONTENT` → `No shareable items were provided.`、`INVALID_PARAMETER` → `Invalid share item.`、ほか → `Failed to share: <名前>.` | 1.x の文を保てるものは保つ。道は 2.0.0 が返さず、C# で足すと呼んだ側の道をそのまま出すことになる（iOS の D-8 と同じ） |
| D-9 | 宣言と変換は新しい `Runtime/macOS/Share/MacShareCApi.cs`（`#if UNITY_STANDALONE_OSX \|\| UNITY_EDITOR`）。宣言は使う 5 つ（`ntk_share_content_async`・`ntk_share_with_service_async`・`ntk_share_result_completed`・`ntk_share_result_service_name`・`ntk_share_result_free`）。コールバックと呼び出しは `UNITY_STANDALONE_OSX && !UNITY_EDITOR`。構造体は F-7（予約は明示の欄、`StructureToPtr`）。項目の配列は 1 つの塊を `MacNativeToolkitCApi.Alloc` で確保。**C# の署名**: `ntk_share_content_async` は `Int32(ref ShareRequest, IntPtr, IntPtr, IntPtr)`、`ntk_share_with_service_async` は `Int32(IntPtr, ref ShareServiceRequest, IntPtr, IntPtr, IntPtr)`、`ntk_share_result_completed` は `Int32(IntPtr)`、`ntk_share_result_service_name` は `IntPtr(IntPtr, out UIntPtr)`、`ntk_share_result_free` は `Void(IntPtr)`、**完了の delegate は `Void(IntPtr, Int32, UInt32, IntPtr)`（Dialog と違い要求の ID が無い。R-4）** | 3-S の決まり、Dialog の D-3・D-14 |
| D-10 | `MacShareJsonBuilder` とそのテストは段 4 まで残す（使われなくなる） | 計画 MU-8 |
| D-11 | 購読者の例外は今の `InvokeInOrder` のまま | 1.x と同じ |
| D-12 | 呼び出しの表と完了の配り `Complete(番号, error, completed, service_name)`（生の値を受け、表から取り出し、表の操作と名前で `MacShareResult` を作り、イベントを写して次の `Update` に出す）は、Editor でも組まれる internal の関数にし、EditMode と Editor の PlayMode で確かめる。`[MonoPInvokeCallback]` の本体は読み取り・解放・その呼び出しだけ | iOS の D-13、Dialog の R2-2 |

## 3. 振る舞いの対応（1.x の記録と `2.0.0` の見込み）

| 場面 | 1.x（記録） | `2.0.0`（この設計） | 区分 |
|---|---|---|---|
| MS-1〜5、14、15、20〜22、26 | 記録の行 | 同じ | 同じ |
| MS-10・17・18・19・23・24・25（整える項目と一覧） | 捨てる | 同じ（D-2・D-3。警告のログが増える） | 同じ |
| MS-13（無いサービス） | `Sharing service unavailable: com.example.unknown.` | 同じ全文（D-8） | 同じ |
| MS-6・7（有効でない URL） | `Invalid URL: not a url.` | `Invalid URL.` | 既知の差分（文言） |
| MS-8・9 | 道を含む文 | `Failed to load image.`・`File not found.` | 既知の差分（文言） |
| MS-11・11c・11d（ピッカーを出している間の 2 つ目） | 2 つ目の失敗はすぐ、1 つ目の受け手が失われる（後勝ち）。11d は変換が先で `Invalid URL` | 呼び出しごとにちょうど 1 回。2 つ目は受け付けた後の完了で `SHOW_FAILED`（11c は C# の確かめで `No shareable items were provided.`） | 既知の差分 |
| MS-11b（ピッカーの間に名指し） | `call-service` が `already in progress` | `SHOW_FAILED` の文 | 既知の差分（文言） |
| MS-11e（ピッカーの間の Dialog） | アラートが出て、ピッカーが閉じる。Dialog → Share の順 | アラートはピッカーが閉じるまで出ない（F-8）。Share → Dialog の順 | 既知の差分（記録する） |
| MS-12（背景でピッカー） | `No key window available to anchor the sharing picker.` | 同じ全文（`NOT_FOREGROUND`。D-8） | 同じ |
| MS-16（背景で名指し） | `Sharing service unavailable: com.example.unknown.`（前面を見ない） | `The app is not in the foreground.` | 既知の差分 |
| MS-16b（背景で有効でない URL） | `Invalid URL: not a url.` | `No key window available to anchor the sharing picker.`（前面が先） | 既知の差分 |
| 結果を報告しないサービスの後 | 以後 `already in progress` | 以後 `SHOW_FAILED` の文 | 既知の差分（文言。VM では起こせない） |
| Manager を破棄した後の完了 | 受け手は消え、イベントは今の `_instance` に（無ければ出ない）、操作と文は正しい | 同じ（D-1） | 同じ |
| 窓が無い（ピッカー） | `No key window …`（keyWindow ?? mainWindow が無いとき） | `NOT_FOREGROUND` の文（同じ全文） | 同じ見込み（VM では項目にしない。R-6） |
| 窓をしまった・別の Space（ピッカー） | 主窓が残れば基点にして出そうとする | 出ず、`NOT_FOREGROUND` の文（見えて、しまわれておらず、今の Space の窓を求める） | 既知の差分（R2-3、C2-1。VM では項目にしない） |
| 前面でない・窓の無い名指し（`ShareViaService`） | 前面も窓も見ない | `NOT_FOREGROUND` の文 | 既知の差分（R2-3） |
| アプリ自身の modal の窓が出ている間 | 出す | `SHOW_FAILED` の文の見込み | 既知の差分（R-6。VM では項目にしない） |
| 値の途中の U+0000 | 全文が届く | そこで切れる。`LogWarning` | 既知の差分（D-5） |
| 結果を報告しないサービス | 受け手を持ち続ける | 受け手を表に持ち続ける（R-15） | 同じ |
| Editor | `macOS share is only available on a macOS Standalone player.` | 同じ（D-6） | 同じ |

## 4. 変えるもの

| もの | 中身 |
|---|---|
| `Runtime/macOS/Share/MacShareCApi.cs`（新） | 定数、構造体、delegate、宣言、整え（D-2〜D-4）、組み立て、文言（D-6・D-8）、結果の写し |
| `Runtime/macOS/Share/MacShareCalls.cs`（新） | 呼び出しの表（D-1・D-12） |
| `Runtime/macOS/Share/MacShareManager.cs` | 3-S の仮の経路を消す。`Share`・`ShareViaService` は D-6 の順。静的なコールバック（D-7）。`OnDestroy` で表の受け手だけを消す（D-1。操作と名前は残す） |
| `Tests/Runtime`（EditMode） | 構造体の大きさと全項目の位置、`Share.h` の定数、整え、組み立て（読み戻し）、文言の全文、呼び出しの表（取り出し、`OnDestroy` で受け手だけ消える、操作と名前が残る）、`MacCApiDeclarationTests` の期待と署名（コールバックの型も） |
| `Tests/PlayMode`（Editor） | `UnityMainThreadDispatcher` を使う所（R-5）: 完了の配り（`Complete`）が呼んだ時点では出ず、次の `Update` で `ShareCompleted` → 受け手の順に 1 回。破棄 → 作り直し → `Complete` は新しい Manager のイベント 1 回・受け手 0 回で、`Operation` と全文（`NO_SHARE_TARGET` の名前入り）が正しい。`Complete` → 破棄 → 作り直し → `Update` は写したイベント 1 回・受け手 1 回・新しいイベント 0 回（C2-2）。C# の確かめ・拒み・例外の後の 1 回。Editor の経路（使えない）の 1 回 |
| VM のハーネス | `MacHarnessBuild` に `NTK_MAC_CABI_2_SHARE`（3-R の Share の手順と段 2 の `share-picker-escape` が戻り、`share-unavailable` は組まれない）。**各手順は 2.0.0 の `detail` の全文と照らす**（項目の表 v5 に先に書く）。項目の前の「進行中の確かめ」は 2.0.0 では `NO_SHARE_TARGET` の全文（`Sharing service unavailable: com.example.unknown.`）**だけ**を「無し」とし、ほかの文（`SHOW_FAILED`・前面でない など）は回を止める（R-9）。各手順の前に Player を前面に |
| 文書 | 項目の表 v5（2.0.0 の期待の全文） |

## 5. 確かめ

| # | 確かめること | どこで |
|---|---|---|
| V-1 | EditMode と Editor の PlayMode（4 章）。iOS・Android の Profile でも Share の純粋な関数と宣言のテスト | この Mac |
| V-2 | VM の 15 と 26、Mono と IL2CPP で、Share の全項目（MS-14 は 26 だけ）が 3 章の期待の全文で通る。Dialog の全項目も通り続ける | VM |

## 6. 段 4 に送るもの（移行の注）

3 章の既知の差分: 文言（MS-6〜9・11b、`SHOW_FAILED`、`ACTIVITY_FAILED` は OS の理由を含まない、`UNKNOWN` の文）、呼び出しごとの受け手（MS-11 系）、ピッカーの間の Dialog（MS-11e）、背景と窓（MS-16・16b、しまった窓・別の Space、名指しも前面を見る）、自分の modal の窓の間は `SHOW_FAILED`、値の途中の U+0000 で切れる。
