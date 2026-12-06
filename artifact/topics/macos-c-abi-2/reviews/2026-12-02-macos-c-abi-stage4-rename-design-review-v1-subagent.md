# macOS の接頭辞の無い 9 型の改名の設計 v1 のレビュー（サブエージェント）

- 対象: `artifact/topics/macos-c-abi-2/designs/2026-12-02-macos-c-abi-stage4-rename-design-v1.md`
- 照らしたもの: 今のコード（`feature/UNT-15`、`9a04b33`）、`agent-rules/coding-rules/common.md`（「既知の逸脱」と `[MovedFrom]` の節、423・477〜506 行）、`agent-rules/index.md`、Android の段 4 の設計 v8（2.3）、iOS の段 4 の計画 v1 と `artifact/ios/notification/designs/2026-11-21-ios-notification-payloads-design-v2.md`（D-1・D-3・D-7）、`Runtime/iOS/Notification/IosNotificationPayloads.cs`、`docs/latest/notification.md`（1.14.0）
- 分類: A1 = 利用者かビルドを、設計が意図しない形で壊す／A2 = 同じことが起きにくい道で起きる／B = 大事な抜け／C = 書き方

## 確かめて問題が無かったこと

- 9 型の名前（単語の境界）を `Packages/` と `Assets/` の全ファイルで探した。`.unity`・`.prefab`・`.asset` に 9 型をシリアライズしたものは無い（`[SerializeReference]` もリポジトリに無い）。出るのは `.cs`、`Documentation~`（`index*.md` と docfx の `api/`・`site/`）、`Plugins/macOS` の `.swiftinterface`（native の型名で無関係）だけ
- F-1 の `DialogButtonsWrapper` と F-5 の `LocationTriggerPayload` は、確かに定義（と docs）だけ
- asmdef: 9 型も移し先も `NativeToolkit.Runtime` の中なので、`sourceAssembly` を渡さないのは正しい。`NativeToolkit.Runtime.Tests` は Editor だけ、ハーネスは `NativeToolkit.Runtime` を参照しており、境界の問題は無い
- D-2 の第 1 引数 `false` は `common.md` 489 行と Android の 37 型（`AndroidSharePayloads.cs` ほか）に合う

## 指摘

### R-1（A1）`NotificationAttachmentPayload` は「定義だけ」ではない。D-3 と D-4 をそのまま行うとコンパイルできない

- 場所: 1 章 F-5、2 章 D-3・D-4
- 問題: `Runtime/Notification/NotificationPayloads.cs` の `NotificationContentPayload` に `public NotificationAttachmentPayload[] attachments = Array.Empty<NotificationAttachmentPayload>();` がある（と、`NotificationAttachmentPayload` の要約の `<see cref="NotificationContentPayload.attachments"/>`）。D-3 で型を消し、D-4 で「欄の名前は変えない」とすると、`MacNotificationContentPayload.attachments` の型が無くなる。設計は `attachments` の欄をどうするかを決めていない
- 起きること: 実装の時点で CS0246。実装者がその場で欄を消すか型を残すかを決めることになり、移行ガイド（5 章）にも D-7 の試しにも載らない。欄を消すなら、`attachments` に値を入れていた利用者のコードがコンパイルエラーになる（macOS では元から使われない値）
- 直し: D-3 に「`MacNotificationContentPayload` から `attachments` を消す」と書き、5 章の移行ガイドに足し、D-7 で欄が無いことを確かめる。あわせて、同じ理由（使えないものを新しい名前で出し続けない）が当てはまる、`MacNotificationJsonBuilder.BuildContentJson` が読まない 6 欄（`sound`・`interruptionLevel`・`threadIdentifier`・`targetContentIdentifier`・`relevanceScore`・`filterCriteria`。`NotificationPayloads.cs` の冒頭のコメントと `MacNotificationJsonBuilder.cs` 23〜36 行）を残すか消すかも、理由を添えて決める

### R-2（A1）名前空間 `Runtime.Dialog` と `Runtime.Notification` が無くなり、その `using` がすべて組めなくなる。macOS を使わない利用者も壊れる

- 場所: 2 章 D-1・D-5、3 章、5 章
- 問題: `namespace JonghyunKim.NativeToolkit.Runtime.Dialog` を宣言しているのは `DialogTypes.cs` だけ、`Runtime.Notification` は `NotificationPayloads.cs` だけ（全リポジトリで確かめた）。消すと両方の名前空間が無くなり、`using JonghyunKim.NativeToolkit.Runtime.Dialog;` と `using JonghyunKim.NativeToolkit.Runtime.Notification;` が CS0246 になる。設計はこれに触れていない
  - リポジトリの中: `Runtime/macOS/Dialog/MacDialogManager.cs:16`・`MacDialogCApi.cs:10`、`Runtime/macOS/Notification/MacNotificationJsonBuilder.cs:8`、2 つのサンプル（`MacDialogManagerExampleController.cs:9`・`MacNotificationManagerExampleController.cs:5`）、ハーネスの `MacHarnessSteps.cs:8-9`・`MacHarnessSteps.Dialog.cs:10`・`MacHarnessSteps.Dialog2.cs:8`・**`MacHarnessSteps.Share.cs:9`**（9 型を使っていないので、型名で置き換えると漏れる）、`Tests/Runtime/MacDialogCApiTests.cs:14`・`MacNotificationTests.cs:4`、`Assets/Scripts/.../MacDialogManagerTest.cs:7`（`#if UNITY_STANDALONE_OSX && !UNITY_EDITOR` の中なので Editor では気づけない）
  - 利用者: `NotificationPayloads.cs` には `#if` が無いので、`Runtime.Notification` は今どの OS の Player にもある。Android（段 3-0 で名前空間が動いた）や iOS（1.14.0）の利用者が古い `using JonghyunKim.NativeToolkit.Runtime.Notification;` を残していても今は組める。1.14.0 のマニュアル（`docs/latest/notification.md` 792 行）は「macOS のコードでは古い行を残す」と案内しており、iOS と macOS で共有するファイルには残っているはず
- 起きること: 更新した途端、macOS を使わない Android・iOS・Windows の利用者のプロジェクトでも、Editor でコンパイルエラーになる。5 章は macOS の移行ガイドだけを宛先にしており、ほかの OS のページや CHANGELOG に載らない
- 直し: (1) 3 章に「2 つの名前空間が無くなるので、上の `using` を消す」と書き、ファイルを列挙する。(2) 5 章に「`JonghyunKim.NativeToolkit.Runtime.Dialog` と `JonghyunKim.NativeToolkit.Runtime.Notification` は無くなった。この `using` を消す」を、macOS だけでなく全 OS に効く破壊的変更として（CHANGELOG と各 OS の Notification のページに）送る。(3) 名前空間を残す案（internal な型を 1 つ置く）を採るなら、それで外のアセンブリの `using` が組めることを実測してから

### R-3（A2）`#if` を決めていない。Editor では組めて、iOS・Android・Windows の Player でだけ組めなくなる道がある

- 場所: 2 章 D-1
- 問題: `Runtime/Common/IconConfiguration.cs` と `Runtime/Notification/NotificationPayloads.cs` には `#if` が無く、どの OS でも組まれる。移し先の `MacNotificationPayloads.cs` は `#if UNITY_STANDALONE_OSX || UNITY_EDITOR` で囲まれている。新しい `MacIconConfiguration.cs` の `#if` は書かれていない。iOS の同じ作業は「`#if` は付けない」（payloads 設計 v2 の D-1）と決め、D-7 で「後で macOS の型に `#if` を付けるか改名したときに、iOS の Player でだけ組めなくなる（Editor では気づけない）」と警告している
- 起きること: `IconConfiguration`（`Runtime.Common` にあり、共通に見える）や通知の payload を、`#if` の無い共有のスクリプト（設定の `ScriptableObject`、iOS と macOS の値を両方持つクラス。1.14.0 のマニュアルは「両方の Builder に渡していた人は値を 2 つ作る」と案内した）で持っている利用者が新しい名前に直すと、Editor では組めて、iOS・Android・Windows の Player のビルドで初めて CS0246 になる
- 直し: D-1 に `#if` を明記する。推すのは、`[Serializable]` のデータの 4 型（`MacIconConfiguration` と通知の 3 型）を `#if` の無いファイルに置くこと（`IosNotificationPayloads.cs`・`MacSharePayloads.cs` と同じ）。通知の 3 型は、`#if` のある `MacNotificationPayloads.cs` に足さず別のファイルにするか、そのファイルの `#if` を外す（`MacNotificationCategoryPayload` も同じ扱いになる）。囲むなら、そのことを移行ガイドに書き、V-1 に「`#if` の無い利用者の形のスクリプトが、iOS・Android・Windows の Profile で組めなくなる」ことを確かめる行を足す

### R-4（B）D-7 の「`Runtime.macOS.*` の public な型がすべて `Mac` で始まる」は、入れ子の型で落ちる

- 場所: 2 章 D-7
- 問題: `MacDialogManager` には public な入れ子の delegate が 6 つある（`DialogCallback`・`FileDialogCallback`・`MultiFileDialogCallback`・`FolderDialogCallback`・`MultiFolderDialogCallback`・`SaveFileDialogCallback`。`MacDialogManager.cs` 154〜190 行）。改名の後は `MacDialogOptions.AlertStyle` と `MacIconConfiguration.IconType`・`RenderingMode`・`Weight`・`Scale` も入る。`Type.IsVisible` や `GetExportedTypes()` で集めると、どれも `Mac` で始まらず落ちる
- 直し: 「入れ子でない public な型（`!t.IsNested && t.IsPublic`）」と書く。集め方は `MacCApiDeclarationTests.cs` 245 行の形（`GetTypes()` と名前空間の前方一致）にそろえる。`[MovedFrom]` の確かめは、`CustomAttributeData` の `ConstructorArguments`（`autoUpdateAPI` が `false`、`sourceNamespace`、`sourceAssembly` が null、`sourceClassName`）で読む、と書く

### R-5（B）旧名の残りの検査が無い

- 場所: 4 章
- 問題: `common.md` 493 行は「改名の後は、旧名が残っていないかを、識別子の境界（後ろに `_` が続く場合も含む）で検査する」と定めている。Android は 3.4 で範囲と除外を決めて行った。この設計の 4 章には無い（D-7 は型の有無だけで、コメント・cref・文字列・`agent-rules` の残りを捕まえない）
- 直し: V を 1 行足す。範囲は `Packages/com.jonghyunkim.nativetoolkit/Runtime`・`Tests`、`Assets/NativeToolkitMacHarness`、`Assets/Scripts`、`agent-rules`。除外は `[MovedFrom]` の行、R-6 で残すと決めた文言、版の付いた `docs/1.x`

### R-6（B）利用者に返す文言に `IconConfiguration` が入っている。変えるかどうかが決まっていない

- 場所: 2 章、3 章
- 問題: `MacDialogCApi.cs` の C# の確かめ（「1.x's messages」とコメントにある）が返す文言に型名が入っている: 272 行 `IconSizeInvalid`、275 行 `IconUndefined`、294〜310 行の 7 つ（`"IconConfiguration of type SystemSymbol requires a non-empty value."` ほか）。`IconConfiguration.ToString()` も `"IconConfiguration(type=…"` を返す。これらは `MacDialogCApiTests.cs:145` とハーネスの `MacHarnessSteps.Dialog2.cs:64`（md-24 の期待値）、`artifact/macos/dialog` の VM の試しの計画 v4 が照らしている
- 起きること: 単語の境界で機械的に置き換えると、利用者が受け取る `errorMessage` が黙って変わり、md-24 が VM の回で初めて落ちる。置き換えなければ R-5 の検査に引っかかる
- 直し: 「1.x の文言のまま残す」（推す。コメントの方針どおり）か「変える」かを D-4 の隣に決め、残すなら R-5 の除外に入れ、変えるなら上の照らし先と移行ガイドを並べる

### R-7（B）D-6 で直す規則・記録の範囲が狭い

- 場所: 2 章 D-6、3 章
- 問題: 表（`common.md` 479〜483 行）のほかにも、段 4 の後で事実と合わなくなる記述がある
  - `common.md` 423 行（「接頭辞の無い `DialogButton`・… は段 4 の改名まで今の場所に残す」）、485 行、504〜506 行の箇条書き
  - `agent-rules/workflows/design-feature/workflow.md` 52 行（`Common/` の例に `IconConfiguration` を挙げる）
  - `agent-rules/workflows/review-document/workflow.md` 46 行（「既知の逸脱 9 件」）
  - `artifact/topics/os-prefix-violations/README.md` の進捗（「残りは Runtime 9 件」）
  - `Runtime/iOS/Notification/IosNotificationPayloads.cs` 72〜75 行のコメント（「which stay in … Runtime.Notification for macOS. No [MovedFrom]: the old types remain.」）
- 直し: D-6 と 3 章に上を足す

### R-8（B）V-1 では、サンプルと `Assets/Scripts` の中の使い道が 1 つも組まれない

- 場所: 4 章 V-1・V-2
- 問題: 2 つのサンプルと `Assets/Scripts/.../MacDialogManagerTest.cs` は、9 型を `#if UNITY_STANDALONE_OSX && !UNITY_EDITOR` の中でだけ使う（`MacDialogManagerExampleController.cs` 173〜197 行、`MacNotificationManagerExampleController.cs` 246〜465 行ほか、`MacDialogManagerTest.cs` 5〜9・39〜63 行）。ハーネスの `MacHarnessSteps.Dialog2.cs` などは `NTK_MAC_CABI_2_*` の中で、この define は `MacHarnessBuild.cs` 99 行の書き出しでだけ付く。V-1（Editor）はこれらを組まず、V-2 の VM の回で初めて組まれる
- 直し: V-1 と V-2 の間に「macOS の Player の書き出し（`scripts/verify_unity_mac.sh --where vm --build-only`。VM には触らない）で組める」を足し、コミットの前に通す

### R-9（B）旧名の `[SerializeReference]` のデータの行き先を変えることが、iOS の側に書かれない

- 場所: 2 章 D-2、5 章
- 問題: 1.14.0 のマニュアル（`docs/latest/notification.md` 794〜795 行）は、iOS の 5 型に `[MovedFrom]` が無く「旧い型は macOS 用に残る」と案内した。D-2 で `MacNotificationContentPayload` などが旧名を名乗ると、iOS で使っていたか macOS で使っていたかに関わらず、旧名で保存したデータは `Mac*` の型として読まれる（R-3 で `#if` を付けると、iOS の Player ではその型が無い）。iOS の payloads 設計 v2 の D-3 (3) はこの選び方を見越していたが、この設計は書いていない
- 直し: D-2 に「旧名は macOS の型が名乗る（iOS の型は名乗らない）」と理由を添えて書き、5 章に、iOS のページにも送る 1 行として足す

### R-10（C）D-2 の理由が `common.md` と合わない

- 場所: 2 章 D-2
- 問題: 「Unity の API の更新の手がかりを残す」とあるが、`common.md` 491 行のとおり API Updater はこのパッケージの `[MovedFrom]` を使わない。効くのは `[SerializeReference]` のデータだけ（492 行）。また `DialogButton`・`DialogOptions` は `[Serializable]` が無いので、`[SerializeReference]` で持てず、この 2 型の `[MovedFrom]` は記録の意味しか無い
- 直し: 理由を「`[SerializeReference]` で旧名のまま保存したデータを新しい型に移す（`[Serializable]` の 4 型）。ほかの 2 型は旧名の記録として付ける」に直す

### R-11（C）D-4 の理由の「`JsonUtility` と `MacNotificationJsonBuilder` の鍵」は事実と違う

- 場所: 2 章 D-4
- 問題: 9 型を `JsonUtility` に渡すコードは無い（`Runtime/macOS`・`Runtime/UI/macOS`・ハーネスで確かめた）。`MacNotificationJsonBuilder` は鍵を文字列で書く（`interval` の欄を `"seconds"` で書く。43〜55 行）ので、欄の名前は JSON の鍵を決めない
- 直し: 理由を「利用者のコードのオブジェクト初期化子と名前付き引数、Unity がシリアライズする欄（`[Serializable]` の型）を壊さない」にする

### R-12（C）1 章の事実の細部

- 場所: 1 章 F-2・F-3、5 章
- 問題: (1) F-3 の「`MacDialogManager` が使う」: `MacDialogManager.cs` は `IconConfiguration` を直接使わない（200・204 行は `DialogButton`・`DialogOptions` だけ。`DialogOptions.icon` を通して届く）。(2) F-2 の「`Assets/Scripts` のテスト」は MonoBehaviour（`MacDialogManagerTest`）で、テストではない。(3) docs の使い道が表に無い: `Documentation~/index.md`・`index.ja.md`・`index.ko.md`（各 25 行）、`docs/latest` の `dialog*.md`・`notification*.md`（3 言語）のコード例、docfx の `Documentation~/api`
- 直し: (1)(2) を直し、(3) を項目 7（マニュアル）に送るものとして 5 章に足す

### R-13（C）D-5 で消すものにフォルダーの `.meta` を明記する

- 場所: 2 章 D-5
- 問題: git が追っているのは `Runtime/Dialog.meta` と `Runtime/Notification.meta`。「空のフォルダーも消す」だけでは、フォルダーの `.meta` が残りやすい。`Runtime/Common/` は `UnityMainThreadDispatcher.cs` が残るので消さない
- 直し: 消すものに 2 つのフォルダーの `.meta` を書き、`Runtime/Common/` は残すと書く

## 数

| 分類 | 件数 | 番号 |
|---|---|---|
| A1 | 2 | R-1、R-2 |
| A2 | 1 | R-3 |
| B | 6 | R-4〜R-9 |
| C | 4 | R-10〜R-13 |
| 計 | 13 | |
