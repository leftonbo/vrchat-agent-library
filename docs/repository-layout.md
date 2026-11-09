# 共有対象とローカル資料

0.1.0は内容レビュー済みのローカル初期版。Gitに保存するのは再利用・保守・検証に必要な内容とする。導入・更新・削除は Skill ごとに実行する。[配布手順](distribution.md)を参照。

| 配置 | 扱い | 内容 |
|---|---|---|
| `skills/` | 共有 | 4 Skillの正本、references、Editorコードひな形、単独installer、再利用するテスト |
| `docs/` | 共有 | 採用方針・調査条件・担当表、出典、初期取り込みhashと改訂台帳 |
| `docs/evidence/` | 共有・保守用 | Skill利用側から集約した測定・調査の履歴と根拠metadata |
| `distribution/` | 共有 | 単体導入の入口、配置 manifest、読み取り専用 plan、静的検査と回帰テスト |
| `LocalOnly/reviews/` | Git対象外 | 初期取り込み・内容レビューの作業報告。2026-10-22の旧報告を保持 |
| `LocalOnly/validation/` | Git対象外 | 日時・実行環境に依存する検証出力 |
| `LocalOnly/import-audits/` | Git対象外 | 他worldやテンプレートのcopy間比較記録 |
| `work/` | Git対象外 | 下書き・一時スクリプト・backup等 |

`LocalOnly/` は任意のローカル資料で、cloneには含まれない。Skillsと共有docsから参照必須にしない。原典の固定commit・hashを記した `sources.json`、`import-manifest.json`、`import-revisions.json` は共有の再現性に必要なのでGit対象に残す。C#テストとinstallerも再利用するソースであり、実行結果・一時fixtureとは区別する。

`.gitignore` はローカル資料、Python/tool cache、仮想環境、個人のEditor設定、環境変数ファイル、インストール状態、ログ・backupを除外する。`.gitattributes` はテキストをLFに正規化し、画像・PDF・archiveはbinaryとして扱う。Unity project用の生成フォルダやSmart Merge設定は、この資料repoには追加しない。

## 静的検証

PythonとPyYAMLを使い、repo rootから実行する。Skill frontmatterの検証は保守環境のskill-creatorのquick_validate.pyを各Skillへ適用する。

```powershell
python -X utf8 -B distribution/scripts/verify_library.py
python -X utf8 -B -m unittest discover -s distribution/tests -v
python -X utf8 -B skills/udonsharp-authoring/tests/test_source_scan.py
python -X utf8 -B distribution/scripts/plan_copy.py --profile core
./skills/udonsharp-authoring/tests/Test-Installer.ps1 -TestProjectPath (Join-Path $env:TEMP ([guid]::NewGuid()))
./distribution/tests/Test-SkillLifecycle.ps1
```

検査結果を保存する場合は `LocalOnly/validation/` に置く。validatorとそのテストfixtureのコピーはローカル資料・作業フォルダを対象外にする。共有対象だけをcloneした状態でも検査できるように保つ。

これらはファイル構造・hash・metadata・参照・配布planの検証。過去の測定環境・確認範囲はdocs/evidenceとsources台帳に保持し、利用側referenceには手順と適用条件を置く。
