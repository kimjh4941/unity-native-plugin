# macOS Share VM テスト計画 v2 差分レビュー

- 日付: 2026-12-02
- 対象: `artifact/macos/share/designs/2026-12-02-macos-share-vm-test-plan-v2.md`
- 比較元: 同じディレクトリの `2026-12-02-macos-share-vm-test-plan-v1.md`
- 範囲: C-1〜C-7、R-1〜R-17 の修正確認と、v1 → v2 の変更・追加箇所。変更外の再レビューは行っていない。
- 静的レビューのみ。Unity・xcodebuild・tart・ssh・アプリは実行していない。書き込みは本ファイルのみ。
- 区分: A1 = 誤った 1.x 予想、または VM の予定ケースでは検出できない 1.x / 2.0.0 の差の見落とし。A2 = 予定の実行で失敗として表面化する不備。B = 検証方法・網羅性の不備。

## 根拠の表記

以下の略号は表内の `略号:行番号` に使う。行番号は今回実際に読んだファイルのもの。`NT1/` は隣接リポジトリ `/Users/jonghyunkim/Desktop/native-toolkit` に対して `git show 8f06a8a1:<パス>` で読んだ出荷時ソース、`NT2/` は同リポジトリの現在のファイルを表す。

| 略号 | ファイル |
|---|---|
| V2 | `artifact/macos/share/designs/2026-12-02-macos-share-vm-test-plan-v2.md` |
| CS | `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Share/MacShareManager.cs` |
| JB | `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Share/MacShareJsonBuilder.cs` |
| DISP | `Packages/com.jonghyunkim.nativetoolkit/Runtime/Common/UnityMainThreadDispatcher.cs` |
| OLD-P | `NT1/mac/MacLibrary/MacLibrary/Share/Presentation/SharePickerPresenter.swift` |
| OLD-M | `NT1/mac/MacLibrary/MacLibrary/Share/MacShareManager.swift` |
| OLD-R | `NT1/mac/MacLibrary/MacLibrary/Share/Data/Repository/ShareRepositoryImpl.swift` |
| OLD-U | `NT1/mac/MacLibrary/MacLibrary/Share/Application/UseCase/ShareUseCases.swift` |
| OLD-E | `NT1/mac/MacLibrary/MacLibrary/Share/Domain/Error/ShareError.swift` |
| PARSE | `NT1/mac/UnityMacPlugin/UnityMacPlugin/Share/UnityMacShareJsonParser.swift` |
| H | `NT2/dist/1.15.0/mac/include/NativeToolkitC/Share.h` |
| RECV | `NT2/mac/MacLibraryCApi/MacLibraryCApi/Share/ShareReceiver.swift` |
| MAP | `NT2/mac/MacLibraryCApi/MacLibraryCApi/Share/ShareMapping.swift` |
| STR | `NT2/mac/MacLibraryCApi/MacLibraryCApi/Common/CApiString.swift` |
| NEW-M | `NT2/mac/MacLibrary/MacLibrary/Share/MacShareManager.swift` |
| NEW-R | `NT2/mac/MacLibrary/MacLibrary/Share/Data/Repository/ShareRepositoryImpl.swift` |
| RESOLVE | `NT2/mac/MacLibrary/MacLibrary/Common/Presentation/PresenterResolver.swift` |
| SUI | `Tools~/MacUiTests/NtkMacUiTests/SystemUI.swift` |
| DRV | `Tools~/MacUiTests/NtkMacUiTests/DriverUITests.swift` |
| STEPS | `Assets/NativeToolkitMacHarness/Runtime/MacHarnessSteps.cs` |
| COPY | `NT2/mac/MacLibraryCApiUITests/Support/CApiApp.swift` |
| LABEL | `NT2/mac/MacLibraryCApiUITests/Support/CApiOverlay.swift` |
| DIALOG | `artifact/macos/dialog/designs/2026-12-02-macos-dialog-vm-test-plan-v3.md` |

## Round 1 の判定

「一部」は変更済みの部分と残っている部分を区別した判定。「別の設計で決める」という記録だけでは、検証条件が確定したことにはしない。C 区分の旧指摘も判定するが、新規の実害指摘には数えない。

| 指摘 | 判定 | 確認結果・残件 | 根拠 file:line |
|---|---|---|---|
| C-1 | 直った | MS-16 に背景からの名指し呼び出しを追加。1.x のサービス不存在と 2.0.0 の前面制約の差が正しく、`front` も指定している。 | V2:48、OLD-P:95-105、RECV:26-28、NEW-R:75-85、RESOLVE:121-122、MAP:131 |
| C-2 | 直った | D-1 と除外理由を訂正。両版に結果未報告時の進行中保持があり、エラー表現だけが異なる。MS-15 もキャンセル後の再利用に限定した。 | V2:22、V2:45、V2:72、OLD-P:77-87、OLD-P:131-134、OLD-P:172-200、OLD-E:69-70、H:123-125 |
| C-3 | 直った | MS-17・18 が除外一覧と宛先一覧の null 要素を追加。1.x の一覧破棄と C ABI の入口拒否という差の説明は正しい。C# で正規化するかの決定は移行設計に明記して渡している。 | V2:50-51、JB:51-63、PARSE:50-52、MAP:64-85、STR:11-15、STR:54-56 |
| C-4 | 直った | MS-11 が集合比較をやめ、`event → call2`、閉じる前の通知、`event=2 / call1=0 / call2=1` を指定。順序と通知時点を判別できる。実装時は、この観測を終えてから Escape する。 | V2:41、CS:124、CS:224-229、CS:248-253、OLD-P:77-80 |
| C-5 | 直った | MS-11b がピッカー表示中の名指し呼び出しを追加。共通の進行中判定と別々の C# スロットに基づく予想は正しい。 | V2:46、CS:74-77、CS:224-237、OLD-P:77-80、OLD-P:99-105、H:128-137 |
| C-6 | 一部 | MS-19 で有効文字列と null 系項目の混在を追加し、1.x の予想も正しい。ただし null 項目と null value を一緒にしており、2.0.0 が入口拒否する場合にそれぞれの扱いを独立して確認できない。さらに手伝い役が拒否時に対応しない（C2-1）。2 種類を分け、各版の表示有無を指定する。 | V2:52、JB:31-46、PARSE:37-48、MAP:99-109、SUI:443-446 |
| C-7 | 一部 | MS-6〜9 などに `picker-absent` を追加したが、これは最大 30 秒の「消えるまで待つ」処理。結果到着後に実行すると、その前の出現や、命令中に消えたピッカーを不合格にできない。MS-23〜25 にも呼び出し後の非表示確認は追記されていない。呼び出しから結果到着までの出現監視と、出現した場合の失敗記録が必要。 | V2:36-42、V2:61-63、V2:77、DRV:227-229、SUI:463-470 |
| R-1 | 直った | MS-16 で背景の名指し経路を記録する。未知サービスより前面制約が先になる差も正しい。 | V2:48、OLD-P:95-105、RECV:27-28、NEW-R:75-85、RESOLVE:121-122 |
| R-2 | 直った | MS-17・18 で両配列の null 要素を追加。実在サービスを開かずに差を記録できる。 | V2:50-51、JB:51-63、PARSE:50-52、MAP:68-69、MAP:82、STR:54-56 |
| R-3 | 直った | 「1.x に無い」を撤回し、D-1 に旧エラーと新番号を記載。MS-15 の誤った括弧書きも除去した。 | V2:22、V2:45、V2:72、OLD-P:99-115、OLD-P:172-200、OLD-E:69-70、H:123-125 |
| R-4 | 直った | MS-6〜9 を既存の読取命令 `picker-absent` に変更。正常に UI が出ないケースで `picker-escape` が待ち続ける問題は解消。非表示を厳密に検証できるかは C-7 の残件。 | V2:36-39、DRV:224-229、SUI:443-446、SUI:463-470 |
| R-5 | 一部 | MS-12 は 3 秒待った後に Player が分岐する形へ修正。MS-10 も分岐を追加したが、結果を待つ期間が指定されていない。未着の結果とピッカー表示を区別する前に命令を選べてしまう。MS-12 と同様に待機条件を明記する必要がある。 | V2:40、V2:42、H:28-35、CS:224-229、DISP:43-61、DRV:224-229 |
| R-6 | 直った | MS-11b・11c で、名指しとの重複と C# の即時検証失敗との重複を追加。後者で元の `s_onShare` が失われる予想もコードと一致する。 | V2:46-47、CS:124-129、CS:168-178、CS:224-237、OLD-P:99-105 |
| R-7 | 直った | D-2 と MS-16b を追加。背景＋不正 URL の検証順の差を予定の VM 実行で記録できる。 | V2:23、V2:49、OLD-R:29-33、NEW-R:46-53、RESOLVE:121-122 |
| R-8 | 一部 | 6 章に持ち越し先を記録したが、重なりのケースは追加せず、VM で流さない理由も「別の機能」だけ。2.0.0 が同じ表示キューを使うことは既にヘッダーと実装で確定しており、未決の写し方ではない。重なりを記録するか、既知差分として明示して検証の持ち越し理由を具体化する。 | V2:91、H:128-129、NEW-M:22-32、NEW-M:82-86、DIALOG:113 |
| R-9 | 一部 | MS-14 を最後にする変更は正しい。ただし各項目前の `picker-absent` は、continuation が空であることを確かめない。進行中の検出と残りを止める条件が残る（C2-2）。 | V2:77、OLD-M:54-68、OLD-P:69、OLD-P:99-115、OLD-P:172-176、SUI:463-470 |
| R-10 | 一部 | 4 章で「入口拒否なら C は完了しない」を追記。ただし列挙は MS-17〜19 のみで、元の MS-10・23〜25 の拒否結果を C# がどう通知するか、イベント・call の回数は未確定。MS-23 は未知種別を渡す場合と、除去して 0 件を渡す場合を区別していない。対象全体について期待を決める必要がある。 | V2:40、V2:61-63、V2:78、H:32-35、MAP:51-54、MAP:99-109 |
| R-11 | 直っていない | MS-1 の全項目を「段 2 の実測」とする記載は残る。段 2 のコードはイベント、service、通知順を測っていない。実測範囲とコードからの予想を分ける。 | V2:31、STEPS:221-240、CS:248-253、OLD-P:172-178 |
| R-12 | 直った | MS-11 の旧文言全文、イベント総数、各 call の回数を明記した。 | V2:41、OLD-E:69-70、CS:124、CS:224-229 |
| R-13 | 直っていない | MS-25 は引き続き「記録する」。1.x は null 項目を除去した空配列がネイティブの `noValidItems` になり、`No shareable items were provided.` でイベント・call 各 1 回と予測できる。 | V2:63、JB:31-40、PARSE:31-37、OLD-U:22-27、OLD-E:57-58、CS:224-229 |
| R-14 | 一部 | MS-8 に `persistentDataPath` を追記したが、結果全体の置換対象はまだ「container の道」。失敗時の省略フィールドと `<from>` の `call1 / call2 / call-share / call-service` も定義していない。結果形式の残件。 | V2:27、V2:38、V2:41、V2:46、V2:80 |
| R-15 | 一部 | D-2 に Repository、MS-16 に MP2-20 と Receiver を追加した。一方、基本情報の出典一覧は据え置きで、UseCase・Objective-C bridge・OP-42/43 の補完はしていない。 | V2:10-11、V2:23、V2:48、OLD-U:22-27、RECV:85-106 |
| R-16 | 一部 | Copy 操作前の題の確認を移植すると追記した。一方、期待値の `service=Copy` は据え置き。移植元には英日ラベルと診断時のタイトル制限があるので、その範囲も明示する。 | V2:44、V2:79、COPY:755-768、COPY:771-784、LABEL:56-63、OLD-P:189-191 |
| R-17 | 直っていない | MS-13 は 1 章に残る。ただし手伝い役は新たに `picker-absent` となっており、章名も「ピッカーと名指しのサービス」。配置の変更はなくても実行上の欠陥はないため、新規指摘にはしない。 | V2:25、V2:43、DRV:227-229 |

## 差分からの新規指摘

旧指摘の未修正部分は上表に集約し、再採番して重複計上しない。以下は追加された行・修正方法そのものに生じた具体的な不備。

| ID | 区分 A1/A2/B | 該当の ID | 内容 | 根拠 file:line | 直し方の案 |
|---|---|---|---|---|---|
| C2-1 | A2 | MS-19 | **入口拒否を期待する版にも `picker-escape` を送る。** 2.0.0 の欄どおり null value を C に渡して `INVALID_PARAMETER` になれば、ピッカーは出ない。手伝い役はちょうど 1 つのピッカーを 60 秒待って失敗するため、想定どおりの入力拒否をテスト成功として記録できない。MS-10・17 で導入した表示有無への対応がこの追加行にない。予定の実行で検出されるため A1 にはしない。 | 計画: `artifact/macos/share/designs/2026-12-02-macos-share-vm-test-plan-v2.md:52`。入口で value を必須検査: `NT2/mac/MacLibraryCApi/MacLibraryCApi/Share/ShareMapping.swift:109`、`NT2/mac/MacLibraryCApi/MacLibraryCApi/Common/CApiString.swift:11-15`。拒否では完了なし: `NT2/dist/1.15.0/mac/include/NativeToolkitC/Share.h:32-35`。手伝い役の待機: `Tools~/MacUiTests/NtkMacUiTests/DriverUITests.swift:224-226`、`Tools~/MacUiTests/NtkMacUiTests/SystemUI.swift:443-446`。 | 移行設計で入力の扱いを決めた上で、表示を期待する版は `picker-escape`、拒否を期待する版は結果を待って `picker-absent` にする。結果で分岐するなら待機期間・打切り条件も書く。null 項目と null value は別ケースに分ける。 |
| C2-2 | B | 4 章の全項目前処理・D-1（R-9 の修正方法） | **「ピッカーが無い」を「次の共有を開始できる」の代わりにしている。** D-1 のようにサービスを選んでピッカーが閉じた後も、結果通知が来なければ continuation は残る。その状態でも `picker-absent` は成功し、次の有効な共有は `already in progress` で失敗する。新設した前処理はこの状態を検出せず、残りを止める条件もない。MS-14 を最後にしたことと、プロセス状態の確認は別々に必要。 | 計画: `artifact/macos/share/designs/2026-12-02-macos-share-vm-test-plan-v2.md:22`、同 `:77`。結果未報告時の保持: `NT1/mac/MacLibrary/MacLibrary/Share/Presentation/SharePickerPresenter.swift:99-115`、同 `:172-178`。進行中の拒否: 同 `:77-80`、同 `:99-105`。読取対象は popover の有無だけ: `Tools~/MacUiTests/NtkMacUiTests/SystemUI.swift:463-470`。 | UI の後片付け確認とは別に、前項目の完了を待つ。状態が不明なら有効テキストで未知サービスを呼び、`Sharing service unavailable: com.example.unknown.` が返ることを確認する。`already in progress` やタイムアウトなら残りを中止し、別プロセスで再開する。この確認用呼び出しの通知を各ケースの集計に混ぜない。 |

## 検証と総合評価

前回の A1（C-1〜3、重複する R-1〜3）はすべて解消。差分の新規指摘は **A1 0、A2 1、B 1**。特に C-7 の非表示監視、R-8 の機能間キュー差分の扱い、R-9 の進行中確認、R-10 の C# の通知期待には残件がある。

`PYTHONDONTWRITEBYTECODE=1 python3 scripts/check_design_consistency.py artifact/macos/share/designs/2026-12-02-macos-share-vm-test-plan-v2.md` を実行。終了コード 1。`cited sections exist` が `('2.0.0', 40)` と `('6.4', 41)` を未定義節として報告した。前者は版、後者は native-toolkit の外部文書への参照であり、いずれも本文内の節参照ではない。これらを新しい動作欠陥として数えていない。その他の実施対象検査は OK、対象を持たない検査は SKIP。機械照合の全項目合格とは扱わない。

本レビューは設計書と一次ソースの照合結果であり、VM 実測結果は追加していない。
