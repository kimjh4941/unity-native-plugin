# macOS の C ABI 移行 段 4 の項目 5: 通しの表 v1

親: [段 4 の計画 v1](../designs/2026-12-02-macos-c-abi-stage4-plan-v1.md) の項目 5（企画の 2c の行「backend・Unity の版・アーキテクチャごとの通しの表」）。native-toolkit の dist は `dist/1.15.0/mac` `a9e44211`（Dialog・Share・Clipboard は `b9eabeb2` でも全組みを流し、`a9e44211` で 15 の Mono・26 の IL2CPP を流し直した）。

## 1. 4 機能 × backend × macOS（Unity 6000.4.2f1、arm64、VM のハーネスで期待の全文と照らした）

| 機能 | 15 の Mono | 15 の IL2CPP | 26 の Mono | 26 の IL2CPP | 記録 |
|---|---|---|---|---|---|
| Dialog | 通った | 通った | 通った | 通った | [Dialog の結果](../../../macos/dialog/results/2026-12-02-macos-dialog-cabi-result-v1.md) の V-2。段 4 の改名の後に 15 の Mono で 35 項目（[改名の結果](2026-12-02-macos-c-abi-stage4-rename-result-v1.md)） |
| Share | 通った | 通った | 通った | 通った | [Share の結果](../../../macos/share/results/2026-12-02-macos-share-cabi-result-v1.md) の V-2 |
| Clipboard | 通った | 通った | 通った | 通った | [Clipboard の結果](../../../macos/clipboard/results/2026-12-02-macos-clipboard-cabi-result-v1.md) の V-2 |
| Notification | 通った | 通った（段 4、NA 34 項目） | 通った | 通った | [Notification の結果](../../../macos/notification/results/2026-12-02-macos-notification-cabi-result-v1.md) の V-2。段 4 の改名の後に 15 の Mono で NA 34 項目 |

## 2. 書き出しと署名の形（Unity 6000.4.2f1、arm64）

| 形 | 確かめ | 記録 |
|---|---|---|
| install を入れない設定（`NATIVETOOLKIT_MACOS_SKIP_NOTIFICATION_INSTALL`） | 15・26 × Mono・IL2CPP で起動と 21 項目 | [3-S の結果](2026-12-02-macos-c-abi-3s-switch-result-v1.md) の V-3・V-4 |
| Team の署名 + Hardened Runtime | 15 の Mono（allow-jit あり）・26 の IL2CPP（allow-jit なし）で Dialog・Share・Clipboard の全項目。26 の Mono で allow-jit なしは起動しない（期待どおり） | [3-E の結果](2026-12-02-macos-c-abi-3e-result-v1.md) |
| git の URL で入れた利用者の形（MU-14） | 15・26 で起動して 10 秒動く（`f4a4e21`、4 機能を移す前） | 3-S の結果の V-7。4 機能の入った形は項目 6 |

## 3. 足りない組みと、どうするか

| # | 組み | 今 | どうするか |
|---|---|---|---|
| G-1 | Notification の 15 の IL2CPP | **埋めた**（2026-12-02、NA の 4 回・34 項目が期待の全文と一致） | - |
| G-2 | x86_64 | どの組みも流していない。今の書き出しは arm64 だけ（`NtkMacTest`・`UnityPlayer.dylib`・Mono の dylib は arm64、`MacLibrary`・`MacLibraryCApi` は x86_64 と arm64） | x86_64 だけの Player（OSArchitecture.x64）で書き出し、VM で Rosetta の下で全項目を流す。VM には 15・26 とも Rosetta が入っている（native-toolkit が 2026-11-30 に入れた。native-toolkit の x86_64 の smoke と `--capi` もこれで流している）。`verify_unity_mac.sh --arch x86_64` を足した |
| G-3 | Unity 6000.0（package の最小、`"unity": "6000.0"`） | macOS の C ABI では流していない（この Mac に 6000.0.44f1 があり、IL2CPP も入っている） | 項目 6（MU-14 の形）を 6000.0.44f1 の使い捨てのプロジェクトで行う: git の URL で入れ、コンパイル・書き出し・xcodebuild・VM の起動。ハーネスの全項目は 6000.4.2f1 だけ |
