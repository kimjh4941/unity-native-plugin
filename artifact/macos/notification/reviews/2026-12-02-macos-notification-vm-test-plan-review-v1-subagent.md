# macOS Notification の VM のテストの項目の表 v1 のレビュー v1（サブエージェント）

- 記録日: 2026-12-02
- 対象: [../designs/2026-12-02-macos-notification-vm-test-plan-v1.md](../designs/2026-12-02-macos-notification-vm-test-plan-v1.md)（以下「表」）
- レビュアー: サブエージェント（general-purpose）。ファイルを読み、git・grep・`strings` を使っただけ。Unity・xcodebuild・tart・ssh・アプリは動かしていない
- 区分: A1 = 表が 1.x を誤って予想するか、1.x と `2.0.0` の差分を見落とす具体的な道筋があり、一次ソースの根拠があり、予定の回では見つからない。A2 = 予定の回で見つかる具体的な問題。B = 網羅・契約の抜け。C = 書き方
- 観点: (1) 1.x の予想とコード、(2) `2.0.0` の期待とヘッダー・設計、(3) 1.x と `2.0.0` の差の抜け、(4) VM で流せるか、(5) 分かりやすさ

## 0. 根拠の略号

| 略号 | 中身 |
|---|---|
| `C#` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Notification/MacNotificationManager.cs` |
| `JB` | 同じフォルダーの `MacNotificationJsonBuilder.cs` |
| `PL` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/Notification/NotificationPayloads.cs` |
| `Br` | native-toolkit `git show 8f06a8a1:mac/UnityMacPlugin/UnityMacPlugin/Notification/UnityMacNotificationManagerBridge.m` |
| `UMNM` | 同じコミットの `…/UnityMacPlugin/Notification/UnityMacNotificationManager.swift` |
| `JP` | 同じコミットの `…/UnityMacPlugin/Notification/UnityMacNotificationJsonParser.swift` |
| `MNM` | 同じコミットの `mac/MacLibrary/MacLibrary/Notification/MacNotificationManager.swift` |
| `DUC`・`SUC`・`CUC` | 同じコミットの `…/Application/UseCase/NotificationDispatchUseCases.swift`・`NotificationScheduleUseCases.swift`・`NotificationCategoryUseCases.swift` |
| `Repo` | 同じコミットの `…/Data/Repository/NotificationRepositoryImpl.swift` |
| `DE`・`BE` | 同じコミットの `…/Domain/Error/NotificationDomainError.swift`・`BridgeError.swift` |
| `Bin` | Player に入る `Plugins/macOS/unity-mac-native-toolkit-1.3.0.xcframework/…/MacLibrary.framework/Versions/A/MacLibrary`（`strings` で検査の文言を確かめた。`8f06a8a1` と同じ文言があり、`at least 60` は無い） |
| `ML2` | native-toolkit HEAD の `mac/MacLibrary/MacLibrary/Notification/`（`2.0.0`） |
| `H` | native-toolkit `dist/1.15.0/mac/include/NativeToolkitC/Notification.h` |
| `P1`・`P2` | native-toolkit `artifact/topics/macos-c-abi/designs/2026-11-30-…-part1.md`・`2026-11-29-…-part2.md` |
| `S1` | `artifact/topics/macos-c-abi-2/results/2026-12-01-macos-c-abi-stage1-spike-result-v1.md` |
| `S2` | `artifact/topics/macos-c-abi-2/results/2026-12-02-macos-vm-harness-stage2-result-v1.md` |
| `Drv`・`SUI` | `Tools~/MacUiTests/NtkMacUiTests/DriverUITests.swift`・`SystemUI.swift` |
| `NCC` | native-toolkit `mac/MacLibraryCApiUITests/Support/CApiNotificationCenter.swift` |
| `iOS4`・`iOSR` | `artifact/ios/notification/designs/2026-11-14-ios-notification-ui-test-plan-v4.md`・`results/2026-11-15-ios-notification-1x-record-result-v1.md` |
| `MD3` | `artifact/macos/dialog/designs/2026-12-02-macos-dialog-vm-test-plan-v3.md` |

## 1. 指摘

| ID | 観点 | 区分 | 該当の ID | 内容 | 根拠 file:line | 直し方の案 |
|---|---|---|---|---|---|---|
| R-1 | (1) 1.x の予想 | A2（**流す前に必ず直す**） | MN-13 | 1.x の予想「`success=0 code=1102`（`isValid` が偽）」は誤り。`isValid` は `2.0.0` の `MacLibrary` で足したもので、出荷物には無い。1.x の schedule の検査は 1 秒未満だけを断り、繰り返しの 30 秒は通って `UNTimeIntervalNotificationTrigger` に渡る。macOS でも繰り返しの 60 秒未満は system の例外でプロセスが終わると測られている。1.x で流すと **Player が落ち、その回の残りの項目の結果がまとめて消える** | `SUC`:35-47、`Repo`:194-205、`Bin`（`timeInterval must be >= 1 second` はあり `at least 60` は無い）、`ML2/Domain/Model/NotificationTrigger.swift`:20-30・`ML2/Data/Repository/NotificationRepositoryImpl.swift`:297、`P2`:850（17.2 の MP2-21）、表 35 行 | 1.x の列を「落ちる（流さない。`P2` 17.2 の測り）」にし、MN-13 を「`2.0.0` だけ」にする（`iOS4`:37 の NP-9、`MD3` の MD-31 と同じ形）。表の頭に Dialog の 0 章と同じ「1.x で分かっている不具合と差分の一覧」を作り、K として載せる |
| R-2 | (1) 1.x の予想 | A2 | MN-19 | 題の空は `1101` でなく **`1301`**（`Failed to parse JSON: missing or empty 'title' in NotificationContent`）。パーサーが use case の検査より前に断る。ほかの 3 つ（id の `/`、題 129 文字、本文 1025 文字）は `1101` で合っている | `JP`:47-49、`BE`:40, 49、`DUC`:21-33、表 41 行 | 題の空の行を分け、`success=0 code=1301` と文言を書く |
| R-3 | (1) 1.x の予想 | A2 | MN-42 | 「1.x の検査で失敗の見込み」は誤り。1.x の内容の検査は id・題・本文だけで、badge を見ない。パーサーは `-1` を `Int` で読み、`UNMutableNotificationContent.badge` に `-1` をそのまま入れて `add` に進む。失敗するなら system の `addFailed`（`1201`） | `DUC`:21-33、`JP`:53、`Repo`:183、`JB`:33、表 61 行 | 1.x を「検査なしで `add` に進む（`success=1` の見込み。`1201` なら system が断った）」にし、既知の差分を「1.x は system に -1 を渡す／`2.0.0` は設定しない」にする。バッジの見た目は記録しない（読めない）と書く |
| R-4 | (1) 1.x の予想 | A2 | MN-16、MN-17（と MN-18） | 更新の呼び出しに trigger が書かれていない。`UpdateNotification` の `triggerJson` の既定は null で、ブリッジが `{}` にし、パーサーが `immediate` にするので、更新した通知は**すぐ配信され、予約の一覧から消える**（iOS の 1.x でも段 2b で測られた）。`2.0.0` も `NULL` は `IMMEDIATE`。書いたままだと MN-16 の「題が `B` の 1 件」、MN-17 の 1.x・`2.0.0` の件数、MN-18 の `mn16` の取り消しが崩れる | `C#`:300-306、`Br`:87、`JP`:88-91、`DUC`:79-91、`H`:222-225、`iOSR`:52、表 38〜40 行 | 予約と更新の両方に長い trigger（例: 3600 秒）を明示する。trigger の null の更新は別の行にし、1.x・`2.0.0` とも「すぐ配信、予約から消える」で照らす |
| R-5 | (1) 1.x の予想 | A2 | MN-2 | 1.x の拒否は「記録する」でなくコードで決まる: `granted` が偽なら `permissionDenied` で、`success=0 code=1002 message=Notification permission denied.`。`2.0.0` の `NONE`・`granted` 0 との差は「候補」でなく既知の差分 | `Repo`:40-42、`DE`:46, 66-67、`UMNM`:43-51、`C#`:404-408、`H`:187-188、表 24 行 | 1.x の列に `success=0 code=1002` と文言を書き、`2.0.0` の列を「既知の差分」にする |
| R-6 | (1)(3) | A2 | MN-32 | 1.x も「記録する」でなく決まる: `RemoveCategory("")` は `success=0 code=1103`（`Invalid notification category: identifier must not be empty`）、65 文字は長さの検査が無く `success=1`。どちらも `2.0.0`（`""` は `NONE`、65 文字は入口で `INVALID_PARAMETER`）と違うのに、既知の差分と書いていない | `CUC`:49-63（54-58）、`DE`:50, 74-75、`H`:248-251、`P2` 17.6、表 51 行 | 1.x の 2 つの値を書き、両方を既知の差分にする |
| R-7 | (1) 1.x の予想 | A2 | MN-4 | 1.x の拒否の後の `add` は native-toolkit の TM-1 で測られている: 26.6.2 で、未決・拒否のどちらでも即時・予約・更新の `add` が黙って成功し、予約は発火して配信済みに載った。1.x は事前の確かめを持たないので `success=1` が予想になる | `P2`:848（17.2 の G2-1）、`DUC`:50-67、`Repo`:64-86、表 26 行 | 1.x を「`success=1`（26 は TM-1 の測り。15 は記録）」にし、続けて `GetDeliveredNotifications` で載るかを記録する（`2.0.0` は何も足さない） |
| R-8 | (1) 1.x の予想 | A2 | MN-14 | 「trigger の JSON なし」が null と空文字の 2 つを混ぜている。null はブリッジが `{}` にし `immediate` になって `success=0 code=1102`（`schedule requires a non-immediate trigger`）、空文字は JSON として解けず `code=1301`（`invalid JSON for NotificationTrigger`） | `Br`:107-108、`JP`:84-91、`SUC`:37-38、`C#`:291-297、表 36 行 | null と `""` の 2 行に分け、それぞれ上の値を書く。`2.0.0` は null が入口の `INVALID_PARAMETER`、`""` は C# の JSON の読みで決まる（写し方の設計） |
| R-9 | (1)(5) | A2 | MN-11、MN-18、MN-21 | 「0 件」の期待が、前の項目の残りで崩れる。MN-15 の欄の無い calendar は 1.x で予約に載り、決して発火しないので残り続ける（`2.0.0` の `MacLibrary` の文書も「system が受けて発火しない」と書く）。MN-17 の `mn17a`・`mn17b`、MN-10 の配信済みも残りうる。消す命令は fire-and-forget で、直後の一覧が古いこともある | `ML2/Domain/Model/NotificationTrigger.swift`:20-27、`SUC`:44-45、`Repo`:88-106、`C#`:325-372、`H`:230-231、表 33・40・43 行 | 判定を「件数 0」から「対象の id が無い」にするか、各 ID の始めに `CancelAll`・`RemoveAll` して 1 秒待つ。消した後の一覧は 1 秒待ってから読む |
| R-10 | (4) 流せるか | A2 | MN-3、MN-10、MN-34、MN-51、7 章 | 手伝い役の命令が足りない。(a) 今の `banner-click` は**コールドスタート専用**: 答えは `ok armed` で、前の世代のプロセスが終わるのを待ってから `.notRunning` で押す。Player が前面で動いたままだと 60 秒で `the previous generation did not end` で落ちる。1 行目の「`banner-click`。段 2 の V-4 で動いた」は前面の押し方の根拠にならない。(b) MN-3 の「通知の求めの不在」を見る命令が無い（`alert-absent` はアプリのアラートを見る）。7 章は `banner-action`・`banner-reply` しか足さない | `Drv`:84-104, 172-183, 206-240、`SUI`:298, 780-791, 826-845、`NCC`:425（`expectNoPermissionPrompt`）、表 9・25・32・53・68・81 行 | 7 章に (a) 前面の Player のバナーを押す命令（`SUI.bannerClick` は `appIs: .foreground` を既に受ける）と、(b) 求めの不在（`NCC` の `expectNoPermissionPrompt` を写す）を足す |
| R-11 | (3) 差の抜け | **A1** | MN-17 の周り（新しい行） | `UpdateNotification` の `identifier` の検査の差が表に無い。1.x は `identifier` をログに出すだけで使わない（content の id で足す）ので、`UpdateNotification("", c)` や `UpdateNotification("a/b", c)`（c の id は正しい）は `success=1` で c の id が足される。`2.0.0` は `""`・`NULL` を入口で `INVALID_PARAMETER`、文字種の違う `identifier` を完了で `INVALID_PARAMETER`。MN-17 は正しい 2 つの id しか使わないので、予定の回ではこの差は出ない | `UMNM`:123-146、`MNM`:175-186、`DUC`:79-91、`C#`:300-306、`H`:222-225、`P2` 16 章の「入力の制限が OS で違うもの」の表（`update_async` では `identifier`）・6.3 の識別子の行（295 行） | `UpdateNotification` の `identifier` が `""` と `a/b` の 2 行を足す（content の id は `mn17c`、trigger は明示）。1.x は `success=1` で `mn17c` が予約に載る、`2.0.0` は `INVALID_PARAMETER`（入口・完了の別を書く）で何も足さない |
| R-12 | (3) 差の抜け | **A1** | MN-12・13 の周り（新しい行） | trigger の検査の差が schedule だけにしか無い。1.x の show は「1 秒未満」だけ、update は**何も**検査しない（`makeUNTrigger` も検査なし）。`2.0.0` は show・update・schedule のどれでも入口で 0・負・繰り返しなしの 1 秒未満・繰り返しの 60 秒未満・NaN・無限大、calendar の範囲外（月 13 など）を断る。1.x で落ちずに流せる差がある: `UpdateNotification` を 0.5 秒で（TM-1 で 0.001 秒は落ちなかった）→ 1.x は `success=1`、`2.0.0` は入口の `INVALID_PARAMETER`。`ShowNotification` を 0.5 秒で → 1.x は完了で `1102`、`2.0.0` は入口。update の 0 秒・show／update の繰り返し 30 秒は 1.x で落ちる | `DUC`:35-40, 79-91、`Repo`:194-205、`H`:139-143, 218-229、`P2`:280-285（6.3 の trigger の表）・850（17.2）、表 34・35 行 | 「update 0.5 秒」「show 0.5 秒」の 2 行を 15・26 で足す。「update 0 秒」「show・update の繰り返し 30 秒」は R-1 の K として `2.0.0` だけで流す。calendar の範囲外（月 13）は 1.x で落ちるか未測なので、別の回の最後に 1 件だけ（`iOS4`:90 の NU-16 の形） |
| R-13 | (3) 差の抜け | **A1** | 3 章（新しい行） | category の集合の扱いの差が表に無い。1.x の `RegisterCategory`・`RemoveCategory` は**そのプロセスの中の一覧**で `setNotificationCategories` を呼ぶので、前のプロセス（や他のコード）が登録した category を全部消す（新しいプロセスで無い id の `RemoveCategory` をしただけでも消える）。`2.0.0` は「ほかの category は残る」。表の category の項目は 1 つのプロセスの中だけなので、この差は予定の回では出ない | `CUC`:13, 38-40, 60-61、`Repo`:136-140、`H`:245-251、`P2` 8.3（420 行、SW-22） | `--then` の 2 世代で: 世代 1 が `mncat`（`ACT`）を登録 → 世代 2 が `mncat2` を登録 → `mncat` の通知を出し、手伝い役が Options に `ACT` があるかを見る（無いことを見る命令は `NCC` の `expectNoOptions` を写す）。system が category をプロセスをまたいで保つかは未測なので、世代 2 で登録せずに出す対照も 1 回取る |
| R-14 | (3) 差の抜け | **A1** | MN-30 の周り（新しい行） | 文字入力でない action に placeholder を付けた登録の差が無い。C# のビルダーは `isTextInput` に関係なく空でない placeholder を JSON に書き、1.x は文字入力でない action では捨てて `success=1`。`2.0.0` の C は「文字入力でないのに placeholder」を `INVALID_PARAMETER` にする（黙って捨てない） | `JB`:102-111、`JP`:142、`Repo`:207-223、`H`:161-163、`P2` 6.3（`ntk_notification_action` の行） | `RegisterCategory`（action `ACT` に `isTextInput=false`・`textInputPlaceholder="p"`）の行を足す。1.x は `success=1`、`2.0.0` は `INVALID_PARAMETER`（C# が先に捨てるか通すかは写し方の設計） |
| R-15 | (3) 差の抜け | B | 2 章・3 章 | 1.x の公開 API は JSON の文字列なので、`2.0.0` の C# は 1.x のパーサーの約束を自分で写す必要があるが、生の JSON の項目が 1 つも無い（iOS の表は NP-6・7・8・9b・16 で持つ）。決まっている 1.x の振る舞い: `type` の無い trigger と `{}` は即時、知らない `type`・`seconds` の無い timeInterval は `1301`、ビルダーの NaN・∞ は解けない JSON で `1301`、userInfo の値が文字列でなければ**黙って userInfo ごと捨てる**、badge が整数でなければ黙って捨てる、生の category の空の action id は通り `title` の無い action は捨てる | `JP`:44-63, 88-109, 136-150、`JB`:99-100, 154-155、`H`:280（予約のキー）、`P2` 11.2（`invalidUserInfo` 1105）、`iOS4`:34-42 | 生の JSON の行を 1 つの手順にまとめて足す（各値を 1 件ずつ、`detail` に順に）。`2.0.0` の列は「写し方の設計で決める」でよいが、1.x の値は上のとおり書く |
| R-16 | (1)(3) | B | MN-1、MN-11、結果の書き方 | 「一覧の JSON は id と題の集合と件数だけ書く」では、`2.0.0` の C# が作り直すべき JSON の形が記録に残らない。1.x の形: 予約は `identifier`・`title`・`body`（本文が空なら無い。subtitle・trigger・日時は無い）、配信済みはそれに `date`（`ISO8601DateFormatter` の既定。UTC の `Z`、小数秒なし）。`2.0.0` は日時を millis で返すので、文字列の形は C# が決める | `JP`:157-192、`Repo`:246-262、`H`:288-298、`iOS4`:80（NU-7 で時刻の形を記録した） | MN-11 で 1 回だけ、キーの集合と `date` の文字列の形（値でなく形）を `detail` に残す |
| R-17 | (3) 差の抜け | B | 1 章 | 許可の周りの差の行が足りない。(a) 拒否の後の `ScheduleNotification`・`UpdateNotification`（`2.0.0` は 3 つとも `PERMISSION_DENIED`。iOS の NU-2b）、(b) 未決のままの `ShowNotification`・`ScheduleNotification`（`2.0.0` は未決も `PERMISSION_DENIED`。iOS の NP-4・5）、(c) 拒否の後にもう一度 `RequestPermission`（1.x は画面なしで `1002`、`2.0.0` は `NONE`・`granted` 0。iOS の NU-3b）、(d) 未決の `HasPermission`（`false`） | `H`:187-188, 218-229、`Repo`:30-48、`UMNM`:299-309、`P2`:848、`iOS4`:29-33, 74-76 | 拒否の回（MN-2 → MN-4 の `--then`）に (a)・(c) を、許可の前の回の始めに (b)・(d) を足す |
| R-18 | (3) 差の抜け | B | MN-1 | 段 1 で「許可を求めている間（答える前）に状態の読みが denied を返した」と分かり、「Notification の設計で扱う（1.x の振る舞いと比べる）」と申し送られているが、表に無い | `S1`:36-38 | MN-1 で、求めを出した後・`permission-answer` の前に `GetAuthorizationStatus` を 1 回読む（1.x・`2.0.0` とも記録。どちらも system の値をそのまま写す） |
| R-19 | (2)(3) | B | MN-50 | (a) `2.0.0` は起動の応答を、受け手（最初の受け手の前の応答は 32 件まで保って渡す）と `get_launch_response` の**両方**で返す（段 1 でも両方に来た）。C# が両方を使うと 2 回届きうるので、期待に「C# のイベントはちょうど 1 回」を書く。(b) 1.x の結果は `Instance` を作る時機が `didReceive`（Unity では `didFinishLaunching` の約 710 ms 後）より前か後かで決まりうる（delegate とハンドラは `Initialize` の同じ main の回で入るので、届けば C# まで来る）。起動から `Instance` を作るまでの時間を `detail` に残さないと、結果を読めない。(c) macOS の `2.0.0` は後ろの action（前面にしない action、返信）での起動も起動のきっかけにするが、表は本文のクリックだけ | `H`:254-258、`S1`:31、`C#`:200-243、`MNM`:91-94, 348-370、`P1`:90, 259, 409、表 67 行 | (a) を期待に書く。(b) を `detail` に足す。(c) は `banner-action` ができた後に、文字入力でない `ACT`（前面でない）で起こす行を足す（1.x は記録、`2.0.0` は `_is_launch` 1） |
| R-20 | (3) 抜け | B | 基本情報（19 の公開メソッド） | 19 のうち `CancelNotification`・`CancelAllNotifications` を流す行が無い。1.x では `CancelScheduled`・`CancelAllScheduled` と同じ処理の別名で、`2.0.0` は OP-29・30 に 1 つにまとまる。写し方の設計で消しうる口なので、1.x の記録が要る | `C#`:309-322、`UMNM`:188-198、`Br`:240-249、`P2` 8.3（`NotificationCancelScheduled`・`NotificationCancel` → OP-29） | MN-18・21 に、`CancelNotification("mnX")`・`CancelAllNotifications()` の後の一覧を足す |
| R-21 | (3) 抜け | B | 全体 | Dialog の表から Notification の表に渡された 2 つが無い: MD-9b の `2.0.0` の側（アラートを出したまま `GetAuthorizationStatus` を呼び、2 つのイベントの順を見る）は「Notification を移す段で流す」、R-17 の残り（ダイアログの間の他の機能の完了の待ち）は「Notification の表で決める」 | `MD3`:48, 113 | MD-9b の `2.0.0` の行を Notification の表に写す（1.x の側は Dialog の表で取る）。R-17 は足すか足さないかを 6 章に書く |
| R-22 | (4) 流せるか | B | MN-30、MN-31、MN-34、MN-10 | 手伝い役はバナーを `<app>, <題>, <subtitle>, <本文>` の全文で探し、**ちょうど 1 つ**でなければ失敗する（subtitle なしの形は VM で未確かめ）。MN-30・31・34 は題・subtitle・本文が書かれておらず、MN-30 と 31 は「同じで」なので同じ全文が 2 つ並びうる。また 1.x の `RegisterCategory` は system に書く前に成功を返すので、登録の直後に出すと Options が無いことがある（iOS は 1 秒置いた）。返信は `NCC` が placeholder を照らし、Return で送る | `SUI`:793-815, 826-845, 874-890、`CUC`:38-41、`Repo`:136-140、`NCC`:392-420、`iOS4`:85-86、表 49〜53 行 | 各 ID に固有の題（`NTK MN-30` など）、subtitle `NtkMacTest`、本文を書く。バナーの項目の前に `RemoveAllDeliveredNotifications` で片付ける。登録の後 1 秒待ってから出す。`REPLY` の placeholder を決めて書く |
| R-23 | (4) 流せるか | B | MN-15、回の組み立て | 1.x で落ちるか測っていない値（MN-15 の欄の無い calendar、R-12 の calendar の範囲外）を、他の項目と同じ回に置いている。MN-15 は iOS の 1.x で落ちず（NP-8）、`2.0.0` の `MacLibrary` の文書も「system が受ける」と書くので見込みは妥当だが、macOS の 1.x では未測 | `iOSR`:24、`ML2/Domain/Model/NotificationTrigger.swift`:20-27、`P2`:850、表 37 行 | 未測の値は回の最後に置くか、別の回にする（落ちたら Player のクラッシュの記録を持ち帰る、段 2 の形） |
| R-24 | (1)(4) | B | MN-33、MN-34 | 公開のビルダーでは作れない入力を、作り方を書かずに使っている。`categoryIdentifier` の空はビルダーが JSON から落とすので、ビルダーで作ると MN-33 は空の category を渡さず**どちらの版でも素通りで合格する**。userInfo は `NotificationContentPayload` に欄が無く、ビルダーは書かない。どちらも生の JSON でしか渡せない（iOS の NU-4 も「生の JSON で作る」と書いた） | `JB`:23-37, 119-123、`PL`:17-57、`JP`:52-54、`iOS4`:77 | MN-33・34 の content を「生の JSON」と明記し、JSON の全文を書く（MN-33 は `"categoryIdentifier":""` を含む） |
| R-25 | (5) | C | 基本情報（13 行） | 「操作ごとの静的な欄（後勝ち）の**見込み**」はコードで決まっている（各操作の `s_on*` 1 つ、呼ぶたびに上書き、最初の完了が取り出して null にする）。行番号は 148〜196 行 | `C#`:148-196, 285, 453-454 | 「見込み」を外し、行番号を直す |
| R-26 | (5) | C | MN-15 | 1.x の列に `2.0.0` の言葉（`calendar_fields` 0）を使っている。1.x はビルダーが `{"type":"calendar","repeats":false}` を書き、パーサーが欄の無い `DateComponents` を作る | `JB`:58-74、`JP`:98-107 | 1.x の列を「欄の無い `DateComponents` で予約（JSON は上の形）」にする |
| R-27 | (2)(5) | C | MN-18、MN-21 | `2.0.0` の「空は `NONE`」などの完了は、1.x の形の C# の口（戻り値もコールバックも無い）からは見えない。C# が完了を捨てるか、新しい口を足すかで、照らせるものが変わる | `C#`:325-338, 359-372、`H`:230-244、`P2` 8.3（「完了を持つ」） | `2.0.0` の列を「一覧で `mn16` が無い（完了は C# の写し方の設計で決め、見えるなら `NONE`）」の形にする |
| R-28 | (5) | C | 結果の書き方、MN-20、MN-31 | イベントの数の期待が行に無い。`NotificationOperationCompleted` は完了だけの操作（Show・Schedule・Update・権限の要求・設定・バッジ・category）で来て、一覧・状態・`HasPermission` では来ない。MN-20 は「`call2` が先に来た完了の結果を 1 回、イベント 2 回」まで決まる（iOS の NP-18 で測った形）。MN-31 は文字入力のイベントだけが来て `NotificationActionReceived` は 0 回（1.x は別のハンドラ、`2.0.0` は 1 つの受け手を `_user_text` で分ける） | `C#`:403-467, 579-658, 660-706、`MNM`:360-369、`iOSR`:30、`P2` 8.3（OP-39） | 各行に `call`・`event`・`action` の数を書く（Dialog の表の 31 行の形） |
| R-29 | (5) | C | 1 章、7 章 | 回の組み立てが書かれていない。許可の前と拒否はリセットが要り（段 2 の V-5 の `--steps 1:permission-before-deny --then 1:permission-before-allow`）、2 章以下は許可の後、MN-50 は世代 2、R-1・R-12・R-23 の落ちうる値は最後か別の回。`2.0.0` の回も同じ組み立てで流すか書かれていない | `S2`（段 2 の結果の V-5 の行）、表 19・82 行 | 7 章に回ごとの `--steps … --then …` の並びを書く |

## 2. 区分の数

| 区分 | 数 | ID |
|---|---|---|
| A1 | 4 | R-11、R-12、R-13、R-14 |
| A2 | 10 | R-1〜R-10（R-1 は Player が落ちるので流す前に直す） |
| B | 10 | R-15〜R-24 |
| C | 5 | R-25〜R-29 |

## 3. 確かめて問題が無かったもの

- 基本情報の数: 公開メソッドは `Initialize` を含めて 19、イベントは 3（`C#`:58-64, 231-399）。1.x の出どころ（`VERSION.txt` の `dist/1.14.0`・`unity-mac-native-toolkit-1.3.0`）と `8f06a8a1` の対応。出荷物の文言（`Bin`）は `8f06a8a1` の検査と合う
- MN-1 の 1.x: 状態の JSON は `{"status":"notDetermined"}`／`authorized`（`JP`:195-210）、許可の要求の成功は `success=1`（`Repo`:43-46）。段 2 の実測とも合う
- MN-3 の 1.x: `HasPermission` は authorized と provisional で `true`（`UMNM`:299-309）。許可の後の再要求は画面なしで成功
- MN-10 の 1.x: 前面でも `willPresent` が `[.list, .banner, .sound, .badge]` で出し（`MNM`:338-346）、本文のクリックは既定の識別子で `NotificationActionReceived` に来る（`MNM`:348-370）。`2.0.0` も同じ表示の選択肢（`ML2/Presentation/Delegate/NotificationDelegateProxy.swift`:42）
- MN-12 の 1.x の `1102`（`SUC`:39-42。ビルダーの `"seconds":0` はパーサーが `Double` で読む）と、`2.0.0` の入口の `INVALID_PARAMETER`・完了なし（`H`:139-143、`P2` 6.3）
- MN-15 の 1.x の「予約に載る見込み」（`SUC`:44-45 は calendar を通す。iOS の 1.x でも落ちなかった）と `2.0.0` の入口の `INVALID_PARAMETER`
- MN-17 の 1.x の 2 件（`DUC`:79-91 は content の id で足す。trigger を明示した場合。R-4）と `2.0.0` の `identifier` の置き換え（`H`:222-225、`P2` 17.6）
- MN-19 の id の `/`・題 129 文字・本文 1025 文字の `1101`（`DUC`:21-33）と、`2.0.0` の題の空は `_create` の入口・ほかは完了（`H`:267-274、`P2` 16 章の表）
- MN-20 の 1.x の `call1` 0 回（`C#`:285, 453-454）
- `2.0.0` の列のうち、MN-2（`NONE`・`granted` 0）、MN-4（`PERMISSION_DENIED` 10）、MN-11（予約の `_date_millis_at` 0）、MN-14、MN-32、MN-33（`""` は外す）、MN-34（値は文字列だけ）、MN-41（負は `INVALID_PARAMETER`）、MN-42（-1 は設定しない）、MN-50（`_is_launch` 1、段 1 の実測）は、`H` と `P2` 6.3・11.2・17.5・17.6 と合う
- 6 章の「確かめないもの」（`OpenSettings`、bundle の無いプロセス、main 以外の install、位置の trigger）の理由
- 7 章の `banner-action`・`banner-reply` の写し元（`NCC`:365-420 に Options の項目の押し方と返信がある）
