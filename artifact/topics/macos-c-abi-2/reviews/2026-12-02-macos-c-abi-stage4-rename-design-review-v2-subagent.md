# macOS の接頭辞の無い 9 型の改名の設計 v2 のレビュー（サブエージェント、差分）

- 対象: `artifact/topics/macos-c-abi-2/designs/2026-12-02-macos-c-abi-stage4-rename-design-v2.md`（v1 との差分と 0 章）
- 照らしたもの: v1 とレビュー v1（サブエージェント・Codex）、今のコード（`feature/UNT-15`、`7582a46`）の `Runtime/Dialog/DialogTypes.cs`・`Runtime/Common/IconConfiguration.cs`・`Runtime/Notification/NotificationPayloads.cs`・`Runtime/macOS/**`・`Runtime/AssemblyInfo.cs`・asmdef、`agent-rules/coding-rules/common.md`（410〜430・477〜500 行）、Android の段 4 の設計 v8 の V-S4-4、`scripts/verify_unity_mac.sh`、`Library/Bee` の Unity のコンパイルの設定と ref アセンブリ
- 範囲: v1 の A1・A2 が直ったかと、v2 で変わったところの新しい欠陥。変わっていないところは見直さない
- 分類: A1 = 利用者かビルドを、設計が意図しない形で壊す／A2 = 同じことが起きにくい道で起きる／B = 大事な抜け／C = 書き方

## v1 の A1・A2 の行方

| v1 の指摘 | 分類 | v2 | 判定 |
|---|---|---|---|
| サブ R-1・Codex C-1（`NotificationAttachmentPayload` は `attachments` の要素の型） | A1 | F-5、D-1（7 型を改名）、D-3（2 型を消す）、D-4（欄・既定値・`[Serializable]` を変えない） | **直った**。D-2・D-7・5 章の数も 7 型・2 型にそろっている |
| サブ R-2（`Runtime.Dialog`・`Runtime.Notification` が無くなり古い `using` が組めない） | A1 | F-7、D-8（internal の目印の型） | **直った**（下の実測で、internal の型だけの名前空間でも別のアセンブリの `using` が組めることを確かめた）。目印の置き場所と規則の扱いは R2-4 |
| サブ R-3（`#if` が決まっていない） | A2 | D-9 | **直った**。今のファイルと合う（下） |

## 確かめて問題が無かったこと

### D-8: internal の型だけの名前空間で、別のアセンブリの `using` が組めるか（実測）

Unity 6000.4.2f1 に入っている Roslyn（`Unity.app/Contents/Resources/Scripting/DotNetSdkRoslyn/csc.dll`、4.3.1-3.22526.13。`Library/Bee/.../NativeToolkit.Runtime.rsp` と同じ `-langversion:9.0`・`netstandard` 2.1）で試した。作業は scratchpad の `nsanchor` フォルダー。

1. 作ったライブラリ（`namespace Pkg.Runtime.Dialog { internal static class NamespaceAnchor { } }` と `Pkg.Runtime.Notification` の同じもの、ほかに public な型を 1 つ）を、`InternalsVisibleTo` あり・なしの 2 通りで、本体と `-refout` の ref アセンブリの両方に組んだ。別のアセンブリ（`InternalsVisibleTo` の外）の `using Pkg.Runtime.Dialog; using Pkg.Runtime.Notification;` は **4 通りとも組めた**。無い名前空間（`using Pkg.Runtime.Nope;`）は 4 通りとも CS0234 で、試しが空振りでないことも確かめた
2. 実物でも確かめた: 今の `NativeToolkit.Runtime` の `Runtime.macOS.Common` と `Runtime.iOS.Common` は internal の型だけの名前空間（`MacNativeToolkitCApi` ほか、`IosJsonReader` ほか）。Unity が作った ref アセンブリ（Unity は依存するアセンブリをこれで組む。`-refout`）に対して、`using` だけのファイルを組んだ
   - Editor（`900b0aE.dag/NativeToolkit.Runtime.ref.dll`）: 両方の `using` が組めた
   - iOS の Player（`900b0aP.dag`、`UNITY_IOS`）: `Runtime.iOS.Common` が組めた（`Runtime.macOS.Common` は `#if` で無いので CS0234。想定どおり）
   - macOS の Player（`200b0aP.dag`、`UNITY_STANDALONE_OSX`）: `Runtime.macOS.Common` が組めた

よって D-8 の第 1 案（`internal static class`）で足りる。`Assets/Scripts` は asmdef が無く `Assembly-CSharp` で、`AssemblyInfo.cs` の `InternalsVisibleTo`（`NativeToolkit.Runtime.Tests`・`PlayModeTests`・`MacHarness`）に入っていないので、D-8 の確かめの置き場所として正しい。未使用の `using` は CS8019（hidden）で警告にならず、このリポジトリに `-warnaserror` も `csc.rsp` も無い。

### D-9: `#if` と今のファイル

- `DialogTypes.cs` は `#if UNITY_STANDALONE_OSX || UNITY_EDITOR`（3 行）→ `MacDialogButton`・`MacDialogOptions` を同じに、は合う
- `IconConfiguration.cs`・`NotificationPayloads.cs` は `#if` 無し → `MacIconConfiguration` と通知の 5 型を `#if` 無しに、は合う。`Runtime/macOS` で `#if` の無いファイルは今 `Share/MacSharePayloads.cs` だけで、前例がある
- `#if` の付いた `MacDialogOptions` が `#if` の無い `MacIconConfiguration` を欄に持つ向きなので、どの Player でも組める。新しい 7 つの名前と `NamespaceAnchor` は、今 `Packages/`・`Assets/` のどこにも無い（衝突しない）
- `Runtime.macOS.*` の直下の public な型は今すべて `Mac` で始まる（D-7 の入れ子を除く検査は今の型で落ちない）

### D-5: `.meta` と一緒に移すこと

- 3 ファイルとも `.cs.meta` を対で `git mv` すれば GUID は保たれ、`common.md` 424 行の規則に合う。9 型はどれも `MonoBehaviour`・`ScriptableObject` ではないので、GUID はアセットからの参照には使われない（Codex v1 の 115 件の照合のとおり）。設計の主張（規則に合わせて GUID を保つ）は正しい
- `[SerializeReference]` の値の型は GUID でなく名前（`class`・`ns`・`asm`）で引かれるので、移し替えを担うのは D-2 の `[MovedFrom]` で、D-5 ではない。設計もそう書いている

## 指摘

### R2-1（B）D-10 の試しは、書いてあるとおりには作れない: Dialog の 2 型と、null 許容の値型の欄

- 場所: 2 章 D-10（と D-2）
- 問題:
  1. 「旧い名前（`…NotificationContentPayload` ほか 7 つ）の `[SerializeReference]`」は、Dialog の 2 型を含むと読める（「ほか 7 つ」は 8 つとも読め、数も合わない）。`DialogButton`・`DialogOptions` には `[Serializable]` が無い（`DialogTypes.cs` 24・49 行）。Unity は `[Serializable]` の無いクラスを `[SerializeReference]` の値として保存・復元しないので、この 2 型の旧名の YAML は、改名の前から新しい型にならない。v1 のサブ R-10 と Codex C-2 が指摘したことで、D-2 の理由（`[SerializeReference]` の値を移す）もこの 2 型には当たらない
  2. Unity のシリアライズは `Nullable<T>` の欄を扱わない。今の欄では `NotificationContentPayload.badge`（`int?`）・`relevanceScore`（`double?`）、`CalendarTriggerPayload` の `year`〜`second` の 6 つ（`int?`）、`IconConfiguration` の `mode`・`size`・`weight`・`scale` が当たる。YAML にこれらを書いて「値になる」と照らすと、移し替えが正しくても落ちる。`CalendarTriggerPayload` で照らせる欄は `repeats` だけ
- 起きること: 実装者が D-10 をそのまま書くと試しが落ち、その場で範囲を狭めることになる（「`MovedFrom` が効かない」と誤って読むおそれもある）
- 直し: D-10 の対象を `[Serializable]` の 5 型（`MacIconConfiguration`・`MacNotificationContentPayload`・`MacNotificationAttachmentPayload`（`attachments` の要素。インラインで保存され型名を持たない）・`MacTimeIntervalTriggerPayload`・`MacCalendarTriggerPayload`）に限ると書き、照らす欄を null 許容の値型以外（`IconConfiguration` は `type`・`value`・`colors`、content は文字列の欄すべてと `attachments`、trigger は `interval`・`repeats`）と明記する。D-2 に「Dialog の 2 型は `[Serializable]` が無く、`[MovedFrom]` は旧名の記録」と 1 行足す

### R2-2（B）D-10 の YAML の出どころと、置き場所の副作用が決まっていない

- 場所: 2 章 D-10、3 章
- 問題:
  1. **出どころ**: 手で書いた YAML は、1.x の Unity が実際に書く形（`references: version: 2`、`RefIds` の `rid`・`type: {class, ns, asm}`・`data`）と違っていても気づけない。Android の V-S4-4 は旧版で作って新版で読んだ。今の HEAD には旧い型があるので、**改名の前のコミットで Editor のスクリプトから作って保存した資産**を fixture にすれば、本物の旧版の形になる
  2. **書き換わり**: 読んだ資産が保存し直される（別の試しの `AssetDatabase.SaveAssets`、`ForceReserializeAssets`、Unity の版上げの再シリアライズ）と、fixture の型名が新しい名前に変わり、試しは中身を失ったまま通り続ける
  3. **置き場所**: `Tests/` はパッケージに含まれて利用者に配られる（`.npmignore` も `package.json` の `files` も無い）。holder の `ScriptableObject` は `NativeToolkit.Runtime.Tests`（`TestAssemblies` の制約つき）にしか無いので、git URL の利用者のプロジェクトでは、script の無い資産と、旧名の managed reference が取り込まれる。これで Console に警告やエラーが出るかは**未検証**（このレビューでは Unity を起動していない）。今の `Tests/` に `.asset` は 1 つも無く、前例も無い
- 直し: (1) fixture は改名の前のコミットで Editor から作る、と書く。(2) 試しの初めに、資産のテキストに旧い `ns:`・`class:` が残っていることを照らす（または、試しの中で一時フォルダーへ写してから読み、消す）。(3) パッケージの外（`Assets/` の Editor の試し）に置くか、試しの中で YAML を `Assets/` の一時フォルダーに書いて読み込み、終わりに消す形にする。holder は `ScriptableObject` の継承で、ファイル名とクラス名をそろえる、と書く

### R2-3（B）D-7 の「`Runtime/macOS` の外のソースに旧名が残っていない」は、範囲が狭く、しかも除外が無いので今の計画どおりでも落ちる

- 場所: 2 章 D-7（v1 のサブ R-5 の直し）
- 問題:
  1. **狭い**: 改名の中心の `Runtime/macOS` を丸ごと外している。そこには旧名のコメントや cref が残りうる（今 `MacDialogCApi.cs` 369・372 行の cref など）。v1 の R-5 は `[MovedFrom]` の行と D-11 の文言だけを除くよう求めた。`Assets/NativeToolkitMacHarness`・`Assets/Scripts`・`agent-rules` を含むかも書いていない（「ソース」が package の `.cs` だけなら含まない）
  2. **除外が無い**: 外側には、計画どおりでも旧名が残るものがある。D-11 で残す文言を照らす `Tests/Runtime/MacDialogCApiTests.cs` 145・154 行と `MacHarnessSteps.Dialog2.cs` 64 行（md-24）、D-7・D-10 の試し自身が持つ旧名の文字列、D-10 の fixture、項目 7 で直す `Documentation~/index*.md`（1291 行ほか）と docfx の `api/`
- 起きること: 書いたとおりに作ると試しが初回から落ち、実装者がその場で除外を足すことになる。外した `Runtime/macOS` の残りは捕まらない
- 直し: 範囲を `Packages/com.jonghyunkim.nativetoolkit/Runtime`（`Runtime/macOS` を含む）・`Tests`、`Assets/NativeToolkitMacHarness`、`Assets/Scripts`、`agent-rules` とし、除外を列挙する: `[MovedFrom(` の行、D-11 の文言（`"IconConfiguration ` で始まる文字列と `ToString()`）とそれを照らす 3 か所、旧名の一覧を持つ試しのファイル、D-10 の fixture、`Documentation~`（項目 7 へ）。識別子の境界は `common.md` 493 行のとおり（`MacIconConfiguration`・`IosNotificationContentPayload` を拾わない）

### R2-4（B）D-8 の目印の型は規則に反する。置き場所も決まっておらず、D-5 と食い違いうる

- 場所: 2 章 D-5・D-6・D-8
- 問題:
  1. `common.md` は「ファイル名と、その中の public / internal な型名には、対象プラットフォームを接頭辞で表す」（427 行）、名前空間は `Runtime.<Platform>.<Feature>` か `Runtime.Common`（418 行の表）、「共通ファイルを作らない」（412 行）と定める。`Runtime.Dialog.NamespaceAnchor`・`Runtime.Notification.NamespaceAnchor` はどれにも当たらない。D-6 は「既知の逸脱: Runtime 9 件」の表を消すが、代わりの 2 件の例外を書くと決めていない。このままだと次の設計レビューで逸脱として挙がるか、「接頭辞の無い internal の型は良い」と読まれる
  2. 目印のファイルの置き場所が無い。`Runtime/Dialog/`・`Runtime/Notification/` に置くなら、D-5 の「空になったフォルダーは `.meta` ごと消す」は当たらず（2 つのフォルダーは残る）、置かないなら、どこに置くか（`Runtime/Common/` は「プラットフォームをまたぐ共通」の場所で、名前空間が合わない）が要る。新しいファイルの `.meta` は新しい GUID になる
  3. 目印が将来 public にされないことを守る試しが無い（public にすると旧い名前空間に型が現れ、`Runtime.macOS.*` の外の公開 API になる）
- 直し: D-8 にファイルの置き場所（例: `Runtime/Dialog/DialogNamespaceAnchor.cs`・`Runtime/Notification/NotificationNamespaceAnchor.cs`。この 2 フォルダーは残すと D-5 に書く）を書き、D-6 で `common.md` の「既知の逸脱」を「旧い名前空間を残すための internal の目印 2 件（利用者の古い `using` のため。消すのは次の major）」に置き換えると決める。D-7 に「`Runtime.Dialog`・`Runtime.Notification` の型は internal の目印だけ」を足す

### R2-5（C）V-1b の命令は `--where` が無いと動かない

- 場所: 4 章 V-1b
- 問題: `scripts/verify_unity_mac.sh` は `--where vm|vm26` が無いと止まる（94 行 `--where vm|vm26 is required`）。`--build-only` は「layer 0 で止まり VM に触らない」（22 行）ので、v1 の R-8 の直しのとおり `--where vm --build-only` と書けば「VM は触らない」と両立する
- 直し: `verify_unity_mac.sh --where vm --build-only` にする

### R2-6（C）3 章が v2 で増えたものを含まない

- 場所: 3 章
- 問題: 3 章は v1 のまま。v2 で増えた目印の 2 ファイル（D-8）、`Assets/Scripts` の `using` の確かめのファイル（D-8）、D-10 の holder と fixture、D-6 の `agent-rules/workflows/design-feature/workflow.md`・`review-document/workflow.md`・`artifact/topics/os-prefix-violations/README.md`・`Runtime/iOS/Notification/IosNotificationPayloads.cs`、移し先の 3 ファイル名（`MacDialogTypes.cs`・`MacIconConfiguration.cs`・`MacNotificationContentPayloads.cs`）が無い。v1 の R-7 は D-6 と 3 章の両方に足すよう求めた
- 直し: 3 章に上を足す

### R2-7（C）v1 の C のうち 3 つが、直してもいないし、見送る理由も 0 章に無い

- 場所: 0 章、1 章 F-2・F-3、2 章 D-2・D-4
- 問題: (1) サブ R-11: D-4 の理由「`JsonUtility` と `MacNotificationJsonBuilder` の鍵」が残る（9 型を `JsonUtility` に渡すコードは無く、Builder は鍵を文字列で書く。`interval` は `"seconds"`）。(2) サブ R-12 (1)(2): F-3 の「`MacDialogManager` が使う」（直接は使わない）、F-2 の「`Assets/Scripts` のテスト」（MonoBehaviour）が残る。(3) サブ R-10 の後半: D-2 は Dialog の 2 型に `[Serializable]` が無いことに触れない（R2-1 の 1 と同じ根）
- 直し: 直すか、0 章に「見送り」と理由を書く

### R2-8（C）F-7 と 0 章の「どの OS の利用者の古い `using` も」は `Runtime.Dialog` には言い過ぎ

- 場所: 0 章の A1 の行、1 章 F-7、2 章 D-8
- 問題: `Runtime.Dialog` は今 `#if UNITY_STANDALONE_OSX || UNITY_EDITOR` の中（`DialogTypes.cs` 3 行）で、iOS・Android・Windows の Player には今も無い。「どの OS の Player にもある」のは `Runtime.Notification` だけ。壊れるのは「どの OS の利用者でも Editor で」が正しい。D-8 の `#if` の無い目印は、`Runtime.Dialog` をほかの OS の Player にも新しく出すことになる（害は無いが、意図として書くとよい）
- 直し: F-7 を「`Runtime.Notification` はどの OS の Player にもあり、`Runtime.Dialog` は macOS の Player と Editor にある。どちらも Editor ではどの OS の利用者にも見える」に直す

## 数

| 分類 | 件数 | 番号 |
|---|---|---|
| A1 | 0 | |
| A2 | 0 | |
| B | 4 | R2-1〜R2-4 |
| C | 4 | R2-5〜R2-8 |
| 計 | 8 | |

v1 の A1（サブ R-1・R-2、Codex C-1）と A2（サブ R-3）は、すべて v2 で直った。
