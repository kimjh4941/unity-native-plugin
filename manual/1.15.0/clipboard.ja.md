# クリップボード機能

言語:

- [English](clipboard.md)
- 日本語（このページ）
- [한국어](clipboard.ko.md)

← [マニュアルトップへ戻る](index.ja.md)

---

## 目次

- [Android](#android)
  - [1.13.0 での変更](#1130-での変更)
  - [セットアップ](#セットアップ)
  - [プレーンテキストのコピー](#プレーンテキストのコピー)
  - [プレーンテキストのコピー（空文字、許容）](#プレーンテキストのコピー空文字許容)
  - [HTMLテキストのコピー](#htmlテキストのコピー)
  - [プレーンテキストが空のHTMLコピー](#プレーンテキストが空のhtmlコピー)
  - [URIのコピー](#uriのコピー)
  - [複数テキストのコピー](#複数テキストのコピー)
  - [機微テキストのコピー](#機微テキストのコピー)
  - [ゲームでの利用例](#ゲームでの利用例)
    - [招待コードのコピー](#招待コードのコピー)
    - [クリップボードからコードを貼り付け](#クリップボードからコードを貼り付け)
    - [スクリーンショットのコピー](#スクリーンショットのコピー)
  - [クリップボードの読み取り](#クリップボードの読み取り)
  - [クリップの有無判定](#クリップの有無判定)
  - [メタデータの取得](#メタデータの取得)
  - [クリップボードのクリア](#クリップボードのクリア)
  - [監視の開始・停止](#監視の開始停止)
  - [イベントの受信](#イベントの受信)
  - [エラーハンドリング](#エラーハンドリング)
- [iOS](#ios)
  - [1.14.0 での変更](#1140-での変更)
  - [セットアップ](#セットアップ-1)
  - [ペーストボードのスコープ](#ペーストボードのスコープ)
  - [プレーンテキストのコピー](#プレーンテキストのコピー-1)
  - [HTMLテキストのコピー](#htmlテキストのコピー-1)
  - [URLのコピー](#urlのコピー)
  - [画像ファイルのコピー](#画像ファイルのコピー)
  - [画像データのコピー](#画像データのコピー)
  - [色のコピー](#色のコピー)
  - [カスタムデータのコピー](#カスタムデータのコピー)
  - [複数テキストのコピー](#複数テキストのコピー-1)
  - [複数表現のコピー](#複数表現のコピー)
  - [コピーオプション](#コピーオプション)
  - [追記](#追記)
  - [読み取り](#読み取り)
  - [データの読み取り](#データの読み取り)
  - [スナップショット](#スナップショット)
  - [アイテムのロード](#アイテムのロード)
  - [ロードのキャンセル](#ロードのキャンセル)
  - [パターン検出](#パターン検出)
  - [値の検出](#値の検出)
  - [変更の監視](#変更の監視)
  - [フォアグラウンド復帰時の変更確認](#フォアグラウンド復帰時の変更確認)
  - [クリア](#クリア)
  - [同時実行とBusy拒否](#同時実行とbusy拒否)
  - [イベントの受信](#イベントの受信-1)
  - [エラーハンドリング](#エラーハンドリング-1)
- [macOS](#macos)
  - [1.15.0 での変更](#1150-での変更)
  - [セットアップ](#セットアップ-2)
  - [ペーストボードのスコープ](#ペーストボードのスコープ-1)
  - [プレーンテキストのコピー](#プレーンテキストのコピー-2)
  - [HTML テキストのコピー](#html-テキストのコピー)
  - [URL のコピー](#url-のコピー)
  - [カスタムデータのコピー](#カスタムデータのコピー-1)
  - [複数アイテムのコピー](#複数アイテムのコピー)
  - [複数表現のコピー](#複数表現のコピー-1)
  - [コピーのオプション: ローカル限定](#コピーのオプション-ローカル限定)
  - [追記](#追記-1)
  - [読み出し](#読み出し)
  - [型を指定した読み出し](#型を指定した読み出し)
  - [スナップショット](#スナップショット-1)
  - [パターンの検出](#パターンの検出)
  - [値の検出](#値の検出-1)
  - [メタデータの検出](#メタデータの検出)
  - [アクセス設定の取得](#アクセス設定の取得)
  - [変更の監視](#変更の監視-1)
  - [前面復帰時の変更確認](#前面復帰時の変更確認)
  - [消去](#消去)
  - [サイズの上限](#サイズの上限)
  - [App Sandbox](#app-sandbox)
  - [イベントの受信](#イベントの受信-2)
  - [エラーハンドリング](#エラーハンドリング-2)
- [Windows](#windows)
  - [1.12.0 での変更](#1120-での変更)
  - [セットアップ](#セットアップ-3)
  - [プレーンテキストのコピー](#プレーンテキストのコピー-3)
  - [HTML テキストのコピー](#html-テキストのコピー-1)
  - [ファイルのコピー](#ファイルのコピー)
  - [画像のコピー](#画像のコピー)
  - [カスタムフォーマットのコピー](#カスタムフォーマットのコピー)
  - [複数フォーマットのコピー](#複数フォーマットのコピー)
  - [コピーオプション](#コピーオプション-1)
  - [プレーンテキストの貼り付け](#プレーンテキストの貼り付け)
  - [HTML テキストの貼り付け](#html-テキストの貼り付け)
  - [ファイルの貼り付け](#ファイルの貼り付け)
  - [画像の貼り付け](#画像の貼り付け)
  - [カスタムフォーマットの貼り付け](#カスタムフォーマットの貼り付け)
  - [クリップボードの内容を調べる](#クリップボードの内容を調べる)
  - [遅延レンダリング](#遅延レンダリング)
  - [クリップボード履歴](#クリップボード履歴)
  - [Await 版](#await-版)
  - [イベントの受信](#イベントの受信-3)
  - [クリア](#クリア-1)
  - [エラー処理](#エラー処理)

---

## Android

クリップボード機能は Android・iOS・macOS・Windows で実装しています。共通の抽象化ではなく、プラットフォームごとに Manager も API も別系統です。4 つのクリップボードは「クリップボードとは何か」の前提が揃っていないためです。iOS 側は [iOS](#ios) を参照してください。

### 1.13.0 での変更

1.13.0 から、Android のクリップボードは 1.x の Kotlin のブリッジではなく、native-toolkit の C ABI 2.0.0（`android-native-toolkit-capi-2.0.0.aar`）で動きます。`AndroidClipboardManager` のメソッド、イベント、`Operation*` の値、ペイロードのフィールド、エラーコード、ほとんどのエラーメッセージ、読み取り結果の形は変わりません。直すところと、1.12.0 と動きが違うところは次のとおりです。

#### コードの直し方

- Android のコードの `using JonghyunKim.NativeToolkit.Runtime.Clipboard;` を `using JonghyunKim.NativeToolkit.Runtime.Android.Clipboard;` に書き換えてください。macOS のコードの行はそのままにしてください（型は移っていません）。1.15.0 で macOS の型も移りました（[1.15.0 での変更](#1150-での変更)を見てください）。iOS の型は 1.14.0 で移りました（[1.14.0 での変更](#1140-での変更)を見てください）。
- 下の表の型の名前を書き換えてください。Unity は自動では直しません。API Updater はこのパッケージの型への参照を書き換えないので、1.12.0 の名前のままのスクリプトはコンパイルに失敗します。このページの例のように `#if UNITY_ANDROID && !UNITY_EDITOR` の中に書いたコードは Editor ではコンパイルされないので、エラーは Android の Player をビルドしたときに初めて出ます。
- 1.12.0 の名前で `[SerializeReference]` に保存したデータは、新しい型として値ごと読み込まれます。改名した型は、1.12.0 の名前を `[MovedFrom]` で記録しています。

#### Android の全機能に共通の破壊的変更

- **1.x のネイティブライブラリを同梱しなくなりました。** `android-native-toolkit-1.3.0.aar` と `unity-android-native-toolkit-1.3.0.aar` を外しました。パッケージに入っているのは `android-native-toolkit-2.0.0.aar` と `android-native-toolkit-capi-2.0.0.aar`（native-toolkit の C ABI 2.0.0）です。これらのクラス（`android.unity.*`、`android.library.*`）を直接呼んでいたコードは動きません。
- **「Configure Gradle Project」は無くなりました。** メニューの Tools > Native Toolkit > Android > Configure Gradle Project と、そのウィンドウを削除しました。実行時に要るライブラリ（`kotlin-stdlib` 2.2.21、`kotlinx-coroutines-core` 1.9.0 を含む 7 つ）は、ビルドが `unityLibrary/build.gradle` に自分で足します。Kotlin の Gradle プラグインは適用しなくなりました。独自の Gradle のテンプレートや EDM4U を使っている場合は、版がぶつからないか確かめてください。
- **64 ビットと IL2CPP だけに対応します。** ARMv7（32 ビット）も含むビルドはメッセージを出して止まります。Mono には対応しません。[Android の要件](index.ja.md#android-の要件)を見てください。

#### 改名した型と削除した型

Android のクリップボードの型は、すべて `JonghyunKim.NativeToolkit.Runtime.Clipboard` から `JonghyunKim.NativeToolkit.Runtime.Android.Clipboard` に移りました。`AndroidClipboardManager` は名前が変わらず、ほかの型は名前の前に `Android` が付きました。macOS のクリップボードの型（`Mac*`）は変わりません。iOS のクリップボードの型（`Ios*`）は 1.14.0 で `JonghyunKim.NativeToolkit.Runtime.iOS.Clipboard` に移りました（[1.14.0 での変更](#1140-での変更)を見てください）。

| 1.12.0 | 1.13.0 |
| --- | --- |
| `ClipboardOperationResult` | `AndroidClipboardOperationResult` |
| `ClipboardReadStatus` | `AndroidClipboardReadStatus` |
| `ClipItem` | `AndroidClipItem` |
| `ClipContents` | `AndroidClipContents` |
| `ClipboardReadResult` | `AndroidClipboardReadResult` |
| `ClipDescriptionInfo` | `AndroidClipDescriptionInfo` |
| `ClipboardDescriptionResult` | `AndroidClipboardDescriptionResult` |
| `CopyPlainTextPayload` | `AndroidCopyPlainTextPayload` |
| `CopyHtmlTextPayload` | `AndroidCopyHtmlTextPayload` |
| `CopyUriPayload` | `AndroidCopyUriPayload` |
| `CopyMultipleTextPayload` | `AndroidCopyMultipleTextPayload` |
| `AndroidClipboardManager` | `AndroidClipboardManager`（名前空間だけが変わりました） |

- **`AndroidClipboardJsonBuilder` を削除しました。** Manager は JSON を組み立てず、ペイロードのフィールドをそのまま C ABI に渡します。このビルダーを呼んでいたコードは、ペイロードを `AndroidClipboardManager` のメソッドに渡す形に直してください。JSON の文字列を返す代わりの API はありません。

#### 1.12.0 との動作の違い

| 場面 | 1.12.0 | 1.13.0 |
| --- | --- | --- |
| コピーと `Clear` が効く時点 | Android のメインスレッドに積んで、後で動いた | 呼び出しの中で動きます。メソッドが戻った時点で、クリップボードは変わっています。結果はこれまでどおり後で `ClipboardOperationCompleted` に届きます。Unity のメインスレッドから呼ぶと、呼び出しが少し長くなります |
| `StartObserving` の直後のコピー | `ClipboardChanged` が出た（開始とコピーが Android のメインスレッドで順に動いた） | `ClipboardChanged` が出ないことがあります。監視は後で Android のメインスレッドで始まり、いつ始まるかの保証はありません。`StartObserving` と同じフレームでの変更を当てにしないでください |
| Unity のメインスレッド以外からの呼び出し | 受け付けなかった。非同期の操作は `<operation> could not be started.`、`Read` と `GetDescription` は `CLIPBOARD_BRIDGE_UNAVAILABLE` で失敗した | 受け付けます。結果とイベントは Unity のメインスレッドに届きます。`AndroidClipboardManager.Instance` は初回に GameObject を作るので、最初の取得は Unity のメインスレッドで行ってください |
| 現在の Activity が無いとき | 操作は `<operation> could not be started.` で失敗した | Activity は要りません。ライブラリはアプリケーションの Context を使います |
| 結果が届く前に同じ操作をもう一度呼ぶ | 後の呼び出しのコールバックが、先の呼び出しの結果を受けることがあった | それぞれの呼び出しが自分の結果を受けます |
| ペイロードの文字列が null | 文字列 `"null"` として渡した（`text = null` は `null` という文字をコピーした） | `""` として渡します。`text` とリストの要素は空文字をコピーし、`htmlText` の null は `Clipboard content is empty. Please provide text or HTML.`、`uri` の null は `Invalid URI: ` で失敗します |
| ペイロードや `texts` が null | `NullReferenceException` | `ArgumentNullException` |
| 文字列の途中の U+0000 | そのままコピーした | 最初の U+0000 で文字列が切れます |
| 対になっていないサロゲート | そのままコピーした | コピーでも読み取りでも U+FFFD になります |
| `CLIPBOARD_SECURITY` のメッセージ | `Security restriction while accessing clipboard: <例外のメッセージ>` | `Security restriction while accessing clipboard.` |
| そのほかの失敗のメッセージ（`CLIPBOARD_UNKNOWN` など） | `Failed: <例外のメッセージ>` | `Failed: <エラー名>`（`Failed: UNKNOWN`、`Failed: OUT_OF_MEMORY` など） |
| `Read` / `GetDescription` の中のメモリ不足 | 例外のメッセージ付きの `CLIPBOARD_BRIDGE_UNAVAILABLE`（`HasClip` は `false`） | `Failed: OUT_OF_MEMORY` 付きの `CLIPBOARD_UNKNOWN`（`HasClip` は `false` のまま） |
| アプリの起動の直後の呼び出し | その状態は無かった | native-toolkit の初期化が終わるまでは、`<operation> could not be started.`（`Read` と `GetDescription` は `CLIPBOARD_BRIDGE_UNAVAILABLE`）で失敗することがあります |
| `StopObserving` の結果 | いつも成功。監視が止まった後に届いた | 停止を Android のメインスレッドに渡せたら成功で、止まる前に届きます。渡せなければ失敗します |
| `StopObserving` の後の変更 | Android のメインスレッドで止まるまでの変更は届いた | 呼び出しが戻った後は、配送待ちのものも含めて `ClipboardChanged` は出ません。ほかのスレッドから呼んだときは、その時点で Unity のメインスレッドで出ている最中の 1 回が届くことがあります |
| 同じアプリで native-toolkit の Kotlin API も監視するとき | 別々だった（ブリッジ専用のモニター） | プロセスで 1 つを共有します。`StopObserving` と、Unity が監視しているときの Manager の破棄は、Kotlin API の監視も止めます。Kotlin API のための監視が拾った変更は、Unity が `StartObserving` を呼ぶまで `ClipboardChanged` に出ません。Kotlin API の `stopObserving()` は `ClipboardChanged` も止めます |
| Manager を破棄する前後に届く結果と変更 | 破棄する前に積まれた結果は、破棄した Manager のイベントに出た | 届いた時点で生きている Manager（作り直していれば新しい Manager）に出し、いなければ捨てます |
| 結果が届くフレーム | Editor の結果と、C# 側で見つけた失敗は、呼び出しと同じループで届くことがあった | いつもメソッドが戻った後です。パッケージの結果の取り出し口より前に動く `Update` から呼べば同じフレーム、そうでなければ次のフレームです |
| Editor | `AndroidClipboardManager` は Android のビルドターゲットのときだけあった | どのビルドターゲットでも Editor にあり、どの呼び出しも失敗します（`<operation> could not be started.`、`CLIPBOARD_BRIDGE_UNAVAILABLE`、`HasClip` は `false`） |
| `Initialize()` | ブリッジを取り直し、リスナーを差し替えた | 変更のリスナーをプロセスで 1 度だけ登録します。もう一度呼んでも何もしません |
| ログの重さ | プラグインのインスタンスや現在の Activity が無いと `LogError` | ネイティブライブラリが使えないと `LogWarning` |

### セットアップ

#### 名前空間のインポート

`AndroidClipboardManager` は、Android の Player と Editor（どのビルドターゲットでも）にコンパイルされます。ほかの Player にはありません。

```csharp
// ガード: AndroidClipboardManagerはAndroidのPlayerとEditorにだけ存在します。
#if UNITY_ANDROID || UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Clipboard;
#endif
```

自作スクリプト側の呼び出し箇所（例えばエディター上でも動作する MonoBehaviour）では、ネイティブライブラリが実機上にしか存在しないため、呼び出し時点でさらにエディターを除外してください。

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.CopyPlainText(new AndroidCopyPlainTextPayload { text = "Hello" });
#endif
```

#### 同期APIと非同期API

- `Read` / `HasClip` / `GetDescription` は同期APIで、結果をその場で返し、`ClipboardOperationCompleted` を発火しません。
- `CopyPlainText` / `CopyHtmlText` / `CopyUri` / `CopyMultipleText` / `Clear` / `StopObserving` は非同期APIで、結果を `ClipboardOperationCompleted` イベント経由で通知したあと、任意の呼び出し単位のコールバックを呼び出します。
- `StartObserving` は成功・失敗を問わず結果を一切通知しません。詳細は[監視の開始・停止](#監視の開始停止)を参照してください。

#### content:// URI（Copy URI・Copy Screenshotに必要）

クリップボードAPIはURI文字列を受け取りますが、それを組み立てる仕組みは持っていません。native-toolkitのAARに同梱されているFileProvider（Share機能が使用するものと同一）を利用してください。AARのマニフェストに `${applicationId}.native_toolkit.share.fileprovider` として宣言済みのため、アプリ側でのマニフェスト追記は不要です。

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
private static string CreateContentUri(string path)
{
    using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
    using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
    using var file = new AndroidJavaObject("java.io.File", path);
    string authority = $"{Application.identifier}.native_toolkit.share.fileprovider";
    using var fileProvider = new AndroidJavaClass("androidx.core.content.FileProvider");
    using var uri = fileProvider.CallStatic<AndroidJavaObject>("getUriForFile", activity, authority, file);
    return uri.Call<string>("toString");
}
#endif
```

> **注意:** FileProviderのauthorityは `Application.identifier` から組み立てられます。Gradleテンプレートで `applicationIdSuffix` を設定している場合はマージ後のマニフェストと一致するか確認してください。一致しないと `getUriForFile` が `IllegalArgumentException` を投げます。

---

### プレーンテキストのコピー

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.CopyPlainText(new AndroidCopyPlainTextPayload
{
    text = "Hello from Unity Native Toolkit",
    label = "sample"
});
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopyPlainText.png" alt="Example_AndroidClipboardManager_CopyPlainText" width="400" />
</p>

---

### プレーンテキストのコピー（空文字、許容）

`text` が空文字の場合、ネイティブ層はこれを明示的に許容し失敗しません。`CopyHtmlText` の `htmlText` とは異なる挙動です。

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.CopyPlainText(new AndroidCopyPlainTextPayload
{
    text = ""
});
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopyEmptyPlainText.png" alt="Example_AndroidClipboardManager_CopyEmptyPlainText" width="400" />
</p>

---

### HTMLテキストのコピー

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.CopyHtmlText(new AndroidCopyHtmlTextPayload
{
    plainText = "Hello",
    htmlText = "<b>Hello</b>"
});
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopyHtmlText.png" alt="Example_AndroidClipboardManager_CopyHtmlText" width="400" />
</p>

---

### プレーンテキストが空のHTMLコピー

`plainText` は空文字を許容しますが、`htmlText` が空文字の場合のみ失敗します（[エラーハンドリング](#エラーハンドリング)参照）。

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.CopyHtmlText(new AndroidCopyHtmlTextPayload
{
    plainText = "",
    htmlText = "<b>Html only</b>"
});
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopyHtmlEmptyPlainText.png" alt="Example_AndroidClipboardManager_CopyHtmlEmptyPlainText" width="400" />
</p>

---

### URIのコピー

`content://` URI（画像やファイルへの参照など）をコピーします。URI文字列の組み立て方は前述の[content:// URI](#content-uricopy-uricopy-screenshotに必要)を参照してください。

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
string path = Path.Combine(Application.persistentDataPath, "clipboard_sample.txt");
File.WriteAllText(path, "Clipboard sample file content");
string uri = CreateContentUri(path);

AndroidClipboardManager.Instance.CopyUri(new AndroidCopyUriPayload
{
    uri = uri
});
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopyUri.png" alt="Example_AndroidClipboardManager_CopyUri" width="400" />
</p>

> **注意:** 貼り付け先アプリがこの `content://` URIを読み取れるかは端末と対象アプリに依存します。プレーンテキストのみを受け付けるアプリでは解決できません。

---

### 複数テキストのコピー

複数のプレーンテキストを1つのクリップとしてコピーします。`texts` 配列内の個々の空文字は許容されますが、配列自体が空の場合のみ失敗します（[エラーハンドリング](#エラーハンドリング)参照）。

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.CopyMultipleText(new AndroidCopyMultipleTextPayload
{
    texts = new[] { "First", "", "Third" }
});
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopyMultipleText.png" alt="Example_AndroidClipboardManager_CopyMultipleText" width="400" />
</p>

---

### 機微テキストのコピー

`isSensitive` を設定すると、システムクリップボードUIでのプレビュー抑制を要求できます。このヒントはAndroid 13（API 33）以降でのみ効果があり、それより前のバージョンでは抑制なしで通常どおりコピーされます。

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.CopyPlainText(new AndroidCopyPlainTextPayload
{
    text = "P@ssw0rd-sample",
    isSensitive = true
});
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopySensitiveText.png" alt="Example_AndroidClipboardManager_CopySensitiveText" width="400" />
</p>

---

### ゲームでの利用例

ゲームでよくあるクリップボードの使い方として、招待コードの共有、受け取ったコードの貼り付け、スクリーンショットのコピーを紹介します。

#### 招待コードのコピー

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.CopyPlainText(new AndroidCopyPlainTextPayload
{
    text = "NTK-7F3A-92QX",
    label = "invite code"
});
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopyInviteCode.png" alt="Example_AndroidClipboardManager_CopyInviteCode" width="400" />
</p>

#### クリップボードからコードを貼り付け

クリップボードを同期的に読み取り、先頭のアイテムのプレーンテキストを抽出します。ベストエフォートのフォールバック値は使いません。`content://` URIのみを保持するクリップ（[スクリーンショットのコピー](#スクリーンショットのコピー)で作成したものなど）は、URIをコードとして誤って表示するのではなく、「テキストアイテムが見つからない」という結果になります。

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
var result = AndroidClipboardManager.Instance.Read();
switch (result.Status)
{
    case AndroidClipboardReadStatus.HasContent:
        string? code = ExtractFirstText(result.Contents!);
        // クリップにプレーンテキストのアイテムが無い場合（URIのみのクリップ等）はnullになる
        break;
    case AndroidClipboardReadStatus.Empty:
        // クリップボードが空。これは失敗ではなく正常な結果
        break;
    default:
        // result.ErrorCode / result.ErrorMessage が失敗内容を表す
        break;
}

static string? ExtractFirstText(AndroidClipContents contents)
{
    foreach (var item in contents.Items)
    {
        if (!string.IsNullOrEmpty(item.Text)) return item.Text;
    }
    return null;
}
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_PasteCode.png" alt="Example_AndroidClipboardManager_PasteCode" width="400" />
</p>

> **セキュリティ上の注意:** 貼り付けた値は絶対にログへ出力しないでください。クーポンコードなどの機微情報である可能性があります。ログには `result.Status` と `result.ErrorCode` のみ出力してください。

#### スクリーンショットのコピー

現在のフレームをキャプチャし、`content://` URIとしてコピーします。`ScreenCapture.CaptureScreenshotAsTexture` はフレームの描画完了を必要とするため、キャプチャは `WaitForEndOfFrame` の後、コルーチン内で実行する必要があります。PNGバイト列への書き出しが終わった `Texture2D` は必ず破棄してください。破棄しないとリークします。

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
private IEnumerator CaptureAndCopyScreenshot()
{
    yield return new WaitForEndOfFrame();

    string uri;
    Texture2D? screenshot = null;
    try
    {
        screenshot = ScreenCapture.CaptureScreenshotAsTexture();
        byte[] png = screenshot.EncodeToPNG();
        string path = Path.Combine(Application.persistentDataPath, "clipboard_screenshot.png");
        File.WriteAllBytes(path, png);
        uri = CreateContentUri(path);
    }
    finally
    {
        if (screenshot != null) Destroy(screenshot);
    }

    AndroidClipboardManager.Instance.CopyUri(new AndroidCopyUriPayload
    {
        uri = uri,
        label = "screenshot"
    });
}
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_CopyScreenshot.png" alt="Example_AndroidClipboardManager_CopyScreenshot" width="400" />
</p>

> **注意:** 貼り付けたスクリーンショットを受け取り側アプリが読み取れるかは、他の `content://` クリップと同様に端末と対象アプリに依存します。

---

### クリップボードの読み取り

同期API。クリップの内容、空の結果、または失敗のいずれかを返します。空のクリップボードは失敗ではなく正常な結果として扱われます。

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
var result = AndroidClipboardManager.Instance.Read();
switch (result.Status)
{
    case AndroidClipboardReadStatus.HasContent:
        AndroidClipContents contents = result.Contents!;
        // contents.Label, contents.MimeTypes, contents.Items（各アイテムのText / HtmlText / Uri / CoercedText）
        break;
    case AndroidClipboardReadStatus.Empty:
        // 正常な結果であり失敗ではない
        break;
    default:
        // result.ErrorCode / result.ErrorMessage が失敗内容を表す
        break;
}
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_ReadClipboard.png" alt="Example_AndroidClipboardManager_ReadClipboard" width="400" />
</p>

> **セキュリティ上の注意:** クリップボードの内容にはパスワードやトークンが含まれる可能性があります。ログには `result.Status` と `result.ErrorCode` のみを出力し、クリップ本文自体は絶対にログへ出力しないでください。

---

### クリップの有無判定

同期API。クリップボードが本当に空の場合と、判定自体が実行できなかった場合の両方で `false` を返します。C#側からはこの2つを区別できません。

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
bool hasClip = AndroidClipboardManager.Instance.HasClip();
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_HasClip.png" alt="Example_AndroidClipboardManager_HasClip" width="400" />
</p>

---

### メタデータの取得

同期API。クリップ本文には触れずに、ラベル・MIMEタイプ・スタイル付きテキストかどうか・分類ステータスといったメタデータのみを読み取ります。

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
var result = AndroidClipboardManager.Instance.GetDescription();
switch (result.Status)
{
    case AndroidClipboardReadStatus.HasContent:
        AndroidClipDescriptionInfo info = result.Description!;
        // info.Label, info.MimeTypes, info.IsStyledText, info.ClassificationStatus（API 31未満ではnull）
        break;
    case AndroidClipboardReadStatus.Empty:
        break;
    default:
        break;
}
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_GetDescription.png" alt="Example_AndroidClipboardManager_GetDescription" width="400" />
</p>

---

### クリップボードのクリア

非同期API。`ClipboardOperationCompleted` 経由で結果が通知されます。

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidClipboardManager.Instance.Clear();
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_ClearClipboard.png" alt="Example_AndroidClipboardManager_ClearClipboard" width="400" />
</p>

---

### 監視の開始・停止

`StartObserving` は成功・失敗を問わず結果を一切通知しません。成功として表示しないでください。監視中のクリップボード変化は `ClipboardChanged` イベントで通知されます（[イベントの受信](#イベントの受信)参照）。すでに監視中の状態で再度呼び出した場合、ネイティブ側では何も起きません。監視は少し後に Android のメインスレッドで始まり、いつ始まるかの保証はありません。`StartObserving` の直後（たとえば同じフレーム）の変更では `ClipboardChanged` が出ないことがあります。監視はアプリがフォアグラウンドにある間のみ有効です（Android 10以降のプラットフォーム制約）。

`StopObserving` は他の操作と同様に非同期APIで、`ClipboardOperationCompleted` 経由で結果が通知されます。画面が非表示になった後も監視が続かないよう、`OnDisable` で呼び出してください。`StopObserving` が戻った後は `ClipboardChanged` は出ません。監視は同じアプリの native-toolkit の Kotlin API と共有なので、`StopObserving` はそちらの監視も止めます。

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
// 開始: 結果は一切通知されない。クリップボードを変更してClipboardChangedで動作を確認する
AndroidClipboardManager.Instance.StartObserving();

// 停止: Clearと同様にClipboardOperationCompleted経由で通知される
AndroidClipboardManager.Instance.StopObserving();
#endif
```

<p align="center">
    <img src="images/android/clipboard/Example_AndroidClipboardManager_StartObserving.png" alt="Example_AndroidClipboardManager_StartObserving" width="400" />
</p>

---

### イベントの受信

`OnEnable` でイベントを購読し、`OnDisable` で解除してください。`OnDisable` では `StopObserving` も呼び出し、非表示になった画面が監視を続けないようにします。

```csharp
private void OnEnable()
{
#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidClipboardManager.Instance.ClipboardOperationCompleted += OnClipboardOperationCompleted;
    AndroidClipboardManager.Instance.ClipboardChanged += OnClipboardChanged;
#endif
}

private void OnDisable()
{
#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidClipboardManager.Instance.ClipboardOperationCompleted -= OnClipboardOperationCompleted;
    AndroidClipboardManager.Instance.ClipboardChanged -= OnClipboardChanged;
    AndroidClipboardManager.Instance.StopObserving();
#endif
}

#if UNITY_ANDROID && !UNITY_EDITOR
private void OnClipboardOperationCompleted(AndroidClipboardOperationResult result)
{
    string status = result.IsSuccess ? "Success" : "Failed";
    Debug.Log($"[event] {result.Operation}: {status}");
    if (!string.IsNullOrEmpty(result.ErrorMessage))
        Debug.LogError(result.ErrorMessage);
}

private void OnClipboardChanged()
{
    Debug.Log("[event] Clipboard changed");
}
#endif
```

`ClipboardOperationCompleted` は、`CopyPlainText` / `CopyHtmlText` / `CopyUri` / `CopyMultipleText` / `Clear` / `StopObserving` に渡した呼び出し単位のコールバックより常に先に発火します。イベント側のコールバックと呼び出し単位のコールバックの両方が例外を投げた場合でも、それぞれ独立して捕捉されるため、片方の例外がもう片方の呼び出しを妨げることはありません。

---

### エラーハンドリング

すべての非同期操作は `ClipboardOperationCompleted` を通じて成功・失敗を通知します。`ErrorMessage` は `IsSuccess` が `false` の場合のみ非nullになります。

```csharp
#if UNITY_ANDROID && !UNITY_EDITOR
// HTMLテキストが空の場合は失敗する: CLIPBOARD_EMPTY_CONTENT
// ErrorMessage: "Clipboard content is empty. Please provide text or HTML."
AndroidClipboardManager.Instance.CopyHtmlText(new AndroidCopyHtmlTextPayload
{
    plainText = "Hello",
    htmlText = ""
});

// アイテム配列が空の場合は失敗する: CLIPBOARD_EMPTY_ITEMS
// ErrorMessage: "No items provided for clipboard copy."
AndroidClipboardManager.Instance.CopyMultipleText(new AndroidCopyMultipleTextPayload
{
    texts = Array.Empty<string>()
});

// URIが空文字の場合は失敗する: CLIPBOARD_INVALID_URI
AndroidClipboardManager.Instance.CopyUri(new AndroidCopyUriPayload
{
    uri = ""
});

// http:// スキームは拒否される。content:// と file:// のURIのみ受け付ける: CLIPBOARD_INVALID_URI
// ErrorMessageは "Invalid URI:" で始まる
AndroidClipboardManager.Instance.CopyUri(new AndroidCopyUriPayload
{
    uri = "http://example.com/x"
});
#endif
```

`ErrorCode` として通知される安定したエラーコード一覧:

| エラーコード | 意味 |
| --- | --- |
| `CLIPBOARD_EMPTY_CONTENT` | `CopyHtmlText` が空文字の `htmlText` で呼び出された |
| `CLIPBOARD_EMPTY_ITEMS` | `CopyMultipleText` が空の `texts` 配列で呼び出された |
| `CLIPBOARD_INVALID_URI` | `CopyUri` が空文字・不正な形式のURI、またはスキームが `content://` でも `file://` でもないURIで呼び出された |
| `CLIPBOARD_READ_NOT_ALLOWED` | ネイティブ層が読み取りを拒否した（フォーカス・権限制約など） |
| `CLIPBOARD_SECURITY` | ネイティブ層がセキュリティ上の理由で操作を拒否した |
| `CLIPBOARD_UNAVAILABLE` | システムの `ClipboardManager` を取得できなかった |
| `CLIPBOARD_UNKNOWN` | 分類できない失敗。ネイティブ層のメモリ不足（`Failed: OUT_OF_MEMORY`）もこれになる |

`Read` と `GetDescription` は、ネイティブライブラリを呼べなかった場合（Android上で実行されていない、ネイティブライブラリが使えない〈ARM64 と x86_64 向けだけを同梱〉、アプリの起動の直後で native-toolkit がまだ初期化されていない、呼び出しで例外が起きた等）、追加で `CLIPBOARD_BRIDGE_UNAVAILABLE` を返すことがあります。これはネイティブ層が返すものではなく、Unity側のエラーコードです。

---

## iOS

### 1.14.0 での変更

1.14.0 から、iOS のクリップボードは 1.x の Unity 向けのブリッジではなく、native-toolkit の C ABI 2.0.0（`ios-native-toolkit-capi-2.0.0.xcframework`）で動きます。型の名前、`IosClipboardManager` のメソッドとイベント、`Operation*` の定数、内容・スコープ・オプション・結果の型、エラーコード、エラーメッセージは変わりません。直すところと、1.13.0 と動きが違うところは次のとおりです。

#### コードの直し方

- iOS のコードの `using JonghyunKim.NativeToolkit.Runtime.Clipboard;` を `using JonghyunKim.NativeToolkit.Runtime.iOS.Clipboard;` に書き換えてください。完全修飾名で書いたところも同じように直してください。macOS のコードの行はそのままにしてください（macOS の型 `Mac*` は移っていません）。1.15.0 で macOS の型も移りました（[1.15.0 での変更](#1150-での変更)を見てください）。両方を使うスクリプトには、両方の行が要ります。
- Unity は自動では直しません。API Updater はこのパッケージの型への参照を書き換えないので、1.13.0 の名前空間のままのスクリプトはコンパイルに失敗します。このページの例のように `#if UNITY_IOS || UNITY_EDITOR` の中に書いたコードは Editor でもコンパイルされるので、エラーは Unity がスクリプトをコンパイルした時点で出ます。
- 1.13.0 の名前空間で `[SerializeReference]` に保存したデータは、同じ型として値ごと読み込まれます。移った型は、1.13.0 の名前空間を `[MovedFrom]` で記録しています。

#### iOS の全機能に共通の破壊的変更

- **1.x のネイティブライブラリを同梱しなくなりました。** `ios-native-toolkit-1.3.0.xcframework` と `unity-ios-native-toolkit-1.3.0.xcframework` を外しました。パッケージに入っているのは `ios-native-toolkit-2.0.0.xcframework` と `ios-native-toolkit-capi-2.0.0.xcframework`（native-toolkit の C ABI 2.0.0）です。1.x の Unity 向けブリッジ（`UnityIosPlugin`）を直接呼んでいたコードは動きません。1.13.0 で書き出した Xcode プロジェクトには追加の書き出し（Append）ができません。1.x の XCFramework を参照したままのプロジェクトではビルドが止まるので、新しいフォルダーに書き出してください（Replace）。
- **「Configure Xcode Project」は無くなりました。** メニューの Tools > Native Toolkit > iOS > Configure Xcode Project と、そのウィンドウを削除しました。XCFramework のリンクと埋め込みは、`.meta` の設定に従って Unity が自分で行います。ビルドの後の処理が書き出した Xcode プロジェクトを確かめ、どれかが入っていなければビルドを止めます。
- **iOS 18.0 以降が必要です。** Player Settings > Other Settings > Target minimum iOS Version（または使っているビルドプロファイルの同じ設定）が 18.0 より低いと、ビルドはメッセージを出して止まります。native-toolkit 2.0.0 は iOS 18.0 向けにビルドされていて、iOS 17 以前ではアプリが起動の直後に終わります。[iOS の要件](index.ja.md#ios-の要件)を見てください。

#### クリップボードの変更

- **`IosClipboardJsonBuilder` を削除しました。** 1.13.0 の Manager は、このビルダーでブリッジに送る JSON を組み立てていました。1.14.0 の Manager は、内容・スコープ・オプションをそのまま C ABI に渡します。このビルダー（`BuildCopyJson`、`BuildReadJson` など）を呼んでいたコードは、同じ `IosClipboardContent`、`IosPasteboardScope`、`IosClipboardCopyOptions`、`IosClipboardLoadRequest`、`IosPasteboardCreationRequest` を、対応する `IosClipboardManager` のメソッドに渡す形に直してください。JSON の文字列を返す代わりの API はありません。

#### 1.13.0 との動作の違い

| 場面 | 1.13.0 | 1.14.0 |
| --- | --- | --- |
| 失敗の `Domain` と `NativeCode` | システムが理由を返した一部の失敗で値が入った。たとえば、ペーストを許可しなかったとき、`LoadItem` は `NSItemProviderErrorDomain` と `-1200`、`DetectValues` は `PBErrorDomain` と `13` で失敗した | いつも `null` です。C ABI はエラーの番号しか返しません。`Code` と `Message` は 1.13.0 と同じなので、分岐には `Code` を使ってください |
| 読み取り系の操作（`Read`、`LoadItem` など）が失敗したときのログ | `[IosClipboardJsonParser][ReadErrorInfo] errorCode: ...` の `Debug.LogError` が出た | 出ません。テストでこのログを `LogAssert.Expect` で待っている場合は、その行を外してください |
| ネイティブライブラリが要求を始める前に拒んだとき（たとえば `CLIPBOARD_EMPTY_ITEMS`） | `Copy` など成功か失敗だけを返す操作ではログは出ず、読み取り系の操作では上の `LogError` が出た | `[IosClipboardManager] <operation> rejected: <code>` の `LogWarning` が 1 行出ます。値は含みません。1.13.0 と同じく、失敗は後のフレームに届き、それまで同じ操作は実行中の扱いです |
| コピーする値（テキスト、HTML、URL、`texts` の要素）の中の U+0000 | 文字列の全体がネイティブライブラリに届いた | ネイティブライブラリには最初の U+0000 の手前までが届き、値を含まない警告がログに出ます。空になった値は、空の内容として失敗します（`CLIPBOARD_EMPTY_CONTENT` など） |
| ペーストボードの名前、型識別子、画像ファイルのパスの中の U+0000 | そのままネイティブ層に渡した | ネイティブライブラリを呼ばずに `CLIPBOARD_INVALID_REQUEST`（`The request is invalid.`）で失敗します |
| ペーストボードから読み取った文字列の中の U+0000 | U+0000 のまま返した | U+FFFD になります |
| 同じアプリのほかのネイティブのコードが監視を置き換えたとき | Manager の監視は知らせなしに止まり、置き換えた側の変更は `ClipboardChanged` に出なかった | Manager の監視が知らせなしに止まるのは同じです。置き換えた側が native-toolkit の C ABI で監視していれば、Manager が監視している間（`StartObserving` の成功から `StopObserving` の結果まで）は、その変更も `ClipboardChanged` に出ます。native-toolkit の Swift のライブラリを直接使っていれば、1.13.0 と同じく出ません |

変わらないもの: パッケージのテストが iOS のシミュレーターと実機で確かめている、結果と変更のイベントの値・回数・順（たとえば、`CancelLoads` の結果は取り消した `LoadItem` の結果より先に届き、名前付きのペーストボードへの 1 回の `Copy` で `ClipboardChanged` は 2 回出ます）。実行中の操作をもう一度呼んだときの `CLIPBOARD_BUSY`。Unity のメインスレッドからしか呼べないこと。Editor での `CLIPBOARD_BRIDGE_UNAVAILABLE`。

### セットアップ

#### 名前空間のインポート

`IosClipboardManager` は、iOS の Player と、どのビルドターゲットの Editor でもコンパイルされます。Editor で呼び出してもクラッシュせず、引数が正しい呼び出しは、ネイティブライブラリを呼ばずに `CLIPBOARD_BRIDGE_UNAVAILABLE`（`<operation> is only available on an iOS device.`）で失敗します。Editor でも動くシーンにそのまま置いて構いません。

```csharp
#if UNITY_IOS || UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Clipboard;
#endif
```

ネイティブライブラリは iOS 18.0 以降が必要です。[iOS の要件](index.ja.md#ios-の要件)を見てください。

#### すべての操作が非同期

iOS 側に同期 API はありません。各呼び出しは任意の per-call コールバックを取り、あわせて種類ごとのイベントも発火します。

| メソッド | コールバックの結果型 | イベント |
| --- | --- | --- |
| `Copy` / `Append` / `Clear` / `RemovePasteboard` / `CancelLoads` / `StartObserving` / `StopObserving` | `IosClipboardOperationResult` | `ClipboardOperationCompleted` |
| `Read` | `IosClipboardReadResult` | `ReadCompleted` |
| `ReadData` | `IosClipboardReadDataResult` | `ReadDataCompleted` |
| `GetSnapshot` | `IosClipboardSnapshotResult` | `SnapshotCompleted` |
| `CreatePasteboard` | `IosPasteboardScopeResult` | `PasteboardCreated` |
| `DetectPatterns` | `IosClipboardDetectedPatternsResult` | `PatternsDetected` |
| `DetectValues` | `IosClipboardDetectedValuesResult` | `ValuesDetected` |
| `LoadItem` | `IosClipboardLoadedItemResult` | `ItemLoaded` |
| `CheckForegroundChange` | `IosClipboardForegroundChangeResult` | `ForegroundChangeChecked` |

イベントにはどの呼び出しの結果かを判別する手段がありません。結果を特定のリクエストと対応させる必要がある場合は per-call コールバックを使い、イベントはログや共有 UI の更新にとどめてください。すべての結果型は `IsSuccess` を持ち、失敗時は `Error`（`Code` と `Message` を持つ `IosClipboardErrorInfo`。`Domain` と `NativeCode` は 1.14.0 からいつも `null` です）を返します。

#### メインスレッド限定

すべての public API は Unity のメインスレッドから呼び出す必要があります。他スレッドからの呼び出しは `CLIPBOARD_MAIN_THREAD_REQUIRED` で拒否され、ネイティブ層には到達しません。

#### 同一操作は同時に1本まで

直列化されるのは同一操作だけです。実行中の `LoadItem` にもう1本 `LoadItem` を重ねると `CLIPBOARD_BUSY` で拒否されますが、`Read` と `GetSnapshot` は同時に走ります。[同時実行とBusy拒否](#同時実行とbusy拒否)を参照してください。

#### Manager のライフタイム

`IosClipboardManager.Instance` は初回アクセス時に生成されます。ネイティブライブラリの初期化は要りません。実行中に破棄して作り直す運用には対応していません。破棄後は `IosClipboardManager.IsTerminated` が `true` になり、以降のすべての API が `CLIPBOARD_MANAGER_DESTROYED` を返します。

---

### ペーストボードのスコープ

すべての操作はスコープに対して実行されます。`scope` 引数を省略（`null`）すると general ペーストボードが対象になります。

| スコープ | ファクトリ | 補足 |
| --- | --- | --- |
| General | `IosPasteboardScope.General` | 他アプリと共有されるシステムのペーストボード |
| Named | `IosPasteboardScope.Named(name)` | アプリが名前を決めるペーストボード。`CreatePasteboard` で一度作成する |
| Unique | `IosPasteboardScope.Unique(name)` | 名前をシステムが生成するペーストボード。名前は `CreatePasteboard` の結果から取得する |

`Named` と `Unique` は名前が空白の場合 `ArgumentException` を投げます。ユーザー入力から作る場合は事前に検証してください。

```csharp
#if UNITY_IOS || UNITY_EDITOR
private IosPasteboardScope _scope = IosPasteboardScope.General;

// 名前付きペーストボードを作成し、アクティブなスコープとして保持する。
IosClipboardManager.Instance.CreatePasteboard(
    IosPasteboardCreationRequest.Named("com.jonghyunkim.nativetoolkit.example.sample"),
    result =>
    {
        if (!result.IsSuccess || result.Scope == null)
        {
            Debug.LogError($"CreatePasteboard failed: {result.Error?.Code}");
            return;
        }

        _scope = result.Scope;
    });

// システムが名前を決めるペーストボード。名前は結果からしか分からない。
IosClipboardManager.Instance.CreatePasteboard(
    IosPasteboardCreationRequest.Unique,
    result => _scope = result.IsSuccess && result.Scope != null ? result.Scope : _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CreateNamedPasteboard.png" alt="Example_IosClipboardManager_CreateNamedPasteboard" width="400" />
</p>

Named / Unique のペーストボードは `RemovePasteboard` で削除します。general ペーストボードは削除できず、`CLIPBOARD_CANNOT_REMOVE_GENERAL` で失敗します。

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.RemovePasteboard(_scope, result =>
{
    if (result.IsSuccess)
    {
        _scope = IosPasteboardScope.General;
    }
});
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_RemoveActivePasteboard.png" alt="Example_IosClipboardManager_RemoveActivePasteboard" width="400" />
</p>

> **注意:** `RemovePasteboard` で削除した Named / Unique のペーストボードを読み取ると、`CLIPBOARD_UNAVAILABLE` で失敗します。読み取りでペーストボードが作り直されることはありません。

---

### プレーンテキストのコピー

`Copy` はペーストボードの内容全体を置き換えます。空文字も受理され、失敗にはなりません。

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.Copy(
    IosClipboardContent.PlainText("Hello 日本語 \U0001F680 テスト"),
    _scope,
    options: null,
    onResult: result =>
    {
        if (!result.IsSuccess)
        {
            Debug.LogError($"Copy failed: {result.Error?.Code}");
        }
    });
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyPlainText.png" alt="Example_IosClipboardManager_CopyPlainText" width="400" />
</p>

---

### HTMLテキストのコピー

1つのアイテムに、プレーンテキスト表現と HTML 表現の両方を書き込みます。

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.Copy(
    IosClipboardContent.HtmlText("Hello", "<b>Hello</b>"),
    _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyHtmlText.png" alt="Example_IosClipboardManager_CopyHtmlText" width="400" />
</p>

---

### URLのコピー

有効な URL である必要があります。解釈できない文字列はネイティブ層が `CLIPBOARD_INVALID_URL` を返します。

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.Copy(IosClipboardContent.Url("https://unity.com"), _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyUrl.png" alt="Example_IosClipboardManager_CopyUrl" width="400" />
</p>

---

### 画像ファイルのコピー

パスを指定して画像をコピーします。Android と異なり FileProvider は不要で、読み取れるパスであればそのまま渡せます。存在しないパスは `CLIPBOARD_FILE_NOT_FOUND` になります。

```csharp
#if UNITY_IOS || UNITY_EDITOR
string path = Path.Combine(Application.persistentDataPath, "ios_clipboard_sample_image.png");
File.WriteAllBytes(path, pngBytes);

IosClipboardManager.Instance.Copy(IosClipboardContent.ImageFile(path), _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyImageFile.png" alt="Example_IosClipboardManager_CopyImageFile" width="400" />
</p>

---

### 画像データのコピー

エンコード済みの画像バイト列を、その uniform type identifier とあわせてコピーします。

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.Copy(
    IosClipboardContent.ImageData(pngBytes, "public.png"),
    _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyImageData.png" alt="Example_IosClipboardManager_CopyImageData" width="400" />
</p>

> **注意:** `IosClipboardLoadRequest.Image` による `LoadItem` は画像を再エンコードするため、返るバイト数はコピーしたバイト数と一致しません。バイト単位で一致させたい場合は[データの読み取り](#データの読み取り)を使ってください。

---

### 色のコピー

各成分は有限値である必要があります。`NaN` や無限大は `IosClipboardContent.Color` が呼び出し前に `ArgumentException` を投げます。有限だが `0.0...1.0` の範囲外の値はネイティブ層まで届き、そこで `CLIPBOARD_INVALID_COLOR` になります。

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.Copy(IosClipboardContent.Color(0.2, 0.4, 0.8, 1.0), _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyColor.png" alt="Example_IosClipboardManager_CopyColor" width="400" />
</p>

> **注意:** コピーした色はテキスト用の貼り付け先には現れません。[スナップショット](#スナップショット)の `HasColors` が `true` になることで確認できます。

---

### カスタムデータのコピー

任意の uniform type identifier で生バイト列をコピーします。不正な identifier は `CLIPBOARD_INVALID_TYPE` になります。

```csharp
#if UNITY_IOS || UNITY_EDITOR
byte[] payload = new byte[64];
payload.AsSpan().Fill(0x41);

IosClipboardManager.Instance.Copy(
    IosClipboardContent.CustomData(payload, "public.data"),
    _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyCustomData.png" alt="Example_IosClipboardManager_CopyCustomData" width="400" />
</p>

---

### 複数テキストのコピー

配列の要素ごとに1つのテキストアイテムを書き込みます。個々の要素は空でも構いませんが、空配列は `CLIPBOARD_EMPTY_ITEMS` で失敗します。

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.Copy(
    IosClipboardContent.MultipleText(new[] { "First", string.Empty, "Third" }),
    _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyMultipleText.png" alt="Example_IosClipboardManager_CopyMultipleText" width="400" />
</p>

---

### 複数表現のコピー

1つのアイテムに複数の表現を持たせ、受け取り側のアプリが解釈できる型を選べるようにします。空の辞書は `CLIPBOARD_EMPTY_ITEMS` で失敗します。

```csharp
#if UNITY_IOS || UNITY_EDITOR
var representations = new Dictionary<string, byte[]>
{
    { "public.utf8-plain-text", Encoding.UTF8.GetBytes("LOCALONLY-0001") },
    { "com.jonghyunkim.nativetoolkit.example.custom", payload }
};

IosClipboardManager.Instance.Copy(
    IosClipboardContent.MultiRepresentation(representations),
    _scope);
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyMultiRepresentation.png" alt="Example_IosClipboardManager_CopyMultiRepresentation" width="400" />
</p>

---

### コピーオプション

`IosClipboardCopyOptions` は `Copy` 専用です。`Append` にはオプション引数がありません。

- `LocalOnly` は、Universal Clipboard による近隣デバイスへの受け渡しを行わないようシステムへ要求します。
- `ExpirationDate` は未来の時刻である必要があります。過去の時刻はネイティブ層が `CLIPBOARD_INVALID_EXPIRATION` を返します。
- `IosClipboardCopyOptions.PrivacyPreservingDefault` は `localOnly: true` かつ有効期限なしです。

```csharp
#if UNITY_IOS || UNITY_EDITOR
// この端末の中だけに留める。
IosClipboardManager.Instance.Copy(
    IosClipboardContent.PlainText("LOCALONLY-0001"),
    _scope,
    IosClipboardCopyOptions.Create(localOnly: true));

// 30 秒後に失効させる。
IosClipboardManager.Instance.Copy(
    IosClipboardContent.PlainText("Hello 日本語 \U0001F680 テスト"),
    _scope,
    IosClipboardCopyOptions.Create(localOnly: false, DateTime.UtcNow.AddSeconds(30)));
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CopyExpiring.png" alt="Example_IosClipboardManager_CopyExpiring" width="400" />
</p>

> **注意:** `localOnly` が実際に近隣デバイスへの転送を抑止するかどうかは、1台の端末では確認できません。システムへの要求であって、本パッケージが検証した保証ではない点に留意してください。

---

### 追記

`Append` は内容を置き換えず、アイテムを追加します。オプションは指定できません。

```csharp
#if UNITY_IOS || UNITY_EDITOR
// 呼び出しごとに一意の接尾辞を付け、Read で追記されたアイテムを区別できるようにする。
string marker = "APPENDED-MARKER-" + Guid.NewGuid().ToString("N").Substring(0, 8);

IosClipboardManager.Instance.Append(
    IosClipboardContent.PlainText(marker),
    _scope,
    result => Debug.Log($"Append: {result.IsSuccess}"));
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_AppendPlainText.png" alt="Example_IosClipboardManager_AppendPlainText" width="400" />
</p>

---

### 読み取り

すべてのアイテムを、型識別子と、取得できる場合のテキスト・URL 表現とあわせて読み取ります。

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.Read(_scope, result =>
{
    if (!result.IsSuccess)
    {
        Debug.LogError($"Read failed: {result.Error?.Code}");
        return;
    }

    foreach (IosClipboardItem item in result.Items)
    {
        // item.TypeIdentifiers, item.Text, item.UrlString, item.ImageDataUtType
        Debug.Log($"types: {item.TypeIdentifiers.Count}, hasText: {item.Text != null}");
    }
});
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_Read.png" alt="Example_IosClipboardManager_Read" width="400" />
</p>

> **注意:** general ペーストボードでは、自分が書き込んでいない内容を最初に読むときに iOS のシステム貼り付け許可ダイアログが表示されます。`Read` / `ReadData` / `LoadItem` と検出系 API は内容を読むため対象になります。`GetSnapshot` はどの型が存在するかしか報告しないため、ダイアログは出ません。

---

### データの読み取り

指定した uniform type identifier で格納されている生バイト列を返します。その型を持つアイテムがない場合も成功し、`HasData` が `false` になります。

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.ReadData("public.png", _scope, result =>
{
    if (!result.IsSuccess)
    {
        Debug.LogError($"ReadData failed: {result.Error?.Code}");
        return;
    }

    if (!result.HasData)
    {
        Debug.Log("No item carries public.png");
        return;
    }

    byte[] data = result.Data!;
    Debug.Log($"utType: {result.UtType}, bytes: {result.ByteCount}");
});
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_ReadDataPng.png" alt="Example_IosClipboardManager_ReadDataPng" width="400" />
</p>

> **注意:** 64 MiB を超えるデータは、マネージドのメモリに写す前に `CLIPBOARD_CONTENT_TOO_LARGE` で拒否されます。

---

### スナップショット

内容を読まずに、アイテム数・型識別子・`HasStrings` / `HasUrls` / `HasImages` / `HasColors` のフラグを報告します。`matchingTypes` を渡すと、いずれかの型を持つアイテムの添字が `MatchingItemIndexes` に入ります。渡さない場合 `MatchingItemIndexes` は `null` です。

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.GetSnapshot(_scope, matchingTypes: null, result =>
{
    if (!result.IsSuccess || result.Snapshot == null) return;

    IosClipboardSnapshot snapshot = result.Snapshot;
    Debug.Log($"items: {snapshot.NumberOfItems}, strings: {snapshot.HasStrings}, " +
              $"urls: {snapshot.HasUrls}, images: {snapshot.HasImages}, colors: {snapshot.HasColors}");
});

// 特定の型に絞って問い合わせる。
IosClipboardManager.Instance.GetSnapshot(
    _scope,
    new[] { "public.utf8-plain-text", "public.png" },
    result =>
    {
        IReadOnlyList<int>? matching = result.Snapshot?.MatchingItemIndexes;
        Debug.Log($"matching items: {matching?.Count ?? 0}");
    });
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_Snapshot.png" alt="Example_IosClipboardManager_Snapshot" width="400" />
</p>

---

### アイテムのロード

`LoadItem` は、アイテムをテキスト・URL・画像・ファイルとして実体化するようシステムへ依頼します。ファイルとして受け取れる唯一の API です。

| リクエスト | 結果の `Kind` | 値が入るメンバー |
| --- | --- | --- |
| `IosClipboardLoadRequest.Text` | `Text` | `Text` |
| `IosClipboardLoadRequest.Url` | `Url` | `UrlString` |
| `IosClipboardLoadRequest.Image` | `ImageData` | `Data`、`UtType` |
| `IosClipboardLoadRequest.File(utType)` | `File` | `Path`、`UtType` |

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.LoadItem(IosClipboardLoadRequest.Text, _scope, result =>
{
    if (!result.IsSuccess || result.Item == null)
    {
        Debug.LogError($"LoadItem failed: {result.Error?.Code}");
        return;
    }

    Debug.Log($"kind: {result.Item.Kind}, textLength: {result.Item.Text?.Length ?? 0}");
});
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_LoadText.png" alt="Example_IosClipboardManager_LoadText" width="400" />
</p>

**`File` リクエストで返るファイルは呼び出し側の所有物です。** ネイティブ層はリクエストごとの一時ディレクトリへアイテムをコピーするだけで削除は行いません。使い終わったらアプリ側でそのディレクトリを削除してください。

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.LoadItem(IosClipboardLoadRequest.File("public.data"), _scope, result =>
{
    if (!result.IsSuccess || result.Item?.Path == null) return;

    string path = result.Item.Path;
    try
    {
        long size = new FileInfo(path).Length;
        Debug.Log($"loaded file size: {size}");
    }
    finally
    {
        // このコールのためにネイティブ層が作成したリクエストディレクトリを削除する。
        string? directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
});
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_LoadFile.png" alt="Example_IosClipboardManager_LoadFile" width="400" />
</p>

---

### ロードのキャンセル

`CancelLoads` は実行中のロードを打ち切ります。打ち切られたロードは `CLIPBOARD_CANCELLED` を返します。これは正常な結果であり、エラーとして通知すべきものではありません。

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.LoadItem(IosClipboardLoadRequest.Image, _scope, result =>
{
    if (!result.IsSuccess && result.Error?.Code == "CLIPBOARD_CANCELLED")
    {
        Debug.Log("The load was cancelled on purpose.");
        return;
    }
});

IosClipboardManager.Instance.CancelLoads();
#endif
```

---

### パターン検出

指定したパターンのうち、ペーストボードのテキストに含まれるものを報告します。値そのものは返りません。空のパターン配列は `CLIPBOARD_EMPTY_PATTERNS` で失敗します。

```csharp
#if UNITY_IOS || UNITY_EDITOR
private static readonly IosClipboardDetectionPattern[] AllPatterns =
{
    IosClipboardDetectionPattern.ProbableWebUrl,
    IosClipboardDetectionPattern.ProbableWebSearch,
    IosClipboardDetectionPattern.Number,
    IosClipboardDetectionPattern.Link,
    IosClipboardDetectionPattern.EmailAddress,
    IosClipboardDetectionPattern.PhoneNumber,
    IosClipboardDetectionPattern.PostalAddress,
    IosClipboardDetectionPattern.CalendarEvent,
    IosClipboardDetectionPattern.FlightNumber,
    IosClipboardDetectionPattern.MoneyAmount,
    IosClipboardDetectionPattern.ShipmentTrackingNumber
};

IosClipboardManager.Instance.DetectPatterns(AllPatterns, _scope, result =>
{
    if (!result.IsSuccess) return;

    foreach (IosClipboardDetectionPattern pattern in result.Patterns)
    {
        Debug.Log($"detected: {pattern}");
    }
});
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_DetectPatterns.png" alt="Example_IosClipboardManager_DetectPatterns" width="400" />
</p>

> **注意:** `Number` と `ProbableWebSearch` は、テキスト全体が数値または検索語である場合にのみ報告されます。他のパターンと一緒に数値が含まれているだけのテキストでは検出されません。

---

### 値の検出

検出された値そのものを、カテゴリごとに返します。

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.DetectValues(AllPatterns, _scope, result =>
{
    if (!result.IsSuccess || result.Values == null) return;

    IosClipboardDetectedValues values = result.Values;
    Debug.Log($"patterns: {values.DetectedPatterns.Count}, emails: {values.EmailAddresses.Count}, " +
              $"phones: {values.PhoneNumbers.Count}, addresses: {values.PostalAddresses.Count}, " +
              $"events: {values.CalendarEvents.Count}, flights: {values.FlightNumbers.Count}, " +
              $"money: {values.MoneyAmounts.Count}, shipments: {values.ShipmentTrackingNumbers.Count}, " +
              $"links: {values.Links.Count}");
});
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_DetectValues.png" alt="Example_IosClipboardManager_DetectValues" width="400" />
</p>

> **注意:** 検出された値は利用者の内容そのものです。ログには値ではなく件数を出してください。

---

### 変更の監視

`StartObserving` はスコープに対するシステムの変更通知を購読し、結果を自身のコールバックで返します。以降の変更は `ClipboardChanged` イベントで届きます。

`StartObserving` と `StopObserving` は single-flight キーを共有するため、同時に実行できるのはどちらか一方だけです。片方の実行中にもう片方を呼ぶと `CLIPBOARD_BUSY` で拒否されます。監視中に再度 `StartObserving` を呼ぶと、ネイティブ層が先に旧監視を停止するため、監視が置き換わります。存在しない名前付きペーストボードを監視しようとすると `CLIPBOARD_UNAVAILABLE` になります。

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.StartObserving(
    _scope,
    onChanged: null,
    onStarted: result =>
    {
        if (!result.IsSuccess)
        {
            Debug.LogError($"StartObserving failed: {result.Error?.Code}");
        }
    });

// 画面を離れるときに停止する。
IosClipboardManager.Instance.StopObserving(result => Debug.Log($"StopObserving: {result.IsSuccess}"));
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_StartObserving.png" alt="Example_IosClipboardManager_StartObserving" width="400" />
</p>

> **注意:** 1 回の `Copy` で `ClipboardChanged` が 2 回出ることがあります。1 回目は足された型が無く、2 回目に足された型が入ります。名前付きのペーストボードで確かめた動きです。

> **注意:** `StartObserving` が失敗した場合、監視は行われていない状態になります。ネイティブ層は新しい監視を開始する前に旧監視を停止するため、停止すべきものは残りません。

---

### フォアグラウンド復帰時の変更確認

システムが変更通知を送るのは、アプリがフォアグラウンドにある間だけです。バックグラウンド中に他アプリが行ったコピーは `ClipboardChanged` には届きません。`CheckForegroundChange` はペーストボードの変更カウントを比較し、前回の確認以降に内容が変わったかどうかを報告します。フォアグラウンド復帰時に呼び出してください。

```csharp
#if UNITY_IOS || UNITY_EDITOR
private void OnApplicationPause(bool paused)
{
    if (paused) return;

    IosClipboardManager.Instance.CheckForegroundChange(_scope, result =>
    {
        if (result.IsSuccess && result.Changed)
        {
            Debug.Log("The clipboard changed while the app was in the background.");
        }
    });
}
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_CheckForegroundChange.png" alt="Example_IosClipboardManager_CheckForegroundChange" width="400" />
</p>

---

### クリア

スコープからすべてのアイテムを削除します。

```csharp
#if UNITY_IOS || UNITY_EDITOR
IosClipboardManager.Instance.Clear(_scope, result => Debug.Log($"Clear: {result.IsSuccess}"));
#endif
```

<p align="center">
    <img src="images/ios/clipboard/Example_IosClipboardManager_ClearActiveScope.png" alt="Example_IosClipboardManager_ClearActiveScope" width="400" />
</p>

---

### 同時実行とBusy拒否

直列化されるのは**同一操作**だけです。実行中の操作に同じ操作を重ねると、その2本目は即座に `CLIPBOARD_BUSY` で拒否されます。1本目は影響を受けず、通常どおり完了します。異なる操作は同時に走るため、結果が発行順とは異なる順序で届くことがあります。

```csharp
#if UNITY_IOS || UNITY_EDITOR
// 1本目の実行中に発行した2本目の LoadItem は CLIPBOARD_BUSY で拒否される。
IosClipboardManager.Instance.LoadItem(IosClipboardLoadRequest.Text, _scope, first =>
    Debug.Log($"first: {first.IsSuccess}"));

IosClipboardManager.Instance.LoadItem(IosClipboardLoadRequest.Text, _scope, second =>
    Debug.Log($"second: {second.Error?.Code}"));  // CLIPBOARD_BUSY
#endif
```

結果だけからは、どの呼び出しのものかを判別できません。複数の呼び出しが並行しうる場合は、発行側のクロージャに呼び出しの識別子を持たせてください。

```csharp
#if UNITY_IOS || UNITY_EDITOR
int sequence = ++_sequence;
IosClipboardManager.Instance.Read(_scope, result =>
    Debug.Log($"#{sequence} read: {result.IsSuccess}"));
#endif
```

---

### イベントの受信

`OnEnable` で購読し、`OnDisable` で解除します。あわせて `OnDisable` で監視も停止し、非表示の画面が変更を受け取り続けないようにしてください。

```csharp
private void OnEnable()
{
#if UNITY_IOS || UNITY_EDITOR
    var manager = IosClipboardManager.Instance;
    manager.ClipboardOperationCompleted += OnClipboardOperationCompleted;
    manager.ClipboardChanged += OnClipboardChanged;
#endif
}

private void OnDisable()
{
#if UNITY_IOS || UNITY_EDITOR
    var manager = IosClipboardManager.Instance;
    manager.StopObserving();
    manager.ClipboardOperationCompleted -= OnClipboardOperationCompleted;
    manager.ClipboardChanged -= OnClipboardChanged;
#endif
}

#if UNITY_IOS || UNITY_EDITOR
private void OnClipboardOperationCompleted(IosClipboardOperationResult result)
{
    Debug.Log($"[event] {result.Operation}: {result.IsSuccess}, code: {result.Error?.Code}");
}

private void OnClipboardChanged(IosClipboardChangeEvent changeEvent)
{
    // Kind: Changed, ChangedDetectedOnForeground, Removed, Unknown のいずれか。
    Debug.Log($"[event] {changeEvent.Kind}, added: {changeEvent.TypesAdded.Count}, " +
              $"removed: {changeEvent.TypesRemoved.Count}");
}
#endif
```

`IosClipboardOperationResult.Operation` に入る値は、`IosClipboardManager.OperationCopy` / `OperationAppend` / `OperationClear` / `OperationRemovePasteboard` / `OperationCancelLoads` / `OperationStartObserving` / `OperationStopObserving` の各定数です。

> **注意:** 自アプリ自身の変更では、変更通知がコピーのコールバックより先に届くことがあります。両方が同じ UI 要素へ書き込む場合、イベントが原因側のコピーの結果を上書きします。

---

### エラーハンドリング

失敗はすべて `IosClipboardErrorInfo` を伴います。`Code` は安定しており分岐に使えます。`Message` はログ用です。`Domain` と `NativeCode` は 1.14.0 からいつも `null` です（ネイティブライブラリはエラーの番号しか返しません）。

```csharp
#if UNITY_IOS || UNITY_EDITOR
// 空配列: CLIPBOARD_EMPTY_ITEMS。
IosClipboardManager.Instance.Copy(
    IosClipboardContent.MultipleText(Array.Empty<string>()),
    _scope,
    options: null,
    onResult: result => Debug.Log(result.Error?.Code));

// 存在しないファイル: CLIPBOARD_FILE_NOT_FOUND。
IosClipboardManager.Instance.Copy(
    IosClipboardContent.ImageFile("/nonexistent/ios-clipboard-missing.png"), _scope);

// 不正な uniform type identifier: CLIPBOARD_INVALID_TYPE。
IosClipboardManager.Instance.Copy(
    IosClipboardContent.CustomData(payload, "not a uti"), _scope);

// 不正な URL: CLIPBOARD_INVALID_URL。
IosClipboardManager.Instance.Copy(IosClipboardContent.Url("not a valid url"), _scope);

// 有限だが 0.0...1.0 の範囲外: CLIPBOARD_INVALID_COLOR。
IosClipboardManager.Instance.Copy(IosClipboardContent.Color(1.5, 0.0, 0.0, 1.0), _scope);

// general は削除できない: CLIPBOARD_CANNOT_REMOVE_GENERAL。
IosClipboardManager.Instance.RemovePasteboard(IosPasteboardScope.General);

// 空のパターン配列: CLIPBOARD_EMPTY_PATTERNS。ネイティブ層に到達する前に返る。
IosClipboardManager.Instance.DetectPatterns(
    Array.Empty<IosClipboardDetectionPattern>(), _scope);
#endif
```

ネイティブ層が返すコード:

| エラーコード | 意味 |
| --- | --- |
| `CLIPBOARD_EMPTY_CONTENT` | テキスト・データ・表現の値が空 |
| `CLIPBOARD_EMPTY_ITEMS` | `texts` 配列または表現の辞書が空 |
| `CLIPBOARD_EMPTY_PATTERNS` | 検出パターンが未指定 |
| `CLIPBOARD_INVALID_URL` | URL 文字列を解釈できない |
| `CLIPBOARD_INVALID_TYPE` | `utType` または表現のキーが uniform type identifier として不正 |
| `CLIPBOARD_INVALID_NAME` | ペーストボード名が使用できない |
| `CLIPBOARD_INVALID_COLOR` | 色成分が `0.0...1.0` の範囲外 |
| `CLIPBOARD_INVALID_IMAGE_DATA` | 画像データをデコードできない |
| `CLIPBOARD_INVALID_EXPIRATION` | `ExpirationDate` が未来の時刻でない |
| `CLIPBOARD_INVALID_REQUEST` | リクエスト自体が拒否された。個別の理由は返らない |
| `CLIPBOARD_CONTENT_TOO_LARGE` | 内容が上限（64 MiB）を超えている |
| `CLIPBOARD_FILE_NOT_FOUND` | 指定した画像ファイルが存在しない |
| `CLIPBOARD_IMAGE_LOAD_FAILED` | 画像を読み込めない |
| `CLIPBOARD_IMAGE_ENCODE_FAILED` | 貼り付けた画像をエンコードできない |
| `CLIPBOARD_UNAVAILABLE` | 要求したペーストボードが存在しない |
| `CLIPBOARD_CANNOT_REMOVE_GENERAL` | general スコープに対する `RemovePasteboard` |
| `CLIPBOARD_NO_MATCHING_ITEM` | 要求した型に一致するアイテムがない |
| `CLIPBOARD_LOAD_FAILED` | アイテムをロードできない |
| `CLIPBOARD_UNEXPECTED_TYPE` | 要求した型へ変換できない |
| `CLIPBOARD_FILE_COPY_FAILED` | 一時ディレクトリへのコピーに失敗 |
| `CLIPBOARD_CANCELLED` | ロードが打ち切られた。正常な結果であり、通知すべき失敗ではない |
| `CLIPBOARD_TIMED_OUT` | 検出・アイテムのロード・画像コーデックが時間制限を超えた |
| `CLIPBOARD_DETECTION_FAILED` | システム側で検出処理が失敗 |
| `CLIPBOARD_UNKNOWN` | 分類できないシステムエラー |

Unity 側で、ネイティブ呼び出しの前または代わりに返るコード:

| エラーコード | 意味 |
| --- | --- |
| `CLIPBOARD_BUSY` | 同一操作が実行中 |
| `CLIPBOARD_BRIDGE_UNAVAILABLE` | iOS 実機で実行されていない（Editor を含む）、またはネイティブライブラリの呼び出しが例外を投げた（`<operation> could not be started.`） |
| `CLIPBOARD_MAIN_THREAD_REQUIRED` | Unity のメインスレッド以外から呼び出された |
| `CLIPBOARD_MANAGER_DESTROYED` | Manager が破棄済み。実行中の再生成には対応していない |
| `CLIPBOARD_INVALID_REQUEST` | 必須引数が `null`、ペーストボードの名前・型識別子・画像ファイルのパスに U+0000 が含まれる、または検出パターンが定義済みの値でない |
| `CLIPBOARD_EMPTY_PATTERNS` | 空のパターン配列。ネイティブ呼び出し前に拒否 |
| `CLIPBOARD_CONTENT_TOO_LARGE` | `ReadData` が 64 MiB を超えるデータを返した |
| `CLIPBOARD_UNKNOWN` | ネイティブライブラリから結果を読み取れない、または `DetectValues` の結果をパースできない |

結果として返らず、生成時点で例外になる入力もあります。これらはユーザー入力から作る前に検証してください。

| ファクトリ | 例外 |
| --- | --- |
| `IosPasteboardScope.Named` / `Unique`、`IosPasteboardCreationRequest.Named` | 名前が空白の場合 `ArgumentException` |
| `IosClipboardContent.Color` | 成分が `NaN` または無限大の場合 `ArgumentException` |
| その他の `IosClipboardContent` ファクトリ、`IosClipboardLoadRequest.File` | 引数が `null` の場合 `ArgumentNullException` |

## macOS

### 1.15.0 での変更

1.15.0 から、macOS のクリップボードは 1.x の Unity 向けのブリッジではなく、native-toolkit の C ABI 2.0.0（`mac-native-toolkit-capi-2.0.0.xcframework`）で動きます。型の名前、`MacClipboardManager` のメソッドとイベント、引数と既定値、内容・スコープ・オプション・結果の型、`MacClipboardErrorCodes` の番号は変わりません。型の名前空間は変わりました。直すところと、1.14.0 と動きが違うところは次のとおりです。

#### コードの直し方

- macOS のコードの `using JonghyunKim.NativeToolkit.Runtime.Clipboard;` を `using JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard;` に書き換えてください。完全修飾名で書いたところも同じように直してください。型の名前（`MacClipboardManager`、`MacClipboardContent` など）は変わりません。
- 古い名前空間 `JonghyunKim.NativeToolkit.Runtime.Clipboard` は残っているので、古い `using` の行はどの OS でもそのままコンパイルされます。ただし、その中に macOS のクリップボードの型はもうありません。古い行だけで `Mac*` の型を使っているところはコンパイルに失敗するので、新しい行を足してください（古い行は消してかまいません）。1.13.0 と 1.14.0 の案内に従って、Android・iOS・Windows の行と一緒に macOS のために残した行も同じです。
- **`MacClipboardJsonBuilder` を削除しました。** 1.14.0 の Manager は、このビルダーでブリッジに送る JSON を組み立てていました。1.15.0 の Manager は、内容・スコープ・オプションをそのまま C ABI に渡します。このビルダー（`BuildContentJson`、`BuildScopeJson` など）を呼んでいたコードは、同じ `MacClipboardContent`、`MacPasteboardScope`、`MacClipboardCopyOptions`、`MacPasteboardOwnership`、`MacPasteboardCreationRequest`、型の一覧、`MacClipboardDetectionPattern` を、対応する `MacClipboardManager` のメソッドに渡す形に直してください。JSON の文字列を返す代わりの API はありません。
- Unity は自動では直しません。API Updater はこのパッケージの型への参照を書き換えないので、1.14.0 の名前空間のままのスクリプトはコンパイルに失敗します。このページの例のように `#if UNITY_STANDALONE_OSX || UNITY_EDITOR` の中に書いたコードは Editor でもコンパイルされるので、エラーは Unity がスクリプトをコンパイルした時点で出ます。`#if UNITY_STANDALONE_OSX && !UNITY_EDITOR` の中に書いたコードは macOS の Player をビルドするときにだけコンパイルされるので、エラーもそのときにだけ出ます。

#### macOS の全機能に共通の破壊的変更

- **1.x のネイティブライブラリを同梱しなくなりました。** `UnityMacPlugin.framework`（1.x の Unity 向けブリッジ）を外しました。パッケージに入っているのは `mac-native-toolkit-2.0.0.xcframework` と `mac-native-toolkit-capi-2.0.0.xcframework`（native-toolkit の C ABI 2.0.0）です。1.x のブリッジを直接呼んでいたコードは動きません。1.14.0 で「Configure Xcode Project」を当てたプロジェクトのように、1.x のライブラリ（`unity-mac-native-toolkit-1.3.0.xcframework`）を参照したままの Xcode プロジェクトに「Append」で書き出すと、ビルドは止まります。「Replace」で書き出すか、新しいフォルダーに書き出してください。
- **「Configure Xcode Project」は無くなりました。** メニューの Tools > Native Toolkit > macOS > Configure Xcode Project と、そのウィンドウ、公開の `MacFrameworkPatcher` を削除しました。書き出しのたびに、ビルドの後の処理が 2 つのライブラリのリンクと埋め込み、通知の準備（`Main.cpp`）を行います。
- **「Create Xcode Project」が必要です。** macOS のビルドは、Build Profile（または Build Settings）の Create Xcode Project を有効にして、書き出した Xcode プロジェクトからアプリを組んでください。macOS の Editor では、無効のままだと、macOS の機能を使わないアプリでも、ビルドは最初にメッセージを出して止まります。Test Runner で macOS の Player に向けてテストを走らせるときのビルドも同じです（コードから読んだもので、確かめていません）。Windows の Editor ではビルドは止まりませんが、できたアプリでは macOS の機能がすべて「使えない」の失敗になります（[macOS の要件](index.ja.md#macos-の要件)を見てください）。
- **macOS 15.0 以降が必要です。** Player Settings > Other Settings > Minimum macOS Version（または使っているビルドプロファイルの同じ設定）が 15.0 より低いと、ビルドはメッセージを出して止まります。[macOS の要件](index.ja.md#macos-の要件)を見てください。

#### 1.14.0 との動作の違い

| 場面 | 1.14.0 | 1.15.0 |
| --- | --- | --- |
| システムが内容を検出できなかったとき（たとえばプレーンテキストの `DetectMetadata`） | `DetectionFailed`（1515）で失敗した | `DetectionDenied`（1514）で失敗します。ユーザーが拒否していなくても 1514 です。`DetectPatterns` と `DetectValues` が同じ理由で失敗したときも 1514 になりますが、確かめたのはプレーンテキストの `DetectMetadata` だけです |
| `DetectPatterns`・`DetectValues` に `MacClipboardDetectionPattern` に無い値（`(MacClipboardDetectionPattern)99` など）を渡したとき | `BridgeUnavailable`（9002）で失敗した | `InvalidRequest`（9005）で失敗します。1.14.0 と同じく、ネイティブライブラリは呼ばず、同じ操作の実行中の扱いにもなりません |
| ペーストボードの名前に U+0000 があるとき（`MacPasteboardScope.Named("a\0b")` などのスコープを渡した操作と、`MacPasteboardCreationRequest.Named("a\0b")` の `CreatePasteboard`） | U+0000 の後ろも含む名前のまま受け付けた | `InvalidPasteboardName`（1505）で失敗します。ネイティブライブラリは呼ばず、同じ操作の実行中の扱いにもなりません |
| `Snapshot` の `matchingTypes` に U+0000 を含む型があるとき | 確かめていません | その型を除いて絞ります。残る型が無ければ絞らずに調べ、`ItemTypes` と `ChangeCount` は返りますが、`MatchingItemIndexes` は空になります |
| 失敗の `Message`（1501〜1599） | ネイティブライブラリが組み立てた文で、項目の番号、型識別子、ペーストボードの名前などの値を含むことがあった | 番号ごとに決まった英語の文です（下の表）。値は含みません。`Code` は 1.14.0 と同じなので、分岐には `Code` を使ってください |
| 同じフレームで、同じスコープの監視を `StartObserving` で開始し直し、続けて `CheckForegroundChange` を呼んだとき | 開始し直しが先に基準の changeCount を今の値に戻すので、`Changed` は `false` だった | 開始し直しの中の確かめが後に走るので、前の基準の後に変更があれば `Changed` が `true` になることがあります。1.14.0 と 1.15.0 のどちらも、動かして確かめてはいません |

1.15.0 の `Message` は次のとおりです。

| `Code` | `Message` |
| --- | --- |
| 1302 | `Bridge contract violation: A required argument was missing.`（1.14.0 と同じ） |
| 1501 | `No clipboard content was provided.` |
| 1502 | `A clipboard item has no representations.` |
| 1503 | `No detection patterns were specified.` |
| 1504 | `Invalid uniform type identifier.` |
| 1505 | `Invalid pasteboard name.` |
| 1506 | `Clipboard content is too large.` |
| 1507 | `Pasteboard is unavailable.` |
| 1508 | `Standard pasteboard cannot be released.` |
| 1509 | `The pasteboard rejected the write operation.` |
| 1510 | `The pasteboard rejected the append operation.` |
| 1511 | `Pasteboard ownership was lost. Append is only possible while this app owns the pasteboard.` |
| 1512 | `The type filter must not be empty. Pass nil to disable filtering.` |
| 1513 | `Pasteboard detection requires macOS 15.4 or later.` |
| 1514 | `The user denied access to the pasteboard contents.`（ユーザーが拒否していないときも、この文です） |
| 1515 | `Pasteboard detection failed.` |
| 1523 | `Invalid configuration.` |
| 1599 | `An unknown clipboard error occurred.` |
| 9005（パターンに無い値） | `patterns contain a value outside MacClipboardDetectionPattern.` |

初めての `StartObserving` と、別のスコープへの開始し直しでは、新しい監視が有効になる前に起きた変更は `ClipboardChanged` に出ないことがあります。有効になった後の変更は、開始の結果が届く前に起きたものでも届くことがあります。1.14.0 もこれを約束していませんでした。

1.14.0 のマニュアルは「追いつきは 1 件にまとめられません」（バックグラウンドの間に 3 回変更があれば 3 件のイベントが届く）と書いていましたが、誤りでした。1.14.0 でも、戻ったときに届くイベントは 1 件で、changeCount は最後の変更の値です（1.14.0 と 1.15.0 の両方を macOS 15 と 26 の仮想マシンで確かめました）。クリップボード履歴のような機能では、前面にない間の変更は最後の 1 つしか拾えません。

変わらないもの: パッケージのテストが macOS 15 と 26 の仮想マシンで確かめている、各操作の結果とイベントの値・回数・順（changeCount の値と、上の表のものを除く）。たとえば、`Append` の成功で changeCount が変わらないこと、解放したペーストボードの `Read` がアイテム 0 件の成功になること、無い型や正しくない型の `ReadData` が `Data == null` の成功になること、空の `matchingTypes` の 1512、範囲外の監視の間隔（0 を含む）の 1523、失敗した開始し直しの後も前の監視が続くこと。実行中の操作をもう一度呼んだときの `Busy`（9001。項目 0 の `Copy` のように内容の確かめで失敗する呼び出しも、結果が届くまでは実行中の扱いです）。Unity のメインスレッドからしか呼べないこと（9003）。Editor での `BridgeUnavailable`（9002）。32 MiB の上限（9007・9006）。`ReadData` の型を最初の U+0000 の手前までで扱うこと。9001〜9007 の `Message`。1.15.0 で確かめていないもの: ほかのアプリが 32 MiB を超えて置いた内容の `Read`（9006 になる道は Editor のテストで確かめました）と、Universal Clipboard への受け渡し（`localOnly` を C ABI に渡す向きは Editor のテストで確かめました）。

### セットアップ

#### 名前空間のインポート

`MacClipboardManager` は macOS の Player と Editor（`UNITY_STANDALONE_OSX || UNITY_EDITOR`）でコンパイルされるので、このページの例はビルドターゲットに関係なく Editor でもコンパイルできます。エディタで呼び出してもクラッシュはしません。すべての操作はネイティブライブラリに触れず、その場で `BridgeUnavailable`（9002）の失敗を返すため、エディタでも動くシーンに同じコードを置いたままにできます。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Clipboard;
#endif
```

ネイティブ層の対象は macOS 15 以降です。3 つの操作だけは macOS 15.4 が必要です。[パターンの検出](#パターンの検出) を参照してください。

#### すべての操作は非同期

macOS に同期 API はありません。各呼び出しは省略可能なコールバックを受け取り、あわせて同種の呼び出しごとに発火するイベントも通知します。

| メソッド | コールバックの結果 | イベント |
| --- | --- | --- |
| `Copy`, `Append` | `MacClipboardOwnershipResult` | `OwnershipChanged` |
| `Read` | `MacClipboardReadResult` | `ReadCompleted` |
| `ReadData` | `MacClipboardReadDataResult` | `ReadDataCompleted` |
| `Snapshot` | `MacClipboardSnapshotResult` | `SnapshotCompleted` |
| `Clear` | `MacClipboardChangeCountResult` | `ClearCompleted` |
| `CreatePasteboard` | `MacPasteboardScopeResult` | `PasteboardCreated` |
| `RemovePasteboard`, `StartObserving`, `StopObserving` | `MacClipboardOperationResult` | `ClipboardOperationCompleted` |
| `DetectPatterns` | `MacClipboardDetectedPatternsResult` | `PatternsDetected` |
| `DetectValues` | `MacClipboardDetectedValuesResult` | `ValuesDetected` |
| `DetectMetadata` | `MacClipboardDetectedMetadataResult` | `MetadataDetected` |
| `GetAccessBehavior` | `MacClipboardAccessBehaviorResult` | `AccessBehaviorChecked` |
| `CheckForegroundChange` | `MacClipboardForegroundChangeResult` | `ForegroundChangeChecked` |
| （監視） | `MacClipboardChangeEvent` | `ClipboardChanged` |

イベントからはどの呼び出しに対応するものかを判別できません。結果を特定のリクエストに紐づける必要があるときは必ずコールバックを使い、イベントはログや共有 UI の更新にとどめてください。すべての結果は `IsSuccess` を持ち、失敗時は `Error`（`int Code` と `string Message` を持つ `MacClipboardErrorInfo`）を返します。

#### メインスレッド専用

すべての公開 API は Unity のメインスレッドから呼び出す必要があります。それ以外のスレッドからの呼び出しは `MainThreadRequired`（9003）で拒否され、ネイティブ層には到達しません。コールバックとイベントは常にメインスレッドで届くため、その中で Unity の API をそのまま呼べます。

#### 操作ごとに同時 1 件

呼び出しは操作単位で直列化されます。実行中の `Read` があるときに 2 件目の `Read` を出すと `Busy`（9001）で拒否されますが、`Read` と `Snapshot` は同時に走ります。`StartObserving` と `StopObserving` は 1 つのキーを共有するため、片方の応答待ち中にもう片方を開始することはできません。

#### マネージャーの寿命

`MacClipboardManager.Instance` は初回アクセス時にマネージャーを生成し、ネイティブ層は最初の呼び出しで初期化されます。実行中に破棄して再生成することはできません。一度破棄されると `MacClipboardManager.IsTerminated` が `true` になり、以降すべての API が `ManagerDestroyed`（9004）を返します。

---

### ペーストボードのスコープ

すべての操作はスコープに対して実行されます。`scope` パラメータを省略（`null`）すると一般ペーストボードが対象になります。

| スコープ | ファクトリ | 説明 |
| --- | --- | --- |
| General | `MacPasteboardScope.General` | 他アプリと共有されるシステムのペーストボード。 |
| Named | `MacPasteboardScope.Named(name)` | アプリが名前を決めるペーストボード。`CreatePasteboard` で一度作成する。 |
| Unique | `MacPasteboardScope.Unique(name)` | 名前をシステムが生成するペーストボード。名前は `CreatePasteboard` の結果から受け取る。 |

`Named` と `Unique` は名前が空文字または空白のみの場合に `ArgumentException` を投げます。ネイティブ層はそうした名前をそのまま受け入れ、意図しないペーストボードを操作してしまうため、この検査は C# 側にしかありません。スコープを組み立てる前に入力を検証してください。名前に U+0000 があるスコープは、例外ではなく `InvalidPasteboardName`（1505）の失敗になります。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
private MacPasteboardScope _scope = MacPasteboardScope.General;

// 名前付きペーストボードを作成し、アクティブなスコープとして保持する。
MacClipboardManager.Instance.CreatePasteboard(
    MacPasteboardCreationRequest.Named("com.jonghyunkim.nativetoolkit.example.sample"),
    result =>
    {
        if (!result.IsSuccess || result.Scope == null)
        {
            Debug.LogError($"CreatePasteboard failed: {result.Error?.Code}");
            return;
        }

        _scope = result.Scope;
    });

// システムが名前を決めるペーストボード。名前は結果からしか分からない。
MacClipboardManager.Instance.CreatePasteboard(
    MacPasteboardCreationRequest.Unique,
    result => _scope = result.IsSuccess && result.Scope != null ? result.Scope : _scope);
#endif
```

<p align="center">
    <img src="images/mac/clipboard/Example_MacClipboardManager_CreateNamedPasteboard.png" alt="Example_MacClipboardManager_CreateNamedPasteboard" width="800" />
</p>

名前付き・ユニークなペーストボードは `RemovePasteboard` で解放します。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.RemovePasteboard(_scope, result =>
{
    if (result.IsSuccess)
    {
        _scope = MacPasteboardScope.General;
    }
});
#endif
```

> **注意:** `RemovePasteboard` が破棄するのは名前ではなく内容です。解放済みのスコープを読むと成功し、アイテム 0 件が返ります。エラーを待つのではなく、空の読み出しを「もう無い」と解釈してください。

標準のペーストボードは解放できません。`general` / `font` / `ruler` / `find` / `drag` はいずれも `CannotReleaseStandardPasteboard`（1508）で失敗します。判定は名前で行われるため、この 5 つの名前を `Unique` スコープとして渡しても同じように失敗します。

名前付き・ユニークなペーストボードはプロセス終了後もペーストボードサーバー上に残ります。不要になったユニークなペーストボードは明示的に解放し、機密データを名前付きペーストボードに置かないでください。

---

### プレーンテキストのコピー

`Copy` はペーストボードの内容を丸ごと置き換え、[追記](#追記-1) が必要とする `MacPasteboardOwnership` を返します。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
private MacPasteboardOwnership? _ownership;

MacClipboardManager.Instance.Copy(
    MacClipboardContent.PlainText("Hello macOS clipboard"),
    _scope,
    options: null,
    onResult: result =>
    {
        if (!result.IsSuccess)
        {
            Debug.LogError($"Copy failed: {result.Error?.Code}");
            return;
        }

        _ownership = result.Ownership;
    });
#endif
```

---

### HTML テキストのコピー

1 つのアイテムは複数の表現を持てます。`Html` は `public.html` を書き込み、フォールバックを渡した場合は同じアイテムに `public.utf8-plain-text` も書き込みます。HTML を扱えないアプリでも読める文字列が残ります。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.Copy(
    MacClipboardContent.Single(MacClipboardContentItem.Html("<b>Hello</b>", "Hello")),
    _scope,
    options: null,
    onResult: result => _ownership = result.IsSuccess ? result.Ownership : _ownership);
#endif
```

---

### URL のコピー

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.Copy(
    MacClipboardContent.Single(MacClipboardContentItem.Url("https://unity.com")),
    _scope,
    options: null,
    onResult: result => _ownership = result.IsSuccess ? result.Ownership : _ownership);
#endif
```

---

### カスタムデータのコピー

アプリが定義した uniform type identifier で生のバイト列を書き込みます。他のアプリはこの型を認識しません。それが狙いで、自分のシーンやプロセスの間でデータを受け渡すために使います。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
byte[] payload = System.Text.Encoding.UTF8.GetBytes("{\"level\":12}");

MacClipboardManager.Instance.Copy(
    MacClipboardContent.Single(MacClipboardContentItem.Data(
        "com.jonghyunkim.nativetoolkit.example.custom", payload)),
    _scope,
    options: null,
    onResult: result => _ownership = result.IsSuccess ? result.Ownership : _ownership);
#endif
```

---

### 複数アイテムのコピー

`Multiple` は複数のアイテムを順番に書き込みます。受け取る側がそれをどう扱うかは受け取る側の判断です。リッチテキストのビューはすべてを読み、1 行の入力欄はたいてい先頭だけを使います。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.Copy(
    MacClipboardContent.Multiple(new[]
    {
        MacClipboardContentItem.PlainText("Hello macOS clipboard"),
        MacClipboardContentItem.Url("https://unity.com"),
    }),
    _scope,
    options: null,
    onResult: result => _ownership = result.IsSuccess ? result.Ownership : _ownership);
#endif
```

---

### 複数表現のコピー

同じ内容の複数の表現を 1 つのアイテムに入れます。受け取る側が好みの型を選びます。

`MacClipboardContentItem` に public なコンストラクタはありません。`FromRepresentations` が汎用のファクトリで、型からバイト列への辞書を受け取り、そのすべてを 1 つのアイテムにまとめます。名前付きのファクトリでは作れない型の組み合わせはこれで作ります。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
var representations = new Dictionary<string, byte[]>
{
    [MacClipboardTypes.PlainText] = System.Text.Encoding.UTF8.GetBytes("Hello"),
    [MacClipboardTypes.Html] = System.Text.Encoding.UTF8.GetBytes("<b>Hello</b>"),
};

MacClipboardManager.Instance.Copy(
    MacClipboardContent.Single(MacClipboardContentItem.FromRepresentations(representations)),
    _scope,
    options: null,
    onResult: result => _ownership = result.IsSuccess ? result.Ownership : _ownership);
#endif
```

---

### コピーのオプション: ローカル限定

`MacClipboardCopyOptions` は、書き込みを Universal Clipboard 経由でユーザーの他の Apple デバイスに渡すかどうかを制御します。

| オプション | 意味 |
| --- | --- |
| `MacClipboardCopyOptions.PrivacyPreservingDefault` | `localOnly: true`。この Mac の中だけに留まります。 |
| `MacClipboardCopyOptions.Create(false)` | 同じ Apple アカウントでサインインした近くのデバイスに渡されます。 |
| `null` | システムの既定に従います。 |

どちらの挙動も 1.14.0 の実機で確認済みです。`localOnly: false` では別デバイスにテキストが現れ、`localOnly: true` では別デバイスの内容が変わりません。1.15.0 では別のデバイスでは確かめていません。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
// アクセストークンをこの Mac の中だけに留める。
MacClipboardManager.Instance.Copy(
    MacClipboardContent.PlainText("Hello macOS clipboard (localOnly true, local)"),
    _scope,
    MacClipboardCopyOptions.PrivacyPreservingDefault,
    result => _ownership = result.IsSuccess ? result.Ownership : _ownership);

// 招待コードをユーザーの iPhone にも届ける。
MacClipboardManager.Instance.Copy(
    MacClipboardContent.PlainText("Hello macOS clipboard (localOnly false, shared)"),
    _scope,
    MacClipboardCopyOptions.Create(false),
    result => _ownership = result.IsSuccess ? result.Ownership : _ownership);
#endif
```

---

### 追記

`Append` は既存の内容を消さずにアイテムを追加します。直前の `Copy` が返した `MacPasteboardOwnership` が必要です。

`Append` には、もう一方の書き込み経路と違い、実務上重要な性質が 2 つあります。

- **所有権が検査されます。** 途中で他のアプリがコピーすると、黙って無視されるのではなく `OwnershipLost`（1511）で失敗します。
- **成功した追記では changeCount が変わりません。** そのため同じ ownership を次の追記にそのまま使えます。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
if (_ownership != null)
{
    MacClipboardManager.Instance.Append(
        MacClipboardContent.PlainText("Hello macOS clipboard"),
        _ownership,
        result =>
        {
            if (!result.IsSuccess)
            {
                // 1511: 他のアプリがペーストボードを取得した。Copy し直して所有権を取り戻す。
                Debug.LogError($"Append failed: {result.Error?.Code}");
                return;
            }

            _ownership = result.Ownership;
        });
}
#endif
```

---

### 読み出し

`Read` はすべてのアイテムをその全表現とともに返し、あわせて読み出し時点の changeCount を返します。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.Read(_scope, result =>
{
    if (!result.IsSuccess || result.Contents == null)
    {
        Debug.LogError($"Read failed: {result.Error?.Code}");
        return;
    }

    MacClipboardReadContents contents = result.Contents;
    Debug.Log($"items: {contents.Items.Count}, changeCount: {contents.ChangeCount}");

    foreach (MacClipboardItem item in contents.Items)
    {
        if (item.Representations.TryGetValue(MacClipboardTypes.PlainText, out byte[] bytes))
        {
            string text = System.Text.Encoding.UTF8.GetString(bytes);
            // テキストを使う。
        }
    }
});
#endif
```

<p align="center">
    <img src="images/mac/clipboard/Example_MacClipboardManager_Read.png" alt="Example_MacClipboardManager_Read" width="800" />
</p>

> **注意:** 返ってくる内容は書き込んだ内容の鏡ではありません。リッチテキストをコピーするアプリは独自に追加の表現を宣言するため、1 つのアイテムが `public.rtf` と `public.utf8-plain-text` と `public.utf16-external-plain-text` を同時に持つことがあります。必要な型だけを要求し、それ以外は無視してください。**表現の数や、書き込んだ内容との完全一致で分岐を書かないでください。**

---

### 型を指定した読み出し

`ReadData` は 1 つの型のバイト列を返します。**その型が存在しない場合も、型識別子として不正な場合も、失敗ではなく `Data == null` の成功**になります。`IsSuccess` ではなく `Data` を検査してください。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.ReadData(MacClipboardTypes.PlainText, _scope, result =>
{
    if (!result.IsSuccess)
    {
        Debug.LogError($"ReadData failed: {result.Error?.Code}");
        return;
    }

    if (result.Data == null)
    {
        // ペーストボードにプレーンテキストが無い。これはエラーではない。
        return;
    }

    string text = System.Text.Encoding.UTF8.GetString(result.Data);
});
#endif
```

<p align="center">
    <img src="images/mac/clipboard/Example_MacClipboardManager_ReadData.png" alt="Example_MacClipboardManager_ReadData" width="800" />
</p>

空文字の `utType` は別扱いで、`ContractViolation`（1302）で失敗します。

---

### スナップショット

`Snapshot` はペイロードを読まずに、どの型が存在するかだけを報告します。バイト列を取り出す前に、貼り付ける価値があるかを判断するために使います。

`matchingTypes` は報告される型を絞り込みません。指定した型を 1 つ以上持つアイテムの番号が `MatchingItemIndexes` に入るだけです。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.Snapshot(
    new[] { MacClipboardTypes.PlainText, MacClipboardTypes.Html },
    _scope,
    result =>
    {
        if (!result.IsSuccess || result.Snapshot == null)
        {
            Debug.LogError($"Snapshot failed: {result.Error?.Code}");
            return;
        }

        MacClipboardSnapshot snapshot = result.Snapshot;
        Debug.Log($"items: {snapshot.ItemTypes.Count}, " +
                  $"matching: {snapshot.MatchingItemIndexes.Count}, " +
                  $"changeCount: {snapshot.ChangeCount}");
    });
#endif
```

<p align="center">
    <img src="images/mac/clipboard/Example_MacClipboardManager_Snapshot.png" alt="Example_MacClipboardManager_Snapshot" width="800" />
</p>

空の配列は「フィルタなし」ではありません。`EmptyTypeFilter`（1512）で失敗します。フィルタを掛けない場合は `null` を渡してください。

> **注意:** ペイロードを読まないのは最適化であり、プライバシーの保証ではありません。`Snapshot` も検出系の API も、ユーザーにクリップボードへのアクセスが通知されないことを保証するものではありません。

---

### パターンの検出

`DetectPatterns` は値そのものを返さずに、ペーストボードがどの種類の内容を含むかを報告します。

**この 3 つの API は macOS 15.4 が必要です。** `DetectPatterns` / `DetectValues` / `DetectMetadata` はいずれもそれ未満のバージョンで `DetectionUnavailable`（1513）を返します。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.DetectPatterns(
    new[]
    {
        MacClipboardDetectionPattern.ProbableWebUrl,
        MacClipboardDetectionPattern.Links,
        MacClipboardDetectionPattern.EmailAddresses,
        MacClipboardDetectionPattern.PhoneNumbers,
    },
    _scope,
    result =>
    {
        if (!result.IsSuccess)
        {
            // macOS 15.4 未満では 1513。
            Debug.LogError($"DetectPatterns failed: {result.Error?.Code}");
            return;
        }

        foreach (MacClipboardDetectionPattern pattern in result.Patterns)
        {
            Debug.Log($"matched: {pattern}");
        }
    });
#endif
```

<p align="center">
    <img src="images/mac/clipboard/Example_MacClipboardManager_DetectPatterns.png" alt="Example_MacClipboardManager_DetectPatterns" width="800" />
</p>

返るのは要求したパターンのうち一致したものだけです。空のコレクションは `EmptyDetectionPatterns`（1503）で拒否されます。

`ProbableWebUrl` / `ProbableWebSearch` / `Number` は内容全体を分類するパターンで、それ以外は長い文章の中から個別の要素を見つけます。URL を含む文章は `Links` に一致しますが、数字を含んでいても `Number` には一致しません。

---

### 値の検出

`DetectValues` は検出した値そのものを返します。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.DetectValues(
    new[] { MacClipboardDetectionPattern.Links, MacClipboardDetectionPattern.EmailAddresses },
    _scope,
    result =>
    {
        if (!result.IsSuccess || result.Values == null)
        {
            Debug.LogError($"DetectValues failed: {result.Error?.Code}");
            return;
        }

        MacClipboardDetectedValues values = result.Values;
        Debug.Log($"links: {values.Links.Count}, emails: {values.EmailAddresses.Count}");

        foreach (MacClipboardDetectedLink link in values.Links)
        {
            Debug.Log($"url: {link.Url}");
        }
    });
#endif
```

<p align="center">
    <img src="images/mac/clipboard/Example_MacClipboardManager_DetectValues.png" alt="Example_MacClipboardManager_DetectValues" width="800" />
</p>

値の読み出しにはユーザーの許可が必要になる場合があります。拒否されたときは `DetectionDenied`（1514）で失敗します。1.15.0 では、システムが内容を検出できなかったときも 1514 になります（[メタデータの検出](#メタデータの検出)）。確認した機体ではアクセス設定が `AlwaysAllow` でダイアログは出ませんでしたが、起こらないものとは考えず、1514 を受けても問題ないように書いてください。

---

### メタデータの検出

`DetectMetadata` はペイロードを読まずに内容の種類を報告します。

**プレーンテキストでは `DetectionDenied`（1514）で失敗します**（1.14.0 では `DetectionFailed`（1515）でした）。ネイティブ層は「報告するものが無い」と「報告を作れなかった」を区別できないため、最も一般的なプレーンテキストのペーストボードでは常に失敗の経路を通ります。ユーザーが拒否していなくても 1514 です。ここでの 1514 は表面化させるエラーではなく「メタデータが無い」として扱ってください。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.DetectMetadata(_scope, result =>
{
    if (!result.IsSuccess || result.Metadata == null)
    {
        // プレーンテキストでは 1514、macOS 15.4 未満では 1513。
        return;
    }

    Debug.Log($"contentType: {result.Metadata.ContentTypeIdentifier}");
});
#endif
```

---

### アクセス設定の取得

`GetAccessBehavior` は、他のアプリのクリップボードを読む操作をシステムがどう扱うかを返します。

| 値 | 意味 |
| --- | --- |
| `Default` | システムの既定。 |
| `Ask` | ユーザーに確認する。 |
| `AlwaysAllow` | 確認せずに読める。 |
| `AlwaysDeny` | 読み出しが拒否される。 |
| `Unavailable` | macOS が 15.4 未満。**失敗ではなく成功として返ります。** |

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.GetAccessBehavior(_scope, result =>
{
    if (!result.IsSuccess)
    {
        Debug.LogError($"GetAccessBehavior failed: {result.Error?.Code}");
        return;
    }

    if (result.Behavior == MacClipboardAccessBehavior.AlwaysDeny)
    {
        // 失敗させるのではなく、貼り付けボタンを隠す。
    }
});
#endif
```

<p align="center">
    <img src="images/mac/clipboard/Example_MacClipboardManager_GetAccessBehavior.png" alt="Example_MacClipboardManager_GetAccessBehavior" width="800" />
</p>

---

### 変更の監視

`StartObserving` はペーストボードをポーリングし、changeCount が動くたびに `onChanged`（および `ClipboardChanged` イベント）を発火します。

`intervalSeconds` は `0 < interval <= 60` を満たす必要があります。`NaN` を含め範囲外の値は `InvalidConfiguration`（1523）で失敗します。既定は 0.5 秒です。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.StartObserving(
    _scope,
    intervalSeconds: 0.5,
    onChanged: change =>
    {
        Debug.Log($"clipboard changed: {change.ChangeCount}");
    },
    onStarted: result =>
    {
        if (!result.IsSuccess)
        {
            Debug.LogError($"StartObserving failed: {result.Error?.Code}");
        }
    });
#endif
```

`StartObserving` をもう一度呼ぶと、購読が追加されるのではなく置き換わります。前の `onChanged` は呼ばれなくなります。`StopObserving` は冪等です。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.StopObserving(result =>
{
    // 監視していない状態で呼んでも安全。
});
#endif
```

macOS 固有の挙動が 2 つあります（macOS 15・26 の VM で確かめました）。

- **アプリが最前面でない間はポーリングが止まり、戻ったときに追いつきます。** 他のアプリでの変更は、起きた瞬間ではなくユーザーが戻ってきたときに報告されます。
- **追いつきは 1 件にまとまります。** バックグラウンド中に何回変更があっても、戻ったときに届くイベントは 1 件で、changeCount は最後の変更の値です。途中の内容は読めないので、クリップボード履歴のような機能では、前面にない間の変更は最後の 1 つしか拾えません。

> **注意:** 再開始に失敗しても、前の監視は動き続けます。`StartObserving` は既存の監視に触れる前に間隔の検証とスコープの解決を行うため、1523 で失敗した呼び出しは何も停止させていません。

---

### 前面復帰時の変更確認

`CheckForegroundChange` は、ポーリングを走らせずに「前回聞いたときから変わったか」を答えます。変更後の最初の呼び出しが `true` を返し、次の呼び出しは `false` を返します。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.CheckForegroundChange(_scope, result =>
{
    if (result.IsSuccess && result.Changed)
    {
        // 貼り付けボタンを更新する。
    }
});
#endif
```

<p align="center">
    <img src="images/mac/clipboard/Example_MacClipboardManager_CheckForegroundChange.png" alt="Example_MacClipboardManager_CheckForegroundChange" width="800" />
</p>

> **監視と併用しないでください。** 両者は同じ基準 changeCount を共有します。`StartObserving` が動いている間はポーリングが先に基準を更新するため、`CheckForegroundChange` はほぼ常に `false` を返します。開きっぱなしの画面なら監視、必要なときだけ確認するなら `CheckForegroundChange` と、どちらか一方を選んでください。

---

### 消去

`Clear` はスコープを空にし、新しい changeCount を返します。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.Clear(_scope, result =>
{
    if (result.IsSuccess)
    {
        Debug.Log($"cleared, changeCount: {result.ChangeCount}");
    }
});
#endif
```

---

### サイズの上限

送受いずれも 32 MiB が上限です。

| 上限 | 定数 | 失敗 |
| --- | --- | --- |
| 書き込み | `MacClipboardLimits.MaxRequestBytes` | `RequestTooLarge`（9007）。ネイティブ呼び出しの前に C# 側で発生します。 |
| 読み出し（表現ごと） | `MacClipboardLimits.MaxResponseBytesPerRepresentation` | `ResponseParseFailed`（9006） |

書き込みの上限は全アイテムの全表現の合計です。読み出しの上限は表現 1 つずつに掛かるため、小さな表現が多数あって合計が 32 MiB を超えても読めます。

**読み出しの上限は、他のアプリが置いた内容に掛かります。自分のアプリでは制御できません。** 非常に大きな画像やテキストが載っていると `Read` は 9006 で失敗しますが、これは本当に壊れた応答と同じコードです。`Read` の 9006 は不具合ではなく「このペーストボードは扱えない」と解釈し、ペイロードを読まない `Snapshot` にフォールバックしてください。

#### 大きな単一アイテムは遅延書き込みになる

**単一**アイテムで 10 MiB を超えると、ネイティブ層は別の経路を通ります。ペーストボードには型だけが載り、バイト列は読み手が要求した時点で供給されます。

- **したがって `Copy` の成功は貼り付けできることを意味しません。** 何かが読み出す前にプロセスが終了すると、バイト列は失われます。
- **一度でも貼り付けられればバイト列は実体化し、プロセス終了後も残ります。**
- 発動条件は「アイテムが 1 つ**かつ** 10 MiB 超」です。複数アイテムなら合計サイズにかかわらず通常の経路になります。

大きなペイロードをアプリ終了後も残す必要がある場合は、2 つのアイテムに分けてください。

---

### App Sandbox

クリップボードは `com.apple.security.app-sandbox` 以外の entitlement を必要としません。App Sandbox を有効にした状態でも、コピー・読み出し・名前付きおよびユニークなペーストボードの作成と解放がすべて動作します。Mac App Store 向けのビルドでも使えなくなる操作はありません。

クリップボードとは無関係ですが、知っておく価値のある落とし穴が 1 つあります。**サンドボックス下のプレイヤーはコンテナの外に書き込めません。** `-logFile /tmp/player.log` を渡すと、プレイヤーは起動時に `Unable to open log file, exiting.` を出して終了します。`~/Library/Containers/<bundle id>/Data/` 配下のパスを使ってください。セーブデータなど、絶対パスで書き出すすべての出力に同じことが当てはまります。

---

### イベントの受信

すべての操作は、コールバックに加えてイベントも発火します。イベントはログや共有 UI に向いていますが、特定の呼び出しとは対応づけられません。

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
private void OnEnable()
{
    MacClipboardManager.Instance.OwnershipChanged += OnOwnershipChanged;
    MacClipboardManager.Instance.ReadCompleted += OnReadCompleted;
    MacClipboardManager.Instance.ClipboardChanged += OnClipboardChanged;
}

private void OnDisable()
{
    MacClipboardManager.Instance.OwnershipChanged -= OnOwnershipChanged;
    MacClipboardManager.Instance.ReadCompleted -= OnReadCompleted;
    MacClipboardManager.Instance.ClipboardChanged -= OnClipboardChanged;
}

private void OnOwnershipChanged(MacClipboardOwnershipResult result)
{
    Debug.Log($"{result.Operation}: {result.IsSuccess}");
}

private void OnReadCompleted(MacClipboardReadResult result) { }

private void OnClipboardChanged(MacClipboardChangeEvent change)
{
    Debug.Log($"changeCount: {change.ChangeCount}");
}
#endif
```

購読は `OnDisable` で解除してください。マネージャーは個々のシーンより長く生きるため、解除し忘れると破棄済みのオブジェクトが生き続けます。

---

### エラーハンドリング

失敗はすべて例外ではなく結果として返ります。唯一の例外が `MacPasteboardScope.Named("")` などで、空の名前に対して `ArgumentException` を投げます。

| コード | 定数 | 発生条件 |
| --- | --- | --- |
| 1301 | `ParseFailed` | 1.15.0 では返りません（1.x のブリッジが JSON の要求を解析できなかったときの番号）。 |
| 1302 | `ContractViolation` | 空の `utType` など、必須のネイティブ引数が空だった。 |
| 1501 | `EmptyContent` | 内容にアイテムが無かった。 |
| 1502 | `EmptyRepresentations` | アイテムに表現が無かった。 |
| 1503 | `EmptyDetectionPatterns` | 空のパターンコレクションを渡した。 |
| 1504 | `InvalidTypeIdentifier` | uniform type identifier が拒否された。 |
| 1505 | `InvalidPasteboardName` | ペーストボード名が拒否された。名前に U+0000 があるときを含む。 |
| 1506 | `ContentTooLarge` | ネイティブ層がペイロードのサイズを拒否した。 |
| 1507 | `PasteboardUnavailable` | ペーストボードを読めなかった。 |
| 1508 | `CannotReleaseStandardPasteboard` | `general` / `font` / `ruler` / `find` / `drag` を `RemovePasteboard` に渡した。 |
| 1509 | `WriteRejected` | 書き込みが拒否された。 |
| 1510 | `AppendRejected` | 追記が拒否された。 |
| 1511 | `OwnershipLost` | 追記の前に他のアプリがペーストボードを取得した。 |
| 1512 | `EmptyTypeFilter` | `Snapshot` に空の配列を渡した。 |
| 1513 | `DetectionUnavailable` | macOS が 15.4 未満。 |
| 1514 | `DetectionDenied` | ユーザーが読み出しを拒否した。システムが内容を検出できなかったとき（プレーンテキストのメタデータなど）を含む。 |
| 1515 | `DetectionFailed` | 検出がそのほかの理由で失敗した。プレーンテキストのメタデータは 1.15.0 では 1514。 |
| 1523 | `InvalidConfiguration` | 監視間隔が `0 < interval <= 60` の範囲外だった。 |
| 1599 | `Unknown` | 分類されていないネイティブの失敗。 |
| 9001 | `Busy` | 同じ操作が既に実行中。 |
| 9002 | `BridgeUnavailable` | エディタまたは対象外のプラットフォームで呼び出した。 |
| 9003 | `MainThreadRequired` | Unity のメインスレッド以外から呼び出した。 |
| 9004 | `ManagerDestroyed` | マネージャーが破棄済み。 |
| 9005 | `InvalidRequest` | 必須の引数が null だった。または `MacClipboardDetectionPattern` に無い値をパターンに渡した。 |
| 9006 | `ResponseParseFailed` | 応答を解析できなかった。32 MiB を超える表現を含む。 |
| 9007 | `RequestTooLarge` | ペイロードが 32 MiB を超えた。 |

```csharp
#if UNITY_STANDALONE_OSX || UNITY_EDITOR
MacClipboardManager.Instance.Read(_scope, result =>
{
    if (result.IsSuccess)
    {
        return;
    }

    switch (result.Error?.Code)
    {
        case MacClipboardErrorCodes.ResponseParseFailed:
            // 読み出せないほど大きいペーストボードを含む。Snapshot にフォールバックする。
            break;
        case MacClipboardErrorCodes.Busy:
            // 既に Read が走っている。この呼び出しは無視する。
            break;
        default:
            Debug.LogError($"Read failed: {result.Error?.Code}");
            break;
    }
});
#endif
```

> **注意:** `Error.Message` は番号ごとに決まった英語の文で、ペーストボード名などの値は含みません（1.14.0 ではネイティブ層が組み立てた文で、値を含むことがありました）。分岐には `Code` を使い、ユーザーの目に触れうる場所では `Code` に応じた自前の文言を出力してください。

---

## Windows

### 1.12.0 での変更

1.12.0 から、Windows のクリップボードは native-toolkit の C ABI 2.0.0（`windows-native-toolkit-capi-2.0.0.dll`）で動きます。メソッド、イベント、`Operation*` の値、結果の型、エラーコードの値、`WindowsClipboardJsonBuilder`、ペイロードの型、スレッドの規則は変わりません。1.11.0 との違いは次のとおりです。

- **名前空間。** `WindowsClipboardManager` と、結果・ペイロード・ビルダーの型は `JonghyunKim.NativeToolkit.Runtime.Windows.Clipboard` にあります。Windows のコードの `using JonghyunKim.NativeToolkit.Runtime.Clipboard;` を書き換えてください。macOS の型の名前空間は変わりません（macOS の型は 1.15.0 で移りました。[1.15.0 での変更](#1150-での変更)を見てください）。iOS の型は 1.14.0 で `JonghyunKim.NativeToolkit.Runtime.iOS.Clipboard` に移りました（[1.14.0 での変更](#1140-での変更)を見てください）。Android の型は 1.13.0 で `JonghyunKim.NativeToolkit.Runtime.Android.Clipboard` に移りました（[1.13.0 での変更](#1130-での変更)を見てください）。

| 場面 | 1.11.0 | 1.12.0 |
| --- | --- | --- |
| 履歴の `Timestamp` | 100 ナノ秒の精度 | ミリ秒の精度（下の桁は 0）。値は今も FILETIME のティック数 |
| 読み出しの `BufferTooSmall`（7） | 読んでいる間に中身の大きさが変わり続けると返った | 返りません。読み出しは 1 回の呼び出しで終わります |
| 履歴・形式の一覧・利用可否の `ResultParseFailed`（1007） | ネイティブの返答が壊れていると返った | 返りません。履歴の項目を写す途中の失敗は `OutOfMemory`（8）か `Unknown`（19）で、1 回だけ届きます |
| 文字列の中の対になっていないサロゲート | UTF-16 のまま渡した | UTF-8 で渡し、読み出した文字列では U+FFFD になる |
| `CopyMultipleFormats` で誤りが 2 つ以上あるとき | 要素の順で最初の誤りを返した | 先に全部の base64 を確かめ、次にフラグ、それから要素を見ます。違いが見えるのは、前の要素が `InvalidData` のときか、フラグが不正なときだけです。DIB として不正な要素の後ろに不正な base64 があると、`InvalidData` だったものが `InvalidParameter` になります |
| 要求が待っているときの終了の 1 回目 | すぐには終わらず、続く drain の間の `Initialize` は `ShuttingDown` で断られた | 待っている要求は呼び出しの中で `Canceled` として届き、1 回目で終わることがあります。履歴の要求が既に動いていると、close は `Busy` のままで、これまでどおり drain が続きます |
| 読み込めないネイティブライブラリ | `Unknown`、または一部の API で例外 | `BridgeUnavailable`（1001） |

### セットアップ

#### 名前空間のインポート

`WindowsClipboardManager` は Windows スタンドアロンのビルドターゲットが選択されていれば、Editor でもコンパイルされます。Editor で呼び出してもクラッシュしません。ネイティブ層を必要とする操作は即座に `PlatformUnavailable`（1000）の失敗を返すため、Editor でも動くシーンに同じコードを残しておけます。

```csharp
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Clipboard;
#endif
```

クリップボード履歴には Windows 10 October 2018 Update 以降が必要で、かつユーザーが有効にしている必要があります。有効かどうかは仮定せず問い合わせます。[クリップボード履歴](#クリップボード履歴)を参照してください。

#### 最初に Initialize を呼ぶ

`Initialize` を実行するまで何も動きません。それ以前は他のすべての API が `NotInitialized`（2）を返します。

```csharp
WindowsClipboardResult result = WindowsClipboardManager.Instance.Initialize();
if (!result.IsSuccess)
{
    Debug.LogError($"Initialize failed: {result.ErrorCode} {result.ErrorMessage}");
}
```

`Initialize` は `enableChangeEvents`（既定 `true`）を取ります。`false` を渡すと変更リスナーを登録せずに初期化するため、`ClipboardChanged` が不要な場合はこちらが軽量です。`Initialize` は冪等で、実行中のマネージャーに対して再度呼んでもネイティブ層に触れずに成功を返します。

#### 同期の戻り値・コールバック・イベント

ここが他プラットフォームとの違いです。ほとんどの操作は**結果を同期的に返し**、さらに呼び出しごとの任意コールバックを受け取り、さらにイベントも発火します。

```csharp
WindowsClipboardResult returned = WindowsClipboardManager.Instance.CopyPlainText(
    "hello", onResult: r => Debug.Log($"callback: {r.IsSuccess}"));
```

履歴操作だけは例外です。こちらは本当に非同期で、結果ではなく `uint` のリクエスト ID を返し、コールバックとイベントで結果を配送します。

| メソッド | 戻り値 | コールバックの結果型 | イベント |
| --- | --- | --- | --- |
| `Initialize`, `Clear`, `CopyPlainText`, `CopyHtml`, `CopyFiles`, `CopyImage`, `CopyCustomFormat`, `CopyMultipleFormats`, `CancelRequest`, `SetHistoryEventsEnabled`, `ReserveDeferredFormats`, `RecoverDeferredState`, `TryShutdown` | `WindowsClipboardResult` | `WindowsClipboardResult` | `ClipboardOperationCompleted` |
| `ShutdownWithDrain` | `void` | `WindowsClipboardResult` | `ClipboardOperationCompleted` |
| `CanShutdownNow` | `WindowsClipboardFlagResult` | `WindowsClipboardFlagResult` | `FlagChecked` |
| `PastePlainText`, `PasteHtml`, `GetPreferredFormat` | `WindowsClipboardTextResult` | `WindowsClipboardTextResult` | `TextReadCompleted` |
| `PasteFiles`, `GetFormats` | `WindowsClipboardStringListResult` | `WindowsClipboardStringListResult` | `StringListReadCompleted` |
| `PasteImage`, `PasteCustomFormat` | `WindowsClipboardBytesResult` | `WindowsClipboardBytesResult` | `BytesReadCompleted` |
| `HasFormat` | `WindowsClipboardFormatPresenceResult` | `WindowsClipboardFormatPresenceResult` | `FormatPresenceChecked` |
| `GetHistory` | `uint` リクエスト ID | `WindowsClipboardHistoryResult` | `HistoryReadCompleted` |
| `GetHistoryAvailability` | `uint` リクエスト ID | `WindowsClipboardAvailabilityResult` | `HistoryAvailabilityChecked` |
| `RestoreHistoryItem`, `DeleteHistoryItem`, `ClearUnpinnedHistory` | `uint` リクエスト ID | `WindowsClipboardResult` | `ClipboardOperationCompleted` |

どの結果型も `IsSuccess` / `Operation` / `ErrorCode`（`WindowsClipboardErrorCode`）/ `ErrorMessage` を持ちます。イベントはリクエスト ID を運びません。特定の要求と結果を対応させる必要があるときは呼び出しごとのコールバックを使い、イベントはログや共有 UI に使ってください。

コールバックとイベントは、メソッドが戻った後に**呼び出し元のスタックの外側**で発火します。次の行までにコールバックが走っている前提を置かないでください。

#### メインスレッド専用

すべての公開 API は Unity のメインスレッドから呼ぶ必要があります。他のスレッドからの呼び出しは `MainThreadRequired`（1002）で拒否され、ネイティブ層には届きません。

```csharp
await Task.Run(() =>
{
    // MainThreadRequired が返ります。例外は投げず、クリップボードにも触れません。
    WindowsClipboardResult result = WindowsClipboardManager.Instance.CopyPlainText("from a worker");
});
```

#### マネージャーの寿命と終了

`WindowsClipboardManager.Instance` は初回アクセス時にマネージャーを生成し、シーン遷移を越えて存続します。クリップボードは他プロセスに握られうるため、終了経路が 2 つあります。

```csharp
// 1 回だけ試す。待っている要求は Canceled として届く。completed は終わったかどうか。
WindowsClipboardResult immediate = WindowsClipboardManager.Instance.TryShutdown(out bool completed);

// 実行中の要求を取り消し、以降のフレームにまたがって完了します。
WindowsClipboardManager.Instance.ShutdownWithDrain(result =>
    Debug.Log($"shutdown: {result.IsSuccess} {result.ErrorCode}"));
```

`CanShutdownNow` は同じ問いを、実行せずに尋ねます。ドレイン中の `Initialize` は `ShuttingDown`（1011）で拒否されます。マネージャーが破棄された後は `WindowsClipboardManager.IsTerminated` が `true` になり、すべての API が拒否されます。

上限（60 フレームか 2 秒）を使い切った drain は `ShutdownTimeout`（1006）で終わり、Manager は終了に失敗した状態のまま残ります。`Initialize` は `ShuttingDown` を返し続け、ネイティブのセッションは放棄されずに保持されます。後で `ShutdownWithDrain` か `TryShutdown` をもう一度呼んでください。close が成功すれば、`Initialize` がまた使えます。PC が重いときに履歴の要求が終わらないと起こります。

---

### プレーンテキストのコピー

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardResult result = WindowsClipboardManager.Instance.CopyPlainText(
    "NativeToolkit clipboard sample 1");

if (!result.IsSuccess)
{
    Debug.LogError($"CopyPlainText failed: {result.ErrorCode} {result.ErrorMessage}");
}
#endif
```

空文字列は正当なクリップボード内容であり、そのまま書き込まれます。`null` は `InvalidArgument`（1005）で拒否されます。

### HTML テキストのコピー

`CopyHtml` は `HTML Format` を書き込み、`plainText` が null でなければプレーンテキストも並べて書き込みます。HTML を扱えないアプリケーションでも何かを受け取れるようにするためです。

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardResult result = WindowsClipboardManager.Instance.CopyHtml(
    "<b>Hello</b> from NativeToolkit",
    "Hello from NativeToolkit");
#endif
```

`plainText` に `null` を渡すと HTML だけを書き込みます。テキストしか要求しない読み手からは、クリップボードが空に見えます。

### ファイルのコピー

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// すでにディスク上に存在するファイルの絶対パス。
string[] paths = { firstExportPath, secondExportPath };

WindowsClipboardResult result = WindowsClipboardManager.Instance.CopyFiles(paths);
#endif
```

パスは `CF_HDROP` として書き込まれます。エクスプローラーが貼り付けるのと同じ形式です。絶対パスである必要があり、相対パスの解決は行いません。空のリストは `InvalidArgument`（1005）で拒否されます。

### 画像のコピー

`CopyImage` はデバイス非依存ビットマップ（`CF_DIB`）を生のバイト列で受け取ります。`BITMAPINFOHEADER` に続けてピクセルデータを並べたもので、`.bmp` ファイル先頭の 14 バイトの `BITMAPFILEHEADER` は含みません。

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
byte[] dib = BuildDib();   // BITMAPINFOHEADER + BGRA ピクセル
WindowsClipboardResult result = WindowsClipboardManager.Instance.CopyImage(dib);
#endif
```

### カスタムフォーマットのコピー

カスタムフォーマットは名前で登録します。同じ名前を知っているアプリケーションであれば、バイト列を読み戻せます。

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
byte[] payload = Encoding.UTF8.GetBytes("native-toolkit-sample-payload");

WindowsClipboardResult result = WindowsClipboardManager.Instance.CopyCustomFormat(
    "NativeToolkitSample", payload);
#endif
```

空白のフォーマット名は `InvalidArgument`（1005）で拒否されます。

### 複数フォーマットのコピー

1 回の書き込みで複数のフォーマットを同時に載せられます。貼り付け先が理解できる中で最も豊かな形式を選べるのはこのためです。

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
var items = new List<WindowsClipboardFormatPayload>
{
    WindowsClipboardFormatPayload.Text("CF_UNICODETEXT", "NativeToolkit clipboard sample 1"),
    WindowsClipboardFormatPayload.Bytes("NativeToolkitSample", payload),
};

WindowsClipboardResult result = WindowsClipboardManager.Instance.CopyMultipleFormats(items);
#endif
```

同じフォーマット名を 2 回指定すると `InvalidArgument`（1005）で拒否されます。空のリストも同様です。

### コピーオプション

すべてのコピーメソッドは `WindowsClipboardWriteOptions` を取ります。内容が本来届く先に届かないよう、Windows に指示するものです。

| オプション | 効果 |
| --- | --- |
| `None` | 既定の配置 |
| `ExcludeHistory` | クリップボード履歴（Win+V）に残さない |
| `ExcludeRoaming` | クラウドクリップボードに載せない |
| `Sensitive` | 両方。パスワードなどの内容向け |

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardManager.Instance.CopyPlainText(
    userPassword, WindowsClipboardWriteOptions.Sensitive);
#endif
```

> **注意:** これらは OS が尊重するマーカーです。履歴やクラウドクリップボードが有効かどうかに関わらずコピー自体は成功し、**マーカーが実際に効いたことを示す結果フィールドはありません。**

---

### プレーンテキストの貼り付け

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardTextResult result = WindowsClipboardManager.Instance.PastePlainText();

if (result.IsSuccess && !result.IsEmpty)
{
    Debug.Log($"pasted {result.Text.Length} characters");
}
#endif
```

**空のクリップボードは失敗ではなく、成功した読み出しです。** `IsSuccess` は `true`、`IsEmpty` は `true`、`Text` は null になります。これは空文字列が載っている状態（`IsEmpty` が `false` で `Text` が `""`）とは別物です。両方を「何も無い」として扱うと、この違いが失われます。

### HTML テキストの貼り付け

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardTextResult result = WindowsClipboardManager.Instance.PasteHtml();
#endif
```

`HTML Format` の内容を返します。プレーンテキストしか載っていないクリップボードは、失敗ではなく空として読まれます。

### ファイルの貼り付け

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardStringListResult result = WindowsClipboardManager.Instance.PasteFiles();

if (result.IsSuccess)
{
    foreach (string path in result.Values)
    {
        Debug.Log(path);
    }
}
#endif
```

### 画像の貼り付け

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardBytesResult result = WindowsClipboardManager.Instance.PasteImage();

if (result.IsSuccess && !result.IsEmpty)
{
    Debug.Log($"{result.Data.Length} bytes of DIB");
}
#endif
```

バイト列は `CopyImage` が受け取るのと同じ `CF_DIB` の形で返ります。`BITMAPFILEHEADER` は含まれません。

### カスタムフォーマットの貼り付け

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardBytesResult result =
    WindowsClipboardManager.Instance.PasteCustomFormat("NativeToolkitSample");
#endif
```

どのアプリケーションも載せていないフォーマット名は、失敗ではなく空の成功として読まれます。

---

### クリップボードの内容を調べる

クリップボードを取り出さずに、何が載っているかを答える操作が 3 つあります。

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardStringListResult formats = WindowsClipboardManager.Instance.GetFormats();
Debug.Log($"{formats.Values.Count} formats available");
#endif
```

<p align="center">
    <img src="images/windows/clipboard/Example_WindowsClipboardManager_GetFormats.png" alt="Example_WindowsClipboardManager_GetFormats" width="800" />
</p>

`GetPreferredFormat` は、貼り付け先が通常選ぶであろうフォーマットの名前を返します。

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardTextResult preferred = WindowsClipboardManager.Instance.GetPreferredFormat();
#endif
```

<p align="center">
    <img src="images/windows/clipboard/Example_WindowsClipboardManager_GetPreferredFormat.png" alt="Example_WindowsClipboardManager_GetPreferredFormat" width="800" />
</p>

空のクリップボードでは、`Empty` エラーではなく空文字列が返ります。

`HasFormat` は名前を 1 つ指定して有無を答えます。

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardFormatPresenceResult presence =
    WindowsClipboardManager.Instance.HasFormat("CF_UNICODETEXT");

Debug.Log($"present: {presence.Value}");
#endif
```

`Value` は `IsSuccess` とは独立です。存在しないフォーマットを正しく確認できた場合は `IsSuccess == true` かつ `Value == false` になります。

---

### 遅延レンダリング

大きな内容をコピー時点で組み立てる必要はありません。`ReserveDeferredFormats` はフォーマットを予約し、フォーマットごとのプロバイダーを Windows に渡します。プロバイダーは、実際にそのフォーマットが要求されたときにだけ実行されます。

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
var providers = new Dictionary<string, Func<byte[]>>
{
    ["CF_UNICODETEXT"] = () => Encoding.Unicode.GetBytes(BuildLargeText()),
    ["CF_DIB"] = () => BuildScreenshotDib(),
};

WindowsClipboardResult result =
    WindowsClipboardManager.Instance.ReserveDeferredFormats(providers);
#endif
```

これが成立するかは 2 つの規則で決まります。

- **プロバイダーは Unity API に一切触れてはいけません。** Unity が所有しないスレッドから呼ばれることがあり、マネージャーの終了処理中にも呼ばれます。事前に取得したデータからバイト列を組み立ててください。
- **プロバイダーはフォーマットごとに最大 1 回しか呼ばれません。** Windows はサイズを先に、内容を後に要求しますが、マネージャーが最初の答えをキャッシュするため 2 回実行されることはありません。

予約が中途半端に残った場合は `RecoverDeferredState` が解消します。終了時のドレインは自動的にこれを呼ぶため、予約が失敗してクリップボードを直ちに使える状態に戻したいときにだけ、明示的に呼んでください。

---

### クリップボード履歴

履歴は Win+V の一覧です。ユーザーが無効にできる Windows の機能なので、**どの履歴操作も「利用できない」という結果を返しうります。**

#### 利用可否

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardManager.Instance.GetHistoryAvailability(result =>
{
    if (!result.IsSuccess) return;
    Debug.Log($"history: {result.HistoryEnabled}, cloud: {result.RoamingEnabled}");
});
#endif
```

<p align="center">
    <img src="images/windows/clipboard/Example_WindowsClipboardManager_GetHistoryAvailability.png" alt="Example_WindowsClipboardManager_GetHistoryAvailability" width="800" />
</p>

#### 読み出し

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
uint requestId = WindowsClipboardManager.Instance.GetHistory(result =>
{
    if (result.ErrorCode == WindowsClipboardErrorCode.HistoryDisabled)
    {
        Debug.Log("the user has clipboard history turned off");
        return;
    }

    foreach (WindowsClipboardHistoryItem item in result.Items)
    {
        Debug.Log($"{item.Id}: {item.Text?.Length ?? 0} characters");
    }
});
#endif
```

<p align="center">
    <img src="images/windows/clipboard/Example_WindowsClipboardManager_GetHistory.png" alt="Example_WindowsClipboardManager_GetHistory" width="800" />
</p>

返る `requestId` は `CancelRequest` が受け取る値です。項目は新しい順に並び、それぞれが復元・削除で使う `Id` を持ちます。

#### 復元・削除・消去

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardManager.Instance.RestoreHistoryItem(itemId, result =>
    Debug.Log($"restore: {result.IsSuccess} {result.ErrorCode}"));

WindowsClipboardManager.Instance.DeleteHistoryItem(itemId, result =>
    Debug.Log($"delete: {result.IsSuccess} {result.ErrorCode}"));

WindowsClipboardManager.Instance.ClearUnpinnedHistory(result =>
    Debug.Log($"clear: {result.IsSuccess} {result.ErrorCode}"));
#endif
```

復元は、その項目を現在のクリップボード内容として載せ直します。既に存在しない ID は `ItemDeleted`（11）、空白の ID は `InvalidArgument`（1005）になります。

**復元にはフォアグラウンドウィンドウが必要です。** バックグラウンドのアプリケーションに対して Windows は `NotForeground`（17）で拒否します。呼び出した時点でゲームウィンドウが前面にある必要があります。

#### リクエストの取り消し

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
uint requestId = WindowsClipboardManager.Instance.GetHistory(HandleHistory);
WindowsClipboardManager.Instance.CancelRequest(requestId);
#endif
```

取り消された要求も完了はします。結果は `Canceled`（15）です。既に完了した ID を取り消そうとすると `InvalidArgument`（1005）で拒否されます。

#### 履歴イベント

`HistoryChanged` / `HistoryEnabledChanged` / `RoamingEnabledChanged` は、要求するまで発火しません。

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardManager.Instance.SetHistoryEventsEnabled(true);
#endif
```

> **注意:** Windows の履歴設定を変更する前に、これらをオフにしてください。停止に失敗すると `MonitorRegisterFailed`（12）が固着し、マネージャーを初期化し直すまで以降の開始がすべて拒否されます。

---

### Await 版

履歴の 5 操作には `Awaitable` 版もあります。処理を直線的に書きたい場合に使います。

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardHistoryResult result =
    await WindowsClipboardManager.Instance.GetHistoryAsync(destroyCancellationToken);

if (result.ErrorCode == WindowsClipboardErrorCode.Canceled) return;

Debug.Log($"{result.Items.Count} items");
#endif
```

**キャンセルは例外を投げません。** `OperationCanceledException` ではなく `ErrorCode == Canceled` として await が完了するため、何が起きても結果型は同じです。`Canceled` を確認して早期 return してください。キャンセル済みの呼び出しの後ろで継続が動くと、破棄済みの `VisualElement` に触れることがあります。コンパイルは通り、実行時に失敗します。

---

### イベントの受信

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
private void OnEnable()
{
    WindowsClipboardManager manager = WindowsClipboardManager.Instance;
    manager.ClipboardOperationCompleted += OnOperationCompleted;
    manager.TextReadCompleted += OnTextRead;
    manager.ClipboardChanged += OnClipboardChanged;
}

private void OnDisable()
{
    if (WindowsClipboardManager.IsTerminated) return;

    WindowsClipboardManager manager = WindowsClipboardManager.Instance;
    manager.ClipboardOperationCompleted -= OnOperationCompleted;
    manager.TextReadCompleted -= OnTextRead;
    manager.ClipboardChanged -= OnClipboardChanged;
}

private void OnClipboardChanged() => Debug.Log("the clipboard content changed");
#endif
```

`ClipboardChanged` は他アプリケーションの書き込みだけでなく、**自分自身の書き込みでも発火します。** 受け取ってコピーし返すハンドラーはループします。

`IsTerminated` の確認は終了時に効きます。`Instance` はマネージャーが無ければ生成しますが、マネージャーはシーン上のオブジェクトより先に破棄されるため、確認しない後始末は購読解除のためだけに最後のオブジェクトを 1 つ作ってしまいます。

---

### クリア

```csharp
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsClipboardResult result = WindowsClipboardManager.Instance.Clear();
#endif
```

すべてのフォーマットを一度に空にします。この後の読み出しは空の成功になります。

---

### エラー処理

`ErrorCode` は `WindowsClipboardErrorCode` です。呼び出し側が通常扱うものは次のとおりです。

| コード | 値 | 意味 |
| --- | --- | --- |
| `NotInitialized` | 2 | `Initialize` が実行されていない |
| `Busy` | 3 | 他のアプリケーションがクリップボードを握っている。再試行で通ることが多い |
| `FormatUnavailable` | 5 | 要求したフォーマットがクリップボードに無い |
| `AccessDenied` | 9 | Windows がこのプロセスにクリップボードを許可しなかった |
| `HistoryDisabled` | 10 | ユーザーがクリップボード履歴を無効にしている |
| `ItemDeleted` | 11 | 対象の履歴項目が既に無い |
| `Canceled` | 15 | `CancelRequest`、またはキャンセルされた `Awaitable` |
| `NotForeground` | 17 | 復元にはアプリケーションが前面にある必要がある |
| `PlatformUnavailable` | 1000 | Editor 実行、または他プラットフォーム |
| `BridgeUnavailable` | 1001 | ネイティブライブラリが無い、読み込めない、または C ABI 2.x でない（`Initialize`） |
| `MainThreadRequired` | 1002 | Unity のメインスレッド以外から呼ばれた |
| `InvalidArgument` | 1005 | null のテキスト、空のリスト、空白の名前、重複フォーマット |
| `ShutdownTimeout` | 1006 | 終了の drain が上限を使い切った（上の Manager の寿命と終了を参照） |
| `ShuttingDown` | 1011 | 終了ドレインの実行中 |

**失敗しても例外は投げません。** すべての操作は結果型で報告するため、クリップボードのコードを `try/catch` で囲んでも、クリップボード由来のものは何も捕まりません。

> **注意:** `ErrorMessage` は診断用に組み立てられた文字列で、フォーマット名やパスを含むことがあります。ユーザーに見える場所へ出す可能性がある場合は、生のメッセージではなく `ErrorCode` と自前の文言を記録してください。
