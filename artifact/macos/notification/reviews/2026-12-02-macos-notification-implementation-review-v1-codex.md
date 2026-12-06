# macOS Notification 実装レビュー v1 — Codex

## 対象と判定

- 対象: `11e6421faabfbada565a97cdf2aa290fd9e5bb43`（`feature/UNT-15`）。`git show 11e6421` と変更ファイルの全文を確認した。レビュー時の HEAD も同じコミットで、追跡対象ファイルに未コミット差分はなかった。
- 設計: `artifact/macos/notification/designs/2026-12-02-macos-notification-cabi-design-v3.md`。
- 項目表: `artifact/macos/notification/designs/2026-12-02-macos-notification-vm-test-plan-v4.md`。
- 実装結果: `artifact/macos/notification/results/2026-12-02-macos-notification-cabi-result-v1.md`。
- 一次資料: 同梱 `Notification.h`、`/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibraryCApi/MacLibraryCApi/Notification/*.swift`、native-toolkit `8f06a8a1` の Notification のパーサー・Manager・UseCase、このリポジトリの `033a4fd` の C# Manager。
- 分類は依頼の定義に従う。A1: 利用者が遭遇する契約・1.x 互換性の破綻、A2: 起きにくい経路の不具合、B: 設計逸脱・必須テスト不足、C: スタイル。
- **総合評価: 要修正。A1 は確認できなかった。A2 が 4 件、B が 6 件ある。**

設計で明示的に認めた、権限なしの 1002、update の content ID 使用、category の併存、コールドスタート応答、per-call 化などは指摘に数えていない。修正は行っていない。

## 指摘

### C-1 — 一部の正当な Unicode の題・本文を長さ超過と誤判定する

- **クラス: A2**
- **箇所:** `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Notification/MacNotificationCApi.cs:445`（特に 450〜460）、同ファイル `:464`。
- **問題:** `MayBeWithin` は、列挙した UnicodeCategory・Jamo・CR・surrogate がなければ、UTF-16 の長さと Swift の `Character` 数が等しいと断定する。しかし grapheme の結合規則には、この列挙に入らない文字もある。例えば Thai SARA AM（U+0E33）や Lao AM（U+0EB3）は `OtherLetter` でも前の文字と同じ grapheme になる。Malayalam U+0D4E の Prepend も漏れている。D-9 の「C# で確定できないものは native に任せる」を満たさない。
- **シナリオ:** 題を `"\u0E01\u0E33"` の 65 回繰り返しにすると、UTF-16 は 130、grapheme は 65。1.x の `validateContent` は Swift の `title.count <= 128` を使うため長さ検査を通すが、新実装は native を呼ぶ前に 1101 を返す。本文も同様に、513 回の繰り返しが 1026 UTF-16 単位・513 grapheme なのに 1101 になる。
- **確認:** 既存 Runtime DLL の `MayBeWithin` を Mono の対話実行から呼び、上の Thai・Lao・Malayalam の各題がすべて `false` になることを確認した。同じ文字列を macOS Foundation の `NSRegularExpression("\\X")` に渡すと、各 65 grapheme だった。1.x の検査式もソースで確認した。
- **修正案:** C# で長さ超過を確定する集合を、例えば確実な ASCII に限定するなどして保守的にする。UnicodeCategory だけで grapheme の分割を推定しない。上記の題・本文を境界テストに加える。

### C-2 — content の category ID に含まれる NUL が別の ID に化ける

- **クラス: A2**
- **箇所:** `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Notification/MacNotificationCApi.cs:571`、`Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Notification/MacNotificationNative.cs:175`。
- **問題:** category の登録時の ID、action ID、userInfo のキーには `HasNul` の検査がある一方、content の `CategoryIdentifier` は無検査で `SetCategory` に渡す。Player の `WithUtf8` は途中の NUL を含むバイト列をそのまま作り、Swift の `CApiString.required` は最初の NUL まで読む。D-10 が、別の ID への切り詰めを避けるため ID の NUL を断るとした方針から漏れている。
- **シナリオ:** `categoryIdentifier` が JSON の `"cat\u0000other"` のとき、native builder に設定される ID は `cat`。`"\u0000cat"` なら category が外れる。元の ID に対する失敗を返す代わりに、異なる category の content を作る。1.x の JSON パーサーは category の文字列全体を渡していた。
- **確認:** `Fill` → `NativeBuilder.SetCategory` → `WithUtf8` → `NotificationContentBuilders.setCategory`（Swift 126〜135 行）を確認した。登録用の `BuildCategory` にある拒否処理はこの経路では呼ばれない。
- **修正案:** content の category ID も NUL を含むときは 1101 にし、操作を呼ばずビルダーを解放する。途中・先頭の NUL の両方をテストする。

### C-3 — ID の末尾改行の扱いは、説明と異なり 1.x から変わっている

- **クラス: A2**
- **箇所:** `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Notification/MacNotificationCApi.cs:438`、`Packages/com.jonghyunkim.nativetoolkit/Tests/Runtime/MacNotificationCApiTests.cs:196`。
- **問題:** 新しい `\A…\z` は、1.x の Swift の `^[A-Za-z0-9\-_]{1,128}$` と同じではない。Foundation の正規表現の `$` も終端の改行の前に一致する。設計 D-9 とテストの「末尾改行は 1.x/ICU と同じく失敗」という前提が誤っている。
- **シナリオ:** content の ID が `"mn10\n"` のとき、1.x の `range(of:options: .regularExpression) != nil` は成立する。新実装は必ず 1101 にする。この差は既知の差分表にはなく、1.x 互換として扱われている。
- **確認:** 1.x の `NotificationDispatchUseCases.swift`・`NotificationScheduleUseCases.swift` の検査を読んだ。同じパターンと入力を macOS Foundation の `rangeOfStringOptions(..., NSRegularExpressionSearch)` で評価すると、一致長は 4 であった。
- **修正案:** 1.x で拒否していたという説明とテスト根拠を訂正する。C ABI ヘッダー上の厳格な ID 規則を採用して `\z` を維持するなら、この拒否を意図した互換性変更として設計・移行注に明示する。互換維持を選ぶ場合は、native 側の規則と合わせて処理を決める。

### C-4 — Editor 用の PlayMode fixture が macOS Player のテストビルドに入る

- **クラス: A2**
- **箇所:** `Packages/com.jonghyunkim.nativetoolkit/Tests/PlayMode/MacNotificationManagerCApiPlayModeTests.cs:3`、同ファイル `:71`。
- **問題:** fixture のガードは `UNITY_STANDALONE_OSX || UNITY_EDITOR` だが、参照する `M.ResetForTests`・`AvailableOverrideForTests`・`PendingCallCountForTests`・`HasListenerForTests` は Manager の `#if UNITY_EDITOR`（144〜166 行）の中にしかない。所属 asmdef の `includePlatforms` と `defineConstraints` は空で、Player から fixture を除く指定もない。
- **シナリオ:** macOS を対象に Test Runner の Player 実行などで `NativeToolkit.Runtime.PlayModeTests` を含めると、Editor の定義がないまま fixture がコンパイルされ、上記メンバーの参照が CS0117 になる。Mono・IL2CPP の双方に該当する。通常のテストを含まない配布 Player のビルドとは別の経路である。
- **確認:** fixture、Manager の条件コンパイル、および `Tests/PlayMode/NativeToolkit.Runtime.PlayModeTests.asmdef` を照合した。Player のコンパイル自体は本レビューでは実行していない。
- **修正案:** 偽の表を使う Editor 専用 fixture を `#if UNITY_EDITOR` に限定する。Player の実物を試す fixture は別に設ける。

### C-5 — 偽の入口では、設計が要求する実際の引数を検証できない

- **クラス: B**
- **箇所:** `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Notification/MacNotificationNative.cs:25`、`Packages/com.jonghyunkim.nativetoolkit/Tests/PlayMode/MacNotificationManagerCApiPlayModeTests.cs:40`、同ファイル `:210`。
- **問題:** 差し替える入口が受け取るのは操作名と、全引数を閉じ込めた `Func<int>` だけ。fixture はその関数を捨て、操作名だけ記録する。したがって `Update_UsesTheContentsId_AndDeliversUnderASecondAtOnce` は実際の identifier・trigger を一切検査せず、`OperationUpdate` が記録されたことしか確かめていない。呼び出し番号も実際に受け取らず `Number(nth) => nth` と仮定している。
- **シナリオ:** D-6 に反して update に公開引数の identifier を渡したり、即時であるべき trigger に別のポインタを渡したりしても、このテストは通る。VM の MN-17 系が現行実装を確かめていても、設計 4 章が要求した偽の表による引数の検証は欠けている。
- **修正案:** 操作ごとの型付き入口、または content・trigger・identifier・userData を受け取れる入口を差し替える。Editor で P/Invoke を実行せずに、実際の引数を記録・検査し、その userData で完了を返せるようにする。

### C-6 — 完了が戻り値より先に来るケースと、初回の登録競合を試していない

- **クラス: B**
- **箇所:** `Packages/com.jonghyunkim.nativetoolkit/Tests/PlayMode/MacNotificationManagerCApiPlayModeTests.cs:168`、同ファイル `:419`。
- **問題:** worker のテストは `worker.Join()` 後に主スレッドで `CompleteDone` を呼ぶため、D-2 の「入口が戻る前の完了」を作っていない。また複数 worker からの操作の同時登録・取り出しのテストもない。listener のテストは `M.Instance` の Awake で既に 1 つ登録してから worker を開始するので、D-15 の「未登録の状態から同時に Initialize」が競合する場面を作っていない。
- **シナリオ:** 呼び出し表への登録を入口の後に移す変更や、初回 listener 登録の二重化が入っても、現テストでは検知できない。いずれも設計 4 章に明記された必須ケースである。
- **修正案:** worker の入口を止めている間に主スレッドで完了を返し、その後入口を戻すテストを加える。複数 worker の操作を同期して開始し、実際の番号ごとに 1 回だけ結果が届くことを確認する。listener は Awake の登録を一度拒否させるなどして未登録を保ち、複数の Initialize を競合させて登録回数を測る。

### C-7 — ビルダーの拒否・例外と Manager の後始末を結び付けた必須テストがない

- **クラス: B**
- **箇所:** `Packages/com.jonghyunkim.nativetoolkit/Tests/PlayMode/MacNotificationManagerCApiPlayModeTests.cs:219`、`Packages/com.jonghyunkim.nativetoolkit/Tests/Runtime/MacNotificationCApiTests.cs:301`。
- **問題:** `ABuilderRefusal_DoesNotCall_AndFails1101` は、実際には inert builder を成功させ、操作が呼ばれたことを assert し、後から完了の INVALID_PARAMETER を注入している。EditMode の `Build_StopsAtTheFirstErrorAndFreesOnce` は `Build` 単体の返却エラーだけを試す。この組み合わせでは D-17 の、setter 拒否時に操作を呼ばない・解放 1 回・表の取り出し 1 回・完了 1 回という Manager 全体の契約を検証できない。setter の例外、および受付成功後のビルダー解放が投げても native の完了を保持するケースもない。
- **シナリオ:** Manager の finally からビルダー解放を取り除いても、現行の PlayMode fixture は解放を数えていないため失敗しない。受付後の後始末で表を取り出す変更にも、対応するテストがない。これはリークの存在を断定する指摘ではなく、設計で要求された所有権の検証不足である。
- **修正案:** PlayMode で `MacNotificationNative.Builder` に、拒否・例外・解放回数を制御できる builder を入れる。create/setter/操作入口/受付後の解放それぞれの経路で、操作回数、解放回数、表の残数、ユーザー結果回数を確認する。成功なのに NULL の list、NULL の title の 1999 と解放も D-17 のケースとして追加する。

### C-8 — VM で代替しないと決めたエラーケースのテストが不足している

- **クラス: B**
- **箇所:** `Packages/com.jonghyunkim.nativetoolkit/Tests/PlayMode/MacNotificationManagerCApiPlayModeTests.cs:289`、同ファイル `:322`。
- **問題:** D-18 (2) は OpenSettings の成功・入口の拒否・完了の失敗を別々に要求するが、現行テストは成功と完了の失敗だけ。235 行のテストが注入するのは OpenSettings の入口の「例外」であり、エラー値を返す「拒否」ではない。また D-18 (4) が指定した update の権限失敗（呼び出し 1 回、結果 1002）の偽テストはなく、`PermissionDenied_Is1002` は schedule だけを試す。D-18 (5) の未決状態での show/schedule/update も試していない。
- **シナリオ:** OpenSettings の拒否だけを誤って成功・別コードに写す変更、update の拒否時の二重結果などが、設計上の代替検証を通り抜ける。OpenSettings は VM で試さない方針なので、ここを実機確認済みとして補うこともできない。
- **修正案:** OpenSettings の入口から非 NONE を返し、後のフレームに失敗がちょうど 1 回届き表が空になることを確認する。権限なし・未決に対する 3 操作も偽の表で実行し、各操作 1 回・結果 1002 を確認する。update については、元の予約が残ること自体は native の責務であることもテストの範囲に明記する。

### C-9 — 呼び出し表への登録がビルダーの準備より前にある

- **クラス: B**
- **箇所:** `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Notification/MacNotificationManager.cs:512`、同ファイル `:467`。
- **問題:** D-17 は、content_create/setter が失敗したときは表に入る前であり、表への登録は操作の入口を呼ぶ直前と定めている。実装は `Submit` の最初に `s_calls.Add` し、その後 `enter` 内でビルダーを作り setter を呼ぶ。category の組み立ても同様で、準備の失敗まで native の受付済み呼び出しと同じ表に登録する。
- **シナリオ:** setter が拒否する場合も、不要な call-table entry を作ってから拒否経路で取り出す。現行の通常の経路でその entry が漏れるとは判断していないが、設計の所有権の区切りとは一致せず、ビルダーの失敗を「表に登録されていない」として検証することもできない。
- **修正案:** ビルダー・構造体の準備と操作の受付を分ける。準備を try/finally の所有権の中で終えてから番号を登録し、native の操作を呼ぶ。準備失敗時には表が増えないテストを加える。現方式を採るなら、D-17 と実装結果の記述を実際の所有権に合わせて改訂する。

### C-10 — action の題・placeholder の NUL 切り詰めに必要な警告が出ない

- **クラス: B**
- **箇所:** `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Notification/MacNotificationCApi.cs:612`、同ファイル `:613`。
- **問題:** D-10 は値に含まれる NUL について、値を露出しない警告を出して切り詰めて渡すと定める。content の題・本文・副題・userInfo の値には `WarnOnNul` があるが、category の action title と text-input placeholder には対応する警告がない。
- **シナリオ:** action title が `"Reply\u0000suffix"`、placeholder が `"Type\u0000suffix"` のとき、どちらも C の文字列として短くなるが、切り詰めの警告が出ない。公開 RegisterCategory の入力ログはこの警告の代替にならない。
- **修正案:** 使用する action title と text-input placeholder を調べ、NUL がある場合は値を含めない警告を出す。捨てる non-text action の placeholder は対象から外す。

## 確認できた点と検証の限界

| 観点 | 結果 |
|---|---|
| error mapping | `Notification.h` の定数、D-7 の操作別変換、拒否された permission request の 1003 は整合していた。C-1〜C-3 は変換表ではなく入力判定・入力変換の問題。 |
| struct layout / marshalling | Trigger 56、Action 40、Category 32 バイト。Pack 8、ポインタ、size_t、各フラグと reserved の配置をヘッダーと照合し、不一致は確認しなかった。 |
| Player の reverse P/Invoke | 使用する 5 入口は static、対応する MonoPInvokeCallback と Cdecl delegate を持ち、delegate は static readonly に保持される。これらに固有の AOT 不具合は確認しなかった。Player テストのコンパイルガードは C-4。 |
| builder / handle | Manager のビルダー finally、list/interaction の finally、受付後のビルダー解放例外を握って完了を待つ経路を確認した。通常の実装経路でのリーク・二重解放は確認しなかった。必須の異常経路テストは C-7。 |
| call table | Add/TryTake は lock 下で、完了・拒否・入口例外が TryTake する。Manager の破棄時には消さない。通常経路で二重取り出しは確認しなかった。登録時点の設計逸脱は C-9。 |
| frame / order | decided のフレーム境界、worker のスタンプ、待ちがあるときの arrived の末尾への追加、callback → event を確認した。通常のキュー処理で順序逆転・二重配信は確認しなかった。競合の必須検証は C-6。 |
| 既知の保留事項 | 購読者どうしの例外隔離、UnityMainThreadDispatcher が購読者を lock 下で走らせる既存課題などは `artifact/README.md` の保留事項として確認し、今回の新規不具合には数えていない。 |

本レビューで Unity の全テスト・Player ビルド・VM ハーネスは再実行していない。書き込みをレポートに限定するため、コードの静的照合と、既存 DLL の純粋関数の対話実行・Foundation の正規表現評価で補助確認した。実装結果に記録された VM 合格を、本レビューで再現した合格とは扱っていない。

## 件数

| クラス | 件数 |
|---|---:|
| A1 | 0 |
| A2 | 4 |
| B | 6 |
| C | 0 |
| 合計 | 10 |
