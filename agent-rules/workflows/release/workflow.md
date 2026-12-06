引数: $ARGUMENTS

以下の手順を実行してください。

## ステップ1: 引数解析

`$ARGUMENTS` を解析する:
- `version=X.Y.Z` が含まれていればリリースバージョンとして使用する
- `lang=ja` が含まれていれば日本語、`lang=en` または指定なしは英語に設定する

## ステップ2: インタラクティブ入力

ダイアログで以下を確認する:

1. **リリースバージョン** — ステップ1 で取得済みの場合はスキップ
   - 例: `1.3.0`
   - ステップ1 で取得済みの場合、このステップで確認することは何もないので、ダイアログを出さずに
     ステップ3 へ進む

**マージ方式は選択させない。** ステップ5・ステップ6 とも `--merge`（merge commit）で固定であり、
squash は使用しない。

- 理由: `/commit-msg` で 1 コミットずつ理由を書き込む運用のため、squash するとその記述が
  develop と main の履歴から失われる
- 1.8.0 以前は feature→develop を squash で運用していた。`git log <前タグ>..<タグ>` の件数が
  バージョン間で揃わないのはこのため（1.7.0..1.8.0 は 5 件で、うち UNT-8 の作業は
  `feature: feature/UNT-8 (#21)` の 1 件に潰れている。1.8.0..1.9.0 は 18 件）
- 偽コンフリクトを防いでいるのはステップ6 の `--merge` だけである（ステップ6 参照）。
  ステップ5 を merge commit にすることは履歴の粒度の話であり、コンフリクトとは関係しない

## ステップ3: リリース前チェックリスト

以下を順に確認し、結果を ✅ / ❌ で一覧表示する:

| 項目 | 確認方法 |
|---|---|
| ブランチ | `git branch --show-current` が `feature/` 系であること |
| 未コミット変更 | `git status --porcelain` の出力が空であること |
| Plugins | `Packages/com.jonghyunkim.nativetoolkit/Plugins/` に `Android` `iOS` `macOS` `Windows` ディレクトリが存在すること |
| Windows DLL の整合 | `Packages/com.jonghyunkim.nativetoolkit/Plugins/Windows/VERSION.txt` の `dist_version` を `<dv>`、`release_dll` を `<dll>` として、同梱の `Plugins/Windows/<dll>` の md5 が、native-toolkit のタグ `<dv>` の `dist/<dv>/windows/<dll>` と一致すること（`git -C ../native-toolkit show <dv>:dist/<dv>/windows/<dll> \| md5sum` と `md5sum Plugins/Windows/<dll>` を比べる。`debug_dll` が空でなければそれも）。あわせて `source` がブランチではなくタグ `<dv>` を指していること。タグが無い（native-toolkit が未リリース）なら ❌ |
| Android AAR の整合 | `Packages/com.jonghyunkim.nativetoolkit/Plugins/Android/VERSION.txt` の `dist_version` を `<dv>`、`aars` の各 AAR を `<aar>`、`verified_native_toolkit_commit` を `<verified>` として、次の 3 つがすべて成り立つこと。(1) `git -C ../native-toolkit fetch --tags` の後、`git -C ../native-toolkit rev-parse -q --verify refs/tags/<dv>` が成功する（タグがある）。(2) 同梱の `Plugins/Android/<aar>` の md5 が、`git -C ../native-toolkit show <dv>:dist/<dv>/android/<aar> \| md5sum` と一致する。(3) `git -C ../native-toolkit diff --quiet <verified> <dv> -- ':(glob)dist/<dv>/android/*.aar' ':(glob)dist/<dv>/android/m2/**/*.module'` が 0 で終わる（最後に通しの検証をした native-toolkit と、タグの間で、パッケージが使う AAR と、`AndroidGradleDependencies` が照らす `.module` が変わっていない。`build-*.log`、`include/`、`m2` の `.pom` や checksum の差は見ない）。タグか `verified_native_toolkit_commit` が無ければ ❌。合わなければ、AAR を差し替え、通しの検証（`scripts/verify_unity_android.sh --as-package-user`）をやり直し、`verified_native_toolkit_commit` を書き直す |
| iOS XCFramework の整合 | `Packages/com.jonghyunkim.nativetoolkit/Plugins/iOS/VERSION.txt` の `dist_version` を `<dv>`、`xcframeworks` の各 XCFramework を `<xcf>`、`verified_native_toolkit_commit` を `<verified>` として、次の 3 つがすべて成り立つこと。(1) `git -C ../native-toolkit fetch --tags` の後、`git -C ../native-toolkit rev-parse -q --verify refs/tags/<dv>` が成功する（タグがある）。(2) 同梱の XCFramework の中身が、タグの dist と同じ: `git rev-parse HEAD:Packages/com.jonghyunkim.nativetoolkit/Plugins/iOS/<xcf>` と `git -C ../native-toolkit rev-parse <dv>:dist/<dv>/ios/<xcf>` が同じ（中身が同じなら git の木のハッシュは同じ。`.meta` は XCFramework の外にあるので比べない）。(3) `git -C ../native-toolkit diff --quiet <verified> <dv> -- dist/<dv>/ios` が 0 で終わる（最後に通しの検証をした native-toolkit と、タグの間で iOS の dist が変わっていない）。タグか `verified_native_toolkit_commit` が無ければ ❌。合わなければ、XCFramework を写し直し、通しの検証（`scripts/verify_unity_ios.sh`、`scripts/test_ios_ui.sh`、実機の回、`scripts/verify_unity_ios_git_url.sh`）をやり直し、`verified_native_toolkit_commit` を書き直す（2026-11-22 に追加。1.14.0 で iOS が native-toolkit の dist/1.14.0 に移ったため） |
| macOS XCFramework の整合 | `Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS/VERSION.txt` の `dist_version` を `<dv>`、`xcframeworks` の各 XCFramework を `<xcf>`、`verified_native_toolkit_commit` を `<verified>` として、次の 3 つがすべて成り立つこと。(1) `git -C ../native-toolkit fetch --tags` の後、`git -C ../native-toolkit rev-parse -q --verify refs/tags/<dv>` が成功する（タグがある）。(2) 同梱の XCFramework の中身が、タグの dist と同じ: `git rev-parse HEAD:Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS/<xcf>` と `git -C ../native-toolkit rev-parse <dv>:dist/<dv>/mac/<xcf>` が同じ（framework の symlink も木のハッシュに入る。`.meta` は比べない）。(3) `git -C ../native-toolkit diff --quiet <verified> <dv> -- dist/<dv>/mac` が 0 で終わる（最後に通しの検証をした native-toolkit と、タグの間で macOS の dist が変わっていない）。タグか `verified_native_toolkit_commit` が無ければ ❌。合わなければ、XCFramework を写し直し、通しの検証（`scripts/verify_unity_mac.sh` の 4 機能の全項目を 15・26 と Mono・IL2CPP で、`--launch-app` で git の URL の形）をやり直し、`verified_native_toolkit_commit` を書き直す（2026-12-02 に追加。1.15.0 で macOS が native-toolkit の dist/1.15.0 に移ったため。2026-12-02 の時点で (2) は `a9e44211` の dist と同じ木のハッシュだった。2026-12-05 に、ヘッダーのコメントだけが変わった `ab37b833` の dist に写し直した。バイナリは同じ blob なので、宣言の試しと build-only だけを流し直した。このようにヘッダーのコメントだけが変わったときは、blob とコメントを除いたヘッダーの一致を確かめれば、VM の回は流し直さなくてよい。2026-12-06 に、組み直した `6eda1a40` の dist に写し直した。`MacLibrary` は C ABI が使わない Swift API の経路だけを直し、`MacLibraryCApi` はソースが同じで組み直しただけ。このように C ABI の振る舞いが変わらず、コメントを除いたヘッダーと、2 つのバイナリの書き出す記号（`nm -gU`、arm64・x86_64）が同じときは、通しの検証の代わりに、宣言の試し・build-only・VM の既定の手順を 15 の Mono と 26 の IL2CPP で・git の URL の形（`--launch-app`、最後の .app の framework の symlink も見る）を流し直せばよい） |
| manual | `manual/<version>/` に `*.md` `*.ja.md` `*.ko.md` の各マニュアルが存在すること |
| docs | `docs/<version>/` が存在すること |
| manual 整合 | `./scripts/verify_manual.sh <version>` が停止項目 0 件で終了すること（画像リンク切れ・アンカー切れ・バージョン参照の不一致・docs 未同期を検出する。警告項目は ❌ にしない） |
| package.json バージョン | `Packages/com.jonghyunkim.nativetoolkit/package.json` の `"version"` フィールドが `<version>` と一致すること |
| package.json 内容の鮮度 | `package.json` の `"description"` / `"keywords"` が、`README.md` の `## Features` 見出しに列挙された機能（Dialog / Notification / Share / Clipboard 等）を漏れなく反映していること |
| README と Documentation~ の鮮度 | `README.md`・`README.ja.md`・`README.ko.md` の版の行と、インストールの Git の URL の `#<タグ>` が `<version>` であること。あわせて、この版で変わった OS の説明（冒頭の箇条、「〜から上げる場合」の行）と、`Packages/com.jonghyunkim.nativetoolkit/Documentation~/index.md`・`index.ja.md`・`index.ko.md` の同じ説明・サンプルの手順・例のコード（名前空間と型の名前）が、`manual/<version>/` と食い違っていないこと。食い違いは直してコミットしてから続ける（2026-12-06 に追加。1.15.0 の照合で、README と Documentation~ の macOS の記述が 1.14.0 のまま〈Configure Xcode Project の手順、旧い名前空間と型の名前〉だったのを見つけた） |

- `package.json` のバージョンが異なる場合は自動的に更新し、コミットしてから続行する
- README の版の行と Git の URL の `#<タグ>` が `<version>` と異なる場合は、自動で直し、コミットしてから続行する
- `package.json` の `description` / `keywords` が `README.md` の機能一覧と食い違う場合（新機能追加時にこれらの更新が漏れているケースが多い）は自動修正せず、不足している機能名を提示してユーザーに更新するか確認する

**manual 整合が ❌ の場合は、続行前に内訳を提示する。**
`./scripts/verify_manual.sh <前バージョン>` も実行して差分を取り、今回のリリースで作り込んだものか、前バージョンから引き継いだものかを区別して示す。
docs 未同期だけであれば `./scripts/publish_docs.sh <version>` の実行漏れなので、その場で解消してよい。
詳細は `agent-rules/workflows/verify-manual/workflow.md` を参照する。

- ❌ が1件でもある場合はユーザーに「チェックに未通過の項目があります。続行しますか？」を確認する:
  - 続行する: 次へ
  - キャンセル: 終了

## ステップ4: リリースノート生成

1. `git fetch origin --tags` の後、`git log <前回タグ>..HEAD --oneline` を実行して
   コミット一覧を取得する
   - 基点は前回タグ。ステップ6・7 により前回タグ = 前回の `origin/main` なので
     `origin/main..HEAD` でも同じ結果になる（1.10.0 と当時の origin/main はいずれも `0ace335`）
   - **ローカル `main` は使わない。** リリース作業で更新しないため置き去りになり、
     件数が黙って膨らむ。1.11.0 で 224 件と出た（正しくは 71 件）。タグなら手元に無ければ
     `unknown revision` で止まるが、ローカル `main` は誤った数字を普通に返す
   - develop に他の feature が既に入っている場合、feature ブランチの `HEAD` では
     取りこぼす。ステップ5 の後に `origin/develop` を対象にする
2. conventional commits の type 別に分類する:
   - `feat` → Features
   - `fix` → Fixes
   - `docs` → Documentation
   - `chore` / `refactor` / その他 → Chores
3. 以下のフォーマットで Markdown を生成する:

```
## [X.Y.Z] - YYYY-MM-DD

### Breaking Changes
- ...

### Features
- ...

### Fixes
- ...

### Documentation
- ...

### Chores
- ...
```

- 該当するコミットがないセクションは省略する
- 日付は今日の日付を使用する
- **Breaking Changes は、次のどちらかに当たるとき必須**（当たらなければ節ごと省く）:
  - 英語の `manual/<version>/*.md` のどれかに、`Changes in <version>` で始まる見出しがある
  - この版のコミットの件名に `!` がある（`<type>(<scope>)!: <subject>`。Conventional Commits の破壊的変更の印）
  - 中身は、移行の節の要約と、各機能のページの移行の節へのリンク。リンクは GitHub Release の本文から届くよう、タグの `docs/<version>/<page>.md#<anchor>` を指す絶対 URL にする（相対リンクや `#anchor` だけでは届かない）

4. 生成内容を表示し、「このリリースノートで進めますか？」を確認する:
   - 進める: 次へ
   - 修正する: 修正内容をテキスト入力で受け付け、内容を更新して再確認
   - キャンセル: 終了

## ステップ5: feature → develop PR を作成する

1. `gh pr create --base develop --title "feature: <現在のブランチ名>" --body "<ステップ4のリリースノート>"` を実行する
2. PR URL を表示する
3. 「PR をマージしますか？」を確認する:
   - マージする: `gh pr merge <PR番号> --merge --delete-branch` を実行する
     （`--squash` は使用しない。ステップ2 参照）
   - あとで手動でマージする: PR URL を表示して終了

## ステップ6: develop → main PR を作成する

（ステップ5 でマージした場合のみ実行）

- **マージ方式は必ず `--merge`（merge commit）を使用する。squash は使用しない**
  - 理由: develop→main を squash すると、main 側のコミットが develop の履歴と親子関係を持たなくなる
    - 次回リリース時に `git merge-base develop main` が実際より古いコミットまで遡ってしまい、develop 側で既に取り込み済みの変更が「両側で別々に変更された」と誤認されて偽コンフリクトが発生する
    - `--merge` ならマージコミットの第 2 親が develop の先端になるため、`git merge-base` が正しい位置を指す
  - **偽コンフリクトを防いでいるのはこのステップだけである。** ステップ5 も merge commit だが、
    それは履歴の粒度のためであって、コンフリクト対策ではない
- `--delete-branch` は付けない（`develop` は残す必要がある）
- ステップ5 の `--delete-branch` により feature ブランチは remote から削除される。
  ローカルに残る `origin/feature/*` は古い remote-tracking ref なので、`git fetch --prune` で消える
  （`git branch -r` だけを見て「削除されていない」と誤認しないこと）

1. `git fetch origin && git checkout develop && git pull origin develop` を実行する
2. `gh pr create --base main --title "Release v<version>" --body "<ステップ4のリリースノート>"` を実行する
3. PR URL を表示する
4. 「develop → main PR をマージしますか？」を確認する:
   - マージする: `gh pr merge <PR番号> --merge` を実行する
     - コンフリクトが発生した場合:
       - `gh pr checkout <PR番号> && git fetch origin main` を実行する
       - コンフリクトファイルについて、`origin/main` 側の blob ハッシュが develop の過去コミット（前回リリース時点など）の blob ハッシュと一致するか確認する（squash-merge 由来の偽コンフリクトである可能性が高いため）
       - 一致する場合: `git merge -X ours origin/main` で develop 側の内容を採用してマージし、push する
       - 一致しない場合（真のコンフリクト）: 内容を確認しユーザーに解決方針を確認する
   - あとで手動でマージする: PR URL を表示し、「手動マージ後にタグ・GitHub Release を作成しますか？」を確認する
     - 作成する: ステップ7 へ
     - スキップ: 終了

## ステップ7: タグを打って GitHub Release を作成する

（ステップ6 で main へマージした、またはユーザーが手動マージ後に続行を選択した場合のみ実行）

1. `git checkout main && git pull origin main` を実行する
2. `git tag <version>` を実行する
3. `git push origin <version>` を実行する
4. `gh release create <version> --title "<version>" --notes "<ステップ4のリリースノート>"` を実行する
5. Release URL を表示して終了する
