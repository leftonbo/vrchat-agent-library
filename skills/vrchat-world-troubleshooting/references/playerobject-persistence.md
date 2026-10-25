---
created_at: "2026-10-22T01:21:56+09:00"
updated_at: "2026-10-22T02:16:21+09:00"
status: "conditional"
measured_at: "2026-10-01T21:21:00+09:00"
runtime_revalidated: false
evidence_kinds: ["user-provided-client-export-record"]
source_ids: ["LAB-PERSISTENCE"]
execution_layer: "historical-user-provided-vrchat-client-export"
limitations: ["Client version and platform unrecorded", "No universal field limit established", "No current runtime retest"]
---

# PlayerObject Persistenceの保存・復元観測

## 原典と適用条件

原典固定snapshot: VRCWorld-TonboUdonLabs `dd1a4ed2fe1f593a328b10d15b73d5e42ed1a337`。以下は提供済みexportの記録で、本repoでの再試験ではない。

TonboUdonLabs `Documents/Reports/2026-10-01-playerobject-persistence.md` と現行showcase内の実client結果。原典固定commitとhashはsource ID LAB-PERSISTENCE。Unity 2022.3.22f1 / SDK 3.10.5。利用者提供の2026-10-01 21:21 JSTのRejoin後exportで、client版・platform・人数・退出前待機時間は未記録。

## 原典にある観測

200ケース中146が全値保持、54が全値既定値。固定長18型で境界を観測したが、値幅から得た式は今回の観測との一致であり内部保存形式の証明ではない。string/VRCUrl/JSONとint[]/long[]は配置した範囲で保持され、上限を発見した結果ではない。

使用量APIはPlayerObject全体の値で、ケース別費用でもクラウド保存完了通知でもない。int[]等の1フィールド内要素数と、配列フィールド数の上限を混同しない。

## 利用時の確認

復元されない値について、型、同期フィールド構成、1フィールド対照、退出/再入室、送信と保存の観測を分ける。OnPostSerialization成功や更新待ちFalseだけでクラウド保存済みとしない。Editor/ClientSimの値を実client保持の結果へ混ぜない。

安全策として配列化を検討する場合も、参照・型・既存保存データの移行と実client roundtripを別に確認する。観測だけから全worldへ「変数は最大N個」「必ず配列にすれば安全」という規約を作らない。

## 履歴と未確認

現在の200ケースの原典と`Documents/Archived/`の旧構成は区別する。旧メニュー操作は現在の手順として転載しない。今回は既存記録の取り込みで、TSV再解析・クラウド再試験・現在client再現は行っていない。
