# macOS の C ABI 移行（2c）の進め方と、移行全体で決めること v2

- 記録日: 2026-12-01
- 依頼: native-toolkit-1e（native-toolkit `artifact/topics/macos-c-abi/`、ブランチ `feature/NTKIT-19`、HEAD `0428424c`、`dist/1.15.0/mac` は `cc4221ac`）。企画 `plans/2026-11-22-macos-c-abi-plan.md` の 2c の行
- 手本: iOS の 2c の計画 [ios-c-abi-2 の設計書 v4](../../ios-c-abi-2/designs/2026-11-14-ios-c-abi-2c-plan-design-v4.md)（I-1〜I-17）。iOS は `I-n`、Android は `J-n` なので、macOS は **`MU-n`** とする
- 前段: [macos-c-abi-handoff](../../macos-c-abi-handoff/README.md)（`VERSION.txt` の固定と完全一致、`ditto` と symlink の作り直し、1a-9 の M-1〜M-12）
- ブランチ: `feature/UNT-15`（利用者の判断、2026-12-01。準備の `cbdf82c`・`3a337d8` と同じブランチで進め、リリースは native-toolkit の 1.15.0 のタグの直後。iOS の 1.14.0 と同じ順）

## 0. v1 からの変更（レビュー v1）

レビュー v1（[サブエージェント](../reviews/2026-12-01-macos-c-abi-2c-plan-design-review-v1-subagent.md)、[Codex](../reviews/2026-12-01-macos-c-abi-2c-plan-design-review-v1-codex.md)）は、どちらも A1 が 0。直したのは中心の契約の B と、A2・事実の誤りのうち段の正しさに関わるもの。

| 指摘 | 直したこと |
|---|---|
| サブエージェント R-2（中心の B） | F-5 を正した（コールドスタートを Unity で確かめたのは形 1 だけ）。形 2 のコールドスタートを段 1 で確かめ、だめなら形 1 にする（MU-2） |
| サブエージェント R-3（中心の B） | MU-12 を強めた: ヘッダーは `Plugins/macOS` のコミットした framework の `Versions/A/Headers` から読む（dist の有無で飛ばさない）。名前と数に加えて引数と戻り値の型を照らす。構造体の配置は native-toolkit の `mac/MacLibraryCApiTests/StructLayoutTests.m` の値と照らす |
| サブエージェント R-4、Codex C-2（B） | 製品版の Share には閉じる口が無い（`Share.h:123`）。通知のバナーも押す操作が要る。MU-11 を、VM の中で UI の手伝い役が閉じる・押す形に改めた。Dialog の取り消しは C# の中で `request_id` を持つ |
| サブエージェント R-5（B） | native-toolkit の `device-testing.md` の 2026-11-28 の見直し（区分 2・3 は 15 と 26 の VM、この Mac では UI テストを流さない）に MU-11 を合わせた。F-15 を直した |
| サブエージェント R-1（A2） | MU-2 の「`PlayerMain(` が 1 回でなければ止める」は、宣言と呼び出しの 2 回があるので誤り。「`PlayerMain(argc, argv)` の呼び出しが 1 回」に直した |
| Codex C-1（A2） | MU-9 に、テスト（Runtime・PlayMode）の `using` と完全修飾の参照を同じコミットで直すことを足した |
| サブエージェント R-11（B） | MU-9 に、`MacDialogManager.cs` の中の接頭辞の無い 3 型を 3-0 で別のファイルに分けて今の場所に残すことを足した（iOS の 3-0 と同じ） |
| サブエージェント R-16、Codex C-3（C） | F-12 の誤り（「Editor では組まれない」）を直した。MU-6 の理由に関わるため |

直さなかった指摘は 7 章（残件）に理由つきで書いた。

## 1. 前提（事実）

| # | 事実 | 出典 |
|---|---|---|
| F-1 | 1.x と 2.0.0 の `MacLibrary.framework` は同じ名前なので、同じアプリに入れられない。4 機能を一度に移す | D-20、D-12 |
| F-2 | 2.0.0 の配布物は `dist/1.15.0/mac` の `mac-native-toolkit-2.0.0.xcframework`（`MacLibrary.framework`）、`mac-native-toolkit-capi-2.0.0.xcframework`（`MacLibraryCApi.framework`）、`include/NativeToolkitC/` の 5 つ。スライスは `macos-arm64_x86_64` の 1 つ。dynamic で、capi は `MacLibrary` を埋め込まない。`-debug` もブリッジも無い。`_ntk_*` は 104 | 2b の作業の記録 13 章、`ls` で確かめた |
| F-3 | 2 つの framework の bundle id は `com.jonghyunkim.nativetoolkit.MacLibrary`・`…MacLibraryCApi`（1.x は `mac.library.MacLibrary.MacLibrary`）。最小 macOS は 15.0。署名していない（ホストが Embed & Sign で署名し直す）。版付きの framework で、symlink を保つ | D-12、D-15、D-18、D-9 |
| F-4 | Unity は `Plugins/macOS` の xcframework を書き出しに**自分では入れない**。入れるのは今の `PostBuildProcessor`（`NATIVETOOLKIT_ENABLE_BUILD_STEPS` の asmdef。利用者のビルドでは動かない）とメニュー（`MacFrameworkPatcher`）だけ。**「Create Xcode Project」で書き出さない `.app` のビルドには、1.x でも framework が入らない** | 1a-9 の 4 章、`macos-c-abi-handoff` の分かったこと 4 |
| F-5 | 通知の install は、起動のきっかけの分類を保証するには `applicationWillFinishLaunching` までに main で呼ぶ。Unity の macOS のプレイヤーには app delegate の差し込み口が無いので、書き出しの `Main.cpp` の `PlayerMain` の前で呼ぶ（形 1: willFinishLaunching の受け手、形 2: 直に呼ぶ）。1a-9 の M-5 では 3 つの形とも install が `didFinishLaunching` より前に入った。**通知のクリックからのコールドスタート（M-7）を確かめたのは形 1 だけ** | 第 1 部 1.4・10 章、D-4、1a-9 |
| F-6 | batchmode で書き出し直すと、`Main.cpp` と、足した設定と `Info.plist` のキーはすべて消える。framework は `PostBuildProcessor` が 1 回ずつ足し直す | 1a-9 の M-6 |
| F-7 | IL2CPP では P/Invoke が `GameAssembly` に入り、C ABI のリンクが要る。ターゲットのリンクの段は効かず、`il2cpp --linker-flags` に capi の本体のパスを 1 つの値で渡す。`GameAssembly.xcodeproj` が書き出しの直下にでき、`FindPbxprojPath` が「more than one」で止まる。組むには共有の scheme が要る | 1a-9 の M-2 |
| F-8 | このエディター（6000.4.2f1）には macOS の IL2CPP が入っていない（Mono だけ）。6000.0.44f1 には入っている | `PlaybackEngines/MacStandaloneSupport/Variations` |
| F-9 | Mono で Hardened Runtime を入れると `com.apple.security.cs.allow-jit` が要る（無いと起動の途中で止まる）。ad-hoc の署名では `UnityPlayer.dylib` が Library Validation で拒まれる | 1a-9 の M-11 |
| F-10 | Player Settings の macOS の最小は 12.0（`macOSTargetOSVersion`）。2.0.0 の framework は 15.0 | `ProjectSettings.asset:583`、F-3 |
| F-11 | 今の macOS の C# はブリッジの 44 関数（Clipboard 15、Notification 21、Dialog 6、Share 2）と JSON。公開 API に JSON とブリッジの形が出ている: `MacClipboardJsonBuilder`・`MacNotificationJsonBuilder`・`MacShareJsonBuilder`・`MacNotificationAuthorizationStatusParser`・`MacNotificationJsonResult`（public）、`MacDialogManager` の public の delegate 6 つ | 棚卸し（2026-12-01） |
| F-12 | `MacDialogManager` と `MacNotificationManager` は `#if UNITY_STANDALONE_OSX` で、**ほかの OS をアクティブなターゲットにした Editor では組まれない**（macOS がターゲットなら Editor でも組まれる）。Dialog の C# は buttons と options を Newtonsoft.Json で JSON にしている（package.json の依存に無い）。macOS の Dialog のテストは 1 つも無い | 同上、`testing.md` 245 行 |
| F-13 | iOS と macOS の C ABI は、両方にある 80 の名前のうち 17 が ABI か意味で違う（Clipboard の copy・append・clear・create_pasteboard・detect、Dialog の alert の要求と `result_button`、Notification の trigger・category・schedule・permission のビット・status、Share の要求）。同じ名前の定数で値が違うもの（trigger の種類、パターンのビット）もある。macOS だけの関数は 24 | 宣言の調べ（ヘッダーの実物で確かめた） |
| F-14 | 接頭辞の無い型 9 つ（`NotificationPayloads.cs` の 5 型、`MacDialogManager.cs` の `DialogButtonsWrapper`・`DialogButton`・`DialogOptions`、`Common/IconConfiguration.cs`）は macOS の C ABI 移行で直すと決まっている（改名して `[MovedFrom]`、`[Obsolete]` の別名は置かない） | `artifact/topics/os-prefix-violations/README.md` |
| F-15 | macOS には Player のテストの仕組みが無い（`testing.md` の層 0・2b）。native-toolkit の決まり（2026-11-28 の見直し）: 区分 2・3（私物に触れる、画面を使う）は 15 と 26 の資格のある tart の VM（`ntk-macos-15-new`、`ntk-macos-26`。Unity は入っていない）で許可なしに流す。**この Mac では UI テストを流さない**。区分 2 をこの Mac で流すのは、VM で流せない理由を示して毎回の許可を得たときだけ。VM の作成・更新・複製・削除は 1 回ごとの許可（動かすことは対象外）。VM への受け渡しは `ssh` に `tar` を流す | native-toolkit `agent-rules/device-testing.md` 70〜120 行 |
| F-16 | 1a-9 の確かめのシーンと実行役（`probe-1a9/`）で、起動の引数で手順を選び、sandbox の container のログを読む形は動いた。同じ bundle id の `.app` が複数あると、通知のクリックで別のコピーが起動した | 1a-9 の結果 |
| F-17 | 起動のきっかけの意味が iOS と違う（macOS は後ろのアクションでの起動も含む） | D-7、DM-6 |
| F-18 | Clipboard の受け手の登録は macOS では非同期（`add_change_listener_async`。開始の成否が `done_fn`）。iOS は同期 | part2 6.1、MP2-8 |

## 2. 決めること

### MU-1 書き出しに 2 つの framework と install を入れる口

- **案**: iOS の I-1 と同じく、**`NativeToolkit.Editor` の `IPostprocessBuildWithReport`**（新しい `Editor/macOS/MacXcodeProjectSetup.cs`）で行う。`NATIVETOOLKIT_ENABLE_BUILD_STEPS` の外なので、git の URL の利用者のビルドでも動く（F-4）。中身は今の `MacXcodeProjectFrameworks.Apply`（写す・リンク・Embed & Sign・run path・symlink の作り直し）と、MU-2 の `Main.cpp`、MU-3 の IL2CPP
- `PostBuildProcessor` の macOS の部分は切り替え（段 3-S）で消す。メニュー（`MacFrameworkPatcher`）は同じ処理を呼ぶだけにして残す（書き出し済みのプロジェクトに後から入れる口）
- 冪等: 書き出し直し（F-6）と、メニューを 2 回当てたときに、同じものを二重に足さない
- **`.app` を直に作るビルド（F-4）**: 1.x と同じく対応しない。**ビルドの前の確かめ**（`IPreprocessBuildWithReport`）で、macOS のビルドが「Create Xcode Project」でなければ、分かりやすい文言で止める（2.0.0 では C ABI が無いと 4 機能とも使えないため。1.x は黙って何も入らなかった）。止めるか警告に留めるかは段 1 で決める（Unity の Test Runner の Player のビルドが「Create Xcode Project」を使えるかによる）

### MU-2 `Main.cpp` の install

- **案**: MU-1 の口が、書き出しのたびに `<product name>/Main.cpp` の `PlayerMain` の前に install の行を入れる（F-6 のため毎回）。形は **2（直に `ntk_notification_install()` を呼ぶ）** を推す: 素の C++ で `extern "C"` の宣言 1 行と呼び出し 1 行で済み、ObjC も CF も要らない。1a-9 の M-5 で `NSApp` が無い時期でも入り、後の `NSApp` は `PlayerApplication` のままだった。形 1（willFinishLaunching の受け手）は ObjC か CF が要る
- 入れ方: 印の行（`// native-toolkit: notification install (begin)` 〜 `(end)`）で囲んだ断片を、`main` の中の `PlayerMain(argc, argv)` の呼び出しの直前に入れる（Unity の雛形の `Main.cpp` には `PlayerMain` の宣言と呼び出しの 2 つがある）。既に印があれば入れ替える（Append の書き出しでも二重にならない）。`Main.cpp` の形が想定と違えば（呼び出しが 1 回でない）止める
- **形 2 のコールドスタートは段 1 で確かめる**（F-5。1a-9 で確かめたのは形 1 だけ）。通知のクリックで起動したときに、応答が 1 回届き、起動のきっかけに分類されること。だめなら形 1（`CFNotificationCenter` で willFinishLaunching を受ける C の断片）にする
- **入れない設定**: iOS の I-2 と同じ定義 `NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL`（Editor のコンパイルの `#if`）。定義があれば入れず、前に入れた印の行を消す。外した利用者は自分で `willFinishLaunching` までに呼ぶ契約（マニュアル）
- 入れない設定を使う利用者は、書き出しのたびに自分の post-process で `Main.cpp` に入れる必要がある（F-6）。マニュアルに書く
- `MacNotificationManager.Initialize()` は iOS の I-3 と同じく、受け手の登録と、明示の入れ直しの口にする（`Awake` からは install を呼ばない。入れない設定の利用者の delegate を奪わないため）

### MU-3 IL2CPP

- **案**: MU-1 の口が、`GameAssembly.xcodeproj` があれば、`GameAssembly` のビルドの段のシェルスクリプトの `il2cpp --compile-cpp` の呼び出しすべてに `--linker-flags="<capi の本体のパス>"` を足す（冪等。印で見分ける）。アプリのプロジェクトの探し方は `GameAssembly.xcodeproj` を除く（F-7）
- 埋め込みはアプリの側だけ。`GameAssembly` に `LC_RPATH` が無くても解けたことを、本物の 2.0.0 で確かめ直す（native-toolkit の G-7）
- **確かめる Unity**: 6000.4.2f1 の IL2CPP のモジュールを Hub で入れるか（利用者の操作）、6000.0.44f1 の使い捨てのプロジェクトで確かめるか。**推奨は前者**（パッケージの対象の版で確かめる。入れるのは利用者に頼む）。入れない場合は 6000.0.44f1 で確かめ、表にその旨を書く

### MU-4 xcframework の版の固定

- 切り替え（段 3-S）で `Plugins/macOS/VERSION.txt` を `dist_version: 1.15.0`、`xcframeworks: mac-native-toolkit-2.0.0.xcframework, mac-native-toolkit-capi-2.0.0.xcframework` にし、`Plugins/macOS` の 1.3.0 と `.meta` を消して、2.0.0 の 2 つを `ditto` で置く（symlink を commit する。`git ls-files -s` で mode 120000 を確かめる）。完全一致の探索（`cbdf82c`）で `-capi-` の取り違えは起きない（`MacXcframeworkPinTests` に 2.0.0 の名前の例がある）
- `.meta` には `PluginImporter` の macOS だけを有効にした設定を持たせ、git の URL の利用者で「meta が無い」にならないようにする
- `verified_native_toolkit_commit` を書く（iOS・Android と同じ）。リリースの照合に macOS の行を足す（段 4）

### MU-5 最小 macOS

- **案**: Player Settings の macOS の最小を 15.0 にする（F-10。3-S のコミット）。`NativeToolkit.Editor` に `MacMinimumVersionCheck`（iOS の `IosMinimumVersionCheck` と同じ形）を置き、macOS のビルドで 15.0 より低ければ止める
- Build Profile（`macOS Profile`、`Test macOS Profile`）の上書きも確かめる

### MU-6 C# の構成

- **案**: iOS の形（棚卸しの 8 章）を写す
  - 共通: `Runtime/macOS/Common/MacNativeToolkitCApi.cs`（`"__Internal"`、`ntk_version` での版の確かめ（major 2）、`ntk_string`・`ntk_bytes`・`ntk_string_list` の読み、UTF-8 の確保と解放、構造体の配列の確保）。iOS の `IosNativeToolkitCApi` とは共有しない（ガードと名前空間が OS ごと。`common.md` の決まり）
  - 機能ごと: `Runtime/macOS/<Feature>/Mac<Feature>CApi.cs`（宣言、`[StructLayout(Sequential, Pack = 8)]` の構造体、エラーの定数、コールバックの型、純粋な変換）。**iOS の宣言は写さず、macOS のヘッダーから書く**（F-13。同じ名前で値の違う定数がある）
  - 宣言と構造体は `#if UNITY_STANDALONE_OSX || UNITY_EDITOR` で、Editor でも組まれるようにする（呼び出しだけをプレイヤーに置く）。`MacDialogManager`・`MacNotificationManager` のガードも同じに広げる（F-12）
- **完了の配送**: iOS の I-7 と同じ。受け口（`[MonoPInvokeCallback]` の static）は値を写してハンドルを `_free` し、列に積むだけ。C# のコールバックとイベントは次の `Update` で出す（1.x と同じ時点）。本体はすべて try / catch（例外を C へ出さない）。`UnityMainThreadDispatcher` は使わない
- **`user_data` と `release`**: 呼び出しごとの連番を `user_data` に渡し、表から引く（iOS の `PendingCalls`）。拒まれたときは `release` が戻る前に来るので二重に解かない
- **Dialog**: C# のコールバックを static と `MonoPInvokeCallback` に直す（今はインスタンスの閉包。part1 10 章）。Newtonsoft.Json をやめる（構造体で渡す）
- **受け手**: Clipboard は `add_change_listener_async`（F-18。`done_fn` の後に始まる。受け付けた登録は成否によらず `listener_remove` を 1 回）、Notification は `add_interaction_listener`（install の前は `NOT_INITIALIZED`）

### MU-7 1.x の振る舞いをどこまで保つか

- **案**: iOS の I-6・Android の J-11 と同じ。**ふつうの使い方を保つ**（公開 API、main から正しい入力で呼んだときの結果と時点、Editor の結果）。対応表 8.3 の「Unity の包みが保つこと」の列のとおりにし、保てないものは既知の差分と移行ガイドに書く。機能ごとの設計書で 1 つずつ決める
- 既に分かっている差: 選ばずに閉じたファイルのパネルは 1.x の `fileCount=-1` でなく 0 件、`Cancel` と `CancelScheduled` が 1 つにまとまる、権限が無いと show・schedule が `PERMISSION_DENIED`、起動のきっかけの意味（F-17）。どれも機能の設計書で扱う

### MU-8 公開の JSON の型と、接頭辞の無い型

- **案**: iOS の I-8・I-10 と同じ方針
  - `MacClipboardJsonBuilder`・`MacShareJsonBuilder`（とテスト）は**段 4 で消す**（破壊的変更。CHANGELOG と移行ガイド）。`MacNotificationJsonBuilder` と `MacNotificationAuthorizationStatusParser` は**残す**（Notification の公開 API が JSON の文字列を受け、`GetAuthorizationStatus` が `MacNotificationJsonResult` を返すため。中で JSON を読んで C ABI の構造体に写す。iOS の `IosNotificationRequests` と同じ）
  - `MacDialogManager` の public の delegate 6 つは残す（型が公開 API にある）。C の形とは切り離し、C# の中でだけ使う
  - 接頭辞の無い 9 型（F-14）は**段 4 で改名**し、`[MovedFrom]` を付ける（`os-prefix-violations` の決定）。`IconConfiguration` は `MacIconConfiguration` にして `Runtime/macOS/Dialog/` へ
- 内部の JSON（`MacClipboardJsonParser`・`MacClipboardJsonReader`）は、`detect_values` の結果（JSON。1.x と同じ鍵）と Notification の公開 API の JSON に要る分だけ残す。テスト（Reader 39、Parser 29）の行き先は Clipboard と Notification の設計書で決める

### MU-9 名前空間とフォルダ

- **案**: iOS の 3-0 と同じ。段 3-0 で、macOS の 4 機能の型を `Runtime/macOS/<Feature>/`（`JonghyunKim.NativeToolkit.Runtime.macOS.<Feature>`）に移す 1 コミット。`git mv`、公開の型に `[MovedFrom(true, sourceNamespace: "JonghyunKim.NativeToolkit.Runtime.<Feature>")]`。振る舞いは変えない。サンプル（`Runtime/UI/macOS/`）と `Assets/Scripts/Runtime/UI/macOS/` の `using` を直す（`#if UNITY_STANDALONE_OSX && !UNITY_EDITOR` の中も）
- テスト（`Tests/Runtime`、`Tests/PlayMode`）の `using` と完全修飾の参照も同じコミットで直す（`MacShareResultTests.cs:5` など）
- 接頭辞の無い 9 型は 3-0 では動かさない（段 4 で改名と一緒に）。`MacDialogManager.cs` の中の 3 型（`DialogButtonsWrapper`・`DialogButton`・`DialogOptions`）は、3-0 で別のファイルに分けて今の場所と名前空間に残す（iOS の 3-0 と同じ）
- 3-0 の確かめに macOS の書き出し（Mono）と xcodebuild を入れる（`#if` の中は Editor で組まれない）

### MU-10 切り替えの順

- **案**: iOS の I-11 の案 D と同じ。段 3-0 の後に**先に切り替える（段 3-S）**: xcframework を 2.0.0 にし、ブリッジの `DllImport` を消し、4 機能はまだ「macOS 以外か Editor では使えない」と同じ失敗に落とす（Dialog と Notification は今その経路を持たないので仮の経路を足す。結果を返す API は必ず「使えない」で完了する）。その後で機能を 1 つずつ C ABI に移す。**どのコミットでも macOS の書き出しが組めて起動する**
- 3-S から最後の機能までの間、このブランチの macOS では移していない機能が「使えない」。ブランチの途中だけで、リリースはしない

### MU-11 Player のテストを流す仕組み

macOS には仕組みが無い（F-15）。iOS は段 2 で `verify_unity_ios.sh`（Player のテスト）と UI の手伝い役（XCUITest）を作り、いちばん大きな作業になった。macOS は native-toolkit の決まり（F-15）に合わせる。

- **案（推奨）**: **組むのはこの Mac、起動するのは VM**
  - `scripts/verify_unity_mac.sh`: Unity の書き出し（`-activeBuildProfile`、`NATIVE_TOOLKIT_DIST_ROOT`）→ MU-1 の口が入れたことの照らし（3-S から）→ xcodebuild → 起動前の確かめ（framework、symlink、`otool -L`、`codesign --verify --deep --strict`、entitlement）。ここまでは許可なしで、各コミットの層 0 にする
  - Player のテスト: Unity の Test Runner の Player は使わず、**テスト用のシーンが起動の引数（か環境変数）で手順を選び、結果を container のファイルに書く**（1a-9 の `Ntk1a9Probe` の形）。組んだ `.app` を `ssh` と `tar` で 15 と 26 の VM に写し、VM の中で起動して結果を読む（native-toolkit の `test_mac.sh` の VM の扱い、VM を取り違えない確かめを写す）。VM の中では許可なし
  - **システムの画面**（アラート、パネル、Share のピッカー、通知の許可、バナーのクリック、コールドスタート）: Dialog は C# から `ntk_dialog_cancel`（`request_id` を持つ）で閉じられる。**Share は閉じる口が無い**（`Share.h:123`）、通知はバナーを押す必要がある。これらは **VM の中の UI の手伝い役**（XCUITest。native-toolkit の 0a で、VM の中で通知の許可・バナー・コールドスタート・ピッカー・`NSAlert` を操作できると分かっている）が押す・閉じる。手伝い役は段 2 で設計し、レビューに回す（iOS の手伝い役の設計と同じ）
  - **この Mac での起動**は、VM で流せない理由があるときだけ、毎回 4 項目を示して許可を得る（UI テストは流さない）。そのときシステムの画面は利用者の手（Share は Esc）
  - 起動の前に、同じ bundle id の別のコピーが LaunchServices に無いことを確かめる（F-16）
- 1.x の記録（iOS の I-12・段 3-R）: **取らない**ことを推す。1.x の振る舞いは 1a-9 と既存のマニュアルの記録で足りるとし、2.0.0 の確かめを機能の設計書の項目の表で行う。1.x と比べたい項目が機能の設計で出たら、その機能の段で基準のコミット `3a337d8` の写しで記録する

### MU-12 C# の宣言とヘッダーの照合

- **案**: iOS の I-15 と、その後に足した署名の照合（iOS の Dialog のレビュー R-8・R2-1）と同じ。EditMode のテストで、反射で集めた `[DllImport("__Internal")]` の `ntk_` の名前が、**`Plugins/macOS` にコミットした capi の framework の `Versions/A/Headers/NativeToolkitC/*.h`**（git の URL の `PackageCache` では最上位の `Headers` の symlink が落ちるので `Versions/A` を読む。dist の有無で飛ばさない）にすべてあり、数が期待と等しく、**引数と戻り値の型がヘッダーの宣言と合う**ことを照らす。構造体は `Marshal.SizeOf` / `OffsetOf` を、native-toolkit の `mac/MacLibraryCApiTests/StructLayoutTests.m` の値と照らす
- iOS と同じ名前で値の違う定数（F-13）は、C# の定数をヘッダーの値と照らす（ヘッダーの `= 値` を読む）

### MU-13 Hardened Runtime と署名

- **案**: パッケージは entitlement を足さない（利用者の書き出しの設定）。マニュアルに「Mono で Hardened Runtime を入れるなら `com.apple.security.cs.allow-jit`、`disable-library-validation` は要らない、ad-hoc では動かない」を書く（F-9）。段 3-E で、本物の 2.0.0 で Team の署名と Hardened Runtime と sandbox の起動を確かめる

### MU-14 利用者の形での確かめ

- **案**: iOS の I-17 と同じ。ビルドの処理・asmdef・パッケージの道に触る段の終わり（段 1、3-S、4）に、使い捨てのプロジェクトに `git+file:///<このリポジトリ>?path=Packages/com.jonghyunkim.nativetoolkit#<コミット>` で入れて、コンパイル、書き出し、MU-1 の口（framework・symlink の作り直し・`Main.cpp`）、xcodebuild を確かめる。3-S と 4 では許可を得て起動もする

## 3. 段の分け方

| 段 | 中身 | 起動（許可） |
|---|---|---|
| 0 | 移す前の基準（EditMode、Editor の PlayMode）。macOS の書き出しと xcodebuild（1.3.0） | - |
| 1 | スパイク（コミットしない写しで）: `dist/1.15.0` の 2 つを入れ、MU-1 の口（`NativeToolkit.Editor` の post-build）と MU-2 の `Main.cpp` の差し込みと MU-3 の IL2CPP を試作し、Mono と IL2CPP で `ntk_version() == 0x020000`、install が `NONE` を返すこと、書き出し直しと Append で二重にならないこと、MU-1 の「Create Xcode Project でない」の扱い（Test Runner の Player のビルドを含む）、MU-5、MU-14 の形。**形 2 の通知のクリックからのコールドスタート（MU-2）**。VM の手伝い役はまだ無いので、起動はこの Mac で、理由と 4 項目を示して許可を得て行う（1a-9 と同じ形。システムの画面は利用者の手）。結果で MU-1・MU-2・MU-3 を決める | 1 回（この Mac） |
| 2 | `scripts/verify_unity_mac.sh`（MU-11）の層 0、テスト用のシーンの手順の口、VM への受け渡しと VM の中の起動、**VM の中の UI の手伝い役**（設計 → レビュー → 実装）。1.x のまま最小の手順（各機能を呼べる）で 15 と 26 の VM で流す。3-S の後は、まだ移していない機能の期待を「使えない」に替え、移すたびに戻す（iOS の I-11 と同じ） | VM（許可なし） |
| 3-0 | 4 機能の型を `Runtime/macOS/<Feature>/` に移す（MU-9）。`using` を直す。EditMode・Editor の PlayMode・書き出しが基準と同じ | - |
| 3-R | （6.2 で足した）機能ごとの確かめる項目の表 → レビュー → 1.x のまま VM で記録（4 機能）。iOS の段 3-R と同じ | VM |
| 3-S | 切り替え（MU-10）: MU-1 の口・MU-2・MU-3・MU-5・MU-6 の共通部・MU-12 の照合を入れ、`VERSION.txt` を 1.15.0 にし、xcframework を替え、ブリッジの宣言と `PostBuildProcessor` の macOS の部分を消し、最小を 15.0 にする。4 機能は「使えない」に落ちる。`ntk_version` と install を VM の起動で確かめ、MU-14 の形でも | VM |
| 3 | 機能ごとに: **写し方の設計 → レビュー → 実装 → EditMode・Editor の PlayMode・書き出し → 起動の手順（許可）→ 実装のレビュー → 実装結果**。順は Dialog → Share → Clipboard → Notification（iOS と同じ）。各機能で `common.md` と `testing.md` を直す | VM |
| 3-E | 本物の 2.0.0 で Team の署名、Hardened Runtime（`allow-jit`）、sandbox の起動。IL2CPP の起動 | VM |
| 4 | 後片付け: JSON Builder 2 つの削除と接頭辞の無い 9 型の改名（MU-8）、メニュー（MU-1）、マニュアル（動作環境 macOS 15.0、Create Xcode Project、`Main.cpp` と入れない設定、Hardened Runtime、移行ガイド）、**backend・Unity の版・アーキテクチャごとの通しの表**（企画の 2c の行）、MU-14 の形の起動、リリースの照合の macOS の行、リリース。リリースの前に、この Mac で 1 回、利用者の手で通す（許可） | VM と、この Mac で 1 回 |

- 各段の終わりに結果を `results/` に書き、README を直す
- 設計書と実装のレビューは、サブエージェントと Codex の 2 本（このリポジトリの運用）
- native-toolkit への知らせ（進み具合、C ABI の問題）は、段 1・3-S・各機能・4 の終わりに行う
- **2c の済みの合図**（native-toolkit が 1.15.0 を main に入れてタグを打つ）は、段 4 の通しの表ができた後。こちらのリリースはそのタグの直後

## 4. native-toolkit に返す問い（この計画とは独立）

宣言の調べ（2026-12-01）で、次を見つけた。包みは OS ごとに宣言を持つので困らないが、native-toolkit の原則（AP-5「同じ名前は同じ意味」、MP2-24 の「同じ名前は OS で同じ型」）と食い違う。

1. 同じ名前の定数で値が違う: `NTK_NOTIFICATION_TRIGGER_TIME_INTERVAL`・`_CALENDAR`（macOS は 1・2、iOS は 0・1）。`ntk_clipboard_patterns` のビットの並び（macOS は LINKS 3・PHONE 4・EMAIL 5・… MONEY 10、iOS は LINK 3・EMAIL 4・PHONE 5・… SHIPMENT 10）。`ntk_notification_request_permission_async` のビット（ALERT と BADGE の位置）
2. 同じ型名で別の物: `ntk_dialog_button`（iOS は列挙、macOS は構造体）。`ntk_dialog_result_button`（iOS は種類、macOS は番号）
3. 型の符号: `scope_kind`・`authorization_status`・`trigger_kind`・`share_item_kind` が iOS は int32、macOS は uint32
4. part2 16 章の「OS ごとに持つ宣言」の一覧に、Notification の trigger・action・category、`schedule_async` の引数、permission のビット、status の値、`remove_async` → `remove_delivered_async` の名前、Clipboard の copy・clear の完了の型、`create_pasteboard_async`、`snapshot_type_*`、`cancel_load` の意味、`ntk_dialog_result_button` の意味、パターンのビットが無い
5. 細かい点: 6.3 の bundle の確かめの範囲に void の `listener_remove` が入っている。`ntk_dialog_result_suppression_checked` と `_path_count` の NULL のときの値がヘッダーに無い。第 1 部 1.4 の `ntk_notification_error_t` は実際は `ntk_notification_error`

## 5. この設計書で決めないこと

- 機能ごとの写し方（8.3 の各行）、エラーの文言、既知の差分（段 3 の機能の設計書）
- 起動のきっかけ（F-17）と保った応答を C# にどう出すか（Notification の設計書）
- `Initialize()` の戻り値（Notification の設計書）
- マニュアルの章立て（段 4）

## 6. 利用者に決めてもらうこと

1. MU-3: 6000.4.2f1 に macOS の IL2CPP のモジュールを入れるか（推奨: 入れる。Hub の操作は利用者）
2. MU-11: 起動する確かめを VM で流し、システムの画面は VM の中の UI の手伝い役（段 2 で作る）が押す形にするか（推奨: そうする。native-toolkit の決まりに合う）。1.x の記録を取らないか（推奨: 取らない）
3. MU-1: 「Create Xcode Project」でない macOS のビルドを止めるか（推奨: 止める。段 1 で Test Runner の扱いを見てから確定）

### 6.1 利用者の判断（2026-12-01）

| 項目 | 決定 |
|---|---|
| MU-3 IL2CPP | **6000.4.2f1 に macOS の IL2CPP のモジュールを入れて確かめる**（Hub の操作は利用者） |
| MU-11 確かめ方 | **起動する確かめは 15 と 26 の VM で流し、システムの画面は VM の中の UI の手伝い役が押す。1.x の記録は取らない** |
| MU-1 直の `.app` のビルド | **止める**。段 1 で Test Runner などへの影響を見てから確定し、困るなら理由を添えて聞き直す。直のビルドは Unity が組み終えた雛形（`MacStandaloneSupport/Variations/*/UnityPlayer.app`）に中身を入れるだけで、framework のリンクも `Main.cpp` の直しもできない（利用者への説明に使った） |

### 6.2 判断の見直し（2026-12-01、利用者）

| 項目 | 決定 |
|---|---|
| MU-11 の 1.x の記録 | **4 機能とも取る**（6.1 の「取らない」を改めた）。iOS の段 3-R の記録は、予想と違う 1.x の振る舞いを捕まえていた（Dialog の同じフレームの 2 回の呼び出しで 2 つとも出る（レビューの 2 人の予想はどちらも外れた）、`SetBadgeCount(-1)` は 1.x でも失敗、Share の文言と背景での扱い）。段 2 の仕組みは各 Manager の公開 API を呼ぶので 1.x のまま流せる。**段 3-0 と 3-S の間に段 3-R を置く**: 機能ごとの確かめる項目の表 → レビュー → 1.x のまま 15 と 26 の VM で記録。同じ表を 2.0.0 の確かめに使う |

## 7. 残件（レビュー v1 で直さなかった指摘）

決まり（review-document）では、直すのは A1 と中心の契約の B だけ。次は記録して、書いた段で扱う。

| 指摘 | 区分 | 扱う段 | 理由 |
|---|---|---|---|
| R-6 Create Xcode Project でないビルドを止める案と 15.0 の確かめが、macOS の機能を使わない利用者や Windows の Editor にも及ぶ | B | 段 1（MU-1・MU-5 を決めるとき） | 止めるか警告にするかは段 1 で決める（MU-1 にそう書いてある）。止める条件（macOS のビルドだけ、など）もそのとき決める |
| R-8 入れない設定の効き方（Build Profile の有り無し）を確かめる項目が無い | B | 段 1 | iOS の段 1 と同じ確かめを足す |
| R-9 IL2CPP の書き換えはシェルスクリプトの文字列を直す形。`$PROJECT_DIR` からの相対にし、空白を含むパスも試す | B | 段 1 | 試作で確かめる |
| R-10 native-toolkit の申し送り（第 1 部 4.4 の G-2、10 章の通し、5.7 の取り消しの完了の届き方）の割り当て | B | 段 3（各機能）と段 4 | 機能の設計書で項目にする。通しの表は段 4 |
| R-12 MU-7 の既知の差の一覧が足りない（ヘルプのイベント、`NOT_FOREGROUND`、Share の同時の 2 つ目など） | B | 段 3 | 機能の設計書で 1 つずつ決める（MU-7 にそう書いてある） |
| R-13 sandbox のパネルに要る user-selected の entitlement、書き出しを組む Xcode の版 | B | 段 3（Dialog）と段 4（マニュアル） | |
| R-7 段 2 の層 0 で照らす「MU-1 の口」は 3-S まで無い | B | 段 2 | v2 で段 2 の行に「3-S から」と書いた |
| R-14 8.3 の列名（「振る舞いの差」）、R-15 F-10 に Build Profile の 15.0、R-17 G-7 の出典、R-18 4 章の「同じ名前」、R-19 F-15 の引用と合図の向き、R-20 MU-4 に 100755 の確かめ | C | - | 記述の整合だけ。機能の設計書と段 4 の照合で合わせる |

## 8. レビュー v2 の結果と残件

レビュー v2（差分。[サブエージェント](../reviews/2026-12-01-macos-c-abi-2c-plan-design-review-v2-subagent.md)、[Codex](../reviews/2026-12-01-macos-c-abi-2c-plan-design-review-v2-codex.md)）は、どちらも A1 が 0。v1 の指摘は Codex の 3 件がすべて直り、サブエージェントの 8 件は 7 件が直り 1 件（R-5）が一部（残りを R2-2・R2-3 に回した）。決まり（review-document）の止める条件（差分で A1 が 0、レビュアーを替えて 1 回通した、残件を理由つきで書いた）を満たしたので、ここで止める。

| 指摘 | 区分 | 扱う段 | 理由・扱い |
|---|---|---|---|
| R2-1 VM で Unity のプレイヤーを起動した記録が無い（0a の VM は Swift の試作とサンプルだけ） | B | **段 1** | MU-11 の前提なので、段 1 で組んだ `.app` を 15 と 26 の VM に写して 1 回起動する確かめを段 1 に入れる |
| R2-2 段 1 のこの Mac でのコールドスタートで、同じ bundle id の別のコピーが起動しうる | B | 段 1 | 1a-9 の形（build token の印、LaunchServices の確かめ、確かめ専用の bundle id、許可の 4 項目に通知の許可の変更を入れる）を段 1 にも当てる |
| R2-3 この Mac で起動する理由（`device-testing.md:87`）が段 1・段 4 で足りない | B | 段 1・段 4 | 段 1 は「VM の手伝い役がまだ無い」（クリックの要る項目）と R2-1 の確かめ、段 4 は「リリースの前に利用者の環境（26.7）で 1 回」を理由として、許可を求めるときに示す |
| R2-4 15 の VM の Share のピッカーには「Copy」が無い | B | 段 3（Share） | 15 では閉じる経路、成功で完了する経路は 26 の VM で確かめる。Share の設計書に書く |
| R2-5 7 章の記述（R-7 は直っている、R-13 の理由が空、R-8 は段 1 の行に無い） | C | - | R-8 は段 1 で確かめる（この表と 7 章）。R-13 の理由は「機能の設計とマニュアルで扱う」 |
| R2-6 MU-11 が引く「0a で分かっている」の中身と出典 | C | - | 記述の整合だけ。出典は native-toolkit `results/2026-11-22-macos-c-abi-stage0a-working-notes.md` の 4.3（段 2 の手伝い役の設計書で引く） |
