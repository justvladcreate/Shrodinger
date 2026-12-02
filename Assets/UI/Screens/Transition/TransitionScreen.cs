using System;
using UnityEngine.UIElements;

namespace Shrodinger
{
    public sealed class TransitionScreen : ScreenBase
    {
        private readonly Label title;
        private readonly Label subtitle;
        private readonly Button nextButton;
        private bool hasNext;

        public TransitionScreen(VisualTreeAsset asset, Action onNext, Action onMenu) : base(asset)
        {
            Bind("transition-next-button", onNext);
            Bind("transition-menu-button", onMenu);
            title = Root.Q<Label>("transition-title");
            subtitle = Root.Q<Label>("transition-subtitle");
            nextButton = Root.Q<Button>("transition-next-button");
        }

        public void SetContent(bool hasNextLevel, LevelDefinition next)
        {
            hasNext = hasNextLevel;

            if (title != null)
            {
                title.text = hasNext ? "УРОВЕНЬ ПРОЙДЕН" : "ЛАБОРАТОРИЯ ПРОЙДЕНА";
            }

            if (subtitle != null)
            {
                var number = LevelCatalog.IndexOf(next) + 1;
                subtitle.text = hasNext
                    ? $"Следующий: {number:00} • {next.Name}"
                    : "Все уровни пройдены.";
            }

            if (nextButton != null)
            {
                nextButton.style.display = hasNext ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        public override void Show()
        {
            base.Show();
            if (hasNext)
            {
                nextButton?.Focus();
            }
            else
            {
                Focus("transition-menu-button");
            }
        }
    }
}
