using System.Collections.Generic;
using TopDownGame.Audio;
using TopDownGame.Combat;
using TopDownGame.Core;
using UnityEngine;

namespace TopDownGame.Player
{
    /// <summary>A swept, single-hit energy shot cannot tunnel through thin walls or hit its owner.</summary>
    public sealed class PlayerShot : MonoBehaviour
    {
        private GameObject owner;
        private Vector2 direction;
        private float speed, remaining, damage, knockback;
        private bool critical;
        private LayerMask enemies;
        private bool piercing;
        private HashSet<IDamageable> volleyHits;
        private float bronzeVisualHeight;

        public Vector2 Direction => direction;

        public static PlayerShot Spawn(GameObject source, Vector2 aim, float velocity,
            float range, float amount, float force, bool isCritical, LayerMask enemyLayers)
        {
            PlayerShot shot = Create(source, aim, velocity, range, amount, force, isCritical, enemyLayers);
            AddVisual(shot.transform, "Glow", new Vector3(0.6f, 0.3f, 1f),
                new Color(0.2f, 0.85f, 1f, 0.7f), RuntimeSpriteFactory.SoftGlowSprite);
            AddVisual(shot.transform, "Core", new Vector3(0.3f, 0.1f, 1f),
                new Color(0.8f, 1f, 1f), RuntimeSpriteFactory.CircleSprite);
            return shot;
        }

        internal static void SpawnBronzeBolt(GameObject source, Vector2 aim, float velocity,
            float range, float amount, float force, bool isCritical, LayerMask enemyLayers,
            Color color, float visualHeight, bool piercing = false, HashSet<IDamageable> volleyHits = null)
        {
            PlayerShot shot = Create(source, aim, velocity, range, amount, force, isCritical, enemyLayers);
            shot.piercing = piercing;
            shot.volleyHits = volleyHits ?? new HashSet<IDamageable>();
            shot.bronzeVisualHeight = visualHeight;
            // Move the artwork to weapon height while the swept collision stays on the gameplay plane.
            Vector3 offset = shot.transform.InverseTransformVector(Vector3.up * visualHeight);
            AnDuongVuongVfx.AddBronzeWake(shot.transform, offset, 18, piercing ? 0.31f : 0.16f,
                piercing ? 0.11f : 0.073f, color);
            Vector3 glow = piercing ? new Vector3(1.02f, 0.26f, 1f) : new Vector3(0.68f, 0.18f, 1f);
            AddVisual(shot.transform, "BoltGlow", glow,
                new Color(color.r, color.g, color.b, piercing ? 0.68f : 0.49f), RuntimeSpriteFactory.SoftGlowSprite, offset);
            AddVisual(shot.transform, "BronzeBolt", Vector3.one * (piercing ? 1.30f : 0.96f),
                Color.white, AnDuongVuongVisualFactory.GetBronzeArrowSprite(), offset);
        }

        private static PlayerShot Create(GameObject source, Vector2 aim, float velocity,
            float range, float amount, float force, bool isCritical, LayerMask enemyLayers)
        {
            GameObject go = new GameObject("PlayerShot");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, source.scene);
            go.transform.position = source.transform.position;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
            var shot = go.AddComponent<PlayerShot>();
            shot.owner = source;
            shot.direction = aim.normalized;
            shot.speed = velocity;
            shot.remaining = range;
            shot.damage = amount;
            shot.knockback = force;
            shot.critical = isCritical;
            shot.enemies = enemyLayers;
            return shot;
        }

        private static void AddVisual(Transform parent, string label, Vector3 scale, Color tint, Sprite sprite,
            Vector3 offset = default)
        {
            var child = new GameObject(label);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = offset;
            child.transform.localScale = scale;
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = tint;
            renderer.sortingOrder = 20;
        }

        private void FixedUpdate()
        {
            if (GameplayState.IsInputBlocked || Time.timeScale <= 0f) return;
            float step = Mathf.Min(speed * Time.fixedDeltaTime, remaining);
            // CircleCastAll is distance ordered, so a wall in front wins over an enemy behind it.
            foreach (RaycastHit2D hit in Physics2D.CircleCastAll(transform.position, 0.07f, direction, step))
            {
                Collider2D other = hit.collider;
                if (owner != null && other.transform.IsChildOf(owner.transform)) continue;
                if (other.GetComponentInParent<PlayerHealth>() != null || other.CompareTag("Player")) continue;
                IDamageable target = other.GetComponentInParent<IDamageable>();
                bool enemy = target != null && (enemies.value & (1 << other.gameObject.layer)) != 0;
                if (enemy && volleyHits != null)
                {
                    if (!target.IsAlive || !volleyHits.Add(target))
                        continue;

                    target.TakeDamage(new DamageInfo(damage, owner, hit.point, direction, knockback, critical));
                    PlayBoltContact(hit.point, critical ? 0.83f : 0.56f);
                    if (piercing)
                        continue;
                }
                else
                {
                    if ((!enemy || !target.IsAlive) && other.isTrigger)
                        continue;
                    if (enemy && target.IsAlive)
                        target.TakeDamage(new DamageInfo(damage, owner, hit.point, direction, knockback, critical));
                    else if (volleyHits != null)
                        PlayBoltContact(hit.point, 0.54f);
                }

                Destroy(gameObject);
                return;
            }
            transform.position += (Vector3)(direction * step);
            remaining -= step;
            if (remaining <= 0f) Destroy(gameObject);
        }

        private void PlayBoltContact(Vector2 point, float intensity)
        {
            Vector2 visualPoint = point + Vector2.up * bronzeVisualHeight;
            GameAudioManager.PlayCue("Player_BoltImpact", point);
            HeroTechniqueVfx.Muzzle(gameObject, visualPoint, -direction, HeroEffectStyle.Bronze, intensity);
        }
    }
}
