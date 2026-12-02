using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PDTwin.Guidance
{
    public sealed class GuidancePopup : MonoBehaviour
    {
        public TextMeshProUGUI title;
        public TextMeshProUGUI body;
        public GameObject actions;
        public Button advance;
        public Button skip;
        public CanvasGroup group;
        bool tooltip;
        Vector3 introductionPosition;
        Quaternion introductionRotation;
        Vector3 introductionScale;

        public void PlaceTooltip(GuidanceHoverTarget target)
        {
            var rect = (RectTransform)transform;
            if (target == null)
            {
                if (tooltip)
                {
                    transform.SetPositionAndRotation(introductionPosition, introductionRotation);
                    transform.localScale = introductionScale;
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 560f);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
                }
                tooltip = false;
                return;
            }
            if (!tooltip)
            {
                introductionPosition = transform.position;
                introductionRotation = transform.rotation;
                introductionScale = transform.localScale;
            }
            tooltip = true;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 420f);
            transform.localScale = Vector3.one * 0.00085f;
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            var bounds = target.WorldBounds();
            var camera = GetComponent<Canvas>().worldCamera;
            Vector3 anchor = bounds.center + Vector3.up * (bounds.extents.y + 0.035f);
            if (camera != null)
            {
                transform.rotation = Quaternion.LookRotation(anchor - camera.transform.position, Vector3.up);
                anchor += (camera.transform.position - anchor).normalized * 0.03f;
            }
            transform.position = anchor + transform.up * rect.rect.height * transform.lossyScale.y * 0.5f;
        }

        public void Show(GuidanceContent content, bool hover, string action, Action next, Action skipAction)
        {
            title.text = content.title;
            body.text = content.body;
            actions.SetActive(!hover);
            group.blocksRaycasts = !hover;
            group.interactable = !hover;
            advance.onClick.RemoveAllListeners();
            skip.onClick.RemoveAllListeners();
            advance.GetComponentInChildren<TextMeshProUGUI>().text = action;
            advance.gameObject.SetActive(!string.IsNullOrEmpty(action));
            skip.GetComponentInChildren<TextMeshProUGUI>().text = "Bỏ qua hướng dẫn";
            advance.onClick.AddListener(() => next?.Invoke());
            skip.onClick.AddListener(() => skipAction?.Invoke());
            gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
        }
    }
}
