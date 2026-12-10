using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TopDownGame.Core;
using TopDownGame.Player;
using TopDownGame.Save;
using TopDownGame.Skills;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TopDownGame.Tests.PlayMode
{
    /// <summary>Checks riding on the builder's player and the same physics walk used on foot.</summary>
    public sealed class TravelMountTests
    {
        private readonly Dictionary<string, (bool Exists, string Value)> savedProgress = new();
        private string originalProgress;
        private string heroKey;
        private bool heroExisted;
        private int originalHero;
        private GameObject player;
        private PlayerMount mount;
        private PlayerMovement movement;
        private PlayerHealth health;
        private Rigidbody2D body;
        private GameObject modal;

        [UnitySetUp]
        public IEnumerator BeginFreshLobby()
        {
            Assert.That(GamePreferences.IsAutomatedTestRun, Is.True);
            if (GameProgressManager.Instance == null)
                new GameObject("MountProgressProbe").AddComponent<GameProgressManager>();
            originalProgress = JsonUtility.ToJson(GameProgressManager.Instance);
            foreach (string suffix in new[] { "", ".Backup", ".Unreadable" })
            {
                string key = GamePreferences.Key("TopDownGame.Progress.v1") + suffix;
                savedProgress[key] = (PlayerPrefs.HasKey(key), PlayerPrefs.GetString(key, ""));
            }
            heroKey = GamePreferences.Key("TopDownGame.SelectedHero");
            heroExisted = PlayerPrefs.HasKey(heroKey);
            originalHero = PlayerPrefs.GetInt(heroKey);
            GameProgressManager.Instance.BeginNewGame(HeroCharacterId.ForestWarrior);
            GameProgressManager.Instance.CompleteTutorial();
            yield return SceneManager.LoadSceneAsync("Lobby");
            yield return null;

            player = GameObject.FindWithTag("Player");
            mount = player.GetComponent<PlayerMount>();
            movement = player.GetComponent<PlayerMovement>();
            health = player.GetComponent<PlayerHealth>();
            body = player.GetComponent<Rigidbody2D>();
            player.GetComponent<PlayerCombat>().SetAutoAttackEnabled(false);
            Assert.That(mount.HasMountSprite, Is.True);
        }

        [UnityTest]
        public IEnumerator PurchasePersistsButRiderStartsDismountedAfterReload()
        {
            Assert.That(mount.TryToggle(), Is.False, "A fresh campaign has no travel horse.");
            BuyMount();
            modal = new GameObject("MountModalProbe");
            GameplayState.EnterModal(modal);
            Assert.That(mount.TryToggle(), Is.False, "A modal consumes mount input.");
            GameplayState.ExitModal(modal);
            yield return null;

            Assert.That(mount.TryToggle(), Is.True);
            Assert.That(mount.IsMounted, Is.True);
            Assert.That(player.transform.Find("TravelHorse").GetComponent<SpriteRenderer>().sprite, Is.Not.Null);
            Assert.That(movement.VisualRenderer.forceRenderingOff, Is.True);

            GameProgressManager.Instance.LoadProgress();
            yield return SceneManager.LoadSceneAsync("Lobby");
            yield return null;
            PlayerMount reloaded = GameObject.FindWithTag("Player").GetComponent<PlayerMount>();
            Assert.That(GameProgressManager.Instance.OwnsTravelMount, Is.True);
            Assert.That(reloaded.IsMounted, Is.False);
            Assert.That(reloaded.TryToggle(), Is.True);
        }

        [UnityTest]
        public IEnumerator MountSpeedsUpNormalWalkAndKeepsSolidCollision()
        {
            BuyMount();
            Vector2 origin = new Vector2(1000f, 1000f);
            body.position = origin;
            body.transform.position = origin;
            Physics2D.SyncTransforms();
            Assert.That(movement.TrySetClickDestination(origin + Vector2.right * 8f), Is.True);
            for (int step = 0; step < 12; step++) yield return new WaitForFixedUpdate();
            float onFootSpeed = movement.CurrentVelocity.magnitude;
            Assert.That(onFootSpeed, Is.GreaterThan(0.1f));

            Assert.That(mount.TryToggle(), Is.True);
            for (int step = 0; step < 12; step++) yield return new WaitForFixedUpdate();
            Assert.That(movement.CurrentVelocity.magnitude / onFootSpeed, Is.EqualTo(1.25f).Within(0.035f));

            movement.CancelMovement();
            var wall = new GameObject("MountCollisionProbe", typeof(BoxCollider2D));
            wall.transform.position = body.position + Vector2.right * 1.3f;
            var obstacle = wall.GetComponent<BoxCollider2D>();
            obstacle.size = new Vector2(0.15f, 6f);
            Physics2D.SyncTransforms();
            float beforeWall = body.position.x;
            Vector2 stoppedAt = movement.MoveKinematically(Vector2.right * 3f);
            yield return new WaitForFixedUpdate();
            Collider2D bodyCollider = player.GetComponent<Collider2D>();
            Assert.That(bodyCollider.enabled, Is.True);
            Assert.That(stoppedAt.x, Is.GreaterThan(beforeWall + 0.1f));
            Assert.That(stoppedAt.x + bodyCollider.bounds.extents.x, Is.LessThanOrEqualTo(obstacle.bounds.min.x));
            Assert.That(health.TakeStatusDamage(10f), Is.GreaterThan(0f));
            Assert.That(mount.IsMounted, Is.False);
            Assert.That(mount.SpeedMultiplier, Is.EqualTo(1f));
            Assert.That(movement.VisualRenderer.forceRenderingOff, Is.False);
        }

        private void BuyMount()
        {
            PlayerStats stats = player.GetComponent<PlayerStats>();
            SkillInventory skills = player.GetComponent<SkillInventory>();
            int gold = stats.Gold;
            Assert.That(GameProgressManager.Instance.TryBuyTravelMount(stats, health, skills), Is.True);
            Assert.That(stats.Gold, Is.EqualTo(gold - LobbyServiceRules.MountPrice));
        }

        [UnityTearDown]
        public IEnumerator RestoreTestProgress()
        {
            if (modal != null) GameplayState.ExitModal(modal);
            Scene lobby = SceneManager.GetActiveScene();
            Scene clean = SceneManager.CreateScene("TravelMountCleanup");
            SceneManager.SetActiveScene(clean);
            yield return SceneManager.UnloadSceneAsync(lobby);

            if (originalProgress != null && GameProgressManager.Instance != null)
                JsonUtility.FromJsonOverwrite(originalProgress, GameProgressManager.Instance);
            foreach (var saved in savedProgress)
            {
                if (saved.Value.Exists) PlayerPrefs.SetString(saved.Key, saved.Value.Value);
                else PlayerPrefs.DeleteKey(saved.Key);
            }
            if (heroExisted) PlayerPrefs.SetInt(heroKey, originalHero);
            else if (!string.IsNullOrEmpty(heroKey)) PlayerPrefs.DeleteKey(heroKey);
            PlayerPrefs.Save();
        }
    }
}
