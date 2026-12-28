# Skill の導入・更新・削除

PowerShell 7 で、利用する版のライブラリ checkout から実行する。1 回の操作は 1 Skill。各 Skill は個別にインストールできる。Skill 本文だけを使う場合は Unity、SDK、UnitySkills の起動・導入は不要。

```powershell
$project = 'D:/Worlds/Example'
$name = 'vrchat-world-troubleshooting'
./distribution/scripts/Install-Skill.ps1 -ProjectPath $project -Name $name -WhatIf
./distribution/scripts/Install-Skill.ps1 -ProjectPath $project -Name $name
./distribution/scripts/Install-Skill.ps1 -ProjectPath $project -Name $name -Uninstall
```

導入先は `.agents/skills/<name>/`。新しい Codex セッションで対象プロジェクトを開き、Skill 一覧から名前と読み込み元を確認できる。通常は name と description を基に選択され、明示する場合は `$udonsharp-authoring` のように指定できる。

## 更新とローカル変更

- 採用したい版の checkout から導入コマンドを再実行する。同じ版は書き込みなし。各 Skill の `install-state.json` が管理ファイルの SHA-256（実バイト）を記録する。旧 authoring 台帳 v1 にも対応する。
- 管理対象から外れたファイルは旧 hash と一致するものだけを整理する。初回に同じ相対パス・同じ内容のファイルがあれば管理を引き継ぐ。競合は書き込み前に報告する。手元の変更を取り込むか、置換する意図があれば導入時に `-Force` を指定する。
- 置換・削除前のファイルは `LocalOnly/UdonSharpAuthoringInstall/<id>/` へ相対パス付きで退避する。名前は旧 installer の退避先と共通。台帳は最後に確定し、書き込みエラー時には今回反映したファイルを戻す。端末強制終了時は台帳・退避・対象差分を照合して再実行する。
- 削除は台帳にあるファイルと付随する Editor script の .meta に限る。未知のファイルは残す。削除時は `-Force` でも編集済みの管理ファイルを捨てない。別の版に戻すにはその checkout からもう一度導入する。

## 任意の Editor ツール

authoring 単独 installer は従来どおり core/window と条件に応じた adapter を追加できる。Skill 本体と同じ台帳を使う。Skill のみの更新では導入済み Editor コードの版を維持する。**Editor コードも更新するときは下の入口を使う。**

```powershell
./skills/udonsharp-authoring/scripts/Install-UdonSharpAuthoring.ps1 -ProjectPath $project -SkipUnitySkills
```

Unity 2022.3 以降と、解決済みの統合版 UdonSharp が必要。`-SkipUnitySkills` で core のみ、指定を外すと manifest にある UnitySkills（2.9.1 以降）に adapter を追加する。core のみへの切替は管理対象の adapter と .meta を退避して削除する。既存の他の Editor ファイルは維持する。両入口の `-Uninstall` はその Skill に属する管理済み Editor コードも削除する。[Editor 操作例](../skills/udonsharp-authoring/references/usage.md)

## World Verification

Unity 2022.3 と VPM で解決した Worlds SDK がある場合、正本またはテンプレートのコピーから [検証ツール](../skills/vrchat-world-verification/SKILL.md) を導入する。正本では PowerShell 7 で次の順に実行する。

```powershell
./skills/vrchat-world-verification/scripts/Install-WorldVerification.ps1 -ProjectPath $project -WhatIf
./skills/vrchat-world-verification/scripts/Install-WorldVerification.ps1 -ProjectPath $project
```

テンプレートでは生成時の lock と Skill 全体を照合し、初回だけ install-state.json を作る。通常の Skill 更新は Editor コードを維持する。Editor も更新するときは上記の専用スクリプトを使う。削除時は正本側から -Uninstall を指定する。共通スクリプトは隣の udonsharp-authoring に含まれる。

隔離した新規プロジェクトでの動作確認には distribution/tests/WorldVerificationFixture.cs を Assets/App/Tests/Editor にコピーし、LocalOnly/verification-fixture.enabled を作る。最初に Unity のインポートと SDK の初期設定を済ませる。シーン・ドメイン再読み込みを無効にしたテンプレートの初期設定で Unity を -batchmode -executeMethod App.AppEditor.WorldVerificationFixture.Run で起動する。-quit は付けない。専用シーンを作成し、物理・uGUI と合成クリックを検査する。実クライアントの操作や到達は別に確認する。

終了コードと今回の LocalOnly/verification-fixture.txt、各実行 ID の結果を照合する。新しい Unity プロセスで、初回の手動 Play 相当と途中接続で警告が残ること、ツールが開始した Play で警告が閉じること、以後の Play は通常の Pause メニューになることを検査する。初回の SDK 設定による再コンパイルで「ABORT unexpected script reload」になった場合、進行中の実行がないこととコンパイル結果を確認し、新しい Unity プロセスで再実行する。最終行が PASS fixture の場合だけ正常終了とする。時間切れ・例外・Play 中断の各ケースは意図的に発生させ、期待した終了状態と後始末を検査する。

## 旧 AGENTS.md ブロック

導入・更新・削除・Force の全経路で AGENTS.md を書き換えない。追記オプションも不要と判断した。旧版にある `<!-- udonsharp-authoring:start -->` と `<!-- udonsharp-authoring:end -->` の間にも利用者の追記があり得るため、一律に削除しない。不要なら内容を確認してその範囲だけ手動で整理する。重複、片側だけのマーカー、文字コード、改行形式もそのまま保持する。

## 配布物の確認

[manifest](../distribution/manifest.json) が Skill 名と配置、任意の Editor profile を示す。`python -B distribution/scripts/plan_copy.py --profile none` は配布元を読み、全 Skill と任意の出典添付の正規化 hash、Git commit、dirty 状態を JSON で返す。profile の core / core-with-unityskills は Editor ファイルの一覧も含む。この一覧は版比較用で、プロジェクトごとの更新予定は installer の `-WhatIf` で確認する。出典台帳は [sources.json](sources.json) にある。
