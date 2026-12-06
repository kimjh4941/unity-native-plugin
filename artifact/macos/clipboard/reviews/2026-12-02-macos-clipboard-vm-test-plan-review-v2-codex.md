# macOS Clipboard VM テスト計画 v2 差分レビュー

- 日付: 2026-12-02
- 対象: `artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-vm-test-plan-v2.md`
- 範囲: v1 の C-1〜C-12・R-1〜R-26 の修正確認、および v1→v2 の変更・追加部分。静的照合のみ。
- 判定: 「直った」は指摘の問題を解消、「一部」は問題の一部が残る、「直っていない」は未修正。後工程への保留を明記しただけの項目は、検証が追加されたとは数えない。ただしR-17は前回の提案自体が「試しを追加、または追加しない理由を記載」を認めているため、その条件で判定する。
- 新規指摘の区分: A1 = VM の予定手順では捕まらない誤った1.x予測・移行差分の見落とし、A2 = 予定手順の実行で表面化する不整合、B = 検証方法の穴。

## 根拠の表記

以下の略号と行番号を組み合わせて `file:line` を示す。`N1/` は `/Users/jonghyunkim/Desktop/native-toolkit` に対する **`git show 8f06a8a1:<path>` の出力**の行番号。`N2/` は同リポジトリの現行ファイル。`CS/` は `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Clipboard/`。

| 略号 | ファイル |
|---|---|
| T1 | `artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-vm-test-plan-v1.md` |
| T2 | `artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-vm-test-plan-v2.md` |
| M | `CS/MacClipboardManager.cs` |
| P | `CS/MacClipboardPayloads.cs` |
| J | `CS/MacClipboardJsonBuilder.cs` |
| E | `CS/MacClipboardErrorInfo.cs` |
| V | `CS/MacClipboardDetectionResults.cs` |
| BData | `CS/MacClipboardReadDataResult.cs` |
| H | `N2/dist/1.15.0/mac/include/NativeToolkitC/Clipboard.h` |
| Map | `N2/mac/MacLibraryCApi/MacLibraryCApi/Clipboard/ClipboardMapping.swift` |
| Rcv | `N2/mac/MacLibraryCApi/MacLibraryCApi/Clipboard/ClipboardReceiver.swift` |
| Str | `N2/mac/MacLibraryCApi/MacLibraryCApi/Common/CApiString.swift` |
| Mon1 | `N1/mac/MacLibrary/MacLibrary/Clipboard/Presentation/ClipboardChangeMonitor.swift` |
| Trk1 | `N1/mac/MacLibrary/MacLibrary/Clipboard/Application/UseCase/ClipboardChangeTracker.swift` |
| U1 | `N1/mac/UnityMacPlugin/UnityMacPlugin/Clipboard/UnityMacClipboardManager.swift` |
| Val1 | `N1/mac/MacLibrary/MacLibrary/Clipboard/Application/UseCase/ClipboardContentValidator.swift` |
| Type1 | `N1/mac/MacLibrary/MacLibrary/Clipboard/Data/Repository/ClipboardTypeIdentifierValidator.swift` |
| Err1 | `N1/mac/MacLibrary/MacLibrary/Clipboard/Domain/Error/ClipboardError.swift` |
| Repo1 | `N1/mac/MacLibrary/MacLibrary/Clipboard/Data/Repository/ClipboardRepositoryImpl.swift` |
| Repo2 | `N2/mac/MacLibrary/MacLibrary/Clipboard/Data/Repository/ClipboardRepositoryImpl.swift` |
| Hub2 | `N2/mac/MacLibrary/MacLibrary/Clipboard/Presentation/ClipboardChangeHub.swift` |
| M2 | `N2/mac/MacLibrary/MacLibrary/Clipboard/Manager/MacClipboardManager.swift` |
| Privacy | `N2/artifact/topics/macos-c-abi/results/2026-11-30-macos-c-abi-1a-before-1b-plan.md` |
| R5 | `artifact/macos/clipboard/results/2026-09-05-macos-clipboard-implementation-feature-result-v5.md` |
| Driver | `Tools~/MacUiTests/NtkMacUiTests/DriverUITests.swift` |
| Steps | `Assets/NativeToolkitMacHarness/Runtime/MacHarnessSteps.cs` |
| Runner | `Assets/NativeToolkitMacHarness/Runtime/MacHarnessRunner.cs` |

## 前回指摘の判定

### C-1〜C-12

| 指摘 | 判定 | 確認結果・残る点 | 根拠 file:line |
|---|---|---|---|
| C-1 | 一部 | MC-25〜27で `DetectPatterns` の単独要求を追加した。`DetectValues` の単独要求は指定されていないため、その入口だけ序数でマスクを作る誤りは残る。C2-1参照。 | `T2:53–57`、`P:354–373`、`H:104–110`、`Rcv:308–337` |
| C-2 | 一部 | 不正な非空UTI・空UTIの予測と、1.xの拒否がネイティブブリッジにあることは正しく訂正。提案された `ReadData(null)` の別ケースはない。nullはC入口拒否、空文字は受理という別経路が残る。 | `T2:35,81`、`M:1263–1266`、`U1:178–188`、`Map:162–165`、`Str:11–17,62–67` |
| C-3 | 直った | 背景中の2変更について、復帰時の1回の比較というコード上の見込みを記載。過去の2イベントとの食い違いを明示し、手伝い役の書き込み後countも記録する。 | `T2:67,103`、`Mon1:125–136,154–165`、`Trk1:28–32`、`R5:219–228` |
| C-4 | 直った | 通常の辞書を使う公開APIの比較から重複型ケースを外した。Cの配列での重複拒否と、C#の辞書の構築を混同しなくなった。 | `T2:98`、`P:181–194`、`J:62–74`、`Map:128–134` |
| C-5 | 一部 | D-2に入口拒否時の完了なし・release済みと公開結果1回を記載。ただし、入口戻り値・ネイティブ完了回数・release回数を分ける記録または別の検証先は未指定。公開イベントだけの記録では解放の誤りを判定できない。 | `T2:23,25,83–84`、`H:32–37`、`Rcv:126–133` |
| C-6 | 一部 | MC-33bで失敗後も変更イベントが来ることを追加。ただし期待は共通の `ClipboardChanged` 1回だけで、旧 `onChanged` への配送を確認しない。C2-3参照。 | `T2:70`、`M:340–344,2703–2717` |
| C-7 | 直った | MC-38で開始未完了の停止を9001にし、先発の開始完了が残ることを確認する。C ABIの開始前removeによる `CANCELED` との差も記載。 | `T2:72`、`M:2032–2038,2093–2104`、`Rcv:504–510` |
| C-8 | 直った | 停止完了を待ち、停止後のイベント0に加えて2回目の停止成功も確認する。C#がvoidのremoveから公開完了を作る必要を明記した。 | `T2:71`、`U1:411–420`、`M:903–907`、`H:285–287` |
| C-9 | 一部 | MC-35を未使用の名前付きscopeに替えた点は正しい。MC-36は変更を追加したが、pollとの順を制御せず、Checkが先に消費した変更をpollが再通知しないことも確認しない。C2-2参照。 | `T2:73–74`、`Trk1:28–32`、`Mon1:103–111,125–136`、`M2:129–136` |
| C-10 | 一部 | MC-15で非空データの往復を追加。サイズ0の表現をCopyし、`Data != null` かつ長さ0になることを確認するケースはない。不在のnullとの区別は未検証。 | `T2:35–36`、`BData:30–41`、`H:214–216`、`Rcv:240–243` |
| C-11 | 直った | MC-45で書き込みUTIの1504と、C ABIの完了 `INVALID_TYPE` を追加。読み出しUTIの成功・データなしと区別している。 | `T2:85`、`Val1:49–57`、`Type1:32–37`、`Err1:65–68`、`Map:128–135,272` |
| C-12 | 直った | MC-46〜48でworker、null content、破棄後の呼び出しを追加。予想9003・9005・9004はC#のガードと一致する。 | `T2:86–88`、`M:710–743,1018–1020`、`E:158–165`、`H:27–35` |

### R-1〜R-26

| 指摘 | 判定 | 確認結果・残る点 | 根拠 file:line |
|---|---|---|---|
| R-1 | 一部 | `DetectPatterns` のビット変換を単独要求で確認する修正は有効。提案にあった `DetectValues` の単独要求が残る。C2-1参照。 | `T2:53–57`、`P:354–373`、`H:104–110`、`Rcv:308–337` |
| R-2 | 直った | D-1に `LocalOnly` と `not_local_only` の反転を記載し、既定Copy→0をEditModeで必須にした。VMだけで保証する扱いではなくなった。 | `T2:22,97`、`P:320–334`、`J:87–90`、`H:179–186`、`Map:142–149` |
| R-3 | 直った | 1回の比較というコードの見込みと過去の実測を分け、change countも記録する形になった。 | `T2:67,103`、`Mon1:125–136,154–165`、`R5:219–228` |
| R-4 | 直った | 67587→`detectionDenied`→`READ_NOT_ALLOWED`を既知の差分として追加。1.xの1515からの変更と一致する。 | `T2:58`、`Repo1:269–279`、`Repo2:268–287`、`Map:282–283`、`H:62` |
| R-5 | 直った | `not a uti` の読み出しを `NONE`・データ `NULL` に訂正。読み出しは書き込み用のUTI検証を通らない。 | `T2:35`、`Map:162–165`、`Repo2:147–151`、`Rcv:240–243` |
| R-6 | 一部 | 空UTIのC ABI予測と、1302を維持するにはC#に互換処理が要る点は修正。nullUTIの独立ケースは未追加。 | `T2:81`、`U1:178–188`、`Str:11–17,62–67`、`M:1263–1266` |
| R-7 | 一部 | `AlwaysAllow` 固定をやめて記録する形にした。ただしPlayerでpreview設定を有効にするかは未指定。引用したVM値はその設定を読み手に入れた測定である。 | `T2:60`、`Privacy:34,160,188` |
| R-8 | 直った | 複数listenerであること、旧受け手を外す必要、先に外すと変更を落とす危険を明記した。 | `T2:68`、`Hub2:16–26,74–88,99–104`、`Mon1:78–85` |
| R-9 | 一部 | MC-33bで61による失敗後の共通イベントを追加したが、旧登録・新登録別の受信は未指定。MC-33の0が2.0.0では成功するため、その後どの登録が生きているかも揃えていない。 | `T2:69–71`、`Map:179–186`、`M:340–344,2703–2712`。C2-3参照 |
| R-10 | 一部 | D-2に同期拒否と公開完了1回を追加。ただし空内容Copy→同じフレームの正常Copyなど、拒否とsingle-flightの関係を比較する項目はない。MC-14は従来のCopy2回のまま。 | `T2:23,45,83–84`、`M:1049–1059`、`U1:53–74`、`H:32–35` |
| R-11 | 一部 | 名前付き `CheckForegroundChange` はMC-35で追加。名前付き所有権でのAppendと変更イベントのscope確認は追加せず、8章で後工程に保留した。 | `T2:73,116`、`H:188–195,316–319`、`Hub2:19–21` |
| R-12 | 直った | MC-35を未使用の名前付きscopeでTrue→Falseにした。既存の一般scopeの基準を初回と取り違える問題を解消した。 | `T2:73`、`Trk1:28–32`、`Mon1:85,91–101`、`H:272–274` |
| R-13 | 直った | MC-34の2回目の停止とMC-38で、冪等性・開始中の停止・Cのvoid removeとの差を追加した。 | `T2:71–72`、`U1:411–420`、`M:2065–2070,2093–2099`、`Rcv:504–510` |
| R-14 | 直っていない | 定義外の列挙値は8章に保留しただけで、試しは追加していない。1.xの辞書参照での失敗とCの未知ビット拒否の比較は残る。 | `T2:117`、`P:471–472`、`M:1637–1646`、`Map:208–218` |
| R-15 | 一部 | 「確認が出たら閉じる」をやめ、時間切れ失敗に変更。ただし誰が検出fixtureを書くか、preview設定、`alert-absent`で確認不在を調べる手順は未指定。確認の出た原因を再現可能に切り分けられない。 | `T2:49,54–57,103`、`Privacy:19,34,163–164`、`Driver:213–217` |
| R-16 | 直った | MC-44を削除し、通常の公開C#入力では辞書が重複型を保持しないことを除外理由にした。 | `T2:98`、`P:184,192–194`、`J:62–74` |
| R-17 | 直った | 前回提案の代案である「追加しない理由の記載」を満たし、V-14の扱いを決める時へ保留した。大きさを指定して手伝い役内でデータを作る試し自体は未追加であり、実行の網羅が増えたという判定ではない。 | 前回の代案: `artifact/macos/clipboard/reviews/2026-12-02-macos-clipboard-vm-test-plan-review-v1-subagent.md:54`。対応: `T2:94,103,115` |
| R-18 | 直っていない | MC-21は依然「JSONを鍵を並べ替えて記録」。公開結果は解析済みの型で、元JSONを公開しない。公開プロパティをどう比較するかへ直す必要がある。 | `T2:57`、`M:2578–2599`、`V:197–233` |
| R-19 | 直った | static delegate・`MonoPInvokeCallback`を根拠にK-1を対象外とし、GCを止めない方針を確定した。 | `T2:13`、`M:299–317,2272–2276` |
| R-20 | 直った | 「ほか10、計13」に修正され、イベント宣言の数と一致する。 | `T2:7`、`M:133–214` |
| R-21 | 直った | iOSへの相対パスを `../../../ios/...` に修正した。 | `T1:12`、`T2:12` |
| R-22 | 直っていない | MC-6の2項目のfixture、各ケースの開始状態・実行順、4章の実行先は未明記。特にMC-6は直前に追加したMC-15が1テキスト項目であり、そのままではmatching 2→1の前提を満たさない。 | `T2:36–37,79–88`、`Repo2:165–177`、`Runner:97–119` |
| R-23 | 直っていない | MC-14は「記録する」「Busyの見込み」のまま。先発が完了する前の同一操作拒否は、コードから確定できる。 | `T2:45`、`M:1049–1059`、`U1:53–74` |
| R-24 | 直っていない | MC-36の2.0.0列は「記録して比べる」のまま。追跡を共有する契約はヘッダーにも実装にもある。さらにv2では書き込みを足したため、Falseを期待するにはpoll済みの条件が必要になった。 | `T2:74`、`H:272–274`、`M2:129–136`、`Trk1:28–32`。C2-2参照 |
| R-25 | 直った | 行全体を4096バイト以内にし、書き込み後のcountを返す要件を6章に追加した。 | `T2:103`、`Driver:325–343` |
| R-26 | 直っていない | MC-20の実機件数への注記と、終了後検証の除外理由は未変更。「別fixture」とは記載されず、次世代の起動が通知バナーに依存する制約も説明されていない。 | `T1:42,76`、`T2:53,95`、`Steps:310–348`、`Runner:125–134` |

判定は **直った19件、一部13件、直っていない6件**。保留先を明記したものは上表で区別した。

## v2の変更・追加部分への指摘

前回と同じ残件は上表に集約し、以下では追加した検証の具体的な不足を記載する。

| ID | 区分 A1/A2/B | 該当の ID | 内容 | 根拠 file:line | 直し方の案 |
|---|---|---|---|---|---|
| C2-1 | A1 | MC-21・MC-25〜27（C-1・R-1の修正） | **単独要求を `DetectPatterns` に足しただけでは、`DetectValues` の要求ビットの取り違えが残る。** 具体例は、移行後のDetectPatterns側だけ正しく写し、DetectValues側の要求を `1u << (int)pattern` にする実装。メールだけを求めると電話を要求するが、MC-21をv1と同じ全11要求で実行する限り、誤変換でもマスクは同じであり、返ったJSONを正しく解析すれば記録も一致する。MC-25〜27にはDetectValuesの単独呼び出しが指定されていない。この例は将来の写しの誤実装を表が見逃す経路であり、現行C ABIの実装不具合を主張するものではない。 | 従来の全要求は `T1:42–43`、v2の単独要求とMC-21は `T2:53–57`。電話・メールの序数は `P:354–358`、Cビットは `H:104–105`。DetectValuesにも独立した要求入口があり、同じビット集合を解釈する: `Rcv:325–337`、`Map:194–218`。現C#も別の呼び出し口を持つ: `M:1733–1740`。 | MC-25〜27の各要求を `DetectValues` でも実行すると明記する。例えばメールだけのfixtureでメール単独→メール値あり・電話値なし、電話単独→両方なしを確認する。金額単独の要求も同様に、要求した配列と要求していない配列を公開結果で比較する。 |
| C2-2 | B | MC-36（C-9の修正） | **書き込み→Checkを足したが、pollが先に取ることを保証する手順がない。** 書き込みが次のtick直前か直後かで、最初のCheckはFalseにもTrueにもなりうる。1.x自体が正しくても「両方False」の判定は安定しない。またpollの通知を待つ方針だけでは、Checkが先に消費した変更を後のpollが再通知しない契約を確認できない。 | `T2:74`。pollは間隔を待ってtickする: `Mon1:103–111`。tickとCheckの判断基準は更新される前回count: `Mon1:125–136`、`Trk1:28–32`。2.0.0も共有する: `H:272–274`、`M2:129–136`。 | pollが先のケースでは、手伝い役が返したcountのイベントを待ってからCheckを2回呼ぶ。共有を逆方向にも確かめるケースでは、長いpoll間隔で開始し、書き込み→次のtick前のCheckでTrue→後のpollで同countのイベント0を確認する。 |
| C2-3 | B | MC-33b（C-6・R-9の修正） | **共通イベント1回だけでは、失敗した再開始で旧 `onChanged` が失われたことを検出できない。** ネイティブの旧監視は残したままC#の旧コールバックだけを消す、または失敗した新コールバックへ切り替える誤実装でも、共通 `ClipboardChanged` は1回届いて表の期待を満たす。さらに直前のMC-33の0は2.0.0では成功するため、「前」の登録をMC-32のものと同一視できない。 | `T2:69–70`。active/pendingの2枠は `M:340–344`、共通イベントとactiveへの配送は `M:971–972`、成功時だけactiveを差し替える処理は `M:2703–2712`。1.xは無効間隔の検査後にだけ旧監視を止める: `Mon1:72–85`。2.0.0の0は既定間隔: `Map:179–186`。 | MC-33bの開始時に登録Aの正常開始完了を待つ。別の登録Bで61を要求して失敗完了を待ち、書き込み後に共通イベント=1・A=1・B=0をそれぞれ記録する。0の差分を測るケースとは独立させる。 |

## 機械照合と実施範囲

`PYTHONDONTWRITEBYTECODE=1 python3 scripts/check_design_consistency.py <対象v2>` を実行し、終了コード1。節参照の検査が `0.5`（`T2:66`）、`5.1`（`T2:34`）、`5.2`（`T2:95`）、`5.3`（`T2:40`）、`6.1`（`T2:38`）をmissingとして報告した。対象行の `0.5` は間隔の値で、5.xは実機結果、6.1はnative-toolkit側の参照である。したがって、この出力だけを新たな動作上の欠陥として数えてはいない。検査器が文書の見出しを集めて節参照を照合することは `scripts/check_design_consistency.py:175–181,250–254` による。

新規指摘は **A1 1件、A2 0件、B 2件**。C2-1のDetectValues単独要求は移行差分の確認として残す必要がある。アプリ・Unity・xcodebuild・tart・sshは実行せず、指定されたこのレビュー結果ファイルだけを新規作成した。
