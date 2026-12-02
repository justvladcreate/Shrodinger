using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shrodinger
{
    public abstract class ScreenBase
    {
        public VisualElement Root { get; }

        protected ScreenBase(VisualTreeAsset asset)
        {
            if (asset == null)
            {
                Debug.LogError($"Missing UI screen asset for {GetType().Name}.");
                Root = new VisualElement();
            }
            else
            {
                Root = asset.Instantiate();
            }

            Root.style.display = DisplayStyle.None;
            Root.style.position = Position.Absolute;
            Root.style.left = 0;
            Root.style.top = 0;
            Root.style.width = Length.Percent(100);
            Root.style.height = Length.Percent(100);
            Root.style.minHeight = Length.Percent(100);
        }

        public virtual void Show()
        {
            Root.style.display = DisplayStyle.Flex;
        }

        public virtual void Hide()
        {
            Root.style.display = DisplayStyle.None;
        }

        protected void Bind(string buttonName, Action action)
        {
            var button = Root.Q<Button>(buttonName);
            if (button != null)
            {
                button.clicked += action;
            }
        }

        protected void Focus(string buttonName)
        {
            Root.Q<Button>(buttonName)?.Focus();
        }
    }
}
