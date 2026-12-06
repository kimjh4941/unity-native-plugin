# macOS Notification の C ABI `2.0.0` への写し方の設計 v2 のレビュー v2（サブエージェント）

- 記録日: 2026-12-02
- 対象: [../designs/2026-12-02-macos-notification-cabi-design-v2.md](../designs/2026-12-02-macos-notification-cabi-design-v2.md)（以下「v2」）。v1 との `diff` の範囲だけを見た。変わっていない所は見直していない
- 範囲: (1) レビュー v1（[サブエージェント](2026-12-02-macos-notification-cabi-design-review-v1-subagent.md)・[Codex](2026-12-02-macos-notification-cabi-design-review-v1-codex.md)）の A1・A2 が v2 で本当に直ったか。(2) 直しが新しい欠陥を入れていないか
- レビュアー: サブエージェント（general-purpose）。ファイルを読み、git・grep を使い、手元で小さな Swift と C# を動かした（下の「実測」）。Unity・xcodebuild・tart・アプリは動かしていない
- 区分: A1 = 直っていない、または新しく入った欠陥で、実装が C ABI の約束か 1.x との互換を壊す。A2 = 同じことが起こりにくい道で。B = 大事な抜け。C = 書き方

## 0. 根拠の略号と実測

| 略号 | 中身 |
|---|---|
| `H` | `Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS/mac-native-toolkit-capi-2.0.0.xcframework/macos-arm64_x86_64/MacLibraryCApi.framework/Versions/A/Headers/NativeToolkitC/Notification.h` |
| `NMap`・`NCB`・`NR` | native-toolkit（HEAD `d40ed354`。`a9e44211` からの差は文書 2 つだけ）`mac/MacLibraryCApi/MacLibraryCApi/Notification/NotificationMapping.swift`・`NotificationContentBuilder.swift`・`NotificationReceiver.swift` |
| `Router` | native-toolkit HEAD `mac/MacLibrary/MacLibrary/Notification/Presentation/Delegate/NotificationDelegateRouter.swift` |
| `DUC`・`SUC` | 1.x（`8f06a8a1`）`mac/MacLibrary/MacLibrary/Notification/Application/UseCase/NotificationDispatchUseCases.swift`・`NotificationScheduleUseCases.swift`（HEAD の `validateContent` も同じ式） |
| `MNM1` | 1.x `mac/MacLibrary/MacLibrary/Notification/MacNotificationManager.swift` |
| `C#1` | `033a4fd:Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Notification/MacNotificationManager.cs` |
| `AR` | `Runtime/macOS/Notification/MacNotificationActionResult.cs` |
| `TP3` | [項目の表 v3](../designs/2026-12-02-macos-notification-vm-test-plan-v3.md) |

**実測**（この Mac。スクリプトはスクラッチパッドに置いて消した）:

- M-1（Swift、`/usr/bin/swift`）: `String.count` は 👨‍👩‍👧（ZWJ）・🇯🇵（国旗）・👍🏽（肌の色）・`"\r\n"`・`e`+U+0301・ᄀ+ᅡ+ᆨ（Hangul の字母）・❤️ のどれも 1
- M-2（C#、Unity 6000.4.2f1 に入っている `MonoBleedingEdge` の `mcs`・`mono`）: `new StringInfo(x).LengthInTextElements` は同じ順に 5・2・2・2・1・3・1。結合文字とサロゲートの組だけを 1 つにまとめ、UAX #29 の拡張書記素は数えない
- M-3（Swift）: `"abc\n"` などの末尾に改行の類（LF・CR・U+2028・U+0085・VT・FF・CRLF）を付けた id は、`range(of: "^[A-Za-z0-9\\-_]{1,128}$", options: .regularExpression)` でどれも nil（1.x は 1101）
- M-4（C#、M-2 と同じ）: `new Regex("^[A-Za-z0-9\\-_]{1,128}$").IsMatch("abc\n")` は **true**（.NET の `$` は末尾の `\n` の前でも合う）。ほかの改行の類は false
- M-5（Swift）: `[.sortedKeys]` の `JSONSerialization` の出力は、`[.sortedKeys, .withoutEscapingSlashes]` の出力の `/` を `\/` に置き換えたものと一致した（キーと値に `/`、`\`+`/`、`"`、U+2028 を含む辞書）

## 1. レビュー v1 の A1・A2 が直ったか

| v1 の ID | 区分 | v2 の直し | 判定 | 根拠 |
|---|---|---|---|---|
| R-1・C-1 | A1 | D-14: userInfo の JSON の `/` を `\/` に置き換えてから結果の型に渡す。3 章に行、試しと VM（MN-34 に `/`）に足した | **直った** | 1.x は `JSONSerialization.data(withJSONObject:)` の既定（`MNM1`:358）、`2.0.0` は `[.sortedKeys, .withoutEscapingSlashes]`（`NMap`:285）。`AR`:61-72 はエスケープを解かない。`2.0.0` の JSON は文字列の値だけ（`H`:307-308）なので、全文の `/` の置き換えは文字列の中だけに効き、M-5 で 1.x と同じ文字列になる（キーの順は違うが、`AR` は辞書に読むので効かない）。`action_id`・`user_text` は 1.x でも別の文字列で渡っていた（`MNM1`:360-368）ので置き換えの対象でないのも正しい |
| C-2 | A1 | D-3: 列に待ちがある間は、ネイティブの完了とイベントも同じ列の後ろに並べる。lock、主スレッドの外から積んだ分の番号付け、ポンプを作る所を書いた。試しに追い越しの場合を足した | **直った** | ネイティブの完了は主スレッドの run loop で、フレームの処理の合間に来る（`H`:27-31）。(a) 待ちの失敗 B の後に来た完了 A は B の後ろに入る。(b) B より前に来た完了 A はディスパッチャーに入り、B（積んだフレームより後に出る）より先に出る。どちらも 1.x（全部がディスパッチャーに積んだ順）と同じ順。iOS の D-3 と同じ規則 |
| C-3・R-3 | A2 | D-9: 1.x の content の確かめ（id・題・本文）を C# で trigger より前に置く | **一部だけ直った**（→ R2-1・R2-2） | 1.x の順は content → trigger（`DUC`:56-65・85、`SUC`:63-72）で、update も content を見る（`DUC`:85）。v2 の順はこれと合う。ただし題・本文の数え方（`StringInfo`）が Swift の `count` より多く数える文字があり、1.x で通った入力を 1101 で断る（R2-1）。id の式を .NET にそのまま写すと末尾の LF の扱いが違う（R2-2） |
| C-4・R-2 | A2 | D-5 (b): userInfo の空のキーは 1101（既知の差分）。3 章に行 | **直った** | `NCB`:147 が空のキーを拒む。既知の差分として決め、3 章と VM に入れた。F-8 の書き漏れは R2-8 |
| C-5 | A2 | 3 章に「印の無い通知で前の delegate がそれを扱うとき、C# に届かない」の行 | **直った** | `Router`:234-248: 印の無い応答は `previous` があればそちらへ渡り、C ABI の受け手に来ない。1.x は Awake で delegate を置き換えた（`C#1`:200-215）ので C# に届いた。Codex の直し方のうち「既知の差分として明示」を選んでおり足りる |
| R-4 | A2 | D-10: 引数の文字列は NUL の前で切って渡す（1.x と同じ）。content の id は 1.x の確かめで 1101。category・action の id、userInfo のキーは 1101・1103 で既知の差分。3 章に行。根拠の「iOS の D-16」を外した | **直った** | 1.x は C の文字列で渡したので NUL で切れた。content の id の NUL は 1.x の式でも 1101（M-3 と同じ式）。切った後で空を見る順が書かれていない点は R2-7 |
| R-10 | B（C-5 と同じ行で直した） | 3 章に行 | 直った（1.x の列の書き方は R2-6） | `H`:258 |

A1 の 2 件（R-1・C-1、C-2）はどちらも直った。A2 は C-3・R-3 だけが直し方の細部で残る（R2-1）。

## 2. 新しい指摘

| ID | 区分 | どこ | 何が問題か | 具体的な場面 | 直し方 |
|---|---|---|---|---|---|
| R2-1 | A2 | D-9 の「文字は Swift の `Character` に合わせて `StringInfo` の text element で数える」、4 章の試し | **Unity の `StringInfo` は Swift の `Character` より多く数える文字があり、1.x で通った題・本文を C# が 1101 で断る。** M-1・M-2: 国旗・肌の色の付いた絵文字・ZWJ の並び・CRLF・Hangul の字母の並びで、Swift は 1、Unity の Mono は 2〜5。v2 の C# の確かめは 1.x と `2.0.0` のライブラリ（同じ Swift の `count`。`DUC`:26-31）より厳しくなる。逆に少なく数えるのは制御文字の後の結合文字くらいで、その時はライブラリが完了で断るので番号の順だけの差。v1 のレビュー R-3 は「題・本文は C# で完全に写せないのでライブラリに残す」と書いたが、v2 はそれと違う道を選び、差を書いていない | (1) 題が 🇯🇵 を 65 個（Swift 65、C# 130）の `ShowNotification`: 1.x 成功、v2 1101。(2) 改行が CRLF の 1000 文字・30 行の本文（Swift 1000、C# 1030）: 1.x 成功、v2 1101。(3) 👍🏽 を 70 個の題: 同じ。長い題・本文に絵文字や Windows の改行が混じる場合で、起こりにくいが利用者の入力が黙って失敗に変わる | C# が確かに決められる時だけ C# で断る: (a) UTF-16 の長さが上限以下なら通す（`Character` の数は UTF-16 の長さ以下）。(b) サロゲート・CR・Cf・Mn・Mc・Me・Hangul の字母（U+1100–11FF、U+A960–A97F、U+D7B0–D7FF）を 1 つも含まなければ `Character` の数は UTF-16 の長さと同じなので、そこで決める。(c) それ以外はライブラリに任せる（完了で 1101）。(c) で trigger の誤りが同時なら 1102、権限が無ければ 1002 が先になることを 3 章に既知の差分として書く。EditMode に M-1 の文字を並べた題・本文の行を足し、期待は Swift の実測から書く |
| R2-2 | C | D-9 の id の式 `^[A-Za-z0-9\-_]{1,128}$` | .NET の `Regex` に同じ式を書くと `$` が末尾の `\n` の前でも合い、`"abc\n"` を通す（M-4）。1.x の ICU は通さない（M-3）。ライブラリが完了で 1101 にするので最後は同じ番号だが、trigger の誤りか権限の無さと重なると順が 1.x と変わる（v2 が D-9 で直そうとした場合そのもの） | id `"abc\n"`・秒数 0.5 の `ShowNotification`: 1.x 1101、v2 1102。拒否の状態の `ShowNotification`: 1.x 1101、v2 1002 | 式を `\A[A-Za-z0-9\-_]{1,128}\z` と書くか、文字の繰り返しで確かめる、と D-9 に書く。EditMode に末尾 LF の id の行を足す |
| R2-3 | B | D-15 の「主スレッドの外の `Initialize()` は … 受け手の登録だけする」、D-14 の「受け手を 1 つだけ」 | v2 で受け手の登録が主スレッドの外からも走るようになったが、「受け手が無ければ登録する」の状態を何で守るかが無い（D-2・D-3 は lock を書いた）。確かめと登録の間に別のスレッドの `Initialize` か主スレッドの `Initialize` が入ると受け手が 2 つになり、応答ごとにイベントが 2 回出る（1.x は 1 回） | `NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL` の利用者で Awake の登録が `NOT_INITIALIZED` だった後、主スレッドの `Initialize()` と別のスレッドの `Initialize()` が同時に走る | 登録の状態を lock で守り、登録の呼び出しも lock の中で 1 回にする、と D-15 に書く。または主スレッドの外の `Initialize()` は `LogError` だけにして登録も主スレッドに限る。Editor の PlayMode の「主スレッドの外の `Initialize`」の試しに同時に 2 本の場合を足す |
| R2-4 | C | 3 章の 1 行目（「MN-42 の badge -1 は『設定しない』」を「同じ」）と D-5 (a) | D-5 (a) は v2 で「表示の後のバッジの値が 1.x と同じかは測っていない: 既知の差分の候補」（C-10）としたが、3 章は MN-42 を「同じ」のまま。`TP3`:85 も「既知の差分（観測できない）」。v1 の R-12 と同じ食い違いが残り、v2 の中でも食い違った | — | 3 章で MN-42 を別の行に分け、「完了は同じ、バッジの値は未確認（既知の差分の候補）」とする |
| R2-5 | C | D-5 (b) の「`id` が空の action」、D-4 の「読みの境界」、3 章 | (1) 「`id` が空の action はその action だけを落とす」は失敗にしないのに「(b) 失敗にする」の中にある。(2) 「1.x はボタンを出した」と言い切っているが、R-8 は「見込み。システムが空の識別子を受けるかは未確認」だった。(3) R-8 が求めた 3 章の行が無い。D-4 の既知の差分（BOM、64 段、`1e400`、int32 を超える整数）も 3 章に無い | — | (1) 「(c) 一部を落とす（既知の差分）」に分けるか文を直す。(2) 「出した見込み」にする。(3) 3 章に行を足す |
| R2-6 | C | 3 章「最初の Manager ができる前の応答」の 1.x の列 | 「1.x は delegate を入れた後なら届いた」は、この行の場面（最初の Manager の前）の 1.x の結果を書いていない。1.x の delegate は最初の Manager の Awake で入った（`C#1`:200-215）ので、その前の応答は C# に届かなかった | — | 「届かない（delegate は最初の Manager の Awake で入った）」に直す |
| R2-7 | C | D-9・D-10 の `RemoveCategory` | D-10 は「NUL の前で切って渡す」、D-9 は「`RemoveCategory("")` は 1103」だが、切るのと空・65 文字の確かめの順が無い。確かめを先にすると `"\0x"` は空でないので C ABI へ行き、切れて `""` になり `NONE`（成功）。1.x は切れた `""` を見て 1103 | `RemoveCategory("\u0000x")`: 1.x 1103、確かめを先にした実装は成功 | D-9 か D-10 に「切った後で空・65 文字を見る」と書き、EditMode に行を足す |
| R2-8 | C | F-8、0 章の「ヘッダーに書かれていないので native-toolkit に伝える」 | F-8 の入口の検査に userInfo の空のキーが無い（v2 は D-5 だけに足した）。native-toolkit は `d40ed354`（2026-12-02）で第 2 部の表に空のキーを足し、ヘッダーの注は段 3 の dist の作り直しに回したと記録済み | — | F-8 に「`add_user_info` の空のキー（`NCB`:147）」を足す。0 章を「伝えた（native-toolkit `d40ed354`、ヘッダーは次の dist）」に直す |
| R2-9 | C | D-17 の「取り出しは『完了』『入口の拒み』『呼ぶ前の例外』」 | 操作の入口の呼び出しそのものが投げた時（P/Invoke の整列の例外、偽の表）が「呼ぶ前」か「受け付けた後」かが書かれていない。v1 の D-2 の「例外」から言い換えた所 | — | 「入口の呼び出しが投げたら受け付けていない扱いで取り出す（P/Invoke は投げれば呼んでいない）。偽の表は受け付けた後に投げない」と書く |
| R2-10 | C | D-14 の「interaction の読みが投げたら」、D-17 | R-9 が挙げた「`NONE` なのに interaction の `action_id`・`notification_id` が NULL」は、v2 の D-17 が一覧だけを書き、interaction は「読みが投げたら」だけ。NULL を読んでも投げない読み方なら、`ActionIdentifier` が null のイベントが出る | — | D-14 に「`action_id`・`notification_id` が NULL ならイベントを出さず、ログに残して解放」を足す |

## 3. 確かめて問題が無かったもの（変わった所だけ）

- D-2 の `release` は NULL: `H`:34-36 で release は NULL でよい。表を lock で守り呼ぶ前に入れるのは、主スレッドの外で関数が返る前に完了が来る場合（`H`:29-31）に合う
- D-7 の `NOT_FOREGROUND`・`NOT_INITIALIZED` → 1999: 1.x の `NotificationDomainError` に 1006・1008 は無い（1001〜1003、1101〜1104、1201〜1205、1999）ので、1.x の番号を失わない
- D-9 の順（JSON → content → trigger）: 1.x の show・schedule・update の順（`DUC`:56-65・85-89、`SUC`:63-72）と合う。update も content を見る
- D-10 の content の id の NUL: 1.x の式でも通らず 1101（M-3 の式と同じ）
- D-14 の `user_text` が NULL でなければ文字入力: `H`:305 と 1.x の `UNTextInputNotificationResponse` の振り分け（`MNM1`:360-368）に合う
- D-15 の主スレッドの外の `Initialize`: `ntk_notification_install` は主スレッドだけ、受け手の登録はどのスレッドからでもよい（`H`:27・203-204）。状態の守りは R2-3
- D-18 (4) の出典: `NR`:195-215 の `add` は状態を先に読み、authorized・provisional でなければ操作を呼ばずに `PERMISSION_DENIED`。D-18 (5) の未決も `NMap`:165-171 で 1002
- 3 章の C-5 の行: `Router`:234-248 と合う
- 0 章のレビュー v1 の件数（サブエージェント A1 1・A2 3・B 6・C 10、Codex A1 2・A2 3・B 5）: 各レビューの末尾と一致

## 4. 数

| 区分 | 数 | ID |
|---|---|---|
| A1 | 0 | — |
| A2 | 1 | R2-1 |
| B | 1 | R2-3 |
| C | 8 | R2-2、R2-4〜R2-10 |
