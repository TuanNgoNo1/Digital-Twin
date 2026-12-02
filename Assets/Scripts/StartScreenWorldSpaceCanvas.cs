using UnityEngine;

/// <summary>Fixed spatial menu; desktop framing can be disabled when an XR camera takes over.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Canvas))]
[DefaultExecutionOrder(-100)]
public sealed class StartScreenWorldSpaceCanvas : MonoBehaviour
{
    // Reserved for StartScene RenderTexture previews (31 is the existing wire overlay).
    public const int PartsPreviewLayer = 29;
    public const int TutorialPreviewLayer = 30;
    [SerializeField] private Camera eventCamera;
    [SerializeField] private Vector2 designResolution = new Vector2(1920f, 1080f);
    [SerializeField, Min(0.0001f)] private float metresPerUnit = 0.001f;
    [SerializeField] private bool frameForDesktop = true;
    [SerializeField, Range(0.5f, 1f)] private float viewportFill = 0.94f;
    private float lastAspect = -1f;

    public static void NormalizePreviewModel(Transform model)
    {
        // RenderTexture models must not inherit the Canvas's pixel-to-metre scale.
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        if (bounds.size.y > 0.000001f)
            model.localScale *= 1f / bounds.size.y;
    }

    public void Configure(Camera camera)
    {
        eventCamera = camera;
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = eventCamera;
        if (eventCamera != null)
            eventCamera.cullingMask &= ~((1 << PartsPreviewLayer) | (1 << TutorialPreviewLayer) | (1 << 31));
        RectTransform rect = (RectTransform)transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = designResolution;
        rect.localScale = Vector3.one * metresPerUnit;
        foreach (Canvas child in GetComponentsInChildren<Canvas>(true))
            child.worldCamera = eventCamera;
        lastAspect = -1f;
        FitDesktopCamera();
    }

    private void Awake()
    {
        Configure(eventCamera != null ? eventCamera : Camera.main);
    }

    private void LateUpdate() => FitDesktopCamera();

    private void FitDesktopCamera()
    {
        if (!frameForDesktop || eventCamera == null || eventCamera.stereoEnabled)
            return;
        float aspect = eventCamera.aspect;
        if (aspect <= 0f || Mathf.Approximately(lastAspect, aspect))
            return;
        lastAspect = aspect;
        float distance = Vector3.Dot(transform.position - eventCamera.transform.position,
            eventCamera.transform.forward);
        if (distance <= eventCamera.nearClipPlane)
            return;
        float height = designResolution.y * transform.lossyScale.y;
        float width = designResolution.x * transform.lossyScale.x;
        float halfHeight = Mathf.Max(height, width / aspect) * 0.5f / viewportFill;
        if (eventCamera.orthographic)
            eventCamera.orthographicSize = halfHeight;
        else
            eventCamera.fieldOfView = 2f * Mathf.Atan(halfHeight / distance) * Mathf.Rad2Deg;
    }
}
