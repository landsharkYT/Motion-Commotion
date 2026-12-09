using UnityEngine;
using UnityEngine.Serialization;

namespace MotionCommotion
{
    [DefaultExecutionOrder(-25)]
    public sealed class GameplayScene : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("Session")]
        private MotionCommotionSession session;
        public MotionCommotionSession Session => session;
        [SerializeField, FormerlySerializedAs("Simulation")]
        private SimulationController simulation;
        public SimulationController Simulation => simulation;
        [SerializeField, FormerlySerializedAs("Attempt")]
        private LevelAttempt attempt;
        public LevelAttempt Attempt => attempt;
        [SerializeField, FormerlySerializedAs("Navigation")]
        private SceneNavigator navigation;
        public SceneNavigator Navigation => navigation;
        [SerializeField, FormerlySerializedAs("Camera"), FormerlySerializedAs("camera")]
        private OrbCamera cameraFollow;
        public OrbCamera Camera => cameraFollow;
        [SerializeField, FormerlySerializedAs("Workspace")]
        private BlockWorkspace workspace;
        public BlockWorkspace Workspace => workspace;
        [SerializeField, FormerlySerializedAs("Toolbar")]
        private SimulationHUD toolbar;
        public SimulationHUD Toolbar => toolbar;
        [SerializeField, FormerlySerializedAs("UI"), FormerlySerializedAs("uI")]
        private UIManager ui;
        public UIManager UI => ui;
        [SerializeField, FormerlySerializedAs("Audio"), FormerlySerializedAs("audio")]
        private FeedbackAudio audioFeedback;
        public FeedbackAudio Audio => audioFeedback;

        private void Awake()
        {
            Session.BindEditCommit(CommitEdits);
            Session.ResetCompleted += Camera.Snap;
        }
        private bool CommitEdits() => Workspace.CommitEdits();
        private void OnDestroy()
        {
            Session.UnbindEditCommit(CommitEdits);
            Session.ResetCompleted -= Camera.Snap;
        }
    }
}
