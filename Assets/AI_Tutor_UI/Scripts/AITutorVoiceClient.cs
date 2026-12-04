using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace PDTwin.AITutor
{
    public sealed class AITutorVoiceClient : MonoBehaviour
    {
        [SerializeField] private AITutorPanelView panel;
        [SerializeField] private string baseUrl = "http://127.0.0.1:8000";
        [SerializeField] private int requestTimeoutSeconds = 45;

        private const int WavRate = 16000;
        private const int CaptureSeconds = 30;
        private const float MaxHoldSeconds = 28f;
        private AudioClip recording;
        private string device;
        private string sessionId;
        private float startedAt;
        private Coroutine operation;
        private UnityWebRequest activeRequest;
        private ChatContext context = new ChatContext();
        private ChatContext recordingContext;
        public Func<AITutorPracticeState> ReadPracticeState { get; set; }

        public event Action<string[]> HighlightRequested;

        [Serializable] private sealed class Transcript { public string text; }
        [Serializable] private sealed class BackendError { public string detail; }
        [Serializable] private sealed class ChatContext
        {
            public string step_id;
            public string object_id;
            public AITutorPracticeState practice_state;
        }
        [Serializable] private sealed class ChatBody
        {
            public string lesson_id = "bai1";
            public string session_id;
            public string question;
            public ChatContext context;
        }
        [Serializable] private sealed class Source { public string title; public string reference; }
        [Serializable] private sealed class SceneAction { public string type; public string[] target_ids; }
        [Serializable] private sealed class ChatReply
        {
            public string answer;
            public string mode;
            public Source[] sources;
            public SceneAction[] actions;
        }

        private void Awake()
        {
            if (panel == null) panel = GetComponentInChildren<AITutorPanelView>(true);
            sessionId = Guid.NewGuid().ToString("N");
        }

        private void OnEnable()
        {
            if (panel == null) return;
            panel.Microphone.RecordingStarted += StartRecording;
            panel.Microphone.RecordingStopped += CompleteRecording;
            panel.Microphone.RecordingCanceled += CancelRecording;
        }

        private void OnDisable()
        {
            if (panel == null) return;
            panel.Microphone.RecordingStarted -= StartRecording;
            panel.Microphone.RecordingStopped -= CompleteRecording;
            panel.Microphone.RecordingCanceled -= CancelRecording;
            CancelCurrentTurn();
        }

        public void SetContext(string stepId, string objectId = null)
        {
            context = new ChatContext { step_id = stepId, object_id = objectId };
        }

        public void CancelCurrentTurn()
        {
            panel.Microphone.CancelPress();
            CancelRecording();
            if (panel.isActiveAndEnabled) panel.SetState(AITutorState.Ready);
        }

        private void Update()
        {
            if (recording != null && Time.unscaledTime - startedAt >= MaxHoldSeconds)
                FailRecording("Đã tới giới hạn thu âm. Hãy giữ nút và hỏi ngắn hơn.");
        }

        private void StartRecording()
        {
            recordingContext = context;
            if (!Application.HasUserAuthorization(UserAuthorization.Microphone))
            {
                operation = StartCoroutine(RequestPermission());
                return;
            }
            OpenMicrophone();
        }

        private IEnumerator RequestPermission()
        {
            yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);
            operation = null;
            panel.Microphone.CancelPress();
            panel.ShowError(Application.HasUserAuthorization(UserAuthorization.Microphone)
                ? "Đã cấp quyền mic. Giữ nút để nói."
                : "Hãy cấp quyền microphone cho ứng dụng rồi thử lại.");
        }

        private void OpenMicrophone()
        {
            var devices = Microphone.devices;
            if (devices.Length == 0)
            {
                FailRecording("Không tìm thấy microphone. Kiểm tra thiết bị đầu vào.");
                return;
            }
            device = devices[0];
            Microphone.GetDeviceCaps(device, out int minimumRate, out int maximumRate);
            int rate = Mathf.Max(WavRate, minimumRate);
            if (maximumRate > 0) rate = Mathf.Min(rate, maximumRate);
            recording = Microphone.Start(device, false, CaptureSeconds, rate);
            if (recording == null)
            {
                FailRecording("Không mở được microphone. Kiểm tra quyền và thiết bị đầu vào.");
                return;
            }
            startedAt = Time.unscaledTime;
            panel.SetState(AITutorState.Recording);
        }

        private void CompleteRecording()
        {
            if (recording == null)
            {
                if (operation == null) panel.ShowError("Giữ nút khi bắt đầu nói rồi thử lại.");
                return;
            }
            int frames = Microphone.GetPosition(device);
            if (frames < recording.frequency / 4)
            {
                FailRecording("Đoạn thu quá ngắn. Giữ nút và nói hết câu trước khi thả.");
                return;
            }
            var pcm = new float[frames * recording.channels];
            bool read = recording.GetData(pcm, 0);
            int channels = recording.channels;
            int rate = recording.frequency;
            ReleaseMicrophone();
            if (!read)
            {
                panel.ShowError("Không đọc được đoạn thu âm. Hãy thử lại.");
                return;
            }
            panel.SetState(AITutorState.Transcribing);
            operation = StartCoroutine(Ask(EncodeWav(pcm, channels, rate), recordingContext));
        }

        private void FailRecording(string message)
        {
            panel.Microphone.CancelPress();
            CancelRecording();
            panel.ShowError(message);
        }

        private void CancelRecording()
        {
            ReleaseMicrophone();
            if (operation != null) StopCoroutine(operation);
            operation = null;
            if (activeRequest != null)
            {
                activeRequest.Abort();
                activeRequest.Dispose();
                activeRequest = null;
            }
            if (panel.State == AITutorState.Recording) panel.SetState(AITutorState.Ready);
        }

        private void ReleaseMicrophone()
        {
            if (!string.IsNullOrEmpty(device)) Microphone.End(device);
            device = null;
            if (recording != null) Destroy(recording);
            recording = null;
        }

        private IEnumerator Ask(byte[] wav, ChatContext capturedContext)
        {
            string url = baseUrl.TrimEnd('/');
            var form = new WWWForm();
            form.AddBinaryData("audio", wav, "question.wav", "audio/wav");
            string question;
            using (var request = UnityWebRequest.Post(url + "/api/v1/transcribe", form))
            {
                activeRequest = request;
                request.timeout = requestTimeoutSeconds;
                yield return request.SendWebRequest();
                activeRequest = null;
                if (!Accepted(request)) yield break;
                question = Parse<Transcript>(request.downloadHandler.text)?.text;
            }
            if (string.IsNullOrWhiteSpace(question))
            {
                Error("Không nhận diện được lời nói. Giữ nút và nói lại.");
                yield break;
            }
            panel.AddUserMessage(question.Trim());
            panel.SetState(AITutorState.Searching);
            var requestContext = new ChatContext
            {
                step_id = capturedContext.step_id,
                object_id = capturedContext.object_id,
                practice_state = ReadPracticeState?.Invoke()
            };
            var body = new ChatBody { session_id = sessionId, question = question.Trim(), context = requestContext };
            string payload = JsonUtility.ToJson(body);
            using (var request = new UnityWebRequest(url + "/api/v1/chat", UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = requestTimeoutSeconds;
                activeRequest = request;
                yield return request.SendWebRequest();
                activeRequest = null;
                if (!Accepted(request)) yield break;
                ChatReply reply = Parse<ChatReply>(request.downloadHandler.text);
                if (reply == null || string.IsNullOrWhiteSpace(reply.answer))
                {
                    Error("Backend không trả nội dung. Hãy thử lại.");
                    yield break;
                }
                if (reply.mode != "real")
                {
                    Error("Backend đang ở chế độ mô phỏng. Hãy bật chế độ Gemini.");
                    yield break;
                }
                var references = new StringBuilder();
                foreach (var source in reply.sources ?? Array.Empty<Source>())
                {
                    if (references.Length > 0) references.AppendLine();
                    references.Append(source.title);
                }
                panel.AddAssistantMessage(reply.answer, references.ToString());
                panel.SetState(AITutorState.Answered);
                foreach (var action in reply.actions ?? Array.Empty<SceneAction>())
                    if (action.type == "highlight" && action.target_ids != null) HighlightRequested?.Invoke(action.target_ids);
            }
            operation = null;
        }

        private bool Accepted(UnityWebRequest request)
        {
            if (request.result == UnityWebRequest.Result.Success) return true;
            string detail = Parse<BackendError>(request.downloadHandler?.text)?.detail;
            if (string.IsNullOrWhiteSpace(detail)) detail = "Không kết nối được backend. Hãy thử lại.";
            Error(detail);
            return false;
        }

        private void Error(string message)
        {
            operation = null;
            panel.ShowError(message);
        }

        private static T Parse<T>(string json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { return JsonUtility.FromJson<T>(json); }
            catch (ArgumentException) { return null; }
        }

        private static byte[] EncodeWav(float[] pcm, int channels, int sourceRate)
        {
            int sourceFrames = pcm.Length / channels;
            int frames = Mathf.FloorToInt((float)sourceFrames * WavRate / sourceRate);
            using var stream = new MemoryStream(44 + frames * 2);
            using var writer = new BinaryWriter(stream, Encoding.ASCII);
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + frames * 2);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(WavRate);
            writer.Write(WavRate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(frames * 2);
            for (int index = 0; index < frames; index++)
            {
                float position = (float)index * sourceRate / WavRate;
                int left = Mathf.FloorToInt(position);
                int right = Mathf.Min(left + 1, sourceFrames - 1);
                float sample = 0;
                for (int channel = 0; channel < channels; channel++)
                    sample += Mathf.Lerp(pcm[left * channels + channel], pcm[right * channels + channel], position - left);
                writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(sample / channels, -1, 1) * short.MaxValue));
            }
            return stream.ToArray();
        }
    }
}
