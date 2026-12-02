# macOS Notification の C ABI `2.0.0` への移行の結果 v1

## 基本情報

| 項目 | 内容 |
|---|---|
| 設計 | [写し方の設計 v3](../designs/2026-12-02-macos-notification-cabi-design-v3.md)（レビュー 2 回で止めた。[対応](../reviews/2026-12-02-macos-notification-cabi-design-review-response.md)） |
| 項目の表 | [v4](../designs/2026-12-02-macos-notification-vm-test-plan-v4.md)（10 章が `2.0.0` の期待と記録） |
| native-toolkit | `dist/1.15.0/mac` `a9e44211` |
| 環境 | Unity 6000.4.2f1、Xcode 26.6、VM の macOS 15 と 26 |

## 1. 作ったもの

| もの | 中身 |
|---|---|
| `Runtime/macOS/Notification/MacNotificationCApi.cs`（新） | 定数、構造体 3、コールバックの型 5、宣言 36、D-4（1.x の JSON の読みと型の橋渡し）、D-5・D-9（content の確かめを trigger より先に、update の 1 秒未満は即時、ビルダーの順と直し）、D-7（番号と固定の文）、D-10（U+0000）、D-11（1.x の一覧の JSON）、D-12、D-14（`/` を `\/` に戻す） |
| `MacNotificationNative.cs`（新） | 差し替えの表（入口、install、受け手、ビルダー、一覧と応答の読みと解放）と Player の入口 5 |
| `MacNotificationCalls.cs`（新） | 呼び出しごとの受け手の表（lock、破棄で空にしない） |
| `Runtime/macOS/Common/MacNextFrameQueue.cs`・`MacNextFramePump.cs`（新） | D-3（呼び出しの中で決まった結果を後のフレームに。待ちがある間はネイティブの結果も後ろに。どのスレッドからでも） |
| `MacNotificationManager.cs` | 3-S の「使えない」から C ABI に。公開の API・イベント・番号は 1.x のまま。`Initialize()` は install と受け手（Awake は受け手だけ） |
| 消したもの | `MacNotificationPendingQueue`（3-S の使えないときの列。`MacNextFrameQueue` に替えた）とその試し |
| ハーネス | `MacHarnessSteps.Notification2.cs`（`NTK_MAC_CABI_2_NOTIFICATION`、全項目の期待。MN-13・13b・13c・19c・34b・34c を足した）。既定の手順から `notification-unavailable` を外した |

## 2. 確かめの結果

| # | 結果 | 中身 |
|---|---|---|
| V-1 | 通った | EditMode（macOS・iOS・Android の Profile で 1900/1901。残る 1 つは Windows の試しの飛ばし）: `MacNotificationCApiTests`（構造体、`Notification.h` の定数、D-7 の全行、1.x の JSON の読みの各場合、content と trigger の確かめ、ビルダーの止まり方と解放、category、一覧の JSON と日時、`/` の戻し）、`MacCApiDeclarationTests`（91 の宣言と署名、20 のコールバックの型）。Editor の PlayMode 429/429: `MacNotificationManagerCApiPlayModeTests`（20。呼び出しごとの結果、追い越さない順、受け手の中からの呼び直し、破棄の後の受け手、主スレッドの外、1.x の確かめの順、update の id、入口の拒みと例外、`RemoveCategory` の NUL、権限の 1003・1002、状態と `HasPermission`、`OpenSettings`、一覧と解放、取り消し、応答の振り分けと `/`、Manager の無いとき、受け手は 1 つ・`Initialize` は主スレッドだけ、使えないとき） |
| V-2 | 通った | VM のハーネスで Notification の全項目を期待の全文と照らした。15 の Mono、26 の Mono、26 の IL2CPP（許可の前・後・拒否の `--then`、コールドスタート）。26 の IL2CPP の 1 回目の MN-30 は手伝い役の時機で失敗し、流し直して通った |

Dialog・Share・Clipboard の全項目は、dist `a9e44211` で 15 の Mono・26 の IL2CPP で通っている（Notification の変更はそれらの経路に触れない）。

## 3. 1.x からの変化（VM で確かめたもの）

設計 v3 の 3 章の既知の差分のうち、MN-4・4b（1002）、MN-13・13b・13c（1102）、MN-15・15b（1102）、MN-20（両方に結果）、MN-32 の 65 文字（1103）、MN-33 の 65 文字（1101）、MN-34 の予約のキー・MN-34c の空のキー（1101）、MN-35（ほかの category が残る）、MN-50（起動の応答が届く）。ほかは 1.x の記録と同じ全文。

## 4. 確かめなかったこと・後へ送るもの

- `OpenSettings` の実際の画面（Editor の PlayMode で完了の値だけ）、印の無い古い通知と前の delegate（設計 v3 の 3 章）、15 の IL2CPP（Notification の経路は backend に依らず、26 の IL2CPP と 15 の Mono で両方を見た）
- 移行の注（段 4）: 設計 v3 の 6 章
