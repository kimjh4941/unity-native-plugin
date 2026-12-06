# macOS Clipboard C ABI 設計 v2 差分レビュー（Codex）

対象は `artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-cabi-design-v2.md`。前回の C-1〜C-5・R-1〜R-26 の修正確認と、v2 で変更された D-4・D-5・D-7・D-8・D-9 および対応する検証計画だけをレビューした。判定は設計の修正状況であり、未実装のコードの動作確認ではない。

以下の略記は実際に読んだファイルを指す。`@8f06a8a1` と `@f74c626^` の行番号は、それぞれ指定されたリポジトリの `git show` 出力を採番したもの。

- `設計` = `/Users/jonghyunkim/Desktop/unity-native-plugin/artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-cabi-design-v2.md`
- `項目表` = 同ディレクトリの `2026-12-02-macos-clipboard-vm-test-plan-v4.md`
- `Header` = `/Users/jonghyunkim/Desktop/unity-native-plugin/Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS/mac-native-toolkit-capi-2.0.0.xcframework/macos-arm64_x86_64/MacLibraryCApi.framework/Versions/A/Headers/NativeToolkitC/Clipboard.h`
- `CS/` = `/Users/jonghyunkim/Desktop/unity-native-plugin/Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Clipboard/`
- `共通CS/` = `/Users/jonghyunkim/Desktop/unity-native-plugin/Packages/com.jonghyunkim.nativetoolkit/Runtime/`
- `CApi/` = `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibraryCApi/MacLibraryCApi/`
- `Native/` = `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibrary/MacLibrary/Clipboard/`
- `Native@8f06a8a1/` = `/Users/jonghyunkim/Desktop/native-toolkit` の `8f06a8a1:mac/MacLibrary/MacLibrary/Clipboard/`
- `Bridge@8f06a8a1/` = 同コミットの `mac/UnityMacPlugin/UnityMacPlugin/Clipboard/`
- `Manager@f74c626^` = このリポジトリの `f74c626^:Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Clipboard/MacClipboardManager.cs`

native-toolkit の照合対象 HEAD は `31514fd50c755d96c8872d51715be48acccb2523`。

## 前回指摘の判定

「直った」は元の問題に対する判断。関連する別の不備は新指摘へ参照する。前回 C 区分の未反映事項はこの表に記録し、新指摘として増やしていない。

| 前回 ID | 判定 | 確認結果と根拠 file:line |
|---|---|---|
| C-1 | 直った | D-4 が項目ごとの「表現数→その項目の型」の順を指定し、複合入力の試験も追加した。`設計:43,70`、`Native@8f06a8a1/Application/UseCase/ClipboardContentValidator.swift:46–56`。null とこの検査との優先順位は C2-5。 |
| C-2 | 直った | 書き込みの型キーの U+0000 を C# で 1504 にする。`設計:43,70`、`Native@8f06a8a1/Data/Repository/ClipboardTypeIdentifierValidator.swift:32–45`、`Header:39–40,153–160`。 |
| C-3 | 一部 | 基準更新を追加したが、非同期呼び出しの発行と基準更新の完了を同一視している。C2-1。`設計:47`、`CApi/Clipboard/ClipboardReceiver.swift:382–390`、`CApi/Common/Registry.swift:254–258`。 |
| C-4 | 一部 | 67587 の対象は全検出へ広げたが、1515→1514 と列挙外パターンの9002→9005は残る。既知の差分としての記載は改善したが、旧番号の維持そのものは未達。`設計:43,58–59,83`、`Native@8f06a8a1/Data/Repository/ClipboardRepositoryImpl.swift:269–279`、`Native/Data/Repository/ClipboardRepositoryImpl.swift:272–283`、`CApi/Clipboard/ClipboardMapping.swift:282–283`。 |
| C-5 | 一部 | 例外境界・finally 解放・1599 完了と印の解除は D-9 に追加。ただし例外注入と解放回数の確認は試験表に無く、受信値の入口だけでは解放を検証できない。C2-4。NULL の規則には別の誤り C2-3。`設計:48–49,70–71`、`Header:38,131–138,225–231`。 |
| R-1 | 直った | 常駐ポンプが「積んだフレームより後」のみ配り、購読者内の再呼び出しも試す。空になるまで回す dispatcher に同一フレームの失敗を再投入する問題を解消する方針。`設計:44,68,71`、`共通CS/Common/UnityMainThreadDispatcher.cs:55–62`、`共通CS/iOS/Clipboard/IosClipboardLaterPump.cs:9–19`。 |
| R-2 | 一部 | null の項目・配列要素・byte[] を9002、印の取得前と明記した。単独入力の問題は修正。ただし構造・型不正との優先順位は未確定（C2-5）。Snapshot の C の INVALID_PARAMETER→1512 という広い写しも残る。`設計:42–43,70`、`CS/MacClipboardJsonBuilder.cs:62–74,141–150`、`Manager@f74c626^:1029–1049,1413–1429`。 |
| R-3 | 直った | 生の名前の ordinal 順を明記し、順の試験を追加。元の Swift の sorted と、この11個のASCII名について一致する。`設計:46,70`、`Bridge@8f06a8a1/UnityMacClipboardJsonParser.swift:417–420`、`CS/MacClipboardPayloads.cs:443–456`、`CS/MacClipboardJsonParser.cs:200–210`。 |
| R-4 | 一部 | 絞らないときも全項目の添字を返す方針は修正済み。既存 XML コメントの訂正は変更一覧に無い。`設計:46,67–72`、`Native/Data/Repository/ClipboardRepositoryImpl.swift:167–174`、`CS/MacClipboardSnapshotResult.cs:29–34`。 |
| R-5 | 直った | listener の user_data を世代とし、旧 listener の除去を新しい done の内部へ移した。登録元の識別と、次の Update まで二重登録を残す問題への修正は入った。`設計:41,47,71`、`Header:208,238`、`CApi/Clipboard/ClipboardReceiver.swift:525–539`。基準更新に関しては C2-1。 |
| R-6 | 直った | 現在と開始待ちの両ハンドルを一度ずつ除去し、直後に0とする。破棄の試験も追加。`設計:47,71`、`Header:279–287`、`CApi/Clipboard/ClipboardReceiver.swift:418–419,425–435,504–511`。 |
| R-7 | 一部 | C-3 と同じ。基準を更新する手段の選択は正しいが、listener の配信開始との間に非同期の隙間が残る。`設計:47`、`Native/Application/UseCase/CheckForegroundChangeUseCase.swift:30–33`、`CApi/Clipboard/ClipboardReceiver.swift:525–539`。C2-1。 |
| R-8 | 直った | 「番号ごとに固定だった」という誤認を撤回し、値を省いた固定文への変更を既知差分にした。全文表の追加を修正成立の条件とはしない。`設計:42,60,83`、`Native/Domain/Error/ClipboardError.swift:93–104,111–127`。 |
| R-9 | 直った | 67587 を3つの検出すべての既知差分にした。`設計:58,83`、`Native/Data/Repository/ClipboardRepositoryImpl.swift:213,227,240,279–283`。番号維持の要求とは C-4 の残件。 |
| R-10 | 一部 | try/catch、finally、読み取り例外での完了・印解除は追加。ただし前回提案の「ReadData以外は成功時NULL禁止」自体が metadata の契約を広く解釈しすぎていた。C2-3 で訂正する。解放と例外の試験は C2-4。`設計:48,70–71`、`Header:229–231`、`CApi/Clipboard/ClipboardReceiver.swift:352–355`。 |
| R-11 | 一部 | Read の表現単位の32 MiB上限・9006と試験を追加。ReadData の ntk_bytes にも同じ上限を適用することは当該節に明記されていない。`設計:46,70`、`CS/MacClipboardConstants.cs:87–94`、`CS/MacClipboardJsonParser.cs:95–107`。ReadData にも適用して確認する実装チェック項目として残す。 |
| R-12 | 一部 | 名前と書き込みの型は追加したが、Snapshot の matchingTypes は抜けたまま（C2-2）。ReadData について前回の「1.x はJSONで型全文を渡した」は誤りで、実際は string utType の直接 P/Invoke。そこを新規退行とは断定しない。`設計:43`、`Manager@f74c626^:254–256`、`CS/MacClipboardJsonBuilder.cs:141–150`、`CApi/Clipboard/ClipboardMapping.swift:170–174`。 |
| R-13 | 直った | 破棄・リセット後の列を捨てる規則、破棄後の試験、MC-14b の順を記録対象とする行が追加された。`設計:44,61,71`、`CS/MacClipboardManager.cs:396–410,774–778,2110–2117`。 |
| R-14 | 一部 | 生の完了値を入れる internal 関数は追加。しかし発行・remove・free の代替／観測口は未指定。受信側の状態遷移だけを通しても一度だけの除去・解放は検証できない。C2-4。`設計:49,71`、`CS/MacClipboardManager.cs:457–465`、`Header:282–287`。 |
| R-15 | 直った | 期待値を写しの表から生成しないことを明示。前回提案の全直積表を文書へ追加しなくても、誤った表を自己確認する穴は塞ぐ方針になった。`設計:70`、多対一の実体は `CApi/Clipboard/ClipboardMapping.swift:277–286`。 |
| R-16 | 直った | F-1 は結果読み17・完了型11に訂正し、検出コールバックの第2引数 request_id も明記。delegate 型12の記載と整合する。`設計:26,67`、`Header:208–238,289–323`。 |
| R-17 | 一部 | callback、struct_size、予約、NULL要素、UTF-8等は追加。同じ型の重複、scope種別と名前の組み合わせ、size>0かつdata=NULL等はなお列挙されない。新規の動作欠陥には数えない。`設計:28`、`CApi/Clipboard/ClipboardMapping.swift:67–96,128–134`、`Header:153–169`。 |
| R-18 | 直った | WRITE_REJECTED の写しから Clear を除外。`設計:42`、`Native/Data/Repository/ClipboardRepositoryImpl.swift:182–186`。 |
| R-19 | 直っていない | F-5 は依然「1.x のブリッジの形」のみ。非有限の金額のnull化と文字列内NULの置換は既知差分に記録されていない。amount:null を今のパーサーが受け付けない点も残る。`設計:30,46,58–60,83`、`CApi/Clipboard/ClipboardValuesJson.swift:9–13,69–76,159–166`、`CS/MacClipboardJsonParser.cs:368–376`。 |
| R-20 | 直った | Copy・Append の ownership と Clear の count の写しを追加した。`設計:46`、`Header:209–210`、`CApi/Clipboard/ClipboardReceiver.swift:180–182,195–197`。 |
| R-21 | 直っていない | 0〜4以外をUnknownにする指定は無い。現在HEADの既知値は0〜4なので、現行で発生済みの障害とは扱わない。`設計:46`、`Header:45,123–128`、`CS/MacClipboardPayloads.cs:403–404,488–499`。 |
| R-22 | 一部 | D-9 により例外流出と所有ハンドルの漏れを防ぐ規則は入ったが、不正scopeのイベントをログ付きで捨てる指定は無い。`設計:46,48`、`Header:316–319`、`CS/MacClipboardManager.cs:2455–2470`。 |
| R-23 | 直った | MC-31 を1回で固定した。`設計:34,57`、`Native/Presentation/ClipboardChangeMonitor.swift:179–190`。 |
| R-24 | 直っていない | 要求側確保のfinally解放とPlayer用P/Invokeガードは追記されていない。D-9 は結果側ハンドルの話。新しい実行済みリークとは断定しない。`設計:45,48–49`、`CApi/Clipboard/ClipboardMapping.swift:27–29`、`共通CS/macOS/Common/MacNativeToolkitCApi.cs:132–137`、`CS/MacClipboardManager.cs:457–465`。 |
| R-25 | 一部 | D-4 は引き続き「null・空」で、空白も断るとは書いていない。その読み方なら旧契約に合うが、IsNullOrEmptyを使うことと空白入力の確認は未明記。1302の文は固定文差分の方針へ統合された。`設計:42–43,60`、`Bridge@8f06a8a1/UnityMacClipboardManager.swift:182`。 |
| R-26 | 一部 | Clipboard/*.swift という参照でEntry/Handlesも含むようになった。Commonの参照と7構造体のサイズ・offsetの期待は依然省略。StructLayoutTests.mへの参照はあるため、実装時にその期待を直接採用できる。`設計:18,70`、`/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibraryCApiTests/StructLayoutTests.m:26–69`。 |

## 今回の指摘

A1 は具体的な入力・実行順で契約が破れ、明記された検証項目ではその条件を扱わないもの。B は検証手段または合否条件の穴であり、未実装コードの障害を断定するものではない。前回の残件を詳述する指摘も、新しい ID で対応を明示する。

| ID | 区分 | 内容 | 根拠 file:line | 直し方の案 |
|---|---|---|---|---|
| C2-1 | A1 | **D-8 の基準更新は done の中では完了しないため、C-3/R-7 の通知差が残る。** 基準がcount=10のscopeで、poll前に11へ変わり、新listenerのdoneが成功する場合を考える。内部checkの呼び出しは後のmain queueへ処理を積むだけで、その場で基準は変わらない。一方、doneから戻ると新listenerはwatchingになる。内部checkの実処理より先に実行可能なpollが走る順では、新listenerが11の古い変化を通知する。1.x はstart内で11を既読にしてから監視を始めた。これは許される実行順から導く欠陥であり、VMでの発生頻度を測った主張ではない。Editorの予定項目は差し替え順・失敗・破棄のみで、内部checkを遅延させ、その間にpollする条件は無い。MC-32も再開始後に書くため、この開始前の変化を試さない。 | `設計:47,71,79`。`CApi/Clipboard/ClipboardReceiver.swift:382–390` → `CApi/Common/Registry.swift:254–258`、`CApi/Common/MainQueue.swift:12–17` がcheckを後で実行する。`CApi/Clipboard/ClipboardReceiver.swift:525–539` はdone後に配信を有効にする。基準保持は `Native/Presentation/ClipboardChangeHub.swift:74–88`、比較と配信は `Native/Presentation/ClipboardChangeMonitor.swift:150–161`。旧startは `Native@8f06a8a1/Presentation/ClipboardChangeMonitor.swift:78–88`。試験は `項目表:75`。 | 新listenerをpendingの世代として扱い、**内部checkの完了まで**新listenerのイベントと開始成功の公開を保留する。内部check成功のコールバックで基準更新を確認し、旧listenerを除去してactive世代を切り替える。失敗なら旧listenerを保持する。内部checkには公開CheckForegroundChangeのslotを消費しない専用の完了口を使う。「書く→poll前に再開始→checkを遅延→poll→check完了」の試験を追加する。 |
| C2-2 | B | **D-4 のNUL対策にSnapshotのmatchingTypesが含まれず、型名を切り詰める入力を未検証のまま残す。** 1項目に `public.utf8-plain-text` がある状態で、型フィルターを `public.utf8-plain-text\0suffix` にすると、新しいC配列ではNULより前の型になり、完全一致の分岐で項目0が一致する。1.xはJSONから全文を復元してUTTypeの照合へ渡していた。旧UTTypeがこのNUL入り文字列をどう評価するかは未実測なので、「旧は必ず未一致」とは断定しない。具体的な欠落は、NULで要求の型名が変わる経路について拒否・互換性の方針と期待値が無いこと。D-4の型の検証はCopy/Appendの表現のみで、Snapshotは空配列とnull要素のみ。MC-7も空配列である。 | `設計:43,70`、`Header:39–40,251–253`。`CS/MacClipboardJsonBuilder.cs:141–150,209–226` と `Bridge@8f06a8a1/UnityMacClipboardJsonParser.swift:333–338` が旧フィルター全文を渡す。旧照合は `Native@8f06a8a1/Data/Repository/ClipboardRepositoryImpl.swift:168–172`、`Native@8f06a8a1/Data/Repository/ClipboardTypeIdentifierValidator.swift:53–59`。新配列は `共通CS/macOS/Common/MacNativeToolkitCApi.cs:73–78,124–128`、`CApi/Common/CApiString.swift:54–66`。新しい完全一致の分岐は `Native/Data/Repository/ClipboardTypeIdentifierValidator.swift:55–62`。空配列の試験は `項目表:45`。 | matchingTypesの各文字列にもNULの方針を明記する。9005で拒否する方針なら、Snapshotに適用することと差分を明示して試す。旧結果の厳密維持を選ぶ場合は、旧UTTypeの評価を先に確認し、切り詰めずに同じ一致結果を作る。上記1項目と正常・NUL入り要素の混在を試験に加える。 |
| C2-3 | A1 | **D-9の成功時NULL禁止が、合法なDetectMetadataの完了を1599へ変える。** 具体的な入力はコールバック `(error=NONE, types=0, content_type=NULL)`。これはmetadataの文字列が任意というC契約に合い、Receiverもその形を作れる。D-9の例外はReadDataだけなので、そのとおり実装するとmetadataの成功を失敗に変える。既存C#パーサーは空のmetadataTypesとnullのcontentTypeIdentifierを成功として受け付ける。予定試験にこの合法な組み合わせは無く、VMのmetadata項目はplain textの失敗経路だけである。実OSでこの組み合わせが発生する条件は今回未実測であり、67587になるplain textが成功するとは主張しない。 | `設計:48,70–71`。`Header:229–231` はCONTENT_TYPEが無いとき文字列NULL。`CApi/Clipboard/ClipboardReceiver.swift:352–355` は型が無いときもNONEとNULLを渡す。`Native/Data/Repository/ClipboardDetectionMapper.swift:114–122` は空集合・任意の型名を作れる。`CS/MacClipboardJsonParser.cs:226–242` は同じ形を受け付ける。VMの条件は `項目表:65`。 | NULLを拒否するのは必須のトップレベル結果（Read/Snapshot/CreatePasteboard名/DetectValues JSON）に限定する。DetectMetadataはビットと任意文字列を別に扱い、`types=0, NULL`の成功を試す。前回R-10の提案もこの点では修正が必要。 |
| C2-4 | B | **D-10の受信値の入口では、D-8/D-9の所有権ルールを検証できない。** Editorで生のdoneを呼ぶだけでは、`listener_remove`が実際に一度呼ばれたか、破棄後のread/bytes/string/changeが一度freeされたかを観測できない。D-9の例外注入も試験表には無い。このままでは、状態だけを0にしてnative除去を省いた実装や、例外経路だけfreeを忘れた実装が予定の受信値テストを通りうる。これは検証設計の欠陥で、既にリークしているという指摘ではない。 | `設計:48–49,70–71` は生の完了入口のみを試験手段として挙げる。既存Editorの口も発行を消すことを明記する `CS/MacClipboardManager.cs:457–465`。除去義務は `Header:282–287`、結果の所有権は `Header:131–138,219–231`。破棄後の現行早期returnは `CS/MacClipboardManager.cs:2110–2117,2124–2127,2455–2458`。 | 発行時の戻り値・out_listenerと、remove/freeを置き換え・計数できるEditorの口を指定する。読み取り関数を投げさせる試験、破棄後に各所有ハンドルを届ける試験を追加し、例外流出なし・通常時1599が一度・印解除・free/remove一度を観測する。done/changeはactiveとpendingの世代を分け、pending失敗後にも旧世代のイベントが届くことを確認する。 |
| C2-5 | B | **D-4の(a)項目順の検証と(b)null要素の検証の優先関係が未確定。** 例は「項目0が不正な型、項目1のbyte[]がnull」。1.xでは全内容のJSON構築中にnullで失敗し、nativeの型検証に到達せず、印取得前の9002になる。D-4(a)の順に項目0の型を先に検査すると1504を後で出す経路になり、番号だけでなく同フレームの再呼び出しのBusyも変わる。v2は(b)で9002を指定したが、(a)より先に全体を検査することまでは指定していない。実装順による欠陥なのでA1とは断定せず、複合入力の合否条件の穴として扱う。 | `設計:43–44,70`。`CS/MacClipboardJsonBuilder.cs:57–74` はJSON構築でbyte[]をBase64化する。`Manager@f74c626^:1029–1049` は構築失敗を9002で返した後に印を取得する。型検証は `Native@8f06a8a1/Application/UseCase/ClipboardContentValidator.swift:49–56`。現在の印と配送の関係は `CS/MacClipboardManager.cs:770–778`。 | 既存の主スレッド・破棄・要求サイズ等のガードを保ち、その後、null要素を全体から先に検出して9002で拒否する。Busy判定に通った呼び出しについて(a)のnative相当検証を行い、失敗はD-5へ送る。上記の複合入力と、処理中の操作への不正入力の番号・印の所有をManager経由で試す。 |

## 検証と結論

静的照合のみ実施。Unity・xcodebuild・tart・ssh・アプリは実行していない。指定の出力ファイル以外は変更していない。

`python3 -B scripts/check_design_consistency.py artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-cabi-design-v2.md` は終了コード1。FAILは `設計:20` の外部iOS設計への `D-12` 参照をこの文書内の未定義IDとして検出した1件。参照先が外部であることは同じ行に明記されており、今回の動作指摘には数えない。SKIPもあり、構造体やC#変換の正しさを機械検査で確認したという意味ではない。

今回の指摘は **A1 2件、A2 0件、B 3件**。D-5のフレーム制約とD-7のパターン順の元の問題は修正された（`設計:44,46,70–71`）。監視の再基準化とmetadataのNULL規則は修正が必要（C2-1・C2-3）。SnapshotのNULフィルターは互換性の期待を確定して試す（C2-2）。前回のC区分の残件は表に留め、差分外の再レビューはしていない。
