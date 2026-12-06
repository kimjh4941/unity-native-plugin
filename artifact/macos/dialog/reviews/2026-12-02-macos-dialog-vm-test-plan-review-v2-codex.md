# macOS Dialog VM テスト計画 v2 差分レビュー

| 前回 ID | 判定 | 確認結果・根拠 file:line（略号は表の後に定義） |
|---|---|---|
| C-1 | 直った | MD-6 をヘルプ 2 回＋OK 1 回にし、共通の回数規則も修正した（`v2:29`、`v2:40`）。1.x はヘルプ通知で modal を終了せず、通常終了時にも結果を返す（`ML1:327`、`ML1:329`、`ML1:821`、`ML1:834`、`Br1:58`）。 |
| C-2 | 直った | MD-23 に OK 操作と同期失敗＋通常成功の 2 回を明記し、GC 停止も全項目の規則に含めた（`v2:79`、`v2:96`）。C# は検証後も呼び出しを続け、Swift は既定 options を作る（`C#:362`、`C#:367`、`C#:386`、`UM1:101`、`UM1:141`）。 |
| C-3 | 直った | MD-5b に欄なし・題ありを追加し、入口拒否と互換処理の判断先を記載した（`v2:39`）。1.x の題設定は optional な欄に対して行い、2.0.0 はこの組合せを拒否する（`ML1:621`、`ML1:632`、`Map2:85`、`Map2:86`）。 |
| C-4 | 直った | 空の directory を MD-26 に追加し、保存側 MD-26s も同じ扱いとした（`v2:65`）。1.x の空文字は URL にせず、2.0.0 は開く側・保存側とも空文字を拒否する（`Br1:107`、`Br1:344`、`Map2:194`、`Map2:204`、`Map2:219`）。 |
| C-5 | 直った | 保存名 NULL を K-2 に加え、message を非 null にした独立の MD-32 を追加した（`v2:23`、`v2:67`）。名前の無条件変換と 2.0.0 の optional 読み取りに対応する（`Br1:333`、`Map2:202`）。 |
| C-6 | 直った | MD-6 をヘルプ 2 回と完了 1 回の別集計にした。C# の写し先は後続設計で決めることも明示した（`v2:40`）。別のヘルプ callback が完了前に複数回来る契約と整合する（`H2:227`、`H2:229`、`Recv2:101`、`Recv2:102`）。 |
| C-7 | 直った | ボタン題を OK-a／OK-b に分け、a 表示中の b 不在、a 終了後の b 表示、各 1 回を要求した（`v2:42`）。結果には要求本文がなく、通常結果はボタン題を返すため、この区別で識別できる（`C#:56`、`Br1:60`）。 |
| C-8 | 直った | MD-14・16 を各 2 件の選択にし、複数選択命令の追加を作業に含めた（`v2:59`、`v2:61`、`v2:94`）。2.0.0 の複数選択フラグとパス列の確認になる（`Map2:192`、`H2:252`、`H2:257`）。 |
| R-1 | 直った | MD-9 に背景からの呼び出しと NOT_FOREGROUND の差分を追加した（`v2:43`）。C の受け口は foreground 固定である（`Recv2:29`）。追加手順の後始末には C2-1 が残る。 |
| R-2 | 一部 | MD-4b で null key equivalent の Escape ケースを追加したが、前回要求した既定ボタンなしの Return ケースはなく、MD-4 もキー入力ではなく題の押下のまま（`v2:36`、`v2:37`、`前回R:32`）。既定指定の有無で設定する枝は異なる（`ML1:658`、`ML1:660`、`Alert2:78`、`Alert2:80`）。追加ケースの比較記録には C2-2 も残る。 |
| R-3 | 直った | C-3 と同じ。MD-5b の入力と入口拒否は実装に合う（`v2:39`、`Map2:85`、`Map2:86`）。 |
| R-4 | 直った | C-4 と同じ。MD-26 と保存側 MD-26s の扱いを追記した（`v2:65`、`Map2:194`、`Map2:204`、`Map2:219`）。 |
| R-5 | 直った | C-5 と同じ。K-2 と、保存名 null を独立に試す MD-32 に反映した（`v2:23`、`v2:67`、`Br1:333`、`Map2:202`）。 |
| R-6 | 直った | ヘルプで閉じず、ヘルプごとの結果と OK の結果を受ける 1.x の予想に修正した（`v2:40`、`ML1:823`、`ML1:834`、`ML1:329`）。2.0.0 の別 callback も区別した（`v2:40`、`H2:227`）。 |
| R-7 | 直った | alert-help の追加を MD-6 と実装作業に明記した（`v2:40`、`v2:94`）。現行の命令分岐には未実装なので、追加作業として扱う記載で整合する（`Drv:206`、`Drv:239`）。 |
| R-8 | 直った | MD-23 に表示されるアラートの OK 操作、2 回の結果、GC 停止が揃った（`v2:79`、`v2:96`）。検証の戻り値を使わない経路と既定 options に対応する（`C#:362`、`C#:386`、`UM1:101`、`UM1:141`）。 |
| R-9 | 直った | MD-24 を非表示とし、C# の失敗とネイティブ検証の失敗を区別した（`v2:80`、`C#:159`、`C#:374`、`ML1:316`、`ML1:812`、`Icon1:156`）。2.0.0 の値検証も入口の enum 検査とは別である（`Map2:137`、`Use2:33`）。 |
| R-10 | 直った | MD-10 とそれを参照する MD-17・19 に、取消時の directory 空文字と C# での写し方を記載した（`v2:55`、`v2:62`、`v2:64`）。開く側・保存側の実装と一致する（`Resp2:58`、`Resp2:71`、`Map2:244`）。 |
| R-11 | 直った | 相対化の前に fixture と結果の両側の symlink を解く手順を追加した（`v2:51`）。 |
| R-12 | 一部 | a→b の予想、固有のボタン題、各結果の集計は修正した。ただし呼び出しは同じフレームの 2 回だけで、前回指摘した a 表示中の追加要求は未追加（`v2:42`、`前回R:42`）。表示中の完了から別ダイアログを要求でき、待ち行列に入る契約もある（`ML2:19`、`ML2:21`）。 |
| R-13 | 直った | D-1 に、1.x の先頭ボタン成功／パネル取消と、2.0.0 の CANCELED_BY_SYSTEM を記載し、VM で起こす口がない理由も明記した（`v2:24`、`v2:89`）。両版の応答変換に合う（`ML1:698`、`ML1:673`、`ML1:772`、`Resp2:47`、`Resp2:59`、`Resp2:72`）。 |
| R-14 | 直った | C-8 と同じ。ファイル・フォルダーを各 2 件選ぶ計画になった（`v2:59`、`v2:61`、`v2:94`、`Map2:192`）。 |
| R-15 | 直った | MD-31 を 6 つの Show* に広げた（`v2:66`）。2.0.0 はアラート・開くパネル・保存パネルの message を optional として読む（`Map2:89`、`Map2:195`、`Map2:201`）。 |
| R-16 | 直った | MD-20 に有効なボタンを指定し、buttons null の MD-21b と題 null の MD-27 を追加した（`v2:75`、`v2:77`、`v2:82`）。1.x の Length 参照と題の省略、2.0.0 の題必須に対応する（`C#:329`、`UM1:91`、`Map2:110`）。 |
| R-17 | 直った | D-2 と MD-9b に、表示中の別機能の完了順を記録する項目を追加した。他機能側の追加は別表で扱う理由を記載した（`v2:25`、`v2:44`、`v2:108`）。main queue の仕事が表示中も進む変更は一次ソースに明記されている（`ML2:18`、`ML2:21`）。 |
| R-18 | 直った | 基準を指定された 8f06a8a1 に修正し、Unity ブリッジとその下の MacLibrary を調査対象にした（`v2:11`）。同梱版の pin は 1.14.0／macOS 1.3.0（`VER:32`、`VER:36`、`VER:37`）。 |
| R-19 | 一部 | 保存結果は paths に統一され、MD-24 の不要な OK 操作も消えた（`v2:51`、`v2:64`、`v2:80`）。一方 MD-19 は依然「見込み／実測で直す」であり、前回指摘した確定可能な取消結果の扱いが残る（`v2:64`、`前回R:49`）。実装は null パス・件数 -1・null directory を明示する（`Br1:363`）。 |
| R-20 | 直った | 全アラートの messageText を ID ごとにする共通規則と、MD-4 のボタン順を追加した（`v2:29`、`v2:36`）。手伝い役が static text で探す方式に合う（`SUI:264`、`SUI:266`）。 |
| R-21 | 一部 | 例外文の残りを実測で埋める方針は明示したが、対象は ShowFileDialog のみで、前回指摘した MultiFile／Save への拡張はない（`v2:81`、`v2:109`、`前回R:51`）。後二者にも独立の null 要素検査と失敗イベントがある（`C#:528`、`C#:598`、`C#:758`、`C#:812`）。 |

根拠の略号（すべて実際に読んだファイルの行番号）:

- `v2`: `artifact/macos/dialog/designs/2026-12-02-macos-dialog-vm-test-plan-v2.md`
- `前回R`: `artifact/macos/dialog/reviews/2026-12-02-macos-dialog-vm-test-plan-review-v1-subagent.md`
- `C#`: `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Dialog/MacDialogManager.cs`
- `VER`: `Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS/VERSION.txt`
- `Drv`、`SUI`: `Tools~/MacUiTests/NtkMacUiTests/DriverUITests.swift`、同ディレクトリの `SystemUI.swift`
- `Runner`: `Assets/NativeToolkitMacHarness/Runtime/MacHarnessRunner.cs`
- 以下の native-toolkit のルートは `/Users/jonghyunkim/Desktop/native-toolkit`。
- `Br1`、`UM1`: `git show 8f06a8a1:mac/UnityMacPlugin/UnityMacPlugin/Dialog/UnityMacDialogManagerBridge.m`、同ディレクトリの `UnityMacDialogManager.swift`。行番号は git show の出力に対するもの。
- `ML1`、`Icon1`: 同コミットの `mac/MacLibrary/MacLibrary/Dialog/MacDialogManager.swift`、同ディレクトリの `IconConfiguration.swift`。
- `H2`: `dist/1.15.0/mac/include/NativeToolkitC/Dialog.h`
- `Map2`、`Recv2`: `mac/MacLibraryCApi/MacLibraryCApi/Dialog/DialogMapping.swift`、同ディレクトリの `DialogReceiver.swift`
- `ML2`: `mac/MacLibrary/MacLibrary/Dialog/MacDialogManager.swift`
- `Alert2`、`Resp2`: `mac/MacLibrary/MacLibrary/Dialog/Presentation/AlertPresenter.swift`、同ディレクトリの `DialogResponseMapper.swift`
- `Use2`: `mac/MacLibrary/MacLibrary/Dialog/Application/ShowDialogUseCase.swift`

## v2 の変更・追加箇所での指摘

| ID | 区分 | 該当の ID | 内容 | 根拠 file:line | 直し方の案 |
|---|---|---|---|---|---|
| C2-1 | B | MD-9、後続の MD-9b など | 2.0.0 が期待どおりアラートを出さず NOT_FOREGROUND を返した場合、front の条件を満たさず、Player を背景に残す。同一 pass で後続の表示項目を続けると、その項目も背景状態で呼ばれるため NOT_FOREGROUND となり、予定の画面操作に進めない。 | `v2:43` は「アラートがあれば front」。`SUI:505`、`SUI:512`、`SUI:513` は Finder を前面にし Player が非 active になるまで待つ。復帰操作は `SUI:489`、`SUI:495`。`Runner:98`、`Runner:118`、`Runner:123` は同じ Player で項目を連続実行し、項目間の front はない。C の呼び出しは `Recv2:29` の foreground 固定（背景時の失敗契約は `ML2:55`）。 | MD-9 の終了処理で、アラートの有無にかかわらず front を実行し、前面復帰の成功を確認してから次の項目へ進む。 |
| C2-2 | B | MD-4b（R-2 の修正箇所） | Escape で閉じた場合と、閉じずにフォールバックの Cancel で閉じた場合が、比較用 detail では同じ「title=Cancel index=1 の 1 回」になる。追加した入力差分を結果記録から判別できず、1.x と 2.0.0 のキー動作を後で比較する記録が不足する。 | `v2:37` は両版共通の操作欄で条件付き Cancel を指示し、どちらも最終結果は Cancel の 1 回。`v2:29` の detail は受けたイベントの列だけで、Escape 後の表示状態やフォールバック使用を含まない。比較すべき設定経路の差は、1.x の null→空文字変換（`UM1:93`、`ML1:660`、`ML1:661`）と、2.0.0 の optional 読み取り・nil 時の非設定（`Map2:111`、`Alert2:80`、`Alert2:81`）にある。 | Escape 後・クリック前のアラート残存とフォールバック使用有無を detail に残す。最終イベントとは別に、Escape だけで閉じたかを比較・判定する。 |

## 機械照合の扱い

`python3 -B scripts/check_design_consistency.py` も実行した。decision ID の未定義検査は FAIL だが、`v2:96` の **MD-1〜32** 内の **D-1〜32** を拾ったもの。範囲の正規表現には単語境界がなく（`scripts/check_design_consistency.py:277`）、見つけた数を D-ID の参照として登録する（同 `:279`、`:282`）。この誤検出は設計上の指摘には含めない。
