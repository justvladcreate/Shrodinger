using System;
using UnityEngine.UIElements;

namespace Shrodinger
{
    public sealed class MenuScreen : ScreenBase
    {
        public MenuScreen(VisualTreeAsset asset, Action onPlay, Action onQuit) : base(asset)
        {
            Bind("play-button", onPlay);
            Bind("quit-button", onQuit);
        }

        public override void Show()
        {
            base.Show();
            Focus("play-button");
        }
    }
}
