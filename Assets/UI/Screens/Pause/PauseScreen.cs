using System;
using UnityEngine.UIElements;

namespace Shrodinger
{
    public sealed class PauseScreen : ScreenBase
    {
        public PauseScreen(VisualTreeAsset asset, Action onResume, Action onRestart, Action onSettings, Action onMenu) : base(asset)
        {
            Bind("pause-resume-button", onResume);
            Bind("pause-restart-button", onRestart);
            Bind("pause-settings-button", onSettings);
            Bind("pause-menu-button", onMenu);
        }

        public override void Show()
        {
            base.Show();
            Focus("pause-resume-button");
        }
    }
}
