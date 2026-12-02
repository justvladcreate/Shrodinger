using System;
using UnityEngine;

namespace Shrodinger
{
    public sealed class PlayerController : MonoBehaviour
    {
        public event Action<PlayerController> WallTouched;
        public event Action<PlayerController> GoalReached;
        public event Action<PlayerController> HazardTouched;

        public bool IsClone { get; private set; }
        public bool IsControlled { get; private set; }
        public bool IsFrozen { get; private set; }
        public Vector2 MoveInput { get; set; }
        public Rigidbody2D Body { get; private set; }
        public CircleCollider2D Collider { get; private set; }
        public SpriteRenderer Renderer { get; private set; }

        [SerializeField] private float speed = 6f;

        private Rect bounds;
        private float ignoreTriggersUntil;
        private bool hazardReported;

        public void Initialize(bool clone, Rect levelBounds)
        {
            IsClone = clone;
            bounds = levelBounds;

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

            if (Collider != null)
            {
                Collider.isTrigger = clone;
            }

            if (Renderer != null)
            {
                Renderer.color = clone
                    ? new Color(0.35f, 0.95f, 0.83f, 1f)
                    : new Color(0.55f, 0.76f, 1f, 1f);
                Renderer.sortingOrder = clone ? 12 : 10;
            }
        }

        public void SetControlled(bool controlled)
        {
            IsControlled = controlled;
            if (!controlled && Body != null)
            {
                Body.linearVelocity = Vector2.zero;
            }
        }

        public void SetSpawnGrace(float seconds)
        {
            ignoreTriggersUntil = Time.time + seconds;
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

        private void FixedUpdate()
        {
            if (!IsControlled || IsFrozen || Body == null)
            {
                return;
            }

            Body.linearVelocity = Vector2.ClampMagnitude(MoveInput, 1f) * speed;
        }

        private void Update()
        {
            if (!IsControlled || IsFrozen || hazardReported)
            {
                return;
            }

            if (!bounds.Contains((Vector2)transform.position))
            {
                hazardReported = true;
                HazardTouched?.Invoke(this);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!IsControlled || IsFrozen)
            {
                return;
            }

            if (collision.collider.GetComponent<Wall>() != null)
            {
                WallTouched?.Invoke(this);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsControlled || IsFrozen || Time.time < ignoreTriggersUntil)
            {
                return;
            }

            if (other.GetComponent<Wall>() != null)
            {
                WallTouched?.Invoke(this);
                return;
            }

            if (other.GetComponent<GoalZone>() != null)
            {
                GoalReached?.Invoke(this);
                return;
            }

            if (other.GetComponent<HazardZone>() != null)
            {
                hazardReported = true;
                HazardTouched?.Invoke(this);
            }
        }
    }
}
