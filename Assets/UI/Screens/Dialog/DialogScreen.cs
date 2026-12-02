using System;
using UnityEngine.UIElements;

namespace Shrodinger
{
    public sealed class DialogScreen : ScreenBase
    {
        private readonly Label speaker;
        private readonly Label text;

        public DialogScreen(VisualTreeAsset asset, Action onNext) : base(asset)
        {
            Bind("dialog-next-button", onNext);
            speaker = Root.Q<Label>("dialog-speaker");
            text = Root.Q<Label>("dialog-text");
        }

        public void SetContent(DialogDefinition definition)
        {
            if (speaker != null)
            {
                speaker.text = definition.Speaker;
            }

            if (text != null)
            {
                text.text = definition.Text;
            }
        }

        public override void Show()
        {
            base.Show();
            Focus("dialog-next-button");
        }
    }
}
