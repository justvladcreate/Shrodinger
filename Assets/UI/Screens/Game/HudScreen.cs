using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shrodinger
{
    public sealed class HudScreen : ScreenBase
    {
        private readonly Label levelIndex;
        private readonly Label levelName;
        private readonly Label cloneCount;
        private readonly Label toast;
        private readonly Dictionary<int, Vector2> touchDirections = new Dictionary<int, Vector2>();

        public Vector2 TouchMove
        {
            get
            {
                var move = Vector2.zero;
                foreach (var direction in touchDirections.Values)
                    move += direction;
                return Vector2.ClampMagnitude(move, 1f);
            }
        }

        public void ClearTouchMove()
        {
            touchDirections.Clear();
        }

        public HudScreen(VisualTreeAsset asset, Action onPause) : base(asset)
        {
            Bind("hud-pause-button", onPause);
            levelIndex = Root.Q<Label>("hud-level-index");
            levelName = Root.Q<Label>("hud-level-name");
            cloneCount = Root.Q<Label>("hud-clone-count");
            toast = Root.Q<Label>("hud-toast");
            HideToast();
            var pad = Root.Q("touch-pad");
            if (pad != null && !Application.isMobilePlatform)
            {
                pad.style.display = DisplayStyle.None;
            }
            else
            {
                BindDirection("touch-up", Vector2.up);
                BindDirection("touch-left", Vector2.left);
                BindDirection("touch-down", Vector2.down);
                BindDirection("touch-right", Vector2.right);
            }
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
                cloneCount.text = clones > 0 ? "СУПЕРПОЗИЦИЯ  ·  2 ТЕЛА" : "СТАБИЛЬНАЯ ФАЗА";
                cloneCount.EnableInClassList("bunker-status--split", clones > 0);
            }
        }

        private void BindDirection(string name, Vector2 direction)
        {
            var control = Root.Q(name);
            if (control == null)
                return;

            control.RegisterCallback<PointerDownEvent>(evt =>
            {
                touchDirections[evt.pointerId] = direction;
                control.CapturePointer(evt.pointerId);
            });
            control.RegisterCallback<PointerUpEvent>(evt =>
            {
                touchDirections.Remove(evt.pointerId);
                if (control.HasPointerCapture(evt.pointerId))
                    control.ReleasePointer(evt.pointerId);
            });
            control.RegisterCallback<PointerCancelEvent>(evt => touchDirections.Remove(evt.pointerId));
            control.RegisterCallback<PointerCaptureOutEvent>(evt => touchDirections.Remove(evt.pointerId));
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
