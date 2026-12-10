using UnityEngine;

namespace TopDownGame.Player
{
    internal sealed partial class HeroTechniqueVfx
    {
        private static readonly Color BambooGold = new Color(0.87f, 1f, 0.60f);
        private static readonly Color BambooJade = new Color(0.50f, 0.95f, 0.31f);
        private static readonly Color BambooShade = new Color(0.19f, 0.46f, 0.13f);
        private static readonly Color IronGold = new Color(1f, 0.85f, 0.42f);
        private static readonly Color IronEmber = new Color(1f, 0.47f, 0.14f);
        private static readonly Color IronShade = new Color(0.56f, 0.12f, 0.046f);

        private void DrawCavalryDetail(float phase, float fade)
        {
            float drift = 1f - Mathf.Exp(-2.7f * age / duration);
            switch (shape)
            {
                case Shape.Sweep:
                    DrawCavalryCrescent(phase, drift, fade);
                    break;
                case Shape.Travel:
                    DrawCavalryWake(phase, drift, fade);
                    break;
                case Shape.Ground:
                    DrawHoofShock(phase, drift, fade);
                    break;
            }
        }

        private void DrawCavalryCrescent(float phase, float drift, float fade)
        {
            bool bamboo = style == HeroEffectStyle.Bamboo;
            bool mountedSpin = arc >= 359f;
            Color rim = bamboo && !mountedSpin ? BambooJade : IronEmber;
            Color shade = bamboo && !mountedSpin ? BambooShade : IronShade;
            Color hot = bamboo ? BambooGold : IronGold;
            float heading = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
            float hand = reverse ? -1f : 1f;
            float tip = heading + hand * Mathf.Lerp(-arc * 0.56f, arc * 0.56f, Fast(phase));
            float span = Mathf.Lerp(mountedSpin ? 85f : 23f, arc * 0.76f, Mathf.Clamp01(phase * 4.8f));
            float radius = reach * 0.84f;
            float width = Mathf.Clamp(reach * 0.12f, 0.19f, 0.42f);
            float brightness = fade * Mathf.Lerp(0.75f, 1f, Mathf.Clamp01(phase * 8f));
            float cut = brightness * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.76f, 1f, phase)));

            CavalryRibbon(tip - hand * span, tip, radius, width, 0.86f, 0.09f, shade, rim, hot, cut);
            CavalryRibbon(tip - hand * (span + 12f), tip - hand * 17f, radius * 0.79f, width * 0.37f,
                0.89f, 0.15f, shade, rim, hot, brightness * 0.60f);
            if (mountedSpin)
            {
                CavalryRibbon(tip - hand * (span + 165f), tip - hand * 171f, radius * 0.92f, width * 0.50f,
                    0.82f, 0.08f, IronShade, IronEmber, IronGold, cut * 0.83f);
            }

            for (int index = 0; index < 10; index++)
            {
                float release = Hash(index, 2) * 0.58f;
                float scatter = Mathf.InverseLerp(release, 1f, drift);
                float angle = heading + hand * Mathf.Lerp(-arc * 0.46f, arc * 0.46f, Hash(index, 6)) +
                    hand * scatter * 26f;
                Vector2 direction = Direction(angle);
                Vector2 point = new Vector2(direction.x, direction.y * 0.85f) *
                    (radius * Mathf.Lerp(0.76f, 0.97f, Hash(index, 7)) + scatter * 0.34f);
                point.y += scatter * Mathf.Lerp(0.08f, 0.55f, Hash(index, 9));
                float light = fade * Mathf.SmoothStep(0f, 1f, scatter * 6f) * (1f - scatter * 0.58f);
                float size = Mathf.Lerp(0.12f, 0.34f, Hash(index, 8)) * (1f - scatter * 0.36f);

                Blade(point, Direction(angle + hand * (bamboo ? 72f : 42f)), size,
                    size * (bamboo ? 0.23f : 0.09f), Tint(rim, light * 0.83f), Tint(hot, light));
                if (index % 3 == 0)
                    Glint(point, angle * 0.72f, size * 0.63f, hot, light);
            }

            Vector2 tipDirection = Direction(tip - hand * 7f);
            Vector2 crest = new Vector2(tipDirection.x, tipDirection.y * 0.86f) * radius + Vector2.up * 0.10f;
            Glint(crest, tip + hand * 20f, width * 0.98f, hot, cut);
        }

        private void DrawCavalryWake(float phase, float drift, float fade)
        {
            bool charge = style == HeroEffectStyle.Hoof;
            Vector2 side = new Vector2(-forward.y, forward.x);
            float wakeWidth = Mathf.Lerp(0.23f, charge ? 0.49f : 0.34f, drift);
            float warm = fade * Mathf.Lerp(0.94f, 0.58f, drift);
            for (int bank = -1; bank <= 1; bank += 2)
            {
                Vector2 offset = bank * wakeWidth * side;
                Vector2 start = forward * (reach * 0.08f) + offset * 0.70f;
                Vector2 end = forward * (reach * 0.78f) + offset * 1.14f;
                Blade(start, (end - start).normalized, Vector2.Distance(start, end),
                    charge ? 0.13f : 0.08f, Tint(IronShade, warm * 0.70f), Tint(IronEmber, warm * 0.82f));
                Blade(start + offset * 0.19f, (end - start).normalized, Vector2.Distance(start, end) * 0.94f,
                    charge ? 0.037f : 0.027f, Tint(IronEmber, warm), Tint(IronGold, warm));
                if (charge)
                {
                    Vector2 footprint = forward * (reach * (bank < 0 ? 0.27f : 0.68f)) + side * (bank * 0.37f);
                    DrawHotHoofprint(footprint, side, warm);
                }
            }

            for (int index = 0; index < 8; index++)
            {
                float offset = index % 2 == 0 ? -1f : 1f;
                float progress = Mathf.Clamp01((phase + 0.24f - Hash(index, 11) * 0.31f) * 1.21f);
                Vector2 basePoint = forward * (reach * Mathf.Lerp(0.1f, 0.93f, Hash(index, 4))) +
                    side * (offset * wakeWidth * Mathf.Lerp(0.7f, 1.55f, Hash(index, 9)));
                Vector2 point = basePoint - forward * progress * 0.12f +
                    Vector2.up * (progress * Mathf.Lerp(0.16f, 0.67f, Hash(index, 10)));
                float light = warm * Mathf.SmoothStep(0f, 1f, progress * 6f);
                float size = Mathf.Lerp(0.10f, 0.23f, Hash(index, 2));
                Dust(basePoint, size * (1f + drift * 0.47f), Tint(IronShade, light * 0.40f), index);
                Blade(point, (Vector2.up - forward * 0.42f).normalized, size, 0.027f,
                    Tint(IronEmber, light * 0.85f), Tint(IronGold, light));
                if (index % 3 == 0)
                    Glint(point, 19f * index, size * 0.70f, IronGold, light);
            }
        }

        private void DrawHotHoofprint(Vector2 center, Vector2 side, float fade)
        {
            const int steps = 7;
            Vector2 previous = center - side * 0.124f - forward * 0.10f;
            for (int index = 1; index <= steps; index++)
            {
                float t = index / (float)steps;
                Vector2 point = center + side * Mathf.Lerp(-0.124f, 0.124f, t) +
                    forward * (Mathf.Sin(t * Mathf.PI) * 0.27f - 0.10f);
                float heat = fade * Mathf.Lerp(0.63f, 1f, Mathf.Sin(t * Mathf.PI));
                Segment(previous, point, 0.040f, Tint(IronShade, heat * 0.78f));
                Segment(previous, point, 0.017f, Tint(IronGold, heat));
                previous = point;
            }
        }

        private void DrawHoofShock(float phase, float drift, float fade)
        {
            float heading = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
            float outer = reach * Mathf.Lerp(0.21f, 0.93f, Fast(phase));
            float inner = reach * Mathf.Lerp(0.12f, 0.72f, Fast(Mathf.InverseLerp(0.14f, 1f, phase)));
            float width = Mathf.Clamp(reach * 0.105f, 0.11f, 0.32f);
            float pulse = fade * Mathf.Lerp(1f, 0.58f, phase);
            Dust(Vector2.zero, reach * Mathf.Lerp(0.24f, 0.58f, drift), Tint(IronShade, pulse * 0.19f), 9);

            for (int index = 0; index < 5; index++)
            {
                float turn = heading + index * 72f + 11f * Hash(index, 4);
                float span = Mathf.Lerp(43f, 64f, Hash(index, 13));
                CavalryRibbon(turn, turn + span, outer, width, 0.81f, 0.03f,
                    IronShade, IronEmber, IronGold, pulse);
                Arc(turn + 15f, turn + span + 16f, inner, width * 0.37f, 0.76f,
                    Tint(IronGold, fade * 0.72f), 8);
            }

            for (int index = 0; index < 12; index++)
            {
                float angle = heading + index * 30f + 22f * Hash(index, 4);
                Vector2 radial = Direction(angle);
                Vector2 ground = new Vector2(radial.x, radial.y * 0.79f);
                float scatter = Mathf.InverseLerp(Hash(index, 9) * 0.34f, 1f, drift);
                Vector2 point = ground * (outer * Mathf.Lerp(0.36f, 0.91f, Hash(index, 8))) +
                    Vector2.up * (scatter * Mathf.Lerp(0.18f, 0.85f, Hash(index, 11)));
                float light = fade * Mathf.Clamp01(scatter * 5f) * (1f - scatter * 0.60f);
                float size = Mathf.Lerp(0.12f, 0.37f, Hash(index, 3)) * Mathf.Clamp(reach * 0.69f, 0.45f, 1.1f);
                Blade(point, (ground + Vector2.up * 0.65f).normalized, size, size * 0.10f,
                    Tint(IronEmber, light), Tint(IronGold, light));
                if (index % 3 == 0)
                    Glint(point, angle, size, IronGold, light);
            }
        }

        private void CavalryRibbon(float start, float end, float radius, float width, float flatten, float lift,
            Color shadow, Color rim, Color hot, float opacity)
        {
            const int segments = 15;
            int first = vertices.Count;
            for (int index = 0; index <= segments; index++)
            {
                float t = index / (float)segments;
                Vector2 axis = Direction(Mathf.Lerp(start, end, t));
                axis.y *= flatten;
                float envelope = Mathf.Max(0f, Mathf.Sin(t * Mathf.PI));
                float crest = Mathf.Lerp(0.60f, 1f, Mathf.SmoothStep(0f, 1f, t));
                float offset = Mathf.Sin(t * 13f + age * 12f) * width * envelope * 0.22f;
                Vector2 point = axis * (radius + offset) + Vector2.up * (lift * envelope);
                Vector2 cross = axis * (width * envelope * crest);
                float light = opacity * Mathf.Sqrt(Mathf.Max(0f, envelope));
                Vertex(point - cross * 1.08f, Tint(shadow, 0f));
                Vertex(point - cross * 0.49f, Tint(shadow, light * 0.81f));
                Vertex(point, Tint(rim, light * 0.94f));
                Vertex(point + cross * 0.28f, Tint(hot, light));
                Vertex(point + cross * 0.67f, Tint(hot, 0f));
                if (index == 0)
                    continue;

                int previous = first + (index - 1) * 5;
                for (int row = 0; row < 4; row++)
                {
                    int edge = previous + row;
                    Quad(edge, edge + 1, edge + 6, edge + 5);
                }
            }
        }
    }
}
