---
name: vrchat-ui-authoring-guidelines
description: 'Create, modify, or audit VRChat world-space UI in Unity. Use for VRChat UI, World Space Canvas, VRCUiShape, GraphicRaycaster, Selectable Navigation, VRCSuperSampledUIMaterial, ScrollRect, Button, Toggle, Slider, or Scrollbar setup.'
---

# VRChat UI Authoring Guidelines

Use this skill to create, change, or audit Unity UI intended for a VRChat world. The goal is a UI that looks correct and does not interfere with VR controller movement or focus behavior.

## Scope

Audit-only requests are read-only: record observations and proposed fixes. Configuration and Failure Handling steps apply only to the authorized implementation target. Define the target Canvas, prefab or hierarchy before implementation.

- Apply these checks to new UI, edited UI, prefab variants, and duplicated UI hierarchies.
- Preserve existing visual design, event wiring, localization, and layout unless the task requires changing them.
- Use the Unity Editor or the project's approved Unity automation workflow. Do not hand-edit serialized Unity assets when an Editor operation is available.
- These are the imported project's authoring defaults, not a claim that every item is an official SDK requirement. Preserve intentional exceptions and explain them.
- Treat the checklist as an audit: mark each item pass, fail, not checked, or not applicable. Do not silently skip a failed item.

## Procedure

### 1. Determine the interaction model

Before changing components, decide whether the Canvas must receive pointer or ray input.

| Canvas use | Required setup |
|---|---|
| Visual-only UI | World Space Canvas; no raycast components unless another system requires them |
| Interactive UI | World Space Canvas, `GraphicRaycaster`, and `VRCUiShape` |

`VRCUiShape` is for World Space Canvas only. If the intended Canvas is Screen Space or Overlay, change it to World Space before adding `VRCUiShape`.

### 2. Configure an interactive Canvas

For a Canvas that must be clickable or draggable:

1. Set `Canvas > Render Mode` to `World Space`.
2. Ensure a `GraphicRaycaster` component is present.
3. Ensure a `VRCUiShape` component is present.
4. Ensure the Canvas has a `BoxCollider` and set `Is Trigger` to enabled.
5. Leave the other BoxCollider properties at their authored values unless the UI layout requires a deliberate change.

If no collider is present, `VRCUiShape` automatically adds a BoxCollider at runtime, which has physical collision. Add a BoxCollider beforehand and set `Is Trigger` to enabled to prevent the UI collider from becoming an unintended physical obstacle.

### 3. Configure rendered graphics

For each `Image` and `RawImage` that belongs to the UI:

1. Inspect the `Material` property.
2. For default UI graphics, prefer the installed SDK material `VRCSuperSampledUIMaterial` as this library's authoring policy. Preserve intentional custom materials, masks and shader effects; inspect their requirements before changing them.
3. Find the material through the project's package or asset search; do not assume a project-specific path.

If the material is unavailable, report the missing SDK asset instead of substituting an arbitrary material without checking the visual and platform impact.

### 4. Disable Selectable navigation

Audit the target UI hierarchy, including nested panels and prefab children. For every Unity UI `Selectable`, set:

```text
Navigation > Mode = None
```

This includes at minimum:

- `Button`
- `Toggle`
- `Slider`
- `Scrollbar`

Also include other `Selectable` components such as `Dropdown` and `InputField` when present. Do not rely on the parent Canvas or EventSystem to override this setting. `None` prevents controller-stick focus movement from causing unintended selection, scrolling, or slider changes.

### 5. Configure ScrollRect

For every `ScrollRect` in the UI:

```text
Scroll Sensitivity = 0
```

This prevents controller-stick movement from scrolling the UI while preserving pointer or hand drag behavior.

### 6. Validate before completion

After implementation, re-scan the target hierarchy. For audits, record the observed state without applying changes:

- Every intended interactive Canvas is World Space.
- Every interactive Canvas has both `GraphicRaycaster` and `VRCUiShape`.
- Every Canvas with `VRCUiShape` has a trigger `BoxCollider`, with no duplicate collider added by the fix.
- Default graphics use the SDK material when available; intentional custom materials have an explicit reviewed reason to remain.
- Every `Selectable` has Navigation set to `None`.
- Every `ScrollRect` has Scroll Sensitivity set to `0`.
- Existing click, toggle, slider, drag, and localization wiring still matches the task requirements.
- The UI remains correctly positioned and readable in Play Mode or the project's VRChat client simulation.

## Compact Audit Checklist

Copy this checklist into the task result when useful:

```text
[ ] Canvas interaction model identified
[ ] Interactive Canvas uses World Space
[ ] Interactive Canvas has GraphicRaycaster
[ ] Interactive Canvas has VRCUiShape
[ ] VRCUiShape Canvas has one trigger BoxCollider
[ ] Default SDK material or intentional custom material reviewed
[ ] All Selectable Navigation modes are None
[ ] All ScrollRect Scroll Sensitivity values are 0
[ ] Existing events, drag behavior, layout, and localization verified
[ ] Play Mode or Client Sim visual/interaction check completed
```

## Failure Handling

Apply the fixes below only within the implementation scope; in an audit, report them without modifying assets.

- If the Canvas is not World Space, fix the Canvas mode before diagnosing missing interaction.
- If `VRCUiShape` is present without a trigger `BoxCollider`, add or correct the collider and recheck for duplicates.
- If any Selectable still has automatic navigation, correct it at the component rather than adding scripts that fight Unity's focus system.
- If an SDK material cannot be found, leave the material decision explicit in the task result and identify the installed SDK/version for follow-up.
- If an automated batch operation changes more objects than intended, stop and inspect the hierarchy before continuing.

## Related work and evidence

For persistent UdonSharp component values, sync metadata or Editor tooling, also read [udonsharp-authoring](../udonsharp-authoring/SKILL.md). Pure runtime button logic follows the project's runtime guidance. For state/late-join symptoms, use [troubleshooting](../vrchat-world-troubleshooting/SKILL.md); do not duplicate its diagnosis rules here.

実施した確認を報告し、依頼にない機種別チェックを追加しない。監査・修正の完了条件は次の手順に従う。

## UI監査と修正の完了条件

**通常の選択**

「監査・レビュー・確認」は読取専用とし、状態・問題・推奨修正を返す。「作成・修正・直して」は対象Canvas／prefab／hierarchyに限って必要な変更まで行う。

**例外条件**

- 監査中に別の問題を見つけても、依頼対象外は報告だけにする。
- 意図したcustom Material、イベント配線、翻訳、既存layoutは保つ。
- Editor利用不可なら、変更可能なコード・資料と静的な調査を仕上げる。Unity YAMLや.metaの直接編集で代用しない。

**完了条件**

監査は対象と各項目の結果が分かれば完了し、failを自動修正しない。修正依頼では対象の設定・イベント・表示／操作を確認する。項目はpass／fail／not checked／not applicableで区別するが、機種ごとの定型的な未実施一覧は追加しない。
