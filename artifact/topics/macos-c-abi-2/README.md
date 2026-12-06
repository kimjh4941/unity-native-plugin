# macOS の下の層が C ABI 2.0.0（`MacLibraryCApi`）に置き換わり、ブリッジを P/Invoke に書き直す

- 記録日: 2026-12-01
- 分類: 横断課題（移行）。**機能追加ではない。** clipboard / dialog / notification / share の 4 機能と、macOS のビルドの処理にまたがる
- 発見経緯: native-toolkit の段階 2c の依頼（native-toolkit-1e、2026-12-01）。macOS 2.0.0 で Unity 向けのブリッジ（`unity-mac-native-toolkit-*.xcframework`、`UnityMacPlugin`）を廃し、汎用の C ABI（`mac-native-toolkit-capi-2.0.0.xcframework`、`ntk_*` 104 関数）にする
- 対応方針: 各 Manager の公開 API を保ち、下の層（ブリッジの 44 関数と JSON）だけを C ABI の P/Invoke に置き換える。進め方は [ios-c-abi-2](../ios-c-abi-2/README.md) に倣う。4 機能を一度に切り替える（1.x と 2.0.0 の `MacLibrary.framework` は同じ名前で、同じアプリに入れられない）
- 進捗: **完了。1.15.0 をリリースした（2026-12-06、PR #35〈feature → develop〉・#36〈develop → main〉、タグ `1.15.0` = `f9800ea`、[GitHub Release](https://github.com/kimjh4941/unity-native-plugin/releases/tag/1.15.0)）**。段 0〜段 4 の項目 1〜11 が済み、リリースの前の照合がすべて通った（native-toolkit のタグ `1.15.0` = `4eca7e3f`。同梱の 2 つの XCFramework の木のハッシュがタグの dist と同じで、確かめた `6eda1a40` からタグまで dist が変わっていない）。4 機能とも C ABI 2.0.0 で動き、macOS 15・26 × Mono・IL2CPP の VM のハーネスで期待の全文と照らした（[通しの表](results/2026-12-02-macos-c-abi-stage4-matrix-v1.md)）。2026-12-01 の時点の要約: 計画書 v2 でレビューを止め、段 1（スパイク）で形 2 の install とコールドスタートを確かめた
- ブランチ: `feature/UNT-15`（利用者の判断。準備の `cbdf82c`・`3a337d8` と同じ。リリースは native-toolkit の 1.15.0 のタグの直後。iOS の 1.14.0 と同じ順）
- 相手側: native-toolkit `artifact/topics/macos-c-abi/`（`feature/NTKIT-19`）。問い合わせと進み具合は native-toolkit のセッションへ
- 前段: [macos-c-abi-handoff](../macos-c-abi-handoff/README.md)

## 次にすること（再開の手がかり。区切りごとに書き直す）

最終更新: 2026-12-06（1.15.0 のリリースの後。このトピックはこれで閉じる）

1. **段 4 は項目 1〜11 が済んだ**（[段 4 の計画 v1](designs/2026-12-02-macos-c-abi-stage4-plan-v1.md) の表）。改名（[結果](results/2026-12-02-macos-c-abi-stage4-rename-result-v1.md)）、通しの表（[結果](results/2026-12-02-macos-c-abi-stage4-matrix-v1.md)。x86_64・Unity 6000.0.44f1・組み直した dist の確かめ直しを足した）、マニュアル 1.15.0（docs/1.15.0 も公開した）、リリースの照合の macOS の行、利用者のこの Mac での確かめ（項目 9）、native-toolkit への要約（項目 10。送った文とその後のやり取りは [native-toolkit とのやり取り](results/2026-12-05-macos-c-abi-native-toolkit-reports-v1.md)）。項目 11 で、リリースの照合を native-toolkit のタグ `1.15.0`（`4eca7e3f`）に対して流し、すべて通り、1.15.0 をリリースした（タグ `1.15.0` = `f9800ea`。native-toolkit-29 にも知らせた）。README・package.json の説明・Documentation~ の macOS の記述も 1.15.0 に直した（`98ac959`）。native-toolkit の dist は `6eda1a40`（`a9e44211` で通しの検証をし、`ab37b833` はヘッダーのコメントだけ、`6eda1a40` は C ABI が使わない Swift API の直しと組み直し。確かめ方はリリースの照合の macOS の行と `Plugins/macOS/VERSION.txt`）。git の URL で入れた形を確かめるスクリプトは [probe-mu14](probe-mu14/mu14.sh)
   - **次の版へ持ち越すもの**: (a) `MacClipboardLaterPump` を `MacNextFrameQueue` に寄せるかは「寄せない」と決めた（計画の項目 3）。(b) Notification の Rosetta の下の 3 項目は、手伝い役がバナーを 60 秒のうちに見つけられなかったもの（通しの表の 2.1）。手伝い役の待ちを直すなら、そこから。(c) ハーネスの全項目は Unity 6000.4.2f1 だけで、6000.0.44f1 はコンパイル・書き出し・組み立て・起動まで（通しの表の G-3）。(d) ハーネス（`Assets/NativeToolkitMacHarness`、package の外）の 1.x の側が残っている: `MacHarnessBuild` は `NTK_MAC_CABI_2_DIALOG`・`_SHARE`・`_CLIPBOARD`・`_NOTIFICATION` をいつも付けるので、その `#else`（1.x の手順）と、1.x の GC の不具合を避ける `WithoutGc`（`MacHarnessSteps.cs`。1.x の `dialog-*` の手順だけが使う）はもう組まれない。片付けるなら、この 4 つの define と `#else` を外し、VM の回を 1 度流す
2. **1.x の既知の不具合 2 つ**（段 3-R に書く。結果のファイルの表。**どちらも 2.0.0 では直った**）: (a) このリポジトリの `MacDialogManager` が参照を持たないクロージャーの delegate をネイティブに渡し、ダイアログを開いている間に GC が走ると結果が失われる（利用者に報告済み。1.x を直すかは利用者の判断）。ハーネスのダイアログの手順は段 3 で Dialog を移すまで GC を止めて流す（`WithoutGc`、移したら外す）。(b) native-toolkit の UnityMacPlugin の `showFileDialog` などが message の NULL で落ちる（native-toolkit は 1.x を直さない。2.0.0 は NULL を「message なし」）
3. VM は共有の排他（`~/.tart/ntk-vm.lock`）をスクリプトが持つ。native-toolkit が持っている間は待つ（`python3 scripts/ntk_vm_lock.py status`）。使う前と後の知らせも続ける
4. native-toolkit の dist の移り変わり: `b9eabeb2`（段 3-S で宣言を固めた）→ `a9e44211`（通しの検証）→ `ab37b833`（ヘッダーのコメントだけ）→ `6eda1a40`（2026-12-06。`MacLibrary` の Swift API の Clipboard の直しと、`MacLibraryCApi` の組み直し。記号とコメントを除いたヘッダーは同じ）
5. 任された範囲（記憶 `feedback_macos_cabi_autonomy`）: コミット・push・レビューの回数・設計の判断。PR 以降と、この Mac の私物に触れる操作は毎回聞く
6. 設計 v3 から変えたところ（[結果](results/2026-12-02-macos-vm-harness-stage2-result-v1.md)と[実装レビューの対応](reviews/2026-12-02-macos-vm-harness-implementation-review-v1-response.md)にも）: 行のプロトコルは `Assets/NativeToolkitMacHarness/Runtime`、設定のファイルは `ntk-test-config.txt`、試しの命令 `ping`・`fault drop-next`、`alert-tap` は本文とボタンの 2 つ、`banner-click` は title・subtitle・body、許可の手順は `permission-before-allow`・`permission-after`（`permission-before-*` があればホストがリセット）、IL2CPP は段 3-S まで流さない、書き出しの後に `Plugins/macOS` を戻す、Player は `-logFile` で container に log を書く

`<w>` は `$HOME/Desktop/ntk-macos-1a9-probe`（どちらのリポジトリにも入れない作業の場所）。

## 参照（native-toolkit `artifact/topics/macos-c-abi/`）

| 見るもの | 場所 |
|---|---|
| こちらに渡す範囲、OS ごとに違う宣言 | `designs/2026-11-29-macos-c-abi-c-abi-design-part2.md` 16 章 |
| ブリッジの 44 関数と C ABI の対応 | 同 8.3 |
| エラーの番号 | 同 11 章 |
| ヘッダーの宣言 | 同 付録 A、`dist/1.15.0/mac/include/NativeToolkitC/` |
| 完了と release の契約、Unity への申し送り | `designs/2026-11-30-macos-c-abi-c-abi-design-part1.md` 1.4・5.7・10 章 |
| 2b の記録（配布物と smoke） | `results/2026-11-30-macos-c-abi-stage2-working-notes.md` 13・15 章 |

## 設計書

- [designs/2026-12-01-macos-vm-test-harness-design-v3.md](designs/2026-12-01-macos-vm-test-harness-design-v3.md): 段 2 の VM で Player のテストを流す仕組みと、VM の中の UI の手伝い役（HM-1〜HM-8、V-1〜V-12）。レビュー 2 回（2 人とも 2 回目で A1 が 0）で止め、中心の B を直した版。v1・v2 とレビュー 4 つは同じフォルダー
- 利用者の判断の見直し（2026-12-01）: 1.x の記録を 4 機能とも取る（計画書 6.2、段 3-R）

- [designs/2026-12-01-macos-c-abi-2c-plan-design-v2.md](designs/2026-12-01-macos-c-abi-2c-plan-design-v2.md): 進め方と移行全体で決めること（MU-1〜MU-14、段 0〜4）。v1 からの変更は 0 章、残件は 7・8 章
- レビュー: [v1 サブエージェント](reviews/2026-12-01-macos-c-abi-2c-plan-design-review-v1-subagent.md)、[v1 Codex](reviews/2026-12-01-macos-c-abi-2c-plan-design-review-v1-codex.md)、[v2 サブエージェント](reviews/2026-12-01-macos-c-abi-2c-plan-design-review-v2-subagent.md)、[v2 Codex](reviews/2026-12-01-macos-c-abi-2c-plan-design-review-v2-codex.md)

## 記録

### 段 0: 移す前の基準（2026-12-01、`994892d`）

| 基準 | 結果 |
|---|---|
| EditMode | 1607 件中 1606 件成功、失敗 0、skip 1（`3a337d8` の時点。その後はドキュメントだけ） |
| Editor の PlayMode（macOS Profile） | 374 件すべて成功 |
| macOS の書き出し（1.3.0、Mono、release、macOS Profile、`NATIVE_TOOLKIT_DIST_ROOT` で本物の dist） | 成功。`PostBuildProcessor` が 1.3.0 を埋め込み、symlink を 9 本作り直した |
| xcodebuild（Xcode 26.6、ad-hoc） | 成功。`.app` 全体で `codesign --verify --deep --strict` が通る |

写しのプロジェクトの隣に `native-toolkit` が無いと、`PreBuildProcessor` は「VERSION.txt names … which is not in …」で止まる（版の固定のとおり）。
