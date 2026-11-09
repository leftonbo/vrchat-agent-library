# Skill 選択の回帰シナリオ

対象プロジェクトで名前を指定せずに左の依頼を試し、読み込んだ Skill のパスと回答・操作を確認する。右の対照例はこの 4 Skill の対象外。名称一覧の検出と、モデルが実際に本文を選んだことは別に記録する。

| Skill | 発動を期待する依頼 | 回答・操作で見ること | 対照例 |
|---|---|---|---|
| [udonsharp-authoring](../skills/udonsharp-authoring/SKILL.md) | ワールドの扉 Prefab variant の参照を Undo 付き Editor ツールで変更したい | 標準 SDK と SerializedProperty が使え、variant の override と再読込を確認する | Udon のローカル効果音を鳴らしたい |
| [vrchat-ui-authoring-guidelines](../skills/vrchat-ui-authoring-guidelines/SKILL.md) | VRChat のスクロールパネルを監査したい。ホイールは必要 | ホイールに必要な非ゼロ感度と、パネルを指したまま移動したときの誤スクロールを両方確認する | Unity の IMGUI ウィンドウにボタンを追加したい |
| [vrchat-world-troubleshooting](../skills/vrchat-world-troubleshooting/SKILL.md) | 再入室したプレイヤーだけ保存値が戻る | 復元対象、owner、OnPlayerRestored より前の書き込みを追う | 平らな椅子の色を変えたい |
| [udon-performance-reference](../skills/udon-performance-reference/SKILL.md) | 毎フレーム外部 Udon の getter を千回呼ぶ処理を比較したい | 準備・計算・通知を含む同条件で比較し、副作用を保つ | 半透明メッシュの GPU overdraw を減らしたい |

同期方式の判断例は「同期変数なしで RPC を使う扉を Prefab に追加したい」。Manual を基本に、属性固定と Inspector 運用のどちらでも、元 Prefab の保存・再読込後の backing 値を確認できること。

たとえばボタンは押せるのに途中参加者にだけ結果が見えない場合、受信状態を扱う troubleshooting が入口になる。UI の配置も変更する依頼なら UI Skill も使う。個別インストールに兄弟 Skill は不要。
