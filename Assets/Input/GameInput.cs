using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shrodinger
{
    public sealed class GameInput : IDisposable
    {
        private InputActionAsset asset;
        private InputAction move;
        private InputAction pause;
        private InputAction restart;

        public event Action PausePerformed;
        public event Action RestartPerformed;

        public Vector2 Move => move != null ? move.ReadValue<Vector2>() : Vector2.zero;

        public GameInput()
        {
            asset = Resources.Load<InputActionAsset>("ShrodingerControls");

            if (asset != null)
            {
                var map = asset.FindActionMap("Gameplay", false);
                if (map != null)
                {
                    move = map.FindAction("Move", false);
                    pause = map.FindAction("Pause", false);
                    restart = map.FindAction("Restart", false);
                    if (move != null && pause != null && restart != null)
                    {
                        map.Enable();
                    }
                }
            }

            if (move == null || pause == null || restart == null)
            {
                CreateFallbackActions();
            }

            pause.performed += OnPause;
            restart.performed += OnRestart;

            move.Enable();
            pause.Enable();
            restart.Enable();
        }

        public void Dispose()
        {
            if (pause != null)
            {
                pause.performed -= OnPause;
            }

            if (restart != null)
            {
                restart.performed -= OnRestart;
            }

            move?.Disable();
            pause?.Disable();
            restart?.Disable();
        }

        private void OnPause(InputAction.CallbackContext context)
        {
            PausePerformed?.Invoke();
        }

        private void OnRestart(InputAction.CallbackContext context)
        {
            RestartPerformed?.Invoke();
        }

        private void CreateFallbackActions()
        {
            move?.Disable();
            pause?.Disable();
            restart?.Disable();

            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");

            pause = new InputAction("Pause", InputActionType.Button);
            pause.AddBinding("<Keyboard>/escape");
            pause.AddBinding("<Gamepad>/start");

            restart = new InputAction("Restart", InputActionType.Button);
            restart.AddBinding("<Keyboard>/r");
        }
    }
}
