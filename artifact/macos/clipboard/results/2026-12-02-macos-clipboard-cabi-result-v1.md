# macOS Clipboard の C ABI `2.0.0` への移行の結果 v1

## 基本情報

| 項目 | 内容 |
|---|---|
| 設計 | [写し方の設計 v5](../designs/2026-12-02-macos-clipboard-cabi-design-v5.md)（レビュー 4 回で止めた） |
| 項目の表 | [v5](../designs/2026-12-02-macos-clipboard-vm-test-plan-v5.md)（9 章が `2.0.0` の期待の全文と記録） |
| native-toolkit | `dist/1.15.0/mac` `31514fd5` |
| 環境 | Unity 6000.4.2f1、Xcode 26.6、VM の macOS 15 と 26 |

## 1. 作ったもの

| もの | 中身 |
|---|---|
| `Runtime/macOS/Clipboard/MacClipboardCApi.cs`（新） | 定数、構造体 7（`StructLayoutTests.m` の大きさと位置）、コールバックの型 12、宣言 32（操作 14、受け手の外し、結果の読み 17）、D-3 のエラーの写しと固定の文言、D-4 の確かめ（1.x の `ClipboardTypeIdentifierValidator` を写した型の規則、項目の順の内容の確かめ、U+0000、間隔）、D-6 の組み立て（パターンは名前で引く表）、D-7 の結果（1.x の生の名前の順、絞らないときは全項目が一致） |
| `Runtime/macOS/Clipboard/MacClipboardNative.cs`（新） | D-10 の差し替えられる表（各操作の C の入口、受け手の足し・外し、再開始の内部の確かめ、結果の読みと解放）と、Player のコールバックの入口 16（値を Manager の `Complete*` に渡すだけ） |
| `Runtime/macOS/Clipboard/MacClipboardLaterPump.cs`（新） | D-5 の後で出す部品（自分の GameObject） |
| `MacClipboardManager.cs` | JSON の受け口を C ABI の呼び出しと `Complete*` に替えた。公開の API・イベント・番号は変えていない。D-8 の監視（世代、待ちの受け手、内部の確かめの後に前を外す、段ごとの例外の決まり、破棄で 1 回ずつ外す） |
| `MacNativeToolkitCApi.cs` | `ntk_string_*`・`ntk_bytes_*` の宣言と `ReadBytes` |
| ハーネス | `MacHarnessSteps.Clipboard2.cs`（`NTK_MAC_CABI_2_CLIPBOARD`。全項目の期待の全文。change count は `$n`・`$A` で照らす）。`2.0.0` だけの MC-50〜53。`verify_unity_mac.sh` の既定の手順に MC-1〜53 と MC-48 |

## 2. 確かめの結果

| # | 結果 | 中身 |
|---|---|---|
| V-1 | 通った | EditMode（macOS・iOS・Android の Profile で 1845/1846。残る 1 つは Windows の試しの飛ばし）: `MacClipboardCApiTests`（構造体、`Clipboard.h` の定数、D-3 の全行を表から写さずに、型の規則の 20 の例、項目の順、`not_local_only` の 3 つ、General の NULL と構造体、内容・ownership・作る要求の読み戻し、パターン全 11、結果の順）と `MacCApiDeclarationTests`（宣言 55 と署名、コールバックの型 15）。Editor の PlayMode 405/405: `MacClipboardManagerIntegrationTests`（91。偽の `MacClipboardNative` で、D-5 の後で出す経路、D-8 の差し替えの順と例外、D-9 の解放の回数、D-4 (f) の Snapshot、ポンプとディスパッチャーを壊した後） |
| V-2 | 通った | VM のハーネスで Clipboard の全項目を期待の全文と照らした。15 の Mono・IL2CPP、26 の Mono・IL2CPP の 4 回とも、Dialog・Share の全項目と一緒に通った |

## 3. 1.x からの変化（VM で確かめたもの）

| 項目 | 1.x | `2.0.0` |
|---|---|---|
| MC-22（プレーンテキストの `DetectMetadata`） | 1515 | 1514 |
| MC-50（名前の U+0000） | 名前の全文で通った | 1505 |
| MC-51（列挙に無いパターン） | 9002 | 9005 |
| エラーの文言 | 値を含む文 | 番号ごとの固定の文 |

ほかの MC-1〜49 は 1.x の記録と同じ（change count のほか）。

## 4. 確かめなかったこと・後へ送るもの

- ほかのアプリが 32 MiB を超えて置いたときの `Read`（9006 の道は Editor の PlayMode で確かめた）、Universal Clipboard（`not_local_only` の向きは EditMode）
- 同じフレームの再開始と利用者の `CheckForegroundChange`（設計 v5 の 3 章の既知の差分。VM の項目にしていない）
- 移行の注（段 4）: 設計 v5 の 6 章（67587 の番号、列挙に無いパターンの番号、固定の文言）と、名前の U+0000 の 1505
- JSON の Builder は段 4 まで残す（D-11）。Parser は `TryParseDetectedValues` のほか使わなくなった

## 5. 後の確かめ

- 実装レビュー v1 の直し（[対応](../reviews/2026-12-02-macos-clipboard-implementation-review-v1-response.md)）: VM の 15 の Mono・26 の IL2CPP で通った
- native-toolkit が R-5（列挙した型の U+0000）を直した dist `a9e44211` に差し替え（`24e8a80`）: VM の 15 の Mono（123）・26 の IL2CPP（124）で Dialog・Share・Clipboard の全項目が通った
