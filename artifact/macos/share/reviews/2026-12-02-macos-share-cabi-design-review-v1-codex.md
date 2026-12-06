# macOS Share C ABI 設計レビュー v1（Codex）

対象: `artifact/macos/share/designs/2026-12-02-macos-share-cabi-design-v1.md`。ソースの静的照合のみ。Unity・xcodebuild・tart・ssh・アプリは実行していない。

区分: A1 = 具体的に契約が壊れ、設計5章で指定された検証では検出を保証できないもの。A2 = 実装時のコンパイル・指定検証で顕在化するもの。B = 検証手段・互換性の判定基準の修正が必要なもの。

根拠のパスは以下の略記を用いる。行番号は実際に読んだファイル、または `git show` の出力に `nl -ba` を付けたもの。

- `設計` = 対象ファイル。
- `記録` = `artifact/macos/share/designs/2026-12-02-macos-share-vm-test-plan-v4.md`。
- `H` = `Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS/mac-native-toolkit-capi-2.0.0.xcframework/macos-arm64_x86_64/MacLibraryCApi.framework/Versions/A/Headers/NativeToolkitC/Share.h`。
- `CS/` = `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Share/`。
- `旧CS` = `git show f74c626^:Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Share/MacShareManager.cs`。
- `N/` = `/Users/jonghyunkim/Desktop/native-toolkit/`。現在の参照コミットは `31514fd50c755d96c8872d51715be48acccb2523`。
- `旧N/` = 同リポジトリの `8f06a8a1` を `git show` で読んだもの。

| ID | 区分 | 内容 | 根拠 file:line | 直し方の案 |
|---|---|---|---|---|
| C-1 | A1 | **Manager 破棄時に、遅れて届く完了の変換に必要な情報まで消える。** D-1 は番号から操作・サービス名を引く表を `OnDestroy` で空にし、その後の完了は新たに生きている Manager のイベントへ届ける。しかし、例えば `ShareViaService("com.example.unknown", text)` の受付後、完了前に旧 Manager を破棄して新 Manager を作ると、`NO_SHARE_TARGET` が戻っても操作名と入力サービス名を復元できず、D-8 の全文と `MacShareResult.Operation` を保てない。失敗時のネイティブ引数は番号・エラー・0・NULL だけである。1.x は操作別の静的コールバックを残し、ネイティブが完成したエラー文を渡すので、受け手を消してもこの情報は失わない。**検出漏れ:** D-12 のテスト境界は「番号と結果」を受ける位置であり、完成済みの結果を渡す `OnDestroy`／未知番号テストは、境界より前の情報喪失を検出しない。V-2 に破棄・再生成の項目もない。 | `設計:30`（表の内容・全消去）、`設計:37`（名前を表から補う）、`設計:41`・`設計:69`・`設計:77`（テスト境界）、`H:126`（完了の引数）、`N/mac/MacLibraryCApi/MacLibraryCApi/Share/ShareReceiver.swift:45`・`:56–59`（system_code=0、失敗result=NULL）、`旧CS:96–104`・`:205–220`・`:224–237`（破棄と操作別の受信口）、`旧N/mac/UnityMacPlugin/UnityMacPlugin/Share/UnityMacShareManager.swift:72–85`、`旧N/mac/MacLibrary/MacLibrary/Share/Domain/Error/ShareError.swift:67–68`（ネイティブが名前入りの文を作る）、`CS/MacShareResult.cs:14`（公開Operation） | 破棄では per-call の受け手と旧 Manager への参照だけを外し、操作・サービス名はネイティブ完了まで番号に紐付けて残す。完了で結果を組み立ててから記録を取り出す。完成済み `MacShareResult` の配布テストに加え、登録→破棄→新 Manager→生のエラー完了からの変換を確認し、Operation・名前入り全文・個別コールバック0回・イベント1回を検証する。 |
| C-2 | A1 | **本文中の NUL をそのまま C 文字列化すると、共有内容が途中で切れる。** `MacShareItem.Text("before\0after")` は D-2 の整形を通るが、C ABI の `value` は NUL 終端なので Swift に届く本文は `"before"` になる。1.x は JSON の `\u0000` をパーサーで復元し、文字列をそのまま activation item にする。公開入力を同じにしたまま本文が欠ける差分に対し、設計には NUL の拒否・置換の決定がない。**検出漏れ:** V-1 の組み立て読み戻しに NUL のケースは指定されておらず、V-2 の通常の文字列共有はピッカーを閉じた結果しか確認しないため、本文が切れても同じ成功結果になる。 | `設計:31–34`（入力の整形）、`設計:38`（構造体への移行）、`設計:69`・`設計:77–78`（検証）、`H:39`・`:90–97`（NUL終端のvalue）、`N/mac/MacLibraryCApi/MacLibraryCApi/Common/CApiString.swift:62–67`（validatingCStringで読む）、`N/mac/MacLibraryCApi/MacLibraryCApi/Share/ShareMapping.swift:99–109`（valueをそのままrequiredへ）、`CS/MacShareJsonBuilder.cs:141–159`（制御文字をJSONエスケープ）、`旧N/mac/UnityMacPlugin/UnityMacPlugin/Share/UnityMacShareJsonParser.swift:29–43`（JSONからStringへ）、`旧N/mac/MacLibrary/MacLibrary/Share/Data/Converter/ShareItemConverter.swift:28–31`（本文を保持）、`記録:37`・`:98`（本文内容ではなく結果を確認） | C ABI に表現できない NUL を黙って切らない方針を明記する。例えば項目の値・任意文字列・文字列配列に NUL があれば C# 側で明示的な失敗として返し、1.x との差分に記録する。NUL を含む本文の整形と、実際の C 文字列としての読み戻しを V-1 に追加する。 |
| C-3 | B | **`ACTIVITY_FAILED` のメッセージは1.x互換ではなく、その差分を判定する検証がない。** サービスがユーザー取消以外のエラーを返す場合、1.x は `Failed to share: <error.localizedDescription>.` を返す。D-8 はこれを `The sharing service failed.` に変更するが、D-8 の「1.x の文に合わせる」という説明と、6章の持ち越す文言差分にこの変更が含まれていない。2.0.0 の C ABI は詳細を返さないため、旧全文は現在の5宣言から復元できない。V-1 で新しい固定文だけを期待しても互換性の根拠にならず、V-2 は実在サービスでのこの失敗を発生させない。 | `設計:37`（ACTIVITY_FAILED文言）、`設計:38`（5宣言）、`設計:69`・`設計:77–78`（検証）、`設計:82`（差分一覧）、`旧N/mac/MacLibrary/MacLibrary/Share/Presentation/SharePickerPresenter.swift:194–200`（取消以外の失敗）、`旧N/mac/MacLibrary/MacLibrary/Share/Domain/Error/ShareError.swift:71–74`（旧全文）、`旧CS:215–220`（旧文をFailureへ渡す）、`N/mac/MacLibraryCApi/MacLibraryCApi/Share/ShareMapping.swift:128`（ACTIVITY_FAILEDへ集約）、`N/mac/MacLibraryCApi/MacLibraryCApi/Share/ShareReceiver.swift:56–59`（詳細なし）、`記録:79`・`:110`（名指しの実在サービスは対象外、Copyは成功のみ） | 旧メッセージと新メッセージを既知の契約差として3章・6章に明記し、D-8 の互換性の説明を限定する。V-1 に ACTIVITY_FAILED の変換ケースを置き、「旧文を保持する」のではなく「詳細を失うため固定文に変更する」という期待を明示する。 |

集計: A1 2件、A2 0件、B 1件。仮説だけの指摘は含めていない。

照合した範囲では、item/request/service request のサイズ24/40/48と全オフセットは `N/mac/MacLibraryCApiTests/StructLayoutTests.m:165–187` および `H:89–120` に一致する。項目種別は `H:80–83` と設計D-5の対応に相違なし。イベント→個別コールバックは `旧CS:248–253`・`記録:94` と設計D-6/D-7が一致する。進行中の拒否、前面確認→項目変換→サービス探索の順序は `N/mac/MacLibrary/MacLibrary/Share/MacShareManager.swift:235–252`、`N/mac/MacLibrary/MacLibrary/Share/Data/Repository/ShareRepositoryImpl.swift:75–90`、`N/mac/MacLibrary/MacLibrary/Share/Presentation/SharePickerPresenter.swift:139–152` と設計の記載に不一致を認めない。
