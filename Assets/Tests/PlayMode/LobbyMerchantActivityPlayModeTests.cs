using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TMPro;
using TopDownGame.Core;
using TopDownGame.Maps;
using TopDownGame.Save;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TopDownGame.Tests.PlayMode
{
    /// <summary>Checks the authored merchant props and speech in the generated lobby.</summary>
    public sealed class LobbyMerchantActivityPlayModeTests
    {
        private readonly Dictionary<string, string> saves = new Dictionary<string, string>();
        private GameProgressManager progress;
        private string progressFields;
        private int? savedHero;
        private LobbyMerchantActivity modalOwner;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Assert.That(GamePreferences.IsAutomatedTestRun, Is.True);
            foreach (string suffix in new[] { "", ".Backup", ".Unreadable" })
            {
                string key = GamePreferences.Key("TopDownGame.Progress.v1") + suffix;
                saves[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            }
            string heroKey = GamePreferences.Key("TopDownGame.SelectedHero");
            savedHero = PlayerPrefs.HasKey(heroKey) ? PlayerPrefs.GetInt(heroKey) : null;
            progress = GameProgressManager.Instance;
            progressFields = JsonUtility.ToJson(progress);
            progress.BeginNewGame();
            progress.CompleteTutorial();
            yield return SceneManager.LoadSceneAsync("Lobby");
            yield return null;
        }

        [UnityTest]
        public IEnumerator MerchantsMoveAndCallNearbyButGoQuietDuringMenus()
        {
            GameObject lisa = GameObject.Find("PotionMerchant");
            GameObject smith = GameObject.Find("WeaponMerchant");
            Assert.That(lisa, Is.Not.Null);
            Assert.That(smith, Is.Not.Null);
            var lisaActivity = lisa.GetComponent<LobbyMerchantActivity>();
            var smithActivity = smith.GetComponent<LobbyMerchantActivity>();
            Assert.That(lisaActivity, Is.Not.Null);
            Assert.That(smithActivity, Is.Not.Null);
            var floor = GameObject.Find("Environment/Floor").GetComponent<SpriteRenderer>();
            Material floorMaterial = floor.sharedMaterial;
            Assert.That(GameObject.Find("Environment/ForgeCleanPlate"), Is.Not.Null);
            SpriteRenderer lisaPose = lisa.transform.Find("Appearance").GetComponent<SpriteRenderer>();
            SpriteRenderer smithPose = smith.transform.Find("Appearance").GetComponent<SpriteRenderer>();
            Vector3 lisaFeet = lisaPose.transform.position;
            Vector3 smithFeet = smithPose.transform.position;
            Vector3 lisaScale = lisaPose.transform.lossyScale;
            Vector3 smithScale = smithPose.transform.lossyScale;
            Transform anvil = smith.transform.Find("ForgeAnvil");
            Assert.That(anvil, Is.Not.Null);
            Assert.That(lisaActivity.HasActionFrames && smithActivity.HasActionFrames, Is.True);
            var lisaSpeech = lisa.transform.Find("MerchantSpeech").GetComponent<CanvasGroup>();
            var smithSpeech = smith.transform.Find("MerchantSpeech").GetComponent<CanvasGroup>();
            Vector3 center = (lisa.transform.position + smith.transform.position) * 0.5f;
            MovePlayer(center + Vector3.down * 0.35f);

            float deadline = Time.realtimeSinceStartup + 7f;
            var lisaFrames = new HashSet<Sprite>();
            var smithFrames = new HashSet<Sprite>();
            int bursts = 0;
            bool sparksWereVisible = false;
            bool capturedSparks = false;
            Transform contact = anvil.Find("HammerContact");
            Assert.That(contact, Is.Not.Null);
            Transform sparkRoot = contact.Find("ForgeSparks");
            SpriteRenderer[] sparks = System.Array.FindAll(sparkRoot.GetComponentsInChildren<SpriteRenderer>(),
                renderer => renderer.name == "ForgeSpark");
            while (Time.realtimeSinceStartup < deadline)
            {
                if (lisaFrames.Add(lisaPose.sprite) && lisaPose.sprite.name.EndsWith("_3"))
                    CaptureMerchants(lisaFeet, "Lisa_HienLoThuoc", 1.35f);
                if (smithFrames.Add(smithPose.sprite) && smithPose.sprite.name.EndsWith("_1"))
                    CaptureMerchants(smithFeet, "ThoRen_KeoThep_GioBua", 1.35f);
                bool sparksVisible = System.Array.Exists(sparks, spark => spark.enabled);
                if (sparksVisible && !sparksWereVisible)
                {
                    Assert.That(smithPose.sprite.name, Does.EndWith("_3"));
                    Assert.That(sparkRoot.position, Is.EqualTo(contact.position));
                    bursts++;
                }
                if (!capturedSparks && smithPose.sprite.name.EndsWith("_3") &&
                    System.Array.Exists(sparks, spark => spark.enabled && spark.transform.localPosition.sqrMagnitude > 0.025f))
                {
                    capturedSparks = true;
                    CaptureMerchants(smithFeet, "ThoRen_KeoThep_TiaLua", 1.35f);
                }
                sparksWereVisible = sparksVisible;
                Assert.That(lisaPose.transform.position, Is.EqualTo(lisaFeet));
                Assert.That(smithPose.transform.position, Is.EqualTo(smithFeet));
                Assert.That(lisaPose.transform.lossyScale, Is.EqualTo(lisaScale));
                Assert.That(smithPose.transform.lossyScale, Is.EqualTo(smithScale));
                Assert.That(floor.sharedMaterial, Is.SameAs(floorMaterial));
                if (lisaFrames.Count == 4 && smithFrames.Count == 4 && bursts == 2 && capturedSparks &&
                    lisaSpeech.alpha > 0.95f && smithSpeech.alpha > 0.95f) break;
                yield return null;
            }
            Assert.That(lisaFrames.Count, Is.EqualTo(4));
            Assert.That(smithFrames.Count, Is.EqualTo(4));
            Assert.That(bursts, Is.EqualTo(2), "Both hammer contacts must produce their own burst.");
            Assert.That(capturedSparks, Is.True, "Sparks must travel away from the anvil during contact.");
            Assert.That(lisaSpeech.alpha, Is.GreaterThan(0.95f));
            Assert.That(smithSpeech.alpha, Is.GreaterThan(0.95f));
            TMP_Text lisaCall = lisa.transform.Find("MerchantSpeech").GetComponentInChildren<TMP_Text>();
            string firstCall = lisaCall.text;
            CaptureMerchants(center, "Sanh_QuayDangLamViec", 3.25f);

            modalOwner = lisaActivity;
            GameplayState.EnterModal(modalOwner);
            yield return null;
            yield return null;
            Assert.That(lisaActivity.IsSpeaking || smithActivity.IsSpeaking, Is.False);
            float phase = smithActivity.AnimationTime;
            Sprite held = lisaPose.sprite;
            yield return null;
            Assert.That(smithActivity.AnimationTime, Is.EqualTo(phase));
            Assert.That(lisaPose.sprite, Is.SameAs(held));
            GameplayState.ExitModal(modalOwner);
            modalOwner = null;
            MovePlayer(center + Vector3.down * 5f);
            yield return null;
            Assert.That(lisaActivity.IsSpeaking || smithActivity.IsSpeaking, Is.False);
            MovePlayer(center + Vector3.down * 0.35f);
            yield return null;
            yield return null;
            Assert.That(lisaCall.text, Is.Not.EqualTo(firstCall));
        }

        private static void MovePlayer(Vector3 position)
        {
            GameObject player = GameObject.FindWithTag("Player");
            player.GetComponent<Rigidbody2D>().position = position;
            player.transform.position = position;
            Physics2D.SyncTransforms();
        }

        private static void CaptureMerchants(Vector3 center, string name, float size)
        {
#if UNITY_EDITOR
            Camera camera = Camera.main;
            Vector3 previousPosition = camera.transform.position;
            float previousSize = camera.orthographicSize;
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            var target = new RenderTexture(1280, 800, 24);
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                camera.transform.position = new Vector3(center.x, center.y + 0.55f, previousPosition.z);
                camera.orthographicSize = size;
                camera.targetTexture = target;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                Directory.CreateDirectory("Assets/Screenshots");
                File.WriteAllBytes("Assets/Screenshots/" + name + ".png", image.EncodeToPNG());
            }
            finally
            {
                camera.transform.position = previousPosition;
                camera.orthographicSize = previousSize;
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                target.Release();
                Object.Destroy(target);
                Object.Destroy(image);
            }
#endif
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (modalOwner != null) GameplayState.ExitModal(modalOwner);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            foreach (var record in saves)
            {
                if (record.Value == null) PlayerPrefs.DeleteKey(record.Key);
                else PlayerPrefs.SetString(record.Key, record.Value);
            }
            string heroKey = GamePreferences.Key("TopDownGame.SelectedHero");
            if (savedHero.HasValue) PlayerPrefs.SetInt(heroKey, savedHero.Value);
            else PlayerPrefs.DeleteKey(heroKey);
            if (progress != null && progressFields != null) JsonUtility.FromJsonOverwrite(progressFields, progress);
            PlayerPrefs.Save();
        }
    }
}
