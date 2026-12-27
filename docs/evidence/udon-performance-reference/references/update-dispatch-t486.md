---
created_at: "2026-12-28"
updated_at: "2026-12-28"
status: "conditional"
source_ids: ["LAB-UPDATE-T486"]
execution_layer: "historical-editor-udon-vm-and-pc-desktop-client"
measured_at: "2026-12-20T06:40:06+09:00"
runtime_revalidated: false
evidence_kinds: ["local-measurement-record"]
limitations: ["Boundaries come from the Editor Udon VM only; PC Desktop fixed-active and churn comparisons were all unresolved", "One integer increment per active object, 128 placed objects for the active-count series", "Whole-frame CPU time, HMD, Quest, multiplayer and GC not measured", "SDK 3.10.6 / Unity 2022.3.22f1 Editor; the client run used the initial single-window code"]
---

# 個別 Update・個別停止・Manager 登録の比較（T486）

[利用側の選択指針](../../../../skills/udon-performance-reference/references/update-dispatch-t486.md)の根拠記録。

## 原典

LAB-UPDATE-T486: VRCWorld-TonboUdonLabs `19a992ad451d79add70eca1eec7479973c3259e2` の `Documents/Reports/2026-12-20-udon-update-dispatch-t486.md` と同名フォルダー。`measured_at` は Editor の追加計測。Desktop の計測はそれより前の初回分で、日時は原典に個別の記載がない。

## 2026-12-28 の再集計

保存済みの生 CSV 3 組（Editor 追加計測、初回 Editor、初回 Desktop。各 17,760 フレーム）を、原典の `analyze.py` の `summarize` に渡した。集計と巡別差の CSV は、保存済みのものと全行一致した。カウンターの不一致は 0 件。Unity・クライアントでの再計測はしていない。

「軽い」は原典の基準による。5 巡すべてで差の向きが同じで、各巡の差が同じ配置数の基準中央値の変動幅を超えた場合だけ判定し、それ以外は保留。

### Manager 登録との差（128 個配置、巡別中央値の差の中央値、µs／フレーム）

| 動く数 | 登録−早期終了: 配信 | 同: LateUpdate まで | 登録−個別停止: 配信 | 同: LateUpdate まで |
|---|---:|---:|---:|---:|
| 0 | −350.2 | −464.3 | +6.6 | +7.8（保留） |
| 1 | −330.5 | −440.3 | +18.3 | +20.5（保留） |
| 8 | −286.1 | −393.4 | +38.1 | +32.9（保留） |
| 32 | −152.6 | −258.1 | +109.4 | +85.8 |
| 64 | +13.5（保留） | −97.6（保留） | +230.0 | +183.5 |
| 128 | +339.2 | +230.1 | +404.5 | +299.0 |
| 8・毎フレーム交代 | −275.7 | −379.4 | +25.0 | +1.9（保留） |

初回 Editor（LateUpdate まで）では、64 個も登録が早期終了より軽く、8 個も個別停止が登録より軽いと判定された。境目付近は計測回によって変わる。

初回 Desktop では、上の 7 条件はどちらの比較も保留。128 個配置の基準の変動幅が 159.2 µs あった。

### 原典の比較表にない組み合わせ

同じ生データと同じ判定基準で、原典の `comparisons` に含まれない 2 組を追加で計算した。

| 比較 | Editor 追加計測 | 初回 Desktop |
|---|---|---|
| Manager 内配列−個別 Update（全稼働） | 32・128・512 個は両区間とも配列が軽い。1 個は、配信では個別が軽く、LateUpdate まででは保留 | 512 個は配列が軽い。1・32・128 個は保留 |
| 個別停止−早期終了 | 0〜64 個と 8 個交代は両区間とも個別停止が軽い。128 個は、配信では個別停止が軽く、LateUpdate まででは保留 | 全条件で保留 |

### 全稼働と交代

- 全稼働の 1・32・128・512 個は、Editor の両区間とも個別 Update が Manager からの子呼び出しより軽い。512 個の配信は 1532.6 対 3152.2 µs。Desktop は 4 条件とも保留。
- 8 個固定から毎フレーム交代にしたときの増分（LateUpdate まで）は、個別停止 +70.8 µs、Manager 登録 +30.2 µs。

## 読み方の限界

個別停止と全稼働の個別 Update は同じプログラムを使う。Manager 内配列は状態の保存先も変えるため、子呼び出しとの差は呼び出し費用だけを表さない。フレーム全体の CPU 時間や FPS の改善率には換算しない。停止中のイベント受信、同期、Quest、HMD、複数人は測っていない。
