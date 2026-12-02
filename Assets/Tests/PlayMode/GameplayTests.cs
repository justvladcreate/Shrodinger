using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Shrodinger.Tests
{
    public sealed class GameplayTests
    {
        [SetUp]
        public void SetUp()
        {
            Time.timeScale = 1f;
            LevelRepository.ResetToDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (GameBootstrap.Instance != null)
            {
                GameBootstrap.Instance.ShowMenu();
            }
        }

        [Test]
        public void LevelDatabaseJsonRoundTripPreservesMechanics()
        {
            var database = new LevelDatabase { Levels = LevelDefaults.Create() };
            var json = JsonUtility.ToJson(database);
            var copy = JsonUtility.FromJson<LevelDatabase>(json);

            Assert.IsNotNull(copy);
            Assert.AreEqual(database.Levels.Count, copy.Levels.Count);
            Assert.AreEqual(database.Levels[0].Walls.Length, copy.Levels[0].Walls.Length);
            Assert.AreEqual(database.Levels[0].Dialogs.Length, copy.Levels[0].Dialogs.Length);
            Assert.AreEqual(database.Levels[0].Observers.Length, copy.Levels[0].Observers.Length);
            Assert.AreEqual(database.Levels[0].EntanglementFields[0], copy.Levels[0].EntanglementFields[0]);
            Assert.AreEqual(database.Levels[1].PressurePlates[0], copy.Levels[1].PressurePlates[0]);
        }

        [UnityTest]
        public IEnumerator AllScreensAreLoaded()
        {
            yield return null;
            yield return null;

            var bootstrap = GameBootstrap.Instance;
            Assert.IsNotNull(bootstrap);
            Assert.IsNotNull(bootstrap.UI);
            Assert.IsNotNull(bootstrap.UI.Root);
            Assert.IsNotNull(bootstrap.UI.Root.panel);

            foreach (var screenName in new[]
                     {
                         "screen-menu",
                         "screen-level-select",
                         "screen-hud",
                         "screen-pause",
                         "screen-lose",
                         "screen-transition",
                         "screen-dialog",
                         "screen-editor"
                     })
            {
                Assert.IsNotNull(bootstrap.UI.Root.Q(screenName), screenName);
            }

            var menu = bootstrap.UI.Root.Q("screen-menu");
            Assert.Greater(menu.layout.height, 0f);
            Assert.Greater(bootstrap.UI.Root.Q<Button>("play-button").worldBound.height, 0f);
            Assert.IsNotNull(bootstrap.UI.Root.Q("editor-canvas"));
            Assert.IsNotNull(bootstrap.UI.Root.Q("editor-level-list"));
            Assert.IsNotNull(bootstrap.UI.Root.Q<VisualElement>("dialog-editor-modal"));
            Assert.IsNotNull(bootstrap.UI.Root.Q<DropdownField>("dialog-editor-portrait"));
            Assert.IsNotNull(bootstrap.UI.Root.Q<Button>("editor-dialog-edit-button"));
        }

        [UnityTest]
        public IEnumerator EditorOpensAndCanSelectALevel()
        {
            yield return null;
            var bootstrap = GameBootstrap.Instance;
            Assert.IsNotNull(bootstrap);
            bootstrap.ShowEditor();
            yield return null;
            Assert.AreEqual(GamePhase.Editor, bootstrap.Phase);

            bootstrap.UI.Editor.SelectLevel(1);
            yield return null;
            var canvas = bootstrap.UI.Root.Q("editor-canvas");
            Assert.IsNotNull(canvas);
            Assert.Greater(canvas.childCount, 0);
            Assert.GreaterOrEqual(LevelCatalog.Count, 3);
        }

        [UnityTest]
        public IEnumerator EditorUndoRedoRestoresDialogChanges()
        {
            yield return null;
            var bootstrap = GameBootstrap.Instance;
            Assert.IsNotNull(bootstrap);
            bootstrap.ShowEditor();
            yield return null;
            bootstrap.UI.Editor.SelectLevel(0);

            var before = bootstrap.UI.Editor.DialogCountForTests;
            bootstrap.UI.Editor.AddDialogForTests(new Vector2(0f, 0f));
            Assert.AreEqual(before + 1, bootstrap.UI.Editor.DialogCountForTests);

            bootstrap.UI.Editor.UndoForTests();
            Assert.AreEqual(before, bootstrap.UI.Editor.DialogCountForTests);

            bootstrap.UI.Editor.RedoForTests();
            Assert.AreEqual(before + 1, bootstrap.UI.Editor.DialogCountForTests);

            bootstrap.UI.Editor.UndoForTests();
            Assert.AreEqual(before, bootstrap.UI.Editor.DialogCountForTests);
        }

        [UnityTest]
        public IEnumerator EditorCopyPasteDuplicatesDialog()
        {
            yield return null;
            var bootstrap = GameBootstrap.Instance;
            Assert.IsNotNull(bootstrap);
            bootstrap.ShowEditor();
            yield return null;
            bootstrap.UI.Editor.SelectLevel(0);

            var before = bootstrap.UI.Editor.DialogCountForTests;
            bootstrap.UI.Editor.AddDialogForTests(new Vector2(0f, 0f));
            bootstrap.UI.Editor.CopySelectedForTests();
            bootstrap.UI.Editor.PasteForTests();
            Assert.AreEqual(before + 2, bootstrap.UI.Editor.DialogCountForTests);

            bootstrap.UI.Editor.UndoForTests();
            Assert.AreEqual(before + 1, bootstrap.UI.Editor.DialogCountForTests);

            bootstrap.UI.Editor.UndoForTests();
            Assert.AreEqual(before, bootstrap.UI.Editor.DialogCountForTests);
        }

        [UnityTest]
        public IEnumerator AudioAssetsLoad()
        {
            yield return null;
            Assert.IsNotNull(AudioManager.Instance);
            Assert.IsTrue(AudioManager.Instance.HasMusic);
            Assert.IsTrue(AudioManager.Instance.HasSfx);
        }

        [UnityTest]
        public IEnumerator WallContactCreatesCloneAndFreezesOriginal()
        {
            yield return null;

            var bootstrap = GameBootstrap.Instance;
            Assert.IsNotNull(bootstrap);
            bootstrap.StartLevelForTests(0);
            yield return null;

            var player = bootstrap.ActivePlayer;
            Assert.IsNotNull(player);
            Assert.IsFalse(player.IsClone);
            Assert.IsTrue(player.IsControlled);
            Assert.IsNotNull(Camera.main);
            Assert.AreEqual(0f, bootstrap.UI.Root.resolvedStyle.backgroundColor.a, 0.01f);
            Assert.IsNotNull(bootstrap.CurrentLevel);
            Assert.Greater(bootstrap.CurrentLevel.Root.transform.childCount, 0);

            player.Body.position = new Vector2(-1.2f, 0f);
            Physics2D.SyncTransforms();
            bootstrap.SetMoveInputForTests(Vector2.right);

            yield return new WaitForSeconds(0.35f);

            Assert.AreEqual(1, bootstrap.CloneCount);
            Assert.IsTrue(bootstrap.ActivePlayer.IsClone);
            Assert.IsFalse(bootstrap.ActivePlayer.Collider.isTrigger);
            Assert.AreEqual(1, bootstrap.FrozenCountForTests);
            Assert.IsFalse(player.IsControlled);
            Assert.IsFalse(player.Body.simulated);

            yield return new WaitForSeconds(0.5f);

            Assert.Greater(bootstrap.ActivePlayer.transform.position.x, 0.5f);
            Assert.AreEqual(1, bootstrap.CloneCount);
        }

        [UnityTest]
        public IEnumerator ClonePassesItsWallBothWaysAndStopsAtAnotherWall()
        {
            yield return null;
            var game = GameBootstrap.Instance;
            game.StartLevelForTests(0);
            game.ActivePlayer.Body.position = new Vector2(-1.25f, 1.8f);
            game.SetMoveInputForTests(Vector2.right);
            yield return new WaitForSeconds(1.3f);
            Assert.AreEqual(1, game.CloneCount);
            Assert.That(game.ActivePlayer.Body.position.x, Is.InRange(2.9f, 3.65f));
            game.SetMoveInputForTests(Vector2.left);
            yield return new WaitForSeconds(1f);
            Assert.Less(game.ActivePlayer.Body.position.x, -0.5f);
        }

        [UnityTest]
        public IEnumerator GoalShowsTransitionAndStartsNextLevel()
        {
            yield return null;

            var bootstrap = GameBootstrap.Instance;
            Assert.IsNotNull(bootstrap);
            bootstrap.StartLevelForTests(0);
            yield return null;

            bootstrap.ActivePlayer.Body.position = LevelCatalog.Get(0).Goal.center;
            Physics2D.SyncTransforms();
            yield return new WaitForSecondsRealtime(0.2f);

            Assert.AreEqual(GamePhase.Transition, bootstrap.Phase);
            var transition = bootstrap.UI.Root.Q("screen-transition");
            Assert.IsNotNull(transition);
            Assert.AreEqual(DisplayStyle.Flex, transition.style.display.value);

            bootstrap.NextLevel();
            yield return null;

            Assert.AreEqual(GamePhase.Playing, bootstrap.Phase);
            Assert.AreEqual(0, bootstrap.CloneCount);
        }

        [UnityTest]
        public IEnumerator ExistingLevelsUseTileArtWithTheirOriginalGeometry()
        {
            yield return null;
            var bootstrap = GameBootstrap.Instance;
            for (var index = 0; index < 2; index++)
            {
                bootstrap.StartLevelForTests(index);
                var level = bootstrap.CurrentLevel;
                var floor = level.Root.transform.Find("Room").GetComponentInChildren<SpriteRenderer>();
                Assert.AreEqual("Floor_Panel", floor.sprite.name);
                Assert.AreEqual(SpriteDrawMode.Tiled, floor.drawMode);
                Assert.AreEqual(level.Definition.Room.size, floor.size);

                var walls = level.Root.GetComponentsInChildren<Wall>();
                Assert.AreEqual(level.Definition.Walls.Length, walls.Length);
                for (var wallIndex = 0; wallIndex < walls.Length; wallIndex++)
                {
                    var collider = walls[wallIndex].GetComponent<BoxCollider2D>();
                    Assert.AreEqual(level.Definition.Walls[wallIndex].size, collider.size);
                    Assert.AreEqual("Wall_Top", walls[wallIndex].GetComponentInChildren<SpriteRenderer>().sprite.name);
                }

                var goal = level.Root.GetComponentInChildren<GoalZone>();
                var hazard = level.Root.GetComponentInChildren<HazardZone>();
                Assert.AreEqual("Amber_PortalPanel", goal.GetComponentInChildren<SpriteRenderer>().sprite.name);
                Assert.AreEqual("Red_HazardPanel", hazard.GetComponentInChildren<SpriteRenderer>().sprite.name);
                Assert.AreEqual(level.Definition.Goal.size, goal.GetComponent<BoxCollider2D>().size);
                Assert.AreEqual(level.Definition.Hazards[0].size, hazard.GetComponent<BoxCollider2D>().size);
            }
        }

        [UnityTest]
        public IEnumerator ThirdLevelUsesProceduralTilesAndCanBeCompleted()
        {
            yield return null;
            var bootstrap = GameBootstrap.Instance;
            bootstrap.ShowLevelSelect();
            Assert.IsNotNull(bootstrap.UI.Root.Q<Button>("level-2-button"));

            bootstrap.StartLevelForTests(2);
            yield return null;
            var level = bootstrap.CurrentLevel;
            Assert.IsNotNull(level.Root.transform.Find("Room"));
            Assert.AreEqual("Floor_Panel", level.Root.transform.Find("Room").GetComponentInChildren<SpriteRenderer>().sprite.name);

            bootstrap.ActivePlayer.Body.position = LevelCatalog.Get(2).Goal.center;
            Physics2D.SyncTransforms();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(GamePhase.Transition, bootstrap.Phase);
        }

        [UnityTest]
        public IEnumerator HazardShowsLoseScreen()
        {
            yield return null;

            var bootstrap = GameBootstrap.Instance;
            Assert.IsNotNull(bootstrap);
            bootstrap.StartLevelForTests(0);
            yield return null;

            bootstrap.ActivePlayer.Body.position = LevelCatalog.Get(0).Hazards[0].center;
            Physics2D.SyncTransforms();
            yield return new WaitForSecondsRealtime(0.2f);

            Assert.AreEqual(GamePhase.Lost, bootstrap.Phase);
            var lose = bootstrap.UI.Root.Q("screen-lose");
            Assert.IsNotNull(lose);
            Assert.AreEqual(DisplayStyle.Flex, lose.style.display.value);
        }

        [UnityTest]
        public IEnumerator TutorialDialogOpensAtLevelStartAndCanBeClosed()
        {
            yield return null;
            var bootstrap = GameBootstrap.Instance;
            Assert.IsNotNull(bootstrap);
            Assert.GreaterOrEqual(LevelCatalog.Get(0).Dialogs.Length, 3);
            var level = LevelCatalog.Get(0);
            var firstDialog = level.Dialogs[0];
            var previousTrigger = firstDialog.Trigger;
            firstDialog.Trigger = LevelDefinition.At(level.Start.x, level.Start.y, 2f, 2f);
            var hintKey = firstDialog.SeenKey;
            var previouslySeen = PlayerPrefs.HasKey(hintKey);
            PlayerPrefs.DeleteKey(hintKey);
            try
            {
                bootstrap.StartLevelWithDialogTests(0);
            yield return new WaitForSecondsRealtime(0.15f);

            Assert.AreEqual(GamePhase.Dialog, bootstrap.Phase);
            var dialog = bootstrap.UI.Root.Q("screen-dialog");
            Assert.IsNotNull(dialog);
            Assert.AreEqual(DisplayStyle.Flex, dialog.parent.style.display.value);

            for (var i = 0; i < 5 && bootstrap.Phase == GamePhase.Dialog; i++)
            {
                bootstrap.AdvanceDialogForTests();
                yield return null;
            }

            Assert.AreEqual(GamePhase.Playing, bootstrap.Phase);
            Assert.AreEqual(DisplayStyle.None, dialog.parent.style.display.value);
            bootstrap.StartLevelWithDialogTests(0);
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.AreEqual(GamePhase.Playing, bootstrap.Phase);
            }
            finally
            {
                firstDialog.Trigger = previousTrigger;
                if (previouslySeen) PlayerPrefs.SetInt(hintKey, 1);
                else PlayerPrefs.DeleteKey(hintKey);
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator ObserverReturnsControlToOriginalAndDeletesClone()
        {
            yield return null;
            var bootstrap = GameBootstrap.Instance;
            Assert.IsNotNull(bootstrap);
            bootstrap.StartLevelWithObserverTests(0);
            yield return null;

            var original = bootstrap.ActivePlayer;
            original.Body.position = new Vector2(-1.2f, 0f);
            Physics2D.SyncTransforms();
            bootstrap.SetMoveInputForTests(Vector2.right);
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(1, bootstrap.CloneCount);
            Assert.IsTrue(bootstrap.ActivePlayer.IsClone);

            var clone = bootstrap.ActivePlayer;
            clone.Body.position = new Vector2(5.5f, 1.2f);
            Physics2D.SyncTransforms();
            yield return new WaitForSecondsRealtime(0.15f);

            Assert.AreEqual(1, bootstrap.CurrentLevel.Players.Count);
            Assert.AreEqual(bootstrap.ActivePlayer, original);
            Assert.IsFalse(bootstrap.ActivePlayer.IsClone);
            Assert.AreEqual(0, bootstrap.CloneCount);
            Assert.AreEqual(GamePhase.Playing, bootstrap.Phase);
            Assert.IsFalse(bootstrap.CurrentLevel.Observers[0].Consumed);
            yield return null;
            Assert.IsFalse(bootstrap.CurrentLevel.Observers[0].SightLatched);
        }

        [UnityTest]
        public IEnumerator EntanglementFieldReturnsControlToTheFirstClone()
        {
            yield return null;
            var bootstrap = GameBootstrap.Instance;
            Assert.IsNotNull(bootstrap);
            bootstrap.StartLevelWithFieldTests(0);
            yield return null;

            var original = bootstrap.ActivePlayer;
            original.Body.position = new Vector2(-1.2f, 0f);
            Physics2D.SyncTransforms();
            bootstrap.SetMoveInputForTests(Vector2.right);
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(1, bootstrap.CloneCount);
            Assert.IsTrue(bootstrap.ActivePlayer.IsClone);

            var activeClone = bootstrap.ActivePlayer;
            activeClone.Body.position = LevelCatalog.Get(0).EntanglementFields[0].center;
            Physics2D.SyncTransforms();
            yield return new WaitForSecondsRealtime(0.15f);

            Assert.AreEqual(1, bootstrap.CurrentLevel.Players.Count);
            Assert.AreSame(activeClone, bootstrap.ActivePlayer);
            Assert.IsFalse(bootstrap.ActivePlayer.IsClone);
            Assert.AreEqual(0, bootstrap.CloneCount);
        }

        [UnityTest]
        public IEnumerator LeavingTheUniverseRemovesCloneAndRestoresPrevious()
        {
            yield return null;
            var bootstrap = GameBootstrap.Instance;
            Assert.IsNotNull(bootstrap);
            bootstrap.StartLevelForTests(0);
            yield return null;

            var original = bootstrap.ActivePlayer;
            original.Body.position = new Vector2(-1.2f, 0f);
            Physics2D.SyncTransforms();
            bootstrap.SetMoveInputForTests(Vector2.right);
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(1, bootstrap.CloneCount);
            var clone = bootstrap.ActivePlayer;

            clone.Body.position = new Vector2(9.5f, 0f);
            Physics2D.SyncTransforms();
            yield return new WaitForSecondsRealtime(0.15f);

            Assert.AreEqual(bootstrap.ActivePlayer, original);
            Assert.IsFalse(bootstrap.ActivePlayer.IsClone);
            Assert.AreEqual(1, bootstrap.CurrentLevel.Players.Count);
            var toast = bootstrap.UI.Root.Q<Label>("hud-toast");
            Assert.IsNotNull(toast);
            Assert.AreEqual(DisplayStyle.Flex, toast.style.display.value);
            StringAssert.Contains("покинул границы", toast.text);
        }

        [UnityTest]
        public IEnumerator PressurePlateDisablesLinkedField()
        {
            yield return null;
            var bootstrap = GameBootstrap.Instance;
            Assert.IsNotNull(bootstrap);
            var definition = LevelCatalog.Get(2);
            var previousLinks = definition.FieldPlateLinks;
            definition.EnsureCollections();
            definition.FieldPlateLinks = new[] { 0 };
            try
            {
                bootstrap.StartLevelForTests(2);
                yield return null;

                var level = bootstrap.CurrentLevel;
                Assert.Greater(level.PressurePlates.Count, 0);
                Assert.Greater(level.EntanglementFields.Count, 0);
                Assert.IsTrue(level.EntanglementFields[0].IsActive);

                bootstrap.ActivePlayer.Body.position = level.Definition.PressurePlates[0].center;
                Physics2D.SyncTransforms();
                yield return new WaitForSecondsRealtime(0.15f);

                Assert.IsFalse(level.EntanglementFields[0].IsActive);
            }
            finally
            {
                definition.FieldPlateLinks = previousLinks;
            }
        }

        [UnityTest]
        public IEnumerator PressurePlateOpensDoor()
        {
            yield return null;
            var bootstrap = GameBootstrap.Instance;
            Assert.IsNotNull(bootstrap);
            var definition = LevelCatalog.Get(1);
            var previousLinks = definition.DoorPlateLinks;
            definition.EnsureCollections();
            definition.DoorPlateLinks = new[] { 0 };
            try
            {
                bootstrap.StartLevelForTests(1);
                yield return null;

                var level = bootstrap.CurrentLevel;
                Assert.Greater(level.PressurePlates.Count, 0);
                Assert.Greater(level.Doors.Count, 0);
                Assert.IsFalse(level.Doors[0].IsOpen);

                bootstrap.ActivePlayer.Body.position = level.Definition.PressurePlates[0].center;
                Physics2D.SyncTransforms();
                yield return new WaitForSecondsRealtime(0.15f);

                Assert.IsTrue(level.Doors[0].IsOpen);
            }
            finally
            {
                definition.DoorPlateLinks = previousLinks;
            }
        }
    }
}
