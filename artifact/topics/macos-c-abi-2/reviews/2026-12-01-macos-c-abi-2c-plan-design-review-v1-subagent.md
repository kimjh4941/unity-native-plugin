# macOS C ABI 2c の計画書 v1 のレビュー（サブエージェント、1 回目・全体）

- 記録日: 2026-12-01
- 対象: `artifact/topics/macos-c-abi-2/designs/2026-12-01-macos-c-abi-2c-plan-design-v1.md`（以下「計画」）
- 照らした一次資料（読むだけ）:
  - native-toolkit（`feature/NTKIT-19`、HEAD `774fd45e`）: 第 2 部 `designs/2026-11-29-macos-c-abi-c-abi-design-part2.md`（5.3・6.1〜6.4・8.2・8.3・11・16 章、MP2-24）、第 1 部 `designs/2026-11-30-macos-c-abi-c-abi-design-part1.md`（1.2〜1.4・4.4・5.7・5.12・5.16・10 章）、`results/2026-11-30-macos-c-abi-stage2-working-notes.md`（13・15 章）、`plans/2026-11-22-macos-c-abi-decisions.md`、`dist/1.15.0/mac`（`ls`・`nm`・`otool`・`plutil`・`codesign -dv` で実物を見た）、`agent-rules/device-testing.md` の macOS の節
  - このリポジトリ: 今の macOS の Runtime・Editor のコード、iOS の Runtime・Editor・テスト、`artifact/topics/macos-c-abi-handoff/`（README と 1a-9 の結果、`probe-1a9/`）、iOS の計画 v4 と 3-S・I-17 の結果、`agent-rules/coding-rules/{common,testing}.md`、`artifact/topics/os-prefix-violations/README.md`、Build Profile の asset
  - Unity 6000.4.2f1 の実物（`PlaybackEngines/MacStandaloneSupport` の `Main.cpp` の雛形と `Variations`）
- 分類の決まり: A1 = 計画どおりに進めると振る舞い・API・契約が変わり、しかもコンパイルとテストを黙って通る（具体の壊れ方・一次資料の根拠・計画の確かめで捕まらない、の 3 つがそろうものだけ）。A2 = 契約や振る舞いが変わるが、コンパイルかテストで表に出る。B = テストの設計・DoD・確かめの抜け（中心の契約かを書く）。C = 参照・数・ID・言葉の食い違いだけ

## 要約

| 分類 | 件数 | ID |
|---|---|---|
| A1 | 0 | - |
| A2 | 1 | R-1 |
| B | 12 | R-2〜R-13（中心の契約: R-2、R-3） |
| C | 7 | R-14〜R-20 |

事実（F-1〜F-18）の多くは一次資料と合っていた。確かめたもの: 104 の `_ntk_*`（`nm` で arm64 が 104）、iOS と共通の 80 と macOS だけの 24（ヘッダーの名前を比べた）、trigger とパターンのビットの値、`scope_kind` などの符号、2 つの bundle id、minos と `LSMinimumSystemVersion` 15.0、capi の rpath 3 つと `@rpath/MacLibrary` への依存、リンカーの ad-hoc の署名だけ、6000.4.2f1 に macOS の IL2CPP の Variations が無いこと（6000.0.44f1 にはある）、`ProjectSettings.asset:583` の 12.0、44 関数の内訳（15・21・6・2）、公開の JSON の型と delegate 6 つ、Reader 39・Parser 29 件、9 型の場所。

## 指摘

### R-1（A2・実現性）`Main.cpp` の「`PlayerMain(` が 1 回でない」と止める条件は、Unity の雛形で必ず成り立つ

- 場所: MU-2 の 2 つ目の項（44 行）
- 問題: 雛形の `Main.cpp` には `PlayerMain(` が 2 回ある（宣言と呼び出し）。書いてあるとおりに作ると、macOS の書き出しはいつも「形が想定と違う」で止まる。段 1 の試作で最初の書き出しが止まるので表に出るが、この条件のまま 3-S に入ると全部の macOS のビルドが止まる
- 根拠: `/Applications/Unity/Hub/Editor/6000.4.2f1/Unity.app/Contents/PlaybackEngines/MacStandaloneSupport/Source/Player/MacPlayer/MacPlayerEntryPoint/Main.cpp:3`（`int PlayerMain(int argc, const char *argv[]);`）と `:18`（`return PlayerMain(argc, argv);`）。6000.0.44f1 の雛形も同じ行。`UNITY_ASAN` の `extern "C"` の塊（5〜10 行）もある
- 直し方: 照らす対象を「呼び出しの文」（例: `return PlayerMain(argc, argv);` か、`main` の本体の中の `PlayerMain(` の呼び出し）がちょうど 1 回、に直す。差し込みは純粋な関数にして、6000.4.2f1 と 6000.0.44f1 の雛形の全文を入力にした EditMode のテスト（入れる、入れ替える、印が壊れている、入れない設定で消す）を置く。`extern "C"` の宣言は `int32_t` を使うなら `<stdint.h>` の include も要る（`Main.cpp` は何も include していない）

### R-2（B・中心の契約・事実の正しさ／契約）形 2 のコールドスタートは Unity で確かめていない。F-5 の書き方が強すぎる

- 場所: F-5（17 行）、MU-2 の 1 つ目の項（43 行）、段 1・3-S（130・133 行）
- 問題: F-5 は「どちらも 1a-9 の M-5・M-7 で動いた」とするが、M-7（通知のクリックでのコールドスタート、`launch=1`、`get_launch_response`）は形 1 の x7 だけで流した。形 2 は M-5 で「install が入り、アプリが動いた」までしか見ていない。計画は形 2 を推すのに、段 1 は「install が `NONE`」、3-S は「install を起動で確かめ」だけで、起動のきっかけの分類（第 1 部 1.4 の保証の中身）を形 2 で確かめる段が無い。また第 1 部 10 章の申し送りは形 1 を名指ししている。設計の上では形 2 も保証の内（第 1 部 1.4 の Unity の行）なので A1 ではないが、通知の起動のきっかけはこの移行の中心の契約の 1 つ
- 根拠: 1a-9 の結果 `results/2026-11-23-macos-c-abi-1a9-results.md:32`（x7 は `1`）、`:144-160`（M-7 は形 1）、`:132-140`（M-5 の形 2 は install まで）。第 1 部 1.4 の Unity の行、10 章の「install の形」の行
- 直し方: F-5 を「M-5 で 3 つの形とも入り、M-7 のコールドスタートは形 1 で確かめた」に直す。形 2 を採るなら、段 1 か 3-S か Notification の段のどれかで、形 2 の書き出しで通知のクリックによるコールドスタート（`launch=1` が 1 回、`get_launch_response` の id）を確かめる行を DoD に入れる（F-16 の同じ bundle id の注意つき）。形 1 との違いを native-toolkit に知らせる

### R-3（B・中心の契約・段の順と検証）MU-12 の照合が iOS の実装より弱い（ヘッダーの出どころ、署名の照合、構造体の基準）

- 場所: MU-12（114〜115 行）
- 問題: 3 点
  1. 計画は `dist/<dist_version>/mac/include` を読み、dist が無ければ飛ばす。iOS の実装（I-15 の計画の後に変えた）は、パッケージが実際にリンクする capi の framework の中のヘッダーを読み、どこでも（`Library/PackageCache` でも）流れる。macOS で同じ形にするなら、`PackageCache` では最上位の `Headers` の symlink が落ちる（handoff の分かったこと 1、M-12 の段 B で 0 本）ので `Versions/A/Headers/NativeToolkitC` を読む必要がある
  2. iOS は名前に加えて C# の署名（値渡しの構造体とポインター、`out` の有無、幅）をヘッダーから書いた表と照らしている。Dialog の移行の実装レビュー R-8・R2-1 で「名前は合っているが端末で落ちる」宣言が見つかって足したもの。計画は名前・数・構造体の配置だけで、この教訓を写していない
  3. 構造体の配置の基準を「ヘッダーの配置（`#pragma pack(8)`）」から手で読むとしている。native-toolkit には macOS の `mac/MacLibraryCApiTests/StructLayoutTests.m` があり、iOS はその値を基準にした
- 根拠: `Tests/Runtime/IosCApiDeclarationTests.cs:174-179`（`HeadersDirectory` はパッケージの framework）、`:203-206`（`Signatures`、R-8・R2-1）。native-toolkit `mac/MacLibraryCApiTests/StructLayoutTests.m`。handoff README の分かったこと 1
- 直し方: MU-12 を iOS の実装の形に合わせる: ヘッダーは `Plugins/macOS` の capi の `Versions/A/Headers/NativeToolkitC`（`VERSION.txt` で解く）、名前の完全一致と数、署名の表、構造体は `StructLayoutTests.m` の値。iOS の照合が名前空間 `Runtime.iOS` で絞っているのと同じく `Runtime.macOS` で絞る（同じアセンブリに iOS の `ntk_` の宣言がある）

### R-4（B・実現性）MU-11 の「自動で閉じる」は Share と通知では使えず、Dialog でも C# に口が要る

- 場所: MU-11 の 3 つ目の項（107 行）
- 問題: 1a-9 で Share のピッカーが自動で閉じたのは雛形（`NtkProbeMac`）が持つ確かめ用の処理で、2.0.0 の C ABI には Share を閉じる・取り消す関数が無い。通知の許可の求めとバナーも C から閉じられない。`ntk_dialog_cancel` は `request_id` が要るが、今の `MacDialogManager` の公開の API は ID を返さないので、テスト用の口（internal と `InternalsVisibleTo`、または確かめのビルドだけの定義）を決める必要がある。この結果、Share・通知の Player の手順はほぼすべて利用者の手になり、許可の回数と所要時間が計画の見込みより大きくなる
- 根拠: `dist/1.15.0/mac/include/NativeToolkitC/Share.h:123`（「A share cannot be cancelled.」）、第 2 部 5.3（取り消しは Dialog と Clipboard の検出だけ）、1a-9 の結果 M-9・M-10 の `share auto-close`（雛形の処理）
- 直し方: 段 2 の設計で、機能ごとに「自動で終わる手順」と「人の手が要る手順」を表にし、Dialog の取り消しの口の形を決める。Share は VM（区分 2・3 を許可なしに流せる）か人の手のどちらにするかを明記する。XCUITest を退けた理由（107〜109 行）は、この表の後で見直す

### R-5（B・段の順と検証）私物の Mac の決まり（D-21 の 2026-11-28 の見直し）と合っていない

- 場所: F-15（27 行）、MU-11（104〜108 行）、段の表の「起動（許可）」の列
- 問題: 計画は Player のテストを既定でこの Mac で起動し、VM は「段 2 で決める」としている。device-testing.md の macOS の節は、区分 2・3 を資格のある VM で流し、区分 2 をこの Mac で流すのは「VM で流せない理由を示して毎回の許可を得たとき」だけ、UI テストと C を呼ぶ UI テストはこの Mac では流さない、と決めている（11-28 の見直し。1a-9 は 11-23 でその前）。また、一般の貼り付け板を読む・書く・消すテスト、通知の許可の変更、LaunchServices に残った同じ bundle id のコピーを外すことは、それぞれ 1 回ごとの許可。テストは名前付きか unique の貼り付け板を既定にする（iOS の計画 I-13 も同じ手当てを書いた）。計画はこれらに触れていない
- 根拠: native-toolkit `agent-rules/device-testing.md` の「利用者の私物の Mac で流すテスト（macOS）」の冒頭、「テストの区分」の表と注、「1 回ごとに聞く操作（この Mac）」。native-toolkit 自身も smoke の `run` を VM だけで流している（作業の記録 13.7）
- 直し方: MU-11 に、手順ごとの区分（1〜3）と流す場所（15 の VM・26 の VM・この Mac）の表を置く。既定は VM（`.app` は `ssh` と `tar`、`scp -r` は使わない）、この Mac は理由を書いて毎回の許可。Clipboard は名前付きの貼り付け板を既定にする。4 項目の 2 に、通知の許可の項目が増えること、LaunchServices の掃除が別の許可であることを入れる

### R-6（B・抜け）「Create Xcode Project」でないビルドを止める・15.0 で止める、の影響が macOS の機能を使わない利用者に及ぶ

- 場所: MU-1 の最後の項（39 行）、MU-5（62 行）、6 章の 3
- 問題: `NativeToolkit.Editor` のチェックはパッケージを入れた全プロジェクトの macOS のビルドで走る。iOS・Android だけに使っている利用者や、Windows の Editor から macOS のビルドを作る利用者（Xcode のプロジェクトを作れない）も止まる。計画は Test Runner の扱いだけを判断の材料にしている。チェックのコンパイルの条件（`UNITY_EDITOR_OSX` か、いつもか）、止めずに済ませる設定（定義）の有無、IL2CPP で `.app` を直に作ると `GameAssembly` のリンクが未定義の `_ntk_*` で落ちる（1a-9 の M-2）ので止める理由が強まること、が書かれていない。iOS は `IosMinimumVersionCheck` で同じ形を採ったので前例はあるが、macOS の「`.app` を止める」は新しい
- 根拠: `Editor/iOS/IosMinimumVersionCheck.cs:24-38`（全 iOS ビルドで走る形）、1a-9 の結果 `:51`（未定義の `_ntk_version` で落ちる）、`Editor/macOS/MacXcodeProjectFrameworks.cs:3`（今の macOS の処理は `UNITY_EDITOR_OSX`）
- 直し方: 段 1 の確かめに「macOS の機能を使わないプロジェクトの `.app` のビルド」「Windows の Editor（できなければ文書での扱い）」を足す。止めるなら、文言と移行ガイドに書くことと、止めない定義を置くかを MU-1 で決める

### R-7（B・段の順と検証）段 2 の Player の手順と層 0 の照らしが、3-S の前後でつながっていない

- 場所: 段の表の 2・3-S（131・133 行）、MU-11 の 1 つ目の項（105 行）
- 問題:
  1. 段 2 で 1.x のまま「各機能を呼べる」手順を作るが、3-S で 4 機能が「使えない」に落ちた後の期待の替え方（iOS の I-11 の最後の項と 3-S の `UnavailableUntilMoved`、iOS の review v2 の N-10）が書かれていない。このままだと 3-S のコミットで段 2 の手順が落ちる
  2. 段 2 の層 0 に「MU-1 の口が入れたことの照らし」があるが、MU-1 の口は 3-S で初めてコミットされる（段 1 はコミットしない写し）。段 2 の時点で照らせるのは `PostBuildProcessor` の結果で、それは `NATIVETOOLKIT_ENABLE_BUILD_STEPS` のある `macOS Profile` だけで動く（`Test macOS Profile` は定義なし）
- 根拠: iOS の計画 v4 の I-11 と段 3-S の行、`results/2026-11-15-ios-c-abi-3s-switch-result-v1.md` の V-3、`Editor/Build/NativeToolkit.BuildProcessors.Editor.asmdef`（`defineConstraints`）、Build Profile の asset
- 直し方: 段 2 の層 0 は「1.x では `PostBuildProcessor`（`macOS Profile`）、3-S から MU-1 の口（両方の Profile）」と書き分ける。3-S の行に「段 2 の手順を機能ごとの印で『使えない』を期待する形に替え、機能を移すたびに戻す」を足す

### R-8（B・抜け）入れない設定（`NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL`）の確かめと、使える形かどうか

- 場所: MU-2 の 3 つ目の項（45 行）、段 1（130 行）
- 問題: iOS の I-2 は「段 1 で Build Profile の上書きの有り無しの両方で定義が効くことを確かめる」と書き、I-17 の G-4 で「Player Settings を変えた同じ Unity の起動の中では Editor のアセンブリが組み直されない」ことが分かった。計画の段 1 の項目にこの確かめが無い。また、外した利用者は `willFinishLaunching` までに自分で呼ぶ契約だが、Unity の macOS で差し込める場所は `Main.cpp` だけで、書き出しのたびに消える（F-6）。利用者は自分の post-process を持つ必要があり、マニュアルにそう書かないと使えない設定になる
- 根拠: iOS の計画 v4 の I-2、`results/2026-11-22-ios-c-abi-i17-git-url-result-v1.md:26, 34`、1a-9 の M-6
- 直し方: 段 1 の項目に定義の効き方（Profile の上書きの有り無し、Unity の起動を分ける）を足す。MU-2 に「外した利用者は自分の `IPostprocessBuildWithReport` などで `Main.cpp` に入れる」ことと、`callbackOrder` の関係を書く

### R-9（B・実現性）IL2CPP のスクリプトの書き換えの方法と、パスの書き方

- 場所: MU-3（50〜52 行）
- 問題: 1a-9 は Ruby の `xcodeproj`（`ph.shell_script.gsub`）で書き換え、パスは `$PROJECT_DIR/unity-native-plugin/Frameworks/.../NtkProbeMacCApi` と書いた。Unity の `PBXProject` には既存のシェルスクリプトの段の中身を変える公開の口が無いので、`project.pbxproj` の文字列（エスケープされた `\"$IL2CPP\" --compile-cpp`）を直に書き換えることになる。計画は「<capi の本体のパス>」としか書いておらず、絶対パスを焼くと、書き出しを別の場所や別の Mac で組む利用者で壊れる。書き出し先のパスに空白があるとき、il2cpp が `--linker-flags` の値を分けて clang に渡すかは確かめていない
- 根拠: `artifact/topics/macos-c-abi-handoff/probe-1a9/tools/m2_gameassembly_flags.rb:6-8`、1a-9 の結果 `:52`
- 直し方: MU-3 に「`$PROJECT_DIR` からの相対、pbxproj の文字列の書き換え（印で冪等）、symlink の作り直しの後の写しを指す」を書き、段 1 で空白を含む書き出し先でも試す

### R-10（B・抜け）native-toolkit の申し送りのうち、どの段で確かめるかが書かれていないもの

- 場所: 3 章の段の表、MU-6
- 問題: 次が計画のどの段にも割り当てられていない
  - 第 1 部 4.4 の G-2「前の delegate への転送そのもの」（扱いの列が「1b のテストと 2c の Unity」）。Unity の macOS のプレイヤーは通知の delegate を持たない（第 1 部 5.12）ので、確かめないなら「当てはまらない」と書く必要がある
  - 第 1 部 10 章の「本物の 2.0.0 での通し（コールドスタート、Dialog の間の完了、全画面の上の Dialog と Share、`NOT_FOREGROUND`）」
  - 第 1 部 5.7 の「Dialog の取り消しの完了は main キューでなく run loop の block で届き、ほかの完了との前後は約束しない」。MU-6 の「列に入った順で次の `Update` に出す」と合わせて、C# の Dialog の設計で前後に頼らないことを決める材料
- 根拠: 第 1 部 4.4 の表（G-2・G-7）、10 章の表、5.7 の最後の段落
- 直し方: 3 章の後に「申し送りの項目 → 段 → 確かめ方」の表を足す（G-7 は MU-3 にあるので、そこからも引く）

### R-11（B・抜け）接頭辞の無い 9 型のうち 3 型は `MacDialogManager.cs` の中にあり、3-0 で一緒に動く

- 場所: MU-9（91〜92 行）
- 問題: MU-9 は「接頭辞の無い 9 型は 3-0 では動かさない」とするが、`DialogButtonsWrapper`・`DialogButton`・`DialogOptions` は `MacDialogManager.cs` の中にあり、ファイルを `Runtime/macOS/Dialog/` に移して名前空間を変えると一緒に動く。iOS の I-10 は「5 型は別のファイルに分けて今の場所に残す」と書いた。分けないなら 3-0 で `[MovedFrom(true, ...)]` が要り、段 4 の改名で `[MovedFrom]` を 1.x の名前空間のものに付け替える必要がある（1 つの型に 1 つ）
- 根拠: `Runtime/Dialog/MacDialogManager.cs:4, 18, 27, 52`、iOS の計画 v4 の I-10（155・157 行）
- 直し方: 3-0 で 3 型を別のファイル（今の場所と名前空間）に分けることを MU-9 に書く

### R-12（B・抜け）MU-7 の「既に分かっている差」が足りず、1.x の記録を取らない案と合わせると比べる手段が細い

- 場所: MU-7（78〜79 行）、MU-11 の最後の項（110 行）
- 問題: 対応表 8.3 と第 1 部にある差のうち、ヘルプのボタンが完了でなくイベントになる（MP2-5。1.x の `DialogCallback` は `helpButtonPressed` を完了で返す）、前面でないときの Dialog と Share の `NOT_FOREGROUND`（MP1-11）、Share の同時の 2 つ目の `SHOW_FAILED`、Clipboard の監視が複数の受け手と登録ごとの間隔になる、が挙がっていない。1.x の記録を取らない推奨のもとでは、「ふつうの使い方を保つ」を確かめる基準がコードの読みと既存のマニュアルだけになる
- 根拠: 第 2 部 8.3 の表、第 1 部 1.2 の前面の行、`Runtime/Dialog/MacDialogManager.cs:293-297`
- 直し方: 一覧に上の差を足し、「機能の設計書で扱う」の前に挙げておく。1.x の記録を取らない場合は、機能の設計書で 1.x と同じとする行に `3a337d8` のコードの位置を付ける決まり（iOS の I-6）を MU-7 に書く

### R-13（B・抜け）sandbox のファイルの権利と、使う Xcode の版

- 場所: MU-13（119 行）、段 1・4
- 問題: sandbox のアプリで開く・保存のパネルを使うには `com.apple.security.files.user-selected.read-only` か `read-write` が要り、返したパスはプロセスの間だけ使える（第 1 部 5.16）。マニュアルに書く項目に入っていない。また、書き出しを組む Xcode の版（この Mac の既定は 26.3、配布物は 26.6 で組んだ）を段 1 で記録する項目が無い（iOS の段 1 は「使った Xcode の版（26.3 と 26.6）」を挙げた）
- 根拠: 第 1 部 5.16、1.2 の Xcode の行、作業の記録 13.4（26.3・26.6 の両方で smoke を組んだ）
- 直し方: MU-13 と段 4 のマニュアルの項目に足す。段 1 に Xcode の版を記録する行を足す

### R-14（C）MU-7 が引く「対応表 8.3 の『Unity の包みが保つこと』の列」は macOS の第 2 部に無い

- 場所: MU-7（78 行）
- 根拠: 第 2 部 8.3 の表の列は「ブリッジの関数 / C ABI / 振る舞いの差」。その列名は iOS の第 2 部のもの（iOS の計画 v4 の I-5）
- 直し方: 「8.3 の『振る舞いの差』の列」に直す

### R-15（C）F-10 に Build Profile の値が無い

- 場所: F-10（22 行）
- 根拠: `Assets/Settings/Build Profiles/macOS Profile.asset:614` と `Test macOS Profile.asset:594` はどちらも `macOSTargetOSVersion: 15.0`。1a-9 の M-2 の「6000.4.2f1 の写しは 15.0 で出ない」もこれ。iOS の F-19 は「18.0 は Build Profile の側だけ」と書き分けた
- 直し方: 「Player Settings は 12.0、2 つの macOS の Profile は 15.0」と書く

### R-16（C）F-12 の「Editor では組まれない」が不正確

- 場所: F-12（24 行）
- 根拠: `#if UNITY_STANDALONE_OSX` は、Editor の有効なビルドターゲットが macOS なら Editor でも組まれる（`testing.md` の B 群「該当 build target でのみコンパイルされる」）。組まれないのは `#if UNITY_STANDALONE_OSX && !UNITY_EDITOR` の中
- 直し方: 「ビルドターゲットが macOS でない Editor では組まれない」に直す

### R-17（C）MU-3 の「native-toolkit の G-7」がどの文書の G-7 か分からない

- 場所: MU-3（51 行）
- 根拠: 第 1 部 4.4 の G-7（IL2CPP の rpath）と Swift の設計書の G-7（別の Space の前面）がある
- 直し方: 「第 1 部 4.4 の G-7」と書く

### R-18（C）4 章の 1 の権限のビットは「同じ名前の定数」ではない

- 場所: 4 章の 1（147 行）
- 根拠: macOS は `NTK_NOTIFICATION_PERMISSION_*`（ALERT 0・SOUND 1・BADGE 2…）、iOS は `NTK_NOTIFICATION_AUTH_*`（BADGE 0・SOUND 1・ALERT 2…）で名前が違う。同じなのは関数 `ntk_notification_request_permission_async` の名前
- 直し方: 「同じ名前の関数で、ビットの名前と並びが違う」と分けて書く

### R-19（C）F-15 の許可の範囲と、知らせの前の確認

- 場所: F-15（27 行）、3 章の 140〜141 行
- 根拠: device-testing.md の「1 回ごとに聞く操作」は VM の「作成・更新・複製・削除」と `tart prune`。起動は挙がっていない（厳しい側なので害は無いが、引用として違う）。iOS の計画 v4 は native-toolkit への結果の返しを「外へ出す操作なので、行う前に利用者に聞く」とした。計画は「行う」とだけ書く。また「2c の済みの合図（native-toolkit が 1.15.0 を main に入れてタグを打つ）」は、native-toolkit の記録（作業の記録 15.2 の 7、`774fd45e`）では「こちらから合図 → native-toolkit が main とタグ → こちらが続く」の順で、合図はこちらが出す
- 直し方: F-15 を決まりの言葉どおりに直し、知らせの前に利用者に聞くことと、合図の向きを書く

### R-20（C）MU-4 にファイルのモードの確かめが無い

- 場所: MU-4（56〜58 行）
- 根拠: handoff README の「残したこと」の最後（リリースの照合で 100755 と 100644 の違いで木のハッシュが合わない）。native-toolkit は `dist/1.15.0/mac` のバイナリを 100755 に決めた（作業の記録 15.2 の 8）
- 直し方: MU-4 の `git ls-files -s` の確かめに「2 つのバイナリが 100755」を足し、段 4 のリリースの照合の行でこの件が解けたことを書く

## 余談（分類しない）

- MU-5 の `MacMinimumVersionCheck` で macOS の最小を読む公開の口（iOS の `PlayerSettings.iOS.targetOSVersionString` に当たるもの）が 6000.4.2f1 にあるかは確かめられなかった（`UnityEditor.CoreModule.dll` に `macOSTargetOSVersion` と `GetMacOSMinimumVersionString` の名前はある）。Build Profile の上書きを読めるかは、段 1 で試作して確かめるとよい
- A1 は見つからなかった。契約（完了 1 回・`release` 1 回、拒否は戻る前の `release`、ハンドルの `_free`、Clipboard の非同期の登録の後の解除 1 回、install の時期、Dialog の A' と取り消し）は MU-6 と MU-2 に正しく写されている。崩れうるのは確かめの側（R-2・R-3）
