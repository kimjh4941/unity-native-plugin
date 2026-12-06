# macOS の C ABI 移行（2c）の計画書 v2 のレビュー（Codex、2 回目・差分）

- 記録日: 2026-12-01
- 対象: [../designs/2026-12-01-macos-c-abi-2c-plan-design-v2.md](../designs/2026-12-01-macos-c-abi-2c-plan-design-v2.md)（v1 との差分）
- レビュアー: Codex（`codex:codex-rescue`）
- 件数: **前回の 3 件はすべて直った。新しい指摘は A1 0、A2 0、B 0、C 0**

## 前回の指摘

| 指摘 | 判定 | 根拠 |
|---|---|---|
| C-1（A2）名前空間を移すときのテストの参照 | 直った | v2:111。古い参照は `Tests/Runtime/MacShareResultTests.cs:5`、`Tests/PlayMode/MacShareManagerIntegrationTests.cs:8` |
| C-2（B）Share のピッカーを閉じる検証の手段 | 直った | v2:127 で VM の中の XCUITest に割り当て、段 2 で設計・レビュー・実装する。製品版に閉じる口が無いのは `dist/1.15.0/mac/include/NativeToolkitC/Share.h:123` と一致。VM の中で Escape で閉じられた実測は native-toolkit `artifact/topics/macos-c-abi/results/2026-11-22-macos-c-abi-stage0a-working-notes.md:144` |
| C-3（C）F-12 | 直った | v2:41。ガードは `Runtime/Dialog/MacDialogManager.cs:3`。macOS がターゲットのとき両方の定義がある（`Library/Bee/artifacts/200b0aE.dag/NativeToolkit.Runtime.rsp:95・121`） |

## 変えた部分

新しい欠陥は無い。確かめたこと:

- MU-2 に形 2 のコールドスタートを段 1 で確かめる項目を足したのは妥当。今までの成功の記録は形 1 だけ（`artifact/topics/macos-c-abi-handoff/results/2026-11-23-macos-c-abi-1a9-results.md:144`）
- MU-12 の `Versions/A/Headers/NativeToolkitC` は配布物にある。構造体の配置の基準は native-toolkit `mac/MacLibraryCApiTests/StructLayoutTests.m:165`（サイズとオフセットがある）
- VM を既定にし、この Mac で UI テストを流さず、資格と受け渡しの方法を決めた形は、native-toolkit `agent-rules/device-testing.md:87・101` と合う
- 機械照合（`scripts/check_design_consistency.py`）は v1・v2 とも exit 1。版の番号（`1.15.0`・`1.3.0`・`2.0.0`）を章の参照と見なす同じ失敗で、欠陥には数えない。7 章の残件も数え直していない
