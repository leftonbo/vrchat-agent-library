---
created_at: "2026-10-22T01:21:56+09:00"
updated_at: "2026-10-22T02:15:04+09:00"
status: "conditional"
source_ids: ["LOCAL-AUTHORING"]
execution_layer: "historical-sdk-source-and-editor-tests"
runtime_revalidated: false
evidence_kinds: ["source-inspected", "historical-editor-test-record", "project-policy"]
limitations: ["SDK 3.10.5 / Unity 2022.3.22f1 only", "No new Editor or client test in this review"]
---

# SDK 3.10.5の過去の確認結果

原典の確認日: 2026-10-20。本repoの取り込み・レビューでは以下を再実行していない。原典はWorld-Itagashi `a28be6e1ca88fc1727686088754695e6908a3975` の `.agents/skills/udonsharp-authoring/references/current-sdk.md`（LOCAL-AUTHORING）。実装確認の基準は **VRChat Worlds SDK 3.10.5 / Unity 2022.3.22f1**。SDK を更新した際は下記の分岐を再確認する。この資料は 0.x の仕様を現行版へそのまま当てはめないための補足であり、すべての SDK 版で同じ不具合が出るという意味ではない。

## 設定値の正本と重複データ

現行 UdonSharpBehaviour は編集モードで永続化される C# コンポーネントを持ち、そのフィールドが設定値の正本になる。SDK の `UdonSharpComponentExtensions.AddUdonSharpComponent` と `UdonSharpUndo.AddComponent` は C# と backing Udon の対応を作るが、編集モードで CopyProxyToUdon は呼ばない。SDK の obsolete メッセージも、UpdateProxy / ApplyProxyModifications は Editor スクリプトには不要と説明している。

`CopyProxyToUdon` を編集後に実行すると、C# 側の値が backing の publicVariables にも入る。`UdonBehaviour.OnBeforeSerialize` はこの表を Base64 の `serializedPublicVariablesBytesString` と参照配列 `publicVariablesUnityEngineObjects` に保存する。これは SDK の保存処理そのものの異常ではなく、編集モードの工具が不要なコピーを指示した結果である。

0.x の古いデータでは同じ表が設定値の唯一の保存場所になり得る。現行コンポーネントに残る重複と、未移行の正本はフィールド名だけでは見分けられない。SDK 自身のアップグレード処理は旧値を C# 側へ移してから表を整理する。また旧 Prefab を参照する子のため、移行元がデータを保持する場合がある。

整理では次の3つの値と存在状態を維持する。空の Base64 を目標にしない。

- `___UdonSharpBehaviourVersion___`
- `___UdonSharpBehaviourPersistDataFromUpgrade___`
- `___UdonSharpBehaviourHasDoneSceneUpgrade___`

ローカル SDK の確認箇所:

- `Packages/com.vrchat.worlds/Integrations/UdonSharp/Editor/Editors/UdonSharpComponentExtensions.cs`: 追加と obsolete メッセージ
- `.../Editor/UdonSharpEditorUtility.cs`: CopyProxyToUdon、ClearBehaviourVariables、UpgradePrefab / UpgradeScene、RunBehaviourSetup
- `Packages/com.vrchat.worlds/Runtime/Udon/UdonBehaviour.cs`: OnBeforeSerialize / SerializePublicVariables

## UdonBehaviourSyncMode

属性には Any / None / Continuous / Manual / NoVariableSync がある。NoVariableSync は公式資料にも載っているが、UdonSharp 側の抽象指定であり、native UdonBehaviour の同期モードに対応する専用値はない。最終的には Manual / Continuous のどちらかとして保存・処理され、周囲の構成や更新処理に左右される。[公式 Attributes](https://creators.vrchat.com/worlds/udon/udonsharp/attributes/)

このため、本環境の運用方針では **NoVariableSync は基本使わず、None / Manual / Continuous を用途に応じて明示する**。Any の追加にも明示的な選択を要求し、Continuous を既定値やフォールバックにはしない。Continuous は継続同期が必要な場合にだけ選ぶ。既存の NoVariableSync を None に自動置換するとネットワークイベントまで無効になるため、その移行は用途確認を伴う別の作業とする。

Inspector の `UdonSharpGUI.DrawSyncSettings` には Manual / Continuous を補正する分岐がある。一方、`UdonSharpEditorManager.UpdateSyncModes` は None も処理し、シーンを開いた時や Play の切替時の `RunAllUpdates` から呼ばれる。**このメソッドが None を扱うことと、Prefab Mode でも自動的に実行されることは別である。** 前回の直接呼出しテストだけでは Prefab Mode の自動適用は確認できていなかった。

3.10.5 のマネージャーには Prefab Stage 用の同期更新イベント登録がなく、通常の対象列挙も SceneManager の loaded scene を走査する。Prefab の preview contents はこの通常シーン走査から外れる。元 Prefab に None が保存されないままシーンへ配置すると、シーン側の更新で初めて補正され、instance override として現れることがある。このため、元 Prefab 上で属性と保存済み `_syncMethod` を比較し、保存前に明示的に反映・再読込する必要がある。

ツールは不一致を `syncNeedsApply` として報告し、`ApplyDeclaredSyncMode` / `tonbo_udon_apply_declared_sync` / 画面の Apply ボタンで None / Manual / Continuous を明示反映する。グローバルな SDK 更新処理や CopyProxyToUdon は呼ばず、同じ GameObject の別 Behaviour、C# の設定値・参照、変数表を変える場合は戻す。Prefab インスタンスの補正は拒否し、元 Prefab からの修正へ案内する。属性が具体的なら追加時にもこの保存値を設定するため、Inspector の表示や後のシーン更新を待たない。

ただし **3.10.5 の UpdateSyncModes には Manual と NoVariableSync の併用時に問題となる分岐がある**。NoVariableSync 側がすでに Manual でも、後続の else-if が Continuous に戻す。SyncMethod の setter は同じ GameObject の None 以外の UdonBehaviour にも値を反映するため、Manual 側も巻き込む。次回の更新で Manual が再適用され、再び戻される可能性がある。更新処理は変更があると MarkAllScenesDirty を呼ぶ。

監査はこの組合せに加えて既存の NoVariableSync 自体も注意対象として報告し、追加 API は NoVariableSync の新規採用を拒否する。既存の属性・同期設定を自動変更したり、SDK を書き換えたりはしない。SDK 更新後は当該分岐の修正を確認するが、本環境の「具体的な同期モードを選ぶ」という方針は維持する。

さらに `UdonBehaviour.SyncMethod` は getter で Unknown を Manual/Continuous へ変える。監査で通常のプロパティ getter を読むだけでも状態を変え得るため、保存された `_syncMethod` を SerializedObject で読み取る。

確認箇所: `.../Editor/UdonSharpEditorManager.cs` の RunAllUpdates / UpdateSyncModes、`.../Editor/Editors/UdonSharpGUI.cs` の DrawSyncSettings、`Runtime/Udon/UdonBehaviour.cs` の SyncMethod。

## Inspector と dirty

SDK の `UdonSharpBehaviourEditor.CreateIMGUIInspector` が C# と Udon を相互コピーするのは Play 中で、編集モードの正本は C# 側とコメントでも明記されている。常に dirty にする一本の処理としては説明できない。

一方、初回セットアップの delayCall は backing の非表示状態を整えて SetDirty する。Inspector の同期モードや collision ownership transfer の補正、配列の編集、旧形式の移行、上記 UpdateSyncModes も dirty の原因となる。表示直後に dirty になった場合は「表示前の保存状態」「遅延セットアップ完了後」「実際の property diff」を区別して調べる。サードパーティの CustomEditor による変更は別の原因になり得る。

## Prefab に出る内部情報

`UdonSharpBehaviour.serializationData` は Odin の保存領域で、Unity が直接扱えないフィールドや Prefab の差分情報を保持する。`Prefab`、`PrefabModifications`、参照配列、backing へのリンク、serialized program は、重複 publicVariables と同一視しない。`UdonSharpBehaviour.OnBeforeSerialize` と SDK 同梱 Odin の `UnitySerializationUtility.SerializeUnityObject` が関与する。

Odin の `UnitySerializationUtility.SetUnityObjectModifications` は、Prefab インスタンスの `serializationData.Prefab`、`PrefabModifications.Array.size`、`PrefabModificationsReferencedUnityObjects.Array.size` と配列要素を明示的な PropertyModification として登録する。このため、内部情報が Prefab の override として常に表示されるという観察には実装上の根拠がある。これらは差分を保持するための情報であり、表示されるだけで不要データとは判断しない。監査結果にも該当する内部 override を表示する。

一方、「内部 override が保存されていること」と「保存のたびに内容が変わり続けること」は区別する。実際の propertyPath と、保存・再読込を挟んだ安定性を確認する。移行や同期の補正で再発する差分と、Odin が必要とする差分を分けて扱う。

旧 Prefab のキャッシュを継承するインスタンスでは、整理後にも最小限の移行マーカーを表す override が必要なことがある。キャッシュの override を丸ごと Revert すると、旧ソースのマーカー状態が戻って次回ロード時に再移行され、C# の値を上書きし得る。整理 API はこのため marker override を保持する。

## 参照資料の版を確認する

[公式 Editor Scripting](https://creators.vrchat.com/worlds/udon/udonsharp/editorscripting/) や古い agent skill に、旧 proxy の非保存モデルや ApplyProxyModifications を使う例が残っている場合がある。現行版については、インストール済み SDK の実装と obsolete メッセージを優先する。[公式 UdonSharp ソース](https://github.com/vrchat-community/UdonSharp) と突き合わせ、説明の対象版を明示する。

## 原典（2026-10-20）の Editor 検証の範囲

隔離した空シーンとテスト用 Prefab で、追加・参照編集・意図的な旧式コピー・整理・Undo/Redo・古いプレビューの拒否・誤コピーの巻戻し・0.x の保持・Prefab の保存再読込を確認した。単純な GameObject 参照を持つ Behaviour では、整理後の Prefab を繰り返し保存してもファイル内容は安定した。この結果を、すべての独自型や jagged array の検証済みという意味には使わない。

正規化した同じ fixture を SDK の実 Inspector で表示したところ、35回の Repaint 後も C# / backing とも dirty=false、設定フィールドも変化しなかった。したがって常時 dirty は全 Behaviour に一律の仕様ではない。個別の CustomEditor や移行・補正がある場合は、その条件で検証する。

同じ SDK の実 UpdateSyncModes を、隔離した Manual / NoVariableSync の program metadata と UdonBehaviour 2個に適用したところ、両方 Manual から両方 Continuous となり、次の呼出し後も両方 Continuous となった。Inspector は使用していない。None の処理も同メソッドに存在する。これは Editor 更新アルゴリズムの検証であり、VRChat の実ネットワーク同期テストではない。

追試では、具体的な None 属性を持つクラスで、Prefab の preview contents が SDK の通常シーン走査に含まれないことを確認した。保存値を意図的に Manual にした source fixture の不一致を監査で検出し、None の明示反映と Undo/Redo、Prefab の保存・再読込、シーン配置先で同期モード override が不要なことを確認した。この追試は Prefab contents の API 検証であり、Prefab Mode の UI イベントを網羅するテストではない。
