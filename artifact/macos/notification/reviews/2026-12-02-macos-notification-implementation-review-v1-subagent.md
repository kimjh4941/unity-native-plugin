# macOS Notification の C ABI 2.0.0 への移行 実装レビュー v1（サブエージェント）

| 項目 | 内容 |
|---|---|
| 対象 | `11e6421`（feat(macos): Notification on native-toolkit 2.0.0's C ABI (stage 3)）。`git show 11e6421` |
| 照らしたもの | 設計 v3（D-1〜D-18、3 章、4 章）、`Notification.h`（`mac-native-toolkit-capi-2.0.0.xcframework`）、native-toolkit の `mac/MacLibraryCApi/MacLibraryCApi/Notification/*.swift`（`NotificationMapping`・`NotificationContentBuilder`）、1.x（native-toolkit `8f06a8a1` の `UnityMacNotificationJsonParser.swift`・`UnityMacNotificationManager.swift`・`NotificationDispatchUseCases`・`NotificationScheduleUseCases`・`NotificationCategoryUseCases`、このリポジトリの `033a4fd` の C# Manager）、3-S の Manager（`11e6421~1`）、項目の表 v4 の 8 章、Clipboard の実装レビュー v1 の対応 |
| やり方 | 読みだけ。Unity のビルドとテストは回していない。Player だけのコード（`#if UNITY_STANDALONE_OSX && !UNITY_EDITOR`）は読んで確かめ、組み立ては結果の VM の 3 回（15 Mono・26 Mono・26 IL2CPP）の通過を根拠にした。R-1 の Swift の数え方だけはこの Mac の `swift` で確かめた |

## 0. 確かめて問題が無かったもの（指摘ではない）

- 構造体 3 つ（`Trigger` 56、`Action` 40、`Category` 32）の並びと大きさはヘッダーの `#pragma pack(8)` と一致。宣言 36 とコールバックの型 5 の引数の型（`int32_t value`・`status`、`size_t` は `UIntPtr`、`int64_t` は `long`）も一致。`request_permission` の `options` 0 はヘッダーで「alert, sound, badge」（1.x と同じ）
- D-7 の写し（`ToCode`）は `NotificationMapping.swift` の `error(for:)` の逆として全行正しい。要求の拒否（`NONE` で 0）は 1003
- 1.x の読み（`ParseContent`・`ParseTrigger`・`ParseCategory`）は `UnityMacNotificationJsonParser.swift` と同じ順・同じ文。`show`・`update`・`schedule` は content と trigger を両方読んでから content の失敗を先に出す（1.x の `switch (contentResult, triggerResult)` と同じ）。`IsValidContent` → `CheckTrigger` の順も 1.x の use case と同じ
- `CheckTrigger` はヘッダーの trigger の規則（秒は有限で 0 より大、繰り返さないなら 1 以上、繰り返すなら 60 以上、calendar のビットが 0 でない、各値の範囲、年は範囲なし）と同じなので、C# が通した trigger が入口で `INVALID_PARAMETER`（→ 1101 と誤って写る）になる道は無い
- ビルダーの解放: `Build` の `out handle` は `Post` の局所変数にそのまま繋がるので、`Fill` が例外で抜けても `Post` の `finally` が 1 回だけ解放する。`Build` が失敗したときは `Build` が解放して 0 にし、`Post` は解放しない。成功・入口の拒み・入口の例外のどれでも 1 回
- 表: `Submit` は呼ぶ前に入れ、入口の拒み・例外のときだけ `TryTake`（`lock` の中で 1 回だけ取れる）。主スレッドの外で呼んで戻る前に完了が来ても、完了が先に取り、`Submit` は `code == 0` なので触らない。二重に出す道・出さない道は見つからなかった
- 一覧と応答のハンドル: `CompleteList` は `Take` の失敗・エラー・NULL・読みの例外のどれでも `finally` で 1 回解放。`DeliverInteraction` も読みの例外を含め 1 回解放
- `MacNextFrameQueue`: 主スレッドで積んだものは積んだフレームより後、主スレッドの外で積んだものはポンプが次の回に印を付けて更に後、ネイティブの完了は待ちがあればその後ろ（`DueAtOnce`）。ポンプは先頭から「出せるもの」だけを順に渡し、出せないものの後ろは待たせるので、順は崩れない。ディスパッチャーへの受け渡しが FIFO なので、ポンプとディスパッチャーの `Update` の順に関わらず追い越しは無い
- userInfo の `/`: 2.0.0 は `.withoutEscapingSlashes` で書く（`NotificationMapping.swift` 285 行）ので、`Replace("/", "\\/")` は 1.x の `JSONSerialization` の既定の形と一致する（`\` の後の `/` も 1.x と同じ `\\\/` になる）
- Player の入口: コールバックは静的メソッド＋`MonoPInvokeCallback`＋静的な欄の delegate、`extern` への delegate（`Install`・`FreeList`・`FreeInteraction`）は Clipboard と同じ形で IL2CPP の VM を通っている。静的な欄の初期化（`s_onInteractionPointer` は `s_onInteraction` の後）と静的コンストラクターの順も正しい
- 公開の API（19 のメソッド、3 つのイベント、操作の名前の定数、`MovedFrom`）は 1.x と同じ。イベントを出す操作（8 つ）・出さない操作（JSON の 3 つと `HasPermission`）も 1.x と同じ

## 1. 指摘

| ID | 区分 | 場所 | 何が違うか | 起きる場面 | 直し方の案 |
|---|---|---|---|---|---|
| R-1 | A2 | `Runtime/macOS/Notification/MacNotificationCApi.cs` 445〜461 行（`MayBeWithin`）、設計 v3 D-9 | D-9 の前提「サロゲート・CR・Mn/Mc/Me/Cf・ハングルの字母を含まなければ UTF-16 の長さは Swift の `Character` の数と同じ」が成り立たない。**半角カナの濁点・半濁点 U+FF9E・U+FF9F（Lm、Grapheme_Extend）**、タイ文字・ラオ文字の **SARA AM U+0E33・U+0EB3（Lo、SpacingMark）**、Prepend の Lo（U+0D4E など）は前の文字と 1 つの `Character` になるのに、どの例外にも当たらない。この Mac の `swift` で `"ｶﾞ"×65` と `"กำ"×65` はどちらも `count` 65・`utf16.count` 130 と確かめた。C# は 129 以上を「上限超え」と決めて 1101 を出す | 題に半角カナの濁音を含む 65〜128 文字（UTF-16 で 129 以上）、または本文で同じく 1024 文字以下（UTF-16 で 1025 以上）。1.x は Swift の `count` で通して表示した（`NotificationDispatchUseCases.validateContent`）。2.0.0 のこの実装は 1101 で表示しない | C# で決めるのは「全部が ASCII（CR を除く）」のときだけにし、ほかはライブラリの完了の検査に任せる（ASCII の書記素は CRLF のほか 1 文字 1 つ）。少なくとも U+FF9E・U+FF9F・U+0E33・U+0EB3 と GCB=Prepend を例外に足す。設計の D-9 の文を直し、EditMode に半角カナ・SARA AM の試しを足す |
| R-2 | A2 | `MacNotificationCApi.cs` 571 行（`Fill` の `SetCategory`）、`MacNotificationManager.cs` 495〜501 行（`WarnOnNul`） | content の `categoryIdentifier` の U+0000 を確かめず、警告も出さずに C の文字列として切って渡す。D-10 は「id は C の文字列で切ると別の id になるので断る」とし、値（題・副題・本文など）には警告を出すと決めているが、`categoryIdentifier` はどちらにも入っておらず、黙って別の category になる | `"categoryIdentifier":"mncat\u0000x"`: 1.x は全文の id（登録の無い category）でボタンの無い通知。この実装は `mncat` の category のボタンが付く。`"\u0000mncat"` は空に切れて category なし（`set_category("")` は外す）で成功 | userInfo のキーと同じく `HasNul(CategoryIdentifier)` で `ErrorInvalidParameter`（→ 1101）にし、設計の D-10 と 3 章の既知の差分の行に `categoryIdentifier` を足す。EditMode の `Build` の試しに 1 つ足す |
| R-3 | B | `Tests/PlayMode/MacNotificationManagerCApiPlayModeTests.cs` 38〜61 行（`Fake.Install`）・218〜232 行（`ABuilderRefusal_DoesNotCall_AndFails1101`） | 4 章の D-17（「setter の失敗で操作を呼ばない・ビルダーの解放 1 回・完了 1 回、受け付けた後の後始末の例外、ハンドルの解放の回数」）を Manager の道で確かめる試しが無い。`Fake` は `MacNotificationNative.Builder` を差し替えず、試しのコメント自身が「inert builder accepts everything」と認めている。EditMode の `Build_*` は `Build` だけで、`Post` の `try/finally`（入口の拒み・入口の例外・成功のそれぞれで `Free` 1 回）と「`Free` が投げても表に触らず完了が 1 回」は誰も見ていない | `Post` の `finally` が将来崩れて、入口の拒みで二重解放・成功で解放漏れになっても試しが落ちない | `Fake` に数える偽のビルダー（`FailOn`・`FreeThrows`・`Frees`）を入れ、(1) setter の失敗で `Entered` が 0・`Frees` 1・1101 が 1 回、(2) 入口の拒み・入口の例外・成功で `Frees` 1、(3) 成功の後に `Free` が投げても表の数が 1 のまま完了で 0 になり結果が 1 回、を足す |
| R-4 | B | 同 167〜186 行（`FromAWorkerThread_TheResultComesOnTheMainThread`） | 4 章の D-2 の「主スレッドの外から呼んで戻る前に完了する場合」「複数のスレッドから同時」の試しが無い。今の試しは worker が `Join` で終わってから主スレッドで完了させるので、「表に呼ぶ前に入れる」順を崩しても通る | `Submit` の `s_calls.Add` を `enter` の後に動かす変更が入っても落ちない（その場合、戻る前の完了は「unknown call」で捨てられ、結果が来ない） | (1) 偽の `Enter` が主スレッドに完了を頼み、主スレッドが `CompleteDone` を終えるまで worker を待たせてから `NONE` を返す試し、(2) 複数の worker から同時に呼び、番号が重ならず各受け手が 1 回ずつ呼ばれる試しを足す |
| R-5 | B | 同 209〜216 行（`Update_UsesTheContentsId_AndDeliversUnderASecondAtOnce`） | 4 章の「D-6（update が content の id を渡す）」を確かめていない。偽の `Enter` は操作の名前と `Func<int>` しか受け取らないので、`update_async` に渡る identifier は見えず、試しは「update が 1 回入った」ことしか見ていない。名前の「DeliversUnderASecondAtOnce」（trigger が NULL）も見ていない | `MacNotificationManager.cs` 484 行の `content.Id` を `identifier` に変えても試しが落ちない（VM の MN-17 系だけが拾う） | update に渡す identifier と trigger を純粋な関数（例: `MacNotificationCApi.UpdateIdentifier(content)`）に出して EditMode で見るか、`MacNotificationNative` に update の入口を差し替えられる関数として足して引数を記録する |
| R-6 | B | `MacNotificationManager.cs` 373〜395 行（`RegisterCategory`） | D-10 は「action の題・placeholder の U+0000 は値を出さない警告で、切れたまま渡す」と決めているが、`RegisterCategory` には `WarnOnNul` に当たる警告が無い（`Post` の `WarnOnNul` は content だけ） | action の題が `"OK\u0000x"` のとき、ボタンは `OK` になるが何のログも出ない | `CategorySpec` の action の題・placeholder に U+0000 があれば `Post` と同じ文で `LogWarning` する |
| R-7 | B | 同 PlayMode の 321〜333 行（`OpenSettings_SuccessAndFailure`）・288〜298 行（`PermissionDenied_Is1002`） | D-18 (2) は `OpenSettings` の「成功・入口の拒み・完了の失敗」を 1 回ずつと決めたが、入口の拒み（戻り値の拒み。例: `NOT_SUPPORTED` → 1001）が無い（入口の**例外**は 235〜249 行で見ているが D-17 の別の道）。D-18 (4) は「update で呼んだ操作は 1 回、結果は 1002」（MN-4b の update）だが、試しは schedule だけ | `OpenSettings` の入口の拒みの写しや、update の権限の失敗の写しが崩れても Editor では落ちない | `EntryResult = op => op == OperationOpenSettings ? ErrorNotSupported : ErrorNone` で 1001 が 1 回、`UpdateNotification` に `ErrorPermissionDenied` を完了させて `Entered` 1・1002 を足す |
| R-8 | C | 同 218〜232 行 | 試しの名前 `ABuilderRefusal_DoesNotCall_AndFails1101` は「呼ばない」と言うが、本文は `Entered` に `OperationShow` があること（呼ぶこと）を確かめ、1101 は完了の `INVALID_PARAMETER` の写し | 名前から中身が読めない | R-3 で本当のビルダーの拒みの試しを足し、これは `ACompletionInvalidParameter_Is1101` などに改名する |
| R-9 | C | `MacNotificationManager.cs` 521 行（`Submit` のログ）と 391 行、`MacNotificationCApi.cs` 576・583 行 | C# 側で決めた拒み（category・action の id の U+0000、userInfo のキーの U+0000、int32 を超える badge）も `ErrorInvalidParameter` を返して「rejected by the C ABI: INVALID_PARAMETER」とログに出る | 調べる人が C ABI が断ったと読み違える | `enter` の戻りと C# の拒みを分ける（例: C# の拒みは別の値か例外で返し、ログの文を「refused before the C ABI」にする） |
| R-10 | C | `MacNotificationManager.cs` 510〜537 行（`Submit`。512 行で `Add`）、設計 v3 D-17・4 章 | 設計とコードの文のずれ 2 点。(1) D-17 は「表に入れるのは操作を呼ぶ直前…ビルダーの失敗は表に入れる前なので取り出す物は無い」だが、コードは content を組む前に入れ、ビルダーの失敗でも `TryTake` で取り戻す（結果は同じ）。(2) 4 章は「コールバックの型 7」だが、コードと宣言の試しは 5（launch と settings request は使わない） | 振る舞いの違いは無い。読み手が設計とコードを照らす時に迷う | 結果か段 4 の注に「表には `Submit` の入口で入れ、ビルダーの失敗は取り戻す」「使うコールバックは 5」と書く |
| R-11 | C | `Tests/PlayMode/MacNotificationManagerCApiPlayModeTests.cs` 3 行、`MacNotificationManager.cs` 144〜166 行 | 試しのファイルは `#if UNITY_STANDALONE_OSX \|\| UNITY_EDITOR` だが、`ResetForTests`・`AvailableOverrideForTests`・`PendingCallCountForTests`・`HasListenerForTests` は `#if UNITY_EDITOR` だけにある。PlayMode の asmdef は `includePlatforms: []` なので、macOS の Player で試しを流す（Test Runner の Run on player）と組めない。Share の `MacShareManagerCApiPlayModeTests` は `#if UNITY_EDITOR`。Clipboard の `MacClipboardManagerIntegrationTests` にも同じ形がある | macOS の Player での試しの組み立て（今の運用では使っていない） | `#if UNITY_EDITOR` にする（Clipboard の試しもまとめて） |
| R-12 | C | `Runtime/macOS/Common/MacNextFrameQueue.cs` 67〜77・83〜94・97〜103 行 | ポンプを作り直すのは主スレッドの `EnqueueDecided` だけ。ポンプの GameObject が壊されると、待ちの結果とその後ろに並んだネイティブの完了・イベントは、次に主スレッドで決まった失敗が積まれるまで出ない | 利用者が `DontDestroyOnLoad` の物を全部壊す類の処理をした後（珍しい） | `EnqueueArrived` の「後ろに並べる」枝でも `EnsurePump()` を呼ぶ（主スレッドなので作れる） |
| R-13 | C | `Tests/Runtime/MacNotificationCApiTests.cs` 206〜219 行（`MayBeWithin_LeavesWhatSwiftCountsDifferentlyToTheLibrary`） | 4 章の「旗・ZWJ・CRLF・結合文字」のうち ZWJ の並びの試しが無い（ZWJ の絵文字はサロゲートでも通るが、U+200D 単独の Cf の枝は試されていない） | `Format` の枝を消しても落ちない | `"a‍b"` の並びで UTF-16 129 以上・Swift 128 以下になるものを足す。R-1 の試しと一緒に |

## 2. 数

| 区分 | 数 | ID |
|---|---|---|
| A1 | 0 | — |
| A2 | 2 | R-1、R-2 |
| B | 5 | R-3、R-4、R-5、R-6、R-7 |
| C | 6 | R-8、R-9、R-10、R-11、R-12、R-13 |
