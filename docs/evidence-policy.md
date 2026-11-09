---
created_at: "2026-10-22T01:21:56+09:00"
updated_at: "2026-10-25T14:27:43+09:00"
category: "policy"
---

# 根拠資料と利用手順の役割

利用側のSkills/referencesには通常の選択・例外条件・完了条件を書く。根拠の強さや過去の作業範囲を停止条件にせず、現在の依頼に従う。[採用決定](guidance-decisions.md)を正本にする。

実機未検証、再測定未実施、未測定環境の列挙、runtime_revalidatedやstatus/limitations等の根拠metadataは、[根拠資料](evidence/index.md)とsources.jsonに集約する。Skill利用時や通常の回答に定型的な未実施一覧を要求しない。実施した確認と、依頼上必須で実行できなかった確認だけを具体的に報告する。

## 保守用の根拠ラベル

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
| unverified | 裏付けが揃っていない根拠。作業の可否や権限は表さない |

これらは根拠の分類であり、実装・試作・検証の許可を与えたり禁止したりするものではない。ユーザーが承認した設計値と、公式仕様や測定結果を分ける。Stationの2frame・1秒は過去の回避案を比較するときの設計値であり、着座処理完了を保証するAPI値ではない。

測定日、SDK/Unity、実行層、workload、機器、計時範囲、標本、原典hashと限界を保持し、記録のない値を補わない。Editor/Udon VM/ClientSimとPC client/HMD/Quest等を混同せず、測っていない効果やwhole-world FPS改善率を作らない。統計値を引用する場合はその対象条件を伴わせる。

## referenceと台帳の保守

- 利用側referenceのmetadataはcreated_at、updated_at、source_ids。手順に必要な適用条件は本文に書く。
- 過去の9 referenceは本文・metadataをそのままdocs/evidenceへ保存。sources.jsonのreference_evidenceに元commit・hash・metadata・対応する利用側pathを記録する。
- 過去記録を変更して新しい測定結果にしない。新しい測定は別記録として追加する。
- 初期import-manifestは変更せず、意図した変更はimport-revisionsとCHANGELOGに記録する。
- 公開資料はリンクと短い要約に留め、外部コード・画像・記事全文を再配布しない。
