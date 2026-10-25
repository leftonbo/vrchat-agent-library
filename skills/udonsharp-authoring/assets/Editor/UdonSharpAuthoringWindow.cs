using System;
using UnityEditor;
using UnityEngine;

namespace TonboWorkshop.UdonAuthoring
{
    public sealed class UdonSharpAuthoringWindow : EditorWindow
    {
        private UdonSharpAuthoring.Report report;
        private Vector2 scroll;
        private string error;

        [MenuItem("Tools/TonboWorkshop/UdonSharp Authoring")]
        public static void Open() => GetWindow<UdonSharpAuthoringWindow>("UdonSharp Authoring");

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Active scene / Prefab Mode contents only. Audit first; cleanup preserves C# values and migration markers. Cleanup uses Undo and does not save. Turn off Prefab Mode Auto Save before editing.", MessageType.Info);
            if (GUILayout.Button("Audit current scope")) Run(() => report = UdonSharpAuthoring.Audit(UdonSharpAuthoring.CurrentRoots(), UdonSharpAuthoring.CurrentScope()));
            using (new EditorGUI.DisabledScope(report == null || report.candidates == 0))
                if (GUILayout.Button("Clean previewed redundant data (Undo, no save)")) Run(() => report = UdonSharpAuthoring.Clean(UdonSharpAuthoring.CurrentRoots(), UdonSharpAuthoring.CurrentScope(), report.token));
            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
            if (report == null) return;
            EditorGUILayout.LabelField(report.scope, EditorStyles.wordWrappedLabel);
            EditorGUILayout.LabelField($"{report.entries.Length} Udon components; {report.candidates} candidates; {report.changed} cleaned");
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var entry in report.entries)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField(entry.path, EditorStyles.wordWrappedLabel);
                    EditorGUILayout.LabelField(entry.classification + " | " + entry.declaredSyncMode + " | raw=" + entry.rawSyncMode);
                    EditorGUILayout.LabelField(entry.reason, EditorStyles.wordWrappedLabel);
                    EditorGUILayout.LabelField($"User symbols: {entry.userSymbols.Length}; Base64: {entry.bytesLength}; references: {entry.objectReferences}");
                    foreach (var warning in entry.warnings) EditorGUILayout.HelpBox(warning, MessageType.Warning);
                    if (entry.canApplyDeclaredSync && GUILayout.Button("Apply declared " + entry.expectedSyncMode + " (Undo, no save)"))
                        Run(() => {
                            UdonSharpAuthoring.ApplyDeclaredSyncMode(EditorUtility.InstanceIDToObject(entry.proxyInstanceId) as UdonSharp.UdonSharpBehaviour);
                            report = UdonSharpAuthoring.Audit(UdonSharpAuthoring.CurrentRoots(), UdonSharpAuthoring.CurrentScope());
                        });
                    if (entry.prefabMetadataOverrides.Length != 0)
                        EditorGUILayout.LabelField("Odin Prefab metadata overrides (retained): " + string.Join(", ", entry.prefabMetadataOverrides), EditorStyles.wordWrappedLabel);
                    if (GUILayout.Button("Ping component")) EditorGUIUtility.PingObject(EditorUtility.InstanceIDToObject(entry.instanceId));
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private void Run(Action action)
        {
            try { action(); error = null; }
            catch (Exception e) { error = e.Message; Debug.LogException(e); }
        }
    }
}
