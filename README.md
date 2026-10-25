# vrchat-agent-library

本人のCodex向けに、VRChat用Skillsと条件付き技術リファレンスの正本を管理するローカルGit repoです。private用途の初期版です。リモート・tag・公開releaseは設定していません。

現在は **0.1.0の初期版（内容レビュー済み・未配布）** です。通常のcopyを版固定して各worldへ配る設計とし、今回は既存world・ユーザーSkills・新規worldテンプレートを変更していません。

| 読みたい内容 | 入口 |
|---|---|
| Canvas UIの制作・監査 | [vrchat-ui-authoring-guidelines](skills/vrchat-ui-authoring-guidelines/SKILL.md) |
| 永続UdonSharp・Editor連携・cache整理 | [udonsharp-authoring](skills/udonsharp-authoring/SKILL.md) |
| Station・時刻・Persistence・同期の落とし穴 | [vrchat-world-troubleshooting](skills/vrchat-world-troubleshooting/SKILL.md) |
| Udon性能の設計判断 | [udon-performance-reference](skills/udon-performance-reference/SKILL.md) |
| 何が確認済みで何が未検証か | [調査一覧](docs/research-backlog.md)、[根拠の扱い](docs/evidence-policy.md) |
| 取り込み元・固定commit・一次資料 | [sources](docs/sources.md)、[機械可読台帳](docs/sources.json) |
| 配布・更新の設計と未実装部分 | [distribution](docs/distribution.md) |
| Skillの担当・参照関係 | [routing](docs/skill-routing.md) |
| 共有対象・ローカル資料・検証方法 | [repository layout](docs/repository-layout.md) |

`skills/`が正本です。人向け索引はここ、保守手順はAGENTS.md、出典管理はdocs/、配布契約はdistribution/に置きます。外部資料の全文やLabsのCSV・Unity資産は複製していません。

保守時は必要なSkillをpath指定で読みます。このrepoを作っただけでは、他worldやユーザー領域へのSkill install・自動検出は完了しません。

Stationの水平入場→傾ける手順は2019年更新の資料で記述を確認しました。現在版の回避効果は未検証です。サーバータイムの周回は外部の再現報告があり、APIの型と差分APIは公式資料で確認しましたが、今回の実client検証は行っていません。確認層の詳細は各referenceにあります。

ライセンス付与は今回行っていません。既存の出典・権利を保持し、外部記事・コードを無断で再配布しない方針です。
