using UnityEngine;
using UnityEngine.UI;

namespace MotionCommotion
{
    public sealed class OutcomePanel : MonoBehaviour
    {
        [SerializeField]
        private MotionCommotionSession session;
        [SerializeField]
        private BlockWorkspace workspace;
        [SerializeField]
        private OrbCamera cameraFollow;
        [SerializeField]
        private SceneNavigator navigation;
        [SerializeField]
        private UIManager ui;
        [SerializeField]
        private Text heading;
        [SerializeField]
        private Button retry, levelSelect;
        public Button Primary => session.Attempt.Outcome == AttemptOutcome.Won ? levelSelect : retry;
        private void Awake()
        {
            retry.onClick.AddListener(() =>
                                      {
                                          session.ResetExperiment();
                                          gameObject.SetActive(false);
                                          ui.ReleaseOutcome();
                                          workspace.Rebuild();
                                      });
            levelSelect.onClick.AddListener(navigation.BackToSelection);
        }
        public void ShowResult()
        {
            bool won = session.Attempt.Outcome == AttemptOutcome.Won;
            if (won)
                cameraFollow.FrameGoal();
            heading.text = won ? "Level complete" : "Try again";
            retry.GetComponentInChildren<Text>().text = won ? "Replay" : "Retry";
            var secondary = won ? retry : levelSelect;
            Primary.transform.SetAsFirstSibling();
            secondary.transform.SetAsLastSibling();
            Primary.GetComponent<Image>().color = new Color(.72f, .77f, .81f);
            secondary.GetComponent<Image>().color = new Color(.89f, .9f, .92f);
        }
    }
}
