using System.Collections;
using System.IO;
using NUnit.Framework;
using TMPro;
using TopDownGame.Core;
using TopDownGame.Player;
using TopDownGame.Save;
using TopDownGame.Skills;
using TopDownGame.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TopDownGame.Tests.PlayMode
{
    /// <summary>Checks touch ownership, modal cleanup and the generated mobile UI against isolated progress.</summary>
    public sealed class MobileControlsTests
    {
        private const string SaveKey = "TopDownGame.Tests.Progress.v1";
        private string originalSave, originalState;
        private bool existed;
        private GameObject player;
        private MobileControls controls;
        private PlayerCombat combat;
        private PlayerMovement movement;
        private GameObject probe;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            Assert.That(GamePreferences.IsAutomatedTestRun, Is.True);
            if (GameProgressManager.Instance == null) new GameObject("MobileProgressProbe").AddComponent<GameProgressManager>();
            originalState = JsonUtility.ToJson(GameProgressManager.Instance);
            originalSave = PlayerPrefs.GetString(SaveKey, "");
            existed = PlayerPrefs.HasKey(SaveKey);
            GameProgressManager.Instance.BeginNewGame();
            GameProgressManager.Instance.CompleteTutorial();
            MobileInputState.PreviewInEditor = true;
            yield return SceneManager.LoadSceneAsync("Lobby");
            yield return null;
            yield return null;
            Bind();
        }

        private void Bind()
        {
            player = GameObject.FindWithTag("Player");
            combat = player.GetComponent<PlayerCombat>();
            movement = player.GetComponent<PlayerMovement>();
            combat.SetAutoAttackEnabled(false);
            controls = Object.FindAnyObjectByType<MobileControls>();
            Assert.That(controls != null && controls.IsReady, Is.True);
            EventSystem.current.SetSelectedGameObject(null);
        }

        private PointerEventData Pointer(int id, Transform target, Vector2 offset)
        {
            return new PointerEventData(EventSystem.current)
            {
                pointerId = id,
                position = RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(offset))
            };
        }

        [UnityTest]
        public IEnumerator SeparateFingersMoveAndHoldAttackWithoutReleasingEachOther()
        {
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            body.position = new Vector2(1000, 1000);
            body.transform.position = body.position;
            Physics2D.SyncTransforms();
            MobileJoystick joystick = Object.FindAnyObjectByType<MobileJoystick>();
            MobileAttackButton attack = Object.FindAnyObjectByType<MobileAttackButton>();
            PointerEventData left = Pointer(41, joystick.transform, new Vector2(100, 0));
            joystick.OnPointerDown(left);
            Vector2 start = body.position;
            yield return new WaitForSeconds(0.18f);
            Assert.That(body.position.x, Is.GreaterThan(start.x + 0.1f), "Touch intent must reach Rigidbody locomotion.");
            var right = Pointer(42, attack.transform, Vector2.zero);
            attack.OnPointerDown(right);
            yield return null;
            Assert.That(combat.IsAttacking, Is.True);
            attack.OnPointerUp(left);
            joystick.OnPointerUp(right);
            Assert.That(MobileInputState.AttackHeld, Is.True);
            Assert.That(MobileInputState.Movement.x, Is.GreaterThan(0.8f));
            attack.OnPointerUp(right);
            Assert.That(MobileInputState.AttackHeld, Is.False);
            Assert.That(joystick.IsHeld, Is.True);
            joystick.OnPointerUp(left);
            Assert.That(MobileInputState.Movement, Is.EqualTo(Vector2.zero));
        }

        [UnityTest]
        public IEnumerator PauseCancelsTouchesAndGuardsAllWorldCommandsUntilResume()
        {
            MobileJoystick joystick = Object.FindAnyObjectByType<MobileJoystick>();
            joystick.OnPointerDown(Pointer(5, joystick.transform, new Vector2(0, 100)));
            Object.FindAnyObjectByType<MobileAttackButton>().OnPointerDown(Pointer(6, controls.transform, Vector2.zero));
            controls.transform.Find("MobileSafeArea/TouchActions/Menu4").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(GameplayState.IsPaused, Is.True);
            Assert.That(MobileInputState.Movement, Is.EqualTo(Vector2.zero));
            Assert.That(MobileInputState.AttackHeld, Is.False);
            Assert.That(combat.TryAttackFromTouch(), Is.False);
            Assert.That(player.GetComponent<SkillManager>().TryCastFromTouch(0), Is.False);
            Assert.That(player.GetComponent<PlayerInteraction>().TryInteractFromTouch(), Is.False);
            Object.FindAnyObjectByType<PauseMenu>().Resume();
            yield return null;
            yield return null;
            Assert.That(GameplayState.IsInputBlocked, Is.False);
            Assert.That(joystick.IsHeld, Is.False);
            Assert.That(MobileInputState.Movement, Is.EqualTo(Vector2.zero));
        }

        [UnityTest]
        public IEnumerator SecondSkillUsesManaAndCooldownWithoutActivatingNearbyInteraction()
        {
            player.transform.position = new Vector3(1000, 1000);
            player.GetComponent<Rigidbody2D>().position = player.transform.position;
            probe = new GameObject("TouchInteractionProbe");
            probe.transform.position = player.transform.position + Vector3.right * 0.3f;
            probe.AddComponent<CircleCollider2D>().isTrigger = true;
            var target = probe.AddComponent<MobileInteractionProbe>();
            Physics2D.SyncTransforms();
            var manager = player.GetComponent<SkillManager>();
            foreach (SkillSlot slot in manager.Inventory.Slots)
                if (slot.skillId == "LightningStrike") slot.skillId = "";
            Assert.That(manager.Inventory.TryEquip("LightningStrike", 1), Is.True);
            manager.RefreshSkills();
            yield return null;
            float mana = player.GetComponent<PlayerStats>().CurrentMana;
            Assert.That(manager.TryCastFromTouch(1), Is.True);
            Assert.That(target.Count, Is.Zero);
            Assert.That(player.GetComponent<PlayerStats>().CurrentMana, Is.LessThan(mana));
            Assert.That(manager.GetCooldownRemaining(1), Is.GreaterThan(0));
            Assert.That(manager.TryCastFromTouch(1), Is.False);
            Assert.That(player.GetComponent<PlayerInteraction>().TryInteractFromTouch(), Is.True);
            Assert.That(target.Count, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator PurchasedPotionAndMountWorkFromTouchButtons()
        {
            var progress = GameProgressManager.Instance;
            var stats = player.GetComponent<PlayerStats>();
            var health = player.GetComponent<PlayerHealth>();
            var skills = player.GetComponent<SkillInventory>();
            var mount = player.GetComponent<PlayerMount>();
            Transform actions = controls.transform.Find("MobileSafeArea/TouchActions");
            var potionButton = actions.Find("UsePotion").GetComponent<Button>();
            var mountButton = actions.Find("ToggleMount").GetComponent<Button>();
            Assert.That(potionButton.gameObject.activeInHierarchy, Is.False);
            Assert.That(mountButton.gameObject.activeInHierarchy, Is.False);

            Assert.That(progress.TryBuyHealingPotion(stats, health, skills), Is.True);
            Assert.That(progress.TryBuyTravelMount(stats, health, skills), Is.True);
            health.LoadProgress(stats.MaxHealth * 0.5f);
            yield return null;
            Assert.That(potionButton.gameObject.activeInHierarchy && potionButton.interactable, Is.True);
            Assert.That(mountButton.gameObject.activeInHierarchy && mountButton.interactable, Is.True);

            potionButton.onClick.Invoke();
            mountButton.onClick.Invoke();
            Assert.That(progress.HealingPotions, Is.Zero);
            Assert.That(health.CurrentHealth, Is.EqualTo(stats.MaxHealth * 0.85f).Within(0.05f));
            Assert.That(mount.IsMounted, Is.True);
        }

        [UnityTest]
        public IEnumerator SelectedManaTonicUsesTheSharedTouchShortcut()
        {
            var progress = GameProgressManager.Instance;
            var stats = player.GetComponent<PlayerStats>();
            var health = player.GetComponent<PlayerHealth>();
            var skills = player.GetComponent<SkillInventory>();
            Button shortcut = controls.transform.Find("MobileSafeArea/TouchActions/UsePotion").GetComponent<Button>();

            Assert.That(progress.TryBuyHealingPotion(stats, health, skills), Is.True);
            Assert.That(progress.TryBuyLobbyGood(LobbyGoodId.ManaTonic, stats, health, skills), Is.True);
            Assert.That(progress.TrySelectQuickLobbyGood(LobbyGoodId.ManaTonic, stats, health, skills), Is.True);
            Assert.That(stats.SpendMana(stats.MaxMana * 0.70f), Is.True);
            yield return null;
            Assert.That(shortcut.gameObject.activeInHierarchy && shortcut.interactable, Is.True);
            float beforeUse = stats.CurrentMana;
            shortcut.onClick.Invoke();

            Assert.That(stats.CurrentMana, Is.EqualTo(beforeUse + stats.MaxMana * LobbyGoods.ManaTonicFraction).Within(0.05f));
            Assert.That(progress.GetLobbyGoodCount(LobbyGoodId.ManaTonic), Is.Zero);
            Assert.That(progress.HealingPotions, Is.EqualTo(1));
            Assert.That(ProgressSnapshot.TryDeserialize(progress.LocalSaveRevision, out var snapshot), Is.True);
            Assert.That(snapshot.quickLobbyGood, Is.EqualTo(LobbyGoodId.ManaTonic));
            Assert.That(snapshot.manaTonics, Is.Zero);
            Assert.That(snapshot.healingPotions, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator WardKeepsRemainingProtectionAcrossSceneLoadWithoutStacking()
        {
            var progress = GameProgressManager.Instance;
            var stats = player.GetComponent<PlayerStats>();
            var health = player.GetComponent<PlayerHealth>();
            var skills = player.GetComponent<SkillInventory>();
            Assert.That(progress.TryBuyLobbyGood(LobbyGoodId.WardCharm, stats, health, skills), Is.True);
            Assert.That(progress.TryBuyLobbyGood(LobbyGoodId.WardCharm, stats, health, skills), Is.True);
            Assert.That(progress.TryUseLobbyGood(LobbyGoodId.WardCharm, stats, health, skills), Is.True);
            Assert.That(progress.TryUseLobbyGood(LobbyGoodId.WardCharm, stats, health, skills), Is.False);
            Assert.That(progress.GetLobbyGoodCount(LobbyGoodId.WardCharm), Is.EqualTo(1));
            Assert.That(ProgressSnapshot.TryDeserialize(progress.LocalSaveRevision, out var snapshot), Is.True);
            Assert.That(snapshot.merchantWardSeconds, Is.GreaterThan(0f).And.LessThanOrEqualTo(LobbyGoods.WardSeconds));

            Assert.That(progress.LoadProgress(), Is.True);
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            yield return null;
            Bind();
            health = player.GetComponent<PlayerHealth>();
            Assert.That(health.MerchantWardRemaining, Is.GreaterThan(0f).And.LessThanOrEqualTo(LobbyGoods.WardSeconds));
            Assert.That(health.TakeStatusDamage(100f), Is.EqualTo(70f).Within(0.05f));
            Assert.That(progress.GetLobbyGoodCount(LobbyGoodId.WardCharm), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator HelpAndTutorialDescribeTouchControls()
        {
            MenuDialog dialog = Object.FindAnyObjectByType<MenuDialog>();
            dialog.ShowHelp();
            yield return null;
            var help = GameObject.Find("DialogWindow/Body").GetComponent<TMP_Text>();
            Assert.That(help.text, Does.Contain("Kéo cần bên trái"));
            Assert.That(help.text, Does.Not.Contain("WASD"));
            help.ForceMeshUpdate();
            Assert.That(help.isTextOverflowing, Is.False);

            GameObject.Find("ReplayTutorial").GetComponent<Button>().onClick.Invoke();
            yield return null;
            var keys = GameObject.Find("TutorialKeys/Keys").GetComponent<TMP_Text>();
            Assert.That(keys.text, Is.EqualTo("KÉO CẦN ẢO BÊN TRÁI"));
            Button next = GameObject.Find("NextTutorial").GetComponent<Button>();
            for (int step = 0; step < 6; step++)
            {
                Assert.That(dialog.IsOpen, Is.True);
                foreach (string name in new[] { "TutorialBody", "TutorialHint" })
                {
                    TMP_Text label = GameObject.Find(name).GetComponent<TMP_Text>();
                    label.ForceMeshUpdate();
                    Assert.That(label.isTextOverflowing, Is.False, label.text);
                }
                next.onClick.Invoke();
                yield return null;
            }
            Assert.That(dialog.IsOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator ClosingPhoneMenusDoesNotRestoreDesktopShortcuts()
        {
            Transform actionRoot = controls.transform.Find("MobileSafeArea/TouchActions");
            var inventory = Object.FindAnyObjectByType<InventoryUI>();
            var skills = Object.FindAnyObjectByType<SkillEquipmentUI>();
            var potential = Object.FindAnyObjectByType<PotentialUpgradeUI>();
            var enhancement = Object.FindAnyObjectByType<EquipmentEnhancementUI>();
            actionRoot.Find("Menu0").GetComponent<Button>().onClick.Invoke();
            inventory.Close();
            yield return null;
            actionRoot.Find("Menu1").GetComponent<Button>().onClick.Invoke();
            skills.Close();
            yield return null;
            actionRoot.Find("Menu2").GetComponent<Button>().onClick.Invoke();
            potential.Close();
            yield return null;
            actionRoot.Find("Menu3").GetComponent<Button>().onClick.Invoke();
            enhancement.Close();
            yield return null;

            foreach (string name in new[] { "InventoryLauncher", "SkillLauncher", "PotentialLauncher", "ForgeLauncher" })
                Assert.That(controls.transform.Find(name).gameObject.activeSelf, Is.False, name);
        }

        [UnityTest]
        public IEnumerator TouchHeroPickerPreviewsFourHeroesBeforeApplyingTheSelection()
        {
            var hero = player.GetComponent<ThanhGiongHeroController>();
            var skills = player.GetComponent<SkillManager>();
            GameObject.Find("PickLobbyHero").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(Object.FindAnyObjectByType<HeroSelectionUI>().IsOpen, Is.True);

            foreach (HeroCharacterId choice in new[] { HeroCharacterId.ThanhGiong, HeroCharacterId.SonTinh,
                HeroCharacterId.AnDuongVuong, HeroCharacterId.ForestWarrior })
            {
                HeroCharacterId active = hero.CurrentHero;
                GameObject.Find($"Select{choice}Card").GetComponent<Button>().onClick.Invoke();
                Assert.That(hero.CurrentHero, Is.EqualTo(active), "A preview must not immediately switch hero.");
                Assert.That(GameObject.Find("HeroPortrait").GetComponent<Image>().sprite, Is.Not.Null, choice.ToString());
                Button confirm = GameObject.Find("ConfirmHeroButton").GetComponent<Button>();
                Assert.That(confirm.interactable, Is.True);
                confirm.onClick.Invoke();
                Assert.That(hero.CurrentHero, Is.EqualTo(choice));
                if (choice != HeroCharacterId.ForestWarrior)
                    Assert.That(skills.GetSkillData(0), Is.SameAs(hero.GetHeroSkillData(choice, 0)));
            }
        }

        [UnityTest]
        public IEnumerator CombatPauseSavesAndOpensTheAccountCreationScreen()
        {
            GameProgressManager progress = GameProgressManager.Instance;
            progress.SetCurrentMap("Map01");
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            pause.Toggle();
            GameObject.Find("PauseOnlineButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));
            Assert.That(progress.HasSavedGame, Is.True);
            Assert.That(progress.CurrentMap, Is.EqualTo("Map01"));
            Assert.That(Object.FindAnyObjectByType<OnlineLobbyUI>().IsOpen, Is.True);
            Assert.That(GameObject.Find("OnlineRegister").GetComponent<Button>().interactable, Is.True);
        }

        [UnityTest]
        public IEnumerator LandscapeHudFitsAndRendersInLobbyAndCombat()
        {
            Directory.CreateDirectory("Assets/Screenshots");
            foreach (string scene in new[] { "Lobby", "Map01" })
            {
                if (SceneManager.GetActiveScene().name != scene)
                {
                    yield return SceneManager.LoadSceneAsync(scene);
                    yield return null;
                    yield return null;
                    Bind();
                }
                Canvas canvas = controls.GetComponent<Canvas>();
                Camera camera = Camera.main;
                RenderMode mode = canvas.renderMode;
                Camera oldCamera = canvas.worldCamera;
                int oldSorting = canvas.sortingOrder;
                try
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 1;
                    // Match overlay ordering while rendering the canvas through the capture camera.
                    canvas.sortingOrder = 30000;
                    foreach (Vector2Int size in new[] { new Vector2Int(1440, 1080), new Vector2Int(1920, 1080), new Vector2Int(2400, 1080) })
                    {
                        var target = new RenderTexture(size.x, size.y, 24);
                        var image = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
                        RenderTexture old = RenderTexture.active;
                        try
                        {
                            camera.targetTexture = target;
                            yield return null;
                            yield return null;
                            Canvas.ForceUpdateCanvases();
                            var corners = new Vector3[4];
                            var buttons = controls.transform.Find("MobileSafeArea").GetComponentsInChildren<Button>();
                            var map = canvas.GetComponent<MiniMapController>().Panel;
                            Rect mapBounds = CanvasBounds(map, canvas.transform, corners);
                            foreach (Button button in buttons)
                            {
                                Rect buttonBounds = CanvasBounds((RectTransform)button.transform, canvas.transform, corners);
                                foreach (Vector3 corner in corners)
                                    Assert.That(((RectTransform)canvas.transform).rect.Contains(canvas.transform.InverseTransformPoint(corner)), Is.True, button.name);
                                Assert.That(buttonBounds.Overlaps(mapBounds), Is.False, button.name + " overlaps the minimap");
                                if (button.name.StartsWith("Menu", System.StringComparison.Ordinal))
                                {
                                    TMP_Text label = button.GetComponentInChildren<TMP_Text>();
                                    label.ForceMeshUpdate();
                                    Assert.That(label.isTextOverflowing, Is.False, label.text);
                                }
                            }
                            Assert.That(canvas.transform.Find("CharacterDrawer")?.gameObject.activeInHierarchy ?? false, Is.False);
                            Assert.That(GameObject.Find("TopLeftPauseButton"), Is.Null);
                            camera.Render();
                            RenderTexture.active = target;
                            image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
                            image.Apply();
                            File.WriteAllBytes("Assets/Screenshots/Android_" + scene + "_" + size.x + "x" + size.y + "_Verified.png", image.EncodeToPNG());
                        }
                        finally
                        {
                            camera.targetTexture = null;
                            RenderTexture.active = old;
                            target.Release();
                            Object.Destroy(target);
                            Object.Destroy(image);
                        }
                    }
                }
                finally { canvas.renderMode = mode; canvas.worldCamera = oldCamera; canvas.sortingOrder = oldSorting; camera.targetTexture = null; }
            }
        }

        private static Rect CanvasBounds(RectTransform rect, Transform canvas, Vector3[] corners)
        {
            rect.GetWorldCorners(corners);
            Vector3 lower = canvas.InverseTransformPoint(corners[0]);
            Vector3 upper = canvas.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            MobileInputState.Clear();
            MobileInputState.PreviewInEditor = false;
            if (probe != null) Object.Destroy(probe);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            if (originalState != null && GameProgressManager.Instance != null) JsonUtility.FromJsonOverwrite(originalState, GameProgressManager.Instance);
            if (existed) PlayerPrefs.SetString(SaveKey, originalSave); else PlayerPrefs.DeleteKey(SaveKey);
        }
    }

    public sealed class MobileInteractionProbe : MonoBehaviour, IInteractable
    {
        public int Count { get; private set; }
        public bool CanInteract => true;
        public string InteractionPrompt => "Tương tác thử";
        public void Interact(PlayerInteraction player) => Count++;
    }
}
