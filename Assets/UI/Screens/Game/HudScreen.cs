using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shrodinger
{
    public sealed class HudScreen : ScreenBase
    {
        private const float KnobSize = 96f;
        private const float JoystickFallbackSize = 230f;

        private readonly Label levelIndex;
        private readonly Label levelName;
        private readonly Label cloneCount;
        private readonly Label toast;
        private readonly VisualElement joystick;
        private readonly VisualElement joystickKnob;
        private Vector2 touchDirection = Vector2.zero;
        private int activePointerId = -1;

        public Vector2 TouchMove => touchDirection;

        public void ClearTouchMove()
        {
            touchDirection = Vector2.zero;
            activePointerId = -1;
            CenterKnob();
        }

        public HudScreen(VisualTreeAsset asset, Action onPause) : base(asset)
        {
            Bind("hud-pause-button", onPause);
            levelIndex = Root.Q<Label>("hud-level-index");
            levelName = Root.Q<Label>("hud-level-name");
            cloneCount = Root.Q<Label>("hud-clone-count");
            toast = Root.Q<Label>("hud-toast");
            joystick = Root.Q("touch-joystick");
            joystickKnob = Root.Q("touch-joystick-knob");
            HideToast();

            if (joystick != null && IsTouchDevice)
            {
                joystick.style.display = DisplayStyle.Flex;
                BindJoystick();
            }
            else if (joystick != null)
            {
                joystick.style.display = DisplayStyle.None;
            }
        }

        private static bool IsTouchDevice
        {
            get
            {
                return Application.isMobilePlatform
                    || UnityEngine.InputSystem.Touchscreen.current != null;
            }
        }

        private void BindJoystick()
        {
            joystick.RegisterCallback<PointerDownEvent>(OnJoystickDown);
            joystick.RegisterCallback<PointerMoveEvent>(OnJoystickMove);
            joystick.RegisterCallback<PointerUpEvent>(OnJoystickUp);
            joystick.RegisterCallback<PointerCancelEvent>(OnJoystickUp);
            joystick.RegisterCallback<PointerCaptureOutEvent>(OnJoystickCaptureLost);
        }

        private void OnJoystickDown(PointerDownEvent evt)
        {
            if (activePointerId != -1)
            {
                return;
            }

            activePointerId = evt.pointerId;
            joystick.CapturePointer(evt.pointerId);
            UpdateFromPointer(evt.localPosition);
            evt.StopPropagation();
        }

        private void OnJoystickMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != activePointerId)
            {
                return;
            }

            UpdateFromPointer(evt.localPosition);
            evt.StopPropagation();
        }

        private void OnJoystickUp(PointerUpEvent evt)
        {
            if (evt.pointerId != activePointerId)
            {
                return;
            }

            Release();
            evt.StopPropagation();
        }

        private void OnJoystickUp(PointerCancelEvent evt)
        {
            if (evt.pointerId != activePointerId)
            {
                return;
            }

            Release();
            evt.StopPropagation();
        }

        private void OnJoystickCaptureLost(PointerCaptureOutEvent evt)
        {
            if (evt.pointerId == activePointerId)
            {
                Release();
            }
        }

        private void Release()
        {
            if (activePointerId != -1 && joystick.HasPointerCapture(activePointerId))
            {
                joystick.ReleasePointer(activePointerId);
            }

            activePointerId = -1;
            touchDirection = Vector2.zero;
            CenterKnob();
        }

        private void UpdateFromPointer(Vector2 localPosition)
        {
            var size = JoystickSize();
            if (size.x <= 0f || size.y <= 0f)
            {
                return;
            }

            var center = new Vector2(size.x * 0.5f, size.y * 0.5f);
            var maxRadius = Mathf.Max(1f, (Mathf.Min(size.x, size.y) - KnobSize) * 0.5f);
            var offset = localPosition - center;
            var magnitude = offset.magnitude;

            if (magnitude > maxRadius)
            {
                offset = offset / magnitude * maxRadius;
            }

            // UI Toolkit растёт вниз, а мир игры — вверх: по Y направление инвертируем.
            var direction = new Vector2(offset.x, -offset.y) / maxRadius;
            touchDirection = Vector2.ClampMagnitude(direction, 1f);
            if (touchDirection.sqrMagnitude < 0.01f)
            {
                touchDirection = Vector2.zero;
            }

            SetKnobCenter(center + offset);
        }

        private Vector2 JoystickSize()
        {
            var size = joystick.layout.size;
            if (size.x > 0f && size.y > 0f)
            {
                return size;
            }

            return new Vector2(JoystickFallbackSize, JoystickFallbackSize);
        }

        private void CenterKnob()
        {
            if (joystick == null)
            {
                return;
            }

            var size = JoystickSize();
            SetKnobCenter(new Vector2(size.x * 0.5f, size.y * 0.5f));
        }

        private void SetKnobCenter(Vector2 center)
        {
            if (joystickKnob == null)
            {
                return;
            }

            joystickKnob.style.left = center.x - KnobSize * 0.5f;
            joystickKnob.style.top = center.y - KnobSize * 0.5f;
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
