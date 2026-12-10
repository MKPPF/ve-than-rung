using System.Collections;
using System.Collections.Generic;
using TopDownGame.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TopDownGame.Skills
{
    public sealed class SkillManager : MonoBehaviour
    {
        [SerializeField] private SkillData[] skillDatabase;

        private readonly SkillCooldown cooldown = new SkillCooldown();
        private readonly Dictionary<SkillId, SkillBase> skillComponents =
            new Dictionary<SkillId, SkillBase>();
        private SkillInventory inventory;
        private PlayerStats stats;
        private PlayerInteraction interaction;
        private PlayerMovement movement;
        private PlayerCharacterAnimator characterAnimator;
        private PlayerHealth health;
        private PlayerCombat combat;
        private ThanhGiongHeroController thanhGiongHero;
        private int nextAutoSkillSlot;
        private SkillCastController castController;
        public bool IsCasting => (castController != null && castController.IsCasting) ||
            (thanhGiongHero != null && thanhGiongHero.IsExecutingSkill);
        public bool BlocksAutoCombatMovement => IsCasting;
        public const float CastWindup = 0.12f;

        public SkillCooldown Cooldowns => cooldown;
        public SkillInventory Inventory => inventory;

        private void Awake()
        {
            castController=GetComponent<SkillCastController>();
            if(castController==null) castController=gameObject.AddComponent<SkillCastController>();
            inventory = GetComponent<SkillInventory>();
            stats = GetComponent<PlayerStats>();
            interaction = GetComponent<PlayerInteraction>();
            movement = GetComponent<PlayerMovement>();
            characterAnimator = GetComponent<PlayerCharacterAnimator>();
            health = GetComponent<PlayerHealth>();
            combat = GetComponent<PlayerCombat>();
            thanhGiongHero = GetComponent<ThanhGiongHeroController>();

            foreach (SkillBase component in GetComponents<SkillBase>())
            {
                if (component != null && component.Data != null)
                {
                    skillComponents[component.Data.Id] = component;
                }
            }
        }

        private void Start()
        {
            if (skillDatabase == null)
            {
                return;
            }

            foreach (SkillData data in skillDatabase)
            {
                if (data == null)
                {
                    continue;
                }

                if (skillComponents.TryGetValue(data.Id, out SkillBase component))
                {
                    component.Initialize(data, Mathf.Max(1, inventory.GetLevel(data.Id.ToString())));
                }
            }
        }

        public void RefreshSkills()
        {
            if (skillDatabase == null || inventory == null)
            {
                return;
            }

            foreach (SkillData data in skillDatabase)
            {
                if (data != null && skillComponents.TryGetValue(data.Id, out SkillBase component))
                {
                    component.Initialize(data, Mathf.Max(1, inventory.GetLevel(data.Id.ToString())));
                }
            }
        }

        private void Update()
        {
            if (TopDownGame.Core.GameplayState.IsInputBlocked || Time.timeScale <= 0f) return;
            if (Keyboard.current == null || inventory == null)
            {
                return;
            }

            TryCast(0, Keyboard.current.qKey.wasPressedThisFrame);
            TryCast(1, Keyboard.current.eKey.wasPressedThisFrame);
            TryCast(2, Keyboard.current.rKey.wasPressedThisFrame);
            TryCast(3, Keyboard.current.fKey.wasPressedThisFrame);
        }

        public bool TryAutoCast(Vector2 targetPosition, float targetDistance)
        {
            if (TopDownGame.Core.GameplayState.IsInputBlocked || Time.timeScale <= 0f) return false;
            if (stats == null) stats = GetComponent<PlayerStats>();
            if (inventory == null) inventory = GetComponent<SkillInventory>();
            if (thanhGiongHero == null)
            {
                thanhGiongHero = GetComponent<ThanhGiongHeroController>();
            }
            bool isCustomHero = thanhGiongHero != null && thanhGiongHero.IsCustomHeroActive;
            int slotCount = isCustomHero ? 4 : (inventory != null ? inventory.Slots.Count : 0);
            if (stats == null || slotCount == 0 || (!isCustomHero && inventory == null))
            {
                return false;
            }

            Vector2 targetDirection = targetPosition - (Vector2)transform.position;
            if (targetDirection.sqrMagnitude > 0.001f)
            {
                combat?.SetAimDirection(targetDirection);
            }

            if (isCustomHero)
                return thanhGiongHero.TryAutoCastCombatSkill(targetPosition, targetDistance);

            // Defensive skills are conditional so auto mode does not waste
            // healing at full health or shielding when no enemy is threatening.
            if (!isCustomHero)
            {
                for (int i = 0; i < slotCount; i++)
                {
                    SkillData data = GetSkillData(i);
                    if (data == null || !ShouldAutoCastUtility(data.Id,
                        targetDistance))
                    {
                        continue;
                    }

                    if (TryCastSlot(i, true, targetPosition))
                    {
                        nextAutoSkillSlot = (i + 1) % slotCount;
                        return true;
                    }
                }
            }

            // Rotate through offensive slots instead of always consuming the
            // first ready skill. This lets Q/E/R/F all participate in combat.
            for (int offset = 0; offset < slotCount; offset++)
            {
                int slotIndex = (nextAutoSkillSlot + offset) % slotCount;
                SkillData data = GetSkillData(slotIndex);
                if (data == null || (!isCustomHero && IsUtilitySkill(data.Id)))
                {
                    continue;
                }

                int skillLevel = isCustomHero
                    ? thanhGiongHero.GetEffectiveSkillLevel(slotIndex)
                    : inventory.Slots[slotIndex].level;
                if (targetDistance > Mathf.Max(0.75f, EffectiveRange(data, skillLevel)))
                {
                    continue;
                }

                if (TryCastSlot(slotIndex, true, targetPosition))
                {
                    nextAutoSkillSlot = (slotIndex + 1) % slotCount;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Checks if any equipped offensive skill (Q/E/R/F) is ready off cooldown and has sufficient mana,
        /// but the target enemy is currently beyond that skill's effective range so auto-combat should move closer.
        /// </summary>
        public bool HasReadyOffensiveSkillOutOfRange(float targetDistance, out float desiredRange)
        {
            desiredRange = 0f;
            if (stats == null) stats = GetComponent<PlayerStats>();
            if (inventory == null) inventory = GetComponent<SkillInventory>();
            if (TopDownGame.Core.GameplayState.IsInputBlocked || Time.timeScale <= 0f || IsCasting || stats == null)
            {
                return false;
            }

            if (thanhGiongHero == null)
            {
                thanhGiongHero = GetComponent<ThanhGiongHeroController>();
            }
            bool isCustomHero = thanhGiongHero != null && thanhGiongHero.IsCustomHeroActive;
            int slotCount = isCustomHero ? 4 : (inventory != null ? inventory.Slots.Count : 0);
            if (slotCount == 0 || (!isCustomHero && inventory == null))
            {
                return false;
            }

            for (int offset = 0; offset < slotCount; offset++)
            {
                int slotIndex = (nextAutoSkillSlot + offset) % slotCount;
                SkillData data = GetSkillData(slotIndex);
                if (data == null || (!isCustomHero && IsUtilitySkill(data.Id)))
                {
                    continue;
                }

                if (GetCooldownRemaining(slotIndex) > 0.001f || stats.CurrentMana < data.ManaCost)
                {
                    continue;
                }

                if (!isCustomHero)
                {
                    SkillSlot slot = inventory.Slots[slotIndex];
                    if (slot.IsEmpty) continue;
                    SkillId id = ParseId(slot.skillId);
                    if (!skillComponents.TryGetValue(id, out SkillBase comp) || !comp.IsInitialized)
                    {
                        continue;
                    }
                }

                int skillLevel = isCustomHero
                    ? thanhGiongHero.GetEffectiveSkillLevel(slotIndex)
                    : inventory.Slots[slotIndex].level;
                float range = Mathf.Max(0.75f, EffectiveRange(data, skillLevel));
                if (targetDistance > range)
                {
                    desiredRange = range;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// A gesture selects an equipped slot without synthesizing keyboard E,
        /// so nearby interactions do not swallow the second gesture skill.
        /// The regular cast pipeline still owns mana, cooldown and alive checks.
        /// </summary>
        public bool TryCastFromGesture(int slotIndex, Vector2 direction)
        {
            SkillData data = GetSkillData(slotIndex);
            if (data == null || direction.sqrMagnitude <= 0.001f ||
                TopDownGame.Core.GameplayState.ModalClosedThisFrame) return false;
            combat?.SetAimDirection(direction);
            float range = ResolveCastRange(data, slotIndex);
            Vector2 target = (Vector2)transform.position + direction.normalized * range;
            return TryCastSlot(slotIndex, true, target);
        }

        /// <summary>Dispatches a touch skill independently of interaction and aims within its effective range.</summary>
        public bool TryCastFromTouch(int slotIndex)
        {
            SkillData data = GetSkillData(slotIndex);
            if (data == null || TopDownGame.Core.GameplayState.ModalClosedThisFrame) return false;
            float range = ResolveCastRange(data, slotIndex);
            Vector2 target = combat != null ? combat.GetTouchTarget(range) :
                (Vector2)transform.position + Vector2.down * range;
            return TryCastSlot(slotIndex, true, target);
        }

        private float ResolveCastRange(SkillData data, int slotIndex) =>
            thanhGiongHero?.IsCustomHeroActive == true
                ? data.RangeAtLevel(thanhGiongHero.GetEffectiveSkillLevel(slotIndex))
                : EffectiveRange(data, inventory.Slots[slotIndex].level);

        public float GetCooldownRemaining(int slotIndex)
        {
            if (thanhGiongHero == null)
            {
                thanhGiongHero = GetComponent<ThanhGiongHeroController>();
            }
            if (thanhGiongHero != null && thanhGiongHero.IsCustomHeroActive)
            {
                return thanhGiongHero.GetSlotCooldownRemaining(slotIndex);
            }

            if (inventory == null || slotIndex < 0 || slotIndex >= inventory.Slots.Count ||
                inventory.Slots[slotIndex].IsEmpty)
            {
                return 0f;
            }

            return cooldown.Remaining(ParseId(inventory.Slots[slotIndex].skillId));
        }

        public float GetCooldownDuration(int slotIndex)
        {
            if (thanhGiongHero == null)
            {
                thanhGiongHero = GetComponent<ThanhGiongHeroController>();
            }
            if (thanhGiongHero != null && thanhGiongHero.IsCustomHeroActive)
            {
                float tracked = thanhGiongHero.GetSlotCooldownDuration(slotIndex);
                if (tracked > 0f)
                {
                    return tracked;
                }
                SkillData heroData = thanhGiongHero.GetActiveHeroSkillData(slotIndex);
                return heroData != null
                    ? EffectiveCooldown(heroData, thanhGiongHero.GetEffectiveSkillLevel(slotIndex))
                    : 0f;
            }

            SkillData data = GetSkillData(slotIndex);
            return data != null ? EffectiveCooldown(data,
                inventory.Slots[slotIndex].level) : 0f;
        }

        public SkillData GetSkillData(string skillId)
        {
            if (skillDatabase == null || string.IsNullOrWhiteSpace(skillId))
            {
                return null;
            }

            SkillId id = ParseId(skillId);
            foreach (SkillData data in skillDatabase)
            {
                if (data != null && data.Id == id) return data;
            }
            return null;
        }

        public SkillData GetSkillData(int slotIndex)
        {
            if (thanhGiongHero == null)
            {
                thanhGiongHero = GetComponent<ThanhGiongHeroController>();
            }
            if (thanhGiongHero != null && thanhGiongHero.IsCustomHeroActive)
            {
                return thanhGiongHero.GetActiveHeroSkillData(slotIndex);
            }

            return GetEquippedSkillData(slotIndex);
        }

        /// <summary>Reads the Forest Warrior's equipped skill while any hero is active.</summary>
        public SkillData GetEquippedSkillData(int slotIndex)
        {
            if (inventory == null || slotIndex < 0 || slotIndex >= inventory.Slots.Count)
            {
                return null;
            }

            SkillSlot slot = inventory.Slots[slotIndex];
            return slot == null || slot.IsEmpty ? null : GetSkillData(slot.skillId);
        }

        private void TryCast(int slotIndex, bool pressed)
        {
            if (pressed)
            {
                TryCastSlot(slotIndex, false, null);
            }
        }

        private bool TryCastSlot(int slotIndex, bool ignoreInteraction,
            Vector2? targetPosition)
        {
            if (thanhGiongHero == null)
            {
                thanhGiongHero = GetComponent<ThanhGiongHeroController>();
            }
            bool isCustomHero = thanhGiongHero != null && thanhGiongHero.IsCustomHeroActive;
            int maxSlots = isCustomHero ? 4 : (inventory != null ? inventory.Slots.Count : 0);

            if (GetComponent<PlayerDodge>()?.IsDodging == true || IsCasting || castController==null || !castController.isActiveAndEnabled ||
                !isActiveAndEnabled || (!isCustomHero && inventory == null) || stats == null ||
                (health != null && !health.IsAlive) ||
                TopDownGame.Core.GameplayState.IsInputBlocked || Time.timeScale <= 0f ||
                slotIndex < 0 || slotIndex >= maxSlots)
            {
                return false;
            }

            if (!ignoreInteraction && slotIndex == 1 && interaction != null &&
                interaction.HasTarget)
            {
                return false;
            }

            if (isCustomHero)
            {
                Camera camera = Camera.main;
                if (!targetPosition.HasValue && camera != null && Mouse.current != null)
                    targetPosition = (Vector2)camera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                return thanhGiongHero.TryCastActiveHeroSkill(slotIndex, targetPosition, ~0);
            }

            SkillSlot slot = inventory.Slots[slotIndex];
            if (slot.IsEmpty)
            {
                return false;
            }

            SkillId id = ParseId(slot.skillId);
            if (!skillComponents.TryGetValue(id, out SkillBase skill) ||
                !skill.IsInitialized || !cooldown.IsReady(id))
            {
                return false;
            }

            SkillData data = skill.Data;
            if (!stats.SpendMana(data.ManaCost))
            {
                return false;
            }

            Vector2 aim = combat != null ? combat.AimDirection : Vector2.right;
            Vector2 point = targetPosition ?? (Camera.main != null && Mouse.current != null
                ? (Vector2)Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue())
                : (Vector2)transform.position + aim * data.Range);
            if ((point - (Vector2)transform.position).sqrMagnitude > 0.001f)
                aim = (point - (Vector2)transform.position).normalized;
            cooldown.Start(id, EffectiveCooldown(data, slot.level),
                stats.CooldownRate);
            castController.Begin(skill, slot.level, point, aim);
            return true;
        }

        private void OnDisable()
        {
            castController?.Cancel();
        }

        private static float EffectiveCooldown(SkillData data, int skillLevel)
        {
            if (data == null) return 0f;
            return data.Cooldown / (1f + Mathf.Max(0, skillLevel - 1) * 0.04f);
        }

        private static float EffectiveRange(SkillData data, int skillLevel)
        {
            if (data == null) return 0f;
            return data.Range * (1f + Mathf.Max(0, skillLevel - 1) * 0.1f);
        }

        private bool ShouldAutoCastUtility(SkillId id, float targetDistance)
        {
            if (id == SkillId.Healing)
            {
                return health != null && health.IsAlive &&
                    health.CurrentHealth <= stats.MaxHealth * 0.55f;
            }

            return id == SkillId.Shield && targetDistance <= 3f &&
                health != null && health.IsAlive &&
                health.CurrentHealth <= stats.MaxHealth * 0.8f;
        }

        private static bool IsUtilitySkill(SkillId id)
        {
            return id == SkillId.Healing || id == SkillId.Shield;
        }

        private static SkillId ParseId(string id)
        {
            return System.Enum.TryParse(id, true, out SkillId result)
                ? result
                : SkillId.Fireball;
        }
    }
}
