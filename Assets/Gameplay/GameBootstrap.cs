using UnityEngine;

namespace Shrodinger
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap Instance { get; private set; }

        public GamePhase Phase { get; private set; }
        public PlayerController ActivePlayer => activePlayer;
        public LevelRuntime CurrentLevel => level;
        public int CloneCount => cloneCount;
        public GameUI UI => ui;

        private GameUI ui;
        private GameInput input;
        private LevelRuntime level;
        private PlayerController activePlayer;
        private CameraFollow cameraFollow;
        private int levelIndex;
        private int cloneCount;
        private Vector2? testMoveInput;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null)
            {
                return;
            }

            var bootstrap = new GameObject("Game Bootstrap");
            bootstrap.AddComponent<GameBootstrap>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            SetupCamera();

            ui = new GameUI();
            ui.Build();
            ui.PlayRequested += ShowLevelSelect;
            ui.QuitRequested += QuitGame;
            ui.BackRequested += ShowMenu;
            ui.PauseRequested += TogglePause;
            ui.ResumeRequested += TogglePause;
            ui.RestartRequested += RestartCurrentLevel;
            ui.MenuRequested += ShowMenu;
            ui.NextRequested += NextLevel;
            ui.LevelRequested += StartLevel;

            input = new GameInput();
            input.PausePerformed += TogglePause;
            input.RestartPerformed += RestartCurrentLevel;
        }

        private void Start()
        {
            ShowMenu();
        }

        private void Update()
        {
            if (activePlayer == null)
            {
                return;
            }

            activePlayer.MoveInput = Phase == GamePhase.Playing
                ? (testMoveInput ?? input.Move)
                : Vector2.zero;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            Time.timeScale = 1f;
            input?.Dispose();
        }

        public void StartLevel(int index)
        {
            if (index < 0 || index >= LevelCatalog.Count)
            {
                ShowMenu();
                return;
            }

            DestroyLevel();
            Time.timeScale = 1f;
            testMoveInput = null;
            levelIndex = index;
            cloneCount = 0;

            var definition = LevelCatalog.Get(index);
            level = new LevelRuntime(definition, transform);
            HookPlayer(level.Player);

            activePlayer = level.Player;
            activePlayer.SetControlled(true);

            if (cameraFollow != null)
            {
                cameraFollow.SetBounds(definition.Room);
                cameraFollow.SetTarget(activePlayer.transform);
            }

            Phase = GamePhase.Playing;
            ui.ShowHud(definition, 0);
        }

        public void ShowMenu()
        {
            DestroyLevel();
            Time.timeScale = 1f;
            testMoveInput = null;
            Phase = GamePhase.Menu;
            ui.ShowMenu();
        }

        public void ShowLevelSelect()
        {
            DestroyLevel();
            Time.timeScale = 1f;
            testMoveInput = null;
            Phase = GamePhase.LevelSelect;
            ui.ShowLevelSelect();
        }

        public void TogglePause()
        {
            if (Phase == GamePhase.Playing)
            {
                Phase = GamePhase.Paused;
                Time.timeScale = 0f;
                if (activePlayer != null)
                {
                    activePlayer.MoveInput = Vector2.zero;
                }

                ui.ShowPause();
                return;
            }

            if (Phase == GamePhase.Paused)
            {
                Phase = GamePhase.Playing;
                Time.timeScale = 1f;
                ui.HideOverlays();
            }
        }

        public void RestartCurrentLevel()
        {
            if (Phase == GamePhase.Menu || Phase == GamePhase.LevelSelect)
            {
                return;
            }

            StartLevel(levelIndex);
        }

        public void NextLevel()
        {
            if (Phase != GamePhase.Transition)
            {
                return;
            }

            if (levelIndex + 1 < LevelCatalog.Count)
            {
                StartLevel(levelIndex + 1);
            }
            else
            {
                ShowMenu();
            }
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void StartLevelForTests(int index)
        {
            StartLevel(index);
        }

        public void SetMoveInputForTests(Vector2 value)
        {
            testMoveInput = value;
        }

        public int FrozenCountForTests
        {
            get
            {
                if (level == null)
                {
                    return 0;
                }

                var frozen = 0;
                foreach (var player in level.Players)
                {
                    if (player.IsFrozen)
                    {
                        frozen++;
                    }
                }

                return frozen;
            }
        }

        private void SetupCamera()
        {
            var targetCamera = Camera.main;
            if (targetCamera == null)
            {
                var cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                targetCamera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }

            targetCamera.orthographic = true;
            targetCamera.orthographicSize = 5.2f;
            targetCamera.clearFlags = CameraClearFlags.SolidColor;
            targetCamera.backgroundColor = new Color(0.02f, 0.035f, 0.075f, 1f);
            targetCamera.transform.position = new Vector3(0f, 0f, -10f);
            cameraFollow = targetCamera.GetComponent<CameraFollow>();
            if (cameraFollow == null)
            {
                cameraFollow = targetCamera.gameObject.AddComponent<CameraFollow>();
            }
        }

        private void HookPlayer(PlayerController player)
        {
            player.WallTouched += OnWallTouched;
            player.GoalReached += OnGoalReached;
            player.HazardTouched += OnHazardTouched;
        }

        private void OnWallTouched(PlayerController player)
        {
            if (Phase != GamePhase.Playing || player == null || player != activePlayer)
            {
                return;
            }

            var clone = level.SpawnClone(player.transform.position);
            HookPlayer(clone);
            player.Freeze();
            activePlayer = clone;
            activePlayer.SetControlled(true);
            cloneCount++;

            if (cameraFollow != null)
            {
                cameraFollow.SetTarget(activePlayer.transform);
            }

            ui.SetCloneCount(cloneCount);
        }

        private void OnGoalReached(PlayerController player)
        {
            if (Phase != GamePhase.Playing || player != activePlayer)
            {
                return;
            }

            Phase = GamePhase.Transition;
            Time.timeScale = 0f;
            TestResetMoveInput();
            activePlayer.SetControlled(false);

            var hasNext = levelIndex + 1 < LevelCatalog.Count;
            ui.ShowTransition(hasNext, hasNext ? LevelCatalog.Get(levelIndex + 1) : null);
        }

        private void OnHazardTouched(PlayerController player)
        {
            if (Phase != GamePhase.Playing || player != activePlayer)
            {
                return;
            }

            Phase = GamePhase.Lost;
            Time.timeScale = 0f;
            TestResetMoveInput();
            activePlayer.SetControlled(false);
            ui.ShowLose();
        }

        private void TestResetMoveInput()
        {
            testMoveInput = null;
            if (activePlayer != null)
            {
                activePlayer.MoveInput = Vector2.zero;
            }
        }

        private void DestroyLevel()
        {
            if (level != null)
            {
                level.Dispose();
                level = null;
            }

            activePlayer = null;
        }
    }
}
