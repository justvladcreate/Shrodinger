using UnityEngine;

namespace Shrodinger
{
    public sealed class Door : MonoBehaviour
    {
        public bool IsOpen { get; private set; }

        private BoxCollider2D doorCollider;
        private SpriteRenderer[] renderers;
        private Color[] originalColors;

        public void Initialize()
        {
            doorCollider = GetComponent<BoxCollider2D>();
            renderers = GetComponentsInChildren<SpriteRenderer>();
            originalColors = new Color[renderers.Length];
            for (var i = 0; i < renderers.Length; i++)
            {
                originalColors[i] = renderers[i].color;
            }
        }

        public void Open()
        {
            if (IsOpen)
            {
                return;
            }

            IsOpen = true;
            if (doorCollider != null)
            {
                doorCollider.enabled = false;
            }

            for (var i = 0; i < renderers.Length; i++)
            {
                var color = originalColors[i];
                color.a *= 0.22f;
                renderers[i].color = color;
            }
        }
    }
}
