using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TonboWorkshop.UdonAuthoring;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.Udon;
using VRC.Udon.Common;
using Object = UnityEngine.Object;

// Opt-in fixture runner: copy under Assets/.../Editor/LocalOnly, never into the runtime install.
public static class UdonSharpAuthoringTests
{
    [Serializable] private sealed class Config { public string typeName; public string gameObjectReferenceField; public string noneTypeName; }
    [Serializable] private sealed class Results { public string unity; public string fixtureType; public List<string> passed = new List<string>(); public List<string> observations = new List<string>(); public string failure; public bool originalScenePreserved; }
    private const string Evidence = "LocalOnly/UdonSharpAuthoringTests";

    [MenuItem("Tools/TonboWorkshop/LocalOnly/Run UdonSharp Authoring Tests")]
    public static void Run()
    {
        UdonSharpAuthoring.RequireEditMode();
        if (PrefabStageUtility.GetCurrentPrefabStage() != null) throw new InvalidOperationException("Leave Prefab Mode before running isolated tests.");
        var config = JsonUtility.FromJson<Config>(File.ReadAllText(Evidence + "/config.json"));
        var type = TypeCache.GetTypesDerivedFrom<UdonSharpBehaviour>().Single(t => t.FullName == config.typeName);
        var previous = SceneManager.GetActiveScene();
        var previousDirty = previous.isDirty;
        var result = new Results { unity = Application.unityVersion, fixtureType = config.typeName };
        var scratch = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scratch);
        string assetFolder = "Assets/TonboWorkshop/Editor/LocalOnly/UdonAuthoringFixture-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(assetFolder);
        GameObject loaded = null;
        try
        {
            bool choiceRejected = false;
            try { UdonSharpAuthoring.ResolveSyncMode(BehaviourSyncMode.Any); } catch (InvalidOperationException) { choiceRejected = true; }
            Check(result, "any_has_no_implicit_continuous_fallback", choiceRejected);
            choiceRejected = false;
            try { UdonSharpAuthoring.ResolveSyncMode(BehaviourSyncMode.NoVariableSync, VRC.SDKBase.Networking.SyncType.Manual); } catch (InvalidOperationException) { choiceRejected = true; }
            Check(result, "new_no_variable_sync_rejected_by_policy", choiceRejected);
            Check(result, "any_can_explicitly_select_manual", UdonSharpAuthoring.ResolveSyncMode(BehaviourSyncMode.Any, VRC.SDKBase.Networking.SyncType.Manual) == VRC.SDKBase.Networking.SyncType.Manual);
            Check(result, "continuous_requires_explicit_choice_or_attribute", UdonSharpAuthoring.ResolveSyncMode(BehaviourSyncMode.Any, VRC.SDKBase.Networking.SyncType.Continuous) == VRC.SDKBase.Networking.SyncType.Continuous && UdonSharpAuthoring.ResolveSyncMode(BehaviourSyncMode.Continuous) == VRC.SDKBase.Networking.SyncType.Continuous);
            choiceRejected = false;
            try { UdonSharpAuthoring.ResolveSyncMode(BehaviourSyncMode.None, VRC.SDKBase.Networking.SyncType.Continuous); } catch (ArgumentException) { choiceRejected = true; }
            Check(result, "explicit_mode_cannot_override_fixed_attribute", choiceRejected);
            var root = new GameObject("AuthoringFixture");
            var target = new GameObject("ReferenceTarget");
            target.transform.SetParent(root.transform);
            var proxy = UdonSharpAuthoring.Add(root, type, VRC.SDKBase.Networking.SyncType.Manual);
            var backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy);
            var roots = new[] { root };
            Check(result, "add_without_duplicate_variables", UdonSharpAuthoring.Inspect(backing).classification == "metadata-only");
            UdonSharpAuthoring.Edit(proxy, s => s.FindProperty(config.gameObjectReferenceField).objectReferenceValue = target);
            Check(result, "edit_reference_without_duplicate_variables", Reference(proxy, config) == target && UdonSharpAuthoring.UserSymbols(backing).Length == 0);

            bool rejected = false;
            try { UdonSharpAuthoringSkills.Edit(proxy.GetInstanceID(), "_udonSharpBackingUdonBehaviour", "null"); }
            catch (ArgumentException) { rejected = true; }
            Check(result, "adapter_rejects_internal_fields", rejected && UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy) == backing);
            rejected = false;
            try { UdonSharpAuthoringSkills.Edit(proxy.GetInstanceID(), config.gameObjectReferenceField, "{\"instanceId\":2147483647}"); }
            catch (ArgumentException) { rejected = true; }
            Check(result, "adapter_rejects_unresolved_reference", rejected && Reference(proxy, config) == target);
            UdonSharpAuthoringSkills.Edit(proxy.GetInstanceID(), config.gameObjectReferenceField, "{\"instanceId\":" + target.GetInstanceID() + "}");
            Check(result, "adapter_sets_reference_without_cache", Reference(proxy, config) == target && UdonSharpAuthoring.UserSymbols(backing).Length == 0);

            // Deliberately reproduce the old Editor-tool mistake in this isolated fixture.
            UdonSharpEditorUtility.CopyProxyToUdon(proxy);
            backing.publicVariables.TryAddVariable(new UdonVariable<bool>(UdonSharpAuthoring.PersistenceKey, false));
            backing.publicVariables.TryAddVariable(new UdonVariable<bool>(UdonSharpAuthoring.SceneUpgradeKey, true));
            ((ISerializationCallbackReceiver)backing).OnBeforeSerialize();
            var preview = UdonSharpAuthoring.Audit(roots, "fixture");
            Check(result, "copy_reproduces_duplicate_cache", preview.candidates == 1 && UdonSharpAuthoring.Inspect(backing).objectReferences > 0);
            var settings = UdonSharpAuthoring.SettingsToken(roots);
            var cleaned = UdonSharpAuthoring.Clean(roots, "fixture", preview.token);
            Check(result, "cleanup_preserves_settings_and_reference", cleaned.changed == 1 && cleaned.candidates == 0 && UdonSharpAuthoring.SettingsToken(roots) == settings && Reference(proxy, config) == target);
            Check(result, "cleanup_preserves_version_and_scene_markers", backing.publicVariables.TryGetVariableValue<int>(UdonSharpAuthoring.VersionKey, out int ver) && ver == 2 && backing.publicVariables.TryGetVariableValue<bool>(UdonSharpAuthoring.SceneUpgradeKey, out bool done) && done && backing.publicVariables.TryGetVariableValue<bool>(UdonSharpAuthoring.PersistenceKey, out bool carrier) && !carrier);
            Check(result, "cleanup_rebuilds_reference_cache", UdonSharpAuthoring.Inspect(backing).objectReferences == 0);
            Undo.PerformUndo();
            Check(result, "cleanup_undo_restores_live_table", UdonSharpAuthoring.UserSymbols(backing).Length > 0 && Reference(proxy, config) == target);
            Undo.PerformRedo();
            Check(result, "cleanup_redo_restores_clean_table", UdonSharpAuthoring.UserSymbols(backing).Length == 0 && Reference(proxy, config) == target);
            preview = UdonSharpAuthoring.Audit(roots, "fixture");
            Check(result, "cleanup_idempotent", UdonSharpAuthoring.Clean(roots, "fixture", preview.token).changed == 0);

            UdonSharpAuthoring.Edit(proxy, s => s.FindProperty(config.gameObjectReferenceField).objectReferenceValue = null);
            rejected = false;
            try { UdonSharpAuthoring.Clean(roots, "fixture", preview.token); }
            catch (InvalidOperationException) { rejected = true; }
            Check(result, "stale_preview_rejected", rejected);
            UdonSharpAuthoring.Edit(proxy, s => s.FindProperty(config.gameObjectReferenceField).objectReferenceValue = target);
            rejected = false;
            try { UdonSharpAuthoring.Edit(proxy, s => UdonSharpEditorUtility.CopyProxyToUdon(proxy)); }
            catch (InvalidOperationException) { rejected = true; }
            Check(result, "guard_rolls_back_accidental_copy", rejected && UdonSharpAuthoring.UserSymbols(backing).Length == 0 && Reference(proxy, config) == target);

            var savedTable = backing.publicVariables;
            var legacy = new UdonVariableTable();
            legacy.TryAddVariable(new UdonVariable<int>(UdonSharpAuthoring.VersionKey, 0));
            legacy.TryAddVariable(new UdonVariable<GameObject>("legacyReference", target));
            backing.publicVariables = legacy;
            ((ISerializationCallbackReceiver)backing).OnBeforeSerialize();
            preview = UdonSharpAuthoring.Audit(roots, "fixture");
            Check(result, "legacy_0x_data_retained", preview.candidates == 0 && UdonSharpAuthoring.Clean(roots, "fixture", preview.token).changed == 0 && backing.publicVariables.TryGetVariableValue<GameObject>("legacyReference", out var oldReference) && oldReference == target);
            legacy.TrySetVariableValue(UdonSharpAuthoring.VersionKey, 2);
            legacy.TryAddVariable(new UdonVariable<bool>(UdonSharpAuthoring.PersistenceKey, true));
            Check(result, "legacy_migration_carrier_retained", !UdonSharpAuthoring.Inspect(backing).canClean);
            backing.publicVariables = savedTable;
            ((ISerializationCallbackReceiver)backing).OnBeforeSerialize();

            var graph = new GameObject("UnmanagedUdon").AddComponent<UdonBehaviour>();
            graph.publicVariables.TryAddVariable(new UdonVariable<GameObject>("graphReference", target));
            Check(result, "udon_graph_data_retained", UdonSharpAuthoring.Inspect(graph).classification == "unmanaged" && !UdonSharpAuthoring.Inspect(graph).canClean);
            Object.DestroyImmediate(graph.gameObject);

            var autoSave = typeof(PrefabStage).GetProperty("autoSave", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Check(result, "prefab_autosave_guard_api_available", autoSave != null && autoSave.PropertyType == typeof(bool));

            // Exercise actual prefab serialization/import/reload without opening or saving the user's scene.
            UdonSharpEditorUtility.CopyProxyToUdon(proxy);
            string prefabPath = assetFolder + "/Fixture.prefab";
            if (!PrefabUtility.SaveAsPrefabAsset(root, prefabPath)) throw new IOException("Fixture prefab save failed.");
            var inherited = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath), scratch);
            var inheritedProxy = inherited.GetComponent(type) as UdonSharpBehaviour;
            var inheritedBacking = UdonSharpEditorUtility.GetBackingUdonBehaviour(inheritedProxy);
            Check(result, "inherited_cache_routes_to_source_without_new_override", UdonSharpAuthoring.Inspect(inheritedBacking).classification == "inherited-redundant" && !UdonSharpAuthoring.Inspect(inheritedBacking).canClean);
            int inheritedSymbols = UdonSharpAuthoring.UserSymbols(inheritedBacking).Length;
            UdonSharpAuthoring.Edit(inheritedProxy, s => s.FindProperty(config.gameObjectReferenceField).objectReferenceValue = null);
            Check(result, "edit_does_not_add_to_existing_inherited_cache", UdonSharpAuthoring.UserSymbols(inheritedBacking).Length == inheritedSymbols && Reference(inheritedProxy, config) == null);
            Object.DestroyImmediate(inherited);
            loaded = PrefabUtility.LoadPrefabContents(prefabPath);
            var loadedProxy = loaded.GetComponent(type) as UdonSharpBehaviour;
            var loadedBacking = UdonSharpEditorUtility.GetBackingUdonBehaviour(loadedProxy);
            var prefabRoots = new[] { loaded };
            preview = UdonSharpAuthoring.Audit(prefabRoots, prefabPath);
            Check(result, "prefab_duplicate_detected_after_reload", preview.candidates == 1);
            cleaned = UdonSharpAuthoring.Clean(prefabRoots, prefabPath, preview.token);
            Check(result, "prefab_cleanup_preserves_reference", cleaned.changed == 1 && Reference(loadedProxy, config) == loaded.transform.Find("ReferenceTarget").gameObject);
            PrefabUtility.SaveAsPrefabAsset(loaded, prefabPath);
            PrefabUtility.UnloadPrefabContents(loaded); loaded = null;
            loaded = PrefabUtility.LoadPrefabContents(prefabPath);
            loadedProxy = loaded.GetComponent(type) as UdonSharpBehaviour;
            loadedBacking = UdonSharpEditorUtility.GetBackingUdonBehaviour(loadedProxy);
            Check(result, "prefab_clean_values_and_reference_survive_reload", UdonSharpAuthoring.UserSymbols(loadedBacking).Length == 0 && Reference(loadedProxy, config) == loaded.transform.Find("ReferenceTarget").gameObject);
            PrefabUtility.SaveAsPrefabAsset(loaded, prefabPath);
            string stable = File.ReadAllText(prefabPath);
            PrefabUtility.UnloadPrefabContents(loaded); loaded = null;
            loaded = PrefabUtility.LoadPrefabContents(prefabPath);
            PrefabUtility.SaveAsPrefabAsset(loaded, prefabPath);
            Check(result, "prefab_repeated_save_has_no_churn", stable == File.ReadAllText(prefabPath));
            // Legacy prefab sources may still carry data; a modern nested instance needs its own
            // marker override even after its user-variable cache has been cleaned.
            loadedProxy = loaded.GetComponent(type) as UdonSharpBehaviour;
            loadedBacking = UdonSharpEditorUtility.GetBackingUdonBehaviour(loadedProxy);
            loadedBacking.publicVariables.TrySetVariableValue(UdonSharpAuthoring.PersistenceKey, true);
            loadedBacking.publicVariables.RemoveVariable(UdonSharpAuthoring.SceneUpgradeKey);
            UdonSharpEditorUtility.CopyProxyToUdon(loadedProxy);
            PrefabUtility.SaveAsPrefabAsset(loaded, prefabPath);
            PrefabUtility.UnloadPrefabContents(loaded); loaded = null;
            var wrapper = new GameObject("NestedLegacySourceFixture");
            var nested = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath), scratch);
            nested.transform.SetParent(wrapper.transform);
            var nestedProxy = nested.GetComponent(type) as UdonSharpBehaviour;
            var nestedBacking = UdonSharpEditorUtility.GetBackingUdonBehaviour(nestedProxy);
            nestedBacking.publicVariables.TrySetVariableValue(UdonSharpAuthoring.PersistenceKey, false);
            nestedBacking.publicVariables.TryAddVariable(new UdonVariable<bool>(UdonSharpAuthoring.SceneUpgradeKey, true));
            UdonSharpEditorUtility.CopyProxyToUdon(nestedProxy);
            ((ISerializationCallbackReceiver)nestedBacking).OnBeforeSerialize();
            PrefabUtility.RecordPrefabInstancePropertyModifications(nestedBacking);
            string wrapperPath = assetFolder + "/Nested.prefab";
            PrefabUtility.SaveAsPrefabAsset(wrapper, wrapperPath);
            Object.DestroyImmediate(wrapper);
            loaded = PrefabUtility.LoadPrefabContents(wrapperPath);
            nestedProxy = loaded.GetComponentInChildren(type) as UdonSharpBehaviour;
            nestedBacking = UdonSharpEditorUtility.GetBackingUdonBehaviour(nestedProxy);
            var nestedRoots = new[] { loaded };
            preview = UdonSharpAuthoring.Audit(nestedRoots, wrapperPath);
            Check(result, "modern_nested_instance_of_legacy_carrier_is_eligible", preview.candidates == 1);
            cleaned = UdonSharpAuthoring.Clean(nestedRoots, wrapperPath, preview.token);
            Check(result, "nested_cleanup_keeps_minimal_marker_override", cleaned.changed == 1 && nestedBacking.publicVariables.TryGetVariableValue<bool>(UdonSharpAuthoring.PersistenceKey, out bool instanceCarrier) && !instanceCarrier && nestedBacking.publicVariables.TryGetVariableValue<bool>(UdonSharpAuthoring.SceneUpgradeKey, out bool instanceUpgraded) && instanceUpgraded && new SerializedObject(nestedBacking).FindProperty("serializedPublicVariablesBytesString").prefabOverride);
            PrefabUtility.SaveAsPrefabAsset(loaded, wrapperPath);
            PrefabUtility.UnloadPrefabContents(loaded); loaded = null;
            loaded = PrefabUtility.LoadPrefabContents(wrapperPath);
            nestedProxy = loaded.GetComponentInChildren(type) as UdonSharpBehaviour;
            nestedBacking = UdonSharpEditorUtility.GetBackingUdonBehaviour(nestedProxy);
            Check(result, "nested_marker_override_and_reference_survive_reload", UdonSharpAuthoring.UserSymbols(nestedBacking).Length == 0 && nestedBacking.publicVariables.TryGetVariableValue<bool>(UdonSharpAuthoring.SceneUpgradeKey, out instanceUpgraded) && instanceUpgraded && Reference(nestedProxy, config) == nestedProxy.transform.Find("ReferenceTarget").gameObject);
            ProbeSyncUpdate(result, type);
            ProbePrefabNone(result, config.noneTypeName, assetFolder, scratch);
        }
        catch (Exception e) { result.failure = e.ToString(); Debug.LogException(e); }
        finally
        {
            if (loaded) PrefabUtility.UnloadPrefabContents(loaded);
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scratch, true);
            AssetDatabase.DeleteAsset(assetFolder);
            // The fixture's SDK setup delayCalls refer only to its destroyed objects.
            result.originalScenePreserved = previous.isLoaded && previous.isDirty == previousDirty && SceneManager.GetActiveScene() == previous;
            File.WriteAllText(Evidence + "/results.json", JsonUtility.ToJson(result, true));
            Debug.Log("[UdonSharpAuthoringTests] " + result.passed.Count + " passed; failure=" + result.failure + "; originalScenePreserved=" + result.originalScenePreserved);
        }
    }

    private static Object Reference(UdonSharpBehaviour proxy, Config config) => new SerializedObject(proxy).FindProperty(config.gameObjectReferenceField).objectReferenceValue;
    private static void ProbePrefabNone(Results result, string typeName, string folder, Scene scratch)
    {
        if (string.IsNullOrEmpty(typeName)) { result.observations.Add("prefab_none_probe_skipped: configure an existing compiled None class with no Edit-mode side effects"); return; }
        var type = TypeCache.GetTypesDerivedFrom<UdonSharpBehaviour>().Single(t => t.FullName == typeName);
        var root = new GameObject("NoneSourceFixture");
        var proxy = UdonSharpAuthoring.Add(root, type);
        var backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy);
        Check(result, "none_add_applies_concrete_mode_without_inspector", new SerializedObject(backing).FindProperty("_syncMethod").intValue == (int)VRC.SDKBase.Networking.SyncType.None);
        var serialized = new SerializedObject(backing);
        serialized.FindProperty("_syncMethod").intValue = (int)VRC.SDKBase.Networking.SyncType.Manual;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        string path = folder + "/None.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        var contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var previewBacking = UdonSharpEditorUtility.GetBackingUdonBehaviour(contents.GetComponent(type) as UdonSharpBehaviour);
            var manager = typeof(UdonSharpEditorUtility).Assembly.GetType("UdonSharpEditor.UdonSharpEditorManager");
            var enumerate = manager.GetMethod("GetAllUdonBehaviours", BindingFlags.Static | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            var sceneBackings = (List<UdonBehaviour>)enumerate.Invoke(null, null);
            Check(result, "prefab_preview_is_not_in_manager_scene_scan", !sceneBackings.Contains(previewBacking));
            Check(result, "none_source_mismatch_is_audited", UdonSharpAuthoring.Inspect(previewBacking).syncNeedsApply);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
        Check(result, "explicit_none_repair_changes_only_declared_mode", UdonSharpAuthoring.ApplyDeclaredSyncMode(proxy) && UdonSharpAuthoring.UserSymbols(backing).Length == 0);
        Undo.PerformUndo();
        Check(result, "none_repair_undo_restores_stored_mode", new SerializedObject(backing).FindProperty("_syncMethod").intValue == (int)VRC.SDKBase.Networking.SyncType.Manual);
        Undo.PerformRedo();
        Check(result, "none_repair_redo_and_idempotence", new SerializedObject(backing).FindProperty("_syncMethod").intValue == (int)VRC.SDKBase.Networking.SyncType.None && !UdonSharpAuthoring.ApplyDeclaredSyncMode(proxy));
        PrefabUtility.SaveAsPrefabAsset(root, path);
        contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var reloaded = UdonSharpEditorUtility.GetBackingUdonBehaviour(contents.GetComponent(type) as UdonSharpBehaviour);
            Check(result, "prefab_none_survives_save_reload", new SerializedObject(reloaded).FindProperty("_syncMethod").intValue == (int)VRC.SDKBase.Networking.SyncType.None);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), scratch);
        var instanceBacking = UdonSharpEditorUtility.GetBackingUdonBehaviour(instance.GetComponent(type) as UdonSharpBehaviour);
        var mode = new SerializedObject(instanceBacking).FindProperty("_syncMethod");
        Check(result, "placed_none_prefab_needs_no_sync_override", mode.intValue == (int)VRC.SDKBase.Networking.SyncType.None && !mode.prefabOverride);
    }
    private static void ProbeSyncUpdate(Results results, Type fixtureType)
    {
        var clear = typeof(EditorSceneManager).GetMethod("ClearSceneDirtiness", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        var manager = typeof(UdonSharpEditorUtility).Assembly.GetType("UdonSharpEditor.UdonSharpEditorManager");
        var update = manager?.GetMethod("UpdateSyncModes", BindingFlags.Static | BindingFlags.NonPublic);
        if (clear == null || update == null) { results.observations.Add("sync_probe_skipped: cannot safely restore scene dirtiness / missing SDK method"); return; }
        var scenes = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).ToDictionary(s => s, s => s.isDirty);
        var go = new GameObject("IsolatedSyncProbe");
        var manualProgram = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
        var noVariableProgram = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
        try
        {
            var original = UdonSharpProgramAsset.GetAllUdonSharpPrograms().First(p => p && p.GetClass() == fixtureType);
            manualProgram.sourceCsScript = original.sourceCsScript;
            manualProgram.behaviourSyncMode = BehaviourSyncMode.Manual;
            noVariableProgram.sourceCsScript = original.sourceCsScript;
            noVariableProgram.behaviourSyncMode = BehaviourSyncMode.NoVariableSync;
            var a = go.AddComponent<UdonBehaviour>();
            var b = go.AddComponent<UdonBehaviour>();
            a.programSource = manualProgram; b.programSource = noVariableProgram;
            foreach (var backing in new[] { a, b })
            {
#pragma warning disable CS0618
                backing.SynchronizePosition = false;
#pragma warning restore CS0618
                var serialized = new SerializedObject(backing);
                serialized.FindProperty("_syncMethod").intValue = (int)VRC.SDKBase.Networking.SyncType.Manual;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            var modes = new List<string>();
            for (int i = 0; i < 2; i++)
            {
                update.Invoke(null, new object[] { new List<UdonBehaviour> { a, b } });
                modes.Add(string.Join("/", new[] { a, b }.Select(u => new SerializedObject(u).FindProperty("_syncMethod").intValue.ToString())));
            }
            results.observations.Add("actual_UpdateSyncModes_Manual+NoVariableSync_after_two_calls: " + string.Join(" -> ", modes) + "; Manual=" + (int)VRC.SDKBase.Networking.SyncType.Manual + "; Continuous=" + (int)VRC.SDKBase.Networking.SyncType.Continuous);
            manualProgram.behaviourSyncMode = BehaviourSyncMode.Any;
            foreach (var backing in new[] { a, b })
            {
                var serialized = new SerializedObject(backing);
                serialized.FindProperty("_syncMethod").intValue = (int)VRC.SDKBase.Networking.SyncType.Manual;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            bool rejected = false;
            try { UdonSharpAuthoring.Add(go, fixtureType, VRC.SDKBase.Networking.SyncType.Manual); } catch (InvalidOperationException) { rejected = true; }
            Check(results, "effective_manual_any_with_nvs_rejected", rejected);
            Object.DestroyImmediate(b);
            manualProgram.behaviourSyncMode = BehaviourSyncMode.None;
            update.Invoke(null, new object[] { new List<UdonBehaviour> { a } });
            Check(results, "none_attribute_applied_without_inspector", new SerializedObject(a).FindProperty("_syncMethod").intValue == (int)VRC.SDKBase.Networking.SyncType.None);
        }
        finally
        {
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(manualProgram); Object.DestroyImmediate(noVariableProgram);
            foreach (var pair in scenes) if (!pair.Value && pair.Key.IsValid() && pair.Key.isLoaded) clear.Invoke(null, new object[] { pair.Key });
        }
    }
    private static void Check(Results results, string name, bool passed)
    {
        if (!passed) throw new InvalidOperationException("FAILED: " + name);
        results.passed.Add(name);
    }
}
