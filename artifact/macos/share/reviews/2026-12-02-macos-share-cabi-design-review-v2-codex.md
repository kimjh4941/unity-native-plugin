# macOS Share C ABI 設計差分レビュー v2（Codex）

- 日付: 2026-12-02
- 対象: `artifact/macos/share/designs/2026-12-02-macos-share-cabi-design-v2.md`
- 範囲: 前回の C-1〜C-3・R-1〜R-15 の修正判定、および v1 → v2 の変更・追加箇所。ソースと `git show` の静的照合のみ。
- 区分: A1 = 具体的な動作・契約の破損があり、予定の検証では捕まらないもの。A2 = コンパイル・予定の検証で捕まるもの。B = 検証手段・互換性の判定基準の欠陥。

根拠の略記（行番号は実際に読んだファイル、過去版は `git show` に `nl -ba` を付けたもの）:

- `設計` = 上記 v2。
- `H` = `Packages/com.jonghyunkim.nativetoolkit/Plugins/macOS/mac-native-toolkit-capi-2.0.0.xcframework/macos-arm64_x86_64/MacLibraryCApi.framework/Versions/A/Headers/NativeToolkitC/Share.h`。
- `CS/` = `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Share/`。
- `旧CS` = `git show f74c626^:Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Share/MacShareManager.cs`。
- `CA/` = `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibraryCApi/MacLibraryCApi/`。
- `S/` = `/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibrary/MacLibrary/Share/`。
- `旧S/` = native-toolkit コミット `8f06a8a1` の `mac/MacLibrary/MacLibrary/Share/`。
- `旧Parser` = 同コミットの `mac/UnityMacPlugin/UnityMacPlugin/Share/UnityMacShareJsonParser.swift`。

## 前回指摘の判定

「一部」は、修正された部分と残った部分を分けて記す。旧指摘の記述整合だけの残件を、新しい A1 として数えない。

| ID | 判定 | 確認結果・根拠 file:line |
|---|---|---|
| C-1 | 一部 | **情報を残す決定とテストは正しい。** D-1 は操作・名前を残し、表の試験もその保持を確認する。一方、変更一覧には全消去が残る。`設計:39,81–83`。生の失敗完了には操作・名前が含まれないため保持は必要（`H:126`、`CA/Share/ShareReceiver.swift:56–59`、公開 Operation は `CS/MacShareResult.cs:14`）。全消去を実装すれば新しい保持試験で捕まるので、元の A1 の検出漏れは解消する。 |
| C-2 | 直った | **全文保持ではなく、警告付き切断を既知の契約差として選んだ。** 値・件名・一覧・名前を D-5 に列挙し、対応表にも切断を記載（`設計:43,71`）。これは実際の C 文字列読取りと一致する（`H:39–40`、`CA/Common/CApiString.swift:62–67`）。旧経路が全文を渡した根拠は `CS/MacShareJsonBuilder.cs:156–159` と `旧Parser:29–43`。 |
| C-3 | 一部 | `Failed to share:` の前置きを戻し、OS の理由を固定文に置き換えることも D-8 に明記した（`設計:46`）。旧全文は `旧S/Domain/Error/ShareError.swift:71–74`、C ABI が詳細を渡さない根拠は `CA/Share/ShareReceiver.swift:56–59`。ただし 3 章・段 4 への差分一覧にはこの変更が入っていない（`設計:54–73,96`）。 |
| R-1 | 一部 | C-1 と同じ。保持の決定・試験は追加されたが、変更一覧の全消去が残る（`設計:39,81–83`）。操作別の変換をしていた旧受信口は `旧CS:205–220`、名前入りの旧文は `旧S/Domain/Error/ShareError.swift:67–68`。 |
| R-2 | 一部 | 呼んだ Manager を表から外し、現在の `_instance` のイベントを使う選択は正しい（`設計:39`、`旧CS:224–237`）。ただし「完了を出す時点」がネイティブ完了時か次の Update かを区別せず、新しい試験にもその境界がない（`設計:39,45,83`）。C2-2 参照。 |
| R-3 | 直った | delegate を静的な欄に保持することを明記（`設計:45`）。旧実装の永続保持と一致（`旧CS:69–71`）。 |
| R-4 | 直った | 5 宣言と要求 ID のない delegate の署名を明記し、delegate の型も照合対象に追加（`設計:47,82`）。戻り値・引数は `H:126,132,137,139–143` と一致する。 |
| R-5 | 一部 | 配布を Editor の PlayMode に分け、V-1 にも追加した（`設計:82–83,91`）。次の Update への配布は現在も `CS/MacShareManager.cs:150–163` の経路。ただし D-12 には配布まで EditMode で確かめる指示が残る（`設計:50`）。 |
| R-6 | 一部 | 自前 modal の差は追加した（`設計:70`、`S/MacShareManager.swift:30–32`、`S/Presentation/ShareAnchorResolver.swift:18–26`）。しかし最小化・別 Space の新しい行を「同じ見込み」にしたのは誤り（`設計:69`、C2-1）。名指しにも前面・窓の確認が入る差は、背景以外の場面について未記載（`設計:65,69–70`、`CA/Share/ShareReceiver.swift:26–28`、`S/Data/Repository/ShareRepositoryImpl.swift:74–85`、`旧S/Presentation/SharePickerPresenter.swift:95–116`）。 |
| R-7 | 一部 | ACTIVITY_FAILED の前置きは修正した（`設計:46`、`旧S/Domain/Error/ShareError.swift:71–72`）。UNKNOWN の旧前置きと OS 理由の喪失は既知の差分一覧に入っていない（`設計:46,54–73,96`、`旧S/Domain/Error/ShareError.swift:73–74`、`CA/Share/ShareMapping.swift:128,133–135`）。 |
| R-8 | 直った | D-5 に全対象文字列の警告を追加し、3 章で切断を既知の差分とした（`設計:43,71`）。C-2 と同じ一次ソースに合う。6 章への転記は残る（`設計:96`）。 |
| R-9 | 直った | 変更一覧で、無いサービスの全文だけを「無し」と認め、それ以外は停止するよう明記（`設計:84`）。照合する全文は旧文とも一致（`旧S/Domain/Error/ShareError.swift:67–68`）。 |
| R-10 | 一部 | D-5 の誤った引用行は外した（`設計:43`、種別は `H:80–83`）。F-2/F-4/F-5 の引用ずれは残る（`設計:27,29–30`、実際の入口・結果の宣言は `H:123–143`）。0 章で未修正として明記済み（`設計:9`）。 |
| R-11 | 直っていない | F-2 は変更なし。NULL 要求、サイズ範囲、配列要素サイズの不一致、未知領域の非ゼロ、負の数の検査は未記載（`設計:27`、`CA/Common/StructReader.swift:33–41,57–86,89–119`、`CA/Common/CApiString.swift:37–42`）。0 章で保留（`設計:9`）。 |
| R-12 | 直っていない | F-3 は変更なし（`設計:28`）。項目 0 は入口の拒否（`CA/Share/ShareMapping.swift:49–54`）。NO_SHARE_TARGET は未知名だけでなく canPerform が false の場合も含む（`S/Presentation/SharePickerPresenter.swift:143–152`）。0 章で保留（`設計:9`）。 |
| R-13 | 直っていない | IsAvailable が false の Player にも Editor と同じ文を返す決定のまま、理由の追加・文言の分離はない（`設計:44`）。保持する現在の文は `CS/MacShareManager.cs:116,147`。0 章で保留（`設計:9`）。 |
| R-14 | 直っていない | コメント更新は変更一覧に入っていない（`設計:79–85`）。現存する古い説明は `CS/MacShareManager.cs:15–19,58–61` と `CS/MacSharePayloads.cs:45–48`。0 章で保留（`設計:9`）。 |
| R-15 | 直った | 報告が来ないサービスでは表が受け手を保持し続けることを追加（`設計:72`）。ネイティブの契約外ケースと整合（`H:123–125`、`S/MacShareManager.swift:34–44`）。破棄時の受け手解除は D-1 にある（`設計:39`）。 |

## v2 の変更・追加箇所の指摘

### C2-1

- **区分: B（互換性判定）**
- **内容:** 新設した「最小化・別 Space・窓なし」の行は、別の条件をまとめて「同じ見込み」と判定している。例えば、有効な本文を渡し、進行中の共有がなく、最小化した主窓の contentView が残る場合、1.x は `No key window` を返す分岐を通らず、`picker.show` の呼出しへ進む。この状態を「窓がない」場合と同じ旧失敗として扱えない。新しい行自身が 2.0.0 側を NOT_FOREGROUND の失敗としているため、全文だけが同じという説明でも互換性の判定にならない。名指しも、旧経路には窓の確認がなく、新経路には確認がある。なお、旧ピッカーが最小化した窓で実際に表示されることまでは静的コードから断定しない。
- **根拠 file:line:** `設計:69`（追加した行・VM 対象外）、`旧S/Data/Repository/ShareRepositoryImpl.swift:29–33`（項目変換後に表示役へ）、`旧S/Presentation/SharePickerPresenter.swift:75–91,139–142`（進行中と contentView だけを確認して show）、同 `:95–116`（旧名指し）、`CA/Share/ShareReceiver.swift:26–28`（両操作に foreground）、`S/Presentation/ShareAnchorResolver.swift:18–26`（前面解決の失敗を返す）、`S/Data/Repository/ShareRepositoryImpl.swift:74–85`（新名指しの前面確認）、`H:128–137`（前面の契約）。
- **直し方の案:** 「key/main の contentView がない」と「窓はあるが最小化・別 Space」を分ける。後者は旧経路の表示処理と新経路の前面拒否の差として記載し、名指しについても窓の確認が加わることを残す。実表示を未確認のまま「同じ」とせず、VM で扱わない理由とともに段 4 への差分に送る。

### C2-2

- **区分: B（イベント配布のテスト境界）**
- **内容:** R-2 の修正と新しい PlayMode 試験は、**ネイティブ完了前の破棄**と、**完了をキューへ積んだ後・Update 前の破棄**を区別しない。1.x はネイティブ完了を受けた FireShareResult 内でイベントと個別受け手を写し、その写しをキューへ入れる。従って、完了を積んだ後に旧 Manager を破棄し、新 Manager を作っても、その結果は旧イベントの写しと個別受け手に出る。v2 の「完了を出す時点の `_instance`」と「破棄の後は受け手なしで `_instance` に」だけでは、この順序でも新 Manager に送り直す実装を区別する試験にならない。
- **根拠 file:line:** `旧CS:205–220,224–237`（受信直後にイベント・個別受け手を写して Enqueue）、`旧CS:96–104`（破棄では静的な受け手を消す）、`旧CS:248–253`（渡された写しを呼ぶ）。現在も同じ写し方は `CS/MacShareManager.cs:150–163,174–179`。修正後の境界と試験は `設計:39,45,83`。
- **直し方の案:** D-1 を「ネイティブ完了／Complete 時に `_instance?.ShareCompleted` と個別受け手を写し、その写しを次の Update で呼ぶ」と確定する。PlayMode に (1) 破棄→再生成→Complete は新イベント1回・個別0回、(2) Complete→破棄→再生成→Update は旧イベントの写し1回・元の個別1回・新イベント0回、の両方を置く。これで 1.x と同じ取得時点かを判定できる。

追加指摘の集計: **A1 0、A2 0、B 2**。C-1/R-1 の保持方針と保持試験の追加は正しいが、変更一覧の全消去指示は残っている（`設計:39,81–82`）。

## 機械照合

`python3 -B scripts/check_design_consistency.py artifact/macos/share/designs/2026-12-02-macos-share-cabi-design-v2.md` を実行。終了コード 1、FAIL は `cited sections exist: missing=[('2.0.0', 85)]` の1件。該当箇所は章番号ではなく版番号（`設計:85`）。対象文書は変更していない。
