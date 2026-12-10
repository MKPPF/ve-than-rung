using System.Collections;
using TopDownGame.Combat;
using UnityEngine;

namespace TopDownGame.Enemies
{
    /// <summary>
    /// Elite melee hunter with a readable two-hit combo and a long telegraphed
    /// rift dash, giving the eclipse zone a distinct combat rhythm.
    /// </summary>
    public sealed class VoidReaverEnemy : EnemyBase
    {
        [SerializeField, Min(2)] private int riftDashEveryAttacks = 3;
        [SerializeField, Min(0.1f)] private float comboWindup = 0.22f;
        [SerializeField, Min(0.1f)] private float comboInterval = 0.16f;
        [SerializeField, Min(0.1f)] private float dashWindup = 0.65f;
        [SerializeField, Min(1f)] private float dashDistance = 4.8f;
        [SerializeField, Min(0f)] private float knockback = 3.8f;

        private bool attacking;
        private int attackCount;

        protected override void Tick(float targetDistance)
        {
            if (Data == null) return;
            if (HandleSignatureAbility(targetDistance, attacking)) return;
            if (targetDistance > DetectionRange)
            {
                PatrolOrReturn();
                return;
            }
            if (attacking)
            {
                Movement.Stop();
                return;
            }
            if (targetDistance > AttackRange)
            {
                Vector2 predictedTarget = Target.position;
                Rigidbody2D targetBody = Target.GetComponent<Rigidbody2D>();
                if (targetBody != null)
                {
                    predictedTarget += targetBody.linearVelocity * 0.22f;
                }
                Movement.Arrive(predictedTarget, MoveSpeed,
                    AttackRange * 0.88f, 1.9f);
                return;
            }

            Movement.Stop();
            if (CanAttack) StartCoroutine(AttackRoutine());
        }

        private IEnumerator AttackRoutine()
        {
            attacking = true;
            attackCount++;
            bool useDash = attackCount % Mathf.Max(2, riftDashEveryAttacks) == 0;
            BeginCooldown(useDash ? 1.25f : 0.9f);
            if (useDash)
            {
                yield return RiftDashRoutine();
            }
            else
            {
                yield return TwinSlashRoutine();
            }
            attacking = false;
        }

        private IEnumerator TwinSlashRoutine()
        {
            float radius = AttackRange + 0.28f;
            Movement.StopImmediately();
            for (int strike = 0; strike < 2; strike++)
            {
                if (!CanContinueAttack()) yield break;
                Vector2 origin = transform.position;
                Vector2 direction = DirectionToTarget();
                Color color = strike == 0
                    ? new Color(0.62f, 0.35f, 1f, 0.78f)
                    : new Color(0.25f, 0.82f, 1f, 0.78f);
                EnemyCombatVfx.TelegraphCircle(origin, radius, comboWindup, color, this);
                CharacterAnimator?.PlayAttackPhased(direction, comboWindup,
                    0.08f, comboInterval);
                yield return new WaitForSeconds(comboWindup);
                if (!CanContinueAttack()) yield break;
                if (Vector2.Distance(origin, transform.position) > 0.24f) yield break;
                PlayAttackCue();
                EnemyCombatVfx.Burst(origin, radius, color, 0.18f);
                TryDamagePlayer(origin, Damage * (strike == 0 ? 0.72f : 0.9f),
                    radius, knockback * 0.65f);
                yield return new WaitForSeconds(comboInterval);
            }
        }

        private IEnumerator RiftDashRoutine()
        {
            const float travelTime = 0.18f;
            const float recovery = 0.26f;
            const float radius = 1.45f;
            Movement.StopImmediately();
            Vector2 origin = Movement.Position;
            Vector2 direction = DirectionToTarget();
            float distance = Mathf.Min(dashDistance, Vector2.Distance(origin, Target.position) + 0.8f);
            Vector2 landing = Movement.PlanChargeDestination(
                direction * Mathf.Max(9f, distance * 2.2f), travelTime);
            float travelDistance = Vector2.Distance(origin, landing);
            if (travelDistance < 0.05f) yield break;

            Color warning = new Color(0.68f, 0.29f, 1f, 0.82f);
            EnemyCombatVfx.TelegraphLine(origin, direction, travelDistance,
                0.52f, dashWindup, warning, this);
            EnemyCombatVfx.TelegraphCircle(landing, radius, dashWindup + travelTime,
                warning, this, true);
            CharacterAnimator?.PlaySkillPhased(direction, dashWindup,
                travelTime, recovery, warning);
            yield return new WaitForSeconds(dashWindup);
            if (CanContinueAttack() && Vector2.Distance(origin, Movement.Position) < 0.24f)
            {
                Movement.BeginCharge(landing, travelTime);
                while (Movement.IsCharging && CanContinueAttack()) yield return null;
            }

            EnemyCombatVfx.CancelWarnings(this);
            if (!CanContinueAttack())
            {
                Movement.StopImmediately();
                yield break;
            }
            if (Movement.HasReachedChargeDestination)
            {
                PlayAttackCue(position: landing);
                EnemyCombatVfx.Burst(landing, radius, warning, 0.3f);
                TryDamagePlayer(landing, Damage * 1.65f, radius, knockback);
            }
            yield return new WaitForSeconds(recovery);
        }

        private Vector2 DirectionToTarget()
        {
            return Target != null
                ? ((Vector2)Target.position - (Vector2)transform.position).normalized
                : Vector2.right;
        }

        private bool CanContinueAttack() => Health.IsAlive && Target != null;

        private void TryDamagePlayer(Vector2 origin, float damage, float radius,
            float hitKnockback)
        {
            if (!CanContinueAttack() || Vector2.Distance(origin, Target.position) > radius ||
                !ForestCombatGeometry.HasClearPath(origin, Target.position)) return;
            IDamageable target = Target.GetComponentInParent<IDamageable>();
            if (target == null || !target.IsAlive) return;
            Vector2 direction = (Vector2)Target.position - origin;
            target.TakeDamage(new DamageInfo(damage, gameObject,
                Target.position, direction, hitKnockback));
            Profile?.ApplyLifeSteal(damage);
        }

        protected override void ResetCombatState()
        {
            EnemyCombatVfx.CancelWarnings(this);
            attacking = false;
            attackCount = 0;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            EnemyCombatVfx.CancelWarnings(this);
            attacking = false;
        }
    }
}
