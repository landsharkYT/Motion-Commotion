using UnityEngine;

namespace MotionCommotion
{
    public enum BallExpression
    {
        Neutral,
        Happy,
        Hurt
    }

    public sealed class BallAppearance : MonoBehaviour
    {
        [SerializeField]
        private MotionCommotionSession session;
        [SerializeField]
        private BallBody ball;
        [SerializeField]
        private CircleCollider2D ballCollider;
        [SerializeField]
        private UIManager ui;
        [SerializeField]
        private GameplayLayout layout;
        [SerializeField]
        private SpriteRenderer face;
        [SerializeField]
        private Sprite neutral, happy, hurt;
        [SerializeField, Min(.1f), Tooltip("Artwork scale only. The circular hitbox is unchanged.")]
        private float visualScale = 1;
        [SerializeField, Tooltip("Visual offset in the ball's local X/Y units, relative to its centre.")]
        private Vector2 visualOffset;
        [SerializeField, Min(0),
         Tooltip("Real seconds of Hurt after a qualifying impact. Pausing freezes this timer.")]
        private float hurtSeconds = .2f;
        [SerializeField, Min(0),
         Tooltip("Minimum relative impact speed, in metres per second. Independent of sound cooldown.")]
        private float minimumImpactSpeed = 1;
        [SerializeField, Range(0, 1),
         Tooltip("Minimum upward support normal. 0.5 accepts slopes up to 60 degrees.")]
        private float minimumSupportNormal = .5f;

        public BallExpression Expression { get; private set; }
        public bool IsGrounded { get; private set; }
        private float hurtRemaining;
        private readonly ContactPoint2D[] contacts = new ContactPoint2D[16];
        private bool Frozen =>
            session.State == SessionState.Paused || (ui && ui.ModalOpen) || (layout && layout.MenuOpen);

        private void OnEnable()
        {
            ball.Impact += Impact;
            session.Started += Started;
            session.ResetCompleted += Reset;
            session.AttemptCompleted += Completed;
            Reset();
            Completed();
        }
        private void OnDisable()
        {
            ball.Impact -= Impact;
            session.Started -= Started;
            session.ResetCompleted -= Reset;
            session.AttemptCompleted -= Completed;
        }
        private void Reset()
        {
            hurtRemaining = 0;
            IsGrounded = false;
            Show(BallExpression.Neutral);
        }
        private void Started()
        {
            hurtRemaining = 0;
            RefreshRunningExpression();
        }
        private bool HasOutcome => session.Attempt && session.Attempt.Outcome != AttemptOutcome.None;
        private void Completed()
        {
            if (HasOutcome)
                Show(session.Attempt.Outcome == AttemptOutcome.Won ? BallExpression.Happy
                                                                   : BallExpression.Hurt);
        }
        private void Impact(float speed)
        {
            if (session.State != SessionState.Running || Frozen || HasOutcome || speed < minimumImpactSpeed)
                return;
            hurtRemaining = hurtSeconds;
            Show(BallExpression.Hurt);
        }
        private void LateUpdate()
        {
            transform.localPosition = visualOffset;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one * visualScale;
            if (HasOutcome)
            {
                Completed();
                return;
            }
            if (session.State == SessionState.Ready)
                Show(BallExpression.Neutral);
            else if (session.State == SessionState.Running && !Frozen)
            {
                RefreshRunningExpression();
                hurtRemaining = Mathf.Max(0, hurtRemaining - Time.unscaledDeltaTime);
            }
        }
        private void RefreshRunningExpression()
        {
            IsGrounded = Supported();
            Show(hurtRemaining > 0 ? BallExpression.Hurt
                     : IsGrounded  ? BallExpression.Neutral
                                   : BallExpression.Happy);
        }
        private bool Supported()
        {
            int count = ballCollider.GetContacts(contacts);
            Vector2 centre = ballCollider.bounds.center;
            float radius = Mathf.Max(ballCollider.bounds.extents.x, ballCollider.bounds.extents.y);
            for (int i = 0; i < count; i++)
            {
                var contact = contacts[i];
                if (contact.normal.y < minimumSupportNormal ||
                    Vector2.Distance(contact.point, centre) > radius + Physics2D.defaultContactOffset * 2)
                    continue;
                var other = contact.collider == ballCollider ? contact.otherCollider : contact.collider;
                Vector2 supportVelocity = other.attachedRigidbody
                    ? other.attachedRigidbody.GetPointVelocity(contact.point)
                    : Vector2.zero;
                if (Vector2.Dot(ball.Velocity - supportVelocity, contact.normal) <= .05f)
                    return true;
            }
            return false;
        }
        private void Show(BallExpression expression)
        {
            Expression = expression;
            face.sprite = expression == BallExpression.Neutral ? neutral
                : expression == BallExpression.Happy           ? happy
                                                               : hurt;
        }
        private void OnValidate()
        {
            visualScale = Mathf.Max(.1f, visualScale);
            hurtSeconds = Mathf.Max(0, hurtSeconds);
            minimumImpactSpeed = Mathf.Max(0, minimumImpactSpeed);
        }
    }
}
