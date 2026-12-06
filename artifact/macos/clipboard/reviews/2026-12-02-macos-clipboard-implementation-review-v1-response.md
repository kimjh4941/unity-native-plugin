# Clipboard の実装レビュー v1 への対応

対象: `68e0610`。レビュー: [サブエージェント](2026-12-02-macos-clipboard-implementation-review-v1-subagent.md)（A1 0、A2 0、B 0、C 10）、[Codex](2026-12-02-macos-clipboard-implementation-review-v1-codex.md)（A1 0、A2 1、B 1）。**2 人とも A1 が 0 なので 1 回で止めた**（任された判断。直しの確かめは単体の試しと VM の 2 回）。

## 直したもの

| 指摘 | 直し |
|---|---|
| Codex C-1（A2） | ポンプが `Fire*Result` に渡した結果は、ディスパッチャーが回す時にも寿命（破棄・リセット）を見る（`DeliverLater` の間だけ `Dispatch` が寿命を写す）。ネイティブの完了の結果は 1.x と同じく見ない。Editor の PlayMode に「ディスパッチャーに渡した後に破棄」「渡した後にリセット」を足した |
| Codex C-2（B、D-10） | 読み取りの確かめと組み立て（Read の項目と表現、32 MiB、列挙された型の data の NULL、Snapshot の型と一致の添字の範囲、ReadData の 32 MiB）を `MacClipboardCApi.ReadContents`・`ReadSnapshot`・`ReadBytesWithin` に移し、Editor でも組む。Player はハンドルの読み口を `IReadResultSource`・`ISnapshotSource` で渡すだけ。EditMode に偽の読み口での試しを足した（複数の項目と表現、空のデータ、data の NULL、上限を超える大きさは写す前に投げる、添字の範囲） |
| サブエージェント R-1 | `StartObserving` の説明: 基準が戻るのは内部の確かめが通ったとき（失敗してもログを出して始まる） |
| サブエージェント R-2 | 内部の確かめが完了で失敗しても始まる試しを足した |
| サブエージェント R-4 | `StopObserving` は、受け手を外す前にハンドル・世代・登録を忘れる（外しが投げても、イベントは届かず、2 回外さない）。試しを足した |
| サブエージェント R-8 | `release` が NULL の理由を D-2 で書き直した |
| サブエージェント R-9 | `TheCallbacksHaveTheHeadersSignatures` に改名 |
| サブエージェント R-10 | `EnsurePump` を破棄の確かめの後に移した（D-5 の「単一の実行の確かめより前」は保つ） |

## 直さなかったもの

| 指摘 | 理由 |
|---|---|
| サブエージェント R-3 | 列挙に無いパターンの 9005 は、コードでは印を取る前（1.x の 9002 と同じ時点）。設計 v5 の D-4 の文の並びが誤り。設計は止めたので、この対応と段 4 の移行の注に書く |
| サブエージェント R-5 | native-toolkit の C ABI の食い違い（列挙した型の U+0000 は U+FFFD に置き換わるが、data は元の名前で引くので NULL）。コードで確かめた。起こりうるかは未確認。native-toolkit-1e に根拠を添えて報告した（2026-12-02）。native-toolkit は食い違いと認め、data の鍵を一覧の名前（置き換えた後）と同じにする（同じ名前になった型も両方出し、その名前の data は元の名前がちょうど同じ型、無ければ先の型のもの。公開ヘッダーは変えない。C# の `ReadContents` は名前ごとに 1 つの表現にまとめるので、両方同じ data で困らない）。新しい dist が届いたら差し替えて確かめる。こちらは回避せず、今のまま 1599（新しい dist の後は起きない） |
| サブエージェント R-6 | 初回の開始・別の scope への再開始で、開始の完了より前の変化は届かない。1.x も開始の完了より前の変化を約束していない。段 4 の移行の注に送る |
| サブエージェント R-7 | ハーネスで項目ごとに印・待ちの受け手・後の列が空かを見るのは足さない。Player から internal を読む口が要り、取り残しは同じ操作の次の項目が 9001 で落ちて現れる（Clipboard の項目は同じ操作を何度も使う）。Notification の段でも足さない |

## 直しの確かめ

- EditMode（macOS の Profile、Clipboard と宣言）294/294、Editor の PlayMode（Clipboard）95/95
- VM: 15 の Mono 123/123、26 の IL2CPP 124/124（読み取りの組み立てを Player の領域から移したので、両方の OS と両方の backend で 1 回ずつ。26 の 1 回目は VM の中の準備で通知のデータベースが「database is locked」になり、手順に入る前に失敗した。流し直して通った）
