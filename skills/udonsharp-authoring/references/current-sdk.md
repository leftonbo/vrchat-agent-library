---
created_at: '2026-10-22T01:21:56+09:00'
updated_at: '2026-11-09'
source_ids:
- LOCAL-AUTHORING
- SDK-WORLDS-3106
- USER-SYNC-UI-20261109
- WEB-USHARP-EDITOR
- WEB-USHARP-MIGRATION
- WEB-USHARP-MODES
- WEB-UNITY-PREFAB
---

# 保存値と同期属性

## Edit Mode の保存先

公式 Editor Scripting ページ冒頭の「一時 proxy に変更をコピーする」説明は 0.x のモデル。1.0 移行資料では C# proxy にデータを保持する。統合 SDK 3.10.6 の `UdonSharpComponentExtensions` でも `UpdateProxy` と `ApplyProxyModifications` は obsolete な空実装で、追加 API は `RunBehaviourSetup` を呼ぶ。Play 中の値を読むツールやビルド時の変換には別のデータ転送があり、呼び出し名だけで削除しない。[Editor Scripting](https://creators.vrchat.com/worlds/udon/udonsharp/editorscripting/)・[Migration](https://udonsharp.docs.vrchat.com/migration/)

Prefab instance をコードで直接代入する場合は Undo を変更前に記録し、変更後に `PrefabUtility.RecordPrefabInstancePropertyModifications` を使う。Unity のシリアライズ対象なら `SerializedObject` 経由で Undo と override を扱える。SDK/Odin が保持する複雑な型はその型の編集経路で往復を確認する。[Unity Prefab API](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/PrefabUtility.RecordPrefabInstancePropertyModifications.html)

## クラス属性と保存された同期方式

新規実装は、この Behaviour が送受信するものから backing の同期方式を決める。

| 用途 | 通常の選択 |
|---|---|
| 同期変数も RPC（ネットワークイベント）も使わない | `None`。この Behaviour を RPC の受信先にはできない。 |
| 同期変数はなく、RPC を使う | `Manual`。RPC はイベントとして送る。イベントのために `RequestSerialization()` を呼ぶ必要はない。 |
| 状態の変化を同期変数で配る | `Manual`。owner が必要な変更をまとめて `RequestSerialization()` を呼ぶ。 |
| 同じ GameObject に VRCObjectSync がある | SDK 3.10.6 は Manual との併用を警告する。同期する Behaviour を同居させるなら `Continuous` との組み合わせを検討する。Manual の送信タイミングが必要なら GameObject を分ける。 |

このライブラリでは、新規設計で Continuous を選ぶ場面を絞る。初期通信や自動送信の積み重ねで同期が詰まりやすいという制作経験に基づく。別用途で連続同期が必要なら、その値の更新頻度と実際の通信負荷で判断する。

`NoVariableSync` は UdonSharp に残る旧来のクラス指定で、UdonBehaviour の保存値に同名のモードはない。同期変数を禁止しても、実効モードは Manual または Continuous になり得る。新規の RPC 用には Manual を選ぶ。既存資産を扱う際は、RPC の有無、同じ GameObject の構成、保存値を確認してから変更する。

`[UdonBehaviourSyncMode]` で具体的なモードを固定するか、属性を省略（Any）して Inspector で選ぶかはプロジェクトの運用に合わせる。特に Prefab では、属性を None に変えても backing に自動反映されない場合がある。どちらの運用でも、同期設定を変更したら対象を保存して開き直し、実値と instance override を確認する。

これは Behaviour 単位の指定。`[UdonSynced]` フィールドの補間方式は別に選ぶ。[UdonSharp attributes](https://creators.vrchat.com/worlds/udon/udonsharp/attributes/#udonbehavioursyncmode)・[Network Variables](https://creators.vrchat.com/worlds/udon/networking/variables/)

SDK 3.10.6 の `UdonBehaviour.SyncMethod` は Unknown を読むと旧設定から値を補い、None 以外の設定時は同じ GameObject の非 None の兄弟にも書き込む。保存値を変えずに調べる監査では、この版の serialized field `_syncMethod` を読む。

同版の `UdonSharpEditorManager.UpdateSyncModes` には Manual の兄弟と組み合わせた NoVariableSync が、既に Manual なら Continuous へ進む分岐がある。該当する構成で mode が変わるときは対象版の分岐を調べる。属性を None に変更するとネットワークイベントの仕様まで変わる。

`RunAllUpdates` の通常走査はロードした scene の root 起点で、Prefab Stage の保存を保証する API ではない。属性と保存値が食い違うときは元 asset、variant、instance のどこで差分が生じたかを調べ、対象だけを直して再読込する。同梱ツールの Apply は具体的な属性を持つ元 Prefab 等に限る。

## 旧資産と重複 cache

0.x は元プロジェクトをバックアップし、公式の移行経路で元 Prefab の移行後に継承先を確認する。SDK 3.10.6 の該当処理は `UdonSharpEditorUtility.UpgradePrefabs` と `UpgradeSceneBehaviours`。旧変数表、移行元を運ぶ Prefab、対応する C# クラスが不明なデータは保持する。[Migration](https://udonsharp.docs.vrchat.com/migration/)

同梱 cleanup の対象は一対一の proxy/backing、program/class が一致する移行済みデータ版 2 のみ。版と移行状態を示す `___UdonSharpBehaviourVersion___`、`___UdonSharpBehaviourPersistDataFromUpgrade___`、`___UdonSharpBehaviourHasDoneSceneUpgrade___` は存在の有無も含めて保持する。Odin の `serializationData`、Prefab の変更情報、参照と program も保存対象。継承した重複は元 asset で監査し、Base64 が空かどうかだけで削除を決めない。
