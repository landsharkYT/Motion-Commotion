using UnityEngine;
using UnityEngine.UI;

namespace MotionCommotion
{
    public sealed class GameplayWarnings : MonoBehaviour
    {
        [SerializeField]
        private MotionCommotionSession session;
        [SerializeField]
        private Text runtimeError, speedWarning;
        private Color speedWarningColor;
        private void Awake() => speedWarningColor = speedWarning.color;
        public string SpeedWarningText => speedWarning.text;
        private void Update()
        {
            runtimeError.text = session.RuntimeError == null ? "" : "Simulation stopped";
            var ball = session.Simulation.Ball;
            float elapsed = Time.unscaledTime - ball.LastSpeedCapTime;
            float alpha = elapsed < 1 ? 1 : Mathf.Clamp01(2 - elapsed);
            speedWarning.text =
                alpha > 0 ? $"Speed limit reached. Movement capped at {ball.MaximumSpeed:0.###} m/s." : "";
            var color = speedWarningColor;
            color.a *= alpha;
            speedWarning.color = color;
        }
    }
}
