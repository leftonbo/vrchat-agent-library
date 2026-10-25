---
name: udon-performance-reference
description: Evaluate Udon optimization choices against recorded TonboUdonLabs measurements and their workload limits. Use for cross-Behaviour calls, shared arrays or DataLists, dictionary keys, public/private member costs, null/validity predicates, ref/static or batching decisions. Read-only reference work by default; not a benchmark runner or general Unity rendering optimizer.
---

# Udon performance reference

最初にSDK/Unity/U#、実行層、頻度、workload、維持する副作用を確認する。既存資料の値と、今回の計測・推測を分ける。

| 判断対象 | 読むreference |
|---|---|
| nullチェック・暗黙bool・Utilities.IsValidの選択 | [Null checks T209](references/null-checks-t209.md) |
| 同一/外部Behaviour、公開範囲、property、ref/static、bool/GC | [Member access](references/member-access.md) |
| 引数1個の共有コンテナ、Dictionaryキー | [Shared data and dictionary](references/shared-data-and-dictionary.md) |
| 2つの状態値、参照保持/再取得、引数2個、通知・一括化 | [T174 interdata](references/interdata-t174.md) |

必要なreferenceだけ読む。同一client内の共有参照をネットワーク同期と混同しない。環境依存の速度比を禁止規約や一括置換へ変えない。外部呼び出し・計算・搬送・通知・初期化・GCを区別する。

通常は型付き引数・戻り値と明快な責務分担を使う。高頻度処理では、既存table/結果保持、外部往復削減、共有bufferの順に選び、setterの検査・UI更新・同期・保存を保つ。方式の採否は[選択基準](references/member-access.md)に従い、推奨方式を明示する。

通常のコード変更ではcompileと局所確認、性能改善の依頼では対象workloadの前後比較を完了条件にする。設計助言だけの依頼で測定環境を起動せず、実装・比較検証が依頼されていれば対象範囲で進める。選んだ方式・例外・実施した確認を報告する。

## 他Skillへの引継ぎ

変更が永続コンポーネントの追加・設定値・Editor工具へ及ぶ場合だけ [udonsharp-authoring](../udonsharp-authoring/SKILL.md) を読む。restore・初期化・networkの不整合は [troubleshooting](../vrchat-world-troubleshooting/SKILL.md) に戻す。共有参照の速さを同期・保存の正しさの根拠にしない。
