using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shrodinger
{
    public sealed class DialogScreen : ScreenBase
    {
        private readonly Label speaker;
        private readonly Label text;
        private readonly Image portrait;

        public DialogScreen(VisualTreeAsset asset, Action onNext) : base(asset)
        {
            Bind("dialog-next-button", onNext);
            speaker = Root.Q<Label>("dialog-speaker");
            text = Root.Q<Label>("dialog-text");
            portrait = Root.Q<Image>("dialog-portrait");
        }

        public void SetContent(DialogDefinition definition)
        {
            if (portrait != null)
            {
                var character = definition.Portrait;
                if (string.IsNullOrEmpty(character))
                {
                    character = definition.Speaker == "НАБЛЮДАТЕЛЬ" || definition.Speaker == "ШЛЮЗ"
                        ? "VirtualIdol" : "BioAndroid";
                }
                var image = Resources.Load<Texture2D>($"Portraits/{character}Face");
                portrait.image = image;
                portrait.scaleMode = ScaleMode.ScaleToFit;
                portrait.style.display = image != null ? DisplayStyle.Flex : DisplayStyle.None;
            }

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
