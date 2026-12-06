# macOS Dialog C ABI 設計レビュー v2（Codex・差分）

- 日付: 2026-12-02
- 対象: `artifact/macos/dialog/designs/2026-12-02-macos-dialog-cabi-design-v2.md`
- 範囲: 第1回の C-1〜C-3・R-1〜R-21 の対応判定と、v1 → v2 の変更・追加だけ。実装済みかどうかのレビューではない。
- 判定: **直った 17件、一部 3件、直っていない 4件**。差分内の新規指摘は **0件（A1 / A2 / B とも0）**。

「直った」は設計上の問題が解消されたという意味。新しいテストや項目の表 v4 が実装・実行済みという意味ではない。既知の差分として扱う決定も、その情報が ABI から復元できない場合は修正として認めた。担当を分けた読み取り専用のサブエージェント1本でも、D-1・D-3・D-10・D-11 の差分を照合した。

根拠の略号は次のファイルを指す。以下の `略号:行` はこの表のファイルの行番号。`@revision` は `git show` で実際に読んだ版であり、作業ツリーの行番号とは区別する。

| 略号 | ファイル |
|---|---|
| D | `artifact/macos/dialog/designs/2026-12-02-macos-dialog-cabi-design-v2.md` |
| H | `Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS/mac-native-toolkit-capi-2.0.0.xcframework/macos-arm64_x86_64/MacLibraryCApi.framework/Versions/A/Headers/NativeToolkitC/Dialog.h` |
| CS | `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Dialog/MacDialogManager.cs` |
| CS1 | `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Dialog/MacDialogManager.cs@f74c626^` |
| Types | `Packages/com.jonghyunkim.nativetoolkit/Runtime/Dialog/DialogTypes.cs` |
| IconCS | `Packages/com.jonghyunkim.nativetoolkit/Runtime/Common/IconConfiguration.cs` |
| Map | `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibraryCApi/MacLibraryCApi/Dialog/DialogMapping.swift@b9eabeb2` |
| Recv | `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibraryCApi/MacLibraryCApi/Dialog/DialogReceiver.swift@b9eabeb2` |
| Registry | `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibraryCApi/MacLibraryCApi/Common/Registry.swift@b9eabeb2` |
| Handles | `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibraryCApi/MacLibraryCApi/Dialog/DialogHandles.swift@b9eabeb2` |
| Alert | `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibrary/MacLibrary/Dialog/Presentation/AlertPresenter.swift` |
| Item | `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibrary/MacLibrary/Dialog/Presentation/DialogPresentationItem.swift` |
| Resp | `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibrary/MacLibrary/Dialog/Presentation/DialogResponseMapper.swift` |
| Icon | `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibrary/MacLibrary/Dialog/Domain/IconConfiguration.swift` |
| ML1 | `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibrary/MacLibrary/Dialog/MacDialogManager.swift@8f06a8a1` |
| Icon1 | `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibrary/MacLibrary/Dialog/IconConfiguration.swift@8f06a8a1` |
| Harness | `Assets/NativeToolkitMacHarness/Runtime/MacHarnessSteps.Dialog.cs` |
| Table | `artifact/macos/dialog/designs/2026-12-02-macos-dialog-vm-test-plan-v3.md` |
| Plan | `artifact/topics/macos-c-abi-2/designs/2026-12-01-macos-c-abi-2c-plan-design-v2.md` |

MacLibrary の現行 `Dialog/**` は `git diff b9eabeb2 -- mac/MacLibrary/MacLibrary/Dialog` が空であることを確認した。C ABI の Swift は固定版を読んだ。native-toolkit 作業ツリーで進めている負の weight の修正を、同梱物に入っている修正としては扱っていない。未追跡の `MacDialogCApi.cs` は判定に使っていない。

## 第1回の指摘ごとの判定

| ID | 判定 | v2 の対応と残件・根拠 file:line |
|---|---|---|
| C-1 | 直った | D:48・70・115 がヘルプ時の抑止状態を常に false とする既知の差分を明記。1.x は押下時の状態を読んでいた（ML1:823–830）が、C ABI のヘルプには状態引数がない（H:227–229、Recv:96–103）。状態の復元はできないため、この扱いは整合する。 |
| C-2 | 直った | D:42 が呼び出し番号から元の Manager と Kind を保持し、破棄後も元のイベントへ配送する。D:92 に再生成時の誤配送の検査も追加。1.x のクロージャーが元のイベントを参照する形（CS1:436–459）を保ち、ネイティブが保持して返す user_data（Registry:90–117・190–199）とも整合する。 |
| C-3 | 直った | D:45 が未定義 enum を C# で拒否し、固定版の負 weight の異常終了も明記。公開の nullable enum（IconCS:33–44・58）を変換前に検証すれば、Map:157–161 の負数添字に到達しない。D:92 は追加した検証を EditMode の対象にする。F-2 単独の一般化は残るが、D-4 の固定版に対する例外説明と防止策は明確。 |
| R-1 | 直った | D:47 が既定ボタンが先頭以外の場合の先頭の null を空文字にする。Alert:76–82 は空文字を実際に設定するので、自動の Return を残す元の原因を除く。D:69・94 に `[Cancel, OK(既定)]` の MD-4d も追加。C# の既定ボタンの Return 設定（Types:30–41）とも整合する。 |
| R-2 | 直った | D:45 が style・type・mode・weight・scale の定義範囲を C# で検証し、D:73・115 に1.x との差も記載。Map:157–161 の負 weight の危険は、native-toolkit の未コミット修正に依存せず回避できる。D:92 の追加検証に対応する。 |
| R-3 | 直った | D:77・94 が MD-23 でアラートを押さないと指定。options が null のとき失敗を返して終了する現行経路（CS:134–138・305–306）に合う。元の `Tap("OK")`（Harness:81）による helper 失敗（Harness:408–414）を避ける計画になった。 |
| R-4 | 直った | D:52 が完了・ヘルプのコールバック本体全体を catch し、非 NULL の結果を finally で解放する。H:38 の例外境界と H:139・263 の結果所有権に沿う。ネイティブからの結果引き渡し（Recv:113–125）にも矛盾しない。 |
| R-5 | 直った | D:44 が旗を byte、予約バイトを明示の byte フィールドに限定し、D:92 に予約欄の offset 検査を追加。H:145–151・177–188・194–204 の予約領域を既定値0で書き出せるため、Map:80・109・182 のゼロ検査に未初期化領域を渡す原因を除ける。 |
| R-6 | 直った | D:92 に6種の Kind → イベントの成功・失敗の表の検査、D:94–95 にイベント名を含む detail の全文比較を追加。実際の6イベント（CS:60–105）を区別できる。元の Harness:352–355・371–374 は4種のパネルを区別できなかった。 |
| R-7 | 一部 | D:44・51–52 の finally は構造上の対策になる。ただし D:10 は解放漏れの検証を見送ると明記し、D:92 の往復検査にも解放回数・残存数の確認はない。結果は retained handle（Handles:35–37）で、H:139・263 が受け手の free を要求する。漏れを検出する試しという元の B は残る。明示された残件として扱い、新規指摘には重複計上しない。 |
| R-8 | 直った | D:94 が表示中の強制 GC とパネル側 MD-30p を追加し、D:102 の Mono / IL2CPP に割り当てる。元の MD-30 は強制 GC のない呼び出し（Harness:59）で、記録にも環境差があった（Table:143）。完了まで保持される関数ポインター（Registry:90–115）に対し、D:43 の静的 delegate の寿命を検証する計画になった。 |
| R-9 | 一部 | 定数値のヘッダー照合は D:92、delegate の照合は D:10 の署名表による確認に追加された。一方、AlertStyle をそのまま0〜2へ写す決定と要求の style 欄の試しは依然明記されていない。Types:51–56 と H:68–71 は同じ0始まり、Map:94–100 は値を区別するため、定数自体の照合だけでは変換時の +1 を検出できない。元の B の残りであり、新規指摘にはしない。 |
| R-10 | 直った | D:31 が窓・Space の条件と待ち行列から出す時点の検査を明記し、D:67–68・94 に背景パネルの MD-9p と追加の既知差分を記載。C 受け口の `.foreground` 指定（Recv:27–29）と、表示開始時に解決して失敗なら表示しない実装（Item:32–34・46–57）に合う。 |
| R-11 | 直った | C-1 と同じ。D:48・70・115 に既知差分と移行時の通知先を追加。ML1:823–830 の状態は H:229 / Recv:96–103 の引数から復元できない。 |
| R-12 | 直った | D:45 が size=0 を既定値、colors 自体の null を空、null 要素を除去すると決定し、D:72・115 に色の既知差分も記載。0を nil にする Map:130–139、Palette の色数検証（Icon:167–175）と整合する。1.x の色配列全体の失敗時の空配列化は Icon1:111–112、size=0 の適用経路は Icon1:269–274 で確認。 |
| R-13 | 直った | D:51 が組み立て・呼び出し中の例外を同期の `Internal error` 1回にし、finally で解放する。D:42 はこの場合の表からの除去も指定。CS1:483–495 のパネル失敗形に合う。 |
| R-14 | 直った | D:71・115 が同フレームのアラート→パネルの順序変更を既知差分にした。1.x はアラートを dispatcher に送る（CS1:370–386）が、パネルは直接呼ぶ（CS1:481）。C ABI は先行 Dialog の後に表示する（H:231–237）。 |
| R-15 | 一部 | 呼び出し番号の表は D:42 に入り、Plan:91 と一致した。一方、D:10 の「MU-6 からの外れは無い」は配送については成立しない。Plan:90 は dispatcher を使わないと明記するが、D:52 は引き続き使う。1.x が dispatcher でイベントを出した根拠（CS1:455–459）はあるものの、計画からの変更を記録するという元の指摘は未対応。動作欠陥として新規には計上しない。 |
| R-16 | 直った | D:95 が実装前に表 v4 の全 detail を確定し、D:94 がそれをハーネスの期待へ写すと明記。元の Table:110–143 の省略形だけでは全文比較できなかった問題を、作成順も含めて解消する計画になった。イベント引数の基準は CS:60–105 と D:53–54。 |
| R-17 | 直った | D:113–115 が既知差分の移行ガイド・CHANGELOG への行き先を追加した。例えばヘルプの情報不足（H:229）、呼び出しの時点（CS1:370–386・481）による差分も対象に含む。 |
| R-18 | 直っていない | 引用行の大半はそのまま。例: D:30 の Map:247–272 は結果変換の実位置 Map:228–249 と合わず、D:34 の H:235–236 は先行 Dialog の後という規定の H:231 を指していない。記述整合の残件であり、新規の動作欠陥とはしない。 |
| R-19 | 直っていない | D:45 は null buttons をログより前で見るとだけ記載し、空の題と null buttons の優先順位・null ボタン要素の扱いを引き続き決めていない。現在の CS:275–303、1.x の CS1:329–358 の順序と、要素を直接参照する箇所を確認した。元の記述上の残件として扱う。 |
| R-20 | 直っていない | D:90 は XML ドキュメントの UTI 修正だけ。CS:18–24 の「移行まで使用不可」という remarks と、それを参照する各 Show の説明（例 CS:272・318）を書き直す対象の追加はない。元のドキュメント残件。 |
| R-21 | 直っていない | D:31 の UNKNOWN は引き続き「知らない答え」のみ。Recv:84–86 の内部失敗による UNKNOWN と、Resp:47–49 の `.cancel` 応答による CANCELED_BY_SYSTEM の補足は追加されていない。`stopModal` 自体は v1 から記載済みであり、今回の修正とは数えない。D:54 の変換方針は変える必要がなく、元の説明の残件として扱う。 |

## 新規指摘（C2-1〜）

該当なし。変更・追加箇所について、一次ソースで確定できる新たな A1 / A2 / B は確認できなかった。仮説の指摘は記載していない。上表の未解消部分を新しい ID へ付け替えてはいない。

## 確認の範囲と限界

静的な差分照合のみ。実行した `PYTHONDONTWRITEBYTECODE=1 python3 scripts/check_design_consistency.py <対象>` は終了値1で、`cited sections exist` と `cited decision IDs are defined` が FAIL。前者は外部章の `1.3` と版番号の `2.0.0`、後者は `MD-*` の列挙・範囲を含む箇所から未定義の `D-*` を報告している。この出力を動作欠陥の根拠に置き換えてはいないが、機械照合が通ったとは判定しない。設計書や検査スクリプトは変更していない。

指定されたこの出力ファイルだけを作成した。Unity・xcodebuild・tart・ssh・アプリは実行せず、コミットも行っていない。
