---
created_at: "2026-10-22T01:21:56+09:00"
updated_at: "2026-10-25T13:29:57+09:00"
category: "research"
status: "review-pending"
---

# 調査一覧と保留事項

## 文書/原典で確認できた項目

| 項目 | 確認層 | 配置 |
|---|---|---|
| UI/authoringの初期原本一致と今回の改訂 | 初期hashは固定、意図した改訂は別台帳 | [初期台帳](import-manifest.json)・[改訂台帳](import-revisions.json) |
| Udonのnullチェック3方式 | SDK 3.10.5の生成コード・過去Editor実測。実client未測定 | [T209](../skills/udon-performance-reference/references/null-checks-t209.md) |
| 性能3実験とPersistence記録 | 既存ローカル資料・保存済み測定記録 | [performance](../skills/udon-performance-reference/SKILL.md)・[Persistence](../skills/vrchat-world-troubleshooting/references/playerobject-persistence.md) |
| 過去のStation水平入場手順 | 2019更新メモの記述確認。現在版未追試 | [Station](../skills/vrchat-world-troubleshooting/references/station-rotation.md) |
| DataListの安全な取得 | 公式APIの型/添字チェック手段。独自runtimeでの停止は未再現 | [Data Lists](https://creators.vrchat.com/worlds/udon/data-containers/data-lists/) |
| 時刻APIの型と差分関数 | 公式API資料 | [server-time-wraparound](../skills/vrchat-world-troubleshooting/references/server-time-wraparound.md) |
| server time周回 | 外部の観測コード/報告。今回の実行確認なし | [server-time-wraparound](../skills/vrchat-world-troubleshooting/references/server-time-wraparound.md) |
| late joinのイベント非再生、callbackの適用時点 | 公式資料 | [networking-lifecycle](../skills/vrchat-world-troubleshooting/references/networking-lifecycle.md) |
| serializationとeventの到着順 | 元コードに対する公開回答 | [networking-lifecycle](../skills/vrchat-world-troubleshooting/references/networking-lifecycle.md) |

## 現在版の再現/回避策を確認していない項目

| ID | 項目 | 次の確認 |
|---|---|---|
| NULL-CLIENT | T209の型・破棄済み入力を実clientへ適用する場合 | 保護ヒープでの結果・例外有無を先に確認し、必要なら同じworkloadで再測定。System.Object / VRCPlayerApi / proxy型へ順位を転用しない |
| STATION-TILT | X/Z傾斜と水平入場の現在版での効果（過去資料あり） | Station/Enter/親の回転と修正時点を分け、実client/VR/remoteで対照比較 |
| TIME-WRAP | 現SDK/clientの周回境界と差分API | 正負の境界、起点共有、長時間範囲。外部記事の推定値をcopyしない |
| NET-EARLY | Start/OnEnable前の同期callback | build1539/1544の報告を現在clientで再現できるか |
| NET-START | Start時送信の古い回帰 | 修正履歴と現在最小再現。固定1frame待ちの常設化は保留 |
| ARRAY-NULL | string同期配列のnull要素 | 原投稿は提案のみ。[原投稿](https://ask.vrchat.com/t/is-array-cannot-be-synced/22863)のコード表記崩れ/解決未確認につき確定手順へ採用しない |

調査は公式資料、VRChat Feedbackの原投稿、投稿者自身の観測記事、Askの元スレッドを使用。検索で見つかっただけのページは採用しない。初期調査では水平化の直接資料が未発見だったが、補足会話で提供されたURLから2019年更新メモの手順を今回確認した。現在clientでの独立した追試資料は未確認。関連するY回転/Tracking Control報告は同一原因にまとめていない。

今回の範囲はsource調査と内容作成。候補の実験を自動実行しない。調査候補を全worldの禁止事項や更新義務にしない。
