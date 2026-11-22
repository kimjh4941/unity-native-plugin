# native-toolkit の macOS C ABI（NTKIT-19）に備えて、macOS のビルド処理を直す

- 記録日: 2026-11-22
- 分類: 移行の事前対応。macOS
- 発見経緯: native-toolkit の macOS 汎用 C ABI の企画（`native-toolkit/artifact/topics/macos-c-abi/plans/2026-11-22-macos-c-abi-plan.md` の 5 章「`unity-native-plugin` に頼むこと」）。依頼は native-toolkit のセッション（native-toolkit-dc）から、利用者の指示で届いた。iOS の 2b の前に入れた直し（[ios-c-abi-handoff](../ios-c-abi-handoff/README.md) の「dist/1.14.0 の前に入れた 3 つ」）の macOS の分
- 対応方針: 本体の macOS の移行（2c）ではない。ビルド処理が、新しい dist を置かれても黙って古いものや別のものを使わないようにし、2.0.0 の形（版付きの framework の symlink、2 つの xcframework）を通せるようにする
- 進捗: **1〜4 とも済み**。1〜3 は `cbdf82c`、4 は後のコミット。native-toolkit に結果を返した。本物の Unity の書き出しでの雛形の確かめ（企画の段階 1a の申し送り）は、雛形の xcframework ができてから別に依頼が来る

## 依頼と対応

| # | 依頼 | 対応 |
|---|---|---|
| 1 | macOS の xcframework を `VERSION.txt` で完全な名前に固定する（急ぎ: どの OS でも次の dist の前） | `Plugins/macOS/VERSION.txt`（`dist_version: 1.14.0`、`xcframeworks: unity-mac-native-toolkit-1.3.0.xcframework`）。`PreBuildProcessor` の `FindLatestVersionInDist` を消した。名前が dist に無ければビルドを止める（前はエラーをログに出し、古い 1.3.0 のまま進んだ） |
| 2 | 3 か所の探索を完全一致にする | `PreBuildProcessor`・`PostBuildProcessor`・`MacFrameworkPatcher` とも、`VERSION.txt` の名前だけを使う。読み手は iOS と共用の `Editor/XcframeworkPin.cs`（もとは `Editor/iOS/IosXcframeworkPin.cs`）。2.0.0 では `xcframeworks` に 2 つの名前を並べる |
| 3 | development で `-debug` が無いとき、`PostBuildProcessor` と `MacFrameworkPatcher` も release を使う | 2 つを 1 つの手順 `Editor/macOS/MacXcodeProjectFrameworks.cs` にまとめ、`Plugins/macOS` に `PreBuildProcessor` が置いた形（`ResolvePresentIn`）を使う。`EditorUserBuildSettings.development` で探し直さないので、iOS で見つかった `BuildOptions.Development` との食い違いも macOS には無い。あわせて、メニューもリンクだけでなく embed と run path を入れるようになった |
| 4 | 3 か所のコピーで、版付きの framework の symlink を保つ。dist → パッケージ → git の URL の `PackageCache` → 取り込み → 書き出し → `.app` で確かめ、`.app` の framework で `codesign --verify` が通ること | コピーを `ditto` にした（`Editor/macOS/MacBundleCopy.cs`）。**`PackageCache` で symlink が落ちる**ので、書き出しへのコピーの後に作り直す（`Editor/macOS/MacFrameworkLinks.cs`）。下の「分かったこと」 |

## 分かったこと

1. **Unity の Package Manager は、git のパッケージを `Library/PackageCache` に置くときに symlink を落とす**（6000.4.2f1、`git+file`）。git には mode 120000 で入っていても、キャッシュには `Versions/A` だけが残り、`Versions/Current` も上の階の `NtkProbe`・`Resources`・`Headers` も無い。そのまま書き出すと、Xcode のリンクが `framework 'NtkProbe' not found` で落ちる。**パッケージに symlink を commit しても、git の URL の利用者には届かない**。書き出しへのコピーの後に `Versions/Current → A` と上の階の symlink を作り直すことで通した
2. **今の 1.3.0（dist/1.10.0〜1.14.0）は、symlink が実体のコピーになっている**（native-toolkit の `rsync -aL`）。これを埋め込んだ `.app` は、`codesign --verify --strict` が `UnityMacPlugin.framework: bundle format is ambiguous (could be app or framework)` で通らない（`--deep` で `.app` 全体も）。1 の作り直しは、この形も symlink に戻す（1.3.0 は入れ子の `MacLibrary.framework` を含めて 9 本）。直した後は `.app` 全体の `codesign --verify --deep --strict` が通る。**1.14.0 までにリリースした版のビルドは、この点で前から通っていなかった**
3. **Unity 6000.4.2f1 の macOS の「Create Xcode Project」は、プロジェクトを `<書き出し先のフォルダー名>.xcodeproj` と名付ける**（`out-release` に書き出すと `out-release.xcodeproj`）。アプリのターゲットの名前は product name（`Unity NativeToolkit`）。前の `GetUnityMainTargetGuid` が macOS のプロジェクトで何を返すかは試していない。`PostBuildProcessor` と `MacFrameworkPatcher` は `Mac.xcodeproj` を決め打ちしていたので、`Mac` 以外のフォルダーに書き出すと何も埋め込まなかった（エラーをログに出して戻る）。フォルダーの中の 1 つの `.xcodeproj` を探し、ターゲットを `PlayerSettings.productName` で引く形にした（企画の 5.2 では 2c の項目だったが、4 の確かめに要るので先に直した）
4. Unity は `Plugins/macOS` の xcframework を書き出しに自分では入れない（`PlugIns` と `Frameworks` に無い）。二重の取り込みは無い。AssetDatabase は xcframework を 1 つの資産として扱い、symlink についての警告は出ない
5. Xcode は embed のときに `Headers` を外すので、`.app` の framework の symlink は `NtkProbe`・`Resources`・`Versions/Current` の 3 本になる（正しい形）

## 確かめたこと（2026-11-22）

試しの xcframework は `probe/make_probe_xcframework.sh` で作った（`ntk-probe-1.0.0.xcframework`。2.0.0 と同じ版付きの形で、symlink を持つ）。試しの dist `9.9.9/mac` に、本物の 1.3.0 と並べて置いた。

| 段 | 形 | 結果 |
|---|---|---|
| A: このリポジトリの形（`probe/stage_a.sh`） | プロジェクトの APFS の写しで、define あり、macOS Profile。release → development → release の 3 回。`VERSION.txt` は 2 つの名前を固定 | dist → `Plugins/macOS` → 書き出しで symlink が残る（4 本）。development では `-debug` が無いので release を使う旨の警告を出し、`PostBuildProcessor` も release を埋め込んだ。2 回目の release で、symlink のある framework を消して写し直せた。`xcodebuild` は 3 回とも成功し、`.app` の 2 つの framework と `.app` 全体で `codesign --verify --deep --strict` が通る |
| B: git の URL の利用者（`probe/stage_b.sh`） | A の状態を写しの git に commit（symlink は mode 120000）し、使い捨てのプロジェクトに `git+file` で入れる。define なしなので Pre / Post は走らず、`MacFrameworkPatcher` を呼ぶ | `PackageCache` で symlink が 0 本になる（分かったこと 1）。書き出しで作り直し（1.3.0 は 9 本、probe は 4 本）、`xcodebuild` が成功し、`codesign --verify --deep --strict` が通る。`NativeToolkit.Editor.dll` と `NativeToolkit.BuildTools.Editor.dll` が組まれる |
| EditMode | このリポジトリ | 1607 件中 1606 件成功、失敗 0、skip 1（前から）。足したテストは `MacXcframeworkPinTests` 8 件、`MacFrameworkLinksTests` 6 件 |

`stage_a.sh` と `stage_b.sh` は作業の場所 `<v>` を引数に取り、`<v>/projA`（このリポジトリの写し）、`<v>/projB`、`<v>/dist`、`<v>/../probe/ntk-probe-1.0.0.xcframework` を使う。リポジトリには書かない。Unity と `xcodebuild` は `scripts/ios_script_common.sh` の `run_limited` で上限を付けて走らせる。

## 残したこと

- 本物の 2.0.0 の xcframework（`mac-native-toolkit-2.0.0` と `-capi-2.0.0`）での通しは、native-toolkit が dist を置いてから。名前は 2b で確定したら知らせが来る
- IL2CPP の `GameAssembly` へのリンク、通知の delegate を入れるネイティブのコードは 2c（企画の 5.2）。このエディターには macOS の IL2CPP が入っていない
- `Plugins/Android/com.jonghyunkim.nativetoolkit.androidlib` は空のフォルダーで git に入らず、`.meta` だけが残る。git の URL の利用者では「immutable なので消せない」の警告が 6 回出る（段 B で見た。macOS とは関係なく、直していない）
- リリースの照合に macOS の行は無い。足すときは、この repo の 1.3.0 と native-toolkit のタグの dist で、2 つのバイナリのファイルのモード（100755 と 100644）だけが違い、git の木のハッシュが一致しないことに当たる（native-toolkit が 2b で扱いを決める）
