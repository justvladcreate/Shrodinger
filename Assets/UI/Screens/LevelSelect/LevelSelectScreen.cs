using System;
using UnityEngine.UIElements;

namespace Shrodinger
{
    public sealed class LevelSelectScreen : ScreenBase
    {
        public LevelSelectScreen(VisualTreeAsset asset, Action<int> onSelect, Action onBack) : base(asset)
        {
            for (var i = 0; i < LevelCatalog.Count && i < 2; i++)
            {
                var index = i;
                Bind($"level-{i}-button", () => onSelect(index));
            }

            Bind("level-back-button", onBack);
        }

        public override void Show()
        {
            base.Show();
            Focus("level-0-button");
        }
    }
}
