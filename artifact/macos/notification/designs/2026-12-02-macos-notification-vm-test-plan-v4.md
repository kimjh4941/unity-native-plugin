# macOS Notification の VM のテストの項目の表 v4

**v3 からの変更（Notification を C ABI `2.0.0` に移した段 3。[写し方の設計 v3](2026-12-02-macos-notification-cabi-design-v3.md)）:** 1〜5 章の `2.0.0` の列は設計で決まった（10 章の 1 つ目の表）。**全項目の `2.0.0` の `detail` の全文は 10 章**（ハーネスの `MacHarnessSteps.Notification2.cs` の期待と同じ。配信の日時は `$D`）。`2.0.0` で足した項目: MN-13・13b・13c（繰り返し 30 秒）、MN-19c（content と trigger の両方が誤り）、MN-34b（userInfo の `/`）、MN-34c（userInfo の空のキー）。1.x の記録（8 章）はそのまま。

## 基本情報

| 項目 | 内容 |
|---|---|
| 対象 | `MacNotificationManager`（`Runtime/macOS/Notification/MacNotificationManager.cs`）の 19 の公開メソッドと 3 つのイベント（`NotificationOperationCompleted`・`NotificationActionReceived`・`NotificationTextInputActionReceived`） |
| 目的 | macOS の C ABI `2.0.0` への移行（[artifact/topics/macos-c-abi-2](../../../topics/macos-c-abi-2/README.md)）の段 3-R。**1.x のまま 15 と 26 の VM で流して記録**し、段 3 で Notification を移した後に同じ項目を流す |
| 実行 | `scripts/verify_unity_mac.sh --where vm|vm26 --steps … [--then …]`。許可の前・後・拒否は同じ `.app`（`--then`。HM-7）。バナーは VM の中の手伝い役が押す |
| 1.x の出どころ | C#（`Runtime/macOS/Notification/`。公開の API は JSON の文字列、`MacNotificationJsonBuilder` が作る）と、出荷物 `unity-mac-native-toolkit-1.3.0`（native-toolkit `8f06a8a1`）の `UnityMacPlugin/Notification/`（ブリッジ、`UnityMacNotificationJsonParser.swift`）・`MacLibrary/Notification/`（`NotificationDispatchUseCases.swift`・`NotificationScheduleUseCases.swift`・`NotificationCategoryUseCases.swift`・`NotificationRepositoryImpl.swift`） |
| `2.0.0` との差 | native-toolkit 第 2 部の 6.3・11.2・16 章・17.5・17.6、`dist/1.15.0/mac/include/NativeToolkitC/Notification.h`。第 1 部の 1.4・10 章（install と起動のきっかけ）。段 1 の結果（install の形 2、コールドスタート、許可の求めの間の状態） |
| 手本 | iOS の Notification の表 [v4](../../../ios/notification/designs/2026-11-14-ios-notification-ui-test-plan-v4.md) と 1.x の記録 |
| 1.x の既知の不具合との関係 | Notification は静的な delegate（`MacNotificationManager.cs` 148〜196 行）。Dialog の K-1 は無い。呼び出しごとのコールバックは操作ごとの静的な欄（後勝ち） |
| レビュー | v1: [サブエージェント](../reviews/2026-12-02-macos-notification-vm-test-plan-review-v1-subagent.md)（A1 4）、[Codex](../reviews/2026-12-02-macos-notification-vm-test-plan-review-v1-codex.md)（A1 0、A2 4）。v2（差分）: [サブエージェント](../reviews/2026-12-02-macos-notification-vm-test-plan-review-v2-subagent.md)（A1 0）、[Codex](../reviews/2026-12-02-macos-notification-vm-test-plan-review-v2-codex.md)（A1 0）。**v2 で 2 人とも A1 が 0 になり、止めた**（v3 は A2 と中心の B の直しで、レビューしていない） |

**v2 からの変更（レビュー v2。止めた後の直し）:** MN-2 の 1.x の番号を 1003 に直した（macOS の拒否は `granted` 偽と `UNErrorDomain` 1 で、リポジトリは誤りを先に見る。VM の MM-13 と native-toolkit の K-9。R2-1）。MN-17c の 1 つ目の `2.0.0` は完了で断る（R2-2）。1.x で試していない calendar の値（MN-15・15b）は、落ちても他の結果を失わないように、その回の最後に流す（R2-3）。一覧を空にする規則の例外（MN-18・21 は対象を項目の中で作る、火を放った後の削除は 1 秒待つ）を書いた（R2-4）。MN-4b の「元の予約が残る」は拒否の回で用意できないので、許可の後の回で確かめる形にした（R2-5）。MN-1b の手伝い役の待ちを `permission-answer` の引数に足す（R2-6）。MN-35 に対照の行を足した（R2-7）。MN-14 の null を C# の null と書いた（R2-9）。

**v1 からの変更（レビュー v1）:** A1 の 4 つを項目にした: `Update` の `identifier` の扱い（MN-17b・17c。R-11、C-9・10）、show と update の trigger の検査（MN-12b・12c・15b。R-12、C-13）、category の集まりがプロセスごとに置き換わること（MN-35。R-13）、文字入力でない action の placeholder（MN-36。R-14）。1.x の予想を直した: MN-13 は 1.x を落とすので `2.0.0` だけ（R-1、C-1）、MN-19 の空の題は 1301（R-2、C-2）、MN-42 の badge -1 は 1.x で検査されない（R-3、C-5）、MN-16・17 は将来の trigger を渡す（R-4、C-3）、MN-2・4・14・32 の 1.x をコードから書いた（R-5〜8、C-4）。手伝い役の `banner-click` は前面の Player に使えないので `banner-click-live` を足す（R-10）。生の JSON で入れる項目を分けた（MN-33・34。R-24、C-6）。各項目の前に一覧を空にする（R-9）。直さなかった指摘は 9 章。

結果の書き方: Player の項目の `detail` に、受けたものを順に `[<from> success=<0|1> code=<n> json=<要約>]` で並べる（`<from>` は `call`・`event`・`action`・`text`）。一覧の JSON は鍵の集合と、id と題の集合と件数だけ書く（日時の形は 1 回だけ全文で記録する。R-16）。**各項目の前に `CancelAllScheduledNotifications`・`RemoveAllDeliveredNotifications` を呼び、1 秒待ってから一覧を空にしたことを確かめる**（前の項目の残りで件数が狂わないように。消す操作は完了を返さないので待つ。R-9、R2-4）。各項目は、消す・変える対象をその項目の中で作る（MN-12c・18・21 を含む）。

## 0. 移行の差分の一覧（項目にしないもの）

| # | 中身 | 扱い |
|---|---|---|
| D-1 | `2.0.0` は入口で断ると完了を呼ばない。1.x の公開の `Show`・`Schedule`・`Update` は `void` で、結果はコールバックとイベントだけ。C# が入口の拒否を 1 回の失敗の結果に写すと、「入口で断った」と「受け付けた後に失敗した」が記録で同じに見える | 写し方の設計で、ネイティブの戻り値をログに書くなどの見分け方を決める（C-7） |
| D-2 | 権限の事前の確かめ（MP2-13）は `show`・`schedule`・`update` の 3 つと、未決定・拒否の両方に掛かる。1.x はどれも確かめずに `add` へ進む | MN-4 で show を、MN-4b で schedule と update を記録する（C-14） |

## 1. 許可

| ID | Player の呼び出し | 手伝い役 | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|---|
| MN-1 | 許可の前（ホストがリセット）: `GetAuthorizationStatus` → `RequestPermission` → 状態 | `permission-answer allow` | 始め `{"status":"notDetermined"}`、要求の完了 `success=1`、終わり `authorized`（段 2 の実測） | 同じ（`granted` 1） | 15・26 |
| MN-1b | MN-1 で、求めが出ている間に `GetAuthorizationStatus` | `permission-answer allow 3000`（**引数を足す**: 求めが出たのを見てから 3 秒待って押す。R2-6） | 記録する（段 1 の結果の 36〜38 行: 答える前は denied（1）が返った） | 記録して比べる（第 1 部の「求めた後、答えるまでの間は denied が返りうる」。R-18） | 15・26 |
| MN-2 | 同じで Deny | `permission-answer deny` | 終わり `denied`、要求の完了 `success=0 code=1003`（`permissionRequestFailed`。macOS の拒否は `granted` 偽と `UNErrorDomain` 1 が一緒に来て、リポジトリは誤りを先に見る。`NotificationRepositoryImpl.swift` 37〜42 行、VM の MM-13、native-toolkit の K-9。R2-1） | **既知の差分**: 拒否は `NONE` で `granted` 0（SW-26）。C# が失敗か成功のどちらに写すかは写し方の設計で | 15・26 |
| MN-2b | 拒否の後（`--then`）にもう一度 `RequestPermission` | 求めが出ないこと（**命令を足す**: `permission-absent <ms>`） | 画面なしで `success=0` の見込み（番号は 1003 か 1002 かを記録する。R-17、R2-1） | `NONE` で `granted` 0 | 15・26 |
| MN-3 | 許可の後（`--then`）: `HasPermission`、`GetAuthorizationStatus`、もう一度 `RequestPermission` | `permission-absent 3000` | `true`、`authorized`、要求は画面なしで `success=1` | 同じ | 15・26 |
| MN-4 | 拒否の後（MN-2 の続き、`--then`）: `ShowNotification`（即時） | なし | `success=1`（1.x は権限を見ずに `add`。拒否でも `add` は成功する。TM-1 は 26 だけの実測で、15 は記録する。R-7、R2-11） | **既知の差分**: `add` を呼ばずに完了で `PERMISSION_DENIED`（10。MP2-13） | 15・26 |
| MN-4b | 拒否の後: `ScheduleNotification`（id `mn4b`、60 秒）と `UpdateNotification("mn4b", 60 秒)` | なし | どちらも `success=1` の見込み | **既知の差分**: どちらも `PERMISSION_DENIED`。「`update` の失敗で元の予約が残る」は拒否の回では予約を作れないので、`2.0.0` の写し方の設計の単体の試しで確かめる（R2-5） | 15・26 |

## 2. 表示・予約・一覧

| ID | Player の呼び出し | 手伝い役 | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|---|
| MN-10 | 前面の Player が `ShowNotification`（id `mn10`、題 `NTK MN-10`、subtitle `NtkMacTest`、本文 `b`、trigger なし） | バナーを押す（**命令を足す**: `banner-click-live <題> <subtitle> <本文>`。前面で動いている Player に。今の `banner-click` はコールドスタート専用。R-10） | 完了 `success=1`、押すと `NotificationActionReceived`（id `mn10`、action は既定の識別子）1 回 | 同じ（受け手のイベント、`_is_launch` 0、`_action_id` `com.apple.UNNotificationDefaultActionIdentifier`） | 15・26 |
| MN-11 | `ScheduleNotification`（id `mn11`、5 秒）→ `GetScheduledNotifications` → 8 秒後 `GetDeliveredNotifications` → `RemoveDeliveredNotification("mn11")` → `GetDeliveredNotifications` | なし | 予約の一覧に `mn11`、配信済みに `mn11`（日時あり。鍵の集合と日時の形を 1 回全文で記録）、消した後は 0 件 | 同じ（予約の `_date_millis_at` は 0。17.6） | 15・26 |
| MN-12 | `ScheduleNotification` を trigger の秒数 0 で | なし | `success=0 code=1102`（1 秒未満。`NotificationScheduleUseCases.swift` 35〜47 行） | 入口で `INVALID_PARAMETER`、完了なし（D-1） | 15・26 |
| MN-12b | `ShowNotification` を秒数 0.5 で | なし | `success=0 code=1102`（show も 1 秒未満を断る。`NotificationDispatchUseCases.swift` 35〜40 行） | 入口で `INVALID_PARAMETER` | 15・26 |
| MN-12c | 予約済みの id を `UpdateNotification` で秒数 0.5 に | なし | **`success=1`**（update は trigger を検査しない。79〜91 行。R-12） | **既知の差分**: 入口で `INVALID_PARAMETER` | 15・26 |
| MN-13 | `ScheduleNotification` を繰り返しで 30 秒 | なし | **流さない**: 1.x は 1 秒未満だけを見て、繰り返しで 60 秒未満は system の例外でプロセスが終わる（第 2 部 850 行の TM-1。R-1、C-1） | 入口で `INVALID_PARAMETER` | `2.0.0` だけ |
| MN-14 | `ScheduleNotification` を trigger に C# の `null`（文字列の `"null"` ではない。R2-9）で | なし | `success=0 code=1102`（ブリッジは null を `{}` にし、即時として schedule が断る。R-8、C-4） | `schedule` の `IMMEDIATE` は入口で `INVALID_PARAMETER` | 15・26 |
| MN-14b | `ScheduleNotification` を trigger の JSON `""` で | なし | `success=0 code=1301`（JSON の読み取りで失敗） | 写し方の設計で決める（C# が JSON を読んで写す） | 15・26 |
| MN-15 | calendar の trigger で、欄をすべて null（`CalendarTriggerPayload` の既定）で `ScheduleNotification`（**その回の最後に流す**: 1.x で試していない値で、落ちても他の結果を失わない。R2-3） | なし | `success=1` の見込み（Swift は `calendar_fields` 0 を通す）。予約に載るかを記録 | **既知の差分**: `calendar_fields` 0 は入口で `INVALID_PARAMETER`（6.3 の表） | 15・26 |
| MN-15b | calendar の trigger で月 13（MN-15 と同じく最後に。別の回にする） | なし | `success=1` の見込み（値の範囲を見ない。C-13、R-12） | **既知の差分**: 入口で `INVALID_PARAMETER` | 15・26 |
| MN-16 | 予約（id `mn16`、題 `A`、60 秒）→ `UpdateNotification("mn16", 題 `B` の content（id `mn16`）, 60 秒)` → 予約の一覧 | なし | 題が `B` の 1 件（将来の trigger を渡す。R-4、C-3） | 同じ | 15・26 |
| MN-17 | 予約（id `mn17a`、60 秒）→ `UpdateNotification("mn17a", content の id `mn17b`, 60 秒)` → 予約の一覧 | なし | `mn17a` と `mn17b` の 2 件（1.x は `identifier` をログに書くだけで、content の id で足す。`UnityMacNotificationManager.swift` 123〜146 行） | **既知の差分**: `identifier` の通知を置き換え、`mn17a` の 1 件（17.6） | 15・26 |
| MN-17b | `UpdateNotification("", content の id `mn17c`, 60 秒)` | なし | **`success=1`**（`identifier` を使わない。R-11、C-9） | **既知の差分**: 入口で `INVALID_PARAMETER`（`Notification.h` 222〜225 行） | 15・26 |
| MN-17c | `UpdateNotification("a/b", content の id `mn17d`, 60 秒)` と、`UpdateNotification("mn17e", content の id `a/b`, 60 秒)` | なし | 1 つ目は `success=1`、2 つ目は `success=0 code=1101`（1.x は content の id を検査する。C-10） | **既知の差分**: 1 つ目は `a/b` が content の id になり、`MacLibrary` の内容の検査で**完了で** `INVALID_PARAMETER`（入口は NULL と空だけを断る。`NotificationMapping.swift` 150〜156 行。R2-2）。2 つ目は content の id を使わず `mn17e` を足して成功 | 15・26 |
| MN-18 | 項目の中で `mn18` を予約し、`CancelScheduledNotification("mn18")`、`CancelScheduledNotification("")`（消した後 1 秒待って一覧） | なし | 1 つ目で 0 件。空は何もしない見込み（記録） | 空は何も消さずに `NONE`（17.6） | 15・26 |
| MN-19 | content の検査: 題が空 | なし | `success=0 code=1301`（JSON の読み取りで断る。R-2、C-2） | `_create` の入口で `INVALID_PARAMETER` | 15・26 |
| MN-19b | 題 129 文字、id に `/`、本文 1025 文字 | なし | 各 `success=0 code=1101`（`invalidContent`。完了で） | 完了で `INVALID_PARAMETER`（16 章の表） | 15・26 |
| MN-20 | 同じフレームで `ShowNotification` を 2 回（id `mn20a`・`mn20b`）、`call1`・`call2` | なし | 記録する（操作ごとの静的な欄が後勝ちなら `call1` は 0 回の見込み） | 呼び出しごとに 1 回（C# が呼び出しごとにコールバックを持てば） | 15・26 |
| MN-21 | 項目の中で予約 2 件と配信 1 件を作り、`CancelNotification(id)`（1 件）→ 一覧、`CancelAllNotifications` → 一覧、もう一度作って `RemoveAllDeliveredNotifications`・`CancelAllScheduledNotifications` → 一覧（各 1 秒待つ） | なし | どれも 0 件（R-20） | 同じ | 15・26 |

## 3. category と action

MN-33・34 の入力は、`MacNotificationJsonBuilder` を使わずに**生の JSON の文字列**で渡す（ビルダーは空の category を落とし、userInfo の欄を持たない。R-24、C-6）。

| ID | Player の呼び出し | 手伝い役 | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|---|
| MN-30 | `RegisterCategory`（id `mncat`、action `ACT`（前面）と文字入力 `REPLY`）→ `ShowNotification`（category `mncat`） | バナーの Options から `ACT`（**命令を足す**: `banner-action <題> <subtitle> <本文> <action の題>`。native-toolkit の Options の押し方を写す） | `NotificationActionReceived`（action `ACT`）1 回 | 同じ（`_action_id` `ACT`） | 15・26 |
| MN-31 | 同じで `REPLY` に `ntk42` を打って送る（**命令を足す**: `banner-reply <題> <subtitle> <本文> <文>`） | 上 | `NotificationTextInputActionReceived`（文 `ntk42`）1 回 | 同じ（`_user_text`） | 15・26 |
| MN-32 | `RemoveCategory("")`、`RemoveCategory`（65 文字） | なし | 空は `success=0 code=1103`、65 文字は `success=1`（1.x は長さを見ない。R-6） | **既知の差分**: 空は `NONE`（何も消さない）、65 文字は入口で `INVALID_PARAMETER`（17.6、16 章） | 15・26 |
| MN-33 | 生の JSON で content の category を `""` にして `ShowNotification`、また category を 65 文字で | なし | 空は記録する、65 文字は `success=1` の見込み（長さを見ない。C-11） | 空は category を外して表示（17.6）、65 文字は setter で `INVALID_PARAMETER` | 15・26 |
| MN-34 | 生の JSON で userInfo `{"k":"v"}` 付きで表示 → バナーを押す。また予約のキー（`com.jonghyunkim.nativetoolkit`）を入れて表示 | `banner-click-live` | action の UserInfo に `k=v`。予約のキーは記録する（1.x は文字列の辞書をそのまま渡す。C-12） | `k=v` は同じ（`_user_info_json`）。予約のキーはビルダーで `INVALID_PARAMETER` | 15・26 |
| MN-35 | 世代 1 で `RegisterCategory("mncat1")` → 終わる（`--then`、同じ `.app`）→ 世代 2 で、まず**何も登録せずに** `mncat1` の category で表示して Options に `ACT1` があるかを見る（対照。R2-7）→ `RegisterCategory("mncat2")` → もう一度 `mncat1` で表示して見る | `banner-action-absent`（**命令を足す**。Options に `ACT1` が無いことを見る）か `banner-action … ACT1` | 記録する: 1.x はプロセスごとに category の集まりを持ち、`setNotificationCategories` が全体を置き換えるので、世代 2 の登録で `mncat1` が消える見込み（`NotificationCategoryUseCases.swift` 13・38〜40 行、`NotificationRepositoryImpl.swift` 136〜140 行。R-13） | **既知の差分**: ほかの category は残る（`Notification.h` 245〜251 行） | 15・26 |
| MN-36 | `RegisterCategory`（文字入力でない action に placeholder `p`。`MacNotificationJsonBuilder` は `isTextInput` が偽でも placeholder を書く。110〜111 行） | なし | `success=1`（1.x は無視する。R-14） | **既知の差分**: `INVALID_PARAMETER`（`Notification.h` 161〜163 行）。C# が捨てるかを写し方の設計で | 15・26 |

## 4. バッジ

| ID | Player の呼び出し | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|
| MN-40 | `SetBadgeCount(3)`、`SetBadgeCount(0)` | 各 `success=1` | 同じ | 15・26 |
| MN-41 | `SetBadgeCount(-1)` | 記録する（iOS の 1.x は失敗した） | 入口で `INVALID_PARAMETER`（`set_badge_count_async` の負） | 15・26 |
| MN-42 | content の badge `-1` で `ShowNotification` | `success=1` の見込み（1.x は badge を検査せず、`NSNumber(-1)` を system に渡す。R-3、C-5）。表示後のバッジの値は記録しない（読む口が無い） | **既知の差分**: -1 は「設定しない」（17.6）。バッジの違いは観測できないので、写し方の設計の単体の試しで確かめる | 15・26 |

## 5. 起動のきっかけ（コールドスタート）

| ID | 流れ | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|
| MN-50 | 世代 1 が予約して終わる → 手伝い役がバナーを押す → 世代 2 が起きて、`MacNotificationManager.Instance` を作り、`NotificationActionReceived` を 5 秒待つ（段 2 の `cold-arm`・`cold-landed` に足す） | 記録する（1.x は `Main.cpp` で install しないので、起動の応答が C# に届くかは `Initialize` が delegate を入れる時機に依る。届かない見込み） | **既知の差分**: install が `Main.cpp`（形 2）なので、起動の応答が `_is_launch` 1 で届く（段 1 の実測）。受け手のイベントと `get_launch_response_async` の両方にあり、C# への写しで**ちょうど 1 回**（R-19、C-8） | 15・26 |
| MN-51 | 前面で動いている Player のバナーを押す（MN-10） | 起動のきっかけでない | `_is_launch` 0 | 15・26 |

## 6. 確かめないもの

| もの | 理由 |
|---|---|
| `OpenSettings` | VM でシステム設定が開き、閉じる押し方が無い。写し方の設計で、完了の値だけを確かめるかを決める |
| bundle の無いプロセスの `NOT_SUPPORTED` | テスト用の Player は bundle がある |
| main 以外からの install の `WRONG_THREAD` | install は `Main.cpp` から |
| 位置の trigger | macOS に無い |
| show・update の繰り返し 30 秒（MN-13 と同じく 1.x を落とす） | 1.x では流さない。`2.0.0` では MN-13b（show）・MN-13c（update）として MN-13 と一緒に流す（R2-10） |

## 7. 実装の作業

- 手伝い役に `banner-click-live`、`banner-action`、`banner-action-absent`、`banner-reply`、`permission-absent` と、`permission-answer` の待ちの引数を足す（native-toolkit `CApiNotificationCenter.swift` の押し方を写す。SystemUI の R11〜R15 の確かめを通す）
- Player の手順に MN-1〜51 を足す。許可の前・後・拒否は `--then` で同じ `.app`。MN-13 は `2.0.0` だけ
- 1.x の記録は、15 と 26 で 1 回ずつ流した `detail` を 8 章に写す

## 8. 1.x の記録

2026-12-02、1.x（`unity-mac-native-toolkit-1.3.0`、Unity 6000.4.2f1、Mono）。15.8.3（`NA15`・`NB15`）と 26.6.2（`NA26`・`NB26`）で、配信の日時のほかは**全項目が同じ結果**。予想と違ったものは **太字**。

| ID | 15・26 | 予想との照らし |
|---|---|---|
| MN-1b | 始め `notDetermined`、**求めの間は `denied`**、要求の完了 `success=1 code=0`、終わり `authorized` | 段 1 の実測と同じ |
| MN-2 | 始め `notDetermined`、要求の完了 `success=0 code=1003`、終わり `denied` | 予想どおり（v3 で直した 1003） |
| MN-2b | 求めは出ず、`success=0 code=1003` | 記録（番号は 1003） |
| MN-3 | `has=1`、`authorized`、要求は画面なしで `success=1` | 予想どおり |
| MN-4 | 拒否のまま `show success=1` | 予想どおり（権限を見ない。15 も 26 と同じ） |
| MN-4b | 拒否のまま `schedule`・`update` とも `success=1`、予約に `mn4b`（題は更新後） | 予想どおり |
| MN-10 | `show success=1`、押すと `action id=mn10 action=com.apple.UNNotificationDefaultActionIdentifier userInfo=<null>` 1 回 | 予想どおり |
| MN-11 | 予約に `mn11`、配信済みに `mn11`（鍵は `{body,date,identifier,title}`、日時は `"2026-12-01T19:27:10Z"` の形の ISO 8601 の UTC）、消した後は 0 件 | 予想どおり（鍵と日時の形を確定） |
| MN-12 | `schedule success=0 code=1102` | 予想どおり |
| MN-12b | `show success=0 code=1102` | 予想どおり |
| MN-12c | `update` を 0.5 秒で `success=1`、すぐ配信された（予約 0 件、配信済みに題 `NTK MN-12c2`） | 予想どおり（update は trigger を検査しない） |
| MN-14 | C# の null の trigger で `code=1102` | 予想どおり |
| MN-14b | `""` で `code=1301` | 予想どおり |
| MN-15 | 欄なしの calendar で `schedule success=1`、**予約の一覧は 0 件** | 記録（受け付けるが予約に載らない） |
| MN-15b | 月 13 で `schedule success=1`、**予約の一覧は 0 件** | 記録（同じ） |
| MN-16 | 題が `B` の 1 件 | 予想どおり |
| MN-17 | `mn17a`・`mn17b` の 2 件 | 予想どおり（content の id で足す） |
| MN-17b | `identifier` が空でも `update success=1`、`mn17c` が足される | 予想どおり |
| MN-17c | `identifier` が `a/b` で `success=1`（`mn17d` が足される）、content の id が `a/b` で `code=1101` | 予想どおり |
| MN-18 | 取り消しで 0 件。空の取り消しは何もしない（`mn18b` が残る） | 予想どおり |
| MN-19 | 空の題で `code=1301` | 予想どおり |
| MN-19b | 題 129 文字・id に `/`・本文 1025 文字とも `code=1101` | 予想どおり |
| MN-20 | `call1` は来ず、`call2 success=1`（後勝ち） | 予想どおり |
| MN-21 | `CancelNotification(mn21a)` で予約から消える。**`CancelAllNotifications` は予約だけを消し、配信済みの `mn21c` は残る**。`RemoveAllDelivered` と `CancelAllScheduled` で両方 0 件 | `CancelAllNotifications` の範囲は予想していなかった（記録） |
| MN-30 | Options の `ACT` で `action … action=ACT` 1 回 | 予想どおり |
| MN-31 | 返信 `ntk42` で `text … action=Reply text=ntk42` 1 回 | 予想どおり |
| MN-32 | 空は `code=1103`、65 文字は `success=1` | 予想どおり |
| MN-33 | content の category が空でも 65 文字でも `show success=1` | 予想どおり |
| MN-34 | userInfo `{k=v}` が action に届く。予約のキーも `show success=1` | 予想どおり |
| MN-36 | 文字入力でない action の placeholder も `success=1` | 予想どおり |
| MN-40 | `SetBadgeCount(3)`・`(0)` とも `success=1` | 予想どおり |
| MN-41 | `SetBadgeCount(-1)` は `success=0 code=1204`（`setBadgeFailed`） | 記録（iOS の 1.x と同じく失敗） |
| MN-42 | content の badge `-1` で `show success=1` | 予想どおり |
| MN-50 | 世代 2（`source=file`）で `NotificationActionReceived` は **0 回** | 予想どおり（1.x はコールドスタートのクリックを C# に渡さない） |
| MN-35 | 世代 2 で何も登録しなければ、世代 1 の `mncat1` の `ACT1` が**ある**（system の category は次のプロセスにも残る）。世代 2 が `mncat2` を登録した後は、`mncat1` の通知に **Options が無い**（`mncat1` が消えた） | 予想どおり（1.x はプロセスごとに category の集まりを持ち、全体を置き換える。R-13）。最初の回は 2 つ目のバナーで手伝い役が時間切れになり、1 つ目の通知を消してから流し直した（`N35-vm`・`N35-vm26`） |

## 9. レビュー v1 で直さなかったもの

| 指摘 | 区分 | 理由 | どこで扱うか |
|---|---|---|---|
| R-15（生の JSON で 1.x のパーサーの振る舞いを広く記録する） | B | MN-14b・19・33・34 で要る分は生の JSON にした。パーサーの全体は JSON を写す C# の設計で、iOS の `IosNotificationRequests` と同じ規則を決めるときに | Notification の写し方の設計 |
| R-21（Dialog の表の MD-9b の `2.0.0` の側） | B | MD-9b は Notification を移す段で流すと Dialog の表に書いた。この表の項目ではなく、Notification の段の作業として流す | Notification の段（段 3） |
| R-25〜28（C） | C | 記録の時に直す | 8 章 |
| R-29（回の分け方） | B | 回の分け方は実装の作業で決める: 許可の前（MN-1・1b・10〜34・40〜42・50・51）→ `--then` 許可の後（MN-3・35 の世代 2）→ 別の回で拒否（MN-2・2b・4・4b）→ 最後に MN-15・15b を 1 つずつ | 実装 |
| R2-8 の残り（未決定の状態での show、R-19 の b・c、R-22、R-23、C-9 の残り） | B | どれも `2.0.0` の写し方の設計で決める単体の試しか、記録の時に足す | 写し方の設計、8 章 |

## 10. `2.0.0` の期待（全文）と記録

### 10.1 設計 v3 で決まったこと

| 項目 | 決定 | 設計 |
|---|---|---|
| MN-2・2b | 要求の拒否（`NONE` で 0）は 1003 | D-7 |
| MN-4・4b | 権限が無ければ 1002、何も足さない（**既知の差分**） | D-8 |
| MN-12c | update の 1 秒未満は即時で配信（1.x と同じ結果） | D-5 (a) |
| MN-13・13b・13c | 繰り返しの 60 秒未満は 1102（1.x は落ちた） | D-5 (b) |
| MN-14b | 1301（C# が 1.x の JSON の読みを写す） | D-4 |
| MN-15・15b | 1102（**既知の差分**: 1.x は成功して予約に載らない） | D-5 (b) |
| MN-17・17b・17c | update は content の id を使う（1.x と同じ） | D-6 |
| MN-19c | content を trigger より先に確かめて 1101（1.x の順） | D-9 |
| MN-20 | 両方に結果（**既知の差分**） | D-2 |
| MN-32 | 空は 1103（1.x と同じ）、65 文字は 1103（**既知の差分**） | D-9、D-5 (b) |
| MN-33 | 65 文字の category は 1101（**既知の差分**） | D-5 (b) |
| MN-34・34b・34c | 予約のキーと空のキーは 1101（**既知の差分**）、`/` は `\/` で届く（1.x と同じ） | D-5 (b)、D-14 |
| MN-35 | ほかの category は残る（**既知の差分**） | 3 章 |
| MN-36 | placeholder は C# が捨てて成功（1.x と同じ結果） | D-5 (a) |
| MN-41 | 1204（1.x と同じ） | D-9 |
| MN-50 | 起動の応答が 1 回届く（**既知の差分**） | D-14 |
| MN-1b | 求めの間の状態は記録して比べる | 3 章 |

### 10.2 流し方

1.x の記録と同じ組み合わせ（`--then` は同じ `.app`）。`NA`: `--steps "<MNA>,1:mn-13,1:mn-13b,1:mn-13c,1:mn-19c,1:mn-34b,1:mn-34c" --then "1:mn-3,1:mn-35-check" --then "1:mn-15" --then "1:mn-15b"`（`<MNA>` は 1.x の記録の回と同じ並び）。`NB`: `--steps "1:mn-2,1:mn-4,1:mn-4b" --then "1:mn-2b"`。15 と 26、Mono と IL2CPP。Dialog・Share・Clipboard は既定の手順で別の回に流す。

### 10.3 期待の全文

`MacHarnessSteps.Notification2.cs` の `s_notificationExpected` が正本（項目: mn-1b、mn-2、mn-2b、mn-3、mn-4、mn-4b、mn-10、mn-11、mn-12、mn-12b、mn-12c、mn-13、mn-13b、mn-13c、mn-14、mn-14b、mn-15、mn-15b、mn-16、mn-17、mn-17b、mn-17c、mn-18、mn-19、mn-19b、mn-19c、mn-20、mn-21、mn-30、mn-31、mn-32、mn-33、mn-34、mn-34b、mn-34c、mn-35-register、mn-35-check、mn-36、mn-40、mn-41、mn-42、mn-50）。

### 10.4 記録

2026-12-02、`2.0.0`（`dist/1.15.0/mac` `a9e44211`、Unity 6000.4.2f1）。15 の Mono、26 の Mono、26 の IL2CPP で、`NA`（4 回の pass）と `NB`（2 回の pass）とも、**全項目が 10.3 の期待と一致**した。26 の IL2CPP の `NA` の 1 回目は MN-30 だけ、手伝い役の `banner-action` がバナーの Options を時間内に見つけられず失敗した（Player の側は category・show とも成功）。許可を得る MN-1b から MN-30・31 を流し直して通った（1.x の記録の MN-35 の時と同じく、手伝い役の時機）。

| 項目 | 値 | 照らし |
|---|---|---|
| MN-1b | 求めの間の状態は `denied`（3 回とも） | 1.x と同じ |
| MN-4・4b | 1002、予約は 0 件 | 設計どおりの既知の差分 |
| MN-20 | `call1`・`call2` とも成功 | 設計どおりの既知の差分 |
| MN-34b | `userInfo={k=a\/b,p\/q=v}` | 1.x の形（D-14） |
| MN-35 | 世代 2 の登録の後も `ACT1` がある | 設計どおりの既知の差分 |
| MN-50 | 起動のクリックが 1 回届く（`ntk-harness-cold`） | 設計どおりの既知の差分 |
