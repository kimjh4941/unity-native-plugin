# macOS の C ABI 移行 段 3-E の結果 v1

## 基本情報

| 項目 | 内容 |
|---|---|
| 計画 | [2c の計画 v2](../designs/2026-12-01-macos-c-abi-2c-plan-design-v2.md) の段の表の 3-E と F-9（Hardened Runtime） |
| native-toolkit | `dist/1.15.0/mac` `a9e44211` |
| 環境 | Unity 6000.4.2f1、Xcode 26.6、VM の macOS 15 と 26 |
| 変えたもの | `scripts/verify_unity_mac.sh` に `--hardened-runtime jit\|nojit`（Hardened Runtime で署名し、`jit` は `com.apple.security.cs.allow-jit` を足す。層 0 で署名の `runtime` の印と allow-jit の有無を確かめる） |

## 1. 結果

アプリと 2 つの framework は xcodebuild が同じ Team の証明書で署名した（sandbox・network.server・user-selected.read-write、`disable-library-validation` なし）。

| 回 | 署名 | 結果 |
|---|---|---|
| 15 の Mono | Hardened Runtime、allow-jit あり | Dialog・Share・Clipboard の全 122 項目が期待の全文と一致 |
| 26 の IL2CPP | Hardened Runtime、allow-jit なし | 全 123 項目（MS-14 を含む）が一致 |
| 26 の Mono | Hardened Runtime、allow-jit なし | `ping` まで進まず、5 分で結果のファイルが無いまま打ち切り（Mono は allow-jit が要る。F-9 の裏付け） |

Notification の項目は既定の手順に入っていない（`--then` の組みで流す）。Hardened Runtime は Notification の経路に別の権限を求めない。

## 2. マニュアルに書くこと（段 4）

native-toolkit の smoke の実測（2026-12-02、15・26、arm64・x86_64）と合わせて:

- Hardened Runtime を有効にするなら、アプリと framework を同じ Team の証明書で署名する。そのとき `disable-library-validation` は要らない
- ad-hoc 署名のまま Hardened Runtime を有効にすると、`disable-library-validation` が無ければ framework を読み込めない（status 134）。ad-hoc で Hardened Runtime なし、または `disable-library-validation` ありなら読み込める
- Mono は `com.apple.security.cs.allow-jit` が要る。IL2CPP は要らない
