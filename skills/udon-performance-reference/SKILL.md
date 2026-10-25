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

候補を選ぶときは、既存table/結果保持、外部往復削減、型付きbuffer等を変更量と副作用込みで比べる。setterの検査・UI更新・同期・保存を省略して高速化扱いにしない。少数の呼び出しではAPIの明快さも判断材料とする。

報告には該当実験、条件の一致/不一致、見込める範囲、未測定事項を示す。実験の再実行、Unity操作、world変更はこのreferenceを読んだだけでは開始しない。実測が必要なら対象projectの手順と依頼範囲を確認する。

## 他Skillへの引継ぎ

変更が永続コンポーネントの追加・設定値・Editor工具へ及ぶ場合だけ [udonsharp-authoring](../udonsharp-authoring/SKILL.md) を読む。restore・初期化・networkの不整合は [troubleshooting](../vrchat-world-troubleshooting/SKILL.md) に戻す。共有参照の速さを同期・保存の正しさの根拠にしない。
