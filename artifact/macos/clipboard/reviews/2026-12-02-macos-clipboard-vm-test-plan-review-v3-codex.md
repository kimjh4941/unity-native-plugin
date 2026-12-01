# macOS Clipboard VM テスト計画 v3 差分レビュー

- 対象: `artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-vm-test-plan-v3.md`
- 範囲: round 2 の C2-1〜C2-3・R2-1〜R2-14 の修正判定、および v2→v3 の変更・追加部分。静的照合。
- 判定: 「直った」は前回指摘の問題を解消、「一部」は一部が残る、「直っていない」は問題が残る。VM の実測による合格判定ではない。

## 根拠の表記

以下の略号に行番号を付けて `file:line` を示す。`CS/` は `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Clipboard/`、`NT/` は `/Users/jonghyunkim/Desktop/native-toolkit/`。`N1/` は同リポジトリで **`git show 8f06a8a1:<path>` を読んだ出力**の行番号であり、現行ファイルの行番号ではない。

| 略号 | ファイル |
|---|---|
| T3 | `artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-vm-test-plan-v3.md` |
| RC2 | `artifact/macos/clipboard/reviews/2026-12-02-macos-clipboard-vm-test-plan-review-v2-codex.md` |
| RR2 | `artifact/macos/clipboard/reviews/2026-12-02-macos-clipboard-vm-test-plan-review-v2-subagent.md` |
| M | `CS/MacClipboardManager.cs` |
| P | `CS/MacClipboardPayloads.cs` |
| J | `CS/MacClipboardJsonBuilder.cs` |
| Prs | `CS/MacClipboardJsonParser.cs` |
| E | `CS/MacClipboardErrorInfo.cs` |
| H | `NT/dist/1.15.0/mac/include/NativeToolkitC/Clipboard.h` |
| Map | `NT/mac/MacLibraryCApi/MacLibraryCApi/Clipboard/ClipboardMapping.swift` |
| Rcv | `NT/mac/MacLibraryCApi/MacLibraryCApi/Clipboard/ClipboardReceiver.swift` |
| Str | `NT/mac/MacLibraryCApi/MacLibraryCApi/Common/CApiString.swift` |
| Mon1 | `N1/mac/MacLibrary/MacLibrary/Clipboard/Presentation/ClipboardChangeMonitor.swift` |
| Trk1 | `N1/mac/MacLibrary/MacLibrary/Clipboard/Application/UseCase/ClipboardChangeTracker.swift` |
| Val1 | `N1/mac/MacLibrary/MacLibrary/Clipboard/Application/UseCase/ClipboardContentValidator.swift` |
| Lazy1 | `N1/mac/MacLibrary/MacLibrary/Clipboard/Data/Promise/LazyDataProvider.swift` |
| U1 | `N1/mac/UnityMacPlugin/UnityMacPlugin/Clipboard/UnityMacClipboardManager.swift` |
| Copy2 | `NT/mac/MacLibrary/MacLibrary/Clipboard/Application/UseCase/CopyContentUseCase.swift` |
| Privacy | `NT/artifact/topics/macos-c-abi/results/2026-11-30-macos-c-abi-1a-before-1b-plan.md` |

## round 2 の各指摘の判定

| 指摘 | 判定 | 確認結果・残る点 | 根拠 file:line |
|---|---|---|---|
| C2-1 | 直った | MC-25〜27 が `DetectValues` にも単独要求を指定した。メール単独と電話単独で結果を分けるため、DetectValues 側だけ序数で要求マスクを作る取り違えも比較対象になった。 | `T3:58–60`、`P:354–373`、`H:104–110`、`Rcv:325–337` |
| C2-2 | 直った | MC-36 は書き込み後の count に対応するイベントを待つため、poll が先に消費したことを確認できる。逆方向は MC-36b に分離し、60 秒間隔に対して 65 秒待つので、次の通常 tick を待たずに不通知を判定する計画でもなくなった。 | `T3:78–79`、`Mon1:103–111,125–136`、`Trk1:28–32`、`H:272–274` |
| C2-3 | 直った | 登録 A の開始完了を待ってから B を失敗させ、共通イベント・A・B を別々に数える。MC-33 の間隔 0 が成功した場合の登録にも依存しない。 | `T3:73–74`、`M:2703–2712`、`Mon1:72–85`、`Map:179–186` |
| R2-1 | 直った | null だけでなく、明示的な true→0、false→1 を EditMode の必須条件に追加。反転を忘れた写しを明示的 true の条件が捕捉する。 | `T3:24`、`P:320–334`、`J:87–90`、`H:179–186`、`Map:141–149` |
| R2-2 | 直った | C2-2 と同じ。イベント到着後の False・False と、Check が先の True・False／後続イベントなしを別々に確かめる。 | `T3:78–79`、`Mon1:103–111,135–136`、`Trk1:28–32` |
| R2-3 | 直った | 金額の検出を確定予測から記録へ変更し、取れなければ便・荷物の文字列へ替え、循環のうち検出できる一つを使う方針を追加した。空集合だけの一致をビット変換の証拠にする前回の問題には対処している。ここで便名等の実際の検出成功を認定しているわけではない。 | 前回の条件: `RR2:72`。対応: `T3:59`。循環の根拠: `P:366–373`、`H:108–110` |
| R2-4 | 直った | MC-48 をその回の最後と指定した。static の破棄済み状態を後続ケースに持ち込む問題に対処した。 | `T3:93`、`M:33–36,384,479–481` |
| R2-5 | 直っていない | 無効入力の同期拒否と single-flight の組み合わせを確認するケースも、印の寿命を決める条件もない。8 章は R-10 を「スナップショットの型の数」と説明しており、この指摘への保留理由になっていない。C3-1 に具体例を再掲。 | 前回: `RR2:74`。現状: `T3:25–26,49,88–89,124`。契約: `M:1048–1066`、`H:32–35` |
| R2-6 | 直った | MC-25 にメール単独の `DetectValues` とメール値 1 件、電話単独では値なしを追加。C2-1 と同じ。 | `T3:58`、`Rcv:325–337`、`Map:194–218` |
| R2-7 | 直った | MC-49 に null UTI の別ケースを追加し、C 入口の `INVALID_PARAMETER` を記載した。1.x 欄は「C# の確かめか」と未確定にしているが、読んだソースでは C# は検証せず、ネイティブブリッジが 1302 を返す経路である。 | `T3:25–26,94`、`M:1263–1266,1303–1306`、`U1:80–81,178–182`、`Map:162–165`、`Str:11–17` |
| R2-8 | 直った | MC-16 に空データの書き込み・読み出しと、空配列／null の区別を記録するケースを追加。C ABI の空データはサイズ 0 のハンドルで、不在の NULL と別であることも記載した。 | `T3:40`、`Prs:95–108`、`H:214–216`、`Rcv:240–243` |
| R2-9 | 一部 | 上限は 49 に更新され、45〜49 の欠落は解消。ただし「MC-1〜49」だけでは枝番 33b・36b と削除済み 44 の扱いが明示されず、前回提案の正確な実行対象一覧にはなっていない。記述整合の残件として扱い、動作上の新規指摘には数えない。 | 前回: `RR2:78`。現状: `T3:74,79,104,110` |
| R2-10 | 一部 | 区分を B・C に変更した点は修正済み。未修正項目ごとの理由は追加されず、R-10 の説明も誤っている。とくに同期拒否と single-flight の残件は detail の型数比較では解決しない。 | 前回: `RR2:79`。現状: `T3:124`。R-10 の内容: `RR2:74`、`RC2:75`、`M:1048–1066` |
| R2-11 | 直っていない | 除外理由は「同じ AppKit の振る舞い」のまま。MacLibrary が閾値を超える単一項目を遅延供給する、という限定条件を除外理由に反映していない。 | `T3:101`、`Val1:26–37`、`Lazy1:9–17,38–48`、`Copy2:39–43` |
| R2-12 | 直った | D-2 に不正な間隔・null UTI・未知ビットを追加。C 入口の拒否条件と照合できる一覧になった。なお D-2 の「扱い」欄が空で、その文章が D-3 の余分な第 4 セルに移っているのは表組みの残件。 | `T3:25–26`、`Map:179–186,208–218`、`Str:11–17` |
| R2-13 | 直った | 検出 fixture を Player の Copy で書くことと、Player に preview 設定を入れないことを指定した。設定を入れて測った過去の値を、今回の固定期待として扱ってもいない。 | `T3:58,64,110`、`Privacy:34,160,188` |
| R2-14 | 直った | main で取得した Instance を worker に渡す手順に変更した。worker で GameObject を作り得る取得処理を避けている。 | `T3:91`、`M:20–23` |

判定は **直った 13 件、一部 2 件、直っていない 2 件**。根拠は上表の各行。

## 今回の指摘

v3 差分から独立した新規不具合は確認しなかった。以下の C3-1 は、未解消の R2-5 を今回の区分で再掲したものであり、別の新規件数として重複計上しない。

| ID | 区分 A1/A2/B | 該当の ID | 内容 | 根拠 file:line | 直し方の案 |
|---|---|---|---|---|---|
| C3-1 | B | D-2・MC-14・MC-42（R2-5 の残り） | **入口拒否の後、同じフレームの正常な Copy が受理されるかを比較できない。** 1.x は項目 0 の Copy でも進行中の印を取り、Swift 側の処理は main actor の Task で実行するため、同じフレームの 2 回目は 9001 になる。**仮説（将来の移行実装の反例）:** C の同期拒否で印を即時に解放する実装なら 2 回目は受理される。現行 C ABI の不具合を主張するものではない。MC-14 は通常の 2 回呼び出し、MC-42 は空内容単独なので、この組み合わせの差は検証しない。 | 検証の指定: `T3:25–26,49,88,124`。1.x の印と呼び出し: `M:1048–1066`。Swift の非同期配送: `U1:53–74,127–130`。空内容のエラー: `Val1:44–47`。C の入口拒否: `Map:114–118`、`H:32–35`。9001: `E:152–153`。 | 空内容 Copy と正常 Copy を同じフレームで呼び、両方の結果・回数を記録するケースを足す。または入口拒否時の印の寿命を移行設計の必須決定として明記する。8 章の R-10 の説明もこの内容に対応させる。 |

A1 は 0 件、A2 は 0 件。残る動作検証上の指摘は B の C3-1。D-1 の反転は必須 EditMode 条件で、DetectValues の要求ビットは VM 項目で捕捉する指定になっている（`T3:24,58–60`）。

## 機械照合・実施範囲

`PYTHONDONTWRITEBYTECODE=1 python3 scripts/check_design_consistency.py artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-vm-test-plan-v3.md` を実行。節参照検査は終了コード 1 で、`0.5`（`T3:70`）、`5.1`（`T3:37`）、`5.2`（`T3:101`）、`5.3`（`T3:44`）、`6.1`（`T3:40`）を missing とした。該当箇所は間隔の値または別文書への参照であり、この出力を動作上の新規欠陥には数えない。検査器が本文の数値参照を文書内見出しと照合する実装は `scripts/check_design_consistency.py:175–181,250–254`。

Unity・xcodebuild・tart・ssh・アプリは実行していない。書き込みはこのレビュー結果ファイルのみ。コミットは行っていない。
