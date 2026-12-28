#if UNITY_EDITOR && !COMPILER_UDONSHARP
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.ClientSim;
using VRC.SDKBase;

namespace TonboWorkshop.WorldVerification
{
    public interface IWorldScenario
    {
        string ScenePath { get; }
        IEnumerable<CheckStep> Steps();
        void Cleanup();
    }

    public sealed class CheckStep
    {
        public readonly string Name;
        public readonly double Seconds;
        public readonly Func<bool> Poll;

        public CheckStep(string name, Func<bool> poll, double seconds = 30)
        {
            if (string.IsNullOrWhiteSpace(name) || !(seconds > 0) || double.IsInfinity(seconds))
                throw new ArgumentException("Provide a step name and a finite positive timeout.");
            Name = name;
            Poll = poll ?? throw new ArgumentNullException(nameof(poll));
            Seconds = seconds;
        }
    }

    [InitializeOnLoad]
    public static class ClientSimRun
    {
        const string Key = "TonboWorkshop.WorldVerification.Run";
        public const string Root = "LocalOnly/WorldVerification";

        [Serializable]
        sealed class Run
        {
            public string folder, type, scene, step;
            public bool ownsPlay, started;
            public double deadline;
        }

        static Run run;
        static IWorldScenario scenario;
        static IEnumerator<CheckStep> steps;
        static CheckStep step;
        static bool entered, finishing, hasSteps;
        public static bool Active => run != null || finishing;
        public static string Folder => run?.folder;

        static ClientSimRun()
        {
            EditorApplication.playModeStateChanged += StateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += BeforeReload;
            string json = SessionState.GetString(Key, "");
            if (json.Length == 0) return;
            run = JsonUtility.FromJson<Run>(json);
            EditorApplication.update += Tick;
        }

        public static string Start<T>() where T : IWorldScenario, new()
        {
            if (Active || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPaused ||
                EditorApplication.isPlaying != EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Wait for an idle Editor or running ClientSim.");
            string path = new T().ScenePath;
            if (string.IsNullOrEmpty(path) || SceneManager.GetActiveScene().path != path)
                throw new InvalidOperationException("Open the expected scene first: " + path);
            if (!EditorApplication.isPlaying)
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).isDirty)
                        throw new InvalidOperationException("Review unsaved scenes before starting Play.");

            string folder = Root + "/" + Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(folder);
            run = new Run
            {
                type = typeof(T).AssemblyQualifiedName, folder = folder, scene = path,
                ownsPlay = !EditorApplication.isPlaying, step = "ClientSim ready",
                deadline = EditorApplication.timeSinceStartup + 60
            };
            entered = !run.ownsPlay;
            try
            {
                SessionState.SetString(Key, JsonUtility.ToJson(run));
                Note(typeof(T).Name + " " + path);
                EditorApplication.update += Tick;
                if (run.ownsPlay) EditorApplication.EnterPlaymode();
                return folder;
            }
            catch
            {
                Finish("ERROR", "Could not start Play");
                throw;
            }
        }

        static void StateChanged(PlayModeStateChange state)
        {
            if (run == null) return;
            if (state == PlayModeStateChange.EnteredPlayMode) entered = true;
            if (state == PlayModeStateChange.ExitingPlayMode || state == PlayModeStateChange.EnteredEditMode)
                Finish("ABORT", state.ToString(), false);
        }

        static void BeforeReload()
        {
            // The initial domain reload is expected. Never replay an already started scenario.
            if (run != null && run.started) Finish("ABORT", "Assembly reload");
        }

        static void Tick()
        {
            // ExitingPlayMode can detach us inside the current EditorApplication.update invocation.
            if (run == null) return;
            try
            {
                if (EditorApplication.timeSinceStartup >= run.deadline)
                {
                    Finish("TIMEOUT", run.step);
                    return;
                }
                if (!entered || !EditorApplication.isPlaying) return;
                if (SceneManager.GetActiveScene().path != run.scene)
                    throw new InvalidOperationException("Active scene changed");
                if (scenario == null)
                {
                    if (!ClientSimMain.HasInstance() || !Utilities.IsValid(Networking.LocalPlayer)) return;
                    if (run.ownsPlay && !PrepareStartupWarning()) return;
                    run.started = true;
                    SessionState.SetString(Key, JsonUtility.ToJson(run));
                    scenario = (IWorldScenario)Activator.CreateInstance(Type.GetType(run.type, true));
                    steps = scenario.Steps().GetEnumerator();
                    Note("ClientSim and local player ready");
                }
                if (step == null)
                {
                    if (!steps.MoveNext())
                    {
                        if (!hasSteps) throw new InvalidOperationException("Empty scenario");
                        Finish("PASS", "Completed");
                        return;
                    }
                    step = steps.Current ?? throw new InvalidOperationException("Missing step");
                    hasSteps = true;
                    run.step = step.Name;
                    run.deadline = EditorApplication.timeSinceStartup + step.Seconds;
                    Note("BEGIN " + run.step);
                }
                if (step.Poll() && Active)
                {
                    Note("PASS " + run.step);
                    step = null;
                }
            }
            catch (Exception e)
            {
                if (!Active) throw;
                Finish("FAIL", e.GetType().Name + ": " + e.Message);
            }
        }

        static bool PrepareStartupWarning()
        {
            // Include SDK components flagged to prevent saving, and exclude prefab assets.
            var clientSim = Array.Find(Resources.FindObjectsOfTypeAll<ClientSimMain>(),
                candidate => candidate.gameObject.scene.isLoaded && candidate.isActiveAndEnabled);
            if (!clientSim) return true;

            var menu = clientSim.GetComponentInChildren<ClientSimMenu>();
            if (!menu) return true;

            var page = menu.GetDisplayedPage();
            if (page != ClientSimMenu.ClientSimDisplayedPage.WARNING_PAGE &&
                page != ClientSimMenu.ClientSimDisplayedPage.DELAYED_START_PAGE) return true;

            var canvas = menu.GetComponentInChildren<Canvas>();
            if (!canvas || !canvas.isActiveAndEnabled) return true;

            // The canvas can use the player camera before ClientSim's camera stack allows the menu to close.
            var cameraStack = clientSim.GetComponentInChildren<ClientSimStackedVRCameraSystem>();
            if (!cameraStack || cameraStack.Cameras == null || cameraStack.Cameras.Count == 0) return false;

            if (page == ClientSimMenu.ClientSimDisplayedPage.WARNING_PAGE)
            {
                menu.WarningAccepted();
                Note("ClientSim startup warning accepted");
            }
            return true;
        }

        static void Note(string message) =>
            File.AppendAllText(run.folder + "/steps.txt", EditorApplication.timeSinceStartup.ToString("F3") + " " + message + "\n");

        [MenuItem("Agents/World Verification/Cancel Run")]
        public static void Cancel()
        {
            if (run != null) Finish("ABORT", "Cancelled");
        }

        static void Finish(string status, string detail, bool stop = true)
        {
            var ending = run;
            finishing = true;
            hasSteps = false;
            run = null;
            entered = false;
            SessionState.EraseString(Key);
            EditorApplication.update -= Tick;
            try
            {
                try { steps?.Dispose(); }
                finally { scenario?.Cleanup(); }
            }
            catch (Exception e)
            {
                status = "ERROR";
                detail += " / Cleanup: " + e.Message;
            }
            finally
            {
                steps = null;
                scenario = null;
                step = null;
                finishing = false;
                if (stop && ending.ownsPlay && EditorApplication.isPlayingOrWillChangePlaymode)
                    EditorApplication.ExitPlaymode();
            }
            File.WriteAllText(ending.folder + "/result.txt", status + " / " + ending.step + " / " + detail + "\n");
            Debug.Log("World Verification " + status + " " + ending.folder);
        }
    }
}
#endif
