using System;
using UnityEngine;

namespace Shrodinger
{
    public sealed class DialogTrigger : MonoBehaviour
    {
        public event Action<DialogDefinition> Triggered;

        public DialogDefinition Definition { get; private set; }
        public bool Consumed { get; private set; }

        public void Initialize(DialogDefinition definition)
        {
            Definition = definition;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Consumed || Definition == null)
            {
                return;
            }

            var player = other.GetComponent<PlayerController>();
            if (player == null || !player.IsControlled)
            {
                return;
            }

            Consumed = true;
            Triggered?.Invoke(Definition);
        }
    }
}
