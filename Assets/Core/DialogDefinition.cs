using System;
using UnityEngine;

namespace Shrodinger
{
    [Serializable]
    public sealed class DialogDefinition
    {
        public string Speaker;
        [TextArea] public string Text;
        public Rect Trigger;
    }
}
