---
created_at: "2026-10-22T01:21:56+09:00"
updated_at: "2026-10-22T02:16:21+09:00"
category: "policy"
---

# 根拠と検証層の扱い

「確認済み」は対象の主張と確認層を伴わせる。ページを読めたことは、そこに書かれた現象を現在のclientで再現したことではない。

| ラベル | 意味 |
|---|---|
| documented | 公式資料でその仕様を確認。読取日と対象範囲を記録 |
| source-inspected | 対象版の実装を静的確認。実行確認とは別 |
| historical-editor-test-record | 原典にある過去のEditor試験記録。今回の再試験ではない |
| local-measurement-record | 原典にローカル実測と証跡がある。今回の再測定ではない |
| user-provided-client-export-record | 利用者提供の実client出力の過去記録。版や条件の未記録部分を推測しない |
| historical-community-note | 旧版の手順・経験を記した資料。現在版での再現保証ではない |
| community-reproduction | 投稿者が条件・コード・観測を提示。現環境での再現は未実施 |
| historical-community-reproduction | 対象版が過去の公開再現報告。修正後の現象の存続は別確認 |
| community-primary-response | 元スレッドの提示コード等への回答。公式仕様の保証と区別 |
| community-report | 症状の報告。原因・現在版・回避策の裏付けは別 |
| user-report | 本依頼で共有された経験。独立した裏付けの有無を明記 |
| project-policy | 個人・projectの採用方針。SDKの必須要件と区別 |
| unverified | 仮説・対処候補。確定手順として実行させない |

referenceのstatusとexecution_layerを分ける。`status: conditional`は内容を条件付きで参照できる意味であり、現在clientで全件動作確認済みという意味ではない。

性能はSDK/U#同梱関係、Unity版、測定日、機器、実行層、workload、計時区間、単位、標本、原典と限界を保持する。未記録は推測で埋めない。Editor proxy・Editor Udon VM・ClientSim・Build & Test・PC Desktop・PC VR・Quest・多人数・長時間・GC指標は別項目にする。

pitfallは適用条件→症状→根拠→安全な確認→対処候補→確認結果を記す。project方針とSDK仕様を区別する。古い不具合や修正予告を、現在も有効な禁止事項へ変えない。投稿数だけで頻度や発生率を断定しない。

公開資料は原則リンクと短い要約に留め、投稿全体・画像・サンプルコードをコピーしない。外部記事の推定アルゴリズムをSDKの正式実装として採用しない。

新規または実質更新するreferenceには最低限 `created_at`, `updated_at`, `status`, `source_ids`, `execution_layer`, `limitations`, `runtime_revalidated`, `evidence_kinds` を置く。初期原文hashはimport-manifestに保ち、意図した文書改訂はimport-revisionsとCHANGELOGに記録する。既存の確認日を今回の再検証日にしない。

`runtime_revalidated: false`は本repoで現在環境の追試をしていない意味。`evidence_kinds`はそのreferenceの根拠の種類、`status: conditional`は条件付き参照可であり、全主張確認済みを意味しない。公式サイト上のコミュニティ投稿も公式保証とはしない。AIの回答は出典発見の手掛かりで、引用先を読めた範囲だけ採用する。
