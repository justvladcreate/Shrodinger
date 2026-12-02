using UnityEngine;

namespace Shrodinger
{
    public sealed class Observer : MonoBehaviour
    {
        private ObserverDefinition definition;
        private Transform visionCone;
        private SpriteRenderer body;
        private Vector2 from;
        private Vector2 to;
        private Vector2 current;
        private Vector2 facing = Vector2.right;
        private bool movingToB = true;

        public bool Consumed { get; private set; }
        public bool SightLatched { get; private set; }

        public void LatchSight()
        {
            SightLatched = true;
        }

        public void ResetSight()
        {
            SightLatched = false;
        }

        public void Initialize(ObserverDefinition observerDefinition, Transform cone, SpriteRenderer observerBody)
        {
            definition = observerDefinition;
            visionCone = cone;
            body = observerBody;
            from = observerDefinition.A;
            to = observerDefinition.B;
            current = from;
            transform.position = new Vector3(current.x, current.y, 0f);
            UpdateFacing();
        }

        public bool CanSee(Vector2 target)
        {
            if (Consumed || definition == null)
            {
                return false;
            }

            var origin = (Vector2)transform.position;
            var delta = target - origin;
            var distance = delta.magnitude;
            if (distance <= 0.01f || distance > definition.VisionRange)
            {
                return false;
            }

            if (Vector2.Angle(facing, delta) > definition.VisionAngle * 0.5f)
            {
                return false;
            }

            var hits = Physics2D.RaycastAll(origin, delta.normalized, distance);
            foreach (var hit in hits)
            {
                if (hit.collider == null || hit.collider.GetComponent<PlayerController>() != null)
                {
                    continue;
                }

                if (hit.collider.GetComponent<Wall>() != null || hit.collider.GetComponent<Door>() != null)
                {
                    return false;
                }
            }

            return true;
        }

        public void Consume()
        {
            if (Consumed)
            {
                return;
            }

            Consumed = true;
            if (visionCone != null)
            {
                visionCone.gameObject.SetActive(false);
            }

            if (body != null)
            {
                body.color = new Color(0.35f, 0.38f, 0.45f, 1f);
            }
        }

        private void Update()
        {
            if (Consumed || definition == null)
            {
                return;
            }

            if (from == to)
            {
                return;
            }

            var target = movingToB ? to : from;
            current = Vector2.MoveTowards(current, target, definition.Speed * Time.deltaTime);
            transform.position = new Vector3(current.x, current.y, 0f);

            if (Vector2.Distance(current, target) < 0.03f)
            {
                movingToB = !movingToB;
            }

            UpdateFacing();
        }

        private void UpdateFacing()
        {
            var target = movingToB ? to : from;
            var direction = target - current;
            if (direction.sqrMagnitude < 0.001f)
            {
                direction = Vector2.right;
            }

            facing = direction.normalized;
            if (visionCone != null)
            {
                var angle = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;
                visionCone.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }
}
