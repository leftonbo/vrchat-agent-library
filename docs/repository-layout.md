# 共有対象とローカル資料

0.1.0は内容レビュー済みのローカル初期版。Gitに保存するのは再利用・保守・検証に必要な内容とする。既存worldへの配布は別作業で、現在は読み取り専用planのみ。

| 配置 | 扱い | 内容 |
|---|---|---|
| `skills/` | 共有 | 4 Skillの正本、references、Editorコードひな形、単独installer、再利用するテスト |
| `docs/` | 共有 | 方針・調査一覧・担当表、出典、初期取り込みhashと意図した改訂の台帳 |
| `distribution/` | 共有 | 配置契約・台帳ひな形、読み取り専用plan、静的検査と回帰テスト |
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
```

検査結果を保存する場合は `LocalOnly/validation/` に置く。validatorとそのテストfixtureのコピーはローカル資料・作業フォルダを対象外にする。共有対象だけをcloneした状態でも検査できるように保つ。

これらはファイル構造・hash・metadata・参照・配布planの検証。Unity import/C#・U# compile、Editor/ClientSim、実client/HMD/Quest、多人数・長時間、実copy/update/rollback、Codex実triggerの確認とは別。Stationや時刻等の未検証事項は各referenceと調査一覧に保持する。
