using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Scene-authored presentation data for the flat wiring board. SocketPoint
/// components remain on the existing Sockets hierarchy; this component only
/// stores their operation/wiring poses and the persistent visual objects.
/// </summary>
public sealed class SceneAuthoredWiringBoard : MonoBehaviour
{
    public Renderer boardRenderer;
    public Transform socketsRoot;
    public GameObject jackVisualRoot;
    public List<SocketPoint> sockets = new List<SocketPoint>();
    public List<Vector3> operationPositions = new List<Vector3>();
    public List<Quaternion> operationRotations = new List<Quaternion>();
    public List<Vector3> wiringPositions = new List<Vector3>();
    public List<Quaternion> wiringRotations = new List<Quaternion>();

    private readonly Dictionary<SocketPoint, TMPro.TextMeshProUGUI> socketLabels = new();

    private void Start()
    {
        foreach (var socket in sockets)
        {
            if (socket == null || socketLabels.ContainsKey(socket)) continue;
            var labelObject = new GameObject("SocketLabel_" + socket.socketID,
                typeof(RectTransform), typeof(Canvas));
            labelObject.transform.SetParent(transform, false);
            var canvas = labelObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)labelObject.transform;
            rect.sizeDelta = new Vector2(65f, 12f);
            rect.localScale = Vector3.one * 0.001f;
            var background = labelObject.AddComponent<UnityEngine.UI.Image>();
            background.color = Color.white;
            background.raycastTarget = false;

            var textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(rect, false);
            var text = textObject.AddComponent<TMPro.TextMeshProUGUI>();
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.sizeDelta = Vector2.zero;
            text.text = socket.socketID;
            text.fontSize = 8f;
            text.color = GetSocketLabelColor(socket.acceptColor);
            text.fontStyle = TMPro.FontStyles.Bold;
            text.raycastTarget = false;
            text.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            bool onRight = socket.socketID == "+V0" || socket.socketID == "+V1";
            text.alignment = TMPro.TextAlignmentOptions.Center;
            // Fit the white backing to the name with a narrow margin.
            Vector2 preferredSize = text.GetPreferredValues(socket.socketID);
            rect.sizeDelta = preferredSize + new Vector2(2f, 1f);
            rect.pivot = new Vector2(onRight ? 0f : 1f, 0f);
            socketLabels.Add(socket, text);
        }
    }

    private static Color GetSocketLabelColor(WireColor color)
    {
        switch (color)
        {
            case WireColor.Red: return new Color(0.82f, 0.025f, 0.035f, 1f);
            case WireColor.Yellow: return new Color(1f, 0.72f, 0.02f, 1f);
            case WireColor.Black: return new Color(0.035f, 0.04f, 0.05f, 1f);
            case WireColor.Green: return new Color(0.02f, 0.55f, 0.14f, 1f);
            case WireColor.Blue: return new Color(0.05f, 0.25f, 0.85f, 1f);
            default: return new Color(0.035f, 0.04f, 0.05f, 1f);
        }
    }

    private void LateUpdate()
    {
        var camera = Camera.main;
        if (camera == null) return;
        // Horizontal board direction comes from the two supply sockets.
        var supply24 = sockets.Find(s => s != null && s.socketID == "24VDC");
        var supply5 = sockets.Find(s => s != null && s.socketID == "5VDC");
        Vector3 right = supply24 != null && supply5 != null ?
            Vector3.ProjectOnPlane(supply5.transform.position - supply24.transform.position, Vector3.up).normalized :
            transform.right;
        if (right.sqrMagnitude < 0.5f) right = transform.right;
        foreach (var pair in socketLabels)
        {
            if (pair.Key == null || pair.Value == null) continue;
            bool onRight = pair.Key.socketID == "+V0" || pair.Key.socketID == "+V1";
            bool nearCenter = pair.Key.socketID == "GND_5V" ||
                pair.Key.socketID == "Pin13" || pair.Key.socketID == "Pin15";
            float horizontalOffset = onRight ? 0.007f : (nearCenter ? 0.002f : -0.007f);
            var label = pair.Value.transform.parent;
            label.position = pair.Key.transform.position +
                right * horizontalOffset + Vector3.up * 0.006f -
                camera.transform.forward * 0.003f;
            label.rotation = camera.transform.rotation;
            // Keep physical text size independent of the board's parent scale.
            var parentScale = label.parent.lossyScale;
            label.localScale = new Vector3(0.001f / Mathf.Max(Mathf.Abs(parentScale.x), 0.0001f),
                0.001f / Mathf.Max(Mathf.Abs(parentScale.y), 0.0001f),
                0.001f / Mathf.Max(Mathf.Abs(parentScale.z), 0.0001f));
        }
    }

    public bool TryGetPoses(
        SocketPoint socket,
        out Vector3 operationPosition,
        out Quaternion operationRotation,
        out Vector3 wiringPosition,
        out Quaternion wiringRotation)
    {
        int index = sockets.IndexOf(socket);
        bool valid = index >= 0 &&
            index < operationPositions.Count && index < operationRotations.Count &&
            index < wiringPositions.Count && index < wiringRotations.Count;
        if (valid)
        {
            operationPosition = operationPositions[index];
            operationRotation = operationRotations[index];
            wiringPosition = wiringPositions[index];
            wiringRotation = wiringRotations[index];
            return true;
        }

        operationPosition = wiringPosition = socket != null ? socket.transform.position : Vector3.zero;
        operationRotation = wiringRotation = socket != null ? socket.transform.rotation : Quaternion.identity;
        return false;
    }
}
