using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace PDTwin.Guidance
{
    public sealed partial class TutorialManager : IXRSelectFilter
    {
        static bool wiringIntroductionSeen;
        readonly HashSet<XRBaseInteractable> filtered = new();
        readonly Dictionary<Selectable, bool> lockedUi = new();
        bool wiringIntroductionActive;
        int wiringIntroductionStep;
        bool deviceHovered;
        public bool canProcess => wiringIntroductionActive && isActiveAndEnabled;
        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) => !wiringIntroductionActive;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetWiringIntroduction() => wiringIntroductionSeen = false;

        public void TryBeginWiringIntroduction(CircuitManager circuit)
        {
            if (Skipped || wiringIntroductionSeen || !sessionOnboardingFinished || circuit == null ||
                circuit.currentStepIndex != 0 || circuit.VisiblePracticeStepIndex != 0) return;
            wiringIntroductionSeen = true;
            wiringIntroductionActive = true;
            tutorialEye = popup.GetComponent<Canvas>().worldCamera;
            CenterIntroduction();
            RefreshWiringInputLock();
            ShowWiringIntroduction(0);
        }
        void ShowWiringIntroduction(int step)
        {
            wiringIntroductionStep = step;
            string[] ids = { "HOVER_INTRO", "HOVER_DEVICE_INTRO", "HOVER_HEADING_INTRO", "HOVER_GUIDE_INTRO", "WIRING_READY" };
            var content = Resources.Load<GuidanceContent>("Guidance/T3/" + ids[step]);
            if (content == null) { Debug.LogError("[Guidance] Missing " + ids[step]); EndWiringIntroduction(); Close(); return; }
            Introduce(content, AdvanceWiringIntroduction, step == 1 ? null : step == 4 ? "Bắt đầu nối dây" : "Tiếp tục", step >= 1 && step <= 3);
        }
        void AdvanceWiringIntroduction()
        {
            if (wiringIntroductionStep == 4) { EndWiringIntroduction(); return; }
            ShowWiringIntroduction(wiringIntroductionStep + 1);
        }
        void RecordWiringHover(GuidanceHoverTarget target)
        {
            if (!wiringIntroductionActive || wiringIntroductionStep != 1 || target.GetComponent<VRComponentAdapter>() == null) return;
            deviceHovered = true;
        }
        public void RefreshWiringInputLock()
        {
            if (!wiringIntroductionActive) return;
            if (deviceHovered && candidate == null && wiringIntroductionStep == 1)
            {
                deviceHovered = false;
                // Restore the current introduction first; the user then advances explicitly.
                next = AdvanceWiringIntroduction;
                actionLabel = "Tiếp tục";
                displayed = null;
                Refresh();
            }
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var item in root.GetComponentsInChildren<XRBaseInteractable>(true))
                    if (filtered.Add(item)) item.selectFilters.Add(this);
                foreach (var item in root.GetComponentsInChildren<Selectable>(true))
                {
                    if (item.transform.IsChildOf(popup.transform) || item.name == "Stop") continue;
                    // Business modals retain their own interaction priority.
                    if (item.GetComponentInParent<GuidancePriorityBlocker>() != null) continue;
                    if (!lockedUi.ContainsKey(item)) lockedUi[item] = item.enabled;
                    item.enabled = false;
                }
            }
        }
        void EndWiringIntroduction()
        {
            if (testHighlight != null) { testHighlight.enabled = false; ReleaseTutorialObject(testHighlight); testHighlight = null; }
            wiringIntroductionActive = false;
            foreach (var item in filtered) if (item != null) item.selectFilters.Remove(this);
            filtered.Clear();
            foreach (var item in lockedUi) if (item.Key != null) item.Key.enabled = item.Value;
            lockedUi.Clear();
        }
    }
}
