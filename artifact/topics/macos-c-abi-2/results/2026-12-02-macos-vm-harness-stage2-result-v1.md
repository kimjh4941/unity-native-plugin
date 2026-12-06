# 段 2: VM のテストの仕組みの実装と最初の VM の回 v1

- 記録日: 2026-12-02（流したのは 2026-12-02 00:40〜01:10、UTC で 12-01 15:43〜16:10）
- 設計: [../designs/2026-12-01-macos-vm-test-harness-design-v3.md](../designs/2026-12-01-macos-vm-test-harness-design-v3.md)。スパイク V-1・V-2: [2026-12-02-macos-vm-harness-spike-result-v1.md](2026-12-02-macos-vm-harness-spike-result-v1.md)
- コミット: 実装 `a10642a`、実装レビュー v1 の直し `5fd57be`（[対応](../reviews/2026-12-02-macos-vm-harness-implementation-review-v1-response.md)）、VM の回で見つけた物の直し `eb95173`・`ac94125`
- 形: Unity 6000.4.2f1、Mono、native-toolkit 1.x（`dist/1.14.0`、`unity-mac-native-toolkit-1.3.0`）、テスト用の書き出し（bundle id `…mactest`、ウインドウ 1000×700）を Xcode 26.6 と Team の署名、sandbox・`network.server`・`user-selected.read-write` で組んだ。手伝い役は VM の中で ad-hoc で組んだ
- VM: 共有の排他（`~/.tart/ntk-vm.lock`、repo=unity-native-plugin）をスクリプトが持ち、1 台ずつ。使う前と後に native-toolkit-1e に知らせた。毎回 `sync` してから止めた

## 結果

既定の手順（`1:ping,1:dialog-alert-nogc,1:dialog-alert-drop,1:dialog-panel-cancel,1:share-picker-escape,1:permission-before-allow,1:cold-arm,2:cold-landed,2:dialog-alert-nogc`）

| 確かめ | 中身 | 15.8.3（`20261201T160402Z-vm`） | 26.6.2（`20261201T160705Z-vm26`） |
|---|---|---|---|
| V-3 | `NSAlert` を開いている間に手伝い役が押し、Player が結果を受ける（`dialog-alert-nogc`） | 通った | 通った |
| V-3 | 開くパネルを取り消す（`dialog-panel-cancel`） | 通った | 通った |
| V-3 | 共有のピッカーを Escape で閉じる（`share-picker-escape`、`Completed=false`） | 通った | 通った |
| V-3 | 通知の許可の求めに Allow（始めが notDetermined、終わりが authorized。`permission-before-allow`） | 通った | 通った |
| V-7 | 押した後、答える前に切断 → つなぎ直し → 同じ番号に覚えた答え（押し直さない、Player の結果は 1 回） | 通った（reconnects=1） | 通った（reconnects=1） |
| V-4 | 世代 1 が予約して終わる → 手伝い役が世代 1 の終わりを確かめてからバナーを押す → 同じコピーの世代 2 が保存した設定を読み（source=file）、同じ port に bind し直し、つなぎ直す → 世代 2 の命令（alert）が 1 回だけ押される | 通った | 通った |
| HM-3 | 同じコピーの照らし（HELLO の pid と道と印、ホストの期待の値、プロセスが 1 つ） | 毎回の接続で通った | 同じ |
| HM-4 | ゲート: 全部の項目が期待の世代で pass、`done`、手伝い役のテストがちょうど 1 件成功、終了コード 0、`BYE` | passed | passed |
| V-6 | 1 回の run の時間（書き出しから止めるまで） | 約 2.5 分（書き出し 35 秒。Library が温まっている時） | 約 3 分 |

実装レビューで確かめられなかった前提（R-9）: 手伝い役の `ready` の行は、テストの途中で xcodebuild の log にその場で出た。`nohup` で起こした手伝い役は、ssh を閉じた後も最後まで動いた。R-10: 1.x の Share はマウスのイベントの外（コルーチン）から呼んでもピッカーが出た（15・26 とも）。

## VM の回で見つけて直したこと

| 回 | 起きたこと | 直したこと |
|---|---|---|
| 2 | 手伝い役が始めに `The app representing com.jonghyunkim.nativetoolkit.mactest could not be found` で落ちた。Player を一度も起動していない VM では、LaunchServices が bundle id を知らず、`XCUIApplication(bundleIdentifier:)` が例外を投げる | 割り込みの見張りを、最初の HELLO を受けた後に入れる（`eb95173`） |
| 3〜4 | Player の log が container に無く、原因が見えなかった（sandbox の Player は既定の場所に log を書かない） | 起動の引数に `-logFile <container>/Logs/ntk-player.log`。後片付けの前に log と、この run の Player のクラッシュの記録を持ち帰る |
| 5 | **1.x の不具合（native-toolkit の UnityMacPlugin）**: `ShowFileDialog` を message の null で呼ぶと、アプリが `NSInvalidArgumentException: +[NSString stringWithUTF8String:]: NULL cString`（`showFileDialog + 204`）で落ちる。原因はブリッジの `UnityMacDialogManagerBridge.m` が message の NULL を確かめないこと（showDialog と 5 つのパネル、native-toolkit `498e22bd` の 40・96・159・218・269・332 行）。C# の公開 API は message の既定が null | テストの手順は message を渡す。native-toolkit に知らせた: 1.x は直さない（2.0.0 で UnityMacPlugin ごと消える）。2.0.0 の C ABI は NULL を「message なし」として扱う（`DialogMapping.swift` 89・195・201 行）。段 3-R の 1.x の既知の不具合に書く |
| 3〜8 | **1.x の不具合（このリポジトリの C#）**: `MacDialogManager` のアラートとパネルの結果が届かない（`AlertDialogResult callback error: Object reference not set …`、`FileDialogResult` も同じ）。1.x はネイティブに渡すコールバックを、参照を持たないクロージャーの delegate にしている（Share と Notification は静的な delegate と `MonoPInvokeCallback`）。同じアラートを、開いている間 Unity の GC を止めて流すと通り（`dialog-alert-nogc` pass）、止めないと毎回失敗した（回 8）。ダイアログを開いている間に GC が走ると、delegate が回収されて結果が失われる | ハーネスのダイアログの手順は、段 3 で Dialog を C ABI（静的な `MonoPInvokeCallback`）に移すまで GC を止めて流す（`WithoutGc`。移したら外す）。`dialog-alert`（GC を止めない）は 1.x の振る舞いの記録として残す。**今の 1.x の利用者に影響がある**ので、利用者に報告した |

## 段 2 の残りの確かめ（`778a8ac`、2026-12-02 01:37〜02:00）

| # | 呼び方 | 15.8.3 | 26.6.2 |
|---|---|---|---|
| V-5（許可の後） | 既定の手順（許可の前の Allow を含む）→ `--then 1:permission-after`（同じ `.app`、同じ道、リセットなし。始めが authorized） | 通った（`20261201T163742Z-vm`） | 通った（`20261201T164020Z-vm26`） |
| V-5（Deny とその後のリセット） | `--steps 1:permission-before-deny --then 1:permission-before-allow`（Deny で denied → リセット → notDetermined から Allow で authorized） | 通った（`20261201T164318Z-vm`） | 通った（`20261201T164529Z-vm26`） |
| V-10 | `--wrong-copy`（同じ bundle id と印の写しを別の道に置いて起動）→ 手伝い役が READY の前に `copy wrong-app` で断り、Player の項目は 1 つも pass しない | 通った（`20261201T164803Z-vm`） | 通った（`20261201T165006Z-vm26`） |
| V-11 | `--steps 1:idle-300,1:ping`（手伝い役の 1 つのメソッドが 5 分の静かな間を越えて答える。`-test-timeouts-enabled NO`） | 通った（`test_drive` 306 秒、`20261201T165227Z-vm`） | （OS に依らないので 15 だけ） |
| V-12 | `GuardTests`（`isVM` の純粋な関数と実の値、`isSameCopy`、run id と要求の鍵）を毎回の run の初めに VM の中で | 4 件成功（毎回） | 4 件成功（毎回） |
| V-9 | `scripts/test_mac_vm_harness.py`（ゲート: 別の run の古い結果、途中で止まった結果、skip・fail、世代違い、重複、手伝い役の失敗、BYE なし。資格: この Mac、別の VM、共有フォルダー、クリップボード、アカウント） | 15 件成功（この Mac で。VM は要らない） | - |
| V-8 | この Mac でテスト用の Player を起動しても手順を始めないこと | EditMode の判定のテスト（`MacHarnessProtocolTests` の Guard 3 件）と、Main.cpp の守りの位置を層 0 で確かめた。起動はしない（設計 3 章の但し書き） | - |
| R-8 | VM の中の命令の上限 | 手伝い役の組み立て 900 秒、守りの試し 300 秒（`limited`、perl の alarm）。1 回の run は 3 分ほど | 同じ |

**段 2 はこれで終わり**。手伝い役・ホストのスクリプト・Player の手順の口は段 3 の各機能の確かめに使える。IL2CPP は段 3-S の後に流す。
