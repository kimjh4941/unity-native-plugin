# 段 4 の改名の実装レビュー v1 への対応

対象: `3bce213`。レビュー: [サブエージェント](2026-12-02-macos-c-abi-stage4-rename-implementation-review-v1-subagent.md)（A1 0、A2 0、B 3、C 4）、[Codex](2026-12-02-macos-c-abi-stage4-rename-implementation-review-v1-codex.md)（A1 0、A2 0、B 1、C 1）。**2 人とも A1 が 0 なので 1 回で止めた**（任された判断）。

## 直したもの

| 指摘 | 直し |
|---|---|
| R-1・C-1（B） | 旧名の検査の `CodeOnly` が、補間の文字列の `{…}` の中の式と、XML の説明の `cref` まで消していた（結果のファイルの「識別子としての旧名は同じく捕まえる」は誤りだった）。補間の穴の中はコードとして残し（入れ子の文字列・`{{`・raw 文字列も扱う）、コメントの中の `cref="…"` の値を残す。わざと旧名を入れた入力（穴の中の `typeof`、`cref`、穴の中の文字列の `'`）で落ちることを自己テストで確かめる |
| C-2・R-1（C/B） | `MacDialogCApi` の 2 つの `cref`（`DialogOptions.AlertStyle`・`IconConfiguration.IconType`）を `Mac` の型に直した |
| R-2（B） | 旧名の境に `_` を含めない（`common.md` の「後ろに `_` が続く場合も含む」）。テストのメソッド名に残った旧名も捕まえる |
| R-3（B） | `design-feature`・`review-document` の workflow の「iOS / macOS は `Runtime/<Feature>/`（未移行）」を、4 つの OS とも移行済みに直した |
| R-4（C） | 文字のリテラルの読みが改行を飲み込み、行の番号がずれていた（穴の中の文字列の `'`）。穴を正しく読むことで直り、改行を飲まないようにした。全ソースで改行の数が変わらないことを試しで照らす |
| R-5（C） | `MacLegacyNamespaceUsingCheck.cs` に `using …Runtime.Common;` を足した（`UnityMainThreadDispatcher` があるので名前空間は残る） |
| R-6（C） | `common.md` の、消した逸脱の表に付いていた箇条（「これらを他プラットフォームから使わない」「別課題」）を、経緯の 1 文に直した |
| R-7（C） | holder が読めないときの失敗の文に、holder の GUID を確かめるよう書いた |

## 直さなかったもの

無し。

## 確かめ

- 直しの後の EditMode（Test macOS Profile）: 1862 件中 1861 件が通った（1 件は前からの skip）。`MacMovedFromTests` は自己テスト 12 件を含めて通った
- 直しの前に、新しい `CodeOnly` を Unity 同梱の Roslyn と .NET 8 で単体で組み、package と `Assets` の全 `.cs` に当てた: 改行の数はすべて保たれ、旧名に当たったのは C-2 の 2 つの `cref` だけだった（直した後は 0）
- VM（Dialog 35 項目・Notification NA 34 項目）と build-only は直しの前の `3bce213` で通っている。直しは試し・XML の説明・`Assets/Scripts` の using の 1 行だけ
