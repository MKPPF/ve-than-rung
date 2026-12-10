using System.Collections;
using TMPro;
using TopDownGame.Core;
using TopDownGame.Player;
using TopDownGame.Save;
using TopDownGame.Skills;
using UnityEngine;
using UnityEngine.UI;

namespace TopDownGame.UI
{
    /// <summary>Adapts generated gameplay canvases for landscape phones while keeping each existing controller responsible for its own screen.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(500)]
    public sealed class MobileControls : MonoBehaviour
    {
        private RectTransform safeRoot;
        private GameObject actions;
        private MobileJoystick joystick;
        private MobileAttackButton attack;
        private PlayerHealth health;
        private PlayerStats stats;
        private PlayerInteraction interaction;
        private PlayerMovement movement;
        private PlayerCombat combat;
        private PlayerDodge dodge;
        private PlayerMount mount;
        private PlayerPotion potion;
        private Button potionButton, mountButton;
        private TMP_Text potionLabel, mountLabel;
        private SkillManager skills;
        private Button interactButton;
        private TMP_Text dodgeLabel, autoLabel, pickupLabel;
        private readonly TMP_Text[] skillNames = new TMP_Text[4];
        private readonly TMP_Text[] skillStates = new TMP_Text[4];
        private readonly Image[] skillIcons = new Image[4];
        private readonly Button[] skillButtons = new Button[4];
        private static readonly string[] DesktopOnly =
            { "InventoryLauncher", "SkillLauncher", "PotentialLauncher", "ForgeLauncher", "DodgeCard", "CharacterDrawer", "AutomationControls" };
        public bool IsReady => safeRoot != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ConfigureDevice()
        {
            if (!Application.isMobilePlatform) return;
            Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Application.targetFrameRate = 60;
        }

        private IEnumerator Start()
        {
            if (!MobileInputState.Enabled) yield break;
            // Other HUD controllers create their panels in Start.
            yield return null;
            GameObject player = GameObject.FindWithTag("Player");
            if (player == null) yield break;
            health = player.GetComponent<PlayerHealth>();
            stats = player.GetComponent<PlayerStats>();
            interaction = player.GetComponent<PlayerInteraction>();
            movement = player.GetComponent<PlayerMovement>();
            combat = player.GetComponent<PlayerCombat>();
            dodge = player.GetComponent<PlayerDodge>();
            mount = player.GetComponent<PlayerMount>();
            potion = player.GetComponent<PlayerPotion>();
            skills = player.GetComponent<SkillManager>();
            safeRoot = FantasyEquipmentUI.Rect(transform, "MobileSafeArea", 0, 0, 0, 0);
            safeRoot.anchorMin = Vector2.zero;
            safeRoot.anchorMax = Vector2.one;
            safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
            MobileSafeArea.Fit(safeRoot);
            RectTransform actionRect = FantasyEquipmentUI.Rect(safeRoot, "TouchActions", 0, 0, 0, 0);
            actionRect.anchorMin = Vector2.zero;
            actionRect.anchorMax = Vector2.one;
            actionRect.offsetMin = actionRect.offsetMax = Vector2.zero;
            actions = actionRect.gameObject;
            BuildJoystick(actionRect);
            BuildActions(actionRect);
            BuildToolbar(actionRect);
            foreach (string name in DesktopOnly)
                if (transform.Find(name) is Transform desktop) desktop.gameObject.SetActive(false);
        }

        private void BuildJoystick(Transform parent)
        {
            Image pad = FantasyEquipmentUI.Box(parent, "Joystick", 0, 0, 238, 238, new Color(0.08f, 0.12f, 0.16f, 0.68f));
            Place(pad.rectTransform, Vector2.zero, new Vector2(152, 156), new Vector2(238, 238));
            pad.sprite = RuntimeSpriteFactory.CircleSprite;
            pad.raycastTarget = true;
            Image thumb = FantasyEquipmentUI.Box(pad.transform, "Thumb", 0, 0, 94, 94, new Color(0.9f, 0.77f, 0.52f, 0.9f));
            thumb.sprite = RuntimeSpriteFactory.CircleSprite;
            Place(thumb.rectTransform, Vector2.one * 0.5f, Vector2.zero, new Vector2(94, 94));
            joystick = pad.gameObject.AddComponent<MobileJoystick>();
            joystick.Configure(thumb.rectTransform);
        }

        private void BuildActions(Transform parent)
        {
            Transform attackFace = FantasyEquipmentUI.Frame(parent, "Attack", 0, 0, 132, 132, new Color(0.5f, 0.25f, 0.12f, 0.9f));
            Place((RectTransform)attackFace, new Vector2(1, 0), new Vector2(-92, 104), new Vector2(132, 132));
            attackFace.GetComponent<Image>().raycastTarget = true;
            FantasyEquipmentUI.Text(attackFace, "Label", "ĐÁNH", 6, 18, 120, 96, 30, Color.white, TextAlignmentOptions.Center);
            attack = attackFace.gameObject.AddComponent<MobileAttackButton>();
            Button evade = TouchButton(parent, "Dodge", "NÉ", new Vector2(-232, 86), new Vector2(112, 96), () => dodge.TryDodge(movement.ReadInputDirection()));
            dodgeLabel = evade.GetComponentInChildren<TMP_Text>();
            potionButton = TouchButton(parent, "UsePotion", "THUỐC HP", new Vector2(-536, 192),
                new Vector2(144, 72), () => potion?.TryUse());
            potionLabel = potionButton.GetComponentInChildren<TMP_Text>();
            mountButton = TouchButton(parent, "ToggleMount", "LÊN NGỰA", new Vector2(-382, 192),
                new Vector2(144, 72), () => mount?.TryToggle());
            mountLabel = mountButton.GetComponentInChildren<TMP_Text>();
            interactButton = TouchButton(parent, "Interact", "TƯƠNG TÁC", new Vector2(-382, 86), new Vector2(164, 96), () => interaction.TryInteractFromTouch());
            for (int i = 0; i < 4; i++)
            {
                int slot = i;
                Button button = TouchButton(parent, "Skill" + i, "", new Vector2(-92 - i % 2 * 140, 234 + i / 2 * 122), new Vector2(120, 112), () => skills.TryCastFromTouch(slot));
                skillButtons[i] = button;
                button.transform.Find("Label").gameObject.SetActive(false);
                skillIcons[i] = FantasyEquipmentUI.Icon(button.transform, "Icon", null, 39, 6, 42, 42);
                skillNames[i] = FantasyEquipmentUI.Text(button.transform, "Name", "", 5, 47, 110, 42, 17, Color.white, TextAlignmentOptions.Center);
                skillStates[i] = FantasyEquipmentUI.Text(button.transform, "State", "", 4, 88, 112, 20, 16, FantasyEquipmentUI.Green, TextAlignmentOptions.Center);
            }
        }

        private void BuildToolbar(Transform parent)
        {
            Canvas canvas = GetComponent<Canvas>();
            Transform hud = transform.Find("HUD");
            string[] labels = { "TÚI ĐỒ", "KỸ NĂNG", "TIỀM NĂNG", "NÂNG ĐỒ", "TẠM DỪNG" };
            for (int i = 0; i < 5; i++)
            {
                int index = i;
                Button button = FantasyEquipmentUI.Button(parent, "Menu" + i, labels[i], 0, 0, 130, 56, () =>
                {
                    ReleaseInput();
                    if (index == 0) hud.GetComponent<InventoryUI>().Open();
                    else if (index == 1) hud.GetComponent<SkillEquipmentUI>().Open();
                    else if (index == 2) hud.GetComponent<PotentialUpgradeUI>().Open();
                    else if (index == 3) hud.GetComponent<EquipmentEnhancementUI>().Open();
                    else canvas.GetComponentInChildren<PauseMenu>().Toggle();
                });
                Place((RectTransform)button.transform, new Vector2(0.5f, 1), new Vector2((i - 2) * 138, -50), new Vector2(130, 56));
                TMP_Text label = button.GetComponentInChildren<TMP_Text>();
                label.textWrappingMode = TextWrappingModes.NoWrap;
                EquipmentPanelLayout.StyleText(label, 21);
                button.navigation = new Navigation { mode = Navigation.Mode.None };
            }
            Button auto = FantasyEquipmentUI.Button(parent, "AutoAttack", "", 0, 0, 178, 46, () => combat.SetAutoAttackEnabled(!combat.AutoAttackEnabled, true));
            Place((RectTransform)auto.transform, new Vector2(0.5f, 1), new Vector2(-96, -110), new Vector2(178, 46));
            autoLabel = auto.GetComponentInChildren<TMP_Text>();
            autoLabel.fontSize = 22;
            Button pickup = FantasyEquipmentUI.Button(parent, "AutoPickup", "", 0, 0, 178, 46, () => PlayerAutomationState.SetAutoPickupEnabled(!PlayerAutomationState.AutoPickupEnabled));
            Place((RectTransform)pickup.transform, new Vector2(0.5f, 1), new Vector2(96, -110), new Vector2(178, 46));
            pickupLabel = pickup.GetComponentInChildren<TMP_Text>();
            pickupLabel.fontSize = 22;
        }

        private static Button TouchButton(Transform parent, string name, string label, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            Button button = FantasyEquipmentUI.Button(parent, name, label, 0, 0, size.x, size.y, action);
            Place((RectTransform)button.transform, new Vector2(1, 0), position, size);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.GetComponentInChildren<TMP_Text>().fontSize = 25;
            return button;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = Vector2.one * 0.5f;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private void LateUpdate()
        {
            if (safeRoot == null || health == null) return;
            MobileSafeArea.Fit(safeRoot);
            bool available = health.IsAlive && !GameplayState.IsInputBlocked && !GameplayState.ModalClosedThisFrame && Time.timeScale > 0f;
            // Hitstop freezes the clock briefly; keep the original finger contact through that interval.
            if (!GameplayState.IsHitstopActive && actions.activeSelf != available)
            {
                actions.SetActive(available);
                if (!available) ReleaseInput();
            }
            interactButton.interactable = interaction.HasTarget;
            GameProgressManager progress = GameProgressManager.Instance;
            LobbyGoodId quickGood = progress?.QuickLobbyGood ?? LobbyGoodId.HealingPotion;
            int quickStock = progress?.GetLobbyGoodCount(quickGood) ?? 0;
            bool showPotion = potion != null && quickStock > 0;
            potionButton.gameObject.SetActive(showPotion);
            if (showPotion)
            {
                string shortName = quickGood switch
                {
                    LobbyGoodId.ManaTonic => "MANA",
                    LobbyGoodId.TravelRation => "LƯƠNG KHÔ",
                    LobbyGoodId.WardCharm => "BÙA",
                    _ => "THUỐC HP"
                };
                potionLabel.text = shortName + " · " + quickStock;
                potionButton.interactable = progress.CanUseLobbyGood(quickGood, stats, health);
            }
            bool showMount = mount != null && progress?.OwnsTravelMount == true;
            mountButton.gameObject.SetActive(showMount);
            if (showMount)
            {
                mountLabel.text = mount.IsMounted ? "XUỐNG NGỰA" : "LÊN NGỰA";
                mountButton.interactable = mount.IsMounted || mount.CanMount;
            }
            dodgeLabel.text = dodge.CooldownRemaining > 0 ? "NÉ\n" + dodge.CooldownRemaining.ToString("0.0") + "s" : "NÉ";
            autoLabel.text = "Tự đánh: " + (combat.AutoAttackEnabled ? "BẬT" : "TẮT");
            pickupLabel.text = "Tự nhặt: " + (PlayerAutomationState.AutoPickupEnabled ? "BẬT" : "TẮT");
            for (int i = 0; i < 4; i++)
            {
                SkillData data = skills.GetSkillData(i);
                skillButtons[i].interactable = data != null;
                skillNames[i].text = data != null ? data.DisplayName : "Ô trống";
                skillIcons[i].sprite = data != null ? data.Icon : null;
                skillIcons[i].enabled = data != null && data.Icon != null;
                float remaining = skills.GetCooldownRemaining(i);
                bool lowMana = data != null && stats.CurrentMana < data.ManaCost;
                skillStates[i].text = data == null ? "Chưa trang bị" : remaining > 0 ? remaining.ToString("0.0") + "s" : lowMana ? "Thiếu mana" : "Sẵn sàng";
                skillStates[i].color = remaining > 0 || lowMana ? FantasyEquipmentUI.Gold : FantasyEquipmentUI.Green;
            }
        }

        private void ReleaseInput() { joystick?.Release(); attack?.Release(); MobileInputState.Clear(); }
        private void OnApplicationFocus(bool focused) { if (!focused) ReleaseInput(); }
        private void OnApplicationPause(bool paused) { if (paused) ReleaseInput(); }
        private void OnDisable() => ReleaseInput();
        private void OnDestroy() { ReleaseInput(); if (safeRoot != null) Destroy(safeRoot.gameObject); }
    }
}
