---
created_at: '2026-10-22T01:21:56+09:00'
updated_at: '2026-10-25T14:27:43+09:00'
source_ids:
- LOCAL-AUTHORING
- LIBRARY-POLICY-20261025
---

# SDK内部保存を扱う際の確認箇所

## 編集値とbackingの正本

Edit Modeでは永続C# UdonSharpBehaviourのユーザーフィールドを編集する。追加はSDKのAddUdonSharpComponent／UdonSharpUndoを使い、通常の編集後にCopyProxyToUdonを追加しない。Play・build・公式移行で必要なcopyは、その経路を確認して保持する。

backingのpublicVariablesとC#値の重複を、0.xの移行元データと同一視しない。cleanupは既存の対応するproxy、program/class、対応データversionを確認できる対象に限る。

## 同期modeとPrefab

- 用途に沿ってNone／Manual／Continuousを明示する。NoVariableSyncを新規採用せず、既存値をNoneへ一括置換しない。
- 監査ではSyncMethodのgetterではなく、保存された`_syncMethod`をSerializedObjectから読む。
- 元Prefabで属性と保存modeの不一致を監査し、ApplyDeclaredSyncModeで反映して保存・再読込する。instance側に補正overrideを増やして元assetの不一致を隠さない。
- SDK版が変わった場合、ManualとNoVariableSyncの混在、getter/setterの副作用、Prefab Stageの列挙・更新経路など、今回の操作に関係する分岐を確認する。

## cacheと移行情報

次の3つの値と存在状態を維持し、空のBase64自体を目標にしない。

- `___UdonSharpBehaviourVersion___`
- `___UdonSharpBehaviourPersistDataFromUpgrade___`
- `___UdonSharpBehaviourHasDoneSceneUpgrade___`

`serializationData`、`Prefab`、`PrefabModifications`、参照配列、proxy/backingリンク、serialized programは重複変数表と分けて保持する。旧sourceを継承するinstanceのmarker overrideを丸ごとRevertしない。`inherited-redundant`はsourceAssetPathの元assetから処理する。

## 確認するSDK実装

| 操作 | 確認箇所 |
|---|---|
| 追加・永続値の編集 | `Packages/com.vrchat.worlds/Integrations/UdonSharp/Editor/Editors/UdonSharpComponentExtensions.cs`、`Editor/UdonSharpEditorUtility.cs` |
| 同期modeの保存・Prefabへの反映 | `Editor/UdonSharpEditorManager.cs`のRunAllUpdates／UpdateSyncModes、`Editor/Editors/UdonSharpGUI.cs`、`Runtime/Udon/UdonBehaviour.cs`のSyncMethod |
| cache保存・旧形式移行 | `Runtime/Udon/UdonBehaviour.cs`のOnBeforeSerialize／SerializePublicVariables、SDKのUpgradePrefab／UpgradeScene、同梱Odinの保存・Prefab差分処理 |

Inspector表示でdirtyになる場合は、表示前の保存値、遅延setup後、実際のproperty diffを比較する。保存後も変化し続ける差分と、必要な内部overrideを分けて扱う。操作ごとの再確認範囲はSkillのSDK版の扱いに従う。
