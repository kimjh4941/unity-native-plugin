# macOS の C ABI 移行: 段 1（スパイク）の結果 v1

- 記録日: 2026-12-01
- 計画: [../designs/2026-12-01-macos-c-abi-2c-plan-design-v2.md](../designs/2026-12-01-macos-c-abi-2c-plan-design-v2.md) の段 1 と、8 章の R2-1〜R2-3
- 形: コミットしない写し（`<w>/s1/proj`。このリポジトリの `7f115b6` の APFS の複製）。試作のコードと手順の写しは [../probe-s1/](../probe-s1/)
- 配布物: native-toolkit `dist/1.15.0/mac`（`cc4221ac`、ヘッダーを直す前の版）。`Plugins/macOS/VERSION.txt` を `dist_version: 1.15.0`、`xcframeworks: mac-native-toolkit-2.0.0.xcframework, mac-native-toolkit-capi-2.0.0.xcframework` にした
- 環境: この Mac は macOS 26.7.3、Unity 6000.4.2f1（Mono）、Xcode 26.6。VM は 15.8.3（`ntk-macos-15-new`）と 26.6.2（`ntk-macos-26`）
- 状態: **済み**。IL2CPP は、口が C ABI を `GameAssembly` にリンクできることまで確かめた。起動は段 3-S（1.x のブリッジの宣言を消した後）

## 試作したもの

| もの | 中身 |
|---|---|
| `Editor/macOS/MacXcodeProjectSetup.cs`（`NativeToolkit.Editor`） | `IPreprocessBuildWithReport`: macOS のビルドで「Create Xcode Project」が切れていれば `BuildFailedException` で止める。`IPostprocessBuildWithReport`: `MacXcodeProjectFrameworks.Apply`（写す・リンク・Embed・run path・symlink の作り直し）、`Main.cpp` の差し込み、IL2CPP なら `GameAssembly` の il2cpp の呼び出しに `--linker-flags` を足す |
| `Editor/macOS/MacMainCppPatch.cs` | 印の行で囲んだ 2 つの塊（ファイルの階層の `extern "C" int ntk_notification_install(void);` と、`return PlayerMain(argc, argv);` の直前の `(void)ntk_notification_install();`）を入れる。印があれば入れ替え、入れない設定なら消す。`PlayerMain(argc, argv)` の呼び出しが 1 回でなければ止める |
| `MacXcodeProjectFrameworks.FindPbxprojPath` | `GameAssembly.xcodeproj` を除いて探す |
| `PostBuildProcessor` | macOS の部分を外した（新しい口が同じことをする） |
| `S1Probe.cs`（確かめのシーン） | 本物の 2.0.0 の C ABI だけを宣言して呼ぶ。`-ntkStep basic` / `cold`、引数なしは通知のクリックで起動したプロセス |

## 結果

| 確かめ | 結果 |
|---|---|
| 最小 macOS の口（MU-5） | `PlayerSettings.macOS.targetOSVersion`（public のプロパティ）がある。反射で確かめた。`MacMinimumVersionCheck` は公開の API で作れる |
| Xcode のプロジェクトとしての書き出し（Mono、release、build steps あり） | 成功。`PreBuildProcessor` が固定のとおり dist/1.15.0 の 2 つを `ditto` で写し（symlink は 5 本ずつ残る）、新しい口が 2 つをリンクして埋め込み、`Main.cpp` に 2 つの塊を 1 回ずつ入れた |
| 同じフォルダーへの書き出し直し | Unity が `Main.cpp` を書き出したままに戻し、口が入れ直した（`changed=True`）。framework の参照（6 ずつ）と `Main.cpp` の塊（1 ずつ）は二重にならない |
| 「Create Xcode Project」でない書き出し（MU-1） | 「native-toolkit needs "Create Xcode Project" for macOS …」で止まった。**ただし止まる前に `PreBuildProcessor`（順番 0）が dist の写しを済ませていた**。確かめ（順番 100）を先に走らせる順番にする |
| xcodebuild（Team の署名、sandbox） | 成功。`.app` に `MacLibrary.framework`（bundle id `com.jonghyunkim.nativetoolkit.MacLibrary`）と `MacLibraryCApi.framework`（`…MacLibraryCApi`）。symlink は 3 本ずつ。`otool -L` に 2 行。実行ファイルは `_ntk_notification_install` を参照する。`codesign --verify --deep --strict` が通る |
| **VM での起動（R2-1）** | 15.8.3 と 26.6.2 の VM で、どちらも起動した（`tar` を `ssh` に流して写し、`open -n`）。`ntk_version` = `0x020000`。`Main.cpp` で入れた後なので C# からの `ntk_notification_install()` は `NONE`（0）、`add_interaction_listener` は 0。許可の状態の取得と `get_launch_response` は、完了と `release` が 1 回ずつ main で、戻った後に来た。普通の起動の launch response は null。VM の中の物は消し、`sync` してから止めた |
| **git の URL の形（MU-14）** | 写しの git に試作をコミットし、使い捨てのプロジェクトに `git+file` で入れて書き出した（build steps の define なし）。新しい口が動き、`PackageCache` で 0 本になった symlink を 5 本ずつ作り直し、`Main.cpp` に入れ、xcodebuild と `codesign --verify --deep --strict` が通った。組まれたアセンブリは `NativeToolkit.Runtime`・`NativeToolkit.Editor`・`NativeToolkit.BuildTools.Editor` |
| **形 2 のコールドスタート（MU-2、R2-2）** | この Mac で、利用者の許可を得て流した（VM の手伝い役が段 2 まで無いため）。別のコピー（`out-gitb`）は利用者の許可を得て登録から外した。2 回目で通った: 予約の約 6 秒後に終了、バナーのクリックで同じコピーが起動し、`Awake` で登録した受け手に `id=s1-cold action=com.apple.UNNotificationDefaultActionIdentifier is-launch=1` がちょうど 1 回、`get_launch_response` も `s1-cold`・`is-launch=1` |
| IL2CPP（MU-3。6000.4.2f1 に利用者がモジュールを入れた） | 書き出しは成功し、口が `GameAssembly` の il2cpp の呼び出しに `--linker-flags="$PROJECT_DIR/…/MacLibraryCApi.framework/MacLibraryCApi"` を 1 つ足した。**6000.4.2f1 の書き出しは il2cpp の引数を `ARGS=( --compile-cpp … )` の配列で組み、`"$IL2CPP" "${ARGS[@]}"` で呼ぶ**（6000.0.44f1 は `"$IL2CPP" --compile-cpp …` を直に書く）。最初の試作は 6000.0 の形だけを探して止まった（黙って通らない作りだった）。`--compile-cpp` の直後に足す形に直し、両方に効く。6000.4.2f1 の書き出しの il2cpp の呼び出しは arm64 の 1 つだけ（6000.0.44f1 は x86_64 と arm64 の 2 つ）。`GameAssembly` のリンクで未定義になったのは**ちょうど 44 個で、すべて 1.x のブリッジの関数**（Notification 21、Clipboard 15、Dialog 6、Share 2）。`ntk_*` の未定義は 0。Mono は呼ぶまで探さないが、IL2CPP はリンクで全部を解くので、1.x の宣言が残る間は IL2CPP で組めない。managed code stripping を High にしても 1.x の Manager は落ちなかった。**IL2CPP の起動は段 3-S（宣言を消した後）と 3-E で確かめる**。`GameAssembly` の scheme を先に単独で組んでも、アプリの scheme が `GameAssembly` をもう一度組み、`.o.tmp` の名前の変更の誤りが出た（組み方は段 3-S で決める） |

### 形 2 の 1 回目（通らなかった回）

確かめのシーンが許可の求めの答えを 60 秒しか待たなかった。利用者が「許可」を押したのは求めから約 62 秒後で（通知センターのバナーの「オプション」から押す形）、その前の 64 秒の時点で読み直した状態は `1`（denied）だった。シーンは許可が無いと判断して予約をやめた。**許可を求めている間（答える前）に `get_authorization_status` が `1` を返した**ことは、Notification の設計で扱う（1.x の振る舞いと比べる）。待ちは 300 秒に直した。

native-toolkit-1e の答え（2026-12-01）: ライブラリの写し方ではない。C ABI は `MacNotificationManager.getAuthorizationStatus` を通り、`UNNotificationSettings.authorizationStatus` をそのまま写す（native-toolkit `NotificationRepositoryImpl.swift` 315 行あたり、`.denied` → 1）ので、1 は system が返した値。答える前の値は native-toolkit でも測っていない（TM-1・MM-13 は求める前と答えた後だけ）。「求めた時点で通知の設定に『切』で登録され、答えるまで denied」という読みは推測。**Notification の設計では「求めた後、答えるまでの間は denied が返りうる。答えは `request_permission_async` の完了で受け取る」と書く**（native-toolkit の提案）。測りが要るときは native-toolkit の試作 `artifact/topics/macos-c-abi/results/probes/2-tm1-notification/`（`status`、`--request-after`）を VM で使える

## 決めたこと（計画書の MU-n）

- **MU-1**: 口は `NativeToolkit.Editor` の `IPreprocessBuildWithReport` と `IPostprocessBuildWithReport` で作れる。git の URL の利用者でも動く。直の `.app` のビルドは止める（利用者の判断どおり）。止める確かめは `PreBuildProcessor` より先に走らせる。Test Runner の Player のビルドへの影響は、このリポジトリでは macOS の Player のテストを流していないので実測していない。利用者が macOS で Test Runner の Player を流すと止まる（マニュアルに書く）
- **MU-2**: **形 2**（`main` の中で `PlayerMain` の前に直に呼ぶ）に決める。差し込みは印の 2 つの塊
- **MU-5**: `PlayerSettings.macOS.targetOSVersion` で確かめる
- **MU-14**: 写しの git の使い捨てのコミットで確かめる形で足りる
- **MU-3**: `--compile-cpp` の直後に `--linker-flags` を足す形に決める（6000.0 と 6000.4 の両方の書き方に効く）。起動は段 3-S で確かめる。6000.4.2f1 の IL2CPP の書き出しが arm64 だけなのは、Player Settings の macOS のアーキテクチャの設定によるかを 3-S で見る
