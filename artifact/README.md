# artifact/ の見取り図

設計・検討文書の置き場。**機能か、横断かで分ける。**

| ディレクトリ | 対象 | 作り方 |
|---|---|---|
| `<os>/<feature>/` | OS 機能の開発（`<os>` は android / ios / macos / windows、`<feature>` は clipboard / dialog / notification / share） | `agent-rules/workflows/` のワークフローが出力する |
| `topics/<topic>/` | 機能単位でない課題（横断・移行・検証債務など） | 手動で作成する。ワークフローは使わない |

**どちらか迷ったら、影響が 1 機能に閉じるかで決める。**
閉じるなら `<os>/<feature>/`、複数機能や全プラットフォームにまたがるなら `topics/`。

---

## <os>/<feature>/

ワークフローが出力する文書の置き場。

| ディレクトリ | 中身 | 命名 |
|---|---|---|
| `designs/` | 機能設計・サンプルシーン計画。`design-feature` / `design-sample-scene` が出力。旧形式の実装計画（macOS Notification のみ、元は `plans/`）もここに置く | `YYYY-MM-DD-<os>-<feature>[-sample-scene]-design-vN.md`（旧形式は `...-plan-vN.md`） |
| `results/` | 実装結果・実機確認結果。`implement-*` / 手動確認が出力 | `YYYY-MM-DD-<os>-<feature>-<工程>-result-vN.md` |
| `reviews/` | 設計・実装のレビュー記録。`review-*` が出力 | `YYYY-MM-DD-<os>-<feature>-<対象>-review-vN.md` |
| `results/logs/` | 実機確認の生ログ。結果文書の主張の裏付け | `YYYY-MM-DD-<os>-<feature>-verify-manual-sessionN.log` |
| `issues/` | **その機能に閉じる未対応課題。** 手動で作成する | `<slug>.md`（kebab-case） |

**`vN` は上書きしない。** 同名があれば増やす。
古い版を消さないのは、レビューで何が指摘されて何が変わったかを追うため。

**OS ごとにディレクトリを分ける**（2026-09-29 から。それまでは `features/<feature>/` の下に全 OS を置き、OS はファイル名で区別していた）。コードの `Runtime/<Platform>/<Feature>` と同じ並びにし、文書が「機能 × OS × 版」で増えても 1 つのディレクトリが 1 つの OS の 1 つの機能に収まるようにした。
`<os>` は小文字（android / ios / macos / windows）。**ファイル名にも OS を残す**（名前だけで引用されたときにも分かるように）。
native-toolkit の artifact も同じ形（2026-09-29、`feature/NTKIT-16` の `089d8325` / `c7a1b54e`）。違いは、native-toolkit では `plans/` が現役の種類として残ること。この repo の文書が引用する native-toolkit のパスも新しい形に直した。
ワークフローの手順のうち、**候補を探す手順は OS を選ぶ前に走るので `artifact/*/<feature>/<種類>/`（全 OS）を探し、保存する手順は `artifact/<os>/<feature>/<種類>/` に書く**

### 機能ごとの未対応課題

| 課題 | 機能 | 進捗 |
|---|---|---|
| [unreachable-notification-apis](windows/notification/issues/unreachable-notification-apis.md) | windows / notification | 対応済み（2026-09-27）。3 API は非パッケージで 8 を返すことを 1.x と 2.0.0 の実機で確かめ、XML コメントに書いた |
| [audio-src-is-ignored](windows/notification/issues/audio-src-is-ignored.md) | windows / notification | 未着手。通知の `Audio.Src` は JSON に出るが、ネイティブが読まない（1.x から） |
| [shutdown-drain-budget-under-load](windows/clipboard/issues/shutdown-drain-budget-under-load.md) | windows / clipboard | 未着手（マニュアルに記載のみ）。PC が重いと終了が上限を超え、Manager が `ShuttingDown` のまま戻らない。やり直せば戻る |

---

## topics/

機能単位でない課題の置き場。

- 各トピックは `topics/<topic>/README.md` を必ず持つ。課題の内容・状態・対応方針はここに書く
- `plans/` `designs/` `results/` `reviews/` は必要になったものだけ作る
- ディレクトリ名は kebab-case

### トピック一覧

1 行 1 トピック。詳細は各 README に書き、ここには要約だけを置く。

| トピック | 分類 | 状態 | 最終更新 | 概要 |
|---|---|---|---|---|
| [os-prefix-violations](topics/os-prefix-violations/README.md) | 命名規則 | 完了 | 2026-12-02 | OS 接頭辞ルールの逸脱。改名は `public` の破壊的変更。案 0 完了。案 1 は Android の 37 型を改名済み（Android の C ABI 移行の段 4、`[MovedFrom]` 付き）。**iOS の分は済み**（`fd4e30a`。iOS は自分の 5 型 `IosNotificationContentPayload` などに替えた。旧い 5 型は macOS 用に残り、macOS の移行で改名する）。**macOS の分も済み**（macOS の C ABI 移行の段 4、`3bce213`。`Mac` を付けた 7 型、`[MovedFrom]` 付き）。すべて解消 |
| [event-subscriber-isolation](topics/event-subscriber-isolation/README.md) | 契約 | 一部対応 | 2026-09-08 | 共通イベントの購読者が互いから隔離されていない。1 人の例外が後続を止める。**Windows 完了**、Android / iOS / macOS 未着手 |
| [device-verification-records](topics/device-verification-records/README.md) | ドキュメント | 一部対応 | 2026-09-10 | 実機確認済みなのに結果文書が「未実施」のまま。**9 文書**。注記のみ入れた段階 |
| [cross-platform-testing](topics/cross-platform-testing/README.md) | テスト債務 | 一部対応 | 2026-10-03 | テスト方針（`testing.md`）の策定記録と、Windows の層 2b / 3 の導入の記録（検証を流すときの前提を含む）。Android / iOS / macOS は未導入 |
| [windows-c-abi-2](topics/windows-c-abi-2/README.md) | 移行 | 完了 | 2026-10-03 | Windows の C ABI が 1.x から 2.0.0 に置き換わる。P/Invoke 47 本と JSON 依存層の書き直し。**3 機能とも移行済み**、1.x の DLL は同梱物から消えた。Mono と IL2CPP の Player テストが通る |
| [dispatcher-runs-under-lock](topics/dispatcher-runs-under-lock/README.md) | 契約 | 未着手 | 2026-10-11 | `UnityMainThreadDispatcher` がロックを持ったまま購読者の処理を走らせ、ネイティブのコールバックのスレッドを待たせる。Android の C ABI の受け口は使わずに避けた |
| [android-c-abi-2](topics/android-c-abi-2/README.md) | 移行 | 完了 | 2026-10-18 | Android の下の層が native-toolkit の C ABI 2.0.0（`libntk.so`）に置き換わる。**4 機能とも移行済み（段 3）**。段 4 で 1.x の AAR を外し、使われなくなった Share・Clipboard の JSON ビルダーを消し、接頭辞の無い 37 型を改名した（`[MovedFrom]` 付き）。マニュアルの版 1.13.0 も書いた。native-toolkit のタグ 1.13.0 が打たれ、**1.13.0 をリリースした（2026-10-18、タグ `1.13.0` = `19bd3da`）** |
| [windows-version-meta](topics/windows-version-meta/README.md) | 同梱物 | 未着手 | 2026-10-18 | `Plugins/Windows/VERSION.txt.meta` が `.gitignore` で除外されていて、リポジトリに無い（Android の `VERSION.txt.meta` はある）。git URL で入れたときに警告が出るかは要確認 |
| [ios-c-abi-2](topics/ios-c-abi-2/README.md) | 移行 | 完了 | 2026-11-22 | **完了。1.14.0 をリリースした（2026-11-22、タグ `1.14.0` = `21ef5b1`）。持ち越すものは README の 5 章**。以下は 2026-11-14 の時点の要約: iOS の下の層が native-toolkit の C ABI 2.0.0（`dist/1.14.0/ios`）に置き換わる（2c）。4 機能を一度に切り替える。移す前の基準を取り、進め方を設計書 v4 で決めた（Android とほぼ同じ方針）。**段 1（スパイク）が済み、2.0.0 がシミュレーターと実機で動いた。Embed は `PluginImporter` で Unity にさせ、口は `.mm` だけを足す。段 2 の Player のテストと UI の自動化の仕組みを設計し、作った（`scripts/verify_unity_ios.sh`、`scripts/test_ios_ui.sh`）。1.x のまま、シミュレーターで Player のテスト 4 件と UI のテスト 4 件が通った（段 2 の残りは実機）**。**途中で、git の URL で入れた利用者の環境で `NativeToolkit.Editor` が組まれない不具合（1.13.0 から）と、iOS のメニューの道の不具合（1.x から）を見つけて直した**（6.2。macOS のメニューは残る） |
| [ios-c-abi-handoff](topics/ios-c-abi-handoff/README.md) | 移行の事前調査 | 進行中 | 2026-10-31 | native-toolkit の iOS C ABI の雛形を、本物の Unity 6000.4.2f1 と実機（iPhone XS）で確かめる申し送り。**1 回目・2 回目（U-1〜U-10）とも完了**、native-toolkit に返した。Unity の通知パッケージは転送せず delegate を上書きするので、共存には条件がある（U-4）。本体の移行（2c）ではない |
| [macos-c-abi-handoff](topics/macos-c-abi-handoff/README.md) | 移行の事前対応 | 完了 | 2026-11-23 | native-toolkit の macOS C ABI（NTKIT-19）の依頼で、macOS のビルド処理を直した。`Plugins/macOS/VERSION.txt` で版を固定し、3 か所を完全一致にし、`-debug` が無いときは release を使う。**git の URL で入れると Package Manager が framework の symlink を落とす**ので、書き出しで作り直す。1.3.0 の `.app` が `codesign --verify --strict` を通らなかったのも、これで直った。本体の移行（2c）ではない。**段階 1a-9（本物の Unity の書き出しで雛形の C ABI を確かめる。M-1〜M-12）も済み**: install は `PlayerMain` の前で間に合い通知のコールドスタートが届く、IL2CPP は `GameAssembly` にもリンクが要る、Mono の Hardened Runtime は `allow-jit` が要る |
| [macos-c-abi-2](topics/macos-c-abi-2/README.md) | 移行 | 完了 | 2026-12-06 | **完了。1.15.0 をリリースした（2026-12-06、タグ `1.15.0` = `f9800ea`。native-toolkit のタグ `1.15.0` = `4eca7e3f` に対してリリースの照合が通った）**。macOS の下の層が native-toolkit の C ABI 2.0.0（`MacLibraryCApi`、104 関数）に置き換わった。ブリッジの 44 関数と JSON を P/Invoke に書き直し、4 機能を一度に切り替えた。VM のテストの仕組み（`scripts/verify_unity_mac.sh`、15・26 × Mono・IL2CPP、x86_64、Hardened Runtime、git の URL の形）で期待の全文と照らした。段 4 で 1.x のライブラリと Configure Xcode Project を外し、Share・Clipboard の JSON ビルダーを消し、接頭辞の無い 7 型に `Mac` を付けた（`[MovedFrom]` 付き）。旧い名前空間は残さない（利用者の判断）。持ち越すものは README の「次にすること」の 1 |
| [godot-expansion](topics/godot-expansion/README.md) | 展開方針 | 未着手 | 2026-12-08 | Godot への展開は、Clipboard の完成後に需要を見て決める（2026-07-24 の決定）。Windows の Share は優先度を下げる。2 つ目のバインディングを足すと、[cross-platform-api](topics/cross-platform-api/README.md) の見直しの条件に関わる |
| [cross-platform-api](topics/cross-platform-api/README.md) | API の設計方針 | 企画中 | 2026-12-10 | 4 OS 共通の API は、native-toolkit の共通の C ABI ではなくバインディング（Unity C#）に、OS ごとの Manager へ振り分けるだけの薄いファサードとして置く（2026-12-08 の決定）。見直すのはバインディングが 3 つ以上になったときか、ファサードが振り分けでなくなったとき。動機・最初の範囲・「共通ファイルを作らない」との折り合いは未決。ファイルのダイアログは iOS と Android に無い |

状態の語彙: 未着手 / 企画中 / 設計済 / 進行中 / 一部対応 / 完了

**トピックを新設したら、この表に 1 行足すこと。**
かつて課題ファイルが `artifact/` 直下に置かれていた頃は、関連する規則や設計書からしか
参照されておらず、その領域を触る人以外には存在が見えていなかった。

### 課題文書の体裁

`topics/<topic>/README.md` と `<os>/<feature>/issues/<slug>.md` に共通:

```
# <一行で問題そのもの>

- 記録日: YYYY-MM-DD
- 分類: 横断課題 / <機能> 固有
- 発見経緯: どの作業のどの局面で出たか
- 対応方針: なぜ今やらないか
- 進捗: 未着手 / 一部完了（どこまで）
```

### ここに書かないもの

| 書かないもの | 書く場所 |
|---|---|
| 機能開発のタスク | `<os>/<feature>/` の設計書とチケット |
| 作業ごとの進捗 | 各トピックの README、または `results/` |
| 件数・診断数などの実測値 | 各トピックの README（生成ファイルがあればそちら） |

---

## 設計書の機械照合

設計書は保存直後に照合をかける（`design-feature` / `design-sample-scene` の必須ステップ）。

```
python3 scripts/check_design_consistency.py <対象ファイル>
```

**Windows で `python3` が Microsoft Store のエイリアスに解決されることがある。**
コードを実行せず終了するため、検査が走らないまま成功に見える。
`python3 -c "print(1)"` が `1` を出さない環境では `python` を使う。

- `FAIL` が 1 件でもある間は次の工程へ進まない
- `SKIP` は合格ではない。「その検査の対象が文書に存在しない」意味であり、
  本来あるべき節が欠けていないかを確認する
