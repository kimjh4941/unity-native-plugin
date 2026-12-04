# macOS の段 4 の項目 2（接頭辞の無い 9 型の改名）の結果 v1

## 基本情報

| 項目 | 内容 |
|---|---|
| 設計 | [改名の設計 v3](../designs/2026-12-02-macos-c-abi-stage4-rename-design-v3.md)（レビュー 2 回で止めた） |
| 計画 | [段 4 の計画 v1](../designs/2026-12-02-macos-c-abi-stage4-plan-v1.md) の項目 2 |
| 環境 | Unity 6000.4.2f1、native-toolkit `dist/1.15.0/mac` `a9e44211` |

## 1. したこと

| 設計 | 実装 |
|---|---|
| D-1・D-5 | 3 つのファイルを `.meta` ごと `git mv` した（GUID はそのまま）: `Runtime/Dialog/DialogTypes.cs` → `Runtime/macOS/Dialog/MacDialogTypes.cs`（`MacDialogButton`・`MacDialogOptions`）、`Runtime/Common/IconConfiguration.cs` → `Runtime/macOS/Dialog/MacIconConfiguration.cs`、`Runtime/Notification/NotificationPayloads.cs` → `Runtime/macOS/Notification/MacNotificationContentPayloads.cs`（`MacNotificationContentPayload`・`MacNotificationAttachmentPayload`・`MacTimeIntervalTriggerPayload`・`MacCalendarTriggerPayload`） |
| D-2 | 7 型に `[MovedFrom(false, sourceNamespace: …, sourceClassName: …)]` |
| D-3 | `DialogButtonsWrapper`・`LocationTriggerPayload` を消した |
| D-4 | 欄の名前・型・既定値と `[Serializable]` はそのまま |
| D-8 | `Runtime/Dialog/MacDialogLegacyNamespace.cs`・`Runtime/Notification/MacNotificationLegacyNamespace.cs`（中身の無い `internal static class`、`#if` なし）。`Runtime/Dialog/`・`Runtime/Notification/` のフォルダーと `.meta` は目印の置き場所として残る。`Assets/Scripts/Runtime/MacLegacyNamespaceUsingCheck.cs`（Assembly-CSharp、`#if` なし）に 2 つの旧い `using` |
| D-9 | `#if` は移す前と同じ（Dialog の 2 型だけ `UNITY_STANDALONE_OSX \|\| UNITY_EDITOR`） |
| D-11 | `MacDialogCApi` の「IconConfiguration」の文言と `ToString()` はそのまま |
| 使う側 | `MacDialogManager`・`MacDialogCApi`・`MacNotificationJsonBuilder`、サンプル 2 つ（`Runtime/UI/macOS/Dialog`・`Notification`）、ハーネス（`MacHarnessSteps*.cs`）、`Assets/Scripts/.../MacDialogManagerTest.cs`、試し（`MacDialogCApiTests`・`MacNotificationTests`）。型名を文字列の外だけで置き換え、使わなくなった `using …Runtime.Common;`・`…Runtime.Dialog;`・`…Runtime.Notification;` を外した |
| D-6 | `common.md`（「既知の逸脱」を解消済みに、目印の例外を足した）、workflows の 4 つ（design-feature・review-document・review-implementation-feature・review-implementation-sample-scene）、`artifact/topics/os-prefix-violations/README.md`、`IosNotificationPayloads.cs` の説明 |
| D-7・D-8・D-9・D-10 | `Tests/Runtime/MacMovedFromTests.cs`（13 件）と、保存した値を読む holder の `Tests/Runtime/MacLegacySerializeReferenceHolder.cs` |

`MacNotificationPayloads.cs`（設計の 3 章に挙げた）は旧名を使っていなかったので変えていない（v1 では通知の型をここへ足す案だった）。

## 2. 設計から変えたところ

| 設計 | 変えたこと | 理由 |
|---|---|---|
| D-7 の旧名の検査で除くもの | 除くのは「D-11 の文言とその期待値」ではなく、**コメントと、文字列・文字のリテラルの中身**（と `Documentation~`、試し自身）。ただし補間の文字列の `{…}` の中の式と、コメントの中の `cref="…"` の値はコードとして残す（実装レビュー v1 の R-1・C-1 で直した。最初の実装はこの 2 つも消していた） | 7 型の `[MovedFrom]` の引数（`sourceClassName: "DialogButton"` ほか）は旧名を書くのが役目で、移したファイルのコメントは「どこから来たか」を旧名で書く。D-11 の文言だけを除く形では、この 2 つを個別に並べることになる。文字列の中の旧名（`Type.GetType("…")` の類）は捕まえない（今は無い）。外す処理そのものも試した（`CodeOnly` の自己テスト） |
| D-10 の holder の置き場所 | `Tests/Runtime/MacLegacySerializeReferenceHolder.cs`（`public sealed class … : ScriptableObject`、GUID `67c7b668aa3743c29feb5b0492860224`）。YAML の `m_Script` がこの GUID を指す | 設計は「一時の場所に YAML と holder を書く」とした。holder のスクリプトを試しの中で書くとコンパイルを待つことになるので、holder は試しの assembly に置き、YAML だけを試しの中で `Assets/__MacMovedFromTests/` に書いて読み、消す |

## 3. 旧い形の YAML の作り方（D-10）

改名の前のコード（`523aa92`）に holder を足し、使い捨ての EditMode の試しで 5 つの値（`IconConfiguration`、`NotificationContentPayload`〈添付 1 つ〉、`NotificationAttachmentPayload`、`TimeIntervalTriggerPayload`、`CalendarTriggerPayload`）を `[SerializeReference] List<object>` に入れて保存した。出てきた YAML は `type: {class: IconConfiguration, ns: JonghyunKim.NativeToolkit.Runtime.Common, asm: NativeToolkit.Runtime}` の形で旧名を持つ。それを `MacMovedFromTests` の文字列にし、使い捨ての試しは消した。null 許容の値型の欄（`badge`・`relevanceScore`・`mode`・`size`・`weight`・`scale`、カレンダーの `year` ほか）は Unity が保存しないので照らさない。

## 4. 確かめ

| # | 何を | 結果 |
|---|---|---|
| V-1 | EditMode（Test macOS Profile） | 1851 件中 1850 件が通った（1 件は前からの skip）。`MacMovedFromTests` の 13 件を含む。旧名で保存した 5 つの値が `Mac` の型として読めた。実装レビューの直しの後は 1862 件中 1861 件（自己テストが 12 件になった） |
| V-1 | PlayMode（Test macOS Profile） | 432 件すべて通った |
| V-1 | EditMode（Test iOS Profile・Test Android Profile） | どちらも 1851 件中 1850 件（`MacMovedFromTests` の 13 件を含む） |
| V-1b | `scripts/verify_unity_mac.sh --where vm --build-only` | 通った（Mono の書き出しと xcodebuild、層 0。サンプルと `Assets/Scripts` の Player の側が組めた） |
| V-2 | VM の 15 の Mono で Dialog の全項目と Notification の `NA` | どちらも門を通った。Dialog 35 項目、Notification は 4 回で 34 項目（許可の前後・コールドスタート・`--then`） |

V-1b・V-2 は `3bce213` で流した。実装レビューの直し（試しのファイル、`MacDialogCApi` の XML の説明、`Assets/Scripts` の using の 1 行）は Player の経路の振る舞いに触れないので流し直していない。`Assets/Scripts` の using の確かめは macOS の Player のビルドで組めたことまでで、iOS・Android の Player は組んでいない（名前空間の目印は `#if` が無く、Editor の 3 つの Profile では組めている）。

## 4.1 後で見つかったこと: `Runtime.Share`・`Runtime.Clipboard` の目印（2026-12-02）

マニュアルを書いている時に、Share のページを書いたサブエージェントが見つけた。1.14.0 では Mac の Share・Clipboard の型が `Runtime.Share`・`Runtime.Clipboard` にあり（`MacSharePayloads.cs` などは `#if` が無く、どの OS の Player にもあった）、段 3-0 で `Runtime.macOS.<Feature>` に移した時に、この 2 つの名前空間を宣言するものが package から無くなっていた。設計 v3 の F-7 は、この段で消すファイルだけを見て `Runtime.Dialog`・`Runtime.Notification` だけを挙げていた。1.14.0 のマニュアル（iOS の節）は macOS のコードの古い行を残すよう案内していたので、D-8 と同じ理由で、`Runtime/Share/MacShareLegacyNamespace.cs`・`Runtime/Clipboard/MacClipboardLegacyNamespace.cs` を足した（フォルダーの `.meta` は 1.14.0 の GUID に戻した）。`MacMovedFromTests` と `Assets/Scripts` の using の確かめと `common.md` の例外を 4 つにした。

## 4.2 方針の変更: 旧い名前空間は残さない（利用者の判断、2026-12-05）

利用者が決めた: 「1.15.0 からは古い `using` の行もすべて直してもらう」。設計 v3 の D-8 と 4.1 の目印 4 つ（`Runtime/Dialog`・`Notification`・`Share`・`Clipboard` のフォルダーごと）と、`Assets/Scripts/Runtime/MacLegacyNamespaceUsingCheck.cs` を消した。`MacMovedFromTests` は、4 つの旧い名前空間に型もフォルダーも無いことを照らす形（`TheOldNamespaceIsGone`）に替えた。`common.md` は「旧い名前空間は残さない」に直した。マニュアル 1.15.0 は 3 か国語とも「古い名前空間は無くなった。macOS のコードでは書き換え、Mac の型を使わないコードでは消す」にした。EditMode は macOS・iOS・Android の Profile で通った。

## 5. 移行ガイドに送るもの

設計 v3 の 5 章のとおり。加えて: 旧い名前空間 `Runtime.Dialog`・`Runtime.Notification` は型を持たない（`using` だけが組める）。`Runtime.Common` は `UnityMainThreadDispatcher` のために残る。
