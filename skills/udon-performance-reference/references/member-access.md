---
created_at: "2026-10-22T01:21:56+09:00"
updated_at: "2026-10-22T02:16:21+09:00"
status: "conditional"
measured_at: "2026-09-25T17:05:32+09:00"
runtime_revalidated: false
evidence_kinds: ["local-measurement-record"]
source_ids: ["LAB-MEMBER"]
execution_layer: "historical-editor-udon-vm"
limitations: ["No client/HMD/Quest measurement", "GC allocation and collection counts unmeasured"]
---

# メンバー公開範囲とUdon間の境界

## 原典・環境

原典固定snapshot: VRCWorld-TonboUdonLabs `dd1a4ed2fe1f593a328b10d15b73d5e42ed1a337`。以下の測定日は原典の記録で、本repoでの再測定日ではない。

LAB-MEMBER: TonboUdonLabs `Documents/Reports/2026-09-25-udon-performance-member-cost.md`。測定2026-09-25 17:05:32 JST。Unity 2022.3.22f1 / Worlds SDK 3.10.5同梱U#、Windows Editorの実Udon VM。PC clientでの測定ではない。原典に機器条件がある場合はそこを参照し、今回の要約で未記録の値を補わない。

52ケース、N=1000、2 run、各5 warmupと30採用バッチ、3120行。Stopwatchで反復区間を測り、検索・CSV・ログ・UIは区間外。全行checksum一致という原典記録がある。

## 設計へ使える観測

- 同一Behaviour内public/privateの直接アクセス差は本条件で大きく識別されなかった。Custom Event検索対象の広さと外部境界は別問題。
- 代表表では外部methodが同一Behaviourの約2.67〜5.44倍、外部fieldのread/writeが約1.65/2.13倍、外部propertyは約4倍。すべて1000回batch中央値の比較で、用途別の呼び出し形式が異なる。
- ref/staticに常に性能上の優位があるとは確認されていない。boolの時間測定からGCゼロやboxing件数は結論できない。

## 適用判断

外部往復が頻発する箇所を候補にし、既存の計算結果保持、table参照、責任分担を保った回数削減を検討する。private化だけでネットワークeventを壊したり、すべてを1つのBehaviourへ統合しない。

`ms/batch`と`μs/op`を混同しない。raw/baseline差分、median/p95、引数・戻り値・公開method数・生成コードを揃えない比較には使わない。SDK/U#更新、呼び出し形式・workload・platform変更時に再検証する。
