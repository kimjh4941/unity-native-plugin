# macOS Notification の C ABI `2.0.0` への写し方の設計 v3

## 0. v2 からの変更（レビュー v2。ここで止めた）

[サブエージェント](../reviews/2026-12-02-macos-notification-cabi-design-review-v2-subagent.md)（A1 0、A2 1、B 1、C 8）、[Codex](../reviews/2026-12-02-macos-notification-cabi-design-review-v2-codex.md)（A1 0、A2 0、B 2）。**2 人とも A1 が 0 になり、3 回目は回さずに止める**（任された判断）。

- A2・B: 題・本文の長さは、C# が Swift の `Character` と同じに数えられる文字列でだけ C# で決め、ほかはライブラリに任せる（R2-1、C2-1。D-9）。id の正規表現は `\A…\z`（R2-2）
- B: 主スレッドの外の `Initialize()` の受け手の登録を lock で守る（R2-3。D-15）。NUL で切ってから空・長さを確かめる（C2-2、R2-7。D-10）
- C: MN-42 の区分（R2-4）、id が空の action の置き場所と 3 章の行（R2-5）、最初の Manager の前の行の 1.x（R2-6）、F-8 の空のキーと native-toolkit の記録（R2-8）、入口の呼び出しの例外（R2-9。D-17）、interaction の NULL の id（R2-10。D-14）

## 0.1 v1 からの変更（レビュー v1）

[サブエージェント](../reviews/2026-12-02-macos-notification-cabi-design-review-v1-subagent.md)（A1 1、A2 3、B 6、C 10）、[Codex](../reviews/2026-12-02-macos-notification-cabi-design-review-v1-codex.md)（A1 2、A2 3、B 5）。

- A1: userInfo の JSON の `/` は 1.x と同じ `\/` に戻してから結果の型に渡す（R-1、C-1。D-14）。後で出す列に待ちがある間は、ネイティブの完了とイベントも同じ列の後ろに並べる（C-2、R-5。D-3）
- A2: 1.x の content の確かめ（id・題・本文）を C# で trigger の確かめより前に置き、1.x の番号の順（1101 → 1102、権限は見ない）を保つ（C-3、R-3。D-9）。userInfo の空のキーは 1101（C-4、R-2。D-5 (b)。ヘッダーに書かれていないので native-toolkit に伝える）。印の無い古い通知と前の delegate、最初の Manager の前の応答（C-5、R-10。3 章）。U+0000 の扱いを 1.x に合わせて直し、残る差を既知の差分に書いた（R-4。D-10）
- B: スレッド（C-6、R-5。D-2・D-3・D-15）、ビルダーと表の持ち方（C-7、R-9。D-17）、JSON の読みの境界（C-8。D-4）、試しの一覧（C-9、R-7。4 章）、負の badge（C-10。D-5・3 章）、項目の表 v3 から回された決定（R-6。D-18）、id が空の action（R-8。D-5 (b)）
- C（R-11〜20）: 実装の時に直す。1008 → 1999（D-7）、`user_text` は NULL でなければ文字入力（空文字を含む。D-14）


## 基本情報

| 項目 | 内容 |
|---|---|
| 親 | [artifact/topics/macos-c-abi-2](../../../topics/macos-c-abi-2/README.md) の段 3 の 4 つ目（最後） |
| 目的 | `MacNotificationManager`（今は 3-S の「使えない」の形）を native-toolkit の C ABI `2.0.0`（`Notification.h`）の呼び出しに替える。公開の API（19 のメソッド、3 つのイベント、JSON の入出力、操作の名前の定数）は変えない |
| 一次ソース | `Notification.h`（`dist/1.15.0/mac` `a9e44211`）。native-toolkit の `mac/MacLibraryCApi/MacLibraryCApi/Notification/*.swift`（エラーの表は `NotificationMapping.swift` 229〜256 行）。1.x は native-toolkit `8f06a8a1` の `UnityMacPlugin/Notification/UnityMacNotificationJsonParser.swift`・`UnityMacNotificationManager.swift`、`MacLibrary/Notification/Domain/Error/NotificationDomainError.swift`、このリポジトリの `033a4fd:Runtime/macOS/Notification/MacNotificationManager.cs` |
| 1.x の記録 | [項目の表 v3](2026-12-02-macos-notification-vm-test-plan-v3.md) の 8 章 |
| 手本 | iOS の Notification の写し方 [v5](../../../ios/notification/designs/2026-11-15-ios-notification-cabi-design-v5.md)、macOS の Clipboard の写し方 [v5](../../clipboard/designs/2026-12-02-macos-clipboard-cabi-design-v5.md)（後で出す経路、差し替えの表）と実装レビュー v1 |

## 1. 1.x と C ABI の要点

| # | 事実 | 出典 |
|---|---|---|
| F-1 | 1.x の公開の API は JSON の文字列。ブリッジ（Swift）が読んだ。content は `id`・`title` が空でない文字列（無ければ 1301 `Failed to parse JSON: missing or empty 'id' in NotificationContent` など）、`body`・`subtitle`・`categoryIdentifier` は `as? String`、`badge` は `as? Int`、`userInfo` は `as? [String: String]`（値が 1 つでも文字列でなければ全体が nil）。読めない JSON は `invalid JSON for NotificationContent` | `UnityMacNotificationJsonParser.swift` |
| F-2 | trigger は `type`（省略で `immediate`）。`timeInterval` は `seconds`（`as? Double`、無ければ 1301）と `repeats`、`calendar` は `year`〜`second`（どれも省略可。`weekday` は無い）と `repeats`、ほかの `type` は 1301。C# の null は Objective-C で `{}` になり即時 | 同、項目の表 v3 の MN-14 |
| F-3 | category は `id` が空でない文字列（無ければ 1301）、`actions` は `as? [[String: Any]]`（全か無か）、`id`・`title` の欠けた action は捨てる。`isForeground`・`isTextInput`・`textInputPlaceholder` | 同 |
| F-4 | JSON の失敗はブリッジの呼び出しの中で完了を呼び、C# がディスパッチャーに積んで次の `Update` に出した。ライブラリの失敗は非同期。番号は `NotificationDomainError`（1001〜1999）と `BridgeError`（1301・1302）。文は値を含む（`Invalid notification content: <reason>`） | `UnityMacNotificationManager.swift`、`NotificationDomainError.swift` |
| F-5 | 1.x の C# は操作ごとの静的な枠（後勝ち。MN-20 の `call1` は来ない）。結果は「呼び出しの受け手 → `NotificationOperationCompleted`」を同じ `try` で。JSON を返す API と `HasPermission` はイベントを出さない。取り消し・削除は完了なし | `033a4fd` の `MacNotificationManager.cs` |
| F-6 | 1.x の記録（項目の表 v3、8 章）: 1 秒未満の trigger は show・schedule が 1102、update は検査せずに配信（MN-12・12b・12c）。update は `identifier` を使わず content の `id` で足す（MN-17・17b・17c）。権限が無くても show・schedule・update は成功（MN-4・4b）。要求の拒否は 1003（MN-2・2b）。`RemoveCategory("")` は 1103、65 文字は成功（MN-32）。`SetBadgeCount(-1)` は 1204（MN-41）。`CancelAllNotifications` は予約だけを消す（MN-21）。コールドスタートの応答は届かない（MN-50）。category の登録は全体を置き換えた（MN-35） | 項目の表 v3 |
| F-7 | C ABI: すべての `_async` は受け付ければ完了がちょうど 1 回（主スレッド、呼び出しの中では来ない）、拒めば完了なし。`system_code` は 0。content はビルダー（`content_create`・setter・`free`）。trigger と category と action は構造体 | `Notification.h` |
| F-8 | C ABI の入口の検査（`INVALID_PARAMETER`）: `content_create` の空の id・title、`set_category` の 64 文字超、`add_user_info` の予約のキーと空のキー（空のキーはヘッダーの説明に無い。R2-8）、`set_badge` の -1 未満、trigger（秒が有限で 0 より大、繰り返しなら 60 以上、繰り返さないなら 1 以上、calendar のビットが 0 でない、各値の範囲）、`schedule` の即時・NULL、`update` の空の identifier、文字入力でない action の placeholder、空の action の id、category の id の 1〜64 文字、`remove_category` の 64 文字超、`set_badge_count_async` の負。完了での検査（ライブラリ）: content の id の文字（A-Z・a-z・0-9・`-`・`_` の 1〜128）、題 128・本文 1024 文字 | `Notification.h`、`NotificationContentBuilder.swift`、`NotificationMapping.swift` |
| F-9 | 完了のエラー（`NotificationMapping.swift` 233〜256 行）: 1001・1007 → `NOT_SUPPORTED`、1002 → `PERMISSION_DENIED`、1003 → `AUTHORIZATION_FAILED`、1006 → `NOT_INITIALIZED`、1101・1102・1105 → `INVALID_PARAMETER`、1103 → `INVALID_PARAMETER` か `STORAGE_FAILED`（読み返せない）、1201 → `ADD_REQUEST_FAILED`、1204 → `SET_BADGE_COUNT_FAILED`、1205 → `SETTINGS_NOT_OPENED`、ほか `UNKNOWN` | 同 |
| F-10 | 権限: show・schedule・update は authorized・provisional でなければ `PERMISSION_DENIED` で完了し何も足さない。要求の拒否は `NONE` で値 0 | `Notification.h` |
| F-11 | イベントは interaction の受け手 1 つ（`action_id`・`user_text`〈文字入力のときだけ〉・`user_info_json`〈ライブラリのキーを除く。値は文字列〉・`is_launch`）。受け手が無い間は 32 件まで保ち、最初の受け手に渡す。登録は delegate が入っていなければ `NOT_INITIALIZED`。delegate は書き出しのフックが `Main.cpp` で入れる（3-S。`NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL` で入れない） | `Notification.h`、3-S の結果 |
| F-12 | 一覧はハンドル（id・題・本文・配信の日時のミリ秒〈予約は 0〉）。1.x の一覧の JSON は `identifier`・`title`・`body`（あれば）と、配信済みだけ `date`（`ISO8601DateFormatter`、UTC の `yyyy-MM-ddTHH:mm:ssZ`）を `JSONSerialization` で（`/` を `\/` にする） | `UnityMacNotificationJsonParser.swift`、MN-11 |

## 2. 決めること

| # | 決定 | 理由 |
|---|---|---|
| D-1 | **置き場所と形**（Clipboard の D-10 と同じ）: 宣言・構造体・純粋な変換は `Runtime/macOS/Notification/MacNotificationCApi.cs`（`#if UNITY_STANDALONE_OSX \|\| UNITY_EDITOR`）。外へ出す呼び出し（各操作の C の入口、install、受け手の足し、content のビルダー、ハンドルの読みと解放）は差し替えられる表 `MacNotificationNative`、Player のコールバックの入口はそこから Manager の internal な `Complete*` に値を渡すだけ。Manager は今の `#if UNITY_STANDALONE_OSX` から `\|\| UNITY_EDITOR` に広げ、Editor の PlayMode で偽の表を使って照らす | Clipboard で実装レビューを通った形。Editor で状態の遷移を確かめる |
| D-2 | **呼び出しごとの受け手**: `user_data` に呼び出しの番号を渡し、番号から受け手を引く表（`MacNotificationCalls`。Share の `MacShareCalls` と同じ。種類は操作の結果・`bool`・JSON）。番号は使い回さない。表に入れるのは呼ぶ前、取り出すのは完了・入口の拒み・例外のとき。**Manager の破棄で空にしない**（1.x の受け手は static で、破棄の後にも呼ばれた）。受け手が null でも C ABI には固定の受け口を渡す。`release` は NULL。**表は lock で守る**（公開のメソッドは 1.x と同じくどのスレッドからでも呼べる。主スレッドの外で呼べば、完了が戻る前に来ることがあるので、表には呼ぶ前に入れる。C-6） | 1.x の後勝ちは記録の MN-20 で、`2.0.0` は呼び出しごとに 1 回（**既知の差分**。失っていた結果が届くだけ） |
| D-3 | **時点と順**: 結果は「呼び出しの受け手 → `NotificationOperationCompleted`」（1.x の順）を別々の `try` で、イベントは結果を出す時の `_instance` から読む。ネイティブの完了は `UnityMainThreadDispatcher` で次の `Update`。**呼び出しの中で決まった結果**（JSON の失敗、C# の確かめ、入口の拒み、使えないとき、例外）は、新しい共通の `Runtime/macOS/Common/MacNextFrameQueue`（自分の GameObject の常駐の部品が、積んだフレームより後に完了の道で出す。Clipboard の D-5 と同じ。破棄の後も捨てない: 1.x の受け手は破棄の後にも呼ばれた）。**列に待ちがある間は、ネイティブの完了の結果とイベントも同じ列の後ろに並べる**（1.x で先に積まれた失敗を、後の完了が追い越さない。iOS の D-3。C-2）。列は lock で守り、主スレッドの外から積んだものにはポンプが次の回でフレームの番号を付ける（`Time.frameCount` は主スレッドだけ）。ポンプの GameObject は Manager の Awake と主スレッドで積む所で作る（主スレッドの外では作らない）。Clipboard の `MacClipboardLaterPump` は段 4 で寄せるかを決める | 1.x の JSON の失敗は呼び出しの中で積まれたので、受け手の中から呼び直すと同じ `Update` が回り続けた（Clipboard の D-5 の理由） |
| D-4 | **JSON の読み方**: 1.x の Swift（F-1〜F-3）を C# に写す（`MacClipboardJsonReader` を使う。同じ OS の中の共有）。失敗は 1301 で、**1.x の文をそのまま**（`Failed to parse JSON: <reason>`、reason も 1.x の文）。型の橋渡しは iOS の D-4 と同じ（`as? Int` は値がちょうど整数の数と bool、`as? Double` は数と bool、`as? Bool` は true・false と 0・1 の数、`as? [String: String]` は全か無か）。int32 に入らない整数は 1.x の `Int` と違うので 1101・1102（**既知の差分**、珍しい入力）。**読みの境界**: `MacClipboardJsonReader` を変えずに使い、BOM、64 段を超える入れ子、使わないキーの読めない数（`1e400`）は 1.x と違いうる（**既知の差分**、珍しい入力。C-8） | 1.x の番号と文を保つ |
| D-5 | **1.x では通り `2.0.0` で拒まれる値**（F-8）: (a) **1.x と同じ結果になるよう直して渡す**: `badge` の -1 未満は「設定しない」（-1。完了の結果は 1.x と同じ。表示の後のバッジの値が 1.x と同じかは測っていない: **既知の差分の候補**。C-10）。空の `categoryIdentifier` は category なし（`set_category` に NULL）。文字入力でない action の placeholder は捨てる。**update の秒数 0 より大で 1 未満の繰り返さない trigger は即時（NULL）**（1.x は update で trigger を見ず、0.5 秒後に配信した。MN-12c）。(b) **失敗にする（既知の差分）**: show・schedule の 1 秒未満・繰り返しで 60 秒未満・NaN・無限は 1102（1.x も 1 秒未満は 1102、繰り返しの 60 秒未満はプロセスが落ちた）。update の 0 以下・繰り返しで 60 秒未満は 1102（1.x は落ちた）。calendar の欄なし・範囲外は 1102（1.x は成功して予約に載らなかった。MN-15・15b）。schedule の即時・null は 1102（1.x と同じ）。最上位に予約のキー `com.jonghyunkim.nativetoolkit` を持つ userInfo は 1101（1.x は届けた。MN-34）。64 文字を超える `categoryIdentifier` は 1101（1.x は成功。MN-33）。**userInfo の空のキー**は 1101（`add_user_info` が拒む。ヘッダーの説明に無く、native-toolkit に伝えた。native-toolkit は振る舞いを変えず、ヘッダーの説明を書き足す。`d40ed354` に記録。1.x は通った。C-4、R-2）。(c) **落として続ける（既知の差分）**: `id` が空の action はその action だけを落とす（1.x はボタンを出した見込み。R-8、R2-5）。category の id の 65 文字以上は 1103。`RemoveCategory` の 65 文字以上は 1103（1.x は成功。MN-32） | 1.x の利用者の JSON が黙って変わらないように（iOS の D-5 と同じ考え） |
| D-6 | **update の `identifier`**: 1.x と同じく**使わず**、content の `id` を `update_async` の identifier に渡す（1.x の記録 MN-17・17b・17c と同じ結果: 引数の identifier の通知は残り、content の id で足すか置き換える）。`identifier` の空・U+0000 でも失敗にしない（1.x も見なかった）。公開の API の意味を直すかは段 4 で利用者に聞く | 公開の API の振る舞いを変える判断は利用者のもの（記憶 `feedback_macos_cabi_autonomy`） |
| D-7 | **エラーの写し方（C → 1.x の番号）**: `NOT_SUPPORTED` 1001、`PERMISSION_DENIED` 1002、`AUTHORIZATION_FAILED` 1003、`INVALID_PARAMETER` は操作で（show・schedule・update 1101、category の登録・削除 1103、badge 1204、ほか 1999）、`STORAGE_FAILED` 1103、`ADD_REQUEST_FAILED` 1201、`SET_BADGE_COUNT_FAILED` 1204、`SETTINGS_NOT_OPENED` 1205、`NOT_FOREGROUND`・`NOT_INITIALIZED` とほか 1999。**要求の拒否**（`NONE` で 0）は 1003（1.x の記録 MN-2・2b）。文言は番号ごとの固定の文（1.x の `errorMessage` から値を除く: 1101 `Invalid notification content.`、1102 `Invalid notification trigger.`、1103 `Invalid notification category.` など） | F-9 の逆。1.x の記録は番号で照らす |
| D-8 | **権限が無いときの show・schedule・update**: 1002（**既知の差分**: 1.x は成功して通知を足した。`2.0.0` は足さない。MN-4・4b） | F-10。C ABI が足さないので 1.x を保てない |
| D-9 | **C# の先の確かめ**は 1.x の順と番号で、後で出す経路（D-3）: JSON（1301）→ **1.x の content の確かめ**（id が `\A[A-Za-z0-9\-_]{1,128}\z`〈.NET の `$` は末尾の改行を許すので使わない。R2-2〉、題が 1〜128 文字、本文が 1024 文字以下。1101。**長さは、UTF-16 の長さが上限以下なら通す**〈Swift の `Character` の数は UTF-16 の長さを超えない〉。上限を超えるときは、サロゲート・CR・結合や書式の文字〈Mn・Mc・Me・Cf〉・ハングルの字母を含まなければ UTF-16 の長さが `Character` の数と同じなので C# で 1101、含めば C# では決めずライブラリの完了の検査〈Swift で数える。1101〉に任せる〈そのときは trigger の 1102 や権限の 1002 が先に出うる: **既知の差分**、珍しい入力〉。Mono の `StringInfo` は旗・肌の色・ZWJ の絵文字・CRLF を Swift より多く数える。R2-1、C2-1。1.x の `NotificationDispatchUseCases`・`NotificationScheduleUseCases` の `validateContent`）→ trigger（D-5 (b)、1102）→ D-5 (b) の content の値（1101）。権限（1002）は C ABI が完了で見る（1.x は見なかったので、誤りのある入力は権限より前に 1.x の番号になる。C-3、R-3）。D-10 の U+0000、`RemoveCategory("")` も同じ経路。`RemoveCategory("")` は 1103（1.x の記録 MN-32 を保つ。C ABI に渡せば `NONE`）。`SetBadgeCount` の負は C ABI の入口の拒みを 1204 に写す（1.x も -1 は 1204。MN-41） | 1.x の番号と時点を保つ |
| D-10 | **U+0000**: 取り消し・削除・`RemoveCategory` の引数は、1.x も C の文字列で渡して NUL で切れた（見込み）ので、**NUL の前で切って渡す**（1.x と同じ）。**切った後の文字列に**空（`RemoveCategory` は 1103）と長さ（65 文字以上で 1103）の確かめをかける（C2-2、R2-7）。content の `id` は 1.x の確かめ（D-9）が 1101 にする（1.x と同じ）。category・action の id と userInfo のキーの U+0000 は 1101・1103（1.x は JSON で全文が通った。C の文字列で切ると別の id になるので断る。**既知の差分**）。値（題・副題・本文・action の題・placeholder・userInfo の値）の U+0000 は値を出さない警告で、切れたまま渡す（**既知の差分**） | Clipboard の D-4 (d)、R-4 |
| D-11 | **一覧**: ハンドルから 1.x と同じ JSON（F-12）を作る。キーの順は `identifier`・`title`・`body`・`date`（1.x の `JSONSerialization` の順は決まっていない。記録は鍵の集合で照らす）。`date` はミリ秒を秒に切り捨てた UTC の `yyyy-MM-ddTHH:mm:ssZ`、0 の予約は書かない。文字列のエスケープは `JSONSerialization` と同じ（`\"`・`\\`・`\/`・`\b`・`\f`・`\n`・`\r`・`\t`、ほかの制御文字は `\u00XX`、非 ASCII はそのまま）。本文の NULL は鍵を書かない | 1.x の利用者が JSON を読む |
| D-12 | **状態と `HasPermission`**: 状態は `{"status":"<name>"}`（0 `notDetermined`、1 `denied`、2 `authorized`、3 `provisional`、6 とほか `unsupported`）。失敗は 1.x の番号。`HasPermission` は `has_permission_async` の値（失敗は false。1.x と同じ） | F-5 |
| D-13 | **完了を返さない公開の操作**（`CancelNotification`・`CancelAllNotifications`・`CancelScheduledNotification`・`CancelAllScheduledNotifications`・`RemoveDeliveredNotification`・`RemoveAllDeliveredNotifications`）: 固定の受け口を渡し、失敗だけ `LogWarning`。`CancelNotification` は `cancel_scheduled`、`CancelAllNotifications` は `cancel_all_scheduled`（1.x と同じ。MN-21）。null の identifier は呼ばずに警告 | F-5、F-6 |
| D-14 | **イベント**: interaction の受け手を**プロセスの間 1 つだけ**登録し、外さない（外すとライブラリが次の登録まで 32 件抱え、作り直した Manager に古い応答が届く。iOS の D-12）。`user_text` があれば `NotificationTextInputActionReceived`、無ければ `NotificationActionReceived`（action の id はシステムの識別子もそのまま）。**userInfo の JSON は `/` を `\/` に置き換えてから**今の結果の型に渡す（`2.0.0` は `/` をエスケープしない。1.x の `JSONSerialization` の既定は `\/` で、結果の型はエスケープを解かないので、置き換えないと `UserInfo` の値が 1.x と変わる。R-1、C-1。`2.0.0` の JSON は文字列の値だけで、`/` は文字列の中にしか出ない）。`user_text` が NULL でなければ文字入力（空文字も）。`notification_id` か `action_id` が NULL の応答は、ログに残して捨て、解放する（R2-10）。イベントは生きている Manager にだけ、次の `Update` に。**起動の応答**（`is_launch` 1）も同じ受け手で 1 回だけ届く（`get_launch_response_async` は呼ばない。**既知の差分**: 1.x は届かなかった。MN-50）。settings request の受け手は登録しない。interaction の読みが投げたら、ログに残して捨て、解放する（結果を返す相手が無い） | F-11 |
| D-15 | **`Initialize` と Awake**: Awake は受け手の登録だけ（`NOT_INITIALIZED` ならログに残して登録しない）。公開の `Initialize()` は `ntk_notification_install`（主スレッドだけ）を呼び、受け手が無ければ登録する。`NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL` の利用者は `Initialize()` を呼べば使える（起動の応答は届かない）。主スレッドの外の `Initialize()` は install を呼ばず `LogError`（C ABI の `WRONG_THREAD` を待たない）、受け手の登録だけする。**受け手の登録は lock の中で「まだ無い」を確かめてから**（同時の `Initialize()` で 2 つ登録すると、各応答が 2 回届く。R2-3） | 1.x の Awake は delegate を入れた。3-S で `Main.cpp` が入れるので、Awake で入れ直すと SKIP の意味が無くなる（iOS の D-13） |
| D-16 | **使えないとき**（Player で `MacNativeToolkitCApi.IsAvailable` が false、Editor）: 3-S の今の経路（`Notification is not available yet on this build.` と -1、false、イベントなし）を残す。時点は D-3 の待ち行列 | 3-S と同じ |
| D-17 | **ビルダーと表とコールバックの約束**: `content_create` から操作の呼び出しまでを 1 つの `try/finally` で囲み、ビルダーは必ず 1 回 `free`。`content_create` か setter が `NONE` でなければ操作を呼ばず、その値を D-7 で写して後で出す（表に入れる前なので取り出す物は無い）。表に入れるのは操作を呼ぶ直前、取り出しは「完了」「入口の拒み」「呼ぶ前の例外」のどれか 1 つで 1 回だけ（受け付けた後の後始末の例外は表に触らない: 完了が必ず来る）。**入口の呼び出しそのものが投げた**ら（`EntryPointNotFoundException` など）、受け付けられていないので表から取り出し、1999 を後で出す（R2-9）。コールバックは本体全体を `try/catch`、ハンドルは `finally` で 1 回解放、読みが投げたら 1999。`NONE` なのに一覧が NULL、一覧の id・題が NULL なら 1999 | Clipboard の実装レビュー、C-7、R-9 |
| D-18 | **項目の表 v3 から回された決定**（R-6）: (1) 入口の拒みと完了の失敗は、記録では同じ番号（C ABI の戻り値はログに書く）。(2) `OpenSettings` は VM で流さず、Editor の PlayMode で成功・入口の拒み・完了の失敗をそれぞれ 1 回で確かめる（システム設定を閉じる押し方が無い）。(3) MN-13b（show の繰り返し 30 秒）・MN-13c（update の繰り返し 30 秒）は `2.0.0` で 1102 を流す。(4) MN-4b の「update の失敗で元の予約が残る」は、権限が無いと C ABI は何も呼ばない（`NotificationReceiver.swift` 195〜215 行）ので、偽の表で「呼んだ操作は 1 回、結果は 1002」までを確かめる。(5) 権限が未決のときの show・schedule・update も 1002（`2.0.0` は authorized・provisional だけ通す。**既知の差分**）。(6) content の `id` が空は 1.x と同じ 1301 | 項目の表 v3 の D-1・MN-4b・6 章 |

## 3. 振る舞いの対応（項目の表 v3 と `2.0.0` の見込み）

| 項目 | 1.x（記録） | この設計 | 区分 |
|---|---|---|---|
| MN-1・1b・3・10・11・16・18・19・19b・21・30・31・40・51 | 記録の行 | 同じ | 同じ |
| MN-42（content の badge -1） | 成功 | 成功（「設定しない」）。表示の後のバッジは測っていない | 完了は同じ。既知の差分の候補（R2-4） |
| MN-2・2b | 1003 | 1003（D-7） | 同じ |
| MN-4・4b | 成功して足す | 1002、足さない（D-8） | 既知の差分 |
| MN-12・12b・14 | 1102 | 1102（D-5 (b)、D-9） | 同じ |
| MN-12c | update は 0.5 秒で成功し配信 | 即時で成功し配信（D-5 (a)） | 同じ（時点がわずかに早い） |
| MN-13（繰り返し 30 秒） | 落ちた | 1102 | 既知の差分（`2.0.0` だけ流す） |
| MN-14b | 1301 | 1301（D-4） | 同じ |
| MN-15・15b | 成功、予約に載らない | 1102 | 既知の差分 |
| MN-17・17b・17c | 引数の identifier を使わない | 同じ（D-6） | 同じ |
| MN-20 | `call1` は来ない | 両方来る（D-2） | 既知の差分 |
| MN-32 | 空は 1103、65 文字は成功 | 空は 1103、65 文字は 1103 | 65 文字だけ既知の差分 |
| MN-33 | 空・65 文字とも成功 | 空は成功、65 文字は 1101 | 65 文字だけ既知の差分 |
| MN-34 | 予約のキーも成功 | 予約のキーは 1101 | 既知の差分 |
| MN-35 | 世代 2 の登録で `mncat1` が消える | 消えない（ほかの category は残る） | 既知の差分 |
| MN-36 | 成功（placeholder を無視） | 成功（C# が捨てる。D-5 (a)） | 同じ |
| MN-41 | 1204 | 1204（D-9） | 同じ |
| MN-50 | 0 回 | 1 回（D-14） | 既知の差分 |
| エラーの文言 | 値を含む | 番号ごとの固定（1301 は 1.x と同じ文） | 既知の差分 |
| userInfo の `/` | `\/` の形で届く | 同じ（D-14） | 同じ |
| userInfo の空のキー | 通る | 1101 | 既知の差分 |
| 1.x で作った（印の無い）通知の応答で、前の delegate がそれを扱うとき | C# に届く | 前の delegate に渡り、C# に届かない（native-toolkit の `NotificationDelegateRouter`） | 既知の差分（C-5） |
| 最初の Manager ができる前の応答（起動の応答でないもの） | Manager の Awake が delegate を入れて受け手を渡すまでの応答は C# に届かなかった（見込み） | ライブラリが 32 件まで保ち、最初の登録で届く | 既知の差分（R-10、R2-6） |
| id が空の action | ボタンが出た見込み | その action を落とす | 既知の差分（R2-5） |
| JSON の読みの境界（BOM、64 段を超える入れ子、使わないキーの読めない数、int32 を超える整数） | 読めた | 1301・1101・1102 になりうる | 既知の差分（D-4、珍しい入力） |
| 題・本文の長さが Swift と C# で数え方の違う文字で上限を超え、trigger か権限も誤り | 1101 | 1102 か 1002 が先 | 既知の差分（D-9、珍しい入力） |
| 権限が未決のときの show・schedule・update | 成功 | 1002 | 既知の差分（D-18） |
| category・action の id、userInfo のキーの U+0000 | 全文で通った | 1101・1103 | 既知の差分（D-10） |

## 4. 変えるもの

| もの | 中身 |
|---|---|
| `MacNotificationCApi.cs`（新） | 定数、構造体 3（trigger・action・category。`StructLayoutTests.m` の大きさと位置）、コールバックの型 7、宣言、D-4 の JSON の読み、D-5 の直しと確かめ、D-7 の写しと文言、D-11 の一覧の JSON、D-12 の状態の名前 |
| `MacNotificationNative.cs`（新） | D-1 の差し替えの表と Player の入口 |
| `MacNotificationCalls.cs`（新） | D-2 の表 |
| `Runtime/macOS/Common/MacNextFrameQueue.cs`（新） | D-3 |
| `MacNotificationManager.cs` | 3-S の形から C ABI に。`MacNotificationPendingQueue` は使えないときの経路ごと `MacNextFrameQueue` に替えて消す |
| `MacNotificationActionResult.cs`・`MacNotificationTextInputActionResult.cs` | 変えない（userInfo の読みは 1.x のまま） |
| 試し | EditMode: 構造体と定数、宣言と署名、D-4（1.x の読みの各場合、型の橋渡し、全か無か）、D-5（直しと失敗の全部）、D-7 の全行（表から写さずに）、D-10、D-11（エスケープ、日時、鍵）。Editor の PlayMode: D-2（呼び出しごと、破棄の後も届く、主スレッドの外から呼んで戻る前に完了する場合、複数のスレッドから同時）、D-3（同じフレームに出さない、受け手の中から呼び直しても回り続けない、**待ちの失敗の後に来たネイティブの完了が追い越さない**、主スレッドの外から積んだ失敗）、D-6（update が content の id を渡す）、D-7（要求の拒否が 1003、全行）、D-8・D-18 (4)・(5)（権限が無い・未決で 1002、操作の呼び出しは 1 回）、D-9（content と trigger の両方が誤りなら 1101、権限が無くても誤りの番号が先、長さの境界: UTF-16 で上限ちょうど、上限 +1 の ASCII、旗・ZWJ・CRLF・結合文字で UTF-16 は上限を超えるが Swift では上限以下〈C# は通す〉、id の末尾の改行）、D-10（先頭の NUL、短い前＋NUL＋長い後ろ）、D-15（同時の `Initialize()` で受け手は 1 つ）、D-12（各状態、失敗の状態は捨てる、`HasPermission` の失敗は false）、D-13（固定の受け口、失敗は警告だけ）、D-14（受け手は 1 つ、テキストと action の振り分け、`/` の戻し〈キーと値〉、Manager がいないとき、読みの例外で解放 1 回）、D-15（主スレッドの外の `Initialize`）、D-16、D-17（setter の失敗で操作を呼ばない・ビルダーの解放 1 回・完了 1 回、受け付けた後の後始末の例外、ハンドルの解放の回数）、D-18 (2)（`OpenSettings` の成功・入口の拒み・完了の失敗） |
| VM のハーネス | `NTK_MAC_CABI_2_NOTIFICATION`。項目の表 v4 の `2.0.0` の全文と照らす（MN-13・13b・13c、MN-34 に `/` を含む値〈キーと値〉、userInfo の空のキー、content と trigger の両方が誤りの show を足す） |

## 5. 確かめ

| # | 確かめること | どこで |
|---|---|---|
| V-1 | EditMode と Editor の PlayMode。iOS・Android の Profile でも純粋な関数と宣言のテスト | この Mac |
| V-2 | VM の 15 と 26、Mono と IL2CPP で Notification の全項目（許可の前・後・拒否の `--then`、コールドスタート）、Dialog・Share・Clipboard の全項目も | VM |

## 6. 段 4 に送るもの

update の `identifier` を使うか（D-6）、権限の無いときの 1002（D-8）、起動の応答が届くこと（D-14）、`Initialize` の役目の変化（D-15）、固定の文言、D-5 (b) の既知の差分。
