# macOS Notification VM テスト計画 v2 差分レビュー

- 対象: `artifact/macos/notification/designs/2026-12-02-macos-notification-vm-test-plan-v2.md`。
- 範囲: v1 の C-1〜C-14・R-1〜R-29 の修正判定、および v1 → v2 の変更・追加箇所のみ。静的照合を行い、独立したサブエージェントの照合結果も確認した。
- 「一部」は問題の一部が残るもの。別工程への明示的な延期は、修正済みとは数えない。修正案の例をすべて採用したかではなく、元の欠陥を解消したかで判定する。
- 新規指摘は A1 0 件、A2 0 件、B 4 件。前回から残る問題は判定表に記し、変更による具体的な欠陥だけを C2-* として挙げる。

## 根拠の表記

行番号は実際に読んだ内容の行。`N1/`・`U1/` は作業ツリーではなく、指定コミットの `git show` 出力の行番号である。

| 略号 | ファイルまたは基点 |
|---|---|
| `v2` | `artifact/macos/notification/designs/2026-12-02-macos-notification-vm-test-plan-v2.md` |
| `CS/` | `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Notification/` |
| `N1/` | `/Users/jonghyunkim/Desktop/native-toolkit` の commit `8f06a8a1` の `mac/MacLibrary/MacLibrary/Notification/` |
| `U1/` | 同コミットの `mac/UnityMacPlugin/UnityMacPlugin/Notification/` |
| `N2/` | `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibraryCApi/MacLibraryCApi/Notification/` |
| `H2` | `/Users/jonghyunkim/Desktop/native-toolkit/dist/1.15.0/mac/include/NativeToolkitC/Notification.h` |
| `D2` | `/Users/jonghyunkim/Desktop/native-toolkit/artifact/topics/macos-c-abi/designs/2026-11-29-macos-c-abi-c-abi-design-part2.md` |
| `DUC` | `N1/Application/UseCase/NotificationDispatchUseCases.swift` |
| `SUC` | `N1/Application/UseCase/NotificationScheduleUseCases.swift` |
| `CUC` | `N1/Application/UseCase/NotificationCategoryUseCases.swift` |
| `Repo` | `N1/Data/Repository/NotificationRepositoryImpl.swift` |
| `JP` | `U1/UnityMacNotificationJsonParser.swift` |
| `Br` | `U1/UnityMacNotificationManagerBridge.m` |
| `DE` | `N1/Domain/Error/NotificationDomainError.swift` |
| `BE` | `N1/Domain/Error/BridgeError.swift` |
| `JB` | `CS/MacNotificationJsonBuilder.cs` |
| `Manager` | `CS/MacNotificationManager.cs` |
| `Drv` | `Tools~/MacUiTests/NtkMacUiTests/DriverUITests.swift` |
| `SUI` | `Tools~/MacUiTests/NtkMacUiTests/SystemUI.swift` |
| `NCC` | `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibraryCApiUITests/Support/CApiNotificationCenter.swift` |
| `S1` | `artifact/topics/macos-c-abi-2/results/2026-12-01-macos-c-abi-stage1-spike-result-v1.md` |
| `Dialog` | `artifact/macos/dialog/designs/2026-12-02-macos-dialog-vm-test-plan-v3.md` |

## 前回指摘の判定

### C-1〜C-14

| 指摘 | 判定 | 修正の確認・残件 | 根拠 file:line |
|---|---|---|---|
| C-1 | 直った | MN-13 を 2.0.0 専用にし、1.x の正常な失敗完了という誤予想を除去した。1.x の検査は 1 秒未満だけで、繰り返し 30 秒を system に渡す。 | `v2:48,100,105`; `SUC:35–45`; `Repo:194–203`; `D2:850`; `N2/NotificationMapping.swift:65–74` |
| C-2 | 直った | 空タイトルを MN-19 として分離し、1.x を 1301、ほかの長さ・文字種違反を MN-19b の 1101 とした。 | `v2:58–59`; `JP:44–49`; `BE:38–41`; `DUC:21–32`; `H2:267–274` |
| C-3 | 一部 | MN-16・17 の予約と更新に 60 秒を明記した。ただし MN-18 開始前の全取消で mn16 を消すため、取消の検証は空振りする（C2-2）。 | `v2:18,53–57`; `Manager:300–305,325–337`; `Br:85–90`; `JP:88–91`; `Repo:93–95` |
| C-4 | 直った | null と空文字を MN-14・14b に分け、1102 と 1301 を区別した。null の根拠は C# の null 参照をブリッジが `{}` にする処理である。 | `v2:49–50`; `Br:107–110`; `JP:82–91`; `SUC:35–38`; `BE:38–41`; `N2/NotificationMapping.swift:40–52` |
| C-5 | 一部 | 1.x が badge を検査せず -1 を渡すという予想は修正済み。意味の差の観測は VM から除き、将来の単体検証へ延期したため、表示成功だけでは差を確認できない点は残る。 | `v2:83`; `JB:33`; `JP:53–62`; `DUC:21–32`; `Repo:178–184`; `N2/NotificationContentBuilder.swift:152–159` |
| C-6 | 直った | MN-33・34 に生 JSON の使用を明記し、空 category の省略と userInfo を生成できない問題を回避した。 | `v2:65,72–73`; `JB:23–36,119–122`; `JP:52–62` |
| C-7 | 一部 | D-1 に観測できない理由を書いたが、同期戻り値・ネイティブ完了回数の記録方法は写し方の設計へ延期した。現行 detail の call/event だけでは入口と完了を区別できない。 | `v2:18,24`; `Manager:282–305,448–460`; `H2:32–35`; `N2/NotificationReceiver.swift:155–162` |
| C-8 | 一部 | MN-50 に二つの配送口と C# への「ちょうど 1 回」を追加した。ただし手順は引き続き C# イベント待ちで、launch response の取得結果と `_is_launch` の個別記録は未指定。 | `v2:18,89–90`; `CS/MacNotificationActionResult.cs:14–27`; `H2:194–199,254–260,310–311`; `N2/NotificationReceiver.swift:572–599` |
| C-9 | 一部 | 空 identifier の Update は MN-17b に追加済み。空 content.id の Show/Schedule は MN-19・19b に含まれず、そのパーサー拒否と create 拒否の比較は残る。 | `v2:55,58–59`; `JP:44–46`; `BE:38–41`; `N2/NotificationContentBuilder.swift:77–85`; `N2/NotificationMapping.swift:150–156` |
| C-10 | 一部 | MN-17c に両方向の入力を追加したが、identifier=`a/b` のエラーを「入口」と誤記した（C2-1）。content.id を上書きする側の期待は合っている。 | `v2:56`; `DUC:21–25,78–90`; `N2/NotificationReceiver.swift:305–311`; `N2/NotificationMapping.swift:150–156`; `H2:267–270` |
| C-11 | 直った | MN-33 に 65 文字の content category を追加し、RemoveCategory とは別の setter 拒否を対象にした。 | `v2:72`; `JP:52–62`; `DUC:21–32`; `Repo:182`; `N2/NotificationContentBuilder.swift:126–135`; `N2/NotificationMapping.swift:142–147` |
| C-12 | 直った | MN-34 に予約キーを追加し、1.x の通過と 2.0.0 ビルダーの INVALID_PARAMETER を比較対象にした。 | `v2:73`; `JP:54–62`; `Repo:184`; `N2/NotificationContentBuilder.swift:49–51,141–148` |
| C-13 | 直った | MN-15b に月 13 を追加し、フィールド未指定とは別の範囲検査を対象にした。1.x の予想には見込みであることを残している。 | `v2:52`; `JB:66–71`; `JP:98–107`; `SUC:44–45`; `Repo:202–203`; `N2/NotificationMapping.swift:87–116` |
| C-14 | 一部 | D-2 に対象の全状態・全操作を書き、拒否後の schedule/update を MN-4b に追加した。ただし未決定の 3 操作は項目化されず、元予約の保持も準備不足（C2-3）。 | `v2:25,31–37`; `DUC:78–90`; `SUC:62–73`; `N2/NotificationReceiver.swift:195–214,288–323`; `N2/NotificationMapping.swift:161–175` |

### R-1〜R-29

| 指摘 | 判定 | 修正の確認・残件 | 根拠 file:line |
|---|---|---|---|
| R-1 | 直った | 繰り返し 30 秒の schedule を 1.x から除外し、show/update も 2.0.0 専用とした。 | `v2:48,100,105`; `SUC:35–45`; `DUC:35–39,78–90`; `Repo:194–203`; `D2:850` |
| R-2 | 直った | 空タイトルを 1301 として独立した。 | `v2:58–59`; `JP:47–49`; `BE:38–41`; `DUC:21–32` |
| R-3 | 直った | badge -1 に対するライブラリ検査という誤予想を削除し、system に渡す見込みと、見た目を記録しない方針を明記した。 | `v2:83`; `JB:33`; `JP:53`; `DUC:21–32`; `Repo:183`; `H2:282–284` |
| R-4 | 一部 | MN-16・17 に将来 trigger を明記した。ただし関連する MN-18 は共通 cleanup で対象を失う（C2-2）。 | `v2:18,53–57`; `Manager:300–305`; `Br:87`; `JP:88–91`; `Repo:93–95`; `H2:222–225` |
| R-5 | 直った | 拒否の 1.x を success=0/code=1002 とし、2.0.0 との差を既知とした。 | `v2:33`; `Repo:35–45`; `DE:43–46`; `Manager:404–408`; `H2:187–189` |
| R-6 | 直った | RemoveCategory の空と 65 文字について 1.x の値と差を明記した。 | `v2:71`; `CUC:49–62`; `DE:50`; `H2:248–251` |
| R-7 | 直った | 拒否後の show の予想を add 成功へ修正した。根拠の実測は 26.6.2 であり、15 の成功を測定済みとは扱わない。 | `v2:36`; `DUC:50–66`; `Repo:64–85`; `D2:848` |
| R-8 | 直った | null と空文字を二つの入力・二つの結果に分離した。 | `v2:49–50`; `Br:107–110`; `JP:84–91`; `SUC:35–38`; `BE:40` |
| R-9 | 一部 | 全項目前の cleanup は追加済みだが、一覧が空になったことを待つ手順はない。さらに MN-18 等の seed を消す（C2-2）。削除完了も system の一覧への反映保証ではない。 | `v2:18,57,61`; `Repo:88–105`; `H2:230–244` |
| R-10 | 直った | 前面用 banner-click-live と通知許可の不在を調べる permission-absent を追加作業に含め、対象行で使った。現行 cold 用処理との区別も明記した。 | `v2:34–35,43,73,104`; `Drv:84–104,172–183,230–240`; `SUI:780–791,825–841`; `NCC:424–431` |
| R-11 | 一部 | 空・不正 identifier の入力は MN-17b/c に追加済み。不正文字種の拒否時点だけ誤っている（C2-1）。 | `v2:55–56`; `DUC:78–90`; `N2/NotificationReceiver.swift:305–311`; `N2/NotificationMapping.swift:150–156`; `H2:267–270` |
| R-12 | 一部 | show/update の 0.5 秒と calendar 月 13、2.0.0 専用の繰り返し 30 秒を追加した。元指摘の update 0 秒の 2.0.0 専用ケースと calendar の別回・末尾への配置は未記載。 | `v2:46–48,52,100,105`; `DUC:35–39,78–90`; `Repo:194–203`; `D2:850`; `N2/NotificationMapping.swift:65–80,98–116` |
| R-13 | 一部 | 世代をまたぐ集合置換を MN-35 に追加した。ただし ACT1 の登録内容と、世代 2 で登録しない対照がなく、消失原因を判定できない（C2-4）。 | `v2:74`; `CUC:13,38–41`; `Repo:136–139,207–229`; `CS/MacNotificationPayloads.cs:17–20`; `H2:245–251` |
| R-14 | 直った | 文字入力でない action の placeholder を MN-36 に追加し、1.x の無視と C ABI の拒否を明記した。C# が捨てるかは別設計と明示している。 | `v2:75`; `JB:102–111`; `Repo:207–223`; `N2/NotificationMapping.swift:129–136`; `H2:161–163` |
| R-15 | 一部 | 空文字 trigger と生 JSON の category/userInfo は追加した。未知 type、seconds 欠落、値の型違いなどのパーサー契約は未追加で、9 章で写し方の設計へ延期した。 | `v2:49–50,65,72–73,116`; `JP:44–63,88–109,136–150`; `JB:154–155` |
| R-16 | 直った | 一覧のキー集合と日時の形を 1 回全文記録する方針を追加した。 | `v2:18,44`; `JP:157–192`; `Repo:246–260`; `H2:288–298` |
| R-17 | 一部 | 拒否後 schedule/update と再要求は MN-4b・2b に追加した。未決の show/schedule と HasPermission は未追加。HasPermission がある MN-3 は許可後だけである。 | `v2:31–37`; `U1/UnityMacNotificationManager.swift:299–307`; `D2:848`; `N2/NotificationMapping.swift:161–175`; `H2:218–229` |
| R-18 | 直った | 求めを出してから回答前に状態を読む MN-1b を追加し、固定の期待値でなく比較記録とした。 | `v2:32`; `S1:36–38`; `Repo:50–58` |
| R-19 | 一部 | C# イベント「ちょうど 1 回」は追加済み。Instance 作成までの時間の記録と、前面にしない action からの起動は未追加。手順は本文クリックのままである。 | `v2:18,89–90`; `Manager:200–243`; `N1/MacNotificationManager.swift:91–94,348–369`; `H2:194–199,254–260`; `S1:31` |
| R-20 | 一部 | 二つの取消 API を MN-21 に追加した。ただし非空の予約を各操作の前に用意する手順がなく、cleanup 後の空一覧だけでは no-op を検出できない（C2-2）。 | `v2:18,61`; `Manager:309–322`; `U1/UnityMacNotificationManager.swift:188–198`; `Repo:93–95` |
| R-21 | 一部 | MD-9b の実行先は 9 章に記録したが、この表の実行手順には加えていない。元指摘に含まれる Dialog R-17 の残りの採否も記載していない。 | `v2:92–105,117`; `Dialog:48,113` |
| R-22 | 一部 | helper の引数と項目前の cleanup は追加した。MN-30/31/34 の固定題・subtitle・本文、返信 placeholder、category 登録後の待機は未指定。1.x は system の登録を読み直す前に成功を返す。 | `v2:18,69–73,104`; `SUI:794–815,874–889`; `CUC:38–41`; `Repo:136–139`; `NCC:392–420` |
| R-23 | 直っていない | MN-15 と、追加した月 13 の MN-15b を別回または末尾に置く指示はない。これは元指摘の実行配置の未対応であり、月 13 でクラッシュするという新たな予測はしない。 | `v2:51–52,104–106`; `SUC:44–45`; `Repo:202–203` |
| R-24 | 直った | 空 category と userInfo を生 JSON で渡すことを明記した。入力キーも行内で指定している。 | `v2:65,72–73`; `JB:23–36,119–122`; `JP:52–62` |
| R-25 | 一部 | 基本情報の「見込み」は削除した。ただし記載行範囲は delegate の 149〜178 のままで、後勝ちの per-call 欄は 182〜196。MN-20 の「後勝ちなら」も残る。 | `v2:13,60,118`; `Manager:149–196,285,453–454` |
| R-26 | 直っていない | MN-15 の 1.x 列は引き続き C ABI の calendar_fields 0 という説明。1.x が作るのは値未指定の DateComponents である。 | `v2:51,118`; `JB:58–74`; `JP:98–107` |
| R-27 | 直っていない | MN-18 の NONE の観測口を決めていない。既存 C# の取消・削除は void で callback がなく、2.0.0 の完了値はそのまま観測できない。 | `v2:57,61,118`; `Manager:325–338,359–372`; `H2:230–244` |
| R-28 | 直っていない | detail の from に text は加えたが、操作イベントの数、MN-20 の event 2 回、MN-31 の通常 action 0 回という期待は未記載。 | `v2:18,60,70,118`; `Manager:453–460,579–658,660–695`; `N1/MacNotificationManager.swift:360–369` |
| R-29 | 一部 | 繰り返し 30 秒の 1.x 除外は明記したが、許可前・拒否・許可後・コールド起動を分ける実際の steps/then の並びと calendar の配置は未記載。 | `v2:9,31–37,89,100,105,118` |

## v2 の変更・追加箇所に対する新規指摘

すべて B（検証手段・期待値の修正）。以下は重要な順に記載する。

| ID | 区分 A1/A2/B | 該当の ID | 内容 | 根拠 file:line | 直し方の案 |
|---|---|---|---|---|---|
| C2-1 | B | MN-17c、D-1 | **不正 identifier=`a/b` は入口拒否ではなく、受理後の完了エラー。** 新しい行は入口 INVALID_PARAMETER を期待するが、入口で調べるのは非空であることだけで、content.id を identifier に置換して処理を受理する。ヘッダーも文字種違反を show/update/schedule の完了 INVALID_PARAMETER としている。D-1 のとおり現在の detail では両者を見分けられず、誤った時点の拒否でも同じ失敗記録になる。 | `v2:18,24,56`; `N2/NotificationMapping.swift:150–156`; `N2/NotificationReceiver.swift:155–162,305–311`; `H2:32–35,267–270` | 第1ケースを「許可済み、有効 content/trigger、同期 NONE、ネイティブ完了 INVALID_PARAMETER 1 回、追加なし」に直す。D-1 の観測方法を決めるまでは、入口拒否の検証済みと判定しない。第2ケースの content.id 無視は維持する。 |
| C2-2 | B | 結果の書き方、MN-18、MN-21 | **共通 cleanup が検証対象を先に消し、取消 API が no-op でも合格する。** 各項目前に CancelAllScheduled を呼ぶ変更により、MN-18 の mn16 は開始時点で既に消えている。MN-21 に追加した CancelNotification/CancelAllNotifications も、操作ごとに予約を用意せず空一覧を調べるだけになる。さらに cleanup 自体も system の一覧が空になるまで確認していない。 | `v2:18,53,57,61`; `Manager:309–337`; `Repo:88–105`; `U1/UnityMacNotificationManager.swift:188–198`; `H2:230–235` | cleanup 後に空を確認し、各取消の直前に専用の将来予約を作って存在を確認する。MN-18 は mn16 をその項目内で作る。MN-21 は各操作の前に作り直し、単体取消では対象だけが消え、全取消では全件が消えることを見る。配信済み削除も対象の存在を先に確認する。 |
| C2-3 | B | MN-4b、C-14 の予約保持 | **拒否状態で元予約を用意する手順がなく、update 失敗時の保持を検証できない。** 項目前の全取消に加え、同じ行の拒否後 schedule は 2.0.0 では PERMISSION_DENIED となって何も追加しない。したがって、その schedule を準備に使っても保持対象は作れない。予約の題や存在を先に確認する指定もない。 | `v2:18,25,37`; `H2:222–229`; `N2/NotificationReceiver.swift:195–214,315–323` | 拒否後 schedule の失敗確認と、既存予約の update 保持確認を別手順にする。後者は予約を作成して一覧で確認した後に拒否状態へ移す準備方法を決め、準備した予約を cleanup の対象外にする。拒否移行後にも対象が存在することを確認し、更新失敗後の id・題・件数を比較する。状態変更・予約準備の方法を用意できなければ保持確認を未実施として明示する。 |
| C2-4 | B | MN-35 | **観測対象 ACT1 を登録する fixture がない。** 世代 1 の記載は category id だけで、ACT1 の action id/title がなく、既存 MN-30 の ACT とも異なる。payload の actions は既定で空、ビルダーはその場合 actions を出さないため、記載された category id だけでは確認するボタンが作られない。また世代 2 で新規登録しない対照がなく、ACT1 不在という結果だけで今回の登録による置換と判定できない。 | `v2:69,74`; `CS/MacNotificationPayloads.cs:17–20,30–34`; `JB:80–89,94–111`; `CUC:13,38–41`; `Repo:136–139,207–229`; `H2:245–251` | 世代 1 の mncat1 に action id と表示題 ACT1 を明記し、登録後の通知で ACT1 があることを先に確認する。同じ準備から「世代 2 は登録せず表示」と「世代 2 が mncat2 を登録して表示」を比較する。両方で同じバナー全文 fixture と、存在・不在のそれぞれの期待を定義する。 |

## 確認結果と限界

危険な繰り返し trigger の 1.x 除外、空タイトルの 1301、show/update の 0.5 秒、生 JSON の指定などは修正された（判定表 C-1・C-2・C-6、R-12 の根拠）。一方、予約を保持・取消する検証は対象を先に作る手順が必要であり、現状の空一覧だけで移行成功と判断できない（C2-2・C2-3）。

`PYTHONDONTWRITEBYTECODE=1 python3 scripts/check_design_consistency.py <v2>` を実行し、終了値 1。節参照検査が `missing=[('6.3', 51)]` を報告した。該当は別文書の 6.3 を指す表の注記であり、内容上の新規欠陥には数えない（`v2:11,51`; `scripts/check_design_consistency.py:175–179,200–221,601–619`）。機械照合を通過したとは報告しない。

Unity・xcodebuild・tart・ssh・アプリの実行、コミットは行っていない。書き込みは本レビュー結果だけであり、v2 の変更外に新しい指摘を広げていない。
