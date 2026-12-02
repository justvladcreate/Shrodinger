using System;
using UnityEngine.UIElements;

namespace Shrodinger
{
    public sealed class LevelSelectScreen : ScreenBase
    {
        private readonly VisualElement grid;
        private readonly Action<int> onSelect;

        public LevelSelectScreen(VisualTreeAsset asset, Action<int> onSelect, Action onBack, Action onEditor) : base(asset)
        {
            this.onSelect = onSelect;
            grid = Root.Q<VisualElement>("level-grid");
            Bind("level-back-button", onBack);
            Bind("level-editor-button", onEditor);
        }

        public override void Show()
        {
            Refresh();
            base.Show();
            Focus("level-0-button");
        }

        public void Refresh()
        {
            if (grid == null)
            {
                return;
            }

            grid.Clear();
            for (var i = 0; i < LevelCatalog.Count; i++)
            {
                var index = i;
                var level = LevelCatalog.Get(i);
                var button = new Button(() => onSelect(index))
                {
                    name = $"level-{i}-button",
                    text = $"{i + 1:00}   •   {level.Name}"
                };
                button.AddToClassList("button");
                button.AddToClassList("level-card");
                button.AddToClassList("bunker-button");
                grid.Add(button);
            }
        }
    }
}
