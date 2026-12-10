using System;
using System.Collections;
using TopDownGame.Audio;
using TopDownGame.Combat;
using TopDownGame.Save;
using UnityEngine;

namespace TopDownGame.Player
{
    [RequireComponent(typeof(PlayerStats))]
    public sealed class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(0f)] private float invulnerabilityDuration = 0.35f;
        [SerializeField] private DamagePopup damagePopupPrefab;

        private PlayerStats stats;
        private Rigidbody2D body;
        private PlayerMovement movement;
        private float currentHealth;
        private bool invulnerable;
        private float shieldReduction;
        private float heroGuardReduction;
        private float heroGuardUntil;
        private float merchantWardUntil;
        private float dodgeInvulnerableUntil;

        public event Action<float, float> HealthChanged;
        public event Action Died;

        public bool IsAlive { get; private set; } = true;
        public float CurrentHealth => currentHealth;
        public float MerchantWardRemaining => IsAlive
            ? Mathf.Clamp(merchantWardUntil - Time.time, 0f, LobbyGoods.WardSeconds)
            : 0f;
        public bool IsDodgeInvulnerable => IsAlive && Time.time < dodgeInvulnerableUntil;

        /// <summary>A separate scaled-time window cannot erase post-hit immunity or disable physics contacts.</summary>
        public void BeginDodgeInvulnerability(float duration) => dodgeInvulnerableUntil = Time.time + Mathf.Max(0f, duration);
        public void EndDodgeInvulnerability() => dodgeInvulnerableUntil = Time.time;

        internal void SetHeroGuard(float reduction, float duration)
        {
            heroGuardReduction = Mathf.Clamp01(reduction);
            heroGuardUntil = Time.time + duration;
        }

        internal void ClearHeroGuard() => heroGuardUntil = Time.time;

        internal void SetMerchantWard(float duration)
            => merchantWardUntil = Time.time + Mathf.Clamp(duration, 0f, LobbyGoods.WardSeconds);

        private float ActiveShieldReduction => Mathf.Max(shieldReduction,
            Mathf.Max(Time.time < heroGuardUntil ? heroGuardReduction : 0f,
                MerchantWardRemaining > 0f ? LobbyGoods.WardReduction : 0f));

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
            body = GetComponent<Rigidbody2D>();
            movement = GetComponent<PlayerMovement>();
            currentHealth = stats.MaxHealth;
        }

        private void Start()
        {
            GameProgressManager.Instance?.ApplyToPlayer(
                stats, this, GetComponent<Skills.SkillInventory>());
            HealthChanged?.Invoke(currentHealth, stats.MaxHealth);
        }

        public void TakeDamage(DamageInfo damageInfo)
        {
            if (!IsAlive || invulnerable || IsDodgeInvulnerable)
            {
                return;
            }

            GetComponent<PlayerDodge>()?.Cancel();

            float amount = damageInfo.IgnoreArmor
                ? damageInfo.Amount
                : stats.ReduceDamage(damageInfo.Amount);
            amount *= 1f - Mathf.Clamp01(ActiveShieldReduction);
            currentHealth = Mathf.Max(0f, currentHealth - amount);
            HealthChanged?.Invoke(currentHealth, stats.MaxHealth);
            DamagePopup.Spawn(transform.position + Vector3.up, amount,
                damageInfo.IsCritical, damagePopupPrefab);
            GetComponent<PlayerCharacterAnimator>()?.PlayHit(damageInfo.Direction);
            if (amount > 0f)
            {
                if (currentHealth > 0f) GameAudioManager.PlayCue("Player_Hit", transform.position);
                TopDownGame.Core.CombatFeedback.PlayerHit(damageInfo);
            }

            if (body != null && damageInfo.Knockback > 0f)
            {
                Vector2 impulse = damageInfo.Direction.normalized *
                    damageInfo.Knockback;
                if (movement != null)
                {
                    movement.AddImpulse(impulse);
                }
                else if (body.bodyType == RigidbodyType2D.Dynamic)
                {
                    body.AddForce(impulse, ForceMode2D.Impulse);
                }
            }

            if (currentHealth <= 0f)
            {
                Die();
                return;
            }

            StartCoroutine(InvulnerabilityRoutine());
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f)
            {
                return;
            }

            currentHealth = Mathf.Min(stats.MaxHealth, currentHealth + amount);
            HealthChanged?.Invoke(currentHealth, stats.MaxHealth);
        }

        /// <summary>
        /// Applies damage-over-time without consuming or being blocked by the
        /// short invulnerability window created by direct attacks. Poison
        /// bypasses armor, but an active shield still reduces it.
        /// </summary>
        public float TakeStatusDamage(float amount)
        {
            if (!IsAlive || amount <= 0f)
            {
                return 0f;
            }

            float applied = amount *
                (1f - Mathf.Clamp01(ActiveShieldReduction));
            float previousHealth = currentHealth;
            currentHealth = Mathf.Max(0f, currentHealth - applied);
            float healthLost = previousHealth - currentHealth;
            HealthChanged?.Invoke(currentHealth, stats.MaxHealth);
            DamagePopup.Spawn(transform.position + Vector3.up * 0.82f,
                healthLost, false, damagePopupPrefab);

            if (currentHealth <= 0f)
            {
                Die();
            }

            return healthLost;
        }

        public void LoadProgress(float savedHealth)
        {
            currentHealth = Mathf.Clamp(savedHealth, 1f, stats.MaxHealth);
            IsAlive = true;
            HealthChanged?.Invoke(currentHealth, stats.MaxHealth);
        }

        public void ApplyEquipmentHealthChange(float previousMaximum,
            float newMaximum)
        {
            float increase = Mathf.Max(0f, newMaximum - previousMaximum);
            currentHealth = Mathf.Clamp(currentHealth + increase, 0f, newMaximum);
            HealthChanged?.Invoke(currentHealth, newMaximum);
        }

        public Coroutine ActivateShield(float reduction, float duration)
        {
            return StartCoroutine(ShieldRoutine(reduction, duration));
        }

        private IEnumerator InvulnerabilityRoutine()
        {
            invulnerable = true;
            yield return new WaitForSeconds(invulnerabilityDuration);
            invulnerable = false;
        }

        private IEnumerator ShieldRoutine(float reduction, float duration)
        {
            shieldReduction = Mathf.Max(shieldReduction, Mathf.Clamp01(reduction));
            yield return new WaitForSeconds(Mathf.Max(0f, duration));
            shieldReduction = 0f;
        }

        private void Die()
        {
            if (!IsAlive)
            {
                return;
            }

            IsAlive = false;
            GameAudioManager.PlayCue("Game_Over", transform.position);
            GetComponent<PlayerDodge>()?.Cancel();
            Died?.Invoke();
            if (movement != null)
            {
                movement.enabled = false;
            }

            GetComponent<PlayerCharacterAnimator>()?.PlayDeath();
        }
    }
}
