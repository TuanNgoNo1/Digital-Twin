using System;

namespace PDTwin.AITutor
{
    [Serializable]
    public sealed class AITutorPracticeState
    {
        public int schema_version = 1;
        public string sampled_at;
        public int visible_step;
        public int practice_step;
        public int correct_wires;
        public int total_wires;
        public string selected_socket;
        public bool wiring_popup;
        public WireState[] wires;
        public ScoreState score;
        public PlcState plc;
        public string gateway_mode;

        [Serializable]
        public sealed class WireState
        {
            public int step;
            public string first;
            public string second;
            public bool correct;
        }

        [Serializable]
        public sealed class ScoreState
        {
            public bool available;
            public float total;
            public float wiring;
            public bool submitted;
            public int current_test;
            public string notice;
            public TestState[] tests;
        }

        [Serializable]
        public sealed class TestState
        {
            public string state;
            public int attempts_remaining;
            public float score;
            public string result;
        }

        [Serializable]
        public sealed class PlcState
        {
            public bool available;
            public bool gateway_online;
            public float set_rpm;
            public float target_rotations;
            public float target_angle;
            public string mode;
            public string set_direction;
            public MotorState motor;
        }

        [Serializable]
        public sealed class MotorState
        {
            public bool available;
            public bool running;
            public float rpm;
            public int encoder_count;
            public float angle;
            public float rotations;
            public float pulse_frequency;
            public string direction;
        }
    }
}
