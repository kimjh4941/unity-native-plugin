# macOS 段 4 改名設計レビュー v1（Codex）

- 日付: 2026-12-02
- 対象: `artifact/topics/macos-c-abi-2/designs/2026-12-02-macos-c-abi-stage4-rename-design-v1.md`
- 範囲: 対象9型の定義、`Packages/`・`Assets/` の参照とシリアライズ済みファイル、asmdef、共通規則、Android 段4設計 v8 と実装結果、iOS の通知ペイロード実装・設計 v2。
- 区分は依頼の定義を使用: **A1** 意図しない利用者・ビルド破壊、**A2** 同様だが発生経路がまれ、**B** 重要な不足、**C** 記述。ワークフローの「コンパイルで気づけるか」による A1/A2 の定義とは異なる。
- 読み取り専用レビュー。設計・コード・アセットの変更、Unity の起動・ビルドは行っていない。レビュー補助1名の調査を一次ファイルと照合した。

## 強み・確認できた事実

- `Runtime/macOS/Dialog/` と `Runtime/macOS/Notification/` への所属変更は、`agent-rules/coding-rules/common.md:418` の `Runtime/<Platform>/<Feature>/` と一致する。`IconConfiguration` を横断インフラの `Common/` から Dialog に出す判断も実際の使用先と一致する。
- 改名時の `[MovedFrom(false, sourceNamespace: ..., sourceClassName: ...)]` は正しい。`true` と旧クラス名を組み合わせる案への変更は不要（`common.md:489`、Android 設計 v8 §2.3）。
- 移動元・移動先の直近の asmdef は、いずれも `Packages/com.jonghyunkim.nativetoolkit/Runtime/NativeToolkit.Runtime.asmdef:2` の **`NativeToolkit.Runtime`**。今回の移動でアセンブリ境界は越えず、`sourceAssembly` の省略に問題はない。ハーネスも `Assets/NativeToolkitMacHarness/Runtime/NativeToolkit.MacHarness.asmdef:4` で同じ Runtime を参照している。
- `.unity` 37件、`.prefab` 3件、`.asset` 75件（計115件、すべて YAML）を `Packages/`・`Assets/` 全体で検索した。対象9型の名前、および元3ファイルの GUID（下記）は **0件**。このリポジトリの既存アセットに参照切れ・値消失があるとは確認していない。
  - `DialogTypes.cs.meta`: `7c4be098cbd2c492fa5d9d3b9af1762c`
  - `IconConfiguration.cs.meta`: `0b5fd3df830954768889b20c82b43fc8`
  - `NotificationPayloads.cs.meta`: `4905efbe44ae4c71991f1c9d1df2e2e5`

### 9型の参照照合

以下のパッケージ内パスは `Packages/com.jonghyunkim.nativetoolkit/` 相対。件数はコメント・定義を含む、識別子境界で一致した C# ファイル数。

| 型 | C# ファイル数 | 実際の利用・判定 |
|---|---:|---|
| `DialogButtonsWrapper` | 1 | `Runtime/Dialog/DialogTypes.cs:15` の定義のみ。段3後の実行コードからの参照なし。削除は明示された公開 API の変更として扱える |
| `DialogButton` | 8 | 定義、`MacDialogManager`、`MacDialogCApi`、Dialog サンプル、ハーネスの `MacHarnessSteps.Dialog.cs`・`.Dialog2.cs`、`Assets/Scripts/.../MacDialogManagerTest.cs`、`MacDialogCApiTests` |
| `DialogOptions` | 8 | 同上。公開の入れ子型 `AlertStyle` もある |
| `IconConfiguration` | 8 | 定義、`DialogTypes.cs` の引数・フィールド、`MacDialogCApi`、Dialog サンプル、ハーネスの `.Dialog.cs`、`Assets/Scripts/.../MacDialogManagerTest.cs`、`MacDialogCApiTests`。4個の公開の入れ子 enum もある |
| `NotificationContentPayload` | 5 | 定義、`MacNotificationJsonBuilder`、通知サンプル、`Assets/NativeToolkitMacHarness/Runtime/MacHarnessSteps.cs`、`MacNotificationTests` |
| `NotificationAttachmentPayload` | 1 | **同一ファイル内の `NotificationContentPayload.attachments` が要素型として参照**。定義だけではない（C-1） |
| `TimeIntervalTriggerPayload` | 5 | 定義、Builder、通知サンプル、`MacHarnessSteps.cs`、`MacNotificationTests` |
| `CalendarTriggerPayload` | 4 | 定義、Builder、通知サンプル、`MacNotificationTests` |
| `LocationTriggerPayload` | 1 | 定義と同ファイルの説明のみ。macOS の Builder に生成口なし。削除は明示された公開 API の変更として扱える |

このほか、型名を使わない古い `using JonghyunKim.NativeToolkit.Runtime.Dialog;` が `Assets/NativeToolkitMacHarness/Runtime/MacHarnessSteps.Share.cs:9` にある。§3 のハーネス変更範囲内だが、型名だけを検索して終えず、旧名前空間の `using` も除去する必要がある。属性の `sourceNamespace` 文字列は除去対象ではない。

Swift の同名型や `Documentation~` の生成 API 文書は C# の利用箇所とは区別した。同梱フレームワークに一括置換をかける必要はない。文書の旧名は段4のマニュアル更新・API 文書再生成で扱う。

## 改善点

### C-1 — 添付型は残す content のフィールド型であり、削除できない

- **class:** A1
- **place:** 対象設計 F-5（19行）、D-1・D-3・D-4（25～28行）。`Runtime/Notification/NotificationPayloads.cs:55`・`:56`・`:63`。
- **problem:** F-5 の「定義だけ」は誤り。`NotificationContentPayload` は `public NotificationAttachmentPayload[] attachments = Array.Empty<NotificationAttachmentPayload>();` を持つ。残す content の全フィールドを維持する D-4 と、添付型を削除する D-3 は両立しない。`MacNotificationJsonBuilder.BuildContentJson` が添付を使わないこと（`Runtime/macOS/Notification/MacNotificationJsonBuilder.cs:23`）は、公開の保存用フィールドを使っていないことの証明にはならない。iOS の先例も `IosNotificationPayloads.cs:120` で専用の添付配列を維持しており、iOS 設計 v2 D-5 はこの依存を明記している。
- **scenario:** 設計どおり content のフィールドを残して添付型だけを消すと、改名後の content が未定義の型を参照してコンパイルに失敗する。ビルドを直すため `attachments` も削ると、旧 content を JSON や Unity の対応するシリアライズ形式で保存していた利用者が読み込み・再保存した際、その添付値を失う。後者は外部利用者のデータを想定した発生条件であり、既存115アセットでの発生は確認していない。
- **fix:** `NotificationAttachmentPayload` も `MacNotificationAttachmentPayload` に改名し、`attachments` の名前・配列構造・既定値を維持して旧型への `MovedFrom(false, ...)` を付ける。改名7型・削除2型として検査と移行表を合わせる。添付フィールド自体を廃止する場合は、単なる改名と分けた破壊的変更として、保存済みの値の扱いを明示する。

### C-2 — 属性検査だけでは、旧版で保存した値の移行を確認できない

- **class:** B
- **place:** 対象設計 D-4・D-7、V-1・V-2。`Runtime/Common/IconConfiguration.cs:13`、`Runtime/Notification/NotificationPayloads.cs:16`・`:75`・`:88`、`Tests/Runtime/MacNotificationTests.cs:91`。
- **problem:** 保持する保存契約に対し、D-7 は旧名と属性の照合だけで、旧版データを読み直す検証がない。既存の通知テストは Builder の出力を確認するもので、旧型の `[SerializeReference]` やインラインの保存データを読み直さない。`[Serializable]`、フィールドの型・既定値・入れ子構造の維持も明示されていない。Android 設計 v8 の V-S4-4（242～252行）は旧版でアセットを作り、新版で型と値を読み直している。
- **scenario:** 新しい型でサンプルとテストが通っても、コピー時に `[Serializable]` や保存対象フィールドを落とした場合、旧版のアセットの値が保たれたとは判断できない。特に `sound`・`threadIdentifier`・`attachments` 等は旧 content に存在するが macOS Builder の出力には含まれず、現在の通知表示確認は値の保存を検査しない。これは検証の穴であり、`MovedFrom(false, ...)` 自体が機能しないという指摘ではない。
- **fix:** Android と同じく、使い捨てプロジェクトで旧型の保存 → 新版で型名を参照しない holder から再読込、を追加する。既存の `[Serializable]` 型を対象に、対応するフィールドのインライン保存と `[SerializeReference]` の型・値・再保存を確認する。`IconConfiguration` の `type`・`colors`・`value`、content の Builder が読まない文字列・添付も含める。JSON 保存と Builder の出力は別に照合する。`TimeIntervalTriggerPayload.interval` は保存上のフィールド名で、macOS の Builder 出力は **`seconds`**（`MacNotificationJsonBuilder.cs:43`）、iOS は `interval` である。既存の `MacNotificationTests.cs:129` の検査は維持する。`DialogButton`・`DialogOptions` は現在 `[Serializable]` がないため、それらに既存の Unity シリアライズ契約があるとは扱わない。

### C-3 — 移動するファイルの `.meta` 削除が GUID 維持規則に反する

- **class:** B
- **place:** 対象設計 D-1・D-5（25・29行）。`agent-rules/coding-rules/common.md:424`、`Runtime/Common/IconConfiguration.cs.meta:2`。
- **problem:** 規則は移動時に `.cs` と `.meta` を一緒に `git mv` して GUID を保つと定めるが、設計は移動元3ファイルの `.meta` も削除する。特に `IconConfiguration.cs` → `MacIconConfiguration.cs` は通常の1対1の移動なので、削除・新規作成にする理由がない。Android 設計 v8 §2.1 も `.cs` と `.meta` を対で改名する。
- **scenario:** 設計どおりだと旧 GUID は失われる。既存115アセットに元 GUID の参照はなく、現時点で参照切れは確認していない。外部利用者が MonoScript アセット等を GUID で保持している場合の影響は仮説であり、実証済みの A1/A2 にはしていない。少なくとも既存の移動規則を満たしたことは検証できない。
- **fix:** `DialogTypes.cs` と `IconConfiguration.cs` は `.meta` と対で移動する。通知も旧 `NotificationPayloads.cs` を別の `Mac` 付きファイルへ対で移動すれば GUID を維持できる。既存 `MacNotificationPayloads.cs` へ統合する必要があるなら、GUID を維持できない理由と確認範囲を明記する。差分で GUID の対応を確認する。

### C-4 — Editor の Profile 切替は、他 OS の Player から型が消える変更を検査しない

- **class:** B
- **place:** 対象設計 D-1・V-1（25・41行）。`Runtime/Notification/NotificationPayloads.cs:1`、`Runtime/macOS/Notification/MacNotificationPayloads.cs:3`、`Tests/Runtime/NativeToolkit.Runtime.Tests.asmdef:8`。
- **problem:** 旧通知ペイロードは無条件に定義されるが、追記先ファイルは `#if UNITY_STANDALONE_OSX || UNITY_EDITOR` で囲まれる。新しい3型は他 OS の Player では存在しなくなる。一方、V-1 の EditMode と Editor の PlayMode では Profile を替えても `UNITY_EDITOR` が有効なので、この差を確認できない。新しい `MacIconConfiguration.cs` のガードも設計に明記されていない。現行の iOS/Android/Windows C# コードに、この9型を使う残存呼び出しは確認していない。
- **scenario:** Editor で旧通知データが Mac 型へ移行できても、その型を含まない他 OS の Player で読み込める保証にはならない。とりわけ旧共用型を保存した過去の iOS データは、新しい `Ios*` 型には移らない。iOS 実装 `Runtime/iOS/Notification/IosNotificationPayloads.cs:72` は旧5型への `MovedFrom` を意図的に付けておらず、iOS の移行ガイド `manual/1.14.0/notification.ja.md:795` も自動移行しないと説明している。今回の Mac 型への移行後に iOS Player で値を失う経路は、外部データを想定した**未実測の仮説**である。
- **fix:** 移動後の各ファイルのガードと、他 OS の Player での型の有無を明記する。V-1 は Editor の確認と Player のコンパイル確認を分ける。少なくとも変更の影響する他 OS について、Player コンパイルでの確認、または参照がないことと型の意図した不在を検査する代替手段を指定する。旧 iOS データを `Ios*` へ自動移行できるとは案内せず、C-2 の移行 fixture と移行ガイドで扱う。iOS 側に同じ旧名への `MovedFrom` を追加して解決しない。

### C-5 — 「public な型すべて」の接頭辞検査で入れ子型の扱いが曖昧

- **class:** C
- **place:** 対象設計 D-7（31行）。`Runtime/Dialog/DialogTypes.cs:51`、`Runtime/Common/IconConfiguration.cs:16`・`:25`・`:33`・`:46`、`Runtime/macOS/Dialog/MacDialogManager.cs:154`・`:166`・`:172`・`:178`・`:184`・`:190`。
- **problem:** 改名対象には `AlertStyle` と4個のアイコン enum があり、既存 Manager にも6個の公開の入れ子 delegate がある。すべて公開 API だが単純名は `Mac` で始まらない。名前空間内の公開型を入れ子まで列挙するか、`Type.IsPublic` でトップレベル型だけを選ぶかで結果が変わる。
- **scenario:** 検査の解釈次第で既存の入れ子型を違反として落とすか、検査実装と文面の意味がずれる。これらを直すための追加改名は、今回決めた9型以外の公開 API 変更になる。
- **fix:** 接頭辞検査を名前空間直下の公開型に限定するなど、列挙条件を明記する。入れ子型は親の型名変更に伴う参照更新と enum 値の維持を確認し、今回さらに改名する対象には含めない。旧名前空間に元の型が残っていないことは別の検査で確認する。

### C-6 — `MovedFrom` を残す理由が API Updater の実測結果と合わない

- **class:** C
- **place:** 対象設計 D-2（26行）。`agent-rules/coding-rules/common.md:487`～`:492`、`artifact/topics/android-c-abi-2/results/2026-10-17-android-c-abi-stage4-result-v2.md` §4。
- **problem:** 属性を付ける理由が「Unity の API の更新の手がかり」とされているが、リポジトリの実測では API Updater は `NativeToolkit.Runtime` の属性を候補にしない。D-2 と§5の「自動の書き換えはしない」という結論は正しいが、残す目的は旧名で保存したデータの型移行である。`false` はシリアライズ移行を無効にする指定ではない。
- **scenario:** 文面だけを読むと、型名の変更は手作業でも `using` の移動には効くと誤読しうる。実測ではどちらも自動変更されない。
- **fix:** 理由を「旧名で保存したシリアライズデータの移行」に変更し、移行ガイドには完全修飾の旧名 → 新名と `using` の手修正を載せる。属性は現在の `false` を維持する。

## 不足項目・検証結果

- 不足する確認は C-2（保存データと JSON の移行）、C-3（GUID 対応）、C-4（Player のガード）に整理した。C-1 の修正後は D-7 の対象型数・削除型数も更新する。
- `python3 -B scripts/check_design_consistency.py <対象設計>` は終了コード0、FAIL 0。見出し・ID の照合は通過したが、型数、C# 引用、変更ファイル一覧等は SKIP であり、削除の妥当性や互換性を検証した結果ではない。
- 実機・VM・Unity のテストは未実行。このレビューはコードと計画の照合であり、新しい型での動作確認を行ったものではない。

## 総合評価

移動先と `MovedFrom` の基本方針は妥当。ただし添付型の誤削除は、残す公開フィールドと両立しないため修正が必要。保存値の互換性は、属性の存在・現行サンプルの動作とは別に旧版データで確認する必要がある。既存アセットの破損、asmdef 境界越え、他 OS に残る9型の呼び出しは確認していない。

## 区分別件数

| class | 件数 |
|---|---:|
| A1 | 1 |
| A2 | 0 |
| B | 3 |
| C | 2 |
| 合計 | 6 |
