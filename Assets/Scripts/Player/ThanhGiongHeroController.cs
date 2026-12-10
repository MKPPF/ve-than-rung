using System;
using System.Collections;
using System.Collections.Generic;
using TopDownGame.Combat;
using TopDownGame.Core;
using TopDownGame.Enemies;
using TopDownGame.Skills;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TopDownGame.Player
{
    public enum HeroCharacterId
    {
        ForestWarrior = 0,
        ThanhGiong = 1,
        SonTinh = 2,
        AnDuongVuong = 3
    }

    /// <summary>Owns hero selection, the active combat kit and its short-lived action state.</summary>
    [DefaultExecutionOrder(120)]
    public sealed partial class ThanhGiongHeroController : MonoBehaviour
    {
        private const string PreferenceKey = "TopDownGame.SelectedHero";
        private const int RetiredKoalaokeId = 4;
        private const int RetiredMyChauId = 5;

        public static bool UnlockAllHeroesForTesting
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return string.Equals(Environment.GetEnvironmentVariable("TOPDOWN_DEMO_UNLOCK_HEROES"),
                    "1", StringComparison.Ordinal);
#else
                return false;
#endif
            }
        }

        [Header("Hero Selection")]
        [SerializeField] private HeroCharacterId currentHero = HeroCharacterId.ForestWarrior;

        [Header("Thanh Giong — Iron Sword Normal Attack")]
        [SerializeField, Min(0.5f)] private float ironSwordRange = 1.95f;
        [SerializeField, Range(30f, 180f)] private float ironSwordArc = 125f;
        [SerializeField, Min(0.5f)] private float ironSwordDamageMultiplier = 1.25f;
        [SerializeField, Min(0f)] private float ironSwordKnockback = 4.5f;

        [Header("Son Tinh — Stone Fist Normal Attack")]
        [SerializeField, Min(0.5f)] private float sonTinhPunchRange = 2.05f;
        [SerializeField, Range(30f, 180f)] private float sonTinhPunchArc = 120f;
        [SerializeField, Min(0.5f)] private float sonTinhPunchDamageMultiplier = 1.3f;
        [SerializeField, Min(0f)] private float sonTinhPunchKnockback = 4.8f;

        [Header("An Duong Vuong — No Than Lien Chau Normal Attack")]
        [SerializeField, Min(0.5f)] private float anDuongVuongAttackRange = 5.4f;
        [SerializeField, Range(20f, 180f)] private float anDuongVuongAttackArc = 45f;
        [SerializeField, Min(0.5f)] private float anDuongVuongDamageMultiplier = 1.25f;
        [SerializeField, Min(0f)] private float anDuongVuongKnockback = 4.2f;

        private PlayerMovement movement;
        private PlayerCharacterAnimator characterAnimator;
        private PlayerStats stats;
        private PlayerHealth health;
        private PlayerCombat combat;
        private SkillInventory skillInventory;
        private SpriteRenderer visualRenderer;
        private Sprite defaultSpriteSnapshot;
        private bool capturedDefaultSprite;

        private SkillData[] thanhGiongSkills;
        private SkillData[] sonTinhSkills;
        private SkillData[] anDuongVuongSkills;
        private const int HeroSkillSlots = 4;
        private const int HeroCount = (int)HeroCharacterId.AnDuongVuong + 1;
        private readonly float[,] slotCooldownEndTimes = new float[HeroCount, HeroSkillSlots];
        private readonly float[,] slotCooldownDurations = new float[HeroCount, HeroSkillSlots];
        private float swordPoseUntil;
        private float bambooPoseUntil;
        private SonTinhPose activeSonTinhPose = SonTinhPose.Locomotion;
        private float sonTinhPoseUntil;
        private AnDuongVuongPose activeAnDuongVuongPose = AnDuongVuongPose.Locomotion;
        private float anDuongVuongPoseUntil;
        private float strideTimer;
        private bool isExecutingSkill;
        private bool usesHumanAnimator;
        private bool ownsChargeMovement;
        private ThanhGiongVfx activeChargeTrail;
        private GameObject heroGuardVisual;
        private bool ownsSkillMovementLock;

        public HeroCharacterId CurrentHero => currentHero;
        public bool IsThanhGiongActive => currentHero == HeroCharacterId.ThanhGiong;
        public bool IsSonTinhActive => currentHero == HeroCharacterId.SonTinh;
        public bool IsAnDuongVuongActive => currentHero == HeroCharacterId.AnDuongVuong;
        public bool IsCustomHeroActive => IsThanhGiongActive || IsSonTinhActive || IsAnDuongVuongActive;
        public bool IsExecutingSkill => isExecutingSkill;
        internal bool HasHumanAnimator => usesHumanAnimator;

        public float IronSwordRange => ironSwordRange;
        public float IronSwordArc => ironSwordArc;
        public float IronSwordDamageMultiplier => ironSwordDamageMultiplier;
        public float IronSwordKnockback => ironSwordKnockback;

        public float CustomNormalAttackRange => currentHero switch
        {
            HeroCharacterId.AnDuongVuong => anDuongVuongAttackRange,
            HeroCharacterId.SonTinh => sonTinhPunchRange,
            _ => ironSwordRange
        };
        public float CustomNormalAttackArc => currentHero switch
        {
            HeroCharacterId.AnDuongVuong => anDuongVuongAttackArc,
            HeroCharacterId.SonTinh => sonTinhPunchArc,
            _ => ironSwordArc
        };
        public float CustomNormalAttackDamageMultiplier => currentHero switch
        {
            HeroCharacterId.AnDuongVuong => anDuongVuongDamageMultiplier,
            HeroCharacterId.SonTinh => sonTinhPunchDamageMultiplier,
            _ => ironSwordDamageMultiplier
        };
        public float CustomNormalAttackKnockback => currentHero switch
        {
            HeroCharacterId.AnDuongVuong => anDuongVuongKnockback,
            HeroCharacterId.SonTinh => sonTinhPunchKnockback,
            _ => ironSwordKnockback
        };

        public event Action<HeroCharacterId> HeroChanged;

        public static ThanhGiongHeroController Ensure(GameObject player)
        {
            if (player == null)
            {
                return null;
            }

            ThanhGiongHeroController controller = player.GetComponent<ThanhGiongHeroController>();
            if (controller == null)
            {
                controller = player.AddComponent<ThanhGiongHeroController>();
            }

            return controller;
        }

        internal static bool IsSupportedHero(HeroCharacterId hero)
            => (uint)hero <= (uint)HeroCharacterId.AnDuongVuong;

        internal static bool IsRetiredHero(int id) => id is RetiredKoalaokeId or RetiredMyChauId;

        public static bool CanStartNewGameWith(HeroCharacterId hero)
            => IsSupportedHero(hero) && (hero == HeroCharacterId.ForestWarrior || UnlockAllHeroesForTesting);

        public static bool IsHeroUnlocked(HeroCharacterId hero)
            => IsSupportedHero(hero) && (UnlockAllHeroesForTesting || IsHeroUnlockedByProgression(hero) ||
                TopDownGame.Save.GameProgressManager.Instance?.LegacyStarterHero == hero);

        public static string UnlockHint(HeroCharacterId hero) => hero switch
        {
            HeroCharacterId.ThanhGiong => "Mở Lãnh Địa Vệ Thần",
            HeroCharacterId.SonTinh => "Mở Hang Pha Lê",
            HeroCharacterId.AnDuongVuong => "Hạ Vệ Thần Rừng hoặc mở Hang Pha Lê",
            _ => "Nhân vật khởi đầu"
        };

        private static bool IsHeroUnlockedByProgression(HeroCharacterId hero)
        {
            if (hero == HeroCharacterId.ForestWarrior)
            {
                return true;
            }

            TopDownGame.Save.GameProgressManager progress = TopDownGame.Save.GameProgressManager.Instance;
            if (progress == null)
            {
                return false;
            }

            if (hero == HeroCharacterId.ThanhGiong)
            {
                return progress.HasDefeatedForestGuardian ||
                       progress.IsRegionUnlocked("BossMap01") ||
                       progress.IsRegionUnlocked("CaveMap01") ||
                       progress.IsRegionUnlocked("RiftMap01");
            }

            if (hero == HeroCharacterId.SonTinh)
            {
                return progress.IsRegionUnlocked("CaveMap01") ||
                       progress.IsRegionUnlocked("RiftMap01");
            }

            if (hero == HeroCharacterId.AnDuongVuong)
            {
                return progress.IsRegionUnlocked("CaveMap01") ||
                       progress.IsRegionUnlocked("RiftMap01") ||
                       progress.HasDefeatedForestGuardian;
            }

            return false;
        }

        public static HeroCharacterId LoadSavedHero()
        {
            string key = GamePreferences.Key(PreferenceKey);
            int raw = PlayerPrefs.GetInt(key, (int)HeroCharacterId.ForestWarrior);
            if (IsRetiredHero(raw))
            {
                PlayerPrefs.SetInt(key, (int)HeroCharacterId.ForestWarrior);
                PlayerPrefs.Save();
                return HeroCharacterId.ForestWarrior;
            }

            HeroCharacterId saved = (HeroCharacterId)raw;
            return IsHeroUnlocked(saved) ? saved : HeroCharacterId.ForestWarrior;
        }

        public static Sprite GetInitialSavedHeroSprite()
        {
            HeroCharacterId saved = LoadSavedHero();
            if (HumanHeroArt.Get(saved) is HumanHeroArt art)
                return art.Walk(Vector2.down, 0f, 0f, out _);

            return saved switch
            {
                HeroCharacterId.ThanhGiong => ThanhGiongVisualFactory.GetMountedHeroSprite(0, false, false),
                HeroCharacterId.SonTinh => SonTinhVisualFactory.GetHeroSprite(0, SonTinhPose.Locomotion),
                HeroCharacterId.AnDuongVuong => AnDuongVuongVisualFactory.GetHeroSprite(0, AnDuongVuongPose.Locomotion),
                _ => null
            };
        }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            characterAnimator = GetComponent<PlayerCharacterAnimator>();
            stats = GetComponent<PlayerStats>();
            health = GetComponent<PlayerHealth>();
            combat = GetComponent<PlayerCombat>();
            skillInventory = GetComponent<SkillInventory>();
            EnsureSkillDefinitions();

            if (Application.isPlaying)
            {
                currentHero = LoadSavedHero();
            }
        }

        public static bool IsCustomHeroSprite(Sprite sprite)
        {
            if (sprite == null || sprite.texture == null)
            {
                return false;
            }

            string texName = sprite.texture.name;
            return texName.IndexOf("ThanhGiong", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   texName.IndexOf("SonTinh", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   texName.IndexOf("AnDuongVuong", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void OnEnable()
        {
            if (health != null) health.Died += CancelSkillExecution;
        }

        private void OnDisable()
        {
            if (health != null) health.Died -= CancelSkillExecution;
            CancelSkillExecution();
        }

        private void CancelSkillExecution()
        {
            StopAllCoroutines();
            EndChargeTrail();
            characterAnimator?.CancelHeroAction();
            health?.ClearHeroGuard();
            if (heroGuardVisual != null)
                Destroy(heroGuardVisual);
            heroGuardVisual = null;
            ReleaseSkillMovement();
            isExecutingSkill = false;
        }

        private void SuspendMovementForCharge()
        {
            ownsChargeMovement = movement != null && movement.enabled;
            if (ownsChargeMovement)
                movement.enabled = false;
        }

        private void EndChargeTrail()
        {
            if (activeChargeTrail != null)
                activeChargeTrail.EndCharge();
            activeChargeTrail = null;
        }

        private void ReleaseChargeMovement()
        {
            if (ownsChargeMovement && movement != null && (health == null || health.IsAlive))
                movement.enabled = true;
            ownsChargeMovement = false;
        }

        private void FinishSkillExecution()
        {
            EndChargeTrail();
            ReleaseSkillMovement();
            isExecutingSkill = false;
            combat?.NotifySkillFinishedForAutoCombat();
        }

        private void ReleaseSkillMovement()
        {
            ReleaseChargeMovement();
            if (ownsSkillMovementLock)
                movement?.ReleaseMovementLock();
            ownsSkillMovementLock = false;
        }

        private void EnsureDefaultSpriteCaptured()
        {
            if (capturedDefaultSprite && defaultSpriteSnapshot != null && !IsCustomHeroSprite(defaultSpriteSnapshot))
            {
                return;
            }

            ResolveVisualRenderer();
            if (defaultSpriteSnapshot != null && !IsCustomHeroSprite(defaultSpriteSnapshot))
            {
                capturedDefaultSprite = true;
                return;
            }

            if (characterAnimator != null && characterAnimator.IdleSprite != null &&
                !IsCustomHeroSprite(characterAnimator.IdleSprite))
            {
                defaultSpriteSnapshot = characterAnimator.IdleSprite;
                capturedDefaultSprite = true;
                return;
            }

            Sprite fw = ForestWarriorVisualFactory.GetHeroPortraitSprite();
            if (fw != null && !IsCustomHeroSprite(fw))
            {
                defaultSpriteSnapshot = fw;
                capturedDefaultSprite = true;
                return;
            }

            if (visualRenderer != null && !IsCustomHeroSprite(visualRenderer.sprite))
            {
                defaultSpriteSnapshot = visualRenderer.sprite;
                capturedDefaultSprite = true;
            }
        }

        private void Start()
        {
            EnsureDefaultSpriteCaptured();
            ApplyHeroVisual(currentHero);
        }

        public void SelectHero(HeroCharacterId hero, bool savePreference = true)
        {
            if (!IsSupportedHero(hero) || (savePreference && !IsHeroUnlocked(hero)))
                return;
            EnsureSkillDefinitions();
            EnsureDefaultSpriteCaptured();

            HeroCharacterId previous = currentHero;
            if (previous != hero)
            {
                if (!IsCustomHeroActive)
                    GetComponent<SkillCastController>()?.Cancel();
                CancelSkillExecution();
            }
            currentHero = hero;
            if (previous != currentHero)
            {
                lastAutoSlot = -1;
                swordPoseUntil = 0f;
                bambooPoseUntil = 0f;
                sonTinhPoseUntil = 0f;
                activeSonTinhPose = SonTinhPose.Locomotion;
                anDuongVuongPoseUntil = 0f;
                activeAnDuongVuongPose = AnDuongVuongPose.Locomotion;
            }

            if (savePreference)
            {
                PlayerPrefs.SetInt(GamePreferences.Key(PreferenceKey), (int)hero);
                PlayerPrefs.Save();
            }

            ApplyHeroVisual(currentHero);

            if (previous != currentHero)
            {
                HeroChanged?.Invoke(currentHero);
            }
        }

        private void ApplyHeroVisual(HeroCharacterId hero)
        {
            ResolveVisualRenderer();
            if (visualRenderer == null)
            {
                return;
            }

            usesHumanAnimator = characterAnimator != null && characterAnimator.SetHeroArt(HumanHeroArt.Get(hero));
            if (usesHumanAnimator)
                return;

            if (hero == HeroCharacterId.ThanhGiong || hero == HeroCharacterId.SonTinh ||
                hero == HeroCharacterId.AnDuongVuong)
            {
                if (characterAnimator != null)
                {
                    characterAnimator.enabled = false;
                }

                Sprite sp = hero switch
                {
                    HeroCharacterId.ThanhGiong => ThanhGiongVisualFactory.GetMountedHeroSprite(0, false, false),
                    HeroCharacterId.SonTinh => SonTinhVisualFactory.GetHeroSprite(0, SonTinhPose.Locomotion),
                    HeroCharacterId.AnDuongVuong => AnDuongVuongVisualFactory.GetHeroSprite(0, AnDuongVuongPose.Locomotion),
                    _ => null
                };
                AssignHeroSprite(sp);
            }
            else
            {
                EnsureDefaultSpriteCaptured();
                Sprite fwSprite = defaultSpriteSnapshot ?? ForestWarriorVisualFactory.GetHeroPortraitSprite();
                if (fwSprite != null)
                {
                    AssignHeroSprite(fwSprite);
                }

                if (characterAnimator != null)
                {
                    characterAnimator.enabled = true;
                    characterAnimator.ResetToIdle();
                }

                visualRenderer.enabled = true;
            }
        }

        private void AssignHeroSprite(Sprite sp)
        {
            if (sp == null || visualRenderer == null)
            {
                return;
            }

            visualRenderer.sprite = sp;
            visualRenderer.color = Color.white;
            visualRenderer.enabled = true;

            SpriteRenderer rootSr = GetComponent<SpriteRenderer>();
            if (rootSr != null && rootSr != visualRenderer)
            {
                rootSr.sprite = sp;
            }
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || !IsCustomHeroActive || usesHumanAnimator)
            {
                return;
            }

            ResolveVisualRenderer();
            if (visualRenderer == null)
            {
                return;
            }

            if (characterAnimator != null && characterAnimator.enabled)
            {
                characterAnimator.enabled = false;
            }

            bool moving = movement != null && (movement.IsMoving || movement.CurrentVelocity.sqrMagnitude > 0.01f);
            if (moving || isExecutingSkill)
            {
                strideTimer += Time.deltaTime * (isExecutingSkill ? 12f : 9f);
            }
            else
            {
                strideTimer = 0f;
            }

            int strideFrame = moving || isExecutingSkill ? Mathf.FloorToInt(strideTimer) % 4 : 0;

            if (IsThanhGiongActive)
            {
                bool inSwordPose = Time.time < swordPoseUntil;
                bool inBambooPose = Time.time < bambooPoseUntil;
                Sprite currentMountedSprite = ThanhGiongVisualFactory.GetMountedHeroSprite(strideFrame, inSwordPose, inBambooPose);
                AssignHeroSprite(currentMountedSprite);

                Vector2 faceDir = combat != null && (inSwordPose || inBambooPose || isExecutingSkill)
                    ? combat.AimDirection
                    : (movement != null && movement.CurrentVelocity.sqrMagnitude > 0.01f ? movement.CurrentVelocity : Vector2.right);
                if (Mathf.Abs(faceDir.x) > 0.05f)
                {
                    visualRenderer.flipX = faceDir.x < 0f;
                }
            }
            else if (IsSonTinhActive)
            {
                bool inActionPose = Time.time < sonTinhPoseUntil;
                SonTinhPose pose = inActionPose ? activeSonTinhPose : SonTinhPose.Locomotion;
                Sprite currentSonTinhSprite = SonTinhVisualFactory.GetHeroSprite(strideFrame, pose);
                AssignHeroSprite(currentSonTinhSprite);

                Vector2 faceDir = combat != null && (inActionPose || isExecutingSkill)
                    ? combat.AimDirection
                    : (movement != null && movement.CurrentVelocity.sqrMagnitude > 0.01f ? movement.CurrentVelocity : Vector2.right);
                if (Mathf.Abs(faceDir.x) > 0.05f)
                {
                    visualRenderer.flipX = faceDir.x < 0f;
                }
            }
            else if (IsAnDuongVuongActive)
            {
                bool inActionPose = Time.time < anDuongVuongPoseUntil;
                AnDuongVuongPose pose = inActionPose ? activeAnDuongVuongPose : AnDuongVuongPose.Locomotion;
                Sprite currentAdvSprite = AnDuongVuongVisualFactory.GetHeroSprite(strideFrame, pose);
                AssignHeroSprite(currentAdvSprite);

                Vector2 faceDir = combat != null && (inActionPose || isExecutingSkill)
                    ? combat.AimDirection
                    : (movement != null && movement.CurrentVelocity.sqrMagnitude > 0.01f ? movement.CurrentVelocity : Vector2.right);
                if (Mathf.Abs(faceDir.x) > 0.05f)
                {
                    visualRenderer.flipX = faceDir.x < 0f;
                }
            }
        }

        public void NotifyCustomNormalAttack(Vector2 direction, float duration)
        {
            if (IsAnDuongVuongActive)
            {
                NotifyAnDuongVuongAttack(direction, duration);
            }
            else if (IsSonTinhActive)
            {
                NotifySonTinhRockAttack(direction, duration);
            }
            else if (IsThanhGiongActive)
            {
                NotifyIronSwordAttack(direction, duration);
            }
        }

        public void NotifyIronSwordAttack(Vector2 direction, float duration)
        {
            swordPoseUntil = Time.time + Mathf.Max(0.22f, duration);
            ThanhGiongVfx.SpawnIronSwordSlash(transform, direction, ironSwordRange);
        }

        public void NotifySonTinhRockAttack(Vector2 direction, float duration)
        {
            activeSonTinhPose = SonTinhPose.RockPunch;
            sonTinhPoseUntil = Time.time + Mathf.Max(0.24f, duration);
            SonTinhVfx.SpawnNormalRockStrike(transform, direction, sonTinhPunchRange);
        }

        public void NotifyAnDuongVuongAttack(Vector2 direction, float duration)
        {
            activeAnDuongVuongPose = AnDuongVuongPose.ShootSingle;
            anDuongVuongPoseUntil = Time.time + Mathf.Max(0.22f, duration);
            AnDuongVuongVfx.SpawnNormalArrow(transform, direction, anDuongVuongAttackRange);
        }

        public SkillData GetActiveHeroSkillData(int slotIndex) => GetHeroSkillData(currentHero, slotIndex);

        public SkillData GetHeroSkillData(HeroCharacterId hero, int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= HeroSkillSlots)
                return null;

            EnsureSkillDefinitions();
            SkillData[] deck = hero switch
            {
                HeroCharacterId.ThanhGiong => thanhGiongSkills,
                HeroCharacterId.SonTinh => sonTinhSkills,
                HeroCharacterId.AnDuongVuong => anDuongVuongSkills,
                _ => null
            };
            return deck?[slotIndex];
        }

        public SkillData GetThanhGiongSkillData(int slotIndex) => GetHeroSkillData(HeroCharacterId.ThanhGiong, slotIndex);
        public SkillData GetSonTinhSkillData(int slotIndex) => GetHeroSkillData(HeroCharacterId.SonTinh, slotIndex);
        public SkillData GetAnDuongVuongSkillData(int slotIndex) => GetHeroSkillData(HeroCharacterId.AnDuongVuong, slotIndex);

        public float GetSlotCooldownRemaining(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= HeroSkillSlots)
            {
                return 0f;
            }

            return Mathf.Max(0f, slotCooldownEndTimes[(int)currentHero, slotIndex] - Time.time);
        }

        public float GetSlotCooldownDuration(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= HeroSkillSlots)
            {
                return 0f;
            }

            return slotCooldownDurations[(int)currentHero, slotIndex];
        }

        public int GetHeroSkillLevel(HeroCharacterId hero, int slotIndex)
        {
            if (!IsSupportedHero(hero) || slotIndex < 0 || slotIndex >= HeroSkillSlots) return 1;
            string key = hero switch
            {
                HeroCharacterId.ThanhGiong => "TG_Skill_" + slotIndex,
                HeroCharacterId.SonTinh => "ST_Skill_" + slotIndex,
                HeroCharacterId.AnDuongVuong => "ADV_Skill_" + slotIndex,
                _ => null
            };
            if (key != null && skillInventory != null && skillInventory.Owns(key))
            {
                return skillInventory.GetLevel(key);
            }

            if (skillInventory != null && slotIndex < skillInventory.Slots.Count)
            {
                int lvl = skillInventory.Slots[slotIndex].level;
                if (lvl > 0) return lvl;
            }

            return 1;
        }

        public void UpgradeHeroSkill(HeroCharacterId hero, int slotIndex)
        {
            if (!IsSupportedHero(hero) || slotIndex < 0 || slotIndex >= HeroSkillSlots) return;
            string key = hero switch
            {
                HeroCharacterId.ThanhGiong => "TG_Skill_" + slotIndex,
                HeroCharacterId.SonTinh => "ST_Skill_" + slotIndex,
                HeroCharacterId.AnDuongVuong => "ADV_Skill_" + slotIndex,
                _ => null
            };
            int currentLevel = GetHeroSkillLevel(hero, slotIndex);
            int nextLevel = Mathf.Min(5, currentLevel + 1);
            if (key != null && skillInventory != null)
            {
                skillInventory.AddOrUpgrade(key, 5);
            }
            if (skillInventory != null && slotIndex < skillInventory.Slots.Count)
            {
                skillInventory.Slots[slotIndex].level = nextLevel;
            }
        }

        public int GetEffectiveSkillLevel(int slotIndex)
        {
            return GetHeroSkillLevel(currentHero, slotIndex);
        }

        public bool TryCastActiveHeroSkill(int slotIndex, Vector2? targetPosition, LayerMask enemyLayers)
        {
            if (!isActiveAndEnabled || !IsCustomHeroActive || isExecutingSkill ||
                slotIndex < 0 || slotIndex >= HeroSkillSlots || GameplayState.IsInputBlocked ||
                GameplayState.ModalClosedThisFrame || Time.timeScale <= 0f ||
                health != null && !health.IsAlive || combat != null && combat.IsWindingUpAttack ||
                GetComponent<PlayerDodge>()?.IsDodging == true ||
                GetComponent<SkillCastController>()?.IsCasting == true ||
                GetSlotCooldownRemaining(slotIndex) > 0.001f)
                return false;

            SkillData data = GetActiveHeroSkillData(slotIndex);
            if (data == null || stats == null || !stats.SpendMana(data.ManaCost))
                return false;

            int level = GetEffectiveSkillLevel(slotIndex);
            int heroIndex = (int)currentHero;
            float duration = data.CooldownAtLevel(level) / Mathf.Max(0.1f, stats.CooldownRate);
            slotCooldownDurations[heroIndex, slotIndex] = duration;
            slotCooldownEndTimes[heroIndex, slotIndex] = Time.time + duration;

            Vector2 delta = targetPosition.GetValueOrDefault() - (Vector2)transform.position;
            Vector2 aim = targetPosition.HasValue && delta.sqrMagnitude > 0.001f ? delta.normalized :
                combat != null ? combat.AimDirection : Vector2.right;
            combat?.SetAimDirection(aim);

            isExecutingSkill = true;
            StartCoroutine(ExecuteCombatSkill(currentHero, slotIndex, data, level, aim, targetPosition, enemyLayers));
            return true;
        }

        public bool TryCastAnDuongVuongSkill(int slotIndex, Vector2? targetPosition, LayerMask enemyLayers)
            => IsAnDuongVuongActive && TryCastActiveHeroSkill(slotIndex, targetPosition, enemyLayers);

        public bool TryCastThanhGiongSkill(int slotIndex, Vector2? targetPosition, LayerMask enemyLayers)
            => IsThanhGiongActive && TryCastActiveHeroSkill(slotIndex, targetPosition, enemyLayers);

        public bool TryCastSonTinhSkill(int slotIndex, Vector2? targetPosition, LayerMask enemyLayers)
            => IsSonTinhActive && TryCastActiveHeroSkill(slotIndex, targetPosition, enemyLayers);

        private Vector2 AdvanceMountedStep(Rigidbody2D body, Vector2 step)
        {
            if (movement != null)
                return movement.MoveKinematically(step);
            if (body != null)
            {
                Vector2 destination = body.position + step;
                body.MovePosition(destination);
                return destination;
            }

            transform.position += (Vector3)step;
            return transform.position;
        }

        private void ResolveVisualRenderer()
        {
            if (visualRenderer == null || visualRenderer.gameObject == gameObject)
            {
                if (movement != null && movement.VisualRenderer != null)
                {
                    visualRenderer = movement.VisualRenderer;
                }
                else
                {
                    Transform child = transform.Find("MovementVisual");
                    if (child != null)
                    {
                        visualRenderer = child.GetComponent<SpriteRenderer>();
                    }
                    else if (visualRenderer == null)
                    {
                        visualRenderer = GetComponent<SpriteRenderer>();
                    }
                }
            }

            if (visualRenderer != null)
            {
                visualRenderer.enabled = true;
            }
        }
    }
}
