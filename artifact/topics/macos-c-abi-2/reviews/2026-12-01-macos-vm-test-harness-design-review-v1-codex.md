# VM のテストの仕組みの設計書 v1 のレビュー（Codex、1 回目）

- 記録日: 2026-12-01
- 対象: [../designs/2026-12-01-macos-vm-test-harness-design-v1.md](../designs/2026-12-01-macos-vm-test-harness-design-v1.md)
- レビュアー: Codex（`codex:codex-rescue`）
- 件数: **A1 1、A2 0、B 7、C 0**

| ID | 区分 | 場所 | 指摘 | 根拠 | 直し方 |
|---|---|---|---|---|---|
| C-1 | A1 | 52 行、HM-4・HM-6 | VM でしか流さない制約を確かめるのがシェルの側だけ。設定を渡して Player や UI テストをホストで直に起動すると、制約を通らずに通知とシステムの画面を操作できる。V-1〜V-6 は VM の中の正常な形だけで、この経路を捕まえない | native-toolkit `agent-rules/device-testing.md:84`（ホストで UI テストを流さない）。手本は UI テストの入口（`mac/MacLibraryCApiUITests/Support/CApiUITestCase.swift:297`）とアプリの通知の install の前（`mac/MacLibraryCApiUITestApp/UITestAppMain.swift:26`）で確かめる | テスト用の Player と手伝い役の入口で、VM の実測の値と run の指定を照らす。Player は通知の install の前に断り、コールドスタートでも読める container の中の指定を使う。断る経路を、システムの画面に触れない単体の確かめで確かめる |
| C-2 | B | 47 行、HM-5・V-4 | iOS の再接続の約束をそのまま写すと、コールドスタートの新しいプロセスは別の run の HELLO を送り、手伝い役に断られる。設定の run id を使い回すだけでは、命令の番号が 1 に戻り、前のプロセスの別の命令の覚えた答えを返す。V-4 の「つながり直せる」では後者を捕まえない | `Tests/PlayMode/IosUiDriver.cs:56・109・218`（run id を起動時に作り、命令の番号はプロセスの static）、`Tools~/IosUiTests/NtkUiTests/DriverUITests.swift:80・101` | run id とは別にプロセスの世代を決め、重複の判定の鍵と再開の位置を決める。V-4 に、起動し直す前後で違う命令を送り、それぞれ 1 回だけ押されたことを確かめる項目を足す |
| C-3 | B | 96 行 | V-2・V-4 が、押している相手と起動し直したコピーが同じことを確かめない。別のコピーも同じ container の設定を読める | native-toolkit `stage0a-working-notes.md:241`（通知のクリックが別のコピーを起動した）、`CApiApp.swift:221・234`（起動の前後で印とプロセスの実の道を照らす）、Apple の `XCUIApplication.init(bundleIdentifier:)`（macOS では同じ bundle id の物が複数ありうる） | PID・bundle の実の道・build と run の印を、つないだ相手と UI の相手で照らす。V-4 で前のプロセスの終わり・新しいプロセス・同じコピーを確かめ、その間は `front` での起動を禁じる（`activate()` は止まっているアプリを起動する） |
| C-4 | B | 57 行 | 新しい bundle id の最初の起動の前には container が無いのに、Player の起動の前に設定を書く手順になっている | Apple の App Sandbox の container は最初に使うときに作られる。段 1 は container を消してから起動し、起動の後にログを読んだ（`probe-s1/scripts/vm_run.sh:19`）。起動の前に書く形は確かめていない | システムの機能を呼ばない初めの起動で container を作って終わらせ、設定を書いてから本番を流す。15 と 26 で container の無い所から確かめる。ssh で前もって作るだけで足りるかは未確かめの仮説として扱う |
| C-5 | B | 89 行 | 「許可の後」の run も前にリセットするので、許可済みにならない | `stage0a-working-notes.md:154`（リセットで未決に戻る）、iOS `ios-ui-driver-design-v3.md:168`（同じ fixture で「未許可の確かめ → Allow → 許可が要るテスト」） | 各 run でリセットの後の初めの状態を確かめ、許可の後の run では Allow と許可済みの確かめを準備に入れる。V-5 に、両方の OS で Allow・Deny の後のリセットを足す。26 は ncprefs でなく group の設定（`test_mac.sh:563`） |
| C-6 | B | 63 行 | 決まった名前の `results.json` を今回の結果と見分けられない。前の回の全部 pass が残り、今回が書く前に止まっても合格に見える | 対象 57・63 行。iOS は今回の GUID を結果と完了のファイルの名前に使う（`scripts/verify_unity_ios.sh:568`） | run ごとの結果の道、run id、全部の項目の後の完了の印。古い全部 pass を残して今回を途中で止め、必ず失敗することを確かめる |
| C-7 | B | 38 行、HM-4 | 手伝い役の成否が合否に入っていない | iOS は完了の後に手伝い役の終わりを待ち、対象のテストの結果と xcodebuild の終了コードの両方を見る（`verify_unity_ios.sh:426`）。対象のテストがちょうど 1 件成功することも求める（`ios-ui-driver-design-v3.md:184`） | 手伝い役のテスト 1 件の成功、終了コード 0、BYE の完了を必須にする。Player が全部 pass を書いた後に手伝い役をわざと失敗させる確かめを足す |
| C-8 | B | 76 行、V-1〜V-6 | 向きを逆にした後の再送と重複の除きを確かめていない。押した後で答えが届く前に切れたとき、同じボタンをもう一度押す実装でも通る | iOS の専用のテスト（`Tests/PlayMode/IosShareSamplePlayerTests.cs:50`）と手伝い役の故障の注入（`DriverUITests.swift:116`） | 逆にした向きで同じ故障の注入を行い、つなぎ直し・同じ番号の再送・実の操作 1 回・覚えた答えの返しを両方の OS で確かめる |

補足: Codex は、sandbox のネットワークと、`open -n` で起動したアプリへの `XCUIApplication(bundleIdentifier:)` の接続は「それだけで成り立たないとは言えない」として欠陥に挙げなかった。
