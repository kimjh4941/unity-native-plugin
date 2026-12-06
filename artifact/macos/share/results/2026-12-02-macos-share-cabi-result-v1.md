# macOS Share の C ABI `2.0.0` への移行の結果 v1

## 基本情報

| 項目 | 内容 |
|---|---|
| 設計 | [写し方の設計 v3](../designs/2026-12-02-macos-share-cabi-design-v3.md)（レビュー 2 回で止めた） |
| 項目の表 | [v5](../designs/2026-12-02-macos-share-vm-test-plan-v5.md)（7 章が `2.0.0` の期待の全文と記録） |
| native-toolkit | `dist/1.15.0/mac` `31514fd5` |
| 環境 | Unity 6000.4.2f1、Xcode 26.6、VM の macOS 15 と 26 |

## 1. 確かめの結果

| # | 結果 | 中身 |
|---|---|---|
| V-1 | 通った | EditMode: `MacShareCApiTests`（構造体の大きさと全項目の位置、`Share.h` の定数、1.x と同じ整え、組み立ての読み戻し、文言の全文、呼び出しの表）、`MacCApiDeclarationTests`（17 の宣言と署名、コールバックの型）、既存の `MacShareManagerDispatchTests`。Editor の PlayMode: `MacShareManagerCApiPlayModeTests`（次の `Update` でイベント → 受け手、破棄 → 作り直し → 完了、完了 → 破棄 → 作り直し → `Update`、拒みと例外の 1 回、表に無い番号）と既存の `MacShareManagerIntegrationTests` |
| V-2 | 通った | VM のハーネスで Share の全項目を期待の全文と照らした。15 の Mono・IL2CPP、26 の Mono・IL2CPP（MS-14 のコピーを含む）の 4 回とも、Dialog の全項目と一緒に通った |

## 2. 1.x からの変化（VM で確かめたもの）

| 項目 | 1.x | `2.0.0` |
|---|---|---|
| ピッカーの間の 2 つ目（MS-11・11b・11d） | 2 つ目はすぐ失敗、1 つ目の受け手は失われる | 2 つ目は `SHOW_FAILED` の文、1 つ目の受け手にも閉じた結果が届く（呼び出しごとにちょうど 1 回） |
| MS-11c | 1 つ目の受け手は失われる | 届く |
| MS-11e（ピッカーの間の Dialog） | アラートが出てピッカーが閉じる。Dialog → Share | アラートはピッカーが閉じるまで出ない。Share → Dialog |
| MS-6〜9 の文 | 入力の値と道を含む | 含まない |
| MS-16（背景の名指し） | 前面を見ない | `The app is not in the foreground.` |
| MS-16b | 変換が先で `Invalid URL` | 前面が先で `No key window …` |

ほかの項目（整える項目、無いサービス、背景のピッカー、コピー）は 1.x と同じ全文。

## 3. 確かめなかったこと・後へ送るもの

- 結果を報告しないサービス、窓をしまった・別の Space、アプリ自身の modal の窓（VM で起こせない。設計 v3 の 3 章）
- 移行の注（段 4）: 設計 v3 の 6 章
