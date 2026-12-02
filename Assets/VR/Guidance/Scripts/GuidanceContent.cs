using UnityEngine;

namespace PDTwin.Guidance
{
    public enum GuidanceMode { Introduction, Hover }

    [CreateAssetMenu(menuName = "Digital Twin/Guidance Content")]
    public sealed class GuidanceContent : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea(3, 12)] public string body;
        public GuidanceMode mode;
        public AudioClip voice;
    }
}
