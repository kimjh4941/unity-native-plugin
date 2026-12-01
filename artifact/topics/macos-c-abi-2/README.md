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

最終更新: 2026-12-02 06:10

1. **段 2・3-0・3-R は終わった**。段 3-R: 4 機能の項目の表（Dialog [v3](../../macos/dialog/designs/2026-12-02-macos-dialog-vm-test-plan-v3.md)・Share [v4](../../macos/share/designs/2026-12-02-macos-share-vm-test-plan-v4.md)・Clipboard [v4](../../macos/clipboard/designs/2026-12-02-macos-clipboard-vm-test-plan-v4.md)・Notification [v3](../../macos/notification/designs/2026-12-02-macos-notification-vm-test-plan-v3.md)）を決め、手伝い役の命令（`4883da1`・`c3640cf`）と Player の手順（`MacHarnessSteps.<Feature>.cs`）を足し、**1.x を 15 と 26 の VM で記録した**（各表の「1.x の記録」の章。`4363802`・`15239a7`）。15 と 26 は全機能で同じ結果。予想と違ったのは、Dialog の K-1 が GC の時機に依ること、アラートが開いたピッカーを閉じること（MS-11e）、`CancelAllNotifications` が予約だけを消すこと、欄なしの calendar の trigger が受け付けられて予約に載らないこと。**段 3-S の設計は [v3](designs/2026-12-02-macos-c-abi-3s-switch-design-v3.md) でレビューを止めた**（v1 はサブエージェントと Codex、v2 の差分はサブエージェントだけで A1 0。Codex は利用上限で v2 を書けなかった）。**次は 3-S の実装**（設計 v3 の 3 章の順。計画書 v2 の MU-10: `VERSION.txt` を `dist_version: 1.15.0` と 2.0.0 の 2 つの xcframework に、ブリッジの `DllImport` と `PostBuildProcessor` の macOS の部分を消し、4 機能を「使えない」に落とし、MU-1 の口・MU-2 の install・MU-3 の IL2CPP・MU-5 の最小 15.0・MU-12 の照合を入れる。段 1 のスパイクの `MacMainCppPatch.cs`・`MacXcodeProjectSetup.cs` を製品にする）。宣言は `dist/1.15.0/mac` `b9eabeb2` のヘッダーから（native-toolkit の 2026-12-02 の差分の表も）。3-S の後、ハーネスの各表の項目の期待を「使えない」に替え、機能を移すたびに 2.0.0 の期待に戻す
2. **1.x の既知の不具合 2 つ**（段 3-R に書く。結果のファイルの表）: (a) このリポジトリの `MacDialogManager` が参照を持たないクロージャーの delegate をネイティブに渡し、ダイアログを開いている間に GC が走ると結果が失われる（利用者に報告済み。1.x を直すかは利用者の判断）。ハーネスのダイアログの手順は段 3 で Dialog を移すまで GC を止めて流す（`WithoutGc`、移したら外す）。(b) native-toolkit の UnityMacPlugin の `showFileDialog` などが message の NULL で落ちる（native-toolkit は 1.x を直さない。2.0.0 は NULL を「message なし」）
3. VM は共有の排他（`~/.tart/ntk-vm.lock`）をスクリプトが持つ。native-toolkit が持っている間は待つ（`python3 scripts/ntk_vm_lock.py status`）。使う前と後の知らせも続ける
4. **組み直した dist が届いた**: native-toolkit `dist/1.15.0/mac` は `b9eabeb2`（`feature/NTKIT-19`）。ヘッダーの値・型・名前と振る舞いの差分の表は native-toolkit-1e の 2026-12-02 01:00 ごろの知らせと、第 2 部の 16 章・17.5・17.6・付録 A。段 3-S で `Mac*CApi` の宣言と照合のテスト（MU-12）に入れる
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
