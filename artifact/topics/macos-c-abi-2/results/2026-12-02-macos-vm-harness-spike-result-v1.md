# 段 2: VM のテストの仕組みのスパイクの結果 v1

- 記録日: 2026-12-02（流したのは 2026-12-01 23:45〜23:55）
- 設計: [../designs/2026-12-01-macos-vm-test-harness-design-v3.md](../designs/2026-12-01-macos-vm-test-harness-design-v3.md) の 3 章
- 形: テスト用の Player は段 1 の写し（`<w>/s1/proj`）の S1 のシーンに `-ntkStep listen` を足し、Mono、Team 署名、entitlement は sandbox と `com.apple.security.network.server` で組んだ。手伝い役の試作は `Tools~/MacUiTests/`（`SpikeUITests.test_spike`、`7b17b97`）。VM の中で Xcode 26.6 で ad-hoc で組んだ（15 の VM は 26.3 と 26.6、26 の VM は 26.6）。手順は `<w>/s1/vm_spike.sh`
- VM: `ntk-macos-15-new`（15.8.3）→ `ntk-macos-26`（26.6.2）の順に 1 台ずつ。使う前と後に native-toolkit-1e に知らせた。写した物と container は消し、`sync` してから止めた

## 結果

| # | 確かめ | 15.8.3 | 26.6.2 |
|---|---|---|---|
| V-1 (a) | 実行役（sandbox、`network.client`）が `127.0.0.1` で待ち受けられるか | **できない**（`bind` が `errno=1`、EPERM） | 同じ |
| V-1 (b) | Player（sandbox、`network.server`）が `127.0.0.1:47011` で待ち受け、実行役がつないで 1 行ずつやり取りできるか | **できた**（Player が `HELLO-FROM-RUNNER` を受け、`HELLO-FROM-PLAYER` を返した） | 同じ |
| V-2 (a) | 実行役が `NSRunningApplication.runningApplications(withBundleIdentifier:)` で Player の pid と `.app` の道を読めるか | **読めた**（1 つ、道は VM の中の写し） | 同じ |
| V-2 (b) | `XCUIApplication(bundleIdentifier:)` で、`open -n` で起動済みの Player を読めるか（`launch()` しない） | **読めた**（`state` 4 = runningForeground、窓 1） | 同じ |

## 決めたこと

- **HM-1（向き）は推した案で決まり**: Player が待ち受け、手伝い役がつなぐ。中継は要らない
- **HM-2・HM-3**: 手伝い役は `open -n` で起動済みの Player を `XCUIApplication(bundleIdentifier:)` で扱い、同じコピーの照らしに `NSRunningApplication` を使える（設計 v3 の 7 章の「確かめていない API」のうち `runningApplications(withBundleIdentifier:)` は解けた。sandbox のアプリからの `hw.model` は V-8・V-12 で見る）
- VM の中で手伝い役を組むのに約 1 分（V-6 の材料）

## 次

V-3（システムの画面を開いている間に押す）、V-4（コールドスタートと世代）、V-7（切断と再送）は、行のプロトコルと押す命令を持つ手伝い役の本体と、Player の手順の口ができてから流す（段 2 の実装）
