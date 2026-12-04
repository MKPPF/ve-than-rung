using System.Collections;
using System.Collections.Generic;
using TopDownGame.Combat;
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
        private float nextAutoTargetScanTime;
        private float lastMovementTime;
        private float previousObservedHealth = -1f;
        private bool hasDetectedEnemyOnce;
        private EnemyHealth currentAutoTarget;
        private Vector2 lastKnownTargetPosition;
        private float targetCommitUntil;
        private PlayerDodge dodge;
        private ThanhGiongHeroController thanhGiongHero;

        public Vector2 AimDirection { get; private set; } = Vector2.right;
        public bool AutoAttackEnabled => autoAttackEnabled;
        public bool HasDetectedEnemyOnce => hasDetectedEnemyOnce;
        public EnemyHealth CurrentAutoTarget => currentAutoTarget;
        public bool IsAttacking => coolingDown;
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

                    if (hasLineOfSight && !TopDownGame.Core.GestureInputState.IsActive &&
                        skillManager != null && skillManager.TryAutoCast(
                        target.transform.position, targetDistance))
                    {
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
                    if (canAutoMoveNow && (!hasLineOfSight ||
                        (!TopDownGame.Core.GestureInputState.IsActive &&
                         skillManager != null &&
                         skillManager.HasReadyOffensiveSkillOutOfRange(targetDistance, out _))))
                    {
                        SteerAutoCombatTowards(target.transform.position, targetDirection);
                        return;
                    }

                    if (hasLineOfSight && targetDistance <= effectiveAutoRange)
                    {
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
            if (TopDownGame.Core.GestureInputState.IsActive)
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
            out float targetDistance)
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
                float adjustedCooldown = attackCooldown / Mathf.Max(0.1f, stats.CooldownRate);
                float impactDelay = Mathf.Min(0.11f, adjustedCooldown * 0.3f);
                float animationTime = Mathf.Min(0.34f, adjustedCooldown);
                // Manual attacks deliberately commit the player to their windup.
                // Auto combat must stay interruptible: locking PlayerMovement here
                // clears its click destination before WantsToMove can cancel the
                // automatic attack, which makes a nearby enemy feel like a wall.
                if (!automatic)
                {
                    movement?.LockMovement(animationTime);
                }
                if (thanhGiongHero == null)
                {
                    thanhGiongHero = GetComponent<ThanhGiongHeroController>();
                }
                bool useCustomHeroAttack = thanhGiongHero != null && thanhGiongHero.IsCustomHeroActive;
                float effectiveRange = useCustomHeroAttack
                    ? Mathf.Max(attackRange, thanhGiongHero.CustomNormalAttackRange)
                    : attackRange;
                float effectiveArc = useCustomHeroAttack
                    ? Mathf.Max(attackArc, thanhGiongHero.CustomNormalAttackArc)
                    : attackArc;

                if (useCustomHeroAttack)
                {
                    thanhGiongHero.NotifyCustomNormalAttack(lockedAttackDirection, animationTime);
                }
                else
                {
                    characterAnimator?.PlayAttack(lockedAttackDirection, animationTime);
                }

                float impactTime = Time.time + impactDelay;
                while (Time.time < impactTime)
                {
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

                damagedTargets.Clear();
                float damageMultiplier = useCustomHeroAttack
                    ? thanhGiongHero.CustomNormalAttackDamageMultiplier
                    : 1f;
                float effectiveKnockback = useCustomHeroAttack
                    ? Mathf.Max(knockback, thanhGiongHero.CustomNormalAttackKnockback)
                    : knockback;

                Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, effectiveRange, enemyLayers);
                float damage = stats.RollDamage(damageMultiplier, out bool critical);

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
                    int id = hit.transform.root.gameObject.GetHashCode();
                    if (hit.CompareTag("Player") || damageable == null ||
                        !damageable.IsAlive || !damagedTargets.Add(id))
                    {
                        continue;
                    }

                    hasDetectedEnemyOnce = true;
                    damageable.TakeDamage(new DamageInfo(damage, gameObject,
                        hit.ClosestPoint(transform.position), direction, effectiveKnockback, critical));
                }

                inPostAttackRecovery = true;
                bool whiffedDueToDodge = automatic && damagedTargets.Count == 0;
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
