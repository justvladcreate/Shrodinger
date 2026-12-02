using UnityEngine;

namespace Shrodinger
{
    public sealed class CameraFollow : MonoBehaviour
    {
        public Transform Target { get; private set; }
        public Rect Bounds { get; private set; }
        public float Smoothing = 10f;

        private Camera cameraComponent;

        private void Awake()
        {
            cameraComponent = GetComponent<Camera>();
        }

        public void SetTarget(Transform target, bool snap = false)
        {
            Target = target;
            if (snap)
            {
                SnapToTarget();
            }
        }

        public void SnapToTarget()
        {
            if (Target == null)
            {
                return;
            }

            transform.position = new Vector3(Target.position.x, Target.position.y, -10f);
        }

        public void SetBounds(Rect bounds)
        {
            Bounds = bounds;
        }

        private void LateUpdate()
        {
            if (Target == null)
            {
                return;
            }

            var desired = new Vector3(Target.position.x, Target.position.y, -10f);

            if (cameraComponent != null && Bounds.width > 0f && Bounds.height > 0f)
            {
                var halfHeight = cameraComponent.orthographicSize;
                var halfWidth = halfHeight * cameraComponent.aspect;
                var minX = Bounds.xMin + halfWidth;
                var maxX = Bounds.xMax - halfWidth;
                var minY = Bounds.yMin + halfHeight;
                var maxY = Bounds.yMax - halfHeight;

                desired.x = minX <= maxX ? Mathf.Clamp(desired.x, minX, maxX) : Bounds.center.x;
                desired.y = minY <= maxY ? Mathf.Clamp(desired.y, minY, maxY) : Bounds.center.y;
            }

            var t = 1f - Mathf.Exp(-Smoothing * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, t);
        }
    }
}
