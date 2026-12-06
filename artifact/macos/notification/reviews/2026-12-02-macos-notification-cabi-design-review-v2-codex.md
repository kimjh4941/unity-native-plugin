# macOS Notification C ABI 設計 v2 差分レビュー（Codex）

- 日付: 2026-12-02
- 対象: [設計 v2](../designs/2026-12-02-macos-notification-cabi-design-v2.md)。[v1](../designs/2026-12-02-macos-notification-cabi-design-v1.md) との差分を確認した。
- 範囲: v1 の [Codex レビュー](2026-12-02-macos-notification-cabi-design-review-v1-codex.md) と [サブエージェントレビュー](2026-12-02-macos-notification-cabi-design-review-v1-subagent.md) の各 A1/A2 の解消判定、および変更箇所が導入する問題。変更していない部分の再レビューと、v1 の B/C の再列挙は行っていない。
- 分類: 依頼の定義を使用。A1 は C ABI 契約または 1.x 互換性を壊す未解消・新規欠陥、A2 は同種の問題の珍しい経路、B は重要な不足、C は表記。既知の差分として方針を決めたものは、互換性が回復したとは扱わず、「差分の明示による解消」と区別した。
- 方法: 読み取り専用のソース照合。補助レビュアー1名が D-9/D-10 を独立に照合した。Unity、VM、通知操作による再実測は行っていない。書き込みは本ファイルのみ。

## 出典

以下の行番号は、履歴ファイルについては `git show` の出力に付けた番号、それ以外は確認した作業ツリーの番号。

| 略号 | 確認したソース |
|---|---|
| D | 対象設計 v2 |
| H | `Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS/mac-native-toolkit-capi-2.0.0.xcframework/macos-arm64_x86_64/MacLibraryCApi.framework/Versions/A/Headers/NativeToolkitC/Notification.h` |
| N | `/Users/jonghyunkim/Desktop/native-toolkit` の現在の作業ツリー。HEAD は `d40ed354083738019753f857c24fa0930e0b62d6`。以下の `mac/MacLibraryCApi/MacLibraryCApi/Notification/` と `mac/MacLibrary/MacLibrary/Notification/` を確認した。今回照合した両ディレクトリは、v1 レビューが参照した `a9e44211` から HEAD への差分なし |
| O | 同リポジトリの `8f06a8a1`。`mac/UnityMacPlugin/UnityMacPlugin/Notification/` と `mac/MacLibrary/MacLibrary/Notification/` |
| CS | このリポジトリの `033a4fd:Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Notification/MacNotificationManager.cs`。イベント生成先を追うため、同コミットの `MacNotificationActionResult.cs`・`MacNotificationTextInputActionResult.cs` も確認した |
| VM | [VM テスト計画 v3 第8章](../designs/2026-12-02-macos-notification-vm-test-plan-v3.md#8-1x-の記録)、112–150行 |

## 強み・v1 A1/A2 の解消判定

v1 の A1/A2 は重複を含めて9件（Codex 5件、サブエージェント4件）。全 ID を以下に対応付けた。既存指摘の具体例に対する方針はすべて記載された。文字数互換の証明と NUL 正規化の適用順には、後述する B が残る。

| v1 ID・区分 | v2 の判定 | 確認した変更とソース |
|---|---|---|
| C-1・A1 | 解消 | D-14（57行）は結果型に渡す前に `/` を `\/` へ戻す。O `MacNotificationManager.swift:355–367` の通常の `JSONSerialization` と、N `NotificationMapping.swift:281–296` の `.withoutEscapingSlashes` の差を補う。CS `MacNotificationManager.cs:660–700` の生成先、同コミットの action 結果型61–72行・text input 結果型65–76行で、エスケープを解かず部分文字列を返すことを確認。キー・値を含む両イベントの試しも D:102–103 に追加された。VM MN-34 は `k=v` の記録であり、スラッシュの実測根拠にはしていない |
| R-1・A1 | 解消 | C-1 と同じ修正。オブジェクトのキーと文字列値に現れる `/` を置換する方針であり、N `NotificationMapping.swift:283–289` は `[String: String]` を JSON オブジェクトにする。JSON 構造にある別用途の `/` を変える問題は確認できなかった |
| C-2・A1 | 解消 | D-3（46行）に、待ちがある間は後着のネイティブ完了・イベントも同じ列の後ろへ入れる規則を追加。O `UnityMacNotificationManager.swift:102–111` と CS:448–460、642–651 で、不正 JSON の失敗を呼び出し中に受け、その時点で dispatcher へ積む旧経路を確認。先に積まれた失敗が後着完了に追い越されるという元の具体例を防ぐ決定と、D:102 の対応テストがある。全操作の呼び出し順完了を保証するという判定ではない |
| C-3・A2 | 解消（検証順） | D-9（52行）が JSON 読み→content 検査→trigger 検査→C ABI の権限判定と決めた。O `UnityMacNotificationManager.swift:102–109,130–137,162–169`、`NotificationDispatchUseCases.swift:21–38,56–66,85–90`、`NotificationScheduleUseCases.swift:21–46,63–73` と整合。題129文字＋秒数0の元の例は1101が先になる。追加の文字数判定方式の検証不足は C2-1 |
| R-3・A2 | 解消（検証順） | C-3 と同じ修正。id が `a/b`＋不正 trigger、または権限拒否＋不正 id の元の例は、C# の1101が先になる。N `NotificationReceiver.swift:199–215` の権限判定に到達する前に処理する決定を確認。D:102 は複合不正入力と権限拒否時の優先順位の試しを明記 |
| C-4・A2 | 解消（差分の明示） | D-5(b)・3章（48、86行）で userInfo の空キーを1101の既知差分にした。O `UnityMacNotificationJsonParser.swift:50–62` は文字列辞書として読み、O `NotificationRepositoryImpl.swift:178–189` はそのまま userInfo に設定する。N `NotificationContentBuilder.swift:141–148` は空キーを拒否する。D-17（60行）が setter 失敗時の操作中断・ビルダー解放・表への未登録を決め、D:102–103 に試しを追加。空キーの旧 OS 上の配信成功は VM 第8章にはなく、今回も断定しない |
| R-2・A2 | 解消（差分の明示） | C-4 と同じ修正。H:280–281 は予約キーの拒否だけを記載し、空キー拒否は N の実装で確認した。D:9 は native-toolkit への申し送り方針も書くが、連絡済みとする証拠はなく、本レビューでも連絡は行っていない |
| C-5・A2 | 解消（差分の明示） | D:87 に「印のない旧通知＋扱える前の delegate」が C# に届かない差を追加。O `NotificationRepositoryImpl.swift:178–189` はライブラリの印を付けない。N `NotificationMarker.swift:14–18,24–40` と `NotificationDelegateRouter.swift:227–258` で、印がなく前の delegate があればそちらへ転送して戻ることを確認。H:203–207 の共存方針とも整合。旧通知が常に届かないという意味ではない |
| R-4・A2 | 解消（方針の修正・差分の明示） | D-10（53行）は C 文字列で渡す削除等の引数を NUL 前で切り、JSON 中の category/action id・userInfo キーの NUL 拒否は既知差分にした。CS:106–128 と O `UnityMacNotificationManagerBridge.m:117–120,154–157,182–193` の `const char*`・`stringWithUTF8String:` に沿う。JSON 内の値の保持は O `UnityMacNotificationJsonParser.swift:50–62,132–149` で確認。元の通常例 `RemoveCategory("cat\u0000x")` の切断方針は解決したが、切断によって空になる境界の適用順は C2-2。NUL 入力の VM 実測結果としては扱っていない |

変更された D-2/D-3/D-15 のスレッド規則、D-17 の所有権、D-18 の権限と検証分担も確認した。H:27–38 は主スレッド外で戻る前の完了を許し、H:125–134,285–286 はハンドルの所有権と NULL の free を規定する。v2 は呼ぶ前の登録、lock、`release=NULL`、途中失敗の中断、受理後の表の維持を追加しており、この変更から新たに契約を壊す決定は確認できなかった。D-18(4)(5) の権限拒否で操作しない点は N `NotificationReceiver.swift:195–215` と `NotificationMapping.swift:161–174` に一致する。偽の表での確認が OS 上の予約保持まで実測する、という意味には読んでいない。

## 改善点・不足項目

### C2-1 — B: 新設する文字数判定と Swift の判定の同等性が未確認

- **場所:** D-9、4章の「試し」（52、102行）。C-3/R-3 の修正で追加された部分。
- **問題:** `StringInfo` の text element で数えれば Swift `Character` に合うとするが、指定ソースには両者の境界を比較した証拠がない。検証順の修正だけでは、C# が先に1101を返す新しい判定の互換性までは確定できない。
- **シナリオ:** 結合文字、ZWJ を含む絵文字、旗などを題128文字・本文1024文字付近に置く。**仮説:** Unity の対象ランタイムと Swift の分割境界が異なるなら、旧版で通る content を C# が先に拒否する等の差が出る。今回、その不一致の発生自体は検証していないため A2 と断定しない。
- **修正:** 上記の境界文字列を使い、1.x の受理結果と対象 Unity の Mono/IL2CPP の判定を比較する項目を追加する。同じにならない範囲があれば、判定方法を補うか既知差分として決める。
- **ソースで確認したこと:** O `NotificationDispatchUseCases.swift:26–30` と `NotificationScheduleUseCases.swift:26–30` は `title.count`・`body.count` を使用。H:267–273 は長さ制限を規定するが C# の数え方は指定しない。VM 第8章 MN-19b（137行）は題129文字・本文1025文字の1101を記録するだけで、文字列内容や Unicode 境界の同等性は記録しない。D:102 に両方式の比較ケースの明示はない。

### C2-2 — B: RemoveCategory の NUL 切断と検査の適用順が未指定

- **場所:** D-5(b)、D-9、D-10（48、52–53行）。R-4 の修正で切断方針が追加された部分。
- **問題:** NUL で切断する決定と、空なら1103・64文字超なら1103という決定はあるが、どの文字列に空・長さ検査をかけるかが明示されていない。切断後の引数を検査する必要がある。
- **シナリオ:** `RemoveCategory("\u0000x")`。1.x はブリッジで空になり、use case が1103にする。**仮説:** v2 の実装が切断前だけで空を検査すると、切断後の空文字を C ABI に渡して成功してしまう。また、`"cat\u0000"` に長い suffix が続く入力を切断前の長さで拒否すると、実際に渡す `cat` まで拒否する。設計は誤った適用順を要求してはいないので、確定欠陥ではなく B とする。
- **修正:** NUL で切断→切断後の空・64文字制限の検査→C ABI 呼び出し、と明記する。先頭 NUL、および短い prefix＋NUL＋長い suffix の試しを追加する。
- **ソースで確認したこと:** CS:127–128 の文字列引数を受け、O `UnityMacNotificationManagerBridge.m:182–193` は `stringWithUTF8String:` で Swift 側へ渡す。O `NotificationCategoryUseCases.swift:49–62` は変換後の空文字を拒否する。対して H:248–251 は空文字の削除を NONE で完了すると規定する。VM 第8章 MN-32（142行）で空引数の1103は確認できるが、NUL を含む入力の実測はない。

## 検査結果・総合評価

未解消・新規の A1/A2 は確認できなかった。v1 の指摘は、互換性を保つ修正と、残る変更を既知差分にする判断で対応されている。追加された判定の境界について B 2件を残す。実装・実機での解消確認まで済んだという判定ではない。

機械照合は、ファイルを書かないことをスクリプトで確認し、`PYTHONDONTWRITEBYTECODE=1 python3 -B scripts/check_design_consistency.py <設計パス>` を実行した。v2 は `cited sections exist: missing=[('0.5', 48)]` の1件で終了コード1、v1 は終了コード0。D:48 の「0.5 秒後」を節参照として認識したもので、参照先が欠けた設計上の問題ではないため指摘件数には含めない。ほかに対象不在の SKIP があり、機械照合が全面的に通ったとは報告しない。スクリプトも設計書も変更していない。

## 件数

解消判定した旧指摘は件数に重複計上せず、今回の未解消・新規指摘だけを数える。

| 区分 | 件数 | ID |
|---|---:|---|
| A1 | 0 | なし |
| A2 | 0 | なし |
| B | 2 | C2-1、C2-2 |
| C | 0 | なし |
| 合計 | 2 | |
