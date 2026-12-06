# macOS の Player のテストを VM で流す仕組みと、VM の中の UI の手伝い役 v1

- 記録日: 2026-12-01
- 計画: [2026-12-01-macos-c-abi-2c-plan-design-v2.md](2026-12-01-macos-c-abi-2c-plan-design-v2.md) の MU-11 と段 2（利用者の判断 6.1: 起動する確かめは 15 と 26 の VM、システムの画面は VM の中の UI の手伝い役、1.x の記録は取らない）
- 手本:
  - iOS の手伝い役 [ios-c-abi-2 の designs/2026-11-15-ios-ui-driver-design-v3.md](../../ios-c-abi-2/designs/2026-11-15-ios-ui-driver-design-v3.md)（XCUITest の 1 メソッドが行のプロトコルで Player の依頼を受けて押す。`Tests/PlayMode/IosUiDriver*.cs`、`Tools~/IosUiTests/`、`scripts/verify_unity_ios.sh`）
  - native-toolkit の VM の実行役 `scripts/test_mac.sh`（VM の資格と同一性の確かめ、ssh と tar、上限付きの実行、通知の準備と許可のリセット、後片付け）と、macOS の UI テストの押し方（`mac/MacLibraryCApiUITests/Support/CApiApp.swift`、`CApiNotificationCenter.swift`）。0a の 4.3（VM の中の XCUITest が許可の求め・バナー・コールドスタート・ピッカー（Escape）・`NSAlert`・パネルを扱えた）
  - 段 1 の `probe-s1/scripts/vm_run.sh`（ホストで組んだ Unity の `.app` を `tar` で写し、`open -n` で起動し、container のログを読んだ。15.8.3 と 26.6.2 で動いた）
- 決まり: native-toolkit `agent-rules/device-testing.md` の macOS の節（区分 2・3 は資格のある VM、この Mac では UI テストを流さない、`tart run --no-graphics --no-clipboard`、`--dir` なし、受け渡しは ssh と tar）。VM は共用で同時に 1 台、使う前に native-toolkit のセッションに知らせ、止める前に `sync`

## 1. 前提（事実）

| # | 事実 | 出典 |
|---|---|---|
| H-1 | VM（`ntk-macos-15-new` 15.8.3、`ntk-macos-26` 26.6.2）に Unity は無い。Xcode は 26.3 と 26.6 がある。画面は 1024×768 | test_mac.sh 1262 行、stage2 notes 1153 行 |
| H-2 | ホストで組んだ Team 署名・sandbox の Unity の `.app` は、`tar` で写して `open -n`（ssh から。自動ログインした admin の GUI のセッション）で起動した | 段 1 の結果 |
| H-3 | macOS の XCUITest の実行役（`…UITests-Runner.app`）は App Sandbox の中で動き、`network.client` はあるが `network.server` は無い（ホストで組んだ物の entitlement。VM の ad-hoc の物も同じ形の見込み） | 読み取りの報告 3 章 |
| H-4 | 自分で組んでいないアプリには `XCUIApplication(bundleIdentifier:)` でつながる（通知センターの前例）。Unity の Player につないで要素を読めるかは iOS（V-2）でしか確かめていない | `CApiNotificationCenter.swift:23-25`、iOS design v3 V-2 |
| H-5 | 通知のバナーを出すには `dndMirrored=false`（「画面の共有中も通知を許す」）が要る。15 は `com.apple.ncprefs`、26 は `group.com.apple.usernoted` を `defaults import` で直す。許可のリセットは ncprefs から消して daemon を起こし直す（VM で 5/5） | 0a 4.1・4.4、0d notes、`test_mac.sh` 458-596 行 |
| H-6 | 通知センターから起動したプロセスには環境変数も引数も届かない。native-toolkit は `/private/tmp` のマーカーで解いた（sandbox 付きの Unity の Player はそこを読めない見込み） | `VMGate.swift`、読み取りの報告 3 章 |
| H-7 | 15 の共有のピッカーには Copy が無い。26 は通知センターの要素ツリーが揺れ、パネルは横スクロールが要る | 0a 4.3、0d notes |
| H-8 | 製品版の C ABI の Share には閉じる口が無い（`Share.h:123`）。Dialog は `ntk_dialog_cancel` で閉じられる | ヘッダー |

## 2. 形（推す案）

```
ホスト（この Mac）                         VM（15 か 26、1 台ずつ）
 scripts/verify_unity_mac.sh
  ├ Unity の書き出し（テスト用のシーン）
  ├ xcodebuild（Team 署名、sandbox、テスト用の entitlement）
  ├ 起動前の確かめ（層 0）
  ├ tart run → 資格と同一性の確かめ
  ├ tar | ssh で .app と手伝い役のソースを写す ──▶ ~/ntk-unity/runs/<id>/
  ├ ssh: 通知の準備（dndMirrored、許可のリセット、別のコピーの登録の掃除）
  ├ ssh: 手伝い役を組んで背景で起こす ─────────▶ xcodebuild test-without-building（XCUITest）
  ├ ssh: Player を open -n（設定は container のファイル）▶ Player が 127.0.0.1:<port> で待ち受ける
  │                                                 手伝い役がつなぎ、依頼を受けて押す
  ├ ssh: 結果のファイルを読む ◀──────────────────── container の results.json と手伝い役の結果
  └ 後片付け（消す、sync、tart stop）
```

## 3. 決めること

### HM-1 通信の向き

- **案**: iOS と逆にし、**テスト用の Player が `127.0.0.1` で待ち受け、手伝い役（XCUITest）がつなぐ**（H-3。実行役に `network.server` が無いため）。テスト用の Player の `.app` は、sandbox を保ったまま `com.apple.security.network.server` を足して組む（パッケージは entitlement を足さない（MU-13）。テスト用の書き出しにだけ足す）
- 行のプロトコルは iOS の形（UTF-8 の 1 行、`HELLO`・`READY`・`<n> <cmd> …`・`<n> ok|fail`・`BYE`、文字列は Base64、理由は決まった語）をそのまま写す。iOS の `IosUiDriverProtocol.cs` の組み立てと EditMode のテストを写す（`MacUiDriverProtocol.cs`）
- 段 2 の最初のスパイク（V-1）で、(a) 実行役が `127.0.0.1` で待ち受けられないこと（iOS の形がだめなこと）と、(b) この案の形でつながることを VM で確かめる。だめなら、VM の中に ssh で起こす非 sandbox の中継（両方がクライアントになる）にする

### HM-2 手伝い役の置き場所と組み方

- **案**: `Tools~/MacUiTests/`（`~` で Unity が取り込まない。iOS の `Tools~/IosUiTests/` と同じ）に、ダミーのホストのアプリと UI テストのターゲットの Xcode のプロジェクトを置く。VM の中でソースから ad-hoc で組む（native-toolkit と同じ）。手伝い役は `XCUIApplication(bundleIdentifier:)` で、`open -n` で起動済みの Player につなぐ（`launch()` しない）
- 押し方は native-toolkit の `CApiApp`・`CApiNotificationCenter` の関数を写す（パス・待ち方・OS ごとの違い（H-7）・前面の判定を AppKit の値で行うことを含む）。写した元のコミットを記録する。native-toolkit の物を直に参照しない（リポジトリをまたいだ依存を作らない）

### HM-3 Player の起動と設定の渡し方

- **案**: Player は ssh から `open -n <.app>` で起動する。設定（run id、待ち受けの port、手順の名前）は、起動の前にホストが ssh で **Player の container の中のファイル**（`~/Library/Containers/<bundle id>/Data/Library/Application Support/<bundle id>/ntk-test-config.json`）に書く。通知センターからのコールドスタート（H-6）でも同じファイルを読める
- port は固定の候補の中から空いているものをホストが選んでファイルに書く（Player は bind に失敗したら結果に書いて終わる）。手伝い役には同じ port を環境変数（`TEST_RUNNER_NTK_PORT`）で渡す
- テスト用の bundle id は `com.jonghyunkim.nativetoolkit.mactest`（サンプルの `com.jonghyunkim.nativetoolkit.mac` と分ける。通知の許可を引き継がない）

### HM-4 テストの書き方と結果

- **案**: iOS の段 2 と同じく、Unity の Test Runner の Player は使わない（「Create Xcode Project」が要るため。MU-1）。**テスト用のシーン**が設定の手順の名前で決まった手順を流し、各項目を `results.json`（container）に書く。項目は `{id, outcome: pass|fail|skip, detail}`。ホストは ssh で読み、**期待した項目がすべて pass で、skip と 0 件を失敗にする**（iOS の 6 章のゲートと同じ）
- 手順は機能ごとのクラスに分け、段 3 の各機能の設計書で項目を足す。段 2 では「各機能を呼べる」（`ntk_version`、install、許可の状態の取得、Dialog を出して手伝い役が押す、Share を出して手伝い役が Escape、名前付きの貼り付け板への書き読み）の最小の手順だけを置く
- 1.x のまま（3-S の前）でも流せるよう、手順の呼ぶ先は各 Manager の公開 API にする（ネイティブの C ABI を直に呼ばない）。**段 3-R で、機能ごとの項目の表を 1.x のまま流して記録する**（計画書 6.2、利用者の判断）。3-S で「使えない」の期待に替え、移すたびに 2.0.0 の期待に戻す（1.x と 2.0.0 で違う期待は、機能ごとの印で分ける。iOS の `NTK_IOS_CABI_2_*` と同じ）

### HM-5 依頼の命令

- **案**: iOS の命令を macOS の画面に写す。段 2 で作るのは次まで（ほかは段 3 の機能の設計で足す）
  - `alert-tap <button の title|index>`、`alert-absent`
  - `panel-cancel`、`panel-choose <fixture の名前>`（fixture は VM の中に手伝い役が作るフォルダー）
  - `picker-escape`、`picker-absent`
  - `permission-answer allow|deny`
  - `banner-click <title>`
  - `background`、`front`（前面の判定は AppKit の値）
- 待ち方は iOS の D-6（先に依頼を出し、Player がシステムの画面を開き、答えを待つ）。再接続と覚えた答え（同じ番号は押し直さない）も写す

### HM-6 VM の扱い（`test_mac.sh` から写すもの）

- **案**: `scripts/verify_unity_mac.sh` に次を写す（関数の名前と中身。元の行を記録する）
  - VM の資格（`vm_qualify`: `kern.hv_vmm_present`、`hw.model`、Apple アカウント無し、共有フォルダー無し、`tart run` の引数（`--no-clipboard`、`--dir` 無し）、tart の MAC と ssh の相手の一致）と同一性の束ね（`vm_ssh` の IOPlatformUUID・bootsessionuuid・boottime）
  - ssh の呼び方（`vm_ssh_raw` の options）、`tar` での受け渡し、上限付きの実行、`on_exit` での後片付け
  - 通知の準備（`vm_prepare` の `dndMirrored`、ほかのアプリの通知の記録の削除、NotificationCenter の起こし直し）、許可のリセット（`vm_reset_permission`）、run の外のコピーの登録の掃除
- VM は 1 台ずつ起こして止める（共用。同時に 1 台）。起こす前に `tart list`、止める前に `sync`。native-toolkit のセッションには、使う回の前に知らせる（この知らせはスクリプトの外で行う）
- VM の UUID を固定するか（native-toolkit の `VM_PROFILES` の SHA-256）: **固定する**。native-toolkit の値と同じにし、VM が作り直されたら両方で直す

### HM-7 通知の許可の回の分け方

- **案**: iOS の 4.5 と同じ。許可は bundle id ごとに 1 回しか聞けないので、run を「許可の前（求め → 答え）」と「許可の後」に分け、各 run の前に許可をリセットする（H-5）

## 4. 確かめ（段 2 のスパイク）

| # | 確かめ | だめなとき |
|---|---|---|
| V-1 | VM の中で、XCUITest の実行役が `127.0.0.1` で待ち受けられるか（できない見込み）。テスト用の Player（sandbox と `network.server`）が待ち受け、実行役がつなげるか | HM-1 の中継の案 |
| V-2 | 実行役が `XCUIApplication(bundleIdentifier:)` で、`open -n` で起動済みの Unity の Player につながり、窓と状態（前面）を読めるか | 手伝い役が `launch()` で起動する形 |
| V-3 | Player がシステムの画面（`NSAlert`、Share のピッカー、通知の許可の求め）を開いている間に、手伝い役が押せるか。押している間に Player の待ち受けが応えられるか（Dialog の間も main が回ることは 1a-9 の M-8 で分かっている） | 押し方を native-toolkit の形に寄せ直す |
| V-4 | コールドスタート: Player を終了し、バナーのクリックで起動したプロセスが container の設定を読み、待ち受けて手伝い役とつながり直せるか | 設定の置き場所を変える |
| V-5 | 15 と 26 の両方で V-1〜V-4 | OS ごとの扱いを足す |
| V-6 | 1 回の run の時間（書き出し、組み立て、写し、手伝い役の組み立て、流す） | 手伝い役の組み立てを VM の中で使い回す |

## 5. この設計書で決めないこと

- 各機能の手順の項目（段 3 の機能の設計書）
- サンプルの画面の自動の UI テスト（iOS の段 4 にあたる。段 4 で決める）
- `test_mac.sh` との共有（今回は写す。共通化は両方が固まってから）
