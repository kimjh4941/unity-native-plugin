# 3-S と Dialog の実装レビュー v1 への対応

対象: `de897f8..c583d7f`。レビュー: [サブエージェント](2026-12-02-macos-cabi-3s-dialog-implementation-review-v1-subagent.md)（A1 1、B 7、C 11）、[Codex](2026-12-02-macos-cabi-3s-dialog-implementation-review-v1-codex.md)（A1 3、B 3）。

## 直したもの

| 指摘 | 直し |
|---|---|
| サブエージェント R-1（A1） | `MacDialogCApi.KeyEquivalent` は後ろのボタンの `isDefault` も見る（MacLibrary は既定のボタンに key equivalent と関係なく Return を付ける）。構築子の後で書き換えた形の EditMode のテストを足した |
| Codex C-1（A1）、サブエージェント R-2 | 拒み・例外のときのイベントを `try` の外で 1 回だけ出す（`MacDialogManager.Submit`）。購読者の例外は呼んだ側へ出て、要求の失敗として出し直さない |
| サブエージェント R-3 | `Submit` を internal にし、偽の C ABI で拒み・例外・購読者の例外・受け付けを EditMode で確かめた |
| Codex C-2（A1） | `MacNotificationPendingQueue.RunPending` は先に取り出してから呼び、`Clear`（破棄）で残りを止める。配送の中の `Clear` の EditMode のテストを足した |
| Codex C-3（A1） | `PreBuildProcessor` は、macOS で Create Xcode Project が無いか最小 macOS が低いとき、片付け（`CleanupOtherPlatformLibraries`）より前に何もせず戻る |
| Codex C-4（B） | スクリプトの install の期待は、Profile の名前でなく書き出しの口のログの `(skip: …)` から読む |
| サブエージェント R-6 | スクリプトは口のログの数（framework ごとにリンク 1・Embed 1、IL2CPP は呼び出しと flag が同じ数）を照らす |
| Codex C-5（B）、サブエージェント R-5 の一部 | 完了とヘルプの配り（`MacDialogManager.Complete`・`HelpPressed`）を分け、Editor の PlayMode で「呼んだ時点では出ず、次の `Update` で 1 回」「呼んだ Manager に返る」「表に無い番号は捨てる」を確かめた |
| Codex C-6（B） | MD-4 は Escape をキーで押す（`escape-closed=1`）。明示の `\u001b` が渡ることの EditMode のテストを足した |
| サブエージェント C（`MacMinimumVersionCheck` のコメント、`MacClipboardManager` の古い説明、`common.md` の macOS の節） | 直した |

## 直さなかったもの

| 指摘 | 理由 |
|---|---|
| サブエージェント R-4（`MacNativeToolkitCApi` の部品の往復のテスト） | Dialog の組み立てのテスト（読み戻し）で通る形を見ている。iOS の部品のテストと同じものは Share の段で足す |
| サブエージェント R-7（Notification の仮の経路の端の場合） | 段 3 で Notification を移すと消える経路。C-2 は直した |
| サブエージェント R-8（Dedicated Server のビルド） | 要確認のまま。段 4 の移行の注に「macOS のサーバーのビルドも Create Xcode Project が要る」かを確かめる項目として送る |
| サブエージェント C の残り（ログの形、`<param>`、照らさない定数） | 書き方。Share の段でまとめて見る |

## 確かめ

EditMode（macOS Profile の全体）、Editor の PlayMode（`MacDialogManagerPlayModeTests` 4 件と既存の Mac の PlayMode）、VM の 15 の Mono と 26 の IL2CPP で Dialog の全項目（MD-4 を含む）が通った。
