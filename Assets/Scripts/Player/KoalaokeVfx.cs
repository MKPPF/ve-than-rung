using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TopDownGame.Player
{
    /// <summary>
    /// Spawns and animates runtime visual effects for Koalaoke wielding his sparkling Microphone:
    /// - Normal Attack: Microphone swing & sonic burst
    /// - Skill 1 (Q): Omni-Directional Microphone Slap (360-degree microphone slap in all directions)
    /// - Skill 2 (E): Echoing Singing Sound Waves (multi-directional acoustic waves around Koalaoke)
    /// - Skill 3 (R): Toc Bien Du Kich (Guerrilla Teleport Blitz: scans a huge radius and teleports to each enemy coordinate to strike)
    /// - Skill 4 (F): Protective Baby Koala Flock (summons baby koalas to shield and knock enemies far away with 2x damage)
    /// </summary>
    public sealed class KoalaokeVfx : MonoBehaviour
    {
        private readonly List<GameObject> spawnedChildren = new List<GameObject>();

        public static void SpawnNormalMicStrike(Transform owner, Vector2 direction, float range)
        {
            if (owner == null) return;
            Vector2 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
            GameObject host = new GameObject("Koalaoke_Vfx_NormalMicStrike");
            host.transform.position = owner.position;
            KoalaokeVfx vfx = host.AddComponent<KoalaokeVfx>();
            vfx.StartCoroutine(vfx.AnimateNormalMicStrike(owner, dir, range));
        }

        public static void SpawnSkill1OmniMicSlap(Transform owner, float radius, float duration)
        {
            if (owner == null) return;
            GameObject host = new GameObject("Koalaoke_Vfx_Skill1_OmniMicSlap");
            host.transform.position = owner.position;
            KoalaokeVfx vfx = host.AddComponent<KoalaokeVfx>();
            vfx.StartCoroutine(vfx.AnimateSkill1OmniMicSlap(owner, radius, duration));
        }

        public static void SpawnSkill2EchoingSingWaves(Transform owner, float radius, float duration)
        {
            if (owner == null) return;
            GameObject host = new GameObject("Koalaoke_Vfx_Skill2_EchoingSingWaves");
            host.transform.position = owner.position;
            KoalaokeVfx vfx = host.AddComponent<KoalaokeVfx>();
            vfx.StartCoroutine(vfx.AnimateSkill2EchoingSingWaves(owner, radius, duration));
        }

        public static void SpawnSkill3RadarScan(Vector3 origin, float hugeRadius)
        {
            GameObject host = new GameObject("Koalaoke_Vfx_Skill3_RadarScan");
            host.transform.position = origin;
            KoalaokeVfx vfx = host.AddComponent<KoalaokeVfx>();
            vfx.StartCoroutine(vfx.AnimateSkill3RadarScan(origin, hugeRadius));
        }

        public static void SpawnSkill3TeleportBlitzStep(Vector3 fromPos, Vector3 toPos, Vector2 strikeDir)
        {
            GameObject host = new GameObject("Koalaoke_Vfx_Skill3_TeleportStep");
            host.transform.position = toPos;
            KoalaokeVfx vfx = host.AddComponent<KoalaokeVfx>();
            vfx.StartCoroutine(vfx.AnimateSkill3TeleportBlitzStep(fromPos, toPos, strikeDir));
        }

        public static void SpawnSkill4BabyKoalaFlock(Transform owner, float radius, float duration)
        {
            if (owner == null) return;
            GameObject host = new GameObject("Koalaoke_Vfx_Skill4_BabyKoalaFlock");
            host.transform.position = owner.position;
            KoalaokeVfx vfx = host.AddComponent<KoalaokeVfx>();
            vfx.StartCoroutine(vfx.AnimateSkill4BabyKoalaFlock(owner, radius, duration));
        }

        private IEnumerator AnimateNormalMicStrike(Transform owner, Vector2 dir, float range)
        {
            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            SpriteRenderer mic = CreateRenderer("MicSwing", KoalaokeVisualFactory.GetMicrophoneSprite(), 22, Color.white);
            SpriteRenderer wave = CreateRenderer("MicWave", KoalaokeVisualFactory.GetSoundWaveSprite(), 21, new Color(1f, 0.45f, 0.82f, 0.9f));
            wave.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);

            const float duration = 0.22f;
            float elapsed = 0f;
            Vector3 origin = owner != null ? owner.position : transform.position;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (owner != null) origin = owner.position;

                float swingAngle = angleDeg + Mathf.Lerp(-55f, 55f, t);
                mic.transform.position = origin + (Vector3)(dir * Mathf.Lerp(0.45f, range * 0.65f, t));
                mic.transform.rotation = Quaternion.Euler(0f, 0f, swingAngle);
                mic.transform.localScale = Vector3.one * Mathf.Lerp(1.05f, 1.35f, Mathf.Sin(t * Mathf.PI));

                wave.transform.position = origin + (Vector3)(dir * Mathf.Lerp(0.55f, range * 0.92f, t));
                wave.transform.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.45f, t);
                wave.color = new Color(1f, 0.45f, 0.82f, 1f - t * 0.85f);

                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator AnimateSkill1OmniMicSlap(Transform owner, float radius, float duration)
        {
            SpriteRenderer ring = CreateRenderer("OmniSlapRing", KoalaokeVisualFactory.GetMusicAuraRingSprite(), 20, new Color(1f, 0.38f, 0.78f, 0.92f));
            const int micCount = 8;
            SpriteRenderer[] mics = new SpriteRenderer[micCount];
            for (int i = 0; i < micCount; i++)
            {
                mics[i] = CreateRenderer("OmniMic_" + i, KoalaokeVisualFactory.GetMicrophoneSprite(), 24, Color.white);
            }

            float elapsed = 0f;
            Vector3 center = owner != null ? owner.position : transform.position;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                if (owner != null) center = owner.position;

                ring.transform.position = center;
                float ringScale = Mathf.Lerp(0.4f, radius * 1.15f, t);
                ring.transform.localScale = new Vector3(ringScale, ringScale, 1f);
                ring.transform.rotation = Quaternion.Euler(0f, 0f, elapsed * 540f);
                ring.color = new Color(1f, 0.42f, 0.82f, Mathf.Clamp01(1.1f - t));

                for (int i = 0; i < micCount; i++)
                {
                    float baseAngle = (i * 360f / micCount) + elapsed * 720f;
                    float rad = baseAngle * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                    float dist = Mathf.Lerp(0.5f, radius * 0.92f, Mathf.Sin(t * Mathf.PI));
                    mics[i].transform.position = center + (Vector3)(dir * dist);
                    mics[i].transform.rotation = Quaternion.Euler(0f, 0f, baseAngle + 45f);
                    mics[i].transform.localScale = Vector3.one * Mathf.Lerp(1.15f, 1.55f, Mathf.Sin(t * Mathf.PI));
                }

                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator AnimateSkill2EchoingSingWaves(Transform owner, float radius, float duration)
        {
            const int waveDirs = 8;
            SpriteRenderer[] waves = new SpriteRenderer[waveDirs];
            for (int i = 0; i < waveDirs; i++)
            {
                waves[i] = CreateRenderer("SingWave_" + i, KoalaokeVisualFactory.GetSoundWaveSprite(), 23, Color.white);
            }

            SpriteRenderer stageAura = CreateRenderer("StageAura", KoalaokeVisualFactory.GetMusicAuraRingSprite(), 18, new Color(0.30f, 0.92f, 1f, 0.85f));

            float elapsed = 0f;
            Vector3 center = owner != null ? owner.position : transform.position;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                if (owner != null) center = owner.position;

                float pulse = Mathf.Repeat(elapsed * 2.6f, 1f);
                stageAura.transform.position = center;
                float auraScale = Mathf.Lerp(0.6f, radius * 1.1f, pulse);
                stageAura.transform.localScale = new Vector3(auraScale, auraScale, 1f);
                stageAura.color = new Color(0.30f, 0.92f, 1f, (1f - pulse) * 0.85f);

                for (int i = 0; i < waveDirs; i++)
                {
                    float angleDeg = i * (360f / waveDirs) + Mathf.Sin(elapsed * 6f) * 12f;
                    float rad = angleDeg * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                    float wavePhase = Mathf.Repeat(pulse + (i % 2) * 0.35f, 1f);
                    float dist = Mathf.Lerp(0.45f, radius * 0.96f, wavePhase);

                    waves[i].transform.position = center + (Vector3)(dir * dist);
                    waves[i].transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
                    waves[i].transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1.5f, wavePhase);
                    waves[i].color = new Color(1f, 0.88f, 0.98f, Mathf.Clamp01(1.15f - wavePhase));
                }

                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator AnimateSkill3RadarScan(Vector3 origin, float hugeRadius)
        {
            SpriteRenderer pulseRing = CreateRenderer("RadarPulseRing",
                KoalaokeVisualFactory.GetMusicAuraRingSprite(),
                17, new Color(0.28f, 0.93f, 1f, 0.85f));
            pulseRing.transform.position = origin;

            const float duration = 0.28f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scale = Mathf.Lerp(0.5f, Mathf.Min(12f, hugeRadius * 0.55f), t);
                pulseRing.transform.localScale = new Vector3(scale, scale, 1f);
                pulseRing.color = new Color(0.28f, 0.93f, 1f, (1f - t) * 0.8f);
                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator AnimateSkill3TeleportBlitzStep(Vector3 fromPos, Vector3 toPos, Vector2 strikeDir)
        {
            Vector2 dir = strikeDir.sqrMagnitude > 0.001f ? strikeDir.normalized : Vector2.right;
            float strikeAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            // Afterimage at departure position
            SpriteRenderer afterimage = CreateRenderer("TeleportAfterimage",
                KoalaokeVisualFactory.GetHeroSprite(0, KoalaokePose.TeleportBlitz),
                19, new Color(0.35f, 0.94f, 1f, 0.78f));
            afterimage.transform.position = fromPos;
            afterimage.flipX = dir.x < 0f;

            // Arrival flash ring & microphone strike
            SpriteRenderer arrivalRing = CreateRenderer("ArrivalFlashRing",
                KoalaokeVisualFactory.GetMusicAuraRingSprite(),
                23, new Color(1f, 0.88f, 0.30f, 0.95f));
            arrivalRing.transform.position = toPos;

            SpriteRenderer micStrike = CreateRenderer("BlitzMicStrike",
                KoalaokeVisualFactory.GetMicrophoneSprite(),
                25, Color.white);

            const float duration = 0.24f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                afterimage.color = new Color(0.35f, 0.94f, 1f, (1f - t) * 0.78f);
                afterimage.transform.localScale = Vector3.one * Mathf.Lerp(1f, 1.12f, t);

                float ringScale = Mathf.Lerp(0.35f, 1.55f, t);
                arrivalRing.transform.localScale = new Vector3(ringScale, ringScale, 1f);
                arrivalRing.color = new Color(1f, 0.45f, 0.85f, 1f - t);

                float swing = strikeAngle + Mathf.Lerp(-70f, 70f, t);
                micStrike.transform.position = toPos + (Vector3)(dir * Mathf.Lerp(0.35f, 1.15f, t));
                micStrike.transform.rotation = Quaternion.Euler(0f, 0f, swing);
                micStrike.transform.localScale = Vector3.one * Mathf.Lerp(1.2f, 1.6f, Mathf.Sin(t * Mathf.PI));

                yield return null;
            }

            Destroy(gameObject);
        }

        private IEnumerator AnimateSkill4BabyKoalaFlock(Transform owner, float radius, float duration)
        {
            const int babyCount = 8;
            SpriteRenderer[] babies = new SpriteRenderer[babyCount];
            for (int i = 0; i < babyCount; i++)
            {
                babies[i] = CreateRenderer("BabyKoala_" + i,
                    KoalaokeVisualFactory.GetMiniKoalaSprite(),
                    24, Color.white);
            }

            SpriteRenderer shieldRing = CreateRenderer("FlockShieldRing",
                KoalaokeVisualFactory.GetMusicAuraRingSprite(),
                20, new Color(0.35f, 0.95f, 1f, 0.92f));

            float elapsed = 0f;
            float guardPhaseEnd = duration * 0.52f;
            Vector3 center = owner != null ? owner.position : transform.position;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                if (owner != null) center = owner.position;

                bool inGuardPhase = elapsed <= guardPhaseEnd;
                float flockDist;
                if (inGuardPhase)
                {
                    float guardT = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, guardPhaseEnd));
                    flockDist = Mathf.Lerp(0.8f, 1.45f, Mathf.Sin(guardT * Mathf.PI * 0.5f));
                    shieldRing.transform.localScale = Vector3.one * (flockDist * 1.15f);
                    shieldRing.color = new Color(0.35f, 0.95f, 1f, 0.88f);
                }
                else
                {
                    float pushT = Mathf.Clamp01((elapsed - guardPhaseEnd) / Mathf.Max(0.01f, duration - guardPhaseEnd));
                    flockDist = Mathf.Lerp(1.45f, radius, pushT);
                    shieldRing.transform.localScale = Vector3.one * (flockDist * 1.08f);
                    shieldRing.color = new Color(1f, 0.45f, 0.85f, 1f - pushT * 0.85f);
                }

                shieldRing.transform.position = center;
                shieldRing.transform.rotation = Quaternion.Euler(0f, 0f, elapsed * 320f);

                for (int i = 0; i < babyCount; i++)
                {
                    float angleDeg = (i * 360f / babyCount) + (inGuardPhase ? elapsed * 260f : elapsed * 90f);
                    float rad = angleDeg * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                    float hop = Mathf.Abs(Mathf.Sin(elapsed * 12f + i)) * 0.18f;
                    babies[i].transform.position = center + (Vector3)(dir * flockDist) + new Vector3(0f, hop, 0f);
                    babies[i].flipX = dir.x < 0f;
                    babies[i].transform.localScale = Vector3.one * (inGuardPhase ? 0.95f : 1.12f);
                }

                yield return null;
            }

            Destroy(gameObject);
        }

        private SpriteRenderer CreateRenderer(string name, Sprite sprite, int sortingOrder, Color color)
        {
            GameObject child = new GameObject(name);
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
