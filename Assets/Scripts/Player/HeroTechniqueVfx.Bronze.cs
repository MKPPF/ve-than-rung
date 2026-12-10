using UnityEngine;

namespace TopDownGame.Player
{
    internal sealed partial class HeroTechniqueVfx
    {
        private static readonly Color BronzeGold = new Color(1f, 0.69f, 0.25f);
        private static readonly Color BronzeIvory = new Color(1f, 0.96f, 0.73f);
        private static readonly Color BronzePatina = new Color(0.28f, 0.86f, 0.74f);
        private static readonly Color BronzeShadow = new Color(0.42f, 0.16f, 0.045f);

        private void DrawBronzeDetail(float phase, float fade)
        {
            if (style == HeroEffectStyle.BronzeFall)
                DrawBronzeSun(phase, fade);
            else if (shape == Shape.Travel)
                DrawBronzeRetreat(phase, fade);
            else
                DrawBronzeRelease(phase, fade);
        }

        private void DrawBronzeRelease(float phase, float fade)
        {
            Vector2 side = new Vector2(-forward.y, forward.x);
            float travel = Fast(phase);
            float flash = fade * Mathf.Lerp(0.91f, 0.13f, phase);
            float heading = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
            Glint(forward * reach * (0.10f + travel * 0.40f), heading, reach * 0.42f, BronzeIvory, flash);

            for (int i = 0; i < 6; i++)
            {
                float hand = i % 2 == 0 ? -1f : 1f;
                int feather = i / 2;
                Vector2 wing = SetAngle(forward, hand * (128f + feather * 9f));
                Vector2 point = forward * (reach * (0.40f - feather * 0.13f)) +
                    side * (hand * reach * (0.055f + travel * 0.19f));
                float length = reach * (0.30f + travel * 0.20f - feather * 0.034f);
                Color rim = i < 2 ? BronzePatina : BronzeGold;
                Blade(point, wing, length * 1.14f, reach * 0.047f,
                    Tint(BronzeShadow, flash * 0.91f), Tint(rim, flash * 0.81f));
                Blade(point, wing, length, reach * 0.018f,
                    Tint(rim, flash * 0.85f), Tint(BronzeIvory, flash));
                Glint(point + wing * length * 0.69f, heading + hand * 28f, reach * (0.12f + (i % 3) * 0.042f),
                    rim, fade * (0.58f + 0.30f * Hash(i, 6)));
            }
        }

        private void DrawBronzeRetreat(float phase, float fade)
        {
            Vector2 side = new Vector2(-forward.y, forward.x);
            for (int i = 0; i < 6; i++)
            {
                float distance = reach * Mathf.Lerp(0.13f, 0.96f, i / 5f);
                float offset = (Hash(i, 4) - 0.5f) * 0.53f;
                Vector2 point = forward * distance + side * offset + Vector2.up * (phase * (0.17f + Hash(i, 8) * 0.21f));
                Blade(point, -forward, 0.43f - phase * 0.19f, 0.039f,
                    Tint(BronzeGold, fade * 0.53f), Tint(BronzeIvory, fade * 0.74f));
                Glint(point, i * 29f, 0.073f + Hash(i, 7) * 0.045f, BronzePatina, fade * 0.63f);
            }
        }

        private void DrawBronzeSun(float phase, float fade)
        {
            const float perspective = 0.76f;
            float reveal = Fast(Mathf.Min(1f, phase * 2f));
            float radius = reach * Mathf.Lerp(0.28f, 0.85f, reveal);
            float light = fade * Mathf.Lerp(1f, 0.57f, phase);
            float inscription = fade * Mathf.Lerp(0.66f, 1f, reveal);
            Dust(Vector2.zero, radius * 0.76f, Tint(BronzeShadow, fade * 0.39f), 12);
            Dust(Vector2.zero, radius * 0.40f, Tint(BronzeGold, light * 0.37f), 7);

            // The bronze drum motif stays on the ground, under the airborne fragments.
            for (int sector = 0; sector < 8; sector++)
            {
                float angle = sector * 45f - 12f;
                Arc(angle, angle + 41f, radius, 0.096f, perspective, Tint(BronzeShadow, inscription * 0.95f), 8);
                Arc(angle + 1f, angle + 40f, radius, 0.034f, perspective, Tint(BronzeGold, inscription), 8);
                Arc(angle, angle + 45f, radius * 0.82f, 0.023f, perspective, Tint(BronzeIvory, inscription * 0.81f), 7);
                Arc(angle, angle + 45f, radius * 0.52f, 0.026f, perspective, Tint(BronzePatina, inscription * 0.74f), 7);
                EngraveBronzeSpoke(angle + 12f, radius, perspective, inscription);
                EngraveBronzeSpoke(angle + 34.5f, radius * 0.62f, perspective, inscription * 0.68f);
            }

            Glint(new Vector2(0f, radius * 0.12f), 90f, radius * 0.43f, BronzeGold, light);
            for (int i = 0; i < 12; i++)
            {
                float angle = i * 30f + Hash(i, 7) * 21f;
                Vector2 radial = Direction(angle);
                Vector2 ground = new Vector2(radial.x, radial.y * perspective);
                float rise = reach * Fast(phase) * Mathf.Lerp(0.12f, 0.50f, Hash(i, 3));
                Vector2 origin = ground * (radius * Mathf.Lerp(0.33f, 0.92f, Hash(i, 5)));
                Vector2 direction = (radial * 0.38f + Vector2.up).normalized;
                float length = reach * Mathf.Lerp(0.12f, 0.24f, Hash(i, 9));
                Vector2 position = origin + direction * rise;
                Color spark = i % 4 == 0 ? BronzePatina : BronzeGold;
                Blade(position - direction * length * 0.57f, direction, length, 0.031f,
                    Tint(spark, light * 0.80f), Tint(BronzeIvory, light * 0.90f));
                Glint(position, angle, reach * Mathf.Lerp(0.044f, 0.082f, Hash(i, 4)), spark,
                    fade * (0.46f + Hash(i, 12) * 0.49f));
            }
        }

        private void EngraveBronzeSpoke(float angle, float radius, float perspective, float light)
        {
            Vector2 axis = Direction(angle);
            axis.y *= perspective;
            Vector2 wingLeft = Direction(angle - 8f);
            wingLeft.y *= perspective;
            Vector2 wingRight = Direction(angle + 8f);
            wingRight.y *= perspective;
            Vector2 point = axis * (radius * 0.79f);
            Vector2 notch = axis * (radius * 0.44f);
            Vector2 left = wingLeft * (radius * 0.55f);
            Vector2 right = wingRight * (radius * 0.55f);
            int first = vertices.Count;
            Vertex(notch, Tint(BronzeShadow, light * 0.38f));
            Vertex(left, Tint(BronzeShadow, light * 0.76f));
            Vertex(point, Tint(BronzeIvory, light * 0.88f));
            Vertex(right, Tint(BronzeGold, light * 0.69f));
            Triangle(first, first + 1, first + 2);
            Triangle(first, first + 2, first + 3);
            Segment(notch, point, 0.012f, Tint(BronzeGold, light * 0.88f));
        }
    }
}
