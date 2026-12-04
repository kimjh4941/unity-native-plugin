# ダイアログ

言語:

- 日本語（このページ）
- English: [dialog.md](dialog.md)
- 한국어: [dialog.ko.md](dialog.ko.md)

← [マニュアルトップへ戻る](index.ja.md)

---

## 目次

- [Android](#android)
  - [1.13.0 での変更](#1130-での変更)
  - [AndroidDialogManager](#androiddialogmanager)
- [iOS](#ios)
  - [1.14.0 での変更](#1140-での変更)
  - [IosDialogManager](#iosdialogmanager)
- [Windows](#windows)
  - [1.12.0 での変更](#1120-での変更)
  - [WindowsDialogManager](#windowsdialogmanager)
- [macOS](#macos)
  - [1.15.0 での変更](#1150-での変更)
  - [MacDialogManager](#macdialogmanager)

---

## Android

### 1.13.0 での変更

1.13.0 から、Android のダイアログは native-toolkit の C ABI 2.0.0（`libntk.so`）で動きます。メソッド、イベント、その引数と既定値は変わりません。1.12.0 との違いは次のとおりです。

#### コードの直し方

- Android のコードの `using JonghyunKim.NativeToolkit.Runtime.Dialog;` を `using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;` に書き換えてください。macOS のコードの行はそのままにしてください（型は移っていません）。1.15.0 で macOS の型も移りました（[1.15.0 での変更](#1150-での変更)を見てください）。iOS の型は 1.14.0 で移りました（[1.14.0 での変更](#1140-での変更)を見てください）。
- Dialog の型は名前が変わっていないので、直すのは上の `using` の行だけです。Unity は自動では直しません。API Updater はこのパッケージの型への参照を書き換えないので、1.12.0 の名前のままのスクリプトはコンパイルに失敗します。このページの例のように `#if UNITY_ANDROID && !UNITY_EDITOR` の中に書いたコードは Editor ではコンパイルされないので、エラーは Android の Player をビルドしたときに初めて出ます。

#### Android の全機能に共通の破壊的変更

- **1.x のネイティブライブラリを同梱しなくなりました。** `android-native-toolkit-1.3.0.aar` と `unity-android-native-toolkit-1.3.0.aar` を外しました。パッケージに入っているのは `android-native-toolkit-2.0.0.aar` と `android-native-toolkit-capi-2.0.0.aar`（native-toolkit の C ABI 2.0.0）です。これらのクラス（`android.unity.*`、`android.library.*`）を直接呼んでいたコードは動きません。
- **「Configure Gradle Project」は無くなりました。** メニューの Tools > Native Toolkit > Android > Configure Gradle Project と、そのウィンドウを削除しました。実行時に要るライブラリ（`kotlin-stdlib` 2.2.21、`kotlinx-coroutines-core` 1.9.0 を含む 7 つ）は、ビルドが `unityLibrary/build.gradle` に自分で足します。Kotlin の Gradle プラグインは適用しなくなりました。独自の Gradle のテンプレートや EDM4U を使っている場合は、版がぶつからないか確かめてください。
- **64 ビットと IL2CPP だけに対応します。** ARMv7（32 ビット）も含むビルドはメッセージを出して止まります。Mono には対応しません。[Android の要件](index.ja.md#android-の要件)を見てください。

#### ダイアログの動作の違い

| 場面 | 1.12.0 | 1.13.0 |
| --- | --- | --- |
| 単一選択・複数選択のダイアログを、バックキーやダイアログの外のタップで閉じた | `checkedItem` / `checkedItems` に、その時点の選択が入った | どちらも `null` です。`buttonText = "Cancel"`、`isSuccess = true`、`errorMessage = ""` は変わりません |
| `checkedItem` が -1 より小さい、または項目数以上 | 何も選ばれていないダイアログが出て、肯定ボタンで渡した値がそのまま返った | ダイアログは出ず、すぐに `"checkedItem is out of range."` のイベントが出ます。Editor でも同じです。`-1`（未選択）はこれまでどおり使えます |
| `checkedItems` が項目より長い | 渡した長さのまま返った | 項目数で切ります |
| `checkedItems` が項目より短い | 対応していない（Android のメインスレッドで例外になり、アプリが終わると見られる） | 足りない分を `false` で埋めます |
| `singleChoiceItems` / `multiChoiceItems` に `null` の要素がある | そのまま Android に渡し、アプリが終わることがあった。Editor では警告だけで通った | ダイアログは出ず、すぐに `"singleChoiceItems cannot contain null."` / `"multiChoiceItems cannot contain null."` のイベントが出ます。Editor でも同じです |
| 文字列の途中の U+0000 | そのまま渡した | そこで切れます |
| 文字列の中の対になっていないサロゲート | そのまま | 渡す文字列も返ってくる文字列も、U+FFFD に置き換わります |
| アプリが前面にないときに呼ぶ | `"Failed to <method>: <例外の文言>"` | `"Failed to <method>: the app is not in the foreground."` |
| システムがダイアログを閉じた（宿主や Activity が終わった） | イベントは出なかった | 失敗のイベント `"Failed to <method>: the dialog was closed by the system."` が出ます |
| 前面の Activity が `FragmentActivity` でない | `"Failed to cast context to FragmentActivity"` | 透明な宿主の Activity にダイアログを出します。Unity の Activity は `FragmentActivity` なので、ふつうは当てはまりません |
| エラーの文言 | 例外の文言を含んだ | 下の表の決まった文言です |
| ログ | 検査の失敗はエラーとして出した。入力・ユーザー名・パスワードをそのまま出した | 検査の失敗は警告として出します。入力・ユーザー名・パスワードは長さだけを出します。サンプルのシーンも、パスワードは長さだけを表示します |
| `Initialize()` | ネイティブのブリッジにつないだ | ネイティブライブラリが使えるかをログに出すだけです。呼ぶ必要はありません |

`errorMessage` の文言は次のとおりです。`<method>` には 1.12.0 と同じ名前（`showDialog`、`showConfirmDialog`、`showSingleChoiceItemDialog`、`showMultiChoiceItemDialog`、`showTextInputDialog`、`showLoginDialog` のどれか）が入ります。「すぐ」は `Show*` メソッドが戻る前に、「後で」は戻った後にイベントが出ることを表します。

| 原因 | 時点 | `errorMessage` |
| --- | --- | --- |
| タイトル・メッセージ・選択肢が空（変更なし） | すぐ | `"Title cannot be null or empty."` / `"Message cannot be null or empty."` / `"singleChoiceItems cannot be null or empty."` / `"multiChoiceItems cannot be null or empty."` |
| `null` の要素 | すぐ | `"singleChoiceItems cannot contain null."` / `"multiChoiceItems cannot contain null."` |
| `checkedItem` が範囲外 | すぐ | `"checkedItem is out of range."` |
| ネイティブライブラリが使えない（1.12.0 では `"pluginInstance is null"`） | すぐ | `"Failed to <method>: the native library is not available (libntk.so ships for arm64-v8a and x86_64 only)."` |
| ネイティブライブラリがまだ初期化されていない | すぐ | `"Failed to <method>: the native library is not initialized yet."` |
| ライブラリが要求を拒んだ（このパッケージの不具合） | すぐ | `"Failed to <method>: the request was rejected (INVALID_PARAMETER)."`（または `NOT_SUPPORTED`） |
| ライブラリがそのほかの理由で呼び出しを受け付けなかった | すぐ | `"Failed to <method>: <name>."`（`<name>` はエラーの名前。`OUT_OF_MEMORY`、`UNKNOWN` など） |
| アプリが前面にない | 後で | `"Failed to <method>: the app is not in the foreground."` |
| ダイアログの宿主を起動できない | 後で | `"Failed to <method>: the dialog host could not be started."` |
| ダイアログを出せない | 後で | `"Failed to <method>: the dialog could not be shown."` |
| システムがダイアログを閉じた | 後で | `"Failed to <method>: the dialog was closed by the system."` |
| 受け付けた後のそのほかの失敗 | 後で | `"Failed to <method>: <name>."` |
| C# の例外（変更なし） | すぐ | `"Internal error: <例外の文言>"` |

### AndroidDialogManager

#### ShowDialog - 基本ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.DialogResult += OnDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Hello from Unity";
// メッセージを設定します。必須項目です。
string message = "This is a native Android dialog!";
// ボタンのテキストを設定します。未設定の場合、"OK" が使用されます。
string buttonText = "OK";
// ダイアログの外をタップした場合、キャンセル可能かを設定します。未設定の場合、true が使用されます。
bool cancelableOnTouchOutside = false;
// バックキーなどでダイアログがキャンセル可能かを設定します。未設定の場合、true が使用されます。
bool cancelable = false;
AndroidDialogManager.Instance.ShowDialog(
  title,
  message,
  buttonText,
  cancelableOnTouchOutside,
  cancelable
);
#endif
```

<p align="center">
  <img src="images/android/dialog/Example_AndroidDialogManager_ShowDialog.png" alt="Example_AndroidDialogManager_ShowDialog" width="400" />
</p>
- ボタン押下時の結果はイベントで受け取ります。

```csharp
// buttonText:　押下したボタンのテキストを取得します。エラーの場合、null を返します。
// isSuccess: ダイアログ表示成功のプラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnDialogResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowConfirmDialog - 確認ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.ConfirmDialogResult += OnConfirmDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Confirmation";
// メッセージを設定します。必須項目です。
string message = "Do you want to proceed with this action?";
// 否定ボタンのテキストを設定します。未設定の場合、"No" が使用されます。
string negativeButtonText = "No";
// 肯定ボタンのテキストを設定します。未設定の場合、"Yes" が使用されます。
string positiveButtonText = "Yes";
// ダイアログの外をタップした場合、キャンセル可能かを設定します。未設定の場合、true が使用されます。
bool cancelableOnTouchOutside = false;
// バックキーなどでダイアログがキャンセル可能かを設定します。未設定の場合、true が使用されます。
bool cancelable = false;
AndroidDialogManager.Instance.ShowConfirmDialog(
  title,
  message,
  negativeButtonText,
  positiveButtonText,
  cancelableOnTouchOutside,
  cancelable
);
#endif
```

<p align="center">
  <img src="images/android/dialog/Example_AndroidDialogManager_ShowConfirmDialog.png" alt="Example_AndroidDialogManager_ShowConfirmDialog" width="400" />
</p>
- ボタン押下時の結果はイベントで受け取ります。

```csharp
// buttonText:　押下したボタンのテキストを取得します。エラーの場合、null を返します。
// isSuccess: ダイアログ表示成功のプラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnConfirmDialogResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowSingleChoiceDialog - シングル選択ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.SingleChoiceItemDialogResult += OnSingleChoiceItemDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Please select one";
// 選択肢を設定します。必須項目です。
string[] singleChoiceItems = { "Option 1", "Option 2", "Option 3" };
// デフォルト選択項目のindex番号を設定します。未設定の場合、0 が使用されます。
int checkedItem = 0;
// 否定ボタンのテキストを設定します。未設定の場合、"Cancel" が使用されます。
string negativeButtonText = "Cancel";
// 肯定ボタンのテキストを設定します。未設定の場合、"OK" が使用されます。
string positiveButtonText = "OK";
// ダイアログの外をタップした場合、キャンセル可能かを設定します。未設定の場合、true が使用されます。
bool cancelableOnTouchOutside = false;
// バックキーなどでダイアログがキャンセル可能かを設定します。未設定の場合、true が使用されます。
bool cancelable = false;
AndroidDialogManager.Instance.ShowSingleChoiceItemDialog(
  title,
  singleChoiceItems,
  checkedItem,
  negativeButtonText,
  positiveButtonText,
  cancelableOnTouchOutside,
  cancelable
);
#endif
```

<p align="center">
  <img src="images/android/dialog/Example_AndroidDialogManager_ShowSingleChoiceItemDialog.png" alt="Example_AndroidDialogManager_ShowSingleChoiceItemDialog" width="400" />
</p>
- ボタン押下時の結果はイベントで受け取ります。

```csharp
// buttonText:　押下したボタンのテキストを取得します。エラーの場合、null を返します。
// checkedItem: 選択された項目のindex番号を取得します。エラーの場合、否定ボタンを押した場合、何も選ばれていない場合、バックキーやダイアログの外のタップで閉じた場合は null を返します。
// isSuccess: ダイアログ表示成功のプラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnSingleChoiceItemDialogResult(
  string? buttonText,
  int? checkedItem,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowMultiChoiceDialog - マルチ選択ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.MultiChoiceItemDialogResult += OnMultiChoiceItemDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Multiple Selection";
// 選択肢を設定します。必須項目です。
string[] multiChoiceItems = { "Item 1", "Item 2", "Item 3", "Item 4" };
// デフォルト選択項目の選択状態を設定します。未設定の場合、すべて false が使用されます。
bool[] checkedItems = { false, true, false, true };
// 否定ボタンのテキストを設定します。未設定の場合、"Cancel" が使用されます。
string negativeButtonText = "Cancel";
// 肯定ボタンのテキストを設定します。未設定の場合、"OK" が使用されます。
string positiveButtonText = "OK";
// ダイアログの外をタップした場合、キャンセル可能かを設定します。未設定の場合、true が使用されます。
bool cancelableOnTouchOutside = false;
// バックキーなどでダイアログがキャンセル可能かを設定します。未設定の場合、true が使用されます。
bool cancelable = false;
AndroidDialogManager.Instance.ShowMultiChoiceItemDialog(
  title,
  multiChoiceItems,
  checkedItems,
  negativeButtonText,
  positiveButtonText,
  cancelableOnTouchOutside,
  cancelable
);
#endif
```

<p align="center">
  <img src="images/android/dialog/Example_AndroidDialogManager_ShowMultiChoiceItemDialog.png" alt="Example_AndroidDialogManager_ShowMultiChoiceItemDialog" width="400" />
</p>
- ボタン押下時の結果はイベントで受け取ります。

```csharp
// buttonText:　押下したボタンのテキストを取得します。エラーの場合、null を返します。
// checkedItems: 選択された項目の選択状態を取得します。選択はtrue, 未選択はfalse。エラーの場合、否定ボタンを押した場合、バックキーやダイアログの外のタップで閉じた場合は null を返します。
// isSuccess: ダイアログ表示成功のプラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnMultiChoiceItemDialogResult(
  string? buttonText,
  bool[]? checkedItems,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowInputDialog - 入力ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.TextInputDialogResult += OnTextInputDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Text Input";
// メッセージを設定します。必須項目です。
string message = "Please enter your name";
// プレースホルダーを設定します。未設定の場合、空文字列が使用されます。
string placeholder = "Enter here...";
// 否定ボタンのテキストを設定します。未設定の場合、"Cancel" が使用されます。
string negativeButtonText = "Cancel";
// 肯定ボタンのテキストを設定します。未設定の場合、"OK" が使用されます。
string positiveButtonText = "OK";
// 入力値が空の場合、肯定ボタンが有効になるかを設定します。未設定の場合、false が使用されます。
bool enablePositiveButtonWhenEmpty = false;
// ダイアログの外をタップした場合、キャンセル可能かを設定します。未設定の場合、true が使用されます。
bool cancelableOnTouchOutside = false;
// バックキーなどでダイアログがキャンセル可能かを設定します。未設定の場合、true が使用されます。
bool cancelable = false;
AndroidDialogManager.Instance.ShowTextInputDialog(
  title,
  message,
  placeholder,
  negativeButtonText,
  positiveButtonText,
  enablePositiveButtonWhenEmpty,
  cancelableOnTouchOutside,
  cancelable
);
#endif
```

<p align="center">
  <img src="images/android/dialog/Example_AndroidDialogManager_ShowTextInputDialog.png" alt="Example_AndroidDialogManager_ShowTextInputDialog" width="400" />
</p>
- ボタン押下時の結果はイベントで受け取ります。

```csharp
// buttonText:　押下したボタンのテキストを取得します。エラーの場合、null を返します。
// inputText: 入力されたテキストを取得します。エラーの場合、null を返します。
// isSuccess: ダイアログ表示成功のプラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnTextInputDialogResult(
  string? buttonText,
  string? inputText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowLoginDialog - ログインダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Android.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
AndroidDialogManager.Instance.LoginDialogResult += OnLoginDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: Android (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_ANDROID && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Login";
// メッセージを設定します。必須項目です。
string message = "Please enter your credentials";
// ユーザ名のプレースホルダーを設定します。未設定の場合、"Username" が使用されます。
string usernameHint = "Username";
// パスワードのプレースホルダーを設定します。未設定の場合、"Password" が使用されます。
string passwordHint = "Password";
// 否定ボタンのテキストを設定します。未設定の場合、"Cancel" が使用されます。
string negativeButtonText = "Cancel";
// 肯定ボタンのテキストを設定します。未設定の場合、"Login" が使用されます。
string positiveButtonText = "Login";
// 入力値が空の場合、肯定ボタンが有効になるかを設定します。未設定の場合、false が使用されます。
bool enablePositiveButtonWhenEmpty = false;
// ダイアログの外をタップした場合、キャンセル可能かを設定します。未設定の場合、true が使用されます。
bool cancelableOnTouchOutside = false;
// バックキーなどでダイアログがキャンセル可能かを設定します。未設定の場合、true が使用されます。
bool cancelable = false;
AndroidDialogManager.Instance.ShowLoginDialog(
  title,
  message,
  usernameHint,
  passwordHint,
  negativeButtonText,
  positiveButtonText,
  enablePositiveButtonWhenEmpty,
  cancelableOnTouchOutside,
  cancelable
);
#endif
```

<p align="center">
  <img src="images/android/dialog/Example_AndroidDialogManager_ShowLoginDialog.png" alt="Example_AndroidDialogManager_ShowLoginDialog" width="400" />
</p>
- ボタン押下時の結果はイベントで受け取ります。

```csharp
// buttonText:　押下したボタンのテキストを取得します。エラーの場合、null を返します。
// username: 入力されたユーザ名を取得します。エラーの場合、null を返します。
// password: 入力されたパスワードを取得します。エラーの場合、null を返します。
// isSuccess: ダイアログ表示成功のプラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnLoginDialogResult(
  string? buttonText,
  string? username,
  string? password,
  bool isSuccess,
  string? errorMessage
)
```

---

## iOS

### 1.14.0 での変更

1.14.0 から、iOS のダイアログは 1.x の Unity 向けブリッジではなく、native-toolkit の C ABI 2.0.0（`ios-native-toolkit-capi-2.0.0.xcframework`）で動きます。メソッド、イベント、その引数と既定値は変わりません。1.13.0 との違いは次のとおりです。

#### コードの直し方

- iOS のコードの `using JonghyunKim.NativeToolkit.Runtime.Dialog;` を `using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;` に書き換えてください。macOS のコードの行はそのままにしてください（`MacDialogManager` は移っていません）。1.15.0 で macOS の型も移りました（[1.15.0 での変更](#1150-での変更)を見てください）。
- Dialog の型は名前が変わっていないので、下の消えたデリゲートの型を使っていない限り、直すのは上の `using` の行だけです。Unity は自動では直しません。API Updater はこのパッケージの型への参照を書き換えないので、1.13.0 の名前空間のままのスクリプトはコンパイルに失敗します。このページの例のように `#if UNITY_IOS && !UNITY_EDITOR` の中に書いたコードは Editor ではコンパイルされないので、エラーは iOS の Player をビルドしたときに初めて出ます。
- `IosDialogManager` の中の 6 つのデリゲートの型（`DialogCallback`、`ConfirmDialogCallback`、`DestructiveDialogCallback`、`ActionSheetCallback`、`TextInputDialogCallback`、`LoginDialogCallback`）は無くなりました。1.x のブリッジのコールバックの型で、C ABI に移ってからはパッケージのどこからも使われていませんでした。結果は、このページの例のように `IosDialogManager` のイベントで受け取ってください。

#### iOS の全機能に共通の破壊的変更

- **1.x のネイティブライブラリを同梱しなくなりました。** `ios-native-toolkit-1.3.0.xcframework` と `unity-ios-native-toolkit-1.3.0.xcframework` を外しました。パッケージに入っているのは `ios-native-toolkit-2.0.0.xcframework` と `ios-native-toolkit-capi-2.0.0.xcframework`（native-toolkit の C ABI 2.0.0）です。1.x の Unity 向けブリッジ（`UnityIosPlugin`）を直接呼んでいたコードは動きません。1.13.0 で書き出した Xcode プロジェクトには追加の書き出し（Append）ができません。1.x の XCFramework を参照したままのプロジェクトではビルドが止まるので、新しいフォルダーに書き出してください（Replace）。
- **「Configure Xcode Project」は無くなりました。** メニューの Tools > Native Toolkit > iOS > Configure Xcode Project と、そのウィンドウを削除しました。XCFramework のリンクと埋め込みは、`.meta` の設定に従って Unity が自分で行います。ビルドの後の処理が書き出した Xcode プロジェクトを確かめ、どれかが入っていなければビルドを止めます。
- **iOS 18.0 以降が必要です。** Player Settings > Other Settings > Target minimum iOS Version（または使っているビルドプロファイルの同じ設定）が 18.0 より低いと、ビルドはメッセージを出して止まります。native-toolkit 2.0.0 は iOS 18.0 向けにビルドされていて、iOS 17 以前ではアプリが起動の直後に終わります。[iOS の要件](index.ja.md#ios-の要件)を見てください。

#### 1.13.0 との動作の違い

| 場面 | 1.13.0 | 1.14.0 |
| --- | --- | --- |
| アプリが前面にあるがアクティブでない（scene が `foregroundInactive`）ときに呼ぶ | ダイアログは出ず、`"Failed to get root view controller"` のイベントが 1 回出た | ダイアログが出て、押したボタンがいつもどおりイベントで返ります |
| アプリがバックグラウンドにあるときに呼ぶ | 失敗 `"Failed to get root view controller"` | 失敗 `"Failed to <method>: the app is not in the foreground."` |
| 表示した後、ボタンを押さずにダイアログが消えた | イベントは出なかった | ダイアログが解放されたときに、失敗 `"Failed to <method>: the dialog was closed by the system."` が出ます。まだ何かがダイアログを持っている間は出ません |
| 閉じかけの画面の上に出す | UIKit に断られ、ダイアログもイベントも出なかった | 閉じかけの画面を飛ばし、1 回待ってからダイアログを出します。それでも出せなければ `"Failed to <method>: the dialog could not be shown."` のイベントが出ます |
| `ShowActionSheet` の `options` に `null` の要素がある | すぐに `"Internal error: <例外の文言>"` | すぐに `"Options cannot contain null."` |
| Editor（ビルドターゲットが iOS）で呼ぶ | `"Internal error: <例外の文言>"`（ネイティブの関数が見つからない）とエラーのログ | `"Failed to <method>: the native library is not available."` と警告のログ |
| すぐに出る失敗（空のタイトルなど）のイベントで、ハンドラーが例外を投げた | 例外は `Show*` の呼び出し元まで伝わった | `"<イベント名> callback error: <例外の文言>"`（例: `DialogResult callback error: ...`）としてエラーのログに出し、呼び出し元には伝わりません。後で届く結果のハンドラーは、1.13.0 でもこう扱われていました |
| iPad のアクションシート（ポップオーバーで出る）の基点 | ルートビュー全体 | 最前面の画面の中央。iPad では確かめていません |

`errorMessage` の文言は次のとおりです。`<method>` には `showDialog`、`showConfirmDialog`、`showDestructiveDialog`、`showActionSheet`、`showTextInputDialog`、`showLoginDialog` のどれかが入ります。「すぐ」は `Show*` メソッドが戻る前に、「後で」は戻った後にイベントが出ることを表します。

| 原因 | 時点 | `errorMessage` |
| --- | --- | --- |
| タイトル・メッセージが空（変更なし） | すぐ | `"Title cannot be null or empty."` / `"Message cannot be null or empty."` |
| `options` が `null` または空（変更なし） | すぐ | `"Options cannot be null or empty."` |
| `options` に `null` の要素がある | すぐ | `"Options cannot contain null."` |
| ネイティブライブラリが使えない（Editor など） | すぐ | `"Failed to <method>: the native library is not available."` |
| ライブラリが要求を拒んだ（このパッケージの不具合） | すぐ | `"Failed to <method>: the request was rejected (<name>)."`（`<name>` はエラーの名前。`INVALID_PARAMETER` など） |
| C# の例外（変更なし） | すぐ | `"Internal error: <例外の文言>"` |
| アプリが前面にない | 後で | `"Failed to <method>: the app is not in the foreground."` |
| ダイアログを出せない | 後で | `"Failed to <method>: the dialog could not be shown."` |
| システムがダイアログを閉じた | 後で | `"Failed to <method>: the dialog was closed by the system."` |
| 受け付けた後のそのほかの失敗 | 後で | `"Failed to <method>: <name>."` |

変わらないもの: メソッド、イベントとその引数、既定値。各ダイアログが返すボタンの文言（アクションシートでは、選んだ選択肢かキャンセルボタンの文言）。テキスト入力とログインのダイアログでキャンセルボタンを押すと入力欄の値は `null` になり、空のまま確定すると `""` になること。`enableConfirmWhenEmpty` / `enableLoginWhenEmpty` が `false` なら、入力が空の間はボタンを押せないこと。ダイアログが出ている間に呼ぶと、その上に重ねて出ること。アプリがバックグラウンドに移ってもダイアログは残り、戻ってから答えられること。タイトル・メッセージ・選択肢の検査とその文言。答えたダイアログは、答えた後の `Update` でイベントを 1 回出すこと。

### IosDialogManager

#### ShowDialog - 基本ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.DialogResult += OnDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Hello from Unity";
// メッセージを設定します。必須項目です。
string message = "This is a native iOS dialog!";
// ボタンのテキストを設定します。未設定の場合、"OK" が使用されます。
string buttonText = "OK";
IosDialogManager.Instance.ShowDialog(
  title,
  message,
  buttonText
);
#endif
```

<p align="center">
  <img src="images/ios/dialog/Example_IosDialogManager_ShowDialog.png" alt="Example_IosDialogManager_ShowDialog" width="400" />
</p>
- ボタン押下時の結果はイベントで受け取ります。

```csharp
// buttonText:　押下したボタンのテキストを取得します。エラーの場合、null を返します。
// isSuccess: ダイアログ表示成功のプラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnDialogResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowConfirmDialog - 確認ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.ConfirmDialogResult += OnConfirmDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Confirm Action";
// メッセージを設定します。必須項目です。
string message = "Are you sure you want to proceed?";
// 確認ボタンのテキストを設定します。未設定の場合、"OK" が使用されます。
string confirmButtonText = "Yes";
// キャンセルボタンのテキストを設定します。未設定の場合、"Cancel" が使用されます。
string cancelButtonText = "No";
IosDialogManager.Instance.ShowConfirmDialog(
  title,
  message,
  confirmButtonText,
  cancelButtonText
);
#endif
```

<p align="center">
  <img src="images/ios/dialog/Example_IosDialogManager_ShowConfirmDialog.png" alt="Example_IosDialogManager_ShowConfirmDialog" width="400" />
</p>
- ボタン押下時の結果はイベントで受け取ります。

```csharp
// buttonText:　押下したボタンのテキストを取得します。エラーの場合、null を返します。
// isSuccess: ダイアログ表示成功のプラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnConfirmDialogResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowDestructiveDialog - ディストラクティブなダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.DestructiveDialogResult += OnDestructiveDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Delete File";
// メッセージを設定します。必須項目です。
string message = "This action cannot be undone. Are you sure?";
// 破壊的操作の確認ボタンのテキストを設定します。未設定の場合、"Delete" が使用されます。
string destructiveButtonText = "Delete";
// キャンセルボタンのテキストを設定します。未設定の場合、"Cancel" が使用されます。
string cancelButtonText = "Cancel";
IosDialogManager.Instance.ShowDestructiveDialog(
  title,
  message,
  destructiveButtonText,
  cancelButtonText
);
#endif
```

<p align="center">
  <img src="images/ios/dialog/Example_IosDialogManager_ShowDestructiveDialog.png" alt="Example_IosDialogManager_ShowDestructiveDialog" width="400" />
</p>
- ボタン押下時の結果はイベントで受け取ります。

```csharp
// buttonText:　押下したボタンのテキストを取得します。エラーの場合、null を返します。
// isSuccess: ダイアログ表示成功のプラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnDestructiveDialogResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowActionSheet - アクションシート

- 名前空間をインポートします。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.ActionSheetResult += OnActionSheetResult;
#endif
```

- アクションシートを表示します。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Select Source";
// メッセージを設定します。必須項目です。
string message = "Choose where to get the file from";
// 選択肢を設定します。必須項目です。
string[] options = { "Camera", "Photo Library", "Documents" };
// キャンセルボタンのテキストを設定します。未設定の場合、"Cancel" が使用されます。
string cancelButtonText = "Cancel";
IosDialogManager.Instance.ShowActionSheet(
  title,
  message,
  options,
  cancelButtonText
);
#endif
```

<p align="center">
  <img src="images/ios/dialog/Example_IosDialogManager_ShowActionSheet.png" alt="Example_IosDialogManager_ShowActionSheet" width="400" />
</p>
- ボタン押下時の結果はイベントで受け取ります。

```csharp
// buttonText:　押下したボタンのテキストを取得します。エラーの場合、null を返します。
// isSuccess: ダイアログ表示成功のプラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnActionSheetResult(
  string? buttonText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowTextInputDialog - 入力ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.TextInputDialogResult += OnTextInputDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Enter Name";
// メッセージを設定します。必須項目です。
string message = "Please enter your name";
// プレースホルダーを設定します。未設定の場合、空文字列が使用されます。
string placeholder = "Your name here";
// 確認ボタンのテキストを設定します。未設定の場合、"OK" が使用されます。
string confirmButtonText = "OK";
// キャンセルボタンのテキストを設定します。未設定の場合、"Cancel" が使用されます。
string cancelButtonText = "Cancel";
// 入力値が空の場合、確認ボタンが有効になるかを設定します。未設定の場合、false が使用されます。
bool enableConfirmWhenEmpty = false;
IosDialogManager.Instance.ShowTextInputDialog(
  title,
  message,
  placeholder,
  confirmButtonText,
  cancelButtonText,
  enableConfirmWhenEmpty
);
#endif
```

<p align="center">
  <img src="images/ios/dialog/Example_IosDialogManager_ShowTextInputDialog.png" alt="Example_IosDialogManager_ShowTextInputDialog" width="400" />
</p>
- ボタン押下時の結果はイベントで受け取ります。

```csharp
// buttonText:　押下したボタンのテキストを取得します。エラーの場合、null を返します。
// inputText: 入力されたテキストを取得します。エラーの場合とキャンセルボタンを押した場合は null を返します。
// isSuccess: ダイアログ表示成功のプラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnTextInputDialogResult(
  string? buttonText,
  string? inputText,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowLoginDialog - ログインダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.iOS.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
IosDialogManager.Instance.LoginDialogResult += OnLoginDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: iOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_IOS && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Login Required";
// メッセージを設定します。必須項目です。
string message = "Please enter your credentials";
// ユーザ名のプレースホルダーを設定します。未設定の場合、"Username" が使用されます。
string usernamePlaceholder = "Username";
// パスワードのプレースホルダーを設定します。未設定の場合、"Password" が使用されます。
string passwordPlaceholder = "Password";
// ログインボタンのテキストを設定します。未設定の場合、"Login" が使用されます。
string loginButtonText = "Login";
// キャンセルボタンのテキストを設定します。未設定の場合、"Cancel" が使用されます。
string cancelButtonText = "Cancel";
// 入力値が空の場合、ログインボタンが有効になるかを設定します。未設定の場合、false が使用されます。
bool enableLoginWhenEmpty = false;
IosDialogManager.Instance.ShowLoginDialog(
  title,
  message,
  usernamePlaceholder,
  passwordPlaceholder,
  loginButtonText,
  cancelButtonText,
  enableLoginWhenEmpty
);
#endif
```

<p align="center">
  <img src="images/ios/dialog/Example_IosDialogManager_ShowLoginDialog.png" alt="Example_IosDialogManager_ShowLoginDialog" width="400" />
</p>
- ボタン押下時の結果はイベントで受け取ります。

```csharp
// buttonText:　押下したボタンのテキストを取得します。エラーの場合、null を返します。
// username: 入力されたユーザ名を取得します。エラーの場合とキャンセルボタンを押した場合は null を返します。
// password: 入力されたパスワードを取得します。エラーの場合とキャンセルボタンを押した場合は null を返します。
// isSuccess: ダイアログ表示成功のプラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnLoginDialogResult(
  string? buttonText,
  string? username,
  string? password,
  bool isSuccess,
  string? errorMessage
)
```

---

## Windows

### 1.12.0 での変更

1.12.0 から、Windows のダイアログは native-toolkit の C ABI 2.0.0（`windows-native-toolkit-capi-2.0.0.dll`）で動きます。メソッド、イベント、その引数は変わりません。1.11.0 との違いは次のとおりです。

- **名前空間。** `WindowsDialogManager`、`Win32MessageBox`、`WindowsDialogErrorCodes` は `JonghyunKim.NativeToolkit.Runtime.Windows.Dialog` にあります。Windows のコードの `using JonghyunKim.NativeToolkit.Runtime.Dialog;` を書き換えてください。iOS / macOS の型の名前空間は変わりません（macOS の型は 1.15.0 で移りました。[1.15.0 での変更](#1150-での変更)を見てください）。Android の型は 1.13.0 で移りました（[1.13.0 での変更](#1130-での変更)を見てください）。
- **Editor。** Windows の型は Editor でもコンパイルされます。Editor で呼ぶとダイアログは出ず、イベントで `-5` が返ります。
- **予約されたエラーコード。** `errorCode` には、OS の値のほかに下の値が入ります。OS の `HRESULT` も負の値なので、符号ではなく定数と比べてください。

| 定数（`WindowsDialogErrorCodes`） | 値 | 意味 |
| --- | --- | --- |
| `Cancelled` | -1 | ファイル・フォルダのダイアログでユーザーがキャンセルした（`isCancelled = true`、`isSuccess = true`） |
| `InvalidArgument` | -2 | ダイアログを出す前に拒んだ（空のタイトル・メッセージ、使えないフラグ、パターンの無いフィルタ） |
| `Unknown` | -3 | 詳しく言えない失敗 |
| `NativeUnavailable` | -4 | ネイティブライブラリが無い、関数が無い、読み込めない、または C ABI 2.x でない |
| `PlatformUnavailable` | -5 | Windows の Player でない（Editor など）。ダイアログは出ない |

| 場面 | 1.11.0 | 1.12.0 |
| --- | --- | --- |
| `bufferSize` | バッファの大きさとして使い、超えると失敗 | 無視されます。パス 1 本は 1023 文字まで、複数選択は全体で 32768 文字までで、超えると OS のエラーコードが返ります |
| 空のタイトル・メッセージ | 空のダイアログが出て、イベントが最大 3 回 | ダイアログは出ず、`-2` のイベントが 1 回 |
| `MB_SYSTEMMODAL`、`MB_TASKMODAL`、`MB_RIGHT`、`MB_RTLREADING` | そのまま Windows に渡した | ダイアログは出ず `-2`。使えるのは、ボタン 7 種、アイコン 4 種、既定ボタン 4 種、`MB_APPLMODAL`、`MB_TOPMOST`、`MB_HELP`（0x4000） |
| パターンの無いフィルタの組 | そのまま Windows に渡した | `-2` |
| パターンの中の空の要素（`"*.txt;;*.log"`） | そのまま Windows に渡した | `"*.txt;*.log"` に詰める |
| 組の無いフィルタ（`""`） | 空のフィルタ | 「すべてのファイル」の 1 組 |
| `ShowSaveFileDialog` の `defExt = ""` | 選んだフィルタの拡張子を Windows が足した（`new` → `new.txt`） | 入力したままの名前が返ります（`new` → `new`）。拡張子を付けたいときは `defExt` を渡してください（既定値の `"txt"` なら `new.txt`） |
| `ShowFolderDialog` の `title = ""` | 空のタイトル | システムのタイトル |
| ドライブ直下で複数のファイルを選ぶ | `C:\\a.txt` | `C:\a.txt` |
| メッセージボックスが 0 を返し、OS のエラーも無い | `(0, true, null)` | `(0, false, -3)` |
| ネイティブライブラリが無い・読み込めない | 呼び出しで例外 | 例外は出ず、イベントで `-4` |
| そのほかの C# 側の例外 | 呼び出し側に例外 | 例外は出ず、イベントで `-3` |
| 文字列の中の対になっていないサロゲート | そのまま | U+FFFD に置き換わる |

### WindowsDialogManager

#### ShowDialog - 基本ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.AlertDialogResult += OnAlertDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Native Windows Dialog";
// メッセージを設定します。必須項目です。
string message = "This is a native Windows dialog!";
// ボタンの種類を設定します。ここでは OK と キャンセル ボタンを表示します。未設定の場合、MB_OK が使用されます。
uint buttons = Win32MessageBox.MB_OKCANCEL;
// アイコンを設定します。ここでは情報アイコンを表示します。未設定の場合、MB_ICONINFORMATION が使用されます。
uint icon = Win32MessageBox.MB_ICONINFORMATION;
// デフォルトボタンを設定します。ここでは2番目のボタンをデフォルトにします。未設定の場合、MB_DEFBUTTON1 が使用されます。
uint defbutton = Win32MessageBox.MB_DEFBUTTON2;
// オプションを設定します。ここではアプリケーションモーダルを指定します。未設定の場合、MB_APPLMODAL が使用されます。
uint options = Win32MessageBox.MB_APPLMODAL;
WindowsDialogManager.Instance.ShowDialog(
  title,
  message,
  buttons,
  icon,
  defbutton,
  options
);
#endif
```

<p align="center">
  <img src="images/windows/dialog/Example_WindowsDialogManager_ShowDialog.png" alt="Example_WindowsDialogManager_ShowDialog" width="300" />
</p>
- 結果はイベントで受け取ります。

```csharp
// result: 押下したボタンの識別子を取得します。エラーの場合、null を返します。
// isSuccess: ダイアログ表示成功のフラグを取得します。成功の場合、true を返します。
// errorCode: エラーが発生した場合、エラーコードを取得します。成功の場合、null を返します。

private void OnAlertDialogResult(
  int? result,
  bool isSuccess,
  int? errorCode
)
```

#### ShowFileDialog - ファイル選択ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.FileDialogResult += OnFileDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// バッファサイズを設定します。未設定の場合、1024 が使用されます。
uint bufferSize = 1024;
// フィルタを設定します。各フィルタはヌル文字 (\0) で区切り、最後に二重のヌル文字で終了します。未設定の場合、"All Files\0*.*\0\0" が使用されます。
string filter = "All Files\0*.*\0\0";
WindowsDialogManager.Instance.ShowFileDialog(
  bufferSize,
  filter
);
#endif
```

<p align="center">
  <img src="images/windows/dialog/Example_WindowsDialogManager_ShowFileDialog.png" alt="Example_WindowsDialogManager_ShowFileDialog" width="1000" />
</p>
- 結果はイベントで受け取ります。

```csharp
// filePath: 選択されたファイルパスを取得します。キャンセルや失敗の場合は null を返します。
// isCancelled: ユーザがダイアログをキャンセルしたかどうかを取得します。
// isSuccess: ダイアログ表示成功のフラグを取得します。成功の場合、true を返します。
// errorCode: エラーが発生した場合、エラーコードを取得します。成功の場合、null を返します。

private void OnFileDialogResult(
  string? filePath,
  bool isCancelled,
  bool isSuccess,
  int? errorCode
)
```

#### ShowMultiFileDialog - 複数ファイル選択ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.MultiFileDialogResult += OnMultiFileDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// バッファサイズを設定します。未設定の場合、4096 が使用されます。
uint bufferSize = 4096;
// フィルタを設定します。各フィルタはヌル文字 (\0) で区切り、最後に二重のヌル文字で終了します。未設定の場合、"All Files\0*.*\0\0" が使用されます。
string filter = "All Files\0*.*\0\0";
WindowsDialogManager.Instance.ShowMultiFileDialog(
  bufferSize,
  filter
);
#endif
```

<p align="center">
  <img src="images/windows/dialog/Example_WindowsDialogManager_ShowMultiFileDialog.png" alt="Example_WindowsDialogManager_ShowMultiFileDialog" width="1000" />
</p>
- 結果はイベントで受け取ります。

```csharp
// filePaths: 選択されたファイルパスの ArrayList を取得します。キャンセルや失敗の場合は null を返します。
// isCancelled: ユーザがダイアログをキャンセルしたかどうかを取得します。
// isSuccess: ダイアログ表示成功のフラグを取得します。成功の場合、true を返します。
// errorCode: エラーが発生した場合、エラーコードを取得します。成功の場合、null を返します。

private void OnMultiFileDialogResult(
  ArrayList? filePaths,
  bool isCancelled,
  bool isSuccess,
  int? errorCode
)
```

#### ShowFolderDialog - フォルダ選択ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.FolderDialogResult += OnFolderDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// バッファサイズを設定します。未設定の場合、1024 が使用されます。
uint bufferSize = 1024;
// タイトルを設定します。未設定の場合、"Select Folder" が使用されます。
string title = "Select Folder";
WindowsDialogManager.Instance.ShowFolderDialog(
  bufferSize,
  title
);
#endif
```

<p align="center">
  <img src="images/windows/dialog/Example_WindowsDialogManager_ShowFolderDialog.png" alt="Example_WindowsDialogManager_ShowFolderDialog" width="1000" />
</p>
- 結果はイベントで受け取ります。

```csharp
// folderPath: 選択されたフォルダパスを取得します。キャンセルや失敗の場合は null を返します。
// isCancelled: ユーザがダイアログをキャンセルしたかどうかを取得します。
// isSuccess: ダイアログ表示成功のフラグを取得します。成功の場合、true を返します。
// errorCode: エラーが発生した場合、エラーコードを取得します。成功の場合、null を返します。

private void OnFolderDialogResult(
  string? folderPath,
  bool isCancelled,
  bool isSuccess,
  int? errorCode
)
```

#### ShowMultiFolderDialog - 複数フォルダ選択ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.MultiFolderDialogResult += OnMultiFolderDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// バッファサイズを設定します。未設定の場合、4096 が使用されます。
uint bufferSize = 4096;
// タイトルを設定します。未設定の場合、"Select Folders" が使用されます。
string title = "Select Folders";
WindowsDialogManager.Instance.ShowMultiFolderDialog(
  bufferSize,
  title
);
#endif
```

<p align="center">
  <img src="images/windows/dialog/Example_WindowsDialogManager_ShowMultiFolderDialog.png" alt="Example_WindowsDialogManager_ShowMultiFolderDialog" width="1000" />
</p>
- 結果はイベントで受け取ります。

```csharp
// folderPaths: 選択されたフォルダパスの ArrayList を取得します。キャンセルや失敗の場合は null を返します。
// isCancelled: ユーザがダイアログをキャンセルしたかどうかを取得します。
// isSuccess: ダイアログ表示成功のフラグを取得します。成功の場合、true を返します。
// errorCode: エラーが発生した場合、エラーコードを取得します。成功の場合、null を返します。

private void OnMultiFolderDialogResult(
  ArrayList? folderPaths,
  bool isCancelled,
  bool isSuccess,
  int? errorCode
)
```

#### ShowSaveFileDialog - ファイル保存ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.Windows.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
WindowsDialogManager.Instance.SaveFileDialogResult += OnSaveFileDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: Windows (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
// バッファサイズを設定します。未設定の場合、1024 が使用されます。
uint bufferSize = 1024;
// フィルタを設定します。各フィルタはヌル文字 (\0) で区切り、最後に二重のヌル文字で終了します。未設定の場合、"All Files\0*.*\0\0" が使用されます。
string filter = "All Files\0*.*\0\0";
// デフォルトの拡張子を設定します。未設定の場合、"txt" が使用されます。
string defExt = "txt";
WindowsDialogManager.Instance.ShowSaveFileDialog(
  bufferSize,
  filter,
  defExt
);
#endif
```

<p align="center">
  <img src="images/windows/dialog/Example_WindowsDialogManager_ShowSaveFileDialog.png" alt="Example_WindowsDialogManager_ShowSaveFileDialog" width="1000" />
</p>
- 結果はイベントで受け取ります。

```csharp
// filePath: 保存先のファイルパスを取得します。キャンセルや失敗の場合は null を返します。
// isCancelled: ユーザがダイアログをキャンセルしたかどうかを取得します。
// isSuccess: ダイアログ表示成功のフラグを取得します。成功の場合、true を返します。
// errorCode: エラーが発生した場合、エラーコードを取得します。 成功の場合、null を返します。

private void OnSaveFileDialogResult(
  string? filePath,
  bool isCancelled,
  bool isSuccess,
  int? errorCode
)
```

---

## macOS

### 1.15.0 での変更

1.15.0 から、macOS のダイアログは 1.x の Unity 向けブリッジではなく、native-toolkit の C ABI 2.0.0（`mac-native-toolkit-capi-2.0.0.xcframework`）で動きます。メソッドとイベント、その引数の並びと既定値は変わりません。名前空間と、引数に使う型の名前は変わりました。1.14.0 との違いは次のとおりです。

#### コードの直し方

- macOS のコードの `using JonghyunKim.NativeToolkit.Runtime.Dialog;` を `using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;` に書き換えてください。`MacDialogManager` は 1.15.0 で `JonghyunKim.NativeToolkit.Runtime.macOS.Dialog` に移りました。アイコンのために `using JonghyunKim.NativeToolkit.Runtime.Common;` を書いていた場合、`MacIconConfiguration` も同じ `JonghyunKim.NativeToolkit.Runtime.macOS.Dialog` にあるので、ダイアログのためにはその行は要りません。
- 次の型の名前が変わりました。欄、コンストラクター、入れ子の enum（`MacDialogOptions.AlertStyle`、`MacIconConfiguration.IconType` など）、既定値は変わりません。

  | 1.14.0 | 1.15.0 |
  | --- | --- |
  | `JonghyunKim.NativeToolkit.Runtime.Dialog.DialogButton` | `JonghyunKim.NativeToolkit.Runtime.macOS.Dialog.MacDialogButton` |
  | `JonghyunKim.NativeToolkit.Runtime.Dialog.DialogOptions` | `JonghyunKim.NativeToolkit.Runtime.macOS.Dialog.MacDialogOptions` |
  | `JonghyunKim.NativeToolkit.Runtime.Common.IconConfiguration` | `JonghyunKim.NativeToolkit.Runtime.macOS.Dialog.MacIconConfiguration` |

- `DialogButtonsWrapper`（1.x のブリッジにボタンを JSON で渡すための型）は無くなりました。macOS で使う場所はありませんでした。
- 古い名前空間 `JonghyunKim.NativeToolkit.Runtime.Dialog` は無くなりました。古い `using` の行は、どの OS のコードでもコンパイルエラーになります。macOS のコードでは上のとおり書き換え、Mac の型を使わないコード（1.13.0・1.14.0 の案内に従って Android・iOS・Windows のコードに残した行など）では消してください。直す必要があるのは、`using` の行と型の名前です。Unity は自動では直しません。API Updater はこのパッケージの型への参照を書き換えないので、1.14.0 の型の名前のままのスクリプトはコンパイルに失敗します。このページの例のように `#if UNITY_STANDALONE_OSX && !UNITY_EDITOR` の中に書いたコードは macOS の Player をビルドしたときにだけコンパイルされるので、エラーもそのときに初めて出ます。
- `[SerializeReference]` の欄に `IconConfiguration` として保存した値は、`MacIconConfiguration` として読み込まれます。
- エラーの文言のうち「IconConfiguration ...」で始まるものと `MacIconConfiguration.ToString()` は、1.14.0 と同じく「IconConfiguration」のままです。

#### macOS の全機能に共通の破壊的変更

- **1.x のネイティブライブラリを同梱しなくなりました。** `UnityMacPlugin.framework`（1.x の Unity 向けブリッジ）を外しました。パッケージに入っているのは `mac-native-toolkit-2.0.0.xcframework` と `mac-native-toolkit-capi-2.0.0.xcframework`（native-toolkit の C ABI 2.0.0）です。1.x のブリッジを直接呼んでいたコードは動きません。1.14.0 で「Configure Xcode Project」を当てたプロジェクトのように、1.x のライブラリ（`unity-mac-native-toolkit-1.3.0.xcframework`）を参照したままの Xcode プロジェクトに「Append」で書き出すと、ビルドは止まります。「Replace」で書き出すか、新しいフォルダーに書き出してください。
- **「Configure Xcode Project」は無くなりました。** メニューの Tools > Native Toolkit > macOS > Configure Xcode Project と、そのウィンドウ、公開の `MacFrameworkPatcher` を削除しました。書き出しのたびに、ビルドの後の処理が 2 つのライブラリのリンクと埋め込み、通知の準備（`Main.cpp`）を行います。
- **「Create Xcode Project」が必要です。** macOS のビルドは、Build Profile（または Build Settings）の Create Xcode Project を有効にして、書き出した Xcode プロジェクトからアプリを組んでください。macOS の Editor では、無効のままだと、macOS の機能を使わないアプリでも、ビルドは最初にメッセージを出して止まります。Test Runner で macOS の Player に向けてテストを走らせるときのビルドも同じです（コードから読んだもので、確かめていません）。Windows の Editor ではビルドは止まりませんが、できたアプリでは macOS の機能がすべて「使えない」の失敗になります（[macOS の要件](index.ja.md#macos-の要件)を見てください）。
- **macOS 15.0 以降が必要です。** Player Settings > Other Settings > Minimum macOS Version（または使っているビルドプロファイルの同じ設定）が 15.0 より低いと、ビルドはメッセージを出して止まります。[macOS の要件](index.ja.md#macos-の要件)を見てください。

#### 1.14.0 との動作の違い

| 場面 | 1.14.0 | 1.15.0 |
| --- | --- | --- |
| アプリが前面にない（アクティブでない、またはウインドウがすべてしまわれているか別の Space にある）ときに呼ぶ | ダイアログが出た | ダイアログは出ず、`"Failed to <method>: the app is not in the foreground."` のイベントが 1 回出ます。前面かどうかは呼んだときではなく、ダイアログを出すときに確かめます。そのため、前のダイアログが出ている間にほかのアプリに移ると、続けて呼んだダイアログもこうなります。バックグラウンドから呼んだ場合は確かめました。ウインドウをしまった場合と別の Space の場合は確かめていません |
| `keyEquivalent` が `null` のボタンで Escape・Return を押す | 効かなかった（`null` を `""` に変えて渡していた） | macOS の既定のとおりに効きます。タイトルが `Cancel` のボタンは Escape で押され、既定のボタンが無いときは 1 つ目のボタンが Return で押されます。既定のボタン（`isDefault: true`）が Return を持つのは 1.14.0 と同じです。キーを付けたくないボタンには `keyEquivalent: ""` を渡してください |
| ヘルプボタンを押したときの `suppressionState` | 押したときのチェックボックスの状態 | いつも `false` |
| 同じフレームで `ShowDialog` の後にパネル（`ShowFileDialog` など）を呼ぶ | アラートは次の `Update` で出すので、パネルが先に出た | 呼んだ順に出ます（アラートが先）。確かめていません |
| `buttons` が `null` | `NullReferenceException` が呼び出し元に出て、イベントは出なかった | すぐに `"No buttons provided for the dialog."` が 1 回 |
| `buttons` に `null` の要素がある | `NullReferenceException` が呼び出し元に出た | その要素を飛ばして出します。タイトルが `null` のボタンと同じく、`buttonIndex` は飛ばした後の並びで数えます |
| `options` が `null` | すぐに `"No options provided for the dialog."` が出た後、既定の設定のアラートが出て、押したボタンでもう 1 回イベントが出た | すぐに `"No options provided for the dialog."` が 1 回出るだけで、アラートは出ません |
| アイコンの確かめに失敗する（`SystemSymbol` で `value` が空など） | すぐに確かめの文言が出た後、`ShowDialog` が戻った後にもう 1 回 `"Invalid dialog configuration: <同じ文言>"` が出た | すぐに確かめの文言が 1 回出るだけです |
| アイコンの `colors` に `null` の要素がある | 色をすべて捨てた（Palette では後で失敗した） | `null` の要素だけを捨てます。Palette の色の数（1〜3）は捨てた後の数で確かめます |
| `alertStyle`、アイコンの `type`・`mode`・`weight`・`scale` が enum に無い値（キャストで作った値）、アイコンの `size` が負か有限でない | 確かめていません | すぐに失敗のイベントが 1 回出ます（文言は下の表） |
| メッセージ（6 つのメソッドすべて）や `ShowSaveFileDialog` の `defaultFileName` が `null`（パネルの `message` と `defaultFileName` の既定値は `null`） | アプリが落ちた | 落ちません。メッセージや名前なしで出ます |
| ダイアログを出している間にガベージコレクションが走る | 結果のイベントが失われることがあった | 失われません |
| アプリのほかのコードが `NSApp.abortModal()` や `stopModal()` でダイアログを閉じた | アラートは 1 つ目のボタンを押したのと同じ成功、パネルは取り消し | `"Failed to <method>: the dialog was closed by the system."` が 1 回。確かめていません |
| Editor で呼ぶ | ビルドターゲットが macOS のとき、ネイティブの関数が見つからない例外になった（アラートはイベントが出ず、パネルは `"Internal error: <例外の文言>"`）。ほかのターゲットでは `MacDialogManager` が無く、参照するコードはコンパイルできなかった | ビルドターゲットに関わらずコンパイルでき、すぐに `"Failed to <method>: the native library is not available."` が 1 回出ます |
| `ShowDialog` のボタンの `title`・`keyEquivalent`、`suppressionButtonTitle`、アイコンの `value`・`colors` の文字列の途中にある U+0000 | JSON で渡していたので、U+0000 の後ろも渡った | 最初の U+0000 の手前で切れます（C の文字列で渡すため）。コードから読んだもので、動かして確かめていません。題とメッセージ、パネルの引数は 1.14.0 も C の文字列で渡していたので変わりません |

`errorMessage` の文言は次のとおりです。`<method>` には `showDialog`、`showFileDialog`、`showMultiFileDialog`、`showFolderDialog`、`showMultiFolderDialog`、`showSaveFileDialog` のどれかが入ります。「すぐ」は `Show*` メソッドが戻る前に、「後で」は戻った後にイベントが出ることを表します。

| 原因 | 時点 | `errorMessage` |
| --- | --- | --- |
| タイトルが空（変更なし） | すぐ | `"Title cannot be null or empty."` |
| `buttons` が `null` か空、またはタイトルのあるボタンが無い | すぐ | `"No buttons provided for the dialog."` |
| 既定のボタンが 2 つ以上（変更なし） | すぐ | `"Multiple default buttons provided for the dialog."` |
| `options` が `null`（変更なし） | すぐ | `"No options provided for the dialog."` |
| アイコンの設定が足りない（変更なし） | すぐ | `"IconConfiguration of type <type> requires a non-empty value."`、`"IconConfiguration of type SystemSymbol requires a rendering mode."`、`"IconConfiguration of type SystemSymbol with Palette mode requires at least one color."`、`"IconConfiguration of type SystemSymbol with Palette mode requires at most three colors."` |
| `alertStyle` が enum に無い値 | すぐ | `"Unknown alert style."` |
| アイコンの enum の欄が enum に無い値 | すぐ | `"IconConfiguration has an undefined <field> value."`（`<field>` は `type`、`mode`、`weight`、`scale` のどれか） |
| アイコンの `size` が負か有限でない | すぐ | `"IconConfiguration size must be a positive number."` |
| `allowedContentTypes` に `null` の要素がある（変更なし） | すぐ | `"Internal error: <例外の文言>"`（文言に `allowedContentTypes[<番号>] is null.` が入ります） |
| ネイティブライブラリが使えない（Editor など） | すぐ | `"Failed to <method>: the native library is not available."` |
| ライブラリが要求を拒んだ（このパッケージの不具合） | すぐ | `"Failed to <method>: the request was rejected (<name>)."`（`<name>` はエラーの名前。`INVALID_PARAMETER` など） |
| 要求を組む途中の C# の例外 | すぐ | `"Internal error: <例外の文言>"` |
| アプリが前面にない | 後で | `"Failed to <method>: the app is not in the foreground."` |
| ダイアログを出せない | 後で | `"Failed to <method>: the dialog could not be shown."` |
| ほかのコードがダイアログを閉じた | 後で | `"Failed to <method>: the dialog was closed by the system."` |
| ライブラリが要求の中身を不正とした | 後で | `"Failed to <method>: the request was invalid."` |
| ライブラリがダイアログを取り消した（`CANCELED`） | 後で | `"Failed to <method>: the dialog was canceled."` |
| 受け付けた後のそのほかの失敗 | 後で | `"Failed to <method>: <name>."` |

変わらないもの: メソッド、イベントとその引数、既定値。アラートは押したボタンのタイトルと番号を返すこと（タイトルが `null` のボタンは出さず、番号はそれを除いた並びで数えます）。ヘルプボタンを押してもアラートは閉じず、押すたびに `AlertDialogResult` が `helpButtonPressed` を `true`、`buttonTitle` を `null`、`buttonIndex` を `-1` にして出ること。`showsSuppressionButton` が `false` なら `suppressionButtonTitle` は無視されること。パネルを選ばずに閉じると `isCancelled` が `true`、パスと `directoryURL` が `null`、数が `-1` になること。`allowedContentTypes` はファイル名の拡張子（`"txt"` など）であること（1.x の API の説明にあった「UTI」は誤りでした）。空の `directoryPath` は `null` と同じく既定の場所で開くこと。ダイアログが出ている間に呼ぶと、前のダイアログを閉じた後に出ること。答えたダイアログは、答えた後の `Update` でイベントを 1 回出すこと。後で届く結果のハンドラーが例外を投げると、`"<イベント名> callback error: <例外の文言>"`（例: `AlertDialogResult callback error: ...`）としてエラーのログに出ること。

1.14.0 のマニュアルの誤り: パネルを取り消したときの数は `0` ではなく `-1`、`AlertDialogResult` の引数は 5 つではなく 6 つ（`helpButtonPressed` を含みます）でした。どちらも 1.14.0 から同じ動きで、このページの例は直してあります。

### MacDialogManager

#### ShowDialog - 基本ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.AlertDialogResult += OnAlertDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Hello from Unity";
// メッセージを設定します。未設定の場合、表示されません。
string message = "This is a native macOS dialog!";
// ボタンを設定します。最低1個のボタンが必要です。
MacDialogButton[] buttons = {
  // title: ボタンのタイトルを設定します。必須項目です。
  // isDefault: デフォルトボタンに設定する場合、true を指定します。省略時は false です。1個のダイアログにつき、1つのデフォルトボタンのみ設定可能です。
  // keyEquivalent: ボタンのキーショートカットを設定します。省略時は null で、macOS の既定に従います（タイトルが Cancel のボタンは Escape、既定のボタンが無いときは 1 つ目のボタンが Return）。"" を指定するとショートカットなしになります。isDefault が true の場合、自動的に Enter キーが割り当てられます。
  new MacDialogButton(title: "OK", isDefault: true),
  new MacDialogButton(title: "Cancel", keyEquivalent: "\u001b"),
  new MacDialogButton(title: "Delete", keyEquivalent: "d")
};
// オプションを設定します。必須項目です。
MacDialogOptions options = new MacDialogOptions(
  // alertStyle: ダイアログのスタイルを設定します。必須項目です。
  alertStyle: MacDialogOptions.AlertStyle.Informational,
  // showsHelp: ヘルプボタンを表示する場合、true を指定します。省略時は false です。
  showsHelp: true,
  // showsSuppressionButton: サプレッションチェックボックスを表示する場合、true を指定します。省略時は false です。
  showsSuppressionButton: true,
  // suppressionButtonTitle: サプレッションチェックボックスのタイトルを設定します。省略時は OSデフォルトのタイトルが使用されます。showsSuppressionButton が false の場合、無視されます。
  suppressionButtonTitle: "Don't show this again",
  // icon: ダイアログに表示するアイコンを設定します。
  icon: new MacIconConfiguration(
    // 以下はアイコンのタイプごとの設定方法例です。必要に応じて設定してください。
    ...
  )
);

// アイコンのタイプがシステムシンボルアイコンの例です。
MacDialogOptions options = new MacDialogOptions(
  ...
  icon: new MacIconConfiguration(
    // type: アイコンのタイプがシステムシンボルです。必須項目です。
    type: MacIconConfiguration.IconType.SystemSymbol,
    // value: システムシンボルの名前を設定します。必須項目です。
    value: "info.square.fill",
    // mode: アイコンのレンダリングモードを設定します。必須項目です。
    mode: MacIconConfiguration.RenderingMode.Palette,
    // colors: アイコンのカラー配列を設定します。レンダリングモードが Palette の場合、1～3色を指定可能で必須です。レンダリングモードが Hierarchical の場合、1色が指定可能です。色は #RRGGBB または colorname 形式で指定します。
    colors: new List<string> { "white", "systemblue", "systemblue" },
    // size: アイコンのサイズをポイント単位で設定します。省略時は OSデフォルト値が使用されます。ダイアログでは制限により設定しても無効です。
    size: 64f,
    // weight: アイコンのウェイトを設定します。省略時は OSデフォルト値が使用されます。
    weight: MacIconConfiguration.Weight.Regular,
    // scale: アイコンのスケールを設定します。省略時は OSデフォルト値が使用されます。ダイアログでは制限により設定しても無効です。
    scale: MacIconConfiguration.Scale.Medium
  )
);

// アイコンのタイプがファイルパスの場合の例です。
MacDialogOptions options = new MacDialogOptions(
  ...
  icon: new MacIconConfiguration(
    // type: アイコンのタイプがファイルパスです。必須項目です。
    type: MacIconConfiguration.IconType.FilePath,
    // value: ファイルパスを設定します。必須項目です。
    value: "/Users/user/Downloads/test.png"
  )
);

// アイコンのタイプが名前付き画像の場合の例です。
MacDialogOptions options = new MacDialogOptions(
  ...
  icon: new MacIconConfiguration(
    // type: アイコンのタイプが名前付き画像です。必須項目です。
    type: MacIconConfiguration.IconType.NamedImage,
    // value: 名前付き画像の名前を設定します。必須項目です。
    value: "test-image"
  )
);

// アイコンのタイプがアプリアイコンの場合の例です。
MacDialogOptions options = new MacDialogOptions(
  ...
  icon: new MacIconConfiguration(
    // type: アイコンのタイプがアプリアイコンです。必須項目です。
    type: MacIconConfiguration.IconType.AppIcon
  )
);

// アイコンのタイプがシステム画像の場合の例です。
MacDialogOptions options = new MacDialogOptions(
  ...
  icon: new MacIconConfiguration(
    // type: アイコンのタイプがシステム画像です。必須項目です。
    type: MacIconConfiguration.IconType.SystemImage,
    // value: システム画像の名前を設定します。必須項目です。
    value: "cautionName"
  )
);

MacDialogManager.Instance.ShowDialog(
  title,
  message,
  buttons,
  options
);
#endif
```

<p align="center">
  <img src="images/mac/dialog/Example_MacDialogManager_ShowDialog.png" alt="Example_MacDialogManager_ShowDialog" width="400" />
</p>
- ボタン押下時の結果はイベントで受け取ります。

```csharp
// buttonTitle: 押下したボタンのタイトルを取得します。エラーの場合、null を返します。
// buttonIndex: 押下したボタンの index を取得します。
// suppressionState: サプレッションチェックボックスの状態を取得します。
// helpButtonPressed: ヘルプボタンが押された場合、true を返します。このときダイアログは閉じず、buttonTitle は null、buttonIndex は -1 です。
// isSuccess: ダイアログ表示成功のフラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnAlertDialogResult(
  string? buttonTitle,
  int buttonIndex,
  bool suppressionState,
  bool helpButtonPressed,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowFileDialog - ファイル選択ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.FileDialogResult += OnFileDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Select a file";
// メッセージを設定します。未設定の場合、表示されません。
string message = "Please select a file to open.";
// 許可するファイルの拡張子を設定します。未設定の場合、OS規定の値が使用されます。
string[] allowedContentTypes = { "txt", "png" };
// 初期ディレクトリを設定します。未設定の場合、OS規定の値が使用されます。
string? directoryPath = null;
MacDialogManager.Instance.ShowFileDialog(
  title,
  message,
  allowedContentTypes,
  directoryPath
);
#endif
```

<p align="center">
  <img src="images/mac/dialog/Example_MacDialogManager_ShowFileDialog.png" alt="Example_MacDialogManager_ShowFileDialog" width="1000" />
</p>
- 選択結果はイベントで受け取ります。

```csharp
// filePaths: 選択されたファイルパスの配列を取得します。キャンセルとエラーの場合、null を返します。
// fileCount: 返却されたファイル数を取得します。キャンセルとエラーの場合は -1 です。
// directoryURL: 選択が行われたディレクトリ URL を取得します。キャンセルとエラーの場合、null を返します。
// isCancelled: ユーザがダイアログをキャンセルしたかどうかを取得します。
// isSuccess: ダイアログ表示成功のフラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnFileDialogResult(
  string[]? filePaths,
  int fileCount,
  string? directoryURL,
  bool isCancelled,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowMultiFileDialog - 複数ファイル選択ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.MultiFileDialogResult += OnMultiFileDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Select files";
// メッセージを設定します。未設定の場合、表示されません。
string message = "Please select files to open.";
// 許可するファイルの拡張子を設定します。未設定の場合、OS規定の値が使用されます。
string[] allowedContentTypes = { "txt", "png" };
// 初期ディレクトリを設定します。未設定の場合、OS規定の値が使用されます。
string? directoryPath = null;
MacDialogManager.Instance.ShowMultiFileDialog(
  title,
  message,
  allowedContentTypes,
  directoryPath
);
#endif
```

<p align="center">
  <img src="images/mac/dialog/Example_MacDialogManager_ShowMultiFileDialog.png" alt="Example_MacDialogManager_ShowMultiFileDialog" width="1000" />
</p>
- 選択結果はイベントで受け取ります。

```csharp
// filePaths: 選択されたファイルパスの配列を取得します。キャンセルとエラーの場合、null を返します。
// fileCount: 返却されたファイル数を取得します。キャンセルとエラーの場合は -1 です。
// directoryURL: 選択が行われたディレクトリ URL を取得します。キャンセルとエラーの場合、null を返します。
// isCancelled: ユーザがダイアログをキャンセルしたかどうかを取得します。
// isSuccess: ダイアログ表示成功のフラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnMultiFileDialogResult(
  string[]? filePaths,
  int fileCount,
  string? directoryURL,
  bool isCancelled,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowFolderDialog - フォルダ選択ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.FolderDialogResult += OnFolderDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Select a folder";
// メッセージを設定します。未設定の場合、表示されません。
string message = "Please select a folder to open.";
// 初期ディレクトリを設定します。未設定の場合、OS規定の値が使用されます。
string? directoryPath = null;
MacDialogManager.Instance.ShowFolderDialog(
  title,
  message,
  directoryPath
);
#endif
```

<p align="center">
  <img src="images/mac/dialog/Example_MacDialogManager_ShowFolderDialog.png" alt="Example_MacDialogManager_ShowFolderDialog" width="1000" />
</p>
- 選択結果はイベントで受け取ります。

```csharp
// folderPaths: 選択されたフォルダパスの配列を取得します。キャンセルとエラーの場合、null を返します。
// folderCount: 返却されたフォルダ数を取得します。キャンセルとエラーの場合は -1 です。
// directoryURL: 選択が行われたディレクトリ URL を取得します。キャンセルとエラーの場合、null を返します。
// isCancelled: ユーザがダイアログをキャンセルしたかどうかを取得します。
// isSuccess: ダイアログ表示成功のフラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnFolderDialogResult(
  string[]? folderPaths,
  int folderCount,
  string? directoryURL,
  bool isCancelled,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowMultiFolderDialog - 複数フォルダ選択ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.MultiFolderDialogResult += OnMultiFolderDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Select folders";
// メッセージを設定します。未設定の場合、表示されません。
string message = "Please select folders to open.";
// 初期ディレクトリを設定します。未設定の場合、OS規定の値が使用されます。
string? directoryPath = null;
MacDialogManager.Instance.ShowMultiFolderDialog(
  title,
  message,
  directoryPath
);
#endif
```

<p align="center">
  <img src="images/mac/dialog/Example_MacDialogManager_ShowMultiFolderDialog.png" alt="Example_MacDialogManager_ShowMultiFolderDialog" width="1000" />
</p>
- 選択結果はイベントで受け取ります。

```csharp
// folderPaths: 選択されたフォルダパスの配列を取得します。キャンセルとエラーの場合、null を返します。
// folderCount: 返却されたフォルダ数を取得します。キャンセルとエラーの場合は -1 です。
// directoryURL: 選択が行われたディレクトリ URL を取得します。キャンセルとエラーの場合、null を返します。
// isCancelled: ユーザがダイアログをキャンセルしたかどうかを取得します。
// isSuccess: ダイアログ表示成功のフラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnMultiFolderDialogResult(
  string[]? folderPaths,
  int folderCount,
  string? directoryURL,
  bool isCancelled,
  bool isSuccess,
  string? errorMessage
)
```

#### ShowSaveFileDialog - ファイル保存ダイアログ

- 名前空間をインポートします。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using JonghyunKim.NativeToolkit.Runtime.macOS.Dialog;
#endif
```

- イベントを登録します。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
MacDialogManager.Instance.SaveFileDialogResult += OnSaveFileDialogResult;
#endif
```

- ダイアログを表示します。

```csharp
// 実行ガード: macOS (Player) のみ有効。Editor ではネイティブ呼び出しを行わないようにします。
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
// タイトルを設定します。必須項目です。
string title = "Save File";
// メッセージを設定します。未設定の場合、表示されません。
string message = "Choose a destination";
// デフォルトのファイル名を設定します。未設定の場合、OS規定の値が使用されます。
string defaultFileName = "default.txt";
// 許可するファイルの拡張子を設定します。未設定の場合、OS規定の値が使用されます。
string[] allowedContentTypes = { "txt" };
// 初期ディレクトリを設定します。未設定の場合、OS規定の値が使用されます。
string? directoryPath = null;
MacDialogManager.Instance.ShowSaveFileDialog(
  title,
  message,
  defaultFileName,
  allowedContentTypes,
  directoryPath
);
#endif
```

<p align="center">
  <img src="images/mac/dialog/Example_MacDialogManager_ShowSaveFileDialog.png" alt="Example_MacDialogManager_ShowSaveFileDialog" width="600" />
</p>
- 保存結果はイベントで受け取ります。

```csharp
// filePath: 保存先のファイルパスを取得します。キャンセルや失敗の場合は null を返します。
// fileCount: 返却されたパス数を取得します。成功時は 1、キャンセルとエラーの場合は -1 です。
// directoryURL: 保存が行われたディレクトリ URL を取得します。キャンセルとエラーの場合、null を返します。
// isCancelled: ユーザがダイアログをキャンセルしたかどうかを取得します。
// isSuccess: ダイアログ表示成功のフラグを取得します。成功の場合、true を返します。
// errorMessage: エラーが発生した場合、エラー内容を取得します。成功の場合、null を返します。

private void OnSaveFileDialogResult(
  string? filePath,
  int fileCount,
  string? directoryURL,
  bool isCancelled,
  bool isSuccess,
  string? errorMessage
)
```
