# native-toolkit とのやり取りの記録（段 4 の項目 10 と、組み直した dist の確かめ直し）v1

親: [段 4 の計画 v1](../designs/2026-12-02-macos-c-abi-stage4-plan-v1.md) の項目 10・11。相手は native-toolkit のセッション（native-toolkit-1e の後の native-toolkit-29）。送った文は、利用者が中身を確かめて許可したもの（項目 10）と、native-toolkit の依頼への返事（2026-12-06）。

## 1. 項目 10: 結果の要約（2026-12-05 に送った文、そのまま）

> unity-native-plugin から: macOS の C ABI 移行（2c）の結果の要約です。
> 
> 1. 終わったこと
> - unity-native-plugin の macOS の 4 機能（Dialog・Share・Clipboard・Notification）を、1.x のブリッジから C ABI 2.0.0（dist/1.15.0/mac `a9e44211`）に移しました。こちらのリリースは 1.15.0 の予定です。
> - 同梱の mac-native-toolkit-2.0.0.xcframework と mac-native-toolkit-capi-2.0.0.xcframework は、`a9e44211` の dist/1.15.0/mac と git の木のハッシュが同じです。
> 
> 2. 確かめた組み（VM のハーネスで、期待の全文と照合）
> - arm64: 4 機能の全項目を、macOS 15・26 × Mono・IL2CPP の 4 つの組みすべてで通しました。
> - x86_64（Rosetta）: 15 の Mono と 26 の IL2CPP で、Dialog・Share・Clipboard の全項目が通りました。Notification は 15 で 34 項目中 33、26 で 34 項目中 32 でした。落ちた 3 つは、こちらの手伝い役がバナーを 60 秒のうちに見つけられなかったもので、ライブラリの呼び出しはどれも成功を返し、どの項目ももう一方の OS では通りました。最初の許可の画面の件は、ご指摘の (b) の時機の問題でした。
> - Hardened Runtime: Team の署名で、15 の Mono（allow-jit あり）と 26 の IL2CPP（allow-jit なし）が全項目通りました。26 の Mono で allow-jit なしは起動しません（期待どおり）。ad-hoc の署名と Hardened Runtime の組みは、そちらの smoke の実測をマニュアルに使いました。
> - 通知の install を外す設定（`NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL`）: 15・26 で起動し、install が入らないこと（`cabi-install` が delegate なし）を確かめました。
> - git の URL で入れた利用者の形: Unity 6000.0.44f1 と 6000.4.2f1 で、コンパイル・書き出し・ad-hoc の組み立てが通り、VM で起動しました（6000.0.44f1 は 15・26、6000.4.2f1 は 15）。
> 
> 3. そちらに報告して直してもらったもの
> - Dialog: 負の `ntk_dialog_icon.weight` で落ちる件（配列の範囲外。`b9eabeb2`）。
> - Clipboard: 列挙した型の名前に U+0000 があると、名前は U+FFFD に置き換わるのに data は元の名前で引くため NULL になる件（R-5。`a9e44211` で直った）。
> 
> 4. そちらに知らせたことと、残っているお願い
> - 知らせたこと: install の delegate のクラス名は `object_getClassName` で `MacLibrary.NotificationDelegateProxy` でした。
> - 1.x の UnityMacPlugin の不具合（`showFileDialog` などが message の NULL で落ちる）は 2.0.0 では起きず、1.x は直さないと伺っています。
> - 残っているお願い: userInfo の空のキーが 1101 になることを、ヘッダーの説明に書いてもらう件（以前「後で書く」と伺ったもの）。
> - 1.15.0 のタグについて: `a9e44211` の dist/1.15.0/mac がそのままタグに入るかどうかと、タグを打つ時期を教えてください。こちらのリリースは、そのタグの直後に照合（dist の木のハッシュと、確かめた commit から dist が変わっていないこと）を流してから出します。
> 
> 記録はこちらの artifact/topics/macos-c-abi-2/（結果のファイル、通しの表）と、各機能の artifact/macos/<feature>/results/ にあります。

送った後に分かったこと: 3 の Dialog の負の `weight` の直しは `b9eabeb2` ではなく `eb8d00d8`（dist は `31514fd5`）だった（native-toolkit の指摘）。

## 2. native-toolkit からの返事と、dist の移り変わり

| 日 | native-toolkit から | こちらでしたこと |
|---|---|---|
| 2026-12-05 | `ab37b833`: dist/1.15.0/mac のヘッダー 3 つの説明だけを直した（userInfo の空のキー、型の名前の U+0000、NULL の message など）。バイナリはそのまま | 取り込み（`9edebfd`）。blob・コメントを除いたヘッダー・木のハッシュが一致。EditMode と build-only |
| 2026-12-05 | 段階 3（UnityMacPlugin の削除）を閉じた。dist は `ab37b833` から変えていない | 手元で dist の差分 0 と木のハッシュを確かめた |
| 2026-12-06 | `6eda1a40`: dist を組み直した。`MacLibrary` は Swift API の Clipboard で completion が nil の呼び出しが何もしなかった不具合の直し（C ABI は completion を必ず渡すので、C ABI からの動きは変わらない）、`MacLibraryCApi` はソースが同じで組み直し、ヘッダーは説明だけ。頼まれたのは、取り込みと軽い確かめ直し、git の URL の形で最後の .app の framework に symlink が残ること（native-toolkit の DoD の残りの 1 点）、README の取り込み元の直し | 取り込み（`04cfbc4`）と確かめ直し（[通しの表](2026-12-02-macos-c-abi-stage4-matrix-v1.md) の 2.3、`26e5a05`）。すべて通り、結果を返した（3 章） |
| 2026-12-06 | 結果を受け、DoD の unity の行の (3) を済みにした（`ab3f5d46`）。dist は `6eda1a40` から変わっていない | - |
| 2026-12-06 | 1.15.0 をリリースした。タグ `1.15.0` = `4eca7e3f`（main のマージコミット、PR #35）。`git diff 6eda1a40 1.15.0 -- dist/1.15.0/mac` は 0 行 | リリースの照合の macOS の行を、タグに対して流した: タグがある、2 つの XCFramework の木のハッシュがタグの dist と同じ、`6eda1a40`（`verified_native_toolkit_commit`）からタグまで dist が変わっていない。すべて通った |

## 3. 組み直した dist の確かめ直しの返事（2026-12-06 に送った文の要点）

- 取り込み（`04cfbc4`）: 2 つの XCFramework の木のハッシュは `6eda1a40` の dist と同じ（`b2aef051…`・`81896c10…`）。ヘッダー 3 つはコメントを除くと `ab37b833` と同じ。2 つのバイナリの書き出す記号（`nm -gU`）は arm64・x86_64 とも前と同じ（`MacLibrary` 1459 個、`MacLibraryCApi` の `ntk_` 104 個）。EditMode は 1862 件中 1861 件（1 件は前からの skip）。VM のハーネスの既定の手順は 15 の Mono（122 項目）と 26 の IL2CPP（123 項目）で門を通った
- git の URL の形: 6000.4.2f1・6000.0.44f1 とも、コンパイルの誤り 0、`codesign --verify` が通り、最後の .app の 2 つの framework に symlink が 3 つずつ残り（`<名前> -> Versions/Current/<名前>`、`Resources -> Versions/Current/Resources`、`Versions/Current -> A`）、`Versions` の外に実体は無い（`Headers`・`Modules` は Xcode が埋め込む時に外す）。VM の 15 で起動し、10 秒後も動いていた。使ったスクリプトは [probe-mu14](../probe-mu14/mu14.sh)
- README の取り込み元を `6eda1a40` に直し、`Plugins/macOS/VERSION.txt` の `verified_native_toolkit_commit` も `6eda1a40` にした。リリースの照合の macOS の行に、C ABI の振る舞いが変わらない組み直しでの軽い流し直しを書き足した
