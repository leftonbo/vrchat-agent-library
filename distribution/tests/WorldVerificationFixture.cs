#if UNITY_EDITOR && !COMPILER_UDONSHARP
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TonboWorkshop.WorldVerification;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VRC.SDK3.ClientSim;
using VRC.SDK3.ClientSim.Editor;
using VRC.SDK3.Components;
using Object = UnityEngine.Object;

namespace App.AppEditor
{
    // Only copy this fixture to a disposable project. Never open or modify a consumer scene.
    public sealed class WorldVerificationFixture : IWorldScenario
    {
        static readonly string PathName = "Assets/App/World/Scenes/VerificationFixture-" +
            System.Diagnostics.Process.GetCurrentProcess().Id + ".unity";
        const string Summary = "LocalOnly/verification-fixture.txt";
        static readonly string[] Expected = { "PASS", "PASS", "PASS", "TIMEOUT", "FAIL", "ABORT" };
        const string AcceptedWarning = "ClientSim startup warning accepted";
        static int round, cleaned;
        static double deadline;
        static string folder;
        static bool cancelled, attaching, attached;
        static bool observingManualPlay;
        static int exceptions;
        public string ScenePath => PathName;

        public static void Run()
        {
            if (!Application.isBatchMode || !File.Exists("LocalOnly/verification-fixture.enabled") ||
                File.Exists(PathName) || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Use a fresh, explicitly enabled batch fixture.");
            if (!ClientSimProjectSettingsSetup.IsUsingCorrectSettings())
                throw new InvalidOperationException("Finish the SDK's ClientSim project settings setup first.");
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Dirty scene");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var descriptor = new GameObject("Descriptor").AddComponent<VRCSceneDescriptor>();
            descriptor.spawns = new[] { descriptor.transform };
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = Vector3.down * .5f;
            floor.transform.localScale = new Vector3(10, 1, 10);
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            var canvas = panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            panel.transform.position = new Vector3(0, 1.5f, 2);
            panel.transform.localScale = Vector3.one * .01f;
            ((RectTransform)panel.transform).sizeDelta = new Vector2(200, 100);
            var box = panel.AddComponent<BoxCollider>();
            box.size = new Vector3(200, 100, 1);
            box.isTrigger = true;
            panel.AddComponent<VRCUiShape>();
            var button = new GameObject("Target", typeof(RectTransform), typeof(Image), typeof(Button));
            button.transform.SetParent(panel.transform, false);
            ((RectTransform)button.transform).sizeDelta = new Vector2(100, 50);
            if (!EditorSceneManager.SaveScene(scene, PathName)) throw new Exception("Fixture save failed");
            File.WriteAllText(Summary, "Fixture scene saved\n");
            ClientSimRuntimeLoader.BeginUnityTesting(new ClientSimSettings
            {
                initializationDelay = .5f,
                hideMenuOnLaunch = false
            });
            EditorApplication.quitting += ClientSimRuntimeLoader.EndUnityTesting;
            AssemblyReloadEvents.beforeAssemblyReload += Interrupted;
            Application.logMessageReceived += RecordException;
            deadline = EditorApplication.timeSinceStartup + 180;
            EditorApplication.update += Drive;
        }

        static void RecordException(string message, string stack, LogType type)
        {
            if (type == LogType.Exception) exceptions++;
        }

        static void Interrupted()
        {
            File.AppendAllText(Summary, "ABORT unexpected script reload. Finish initial import before running.\n");
            EditorApplication.Exit(2);
        }

        static void Drive()
        {
            try
            {
                if (exceptions != 0) throw new Exception("Unhandled exceptions during fixture: " + exceptions);
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Fixture");
                if (ClientSimRun.Active)
                {
                    if (round == 5 && !cancelled && File.ReadAllText(folder + "/steps.txt").Contains("BEGIN Cancel"))
                    {
                        cancelled = true;
                        EditorApplication.ExitPlaymode();
                    }
                    return;
                }
                if (attaching && EditorApplication.isPlaying)
                {
                    if (!TryObserveMenu(out var menu, out var visible)) return;
                    var page = menu.GetDisplayedPage();
                    if (page != ClientSimMenu.ClientSimDisplayedPage.WARNING_PAGE || !visible)
                        throw new Exception("First manual Play must display the startup warning: " + page + ", visible=" + visible);
                    File.AppendAllText(Summary, "PASS first manual Play displays warning\n");
                    attaching = false;
                    attached = true;
                    folder = ClientSimRun.Start<WorldVerificationFixture>();
                    return;
                }
                if (attached)
                {
                    if (!EditorApplication.isPlaying || !EditorApplication.isPlayingOrWillChangePlaymode)
                        throw new Exception("Attached run stopped an existing Play");
                    if (!TryObserveMenu(out var menu, out var visible) ||
                        menu.GetDisplayedPage() != ClientSimMenu.ClientSimDisplayedPage.WARNING_PAGE || !visible)
                        throw new Exception("Attached run changed the warning");
                    attached = false;
                    File.AppendAllText(Summary, "PASS attached Play and warning preserved\n");
                    EditorApplication.ExitPlaymode();
                    return;
                }
                if (observingManualPlay)
                {
                    if (!EditorApplication.isPlaying || !TryObserveMenu(out var menu, out var visible)) return;
                    if (menu.GetDisplayedPage() != ClientSimMenu.ClientSimDisplayedPage.PAUSE_MENU || !visible)
                        throw new Exception("Later manual Play must show the normal pause menu");
                    File.AppendAllText(Summary, "PASS later manual Play remembers warning acceptance\nPASS fixture\n");
                    EditorApplication.update -= Drive;
                    AssemblyReloadEvents.beforeAssemblyReload -= Interrupted;
                    Application.logMessageReceived -= RecordException;
                    EditorApplication.Exit(0);
                    return;
                }
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying ||
                    EditorApplication.isUpdating || EditorApplication.isCompiling) return;
                if (folder != null)
                {
                    string result = File.ReadAllText(folder + "/result.txt");
                    File.AppendAllText(Summary, folder + " " + result);
                    if (!result.StartsWith(Expected[round] + " /") || cleaned != round + 1)
                        throw new Exception("Unexpected status or cleanup count: " + cleaned);
                    int acceptances = File.ReadLines(folder + "/steps.txt").Count(line => line.EndsWith(AcceptedWarning));
                    if (acceptances != (round == 1 ? 1 : 0))
                        throw new Exception("Unexpected startup warning acceptance count: " + acceptances);
                    round++;
                }
                if (round == Expected.Length)
                {
                    observingManualPlay = true;
                    EditorApplication.EnterPlaymode();
                    return;
                }
                if (round == 0)
                {
                    attaching = true;
                    EditorApplication.EnterPlaymode();
                    return;
                }
                folder = ClientSimRun.Start<WorldVerificationFixture>();
                bool rejected = false;
                try { ClientSimRun.Start<WorldVerificationFixture>(); }
                catch (InvalidOperationException) { rejected = true; }
                if (!rejected) throw new Exception("Concurrent run accepted");
            }
            catch (Exception e)
            {
                EditorApplication.update -= Drive;
                AssemblyReloadEvents.beforeAssemblyReload -= Interrupted;
                Application.logMessageReceived -= RecordException;
                File.AppendAllText(Summary, "FAIL " + e.GetType().Name + " " + e.Message + "\n");
                EditorApplication.Exit(1);
            }
        }

        public IEnumerable<CheckStep> Steps()
        {
            if (round == 0)
            {
                yield return new CheckStep("Attach to existing Play", () => true);
                yield break;
            }
            if (round == 1 || round == 2)
                yield return new CheckStep("Startup menu", CheckStartupMenu);
            if (round == 3) yield return new CheckStep("Timeout", () => false, .1);
            if (round == 4) yield return new CheckStep("Throw", () => throw new Exception("Expected exception"));
            if (round == 5) yield return new CheckStep("Cancel", () => false);
            yield return new CheckStep("UI matrix", Audit);
        }

        public void Cleanup() => cleaned++;

        static bool CheckStartupMenu()
        {
            if (!TryObserveMenu(out var menu, out var visible)) return false;
            var page = menu.GetDisplayedPage();
            if (page != ClientSimMenu.ClientSimDisplayedPage.PAUSE_MENU || visible != (round == 2))
                throw new Exception("Unexpected startup menu: " + page + ", visible=" + visible);
            // The UI audit exercises the world with the pause menu closed.
            if (visible) menu.CloseMenu();
            return true;
        }

        static bool TryObserveMenu(out ClientSimMenu menu, out bool visible)
        {
            var clientSim = Array.Find(Resources.FindObjectsOfTypeAll<ClientSimMain>(),
                candidate => candidate.gameObject.scene.isLoaded && candidate.isActiveAndEnabled);
            menu = clientSim ? clientSim.GetComponentInChildren<ClientSimMenu>() : null;
            var canvas = menu ? menu.GetComponentInChildren<Canvas>(true) : null;
            visible = canvas && canvas.isActiveAndEnabled;
            var cameraStack = clientSim ? clientSim.GetComponentInChildren<ClientSimStackedVRCameraSystem>() : null;
            return canvas && cameraStack && cameraStack.Cameras?.Count > 0;
        }

        static bool Audit()
        {
            var panel = GameObject.Find("Panel").GetComponent<Canvas>();
            var descriptor = Object.FindObjectOfType<VRCSceneDescriptor>();
            var original = panel.worldCamera;
            var wall = new GameObject("Wall", typeof(BoxCollider));
            wall.transform.position = new Vector3(0, 1.5f, 1);
            wall.transform.localScale = new Vector3(2, 1, .02f);
            var views = new[]
            {
                new WorldUiAudit.View("Desktop", new Vector3(0, 1.5f, .3f)),
                new WorldUiAudit.View("Left hand (synthetic)", new Vector3(-.2f, 1.2f, .5f)),
                new WorldUiAudit.View("Right hand (synthetic)", new Vector3(.2f, 1.2f, .5f))
            };
            List<string> Expect(string label, string prefix)
            {
                var rows = WorldUiAudit.Check(panel, views);
                File.AppendAllLines(folder + "/ui.txt", new[] { label }.Concat(rows));
                if (panel.worldCamera != original || rows.Count(s => s.StartsWith(prefix)) != 3 * views.Length)
                    throw new Exception(label + " expected " + prefix);
                return rows;
            }
            Expect("Default", "FAIL Blocked");
            wall.layer = 2;
            Expect("IgnoreRaycast", "FAIL Blocked");
            wall.layer = 5;
            Expect("UI", "PASS uGUI");
            wall.layer = 22;
            Expect("User blocked", "FAIL Blocked");
            descriptor.interactThruLayers = 1;
            Expect("User passthrough", "PASS uGUI");
            descriptor.interactThruLayers = 0;
            wall.GetComponent<BoxCollider>().isTrigger = true;
            Expect("Plain trigger", "PASS uGUI");
            wall.AddComponent<VRCUiShape>();
            Expect("Other UIShape", "FAIL Other UIShape");
            wall.SetActive(false);
            var overlay = new GameObject("Overlay", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(panel.transform, false);
            ((RectTransform)overlay.transform).sizeDelta = new Vector2(160, 80);
            overlay.GetComponent<Image>().color = Color.clear;
            overlay.GetComponent<CanvasRenderer>().cullTransparentMesh = false;
            Expect("Transparent graphic", "FAIL uGUI intercepted");
            overlay.SetActive(false);
            Expect("Restored", "PASS uGUI");
            var second = panel.gameObject.AddComponent<BoxCollider>();
            second.isTrigger = true;
            second.size = new Vector3(200, 100, 3);
            Expect("Two colliders on one UIShape", "PASS uGUI");
            panel.GetComponents<BoxCollider>()[0].enabled = false;
            Expect("Only second collider enabled", "PASS uGUI");
            var slider = new GameObject("Volume", typeof(RectTransform), typeof(Slider));
            slider.transform.SetParent(panel.transform, false);
            // Depth 3 at scale .01: the rear face is on the button plane, then 5 mm in front.
            second.center = new Vector3(0, 0, -1.5f);
            var edge = Expect("Button on face with Slider", "PASS uGUI");
            if (!edge.Contains("REVIEW Unsupported Slider Panel/Volume") ||
                !edge.Contains("SUMMARY Button checked=1 skipped=0 unsupported=1 Slider=1"))
                throw new Exception("Missing unchecked Slider");
            second.center = new Vector3(0, 0, -2);
            var outside = Expect("Button 5 mm outside", "FAIL Outside UIShape bounds");
            if (outside.Any(s => s.StartsWith("CLEAR") || s.StartsWith("PASS")))
                throw new Exception("Outside point reached the hit probe");
            second.center = Vector3.zero;
            var button = panel.GetComponentInChildren<Button>();
            int clicks = 0;
            button.onClick.AddListener(() => clicks++);
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
            if (clicks != 1) throw new Exception("Expected one synthetic click");
            return true;
        }
    }
}
#endif
