---
name: vrchat-world-troubleshooting
description: Diagnose VRChat world-specific station pose, server-time, persistence and synchronization pitfalls from symptoms and evidence. Use for tilted stations, negative or wrapped server time, lost restored values, late-join initialization or event/state ordering failures. Complements the project's runtime and SDK skills; not a general trigger for all Udon coding or performance work.
---

# VRChat world troubleshooting

対象projectのAGENTSと固有仕様を読み、症状・SDK/Unity/client版・platform・owner/late join・発生時点を確認する。今回のユーザー依頼と作業範囲を優先する。

症状に合うreferenceだけ読む。

| 症状・問い | reference | 根拠の範囲 |
|---|---|---|
| 傾いたStationで姿勢が崩れる | [Station rotation](references/station-rotation.md) | 水平入場の過去資料と関連報告。現在版での回避効果は未検証 |
| server timeが負値・巻き戻りになる | [Server time](references/server-time-wraparound.md) | 公式APIの型・差分API、外部再現報告。現在の実client未確認 |
| PlayerObjectの値が再入室後に消える | [Persistence](references/playerobject-persistence.md) | Labsの条件付き実測記録 |
| 途中参加・初期化順・同期値とイベントが合わない | [Networking lifecycle](references/networking-lifecycle.md) | 公式仕様、原投稿の再現報告、古い版の不具合を区別 |

referenceの確定情報と未検証の対処候補を分けて説明する。関連報告を同一原因と断定しない。観測のない「いつでも直る」変更、固定フレーム待ち、一括属性置換を追加しない。

調査から変更へ進む場合は、必要なruntime/authoring Skillと対象projectの正規手段を使う。Unityの未保存状態や既存差分を保護し、実行層を選ぶ。Stationの姿勢や独立clientの同期を静的確認・ClientSimだけで検証済みにしない。

回答は、観測、根拠、成立条件、安全な次の確認、未確認事項を簡潔に示す。既存worldへの変更は、その依頼の範囲で別途判断する。

## 他Skillへの引継ぎ

保存値・cache・Prefab同期設定・Editor工具の変更は [udonsharp-authoring](../udonsharp-authoring/SKILL.md) の担当。Canvas入力/描画の設定は [UI guidelines](../vrchat-ui-authoring-guidelines/SKILL.md)、呼び出し費用の比較は [performance reference](../udon-performance-reference/SKILL.md) を必要時だけ読む。runtime実装は対象projectの既存手順を使い、診断だけでinstallerやcleanupを起動しない。
