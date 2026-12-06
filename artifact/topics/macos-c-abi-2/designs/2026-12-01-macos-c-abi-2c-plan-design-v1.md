# macOS の C ABI 移行（2c）の進め方と、移行全体で決めること v1

- 記録日: 2026-12-01
- 依頼: native-toolkit-1e（native-toolkit `artifact/topics/macos-c-abi/`、ブランチ `feature/NTKIT-19`、HEAD `0428424c`、`dist/1.15.0/mac` は `cc4221ac`）。企画 `plans/2026-11-22-macos-c-abi-plan.md` の 2c の行
- 手本: iOS の 2c の計画 [ios-c-abi-2 の設計書 v4](../../ios-c-abi-2/designs/2026-11-14-ios-c-abi-2c-plan-design-v4.md)（I-1〜I-17）。iOS は `I-n`、Android は `J-n` なので、macOS は **`MU-n`** とする
- 前段: [macos-c-abi-handoff](../../macos-c-abi-handoff/README.md)（`VERSION.txt` の固定と完全一致、`ditto` と symlink の作り直し、1a-9 の M-1〜M-12）
- ブランチ: `feature/UNT-15`（利用者の判断、2026-12-01。準備の `cbdf82c`・`3a337d8` と同じブランチで進め、リリースは native-toolkit の 1.15.0 のタグの直後。iOS の 1.14.0 と同じ順）

## 1. 前提（事実）

| # | 事実 | 出典 |
|---|---|---|
| F-1 | 1.x と 2.0.0 の `MacLibrary.framework` は同じ名前なので、同じアプリに入れられない。4 機能を一度に移す | D-20、D-12 |
| F-2 | 2.0.0 の配布物は `dist/1.15.0/mac` の `mac-native-toolkit-2.0.0.xcframework`（`MacLibrary.framework`）、`mac-native-toolkit-capi-2.0.0.xcframework`（`MacLibraryCApi.framework`）、`include/NativeToolkitC/` の 5 つ。スライスは `macos-arm64_x86_64` の 1 つ。dynamic で、capi は `MacLibrary` を埋め込まない。`-debug` もブリッジも無い。`_ntk_*` は 104 | 2b の作業の記録 13 章、`ls` で確かめた |
| F-3 | 2 つの framework の bundle id は `com.jonghyunkim.nativetoolkit.MacLibrary`・`…MacLibraryCApi`（1.x は `mac.library.MacLibrary.MacLibrary`）。最小 macOS は 15.0。署名していない（ホストが Embed & Sign で署名し直す）。版付きの framework で、symlink を保つ | D-12、D-15、D-18、D-9 |
| F-4 | Unity は `Plugins/macOS` の xcframework を書き出しに**自分では入れない**。入れるのは今の `PostBuildProcessor`（`NATIVETOOLKIT_ENABLE_BUILD_STEPS` の asmdef。利用者のビルドでは動かない）とメニュー（`MacFrameworkPatcher`）だけ。**「Create Xcode Project」で書き出さない `.app` のビルドには、1.x でも framework が入らない** | 1a-9 の 4 章、`macos-c-abi-handoff` の分かったこと 4 |
| F-5 | 通知の install は、起動のきっかけの分類を保証するには `applicationWillFinishLaunching` までに main で呼ぶ。Unity の macOS のプレイヤーには app delegate の差し込み口が無いので、書き出しの `Main.cpp` の `PlayerMain` の前で呼ぶ（形 1: willFinishLaunching の受け手、形 2: 直に呼ぶ）。どちらも 1a-9 の M-5・M-7 で動いた | 第 1 部 1.4・10 章、D-4、1a-9 |
| F-6 | batchmode で書き出し直すと、`Main.cpp` と、足した設定と `Info.plist` のキーはすべて消える。framework は `PostBuildProcessor` が 1 回ずつ足し直す | 1a-9 の M-6 |
| F-7 | IL2CPP では P/Invoke が `GameAssembly` に入り、C ABI のリンクが要る。ターゲットのリンクの段は効かず、`il2cpp --linker-flags` に capi の本体のパスを 1 つの値で渡す。`GameAssembly.xcodeproj` が書き出しの直下にでき、`FindPbxprojPath` が「more than one」で止まる。組むには共有の scheme が要る | 1a-9 の M-2 |
| F-8 | このエディター（6000.4.2f1）には macOS の IL2CPP が入っていない（Mono だけ）。6000.0.44f1 には入っている | `PlaybackEngines/MacStandaloneSupport/Variations` |
| F-9 | Mono で Hardened Runtime を入れると `com.apple.security.cs.allow-jit` が要る（無いと起動の途中で止まる）。ad-hoc の署名では `UnityPlayer.dylib` が Library Validation で拒まれる | 1a-9 の M-11 |
| F-10 | Player Settings の macOS の最小は 12.0（`macOSTargetOSVersion`）。2.0.0 の framework は 15.0 | `ProjectSettings.asset:583`、F-3 |
| F-11 | 今の macOS の C# はブリッジの 44 関数（Clipboard 15、Notification 21、Dialog 6、Share 2）と JSON。公開 API に JSON とブリッジの形が出ている: `MacClipboardJsonBuilder`・`MacNotificationJsonBuilder`・`MacShareJsonBuilder`・`MacNotificationAuthorizationStatusParser`・`MacNotificationJsonResult`（public）、`MacDialogManager` の public の delegate 6 つ | 棚卸し（2026-12-01） |
| F-12 | `MacDialogManager` と `MacNotificationManager` は `#if UNITY_STANDALONE_OSX` で、Editor では組まれない。Dialog の C# は buttons と options を Newtonsoft.Json で JSON にしている（package.json の依存に無い）。macOS の Dialog のテストは 1 つも無い | 同上、`testing.md` 245 行 |
| F-13 | iOS と macOS の C ABI は、両方にある 80 の名前のうち 17 が ABI か意味で違う（Clipboard の copy・append・clear・create_pasteboard・detect、Dialog の alert の要求と `result_button`、Notification の trigger・category・schedule・permission のビット・status、Share の要求）。同じ名前の定数で値が違うもの（trigger の種類、パターンのビット）もある。macOS だけの関数は 24 | 宣言の調べ（ヘッダーの実物で確かめた） |
| F-14 | 接頭辞の無い型 9 つ（`NotificationPayloads.cs` の 5 型、`MacDialogManager.cs` の `DialogButtonsWrapper`・`DialogButton`・`DialogOptions`、`Common/IconConfiguration.cs`）は macOS の C ABI 移行で直すと決まっている（改名して `[MovedFrom]`、`[Obsolete]` の別名は置かない） | `artifact/topics/os-prefix-violations/README.md` |
| F-15 | macOS には Player のテストの仕組みが無い（`testing.md` の層 0・2b）。テストはこの私物の Mac で動き、アプリを起動する確かめは毎回 4 項目を示して許可が要る。native-toolkit の tart の VM（macOS 15.8.3、Unity なし）では区分 2・3 を許可なしに流せるが、VM の起動・複製は 1 回ごとの許可 | native-toolkit `agent-rules/device-testing.md` |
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
- 入れ方: 印の行（`// native-toolkit: notification install (begin)` 〜 `(end)`）で囲んだ断片を、`PlayerMain(` の呼び出しの直前に入れる。既に印があれば入れ替える（Append の書き出しでも二重にならない）。`Main.cpp` の形が想定と違えば（`PlayerMain(` が 1 回でない）止める
- **入れない設定**: iOS の I-2 と同じ定義 `NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL`（Editor のコンパイルの `#if`）。定義があれば入れず、前に入れた印の行を消す。外した利用者は自分で `willFinishLaunching` までに呼ぶ契約（マニュアル）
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
- 接頭辞の無い 9 型は 3-0 では動かさない（段 4 で改名と一緒に）
- 3-0 の確かめに macOS の書き出し（Mono）と xcodebuild を入れる（`#if` の中は Editor で組まれない）

### MU-10 切り替えの順

- **案**: iOS の I-11 の案 D と同じ。段 3-0 の後に**先に切り替える（段 3-S）**: xcframework を 2.0.0 にし、ブリッジの `DllImport` を消し、4 機能はまだ「macOS 以外か Editor では使えない」と同じ失敗に落とす（Dialog と Notification は今その経路を持たないので仮の経路を足す。結果を返す API は必ず「使えない」で完了する）。その後で機能を 1 つずつ C ABI に移す。**どのコミットでも macOS の書き出しが組めて起動する**
- 3-S から最後の機能までの間、このブランチの macOS では移していない機能が「使えない」。ブランチの途中だけで、リリースはしない

### MU-11 Player のテストを流す仕組み

macOS には仕組みが無い（F-15）。iOS は段 2 で `verify_unity_ios.sh`（Player のテスト）と UI の自動化（XCUITest の手伝い役）を作り、いちばん大きな作業になった。

- **案（推奨）**: **1a-9 の形を広げる**（F-16）
  - `scripts/verify_unity_mac.sh`: Unity の書き出し（`-activeBuildProfile`、`NATIVE_TOOLKIT_DIST_ROOT`）→ MU-1 の口が入れたことの照らし → xcodebuild → 起動前の確かめ（framework、symlink、`otool -L`、`codesign --verify --deep --strict`、entitlement）。ここまでは許可なしで、各コミットの層 0 にする
  - Player のテスト: Unity の Test Runner の Player は使わず、**テスト用のシーンが起動の引数で手順を選び、結果を container のファイルに書く**（1a-9 の `Ntk1a9Probe` の形）。スクリプトの `--run` は、流すものの一覧と 4 項目を出して許可の ID を受けたときだけ起動する（iOS の `--dry-run` / `--approved` と同じ形）。起動の前に同じ bundle id の別のコピーが LaunchServices に無いことを確かめる（F-16）
  - システムの画面（アラート、パネル、ピッカー、通知の許可、バナー）は、**自動で閉じる・取り消す**手順（`ntk_dialog_cancel`、Share の閉じ方）を既定にし、押す操作が要るものだけ利用者の手にする（1a-9 と同じ）。XCUITest の手伝い役は作らない
  - VM: 使うかは段 2 で決める（VM に Unity は無いので、ここで組んだ `.app` を `ssh` と `tar` で写す。VM の起動は毎回の許可）
- **退けた案**: iOS と同じ XCUITest の手伝い役を作る。私物の Mac で XCUITest を動かすには画面の共有の設定や集中モードの準備が毎回要り、手伝い役の仕組みも大きい。必要が出たら段 4 の後に考える
- 1.x の記録（iOS の I-12・段 3-R）: **取らない**ことを推す。1.x の振る舞いは 1a-9 と既存のマニュアルの記録で足りるとし、2.0.0 の確かめを機能の設計書の項目の表で行う。1.x と比べたい項目が機能の設計で出たら、その機能の段で基準のコミット `3a337d8` の写しで記録する

### MU-12 C# の宣言とヘッダーの照合

- **案**: iOS の I-15 と同じ。EditMode のテストで、反射で集めた `[DllImport("__Internal")]` の `ntk_` の名前が、`dist/<VERSION.txt の dist_version>/mac/include/NativeToolkitC/*.h` にすべてあり、数が期待と等しいことを照らす。構造体は `Marshal.SizeOf` / `OffsetOf` をヘッダーの配置（`#pragma pack(8)`）と照らす。dist が無い環境では飛ばす
- iOS と同じ名前で値の違う定数（F-13）は、C# の定数をヘッダーの値と照らす（ヘッダーの `= 値` を読む）

### MU-13 Hardened Runtime と署名

- **案**: パッケージは entitlement を足さない（利用者の書き出しの設定）。マニュアルに「Mono で Hardened Runtime を入れるなら `com.apple.security.cs.allow-jit`、`disable-library-validation` は要らない、ad-hoc では動かない」を書く（F-9）。段 3-E で、本物の 2.0.0 で Team の署名と Hardened Runtime と sandbox の起動を確かめる

### MU-14 利用者の形での確かめ

- **案**: iOS の I-17 と同じ。ビルドの処理・asmdef・パッケージの道に触る段の終わり（段 1、3-S、4）に、使い捨てのプロジェクトに `git+file:///<このリポジトリ>?path=Packages/com.jonghyunkim.nativetoolkit#<コミット>` で入れて、コンパイル、書き出し、MU-1 の口（framework・symlink の作り直し・`Main.cpp`）、xcodebuild を確かめる。3-S と 4 では許可を得て起動もする

## 3. 段の分け方

| 段 | 中身 | 起動（許可） |
|---|---|---|
| 0 | 移す前の基準（EditMode、Editor の PlayMode）。macOS の書き出しと xcodebuild（1.3.0） | - |
| 1 | スパイク（コミットしない写しで）: `dist/1.15.0` の 2 つを入れ、MU-1 の口（`NativeToolkit.Editor` の post-build）と MU-2 の `Main.cpp` の差し込みと MU-3 の IL2CPP を試作し、Mono と IL2CPP で `ntk_version() == 0x020000`、install が `NONE` を返すこと、書き出し直しと Append で二重にならないこと、MU-1 の「Create Xcode Project でない」の扱い（Test Runner の Player のビルドを含む）、MU-5、MU-14 の形。結果で MU-1・MU-2・MU-3 を決める | 1 回 |
| 2 | `scripts/verify_unity_mac.sh`（MU-11）の層 0 と、テスト用のシーンの手順の口、許可の ID の形。1.x のまま最小の手順（各機能を呼べる）で流す | 仕組みを確かめるとき 1 回 |
| 3-0 | 4 機能の型を `Runtime/macOS/<Feature>/` に移す（MU-9）。`using` を直す。EditMode・Editor の PlayMode・書き出しが基準と同じ | - |
| 3-S | 切り替え（MU-10）: MU-1 の口・MU-2・MU-3・MU-5・MU-6 の共通部・MU-12 の照合を入れ、`VERSION.txt` を 1.15.0 にし、xcframework を替え、ブリッジの宣言と `PostBuildProcessor` の macOS の部分を消し、最小を 15.0 にする。4 機能は「使えない」に落ちる。`ntk_version` と install を起動で確かめ、MU-14 の形でも | 1 回 |
| 3 | 機能ごとに: **写し方の設計 → レビュー → 実装 → EditMode・Editor の PlayMode・書き出し → 起動の手順（許可）→ 実装のレビュー → 実装結果**。順は Dialog → Share → Clipboard → Notification（iOS と同じ）。各機能で `common.md` と `testing.md` を直す | 機能ごとに 1 回以上 |
| 3-E | 本物の 2.0.0 で Team の署名、Hardened Runtime（`allow-jit`）、sandbox の起動。IL2CPP の起動 | 1 回 |
| 4 | 後片付け: JSON Builder 2 つの削除と接頭辞の無い 9 型の改名（MU-8）、メニュー（MU-1）、マニュアル（動作環境 macOS 15.0、Create Xcode Project、`Main.cpp` と入れない設定、Hardened Runtime、移行ガイド）、**backend・Unity の版・アーキテクチャごとの通しの表**（企画の 2c の行）、MU-14 の形の起動、リリースの照合の macOS の行、リリース | 1 回以上 |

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
2. MU-11: Player のテストを 1a-9 の形（XCUITest の手伝い役なし、システムの画面は自動で閉じるか利用者の手）にするか（推奨: そうする）。1.x の記録を取らないか（推奨: 取らない）
3. MU-1: 「Create Xcode Project」でない macOS のビルドを止めるか（推奨: 止める。段 1 で Test Runner の扱いを見てから確定）
