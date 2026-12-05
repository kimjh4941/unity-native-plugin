# macOS の C ABI 移行 段 4 の項目 5: 通しの表 v1

親: [段 4 の計画 v1](../designs/2026-12-02-macos-c-abi-stage4-plan-v1.md) の項目 5（企画の 2c の行「backend・Unity の版・アーキテクチャごとの通しの表」）。native-toolkit の dist は `dist/1.15.0/mac` `a9e44211`（Dialog・Share・Clipboard は `b9eabeb2` でも全組みを流し、`a9e44211` で 15 の Mono・26 の IL2CPP を流し直した）。

## 1. 4 機能 × backend × macOS（Unity 6000.4.2f1、arm64、VM のハーネスで期待の全文と照らした）

| 機能 | 15 の Mono | 15 の IL2CPP | 26 の Mono | 26 の IL2CPP | 記録 |
|---|---|---|---|---|---|
| Dialog | 通った | 通った | 通った | 通った | [Dialog の結果](../../../macos/dialog/results/2026-12-02-macos-dialog-cabi-result-v1.md) の V-2。段 4 の改名の後に 15 の Mono で 35 項目（[改名の結果](2026-12-02-macos-c-abi-stage4-rename-result-v1.md)） |
| Share | 通った | 通った | 通った | 通った | [Share の結果](../../../macos/share/results/2026-12-02-macos-share-cabi-result-v1.md) の V-2 |
| Clipboard | 通った | 通った | 通った | 通った | [Clipboard の結果](../../../macos/clipboard/results/2026-12-02-macos-clipboard-cabi-result-v1.md) の V-2 |
| Notification | 通った | 通った（段 4、NA 34 項目） | 通った | 通った | [Notification の結果](../../../macos/notification/results/2026-12-02-macos-notification-cabi-result-v1.md) の V-2。段 4 の改名の後に 15 の Mono で NA 34 項目 |

## 2. 書き出しと署名の形（Unity 6000.4.2f1、arm64）

| 形 | 確かめ | 記録 |
|---|---|---|
| install を入れない設定（`NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL`） | 15・26 × Mono・IL2CPP で起動と 21 項目 | [3-S の結果](2026-12-02-macos-c-abi-3s-switch-result-v1.md) の V-3・V-4 |
| Team の署名 + Hardened Runtime | 15 の Mono（allow-jit あり）・26 の IL2CPP（allow-jit なし）で Dialog・Share・Clipboard の全項目。26 の Mono で allow-jit なしは起動しない（期待どおり） | [3-E の結果](2026-12-02-macos-c-abi-3e-result-v1.md) |
| git の URL で入れた利用者の形（MU-14） | 15・26 で起動して 10 秒動く（`f4a4e21`、4 機能を移す前） | 3-S の結果の V-7。4 機能の入った形は項目 6 |

## 2.1 x86_64（段 4 で足した。`verify_unity_mac.sh --arch x86_64`、Rosetta の下）

書き出しは `OSArchitecture.x64`（Intel だけ）。層 0 で、実行ファイルが x86_64 だけで、`UnityPlayer.dylib`（IL2CPP は `GameAssembly.dylib` も）が x86_64、2 つの framework が x86_64 と arm64 を持つことを照らした。

| 回 | 結果 |
|---|---|
| 15 の Mono、既定の手順（Dialog・Share・Clipboard の全項目） | 通った |
| 26 の IL2CPP、既定の手順 | 通った |
| 15 の Mono・26 の IL2CPP、Notification の NA（1 回目） | 通らなかった。最初の mn-1b で、手伝い役が許可の画面にポインターを載せても Options が出ず時間切れ。権限が決まらないので、後の項目が 1002 で落ちた |
| 15 の Mono、mn-1b だけ（調べるための回） | 通った（許可の画面に答え、authorized）。Rosetta の初回の翻訳の遅れで、手伝い役の待ちが外れた見込み（native-toolkit の見立ても同じ）。ライブラリの不具合ではない |
| 15 の Mono・26 の IL2CPP、Notification の NA（流し直し） | 許可は通った。15 は 34 項目中 33、26 は 34 項目中 32。落ちた mn-30（15）、mn-10・mn-35-check（26）は、どれも手伝い役が 60 秒のうちにバナーを見つけられなかったもので、ライブラリの呼び出しは成功を返した。どの項目も、もう一方の OS では通った（arm64 でも MN-30 が同じ形で 1 度落ち、流し直して通ったことがある）。手伝い役とバナーの時機の揺れと見て、これ以上は流さない |

## 2.2 git の URL で入れた利用者の形（項目 6、MU-14）

使い捨てのプロジェクトを Unity で作り、`git+file://<このリポジトリ>?path=Packages/com.jonghyunkim.nativetoolkit#<401c783 の完全なハッシュ>` で入れた（短いハッシュは Package Manager が断った）。利用者のスクリプトは、1.x の `using`（`Runtime.Common`・`Runtime.Dialog`・`Runtime.Notification`）を残し、新しい名前（`MacDialogButton`・`MacDialogOptions`・`MacIconConfiguration`・`MacNotificationContentPayload`）を使う。最小 15.0、Create Xcode Project、Mono で書き出し、ad-hoc で xcodebuild。

| Unity | コンパイル | 書き出しの口 | xcodebuild・`codesign --verify` | VM の起動 |
|---|---|---|---|---|
| 6000.0.44f1 | 誤り 0 | framework 2 つがリンク 1・Embed 1、`Main.cpp` の install 1 | 通った（新しいプロジェクトの既定は x86_64 と arm64） | 15・26 で 10 秒後も動いていた、クラッシュの記録なし |
| 6000.4.2f1 | 誤り 0 | 同じ | 通った（同じ） | 15 で 10 秒後も動いていた、クラッシュの記録なし |

## 2.3 組み直した dist `6eda1a40` の確かめ直し（2026-12-06）

native-toolkit が `dist/1.15.0/mac` を組み直した（`MacLibrary` は C ABI が使わない Swift API の Clipboard〈completion が nil〉の直し、`MacLibraryCApi` はソースが同じで組み直しただけ、ヘッダーはコメントだけ）。取り込みは `04cfbc4`。2 つの XCFramework の木のハッシュは `6eda1a40` の dist と同じで、コメントを除いたヘッダーと、2 つのバイナリの書き出す記号（`nm -gU`、arm64・x86_64。C ABI は `ntk_` 104 個）は前と同じだった。リリースの照合の macOS の行に足した軽い流し直しの結果:

| 何を | 結果 |
|---|---|
| EditMode（Test macOS Profile） | 1862 件中 1861 件が通った（1 件は前からの skip） |
| VM の 15 の Mono、既定の手順（Dialog・Share・Clipboard の全項目、層 0 を含む） | 門を通った（122 項目） |
| VM の 26 の IL2CPP、既定の手順 | 門を通った（123 項目。26 だけの `ms-14` を含む） |
| git の URL の形（`04cfbc4` の完全なハッシュ、使い捨てのプロジェクト、Mono、ad-hoc）6000.4.2f1・6000.0.44f1 | どちらもコンパイルの誤り 0、framework 2 つがリンク 1・Embed 1、`Main.cpp` の install 1、`codesign --verify` が通った。最後の .app の `MacLibrary.framework`・`MacLibraryCApi.framework` は、どちらも symlink が 3 つ（`<名前> -> Versions/Current/<名前>`、`Resources -> Versions/Current/Resources`、`Versions/Current -> A`）で、`Versions` の外に実体のファイルもフォルダーも無い（`Headers`・`Modules` は Xcode が埋め込む時に外す）。VM の 15 で 10 秒後も動いていて、クラッシュの記録は無かった |

## 3. 足りない組みと、どうするか

| # | 組み | 今 | どうするか |
|---|---|---|---|
| G-1 | Notification の 15 の IL2CPP | **埋めた**（2026-12-02、NA の 4 回・34 項目が期待の全文と一致） | - |
| G-2 | x86_64 | **埋めた（2.1 の表）**。段 4 の前は、どの組みも流していなかった。今の書き出しは arm64 だけ（`NtkMacTest`・`UnityPlayer.dylib`・Mono の dylib は arm64、`MacLibrary`・`MacLibraryCApi` は x86_64 と arm64） | x86_64 だけの Player（OSArchitecture.x64）で書き出し、VM で Rosetta の下で全項目を流す。VM には 15・26 とも Rosetta が入っている（native-toolkit が 2026-11-30 に入れた。native-toolkit の x86_64 の smoke と `--capi` もこれで流している）。`verify_unity_mac.sh --arch x86_64` を足した |
| G-3 | Unity 6000.0（package の最小、`"unity": "6000.0"`） | **埋めた（2.2 の表）**。6000.0.44f1 でコンパイル・書き出し・組み立て・VM の起動が通った。ハーネスの全項目は 6000.4.2f1 だけ | 項目 6（MU-14 の形）を 6000.0.44f1 の使い捨てのプロジェクトで行う: git の URL で入れ、コンパイル・書き出し・xcodebuild・VM の起動。ハーネスの全項目は 6000.4.2f1 だけ |
