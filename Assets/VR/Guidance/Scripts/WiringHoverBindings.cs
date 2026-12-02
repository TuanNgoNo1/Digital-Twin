using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PDTwin.Guidance
{
    public sealed class WiringHoverBindings : MonoBehaviour
    {
        public TutorialManager manager;
        readonly List<GuidanceHoverTarget> owned = new();
        readonly List<Component> components = new();
        readonly Dictionary<Graphic, bool> graphics = new();
        readonly Dictionary<string, GuidanceContent> content = new();
        float nextScan;
        static readonly string[] devices = { "DEVICE_PLC", "DEVICE_HMI", "DEVICE_MOTOR", "DEVICE_ENCODER", "DEVICE_BREAKER" };
        static readonly Dictionary<string, string> names = new()
        {
            { "PTITStatusBar", "UI_HEADING" }, { "Status_COM3", "UI_GATEWAY" },
            { "Status_PLC", "UI_TELEMETRY" }, { "ScoreSummaryButton", "UI_SCORE" },
            { "StepNavigationBar", "UI_PROGRESS" }, { "GuideCard", "UI_GUIDE_PANEL" },
            { "WireGuide", "UI_SOCKET_PAIR" }, { "ResetStepButton", "UI_REDO" },
            { "GuideReturnButton", "UI_BACK" }, { "StepTitle", "UI_STEP_NAME" }, { "Heading", "UI_STEP_NAME" }
        };
        void Update()
        {
            if (manager == null) return;
            manager.RefreshWiringInputLock();
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 0.5f;
            Bind();
            manager.TryBeginWiringIntroduction(GetComponent<CircuitManager>());
        }
        public void Bind()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var adapter in root.GetComponentsInChildren<VRComponentAdapter>(true))
                    if (adapter.Index >= 0 && adapter.Index < devices.Length) Attach(adapter.gameObject, devices[adapter.Index]);
                foreach (var socket in root.GetComponentsInChildren<VRWiringSocket>(true)) Attach(socket.gameObject, "UI_SOCKET_NAME");
                foreach (var item in root.GetComponentsInChildren<Transform>(true))
                {
                    if (item.name == "Board" && item.GetComponent<MeshFilter>() != null && item.GetComponent<GuidanceHoverTarget>() == null)
                    {
                        var collider = item.GetComponent<Collider>();
                        if (collider == null)
                        {
                            var meshCollider = item.gameObject.AddComponent<MeshCollider>();
                            meshCollider.sharedMesh = item.GetComponent<MeshFilter>().sharedMesh;
                            components.Add(meshCollider);
                        }
                        var xr = item.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
                        if (xr == null) { xr = item.gameObject.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>(); components.Add(xr); }
                        Attach(item.gameObject, "DEVICE_BOARD");
                        item.GetComponent<GuidanceHoverTarget>().blockSelection = true;
                    }
                    if (item.name == "StepResultPopup_Canvas" || item.name == "SubmitConfirmation" || item.name == "ModeTransitionBanner")
                    {
                        var blocker = item.GetComponent<GuidancePriorityBlocker>();
                        if (blocker == null)
                        {
                            blocker = item.gameObject.AddComponent<GuidancePriorityBlocker>();
                            blocker.manager = manager;
                            components.Add(blocker);
                            manager.SetBlocked(blocker, item.gameObject.activeInHierarchy);
                        }
                    }
                    if (names.TryGetValue(item.name, out var id)) Attach(item.gameObject, id);
                }
            }
        }
        public void Attach(GameObject target, string id, string folder = "T3")
        {
            if (!content.TryGetValue(id, out var value))
            {
                value = Resources.Load<GuidanceContent>("Guidance/" + folder + "/" + id);
                content[id] = value;
            }
            if (value == null) return;
            var hover = target.GetComponent<GuidanceHoverTarget>();
            if (hover == null) { hover = target.AddComponent<GuidanceHoverTarget>(); owned.Add(hover); }
            hover.manager = manager;
            hover.content = value;
            var graphic = target.GetComponent<Graphic>();
            if (graphic != null && !graphics.ContainsKey(graphic))
            {
                graphics[graphic] = graphic.raycastTarget;
                graphic.raycastTarget = true;
            }
            if (graphic != null)
            {
                var canvas = graphic.canvas;
                if (canvas != null && canvas.GetComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>() == null)
                    components.Add(canvas.gameObject.AddComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>());
            }
        }
        void OnDestroy()
        {
            foreach (var item in owned) if (item != null) Destroy(item);
            foreach (var item in graphics) if (item.Key != null) item.Key.raycastTarget = item.Value;
            foreach (var item in components) if (item != null) Destroy(item);
        }
    }
}
