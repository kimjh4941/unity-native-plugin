# macOS Clipboard C ABI 設計 v4 差分レビュー（Codex）

対象: `artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-cabi-design-v4.md`。v3 との差分のうち、指定された C3-1〜C3-3・R3-1〜R3-8 の修正と、それによる具体的な欠陥だけを静的に確認した。判定は設計の修正状況であり、実装済み・実機確認済みという意味ではない。

根拠の略記（旧版の行番号は `git show` 出力への採番）:

- `設計` = `/Users/jonghyunkim/Desktop/unity-native-plugin/artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-cabi-design-v4.md`
- `Header` = `/Users/jonghyunkim/Desktop/unity-native-plugin/Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS/mac-native-toolkit-capi-2.0.0.xcframework/macos-arm64_x86_64/MacLibraryCApi.framework/Versions/A/Headers/NativeToolkitC/Clipboard.h`
- `CS/` = `/Users/jonghyunkim/Desktop/unity-native-plugin/Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Clipboard/`
- `共通CS/` = `/Users/jonghyunkim/Desktop/unity-native-plugin/Packages/com.jonghyunkim.nativetoolkit/Runtime/Common/`
- `macOS共通CS/` = `/Users/jonghyunkim/Desktop/unity-native-plugin/Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Common/`
- `CApi/` = `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibraryCApi/MacLibraryCApi/`
- `Native/` = `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibrary/MacLibrary/Clipboard/`
- `Native@8f06a8a1/` = native-toolkit の `8f06a8a1:mac/MacLibrary/MacLibrary/Clipboard/`
- `Bridge@8f06a8a1/` = native-toolkit の `8f06a8a1:mac/UnityMacPlugin/UnityMacPlugin/Clipboard/`
- `Manager@f74c626^` = unity-native-plugin の `f74c626^:Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Clipboard/MacClipboardManager.cs`

native-toolkit の HEAD は `31514fd50c755d96c8872d51715be48acccb2523`。`mac/MacLibraryCApi`・`mac/MacLibrary` に HEAD との差分はなかった。

## ラウンド3の指摘の判定

| ID | 判定 | 確認結果・根拠 file:line |
|---|---|---|
| C3-1 | 直った | D-4(f) は一律のデータなし成功を撤回し、NUL 前の型を使い、その部分が空なら 1302 とした。`ReadData("public.utf8-plain-text\0suffix")` は通常の型の読み出し、`ReadData("\0suffix")` は 1302 になる方針で、旧経路と合う。`設計:59,89`、`Manager@f74c626^:254–256,1303–1306`、`Bridge@8f06a8a1/UnityMacClipboardManagerBridge.m:13–15,82–86`、同 `UnityMacClipboardManager.swift:178–183`。現 C ABI も C 文字列で型を受ける。`Header:39–40,249–250`、`CApi/Clipboard/ClipboardMapping.swift:162–165`。先頭 NUL の 1302 は C# 側の事前検証として実装する必要があり、単に C ABI に渡すだけでは満たさない。 |
| C3-2 | 直った | NUL 要素を削除するので、任意の有効な型への置換・衝突がなくなった。全要素が削除された場合も、絞りなしで項目情報と count を取得し、一致添字だけを空にするため、空配列の入口拒否と全一致の漏出を避けられる。元から空の配列は D-4(c) の 1512、元から null は D-7 の全一致という区別も残る。`設計:59,62`、`Header:251–253`、`CApi/Clipboard/ClipboardMapping.swift:168–174`、`Native/Data/Repository/ClipboardRepositoryImpl.swift:154–177`。旧版との同値性の未確認部分は R3-7 として別判定。 |
| C3-3 | 直った | ポンプが `Fire*Result` からイベントを積む時に、破棄済み dispatcher を `Instance` で取り直す決定が追加された。現在の `Dispatch` の捨てる分岐を置き換えれば、指摘された「ポンプ実行前の dispatcher 破棄」を解消できる。`設計:60,89`、`CS/MacClipboardManager.cs:733–749,774–778`、`共通CS/UnityMainThreadDispatcher.cs:24–34`。再取得した参照を配送に使い、共通イベントと個別コールバックの両方を確認すること。 |
| R3-1 | 直った | C3-1 と同じ。`macOS共通CS/MacNativeToolkitCApi.cs:73–78,90–97` は文字列内の NUL をそのまま UTF-8 に写すので、非空の接頭部は旧 C 文字列経路と同じになる。 |
| R3-2 | 直った | 待ちの世代を内部チェックの完了まで保持し、破棄は `done` 前・内部チェック中のどちらでもその listener を一度だけ外すと明記した。対応する試験も追加された。`設計:57,63,89`。`done` 後の native は監視中なので、この保持が必要である。`CApi/Clipboard/ClipboardReceiver.swift:525–539,545–551`、除去義務は `Header:279–287`。D-8 末尾に旧表現「done を待っている」が残るが、追加された明示的な内部チェック中の破棄契約と試験で元の穴は閉じている。 |
| R3-3 | 直った | C3-3 と同じ。期待を通知なしへ弱めず、dispatcher の再取得を選んだ。`設計:60,89`。 |
| R3-4 | 直った | 内部チェックの入口拒否は完了を待たず昇格へ進む。`done` 本体の例外は新 listener を除去し、1599 で開始失敗・印解除とした。完了で失敗する場合と合わせて経路が決まった。`設計:63,65,89`。非 `NONE` では完了が来ない契約は `Header:32–35`、チェックの入口検証は `CApi/Clipboard/ClipboardReceiver.swift:382–391`。新 listener の除去は native の `done` 内でも可能。`CApi/Clipboard/ClipboardReceiver.swift:423–435,523–530`。 |
| R3-5 | 直った | 同じフレームの同一 scope の再開始と公開チェックが True を返しうる差を、既知差分として記録した。`設計:78`。旧開始は基準を直接戻したが、新しい既存 scope への add は保持し、内部チェックは後から main queue に積まれる。`Bridge@8f06a8a1/UnityMacClipboardManager.swift:392–399,436–438`、`Native@8f06a8a1/Presentation/ClipboardChangeMonitor.swift:78–85`、`Native/Presentation/ClipboardChangeHub.swift:74–80`、`CApi/Clipboard/ClipboardReceiver.swift:419,526`、`CApi/Common/Registry.swift:254–258`。 |
| R3-6 | 直った | D-10 に結果の読みを差し替える表と、戻り値・listener ハンドル・例外を制御できる偽を追加した。4章には待機世代のイベント破棄、内部チェック中の破棄、チェック入口拒否、done 例外が追加された。`設計:65,89`。これで、従来の Editor の空の native 呼び出しだけでは観測できなかった分岐を組める。`CS/MacClipboardManager.cs:1905–1911`、`Header:32–35,237–238,282–287`。 |
| R3-7 | 直っていない | D-4(f) は引き続き「1.x は JSON で全文を渡して一致しなかった」と断定し、3章にも未測定・差分候補の記録がない。JSON 経由で全文が届くことと、`UTType(other)` が NUL をどう扱うかは別である。`設計:59,70–79`、`Manager@f74c626^:1413–1418,1444–1445`、`Bridge@8f06a8a1/UnityMacClipboardJsonParser.swift:333–338`、`Native@8f06a8a1/Data/Repository/ClipboardTypeIdentifierValidator.swift:53–60`。残件 C4-2。 |
| R3-8 | 直っていない | 静的な列の保持と「次に積む時」の再生成では、列を処理する部品が無い期間の進行を保証しない。印を持つ操作の再試行は 9001 で拒否され、新たに D-5 へ積まれないため復旧しない。`設計:9,60,89`、`CS/MacClipboardManager.cs:1945–1956,505–519,824–828`。残件 C4-1。 |

## 今回の指摘

変更によって新たに導入された具体的な欠陥は確認できなかった。以下の C4 番号は、ラウンド3から未解消の2件を今回の根拠で整理したもの。別の欠陥として二重計上しない。

### C4-1 — A1: ポンプ単独破棄後、次の enqueue を待つだけでは監視制御が復旧しない（R3-8 継続）

**内容:** `StopObserving` が listener を外し、成功を D-5 の列に積んだ直後、次のポンプ `Update` より前にポンプだけを破棄する。Manager と dispatcher は生きているが、監視制御の印は成功の `FireOperationResult` まで残る。以後 Start/Stop を呼び直しても共有キーが 9001 を返し、通常の拒否配送へ進む。この経路はポンプに積まないため、「次に積む時」の再生成は起きない。無関係な操作で後出し経路が使われるまで、成功通知も監視の再開始も止まる。列が静的であることは、実行する部品の不在を解消しない。

**根拠 file:line:** `設計:60,63` は印を保持した遅延列と Stop の成功経路、再生成の契機を規定する。`CS/MacClipboardManager.cs:1890–1896,1945–1956` は共有キーでの拒否、同 `505–519` は拒否経路が既存の印を外さず dispatcher へ積むこと、同 `824–828` は通常完了で初めて印を外すことを示す。いずれも D-1（`設計:56`）で維持する骨組みである。

**予定の検証で捕まらない理由・区分:** `設計:89` の破棄試験は Manager の破棄と dispatcher の破棄であり、Manager を残したポンプ単独破棄を含まない。独立した GameObject のポンプは dispatcher の破棄では壊れない。従って既定の試験は通る一方、上記の状態では機能が停止する。ラウンド3では B だったが、今回、維持対象のガードと拒否配送の一次ソースを照合して停止経路を確認したため、指定された基準で A1 と判定する。実機再現済みという意味ではない。

**直し方の案:** 主スレッドの公開操作入口で、Busy 判定より前にポンプの存在を確認して再生成する。列を保持するなら、これにより次の enqueue が無くても次の Update で旧結果を配送できる。PlayMode に「Stop 成功を積む → ポンプだけを破棄 → Start/Stop を再試行 → 次フレーム以降に元の完了が一度だけ届く → その後の再開始が Busy にならない」を追加する。別案として、ポンプ破棄時に列の所有する印を明示的に解放して結果を破棄する方針でもよい。

### C4-2 — B: Snapshot の NUL フィルターの旧挙動は未確認のまま（R3-7 継続）

**内容:** 置換型との衝突は直ったが、NUL フィルターを除去する方式が1.xと同じかは依然未確認。旧 `conforms` は文字列の完全一致が偽でも `UTType(other)` を呼ぶため、JSON で全文が届いた事実だけから非一致とは断定できない。例えば `public.text\0suffix` に対し、旧 OS の型解決が接頭部を解釈するなら、旧側で一致した項目を v4 は除去する。ただし、この型解決の実際の結果は本レビューでも測定していない。具体的な非互換が確定していないので A1 にはしない。

**根拠 file:line:** `設計:59,70–79`。`Manager@f74c626^:1413–1418,1444–1445` と `Bridge@8f06a8a1/UnityMacClipboardJsonParser.swift:333–338` は JSON 配列の経路。`Native@8f06a8a1/Data/Repository/ClipboardRepositoryImpl.swift:168–179` と同 `ClipboardTypeIdentifierValidator.swift:53–60` は旧照合。HEAD も `Native/Data/Repository/ClipboardTypeIdentifierValidator.swift:55–62` に同じ型解決がある。`Header:39–40,251–253` は新 C ABI の文字列境界とフィルター契約を示すが、旧 `UTType` の結果を保証しない。

**直し方の案:** D-4(f) の旧挙動の断定を外し、3章に「1.x の NUL 入りフィルターは未測定。2.0.0 は当該要素を非一致として扱う」と記録する。旧版との同値性を保証する場合は、別途許可された実機検証で、既知の型の接頭部を含む NUL フィルターと通常/NUL の混在を1.xに渡して確認する。今回はアプリ実行禁止のため、その測定は行っていない。

## 検証の記録と評価

ラウンド3の11指摘は **直った9件、直っていない2件、一部0件**。元の A1（C3-1・C3-2・R3-1）は修正された。新規の欠陥は0件。未解消分は **A1 1件（C4-1）、B 1件（C4-2）**であり、A1 が0になったという結論にはできない。

`python3 -B scripts/check_design_consistency.py artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-cabi-design-v4.md` は終了コード1。FAIL は `設計:11,19` の `0.1` 見出しレベルと、`設計:36` の外部文書の D-12 を未定義 ID と扱う検査。前版からの機械照合項目であり、今回の動作指摘には数えない。SKIP もあるため、この結果で ABI・変換・非同期動作を検証した意味にはならない。

Unity・xcodebuild・tart・ssh・アプリは実行していない。コミットは行わず、このレビュー出力以外のファイルには書き込んでいない。
