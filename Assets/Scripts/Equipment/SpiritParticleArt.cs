using UnityEngine;

namespace TopDownGame.Equipment
{
    /// <summary>Builds the elemental silhouettes and translucent light accents once for all spirit effects.</summary>
    internal static class SpiritParticleArt
    {
        internal enum Shape
        {
            Grain, Ember, Shard, Bolt, Leaf, Star,
            Flame, FrostCrystal, Fork, Blossom, Crescent,
            JewelGlint, Filament
        }

        private const int ParticleSize = 48;
        private const int LuminousSize = 96;
        private static readonly Sprite[] Sprites = new Sprite[(int)Shape.Filament + 1];

        internal static Sprite Get(Shape shape)
        {
            int index = (int)shape;
            if (Sprites[index] != null && Sprites[index].texture != null)
                return Sprites[index];

            bool luminous = index >= (int)Shape.JewelGlint;
            int size = luminous ? LuminousSize : ParticleSize;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Spirit" + shape + "Texture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var point = new Vector2((x + 0.5f) * 2f / size - 1f, (y + 0.5f) * 2f / size - 1f);
                    pixels[y * size + x] = luminous ? LightPixel(shape, point) : ParticlePixel(shape, point);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Object.DontDestroyOnLoad(texture);

            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f,
                size, 0, SpriteMeshType.FullRect);
            sprite.name = "Spirit" + shape;
            Object.DontDestroyOnLoad(sprite);
            return Sprites[index] = sprite;
        }

        private static Color32 ParticlePixel(Shape shape, Vector2 point)
        {
            float core = Opacity(shape, point * 1.11f);
            // A soft dark edge keeps the elemental silhouettes readable on pale maps.
            float edge = Opacity(shape, point * 0.82f) * 0.44f * (1f - core);
            float alpha = core + edge;
            float light = alpha > 0f ? (core * SurfaceLight(shape, point) + edge * 0.22f) / alpha : 0f;
            byte brightness = (byte)Mathf.RoundToInt(light * 255f);
            return new Color32(brightness, brightness, brightness, (byte)Mathf.RoundToInt(alpha * 255f));
        }

        private static Color32 LightPixel(Shape shape, Vector2 point)
        {
            float alpha = shape == Shape.JewelGlint ? JewelGlintOpacity(point) : FilamentOpacity(point);
            return new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
        }

        private static float JewelGlintOpacity(Vector2 point)
        {
            float x = Mathf.Abs(point.x);
            float y = Mathf.Abs(point.y);
            float verticalRay = TaperedRay(y, x, 0.92f, 0.18f);
            float horizontalRay = TaperedRay(x, y, 0.76f, 0.14f);
            float diagonalRay = TaperedRay((x + y) * 0.7071f, Mathf.Abs(x - y) * 0.7071f, 0.55f, 0.09f);
            float innerGem = SoftEdge(x * 1.12f + y * 0.87f, 0.22f, 0.065f);
            float radialGlow = SoftEdge(point.magnitude, 0.06f, 0.65f) * 0.22f;
            return Mathf.Max(Mathf.Max(verticalRay, horizontalRay), Mathf.Max(diagonalRay * 0.43f, innerGem),
                radialGlow);
        }

        private static float TaperedRay(float along, float across, float reach, float width)
        {
            float taper = 1f - Mathf.Clamp01(along / reach);
            float rayWidth = width * taper * taper;
            return SoftEdge(across, rayWidth, 0.033f) * SoftEdge(along, reach - 0.08f, 0.08f);
        }

        private static float FilamentOpacity(Vector2 point)
        {
            float height = (point.y + 1f) * 0.5f;
            float center = Mathf.Sin((height - 0.52f) * 5.2f) * 0.23f;
            float distance = Mathf.Abs(point.x - center);
            float taper = Mathf.SmoothStep(0f, 1f, height) * SoftEdge(height, 0.77f, 0.21f);
            float width = 0.036f + taper * 0.13f;
            float spine = SoftEdge(distance, width, 0.071f) * taper;
            float glow = SoftEdge(distance, width + 0.036f, 0.26f) * taper * 0.34f;
            float threadWidth = 0.021f + height * 0.033f;
            float threadCenter = center - Mathf.Sin(height * Mathf.PI) * 0.31f;
            float thread = SoftEdge(Mathf.Abs(point.x - threadCenter), threadWidth, 0.081f) *
                taper * SoftEdge(height, 0.65f, 0.2f) * 0.55f;
            return Mathf.Max(Mathf.Max(spine, glow), thread);
        }

        private static float Opacity(Shape shape, Vector2 point)
        {
            float x = Mathf.Abs(point.x);
            float y = Mathf.Abs(point.y);
            switch (shape)
            {
                case Shape.Grain:
                    return SoftEdge(point.magnitude, 0.47f, 0.26f);
                case Shape.Ember:
                    Vector2 bulb = new Vector2(point.x + 0.08f, point.y + 0.19f);
                    float tail = Segment(point, new Vector2(-0.18f, -0.39f), new Vector2(0.43f, 0.66f));
                    return Mathf.Max(SoftEdge(bulb.magnitude, 0.48f, 0.14f), SoftEdge(tail, 0.14f, 0.11f));
                case Shape.Shard:
                    return SoftEdge(x * 1.34f + y * 0.96f, 0.84f, 0.12f);
                case Shape.Bolt:
                    Vector2 elbowTop = new Vector2(-0.25f, -0.05f);
                    Vector2 elbowBottom = new Vector2(0.34f, 0.10f);
                    float bolt = Mathf.Min(Segment(point, new Vector2(-0.64f, -0.75f), elbowTop),
                        Segment(point, elbowTop, elbowBottom),
                        Segment(point, elbowBottom, new Vector2(0.62f, 0.76f)));
                    return SoftEdge(bolt, 0.15f, 0.14f);
                case Shape.Leaf:
                    float leaf = Mathf.Max(new Vector2(point.y, point.x - 0.70f).magnitude,
                        new Vector2(point.y, point.x + 0.70f).magnitude);
                    return SoftEdge(leaf, 1.02f, 0.12f);
                case Shape.Flame:
                    float tongue = FlameTongue(point, 0f, 0f, 1f);
                    float side = FlameTongue(point, -0.23f, 0.06f, 0.59f);
                    return Mathf.Max(tongue, side);
                case Shape.FrostCrystal:
                    float reach = Mathf.Max(y, 0.5f * y + 0.866f * x);
                    float axis = Mathf.Min(x, Mathf.Abs(0.866f * y - 0.5f * x));
                    float prong = Mathf.Abs(axis * 0.85f + reach - 0.56f);
                    float snowflake = Mathf.Min(axis, prong + Mathf.Max(0f, axis - 0.19f));
                    return SoftEdge(snowflake, 0.055f, 0.044f) * SoftEdge(point.magnitude, 0.79f, 0.13f);
                case Shape.Fork:
                    Vector2 join = new Vector2(-0.09f, 0.02f);
                    Vector2 bend = new Vector2(0.34f, 0.29f);
                    float trunk = Mathf.Min(Segment(point, new Vector2(-0.80f, -0.58f), join),
                        Segment(point, join, bend), Segment(point, bend, new Vector2(0.22f, 0.75f)));
                    Vector2 outer = new Vector2(0.54f, -0.15f);
                    float branch = Mathf.Min(Segment(point, join, outer),
                        Segment(point, outer, new Vector2(0.81f, -0.47f)));
                    return Mathf.Max(SoftEdge(trunk, 0.061f, 0.053f), SoftEdge(branch, 0.032f, 0.040f));
                case Shape.Blossom:
                    float petalAngle = Mathf.Atan2(point.y, point.x);
                    float edge = 0.55f + 0.19f * Mathf.Cos(petalAngle * 5f);
                    return SoftEdge(point.magnitude, edge, 0.095f);
                case Shape.Crescent:
                    float body = SoftEdge(point.magnitude, 0.76f, 0.11f);
                    float cutout = SoftEdge((point - new Vector2(0.37f, 0.25f)).magnitude, 0.66f, 0.097f);
                    return body * (1f - cutout);
                default:
                    return SoftEdge(Mathf.Max(x, y) + Mathf.Min(x, y) * 3.9f, 0.92f, 0.15f);
            }
        }

        private static float FlameTongue(Vector2 point, float offset, float shift, float scale)
        {
            float height = (point.y + 0.60f - shift) / (1.49f * scale);
            if (height <= 0f || height >= 1f)
                return 0f;
            float center = offset + Mathf.Sin(height * 4.8f) * 0.24f * height;
            float width = Mathf.Sin(height * Mathf.PI) * (0.60f - height * 0.39f) * scale;
            return SoftEdge(Mathf.Abs(point.x - center), width, 0.065f);
        }

        private static float SurfaceLight(Shape shape, Vector2 point)
        {
            return shape switch
            {
                Shape.Shard => point.x > point.y * 0.12f ? 1f : 0.59f,
                Shape.Leaf => Mathf.Lerp(0.56f, 1f, SoftEdge(Mathf.Abs(point.x - point.y * 0.06f), 0.044f, 0.11f)),
                Shape.Flame => Mathf.Lerp(0.61f, 1f, FlameTongue(point, 0.03f, -0.035f, 0.67f)),
                Shape.Blossom => Mathf.Lerp(0.60f, 1f, SoftEdge(point.magnitude, 0.22f, 0.22f)),
                Shape.Crescent => Mathf.Lerp(0.69f, 1f, Mathf.Clamp01(0.60f - point.x * 0.35f + point.y * 0.65f)),
                _ => 1f
            };
        }

        private static float Segment(Vector2 point, Vector2 start, Vector2 end)
        {
            Vector2 segment = end - start;
            float fraction = Mathf.Clamp01(Vector2.Dot(point - start, segment) / segment.sqrMagnitude);
            return (point - (start + fraction * segment)).magnitude;
        }

        private static float SoftEdge(float distance, float edge, float softness) =>
            1f - Mathf.SmoothStep(0f, 1f, (distance - edge) / softness);
    }
}
