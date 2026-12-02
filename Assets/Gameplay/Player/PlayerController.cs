using System;
using UnityEngine;

namespace Shrodinger
{
    public sealed class PlayerController : MonoBehaviour
    {
        public event Action<PlayerController, Collider2D> WallTouched;
        public event Action<PlayerController> GoalReached;
        public event Action<PlayerController> HazardTouched;
        public event Action<PlayerController> BoundaryTouched;
        public event Action<PlayerController> DoorTouched;

        public bool IsClone { get; private set; }
        public bool IsControlled { get; private set; }
        public bool IsFrozen { get; private set; }
        public Vector2 MoveInput { get; set; }
        public Rigidbody2D Body { get; private set; }
        public CircleCollider2D Collider { get; private set; }
        public SpriteRenderer Renderer { get; private set; }

        [SerializeField] private float speed = 6f;

        private Collider2D phaseWall;

        public void PhaseThrough(Collider2D wall)
        {
            phaseWall = wall;
            Physics2D.IgnoreCollision(Collider, wall, true);
        }

        private Rect bounds;
        private Rect movementRoom;
        private float ignoreWallsUntil;
        private bool boundaryReported;

        public void Initialize(bool clone, Rect levelBounds, Rect walkableRoom)
        {
            IsClone = clone;
            bounds = levelBounds;
            movementRoom = walkableRoom;

            Body = GetComponent<Rigidbody2D>();
            Collider = GetComponent<CircleCollider2D>();
            Renderer = GetComponent<SpriteRenderer>();

            if (Body != null)
            {
                Body.gravityScale = 0f;
                Body.freezeRotation = true;
                Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                Body.interpolation = RigidbodyInterpolation2D.Interpolate;
            }

            ApplyActiveLook();
        }

        public void SetControlled(bool controlled)
        {
            IsControlled = controlled;
            if (!controlled && Body != null)
            {
                Body.linearVelocity = Vector2.zero;
            }
        }

        public void Freeze()
        {
            if (IsFrozen)
            {
                return;
            }

            IsFrozen = true;
            IsControlled = false;

            if (Body != null)
            {
                Body.linearVelocity = Vector2.zero;
                Body.simulated = false;
            }

            if (Collider != null)
            {
                Collider.enabled = false;
            }

            if (Renderer != null)
            {
                Renderer.color = new Color(0.42f, 0.53f, 0.68f, 0.55f);
                Renderer.sortingOrder = 8;
            }

            transform.localScale = Vector3.one * 0.78f;
        }

        public void ReviveAsActive()
        {
            if (phaseWall != null)
            {
                Physics2D.IgnoreCollision(Collider, phaseWall, false);
                phaseWall = null;
            }
            IsClone = false;
            IsFrozen = false;
            IsControlled = true;
            MoveInput = Vector2.zero;
            boundaryReported = false;

            if (Body != null)
            {
                Body.simulated = true;
                Body.linearVelocity = Vector2.zero;
            }

            if (Collider != null)
            {
                Collider.enabled = true;
                Collider.isTrigger = false;
            }

            ApplyActiveLook();
            transform.localScale = Vector3.one * 0.85f;
            ignoreWallsUntil = Time.time + 0.3f;
        }

        private void ApplyActiveLook()
        {
            if (Collider != null)
            {
                Collider.isTrigger = false;
            }

            if (Renderer == null)
            {
                return;
            }

            Renderer.color = IsClone
                ? new Color(0.35f, 0.95f, 0.83f, 1f)
                : new Color(0.55f, 0.76f, 1f, 1f);
            Renderer.sortingOrder = IsClone ? 12 : 10;
        }

        private void FixedUpdate()
        {
            if (!IsControlled || IsFrozen || Body == null)
            {
                return;
            }

            var position = Body.position;
            if (!bounds.Contains(position))
            {
                Body.linearVelocity = Vector2.zero;
                return;
            }

            // Keep the entire body on the room side of the perimeter, even while phasing.
            var radius = Collider.radius * Mathf.Abs(transform.lossyScale.x) + 0.02f;
            var insetX = Mathf.Min(radius, movementRoom.width * 0.5f);
            var insetY = Mathf.Min(radius, movementRoom.height * 0.5f);
            var next = position + Vector2.ClampMagnitude(MoveInput, 1f) * (speed * Time.fixedDeltaTime);
            next.x = Mathf.Clamp(next.x, movementRoom.xMin + insetX, movementRoom.xMax - insetX);
            next.y = Mathf.Clamp(next.y, movementRoom.yMin + insetY, movementRoom.yMax - insetY);
            Body.linearVelocity = (next - position) / Time.fixedDeltaTime;
        }

        private void Update()
        {
            if (!IsControlled || IsFrozen || boundaryReported)
            {
                return;
            }

            var position = Body != null ? Body.position : (Vector2)transform.position;
            if (!bounds.Contains(position))
            {
                boundaryReported = true;
                BoundaryTouched?.Invoke(this);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!IsControlled || IsFrozen)
            {
                return;
            }

            if (collision.collider.GetComponent<Door>() != null)
            {
                DoorTouched?.Invoke(this);
                return;
            }

            TrySplitAtWall(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            TrySplitAtWall(collision);
        }

        private void TrySplitAtWall(Collision2D collision)
        {
            if (!IsControlled || IsFrozen || IsClone || Time.time < ignoreWallsUntil ||
                collision.collider.GetComponent<Wall>() == null)
            {
                return;
            }

            const float edgeTolerance = 0.02f;
            for (var i = 0; i < collision.contactCount; i++)
            {
                var contact = collision.GetContact(i);
                var point = contact.point;
                if (point.x > movementRoom.xMin + edgeTolerance && point.x < movementRoom.xMax - edgeTolerance &&
                    point.y > movementRoom.yMin + edgeTolerance && point.y < movementRoom.yMax - edgeTolerance &&
                    Vector2.Dot(MoveInput, contact.normal) < -0.01f)
                {
                    WallTouched?.Invoke(this, collision.collider);
                    return;
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsControlled || IsFrozen || !bounds.Contains(Body.position))
            {
                return;
            }

            if (other.GetComponent<GoalZone>() != null)
            {
                GoalReached?.Invoke(this);
                return;
            }

            if (other.GetComponent<HazardZone>() != null)
            {
                HazardTouched?.Invoke(this);
            }
        }
    }
}
