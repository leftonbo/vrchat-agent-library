---
name: udonsharp-authoring
description: Add UdonSharp components to VRChat scenes or prefabs, edit serialized Inspector fields from Editor tools, and diagnose proxy/backing or prefab override discrepancies. Use for Edit Mode authoring and legacy asset migration.
---

# UdonSharp コンポーネントの編集

1. 変更先を決める。Prefab の全利用先で共有する値は元 asset、variant 固有の値は variant、その配置だけの値は scene instance を編集する。
2. 統合版 UdonSharp 1.x では、コンパイル済みクラスを Inspector で追加できる。Editor コードで Undo が必要なら `UdonSharpEditor.UdonSharpUndo.AddComponent<T>(go)`、それ以外は `UdonSharpEditor` 名前空間の `go.AddUdonSharpComponent<T>()` で SDK の setup を通す。
3. Inspector に表示する設定値・参照は C# コンポーネント上で編集する。Editor コードではユーザーフィールドを `SerializedObject` / `SerializedProperty` で変更し、`ApplyModifiedProperties()` を呼ぶ。通常の Edit Mode 編集に proxy と backing 間の copy を足すと、古い値の上書きや重複保存を招く。
4. 対象を保存して開き直し、編集値・参照と意図した override を確認する。同期属性を変える場合は、同じ GameObject の他の Behaviour にも影響がないか確かめる。

新規で同期変数を持たず RPC だけを使う Behaviour は Manual を基本にする。NoVariableSync は backing の同期方式を固定できない。属性を省略して Inspector で方式を選ぶ運用も含め、同期方式の選択、Prefab にだけ出る差分、0.x データの移行時は [SDK ごとの保存・同期仕様](references/current-sdk.md) を読む。未移行の変数表は旧設定の唯一のコピーになり得る。

既存ツールで多数のコンポーネントを監査したい場合や、重複 cache の整理が依頼された場合は [同梱 Editor ツールの操作と導入](references/usage.md) を使う。古い Editor スクリプトに残る copy 呼び出しを探すには `scripts/check_editor_sources.py <project>/Assets` が使える。検出箇所は Edit Mode・Play・build・移行の実行経路を見て判断する。
