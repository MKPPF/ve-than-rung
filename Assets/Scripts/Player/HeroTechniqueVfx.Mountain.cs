using UnityEngine;

namespace TopDownGame.Player
{
    internal sealed partial class HeroTechniqueVfx
    {
        private static readonly Color JadeShadow = new Color(0.045f, 0.14f, 0.13f);
        private static readonly Color JadeEdge = new Color(0.17f, 0.76f, 0.53f);
        private static readonly Color JadeLight = new Color(0.75f, 1f, 0.83f);
        private static readonly Color JadeGold = new Color(1f, 0.90f, 0.58f);

        private void DrawMountainDetail(float phase, float fade)
        {
            if (shape == Shape.Sweep)
            {
                DrawJadeFaultFan(phase, fade);
                return;
            }

            switch (style)
            {
                case HeroEffectStyle.StoneRise:
                    DrawJadePillars(phase, fade);
                    break;
                case HeroEffectStyle.StonePull:
                    DrawJadeInwardRibbons(phase, fade);
                    break;
                case HeroEffectStyle.StoneGuard:
                    DrawJadeGuardCrown(phase, fade);
                    break;
                default:
                    DrawJadeAftershock(phase, fade);
                    break;
            }
        }

        private void DrawJadeFaultFan(float phase, float fade)
        {
            float heading = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
            float growth = Fast(phase);
            float waveRadius = reach * Mathf.Lerp(0.17f, 0.93f, growth);
            float fanAngle = arc * 0.45f;

            Arc(heading - fanAngle, heading + fanAngle, waveRadius, 0.22f, 0.94f,
                Tint(JadeShadow, fade * 0.72f), 16);
            Arc(heading - fanAngle, heading + fanAngle, waveRadius * 0.98f, 0.095f, 0.94f,
                Tint(JadeEdge, fade * 0.86f), 14);
            Arc(heading - fanAngle * 0.74f, heading + fanAngle * 0.82f,
                waveRadius * 0.98f, 0.033f, 0.94f, Tint(JadeLight, fade * 0.95f), 12);

            for (int i = 0; i < 7; i++)
            {
                float spread = i / 6f;
                float angle = heading + Mathf.Lerp(-fanAngle, fanAngle, spread);
                Vector2 axis = Direction(angle);
                Vector2 side = new Vector2(-axis.y, axis.x);
                float length = reach * Mathf.Lerp(0.57f, 0.96f, Hash(i, 16)) * growth;
                Vector2 root = axis * (length * 0.20f);
                Vector2 bend = axis * (length * 0.60f) + side * (Hash(i, 19) - 0.5f) * length * 0.30f;
                Vector2 tip = axis * length;
                DrawJadeSeam(root, bend, tip, fade * 0.76f, 0.055f);

                float lift = Mathf.Sin(phase * Mathf.PI * 0.83f) * Mathf.Lerp(0.10f, 0.32f, Hash(i, 21));
                float bolt = Mathf.Lerp(0.12f, 0.27f, Hash(i, 24)) * fade;
                Glint(tip + Vector2.up * lift, angle - 20f, bolt, i % 3 == 0 ? JadeGold : JadeLight, fade * 0.9f);
                if (i % 2 == 0)
                    DrawJadeShard(tip + Vector2.up * (lift + 0.015f), angle - 85f,
                        0.12f * growth, (0.25f + 0.22f * Hash(i, 22)) * growth, fade * 0.80f);
            }
        }

        private void DrawJadePillars(float phase, float fade)
        {
            float spread = Fast(Mathf.Clamp01(phase * 1.9f));
            float flare = Mathf.Sin(Mathf.PI * Mathf.Lerp(0.07f, 0.83f, phase));
            float centerHeight = Mathf.Clamp(reach * 0.66f, 0.72f, 1.55f);
            float rim = reach * Mathf.Lerp(0.28f, 0.88f, spread);
            DrawJadeAftershockRim(rim, phase * 20f, fade * 0.62f);

            // One close-spaced vein faces the camera on each of the five pillars.
            for (int i = 0; i < 5; i++)
            {
                float step = i - 2;
                float height = centerHeight * (0.98f - Mathf.Abs(step) * 0.18f);
                height *= Fast(Mathf.Clamp01(phase * 3.4f - Mathf.Abs(step) * 0.16f));
                float face = Mathf.Lerp(0.10f, 0.21f, Hash(i, 31));
                Vector2 ground = new Vector2(step * centerHeight * 0.28f, -Mathf.Abs(step) * 0.065f - 0.21f);
                DrawJadeShard(ground, -step * 9f, face, height, fade * 0.91f);
                Vector2 spark = ground + new Vector2(step * 0.02f, height + flare * 0.23f);
                Glint(spark, 16f + i * 29f, Mathf.Lerp(0.14f, 0.26f, Hash(i, 21)),
                    i % 2 == 0 ? JadeLight : JadeGold, fade * flare);
            }

            for (int i = 0; i < 7; i++)
            {
                float angle = i * (360f / 7f) + 15f;
                Vector2 ground = JadeGroundPoint(angle, rim * Mathf.Lerp(0.32f, 0.76f, Hash(i, 15)));
                float loft = Mathf.Lerp(0.27f, 0.68f, Hash(i, 17)) * flare;
                Blade(ground, Vector2.up, loft + 0.20f, 0.026f, Tint(JadeEdge, fade * 0.59f),
                    Tint(JadeLight, fade * 0.81f));
                Glint(ground + Vector2.up * loft, angle, 0.13f, JadeLight, fade * 0.62f);
            }
        }

        private void DrawJadeInwardRibbons(float phase, float fade)
        {
            float pull = Fast(phase);
            float radius = reach * Mathf.Lerp(0.95f, 0.20f, pull);
            float angle = 30f + phase * 108f;
            for (int i = 0; i < 4; i++)
            {
                float rootAngle = angle + i * 90f;
                DrawJadeSpiral(rootAngle, radius, fade);
                Vector2 end = JadeGroundPoint(rootAngle + 64f, radius * 0.57f);
                float spark = Mathf.Lerp(0.27f, 0.13f, pull);
                Glint(end + Vector2.up * (0.09f + pull * 0.17f), rootAngle, spark,
                    i % 2 == 0 ? JadeLight : JadeGold, fade * 0.92f);
                float shardAngle = rootAngle + 28f;
                Vector2 shard = JadeGroundPoint(shardAngle, radius * 0.91f);
                DrawJadeShard(shard, -shardAngle, 0.09f, 0.21f + 0.15f * (1f - pull), fade * 0.72f);
            }
            Dust(Vector2.zero, Mathf.Lerp(0.17f, 0.51f, pull), Tint(JadeEdge, fade * pull * 0.50f), 18);
            Glint(Vector2.up * 0.10f, angle, Mathf.Lerp(0.13f, 0.47f, pull), JadeGold, fade * pull);
        }

        private void DrawJadeGuardCrown(float phase, float fade)
        {
            const int panelCount = 6;
            float rise = Fast(Mathf.Clamp01(phase * 2.8f));
            float radius = reach * Mathf.Lerp(0.53f, 0.90f, rise);
            float turn = 21f + phase * 39f;
            DrawJadeAftershockRim(radius, turn, fade * 0.71f);
            for (int i = 0; i < panelCount; i++)
            {
                float angle = turn + i * 60f;
                Vector2 basePoint = JadeGroundPoint(angle, radius * 0.94f);
                float height = rise * (0.48f + 0.18f * Hash(i, 15));
                float width = 0.11f + 0.05f * Hash(i, 19);
                float lean = Mathf.Cos(angle * Mathf.Deg2Rad) * 24f;
                DrawJadeShard(basePoint, lean, width * 1.56f, height, fade * 0.90f);
                DrawJadeShard(basePoint - Direction(angle) * 0.16f, lean + 19f,
                    width * 0.77f, height * 0.61f, fade * 0.68f);
                Vector2 crest = basePoint + new Vector2(Mathf.Sin(-lean * Mathf.Deg2Rad) * height, height);
                Glint(crest, angle, 0.16f + 0.06f * Hash(i, 16), JadeLight,
                    fade * Mathf.Lerp(0.45f, 0.9f, Hash(i, 8)));
            }
        }

        private void DrawJadeAftershock(float phase, float fade)
        {
            float force = Fast(phase);
            float radius = reach * Mathf.Lerp(0.21f, 0.91f, force);
            DrawJadeAftershockRim(radius, phase * 35f, fade);
            for (int i = 0; i < 9; i++)
            {
                float angle = i * 40f + Hash(i, 26) * 31f;
                Vector2 point = JadeGroundPoint(angle, radius * Mathf.Lerp(0.45f, 0.95f, Hash(i, 27)));
                float lift = Mathf.Sin(force * Mathf.PI * 0.76f) * Mathf.Lerp(0.16f, 0.47f, Hash(i, 19));
                if (i % 3 == 0)
                    DrawJadeShard(point, angle + force * 38f, 0.08f * force, 0.28f * force, fade * 0.74f);
                Glint(point + Vector2.up * lift, angle, 0.11f + 0.13f * Hash(i, 29), JadeLight, fade * 0.78f);
            }
        }

        private void DrawJadeAftershockRim(float radius, float turn, float fade)
        {
            for (int i = 0; i < 5; i++)
            {
                float angle = turn + i * 72f;
                Arc(angle - 28f, angle + 27f, radius, 0.18f, 0.77f, Tint(JadeShadow, fade * 0.79f), 7);
                Arc(angle - 25f, angle + 25f, radius * 0.98f, 0.086f, 0.77f, Tint(JadeEdge, fade), 7);
                Arc(angle - 11f, angle + 16f, radius * 0.98f, 0.029f, 0.77f, Tint(JadeLight, fade * 0.88f), 5);
            }
        }

        private void DrawJadeSpiral(float start, float radius, float opacity)
        {
            const int steps = 10;
            int row = vertices.Count;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float angle = start + t * 69f;
                float distance = radius * Mathf.Lerp(1f, 0.54f, t);
                float taper = Mathf.Sin(t * Mathf.PI * 0.9f);
                float width = Mathf.Lerp(0.18f, 0.10f, t);
                float light = opacity * taper;
                Vertex(JadeGroundPoint(angle, distance - width * 0.72f), Tint(JadeShadow, 0f));
                Vertex(JadeGroundPoint(angle, distance - width * 0.28f), Tint(JadeEdge, light * 0.72f));
                Vertex(JadeGroundPoint(angle, distance + width * 0.15f), Tint(JadeLight, light));
                Vertex(JadeGroundPoint(angle, distance + width * 0.81f), Tint(JadeEdge, 0f));
                if (i == 0)
                    continue;
                int last = row + (i - 1) * 4;
                for (int j = 0; j < 3; j++)
                    Quad(last + j, last + j + 1, last + j + 5, last + j + 4);
            }
        }

        private void DrawJadeSeam(Vector2 start, Vector2 bend, Vector2 end, float opacity, float width)
        {
            Segment(start, bend, width, Tint(JadeShadow, opacity));
            Segment(bend, end, width * 0.82f, Tint(JadeShadow, opacity));
            Segment(start, bend, width * 0.38f, Tint(JadeEdge, opacity));
            Segment(bend, end, width * 0.46f, Tint(JadeLight, opacity));
        }

        private void DrawJadeShard(Vector2 root, float tilt, float width, float height, float opacity)
        {
            if (height < 0.014f)
                return;
            Vector2 vertical = Direction(90f + tilt);
            Vector2 lateral = new Vector2(vertical.y, -vertical.x) * width;
            Vector2 tip = root + vertical * height;
            Vector2 crown = root + vertical * (height * 0.75f);
            Vector2 ridge = root + vertical * (height * 0.40f) + lateral * 0.11f;
            Vector2 left = crown - lateral * 0.78f;
            Vector2 right = crown + lateral * 0.96f;
            RockFacet(root - lateral, left, ridge, Tint(JadeShadow, opacity));
            RockFacet(left, tip, ridge, Tint(new Color(0.29f, 0.44f, 0.40f), opacity));
            RockFacet(root + lateral * 0.82f, ridge, right, Tint(new Color(0.097f, 0.28f, 0.24f), opacity));
            RockFacet(tip, right, ridge, Tint(JadeEdge, opacity));
            DrawJadeSeam(root + lateral * 0.09f, ridge, tip, opacity * 0.93f, 0.028f);
            Segment(Vector2.Lerp(tip, right, 0.30f), right, 0.014f, Tint(JadeLight, opacity * 0.84f));
        }

        private static Vector2 JadeGroundPoint(float angle, float radius)
        {
            Vector2 point = Direction(angle) * radius;
            point.y *= 0.77f;
            return point;
        }
    }
}
