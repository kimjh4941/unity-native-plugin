# macOS Clipboard C ABI 設計 v3 差分レビュー（Codex）

対象: `artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-cabi-design-v3.md`。ラウンド2の C2-1〜C2-5・R2-1〜R2-10 の修正確認と、v3 で変更された箇所だけを静的にレビューした。判定は設計の修正状況を示し、未実装コードの動作確認ではない。

根拠の略記（行番号は実際に読んだファイル、旧版は `git show` 出力への採番）:

- `設計` = `/Users/jonghyunkim/Desktop/unity-native-plugin/artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-cabi-design-v3.md`
- `項目表` = 同ディレクトリの `2026-12-02-macos-clipboard-vm-test-plan-v4.md`
- `Header` = `/Users/jonghyunkim/Desktop/unity-native-plugin/Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS/mac-native-toolkit-capi-2.0.0.xcframework/macos-arm64_x86_64/MacLibraryCApi.framework/Versions/A/Headers/NativeToolkitC/Clipboard.h`
- `CS/` = `/Users/jonghyunkim/Desktop/unity-native-plugin/Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Clipboard/`
- `共通CS/` = `/Users/jonghyunkim/Desktop/unity-native-plugin/Packages/com.jonghyunkim.nativetoolkit/Runtime/Common/`
- `CApi/` = `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibraryCApi/MacLibraryCApi/`
- `Native/` = `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibrary/MacLibrary/Clipboard/`
- `Native@8f06a8a1/` = native-toolkit の `8f06a8a1:mac/MacLibrary/MacLibrary/Clipboard/`
- `Bridge@8f06a8a1/` = native-toolkit の `8f06a8a1:mac/UnityMacPlugin/UnityMacPlugin/Clipboard/`
- `Manager@f74c626^` = unity-native-plugin の `f74c626^:Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Clipboard/MacClipboardManager.cs`

native-toolkit の HEAD は `31514fd50c755d96c8872d51715be48acccb2523`。照合した `mac/MacLibraryCApi`・`mac/MacLibrary` には HEAD との差分が無かった。

## ラウンド2の指摘の判定

| ID | 判定 | 確認結果・根拠 file:line |
|---|---|---|
| C2-1 | 直った | D-8 は内部チェックの完了まで新世代を現在にせず、旧 listener の除去と開始成功も待つ。D-2 により待機中の新世代のイベントは公開されない。`設計:49,55`。チェックは後の main queue で実行されるが、完了前に tracker を更新するため、この順序で元の窓を閉じられる。`CApi/Clipboard/ClipboardReceiver.swift:382–390`、`CApi/Common/Registry.swift:254–258`、`Native/Application/UseCase/CheckForegroundChangeUseCase.swift:30–33`。 |
| C2-2 | 一部 | Snapshot の NUL を扱う方針は追加されたが、置換先が非一致を保証しない。C3-2。`設計:51`、`Native/Data/Repository/ClipboardTypeIdentifierValidator.swift:34–47,55–62`。また、1.x の UTType が NUL 入りの全文をどう評価するかは未実測のままなので、「1.x は必ず一致しなかった」という断定は根拠に採用しない。 |
| C2-3 | 直った | D-9 は必須の Read/Snapshot/CreatePasteboard 名/DetectValues JSON に NULL 拒否を限定し、ReadData と metadata の NULL を許す。`設計:56`。`Header:211–231`、`CApi/Clipboard/ClipboardReceiver.swift:352–355`、`CS/MacClipboardJsonParser.cs:237–242` と整合する。 |
| C2-4 | 直った | D-10 に add/remove/内部チェック/free を差し替え・計数する表が追加され、4章にも読み取り例外と解放回数の試験が入った。従来の「受信値だけでは除去・解放を観測できない」という穴への設計上の対応はある。`設計:57,80`。除去義務は `Header:279–287`、結果の所有権は `Header:131–138,219–231`。 |
| C2-5 | 直った | D-4 に 9007 → 全体の null 要素 9002 → 9001 → native 相当の検証という順が入った。`設計:51`。旧 `Manager@f74c626^:1013–1020,1029–1049` と `CS/MacClipboardJsonBuilder.cs:62–74` の順に合う。 |
| R2-1 | 直った | C2-1 と同じ。内部チェック待ちの新世代はイベントの対象にならず、切り替えは完了後。`設計:49,55`、`CApi/Clipboard/ClipboardReceiver.swift:525–539`。 |
| R2-2 | 直った | 現在と待機中の世代を分け、イベントは現在、done は待機中と照合する。失敗では新 listener だけを除去して旧を保つ。失敗後の旧イベントも予定試験に入った。`設計:49,55,80`。現在の C# の成功時昇格・失敗時保持とも整合する。`CS/MacClipboardManager.cs:2431–2440`。 |
| R2-3 | 直った | 内部チェック専用の受け口と待機世代の user_data を指定し、公開 CheckForegroundChange の印・イベントには触れない。混線の試験もある。`設計:55,80`。公開の完了が `FireForegroundChangeResult` に入る旧経路を共用する方針は解消した。 |
| R2-4 | 一部 | 専用 GameObject によりポンプ自体が dispatcher と一緒に消える問題は解消する。一方、`Fire*Result` の配送先は依然 dispatcher なので、破棄時の結果配送は成立しない（C3-3）。遅延結果と通常の native 完了との操作間の順序も D-5 には追加されていない。`設計:48,52,80`、`CS/MacClipboardManager.cs:733–749,774–794`。 |
| R2-5 | 直った | 名前の NUL → 1505 を既知差分に記録し、D-4 で「すぐ出す」とした。`設計:51,69`。旧側は名前が空のときだけ拒否する。`Native@8f06a8a1/Data/Repository/PasteboardResolver.swift:44–48,61–65`。 |
| R2-6 | 直った | 0章では R2-6〜10 を未修正としているが、実際の D-4 には元の指摘の検証順が明記された。C2-5 と同じ修正。`設計:9,51`、`Manager@f74c626^:1013–1049`。 |
| R2-7 | 直っていない | 未知ビットの破棄、未知 AccessBehavior → Unknown、不正な変更イベントの破棄の指定は増えていない。0章で実装へ送ったことは明記された。新しい不具合として再計上しない。`設計:9,54,56`、`Header:45`、`CS/MacClipboardPayloads.cs:403–404,488–499`、`CS/MacClipboardManager.cs:2460–2467`。 |
| R2-8 | 直っていない | R-19・R-24・R-26 の残件に個別の修正はなく、0章で実装へ送ると記録した。D-9 の結果ハンドル解放と、要求側の確保の解放は別の話。差分外として再計上しない。`設計:9,38,56–57,79`。例として JSON の非有限数/NUL の差分は `CApi/Clipboard/ClipboardValuesJson.swift:9–13,159–166`、現パーサーの数値必須は `CS/MacClipboardJsonParser.cs:368–376`。 |
| R2-9 | 直っていない | Snapshot の既存 XML コメントを直す変更一覧は追加されていない。実装へ送った残件。`設計:9,74–81`、`CS/MacClipboardSnapshotResult.cs:29–34`。 |
| R2-10 | 直っていない | 1302 の文言の出典と、内部チェックの「同じ scope」の説明を明示的に直す追記はない。0章で実装へ送った。`設計:9,50,55`。1302 は `8f06a8a1:mac/MacLibrary/MacLibrary/Notification/Domain/Error/BridgeError.swift:37–51`、使用箇所は `Bridge@8f06a8a1/UnityMacClipboardManager.swift:178–183`。 |

## 今回の指摘

### C3-1 — A1: ReadData の NUL 入力を一律に「データなし成功」にすると、1.x の結果が変わる

**内容:** D-4(f) は `ReadData` の型に NUL があれば native を呼ばず成功・`Data = null` とする。しかし1.xの C# は型を JSON 化しておらず、`string utType` を直接 C 関数へ渡していた。旧ブリッジも `const char*` を `stringWithUTF8String:` で読むので、1.x の時点ですでに NUL までの型で処理される。

具体例は `ReadData("\0suffix")`。1.x では旧 Swift に空文字が渡り、1302 で失敗する。v3 では元の C# 文字列は空でないため D-4(c) を通過し、(f) で成功になる。また、plain text を書いて `ReadData("public.utf8-plain-text\0suffix")` を呼ぶと、旧側は存在する plain text の型を読み、v3 はデータを捨てる。前者の1302との差は OS の型照合を仮定せずに示せる。

**根拠 file:line:** `設計:51–52`。直接の P/Invoke は `Manager@f74c626^:254–256,1263–1266,1303–1306`。C文字列の変換と受け渡しは `Bridge@8f06a8a1/UnityMacClipboardManagerBridge.m:9–15,82–86`。空文字の拒否は `Bridge@8f06a8a1/UnityMacClipboardManager.swift:178–183`、番号は `8f06a8a1:mac/MacLibrary/MacLibrary/Notification/Domain/Error/BridgeError.swift:37–42`。旧実読出しは `Native@8f06a8a1/Data/Repository/ClipboardRepositoryImpl.swift:148–152`。現 C ABI も型の C文字列を読む。`Header:39–40,249–250`、`CApi/Clipboard/ClipboardMapping.swift:162–165`。

**予定の検証で捕まらない理由:** `設計:79` の U+0000 の単体試験を (f) の期待値どおり「成功・null」で実装すると通る。既存の1.x比較項目は通常の型・空文字・nullを使い、この入力を含まない（`項目表:40,42,89,96`）。旧 C文字列境界を含む比較が必要である。実機再現済みという主張ではなく、旧ブリッジの変換と分岐からの判定。

**直し方の案:** 1.x の維持を選ぶなら型の最初の NUL より前を使い、その部分が空なら1302を後で返し、それ以外はその型を native に渡す。NUL を新しく拒否する方針なら既知差分として定義する。「1.x は全文の型が無いため null」という理由は削除する。先頭 NUL と、既存型の末尾への NUL の両方を独立した旧期待値で試す。

### C3-2 — A1: Snapshot の置換先 `ntk.invalid.type.nul` は実在でき、一致する

**内容:** D-4(f) の「何にも一致しない型」は、有効な識別子 `ntk.invalid.type.nul` である。`MacClipboardContentItem.Data("ntk.invalid.type.nul", new byte[] { 1 })` の項目がある状態で、NUL入りフィルターを1つ渡すと、この文字列へ置換される。native の照合は完全一致を先に判定し、有効な型なら true を返すため、項目0が一致として返る。型が OS に宣言されている必要もない。NUL要素を非一致にするという v3 自身の約束が破れる。

**根拠 file:line:** `設計:51`。C# は任意の型を Data のキーにできる。`CS/MacClipboardPayloads.cs:247–258`。各セグメントが ASCII 英数字のこの置換先は `Native/Data/Repository/ClipboardTypeIdentifierValidator.swift:34–47` の検査に通り、同ファイル `55–62` の完全一致で true になる。Snapshot はその結果から一致添字を作る。`Native/Data/Repository/ClipboardRepositoryImpl.swift:165–177`。旧版にも同じ完全一致分岐がある。`Native@8f06a8a1/Data/Repository/ClipboardTypeIdentifierValidator.swift:53–60`。

**予定の検証で捕まらない理由:** `設計:79` は U+0000 と一致添字を試すが、置換先そのものを格納した項目との衝突は指定していない。plain text 等の通常の fixture なら置換先には一致せず、予定の試験を通る。これは置換方式の具体的な反例であり、旧 UTType が NUL 入り文字列を必ず非一致にするという未実測の仮説には依存しない。

**直し方の案:** 非一致の方針を保つなら NUL 要素をフィルターから除く。全要素が除かれたときは、空フィルターを native に渡して1512にしたり、NULLを渡した結果の全一致をそのまま返したりせず、Snapshot の項目情報と count を取得して一致添字だけを空にする。置換先の改名では任意の有効なカスタム型との衝突を防げない。置換先の型を格納する fixture と、正常/NUL フィルターの混在を追加する。

### C3-3 — A2: ポンプを残しても、破棄済み dispatcher への結果配送は捨てられる

**内容:** 空内容の Copy を遅延列へ積み、次フレームのポンプ実行前に dispatcher の GameObject を破棄する。専用 GameObject のポンプは動くが、D-1 のとおり残す `FireOwnershipResult` は印を外した後に `Dispatch` を呼ぶ。`Dispatch` はキャッシュした dispatcher が Unity の null 判定で破棄済みならログを出して return する。その結果、共通イベントと呼び出しのコールバックは届かない。専用 GameObject 化だけでは、D-5 の結果配送は維持できない。

**根拠 file:line:** `設計:48,52`。`CS/MacClipboardManager.cs:774–778` → `733–748` が印解除後に結果を捨てる。dispatcher の再生成は `共通CS/UnityMainThreadDispatcher.cs:24–34` の Instance を呼んだ時であり、現在の `Dispatch` はそれを呼ばない。

**予定の検証との関係:** `設計:80` に「ディスパッチャーを壊しても出る」の試験が追加されている。共通イベントと個別コールバックが1回ずつ届くことを確認すれば失敗するため、A1には数えず A2 とする。

**直し方の案:** ポンプから配送する際、破棄済みなら dispatcher を再取得して Manager の参照も更新するか、主スレッド上のポンプで共通イベント・個別コールバックまで配送する方針を明示する。印が外れたことだけで試験を合格させず、両方の通知回数を確認する。

## 検証の記録

新指摘は **A1 2件、A2 1件、B 0件**。R2-7〜R2-10 の実装持ち越しは上表に記録し、差分外の新指摘として増やしていない。

`python3 -B scripts/check_design_consistency.py artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-cabi-design-v3.md` は終了コード1。FAIL は `設計:11` の `0.1` の見出しレベルと、`設計:28` の外部文書の D-12 を本文内の未定義 ID として扱う検査の2件。動作の新指摘には数えない。SKIP もあり、この検査で ABI や変換の正しさを確認した意味ではない。

Unity・xcodebuild・tart・ssh・アプリは実行していない。コミットは行わず、このレビュー出力以外のファイルには書き込んでいない。
