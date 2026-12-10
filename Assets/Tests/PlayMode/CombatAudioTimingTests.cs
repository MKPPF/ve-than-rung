using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TopDownGame.Audio;
using TopDownGame.Enemies;
using TopDownGame.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TopDownGame.Tests.PlayMode
{
    /// <summary>Checks that ordinary attacks dispatch their authored audio on release and physical contact.</summary>
    public sealed class CombatAudioTimingTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly Vector2 Origin = new Vector2(4200, -4200);
        private Scene previousScene, probeScene;

        [SetUp]
        public void SetUp()
        {
            previousScene = SceneManager.GetActiveScene();
            probeScene = SceneManager.CreateScene("Combat Audio Probe");
            SceneManager.SetActiveScene(probeScene);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SceneManager.SetActiveScene(previousScene);
            yield return SceneManager.UnloadSceneAsync(probeScene);
        }

        [Test]
        public void BronzeBoltSoundsOnceAtAcceptedContact()
        {
            GameObject owner = new GameObject("Audio Bolt Owner");
            owner.transform.position = Origin;

            GameObject target = new GameObject("Audio Bolt Target");
            target.transform.position = Origin + Vector2.right * 2f;
            var probe = target.AddComponent<ShotTargetProbe>();
            target.AddComponent<BoxCollider2D>();
            Physics2D.SyncTransforms();

            var spawn = typeof(PlayerShot).GetMethod("SpawnBronzeBolt", BindingFlags.Static | BindingFlags.NonPublic);
            spawn.Invoke(null, new object[]
            {
                owner, Vector2.right, 0.5f / Time.fixedDeltaTime, 4f, 5f, 0f, false,
                (LayerMask)(1 << target.layer), Color.white, 0f, false, null
            });
            var shot = probeScene.GetRootGameObjects().Single(item => item.name == "PlayerShot")
                .GetComponent<PlayerShot>();
            var step = typeof(PlayerShot).GetMethod("FixedUpdate", Instance);

            step.Invoke(shot, null);
            Assert.That(probe.Hits, Is.Zero);
            Assert.That(CountCue("Player_BoltImpact"), Is.Zero,
                "A projectile flight cannot play its contact cue.");

            for (int i = 0; i < 3 && probe.Hits == 0; i++)
                step.Invoke(shot, null);

            Assert.That(probe.Hits, Is.EqualTo(1));
            Assert.That(CountCue("Player_BoltImpact"), Is.EqualTo(1));
        }

        [Test]
        public void ArcherVolleySoundsOnceAfterWindup()
        {
            GameObject target = new GameObject("Audio Archer Target");
            target.transform.position = Origin + Vector2.right * 4f;
            GameObject owner = new GameObject("Audio Archer");
            owner.transform.position = Origin;
            var archer = owner.AddComponent<ForestArcherEnemy>();
            typeof(EnemyBase).GetProperty("Target", Instance).SetValue(archer, target.transform);
            Physics2D.SyncTransforms();
            var attack = (IEnumerator)typeof(ForestArcherEnemy)
                .GetMethod("AttackRoutine", Instance).Invoke(archer, null);

            Assert.That(attack.MoveNext(), Is.True);
            Assert.That(attack.Current, Is.TypeOf<WaitForSeconds>());
            Assert.That(CountCue("Enemy_ArrowRelease"), Is.Zero, "Drawing the bow is silent.");

            Assert.That(attack.MoveNext(), Is.True);
            Assert.That(archer.LeafVolleyCasts, Is.EqualTo(1));
            Assert.That(CountCue("Enemy_ArrowRelease"), Is.EqualTo(1),
                "One nocked volley cannot play a separate bow sound for each arrow.");
        }

        private static int CountCue(string name)
        {
            return GameAudioManager.EnsureExists().GetComponentsInChildren<AudioSource>()
                .Count(source => source.clip != null && source.clip.name == name &&
                    Vector2.Distance(source.transform.position, Origin) < 4f);
        }
    }
}
