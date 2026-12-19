---
name: vrchat-ui-authoring-guidelines
description: Create or audit VRChat world-space uGUI canvases for player interaction. Use for VRCUiShape pointer input, raycast blockers, controller focus or scrolling, and readable world panels.
---

# VRChat のワールド空間 UI

World Verification 導入済みなら、操作用 Canvas を選び Agents > World Verification > Audit Selected Canvas を実行する。Edit Mode の物理判定、Play 中の uGUI 検査、実際のボタン操作を分けて確認する。IgnoreRaycast も遮蔽候補。ユーザーレイヤーは Scene Descriptor の Interact Passthrough を確認する。[VRChat のレイヤー](https://creators.vrchat.com/worlds/layers/)

対象 Canvas と想定入力（表示のみ、ポインター、ドラッグ、ホイール等）を確認する。監査では観察した設定と推奨修正を示す。実装では対象階層のレイアウト、イベント配線、翻訳を保つ。

- **操作する Canvas** は World Space にし、Canvas と同じ GameObject に VRCUiShape と GraphicRaycaster を置く。通常のワールド操作では UI レイヤーを避ける。表示専用パネルには入力用コンポーネントを追加する必要はない。
- **ポインターが出ない場合** は Canvas の表裏、レイヤー、BoxCollider の範囲と手前の Collider を確認する。SDK は BoxCollider がなければ追加する。物理的な壁にしたくない UI にはサイズの合う trigger を用意する。
- **指せるが押せない場合** は scene の EventSystem、対象 Graphic の Raycast Target、透明な Graphic による遮蔽、ボタンのイベント配線を順に確認する。
- **移動でフォーカスが変わる場合** は対象 Selectable の Navigation を None にする。
- **移動でリストまでスクロールする場合** は ScrollRect の Scroll Sensitivity を確認する。VRChat では移動入力がスクロールにも作用するため、新規パネルは感度 0 を基本にし、ドラッグで操作できるようにする。ホイール操作が必要なら非ゼロの感度を使える。パネルを指したまま移動したときに内容が意図せず流れないか、静止中にホイールで読めるかをそれぞれ確認する。競合が残る場合は、ドラッグやスクロールバーで要件を満たせるか判断する。
- **読みやすさ** はワールド内の実寸と操作距離で確認する。SDK の supersampled UI material は通常の Image 等の候補。意図したシェーダー、マスク、TextMeshPro の material は用途に合わせて保持する。

修正した操作を対象の入力方式で再現し、押下・スクロール・移動時のフォーカスを必要な範囲で確かめる。[VRChat の Canvas 設定と症状別の確認項目](https://creators.vrchat.com/worlds/components/vrc_uishape/)
