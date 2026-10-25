# Skillの担当と組み合わせ

同じ説明を複数Skillへ転記せず、下表の担当を正本にする。1つの依頼で複数の担当にまたがる場合だけ追加で読む。

| 依頼 | 主担当 | 追加で読む条件 |
|---|---|---|
| Canvas/Selectable/ScrollRectの制作・監査 | [UI](../skills/vrchat-ui-authoring-guidelines/SKILL.md) | 永続UdonSharp設定・Editor工具も変更する場合にauthoring |
| 永続C#値・backing・cache・Prefab同期metadata | [authoring](../skills/udonsharp-authoring/SKILL.md) | clientの復元・network症状はtroubleshooting |
| Station/負の時刻/restore/late joinの切り分け | [troubleshooting](../skills/vrchat-world-troubleshooting/SKILL.md) | authoring変更が必要ならauthoring、Canvas設定ならUI |
| 呼び出し境界・共有参照・Dictionary・null判定の費用比較 | [performance](../skills/udon-performance-reference/SKILL.md) | 同期/保存の正しさはtroubleshooting、Editor変更はauthoring |
| 通常のruntimeゲーム処理 | 対象projectのruntime手順 | 上記の問題が発生する場合だけ該当Skill |

初期化・同期・副作用に関する短い注意は担当間の接点として残す。具体手順や測定表は各担当referenceに集約する。共有参照は同一client内の機構でありnetwork同期の代替ではない。

現在のmanifestは4つを同じskillsディレクトリ直下へまとめて配る想定で、Skill間リンクはその配置を前提とする。単独Skillのみ取り出す場合は兄弟リンクの依存を満たす必要があり、既存authoring単独installerはこのbundle契約を満たさない。今回copyは実施しない。
