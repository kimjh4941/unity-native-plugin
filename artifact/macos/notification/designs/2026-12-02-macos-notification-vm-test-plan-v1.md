# macOS Notification の VM のテストの項目の表 v1

## 基本情報

| 項目 | 内容 |
|---|---|
| 対象 | `MacNotificationManager`（`Runtime/macOS/Notification/MacNotificationManager.cs`）の 19 の公開メソッドと 3 つのイベント（`NotificationOperationCompleted`・`NotificationActionReceived`・`NotificationTextInputActionReceived`） |
| 目的 | macOS の C ABI `2.0.0` への移行（[artifact/topics/macos-c-abi-2](../../../topics/macos-c-abi-2/README.md)）の段 3-R。**1.x のまま 15 と 26 の VM で流して記録**し、段 3 で Notification を移した後に同じ項目を流す |
| 実行 | `scripts/verify_unity_mac.sh --where vm|vm26 --steps …`。許可の前と後は同じ `.app`（`--then`。HM-7）。バナーは VM の中の手伝い役が押す（`banner-click`。段 2 の V-4 で動いた） |
| 1.x の出どころ | C#（`Runtime/macOS/Notification/`、公開の API は JSON の文字列）と、出荷物 `unity-mac-native-toolkit-1.3.0`（native-toolkit `8f06a8a1`）の `UnityMacPlugin/Notification/`・`MacLibrary/Notification/` |
| `2.0.0` との差 | native-toolkit 第 2 部の 6.3（型、trigger の検査の表、install、識別子、値、権限の事前の確かめ）・11.2（エラー）・16 章・17.5・17.6（2026-12-01 の揃え: trigger の種類の値、`UNSUPPORTED` 6、`_date_millis_at` の 0、`set_badge(-1)`、`remove_category("")`、`set_category("")`、`update_async` の `identifier`）。第 1 部の 1.4・10 章（install と起動のきっかけ）。段 1 の結果（install の形 2、コールドスタート） |
| 手本 | iOS の Notification の表 [v4](../../../ios/notification/designs/2026-11-14-ios-notification-ui-test-plan-v4.md) と 1.x の記録（`SetBadgeCount(-1)` は 1.x でも失敗、ほか） |
| 1.x の既知の不具合との関係 | Notification は静的な delegate（`s_persistentActionDelegate` ほか。`MacNotificationManager.cs` 149〜178 行）。Dialog の K-1 は無い。呼び出しごとのコールバックは操作ごとの静的な欄（後勝ち。Share と同じ形）の見込み |

結果の書き方: Player の項目の `detail` に、受けたものを順に `[<from> success=<0|1> code=<n> json=<要約>]` で並べる（`<from>` は `call`・`event`・`action`）。一覧の JSON は id と題の集合と件数だけ書く（VM の通知センター。私物ではないが、手伝い役は通知センターの文言を書かない決まり）。

## 1. 許可

段 2 の `permission-before-allow`・`permission-before-deny`・`permission-after`（同じ `.app` で `--then`）を土台にする。

| ID | Player の呼び出し | 手伝い役 | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|---|
| MN-1 | 許可の前（ホストがリセット）: `GetAuthorizationStatus` → `RequestPermission` → 状態 | `permission-answer allow` | 始め `{"status":"notDetermined"}`、要求の完了 `success=1`、終わり `authorized`（段 2 の実測） | 同じ（`granted` 1） | 15・26 |
| MN-2 | 同じで Deny | `permission-answer deny` | 終わり `denied`。要求の完了は記録する（1.x は拒否を失敗にするか成功にするか） | **既知の差分の候補**: 拒否は `NONE` で `granted` 0（SW-26）。C# がどちらに写すかは写し方の設計で | 15・26 |
| MN-3 | 許可の後: `HasPermission`、`GetAuthorizationStatus`、もう一度 `RequestPermission` | なし（求めが出ないこと: `alert-absent` 相当の通知の求めの不在） | `true`、`authorized`、要求は画面なしで `success=1` | 同じ | 15・26 |
| MN-4 | 拒否の後（MN-2 の続き、`--then`）: `ShowNotification`（即時） | なし | 記録する（1.x は `add` に進み、system が断るか通る） | **既知の差分の候補**: 権限の事前の確かめで、`add` を呼ばずに完了で `PERMISSION_DENIED`（10。MP2-13） | 15・26 |

## 2. 表示・予約・一覧

| ID | Player の呼び出し | 手伝い役 | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|---|
| MN-10 | `ShowNotification`（id `mn10`、題 `NTK MN-10`、subtitle `NtkMacTest`、本文 `b`、trigger なし） | バナーを押す（`banner-click`、Player は前面） | 完了 `success=1`、押すと `NotificationActionReceived`（id `mn10`、action は既定の識別子）1 回 | 同じ（受け手のイベント、`_is_launch` 0、`_action_id` `com.apple.UNNotificationDefaultActionIdentifier`） | 15・26 |
| MN-11 | `ScheduleNotification`（id `mn11`、5 秒）→ `GetScheduledNotifications` → 8 秒後 `GetDeliveredNotifications` → `RemoveDeliveredNotification("mn11")` → `GetDeliveredNotifications` | なし | 予約の一覧に `mn11`、配信済みに `mn11`（日時あり）、消した後は 0 件 | 同じ（予約の `_date_millis_at` は 0。17.6） | 15・26 |
| MN-12 | `ScheduleNotification` を trigger の秒数 0 で | なし | `success=0`、`invalidTrigger`（1102）の見込み | 入口で `INVALID_PARAMETER`、完了なし（6.3 の表）。C# が失敗の結果を作るかは写し方の設計で | 15・26 |
| MN-13 | 繰り返しで 30 秒 | なし | `success=0 code=1102` の見込み（`isValid` が偽） | 入口で `INVALID_PARAMETER` | 15・26 |
| MN-14 | `ScheduleNotification` を trigger の JSON なし（即時）で | なし | 記録する（1.x の C# は `triggerJson` 必須の形。空文字の扱いを記録） | `schedule` の `IMMEDIATE` は入口で `INVALID_PARAMETER` | 15・26 |
| MN-15 | calendar の trigger で、欄をすべて null（`CalendarTriggerPayload` の既定）で `ScheduleNotification` | なし | 記録する（Swift は `calendar_fields` 0 を通す。予約に載る見込み） | **既知の差分**: `calendar_fields` 0 は C の入口で `INVALID_PARAMETER`（6.3 の表） | 15・26 |
| MN-16 | 予約（id `mn16`、題 `A`）→ `UpdateNotification("mn16", 題 `B` の content（id `mn16`））→ 予約の一覧 | なし | 題が `B` の 1 件 | 同じ | 15・26 |
| MN-17 | 予約（id `mn17a`）→ `UpdateNotification("mn17a", content の id `mn17b`)` → 予約の一覧 | なし | 記録する（1.x の `MacLibrary` は content の id で足すので、`mn17a` と `mn17b` の 2 件の見込み） | **既知の差分**: `identifier` の通知を置き換え、`mn17a` の 1 件（17.6） | 15・26 |
| MN-18 | `CancelScheduledNotification("mn16")`、`CancelScheduledNotification("")` | なし | 1 つ目で 0 件。空は記録する | 空は何も消さずに `NONE`（17.6） | 15・26 |
| MN-19 | content の検査: 題が空、題 129 文字、id に `/`、本文 1025 文字 | なし | 各 `success=0 code=1101` の見込み（`invalidContent`。完了で） | 題の空は `_create` の入口、ほかは完了で `INVALID_PARAMETER`（16 章の表）。C# の写し方で 1 回の失敗にする | 15・26 |
| MN-20 | 同じフレームで `ShowNotification` を 2 回（id `mn20a`・`mn20b`）、`call1`・`call2` | なし | 記録する（操作ごとの静的な欄が後勝ちなら `call1` は 0 回の見込み） | 呼び出しごとに 1 回（C# が呼び出しごとにコールバックを持てば） | 15・26 |
| MN-21 | `RemoveAllDeliveredNotifications`、`CancelAllScheduledNotifications` の後の一覧 | なし | どちらも 0 件 | 同じ | 15・26 |

## 3. category と action

| ID | Player の呼び出し | 手伝い役 | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|---|
| MN-30 | `RegisterCategory`（id `mncat`、action `ACT`（前面）と文字入力 `REPLY`）→ `ShowNotification`（category `mncat`） | バナーの Options から `ACT` を押す（**命令を足す**: `banner-action <題> <action の題>`。native-toolkit の `CApiNotificationCenter` の Options の押し方を写す） | `NotificationActionReceived`（action `ACT`）1 回 | 同じ（`_action_id` `ACT`） | 15・26 |
| MN-31 | 同じで `REPLY` に `ntk42` を打って送る（**命令を足す**: `banner-reply <題> <文>`） | 上 | `NotificationTextInputActionReceived`（文 `ntk42`）1 回 | 同じ（`_user_text`） | 15・26 |
| MN-32 | `RemoveCategory("")`、`RemoveCategory`（65 文字） | なし | 記録する | `""` は `NONE`（何も消さない）、65 文字は入口で `INVALID_PARAMETER`（17.6、16 章） | 15・26 |
| MN-33 | content の category を `""` で `ShowNotification` | なし | 記録する（1.x の JSON で空の category を渡す） | category を外して表示（`NULL` と同じ。17.6） | 15・26 |
| MN-34 | userInfo（`{"k":"v"}`）付きで表示 → バナーを押す | `banner-click` | action の UserInfo に `k=v` | 同じ（`_user_info_json` は文字列の値だけ） | 15・26 |

## 4. バッジ

| ID | Player の呼び出し | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|
| MN-40 | `SetBadgeCount(3)`、`SetBadgeCount(0)` | 各 `success=1` | 同じ | 15・26 |
| MN-41 | `SetBadgeCount(-1)` | 記録する（iOS の 1.x は失敗した） | 入口で `INVALID_PARAMETER`（`set_badge_count_async` の負） | 15・26 |
| MN-42 | content の badge `-1` で `ShowNotification` | 記録する（1.x の検査で失敗の見込み） | **既知の差分**: -1 は「設定しない」で表示する（17.6） | 15・26 |

## 5. 起動のきっかけ（コールドスタート）

| ID | 流れ | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|
| MN-50 | 世代 1 が予約して終わる → 手伝い役がバナーを押す → 世代 2 が起きて、`MacNotificationManager.Instance` を作り、`NotificationActionReceived` を 5 秒待つ（段 2 の `cold-arm`・`cold-landed` に足す） | 記録する（1.x は `Main.cpp` で install しないので、起動のきっかけの応答が C# に届くかは、`Initialize` が delegate を入れる時機に依る。届かない見込み） | **既知の差分**: install が `Main.cpp`（形 2）なので、起動の応答が `_is_launch` 1 で届く（段 1 の実測: is_launch=1）。C# のどのイベントに写すかは写し方の設計で | 15・26 |
| MN-51 | 前面で動いている Player にバナーを押す（MN-10） | 起動のきっかけでない | `_is_launch` 0 | 15・26 |

## 6. 確かめないもの

| もの | 理由 |
|---|---|
| `OpenSettings` | VM でシステム設定が開き、閉じる押し方が無い（iOS の `settings-close` の macOS 版は作っていない）。写し方の設計で、完了の値だけを Player で確かめるかを決める |
| bundle の無いプロセスの `NOT_SUPPORTED` | テスト用の Player は bundle がある。Editor の確かめで扱う |
| main 以外からの install の `WRONG_THREAD` | install は `Main.cpp` からで、C# からは呼ばない（段 1） |
| 位置の trigger | macOS に無い |

## 7. 実装の作業

- 手伝い役に `banner-action <題> <action の題>`、`banner-reply <題> <文>` を足す（native-toolkit `CApiNotificationCenter.swift` の Options と返信の押し方を写す。SystemUI の R11〜R15 の確かめを通す）
- Player の手順に MN-1〜51 を足す。許可の前・後・拒否は `--then` で同じ `.app` を使う
- 1.x の記録は、15 と 26 で 1 回ずつ流した `detail` を 8 章に写す

## 8. 1.x の記録

（段 3-R の VM の回で埋める）
