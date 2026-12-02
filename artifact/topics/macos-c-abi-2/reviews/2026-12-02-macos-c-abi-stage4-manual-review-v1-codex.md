# 段 4 のマニュアル 1.15.0（macOS）のレビュー v1（Codex）

（Codex の読み取り専用の実行が書けなかったため、Codex の最終出力の全文をこのセッションが保存した。）

- 日付: 2026-12-02
- 対象: `030f55a`（`git diff 35c9185 030f55a -- manual/1.15.0`）
- 根拠の旧版はタグ `1.14.0`、旧ネイティブ実装は設計書が参照する `native-toolkit@8f06a8a1`

## C-1 — A2：Share の配送前の破棄で、コールバックが必ず消えるという説明が誤り

- 対象: manual/1.15.0/share.ja.md:950
- 問題: ネイティブ完了後、Unity での配送前に Manager を破棄・再作成しても、コピー済みの旧イベントと個別コールバックは実行されます。「結果が届く前に破棄するとコールバックは呼ばれない」と信じて破棄後の処理を省くと、無効になった参照を処理するおそれがあります。
- 根拠: Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Share/MacShareManager.cs:259 は完了時にイベントとコールバックをコピーしてキューへ積む。同:92 の破棄処理は表に残るコールバックだけを外す。Tests/PlayMode/MacShareManagerCApiPlayModeTests.cs:70 は「完了→破棄→再作成→Update」で旧イベントと個別コールバック各1回、新イベント0回を確認。artifact/macos/share/results/2026-12-02-macos-share-cabi-result-v1.md:16 に合格記録あり。
- 修正: 「ネイティブ完了より前の破棄」と「完了後、Unity 配送前の破棄」を区別し、後者ではコピー済みの旧イベントと個別コールバックが実行されると明記。

## C-2 — A2：Notification の JSON 数値範囲の縮小が未記載

- 対象: manual/1.15.0/notification.ja.md:1426, 1494
- 問題: 「1.14.0 と同じ規則で読む」とあるが、`{"id":"n","title":"t","badge":2147483648}` は旧版では読み込まれ OS へ渡され、新版では1101で事前拒否される。差分表になし。
- 根拠: 旧 UnityMacPlugin/Notification/UnityMacNotificationJsonParser.swift:53 は badge を Swift Int で読み、NotificationRepositoryImpl.swift:183 は NSNumber(value: badge) を設定。現行 MacNotificationCApi.cs:585 は int.MaxValue 超を拒否、同:209 で1101へ変換。設計v3:55 に既知差分として明記。旧版での最終表示成功は断定していない。
- 修正: badge の上限を追記し、JSON 読み取り規則が完全に同一という説明を限定。

## C-3 — A2：Notification の Unicode 長さ検査に伴うエラー優先順の変更が欠落

- 対象: notification.ja.md:1426, 1494
- 問題: 題を129個の 😀、trigger を `{"type":"timeInterval","seconds":0,"repeats":false}` として ShowNotification に渡すと、旧1101から新1102へ変わる。エラー番号で分岐する利用者に必要な差分がない。
- 根拠: 旧 NotificationDispatchUseCases.swift:26 は題を Swift の文字数で検査、同56行で content を trigger より先に検査。現行 MacNotificationCApi.cs:448 はサロゲートを含む長い題の判定をネイティブへ委ねるため、MacNotificationManager.cs:467 の trigger 検査が先に1102を返す。設計v3:60 に既知差分として記録。
- 修正: Unicode を含む題・本文が長さ上限超過で、trigger や権限にも問題がある場合、1102/1002が1101より先になりうると追記。

## C-4 — A2：Dialog の JSON 廃止による U+0000 切り詰めが未記載

- 対象: dialog.ja.md:1339
- 問題: ボタン/オプション内の文字列は旧版では JSON により U+0000 の後ろも渡った。新版は C 文字列で最初の U+0000 で切れる（例 suppressionButtonTitle="a\0b" は "a"）。差分表になし。
- 根拠: 1.14.0:…/Runtime/Dialog/MacDialogManager.cs:425 は JSON 化。旧 UnityMacDialogManager.swift:126 は JSON 文字列をそのまま抑止タイトルへ。現行 MacDialogCApi.cs:407, 424 は文字列を個別に UTF-8 ポインター化。native-toolkit@a9e44211 DialogMapping.swift:84 と Common/CApiString.swift:63（String(validatingCString:)）。
- 修正: 旧 JSON 経由の文字列で U+0000 で切れる差分を追記。コード照合による確認であり、実画面検証済みとは書かない。

## C-5 — B：Test Runner の macOS Player ビルドへの制限が欠落

- 対象: index.ja.md:46
- 問題: Create Xcode Project 必須化は説明があるが、直接 .app を作る Test Runner の macOS Player ビルドも制限を受けることが未記載。
- 根拠: Editor/macOS/MacXcodeProjectSetup.cs:29 はテスト用ビルドを除外せず、StandaloneOSX で Create Xcode Project が無効なら例外を送出。artifact/topics/macos-c-abi-2/results/2026-12-01-macos-c-abi-stage1-spike-result-v1.md:42 と designs/2026-12-02-macos-c-abi-3s-switch-design-v3.md:129 がマニュアル記載事項として明記。
- 修正: Test Runner の直接 Player ビルドにも適用される制限を追記。段1結果では実測していないため「実測確認済み」とは書かない。

## C-6 — C：Clipboard の監視開始結果と通知開始の境界が不正確

- 対象: clipboard.ja.md:1597
- 問題: 「開始の結果が届く前に起きた変更は ClipboardChanged に出ません」は断定が強すぎる。内部で新しい監視が有効になった後、開始結果が配送されるまでの変更は届きうる。
- 根拠: MacClipboardManager.cs:2490 は新しい監視を current にしてから開始結果をキューへ積む。同:2556 は current 世代の変更を配送するため、開始結果の配送完了は通知受付の条件ではない。
- 修正: 「新しい監視が有効になるまでの変更は取りこぼす可能性がある」とし、開始結果の配送待ち期間全体を無通知とは説明しない。

en/ko にも上記と同じ記述または欠落がある。スポットチェックでは翻訳固有の別ドリフトは見つからなかった。

## 区分別件数

A1=0、A2=4、B=1、C=1、合計6件。要件・ビルド処理（min macOS、Create Xcode Project、署名/サンドボックス、通知インストーラ、SKIP 変数）は、C-5 以外は Editor コードと 3-E の結果におおむね一致。
