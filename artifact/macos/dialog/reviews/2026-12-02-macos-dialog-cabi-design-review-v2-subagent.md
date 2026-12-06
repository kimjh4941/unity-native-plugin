# macOS Dialog の C ABI `2.0.0` への写し方の設計 v2 のレビュー（サブエージェント、差分）

- 記録日: 2026-12-02
- 対象: [../designs/2026-12-02-macos-dialog-cabi-design-v2.md](../designs/2026-12-02-macos-dialog-cabi-design-v2.md)（以下「設計」。v1 は同じフォルダー）
- 範囲: (a) レビュー v1（[サブエージェント](2026-12-02-macos-dialog-cabi-design-review-v1-subagent.md) R-1〜R-21、[Codex](2026-12-02-macos-dialog-cabi-design-review-v1-codex.md) C-1〜C-3）の指摘が正しく直ったか、(b) v2 で変わった・足された所（0 章の一覧と `diff` で確かめた）。変わっていない所は見直していない
- レビュアー: サブエージェント（general-purpose）。ファイルを読み、git と grep を使っただけ。Unity・xcodebuild・tart・ssh・アプリは動かしていない。未追跡の下書き `Runtime/macOS/Dialog/MacDialogCApi.cs` は流し読みしただけで、指摘は設計に対して書いた
- 区分: A1 = 具体的な壊れ方で file:line の根拠があり、予定の確かめ（V-1〜V-3）では見つからない。A2 = 予定の確かめで見つかる壊れ方。B = 抜け。C = 書き方
- 件数: **新しい指摘は A1 0、A2 0、B 5、C 3**（計 8）。レビュー v1 の 24 件は、直った 16、一部 2、直っていない 5、直さない理由が妥当 1

読んでいて気づいたこと（指摘ではない）:

- native-toolkit の HEAD は `d600b523` で、`b9eabeb2` からの対象のソース（`mac/MacLibraryCApi`、`mac/MacLibrary/MacLibrary/{Dialog,Common}`）に差は無い。作業ツリーの `DialogMapping.swift` は負の weight の直し（`(1...weights.count).contains`）が入りかけで未コミット。設計の D-4 (d) はこの直しに頼らない形になっている
- ハーネスの手順は、アラートを出している間も `s_current.Ask(...)`（コルーチン）で手伝い役と話している（`MacHarnessSteps.Dialog.cs`:124-130、`MacHarnessSteps.cs`:51-55）。つまり `runModal` の間も Player の `Update` が回るので、MD-30・30p の「出している間に `GC.Collect()`」はコルーチンの 1 歩として書ける

## 0. 根拠の略号

| 略号 | 中身 |
|---|---|
| `D2` | `artifact/macos/dialog/designs/2026-12-02-macos-dialog-cabi-design-v2.md` |
| `Plan` | `artifact/topics/macos-c-abi-2/designs/2026-12-01-macos-c-abi-2c-plan-design-v2.md` |
| `H` | パッケージの `Plugins/macOS/mac-native-toolkit-capi-2.0.0.xcframework/macos-arm64_x86_64/MacLibraryCApi.framework/Versions/A/Headers/NativeToolkitC/Dialog.h` |
| `Map` | native-toolkit `git show b9eabeb2:mac/MacLibraryCApi/MacLibraryCApi/Dialog/DialogMapping.swift`（281 行） |
| `Recv` | native-toolkit `mac/MacLibraryCApi/MacLibraryCApi/Dialog/DialogReceiver.swift` |
| `Alert20` | native-toolkit `mac/MacLibrary/MacLibrary/Dialog/Presentation/AlertPresenter.swift` |
| `Icon20` | native-toolkit `mac/MacLibrary/MacLibrary/Dialog/Domain/IconConfiguration.swift` |
| `Resolver` | native-toolkit `mac/MacLibrary/MacLibrary/Common/Presentation/PresenterResolver.swift` |
| `CS` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Dialog/MacDialogManager.cs`（3-S の版） |
| `CS1x` | `git show f74c626^:Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Dialog/MacDialogManager.cs` |
| `Types` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/Dialog/DialogTypes.cs` |
| `IosDecl` | `Packages/com.jonghyunkim.nativetoolkit/Tests/Runtime/IosCApiDeclarationTests.cs` |
| `HDlg` | `Assets/NativeToolkitMacHarness/Runtime/MacHarnessSteps.Dialog.cs` |

## 1. レビュー v1 の指摘の判定

| ID | v1 の区分 | 判定 | 根拠と残り |
|---|---|---|---|
| R-1 | A1 | **一部** | D-6 に「既定のボタンがあって 1 つ目でないとき、1 つ目の null は `""`」が入り（`D2`:47）、MD-4d が 3 章と 4 章に入った（`D2`:69・94）。`[Cancel, OK(既定)]` の重なりは解ける。ただし同じ仕組みの重なりが 2 つ残る（R2-1） |
| R-2 | A1 | 直った | D-4 (d) で 5 つの enum を C# で確かめ、入口に届かせない（`D2`:45）。native-toolkit の直しに頼っていない。F-2 の文（「太さの範囲外は入口で拒む」）は直っていない（R2-7） |
| R-3 | A2 | 直った | `D2`:77・94。手伝い役なしにすれば、出てはいけないアラートが出たときは開いたまま次の項目を止めるので V-2 で見つかる |
| R-4 | B | 直った | `D2`:52。本体全体の `try/catch`、`finally` の `_free`、読めないときの `UNKNOWN`、ヘルプも全体 |
| R-5 | B | 直った | `D2`:44。旗は `byte`、予約は 1 バイトずつの欄。`H`:145-219 の 5 つの構造体は暗黙の詰め物が無い（オフセットが隙間なく続く）ので、blittable の `StructureToPtr` で全バイトが書かれる。4 章に予約の欄の位置も入った（`D2`:92） |
| R-6 | B | 直った | `detail` にイベント名（`D2`:94）、EditMode に 6 つの `Kind` → 6 つのイベント（`D2`:92） |
| R-7 | B | 直さない理由が妥当 | 確保と解放を `finally` の 1 か所に集め（D-3・D-10）、結果の handle も `finally` で `_free`（D-11）。構造で防ぐ形になっており、数える口が C ABI に無い以上、往復の試しに留めるのは妥当 |
| R-8 | B | 直った | `D2`:94。MD-30p も足した。上の「気づいたこと」のとおりハーネスの形で書ける |
| R-9 | B | **一部** | 0 章は「直さなかった」とするが、4 章に「`Dialog.h` の定数の値（ヘッダーの文字を読んで照らす）」が入り（`D2`:92）、「iOS と同じく署名の表」には iOS ではコールバックの delegate の署名の試しも含まれる（`IosDecl`:358-363）。残りは D-17 に style の写し（`AlertStyle` の値をそのまま 0〜2）が無いことだけ。C# の順（`Types`:51-56）とヘッダー（`H`:68-72）が一致するので壊れはしない。0 章の書き方は R2-7 |
| R-10 | B | 直った | F-5（`D2`:31）は `Resolver`:120-135・162-172 と合う（active、key か main の使える窓、見えている・しまわれていない・今の Space）。3 章に MD-9p と窓・Space の行（`D2`:67-68）、7 章にも入った。VM の前提は R2-6 |
| R-11 | B | 直った | `D2`:48・70・115 |
| R-12 | B | 直った | `size` 0 は既定、`colors` の null は空、null の要素は捨てる（`D2`:45）。ただし捨てる時機と Palette の数の確かめの順が決まっていない（R2-3） |
| R-13 | B | 直った | D-10 (c)（`D2`:51）。表から外す範囲は R2-5 |
| R-14 | B | 直った | `D2`:71 |
| R-15 | B | **直っていない（理由が当たらない）** | 0 章の理由は「MU-6 からの外れは無い: 宣言は 3-S の決まりのファイルに置く」（`D2`:10）。R-15 は宣言の置き場所ではなく、MU-6 の「`UnityMainThreadDispatcher` は使わない」（`Plan`:90）との違いを言っている。D-11 は dispatcher を使う（`D2`:52）。`user_data` の側は D-1 で MU-6（`Plan`:91）と同じになった。D-11 の理由に「MU-6 と違い dispatcher を使う。iOS の Dialog と同じ」と 1 行書けば足りる |
| R-16 | B | 直った | `D2`:95（実装の前に v4 で全文） |
| R-17 | B | 直った | 7 章（`D2`:113-115）。抜けが 2 つ（R2-3 の `MacLibrary` の確かめの文言、R2-4 の未定義の enum の 1.x の形） |
| R-18 | C | **直っていない** | 引用の行は v1 のまま。例: F-1 の "Everything is a deep copy" は `Map`:56（設計は 63〜67）、F-5 は `Map`:251-281（設計は 276〜290。ファイルは 281 行） |
| R-19 | C | **直っていない** | D-4 (a) は v1 のまま（`D2`:45）。題の空と `buttons` の null が重なったときの順、要素の null（`CS`:291-296 の既定の数え方で NRE）の扱いが書かれていない |
| R-20 | C | **直っていない** | 4 章の `MacDialogManager.cs` の行は「UTI」だけ（`D2`:90）。クラスの remarks は「stage 3 まで使えない」（`CS`:18-24）のまま |
| R-21 | C | **直っていない** | F-5 に `stopModal(withCode: .cancel)` と受け手の内部の失敗の `UNKNOWN`（`Recv`:84-87）が無い |
| C-1 | A1 | 直った | ABI の `help` に状態が無い（`H`:229）ので既知の差分にしたのは妥当（`D2`:48・70・115） |
| C-2 | A1 | 直った | D-1 を呼び出しごとの番号と表にし、呼んだ Manager に出す（`D2`:42・74）。EditMode に「作り直した Manager に出ない」（`D2`:92）。その試しが組めるかは R2-2 |
| C-3 | B | 直った | R-2 と同じ |

## 2. 新しい指摘

| ID | 区分 | 中身 | 根拠 file:line | 直し方の案 |
|---|---|---|---|---|
| R2-1 | B | **D-6 の「1 つ目の null を `""`」の条件が狭く、R-1 と同じ Return の重なりが 2 通り残る。** (1) 既定でない 2 つ目以降のボタンに `keyEquivalent: "\r"` を明示したとき（構築子の引数で公開の欄）。`2.0.0` の `AlertPresenter` は明示の key equivalent をそのまま付け、1 つ目は NULL なので AppKit の自動の Return が残る。1.x は 1 つ目を `""` にしていたので Return は明示したボタンだけだった。(2) D-4 (b) で題が null のボタンを捨てる前の並びで「1 つ目」を見ると、`[null の題, Cancel, OK(既定)]` で捨てられる要素が「1 つ目」になり、実際の 1 つ目の `Cancel` に Return が残る。D-6 はどちらの並びで見るかを書いていない。表の項目はどちらも試さない | `D2`:45（D-4 (b)）・47（D-6）、`Types`:28・30-41、`Alert20`:76-82、native-toolkit `git show 8f06a8a1:mac/UnityMacPlugin/UnityMacPlugin/Dialog/UnityMacDialogManager.swift`:93（1.x は null を全部 `""`） | D-6 を「D-4 (b) で捨てた後の並びで、2 つ目以降に Return を持つボタン（`isDefault`、または key equivalent が `"\r"`）があれば、1 つ目の null は `""`」にする。EditMode の「要求の組み方」に (1)(2) の行を足す |
| R2-2 | B | **D-14 のガードでは、4 章の「呼び出しごとの表」の EditMode の試しが組めない。** D-14 は静的なコールバックと show の呼び出しを `UNITY_STANDALONE_OSX && !UNITY_EDITOR` に置く。4 章は EditMode で「完了で外れる、作り直した Manager に出ない、拒みで外れる」を見るとするが、完了の処理（表を引く・外す・読めなければ `UNKNOWN`）が Player だけのコールバックの中にあると Editor では組まれず、拒みは Editor では D-10 (a) の前で止まって起きない。C-2 の直し（D-1）の確かめが EditMode で書けないまま残る | `D2`:42（D-1）・52（D-11）・55（D-14）・92（4 章） | 表と「完了を受けてイベントを決める」処理を `UNITY_STANDALONE_OSX \|\| UNITY_EDITOR` の純粋な関数（結果を読む関数を引数で受ける形）に置き、`[MonoPInvokeCallback]` の受け口はそれを呼ぶだけの薄い殻にする、と D-14 に書く。拒みの試しは、表に入れて外す関数を直接呼ぶ形にする |
| R2-3 | B | **`colors` の null の要素を捨てる時機と、Palette の数の確かめの順が決まっていない。3 章の「残った色で描く」は、全部 null のときに当たらない。** 今の Palette の確かめは `colors.Count`（捨てる前の数）を見る。`[null]` の Palette は C# を通り、ネイティブには色 0 個が渡り、`MacLibrary` の確かめで完了の `INVALID_PARAMETER` になり、D-13 の `Failed to showDialog: the request was invalid.` が次の `Update` に出る（「残った色で描く」ではない）。`[a, b, c, null]` は捨てる前なら「at most three」で失敗、捨てた後なら描く。D-13 が既知の差分に挙げる「`MacLibrary` の確かめの文言」は、C# の確かめの後ではほぼこの場合にしか起きないが、3 章にも 7 章にも行が無い | `CS`:166-178、`Icon20`:167-175、`D2`:45（D-4 (c)）・54（D-13）・72（3 章）・115（7 章） | D-4 (c) に「null の要素を捨てた後の数で Palette の 1〜3 を確かめる」と書く（そうすれば `[null]` は C# の `requires at least one color` が呼び出しの中で 1 回になり、`MacLibrary` の確かめには届かない）。3 章の行をそれに合わせる。捨てる前で数えるなら、`[null]` の Palette の行（1.x と同じく後から失敗、文言は違う）を 3 章と 7 章に足す |
| R2-4 | C | **3 章の「未定義の enum の値」の 1.x の列「1.x のブリッジの扱い（記録なし）」は誤り。** 1.x の C# は `StringEnumConverter(…, allowIntegerValues: false)` で options を JSON にしており、未定義の値は `JsonConvert.SerializeObject` が `JsonSerializationException`（"Integer value … is not allowed."）を投げる。その呼び出しは `try` の外なので、`ShowDialog` の呼び出し元へ例外が抜け、イベントは出ない（MD-21b と同じ形）。ブリッジまで届かない | `CS1x`:106-109・362-367、`Packages/packages-lock.json`:106（`com.unity.nuget.newtonsoft-json` 3.0.2）、`D2`:73・115 | 3 章の 1.x の列を「例外（`JsonSerializationException`）、イベントなし」にし、7 章の「未定義の enum」も MD-21b と同じ並び（例外 → 1 回の失敗）で書く |
| R2-5 | B | **表から外す範囲と、表に無い番号の完了が決まっていない。** D-1 は「受け付けられなかったとき（D-10 (b)・(c)）は呼び出しの中で外す」とする。(c) の例外が `ntk_dialog_show_*` が `NONE` を返した後に起きると（返った後のログや後片付け）、完了は必ず 1 回来る（`H`:32-33）のに表から消え、しかも (c) の `Internal error` がもう 1 回出る（イベント 2 回、片方は誤り）。また、表に無い番号でコールバックが来たときに何をするか（`_free` だけして `LogError`、どの Manager にも出さない）が D-11 に無い。D-11 の「読めなければ `UNKNOWN` の完了として出す」は、どの Manager・種類に出すかが表から引けた場合しか成り立たない | `D2`:42（D-1）・51（D-10 (c)）・52（D-11）、`H`:29-35 | D-1 に「(c) で外すのは、呼び出しが `NONE` を返す前の例外だけ。返った後の例外はログだけにし、表は完了に任せる」と書く。D-11 に「表に無い番号は `_free` して `LogError`、イベントは出さない」を足す |
| R2-6 | B | **F-5 の広げた条件から出る VM の前提が 4 章に無い。** `2.0.0` では全部の Dialog が、出す時に Player が active で、使える key か main の窓を持つことを求める。1.x は `applicationModal` で前面を見なかったので、今のハーネスは MD-9 の後のほかに Player を前面に戻す所が無い（`front` は MD-9 だけ）。起動の直後や手伝い役の操作の後に Player が active でないと、Dialog の項目がまとめて `NOT_FOREGROUND` で落ちる（V-2 で見つかるが、原因が手順の外に見える） | `D2`:31（F-5）・94（4 章）、`Resolver`:120-135、`HDlg`:213、`Assets/NativeToolkitMacHarness/Runtime/MacHarnessRunner.cs`:38（`runInBackground` だけ） | 4 章に「Dialog の手順の前に Player が前面にあることを確かめる（無ければ `front`）。`NOT_FOREGROUND` の失敗は手順の不具合として `detail` で分かるようにする」を足す |
| R2-7 | C | **0 章の「直したもの・直さなかったもの」が本文と合わない所がある。** (1)「C 4 件（直せるものは直した）」とあるが、R-18〜R-21 はどれも v1 のまま（上の表）。(2) R-9 は「直さなかった」とするが、定数の照合は 4 章に入った。(3) R-15 の理由が指摘に答えていない（上の表）。(4) F-2 は「太さ…の範囲外」を入口の拒みとしたまま（`b9eabeb2` の負の weight は落ちる。D-4 (d) の理由の欄にだけある） | `D2`:9-10・28（F-2）、`Map`:157-161 | 0 章を本文に合わせる。F-2 に「`b9eabeb2` の weight は負の値で落ちる。C# が渡さない（D-4 (d)）」を足す。R-18〜R-21 は直すか「直さなかったもの」に移す |
| R2-8 | C | **D-4 (d) の文言の `<欄>` と、今の確かめとの順が決まっていない。** `<欄>` に入る名前（`type`・`mode`・`weight`・`scale` か、`IconType`・`RenderingMode` か）が無く、v4 の表に全文が書けない。また今の `ValidateDialogOptions` は `type` と `mode` の `switch` に `default` が無く、未定義の値は黙って通る。(d) を `switch` の前に置くか後に置くかで、未定義の値と値の空が重なったときにどちらの文言が出るかが変わる | `D2`:45、`CS`:141-210 | (d) の文言の 5 つの全文と、`ValidateDialogOptions` の中の順（null の options → (d) → 今の値の確かめ → (c)）を D-4 に書く |

## 3. まとめ

- A1 は無い。v1 の A1 の 4 件（R-1、R-2、C-1、C-2）は、R-1 が一部（R2-1）、残りは直った
- B は 5 件。R2-1（Return の重なりの残り）と R2-3（Palette と null の色の順）は振る舞いの決め方、R2-2（EditMode で表の試しが組めない）と R2-5（表から外す範囲）は D-1 の直しの周り、R2-6 は F-5 の広がりから出る VM の前提
- v1 の C の 4 件（R-18〜R-21）はどれも v1 のままで、0 章の書き方（R2-7）と合っていない
