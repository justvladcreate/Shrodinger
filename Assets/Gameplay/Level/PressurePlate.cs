using System;
using UnityEngine;

namespace Shrodinger
{
    public sealed class PressurePlate : MonoBehaviour
    {
        public event Action Pressed;

        private bool pressed;
        private SpriteRenderer art;

        public void Initialize(SpriteRenderer renderer)
        {
            art = renderer;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (pressed)
            {
                return;
            }

            var player = other.GetComponent<PlayerController>();
            if (player == null || !player.IsControlled)
            {
                return;
            }

            pressed = true;
            if (art != null)
            {
                art.color = new Color(0.45f, 1f, 0.82f, 1f);
            }

            AudioManager.Instance?.PlayClick();
            Pressed?.Invoke();
        }
    }
}
