using System;
using UnityEngine.UIElements;

namespace Shrodinger
{
    public sealed class MenuScreen : ScreenBase
    {
        public MenuScreen(VisualTreeAsset asset, Action onPlay, Action onEditor, Action onSettings, Action onQuit) : base(asset)
        {
            Bind("play-button", onPlay);
            Bind("editor-button", onEditor);
            Bind("settings-button", onSettings);
            Bind("quit-button", onQuit);
        }

        public override void Show()
        {
            base.Show();
            Focus("play-button");
        }
    }
}
