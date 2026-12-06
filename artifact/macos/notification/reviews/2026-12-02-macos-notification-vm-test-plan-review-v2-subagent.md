# macOS Notification の VM のテストの項目の表 v2 のレビュー v2（サブエージェント）

- 記録日: 2026-12-02
- 対象: [../designs/2026-12-02-macos-notification-vm-test-plan-v2.md](../designs/2026-12-02-macos-notification-vm-test-plan-v2.md)（以下「v2」）。v1 との差分と、レビュー v1（[サブエージェント](2026-12-02-macos-notification-vm-test-plan-review-v1-subagent.md) R-1〜R-29、[Codex](2026-12-02-macos-notification-vm-test-plan-review-v1-codex.md) C-1〜C-14）の直り方だけを見た。変わっていない項目は見直していない
- レビュアー: サブエージェント（general-purpose）。ファイルを読み、git・grep を使っただけ。Unity・xcodebuild・tart・ssh・アプリは動かしていない
- 区分: A1 = 1.x の予想の具体的な誤りか、1.x と `2.0.0` の差の見落としで、file:line の根拠があり、VM の回では見つからない。A2 = 回で見つかる。B = 抜け。C = 書き方

## 0. 根拠の略号

レビュー v1（サブエージェント）の 0 章の略号を使う（`C#`・`JB`・`Br`・`UMNM`・`JP`・`DUC`・`SUC`・`CUC`・`Repo`・`DE`・`H`・`P2`・`S1`・`S2`・`Drv`・`SUI`・`NCC`・`iOS4`・`MD3`）。1.x の行番号は `git -C …/native-toolkit show 8f06a8a1:<path>` の内容。足したもの:

| 略号 | 中身 |
|---|---|
| `NR`・`NMap` | native-toolkit `mac/MacLibraryCApi/MacLibraryCApi/Notification/NotificationReceiver.swift`・`NotificationMapping.swift`（`2.0.0`） |
| `ML2D`・`ML2Q` | native-toolkit HEAD の `mac/MacLibrary/MacLibrary/Notification/Application/UseCase/NotificationDispatchUseCases.swift`・`Data/Repository/NotificationCategoryQueue.swift` |
| `MM13` | native-toolkit `artifact/topics/macos-c-abi/results/2026-11-30-macos-c-abi-1a-before-1b-plan.md` |
| `SWD` | native-toolkit `artifact/topics/macos-c-abi/designs/2026-11-30-macos-c-abi-swift-api-design.md` |
| `Steps` | `Assets/NativeToolkitMacHarness/Runtime/MacHarnessSteps.cs` |

## 1. レビュー v1 の指摘の直り方

判定: 直った / 一部 / 直っていない / 直さない理由が妥当 / 直さない理由が妥当でない。

| 指摘 | 判定 | v2 の該当 | コメント |
|---|---|---|---|
| R-1 | 直った | MN-13（48 行）、6 章 | `2.0.0` だけにした。`SUC`:35-47、`P2`:850 と合う |
| R-2 | 直った | MN-19（58 行） | `JP`:47-49 の `1301` と合う |
| R-3 | 直った | MN-42（83 行） | 検査なしで `NSNumber(-1)`（`Repo` の `makeRequest`）と合う |
| R-4 | 直った | MN-16・17（53・54 行） | 予約と更新の両方に 60 秒を書いた |
| R-5 | 一部 | MN-2（33 行） | 「記録する」をやめた点は直ったが、**R-5 が示した値（`1002`）そのものが誤り**。R2-1 |
| R-6 | 直った | MN-32（71 行） | `CUC`:54-58（空は `1103`）、長さの検査なし。既知の差分にした |
| R-7 | 直った | MN-4（36 行） | TM-1 は 26.6.2 の測り。15 は未測である旨が抜けた（R2-11） |
| R-8 | 直った | MN-14・14b（49・50 行） | null と `""` を分けた。ただし「JSON `null`」の書き方が曖昧（R2-9） |
| R-9 | 一部 | 18 行 | 各項目の前に片付けるようにしたが、消した後の待ち（1 秒）が無く、片付けで MN-18・21 が空振りになった（R2-4） |
| R-10 | 直った | MN-10、MN-2b・3、7 章 | `banner-click-live`・`permission-absent` を足す作業にした（`Drv`:172-183 の `banner-click` はコールドスタート専用、`SUI`:828 は `appIs` を受ける） |
| R-11（A1） | 一部 | MN-17b・17c（55・56 行） | 行は足りた。**MN-17c の 1 つ目（`identifier` が `a/b`）の `2.0.0` を「入口」と書いたのは誤りで、完了で `INVALID_PARAMETER`**（R-11 自身は「完了」と書いていた）。R2-2 |
| R-12（A1） | 一部 | MN-12b・12c・15b（46・47・52 行）、6 章 | 行は足りた。月 13 を「別の回の最後に 1 件だけ」にする案を落とし、MN-15b を普通の回に入れた（R2-3） |
| R-13（A1） | 一部 | MN-35（74 行） | 行は足りた。system が category をプロセスをまたいで保つかの**対照**（世代 2 で登録せずに出す）が無い（R2-7） |
| R-14（A1） | 直った | MN-36（75 行） | `JB`:110-111、`JP`:142、`H`:161-163 と合う。`2.0.0` は入口（`NMap` の `category`、`placeholder == nil` の検査） |
| R-15 | 直さない理由が妥当 | 9 章 | `2.0.0` では JSON の読みが C# に移るので、EditMode の単体の試しで扱える |
| R-16 | 直った | 18 行、MN-11 | 鍵の集合と日時の形を 1 回全文で記録 |
| R-17 | 一部 | MN-2b、MN-4b | (a)・(c) は足りた。(b) 未決のままの Show・Schedule と (d) 未決の `HasPermission` が無く、9 章にも無い（R2-8） |
| R-18 | 一部 | MN-1b（32 行） | 行は足りたが、手伝い役に「答えずに待つ」口が無い。出典「1a-9 の M-n」は仮の書き方（R2-6） |
| R-19 | 一部 | MN-50（89 行） | (a)「ちょうど 1 回」は直った。(b) 起動から `Instance` までの時間の記録、(c) 後ろの action での起動が無く、9 章にも無い（R2-8） |
| R-20 | 直った | MN-21（61 行） | 行は足りた。ただし片付けの規則で空振りになる（R2-4） |
| R-21 | 一部 | 9 章 | MD-9b の扱いは妥当（`MD3`:48）。Dialog の表の 7 章が「Share・Notification の表で決める」とした R-17 の残り（ダイアログの間の他の機能の完了の待ち）を決めていない（R2-8） |
| R-22 | 一部 | MN-30・31（69・70 行） | 命令に題・subtitle・本文を渡す形にした。各 ID の固有の題、登録の後の 1 秒、`REPLY` の placeholder は書かれず、9 章にも無い（R2-8） |
| R-23 | 直っていない | MN-15・15b | 置き場所を決めず、9 章にも無い。MN-15b で増えた（R2-3） |
| R-24 | 直った | 3 章の頭（65 行）、MN-33・34 | 生の JSON と明記 |
| R-25 | 直さない理由が妥当 | 13 行、9 章 | 「見込み」は消えた。行番号（149〜178 → 148〜196）は残る（R2-11） |
| R-26 | 直さない理由が妥当 | 9 章 | C |
| R-27 | 直さない理由が妥当 | 9 章 | C |
| R-28 | 直さない理由が妥当 | 9 章 | C |
| R-29 | 直さない理由が妥当でない | 9 章 | 回の組み立て（どの項目をどの `--steps … --then …` に、落ちうる MN-15・15b をどこに、MN-35 の 2 世代、MN-50）は**流す前に**要る。「記録の時に直す」では間に合わない（R2-8） |
| C-1 | 直った | MN-13 | R-1 と同じ |
| C-2 | 直った | MN-19・19b | R-2 と同じ |
| C-3 | 一部 | MN-16〜18 | 将来の trigger は直った。「MN-18 は削除の前に対象が pending にあることを確かめる」が無く、片付けの規則で `mn16` が MN-18 の前に消える（R2-4） |
| C-4 | 直った | MN-14・14b | 書き方は R2-9 |
| C-5 | 直さない理由が妥当 | MN-42 | 1.x の予想は直った。バッジを読む口が無いので単体の試しへ、は妥当 |
| C-6 | 直った | MN-33・34 | |
| C-7 | 直さない理由が妥当 | 0 章 D-1 | 写し方の設計で見分け方を決める、は妥当。R2-2 の入口・完了の誤りは、この見分けを作ると表に出る |
| C-8 | 一部 | MN-50 | R-19 と同じ |
| C-9 | 一部 | MN-17b | `identifier` の空は足りた。content の id の空（1.x は `JP`:44-46 で `1301`、`2.0.0` は `_create` の入口）が無く、9 章にも無い（R2-8） |
| C-10 | 一部 | MN-17c | 2 つの入力は足りた。1 つ目の `2.0.0` が誤り（R2-2） |
| C-11 | 直った | MN-33 | 64 文字の対は無いが、65 の拒否は見られる |
| C-12 | 直った | MN-34 | |
| C-13 | 一部 | MN-15b | R-12 と同じ（R2-3） |
| C-14 | 一部 | MN-4b、0 章 D-2 | 拒否は足りた。未決定が無い。`2.0.0` で「元の予約が残る」を確かめる準備ができない（R2-5） |

## 2. 新しい指摘

| ID | 区分 | 該当の ID | 内容 | 根拠 file:line | 直し方の案 |
|---|---|---|---|---|---|
| R2-1 | A2 | MN-2、MN-2b | **1.x の拒否は `1002` でなく `1003` の見込み**。macOS の system は「許可しない」を `granted == false` と `UNErrorDomain` 1（`Notifications are not allowed for this application`）の**組**で返す（MM-13 で 15 の VM、ほかに 15・26 の両方で測った）。1.x の repository は error を先に見るので `permissionRequestFailed`（`1003`、`Failed to request notification permission.`）になる。native-toolkit も「1.x の repository も error を先に見て、この組を `permissionRequestFailed` で返していた」（K-9）と書いている。`2.0.0` はこの組を NONE・`granted` 0 に写した（新しい口だけ）。MN-2b の再要求も同じ組の見込み（未測）。段 2 の V-5 は終わりの状態しか照らしていない | `Repo`:37-42（`if let error` が `!granted` より先）、`DE`:46-47・66-69、`MM13`:149・213、`SWD`:448・882、native-toolkit `artifact/topics/macos-c-abi/results/2026-11-30-macos-c-abi-stage2-working-notes.md`:626・1150、`S2`:41、v2 33・34 行 | MN-2・2b の 1.x を「`success=0 code=1003`（system の error の組。MM-13）。`1002` なら error 無しの拒否」にする。C# の写し方で 2.0.0 の `granted` 0 をどちらの番号に写すかは、この記録で決める |
| R2-2 | A2 | MN-17c | 1 つ目（`UpdateNotification("a/b", content の id mn17d)`）の `2.0.0` は「入口で `INVALID_PARAMETER`」でなく**完了で `INVALID_PARAMETER`**。入口は `identifier` の NULL と空だけを断り、`a/b` は content の id に入れて `MacLibrary` の `validateContent` が完了で断る（その前に権限の事前の確かめが入る）。第 2 部 16 章も「`update_async` では `identifier`」を完了の行に置く。D-1 の見分け方を作ると不一致として出る | `NR`:301-311、`NMap`:150-156（空だけ）、`ML2D` の `update`（`validateContent`）、`P2`:783、`H`:267-270、v2 56 行 | 1 つ目の `2.0.0` を「完了で `INVALID_PARAMETER`（事前の確かめの後）、何も足さない」にする。2 つ目（成功で `mn17e`）は合っている |
| R2-3 | A2 | MN-15、MN-15b | 1.x で落ちるかを測っていない calendar の値（欄の無い calendar、月 13）を、他の項目と同じ 15・26 の回に順番の指定なしで置いた。TM-1 の MP2-21 は time interval だけを測り、calendar は測っていない。落ちると回の残りの結果が消える（iOS は NU-16 で 1 件ずつ別の起動にした） | `P2`:850、`Repo` の `makeUNTrigger`（`UNCalendarNotificationTrigger(dateMatching:)` に範囲を見ずに渡す）、`JP`:98-107、`iOS4`:49・90、v2 51・52 行 | MN-15b（と、まだ測っていないなら MN-15）を回の最後か別の起動に置くと書き、落ちたときの記録の仕方（段 2 の形）を書く |
| R2-4 | B | MN-18、MN-21、MN-12c、MN-4b | v2 で足した「各項目の前に `CancelAllScheduled`・`RemoveAllDelivered`」で、**前の項目の通知に頼る項目が空振りになる**。MN-18 は MN-16 の `mn16` を消すが、片付けで既に無い。MN-21 は何も置かずに 4 つの消し方の後に「0 件」を見るので、`CancelNotification`・`CancelAllNotifications` を写し損ねても（`2.0.0` で OP-29・30 にまとめる口）通る。MN-12c・MN-4b の「予約済みの id」は項目の中で作ると書いていない。消す口は fire-and-forget で、直後の一覧が古いこともある（R-9 の 1 秒が抜けた）。**流しても見つからない** | v2 18・37・47・57・61 行、`C#`:308-372（戻り値もコールバックも無い）、`Br`:117-126、`P2` 8.3（OP-29・30） | MN-18・21・12c・4b の手順を「片付け → 対象を予約（60 秒）→ 一覧で在ることを確かめる → 消す・更新する → 1 秒待って一覧」にする。MN-21 は消し方ごとに対象を置き直す |
| R2-5 | B | MN-4b | `2.0.0` の期待「`update` の失敗で元の予約が残ること」は、拒否の回では準備できない。`2.0.0` では拒否の間の `ScheduleNotification` も `PERMISSION_DENIED` で何も足さないので、置き換える元の予約が無い（1.x は TM-1 のとおり予約が載るので準備できる）。許可の回で予約してから拒否に変える口は、ホストのリセット（回ごと）しか無い | v2 37 行、`NR`:195-214、`H`:222-229、`P2`:848 | `2.0.0` の列を「schedule・update とも `PERMISSION_DENIED`、一覧に何も足されない（update が足さないこと）」にする。「元の予約が残る」は、リセットの後も予約が残るかを確かめられるまで、単体の試しに回す |
| R2-6 | B | MN-1b、7 章 | 手伝い役の `permission-answer` は求めを見つけたらすぐ答える（待つ引数が無い）。「求めが出たのを見てから 2 秒待って答える」口も、Player が「求めが出ている間」に読むための合図も無く、7 章の作業に無い。出典の「1a-9 の M-n」は仮の書き方で、根拠は段 1 の結果の 36〜38 行（答える前の 64 秒の時点で `denied`）と native-toolkit の答え | `Drv`:230-232、`SUI`:847-850、`Steps`:254-273（Player は送ってから `RequestPermission` を呼び、答えを待つ）、`S1`:36-38、v2 32・104 行 | `permission-answer allow <待つ ms>` を足す作業を 7 章に書き、Player は `RequestPermission` の 1 秒後に `GetAuthorizationStatus` を読む、と手順を書く。出典を `S1`:36-38 に直す |
| R2-7 | B | MN-35 | 対照が無い。`2.0.0` の `MacLibrary` は登録のたびに **center の category を読んで**足すので、`2.0.0` の「ほかは残る」も、system が category をプロセスをまたいで保つことに依る。世代 2 で `mncat1` が無いとき、1.x の置き換え（`CUC`:38-40）か、system が保たないのかを、この行だけでは分けられない。R-13 は「世代 2 で登録せずに出す対照」を求めていた | `ML2Q`:36-44、`CUC`:13・38-40、`Repo`:136-140、`H`:245-251、v2 74 行 | 世代 2 で `RegisterCategory` を呼ばずに `mncat1` で出す行（MN-35b）を足す。そこで `ACT1` が出れば system は保つので、MN-35 の差は 1.x の置き換えと読める |
| R2-8 | B | 9 章 | 9 章が直さなかった指摘を網羅していない。v2 で扱わず 9 章にも無いもの: R-9 の待ち、R-17 (b)(d)・C-14 の未決定、R-19 (b)(c)・C-8、R-21 の Dialog の R-17 の残り、R-22、R-23、C-9 の content の id の空。R-29（回の組み立て）を「記録の時」に回すのは、流す前に要るので妥当でない | v2 112〜118 行、`MD3` の 7 章（「Share・Notification の表で決める」） | 9 章に行を足し、理由と扱う場所を書く。7 章に回ごとの `--steps … --then …` の並び（許可の前・拒否・許可の後・世代 2・落ちうる値）を書く |
| R2-9 | C | MN-14 | 「trigger の JSON `null`」が、C# の `null`（ブリッジが `{}` にし `1102`）と文字列 `"null"`（`JP`:84-86 の `as? [String: Any]` で外れて `1301`）のどちらにも読める。`ScheduleNotification` の `triggerJson` は `string`（null 非許容の注釈）なので、作る人が文字列にしかねない | `Br`:107-108、`JP`:84-91、`C#`:291、v2 49 行 | 「C# の `null` を渡す（文字列の `"null"` ではない）」と書く |
| R2-10 | C | 6 章 | 「show・update の繰り返し 30 秒」が「確かめないもの」の表にありながら「`2.0.0` だけで流す」と書く。ID が無いので 7 章・8 章から辿れない | v2 100・105 行 | MN-13b（show）・MN-13c（update）として 2 章に置き、流すは「`2.0.0` だけ」にする |
| R2-11 | C | MN-4、13 行 | MN-4 の 1.x の `success=1` の根拠 TM-1 は 26.6.2 だけ。15 は記録になる。13 行の行番号は 149〜178 のまま（静的な欄の全体は 148〜196） | `P2`:848、`C#`:148-196、v2 13・36 行 | MN-4 に「26 は TM-1 の測り、15 は記録」と書く。行番号を直す |

## 3. 区分の数

| 区分 | 数 | ID |
|---|---|---|
| A1 | 0 | - |
| A2 | 3 | R2-1、R2-2、R2-3 |
| B | 5 | R2-4〜R2-8 |
| C | 3 | R2-9〜R2-11 |

レビュー v1 の 43 件の判定: 直った 18（R-1〜4・6〜8・10・14・16・20・24、C-1・2・4・6・11・12）、一部 16（R-5・9・11・12・13・17・18・19・21・22、C-3・8・9・10・13・14）、直っていない 1（R-23）、直さない理由が妥当 7（R-15・25〜28、C-5・7）、妥当でない 1（R-29）。A1 だった R-11〜R-14 は、R-14 が直り、R-11・12・13 は行は足りたが一部（R2-2・R2-3・R2-7）。

## 4. 確かめて問題が無かったもの（v2 で変わった所）

- MN-12（`SUC`:35-47 で `1102`）、MN-12b（`DUC`:35-40、show も 1 秒未満を断る）、MN-12c（`DUC`:78-91、update は trigger を見ない。0.5 秒は MP2-21 で落ちない側）。`2.0.0` はどれも入口（`NMap` の `trigger`、`H`:139-143）
- MN-14b（`""` は `Br`:108 でそのまま渡り `JP`:84-86 で `1301`）
- MN-17（`UMNM`:123-146 は `identifier` をログに書くだけ）、MN-17b（`2.0.0` は `NMap`:152-156 で入口）、MN-17c の 2 つ目（1.x は `DUC`:21-25 で `1101`、`2.0.0` は `NR`:306-308 で `identifier` を id にして成功）
- MN-19 の空の題 `1301`（`JP`:47-49、ビルダーは空の題も書く `JB`:27-28）と `2.0.0` の `_create` の入口（`H`:267-268）、MN-19b の `1101` と完了
- MN-32（1.x の空は `1103`、65 文字は成功。`2.0.0` は `""` が NONE、65 文字が入口。`NR`:424、`H`:248-251）
- MN-33（1.x は content の category の長さを見ない。`2.0.0` は `set_category` で 65 文字以上が `INVALID_PARAMETER`、`""` は外す。`H`:277-279）
- MN-34 の予約のキー（`2.0.0` の `NotificationContentBuilders.reservedUserInfoKey` = `com.jonghyunkim.nativetoolkit`、`add_user_info` で断る。`H`:280）
- MN-35 の 1.x の読み（`CUC`:13・38-40、`Repo`:136-140 で集合ごと置き換え）と `2.0.0` の「ほかは残る」（`H`:245-251）。R2-7 の対照を除く
- MN-36（`JB`:110-111 は `isTextInput` に関係なく placeholder を書く、1.x は `Repo` の `mapUNCategory` で捨てる。`2.0.0` は入口で断る）
- MN-50 の「受け手と `get_launch_response_async` の両方、C# でちょうど 1 回」（`H`:254-260）
- 0 章の D-1（入口で断ると完了は来ない。`H` の冒頭の規則）と D-2（`NR`:195-214 は show・update・schedule の 3 つで、未決定・拒否とも `PERMISSION_DENIED`）
- 14 行のレビューの数（サブエージェント A1 4、Codex A2 4）
