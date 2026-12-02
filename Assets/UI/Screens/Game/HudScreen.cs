using System;
using UnityEngine.UIElements;

namespace Shrodinger
{
    public sealed class HudScreen : ScreenBase
    {
        private readonly Label levelIndex;
        private readonly Label levelName;
        private readonly Label cloneCount;

        public HudScreen(VisualTreeAsset asset, Action onPause) : base(asset)
        {
            Bind("hud-pause-button", onPause);
            levelIndex = Root.Q<Label>("hud-level-index");
            levelName = Root.Q<Label>("hud-level-name");
            cloneCount = Root.Q<Label>("hud-clone-count");
        }

        public void SetLevel(LevelDefinition definition, int clones)
        {
            if (levelIndex != null)
            {
                levelIndex.text = $"УРОВЕНЬ {definition.Index}";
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
    }
}
