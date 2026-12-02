using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace PDTwin.Guidance
{
    public sealed class GuidanceHoverTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, UnityEngine.XR.Interaction.Toolkit.Filtering.IXRSelectFilter
    {
        public TutorialManager manager;
        public GuidanceContent content;
        public bool blockSelection;
        public bool canProcess => blockSelection && isActiveAndEnabled;
        public bool Process(UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor source, UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable target) => !blockSelection;
        XRBaseInteractable interactable;
        public Bounds WorldBounds()
        {
            if (transform is RectTransform rect)
            {
                var corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                var bounds = new Bounds(corners[0], Vector3.zero);
                foreach (var corner in corners) bounds.Encapsulate(corner);
                return bounds;
            }
            var colliders = interactable != null ? interactable.colliders : null;
            var result = new Bounds(transform.position, Vector3.zero);
            bool found = false;
            if (colliders != null) foreach (var collider in colliders)
            {
                if (collider == null) continue;
                if (!found) { result = collider.bounds; found = true; }
                else result.Encapsulate(collider.bounds);
            }
            return result;
        }

        void OnEnable()
        {
            interactable = GetComponent<XRBaseInteractable>();
            if (interactable == null) return;
            interactable.selectFilters.Add(this);
            interactable.hoverEntered.AddListener(Enter);
            interactable.hoverExited.AddListener(Exit);
        }
        void Enter(HoverEnterEventArgs args) => manager?.Enter(this, args.interactorObject);
        void Exit(HoverExitEventArgs args) => manager?.Exit(this, args.interactorObject);
        public void OnPointerEnter(PointerEventData data) => manager?.Enter(this, data.pointerId);
        public void OnPointerExit(PointerEventData data) => manager?.Exit(this, data.pointerId);
        void OnDisable()
        {
            if (interactable != null)
            {
                interactable.selectFilters.Remove(this);
                interactable.hoverEntered.RemoveListener(Enter);
                interactable.hoverExited.RemoveListener(Exit);
            }
            manager?.Remove(this);
        }
    }
}
