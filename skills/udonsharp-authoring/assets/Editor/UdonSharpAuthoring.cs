using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.Udon;
using VRC.Udon.Common;
using VRC.Udon.Common.Interfaces;
using VRC.Udon.Serialization.OdinSerializer;
using Object = UnityEngine.Object;

namespace TonboWorkshop.UdonAuthoring
{
    /// <summary>Editor authoring only. The persistent C# behaviour owns authored values.</summary>
    public static class UdonSharpAuthoring
    {
        public const string VersionKey = "___UdonSharpBehaviourVersion___";
        public const string PersistenceKey = "___UdonSharpBehaviourPersistDataFromUpgrade___";
        public const string SceneUpgradeKey = "___UdonSharpBehaviourHasDoneSceneUpgrade___";
        private static readonly string[] MarkerKeys = { VersionKey, PersistenceKey, SceneUpgradeKey };
        private const string BytesField = "serializedPublicVariablesBytesString";
        private const string ObjectsField = "publicVariablesUnityEngineObjects";

        [Serializable]
        public sealed class Entry
        {
            public int instanceId;
            public int proxyInstanceId;
            public string typeName;
            public string sourceAssetPath;
            public string path;
            public string classification;
            public string reason;
            public int version;
            public string[] userSymbols;
            public int bytesLength;
            public int objectReferences;
            public string rawSyncMode;
            public string declaredSyncMode;
            public string expectedSyncMode;
            public bool syncNeedsApply;
            public bool canApplyDeclaredSync;
            public string[] warnings;
            public string[] prefabMetadataOverrides;
            public bool canClean;
        }

        [Serializable]
        public sealed class Report
        {
            public string scope;
            public string token;
            public Entry[] entries;
            public int candidates;
            public int changed;
            public bool saved;
        }

        public static void RequireEditMode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("Wait for import/compilation and use Edit mode.");
        }

        public static GameObject[] CurrentRoots()
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null) return new[] { stage.prefabContentsRoot };
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("No loaded active scene.");
            return scene.GetRootGameObjects();
        }

        public static string CurrentScope()
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            return stage != null ? stage.assetPath : UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        }

        public static UdonBehaviour[] Backings(IEnumerable<GameObject> roots) => roots
            .SelectMany(r => r.GetComponentsInChildren<UdonBehaviour>(true)).Distinct().ToArray();

        public static string[] UserSymbols(UdonBehaviour backing) => backing.publicVariables.VariableSymbols
            .Where(s => !MarkerKeys.Contains(s)).OrderBy(s => s, StringComparer.Ordinal).ToArray();

        // Do not use SyncMethod here: its getter changes Unknown to a concrete mode.
        private static string RawSync(UdonBehaviour backing)
        {
            var field = new SerializedObject(backing).FindProperty("_syncMethod");
            return field == null ? "unsupported" : field.intValue.ToString(CultureInfo.InvariantCulture);
        }

        public static Entry Inspect(UdonBehaviour backing)
        {
            var fields = new SerializedObject(backing);
            var bytes = fields.FindProperty(BytesField);
            var refs = fields.FindProperty(ObjectsField);
            var entry = new Entry {
                instanceId = backing.GetInstanceID(), path = HierarchyPath(backing.transform),
                userSymbols = UserSymbols(backing), bytesLength = bytes?.stringValue.Length ?? -1,
                objectReferences = refs?.arraySize ?? -1, rawSyncMode = RawSync(backing),
                prefabMetadataOverrides = Array.Empty<string>(),
                classification = "unmanaged", reason = "Udon Graph or missing UdonSharp program; keep its variable table."
            };
            var program = backing.programSource as UdonSharpProgramAsset;
            entry.declaredSyncMode = program ? program.behaviourSyncMode.ToString() : "not UdonSharp";
            var warnings = new List<string>();
            if (program && program.behaviourSyncMode == BehaviourSyncMode.NoVariableSync)
                warnings.Add("NoVariableSync is a UdonSharp abstraction, not a native Udon sync mode. Avoid it for new authoring; choose None/Manual/Continuous explicitly after checking network-event requirements. Existing data is retained.");
            if (program && TryFixedSyncMode(program.behaviourSyncMode, out var expectedMode))
            {
                entry.expectedSyncMode = expectedMode.ToString();
                entry.syncNeedsApply = entry.rawSyncMode != ((int)expectedMode).ToString(CultureInfo.InvariantCulture);
                if (entry.syncNeedsApply) warnings.Add("Declared sync mode is not applied to the stored backing. Prefab Mode cannot rely on UpdateSyncModes auto-running. Apply the declared mode in the source Prefab before placing instances.");
            }
            var siblings = backing.GetComponents<UdonBehaviour>().Select(b => b.programSource)
                .OfType<UdonSharpProgramAsset>().Select(p => p.behaviourSyncMode).ToArray();
            bool effectiveManual = backing.GetComponents<UdonBehaviour>().Any(b =>
                (!(b.programSource is UdonSharpProgramAsset p) || p.behaviourSyncMode != BehaviourSyncMode.NoVariableSync) &&
                RawSync(b) == ((int)VRC.SDKBase.Networking.SyncType.Manual).ToString());
            if ((siblings.Contains(BehaviourSyncMode.Manual) || effectiveManual) && siblings.Contains(BehaviourSyncMode.NoVariableSync))
                warnings.Add("Manual + NoVariableSync on one GameObject: SDK 3.10.5 UpdateSyncModes can repeatedly rewrite modes/dirty scenes. Verify the installed SDK; do not change attributes automatically.");
            var fixedModes = siblings.Where(m => m == BehaviourSyncMode.Manual || m == BehaviourSyncMode.Continuous).Distinct().ToArray();
            if (fixedModes.Length > 1) warnings.Add("Manual and Continuous conflict on one GameObject.");
            entry.warnings = warnings.ToArray();
            if (!program) return entry;
            entry.classification = "blocked";
            if (bytes == null || refs == null) { entry.reason = "Unsupported backing serialization schema."; return entry; }
            var proxies = backing.GetComponents<UdonSharpBehaviour>()
                .Where(p => UdonSharpEditorUtility.GetBackingUdonBehaviour(p) == backing).ToArray();
            if (proxies.Length != 1 || program.GetClass() != proxies[0].GetType())
            { entry.reason = "Missing/ambiguous proxy or program mismatch. Run the official SDK upgrade/repair first."; return entry; }
            entry.proxyInstanceId = proxies[0].GetInstanceID();
            entry.typeName = proxies[0].GetType().FullName;
            var proxyFields = new SerializedObject(proxies[0]);
            entry.prefabMetadataOverrides = new[] { "serializationData.Prefab", "serializationData.PrefabModifications.Array.size", "serializationData.PrefabModificationsReferencedUnityObjects.Array.size" }
                .Where(path => proxyFields.FindProperty(path)?.prefabOverride == true).ToArray();
            if (!backing.publicVariables.TryGetVariableValue<int>(VersionKey, out int version) || version != 2)
            { entry.version = version; entry.reason = "Not the supported modern data version 2. Legacy data may be authoritative; migrate with the SDK first."; return entry; }
            entry.version = version;
            foreach (var key in MarkerKeys.Where(k => k != VersionKey))
                if (backing.publicVariables.VariableSymbols.Contains(key) &&
                    !backing.publicVariables.TryGetVariableValue<bool>(key, out _))
                { entry.reason = "Unexpected migration marker type; keep the data."; return entry; }
            if (backing.publicVariables.TryGetVariableValue<bool>(PersistenceKey, out bool carrier) && carrier)
            { entry.reason = "Legacy prefab migration carrier: descendants may still need these values. Finish SDK migration before cleanup."; return entry; }
            if (PrefabUtility.IsPartOfPrefabInstance(backing) &&
                (!backing.publicVariables.TryGetVariableValue<bool>(SceneUpgradeKey, out bool upgraded) || !upgraded))
            {
                var source = PrefabUtility.GetCorrespondingObjectFromSource(backing);
                var modifications = PrefabUtility.GetPropertyModifications(backing);
                bool sourceNeedsPersistence = source && source.publicVariables.TryGetVariableValue<bool>(PersistenceKey, out bool sourceCarrier) && sourceCarrier;
                bool hasObjectOverrides = modifications != null && modifications.Any(m => m.propertyPath.StartsWith(ObjectsField, StringComparison.Ordinal));
                if (sourceNeedsPersistence && hasObjectOverrides)
                { entry.reason = "Prefab instance upgrade is incomplete; retain the table and object-reference overrides."; return entry; }
            }
            entry.classification = entry.userSymbols.Length != 0 || entry.objectReferences != 0 ? "redundant" : "metadata-only";
            entry.reason = entry.classification == "redundant" ? "Modern C# proxy owns the values; preserve migration markers and rebuild only the backing cache." : "Keep migration metadata; an empty Base64 string is not the goal.";
            entry.canClean = entry.classification == "redundant" && !EditorUtility.IsPersistent(backing);
            if (PrefabUtility.IsPartOfPrefabInstance(backing))
            {
                var source = PrefabUtility.GetCorrespondingObjectFromSource(backing);
                entry.sourceAssetPath = source ? AssetDatabase.GetAssetPath(source) : "";
                if (entry.classification == "redundant" && !HasCacheOverride(bytes) && !HasCacheOverride(refs))
                {
                    entry.classification = "inherited-redundant";
                    entry.canClean = false;
                    entry.reason = "Inherited cache: audit/clean the source prefab first. Do not create a new instance override just to hide source data.";
                }
            }
            if (EditorUtility.IsPersistent(backing)) entry.reason += " Open this asset in Prefab Mode to edit it.";
            entry.canApplyDeclaredSync = entry.syncNeedsApply && !EditorUtility.IsPersistent(backing) && !PrefabUtility.IsPartOfPrefabInstance(backing);
            return entry;
        }

        public static Report Audit(GameObject[] roots, string scope)
        {
            RequireEditMode();
            var backings = Backings(roots);
            var entries = backings.Select(Inspect).Concat(roots.SelectMany(r => r.GetComponentsInChildren<UdonSharpBehaviour>(true))
                .Where(p => !UdonSharpEditorUtility.GetBackingUdonBehaviour(p)).Select(p => new Entry {
                    instanceId = p.GetInstanceID(), path = HierarchyPath(p.transform), classification = "blocked",
                    reason = "Orphan C# proxy: missing backing UdonBehaviour. Repair with the SDK before editing.",
                    proxyInstanceId = p.GetInstanceID(), typeName = p.GetType().FullName,
                    userSymbols = Array.Empty<string>(), warnings = Array.Empty<string>(), prefabMetadataOverrides = Array.Empty<string>(), declaredSyncMode = "unknown", rawSyncMode = "missing"
                })).ToArray();
            return new Report { scope = scope, token = ScopeToken(roots), entries = entries, candidates = entries.Count(e => e.canClean) };
        }

        public static Report Clean(GameObject[] roots, string scope, string expectedToken)
        {
            RequireEditMode();
            if (PrefabStageUtility.GetCurrentPrefabStage() is var stage && stage != null && IsAutoSave(stage))
                throw new InvalidOperationException("Turn off Prefab Mode Auto Save before cleanup so the diff remains reviewable.");
            var report = Audit(roots, scope);
            if (string.IsNullOrEmpty(expectedToken) || report.token != expectedToken)
                throw new InvalidOperationException("The scope changed or no preview token was supplied. Audit again.");
            var targets = Backings(roots).Where(b => Inspect(b).canClean).ToArray();
            if (targets.Length == 0) return report;
            var settingsBefore = SettingsValues(roots);
            var originals = targets.ToDictionary(b => b, b => b.publicVariables);
            var markerBefore = targets.ToDictionary(b => b, MarkerSignature);
            // Materialize the old live tables before registering Undo; don't replace their contents in place.
            foreach (var b in targets) ((ISerializationCallbackReceiver)b).OnBeforeSerialize();
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Clean redundant UdonSharp backing variables");
            try
            {
                Undo.RegisterCompleteObjectUndo(targets.Cast<Object>().ToArray(), "Clean redundant UdonSharp backing variables");
                foreach (var b in targets)
                {
                    var table = new UdonVariableTable();
                    if (b.publicVariables.TryGetVariableValue<int>(VersionKey, out int version))
                        table.TryAddVariable(new UdonVariable<int>(VersionKey, version));
                    foreach (var key in MarkerKeys.Where(k => k != VersionKey))
                        if (b.publicVariables.TryGetVariableValue<bool>(key, out bool value))
                            table.TryAddVariable(new UdonVariable<bool>(key, value));
                    b.publicVariables = table;
                    ((ISerializationCallbackReceiver)b).OnBeforeSerialize();
                    EditorUtility.SetDirty(b);
                    // Keep minimal marker overrides when a legacy prefab source has different markers.
                    // Reverting these properties to the source can trigger a destructive re-upgrade.
                    PrefabUtility.RecordPrefabInstancePropertyModifications(b);
                    if (UserSymbols(b).Length != 0 || markerBefore[b] != MarkerSignature(b))
                        throw new InvalidOperationException("Variable/marker verification failed: " + b.name);
                }
                var settingsAfter = SettingsValues(roots);
                var differences = settingsBefore.Keys.Union(settingsAfter.Keys).Where(k =>
                    !settingsBefore.TryGetValue(k, out var oldValue) || !settingsAfter.TryGetValue(k, out var newValue) || oldValue != newValue).Take(8).ToArray();
                if (differences.Length != 0) throw new InvalidOperationException("Proxy values, references or backing configuration changed at: " + string.Join(", ", differences));
                foreach (var scene in targets.Select(b => b.gameObject.scene).Distinct())
                    if (scene.IsValid()) EditorSceneManager.MarkSceneDirty(scene);
                Undo.CollapseUndoOperations(group);
                var after = Audit(roots, scope);
                after.changed = targets.Length;
                return after;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                foreach (var pair in originals)
                    if (pair.Key) { pair.Key.publicVariables = pair.Value; ((ISerializationCallbackReceiver)pair.Key).OnBeforeSerialize(); }
                throw;
            }
        }

        public static UdonSharpBehaviour Add(GameObject gameObject, Type type, VRC.SDKBase.Networking.SyncType? syncMode = null)
        {
            RequireWritable(gameObject);
            if (type == null || type.IsAbstract || !typeof(UdonSharpBehaviour).IsAssignableFrom(type) || type == typeof(UdonSharpBehaviour))
                throw new ArgumentException("Specify a concrete UdonSharpBehaviour type.");
            var program = UdonSharpProgramAsset.GetAllUdonSharpPrograms().FirstOrDefault(p => p && p.GetClass() == type);
            if (!program || !program.SerializedProgramAsset) throw new InvalidOperationException("Compile this UdonSharp program successfully before adding it.");
            var requested = ResolveSyncMode(program.behaviourSyncMode, syncMode);
            ValidateSyncCombination(gameObject, requested == VRC.SDKBase.Networking.SyncType.None ? BehaviourSyncMode.None
                : requested == VRC.SDKBase.Networking.SyncType.Manual ? BehaviourSyncMode.Manual : BehaviourSyncMode.Continuous);
            var existing = gameObject.GetComponents<UdonBehaviour>().ToDictionary(b => b, b => Configuration(b) + TableToken(b));
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            try
            {
                foreach (var b in existing.Keys) Undo.RegisterCompleteObjectUndo(b, "Add UdonSharp behaviour");
                var proxy = UdonSharpUndo.AddComponent(gameObject, type);
                var backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy);
                if (backing)
                {
                    // Match declared fixed modes immediately; do not wait for an Inspector repair.
                    backing.SyncMethod = requested;
                }
                if (!backing || Inspect(backing).classification != "metadata-only")
                    throw new InvalidOperationException("SDK setup did not produce a clean modern backing behaviour.");
                foreach (var pair in existing)
                    if (pair.Value != Configuration(pair.Key) + TableToken(pair.Key)) throw new InvalidOperationException("Setup changed another UdonBehaviour's settings. Resolve sibling sync modes before adding this behaviour.");
                Undo.CollapseUndoOperations(group);
                return proxy;
            }
            catch { Undo.RevertAllDownToGroup(group); throw; }
        }

        public static VRC.SDKBase.Networking.SyncType ResolveSyncMode(BehaviourSyncMode declared, VRC.SDKBase.Networking.SyncType? explicitMode = null)
        {
            if (declared == BehaviourSyncMode.NoVariableSync)
                throw new InvalidOperationException("NoVariableSync is avoided by the authoring policy. Declare None/Manual/Continuous according to intended network behavior before adding this class.");
            if (explicitMode.HasValue && explicitMode != VRC.SDKBase.Networking.SyncType.None && explicitMode != VRC.SDKBase.Networking.SyncType.Manual && explicitMode != VRC.SDKBase.Networking.SyncType.Continuous)
                throw new ArgumentException("Choose None, Manual or Continuous explicitly.");
            if (TryFixedSyncMode(declared, out var fixedMode))
            {
                if (explicitMode.HasValue && explicitMode.Value != fixedMode) throw new ArgumentException("Explicit sync mode conflicts with the class attribute.");
                return fixedMode;
            }
            if (declared != BehaviourSyncMode.Any || !explicitMode.HasValue)
                throw new InvalidOperationException("Any/unspecified sync mode requires an explicit None/Manual/Continuous choice. Continuous is never selected as a fallback.");
            return explicitMode.Value;
        }

        private static bool TryFixedSyncMode(BehaviourSyncMode declared, out VRC.SDKBase.Networking.SyncType mode)
        {
            switch (declared)
            {
                case BehaviourSyncMode.None: mode = VRC.SDKBase.Networking.SyncType.None; return true;
                case BehaviourSyncMode.Manual: mode = VRC.SDKBase.Networking.SyncType.Manual; return true;
                case BehaviourSyncMode.Continuous: mode = VRC.SDKBase.Networking.SyncType.Continuous; return true;
                default: mode = VRC.SDKBase.Networking.SyncType.Unknown; return false;
            }
        }

        /// <summary>Explicit source repair; never relies on the SDK manager or an Inspector repaint.</summary>
        public static bool ApplyDeclaredSyncMode(UdonSharpBehaviour proxy)
        {
            if (!proxy) throw new ArgumentNullException(nameof(proxy));
            RequireWritable(proxy.gameObject);
            var backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy);
            if (!backing || !new[] { "metadata-only", "redundant", "inherited-redundant" }.Contains(Inspect(backing).classification))
                throw new InvalidOperationException("A verified modern proxy/backing pair is required.");
            if (PrefabUtility.IsPartOfPrefabInstance(backing))
                throw new InvalidOperationException("Apply sync settings in the source Prefab first; creating an instance override is not a source repair.");
            var program = (UdonSharpProgramAsset)backing.programSource;
            var requested = ResolveSyncMode(program.behaviourSyncMode);
            if (RawSync(backing) == ((int)requested).ToString(CultureInfo.InvariantCulture)) return false;
            ValidateSyncCombination(proxy.gameObject, program.behaviourSyncMode);
            var roots = new[] { proxy.gameObject };
            var before = SettingsValues(roots);
            before[backing.GetInstanceID() + ":UdonBehaviour:_syncMethod"] = ((int)requested).ToString(CultureInfo.InvariantCulture);
            var siblings = proxy.GetComponents<UdonBehaviour>();
            var tables = siblings.ToDictionary(b => b, TableToken);
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply declared UdonSharp sync mode");
            try
            {
                Undo.RegisterCompleteObjectUndo(siblings.Cast<Object>().ToArray(), "Apply declared UdonSharp sync mode");
                backing.SyncMethod = requested;
                var after = SettingsValues(roots);
                if (before.Count != after.Count || before.Any(p => !after.TryGetValue(p.Key, out var value) || p.Value != value) || tables.Any(p => p.Value != TableToken(p.Key)))
                    throw new InvalidOperationException("Sync repair would change sibling settings, proxy values or backing tables. Resolve sibling modes explicitly first.");
                EditorUtility.SetDirty(backing);
                PrefabUtility.RecordPrefabInstancePropertyModifications(backing);
                if (backing.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(backing.gameObject.scene);
                Undo.CollapseUndoOperations(group);
                return true;
            }
            catch { Undo.RevertAllDownToGroup(group); throw; }
        }

        /// <summary>Use for custom Editor tools. The callback edits the supplied C# SerializedObject only.</summary>
        public static void Edit(UdonSharpBehaviour proxy, Action<SerializedObject> edit)
        {
            if (!proxy) throw new ArgumentNullException(nameof(proxy));
            RequireWritable(proxy.gameObject);
            var backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy);
            if (!backing || !new[] { "metadata-only", "redundant", "inherited-redundant" }.Contains(Inspect(backing).classification))
                throw new InvalidOperationException("A verified modern proxy/backing pair is required. Audit/repair this behaviour first.");
            var before = TableToken(backing) + Configuration(backing);
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Edit UdonSharp behaviour");
            try
            {
                Undo.RegisterCompleteObjectUndo(new Object[] { proxy, backing }, "Edit UdonSharp behaviour");
                var serialized = new SerializedObject(proxy);
                edit(serialized);
                serialized.ApplyModifiedProperties();
                if (before != TableToken(backing) + Configuration(backing) || UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy) != backing)
                    throw new InvalidOperationException("Editor callback changed backing data; Edit-mode copy/sync is not allowed.");
                PrefabUtility.RecordPrefabInstancePropertyModifications(proxy);
                Undo.CollapseUndoOperations(group);
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                ((ISerializationCallbackReceiver)backing).OnAfterDeserialize();
                ((ISerializationCallbackReceiver)proxy).OnAfterDeserialize();
                throw;
            }
        }

        private static void RequireWritable(GameObject value)
        {
            RequireEditMode();
            if (!value || EditorUtility.IsPersistent(value)) throw new InvalidOperationException("Edit loaded scene objects or Prefab Mode contents, not asset objects.");
            if (!CurrentRoots().Any(r => value.transform == r.transform || value.transform.IsChildOf(r.transform)))
                throw new InvalidOperationException("Target is outside the active scene/Prefab Mode scope.");
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && IsAutoSave(stage)) throw new InvalidOperationException("Turn off Prefab Mode Auto Save for guarded authoring.");
        }

        // Unity 2022.3 exposes this only internally. Read it; never change the user's preference.
        // Unknown APIs fail closed instead of allowing an unexpected automatic asset save.
        private static bool IsAutoSave(PrefabStage stage)
        {
            var property = typeof(PrefabStage).GetProperty("autoSave", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (property == null || property.PropertyType != typeof(bool)) throw new NotSupportedException("Cannot verify Prefab Mode Auto Save on this Editor version.");
            return (bool)property.GetValue(stage);
        }

        private static void ValidateSyncCombination(GameObject target, BehaviourSyncMode added)
        {
            var modes = target.GetComponents<UdonBehaviour>().Select(b => b.programSource).OfType<UdonSharpProgramAsset>()
                .Select(p => p.behaviourSyncMode).Concat(new[] { added }).ToArray();
            if (modes.Contains(BehaviourSyncMode.Manual) && (modes.Contains(BehaviourSyncMode.Continuous) || modes.Contains(BehaviourSyncMode.NoVariableSync)))
                throw new InvalidOperationException("Manual with Continuous conflicts; Manual with NoVariableSync needs SDK-specific review (3.10.5 has a rewrite bug). Use a separate GameObject or verify the SDK fix.");
            if (modes.Contains(BehaviourSyncMode.NoVariableSync) && target.GetComponents<UdonBehaviour>().Any(b =>
                (!(b.programSource is UdonSharpProgramAsset p) || p.behaviourSyncMode != BehaviourSyncMode.NoVariableSync) && RawSync(b) == ((int)VRC.SDKBase.Networking.SyncType.Manual).ToString()))
                throw new InvalidOperationException("An effective Manual sibling (including Any/Udon Graph) with NoVariableSync needs SDK-specific review before adding a behaviour.");
        }

        private static string MarkerSignature(UdonBehaviour b) => string.Join("|", MarkerKeys.Select(k => {
            if (!b.publicVariables.VariableSymbols.Contains(k)) return k + ":absent";
            b.publicVariables.TryGetVariableValue(k, out object value);
            return k + ":" + value?.GetType().FullName + ":" + value;
        }));

        private static string TableToken(UdonBehaviour b)
        {
            byte[] data = VRC.Udon.Serialization.OdinSerializer.SerializationUtility.SerializeValue(b.publicVariables, DataFormat.Binary, out List<Object> references);
            return Hash(Convert.ToBase64String(data) + "|" + string.Join(",", references.Select(o => o ? o.GetInstanceID().ToString() : "0")));
        }

        private static bool HasCacheOverride(SerializedProperty property)
        {
            if (property.prefabOverride) return true;
            if (property.propertyType == SerializedPropertyType.String) return false;
            var current = property.Copy();
            var end = property.GetEndProperty();
            while (current.Next(true) && !SerializedProperty.EqualContents(current, end))
                if (current.prefabOverride) return true;
            return false;
        }

        public static string SettingsToken(GameObject[] roots) => Hash(string.Join("\n", roots.SelectMany(r => r.GetComponentsInChildren<Component>(true))
            .Where(c => c is UdonBehaviour || c is UdonSharpBehaviour).Select(c => c.GetInstanceID() + ":" + Configuration(c))));

        private static Dictionary<string, string> SettingsValues(GameObject[] roots)
        {
            var result = new Dictionary<string, string>();
            foreach (var c in roots.SelectMany(r => r.GetComponentsInChildren<Component>(true)).Where(c => c is UdonBehaviour || c is UdonSharpBehaviour))
            {
                var fields = new Dictionary<string, string>();
                Configuration(c, true, fields);
                foreach (var field in fields) result[c.GetInstanceID() + ":" + c.GetType().Name + ":" + field.Key] = field.Value;
            }
            return result;
        }

        private static string ScopeToken(GameObject[] roots) => Hash(SettingsToken(roots) + "|" + string.Join("|", Backings(roots)
            .Select(b => b.GetInstanceID() + ":" + Configuration(b, false) + ":" + TableToken(b))));

        // SerializedProperty traversal reads stored fields without invoking OnBeforeSerialize/SyncMethod.
        private static string Configuration(Object target, bool omitBackingCache = true, Dictionary<string, string> details = null)
        {
            var result = new StringBuilder();
            var iterator = new SerializedObject(target).GetIterator();
            var managedIds = new HashSet<long>();
            bool enterChildren = true;
            while (iterator.Next(enterChildren))
            {
                string path = iterator.propertyPath;
                enterChildren = iterator.propertyType == SerializedPropertyType.Generic || iterator.propertyType == SerializedPropertyType.ManagedReference;
                if (iterator.propertyType == SerializedPropertyType.ManagedReference)
                    enterChildren = iterator.managedReferenceId >= 0 && managedIds.Add(iterator.managedReferenceId);
                if (omitBackingCache && target is UdonBehaviour && IsCacheProperty(path)) { enterChildren = false; continue; }
                string value;
                switch (iterator.propertyType)
                {
                    case SerializedPropertyType.Integer: case SerializedPropertyType.Enum: case SerializedPropertyType.LayerMask: case SerializedPropertyType.Character:
                        value = iterator.longValue.ToString(CultureInfo.InvariantCulture); break;
                    case SerializedPropertyType.Boolean: value = iterator.boolValue.ToString(); break;
                    case SerializedPropertyType.Float: value = iterator.doubleValue.ToString("R", CultureInfo.InvariantCulture); break;
                    case SerializedPropertyType.String: value = iterator.stringValue; break;
                    case SerializedPropertyType.ObjectReference: value = iterator.objectReferenceInstanceIDValue.ToString(); break;
                    case SerializedPropertyType.ArraySize: value = iterator.intValue.ToString(); break;
                    case SerializedPropertyType.Vector2: value = iterator.vector2Value.ToString("R"); break;
                    case SerializedPropertyType.Vector3: value = iterator.vector3Value.ToString("R"); break;
                    case SerializedPropertyType.Vector4: value = iterator.vector4Value.ToString("R"); break;
                    case SerializedPropertyType.Quaternion: value = iterator.quaternionValue.ToString("R"); break;
                    case SerializedPropertyType.Color: value = iterator.colorValue.ToString("R"); break;
                    case SerializedPropertyType.Rect: value = iterator.rectValue.ToString("R"); break;
                    case SerializedPropertyType.Bounds: value = iterator.boundsValue.ToString("R"); break;
                    case SerializedPropertyType.Vector2Int: value = iterator.vector2IntValue.ToString(); break;
                    case SerializedPropertyType.Vector3Int: value = iterator.vector3IntValue.ToString(); break;
                    case SerializedPropertyType.RectInt: value = iterator.rectIntValue.ToString(); break;
                    case SerializedPropertyType.BoundsInt: value = iterator.boundsIntValue.ToString(); break;
                    case SerializedPropertyType.AnimationCurve:
                        value = JsonUtility.ToJson(new CurveValue { curve = iterator.animationCurveValue }); break;
                    case SerializedPropertyType.Gradient:
                        var gradient = iterator.gradientValue;
                        value = gradient.mode + "|" + string.Join(";", gradient.colorKeys.Select(k => k.time.ToString("R", CultureInfo.InvariantCulture) + ":" + k.color.ToString("R")))
                            + "|" + string.Join(";", gradient.alphaKeys.Select(k => k.time.ToString("R", CultureInfo.InvariantCulture) + ":" + k.alpha.ToString("R", CultureInfo.InvariantCulture)));
                        break;
                    case SerializedPropertyType.ExposedReference: value = iterator.exposedReferenceValue ? iterator.exposedReferenceValue.GetInstanceID().ToString() : "0"; break;
                    case SerializedPropertyType.FixedBufferSize: value = iterator.fixedBufferSize.ToString(); break;
                    case SerializedPropertyType.ManagedReference: value = iterator.managedReferenceFullTypename + ":" + iterator.managedReferenceId; break;
                    case SerializedPropertyType.Hash128: value = iterator.hash128Value.ToString(); break;
                    case SerializedPropertyType.Generic: value = iterator.type; break;
                    default: throw new NotSupportedException("Snapshot does not support " + iterator.propertyType + " at " + path + "; no cleanup performed.");
                }
                if (details != null) details[path] = value;
                result.Append(path).Append('=').Append(value?.Length ?? 0).Append(':').Append(value).Append('\n');
            }
            return Hash(result.ToString());
        }

        [Serializable] private sealed class CurveValue { public AnimationCurve curve; }
        private static bool IsCacheProperty(string path) => path == BytesField || path == ObjectsField || path.StartsWith(BytesField + ".", StringComparison.Ordinal) || path.StartsWith(ObjectsField + ".", StringComparison.Ordinal);
        private static string Hash(string text)
        {
            using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(text)));
        }
        public static string HierarchyPath(Transform t) => (t.parent ? HierarchyPath(t.parent) + "/" : "") + t.GetSiblingIndex() + ":" + t.name;
    }
}
