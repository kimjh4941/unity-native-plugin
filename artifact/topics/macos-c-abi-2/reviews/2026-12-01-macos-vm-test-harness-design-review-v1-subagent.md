# macOS の VM のテストの仕組みと UI の手伝い役の設計書 v1 のレビュー（サブエージェント、1 回目・全体）

- 記録日: 2026-12-01
- 対象: `artifact/topics/macos-c-abi-2/designs/2026-12-01-macos-vm-test-harness-design-v1.md`（以下「設計」）
- 前提として読んだもの: 計画 `designs/2026-12-01-macos-c-abi-2c-plan-design-v2.md`（MU-11、段 2、6.1）、段 1 の結果 `results/2026-12-01-macos-c-abi-stage1-spike-result-v1.md`、`probe-s1/scripts/vm_run.sh`
- 照らした一次資料（読むだけ）:
  - このリポジトリ: iOS の手伝い役の設計 v3 と実装結果、`Packages/com.jonghyunkim.nativetoolkit/Tests/PlayMode/IosUiDriver*.cs`、`Tools~/IosUiTests/NtkUiTests/DriverUITests.swift`、`scripts/verify_unity_ios.sh`、iOS の計画 v4、`Assets/Settings/Build Profiles/Test macOS Profile.asset`、`ProjectSettings/ProjectSettings.asset`、`Packages/.../Plugins/macOS/VERSION.txt`、`agent-rules/workflows/review-document/workflow.md`（分類）
  - native-toolkit: `scripts/test_mac.sh`、`scripts/mac_ui_runner.py`（`VM_PROFILES` ほか）、`mac/MacLibraryCApiUITests/Support/{CApiApp,CApiNotificationCenter,CApiUITestCase,UnexpectedInterruptionGuard}.swift`、`NotificationColdStartCApiUITests.swift`、`mac/MacLibraryCApiUITestApp/VMGate.swift`、`results/2026-11-22-macos-c-abi-stage0a-working-notes.md`（4 章）、`results/2026-11-30-macos-c-abi-stage2-working-notes.md`（窓と 1024×768 の節）、`results/2026-11-23-macos-c-abi-stage0d-working-notes.md`、`agent-rules/device-testing.md`（macOS の節）
  - この Mac での実測（読むだけ）: DerivedData の `MacLibraryExampleUITests-Runner.app`（Team の署名）に `codesign -d --entitlements - --xml`。結果: `com.apple.security.app-sandbox` = true、`network.client` = true、**`network.server` は無い**、`temporary-exception.files.absolute-path.read-only` = `/`（読むだけ。書く例外は無い）、`temporary-exception.mach-lookup.global-name`（testmanagerd ほか）、`temporary-exception.sbpl` = `(allow hid-control)`・`(allow signal)`。`application-identifier` に Team の接頭辞が入る（値はここに書かない）
- 分類の決まり（`review-document/workflow.md`）: A1 = この通り作ると振る舞いが変わり、しかもテストを黙って通る（具体の壊れ方・一次資料の根拠・設計の V-n で捕まらない、の 3 つがそろうものだけ）。A2 = 変わるがテストか実行で必ず表に出る。B = 検証・DoD・テストの仕組みの穴（中心の契約かを書く）。C = 参照・数・言葉の食い違いだけ

## 要約

| 分類 | 件数 | ID |
|---|---|---|
| A1 | 1 | R-1 |
| A2 | 1 | R-12 |
| B | 11 | R-2〜R-11、R-13（中心の契約: R-2、R-3） |
| C | 5 | R-14〜R-18 |

合っていた事実: H-3 の `network.client` あり・`network.server` 無し（上の実測）、H-4 の `CApiNotificationCenter.swift:23-25`（`XCUIApplication(bundleIdentifier:)` で通知センター）、H-5 の `test_mac.sh` 458〜596 行（`vm_nc_group`・`vm_nc_drop_other_apps`・`vm_prepare`・`vm_reset_permission`）、H-6（`VMGate.swift:17-20`）、HM-6 に挙げた `vm_qualify` の項目（`test_mac.sh:749-800`）と同一性の束ね（`:721-740`）、`VM_PROFILES` の SHA-256（`mac_ui_runner.py:262-272`）、VM の画面 1024×768（stage2 notes 1153 行）、0a 4.3 の「VM の XCUITest が許可の求め・バナー・コールドスタート・ピッカー（Escape）・`NSAlert`・パネルを扱えた」。

## 指摘

### R-1（A1・検証／抜け）`results.json` が run に結び付いていない。前の run の結果で今の run が緑になる

- 場所: HM-4 の 1 つ目の項（63 行）、HM-3（57 行）、2 章の図の「結果のファイルを読む」「後片付け」（38〜39 行）
- 問題: 結果は `~/Library/Containers/<bundle id>/…/results.json` の固定の名前で、bundle id は run をまたいで同じ（`com.jonghyunkim.nativetoolkit.mactest`）。VM は run ごとに作り直さない（共用で使い続ける）ので、container は前の run から残る。設計は (a) 結果に run id を入れてホストが照らすこと、(b) 起動の前に古い `results.json` を消すこと、(c) 完了の印（iOS の `<run>.done`）のどれも決めていない。**壊れ方**: run N で Player が起動直後に落ちる（3-S の framework の読み込みの失敗、`Main.cpp` の差し込みの誤りなど、まさにこの仕組みで捕まえたい壊れ方）。結果の書き手は動かないが、run N−1 の `results.json`（期待の項目がすべて pass）が container に残っているので、ホストはそれを読んでゲートを通す。skip と 0 件の判定（HM-4）はこの経路を止めない
- 根拠:
  - iOS は結果を run の名前で持ち、読む前に消す: `scripts/verify_unity_ios.sh:572`（`done_file=".../ntk-player-tests/$run.done"`）、`:633`（`rm -f "$results/$run.done"`）
  - native-toolkit の後片付けはアプリの container を消さない: `test_mac.sh:672-705`（`vm_finish` は run のフォルダー・fixture・登録の解除だけ）。HM-6 はこれを写すと書く
  - 段 1 の `probe-s1/scripts/vm_run.sh:20` と `:26` は起動の前後に container を消していたが、設計はこの手順を引き継いでいない（2 章は「消す」とだけ書く）
  - V-1〜V-6 に「起動に失敗した run」「前の結果が残っている run」を扱う確かめは無い
- 直し方: 設計に次を決める。(1) Player は `results.json` の先頭に設定の run id を書き、ホストは run id が今の run と同じでなければ失敗にする。(2) ホストは設定を書く前に、container の結果と印を消し、消えたことを読み戻す。(3) 終わりの印（`<run>.done` に当たるもの）を置き、印が無いまま上限に来たら失敗にする。V に「Player を起動しない（か、すぐ終わる）run がゲートで落ちること」を 1 行足す

### R-2（B・中心の契約・実現性）向きを逆にしたのに、行のプロトコルを「そのまま写す」。コールドスタートで、断られるか、押さずに覚えた答えを返す

- 場所: HM-1 の 2 つ目の項（47 行）、HM-5 の最後の項（76 行）、HM-3（57 行）、V-4
- 問題:
  1. iOS のプロトコルは「Player がつなぎ、`HELLO` を送り、手伝い役が `READY` を返す」「切れたら Player がつなぎ直す」「つながらなければ手伝い役がいないとみなし Ignore」を前提にしている。向きを逆にすると、誰が `HELLO` を送るか、手伝い役のつなぎ直しの繰り返し（間隔と上限）、Player が手伝い役の不在を知る方法（受け付けの待ちの上限）がすべて変わる。iOS は 8 章で「Player が待ち、手伝い役がつなぐ」を、まさにこの 2 点（手伝い役の側に繰り返しが要る、Player が手伝い役の有無を知れない）で退けており、設計はその理由に答えていない
  2. iOS の `<run>` は **Player が起動ごとに作る GUID** で、手伝い役は別の run の `HELLO` を断る。コールドスタートで起動した新しいプロセスは新しい GUID を作るので、写したままでは**つなぎ直しが断られる**（V-4 で表に出る）
  3. 逆に、`<run>` を設定の run id（HM-3）にすると通るが、新しいプロセスは番号を 1 から振り直す。手伝い役は番号ごとに覚えた答えを返すので、新しいプロセスの 1 番の依頼に、前のプロセスの 1 番の答えを**押さずに**返す。V-4 は「つながり直せるか」しか見ないので、この形は黙って通りうる
  4. `banner-click` は、Player が自分を終わらせた後に手伝い役が押す。依頼を出したプロセスはもう無いので、答えの返し先（新しいプロセスか、結果のファイルか）と、新しいプロセスが「コールドスタートの後半」だと知る方法（container の段の印）が決まっていない
- 根拠: iOS の設計 v3 の 86 行（`<run>` は起動ごとの GUID）、92 行（別の run の `HELLO` は断る、同じ番号には覚えた答え）、219 行（逆の向きを選ばなかった理由）。実装 `Tools~/IosUiTests/NtkUiTests/DriverUITests.swift:80-82`（別の run を断る）、`:101-103`（`answers[number]` の覚えた答え）。`IosUiDriver.cs:218`（`s_run = IosUiDriverProtocol.NewRun()`）
- 直し方: 逆の向きの握手を設計に書く（手伝い役がつなぎ、`HELLO <run> <プロセスの世代>` を Player が返す、など）。覚えた答えは (run, 世代, 番号) で持つ。コールドスタートは「Player が段の印を container に書いて終わる → 手伝い役がバナーを押し、押した事実を自分の結果に書く → 新しいプロセスは世代 2 で受け付け、印を読んで後半の手順に入る」のように 1 つの流れとして決める。V-4 に「押した回数が 1 回で、新しいプロセスの依頼に前のプロセスの答えが返らない」を足す（iOS の V-11 に当たる）

### R-3（B・中心の契約・抜け／検証）run の順番・上限・手伝い役の成否のゲートが無い。写す元の時間の上限は手伝い役を 240 秒で止める

- 場所: HM-4（63 行）、HM-6 の「上限付きの実行」（82 行）、2 章の図（35〜39 行）、4 章
- 問題: iOS の 4.1・4.3・6 章に当たるものが無い。
  - 手伝い役の成否をゲートに入れていない（iOS は「`test_drive` がちょうど 1 件、成功」を判定に入れる）。手伝い役が途中で落ちても、Player の項目が pass なら緑になる余地がある
  - `BYE` と止める順（結果の印の後、手伝い役の xcodebuild の終わりを待ってから Player を止める。印が来なければ手伝い役を止めて失敗）が無い
  - 「期待した項目」の一覧の置き場所（ホストが手順の名前ごとに持つのか、Player が書くのか）が無い。Player が書く一覧を照らすだけなら、項目の書き漏れは 0 件の判定でしか捕まらない
  - 手伝い役は 1 つのテストのメソッドで run の間ずっと待つ。native-toolkit の xcodebuild の時間の旗は `-test-timeouts-enabled YES -maximum-test-execution-time-allowance 240` で、そのまま写すと手伝い役は 240 秒で打ち切られる。iOS は `-test-timeouts-enabled NO` にし、手伝い役の上限を「Player の上限 + 120 秒」にした
  - iOS の V-3（手伝い役が 30 分以上 1 つのメソッドで待てるか）に当たる確かめが無い
- 根拠: iOS の設計 v3 の 139 行（`-test-timeouts-enabled NO`、`TEST_RUNNER_NTK_DRIVER_LIMIT`）、142 行（`.done` の後に手伝い役を待つ、来なければ止めて失敗）、153〜154 行、188 行（ゲート）、251 行（V-3）。native-toolkit `test_mac.sh:89-90`（`TIME_FLAGS`）、`:613-616`（UI テストに `TIME_FLAGS` を渡す）
- 直し方: 4.1・4.3・6 章に当たる節を足す: 起動の順、終わりの印、`BYE`、上限の値と旗（手伝い役の xcodebuild には `TIME_FLAGS` を渡さない）、`on_exit` で手伝い役の xcodebuild のプロセスのグループを止めること、ゲートの判定（Player の結果・期待の一覧・手伝い役の 1 件の成功）。V に「手伝い役が 1 つのメソッドで run の上限まで待てる」を足す

### R-4（B・実現性）起動の前に container へ設定を書く形は、container がまだ無い状態で確かめていない

- 場所: HM-3 の 1 つ目の項（57 行）、V-1・V-4
- 問題: 段 1 の手順は run のたびに container を消している（R-1 の直しでも消すことになる）。すると毎回「アプリが一度も起動していない bundle id の container」に、ssh からディレクトリーを作って書くことになる。containermanagerd が作る前のディレクトリーを外から作った場合に、起動が正しく container を引き継ぐか、ssh の書き込みが macOS 14 以降の「ほかのアプリのデータ」の保護に当たらないかは、どちらも確かめていない（段 1 は ssh から**読む**ことと消すことだけをした）。V-4 は「コールドスタートで読めるか」で、最初の起動の前に書く形は V-1 の中で暗に通るだけ
- 根拠: `probe-s1/scripts/vm_run.sh:20`（起動の前に `rm -rf ~/Library/Containers/<id>`）、`:21`（設定は `open -n … --args -ntkStep basic` で渡した）、`:24`（ssh から container のログを読んだ）
- 直し方: 普通の起動は段 1 で動いた `open -n --args`（か `--env`）で設定を渡し、Player が自分の container に設定を書き写す。コールドスタートのプロセスはそれを読む（container は最初の起動で OS が作った後）。container に外から書く形を残すなら、V-1 に「container が無い状態から、ホストが書いて起動し、Player が読める」を 15 と 26 で入れる

### R-5（B・抜け／決まり）手伝い役とテスト用のシーンに、VM の外で動かない守り（VMGate に当たるもの）が無い

- 場所: HM-2、HM-4、1 章（H-6）
- 問題: native-toolkit の C ABI の UI テストは、`kern.hv_vmm_present` が 1 で、かつランナーの `NTK_HOST=vm` か run の印がなければ、何も押さずに止まる。設計の手伝い役（`Tools~/MacUiTests`）とテスト用のシーンには同じ守りが無い。組むのはこの Mac なので、テスト用の `.app` とプロジェクトはこの Mac にあり、Xcode で手伝い役を流す・`.app` を開くだけで、この Mac で区分 2・3（通知の許可を求める、通知センターを押す、共有のピッカー）が走りうる。決まりは「この Mac では UI テストを流さない」
- 根拠: `VMGate.swift:24-38`、`:83-89`、`CApiUITestCase.swift:303-305`。`device-testing.md:84`（区分 3 はこの Mac で流さない）、`:87`
- 直し方: 手伝い役は `setUp` で `kern.hv_vmm_present == 1` と `TEST_RUNNER_` の印を確かめ、無ければ失敗で止まる（skip にしない）。テスト用のシーンも、仮想機械の事実と設定の run id が無ければ何もしない。段 4 の「この Mac で 1 回」は利用者の手で押す形なので、手伝い役を使わない別の入口にする

### R-6（B・実現性）テスト用の書き出しの窓の形と `runInBackground` を決めていない（VM の画面は 1024×768）

- 場所: HM-4、HM-5 の `background`・`front`、V-2・V-3
- 問題: `Test macOS Profile` は `fullscreenMode: 1`（Fullscreen Window）、`runInBackground: 0`、既定の解像度 1024×768。VM の画面は 1024×768 なので、Player は画面全体を覆いメニューバーを隠す。0a で通知センターの一覧を開いたのはメニューバーの時計で、全画面の Player の上では押せない。native-toolkit は窓が画面からはみ出す回を見つけ、窓が画面の中にあることを毎回確かめている。また `runInBackground: 0` では、Player が前面でない間（`background`、通知センターを押している間など）Unity のループが止まるので、Player が待ち受けと答えの読みをフレームで回すと、手伝い役の接続や依頼が止まる
- 根拠: `Assets/Settings/Build Profiles/Test macOS Profile.asset:110`（`runInBackground: 0`）、`:134`（`fullscreenMode: 1`）、`ProjectSettings/ProjectSettings.asset:44-45`（1024×768）。native-toolkit stage2 notes 1151〜1160 行（窓が 1167〜1200 に広がり画面の外に出た）、`CApiApp.swift:118-124`（窓が画面の中にあることを確かめる）、0a notes 4.3 の「通知センターの一覧」の行
- 直し方: テスト用の書き出しは Windowed・大きさ固定（例: 800×600）にし、`runInBackground` を決める。待ち受けは別のスレッドで受け、依頼の答えの読みはフレームに頼らない。V-2 に「窓が画面の中にある、メニューバーが見える」、V-3 に「Player が背景の間も手伝い役の接続が保たれる」を入れる

### R-7（B・決まり）VM の共用を「スクリプトの外で知らせる」だけで守っている。同時に動くと互いのプロセスを止める

- 場所: HM-6 の 2 つ目の項（84 行）、0 章の「決まり」（9 行）
- 問題: native-toolkit の `test_mac.sh` は VM を起こさず、動いている VM に `tart ip` でつなぐ。設計のスクリプトが起こした VM に native-toolkit の回が乗ると、向こうの `vm_clean` が VM の中のすべての `xcodebuild` を止め（手伝い役が死ぬ）、`vm_nc_drop_other_apps` がテスト用の Player の通知の記録を消す。逆に設計のスクリプトの `on_exit` の `tart stop` は向こうの回を止める。また HM-6 が `vm_clean` を中身ごと写すと、こちらが向こうの `xcodebuild` を止める
- 根拠: `test_mac.sh:752`（`VM_IP="$(tart ip …)"`。`tart run`・`tart stop` はスクリプトに無い）、`:297`（`pkill -x xcodebuild`）、`:495-503`（ほかのアプリの通知の記録を消す）
- 直し方: ホストに native-toolkit と共有する印（ロックのファイル）を置き、両方のスクリプトが VM を使う間それを持つ（向こうへの依頼が要る）。少なくとも、こちらは起こす前に VM の中の `~/ntk/runs` と `test_mac.sh` のプロセスが無いことを確かめ、後片付けは自分の run のプロセスのグループだけを止める（`pkill -x xcodebuild` は写さない）

### R-8（B・抜け）コールドスタートで起きたのが今の run のコピーかを確かめない。`front` が別のコピーを起動しうる

- 場所: HM-3（57 行）、HM-5 の `banner-click`・`front`、V-4
- 問題: 設定は bundle id ごとの container にあるので、どのコピーが起きても同じ設定を読む。native-toolkit は、起きたプロセスが run のコピーであることを、表示の印とプロセスの bundle の実パスの両方で確かめている。段 1 では実際に別のコピー（`out-gitb`）が問題になった。また `XCUIApplication.activate()` は対象が動いていなければ起動する（LaunchServices の選んだコピーで）。native-toolkit は `notRunning` のときに `activate()` を呼ばない
- 根拠: `CApiApp.swift:223-233`（`checkLaunchCopy`）、`:238-253`（`adoptWokenProcess`）、`:186-190`（`activate` の前に `notRunning` を断る）、`NotificationColdStartCApiUITests.swift:11`（`NTK_EXPECTED_COPY`）。段 1 の結果 31 行
- 直し方: Player は自分の bundle の実パスを結果に書き、ホストは run のフォルダーの中であることを照らす。手伝い役は `NSRunningApplication(…).bundleURL` で同じことを確かめる。`front` は `notRunning` なら `fail` にする

### R-9（B・実現性）「`test_mac.sh` の関数を写す」の中身の多くは `mac_ui_runner.py` にある

- 場所: HM-6 の 1 つ目の項（80〜83 行）
- 問題: `vm_qualify` の判定（アカウントの種類、言語 `en-US`、OS と Xcode の版、UUID の SHA-256、tart の引数）は Python の `runner vm-qualify` が行い、`vm_ssh` は毎回 `runner tart-check` を呼び、`vm_unregister_outside` は `vrunner lsregister` で外のコピーを選ぶ。シェルの関数だけを写しても資格の確かめは空になる。手伝い役は英語の文言（Options、Allow）で押すので、言語の確かめも要る
- 根拠: `test_mac.sh:722`（`runner tart-check`）、`:790-792`（`runner vm-qualify`）、`:262`（`vrunner lsregister`）。`mac_ui_runner.py:3228`、`:3237`、`:3637`、`VM_LANGUAGE`（251 行）
- 直し方: 写す範囲に `mac_ui_runner.py` の該当の小さな部分（資格、tart の引数、lsregister の読み方）を含めると書き、写した元のコミットを記録する。V-6 の見積もりにこの作業を入れる

### R-10（B・実現性）パネルの fixture は sandbox の手伝い役には作れない

- 場所: HM-5 の `panel-choose`（71 行）
- 問題: 実行役は sandbox の中で、ファイルの例外は `/` の読むだけ。自分の container の外にフォルダーを作れない。native-toolkit は fixture をシェル（`mac_ui_runner.py fixture-create`）で `/private/tmp/ntk-uitest-<run>` に作っている。段 2 の最小の手順には入らないが、V にも無いので、段 3 で初めて分かる
- 根拠: 上の実測の entitlement。`test_mac.sh:529`（`vrunner fixture-create --dir "${FX}"`）、`:185`（`FX=/private/tmp/ntk-uitest-${run_id}`）。0a notes 4.3 の `NSOpenPanel` の行（VM の `~/ntk/paneltmp` を使った）
- 直し方: fixture はホストのスクリプトが ssh で作り、場所を `TEST_RUNNER_` で手伝い役に渡す（native-toolkit と同じ）

### R-11（B・事実の正しさ／検証）「iOS の段 2 と同じく Test Runner の Player は使わない」は誤り。代わりの案を測っていない

- 場所: HM-4 の 1 つ目の項（63 行）
- 問題: iOS は Unity Test Framework の Player を使っている（書き出しだけにして `simctl`・`devicectl` で動かし、NUnit の結果を読む）。macOS で使わない理由の「Create Xcode Project が要るため（MU-1）」も、段 1 で「Test Runner の Player のビルドへの影響は実測していない」とされている。自前のシーンにすると、`[Timeout]`・カテゴリ・Ignore・既存のゲート（`ios_player_results.py` の `--require`）を作り直すことになる。計画の MU-11 の案どおりなので中心ではないが、選んだ理由は正しく書く
- 根拠: `scripts/verify_unity_ios.sh:498`（`-runTests -testPlatform iOS -testCategory …`）、iOS の設計 v3 の 38 行、iOS の計画 v4 の 185 行（「Player のテストを組むだけにして」）。段 1 の結果 42 行
- 直し方: 文を「iOS は Test Runner の Player を書き出しだけで使った。macOS は〜の理由で使わない」に直し、`ITestPlayerBuildModifier` で Create Xcode Project にした書き出しだけの形を試さない理由を書く（試すなら段 2 のスパイクに 1 行）

### R-12（A2・実現性）HM-7 の「各 run の前に許可をリセット」は「許可の後」の run の前提を消す

- 場所: HM-7（89 行）
- 問題: リセットは通知の設定から項目を消し、状態を 0（未決）に戻す。「許可の後」の run の前にもリセットすると、その run は許可が無い状態で始まり、許可が要る手順（予約、バナー、コールドスタート）が落ちる。iOS の 4.5 は 1 つの回の中で「聞く前 → `permission-answer allow` を 1 回 → 許可が要る手順」の順にしており、「許可の後」を別の run としてリセットはしていない。手順が落ちるので表には出る
- 根拠: 0a notes 4.4（ncprefs から消すと `authorizationStatus` が 0 に戻る）、`test_mac.sh:563-596`。iOS の設計 v3 の 168〜171 行
- 直し方: 「許可の前の run（リセット → 求め → 答え）」の後は、リセットせずに「許可の後の run」を続ける、か iOS と同じく 1 つの run の中で順に流す。deny の run もリセットしてから流す、と書く

### R-13（B・抜け）割り込み・後片付け・共用の VM に残すものが native-toolkit より少ない

- 場所: HM-2、HM-6、2 章の「後片付け」、V-6
- 問題: 網羅系のまとめ。
  - 割り込みの守り（予期しない画面が出たら何も押さずに止める）を写す対象に挙げていない
  - Share で Mail が起動して通知の許可を求めた前例がある（0a 4.2）。native-toolkit は準備・各テストの後・終わりに Mail を止める
  - 失敗した通知のテストの後に NotificationCenter を起こし直す（バナーが広がったまま残る）
  - 終わりに run のコピーと手伝い役を LaunchServices から外す、テスト用の bundle id の通知の設定の項目を消す、container を消す（R-1）
  - V-6 の「手伝い役の組み立てを VM の中で使い回す」は、共用の VM に run の外のものを残す。26 の VM は空きが少ない（18 GB）
- 根拠: `UnexpectedInterruptionGuard.swift:8-28`、`test_mac.sh:302`・`:526`・`:687`（Mail）、`:629-631`（失敗後の起こし直し）、`:688-691`（`lsregister -u`）、`mac_ui_runner.py:265-266`（26 の VM の空き）
- 直し方: 写す対象に上を足し、使い回すなら置き場所と消す条件を決める。文書の残件でもよい

### R-14（C）H-1 の出典と Xcode の版

- `test_mac.sh` 1262 行は VM の名前の選び方で、「Unity が無い」「Xcode 26.3 と 26.6」を示さない。Xcode は 15 の VM が既定 26.3（`mac_ui_runner.py:250`）と capi 用の 26.6（`test_mac.sh:358`）、26 の VM が 26.6（`:269`）。0a の M-6 では 15 の VM の 26.6 はワークスペースの UI テストを開けなかった。手伝い役を VM ごとにどの Xcode で組むかを書く

### R-15（C）H-3 の出典

- 「読み取りの報告 3 章」はたどれない。上の実測（`network.server` 無し、`/` の読むだけの例外、`(allow signal)`）を出典にする。読むだけの例外があるので、手伝い役は run のフォルダーのファイル（ポートなど）を読める

### R-16（C）H-5 の許可のリセットの書き方

- 「ncprefs から消して daemon を起こし直す」は 15 の形。26 は `group.com.apple.usernoted` の設定から `defaults export`・`import` で消す（`test_mac.sh:567-580`）

### R-17（C）0 章の「決まり」の出典

- 「VM は共用で同時に 1 台、native-toolkit のセッションに知らせる」は `device-testing.md` に無い（1 台ずつはメモリーの都合として作業の記録に出る。例: stage0d notes 636 行）。出典を分ける

### R-18（C）層 0 の出力に Team ID が出る

- テスト用の `.app` の entitlement の確かめ（`codesign -d --entitlements`）は `application-identifier` に Team の接頭辞を出す。`device-testing.md:136` は Team ID をログの写しに書かないとする。層 0 の出力は伏せる、と書く。あわせて「`network.server` はテスト用の書き出しにだけある」を層 0 で照らす
