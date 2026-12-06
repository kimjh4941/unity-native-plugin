# macOS C ABI 1a-9: 本物の Unity の書き出しで雛形を確かめた結果

- 記録日: 2026-11-23
- 依頼: native-toolkit-89（もと native-toolkit-dc）の申し送り `native-toolkit/artifact/topics/macos-c-abi/results/2026-11-23-macos-c-abi-unity-handoff-1a9.md`（ブランチ `feature/NTKIT-19`、`90f3bfd1`）。M-1〜M-12
- 状態: **M-1〜M-12 すべて済み**（2026-11-23 01:10〜04:42。起動する確かめは、利用者の許可を組ごとに得て 04:16〜04:41 に流した）
- この Mac の名前・ユーザー名・ホームのパス・Team ID は書かない（申し送りの 0 章）。パスは `<w>/…`（作業の場所）か `<名前>.app/…` で書く

## 環境

| もの | 値 |
|---|---|
| macOS | 26.7.3（25G342） |
| Unity | 6000.4.2f1（Mono。macOS の IL2CPP は入っていない）、M-2 だけ 6000.0.44f1（IL2CPP あり） |
| Xcode | 雛形の組み立てと Unity の書き出しの組み立ては 26.6（17F113）。M-12 の段 A・B と smoke の C の利用者は 26.3（17C529） |
| 雛形 | `BUILD-INFO.txt` の `built: 2026-11-22T16:09:48Z`、`commit: 3078fcc4`（組んだ時の native-toolkit の HEAD。雛形のソースが最後に変わったのは `90f3bfd1`、未コミットの変更は無い） |
| smoke | `SMOKE PASS` 4 回、`DLOPEN PASS` 2 回（`ok` 226 行、失敗 0） |
| このリポジトリ | `3a337d8`（`macos-c-abi-handoff` の直しが入った版） |
| 作業の場所 | `<w>` = どちらのリポジトリにも入れない作業のフォルダー。プロジェクトの写し、試しの dist（`<w>/dist/9.9.9/mac`）、書き出し、組んだ `.app` を置く。使ったスクリプトは `../probe-1a9/` に写した |

## 組み方（申し送りの 2 章との違い）

- プロジェクトの写し（APFS の複製）の `Plugins/macOS/VERSION.txt` を `dist_version: 9.9.9`、`xcframeworks: ntk-probe-mac-1.0.0.xcframework, ntk-probe-mac-capi-1.0.0.xcframework` にし、`NATIVE_TOOLKIT_DIST_ROOT=<w>/dist` で書き出した（ビルドの段の経路）。`PreBuildProcessor` が 1.x の `unity-mac-native-toolkit-1.3.0.xcframework` を消した
- 書き出しは `Ntk1a9Build.Export`（batchmode）。確かめのシーンだけ、bundle id `com.jonghyunkim.nativetoolkit.probe1a9`、product name `NtkProbe1a9`、ウインドウ（1280×800）、release、Mono。シーンの C# は `Ntk1a9Probe.cs`（`#if UNITY_STANDALONE_OSX && !UNITY_EDITOR`）を `RuntimeInitializeOnLoadMethod` で足す。手順は `-ntkStep <M-n>` で選び、起動の 3 秒後に始める
- 書き出しを形ごとに `ditto` で写し、`Main.cpp` を見本に置き換え、`Info.plist` に `NTKProbeBuildToken`、product name のターゲットに `GCC_PREPROCESSOR_DEFINITIONS = ($(inherited) NTK_1A9_INSTALL_AT=n)`、`ENABLE_APP_SANDBOX = YES`、`ENABLE_HARDENED_RUNTIME`、署名（Automatic、Apple Development、Team は有効なプロビジョニングプロファイルから取り、表に出さない）を入れた（`patch_export.rb`）。組み立ては Xcode 26.6 の `xcodebuild -target NtkProbe1a9 -configuration Release`
- Team の署名は `-allowProvisioningUpdates` なしで通った。entitlement は `app-sandbox` と `get-task-allow`（Apple Development の署名が足す）

| 形 | 用途 | 印 |
|---|---|---|
| x1 | `NTK_1A9_INSTALL_AT=1`。M-1、M-3、M-5 (1)、M-8、M-9、M-10 | `at1-20261122T161343Z` |
| x0 | `0`。M-4 | `at0-20261122T161641Z` |
| x2 / x3 | `2` / `3`。M-5 | `at2-20261122T161647Z` / `at3-20261122T161652Z` |
| x7 | `1`。M-7 | `m7-at1-20261122T162608Z` |
| h0 / hj / hadhoc | `1`、Hardened Runtime。entitlement 追加なし / `allow-jit` / ad-hoc の署名と `allow-jit`。M-11 | `hr-noent-…` / `hr-jit-…` / `hr-adhoc-…` |
| m2 | IL2CPP（6000.0.44f1）、`1`。M-2 | `il2cpp-at1-20261122T162457Z` |

## 起動前の確かめ（すべての形）

すべての形で通った:

- `.app/Contents/Frameworks/` に `NtkProbeMac.framework` と `NtkProbeMacCApi.framework`
- `otool -L` の実行ファイルに `@rpath/NtkProbeMac.framework/Versions/A/NtkProbeMac` と `@rpath/NtkProbeMacCApi.framework/Versions/A/NtkProbeMacCApi`
- `codesign --verify --deep --strict --verbose=2` が通る。2 つの framework の Team はアプリと同じ
- entitlement に `com.apple.security.app-sandbox` = true。flags は Hardened Runtime なしで `0x0(none)`、h0・hj で `0x10000(runtime)`、hadhoc で `0x10002(adhoc,runtime)`。どの形にも `disable-library-validation` は無い

**申し送りの見込みとの違い**: `.app` の framework の symlink は 4 本ではなく **3 本ずつ**（`Versions/Current`、本体、`Resources`）。Xcode の埋め込み（`RemoveHeadersOnCopy`）は `Headers` だけでなく `Modules` も外す（xcodebuild の `builtin-copy -exclude Headers -exclude PrivateHeaders -exclude Modules`）。`codesign` は通るので、正しい形と見る。

## M-2: IL2CPP（組み立てまで。起動は許可待ち）

- 書き出しの形: **`GameAssembly.xcodeproj` は書き出しのフォルダーの直下**に、アプリの `<フォルダー名>.xcodeproj` と並んでできる。今の `MacXcodeProjectFrameworks.FindPbxprojPath` は「more than one Xcode project」で止まる（2c で直す）
- アプリのプロジェクトは `GameAssembly.xcodeproj` を下位のプロジェクトとして持ち、共有の scheme（`NtkProbe1a9`、`GameAssembly`）で組む前提。`-target` で組むと `GameAssembly.dylib` が組まれず、コピーで止まる。scheme で組んだ
- **`GameAssembly` へのリンクは要る**。IL2CPP は `__Internal` の呼び出しを生成コード（`Assembly-CSharp.cpp`）の中の `ntk_*` の直接の呼び出しにする。アプリにだけリンクして埋め込むと、`GameAssembly` のリンクが `_ntk_version` などの未定義で落ちる（arm64・x86_64 とも）
- **`GameAssembly` のターゲットのリンクの段に足しても効かない**。`GameAssembly.dylib` は、ビルドの段のシェルスクリプトが `il2cpp --compile-cpp` をアーキテクチャごとに呼んで組み、Xcode のリンクの段を使わない。`il2cpp` の `--linker-flags` に、C ABI の framework の本体のパス（`$PROJECT_DIR/unity-native-plugin/Frameworks/ntk-probe-mac-capi-1.0.0.xcframework/macos-arm64_x86_64/NtkProbeMacCApi.framework/NtkProbeMacCApi`）を 1 つの値で渡すと通った。カンマで区切った複数の値（`-F…,-framework,NtkProbeMacCApi`）は、1 つの検索パスとして扱われて効かなかった
- 組んだ後: `GameAssembly.dylib` は `Contents/Frameworks/` にあり、`@rpath/NtkProbeMacCApi.framework/Versions/A/NtkProbeMacCApi` に依存する。`GameAssembly` 自身には `LC_RPATH` が無い（起動で解決できるかは起動の確かめで見る）。埋め込みはアプリの側だけ
- 6000.0.44f1 の新しいプロジェクトの最小 macOS は 11.0 で、15.0 向けの 2 つの framework をリンクするときに `ld: warning: building for macOS-11.0, but linking with dylib … built for newer version 15.0` が出る（6000.4.2f1 の写しは 15.0 で出ない）。2.0.0 を入れるプロジェクトは最小 macOS を 15.0 以上にする必要がある見込み
- `MonoPInvokeCallback` と `byte[]` の受け渡しは、IL2CPP のコンパイル（`Assembly-CSharp.cpp` の生成とリンク）で問題なし。動きは起動の確かめで見る

## M-4: 通知の install の参照が無いホスト（起動前まで）

- x0（`NTK_1A9_INSTALL_AT=0`）の実行ファイルは `_ntk_*` を 1 つも参照しない（`nm -u`。x1 は `_ntk_probe_notification_install_at` だけ）
- プロジェクトとターゲットのどちらにも `OTHER_LDFLAGS` と `DEAD_CODE_STRIPPING` の値が無く、リンクの命令に `-dead_strip_dylibs` も無い
- `otool -L` に 2 つの framework が残る。C# から呼べるかは起動の確かめで見る

## M-6: 書き出し直しで足したものが残るか

batchmode で新しいフォルダーに書き出し、1a-9 の直し（`Main.cpp` の置き換え、`NTK_1A9_INSTALL_AT=1`、sandbox、署名、`Info.plist` の印）を入れてから、同じ設定で同じフォルダーにもう一度書き出した。

| もの | 直した後 | 書き出し直した後 |
|---|---|---|
| `Main.cpp` | 見本（1a-9 の行が 4 行） | **書き出したままに戻った**（0 行） |
| `GCC_PREPROCESSOR_DEFINITIONS`、`ENABLE_APP_SANDBOX`、`DEVELOPMENT_TEAM` | 入っている | **消えた**（`nil`、`nil`、空） |
| `Info.plist` の `NTKProbeBuildToken` | ある | **消えた** |
| 2 つの xcframework（リンクの段、埋め込みの段、ファイルの参照、検索パス） | 1 回ずつ | `PostBuildProcessor` が足し直し、**1 回ずつ**（二重にならない） |

batchmode の書き出しは、前の書き出しを置き換える（追記しない）。GUI で書き出したときの置き換えか追記かの問いは見ていない。2c の `PostBuildProcessor` は、通知の install の行を毎回 `Main.cpp` に足す形が要る（試していない）。

## M-12: コピーの経路で symlink が残るか

前回の `stage_a.sh`・`stage_b.sh` の写しを、置く物・`VERSION.txt`・探す名前を `ntk-probe-mac-1.0.0`・`ntk-probe-mac-capi-1.0.0`（`NtkProbeMac`・`NtkProbeMacCApi`）に直して流した（1.3.0 は入れない。段 A は release の 1 回）。照らした framework: `NtkProbeMac`、`NtkProbeMacCApi`。雛形: `built 2026-11-22T16:09:48Z`。

| 段 | `NtkProbeMac` | `NtkProbeMacCApi` |
|---|---|---|
| 試しの dist | 5 本（`Headers`・`Modules`・本体・`Resources`・`Versions/Current`） | 5 本 |
| 段 A: `Plugins/macOS`（`PreBuildProcessor` の `ditto`） | 5 本 | 5 本 |
| 段 A: 書き出し | 5 本 | 5 本 |
| 段 A: `.app` | 3 本（`Headers`・`Modules` は Xcode が外す） | 3 本 |
| 段 B: git（mode 120000） | 5 本 | 5 本 |
| 段 B: `Library/PackageCache` | **0 本**（ファイルは 13） | **0 本**（ファイルは 10） |
| 段 B: 書き出し（`MacFrameworkPatcher`。作り直し） | 5 本（「Put back 5」） | 5 本（「Put back 5」） |
| 段 B: `.app` | 3 本 | 3 本 |

- `xcodebuild` は段 A・B とも成功。`.app` と 2 つの framework で `codesign --verify --deep --strict` が通る
- AssetDatabase の取り込みで、symlink の警告も二重の取り込みも無い。段 B で出た警告は、前から知っている `Plugins/Android/com.jonghyunkim.nativetoolkit.androidlib.meta` の「immutable なので消せない」（7 回。macOS と関係ない）だけ

## 起動する確かめ

利用者の許可を 4 つの組（A: M-1+M-3・M-2・M-4・M-5・M-11、B: M-8、C: M-9・M-10、D: M-7）で得て流した。準備（画面のロックを止める、触らない、M-7 の集中モード）は利用者がした。各回は `run_step.sh`（起動の前に `pgrep` で試すアプリのプロセスが無いことを確かめ、`open -n` で起動、終わるのを上限付きで待つ）で流し、sandbox の container の中のログのファイルから、ホームとユーザー名を伏せた写しを取った。写した後、container のログのファイルは消した。

Unity の `persistentDataPath` は、sandbox では `~/Library/Containers/<bundle id>/Data/Library/Application Support/<bundle id>/` だった（会社名と product name の道ではない）。

### M-1: 組み込みと `__Internal`（Mono、x1）— 合格

- 起動前の確かめはすべて通った（上の節）
- (1) `version=131072`（`0x020000`）
- (2) `describe`: `capi=NtkProbe1a9.app/Contents/Frameworks/NtkProbeMacCApi.framework/Versions/A/NtkProbeMacCApi`、`core=NtkProbe1a9.app/Contents/Frameworks/NtkProbeMac.framework/Versions/A/NtkProbeMac`、`sandbox=1`、`app-bundle=1`、`nsapp=PlayerApplication`、`window=PlayerWindow`、`build-token=at1-20261122T161343Z`
- (3) `call tag=11 returned=0` → `echo tag=11 value=11 called-on-main=1 after-return=1 … managed-main=1`（1 回）→ `release tag=11 after-return=1`（1 回）。完了と `release` は同じフレーム（`last-frame=1578`）
- 起動で落ちない。`.app` の symlink は 3 本ずつ、`otool -L` に 2 行、`codesign --verify --deep --strict` が通る

### M-2: IL2CPP（6000.0.44f1）— 合格

- 起動して M-1 の (1)〜(3) と同じ値: `backend=il2cpp`、`version=131072`、2 つの framework が `<名前>.app/Contents/Frameworks/`、`sandbox=1`、echo と `release` が 1 回ずつ main で `after-return=1`
- `GameAssembly.dylib` は `LC_RPATH` を持たないが、`@rpath/NtkProbeMacCApi.framework/…` は起動で解決できた（アプリの実行ファイルの `@executable_path/../Frameworks` で見つかった見込み）
- `GameAssembly` へのリンクは要る（上の M-2 の節）。`MonoPInvokeCallback` の static のコールバックと `byte[]` の受け渡しで困ったことは無い

### M-3: C# が main スレッドで動くか — 合格

| 場所 | `pthread-main` | `managed-main` | `nsapp` |
|---|---|---|---|
| `Awake` | 1 | 1 | 1 |
| `Start` | 1 | 1 | 1 |
| `Update`（最初の 1 回） | 1 | 1 | 1 |
| コルーチン | 1 | 1 | 1 |
| `OnApplicationFocus` | 1 | 1 | 1 |
| `OnGUI` のボタンのクリック（利用者が押した） | 1 | 1 | 1 |
| `Task.Run` | 0 | 0 | 1 |

`tid` は main で同じ値。`Task.Run` から呼んだ echo（tag 31）は、完了 `called-on-main=0 after-return=1 managed-main=1` → `release after-return=1 managed-main=1` の順に 1 回ずつ。例外の行は無い。

### M-4: 通知の install の参照が無いホスト（x0）— 合格

実行ファイルが `_ntk_*` を参照せず、`-dead_strip_dylibs` も無い形で、`otool -L` に 2 つが残り、C# の `ntk_version()` が `131072`、`ntk_probe_describe()` が M-1 と同じ形の値（`build-token=at0-…`）を返した。Mono の `__Internal` は、実行ファイルが参照しない framework の記号も見つける。

### M-5: `Main.cpp` で `PlayerMain` の前に install — 1・2・3 とも合格

3 つの形とも、`add_listener tag=51 returned=0`、`installed=1 delegate=NtkProbeNotificationProxy previous=nil`、`listener_remove` の後に `release tag=51`（1 回）。アプリはいつもどおり動き、自分で終わった（ウインドウ、描画、終了に変わったところは無い）。`NSApp` のクラスは `PlayerApplication`。

| 形 | 記録（起動からの ms） |
|---|---|
| 1 | +0 recording starts nsapp=false → +1 install_at 1: observer for willFinish → +62 willFinishLaunching isActive=true → +62 install main=1 nsapp=1 app-class=PlayerApplication active=1 -> installed → +114 didFinishLaunching launchUserNotificationKey=false → +762 didBecomeActive |
| 2 | +0 recording starts nsapp=false → **+0 install main=1 nsapp=0 app-class=nil active=0 -> installed** → +47 willFinishLaunching → +96 didFinishLaunching → +657 didBecomeActive。その後の `describe` は `nsapp=PlayerApplication` |
| 3 | +1 install_at 3: observer for didFinish → +58 willFinishLaunching → +113 didFinishLaunching → +113 install main=1 nsapp=1 -> installed → +714 didBecomeActive |

`build-token`: `at1-20261122T161343Z`、`at2-20261122T161647Z`、`at3-20261122T161652Z`。

### M-7: 通知のクリックでのコールドスタート（形 1、x7）— 合格（4 回目）

| 回 | 結果 |
|---|---|
| 1 | 許可の状態は `0`（notDetermined）。`request_permission` で求めが出て、利用者が「許可」を押し、`notification-done tag=71 error=0 granted-or-status=1`、続けて tag 77 で `2`（authorized）。予約（tag 72）は `error=0` と `release`。ただし予約から終了まで 36 秒かかり、20 秒より後で終わった。**コールドスタートでないので判定から外した** |
| 2 | 予約から約 10 秒で終了。終了から 120 秒の間に試すアプリは起動しなかった。その後、通知のクリックで **M-11 の h0 のコピー**（Hardened Runtime で entitlement なしの、起動の途中で止まる形）が起動していたのを見つけた（同じ bundle id の別のコピー）。止まっていたので終わらせた。判定から外した |
| 3 | 上の h0 が残っていて起動しなかった |
| 整理 | 利用者の許可を得て、x7 以外の 8 つの `.app` を `lsregister -u` で登録から外し、名前を `.app.parked` に変えた（消していない） |
| 4 | 下のとおり合格 |

4 回目（許可の状態は最初から `2` で、求めは出ていない）:

- 1 つ目のプロセス: 予約 `error=0`、`release tag=72`、予約から約 7 秒で利用者が Cmd-Q。`pgrep` でプロセスが無くなったことを確かめた
- バナーのクリックで起動したプロセス: `build-token=m7-at1-20261122T162608Z`（x7）、前と違う pid。`Start` で受け手 74 を登録し（`returned=0`）、`event kind=0 id=m7-cold action=com.apple.UNNotificationDefaultActionIdentifier text-length=-1 launch=1 listener-tag=74` が**ちょうど 1 回**。`get_launch_response` は `returned=0 id=m7-cold action=com.apple.UNNotificationDefaultActionIdentifier`
- 記録の順（起動からの ms）: +1 install_at 1 → +94 willFinishLaunching isActive=true → **+94 install -> installed** → +185 didFinishLaunching **launchUserNotificationKey=true** → **+894 didReceive id=m7-cold library=true main=1 active=true** → +896 didBecomeActive。`didReceive` は `didFinishLaunching` の約 710 ms 後（1a-8 の VM の測りの 40〜50 ms より遅い。Unity の起動の処理が間に入る見込み）
- (7) 温かい起動: `m7-warm` を予約し、利用者がほかのアプリを前に出してバナーをクリック。`event … id=m7-warm … launch=0 listener-tag=74` が 1 回。記録は `didReceive id=m7-warm … active=false` → `didBecomeActive`
- (8) 全部外した後の保持: `release tag=74`（外し終えた、C# の ms=51925）→ 記録の `didReceive id=m7-held … active=true`（C# が記録の中に見つけたのは ms=78946）→ 2 秒後に受け手 76 を登録（ms=80947）→ `event … id=m7-held … launch=0 listener-tag=76` が 1 回（ms=80948）→ `release tag=76`。**保持を通って 1 回届いた**
- 許可の求めは 1 回目に出た（利用者が「許可」を押した）。バナーは 4 回目で 3 回とも出て、利用者がクリックした。通知の設定に `NtkProbe1a9` の項目が増えた（消すかどうかは利用者の判断）

### M-8: Dialog の間に描画とループが止まるか（x1）— 合格

| 形 | echo（2 s / 4 s） | アラートの完了 | 開いている間のフレーム |
|---|---|---|---|
| A'（tag 81〜83、8 s で自動で閉じる） | **開いている間に** main で 1 回ずつ（記録の `runModal enter` +6044 ms → echo 82 +8120 → echo 83 +10219 → `auto-close ours=true` +14047 → `return` +14055）。`release` が続く | `error=6 button=-1`、`release` 1 回 | **進み続けた**（呼んだ時 3139 → 2 s 後 5303 → 4 s 後 7454 → 閉じた時 11998） |
| A（tag 84〜86、GCD の中から） | **閉じた後に**まとめて届いた（`return` +24083 → echo 85・86 +24104） | `error=6 button=-1` | 進み続けた（14184 → 23413） |
| A'、`runInBackground=true`（tag 87〜89） | 開いている間に 1 回ずつ | `error=6 button=-1` | 進み続けた（37354 → 46295） |
| A'、自動で閉じない（tag 80） | — | 利用者が「No」を押して `error=0 button=1`、`release` 1 回 | 進み続けた（フォーカスが外れていた間だけ止まった） |

- 記録の `runModal enter`: `entry=A' mode=kCFRunLoopDefaultMode fullScreen=false stack=NtkProbeMac:NtkProbeMac < … < CoreFoundation:__CFRUNLOOP_IS_CALLING_OUT_TO_A_BLOCK__ < CoreFoundation:__CFRunLoopDoBl…`。A は `… < libdispatch.dylib:_dispatch_call_block_and_release < …`
- `runInBackground` は既定で `False`。アラートが開いている間も `isFocused=True` のまま（M-8 では `OnApplicationFocus` が来なかった）。M-9 では、アラートが key window になって `focus=False` が来た回がある
- フレームは約 1000 fps で回っていた（release、VSync なしの見込み）。**Unity のプレイヤーのループは、`runModal` の間も止まらなかった**（A でも）

### M-9: 全画面の上に Dialog と Share（x1）— 記録

| 形 | アラート（tag 91 / 93、5 s） | ピッカー（tag 92 / 94、5 s） | 利用者の目 |
|---|---|---|---|
| `FullScreenWindow` | `error=6 button=-1`、`release` 1 回。記録 `fullScreen=true`。開いている間の `describe` は `window=_NSAlertPanel key=1` | `error=0 chosen=0 service=null`、`release` 1 回。記録 `share show event=13 key=true active=true fullScreen=true`、`share auto-close open=true` | 両方ともゲームの上に見えた。Space は移らない |
| `MaximizedWindow` | 同じ | `error=0 chosen=0`（`share show event=8`） | 全画面のまま上に見えた |

`Screen.fullScreenMode = MaximizedWindow` にした後も `describe` は `fullScreen=1` のままだった（macOS の Unity の最大化は、全画面から戻さなかった）。

### M-10: Share を出す文脈（x1）— 合格

| 手順 | 結果 |
|---|---|
| (1) 起動の 3 秒後の `Update` | 出た。`error=0 chosen=0`、`release` 1 回。記録 `share show event=13 key=true active=true`、`share auto-close open=true` |
| (2) `OnGUI` のボタン（利用者が押した） | 出た。`error=0 chosen=0`、`release` 1 回。記録 `share show event=2`（左ボタンを離した時）、`auto-close open=true` |
| (3) `runInBackground=true`、利用者がほかのアプリを前に出し、5 秒後 | 呼んだ時 `isFocused=False`。**`error=6`（NOT_FOREGROUND）**、`release` 1 回。記録 `share no window active=false`。ピッカーは出ない |

### M-11: Hardened Runtime と sandbox — 合格（`allow-jit` が要る）

| 形 | 結果 |
|---|---|
| (1) entitlement 追加なし（h0） | **落ちずに止まる**。起動の途中（`NSApplication` の `didFinishLaunching` の受け手の中の Mono の初期化）で、Mono のシグナルの処理を繰り返し、CPU 98% で回り続けた。C# の行は 1 行も出ない。60 秒後に終わらせた（`sample` で見た。crash の記録は無い） |
| (2) `com.apple.security.cs.allow-jit` だけ（hj） | 起動した。M-1 と同じ値（`version=131072`、2 つの framework、`sandbox=1`、echo と `release` が 1 回ずつ `after-return=1`）。`allow-unsigned-executable-memory` は要らなかった |
| (4) ad-hoc の署名と `allow-jit`（hadhoc） | 起動の時点で dyld が止めた: `Library not loaded: @executable_path/../Frameworks/UnityPlayer.dylib … not valid for use in process: mapping process and mapped file (non-platform) have different Team IDs`。最初に拒まれたのは雛形ではなく `UnityPlayer.dylib` |

- hj の実効の entitlement: `app-sandbox`、`cs.allow-jit`、`get-task-allow`（Apple Development の署名が足す）。`disable-library-validation` は無い。flags は `0x10000(runtime)`。2 つの framework の Team はアプリと同じ
- `disable-library-validation` は足していない

## まとめ（申し送りの 5 章の型）

```
macos-1a9 results (unity-native-plugin, <このファイルを入れたコミット>)
probe: built 2026-11-22T16:09:48Z, commit 3078fcc4 (probe sources 90f3bfd1), smoke 4 SMOKE PASS + 2 DLOPEN PASS   Unity 6000.4.2f1 (+ IL2CPP editor 6000.0.44f1)   Xcode 26.6 (probe and app builds; 26.3 for M-12 and the smoke consumer)   macOS 26.7.3
M-1: pass  version=131072  describe-paths=Contents/Frameworks both sandbox=1  echo: once=yes release=1 main=yes after-return=1 same-frame=yes  links-in-app=3,3 (Headers and Modules removed by Xcode)  verify=ok
M-2: pass  gameassembly-project=next to the app project at the export root (FindPbxprojPath stops: more than one)  gameassembly-link-needed=yes  link via il2cpp --linker-flags=<C ABI framework binary> (the GameAssembly target's link phase is not used); build through the shared scheme; GameAssembly has no LC_RPATH but resolves; new project's minimum macOS 11.0 warns against the 15.0 frameworks
M-3: pass  awake/start/update/coroutine/focus/ongui=1/1/1/1/1/1  task-run=0  echo-from-task: completion main=yes after-return=1 (info)
M-4: pass  otool-both=yes  dead_strip_dylibs=absent  calls=ok
M-5: at=1 -> install=installed before didFinish=yes app-ok=yes  at=2 -> install nsapp=0 installed nsapp-class-after=PlayerApplication app-ok=yes  at=3 -> installed at didFinishLaunching (+113 ms) app-ok=yes
M-6: main.cpp kept=no  settings kept=no  plist key kept=no  double-add=no
M-7: form=1  copy=token ok, new pid (4th run; run 2's click launched another copy, h0, before the other copies were unregistered)  cold delivered=once install-before-didReceive=yes  launch=1 getter=m7-cold order=willFinish(+94) install(+94) didFinish(+185, launchKey) didReceive(+894, active=true) didBecomeActive(+896)  launchKey=yes  auth-before=0 prompt-seen=yes  warm delivered=once launch=0  held-after-remove=once via hold  blocked=none
M-8: A': echo-during-dialog=both frames advanced=yes (3139/7454/11998) mode=kCFRunLoopDefaultMode  A: echo=after close frames=advanced (14184/23413)  runInBackground=true: frames=advanced, echo during  focus=isFocused stayed True, no OnApplicationFocus during the alert
M-9: FullScreenWindow dialog=over game  share=over game  Maximized: dialog=over game (still full screen)  share=over game
M-10: update=shown click=shown completions=0/0 once each event-types=13 (update), 2 (click)  app-behind=NOT_FOREGROUND (6)
M-11: no-entitlement=hang (Mono signal loop during launch, 98% CPU, no crash report)  added=allow-jit  team-signed launch=ok sandbox=1 runtime=yes library-validation-disabled=no team-same=yes  adhoc=fails as expected (dyld: UnityPlayer.dylib different Team IDs)
M-12: names=NtkProbeMac,NtkProbeMacCApi  links stage A=5,5 (app 3,3) stage B=0 in PackageCache, 5,5 after repair (app 3,3)  verify=ok  warnings=none (only the known androidlib.meta)
blocked: none
```

## 後片付け

- 試すアプリの container のログのファイルは、写した後に消した
- 作業のフォルダー（`<w>`）には、プロジェクトの写し、書き出し、組んだ `.app`（x7 と、名前を `.app.parked` に変えた 8 つ）が残る。LaunchServices に登録が残るのは x7 だけ
- この Mac に残ったもの: 通知の設定の `NtkProbe1a9` の項目（許可は「許可」のまま）、M-11 の ad-hoc の回の crash の記録（`~/Library/Logs/DiagnosticReports/NtkProbe1a9-2026-11-23-042045.ips`）。消すかどうかは利用者の判断
