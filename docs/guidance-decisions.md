# 採用した17項目の指示

2026-10-25にユーザーが確認用案v1を承認。通常の選択・例外条件・完了条件を各担当へ反映した。測定の再実行やworldへの配布とは別の、共通libraryの手順採用である。

| ID | 論点 | 正本 |
|---|---|---|
| A01 | 新規nullチェックの既定形 | [担当文書](../skills/udon-performance-reference/references/null-checks-t209.md) |
| A02 | 既存の != null を変更する条件 | [担当文書](../skills/udon-performance-reference/references/null-checks-t209.md) |
| A03 | nullチェック採用時の確認範囲 | [担当文書](../skills/udon-performance-reference/references/null-checks-t209.md) |
| A04 | Station水平入場の位置付け | [担当文書](../skills/vrchat-world-troubleshooting/references/station-rotation.md) |
| A05 | Stationの具体的な既定手順 | [担当文書](../skills/vrchat-world-troubleshooting/references/station-rotation.md) |
| A06 | サーバー時刻差分API | [担当文書](../skills/vrchat-world-troubleshooting/references/server-time-wraparound.md) |
| A07 | 単位・長期用途の選択 | [担当文書](../skills/vrchat-world-troubleshooting/references/server-time-wraparound.md) |
| A08 | Start前callback | [担当文書](../skills/vrchat-world-troubleshooting/references/networking-lifecycle.md) |
| A09 | Start中のRequestSerialization | [担当文書](../skills/vrchat-world-troubleshooting/references/networking-lifecycle.md) |
| A10 | string同期配列のnull要素 | [担当文書](../skills/vrchat-world-troubleshooting/references/networking-lifecycle.md) |
| A11 | Persistenceの配列化 | [担当文書](../skills/vrchat-world-troubleshooting/references/playerobject-persistence.md) |
| A12 | 性能最適化の採否 | [担当文書](../skills/udon-performance-reference/references/member-access.md) |
| B01 | 根拠ラベルと実行判断を分離 | [担当文書](../skills/vrchat-world-troubleshooting/references/working-policy.md) |
| B02 | 固定待ちの扱い | [担当文書](../skills/vrchat-world-troubleshooting/references/working-policy.md) |
| B03 | 過去の作業範囲と現在の指示 | [担当文書](../skills/vrchat-world-troubleshooting/references/working-policy.md) |
| C01 | UI監査と修正 | [担当文書](../skills/vrchat-ui-authoring-guidelines/SKILL.md) |
| C02 | SDK版が違う場合 | [担当文書](../skills/udonsharp-authoring/SKILL.md) |

実機未検証等の反復注記は利用側から外し、[根拠資料](evidence/index.md)へ集約。consumerのreferencesには選択と作業条件を置き、metadataによる一律の停止指示を置かない。Stationの2frame・復旧期限1秒は調整可能な設計値として扱う。
