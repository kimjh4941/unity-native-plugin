# macOS Share の VM のテストの項目の表 v1 のレビュー v1（サブエージェント）

- 記録日: 2026-12-02
- 対象: [../designs/2026-12-02-macos-share-vm-test-plan-v1.md](../designs/2026-12-02-macos-share-vm-test-plan-v1.md)（以下「表」）
- レビュアー: サブエージェント（general-purpose）。ファイルを読み、git と grep を使っただけ。Unity・xcodebuild・tart・ssh・アプリは動かしていない
- 区分: A1 = 表が 1.x を誤って記録するか、1.x と `2.0.0` の差分を見落とす具体的な道筋があり、一次ソースの根拠があり、予定の回では見つからない。A2 = 予定の回で見つかる具体的な問題。B = 網羅・契約の抜け。C = 書き方

## 0. 根拠の略号

| 略号 | 中身 |
|---|---|
| `C#` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Share/MacShareManager.cs` |
| `JB` | 同じフォルダーの `MacShareJsonBuilder.cs` |
| `Disp` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/Common/UnityMainThreadDispatcher.cs` |
| `Parser`・`UMSM`・`Br` | native-toolkit `git show 8f06a8a1:mac/UnityMacPlugin/UnityMacPlugin/Share/` の `UnityMacShareJsonParser.swift`・`UnityMacShareManager.swift`・`UnityMacShareManagerBridge.m` |
| `ML-Mgr`・`ML-Conv`・`ML-Repo`・`ML-UC`・`ML-Err`・`ML-Pres` | 同じコミットの `mac/MacLibrary/MacLibrary/Share/` の `MacShareManager.swift`・`Data/Converter/ShareItemConverter.swift`・`Data/Repository/ShareRepositoryImpl.swift`・`Application/UseCase/ShareUseCases.swift`・`Domain/Error/ShareError.swift`・`Presentation/SharePickerPresenter.swift` |
| `ML2-Mgr`・`ML2-Repo` | native-toolkit HEAD（`d600b523`）の `mac/MacLibrary/MacLibrary/Share/MacShareManager.swift`・`Data/Repository/ShareRepositoryImpl.swift`（`2.0.0`） |
| `CApi-Recv`・`CApi-Map`・`CApiStr` | native-toolkit HEAD の `mac/MacLibraryCApi/MacLibraryCApi/Share/ShareReceiver.swift`・`Share/ShareMapping.swift`・`Common/CApiString.swift` |
| `H` | native-toolkit `dist/1.15.0/mac/include/NativeToolkitC/Share.h` |
| `P1`・`P2` | native-toolkit `artifact/topics/macos-c-abi/designs/2026-11-30-…-part1.md`・`2026-11-29-…-part2.md` |
| `SUI`・`Drv` | `Tools~/MacUiTests/NtkMacUiTests/SystemUI.swift`・`DriverUITests.swift` |
| `Steps` | `Assets/NativeToolkitMacHarness/Runtime/MacHarnessSteps.cs` |
| `S2` | `artifact/topics/macos-c-abi-2/results/2026-12-02-macos-vm-harness-stage2-result-v1.md` |
| `DT3` | `artifact/macos/dialog/designs/2026-12-02-macos-dialog-vm-test-plan-v3.md` |
| `iOS3` | `artifact/ios/share/designs/2026-11-14-ios-share-ui-test-plan-v3.md` |

## 1. 指摘

| ID | 観点 | 区分 | 該当の ID | 内容 | 根拠 file:line | 直し方の案 |
|---|---|---|---|---|---|---|
| R-1 | (3) 抜け | A1 | MS-12・MS-13（項目が無い） | **名指しのサービスを背景から呼ぶ項目が無い**。1.x の `performService` は前面も基点も見ない（busy の確かめ → `NSSharingService(named:)` → `canPerform` だけ）ので、背景で `ShareViaService("com.example.unknown", 文字列)` は `Sharing service unavailable: com.example.unknown.` で 1 回。`2.0.0` は名指しもピッカーと同じ規則（MP2-20）で `.foreground` を渡し、前面の確かめが項目の変換と名前の解決より先なので `NOT_FOREGROUND`（6）で 1 回。表は MS-12（ピッカー）でだけ背景を流し、名指しの差は回で見つからない。native-toolkit の 12 章も「名指しのサービスを後ろから呼んで `NOT_FOREGROUND`」を確かめの対象にしている | `ML-Pres`:95-118、`ML-UC`:47-56、`H`:128-137（「with the same rules as ntk_share_content_async」）、`CApi-Recv`:27-28, 106、`ML2-Repo`:75-85、`P2` MP2-20（47 行）・12 章（651 行） | MS-12b を足す: `background` の後に `ShareViaService("com.example.unknown", 文字列)`。名前を知らないサービスなので何も開かない。手伝い役は 3 秒後に必ず `front`。1.x の予想は上の文、`2.0.0` は **既知の差分** `NOT_FOREGROUND`（6）。基本情報の `2.0.0` との差に MP2-20 と 8.3 の OP-43 の行を足す |
| R-2 | (3) 抜け | A1 | 3 章「`excludedServiceTitles`」「`recipients`・`subject`」 | **配列の null 要素で 1.x は黙って全体を捨て、`2.0.0` は入口で断る**。`JB` は `excludedServiceTitles`・`recipients` の null 要素を `null` のまま JSON に書き、`Parser` は `as? [String] ?? []` に失敗して**一覧をまるごと捨てる**（除くものなし・宛先なしで進む。ピッカーは出る）。`2.0.0` の C の受け口は配列の `NULL` 要素を `INVALID_PARAMETER`（入口の戻り値、ピッカーなし）。3 章の除外の理由（ピッカーの中を読まない・実在のサービスを開かない）はこの場合に当たらない: 結果の数と成否だけで見分けられる。手本の iOS の表は同じ道を SH-17 で項目にしている | `JB`:51-64、`Parser`:50-52、`CApi-Map`:68-70, 82、`CApiStr`:34-36, 55-56、`iOS3`:43 | 2 つ足す。(a) MS-27: `Share` 文字列、`excludedServiceTitles = [null, "Copy"]`、手伝い役 `picker-escape`。1.x は `success=1 completed=0 service=<null>` で 1 回ずつの見込み（除く一覧が消える）、`2.0.0` は **既知の差分** `INVALID_PARAMETER`（ピッカーなし。C# で先に断るかは写し方の設計で決める）。(b) MS-28: `ShareViaService("com.example.unknown", 文字列, recipients = [null])`。何も開かない。1.x は `Sharing service unavailable: com.example.unknown.`、`2.0.0` は名前の解決より前に `INVALID_PARAMETER`。3 章の理由に「null 要素は MS-27・28 で流す」と書く |
| R-3 | (1) 1.x | A1 | 3 章「結果を報告しないサービスの後の `SHOW_FAILED`」、MS-15 の `2.0.0` の列 | 「**1.x に無い**」は誤り。1.x の presenter は 1 つの `continuation` を持ち、サービスを選ぶと `didChoose` は何もせず返り、`didShareItems`・`didFailToShareItems` が来るまで `continuation` を空けない。時間の見張りも無いので、結果を報告しないサービスの後は、以後の `Share`・`ShareViaService` がすべて `A share operation is already in progress.` で断られる（プロセスの寿命まで）。違うのは知らせ方（1.x は文言、`2.0.0` は `SHOW_FAILED`）だけで、振る舞いは同じ。このまま 5 章や写し方の設計に「`2.0.0` で増えた振る舞い」として渡ると、移行の差分の一覧を誤る（回では流さないので見つからない） | `ML-Pres`:77-80, 99-102, 131-135, 172-178, 189-202、`ML-Err`:69-70、`ML-Mgr`:99-107、`H`:123-125 | 3 章の行を「1.x も同じ（以後 `A share operation is already in progress.`）。`2.0.0` は `SHOW_FAILED` に変わるだけ。VM に結果を報告しないサービスが無い（`P1` 45 行: 26 の Mail と Copy は報告した）ので流さない」に直す。MS-15 の `2.0.0` の列の括弧も同じ趣旨に |
| R-4 | (4) 流せるか | A2 | MS-6〜9（MS-7・8・9 は「同じ」） | 手伝い役の「ピッカーが出れば閉じる」に当たる命令が無い。`picker-escape` は「ちょうど 1 つのピッカー」を 60 秒待ち、出なければ失敗する。予想は「ピッカーは出ない」なので、`picker-escape` を送れば毎回 60 秒止まって `fail` になる。最初の回で見つかる | `Drv`:224-229、`SUI`:443-472 | 手伝い役を「Player が結果を受けてから `picker-absent`」に直す（`picker-absent` は無いことを読むだけ）。`picker-absent` が失敗したら後片付けに `front` と `picker-escape` を送る、と 1 章の頭に書く |
| R-5 | (4) 流せるか | A2 | MS-10・MS-12（`2.0.0` の回） | 1.x と `2.0.0` でピッカーが出る・出ないが変わる項目なのに、手伝い役の列が 1 つ。MS-10 は 1.x で出る（`picker-escape`）が `2.0.0` では出ない見込みで、同じ命令だと `2.0.0` の回で 60 秒止まって失敗する。MS-12 も同じ（「ピッカーがあれば」を手伝い役は判定できない。判定できるのは Player の側で、結果が来たかどうか） | `Drv`:224-229、表 30・32 行 | 手伝い役の列を「Player が 3 秒待って結果が来ていなければ `front` → `picker-escape`、来ていれば `front` → `picker-absent`」の形にし、1.x と `2.0.0` の両方で同じ手順で流せるようにする（MS-12 は既にこの形に近いので、判定する側を Player と書く） |
| R-6 | (3) 抜け | B | MS-11 | 同時の 2 つ目は「ピッカー × ピッカー」だけ。(a) ピッカーを出している間の `ShareViaService` は、1.x では presenter の `continuation` が 1 つなので `A share operation is already in progress.`（C# の per-call の欄は `s_onShare` と `s_onShareViaService` で別なので、`call` の数え方が MS-11 と違う）、`2.0.0` は「ピッカーでも名指しでも」`SHOW_FAILED`。(b) ピッカーを出している間の `Share(null, cb2)` は、1.x では C# の確かめの失敗が `s_onShare` を取り（`cb2` に失敗）、閉じた結果はイベントだけ（`cb1` 0 回）。`2.0.0` は `EMPTY_CONTENT`（入口）で、`cb1` に閉じた結果が来る見込み | `ML-Pres`:77-80, 99-102、`C#`:76-77, 124-129, 224-230、`P2` 6.4（311 行）、`H`:99, 128-131 | MS-11b（ピッカーの間に `ShareViaService("com.example.unknown", 文字列)`）と MS-11c（ピッカーの間に `Share(null)`）を足す。数え方は MS-11 と同じ集合で |
| R-7 | (3) 抜け | B | MS-6〜9・MS-12 | **確かめの順の差**。1.x は項目の変換（URL・画像・ファイル）が基点の解決より先、`2.0.0` は前面・基点が先。背景で `not a url` を渡すと 1.x は `Invalid URL: not a url.`、`2.0.0` は `NOT_FOREGROUND` | `ML-Repo`:31-33 と `ML-Pres`:81-84、`ML2-Repo`:46-53 | MS-12 の変形（背景で `Share` に `not a url`）を 1 行足すか、5 章の記録の注に「順が入れ替わる」と書いて写し方の設計に渡す |
| R-8 | (3) 抜け | B | 全体 | Share と Dialog の重なりを決めていない。`2.0.0` のピッカーはライブラリの表示の列で Dialog の後に待ち、Dialog はピッカーが閉じるまで待つ。アプリのモーダルの window が開いていれば `SHOW_FAILED`。1.x にこの列は無い。Dialog の表 v3 は「他の機能での待ちの影響」を「Share の表で決める」と渡している | `DT3`:113、`H`:128-129、`ML2-Mgr`:22-32、`P1` MP1-15（153 行） | 1 項目足す（同じフレームで `ShowDialog` → `Share`、`alert-tap` の後に `picker-escape`。順を記録）か、3 章に「流さない」と理由を書いて Dialog の表の渡しを閉じる |
| R-9 | (4) 流せるか | B | MS-14・MS-12・全体の並び | 1.x の進行中の確かめは `MacShareManager.shared` の 1 つの presenter で、プロセス全体に効く。MS-14（Copy の結果が 1.x の presenter に来るかは未確か）や MS-12（背景で出たピッカーが閉じられない）で 1 つ残ると、同じプロセスの以後の全項目が `A share operation is already in progress.` になり、記録が連鎖して壊れる。表は流す順を決めていない | `ML-Mgr`:54, 61-69、`ML-Pres`:77-80、`P1` 45 行 | 4 章に順を書く: 画面を出さない 2 章を先、MS-14 はプロセスの最後。各項目の前に「進行中でない」ことの確かめ（`ShareViaService("com.example.unknown", …)` が `Sharing service unavailable` で返る）を置き、`already in progress` なら残りを止めて記録する |
| R-10 | (2) `2.0.0` | B | MS-10、MS-22〜26 | `2.0.0` の入口の拒否（`INVALID_PARAMETER`・`EMPTY_CONTENT`）は**戻り値だけでコールバックが来ない**。イベントと `call` が 1 回ずつ来るかは C# の写し方で決まるので、表の「同じ」「`INVALID_PARAMETER` の見込み」だけでは数を比べられない。MS-23 は C# が未知の type を捨てて渡せば `item_count` 0 で `EMPTY_CONTENT`（7）になり、`INVALID_PARAMETER` とは限らない（MS-25 の `[null]` も同じ） | `H`:32-35, 99, 131、`CApi-Map`:51-54, 99-110、表 44・46 行 | 2 章の頭に「`2.0.0` の入口の拒否も、C# がイベントと `call` を 1 回ずつにする（C# の確かめと同じ形）」と期待を書く。MS-23・25 の `2.0.0` の列を「`INVALID_PARAMETER`（種類を範囲外で渡す）か `EMPTY_CONTENT`（C# が捨てる）。写し方の設計で決める」に |
| R-11 | (1)(5) | C | MS-1 | 「（段 2 の実測）」は言い過ぎ。段 2 の手順 `share-picker-escape` はイベントを購読せず、`call` の数・`Completed`・`IsSuccess` しか見ていない。`event` が 1 回で先、`service=<null>` は実測ではなくコードからの予想（予想そのものは正しい: `didChoose(nil)` が `serviceName: nil`、`InvokeInOrder` がイベントを先に呼ぶ） | `Steps`:221-239、`S2`:17、`ML-Pres`:172-178、`C#`:248-259 | 「段 2 の実測（`call` 1 回・`completed=0`）とコード（`event` が先、`service` は null）」に直す |
| R-12 | (1) 1.x | C | MS-11 | 1.x の予想に文言の全文とイベントの数が無い。コードから決まる: `event` 2 回（失敗と閉じた結果）、`call2` 1 回 `success=0 error=A share operation is already in progress.`、`call1` 0 回。2 つの `Task { @MainActor }` のどちらが先に presenter に着いても、先に届くのは断りの失敗なので数は変わらない | `ML-Err`:69-70、`ML-Mgr`:99-107、`ML-Pres`:77-80、`C#`:124, 224-230 | 予想を上の形で全文に。「`alreadyInProgress` の失敗の見込み」を文言に置き換える |
| R-13 | (1) 1.x | C | MS-25 | 「記録する」のままだが 1.x は決まる: `JB` が null 要素を飛ばして `{"items":[]}`、`Parser` は空の配列を受け、`ML-UC` が `noValidItems` を投げて、次のフレーム以降に `event`・`call` 1 回ずつ `success=0 error=No shareable items were provided.`（C# の確かめと同じ文言だが、ネイティブから来る） | `JB`:31-40、`Parser`:31, 37、`ML-UC`:24-26、`ML-Err`:57-58 | 予想を書き、「記録して確かめる」にする |
| R-14 | (5) | C | 1 章の頭（17 行） | (a) 「container の道」は誤解を招く。Player はサンドボックスではなく、置き換えるのは `Application.persistentDataPath`（iOS の表はそう書いている）。4 章の「自分の container」も同じ。(b) MS-6 などの短い形（`success=0 error=…`）で省いた欄（`completed=0 service=<null>`）を省略と書いていない。(c) `<from>` は `event`・`call` と定義しているが MS-11 は `call1`・`call2` を使う | 表 17・61 行、`iOS3`:22 | (a) 「`persistentDataPath` を `<data>` に」、(b) 「失敗では `completed=0 service=<null>` を省く」、(c) `<from>` に `call1`・`call2` を足す |
| R-15 | (5) | C | 基本情報（10・11 行） | 1.x の出どころに、予想の根拠になるファイルが抜けている: `ShareRepositoryImpl.swift`（変換が基点より先。R-7）、`ShareUseCases.swift`（MS-23〜25 の `noValidItems`）、`UnityMacShareManagerBridge.m`。`2.0.0` との差は 8.3（OP-42・43）と MP2-20（R-1）を挙げていない | 表 10・11 行、`P2` 47・423-424 行 | 足す |
| R-16 | (4)(5) | C | MS-14 | `picker-choose-copy` を写す元は `CApiApp.swift` の `copy(_:)`（750〜768 行あたり）だが、「コピー」の題の一覧 `CApiSystemLabels.copy` と、失敗のときの `buttonsSeen`（題を出さない規則）も要る。`service=Copy` は VM の言語で変わる | native-toolkit `mac/MacLibraryCApiUITests/Support/CApiApp.swift`:750-786 | 「`CApiSystemLabels.copy`・`serviceTitles` も写す」と書き、`service` は「`Copy` か VM の言語の題」とする |
| R-17 | (5) | C | MS-13 | 手伝い役が「なし」で画面を出さないのに 1 章にある | 表 33 行 | 2 章へ移す（R-1 の MS-12b も背景の操作以外は同じ扱い） |

## 2. 確かめて問題が無かったもの

- MS-1〜5 の 1.x の予想: Escape で `didChoose(nil)` → `completed: false, serviceName: nil` の成功（`ML-Pres`:172-178、`ML-Mgr`:101-102）。イベントが先で `call` が後（`C#`:248-259）。`service` の null は `Br`:30 の `UTF8String` の nil から
- MS-6〜9 の文言の全文: `Invalid URL: not a url.`・`Failed to load image at path: ….`・`File not found at path: ….`（`ML-Err`:59-64）。`makeURL` は元の文字列で投げる（`ML-Conv`:49-66）。変換が presenter より前なのでピッカーは出ない（`ML-Repo`:31-33）。MS-7 は `items.map` の `try` で全体が失敗（`ML-Conv`:23-26）
- MS-10 の行番号（`Parser`:17-19, 38-46）と、未知の type を捨てて文字列だけが残ること
- MS-11 の後勝ちの分析: `s_onShare` は呼び出しの頭で上書きされ、最初に届いた結果が取って消す（`C#`:76, 124, 224-230）。2 つ目は presenter の busy の確かめで断られる（`ML-Pres`:77-80。`continuation` は `withCheckedThrowingContinuation` の本体で同期に入るので、間に割り込めない）
- MS-12: `resolveAnchorView` は 141 行、文言は `ML-Err`:65-66。背景のコルーチンは `Application.runInBackground = true` で進む（`Assets/NativeToolkitMacHarness/Runtime/MacHarnessRunner.cs`:38）。`picker-escape` は前面を求めるので「先に `front`」は正しい（`SUI`:450-455）
- MS-13 の文言（`ML-Pres`:103-106、`ML-Err`:67-68）
- MS-20〜22・26 の C# の文言と、同じ呼び出しの中で積み次のフレーム以降に届くこと（`C#`:124-130, 168-174, 224-238、`Disp`:43-64）。ステップはコルーチンなので、ディスパッチャーの `Update` は次のフレーム
- MS-23・24 の 1.x: `Parser` が捨てて空の `items` になり、ネイティブの `noValidItems`（`Parser`:37-48、`ML-UC`:24-26）。`value` の null は `JB` が `"value":null` と書き、`as? String` で落ちる
- `2.0.0` の番号: `INVALID_URI` 17・`IMAGE_LOAD_FAILED` 18・`FILE_NOT_FOUND` 9・`NOT_FOREGROUND` 6・`NO_SHARE_TARGET` 8・`SHOW_FAILED` 19（`H`:51-73、`CApi-Map`:119-136、`P2` 11.4）。名前の空は入口の `INVALID_PARAMETER`（`CApi-Map`:91-95）、`value` の `NULL` も入口（`CApi-Map`:109）
- MS-11 の `2.0.0`: 2 つ目は戻り値 `NONE` で完了が `SHOW_FAILED`（`H`:128-131、`ML2-Mgr`:246-252）
- MS-14 の `2.0.0` と 26 の Copy: Mail と Copy は結果を報告した（`P1` 45 行、Swift の設計書 MM-6）
- 基本情報の K-1 の扱い: Share は静的な `readonly` の delegate と `MonoPInvokeCallback`（`C#`:69-71, 205-221）。GC を止めずに流してよい
- 出荷物と `8f06a8a1` の対応（`Plugins/macOS/VERSION.txt`:32-37）
