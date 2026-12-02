using UnityEngine;
using UnityEngine.UI;

namespace PDTwin.Guidance
{
    public sealed partial class TutorialManager
    {
        static bool hmiIntroductionSeen;
        int hmiIntroductionStep;
        Outline testHighlight;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetHmiIntroduction() => hmiIntroductionSeen = false;
        public void TryBeginHmiIntroduction(CircuitManager circuit)
        {
            if (Skipped || hmiIntroductionSeen || circuit == null || circuit.VisiblePracticeStepIndex != 3 || circuit.currentStepIndex < 3) return;
            hmiIntroductionSeen = true;
            wiringIntroductionActive = true;
            wiringIntroductionStep = -1;
            tutorialEye = popup.GetComponent<Canvas>().worldCamera;
            CenterIntroduction();
            RefreshWiringInputLock();
            ShowHmiIntroduction(0);
        }
        void ShowHmiIntroduction(int step)
        {
            hmiIntroductionStep = step;
            string[] ids = { "HMI_INTRO", "HMI_PARAMETERS", "HMI_CONTROLS", "HMI_FEEDBACK", "TEST_PANEL_INTRO", "HMI_READY" };
            var content = Resources.Load<GuidanceContent>("Guidance/T4/" + ids[step]);
            if (content == null) { Debug.LogError("[Guidance] Missing " + ids[step]); Close(); EndWiringIntroduction(); return; }
            if (step == 4)
                foreach (var root in gameObject.scene.GetRootGameObjects())
                    foreach (var button in root.GetComponentsInChildren<Button>(true))
                        if (button.name == "ScoreSummaryButton")
                        {
                            testHighlight = button.gameObject.AddComponent<Outline>();
                            testHighlight.effectColor = new Color(1f, 0.72f, 0.15f);
                            testHighlight.effectDistance = new Vector2(3f, -3f);
                        }
            Introduce(content, AdvanceHmiIntroduction, step == 5 ? "Bắt đầu vận hành" : "Tiếp tục", true);
        }
        void AdvanceHmiIntroduction()
        {
            if (hmiIntroductionStep == 5) { EndWiringIntroduction(); return; }
            ShowHmiIntroduction(hmiIntroductionStep + 1);
        }
    }
}
