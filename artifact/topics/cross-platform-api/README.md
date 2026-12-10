# 4 OS 共通の API を、どの層に置くか

- 記録日: 2026-12-08
- 分類: 横断課題（API の設計方針）
- 状態: **企画中**
- 最終更新: 2026-12-10
- 発見経緯: native-toolkit のセッション（native-toolkit-00）で、利用者と「4 OS 共通の API をどこに置くか」を議論した（2026-12-08）。利用者の依頼で、native-toolkit-00 がこの repo への記録を申し送った
- 対応方針: **置き場所は決めた（バインディング = Unity C#）。** 動機・最初の範囲・既存の規則との折り合いはまだ決めていない（4 章）。決まるまでコードは作らず、規則も変えない（5 章）
- 進捗: 未着手（方針だけ決定）

---

## 1. 決めたこと（2026-12-08、利用者の決定）

- **共通の API はバインディング（Unity C#）に作る。** native-toolkit に共通の C ABI は作らない
- OS ごとの API（`Runtime/<OS>/<Feature>/`、OS 接頭辞の付いた型）は今のまま残す。その上に薄い共通のファサードを置き、OS ごとの Manager に振り分けるだけにする。**ファサードは機能のロジックを持たない**
- 共通にするのは、**全 OS にあって意味が同じ操作だけ。** 候補は、クリップボードのテキストの読み書き、OK / Cancel のアラート、ファイルを開く・保存するダイアログ、基本的な通知。OS に固有の機能は OS ごとの API に残す
- 結果はコールバック（または Task）にそろえる。同期で返す OS との違いはファサードが吸収する

native-toolkit の側では、`agent-rules/coding-rules/common.md` に短い規則を足す（native-toolkit-00 の担当）。内容は「OS をまたぐ共通の C ABI は作らない。共通の API はバインディングに置く。理由と見直しの条件は unity-native-plugin の cross-platform-api トピックにある」。**このトピックの名前（`cross-platform-api`）は、その規則から参照されるので変えない。**

## 2. native-toolkit ではなくバインディングに置く理由（長期の見方）

- **どのバインディングも、エンジンに合わせた包みはどのみち要る**（C# の Task やイベント、Godot のシグナル）。ネイティブに共通の C ABI を作っても、省けるのは OS ごとの振り分けだけで、それは薄い
- **共通の ABI は 4 OS の版を縛る。** 今は OS ごとに、C ABI を別々の製品リリースで 2.0.0 に移した（Windows 1.12.0、Android 1.13.0、iOS 1.14.0、macOS 1.15.0。`windows-c-abi-2` / `android-c-abi-2` / `ios-c-abi-2` / `macos-c-abi-2`）
- **ネイティブを直接使う利用者は得をしない。** Windows の C++ アプリや iOS の Swift アプリは、1 つの OS しか狙わない
- **共通の ABI は、いちばん狭い共通の意味に引き下げられる。** バインディングなら、共通のファサードと OS ごとの API を並べて置ける

## 3. 見直す条件（共通の層を native-toolkit へ寄せる）

次のどちらかになったら見直す。

- バインディングが **3 つ以上**になった
- ファサードが**ただの振り分けでなくなった**（OS に無い振る舞いをまねる、エラーの対応づけが重くなる など）

Godot など 2 つ目のバインディングを足すかは [godot-expansion](../godot-expansion/README.md) で決める。そちらが動いたら、この条件を照らし直す。

**AI エージェント向けの CLI / MCP（Windows と macOS のデスクトップ）も、バインディングの候補になった**（2026-12-10 に記録。まだ企画中。native-toolkit の `artifact/topics/agent-interface/README.md` で追う）。Godot と合わせると 3 つになり、上の条件に当たる。

### 共通の仕様書

後から来るバインディングがずれないように、共通の API は**コードだけでなく仕様として**書く。

- 共通にする操作の一覧
- 意味の約束（結果はちょうど 1 回届く、どのスレッドに届く）
- エラーの種類と、各 OS のエラーをどれに対応づけるか
- 共通のテストケース

当面はこのトピックか、その設計書に置く。**Godot への展開が決まったら、native-toolkit の `artifact/` へ移す。**

意味の約束は、既にあるトピックと関わる。購読者どうしの隔離は [event-subscriber-isolation](../event-subscriber-isolation/README.md)、メインスレッドへの運び方は [dispatcher-runs-under-lock](../dispatcher-runs-under-lock/README.md)。

## 4. まだ決めていないこと

1. **動機。** 利用者からの要望（`#if` を書きたくない）、パッケージの位置づけ（「クロスプラットフォーム」と名乗る）、Godot への備え。どれかによって、置く層が変わりうる
2. **最初の範囲。** native-toolkit-00 の推奨は、クリップボードのテキストの読み書きとアラートのダイアログ。どちらも 4 OS でほぼ同じ意味なので、最初の一歩を小さくできる
3. **「共通ファイルを作らない」との折り合い。** `agent-rules/coding-rules/common.md` の「命名: OS 接頭辞と、共通ファイルを作らない方針」（410〜454 行あたり）は、`Runtime/` に接頭辞の無い共通ファイルを作らないとし、例外の `Runtime/Common/` も「機能ロジックではなく横断インフラ」に限っている。案の 1 つは、新しい `Runtime/CrossPlatform/` を作り、その中のファイルは OS ごとの Manager への振り分けだけにすること
4. **ファイルのダイアログを候補に残すか。** 下の 4.1 のとおり、今は Windows と macOS にしかない

### 4.1 今の API の事実（2026-12-08、develop の `ac46e9c` で確かめた）

1 章の候補を、今の Manager の公開メソッドと照らした。

| 候補 | Windows | macOS | iOS | Android |
|---|---|---|---|---|
| クリップボードのテキストを読む | `PastePlainText` は**結果を同期で返す**（`onResult` も呼ぶ） | `Read` はコールバック | `Read` はコールバック | `Read()` は**同期**（`ClipboardOperationCompleted` を出さない） |
| クリップボードにテキストを書く | `CopyPlainText` は結果を同期で返す | `Copy` はコールバック | `Copy` はコールバック | `CopyPlainText` はコールバック |
| アラートのダイアログ | `ShowDialog`（結果はイベント `AlertDialogResult`） | `ShowDialog` | `ShowDialog` / `ShowConfirmDialog` | `ShowDialog` / `ShowConfirmDialog` |
| ファイルを開く・保存するダイアログ | `ShowFileDialog` / `ShowSaveFileDialog` | `ShowFileDialog` / `ShowSaveFileDialog` | **無い** | **無い** |
| 通知を出す | `ShowNotification` | `ShowNotification` | `ShowNotification` | `ShowNotification` |

- **同期で返すのは Windows だけではない。** Android のクリップボードの読み取り（`Read()`、`HasClip()`、`GetDescription()`）も同期。ファサードが吸収する違いには Android も入る
- **ファイルのダイアログは「全 OS にあって意味が同じ」という条件を満たさない。** デスクトップの 2 OS だけの共通にするか、候補から外すかを決める必要がある
- 通知は、どの OS も `ShowNotification` があるが、引数の形が違う（Windows は JSON 1 つ、iOS と macOS は内容とトリガーの JSON、Android は JSON 1 つ）。「基本的な通知」の範囲は、設計のときに決める

## 5. 今しないこと

- **「共通ファイルを作らない」の規則はまだ変えない。** 置き場所と範囲が決まり、設計を始めるときに変える
- **コードは作らない**
