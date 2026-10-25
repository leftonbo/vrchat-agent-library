using System;
using System.IO;
using System.Linq;
using TonboWorkshop.UdonAuthoring;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

// Opt-in visual probe; uses the actual SDK Inspector on an isolated, normalized fixture.
public sealed class UdonSharpInspectorProbe : EditorWindow
{
    [Serializable] private sealed class Config { public string typeName; }
    [Serializable] private sealed class Result
    {
        public string editorType;
        public int layoutEvents;
        public int repaintEvents;
        public bool proxyDirty;
        public bool backingDirty;
        public bool settingsUnchanged;
        public bool originalScenePreserved;
        public string failure;
    }
    private static UdonSharpInspectorProbe window;
    private static Scene previous;
    private static Scene scratch;
    private static bool previousDirty;
    private static UdonSharpBehaviour proxy;
    private static UnityEditor.Editor inspector;
    private static string settings;
    private static int frame;
    private static Result result;

    [MenuItem("Tools/TonboWorkshop/LocalOnly/Probe UdonSharp Inspector")]
    public static void Run()
    {
        UdonSharpAuthoring.RequireEditMode();
        if (window || PrefabStageUtility.GetCurrentPrefabStage() != null) throw new InvalidOperationException("Leave Prefab Mode and close the previous probe.");
        var config = JsonUtility.FromJson<Config>(File.ReadAllText("LocalOnly/UdonSharpAuthoringTests/config.json"));
        var type = TypeCache.GetTypesDerivedFrom<UdonSharpBehaviour>().Single(t => t.FullName == config.typeName);
        previous = SceneManager.GetActiveScene(); previousDirty = previous.isDirty;
        scratch = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scratch);
        proxy = UdonSharpAuthoring.Add(new GameObject("IsolatedInspectorFixture"), type, VRC.SDKBase.Networking.SyncType.Manual);
        result = new Result(); frame = 0;
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        try
        {
            frame++;
            if (frame == 10)
            {
                var backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy);
                ((ISerializationCallbackReceiver)proxy).OnBeforeSerialize();
                ((ISerializationCallbackReceiver)backing).OnBeforeSerialize();
                settings = UdonSharpAuthoring.SettingsToken(new[] { proxy.gameObject });
                EditorUtility.ClearDirty(proxy); EditorUtility.ClearDirty(backing);
                inspector = UnityEditor.Editor.CreateEditor(proxy);
                result.editorType = inspector.GetType().FullName;
                window = CreateInstance<UdonSharpInspectorProbe>();
                window.titleContent = new GUIContent("UdonSharp Inspector probe");
                window.minSize = new Vector2(420, 320);
                window.rootVisualElement.Add(new IMGUIContainer(() => {
                    if (Event.current.type == EventType.Layout) result.layoutEvents++;
                    if (Event.current.type == EventType.Repaint) result.repaintEvents++;
                }));
                var content = inspector.CreateInspectorGUI();
                if (content == null) throw new InvalidOperationException("Expected the SDK UITK Inspector.");
                content.Bind(inspector.serializedObject);
                window.rootVisualElement.Add(content);
                window.ShowUtility();
            }
            if (window) window.Repaint();
            if (frame >= 45)
            {
                var backing = UdonSharpEditorUtility.GetBackingUdonBehaviour(proxy);
                result.proxyDirty = EditorUtility.IsDirty(proxy);
                result.backingDirty = EditorUtility.IsDirty(backing);
                result.settingsUnchanged = settings == UdonSharpAuthoring.SettingsToken(new[] { proxy.gameObject });
                Finish();
            }
        }
        catch (Exception e) { result.failure = e.ToString(); Debug.LogException(e); Finish(); }
    }

    private static void Finish()
    {
        EditorApplication.update -= Tick;
        if (window) window.Close();
        if (inspector) Object.DestroyImmediate(inspector);
        if (SceneManager.GetActiveScene() == scratch) SceneManager.SetActiveScene(previous);
        EditorSceneManager.CloseScene(scratch, true);
        result.originalScenePreserved = previous.isLoaded && previous.isDirty == previousDirty;
        File.WriteAllText("LocalOnly/UdonSharpAuthoringTests/inspector-probe.json", JsonUtility.ToJson(result, true));
        window = null; proxy = null; inspector = null;
    }
}
