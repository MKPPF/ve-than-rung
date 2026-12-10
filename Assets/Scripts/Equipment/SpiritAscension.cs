using TopDownGame.Core;
using UnityEngine;

namespace TopDownGame.Equipment
{
    /// <summary>Runs staggered, depth-sorted filaments and jeweled glints from the foot of the orbit to above the hero.</summary>
    internal sealed class SpiritAscension
    {
        private const int StrandCount = 6;
        private const int GlintCount = 14;
        private const float GoldenAngle = 2.3999632f;
        private const float PhaseStagger = 0.618034f;

        private readonly SpriteRenderer[] filaments = new SpriteRenderer[StrandCount];
        private readonly SpriteRenderer[] glows = new SpriteRenderer[StrandCount];
        private readonly SpriteRenderer[] beads = new SpriteRenderer[StrandCount];
        private readonly SpriteRenderer[] glints = new SpriteRenderer[GlintCount];
        private Color core, wake, edge, jewel;
        private Motion motion;

        private readonly struct Motion
        {
            public readonly float Rise, Twist, Rate, Trail, Flutter;

            public Motion(float rise, float twist, float rate, float trail, float flutter)
            {
                Rise = rise;
                Twist = twist;
                Rate = rate;
                Trail = trail;
                Flutter = flutter;
            }
        }

        internal SpiritAscension(Transform parent, Material material)
        {
            var root = new GameObject("SpiritAscension").transform;
            root.SetParent(parent, false);
            Sprite filament = SpiritParticleArt.Get(SpiritParticleArt.Shape.Filament);
            Sprite glow = RuntimeSpriteFactory.SoftGlowSprite;
            Sprite glint = SpiritParticleArt.Get(SpiritParticleArt.Shape.JewelGlint);
            for (int i = 0; i < StrandCount; i++)
            {
                glows[i] = CreatePart(root, "RisingGlow" + i, glow, material);
                filaments[i] = CreatePart(root, "RisingFilament" + i, filament, material);
                beads[i] = CreatePart(root, "RisingBead" + i, null, material);
            }
            for (int i = 0; i < GlintCount; i++)
                glints[i] = CreatePart(root, "RisingGlint" + i, glint, material);
        }

        internal void SetElement(SpiritElement element, Sprite elemental, Sprite accent, Color core, Color wake, Color edge)
        {
            this.core = core;
            this.wake = wake;
            this.edge = edge;
            jewel = Color.Lerp(core, new Color(1f, 0.99f, 0.91f), 0.69f);
            motion = element switch
            {
                SpiritElement.Fire => new Motion(1.92f, 2.18f, 0.54f, 0.81f, 15.0f),
                SpiritElement.Ice => new Motion(1.78f, 1.43f, 0.43f, 0.69f, 8.0f),
                SpiritElement.Lightning => new Motion(1.88f, 2.46f, 0.65f, 0.73f, 20.0f),
                SpiritElement.Nature => new Motion(1.84f, 1.89f, 0.42f, 0.77f, 7.5f),
                _ => new Motion(1.99f, 2.83f, 0.49f, 0.88f, 10.0f)
            };
            for (int i = 0; i < StrandCount; i++)
                beads[i].sprite = i % 3 == 1 ? accent : elemental;
        }

        internal void Draw(float elapsed, float angle, int layer, int bodyOrder)
        {
            DrawStrands(elapsed, angle, layer, bodyOrder);
            DrawGlints(elapsed, angle, layer, bodyOrder);
        }

        private void DrawStrands(float elapsed, float angle, int layer, int bodyOrder)
        {
            for (int i = 0; i < StrandCount; i++)
            {
                float seed = (i + 1) * GoldenAngle;
                float age = Mathf.Repeat(elapsed * (motion.Rate + (i % 3) * 0.059f) + i * PhaseStagger, 1f);
                float phase = angle + seed + age * motion.Twist;
                float light = Lifetime(age, 0.19f, 0.81f);
                float shimmer = Mathf.Sin(elapsed * motion.Flutter + seed) * 0.5f + 0.5f;
                Vector2 tip = RisePoint(age, phase, seed);
                Vector2 sweep = tip - RisePoint(age - 0.085f, phase - 0.36f, seed);
                float rotation = Mathf.Atan2(-sweep.x, sweep.y) * Mathf.Rad2Deg;
                float length = motion.Trail * (0.68f + 0.31f * light);
                Vector2 center = tip - sweep.normalized * (length * 0.22f);
                int order = bodyOrder + (Mathf.Sin(phase) >= 0f ? -4 : 2);
                Color glow = Color.Lerp(edge, wake, 0.52f);
                Color filament = Color.Lerp(wake, core, 0.49f + light * 0.28f);
                float beadSize = (0.105f + (i % 3) * 0.025f) * (0.75f + light * 0.25f);

                DrawPart(glows[i], center, new Vector2(0.29f, length * 1.22f), rotation,
                    glow, light * (0.20f + shimmer * 0.10f), layer, order);
                DrawPart(filaments[i], center, new Vector2(0.16f + shimmer * 0.037f, length), rotation,
                    filament, light * (0.59f + shimmer * 0.32f), layer, order + 1);
                DrawPart(beads[i], tip, new Vector2(beadSize, beadSize), rotation + 14f,
                    jewel, light * (0.58f + shimmer * 0.38f), layer, order + 2);
            }
        }

        private void DrawGlints(float elapsed, float angle, int layer, int bodyOrder)
        {
            for (int i = 0; i < GlintCount; i++)
            {
                float seed = (i + 1) * GoldenAngle;
                float age = Mathf.Repeat(elapsed * (motion.Rate + (i % 5) * 0.042f) + i * PhaseStagger, 1f);
                float phase = angle + seed + age * (motion.Twist + 0.32f);
                Vector2 point = RisePoint(age, phase, seed);
                point.x += Mathf.Cos(phase) * (0.08f + (i % 4) * 0.033f);
                float shine = 0.5f + 0.5f * Mathf.Sin(elapsed * (motion.Flutter * 0.66f + i % 4) + seed);
                float flash = shine * shine * shine;
                float light = Lifetime(age, 0.11f, 0.87f);
                float size = (i % 4 == 0 ? 0.23f : 0.132f + (i % 3) * 0.021f) * (0.70f + 0.56f * flash);
                float rotation = Mathf.Sin(phase + seed) * 24f + (i % 4) * 17f;
                Color color = Color.Lerp(Color.Lerp(wake, jewel, 0.47f), jewel, flash);
                int order = bodyOrder + (Mathf.Sin(phase) >= 0f ? -2 : 5);
                DrawPart(glints[i], point, new Vector2(size * 0.91f, size * 1.18f), rotation,
                    color, light * (0.42f + flash * 0.57f), layer, order);
            }
        }

        private Vector2 RisePoint(float age, float phase, float seed)
        {
            float spread = 0.81f + Mathf.Sin(age * 2.42f) * 0.29f;
            float x = Mathf.Cos(phase) * spread + Mathf.Sin(seed + age * 8f) * age * 0.086f;
            float y = -0.66f + motion.Rise * age + Mathf.Sin(phase) * (0.116f - age * 0.071f);
            return new Vector2(x, y);
        }

        private static float Lifetime(float age, float fadeIn, float fadeOut) =>
            Mathf.SmoothStep(0f, 1f, age / fadeIn) * (1f - Mathf.SmoothStep(0f, 1f, (age - fadeOut) / (1f - fadeOut)));

        private static SpriteRenderer CreatePart(Transform parent, string name, Sprite sprite, Material material)
        {
            var part = new GameObject(name, typeof(SpriteRenderer));
            part.transform.SetParent(parent, false);
            var renderer = part.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = Color.clear;
            if (material != null)
                renderer.sharedMaterial = material;
            return renderer;
        }

        private static void DrawPart(SpriteRenderer renderer, Vector2 position, Vector2 size, float rotation,
            Color color, float opacity, int layer, int order)
        {
            Transform part = renderer.transform;
            part.localPosition = position;
            part.localScale = new Vector3(size.x, size.y, 1f);
            part.localRotation = Quaternion.Euler(0f, 0f, rotation);
            color.a = opacity;
            renderer.color = color;
            renderer.sortingLayerID = layer;
            renderer.sortingOrder = order;
        }
    }
}
