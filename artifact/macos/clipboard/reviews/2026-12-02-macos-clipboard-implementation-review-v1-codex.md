# macOS Clipboard 実装レビュー v1（Codex）

## レビュー概要

- 対象: `68e0610746e7e84341a0ab35d446b4a6f701c160`（`feat(macos): Clipboard on native-toolkit 2.0.0's C ABI (stage 3)`）。ブランチ: `feature/UNT-15`。親コミットとの差分を対象とした。
- 設計: `artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-cabi-design-v5.md`（D-1〜D-11、3・4章）。
- 実装結果: `artifact/macos/clipboard/results/2026-12-02-macos-clipboard-cabi-result-v1.md`。
- 項目表: `artifact/macos/clipboard/designs/2026-12-02-macos-clipboard-vm-test-plan-v5.md`。
- 一次資料: 同梱 `mac-native-toolkit-capi-2.0.0.xcframework` の `Clipboard.h`・`Common.h`、`/Users/jonghyunkim/Desktop/native-toolkit/mac/MacLibraryCApi/MacLibraryCApi/Clipboard/*.swift`、関連する `MacLibrary` の検査・監視実装、指定された親コミットの `MacClipboardManager.cs`。
- 方法: 2名で静的レビューし、C ABI宣言・所有権と、Managerの状態遷移・フレーム制御・テストを照合した。以下はコード上の経路を確認した指摘であり、実行による再現確認は行っていない。ビルド・Unityテストは実行していない。既存のVM合格記録は参照資料として扱った。
- 区分は依頼の定義を採用する。リポジトリ既定ワークフローの分類・修正反復より、今回の読み取り専用レビューの指定を優先した。変更はこのファイルのみ。

## 重大な問題（high）

A1はなし。稀なライフサイクル経路の実不具合として、次のA2を確認した。

### C-1 — A2: dispatcherへ移した遅延結果がManager破棄後にも発火する

- **場所**: `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Clipboard/MacClipboardManager.cs:833`（dispatcherのclosure）、同ファイル`:1033`（遅延結果の寿命確認）、`:1040`（`later.Fire()`）。
- **問題**: D-5は遅延結果を破棄・リセット後に捨てると定めているが、寿命を確認するのは`DeliverLater`が`Fire*Result`へ渡す直前だけである。`Fire*Result`はcallbackを取り出して`Dispatch`へ渡し、`Dispatch`はそれを別のキューのclosureに捕捉する。こちらには`s_isTerminated`・`s_lifetime`の確認がない。`OnDestroy`の`ClearAllPendingCallbacks`が消せるのは静的な枠と`s_later`であり、既にclosureに捕捉されたcallbackは消せない。
- **具体的な失敗シナリオ**:
  1. フレームNに`Snapshot(Array.Empty<string>(), ..., onResult)`を呼び、1512の遅延結果を積む。
  2. Nより後のフレームでポンプが結果を取り出し、dispatcherにイベント・`onResult`を積む。
  3. そのclosureの実行前にManagerを破棄する。例えばポンプとdispatcherの間に実行される別の`Update`で破棄するか、dispatcherに先に積まれていた処理で`DestroyImmediate`する。
  4. dispatcherが捕捉済みのイベントと`onResult`を実行する。終了した寿命の結果が破棄後に届き、D-5に違反する。転送後にリセットした場合も同じclosureが残る。
- **既存テストの限界**: `Tests/PlayMode/MacClipboardManagerIntegrationTests.cs:1323`の`DecidedFailure_AfterDestroy_IsDropped`は、ポンプへ渡す前に破棄しており、この第2キューの窓を通らない。なお、旧`Dispatch`にも寿命確認はないが、今回新設したD-5の経路にもそれをそのまま使ったことによる契約未達として指摘している。
- **修正**: 通常結果をdispatcherへ積む時点の寿命をclosureに保持し、実行直前にも破棄状態と寿命の一致を確認する。破棄後の公開操作へ9004を返す`DispatchRejectedResult`は、この抑止の対象にしない。テストは`DeliverLater`による転送後、dispatcher実行前に破棄／リセットする順序を固定し、共通イベント・per-call callbackとも0回になることを確認する。

## 改善提案（medium）

### C-2 — B: 結果組み立てがPlayer専用領域に残り、D-10のEditor検証対象から外れている

- **場所**: `Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Clipboard/MacClipboardNative.cs:288`（`ReadReadResultNative`）、`:314`（`ReadSnapshotNative`）、`:339`（`ReadBytesNative`）。これらは`:134`からの`#if UNITY_STANDALONE_OSX && !UNITY_EDITOR`内。
- **問題**: D-10は「ハンドルから取った値から結果を作る部分」を純粋な処理としてEditorでもコンパイルし、照合すると明記している。しかしReadの項目・表現の組み立て、Snapshotの型配列・一致添字の組み立てと範囲検査、Read／ReadDataのサイズ検査が、ネイティブ取得処理と一体のままPlayer専用領域にある。Editorの偽の表は完成済みの`MacClipboardReadContents`・`SnapshotValues`・`byte[]`を返す（`Tests/PlayMode/MacClipboardManagerIntegrationTests.cs:81`）。したがってEditorテストはこれらの本番処理を通らない。
- **具体的な検証の失敗シナリオ**: `ReadReadResultNative`の`:306`、または`ReadBytesNative`の`:342`の上限検査を失っても、既存のEditorテストは検出できない。`Read_OverTheLimit_Fails9006`（同テスト`:753`）は偽のreaderから`MacClipboardTooLargeException`を直接投げ、例外の変換と解放だけを検証している。`MacClipboardCApiTests.IsTooLarge_IsOver32MiB`も判定関数単体であり、本番readerがそれを使うことは検証しない。VM項目表5章では32 MiB超の読み取りを対象外としているため、VMの正常系合格でもこの穴は埋まらない。
- **修正**: Cハンドルから値を取る処理と、取得した値を検査・組み立てる処理を分離し、後者をEditorでもコンパイルする。あるいは低水準の取得口を差し替えられるようにして、本番の検査・組み立てをEditorから通す。複数項目・複数表現、空データ、Snapshotの添字、Read／ReadDataの32 MiBちょうどと超過を実際の変換経路で確認する。超過時は9006・解放1回・印の解除も確認する。現行の変換結果に実不具合があるとの指摘ではなく、明記されたD-10の構造と検証への未準拠である。

## 軽微な指摘（low）

なし。

## 実装計画整合性チェック

| 観点 | 判定 | 根拠 |
|---|---|---|
| Managerとネイティブ境界の分離 | ○ | `MacClipboardCApi`・`MacClipboardNative`に境界を集約 |
| 変更ファイル一覧との一致 | ○ | 宣言、Manager、ポンプ、テスト、ハーネスを実装 |
| テスト方針の網羅性 | △ | C-1の転送後の破棄経路、C-2の本番変換経路が未検証 |
| エラーケースの実装 | ○ | D-3の写像、D-4の検査順と既知の差分に不整合を確認せず |
| 返却仕様・寿命との整合 | △ | D-5の破棄後の破棄保証にC-1 |
| D-10のEditorでの純粋変換検証 | × | C-2 |

## プロジェクトルール適合チェック

| 観点 | 判定 | 根拠 |
|---|---|---|
| common.md準拠 | △ | 基本の層・命名・macOS C ABI規約は整合。寿命・検証には上記残件 |
| csharp.md準拠 | ○ | 公開APIの説明と、内容をログに出さない既存の例外方針を維持 |
| スレッド・メモリ管理 | ○ | 主スレッドの入口検査、入力の呼出し後解放、所有する結果の`finally`解放を確認 |
| IL2CPP/AOT | ○ | Player専用の16入口はstatic・`MonoPInvokeCallback`付き。delegateを静的保持。確認できたAOT欠陥はなし |
| 既存API互換性 | ○ | 公開署名を維持。設計3章の既知の差分以外に、1.xとの差として確認できた破壊はなし |

## テストカバレッジと確認の限界

構造体7種、delegate12種、関数宣言、エラー写像、パターンのビット・順、optionsの反転、Generalの扱いはヘッダー・ネイティブ実装と照合した。空データの有効なネイティブバッファは非NULLなので、Read側のNULL判定を空データの不具合としては扱わない。

監視については、新旧世代の選別、内部チェックの独立、成功後の差し替え、失敗時の旧登録維持、待機中の破棄、ハンドルを0にしてからの削除を確認した。コード上、二重削除・解放漏れ・印の取り残しとして追加報告できる根拠は見つからなかった。既存の横断課題である購読者間の例外隔離は、このコミットによる新規不具合として数えていない。

今回のレビューでは実行検証していないため、VM・Mono・IL2CPPでの合格を新たに保証するものではない。

## 総合評価

**要修正**。C-1で遅延結果の寿命確認を最終配送まで通し、C-2で設計が要求する本番変換の検証経路を確保する。

## 区分別件数

| 区分 | 件数 | ID |
|---|---:|---|
| A1 | 0 | なし |
| A2 | 1 | C-1 |
| B | 1 | C-2 |
| C | 0 | なし |
| 合計 | 2 | C-1、C-2 |
