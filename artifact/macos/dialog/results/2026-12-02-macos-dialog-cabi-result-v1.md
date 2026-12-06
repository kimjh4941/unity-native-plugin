# macOS Dialog の C ABI `2.0.0` への移行の結果 v1

## 基本情報

| 項目 | 内容 |
|---|---|
| 設計 | [写し方の設計 v3](../designs/2026-12-02-macos-dialog-cabi-design-v3.md)（レビュー 2 回で止めた） |
| 項目の表 | [v4](../designs/2026-12-02-macos-dialog-vm-test-plan-v4.md)（8 章が `2.0.0` の期待の全文と記録） |
| native-toolkit | `dist/1.15.0/mac` **`31514fd5`**（負の weight で落ちる不具合を報告し、直してもらった版。`eb8d00d8`） |
| 環境 | Unity 6000.4.2f1、Xcode 26.6、VM の macOS 15 と 26 |

## 1. 確かめの結果

| # | 結果 | 中身 |
|---|---|---|
| V-1 | 通った | EditMode: macOS Profile の全体 1720 件のうち 1719 件が通過、失敗 0（残る 1 件は Windows の項目で、この環境では飛ばされる）。`MacDialogCApiTests` 38（構造体の大きさと全項目の位置、`Dialog.h` の定数、C# の確かめ、要求の組み方、完了の写し、呼び出しごとの表、種類からイベントへ、Editor の経路）、`MacCApiDeclarationTests` 13（12 の宣言と署名、ソースの文字）。iOS Profile でも Dialog と宣言のテスト 47 件が通った |
| V-2 | 通った | VM のハーネスで、Dialog の全項目（MD-1〜32、4d・9p・30p を足した。MD-8b・9b は記録）を期待の全文と照らした。15 の Mono・IL2CPP、26 の Mono・IL2CPP の 4 回とも 55 項目すべて通った（ほかの 3 機能の `unavailable` と C# の確かめの項目も） |
| V-3 | 通った | 書き出しの口と層 0（framework 2 つ、symlink、`Main.cpp`、IL2CPP の flag）は 3-S と同じ |

## 2. 1.x からの変化（VM で確かめたもの）

| 項目 | 1.x | `2.0.0` |
|---|---|---|
| K-1（GC で結果が失われる） | 15 で失われた | MD-30・30p で、出している間に GC を起こしても 1 回届く |
| K-2（message・保存の名前の null で落ちる） | 落ちる | MD-31・32 で落ちず、各 1 回 |
| MD-4b・4c・4d（Escape・Return） | null の key equivalent を `""` にして効かない | AppKit の既定どおり。既定のボタンが後ろでも Return は既定のボタンだけ（MD-4d） |
| MD-9・9p（背景から） | 出る | 出ず、1 回 `Failed to show…: the app is not in the foreground.` |
| MD-9b（アラートの間の別の完了） | アラートを閉じるまで来ない（`alert` → `status`） | すぐ来る（`status` → `alert`） |
| MD-21b・23・24 | 例外、2 回 | 失敗 1 回 |

ほかの項目は 1.x の記録と同じ全文（項目の表 v4 の 8 章）。

## 3. 実装で分かったこと

- Unity のメッセージの名前（`Start`）を、引数のある private のメソッドに使っていた。既存の EditMode のテスト（`UnityMessageNameTests`）が見つけ、`ShowNative` に直した
- native-toolkit の C ABI は、負の `ntk_dialog_icon.weight` で落ちた（配列の範囲外）。設計レビュー（Codex）で見つけ、根拠を添えて native-toolkit に報告し、直した dist に替えた。C# の側も enum の値を確かめるので、直す前の dist でも届かない

## 4. 確かめなかったこと・後へ送るもの

- ホストの `abortModal`・`stopModal`（VM で起こせない）、ヘルプを押した時の抑止の欄（いつも false。既知の差分）
- 窓をしまった時・別の Space（前面でない場合の残り）
- 移行の注（段 4）: 設計 v3 の 7 章
