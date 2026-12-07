using UnityEngine;
using MotionCommotion.Core;
namespace MotionCommotion
{
    public sealed class LevelEnvironment : MonoBehaviour
    {
        public Collider2D LandingSurface;
        [Min(0)] public float GoalHorizontalPadding=.25f;
        [Min(.001f)] public float GoalHeight=1;
        public bool GoalValid=>LandingSurface && LandingSurface.enabled && LandingSurface.gameObject.activeInHierarchy
            && FormulaEvaluator.Finite(GoalHorizontalPadding) && GoalHorizontalPadding>=0
            && FormulaEvaluator.Finite(GoalHeight) && GoalHeight>0;
        public GoalArea Goal
        {
            get
            {
                var bounds=LandingSurface.bounds;
                return new GoalArea(bounds.min.x-GoalHorizontalPadding,bounds.max.y,bounds.max.x+GoalHorizontalPadding,bounds.max.y+GoalHeight);
            }
        }
        private void OnDrawGizmos()
        {
            if(!GoalValid) return;
            var area=Goal; Gizmos.color=new Color(.15f,.8f,.3f,.8f);
            Gizmos.DrawWireCube(new Vector3((float)((area.Left+area.Right)/2),(float)((area.Bottom+area.Top)/2),transform.position.z),new Vector3((float)(area.Right-area.Left),(float)(area.Top-area.Bottom),0));
        }
    }
}
