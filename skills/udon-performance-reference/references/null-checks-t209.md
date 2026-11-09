---
created_at: '2026-10-25T13:29:57+09:00'
updated_at: '2026-11-09'
source_ids:
- LAB-NULL-T209
- WEB-API
- LIBRARY-POLICY-20261025
---

# Udon の参照と有効性判定

**Udon で Unity オブジェクトの存在を判定するときは、同じ分岐結果になるなら、速度の観点から `obj != null` より暗黙 bool または `Utilities.IsValid(obj)` を優先する。** 新規コードでは `if (obj)` を基本にする。既に `IsValid` を使っている箇所は維持できる。

T209 が比較した宣言型は `GameObject`、`Material`、`Transform`、`VRC.Udon.UdonBehaviour`、`UnityEngine.Object`。Unity 2022.3.22f1／Worlds SDK 3.10.5 の Editor Udon VM では、有効・実 null・両者の交互・破棄済みの各入力で、3 方式の分岐結果が一致した。5 型 × 4 入力 × 2 反復数（128・1024）× 2 セッションの全 80 条件で、暗黙 bool と `IsValid` はどちらも `!= null` よりバッチ時間の中央値が小さかった。計時には配列取得・分岐・ループも含む。

有効な参照では暗黙 bool と `IsValid` の順位は型や実行回によって入れ替わった。実 null・破棄済みでは `IsValid` の方がわずかに短かった。既存の `!= null` を高速化する場合は、頻繁に通る箇所に絞り、実際の入力と参照寿命で分岐結果と処理時間を確認する。

`VRCPlayerApi` の退出後を含む有効性確認には `Utilities.IsValid(player)` を使う。`System.Object`、`VRCPlayerApi`、UdonSharp 独自の派生型は T209 の速度比較の対象外。通常の C# 参照はその型の null 契約に従い、暗黙 bool を使うためだけのキャストは加えない。
