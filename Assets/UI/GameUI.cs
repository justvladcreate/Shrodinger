using System;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Shrodinger
{
    public sealed class GameUI
    {
        public event Action PlayRequested;
        public event Action QuitRequested;
        public event Action BackRequested;
        public event Action PauseRequested;
        public event Action ResumeRequested;
        public event Action RestartRequested;
        public event Action MenuRequested;
        public event Action NextRequested;
        public event Action<int> LevelRequested;

        public VisualElement Root { get; private set; }

        private MenuScreen menu;
        private LevelSelectScreen levelSelect;
        private HudScreen hud;
        private PauseScreen pause;
        private LoseScreen lose;
        private TransitionScreen transition;

        public void Build()
        {
            var uiObject = new GameObject("Game UI");
            uiObject.SetActive(false);

            var document = uiObject.AddComponent<UIDocument>();
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.name = "Runtime Panel Settings";
            settings.hideFlags = HideFlags.DontSave;
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0.5f;
            settings.sortingOrder = 1000;
            settings.clearColor = false;
            settings.clearDepthStencil = false;

            var theme = Resources.Load<ThemeStyleSheet>("Theme");
            if (theme != null)
            {
                settings.themeStyleSheet = theme;
            }

            document.panelSettings = settings;
            document.sortingOrder = 1000;

            var rootAsset = Resources.Load<VisualTreeAsset>("Root");
            if (rootAsset != null)
            {
                document.visualTreeAsset = rootAsset;
            }

            uiObject.SetActive(true);
            Root = document.rootVisualElement;

            if (Root == null)
            {
                Debug.LogError("Game UI could not create a runtime panel.");
                return;
            }

            FillPanel(Root);

            var appRoot = Root.Q<VisualElement>("app-root");
            if (appRoot != null)
            {
                Root = appRoot;
                FillPanel(Root);
            }

            Root.style.flexGrow = 1f;

            menu = new MenuScreen(
                LoadScreen("Screen_Menu"),
                () => PlayRequested?.Invoke(),
                () => QuitRequested?.Invoke());
            levelSelect = new LevelSelectScreen(
                LoadScreen("Screen_LevelSelect"),
                index => LevelRequested?.Invoke(index),
                () => BackRequested?.Invoke());
            hud = new HudScreen(
                LoadScreen("Screen_Hud"),
                () => PauseRequested?.Invoke());
            pause = new PauseScreen(
                LoadScreen("Screen_Pause"),
                () => ResumeRequested?.Invoke(),
                () => RestartRequested?.Invoke(),
                () => MenuRequested?.Invoke());
            lose = new LoseScreen(
                LoadScreen("Screen_Lose"),
                () => RestartRequested?.Invoke(),
                () => MenuRequested?.Invoke());
            transition = new TransitionScreen(
                LoadScreen("Screen_Transition"),
                () => NextRequested?.Invoke(),
                () => MenuRequested?.Invoke());

            Root.Add(menu.Root);
            Root.Add(levelSelect.Root);
            Root.Add(hud.Root);
            Root.Add(pause.Root);
            Root.Add(lose.Root);
            Root.Add(transition.Root);

            ApplyFont();
        }

        public void ShowMenu()
        {
            HideAll();
            menu.Show();
        }

        public void ShowLevelSelect()
        {
            HideAll();
            levelSelect.Show();
        }

        public void ShowHud(LevelDefinition definition, int clones)
        {
            HideAll();
            hud.SetLevel(definition, clones);
            hud.Show();
        }

        public void ShowPause()
        {
            lose.Hide();
            transition.Hide();
            pause.Show();
        }

        public void ShowLose()
        {
            pause.Hide();
            transition.Hide();
            lose.Show();
        }

        public void ShowTransition(bool hasNext, LevelDefinition next)
        {
            pause.Hide();
            lose.Hide();
            transition.SetContent(hasNext, next);
            transition.Show();
        }

        public void HideOverlays()
        {
            pause.Hide();
            lose.Hide();
            transition.Hide();
        }

        public void SetCloneCount(int clones)
        {
            hud.SetCloneCount(clones);
        }

        private void HideAll()
        {
            menu.Hide();
            levelSelect.Hide();
            hud.Hide();
            pause.Hide();
            lose.Hide();
            transition.Hide();
        }

        private static VisualTreeAsset LoadScreen(string name)
        {
            return Resources.Load<VisualTreeAsset>(name);
        }

        private static void FillPanel(VisualElement element)
        {
            element.style.position = Position.Absolute;
            element.style.left = 0;
            element.style.top = 0;
            element.style.width = Length.Percent(100);
            element.style.height = Length.Percent(100);
            element.style.minHeight = Length.Percent(100);
        }

        private void ApplyFont()
        {
            var font = Resources.Load<Font>("Fonts/NotoSans-Regular");
            if (font == null)
            {
                Debug.LogWarning("Noto Sans font was not found; using the default UI font.");
                return;
            }

            try
            {
                var fontAsset = FontAsset.CreateFontAsset(
                    font,
                    96,
                    9,
                    GlyphRenderMode.SDFAA,
                    1024,
                    1024,
                    AtlasPopulationMode.Dynamic);
                if (fontAsset == null)
                {
                    throw new InvalidOperationException("FontAsset.CreateFontAsset returned null.");
                }

                fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                fontAsset.hideFlags = HideFlags.DontSave;
                var definition = new StyleFontDefinition(fontAsset);

                Root.style.unityFontDefinition = definition;
                Root.Query<VisualElement>().ForEach(element => element.style.unityFontDefinition = definition);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Could not create a runtime font asset: {exception.Message}");
                Root.style.unityFont = font;
                Root.Query<VisualElement>().ForEach(element => element.style.unityFont = font);
            }
        }
    }
}
