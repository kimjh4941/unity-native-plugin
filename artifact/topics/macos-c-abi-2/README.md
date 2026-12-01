# macOS の下の層が C ABI 2.0.0（`MacLibraryCApi`）に置き換わり、ブリッジを P/Invoke に書き直す

- 記録日: 2026-12-01
- 分類: 横断課題（移行）。**機能追加ではない。** clipboard / dialog / notification / share の 4 機能と、macOS のビルドの処理にまたがる
- 発見経緯: native-toolkit の段階 2c の依頼（native-toolkit-1e、2026-12-01）。macOS 2.0.0 で Unity 向けのブリッジ（`unity-mac-native-toolkit-*.xcframework`、`UnityMacPlugin`）を廃し、汎用の C ABI（`mac-native-toolkit-capi-2.0.0.xcframework`、`ntk_*` 104 関数）にする
- 対応方針: 各 Manager の公開 API を保ち、下の層（ブリッジの 44 関数と JSON）だけを C ABI の P/Invoke に置き換える。進め方は [ios-c-abi-2](../ios-c-abi-2/README.md) に倣う。4 機能を一度に切り替える（1.x と 2.0.0 の `MacLibrary.framework` は同じ名前で、同じアプリに入れられない）
- 進捗: **計画書 v2 でレビューを止めた（2026-12-01）**。2 回のレビュー（サブエージェントと Codex）でどちらも A1 が 0。段 0（移す前の基準）は済み。利用者の判断（計画書 6.1）も決まった。**段 1（スパイク）は済み**（[結果](results/2026-12-01-macos-c-abi-stage1-spike-result-v1.md)。形 2 の install でコールドスタートが通り、VM の 15 と 26 で Unity のアプリが起動した）。IL2CPP は C ABI のリンクまで確かめ、起動は 3-S（1.x のブリッジの宣言が IL2CPP のリンクを止めるため）。宣言を固める作業は、native-toolkit がヘッダーを直した dist（12/2 の昼ごろの見込み）を待つ
- ブランチ: `feature/UNT-15`（利用者の判断。準備の `cbdf82c`・`3a337d8` と同じ。リリースは native-toolkit の 1.15.0 のタグの直後。iOS の 1.14.0 と同じ順）
- 相手側: native-toolkit `artifact/topics/macos-c-abi/`（`feature/NTKIT-19`）。問い合わせと進み具合は native-toolkit のセッションへ
- 前段: [macos-c-abi-handoff](../macos-c-abi-handoff/README.md)

## 次にすること（再開の手がかり。区切りごとに書き直す）

最終更新: 2026-12-02 00:00

1. **段 2 のスパイク V-1・V-2（15 の VM）**: テスト用の Player（`<w>/s1/out-sp/build/Release/NtkStage1.app`。Mono、sandbox と `network.server`、`-ntkStep listen -ntkPort <port>` で待ち受ける）と、手伝い役の試作（`Tools~/MacUiTests/`、`SpikeUITests.test_spike`。未コミット）は組めている。次は VM に写して流す: VM を使う前に native-toolkit-1e に時刻を知らせ、`tart list` で動いている VM が無いことを確かめる。手順は `<w>/s1/vm_run.sh` の形（`tart run --no-graphics --no-clipboard`、`tar | ssh`、`open -n`、`xcodebuild build-for-testing` と `test-without-building -only-testing:NtkMacUiTests/SpikeUITests/test_spike`、`TEST_RUNNER_NTK_PORT`・`TEST_RUNNER_NTK_BUNDLE`）。終わったら消して `sync`、`tart stop`
2. 結果で HM-1〜HM-3 を確かめ、V-3・V-4（26 の VM も）へ。結果は `results/` に書く
3. 待っているもの: native-toolkit の組み直した `dist/1.15.0/mac`（12/2 の昼ごろ。段 3-S 以降の宣言を固める作業はそれまで待つ）、VM の共有の排他の仕様（12/2 の朝ごろ。それまでは使う前の知らせと `tart list`）
4. 任された範囲（記憶 `feedback_macos_cabi_autonomy`）: コミット・push・レビューの回数・設計の判断。PR 以降と、この Mac の私物に触れる操作は毎回聞く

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
