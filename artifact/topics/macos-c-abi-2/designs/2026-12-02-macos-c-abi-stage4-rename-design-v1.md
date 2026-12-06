# macOS の接頭辞の無い 9 型の改名の設計 v1（段 4 の項目 2）

## 基本情報

| 項目 | 内容 |
|---|---|
| 親 | [段 4 の計画 v1](2026-12-02-macos-c-abi-stage4-plan-v1.md) の項目 2。[2c の計画 v2](2026-12-01-macos-c-abi-2c-plan-design-v2.md) の F-14・MU-8 |
| 規則 | `agent-rules/coding-rules/common.md` の「既知の逸脱: Runtime 9 件」（iOS と macOS の 9 件は、その OS の C ABI 移行で直す。利用者の判断、2026-10-13） |
| 前例 | Android の段 4（`artifact/topics/android-c-abi-2/designs/2026-10-13-android-c-abi-stage4-design-v8.md`。37 型を `Android` 付きに改名し `[MovedFrom(false, sourceNamespace: …, sourceClassName: "<旧名>")]`）、iOS の段 4 の項目 3（5 型の iOS 用の新しい型） |

## 1. 事実

| # | 型（今の名前空間） | 使っているもの | 段 3 の後の役目 |
|---|---|---|---|
| F-1 | `DialogButtonsWrapper`（`Runtime.Dialog`、`Runtime/Dialog/DialogTypes.cs`） | 定義だけ | 1.x の JSON の包み。段 3 で JSON は無くなり、どこからも使われない |
| F-2 | `DialogButton`・`DialogOptions`（同） | `MacDialogManager` の公開 API、`MacDialogCApi`、サンプル、ハーネス、`Assets/Scripts` のテスト | 公開 API の引数 |
| F-3 | `IconConfiguration`（`Runtime.Common`、`Runtime/Common/IconConfiguration.cs`） | `MacDialogManager`・`MacDialogCApi`、サンプル、ハーネス | Dialog の公開 API の引数（macOS だけ） |
| F-4 | `NotificationContentPayload`・`TimeIntervalTriggerPayload`・`CalendarTriggerPayload`（`Runtime.Notification`、`Runtime/Notification/NotificationPayloads.cs`） | `MacNotificationJsonBuilder`、サンプル、ハーネス、`MacNotificationTests` | `MacNotificationJsonBuilder` の入力（公開） |
| F-5 | `NotificationAttachmentPayload`・`LocationTriggerPayload`（同） | 定義だけ（`MacNotificationJsonBuilder` に作る口が無い） | macOS の 2.0.0 は添付と位置の trigger を持たない（`Notification.h`）。iOS は段 4 で自分の型に替えた |

## 2. 決めること

| # | 決定 | 理由 |
|---|---|---|
| D-1 | F-2・F-3・F-4 の 6 型を `Mac` を付けた名前にし、macOS の名前空間と置き場所へ移す: `MacDialogButton`・`MacDialogOptions`・`MacIconConfiguration` は `Runtime.macOS.Dialog`（`Runtime/macOS/Dialog/MacDialogTypes.cs`・`MacIconConfiguration.cs`）、`MacNotificationContentPayload`・`MacTimeIntervalTriggerPayload`・`MacCalendarTriggerPayload` は `Runtime.macOS.Notification`（今の `MacNotificationPayloads.cs` に足す） | 規則の「`<Os>` 接頭辞と `Runtime/<Os>/<Feature>/`」 |
| D-2 | 各型に `[MovedFrom(false, sourceNamespace: "<旧い名前空間>", sourceClassName: "<旧名>")]` を付ける（Android の前例と同じく自動の書き換えはしない） | Unity の API の更新の手がかりを残す |
| D-3 | F-1・F-5 の 3 型は**消す**（`DialogButtonsWrapper`・`NotificationAttachmentPayload`・`LocationTriggerPayload`）。改名しても macOS で使える口が無い | 使えない型を新しい名前で出し続けない。移行ガイドに書く |
| D-4 | 欄の名前は変えない（`JsonUtility` と `MacNotificationJsonBuilder` の鍵、利用者のシリアライズされた値が欄の名前に依る） | 1.x の JSON と保存された値を保つ |
| D-5 | 空になる `Runtime/Dialog/DialogTypes.cs`・`Runtime/Common/IconConfiguration.cs`・`Runtime/Notification/NotificationPayloads.cs` は消す（`.meta` も）。`Runtime/Notification/` などの空のフォルダーも消す | 古い置き場所を残さない |
| D-6 | 規則の「既知の逸脱: Runtime 9 件」の表を消し、移したことを書く | 規則と実物を合わせる |
| D-7 | EditMode の試しを足す: macOS の公開の型（`Runtime.macOS.*` の public な型）がすべて `Mac` で始まること、6 型の `MovedFrom` の旧い名前空間と旧名、消した 3 型が無いこと | 改名の取りこぼしと戻りを捕まえる |

## 3. 変えるもの

`Runtime/macOS/Dialog/`（`MacDialogManager`・`MacDialogCApi` の型の名前）、`Runtime/macOS/Notification/MacNotificationJsonBuilder.cs`・`MacNotificationPayloads.cs`、`Runtime/UI/macOS/Dialog`・`Notification` のサンプル、`Assets/NativeToolkitMacHarness`、`Assets/Scripts/Runtime/UI/macOS/Dialog/MacDialogManagerTest.cs`、`Tests/Runtime`（`MacDialogCApiTests`・`MacNotificationTests`）、`common.md`。

## 4. 確かめ

| # | 確かめること | どこで |
|---|---|---|
| V-1 | EditMode と PlayMode（macOS・iOS・Android・Windows の Profile でコンパイル） | この Mac |
| V-2 | VM の 15 の Mono で Dialog の全項目と Notification の `NA`（サンプルとハーネスが新しい名前で動く） | VM |

## 5. 段 4 の移行ガイドに送るもの

6 型の新しい名前と名前空間、3 型を消したこと（`MovedFrom` は付けるが自動の書き換えはしない）。
