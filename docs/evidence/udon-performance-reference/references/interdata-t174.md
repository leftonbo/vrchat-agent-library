---
created_at: "2026-10-22T01:21:56+09:00"
updated_at: "2026-10-22T02:16:21+09:00"
status: "conditional"
measured_at: "2026-10-21T07:15:40+09:00"
runtime_revalidated: false
evidence_kinds: ["local-measurement-record"]
source_ids: ["LAB-INTERDATA"]
execution_layer: "historical-editor-udon-vm"
limitations: ["No new client measurement", "State timing excludes receiver notification and scheduling", "GC not measured"]
---

# 2つのUdonの状態共有・参照保持・呼び出し

## 原典・環境

原典固定snapshot: VRCWorld-TonboUdonLabs `dd1a4ed2fe1f593a328b10d15b73d5e42ed1a337`。以下の測定日は原典の記録で、本repoでの再測定日ではない。

LAB-INTERDATA: TonboUdonLabs `Documents/Reports/2026-10-21-udon-interdata-t174.md`、UDON-INTERDATA-T174。測定2026-10-21 07:15:40 JST。Unity 2022.3.22f1 / Worlds/Base SDK 3.10.5同梱U#。Windows 11 build 26200、i7-9700K、RTX 3070 Ti。Editor実Udon VMのみ。別Editor/Codex等の負荷、温度・clock未統制等の条件がある。

N=1/128/512、32条件、2 run、5 warmup＋30採用batch、5760行。Stopwatch、正逆順交互、checksum/alias/受け手保持値の検査。p95はbatch/Nで、個々の操作のlatency分布ではない。生CSV、集計、ratio区間、UASM抜粋、再現情報はLabsに残す。

## N=512の代表結果（μs/処理）

| workload | 通常方式 | 保持int[] | 保持DataList |
|---|---:|---:|---:|
| int2個を2write＋2read | 外部field 6.698 | 2.288 | 3.697 |
| 引数2個・戻り値1個、受け手計算あり | 外部method 8.103 | 5.235 | 7.363 |

状態の共有参照は計時中の外部取得を避ける。状態比較には通知/更新順制御を含まない。call比較には受け手への呼び出しが残り、共有しただけで計算・通知が消えたわけではない。

参照を要素操作ごとに外部から取得すると利点が消える。入力充填と結果合計を含むArray一括化は個別Arrayより約11%長い。この3ループ構成の結果を、既存tableを直接処理できる別workloadへ転用しない。

## 採用条件

初期化完了、共有instanceの維持/再配布、slotの型・所有者・読む時点を明示する。setterの検査/通知/同期/保存を飛ばさない。呼び戻し・再入・複数呼び出し元ではbuffer上書きの可能性を確認する。既存tableや合計値だけの搬送で済むかを先に比べる。

原典のMassiveMedalPusher固有の観察は当該projectの提案であり、共通の実装規約として取り込まない。今回の値は全worldのFPS改善でも実client改善率でもない。GC bytes、PC VR/HMD、Quest、多人数、長時間は未検証。SDK/U#・引数数・副作用・platformを変える際に再検証する。
