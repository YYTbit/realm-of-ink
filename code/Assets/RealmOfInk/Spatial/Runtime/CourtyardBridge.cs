using System.Collections.Generic;
using RealmOfInk.Shared;
using UnityEngine;

namespace RealmOfInk.Spatial
{
    public sealed class CourtyardBridge : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour factoryComponent;
        private readonly List<Vector3> stroke = new List<Vector3>();
        private DrawEntity bridge;
        private LineRenderer preview;
        private Material ink;
        private OrbitCamera rig;
        private SpacePickerComponent picker;
        private Vector3 savedPosition;
        private Quaternion savedRotation;
        private bool dragging;
        public Vector2? Nib => Drawing && stroke.Count>0
            ? (Vector2)(picker.ViewCamera.WorldToViewportPoint((stroke[stroke.Count-1]+Vector3.up*.035f)*scale))
            : (Vector2?)null;
        public bool Drawing { get; private set; }
        public const float NearBank = -5.1f;
        public const float FarBank = -2.55f;
        private static readonly Vector3 StartPad = new Vector3(0, 0.075f, NearBank - 0.35f);
        private static readonly Vector3 EndPad = new Vector3(0, 0.075f, FarBank + 0.35f);
        private const float Snap = 0.72f;
        private GameObject pads;
        private bool invalid;
        public bool Built => bridge.Root;
        public int Samples => Drawing ? stroke.Count : acceptedSamples;
        public int Vertices => bridge.Mesh ? bridge.Mesh.vertexCount : 0;
        public ulong Triangles => bridge.Mesh ? bridge.Mesh.GetIndexCount(0)/3 : 0;
        public event System.Action<Vector3[]> StrokeAccepted;
        int acceptedSamples;
        public float HintUntil { get; private set; }
        public string Hint { get; private set; }
        public static bool OverWater(float z) => z > NearBank - 0.2f && z < FarBank + 0.2f;

        private float scale = 1f;

        public void Initialize(OrbitCamera orbit, SpacePickerComponent space, float campusScale = 1f)
        {
            scale = campusScale;
            rig = orbit;
            picker = space;
            var obj = new GameObject("Bridge preview");
            obj.transform.SetParent(transform, false);
            preview = obj.AddComponent<LineRenderer>();
            preview.positionCount = 0;
            preview.widthMultiplier = 0.09f;
            ink = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            ink.color = new Color(0.05f, 0.85f, 0.8f);
            preview.sharedMaterial = ink;
            pads = gameObject.AddComponent<CourtyardRiver>().Create(StartPad, EndPad);
        }

        int button;
        bool journey;
        public void Begin(bool rightButton=false)
        {
            if (Drawing) return;
            journey=rightButton;button=0;
            Drawing = true;
            pads.SetActive(true);
            rig.enabled = false;
            var camera = picker.ViewCamera.transform;
            savedPosition = camera.position;
            savedRotation = camera.rotation;
            if (rightButton && rig.FirstPerson)
            {
                // Look down at the two rings from the bank, keeping both in the eye camera.
                var eye = savedPosition;
                eye.z = Mathf.Min(eye.z, StartPad.z * scale - 1.25f);
                var near = (StartPad * scale - eye).normalized;
                var far = (EndPad * scale - eye).normalized;
                camera.SetPositionAndRotation(eye, Quaternion.LookRotation(near + far));
            }
            else camera.SetPositionAndRotation(new Vector3(0, 7.5f, -3.825f) * scale, Quaternion.Euler(90, 0, 0));
            if (bridge.Root) bridge.Root.SetActive(false);
            Hint = rightButton?"按住左键连接两岸金环，松手成桥    右键取消":"按住左键连接两岸金环，松手成桥  ·  Esc 取消";
        }

        public void ReadStroke(Rect hud)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || (journey?Input.GetMouseButtonDown(1):Input.GetKeyDown(KeyCode.B)))
            {
                Cancel();
                return;
            }
            Vector2 pixel = Input.mousePosition;
            bool inside = picker.ViewCamera.pixelRect.Contains(pixel)
                && !hud.Contains(new Vector2(pixel.x, Screen.height - pixel.y));
            if (Input.GetMouseButtonDown(button) && inside) dragging = true;
            if (!dragging) return;
            if (inside) Sample(pixel);
            else invalid = true;
            if (Input.GetMouseButtonUp(button)) Finish();
        }

        public void Sample(Vector2 pixel)
        {
            if (!Drawing || !picker.TryDrawPoint(pixel, out var point)) return;
            point /= scale;
            point.y = StartPad.y;
            if (stroke.Count == 0)
            {
                if (Vector3.Distance(point, StartPad) <= Snap) point = StartPad;
                else if (Vector3.Distance(point, EndPad) <= Snap) point = EndPad;
                else invalid = true;
            }
            if (Mathf.Abs(point.x) > 2.6f || point.z < StartPad.z - Snap || point.z > EndPad.z + Snap)
                invalid = true;
            if (stroke.Count > 0 && Vector3.Distance(stroke[stroke.Count - 1], point) < 0.025f) return;
            stroke.Add(point);
            ink.color = invalid ? new Color(1, 0.35f, 0.18f) : new Color(0.35f, 1, 0.87f);
            preview.positionCount = stroke.Count;
            preview.SetPosition(stroke.Count - 1, (point + Vector3.up * 0.035f) * scale);
        }

        private bool SnapStroke()
        {
            if (invalid || stroke.Count < 2) return false;
            bool reverse = stroke[0] == EndPad;
            var target = reverse ? StartPad : EndPad;
            if (Vector3.Distance(stroke[stroke.Count - 1], target) > Snap) return false;
            if (reverse) stroke.Reverse();
            // Keep the landings perpendicular to the banks and reject loops.
            float last = StartPad.z;
            foreach (var point in stroke)
            {
                if (point.z < last - 0.45f) return false;
                last = Mathf.Max(last, point.z);
            }
            // Resample across the river. A short Gaussian removes mouse jitter
            // while retaining separate left and right bends in a single stroke.
            var path = new Vector3[17];
            for (int i = 0; i < path.Length; i++)
            {
                float t = i / 16f;
                var p = Vector3.Lerp(StartPad, EndPad, t);
                float sum = 0, weight = 0;
                foreach (var point in stroke)
                {
                    float dz = point.z - p.z;
                    float w = Mathf.Exp(-7f * dz * dz);
                    sum += w * point.x;
                    weight += w;
                }
                float taper = Mathf.SmoothStep(0, 1, Mathf.Min(t, 1 - t) * 4);
                p.x = taper * Mathf.Clamp(sum / Mathf.Max(.001f, weight), -.65f, .65f);
                path[i] = p;
            }
            stroke.Clear();
            stroke.AddRange(path);
            return true;
        }

        internal static void ApplyInkLayer(GameObject root)
        {
            int layer = LayerMask.NameToLayer("InkWorld");
            if (layer < 0) return;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                renderer.gameObject.layer = layer;
        }

        public void SampleDemoBridge(float progress)
        {
            float t = Mathf.SmoothStep(0, 1, progress);
            float drift = .34f * Mathf.Sin(5.7f*t) + .088f * Mathf.Sin(15*t)
                        + .037f * Mathf.Sin(34*t) + .018f * Mathf.Sin(51*t);
            Vector3 point = Vector3.Lerp(StartPad, EndPad, t);
            point.x = drift * Mathf.Sin(Mathf.PI*t);
            point.y = 0;
            Sample(picker.ViewCamera.WorldToScreenPoint(point * scale));
        }

        public bool Finish()
        {
            if (!Drawing) return false;
            var input=stroke.ToArray();
            if (!SnapStroke() || !(factoryComponent is IDrawFactory factory)
                || !factory.TryCreate(DrawKind.Bridge, stroke, out var next))
            {
                Cancel();
                HintUntil = Time.time + 2.5f;
                Hint = Built ? "笔迹无效，已保留原桥，请重试" : "请从一个金环画到另一个，请重试";
                return false;
            }
            // Flatten the short crossing without changing the GeometryLab prototype.
            next.Root.transform.position *= scale;
            next.Root.transform.localScale = new Vector3(1, 0.32f, 1) * scale;
            ApplyInkLayer(next.Root);
            Physics.SyncTransforms();
            if (bridge.Root) Destroy(bridge.Root);
            bridge = next;
            acceptedSamples=input.Length;
            StrokeAccepted?.Invoke(input);
            Cancel();
            pads.SetActive(false);
            return true;
        }

        public bool HasFooting(float x, float z)
        {
            if (!OverWater(z)) return true;
            return OnDeck(x, z, out _) && OnDeck(x - 0.18f / scale, z, out _) && OnDeck(x + 0.18f / scale, z, out _);
        }

        private bool OnDeck(float x, float z, out RaycastHit hit)
        {
            hit = default;
            return bridge.Collider && bridge.Collider.Raycast(
                new Ray(new Vector3(x, 6, z) * scale, Vector3.down), out hit, 7 * scale) && hit.normal.y > 0.5f;
        }

        public float Surface(float x, float z)
        {
            float road = Mathf.Abs(x) <= 1.4f ? 0.05f * scale : 0;
            return OnDeck(x, z, out var hit) ? Mathf.Max(road, hit.point.y) : road;
        }

        public void InterruptStroke()
        {
            if(!Drawing) return;
            dragging=invalid=false;
            stroke.Clear();
            preview.positionCount=0;
        }

        public void Cancel()
        {
            if (!Drawing) return;
            Drawing = dragging = invalid = false;
            stroke.Clear();
            preview.positionCount = 0;
            picker.ViewCamera.transform.SetPositionAndRotation(savedPosition, savedRotation);
            rig.enabled = true;
            if (bridge.Root) bridge.Root.SetActive(true);
            Hint = null;
            pads.SetActive(!Built);
        }

        public void ClearBridge()
        {
            Cancel();
            if (bridge.Root)
            {
                bridge.Root.SetActive(false);
                Destroy(bridge.Root);
            }
            bridge = default;
            acceptedSamples=0;
            Hint = null;
            pads.SetActive(!Built);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) Cancel();
        }

        private void OnDisable() => Cancel();
        private void OnDestroy()
        {
            if (ink) Destroy(ink);
            if (bridge.Root) Destroy(bridge.Root);
        }
    }
}
