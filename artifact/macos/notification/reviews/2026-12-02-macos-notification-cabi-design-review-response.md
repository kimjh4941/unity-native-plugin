# Notification の写し方の設計のレビューへの対応

| 回 | 対象 | サブエージェント | Codex | 対応 |
|---|---|---|---|---|
| v1 | [設計 v1](../designs/2026-12-02-macos-notification-cabi-design-v1.md) | [A1 1、A2 3、B 6、C 10](2026-12-02-macos-notification-cabi-design-review-v1-subagent.md) | [A1 2、A2 3、B 5](2026-12-02-macos-notification-cabi-design-review-v1-codex.md) | [設計 v2](../designs/2026-12-02-macos-notification-cabi-design-v2.md) の 0.1 章 |
| v2（差分） | 設計 v2 | [A1 0、A2 1、B 1、C 8](2026-12-02-macos-notification-cabi-design-review-v2-subagent.md) | [A1 0、A2 0、B 2](2026-12-02-macos-notification-cabi-design-review-v2-codex.md) | [設計 v3](../designs/2026-12-02-macos-notification-cabi-design-v3.md) の 0 章。**2 人とも A1 が 0 になり、止めた** |

## 直さなかったもの

| 指摘 | 理由 |
|---|---|
| v1 の C（R-11〜R-20）のうち設計 v3 に入れなかったもの（日時の丸め、`try` の分け方の書き方、リセットと消すテストのファイルなど） | 実装で直す。実装レビューで見る |
| Codex v2 の機械照合の 1 件（`0.5` を節の参照と読んだ） | 設計の誤りではない（Codex も件数に入れていない） |

## native-toolkit に伝えたもの

- `ntk_notification_content_add_user_info` が空のキーも断ることがヘッダーの説明に無い（v1 の R-2・C-4）。native-toolkit は振る舞いを変えず、ヘッダーの説明を段階 3 で書き足す（`d40ed354`、dist は `a9e44211` のまま）
