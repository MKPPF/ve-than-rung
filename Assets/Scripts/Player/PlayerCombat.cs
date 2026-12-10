using System.Collections;
using System.Collections.Generic;
using TopDownGame.Audio;
using TopDownGame.Combat;
using TopDownGame.Core;
using TopDownGame.Enemies;
using TopDownGame.Skills;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TopDownGame.Player
{
    [RequireComponent(typeof(PlayerStats))]
    public sealed class PlayerCombat : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float attackRange = 1.35f;
        [SerializeField, Range(10f, 180f)] private float attackArc = 95f;
        [SerializeField, Min(0.05f)] private float attackCooldown = 0.4f;
        [SerializeField, Min(0f)] private float knockback = 3f;
        [SerializeField] private LayerMask enemyLayers = ~0;
        [Header("Click Shooting")]
        [SerializeField] private bool clickToShoot;
        [SerializeField, Min(1f)] private float shotSpeed = 16f;
        [SerializeField, Min(1f)] private float shotRange = 12f;
        private float nextShotTime;
        public bool ClickToShoot => clickToShoot;
        [Header("Auto Attack")]
        [SerializeField] private bool autoAttackEnabled = true;
        [SerializeField] private bool autoMoveToTarget = true;
        [SerializeField, Min(0.03f)] private float autoTargetScanInterval = 0.08f;
        [SerializeField, Min(1f)] private float autoSkillSearchRange = 8.5f;
        [SerializeField, Min(1f)] private float autoMoveSearchRange = 40f;
        [SerializeField, Min(0f)] private float autoCombatResumeDelay = 0.12f;
        [SerializeField, Min(0f)] private float stationarySpeedThreshold = 0.08f;
        [SerializeField, Min(0f)] private float nearbyRandomTargetMargin = 3.25f;
        [SerializeField, Min(0.1f)] private float targetCommitDuration = 1.4f;
        [SerializeField, Min(0.5f)] private float targetSwitchDistanceAdvantage = 3.5f;

        private readonly struct AutoTargetCandidate
        {
            public AutoTargetCandidate(EnemyHealth health, Vector2 direction, float distance, float score)
            {
                Health = health;
                Direction = direction;
                Distance = distance;
                Score = score;
            }

            public EnemyHealth Health { get; }
            public Vector2 Direction { get; }
            public float Distance { get; }
            public float Score { get; }
        }

        private readonly HashSet<int> damagedTargets = new HashSet<int>();
        private readonly HashSet<IDamageable> damagedHeroAttackTargets = new HashSet<IDamageable>();
        private readonly HashSet<EnemyHealth> scannedTargets = new HashSet<EnemyHealth>();
        private readonly List<AutoTargetCandidate> targetCandidates = new List<AutoTargetCandidate>(16);
        private readonly List<AutoTargetCandidate> nearbyTargetPool = new List<AutoTargetCandidate>(16);
        private PlayerStats stats;
        private PlayerMovement movement;
        private PlayerHealth health;
        private PlayerCharacterAnimator characterAnimator;
        private SkillManager skillManager;
        private Camera mainCamera;
        private bool coolingDown;
        private bool inPostAttackRecovery;
        private bool lastAutoActionWasSkill;
        private float nextAutoTargetScanTime;
        private float lastMovementTime;
        private float previousObservedHealth = -1f;
        private bool hasDetectedEnemyOnce;
        private EnemyHealth currentAutoTarget;
        private Vector2 lastKnownTargetPosition;
        private float targetCommitUntil;
        private PlayerDodge dodge;
        private ThanhGiongHeroController thanhGiongHero;
        private HeroCharacterId previousBasicHero;
        private float nextComboDeadline;
        private int comboStep;

        public Vector2 AimDirection { get; private set; } = Vector2.right;
        public bool AutoAttackEnabled => autoAttackEnabled;
        public bool HasDetectedEnemyOnce => hasDetectedEnemyOnce;
        public EnemyHealth CurrentAutoTarget => currentAutoTarget;
        public bool IsAttacking => coolingDown;
        internal bool IsWindingUpAttack => coolingDown && !inPostAttackRecovery;
        public bool CanRunAutoCombat => autoAttackEnabled && !coolingDown && !(dodge != null && dodge.IsDodging) &&
            IsStationaryForAutoCombat() &&
            Time.time >= lastMovementTime + autoCombatResumeDelay;

        private void Awake()
        {
            if (PlayerAutomationState.AutoAttackOverride.HasValue)
                autoAttackEnabled = PlayerAutomationState.AutoAttackOverride.Value;
            stats = GetComponent<PlayerStats>();
            movement = GetComponent<PlayerMovement>();
            health = GetComponent<PlayerHealth>();
            characterAnimator = GetComponent<PlayerCharacterAnimator>();
            skillManager = GetComponent<SkillManager>();
            dodge = GetComponent<PlayerDodge>();
            thanhGiongHero = GetComponent<ThanhGiongHeroController>();
            mainCamera = Camera.main;
        }

        private void OnEnable()
        {
            if (health == null)
            {
                health = GetComponent<PlayerHealth>();
            }
            if (health != null)
            {
                previousObservedHealth = health.CurrentHealth;
                health.HealthChanged += OnPlayerHealthChanged;
            }
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.HealthChanged -= OnPlayerHealthChanged;
            }
        }

        private void OnPlayerHealthChanged(float current, float max)
        {
            if (previousObservedHealth >= 0f && current < previousObservedHealth - 0.01f)
            {
                // Taking damage from any enemy immediately unlocks combat pursuit
                hasDetectedEnemyOnce = true;
                nextAutoTargetScanTime = 0f;
            }
            previousObservedHealth = current;
        }

        /// <summary>
        /// Forces immediate target re-acquisition and path recalculation when an enemy dodges or a skill finishes.
        /// </summary>
        public void NotifySkillFinishedForAutoCombat()
        {
            nextAutoTargetScanTime = 0f;
            movement?.ForceAutoCombatRepath();
        }

        private void NotifyTargetDodged(bool allowImmediateRetarget = false)
        {
            if (allowImmediateRetarget)
            {
                targetCommitUntil = 0f;
            }
            nextAutoTargetScanTime = 0f;
            movement?.ForceAutoCombatRepath();
        }

        private void Update()
        {
            if (dodge != null && dodge.IsDodging) return;
            if (skillManager != null && skillManager.IsCasting) return;
            if (TopDownGame.Core.GameplayState.IsInputBlocked || Time.timeScale <= 0f) return;
            UpdateAimDirection();
            if (MobileInputState.Enabled)
            {
                if (MobileInputState.AttackHeld) TryAttackFromTouch();
                return;
            }

            if (clickToShoot && Mouse.current != null &&
                Mouse.current.leftButton.wasPressedThisFrame && !IsPointerOverUI())
            {
                TryShoot(AimDirection);
                return;
            }

            bool mouseAttack = Mouse.current != null &&
                Mouse.current.rightButton.wasPressedThisFrame &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
            bool keyboardAttack = Keyboard.current != null &&
                Keyboard.current.jKey.wasPressedThisFrame;
            bool toggleAutoAttack = Keyboard.current != null &&
                Keyboard.current.tKey.wasPressedThisFrame;
            if (toggleAutoAttack)
            {
                SetAutoAttackEnabled(!autoAttackEnabled, true);
            }

            if (coolingDown || Time.time < nextShotTime)
            {
                return;
            }

            if (mouseAttack || keyboardAttack)
            {
                StartCoroutine(AttackRoutine(AimDirection, false));
                return;
            }
        }

        private void LateUpdate()
        {
            if (dodge != null && dodge.IsDodging)
            {
                movement?.ClearAutoCombatMoveDirection();
                return;
            }
            if (skillManager != null && skillManager.BlocksAutoCombatMovement)
            {
                movement?.ClearAutoCombatMoveDirection();
                return;
            }
            if (TopDownGame.Core.GameplayState.IsInputBlocked || Time.timeScale <= 0f)
            {
                movement?.ClearAutoCombatMoveDirection();
                return;
            }
            if (!autoAttackEnabled || Time.time < nextShotTime)
            {
                if (!autoAttackEnabled)
                {
                    movement?.ClearAutoCombatMoveDirection();
                }
                return;
            }

            // While mid-windup (before hit lands), wait; once impact lands (inPostAttackRecovery),
            // allow intelligent re-scanning & route chasing if the target dodged or died!
            if (coolingDown && !inPostAttackRecovery)
            {
                return;
            }

            if (!IsStationaryForAutoCombat())
            {
                movement?.ClearAutoCombatMoveDirection();
                lastMovementTime = Time.time;
                // Track first-time enemy detection even while the player is manually walking into combat
                if (!hasDetectedEnemyOnce && Time.time >= nextAutoTargetScanTime)
                {
                    nextAutoTargetScanTime = Time.time + autoTargetScanInterval;
                    if (TryFindNearestAutoTarget(autoSkillSearchRange, out EnemyHealth spotted, out _, out _))
                    {
                        hasDetectedEnemyOnce = true;
                        currentAutoTarget = spotted;
                        lastKnownTargetPosition = spotted.transform.position;
                    }
                }
                return;
            }

            if (Time.time < lastMovementTime + autoCombatResumeDelay)
            {
                return;
            }

            // Detect real-time dodge/evasion of the active target without spamming repath on tiny steps
            bool trackedTargetDodgedOrLost = false;
            bool largeDodgeJump = false;
            if (currentAutoTarget != null)
            {
                if (!currentAutoTarget.IsAlive || !currentAutoTarget.gameObject.activeInHierarchy)
                {
                    currentAutoTarget = null;
                    targetCommitUntil = 0f;
                    trackedTargetDodgedOrLost = true;
                }
                else
                {
                    Vector2 livePos = currentAutoTarget.transform.position;
                    float movedSq = (livePos - lastKnownTargetPosition).sqrMagnitude;
                    if (movedSq > 4.0f)
                    {
                        lastKnownTargetPosition = livePos;
                        trackedTargetDodgedOrLost = true;
                        largeDodgeJump = true;
                    }
                }
            }

            if (trackedTargetDodgedOrLost)
            {
                NotifyTargetDodged(largeDodgeJump);
            }

            if (Time.time >= nextAutoTargetScanTime)
            {
                nextAutoTargetScanTime = Time.time + autoTargetScanInterval;
                bool canAutoMoveNow = autoMoveToTarget && hasDetectedEnemyOnce;
                float scanRange = canAutoMoveNow
                    ? Mathf.Max(autoSkillSearchRange, autoMoveSearchRange)
                    : autoSkillSearchRange;
                if (TryFindNearestAutoTarget(scanRange,
                    out EnemyHealth target, out Vector2 targetDirection,
                    out float targetDistance))
                {
                    // Unlock auto-movement the instant any character encounters their first enemy
                    hasDetectedEnemyOnce = true;
                    canAutoMoveNow = autoMoveToTarget && hasDetectedEnemyOnce;

                    if (currentAutoTarget != target)
                    {
                        currentAutoTarget = target;
                        targetCommitUntil = Time.time + targetCommitDuration;
                        movement?.ForceAutoCombatRepath();
                    }
                    lastKnownTargetPosition = target.transform.position;

                    AimDirection = targetDirection;
                    bool hasLineOfSight = movement == null ||
                        movement.HasClearLineOfSightTo(target.transform.position);

                    if (thanhGiongHero == null)
                    {
                        thanhGiongHero = GetComponent<ThanhGiongHeroController>();
                    }

                    float effectiveAutoRange = ResolveEffectiveAutoAttackRange();
                    float optimalEngageRange = Mathf.Max(0.85f, effectiveAutoRange * 0.78f);

                    bool skillCastBusy = skillManager != null && skillManager.IsCasting;

                    // During post-attack recovery or mobile AoE skill casts, keep chasing if enemy dodged out of optimal range
                    if (coolingDown || skillCastBusy)
                    {
                        if (canAutoMoveNow && (!hasLineOfSight || targetDistance > optimalEngageRange))
                        {
                            SteerAutoCombatTowards(target.transform.position, targetDirection);
                        }
                        else
                        {
                            movement?.ClearAutoCombatMoveDirection();
                        }
                        return;
                    }

                    bool shouldWeaveNormalAttack = lastAutoActionWasSkill &&
                        hasLineOfSight &&
                        targetDistance <= effectiveAutoRange;

                    if (!shouldWeaveNormalAttack &&
                        hasLineOfSight && !GestureInputState.IsActive &&
                        skillManager != null && skillManager.TryAutoCast(
                        target.transform.position, targetDistance))
                    {
                        lastAutoActionWasSkill = true;
                        if (skillManager.BlocksAutoCombatMovement)
                        {
                            movement?.ClearAutoCombatMoveDirection();
                        }
                        else if (canAutoMoveNow && targetDistance > optimalEngageRange)
                        {
                            SteerAutoCombatTowards(target.transform.position, targetDirection);
                        }
                        return;
                    }

                    // If an obstacle blocks line-of-sight or a ready offensive skill (Q/E/R/F) needs closer range,
                    // establish an obstacle-avoiding route toward the target enemy and rush in.
                    if (!shouldWeaveNormalAttack && canAutoMoveNow && (!hasLineOfSight ||
                        (!GestureInputState.IsActive &&
                         skillManager != null &&
                         skillManager.HasReadyOffensiveSkillOutOfRange(targetDistance, out _))))
                    {
                        SteerAutoCombatTowards(target.transform.position, targetDirection);
                        return;
                    }

                    if (hasLineOfSight && targetDistance <= effectiveAutoRange)
                    {
                        lastAutoActionWasSkill = false;
                        // Keep closing smoothly to optimal strike depth if the enemy is near the outer edge or moving away
                        if (canAutoMoveNow && targetDistance > optimalEngageRange)
                        {
                            SteerAutoCombatTowards(target.transform.position, targetDirection);
                        }
                        else
                        {
                            movement?.ClearAutoCombatMoveDirection();
                        }
                        StartCoroutine(AttackRoutine(targetDirection, true));
                    }
                    else if (canAutoMoveNow)
                    {
                        SteerAutoCombatTowards(target.transform.position, targetDirection);
                    }
                }
                else
                {
                    currentAutoTarget = null;
                    movement?.ClearAutoCombatMoveDirection();
                }
            }
        }

        public float ResolveEffectiveAutoAttackRange()
        {
            if (thanhGiongHero == null)
            {
                thanhGiongHero = GetComponent<ThanhGiongHeroController>();
            }

            return thanhGiongHero != null && thanhGiongHero.IsCustomHeroActive
                ? Mathf.Max(attackRange, thanhGiongHero.CustomNormalAttackRange)
                : attackRange;
        }

        private void SteerAutoCombatTowards(Vector2 targetPosition, Vector2 directDirection)
        {
            if (movement == null || movement.WantsToMove)
            {
                return;
            }

            if (movement.TryFindAutoCombatSteerDirection(targetPosition, out Vector2 steerDirection))
            {
                movement.SetAutoCombatMoveDirection(steerDirection);
            }
            else
            {
                movement.ClearAutoCombatMoveDirection();
            }
        }

        private bool IsStationaryForAutoCombat()
        {
            if (movement == null) return true;
            if (movement.WantsToMove) return false;
            return true;
        }

        public void SetAutoAttackEnabled(bool enabled, bool rememberForSession = false)
        {
            autoAttackEnabled = enabled;
            if (!enabled)
            {
                currentAutoTarget = null;
                targetCommitUntil = 0f;
                lastAutoActionWasSkill = false;
                movement?.ClearAutoCombatMoveDirection();
            }
            if (rememberForSession) PlayerAutomationState.SetAutoAttackEnabled(enabled);
            nextAutoTargetScanTime = 0f;
        }

        public void SetAimDirection(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.001f)
            {
                AimDirection = direction.normalized;
            }
        }

        public bool TryAttackFromTouch()
        {
            if (!isActiveAndEnabled || coolingDown || Time.time < nextShotTime || Time.timeScale <= 0f ||
                GameplayState.IsInputBlocked || GameplayState.ModalClosedThisFrame ||
                (health != null && !health.IsAlive) || (dodge != null && dodge.IsDodging) ||
                (skillManager != null && skillManager.IsCasting)) return false;

            if (clickToShoot)
            {
                GetTouchTarget(shotRange);
                return TryShoot(AimDirection);
            }
            GetTouchTarget(ResolveEffectiveAutoAttackRange());
            StartCoroutine(AttackRoutine(AimDirection, false));
            return true;
        }

        /// <summary>Uses a visible target within range or the last direction of the touch joystick.</summary>
        public Vector2 GetTouchTarget(float range)
        {
            if (TryFindNearestAutoTarget(range, out EnemyHealth target, out Vector2 direction, out _,
                requireClearShot: true))
            {
                SetAimDirection(direction);
                return target.transform.position;
            }
            if (movement != null) SetAimDirection(movement.ReadInputDirection());
            return (Vector2)transform.position + AimDirection * range;
        }

        /// <summary>Locks each shot to its click direction, without stopping WASD movement.</summary>
        public bool TryShoot(Vector2 direction)
        {
            PlayerHealth health = GetComponent<PlayerHealth>();
            if (!isActiveAndEnabled || !clickToShoot || coolingDown || (dodge != null && dodge.IsDodging) ||
                Time.time < nextShotTime || Time.timeScale <= 0f ||
                TopDownGame.Core.GameplayState.ModalClosedThisFrame ||
                TopDownGame.Core.GameplayState.IsInputBlocked ||
                (health != null && !health.IsAlive) || direction.sqrMagnitude < 0.001f)
                return false;

            SetAimDirection(direction);
            nextShotTime = Time.time + attackCooldown / Mathf.Max(0.1f, stats.CooldownRate);
            lastMovementTime = nextShotTime;
            float damage = stats.RollDamage(1f, out bool critical);
            PlayerShot.Spawn(gameObject, AimDirection, shotSpeed, shotRange,
                damage, knockback, critical, enemyLayers);
            GameAudioManager.PlayCue("Player_ShotRelease", transform.position);
            characterAnimator?.PlayShot(AimDirection);
            return true;
        }

        private static bool IsPointerOverUI()
        {
            if (EventSystem.current == null || Mouse.current == null) return false;
            var pointer = new PointerEventData(EventSystem.current)
                { position = Mouse.current.position.ReadValue() };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            return hits.Exists(hit => hit.module is UnityEngine.UI.GraphicRaycaster);
        }

        private void UpdateAimDirection()
        {
            if (MobileInputState.Enabled)
            {
                if (movement != null) SetAimDirection(movement.ReadInputDirection());
                return;
            }
            if (GestureInputState.IsActive)
            {
                SetAimDirection(TopDownGame.Core.GestureInputState.Aim);
                return;
            }
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            if (mainCamera == null || Mouse.current == null)
            {
                return;
            }

            Vector2 mouseWorld = mainCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            Vector2 direction = mouseWorld - (Vector2)transform.position;
            if (direction.sqrMagnitude > 0.001f)
            {
                AimDirection = direction.normalized;
            }
        }

        private bool TryFindNearestAutoTarget(float searchRange,
            out EnemyHealth target, out Vector2 targetDirection,
            out float targetDistance, bool requireClearShot = false)
        {
            target = null;
            targetDirection = Vector2.zero;
            targetDistance = float.PositiveInfinity;
            Vector2 origin = transform.position;
            Collider2D[] hits = Physics2D.OverlapCircleAll(origin,
                Mathf.Max(attackRange, searchRange), enemyLayers);

            scannedTargets.Clear();
            targetCandidates.Clear();
            float bestScore = float.PositiveInfinity;
            AutoTargetCandidate committedCandidate = default;
            bool hasCommittedCandidate = false;

            foreach (Collider2D hit in hits)
            {
                if (hit == null || hit.CompareTag("Player"))
                {
                    continue;
                }

                EnemyHealth targetHealth = hit.GetComponentInParent<EnemyHealth>();
                if (targetHealth == null || !targetHealth.IsAlive ||
                    !targetHealth.gameObject.activeInHierarchy ||
                    !scannedTargets.Add(targetHealth))
                {
                    continue;
                }

                Vector2 enemyPos = targetHealth.transform.position;
                Vector2 direction = enemyPos - origin;
                float distance = direction.magnitude;
                if (distance <= 0.001f)
                {
                    direction = Vector2.right;
                    distance = 0.001f;
                }

                bool clearSight = movement == null || movement.HasClearLineOfSightTo(enemyPos);
                if (requireClearShot && (!clearSight || distance > searchRange)) continue;
                // Prioritize reachable enemies in clear sight when another target dodges behind walls,
                // while still picking walled enemies and routing around obstacles when needed.
                float score = distance + (clearSight ? 0f : 2.25f);
                var candidate = new AutoTargetCandidate(targetHealth, direction / distance, distance, score);
                targetCandidates.Add(candidate);

                if (score < bestScore)
                {
                    bestScore = score;
                }

                if (currentAutoTarget != null && targetHealth == currentAutoTarget)
                {
                    committedCandidate = candidate;
                    hasCommittedCandidate = true;
                }
            }

            if (targetCandidates.Count == 0)
            {
                return false;
            }

            // Keep the committed target to prevent up/down oscillation and redundant pathfinding
            // unless it died, left range, or dodged so far away that another enemy is clearly closer.
            if (hasCommittedCandidate)
            {
                bool withinCommitWindow = Time.time < targetCommitUntil;
                bool stillCompetitive = committedCandidate.Score <= bestScore + targetSwitchDistanceAdvantage;
                if (withinCommitWindow || stillCompetitive)
                {
                    target = committedCandidate.Health;
                    targetDistance = committedCandidate.Distance;
                    targetDirection = committedCandidate.Direction;
                    return true;
                }
            }

            // Randomly choose 1 enemy from nearby candidates so the character decisively charges
            // a single enemy when surrounded by multiple nearby foes instead of oscillating.
            nearbyTargetPool.Clear();
            float poolScoreThreshold = bestScore + nearbyRandomTargetMargin;
            for (int i = 0; i < targetCandidates.Count; i++)
            {
                AutoTargetCandidate candidate = targetCandidates[i];
                if (candidate.Score <= poolScoreThreshold)
                {
                    nearbyTargetPool.Add(candidate);
                }
            }

            AutoTargetCandidate chosen = nearbyTargetPool.Count > 1
                ? nearbyTargetPool[UnityEngine.Random.Range(0, nearbyTargetPool.Count)]
                : (nearbyTargetPool.Count == 1 ? nearbyTargetPool[0] : targetCandidates[0]);

            target = chosen.Health;
            targetDistance = chosen.Distance;
            targetDirection = chosen.Direction;
            return true;
        }

        private bool HasAnyLivingEnemyInStrikeZone(Vector2 origin, Vector2 aimDir, float range, float arcDegrees)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, range, enemyLayers);
            float halfArc = arcDegrees * 0.5f;
            foreach (Collider2D hit in hits)
            {
                if (hit == null || hit.CompareTag("Player"))
                {
                    continue;
                }

                IDamageable damageable = hit.GetComponentInParent<IDamageable>();
                if (damageable == null || !damageable.IsAlive)
                {
                    continue;
                }

                Vector2 delta = (Vector2)hit.transform.position - origin;
                if (delta.sqrMagnitude <= 0.001f || Vector2.Angle(aimDir, delta) <= halfArc)
                {
                    return true;
                }
            }

            return false;
        }

        private IEnumerator AttackRoutine(Vector2 attackDirection, bool automatic)
        {
            coolingDown = true;
            inPostAttackRecovery = false;
            try
            {
                Vector2 lockedAttackDirection = attackDirection.sqrMagnitude > 0.001f
                    ? attackDirection.normalized
                    : AimDirection;
                if (thanhGiongHero == null)
                    thanhGiongHero = GetComponent<ThanhGiongHeroController>();

                HeroCharacterId attackHero = thanhGiongHero != null ? thanhGiongHero.CurrentHero : HeroCharacterId.ForestWarrior;
                bool useCustomHeroAttack = thanhGiongHero != null && thanhGiongHero.IsCustomHeroActive;
                if (useCustomHeroAttack && (thanhGiongHero.IsExecutingSkill ||
                    dodge != null && dodge.IsDodging))
                    yield break;
                if (previousBasicHero != attackHero || Time.time > nextComboDeadline)
                    comboStep = 0;
                previousBasicHero = attackHero;
                float adjustedCooldown = attackCooldown / Mathf.Max(0.1f, stats.CooldownRate);
                (float windup, float cycle, float windupFraction) = attackHero switch
                {
                    HeroCharacterId.AnDuongVuong => (0.14f, 0.34f, 0.41f),
                    HeroCharacterId.SonTinh => (0.20f, 0.43f, 0.48f),
                    HeroCharacterId.ThanhGiong => comboStep == 1 ? (0.15f, 0.38f, 0.38f) : (0.11f, 0.32f, 0.32f),
                    _ => (0.11f, 0.34f, 0.30f)
                };
                float impactDelay = Mathf.Min(windup, adjustedCooldown * windupFraction);
                float animationTime = Mathf.Min(cycle, adjustedCooldown);
                // Manual attacks deliberately commit the player to their windup.
                // Auto combat must stay interruptible: locking PlayerMovement here
                // clears its click destination before WantsToMove can cancel the
                // automatic attack, which makes a nearby enemy feel like a wall.
                if (!automatic)
                {
                    movement?.LockMovement(useCustomHeroAttack ? impactDelay : animationTime);
                }
                bool crossbow = attackHero == HeroCharacterId.AnDuongVuong;
                PlayerHealth health = GetComponent<PlayerHealth>();
                float effectiveRange = useCustomHeroAttack
                    ? Mathf.Max(attackRange, thanhGiongHero.CustomNormalAttackRange)
                    : attackRange;
                float effectiveArc = crossbow ? thanhGiongHero.CustomNormalAttackArc : useCustomHeroAttack
                    ? Mathf.Max(attackArc, thanhGiongHero.CustomNormalAttackArc) : attackArc;

                if (thanhGiongHero?.HasHumanAnimator == true)
                    characterAnimator?.PlayHeroAction(lockedAttackDirection, animationTime, impactDelay);
                else if (useCustomHeroAttack)
                    thanhGiongHero.NotifyCustomNormalAttack(lockedAttackDirection, animationTime);
                else
                    characterAnimator?.PlayAttack(lockedAttackDirection, animationTime);

                float impactTime = Time.time + impactDelay;
                while (Time.time < impactTime)
                {
                    if (health != null && !health.IsAlive || thanhGiongHero != null && thanhGiongHero.CurrentHero != attackHero)
                        yield break;
                    if (automatic && (!autoAttackEnabled || (movement != null && movement.WantsToMove)))
                    {
                        lastMovementTime = Time.time;
                        yield break;
                    }

                    // Live aim tracking & dodge detection during auto-attack windup
                    if (automatic && currentAutoTarget != null && currentAutoTarget.IsAlive)
                    {
                        Vector2 origin = transform.position;
                        Vector2 targetPos = currentAutoTarget.transform.position;
                        Rigidbody2D targetBody = currentAutoTarget.GetComponent<Rigidbody2D>();
                        float minLeadSpeedSq = Mathf.Max(0.01f, stationarySpeedThreshold * stationarySpeedThreshold);
                        if (targetBody != null && targetBody.linearVelocity.sqrMagnitude > minLeadSpeedSq)
                        {
                            targetPos += targetBody.linearVelocity * Mathf.Max(0f, impactTime - Time.time) * 0.5f;
                        }

                        Vector2 liveDelta = targetPos - origin;
                        if (liveDelta.sqrMagnitude > 0.001f)
                        {
                            lockedAttackDirection = liveDelta.normalized;
                            AimDirection = lockedAttackDirection;
                            characterAnimator?.AimHeroAction(lockedAttackDirection);
                        }

                        float rawDist = Vector2.Distance(origin, currentAutoTarget.transform.position);
                        bool sightLost = movement != null && !movement.HasClearLineOfSightTo(currentAutoTarget.transform.position);
                        if ((rawDist > effectiveRange * 1.12f || sightLost) &&
                            !HasAnyLivingEnemyInStrikeZone(origin, lockedAttackDirection, effectiveRange, effectiveArc))
                        {
                            // Target dodged out of reach mid-swing: cancel whiff and immediately re-route to nearest enemy
                            NotifyTargetDodged(true);
                            yield break;
                        }
                    }

                    yield return null;
                }

                if (health != null && !health.IsAlive || thanhGiongHero != null && thanhGiongHero.CurrentHero != attackHero)
                    yield break;

                float recoveryTime = Mathf.Max(0.08f, animationTime - impactDelay);
                characterAnimator?.ImpactHeroAction(lockedAttackDirection, recoveryTime);
                if (!crossbow)
                {
                    string releaseCue = attackHero == HeroCharacterId.SonTinh
                        ? "Player_StoneStrike" : "Player_SwordSwing";
                    GameAudioManager.PlayCue(releaseCue, transform.position);
                }
                damagedTargets.Clear();
                damagedHeroAttackTargets.Clear();
                float damageMultiplier = useCustomHeroAttack
                    ? thanhGiongHero.CustomNormalAttackDamageMultiplier
                    : 1f;
                bool giongReturnSweep = attackHero == HeroCharacterId.ThanhGiong && comboStep == 1;
                if (giongReturnSweep)
                {
                    effectiveArc = Mathf.Min(170f, effectiveArc + 30f);
                    damageMultiplier *= 1.22f;
                }
                float effectiveKnockback = useCustomHeroAttack
                    ? Mathf.Max(knockback, thanhGiongHero.CustomNormalAttackKnockback)
                    : knockback;

                float damage = stats.RollDamage(damageMultiplier, out bool critical);
                if (crossbow)
                {
                    PlayerShot.SpawnBronzeBolt(gameObject, lockedAttackDirection, 29f, effectiveRange, damage,
                        effectiveKnockback, critical, enemyLayers, HeroCombatCue.Bronze, thanhGiongHero.CrossbowVisualHeight);
                    Vector2 muzzle = thanhGiongHero.BoltMuzzle(lockedAttackDirection);
                    GameAudioManager.PlayCue("Player_Crossbow", muzzle);
                    HeroTechniqueVfx.Muzzle(gameObject, muzzle,
                        lockedAttackDirection, HeroEffectStyle.Bronze, 0.66f);
                }
                else if (thanhGiongHero != null &&
                    (attackHero == HeroCharacterId.ForestWarrior || thanhGiongHero.HasHumanAnimator))
                {
                    Vector2 origin = transform.position;
                    switch (attackHero)
                    {
                        case HeroCharacterId.SonTinh:
                            HeroTechniqueVfx.Ground(gameObject, origin + lockedAttackDirection * (effectiveRange * 0.63f),
                                lockedAttackDirection, effectiveRange * 0.48f, HeroEffectStyle.Earth, 0.30f);
                            break;
                        case HeroCharacterId.ThanhGiong:
                            HeroTechniqueVfx.Sweep(gameObject, origin + Vector2.up * 0.16f, lockedAttackDirection,
                                effectiveRange, effectiveArc, HeroEffectStyle.Bamboo, 0.20f, giongReturnSweep);
                            break;
                        default:
                            HeroCombatCue.Sweep(gameObject, origin, lockedAttackDirection, effectiveRange, effectiveArc,
                                HeroCombatCue.Forest, 0.16f);
                            break;
                    }
                }

                Collider2D[] hits = crossbow ? System.Array.Empty<Collider2D>() :
                    Physics2D.OverlapCircleAll(transform.position, effectiveRange, enemyLayers);
                bool playMeleeImpact = attackHero != HeroCharacterId.SonTinh;
                foreach (Collider2D hit in hits)
                {
                    Vector2 direction = (Vector2)hit.transform.position - (Vector2)transform.position;
                    if (direction.sqrMagnitude <= 0.001f ||
                        Vector2.Angle(lockedAttackDirection, direction) >
                        effectiveArc * 0.5f)
                    {
                        continue;
                    }

                    IDamageable damageable = hit.GetComponentInParent<IDamageable>();
                    if (hit.CompareTag("Player") || damageable == null || !damageable.IsAlive)
                        continue;
                    bool hitNewTarget = useCustomHeroAttack
                        ? (movement == null || movement.HasClearLineOfSightTo(hit.ClosestPoint(transform.position))) &&
                            damagedHeroAttackTargets.Add(damageable)
                        : damagedTargets.Add(hit.transform.root.gameObject.GetHashCode());
                    if (!hitNewTarget)
                    {
                        continue;
                    }

                    hasDetectedEnemyOnce = true;
                    Vector2 contact = hit.ClosestPoint(transform.position);
                    damageable.TakeDamage(new DamageInfo(damage, gameObject,
                        contact, direction, effectiveKnockback, critical));
                    if (playMeleeImpact)
                    {
                        GameAudioManager.PlayCue("Player_MeleeImpact", contact);
                        playMeleeImpact = false;
                    }
                    if (attackHero == HeroCharacterId.SonTinh)
                        hit.GetComponentInParent<EnemyMovement>()?.ApplySlow(0.72f, 0.7f);
                }

                inPostAttackRecovery = true;
                if (attackHero == HeroCharacterId.ThanhGiong)
                {
                    comboStep = damagedHeroAttackTargets.Count > 0 ? (comboStep + 1) % 2 : 0;
                    nextComboDeadline = Time.time + 1.05f;
                }
                bool whiffedDueToDodge = automatic && !crossbow &&
                    (useCustomHeroAttack ? damagedHeroAttackTargets.Count == 0 : damagedTargets.Count == 0);
                if (whiffedDueToDodge)
                {
                    NotifyTargetDodged(true);
                }

                float recoveryDuration = whiffedDueToDodge
                    ? Mathf.Min(0.06f, Mathf.Max(0f, adjustedCooldown - impactDelay))
                    : Mathf.Max(0f, adjustedCooldown - impactDelay);
                float cooldownEnd = Time.time + recoveryDuration;
                while (Time.time < cooldownEnd)
                {
                    if (automatic && (!autoAttackEnabled || (movement != null && movement.WantsToMove)))
                    {
                        lastMovementTime = Time.time;
                        yield break;
                    }
                    yield return null;
                }
            }
            finally
            {
                coolingDown = false;
                inPostAttackRecovery = false;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
