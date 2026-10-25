---
created_at: '2026-10-22T01:21:56+09:00'
updated_at: '2026-10-25T14:27:43+09:00'
source_ids:
- LOCAL-AUTHORING
---

# 操作例

## Unity Editor

`Tools > TonboWorkshop > UdonSharp Authoring` を開く。対象シーンまたは対象 Prefab Mode で **Audit current scope** を実行する。結果を確認し、候補だけを **Clean previewed redundant data** で整理する。候補は C# と backing が一対一で、型が一致し、移行済みデータ版2で、移行元として旧データを保持する指定がないもの。Udon Graph や未移行データは対象外になる。

処理は Undo に対応し、保存しない。Prefab Mode は Auto Save を切ってから操作する。整理後のプレビューで候補0と marker-only を確認し、通常の Editor 操作で保存・再読込して再監査する。対象だけの差分であることも Git で確認する。SDK がレイアウトなどを正規化する場合は別の差分として扱う。

## エージェントの REST 操作

まず UnitySkills の health でプロジェクトと instanceId を確認し、schema で `tonbo_udon_*` の引数を取得する。書込みにはその instanceId を指定する。次はボディの例であり、固定ポート・固定 ID を使う指示ではない。

```json
{}
```

`tonbo_udon_audit` は `report.token` と各コンポーネントの分類・理由・警告を返す。通常の `instanceId` は backing、`proxyInstanceId` は C# 側の ID。`prefabMetadataOverrides` は削除せず保持する Odin 情報を示す。`inherited-redundant` は元 Prefab からの継承なので、その場で新しい override を作らず `sourceAssetPath` の Prefab を先に整理する。token は次の `tonbo_udon_cleanup` に渡す。

```json
{"token":"<report.token>"}
```

対象が変わった場合は再監査が必要。cleanup が返す `report.changed` は整理した数、`report.saved` は false。`report.entries` にブロック理由や対象外も残るので、changed の数だけで全件整理済みとしない。

追加は `tonbo_udon_add`。既存コンパイル済みクラスの完全修飾名と、対象 GameObject の instance ID を指定する。None / Manual / Continuous の属性があればその指定を使う。Any の場合は syncMode を明示し、暗黙の Continuous は割り当てない。新規の NoVariableSync は受け付けない。

```json
{"gameObjectInstanceId":123,"typeName":"Example.DoorController","syncMode":"Manual"}
```

編集は `tonbo_udon_edit`。C# 側の component ID を使い、valueJson を JSON 文字列として渡す。

```json
{"componentInstanceId":456,"propertyPath":"openSeconds","valueJson":"3.5"}
{"componentInstanceId":456,"propertyPath":"target","valueJson":"{\"instanceId\":789}"}
```

ObjectReference は型の合う GameObject / Component / Asset の ID または assetPath を指定する。解決できない参照を黙って null にすることはない。削除は明示的な `"valueJson":"null"`。内部 SDK フィールドは編集できない。REST adapter が扱わない複雑な型は次の Editor API を使う。

## 自作 Editor ツール

```csharp
using TonboWorkshop.UdonAuthoring;

var proxy = UdonSharpAuthoring.Add(gameObject, typeof(DoorController), VRC.SDKBase.Networking.SyncType.Manual);
UdonSharpAuthoring.Edit(proxy, serialized =>
{
    serialized.FindProperty("openSeconds").floatValue = 3.5f;
    serialized.FindProperty("target").objectReferenceValue = targetTransform;
});
```

コールバックは渡された C# SerializedObject のユーザーフィールドだけを編集する。ApplyModifiedProperties、Undo、Prefab 変更記録はラッパーが担当する。別オブジェクトの操作や CopyProxyToUdon をコールバックに混ぜない。Copy のように backing を触った場合は検査で失敗し、自分の Undo グループを戻す。任意の副作用を持つ外部コード全体をトランザクションにする API ではない。

配列は SerializedProperty でサイズ・要素を編集できる。Unity 非対応の jagged array などを直接 C# で書き換える場合は、その型の SDK/Odin の編集手段を別途確認し、保存・再読込後の値と参照を検証する。serializationData の文字列を直接組み立てない。

## Prefab の同期属性を保存値へ反映する

Prefab Mode では SDK の UpdateSyncModes が自動で呼ばれると仮定しない。特に None が保存済みの backing へ反映されていないと、シーンへ置いてから SDK に補正され、instance override として現れる場合がある。

元 Prefab を開いて Auto Save を切り、監査結果の `syncNeedsApply` / `expectedSyncMode` を確認する。具体的な属性と保存値が違うものは **Apply declared None/Manual/Continuous** で反映できる。REST では次を `tonbo_udon_apply_declared_sync` に渡す。

```json
{"componentInstanceId":456}
```

自作 Editor ツールでは `UdonSharpAuthoring.ApplyDeclaredSyncMode(proxy)` を呼ぶ。C# の値や参照、変数表、同じ GameObject の別 Behaviour を変えようとした場合は戻す。シーン上の Prefab インスタンスに新しい補正 override を作る処理は拒否する。元 Prefab で実行して保存・再読込し、None がそのまま継承されることを確認する。既にある instance override の整理は別に比較・確認する。

Any / NoVariableSync のままではこの反映操作を実行できない。用途を確認して具体的なクラス属性を選び、UdonSharp のコンパイル後に実行する。Continuous は意図して宣言・選択した場合だけ用いる。

## 導入更新と配布

スキル一式を保持すれば任意の対象プロジェクトに Install-UdonSharpAuthoring.ps1 で導入できる。`assets/Editor` が core/window、`assets/UnitySkills` が任意 adapter の原本。修正は原本へ行い、インストーラーで反映する。インストール先だけを手編集した場合は更新時に競合として止まる。`.meta` は導入先 Unity が生成し、各プロジェクトで Git に含める。

ランタイムコードや SDK package の変更は不要。UnitySkills を後から追加した場合は同じインストーラーを再実行して adapter を追加する。削除時は導入済み3つの Editor スクリプトと対応 .meta、および独立スキルと AGENTS の専用ブロックを対象にし、他の Editor ツールや SDK を削除しない。

## 任意の隔離テスト

`tests/Test-Installer.ps1 -TestProjectPath <新しい一時フォルダ>` は Unity を起動せず導入・再実行・競合保護を検証する。`python -B tests/test_source_scan.py` はソース確認スクリプトを検証する。

Editor テストは通常導入に含めない。実行する場合は `tests/UdonSharpAuthoringTests.cs` と `tests/UdonSharpInspectorProbe.cs` を、対象プロジェクトの Git 対象外 `Assets/.../Editor/LocalOnly` へコピーする。UnitySkills adapter が必要。`LocalOnly/UdonSharpAuthoringTests/config.json` に、既存コンパイル済みで Edit モードの独自副作用を持たない fixture クラスと、GameObject 参照フィールドを指定する。

```json
{"typeName":"Example.SimpleFixture","gameObjectReferenceField":"target","noneTypeName":"Example.NoneFixture"}
```

`Tools > TonboWorkshop > LocalOnly` のメニューからテスト・Inspector probe を実行する。空の加算シーンと一時 Prefab を使い、元のシーンは保存しない。結果は同じ LocalOnly フォルダの JSON に出力される。同期 probe は SDK の内部メソッドを使うため版依存で、既存シーンの dirty 状態を安全に戻せる API が見つからないときはスキップを記録する。実行後は一時 Editor コードと .meta を Assets から外し、コンパイルが完了したことを確認する。

noneTypeName は、副作用のないコンパイル済みの `[UdonBehaviourSyncMode(BehaviourSyncMode.None)]` クラス。指定すると、Prefab の preview contents が SDK の通常シーン走査に含まれないこと、None の明示反映、Undo/Redo、保存・再読込、配置先で同期 mode の override を必要としないことも検証する。未指定なら当該 probe のスキップを記録する。
