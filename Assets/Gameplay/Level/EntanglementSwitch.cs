using System;
using UnityEngine;

namespace Shrodinger
{
    public sealed class EntanglementSwitch : MonoBehaviour
    {
        public event Action Activated;

        private bool used;
        private SpriteRenderer art;

        public void Initialize(SpriteRenderer renderer)
        {
            art = renderer;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (used)
            {
                return;
            }

            var player = other.GetComponent<PlayerController>();
            if (player == null || !player.IsControlled)
            {
                return;
            }

            used = true;
            if (art != null)
            {
                art.color = new Color(0.35f, 0.55f, 0.68f, 1f);
            }

            AudioManager.Instance?.PlayClick();
            Activated?.Invoke();
        }
    }
}
