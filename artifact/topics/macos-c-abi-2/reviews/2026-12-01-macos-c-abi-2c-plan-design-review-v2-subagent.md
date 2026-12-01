# macOS C ABI 2c の計画書 v2 のレビュー（サブエージェント、2 回目・差分）

- 記録日: 2026-12-01
- 対象: `artifact/topics/macos-c-abi-2/designs/2026-12-01-macos-c-abi-2c-plan-design-v2.md`（以下「v2」）。v1 との差分（`diff` で取った）と、0 章・7 章
- 範囲: (1) 0 章で「直した」とした 1 回目の指摘の判定、(2) v1 から変えた部分のレビュー、(3) 7 章の「直さない理由」が A1 を隠していないか。差分の外の新しい A1 は 3 条件を満たすものだけ（見つからなかった）
- 照らした一次資料（読むだけ）:
  - native-toolkit（`feature/NTKIT-19`、HEAD `774fd45e`）: `agent-rules/device-testing.md` 68〜137 行、`artifact/topics/macos-c-abi/results/2026-11-22-macos-c-abi-stage0a-working-notes.md`（4 章、とくに 4.1・4.3 の表 136〜146 行、170 行、231〜250 行）、`results/2026-11-23-macos-c-abi-unity-handoff-1a9.md:25`、`scripts/test_mac.sh`（`--where`、IOPlatformUUID の確かめ）、`dist/1.15.0/mac`（capi の framework の中身を `find` で見た）、`include/NativeToolkitC/Share.h:121-123`、`mac/MacLibraryCApiTests/StructLayoutTests.m`
  - このリポジトリ: `artifact/topics/macos-c-abi-handoff/results/2026-11-23-macos-c-abi-1a9-results.md`（25〜35、128〜162 行）、`Packages/com.jonghyunkim.nativetoolkit/Tests/Runtime/IosCApiDeclarationTests.cs`（162、174〜180、206、345〜393 行）、`ProjectSettings/ProjectSettings.asset:168-170`、`Assets/Settings/Build Profiles/{macOS Profile,Test macOS Profile}.asset` の `applicationIdentifier`、`agent-rules/workflows/review-document/workflow.md` 142〜171 行
- 分類の決まり: 1 回目と同じ。A1 は「具体の壊れ方・一次資料の根拠・計画の確かめで捕まらない」の 3 つがそろうものだけ。B は中心の契約かを書く

## 要約

| 分類 | 件数 | ID |
|---|---|---|
| A1 | 0 | - |
| A2 | 0 | - |
| B | 4 | R2-1〜R2-4（中心の契約: なし） |
| C | 2 | R2-5、R2-6 |

1 回目の指摘のうち 0 章で直したとしたもの（サブエージェント 7 件・Codex 3 件、0 章の 8 行）は、7 行が「直った」、1 行（R-5）が「一部」。直らなかったものは無い。7 章の直さない理由に A1 を隠しているものは無い（ただし記述の整合に 3 点。R2-5）。

## 1 回目の指摘の判定

| 指摘 | 0 章の扱い | 判定 | 理由 |
|---|---|---|---|
| サブエージェント R-2（中心の B） | F-5 を正し、形 2 のコールドスタートを段 1 で確かめ、だめなら形 1 | **直った** | F-5 は 1a-9 の結果（`1a9-results.md:132-142` の M-5 は 3 形とも install まで、`:144-160` の M-7 は x7＝形 1 だけ）と合う。MU-2 に確かめと逃げ道（形 1）を書き、段 1 の行にも入った。確かめの細部（同じ bundle id の別のコピーで誤って通る）は R2-2 |
| サブエージェント R-3（中心の B） | MU-12 をコミットした framework の `Versions/A/Headers` から読む、署名の照合、`StructLayoutTests.m` の値 | **直った**（細部 2 点は実装で） | dist の capi の framework に `Versions/A/Headers/NativeToolkitC` が実在する（`find` で確かめた）。`Versions/A` は実のフォルダーなので、`PackageCache` で最上位の `Headers` の symlink が落ちても残る。`StructLayoutTests.m` はヘッダーの全構造体の `LAYOUT_SIZE` を持つ（19 件。冒頭の注で `check_c_abi_contract_mac.py` が全構造体を照らすとある）。残る細部: iOS の照合が名前空間で絞っていること（`IosCApiDeclarationTests.cs:162, 345`。同じアセンブリに iOS・Android・Windows の `ntk_` の宣言がある）と、コールバックの型の署名（同 `:382, :393`）が MU-12 に書かれていない。絞らなければテストが落ちるので表に出る。コールバックの署名は「引数と戻り値の型」に含むと読める。実装の段で iOS の形を写せば足りる |
| サブエージェント R-4、Codex C-2（B） | Share は閉じる口が無い。VM の中の UI の手伝い役が閉じる・押す。Dialog の取り消しは C# で `request_id` を持つ | **直った** | `Share.h:123`（「A share cannot be cancelled.」）と合う。0a の 4.3 の表（`stage0a-working-notes.md:136-146`）で、VM の中の XCUITest がバナー（前面・後ろ）、コールドスタート（本文・アクション）、共有のピッカー（表示・一覧・Escape で `didChoose(nil)`）、`NSAlert`、パネルを各 3/3 で扱えたと確かめた。v2 の主張と合う。前提の「Unity のプレイヤーが VM で動く」は R2-1、15 の VM の Share の選ぶ経路は R2-4 |
| サブエージェント R-5（B） | `device-testing.md` の 2026-11-28 の見直しに MU-11 を合わせ、F-15 を直した | **一部** | 本筋は直った: 既定が VM になり、この Mac で UI テストを流さず、F-15 は `device-testing.md:68-117` と合う（VM の作成・更新・複製・削除が 1 回ごとの許可で、起動は挙がっていない。`:117`）。残ったもの: (a) v2 でもこの Mac で起動する段が 2 つ（段 1、段 4）あり、`device-testing.md:87` の「VM で流せない理由を示す」が段 4 に無く、段 1 の理由は一部の項目にしか当たらない（R2-3）。(b) この Mac で起動するときの 4 項目に、通知の許可の変更と LaunchServices の掃除が 1 回ごとの許可であること（`:112`）が書かれていない（R2-2）。(c) 手順ごとの区分と流す場所の表、名前付きの貼り付け板を既定にすること（`:88`）は書かれていない。(c) は VM が既定になったので段 2 の設計で足りる |
| サブエージェント R-1（A2） | 「`PlayerMain(argc, argv)` の呼び出しが 1 回」に直した | **直った**（本筋） | 雛形の宣言と呼び出しの 2 回を書き分けた。R-1 の直し方の残り（6000.4.2f1 と 6000.0.44f1 の雛形の全文を入力にした EditMode のテスト、`int32_t` を使うなら `<stdint.h>`）は A2 なので、決まり（`workflow.md:143, 160`）どおり実装結果のチェックリストに回せばよい。7 章にも 0 章にも行き先が無いので、R2-5 で足す |
| Codex C-1（A2） | MU-9 にテストの `using` と完全修飾の参照を同じコミットで直すことを足した | **直った** | MU-9 の 2 つ目の項に書いた |
| サブエージェント R-11（B） | `MacDialogManager.cs` の 3 型を 3-0 で別ファイルに分けて今の場所と名前空間に残す | **直った** | MU-9 の 3 つ目の項。iOS の I-10 と同じ形 |
| サブエージェント R-16、Codex C-3（C） | F-12 を直した | **直った** | 「ほかの OS をアクティブなターゲットにした Editor では組まれない（macOS がターゲットなら Editor でも組まれる）」に直った |

## 7 章（直さない残件）の理由の確かめ

| 指摘 | 判定 | 理由 |
|---|---|---|
| R-6（止める案の影響） | 受け入れられる | 止める形は大きなエラーで表に出るので、黙って壊れることは無い。止めるか警告かを段 1 で決めると MU-1 に書いてある |
| R-8（入れない設定の効き方） | 受け入れられる（記述は R2-5） | 効かないときは `Main.cpp` に install が二重に入りうるが、壊れ方と根拠が具体でなく A1 ではない。ただ理由の欄は「iOS の段 1 と同じ確かめを足す」なのに、v2 の段 1 の行に足されていない |
| R-9（IL2CPP の書き換えのパス） | 受け入れられる | 絶対パスや空白の誤りはリンクの失敗で表に出る。段 1 の試作で確かめる |
| R-10（申し送りの割り当て） | 受け入れられる | 機能の設計書と段 4 の通しの表で扱える |
| R-12（MU-7 の既知の差） | 受け入れられる | MU-7 が「機能の設計書で 1 つずつ決める」としている |
| R-13（user-selected の entitlement、Xcode の版） | 受け入れられる（記述は R2-5） | 理由の欄が空 |
| R-7（段 2 の層 0 と 3-S の前後） | 実際は直っている（記述は R2-5） | v2 の段 2 の行に「3-S の後は使えないに替え、移すたびに戻す」と、層 0 の「（3-S から）」が入った。残件の表でなく 0 章に置くもの |
| R-14・R-15・R-17〜R-20（C） | 受け入れられる | 記述の整合だけ。R-19 の合図の向きは食い違えば止まって表に出る |

A1 を隠しているものは無い。

## 新しい指摘

### R2-1（B）VM の中で Unity のプレイヤーを起動したことが無いのに、段 2 以降の起動がすべて VM の前提になった

- 場所: MU-11 の 1〜3 つ目の項、3 章の段 2・3-S・3・3-E・4 の「VM」
- 問題: v2 は起動する確かめを VM に移したが、VM で Unity のプレイヤー（Metal で描く `.app`）を起動した記録はどこにも無い。0a で VM の中で動かしたのは Swift の試作とサンプル（`MacLibraryExample`）だけで、1a-9 の Unity の起動はすべてこの Mac（26.7.3）だった。VM は `tart run --no-graphics` で起動している。段 1 は起動をこの Mac で行うので、VM で動かないと分かるのは段 2 の手伝い役の設計の後になり、MU-11 の決め直しが段 2 の途中に来る
- 根拠: `stage0a-working-notes.md:104-106`（VM で動かしたもの）、`:231`（1a-9 はこの Mac）、`unity-handoff-1a9.md:25`（「VM に Unity は入っていない」。起動を試した記録ではない）、`device-testing.md:73-74`（VM の構成）
- 直し方: 段 1 に「段 1 で組んだ `.app` を `ssh` と `tar` で 15 と 26 の VM に写し、起動して `ntk_version` と install の記録を読む（手伝い役は要らない。VM なので許可なし）」を足す。動かなければ段 2 に入る前に MU-11 を決め直す。中心の契約ではないが、MU-11 の前提

### R2-2（B）段 1 のこの Mac でのコールドスタートで、別のコピーが起動して誤って通る・落ちる余地

- 場所: MU-2 の 3 つ目の項（形 2 のコールドスタート）、3 章の段 1 の行
- 問題: 段 1 は形 2 のコールドスタートをこの Mac で利用者の手で確かめ、結果で MU-2 を決める。1a-9 の M-7 では、通知のクリックで同じ bundle id の別のコピー（h0）が起動し、2 回分を判定から外した。v2 の LaunchServices の確かめは MU-11（VM の仕組み）の項にあり、段 1 の行には無い。段 1 で使う Profile も書かれていない: `macOS Profile` の bundle id は `com.jonghyunkim.nativetoolkit.mac`（1.x のサンプルのコピーがこの Mac に登録されている見込み）、`Test macOS Profile` は Unity の雛形の `com.Unity-Technologies.com.unity.template.urp-blank`（ほかの Unity のプロジェクトと重なりうる）。段 1 の中でも形 2 と、だめなときの形 1 の書き出しが同じ bundle id になる。印（build token）で起動したコピーを確かめないと、形 1 のコピーが起動して形 2 が通ったと誤りうる。また、この Mac で余分なコピーを外すことと通知の許可の変更は 1 回ごとの許可で、段 1 の「4 項目」にそれが入っていない
- 根拠: `1a9-results.md:149-151`（別のコピーの起動と `lsregister -u` の整理）、`:157`（`build-token` で起動したコピーを確かめた）、`ProjectSettings.asset:170`、`macOS Profile.asset:199`、`Test macOS Profile.asset:196`、`device-testing.md:112`
- 計画の確かめで捕まるか: MU-11 の「起動の前に別のコピーが無いことを確かめる」を段 1 にも当てれば捕まる。Notification の段（VM）でもコールドスタートを確かめ直すので、形 2 を誤って採っても後で表に出る。だから A1 ではない
- 直し方: 段 1 の行に「`Info.plist` と記録に build token を入れ、起動したコピーを確かめる（1a-9 と同じ）」「起動の前に `lsregister -dump` で同じ bundle id のコピーを見る（読むだけ）。外すなら別の許可」「4 項目の 2 に、通知の許可の項目が増えること」を足す。段 1 で使う Profile か bundle id を書く

### R2-3（B）この Mac で起動する段の「VM で流せない理由」が、段 1 では一部の項目にしか当たらず、段 4 には無い

- 場所: 3 章の段 1・段 4 の行
- 問題: `device-testing.md:87` は、区分 2 をこの Mac で流すのは「VM で流せない理由を示して毎回の許可を得たとき」だけとする。段 1 の理由「VM の手伝い役はまだ無い」は、通知のクリック（コールドスタート）にしか当たらない。`ntk_version`、install が `NONE`、書き出し直しの後の起動などはクリックが要らず、VM で許可なしに流せる（R2-1 と同じ形）。コールドスタートも、0a の試作（`results/probes/0a-uitest-spike/` の `Stage0aSpike2Tests`）がバナーを押して起動させた形があり、bundle id を替えれば写せる余地がある。段 4 の「リリースの前に、この Mac で 1 回、利用者の手で通す」には理由が無い（26 の VM が 26.6.2 で、この Mac の 26.7.3 と違う、などが理由になりうる。`device-testing.md:74`）
- 根拠: `device-testing.md:87, 74`、`stage0a-working-notes.md:130, 142`
- 直し方: 段 1 は、クリックの要らない項目を VM で流し、この Mac はコールドスタートだけにする（理由: 手伝い役がまだ無い）。段 4 に理由を書く

### R2-4（B）15 の VM の共有のピッカーには副作用の無いサービスが無く、Share の「選んで完了する」経路は 15 では閉じる経路しか確かめられない

- 場所: MU-11 の 3 つ目の項（「Share のピッカー」を手伝い役が閉じる）
- 問題: v2 は Share を手伝い役が「押す・閉じる」とするが、15.8.3 のピッカー（テキスト）には「Copy」が無く、並ぶのは Mail・Messages・Notes・Freeform・Reminders などで、Notes・Reminders はデータを書く。`device-testing.md` の VM の条件は合成のデータだけで実のサービスへ送らないこと。15 の VM で確かめられるのは表示・一覧・Escape で閉じる（`didChoose(nil)`）までで、完了が成功で来る経路は 26 の VM の「Copy」頼みになる
- 根拠: `stage0a-working-notes.md:124`（Share の 3 件が「Copy」を待って落ちた）、`:144`、`:170`（M-3: 版ごとの期待を決める）、`device-testing.md:106`
- 直し方: Share の機能の設計書で、VM ごとの期待（15 は閉じる経路だけ、26 は Copy まで）を決めると MU-11 に一言書く。網羅系なので残件でもよい

### R2-5（C）「許可」の言葉と 7 章の置き場所の食い違い

- 場所: 3 章の表の列名と段 3 の行、MU-14、7 章
- 問題:
  1. 段の表の列名は「起動（許可）」のままで、値は「VM」（許可なし）に替わった。段 3 の行の中身も「起動の手順（許可）」のまま。MU-14 の「3-S と 4 では許可を得て起動もする」も v1 のまま
  2. 7 章の R-7 は、理由の欄が「v2 で段 2 の行に書いた」で、実際に段 2 の行に入っている。直さない残件でなく 0 章に置くもの
  3. 7 章の R-13 の理由の欄が空（`workflow.md:171` は理由つきで書くことを求める）。R-8 の理由「iOS の段 1 と同じ確かめを足す」は、v2 の段 1 の行に足されていない
  4. R-1 の直し方の残り（雛形の全文を入力にした EditMode のテスト、`<stdint.h>`）の行き先（実装結果のチェックリスト。`workflow.md:143`）が書かれていない
- 直し方: 列名を「起動の場所」にし、段 3 と MU-14 の「許可」を VM の形に合わせる。R-7 を 0 章へ移し、R-13 に理由を書き、R-8 は段 1 の行に足すか「段 1 の結果に書く」に替え、R-1 の残りを 7 章か実装結果のチェックリストに書く。機械照合に回してよい

### R2-6（C）MU-11 が引く「0a で分かっている」の中身と出典

- 場所: MU-11 の 3 つ目の項
- 問題: 「native-toolkit の 0a で、VM の中で通知の許可・バナー・コールドスタート・ピッカー・`NSAlert` を操作できると分かっている」は正しいが、確かめたのは 15.8.3 の VM だけで、条件として `dndMirrored=false`（既定ではバナーが出ない）と自動化の設定（`automationmodetool` など）が要る。出典の位置も書かれていない
- 根拠: `stage0a-working-notes.md:104, 112-113`、`device-testing.md:128`
- 直し方: 「`stage0a-working-notes.md` の 4 章（15.8.3。`dndMirrored` と自動化の設定が要る）」と書く。段 2 の手伝い役の設計で 26 の VM の資格（`test_mac.sh --qualification`）も見る

## 件数

- A1: 0
- A2: 0
- B: 4（R2-1〜R2-4。中心の契約: なし。R2-2 は中心の契約（install の時期、MU-2）を決める確かめの細部だが、Notification の段で確かめ直すので B）
- C: 2（R2-5、R2-6）
- 1 回目の判定: 直った 7、一部 1（R-5）、直らない 0
