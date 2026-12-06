# Unity Native Toolkit (Unity 6)

[English](index.md) | [Korean](index.ko.md) | [Japanese](index.ja.md)

- Unity6 以降でネイティブ機能を提供するツールキットです。
- パッケージには Android/iOS/Windows/macOS 用のネイティブプラグインとサンプルシーンが含まれ、ダイアログ・通知・共有などのネイティブ機能をシングルトン API で扱えます。
- Android では、ネイティブライブラリと、その Gradle の依存をビルドが自動で追加します。iOS では、ネイティブライブラリのリンクと埋め込みを Unity が自動で行います。macOS では、書き出した Xcode プロジェクトに、ビルドがネイティブライブラリのリンクと埋め込みを自動で行います。

# バージョン

## 1.15.0

# 対応 OS バージョン

- Android 12 以降
- iOS 18 以降
- Windows 11 以降
- macOS 15 以降

## Android の要件

- Unity: 6000.0.61f1、6000.3.1f1、6000.4.1f1 以降。ネイティブライブラリの AndroidX の依存に、Android Gradle Plugin 8.9.1 が要ります。
- Minimum API Level: 31（Android 12）。
- Scripting Backend: IL2CPP。Mono には対応しません（Unity の Android の Mono は ARMv7 しか組めません）。
- Target Architectures: ARM64（x86_64 も動きます）。ARMv7（32 ビット）も含むビルドは、Gradle が走る前にメッセージを出して止まります。
- Gradle: 設定は要りません。ネイティブライブラリの実行時の依存は、ビルドが `unityLibrary/build.gradle` に追加します。
- 初期化: ネイティブライブラリは、アプリの起動時に AndroidX App Startup（`androidx.startup.InitializationProvider`。ネイティブライブラリが merged manifest に足します）で自動で初期化されます。消さないでください。アプリで App Startup を外すと、ライブラリを自分で初期化するまで、すべての呼び出しが失敗します。最初の呼び出しの前に `new AndroidJavaClass("com.jonghyunkim.nativetoolkit.capi.NativeToolkitCApi").GetStatic<AndroidJavaObject>("INSTANCE").Call<AndroidJavaObject>("init", activity)` を呼んでください。

## 1.13.0 での変更（Android）

1.13.0 から、Android のすべての機能が native-toolkit の C ABI 2.0.0 で動きます。Android の型は `JonghyunKim.NativeToolkit.Runtime.<Feature>` から `JonghyunKim.NativeToolkit.Runtime.Android.<Feature>` に移り、`Android` の接頭辞が無かった Android の型は名前が変わりました。1.x のネイティブライブラリと「Configure Gradle Project」は無くなりました。Unity はスクリプトを自動では直しません。機能ごとの直し方: [ダイアログ](dialog.ja.md#1130-での変更)、[通知](notification.ja.md#1130-での変更)、[共有](share.ja.md#1130-での変更)、[クリップボード](clipboard.ja.md#1130-での変更)。

## iOS の要件

- 最小の iOS: 18.0。Player Settings > Other Settings > Target minimum iOS Version（または有効な Build Profile の同じ項目）を 18.0 以上にしてください。それより低いと、ビルドは最初にメッセージを出して止まります。
- Xcode プロジェクト: 設定は要りません。Unity が `ios-native-toolkit-2.0.0.xcframework` と `ios-native-toolkit-capi-2.0.0.xcframework` をリンクし、アプリに埋め込みます。書き出しの後、ビルドは 2 つがリンクされ埋め込まれているかを確かめ、足りないとき、またはプロジェクトが 1.x の XCFramework を参照したままのときは、メッセージを出して止まります。1.13.0 以前で書き出した Xcode プロジェクトに「Append」でビルドすると、こうなります。「Replace」でビルドしてください。
- 通知: ビルドは UnityFramework にネイティブのファイル（`NtkNotificationInstaller.mm`）を追加し、アプリの起動時に通知を受け取る準備をします。外し方と、ほかの通知パッケージとの併用: [通知](notification.ja.md)。

## 1.14.0 での変更（iOS）

1.14.0 から、iOS のすべての機能が native-toolkit の C ABI 2.0.0 で動きます。iOS の型は `JonghyunKim.NativeToolkit.Runtime.<Feature>` から `JonghyunKim.NativeToolkit.Runtime.iOS.<Feature>` に移り、接頭辞の無かった通知の 5 つのペイロードの型は、iOS では `Ios` の付いた型に替わりました。`IosShareJsonBuilder` と `IosClipboardJsonBuilder`、`IosDialogManager` の中の使われていない 6 つのデリゲートの型、1.x のネイティブライブラリ、iOS の「Configure Xcode Project」は無くなりました。Unity はスクリプトを自動では直しません。機能ごとの直し方: [ダイアログ](dialog.ja.md#1140-での変更)、[通知](notification.ja.md#1140-での変更)、[共有](share.ja.md#1140-での変更)、[クリップボード](clipboard.ja.md#1140-での変更)

## macOS の要件

- 最小の macOS: 15.0。Player Settings > Other Settings > Minimum macOS Version（または有効な Build Profile の同じ項目）を 15.0 以上にしてください。それより低いと、ビルドは最初にメッセージを出して止まります。
- Create Xcode Project: 必須です。Build Profiles > macOS の Create Xcode Project を有効にして書き出し、書き出した Xcode プロジェクトから Xcode でアプリを組んでください。macOS の Editor では、無効のままだと、ビルドは最初にメッセージを出して止まります。macOS の機能を使わないアプリでも同じです。Test Runner で macOS の Player に向けてテストを走らせるときのビルドも、無効なら同じく止まります（コードから読んだもので、Test Runner では確かめていません）。Windows の Editor では止まりません（次の項目を見てください）。
- macOS の Editor でビルドしてください。Create Xcode Project の確かめと書き出しの後の処理は、macOS の Editor でだけ動きます。Windows の Editor で macOS をビルドすると、ビルドは止まらずにアプリができますが、そのアプリにはネイティブライブラリが入っておらず、macOS の機能はすべて「使えない」の失敗になります（Windows の Editor でのビルドは確かめていません）。
- Xcode プロジェクト: 設定は要りません。書き出しのたびに、ビルドの後の処理が `mac-native-toolkit-2.0.0.xcframework` と `mac-native-toolkit-capi-2.0.0.xcframework` をリンクしてアプリに埋め込み、`Main.cpp` に通知の準備を足します（IL2CPP では、`GameAssembly` のリンクにライブラリを渡す指定も足します）。1.14.0 以前で書き出した、1.x のライブラリを参照したままのプロジェクトに「Append」でビルドすると止まるので、「Replace」でビルドしてください。
- 通知: `Main.cpp` に足す処理は、アプリの起動時に通知の delegate を入れます（画面には何も出ません）。外し方と、ほかの通知パッケージとの併用: [通知](notification.ja.md)。
- 署名と Hardened Runtime: Hardened Runtime を有効にするなら、アプリと 2 つのライブラリを同じ Team の証明書で署名してください。そのとき `com.apple.security.cs.disable-library-validation` は要りません。ad-hoc の署名のまま Hardened Runtime を有効にすると、`disable-library-validation` が無ければライブラリを読み込めず、アプリは起動の直後に終わります。Mono のビルドは `com.apple.security.cs.allow-jit` が要ります（IL2CPP は要りません）。
- App Sandbox: ファイルの選択・保存のダイアログ（[ダイアログ](dialog.ja.md)）を使うなら、`com.apple.security.files.user-selected.read-write`（Xcode の Signing & Capabilities > App Sandbox > User Selected File）を付けてください。
- アーキテクチャ: 2 つのライブラリは Apple silicon と Intel の両方を含みます。アプリのアーキテクチャは Build Profile の Architecture に従います（パッケージは変えません）。Intel の Mac で動かすには、Architecture を Intel 64-bit か Intel 64-bit + Apple silicon にしてください。サンプルの macOS Profile は Apple silicon だけです。Intel 64-bit のアプリは、macOS 15・26 の VM の Rosetta の下で、すべての機能を確かめました。
- Unity: 6000.0 以降。6000.4.2f1 ですべての機能を、6000.0.44f1 でインストール・ビルド・起動を確かめました。

## 1.15.0 での変更（macOS）

1.15.0 から、macOS のすべての機能が native-toolkit の C ABI 2.0.0 で動きます。macOS の型は `JonghyunKim.NativeToolkit.Runtime.<Feature>` から `JonghyunKim.NativeToolkit.Runtime.macOS.<Feature>` に移りました。接頭辞の無かった macOS の型（`DialogButton`、`DialogOptions`、`IconConfiguration` と、通知の 4 つのペイロードの型）は、あわせて `Mac` の付いた名前になりました。古い名前空間（`Runtime.Dialog`、`Runtime.Notification`、`Runtime.Share`、`Runtime.Clipboard`）は無くなったので、Mac の型を使わないコードに残った古い `using` の行も消してください。`DialogButtonsWrapper`、`LocationTriggerPayload`、`MacShareJsonBuilder`、`MacClipboardJsonBuilder`、1.x のネイティブライブラリ（`UnityMacPlugin.framework`）、macOS の「Configure Xcode Project」は無くなりました。macOS のビルドには Create Xcode Project と macOS 15.0 以降が要ります（[macOS の要件](#macos-の要件)）。Unity はスクリプトを自動では直しません。機能ごとの直し方: [ダイアログ](dialog.ja.md#1150-での変更)、[通知](notification.ja.md#1150-での変更)、[共有](share.ja.md#1150-での変更)、[クリップボード](clipboard.ja.md#1150-での変更)。

# 機能一覧

## Android

- ダイアログ機能
  - 基本ダイアログ
  - 確認ダイアログ
  - シングル選択ダイアログ
  - マルチ選択ダイアログ
  - 入力ダイアログ
  - ログインダイアログ

- 通知機能
  - 即座通知
  - スケジュール通知
  - 進捗表示フォアグラウンドサービス
  - 通知アクション
  - フルスクリーン表示
  - カスタムビュー

- 共有機能
  - テキスト / URL 共有
  - 画像 / 複数画像共有
  - ファイル / 複数ファイル共有
  - カスタム Chooser アクション（API 34+）
  - リッチプレビュー
  - ダイレクト共有ターゲット登録
  - コールバック付き共有
  - 保留コールバックのキャンセル

- クリップボード機能
  - プレーンテキスト / HTMLテキスト / URI / 複数テキストのコピー
  - 機微コンテンツのプレビュー抑制（Android 13+）
  - クリップボードの読み取り / クリップの有無判定 / 本文に触れないメタデータ取得
  - クリップボード変化の監視
  - ゲームでの利用例: 招待コード、コードの貼り付け、スクリーンショットのコピー

## iOS

- ダイアログ機能
  - 基本ダイアログ
  - 確認ダイアログ
  - ディストラクティブなダイアログ
  - アクションシート
  - 入力ダイアログ
  - ログインダイアログ
- 通知機能
  - 通知権限リクエスト / 権限状態確認 / 通知設定画面遷移
  - 即座通知（添付ファイル付き通知を含む）
  - スケジュール通知（時間間隔 / カレンダー / 位置情報）
  - 通知更新 / キャンセル / 配信済み削除 / 状態取得
  - バッジ数設定
  - カテゴリ登録 / アクション / テキスト入力アクション
- 共有機能
  - テキスト / URL / プレビュー付きURL共有
  - 画像 / 複数画像共有
  - ファイル / 複数ファイル共有
  - テキストとURLの同時共有
  - 件名付き共有
  - 共有シートから特定アクティビティを除外
- クリップボード機能
  - プレーンテキスト / HTMLテキスト / URL / 画像ファイル / 画像データ / 色 / カスタムデータのコピー
  - 複数テキスト・複数表現アイテムのコピー
  - コピーオプション: ローカル限定・有効期限
  - 内容を置き換えないアイテムの追記
  - アイテムの読み取り、型指定での生データ読み取り、内容を読まないスナップショット
  - テキスト / URL / 画像 / ファイルとしてのアイテムロードと、実行中ロードのキャンセル
  - ペーストボードテキストのデータパターン検出と値の検出
  - 名前付き / ユニークペーストボードの作成・利用・削除
  - クリップボード変更の監視と、フォアグラウンド復帰時の変更確認

## Windows

- ダイアログ機能
  - 基本ダイアログ
  - ファイル選択ダイアログ
  - 複数ファイル選択ダイアログ
  - フォルダ選択ダイアログ
  - 複数フォルダ選択ダイアログ
  - ファイル保存ダイアログ

- 通知機能
  - 即時通知
  - スケジュール通知
  - スケジュール通知のキャンセル
  - 進捗バー通知の表示と更新
  - タグ指定または全件での通知削除
  - 通知許可設定のクエリ
  - システム通知設定を開く
  - 通知アクティベーションイベントの受信（コールドスタート起動を含む）

- クリップボード機能
  - プレーンテキスト / HTML / ファイル / 画像 / カスタムフォーマットのコピー
  - 複数フォーマットの一括コピー
  - クリップボード履歴・クラウドクリップボードからの除外（個別・両方）
  - プレーンテキスト / HTML / ファイル / 画像 / カスタムフォーマットの貼り付け
  - 利用可能なフォーマット・優先フォーマット・特定フォーマットの有無の確認
  - 遅延レンダリング（フォーマットごとのプロバイダーを渡し、要求時にバイト列を生成）
  - クリップボード履歴の読み出し・復元・削除・未固定の消去・リクエスト取り消し
  - クリップボードと履歴の変更イベント

## Mac

- ダイアログ機能
  - 基本ダイアログ
  - ファイル選択ダイアログ
  - 複数ファイル選択ダイアログ
  - フォルダ選択ダイアログ
  - 複数フォルダ選択ダイアログ
  - ファイル保存ダイアログ

- 通知機能
  - 通知権限リクエスト / 権限状態確認 / システム通知設定を開く
  - 即座通知
  - スケジュール通知（時間間隔 / カレンダー）
  - 通知更新 / キャンセル / 配信済み通知の削除
  - スケジュール済み・配信済み通知の一覧取得
  - バッジ数設定
  - カテゴリ登録 / アクション / テキスト入力アクション

- 共有機能
  - テキスト / URL 共有
  - 画像 / 複数画像共有
  - ファイル / 複数ファイル共有
  - テキストと URL の同時共有
  - サービスを除外した共有
  - 名前付きサービス経由の共有（Mail 等）

- クリップボード機能
  - プレーンテキスト / HTML / URL / カスタムデータのコピー
  - 複数アイテム・複数表現のコピー
  - 所有権を用いた追記
  - クリップボードの読み出し、型を指定した読み出し、ペイロードを読まないスナップショット
  - パターン・値・メタデータの検出（macOS 15.4 以降）
  - 名前付き / ユニークなペーストボード
  - クリップボード変更の監視と、前面復帰時の変更確認
  - Universal Clipboard に流さないローカル限定コピー

# はじめに

## インストール

- Unity6 を起動します。
- Window → Package Manager を選択します。
- Unity Package Manager → install from Git URL... を選択します。
- Native Toolkit パッケージの Git URL を入力します。
  - Git URL: https://github.com/kimjh4941/unity-native-plugin.git?path=/Packages/com.jonghyunkim.nativetoolkit#1.15.0
- install をクリックします。
- 必要条件:
  - Unity 6 以降（Android は 6000.0.61f1、6000.3.1f1、6000.4.1f1 以降）
  - 依存パッケージ: Localization, Addressables, Input System

## サンプル

- Unity6 を起動します。
- Window → Package Manager を選択します。
- Unity Package Manager → Native Toolkit → Samples → Import を選択します。
- Tools → Native Toolkit → Sample を選択します。
  <p align="center">
      <img src="images/editor/NativeToolkitSample.png" alt="NativeToolkitSample" width="720" />
  </p>

- Android サンプル
  - 「Game ビュー」にサンプル画面が表示されます。
  - 「Build Profiles」から「Android Profile」→ Export を実行します。
  - Android Studio からサンプルアプリをインストールしてください。
    - <a href="https://developer.android.com/studio?hl=ja" target="_blank" rel="noopener noreferrer">参考サイト</a>

- iOS サンプル
  - 「Game ビュー」にサンプル画面が表示されます。
  - 「Build Profiles」から「iOS Profile」→ Build を実行します。Build した Xcode プロジェクトには、NativeToolkit ライブラリがリンクされ、埋め込まれています。
  - Xcode からサンプルアプリをインストールしてください。
    - <a href="https://developer.apple.com/jp/xcode" target="_blank" rel="noopener noreferrer">参考サイト</a>

- Windows サンプル
  - 「Game ビュー」にサンプル画面が表示されます。
  - 「Build Profiles」から「Windows Profile」→ Build を実行します。
  - Build 出力先にある「Unity NativeToolkit.exe」を実行してください。

- Mac サンプル
  - 「Game ビュー」にサンプル画面が表示されます。
  - 「Build Profiles」から「macOS Profile」→ Build を実行します（Create Xcode Project が有効になっています）。Build した Xcode プロジェクトには、NativeToolkit ライブラリがリンクされ、埋め込まれています。
  - Xcode でサンプルアプリを組んで実行してください。
    - <a href="https://developer.apple.com/jp/xcode" target="_blank" rel="noopener noreferrer">参考サイト</a>

# API 使用方法

- [ダイアログ機能](dialog.ja.md)
- [通知機能](notification.ja.md)
- [共有機能](share.ja.md)
- [クリップボード機能](clipboard.ja.md)
