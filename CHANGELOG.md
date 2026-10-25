# Changes

## Unreleased

- 承認された17項目を通常・例外・完了条件へ具体化。Stationの復元2frame・失敗復旧1秒等の設計値を明示し、UI監査と修正、SDK版差の確認範囲を整理。
- Skill利用側の実機未検証等の反復注記と測定履歴をdocs/evidenceへ集約。元commit・hash・metadataをsources台帳に保持し、利用側referenceの検証契約を軽量化。

- MassiveMedalPusherのUI Skillを固定commitで照合し、共通repoに既存収録済みであることと両版の差分を出典台帳に記録。重複取り込み・上書き・world配布は行わない。

- T209の固定commitを根拠に、型・有効性の意味を優先したnullチェックの選択指針を追加。生成命令数、過去Editor実測、未測定の実clientを区別し、IsValidから暗黙boolへの一括置換は推奨しない。

## 0.1.0 — initial local version (2026-10-25)

- レビュー済みの4 Skill・出典台帳・配布設計を初期版として採用し、ローカル初期commitを作成。
- 旧レビュー報告・検証出力・copy比較記録をLocalOnlyへ整理し、Git対象外にする。再利用するテスト・原典hash台帳は共有対象に保持。
- gitignoreをローカル資料・個人設定・cache・ログ等へ拡充。gitattributesでテキストLFとbinaryの扱いを明示。
- 共有cloneでローカル資料なしに検査できるように調整。既存worldの更新、Unity操作、tag、remote作成、pushは行わない。

以下は初期版を準備した際の履歴。

## Unreleased — 0.1.0 initial import draft

- UIガイド1ファイルとudonsharp-authoring 13ファイルを内容変更なしで取り込み。
- TonboUdonLabsの性能3件・PlayerObject Persistence 1件を原典とする条件付き要約を追加。
- Stationの傾斜、サーバータイム、同期・初期化のコミュニティ調査を確認層別に整理。
- 固定版copyのmanifest、台帳ひな形、読み取り専用の配布対象プレビューと静的検査を追加。
- worldへの配布、Unity操作、commit、tag、push、remote設定は未実施。

## Unreleased — initial content review (2026-10-22)

- 4 Skillに条件付きの担当案内と兄弟Skillリンクを追加。UIの意図したカスタムMaterialを保持し、方針と公式仕様・検証層を区別。
- authoringの過去SDK/Editor検証を明示し、adapter未導入時のcore手順と単独installerの範囲を補足。
- Stationの2019年メモを直接確認して過去資料の裏付けを追加。現在版・IK原因・固定2frame・network同期は未検証。
- Labs要約へ固定snapshotと測定日・未追試ラベルを補い、DataListの資料確認とruntime未再現を分離。
- 初期hashを保存した改訂台帳、YAML source ID・reference参照漏れ・改訂整合の静的検査を追加。world配布・Unity操作・commit/pushは未実施。
