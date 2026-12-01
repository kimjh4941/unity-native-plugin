# macOS Dialog の C ABI `2.0.0` への写し方の設計 v3

## 0. v2 からの変更（レビュー v2。ここで止めた）

[サブエージェント](../reviews/2026-12-02-macos-dialog-cabi-design-review-v2-subagent.md)（A1 0、A2 0、B 5、C 3）、[Codex](../reviews/2026-12-02-macos-dialog-cabi-design-review-v2-codex.md)（新しい指摘 0。1 回目の A1 は全部直った）。2 人とも A1 が 0 なので止め、中心の契約に関わる B だけを直した。

- R2-1: Return の重なりの決まりを広げた（D-6）。題の null のボタンを捨てた**後の**並びで見て、1 つ目より後に `"\r"` を持つボタン（既定でも、明示の `"\r"` でも）があれば、1 つ目の null は `""`
- R2-2: 呼び出しごとの表を、Editor でも組まれる純粋な型（`MacDialogCalls`）に分ける（D-1）。EditMode で完了・拒み・作り直しを確かめる
- R2-3: 色の null の要素は、Palette の数の確かめより**前に**捨てる（D-4 (c)）
- R2-5: 受け付けた後（`NONE` が返った後）の例外では、表から外さず、失敗のイベントも出さない（完了が来る）。表に無い番号の完了は結果を解放してログだけ（D-1、D-10 (c)）
- R2-6: ハーネスの Dialog の手順は、出す前に Player が前面にあることを確かめる（4 章）
- R-15: 計画 MU-6 は `UnityMainThreadDispatcher` を使わないとするが、Dialog では使う（D-11）。理由: MU-6 の心配は dispatcher が空になるまで回ること（3-S の Codex C-1）で、Dialog の完了はネイティブから後の回で来て、呼び出しの中で dispatcher に積まれないので、回り続けない。1.x と iOS の Dialog と同じ時点を保てる
- 直さなかったもの: R2-4・R2-7・R2-8（書き方）、R-18〜21（引用の行と書き方）、R-7・R-9 の残り。実装の中で直せるものは直す

## 0.1 v1 からの変更（レビュー v1）

[サブエージェント](../reviews/2026-12-02-macos-dialog-cabi-design-review-v1-subagent.md)（A1 2、A2 1、B 14、C 4）、[Codex](../reviews/2026-12-02-macos-dialog-cabi-design-review-v1-codex.md)（A1 2、B 1）。

- A1: 既定のボタンが 1 つ目でないとき、1 つ目の null の key equivalent は `""`（R-1、D-6）。enum の範囲を C# で確かめる（R-2・C-3、D-4 (d)。native-toolkit の不具合として報告し、直してもらう）。ヘルプの抑止の欄の状態は既知の差分（C-1・R-11、D-7）。呼び出しごとの文脈を `user_data` に持ち、呼んだ Manager に返す（C-2、D-1）
- A2: MD-23 の手順は 2.0.0 ではアラートを押さない（R-3、4 章）
- B: コールバックの本体全体を `try/catch`、`finally` で `_free`（R-4、D-11）。予約のバイトと旗の型（R-5、D-3）。イベント名を `detail` に書く（R-6）。MD-30 は GC を起こしてから押す（R-8）。`NOT_FOREGROUND` の条件と既知の差分（R-10、F-5・3 章）。`size` 0 と `colors` の扱い（R-12、D-4 (c)）。組み立ての途中の例外（R-13、D-10 (c)）。アラートの呼び出しの時点（R-14、3 章）。期待の全文は項目の表 v4 に先に書く（R-16）。段 4 に送るもの（R-17、7 章）
- 直さなかったもの: R-7（解放漏れの確かめ。確保と解放は `finally` の 1 か所に集め、EditMode で往復を見るに留める）、R-9（定数と delegate の照合は、iOS と同じく署名の表で見る。定数の値は `Dialog.h` を読んで照らす試しを足す）、R-15（MU-6 からの外れは無い: 宣言は 3-S の決まりのファイルに置く）、C 4 件（書き方。直せるものは直した）


## 基本情報

| 項目 | 内容 |
|---|---|
| 親 | [artifact/topics/macos-c-abi-2](../../../topics/macos-c-abi-2/README.md) の段 3（Dialog → Share → Clipboard → Notification の 1 つ目）。計画 [2c-plan v2](../../../topics/macos-c-abi-2/designs/2026-12-01-macos-c-abi-2c-plan-design-v2.md) の MU-6〜MU-8・MU-12 |
| 目的 | `MacDialogManager` を、3-S の仮の失敗の経路から native-toolkit の C ABI `2.0.0`（`Dialog.h`）の呼び出しに替える。公開の API（6 つの `Show*`、6 つのイベント、6 つの public の delegate 型、`DialogButton`・`DialogOptions`・`IconConfiguration`）は変えない |
| 一次ソース | パッケージの `Plugins/macOS/mac-native-toolkit-capi-2.0.0.xcframework/macos-arm64_x86_64/MacLibraryCApi.framework/Versions/A/Headers/NativeToolkitC/Dialog.h`。native-toolkit（`b9eabeb2`）の `mac/MacLibraryCApi/MacLibraryCApi/Dialog/{DialogReceiver,DialogMapping}.swift`、`mac/MacLibrary/MacLibrary/Dialog/Presentation/DialogResponseMapper.swift`、`mac/MacLibraryCApiTests/StructLayoutTests.m` 71〜125 行 |
| 1.x の記録 | [項目の表 v3](2026-12-02-macos-dialog-vm-test-plan-v3.md) の 6 章（15 と 26、MD-1〜32） |
| 手本 | iOS の Dialog の写し方 [v2](../../ios/dialog/designs/2026-11-15-ios-dialog-cabi-design-v2.md)、3-S の決まり（[3-S 設計 v3](../../../topics/macos-c-abi-2/designs/2026-12-02-macos-c-abi-3s-switch-design-v3.md) 1.3） |

## 1. C ABI の要点（一次ソースから）

| # | 事実 | 出典 |
|---|---|---|
| F-1 | 要求の文字列・配列・構造体は、呼び出しの中で深く写される。呼び出しが返った直後に解放してよい（受け付けでも拒みでも） | `DialogMapping.swift` 63〜67 行（"Everything is a deep copy"）、`DialogReceiver.swift` 59〜75 行 |
| F-2 | 入口の拒み（`INVALID_PARAMETER`、完了なし、`release` は呼んだスレッドで済む）: NULL のコールバック・要求、`struct_size`・`reserved*` の誤り、ボタン 0、**題が NULL のボタン**、style・アイコンの kind（0 を含む）・描き方・太さ・大きさの範囲外、point_size が負か有限でない、**`show_suppression` が 0 なのに `suppression_title`**、配列の NULL の要素、`allowed_types` が NULL で数が 1 以上、**空の `directory`**、`choose` の範囲外、不正な UTF-8 | `DialogMapping.swift` 81〜200・212〜245 行、`Dialog.h` 167〜176・189〜193・205〜209 行 |
| F-3 | 完了で `INVALID_PARAMETER`: 空の題（NULL は空として渡る）、既定のボタンが 2 つ以上、つじつまの合わないアイコン（`MacLibrary` の確かめ） | `Dialog.h` 174〜176 行、`DialogMapping.swift` 59〜61 行 |
| F-4 | 結果: アラートは `BUTTON`、添字は要求のボタンの順、題は押したボタンの題、抑止の欄の印。開くパネルは `OPEN_PANEL`、選んだ道（`path_count`・`path_at`）と `directory`。**選ばずに閉じると `NONE` で道 0 件、`directory` は `""`**。保存のパネルは `SAVE_PANEL`、`save_path`、`directory` は `save_path` の親。**取り消しは `save_path` が NULL、`directory` は `""`** | `DialogMapping.swift` 247〜272 行、`DialogResponseMapper.swift` 55〜75 行 |
| F-5 | 完了のエラー: `NOT_FOREGROUND`（C の受け口はいつも前面を求める。**アプリが active で、見えていてしまわれておらず今の Space にある key か main の窓があること。確かめるのは呼び出しの時でなく、待ち行列から出す時**。アラートもパネルも。R-10）、`SHOW_FAILED`、`CANCELED_BY_SYSTEM`（ホストの `abortModal`・`stopModal`）、`CANCELED`（`ntk_dialog_cancel` だけ）、`INVALID_PARAMETER`（F-3）、`UNKNOWN`（知らない答え）。エラーのとき `result` は NULL。`system_code` はいつも 0 | `DialogMapping.swift` 276〜290 行、`DialogResponseMapper.swift` 36〜75 行 |
| F-6 | ヘルプのボタンは、`help` を NULL でなく渡したときだけ出る。押すたびに `help(user_data, request_id)` が主スレッドで来る（アラートは閉じない）。完了の後と取り消しの後は来ない | `Dialog.h` 227〜233 行、`DialogReceiver.swift` 80〜99 行 |
| F-7 | 主スレッドで呼べば、完了は呼び出しの中では来ない。`release` は NULL でよい。`user_data` はそのまま返る | `Dialog.h` 25〜37 行 |
| F-8 | 続けて呼ぶと、先の Dialog の後に出る（1 つずつ） | `Dialog.h` 235〜236 行 |
| F-9 | `allowed_types` は**拡張子**（1.x の `MacLibrary` と同じ。1.x の C# の説明の「UTI」は誤り。項目の表の MD-12 は `["txt"]` で 1.x も通った） | `MacLibrary/Dialog/MacDialogManager.swift` 307 行 |
| F-10 | 構造体の大きさと位置（`pack(8)`）: button 32（0/4/8/16/24/25）、icon 56（0/4/8/12/16/24/32/40/48/52）、alert request 64（0/4/8/16/24/28/29/32/40/48/56）、open panel 56（0/4/8/16/24/28/29/32/40/48）、save panel 56（0/4/8/16/24/32/40/48） | `StructLayoutTests.m` 73〜125 行 |

## 2. 決めること

| # | 決定 | 理由 |
|---|---|---|
| D-1 | **`user_data` は呼び出しごとの番号**（0 でない `long`）。C# の静的な表（`MacDialogCalls`。Editor でも組まれる純粋な型。R2-2）が番号から「呼んだ Manager と種類（`Kind`: Alert 1、File 2、MultiFile 3、Folder 4、MultiFolder 5、Save 6）」を引く。完了で表から外し、**呼んだ Manager の**種類のイベントを出す（破棄された Manager でも 1.x と同じくそのイベントに出し、作り直した Manager には出さない）。ヘルプは外さずに引く。表は `lock` で守る。受け付けられなかったとき（D-10 (b)、受け付けの前の (c)）は呼び出しの中で外す。**受け付けた後（`NONE` が返った後）の例外では外さない**（完了が来る。R2-5）。**表に無い番号の完了は、結果を解放して `LogWarning` だけ**。`release` は NULL、`out_request_id` は NULL、`ntk_dialog_cancel` は使わない | 公開 API は種類ごとのイベントだけで、取り消しが無い（iOS の D-1・D-10 と同じ）。1.x のクロージャーは呼んだ Manager のイベントを持っていた（Codex C-2）。完了は受け付けた呼び出しごとにちょうど 1 回なので、表は必ず空に戻る |
| D-2 | **コールバックは静的なメソッドに `[MonoPInvokeCallback]`、それを持つ delegate は静的な欄**（結果 1 つ、ヘルプ 1 つ） | **K-1 を直す**（1.x はクロージャーの delegate を渡し、GC で結果が失われた）。IL2CPP でも要る |
| D-3 | 文字列は UTF-8 で `Marshal.AllocHGlobal` に写し、構造体の配列（ボタン）と文字列の配列（拡張子・色）も同じく確保し、呼び出しが返った直後に `finally` で解放する。**構造体の旗は `byte`（`bool` を使わない。blittable のまま）、予約のバイトは 1 バイトずつの明示の欄**（`unsafe` の固定長の配列は asmdef が許さない）にして、既定の 0 を `StructureToPtr` が必ず書く（R-5） | F-1。部品（`AllocUtf8`・`AllocStringArray`・`Alloc`・`FreeAll`・`ReadUtf8OrNull`）は `MacNativeToolkitCApi` に足す（iOS の `IosNativeToolkitCApi` と同じ形。iOS の部品は iOS の Player に無いので写す） |
| D-4 | **アラートの C# の確かめは 3-S のまま**（題、ボタンの空、既定のボタン 2 つ以上、`ValidateDialogOptions`）。加えて: (a) `buttons` の null は、ログより前に見て、`"No buttons provided for the dialog."` を呼び出しの中で 1 回（1.x は `NullReferenceException`。MD-21b）。(b) **題が null のボタンは 1.x と同じく黙って捨てる**（添字は捨てた後の並び。MD-27 で 1.x と同じ `index=1`）。捨てた後に 0 個なら (a) と同じ失敗。(c) アイコンの `size` は 0 なら既定（1.x も 0 を当てて表示した）、負か有限でなければ `"IconConfiguration size must be a positive number."`。`colors` の null は空と同じ、null の要素は捨てる（**Palette の色の数の確かめより前に捨て、捨てた後の数で確かめる**。R2-3）（1.x は色を全部捨てた。差は Palette で後から失敗した 1.x と、残った色で描く 2.0.0。R-12）。(d) **`alertStyle`・アイコンの `type`・`mode`・`weight`・`scale` が enum に定義の無い値なら `"IconConfiguration has an undefined <欄> value."`（style は `"Unknown alert style."`）**（R-2・C-3。b9eabeb2 の native-toolkit は負の weight で落ちる。報告して直してもらう）。(c)(d) は `ValidateDialogOptions` に足す（入口の拒みに届かせない） | MU-7（ふつうの使い方を保つ）。F-2 の入口の拒みを、1.x の確かめと同じ形（呼び出しの中で 1 回）で先に断る |
| D-5 | **`showsSuppressionButton` が false なら `suppressionButtonTitle` は渡さない**（1.x と同じく、欄なしで出す。MD-5b） | F-2 の拒みを避け、1.x と同じ振る舞いにする |
| D-6 | **ボタンの `keyEquivalent` は null を NULL のまま渡す**（1.x は `""` に変えて AppKit の自動の Escape・Return を外していた）。既定のボタンは今の C# の構築子が `"\r"` にする。**ただし、題の null のボタンを捨てた後の並びで、2 つ目以降のどれかの key equivalent が `"\r"`（既定のボタンの構築子が付けたものでも、明示のものでも）なら、1 つ目の null は `""` にする**（AppKit が 1 つ目に付ける Return が重ならないように。R-1、R2-1） | AppKit の既定に従う方が利用者の期待に合う。**既知の差分**: MD-4b は Escape で `Cancel` が押され、MD-4c は Return で 1 つ目が押される（表の 2.0.0 の列のとおり）。MD-4d（`[Cancel, OK(既定)]` で Return）は 1.x と同じく `OK` |
| D-7 | **ヘルプは 1.x と同じ形で `AlertDialogResult` に出す**: `help` を渡すのは `showsHelp` が true のときだけ。押すたびに `(null, -1, false, true, true, null)` を次の `Update` に 1 回 | MU-7。MD-6 が 1.x と同じ 3 回になる（表の 2.0.0 の列の「既知の差分」は起きない）。**ただし抑止の欄の状態は C ABI の `help` に無く、いつも false**（1.x は押した時の印を返した。既知の差分。Codex C-1、R-11） |
| D-8 | パネルの空の `directoryPath` は NULL として渡す（1.x と同じく既定の場所。MD-26・26s） | F-2 の拒みを避け、1.x に合わせる |
| D-9 | `allowedContentTypes` の null の要素は 3-S の確かめのまま（`Internal error: …` の全文が 1.x と同じ。MD-25） | 3-S で確かめた |
| D-10 | **入口の失敗は呼び出しの中でイベントを 1 回**（(c) は受け付けの前だけ。受け付けた後の例外はログだけで、完了を待つ。R2-5）: (a) C ABI が使えない（`MacNativeToolkitCApi.IsAvailable` が false。macOS をターゲットにした Editor もここ）→ `"Failed to <関数名>: the native library is not available."`、(b) C ABI が拒んだ（`NONE` 以外）→ `"Failed to <関数名>: the request was rejected (<名前>)."` と `Debug.LogError`、(c) 要求を組む・呼ぶ途中の例外 → `"Internal error: <例外の文>"`（1.x のパネルの形。R-13）と `Debug.LogError`。どれも確保したものは `finally` で解放する。関数名は 1.x のネイティブの名前 `showDialog`・`showFileDialog`・`showMultiFileDialog`・`showFolderDialog`・`showMultiFolderDialog`・`showSaveFileDialog`。値は 1 章の失敗の形（アラートは `(null, -1, false, false, false, msg)`、パネルは `(null, -1, null, false, false, msg)`） | iOS の D-6 と同じ。D-4・D-5・D-8 の後では (b) は起きない見込み |
| D-11 | **完了は主スレッドのコールバックで結果を読み、`ntk_dialog_result_free` で解放してから、`UnityMainThreadDispatcher` で次の `Update` に種類のイベントを出す**。**コールバックの本体全体を `try/catch` で包み（例外を C へ出さない。`Dialog.h` 38 行）、`finally` で `result` が NULL でなければ `_free`。読めなければ `UNKNOWN` の完了として出す**（iOS と同じ。R-4）。ヘルプのコールバックも全体を `try/catch`。積むラムダの中でイベントを出す所も `try/catch` で囲み、1.x と同じ文言（`"AlertDialogResult callback error: …"` など、イベント名ごと）で `LogError`。`UnityMainThreadDispatcher` を使う理由は 0 章の R-15 | 1.x も dispatcher で次の `Update`（`f74c626^` の `MacDialogManager.cs` 455〜478 行など）。結果の handle は受け取った回の中で解放 |
| D-12 | **完了の写し方（`NONE`）**: アラート → `(button_title, button_index, suppression_checked, false, true, null)`。開くパネル（4 種類）→ 道が 1 つ以上なら `(paths, count, directory, false, true, null)`、**0 件なら 1.x と同じ `(null, -1, null, true, true, null)`**。保存 → `save_path` があれば `(path, 1, directory, false, true, null)`、**NULL なら `(null, -1, null, true, true, null)`** | MU-7。F-4 の取り消しの形（0 件・`""`）を 1.x の形に戻す（表の MD-10・17・19 の「候補」は差分にしない） |
| D-13 | **完了のエラーの写し方**: 値は失敗の形、文言は `"Failed to <関数名>: <理由>"`。理由は `NOT_FOREGROUND` → `the app is not in the foreground.`、`SHOW_FAILED` → `the dialog could not be shown.`、`CANCELED_BY_SYSTEM` → `the dialog was closed by the system.`、`CANCELED` → `the dialog was canceled.`、`INVALID_PARAMETER` → `the request was invalid.`、ほか → `<名前>.` | iOS の D-9 と同じ形。**既知の差分**: 背景からの呼び出し（MD-9。1.x は出していた）、ホストの `abortModal`（項目の表の D-1。1.x は 1 つ目のボタンの成功）、`MacLibrary` の確かめの文言（1.x の `Invalid dialog configuration: …`） |
| D-14 | 宣言と変換は新しい `Runtime/macOS/Dialog/MacDialogCApi.cs`（`#if UNITY_STANDALONE_OSX \|\| UNITY_EDITOR`、`extern` は `!UNITY_EDITOR` の外）。静的なコールバックと show の呼び出しは `UNITY_STANDALONE_OSX && !UNITY_EDITOR` | 3-S の決まり（1.3）。EditMode で照合と変換を確かめる |
| D-15 | **`MacDialogManager.cs` と `DialogTypes.cs` のガードを `UNITY_STANDALONE_OSX \|\| UNITY_EDITOR` に広げる** | 計画 v2 の 89 行（F-12）。ほかの OS をターゲットにした Editor でも組まれ、EditMode・Editor の PlayMode のテストが置ける |
| D-16 | 宣言する関数は使うものだけ: `ntk_dialog_show_alert_async`・`_open_panel_async`・`_save_panel_async`、`ntk_dialog_result_button_index`・`_button_title`・`_suppression_checked`・`_path_count`・`_path_at`・`_directory`・`_save_path`・`_free` | `MacCApiDeclarationTests` の期待の集合に足し（11 個 + `ntk_version`）、iOS と同じく署名（引数と戻り値の型）の表も足す。`answer_kind` は種類（D-1）で分かるので読まない |
| D-17 | アイコンの写し: kind は `IconType` の順に 1〜5。`mode`・`weight`・`scale` の null は 0（既定）、値は 1 から順。`size` の null は 0。`colors` は文字列の配列（0 件なら NULL と 0） | `Dialog.h` 79〜127 行、F-10 |

## 3. 振る舞いの対応（1.x の記録と `2.0.0` の見込み）

| 場面 | 1.x（記録） | `2.0.0`（この設計） | 区分 |
|---|---|---|---|
| MD-1〜5、5b、6、7、8、8b、10〜19、20〜22、25、26、26s、27 | 表の 6 章 | 同じ（D-4〜D-9・D-12） | 同じ |
| MD-4b・4c（null の key equivalent） | Escape・Return で閉じない | Escape で `Cancel`、Return で 1 つ目（D-6） | 既知の差分 |
| MD-9（背景からの呼び出し） | 出る | 出ず、1 回 `Failed to showDialog: the app is not in the foreground.`（D-13） | 既知の差分 |
| MD-9p（背景からのパネル。表 v4 に足す） | 出る | 出ず、1 回 `Failed to showFileDialog: the app is not in the foreground.` | 既知の差分（R-10） |
| 窓をしまった・別の Space・前の Dialog の間に他のアプリへ移った後の 2 つ目 | 出る | 出ず、`NOT_FOREGROUND`（出す時に確かめる。F-5） | 既知の差分（VM では項目にしない） |
| MD-4d（`[Cancel, OK(既定)]` で Return。表 v4 に足す） | `OK` | `OK`（D-6） | 同じ |
| ヘルプを押した時の抑止の欄 | 押した時の印 | いつも false（D-7） | 既知の差分 |
| 同じフレームで `ShowDialog` の後に `ShowFileDialog` | 1.x はアラートのネイティブの呼び出しを次の `Update` に送ったので、パネルが先に出る | 呼んだ順（アラートが先）。F-8 | 既知の差分（R-14） |
| アイコンの `colors` に null の要素 | 色を全部捨てる（Palette は後から失敗） | null の要素だけ捨てる（D-4 (c)） | 既知の差分 |
| 未定義の enum の値（キャストで作った値） | 1.x のブリッジの扱い（記録なし） | 呼び出しの中で 1 回の失敗（D-4 (d)） | 既知の差分 |
| Manager を作り直した後に、前の Manager の Dialog が完了 | 前の Manager のイベント | 同じ（D-1） | 同じ |
| MD-9b（アラートの間の別の完了） | `alert` → `status` | Notification を移す段で流す | 後で |
| MD-21b（`buttons: null`） | `NullReferenceException`、イベントなし | 1 回 `No buttons provided for the dialog.`（D-4 (a)） | 既知の差分 |
| MD-23（`options: null`） | 2 回（失敗と、既定の設定のアラート） | 1 回（失敗だけ。3-S のまま）。ハーネスの手順はアラートを押さない（R-3） | 既知の差分 |
| MD-24（値の無い `SystemSymbol`） | 2 回（C# と、後から `Invalid dialog configuration`） | 1 回（C# だけ） | 既知の差分 |
| MD-30（GC を止めずに） | 0 回（15）か 1 回（26）。K-1 | 1 回（D-2） | 直る |
| MD-31・32（message・保存の名前の null） | アプリが落ちる（K-2） | 落ちない、各 1 回 | 直る |
| ホストの `abortModal`・`stopModal` | アラートは 1 つ目のボタンの成功、パネルは取り消し | 1 回 `the dialog was closed by the system.` | 既知の差分（VM では起こせない） |
| macOS をターゲットにした Editor | ネイティブの関数が無い例外（アラートは dispatcher の中、パネルは `Internal error`） | 呼び出しの中で 1 回 `Failed to <関数名>: the native library is not available.`（D-10 (a)） | 既知の差分（文言と時点） |

## 4. 変えるもの

| もの | 中身 |
|---|---|
| `Runtime/macOS/Dialog/MacDialogCApi.cs`（新） | `Kind`、`ntk_dialog_error` などの定数、5 つの構造体（`[StructLayout(Sequential, Pack = 8)]`、`StructSize` は `Marshal.SizeOf`）、2 つの delegate 型、D-16 の `extern`、`MethodName`・`ErrorName`・`EntryFailureMessage`・`CompletionFailureMessage`・`NativeUnavailableMessage`、要求を組む純粋な関数（D-4 (b)・D-5・D-6・D-8・D-17）、結果をイベントの引数に写す純粋な関数（D-12・D-13） |
| `Runtime/macOS/Common/MacNativeToolkitCApi.cs` | UTF-8 と配列の部品（D-3） |
| `Runtime/macOS/Dialog/MacDialogManager.cs` | ガード（D-15）。3-S の仮の経路（`UnavailableMessage`）を消す。各 `Show*` は C# の確かめ（D-4・D-9）→ D-10 (a) → 要求を組んで呼ぶ → 拒みなら D-10 (b)。静的なコールバック（D-2）が結果を読み（D-11）、種類のイベントを出す。XML ドキュメントの「UTI」を「拡張子」に直す（F-9） |
| `Runtime/Dialog/DialogTypes.cs` | ガードだけ（D-15） |
| `Tests/Runtime`（EditMode） | 構造体の大きさと全項目の位置（F-10。予約のバイトの欄も）、`Dialog.h` の定数の値（ヘッダーの文字を読んで照らす）、6 つの `Kind` → 6 つのイベントの対応（成功と失敗の形）、呼び出しごとの表（完了で外れる、作り直した Manager に出ない、拒みで外れる）、要求の組み方（題の null のボタンを捨てた並び、抑止の題、空の場所、アイコンの写し）、結果の写し（D-12・D-13 の全文）、`ValidateDialogOptions` の足した確かめ、`MacCApiDeclarationTests` の期待の集合と署名、`MacNativeToolkitCApi` の部品（往復、NULL、空、日本語）、イベントを出す口（購読者の例外、D-11） |
| Editor の PlayMode | macOS をターゲットにした Editor で、6 つの `Show*` が呼び出しの中で 1 回、D-10 (a) の全文。1 秒待って増えない |
| VM のハーネス | `MacHarnessBuild` に `NTK_MAC_CABI_2_DIALOG`（3-R の Dialog の手順と段 2 の `dialog-*` が戻り、`dialog-unavailable` は組まれない）。Dialog の手順の `WithoutGc` を外す。**MD-30 はアラートを出している間に `GC.Collect()`・`GC.WaitForPendingFinalizers()`・`GC.Collect()` を呼んでから押す**（パネルにも 1 項目 MD-30p。R-8）。**`detail` にイベント名を書く**（`event=MultiFileDialogResult …`。R-6）。**各 Dialog の手順は、出す前に Player が前面にあることを手伝い役で確かめ、無ければ `front` する**（F-5 で前面でないと出ない。R2-6）。**手順は項目の表 v4 の 2.0.0 の `detail` の全文と照らし、違えば失敗**にする（記録だけの項目 MD-8b・MD-9b は除く）。MD-4d・MD-9p・MD-30p・MD-31・MD-32 を足す。MD-23 は 2.0.0 ではアラートを押さない（R-3） |
| 文書 | **実装の前に**項目の表 v4 を作る: 2.0.0 の列の「候補」をこの設計の決定に合わせ、全項目の 2.0.0 の `detail` を全文で書く（イベント名も。ハーネスの期待はそこから写す。R-16）。`agent-rules` の macOS の節（Dialog が C ABI に移ったこと） |

## 5. 確かめ

| # | 確かめること | どこで |
|---|---|---|
| V-1 | EditMode（4 章）、Editor の PlayMode が通る。iOS・Android の Profile でも `MacCApiDeclarationTests` と Dialog の純粋な関数のテストが通る | この Mac |
| V-2 | VM の 15 と 26 で、Dialog の全項目（MD-1〜32、MD-9b を除く）が 3 章の期待で通る。Mono と IL2CPP。ほかの 3 機能の `unavailable` と C# の確かめの項目も通る | VM |
| V-3 | 書き出しの口と層 0 は 3-S と同じに通る | この Mac |

## 6. 決めないこと

| もの | どこで |
|---|---|
| 公開の delegate 型 6 つを消すか | 段 4 |
| 接頭辞の無い型の改名（`DialogButton` など） | 段 4 |
| 取り消しの公開 API | 段 4 より後（要望があれば） |

## 7. 段 4 に送るもの（移行の注。R-17）

3 章の既知の差分を、移行ガイドと CHANGELOG に書く: MD-4b・4c（Escape・Return が AppKit の既定どおりに効く）、MD-9・9p と F-5（前面でないと出ない。窓・Space も）、MD-21b・23・24（確かめの失敗は 1 回だけ）、ホストの `abortModal`、Editor の文言と時点、ヘルプの抑止の欄、アラートの呼び出しの時点、アイコンの色の null、未定義の enum。`allowedContentTypes` は拡張子（F-9。1.x の説明の誤り）。
