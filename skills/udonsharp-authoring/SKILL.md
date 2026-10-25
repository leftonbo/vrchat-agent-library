---
name: udonsharp-authoring
description: Add/edit persistent UdonSharpBehaviours and create their Editor tools without redundant backing variables; audit and safely clean modern caches while preserving legacy 0.x migration data, references, sync settings and prefab metadata. Use with current VRChat Worlds SDK UdonSharp 1.x; not runtime gameplay scripting alone.
---

# UdonSharp authoring

Modern Edit-mode authoring stores values on the persistent **C# UdonSharpBehaviour**. Its backing UdonBehaviour variable table is runtime/build storage, not the Edit-mode source of truth. Old `CopyProxyToUdon` after every edit guidance creates duplicate caches; `CopyUdonToProxy` can overwrite correct C# values with stale data. Copy calls can still be necessary during Play, build or official legacy migration: inspect the context before removing them.

## Scope and related work

For SDK internals, read only the paths relevant to the current operation in [SDK authoring checks](references/current-sdk.md). Use the SDK-version procedure below; a version difference alone does not require an SDK-wide investigation.

This skill owns serialized authoring, cache preservation and Editor tools. [Troubleshooting](../vrchat-world-troubleshooting/SKILL.md) owns client symptoms/restore/network lifecycle; [performance reference](../udon-performance-reference/SKILL.md) owns measurement-based optimization choices; [UI guidelines](../vrchat-ui-authoring-guidelines/SKILL.md) owns Canvas/component configuration. Load these only when that work is involved. Pure runtime gameplay code alone does not require this authoring workflow.

## Install in another project

Installation is a separate project-changing operation; reading/reviewing this skill does not request it. This legacy installer handles this skill and its Editor tools only. It does not install the four-skill library, write its common lock, or resolve sibling skill dependencies. Use the library distribution contract when a bundle rollout is separately requested.

Run PowerShell 7:

```powershell
pwsh -File <this-skill>/scripts/Install-UdonSharpAuthoring.ps1 -ProjectPath <Unity-project>
```

Requires Unity 2022.3+ and an installed/resolved modern VRChat Worlds SDK. This installs Editor-only code under `Assets/TonboWorkshop/Editor/UdonSharpAuthoring`, a project skill and an AGENTS routing block. If UnitySkills is in the manifest, its adapter is installed too (requires 2.9.1+). The core/menu work without UnitySkills; `-SkipUnitySkills` installs that part only. `-WhatIf` previews; modified installed files block updates until merged, or `-Force` backs them up under `LocalOnly`. No packages/settings/scenes are rewritten by installation. Refresh and verify compilation in the **correct** Editor instance. See [usage](references/usage.md) for operation schemas/examples.

## Add/edit

1. Verify project/Editor, active scene or Prefab Mode, dirty state and Git diff. Wait for compilation; stay in Edit mode. Disable Prefab Mode Auto Save for reviewable operations.
2. If the UnitySkills adapter is installed, discover `tonbo_udon_add`, `tonbo_udon_edit`, `tonbo_udon_audit`, `tonbo_udon_cleanup`, `tonbo_udon_apply_declared_sync` through the UnitySkills schema. Prefer the guarded add/edit endpoints over generic component/property tools for UdonSharp. With the core-only profile, use the guarded Editor menu/API described in [usage](references/usage.md); the adapter endpoints are absent.
3. Custom Editor tools call `TonboWorkshop.UdonAuthoring.UdonSharpAuthoring.Add` / `Edit`. They use SDK setup, Undo and the C# SerializedObject directly, and check that backing variables/settings did not change. Do not subsequently call CopyProxyToUdon. These APIs do not intercept arbitrary third-party tools or fix SDK-wide behavior.
4. Audit the affected scope after editing; inspect warnings. Save only the intended scope after reviewing the diff. Record the checks performed for the requested operation.

Do not edit hidden backing/program/migration/Odin fields through a generic property endpoint. Complex arrays/jagged fields require a typed callback and field-specific roundtrip verification. `SyncMethod` is not a pure getter; its setter can change other UdonBehaviours on the same GameObject. See [current-source findings](references/current-sdk.md), especially the SDK 3.10.5 Manual + NoVariableSync bug. Do not globally replace NoVariableSync with None: their network-event semantics differ.

## Sync-mode authoring policy

- Prefer concrete `UdonBehaviourSyncMode` attributes: None for behavior that must not use network events/synced variables, Manual for intended explicit synchronization, Continuous only when continuous synchronization is intended. Do not choose a mode solely to suppress a warning.
- **Avoid NoVariableSync for new authoring.** It is a UdonSharp abstraction without a native Udon mode; the stored Manual/Continuous result depends on context. The add API rejects it. Existing uses are audited, not automatically converted to None (which changes network-event behavior).
- Any/unspecified attributes require an explicit `syncMode` argument on add. No fallback selects Continuous. An explicit argument must match a concrete class attribute; it cannot override one.
- **Prefab Mode is a separate scope.** SDK scene updates handling None do not prove the manager automatically runs on Prefab contents. Audit compares the attribute and raw stored mode. Before placing instances, explicitly apply the declared concrete mode in the original Prefab with the window's Apply button or `tonbo_udon_apply_declared_sync` / `UdonSharpAuthoring.ApplyDeclaredSyncMode`, save and reload. This targeted Undo operation does not invoke the global SDK manager, copy variables, alter siblings or save automatically. It rejects instance repair so the source is fixed first.

## Audit/clean

Use `Tools > TonboWorkshop > UdonSharp Authoring`, or audit then cleanup with its exact freshness token. Scope is the active scene or current Prefab Mode. Cleanup uses Undo, checks all C# serialized values/references and backing settings before/after, preserves the three migration markers, and **does not save**. It blocks unsupported property snapshots instead of assuming equivalence.

Only a unique, correctly paired C# proxy, matching program/class and supported modern data version 2 is eligible. Udon Graph, missing proxy, pre-migration 0.x, unknown future versions, pending instance migration and legacy prefab migration carriers are retained. Use the official SDK migration first; never invent a default proxy and erase the old table. A nonempty Base64 string holding only markers is normal.

Clean original prefab assets in **Prefab Mode first**, then variants/nested assets, then scenes; audit after each reload. A legacy source can require minimal cache overrides on a modern instance: do not blindly revert the two cache properties or remove `serializationData`, `Prefab`, `PrefabModifications`, proxy/backing links or serialized programs. Cleanup preserves marker overrides rather than promising zero overrides. Full scene/prefab saves can normalize unrelated Editor data; review the saved diff and retain backups/VCS. This tool intentionally leaves saving to the normal Editor workflow.

`inherited-redundant` entries route to `sourceAssetPath`; they are not cleanup candidates in the instance scope. Otherwise stripping every inherited table would create new overrides just to hide source data. Guarded editing can leave an existing modern cache unchanged while editing C# values; cleanup is a separate operation at the correct source scope.

For a project-wide pass, enumerate scene/prefab assets and process explicit scopes; do not open/replace dirty scenes automatically. Audit/cleanup uses only loaded contents; it does not silently migrate or rewrite every asset in the project. Temporary evidence goes in ignored `LocalOnly`/`Library`, temporary Editor harnesses in `Editor/LocalOnly` and out of Assets afterward.

Run `scripts/check_editor_sources.py <project>/Assets` when authoring/reviewing Editor tools. Findings are conservative review prompts, not a C# control-flow proof; inspect Play/build/upgrade guards. Current SDK behavior takes precedence over old prose in installed skills or web docs.

## SDK版が違う場合

**通常の選択**

SDK版は作業開始時に読む。通常のruntimeコード追加・変更は、対象projectでのcompileを基本とし、版が違うだけでSDK全体の調査を始めない。

**例外条件**

- 永続UdonSharpの追加・編集用Editor工具を変える場合は、追加APIと保存値の正本に関係する分岐を読む。
- 同期modeの保存を変える場合は、属性と保存されたmodeを扱う経路を読む。
- cache cleanup・旧データ移行では、データversion・marker・proxy/backing・Prefab継承に関係する分岐を確認する。未対応形式は保持し、読取監査に留める。
- 対象版で既存工具が失敗する場合は、依頼範囲内で互換対応を行い、影響しないSDK領域まで調べない。

**完了条件**

通常変更はcompileと対象動作の確認で完了する。内部保存を扱う変更は、対象値・参照・同期mode・Prefab差分の意図しない変更がなく、保存／再読込後にも維持されることを確認する。知らない形式を削除して警告を消すことはしない。
