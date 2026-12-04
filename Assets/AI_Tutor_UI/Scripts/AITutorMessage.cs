using UnityEngine;
using UnityEngine.UI;

namespace PDTwin.AITutor
{
    public sealed class AITutorMessage : MonoBehaviour
    {
        [SerializeField] private Text message;
        [SerializeField] private GameObject sourceRow;
        [SerializeField] private Text sourceText;

        public void Display(string body, string source)
        {
            message.text = body;
            if (sourceRow == null) return;
            AITutorAnswerFormatter.Render(message, body);
            sourceRow.SetActive(!string.IsNullOrWhiteSpace(source));
            sourceText.text = "NGUỒN\n" + source;
        }
    }
}
