using System;
using System.Collections.Generic;
using TopDownGame.Player;
using UnityEngine;

namespace TopDownGame.Save
{
    public enum ProgressLoadStatus
    {
        Missing,
        Ready,
        RecoveryAvailable,
        Unreadable,
        Recovered
    }

    /// <summary>Parses v1 saves away from the live manager so rejected or incomplete data cannot partially change a running campaign.</summary>
    [Serializable]
    public sealed class ProgressSnapshot
    {
        private const int MissingLegacyStarterHero = -1;

        // These core fields existed in the original v1 save. Sentinels reject
        // unrelated JSON objects instead of treating them as a fresh campaign.
        public string currentMap;
        public float currentHealth = float.NaN;
        public float maxHealth = float.NaN;
        public float currentMana = float.NaN;
        public bool campaignVitalsInitialized;
        public int gold = -1;
        public int healingPotions;
        public int manaTonics;
        public int travelRations;
        public int wardCharms;
        public int[] lisaMaterials = new int[LobbyGoods.MaterialCount];
        public float merchantWardSeconds;
        public LobbyGoodId quickLobbyGood;
        public bool ownsTravelMount;

        public float baseDamage = float.NaN;
        public float armor = float.NaN;
        public float cooldownRate = float.NaN;
        public int playerLevel = 1;
        public int experience;
        public int potentialPoints, vitalityPoints, powerPoints, guardPoints, hastePoints;
        public bool potentialInitialized;
        public int hunterEssence;
        public List<GameProgressManager.EquipmentEnhancementProgress> equipmentEnhancements = new List<GameProgressManager.EquipmentEnhancementProgress>();
        public List<string> items = new List<string>();
        public List<GameProgressManager.SkillProgress> ownedSkills = new List<GameProgressManager.SkillProgress>();
        public string[] equippedSkills = new string[4];
        public List<string> defeatedBosses = new List<string>();
        public bool campaignCompleted;
        public string equippedWeaponId, equippedHelmetId, equippedArmorId, equippedPantsId, equippedNecklaceId;
        public string equippedSpiritId = string.Empty;
        public List<string> chestItems = new List<string>();
        public bool chestInitialized;
        public List<string> unlockedRegions = new List<string>();
        public string safeRespawnScene;
        public Vector3 safeRespawnPosition;
        public bool hasSafeRespawn;
        public bool tutorialInitialized, tutorialCompleted;
        public int selectedHero = 0;
        public int legacyStarterHero = MissingLegacyStarterHero;
        [NonSerialized] public bool needsMigration;

        public static bool TryDeserialize(string json, out ProgressSnapshot snapshot)
        {
            snapshot = null;
            if (string.IsNullOrWhiteSpace(json)) return false;
            string trimmed = json.Trim();
            if (!trimmed.StartsWith("{", StringComparison.Ordinal) || !trimmed.EndsWith("}", StringComparison.Ordinal)) return false;
            try
            {
                var candidate = new ProgressSnapshot();
                JsonUtility.FromJsonOverwrite(trimmed, candidate);
                if (!candidate.ValidateAndNormalize()) return false;
                snapshot = candidate;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private bool ValidateAndNormalize()
        {
            if (string.IsNullOrWhiteSpace(currentMap) || !Finite(maxHealth) || maxHealth <= 0 ||
                !Finite(currentHealth) || currentHealth < 0 || !Finite(currentMana) || currentMana < 0 ||
                !Finite(baseDamage) || baseDamage < 0 || !Finite(armor) || armor < 0 ||
                !Finite(cooldownRate) || cooldownRate <= 0 || gold < 0 || playerLevel < 1 || experience < 0 ||
                potentialPoints < 0 || vitalityPoints < 0 || powerPoints < 0 || guardPoints < 0 || hastePoints < 0 || hunterEssence < 0)
                return false;
            if (hasSafeRespawn && (string.IsNullOrWhiteSpace(safeRespawnScene) ||
                !Finite(safeRespawnPosition.x) || !Finite(safeRespawnPosition.y) || !Finite(safeRespawnPosition.z))) return false;

            items ??= new List<string>();
            ownedSkills ??= new List<GameProgressManager.SkillProgress>();
            equipmentEnhancements ??= new List<GameProgressManager.EquipmentEnhancementProgress>();
            defeatedBosses ??= new List<string>();
            chestItems ??= new List<string>();
            unlockedRegions ??= new List<string>();
            foreach (string item in items) if (string.IsNullOrWhiteSpace(item)) return false;
            foreach (string item in chestItems) if (string.IsNullOrWhiteSpace(item)) return false;
            foreach (var skill in ownedSkills) if (skill == null || string.IsNullOrWhiteSpace(skill.skillId) || skill.level < 1) return false;
            foreach (var equipment in equipmentEnhancements) if (equipment == null || string.IsNullOrWhiteSpace(equipment.itemId) || equipment.level < 0) return false;
            if (equippedSkills == null || equippedSkills.Length != 4) Array.Resize(ref equippedSkills, 4);
            if (!unlockedRegions.Contains("Lobby")) unlockedRegions.Add("Lobby");
            if (!unlockedRegions.Contains("Map01")) unlockedRegions.Add("Map01");

            needsMigration = !potentialInitialized || !tutorialInitialized;
            MigrateExperimentalVitals();
            ClampCount(ref healingPotions, LobbyServiceRules.PotionCapacity);
            ClampCount(ref manaTonics, LobbyGoods.ManaTonicCapacity);
            ClampCount(ref travelRations, LobbyGoods.TravelRationCapacity);
            ClampCount(ref wardCharms, LobbyGoods.WardCharmCapacity);
            if (lisaMaterials == null || lisaMaterials.Length != LobbyGoods.MaterialCount)
            {
                Array.Resize(ref lisaMaterials, LobbyGoods.MaterialCount);
                needsMigration = true;
            }
            for (int index = 0; index < lisaMaterials.Length; index++)
                ClampCount(ref lisaMaterials[index], LobbyGoods.MaterialCapacity);
            if (!Finite(merchantWardSeconds) || merchantWardSeconds < 0f || merchantWardSeconds > LobbyGoods.WardSeconds)
            {
                merchantWardSeconds = Finite(merchantWardSeconds)
                    ? Mathf.Clamp(merchantWardSeconds, 0f, LobbyGoods.WardSeconds)
                    : 0f;
                needsMigration = true;
            }

            if (!LobbyGoods.TryGet(quickLobbyGood, out var quickGood) || quickGood.IsMaterial)
            {
                quickLobbyGood = LobbyGoodId.HealingPotion;
                needsMigration = true;
            }

            if (!potentialInitialized)
            {
                potentialPoints = Mathf.Max(0, playerLevel - 1);
                potentialInitialized = true;
            }
            if (!tutorialInitialized)
            {
                tutorialInitialized = true;
                tutorialCompleted = true;
            }

            if (!ThanhGiongHeroController.IsSupportedHero((HeroCharacterId)selectedHero))
            {
                selectedHero = (int)HeroCharacterId.ForestWarrior;
                needsMigration = true;
            }

            // Older campaigns allowed any starter. Preserve their selected hero
            // when this field is absent, then persist the entitlement separately.
            if (legacyStarterHero == MissingLegacyStarterHero)
            {
                legacyStarterHero = selectedHero;
                needsMigration = true;
            }
            else if (!ThanhGiongHeroController.IsSupportedHero((HeroCharacterId)legacyStarterHero))
            {
                legacyStarterHero = (int)HeroCharacterId.ForestWarrior;
                needsMigration = true;
            }

            // These keys stored levels for the retired hero. Keep the other
            // heroes' progression and ordinary skill equipment intact.
            if (ownedSkills.RemoveAll(skill => IsRetiredHeroSkill(skill.skillId)) > 0)
                needsMigration = true;
            for (int slot = 0; slot < equippedSkills.Length; slot++)
            {
                if (!IsRetiredHeroSkill(equippedSkills[slot]))
                    continue;
                equippedSkills[slot] = string.Empty;
                needsMigration = true;
            }

            return true;
        }

        private void MigrateExperimentalVitals()
        {
            if (campaignVitalsInitialized || maxHealth < PlayerStats.ExperimentalMaxHealth) return;

            float oldMaxHealth = maxHealth;
            maxHealth -= PlayerStats.ExperimentalHealthBonus;
            // The saved maximum excludes potential and equipment. Preserve any
            // health above that base and scale damage within the base pool.
            currentHealth = currentHealth > oldMaxHealth
                ? maxHealth + (currentHealth - oldMaxHealth)
                : maxHealth * (currentHealth / oldMaxHealth);
            currentMana = PlayerStats.DefaultMaxMana * Mathf.Clamp01(currentMana / PlayerStats.ExperimentalMaxMana);
            campaignVitalsInitialized = true;
            needsMigration = true;
        }

        private void ClampCount(ref int quantity, int capacity)
        {
            int clamped = Mathf.Clamp(quantity, 0, capacity);
            if (quantity == clamped) return;
            quantity = clamped;
            needsMigration = true;
        }

        private static bool IsRetiredHeroSkill(string id)
            => id is "KOA_Skill_0" or "KOA_Skill_1" or "KOA_Skill_2" or "KOA_Skill_3";

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
