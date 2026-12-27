#if UNITY_EDITOR && !COMPILER_UDONSHARP
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VRC.SDKBase;
using Object = UnityEngine.Object;

namespace TonboWorkshop.WorldVerification
{
    public static class WorldUiAudit
    {
        public readonly struct View
        {
            public readonly string Name;
            public readonly Vector3 Origin;

            public View(string name, Vector3 origin)
            {
                Name = name;
                Origin = origin;
            }
        }

        // Normal world interaction, menu closed. User layer zero maps to Unity layer 22.
        public static int InteractiveMask(int passthrough) =>
            ~((1 << 5) | (1 << 10) | (1 << 12) | (1 << 18) | (passthrough << 22));

        [MenuItem("Agents/World Verification/Audit Selected Canvas")]
        static void Selected()
        {
            var canvas = Selection.activeGameObject?.GetComponentInParent<Canvas>();
            if (!canvas) throw new InvalidOperationException("Select a world canvas or one of its controls.");
            var origin = canvas.transform.TransformPoint(((RectTransform)canvas.transform).rect.center)
                - canvas.transform.forward * 2;
            var report = Check(canvas, new View("Front 2m (synthetic)", origin));
            string folder = ClientSimRun.Folder ?? ClientSimRun.Root + "/" + Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(folder);
            File.AppendAllLines(folder + "/ui.txt", report);
            Debug.Log("World Verification " + folder + "/ui.txt\n" + string.Join("\n", report));
        }

        public static List<string> Check(Canvas canvas, params View[] views)
        {
            if (!canvas || views == null || views.Length == 0 ||
                views.Any(v => string.IsNullOrWhiteSpace(v.Name)))
                throw new ArgumentException("Supply a canvas and named views.");
            var output = new List<string>();
            var descriptor = Object.FindObjectsOfType<VRC_SceneDescriptor>();
            var boxes = canvas.GetComponents<BoxCollider>();
            var raycaster = canvas.GetComponent<GraphicRaycaster>();
            var shape = canvas.GetComponent<VRC_UiShape>();
            var systems = Object.FindObjectsOfType<EventSystem>().Where(s => s.isActiveAndEnabled).ToArray();
            if (!canvas.isActiveAndEnabled || canvas.renderMode != RenderMode.WorldSpace)
                output.Add("FAIL Expected an active World Space Canvas");
            if (!shape || !shape.isActiveAndEnabled) output.Add("FAIL Missing or disabled UIShape on Canvas");
            if (!raycaster || !raycaster.isActiveAndEnabled) output.Add("FAIL Missing or disabled GraphicRaycaster");
            if (systems.Length != 1) output.Add("FAIL Expected one active EventSystem");
            if (descriptor.Length != 1) output.Add("REVIEW Expected one active Scene Descriptor");
            if (boxes.Length == 0) output.Add("REVIEW No BoxCollider yet. Verify SDK-generated bounds in Play.");
            else if (!boxes.Any(b => b.enabled)) output.Add("FAIL Disabled BoxCollider");
            int mask = descriptor.Length == 1 ? InteractiveMask(descriptor[0].interactThruLayers) : 0;
            if (output.Count == 0 && ((1 << canvas.gameObject.layer) & mask) == 0)
                output.Add("FAIL Canvas on passthrough layer " + canvas.gameObject.layer);

            bool ready = output.Count == 0;
            if (ready) output.Add("CONFIG " + PathOf(canvas.transform) + " mask=" + mask);
            var controls = CollectButtons(canvas, shape, ready, output);
            if (controls.Count == 0) return output;
            int samples = 0, clear = 0, failed = 0, probed = 0, passed = 0;
            if (!Physics.queriesHitTriggers) output.Add("REVIEW Physics.queriesHitTriggers disabled");
            if (!Application.isPlaying) output.Add("REVIEW Edit Mode checks geometry only. Repeat in Play for uGUI.");
            Physics.SyncTransforms();
            using (var probe = Application.isPlaying ? new GraphicProbe(systems[0]) : null)
            {
                foreach (var button in controls)
                {
                    string name = PathOf(button.transform);
                    var rect = (RectTransform)button.transform;
                    foreach (var view in views)
                    foreach (int percent in new[] { 10, 50, 90 })
                    {
                        Vector3 point = rect.TransformPoint(new Vector3(
                            Mathf.Lerp(rect.rect.xMin, rect.rect.xMax, percent / 100f), rect.rect.center.y));
                        string sample = name + " / " + view.Name + " / " + percent + "%";
                        string physical = Trace(boxes, view.Origin, point, mask);
                        output.Add(physical + " / " + sample);
                        samples++;
                        if (physical.StartsWith("FAIL")) failed++;
                        if (!physical.StartsWith("CLEAR")) continue;
                        clear++;
                        if (probe == null) continue;
                        string hit = probe.Hit(button, view.Origin, point);
                        output.Add(hit + " / " + sample);
                        probed++;
                        if (hit.StartsWith("PASS")) passed++;
                    }
                }
            }
            output.Add($"SUMMARY Physics checked={samples} clear={clear} fail={failed} review={samples - clear - failed}");
            output.Add($"SUMMARY uGUI checked={probed} pass={passed} fail={probed - passed} skipped={samples - probed}");
            return output;
        }

        static List<Button> CollectButtons(Canvas canvas, VRC_UiShape shape, bool ready, List<string> output)
        {
            var buttons = new List<Button>();
            var unsupported = new List<string>();
            int total = 0;
            bool hasActiveButton = false;
            foreach (var c in canvas.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!(c is Selectable || c is IPointerClickHandler || c is IPointerDownHandler ||
                    c is IPointerUpHandler || c is IDragHandler || c is IScrollHandler))
                    continue;
                if (c.GetComponentInParent<VRC_UiShape>(true) != shape) continue;
                string path = PathOf(c.transform);
                if (!(c is Button button))
                {
                    string type = c.GetType().Name;
                    unsupported.Add(type);
                    output.Add($"REVIEW Unsupported {type} {path}");
                    continue;
                }

                total++;
                hasActiveButton |= button.gameObject.activeInHierarchy;
                if (!ready) output.Add("REVIEW Button skipped due to setup " + path);
                else if (!(button.transform is RectTransform)) output.Add("REVIEW Button missing RectTransform " + path);
                else if (!button.isActiveAndEnabled || !button.IsInteractable())
                    output.Add("REVIEW Disabled button or CanvasGroup " + path);
                else buttons.Add(button);
            }
            if (ready && !hasActiveButton) output.Add("REVIEW No active buttons under this UIShape");
            var types = unsupported.GroupBy(t => t).Select(g => $"{g.Key}={g.Count()}");
            output.Add($"SUMMARY Button checked={buttons.Count} skipped={total - buttons.Count} unsupported={unsupported.Count}"
                + (unsupported.Count == 0 ? "" : " " + string.Join(" ", types)));
            return buttons;
        }

        static string PathOf(Transform t) => t.parent ? PathOf(t.parent) + "/" + t.name : t.name;

        static string Trace(BoxCollider[] boxes, Vector3 origin, Vector3 point, int mask)
        {
            Vector3 offset = point - origin;
            if (!(offset.sqrMagnitude > 0) || float.IsInfinity(offset.sqrMagnitude))
                return "REVIEW Invalid ray origin";
            var target = boxes[0].gameObject;
            if (Vector3.Dot(offset, target.transform.forward) <= 0) return "FAIL Behind Canvas";
            float gap = boxes.Where(b => b.enabled).Select(b => Vector3.Distance(b.ClosestPoint(point), point))
                .DefaultIfEmpty(float.NaN).Min();
            if (float.IsNaN(gap) || float.IsInfinity(gap)) return "REVIEW Invalid UIShape bounds";

            // Budget two float steps for world coordinates and eight for the rotated local offset.
            const float stepAtOne = 1f / (1 << 23);
            float radius = Vector3.Distance(point, target.transform.position);
            float tolerance = stepAtOne * (2 * point.magnitude + 8 * Mathf.Max(1f, radius));
            if (gap > tolerance) return $"FAIL Outside UIShape bounds gap={gap * 1000:F3}mm";
            // At low precision keep millimetre-scale gaps out of CLEAR.
            if (gap >= .001f) return $"REVIEW UIShape bounds precision gap={gap * 1000:F3}mm";

            var ray = new Ray(origin, offset.normalized);
            // ClientSim resolves UIShape on the hit GameObject. Multiple colliders can share that shape.
            var hits = Physics.RaycastAll(ray, offset.magnitude + .01f, mask, QueryTriggerInteraction.UseGlobal)
                .OrderBy(h => h.distance).ToArray();
            var face = hits.FirstOrDefault(h => h.collider.gameObject == target);
            if (!face.collider) return "REVIEW Target face not hit";
            foreach (var hit in hits)
            {
                var c = hit.collider;
                if (hit.distance > face.distance + .001f) break;
                if (c.gameObject == target) continue;
                string why = PathOf(c.transform) + " layer=" + c.gameObject.layer +
                    " ahead=" + (face.distance - hit.distance).ToString("F3") + "m";
                bool otherShape = c.GetComponent<VRC_UiShape>();
                bool conditional = c.GetComponent<VRC_Pickup>() || c.GetComponent<VRCStation>() ||
                    c.GetComponent<VRC.Udon.UdonBehaviour>() || c.gameObject.layer == 9;
                if (!otherShape && !conditional && c.isTrigger) continue;
                if (Math.Abs(face.distance - hit.distance) <= .001f) return "REVIEW Coincident " + why;
                if (otherShape) return "FAIL Other UIShape " + why;
                if (conditional) return "REVIEW Dynamic interaction " + why;
                return "FAIL Blocked " + why;
            }
            return "CLEAR Physics";
        }

        // Probe only in Play. Restore all participating canvases even when a custom raycaster throws.
        sealed class GraphicProbe : IDisposable
        {
            readonly EventSystem events;
            readonly Camera camera;
            bool rendered;
            readonly Dictionary<Canvas, Camera> previous = new Dictionary<Canvas, Camera>();

            public GraphicProbe(EventSystem events)
            {
                this.events = events;
                camera = new GameObject("UI audit", typeof(Camera)) { hideFlags = HideFlags.HideAndDontSave }
                    .GetComponent<Camera>();
                camera.enabled = false;
                camera.nearClipPlane = .001f;
                camera.targetTexture = RenderTexture.GetTemporary(512, 512, 16);
                foreach (var canvas in Object.FindObjectsOfType<Canvas>())
                    if (canvas.renderMode == RenderMode.WorldSpace && canvas.isRootCanvas)
                        previous.Add(canvas, canvas.worldCamera);
            }

            public string Hit(Button button, Vector3 origin, Vector3 point)
            {
                camera.transform.position = origin;
                camera.transform.LookAt(point);
                if (!rendered)
                {
                    foreach (var canvas in previous.Keys) canvas.worldCamera = camera;
                    Canvas.ForceUpdateCanvases();
                    // Refresh depths once per audit, even for controls created this frame in batch Play.
                    camera.Render();
                    rendered = true;
                }
                var pointer = new PointerEventData(events) { position = camera.WorldToScreenPoint(point) };
                var hits = new List<RaycastResult>();
                events.RaycastAll(pointer, hits);
                var first = hits.FirstOrDefault(h => h.module is GraphicRaycaster);
                if (!first.gameObject) return "FAIL No uGUI hit";
                var receiver = ExecuteEvents.GetEventHandler<IPointerClickHandler>(first.gameObject);
                return receiver == button.gameObject ? "PASS uGUI" : "FAIL uGUI intercepted by " + PathOf(first.gameObject.transform);
            }

            public void Dispose()
            {
                foreach (var entry in previous)
                    if (entry.Key) entry.Key.worldCamera = entry.Value;
                var texture = camera.targetTexture;
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(texture);
                Object.DestroyImmediate(camera.gameObject);
            }
        }
    }
}
#endif
