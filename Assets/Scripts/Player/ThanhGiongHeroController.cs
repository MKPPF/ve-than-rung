using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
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
        AnDuongVuong = 3,
        Koalaoke = 4
    }

    /// <summary>
    /// Central playable hero controller on the Player supporting:
    /// - ForestWarrior (default customizable warrior)
    /// - ThanhGiong (Iron Horse, Iron Sword, and Ivory Bamboo 5-move kit)
    /// - SonTinh (Mountain God with Overhead Giant Boulder, Skyward-Palm Mountain Eruption,
    ///   Ground-Slam Cascading Ridges, and 360-degree Surrounding Mountain Fortress)
    /// - AnDuongVuong (Au Lac King wielding No Than Lien Chau with single bronze arrow piercing,
    ///   tri-directional spread arrows, frontal skyward arrow rain, and celestial long-range orbital skyfall)
    /// - Koalaoke (Australian Koala singer wielding a sparkling Microphone with 360-degree Omni Mic Slap,
    ///   Echoing Singing Sound Waves, 20-second 1.5x Damage Microphone Clone Jutsu, and Protective Baby Koala Flock with 2x Knockback Damage)
    /// </summary>
    [DefaultExecutionOrder(120)]
    public sealed class ThanhGiongHeroController : MonoBehaviour
    {
        private const string PreferenceKey = "TopDownGame.SelectedHero";

        /// <summary>
        /// Enabled during hero creation & playtesting phase so all heroes can be freely
        /// selected and tested before re-enabling map-by-map progression locks.
        /// </summary>
        public static bool UnlockAllHeroesForTesting { get; set; } = true;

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

        [Header("Koalaoke — Sparkling Microphone Normal Attack")]
        [SerializeField, Min(0.5f)] private float koalaokeMicRange = 2.25f;
        [SerializeField, Range(30f, 180f)] private float koalaokeMicArc = 135f;
        [SerializeField, Min(0.5f)] private float koalaokeMicDamageMultiplier = 1.25f;
        [SerializeField, Min(0f)] private float koalaokeMicKnockback = 4.6f;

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
        private SkillData[] koalaokeSkills;
        private readonly float[] slotCooldownEndTimes = new float[4];
        private readonly float[] slotCooldownDurations = new float[4];
        private float swordPoseUntil;
        private float bambooPoseUntil;
        private SonTinhPose activeSonTinhPose = SonTinhPose.Locomotion;
        private float sonTinhPoseUntil;
        private AnDuongVuongPose activeAnDuongVuongPose = AnDuongVuongPose.Locomotion;
        private float anDuongVuongPoseUntil;
        private KoalaokePose activeKoalaokePose = KoalaokePose.Locomotion;
        private float koalaokePoseUntil;
        private float strideTimer;
        private bool isExecutingSkill;
        private bool allowsAutoCombatChaseWhileCasting;

        public HeroCharacterId CurrentHero => currentHero;
        public bool IsThanhGiongActive => currentHero == HeroCharacterId.ThanhGiong;
        public bool IsSonTinhActive => currentHero == HeroCharacterId.SonTinh;
        public bool IsAnDuongVuongActive => currentHero == HeroCharacterId.AnDuongVuong;
        public bool IsKoalaokeActive => currentHero == HeroCharacterId.Koalaoke;
        public bool IsCustomHeroActive => currentHero != HeroCharacterId.ForestWarrior;
        public bool IsExecutingSkill => isExecutingSkill;
        public bool AllowsAutoCombatChaseWhileCasting => isExecutingSkill && allowsAutoCombatChaseWhileCasting;

        public float IronSwordRange => ironSwordRange;
        public float IronSwordArc => ironSwordArc;
        public float IronSwordDamageMultiplier => ironSwordDamageMultiplier;
        public float IronSwordKnockback => ironSwordKnockback;

        public float CustomNormalAttackRange => IsKoalaokeActive
            ? koalaokeMicRange
            : (IsAnDuongVuongActive
                ? anDuongVuongAttackRange
                : (IsSonTinhActive ? sonTinhPunchRange : ironSwordRange));
        public float CustomNormalAttackArc => IsKoalaokeActive
            ? koalaokeMicArc
            : (IsAnDuongVuongActive
                ? anDuongVuongAttackArc
                : (IsSonTinhActive ? sonTinhPunchArc : ironSwordArc));
        public float CustomNormalAttackDamageMultiplier => IsKoalaokeActive
            ? koalaokeMicDamageMultiplier
            : (IsAnDuongVuongActive
                ? anDuongVuongDamageMultiplier
                : (IsSonTinhActive ? sonTinhPunchDamageMultiplier : ironSwordDamageMultiplier));
        public float CustomNormalAttackKnockback => IsKoalaokeActive
            ? koalaokeMicKnockback
            : (IsAnDuongVuongActive
                ? anDuongVuongKnockback
                : (IsSonTinhActive ? sonTinhPunchKnockback : ironSwordKnockback));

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

        public static bool IsHeroUnlocked(HeroCharacterId hero)
        {
            if (UnlockAllHeroesForTesting || hero == HeroCharacterId.ForestWarrior)
            {
                return true;
            }

            return IsHeroUnlockedByProgression(hero);
        }

        public static bool IsHeroUnlockedByProgression(HeroCharacterId hero)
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
                return progress.IsBossDefeated("ForestGuardian") ||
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
                       progress.IsBossDefeated("ForestGuardian");
            }

            if (hero == HeroCharacterId.Koalaoke)
            {
                return progress.IsRegionUnlocked("CaveMap01") ||
                       progress.IsRegionUnlocked("RiftMap01") ||
                       progress.IsBossDefeated("ForestGuardian");
            }

            return false;
        }

        public static HeroCharacterId LoadSavedHero()
        {
            string key = GamePreferences.Key(PreferenceKey);
            int raw = PlayerPrefs.GetInt(key, (int)HeroCharacterId.ForestWarrior);
            if (Enum.IsDefined(typeof(HeroCharacterId), raw))
            {
                HeroCharacterId saved = (HeroCharacterId)raw;
                if (IsHeroUnlocked(saved))
                {
                    return saved;
                }
            }

            return HeroCharacterId.ForestWarrior;
        }

        public static Sprite GetInitialSavedHeroSprite()
        {
            HeroCharacterId saved = LoadSavedHero();
            return saved switch
            {
                HeroCharacterId.ThanhGiong => ThanhGiongVisualFactory.GetMountedHeroSprite(0, false, false),
                HeroCharacterId.SonTinh => SonTinhVisualFactory.GetHeroSprite(0, SonTinhPose.Locomotion),
                HeroCharacterId.AnDuongVuong => AnDuongVuongVisualFactory.GetHeroSprite(0, AnDuongVuongPose.Locomotion),
                HeroCharacterId.Koalaoke => KoalaokeVisualFactory.GetHeroSprite(0, KoalaokePose.Locomotion),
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
                   texName.IndexOf("AnDuongVuong", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   texName.IndexOf("Koalaoke", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void OnDisable()
        {
            isExecutingSkill = false;
            allowsAutoCombatChaseWhileCasting = false;
        }

        private void FinishSkillExecution()
        {
            isExecutingSkill = false;
            allowsAutoCombatChaseWhileCasting = false;
            combat?.NotifySkillFinishedForAutoCombat();
        }

        /// <summary>
        /// Re-acquires the live nearest enemy direction and position when the initial target dodges during skill windup.
        /// </summary>
        private Vector2 ReacquireLiveEnemyDirection(Vector2 origin, Vector2 fallbackDir, Vector2? initialTarget,
            float maxSearchRange, LayerMask enemyLayers, out Vector2 resolvedTargetPoint)
        {
            Vector2 dir = fallbackDir.sqrMagnitude > 0.001f ? fallbackDir.normalized : Vector2.right;
            resolvedTargetPoint = initialTarget ?? (origin + dir * Mathf.Min(4.0f, maxSearchRange));

            if (combat != null && combat.CurrentAutoTarget != null && combat.CurrentAutoTarget.IsAlive)
            {
                Vector2 trackedPos = combat.CurrentAutoTarget.transform.position;
                Vector2 toTracked = trackedPos - origin;
                if (toTracked.sqrMagnitude > 0.001f && toTracked.magnitude <= maxSearchRange * 1.25f)
                {
                    resolvedTargetPoint = trackedPos;
                    dir = toTracked.normalized;
                    combat.SetAimDirection(dir);
                    return dir;
                }
            }

            Vector2 searchAnchor = initialTarget ?? origin;
            float snapRadius = initialTarget.HasValue ? Mathf.Max(4.5f, maxSearchRange * 0.65f) : maxSearchRange;
            if (TryFindNearestEnemyNearPoint(searchAnchor, snapRadius, origin, maxSearchRange * 1.2f, enemyLayers, out Vector2 liveEnemy))
            {
                Vector2 toLive = liveEnemy - origin;
                if (toLive.sqrMagnitude > 0.001f)
                {
                    resolvedTargetPoint = liveEnemy;
                    dir = toLive.normalized;
                    combat?.SetAimDirection(dir);
                }
            }

            return dir;
        }

        private Vector2 ResolveSafePushPosition(Vector2 origin, Vector2 pushDir, float desiredDistance)
        {
            int wallMask = movement != null ? movement.EffectiveMovementMask : GameplayCollisionRules.PlayerMovementMask;
            float safeDist = desiredDistance;
            RaycastHit2D[] hits = Physics2D.CircleCastAll(origin, 0.42f, pushDir, desiredDistance, wallMask);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col.isTrigger || col.CompareTag("Player") ||
                    col.GetComponentInParent<EnemyHealth>() != null ||
                    col.GetComponentInParent<EnemyBase>() != null)
                {
                    continue;
                }

                safeDist = Mathf.Min(safeDist, Mathf.Max(0.4f, hits[i].distance - 0.15f));
            }

            return origin + pushDir * safeDist;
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
            EnsureSkillDefinitions();
            EnsureDefaultSpriteCaptured();

            HeroCharacterId previous = currentHero;
            currentHero = hero;
            if (previous != currentHero)
            {
                Array.Clear(slotCooldownEndTimes, 0, slotCooldownEndTimes.Length);
                Array.Clear(slotCooldownDurations, 0, slotCooldownDurations.Length);
                swordPoseUntil = 0f;
                bambooPoseUntil = 0f;
                sonTinhPoseUntil = 0f;
                activeSonTinhPose = SonTinhPose.Locomotion;
                anDuongVuongPoseUntil = 0f;
                activeAnDuongVuongPose = AnDuongVuongPose.Locomotion;
                koalaokePoseUntil = 0f;
                activeKoalaokePose = KoalaokePose.Locomotion;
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

            if (hero == HeroCharacterId.ThanhGiong || hero == HeroCharacterId.SonTinh ||
                hero == HeroCharacterId.AnDuongVuong || hero == HeroCharacterId.Koalaoke)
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
                    HeroCharacterId.Koalaoke => KoalaokeVisualFactory.GetHeroSprite(0, KoalaokePose.Locomotion),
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
            if (!Application.isPlaying || !IsCustomHeroActive)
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
            else if (IsKoalaokeActive)
            {
                bool inActionPose = Time.time < koalaokePoseUntil;
                KoalaokePose pose = inActionPose ? activeKoalaokePose : KoalaokePose.Locomotion;
                Sprite currentKoalaSprite = KoalaokeVisualFactory.GetHeroSprite(strideFrame, pose);
                AssignHeroSprite(currentKoalaSprite);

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
            if (IsKoalaokeActive)
            {
                NotifyKoalaokeMicAttack(direction, duration);
            }
            else if (IsAnDuongVuongActive)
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

        public void NotifyKoalaokeMicAttack(Vector2 direction, float duration)
        {
            activeKoalaokePose = KoalaokePose.MicSlapOmni;
            koalaokePoseUntil = Time.time + Mathf.Max(0.22f, duration);
            KoalaokeVfx.SpawnNormalMicStrike(transform, direction, koalaokeMicRange);
        }

        public SkillData GetActiveHeroSkillData(int slotIndex)
        {
            if (IsKoalaokeActive)
            {
                return GetKoalaokeSkillData(slotIndex);
            }

            if (IsAnDuongVuongActive)
            {
                return GetAnDuongVuongSkillData(slotIndex);
            }

            if (IsSonTinhActive)
            {
                return GetSonTinhSkillData(slotIndex);
            }

            if (IsThanhGiongActive)
            {
                return GetThanhGiongSkillData(slotIndex);
            }

            return null;
        }

        public SkillData GetThanhGiongSkillData(int slotIndex)
        {
            EnsureSkillDefinitions();
            if (slotIndex < 0 || slotIndex >= thanhGiongSkills.Length)
            {
                return null;
            }

            return thanhGiongSkills[slotIndex];
        }

        public SkillData GetSonTinhSkillData(int slotIndex)
        {
            EnsureSkillDefinitions();
            if (slotIndex < 0 || slotIndex >= sonTinhSkills.Length)
            {
                return null;
            }

            return sonTinhSkills[slotIndex];
        }

        public SkillData GetAnDuongVuongSkillData(int slotIndex)
        {
            EnsureSkillDefinitions();
            if (slotIndex < 0 || anDuongVuongSkills == null || slotIndex >= anDuongVuongSkills.Length)
            {
                return null;
            }

            return anDuongVuongSkills[slotIndex];
        }

        public SkillData GetKoalaokeSkillData(int slotIndex)
        {
            EnsureSkillDefinitions();
            if (slotIndex < 0 || koalaokeSkills == null || slotIndex >= koalaokeSkills.Length)
            {
                return null;
            }

            return koalaokeSkills[slotIndex];
        }

        public float GetSlotCooldownRemaining(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= slotCooldownEndTimes.Length)
            {
                return 0f;
            }

            return Mathf.Max(0f, slotCooldownEndTimes[slotIndex] - Time.time);
        }

        public float GetSlotCooldownDuration(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= slotCooldownDurations.Length)
            {
                return 0f;
            }

            return slotCooldownDurations[slotIndex];
        }

        public int GetHeroSkillLevel(HeroCharacterId hero, int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= 4) return 1;
            string key = hero switch
            {
                HeroCharacterId.ThanhGiong => "TG_Skill_" + slotIndex,
                HeroCharacterId.SonTinh => "ST_Skill_" + slotIndex,
                HeroCharacterId.AnDuongVuong => "ADV_Skill_" + slotIndex,
                HeroCharacterId.Koalaoke => "KOA_Skill_" + slotIndex,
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
            if (slotIndex < 0 || slotIndex >= 4) return;
            string key = hero switch
            {
                HeroCharacterId.ThanhGiong => "TG_Skill_" + slotIndex,
                HeroCharacterId.SonTinh => "ST_Skill_" + slotIndex,
                HeroCharacterId.AnDuongVuong => "ADV_Skill_" + slotIndex,
                HeroCharacterId.Koalaoke => "KOA_Skill_" + slotIndex,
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
            if (IsKoalaokeActive)
            {
                return TryCastKoalaokeSkill(slotIndex, targetPosition, enemyLayers);
            }

            if (IsAnDuongVuongActive)
            {
                return TryCastAnDuongVuongSkill(slotIndex, targetPosition, enemyLayers);
            }

            if (IsSonTinhActive)
            {
                return TryCastSonTinhSkill(slotIndex, targetPosition, enemyLayers);
            }

            if (IsThanhGiongActive)
            {
                return TryCastThanhGiongSkill(slotIndex, targetPosition, enemyLayers);
            }

            return false;
        }

        public bool TryCastKoalaokeSkill(int slotIndex, Vector2? targetPosition, LayerMask enemyLayers)
        {
            if (!IsKoalaokeActive || isExecutingSkill || slotIndex < 0 || slotIndex >= 4)
            {
                return false;
            }

            if (!BeginCustomSkillCast(koalaokeSkills, slotIndex, targetPosition, out Vector2 aim, out int skillLevel))
            {
                return false;
            }

            switch (slotIndex)
            {
                case 0:
                    StartCoroutine(KoalaokeSkill1OmniMicSlapRoutine(skillLevel, enemyLayers));
                    break;
                case 1:
                    StartCoroutine(KoalaokeSkill2EchoingSingWavesRoutine(skillLevel, enemyLayers));
                    break;
                case 2:
                    StartCoroutine(KoalaokeSkill3TeleportBlitzRoutine(skillLevel, enemyLayers));
                    break;
                case 3:
                    StartCoroutine(KoalaokeSkill4BabyKoalaFlockRoutine(skillLevel, enemyLayers));
                    break;
            }

            return true;
        }

        public bool TryCastAnDuongVuongSkill(int slotIndex, Vector2? targetPosition, LayerMask enemyLayers)
        {
            if (!IsAnDuongVuongActive || isExecutingSkill || slotIndex < 0 || slotIndex >= 4)
            {
                return false;
            }

            if (!BeginCustomSkillCast(anDuongVuongSkills, slotIndex, targetPosition, out Vector2 aim, out int skillLevel))
            {
                return false;
            }

            switch (slotIndex)
            {
                case 0:
                    StartCoroutine(AnDuongVuongSkill1SingleArrowRoutine(aim, targetPosition, skillLevel, enemyLayers));
                    break;
                case 1:
                    StartCoroutine(AnDuongVuongSkill2TripleArrowRoutine(aim, targetPosition, skillLevel, enemyLayers));
                    break;
                case 2:
                    StartCoroutine(AnDuongVuongSkill3FrontalArrowRainRoutine(aim, targetPosition, skillLevel, enemyLayers));
                    break;
                case 3:
                    StartCoroutine(AnDuongVuongSkill4LongRangeSkyfallRoutine(aim, targetPosition, skillLevel, enemyLayers));
                    break;
            }

            return true;
        }

        public bool TryCastThanhGiongSkill(int slotIndex, Vector2? targetPosition, LayerMask enemyLayers)
        {
            if (!IsThanhGiongActive || isExecutingSkill || slotIndex < 0 || slotIndex >= 4)
            {
                return false;
            }

            if (!BeginCustomSkillCast(thanhGiongSkills, slotIndex, targetPosition, out Vector2 aim, out int skillLevel))
            {
                return false;
            }

            switch (slotIndex)
            {
                case 0:
                    StartCoroutine(Skill1IronSwordHorseRoutine(aim, skillLevel, enemyLayers));
                    break;
                case 1:
                    StartCoroutine(Skill2SingleBambooSmashRoutine(aim, skillLevel, enemyLayers));
                    break;
                case 2:
                    StartCoroutine(Skill3MountedBambooSpin360Routine(skillLevel, enemyLayers));
                    break;
                case 3:
                    StartCoroutine(Skill4HorseBambooChargeRoutine(aim, skillLevel, enemyLayers));
                    break;
            }

            return true;
        }

        public bool TryCastSonTinhSkill(int slotIndex, Vector2? targetPosition, LayerMask enemyLayers)
        {
            if (!IsSonTinhActive || isExecutingSkill || slotIndex < 0 || slotIndex >= 4)
            {
                return false;
            }

            if (!BeginCustomSkillCast(sonTinhSkills, slotIndex, targetPosition, out Vector2 aim, out int skillLevel))
            {
                return false;
            }

            switch (slotIndex)
            {
                case 0:
                    StartCoroutine(SonTinhSkill1BoulderThrowRoutine(aim, targetPosition, skillLevel, enemyLayers));
                    break;
                case 1:
                    StartCoroutine(SonTinhSkill2RaiseMountainAtEnemyRoutine(aim, targetPosition, skillLevel, enemyLayers));
                    break;
                case 2:
                    StartCoroutine(SonTinhSkill3CascadingRidgesRoutine(aim, skillLevel, enemyLayers));
                    break;
                case 3:
                    StartCoroutine(SonTinhSkill4SurroundingMountainsRoutine(skillLevel, enemyLayers));
                    break;
            }

            return true;
        }

        private bool BeginCustomSkillCast(SkillData[] skillSet, int slotIndex, Vector2? targetPosition,
            out Vector2 aim, out int skillLevel)
        {
            aim = Vector2.right;
            skillLevel = 1;

            if (health != null && !health.IsAlive)
            {
                return false;
            }

            if (GetSlotCooldownRemaining(slotIndex) > 0.001f)
            {
                return false;
            }

            EnsureSkillDefinitions();
            SkillData data = skillSet != null && slotIndex < skillSet.Length ? skillSet[slotIndex] : null;
            if (data == null)
            {
                return false;
            }

            if (stats != null && !stats.SpendMana(data.ManaCost))
            {
                return false;
            }

            skillLevel = GetEffectiveSkillLevel(slotIndex);
            float cooldownRate = stats != null ? Mathf.Max(0.1f, stats.CooldownRate) : 1f;
            float duration = (data.Cooldown / (1f + Mathf.Max(0, skillLevel - 1) * 0.04f)) / cooldownRate;
            slotCooldownDurations[slotIndex] = duration;
            slotCooldownEndTimes[slotIndex] = Time.time + duration;

            aim = combat != null ? combat.AimDirection : Vector2.right;
            if (targetPosition.HasValue)
            {
                Vector2 delta = targetPosition.Value - (Vector2)transform.position;
                if (delta.sqrMagnitude > 0.001f)
                {
                    aim = delta.normalized;
                }
            }

            if (aim.sqrMagnitude <= 0.001f)
            {
                aim = Vector2.right;
            }
            else
            {
                aim.Normalize();
            }

            combat?.SetAimDirection(aim);
            return true;
        }

        // =====================================================================
        // AN DUONG VUONG — 4 SIGNATURE NO THAN LIEN CHAU SKILLS
        // =====================================================================

        /// <summary>
        /// Skill 1 (Q): Nhat Tien Thau Giap — Shoots 1 high-speed piercing bronze arrow at the enemy
        /// ("Bắn 1 mũi tên vào kẻ địch"). Fast, piercing damage with knockback.
        /// </summary>
        private IEnumerator AnDuongVuongSkill1SingleArrowRoutine(Vector2 aim, Vector2? targetPosition, int level, LayerMask enemyLayers)
        {
            isExecutingSkill = true;
            activeAnDuongVuongPose = AnDuongVuongPose.ShootSingle;
            anDuongVuongPoseUntil = Time.time + 0.32f;
            movement?.LockMovement(0.12f);

            float range = 8.2f * (1f + (level - 1) * 0.06f);
            Vector2 origin = transform.position;
            Vector2 dir = ReacquireLiveEnemyDirection(origin, aim, targetPosition, range, enemyLayers, out _);

            const float flightDuration = 0.16f;
            AnDuongVuongVfx.SpawnSkill1SingleArrow(origin, dir, range, flightDuration);

            yield return new WaitForSeconds(flightDuration * 0.6f);
            origin = transform.position;
            dir = ReacquireLiveEnemyDirection(origin, dir, targetPosition, range, enemyLayers, out _);

            float baseDamage = 72f * (1f + (level - 1) * 0.2f);
            float bonusDamage = stats != null ? stats.BaseDamage * 1.0f : 0f;
            bool critical = stats != null && UnityEngine.Random.value < stats.CriticalChance;
            float totalDamage = (baseDamage + bonusDamage) * (critical ? 1.5f : 1f);

            Vector2 boxCenter = origin + dir * (range * 0.5f);
            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            HashSet<int> hitIds = new HashSet<int>();
            Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, new Vector2(range, 1.4f), angleDeg, enemyLayers);

            foreach (Collider2D hit in hits)
            {
                TryApplySkillDamage(hit, origin, dir, totalDamage, 5.5f, critical, hitIds, 0.25f, 1.2f);
            }

            yield return new WaitForSeconds(0.12f);
            FinishSkillExecution();
        }

        /// <summary>
        /// Skill 2 (E): Tam Tien Te Phat — Shoots 3 bronze arrows spreading out in 3 directions
        /// ("Bắn 3 mũi tên chỉa ra 3 hướng của kẻ địch").
        /// </summary>
        private IEnumerator AnDuongVuongSkill2TripleArrowRoutine(Vector2 aim, Vector2? targetPosition, int level, LayerMask enemyLayers)
        {
            isExecutingSkill = true;
            activeAnDuongVuongPose = AnDuongVuongPose.ShootTriple;
            anDuongVuongPoseUntil = Time.time + 0.36f;
            movement?.LockMovement(0.14f);

            float range = 7.8f * (1f + (level - 1) * 0.06f);
            Vector2 origin = transform.position;
            Vector2 dir = ReacquireLiveEnemyDirection(origin, aim, targetPosition, range, enemyLayers, out _);

            const float spreadDeg = 26f;
            const float flightDuration = 0.18f;
            AnDuongVuongVfx.SpawnSkill2TripleArrows(origin, dir, spreadDeg, range, flightDuration);

            yield return new WaitForSeconds(flightDuration * 0.6f);
            origin = transform.position;
            dir = ReacquireLiveEnemyDirection(origin, dir, targetPosition, range, enemyLayers, out _);

            float baseDamage = 50f * (1f + (level - 1) * 0.2f);
            float bonusDamage = stats != null ? stats.BaseDamage * 0.75f : 0f;
            bool critical = stats != null && UnityEngine.Random.value < stats.CriticalChance;
            float totalDamage = (baseDamage + bonusDamage) * (critical ? 1.5f : 1f);

            float[] angles = { -spreadDeg, 0f, spreadDeg };
            HashSet<int> hitIds = new HashSet<int>();

            for (int i = 0; i < 3; i++)
            {
                Vector2 aDir = Quaternion.Euler(0f, 0f, angles[i]) * dir;
                Vector2 center = origin + aDir * (range * 0.5f);
                float aDeg = Mathf.Atan2(aDir.y, aDir.x) * Mathf.Rad2Deg;
                Collider2D[] hits = Physics2D.OverlapBoxAll(center, new Vector2(range, 1.2f), aDeg, enemyLayers);
                foreach (Collider2D hit in hits)
                {
                    TryApplySkillDamage(hit, origin, aDir, totalDamage, 4.5f, critical, hitIds, 0.20f, 1.0f);
                }
            }

            yield return new WaitForSeconds(0.12f);
            FinishSkillExecution();
        }

        /// <summary>
        /// Skill 3 (R): Ho Thien Giang Tien — Calls upon the heavens to rain bronze arrows down on enemies in front
        /// ("hô trời chỉa mũi tên xuống kẻ địch trước mặt"). Continuous arrow barrage and slow in frontal zone.
        /// </summary>
        private IEnumerator AnDuongVuongSkill3FrontalArrowRainRoutine(Vector2 aim, Vector2? targetPosition, int level, LayerMask enemyLayers)
        {
            isExecutingSkill = true;
            activeAnDuongVuongPose = AnDuongVuongPose.CallHeavens;
            anDuongVuongPoseUntil = Time.time + 0.52f;
            movement?.LockMovement(0.22f);

            float searchRange = 5.8f * (1f + (level - 1) * 0.06f);
            float zoneRadius = 2.75f * (1f + (level - 1) * 0.05f);
            Vector2 origin = transform.position;
            Vector2 dir = aim.sqrMagnitude > 0.001f ? aim.normalized : Vector2.right;

            Vector2 zoneCenter = origin + dir * 4.2f;
            if (targetPosition.HasValue)
            {
                Vector2 delta = targetPosition.Value - origin;
                float dist = Mathf.Clamp(delta.magnitude, 2.0f, searchRange);
                zoneCenter = origin + (delta.sqrMagnitude > 0.001f ? delta.normalized : dir) * dist;
            }
            else
            {
                // Check if enemies exist ahead to center arrow rain on them
                Collider2D[] nearbyEnemies = Physics2D.OverlapCircleAll(origin + dir * 3.5f, zoneRadius, enemyLayers);
                foreach (Collider2D enemy in nearbyEnemies)
                {
                    if (enemy != null && !enemy.CompareTag("Player"))
                    {
                        zoneCenter = enemy.transform.position;
                        break;
                    }
                }
            }

            combat?.SetAimDirection((zoneCenter - origin).normalized);

            const float duration = 1.25f;
            AnDuongVuongVfx.SpawnSkill3FrontalArrowRain(transform, zoneCenter, zoneRadius, duration);

            const int waveCount = 5;
            float waveInterval = duration / waveCount;
            float perWaveDamage = (28f * (1f + (level - 1) * 0.2f)) + (stats != null ? stats.BaseDamage * 0.32f : 0f);

            for (int w = 0; w < waveCount; w++)
            {
                yield return new WaitForSeconds(waveInterval);
                bool critical = stats != null && UnityEngine.Random.value < stats.CriticalChance;
                HashSet<int> waveHits = new HashSet<int>();
                DamageEnemiesAroundPointRadially(zoneCenter, zoneRadius, perWaveDamage * (critical ? 1.5f : 1f),
                    3.8f, critical, enemyLayers, waveHits, 0.40f, 2.0f);
            }

            yield return new WaitForSeconds(0.12f);
            FinishSkillExecution();
        }

        /// <summary>
        /// Skill 4 (F): Thien Tru Than Tien — Celestial orbital arrow strike from afar with a longer cooldown
        /// ("chiêu chỉa mũi tên xuống kẻ địch từ xa nhưng hồi chiêu lâu hơn").
        /// </summary>
        private IEnumerator AnDuongVuongSkill4LongRangeSkyfallRoutine(Vector2 aim, Vector2? targetPosition, int level, LayerMask enemyLayers)
        {
            isExecutingSkill = true;
            activeAnDuongVuongPose = AnDuongVuongPose.CallHeavens;
            anDuongVuongPoseUntil = Time.time + 0.65f;
            movement?.LockMovement(0.26f);

            float maxRange = 11.5f * (1f + (level - 1) * 0.05f);
            float blastRadius = 3.5f * (1f + (level - 1) * 0.05f);
            Vector2 origin = transform.position;
            Vector2 dir = aim.sqrMagnitude > 0.001f ? aim.normalized : Vector2.right;

            Vector2 targetPoint;
            if (targetPosition.HasValue)
            {
                Vector2 delta = targetPosition.Value - origin;
                float dist = Mathf.Min(delta.magnitude, maxRange);
                targetPoint = origin + (delta.sqrMagnitude > 0.001f ? delta.normalized : dir) * dist;
            }
            else
            {
                // Auto-target distant enemy cluster up to maxRange
                targetPoint = origin + dir * Mathf.Min(8.5f, maxRange);
                Collider2D[] allEnemies = Physics2D.OverlapCircleAll(origin, maxRange, enemyLayers);
                float bestDist = 0f;
                foreach (Collider2D enemy in allEnemies)
                {
                    if (enemy != null && !enemy.CompareTag("Player"))
                    {
                        Vector2 ePos = enemy.transform.position;
                        Vector2 toE = ePos - origin;
                        if (Vector2.Dot(dir, toE.normalized) > 0.2f && toE.magnitude > bestDist)
                        {
                            bestDist = toE.magnitude;
                            targetPoint = ePos;
                        }
                    }
                }
            }

            combat?.SetAimDirection((targetPoint - origin).normalized);

            const float duration = 1.45f;
            AnDuongVuongVfx.SpawnSkill4LongRangeSkyfall(transform, targetPoint, blastRadius, duration);

            // Phase 1: Pre-barrage arrow storm (0.35s in)
            yield return new WaitForSeconds(0.35f);
            float preDamage = (55f * (1f + (level - 1) * 0.2f)) + (stats != null ? stats.BaseDamage * 0.5f : 0f);
            HashSet<int> preHits = new HashSet<int>();
            DamageEnemiesAroundPointRadially(targetPoint, blastRadius, preDamage, 4.0f, false, enemyLayers, preHits, 0.45f, 2.5f);

            // Phase 2: Colossal Divine Arrow Crash (0.52s in)
            yield return new WaitForSeconds(0.20f);
            float burstDamage = (155f * (1f + (level - 1) * 0.2f)) + (stats != null ? stats.BaseDamage * 1.25f : 0f);
            bool critical = stats != null && UnityEngine.Random.value < stats.CriticalChance;
            HashSet<int> burstHits = new HashSet<int>();
            DamageEnemiesAroundPointRadially(targetPoint, blastRadius, burstDamage * (critical ? 1.5f : 1f),
                7.8f, critical, enemyLayers, burstHits, 0.50f, 3.2f);

            yield return new WaitForSeconds(0.20f);
            FinishSkillExecution();
        }

        // =====================================================================
        // KOALAOKE — 4 SIGNATURE SPARKLING MICROPHONE & BABY KOALA SKILLS
        // =====================================================================

        /// <summary>
        /// Skill 1 (Q): Micro Tat Bat Phuong — Uses the microphone to slap enemies in every direction
        /// ("Dùng Micro tát kẻ địch ở mọi phương hướng (nút Q)").
        /// </summary>
        private IEnumerator KoalaokeSkill1OmniMicSlapRoutine(int level, LayerMask enemyLayers)
        {
            isExecutingSkill = true;
            activeKoalaokePose = KoalaokePose.MicSlapOmni;
            koalaokePoseUntil = Time.time + 0.38f;
            movement?.LockMovement(0.14f);

            float radius = 3.6f * (1f + (level - 1) * 0.06f);
            const float duration = 0.34f;
            KoalaokeVfx.SpawnSkill1OmniMicSlap(transform, radius, duration);

            yield return new WaitForSeconds(0.12f);

            float baseDamage = 75f * (1f + (level - 1) * 0.2f);
            float bonusDamage = stats != null ? stats.BaseDamage * 1.1f : 0f;
            bool critical = stats != null && UnityEngine.Random.value < stats.CriticalChance;
            float totalDamage = (baseDamage + bonusDamage) * (critical ? 1.5f : 1f);

            HashSet<int> hitIds = new HashSet<int>();
            DamageEnemiesAroundPointRadially(transform.position, radius, totalDamage, 6.2f, critical, enemyLayers, hitIds, 0.25f, 1.2f);

            yield return new WaitForSeconds(0.12f);
            FinishSkillExecution();
        }

        /// <summary>
        /// Skill 2 (E): Khuc Ca Vang Vong — Sings resonantly into the microphone to create multi-directional
        /// acoustic waves attacking enemies in all directions around Koalaoke
        /// ("dùng micro hát vang vọng tạo các cơn sóng tấn công kẻ địch ở nhiều phương hướng xung quanh (E)").
        /// </summary>
        private IEnumerator KoalaokeSkill2EchoingSingWavesRoutine(int level, LayerMask enemyLayers)
        {
            isExecutingSkill = true;
            allowsAutoCombatChaseWhileCasting = true;
            activeKoalaokePose = KoalaokePose.SingSoundWave;
            koalaokePoseUntil = Time.time + 0.75f;
            movement?.LockMovement(0.18f);

            float radius = 4.9f * (1f + (level - 1) * 0.06f);
            const float duration = 0.80f;
            KoalaokeVfx.SpawnSkill2EchoingSingWaves(transform, radius, duration);

            const int waveCount = 4;
            float waveInterval = duration / waveCount;
            float perWaveBase = 34f * (1f + (level - 1) * 0.2f);
            float perWaveBonus = stats != null ? stats.BaseDamage * 0.45f : 0f;

            for (int w = 0; w < waveCount; w++)
            {
                yield return new WaitForSeconds(waveInterval);
                bool critical = stats != null && UnityEngine.Random.value < stats.CriticalChance;
                float waveDamage = (perWaveBase + perWaveBonus) * (critical ? 1.5f : 1f);
                HashSet<int> waveHits = new HashSet<int>();
                DamageEnemiesAroundPointRadially(transform.position, radius, waveDamage, 4.4f, critical, enemyLayers, waveHits, 0.35f, 1.8f);
            }

            FinishSkillExecution();
        }

        /// <summary>
        /// Skill 3 (R): Toc Bien Du Kich — Detects enemies within a colossal radius and rapidly teleports
        /// directly to each enemy's coordinate to strike them down with the Microphone
        /// ("Tốc biến du kích: Koalaoke sẽ phát hiện kẻ địch trong bán kính khổng lồ rồi teleport tới từng tọa độ có kẻ địch để đánh lại địch").
        /// </summary>
        private IEnumerator KoalaokeSkill3TeleportBlitzRoutine(int level, LayerMask enemyLayers)
        {
            isExecutingSkill = true;
            activeKoalaokePose = KoalaokePose.TeleportBlitz;
            koalaokePoseUntil = Time.time + 0.45f;

            float hugeRadius = 22.0f * (1f + (level - 1) * 0.08f);
            Vector2 origin = transform.position;
            KoalaokeVfx.SpawnSkill3RadarScan(origin, hugeRadius);

            // Detect all distinct living enemies inside the huge radius
            Collider2D[] detected = Physics2D.OverlapCircleAll(origin, hugeRadius, enemyLayers);
            List<EnemyHealth> candidates = new List<EnemyHealth>();
            HashSet<int> seenRoots = new HashSet<int>();
            foreach (Collider2D col in detected)
            {
                if (col == null || col.CompareTag("Player")) continue;
                EnemyHealth eh = col.GetComponentInParent<EnemyHealth>();
                if (eh == null || !eh.IsAlive) continue;
                if (seenRoots.Add(eh.gameObject.GetHashCode()))
                {
                    candidates.Add(eh);
                }
            }

            // Build a greedy nearest-neighbor blitz chain (up to 12 targets)
            List<EnemyHealth> blitzOrder = new List<EnemyHealth>(Mathf.Min(12, candidates.Count));
            Vector2 cursor = origin;
            while (candidates.Count > 0 && blitzOrder.Count < 12)
            {
                int bestIdx = 0;
                float bestSq = float.PositiveInfinity;
                for (int i = 0; i < candidates.Count; i++)
                {
                    float sq = ((Vector2)candidates[i].transform.position - cursor).sqrMagnitude;
                    if (sq < bestSq)
                    {
                        bestSq = sq;
                        bestIdx = i;
                    }
                }
                EnemyHealth chosen = candidates[bestIdx];
                candidates.RemoveAt(bestIdx);
                blitzOrder.Add(chosen);
                cursor = chosen.transform.position;
            }

            Rigidbody2D playerRb = GetComponent<Rigidbody2D>();

            if (blitzOrder.Count == 0)
            {
                // If no enemies are in the huge radius, perform a crisp guerrilla blink strike forward
                Vector2 aimDir = combat != null && combat.AimDirection.sqrMagnitude > 0.001f
                    ? combat.AimDirection.normalized
                    : Vector2.right;
                Vector2 blinkStart = transform.position;
                Vector2 blinkEnd = movement != null
                    ? movement.MoveKinematically(aimDir * 2.4f)
                    : blinkStart + aimDir * 2.4f;
                transform.position = new Vector3(blinkEnd.x, blinkEnd.y, transform.position.z);
                KoalaokeVfx.SpawnSkill3TeleportBlitzStep(blinkStart, blinkEnd, aimDir);
                yield return new WaitForSeconds(0.16f);
                FinishSkillExecution();
                yield break;
            }

            movement?.CancelMovement();

            const float stepDelay = 0.09f;
            float baseStrikeDamage = 118f * (1f + (level - 1) * 0.22f);
            float bonusStrikeDamage = stats != null ? stats.BaseDamage * 1.45f : 0f;
            List<EnemyHealth> remainingTargets = new List<EnemyHealth>(blitzOrder);

            int stepIndex = 0;
            while (remainingTargets.Count > 0 && stepIndex < 12)
            {
                if (!IsKoalaokeActive || (health != null && !health.IsAlive))
                {
                    break;
                }

                // Remove dead/null/inactive entries first so indices cannot shift during nearest-target selection
                for (int c = remainingTargets.Count - 1; c >= 0; c--)
                {
                    EnemyHealth candidate = remainingTargets[c];
                    if (candidate == null || !candidate.IsAlive || !candidate.gameObject.activeInHierarchy)
                    {
                        remainingTargets.RemoveAt(c);
                    }
                }

                if (remainingTargets.Count == 0)
                {
                    break;
                }

                // Dynamically pick the live nearest remaining enemy so targets dodging mid-blitz are still caught
                Vector2 prevPos = transform.position;
                int nearestIdx = 0;
                float nearestSq = ((Vector2)remainingTargets[0].transform.position - prevPos).sqrMagnitude;
                for (int c = 1; c < remainingTargets.Count; c++)
                {
                    float sq = ((Vector2)remainingTargets[c].transform.position - prevPos).sqrMagnitude;
                    if (sq < nearestSq)
                    {
                        nearestSq = sq;
                        nearestIdx = c;
                    }
                }

                EnemyHealth targetEnemy = remainingTargets[nearestIdx];
                remainingTargets.RemoveAt(nearestIdx);

                Vector2 enemyPos = targetEnemy.transform.position;
                Vector2 arrivalPos = ResolveSafeTeleportPositionNearEnemy(enemyPos, prevPos);
                Vector2 strikeDir = enemyPos - arrivalPos;
                if (strikeDir.sqrMagnitude <= 0.001f)
                {
                    strikeDir = enemyPos - prevPos;
                }
                strikeDir = strikeDir.sqrMagnitude > 0.001f ? strikeDir.normalized : Vector2.right;

                // Teleport Koalaoke directly to the enemy coordinate
                if (playerRb != null)
                {
                    playerRb.position = arrivalPos;
                    playerRb.linearVelocity = Vector2.zero;
                }
                transform.position = new Vector3(arrivalPos.x, arrivalPos.y, transform.position.z);
                Physics2D.SyncTransforms();

                activeKoalaokePose = stepIndex % 2 == 0 ? KoalaokePose.TeleportBlitz : KoalaokePose.MicSlapOmni;
                koalaokePoseUntil = Time.time + stepDelay + 0.16f;
                combat?.SetAimDirection(strikeDir);

                KoalaokeVfx.SpawnSkill3TeleportBlitzStep(prevPos, arrivalPos, strikeDir);

                bool critical = stats != null && UnityEngine.Random.value < stats.CriticalChance;
                float hitDamage = (baseStrikeDamage + bonusStrikeDamage) * (critical ? 1.5f : 1f);
                HashSet<int> stepHits = new HashSet<int>();
                DamageEnemiesAroundPointRadially(enemyPos, 1.85f, hitDamage, 5.2f, critical, enemyLayers, stepHits, 0.25f, 1.2f);

                stepIndex++;
                yield return new WaitForSeconds(stepDelay);
            }

            movement?.LockMovement(0.08f);
            yield return new WaitForSeconds(0.08f);
            FinishSkillExecution();
        }

        private Vector2 ResolveSafeTeleportPositionNearEnemy(Vector2 enemyPos, Vector2 fromPos)
        {
            Vector2 approach = fromPos - enemyPos;
            Vector2 primaryDir = approach.sqrMagnitude > 0.001f ? approach.normalized : Vector2.left;
            int wallMask = movement != null ? movement.EffectiveMovementMask : GameplayCollisionRules.PlayerMovementMask;
            const float standOffset = 0.55f;
            const float checkRadius = 0.32f;

            float[] candidateAngles = { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f };
            foreach (float ang in candidateAngles)
            {
                Vector2 dir = Quaternion.Euler(0f, 0f, ang) * primaryDir;
                Vector2 candidate = enemyPos + dir * standOffset;
                if (ForestNavigation.Instance != null && !ForestNavigation.Instance.CanStandAt(candidate))
                {
                    continue;
                }
                if (Physics2D.OverlapCircle(candidate, checkRadius, wallMask) == null)
                {
                    return candidate;
                }
            }

            return enemyPos;
        }

        /// <summary>
        /// Skill 4 (F): Bay Koala Ho Ve — Summons a flock of baby Koalas like Koalaoke to protect the
        /// main character and push enemies far away with DOUBLE (2x) damage
        /// ("gọi bầy đàn gấu Koala con giống Koalaoke để bảo vệ nhân vật chính rồi đẩy ra xa kẻ địch với sát thương nhân đôi (F)").
        /// </summary>
        private IEnumerator KoalaokeSkill4BabyKoalaFlockRoutine(int level, LayerMask enemyLayers)
        {
            isExecutingSkill = true;
            activeKoalaokePose = KoalaokePose.TeleportBlitz;
            koalaokePoseUntil = Time.time + 0.65f;
            movement?.LockMovement(0.20f);

            float radius = 4.8f * (1f + (level - 1) * 0.06f);
            const float duration = 0.90f;
            KoalaokeVfx.SpawnSkill4BabyKoalaFlock(transform, radius, duration);

            // Phase 1: Protective ring of baby Koalas shielding the main character (heal + close-range guard)
            if (health != null && health.IsAlive && stats != null)
            {
                health.Heal(stats.MaxHealth * 0.18f);
            }

            yield return new WaitForSeconds(0.22f);
            float guardBase = (45f * (1f + (level - 1) * 0.18f)) + (stats != null ? stats.BaseDamage : 30f);
            HashSet<int> guardHits = new HashSet<int>();
            DamageEnemiesAroundPointRadially(transform.position, 2.3f, guardBase, 6.0f, false, enemyLayers, guardHits, 0.35f, 1.5f);

            // Phase 2: Baby Koalas surge outward, pushing enemies far away with DOUBLE (2.0x) damage!
            yield return new WaitForSeconds(0.24f);
            float standardBase = (78f * (1f + (level - 1) * 0.2f)) + (stats != null ? stats.BaseDamage : 36f);
            bool critical = stats != null && UnityEngine.Random.value < stats.CriticalChance;
            float doubleDamage = standardBase * 2.0f * (critical ? 1.5f : 1f);

            Vector2 center = transform.position;
            HashSet<int> pushHits = new HashSet<int>();
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius, enemyLayers);
            foreach (Collider2D hit in hits)
            {
                if (hit == null || hit.CompareTag("Player")) continue;
                Vector2 toEnemy = (Vector2)hit.transform.position - center;
                Vector2 pushDir = toEnemy.sqrMagnitude > 0.001f ? toEnemy.normalized : Vector2.right;

                int countBefore = pushHits.Count;
                TryApplySkillDamage(hit, center, pushDir, doubleDamage, 14.0f, critical, pushHits, 0.45f, 2.5f);
                if (pushHits.Count > countBefore)
                {
                    // Push enemy far away while respecting arena walls so Koalaoke can route right back to finish them
                    Transform enemyRoot = hit.GetComponentInParent<EnemyHealth>()?.transform ?? hit.transform;
                    Rigidbody2D enemyRb = enemyRoot.GetComponent<Rigidbody2D>();
                    float desiredPushDist = Mathf.Max(toEnemy.magnitude + 2.2f, radius * 0.92f);
                    Vector2 pushedPos = ResolveSafePushPosition(center, pushDir, desiredPushDist);
                    if (enemyRb != null)
                    {
                        enemyRb.position = pushedPos;
                    }
                    enemyRoot.position = new Vector3(pushedPos.x, pushedPos.y, enemyRoot.position.z);
                }
            }

            yield return new WaitForSeconds(0.16f);
            FinishSkillExecution();
        }

        // =====================================================================
        // SON TINH — 4 SIGNATURE MOUNTAIN & BOULDER SKILLS
        // =====================================================================

        /// <summary>
        /// Skill 1 (Q): Lifts a giant blue-grey boulder overhead (matching the reference illustration)
        /// and hurls it at the enemy, shattering for heavy AoE damage and knockback.
        /// </summary>
        private IEnumerator SonTinhSkill1BoulderThrowRoutine(Vector2 aim, Vector2? targetPosition, int level, LayerMask enemyLayers)
        {
            isExecutingSkill = true;
            activeSonTinhPose = SonTinhPose.BoulderLift;
            sonTinhPoseUntil = Time.time + 0.36f;
            movement?.LockMovement(0.20f);

            float maxRange = 6.2f * (1f + (level - 1) * 0.06f);
            float impactRadius = 2.65f * (1f + (level - 1) * 0.05f);

            // Brief overhead boulder-lift windup so the iconic pose is clearly visible
            yield return new WaitForSeconds(0.10f);

            Vector2 origin = transform.position;
            Vector2 impactPoint = ResolveBoulderTarget(origin, aim, targetPosition, maxRange, enemyLayers);
            Vector2 throwDir = impactPoint - origin;
            if (throwDir.sqrMagnitude > 0.001f)
            {
                throwDir.Normalize();
                combat?.SetAimDirection(throwDir);
            }
            else
            {
                throwDir = aim;
            }

            const float flightTime = 0.20f;
            SonTinhVfx.SpawnSkill1BoulderThrow(origin, impactPoint, flightTime, impactRadius);

            yield return new WaitForSeconds(flightTime);

            float baseDamage = 72f * (1f + (level - 1) * 0.2f);
            float bonusDamage = stats != null ? stats.BaseDamage * 0.95f : 0f;
            bool critical = stats != null && UnityEngine.Random.value < stats.CriticalChance;
            float totalDamage = (baseDamage + bonusDamage) * (critical ? 1.5f : 1f);

            HashSet<int> hitIds = new HashSet<int>();
            // Damage enemies in the impact crater + any enemy clipped along the boulder's throw corridor
            DamageEnemiesInCircle(impactPoint, impactRadius, totalDamage, throwDir, 7.5f, critical, enemyLayers, hitIds, 0.35f, 1.4f);

            float throwDist = Vector2.Distance(origin, impactPoint);
            if (throwDist > 1.2f)
            {
                Vector2 midCenter = (origin + impactPoint) * 0.5f;
                float angleDeg = Mathf.Atan2(throwDir.y, throwDir.x) * Mathf.Rad2Deg;
                Collider2D[] corridorHits = Physics2D.OverlapBoxAll(midCenter, new Vector2(throwDist, 1.6f), angleDeg, enemyLayers);
                foreach (Collider2D hit in corridorHits)
                {
                    TryApplySkillDamage(hit, origin, throwDir, totalDamage, 7.0f, critical, hitIds, 0.35f, 1.2f);
                }
            }

            yield return new WaitForSeconds(0.10f);
            FinishSkillExecution();
        }

        /// <summary>
        /// Skill 2 (E): Raises both hands palms-up skyward ("2 tay ngửa ra dâng lên cao")
        /// to erupt a colossal rocky mountain right at the enemy's area ("ở khu vực có địch").
        /// </summary>
        private IEnumerator SonTinhSkill2RaiseMountainAtEnemyRoutine(Vector2 aim, Vector2? targetPosition, int level, LayerMask enemyLayers)
        {
            isExecutingSkill = true;
            activeSonTinhPose = SonTinhPose.PalmsRaiseSkyward;
            sonTinhPoseUntil = Time.time + 0.54f;
            movement?.LockMovement(0.28f);

            float searchRange = 7.4f * (1f + (level - 1) * 0.06f);
            float mountainRadius = 2.85f * (1f + (level - 1) * 0.05f);
            Vector2 origin = transform.position;
            Vector2 zoneCenter = ResolveEnemyMountainZone(origin, aim, targetPosition, searchRange, enemyLayers);

            Vector2 toZone = zoneCenter - origin;
            if (toZone.sqrMagnitude > 0.001f)
            {
                combat?.SetAimDirection(toZone.normalized);
            }

            const float preTremor = 0.12f;
            SonTinhVfx.SpawnSkill2RaiseMountainAtEnemy(transform, zoneCenter, mountainRadius, preTremor);

            yield return new WaitForSeconds(preTremor);

            // Primary mountain eruption damage
            float eruptionDamage = (68f * (1f + (level - 1) * 0.2f)) + (stats != null ? stats.BaseDamage * 0.90f : 0f);
            bool critical = stats != null && UnityEngine.Random.value < stats.CriticalChance;
            HashSet<int> eruptionHits = new HashSet<int>();
            DamageEnemiesAroundPointRadially(zoneCenter, mountainRadius, eruptionDamage * (critical ? 1.5f : 1f),
                6.8f, critical, enemyLayers, eruptionHits, 0.40f, 2.0f);

            // Secondary seismic tremor on the risen mountain slopes
            yield return new WaitForSeconds(0.20f);
            float aftershockDamage = (26f * (1f + (level - 1) * 0.2f)) + (stats != null ? stats.BaseDamage * 0.35f : 0f);
            HashSet<int> aftershockHits = new HashSet<int>();
            DamageEnemiesAroundPointRadially(zoneCenter, mountainRadius, aftershockDamage,
                3.5f, false, enemyLayers, aftershockHits, 0f, 0f);

            yield return new WaitForSeconds(0.14f);
            FinishSkillExecution();
        }

        /// <summary>
        /// Skill 3 (R): Slams both fists into the earth ("đấm lòng đất") to unleash a chain of
        /// 5 consecutive mountain ridges advancing forward ("dãy núi liên hoàn tiến về phía trước").
        /// </summary>
        private IEnumerator SonTinhSkill3CascadingRidgesRoutine(Vector2 dir, int level, LayerMask enemyLayers)
        {
            isExecutingSkill = true;
            activeSonTinhPose = SonTinhPose.GroundSlam;
            sonTinhPoseUntil = Time.time + 0.56f;
            movement?.LockMovement(0.32f);

            yield return new WaitForSeconds(0.08f);

            Vector2 origin = transform.position;
            dir = ReacquireLiveEnemyDirection(origin, dir, null, 7.2f, enemyLayers, out _);
            SonTinhVfx.SpawnSkill3GroundSlamOrigin(origin, dir);

            const int ridgeCount = 5;
            float stepDistance = 1.32f * (1f + (level - 1) * 0.04f);
            float ridgeWidth = 2.65f * (1f + (level - 1) * 0.04f);
            const float ridgeDepth = 1.85f;
            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            float baseFirstHit = (60f * (1f + (level - 1) * 0.2f)) + (stats != null ? stats.BaseDamage * 0.85f : 0f);
            Dictionary<int, int> hitCountsByEnemy = new Dictionary<int, int>();

            for (int w = 0; w < ridgeCount; w++)
            {
                if (health != null && !health.IsAlive)
                {
                    break;
                }

                float dist = (w + 1) * stepDistance;
                Vector2 ridgeCenter = origin + dir * dist;
                SonTinhVfx.SpawnSkill3MountainRidgeWave(ridgeCenter, dir, ridgeWidth, w);

                bool critical = stats != null && UnityEngine.Random.value < stats.CriticalChance;
                Collider2D[] hits = Physics2D.OverlapBoxAll(ridgeCenter, new Vector2(ridgeDepth, ridgeWidth), angleDeg, enemyLayers);
                HashSet<int> waveHitIds = new HashSet<int>();

                foreach (Collider2D hit in hits)
                {
                    if (hit == null || hit.CompareTag("Player"))
                    {
                        continue;
                    }

                    IDamageable damageable = hit.GetComponentInParent<IDamageable>();
                    int rootId = hit.transform.root.gameObject.GetHashCode();
                    if (damageable == null || !damageable.IsAlive || !waveHitIds.Add(rootId))
                    {
                        continue;
                    }

                    hitCountsByEnemy.TryGetValue(rootId, out int priorHits);
                    hitCountsByEnemy[rootId] = priorHits + 1;

                    float scale = priorHits == 0 ? 1f : 0.35f;
                    float dmg = baseFirstHit * scale * (critical ? 1.5f : 1f);
                    damageable.TakeDamage(new DamageInfo(dmg, gameObject,
                        hit.ClosestPoint(ridgeCenter), dir, priorHits == 0 ? 6.2f : 3.5f, critical));
                }

                yield return new WaitForSeconds(0.08f);
            }

            yield return new WaitForSeconds(0.08f);
            FinishSkillExecution();
        }

        /// <summary>
        /// Skill 4 (F): Raises both hands palms-up skyward ("2 tay ngửa ra dâng lên")
        /// to erect concentric 360-degree mountain ranges around Son Tinh when surrounded by enemies.
        /// </summary>
        private IEnumerator SonTinhSkill4SurroundingMountainsRoutine(int level, LayerMask enemyLayers)
        {
            isExecutingSkill = true;
            allowsAutoCombatChaseWhileCasting = true;
            activeSonTinhPose = SonTinhPose.PalmsRaiseSkyward;
            const float totalDuration = 0.92f;
            sonTinhPoseUntil = Time.time + totalDuration;
            movement?.LockMovement(0.36f);
            health?.BeginDodgeInvulnerability(0.45f);

            float radius = 3.85f * (1f + (level - 1) * 0.06f);
            SonTinhVfx.SpawnSkill4SurroundingMountains(transform, radius, totalDuration);

            const int pulseCount = 3;
            float basePerPulse = (38f * (1f + (level - 1) * 0.2f)) + (stats != null ? stats.BaseDamage * 0.45f : 0f);

            yield return new WaitForSeconds(0.08f);

            for (int p = 0; p < pulseCount; p++)
            {
                if (health != null && !health.IsAlive)
                {
                    break;
                }

                bool critical = stats != null && UnityEngine.Random.value < stats.CriticalChance;
                float pulseDmg = basePerPulse * (critical ? 1.5f : 1f);
                HashSet<int> pulseHits = new HashSet<int>();
                DamageEnemiesAroundPointRadially(transform.position, radius, pulseDmg,
                    6.5f, critical, enemyLayers, pulseHits, 0.35f, 1.5f);

                yield return new WaitForSeconds(0.22f);
            }

            FinishSkillExecution();
        }

        private Vector2 ResolveBoulderTarget(Vector2 origin, Vector2 aim, Vector2? targetPosition, float maxRange, LayerMask enemyLayers)
        {
            if (targetPosition.HasValue)
            {
                Vector2 delta = targetPosition.Value - origin;
                float clampedDist = Mathf.Clamp(delta.magnitude, 1.2f, maxRange);
                Vector2 desired = delta.sqrMagnitude > 0.001f ? origin + delta.normalized * clampedDist : origin + aim * 3.5f;

                if (TryFindNearestEnemyNearPoint(desired, 4.5f, origin, maxRange, enemyLayers, out Vector2 snappedEnemy))
                {
                    return snappedEnemy;
                }

                return desired;
            }

            // Look for an enemy ahead in the aim cone first
            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, maxRange, enemyLayers);
            float bestScore = float.PositiveInfinity;
            Vector2 bestPos = Vector2.zero;
            bool found = false;

            foreach (Collider2D hit in hits)
            {
                if (hit == null || hit.CompareTag("Player"))
                {
                    continue;
                }

                IDamageable dmg = hit.GetComponentInParent<IDamageable>();
                if (dmg == null || !dmg.IsAlive)
                {
                    continue;
                }

                Vector2 pos = hit.transform.position;
                Vector2 toEnemy = pos - origin;
                float dist = toEnemy.magnitude;
                if (dist < 0.2f)
                {
                    continue;
                }

                float angle = Vector2.Angle(aim, toEnemy);
                if (angle <= 65f)
                {
                    float score = dist + angle * 0.05f;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestPos = pos;
                        found = true;
                    }
                }
            }

            if (found)
            {
                return bestPos;
            }

            if (Camera.main != null && Mouse.current != null)
            {
                Vector2 mouseWorld = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                Vector2 d = mouseWorld - origin;
                if (d.sqrMagnitude > 0.01f)
                {
                    return origin + d.normalized * Mathf.Clamp(d.magnitude, 1.8f, maxRange);
                }
            }

            return origin + aim * Mathf.Min(4.2f, maxRange);
        }

        private Vector2 ResolveEnemyMountainZone(Vector2 origin, Vector2 aim, Vector2? targetPosition, float searchRange, LayerMask enemyLayers)
        {
            if (targetPosition.HasValue)
            {
                Vector2 delta = targetPosition.Value - origin;
                Vector2 clamped = delta.sqrMagnitude > 0.001f
                    ? origin + delta.normalized * Mathf.Min(delta.magnitude, searchRange)
                    : origin + aim * 3.8f;

                if (TryFindNearestEnemyNearPoint(clamped, 3.2f, origin, searchRange, enemyLayers, out Vector2 enemyPos))
                {
                    return enemyPos;
                }

                return clamped;
            }

            // Collect all live enemies within searchRange so the mountain rises right where enemies are!
            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, searchRange, enemyLayers);
            List<Vector2> enemyPositions = new List<Vector2>();
            HashSet<int> seenRoots = new HashSet<int>();

            foreach (Collider2D hit in hits)
            {
                if (hit == null || hit.CompareTag("Player"))
                {
                    continue;
                }

                IDamageable dmg = hit.GetComponentInParent<IDamageable>();
                int rootId = hit.transform.root.gameObject.GetHashCode();
                if (dmg != null && dmg.IsAlive && seenRoots.Add(rootId))
                {
                    enemyPositions.Add(hit.transform.position);
                }
            }

            if (enemyPositions.Count > 0)
            {
                // Pick the enemy position with the highest cluster density + aim alignment
                Vector2 bestClusterPos = enemyPositions[0];
                float bestWeight = float.NegativeInfinity;

                for (int i = 0; i < enemyPositions.Count; i++)
                {
                    Vector2 candidate = enemyPositions[i];
                    int neighbors = 0;
                    Vector2 centroid = Vector2.zero;
                    for (int j = 0; j < enemyPositions.Count; j++)
                    {
                        if (Vector2.Distance(candidate, enemyPositions[j]) <= 2.5f)
                        {
                            neighbors++;
                            centroid += enemyPositions[j];
                        }
                    }

                    Vector2 toCand = candidate - origin;
                    float alignment = toCand.sqrMagnitude > 0.01f ? Vector2.Dot(aim, toCand.normalized) : 0f;
                    float weight = neighbors * 3.0f + alignment * 1.5f - toCand.magnitude * 0.12f;
                    if (weight > bestWeight)
                    {
                        bestWeight = weight;
                        bestClusterPos = neighbors > 0 ? centroid / neighbors : candidate;
                    }
                }

                return bestClusterPos;
            }

            return origin + aim * Mathf.Min(3.8f, searchRange);
        }

        private static bool TryFindNearestEnemyNearPoint(Vector2 point, float snapRadius, Vector2 origin, float maxOriginDist,
            LayerMask enemyLayers, out Vector2 enemyPos)
        {
            enemyPos = point;
            Collider2D[] hits = Physics2D.OverlapCircleAll(point, snapRadius, enemyLayers);
            float nearestSq = float.PositiveInfinity;
            bool found = false;

            foreach (Collider2D hit in hits)
            {
                if (hit == null || hit.CompareTag("Player"))
                {
                    continue;
                }

                IDamageable dmg = hit.GetComponentInParent<IDamageable>();
                if (dmg == null || !dmg.IsAlive)
                {
                    continue;
                }

                Vector2 pos = hit.transform.position;
                if (Vector2.Distance(origin, pos) > maxOriginDist + 0.5f)
                {
                    continue;
                }

                float sq = (pos - point).sqrMagnitude;
                if (sq < nearestSq)
                {
                    nearestSq = sq;
                    enemyPos = pos;
                    found = true;
                }
            }

            return found;
        }

        private void DamageEnemiesInCircle(Vector2 center, float radius, float damage, Vector2 pushDir, float knockbackForce,
            bool critical, LayerMask enemyLayers, HashSet<int> hitIds, float slowAmount, float slowDuration)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius, enemyLayers);
            foreach (Collider2D hit in hits)
            {
                TryApplySkillDamage(hit, center, pushDir, damage, knockbackForce, critical, hitIds, slowAmount, slowDuration);
            }
        }

        private void DamageEnemiesAroundPointRadially(Vector2 center, float radius, float damage, float knockbackForce,
            bool critical, LayerMask enemyLayers, HashSet<int> hitIds, float slowAmount, float slowDuration)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius, enemyLayers);
            foreach (Collider2D hit in hits)
            {
                if (hit == null)
                {
                    continue;
                }

                Vector2 push = (Vector2)hit.transform.position - center;
                if (push.sqrMagnitude < 0.001f)
                {
                    push = Vector2.right;
                }

                TryApplySkillDamage(hit, center, push.normalized, damage, knockbackForce, critical, hitIds, slowAmount, slowDuration);
            }
        }

        private void TryApplySkillDamage(Collider2D hit, Vector2 hitOrigin, Vector2 pushDir, float damage, float knockbackForce,
            bool critical, HashSet<int> hitIds, float slowAmount, float slowDuration)
        {
            if (hit == null || hit.CompareTag("Player"))
            {
                return;
            }

            IDamageable damageable = hit.GetComponentInParent<IDamageable>();
            int rootId = hit.transform.root.gameObject.GetHashCode();
            if (damageable == null || !damageable.IsAlive || !hitIds.Add(rootId))
            {
                return;
            }

            damageable.TakeDamage(new DamageInfo(damage, gameObject,
                hit.ClosestPoint(hitOrigin), pushDir, knockbackForce, critical));

            if (slowAmount > 0f && slowDuration > 0f)
            {
                EnemyMovement enemyMovement = hit.GetComponentInParent<EnemyMovement>();
                enemyMovement?.ApplySlow(slowAmount, slowDuration);
            }
        }

        // =====================================================================
        // THANH GIONG — 4 SIGNATURE IRON HORSE & IVORY BAMBOO SKILLS
        // =====================================================================

        private IEnumerator Skill1IronSwordHorseRoutine(Vector2 dir, int level, LayerMask enemyLayers)
        {
            isExecutingSkill = true;
            swordPoseUntil = Time.time + 0.42f;
            float range = 3.2f * (1f + (level - 1) * 0.08f);
            dir = ReacquireLiveEnemyDirection(transform.position, dir, null, range + 2.2f, enemyLayers, out _);
            ThanhGiongVfx.SpawnSkill1IronSwordHorse(transform, dir, range);

            Rigidbody2D body = GetComponent<Rigidbody2D>();
            const float lungeDuration = 0.14f;
            const float lungeDistance = 1.85f;
            float elapsed = 0f;
            while (elapsed < lungeDuration)
            {
                yield return new WaitForFixedUpdate();
                float dt = Mathf.Min(Time.fixedDeltaTime, lungeDuration - elapsed);
                elapsed += dt;
                Vector2 liveDir = ReacquireLiveEnemyDirection(transform.position, dir, null, range + 1.5f, enemyLayers, out _);
                if (Vector2.Angle(dir, liveDir) <= 55f)
                {
                    dir = liveDir;
                }
                Vector2 step = dir * (lungeDistance / lungeDuration) * dt;
                if (movement != null)
                {
                    movement.MoveKinematically(step);
                }
                else if (body != null)
                {
                    body.MovePosition(body.position + step);
                }
            }

            float baseDamage = 55f * (1f + (level - 1) * 0.2f);
            float bonusDamage = stats != null ? stats.BaseDamage * 0.85f : 0f;
            bool critical = stats != null && UnityEngine.Random.value < stats.CriticalChance;
            float totalDamage = (baseDamage + bonusDamage) * (critical ? 1.5f : 1f);

            HashSet<int> hitIds = new HashSet<int>();
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, range, enemyLayers);
            foreach (Collider2D hit in hits)
            {
                if (hit == null || hit.CompareTag("Player"))
                {
                    continue;
                }

                Vector2 toTarget = (Vector2)hit.transform.position - (Vector2)transform.position;
                if (toTarget.sqrMagnitude > 0.001f && Vector2.Angle(dir, toTarget) > 75f)
                {
                    continue;
                }

                IDamageable damageable = hit.GetComponentInParent<IDamageable>();
                int rootId = hit.transform.root.gameObject.GetHashCode();
                if (damageable != null && damageable.IsAlive && hitIds.Add(rootId))
                {
                    damageable.TakeDamage(new DamageInfo(totalDamage, gameObject,
                        hit.ClosestPoint(transform.position), dir, 6.5f, critical));
                }
            }

            yield return new WaitForSeconds(0.16f);
            FinishSkillExecution();
        }

        private IEnumerator Skill2SingleBambooSmashRoutine(Vector2 dir, int level, LayerMask enemyLayers)
        {
            isExecutingSkill = true;
            bambooPoseUntil = Time.time + 0.44f;
            float length = 4.6f * (1f + (level - 1) * 0.08f);
            const float halfWidth = 1.15f;
            movement?.LockMovement(0.28f);
            dir = ReacquireLiveEnemyDirection(transform.position, dir, null, length + 1.2f, enemyLayers, out _);
            ThanhGiongVfx.SpawnSkill2SingleBambooSmash(transform, dir, length);

            yield return new WaitForSeconds(0.11f);
            Vector2 origin = transform.position;
            dir = ReacquireLiveEnemyDirection(origin, dir, null, length + 1.2f, enemyLayers, out _);

            float baseDamage = 64f * (1f + (level - 1) * 0.2f);
            float bonusDamage = stats != null ? stats.BaseDamage * 0.9f : 0f;
            bool critical = stats != null && UnityEngine.Random.value < stats.CriticalChance;
            float totalDamage = (baseDamage + bonusDamage) * (critical ? 1.5f : 1f);

            Vector2 boxCenter = origin + dir * (length * 0.5f);
            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            HashSet<int> hitIds = new HashSet<int>();
            Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, new Vector2(length, halfWidth * 2f), angleDeg, enemyLayers);
            foreach (Collider2D hit in hits)
            {
                if (hit == null || hit.CompareTag("Player"))
                {
                    continue;
                }

                IDamageable damageable = hit.GetComponentInParent<IDamageable>();
                int rootId = hit.transform.root.gameObject.GetHashCode();
                if (damageable != null && damageable.IsAlive && hitIds.Add(rootId))
                {
                    damageable.TakeDamage(new DamageInfo(totalDamage, gameObject,
                        hit.ClosestPoint(origin), dir, 7.5f, critical));
                    EnemyMovement enemyMovement = hit.GetComponentInParent<EnemyMovement>();
                    enemyMovement?.ApplySlow(0.45f, 2.2f + level * 0.2f);
                }
            }

            yield return new WaitForSeconds(0.18f);
            FinishSkillExecution();
        }

        private IEnumerator Skill3MountedBambooSpin360Routine(int level, LayerMask enemyLayers)
        {
            isExecutingSkill = true;
            allowsAutoCombatChaseWhileCasting = true;
            const float duration = 1.38f;
            const int pulseCount = 6;
            float radius = 3.25f * (1f + (level - 1) * 0.06f);
            bambooPoseUntil = Time.time + duration;

            ThanhGiongVfx.SpawnSkill3MountedBambooSpin360(transform, radius, duration);

            float pulseInterval = duration / pulseCount;
            float basePerHit = 26f * (1f + (level - 1) * 0.2f);
            float bonusPerHit = stats != null ? stats.BaseDamage * 0.35f : 0f;

            for (int p = 0; p < pulseCount; p++)
            {
                if (health != null && !health.IsAlive)
                {
                    break;
                }

                bool critical = stats != null && UnityEngine.Random.value < stats.CriticalChance;
                float hitDamage = (basePerHit + bonusPerHit) * (critical ? 1.5f : 1f);
                HashSet<int> hitIds = new HashSet<int>();
                Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, radius, enemyLayers);
                foreach (Collider2D hit in hits)
                {
                    if (hit == null || hit.CompareTag("Player"))
                    {
                        continue;
                    }

                    IDamageable damageable = hit.GetComponentInParent<IDamageable>();
                    int rootId = hit.transform.root.gameObject.GetHashCode();
                    if (damageable != null && damageable.IsAlive && hitIds.Add(rootId))
                    {
                        Vector2 pushDir = (Vector2)hit.transform.position - (Vector2)transform.position;
                        if (pushDir.sqrMagnitude < 0.001f)
                        {
                            pushDir = Vector2.right;
                        }

                        damageable.TakeDamage(new DamageInfo(hitDamage, gameObject,
                            hit.ClosestPoint(transform.position), pushDir.normalized, 4.2f, critical));
                    }
                }

                yield return new WaitForSeconds(pulseInterval);
            }

            FinishSkillExecution();
        }

        private IEnumerator Skill4HorseBambooChargeRoutine(Vector2 dir, int level, LayerMask enemyLayers)
        {
            isExecutingSkill = true;
            const float chargeDuration = 0.42f;
            float chargeDistance = 5.8f * (1f + (level - 1) * 0.05f);
            const float sweepRadius = 1.65f;
            bambooPoseUntil = Time.time + chargeDuration + 0.15f;
            dir = ReacquireLiveEnemyDirection(transform.position, dir, null, chargeDistance + 2f, enemyLayers, out _);

            ThanhGiongVfx.SpawnSkill4HorseBambooCharge(transform, dir, chargeDuration);

            Rigidbody2D body = GetComponent<Rigidbody2D>();
            bool disabledMovement = false;
            if (movement != null && movement.enabled)
            {
                movement.enabled = false;
                disabledMovement = true;
            }

            health?.BeginDodgeInvulnerability(chargeDuration + 0.1f);

            float baseSweepDamage = 38f * (1f + (level - 1) * 0.2f);
            float bonusSweepDamage = stats != null ? stats.BaseDamage * 0.55f : 0f;
            Dictionary<int, float> nextHitTimeByEnemy = new Dictionary<int, float>();

            float elapsed = 0f;
            float chargeSpeed = chargeDistance / chargeDuration;
            while (elapsed < chargeDuration)
            {
                yield return new WaitForFixedUpdate();
                float dt = Mathf.Min(Time.fixedDeltaTime, chargeDuration - elapsed);
                elapsed += dt;

                Vector2 prevPos = body != null ? body.position : (Vector2)transform.position;
                Vector2 step = dir * chargeSpeed * dt;
                Vector2 newPos;
                if (movement != null)
                {
                    newPos = movement.MoveKinematically(step);
                }
                else if (body != null)
                {
                    newPos = prevPos + step;
                    body.MovePosition(newPos);
                }
                else
                {
                    newPos = prevPos + step;
                    transform.position = newPos;
                }

                Collider2D[] hits = Physics2D.OverlapCircleAll(newPos, sweepRadius, enemyLayers);
                foreach (Collider2D hit in hits)
                {
                    if (hit == null || hit.CompareTag("Player"))
                    {
                        continue;
                    }

                    IDamageable damageable = hit.GetComponentInParent<IDamageable>();
                    int rootId = hit.transform.root.gameObject.GetHashCode();
                    if (damageable == null || !damageable.IsAlive)
                    {
                        continue;
                    }

                    if (nextHitTimeByEnemy.TryGetValue(rootId, out float readyAt) && Time.time < readyAt)
                    {
                        continue;
                    }

                    nextHitTimeByEnemy[rootId] = Time.time + 0.14f;
                    bool critical = stats != null && UnityEngine.Random.value < stats.CriticalChance;
                    float dmg = (baseSweepDamage + bonusSweepDamage) * (critical ? 1.5f : 1f);
                    damageable.TakeDamage(new DamageInfo(dmg, gameObject,
                        hit.ClosestPoint(newPos), dir, 6.8f, critical));
                }
            }

            yield return new WaitForFixedUpdate();

            float finisherDamage = (46f * (1f + (level - 1) * 0.2f)) + (stats != null ? stats.BaseDamage * 0.65f : 0f);
            HashSet<int> finisherHits = new HashSet<int>();
            foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, 2.55f, enemyLayers))
            {
                if (hit == null || hit.CompareTag("Player"))
                {
                    continue;
                }

                IDamageable damageable = hit.GetComponentInParent<IDamageable>();
                int rootId = hit.transform.root.gameObject.GetHashCode();
                if (damageable != null && damageable.IsAlive && finisherHits.Add(rootId))
                {
                    damageable.TakeDamage(new DamageInfo(finisherDamage, gameObject,
                        hit.ClosestPoint(transform.position), dir, 8f, false));
                }
            }

            if (disabledMovement && movement != null)
            {
                movement.enabled = true;
            }

            FinishSkillExecution();
        }

        public void EnsureSkillDefinitions()
        {
            if (thanhGiongSkills == null || thanhGiongSkills.Length != 4 || thanhGiongSkills[0] == null)
            {
                thanhGiongSkills = new[]
                {
                    CreateRuntimeSkillData(
                        "ThanhGiong",
                        SkillId.Fireball,
                        "Kiếm Sắt Chiến Mã",
                        "Thúc ngựa sắt chồm lên phun lửa, kết hợp vung kiếm sắt chém càn quét kẻ địch phía trước.",
                        ThanhGiongVisualFactory.GetSkillIcon(0),
                        55f, 16f, 2.4f, 3.2f,
                        new Color(1f, 0.58f, 0.15f, 1f)),
                    CreateRuntimeSkillData(
                        "ThanhGiong",
                        SkillId.IceDash,
                        "Tre Ngà Quật Địch",
                        "Dùng 1 cây tre ngà khổng lồ quật mạnh xuống kẻ địch phía trước, gây chấn động và làm chậm.",
                        ThanhGiongVisualFactory.GetSkillIcon(1),
                        64f, 20f, 3.6f, 4.6f,
                        new Color(0.68f, 0.88f, 0.22f, 1f)),
                    CreateRuntimeSkillData(
                        "ThanhGiong",
                        SkillId.SwordSpin,
                        "Thần Mã Quật Tre 360°",
                        "Khi đang cưỡi ngựa sắt, vung cụm vài cây tre ngà quật 360 độ liên hoàn quanh bản thân.",
                        ThanhGiongVisualFactory.GetSkillIcon(2),
                        156f, 26f, 5.2f, 3.25f,
                        new Color(0.95f, 0.82f, 0.20f, 1f)),
                    CreateRuntimeSkillData(
                        "ThanhGiong",
                        SkillId.LightningStrike,
                        "Thiết Mã Càn Lướt",
                        "Cưỡi ngựa sắt phun lửa cùng vài cây tre cầm trên tay càn lướt xuyên qua đám kẻ địch.",
                        ThanhGiongVisualFactory.GetSkillIcon(3),
                        118f, 28f, 5.8f, 5.8f,
                        new Color(1f, 0.42f, 0.12f, 1f))
                };
            }

            if (sonTinhSkills == null || sonTinhSkills.Length != 4 || sonTinhSkills[0] == null)
            {
                sonTinhSkills = new[]
                {
                    CreateRuntimeSkillData(
                        "SonTinh",
                        SkillId.Fireball,
                        "Ném Đại Thạch",
                        "Nâng tảng đá lớn qua đầu rồi ném mạnh vào kẻ địch, đập vỡ gây sát thương nổ diện rộng.",
                        SonTinhVisualFactory.GetSkillIcon(0),
                        72f, 16f, 2.6f, 6.2f,
                        new Color(0.45f, 0.68f, 0.96f, 1f)),
                    CreateRuntimeSkillData(
                        "SonTinh",
                        SkillId.IceDash,
                        "Dâng Núi Trấn Địch",
                        "Dùng 2 tay ngửa ra dâng lên cao để dâng thành ngọn núi trồi lên ngay khu vực có địch.",
                        SonTinhVisualFactory.GetSkillIcon(1),
                        94f, 22f, 4.0f, 7.4f,
                        new Color(0.42f, 0.82f, 0.48f, 1f)),
                    CreateRuntimeSkillData(
                        "SonTinh",
                        SkillId.SwordSpin,
                        "Đấm Đất Dựng Núi",
                        "Đấm mạnh xuống lòng đất tạo các dãy núi liên hoàn tiến thẳng về phía trước nghiền nát địch.",
                        SonTinhVisualFactory.GetSkillIcon(2),
                        110f, 25f, 4.8f, 6.8f,
                        new Color(0.96f, 0.68f, 0.22f, 1f)),
                    CreateRuntimeSkillData(
                        "SonTinh",
                        SkillId.LightningStrike,
                        "Bát Phương Quần Sơn",
                        "Dùng 2 tay ngửa ra dâng lên cao dựng các dãy núi 360° vây quanh bản thân khi bị địch bao vây.",
                        SonTinhVisualFactory.GetSkillIcon(3),
                        114f, 28f, 5.6f, 3.85f,
                        new Color(1f, 0.84f, 0.28f, 1f))
                };
            }

            if (anDuongVuongSkills == null || anDuongVuongSkills.Length != 4 || anDuongVuongSkills[0] == null)
            {
                anDuongVuongSkills = new[]
                {
                    CreateRuntimeSkillData(
                        "AnDuongVuong",
                        SkillId.Fireball,
                        "Nhất Tiễn Thấu Giáp",
                        "Giương Nỏ Thần Liên Châu bắn 1 mũi tên đồng Cổ Loa xuyên phá cực mạnh về phía kẻ địch.",
                        AnDuongVuongVisualFactory.GetSkillIcon(0),
                        72f, 14f, 2.2f, 8.2f,
                        new Color(1f, 0.72f, 0.20f, 1f)),
                    CreateRuntimeSkillData(
                        "AnDuongVuong",
                        SkillId.IceDash,
                        "Tam Tiễn Tề Phát",
                        "Kích hoạt nỏ thần đồng loạt bắn 3 mũi tên chỉa ra 3 hướng tỏa rộng quét sạch đội hình địch.",
                        AnDuongVuongVisualFactory.GetSkillIcon(1),
                        50f, 20f, 3.8f, 7.8f,
                        new Color(0.35f, 0.90f, 0.65f, 1f)),
                    CreateRuntimeSkillData(
                        "AnDuongVuong",
                        SkillId.SwordSpin,
                        "Hô Thiên Giáng Tiễn",
                        "Hô trời chỉa nỏ thần triệu gọi cơn mưa bão tên Cổ Loa dội thẳng xuống đầu kẻ địch phía trước mặt.",
                        AnDuongVuongVisualFactory.GetSkillIcon(2),
                        130f, 26f, 5.6f, 5.5f,
                        new Color(0.30f, 0.85f, 1.00f, 1f)),
                    CreateRuntimeSkillData(
                        "AnDuongVuong",
                        SkillId.LightningStrike,
                        "Thiên Tru Thần Tiễn",
                        "Khóa mục tiêu từ xa, hô thiên giáng một đại trận bão tên kim sắc thần uy trút xuống hủy diệt kẻ địch, hồi chiêu lâu hơn.",
                        AnDuongVuongVisualFactory.GetSkillIcon(3),
                        210f, 36f, 14.0f, 11.5f,
                        new Color(1f, 0.38f, 0.15f, 1f))
                };
            }

            if (koalaokeSkills == null || koalaokeSkills.Length != 4 || koalaokeSkills[0] == null)
            {
                koalaokeSkills = new[]
                {
                    CreateRuntimeSkillData(
                        "Koalaoke",
                        SkillId.Fireball,
                        "Micro Tát Bát Phương",
                        "Dùng Micro tát kẻ địch ở mọi phương hướng xung quanh (360°), gây sát thương và đánh bật quân địch.",
                        KoalaokeVisualFactory.GetSkillIcon(0),
                        75f, 15f, 2.4f, 3.6f,
                        new Color(1f, 0.42f, 0.78f, 1f)),
                    CreateRuntimeSkillData(
                        "Koalaoke",
                        SkillId.IceDash,
                        "Khúc Ca Vang Vọng",
                        "Dùng micro hát vang vọng tạo các cơn sóng âm thanh tấn công kẻ địch ở nhiều phương hướng xung quanh.",
                        KoalaokeVisualFactory.GetSkillIcon(1),
                        136f, 22f, 3.8f, 4.9f,
                        new Color(0.30f, 0.92f, 1.00f, 1f)),
                    CreateRuntimeSkillData(
                        "Koalaoke",
                        SkillId.SwordSpin,
                        "Tốc Biến Du Kích",
                        "Phát hiện toàn bộ kẻ địch trong bán kính khổng lồ rồi liên tục tốc biến (teleport) tới từng tọa độ có kẻ địch để vung Micro đánh hạ chúng.",
                        KoalaokeVisualFactory.GetSkillIcon(2),
                        155f, 26f, 6.8f, 22.0f,
                        new Color(1f, 0.85f, 0.28f, 1f)),
                    CreateRuntimeSkillData(
                        "Koalaoke",
                        SkillId.LightningStrike,
                        "Bầy Koala Hộ Vệ",
                        "Gọi bầy đàn gấu Koala con giống Koalaoke để bảo vệ nhân vật chính rồi đẩy ra xa kẻ địch với sát thương nhân đôi (x2).",
                        KoalaokeVisualFactory.GetSkillIcon(3),
                        180f, 32f, 7.5f, 4.8f,
                        new Color(1f, 0.55f, 0.88f, 1f))
                };
            }
        }

        private static SkillData CreateRuntimeSkillData(string heroPrefix, SkillId id, string displayName, string description,
            Sprite icon, float damage, float manaCost, float cooldown, float range, Color color)
        {
            SkillData data = ScriptableObject.CreateInstance<SkillData>();
            data.hideFlags = HideFlags.DontSave;
            data.name = heroPrefix + "_" + id;
            const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(SkillData).GetField("skillId", Flags)?.SetValue(data, id);
            typeof(SkillData).GetField("displayName", Flags)?.SetValue(data, displayName);
            typeof(SkillData).GetField("description", Flags)?.SetValue(data, description);
            typeof(SkillData).GetField("icon", Flags)?.SetValue(data, icon);
            typeof(SkillData).GetField("damage", Flags)?.SetValue(data, damage);
            typeof(SkillData).GetField("manaCost", Flags)?.SetValue(data, manaCost);
            typeof(SkillData).GetField("cooldown", Flags)?.SetValue(data, cooldown);
            typeof(SkillData).GetField("range", Flags)?.SetValue(data, range);
            typeof(SkillData).GetField("maxLevel", Flags)?.SetValue(data, 5);
            typeof(SkillData).GetField("effectColor", Flags)?.SetValue(data, color);
            return data;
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
