# macOS の Player のテストを VM で流す仕組みと、VM の中の UI の手伝い役 v2

- 記録日: 2026-12-01
- 計画: [2026-12-01-macos-c-abi-2c-plan-design-v2.md](2026-12-01-macos-c-abi-2c-plan-design-v2.md) の MU-11 と段 2（利用者の判断 6.1、6.2: 起動する確かめは 15 と 26 の VM、システムの画面は VM の中の UI の手伝い役、**1.x の記録は 4 機能とも取る**（段 3-R））
- 前の版: [v1](2026-12-01-macos-vm-test-harness-design-v1.md)。手本と事実（H-1〜H-8）は v1 の 1 章のとおりで、この版は変えた所と決め直した所を全部書く
- 決まり: native-toolkit `agent-rules/device-testing.md` の macOS の節。VM は共用で同時に 1 台、使う前に native-toolkit のセッションに知らせ、止める前に `sync`

## 0. v1 からの変更（レビュー v1）

レビュー v1（[サブエージェント](../reviews/2026-12-01-macos-vm-test-harness-design-review-v1-subagent.md)、[Codex](../reviews/2026-12-01-macos-vm-test-harness-design-review-v1-codex.md)）は A1 が 2（サブエージェント R-1、Codex C-1）。

| 指摘 | 区分 | 直したこと |
|---|---|---|
| サブエージェント R-1、Codex C-6 | A1・B | 結果を run に結び付ける（HM-4）: run ごとの結果のファイル名、中に run id と世代、最後の行に完了の印。ホストは起動の前に古い結果を消し、run id と完了の印が無ければ失敗にする |
| Codex C-1、サブエージェント R-5 | A1・B | VM でしか動かない守り（HM-8 を新設）: テスト用の Player と手伝い役の入口で、VM であることと run の指定を確かめ、違えばシステムの画面にも通知にも触れずに終わる |
| サブエージェント R-2、Codex C-2 | 中心の B | 行のプロトコルに**プロセスの世代**を足す（HM-1）。覚えた答えの鍵は（世代、番号）。逆向きにする理由（iOS 設計 8 章の退けた理由への答え）も書いた |
| サブエージェント R-3、Codex C-7 | 中心の B | 合否に手伝い役の成否（対象のテストがちょうど 1 件成功、終了コード 0、`BYE` の完了）を入れる。上限の時間を run ごとに決める（native-toolkit の 240 秒の上限を写さない）（HM-4、HM-6） |
| Codex C-3、サブエージェント R-8 | B | 同じコピーかを照らす（HM-3）: Player は HELLO で pid・`.app` の実の道・build の印を送り、手伝い役は `NSRunningApplication` で同じ bundle id のプロセスが 1 つでその道であることを照らす。コールドスタートの間は `front`（`activate()` は止まったアプリを起動する）を使わない |
| Codex C-4、サブエージェント R-4 | B | 設定の渡し方（HM-3）: ふつうの起動は段 1 で動いた `open -n --args`。Player は受けた設定を自分の container に書き、コールドスタートの起動（引数が届かない）はそれを読む。ホストが ssh で container を前もって作る形はやめた |
| Codex C-5、サブエージェント R-12 | B・A2 | 許可の回（HM-7）: リセットは「許可の前」の run の前だけ。その run が Allow で終わり、「許可の後」の run は始めに状態が authorized であることを確かめる |
| Codex C-8 | B | 押した後で答えが届く前に切れたときの確かめを V に足した（V-7） |
| サブエージェント R-7 | B | VM の同時使用の守り（HM-6）: スクリプトが起こす前と止める前に `tart list` を見る。`pkill` はこの run の子だけに当てる |
| サブエージェント R-10 | B | fixture のフォルダーは、sandbox の手伝い役でなくホストが ssh で作る（HM-5） |
| サブエージェント R-6 | B | テスト用の書き出しはウインドウ（1000×700）、`runInBackground` を入れる（HM-4） |
| サブエージェント R-11 | B | v1 の「iOS も Test Runner の Player を使わない」は誤り。iOS は Test Runner の Player を書き出しだけで使う（`verify_unity_ios.sh:498`）。macOS は「Create Xcode Project」の書き出しと、Player が自分で手順を流す形が要るので、自前のシーンにする（HM-4） |

直さなかった指摘は 6 章。

## 1. 形

```
ホスト（この Mac）                         VM（15 か 26、1 台ずつ）
 scripts/verify_unity_mac.sh
  ├ Unity の書き出し（テスト用のシーン、bundle id …mactest、ウインドウ）
  ├ xcodebuild（Team 署名、sandbox、テスト用に network.server）
  ├ 起動前の確かめ（層 0）
  ├ tart list → tart run → 資格と同一性の確かめ
  ├ tar | ssh で .app と手伝い役のソースを写す ──▶ ~/ntk-unity/runs/<run>/
  ├ ssh: 通知の準備、別のコピーの登録の掃除、fixture
  ├ ssh: 手伝い役を組んで背景で起こす ─────────▶ XCUITest（VM の守り → つなぐのを繰り返す）
  ├ ssh: open -n <.app> --args <設定> ─────────▶ Player（VM の守り → 127.0.0.1 で待ち受け）
  ├ （コールドスタートの回: 手伝い役がバナーを押す → 同じ .app が起き、container の設定を読む）
  ├ ssh: 結果を読む ◀───────────────────────── results-<run>.json と手伝い役の xcresult
  └ 後片付け（消す、sync、tart stop）
```

## 2. 決めること

### HM-1 通信の向きと行のプロトコル

- **テスト用の Player が `127.0.0.1` で待ち受け、手伝い役（XCUITest）がつなぐ**（H-3。実行役は sandbox で `network.server` が無い）。Player の `.app` は sandbox のまま、テスト用の書き出しにだけ `com.apple.security.network.server` を足す
- iOS の設計 8 章が逆向きを退けた理由への答え:
  - 「手伝い役の側に繰り返しが要る」: 手伝い役は、つなげるまで 1 秒ごとに繰り返す（上限は run の上限。コールドスタートで Player が入れ替わる間も同じ繰り返しでつなぎ直す）
  - 「Player が手伝い役の有無を知れない」: Player は待ち受けを始めてから決まった時間（30 秒）手伝い役が来なければ、手伝い役の要る項目を skip と書く。skip はゲートで失敗（HM-4）
- 行は iOS の形（UTF-8 の 1 行、4096 バイトまで、文字列は Base64、理由は決まった語）。**`HELLO <run> <gen> <bundle id> <pid> <app の道> <build の印>`**、`READY <run> <gen>`、`<gen>:<n> <cmd> …`、`<gen>:<n> ok|fail …`、`BYE <run>`
  - `<gen>` はプロセスの世代。Player は起動のたびに container の `generation` を 1 増やして使う（ふつうの起動が 1、コールドスタートで起きたプロセスが 2…）
  - 手伝い役は、同じ run の新しい世代の HELLO を受け入れ、前の世代の未決の命令は「切れた」で終わらせる。覚えた答えの鍵は（世代、番号）。同じ世代の同じ番号は押し直さず覚えた答えを返す
- 組み立ては `Tests/PlayMode/MacUiDriverProtocol.cs`（ガード無し）に置き、EditMode で確かめる（iOS の `IosUiDriverProtocol.cs` を写す）

### HM-2 手伝い役の置き場所と組み方

- `Tools~/MacUiTests/`（ダミーのホストのアプリと UI テストのターゲット）。VM の中でソースから ad-hoc で組む。手伝い役は 1 つのテストのメソッド（`test_drive`）で、`XCUIApplication(bundleIdentifier:)` で起動済みの Player を扱い、`launch()` しない
- 押し方は native-toolkit の `CApiApp`・`CApiNotificationCenter` の関数を写し、写した元のコミットを記録する（直に参照しない）

### HM-3 Player の起動、設定、同じコピーの照らし

- ふつうの起動は `open -n <.app> --args -ntkRun <run> -ntkPort <port> -ntkSteps <手順> -ntkToken <build の印>`（段 1 で動いた形）。Player は受けた設定を container の `ntk-test-config.json` に書く
- 通知センターからのコールドスタート（引数が届かない、H-6）は、Player が container の設定を読む。設定の run が今の run であることは、ホストが前もって知らせた値でなく、手伝い役が HELLO の run と照らして決める（違えば「別の run」で fail）
- **同じコピーの照らし**: Player は HELLO に pid と `.app` の実の道と build の印（`Info.plist` の `NTKTestBuildToken`）を入れる。手伝い役は `NSRunningApplication.runningApplications(withBundleIdentifier:)` が 1 つで、その pid と `bundleURL` が HELLO と同じことを確かめ、違えば fail。ホストは VM の中で、run の外に登録された同じ bundle id のコピーを `lsregister -u` で外す（native-toolkit の `vm_unregister_outside`）
- コールドスタートの間（前のプロセスが終わってから新しいプロセスの HELLO まで）は、手伝い役は `front`（`activate()`）を使わない
- テスト用の bundle id は `com.jonghyunkim.nativetoolkit.mactest`

### HM-4 テストの書き方、結果、合否

- Unity の Test Runner の Player は使わない（macOS は「Create Xcode Project」の書き出しが要り、Player が自分で手順を流す形が要る）。**テスト用のシーン**が設定の手順を流す。手順の呼ぶ先は各 Manager の公開 API（1.x のままでも流せる。段 3-R で 1.x を記録する。3-S で「使えない」の期待に替え、移すたびに 2.0.0 の期待に戻す。期待の違いは機能ごとの印で分ける）
- 結果は container の **`results-<run>.json`**。中身は `{run, generations: [...], items: [{id, gen, outcome: pass|fail|skip, detail}], done: true}`。`done` は全部の手順の後に最後に書く
- ホストの合否（ゲート）:
  - 起動の前に、container の `results-*.json` を消す
  - `results-<run>.json` があり、`run` が今の run、`done` が true、期待した項目の一覧（ホストが手順から決める）がすべて pass。skip、欠け、0 件は失敗
  - 手伝い役: 対象のテスト（`test_drive`）がちょうど 1 件成功、xcodebuild の終了コード 0、`BYE` を受けて終わった
  - どれか 1 つでも欠けたら失敗
- 上限の時間: 手順ごとに Player が持つ（項目ごとの期限）。run 全体の上限をホストが持ち、手伝い役の xcodebuild にも同じ上限を渡す（native-toolkit の 240 秒の上限は写さない）
- テスト用の書き出しはウインドウ（1000×700。VM の画面は 1024×768）、`runInBackground` を入れる

### HM-5 依頼の命令

- 段 2 で作るのは: `alert-tap <title|index>`、`alert-absent`、`panel-cancel`、`panel-choose <fixture>`、`picker-escape`、`picker-absent`、`permission-answer allow|deny`、`banner-click <title>`、`background`、`front`
- fixture のフォルダーは、ホストが ssh で VM の中に作る（sandbox の手伝い役は作れない）
- 待ち方は iOS の D-6（先に依頼を出し、Player がシステムの画面を開き、答えを待つ）。再接続と覚えた答えは HM-1 の（世代、番号）

### HM-6 VM の扱い

- `scripts/verify_unity_mac.sh` に、native-toolkit の `test_mac.sh` の次を写す: ssh の呼び方（`vm_ssh_raw`）、同一性の束ね（`vm_ssh`、IOPlatformUUID・bootsessionuuid・boottime）、`tar` での受け渡し、上限付きの実行（上限は HM-4）、`on_exit` での後片付け、通知の準備（`dndMirrored`、ほかのアプリの通知の記録、NotificationCenter の起こし直し）、許可のリセット、run の外のコピーの登録の掃除。資格の判定は `mac_ui_runner.py` の `vm_qualification` と `tart_run_problems` の条件を写す（Python。VM の UUID の SHA-256 は native-toolkit の `VM_PROFILES` と同じ値を持つ）
- **VM の同時使用の守り**: 起こす前に `tart list` で動いている VM が無いことを確かめ、止める前にもう一度、自分が起こした VM であることを確かめる。`pkill` はこの run の子の process group にだけ当てる（`test_mac.sh:297` の `pkill -x xcodebuild` は写さない）。native-toolkit のセッションへの知らせは、スクリプトの外で行う

### HM-7 通知の許可の回

- run を「許可の前」と「許可の後」に分ける
  - 「許可の前」の run の前にだけ許可をリセットする（15 は ncprefs、26 は group の設定。`test_mac.sh:563` の形）。始めに状態が notDetermined であることを確かめ、許可の求め → 手伝い役が Allow（か Deny）で終わる
  - 「許可の後」の run はリセットしない。始めに状態が authorized であることを確かめる（違えば準備の失敗）
- Deny の回とリセットのやり直しを V-5 で確かめる

### HM-8 VM でしか動かない守り（新設）

- **テスト用の Player**: 手順を始める前に（Manager を呼ぶ前に）、`sysctlbyname` で `kern.hv_vmm_present == 1` と `hw.model` が `VirtualMac` で始まることを確かめ、設定の run と build の印が揃っていることを確かめる。違えば結果に「not a VM」と書いて終わる（システムの画面も通知も出さない）。通知の install は製品のコード（`Main.cpp`）が起動の初めに入れるが、delegate を入れるだけで画面には何も出さない
- **手伝い役**: `test_drive` の初めに同じ確かめをし、環境変数で渡された run と照らす。違えば何も押さずに失敗
- 断る経路は、EditMode で確かめる（判定の関数をガードの外の純粋な関数にする）

## 3. 確かめ（段 2 のスパイク）

| # | 確かめ | だめなとき |
|---|---|---|
| V-1 | VM の中で、XCUITest の実行役が `127.0.0.1` で待ち受けられないこと（iOS の形がだめなこと）と、テスト用の Player（sandbox と `network.server`）が待ち受け、実行役がつなげること | VM の中の非 sandbox の中継 |
| V-2 | 手伝い役が `XCUIApplication(bundleIdentifier:)` で `open -n` の Player を扱え、`NSRunningApplication` で pid と道を照らせること | 手伝い役が `launch()` で起動する形 |
| V-3 | Player がシステムの画面（`NSAlert`、Share のピッカー、通知の許可の求め）を開いている間に、手伝い役が押せ、Player の待ち受けが応えること | 押し方を native-toolkit の形に寄せ直す |
| V-4 | コールドスタート: 世代 1 で予約して終わり、手伝い役がバナーを押し、同じコピーの世代 2 が container の設定を読み、つなぎ直す。世代 1 と 2 で違う命令を送り、それぞれ 1 回だけ押されること | 設定の置き場所、世代の決め方を変える |
| V-5 | 許可の前の run（リセット → notDetermined → Allow と Deny）と許可の後の run（authorized を確かめる）、Deny の後のリセット。15 と 26 | OS ごとの扱いを足す |
| V-6 | 1 回の run の時間（書き出し、組み立て、写し、手伝い役の組み立て、流す） | 手伝い役の組み立てを VM の中で使い回す |
| V-7 | 押した後で答えが届く前に接続を切り、つなぎ直して同じ番号を送ると、押し直さずに覚えた答えが返ること（iOS の故障の注入の形） | 覚えた答えの持ち方を直す |
| V-8 | 守り（HM-8）: この Mac でテスト用の Player を起動しても（許可を得てから）、手順を始めずに「not a VM」で終わること。EditMode の判定のテスト | 守りを直す |
| V-9 | ゲート（HM-4）: 古い全部 pass の結果を残して今回を途中で止める、手伝い役をわざと失敗させる、のどちらも失敗になること | ゲートを直す |

V-8 のこの Mac での起動は、利用者の許可を得てから行う（native-toolkit の決まり）。EditMode の判定のテストで足りるなら、起動は省く。

## 4. 決めないこと

- 各機能の手順の項目（段 3-R の項目の表と段 3 の機能の設計書）
- サンプルの画面の自動の UI テスト（段 4）
- `test_mac.sh` との共有（今回は写す）

## 5. 段 2 の進め方

スパイク V-1〜V-4（15 の VM）→ 結果で HM-1〜HM-3 を確かめる → 実装（スクリプト、手伝い役、Player の手順の口、プロトコル、ゲート）→ V-5〜V-9 → 1.x のまま最小の手順を 15 と 26 で流す → 実装のレビュー

## 6. 残件（レビュー v1 で直さなかった指摘）

| 指摘 | 区分 | 扱い |
|---|---|---|
| サブエージェント R-9（写す関数の中身の多くは `mac_ui_runner.py` にある） | B | HM-6 に、資格の判定は `mac_ui_runner.py` の条件を写すと書いた。中身の範囲は実装で決める |
| サブエージェント R-13（割り込み・後片付け・共用の VM に残す物が native-toolkit より少ない） | B | 実装で native-toolkit の `UnexpectedInterruptionGuard`、`vm_clean`・`vm_finish` に当たる物を写す。実装の結果のファイルにチェックリストとして写す |
| サブエージェント R-18（層 0 の出力に Team ID が出る） | C（決まりに関わる） | 実装で、層 0 は Team を「アプリと同じ / 違う」だけで出す（1a-9 の `make_app.sh` と同じ）。Team ID と証明書の名前は出さない |
| サブエージェント R-14〜R-17 | C | 記述の整合だけ |
