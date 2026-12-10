using System.Collections;
using TMPro;
using TopDownGame.Maps;
using TopDownGame.Core;
using TopDownGame.Enemies.Bosses;
using TopDownGame.Enemies;
using TopDownGame.Enemies.Progression;
using TopDownGame.Equipment;
using TopDownGame.Player;
using TopDownGame.Save;
using TopDownGame.Skills;
using UnityEngine;
using UnityEngine.UI;

namespace TopDownGame.UI
{
    /// <summary>Keeps combat resources and actionable skill states readable without covering the encounter space.</summary>
    public sealed class GameplayHUD : MonoBehaviour
    {
        [SerializeField] private Slider healthBar;
        [SerializeField] private Slider manaBar;
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private TMP_Text mapText;
        [SerializeField] private TMP_Text enemyCountText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private Slider experienceBar;
        [SerializeField] private TMP_Text levelUpText;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private TMP_Text[] skillTexts = new TMP_Text[4];
        [SerializeField] private Image[] skillBoxes = new Image[4];
        [SerializeField] private Image[] skillIconImages = new Image[4];
        [SerializeField] private Image[] skillCooldownFills = new Image[4];
        [SerializeField] private Slider bossBar;
        [SerializeField] private TMP_Text bossText;
        [SerializeField] private TMP_Text huntNoticeText;

        internal const float CompactStatusWidth = 360;
        internal const float CompactStatusHeight = 160;
        private const float CompactSkillHeight = 174;
        private const float SkillBottomMargin = 16;

        private Canvas canvas;
        private MiniMapController minimap;
        private RectTransform playerStatus, skillStrip, interactionHint;
        private PlayerHealth health;
        private PlayerStats stats;
        private PlayerInteraction interaction;

        private SkillManager skills;
        private EnemyHealth bossHealth;
        private Coroutine levelUpRoutine;
        private Coroutine huntNoticeRoutine;
        private float nextRewardGroup;
        private long recentExperience, recentGold, recentEssence;
        private EquipmentData recentLoot;
        private int recentLootCount;

        private float nextHuntHudRefresh;
        private float targetMana, targetMaxMana, displayedMana;
        private bool hasDisplayedMana;
        private TMP_Text healthValue, manaValue, recommendation;
        private readonly TMP_Text[] skillNames = new TMP_Text[4];
        private readonly TMP_Text[] skillStates = new TMP_Text[4];
        private GameObject displayRoot;
        private GameObject promptBackdrop;

        private static readonly string[] SkillKeyLabels = { "Q", "E", "R", "F" };

        private void Start()
        {
            PlayerAutomationUI.Ensure(gameObject);
            HeroSelectionUI.Ensure(GetComponentInParent<Canvas>());
            if (GetComponent<PotentialUpgradeUI>() == null)
            {
                gameObject.AddComponent<PotentialUpgradeUI>();
            }
            if (GetComponent<EquipmentEnhancementUI>() == null)
            {
                gameObject.AddComponent<EquipmentEnhancementUI>();
            }

            HuntRewardEvents.RewardGranted += ShowHuntReward;
            HuntRewardEvents.EliteSpawned += ShowEliteSpawned;
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                health = player.GetComponent<PlayerHealth>();
                stats = player.GetComponent<PlayerStats>();
                interaction = player.GetComponent<PlayerInteraction>();

                skills = player.GetComponent<SkillManager>();
                health.HealthChanged += SetHealth;
                stats.ManaChanged += SetMana;
                stats.GoldChanged += SetGold;
                stats.ProgressionChanged += SetProgression;
                stats.LevelChanged += ShowLevelUp;
            }

            EnsureLabels();

            DisableDisplayRaycasts();
            SetHealth(health != null ? health.CurrentHealth : 100f,
                stats != null ? stats.MaxHealth : 100f);
            SetMana(stats != null ? stats.CurrentMana : 100f,
                stats != null ? stats.MaxMana : 100f);
            SetGold(stats != null ? stats.Gold : 0);
            if (GameProgressManager.Instance != null)
            {
                GameProgressManager.Instance.HunterEssenceChanged += SetHunterEssence;
            }
            SetProgression(stats != null ? stats.Level : 1,
                stats != null ? stats.Experience : 0,
                stats != null ? stats.ExperienceToNextLevel : 100);

            ForestGuardianBoss boss = FindAnyObjectByType<ForestGuardianBoss>();
            if (boss != null)
            {
                bossHealth = boss.GetComponent<EnemyHealth>();
                bossHealth.HealthChanged += SetBossHealth;
                SetBossHealth(bossHealth.CurrentHealth, bossHealth.MaxHealth);
                if (bossText != null) bossText.transform.parent.gameObject.SetActive(true);
                if (bossBar != null) bossBar.gameObject.SetActive(true);
            }
            else
            {
                if (bossText != null) bossText.transform.parent.gameObject.SetActive(false);
                if (bossBar != null) bossBar.gameObject.SetActive(false);
            }
        }

        private void Update()
        {


            if (MapManager.Instance != null && Time.unscaledTime >= nextHuntHudRefresh)
            {
                nextHuntHudRefresh = Time.unscaledTime + 0.2f;
                int active = MapManager.Instance.RemainingEnemies;
                int target = MapManager.Instance.TargetEnemyCount;
                MapData data = MapManager.Instance.Data;
                string population = "Quái " + active + " / " + target;
                int nextMin = MapManager.Instance.NextRequiredLevel;
                string goal = nextMin <= 0 ? "" : stats != null && stats.Level >= nextMin
                    ? "  •  Cổng đã mở" : "  •  Cổng cấp " + nextMin;
                string area = data != null ? "Đề nghị " + data.RecommendedLevelLabel.Replace("Lv. ", "") + goal : "";
                if (minimap != null) minimap.SetCombatStatus(area, population);
                if (mapText != null) mapText.text = data != null ? data.DisplayName : gameObject.scene.name;
                if (recommendation != null) recommendation.text = area;
                if (enemyCountText != null) enemyCountText.text = population;
            }

            promptText.text = interaction != null ? interaction.CurrentPrompt : string.Empty;
            if (promptBackdrop != null) promptBackdrop.SetActive(!string.IsNullOrWhiteSpace(promptText.text));

            UpdateSmoothManaBar();

            if (skills != null && skills.Inventory != null)
            {
                EnsureSkillLabelsResolved();
                for (int i = 0; i < 4 && i < skillTexts.Length; i++)
                {
                    float remaining = skills.GetCooldownRemaining(i);
                    float duration = skills.GetCooldownDuration(i);
                    SkillData data = skills.GetSkillData(i);

                    if (skillTexts[i] != null)
                    {
                        skillTexts[i].text = SkillKeyLabels[i];
                    }

                    if (skillNames != null && i < skillNames.Length && skillNames[i] != null)
                    {
                        skillNames[i].text = data != null ? data.DisplayName : "Ô trống";
                    }

                    bool dead = health != null && !health.IsAlive;
                    bool insufficientMana = data != null && stats != null && stats.CurrentMana < data.ManaCost;

                    if (skillStates != null && i < skillStates.Length && skillStates[i] != null)
                    {
                        skillStates[i].text = data == null ? "K: TRANG BỊ" : dead ? "ĐÃ GỤC" : remaining > 0f ?
                            "HỒI " + remaining.ToString("0.0") + " s" : insufficientMana ? "THIẾU MANA" : "SẴN SÀNG";
                        skillStates[i].color = data == null ? FantasyEquipmentUI.Muted : dead ? new Color(1f,0.65f,0.56f) :
                            remaining > 0f ? FantasyEquipmentUI.Gold : insufficientMana ? new Color(1f,0.65f,0.56f) : FantasyEquipmentUI.Green;
                    }

                    if (skillIconImages != null && i < skillIconImages.Length &&
                        skillIconImages[i] != null)
                    {
                        Sprite icon = data != null ? data.Icon : null;
                        if (skillIconImages[i].sprite != icon)
                        {
                            skillIconImages[i].sprite = icon;
                        }

                        skillIconImages[i].enabled = icon != null;
                    }

                    // Cập nhật radial cooldown fill
                    if (skillCooldownFills != null && i < skillCooldownFills.Length &&
                        skillCooldownFills[i] != null)
                    {
                        skillCooldownFills[i].fillAmount = duration > 0f
                            ? Mathf.Clamp01(remaining / duration)
                            : 0f;
                    }

                    // Cập nhật màu border theo skill color
                    if (skillBoxes != null && i < skillBoxes.Length && skillBoxes[i] != null)
                    {
                        if (data != null)
                        {
                            Color c = data.EffectColor;
                            skillBoxes[i].color = Color.Lerp(FantasyEquipmentUI.Edge, c, 0.45f);
                        }
                        else
                        {
                            skillBoxes[i].color = new Color(0.25f, 0.32f, 0.55f, 1f);
                        }
                    }
                }
            }
        }

        private void SetHealth(float current, float maximum)
        {
            if (healthBar != null)
            {
                healthBar.maxValue = maximum;
                healthBar.value = current;
                if (healthValue == null)
                {
                    healthValue = healthBar.transform.Find("Value")?.GetComponent<TMP_Text>();
                }
            }
            if (healthValue != null) healthValue.text = "MÁU  " + Mathf.CeilToInt(current).ToString("N0") + " / " + Mathf.CeilToInt(maximum).ToString("N0");
        }

        private void SetMana(float current, float maximum)
        {
            targetMana = current;
            targetMaxMana = maximum;
            if (!hasDisplayedMana || Time.timeScale <= 0f)
            {
                displayedMana = current;
                hasDisplayedMana = true;
                RenderManaBar(displayedMana, targetMaxMana);
            }
        }

        private void UpdateSmoothManaBar()
        {
            if (!hasDisplayedMana || Time.timeScale <= 0f || Mathf.Approximately(displayedMana, targetMana))
            {
                return;
            }

            float rate = displayedMana > targetMana
                ? (stats != null ? stats.EffectiveManaDrainRate : PlayerStats.DefaultManaDrainRate)
                : (stats != null ? stats.EffectiveManaRegeneration : PlayerStats.DefaultManaRegeneration);
            displayedMana = Mathf.MoveTowards(displayedMana, targetMana, rate * Time.deltaTime);
            RenderManaBar(displayedMana, targetMaxMana);
        }

        private void RenderManaBar(float current, float maximum)
        {
            if (manaBar != null)
            {
                manaBar.maxValue = maximum;
                manaBar.value = current;
                if (manaValue == null)
                {
                    manaValue = manaBar.transform.Find("Value")?.GetComponent<TMP_Text>();
                }
            }
            if (manaValue != null) manaValue.text = "MANA  " + Mathf.FloorToInt(current).ToString("N0") + " / " + Mathf.FloorToInt(maximum).ToString("N0");
        }

        private void SetGold(int amount)
        {
            if (goldText != null)
            {
                int essence = GameProgressManager.Instance != null
                    ? GameProgressManager.Instance.HunterEssence
                    : 0;
                goldText.text = amount.ToString("N0") + " vàng   •   " + essence.ToString("N0") + " tinh hoa";
            }
        }

        private void SetHunterEssence(int amount)
        {
            SetGold(stats != null ? stats.Gold : 0);
        }

        private void SetProgression(int level, int currentExperience, int requiredExperience)
        {
            if (levelText != null)
            {
                levelText.text = "Cấp " + level + "   •   XP " + currentExperience.ToString("N0") +
                    " / " + requiredExperience.ToString("N0");
            }

            if (experienceBar != null)
            {
                experienceBar.maxValue = Mathf.Max(1, requiredExperience);
                experienceBar.value = currentExperience;
            }
        }

        private void ShowLevelUp(int newLevel)
        {
            if (levelUpText == null)
            {
                return;
            }

            if (levelUpRoutine != null)
            {
                StopCoroutine(levelUpRoutine);
            }

            levelUpRoutine = StartCoroutine(LevelUpRoutine(newLevel));
        }

        private void ShowHuntReward(HuntRewardNotice notice)
        {
            if (Time.unscaledTime > nextRewardGroup)
            {
                recentExperience = recentGold = recentEssence = 0;
                recentLoot = null;
                recentLootCount = 0;
            }
            nextRewardGroup = Time.unscaledTime + 0.75f;
            recentExperience += notice.Experience;
            recentGold += notice.Gold;
            recentEssence += notice.HunterEssence;
            if (notice.Loot != null)
            {
                recentLoot = notice.Loot;
                recentLootCount++;
            }

            string message = recentExperience > 0 ? "+" + recentExperience.ToString("N0") + " XP" : "";
            if (recentGold > 0)
                message += (message.Length == 0 ? "" : "   ") + "+" + recentGold.ToString("N0") + " vàng";
            if (message.Length == 0) message = "Đã nhặt chiến lợi phẩm";
            Color color = new Color(0.72f, 1f, 0.62f);
            if (recentLoot != null)
            {
                message += "\n" + recentLoot.RarityLabel + ": " + recentLoot.DisplayName;
                if (recentLootCount > 1) message += "  (+" + (recentLootCount - 1) + " món)";
                color = recentLoot.RarityColor;
            }
            if (recentEssence > 0)
            {
                message += "\nPhân rã đồ trùng   +" + recentEssence.ToString("N0") + " Tinh hoa";
                if (recentLoot == null) color = new Color(0.48f, 0.9f, 1f);
            }
            ShowHuntNotice(message, color,
                recentLoot != null || recentEssence > 0 ? 3.2f : 1.6f);
        }

        private void ShowEliteSpawned(EnemyRuntimeProfile profile)
        {
            ShowHuntNotice("TINH ANH XUẤT HIỆN   Cấp " + profile.Level + " " +
                profile.DisplayName, new Color(1f, 0.64f, 0.15f), 3f);
        }

        public static void ShowNotice(string message, Color color, float duration = 2.5f)
        {
            GameplayHUD hud = Object.FindAnyObjectByType<GameplayHUD>();
            hud?.ShowHuntNotice(message, color, duration);
        }

        private void ShowHuntNotice(string message, Color color, float duration)
        {
            if (huntNoticeText == null) return;
            if (huntNoticeRoutine != null) StopCoroutine(huntNoticeRoutine);
            huntNoticeRoutine = StartCoroutine(HuntNoticeRoutine(message,
                color, duration));
        }

        private IEnumerator HuntNoticeRoutine(string message, Color color,
            float duration)
        {
            huntNoticeText.text = message;
            huntNoticeText.color = color;
            huntNoticeText.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(duration);
            huntNoticeText.gameObject.SetActive(false);
            huntNoticeRoutine = null;
        }

        private IEnumerator LevelUpRoutine(int newLevel)
        {
            levelUpText.text = "LÊN CẤP " + newLevel;
            levelUpText.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(2.25f);
            levelUpText.gameObject.SetActive(false);
            levelUpRoutine = null;
        }

        private void EnsureSkillLabelsResolved()
        {
            if (skillNames != null && skillNames[0] != null && skillStates != null && skillStates[0] != null)
            {
                return;
            }

            if (skillBoxes == null)
            {
                return;
            }

            for (int i = 0; i < 4 && i < skillBoxes.Length; i++)
            {
                if (skillBoxes[i] == null)
                {
                    continue;
                }

                Transform slot = skillBoxes[i].transform.parent;
                if (slot == null)
                {
                    continue;
                }

                if (skillNames != null && i < skillNames.Length && skillNames[i] == null)
                {
                    Transform tName = slot.Find("Name");
                    if (tName != null)
                    {
                        skillNames[i] = tName.GetComponent<TMP_Text>();
                    }
                }

                if (skillStates != null && i < skillStates.Length && skillStates[i] == null)
                {
                    Transform tState = slot.Find("State");
                    if (tState != null)
                    {
                        skillStates[i] = tState.GetComponent<TMP_Text>();
                    }
                }

                if (skillTexts != null && i < skillTexts.Length && skillTexts[i] == null)
                {
                    Transform tLabel = slot.Find("Label");
                    if (tLabel != null)
                    {
                        skillTexts[i] = tLabel.GetComponent<TMP_Text>();
                    }
                }
            }
        }

        private void EnsureLabels()
        {
            canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            bool desktop = !MobileInputState.Enabled;
            minimap = canvas.GetComponent<MiniMapController>();
            RectTransform root = FantasyEquipmentUI.Rect(canvas.transform, "CombatHUDRoot", 0, 0, 0, 0);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            root.SetAsFirstSibling();
            displayRoot = root.gameObject;
            if (!desktop) MobileSafeArea.Fit(root);

            BuildPlayerStatus(root, desktop);

            skillStrip = (RectTransform)FantasyEquipmentUI.Frame(root, "SkillStrip", 0, 0, 582, CompactSkillHeight, FantasyEquipmentUI.Ink);
            skillStrip.anchorMin = skillStrip.anchorMax = skillStrip.pivot = new Vector2(0.5f, 0);
            skillStrip.anchoredPosition = new Vector2(0, SkillBottomMargin);
            skillStrip.gameObject.SetActive(desktop);
            skillTexts = new TMP_Text[4];
            skillBoxes = new Image[4];
            skillIconImages = new Image[4];
            skillCooldownFills = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                Transform slot = FantasyEquipmentUI.Frame(skillStrip, "Skill" + i + "Box", 7 + i * 143, 6, 139, 162, FantasyEquipmentUI.Panel);
                skillBoxes[i] = slot.Find("Brass").GetComponent<Image>();
                skillIconImages[i] = FantasyEquipmentUI.Icon(slot, "Icon", null, 34, 7, 70, 70);
                skillCooldownFills[i] = FantasyEquipmentUI.Box(slot, "Cooldown", 34, 7, 70, 70, new Color(0, 0, 0, 0.72f));
                skillCooldownFills[i].sprite = RuntimeSpriteFactory.WhiteSprite;
                skillCooldownFills[i].type = Image.Type.Filled;
                skillCooldownFills[i].fillMethod = Image.FillMethod.Radial360;
                skillCooldownFills[i].fillOrigin = 2;
                skillCooldownFills[i].fillClockwise = false;
                FantasyEquipmentUI.Box(slot, "KeyBadge", 6, 6, 29, 29, FantasyEquipmentUI.Ink);
                skillTexts[i] = Label(slot, "Label", SkillKeyLabels[i], 6, 6, 29, 29, 23, FantasyEquipmentUI.Gold, TextAlignmentOptions.Center);
                skillNames[i] = Label(slot, "Name", "", 5, 78, 129, 50, 21, FantasyEquipmentUI.TextColor, TextAlignmentOptions.Center);
                skillStates[i] = Label(slot, "State", "", 5, 128, 129, 28, 20, FantasyEquipmentUI.Green, TextAlignmentOptions.Center);
            }

            Transform boss = FantasyEquipmentUI.Frame(root, "BossStatus", 0, 0, 500, 78, FantasyEquipmentUI.Ink);
            RectTransform bossRect = (RectTransform)boss;
            bossRect.anchorMin = bossRect.anchorMax = bossRect.pivot = new Vector2(0.5f,1);
            bossRect.anchoredPosition = new Vector2(0, desktop ? -22 : -148);
            bossText = Label(boss, "BossName", "VỆ THẦN RỪNG", 16, 8, 468, 28, 23, FantasyEquipmentUI.Gold, TextAlignmentOptions.Center);
            bossBar = ResourceBar(boss, "BossHealth", 16, 42, 468, 24, new Color(0.64f,0.17f,0.21f));
            Label(bossBar.transform, "Value", "", 0, 0, 468, 24, 20, FantasyEquipmentUI.TextColor, TextAlignmentOptions.Center);
            float promptWidth = desktop ? 720 : 520;
            Transform hint = FantasyEquipmentUI.Frame(root, "InteractionHint", 0, 0, promptWidth, 76, FantasyEquipmentUI.Ink);
            interactionHint = (RectTransform)hint;
            interactionHint.anchorMin = interactionHint.anchorMax = interactionHint.pivot = new Vector2(0.5f, 0);
            interactionHint.anchoredPosition = new Vector2(0, desktop ? SkillBottomMargin + CompactSkillHeight + 8 : 18);
            promptBackdrop = hint.gameObject;
            promptBackdrop.SetActive(false);
            promptText = FloatingLabel(root, "Prompt", new Vector2(0.5f,0), interactionHint.anchoredPosition + new Vector2(0, 8), promptWidth - 40, 60, 23);
            levelUpText = FloatingLabel(root, "LevelUp", new Vector2(0.5f,1), new Vector2(0, desktop ? -116 : -235), 700, 50, 32);
            levelUpText.color = FantasyEquipmentUI.Gold;
            levelUpText.gameObject.SetActive(false);
            huntNoticeText = FloatingLabel(root, "HuntNotice", new Vector2(0.5f,1), new Vector2(0, desktop ? -178 : -284), 660, 88, 23);
            huntNoticeText.gameObject.SetActive(false);
        }

        private void BuildPlayerStatus(Transform root, bool desktop)
        {
            float width = desktop ? CompactStatusWidth : 310;
            float height = desktop ? CompactStatusHeight : 230;
            float resourceWidth = width - 28;
            float barsTop = desktop ? 12 : 83;
            playerStatus = (RectTransform)FantasyEquipmentUI.Frame(root, "PlayerStatus", 22, 22, width, height, FantasyEquipmentUI.Ink);
            if (!desktop)
            {
                mapText = Label(playerStatus, "Map", "", 14, 8, resourceWidth, 27, 22, FantasyEquipmentUI.Gold);
                recommendation = Label(playerStatus, "RecommendedLevel", "", 14, 35, resourceWidth, 23, 18, FantasyEquipmentUI.Muted);
                enemyCountText = Label(playerStatus, "Enemies", "", 14, 57, resourceWidth, 24, 19);
            }
            healthBar = ResourceBar(playerStatus, "HealthBar", 14, barsTop, resourceWidth, 28, new Color(0.64f, 0.17f, 0.21f));
            healthValue = Label(healthBar.transform, "Value", "", 8, 0, resourceWidth - 16, 28, 21);
            manaBar = ResourceBar(playerStatus, "ManaBar", 14, barsTop + 34, resourceWidth, 28, new Color(0.12f, 0.38f, 0.57f));
            manaValue = Label(manaBar.transform, "Value", "", 8, 0, resourceWidth - 16, 28, 21);
            levelText = Label(playerStatus, "Level", "", 14, barsTop + 70, resourceWidth, 26, 21, FantasyEquipmentUI.Gold);
            experienceBar = ResourceBar(playerStatus, "ExperienceBar", 14, barsTop + 99, resourceWidth, 5, FantasyEquipmentUI.Gold);
            goldText = Label(playerStatus, "Gold", "", 14, barsTop + 110, resourceWidth, 28, 21);
        }

        private void LateUpdate()
        {
            if (canvas == null) return;
            if (MobileInputState.Enabled)
            {
                if (displayRoot != null) MobileSafeArea.Fit((RectTransform)displayRoot.transform);
                return;
            }
            float scale = Mathf.Max(1f, 0.7f / Mathf.Max(0.01f, canvas.scaleFactor));
            playerStatus.localScale = skillStrip.localScale = Vector3.one * scale;
            float promptY = SkillBottomMargin + CompactSkillHeight * scale + 8;
            interactionHint.anchoredPosition = new Vector2(0, promptY);
            promptText.rectTransform.anchoredPosition = new Vector2(0, promptY + 8);
        }

        private static TMP_Text Label(Transform parent, string name, string value, float x, float y, float width, float height,
            float size, Color? color = null, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
        {
            TMP_Text text = FantasyEquipmentUI.Text(parent,name,value,x,y,width,height,size,color,alignment);
            text.enableAutoSizing = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Truncate;
            return text;
        }

        private static TMP_Text FloatingLabel(Transform parent, string name, Vector2 anchor, Vector2 position, float width, float height, float size)
        {
            TMP_Text text = Label(parent,name,"",0,0,width,height,size,Color.white,TextAlignmentOptions.Center);
            RectTransform rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            text.outlineWidth = 0.2f;
            text.outlineColor = Color.black;
            return text;
        }

        private static Slider ResourceBar(Transform parent, string name, float x, float y, float width, float height, Color color)
        {
            RectTransform rect = FantasyEquipmentUI.Rect(parent,name,x,y,width,height);
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.interactable = false;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.transition = Selectable.Transition.None;
            FantasyEquipmentUI.Box(rect,"Background",0,0,width,height,new Color(0.03f,0.04f,0.06f,1));
            Image fill = FantasyEquipmentUI.Box(rect,"Fill",0,0,width,height,color);
            // Slider drives the anchors; the fill must start with zero offsets.
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            slider.fillRect = fill.rectTransform;
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }

        private void DisableDisplayRaycasts()
        {
            DisableRaycast(goldText);
            DisableRaycast(mapText);
            DisableRaycast(enemyCountText);
            DisableRaycast(levelText);
            DisableRaycast(promptText);
            DisableRaycast(bossText);
            DisableRaycast(huntNoticeText);

            if (skillTexts != null)
            {
                foreach (TMP_Text text in skillTexts)
                {
                    DisableRaycast(text);
                }
            }

            DisableRaycasts(skillBoxes);
            DisableRaycasts(skillIconImages);
            DisableRaycasts(skillCooldownFills);
            DisableSliderRaycasts(healthBar);
            DisableSliderRaycasts(manaBar);
            DisableSliderRaycasts(experienceBar);
            DisableSliderRaycasts(bossBar);
        }

        private void OnDestroy()
        {
            if (displayRoot != null) Destroy(displayRoot);
            HuntRewardEvents.RewardGranted -= ShowHuntReward;
            HuntRewardEvents.EliteSpawned -= ShowEliteSpawned;
            if (GameProgressManager.Instance != null)
            {
                GameProgressManager.Instance.HunterEssenceChanged -= SetHunterEssence;
            }
            if (health != null)
            {
                health.HealthChanged -= SetHealth;
            }

            if (stats != null)
            {
                stats.ManaChanged -= SetMana;
                stats.GoldChanged -= SetGold;
                stats.ProgressionChanged -= SetProgression;
                stats.LevelChanged -= ShowLevelUp;
            }

            if (bossHealth != null)
            {
                bossHealth.HealthChanged -= SetBossHealth;
            }
        }

        private static void DisableRaycast(Graphic graphic)
        {
            if (graphic != null)
            {
                graphic.raycastTarget = false;
            }
        }

        private static void DisableRaycasts(Image[] images)
        {
            if (images == null)
            {
                return;
            }

            foreach (Image image in images)
            {
                DisableRaycast(image);
            }
        }

        private static void DisableSliderRaycasts(Slider slider)
        {
            if (slider == null)
            {
                return;
            }

            slider.interactable = false;
            foreach (Graphic graphic in slider.GetComponentsInChildren<Graphic>(true))
            {
                graphic.raycastTarget = false;
            }
        }

        private void SetBossHealth(float current, float maximum)
        {
            if (bossBar == null)
            {
                return;
            }

            bossBar.maxValue = maximum;
            bossBar.value = current;
            bossBar.GetComponentInChildren<TMP_Text>().text = Mathf.CeilToInt(current).ToString("N0") + " / " + Mathf.CeilToInt(maximum).ToString("N0");
        }
    }
}
