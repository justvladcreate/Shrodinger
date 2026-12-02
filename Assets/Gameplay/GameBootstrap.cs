using System.Collections.Generic;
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

        private readonly List<PlayerController> chain = new List<PlayerController>();
        private readonly Queue<DialogDefinition> dialogQueue = new Queue<DialogDefinition>();

        private GameUI ui;
        private GameInput input;
        private LevelRuntime level;
        private PlayerController activePlayer;
        private CameraFollow cameraFollow;
        private AudioManager audioManager;
        private int levelIndex;
        private int cloneCount;
        private Vector2? testMoveInput;
        private bool dialogOpen;
        private float toastHideAt;
        private bool suppressDialogs;
        private bool suppressObservers;
        private bool suppressFields;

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

            var audioObject = new GameObject("Audio Manager");
            audioManager = audioObject.AddComponent<AudioManager>();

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
            ui.EditorRequested += ShowEditor;
            ui.DialogNextRequested += AdvanceDialog;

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
            if (toastHideAt > 0f && Time.unscaledTime >= toastHideAt)
            {
                toastHideAt = 0f;
                ui.HideToast();
            }

            if (activePlayer != null)
            {
                activePlayer.MoveInput = Phase == GamePhase.Playing
                    ? (testMoveInput ?? input.Move)
                    : Vector2.zero;
            }

            if (Phase != GamePhase.Playing || level == null || activePlayer == null)
            {
                return;
            }

            if (suppressObservers)
            {
                return;
            }

            foreach (var observer in level.Observers)
            {
                if (observer.Consumed)
                {
                    continue;
                }

                foreach (var player in level.Players)
                {
                    if (observer.CanSee(player.transform.position))
                    {
                        OnSpotted(observer, player);
                        return;
                    }
                }
            }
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
            chain.Clear();
            dialogQueue.Clear();
            dialogOpen = false;
            toastHideAt = 0f;
            ui.HideDialog();
            ui.HideToast();

            var definition = LevelCatalog.Get(index);
            level = new LevelRuntime(definition, transform);
            HookLevel(level);
            HookPlayer(level.Player);

            activePlayer = level.Player;
            activePlayer.SetControlled(true);

            if (cameraFollow != null)
            {
                cameraFollow.SetBounds(definition.Room);
                cameraFollow.SetTarget(activePlayer.transform, true);
            }

            Phase = GamePhase.Playing;
            ui.ShowHud(definition, 0);
            audioManager?.PlayGameMusic();
        }

        public void ShowMenu()
        {
            DestroyLevel();
            Time.timeScale = 1f;
            testMoveInput = null;
            dialogQueue.Clear();
            dialogOpen = false;
            ui.HideDialog();
            ui.HideToast();
            Phase = GamePhase.Menu;
            ui.ShowMenu();
            audioManager?.PlayMenuMusic();
        }

        public void ShowLevelSelect()
        {
            DestroyLevel();
            Time.timeScale = 1f;
            testMoveInput = null;
            dialogQueue.Clear();
            dialogOpen = false;
            ui.HideDialog();
            ui.HideToast();
            Phase = GamePhase.LevelSelect;
            ui.ShowLevelSelect();
            audioManager?.PlayMenuMusic();
        }

        public void ShowEditor()
        {
            DestroyLevel();
            Time.timeScale = 1f;
            testMoveInput = null;
            dialogQueue.Clear();
            dialogOpen = false;
            ui.HideDialog();
            ui.HideToast();
            Phase = GamePhase.Editor;
            ui.ShowEditor();
            audioManager?.PlayMenuMusic();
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
            if (Phase == GamePhase.Menu || Phase == GamePhase.LevelSelect || Phase == GamePhase.Editor)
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
            suppressDialogs = true;
            suppressObservers = true;
            suppressFields = true;
            StartLevel(index);
        }

        public void StartLevelForMechanicTests(int index)
        {
            suppressDialogs = false;
            suppressObservers = false;
            suppressFields = false;
            StartLevel(index);
        }

        public void StartLevelWithDialogTests(int index)
        {
            suppressDialogs = false;
            suppressObservers = true;
            suppressFields = true;
            StartLevel(index);
        }

        public void StartLevelWithObserverTests(int index)
        {
            suppressDialogs = true;
            suppressObservers = false;
            suppressFields = true;
            StartLevel(index);
        }

        public void StartLevelWithFieldTests(int index)
        {
            suppressDialogs = true;
            suppressObservers = true;
            suppressFields = false;
            StartLevel(index);
        }

        public void AdvanceDialogForTests()
        {
            AdvanceDialog();
        }

        public void EnableMechanicsForTests()
        {
            suppressDialogs = false;
            suppressObservers = false;
            suppressFields = false;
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

        public void ShowToastForTests(string text)
        {
            ShowToast(text);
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

        private void HookLevel(LevelRuntime runtime)
        {
            foreach (var field in runtime.EntanglementFields)
            {
                field.Entered += OnEntanglementEntered;
            }

            foreach (var dialog in runtime.DialogTriggers)
            {
                dialog.Triggered += OnDialogTriggered;
            }
        }

        private void HookPlayer(PlayerController player)
        {
            player.WallTouched += OnWallTouched;
            player.GoalReached += OnGoalReached;
            player.HazardTouched += OnHazardTouched;
            player.BoundaryTouched += OnBoundaryTouched;
            player.DoorTouched += OnDoorTouched;
        }

        private void OnWallTouched(PlayerController player)
        {
            if (Phase != GamePhase.Playing || player == null || player != activePlayer)
            {
                return;
            }

            var clone = level.SpawnClone(player.transform.position);
            HookPlayer(clone);
            chain.Add(player);
            player.Freeze();
            activePlayer = clone;
            activePlayer.SetControlled(true);
            cloneCount++;

            if (cameraFollow != null)
            {
                cameraFollow.SetTarget(activePlayer.transform);
            }

            audioManager?.PlayCloneSpawn();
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
            ResetMoveInput();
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
            ResetMoveInput();
            activePlayer.SetControlled(false);
            ui.ShowLose();
        }

        private void OnDoorTouched(PlayerController player)
        {
            if (Phase == GamePhase.Playing && player == activePlayer)
            {
                audioManager?.PlayDeny();
            }
        }

        private void OnBoundaryTouched(PlayerController player)
        {
            if (Phase != GamePhase.Playing || player != activePlayer)
            {
                return;
            }

            if (!player.IsClone)
            {
                OnHazardTouched(player);
                return;
            }

            level.RemovePlayer(player);
            audioManager?.PlayCloneLost();
            ShowToast("Этот клон покинул границы вселенной этой реальности");

            if (chain.Count == 0)
            {
                activePlayer = null;
                Phase = GamePhase.Lost;
                Time.timeScale = 0f;
                ui.ShowLose();
                return;
            }

            var previous = chain[chain.Count - 1];
            chain.RemoveAt(chain.Count - 1);
            previous.ReviveAsActive();
            activePlayer = previous;
            activePlayer.SetControlled(true);

            if (cameraFollow != null)
            {
                cameraFollow.SetTarget(activePlayer.transform);
            }
        }

        private void OnEntanglementEntered(PlayerController player)
        {
            if (suppressFields || Phase != GamePhase.Playing || player != activePlayer || !player.IsClone)
            {
                return;
            }

            var firstClone = level.FirstClone;
            if (firstClone == null)
            {
                return;
            }

            level.RemovePlayersExcept(firstClone);
            chain.Clear();
            firstClone.ReviveAsActive();
            activePlayer = firstClone;
            activePlayer.SetControlled(true);
            cloneCount = 0;
            ui.SetCloneCount(0);

            if (cameraFollow != null)
            {
                cameraFollow.SetTarget(activePlayer.transform);
            }

            audioManager?.PlayCloneLost();
            ShowToast("Поле запутанности: возврат к первому клону");
        }

        private void OnSpotted(Observer observer, PlayerController spotted)
        {
            if (Phase != GamePhase.Playing || spotted == null)
            {
                return;
            }

            foreach (var currentObserver in level.Observers)
            {
                currentObserver.Consume();
            }

            level.RemovePlayersExcept(spotted);
            chain.Clear();
            spotted.ReviveAsActive();
            activePlayer = spotted;
            activePlayer.SetControlled(true);
            cloneCount = 0;
            dialogQueue.Clear();
            dialogOpen = false;
            ui.SetCloneCount(0);

            if (cameraFollow != null)
            {
                cameraFollow.SetTarget(activePlayer.transform);
            }

            audioManager?.PlaySpotted();
            ShowToast("НАС ЗАМЕТИЛИ. Суперпозиция разрушена.");
        }

        private void OnDialogTriggered(DialogDefinition definition)
        {
            if (suppressDialogs)
            {
                return;
            }

            if (Phase == GamePhase.Dialog)
            {
                dialogQueue.Enqueue(definition);
                return;
            }

            if (Phase == GamePhase.Playing)
            {
                OpenDialog(definition);
            }
        }

        private void OpenDialog(DialogDefinition definition)
        {
            dialogOpen = true;
            Phase = GamePhase.Dialog;
            Time.timeScale = 0f;
            ResetMoveInput();
            ui.ShowDialog(definition);
        }

        private void AdvanceDialog()
        {
            if (!dialogOpen)
            {
                return;
            }

            if (dialogQueue.Count > 0)
            {
                ui.ShowDialog(dialogQueue.Dequeue());
                return;
            }

            dialogOpen = false;
            Phase = GamePhase.Playing;
            Time.timeScale = 1f;
            ui.HideDialog();
        }

        private void ShowToast(string text)
        {
            ui.ShowToast(text);
            toastHideAt = Time.unscaledTime + 3f;
        }

        private void ResetMoveInput()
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
            chain.Clear();
        }
    }
}
