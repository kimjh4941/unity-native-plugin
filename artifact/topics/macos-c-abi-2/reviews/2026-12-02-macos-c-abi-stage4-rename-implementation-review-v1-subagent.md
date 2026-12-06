# macOS の接頭辞の無い 9 型の改名の実装 v1 のレビュー（サブエージェント）

- 対象: `3bce213`（`git diff -M 523aa92 3bce213`）
- 照らしたもの: [改名の設計 v3](../designs/2026-12-02-macos-c-abi-stage4-rename-design-v3.md)（D-1〜D-11）、[結果 v1](../results/2026-12-02-macos-c-abi-stage4-rename-result-v1.md)（2 章の設計から変えたところ 2 つ）、設計のレビュー v1・v2、`agent-rules/coding-rules/common.md`（410〜513 行、`[MovedFrom]` の規則と OS 接頭辞の節）、`agent-rules/workflows/*`、asmdef と `AssemblyInfo.cs`、リポジトリの全 `.cs`
- しなかったこと: Unity の起動、VM。試しは流していない（`CodeOnly` は Python に同じ処理を写して、リポジトリの全 `.cs` に当てた。後述）
- 分類: A1 = 利用者・ビルド・試しの目的を、意図しない形で壊す／A2 = 同じことが起きにくい道で起きる／B = 大事な抜け／C = 書き方・小さなこと

## 確かめて問題が無かったこと

| 観点 | 確かめたこと | 結果 |
|---|---|---|
| D-1・D-5 | 3 ファイルは `.meta` ごと移り、GUID は同じ（`7c4be098…`・`0b5fd3df…`・`4905efbe…`。`523aa92` と `3bce213` で一致）。7 型の名前・名前空間・置き場所は D-1 どおり | 合う |
| D-2 | 7 型の `[MovedFrom(false, sourceNamespace: "<旧>", sourceClassName: "<旧名>")]` の引数を 1 つずつ照らした（`Runtime.Dialog`×2、`Runtime.Common`×1、`Runtime.Notification`×4）。ほかの型が同じ旧い完全名を `MovedFrom` に書いていない（iOS の `IosNotification*Payload` の `MovedFrom(true, …Runtime.Notification)` は旧名が `Ios…` で衝突しない） | 合う |
| D-3 | `DialogButtonsWrapper`・`LocationTriggerPayload` は消え、どこからも参照されていない | 合う |
| D-4 | 欄の名前・型・既定値と `[Serializable]` は変わっていない（差分は型名と `attachments` の要素型だけ） | 合う |
| D-8 | 目印 2 つは `#if` なしの `internal static class`。`Runtime.Dialog`・`Runtime.Notification` を宣言するのはこの 2 つだけ（全 `.cs` を検索）。`Assets/Scripts` に asmdef は無く Assembly-CSharp、`InternalsVisibleTo` の外。`NativeToolkit.Runtime` は `autoReferenced: true` | 合う |
| D-9 | `git diff 523aa92 3bce213 -- '*.cs'` に `#if`・`#elif`・`#else`・`#endif` の行の変化は 1 つも無い。`MacDialogTypes.cs` は `UNITY_STANDALONE_OSX \|\| UNITY_EDITOR`、ほかの 2 つは無し（移す前と同じ） | 合う |
| D-11 | `MacDialogCApi` の 9 つの文言と `MacIconConfiguration.ToString()` は「IconConfiguration」のまま。ハーネスの md-24 の期待値と `MacDialogCApiTests` の期待値も同じ | 合う |
| Player だけのコード | `#if UNITY_STANDALONE_OSX && !UNITY_EDITOR` の中（サンプル 2 つ、`Assets/Scripts/.../MacDialogManagerTest.cs`）は EditMode で組まれないので目で見た。外した `using …Runtime.Common;` の型（`UnityMainThreadDispatcher`）はこれらのファイルで使っていない。新しい名前は `using …Runtime.macOS.Dialog;`・`…macOS.Notification;` の範囲にある | 組める形 |
| 他 OS の Player | `Runtime.Notification`・`Runtime.Dialog` は目印で全 OS に残る。`Runtime.Common` は `#if` の無い `UnityMainThreadDispatcher` で全 OS に残る。iOS・Android・Windows のコードは 7 型を使っていない（差分で触れたのは `IosNotificationPayloads.cs` のコメントだけ） | 壊れない |
| 旧名の取りこぼし | 追跡されている全ファイルを旧 9 名で検索（`artifact`・`manual`・`docs`・`Plugins` の xcframework を除く）。コードでの残りは無い。`.unity`・`.prefab`・`.asset`・`.uxml` に旧名は無い（これらの型を保存した資産は無い）。`link.xml` は無い。`Documentation~` の例は段 4 の項目 7（マニュアル）に回す計画 | 下の R-1 の cref 2 つだけ |
| D-10 の試しの効き目 | `[MovedFrom]` が無いか名前空間を誤ると、Unity は旧い `type: {class, ns, asm}` を解けず、その要素は null（あるいは数が減る）になり `Assert.IsNotNull(…, Describe(…))` か `Count == 5` で落ちる。5 つの値はそれぞれ別の要素として保存されているので（`attachments` の中だけでなく単独の `NotificationAttachmentPayload` もある）、5 型のどれの `MovedFrom` が欠けても落ちる。照らす値は既定値と違う値（`interval = 42.5`、`repeats = 1`、`type = 2` = `NamedImage` など）を選んであり、空の既定値で通ることは無い | 効く |
| 一時の場所の後始末 | 残りの検査（158 行）は `try` の外なので、前の回の残りや利用者のフォルダーを消さない。`finally` は `AssetDatabase.DeleteAsset` の後に、取り込まれていない場合のためにフォルダーと `.meta` をファイルとして消す | 十分 |
| 結果の 2 章の 2 つ目（holder を試しの assembly に置く） | 試しの中でスクリプトを書くとコンパイルとドメインの再読み込みを待つことになるので、置き場所の変更は妥当。holder は macOS の型を名指さないので改名の前後で同じ GUID・同じ形 | 妥当 |

`CodeOnly` を Python に同じ形で写し（`CodeOnlyDropsCommentsAndStringsButKeepsLines` の入力で同じ出力になることを確かめた）、`Packages/com.jonghyunkim.nativetoolkit` と `Assets` の全 `.cs` に当てた。旧名の当たりは 0（試しが通ったことと合う）。ずれは 2 ファイルだけ（R-4）。C# 11 の raw string（`"""`）は Unity 6 の `-langversion:9.0` では使えないので、考えなくてよい。

## 指摘

### R-1（B）結果 2 章の 1 つ目の変更で、コードの中の旧名の参照を 2 種類見落とす。今 2 つ残っている

- 場所: `Packages/com.jonghyunkim.nativetoolkit/Tests/Runtime/MacMovedFromTests.cs:113-139`・`215-274`、`Packages/com.jonghyunkim.nativetoolkit/Runtime/macOS/Dialog/MacDialogCApi.cs:367`・`370`
- 問題: 結果 v1 の 2 章は「すべてのコメントと文字列・文字のリテラルを除く。コードの識別子としての旧名が戻ることは同じく捕まえる」とする。しかし識別子として旧名を書く場所が 2 つ、除く側に入る。
  1. **XML ドキュメントの `cref`**。今 `MacDialogCApi.cs:367` に `<see cref="DialogOptions.AlertStyle"/>`、`370` に `<see cref="IconConfiguration.IconType"/>` が残っている。どちらも消えた型を指す（ビルドは止まらないが、IDE と API 文書の生成では解けない参照になる。XML 文書の出力を有効にしたときは `CS1574` の警告）。試しはコメントを丸ごと落とすので捕まえない
  2. **補間文字列の穴（`$"…{…}…"`）の中のコード**。`CodeOnly` は `$"` から閉じの `"` までを丸ごと `""` にするので、`$"{nameof(DialogButton)}"` や `$"{new DialogOptions(…)}"` を落とす（Python に写した処理で、`x = $"{nameof(DialogButton)}";` が `x = "";` になることを確かめた）
  - 加えて、D-7 の設計は「D-11 の文字列だけを除く」ので、`Type.GetType("…Runtime.Common.IconConfiguration, NativeToolkit.Runtime")` のような名前での参照も捕まえるはずだった。変更でこれも落ちる。今そういう文字列は無い（全リテラルを検索した。`MovedFrom` の引数と D-11 の文言とハーネスの md-24 だけ）
- 筋書き: 後で誰かが旧名の `cref` を足すか、ログの穴で `nameof(IconConfiguration)` と書いても試しは通る。今すでに 2 つの `cref` が通っている
- 直し方: (a) `MacDialogCApi.cs:367` を `<see cref="MacDialogOptions.AlertStyle"/>`、`370` を `<see cref="MacIconConfiguration.IconType"/>` にする。(b) `CodeOnly` で、コメントの中の `cref="…"` の値は残す（または `cref="([^"]*)"` を別に旧名の正規表現で照らす）。(c) 補間文字列の穴の中はコードとして扱う（`{` と `}` の深さを数え、`{{` は文字として飛ばす）か、最低限 `nameof(` の中を照らす。(d) 結果 v1 の 2 章の「同じく捕まえる」の文を、除くものの正確な範囲に直す

### R-2（B）旧名の境界の正規表現が、規則の「後ろに `_` が続く場合も含む」に反する

- 場所: `MacMovedFromTests.cs:121`、規則は `agent-rules/coding-rules/common.md:500`
- 問題: 規則は「改名の後は、旧名が残っていないかを、識別子の境界（**後ろに `_` が続く場合も含む**）で検査する。テストのメソッド名に旧名が残りやすい」。試しの正規表現は `(?<![A-Za-z0-9_])(…)(?![A-Za-z0-9_])` で、`_` を識別子の文字として扱うので、`CheckOptions_IconConfiguration` や `DialogOptions_NullIcon` のようなテストのメソッド名・変数名を捕まえない。規則がわざわざ名指した取りこぼしの形を、取りこぼしの番をする試しが見ない
- 今の残り: 全 `.cs` を `_` の前後で検索して 0 件（今は無い）
- 筋書き: 後で `MacDialogCApiTests` に `ShowDialog_DialogOptionsNull` のような名前の試しを足しても通る
- 直し方: 前後の否定を `[A-Za-z0-9]` にする（`(?<![A-Za-z0-9])(…)(?![A-Za-z0-9])`）。`MacDialogButton` などは前が `c` なので当たらない。今のリポジトリで偽の当たりが出ないことは上の検索で確かめた

### R-3（B）`agent-rules` の workflows に「iOS / macOS は `Runtime/<Feature>/` のまま」が残り、今回足した目印の例外と食い違う

- 場所: `agent-rules/workflows/design-feature/workflow.md:55`・`58`、`agent-rules/workflows/review-document/workflow.md:41`
- 問題: design-feature の 4 の表は「`<Feature>/`（`Clipboard/`、`Dialog/`、`Notification/`、`Share/`） | iOS / macOS の Manager・Payload・JsonBuilder 実装（未移行の形）」、58 行は「iOS / macOS は `Runtime/<Feature>/` のまま（その OS の新しいファイルも、移すまでは今の場所に置く）」、review-document の P1c は「未移行の OS は `Runtime/<Feature>/`」。前からの古さだが、この commit は同じ表の 52 行を直し（D-6 の「workflows の該当の行」）、`common.md` に「`Runtime/Dialog/`・`Runtime/Notification/` は目印だけ。機能の中身を足さない」を足した。いまは規則の本体と workflows が逆のことを言う
- 筋書き: `/design-feature` で iOS か macOS の機能を足すエージェントが、workflows に従って `Runtime/Notification/` に新しい型を置く計画を書く。`MacMovedFromTests.TheOldNamespaceKeepsOnlyItsInternalAnchor` が落ちて初めて分かる
- 直し方: 55 行を消すか「`Dialog/`・`Notification/` は旧い名前空間の目印だけ（`common.md` の例外）」に、58 行を「4 つの OS とも移行済み」に、P1c の括弧を `Runtime/<Platform>/<Feature>/` だけに直す

### R-4（C）`CodeOnly` の文字の分岐が改行を食い、2 つの実ファイルで行番号がずれる

- 場所: `MacMovedFromTests.cs:257-266`（特に 264 行の `i++`）、`142-146`
- 問題: 文字のリテラルの分岐は `'` か `\n` まで進み、どちらでも `i++` する。`\n` で止まったときは改行を出さずに食う。補間文字列の穴の中の文字列に `'` があると（`$"…{(x ? " the app's details instead" : "")}"`）、外の `$"` が穴の中の `"` で閉じたと見なされ、` the app` の後の `'` から行末までを文字のリテラルとして落とし、改行も落とす。Python に写した処理で、次の 2 つがずれた（ほかの全 `.cs` は行数が合った）:
  - `Runtime/Android/Notification/AndroidNotificationManager.cs:980`（1138 行 → 1137 行）
  - `Tests/PlayMode/IosSampleScreenDriver.cs:364`（413 行 → 412 行）
- 影響: その行の残りのコードは照らされず、その行より後の当たりの行番号が 1 つ小さく出る。`CodeOnlyDropsCommentsAndStringsButKeepsLines` の「行を保つ」は実ファイルで成り立っていない。ずれは行末で止まるので、ファイルの残りが文字列扱いになることは無い
- 直し方: 文字の分岐は `'` のときだけ閉じを食う（`if (i < source.Length && source[i] == '\'') i++;`）。R-1 の (c) で穴の中をコードとして読めば、このずれ自体も無くなる。`CodeOnlyDropsCommentsAndStringsButKeepsLines` に `$"{(a ? "it's" : "")}"\nDialogOptions` の形を足し、改行と 2 行目の `DialogOptions` が残ることを照らす

### R-5（C）`Runtime.Common` の古い `using` を確かめていない

- 場所: `Assets/Scripts/Runtime/MacLegacyNamespaceUsingCheck.cs:8-9`
- 問題: 1.x の `IconConfiguration` を使う利用者のコードは `using JonghyunKim.NativeToolkit.Runtime.Common;` を持つ。今は `UnityMainThreadDispatcher`（`#if` なし）がこの名前空間を全 OS に残すので組めるが、それに頼っていることはどこにも照らされていない（結果 v1 の 5 章に文で書いてあるだけ）。`UnityMainThreadDispatcher` を後で動かすか `#if` を付けると、`IconConfiguration` の利用者の `using` が他 OS の Player でだけ落ちる
- 直し方: 確かめのファイルに `using JonghyunKim.NativeToolkit.Runtime.Common;` を足し、コメントの「two namespaces」を 3 つにする

### R-6（C）`common.md` の 509〜513 行が、もう無い逸脱を指したまま残る

- 場所: `agent-rules/coding-rules/common.md:509-513`
- 問題: 「原因は『その機能を最初に実装したプラットフォームが接頭辞を付けなかった』…」「**これらを他プラットフォームから使わないこと**」「これらを見て『接頭辞なしは共通の意味』と読まないこと」「改名は破壊的変更…別課題として扱う」は、消した「既知の逸脱: Runtime 9 件」の表についての文。表が「解消済み」になり、直前が `Tests/` の 2 件の表になったので、「これら」が `Tests` の改名の表を指して読める。「別課題として扱う」も今は終わっている
- 直し方: 511〜513 行を消し、509 行は「既知の逸脱: 解消済み」の節に「原因」として移す（あるいは消す）

### R-7（C）holder が読めないときの失敗の文が無い

- 場所: `MacMovedFromTests.cs:164-165`
- 問題: YAML の `m_Script` は `MacLegacySerializeReferenceHolder.cs.meta` の GUID `67c7b668…` を名指す。`.meta` を作り直すか holder を動かすと `LoadAssetAtPath` が null になり、`Assert.IsNotNull(holder)` が文無しで落ちる。`MovedFrom` の欠けと見分けがつかない
- 直し方: `Assert.IsNotNull(holder, "the holder script GUID must stay 67c7b668aa3743c29feb5b0492860224 (MacLegacySerializeReferenceHolder.cs.meta)")` のように文を付ける。holder のクラスのコメントにも「GUID を変えない」と書く

## 数

| 分類 | 数 |
|---|---|
| A1 | 0 |
| A2 | 0 |
| B | 3（R-1、R-2、R-3） |
| C | 4（R-4、R-5、R-6、R-7） |
