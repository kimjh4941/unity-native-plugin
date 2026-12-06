# Share の実装レビュー v1 への対応

対象: `e9d841b~2..ad491e1`。レビュー: [サブエージェント](2026-12-02-macos-share-implementation-review-v1-subagent.md)（A1 0、B 9、C 9）、[Codex](2026-12-02-macos-share-implementation-review-v1-codex.md)（A1 3、B 2）。

## 直したもの

| 指摘 | 直し |
|---|---|
| Codex C-1（A1）、サブエージェント R-1・R-2 | 完了の読み取りを `MacShareManager.CompleteFromNative` に分け、読めないときと NONE で結果が NULL のときは UNKNOWN で報告し、表から外す。EditMode でなく Editor の PlayMode で確かめた（偽の読み取りが例外を投げる、結果が無い） |
| Codex C-2（A1） | `InvokeInOrder` は `ShareCompleted` と呼び出しの受け手をそれぞれ別の `try` で呼ぶ。購読者が投げても受け手は呼ばれる（1.x は飛ばした。呼び出しごとにちょうど 1 回のため。既知の差分として段 4 へ） |
| Codex C-4、サブエージェント R-6 | MS-11e に期待の全文を足した（`alert-while-picker=absent`、Share → Dialog の順） |
| Codex C-5 | 組み立ての試しで 1 つ目の文字列の項目の本文を読み戻す |
| サブエージェント R-3 | 受け付けた共有が表に残り、完了まで何も報告しない試しを足した |
| サブエージェント R-4 | 2 つ目の Manager が `Awake` で自分を壊しても、共有の受け手が消えない試しを足した |
| サブエージェント R-5 | remarks を事実に合わせた（C# が決める結果を受け手の中から呼び直すと、同じ dispatcher の回で出る。1.x と同じ） |
| サブエージェント R-8 | `MacNativeToolkitCApi` の UTF-8 の部品の往復の試し（null・空・ASCII・日本語と絵文字、NUL の終端、サイズ 0）を足した |
| サブエージェント R-9 | 名指しの `recipients` と `subject` の読み戻しの試しを足した |

## 直さなかったもの

| 指摘 | 理由 |
|---|---|
| Codex C-3（全部の項目を捨てる共有と、その呼び出しの中での Manager の破棄） | 呼び出しの中で Manager を作り直す使い方の端。C# が決める失敗は 1.x と同じく `_instance` のイベントを呼び出しの時に写すが、1.x はネイティブの完了の時に写した。既知の差分として段 4 の移行の注に送る |
| サブエージェント R-7（ハーネスが各項目の後に表が空に戻ったかを見ない） | 表の数は Editor の PlayMode の試しで見ている。ハーネスに足すかは Clipboard の段でまとめて決める |
| サブエージェント C の残り（ログの形、定数のテストの網羅など） | 書き方。段 4 の前にまとめて見る |
