using UnityEngine;

namespace MotionCommotion
{
    [DefaultExecutionOrder(-25)]
    public sealed class GameplayScene : MonoBehaviour
    {
        public MotionCommotionSession Session;
        public SimulationController Simulation;
        public LevelAttempt Attempt;
        public SceneNavigator Navigation;
        public OrbCamera Camera;
        public BlockWorkspace Workspace;
        public SimulationHUD Toolbar;
        public UIManager UI;
        public FeedbackAudio Audio;

        private void Awake()
        {
            Session.CommitPendingEdits=CommitEdits;
            Session.ResetCompleted+=Camera.Snap;
        }
        private bool CommitEdits()=>Workspace.CommitEdits();
        private void OnDestroy()
        {
            Session.CommitPendingEdits=null;
            Session.ResetCompleted-=Camera.Snap;
        }
    }
}
