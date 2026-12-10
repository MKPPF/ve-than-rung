using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TopDownGame.Core;
using TopDownGame.Equipment;
using TopDownGame.Maps;
using TopDownGame.Player;
using TopDownGame.Save;
using TopDownGame.Skills;
using TopDownGame.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TopDownGame.Tests.PlayMode
{
    /// <summary>Verifies generated stations and commits through the same buttons used in the Lobby.</summary>
    public sealed class LobbyServicesFlowTests
    {
        private const string SaveKey = "TopDownGame.Tests.Progress.v1";
        private readonly Dictionary<string, string> previous = new Dictionary<string, string>();
        private int? previousHero;
        private string previousManager;
        private GameProgressManager progress;
        private PlayerStats stats;
        private PlayerHealth health;
        private PlayerInteraction interaction;
        private LobbyServicesUI services;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Assert.That(GamePreferences.IsAutomatedTestRun, Is.True);
            previous.Clear();
            foreach (string suffix in new[] { "", ".Backup", ".Unreadable" })
            {
                string key = SaveKey + suffix;
                previous[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            }
            string heroKey = GamePreferences.Key("TopDownGame.SelectedHero");
            previousHero = PlayerPrefs.HasKey(heroKey) ? PlayerPrefs.GetInt(heroKey) : null;
            progress = GameProgressManager.Instance;
            previousManager = JsonUtility.ToJson(progress);
            progress.BeginNewGame();
            progress.CompleteTutorial();
            yield return SceneManager.LoadSceneAsync("Lobby");
            yield return null;
            GameObject player = GameObject.FindWithTag("Player");
            stats = player.GetComponent<PlayerStats>();
            health = player.GetComponent<PlayerHealth>();
            interaction = player.GetComponent<PlayerInteraction>();
            services = Object.FindAnyObjectByType<LobbyServicesUI>();
        }

        [UnityTest]
        public IEnumerator PotionShopBuysUsesAndSavesOnlyWhenNeeded()
        {
            GameObject shop = GameObject.Find("PotionMerchant");
            var station = shop.GetComponent<LobbyServiceStation>();
            Assert.That(station.InteractionPrompt, Does.Contain("Lisa"));
            Assert.That(shop.GetComponent<LobbyMerchantActivity>().HasActionFrames, Is.True);
            Assert.That(shop.transform.Find("Appearance").GetComponent<SpriteRenderer>().sprite.texture.name,
                Is.EqualTo("LisaMerchantPosesV1"));
            interaction.transform.position = shop.transform.position + Vector3.right * 5f;
            Physics2D.SyncTransforms();
            station.Interact(interaction);
            Assert.That(services.IsOpen, Is.False);

            MovePlayerTo(shop.transform.position + new Vector3(0.9f, -0.65f));
            yield return null;
            CaptureEvidence("Lisa_DungTaiQuay");
            Assert.That(interaction.TryInteractFromTouch(), Is.True);
            Assert.That(services.IsOpen, Is.True);
            Assert.That(GameObject.Find("LisaPortrait").GetComponent<Image>().sprite.texture.name,
                Is.EqualTo("LisaMerchant"));
            Assert.That(GameplayState.IsInputBlocked, Is.True);
            Assert.That(Button("UseLisaGood").interactable, Is.False);
            int balance = stats.Gold;
            Button("BuyLisaGood").onClick.Invoke();
            Button("BuyLisaGood").onClick.Invoke();
            Assert.That(stats.Gold, Is.EqualTo(balance - LobbyServiceRules.PotionPrice));
            Assert.That(progress.HealingPotions, Is.EqualTo(1));
            Assert.That(ProgressSnapshot.TryDeserialize(progress.LocalSaveRevision, out ProgressSnapshot snapshot), Is.True);
            Assert.That(snapshot.healingPotions, Is.EqualTo(1));

            health.LoadProgress(stats.MaxHealth * 0.50f);
            yield return null;
            Button("UseLisaGood").onClick.Invoke();
            Assert.That(health.CurrentHealth, Is.EqualTo(stats.MaxHealth * 0.85f).Within(0.05f));
            Assert.That(progress.HealingPotions, Is.Zero);
            CaptureEvidence("Lisa_SauKhiDungThuoc");
            services.Close();
            Assert.That(GameplayState.IsInputBlocked, Is.False);
        }

        [UnityTest]
        public IEnumerator LisaSellsFourGoodsAndKeepsTheSelectedShortcut()
        {
            OpenStation(GameObject.Find("PotionMerchant"));
            int balance = stats.Gold;
            foreach (var good in LobbyGoods.Catalog)
            {
                if (good.IsMaterial) continue;
                Button row = Button("LisaGood" + good.Id);
                Sprite icon = row.transform.Find("ItemIcon").GetComponent<Image>().sprite;
                Assert.That(icon.name, Is.EqualTo("Good" + good.Id));
                row.onClick.Invoke();
                Button("BuyLisaGood").onClick.Invoke();
                balance -= good.Price;
                Assert.That(stats.Gold, Is.EqualTo(balance));
                Assert.That(progress.GetLobbyGoodCount(good.Id), Is.EqualTo(1));
                yield return null;
            }

            Button("LisaGoodManaTonic").onClick.Invoke();
            Button("AssignLisaGood").onClick.Invoke();
            Assert.That(progress.QuickLobbyGood, Is.EqualTo(LobbyGoodId.ManaTonic));
            yield return null;
            CaptureEvidence("Lisa_GianHangBonMon");
            services.Close();
            Assert.That(progress.LoadProgress(), Is.True);
            Assert.That(progress.QuickLobbyGood, Is.EqualTo(LobbyGoodId.ManaTonic));
            foreach (var good in LobbyGoods.Catalog)
                Assert.That(progress.GetLobbyGoodCount(good.Id), Is.EqualTo(good.IsMaterial ? 0 : 1));
        }

        [UnityTest]
        public IEnumerator LisaSellsAndRefinesMaterialsWithoutChangingTheQuickSlot()
        {
            OpenStation(GameObject.Find("PotionMerchant"));
            Button("LisaMaterials").onClick.Invoke();
            Assert.That(GameObject.Find("AssignLisaGood"), Is.Null);
            SpriteRenderer[] worldSprites = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            foreach (var good in LobbyGoods.Catalog)
            {
                if (!good.IsMaterial) continue;
                Button row = Button("LisaGood" + good.Id);
                Sprite icon = row.transform.Find("ItemIcon").GetComponent<Image>().sprite;
                Assert.That(icon.name, Is.EqualTo("Good" + good.Id));
                Assert.That(System.Array.Exists(worldSprites, renderer => renderer.sprite == icon), Is.False,
                    $"{good.Id} is displayed outside Lisa's shop panel.");
                row.onClick.Invoke();
                Button("BuyLisaGood").onClick.Invoke();
                Assert.That(progress.GetLobbyGoodCount(good.Id), Is.EqualTo(1));
                yield return null;
            }
            Button("LisaGoodCrystalOre").onClick.Invoke();
            CaptureEvidence("Lisa_NguyenLieuPhaLe");
            Button("UseLisaGood").onClick.Invoke();
            Button("UseLisaGood").onClick.Invoke();
            Assert.That(progress.HunterEssence, Is.EqualTo(5));
            Assert.That(progress.GetLobbyGoodCount(LobbyGoodId.CrystalOre), Is.Zero);
            Assert.That(progress.GetLobbyGoodCount(LobbyGoodId.CopperOre), Is.EqualTo(1));
            services.Close();
            Assert.That(progress.LoadProgress(), Is.True);
            Assert.That(progress.GetLobbyGoodCount(LobbyGoodId.Amethyst), Is.EqualTo(1));
            Assert.That(progress.HunterEssence, Is.EqualTo(5));
            Assert.That(progress.QuickLobbyGood, Is.EqualTo(LobbyGoodId.HealingPotion));

            yield return null;
            OpenStation(GameObject.Find("PotionMerchant"));
            Button("LisaGoodAmethyst").onClick.Invoke();
            Button("UseLisaGood").onClick.Invoke();
            services.Close();
            var equipment = stats.GetComponent<EquipmentInventory>();
            EquipmentData weapon = System.Array.Find(equipment.Catalog,
                item => item != null && item.Slot == EquipmentSlot.Weapon && item.Price <= stats.Gold);
            Assert.That(weapon, Is.Not.Null);
            Assert.That(equipment.TryBuyAndEquip(weapon, out _), Is.True);
            Assert.That(equipment.TryEnhanceEquipped(EquipmentSlot.Weapon, out _), Is.True);
            Assert.That(equipment.GetEnhancementLevel(weapon), Is.EqualTo(1));
            Assert.That(progress.HunterEssence, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator CustomersYieldThenCompleteTwoShoppingLoopsWithoutCrossingSolidProps()
        {
            var crystalBuyer = GameObject.Find("Khách mua pha lê").GetComponent<LobbyShopCustomer>();
            var rationBuyer = GameObject.Find("Khách mua lương khô").GetComponent<LobbyShopCustomer>();
            var crystalWalker = crystalBuyer.GetComponent<LobbyVisitor>();
            var rationWalker = rationBuyer.GetComponent<LobbyVisitor>();
            Transform stall = GameObject.Find("PotionMerchant").transform;
            Assert.That(stall.Find("LisaMineralCounter"), Is.Null);
            Assert.That(stall.Find("CounterFootprint"), Is.Null);
            Assert.That(stall.Find("LisaTradeChest"), Is.Null);
            Assert.That(stall.Find("LisaPotionSample"), Is.Null);
            Assert.That(stall.Find("LisaRationsSample"), Is.Null);
            Vector2 firstPosition = crystalBuyer.transform.position;
            MovePlayerTo(firstPosition + new Vector2(-0.843f, 0.538f) * 0.70f);
            yield return new WaitForSeconds(0.90f);
            Assert.That(Vector2.Distance(firstPosition, crystalBuyer.transform.position), Is.LessThan(0.12f));
            MovePlayerTo(new Vector2(-1.30f, -1.80f));

            bool crystalBrowse = false, rationBrowse = false, captured = false;
            string save = progress.LocalSaveRevision;
            var filter = new ContactFilter2D { useTriggers = false };
            var contacts = new Collider2D[8];
            float originalTimeScale = Time.timeScale;
            float deadline = Time.time + 40f;
            Vector2 priorPosition = crystalBuyer.transform.position;
            float priorTime = Time.time;
            try
            {
                Time.timeScale = 4f;
                while (Time.time < deadline && (crystalBuyer.CompletedPurchases < 2 || rationBuyer.CompletedPurchases < 2))
                {
                    crystalBrowse |= crystalBuyer.IsBrowsing;
                    rationBrowse |= rationBuyer.IsBrowsing;
                    if (!captured && crystalBuyer.IsCheckingOut)
                    {
                        Assert.That(GameObject.Find("ShopperMerchandise"), Is.Null);
                        CaptureEvidence("Lisa_QuayGon", worldCenter: new Vector2(-6.2f, 0.9f));
                        captured = true;
                    }
                    Vector2 currentPosition = crystalBuyer.transform.position;
                    Assert.That(Vector2.Distance(priorPosition, currentPosition),
                        Is.LessThanOrEqualTo(0.92f * (Time.time - priorTime) + 0.07f));
                    Assert.That(Vector2.Distance(currentPosition, rationBuyer.transform.position), Is.GreaterThan(0.35f));
                    Assert.That(Physics2D.OverlapCircle(currentPosition, 0.10f, filter, contacts), Is.Zero);
                    Assert.That(Physics2D.OverlapCircle(rationBuyer.transform.position, 0.10f, filter, contacts), Is.Zero);
                    priorPosition = currentPosition;
                    priorTime = Time.time;
                    yield return null;
                }

                var movement = interaction.GetComponent<PlayerMovement>();
                Vector2 approach = new Vector2(-7.45f, -0.36f);
                Assert.That(movement.TrySetClickDestination(approach), Is.True);
                float arrivalDeadline = Time.time + 6f;
                while (movement.IsFollowingClickPath && Time.time < arrivalDeadline) yield return null;
                Assert.That(Vector2.Distance(approach, interaction.transform.position), Is.LessThan(0.22f));
                Assert.That(interaction.TryInteractFromTouch(), Is.True);
                Assert.That(services.IsOpen && !services.ShowingRewardWheel, Is.True);
                services.Close();
            }
            finally { Time.timeScale = originalTimeScale; }
            Assert.That(crystalBrowse && rationBrowse, Is.True);
            Assert.That(captured, Is.True, "The crystal shopper must reach the checkout stop.");
            Assert.That(crystalBuyer.CompletedPurchases, Is.GreaterThanOrEqualTo(2));
            Assert.That(rationBuyer.CompletedPurchases, Is.GreaterThanOrEqualTo(2));
            Assert.That(crystalWalker.DistanceTravelled, Is.GreaterThan(7f));
            Assert.That(rationWalker.DistanceTravelled, Is.GreaterThan(7f));
            Assert.That(progress.LocalSaveRevision, Is.EqualTo(save));
        }

        [UnityTest]
        public IEnumerator WheelCommitsOnceBeforeAnimationAndReportsPrize()
        {
            int before = stats.Gold;
            OpenStation(GameObject.Find("PotionMerchant"));
            Button("LisaWheelTab").onClick.Invoke();
            Assert.That(services.ShowingRewardWheel, Is.True);
            var spin = Button("SpinRewardWheel");
            spin.onClick.Invoke();
            spin.onClick.Invoke();
            Assert.That(services.IsSpinning, Is.True);
            int index = services.LastPrizeIndex;
            Assert.That(index, Is.InRange(0, LobbyServiceRules.WheelPrizes.Count - 1));
            var prize = LobbyServiceRules.WheelPrizes[index];
            Assert.That(stats.Gold, Is.EqualTo(before - LobbyServiceRules.WheelPrice + prize.Gold));
            Assert.That(ProgressSnapshot.TryDeserialize(progress.LocalSaveRevision, out ProgressSnapshot snapshot), Is.True);
            Assert.That(snapshot.gold, Is.EqualTo(stats.Gold));
            Assert.That(snapshot.healingPotions, Is.EqualTo(prize.GivesPotion ? 1 : 0));
            string savedRevision = progress.LocalSaveRevision;
            Button("LisaShopTab").onClick.Invoke();
            Assert.That(services.IsOpen && !services.ShowingRewardWheel && GameplayState.IsInputBlocked, Is.True);
            spin.onClick.Invoke();
            Assert.That(progress.LocalSaveRevision, Is.EqualTo(savedRevision));
            yield return null;
            Button("LisaWheelTab").onClick.Invoke();
            Assert.That(services.IsSpinning, Is.False);
            Assert.That(GameObject.Find("WheelSpark0"), Is.Null);
            Assert.That(ProgressSnapshot.TryDeserialize(progress.LocalSaveRevision, out ProgressSnapshot reopened), Is.True);
            Assert.That(reopened.gold, Is.EqualTo(snapshot.gold));
            Assert.That(reopened.healingPotions, Is.EqualTo(snapshot.healingPotions));
            spin = Button("SpinRewardWheel");
            spin.onClick.Invoke();
            Assert.That(services.IsSpinning, Is.True);
            float deadline = Time.realtimeSinceStartup + 4f;
            while (services.IsSpinning && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(services.IsSpinning, Is.False);
            index = services.LastPrizeIndex;
            float weightBefore = 0f;
            for (int i = 0; i < index; i++) weightBefore += LobbyServiceRules.WheelPrizes[i].Weight;
            float expectedAngle = (weightBefore + LobbyServiceRules.WheelPrizes[index].Weight * 0.5f) * 3.6f;
            Transform wheel = GameObject.Find("WheelRotor").transform;
            Assert.That(Mathf.DeltaAngle(wheel.localEulerAngles.z, expectedAngle), Is.EqualTo(0f).Within(0.01f));
            Assert.That(GameObject.Find("ServiceStatus").GetComponent<TMPro.TMP_Text>().text,
                Does.Contain(LobbyServiceRules.WheelPrizes[index].Label));
            Assert.That(GameObject.Find("WheelSpark0"), Is.Not.Null);
            CaptureEvidence("Lisa_VongQuayNhanThuong", wheel, index);
            services.Close();
            yield return null;
            OpenStation(GameObject.Find("RewardWheel"));
            Assert.That(services.ShowingRewardWheel, Is.True);
        }

        [UnityTest]
        public IEnumerator StableSellsOneMountAndKeepsOwnershipAfterReload()
        {
            OpenStation(GameObject.Find("MountStable"));
            int before = stats.Gold;
            Button buy = Button("BuyTravelMount");
            buy.onClick.Invoke();
            buy.onClick.Invoke();
            Assert.That(buy.interactable, Is.False);
            Assert.That(progress.OwnsTravelMount, Is.True);
            Assert.That(stats.Gold, Is.EqualTo(before - LobbyServiceRules.MountPrice));
            Assert.That(ProgressSnapshot.TryDeserialize(progress.LocalSaveRevision, out ProgressSnapshot snapshot), Is.True);
            Assert.That(snapshot.ownsTravelMount, Is.True);
            CaptureEvidence("TramNgua_DaSoHuu");
            services.Close();
            progress.LoadProgress();
            yield return SceneManager.LoadSceneAsync("Lobby");
            Assert.That(progress.OwnsTravelMount, Is.True);
            Assert.That(GameObject.FindWithTag("Player").GetComponent<PlayerMount>().TryToggle(), Is.True);
        }

        private void CaptureEvidence(string name, Transform wheel = null, int winningSector = -1, Vector2? worldCenter = null)
        {
#if UNITY_EDITOR
            const int width = 1280, height = 800;
            Camera camera = Camera.main;
            Canvas canvas = services.GetComponent<Canvas>();
            Camera oldCanvasCamera = canvas.worldCamera;
            RenderMode oldMode = canvas.renderMode;
            float oldDistance = canvas.planeDistance;
            int oldSorting = canvas.sortingOrder;
            bool oldCanvasEnabled = canvas.enabled;
            RenderTexture oldTarget = camera.targetTexture;
            RenderTexture oldActive = RenderTexture.active;
            Vector3 oldPosition = camera.transform.position;
            float oldSize = camera.orthographicSize;
            var target = new RenderTexture(width, height, 24);
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                if (worldCenter.HasValue)
                {
                    camera.transform.position = new Vector3(worldCenter.Value.x, worldCenter.Value.y, oldPosition.z);
                    camera.orthographicSize = 2.8f;
                    canvas.enabled = false;
                }
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                canvas.sortingOrder = 30000;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                if (wheel != null)
                {
                    var swatch = wheel.Find("SectorFill" + winningSector).GetComponent<Image>().color;
                    Vector3 sample = camera.WorldToScreenPoint(wheel.position + wheel.parent.TransformVector(Vector3.up * 80f));
                    Color actual = image.GetPixel(Mathf.RoundToInt(sample.x), Mathf.RoundToInt(sample.y));
                    Assert.That(Vector3.Distance(new Vector3(actual.r, actual.g, actual.b),
                        new Vector3(swatch.r, swatch.g, swatch.b)), Is.LessThan(0.13f),
                        "The rendered wheel must show the winning sector under the pointer.");
                }
                Directory.CreateDirectory("Assets/Screenshots");
                File.WriteAllBytes("Assets/Screenshots/" + name + ".png", image.EncodeToPNG());
            }
            finally
            {
                canvas.renderMode = oldMode;
                canvas.worldCamera = oldCanvasCamera;
                canvas.planeDistance = oldDistance;
                canvas.sortingOrder = oldSorting;
                canvas.enabled = oldCanvasEnabled;
                camera.targetTexture = oldTarget;
                camera.transform.position = oldPosition;
                camera.orthographicSize = oldSize;
                RenderTexture.active = oldActive;
                target.Release();
                Object.Destroy(target);
                Object.Destroy(image);
            }
#endif
        }

        private void OpenStation(GameObject station)
        {
            MovePlayerTo(station.transform.position);
            station.GetComponent<LobbyServiceStation>().Interact(interaction);
            Assert.That(services.IsOpen, Is.True, station.name);
        }

        private void MovePlayerTo(Vector3 position)
        {
            Rigidbody2D body = interaction.GetComponent<Rigidbody2D>();
            body.position = position;
            interaction.transform.position = position;
            Physics2D.SyncTransforms();
        }

        private static Button Button(string name) => GameObject.Find(name).GetComponent<Button>();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            services?.Close();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            foreach (var record in previous)
            {
                if (record.Value == null) PlayerPrefs.DeleteKey(record.Key);
                else PlayerPrefs.SetString(record.Key, record.Value);
            }
            string heroKey = GamePreferences.Key("TopDownGame.SelectedHero");
            if (previousHero.HasValue) PlayerPrefs.SetInt(heroKey, previousHero.Value);
            else PlayerPrefs.DeleteKey(heroKey);
            JsonUtility.FromJsonOverwrite(previousManager, progress);
            PlayerPrefs.Save();
        }
    }
}
