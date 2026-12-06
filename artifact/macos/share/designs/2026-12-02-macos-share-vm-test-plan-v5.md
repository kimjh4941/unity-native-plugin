# macOS Share の VM のテストの項目の表 v5

**v4 からの変更（Share を C ABI `2.0.0` に移した段 3。[写し方の設計 v3](2026-12-02-macos-share-cabi-design-v3.md)）:** 1・2 章の `2.0.0` の列の「候補」は設計の決定で決まった。**全項目の `2.0.0` の `detail` の全文は 7 章**（ハーネスの `MacHarnessSteps.Share2.cs` の期待と同じ）。項目の前の「進行中の確かめ」は、`Sharing service unavailable: com.example.unknown.` の全文だけを「無し」とする。各手順の前に Player を前面に戻す。1.x の記録（5 章）はそのまま。

## 基本情報

| 項目 | 内容 |
|---|---|
| 対象 | `MacShareManager`（`Runtime/macOS/Share/MacShareManager.cs`）の `Share`・`ShareViaService` と、`ShareCompleted` イベント・呼び出しごとのコールバック |
| 目的 | macOS の C ABI `2.0.0` への移行（[artifact/topics/macos-c-abi-2](../../../topics/macos-c-abi-2/README.md)）の段 3-R。**1.x のまま 15 と 26 の VM で流して記録**し、段 3 で Share を移した後に同じ項目を流す |
| 実行 | `scripts/verify_unity_mac.sh --where vm|vm26 --steps …`。Player の手順が Manager を呼び、VM の中の手伝い役がピッカーを閉じる |
| 1.x の出どころ | 出荷物 `unity-mac-native-toolkit-1.3.0` は native-toolkit `8f06a8a1` から組まれた。`UnityMacPlugin/Share/UnityMacShareManager.swift`・`UnityMacShareJsonParser.swift`、`MacLibrary/Share/`（`MacShareManager.swift`、`Data/Converter/ShareItemConverter.swift`、`Domain/Error/ShareError.swift`、`Presentation/SharePickerPresenter.swift`） |
| `2.0.0` との差 | native-toolkit 第 2 部（`artifact/topics/macos-c-abi/designs/2026-11-29-macos-c-abi-c-abi-design-part2.md`）の 6.4・11.4・16 章、`dist/1.15.0/mac/include/NativeToolkitC/Share.h` |
| 手本 | iOS の Share の表（[artifact/ios/share/designs/2026-11-14-ios-share-ui-test-plan-v3.md](../../ios/share/designs/2026-11-14-ios-share-ui-test-plan-v3.md)） |
| レビュー | v1: [サブエージェント](../reviews/2026-12-02-macos-share-vm-test-plan-review-v1-subagent.md)（A1 3）、[Codex](../reviews/2026-12-02-macos-share-vm-test-plan-review-v1-codex.md)（A1 3。3 つとも重なる）。v2（差分）: [サブエージェント](../reviews/2026-12-02-macos-share-vm-test-plan-review-v2-subagent.md)（A1 2）、[Codex](../reviews/2026-12-02-macos-share-vm-test-plan-review-v2-codex.md)（A1 0）。v3（差分、サブエージェントだけ）: [サブエージェント](../reviews/2026-12-02-macos-share-vm-test-plan-review-v3-subagent.md)（A1 1）。**3 回で止めた**（任された判断。残った A1 の R3-1 は、MS-11e が 2 つの結果の順を記録しないことで、直し方が一つに決まり、VM の記録そのものが順を示す。v4 で直し、4 回目は回さない） |
| 1.x の既知の不具合との関係 | Share は静的な delegate と `MonoPInvokeCallback` を使う（`MacShareManager.cs` の `s_shareDelegate`）。Dialog の K-1（GC で結果が失われる）は無い。GC を止めずに流す |

**v1 からの変更（レビュー v1）:** 背景からの `ShareViaService`（MS-16。R-1、C-1）、文字列の配列の null の要素（MS-17・18。R-2、C-3）、結果を報告しないサービスの後に進行中が残るのは 1.x にもあること（3 章を直し、D-1 にした。R-3、C-2）を足した。ピッカーが出ないはずの項目は、手伝い役が `picker-absent` で「出ない」ことを確かめる形にした（R-4、C-7）。1.x と 2.0.0 で出るかが変わる項目は、Player が結果の有無で手伝い役への頼みを決める（R-5）。MS-11 は順を記録する（C-4）。`Share` と `ShareViaService` をまたぐ同時（MS-11b。C-5）、有効な項目と null の混在（MS-19。C-6）、ピッカーを出している間の `ShareViaService`（MS-11c。R-6）を足した。1.x の進行中は**プロセス全体**なので（R-9）、各項目の前にピッカーが無いことを確かめ、項目の順を決めた（4 章）。直さなかった指摘は 6 章。

**v2 からの変更（レビュー v2）:** 進行中の確かめと項目の変換の順が 1.x と `2.0.0` で逆なこと（D-1 を直し、D-3 と MS-11d を足した。R2-1）、`2.0.0` ではピッカーを出している間の Dialog が閉じるまで待つこと（D-4 と MS-11e。v2 の 6 章の R-8 の理由は誤り。R2-2）を足した。MS-19 の手伝い役を結果で分けた（R2-3、C2-1）。MS-11b は手伝い役の `picker-present` でピッカーが出ているのを確かめてから 2 つ目を呼ぶ（R2-4）。`<from>` の名前と、入口で断られる項目の一覧を直した（R2-5、R-10）。

**v3 からの変更（レビュー v3）:** MS-11e は 2 つの結果の順を記録する（R3-1）。項目の前の「残った進行中」の確かめを、名指しの無いサービスで行う形に直した（R3-2）。MS-11e の手伝い役は、アラートを先に閉じてからピッカーを閉じる（R3-3）。表の中に入っていた変更の段落を外に出した（R3-4）。

## 0. 移行の差分の一覧

| # | 中身 | 扱い |
|---|---|---|
| D-1 | 結果を報告しないサービスを選ぶと、1.x は continuation を持ったまま解放せず、以後の `Share`・`ShareViaService` は、項目の変換を通ったものが `A share operation is already in progress.` で失敗する（変換で失敗するものはその文。D-3）（`SharePickerPresenter.swift` の continuation。タイマーなし）。`2.0.0` も同じく進行中が残り、以後は受付の後の完了で `SHOW_FAILED`（19）。**振る舞いは同じで、番号と文が変わる** | VM で起こせる「報告しないサービス」が無い。既知の差分として写し方の設計に申し送る（レビュー v1 の R-3、C-2） |
| D-2 | 確かめの順: 1.x は項目を変換してから基点を探す（`ShareRepositoryImpl.swift` 29〜33 行）。`2.0.0` は前面を先に見る。背景で正しくない URL を渡すと、1.x は `Invalid URL`、`2.0.0` は `NOT_FOREGROUND` | MS-16b で記録する（R-7） |
| D-3 | 進行中の確かめの順: 1.x は項目の変換（`ShareRepositoryImpl.swift` 31〜32・38 行）の**後**に Presenter の進行中を見る（`SharePickerPresenter.swift` 77〜80・99〜102 行）。`2.0.0` は列に積む時に進行中を見て（`MacShareManager.swift` 245〜251 行）、変換は後。ピッカーを出している間に `Share("not a url")` を呼ぶと、1.x は `Invalid URL: not a url.`、`2.0.0` は `SHOW_FAILED` | MS-11d で記録する（R2-1） |
| D-4 | `2.0.0` は、ピッカーを出している間に求めた Dialog を、ピッカーが閉じるまで待たせる（`MacShareManager.swift` 22〜26 行。Share と Dialog が同じ列）。1.x の Dialog は `main.async` の中で直ちに `runModal`（`MacDialogManager.swift` 320・666 行） | MS-11e で 1.x を記録する。Dialog の表（v3）の 113 行の申し送りは、この項目で閉じる（R2-2） |

## 1. ピッカーと名指しのサービス

結果の書き方: Player の項目の `detail` に、受けたものを順に `[<from> success=<0|1> completed=<0|1> service=<値> error=<値>]` で並べる。`<from>` はイベント（`event`）か呼び出しごとのコールバック（`call`。1 つの項目で 2 つ以上呼ぶときは `call1`・`call2`、`call-share`・`call-service` のように呼び出しを書き分ける）。null は `<null>`。`service` はサービスの題（`NSSharingService.title`。VM の中のシステムのサービスの名前で、私物ではない）。`error` の中の container の道は `<data>` に置き換える。押した後 3 秒待って数える。

| ID | Player の呼び出し | 手伝い役 | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|---|
| MS-1 | `Share` 文字列 1 つ | `picker-escape` | `event` と `call` が 1 回ずつ（イベントが先）: `success=1 completed=0 service=<null>`（段 2 の実測） | 同じ | 15・26 |
| MS-2 | `Share` URL 1 つ（`https://example.com/ntk`） | 同じ | 同じ | 同じ | 15・26 |
| MS-3 | `Share` 文字列と URL | 同じ | 同じ | 同じ | 15・26 |
| MS-4 | `Share` 画像のファイル 1 つ（Player が `persistentDataPath` に小さな PNG を書いてから渡す） | 同じ | 同じ | 同じ | 15・26 |
| MS-5 | `Share` ファイル 1 つ（Player が書いたテキストのファイル） | 同じ | 同じ | 同じ | 15・26 |
| MS-6 | `Share` 有効でない URL だけ（`not a url`） | Player が結果を受けた後に `picker-absent`（ピッカーが出ないこと。R-4） | 1 回ずつ: `success=0 error=Invalid URL: not a url.`（`ShareItemConverter.swift` の `makeURL`。ピッカーは出ない） | 同じく失敗でピッカーなし。**既知の差分**: `INVALID_URI`（17）で、文に入力の URL を含まない | 15・26 |
| MS-7 | `Share` 文字列と有効でない URL | `picker-absent` | MS-6 と同じ（文字列があっても全体が失敗） | MS-6 と同じ | 15・26 |
| MS-8 | `Share` 無い画像のファイル（`<data>/missing.png`。`<data>` は Player の container の `persistentDataPath`） | `picker-absent` | 1 回ずつ: `success=0 error=Failed to load image at path: <data>/missing.png.` | **既知の差分の候補**: `IMAGE_LOAD_FAILED`（18）。文に道を含まない | 15・26 |
| MS-9 | `Share` 無いファイル（`<data>/missing.txt`） | `picker-absent` | 1 回ずつ: `success=0 error=File not found at path: <data>/missing.txt.` | **既知の差分の候補**: `FILE_NOT_FOUND`（9）。文に道を含まない | 15・26 |
| MS-10 | `Share` 文字列と、未知の `type`（`MacShareItem` の `type = "unknown"`） | Player が結果をまだ受けていなければ `picker-escape`、受けていれば `picker-absent`（1.x と 2.0.0 で出るかが変わる。R-5） | 記録する（パーサーは未知の type を黙って捨てる。`UnityMacShareJsonParser.swift` 17〜19・38〜46 行。文字列だけでピッカーが出て、閉じれば `success=1 completed=0`） | **既知の差分**: 捨てずに `INVALID_PARAMETER`（ピッカーなし）の見込み。C# で先に断るかは Share の写し方の設計で決める | 15・26 |
| MS-11 | `Share` を同じフレームで 2 回（文字列）。コールバックを `call1`・`call2` と書き分け、受けた**順**と、ピッカーを閉じる前に来たかを書く（C-4） | 出ているピッカーを閉じる。3 秒後に数える | 2 つ目は進行中の確かめで `success=0 error=A share operation is already in progress.` が、**ピッカーを閉じる前に** `event` → `call2` の順で 1 回ずつ。C# の `s_onShare` は後勝ちなので（`MacShareManager.cs` の「last-registered callback wins」）、閉じた結果は `event` にだけ来る（`call1` は 0 回、`event` は計 2 回） | **既知の差分の候補**: 呼び出しごとにちょうど 1 回（2 つ目は受付の後の完了で `SHOW_FAILED` 19。6.4 の「同時の 2 つ目」）。C# が呼び出しごとにコールバックを持てば `call1`・`call2` が 1 回ずつ | 15・26 |
| MS-12 | 手伝い役が Player を背景にした後（`background`）、`Share` 文字列 | 3 秒後、Player が結果をまだ受けていなければ `front` して `picker-escape`、受けていれば `front` して `picker-absent`（R-5。どちらでも必ず `front`） | 記録する（1.x は `NSApp.keyWindow ?? mainWindow` の contentView を基点にする。`SharePickerPresenter.swift` 141 行。背景でも mainWindow が残ればピッカーが出る見込み。無ければ `No key window available to anchor the sharing picker.`） | **既知の差分**: `NOT_FOREGROUND`（6）で 1 回、ピッカーなし | 15・26 |
| MS-13 | `ShareViaService("com.example.unknown", 文字列)` | `picker-absent` | 1 回ずつ: `success=0 error=Sharing service unavailable: com.example.unknown.` | **既知の差分の候補**: 完了で `NO_SHARE_TARGET`（8）。文に名前を含まない見込み | 15・26 |
| MS-14 | `Share` 文字列、ピッカーで「コピー」を選ぶ（**命令を足す**: `picker-choose-copy`。26 のピッカーにだけある。native-toolkit `CApiApp.swift` 731〜786 行を写す） | 「コピー」を押す | 記録する（`success=1 completed=1 service=Copy` の見込み。VM の一般のクリップボードに書く） | 同じ（`_completed` 1、`_service_name`） | 26 だけ |
| MS-15 | MS-1 の後、続けてもう一度 `Share` 文字列（前の共有の完了の後） | `picker-escape` | 1 回ずつ、MS-1 と同じ（Escape で閉じれば進行中は解ける） | 同じ | 15・26 |
| MS-11b | `Share` を呼び、手伝い役がピッカーが出ていることを確かめてから（**命令を足す**: `picker-present`。読むだけ）、`ShareViaService("com.example.unknown", 文字列)`。コールバックを `call-share`・`call-service` と書き分け、`event` も数える | `picker-present`、結果を見てから `picker-escape` | 記録する: 名指しも同じ Presenter の進行中の確かめを通るので `call-service` が `already in progress` の失敗、`Share` のコールバック（`s_onShare`）は消えずに閉じた結果を受ける見込み（C# の保存先は別。`MacShareManager.cs` 74〜77 行） | 名指しも受付の後の完了で `SHOW_FAILED`（6.4 の「同時の 2 つ目」）。各コールバック 1 回 | 15・26 |
| MS-11c | `Share` のピッカーを出したまま、`Share(null)` | 結果を見てから `picker-escape` | 記録する（`Share(null)` は C# の確かめで失敗を積み、`s_onShare` を取って消す。閉じた結果は `event` にだけ来る見込み） | 呼び出しごとに 1 回（C# が呼び出しごとにコールバックを持てば） | 15・26 |
| MS-11d | `Share` のピッカーを出したまま（`picker-present` で確かめる）、`Share("not a url")`。`call1`・`call2` | `picker-present`、結果を見てから `picker-escape` | 記録する: `call2` が `Invalid URL: not a url.`（変換が先。D-3）、閉じた結果は `event` にだけ（`s_onShare` の後勝ち） | **既知の差分**: 2 つ目は `SHOW_FAILED`（19。進行中の確かめが先）。C# が呼び出しごとにコールバックを持てば各 1 回 | 15・26 |
| MS-11e | `Share` のピッカーを出したまま（`picker-present`）、Player が `MacDialogManager.ShowDialog`（本文 `NTK MS-11e`、ボタン `OK`。1.x では GC を止める: Dialog の K-1）。**Share の結果と Dialog の結果の順**を `detail` に書く | 3 秒後、アラートが出ていれば（`alert-absent 500 <本文>` が失敗）先に `alert-tap … OK`、それから `picker-escape` して `picker-absent`。アラートが出ていなければ `picker-escape`、`picker-absent`、アラートが出たら `alert-tap … OK`（R3-3） | アラートはピッカーを出したまま出る（D-4）。1.x のアラートは `main.async` の中の `runModal` なので、閉じるまで main の仕事が進まず、**Dialog の結果 → Share の結果**の順（`MacDialogManager.swift` 320〜337・666 行、Share の完了は `Task { @MainActor }`。Dialog の表の D-2 と同じ。R3-1） | **既知の差分**: アラートはピッカーを閉じるまで出ず、**Share の結果 → Dialog の結果**の順（D-4。HEAD の `MacDialogManager.swift` 15〜20 行、`MacShareManager.swift` 22〜26 行）。Share を移した後に流す | 15・26 |
| MS-16 | 手伝い役が Player を背景にした後、`ShareViaService("com.example.unknown", 文字列)` | 3 秒後に `front`、`picker-absent` | 1 回ずつ `success=0 error=Sharing service unavailable: com.example.unknown.`（名指しは前面も基点も見ない。`SharePickerPresenter.swift` 95〜118 行） | **既知の差分**: `NOT_FOREGROUND`（6）。名前を探す前に前面を見る（MP2-20、HEAD の `ShareRepositoryImpl.swift` 75〜85 行。R-1、C-1、R2-6） | 15・26 |
| MS-16b | 背景で `Share` 有効でない URL だけ | 3 秒後に `front`、`picker-absent` | 1 回ずつ `error=Invalid URL: not a url.`（変換が先。D-2） | **既知の差分**: `NOT_FOREGROUND`（前面が先） | 15・26 |
| MS-17 | `Share` 文字列、`excludedServiceTitles = [null]` | 結果がまだなら `picker-escape`、あれば `picker-absent` | ピッカーが出て、閉じれば `success=1 completed=0`（ビルダーは null をそのまま JSON に書き、パーサーの `as? [String] ?? []` が一覧をまるごと捨てる。R-2、C-3） | **既知の差分**: 入口で `INVALID_PARAMETER`（配列の NULL 要素。`CApiString.requiredArray`）。C# で先に断るか、null を除くかを写し方の設計で決める | 15・26 |
| MS-18 | `ShareViaService("com.example.unknown", 文字列)`、`recipients = [null]` | `picker-absent` | 1 回ずつ `Sharing service unavailable: com.example.unknown.`（受け手の一覧は捨てられ、名前で失敗） | **既知の差分の候補**: 入口で `INVALID_PARAMETER`（名前を探す前） | 15・26 |
| MS-19 | `Share` に `[文字列, null, value が null の文字列]` | Player が結果をまだ受けていなければ `picker-escape`、受けていれば `picker-absent`（R2-3、C2-1） | ピッカーが出て、閉じれば `success=1 completed=0`（null の項目は C# のビルダーが、`value` が null の項目はパーサーが捨て、有効な文字列だけが残る。`MacShareJsonBuilder.cs` 31〜46 行。C-6） | **既知の差分の候補**: 入口で `INVALID_PARAMETER`。写し方の設計で決める | 15・26 |

## 2. 画面を出さない項目

| ID | 呼ぶもの | 1.x の予想 | `2.0.0` の期待 |
|---|---|---|---|
| MS-20 | `Share(null)` | 同じ呼び出しの中で失敗を積み、次のフレームで `event`・`call` が 1 回ずつ `success=0 error=No shareable items were provided.` | 同じ（C# の確かめを保つ） |
| MS-21 | `Share` 項目 0 | 同じ | 同じ |
| MS-22 | `ShareViaService("", 文字列)` | 1 回ずつ `error=Sharing service name must not be empty.` | 同じ（C は入口で `INVALID_PARAMETER`。C# の確かめを保つ） |
| MS-23 | `Share` 未知の `type` の項目だけ | 記録する（パーサーが捨てて項目が無くなり、`No shareable items were provided.` の見込み） | **既知の差分**: `INVALID_PARAMETER` の見込み。写し方の設計で決める |
| MS-24 | `Share` `value` が null の文字列の項目だけ | 記録する（パーサーが捨てて `No shareable items were provided.` の見込み） | **既知の差分**: `INVALID_PARAMETER`（`value` は必須） |
| MS-25 | `Share` 項目の配列が `[null]` | 記録する（C# の長さの確かめは通り、`MacShareJsonBuilder` の扱いとパーサーで決まる） | 記録して、写し方の設計で決める |
| MS-26 | `ShareViaService` を名前 null で | 記録する（`IsNullOrEmpty` で `Sharing service name must not be empty.` の見込み） | 同じ |

## 3. 確かめないもの

| もの | 理由 |
|---|---|
| `excludedServiceTitles` でサービスが消えること | ピッカーの中のサービスの一覧を手伝い役が読まない（native-toolkit の手伝い役も読まない）。`2.0.0` の写しは C の構造体の欄を単体の試しで確かめる。null の要素の差は MS-17 で結果から見る |
| `recipients`・`subject`（名指しのサービス） | 名指しで実在のサービス（メールなど）を開くと、VM の中で別のアプリが起きる。MS-13 の「無いサービス」だけ流す |
| 結果を報告しないサービスの後に進行中が残ること（D-1） | 1.x にもある（v1 の「1.x に無い」は誤り。R-3、C-2）。VM で起こせる、結果を報告しないサービスが無い |
| サンプルの画面 | 段 4 |

## 4. 実装の作業

- **1.x の進行中はプロセス全体**（Presenter の continuation。R-9）。どこかでピッカーが閉じられず残ると、後の項目がすべて `already in progress` になる。各項目の前に Player が `picker-absent` を頼み、ピッカーが無いことを確かめてから呼ぶ。MS-14（コピー、26 だけ）は最後に流す
- 各項目の前の確かめは `picker-absent` だけでは足りない（ピッカーの無い進行中を見られない）。項目の前に `ShareViaService("com.example.unknown", 文字列)` を呼び、`Sharing service unavailable`（1.x）か `NO_SHARE_TARGET`（2.0.0）が来れば進行中は無い。`already in progress`（1.x）か `SHOW_FAILED`（2.0.0）なら残った進行中とみなして回を止める。この確かめの結果は項目の数に入れない（R3-2）。`picker-absent` が失敗した時は、手伝い役が Escape で閉じてから次へ
- 2.0.0 で入口で断られる項目（MS-10・17・18・19・23・24・25 の候補。MS-23・24・25 は `EMPTY_CONTENT` もありうる。R3-6）では、C は完了を呼ばない。`event`・`call` の数は C# の包みが決める（R-10）。期待の数は写し方の設計で書く
- 手伝い役に `picker-choose-copy`（26 だけ。押す前の題の確かめも写す）と `picker-present`（読むだけ）を足す
- Player の手順に MS-1〜26 を足す。画像とファイルは Player が自分の container に書く（ホストは作らない）
- 1.x の記録は、15 と 26 で 1 回ずつ流した `detail` を 5 章に写す

## 5. 1.x の記録

2026-12-02、1.x（`unity-mac-native-toolkit-1.3.0`、Unity 6000.4.2f1、Mono）。15.8.3（`S15`）と 26.6.2（`S26`）で**全項目が同じ結果**（MS-14 は 26 だけ）。`event` と `call` は、書いていなければどちらも 1 回で、イベントが先。予想と違ったものは **太字**。

| ID | 15・26 | 予想との照らし |
|---|---|---|
| MS-1〜5 | `success=1 completed=0 service=<null>` | 予想どおり |
| MS-6・7 | `success=0 error=Invalid URL: not a url.`、ピッカーなし | 予想どおり |
| MS-8 | `error=Failed to load image at path: <data>/missing.png.` | 予想どおり |
| MS-9 | `error=File not found at path: <data>/missing.txt.` | 予想どおり |
| MS-10 | ピッカーが出て、閉じれば `success=1 completed=0`（未知の type は捨てられる） | 予想どおり |
| MS-11 | 閉じる前に `event` → `call2` の順で `A share operation is already in progress.`、閉じた結果は `event` だけ（`call1` 0 回） | 予想どおり |
| MS-11b | `call-service` が `already in progress`、閉じた結果は `call-share` と `event` に | 予想どおり（保存先が別） |
| MS-11c | `call2` が `No shareable items were provided.`、閉じた結果は `event` だけ | 予想どおり（後勝ち） |
| MS-11d | `call2` が `Invalid URL: not a url.`（変換が先。D-3） | 予想どおり |
| MS-11e | **アラートはピッカーを出したまま出て、出たときにピッカーは閉じる**: `dialog` の結果（`title=OK`）→ `share` の結果（`success=1 completed=0`）の順。手伝い役の `picker-escape` は閉じた後で見つからず（記録の手順の不足。結果は取れた） | 順は予想どおり（D-4）。ピッカーがアラートで閉じることは予想していなかった |
| MS-12 | `success=0 error=No key window available to anchor the sharing picker.`、ピッカーなし | 予想の 2 つの候補のうち、基点が無い方 |
| MS-13 | `error=Sharing service unavailable: com.example.unknown.` | 予想どおり |
| MS-14（26） | `success=1 completed=1 service=Copy` | 予想どおり |
| MS-15 | MS-1 と同じ | 予想どおり |
| MS-16 | 背景でも `Sharing service unavailable: com.example.unknown.` | 予想どおり（前面を見ない） |
| MS-16b | 背景でも `Invalid URL: not a url.` | 予想どおり（D-2） |
| MS-17 | ピッカーが出て、閉じれば `completed=0`（除く一覧はまるごと捨てられる） | 予想どおり |
| MS-18 | `Sharing service unavailable: com.example.unknown.` | 予想どおり |
| MS-19 | ピッカーが出て、閉じれば `completed=0`（有効な文字列だけ残る） | 予想どおり |
| MS-20・21・23・24・25 | `No shareable items were provided.` | 予想どおり（MS-23〜25 の記録も同じ文） |
| MS-22・26 | `Sharing service name must not be empty.` | 予想どおり |

## 6. レビュー v1 で直さなかったもの

| 指摘 | 区分 | 理由 | どこで扱うか |
|---|---|---|---|
| R-8 | B | v3 で D-4 と MS-11e にした（v2 の理由は誤り。R2-2） | - |
| R-11〜17 の一部（C） | C | 書き方の直しは v2 で済ませた範囲（MS-13 の 1 章のまま、出典の行）以外は、記録の時に直す | 5 章を埋める時 |

## 7. `2.0.0` の期待（全文）と記録

`2.0.0` の列の決定（[設計 v3](2026-12-02-macos-share-cabi-design-v3.md) の 3 章）:

- 1.x と同じ全文: MS-1〜5、10、12、13、14、15、17〜26（整えは 1.x と同じ。D-2・D-3）
- 既知の差分: MS-6〜9（文から入力の値と道を除いた）、MS-11・11b・11d（2 つ目は `SHOW_FAILED` の文。呼び出しごとにちょうど 1 回で、1 つ目の受け手にも閉じた結果が届く）、MS-11c（C# の確かめの失敗に加え、1 つ目の受け手に閉じた結果）、MS-11e（アラートはピッカーが閉じるまで出ない。Share → Dialog の順）、MS-16（名指しも前面を見る）、MS-16b（前面が先）

期待の全文（`閉` は `success=1 completed=0 service=<null> error=<null>]`、`両(x)` は `[event x [call x`、`失(m)` は `success=0 completed=0 service=<null> error=m]`、`進` は `A share operation is already in progress, or the sharing picker could not be shown.`）:

| ID | 期待 |
|---|---|
| MS-1〜5・15 | `両(閉)` |
| MS-6・7 | `両(失(Invalid URL.))` |
| MS-8 | `両(失(Failed to load image.))` |
| MS-9 | `両(失(File not found.))` |
| MS-10・17・19 | `picker=expected-shown 両(閉)` |
| MS-11 | `[event 失(進) [call2 失(進) picker-closing [event 閉 [call1 閉` |
| MS-11b | `[event 失(進) [call-service 失(進) picker-closing [event 閉 [call-share 閉` |
| MS-11c | `[event 失(No shareable items were provided.) [call2 失(…同じ) picker-closing [event 閉 [call-share 閉` |
| MS-11d | `[event 失(進) [call2 失(進) picker-closing [event 閉 [call-share 閉` |
| MS-11e | 記録（15: `alert-while-picker=absent [share 閉 dialog[title=OK index=0 … success=1 error=<null>]`） |
| MS-12・16b | `両(失(No key window available to anchor the sharing picker.))` |
| MS-13・18 | `両(失(Sharing service unavailable: com.example.unknown.))` |
| MS-14（26） | `両(success=1 completed=1 service=Copy error=<null>])` |
| MS-16 | `両(失(The app is not in the foreground.))` |
| MS-20・21・23・24・25 | `両(失(No shareable items were provided.))` |
| MS-22・26 | `両(失(Sharing service name must not be empty.))` |

記録（2026-12-02、dist `31514fd5`、Unity 6000.4.2f1）: 15 の Mono・IL2CPP（80 項目）、26 の Mono・IL2CPP（MS-14 を含む 81 項目）の 4 回とも、Share の全項目が期待の全文と一致した。MS-11e は 4 回とも `alert-while-picker=absent`、Share → Dialog の順。
