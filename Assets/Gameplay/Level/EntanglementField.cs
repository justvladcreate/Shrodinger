using System;
using UnityEngine;

namespace Shrodinger
{
    public sealed class EntanglementField : MonoBehaviour
    {
        public event Action<PlayerController> Entered;

        public bool IsActive { get; private set; } = true;

        private BoxCollider2D fieldCollider;
        private SpriteRenderer art;

        public void Initialize(BoxCollider2D collider, SpriteRenderer renderer)
        {
            fieldCollider = collider;
            art = renderer;
        }

        public void Disable()
        {
            if (!IsActive)
            {
                return;
            }

            IsActive = false;
            if (fieldCollider != null)
            {
                fieldCollider.enabled = false;
            }

            if (art != null)
            {
                art.color = new Color(0.32f, 0.48f, 0.62f, 0.18f);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsActive)
            {
                return;
            }

            var player = other.GetComponent<PlayerController>();
            if (player != null && player.IsControlled && player.IsClone)
            {
                Entered?.Invoke(player);
            }
        }
    }
}
