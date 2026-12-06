# macOS 段4・改名の実装レビュー v1（Codex）

対象は `feature/UNT-15` のコミット `3bce213e5e8325dc7e232248c1bbe5582a95a48c`。差分は指定どおり `git diff -M 523aa92 3bce213`。設計は `artifact/topics/macos-c-abi-2/designs/2026-12-02-macos-c-abi-stage4-rename-design-v3.md`、実装記録は `artifact/topics/macos-c-abi-2/results/2026-12-02-macos-c-abi-stage4-rename-result-v1.md`。`agent-rules/index.md`、`coding-rules/common.md`・`csharp.md` と実装レビュー workflow を参照した。区分・作業範囲は今回の依頼を優先した。

評価は**検査の修正が必要**。意図しない実行時・Playerビルドの破損は確認できなかったが、D-7 の旧名検査には再現できる見逃しがある。

## 指摘

### C-1

- **区分:** B（重要な検証の抜け）
- **場所:** `Packages/com.jonghyunkim.nativetoolkit/Tests/Runtime/MacMovedFromTests.cs:234`（検査側は119〜138行、自己テストは142〜145行）
- **問題:** `CodeOnly` は `$"..."` を通常の文字列と同じ走査で除外し、補間の `{...}` 内にあるC#式の識別子も消す。実装記録の逸脱理由「コードの識別子としての旧名が戻ることは同じく捕まえる」は成立しない。自己テストも `$"{z}"` 全体を消すことを期待し、この欠落を通過させている。
- **確認:** 実装の `CodeOnly` メソッドをそのまま抽出し、Unityを起動せず同梱Mono/C# Interactiveで実行した。入力 `var s = $"{typeof(DialogOptions)}";` は `var s = "";` になった。さらに実際の `Runtime/macOS/Dialog/MacIconConfiguration.cs:87` の補間 `value={value}` をメモリ上だけで `value={nameof(IconConfiguration)}` に替えると、その旧名も除去された。現行373ソースの走査では、補間内の実在する識別子が除去されることに加え、`AndroidNotificationManager.cs` と `IosSampleScreenDriver.cs` で改行数も保持されなかった。ネストした引用符も字句として正しく処理できていない。
- **シナリオ:** `UNITY_STANDALONE_OSX && !UNITY_EDITOR` 等のPlayer専用分岐に、旧型を使う補間式が残る場合。EditModeのコンパイル対象から外れ、全ソースを検査するこのテストも式を消すため検出できない。現在その参照漏れが存在するという指摘ではなく、検査の見逃しを確認した指摘である。
- **修正:** C#の字句・構文を扱える方法で補間式のコードを検査対象に残す。コメントと全リテラルの一括除外という逸脱も見直し、`MovedFrom` 引数、移動履歴コメント、D-11の文言など必要な例外を限定する。補間式、内部に文字列を含む補間、複数行の実ソースを含め、旧識別子をメモリ上で戻すと検査が失敗することを確認する。

### C-2

- **区分:** C（記述の不整合）
- **場所:** `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Dialog/MacDialogCApi.cs:367`、同370行
- **問題:** XMLコメントの `cref="DialogOptions.AlertStyle"` と `cref="IconConfiguration.IconType"` が旧名のまま。対応する宣言・引数は `MacDialogOptions`・`MacIconConfiguration` に替わり、旧型は削除されているため、参照先を解決できない。D-11が保存するエラー文言ではなく、改名に追随すべき型参照である。
- **シナリオ:** XMLドキュメントの生成やIDEの参照先表示でリンクが成立しない。全コメントを検査から除いたため、D-7のテストもこの実在する取りこぼしを検出しない。
- **修正:** それぞれ `MacDialogOptions.AlertStyle`・`MacIconConfiguration.IconType` に替える。旧型名を説明する履歴コメントと、現在の型を参照する `cref` は区別して検査する。

## 設計との照合

| 決定 | 確認結果 |
|---|---|
| D-1 | 7型の名前・名前空間・移動先は一致。Manager、Bridge、Builder、サンプル、ハーネス、Assets側テストと既存EditModeテストのコード参照も更新されている。 |
| D-2 | 7型とも第1引数は `false`、旧名前空間・旧クラス名は正しい。アセンブリは移動前後とも `NativeToolkit.Runtime` で、`sourceAssembly` の省略は妥当。属性検査も4引数を照合している。 |
| D-3 | `DialogButtonsWrapper`・`LocationTriggerPayload` は削除され、実装コードでの残存利用は見つからない。 |
| D-4 | 型名の置換を除き、残る型のフィールド名・フィールド型・既定値・`Serializable` は維持されている。 |
| D-5 | 移動した3つの `.meta` は基点とバイト単位で一致。GUIDは下記のとおり。旧Dialog/NotificationフォルダーはD-8のアンカーを持つため、空フォルダーの削除対象ではない。 |
| D-6 | common、4つのworkflow、os-prefix-violations、iOS payloadの説明は更新済み。scripts・agent-rulesの旧名検索で見つかったものは旧新対応表・履歴の説明だった。iOSの変更はコメントのみ。 |
| D-7 | 不十分。C-1・C-2参照。接頭辞検査の `Type.IsPublic` はトップレベルpublic型を対象とし、入れ子型を数えない。旧9型の不在を調べる検査もある。 |
| D-8 | 無条件のinternalアンカー2つ、規則の例外、別アセンブリ側の2つの `using` が存在する。Runtimeのasmdefは全プラットフォームで自動参照される。 |
| D-9 | 基点との比較で完全一致。Dialogの2型だけ `UNITY_STANDALONE_OSX || UNITY_EDITOR`、IconとNotificationの4型は無条件。既存利用側のガードにも変更はない。 |
| D-10 | 静的な構成は妥当。5つの旧型名・旧名前空間・元アセンブリを持つYAMLを毎回新規に書き、具体的な新型と全対象値を照合する。属性を除いたときに実際に失敗することは今回未検証。 |
| D-11 | 既存の `IconConfiguration` のエラー文言・期待値・`ToString()` 文言は維持されている。 |

保持されたGUID:

- DialogTypes → MacDialogTypes: `7c4be098cbd2c492fa5d9d3b9af1762c`
- IconConfiguration → MacIconConfiguration: `0b5fd3df830954768889b20c82b43fc8`
- NotificationPayloads → MacNotificationContentPayloads: `4905efbe44ae4c71991f1c9d1df2e2e5`

## 逸脱・検証範囲

実装記録の2つの逸脱のうち、D-7の一括除外はC-1の理由でそのまま受け入れられない。D-10のholderを固定のテストスクリプトにする変更は妥当。YAMLの `m_Script` はholderの実際のGUIDと一致し、所属asmdefはEditor限定なので、Playerにテスト用型を追加しない。

YAML試験は最初に既存フォルダーを拒否し、その後の作成・import・assertを `try/finally` で囲む。終了時にAssetDatabaseからフォルダーを削除し、失敗時にもディレクトリとフォルダーの `.meta` を直接削除する。通常の例外・assert失敗で一時資産が残る経路は見つからなかった。

追跡対象のシリアライズ関連ファイル817件（Assetsおよびpackage Runtime配下の `.asset`・`.unity`・`.prefab`・`.json`・`.uxml`・`.uss`・`.meta`）に旧9型の名前は見つからなかった。残る旧名は属性、移動履歴、D-11の文言、C-2のXML参照である。`Documentation~` の旧版マニュアルは設計どおり後続の移行ガイド作業の対象として扱った。

Unity・VMは起動していない。実行したのはgit差分・追跡ファイルの検索、GUID/ガード比較、抽出した純粋C#メソッドの実行とメモリ内の変異確認。リポジトリのソースは変更していない。`git diff --check` は新規のUnity生成 `.meta` の空値行の末尾空白を報告したが、機能上の指摘には数えていない。

実装記録が報告するmacOS EditModeの成功は今回再実行していない。記録内のPlayMode、iOS/Android Profile、macOS書き出し、VMの項目は未完了表記であり、通過済みとは扱わない。特にYAML試験の `MovedFrom` 除去による失敗確認は未実施で、「属性なしでも通る」とは断定していない。静的確認で他OSのPlayerに対する新たな破損は見つからなかったが、Playerビルドの成功を保証するものではない。

**区分別件数: A1 0件、A2 0件、B 1件、C 1件。**
