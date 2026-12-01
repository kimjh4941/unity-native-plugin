# macOS Clipboard の VM のテストの項目の表 v2 のレビュー v2（サブエージェント）

- 記録日: 2026-12-02
- 対象: [../designs/2026-12-02-macos-clipboard-vm-test-plan-v2.md](../designs/2026-12-02-macos-clipboard-vm-test-plan-v2.md)（以下「表」）。v1 との差分だけを見た
- レビュアー: サブエージェント（general-purpose）。ファイルを読み、git と grep を使っただけ。Unity・xcodebuild・tart・ssh・アプリは動かしていない
- 範囲: (a) レビュー v1（[サブエージェント](2026-12-02-macos-clipboard-vm-test-plan-review-v1-subagent.md) R-1〜R-26、[Codex](2026-12-02-macos-clipboard-vm-test-plan-review-v1-codex.md) C-1〜C-12）の直り方、(b) v2 で変わった・足された所（0 章 D-1・D-2、MC-5・15・22・24・25〜27・31・32・33b・34・35・36・38・40・45〜48、5・6・8 章）
- 区分: A1 = 1.x の予想の具体的な誤りか、1.x と `2.0.0` の差の見落としで、file:line の根拠があり、VM の回では見つからない。A2 = 回で見つかる。B = 抜け。C = 書き方

## 0. 根拠の略号

| 略号 | 中身 |
|---|---|
| `C#` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Clipboard/MacClipboardManager.cs` |
| `Pay`・`JB`・`Det`・`Prs` | 同じフォルダーの `MacClipboardPayloads.cs`・`MacClipboardJsonBuilder.cs`・`MacClipboardDetectionResults.cs`・`MacClipboardJsonParser.cs` |
| `Mon1`・`Trk1` | native-toolkit `8f06a8a1` の `mac/MacLibrary/MacLibrary/Clipboard/Presentation/ClipboardChangeMonitor.swift`・`.../Application/UseCase/ClipboardChangeTracker.swift` |
| `Val1`・`TIV` | `8f06a8a1` の `.../Application/UseCase/ClipboardContentValidator.swift`・`.../Data/Repository/ClipboardTypeIdentifierValidator.swift` |
| `H` | native-toolkit `dist/1.15.0/mac/include/NativeToolkitC/Clipboard.h` |
| `Map`・`Rcv`・`Str` | native-toolkit HEAD（`d600b523`）の `mac/MacLibraryCApi/MacLibraryCApi/Clipboard/ClipboardMapping.swift`・`.../Clipboard/ClipboardReceiver.swift`・`.../Common/CApiString.swift` |
| `Repo2`・`Hub`・`Copy2` | HEAD の `mac/MacLibrary/MacLibrary/Clipboard/Data/Repository/ClipboardRepositoryImpl.swift`・`.../Presentation/ClipboardChangeHub.swift`・`.../Application/UseCase/CopyContentUseCase.swift` |
| `1a` | native-toolkit `artifact/topics/macos-c-abi/results/2026-11-30-macos-c-abi-1a-before-1b-plan.md` |
| `R5` | `artifact/macos/clipboard/results/2026-09-05-macos-clipboard-implementation-feature-result-v5.md` |

## 1. レビュー v1 の指摘の直り方

| 指摘 | v1 の区分 | 判定 | 見たところ |
|---|---|---|---|
| R-1 | A1 | 直った（`DetectPatterns`） | MC-25〜27 で、序数で写した場合の電話とメールの入れ替わり（`Pay`:340-374 の 4・5 と `H`:104-105）、荷物・便・金額の回り（`Pay` の 8・9・10 と `H`:108-110）を往きでも帰りでも捕まえることを、組み合わせごとに数えて確かめた。`DetectValues` の単独の要求は足していない（R2-6） |
| R-2 | A1 | 一部 | 反転を D-1 に書き、EditMode の試しを必須にした。ただし必須にした試しが「既定の `Copy`」だけで、反転を捕まえない（R2-1） |
| R-3 | A2 | 直った | MC-31 の予想を 1 回の見込みにし、`Mon1`:12-15・117-166 の行も合う |
| R-4 | A2 | 直った | `Repo2`:268-287（67587 → `detectionDenied`）、`Map` の 1514 → `READ_NOT_ALLOWED`、`H`:62（10）。1.x は `NSUserCancelledError` だけを拒否にする（`8f06a8a1` の `ClipboardRepositoryImpl.swift`:276-277）ので 1.x の 1515 とも合う |
| R-5 | A2 | 直った | `Map` の `type`（「Whether it is a type is the library's」）、`Repo2`:147-152 |
| R-6 | A2 | 一部 | 空の UTI は直った（`Str`:11-18 は `NULL` だけを断る）。`null` の UTI の行は足していない（R2-7） |
| R-7 | A2 | 一部 | 予想を「記録する」にし、1a-11 の値（`1a`:160・188）も合う。Player に `EnablePasteboardPrivacyDeveloperPreview` を入れるかは書いていない（R2-13） |
| R-8 | A2 | 直った | `2.0.0` の期待と、外す順の危うさ（`Hub` の「最後の登録で monitor が止まる」）を書いた |
| R-9 | B | 一部 | 61 の失敗の後に前の監視が生きることは MC-33b で見る。`2.0.0` で 0 が受け付けられて登録が置き換わると、MC-33b の「前の監視」が MC-32 のものでなくなる点は書いていない（大きな害は無い） |
| R-10 | B | 直っていない | 入口の断りが同期になることと単一の実行の印の関係（同じフレームの 2 回目）に項目が無く、8 章にも理由が無い（R2-5） |
| R-11 | B | 直さない理由が妥当 | 構造体の欄の写しは EditMode の試しで見られる。ただし D-1 のように 0 章に置いて「必須」にしないと、写し方の設計で落ちうる |
| R-12 | B | 直った | MC-35 を一度も見ていない名前の scope にした。`Trk1`:28-32 で初回は `previous == nil` なので True |
| R-13 | B | 直った | MC-34 の 2 回目の停止（監視なしの停止）と MC-38。`C#` の `StopObserving` の説明（冪等）と合う |
| R-14 | B | 直さない理由がおおむね妥当 | 利用者の誤りという理由は通る。ただ C# で `1u << (int)pattern` と写すと `(MacClipboardDetectionPattern)99` は `99 & 31 = 3` で黙って `LINK` になる（C# のシフトは下位 5 ビット）。1.x は 9002。0 章の差分の候補に 1 行残すとよい |
| R-15 | B | 一部 | MC-21 に「出たら時間切れで失敗し記録」を足した。検出の文字列を誰が書くか、preview の設定、`alert-absent` は書いていない（R2-13） |
| R-16 | B | 直った | MC-44 を消し、5 章に理由（`Pay`:184-194 の辞書） |
| R-17 | B | 直さない理由が妥当 | 8 章の 1 行目 |
| R-18 | C | 直っていない | MC-21 はまだ「JSON を鍵を並べ替えて記録」。公開 API は解析した値だけ（`Det`:197-233） |
| R-19 | C | 直った | 基本情報 13 行 |
| R-20 | C | 直った | 「ほか 10、計 13」 |
| R-21 | C | 直った | `../../../ios/...` で、ファイルが在ることを確かめた |
| R-22 | C | 直っていない | 項目の順と前提、MC-6 の中身、4 章の「流す」の列が無い。v2 で MC-36（MC-38 の開始に依る）と MC-48（最後でなければならない）が順に依るようになり、重みが増した（R2-4） |
| R-23 | C | 一部 | 「9001 を返す見込み」と書いたが、予想の形は「記録する」のまま |
| R-24 | C | 直さない理由が妥当 | MC-36 の `2.0.0` の列に、基準が分かれた時の見え方を書いた |
| R-25 | C | 直った | 6 章に 4096 バイトと、答えの change count |
| R-26 | C | 直っていない | MC-20 の「#11 は 11 → 9」に別の文字列の注が無い。5 章の #21 の理由も v1 のまま（R2-11） |
| C-1 | A1 | 直った | R-1 と同じ |
| C-2 | A2 | 一部 | MC-5・MC-40 は直った。`null` の UTI は R2-7 |
| C-3 | A2 | 直った | R-3 と同じ |
| C-4 | B | 直った | R-16 と同じ |
| C-5 | B | 一部 | D-2 で「C# の包みが 1 回だけ返す」を期待にした。D-2 の一覧が足りない（R2-12）。`2.0.0` の回で「C# の断り／C の入口／C の完了」を分けて残す欄は無い |
| C-6 | B | 一部 | MC-33b は公開のイベント `ClipboardChanged` の回数しか見ない。失敗した再開始に渡した `onChanged`（B）が 0 回、前の登録（A）が 1 回、を分けて見ないので、C# が失敗でも登録を B に差し替える写し方を通してしまう（1.x は `C#`:2706-2712 で成功の時だけ差し替える）。`detail` に `A=1 B=0` を残すとよい |
| C-7 | B | 一部 | 開始 → 停止（MC-38）は入った。停止 → 開始と、両方の完了の後に次の操作が受け付けられることは無い |
| C-8 | B | 直った | MC-34 |
| C-9 | B | 一部 | MC-35 は直った。MC-36 は確かめが poll と競う形になった（R2-2） |
| C-10 | B | 一部 | 中身のある `ReadData`（MC-15）は入った。大きさ 0 の表現は無い（R2-8） |
| C-11 | B | 直った | MC-45。`TIV` で `not a uti` は区切りが 1 つで不正、`Val1`:49-57 で 1504、`Map` で 1504 → `INVALID_TYPE`（13） |
| C-12 | B | 直った | MC-46〜48。9003・9004・9005 は `C#` の確かめの順（主スレッド → 破棄 → 引数）と `MacClipboardErrorInfo.cs`:152-165 に合う。MC-48 の順は R2-4 |

## 2. 新しい指摘

| ID | 区分 | 該当 | 内容 | 根拠 | 直し方の案 |
|---|---|---|---|---|---|
| R2-1 | **A1** | D-1 | **必須にした EditMode の試し「既定の `Copy` が `not_local_only = 0`」は、向きの反転を捕まえない。** 既定の `Copy`（`options` が `null`）は 1.x で `optionsJson = null` になり、写しでも素直に書けば `NULL`（または 0 埋め）の選択肢になる。反転を忘れた写し（`not_local_only = LocalOnly ? 1 : 0`）でも、この試しは 0 で通る。反転が害になるのは、利用者が `PrivacyPreservingDefault` か `Create(true)` を明示した時で、そのとき 1 が渡り Universal Clipboard に乗る。VM では確かめられない（5 章） | `JB`:89（`null` → `null`）、`Pay`:323（`PrivacyPreservingDefault = new(true)`）・330（`Create`）、`H`:179-186 | D-1 の試しを 3 つにする: `null` → `NULL` か 0、`PrivacyPreservingDefault`・`Create(true)` → `not_local_only = 0`、`Create(false)` → 1 |
| R2-2 | A2 | MC-36 | **「両方 False（poll が先に変化を取る）」は時間の競りで、書いてすぐ確かめると 1 回目が True になる見込みが高い。** 手伝い役の答えが Player に戻るのは書き込みの直後で、poll は 0.5 秒ごと（MC-38 の開始の既定）に眠ってから比べる。次の tick より前に確かめると、確かめが変化を取り（True）、2 回目は False、その変化のイベントは来ない。`C#` 自身も「almost always」としか言っていない。15 と 26 で結果が割れると、`2.0.0` との比べが偶然に左右される | `Mon1`:103-113（`sleep` の後に `tick`）・135、`Trk1`:28-32、`C#`:1969-1971 | 2 つに分ける: (a) 書いてから間隔の 2 倍以上（例 1.5 秒）待ち、`ClipboardChanged` 1 回の後に確かめる → False・False。(b) 間隔 60 で開始し直し、書いてすぐ確かめる → True・False、続く 2 秒でイベント 0（C-9 の消費の確かめ）。どちらも `detail` にイベントの回数を残す。前提（MC-38 の開始が生きていること）も書く |
| R2-3 | A2 | MC-26・MC-27 | **荷物・便・金額の回りを捕まえるのは MC-26 だけで、それは `$12.34` が金額として検出されることに依る。** 検出されないと、1.x も写し違いの `2.0.0` もすべて `{}` で一致し、回りを見逃す。1.x の予想「`MoneyAmounts` だけ一致」に実機の根拠は無い（実機 #11 の文字列には金額が無い）。MC-27 の `03-1234-5678` も VM の地域設定で電話と判じられない場合がある（電話とメールの入れ替わりは MC-25 だけでも捕まるので、こちらは害が小さい） | `R5`:50（#11 は URL・電話・メール・日時の文字列）、`Pay`:340-374、`H`:108-110 | MC-26 の予想を「記録する。`MoneyAmounts` だけの要求が空なら、別の文字列（便名 `UA 123`、荷物の番号）で 3 つのうち少なくとも 1 つが一致する組を見つけるまで足す」にする。一致が 1 つも無い回は MC-26 を「力が無い」と記録する |
| R2-4 | B | MC-48、6 章 | **MC-48 の後はそのプロセスで Clipboard が二度と使えない。** 破棄の印 `s_isTerminated` は static で、戻すのはプロセスの始まりの `ResetCore` だけ。表は MC-48 を最後に流すことも、同じ回で後に Clipboard の手順が無いことも書いていない（4 章は 1 章より後だが、順の約束が無い。R-22） | `C#`:33-36（「Destroying this Manager is not supported」）・84・384・481 | MC-48 に「その回の最後。以後の項目は無い」と書き、6 章の手順の作りにも入れる |
| R2-5 | B | D-2、8 章 | **R-10（同じフレームの 2 回目と、入口の断り）が直らず、8 章にも理由が無い。** 1.x は項目 0 の `Copy` でも印を取ってからネイティブへ行き、同じフレームの正しい `Copy` は 9001。`2.0.0` で C# が入口の断りをその場で返して印を放すと、2 回目は成功する。D-2 は「1 回だけ返す」しか決めておらず、印の扱いは決めていない | `C#`:1049-1056（印を取ってからネイティブ）、`H`:32-35、`Map` の `matchingTypes`・`patterns` | MC-14 の次に「項目 0 の `Copy` と正しい `Copy` を同じフレームで」を足すか、D-2 に「入口の断りでも 1.x と同じく印を持つか」を写し方の設計の決めごととして書く |
| R2-6 | B | MC-21 | **`DetectValues` の要求のビットの写しを試す項目が無い。** `detect_values` も同じ `ntk_clipboard_patterns` を取る。MC-21 は 11 をすべて求めるので、`DetectValues` の側だけ写し違えると見つからない（C# が写しを 1 つの関数にまとめる保証は無い） | `H`:266、`Map` の `patterns` | MC-25 の文字列（メールだけ）で `DetectValues` を `EmailAddresses` だけで求め、`EmailAddresses` が 1 件、`PhoneNumbers` が 0 件を記録する。Player が自分で書いた文字列なので確認は出ない |
| R2-7 | B | MC-40 | **`ReadData(null)` の行が無い。** 1.x は C# が確かめず（`C#`:1263-1265「a null or empty one is rejected natively」）、ブリッジの 1302。`2.0.0` は入口の `INVALID_PARAMETER` で完了が来ない（D-2 の形）。C# が `null` を確かめないまま写すと、完了を作らない限り結果が返らない | `C#`:1263-1265、`Str`:11-17、`H`:32-35 | MC-40b: `ReadData(null)`。1.x `success=0 code=1302`、`2.0.0` は D-2 の扱い（C# が 1 回返す） |
| R2-8 | B | MC-15 | **大きさ 0 の表現を読む項目が無い（C-10 の残り）。** 1.x は base64 の `""` を `byte[0]`（`null` でない）にする。`2.0.0` は「無い」を `NULL`、「空」を大きさ 0 の `ntk_bytes` で分ける。写しで大きさ 0 を `null` にすると、型が無い場合と見分けられなくなるが、今の表では見つからない | `Prs`:95-108、`H`:214-216 | `Copy` に `Data("com.example.ntk-empty", new byte[0])` → `ReadData` で `success=1`・`Data` が `null` でなく長さ 0、を記録する（AppKit が空を `nil` で返すなら、その記録自体が 1.x の基準になる） |
| R2-9 | C | 6 章 | 「Player の手順に MC-1〜44 を足す」は v1 のまま。MC-44 は消え、MC-15・25〜27・33b・45〜48 が足された | 表 104 行 | 「1〜5 章の全項目（MC-1〜48、MC-33b を含み MC-44 を除く）」にする |
| R2-10 | C | 8 章 | 最後の行「R-9〜26 の C の一部｜C」は区分が合わない（R-9〜17 は B）。直していないもの（R-10・R-18・R-22・R-26、R-7・R-15 の残り）が個別に見えない | 表 118 行 | 直さないものを 1 行ずつ、区分と理由を付けて書く |
| R2-11 | C | 5 章 | #21 の理由「1.x と 2.0.0 で同じ AppKit の振る舞い」の主語が違う。読まれないと失われるのは MacLibrary が大きな項目を遅延の提供者で書くためで、`2.0.0` にも残る（結論は合う）。「VM の回の形に合わない」も R-26 のとおり言い過ぎ | `Val1`:34-38、`Copy2`:40、`R5`:197-211 | 「MacLibrary の遅延の提供者（1.x・`2.0.0` で同じ）。次の世代を起動して貼り付ける口が Clipboard の手順に無い」にする |
| R2-12 | C | D-2 | D-2 の「入口で断る」一覧に、無効な間隔（MC-33 の 61・負・NaN）、`null` の UTI（R2-7）、未知のビット（R-14）が無い。MC-33 の行では入口と書いているので、0 章と食い違う | `Map` の `interval`・`patterns`、`Str`:11-17 | D-2 に並べる |
| R2-13 | C | MC-21・MC-24・MC-25〜27 | 検出の文字列を誰が置くか（Player の `Copy` か手伝い役か）が書かれていない。手伝い役が書くと `DetectValues` は確認が出うる。MC-24 の値は Player の `Info.plist` の `EnablePasteboardPrivacyDeveloperPreview` にも依る（1a-11 は読み手にだけ入れた） | `1a`:34・160・188 | 「検出の文字列は Player が `Copy` で置く。Player にはその設定を入れない」を基本情報か 2 章の頭に書く |
| R2-14 | C | MC-46 | `Instance` の取得は確かめられない（主スレッドの外で GameObject を作りうる）。worker からは、主スレッドで取った参照で `Copy` を呼ぶ、と書く | `C#`:20-23 | 呼び出しの列に書き足す |

## 3. 区分ごとの数

| 区分 | 数 | ID |
|---|---|---|
| A1 | 1 | R2-1 |
| A2 | 2 | R2-2、R2-3 |
| B | 5 | R2-4〜R2-8 |
| C | 6 | R2-9〜R2-14 |

レビュー v1 の 38 件の判定: 直った 18、一部 12、直っていない 4（R-10・R-18・R-22・R-26）、直さない理由が妥当 4（R-11・R-14・R-17・R-24。R-14 は注つき）。A1 の 3 件（R-1・R-2・C-1）のうち R-2 だけが一部で、残りが R2-1。

## 4. 確かめて問題が無かったこと（v2 で変わった所）

- D-1 の向き（`Pay`:323 の `LocalOnly = true` が既定、`H`:179-180 の 0 がこの Mac の中だけ）と行番号
- D-2 の「入口で断ると完了を呼ばず、戻る前に `release`」（`H`:32-35）。1.x で空の絞り・空のパターン・空の内容・空の表現が完了で返ること（C# はどれも確かめない）
- MC-5・MC-40 の `NONE` と `NULL`（`Str`:11-18、`Repo2`:147-152、MacLibrary の `readData` も型を確かめない）
- MC-15: `PlainText` は `public.utf8-plain-text` の UTF-8 のバイト（`Pay`:207・412）なので、書いたバイトと比べられる
- MC-22 の 67587 → `detectionDenied` → `READ_NOT_ALLOWED`（10）。1a-11 で `detectMetadata` が確認なしに 67587 を返した記録（`1a`:162・170）
- MC-24 の 1a-11 の値（26 で 0、15 で 1）と `H`:120 の `UNAVAILABLE`
- MC-25〜27 の写し違いの捕まり方（序数で写すと C# の 4・5 が `H` の 1<<4・1<<5 に入れ替わり、8・9・10 が便・金額・荷物に回る）。`Map` の `patternBits` は名前で写しているので、`2.0.0` のネイティブの側は正しい
- MC-31 の 1 回の見込み（`Mon1`:154-166）。`2.0.0` の hub の monitor も非活性で止まる（HEAD の `ClipboardChangeMonitor.swift`:168-190、`Hub` の説明）
- MC-32 の「受け手が複数」と、外してから足すと間の変化を落としうること（`Hub` の「monitor stops when the scope's last registration is removed」）
- MC-33b: 1.x は間隔を確かめ、scope を解いてから前を止める（`Mon1`:72-80）。C# も失敗では登録を差し替えない（`C#`:2706-2712）。`2.0.0` の 61 は入口の断り（`Map` の `interval`）
- MC-34: 1.x の停止は冪等（`Mon1`:91-101、`C#` の `StopObserving` の説明）。`2.0.0` の外しは `void`（`H`:285-287）
- MC-38: 開始と停止は 1 つの鍵（`MacClipboardConstants.cs`:63-68、`C#`:2032-2038・2092-2099）。`2.0.0` で開始の前に外すと `CANCELED`（`Rcv` の `start`）
- MC-35 の初回 True（`Trk1`:28-32、`H`:272-273「The first check of a scope gives 1」）
- MC-45 の 1504 と `INVALID_TYPE`（完了。入口は型の文字列を写すだけ）
- MC-46〜48 のコード（9003・9005・9004）と、worker の断りが主スレッドで配られること（`C#`:610-628）
- 5 章の「同じ項目の同じ型」の理由（`Pay`:184-194）
