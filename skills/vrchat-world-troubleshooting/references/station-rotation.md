---
created_at: "2026-10-22T01:21:56+09:00"
updated_at: "2026-10-22T02:16:21+09:00"
status: "conditional"
runtime_revalidated: false
evidence_kinds: ["user-report", "historical-community-note", "community-reproduction", "community-report"]
source_ids: ["USER-STATION", "WEB-STATION", "WEB-STATION-TWIST", "WEB-STATION-POSE", "WEB-STATION-LEGACY", "WEB-STATION-REDESIGN", "CHAT-STATION"]
execution_layer: "documents-and-community-reports-only"
limitations: ["Historical workaround is documented, but current client effectiveness is unverified", "No Unity/client/HMD test"]
---

# Stationの傾斜と姿勢異常

## 症状と適用条件

ユーザー報告: VRCStationをY回転以外で傾けて使うとアバター姿勢が崩れ、座る瞬間に傾きを修正すると回避できる。SDK/client版・tracking方式・Station本体かEnter Transformか・修正を保持する時間は未記録。

## 過去の水平入場手順を記した資料

[VRChat 技術メモ帳: VRC_Station](https://vrcworld.wiki.fc2.com/wiki/VRC_Station)（WEB-STATION-LEGACY、ページ表示の最終更新2019-09-02）の「アバターを傾けるのに使える」は、水平なStationで入場を済ませ、その後に傾ける方法を紹介する。Enter位置にはワールドに対する回転ゼロという条件が付いている。これはYを含むゼロ回転の記述であり、Yを残した水平化でも同じ効果と検証された資料ではない。

このメモは最初から傾いた入場で姿勢・視点が崩れる例にも触れる。旧SDK時代の記録なので、現在のUdonSharpコードや全tracking方式への保証にはしない。参照された元投稿・動画は今回未確認。水平入場を有力なA/B候補にできるが、現在版での回避効果は未検証。資料の存在確認と動作確認を区別する。

## 関連報告と補足会話の扱い

[Create a new version of VRCStation](https://feedback.vrchat.com/feature-requests/p/create-a-new-version-of-vrcstation)（WEB-STATION-REDESIGN）の要望本文は2024-04-03、直立していない座席への言及・Animator等による回避経験のコメントは2026-03-11。公式運営の仕様保証ではなく投稿者の報告であり、上の具体手順の追試ではない。

補足会話「VRC Station姿勢崩れ調査」（CHAT-STATION）はツール取得・ブラウザ表示とも回答本文を取得できず、利用者が本文を提供した。その本文を出典候補の手掛かりとし、上の2ページを今回直接読んだ。会話の「IK初期化が原因」という解釈、`OnStationEntered`後2frame待つ例、Yaw維持・回転の戻し方は現在clientの検証結果として採用しない。

## 公式資料・他の症状との区別

- [公式Station資料](https://creators.vrchat.com/worlds/components/vrc_station/)を確認したが、今回の着座時水平化を保証する記述は見つからなかった。
- [Shiro Kの移動Station報告](https://feedback.vrchat.com/bug-reports/p/lower-upper-body-twists-in-moving-stations-for-desktop)はDesktopでY回転時にも上半身/下半身が捻れるという再現手順を示す。今回のX/Z傾斜と同じ原因とは確認できない。
- [同投稿者の着座姿勢報告](https://feedback.vrchat.com/vrchat-ik-20/p/wrong-behavior-in-desktop-when-entering-upright-in-stations)は、立位/しゃがみ、向き、Tracking Controlで結果が変わる条件を示す。水平化による回避策の独立検証ではない。

過去の水平入場手順と関連する公開報告の記述を確認済み。現在版での再現性、具体的な回転対象・待機時間・同期方式は未検証である。

## 安全な切り分けと対処候補

対象依頼で実client検証を行う際、水平な対照とX/Zを傾けた条件を比べる。Station/Enter Transform/親のworld回転、立位/しゃがみ、avatar、Desktop/VR/FBT、Seated、controllerとclient版を記録する。localEulerAnglesのX/Z=0だけで親由来の傾斜が消えたと判断しない。

過去資料を踏まえ、まずStation/Enterのworld回転ゼロで入場→着座後に傾ける条件と、初期から傾ける条件を比較する。Yawを維持した水平化、着座前・OnStationEntered後・保持時間は別条件にする。身体を傾ける演出、vehicleの回転、他乗員への影響、local/remoteの違いを確認する。確定手順として「必ず1フレーム水平化」や「座ったら元に戻す」を実装しない。

## 再検証

独立した最小再現と回避策のA/B、実client/HMDでの確認が必要。今回Unity・client操作は未実施。古い/関連する報告を根拠に全Stationの傾斜を禁止しない。
