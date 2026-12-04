using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using PDTwin.Point;
using PDTwin.RuntimeUI;
using UnityEngine;

namespace PDTwin.AITutor
{
    public sealed class AITutorMockController : MonoBehaviour
    {
        private static readonly string[] Contexts =
        {
            "Bước 1 — Đấu nối mạch điều khiển",
            "Bước 2 — Đấu nối Encoder",
            "Bước 3 — Đấu nối mạch lực",
            "Bước 4 — Vận hành"
        };

        [SerializeField] private AITutorPanelView panel;
        [SerializeField] private CircuitManager circuit;
        [SerializeField] private AITutorVoiceClient liveVoice;
        private RectTransform panelRect;
        private int step = -1;
        private int turn;
        private Coroutine pending;

        private void OnEnable()
        {
            panelRect = (RectTransform)panel.transform;
            if (liveVoice != null)
            {
                liveVoice.ReadPracticeState = CapturePracticeState;
                return;
            }
            panel.Microphone.RecordingStarted += Begin;
            panel.Microphone.RecordingStopped += End;
            panel.Microphone.RecordingCanceled += Cancel;
        }

        private void OnDisable()
        {
            panel.Microphone.RecordingStarted -= Begin;
            panel.Microphone.RecordingStopped -= End;
            panel.Microphone.RecordingCanceled -= Cancel;
            if (pending != null) StopCoroutine(pending);
            pending = null;
            if (liveVoice == null) panel.Microphone.CancelPress();
            else liveVoice.ReadPracticeState = null;
            step = -1;
        }

        private void LateUpdate()
        {
            if (step < 0)
            {
                var canvas = GameObject.Find("StepNavigation_Canvas");
                if (canvas == null) return;
                panelRect.SetParent(canvas.transform, false);
                panelRect.SetAsLastSibling();
                panel.SetModeLabel(liveVoice != null ? "GEMINI" : "MÔ PHỎNG");
                panel.SetInteractionMode(AITutorInteractionMode.Desktop);
            }
            int visible = Mathf.Clamp(circuit.VisibleStepNumber - 1, 0, 3);
            if (visible == step) return;
            if (liveVoice != null) liveVoice.CancelCurrentTurn();
            else Cancel();
            step = visible;
            panel.SetContext(Contexts[step]);
            if (liveVoice != null) liveVoice.SetContext("step_" + (step + 1));
            bool operation = step == 3;
            panelRect.anchorMin = operation ? new Vector2(.671f, .062f) : new Vector2(.846f, .857f);
            panelRect.anchorMax = operation ? new Vector2(.975f, .779f) : new Vector2(.975f, .914f);
            panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;
            panel.SetExpansionAvailable(operation);
            if (operation) panel.Expand();
        }

        private AITutorPracticeState CapturePracticeState()
        {
            var now = DateTimeOffset.UtcNow;
            var state = new AITutorPracticeState
            {
                sampled_at = now.ToString("o"),
                visible_step = circuit.VisibleStepNumber,
                practice_step = circuit.PracticeStepNumber,
                correct_wires = circuit.completedWires,
                total_wires = circuit.totalWires,
                selected_socket = circuit.SelectedSocketId,
                wiring_popup = circuit.IsPopupVisible,
                wires = circuit.ReadConnectedWires().Select(wire => new AITutorPracticeState.WireState
                {
                    step = wire.Step, first = wire.First, second = wire.Second, correct = wire.Correct
                }).ToArray(),
                gateway_mode = FindFirstObjectByType<GatewayModeStatusClient>()?.Mode
            };
            var scorer = FindFirstObjectByType<Bai1PointController>();
            if (scorer != null && scorer.CanReadScore)
            {
                var score = scorer.ReadScore();
                var tests = new AITutorPracticeState.TestState[2];
                for (int index = 0; index < tests.Length; index++)
                {
                    var test = scorer.ReadTest(index);
                    tests[index] = new AITutorPracticeState.TestState
                    {
                        state = test.State, attempts_remaining = test.Attempts, score = test.Score, result = test.Result
                    };
                }
                state.score = new AITutorPracticeState.ScoreState
                {
                    available = true, total = score.Total, wiring = score.Wiring, submitted = score.Submitted,
                    current_test = score.CurrentTest, notice = score.Notice, tests = tests
                };
            }
            var plc = PLCController_v2.Instance;
            if (plc != null)
            {
                var hmi = plc.ReadHmiSettings();
                state.plc = new AITutorPracticeState.PlcState
                {
                    available = true, gateway_online = plc.IsPiOnline, set_rpm = hmi.Speed, target_rotations = hmi.Rotations,
                    target_angle = hmi.Angle, mode = hmi.Mode, set_direction = hmi.Direction
                };
                var telemetry = plc.LatestTelemetry;
                if (plc.IsPiOnline && telemetry != null && telemetry.backendSynced
                    && DateTimeOffset.TryParse(telemetry.timestamp, CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeLocal, out var timestamp)
                    && (now - timestamp).TotalSeconds is >= -1 and <= 3)
                {
                    state.plc.motor = new AITutorPracticeState.MotorState
                    {
                        available = true, running = telemetry.running, rpm = telemetry.speedRpm, encoder_count = telemetry.encoderCount,
                        angle = telemetry.angle, rotations = telemetry.rotations, pulse_frequency = telemetry.pulseFrequency,
                        direction = telemetry.direction
                    };
                }
            }
            return state;
        }

        private void Begin() => panel.SetState(AITutorState.Recording);
        private void End() => pending = StartCoroutine(Simulate());
        private void Cancel()
        {
            if (pending != null) StopCoroutine(pending);
            pending = null;
            panel.SetState(AITutorState.Ready);
        }

        private IEnumerator Simulate()
        {
            panel.SetState(AITutorState.Transcribing);
            yield return new WaitForSecondsRealtime(.65f);
            int current = turn++ % 3;
            if (current == 2)
            {
                panel.ShowError("Mô phỏng lỗi nhận diện. Giữ chuột để thử lại.");
                pending = null;
                yield break;
            }
            bool encoder = current == 0;
            panel.AddUserMessage(encoder ? "Encoder có chức năng gì?" : "RST và RESET DỮ LIỆU khác nhau thế nào?");
            panel.SetState(AITutorState.Searching);
            yield return new WaitForSecondsRealtime(.75f);
            panel.AddAssistantMessage(encoder
                ? "Encoder phản hồi vị trí của trục. Thứ tự tín hiệu hai kênh A và B giúp xác định chiều quay."
                : "RST dùng để reset lỗi. RESET DỮ LIỆU đặt lại bộ đếm. Hãy xem đúng nhãn và vị trí của nút trên HMI.",
                encoder ? "Mô phỏng · KB Bài 1 — Encoder" : "Mô phỏng · KB Bài 1 — HMI");
            panel.SetState(AITutorState.Answered);
            pending = null;
        }
    }
}
