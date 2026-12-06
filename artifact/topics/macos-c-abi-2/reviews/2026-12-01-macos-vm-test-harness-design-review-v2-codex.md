# VM のテストの仕組みの設計書 v2 のレビュー（Codex、2 回目・差分）

- 記録日: 2026-12-01
- 対象: [../designs/2026-12-01-macos-vm-test-harness-design-v2.md](../designs/2026-12-01-macos-vm-test-harness-design-v2.md)（v1 との差分）
- レビュアー: Codex（`codex:codex-rescue`）
- 件数: **前回の 8 件は、直った 5（C-2、C-4〜C-7）、一部 3（C-1、C-3、C-8）。新しい指摘は A1 0、A2 0、B 4、C 0**

## 前回の指摘

| ID | 判定 | 根拠 |
|---|---|---|
| C-1 | 一部 | Player と手伝い役の入口の守りは足された（v2:105-107）。通知の install が守りより先に動く（下の C2-1） |
| C-2 | 直った | 同じ run のまま、重複の判定を（世代、番号）にし、V-4 で世代をまたいで違う命令を確かめる（v2:55-57・116） |
| C-3 | 一部 | pid と道の照らしと、コールドスタートの間の `front` の禁止は足された（v2:69-70）。今回置いたコピーの期待の値との比較が無い（C2-2） |
| C-4 | 直った | `open -n --args` で渡し、起動した Player が container に書く（v2:67-68） |
| C-5 | 直った | 許可の後の run はリセットせず、初めに authorized を確かめる。Deny の後のリセットも確かめる（v2:99-101・117） |
| C-6 | 直った | run ごとのファイル、run の一致、`done`、起動の前の削除、古い成功を残す故障の注入（v2:76-79・121） |
| C-7 | 直った | `test_drive` がちょうど 1 件成功、終了コード 0、`BYE` の完了。手伝い役をわざと失敗させる確かめ（v2:80-82・121） |
| C-8 | 一部 | V-7 に切断・再送・操作 1 回が入った。両方の OS で流すことが書かれていない（C2-4） |

## 新しい指摘

| ID | 区分 | 場所 | 指摘 | 根拠 | 直し方 |
|---|---|---|---|---|---|
| C2-1 | B | HM-8（v2:105-107）、V-8（v2:120-123） | ホストで起動したときに断っても、その前の install が通知の delegate を入れ替える。純粋な判定の関数のテストでは、この順を捕まえない | `probe-s1/Editor/MacMainCppPatch.cs:42-49`（`PlayerMain` の前に install）、native-toolkit `NotificationDelegateInstaller.swift:122-136`（install が observer を入れ、delegate を替える）、`device-testing.md:83-86`（区分 2）、`UITestAppMain.swift:26-36`（手本は install の前で守る） | テスト用の書き出しのネイティブの入口で、install より前に断る。断ったときに install・Manager・UI の操作が呼ばれないことを、入口のテストで確かめる。通知の表示まで起きる証拠は無いので A1 にしない |
| C2-2 | B | HM-3（v2:69）、V-2・V-4（v2:114-116） | 同じ build の別の道のコピーだけが起動すると、その HELLO の pid と道はそのプロセスの `NSRunningApplication` と合う。自己申告どうしの比較では今回置いたコピーを証せない（照らしの条件からの推論。取り違えを再現したものではない） | native-toolkit `scripts/test_mac.sh:531`、`CApiApp.swift:221-249`（実行役が今回のアプリから期待の印を作り、実の道と照らし、コールドスタートの後も照らし直す）、`LaunchCopy.swift:9-12`（道の印と build の同一性は別物） | ホストが今回置いた `.app` の実の道と build の印を手伝い役に渡し、HELLO・実のプロセス・期待の値の 3 つを照らす。V-4 に、同じ bundle id と build で別の道のコピーを断る確かめを足す |
| C2-3 | B | HM-6（v2:94） | 仮説（未実測）: こちらが VM を起こした後に native-toolkit の実行役が同じ VM で始めると、互いに邪魔をしうる。「自分が起こした VM か」を照らし直すだけでは、その間の別の run の参加を捕まえない | native-toolkit `test_mac.sh:752-753`（動いている VM に `tart ip` でつなぐ）、`test_mac.sh:297`（全部の `xcodebuild` を止める）、`test_mac.sh:495-502`（自分のアプリ以外の通知の記録を消す） | 両方の実行役が共有する排他を、VM を使う間ずっと持つ。相乗りの始まりを断る確かめと、別の run が使っている間は止めない故障の注入を足す |
| C2-4 | B | V-7、5 章（v2:117-121・133） | v1 の V-5 は V-1〜V-4 を両方の OS で求めたが、v2 では許可の確かめだけになった。スパイクは 15 だけで、26 の「最小の手順」にコールドスタートや V-7 の切断の注入が入る保証が無い | `device-testing.md:87`（15 と 26 のそれぞれで）、iOS の対応の確かめ（`Tools~/IosUiTests/NtkUiTests/DriverUITests.swift:109-120`、`Tests/PlayMode/IosShareSamplePlayerTests.cs:55-61`） | V-1〜V-4 と V-7 を 15 と 26 の必須の組み合わせに戻す。V-7 で同じ世代・番号の再送、つなぎ直し、実の操作 1 回を記録する |
