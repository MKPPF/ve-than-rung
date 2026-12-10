using System;
using System.Collections.Generic;
using TopDownGame.Core;
using TopDownGame.Equipment;
using TopDownGame.Player;
using TopDownGame.Skills;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TopDownGame.Save
{
    /// <summary>Keeps the live campaign separate from unreadable preferences until the player explicitly resolves recovery.</summary>
    public sealed class GameProgressManager : MonoBehaviour
    {
        private const string SaveKey = "TopDownGame.Progress.v1";
        private static readonly System.Random WheelRandom = new System.Random();

        [SerializeField, Min(5f)] private float autosaveInterval = 20f;
        private float nextAutosaveTime;

        [Serializable]
        public sealed class SkillProgress
        {
            public string skillId;
            public int level = 1;
        }

        [Serializable]
        public sealed class EquipmentEnhancementProgress
        {
            public string itemId;
            public int level;
        }

        public static GameProgressManager Instance { get; private set; }
        public event Action<int> HunterEssenceChanged;

        [SerializeField] private string currentMap = "Lobby";
        [SerializeField] private float currentHealth = PlayerStats.DefaultMaxHealth;
        [SerializeField] private float maxHealth = PlayerStats.DefaultMaxHealth;
        [SerializeField] private float currentMana = PlayerStats.DefaultMaxMana;
        [SerializeField] private int gold = 2500;
        [SerializeField] private float baseDamage = 20f;
        [SerializeField] private float armor = 5f;
        [SerializeField] private float cooldownRate = 1f;
        [SerializeField] private int playerLevel = 1;
        [SerializeField] private int experience;
        [SerializeField] private int potentialPoints;
        [SerializeField] private int vitalityPoints;
        [SerializeField] private int powerPoints;
        [SerializeField] private int guardPoints;
        [SerializeField] private int hastePoints;
        [SerializeField] private bool potentialInitialized;
        [SerializeField, Min(0)] private int hunterEssence;
        [SerializeField] private List<EquipmentEnhancementProgress>
            equipmentEnhancements = new List<EquipmentEnhancementProgress>();
        [SerializeField] private List<string> items = new List<string>();
        [SerializeField] private List<SkillProgress> ownedSkills = new List<SkillProgress>();
        [SerializeField] private string[] equippedSkills = new string[4];
        internal const string ForestGuardianId = "forest_guardian";
        [SerializeField] private List<string> defeatedBosses = new List<string>();
        [SerializeField] private bool campaignCompleted;
        [SerializeField] private string equippedWeaponId;
        [SerializeField] private string equippedHelmetId;
        [SerializeField] private string equippedArmorId;
        [SerializeField] private string equippedPantsId;
        [SerializeField] private string equippedNecklaceId;
        [SerializeField] private string equippedSpiritId;
        [SerializeField] private List<string> chestItems = new List<string>();
        [SerializeField] private bool chestInitialized;
        [SerializeField] private List<string> unlockedRegions =
            new List<string> { "Lobby", "Map01" };
        [SerializeField] private string safeRespawnScene;
        [SerializeField] private Vector3 safeRespawnPosition;
        [SerializeField] private bool hasSafeRespawn;
        [SerializeField] private bool tutorialInitialized;
        [SerializeField] private bool tutorialCompleted;
        [SerializeField, Min(0)] private int healingPotions;
        [SerializeField, Min(0)] private int manaTonics;
        [SerializeField, Min(0)] private int travelRations;
        [SerializeField, Min(0)] private int wardCharms;
        [SerializeField] private int[] lisaMaterials = new int[LobbyGoods.MaterialCount];
        [SerializeField, Min(0f)] private float merchantWardSeconds;
        [SerializeField] private LobbyGoodId quickLobbyGood;
        [SerializeField] private bool ownsTravelMount;
        private bool serviceTransactionInProgress;
        private bool playerProgressApplied;
        [SerializeField] private HeroCharacterId legacyStarterHero;
        private ProgressLoadStatus loadStatus;

        public string CurrentMap => currentMap;
        public void SetCurrentMap(string mapName)
        {
            if (!string.IsNullOrWhiteSpace(mapName))
            {
                currentMap = mapName;
            }
        }
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public float CurrentMana => currentMana;
        public int Gold => gold;
        public int HealingPotions => healingPotions;
        public LobbyGoodId QuickLobbyGood => quickLobbyGood;
        public bool OwnsTravelMount => ownsTravelMount;
        internal HeroCharacterId LegacyStarterHero => legacyStarterHero;
        public IReadOnlyList<string> Items => items;
        public IReadOnlyList<SkillProgress> OwnedSkills => ownedSkills;
        public IReadOnlyList<string> EquippedSkills => equippedSkills;
        public string EquippedWeaponId => equippedWeaponId;
        public string EquippedHelmetId => equippedHelmetId;
        public string EquippedArmorId => equippedArmorId;
        public string EquippedPantsId => equippedPantsId;
        public string EquippedNecklaceId => equippedNecklaceId;
        public IReadOnlyList<string> ChestItems => chestItems;
        public ProgressLoadStatus LoadStatus => loadStatus;
        public bool NeedsSaveRecovery => loadStatus == ProgressLoadStatus.RecoveryAvailable || loadStatus == ProgressLoadStatus.Unreadable;
        public string LocalSaveRevision => PlayerPrefs.GetString(ActiveSaveKey, string.Empty);
        public bool HasStoredProgress => PlayerPrefs.HasKey(ActiveSaveKey) || PlayerPrefs.HasKey(BackupSaveKey);
        public bool HasSavedGame => !NeedsSaveRecovery && PlayerPrefs.HasKey(ActiveSaveKey);
        public bool TutorialCompleted => tutorialCompleted;
        public bool ShouldShowTutorial => HasSavedGame && tutorialInitialized && !tutorialCompleted;
        public int PlayerLevel => playerLevel;
        public int PotentialPoints => potentialPoints;
        public int HunterEssence => hunterEssence;
        public IReadOnlyList<string> UnlockedRegions => unlockedRegions;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureInstance()
        {
            if (Instance != null)
            {
                return;
            }

            GameObject managerObject = new GameObject(nameof(GameProgressManager));
            managerObject.AddComponent<GameProgressManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            NormalizeCollections();
            LoadProgress();
            if (!potentialInitialized)
            {
                // A fresh or unresolved campaign has no points to migrate. Valid
                // legacy progression is migrated by ProgressSnapshot before application.
                potentialPoints = 0;
                potentialInitialized = true;
            }
            // Opening the menu must not create a save or overwrite existing gold.
            // A fresh game is persisted only after the player chooses New Game.
            nextAutosaveTime = Time.unscaledTime + autosaveInterval;
        }

        private void Update()
        {
#if UNITY_EDITOR
            return;
#else
            if (Time.unscaledTime < nextAutosaveTime)
            {
                return;
            }

            nextAutosaveTime = Time.unscaledTime + autosaveInterval;
            CaptureActivePlayer();
#endif
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && playerProgressApplied)
            {
                CaptureActivePlayer();
            }
        }

        private void OnApplicationQuit()
        {
#if UNITY_EDITOR
            // Stopping Play Mode is a test workflow, not a real game quit.
            return;
#else
            CaptureActivePlayer();
#endif
        }

        public void BeginNewGame(HeroCharacterId hero = HeroCharacterId.ForestWarrior)
        {
            if (!ThanhGiongHeroController.CanStartNewGameWith(hero)) hero = HeroCharacterId.ForestWarrior;
            legacyStarterHero = HeroCharacterId.ForestWarrior;
            ArchiveUnreadablePrimary();
            currentMap = "Lobby";
            currentHealth = PlayerStats.DefaultMaxHealth;
            maxHealth = PlayerStats.DefaultMaxHealth;
            currentMana = PlayerStats.DefaultMaxMana;
            gold = 2500;
            healingPotions = 0;
            manaTonics = 0;
            travelRations = 0;
            wardCharms = 0;
            lisaMaterials = new int[LobbyGoods.MaterialCount];
            merchantWardSeconds = 0f;
            quickLobbyGood = LobbyGoodId.HealingPotion;
            ownsTravelMount = false;
            baseDamage = 20f;
            armor = 5f;
            cooldownRate = 1f;
            playerLevel = 1;
            experience = 0;
            potentialPoints = 0;
            vitalityPoints = 0;
            powerPoints = 0;
            guardPoints = 0;
            hastePoints = 0;
            potentialInitialized = true;
            hunterEssence = 0;
            equipmentEnhancements.Clear();
            items.Clear();
            ownedSkills.Clear();
            string[] defaultHeroSkills = { "Fireball", "IceDash", "SwordSpin", "LightningStrike" };
            for (int i = 0; i < defaultHeroSkills.Length; i++)
            {
                ownedSkills.Add(new SkillProgress { skillId = defaultHeroSkills[i], level = 1 });
            }
            defeatedBosses.Clear();
            campaignCompleted = false;
            equippedSkills = defaultHeroSkills;
            equippedWeaponId = string.Empty;
            equippedHelmetId = string.Empty;
            equippedArmorId = string.Empty;
            equippedPantsId = string.Empty;
            equippedNecklaceId = string.Empty;
            equippedSpiritId = string.Empty;
            chestItems.Clear();
            chestInitialized = false;
            unlockedRegions.Clear();
            unlockedRegions.Add("Lobby");
            unlockedRegions.Add("Map01");
            safeRespawnScene = string.Empty;
            safeRespawnPosition = Vector3.zero;
            hasSafeRespawn = false;
            tutorialInitialized = true;
            tutorialCompleted = false;
            playerProgressApplied = false;
            PlayerPrefs.SetInt(TopDownGame.Core.GamePreferences.Key("TopDownGame.SelectedHero"), (int)hero);
            NormalizeCollections();
            string json = JsonUtility.ToJson(CreateSnapshot());
            // A new campaign owns its own backup; an older campaign must not
            // reappear after the player has explicitly chosen to start over.
            PlayerPrefs.SetString(BackupSaveKey, json);
            PlayerPrefs.SetString(ActiveSaveKey, json);
            PlayerPrefs.Save();
            loadStatus = ProgressLoadStatus.Ready;
        }

        public void CompleteTutorial()
        {
            if (!HasSavedGame || tutorialCompleted) return;
            tutorialInitialized = true;
            tutorialCompleted = true;
            // Do not capture a partially initialized player or modify their loadout.
            SaveProgress();
        }

        public void CapturePlayer(PlayerStats stats, PlayerHealth health, SkillInventory inventory, bool returningToLobby = false)
        {
            if (!UpdatePlayerSnapshot(stats, health, inventory)) return;
            if (returningToLobby) currentMap = "Lobby";
            SaveProgress();
        }

        internal void RememberLobbyBeforeDuel(PlayerStats stats, PlayerHealth health, SkillInventory inventory)
        {
            if (SceneManager.GetActiveScene().name == "Lobby" && health != null && health.IsAlive)
                UpdatePlayerSnapshot(stats, health, inventory);
        }

        /// <summary>Keeps earned progress on defeat and saves recovered vitals without reviving the current, defeated avatar.</summary>
        public void CaptureDefeatedPlayer(PlayerStats stats, PlayerHealth health, SkillInventory inventory)
        {
            if (health == null || health.IsAlive || !UpdatePlayerSnapshot(stats, health, inventory)) return;
            currentHealth = stats.CampaignMaxHealth;
            currentMana = stats.CampaignMaxMana;
            merchantWardSeconds = 0f;
            SaveProgress();
        }

        private bool UpdatePlayerSnapshot(PlayerStats stats, PlayerHealth health, SkillInventory inventory)
        {
            if (NeedsSaveRecovery || stats == null || health == null)
            {
                return false;
            }

            currentMap = SceneManager.GetActiveScene().name;
            maxHealth = stats.PersistentMaxHealth;
            currentHealth = stats.UsesExperimentalVitals ? stats.CampaignMaxHealth : health.CurrentHealth;
            currentMana = stats.UsesExperimentalVitals ? stats.CampaignMaxMana : stats.CurrentMana;
            merchantWardSeconds = health.MerchantWardRemaining;
            gold = stats.Gold;
            baseDamage = stats.PersistentBaseDamage;
            armor = stats.PersistentArmor;
            cooldownRate = stats.PersistentCooldownRate;
            playerLevel = stats.Level;
            experience = stats.Experience;
            potentialPoints = stats.AvailablePotentialPoints;
            vitalityPoints = stats.VitalityPoints;
            powerPoints = stats.PowerPoints;
            guardPoints = stats.GuardPoints;
            hastePoints = stats.HastePoints;
            potentialInitialized = true;
            UnlockRegion(currentMap);

            if (inventory != null)
            {
                inventory.WriteProgress(ownedSkills, equippedSkills);
            }

            EquipmentInventory equipment = stats.GetComponent<EquipmentInventory>();
            if (equipment != null)
            {
                foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
                {
                    EquipmentData equipped = equipment.GetEquipped(slot);
                    SetEquippedItem(slot, equipped != null ? equipped.ItemId : string.Empty);
                }
            }

            return true;
        }

        public int GetLobbyGoodCount(LobbyGoodId id) => id switch
        {
            LobbyGoodId.HealingPotion => healingPotions,
            LobbyGoodId.ManaTonic => manaTonics,
            LobbyGoodId.TravelRation => travelRations,
            LobbyGoodId.WardCharm => wardCharms,
            _ => LobbyGoods.TryGet(id, out var good) && good.IsMaterial
                ? lisaMaterials[(int)id - LobbyGoods.ConsumableCount] : 0
        };

        public bool CanBuyLobbyGood(LobbyGoodId id, PlayerStats stats, PlayerHealth health)
            => LobbyGoods.TryGet(id, out var good) && CanUseServiceContext(stats, health, requiresLobby: true) &&
                GetLobbyGoodCount(id) < good.Capacity && stats.Gold >= good.Price;

        public bool TryBuyHealingPotion(PlayerStats stats, PlayerHealth health, SkillInventory skills)
            => TryBuyLobbyGood(LobbyGoodId.HealingPotion, stats, health, skills);

        public bool TryBuyLobbyGood(LobbyGoodId id, PlayerStats stats, PlayerHealth health, SkillInventory skills)
        {
            if (!LobbyGoods.TryGet(id, out var good) ||
                !CanUseService(stats, health, requiresLobby: true) ||
                GetLobbyGoodCount(id) >= good.Capacity || stats.Gold < good.Price) return false;

            serviceTransactionInProgress = true;
            try
            {
                if (!stats.TrySpendGold(good.Price)) return false;
                ChangeLobbyGoodCount(id, 1);
                CapturePlayer(stats, health, skills);
                return true;
            }
            finally { serviceTransactionInProgress = false; }
        }

        public bool CanUseLobbyGood(LobbyGoodId id, PlayerStats stats, PlayerHealth health)
            => LobbyGoods.TryGet(id, out var good) && CanUseServiceContext(stats, health, good.IsMaterial) &&
                GetLobbyGoodCount(id) > 0 && CanApplyLobbyGood(id, stats, health);

        public bool TryUseHealingPotion(PlayerStats stats, PlayerHealth health, SkillInventory skills)
            => TryUseLobbyGood(LobbyGoodId.HealingPotion, stats, health, skills);

        public bool TryUseLobbyGood(LobbyGoodId id, PlayerStats stats, PlayerHealth health, SkillInventory skills)
        {
            if (!LobbyGoods.TryGet(id, out var good) || !CanUseService(stats, health, good.IsMaterial) ||
                GetLobbyGoodCount(id) <= 0 || !CanApplyLobbyGood(id, stats, health)) return false;

            serviceTransactionInProgress = true;
            try
            {
                ChangeLobbyGoodCount(id, -1);
                ApplyLobbyGood(id, stats, health);
                CapturePlayer(stats, health, skills);
                return true;
            }
            finally { serviceTransactionInProgress = false; }
        }

        public bool TrySelectQuickLobbyGood(LobbyGoodId id, PlayerStats stats, PlayerHealth health, SkillInventory skills)
        {
            if (!LobbyGoods.TryGet(id, out var good) || good.IsMaterial || !CanUseService(stats, health, requiresLobby: true))
                return false;

            if (quickLobbyGood == id) return true;
            quickLobbyGood = id;
            CapturePlayer(stats, health, skills);
            return true;
        }

        private bool CanApplyLobbyGood(LobbyGoodId id, PlayerStats stats, PlayerHealth health) => id switch
        {
            LobbyGoodId.HealingPotion => health.CurrentHealth < stats.MaxHealth,
            LobbyGoodId.ManaTonic => stats.CurrentMana < stats.MaxMana,
            LobbyGoodId.TravelRation => health.CurrentHealth < stats.MaxHealth || stats.CurrentMana < stats.MaxMana,
            LobbyGoodId.WardCharm => health.MerchantWardRemaining <= 0f,
            _ => LobbyGoods.TryGet(id, out var material) && material.IsMaterial &&
                hunterEssence <= int.MaxValue - material.EssenceYield
        };

        private void ApplyLobbyGood(LobbyGoodId id, PlayerStats stats, PlayerHealth health)
        {
            switch (id)
            {
                case LobbyGoodId.HealingPotion:
                    health.Heal(stats.MaxHealth * LobbyServiceRules.PotionHealFraction);
                    break;
                case LobbyGoodId.ManaTonic:
                    stats.RestoreMana(stats.MaxMana * LobbyGoods.ManaTonicFraction);
                    break;
                case LobbyGoodId.TravelRation:
                    health.Heal(stats.MaxHealth * LobbyGoods.TravelRationFraction);
                    stats.RestoreMana(stats.MaxMana * LobbyGoods.TravelRationFraction);
                    break;
                case LobbyGoodId.WardCharm:
                    health.SetMerchantWard(LobbyGoods.WardSeconds);
                    break;
                default:
                    if (LobbyGoods.TryGet(id, out var material)) AddHunterEssence(material.EssenceYield);
                    break;
            }
        }

        private void ChangeLobbyGoodCount(LobbyGoodId id, int change)
        {
            switch (id)
            {
                case LobbyGoodId.HealingPotion: healingPotions += change; break;
                case LobbyGoodId.ManaTonic: manaTonics += change; break;
                case LobbyGoodId.TravelRation: travelRations += change; break;
                case LobbyGoodId.WardCharm: wardCharms += change; break;
                default: lisaMaterials[(int)id - LobbyGoods.ConsumableCount] += change; break;
            }
        }

        public bool TryBuyTravelMount(PlayerStats stats, PlayerHealth health, SkillInventory skills)
        {
            if (ownsTravelMount || !CanUseService(stats, health, requiresLobby: true) ||
                stats.Gold < LobbyServiceRules.MountPrice) return false;

            serviceTransactionInProgress = true;
            try
            {
                if (!stats.TrySpendGold(LobbyServiceRules.MountPrice)) return false;
                ownsTravelMount = true;
                CapturePlayer(stats, health, skills);
                return true;
            }
            finally { serviceTransactionInProgress = false; }
        }

        public int TrySpinRewardWheel(PlayerStats stats, PlayerHealth health, SkillInventory skills)
        {
            if (!CanUseService(stats, health, requiresLobby: true) ||
                stats.Gold < LobbyServiceRules.WheelPrice) return -1;

            serviceTransactionInProgress = true;
            try
            {
                if (!stats.TrySpendGold(LobbyServiceRules.WheelPrice)) return -1;
                int index = LobbyServiceRules.ResolveWheelPrize(WheelRandom.Next(100));
                LobbyServiceRules.WheelPrize prize = LobbyServiceRules.WheelPrizes[index];
                if (prize.GivesPotion && healingPotions < LobbyServiceRules.PotionCapacity)
                    healingPotions++;
                else
                    stats.AddGold(Math.Min(prize.GivesPotion ? LobbyServiceRules.PotionPrice : prize.Gold,
                        int.MaxValue - stats.Gold));
                CapturePlayer(stats, health, skills);
                return index;
            }
            finally { serviceTransactionInProgress = false; }
        }

        private bool CanUseService(PlayerStats stats, PlayerHealth health, bool requiresLobby)
        {
            if (serviceTransactionInProgress || !CanUseServiceContext(stats, health, requiresLobby)) return false;
            if (ProgressSnapshot.TryDeserialize(LocalSaveRevision, out _)) return true;
            RefreshRecoveryStatus();
            return false;
        }

        private bool CanUseServiceContext(PlayerStats stats, PlayerHealth health, bool requiresLobby) =>
            HasSavedGame && stats != null && health != null && health.IsAlive &&
            health.gameObject == stats.gameObject && stats.gameObject.scene == SceneManager.GetActiveScene() &&
            (!requiresLobby || stats.gameObject.scene.name == "Lobby");

        public void CaptureActivePlayer()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                return;
            }

            PlayerHealth health = player.GetComponent<PlayerHealth>();
            if (health == null || !health.IsAlive)
            {
                return;
            }

            CapturePlayer(
                player.GetComponent<PlayerStats>(),
                health,
                player.GetComponent<SkillInventory>());
        }

        public void SaveProgress()
        {
            if (NeedsSaveRecovery) return;
            bool primaryExists = PlayerPrefs.HasKey(ActiveSaveKey);
            string previous = PlayerPrefs.GetString(ActiveSaveKey, string.Empty);
            if ((primaryExists && !ProgressSnapshot.TryDeserialize(previous, out _)) ||
                (!primaryExists && PlayerPrefs.HasKey(BackupSaveKey)))
            {
                RefreshRecoveryStatus();
                return;
            }
            NormalizeCollections();
            string json = JsonUtility.ToJson(CreateSnapshot());
            if (primaryExists && previous != json) PlayerPrefs.SetString(BackupSaveKey, previous);
            else if (!ProgressSnapshot.TryDeserialize(PlayerPrefs.GetString(BackupSaveKey, string.Empty), out _))
                PlayerPrefs.SetString(BackupSaveKey, json);
            PlayerPrefs.SetString(ActiveSaveKey, json);
            PlayerPrefs.Save();
            if (loadStatus != ProgressLoadStatus.Recovered) loadStatus = ProgressLoadStatus.Ready;
        }

        public bool LoadProgress()
        {
            if (!PlayerPrefs.HasKey(ActiveSaveKey) ||
                !ProgressSnapshot.TryDeserialize(PlayerPrefs.GetString(ActiveSaveKey, string.Empty), out ProgressSnapshot snapshot))
            {
                RefreshRecoveryStatus();
                return false;
            }

            ApplySnapshot(snapshot);
            loadStatus = ProgressLoadStatus.Ready;
            if (snapshot.needsMigration) SaveProgress();
            return true;
        }

        public bool TryGetBackupSummary(out int level, out int savedGold) => TryGetBackupSummary(out level, out savedGold, out _);

        public bool TryGetBackupSummary(out int level, out int savedGold, out string revision)
        {
            revision = PlayerPrefs.GetString(BackupSaveKey, string.Empty);
            bool valid = ProgressSnapshot.TryDeserialize(revision, out ProgressSnapshot backup);
            level = valid ? backup.playerLevel : 0;
            savedGold = valid ? backup.gold : 0;
            return valid;
        }

        public bool TryRestoreBackup(string expectedRevision = null)
        {
            if (!NeedsSaveRecovery) return false;
            // Recheck both records at confirmation time. A newly valid primary
            // takes precedence over an older backup shown by a stale dialog.
            if (ProgressSnapshot.TryDeserialize(PlayerPrefs.GetString(ActiveSaveKey, string.Empty), out _))
            {
                LoadProgress();
                return false;
            }
            string revision = PlayerPrefs.GetString(BackupSaveKey, string.Empty);
            if ((expectedRevision != null && !string.Equals(revision, expectedRevision, StringComparison.Ordinal)) ||
                !ProgressSnapshot.TryDeserialize(revision, out ProgressSnapshot backup))
            {
                RefreshRecoveryStatus();
                return false;
            }
            ArchiveUnreadablePrimary();
            PlayerPrefs.SetString(ActiveSaveKey, JsonUtility.ToJson(backup));
            PlayerPrefs.Save();
            ApplySnapshot(backup);
            playerProgressApplied = false;
            loadStatus = ProgressLoadStatus.Recovered;
            return true;
        }

        /// <summary>Restores a validated remote snapshot while preserving the previous local progress.</summary>
        public bool TryRestoreCloudSave(string snapshotJson, string expectedLocalRevision)
        {
            string previous = LocalSaveRevision;
            if (SceneManager.GetActiveScene().name != "MainMenu" ||
                !string.Equals(previous, expectedLocalRevision, StringComparison.Ordinal) ||
                !ProgressSnapshot.TryDeserialize(snapshotJson, out ProgressSnapshot snapshot))
            {
                return false;
            }

            string restored = JsonUtility.ToJson(snapshot);
            ArchiveUnreadablePrimary();
            if (ProgressSnapshot.TryDeserialize(previous, out _))
                PlayerPrefs.SetString(BackupSaveKey, previous);
            else if (!ProgressSnapshot.TryDeserialize(PlayerPrefs.GetString(BackupSaveKey, string.Empty), out _))
                PlayerPrefs.SetString(BackupSaveKey, restored);

            PlayerPrefs.SetString(ActiveSaveKey, restored);
            ApplySnapshot(snapshot);
            PlayerPrefs.Save();
            playerProgressApplied = false;
            loadStatus = ProgressLoadStatus.Recovered;
            return true;
        }

        private void RefreshRecoveryStatus()
        {
            loadStatus = !HasStoredProgress ? ProgressLoadStatus.Missing
                : TryGetBackupSummary(out _, out _) ? ProgressLoadStatus.RecoveryAvailable : ProgressLoadStatus.Unreadable;
        }

        private void ArchiveUnreadablePrimary()
        {
            if (!PlayerPrefs.HasKey(ActiveSaveKey)) return;
            string original = PlayerPrefs.GetString(ActiveSaveKey, string.Empty);
            if (!ProgressSnapshot.TryDeserialize(original, out _)) PlayerPrefs.SetString(UnreadableSaveKey, original);
        }

        private ProgressSnapshot CreateSnapshot() => new ProgressSnapshot
        {
            currentMap = currentMap, currentHealth = currentHealth, maxHealth = maxHealth, currentMana = currentMana,
            campaignVitalsInitialized = true,
            healingPotions = healingPotions, manaTonics = manaTonics, travelRations = travelRations,
            wardCharms = wardCharms, lisaMaterials = lisaMaterials, merchantWardSeconds = merchantWardSeconds, quickLobbyGood = quickLobbyGood,
            ownsTravelMount = ownsTravelMount,
            gold = gold, baseDamage = baseDamage, armor = armor, cooldownRate = cooldownRate,
            playerLevel = playerLevel, experience = experience, potentialPoints = potentialPoints,
            vitalityPoints = vitalityPoints, powerPoints = powerPoints, guardPoints = guardPoints, hastePoints = hastePoints,
            potentialInitialized = potentialInitialized, hunterEssence = hunterEssence, equipmentEnhancements = equipmentEnhancements,
            items = items, ownedSkills = ownedSkills, equippedSkills = equippedSkills, defeatedBosses = defeatedBosses,
            campaignCompleted = campaignCompleted,
            equippedWeaponId = equippedWeaponId, equippedHelmetId = equippedHelmetId, equippedArmorId = equippedArmorId,
            equippedPantsId = equippedPantsId, equippedNecklaceId = equippedNecklaceId,
            equippedSpiritId = equippedSpiritId, chestItems = chestItems,
            chestInitialized = chestInitialized, unlockedRegions = unlockedRegions, safeRespawnScene = safeRespawnScene,
            safeRespawnPosition = safeRespawnPosition, hasSafeRespawn = hasSafeRespawn,
            tutorialInitialized = tutorialInitialized, tutorialCompleted = tutorialCompleted,
            selectedHero = PlayerPrefs.GetInt(TopDownGame.Core.GamePreferences.Key("TopDownGame.SelectedHero"), (int)HeroCharacterId.ForestWarrior),
            legacyStarterHero = (int)legacyStarterHero
        };

        private void ApplySnapshot(ProgressSnapshot snapshot)
        {
            currentMap = snapshot.currentMap; currentHealth = snapshot.currentHealth; maxHealth = snapshot.maxHealth; currentMana = snapshot.currentMana;
            healingPotions = snapshot.healingPotions; manaTonics = snapshot.manaTonics;
            travelRations = snapshot.travelRations; wardCharms = snapshot.wardCharms;
            lisaMaterials = snapshot.lisaMaterials;
            merchantWardSeconds = snapshot.merchantWardSeconds; quickLobbyGood = snapshot.quickLobbyGood;
            ownsTravelMount = snapshot.ownsTravelMount;
            gold = snapshot.gold; baseDamage = snapshot.baseDamage; armor = snapshot.armor; cooldownRate = snapshot.cooldownRate;
            playerLevel = snapshot.playerLevel; experience = snapshot.experience; potentialPoints = snapshot.potentialPoints;
            vitalityPoints = snapshot.vitalityPoints; powerPoints = snapshot.powerPoints; guardPoints = snapshot.guardPoints; hastePoints = snapshot.hastePoints;
            potentialInitialized = snapshot.potentialInitialized; hunterEssence = snapshot.hunterEssence; equipmentEnhancements = snapshot.equipmentEnhancements;
            items = snapshot.items; ownedSkills = snapshot.ownedSkills; equippedSkills = snapshot.equippedSkills; defeatedBosses = snapshot.defeatedBosses;
            campaignCompleted = snapshot.campaignCompleted;
            equippedWeaponId = snapshot.equippedWeaponId; equippedHelmetId = snapshot.equippedHelmetId; equippedArmorId = snapshot.equippedArmorId;
            equippedPantsId = snapshot.equippedPantsId; equippedNecklaceId = snapshot.equippedNecklaceId;
            equippedSpiritId = snapshot.equippedSpiritId ?? string.Empty; chestItems = snapshot.chestItems;
            chestInitialized = snapshot.chestInitialized; unlockedRegions = snapshot.unlockedRegions; safeRespawnScene = snapshot.safeRespawnScene;
            safeRespawnPosition = snapshot.safeRespawnPosition; hasSafeRespawn = snapshot.hasSafeRespawn;
            tutorialInitialized = snapshot.tutorialInitialized; tutorialCompleted = snapshot.tutorialCompleted;
            legacyStarterHero = (HeroCharacterId)snapshot.legacyStarterHero;
            HeroCharacterId selected = (HeroCharacterId)snapshot.selectedHero;
            if (!ThanhGiongHeroController.IsHeroUnlocked(selected))
                selected = HeroCharacterId.ForestWarrior;
            PlayerPrefs.SetInt(TopDownGame.Core.GamePreferences.Key("TopDownGame.SelectedHero"), (int)selected);
            PlayerPrefs.Save();
        }

        public void PrepareRetry()
        {
            currentHealth = Mathf.Max(currentHealth, maxHealth + vitalityPoints * PlayerStats.VitalityHealthPerPoint);
            currentMana = PlayerStats.DefaultMaxMana;
            merchantWardSeconds = 0f;
            SaveProgress();
        }

        public void ApplyToPlayer(PlayerStats stats, PlayerHealth health, SkillInventory inventory)
        {
            if (NeedsSaveRecovery || stats == null || health == null)
            {
                return;
            }

            stats.LoadProgress(maxHealth, currentMana, gold, baseDamage, armor,
                cooldownRate, playerLevel, experience);
            stats.LoadPotentialProgress(potentialPoints, vitalityPoints,
                powerPoints, guardPoints, hastePoints);
            health.LoadProgress(stats.UsesExperimentalVitals
                ? stats.MaxHealth
                : currentHealth);
            health.SetMerchantWard(merchantWardSeconds);
            if (hasSafeRespawn && string.Equals(safeRespawnScene,
                SceneManager.GetActiveScene().name, StringComparison.OrdinalIgnoreCase))
            {
                stats.transform.position = safeRespawnPosition;
            }
            bool hasSkillProgress = ownedSkills.Count > 0;
            for (int i = 0; i < equippedSkills.Length; i++)
            {
                hasSkillProgress |= !string.IsNullOrWhiteSpace(equippedSkills[i]);
            }

            if (hasSkillProgress)
            {
                inventory?.LoadProgress(ownedSkills, equippedSkills);
            }

            ThanhGiongHeroController heroController = stats.GetComponent<ThanhGiongHeroController>();
            if (heroController == null)
            {
                heroController = ThanhGiongHeroController.Ensure(stats.gameObject);
            }
            int savedHero = PlayerPrefs.GetInt(TopDownGame.Core.GamePreferences.Key("TopDownGame.SelectedHero"), (int)HeroCharacterId.ForestWarrior);
            if (!ThanhGiongHeroController.IsHeroUnlocked((HeroCharacterId)savedHero))
            {
                savedHero = (int)HeroCharacterId.ForestWarrior;
                PlayerPrefs.SetInt(TopDownGame.Core.GamePreferences.Key("TopDownGame.SelectedHero"), (int)HeroCharacterId.ForestWarrior);
                PlayerPrefs.Save();
            }
            heroController?.SelectHero((HeroCharacterId)savedHero, false);

            playerProgressApplied = true;
        }

        public static void ResetAllGameProgress()
        {
            PlayerPrefs.DeleteKey(ActiveSaveKey);
            PlayerPrefs.DeleteKey(BackupSaveKey);
            PlayerPrefs.DeleteKey(UnreadableSaveKey);
            PlayerPrefs.DeleteKey(GamePreferences.Key(SaveKey + ".backup"));
            PlayerPrefs.DeleteKey(GamePreferences.Key(SaveKey + ".unreadable"));
            PlayerPrefs.DeleteKey(GamePreferences.Key("TopDownGame.SelectedHero"));
            PlayerPrefs.Save();

            if (Instance != null)
            {
                Instance.BeginNewGame();
            }
        }

        public void AddGold(int amount)
        {
            gold = Mathf.Max(0, gold + amount);
        }

        public void AddHunterEssence(int amount)
        {
            if (amount <= 0) return;
            hunterEssence = Mathf.Max(0, hunterEssence + amount);
            HunterEssenceChanged?.Invoke(hunterEssence);
        }

        public int GetEnhancementLevel(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return 0;
            foreach (EquipmentEnhancementProgress progress in equipmentEnhancements)
            {
                if (progress != null && string.Equals(progress.itemId, itemId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return Mathf.Max(0, progress.level);
                }
            }
            return 0;
        }

        public static int EnhancementEssenceCost(int currentLevel)
        {
            int level = Mathf.Clamp(currentLevel, 0, 100);
            return 10 + level * 8 + level * level * 2;
        }

        public bool TryEnhanceEquipment(string itemId, int maximumLevel,
            out int spentEssence)
        {
            spentEssence = 0;
            if (!HasItem(itemId)) return false;
            int currentLevel = GetEnhancementLevel(itemId);
            int cap = Mathf.Max(1, maximumLevel);
            if (currentLevel >= cap) return false;
            int cost = EnhancementEssenceCost(currentLevel);
            if (hunterEssence < cost) return false;

            EquipmentEnhancementProgress target = null;
            foreach (EquipmentEnhancementProgress progress in equipmentEnhancements)
            {
                if (progress != null && string.Equals(progress.itemId, itemId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    target = progress;
                    break;
                }
            }
            if (target == null)
            {
                target = new EquipmentEnhancementProgress { itemId = itemId };
                equipmentEnhancements.Add(target);
            }

            hunterEssence -= cost;
            target.level = currentLevel + 1;
            spentEssence = cost;
            HunterEssenceChanged?.Invoke(hunterEssence);
            SaveProgress();
            return true;
        }

        public void AddItem(string itemId)
        {
            if (!string.IsNullOrWhiteSpace(itemId))
            {
                items.Add(itemId);
            }
        }

        public void AddUniqueItem(string itemId)
        {
            if (!string.IsNullOrWhiteSpace(itemId) && !items.Contains(itemId))
            {
                items.Add(itemId);
            }
        }

        public void UnlockRegion(string sceneName)
        {
            if (!string.IsNullOrWhiteSpace(sceneName) &&
                !unlockedRegions.Contains(sceneName))
            {
                unlockedRegions.Add(sceneName);
                SaveProgress();
            }
        }

        public bool IsRegionUnlocked(string sceneName)
        {
            return !string.IsNullOrWhiteSpace(sceneName) &&
                unlockedRegions.Contains(sceneName);
        }

        public void SetSafeRespawn(string sceneName, Vector3 position)
        {
            if (string.IsNullOrWhiteSpace(sceneName) || sceneName == "Lobby") return;
            safeRespawnScene = sceneName;
            safeRespawnPosition = position;
            hasSafeRespawn = true;
            UnlockRegion(sceneName);
        }

        public bool HasItem(string itemId)
        {
            return !string.IsNullOrWhiteSpace(itemId) && items.Contains(itemId);
        }

        public void SetEquippedWeapon(string itemId)
        {
            SetEquippedItem(EquipmentSlot.Weapon, itemId);
        }

        public string GetEquippedItemId(EquipmentSlot slot)
        {
            return slot switch
            {
                EquipmentSlot.Helmet => equippedHelmetId,
                EquipmentSlot.Armor => equippedArmorId,
                EquipmentSlot.Pants => equippedPantsId,
                EquipmentSlot.Necklace => equippedNecklaceId,
                EquipmentSlot.Spirit => equippedSpiritId,
                _ => equippedWeaponId
            };
        }

        public void SetEquippedItem(EquipmentSlot slot, string itemId)
        {
            if (!string.IsNullOrWhiteSpace(itemId) && !HasItem(itemId))
            {
                return;
            }

            itemId ??= string.Empty;
            switch (slot)
            {
                case EquipmentSlot.Helmet:
                    equippedHelmetId = itemId;
                    break;
                case EquipmentSlot.Armor:
                    equippedArmorId = itemId;
                    break;
                case EquipmentSlot.Pants:
                    equippedPantsId = itemId;
                    break;
                case EquipmentSlot.Necklace:
                    equippedNecklaceId = itemId;
                    break;
                case EquipmentSlot.Spirit:
                    equippedSpiritId = itemId;
                    break;
                default:
                    equippedWeaponId = itemId;
                    break;
            }
        }

        public void InitializeChest(IEnumerable<string> startingItems)
        {
            if (chestInitialized)
            {
                return;
            }

            chestInitialized = true;
            chestItems.Clear();
            if (startingItems == null)
            {
                return;
            }

            foreach (string itemId in startingItems)
            {
                if (!string.IsNullOrWhiteSpace(itemId) && !chestItems.Contains(itemId))
                {
                    chestItems.Add(itemId);
                }
            }
        }

        public bool MoveItemToChest(string itemId)
        {
            if (!HasItem(itemId) || chestItems.Contains(itemId))
            {
                return false;
            }

            items.Remove(itemId);
            chestItems.Add(itemId);
            ClearEquippedItem(itemId);
            return true;
        }

        public bool MoveItemFromChest(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId) || !chestItems.Remove(itemId))
            {
                return false;
            }

            AddUniqueItem(itemId);
            return true;
        }

        private void ClearEquippedItem(string itemId)
        {
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
            {
                if (string.Equals(GetEquippedItemId(slot), itemId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    SetEquippedItem(slot, string.Empty);
                }
            }
        }

        public bool CampaignCompleted => campaignCompleted;
        internal bool HasDefeatedForestGuardian => IsBossDefeated(ForestGuardianId) || IsBossDefeated("ForestGuardian");
        internal bool CanCompleteCampaign => !campaignCompleted && !NeedsSaveRecovery && HasDefeatedForestGuardian;

        internal bool CompleteCampaign()
        {
            if (!CanCompleteCampaign) return false;
            campaignCompleted = true;
            SaveProgress();
            return true;
        }

        public bool IsBossDefeated(string bossId)
        {
            return defeatedBosses.Contains(bossId);
        }

        public void MarkBossDefeated(string bossId)
        {
            if (!string.IsNullOrWhiteSpace(bossId) && !defeatedBosses.Contains(bossId))
            {
                defeatedBosses.Add(bossId);
            }
        }

        private void NormalizeCollections()
        {
            items ??= new List<string>();
            ownedSkills ??= new List<SkillProgress>();
            equipmentEnhancements ??= new List<EquipmentEnhancementProgress>();
            defeatedBosses ??= new List<string>();
            chestItems ??= new List<string>();
            unlockedRegions ??= new List<string>();
            if (!unlockedRegions.Contains("Lobby")) unlockedRegions.Add("Lobby");
            if (!unlockedRegions.Contains("Map01")) unlockedRegions.Add("Map01");

            if (equippedSkills == null || equippedSkills.Length != 4)
            {
                Array.Resize(ref equippedSkills, 4);
            }

            for (int i = 0; i < equippedSkills.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(equippedSkills[i]))
                {
                    equippedSkills[i] = string.Empty;
                }
            }
        }

        private static string ActiveSaveKey => GamePreferences.Key(SaveKey);
        private static string BackupSaveKey => ActiveSaveKey + ".Backup";
        private static string UnreadableSaveKey => ActiveSaveKey + ".Unreadable";

    }
}
