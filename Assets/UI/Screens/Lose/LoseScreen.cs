using System;
using UnityEngine.UIElements;

namespace Shrodinger
{
    public sealed class LoseScreen : ScreenBase
    {
        public LoseScreen(VisualTreeAsset asset, Action onRetry, Action onMenu) : base(asset)
        {
            Bind("lose-retry-button", onRetry);
            Bind("lose-menu-button", onMenu);
        }

        public override void Show()
        {
            base.Show();
            Focus("lose-retry-button");
        }
    }
}
