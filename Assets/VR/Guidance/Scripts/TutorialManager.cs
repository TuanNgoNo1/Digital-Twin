using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PDTwin.Guidance
{
    public sealed partial class TutorialManager : MonoBehaviour
    {
        sealed class Hover
        {
            public GuidanceHoverTarget target;
            public readonly HashSet<object> sources = new();
        }
        readonly List<Hover> hovers = new();
        readonly HashSet<string> completed = new();
        readonly HashSet<UnityEngine.Object> blockers = new();
        GuidanceHoverTarget candidate;
        float enteredAt;
        GuidanceContent introduction;
        GuidanceContent displayed;
        GuidanceHoverTarget displayedTarget;
        bool displayedHover;
        bool allowHover;
        string actionLabel;
        Action next;
        public GuidancePopup popup;
        public bool Skipped { get; private set; }
        public bool IsCompleted(string id) => completed.Contains(id);

        public void Introduce(GuidanceContent content, Action onNext = null, string action = "Tiếp tục", bool demonstrateHover = false)
        {
            if (Skipped || content == null || IsCompleted(content.id)) return;
            introduction = content;
            next = onNext;
            actionLabel = action;
            allowHover = demonstrateHover;
            Refresh();
        }
        public void Complete()
        {
            if (introduction != null) completed.Add(introduction.id);
            var callback = next;
            Close();
            callback?.Invoke();
        }
        public void Close() { introduction = null; next = null; allowHover = false; Refresh(); }
        public event Action GuidanceSkipped;
        public void Skip() { EndWiringIntroduction(); Skipped = true; sessionSkipped = true; sessionOnboardingFinished = true; EndControllerTutorial(false); Close(); GuidanceSkipped?.Invoke(); }
        public void SetBlocked(UnityEngine.Object owner, bool value)
        {
            if (value) blockers.Add(owner); else blockers.Remove(owner);
            Refresh();
        }
        public void Enter(GuidanceHoverTarget target, object source)
        {
            if (target == null || target.content == null || source == null) return;
            var hover = hovers.Find(h => h.target == target);
            if (hover == null) { hover = new Hover { target = target }; hovers.Add(hover); }
            if (!hover.sources.Add(source)) return;
            hovers.Remove(hover);
            hovers.Add(hover);
            Choose();
        }
        public void Exit(GuidanceHoverTarget target, object source)
        {
            var hover = hovers.Find(h => h.target == target);
            if (hover == null) return;
            hover.sources.Remove(source);
            if (hover.sources.Count == 0) hovers.Remove(hover);
            Choose();
        }
        public void Remove(GuidanceHoverTarget target) { hovers.RemoveAll(h => h.target == target); Choose(); }
        void Choose()
        {
            var chosen = hovers.LastOrDefault()?.target;
            if (chosen != null)
                foreach (var hover in hovers)
                    if (hover.target != null && hover.target.transform.IsChildOf(chosen.transform)) chosen = hover.target;
            if (candidate != chosen) { candidate = chosen; enteredAt = Time.unscaledTime; }
            Refresh();
        }
        void Update()
        {
            hovers.RemoveAll(h => h.target == null || !h.target.isActiveAndEnabled);
            blockers.RemoveWhere(b => b == null);
            Choose();
        }
        void Refresh()
        {
            if (popup == null) return;
            bool hover = candidate != null && Time.unscaledTime - enteredAt >= 1f && (introduction == null || allowHover);
            var content = hover ? candidate.content : introduction;
            if (blockers.Count > 0 || content == null)
            {
                popup.PlaceTooltip(null);
                popup.gameObject.SetActive(false);
                displayed = null;
                displayedTarget = null;
                return;
            }
            if (displayed == content && displayedHover == hover && displayedTarget == (hover ? candidate : null) && popup.gameObject.activeSelf) return;
            displayed = content;
            displayedHover = hover;
            displayedTarget = hover ? candidate : null;
            popup.Show(content, hover, actionLabel, Complete, Skip);
            popup.skip.gameObject.SetActive(content.id != "GUIDANCE_RETURN");
            popup.PlaceTooltip(hover ? candidate : null);
            if (hover) RecordWiringHover(candidate);
        }
        void OnDisable()
        {
            EndControllerTutorial(false);
            EndWiringIntroduction();
            hovers.Clear(); candidate = null; blockers.Clear(); introduction = null; next = null; displayed = null;
            if (popup != null) popup.gameObject.SetActive(false);
        }
    }
}
