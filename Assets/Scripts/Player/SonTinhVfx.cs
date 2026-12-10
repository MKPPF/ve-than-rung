using System.Collections;
using System.Collections.Generic;
using TopDownGame.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TopDownGame.Player
{
    /// <summary>
    /// Spawns and animates runtime visual effects for all 5 moves of Son Tinh:
    /// Stone-fist normal strike, Overhead Giant Boulder throw (Q), Skyward-palm Mountain Eruption
    /// at enemy zone (E), Ground-slam Cascading Mountain Ridges forward (R), and 360-degree
    /// Surrounding Mountain Fortress (F).
    /// </summary>
    public sealed class SonTinhVfx : MonoBehaviour
    {
        private readonly List<GameObject> spawnedChildren = new List<GameObject>();

        public static void SpawnNormalRockStrike(Transform owner, Vector2 direction, float range)
        {
            if (owner == null)
            {
                return;
            }

            Vector2 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
            GameObject host = new GameObject("SonTinh_NormalRockStrike");
            host.transform.position = owner.position;
            SonTinhVfx vfx = host.AddComponent<SonTinhVfx>();
            vfx.StartCoroutine(vfx.AnimateNormalRockStrike(owner, dir, range));
        }

        internal static void SpawnBoulderLift(Transform owner, Vector2 direction, float duration)
        {
            if (owner == null)
                return;

            var host = new GameObject("SonTinh_BoulderLift");
            SceneManager.MoveGameObjectToScene(host, owner.gameObject.scene);
            var effect = host.AddComponent<SonTinhVfx>();
            effect.StartCoroutine(effect.AnimateBoulderLift(owner, direction, duration));
        }

        private IEnumerator AnimateBoulderLift(Transform owner, Vector2 direction, float duration)
        {
            var hero = owner.GetComponent<ThanhGiongHeroController>();
            var health = owner.GetComponent<PlayerHealth>();
            var boulder = CreateRenderer("HeldGiantBoulder", SonTinhVisualFactory.GetGiantBoulderSprite(), 22, Color.white);
            SpriteRenderer halo = CreateRenderer("BoulderJadeGather", RuntimeSpriteFactory.SoftGlowSprite, 21, Color.clear);
            float elapsed = 0f;
            while (elapsed < duration && owner != null && hero != null && hero.IsSonTinhActive &&
                (health == null || health.IsAlive))
            {
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                boulder.transform.position = (Vector2)owner.position + Vector2.up * Mathf.Lerp(0.30f, 1.13f, t) +
                    direction * Mathf.Lerp(0.18f, 0f, t);
                boulder.transform.localScale = Vector3.one * Mathf.Lerp(0.56f, 1.18f, t);
                boulder.color = new Color(0.89f, 1f, 0.91f, Mathf.Lerp(0.42f, 1f, t));
                halo.transform.position = boulder.transform.position - Vector3.up * 0.12f;
                halo.transform.localScale = new Vector3(1.7f, 1.48f, 1f) * Mathf.Lerp(0.56f, 1f, t);
                halo.color = new Color(0.27f, 0.98f, 0.62f, Mathf.Lerp(0.04f, 0.76f, t));
                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(gameObject);
        }

        public static void SpawnSkill1BoulderThrow(Vector3 origin, Vector2 targetPoint, float flightDuration, float impactRadius)
        {
            GameObject host = new GameObject("SonTinh_Skill1_BoulderThrow");
            host.transform.position = origin;
            SonTinhVfx vfx = host.AddComponent<SonTinhVfx>();
            vfx.StartCoroutine(vfx.AnimateSkill1BoulderThrow(origin, targetPoint, flightDuration, impactRadius));
        }

        public static void SpawnSkill2RaiseMountainAtEnemy(Transform owner, Vector2 targetCenter, float radius, float preTremorDuration)
        {
            GameObject host = new GameObject("SonTinh_Skill2_RaiseMountain");
            host.transform.position = targetCenter;
            SonTinhVfx vfx = host.AddComponent<SonTinhVfx>();
            vfx.StartCoroutine(vfx.AnimateSkill2RaiseMountain(owner, targetCenter, radius, preTremorDuration));
        }

        public static void SpawnSkill3GroundSlamOrigin(Vector2 origin, Vector2 direction)
        {
            GameObject host = new GameObject("SonTinh_Skill3_GroundSlamOrigin");
            host.transform.position = origin;
            SonTinhVfx vfx = host.AddComponent<SonTinhVfx>();
            vfx.StartCoroutine(vfx.AnimateGroundSlamOrigin(origin, direction));
        }

        public static void SpawnSkill3MountainRidgeWave(Vector2 ridgeCenter, Vector2 forwardDir, float ridgeWidth, int waveIndex)
        {
            GameObject host = new GameObject("SonTinh_Skill3_MountainRidge_" + waveIndex);
            host.transform.position = ridgeCenter;
            SonTinhVfx vfx = host.AddComponent<SonTinhVfx>();
            vfx.StartCoroutine(vfx.AnimateSkill3MountainRidgeWave(ridgeCenter, forwardDir, ridgeWidth, waveIndex));
        }

        internal static void SpawnSkill4SurroundingMountains(Transform owner, Vector2 center, float radius, float duration, float pulseInterval)
        {
            if (owner == null)
            {
                return;
            }

            GameObject host = new GameObject("SonTinh_Skill4_SurroundingMountains");
            SceneManager.MoveGameObjectToScene(host, owner.gameObject.scene);
            host.transform.position = center;
            SonTinhVfx vfx = host.AddComponent<SonTinhVfx>();
            vfx.StartCoroutine(vfx.AnimateSkill4SurroundingMountains(center, radius, duration, pulseInterval));
        }

        private IEnumerator AnimateNormalRockStrike(Transform owner, Vector2 dir, float range)
        {
            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            SpriteRenderer fistRock = CreateRenderer("RockFistMass", SonTinhVisualFactory.GetGiantBoulderSprite(), 18, Color.white);
            SpriteRenderer ring = CreateRenderer("RockShockRing", SonTinhVisualFactory.GetShockwaveRingSprite(), 17, new Color(1f, 0.85f, 0.35f, 0.9f));

            fistRock.transform.localScale = Vector3.one * 0.62f;
            ring.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);

            SpriteRenderer[] shards = new SpriteRenderer[5];
            Vector2[] shardVel = new Vector2[shards.Length];
            for (int i = 0; i < shards.Length; i++)
            {
                shards[i] = CreateRenderer("RockShard_" + i, SonTinhVisualFactory.GetRockShardSprite(), 19, Color.white);
                float spread = (i - 2) * 18f;
                Vector2 sDir = Quaternion.Euler(0f, 0f, spread) * dir;
                shardVel[i] = sDir * (range * (2.2f + (i % 2) * 0.4f));
                shards[i].transform.position = transform.position + (Vector3)(dir * 0.45f);
                shards[i].transform.localScale = Vector3.one * 0.85f;
            }

            const float duration = 0.22f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (owner != null)
                {
                    transform.position = owner.position;
                }

                float t = Mathf.Clamp01(elapsed / duration);
                fistRock.transform.position = transform.position + (Vector3)(dir * Mathf.Lerp(0.45f, range * 0.68f, t));
                fistRock.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg - t * 90f);
                fistRock.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - t) * 1.4f));

                ring.transform.position = transform.position + (Vector3)(dir * (range * 0.55f));
                float rScale = Mathf.Lerp(0.35f, range * 0.55f, t);
                ring.transform.localScale = new Vector3(rScale, rScale * 0.72f, 1f);
                ring.color = new Color(1f, 0.82f, 0.28f, (1f - t) * 0.85f);

                for (int i = 0; i < shards.Length; i++)
                {
                    shards[i].transform.position += (Vector3)(shardVel[i] * Time.deltaTime);
                    shards[i].transform.Rotate(0f, 0f, 360f * Time.deltaTime);
                    shards[i].color = new Color(1f, 1f, 1f, 1f - t);
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator AnimateSkill1BoulderThrow(Vector3 origin, Vector2 targetPoint, float flightDuration, float impactRadius)
        {
            Vector2 startGround = origin;

            SpriteRenderer shadow = CreateRenderer("BoulderShadow", SonTinhVisualFactory.GetEarthFissureSprite(), 6, new Color(0f, 0f, 0f, 0.45f));
            shadow.transform.localScale = new Vector3(0.95f, 0.55f, 1f);

            SpriteRenderer boulder = CreateRenderer("FlyingGiantBoulder", SonTinhVisualFactory.GetGiantBoulderSprite(), 22, Color.white);
            boulder.transform.localScale = Vector3.one * Mathf.Clamp(impactRadius * 0.55f, 0.85f, 1.4f);
            SpriteRenderer halo = CreateRenderer("BoulderJadeWake", RuntimeSpriteFactory.SoftGlowSprite, 21, Color.clear);
            Sprite shardSprite = SonTinhVisualFactory.GetRockShardSprite();
            var shards = new SpriteRenderer[5];
            for (int i = 0; i < shards.Length; i++)
                shards[i] = CreateRenderer("BoulderVeinChip" + i, shardSprite, 21, Color.clear);

            float safeFlight = Mathf.Max(0.08f, flightDuration);
            float elapsed = 0f;
            while (elapsed < safeFlight)
            {
                float t = Mathf.Clamp01(elapsed / safeFlight);
                Vector2 groundPos = Vector2.Lerp(startGround, targetPoint, t);

                shadow.transform.position = groundPos;
                float shadowScale = Mathf.Lerp(0.85f, 1.25f, t);
                shadow.transform.localScale = new Vector3(shadowScale, shadowScale * 0.55f, 1f);

                Vector2 tip = BoulderFlightPoint(startGround, targetPoint, t);
                boulder.transform.position = tip;
                boulder.transform.rotation = Quaternion.Euler(0f, 0f, -t * 280f);

                Vector2 last = BoulderFlightPoint(startGround, targetPoint, Mathf.Max(0f, t - 0.17f));
                Vector2 tail = tip - last;
                halo.transform.position = Vector2.Lerp(last, tip, 0.72f);
                halo.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(tail.y, tail.x) * Mathf.Rad2Deg);
                halo.transform.localScale = new Vector3(1.75f + tail.magnitude, 1.32f, 1f);
                halo.color = new Color(0.27f, 0.99f, 0.64f, 0.66f);
                for (int i = 0; i < shards.Length; i++)
                {
                    float lag = 0.10f + i * 0.073f;
                    float birth = Mathf.InverseLerp(lag, lag + 0.12f, t);
                    Vector2 sample = BoulderFlightPoint(startGround, targetPoint, Mathf.Max(0f, t - lag));
                    float spread = (i - 2) * (0.055f + 0.10f * t);
                    Transform chip = shards[i].transform;
                    chip.position = sample + new Vector2(spread, 0.11f + 0.46f * spread);
                    chip.rotation = Quaternion.Euler(0f, 0f, i * 53f - t * 175f);
                    chip.localScale = Vector3.one * Mathf.Lerp(0.72f, 0.38f, i / 4f);
                    shards[i].color = new Color(0.43f, 1f, 0.69f, birth * (0.84f - i * 0.11f));
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            // The painted shatter takes over as the thrown rock reaches the target.
            Destroy(gameObject);
        }

        private static Vector2 BoulderFlightPoint(Vector2 start, Vector2 target, float phase)
        {
            float height = Mathf.Lerp(1.13f, 0f, phase) + Mathf.Sin(phase * Mathf.PI) * 1.45f;
            return Vector2.Lerp(start, target, phase) + Vector2.up * height;
        }

        private IEnumerator AnimateSkill2RaiseMountain(Transform owner, Vector2 targetCenter, float radius, float preTremorDuration)
        {
            // Golden divine uplift ring at Son Tinh's skyward palms
            SpriteRenderer casterAura = CreateRenderer("CasterSkywardAura", SonTinhVisualFactory.GetShockwaveRingSprite(), 19, new Color(1f, 0.88f, 0.32f, 0.85f));
            if (owner != null)
            {
                casterAura.transform.position = owner.position + new Vector3(0f, 0.35f, 0f);
            }

            // Seismic warning crack under enemy cluster
            SpriteRenderer fissure = CreateRenderer("EnemyZoneFissure", SonTinhVisualFactory.GetEarthFissureSprite(), 7, Color.white);
            fissure.transform.position = targetCenter;
            fissure.transform.localScale = Vector3.one * (radius * 0.9f);

            SpriteRenderer tremorRing = CreateRenderer("TremorRing", SonTinhVisualFactory.GetShockwaveRingSprite(), 14, new Color(1f, 0.72f, 0.18f, 0.9f));
            tremorRing.transform.position = targetCenter;

            float preTime = Mathf.Max(0.06f, preTremorDuration);
            float elapsed = 0f;
            while (elapsed < preTime)
            {
                float t = Mathf.Clamp01(elapsed / preTime);
                if (owner != null)
                {
                    casterAura.transform.position = owner.position + new Vector3(0f, 0.2f + t * 0.45f, 0f);
                    casterAura.transform.localScale = new Vector3(0.95f, 0.55f, 1f) * Mathf.Lerp(0.6f, 1.15f, t);
                }

                tremorRing.transform.localScale = Vector3.one * Mathf.Lerp(radius * 0.85f, radius * 0.35f, t);
                elapsed += Time.deltaTime;
                yield return null;
            }

            // Colossal 3-Peak Mountain Massif Erupts Upward at Enemy Area!
            SpriteRenderer leftPeak = CreateRenderer("LeftMountainPeak", SonTinhVisualFactory.GetMountainPeakSprite(1), 16, Color.white);
            SpriteRenderer rightPeak = CreateRenderer("RightMountainPeak", SonTinhVisualFactory.GetMountainPeakSprite(2), 16, Color.white);
            SpriteRenderer centerPeak = CreateRenderer("CenterMountainPeak", SonTinhVisualFactory.GetMountainPeakSprite(0), 17, Color.white);

            Vector2 leftPos = targetCenter + new Vector2(-radius * 0.36f, -0.08f);
            Vector2 rightPos = targetCenter + new Vector2(radius * 0.36f, -0.08f);
            Vector2 mainPos = targetCenter + new Vector2(0f, 0.05f);

            leftPeak.transform.position = leftPos;
            rightPeak.transform.position = rightPos;
            centerPeak.transform.position = mainPos;

            float mainTargetScale = Mathf.Clamp(radius * 0.34f, 0.75f, 1.05f);
            float sideTargetScale = mainTargetScale * 0.70f;

            const int debrisCount = 8;
            SpriteRenderer[] debris = new SpriteRenderer[debrisCount];
            Vector2[] debrisVel = new Vector2[debrisCount];
            for (int i = 0; i < debrisCount; i++)
            {
                debris[i] = CreateRenderer("MountainDebris_" + i, SonTinhVisualFactory.GetRockShardSprite(), 21, Color.white);
                float ang = (i * 360f / debrisCount) * Mathf.Deg2Rad;
                debrisVel[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.7f + 0.45f) * (radius * 1.4f);
                debris[i].transform.position = targetCenter;
            }

            const float totalDuration = 1.15f;
            elapsed = 0f;
            while (elapsed < totalDuration)
            {
                float t = Mathf.Clamp01(elapsed / totalDuration);
                // Fast upward eruption in first 16%, hold strong until 76%, then sink into earth
                float riseFactor;
                if (t < 0.16f)
                {
                    float u = t / 0.16f;
                    riseFactor = Mathf.SmoothStep(0.18f, 1.12f, u);
                }
                else if (t < 0.76f)
                {
                    riseFactor = Mathf.Lerp(1.12f, 1.0f, (t - 0.16f) / 0.60f);
                }
                else
                {
                    riseFactor = Mathf.Lerp(1.0f, 0.08f, (t - 0.76f) / 0.24f);
                }

                float alpha = t > 0.75f ? Mathf.Clamp01((1f - t) / 0.25f) : 1f;
                centerPeak.transform.localScale = new Vector3(mainTargetScale, mainTargetScale * riseFactor, 1f);
                leftPeak.transform.localScale = new Vector3(sideTargetScale, sideTargetScale * Mathf.Clamp01(riseFactor * 0.95f), 1f);
                rightPeak.transform.localScale = new Vector3(sideTargetScale, sideTargetScale * Mathf.Clamp01(riseFactor * 0.95f), 1f);

                Color peakColor = new Color(1f, 1f, 1f, alpha);
                centerPeak.color = peakColor;
                leftPeak.color = peakColor;
                rightPeak.color = peakColor;
                fissure.color = new Color(1f, 1f, 1f, alpha * 0.9f);

                casterAura.color = new Color(0.60f, 0.81f, 0.45f, Mathf.Clamp01(1f - t * 2f) * 0.22f);
                tremorRing.transform.localScale = Vector3.one * Mathf.Lerp(0.35f, radius * 0.95f, Mathf.Clamp01(t * 1.8f));
                tremorRing.color = new Color(0.64f, 0.82f, 0.48f, Mathf.Clamp01(1f - t * 1.6f) * 0.29f);

                for (int i = 0; i < debrisCount; i++)
                {
                    debris[i].transform.position += (Vector3)(debrisVel[i] * Time.deltaTime);
                    debris[i].transform.Rotate(0f, 0f, 300f * Time.deltaTime);
                    debris[i].color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - t * 1.4f));
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator AnimateGroundSlamOrigin(Vector2 origin, Vector2 dir)
        {
            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            SpriteRenderer crack = CreateRenderer("SlamOriginCrack", SonTinhVisualFactory.GetEarthFissureSprite(), 8, Color.white);
            crack.transform.position = origin + dir * 0.35f;
            crack.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            crack.transform.localScale = new Vector3(1.3f, 1.1f, 1f);

            const float duration = 0.38f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                crack.color = new Color(1f, 1f, 1f, 1f - t);
                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator AnimateSkill3MountainRidgeWave(Vector2 ridgeCenter, Vector2 forwardDir, float ridgeWidth, int waveIndex)
        {
            Vector2 dir = forwardDir.sqrMagnitude > 0.001f ? forwardDir.normalized : Vector2.right;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            SpriteRenderer fissure = CreateRenderer("RidgeFissure", SonTinhVisualFactory.GetEarthFissureSprite(), 7, Color.white);
            fissure.transform.position = ridgeCenter;
            fissure.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg + 90f);
            fissure.transform.localScale = new Vector3(ridgeWidth * 0.65f, 0.95f, 1f);

            float waveGrowth = 1f + waveIndex * 0.045f;
            float baseScale = Mathf.Clamp(ridgeWidth * 0.29f, 0.58f, 0.80f) * waveGrowth;

            SpriteRenderer[] peaks = new SpriteRenderer[3];
            float[] peakScales = { baseScale * 0.82f, baseScale * 1.08f, baseScale * 0.82f };
            for (int i = 0; i < 3; i++)
            {
                peaks[i] = CreateRenderer("RidgePeak_" + i, SonTinhVisualFactory.GetMountainPeakSprite((waveIndex + i) % 3), 16 + (i == 1 ? 1 : 0), Color.white);
                float stagger = (i == 1 ? 0.25f : -0.04f) * (waveIndex % 2 == 0 ? 1f : -1f);
                Vector2 offset = perp * ((i - 1) * (ridgeWidth * 0.31f)) + dir * stagger;
                peaks[i].transform.position = ridgeCenter + offset;
            }

            const float duration = 0.48f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                float rise = t < 0.18f
                    ? Mathf.SmoothStep(0.18f, 1.12f, t / 0.18f)
                    : (t < 0.74f ? 1.04f : Mathf.Lerp(1.04f, 0.08f, (t - 0.74f) / 0.26f));
                float alpha = t > 0.76f ? Mathf.Clamp01((1f - t) / 0.24f) : 1f;

                for (int i = 0; i < 3; i++)
                {
                    peaks[i].transform.localScale = new Vector3(peakScales[i], peakScales[i] * rise, 1f);
                    peaks[i].color = new Color(1f, 1f, 1f, alpha);
                }

                fissure.color = new Color(1f, 1f, 1f, alpha * 0.9f);

                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator AnimateSkill4SurroundingMountains(Vector2 center, float radius, float duration, float pulseInterval)
        {
            int[] peakCounts = { 4, 6, 8 };
            var peaks = new List<(SpriteRenderer renderer, float delay, float scale)>();
            for (int wave = 0; wave < peakCounts.Length; wave++)
            {
                float edge = Mathf.Lerp(0.52f, 0.90f, wave / (peakCounts.Length - 1f));
                for (int i = 0; i < peakCounts[wave]; i++)
                {
                    float angle = (i + wave * 0.38f) * Mathf.PI * 2f / peakCounts[wave];
                    Vector2 position = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius * edge);
                    int order = position.y < center.y ? 19 : 9;
                    var peak = CreateRenderer("SurroundingPeak", SonTinhVisualFactory.GetMountainPeakSprite((i + wave) % 3),
                        order, Color.clear);
                    peak.transform.position = position;
                    peaks.Add((peak, wave * pulseInterval + (i % 3) * 0.013f, 0.44f + wave * 0.13f));
                }
            }

            const float fallDuration = 0.28f;
            float elapsed = 0f;
            while (elapsed < duration + fallDuration)
            {
                float fade = 1f - Mathf.InverseLerp(duration, duration + fallDuration, elapsed);
                foreach (var peak in peaks)
                {
                    float rise = Mathf.SmoothStep(0f, 1f, (elapsed - peak.delay) / 0.12f);
                    peak.renderer.transform.localScale = new Vector3(peak.scale, peak.scale * rise * fade, 1f);
                    peak.renderer.color = new Color(0.85f, 1f, 0.82f, Mathf.Clamp01(rise * 3f) * fade);
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(gameObject);
        }

        private SpriteRenderer CreateRenderer(string childName, Sprite sprite, int sortingOrder, Color color)
        {
            GameObject child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            SpriteRenderer sr = child.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.color = color;
            spawnedChildren.Add(child);
            return sr;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < spawnedChildren.Count; i++)
            {
                if (spawnedChildren[i] != null)
                {
                    Destroy(spawnedChildren[i]);
                }
            }

            spawnedChildren.Clear();
        }
    }
}
