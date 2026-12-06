# macOS の VM のテストの仕組みと UI の手伝い役の設計書 v2 のレビュー（サブエージェント、2 回目・差分）

- 記録日: 2026-12-01
- 対象: `artifact/topics/macos-c-abi-2/designs/2026-12-01-macos-vm-test-harness-design-v2.md`（以下「v2」）。前の版 v1、レビュー v1（サブエージェント、Codex）と照らした
- 範囲: (1) 0 章の「直した」の判定、(2) 変わった所（HM-1 の世代と逆の向き、HM-3 の設定とコピーの照らし、HM-4 の結果とゲート、HM-6 の VM の同時使用、HM-7 の許可の回、HM-8 の VM の守り、V-7〜V-9）だけを見る、(3) 6 章に A1 が隠れていないか
- 照らした一次資料（読むだけ）:
  - このリポジトリ: `scripts/verify_unity_ios.sh`（390〜460 行の手伝い役の起こし方・待ち・判定、496〜499 行）、`artifact/topics/ios-c-abi-2/designs/2026-11-15-ios-ui-driver-design-v3.md`（3.1、4.1〜4.3、8 章、10 章 V-3）、`artifact/topics/macos-c-abi-2/probe-s1/scripts/vm_run.sh`、計画 v2（6.1・6.2）
  - native-toolkit（`5b6b43ff`）: `scripts/test_mac.sh`（152・177・285〜305・455〜600・752〜753 行）、`mac/MacLibraryCApiUITests/Support/CApiApp.swift`（186〜253 行）、`mac/MacLibraryCApiUITests/Support/VMGate.swift`、`mac/MacLibraryCApiUITestApp/UITestAppMain.swift`（26〜41 行）、`mac/MacLibraryCApiSmoke/MacLibraryCApiSmoke/{VMGate.c,Sandbox.entitlements}`、`results/2026-11-30-macos-c-abi-stage2-working-notes.md`（709・761・855〜864 行）、`results/2026-11-22-macos-c-abi-stage0a-working-notes.md`（161・241 行）、`agent-rules/device-testing.md`（78〜116 行）
- Apple の API の事実で確かめたこと / 確かめていないこと:
  - **確かめた（一次資料）**: sandbox の XCUITest の実行役から `NSRunningApplication(processIdentifier:).bundleURL` を読める（native-toolkit の `CApiApp.swift:226` が VM で動いている。0a の M-7「コピーは印で確かめ」）。sandbox のアプリから `sysctlbyname("kern.hv_vmm_present")` を読める（smoke の `sandbox` 変種は `VMGate.c:50` の関門を通って 15 と 26 の VM で「steps」PASS。stage2 notes 864 行）
  - **確かめていない**: `NSRunningApplication.runningApplications(withBundleIdentifier:)` を sandbox の実行役から呼ぶ形（native-toolkit は使っていない。V-2 が見る）。sandbox のアプリからの `hw.model` の読み（読めなければ HM-8 は「not a VM」で閉じる側に倒れ、VM の回が全部落ちるので表に出る）。Unity（Mono / IL2CPP）の `TcpListener` が macOS で `SO_REUSEADDR` を立てるか（R2-6）。通知の許可が、求めたコピーを消して `lsregister -u` した後の別のコピーに残るか（R2-8）
- 分類: A1 = 具体の壊れ方・一次資料の根拠・設計の V-n で捕まらない、の 3 つがそろうものだけ。A2 = 振る舞いが変わるがテストか実行で表に出る。B = 検証・DoD・仕組みの穴（中心の契約かを書く）。C = 参照・数・言葉の食い違いだけ

## 要約

| 分類 | 件数 | ID |
|---|---|---|
| A1 | 0 | - |
| A2 | 0 | - |
| B | 8 | R2-1〜R2-8（中心の契約: R2-1、R2-3） |
| C | 1 | R2-9 |

レビュー v1 の A1 の 2 件（サブエージェント R-1、Codex C-1）は、R-1 は直った、C-1 は一部（守りはできたが、通知の delegate の設定が守りより前に残る。R2-2）。6 章に A1 は隠れていない。

## 1. 0 章の「直した」の判定

| 指摘 | v2 の直し | 判定 | 理由 |
|---|---|---|---|
| サブエージェント R-1（A1）、Codex C-6 | HM-4 の run ごとの名前、中の run id、`done`、起動の前に消す | **直った** | run id はホストが作り run ごとに違うので、消しに失敗しても（ssh からほかのアプリの container を消せるかは段 1 の `vm_run.sh:20` で結果を照らしていない）前の run の結果は名前と中身の 2 か所で外れる。起動しない run はファイルが無く失敗。V-9 が「古い全部 pass を残して途中で止める」を見る。言葉の食い違い 1 つ（R2-9） |
| Codex C-1（A1）、サブエージェント R-5 | HM-8 を新設（Player と手伝い役の入口で VM の事実と run の指定） | **一部** | 判定の形（`kern.hv_vmm_present` と `hw.model`、run と build の印）は native-toolkit の `VMGate` と同じ強さで、sandbox の読みも smoke で裏がある。ただし Codex が求めた「通知の install の前に断る」を、「delegate を入れるだけで画面に出ない」として退けた。native-toolkit の決まりは「通知の delegate を設定する」起動を区分 2（私物に触れる）に数える（`device-testing.md:83`）ので、この Mac での誤った起動はまだ区分 2 を許可なしに行う（R2-2）。手伝い役の側の守りを確かめる V も無い（R2-7） |
| サブエージェント R-2、Codex C-2 | HM-1 に世代、鍵（世代、番号）、逆向きの理由 | C-2 は**直った**、R-2 は**一部** | 「新しいプロセスの 1 番に前のプロセスの 1 番の答え」の壊れ方は世代で断たれ、V-4 が「世代 1 と 2 で違う命令をそれぞれ 1 回」を見る（C-2 の求めどおり）。残り: 世代の置き場所とリセットの決まり、同じ世代で pid が違う HELLO の扱い、`banner-click` の流れ（世代 1 の終わりを待って押す、答えの行き先）、後半の手順を世代で分けること（R-2 の 4 つ目）が書かれていない（R2-3）。逆向きの理由への答えのうち「Player が手伝い役の有無を知れない」は 30 秒で答えたが、手伝い役の起動の時間とぶつかる（R2-1） |
| サブエージェント R-3、Codex C-7 | HM-4 のゲートに手伝い役の成否、HM-4・HM-6 で上限を run ごとに | C-7 は**直った**、R-3 は**一部** | 「`test_drive` がちょうど 1 件成功・終了コード 0・`BYE`」はゲートに入り、V-9 が「手伝い役をわざと失敗」を見る。残り: 起動の順（手伝い役の用意を待ってから Player）、`done` の後に手伝い役の終わりを待つ順、手伝い役の上限を「同じ上限」にしたこと、iOS の V-3（1 つのメソッドで長く待てる）に当たる確かめ（R2-1、R2-5） |
| Codex C-3、サブエージェント R-8 | HM-3 の HELLO の pid・道・build の印と `NSRunningApplication`、コールドスタートの間は `front` を使わない | **直った**（細部は C） | つないだ相手と押す相手が同じプロセスであること（Codex C-3 の求め）は、同じ bundle id のプロセスが 1 つ、で決まる。別のビルドのコピーは build の印で外れ、外のコピーは `lsregister -u` で外す。道の照らしは両側を `realpath` にそろえる（native-toolkit `CApiApp.swift:226-227`）、手伝い役に期待する run のフォルダーを渡して照らす、は書くとよい（R2-9） |
| Codex C-4、サブエージェント R-4 | `open -n --args` で渡し、Player が container に書き、コールドスタートは読む | **直った** | 段 1 で動いた形（`vm_run.sh:22`）。container は最初の起動で OS が作った後に Player 自身が書く。外から作る形はやめた |
| Codex C-5、サブエージェント R-12 | HM-7 の「許可の前」だけリセット、「許可の後」は authorized を確かめる | **直った** | 「許可の後」の run の前提は保たれ、違えば準備の失敗で表に出る。別の run（別のコピー）に許可が残るかは確かめていない（R2-8。V-5 で表に出る） |
| Codex C-8 | V-7 | **直った** | 逆の向きでの故障の注入（押した後・答えの前に切る → 同じ番号 → 覚えた答え）がそろった |
| サブエージェント R-7 | HM-6 の `tart list`、止める前の確かめ、`pkill` を自分の子だけ | **一部** | こちらが起こす前の確かめにはなったが、native-toolkit の `test_mac.sh` は VM を起こさず `tart ip` で動いている VM に乗る（`test_mac.sh:752-753`）。こちらの run の間に向こうが乗ると、向こうの `vm_clean` が VM の中のすべての `xcodebuild` を止め（`:297`）、こちらの `tart stop` は向こうの回を止める。v2 の確かめはどちらも捕まえない（R2-4） |
| サブエージェント R-10 | fixture はホストが ssh で作る | **直った** | native-toolkit と同じ形（`test_mac.sh:529`）。手伝い役に場所を渡す口（`TEST_RUNNER_`）は書かれていないが、段 3 の範囲 |
| サブエージェント R-6 | ウインドウ 1000×700、`runInBackground` | **ほぼ直った** | 窓とメニューバーの問題は解ける。native-toolkit が毎回見ている「窓が画面の中にある」（`CApiApp.swift:121-125`、コールドスタートの後も `:240-244`）は V に無い。Unity は前の窓の大きさを container の設定に残すので、窓の確かめを V-2 か手伝い役の HELLO の後に 1 つ置くとよい（C 相当。新しい指摘にはしない） |
| サブエージェント R-11 | 誤りを直し、自前のシーンの理由を書いた | **直った** | `verify_unity_ios.sh:498`（`-runTests -testPlatform iOS`）と合う |

## 2. 新しい指摘

### R2-1（B・中心の契約）逆の向きで、手伝い役の用意を待つ口が無い。30 秒の待ちが手伝い役の起動の時間とぶつかる

- 場所: 1 章の図（「手伝い役を組んで背景で起こす」の次にすぐ `open -n`）、HM-1 の 2 つ目の項（30 秒で skip）、HM-4 の上限
- 問題: iOS は、手伝い役を **build-for-testing で先に組み**、`test-without-building` で背景で起こし、手伝い役が出す合図の行（`listening <port>`）を最大 120 秒待ってから Player を起動する（`verify_unity_ios.sh:364-415`、iOS 設計 v3 の 4.1 の 1〜4）。v2 は向きを逆にしたので合図の行が無く、図では「組んで背景で起こす」の直後に Player を開く。Player は待ち受けを始めてから 30 秒で手伝い役の要る項目を skip にするので、VM の中で手伝い役の組み立てか実行役の起動が 30 秒を超えると、毎回 skip → ゲートで失敗になる（表には出るが、何が遅いのか分からない形で落ち続ける）。あわせて、手伝い役が port をどう知るか（v1 の `TEST_RUNNER_NTK_PORT`）が v2 から消えた
- 根拠: 上の iOS の行。iOS 設計 v3 の 10 章 V-1（合図の行は 10 秒）は iOS のシミュレーターの値で、VM の中の macOS の実行役の起動は測っていない（V-6 は run 全体の時間で、この間を分けない）
- 直し方: 起動の順を 1 つの節に書く。(1) 手伝い役は VM の中で build-for-testing を先に済ませる、(2) `test-without-building` で起こし、`test_drive` が入口の守り（HM-8）を通った後に合図の行（例: `[NTK-MAC-UI-DRIVER] connecting <run>`）を出す、(3) ホストはその行を上限付きで待ってから `open -n` する、(4) port は `TEST_RUNNER_NTK_PORT` で渡す。V-1 に「合図の行から HELLO までの時間」を記録の項目として足す

### R2-2（B・決まり）HM-8 の守りが通知の delegate の設定より後にある。この Mac での誤った起動はまだ区分 2 を行う

- 場所: HM-8 の 1 つ目の項（「通知の install は製品のコード（`Main.cpp`）が起動の初めに入れるが、delegate を入れるだけで画面には何も出さない」）、V-8
- 問題: HM-8 の目的は「この Mac でテスト用の Player を開いても私物に触れない」ことだが、native-toolkit の決まりは「通知の delegate を設定する」起動そのものを区分 2（私物に触れるテスト。この Mac では毎回の許可）に数える。native-toolkit の C を呼ぶテストのアプリは、まさにこのために守りを `main` の一番前、delegate と install より前に置いている。v2 の形では、守りが働く場面（この Mac での誤った起動）で、区分 2 の操作が許可なしに 1 回起きる。V-8 はこの起動を「許可を得てから」行うので、この差を捕まえない
- 根拠: native-toolkit `agent-rules/device-testing.md:83`（区分 2 の例「`MacLibraryExampleTests` は通知の delegate を設定する」）、`mac/MacLibraryCApiUITestApp/UITestAppMain.swift:26-36`（「no notification delegate, window or event loop on this Mac」。守りの後に `setHostDelegate` と `ntk_notification_install`）、smoke も `main` の初めで断る（stage2 notes 864 行「the app's gate refuses without NTK_HOST」）
- 直し方: テスト用の書き出しにだけ、`Main.cpp` の install の前に C の守り（`kern.hv_vmm_present` と、引数の `-ntkRun` か container の設定のどちらか）を差し込む（native-toolkit の `VMGate.c` の形）。製品の `Main.cpp` は変えない。どうしても後に置くなら、「この Mac で delegate が 1 回設定される」ことを区分 2 として 6 章に書き、V-8 の許可の説明に入れる

### R2-3（B・中心の契約）世代の約束がまだ足りない（置き場所とリセット、pid との結び付け、`banner-click` の流れ）

- 場所: HM-1 の 3〜4 つ目の項、HM-3、V-4
- 問題:
  1. 世代をどこに持ち、いつ 1 に戻すかが無い。「ふつうの起動が 1」は「引数のある起動で設定を書き直すときに世代を 1 にする」と読めるが、書かれていない。container は run をまたいで残る（ホストが消すのは `results-*.json` だけ）
  2. 手伝い役は同じ世代の HELLO を「つなぎ直し」として受ける。世代の書き込みに失敗した新しいプロセス（や、読み書きの順の誤り）が前と同じ世代を名乗ると、手伝い役は覚えた答えを（世代、番号）で返し、新しいプロセスの依頼を**押さずに**答える。これは v1 の R-2 の壊れ方そのもので、HELLO には pid があるのに照らす決まりが無い
  3. `banner-click` は世代 1 が出し、世代 1 が自分で終わった後に押す。手伝い役が世代 1 のプロセスの終わり（`notRunning`）を待ってから押すこと、押した結果の行き先（世代 1 は居ない。「切れた」で閉じるのか、世代 2 の HELLO の後に知らせるのか）、世代 2 が世代の値で後半の手順に入ることが無い。世代 1 が終わる前に押すと、通知はウォームで世代 1 に届き、世代 2 は起きない
  4. ゲートは項目の `gen` を照らさない。コールドスタートの項目は世代 2 で書かれたものだけを pass にする、と書くと 3 の取り違えが確実に落ちる
- 根拠: iOS の覚えた答えは番号だけが鍵（`Tools~/IosUiTests/NtkUiTests/DriverUITests.swift:101-110`、v1 の R-2）。native-toolkit はコールドスタートで `notRunning` を待ってから進む（`CApiApp.swift:207-211`）、起きたプロセスは別の pid であることと印で確かめる（0a notes 241 行 M-7「コピーは印で確かめ、新しい pid」）
- 直し方: 世代は `ntk-test-config.json` に持ち、引数のある起動で 1 にする、と書く。手伝い役は世代ごとに最初の HELLO の pid を覚え、同じ世代で pid が違えば fail、前より小さい世代は fail。`banner-click` は「前の世代の pid が無くなるのを待って押す → 押せたかを手伝い役が覚え、次の世代の HELLO の後に `READY` と一緒に知らせる（か、自分の結果に書く）」と決める。ゲートはコールドスタートの項目の `gen` を照らす。V-4 に「世代 1 の終わりの前には押さない」を足す

### R2-4（B）VM の同時使用の守りは片側だけ。native-toolkit の回が乗ると互いに止め合う

- 場所: HM-6 の 2 つ目の項
- 問題: v2 の確かめは「こちらが起こす前に動いている VM が無い」「止める前に自分が起こした VM」で、どちらも、こちらが起こした VM に native-toolkit の `test_mac.sh` が乗る場合を捕まえない。向こうは VM を起こさず、動いている VM に `tart ip` で乗り、`vm_clean` で VM の中のすべての `xcodebuild`、`Mail`、前の run のプロセスを止め、`vm_nc_drop_other_apps` でこちらのアプリの通知の記録を消す。こちらの手伝い役は死に（ゲートで落ちるので表には出る）、こちらの `tart stop` は向こうの回を途中で止める（向こうの回が落ちる）。HM-6 の「native-toolkit のセッションへの知らせはスクリプトの外で行う」だけが守り
- 根拠: native-toolkit `test_mac.sh:752-753`（`tart ip` で乗る。起こさない）、`:297`（`pkill -x xcodebuild`）、`:495-503`（ほかのアプリの通知の記録を消す）、`:177`（向こうの run のフォルダー `~/ntk/runs`）
- 直し方: 少なくとも、起こした直後と止める前に、VM の中に向こうの run の印（`/private/tmp/ntk-vm-gate`、`~/ntk/runs` の中の動いている run、`test_mac.sh` の子のプロセス）が無いことを確かめ、あれば止めずに失敗として終わる。こちらも VM の中に「この run が使っている」印を置き、向こうの `vm_clean` に見てもらう依頼を native-toolkit のセッションへ出す（共有のロック）。6 章に残すなら、知らせの手順（いつ、何を）を書く

### R2-5（B）手伝い役の上限と止める順（R-3 の残り）

- 場所: HM-4 の「上限の時間」
- 問題: 「run 全体の上限をホストが持ち、手伝い役の xcodebuild にも同じ上限を渡す」。手伝い役は Player より先に起き、Player の `done` と `BYE` の後に終わるので、同じ上限では Player が上限の近くまで動いたときに手伝い役が先に打ち切られる。iOS は手伝い役の上限を「Player の上限 + 120 秒」にし、`-test-timeouts-enabled NO` を明示し、`.done` の後に手伝い役の終わりを 60 秒待ち、`.done` が無ければ手伝い役を止めて失敗にする。v2 はこの順と旗を書いていない（「240 秒の上限は写さない」だけ）。また iOS の V-3（1 つのメソッドで 30 分以上待てる）に当たる確かめが V に無い
- 根拠: iOS 設計 v3 の 4.3、`verify_unity_ios.sh:398-402`（`TEST_RUNNER_NTK_DRIVER_LIMIT=$((PLAYER_LIMIT + 120))`、`-test-timeouts-enabled NO`）、`:426-460`（`finish_driver`）。native-toolkit `test_mac.sh:89`（`TIME_FLAGS` は `-test-timeouts-enabled YES`）
- 直し方: 手伝い役の上限 = run の上限 + 起動の余裕、`TIME_FLAGS` を渡さず `-test-timeouts-enabled NO`、`done` の後に手伝い役の終わりを上限付きで待つ、`done` が無ければ手伝い役のグループを止めて失敗、を HM-4 に書く。V-6 に「手伝い役が 1 つのメソッドで run の上限まで待てる」を足す

### R2-6（B・実現性）コールドスタートで、世代 2 が同じ port に bind し直せるか確かめていない。v1 の「bind に失敗したら結果に書く」も消えた

- 場所: HM-1、HM-3（世代 2 は container の設定の port で待ち受ける）、V-4
- 問題: 世代 1 は待ち受けの側で、手伝い役との接続を自分から閉じて終わる。閉じた側の接続は TIME_WAIT に残り、同じ port への bind は `SO_REUSEADDR` が無いと macOS では断られうる。Unity（Mono / IL2CPP）の `TcpListener` が既定でこれを立てるかは確かめていない。断られると世代 2 は待ち受けられず、手伝い役のつなぎ直しは上限まで回り続ける。v1 の HM-3 にあった「Player は bind に失敗したら結果に書いて終わる」も v2 に無いので、落ちたときの理由が残らない
- 根拠: v1 の HM-3（58 行）にあった決まりが v2 の HM-3 に無い。iOS は手伝い役が待ち受け、Player が毎回つなぐ側なので、この問題が無かった（iOS 設計 v3 の 3.1）
- 直し方: 待ち受けは `ReuseAddress` を明示して開く、bind の失敗は理由の語（例: `bind-failed`）で結果に書いて終わる、と HM-1 に書く。V-4 で「世代 1 の終わりから世代 2 の待ち受けまでの間に bind が断られない」を記録する。V-4 で表に出るので B

### R2-7（B・検証）手伝い役の側の守りを確かめる V が無い

- 場所: HM-8 の 2・3 つ目の項、V-8
- 問題: 「断る経路は EditMode で確かめる」は C# の判定の関数（Player の側）だけに届く。手伝い役（Swift、`test_drive` の初め）の守りは、どの V にも無い。この Mac で手伝い役を流して確かめることは決まり（区分 3）でできないので、確かめる場所は VM しかない
- 根拠: native-toolkit は、VM の中で「関門が断る」項目を毎回流している（stage2 notes 864 行「the app's gate refuses without NTK_HOST」）。`VMGate.swift` の判定は純粋な関数（`allows(environment:hypervisorPresent:marker:)`、30〜38 行）に分けてある
- 直し方: 手伝い役の判定も純粋な関数に分け、VM の中で「run の環境変数を渡さない」「違う run を渡す」の 2 つで、何も押さずに失敗で終わることを V-8 に足す（VM の中なので許可は要らない）

### R2-8（B・実現性）「許可の前」と「許可の後」は別のコピーなのに、許可が引き継がれるかを確かめていない

- 場所: HM-7、HM-3（run の外のコピーの `lsregister -u`）、1 章（run ごとに `~/ntk-unity/runs/<run>/` へ写し、後片付けで消す）
- 問題: 「許可の前」の run で Allow したコピーは、その run の後片付けで消え、次の run の前に LaunchServices からも外れる。「許可の後」の run は別の道の新しいコピーで、通知の許可（15 は ncprefs、26 は group の設定）がそのまま効くかは確かめていない。native-toolkit は許可の前後を 1 つの組み立て（同じ DerivedData のコピー）の中で流しているので、前例にならない
- 根拠: native-toolkit 0a notes 161 行（登録は bundle id ごとに 1 つ、DerivedData の同じコピー）、`test_mac.sh:563-596`（リセットは bundle id で消す）
- 直し方: V-5 の「許可の後の run（authorized を確かめる）」を、「前の run のコピーを消して `lsregister -u` した後の新しいコピーで」と明記する。だめなら、許可の前後を 1 つの run（iOS の 4.5 の形）にする案を「だめなとき」に書く。V-5 で表に出るので A1 ではない

### R2-9（C）言葉と細部

- 0 章の R-1 の行は「最後の行に完了の印」、HM-4 は 1 つの JSON の `done: true`。どちらかにそろえる（JSON なら、書き換えは別名に書いてから名前を替える、と書く）
- HM-3 の道の照らしは、HELLO の道と `bundleURL` の両方を `realpath` にそろえる（native-toolkit `CApiApp.swift:226-227`）。手伝い役に期待する run のフォルダーを環境変数で渡し、その中であることも照らす
- HM-3 の `runningApplications(withBundleIdentifier:)` は native-toolkit で使っていない（`NSRunningApplication(processIdentifier:)` を使う）。sandbox の実行役から呼べるかは V-2 が見る、と 3 章に一言
- HM-8 の `hw.model` は sandbox のアプリからの読みを確かめていない（`kern.hv_vmm_present` は smoke の `sandbox` 変種で裏がある）。読めなければ閉じる側に倒れることを書く
- HM-1 の `<gen>:<n>` の `<gen>` と HELLO の `<gen>` が同じ値であること、`BYE` に `<gen>` が無い理由（最後の世代が送る）を書く

## 3. 6 章の確かめ（A1 が隠れていないか）

| 残件 | 判定 |
|---|---|
| R-9（写す中身の多くが `mac_ui_runner.py`） | A1 ではない。HM-6 で Python の条件を写すと書いた。写し漏れは資格の確かめが空になる形だが、それは「通らない VM でも流れる」で、テストの結果を黙って変えない |
| R-13（割り込みの守り、Mail、後片付け） | A1 ではない。予期しない画面（Share の後の Mail の許可の求めなど）を手伝い役が誤って押しても、Player の側の確かめ（自分の許可の状態、Dialog の答え）が違って落ちる。共用の VM に残る物は R2-4 と同じく運用の問題 |
| R-18（層 0 の Team ID） | C のまま。決まりの問題で、テストの結果は変えない |
| R-14〜R-17 | C のまま。R-14 の「15 の VM のどの Xcode で手伝い役を組むか」（0a の M-6 で 26.6 は UI テストを開けなかった）は、組み立ての失敗として表に出る |

## 4. 件数

- 0 章の判定（指摘の組で数える）: 直った 9（R-1・C-6、C-2、C-7、C-3・R-8、C-4・R-4、C-5・R-12、C-8、R-10、R-11）、ほぼ直った 1（R-6）、一部 4（C-1・R-5、R-2、R-3、R-7）、直っていない 0
- 新しい指摘: A1 0、A2 0、B 8（中心の契約 2: R2-1、R2-3）、C 1
