using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

public sealed class VRPracticeInput : MonoBehaviour
{
    readonly List<TrackedDeviceGraphicRaycaster> raycasters = new();
    readonly List<BaseInputModule> suspendedModules = new();
    readonly List<GameObject> socketTargets = new();
    XRUIInputModule module;
    bool ownsModule;

    public void Initialize(XRInteractionManager manager)
    {
        var eventSystem = EventSystem.current ?? FindFirstObjectByType<EventSystem>();
        if (eventSystem != null)
        {
            foreach (var input in eventSystem.GetComponents<BaseInputModule>())
                if (input.enabled && input is not XRUIInputModule)
                {
                    suspendedModules.Add(input);
                    input.enabled = false;
                }

            module = eventSystem.GetComponent<XRUIInputModule>();
            if (module == null)
            {
                module = eventSystem.gameObject.AddComponent<XRUIInputModule>();
                ownsModule = true;
            }
        }

        var circuit = FindFirstObjectByType<CircuitManager>();
        var board = FindFirstObjectByType<SceneAuthoredWiringBoard>();
        if (circuit == null || board == null) return;
        foreach (var socket in board.sockets)
        {
            if (socket == null || socket.GetComponentInChildren<VRWiringSocket>(true) != null) continue;
            float diameter = 0.014f;
            foreach (var neighbor in board.sockets)
            {
                if (neighbor == null || neighbor == socket) continue;
                float distance = Vector3.Distance(socket.transform.position, neighbor.transform.position);
                if (distance > 0.0001f) diameter = Mathf.Min(diameter, distance * 0.8f);
            }
            socket.ConfigureXRFocusRing(diameter);
            // Keep the authored collider dimensions; no enlarged VR hit area.
            var hitArea = new GameObject("VR Socket Target");
            hitArea.SetActive(false);
            hitArea.transform.SetParent(socket.transform, false);
            var target = hitArea.AddComponent<VRWiringSocket>();
            target.colliders.AddRange(socket.GetComponents<Collider>());
            target.Bind(circuit, socket, manager);
            socketTargets.Add(hitArea);
            hitArea.SetActive(true);
        }
    }

    void LateUpdate()
    {
        if (module == null) return;
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (canvas.gameObject.scene != gameObject.scene || canvas.renderMode != RenderMode.WorldSpace ||
                canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null ||
                canvas.GetComponent<TrackedDeviceGraphicRaycaster>() != null) continue;
            var raycaster = canvas.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            raycaster.checkFor3DOcclusion = false;
            raycasters.Add(raycaster);
        }
    }

    void OnDestroy()
    {
        if (ownsModule && module != null)
        {
            module.enabled = false;
            Destroy(module);
        }
        foreach (var input in suspendedModules) if (input != null) input.enabled = true;
        foreach (var target in socketTargets) if (target != null) Destroy(target);
        foreach (var raycaster in raycasters) if (raycaster != null) Destroy(raycaster);
    }
}
