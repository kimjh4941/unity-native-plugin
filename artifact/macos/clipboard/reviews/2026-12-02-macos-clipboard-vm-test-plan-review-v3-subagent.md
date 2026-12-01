# macOS Clipboard の VM のテストの項目の表 v3 のレビュー v3（サブエージェント）

- 記録日: 2026-12-02
- 対象: [../designs/2026-12-02-macos-clipboard-vm-test-plan-v3.md](../designs/2026-12-02-macos-clipboard-vm-test-plan-v3.md)（以下「表」）。v2 との差分だけを見た
- レビュアー: サブエージェント（general-purpose）。ファイルを読み、git と grep を使っただけ。Unity・xcodebuild・tart・ssh・アプリは動かしていない
- 範囲: (a) レビュー v2（[サブエージェント](2026-12-02-macos-clipboard-vm-test-plan-review-v2-subagent.md) R2-1〜R2-14、[Codex](2026-12-02-macos-clipboard-vm-test-plan-review-v2-codex.md) C2-1〜C2-3）の直り方、(b) v3 で変わった・足された所（0 章 D-1・D-2・D-3、MC-16・25〜27・33b・36・36b・46・48・49、6 章・8 章）
- 区分: A1 = 1.x の予想の具体的な誤りか、1.x と `2.0.0` の差の見落としで、file:line の根拠があり、VM の回（と表が求める EditMode の試し）では見つからない。A2 = 回で見つかる。B = 抜け。C = 書き方

## 0. 根拠の略号

| 略号 | 中身 |
|---|---|
| `C#` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Clipboard/MacClipboardManager.cs` |
| `Pay`・`Rdr` | 同じフォルダーの `MacClipboardPayloads.cs`・`MacClipboardJsonReader.cs` |
| `Br1`・`UMCM1` | native-toolkit `8f06a8a1` の `mac/UnityMacPlugin/UnityMacPlugin/Clipboard/UnityMacClipboardManagerBridge.m`・`.../UnityMacClipboardManager.swift` |
| `Mon1`・`Trk1`・`Mpr1`・`Repo1` | `8f06a8a1` の `mac/MacLibrary/MacLibrary/Clipboard/Presentation/ClipboardChangeMonitor.swift`・`.../Application/UseCase/ClipboardChangeTracker.swift`・`.../Data/Repository/ClipboardMappers.swift`・`.../Data/Repository/ClipboardRepositoryImpl.swift` |
| `H` | native-toolkit `dist/1.15.0/mac/include/NativeToolkitC/Clipboard.h` |
| `Map`・`Rcv`・`Str` | native-toolkit HEAD（`d600b523`）の `mac/MacLibraryCApi/MacLibraryCApi/Clipboard/ClipboardMapping.swift`・`.../Clipboard/ClipboardReceiver.swift`・`.../Common/CApiString.swift` |
| `Hub`・`Mon2`・`MCM2` | HEAD の `mac/MacLibrary/MacLibrary/Clipboard/Presentation/ClipboardChangeHub.swift`・`.../Presentation/ClipboardChangeMonitor.swift`・`.../Manager/MacClipboardManager.swift` |
| `Rv1` | [レビュー v1（サブエージェント）](2026-12-02-macos-clipboard-vm-test-plan-review-v1-subagent.md) |

## 1. レビュー v2 の指摘の直り方

| 指摘 | v2 の区分 | 判定 | 見たところ |
|---|---|---|---|
| R2-1 | A1 | 直った | D-1 の試しが 3 つ（null → `NULL` か 0、`PrivacyPreservingDefault`・`Create(true)` → 0、`Create(false)` → 1）。反転を忘れた写しは `Create(true)` で 1、`Create(false)` で 0 になり、どちらかで落ちる。`Pay`:323・330 の行番号、`H`:179-186 の向き（0 がこの Mac の中だけ）も合う。`Append` は 1.x・`2.0.0` とも選択肢を取らない（`C#`:1089-1092、`H` の `ntk_clipboard_append_async`）ので、ほかに写しの口は無い |
| R2-2 | A2 | 直った（注 R3-5） | MC-36 は `ClipboardChanged` を待ってから確かめるので時間の競りが無くなった。MC-36b の 1.x の予想（True・False、イベント 0）は `Mon1`:78-88（再開始で今の count を基準にする）・103-113（眠ってから tick）・135、`Trk1`:28-32、`8f06a8a1` の `MacClipboardManager.swift`:115-121（確かめと監視が同じ追跡）で合う。`2.0.0` も `H`:272-273 と `MCM2`:129-136 で同じ。前提の書き足しは R3-5 |
| R2-3 | A2 | 直った | MC-26 を「記録する」にし、取れなければ便名か荷物の番号に替える形にした。3 つの循環（`Pay` の序数 8・9・10 と `H`:108-110）のどれか 1 つが 1.x で取れれば、序数で写す誤りは要求でも結果でも捕まる（数えて確かめた）。3 つとも取れない回の書き方（「力が無い」と残す）は無いが、害は小さい |
| R2-4 | B | 一部 | MC-48 に「その回の最後」と `s_isTerminated` を書いた（`C#`:31-36・84・384・481 と合う）。ただし表では MC-49 が MC-48 の後に並び、6 章は「MC-1〜49 を足す」だけで順を書いていない（R3-3） |
| R2-5 | B | 直っていない | 入口の断りと単一の実行の印の関係（`Rv1` の R-10）に項目も理由も無い。8 章は R-10 を別の中身と取り違えている（R3-4） |
| R2-6 | B | 直った | MC-25〜27 で `DetectValues` も 1 つの型だけで求める。`DetectValues` の要求だけを序数で写すと、メールだけの要求が `PHONE_NUMBER`（`H`:105）になり値が空になって捕まる。結果の側は鍵の名前の JSON（`H` の `ntk_clipboard_values_fn`）なので、要求の側だけを見れば足りる |
| R2-7 | B | 一部 | MC-49 を足した。1.x の予想は「記録する（C# の確かめか、ブリッジの 1302 か）」で、コードから 1302 と決められ、「C# の確かめ」は C# 自身の説明と食い違う（R3-3） |
| R2-8 | B | 直った（注 R3-7） | MC-16 を足した。1.x は大きさ 0 の表現を断らない（`8f06a8a1` の `ClipboardContentValidator.swift`:44-76 は空の内容・空の表現・型・大きさだけ）。読んだ `""` は `Rdr`:344-350 で長さ 0 になり `byte[0]` になる。`2.0.0` の書き込みは `H` の `ntk_clipboard_representation`（size 0 なら data が `NULL` でよい）で通る |
| R2-9 | C | 直った | 6 章が「MC-1〜49」になった |
| R2-10 | C | 一部 | 区分を「B・C」に直した。ただし直していないものは今も 1 行にまとめたままで、R-10 の中身を取り違えている（R3-4） |
| R2-11 | C | 直っていない | 5 章の #21 の理由は v2 のまま。8 章にも理由が無い（R3-4） |
| R2-12 | C | 一部 | D-2 に「正しくない間隔・null の UTI・知らないビット」を足した。ただし表の行が崩れて D-2 の扱いが D-3 の行に入った（R3-1）。「知らないビット」の 1.x の扱いの書き方も合わない（R3-2） |
| R2-13 | C | 直った | 6 章に「検出の文字列は Player が `Copy` で書く」「Player に `EnablePasteboardPrivacyDeveloperPreview` は入れない」。MC-25 の行にも書いた |
| R2-14 | C | 直った | MC-46 に「main で取った `Instance` を使い」。`C#`:19-22 と合う |
| C2-1 | A1 | 直った | R2-6 と同じ |
| C2-2 | B | 直った | R2-2 と同じ。MC-36 の `2.0.0` の列は「同じ」になり、v1 の R-24 もここで片付いた |
| C2-3 | B | 直った | MC-33b は登録 A の開始の完了を待ち、別の登録 B で 61 を求め、A=1・B=0 を分けて見る。1.x は `Mon1`:72-75 で間隔を確かめてから止め（失敗なら前の監視が残る）、C# は `C#`:2703-2712 で成功のときだけ `s_onChanged` を差し替え、失敗では pending を捨てる。イベントは active の枠だけに届く（`C#`:971-972）。MC-33 の 0（`2.0.0` で成功）と切り離したので、`Rv1` の R-9 の後半も片付いた |

判定: 直った 11（R2-1・2・3・6・8・9・13・14、C2-1・2・3）、一部 4（R2-4・7・10・12）、直っていない 2（R2-5・R2-11）。A1 の 2 件（R2-1・C2-1）はどちらも直った。

## 2. 新しい指摘

| ID | 区分 | 該当 | 内容 | 根拠 | 直し方の案 |
|---|---|---|---|---|---|
| R3-1 | C | 0 章 D-2・D-3 | **表の行が崩れ、D-2 の扱いが見えなくなっている。** 見出しは 3 列だが、D-2 の行（表 25 行）は 2 列しかなく、D-3 の行（26 行）は 4 列で、4 列目に D-2 の扱い（「各項目の `2.0.0` の列で、C# が失敗の結果を 1 回作るかを…表は『C# の包みが 1 回だけ返す』を期待にする（C-5）」）が入っている。Markdown では余った列は捨てられるので、D-2 は扱いの欄が空に、その決めごとは表から消えて読める。「v2 からの変更」にも D-3 を足したことが書かれていない | 表 23〜26 行（列の数を数えた: 3・2・4） | D-2 の行の末尾に扱いを戻し、D-3 の行を 3 列にする。「v2 からの変更」に「D-3 を足した（R-14 の注）」を書く |
| R3-2 | B | 0 章 D-2・D-3 | **列挙に無い値の 1.x の扱いは「完了で返す」ではなく、C# が `9002` で断る。コードから決められるのに D-3 は「1.x の扱い」を空けている。** 1.x にビットは無く、C# が `ToRawValue` の辞書で名前に変える。列挙に無い値は `KeyNotFoundException` になり、`DetectPatterns`・`DetectValues` の JSON を作る段の catch で `BridgeUnavailable`（9002）の結果を `DispatchRejectedResult` で返す。ネイティブには届かず、単一の実行の印（`TryBeginOperation`）を取る前なので `Busy` も絡まない。D-2 の「1.x は…知らないビットを完了で返す」はこれと合わない。写し方の設計で 1.x と同じ番号を返すか（9002 は「始められなかった」の番号で、意味は合わない）を決めるには、この事実が要る。VM の項目には無い（8 章）ので、回では見つからない | `Pay`:471-472、`C#`:1635-1646（`DetectPatterns`）・1710-1721（`DetectValues`）・1649・1724（印はその後）・584-599、`MacClipboardErrorInfo.cs`:156 | D-2 の 1.x の一覧から「知らないビット」を外し、D-3 に「1.x は `DetectPatterns`・`DetectValues` とも C# が `9002`（ネイティブに届かず、印も取らない）」と書く。D-3 が両方の操作に掛かることも書く |
| R3-3 | B | MC-49（と MC-48 の順） | **`ReadData(null)` の 1.x はコードから `success=0 code=1302` と決まる。「C# の確かめか」は C# 自身の説明と食い違い、しかも表では MC-49 が MC-48（破棄。その回の最後）の後に並ぶ。** C# は UTI を確かめないと明記し（「a null or empty one is rejected natively with ContractViolation」）、P/Invoke の `null` は `NULL` で渡り、ブリッジの `NTStr` が `nil` にし、Swift の `guard let utType, !utType.isEmpty` が `contractViolation`（1302）を返す。MC-40（空の UTI、実機 #17c の 1302）と同じ道。表の順のまま流すと MC-49 は 9004（`ManagerDestroyed`）になり、予想の「C# の確かめ」に読めてしまい、1.x の記録が誤ったまま残りうる | `C#`:1263-1265・1290（印を取ってからネイティブ）、`Br1`:13-15・82-86、`UMCM1`:182、`MacClipboardErrorInfo.cs`:86 | MC-49 の 1.x を「`success=0 code=1302`（MC-40 と同じブリッジの断り。C# は確かめない）」にする。MC-49 を MC-48 より前に置くか、4 章の頭に「MC-48 は 4 章の最後（MC-49 の後）」と書き、6 章の手順の作りにも入れる |
| R3-4 | C | 8 章 | **8 章の「R-10（スナップショットの型の数の比べ方）」は R-10 の中身と違う。** `Rv1` の R-10 は「入口の断りが同期になることと単一の実行の印の関係（項目 0 の `Copy` と同じフレームの正しい `Copy`）」で、R2-5 がその直っていないことを挙げた。取り違えたため、R2-5 は直りも理由も無いまま 8 章で片付いたように読める。R2-11（5 章の #21 の理由）も直さず理由も無い。8 章の見出しも「レビュー v1 で」のまま | `Rv1` の R-10（47 行）・R-22（59 行）、レビュー v2（サブエージェント）の R2-5・R2-11、表 117・124 行 | 8 章の見出しを「レビュー v1・v2 で直さなかったもの」にし、R-10（R2-5）と R2-11 を 1 行ずつ、区分と理由と扱う所を付けて書く。スナップショットの型の数の比べ方が別の指摘（`Rv1` の R-22 の MC-6 の中身か）なら、その番号に直す |
| R3-5 | C | MC-36b | **前提として「開始の完了を待ってから書く」「確かめは 1 回ずつ完了を待つ」を書く。** `2.0.0` の hub は同じ scope の登録のうち最も短い間隔で poll する。C# が MC-32 の注どおり「新しい受け手を足してから古い受け手を外す」写しにすると、古い 0.5 秒の登録を外すまでは 0.5 秒で poll が続く。開始の完了の前に手伝い役が書くと、poll が先に変化を取り、イベント 1 回・確かめ False・False になり、追跡の共有が壊れた形と見分けられない。また `CheckForegroundChange` は単一の実行で、同じフレームの 2 回目は 9001 | `Hub`:19-20・74-80・99-110、`MCM2`:642-645、`Rcv`:65-67（C の受け手 1 つが hub の登録 1 つ）、`C#`:1931（`CheckForegroundChange` の単一の実行の印）、`Mon1`:78-88 | MC-36b の呼び出しを「間隔 60 秒で `StartObserving` し、開始の完了を待つ → 手伝い役が書く → `CheckForegroundChange` を、完了を待って 2 回 → 65 秒待つ」にする |
| R3-6 | C | MC-33b | `2.0.0` の列の「同じ」は、B の失敗の番号まで同じと読める。MC-33 の行では 61 は入口の `INVALID_PARAMETER`（`done` は来ない）で、番号の写しは写し方の設計で決めるとしている | `H`:279-283、`Map` の `interval`（「a negative value, NaN or above 60 seconds is INVALID_PARAMETER」）、表 73 行 | 「A=1・B=0 は同じ。B の失敗の作り方と番号は MC-33 と同じく写し方の設計で（D-2）」にする |
| R3-7 | C | MC-16 | 1.x の予想は `ReadData` の結果だけを挙げるが、`Copy` そのものの結果も残す。1.x は `NSPasteboardItem.setData` が `false` を返すと `invalidTypeIdentifier`（1504）にするので、AppKit が空のデータを断れば MC-16 は `Copy` で 1504 になる（未測定）。また「既知の差分の候補」は AppKit の `data(forType:)` が空の `Data` を返すときだけ成り立つ（`nil` を返すなら 1.x も `2.0.0` も「無い」で同じ） | `Mpr1`:23-37、`Repo1`:148-152（`data(forType:)` をそのまま返す）、`H` の `ntk_clipboard_bytes_fn`（「empty data is an ntk_bytes of size 0」） | 1.x の欄を「記録する: `Copy` の `success`・`code` と、`ReadData` の `Data` が null か長さ 0 か」にする |

## 3. 区分ごとの数

| 区分 | 数 | ID |
|---|---|---|
| A1 | 0 | なし |
| A2 | 0 | なし |
| B | 2 | R3-2、R3-3 |
| C | 5 | R3-1、R3-4〜R3-7 |

## 4. 確かめて問題が無かったこと（v3 で変わった所）

- D-1 の 3 つの試しの期待値と `Pay`:323・330 の行番号。`BuildOptionsJson` は null を null のまま渡す（`MacClipboardJsonBuilder.cs`:87-90）
- D-2 の 1.x の一覧のうち、空の絞り・空のパターン・空の内容・空の表現・正しくない間隔（`Mon1`:72-75）・null の UTI（`UMCM1`:182）がネイティブの完了で返ること。`2.0.0` で null の UTI が入口の `INVALID_PARAMETER`（`Map` の `type` → `Str`:11-17）、未知のビットが入口の `INVALID_PARAMETER`（`Map` の `patterns`）
- D-3 の算術: C# の `uint` のシフトは下位 5 ビットを使うので `1u << 99` は `1u << 3`、`H`:104 の `LINK`
- MC-25〜27: 序数で写したときの入れ替わり（C# の 4・5 と `H`:104-105、8・9・10 と `H`:108-110）を、`DetectPatterns` と `DetectValues` の両方で、要求の側でも結果の側でも捕まえる。`Map` の `patternBits` は名前で写すので、ネイティブの側は正しい
- MC-33b の 1.x の予想（`Mon1`:72-88、`C#`:2041-2046・2703-2712・971-972）
- MC-36 の待ち方で poll が先に取ることが決まり、1.x・`2.0.0` とも False・False（`Trk1`:28-32、`H`:272-273）
- MC-36b の 1.x の予想。1.x の再開始は `stop()` の後に今の count を追跡に入れる（`Mon1`:78-88）ので、書く前の基準は開始の時の count。`2.0.0` の hub の `reschedule` も追跡の count を保つ（`Hub`:76-77・108-109）
- MC-46 の 9003（`C#` の確かめの順は主スレッドが先）と、worker からの断りが主スレッドで配られること（`C#`:601-628）
- MC-48 の 9004 と、破棄の後はそのプロセスで戻らないこと（`C#`:31-36・384。戻すのはプロセスの始まりの 481 行だけ）
