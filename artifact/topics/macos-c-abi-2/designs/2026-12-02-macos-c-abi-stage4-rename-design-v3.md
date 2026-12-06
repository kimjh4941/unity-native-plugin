# macOS の接頭辞の無い 9 型の改名の設計 v3（段 4 の項目 2）

## 0. v2 からの変更（レビュー v2。ここで止めた）

[サブエージェント](../reviews/2026-12-02-macos-c-abi-stage4-rename-design-review-v2-subagent.md)（A1 0、A2 0、B 4、C 4）、[Codex](../reviews/2026-12-02-macos-c-abi-stage4-rename-design-review-v2-codex.md)（A1 0、A2 0、B 2、C 2）。**2 人とも A1 が 0 になり、止めた**。D-8 の internal の目印は、2 人とも別のアセンブリからの `using` が組めることを Unity の Roslyn で確かめた。

- B: D-10 の試しは `[Serializable]` の 5 型（`MacIconConfiguration` と Notification の 4 型）の、null 許容の値型でない欄に絞る。旧い形の YAML は改名の前のコードの Editor で作り、試しの中の文字列に入れる（資産を配らない。読み込むたびに一時の場所に書く）（R2-1・R2-2、C2-1）。D-7 の旧名の検査は `Runtime/macOS` も含め、D-11 で残す文言の文字列と、`Documentation~`・試し自身だけを除く（R2-3、C2-2）。D-8 の目印の名前と置き場所と、規則の例外（R2-4）
- C: D-9 の数（4 型。C2-3）、V-1b の `--where vm`（R2-5、C2-4）、3 章（R2-6）、F-7 の `#if`（R2-8）。v1 の R-10〜R-12 の残り（R2-7）は実装で合わせる

## 0.1 v1 からの変更（レビュー v1）

[サブエージェント](../reviews/2026-12-02-macos-c-abi-stage4-rename-design-review-v1-subagent.md)（A1 2、A2 1、B 6、C 4）、[Codex](../reviews/2026-12-02-macos-c-abi-stage4-rename-design-review-v1-codex.md)（A1 1、B 3、C 2）。

- A1: `NotificationAttachmentPayload` は `NotificationContentPayload.attachments` の要素の型なので、消さずに改名する（7 型を改名、2 型を消す。R-1、C-1）。`Runtime.Dialog`・`Runtime.Notification` の名前空間は、消すファイルだけが宣言していた。どの OS の利用者の古い `using` も組めなくなるので、名前空間に internal の目印の型を残す（R-2。D-8）
- A2: 移す型の `#if` は移す前と同じ（`IconConfiguration` と Notification の 5 型は無し、Dialog の 2 型は `UNITY_STANDALONE_OSX \|\| UNITY_EDITOR`。R-3、C-4。D-9）
- B: ファイルは `.meta` と一緒に移して GUID を保つ（C-3。D-5）。旧い名前で保存した `[SerializeReference]` の値が新しい型で読めることを試す（C-2、R-9。D-10）。接頭辞の検査は名前空間の直下の型に限る（R-4、C-5。D-7）。旧い名前の残りの検査（R-5。D-7）。文言の「IconConfiguration」は 1.x のまま（R-6。D-11）。規則と案内の直す範囲（R-7。D-6）。macOS の書き出しの組み立て（R-8。4 章）
- C: `MovedFrom` を付ける理由を「旧い名前で保存した値の移し替え」に直した（C-6。D-2）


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
| F-5 | `NotificationAttachmentPayload`（同） | `NotificationContentPayload.attachments` の要素の型（Builder は読まない） | 欄の型として残る |
| F-6 | `LocationTriggerPayload`（同） | 定義だけ | macOS の 2.0.0 は位置の trigger を持たない（`Notification.h`）。iOS は段 4 で自分の型に替えた |
| F-7 | `Runtime.Dialog`・`Runtime.Notification` の名前空間 | 宣言しているのは消す 2 ファイルだけ。`Runtime.Notification` は `#if` が無いのでどの OS の Player にもある。`Runtime.Dialog` は `UNITY_STANDALONE_OSX \|\| UNITY_EDITOR` の中 | 利用者の `using` が参照している |

## 2. 決めること

| # | 決定 | 理由 |
|---|---|---|
| D-1 | F-2〜F-5 の 7 型を `Mac` を付けた名前にし、macOS の名前空間と置き場所へ移す: `MacDialogButton`・`MacDialogOptions`・`MacIconConfiguration` は `Runtime.macOS.Dialog`（`Runtime/macOS/Dialog/MacDialogTypes.cs`・`MacIconConfiguration.cs`）、`MacNotificationContentPayload`・`MacNotificationAttachmentPayload`・`MacTimeIntervalTriggerPayload`・`MacCalendarTriggerPayload` は `Runtime.macOS.Notification`（`Runtime/macOS/Notification/MacNotificationContentPayloads.cs`） | 規則の「`<Os>` 接頭辞と `Runtime/<Os>/<Feature>/`」 |
| D-2 | 各型に `[MovedFrom(false, sourceNamespace: "<旧い名前空間>", sourceClassName: "<旧名>")]` を付ける（Android の前例と同じ） | 旧い名前で保存した `[SerializeReference]` の値を新しい型に移す（コードの書き換えは移行ガイドで手で。C-6） |
| D-3 | F-1・F-6 の 2 型は**消す**（`DialogButtonsWrapper`・`LocationTriggerPayload`）。改名しても macOS で使える口が無く、ほかの型の欄でもない | 使えない型を新しい名前で出し続けない。移行ガイドに書く |
| D-4 | 欄の名前・型・既定値と `[Serializable]` は変えない（Builder が読まない欄も）。欄の名前は変えない（`JsonUtility` と `MacNotificationJsonBuilder` の鍵、利用者のシリアライズされた値が欄の名前に依る） | 1.x の JSON と保存された値を保つ |
| D-5 | ファイルは `.meta` と一緒に移す（GUID を保つ）: `Runtime/Dialog/DialogTypes.cs` → `Runtime/macOS/Dialog/MacDialogTypes.cs`、`Runtime/Common/IconConfiguration.cs` → `Runtime/macOS/Dialog/MacIconConfiguration.cs`、`Runtime/Notification/NotificationPayloads.cs` → `Runtime/macOS/Notification/MacNotificationContentPayloads.cs`。空になったフォルダーは `.meta` ごと消す | 規則（GUID を保つ）。古い置き場所を残さない |
| D-6 | 規則と案内を直す: `common.md` の「既知の逸脱: Runtime 9 件」とそれを指す行、`agent-rules` の workflows の該当の行、os-prefix-violations の記録、`IosNotificationPayloads.cs` の旧名を書いた説明 | 規則と実物を合わせる（R-7） |
| D-7 | EditMode の試しを足す: `Runtime.macOS.*` の名前空間の**直下**の public な型がすべて `Mac` で始まること（入れ子は数えない）、7 型の `MovedFrom` の旧い名前空間と旧名、旧い 9 つの名前の型が package に無いこと、package と `Assets` のソースに旧名が残っていないこと（`Runtime/macOS` も含む。除くのは D-11 で残す文言の文字列リテラルとその期待値、`Documentation~`、この試し自身だけ） | 改名の取りこぼしと戻りを捕まえる（R-4・R-5、C-5） |
| D-8 | `Runtime.Dialog`・`Runtime.Notification` に internal の目印の型を残す: `Runtime/Dialog/MacDialogLegacyNamespace.cs` の `internal static class MacDialogLegacyNamespace`、`Runtime/Notification/MacNotificationLegacyNamespace.cs` の `internal static class MacNotificationLegacyNamespace`（`#if` なし。`Runtime.Dialog` も、今は Dialog の型が macOS と Editor にしか無いが、目印は全 OS に置いて害が無い）。`common.md` に「旧い名前空間を残すための目印」として例外を書き、EditMode の試しで 2 つが internal のままであることを照らす。利用者の `using JonghyunKim.NativeToolkit.Runtime.Dialog;` などがどの OS でも組める。`Assets/Scripts`（package の internal を見られない assembly）に両方の `using` を書いたファイルを置いて、組めることを確かめる。組めなければ public で `[Obsolete]`・`[EditorBrowsable(Never)]` の目印にする | 古い `using` を残した Android・iOS・Windows の利用者を壊さない（R-2。1.14.0 のマニュアルは「macOS のコードでは古い行を残す」と案内した） |
| D-9 | 移す型の `#if` は移す前と同じ。`MacIconConfiguration` と D-1 の Notification の 4 型は `#if` なし（今と同じくどの OS の Player にもある）、`MacDialogButton`・`MacDialogOptions` は `UNITY_STANDALONE_OSX \|\| UNITY_EDITOR`。EditMode の試しでソースの `#if` を照らす | 利用者の共有のスクリプトが、ほかの OS の Player でだけ落ちないように（R-3、C-4。iOS の payloads 設計 v2 の D-1） |
| D-10 | 旧い名前で保存した値の移し替えを試す: 対象は `[Serializable]` の 5 型（`IconConfiguration`、`NotificationContentPayload`・`NotificationAttachmentPayload`・`TimeIntervalTriggerPayload`・`CalendarTriggerPayload`）。改名の前のコードで、旧い型名を参照しない `ScriptableObject` の holder（`[SerializeReference] List<object>`）に値を入れて保存した YAML を、試しの中の文字列にする。試しは一時の場所にその YAML と holder を書いて読み込み、新しい型と値（null 許容の値型でない欄。Builder が読まない欄と `attachments` を含む）を照らし、読み終えたら消す（資産を配らず、保存し直しで旧名が消えることも無い）。`DialogButton`・`DialogOptions` は `[Serializable]` が無いので、`MovedFrom` の属性の照らしだけ | `MovedFrom` が効くことを実物で見る（C-2、R-9） |
| D-11 | `MacDialogCApi` の文言の「IconConfiguration」（9 つと `ToString()`）は変えない | 1.x の文言で、試しとハーネスの md-24 が照らしている（R-6）。移行ガイドに書く |

## 3. 変えるもの

移すファイル（D-5）と目印の 2 ファイル（D-8）、`Runtime/macOS/Dialog/`（`MacDialogManager`・`MacDialogCApi` の型の名前）、`Runtime/macOS/Notification/MacNotificationJsonBuilder.cs`・`MacNotificationPayloads.cs`、`Runtime/UI/macOS/Dialog`・`Notification` のサンプル、`Assets/NativeToolkitMacHarness`、`Assets/Scripts/Runtime/UI/macOS/Dialog/MacDialogManagerTest.cs`、`Tests/Runtime`（`MacDialogCApiTests`・`MacNotificationTests`）、`common.md`（D-6・D-8）、`agent-rules` の workflows の該当の行、`Runtime/iOS/Notification/IosNotificationPayloads.cs` の説明、`Assets/Scripts` の目印の確かめのファイル（D-8）、新しい EditMode の試し（D-7・D-8・D-9・D-10）。

## 4. 確かめ

| # | 確かめること | どこで |
|---|---|---|
| V-1 | EditMode と PlayMode（macOS・iOS・Android の Profile）。`Assets/Scripts` の目印の確かめ | この Mac |
| V-1b | macOS の書き出しの組み立て（`scripts/verify_unity_mac.sh --where vm --build-only`。サンプルと `Assets/Scripts` の Player の側が組めること） | この Mac（VM は触らない） |
| V-2 | VM の 15 の Mono で Dialog の全項目と Notification の `NA`（サンプルとハーネスが新しい名前で動く） | VM |

## 5. 段 4 の移行ガイドに送るもの

7 型の新しい名前と名前空間（完全修飾の旧名 → 新名、`using` は手で直す）、2 型を消したこと、旧い名前空間は残ること、文言の「IconConfiguration」は変わらないこと。iOS の移行ガイドにも: 旧い名前で保存した `[SerializeReference]` の値は `Mac` の型に移る（iOS の `Ios*` の型ではない。R-9）。
