using UnityEngine;
using UnityEngine.Serialization;

namespace MotionCommotion
{
    [CreateAssetMenu(menuName = "Motion Commotion/Level definition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        [SerializeField, FormerlySerializedAs("Environment")]
        private GameObject environment;
        public GameObject Environment => environment;
        [SerializeField, FormerlySerializedAs("Spawn")]
        private Vector2 spawn;
        public Vector2 Spawn => spawn;
        [SerializeField, FormerlySerializedAs("FallY")]
        [Tooltip("World-space Y boundary below which an attempt fails.")]
        private float fallY = -6;
        public float FallY => fallY;
        [SerializeField, FormerlySerializedAs("OverrideSimulationBudget")]
        [Tooltip("Use this level's observation-time settings instead of the workspace settings.")]
        private bool overrideSimulationBudget;
        public bool OverrideSimulationBudget => overrideSimulationBudget;
        [SerializeField, FormerlySerializedAs("SimulationBudget")]
        private SimulationBudgetSettings simulationBudget = new SimulationBudgetSettings();
        public SimulationBudgetSettings SimulationBudget => simulationBudget;
        [SerializeField, FormerlySerializedAs("CameraBounds")]
        private Rect cameraBounds = new Rect(-12, -8, 36, 22);
        public Rect CameraBounds => cameraBounds;
        [SerializeField, FormerlySerializedAs("CameraSize")]
        [Tooltip("Default orthographic camera half-height in world units.")]
        private float cameraSize = 5;
        public float CameraSize => cameraSize;
        [SerializeField, FormerlySerializedAs("CameraOffset")]
        private Vector2 cameraOffset = new Vector2(0, 2.5f);
        public Vector2 CameraOffset => cameraOffset;
        [SerializeField, FormerlySerializedAs("CameraSmoothing")]
        private float cameraSmoothing = .15f;
        public float CameraSmoothing => cameraSmoothing;
        [TextArea]
        [SerializeField, FormerlySerializedAs("Hint")]
        private string hint = "Use an upward kick and allow time to land.";
        public string Hint => hint;
    }
}
