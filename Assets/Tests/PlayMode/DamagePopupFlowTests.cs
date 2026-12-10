using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using TopDownGame.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TopDownGame.Tests.PlayMode
{
    /// <summary>Protects reuse, critical styling and automatic scene cleanup for authored popups.</summary>
    public sealed class DamagePopupFlowTests
    {
        private Scene previousScene;
        private Scene probeScene;
        private float previousTimeScale;

        [SetUp]
        public void SetUp()
        {
            previousScene = SceneManager.GetActiveScene();
            previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            probeScene = SceneManager.CreateScene("Damage Popup Probe");
            SceneManager.SetActiveScene(probeScene);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = previousTimeScale;
            if (probeScene.IsValid() && probeScene.isLoaded)
            {
                SceneManager.SetActiveScene(previousScene);
                yield return SceneManager.UnloadSceneAsync(probeScene);
            }
        }

        [UnityTest]
        public IEnumerator ExpiredPopupsReuseTheirTemplateAndUnloadWithTheirScene()
        {
            DamagePopup template = CreateTemplate("Damage Popup Template");
            DamagePopup alternate = CreateTemplate("Alternate Popup Template");
            DamagePopup.Spawn(Vector3.zero, 10f, false, null);
            Assert.That(FindPool(), Is.Null);

            DamagePopup.Spawn(Vector3.zero, 8.2f, true, template);
            GameObject pool = FindPool();
            Assert.That(pool, Is.Not.Null);
            DamagePopup first = pool.GetComponentInChildren<DamagePopup>();
            Assert.That(first, Is.Not.Null);
            TMP_Text label = first.GetComponent<TMP_Text>();
            Assert.That(label.text, Is.EqualTo("9"));
            Assert.That(label.color, Is.EqualTo(new Color(1f, 0.75f, 0.1f)));
            Assert.That(label.fontSize, Is.EqualTo(5f));

            float deadline = Time.realtimeSinceStartup + 4f;
            while (first.gameObject.activeSelf && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(first.gameObject.activeSelf, Is.False);
            Assert.That(first.transform.position.y, Is.GreaterThan(0f));
            Assert.That(label.color.a, Is.Zero);

            DamagePopup.Spawn(Vector3.left, 14f, false, alternate);
            Assert.That(pool.transform.childCount, Is.EqualTo(2));
            Assert.That(first.gameObject.activeSelf, Is.False);

            Vector3 nextPosition = Vector3.right * 2f;
            DamagePopup.Spawn(nextPosition, 4.1f, false, template);
            Assert.That(first.gameObject.activeSelf, Is.True);
            Assert.That(pool.transform.childCount, Is.EqualTo(2));
            Assert.That(first.transform.position, Is.EqualTo(nextPosition));
            Assert.That(label.text, Is.EqualTo("5"));
            Assert.That(label.color, Is.EqualTo(Color.white));
            Assert.That(label.fontSize, Is.EqualTo(4f));

            SceneManager.SetActiveScene(previousScene);
            yield return SceneManager.UnloadSceneAsync(probeScene);
            Assert.That(first == null, Is.True);
            Assert.That(pool == null, Is.True);
        }

        private GameObject FindPool() => probeScene.GetRootGameObjects()
            .SingleOrDefault(root => root.name == "DamagePopupPool");

        private static DamagePopup CreateTemplate(string name)
        {
            GameObject template = new GameObject(name);
            template.SetActive(false);
            template.AddComponent<TextMeshPro>();
            return template.AddComponent<DamagePopup>();
        }
    }
}
