# macOS の C ABI 移行の段 3-S（切り替え）の結果 v1

## 基本情報

| 項目 | 内容 |
|---|---|
| 設計 | [3-S の設計 v3](../designs/2026-12-02-macos-c-abi-3s-switch-design-v3.md) |
| native-toolkit | `dist/1.15.0/mac`（`b9eabeb2bf371f5aea01011bf7eebf745d4f797e`、`feature/NTKIT-19`） |
| コミット | `8f2d122`（前のコミット: 口の純粋な関数・テスト・スクリプトの `--backend`/`--profile`・SkipInstall の Profile）、`f74c626`（3-S 本体）、`db6ae34`（install の delegate の名前）、`f4a4e21`（il2cpp の道の引用・`PreBuildProcessor`）、`468ff79`（`--launch-app`） |
| 環境 | Unity 6000.4.2f1、Xcode 26.6、VM の macOS 15 と 26 |

## 1. 確かめの結果

| # | 結果 | 中身 |
|---|---|---|
| V-1 | 通った | macOS Profile の EditMode 1680 件のうち 1679 件が通過、失敗 0（残る 1 件は Windows の項目で、この環境では飛ばされる）。足したテスト: `MacCApiDeclarationTests` 8、`MacMinimumVersionCheckTests` 12、`MacNotificationPendingQueueTests` 3、`MacMainCppPatchTests` 6、`MacXcodeProjectPlanTests` 10、`MacXcframeworkPinTests` 9。iOS Profile は 1680/1681（`MacCApiDeclarationTests` も通る）、Android Profile は Mac の 5 クラスで 39/39 |
| V-2 | 通った | Mono と IL2CPP の書き出しと xcodebuild。口のログはどれも framework 2 つがリンク 1・Embed 1、`Main.cpp` 1、IL2CPP は il2cpp の呼び出し 1・`--linker-flags` 1。IL2CPP は**アプリの scheme だけで組めた**（`GameAssembly` は依存として組まれ、段 1 の `.o.tmp` は出ない。R2-3）。`GameAssembly.dylib` は **arm64 だけ、`LC_RPATH` なし**で、VM で C ABI を解いて動く（native-toolkit の G-7 を本物の 2.0.0 で確かめ直した）。空白を含む道の書き出しは、最初は**落ちた**（2 章） |
| V-3 | 通った | 15 と 26 のそれぞれで、Mono、IL2CPP、入れない設定の 3 回。全 21 項目（`ping`・`cabi-version`・`cabi-install`・4 機能の `unavailable`・C# の確かめの 14 項目）。`ntk_version` は `0x020000`。MD-25 の文は 1.x と同じ |
| V-4 | 通った | `Test macOS SkipInstall Profile` で書き出すと `Main.cpp` の塊は 0。VM で `cabi-install` は `delegate=<none>`。同じ出力先に macOS Profile で Append すると塊は 1 に戻る（IL2CPP） |
| V-5 | 通った（直した後） | 最小 14.0 は 15.0 の文で止まり、設定は元に戻った。Create Xcode Project を切ると止まる。ただし最初は、止まった後も `PreBuildProcessor` が写していた（2 章） |
| V-6 | 通った | 同じ出力先への Append を 2 回しても、塊・framework・`--linker-flags` はどれも 1 |
| V-7 | 通った | 使い捨てのプロジェクトに `git+file://…?path=Packages/com.jonghyunkim.nativetoolkit#f4a4e21` で入れた。コンパイルの誤りは 0、書き出しの framework は symlink が各 5 本、`Main.cpp` 1、ad-hoc の xcodebuild と `codesign --verify` が通った。VM の 15 と 26 で起動し、10 秒後も動いていて、クラッシュの記録は無かった |
| V-8 | 通った | iOS・Android の Profile の EditMode（V-1）。Windows の処理には触れていない |
| V-9 | 通った | 1.x で書き出したプロジェクトに、メニューの処理（`MacFrameworkPatcher.Apply`）を当てると、`still references native-toolkit 1.x` で止まり、pbxproj は変わらなかった |

## 2. 設計と違ったこと

| 何 | 起きたこと | 直し |
|---|---|---|
| install の delegate のクラス名（R-16） | `object_getClassName` が返すのは、名前を崩した形（`_TtC10MacLibrary25NotificationDelegateProxy`）ではなく `MacLibrary.NotificationDelegateProxy` | 期待の名前を直した（`db6ae34`）。native-toolkit-1e に知らせた |
| il2cpp の `--linker-flags` と空白 | il2cpp は `--linker-flags` の値を空白で分ける。書き出し先の道に空白があると、C ABI の道が分かれてリンクが落ちた（V-2） | 値の中で道を単引用符で囲む（`--linker-flags="'$PROJECT_DIR/…'"`）。古い形の flag は Append のときに取り替える（`f4a4e21`）。空白の道で IL2CPP が組めることと、空白の無い道の VM の起動を確かめ直した |
| Create Xcode Project を切ったとき（V-5） | Unity 6000.4 は、ある preprocess が `BuildFailedException` を投げた後も、後の preprocess を呼ぶ。`PreBuildProcessor`（開発用の build steps）が dist から 11 個のファイルを写した（中身は同じ） | `PreBuildProcessor` の macOS の写しが、自分で Create Xcode Project を見て何もしない（`f4a4e21`）。利用者には `PreBuildProcessor` が無いので影響は無い |

## 3. 確かめなかったこと・後へ送るもの

- 最小 macOS の確かめは、上書きを持つ macOS Profile で流した（`PlayerSettings.macOS.targetOSVersion` は Profile の上書きを読む）。Profile を持たない形は `MacMinimumVersionCheck.Check` の EditMode のテストだけ
- `Test macOS Profile`（定義なし）そのものは流していない。それに入れない設定を足した `Test macOS SkipInstall Profile` で、build steps 無し（commit した framework をそのまま使う形）を確かめた
- IL2CPP の書き出しが arm64 だけなのは、Profile の `platformArchitecture` によるのかを見ていない。段 4 の移行の注に書く（設計 v3 の 5 章、R2-4）
- 段 2 の既定の手順（`dialog-alert-*`・`share-picker-escape`・`permission-before-allow`・コールドスタート）は、各機能を移す段 3 で戻す

## 4. 次

段 3 の Dialog（機能ごとの設計 → 実装 → 3-R の表の 2.0.0 の期待で VM）。
