---
created_at: "2026-10-22T01:21:56+09:00"
updated_at: "2026-10-22T02:16:21+09:00"
status: "conditional"
measured_at: "2026-09-25"
runtime_revalidated: false
evidence_kinds: ["local-measurement-record"]
source_ids: ["LAB-SHARED"]
execution_layer: "historical-editor-udon-vm-and-pc-desktop-separated"
limitations: ["Initialization break-even and GC unmeasured", "No VR/Quest/multiplayer result"]
---

# 共有データとDictionaryキー型

## 原典・環境

原典固定snapshot: VRCWorld-TonboUdonLabs `dd1a4ed2fe1f593a328b10d15b73d5e42ed1a337`。以下の測定日は原典の記録で、本repoでの再測定日ではない。

LAB-SHARED: TonboUdonLabs `Documents/Reports/2026-09-25-udon-shared-data-keys.md`。測定2026-09-25。Unity 2022.3.22f1 / SDK 3.10.5同梱U#。Editor Udon VMと別系列のPC Desktop実測各7440行。実clientはVRChat 2026.3.3-1917-ee11595942-Release、Windows 11 build 26200、i7-9700K、RTX 3070 Ti、1client。debug logging等の負荷条件も原典に保持されている。

## workloadと計時範囲

共有は同一client内、入力iに対し受け手がi+1を返す。Array/DataListは事前生成・参照保持。初期化・検索・参照再設定は計時外。一括Arrayには入力充填・受け手処理・結果合計を含む。DictionaryはInt値を使い、描画や翻訳文生成を含めない。

## PC Desktop系列の観測

- 共有int[]の個別処理は引数/戻り値方式より14〜29%短い。DataListは0.96〜1.06倍で一貫した短縮なし。
- intキー取得は10〜31%短いが、N=512・辞書1024件の代表条件で差は約0.235μs/op。毎回のstring→ID変換は直接string検索の1.30〜1.47倍。
- Array一括化は個別方式の0.97〜1.11倍。通知回数だけ減らしても追加ループを相殺できるとは限らない。

## 判断と限界

文字列キーを全置換する理由にはしない。既存の安定IDや高頻度箇所で候補にする。初期化回収、異種DataToken、実際のsetter副作用、描画、GC、network同期、VR/Questは未測定。初期化なしの定常費用を全寿命の改善率へ変えない。

T174は状態2値と引数2個等を追加した別workload。絶対値や改善率を混ぜず、必要なら[T174のreference](interdata-t174.md)も読む。今回の取り込みでは再測定・再解析をしていない。
