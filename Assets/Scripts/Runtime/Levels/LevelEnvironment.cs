using UnityEngine;
using UnityEngine.Serialization;
using MotionCommotion.Core;
namespace MotionCommotion
{
    public sealed class LevelEnvironment : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("LandingSurface")]
        [Tooltip(
            "Collider whose bounds define the landing target. Goal padding does not resize this collider.")]
        private Collider2D landingSurface;
        public Collider2D LandingSurface => landingSurface;
        [Min(0)]
        [SerializeField, FormerlySerializedAs("GoalHorizontalPadding")]
        [Tooltip("Extra goal width in world meters on each side of the landing surface.")]
        private float goalHorizontalPadding = .02f;
        public float GoalHorizontalPadding => goalHorizontalPadding;
        [Min(.001f)]
        [SerializeField, FormerlySerializedAs("GoalHeight")]
        [Tooltip("Height above the landing surface, in meters. Match the visible goal strip; larger values " +
                 "allow early wins.")]
        private float goalHeight = .1f;
        public float GoalHeight => goalHeight;
        public bool GoalValid => LandingSurface && LandingSurface.enabled &&
            LandingSurface.gameObject.activeInHierarchy && FormulaEvaluator.Finite(GoalHorizontalPadding) &&
            GoalHorizontalPadding >= 0 && FormulaEvaluator.Finite(GoalHeight) && GoalHeight > 0;
        public GoalArea Goal
        {
            get {
                var bounds = LandingSurface.bounds;
                return new GoalArea(bounds.min.x - GoalHorizontalPadding, bounds.max.y,
                                    bounds.max.x + GoalHorizontalPadding, bounds.max.y + GoalHeight);
            }
        }
        private void OnDrawGizmos()
        {
            if (!GoalValid)
                return;
            var area = Goal;
            Gizmos.color = new Color(.15f, .8f, .3f, .8f);
            Gizmos.DrawWireCube(
                new Vector3((float)((area.Left + area.Right) / 2), (float)((area.Bottom + area.Top) / 2),
                            transform.position.z),
                new Vector3((float)(area.Right - area.Left), (float)(area.Top - area.Bottom), 0));
        }
    }
}
