using System;
using UnityEngine.UIElements;

namespace Shrodinger
{
    public sealed class HudScreen : ScreenBase
    {
        private readonly Label levelIndex;
        private readonly Label levelName;
        private readonly Label cloneCount;
        private readonly Label toast;

        public HudScreen(VisualTreeAsset asset, Action onPause) : base(asset)
        {
            Bind("hud-pause-button", onPause);
            levelIndex = Root.Q<Label>("hud-level-index");
            levelName = Root.Q<Label>("hud-level-name");
            cloneCount = Root.Q<Label>("hud-clone-count");
            toast = Root.Q<Label>("hud-toast");
            HideToast();
        }

        public void SetLevel(LevelDefinition definition, int clones)
        {
            if (levelIndex != null)
            {
                var number = LevelCatalog.IndexOf(definition) + 1;
                levelIndex.text = $"УРОВЕНЬ {number:00}";
            }

            if (levelName != null)
            {
                levelName.text = definition.Name;
            }

            SetCloneCount(clones);
        }

        public void SetCloneCount(int clones)
        {
            if (cloneCount != null)
            {
                cloneCount.text = $"КЛОНОВ: {clones}";
            }
        }

        public void ShowToast(string message)
        {
            if (toast == null)
            {
                return;
            }

            toast.text = message;
            toast.style.display = DisplayStyle.Flex;
        }

        public void HideToast()
        {
            if (toast != null)
            {
                toast.style.display = DisplayStyle.None;
            }
        }
    }
}
