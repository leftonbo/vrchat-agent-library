# vrchat-agent-library

Unity / VRChat Worlds SDK / UdonSharp を使うワールド開発向けの Codex Skills と、任意の Editor ツールを管理するリポジトリです。

| 作業 | Skill |
|---|---|
| Scene・Prefab に UdonSharp コンポーネントを追加し、設定値や参照を編集する | [udonsharp-authoring](skills/udonsharp-authoring/SKILL.md) |
| ワールド空間の Canvas を作り、指せない・押せない・移動時にスクロールする問題を調べる | [vrchat-ui-authoring-guidelines](skills/vrchat-ui-authoring-guidelines/SKILL.md) |
| 座席への入場、サーバー時計、保存値の復元、途中参加の同期を調べる | [vrchat-world-troubleshooting](skills/vrchat-world-troubleshooting/SKILL.md) |
| Udon の CPU 負荷を呼び出し回数・共有データ・参照判定から比較する | [udon-performance-reference](skills/udon-performance-reference/SKILL.md) |

## プロジェクトに導入する

PowerShell 7 で、この checkout から必要な Skill を指定します。

```powershell
./distribution/scripts/Install-Skill.ps1 -ProjectPath 'D:/Worlds/Example' -Name udonsharp-authoring
```

同じコマンドで更新し、`-WhatIf` でプレビュー、`-Uninstall` で削除できます。通常の導入先はプロジェクトの `.agents/skills/` です。AGENTS.md の自動追記はありません。Editor ツールを使う場合の導入条件と旧版の扱いは [配布手順](docs/distribution.md) を参照してください。

## 保守と根拠

正本は `skills/` にあります。各 Skill の判断例は [発動・非発動シナリオ](docs/skill-routing.md)、SDK 仕様と過去の計測の出典は [出典一覧](docs/sources.md) と [根拠資料](docs/evidence/index.md)、テストコマンドは [構成と検証](docs/repository-layout.md) にあります。
