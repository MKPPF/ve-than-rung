using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TopDownGame.Player
{
    internal enum HeroEffectStyle { Bamboo, Hoof, Sword, Earth, StoneRise, StonePull, StoneGuard, Bronze, BronzeFall, Dust }

    /// <summary>Animates sword trails, debris and ground fractures separately from the skill's hit and range data.</summary>
    internal sealed partial class HeroTechniqueVfx : MonoBehaviour
    {
        private enum Shape { Sweep, Ground, Muzzle, Travel }

        private const int IconSize = 256;
        private const string ResourceFolder = "HumanHeroes/";
        private static readonly Sprite[,] Icons = new Sprite[3, 4];
        private static Material material;

        private readonly List<Vector3> vertices = new List<Vector3>(256);
        private readonly List<Color> colors = new List<Color>(256);
        private readonly List<Vector2> surfaces = new List<Vector2>(256);
        private readonly List<int> triangles = new List<int>(384);
        private Mesh mesh;
        private Shape shape;
        private HeroEffectStyle style;
        private Vector2 forward;
        private float age, duration, afterglow, reach, arc;
        private bool reverse;

        internal float Visibility { get; private set; }

        internal static Sprite Icon(HeroCharacterId hero, int slot)
        {
            int row = (int)hero - (int)HeroCharacterId.ThanhGiong;
            if ((uint)row >= 3 || (uint)slot >= 4)
                return null;
            if (Icons[row, slot] != null)
                return Icons[row, slot];

            var sheet = Resources.Load<Texture2D>(ResourceFolder + "HeroSkillIcons");
            if (sheet == null || sheet.width != 4 * IconSize || sheet.height != 3 * IconSize)
                return null;

            var rect = new Rect(slot * IconSize, (2 - row) * IconSize, IconSize, IconSize);
            var icon = Sprite.Create(sheet, rect, Vector2.one * 0.5f, IconSize, 0, SpriteMeshType.FullRect);
            icon.name = $"{hero}_Skill_{slot + 1}";
            Icons[row, slot] = icon;
            return icon;
        }

        internal static void Sweep(GameObject owner, Vector2 center, Vector2 aim, float reach, float arc,
            HeroEffectStyle style, float duration, bool reverse = false)
        {
            HeroTechniqueVfx effect = Create(owner, center, aim, reach, duration, Shape.Sweep, style, 17);
            if (effect == null)
                return;
            effect.arc = arc;
            effect.reverse = reverse;
            effect.Render(0f);
        }

        internal static void Ground(GameObject owner, Vector2 center, Vector2 aim, float radius,
            HeroEffectStyle style, float duration)
        {
            Create(owner, center, aim, radius, duration, Shape.Ground, style, 9)?.Render(0f);
        }

        internal static void Muzzle(GameObject owner, Vector2 center, Vector2 aim, HeroEffectStyle style,
            float scale = 1f)
        {
            Create(owner, center, aim, scale, 0.15f, Shape.Muzzle, style, 18)?.Render(0f);
        }

        internal static void Trail(GameObject owner, Vector2 from, Vector2 to, HeroEffectStyle style,
            float duration = 0.22f)
        {
            Vector2 delta = to - from;
            if (delta.sqrMagnitude > 0.0025f)
                Create(owner, from, delta, delta.magnitude, duration, Shape.Travel, style, 8)?.Render(0f);
        }

        private static HeroTechniqueVfx Create(GameObject owner, Vector2 center, Vector2 direction, float reach,
            float duration, Shape shape, HeroEffectStyle style, int order)
        {
            if (owner == null)
                return null;
            if (material == null)
            {
                Shader shader = Resources.Load<Shader>(ResourceFolder + "HeroTechniqueMesh");
                if (shader == null)
                    return null;
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }

            var effectObject = new GameObject("Hero FX " + style, typeof(MeshFilter), typeof(MeshRenderer));
            SceneManager.MoveGameObjectToScene(effectObject, owner.scene);
            effectObject.transform.position = center;
            var effect = effectObject.AddComponent<HeroTechniqueVfx>();
            effect.shape = shape;
            effect.style = style;
            effect.forward = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
            effect.reach = Mathf.Max(0.06f, reach);
            effect.duration = Mathf.Max(0.05f, duration);
            effect.afterglow = style == HeroEffectStyle.Dust ? 0f : shape switch
            {
                Shape.Ground => 0.18f,
                Shape.Sweep => 0.12f,
                _ => 0.09f
            };
            effect.mesh = new Mesh { name = "Hero Technique", hideFlags = HideFlags.DontSave };
            effect.mesh.MarkDynamic();
            effectObject.GetComponent<MeshFilter>().sharedMesh = effect.mesh;
            var renderer = effectObject.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return effect;
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= duration + afterglow)
            {
                Destroy(gameObject);
                return;
            }

            Render(age / duration);
        }

        private void OnDestroy()
        {
            if (mesh != null)
                Destroy(mesh);
        }

        private void Render(float phase)
        {
            vertices.Clear();
            colors.Clear();
            surfaces.Clear();
            triangles.Clear();
            Visibility = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.26f, 1f, phase));

            if (phase < 1f)
            {
                switch (shape)
                {
                    case Shape.Sweep: DrawSweep(phase); break;
                    case Shape.Ground: DrawGround(phase); break;
                    case Shape.Muzzle: DrawMuzzle(phase); break;
                    case Shape.Travel: DrawTravel(phase); break;
                }
            }
            DrawDetail(Mathf.Clamp01(phase));

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, surfaces);
            mesh.SetTriangles(triangles, 0);
        }

        private void DrawDetail(float phase)
        {
            if (afterglow <= 0f)
                return;

            float tail = Mathf.InverseLerp(duration * 0.48f, duration + afterglow, age);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, tail);
            switch (style)
            {
                case HeroEffectStyle.Bamboo:
                case HeroEffectStyle.Hoof:
                case HeroEffectStyle.Sword:
                    DrawCavalryDetail(phase, fade);
                    break;
                case HeroEffectStyle.Earth:
                case HeroEffectStyle.StoneRise:
                case HeroEffectStyle.StonePull:
                case HeroEffectStyle.StoneGuard:
                    DrawMountainDetail(phase, fade);
                    break;
                case HeroEffectStyle.Bronze:
                case HeroEffectStyle.BronzeFall:
                    DrawBronzeDetail(phase, fade);
                    break;
            }
        }

        private void Glint(Vector2 center, float angle, float size, Color hue, float alpha)
        {
            Vector2 axis = Direction(angle);
            Vector2 side = new Vector2(-axis.y, axis.x);
            Color tip = Tint(hue, 0f);
            Color bevel = Tint(hue, alpha * 0.76f);
            int start = vertices.Count;
            Vertex(center, Tint(Color.Lerp(hue, Color.white, 0.76f), alpha));
            Vertex(center + axis * size, tip);
            Vertex(center + (axis + side) * (size * 0.17f), bevel);
            Vertex(center + side * (size * 0.60f), tip);
            Vertex(center + (side - axis) * (size * 0.17f), bevel);
            Vertex(center - axis * size, tip);
            Vertex(center - (axis + side) * (size * 0.17f), bevel);
            Vertex(center - side * (size * 0.60f), tip);
            Vertex(center + (axis - side) * (size * 0.17f), bevel);
            for (int ray = 0; ray < 8; ray++)
                Triangle(start, start + ray + 1, start + (ray + 1) % 8 + 1);
        }

        private void DrawSweep(float phase)
        {
            (Color edge, Color hot, Color residue) = Palette(style);
            float ease = Fast(phase);
            float heading = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
            if (style == HeroEffectStyle.Earth)
            {
                DrawEarthFan(phase, heading, edge, residue);
                return;
            }

            float hand = reverse ? -1f : 1f;
            float tip = heading + hand * Mathf.Lerp(-arc * 0.56f, arc * 0.56f, ease);
            float trailing = Mathf.Lerp(18f, arc * 0.82f, Mathf.Clamp01(phase * 3.8f));
            float width = Mathf.Clamp(reach * 0.12f, 0.12f, 0.29f);
            float radius = reach * 0.84f;
            float opacity = Visibility * Mathf.Lerp(0.6f, 1f, ease);
            float tail = tip - hand * trailing;

            Arc(tail, tip, radius, width * 1.6f, 0.86f, Tint(residue, opacity * 0.54f), 10);
            Arc(tail, tip, radius, width, 0.86f, Tint(edge, opacity * 0.90f), 12);
            Arc(tip - hand * trailing * 0.62f, tip - hand * 2f, radius + width * 0.14f,
                width * 0.22f, 0.86f, Tint(hot, opacity), 10);
            Arc(tail - hand * 16f, tip - hand * 17f, radius * 0.79f,
                width * 0.30f, 0.86f, Tint(edge, opacity * 0.52f), 8);

            for (int index = 0; index < 7; index++)
            {
                float u = Hash(index, 2);
                float angle = heading + Mathf.Lerp(-arc * 0.42f, arc * 0.42f, u);
                Vector2 radial = Direction(angle);
                Vector2 onGround = new Vector2(radial.x, radial.y * 0.86f);
                Vector2 point = onGround * (radius * Mathf.Lerp(0.62f, 0.94f, Hash(index, 3)) + ease * 0.42f);
                float size = Mathf.Lerp(0.08f, 0.25f, Hash(index, 4));
                if (style == HeroEffectStyle.Bamboo)
                    Blade(point, Direction(angle + hand * 62f), size, size * 0.32f, Tint(edge, opacity * 0.80f), Tint(hot, opacity * 0.95f));
                else
                    Blade(point, radial, size * 1.6f, size * 0.19f, Tint(edge, opacity), Tint(hot, opacity));
            }
        }

        private void DrawEarthFan(float phase, float heading, Color stone, Color shadow)
        {
            for (int index = 0; index < 6; index++)
            {
                float fan = index / 5f;
                float delay = Hash(index, 4) * 0.19f;
                float growth = Fast(Mathf.InverseLerp(delay, 0.58f, phase));
                if (growth <= 0f)
                    continue;
                Vector2 axis = Direction(heading + Mathf.Lerp(-arc * 0.42f, arc * 0.42f, fan));
                float length = reach * Mathf.Lerp(0.64f, 0.96f, Hash(index, 3)) * growth;
                Vector2 point = axis * length;
                Crack(axis, length, stone, shadow, Visibility * 0.78f, index);
                Dust(point, 0.17f + growth * 0.19f, Tint(shadow, Visibility * 0.52f), index);
                float height = growth * Mathf.Lerp(0.27f, 0.60f, Hash(index, 6));
                Rock(point + Vector2.up * (height * 0.29f), 0.15f + height * 0.21f, height,
                    stone, shadow, Visibility * Mathf.Lerp(0.70f, 0.98f, Hash(index, 4)), index);
            }
        }

        private void DrawGround(float phase)
        {
            (Color edge, Color hot, Color residue) = Palette(style);
            float ease = Fast(phase);
            float rootAngle = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
            bool rising = style == HeroEffectStyle.StoneRise;
            bool pulling = style == HeroEffectStyle.StonePull;
            bool guarding = style == HeroEffectStyle.StoneGuard;
            bool bronze = style == HeroEffectStyle.BronzeFall;
            bool hoof = style == HeroEffectStyle.Hoof;
            bool wave = bronze || hoof || guarding || pulling;
            float spread = pulling ? Mathf.Lerp(0.96f, 0.28f, ease) : Mathf.Lerp(0.25f, 0.93f, ease);
            float opacity = Visibility;
            float shapeHeight = Mathf.Lerp(0.32f, 1f, Mathf.Clamp01(phase * 5.5f));
            float rimScale = reach * (guarding ? 0.82f : spread);

            if (wave)
            {
                for (int index = 0; index < 5; index++)
                {
                    float angle = rootAngle + index * 72f + Hash(index, 8) * 22f + (pulling ? -phase * 56f : phase * 14f);
                    float sweep = Mathf.Lerp(33f, 55f, Hash(index, 1));
                    Arc(angle, angle + sweep, rimScale, hoof ? 0.18f : 0.10f, 0.80f,
                        Tint(edge, opacity * 0.72f), 7);
                    if (bronze)
                        Arc(angle + 5f, angle + sweep - 5f, rimScale * 0.79f, 0.042f, 0.80f,
                            Tint(hot, opacity * 0.83f), 5);
                }
            }

            for (int index = 0; index < 8; index++)
            {
                float angle = index * 45f + rootAngle + Hash(index, 7) * 26f;
                Vector2 radial = Direction(angle);
                Vector2 ground = new Vector2(radial.x, radial.y * 0.77f);
                float travel = Mathf.Lerp(0.28f, 1f, Hash(index, 6));
                Vector2 place = ground * (reach * spread * travel);
                float scatter = Mathf.Sin(phase * Mathf.PI) * Mathf.Lerp(0.10f, 0.32f, Hash(index, 10));
                float alpha = opacity * Mathf.Lerp(0.43f, 0.88f, Hash(index, 12));

                Dust(place - ground * 0.13f, Mathf.Lerp(0.14f, 0.37f, ease) *
                    (bronze ? 0.70f : 1f), Tint(residue, alpha * 0.37f), index);
                if (bronze)
                {
                    Blade(place + Vector2.up * scatter, radial, 0.19f + travel * 0.33f, 0.035f,
                        Tint(edge, alpha), Tint(hot, alpha));
                }
                else if (!rising || index < 5)
                {
                    float size = Mathf.Lerp(0.10f, guarding ? 0.53f : 0.32f, Hash(index, 5));
                    Rock(place + Vector2.up * scatter, size, size * Mathf.Lerp(0.66f, 1.3f, travel),
                        edge, residue, alpha, index);
                }

                if (!pulling && !guarding)
                    Crack(ground, reach * Mathf.Lerp(0.32f, 0.83f, travel) * ease, edge, residue,
                        opacity * (bronze ? 0.66f : 0.54f), index);
            }

            if (rising)
            {
                float pillar = Mathf.Clamp(reach * 0.53f, 0.72f, 1.48f) * shapeHeight;
                Rock(new Vector2(-0.18f, pillar * 0.31f), 0.38f, pillar * 0.76f, edge, residue, opacity, 19);
                Rock(new Vector2(0.13f, pillar * 0.46f), 0.50f, pillar, edge, residue, opacity, 24);
                Rock(new Vector2(0.41f, pillar * 0.20f), 0.27f, pillar * 0.55f, edge, residue, opacity * 0.96f, 31);
            }
            else if (bronze)
            {
                float light = Mathf.Max(0f, 1f - phase * 2.8f);
                for (int index = 0; index < 8; index++)
                    Blade(Vector2.zero, Direction(22.5f + index * 45f),
                        Mathf.Lerp(0.26f, 0.82f, ease) * (index % 2 == 0 ? 1f : 0.68f),
                        0.07f, Tint(edge, light * 0.75f), Tint(hot, light));
            }
        }

        private void DrawMuzzle(float phase)
        {
            (Color edge, Color hot, Color residue) = Palette(style);
            float travel = Fast(phase);
            Dust(-forward * 0.06f, reach * Mathf.Lerp(0.12f, 0.27f, travel), Tint(residue, Visibility * 0.24f), 1);
            Blade(forward * travel * 0.12f, forward, reach * Mathf.Lerp(0.32f, 0.67f, travel),
                reach * 0.12f, Tint(edge, Visibility * 0.94f), Tint(hot, Visibility));
            for (int index = 0; index < 5; index++)
            {
                Vector2 aim = SetAngle(forward, Mathf.Lerp(-52f, 52f, Hash(index, 4)));
                Vector2 start = aim * reach * travel * Mathf.Lerp(0.18f, 0.58f, Hash(index, 9));
                Blade(start, aim, reach * 0.23f, reach * 0.033f,
                    Tint(edge, Visibility * 0.87f), Tint(hot, Visibility));
            }
        }

        private void DrawTravel(float phase)
        {
            (Color edge, Color hot, Color residue) = Palette(style);
            Vector2 side = new Vector2(-forward.y, forward.x);
            float travel = Fast(phase);
            for (int index = 0; index < 6; index++)
            {
                float path = Hash(index, 7);
                Vector2 point = forward * reach * path +
                    side * Mathf.Lerp(-0.41f, 0.41f, Hash(index, 5)) * Mathf.Lerp(0.65f, 1.15f, phase);
                float size = Mathf.Lerp(0.11f, 0.26f, Hash(index, 1)) * Mathf.Lerp(0.72f, 1.2f, travel);
                Dust(point - forward * travel * 0.28f, size, Tint(residue, Visibility * 0.60f), index);
                Blade(point, forward, size * 2.5f, size * 0.21f,
                    Tint(edge, Visibility * 0.64f), Tint(hot, Visibility * 0.40f));
            }
        }

        private void Arc(float start, float end, float radius, float width, float height, Color color, int segments)
        {
            int first = vertices.Count;
            for (int index = 0; index <= segments; index++)
            {
                float t = index / (float)segments;
                Vector2 direction = Direction(Mathf.Lerp(start, end, t));
                direction.y *= height;
                float taper = Mathf.Sin(t * Mathf.PI);
                float irregularity = Mathf.Lerp(0.85f, 1.13f, Hash(index, 6));
                float rim = radius + width * (irregularity - 1f);
                float band = Mathf.Max(0.008f, width * taper * irregularity);
                Color edge = Tint(color, 0f);
                Vertex(direction * (rim - band * 0.68f), edge);
                Vertex(direction * rim, Tint(color, Mathf.Sqrt(Mathf.Max(0f, taper))));
                Vertex(direction * (rim + band * 0.32f), edge);
                if (index > 0)
                {
                    int previous = first + (index - 1) * 3;
                    Quad(previous, previous + 1, previous + 4, previous + 3);
                    Quad(previous + 1, previous + 2, previous + 5, previous + 4);
                }
            }
        }

        private void Crack(Vector2 line, float length, Color rim, Color dark, float alpha, int seed)
        {
            Vector2 side = new Vector2(-line.y, line.x);
            Vector2 root = line * (0.13f * length);
            Vector2 bend = line * (0.53f * length) + side * (Hash(seed, 4) - 0.5f) * length * 0.31f;
            Vector2 tip = line * length;
            Segment(root, bend, 0.053f, Tint(dark, alpha));
            Segment(bend, tip, 0.035f, Tint(dark, alpha));
            Segment(bend + side * 0.027f, tip, 0.013f, Tint(rim, alpha * 0.79f));
            Segment(bend, bend + line * length * 0.28f - side * length * 0.16f, 0.022f, Tint(dark, alpha * 0.75f));
        }

        private void Segment(Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 delta = b - a;
            Blade(a, delta.normalized, delta.magnitude, width, color, color);
        }

        private void Blade(Vector2 start, Vector2 dir, float length, float width, Color edge, Color mid)
        {
            Vector2 cross = new Vector2(-dir.y, dir.x) * width;
            int i = vertices.Count;
            Vertex(start - dir * (length * 0.20f), Tint(edge, 0f));
            Vertex(start + dir * (length * 0.22f) + cross, edge);
            Vertex(start + dir * length, Tint(edge, 0f));
            Vertex(start + dir * (length * 0.33f) - cross * 0.83f, edge);
            Vertex(start + dir * (length * 0.29f), mid);
            Triangle(i, i + 1, i + 4); Triangle(i + 1, i + 2, i + 4);
            Triangle(i + 2, i + 3, i + 4); Triangle(i + 3, i, i + 4);
        }

        private void Rock(Vector2 center, float width, float height, Color light, Color dark, float alpha, int seed)
        {
            float lean = Hash(seed, 7) - 0.50f;
            Vector2 a = center + new Vector2(-width * 0.83f, -height * 0.44f);
            Vector2 b = center + new Vector2(-width, height * 0.10f);
            Vector2 c = center + new Vector2(width * (-0.34f + lean * 0.42f), height * 0.49f);
            Vector2 d = center + new Vector2(width * (0.38f + lean * 0.17f), height * 0.42f);
            Vector2 e = center + new Vector2(width, -height * (0.03f + lean * 0.13f));
            Vector2 f = center + new Vector2(width * 0.51f, -height * 0.49f);
            Vector2 crest = center + new Vector2(-width * 0.11f, height * 0.14f);
            Color mid = Color.Lerp(dark, light, 0.52f);
            Color moss = Color.Lerp(light, new Color(0.38f, 0.46f, 0.22f), 0.42f);
            RockFacet(a, b, crest, Tint(mid, alpha));
            RockFacet(b, c, crest, Tint(light, alpha));
            RockFacet(c, d, crest, Tint(moss, alpha));
            RockFacet(d, e, crest, Tint(Color.Lerp(dark, light, 0.22f), alpha));
            RockFacet(e, f, crest, Tint(dark, alpha));
            RockFacet(f, a, crest, Tint(Color.Lerp(dark, mid, 0.18f), alpha));
            Segment(Vector2.Lerp(c, crest, 0.25f), Vector2.Lerp(b, crest, 0.45f),
                width * 0.08f, Tint(dark, alpha * 0.75f));
        }

        private void RockFacet(Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            int first = vertices.Count;
            Vertex(a, color, true);
            Vertex(b, color, true);
            Vertex(c, color, true);
            Triangle(first, first + 1, first + 2);
        }

        private void Dust(Vector2 center, float radius, Color color, int seed)
        {
            int first = vertices.Count;
            Vertex(center, color);
            for (int index = 0; index < 7; index++)
            {
                Vector2 position = Direction(index * (360f / 7f) + 12f * seed) *
                    (radius * Mathf.Lerp(0.72f, 1.21f, Hash(index + seed, 9)));
                position.y *= 0.68f;
                Vertex(center + position, Tint(color, 0f));
            }

            for (int index = 0; index < 7; index++)
                Triangle(first, first + 1 + index, first + 1 + (index + 1) % 7);
        }

        private void Vertex(Vector2 point, Color color, bool rock = false)
        {
            vertices.Add(point);
            colors.Add(color);
            surfaces.Add(rock ? Vector2.right : Vector2.zero);
        }
        private void Triangle(int a, int b, int c) { triangles.Add(a); triangles.Add(b); triangles.Add(c); }
        private void Quad(int a, int b, int c, int d) { Triangle(a, b, c); Triangle(a, c, d); }

        private static (Color edge, Color hot, Color residue) Palette(HeroEffectStyle type)
        {
            return type switch
            {
                HeroEffectStyle.Bamboo => (new Color(0.50f, 0.72f, 0.22f), new Color(0.92f, 0.98f, 0.72f), new Color(0.22f, 0.34f, 0.12f)),
                HeroEffectStyle.Sword => (new Color(0.83f, 0.46f, 0.18f), new Color(1f, 0.92f, 0.72f), new Color(0.48f, 0.23f, 0.11f)),
                HeroEffectStyle.Hoof => (new Color(0.95f, 0.56f, 0.26f), new Color(1f, 0.87f, 0.62f), new Color(0.48f, 0.33f, 0.20f)),
                HeroEffectStyle.Bronze or HeroEffectStyle.BronzeFall =>
                    (new Color(0.83f, 0.55f, 0.23f), new Color(1f, 0.93f, 0.65f), new Color(0.49f, 0.30f, 0.14f)),
                HeroEffectStyle.StoneGuard => (new Color(0.53f, 0.74f, 0.54f), new Color(0.78f, 0.93f, 0.69f), new Color(0.23f, 0.35f, 0.24f)),
                HeroEffectStyle.Dust => (new Color(0.63f, 0.60f, 0.43f), new Color(0.84f, 0.80f, 0.59f), new Color(0.50f, 0.44f, 0.31f)),
                _ => (new Color(0.63f, 0.64f, 0.46f), new Color(0.81f, 0.83f, 0.62f), new Color(0.30f, 0.29f, 0.21f))
            };
        }

        private static float Fast(float value) => 1f - (1f - value) * (1f - value);
        private static Color Tint(Color color, float alpha) { color.a = alpha; return color; }
        private static float Hash(int i, int salt) => ((i * 743 + salt * 997 + i * i * 41) % 1901) / 1900f;
        private static Vector2 Direction(float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
        private static Vector2 SetAngle(Vector2 vector, float degrees) => Quaternion.Euler(0f, 0f, degrees) * vector;
    }
}
