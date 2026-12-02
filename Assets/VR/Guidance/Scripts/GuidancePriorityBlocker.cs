using UnityEngine;

namespace PDTwin.Guidance
{
    public sealed class GuidancePriorityBlocker : MonoBehaviour
    {
        public TutorialManager manager;
        void OnEnable() => manager?.SetBlocked(this, true);
        void OnDisable() => manager?.SetBlocked(this, false);
    }
}
