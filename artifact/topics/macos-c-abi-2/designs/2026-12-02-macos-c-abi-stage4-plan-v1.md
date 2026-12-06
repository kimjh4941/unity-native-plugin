# macOS の C ABI 移行 段 4 の計画（順番と見積もり）v1

親: [artifact/topics/macos-c-abi-2](../README.md)。段の中身は [2c の計画 v2](2026-12-01-macos-c-abi-2c-plan-design-v2.md) の段の表の 4。段 3・3-E は 2026-12-02 に終わった（4 機能の結果と [3-E の結果](../results/2026-12-02-macos-c-abi-3e-result-v1.md)）。

## 1. 利用者に聞くこと

**Q-1 の答え（2026-12-02）: 1.x のまま**（`identifier` は使わず、マニュアルと移行ガイドに書く）。

| # | 問い | 推す答え | 理由 |
|---|---|---|---|
| Q-1 | `UpdateNotification(identifier, contentJson, …)` は 1.x と同じく `identifier` を使わず、content の `id` の通知を足すか置き換える（Notification の設計 v3 の D-6）。`identifier` の通知を置き換える（`2.0.0` の `update_async` の意味）ように変えるか | **1.x のまま**（移行ガイドに書く）。変えるなら公開の API の振る舞いを変える破壊的変更 | 1.x の利用者のコードが黙って違う通知を消すことになる。変えるなら次の大きな版で |

## 2. 項目と順番

| # | 項目 | 中身 | 見積もり | VM |
|---|---|---|---|---|
| 1 | **JSON Builder 2 つの削除**（MU-8） | `MacClipboardJsonBuilder`・`MacShareJsonBuilder`（とテスト）を消す。`MacNotificationJsonBuilder`・`MacNotificationAuthorizationStatusParser` は残す（Notification の公開 API）。Clipboard の JSON の Parser は `TryParseDetectedValues` だけを残す | 1 時間 | 不要（EditMode） |
| 2 | **接頭辞の無い 9 型の改名**（MU-8、F-14） | `DialogButtonsWrapper`・`DialogButton`・`DialogOptions`・`IconConfiguration`（→ `MacIconConfiguration`、`Runtime/macOS/Dialog/` へ）と、Notification の 5 型（`NotificationContentPayload` ほか）を `Mac` を付けた名前に。`[MovedFrom]` で旧い名前空間と名前を残す。サンプル・ハーネス・テストを替える。破壊的変更（設計 → レビュー → 実装） | 設計とレビュー 2 時間、実装 2〜3 時間 | 1 回（全項目） |
| 3 | **Clipboard の後で出す部品を共通の列に寄せるか**（**寄せないと決めた**: 任された判断、2026-12-02。Clipboard の列は結果ごとに呼び出しの寿命〈`s_lifetime`〉を持ち、終わった寿命の結果を捨て、`Dispatch` でも `s_laterLifetime` で照らす。`MacNextFrameQueue` にはこの約束が無く、別のスレッドからの積み込みと時機の印を持つ。寄せると片方の約束をもう片方に足すことになり、検証済みの Clipboard の D-5〈PlayMode 95 件と VM〉を流し直す割に、利用者に見える違いが無い） | `MacClipboardLaterPump` を `MacNextFrameQueue` に寄せる（Notification の設計 v3 の D-3）。寄せるなら Clipboard の D-5 の試しを流し直す | 1〜2 時間 | 2 の回に含める |
| 4 | **メニュー「Configure Xcode Project」を消す**（MU-1。**消すと決めた**: 利用者、2026-12-02） | 書き出しのフック（`MacXcodeProjectSetup`、いつも動く）が毎回同じことをする。`MacConfigureProjectWindow` と、それだけが使う公開の `MacFrameworkPatcher` を消し、移行ガイドに「書き出し直す」と書く（iOS の段 4 の項目 6 と同じ） | 1 時間 | 不要 |
| 5 | **通しの表**（企画の 2c の行。**済み**: [通しの表](../results/2026-12-02-macos-c-abi-stage4-matrix-v1.md)。x86_64 の口を足した） | backend（Mono・IL2CPP）× Unity の版 × アーキテクチャ（arm64・x86_64）× macOS（15・26）で、どの組みをどこで確かめたかの表。足りない組みを VM で流す | 2〜3 時間 | 数回 |
| 6 | **MU-14 の形の起動**（git の URL で入れた利用者の形。**済み**: 6000.0.44f1 と 6000.4.2f1、通しの表の 2.2） | 使い捨てのアプリで、git の URL で入れた package を書き出し、VM で起動（`--launch-app`。3-S で 1 回済み。2.0.0 の 4 機能が入った今の形でもう 1 回） | 1〜2 時間 | 1 回 |
| 7 | **マニュアルと移行ガイド**（**済み**: manual/1.15.0。レビュー 1 回。docs の公開はリリースの前に） | 動作環境 macOS 15.0、Create Xcode Project、`Main.cpp` の install と `NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL`、Hardened Runtime（3-E の結果の 2 章）、sandbox の user-selected、IL2CPP の linker の flag、既知の差分（4 機能の設計の 3 章と「段 4 に送るもの」）、破壊的変更（1・2、Q-1）。`/write-manual` と `/verify-manual` | 3〜4 時間 | 不要 |
| 8 | **リリースの照合の macOS の行**（**済み**: release の workflow に足した） | `verified_native_toolkit_commit`（今は `a9e44211`）と dist の照合をリリースの手順に足す | 30 分 | 不要 |
| 9 | **この Mac での 1 回の通し**（計画 v2 の 4、R2-3。**済み**: 2026-12-05。macOS Profile のサンプルを書き出し、ad-hoc で組んだアプリを利用者が起動して確かめ、問題なし） | リリースの前に、利用者の環境（macOS 26.7）でサンプルを 1 回動かす。**この Mac でアプリを起動するので、その時に利用者に許可を求める** | 30 分 | - |
| 10 | **native-toolkit への結果の返し**（**済み**: 2026-12-05。利用者が中身を確かめて許可し、native-toolkit-29〈1e の後のセッション〉に送った。1.15.0 のタグに `a9e44211` の dist が入るかと時期、userInfo の空のキーのヘッダーの説明を頼んだ） | 4 機能の記録の要約（外へ出す操作なので、送る前に利用者に聞く） | 30 分 | 不要 |
| 11 | **リリース**（**済み**: 2026-12-06。native-toolkit のタグ `1.15.0` = `4eca7e3f` に対してリリースの照合がすべて通り、docs/1.15.0 を公開し、1.15.0 をリリースした〈PR #35・#36、タグ `1.15.0` = `f9800ea`〉。その前に、組み直した dist `6eda1a40` を取り込んで確かめ直した〈通しの表の 2.3〉） | native-toolkit の 1.15.0 のタグの直後。`/release`（PR・マージ・タグ・リリースは利用者に聞く） | 1 時間 | 不要 |

順番: 1 → 2・3（同じ VM の回で確かめる）→ 4 → 5・6 → 7 → 8 → 9 → 10 → 11。Q-1 の答えは 7 の前に要る。

## 3. 見通し

1〜8 で 14〜19 時間（VM の待ちを含む）。9 以降は利用者の許可と native-toolkit のタグに依る。
