using UnityEngine;

namespace MotionCommotion
{
    public enum AttemptOutcome
    {
        None,
        Won,
        Lost
    }
    [DefaultExecutionOrder(-75)]
    public sealed class LevelAttempt : MonoBehaviour
    {
        [SerializeField]
        private LevelDefinition definition;
        [SerializeField]
        private MotionCommotionSession session;
        [SerializeField]
        private bool useLevel = true;
        [SerializeField]
        private GameObject harness;
        [SerializeField]
        private Transform environmentRoot;
        private LevelEnvironment environment;
        private CircleCollider2D ballCollider;
        public LevelDefinition Definition => definition;
        public AttemptOutcome Outcome { get; private set; }
        public bool UsesLevel => useLevel;
        public bool GoalValid => !useLevel || environment && environment.GoalValid;
        public Vector2 BallCenter => ballCollider.bounds.center;
        public void ConfigureSandbox()
        {
            useLevel = false;
        }
        private void Awake()
        {
            if (!useLevel)
                return;
            if (harness)
                harness.SetActive(false);
            var world = Instantiate(definition.Environment, environmentRoot);
            world.name = "LevelEnvironment";
            environment = world.GetComponent<LevelEnvironment>();
            var ball = session.Simulation.Ball;
            ballCollider = ball.GetComponent<CircleCollider2D>();
            ball.Body.position = definition.Spawn;
            ball.transform.position = definition.Spawn;
        }
        public void ResetOutcome()
        {
            Outcome = AttemptOutcome.None;
        }
        private bool CanEvaluate =>
            useLevel && GoalValid && session.State == SessionState.Running && Outcome == AttemptOutcome.None;
        private float Radius => Mathf.Max(ballCollider.bounds.extents.x, ballCollider.bounds.extents.y);
        public void EvaluatePosition()
        {
            if (!CanEvaluate)
                return;
            var point = BallCenter;
            if (environment.Goal.Overlaps(point.x, point.y, Radius))
                Outcome = AttemptOutcome.Won;
        }
        public void EvaluateStep(Vector2 previous)
        {
            if (!CanEvaluate)
                return;
            var ball = session.Simulation.Ball;
            var point = BallCenter;
            if (environment.Goal.Crossed(previous.x, previous.y, point.x, point.y, Radius))
            {
                Outcome = AttemptOutcome.Won;
                return;
            }
            if (ball.Position.y < definition.FallY)
                Outcome = AttemptOutcome.Lost;
        }
        public void Exhausted()
        {
            if (useLevel && Outcome == AttemptOutcome.None)
                Outcome = AttemptOutcome.Lost;
        }
    }
}
