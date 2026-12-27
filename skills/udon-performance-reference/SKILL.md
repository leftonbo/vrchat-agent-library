---
name: udon-performance-reference
description: Compare CPU costs in Udon hot paths involving cross-Behaviour calls, many per-frame Updates, shared containers, dictionary lookups, string building or validity checks. Use for Udon performance design and measurement.
---

# Udon の処理時間を比較する

対象の呼び出し回数、実行層、維持すべき結果と副作用を特定する。次の資料は過去の Udon VM ワークロードから導いた比較候補で、通常のコーディング規約にはしない。

| 判断したいこと | 読む資料 |
|---|---|
| 外部 Behaviour の往復、field/property、計算結果の再利用 | [呼び出し境界](references/member-access.md) |
| 多数の Udon の毎フレーム更新（個別 Update・停止・Manager） | [毎フレーム更新の方式](references/update-dispatch-t486.md) |
| 配列・DataList・Dictionary のキー | [共有コンテナと検索](references/shared-data-and-dictionary.md) |
| 複数状態の受け渡し、通知、一括処理 | [引数と参照寿命](references/interdata-t174.md) |
| null 判定のコストと破棄済み参照の意味 | [型ごとの有効性判定](references/null-checks-t209.md) |
| 文字列の `+` 連結と `StringBuilder` | [文字列の連結](references/string-build-t228.md) |

頻度や準備コストが異なる方式は、実際に必要な入力準備・通知・結果回収まで含めて比較する。設計相談では推奨案と成立条件を示す。高速化が成果なら同じ workload で変更前後を測り、測定した実行層を明記する。
