# 段 2 の実装レビュー v1 への対応

- 記録日: 2026-12-02
- 対象: `a10642a`（VM のテストの仕組みの実装）。VM ではまだ流していない
- レビュー: [サブエージェント](2026-12-02-macos-vm-harness-implementation-review-v1-subagent.md)（A1 1、B 11、C 5）、[Codex](2026-12-02-macos-vm-harness-implementation-review-v1-codex.md)（A1 3、B 4）
- 確かめ: 直した後、EditMode（`NativeToolkit.MacHarness.Tests`）34 件成功、`verify_unity_mac.sh --where vm --build-only` 成功（層 0 で `user-selected.read-write` と守りの順を確かめた。`ProjectSettings` と build profile は変わらず、`Plugins/macOS` は戻った）、手伝い役は Xcode 26.6 で build-for-testing 成功。VM の中で動く部分の引用符は、VM に送る文を描き出して、偽の `lsregister` の出力で確かめた

## 直したもの

| 指摘 | 直したこと |
|---|---|
| サブエージェント R-1（A1） | テスト用の entitlement に `com.apple.security.files.user-selected.read-write` を足した（開く・保存のパネル）。層 0 でも確かめる |
| Codex C-1（A1） | run の上限に達したら、後で結果が揃っても失敗にする（`HOST_PROBLEM` をゲートに足す） |
| Codex C-3（A1）、サブエージェント R-3 | `notification-allow`（どちらの状態でも pass）をやめ、`permission-before-allow`（始めが notDetermined でなければ何も求めずに失敗、Allow の後に authorized）と `permission-after`（始めが authorized）にした。状態は `GetAuthorizationStatus` で読む。手順に `permission-before-*` があれば、ホストが許可をリセットする（`--reset-permission` は無くした）。`cold-arm` も authorized を状態で確かめる |
| Codex C-4 | `ok armed` を書いた後で切れても、前の世代のプロセスが生きている間はつなぎ直し、覚えた答えを返す。バナーを押すのは、そのプロセスが無くなってから（上限 60 秒） |
| Codex C-5、サブエージェント R-6 | VM を止めるのは、この run の `tart run` のプロセスが生きていて、`tart run` がそれ 1 つのときだけ（`our_vm`）。止める前の `sync` は同一性の確かめを通す |
| Codex C-6、サブエージェント R-2 | `Plugins/macOS` に手元の変更があれば始めない。書き出しが始まった後は、どの終わり方でも戻す（`on_exit` の `restore_plugins`）。Player Settings が戻ったかは `ProjectSettings` と `Assets/Settings/Build Profiles` の両方で見る |
| Codex C-7、サブエージェント R-4 | macOS 26 の許可のリセットの読み直しを、native-toolkit の `vm_nc_group has` と同じ 3 つ（ある／読めて無い／読めない）に分け、「読めて無い」だけを成功にする |
| サブエージェント R-5 | run の外のコピーを、名前でなく bundle id で探す（`lsregister -dump` の記録ごとに `identifier:` と `path:` を読む） |
| サブエージェント R-7 | Player が 60 秒続けて動いていなければ（結果を書かずに終わった）、上限まで待たずに失敗にする |
| サブエージェント R-11 | 層 0 で、守りが install の塊（あれば）と `PlayerMain` より前にあることを確かめる |
| サブエージェント R-12 | Unity の書き出しのログは秘密のフォルダーに置き、出力には印の行だけを、ホームを `~` にして残す |
| サブエージェント R-13 | 使い方の 1 行目に `--build-only` を書いた |
| サブエージェント R-15 | 断った HELLO の後、1 秒待ってからつなぎ直す |
| サブエージェント R-16（一部） | `codesign --verify` の失敗の文（`.app` の道を含む）を出さない |
| サブエージェント R-17 | 他のアプリの通知の記録が 0 件になったかを確かめる。後片付けで、この run のフォルダーから起きた xcodebuild と実行役を止め、実行役とホストのアプリの登録も外す |

## 直さなかったもの

| 指摘 | 理由と扱い |
|---|---|
| Codex C-2（A1: 許可の前と後を同じ道のコピーで流せない） | 正しい。ただし今回の既定の回は「許可の前」の 1 回だけで、「許可の後」の run は V-5 で作る。V-5 で、1 回の呼び出しの中で同じ `.app`（同じ道）のまま 2 つの run を流す形にする（README の次にすることに書いた） |
| サブエージェント R-8（VM の中の命令に上限が無い） | VM の中の長い命令（手伝い役の組み立て、写し）は 1〜2 分。最初の VM の回で時間を測ってから、上限を付ける（V-6 の材料と一緒に） |
| サブエージェント R-9（`ready` の行がその場で log に出るか、`nohup` の手伝い役が ssh の後も残るか） | 最初の VM の回で確かめる。出なければ、ホストは 180 秒で「ready が無い」で止まる（失敗に倒れる） |
| サブエージェント R-10（1.x の Share をマウスのイベントの外で呼ぶ） | 1.x の振る舞いの記録（段 3-R）にも関わる。最初の VM の回で、ピッカーが出るかを見る。出なければ手順の形を変える |
| サブエージェント R-14 | 害が無い（答えの待ちが 30 秒で足りる命令）。`previousPid` は C-4 の直しで使うようになった |
| サブエージェント R-16（`PRIVATE` を `trap` の前に作る） | `trap` までの間に失敗する道は、引数の誤りだけ。残るのは空のフォルダー |
