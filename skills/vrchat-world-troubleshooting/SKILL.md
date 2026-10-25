---
name: vrchat-world-troubleshooting
description: Diagnose VRChat world-specific station pose, server-time, persistence and synchronization pitfalls from symptoms and evidence. Use for tilted stations, negative or wrapped server time, lost restored values, late-join initialization or event/state ordering failures. Complements the project's runtime and SDK skills; not a general trigger for all Udon coding or performance work.
---

# VRChat world troubleshooting

対象projectの規約、今回の依頼範囲、対象の症状・発生時点を読み、通常の手順から進める。既存の差分とUnityの未保存状態を保護する。

| 症状・判断 | 読むreference |
|---|---|
| 傾斜Stationで姿勢が崩れる・傾斜座席を作る | [水平入場と復元](references/station-rotation.md) |
| 負のserver time、差分、期限・日付 | [時刻方式](references/server-time-wraparound.md) |
| PlayerObjectの保存・復元・保存形式変更 | [Persistence](references/playerobject-persistence.md) |
| Start前callback、初期送信、途中参加、string配列 | [同期と初期化](references/networking-lifecycle.md) |
| 試作と恒久対処の判断、固定待ち、依頼範囲 | [作業判断](references/working-policy.md) |

選んだ方式と例外を明示して実装または調査を進める。資料の根拠ラベルだけで、依頼された試作や検証を止めない。固定待ちは完了event／状態判定を優先し、採用手順や局所的な比較条件として使う場合は起点・終了・中断時の復旧を持たせる。

完了条件は対象referenceと今回の成果に合わせる。通常変更はcompileと局所確認、症状修正はその再現条件での改善、性能改善は同条件の前後比較を使う。実施した確認を簡潔に報告し、依頼にない機種・環境の定型チェックを増やさない。

## 他Skillへの引継ぎ

保存値・cache・Prefab同期設定・Editor工具は [udonsharp-authoring](../udonsharp-authoring/SKILL.md)、Canvas設定は [UI guidelines](../vrchat-ui-authoring-guidelines/SKILL.md)、費用比較は [performance reference](../udon-performance-reference/SKILL.md) を必要時に使う。runtime実装は対象projectの手順に従う。診断だけでinstaller・cleanup・他worldの更新を開始しない。
