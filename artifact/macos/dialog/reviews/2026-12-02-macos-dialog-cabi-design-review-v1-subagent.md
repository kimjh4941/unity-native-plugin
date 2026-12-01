# macOS Dialog の C ABI `2.0.0` への写し方の設計 v1 のレビュー（サブエージェント）

- 記録日: 2026-12-02
- 対象: [../designs/2026-12-02-macos-dialog-cabi-design-v1.md](../designs/2026-12-02-macos-dialog-cabi-design-v1.md)（以下「設計」）
- 観点: (1) C ABI の事実（F-1〜F-10）と各決定の理由の正しさ、(2) 「同じ」とした 1.x の振る舞いが本当に同じか、既知の差分が揃っているか、(3) マーシャリングとコールバックのメモリ・GC・スレッドの安全（Mono・IL2CPP）、(4) V-1〜V-3 が誤った構造体・誤った写し・解放漏れを見つけるか、(5) 抜け
- レビュアー: サブエージェント（general-purpose）。ファイルを読み、git と grep を使っただけ。Unity・xcodebuild・tart・ssh・アプリは動かしていない
- 区分: A1 = 具体的な壊れ方で file:line の根拠があり、予定の確かめ（V-1〜V-3）では見つからない。A2 = 予定の確かめで見つかる壊れ方。B = 抜け。C = 書き方
- 件数: **A1 2（R-1、R-2）、A2 1、B 14、C 4**（計 21）

読んでいて気づいたこと（指摘ではない）:

- native-toolkit の作業ツリーに、`DialogMapping.swift`（負の weight の範囲の確かめ）と `DialogEntryTests.swift`（weight -1・`.min` の行）の**コミットされていない変更**がある。パッケージに固定した xcframework は `b9eabeb2` から組まれていて、その版には直しが入っていない（R-2）
- `Runtime/macOS/Dialog/MacDialogCApi.cs` が未追跡で既にある（実装が進んでいる）。このレビューは設計だけを対象にし、そのファイルは読んでいない

## 0. 根拠の略号

| 略号 | 中身 |
|---|---|
| `Design` | `artifact/macos/dialog/designs/2026-12-02-macos-dialog-cabi-design-v1.md` |
| `Plan` | `artifact/topics/macos-c-abi-2/designs/2026-12-01-macos-c-abi-2c-plan-design-v2.md` |
| `Table` | `artifact/macos/dialog/designs/2026-12-02-macos-dialog-vm-test-plan-v3.md` |
| `H` | パッケージの `Plugins/macOS/mac-native-toolkit-capi-2.0.0.xcframework/macos-arm64_x86_64/MacLibraryCApi.framework/Versions/A/Headers/NativeToolkitC/Dialog.h` |
| `Map` | native-toolkit `mac/MacLibraryCApi/MacLibraryCApi/Dialog/DialogMapping.swift`（`b9eabeb2` と HEAD は同じ。作業ツリーは R-2 の直しが入りかけ） |
| `Recv` | native-toolkit `mac/MacLibraryCApi/MacLibraryCApi/Dialog/DialogReceiver.swift` |
| `Resp` | native-toolkit `mac/MacLibrary/MacLibrary/Dialog/Presentation/DialogResponseMapper.swift` |
| `Alert20` | native-toolkit `mac/MacLibrary/MacLibrary/Dialog/Presentation/AlertPresenter.swift` |
| `Resolver` | native-toolkit `mac/MacLibrary/MacLibrary/Common/Presentation/PresenterResolver.swift` |
| `Layout` | native-toolkit `mac/MacLibraryCApiTests/StructLayoutTests.m` |
| `UMDM13` | native-toolkit `git show 8f06a8a1:mac/UnityMacPlugin/UnityMacPlugin/Dialog/UnityMacDialogManager.swift`（1.x の出荷物の元） |
| `Br13` | 同じコミットの `mac/UnityMacPlugin/UnityMacPlugin/Dialog/UnityMacDialogManagerBridge.m` |
| `ML13` | 同じコミットの `mac/MacLibrary/MacLibrary/Dialog/MacDialogManager.swift` |
| `Icon13` | 同じコミットの `mac/MacLibrary/MacLibrary/Dialog/IconConfiguration.swift` |
| `CS` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Dialog/MacDialogManager.cs`（3-S の版） |
| `CS1x` | `git show f74c626^:Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Dialog/MacDialogManager.cs` |
| `Types` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/Dialog/DialogTypes.cs` |
| `IconCS` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/Common/IconConfiguration.cs` |
| `IosMgr` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/iOS/Dialog/IosDialogManager.cs` |
| `HDlg` | `Assets/NativeToolkitMacHarness/Runtime/MacHarnessSteps.Dialog.cs` |

## 1. 指摘

| ID | 区分 | 観点 | 中身 | 根拠 file:line | 直し方の案 |
|---|---|---|---|---|---|
| R-1 | **A1** | (2)(4) | **既定のボタンが 1 つ目でないアラートで、Return が 2 つのボタンに付く。** D-6 は既定でないボタンの `keyEquivalent` の null を NULL のまま渡す。`2.0.0` の `AlertPresenter` は NULL なら何も設定せず AppKit の既定のままにする。AppKit は `addButton(withTitle:)` で **1 つ目のボタンに Return を付ける**（設計自身が MD-4c の期待「1 つ目に Return」でこれを前提にしている）。`[Cancel, OK(既定)]` のような並びでは、1 つ目の `Cancel` に Return が付いたまま、`OK` にも `"\r"` が付く。1.x は null を `""` に変えて 1 つ目の自動の Return を外していたので、Return は `OK` だけだった。`2.0.0` では Return でどちらが押されるか（と、どちらが既定の見た目になるか）が AppKit の順に依り、Return で `Cancel`（取り消しや破壊的でない側）が押されうる。表の項目（MD-1〜4c、HDlg のボタン）はすべて既定が 1 つ目か既定なしなので、V-2 では出ない | `Design`:37（D-6）、`Design`:55、`Table`:40（MD-4c の 2.0.0 の期待）、`Alert20`:76-82、`Types`:34-41、`UMDM13`:93（null → `""`）、`ML13`:654-662、`HDlg`:30-56（既定はいつも先頭） | (a) 「既定のボタンがあり、それが 1 つ目でないときは、1 つ目のボタンの null を `""` にして渡す」（ほかの null は NULL のまま。MD-4b の Escape の差分は残る）か、(b) 1.x と同じく null を全部 `""` にする（MD-4b・4c の差分が消える）。どちらかを D-6 に書く。表に **MD-4d**（`[Cancel, OK(既定)]`、Return の鍵を押して `title=OK index=1`）を足し、15・26 で確かめる |
| R-2 | **A1** | (1)(3) | **負の weight でアプリが落ちる。F-2 の「太さの範囲外は入口で拒む」は、固定した `2.0.0` では正しくない。** `b9eabeb2`（パッケージの xcframework の元）の `weight()` は `Int(value) <= weights.count` だけを見て `weights[Int(value) - 1]` を引くので、負の値は配列の範囲外で Swift のトラップ（プロセスの終了）になる。C# の `Weight?` は公開の欄で、`(IconConfiguration.Weight)(-2)` のようなキャストで D-17 の「値は 1 から順」が 0 以下の負の値を渡す（-2 + 1 = -1）。設計の C# の確かめ（D-4）は enum の範囲を見ない。native-toolkit は作業ツリーで直しかけている（未コミット）が、パッケージの 2.0.0 には入らない。ほかの enum（style・kind・mode・scale・choose）の範囲外は落ちず入口の `INVALID_PARAMETER` になるが、D-10 の「(b) は起きない見込み」も成り立たない（1.x は未知の style を Informational に、読めないアイコンを「アイコンなし」にして表示していた: `UMDM13`:105-116、`Icon13`:96-99） | `git show b9eabeb2:mac/MacLibraryCApi/MacLibraryCApi/Dialog/DialogMapping.swift` 157-161、`Design`:18（F-2）・41（D-10 (b) の見込み）・48（D-17）、`IconCS`:33-44・58、native-toolkit の作業ツリーの `git diff -- mac/MacLibraryCApi/MacLibraryCApi/Dialog/DialogMapping.swift`（未コミット） | C# で `AlertStyle`・`IconType`・`RenderingMode`・`Weight`・`Scale` を `Enum.IsDefined` で確かめ、範囲外は `ValidateDialogOptions` の失敗として呼び出しの中で 1 回（文言を決める）。F-2 に「`b9eabeb2` の weight は負の値で落ちる。C# が渡さない」と書き、native-toolkit の直しが次の固定に入ったかを段 4 の前に確かめる（メモリの決まりどおり、native-toolkit のセッションに根拠を添えて伝える）。EditMode に `(Weight)(-2)`・`(AlertStyle)5` などの行を足す。1.x との差（未知の style・アイコンを黙って既定にしていた）は 3 章の既知の差分に書く |
| R-3 | A2 | (4) | **MD-23 の手順が `2.0.0` で必ず落ちる。** `md-23` は `Tap("OK")`（手伝い役の `alert-tap`）で、1.x では出たアラートを押していた。`2.0.0` は失敗の 1 回だけでアラートを出さない（3 章）ので、`alert-tap` が見つからず `helper alert-tap fail …` が記録され、`Record` がハーネスの不具合として落とす。4 章のハーネスの変更に MD-23 の手順の直しが無い | `HDlg`:81、`HDlg`:408-414（`harnessProblem`）、`Design`:59・76 | 4 章に「MD-23 は手伝い役なし（null の script）にし、`alert-absent` でアラートが出ないことを記録する」を足す |
| R-4 | B | (3) | **コールバックの本体が例外を C へ出しうる。** D-11 は「積むラムダの中でイベントを出す所」だけを `try/catch` で囲む。結果の読み取り（`ReadUtf8OrNull` の `OutOfMemoryException` など）、`UnityMainThreadDispatcher.Instance`（GameObject を作る）、`Enqueue` で投げると、例外がリバース P/Invoke を抜けて Swift に出る（`H`:38 が禁じる。IL2CPP では異常終了）。しかも `_free` の前で投げると handle が漏れる。計画 MU-6 は「本体はすべて try / catch」、iOS の手本は外側の `try/catch/finally` で必ず `_free` する。ヘルプのコールバックも同じ | `Design`:42（D-11）、`H`:38、`Plan`:90、`IosMgr`:260-288 | D-11 を「コールバックの本体全体を `try/catch` で包み、`finally` で `result != NULL` なら `_free`。読めなければ UNKNOWN の完了として 1 回出す（iOS と同じ）」にする。ヘルプのコールバックも全体を `try/catch` |
| R-5 | B | (3)(4) | **予約のバイトと `uint8_t` の写し方が決まっていない。** ボタン（`reserved1[7]`、25〜31）、アラート（`reserved1[3]`、29〜31）、開くパネル（`reserved1[3]`、29〜31）の予約のバイトは 0 でないと入口で拒まれる。Runtime の asmdef は `allowUnsafeCode: false` なので `fixed byte[7]` は書けず、余白に頼るか 1 バイトずつの欄にするしかない。`bool` を使うと blittable でなくなり、`StructureToPtr` が欄ごとに写して余白（`AllocHGlobal` の初期化されていない領域）を書かない。4 章の「全項目の位置」は、欄の無い予約のバイトでは `Marshal.OffsetOf` で確かめられない。V-1 は大きさと位置だけ、V-2 はゴミが 0 でない時だけ（時機に依る）落ちる | `H`:145-152・177-189・194-205、`Map`:80・109・182、`Packages/com.jonghyunkim.nativetoolkit/Runtime/NativeToolkit.Runtime.asmdef`（`allowUnsafeCode: false`）、`Design`:34（D-3）・70・74 | D-3 か 4 章に: フラグは `byte`（`bool` を使わない）、予約のバイトは明示の `byte` の欄にするか余白に任せるかを決める。ボタンの配列とアイコンは `AllocHGlobal` の後に 0 で埋めてから `StructureToPtr`。EditMode に「0xFF で埋めた領域へ `StructureToPtr` し、予約のバイトと余白が 0」の試しを足す |
| R-6 | B | (4) | **種類（`Kind`）→ イベントの写し違いを、どの確かめも見ない。** ハーネスのパネルの手順は 1 つの受け手を `FileDialogResult`・`MultiFileDialogResult`・`FolderDialogResult`・`MultiFolderDialogResult` の 4 つに付け、`detail` にどのイベントが来たかを書かない。`ShowMultiFileDialog` が `FileDialogResult` を出しても、`Folder` と `MultiFolder` を取り違えても V-2 は通る。4 章の EditMode の「イベントを出す口」は購読者の例外だけ | `HDlg`:371-374・352-356（`PanelEntry` にイベント名が無い）、`Design`:32（D-1）・74 | `detail` にイベント名を書く（`event=MultiFileDialogResult …`）。EditMode に「6 つの `Kind` → 6 つのイベント」の表の試し（成功・失敗の形とも）を足す |
| R-7 | B | (4) | **結果の handle の解放漏れと、要求の `AllocHGlobal` の解放漏れを、どの確かめも見ない。** C ABI に生きている handle を数える口は無く（`Handle.retained`）、V-1〜V-3 は値しか見ない | native-toolkit `mac/MacLibraryCApi/MacLibraryCApi/Dialog/DialogHandles.swift`:35-38、`Design`:79-85（V-1〜V-3） | 構造で防ぐ（R-4 の `finally`、`FreeAll` の `finally`）ことを設計に書き、試しの継ぎ目を足す: 確保と解放を `MacNativeToolkitCApi` の 1 か所に通し、EditMode で「要求を組んで解放した後に確保の数が 0」を確かめる。完了の側は、読む関数と `_free` を差し替えられる形にして EditMode で `_free` が 1 回呼ばれることを見る |
| R-8 | B | (4) | **MD-30（K-1 が直ったこと）の確かめが GC の時機任せ。** 4 章は `WithoutGc` を外すだけで、アラートを出している間に GC を起こさない。1.x でも 15 では失われ 26 では届いた。delegate を呼び出しごとに作る誤りがあっても通りうる | `HDlg`:59、`Table`:143、`Design`:61・76 | MD-30 は、アラートを出している間に `GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();` を呼んでから押す（パネルにも 1 項目）。IL2CPP と Mono の両方で |
| R-9 | B | (4)(1) | **定数・style・コールバックの型の照合が計画より足りない。** 計画 MU-12 は「C# の定数をヘッダーの `= 値` と照らす」。4 章の EditMode の一覧に定数（`ntk_dialog_error`・style・icon の各 enum・`choose`）の照合が無い。D-17 はアイコンの enum だけを決め、アラートの style（0 から、+1 しない）を書いていない。VM の手順は style を観測しない（MD-3・4 はボタンの題だけ）ので、Informational → Warning のずれは見つからない。iOS は 2 つのコールバックの delegate の署名も照らしている | `Plan`:132-136、`Design`:47・48・74、`H`:51-137・226-229、`Packages/com.jonghyunkim.nativetoolkit/Tests/Runtime/IosCApiDeclarationTests.cs`:359-363 | D-17 に style の写し（`AlertStyle` の値をそのまま 0〜2）を足す。EditMode に、ヘッダーの `= 値` を読んで C# の定数と比べる試し、要求の style の欄の試し、結果とヘルプの delegate の署名（`Void(IntPtr, UInt64, Int32, UInt32, IntPtr)`・`Void(IntPtr, UInt64)`）と `[UnmanagedFunctionPointer(Cdecl)]` の試しを足す |
| R-10 | B | (1)(2) | **`NOT_FOREGROUND` の条件が F-5 より広く、既知の差分が MD-9 のアラートだけ。** `.foreground` は「アプリが active」に加えて、**key か main の窓が見えていて、しまわれておらず、今の Space にある**ことを求め、無ければ `notForeground`。しかも確かめは呼び出し時でなく、待ち行列で出す時。だから (a) パネル 5 つも背景からは出ない、(b) Unity の窓をしまった（Dock に入れた）状態、別の Space、(c) 前の Dialog の間に利用者が他のアプリへ移った後の 2 つ目、でも出ずに失敗する。1.x（`applicationModal`）はどれも出した | `Resolver`:121-136、`Recv`:29、`Design`:21（F-5）・56（3 章の MD-9） | F-5 を「active で、使える key/main の窓があること。出す時に確かめる」に直す。3 章に (a)〜(c) の行を既知の差分として足す（VM で起こせるもの〈パネルを背景から〉は表の項目にする） |
| R-11 | B | (2) | **ヘルプのイベントの `suppression` が 1.x と違う。** 1.x はヘルプを押した時の抑止の欄の状態を渡していた（`suppressionButtonState: alert.suppressionButton?.state == .on`）。D-7 は `false` 固定。C ABI のヘルプのコールバックは状態を持たないので保てない。MD-6 は抑止の欄が無いので見えない。サンプルは `showsHelp` と抑止の欄を両方出している | `ML13`:820-835、`Br13`:56-58、`H`:229、`Design`:38（D-7） | 3 章に既知の差分として足す（「抑止に印を付けてからヘルプを押すと、1.x は `suppression=1`、2.0.0 は 0」） |
| R-12 | B | (2) | **D-4 (c) の新しい失敗が 1.x と違うのに、既知の差分にない。** (a) `size` が 0: 1.x は `pointSize: 0` を当てて表示した。C ABI の `point_size` 0 は「既定」なので、失敗にせず 0 を渡せば表示は続く。(b) `colors` の null の要素: 1.x は `as? [String] ?? []` で色を全部捨て、Palette は後から `Invalid dialog configuration`、ほかの描き方は色なしで表示した。(c) `colors` 自体の null（公開の欄）: D-17 の写しと Palette の確かめで `NullReferenceException` | `Icon13`:112・269-274、`Map`:131-132、`IconCS`:56、`CS`:167、`Design`:35（D-4 (c)） | (a) は `size == 0` を 0（既定）として渡し、負と非有限だけを失敗にする。(b)(c) は 1.x に合わせるか失敗にするかを決め、3 章に書く。`colors == null` は空と同じに扱う |
| R-13 | B | (5)(3) | **要求を組む途中の例外を受け止めない。** iOS の `ShowNative` は呼び出しを `try/catch` で包み、`"Internal error: …"` を呼び出しの中で 1 回出す（1.x のパネルの形）。D-10 にこの経路が無く、R-12 (c) のような例外が `Show*` の呼び出し元へ抜け、イベントは出ない | `IosMgr`:228-245、`CS1x`:483-496、`Design`:41（D-10） | D-10 に (c) として「要求を組む・呼ぶ途中の例外 → `Internal error: <msg>` を 1 回、`finally` で解放」を足す |
| R-14 | B | (2) | **アラートのネイティブの呼び出しの時点が変わる。** 1.x の `ShowDialog` はネイティブの呼び出しを dispatcher で次の `Update` に送り、パネルは呼び出しの中で呼んでいた。`2.0.0` は全部呼び出しの中。同じフレームで `ShowDialog` → `ShowFileDialog` と呼ぶと、1.x はパネルが先に出て、2.0.0 はアラートが先に出る | `CS1x`:370-387・481、`Design`:42・72 | 3 章に既知の差分として書く（直さない） |
| R-15 | B | (5) | **計画 MU-6 からの外れが書かれていない。** MU-6 は「`UnityMainThreadDispatcher` は使わない」「`user_data` は呼び出しごとの連番を表から引く（iOS の `PendingCalls`）」。設計は `Kind` と dispatcher を選んだ（iOS の Dialog の前例どおり）が、計画と違うことと理由が無い | `Plan`:90-91、`Design`:32（D-1）・42（D-11）、`IosMgr`:277 | D-1・D-11 の理由に「計画 MU-6 と違う。公開 API が種類ごとのイベントで呼び出しごとの状態が無く、iOS の Dialog（D-1・D-7）と同じにする」を書く |
| R-16 | B | (4) | **「`detail` を全文で照らす」の期待の全文がどこにも無い。** 3 章は MD-1〜27 を「同じ（表の 6 章）」とするが、6 章の 1.x の記録は省略形（例: MD-3 `title=C index=2`、MD-11 に `cancelled`・`success`・`error` が無い）で、全文の照らしの元にならない。v4 の表は 4 章の「文書」にあるが、ハーネスの変更より後に読める順になっていない | `Table`:110-143、`Design`:54・76-77 | 実装の前に v4 の表で全項目の `2.0.0` の `detail` を全文で書き（イベント名〈R-6〉も）、ハーネスの期待はそこから写すと 4 章に書く |
| R-17 | B | (5) | **既知の差分を利用者に伝える行き先が無い。** 3-S 設計には「段 4 に送るもの（移行の注）」があるが、この設計には無い。MD-4b・4c、MD-9 と R-10、MD-21b・23・24、`abortModal`、Editor の文言と時点、R-11・R-12・R-14 は、移行ガイドと CHANGELOG に要る | `artifact/topics/macos-c-abi-2/designs/2026-12-02-macos-c-abi-3s-switch-design-v3.md`:122-129、`Design`:50-64・87-93 | 「段 4 に送るもの」の節を足し、3 章の既知の差分を全部そこへ送る |
| R-18 | C | (1) | 引用の行がずれている。`Map` の "Everything is a deep copy" は 55〜63（設計は 63〜67）、入口の確かめは 75〜221（81〜200・212〜245）、結果は 228〜249（247〜272）、エラーは 251〜280（276〜290。ファイルは 281 行）。`H` の入口の拒みは 170〜176・191〜193・207〜209（167〜176・189〜193・205〜209）、F-8 の「先の Dialog の後」は 231（235〜236）。`Layout` は 71〜126（73〜125）。F-3 はパネルの空の題（`H`:192-193・208-209）も引くべき | `Design`:9・17-26 | 行を直す |
| R-19 | C | (2) | D-4 (a) の「`buttons` の null はログより前に見て」は、題の確かめとの順を決めていない。題が空で `buttons` も null のとき、どちらの文言か（1.x は題 → ボタンの順。ただし null ではログで NRE）。また `buttons` の要素そのものが null のとき（既定の数え方で NRE。1.x と同じ）を黙っている | `CS`:275-303、`CS1x`:329-360、`Design`:35 | 「ログを確かめの後に移し、題 → `buttons` の null・空 → 既定の数の順」と書く。要素の null は 1.x と同じ（例外）と書くか、題の null と同じく捨てるかを決める |
| R-20 | C | (5) | 4 章の `MacDialogManager.cs` の変更が XML ドキュメントの「UTI」だけで、クラスの `<remarks>`（「段 3 まで使えない」）と各 `Show*` の「see the class remarks」を書き直すことが無い | `CS`:18-24・272・318・329・340・350・365、`Design`:72 | 4 章に、クラスの remarks を iOS の `IosDialogManager` の形（受け付け・拒み・Editor・購読者の例外）で書き直すことを足す |
| R-21 | C | (1) | F-5 の細部: `CANCELED_BY_SYSTEM` はアラートでは `stopModal(withCode: .cancel)`（応答 0）でも出る。`UNKNOWN` は知らない答えのほか、受け手の内部の失敗（箱が無い）でも出る | `Resp`:47-49、`Recv`:84-87・117-119、`Design`:21 | F-5 に足す（写し方 D-13 は変わらない） |

## 2. 観点ごとのまとめ

- **(1) C ABI の事実**: F-1・F-4・F-6・F-7・F-9・F-10 は一次ソースと合う（F-10 の大きさと位置は `Layout`:73-126 と一致）。F-2 は負の weight で誤り（R-2）。F-5 は前面の条件が狭い（R-10、R-21）。引用の行はずれている（R-18）
- **(2) 「同じ」の確かめ**: D-5・D-8・D-12 は 1.x の記録（`Br13` の取り消しの形、MD-26・26s）と合う。抜けている既知の差分は、Return の重なり（R-1）、前面の条件（R-10）、ヘルプの抑止（R-11）、アイコンの新しい失敗（R-12）、未知の enum（R-2）、呼び出しの時点（R-14）
- **(3) メモリ・GC・スレッド**: 静的な delegate と `[MonoPInvokeCallback]`（D-2）、呼び出しの直後の解放（D-3。F-1 で正しい）、主スレッドでの読み取りと解放（D-11）の筋は正しい。欠けているのは、コールバック全体の例外の受け止めと `finally` の解放（R-4）、予約のバイトの 0（R-5）、組む途中の例外（R-13）
- **(4) 確かめ**: 構造体の大きさと位置は V-1 で見つかる。見つからないのは、予約のバイト（R-5）、種類 → イベントの取り違え（R-6）、style（R-9）、解放漏れ（R-7）、GC の時機（R-8）、Return の重なり（R-1）。MD-23 の手順は V-2 で落ちる（R-3）
- **(5) 抜け**: 計画との外れの記録（R-15）、期待の全文（R-16）、移行の注（R-17）、remarks（R-20）
