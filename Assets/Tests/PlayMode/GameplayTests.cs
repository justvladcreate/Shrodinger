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
                         "screen-transition"
                     })
            {
                Assert.IsNotNull(bootstrap.UI.Root.Q(screenName), screenName);
            }

            var menu = bootstrap.UI.Root.Q("screen-menu");
            Assert.Greater(menu.layout.height, 0f);
            Assert.Greater(bootstrap.UI.Root.Q<Button>("play-button").worldBound.height, 0f);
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
            Assert.IsTrue(bootstrap.ActivePlayer.Collider.isTrigger);
            Assert.AreEqual(1, bootstrap.FrozenCountForTests);
            Assert.IsFalse(player.IsControlled);
            Assert.IsFalse(player.Body.simulated);

            yield return new WaitForSeconds(0.5f);

            Assert.Greater(bootstrap.ActivePlayer.transform.position.x, 0.5f);
            Assert.AreEqual(1, bootstrap.CloneCount);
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
    }
}
