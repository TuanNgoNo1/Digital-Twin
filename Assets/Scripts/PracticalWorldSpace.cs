using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Spatial presentation only. CircuitManager remains the authority for wiring and steps.</summary>
public sealed class PracticalWorldSpace : MonoBehaviour
{
    public bool VrLayoutActive { get; set; }
    private Camera view;
    private CircuitManager circuit;
    private Renderer[] modelRenderers;
    private Renderer[] boardRenderers;
    private bool? showingOperation;
    private float lastAspect;
    private Vector3 operationCameraPosition;

    private Transform heading;
    private Vector3 panelCenter;
    private Quaternion panelRotation;
    private float pixelScale;
    private readonly HashSet<Canvas> converted = new HashSet<Canvas>();

    public void InitializeBoard()
    {
        view = Camera.main;
        var model = GameObject.Find("3D_Thay_Tien_1");
        var authored = FindFirstObjectByType<SceneAuthoredWiringBoard>(FindObjectsInactive.Include);
        if (view == null || model == null || authored == null)
        {
            Debug.LogError("[SpatialPractice] Missing camera, 3D model or authored socket poses.");
            return;
        }
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        foreach (var renderer in renderers) renderer.enabled = true;
        if (authored.boardRenderer != null) authored.boardRenderer.gameObject.SetActive(false);
        if (authored.jackVisualRoot != null) authored.jackVisualRoot.SetActive(false);

        // Restore the model's original XY mapping, then project onto its physical surface in Z.
        var probes = new List<MeshCollider>();
        foreach (var mesh in model.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mesh.sharedMesh == null) continue;
            var probe = mesh.gameObject.AddComponent<MeshCollider>();
            probe.sharedMesh = mesh.sharedMesh;
            probes.Add(probe);
        }
        Physics.SyncTransforms();
        int aligned = 0;
        for (int i = 0; i < authored.sockets.Count; i++)
        {
            var socket = authored.sockets[i];
            if (socket == null || i >= authored.operationPositions.Count) continue;
            var position = authored.operationPositions[i];
            var origin = new Vector3(position.x, position.y, view.transform.position.z);
            var ray = new Ray(origin, Vector3.forward);
            float nearest = float.PositiveInfinity;
            foreach (var probe in probes)
                if (probe.Raycast(ray, out RaycastHit hit, 100f) && hit.distance < nearest)
                    nearest = hit.distance;
            if (!float.IsInfinity(nearest)) { position.z = origin.z + nearest - 0.001f; aligned++; }
            else Debug.LogWarning("[SpatialPractice] No model surface at socket " + socket.socketID + "; retained authored Z.");
            socket.transform.SetPositionAndRotation(position, authored.operationRotations[i]);
        }
        foreach (var probe in probes) { probe.enabled = false; Destroy(probe); }

        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        foreach (var behaviour in view.GetComponents<MonoBehaviour>())
            if (behaviour is LockedCameraController || behaviour is ResponsiveCameraFraming) behaviour.enabled = false;
        view.transform.rotation = Quaternion.identity;
        view.orthographic = false;
        view.fieldOfView = 48f;
        modelRenderers = renderers;
        boardRenderers = renderers.Where(r => r.name == "Board").ToArray();
        if (boardRenderers.Length == 0) boardRenderers = renderers;
        circuit = GetComponent<CircuitManager>();
        FitView(renderers);
        operationCameraPosition = view.transform.position;
        float tangent = Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * 0.5f);
        panelCenter = view.transform.position;
        panelCenter.z = bounds.min.z - 0.025f;
        float height = 2f * (panelCenter.z - view.transform.position.z) * tangent;
        panelRotation = Quaternion.identity;
        pixelScale = height / 1080f;
        heading = GameObject.Find("PracticeHeading_WorldSpace")?.transform;
        if (heading == null) heading = new GameObject("PracticeHeading_WorldSpace").transform;
        Debug.Log($"[SpatialPractice] Model enabled; {aligned}/{authored.sockets.Count} sockets projected onto model.");
        ConvertUi();
    }

    private void FitView(Renderer[] renderers)
    {
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        // Fit the model into the available area beside the guide and below the heading.
        // Move the camera only: socket coordinates and the model scale remain stable.
        float tangent = Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * 0.5f);
        float minimum = bounds.extents.z + view.nearClipPlane + 0.01f;
        float maximum = minimum + bounds.size.magnitude * 10f;
        Rect available = new Rect(0.36f, 0.06f, 0.59f, 0.73f);
        Vector3 fittedPosition = view.transform.position;
        for (int iteration = 0; iteration < 28; iteration++)
        {
            float candidate = (minimum + maximum) * 0.5f;
            Vector3 position = bounds.center - Vector3.forward * candidate;
            Vector2 lower = Vector2.one * float.NegativeInfinity;
            Vector2 upper = Vector2.one * float.PositiveInfinity;
            foreach (var renderer in renderers)
            {
                // Individual bounds avoid reserving empty space above the projecting table.
                var part = renderer.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = part.center + Vector3.Scale(part.extents,
                        new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1,
                            (corner & 4) == 0 ? -1 : 1));
                    float halfHeight = (point.z - position.z) * tangent;
                    float halfWidth = halfHeight * view.aspect;
                    lower.x = Mathf.Max(lower.x, point.x - (2f * available.xMax - 1f) * halfWidth);
                    upper.x = Mathf.Min(upper.x, point.x - (2f * available.xMin - 1f) * halfWidth);
                    lower.y = Mathf.Max(lower.y, point.y - (2f * available.yMax - 1f) * halfHeight);
                    upper.y = Mathf.Min(upper.y, point.y - (2f * available.yMin - 1f) * halfHeight);
                }
            }
            if (lower.x <= upper.x && lower.y <= upper.y)
            {
                maximum = candidate;
                fittedPosition = new Vector3((lower.x + upper.x) * 0.5f,
                    (lower.y + upper.y) * 0.5f, position.z);
            }
            else minimum = candidate;
        }
        view.transform.position = fittedPosition;
    }

    private void LateUpdate()
    {
        ConvertUi();
        if (VrLayoutActive) return;
        if (view == null || circuit == null || modelRenderers == null) return;
        bool operation = circuit.VisiblePracticeStepIndex >= 3;
        if (showingOperation == operation && Mathf.Approximately(lastAspect, view.aspect))
        {
            KeepUiInFrontOfModel();
            return;
        }
        Vector3 previous = view.transform.position;
        if (!Mathf.Approximately(lastAspect, view.aspect))
        {
            FitView(modelRenderers);
            operationCameraPosition = view.transform.position;
        }
        if (operation) view.transform.position = operationCameraPosition;
        else FitView(boardRenderers);
        Vector3 delta = view.transform.position - previous;
        // Keep UI at the same distance and screen position while changing the board view.
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (canvas.gameObject.scene == gameObject.scene && canvas.isRootCanvas &&
                canvas.renderMode == RenderMode.WorldSpace)
                canvas.transform.position += delta;
        panelCenter += delta;
        showingOperation = operation;
        lastAspect = view.aspect;
        KeepUiInFrontOfModel();
    }

    private void KeepUiInFrontOfModel()
    {
        // World-space sortingOrder does not bypass the opaque model's depth buffer.
        // Reproject UI onto a nearer plane, preserving its apparent size and position.
        float nearest = modelRenderers.Min(r => r.bounds.min.z) - view.transform.position.z;
        float farthestUi = Mathf.Max(view.nearClipPlane + 0.01f, nearest * 0.65f);
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (canvas.gameObject.scene != gameObject.scene || !canvas.isRootCanvas ||
                canvas.renderMode != RenderMode.WorldSpace ||
                (!canvas.name.EndsWith("_Canvas") && !canvas.name.Contains("HMI"))) continue;
            float depth = canvas.transform.position.z - view.transform.position.z;
            float target = farthestUi;
            if (canvas.name == "StepResultPopup_Canvas") target *= 0.85f;
            target = Mathf.Max(view.nearClipPlane + 0.005f, target);
            if (depth <= target || depth <= 0f) continue;
            float ratio = target / depth;
            canvas.transform.position = view.transform.position +
                (canvas.transform.position - view.transform.position) * ratio;
            canvas.transform.localScale *= ratio;
            canvas.worldCamera = view;
        }
    }

    private void ConvertUi()
    {
        if (view == null || heading == null) return;
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (canvas.gameObject.scene != gameObject.scene || converted.Contains(canvas)) continue;
            if (canvas.renderMode == RenderMode.WorldSpace) continue;
            converted.Add(canvas);
            if (canvas.name == "PracticalWorkspaceMasks_Canvas") { canvas.gameObject.SetActive(false); continue; }
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = view;
            var rect = (RectTransform)canvas.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
            rect.sizeDelta = new Vector2(1920f, 1080f);
            rect.SetPositionAndRotation(panelCenter - Vector3.forward * (canvas.sortingOrder * 0.000001f), panelRotation);
            rect.localScale = Vector3.one * pixelScale;
            if (canvas.name == "StepNavigation_Canvas" || canvas.name == "PDTwinPointRuntime_Canvas")
                rect.SetParent(heading, true);
            if (canvas.name == "PracticalWorkspace_Canvas")
                foreach (Transform child in rect)
                    if (child.name == "PageBackground" || child.name.StartsWith("ModelPanel")) child.gameObject.SetActive(false);
            // HMI is a separate panel beside the physical board, not a screen covering the motor.
            if (canvas.name.Contains("HMI"))
            {
                rect.position -= Vector3.right * pixelScale * 1200f;
                rect.position -= Vector3.up * pixelScale * 140f;
            }
        }
    }
}
