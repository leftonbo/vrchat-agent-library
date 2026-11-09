using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UdonSharp;
using UnityEditor;
using UnityEngine;
using UnitySkills;

namespace TonboWorkshop.UdonAuthoring
{
    public static class UdonSharpAuthoringSkills
    {
        [UnitySkill("tonbo_udon_audit", "Audit the active scene or Prefab Mode for redundant UdonSharp backing data, legacy migration blockers and sync conflicts. Returns a freshness token for cleanup; reads raw sync fields without changing them.",
            Operation = SkillOperation.Query, Mode = SkillMode.SemiAuto, ReadOnly = true, MutatesScene = false,
            Tags = new[] { "udonsharp", "duplicate", "serialization", "cleanup", "sync" }, Outputs = new[] { "report" })]
        public static object Audit() => Handle("tonbo_udon_audit", () => new { report = UdonSharpAuthoring.Audit(UdonSharpAuthoring.CurrentRoots(), UdonSharpAuthoring.CurrentScope()) });

        [UnitySkill("tonbo_udon_cleanup", "Clean eligible modern UdonSharp backing caches in the active scene or Prefab Mode using the exact audit token. Preserves migration markers, verifies all proxy fields/references and backing settings, supports Undo, never saves; blocks legacy carriers. Disable Prefab Auto Save first.",
            Operation = SkillOperation.Modify, MutatesScene = true, RiskLevel = "medium", RequiredParams = new[] { "token" },
            Tags = new[] { "udonsharp", "duplicate", "cleanup", "serialization" }, Outputs = new[] { "report" })]
        public static object Clean([SkillParam("Exact token returned by tonbo_udon_audit for the unchanged scope.")] string token) =>
            Handle("tonbo_udon_cleanup", () => new { report = UdonSharpAuthoring.Clean(UdonSharpAuthoring.CurrentRoots(), UdonSharpAuthoring.CurrentScope(), token) });

        [UnitySkill("tonbo_udon_add", "Add a compiled UdonSharpBehaviour with Undo and no duplicate backing variables. Honors explicit None/Manual/Continuous attributes; Any requires syncMode. NoVariableSync has no fixed backing mode. Prefer Manual for new RPC-only behaviours. Never falls back to Continuous or saves.",
            Operation = SkillOperation.Create, MutatesScene = true, RiskLevel = "medium", RequiredParams = new[] { "gameObjectInstanceId", "typeName" },
            Tags = new[] { "udonsharp", "add", "component", "authoring" }, Outputs = new[] { "componentInstanceId", "backingInstanceId" })]
        public static object Add([SkillParam("Exact GameObject instance ID in the active scene / Prefab Mode.")] int gameObjectInstanceId,
            [SkillParam("Exact fully qualified C# class name, including namespace.")] string typeName,
            [SkillParam("None, Manual or Continuous. Required for Any; must match a fixed class attribute. No implicit Continuous fallback.")] string syncMode = null)
            => Handle("tonbo_udon_add", () => {
            var type = TypeCache.GetTypesDerivedFrom<UdonSharpBehaviour>().SingleOrDefault(t => t.FullName == typeName);
            VRC.SDKBase.Networking.SyncType? selected = null;
            if (syncMode != null)
            {
                switch (syncMode)
                {
                    case "None": selected = VRC.SDKBase.Networking.SyncType.None; break;
                    case "Manual": selected = VRC.SDKBase.Networking.SyncType.Manual; break;
                    case "Continuous": selected = VRC.SDKBase.Networking.SyncType.Continuous; break;
                    default: throw new ArgumentException("syncMode must be None, Manual or Continuous.");
                }
            }
            var proxy = UdonSharpAuthoring.Add(EditorUtility.InstanceIDToObject(gameObjectInstanceId) as GameObject, type, selected);
            return new { componentInstanceId = proxy.GetInstanceID(), backingInstanceId = UdonSharpEditor.UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy).GetInstanceID() };
        });

        [UnitySkill("tonbo_udon_apply_declared_sync", "Explicitly apply a concrete None/Manual/Continuous class mode to a modern backing in the active scope, including a source Prefab in Prefab Mode. Does not call the global SDK manager, copy variables, save, modify siblings or create a new instance override. Any/NoVariableSync have no fixed mode to apply.",
            Operation = SkillOperation.Modify, MutatesScene = true, RiskLevel = "medium", RequiredParams = new[] { "componentInstanceId" },
            Tags = new[] { "udonsharp", "prefab", "sync", "none", "authoring" }, Outputs = new[] { "componentInstanceId", "changed", "rawSyncMode" })]
        public static object ApplyDeclaredSync([SkillParam("Exact C# UdonSharpBehaviour component ID in the active scope; open the source Prefab rather than an instance.")] int componentInstanceId)
            => Handle("tonbo_udon_apply_declared_sync", () => {
                var proxy = EditorUtility.InstanceIDToObject(componentInstanceId) as UdonSharpBehaviour;
                bool changed = UdonSharpAuthoring.ApplyDeclaredSyncMode(proxy);
                var backing = UdonSharpEditor.UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy);
                return new { componentInstanceId, changed, rawSyncMode = UdonSharpAuthoring.Inspect(backing).rawSyncMode };
            });

        [UnitySkill("tonbo_udon_edit", "Edit one serialized C# user field on an exact UdonSharpBehaviour using Undo and guarded SerializedObject editing. valueJson is JSON for bool/number/string/vector or null/{instanceId}/{assetPath} reference. No Edit-mode CopyProxyToUdon. Arrays/jagged collections require a custom Editor callback using UdonSharpAuthoring.Edit. Never saves.",
            Operation = SkillOperation.Modify, MutatesScene = true, RiskLevel = "medium", RequiredParams = new[] { "componentInstanceId", "propertyPath", "valueJson" },
            Tags = new[] { "udonsharp", "edit", "property", "authoring" }, Outputs = new[] { "componentInstanceId", "propertyPath", "verified" })]
        public static object EditRequest([SkillParam("Exact C# UdonSharpBehaviour component instance ID.")] int componentInstanceId,
            [SkillParam("Serialized user field path; SDK/internal fields are rejected.")] string propertyPath,
            [SkillParam("JSON value, e.g. 7, true, \"text\", {\"x\":1,\"y\":2,\"z\":3}, {\"instanceId\":123}, {\"assetPath\":\"Assets/item.prefab\"}, or null.")] string valueJson)
            => Handle("tonbo_udon_edit", () => Edit(componentInstanceId, propertyPath, valueJson));

        public static object Edit(int componentInstanceId, string propertyPath, string valueJson)
        {
            var proxy = EditorUtility.InstanceIDToObject(componentInstanceId) as UdonSharpBehaviour;
            if (!proxy) throw new ArgumentException("Component ID is not a UdonSharpBehaviour.");
            if (string.IsNullOrWhiteSpace(propertyPath)) throw new ArgumentException("A user field path is required.");
            string root = propertyPath.Split('.')[0];
            FieldInfo field = null;
            for (var type = proxy.GetType(); type != null && type != typeof(UdonSharpBehaviour); type = type.BaseType)
            {
                field = type.GetField(root, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null) break;
            }
            if (field == null || field.IsNotSerialized || (!field.IsPublic && !field.IsDefined(typeof(SerializeField), true)))
                throw new ArgumentException("Only serialized user fields can be edited; internal SDK fields are protected.");
            var value = JToken.Parse(valueJson);
            UdonSharpAuthoring.Edit(proxy, serialized => {
                var property = serialized.FindProperty(propertyPath);
                if (property == null) throw new ArgumentException("Serialized field not found: " + propertyPath);
                switch (property.propertyType)
                {
                    case SerializedPropertyType.Integer:
                        RequireType(value, JTokenType.Integer);
                        long integer = value.Value<long>(); property.longValue = integer;
                        if (property.longValue != integer) throw new ArgumentException("Integer is outside the field's range.");
                        break;
                    case SerializedPropertyType.Enum:
                        RequireType(value, JTokenType.Integer); property.intValue = value.Value<int>(); break;
                    case SerializedPropertyType.Float:
                        if (value.Type != JTokenType.Float && value.Type != JTokenType.Integer) throw new ArgumentException("A numeric JSON value is required.");
                        double number = value.Value<double>();
                        if (double.IsNaN(number) || double.IsInfinity(number) || (property.type == "float" && float.IsInfinity((float)number))) throw new ArgumentException("A finite field value is required.");
                        property.doubleValue = number; break;
                    case SerializedPropertyType.Boolean: RequireType(value, JTokenType.Boolean); property.boolValue = value.Value<bool>(); break;
                    case SerializedPropertyType.String: RequireType(value, JTokenType.String); property.stringValue = value.Value<string>(); break;
                    case SerializedPropertyType.Vector2: property.vector2Value = new Vector2((float)value["x"], (float)value["y"]); break;
                    case SerializedPropertyType.Vector3: property.vector3Value = new Vector3((float)value["x"], (float)value["y"], (float)value["z"]); break;
                    case SerializedPropertyType.Vector4: property.vector4Value = new Vector4((float)value["x"], (float)value["y"], (float)value["z"], (float)value["w"]); break;
                    case SerializedPropertyType.ObjectReference:
                        UnityEngine.Object reference = null;
                        if (value.Type != JTokenType.Null)
                        {
                            if (value["instanceId"] != null) reference = EditorUtility.InstanceIDToObject((int)value["instanceId"]);
                            else if (value["assetPath"] != null) reference = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>((string)value["assetPath"]);
                            else throw new ArgumentException("A reference requires instanceId or assetPath.");
                            if (!reference) throw new ArgumentException("Reference does not resolve; use explicit null to clear it.");
                            var referenceType = ResolveFieldType(field.FieldType, propertyPath);
                            if (!referenceType.IsInstanceOfType(reference)) throw new ArgumentException("Reference has the wrong type; explicit compatible component ID is required.");
                            var referenceObject = reference as GameObject ?? (reference as Component)?.gameObject;
                            if (referenceObject && !EditorUtility.IsPersistent(referenceObject) && referenceObject.scene != proxy.gameObject.scene)
                                throw new ArgumentException("Cross-scene / main-scene-to-Prefab-Mode references cannot be persisted. Use a reference in the same scene or an asset.");
                        }
                        property.objectReferenceValue = reference;
                        if (property.objectReferenceValue != reference) throw new ArgumentException("Unity rejected this reference.");
                        break;
                    default: throw new NotSupportedException("Use a custom UdonSharpAuthoring.Edit callback for this property type.");
                }
            });
            return new { componentInstanceId, propertyPath, verified = true };
        }

        private static void RequireType(JToken value, JTokenType type)
        {
            if (value.Type != type) throw new ArgumentException("JSON value must be " + type + ".");
        }

        private static object Handle(string skill, Func<object> operation)
        {
            try { return operation(); }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is NotSupportedException || e is Newtonsoft.Json.JsonException || e is FormatException || e is OverflowException)
            {
                return JObject.Parse(SkillErrorResponse.Build(e is Newtonsoft.Json.JsonException ? SkillErrorCode.InvalidJson : SkillErrorCode.SemanticInvalid,
                    e.Message, skill, details: new { exceptionType = e.GetType().Name },
                    relatedSkills: new[] { "tonbo_udon_audit" },
                    retryStrategy: e is NotSupportedException ? SkillErrorResponse.Abort : SkillErrorResponse.RetryFixAndRetry));
            }
        }

        private static Type ResolveFieldType(Type rootType, string path)
        {
            if (path.IndexOf('.') < 0) return rootType;
            // Only direct object references and array/list elements are supported by the REST adapter.
            if (path.Contains(".Array.data["))
            {
                if (rootType.IsArray) return rootType.GetElementType();
                if (rootType.IsGenericType && rootType.GetGenericTypeDefinition() == typeof(System.Collections.Generic.List<>)) return rootType.GetGenericArguments()[0];
            }
            throw new NotSupportedException("Nested object references need a typed custom Editor callback.");
        }
    }
}
