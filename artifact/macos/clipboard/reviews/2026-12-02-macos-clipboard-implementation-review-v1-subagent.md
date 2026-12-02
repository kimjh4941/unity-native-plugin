# macOS Clipboard の C ABI 2.0.0 への移行 実装レビュー v1（サブエージェント）

| 項目 | 内容 |
|---|---|
| 対象 | `68e0610`（feat(macos): Clipboard on native-toolkit 2.0.0's C ABI (stage 3)）。`git diff 68e0610~1 68e0610` |
| 照らしたもの | 設計 v5（D-1〜D-11、3 章、4 章）、`Clipboard.h`・`Common.h`、native-toolkit の `mac/MacLibraryCApi/MacLibraryCApi/Clipboard/*.swift`（`ClipboardReceiver`・`ClipboardMapping`・`ClipboardHandles`）と `Common/CApiString.swift`・`Handle.swift`、`MacLibrary` の `ClipboardChangeHub.swift`、1.x（native-toolkit `8f06a8a1` の `ClipboardTypeIdentifierValidator`・`ClipboardContentValidator`・`ClipboardError`、`68e0610~1` の C# Manager と `MacClipboardJsonBuilder`）、項目の表 v5、Share の実装レビュー v1 の対応 |
| やり方 | 読みだけ。Unity のビルドとテストは回していない。Player だけのコード（`#if UNITY_STANDALONE_OSX && !UNITY_EDITOR`）の組み立ては、結果 v1 の VM の 4 回（15・26 × Mono・IL2CPP）の通過を根拠にし、自分では組んでいない |

## 0. 確かめて問題が無かったもの（指摘ではない）

- 構造体 7 つの並びと大きさ（`Scope`・`CreateRequest` 24、`Representation` 32、`Item`・`WriteContent`・`Ownership` 24、`WriteOptions` 16）はヘッダーの `#pragma pack(8)` と一致。コールバックの型 12 と宣言 38（Common の 6 を含む）の引数の型も一致（`ntk_clipboard_patterns`・`metadata_types` は `uint`、検出の `request_id` は 2 つ目の `ulong`）
- D-3 の写し（`ToCode`）は `ClipboardMapping.swift` 268〜288 行の逆として全行正しい。WRITE_REJECTED の Copy/Append、INVALID_PARAMETER の Snapshot/StartObserving/その他の分けも正しい。名前は C# 側で空・空白を断つ（`MacPasteboardScope.RequireName`）ので、C の `requiredName` の INVALID_PARAMETER（→1599）には届かない
- `IsValidTypeIdentifier` は 1.x の `isValid` と同値（Swift は書記素単位だが、受け入れるのは ASCII の英数字・`-`・`.` だけなので、UTF-16 単位の C# と結果が変わる入力は無い）。`CheckContent` の順も 1.x と同じ（1.x の 1506・総量の確かめは 100 MiB・200 MiB で、C# の 9007〈32 MiB〉が先に断つので届かない）
- ハンドルの解放: Read・ReadData・Snapshot・CreatePasteboard・DetectValues・DetectMetadata・変化のイベントは、破棄の後に捨てる道も含め `finally` で 1 回だけ解放する。値の無い完了（Copy・Append・Clear・Remove・検出のビット・AccessBehavior・確かめ）は解放するものが無い
- 受け手: `add_change_listener_async` は拒みで `*out_listener` を NULL にする（`ClipboardReceiver.swift` 404 行）。受け付けた受け手は、`done` の失敗（`AbandonPending`）、差し替え（`Promote` で前を）、停止、破棄（今と待ち）のどれか 1 つの道で 1 回だけ外れ、外す前に 0 にしている。`done` の失敗の後も外す（C 側は `passRetained` を `listener_remove` で放すので、外さないと漏れる）のも正しい
- 単一の実行の印: 後で出す道（`FailLater`・`CompleteLater`）は印を持ったまま、受け付けた呼び出しは完了で、例外はすぐ、それぞれ 1 回だけ `Fire*` を通る。二重に出す道・出さない道は見つからなかった
- C ABI は入口で全部を深く写す（`ClipboardMapping.swift` 27〜31 行）ので、`InvokeNative`・`AddListenerNative`・`CheckForegroundChangeNative` が呼び出しの直後に `FreeAll` するのは安全
- Append の完了の change count は `MacLibrary` の append の ownership の値（`ClipboardReceiver.swift` 195〜198 行）で、1.x と同じ（MC-2）
- 空の表現の `read_result_data` は NULL でない（`HandleBuffer` は大きさ 0 でも 1 バイト確保。`Handle.swift` 12〜17 行）ので、`ReadReadResultNative` 304 行の「NULL なら投げる」は空の表現で誤って働かない
- IL2CPP: コールバックの入口は静的メソッド＋`MonoPInvokeCallback`＋静的な欄の delegate、`extern` への delegate（`RemoveListener` など）、`List<Later>`・`Func<IntPtr, SnapshotValues>` の具体化、列挙を鍵にした `Dictionary` はいずれも既存の手本と同じ形で、VM の IL2CPP の 2 回で MC-30〜38（受け手の足し・外し）と読みの各道が通っている
- 4 章の試しの一覧は、EditMode・Editor の PlayMode とも全部ある（D-5 の 5 つ、D-8 の 7 つ、D-4 (f) の 2 つ、ポンプの作り直し、段ごとの例外、D-9）

## 1. 指摘

| ID | 区分 | 場所 | 何が違うか | 起きる場面 | 直し方の案 |
|---|---|---|---|---|---|
| R-1 | C | `Runtime/macOS/Clipboard/MacClipboardManager.cs` 1776〜1781 行（`StartObserving` の XML） | 「A successful restart sets the scope's change tracker to the current change count, as 1.x did.」と言い切っているが、内部の確かめが入口で拒まれたとき（2431〜2435 行）と完了で失敗したとき（2453〜2456 行）は基準を戻さずに成功を出す（D-8 どおり） | 内部の確かめが UNAVAILABLE などで失敗した再開始の後、利用者は基準が戻ったと思って `CheckForegroundChange` の True を読み違える（実害は小さい） | 「…sets the tracker to the current change count, as 1.x did, unless that reset itself fails (logged)」のように例外を書く |
| R-2 | C | `Tests/PlayMode/MacClipboardManagerIntegrationTests.cs`（`CompleteInternalCheck` の呼び出しは 160・161・1461・1522・1653・1677・1793・1816 行で、すべて `None`） | D-8 の「内部の確かめが失敗しても同じく進める」のうち、**完了で失敗**する道（`CompleteInternalCheck(gen, error≠NONE)`）の試しが無い。入口の拒み（`TheRestartsCheck_RejectedAtEntry_StillStarts`）はある。4 章の必須の一覧には入っていないので B にはしない | 2445〜2465 行の分岐が将来「失敗なら開始を失敗にする」に変えられても試しが落ちない | `CompleteInternalCheck(generation, ErrorUnavailable)` で開始が成功し、前の受け手が 1 回外れ、印が外れることを見る試しを 1 つ足す |
| R-3 | C | 設計 v5 D-4（順の文）と `MacClipboardManager.cs` 1562〜1568・1621〜1627 行 | 設計の D-4 は「9007 → (b) 9002 → 9001 → (a)・(c)」で、列挙に無いパターンの 9005 を (c)（9001 より後）に置いている。コードは 9005 を印より前（段 5）で断つ。1.x は `BuildPatternsJson` の `ToRawValue` が `KeyNotFoundException` を投げ、`TryBeginOperation` より前に 9002 を出していた（`68e0610~1` の Manager 1517〜1530 行、`MacClipboardJsonBuilder.cs` 165〜173 行で確かめた）ので、**コードが 1.x の順で正しく、設計の文が違う**。common.md と結果 v1 もコードの順を書いている | `DetectPatterns` が待ちの間に `(MacClipboardDetectionPattern)99` を含む 2 回目: コードは 9005、設計の文どおりなら 9001 | 設計 v5 の D-4 の順の文を「9007 → (b) 9002 → 列挙に無いパターン 9005・名前の U+0000 1505 → 9001 → (a)・(c)」に直す（次の版か、結果 v1 の注で） |
| R-4 | C | `MacClipboardManager.cs` 1891〜1899 行（`StopObserving` の `nativeCall`） | `s_currentListener` を 0 にしてから `RemoveListener` を呼び、その後で `s_currentGeneration`・`s_onChanged` を空にしている。`RemoveListener` が投げると、ハンドルは失われたのに世代と受け口は残り、9002 で停止を失敗にする。外れていなければイベントは届き続け、もう外す手段が無い | Editor の偽の表で `RemoveThrows` を入れたときだけ。Player の `RemoveListener` は P/Invoke で、`IsAvailable` が framework の在りかを確かめた後なので投げない（**Player では起きない**） | 破棄（`StopObservingForTeardown`）と同じく、世代・受け口・ハンドルを先に全部空にしてから外す。あるいは `finally` で空にする |
| R-5 | C（native-toolkit 側） | native-toolkit `Common/CApiString.swift` 80 行・`Clipboard/ClipboardHandles.swift` 121〜126 行、C# は `MacClipboardNative.cs` 300〜304 行 | C の出力は型名の U+0000 を U+FFFD に替えて列挙する一方、`read_result_data` は元の名前（U+0000 入り）の辞書を引くので、列挙された型のデータが NULL になる。C# はそれを「a listed type has no data」として投げ、`Read` 全体が 1599 になる。1.x の JSON の橋は同じ貼り付け板を読めた見込み | ほかのアプリが U+0000 を含む型を貼り付け板に置き、こちらが `Read` した時。**未検証**: 1.x の `ClipboardTypeIdentifierValidator` の注によれば `setData(_:forType:)` は UTI の形でない型を断つので、置ける経路があるか自体が分からない | C# で回避せず（feedback_native_toolkit_bugs）、根拠を添えて native-toolkit に頼む（`readData` を列挙と同じ写しの名前で引く）。頼むまでの間は既知の差分の候補として結果に書く |
| R-6 | C | `MacClipboardManager.cs` 2413〜2436 行・2548〜2552 行 | 最初の開始と、**別の scope への**再開始では、新しい受け手がハブに入ってから内部の確かめが走るまでの間に新しい scope で起きた変化は、待ちの世代のイベントとして捨てられ、続く内部の確かめが同じ基準を今の count に進めるので、二度と届かない（同じ scope の再開始なら今の受け手が届ける） | 開始の成功より前の変化。1.x も基準を戻した時より前の変化は知らせず、開始の完了の前の変化は約束していないので欠陥とは言えない。窓は main queue の 1〜2 回分 | 振る舞いは変えず、`StartObserving` の XML に「the start result is the point from which changes are reported」の旨を足す程度でよい |
| R-7 | C | `Assets/NativeToolkitMacHarness/Runtime/MacHarnessSteps.Clipboard2.cs` 107〜122 行 | Share の実装レビュー v1 の対応で「ハーネスが各項目の後に表が空に戻ったかを見ない（R-7）。ハーネスに足すかは Clipboard の段でまとめて決める」としていたが、この段で決めた記録が結果 v1 にも項目の表 v5 にも無い。Clipboard は印（`s_inFlight`）・待ちの受け手・後で出す列を持つので、VM で項目の後に残っていないかを見る意味が Share より大きい | 例えば VM でだけ起きる `done` の欠落で印が残っても、次の項目が 9001 で落ちるまで気付けない | 決めて記録する。足すなら、項目の後に `IsInFlight`・待ちの受け手・後の列が空か（Player からは internal を読めないので、ハーネス用の読み口が要る）を見る |
| R-8 | C | `MacClipboardCApi.cs` 196〜198 行 | 「release is always NULL (D-1)」とあるが、D-1 は release に触れていない（関係するのは D-2 の `user_data` と D-9）。`out_request_id` を NULL にする理由（取り消しを公開しない）も設計に根拠の行が無い | 読み手が D-1 を探して迷う | 設計の節を指し直すか、「user_data is 0 or a generation, nothing to free (D-2)」のように理由そのものを書く |
| R-9 | C | `Tests/Runtime/MacCApiDeclarationTests.cs` 203 行 | `TheDialogCallbacksHaveTheHeadersSignatures` が Share と Clipboard の 12 型も見ている | 失敗の報告の名前が誤解を招く | `TheCallbacksHaveTheHeadersSignatures` などに改名する |
| R-10 | C | `MacClipboardManager.cs` 693 行（`TryPassGuards` の `EnsurePump`）・991〜998 行、547〜548 行（`LiveDispatcher`） | `EnsurePump` は破棄の確かめより前に走るので、破棄の後の呼び出しでも、出すものが無いのにポンプの GameObject を作る。利用者が自分の `OnDestroy`・`OnApplicationQuit` から操作を呼ぶと、終了の途中で GameObject を作る（`LiveDispatcher` がディスパッチャーを取り直す時も同じ） | 終了の途中の呼び出しで Unity が「Some objects were not cleaned up」を出す見込み（**未検証**） | `EnsurePump` を破棄の確かめの後に移す（設計 D-5 の「主スレッドの確かめの後、単一の実行の確かめより前」は満たしたまま）。終了の途中は作らない（`Application.isQuitting` 相当の印）かは任意 |

## 2. 数

| 区分 | 数 | ID |
|---|---|---|
| A1 | 0 | なし |
| A2 | 0 | なし |
| B | 0 | なし |
| C | 10 | R-1〜R-10 |

設計 v5 の決定（D-1〜D-11）、3 章の振る舞い、4 章の試しの一覧から外れたコードは見つからなかった。R-3 は設計の文の誤りで、コードは 1.x の順に合っている。R-5 は native-toolkit 側の写しの食い違いで、起きる経路があるかは確かめていない。
