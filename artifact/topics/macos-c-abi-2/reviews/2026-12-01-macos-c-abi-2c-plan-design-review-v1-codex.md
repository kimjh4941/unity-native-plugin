# macOS の C ABI 移行（2c）の計画書 v1 のレビュー（Codex、1 回目）

- 記録日: 2026-12-01
- 対象: [../designs/2026-12-01-macos-c-abi-2c-plan-design-v1.md](../designs/2026-12-01-macos-c-abi-2c-plan-design-v1.md)
- レビュアー: Codex（`codex:codex-rescue`。一次ソースと照らした具体的な欠陥だけ）
- 件数: **A1 0、A2 1、B 1、C 1**

## C-1（A2）名前空間を移すときに、テストの参照も同じコミットで直す

- 位置: MU-9（91 行）、段 3-0
- 壊れ方: Runtime の移動とサンプルの参照だけを直すと、テストが古い名前空間を参照したままになり、テストのアセンブリが組めない
- 根拠: `Tests/Runtime/MacShareResultTests.cs:5`（`Runtime.Share` を import し、14 行で移す型を使う。型は `Runtime/Share/MacShareResult.cs:4`）、`Tests/Runtime/MacClipboardManagerDispatchTests.cs:10`、`Tests/PlayMode/MacShareManagerIntegrationTests.cs:8`
- 直し方: Runtime と PlayMode のテストの `using` と完全修飾の参照を、段 3-0 の同じコミットで直す

## C-2（B）Share のピッカーを自動で閉じる検証の手段が無い

- 位置: MU-11（107 行）
- 壊れ方: 1a-9 の自動で閉じる仕組みは、雛形だけの `auto_close_ms` と、中でピッカーの `close()` を呼ぶ処理による。製品版でピッカーを開くと、利用者が操作しなければ閉じず、完了を待つ検証が進まない
- 根拠: 雛形 `artifact/topics/macos-c-abi/results/probes/1a9-unity-handoff/capi/include/NativeToolkitC/Share.h:37`、`core/Sources/NtkProbeMac.swift:205`。製品版 `dist/1.15.0/mac/include/NativeToolkitC/Share.h:123`（Share は取り消せない）、132 行（公開の関数に自動で閉じる引数が無い）
- 直し方: Share は利用者が Esc で閉じる検証と明記する。または UI の操作で閉じる手段を作って確かめる段を足す

## C-3（C）F-12 の「Editor では組まれない」が正しくない

- 位置: F-12（24 行）
- 根拠: macOS をアクティブなターゲットにした Editor では `UNITY_STANDALONE_OSX` と `UNITY_EDITOR` が同時に定義される（`Library/Bee/artifacts/200b0aE.dag/NativeToolkit.Runtime.rsp` の 95・121 行。482・487 行に両 Manager が入力として入っている）。ガードは `Runtime/Dialog/MacDialogManager.cs:3`、`Runtime/Notification/MacNotificationManager.cs:3`
- 直し方: 「ほかの OS をアクティブなターゲットにした Editor では組まれない」に限る

## 補足

Codex の実行中に `check_design_consistency.py` が exit 1 で失敗したが、出力に原因は無かった。MU-1〜MU-14 のうち上のほかに欠陥の報告は無いが、問題ないと確かめたかは出力から分からない。
