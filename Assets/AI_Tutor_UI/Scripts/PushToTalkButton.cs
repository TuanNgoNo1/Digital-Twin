using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PDTwin.AITutor
{
    public sealed class PushToTalkButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ICancelHandler
    {
        public event Action RecordingStarted;
        public event Action RecordingStopped;
        public event Action RecordingCanceled;
        public event Action AppearanceChanged;

        public bool IsRecording { get; private set; }
        public bool IsHovered => hoveredPointer.HasValue;
        public bool Interactable { get; private set; } = true;

        private int? hoveredPointer;
        private int? heldPointer;

        public bool BeginPress(int pointerId)
        {
            if (!isActiveAndEnabled || !Interactable || IsRecording) return false;
            heldPointer = pointerId;
            IsRecording = true;
            RecordingStarted?.Invoke();
            AppearanceChanged?.Invoke();
            return true;
        }

        public void EndPress(int pointerId)
        {
            if (!IsRecording || heldPointer != pointerId) return;
            heldPointer = null;
            IsRecording = false;
            RecordingStopped?.Invoke();
            AppearanceChanged?.Invoke();
        }

        public void CancelPress()
        {
            if (!IsRecording) return;
            IsRecording = false;
            heldPointer = null;
            RecordingCanceled?.Invoke();
            AppearanceChanged?.Invoke();
        }

        public void SetInteractable(bool value)
        {
            Interactable = value;
            if (!value) CancelPress();
            AppearanceChanged?.Invoke();
        }

        public void OnPointerEnter(PointerEventData data)
        {
            hoveredPointer = data.pointerId;
            AppearanceChanged?.Invoke();
        }

        public void OnPointerExit(PointerEventData data)
        {
            if (hoveredPointer != data.pointerId) return;
            hoveredPointer = null;
            AppearanceChanged?.Invoke();
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left) BeginPress(data.pointerId);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left) EndPress(data.pointerId);
        }

        public void OnCancel(BaseEventData data) => CancelPress();
        private void OnApplicationFocus(bool focused) { if (!focused) CancelPress(); }
        private void OnApplicationPause(bool paused) { if (paused) CancelPress(); }
        private void OnDisable()
        {
            hoveredPointer = null;
            CancelPress();
            AppearanceChanged?.Invoke();
        }
    }
}
