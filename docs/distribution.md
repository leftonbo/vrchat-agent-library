---
created_at: "2026-10-22T01:21:56+09:00"
updated_at: "2026-10-22T02:16:21+09:00"
category: "distribution"
status: "draft-not-deployed"
---

# 版固定copyの配布契約

## 現在の実装範囲

4つのSkills、配置manifest、台帳ひな形、読み取り専用planと静的検査を用意した。汎用のcopy/update/rollbackコマンドは今回実装・実行していない。既存のauthoring installerコードは原文のまま保存されているが、今回実worldでは起動していない。単独installerは共通bundleのlockや兄弟Skillを管理しないため、library全体の配布完了とは扱わない。

```powershell
python -B distribution/scripts/plan_copy.py --profile core
python -B distribution/scripts/verify_library.py
```

planはsource側だけを読み、相対targetとhashをJSONで出力する。保存先worldの引数やcopy機能はない。初期commit後はsource_commitにHEADが入る。manifestはinitial-unreleasedのため、cleanでもreleasable=falseのままで、0.1.0のtag・公開releaseや配布を意味しない。commit前やGit外のコピーではsource_commit=nullとなる。

## 採用後に実装・確認する更新規則

1. 承認されたcommit/releaseをsourceとして固定。worldの既存台帳、全管理対象、project固有補足を読み、追加/変更/削除と競合を表示する。
2. 初回既存ファイルは一致すれば引継ぎ、異なれば停止。hashのtext正規化はCRLF→LFだけで、内容変更を隠す空白除去等はしない。
3. 既存Editorコードの変更があるreleaseでは文書だけ更新して版一致としない。SDK/UnitySkills依存、core/adapter profileを確認する。世界の既存GUIDを保持する。
4. 更新前backupと対象一覧を残し、全操作成功後に台帳を確定。失敗時は今回触れた管理対象だけを戻す。未知ファイルやユーザー差分を削除しない。
5. 配布済みSkillの参考資料は同梱し、docs/sources.jsonから出典情報を`.agents/vrchat-library-sources.json`へ添付。Labs本体なしでも要約と確認層を読める。
6. authoringの既存install-state.jsonは当初内部台帳として維持し、新しい共通台帳との不一致は停止理由にする。二重台帳の整合と復旧は配布実装時の検証対象。

## 消費先と境界

- HotPlateは既存core、Itagashiは既存adapterを含む状態を確認してから移行する。共通化だけを理由にSDK/packageを更新しない。
- ユーザー領域と新規worldセットアップテンプレートも将来の配布先。前者は同名Skill重複、後者は同梱版固定を整理する。今は変更しない。
- manifestのprofile noneはSkills/資料（非実行のEditorコードひな形・installerも含む）だけ、coreは2 Editorスクリプト、core-with-unityskillsは3つ。adapterには既存installerが要求するUnitySkills 2.9.1+等の確認が必要。
- Shared libraryは自動発見される`.agents/skills`へinstallしていない。rootのskills/は原本置き場。同名Skillのoverride/mergeに依存しない。
- commitはユーザーが依頼した範囲で目的別に作成する。push、remote作成、tag、App project登録、world配布はそれぞれの依頼範囲で判断する。

静的検査verify_library.pyはPythonとPyYAMLを使う。plan_copy.py自体は標準ライブラリだけで動く。4 Skillの兄弟リンクとsource台帳を含めて確認し、単独copyで参照先を欠落させない。

## 利用手順と根拠の配布

skills/には利用手順を置き、docs/evidenceの過去記録をSkill本文として配らない。sources.jsonのreference_evidenceには元の実行層・測定日・限界・hashを保持し、既存のprovenance_exportで出典情報として添付する。実機未検証等の注記を利用側referenceのmetadataとして再導入しない。
