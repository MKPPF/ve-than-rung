using System.Collections;
using TopDownGame.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TopDownGame.Player
{
    /// <summary>Places short weapon trails and hoof contacts around the authored Thanh Giong poses.</summary>
    public sealed class ThanhGiongVfx : MonoBehaviour
    {
        private static readonly Color PaleGold = new Color(1f, 0.88f, 0.60f);
        private static readonly Color Ember = new Color(0.95f, 0.50f, 0.24f);
        private static Material streakMaterial;
        private bool chargeEnded;

        public static void SpawnIronSwordSlash(Transform owner, Vector2 direction, float range)
        {
            if (owner == null)
                return;

            var effect = Create(owner, owner.position, "ThanhGiong_IronSwordSlash");
            effect.StartCoroutine(effect.AnimateSlash(owner, ResolveDirection(direction), range * 0.78f, 0.22f));
        }

        public static void SpawnSkill1IronSwordHorse(Transform owner, Vector2 direction, float range)
        {
            if (owner == null)
                return;

            var effect = Create(owner, owner.position, "ThanhGiong_Skill1_IronSwordHorse");
            Vector2 forward = ResolveDirection(direction);
            effect.StartCoroutine(effect.AnimateSlash(null, forward, range * 0.76f, 0.38f));
            effect.StartCoroutine(effect.ScatterCinders((Vector2)owner.position + forward * 0.65f, forward,
                8, 0.88f, 0.30f, 76f));
        }

        public static void SpawnSkill2SingleBambooSmash(Transform owner, Vector2 direction, float length, float windup)
        {
            if (owner == null)
                return;

            var effect = Create(owner, owner.position, "ThanhGiong_Skill2_SingleBamboo");
            effect.StartCoroutine(effect.AnimateBambooImpact(ResolveDirection(direction), length, windup));
        }

        public static void SpawnSkill3MountedBambooSpin360(Transform owner, float radius, float duration)
        {
            if (owner == null)
                return;

            var effect = Create(owner, owner.position, "ThanhGiong_Skill3_MountedSpin360");
            effect.StartCoroutine(effect.AnimateMountedSpin(owner, radius, duration));
        }

        internal static ThanhGiongVfx SpawnSkill4HorseBambooCharge(Transform owner, Vector2 direction, float duration)
        {
            if (owner == null)
                return null;

            var effect = Create(owner, owner.position, "ThanhGiong_Skill4_HorseBambooCharge");
            effect.StartCoroutine(effect.AnimateCharge(owner, ResolveDirection(direction), duration));
            return effect;
        }

        internal void EndCharge() => chargeEnded = true;

        internal static void SpawnChargeFinisher(Transform owner, Vector2 impact, Vector2 direction, float radius)
        {
            if (owner == null)
                return;

            var effect = Create(owner, impact, "ThanhGiong_Skill4_HoofImpact");
            effect.StartCoroutine(effect.AnimateHoofImpact(ResolveDirection(direction), radius));
        }

        private IEnumerator AnimateSlash(Transform follow, Vector2 direction, float radius, float duration)
        {
            LineRenderer edge = AddStroke("BladeEdge", 0.065f, 17);
            LineRenderer heat = AddStroke("BladeEmber", 0.035f, 16);
            Vector2 origin = transform.position;
            float heading = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float progress = elapsed / duration;
                Vector2 center = follow != null ? (Vector2)follow.position : origin;
                float head = heading + Mathf.Lerp(63f, -82f, Mathf.SmoothStep(0f, 1f, progress));
                float span = Mathf.Lerp(30f, 67f, Mathf.Sin(progress * Mathf.PI));
                float opacity = Mathf.Pow(1f - progress, 1.25f) * 0.88f;
                WriteArc(edge, center, radius, head + span, head, 0.91f);
                WriteArc(heat, center, radius * 1.06f, head + span + 6f, head + 13f, 0.91f);
                Tint(edge, PaleGold, opacity);
                Tint(heat, Ember, opacity * 0.55f);
                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator AnimateBambooImpact(Vector2 direction, float length, float windup)
        {
            const float duration = 0.42f;
            yield return new WaitForSeconds(windup);

            Vector2 origin = transform.position;
            Vector2 contact = origin + direction * Mathf.Clamp(length * 0.72f, 0.65f, length);
            float heading = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            float recovery = Mathf.Max(0.01f, duration - windup);
            var strike = AddStroke("BambooImpactTrace", 0.055f, 14, 3);
            var contactPulse = AddStroke("BambooGroundPulse", 0.04f, 9);
            StartCoroutine(ScatterCinders(contact, direction, 8, 0.80f, recovery, 150f));
            float elapsed = 0f;
            while (elapsed < recovery)
            {
                float t = elapsed / recovery;
                strike.SetPosition(0, origin + direction * 0.65f);
                strike.SetPosition(1, contact + Vector2.up * (0.10f * (1f - t)));
                strike.SetPosition(2, origin + direction * (length * 0.94f));
                Tint(strike, PaleGold, 0.70f * (1f - t));
                WriteArc(contactPulse, contact, Mathf.Lerp(0.12f, 0.74f, t), heading - 72f, heading + 72f, 0.48f);
                Tint(contactPulse, Ember, 0.72f * (1f - t));
                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator AnimateMountedSpin(Transform owner, float radius, float duration)
        {
            var blade = AddStroke("BambooSpinTrail", 0.065f, 15);
            var ember = AddStroke("BambooSpinEmber", 0.035f, 12);
            float elapsed = 0f;
            float nextCinder = 0f;
            while (elapsed < duration && owner != null)
            {
                Vector2 center = owner.position;
                float head = elapsed * 680f;
                float fade = Mathf.Clamp01((duration - elapsed) / 0.18f);
                WriteArc(blade, center, radius * 0.87f, head - 64f, head, 0.90f);
                WriteArc(ember, center, radius * 0.77f, head + 132f, head + 184f, 0.90f);
                Tint(blade, PaleGold, 0.84f * fade);
                Tint(ember, Ember, 0.65f * fade);
                if (elapsed >= nextCinder)
                {
                    nextCinder += 0.19f;
                    Vector2 radial = Heading(head);
                    Vector2 tangent = new Vector2(-radial.y, radial.x);
                    StartCoroutine(ScatterCinders(center + radial * (radius * 0.84f), tangent,
                        2, 0.38f, 0.17f, 38f));
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator AnimateCharge(Transform owner, Vector2 forward, float duration)
        {
            Vector2 side = new Vector2(-forward.y, forward.x);
            float heading = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
            var leftTrail = AddChargeTrail("LeftHoofTrail");
            var rightTrail = AddChargeTrail("RightHoofTrail");
            const float fadeTime = 0.25f;
            float elapsed = 0f;
            float nextFootfall = 0f;
            float stepSide = 1f;
            while (elapsed < duration + fadeTime)
            {
                bool moving = !chargeEnded && elapsed <= duration && owner != null;
                if (moving)
                {
                    Vector2 hooves = (Vector2)owner.position - forward * 0.31f;
                    bool wasEmitting = leftTrail.emitting;
                    leftTrail.transform.position = hooves - side * 0.23f;
                    rightTrail.transform.position = hooves + side * 0.23f;
                    if (!wasEmitting)
                    {
                        leftTrail.Clear();
                        rightTrail.Clear();
                    }

                    if (elapsed >= nextFootfall)
                    {
                        nextFootfall += 0.065f;
                        Vector2 footprint = hooves + side * (stepSide * 0.22f);
                        StartCoroutine(FadeFootprint(footprint, heading));
                        if (stepSide > 0f)
                            StartCoroutine(ScatterCinders(footprint, -forward, 2, 0.34f, 0.19f, 58f));
                        stepSide *= -1f;
                    }
                }

                leftTrail.emitting = moving;
                rightTrail.emitting = moving;
                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator FadeFootprint(Vector2 position, float heading)
        {
            const float duration = 0.19f;
            var print = AddStroke("IronHoofprint", 0.032f, 7, 9);
            WriteArc(print, position, 0.14f, heading - 125f, heading + 125f, 0.63f);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                Tint(print, Ember, 0.69f * (1f - elapsed / duration));
                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(print.gameObject);
        }

        private IEnumerator AnimateHoofImpact(Vector2 direction, float radius)
        {
            const float duration = 0.32f;
            Vector2 side = new Vector2(-direction.y, direction.x);
            Vector2 hoofCenter = (Vector2)transform.position + direction * 0.29f;
            Vector2 left = hoofCenter - side * 0.18f;
            Vector2 right = hoofCenter + side * 0.18f;
            var leftPulse = AddStroke("LeftHoofContact", 0.035f, 9);
            var rightPulse = AddStroke("RightHoofContact", 0.035f, 9);
            StartCoroutine(ScatterCinders(hoofCenter, direction, 10, Mathf.Min(radius * 0.54f, 1.4f), duration, 153f));
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float t = elapsed / duration;
                float rim = Mathf.Lerp(0.10f, 0.57f, Mathf.Sqrt(t));
                float fade = (1f - t) * 0.74f;
                WriteArc(leftPulse, left, rim, 24f, 324f, 0.67f);
                WriteArc(rightPulse, right, rim, 108f, 408f, 0.67f);
                Tint(leftPulse, PaleGold, fade);
                Tint(rightPulse, Ember, fade);
                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator ScatterCinders(Vector2 origin, Vector2 forward, int count, float travel, float duration, float spread)
        {
            var sparks = new SpriteRenderer[count];
            var rays = new Vector2[count];
            float heading = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
            for (int i = 0; i < count; i++)
            {
                float angle = heading + Mathf.Lerp(-spread * 0.5f, spread * 0.5f, (i + 0.5f) / count);
                var spark = new GameObject("Cinder", typeof(SpriteRenderer));
                spark.transform.SetParent(transform, false);
                sparks[i] = spark.GetComponent<SpriteRenderer>();
                sparks[i].sprite = RuntimeSpriteFactory.WhiteSprite;
                sparks[i].sortingOrder = 16;
                sparks[i].transform.rotation = Quaternion.Euler(0f, 0f, angle);
                rays[i] = Heading(angle) * (travel * (0.56f + i % 3 * 0.16f));
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                float t = elapsed / duration;
                float step = Mathf.Sqrt(t);
                for (int i = 0; i < count; i++)
                {
                    sparks[i].transform.position = origin + rays[i] * (0.065f + step);
                    sparks[i].transform.localScale = new Vector3(Mathf.Lerp(0.103f, 0.025f, t), 0.024f, 1f);
                    Color color = Color.Lerp(i % 3 == 0 ? PaleGold : Ember, Ember, t);
                    color.a = (1f - t) * 0.9f;
                    sparks[i].color = color;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            foreach (SpriteRenderer spark in sparks)
                Destroy(spark.gameObject);
        }

        private static ThanhGiongVfx Create(Transform owner, Vector2 center, string label)
        {
            var host = new GameObject(label);
            SceneManager.MoveGameObjectToScene(host, owner.gameObject.scene);
            host.transform.position = center;
            return host.AddComponent<ThanhGiongVfx>();
        }

        private Material StreakMaterial
        {
            get
            {
                if (streakMaterial == null)
                    streakMaterial = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
                return streakMaterial;
            }
        }

        private LineRenderer AddStroke(string label, float width, int order, int points = 18)
        {
            var node = new GameObject(label, typeof(LineRenderer));
            node.transform.SetParent(transform, false);
            var line = node.GetComponent<LineRenderer>();
            line.sharedMaterial = StreakMaterial;
            line.useWorldSpace = true;
            line.positionCount = points;
            line.sortingOrder = order;
            line.widthMultiplier = width;
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.04f), new Keyframe(0.74f, 1f), new Keyframe(1f, 0.22f));
            line.numCornerVertices = 1;
            return line;
        }

        private TrailRenderer AddChargeTrail(string label)
        {
            var node = new GameObject(label, typeof(TrailRenderer));
            node.transform.SetParent(transform, false);
            var trail = node.GetComponent<TrailRenderer>();
            trail.sharedMaterial = StreakMaterial;
            trail.time = 0.15f;
            trail.minVertexDistance = 0.03f;
            trail.widthMultiplier = 0.053f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.startColor = new Color(1f, 0.76f, 0.46f, 0.73f);
            trail.endColor = new Color(0.95f, 0.39f, 0.17f, 0f);
            trail.sortingOrder = 8;
            trail.emitting = false;
            return trail;
        }

        private static void WriteArc(LineRenderer line, Vector2 center, float radius, float start, float end, float height)
        {
            for (int i = 0; i < line.positionCount; i++)
            {
                Vector2 radial = Heading(Mathf.Lerp(start, end, i / (line.positionCount - 1f)));
                line.SetPosition(i, center + new Vector2(radial.x, radial.y * height) * radius);
            }
        }

        private static void Tint(LineRenderer line, Color color, float opacity)
        {
            color.a = opacity * 0.08f;
            line.startColor = color;
            color.a = opacity;
            line.endColor = color;
        }

        private static Vector2 ResolveDirection(Vector2 direction) =>
            direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;

        private static Vector2 Heading(float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }
    }
}
