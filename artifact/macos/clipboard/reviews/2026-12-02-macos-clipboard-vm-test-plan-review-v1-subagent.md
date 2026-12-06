# macOS Clipboard の VM のテストの項目の表 v1 のレビュー v1（サブエージェント）

- 記録日: 2026-12-02
- 対象: [../designs/2026-12-02-macos-clipboard-vm-test-plan-v1.md](../designs/2026-12-02-macos-clipboard-vm-test-plan-v1.md)（以下「表」）
- レビュアー: サブエージェント（general-purpose）。ファイルを読み、git と grep を使っただけ。Unity・xcodebuild・tart・ssh・アプリは動かしていない
- 区分: A1 = 表が 1.x を誤って記録するか、1.x と `2.0.0` の差分を見落とす具体的な道筋があり、一次ソースの根拠があり、予定の回では見つからない。A2 = 予定の回で見つかる具体的な問題。B = 網羅・契約の抜け。C = 書き方
- 観点: (1) 1.x の予想とコード・実機の結果、(2) `2.0.0` の期待と `Clipboard.h`・設計、(3) 1.x と `2.0.0` の差で項目が無いもの、(4) VM と手伝い役で流せるか、(5) 分かりやすさ

## 0. 根拠の略号

| 略号 | 中身 |
|---|---|
| `C#` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Clipboard/MacClipboardManager.cs` |
| `Pay` | 同じフォルダーの `MacClipboardPayloads.cs` |
| `Det` | 同じフォルダーの `MacClipboardDetectionResults.cs` |
| `JB` | 同じフォルダーの `MacClipboardJsonBuilder.cs` |
| `R5` | `artifact/macos/clipboard/results/2026-09-05-macos-clipboard-implementation-feature-result-v5.md` |
| `Mon1` | native-toolkit `git show 8f06a8a1:mac/MacLibrary/MacLibrary/Clipboard/Presentation/ClipboardChangeMonitor.swift`（1.x の出荷物） |
| `Trk1` | 同じコミットの `.../Application/UseCase/ClipboardChangeTracker.swift` |
| `CFC1` | 同じコミットの `.../Application/UseCase/CheckForegroundChangeUseCase.swift` |
| `UMCM` | 同じコミットの `mac/UnityMacPlugin/UnityMacPlugin/Clipboard/UnityMacClipboardManager.swift` |
| `Hub` | native-toolkit HEAD（`d600b523`）の `mac/MacLibrary/MacLibrary/Clipboard/Presentation/ClipboardChangeHub.swift` |
| `Repo2` | HEAD の `mac/MacLibrary/MacLibrary/Clipboard/Data/Repository/ClipboardRepositoryImpl.swift` |
| `MCM2` | HEAD の `mac/MacLibrary/MacLibrary/Clipboard/Manager/MacClipboardManager.swift` |
| `Map` | HEAD の `mac/MacLibraryCApi/MacLibraryCApi/Clipboard/ClipboardMapping.swift` |
| `Rcv` | HEAD の `mac/MacLibraryCApi/MacLibraryCApi/Clipboard/ClipboardReceiver.swift` |
| `Str` | HEAD の `mac/MacLibraryCApi/MacLibraryCApi/Common/CApiString.swift` |
| `H` | native-toolkit `dist/1.15.0/mac/include/NativeToolkitC/Clipboard.h` |
| `P1`・`P2` | native-toolkit `artifact/topics/macos-c-abi/designs/2026-11-30-…-part1.md`・`2026-11-29-…-part2.md` |
| `1a` | native-toolkit `artifact/topics/macos-c-abi/results/2026-11-30-macos-c-abi-1a-before-1b-plan.md` |
| `Drv` | `Tools~/MacUiTests/NtkMacUiTests/DriverUITests.swift` |
| `Steps` | `Assets/NativeToolkitMacHarness/Runtime/MacHarnessSteps.cs` |

## 1. 指摘

| ID | 観点 | 区分 | 該当の ID | 内容 | 根拠 | 直し方の案 |
|---|---|---|---|---|---|---|
| R-1 | (2)(3) | **A1** | MC-20・MC-21（と MC-23） | **検出のビットの順は C# の列挙の順と 6 つ違うのに、表の項目ではその写し違いが見つからない。** C# の `MacClipboardDetectionPattern` は `Links, PhoneNumbers, EmailAddresses, PostalAddresses, CalendarEvents, ShipmentTrackingNumbers, FlightNumbers, MoneyAmounts` の順、`2.0.0` のビットは `LINK 1<<3, EMAIL_ADDRESS 1<<4, PHONE_NUMBER 1<<5, …, FLIGHT_NUMBER 1<<8, MONEY_AMOUNT 1<<9, SHIPMENT_TRACKING_NUMBER 1<<10`。C# が序数でビットを作る（往きも帰りも同じ写し）と、電話とメールが入れ替わり、荷物・便・金額が回る。MC-20・21 は **11 をすべて求め**、文字列が**電話とメールの両方を含み**、便・金額・荷物を含まないので、入れ替わっても求めた集合も返る集合も同じになり、`1.x` と `2.0.0` の記録が一致してしまう | `Pay`:340-374（列挙の順）、`H`:99-111、`Map`:194-206、`P2` 17.5 の #6（888 行。1<<4 が iOS ではメール、macOS では電話だった） | 項目を足す（MC-20b）: 内容を**片側だけ**にする。(a) メールだけの文字列で `{PhoneNumbers}` だけを求める → 空、`{EmailAddresses}` だけ → `{EmailAddresses}`。(b) 金額だけの文字列（例 `¥1,000` か `$12.50`）で `{ShipmentTrackingNumbers}`・`{FlightNumbers}` だけ → 空、`{MoneyAmounts}` だけ → 一致。`DetectValues` も 1 つだけ求めて、埋まる配列の名前を記録する。1.x と `2.0.0` で同じになることを期待にする |
| R-2 | (3) | **A1** | 5 章の「`notLocalOnly` の選択肢」 | **選択肢の向きが逆になる差分が書かれていない。** 1.x の C# は `LocalOnly`（既定 `PrivacyPreservingDefault` は `true`）を JSON の `localOnly` で渡す。`2.0.0` の欄は `not_local_only`（0 が端末の外へ出さない）。写しで真偽を逆にし損ねると、既定の `Copy` が Universal Clipboard に乗る（プライバシーの退行）。5 章は「別の端末が要る」で外しており、VM の回では見つからない | `Pay`:311-334、`JB`:87-91、`H`:179-186、`P2` 6.1 の `ntk_clipboard_write_options` の行（194 行） | 0 章のような「既知の差分」の行にして、VM では確かめられないことと、**VM の外の確かめ**（写し方の EditMode テスト: `null` → `NULL`、`Create(true)` → `not_local_only=0`、`Create(false)` → 1）を写し方の設計に申し送る、と書く |
| R-3 | (1) | A2 | MC-31 | **1.x の予想「戻った後に 2 回（畳み込まれない）」はコードと合わない。** 非アクティブの間はポーリングを止め、前面に戻ったときに 1 回だけ比べ（`resumePolling` → `tick` 1 回）、1 回の `tick` は今の change count で 1 件だけ出す。コードの見込みは **1 回（changeCount は 2 回目の書き込みの値）**。実機 5.4 の「30 と 31 の 2 件」は、手順（間に前面に戻ったか）が記録から分からない。`2.0.0` の hub も同じ monitor | `Mon1`:12-15（「On reactivation a single comparison catches up」）、117-137、154-166、`Hub`:28-29、`R5`:219-228 | 1.x の予想を「1 回の見込み（`Mon1`）。実機 5.4 の 2 回とコードが合わないので、VM の結果で 5.4（と設計 v14 の 1.6）か、この予想を直す」にする。手伝い役の `pasteboard-write` の答えに書いた後の change count を返させ、イベントの changeCount と並べて記録する（どちらとも決めつけない） |
| R-4 | (2) | A2 | MC-22 | **`2.0.0` では plain text の `DetectMetadata` の失敗の種類が変わる。** 1.x は `NSCocoaErrorDomain` 67587 を `detectionFailed`（1515）にしていた。`2.0.0` の `MacLibrary` は 67587 を `detectionDenied` に写し、C では `READ_NOT_ALLOWED`（10）。表は「記録して比べる」で、既知の差分として書いていない | `Repo2`:272-287、`P1` 5.15 の表（321 行）、`P2` 11.3（580-581 行）、`1a`:162・170 | `2.0.0` の期待を「**既知の差分**: `READ_NOT_ALLOWED`（10）。C# の番号（1514 か 1515 か）は写し方の設計で」にする |
| R-5 | (2) | A2 | MC-5 | **正しくない UTI（`not a uti`）は `2.0.0` でも断られない。** 入口は `NULL` と UTF-8 しか見ず（「Whether it is a type is the library's」）、`MacLibrary` の `readData` は `pasteboard.data(forType:)` をそのまま呼ぶ。`ClipboardTypeIdentifierValidator` は書き込みの検査にしか使われない。期待は `NONE` でデータ `NULL`（1.x と同じ） | `Map`:162-166、`Str`:11-18、`Repo2`:147-152 | `2.0.0` の期待を「同じ（`NONE`・`NULL`）」にし、「既知の差分の候補」を消す |
| R-6 | (2) | A2 | MC-40 | **空の UTI は `2.0.0` の入口で断られない。** `CApiString.required` は `NULL` だけを断り、`""` は通って `NONE`・`NULL` になる。1.x の 1302 は 1.x のブリッジの断りで、1.x の C# は意図して確かめていない。表の `INVALID_PARAMETER` は C# が新しく確かめを足したときだけ成り立つ | `Str`:11-18、`Map`:162-166、`Repo2`:147-152、`C#`:1263-1265、`UMCM` の `argumentError`（空は `contractViolation`） | 「**既知の差分**: 入口も `MacLibrary` も空を断らず `NONE`・`NULL`。1302 に当たる失敗を保つなら C# で断る（写し方の設計）」にする。`null` の UTI（1.x 1302、`2.0.0` は入口の `INVALID_PARAMETER`）の行も足す |
| R-7 | (1) | A2 | MC-24 | **VM での 1.x の予想 `AlwaysAllow` は根拠が実機（26.3）だけ。** 1a-11 は 15・26 の VM で `accessBehavior` を 26 で 0（`Default`）、15 で 1（`Ask`。1 回目の回の後）と測った（読み手に `EnablePasteboardPrivacyDeveloperPreview` を入れた形）。Player がその設定を持つかで値が変わりうる | `1a`:34・160・188、`P1` 5.15 の後の注（330 行） | 1.x の予想を 15・26 とも「記録する」にし、Player に `EnablePasteboardPrivacyDeveloperPreview` を入れない（入れる）ことを基本情報に書く |
| R-8 | (2) | A2 | MC-32 | **`2.0.0` の C ABI は受け手が複数で、「同じ」は C# が古い受け手を外したときだけ成り立つ。** hub は同じ scope の登録すべてに配る。外す順でも違う: 古いものを先に外すと scope の最後の登録で monitor が止まり、新しい monitor は開始の時の count を見たことにするので、その間の変化を落とす | `P2` 8.3（405 行「受け手が複数、登録ごとの間隔」）、`Hub`:16-26・101-104・135-141、`Mon1`:78-85 | `2.0.0` の期待を「同じ（C# が再開始で前の受け手を外す。写し方の設計の要件）」にし、`detail` に登録ごとの数（`old=0 new=1`）と共通のイベントの数（1）を残す（サンプルの H-2 と同じ形） |
| R-9 | (1)(3) | B | MC-33 | **失敗した再開始で前の監視が生き続けることを確かめていない。** 1.x は間隔を確かめてから止める（失敗なら前の監視が残る）、C# も 2 つの枠で前の登録を残す。表は 4 つのエラーだけを見る。また `2.0.0` の 0 は成功して受け手を置き換えるので、MC-34 の前提（どの登録が生きているか）が 1.x と変わる。`2.0.0` の 61・負・NaN は入口の同期の断り（`done` は来ない）で、C# が完了と `onStarted` を自分で出し、観測の鍵を放す必要がある | `Mon1`:72-80、`C#`:340-344・1957-1962、`H`:32-35・279-284、`Rcv`:399-417 | MC-33 を分ける: 33a（61・負・NaN のあと手伝い役が書く → MC-32 の登録に 1 回届く。1.x・`2.0.0` とも）、33b（0: 1.x 1523、`2.0.0` は成功で置き換え。どちらの登録に届くかを記録）。33b は MC-34 の前に `StopObserving` で揃えるか順を書く |
| R-10 | (3) | B | MC-7・MC-23・MC-42・MC-43（新項目） | **入口の断りが同期になる差分と単一の実行の印の関係に項目が無い。** 1.x ではこれらの失敗もネイティブのコールバックで 1 フレーム以上あとに来て、それまで同じ操作の印を持つ（同じフレームの 2 回目は 9001）。`2.0.0` は戻り値で断り、コールバックは来ない。C# がイベント → コールバックの順で自分で出し、印を放すかで、2 回目の結果が変わる | `C#`:1049-1056（印を取ってからネイティブを呼ぶ）、584-599、`UMCM` の `run`（`Task { @MainActor }`）、`H`:32-35、`Map`:117・121・173・211 | MC-45 を足す: 項目 0 の `Copy` と、同じフレームで正しい `Copy`。1.x の予想は `[copy success=0 code=9001] [copy success=0 code=1501]`（2 回目の断りが先にキューに入る）。`2.0.0` は記録し、写し方の設計で決める |
| R-11 | (3) | B | MC-2・MC-3・MC-30〜36 | **名前付きの貼り付け板を通る `2.0.0` の写しが試されない。** `Append` の所有権の scope（1.x は JSON、`2.0.0` は構造体のポインターで `NULL` は一般）、監視のイベントの scope（`ntk_clipboard_change_scope_kind`・`_name` → `MacClipboardChangeEvent.Scope`）、名前付きの `CheckForegroundChange` が、どれも一般の貼り付け板だけで流れる。写しで名前を落としても一般の貼り付け板に書いて通ってしまう | `P2` 8.3（399 行）、`H`:188-195・316-321、`Hub`:19-21（scope ごとの monitor） | MC-11b（`Named` に `Copy` → その所有権で `Append` → 名前付きを読むと 2 項目、一般は変わらない）と MC-38（`StartObserving(Named)` → Player が名前付きに書く → `Scope.Kind=Named` と名前。一般への書き込みでは 0 回）を足す |
| R-12 | (1)(2) | B | MC-35 | **MC-35 は「その scope の最初の確かめは 1」を確かめていない。** 追跡は監視と共有で、停止では消えない。同じプロセスで MC-30〜34 の後に流すと一般の貼り付け板は既に見ており、1 回目の True は MC-34 の書き込みによる「変わった」で、「最初」ではない（`2.0.0` で C# が iOS に合わせて最初を 0 にしても、この項目は通る） | `Trk1`:28-33、`Mon1`:85・92-101、`CFC1`:28-32、`Steps` と `MacHarnessRunner.cs` の同じ世代で順に流す作り、`H`:272-274、`P2` 16 章（771 行） | 一度も見ていない名前付きの scope（`ntk.mc35`）で 2 回確かめる（True → False）。一般の貼り付け板の「書いた後に True」は別の行にする |
| R-13 | (3) | B | MC-34（新項目） | **`StopObserving` の約束の差に項目が無い。** 1.x は監視していなくても成功（冪等）、開始と停止は 1 つの鍵を共有し、開始の完了の前の停止は 9001。`2.0.0` の解除は完了の無い void で、開始の前の解除は `done` が `CANCELED`（27）。C# が結果を作る | `C#`:1964-1966・2065-2070・2093-2099、`H`:285-287、`P2` 6.1 の状態の表（220 行） | MC-39a（監視なしで `StopObserving` → 1.x `success=1`）、MC-39b（`StartObserving` と同じフレームで `StopObserving` → 1.x は停止が 9001、開始は成功）を足す。`2.0.0` は記録。`done` の失敗の枝は本物の `MacLibrary` では起きない（C ABI のテストは偽物の hub。`ClipboardListenerTests.swift`:79-90）ので項目にしない、と書く |
| R-14 | (3) | B | MC-23（新項目） | **列挙に無い値の検出の型に項目が無い。** 1.x は `ToRawValue` の辞書で例外になり、JSON を作る段で 9002（`BridgeUnavailable`）の見込み。`2.0.0` は知らないビットが `INVALID_PARAMETER`、C# の写し次第ではシフトがはみ出す | `Pay`:470-471、`C#`:1637-1646（作る段の catch）、`H`:95-96、`Map`:208-216 | MC-47（`(MacClipboardDetectionPattern)99` を 1 つ）を足す。1.x は記録、`2.0.0` は写し方の設計で |
| R-15 | (4) | B | MC-20・MC-21 | **確認のダイアログが出たときの手当てが手伝い役に無く、出る条件も書いていない。** `Drv` の命令に貼り付けの確認を押すものは無く、6 章も `pasteboard-write` しか足さない。1a-11 の確認は読み手に `EnablePasteboardPrivacyDeveloperPreview` を入れ、**ほかのプロセスが書いた値**を読んだ形。表は検出の文字列を誰が書くかも書いていない | `Drv`:206-241、`1a`:19・34、`P1` 5.15（316-330 行） | 「検出の文字列は Player が自分で `Copy` する。Player に preview の設定は入れない」と書き、`DetectValues` の後に `alert-absent 3000` で確認が無いことを記録する。出たら押さずに失敗として記録する（押す命令は足さない） |
| R-16 | (4) | B | MC-44 | **公開 API では同じ項目に同じ型を 2 つ入れられない。** `MacClipboardContentItem.Representations` は `IReadOnlyDictionary` で、作り方も辞書だけ。届くのは重複した鍵を列挙する自作の `IReadOnlyDictionary` だけ | `Pay`:184・192-194、`Map`:127-139 | 自作の辞書を使うと書くか、項目を外して「C# の型で起きない」と書く。使うなら 1.x の結果（JSON の重複した鍵の扱い）を記録する |
| R-17 | (3)(4) | B | 5 章の V-14 | 手伝い役は大きさを引数にした書き込み（例 `pasteboard-write-bytes <type> <MiB>`。データは手伝い役の中で作る）なら 32 MiB を超える値を置ける。V-14 は 1.x と `2.0.0` で扱いが変わる既知の差分で、1.x の 9006 を今の回で残せる | `R5`:95-130、`Drv`:333（1 行 4096 バイト。データは送れない） | 段 3-R で 1.x の 9006 を記録する項目を足すか、足さない理由（`2.0.0` の扱いが決まるまで待つ）を書く |
| R-18 | (5) | C | MC-21 | 「JSON を鍵を並べ替えて記録」は公開 API ではできない（C# は解析した値だけを出す）。日時は UTC で、VM の時刻帯に依る | `Det`:197-233 | 「`Patterns` の集合と、各配列の件数、URL・電話・メール・日時（UTC）の値を記録する」に直す。1.x と `2.0.0` の JSON の作りは同じ（`.sortedKeys`、ISO 8601 の UTC、有限でない数は `null`）なので比べ方はそれで足りる |
| R-19 | (5) | C | 基本情報 | 「Dialog の K-1 の形かは実装で確かめる」は今決められる: Clipboard のコールバックは `static readonly` の delegate と `[MonoPInvokeCallback]` で、K-1（参照を持たないクロージャー）ではない。`WithoutGc` は要らない | `C#`:299-317・2272 | 「K-1 の形ではない（`C#`:299-317）。GC を止めずに流す」にする |
| R-20 | (5) | C | 基本情報 | 「`OwnershipChanged`・`ReadCompleted`・`ClipboardChanged` ほか 13」は合計が 16 に読める。イベントは全部で 13 | `C#`:133-214 | 「ほか 10（計 13）」にする |
| R-21 | (5) | C | 基本情報（手本） | iOS の表へのリンク `../../ios/clipboard/...` は `artifact/macos/ios/...` を指す | 表の 12 行 | `../../../ios/clipboard/designs/2026-11-14-ios-clipboard-ui-test-plan-v4.md` にする |
| R-22 | (5) | C | 全体、MC-6、MC-36、4 章 | 項目は同じプロセスで順に流れ、一般の貼り付け板・監視の状態・追跡を共有するのに、順と前提が書かれていない。MC-6 は貼り付け板の中身が書かれていない（matching 2 → 1 には型の違う 2 項目が要る。絞らないときは全項目が matching）。MC-36 は MC-34 の停止の後なので監視の開始が要る。4 章に「流す」の列が無い | `Repo2`:154-172、`Steps`（順に流す） | 項目の順と各項目の前提（「MC-6: `Copy` に `PlainText` 項目と `Url` 項目の 2 つ」など）を書く。4 章に「流す 15・26」を足す |
| R-23 | (1)(5) | C | MC-14 | 1.x の予想は「記録する」でなく決められる: 1.x のブリッジは完了を必ず `Task { @MainActor }` で返し、C# は印をネイティブの呼び出しの前に取るので、同じフレームの 2 回目は 9001。断りが先にキューに入るので順は `[copy success=0 code=9001] [copy success=1 …]` | `UMCM`:51-75、`C#`:1049-1056・584-599 | 1.x の予想を確定の形で書く |
| R-24 | (2)(5) | C | MC-36 | `2.0.0` の期待は「記録して比べる」でなく「同じ（両方 0）」と書ける: hub の monitor は Manager の追跡を共有し、`check_foreground_change` は受け手の見た値とも比べる | `MCM2`:129-136、`H`:272-274 | 期待を「同じ」にする |
| R-25 | (4)(5) | C | 6 章 | `pasteboard-write` の引数は 1 行 4096 バイトの中に収める必要がある（超えると手伝い役は行を読めず切れる）。答えに書いた後の change count を返すと MC-3・30・31 の比べに使える | `Drv`:333 | 6 章に「Base64 で 3 KB まで。答えは `ok <changeCount>`」と書く |
| R-26 | (5) | C | MC-20、5 章 | MC-20 の「実機 #11 は 11 → 9」は文字列が違うので比べられない。5 章の #21 の理由「VM の回の形に合わない」は、世代の仕組み（`HandsOver`）があるので言い過ぎ（次の世代の起動がバナーの押下に依るのが本当の制約） | `Steps`:314-348 | 「#11 は別の文字列」と注を付ける。#21 は「次の世代を起動する口が Clipboard に無い」と書く |

## 2. 区分ごとの数

| 区分 | 数 | ID |
|---|---|---|
| A1 | 2 | R-1、R-2 |
| A2 | 6 | R-3〜R-8 |
| B | 9 | R-9〜R-17 |
| C | 9 | R-18〜R-26 |

## 3. 確かめて問題が無かったこと

- MC-1 のイベントとコールバックの順（共通のイベントが先。`C#` の `InvokeInOrder`）、MC-2 の changeCount が変わらないこと（1.x も `2.0.0` の `append` の完了も所有権の count。`Rcv`:188-200）
- MC-3 の 1511 と `OWNERSHIP_LOST`（31）。所有権は change count の比べなので、手伝い役（別のプロセス）の書き込みで必ず起きる
- MC-7 の 1512 → 入口の `INVALID_PARAMETER`（`Map`:170-175）、MC-10 の 1508 → `CANNOT_REMOVE_GENERAL`、MC-23 の 1503 → `EMPTY_PATTERNS`、MC-42・43 の 1501・1502 → `EMPTY_CONTENT`・`EMPTY_ITEMS`（`P2` 11.3 と `Map`:117・121・211 で確かめた）。C# は空の項目・空の表現を断らないので、どれも 1.x でネイティブまで届く（`Pay`:192-194・292-293）
- MC-9 の解放後の `OK items=0` は `PasteboardResolver` が名前から作り直すためで、`2.0.0` の `MacLibrary` も同じ
- MC-13 の 9007（C# の `ValidateRequestSize`）、MC-41 の `ArgumentException`（`Pay`:55-80）は C# に残る
- MC-30 の 1.x の予想（前面のままでも届く）は `Mon1`:68-89 と合う。開始は前面かどうかに依らずポーリングを始める。`2.0.0` の「完了は最初のイベントより前」は `H`:279-284 と `P2` 6.1 の状態の表のとおり
- MC-33 の 4 つとも 1523（NaN は `interval > 0` で落ちる。`Mon1`:72）、`2.0.0` で 0 が既定、負・NaN・60 超が入口の `INVALID_PARAMETER`（`Map`:179-187）
- MC-36 の 1.x の「両方 False」（開始が追跡に今の count を入れる。`Mon1`:85）
- `detect_values` の JSON の作りは 1.x のブリッジと `2.0.0` で同じ（`.sortedKeys`、`Date.ISO8601FormatStyle` の UTC、有限でない数は `null`）
- (4) 手伝い役の書き込み: sandbox の中のプロセスも一般の貼り付け板に書ける（1.x の sandbox の Player で `Copy` が通った。`R5`:143-155）。書き込みは確認を出さない（`P1` 5.15）。VM は `--no-clipboard` で、ホストの貼り付け板が混ざらない（`scripts/verify_unity_mac.sh`:151、`scripts/mac_vm_harness.py`:59-60）。Player は `runInBackground` なので、MC-31 で背景の間も手順が進む（`MacHarnessRunner.cs`:38）。`background`・`front` は Dialog の項目で使っている命令をそのまま使える（`Drv`:233-238）
