# macOS 段4 改名設計 v2 差分レビュー（Codex）

（Codex の読み取り専用の実行が書けなかったため、Codex の最終出力の全文をこのセッションが保存した。）

- 日付: 2026-12-02
- 対象: [改名設計 v2](../designs/2026-12-02-macos-c-abi-stage4-rename-design-v2.md)
- 比較対象: v1 設計、v1 の Codex・サブエージェントレビュー、現行コード。
- 分類は依頼の定義を使用。ファイルの作成・変更、Unity の起動、ビルドは行っていない。

v1 の A1/A2 は、設計上すべて解消しています。v2 の変更による新しい A1/A2 は確認できませんでした。残る指摘は B 2件、C 2件です。

## v1 の A1/A2 の解消状況

| v1 指摘 | 判定 | 確認根拠 |
|---|---|---|
| Codex C-1（A1）添付型を削除すると content のフィールドが成立しない | 解消 | v2 F-5・D-1 は `MacNotificationAttachmentPayload` を改名対象に追加。D-3 の削除対象から外し、D-4 はフィールドの名前・型・既定値を維持する。現行 `NotificationPayloads.cs:56` の添付配列を維持できる。 |
| サブエージェント R-1（A1）添付型の削除とフィールド維持が矛盾 | 解消 | 上記と同じ。 |
| サブエージェント R-2（A1）旧名前空間の消滅で既存の `using` がコンパイル不能になる | 解消 | D-8 は両方の旧名前空間に、無条件で定義する internal 型を残す。別アセンブリ間のコンパイル確認でも、この方法で `using` が成立した。 |
| サブエージェント R-3（A2）移動時のガード追加により他 OS の Player だけで型が消える | 解消 | D-1 は通知の改名4型を既存のガード付きファイルへ統合せず、新しい `MacNotificationContentPayloads.cs` に移す。D-9 は元のガードを維持すると明記。 |

ここでの「解消」は設計の評価です。改名後の実装・Player ビルドの成功を確認した意味ではありません。

## 重点確認の結果

### internal の名前空間アンカー

D-8 の方法は C# の意味論上成立します。名前空間自体にはアクセス制限がなく、内部の型が internal でも名前空間の `using` は可能です（C# 言語仕様 §7.3.2）。Unity 同梱の Roslyn 3.7.0 で、両方の旧名前空間に internal の `NamespaceAnchor` だけを持つアセンブリに対し、`InternalsVisibleTo` の無い別アセンブリから両方の `using` を書いてコンパイルできた。アンカー型を直接参照すると CS0122 になった。Unity の実際の Player コンパイルは未実行です。

### `.meta` の移動と GUID

| 移動元 → 移動先（`Runtime/` 相対） | 維持する GUID |
|---|---|
| `Dialog/DialogTypes.cs` → `macOS/Dialog/MacDialogTypes.cs` | `7c4be098cbd2c492fa5d9d3b9af1762c` |
| `Common/IconConfiguration.cs` → `macOS/Dialog/MacIconConfiguration.cs` | `0b5fd3df830954768889b20c82b43fc8` |
| `Notification/NotificationPayloads.cs` → `macOS/Notification/MacNotificationContentPayloads.cs` | `4905efbe44ae4c71991f1c9d1df2e2e5` |

各 GUID は現行パッケージ内で重複していません。所属アセンブリは移動前後とも `NativeToolkit.Runtime` なので `MovedFrom.sourceAssembly` は不要です。D-8 のアンカーを旧フォルダー内に置く実装なら、そのフォルダーと `.meta` は削除対象になりません。

### `#if` の照合

| 現行ファイル | 現行ガード | v2 の判断 |
|---|---|---|
| `Runtime/Dialog/DialogTypes.cs:3` | `UNITY_STANDALONE_OSX \|\| UNITY_EDITOR` | 改名後の Dialog 2型も維持 |
| `Runtime/Common/IconConfiguration.cs` | なし | 維持 |
| `Runtime/Notification/NotificationPayloads.cs` | なし | 残す通知4型について維持 |

## 指摘

### C2-1 — B：7型すべてを旧版の `SerializeReference` データとして試すことはできない

- **場所:** v2 §2 D-4・D-10。`Runtime/Dialog/DialogTypes.cs:24`・`:49`。
- **問題:** `DialogButton`・`DialogOptions` には `[Serializable]` がありません。D-10 は7型を旧名の `[SerializeReference]` YAML 資産として検証しますが、Unity は参照先に `[Serializable]` のカスタムクラスを要求するため、この2型は前提を満たしません。
- **修正:** 移行 fixture は `[Serializable]` の5型（`IconConfiguration` と通知の content・attachment・interval・calendar）に限定する。Dialog 2型は公開 API と `MovedFrom` 属性の検査に分ける。旧型名をコードで参照しない `ScriptableObject` holder に `[SerializeReference] public List<object>` 等を設け、YAML を読み込む構成は可能（実際の import・値の保持は未実測）。

### C2-2 — B：旧名の残存検査に、維持するエラーメッセージの除外条件がない

- **場所:** v2 §2 D-7・D-11。`Tests/Runtime/MacDialogCApiTests.cs:145`・`:154`、`Assets/NativeToolkitMacHarness/Runtime/MacHarnessSteps.Dialog2.cs:64`。
- **問題:** D-7 は旧名が残らないことを要求し、D-11 は文言中の `IconConfiguration` を維持する。その期待値はテストとハーネスにもある。
- **修正:** D-11 で維持する文字列リテラルとその期待値を限定的に除外すると明記する。テストファイル全体は除外しない。

### C2-3 — C：D-9 の「Notification の5型」が改名対象と一致しない

- **修正:** 「`MacIconConfiguration` と、D-1 の通知4型は `#if` なし」に直す。

### C2-4 — C：V-1b のコマンドに必須の `--where` がない

- **修正:** `scripts/verify_unity_mac.sh --where vm --build-only` と記載する。

## 検証結果と限界

`check_design_consistency.py` は FAIL 1件（D-8 の版番号 `1.14.0` を章の参照と読んだ誤検出）。保存 fixture の実際の読み込みと、改名後の Unity コンパイルは実装時の検証として残る。

## 区分別件数

| 区分 | 件数 | 指摘 |
|---|---:|---|
| A1 | 0 | — |
| A2 | 0 | — |
| B | 2 | C2-1、C2-2 |
| C | 2 | C2-3、C2-4 |
| 合計 | 4 | |
