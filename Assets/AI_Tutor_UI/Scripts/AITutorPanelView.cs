using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PDTwin.AITutor
{
    public enum AITutorState { Ready, Recording, Transcribing, Searching, Answered, Error }
    public enum AITutorInteractionMode { Desktop, VR }

    public sealed class AITutorPanelView : MonoBehaviour
    {
        [SerializeField] private Text contextLabel, statusLabel, micTitle, micHint, controlHint, toggleLabel, modeLabel;
        [SerializeField] private Button toggle;
        [SerializeField] private GameObject body;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private AITutorMessage userMessage, assistantMessage;
        [SerializeField] private PushToTalkButton microphone;
        [SerializeField] private Image microphoneFill, microphoneBorder;
        [SerializeField] private AITutorInteractionMode interactionMode;

        private static readonly Color Blue = new Color32(20, 97, 216, 255);
        private static readonly Color LightBlue = new Color32(126, 190, 255, 255);
        private static readonly Color Red = new Color32(177, 42, 57, 255);
        private static readonly Color Busy = new Color32(81, 98, 121, 255);
        private Coroutine scrollRoutine;
        private bool canExpand = true;
        private AITutorState state;

        public PushToTalkButton Microphone => microphone;
        public AITutorState State => state;
        public bool IsExpanded => body.activeSelf;

        private void Awake()
        {
            toggle.onClick.AddListener(Toggle);
            microphone.AppearanceChanged += RefreshMicrophone;
            SetInteractionMode(interactionMode);
            SetState(AITutorState.Ready);
        }

        private void OnDestroy()
        {
            toggle.onClick.RemoveListener(Toggle);
            microphone.AppearanceChanged -= RefreshMicrophone;
        }

        public void SetContext(string context) => contextLabel.text = context;
        public void SetModeLabel(string label)
        {
            modeLabel.text = label;
            modeLabel.gameObject.SetActive(!string.IsNullOrWhiteSpace(label));
        }

        public void SetInteractionMode(AITutorInteractionMode mode)
        {
            interactionMode = mode;
            controlHint.text = mode == AITutorInteractionMode.VR
                ? "Hướng tia laser vào nút microphone."
                : "Giữ nút microphone bằng chuột để thử.";
            RefreshMicrophone();
        }

        public void AddUserMessage(string message) => AddMessage(userMessage, message, "");
        public void AddAssistantMessage(string answer, string source) => AddMessage(assistantMessage, answer, source);

        public void SetState(AITutorState value)
        {
            state = value;
            statusLabel.text = value switch
            {
                AITutorState.Recording => "Đang nghe…",
                AITutorState.Transcribing => "Đang nhận diện giọng nói…",
                AITutorState.Searching => "Đang tìm kiếm kiến thức…",
                AITutorState.Error => "Có lỗi, vui lòng thử lại.",
                _ => "Sẵn sàng nhận câu hỏi tiếp theo"
            };
            statusLabel.color = value == AITutorState.Error ? Red : new Color32(82, 99, 119, 255);
            microphone.SetInteractable(value != AITutorState.Transcribing && value != AITutorState.Searching);
        }

        public void ShowError(string message)
        {
            SetState(AITutorState.Error);
            if (!string.IsNullOrWhiteSpace(message)) statusLabel.text = message;
        }

        public void ClearConversation()
        {
            foreach (Transform child in scroll.content)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        public void Collapse()
        {
            microphone.CancelPress();
            body.SetActive(false);
            toggleLabel.text = "+";
        }

        public void Expand()
        {
            if (!canExpand) return;
            body.SetActive(true);
            toggleLabel.text = "−";
            ScheduleScroll();
        }

        public void SetExpansionAvailable(bool available)
        {
            canExpand = available;
            toggle.interactable = available;
            if (!available) Collapse();
        }

        private void Toggle()
        {
            if (IsExpanded) Collapse();
            else Expand();
        }

        private void AddMessage(AITutorMessage prefab, string message, string source)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            Instantiate(prefab, scroll.content).Display(message, source);
            ScheduleScroll();
        }

        private void ScheduleScroll()
        {
            if (!isActiveAndEnabled || !IsExpanded) return;
            if (scrollRoutine != null) StopCoroutine(scrollRoutine);
            scrollRoutine = StartCoroutine(ScrollToLatest());
        }

        private IEnumerator ScrollToLatest()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 0f;
            RectTransform content = scroll.content;
            float visibleHeight = scroll.viewport.rect.height;
            if (content.childCount > 0 && content.rect.height > visibleHeight)
            {
                var newest = (RectTransform)content.GetChild(content.childCount - 1);
                if (newest.rect.height > visibleHeight)
                {
                    Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(content, newest);
                    float offset = content.rect.yMax - bounds.max.y - 4f;
                    scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(offset / (content.rect.height - visibleHeight));
                }
            }
            scrollRoutine = null;
        }

        private void RefreshMicrophone()
        {
            bool processing = state == AITutorState.Transcribing || state == AITutorState.Searching;
            bool recording = microphone.IsRecording || state == AITutorState.Recording;
            bool vr = interactionMode == AITutorInteractionMode.VR;
            microphoneFill.color = recording ? Red : processing ? Busy : Blue;
            microphoneBorder.color = !recording && !processing && microphone.IsHovered ? LightBlue : microphoneFill.color;
            micTitle.text = recording ? "ĐANG NGHE" : processing ? "ĐANG XỬ LÝ"
                : vr ? "GIỮ TRIGGER ĐỂ NÓI" : "GIỮ CHUỘT ĐỂ NÓI";
            micHint.text = processing ? "Vui lòng đợi trong giây lát"
                : vr ? "Thả Trigger để gửi câu hỏi" : "Thả chuột để gửi câu hỏi";
        }
    }
}
