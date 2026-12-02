using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace PDTwin.Guidance
{
    public sealed class HmiHoverBindings : MonoBehaviour
    {
        public TutorialManager manager;
        float nextScan;
        static readonly Dictionary<string, string> hmi = new()
        {
            { "HMI_Screen", "UI_HMI_PANEL" }, { "SetupCard", "UI_HMI_PARAMETERS" },
            { "ControlCard", "UI_HMI_CONTROLS" }, { "StatusCard", "UI_HMI_FEEDBACK" },
            { "RotInput", "UI_HMI_ROTATIONS" }, { "AngleInput", "UI_HMI_ANGLE" },
            { "SpeedInput", "UI_HMI_RPM" }, { "SpeedSet", "UI_HMI_RPM" },
            { "SetRot", "UI_HMI_SET" }, { "SetAngle", "UI_HMI_SET" }, { "SetSpeed", "UI_HMI_SET" },
            { "Fwd", "UI_HMI_FORWARD" }, { "Rev", "UI_HMI_REVERSE" },
            { "Start", "UI_HMI_START" }, { "Stop", "UI_HMI_STOP" },
            { "RstRight", "UI_HMI_RST" }, { "ResetData", "UI_ENCODER_RESET" },
            { "St1", "UI_HMI_POSITION" }, { "St2", "UI_HMI_TURNS" }, { "St3", "UI_HMI_ACTUAL_RPM" },
            { "PiStatus", "UI_HMI_PLC" }, { "RunStatus", "UI_HMI_PLC" },
            { "StatusPill", "UI_HMI_PLC" }, { "RunStatusValue", "UI_HMI_PLC" },
            { "Plus", "UI_HMI_PLUS" }, { "Minus", "UI_HMI_MINUS" }
        };
        static readonly Dictionary<string, string> tests = new()
        {
            { "ScoreDrawer", "UI_TEST_PANEL" }, { "Overview_1", "UI_TEST_ONE" }, { "Overview_2", "UI_TEST_TWO" },
            { "TestCard", "UI_TEST_STEPS" }, { "Badge", "UI_TEST_STATE" },
            { "AttemptSummary", "UI_TEST_ATTEMPTS" }, { "SubmitAction", "UI_TEST_SUBMIT" }, { "Score", "UI_TEST_SCORE" }
        };
        public static string PrimaryContent(string label)
        {
            if (label.Contains("CHẤM LẠI")) return "UI_TEST_RETRY";
            if (label.Contains("BẮT ĐẦU CHẤM")) return "UI_TEST_START";
            if (label.Contains("SANG TEST") || label.Contains("QUAY LẠI TEST")) return "UI_TEST_NEXT";
            return "UI_TEST_ACTION_STATE";
        }
        void LateUpdate()
        {
            if (manager == null) return;
            manager.RefreshWiringInputLock();
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 0.25f;
            Bind();
            manager.TryBeginHmiIntroduction(GetComponent<CircuitManager>());
        }
        public void Bind()
        {
            var binding = GetComponent<WiringHoverBindings>();
            if (binding == null) return;
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                {
                    bool isHmi = canvas.name.Contains("HMI");
                    bool isTest = canvas.name == "PDTwinPointRuntime_Canvas";
                    if (!isHmi && !isTest) continue;
                    foreach (var item in canvas.GetComponentsInChildren<Transform>(true))
                    {
                        string id;
                        if ((isHmi ? hmi : tests).TryGetValue(item.name, out id)) binding.Attach(item.gameObject, id, "T4");
                        if (isTest && item.name == "PrimaryAction")
                        {
                            var text = item.GetComponentInChildren<TextMeshProUGUI>(true);
                            if (text != null) binding.Attach(item.gameObject, PrimaryContent(text.text), "T4");
                        }
                    }
                }
        }
    }
}
