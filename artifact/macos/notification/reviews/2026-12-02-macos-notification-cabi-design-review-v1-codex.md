# macOS Notification C ABI 設計レビュー v1（Codex）

- 日付: 2026-12-02
- 対象: [2026-12-02-macos-notification-cabi-design-v1.md](../designs/2026-12-02-macos-notification-cabi-design-v1.md)
- 範囲: 読み取り専用の設計レビュー。設計・コードは変更していない。
- 分類: 依頼の定義を使用。A1 は契約・互換性を壊す判断、A2 は同種の問題の珍しい経路、B は重要な不足・未決定、C は表記。
- 方法: ヘッダー、2.0.0 の Swift、指定コミットの 1.x Swift/C#、VM 記録第8章、iOS Notification v5・macOS Clipboard v5を照合。初回の照合後に例外、スレッド間の競合、所有権、権限状態を再確認した。実機の再測定は行っていない。

## 出典の表記

以下の略号の後ろの数字は、そのファイルの行番号。履歴のファイルはチェックアウトせず `git show` の出力に行番号を付けて確認した。

| 略号 | ファイル・版 |
|---|---|
| D | 本レビュー対象の設計書 |
| H | `Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS/mac-native-toolkit-capi-2.0.0.xcframework/macos-arm64_x86_64/MacLibraryCApi.framework/Versions/A/Headers/NativeToolkitC/Notification.h` |
| N-Builder / N-Mapping / N-Receiver / N-Handles | `/Users/jonghyunkim/Desktop/native-toolkit` の `a9e44211d29bd79e5450a53ee40c311903d3c425` 作業ツリー、`mac/MacLibraryCApi/MacLibraryCApi/Notification/NotificationContentBuilder.swift` / `NotificationMapping.swift` / `NotificationReceiver.swift` / `NotificationHandles.swift` |
| O-Parser | 同リポジトリ `8f06a8a1:mac/UnityMacPlugin/UnityMacPlugin/Notification/UnityMacNotificationJsonParser.swift` |
| O-Bridge | 同リポジトリ `8f06a8a1:mac/UnityMacPlugin/UnityMacPlugin/Notification/UnityMacNotificationManager.swift` |
| O-Manager | 同リポジトリ `8f06a8a1:mac/MacLibrary/MacLibrary/Notification/MacNotificationManager.swift` |
| O-Dispatch / O-Schedule / O-Repository | 同リポジトリ `8f06a8a1:mac/MacLibrary/MacLibrary/Notification/Application/UseCase/NotificationDispatchUseCases.swift` / `Application/UseCase/NotificationScheduleUseCases.swift` / `Data/Repository/NotificationRepositoryImpl.swift` |
| O-CS | このリポジトリ `033a4fd:Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Notification/MacNotificationManager.cs` |
| VM | [macOS Notification VM テスト計画 v3](../designs/2026-12-02-macos-notification-vm-test-plan-v3.md) |
| I | [iOS Notification 設計 v5](../../../ios/notification/designs/2026-11-15-ios-notification-cabi-design-v5.md) |
| Cb | [macOS Clipboard 設計 v5](../../clipboard/designs/2026-12-02-macos-clipboard-cabi-design-v5.md) |

## 強み

- update が引数の identifier を使わない挙動、拒否時の RequestPermission の1003、空の RemoveCategory の1103、CancelAllNotifications の対象を、VM の記録に合わせて決めている（D:39–46、VM:117–142）。
- 呼び出しごとの番号を呼ぶ前に登録すること、Manager の破棄で呼び出しを消さないこと、interaction の受け手をプロセス中維持すること、ハンドルを finally で解放することを明示している（D:35、47、50）。
- 許可なしの追加失敗、起動応答、category の併合などの主要な変更は、既知の差分として明示している（D:58、69、72）。

## 改善点

### C-1 — A1: userInfo JSON の直通で公開の辞書値が変わる

- **節・行:** D-14、変更しない結果型（D:47、84）。
- **問題:** 「userInfo の JSON はそのまま」「読みは1.xのまま」の組合せでは、JSON の表現差が公開 `UserInfo` の値の差になる。1.x は通常の `JSONSerialization`、2.0.0 は `.withoutEscapingSlashes` を使う。既存の結果型はエスケープを解かず、引用符の間の部分文字列を返す。
- **具体例:** `userInfo={"k":"a/b"}` の通知を押す。1.x の `UserInfo["k"]` は文字として `a\/b`、この設計では `a/b`。文字列値だけの通常入力で起きる。MN-34 の `k=v` では差が出ない。
- **根拠:** O-Manager:355–367、N-Mapping:281–296、[MacNotificationActionResult.cs:61–72](/Users/jonghyunkim/Desktop/unity-native-plugin/Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Notification/MacNotificationActionResult.cs:61)、[MacNotificationTextInputActionResult.cs:65–76](/Users/jonghyunkim/Desktop/unity-native-plugin/Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Notification/MacNotificationTextInputActionResult.cs:65)。I:88 は同じ差を既知の差分として記録している。VM:144 は `k=v` のみ。
- **修正:** 結果型へ渡す前に1.xのエスケープへ戻して互換性を保つか、辞書値が変わることを既知の差分として決定する。action・text input の両方で、キーと値に `/` を含むケースを追加する。

### C-2 — A1: 後のフレームへ送る失敗を、ネイティブの結果が追い越す

- **節・行:** D-3、試し（D:36、85）。
- **問題:** 呼び出し中の失敗は `MacNextFrameQueue`、ネイティブの結果は dispatcher へ直接送ると決めているが、前者に待ちがある間の合流規則がない。1.x で先に dispatcher に入った失敗が、新経路では後から来た結果より遅くなる。
- **具体例:** フレームFで、A=`ShowNotification` の不正JSON、続けてB=`HasPermission`。Aは後のフレーム待ち、Bのネイティブ完了が次のポンプより先に dispatcher へ入ると、B→Aで届く。1.x のAはブリッジ内で直ちに dispatcher へ積まれるため、この条件ではA→Bだった。結果を受けてUI状態を更新する利用者の順序が変わる。
- **根拠:** O-Bridge:102–111、O-CS:448–460、642–651。[UnityMainThreadDispatcher.cs:43–62](/Users/jonghyunkim/Desktop/unity-native-plugin/Packages/com.jonghyunkim.nativetoolkit/Runtime/Common/UnityMainThreadDispatcher.cs:43) は入った順に実行する。I:58 はこの追い越しを防ぐため、待ちがある間のネイティブ結果を同じ列の後ろへ入れると明記している。
- **修正:** 待ちがある間は、ネイティブ結果・イベントも同じ列へ入れ、配送中に追加されたものも順に扱うと決める。上記の「同期失敗→ネイティブ成功」の組合せを偽の表で再現する。全非同期操作の呼び出し順完了を要求する指摘ではない。

### C-3 — A2: 複合した不正入力で、1101と1102の優先順位が逆転する

- **節・行:** F-8、D-5(b)、D-7、D-9（D:24、38、40、42）。
- **問題:** content の長さ・id文字の検査をネイティブ完了に残し、trigger の検査だけをC#で先に行うため、1.xの「content→trigger」の順を失う。単独のエラーの番号をそろえても互換性は保てない。
- **具体例:** 許可済みで、題129文字かつ秒数0の Show/Schedule を呼ぶ。1.x は content を先に断り1101。この設計ではC#のtrigger検査が1102を返し、contentの検査まで到達しない。
- **根拠:** O-Dispatch:21–39、56–66、O-Schedule:21–46、63–73。N-Receiver:291–295、319–323、H:267–270。VM:124–125、137 は各エラーを別々に測った記録で、複合入力ではない。
- **修正:** 1.xで先に行ったcontent検査をtriggerの事前検査より前に置くか、優先順位の変更を既知の差分として決める。不正contentと不正triggerを組み合わせたテストを追加する。

### C-4 — A2: userInfo の空キーを2.0.0が拒む経路が抜けている

- **節・行:** F-8、D-4、D-5（D:24、37–38）。
- **問題:** 入口の検査として予約キーだけを挙げているが、ネイティブのビルダーは空キーも拒む。D-5には、1.xで辞書として読めるこの入力を、失敗・削除・別表現のどれにするかがない。
- **具体例:** 有効なcontentに `userInfo={"":"v","k":"v"}` を付ける。1.x のパーサーは辞書として保持し、repositoryへ渡す。2.0.0では空キーの `content_add_user_info` が `INVALID_PARAMETER`。返り値を無視すれば一部データが欠落し、エラーにすれば従来の通過経路が失敗へ変わる。
- **根拠:** O-Parser:50–62、O-Repository:178–189、N-Builder:141–148。なお、空キーを含む通知のOSでの最終的な配信結果は今回測っておらず、1.xの成功完了までを断定する指摘ではない。
- **修正:** 空キーを1101で失敗にする等の方針を明示し、既知の入力差分として記録する。偽のsetterで拒否を返し、操作を実行しないこと、完了1回、ビルダー解放1回を確かめる。

### C-5 — A2: 旧通知と既存delegateの共存時は、イベントがC#へ届くとは限らない

- **節・行:** D-14、振る舞いの対応（D:47、56、72）。
- **問題:** 1.xで作った通知には通常2.0.0の識別用キーがない。2.0.0のrouterは、その応答を処理できる前のdelegateがあればそちらへ転送し、C ABIのinteractionへは渡さない。新しく作った通知だけのVM確認では見えない差が、設計の既知の差分にない。
- **具体例:** 1.xでuserInfoなしの通知を予約し、アプリを更新する。応答をC#へ中継しないホストdelegateが2.0.0のinstall前から存在する場合、その旧通知のactionはホストへ渡り、D-14の受け手へ来ない。前のdelegateがない場合まで失われる、と主張するものではない。
- **根拠:** O-Repository:178–189、O-Manager:347–367。[NotificationMarker.swift:14–18、29–40](/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibrary/MacLibrary/Notification/Domain/Model/NotificationMarker.swift:14)、[NotificationDelegateRouter.swift:227–258](/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibrary/MacLibrary/Notification/Presentation/Delegate/NotificationDelegateRouter.swift:227)。I:102 はこの条件を既知の差分として扱っている。H:203–207も前のdelegateへの転送を規定する。
- **修正:** 「印のない旧通知＋前のdelegateあり」の扱いを既知の差分として明示するか、移行対応を別途決める。印の有無と前のdelegateの有無を組み合わせて検証する。

### C-6 — B: 主スレッド外の完了時点と、待ち行列のスレッド契約が不足

- **節・行:** F-7、D-2、D-3、D-15（D:23、35–36、48）。
- **問題:** F-7の「呼び出しの中では来ない」は主スレッドから呼んだ場合だけ。ヘッダーは主スレッド外では戻る前に完了し得ると明記する。番号の事前登録は正しいが、表の排他、後で出す列へのスレッド外からの投入、フレーム番号を読む場所、Initializeを別スレッドから呼んだときの公開動作が未記載。
- **具体例:** workerからSetBadgeCountを呼んでいる間に主スレッドで完了する。またはworkerでJSON検査が失敗しD-3へ入る。新ポンプの生成や `Time.frameCount` の取得までworkerで行う実装だとUnity APIのスレッド条件を満たせない。
- **根拠:** H:27–38、203–208。参照先の [MacShareCalls.cs:14–17、49–68](/Users/jonghyunkim/Desktop/unity-native-plugin/Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Share/MacShareCalls.cs:14) は表をlockで保護する。I:57–58、68は表・列のlock、主スレッドでのフレーム付与、Initializeの別スレッド時のログまで決めている。
- **修正:** F-7に条件を付け、上記のスレッド契約を明示する。戻る前の完了、worker上の入口拒否、複数workerの同時呼び出し、別スレッドInitializeを偽の表で確認する。未実装の競合を発生済みと断定する指摘ではない。

### C-7 — B: ビルダー途中失敗と受理後例外で、所有権と完了の責任が未決定

- **節・行:** D-2、D-17、試し（D:35、50、85）。
- **問題:** D-17は「呼んだ後にfree」、D-2は「例外のときに表から取り出す」までで、create/setter失敗時の中断、操作の受理前後の区別、`release` の指定を決めていない。さらに「読みが投げたら1999」は完了のないinteractionにも適用するのか不明。
- **具体例:** create成功後のsetterが失敗・例外になり、操作まで進まず抜ける経路。またはasyncが受理された後、差し替え表のfreeが例外を投げる経路。後者で表を消して1999を返すと、後で必ず来る本来の完了との責任が重なる。interactionの読み失敗には返す操作結果自体がない。
- **根拠:** H:32–38、125–136、192–201、267–286。N-Builder:63–88、91–105はcreateの失敗と「失敗setterは状態を変えない」を実装する。I:57は `release=NULL`、60のD-5(c)はsetter失敗時に操作を呼ばずビルダーを解放する方針を明記している。
- **修正:** createから操作までをfinallyで保護し、どのsetterも非NONEなら中断することを決める。番号方式なら `release=NULL` を明記し、呼び出し表の完了・拒否・例外処理を一度だけ取得する方式へ統一する。受理後は本来の完了を待つ責任を残し、interactionの読み失敗は解放してログ・破棄等の専用方針にする。各setter失敗、途中例外、受理後cleanup例外、Manager不在時のイベント解放を検証する。

### C-8 — B: 再利用するJSONリーダーと、1.x互換の読取り境界が一致していない

- **節・行:** D-4、変更ファイルと試し（D:37、79、85）。
- **問題:** Swiftの読み方を写す方針だけでは、再利用先の受理範囲の差が残る。現行Macリーダーは深さ64、先頭BOM非対応で、数は字句として保持するだけ。Notificationだけでどう補うか、Clipboard側も変更するかが決まっていない。
- **具体例:** BOM付きの有効なtrigger JSON、未使用キーに深い配列を含むcontent、未使用キーに `1e400` を含むcontent。最初の例は現行リーダーではJSON失敗になる。数の例では、使うフィールドだけの型変換では文書全体の受理判断を再現できない。
- **根拠:** [MacClipboardJsonReader.cs:475–522、719–779、798–809](/Users/jonghyunkim/Desktop/unity-native-plugin/Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Clipboard/MacClipboardJsonReader.cs:475)、O-Parser:40–42、84–86、128–130。I:16、59はBOM、512段、有限でない数、大きな整数の扱いを別途決めている。Foundation側の境界の検証記録は [iOS実装レビューv1:165–169、212、218](../../../ios/notification/reviews/2026-11-15-ios-notification-cabi-implementation-review-v1.md) にある。macOSでの全境界の再実測はしていない。
- **修正:** Notificationのアダプターで補う範囲と、意図して残す差を決め、変更ファイルにも反映する。BOM、64段超、未使用キーの読めない数、2^53付近を追加し、変更先がClipboardならその既存テストも確認する。

### C-9 — B: 権限・設定の検証をVM全項目へ委ねても埋まらない

- **節・行:** D-8、D-12、D-15、試し、V-2（D:41、45、48、85、93）。
- **問題:** エラー写像の単体テストと、許可・拒否のVM実行だけでは、ネイティブを呼ぶ回数・副作用・エラー値を無視しないことを確かめられない。OpenSettingsは参照先VM表から明示的に外されており、今回も代わりの検証が決まっていない。
- **具体例:** 既存予約がある状態でpermissionがdeniedになりupdateが失敗する、状態取得がerrorかつstatus=0を返す、HasPermissionがerrorかつvalue=1を返す、OpenSettingsが入口拒否または非同期失敗になる場合。単にD-7の数値変換が通っても、既存予約保持・false・失敗結果1回は保証されない。
- **根拠:** H:187–193、211–225。N-Receiver:195–215はpermissionなしでupdateを実行しない。VM:39は既存予約保持を写し方の単体テストへ委ね、VM:98はOpenSettingsの代替検証をこの設計へ委ねている。VM:160にも未決状態のshow等の引継ぎがある。
- **修正:** 偽の表を使い、notDetermined/denied/authorized/provisional/未知状態、失敗statusの無視、失敗boolのfalse化、拒否updateの予約保持、OpenSettingsの成功・入口拒否・非同期失敗の完了回数を割り当てる。実際の設定画面の開閉を自動化するかは別に決め、手動に残すなら前提と理由を書く。

### C-10 — B: 負のcontent badgeを省略することを「同じ」と断定する根拠がない

- **節・行:** D-5(a)、振る舞いの対応（D:38、56）。
- **問題:** 1.xは負数をNSNumberとしてOSへ設定し、2.0.0の-1はbadgeを設定しない。VMが記録したのはshowの成功で、表示後のbadgeの値ではない。成功結果が同じことと副作用が同じことを区別する必要がある。
- **具体例:** 既にbadge=3の状態でbadge=-1または-2のcontentを表示する。新設計では省略されるためbadgeを変更しない。旧OS処理も同じだったかは記録から分からない。
- **根拠:** O-Repository:178–184、N-Builder:152–159、H:282–284。VM:85は「表示後のバッジの値は記録しない」、VM:148は成功完了だけを記録している。
- **修正:** 「完了結果は同じ、副作用の同等性は未確認」とし、省略を採用する判断を既知の差分候補として残すか、badge=3を先に設定した比較を実測する。C#の正規化テストだけで旧OS動作まで証明した扱いにしない。**旧版で別のbadgeになるという点は仮説であり、本レビューでは断定しない。**

## 不足項目・総合評価

不足している検証は各指摘の修正欄に記載した。特に、JSON失敗とネイティブ完了を混在させた配送順、setter途中失敗、戻る前の完了、権限取得失敗、OpenSettingsの代替検証を実装前に確定したい。

設計の大筋はVM記録をよく反映している。C-1・C-2は通常の文字列や連続呼び出しでも公開結果が変わるため、互換性を保つか、変更として明示する判断が必要。A2も入力・共存条件を限定したうえで方針を確定する。今回は依頼どおりレビュー結果のみを保存し、改善版は生成していない。

機械照合は `PYTHONDONTWRITEBYTECODE=1 python3 -B scripts/check_design_consistency.py <対象設計書>` で失敗0件。対象のない検査はSKIPであり、上記の動作・契約の確認に代わるものではない。

## 件数

| 区分 | 件数 | ID |
|---|---:|---|
| A1 | 2 | C-1、C-2 |
| A2 | 3 | C-3、C-4、C-5 |
| B | 5 | C-6、C-7、C-8、C-9、C-10 |
| C | 0 | なし |
| 合計 | 10 | |
