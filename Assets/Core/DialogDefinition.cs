using System;
using UnityEngine;

namespace Shrodinger
{
    [Serializable]
    public sealed class DialogDefinition
    {
        public string HintId;
        public string SeenKey => "Shrodinger.Hint." + (string.IsNullOrEmpty(HintId)
            ? Hash128.Compute((Speaker ?? "") + "\n" + Text).ToString()
            : HintId);

        public string Speaker;
        public string Portrait;
        [TextArea] public string Text;
        public Rect Trigger;
    }
}
