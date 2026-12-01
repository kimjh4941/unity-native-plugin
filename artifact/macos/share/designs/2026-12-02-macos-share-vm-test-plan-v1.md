# macOS Share の VM のテストの項目の表 v1

## 基本情報

| 項目 | 内容 |
|---|---|
| 対象 | `MacShareManager`（`Runtime/macOS/Share/MacShareManager.cs`）の `Share`・`ShareViaService` と、`ShareCompleted` イベント・呼び出しごとのコールバック |
| 目的 | macOS の C ABI `2.0.0` への移行（[artifact/topics/macos-c-abi-2](../../../topics/macos-c-abi-2/README.md)）の段 3-R。**1.x のまま 15 と 26 の VM で流して記録**し、段 3 で Share を移した後に同じ項目を流す |
| 実行 | `scripts/verify_unity_mac.sh --where vm|vm26 --steps …`。Player の手順が Manager を呼び、VM の中の手伝い役がピッカーを閉じる |
| 1.x の出どころ | 出荷物 `unity-mac-native-toolkit-1.3.0` は native-toolkit `8f06a8a1` から組まれた。`UnityMacPlugin/Share/UnityMacShareManager.swift`・`UnityMacShareJsonParser.swift`、`MacLibrary/Share/`（`MacShareManager.swift`、`Data/Converter/ShareItemConverter.swift`、`Domain/Error/ShareError.swift`、`Presentation/SharePickerPresenter.swift`） |
| `2.0.0` との差 | native-toolkit 第 2 部（`artifact/topics/macos-c-abi/designs/2026-11-29-macos-c-abi-c-abi-design-part2.md`）の 6.4・11.4・16 章、`dist/1.15.0/mac/include/NativeToolkitC/Share.h` |
| 手本 | iOS の Share の表（[artifact/ios/share/designs/2026-11-14-ios-share-ui-test-plan-v3.md](../../ios/share/designs/2026-11-14-ios-share-ui-test-plan-v3.md)） |
| 1.x の既知の不具合との関係 | Share は静的な delegate と `MonoPInvokeCallback` を使う（`MacShareManager.cs` の `s_shareDelegate`）。Dialog の K-1（GC で結果が失われる）は無い。GC を止めずに流す |

## 1. ピッカーと名指しのサービス

結果の書き方: Player の項目の `detail` に、受けたものを順に `[<from> success=<0|1> completed=<0|1> service=<値> error=<値>]` で並べる。`<from>` はイベント（`event`）か呼び出しごとのコールバック（`call`）。null は `<null>`。`service` はサービスの題（`NSSharingService.title`。VM の中のシステムのサービスの名前で、私物ではない）。`error` の中の container の道は `<data>` に置き換える。押した後 3 秒待って数える。

| ID | Player の呼び出し | 手伝い役 | 1.x の予想 | `2.0.0` の期待 | 流す |
|---|---|---|---|---|---|
| MS-1 | `Share` 文字列 1 つ | `picker-escape` | `event` と `call` が 1 回ずつ（イベントが先）: `success=1 completed=0 service=<null>`（段 2 の実測） | 同じ | 15・26 |
| MS-2 | `Share` URL 1 つ（`https://example.com/ntk`） | 同じ | 同じ | 同じ | 15・26 |
| MS-3 | `Share` 文字列と URL | 同じ | 同じ | 同じ | 15・26 |
| MS-4 | `Share` 画像のファイル 1 つ（Player が `persistentDataPath` に小さな PNG を書いてから渡す） | 同じ | 同じ | 同じ | 15・26 |
| MS-5 | `Share` ファイル 1 つ（Player が書いたテキストのファイル） | 同じ | 同じ | 同じ | 15・26 |
| MS-6 | `Share` 有効でない URL だけ（`not a url`） | ピッカーが出れば閉じる。3 秒後に数える | 1 回ずつ: `success=0 error=Invalid URL: not a url.`（`ShareItemConverter.swift` の `makeURL`。ピッカーは出ない） | 同じく失敗でピッカーなし。**既知の差分**: `INVALID_URI`（17）で、文に入力の URL を含まない | 15・26 |
| MS-7 | `Share` 文字列と有効でない URL | 同じ | MS-6 と同じ（文字列があっても全体が失敗） | MS-6 と同じ | 15・26 |
| MS-8 | `Share` 無い画像のファイル（`<data>/missing.png`） | 同じ | 1 回ずつ: `success=0 error=Failed to load image at path: <data>/missing.png.` | **既知の差分の候補**: `IMAGE_LOAD_FAILED`（18）。文に道を含まない | 15・26 |
| MS-9 | `Share` 無いファイル（`<data>/missing.txt`） | 同じ | 1 回ずつ: `success=0 error=File not found at path: <data>/missing.txt.` | **既知の差分の候補**: `FILE_NOT_FOUND`（9）。文に道を含まない | 15・26 |
| MS-10 | `Share` 文字列と、未知の `type`（`MacShareItem` の `type = "unknown"`） | ピッカーが出れば閉じる | 記録する（パーサーは未知の type を黙って捨てる。`UnityMacShareJsonParser.swift` 17〜19・38〜46 行。文字列だけでピッカーが出て、閉じれば `success=1 completed=0`） | **既知の差分**: 捨てずに `INVALID_PARAMETER`（ピッカーなし）の見込み。C# で先に断るかは Share の写し方の設計で決める | 15・26 |
| MS-11 | `Share` を同じフレームで 2 回（文字列）。コールバックを `call1`・`call2` と書き分ける | 出ているピッカーを閉じる。3 秒後に、`event`・`call1`・`call2` を数える（順でなく集合で） | 記録する: 2 つ目は `MacShareManager` の進行中の確かめで `alreadyInProgress` の失敗の見込み。C# の `s_onShare` は後勝ちなので（`MacShareManager.cs` の「last-registered callback wins」）、先に届いた失敗が `call2` を取り、閉じた結果は `event` にだけ来る見込み（`call1` は 0 回） | **既知の差分の候補**: 呼び出しごとにちょうど 1 回（2 つ目は受付の後の完了で `SHOW_FAILED` 19。6.4 の「同時の 2 つ目」）。C# が呼び出しごとにコールバックを持てば `call1`・`call2` が 1 回ずつ | 15・26 |
| MS-12 | 手伝い役が Player を背景にした後（`background`）、`Share` 文字列 | 3 秒後にピッカーがあれば `front` して閉じる。**無くても必ず `front`** | 記録する（1.x は `NSApp.keyWindow ?? mainWindow` の contentView を基点にする。`SharePickerPresenter.swift` 141 行。背景でも mainWindow が残ればピッカーが出る見込み。無ければ `No key window available to anchor the sharing picker.`） | **既知の差分**: `NOT_FOREGROUND`（6）で 1 回、ピッカーなし | 15・26 |
| MS-13 | `ShareViaService("com.example.unknown", 文字列)` | なし | 1 回ずつ: `success=0 error=Sharing service unavailable: com.example.unknown.` | **既知の差分の候補**: 完了で `NO_SHARE_TARGET`（8）。文に名前を含まない見込み | 15・26 |
| MS-14 | `Share` 文字列、ピッカーで「コピー」を選ぶ（**命令を足す**: `picker-choose-copy`。26 のピッカーにだけある。native-toolkit `CApiApp.swift` 731〜786 行を写す） | 「コピー」を押す | 記録する（`success=1 completed=1 service=Copy` の見込み。VM の一般のクリップボードに書く） | 同じ（`_completed` 1、`_service_name`） | 26 だけ |
| MS-15 | MS-1 の後、続けてもう一度 `Share` 文字列（前の共有の完了の後） | `picker-escape` | 1 回ずつ、MS-1 と同じ（前の共有が終われば次を受ける） | 同じ（結果を報告しないサービスの後は以後 `SHOW_FAILED` という 2.0.0 の規則〈MP1-15〉が、閉じた後には当たらないことの確かめ） | 15・26 |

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
| `excludedServiceTitles` でサービスが消えること | ピッカーの中のサービスの一覧を手伝い役が読まない（native-toolkit の手伝い役も読まない）。`2.0.0` の写しは C の構造体の欄を単体の試しで確かめる |
| `recipients`・`subject`（名指しのサービス） | 名指しで実在のサービス（メールなど）を開くと、VM の中で別のアプリが起きる。MS-13 の「無いサービス」だけ流す |
| 結果を報告しないサービスの後の `SHOW_FAILED`（MP1-15） | 1.x に無い。`2.0.0` の振る舞いとして写し方の設計で扱う |
| サンプルの画面 | 段 4 |

## 4. 実装の作業

- 手伝い役に `picker-choose-copy`（26 だけ）を足す
- Player の手順に MS-1〜26 を足す。画像とファイルは Player が自分の container に書く（ホストは作らない）
- 1.x の記録は、15 と 26 で 1 回ずつ流した `detail` を 5 章に写す

## 5. 1.x の記録

（段 3-R の VM の回で埋める）
