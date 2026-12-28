# Changes

## Unreleased — 2026-12-28

- udon-performance-reference に、多数の Udon の毎フレーム更新（T486）と文字列の連結（T228）の選択指針を追加。保存済みの生データを再集計し、選択例・例外・確認条件を本文に、測定条件と未確認の範囲を docs/evidence に分けた。Editor で得た稼働数の境目は、実クライアントの基準値として扱わない。

## Unreleased — World verification

- World Verification の ClientSim 実行管理と Canvas 検査を追加。UI の確認手順から検査を案内し、生成直後のコピーからの初回導入でファイルの一致を確認する。
- 検証ツールが開始した Play で、ClientSim の初回警告を受諾してからシナリオを実行する。途中接続と受諾済みの Play を検証し、同じ Editor 内で受諾状態を共有する影響を手順に記載する。

## Unreleased — 2026-11-09

- T209 の保存済み生データを再集計し、測定した Unity オブジェクト型で同じ存在判定を行う場合に、暗黙 bool と `Utilities.IsValid` を `!= null` より優先する理由を [null 判定の指針](skills/udon-performance-reference/references/null-checks-t209.md) に戻した。

- 各 Skill を個別に発見・導入できるようにし、使用例と対象外の対照例を追加。固定値の回避策、性能比較、UI 入力の設定を適用条件のある手順へ変更した。
- UdonSharp の標準追加 API と proxy 編集を通常の入口にした。SDK 3.10.6 の実装と移行資料に基づき、5 つの同期属性と独自 Add/Apply の制約を分けた。新規 RPC 専用には Manual を推奨し、既存 NoVariableSync の扱い、ObjectSync 同居時の判断、Prefab の保存値の確認を明示した。UI は移動時の誤スクロールを避ける感度 0 を基本とし、ホイールが必要な場合の確認条件を追加。Editor ソーススキャンは存在しない入力を失敗として報告する。
- PowerShell の共通ファイル管理で単体導入・更新・削除、旧 v1 台帳、差分退避を扱う。AGENTS.md の自動追記・置換を廃止し、既存ブロックは手動整理とした。未採用の共通 lock と project guidance ひな形を廃止した。
- authoring/UI の改訂内容は [import-revisions.json](docs/import-revisions.json) に記録。初期取り込み hash と過去の測定記録を保持。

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
