using TopDownGame.Core;
using TopDownGame.Player;
using UnityEngine;

namespace TopDownGame.Equipment
{
    /// <summary>Layers elemental trails and rising particles behind and in front of the player sprite.</summary>
    [DefaultExecutionOrder(150)]
    [RequireComponent(typeof(EquipmentInventory))]
    public sealed class ElementalSpiritOrbit : MonoBehaviour
    {
        private const int ArcCount = 2;
        private const int MoteCount = 42;
        private const int AccentCount = 12;
        private const float FullTurn = 2f * Mathf.PI;
        private const float MoteSpacing = 2.3999632f;

        private readonly SpriteRenderer[] leads = new SpriteRenderer[ArcCount];
        private readonly SpriteRenderer[] glows = new SpriteRenderer[ArcCount];
        private readonly SpriteRenderer[] accents = new SpriteRenderer[AccentCount];
        private readonly TrailMesh[] frontTrails = new TrailMesh[ArcCount];
        private readonly TrailMesh[] backTrails = new TrailMesh[ArcCount];
        private readonly SpriteRenderer[] motes = new SpriteRenderer[MoteCount];
        private EquipmentInventory inventory;
        private PlayerHealth health;
        private PlayerMovement movement;
        private SpriteRenderer playerSprite;
        private GameObject visuals;
        private SpiritAscension ascension;
        private Material trailMaterial;
        private EquipmentData equipped;
        private Palette palette, trailPalette;
        private float angle, elapsed;

        private readonly struct Palette
        {
            public readonly Color Core, Wake, Edge;
            public readonly float Speed, Rise, Scatter, Flutter;
            public readonly SpiritParticleArt.Shape Shape;

            public Palette(Color core, Color wake, Color edge, float speed, float rise,
                float scatter, float flutter, SpiritParticleArt.Shape shape)
            {
                Core = core;
                Wake = wake;
                Edge = edge;
                Speed = speed;
                Rise = rise;
                Scatter = scatter;
                Flutter = flutter;
                Shape = shape;
            }
        }

        private void Awake()
        {
            inventory = GetComponent<EquipmentInventory>();
            health = GetComponent<PlayerHealth>();
            movement = GetComponent<PlayerMovement>();
            playerSprite = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            inventory.EquipmentChanged += OnEquipmentChanged;
            RefreshEquippedSpirit();
        }

        private void Start() => RefreshEquippedSpirit();

        private void OnDisable()
        {
            if (inventory != null)
                inventory.EquipmentChanged -= OnEquipmentChanged;
            if (visuals != null)
                visuals.SetActive(false);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < ArcCount; i++)
            {
                frontTrails[i]?.Release();
                backTrails[i]?.Release();
            }
            if (trailMaterial != null)
                Destroy(trailMaterial);
        }

        private void OnEquipmentChanged(EquipmentData _) => RefreshEquippedSpirit();

        private void RefreshEquippedSpirit()
        {
            EquipmentData spirit = inventory.GetEquipped(EquipmentSlot.Spirit);
            if (spirit == null || spirit.Element == SpiritElement.None)
            {
                equipped = null;
                if (visuals != null)
                    visuals.SetActive(false);
                return;
            }

            if (visuals == null)
                CreateVisuals();
            if (equipped != spirit)
            {
                equipped = spirit;
                palette = AppearanceFor(spirit.Element);
                // SpriteRenderer handles the project color space. The mesh uses raw vertex colors.
                trailPalette = QualitySettings.activeColorSpace == ColorSpace.Linear
                    ? new Palette(palette.Core.linear, palette.Wake.linear, palette.Edge.linear,
                        palette.Speed, palette.Rise, palette.Scatter, palette.Flutter, palette.Shape)
                    : palette;
                Sprite grain = SpiritParticleArt.Get(SpiritParticleArt.Shape.Grain);
                Sprite elemental = SpiritParticleArt.Get(palette.Shape);
                foreach (SpriteRenderer lead in leads)
                    lead.sprite = elemental;
                for (int i = 0; i < motes.Length; i++)
                    motes[i].sprite = i % 3 == 0 ? elemental : grain;
                Sprite accent = SpiritParticleArt.Get(AccentFor(spirit.Element));
                for (int i = 0; i < accents.Length; i++)
                    accents[i].sprite = spirit.Element == SpiritElement.Nature && i % 3 != 0 ? elemental : accent;
                ascension.SetElement(spirit.Element, elemental, accent, palette.Core, palette.Wake, palette.Edge);
            }
            visuals.SetActive(true);
        }

        private void LateUpdate()
        {
            if (equipped == null)
                return;

            bool alive = health == null || health.IsAlive;
            if (visuals.activeSelf != alive)
                visuals.SetActive(alive);
            if (!alive)
                return;

            elapsed += Time.deltaTime;
            angle = Mathf.Repeat(angle + Time.deltaTime * palette.Speed, FullTurn);
            SpriteRenderer reference = movement != null && movement.VisualRenderer != null
                ? movement.VisualRenderer : playerSprite;
            int layer = reference != null ? reference.sortingLayerID : 0;
            int bodyOrder = reference != null ? reference.sortingOrder : 10;
            DrawArcs(layer, bodyOrder);
            DrawMotes(layer, bodyOrder);
            DrawAccents(layer, bodyOrder);
            ascension.Draw(elapsed, angle, layer, bodyOrder);
        }

        private void DrawArcs(int layer, int bodyOrder)
        {
            for (int arc = 0; arc < ArcCount; arc++)
            {
                float phase = angle + ArcOffset(arc);
                float pulse = 0.84f + Mathf.Sin(elapsed * palette.Flutter + arc * 2.2f) * 0.16f;
                Vector2 lead = Orbit(phase, arc, elapsed);
                Vector2 tangent = OrbitTangent(phase, arc);
                float heading = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg;
                int order = DepthOrder(bodyOrder, phase);

                Draw(glows[arc], lead, new Vector2(0.62f, 0.39f) * (arc == 0 ? pulse : pulse * 0.8f),
                    heading, Tint(palette.Wake, 0.74f * pulse), layer, order);
                float size = (arc == 0 ? 0.28f : 0.21f) * (0.75f + pulse * 0.25f);
                float rotation = equipped.Element == SpiritElement.Fire ? tangent.normalized.y * 28f : heading - 65f;
                Draw(leads[arc], lead, new Vector2(size, size), rotation,
                    Tint(palette.Core, 1f), layer, order + 1);

                DrawTrail(arc, phase, pulse, layer, bodyOrder);
            }
        }

        private void DrawTrail(int arc, float phase, float pulse, int layer, int bodyOrder)
        {
            float span = equipped.Element switch
            {
                SpiritElement.Fire => 2.91f,
                SpiritElement.Ice => 2.59f,
                SpiritElement.Lightning => 2.74f,
                SpiritElement.Nature => 3.02f,
                _ => 3.10f
            };
            if (arc == 1)
                span -= 0.31f;
            // Each span is shorter than half a turn, so it can cross the depth boundary only once.
            float splitAge = Mathf.Clamp01(Mathf.Repeat(phase, Mathf.PI) / span);
            bool leadInBack = Mathf.Repeat(phase, FullTurn) < Mathf.PI;
            TrailMesh nearLead = leadInBack ? backTrails[arc] : frontTrails[arc];
            TrailMesh nearTail = leadInBack ? frontTrails[arc] : backTrails[arc];

            nearLead.Draw(arc, phase, span, 0f, splitAge, elapsed, pulse, trailPalette, equipped.Element, layer,
                bodyOrder + (leadInBack ? -4 : 1));
            nearTail.Draw(arc, phase, span, splitAge, 1f, elapsed, pulse, trailPalette, equipped.Element, layer,
                bodyOrder + (leadInBack ? 1 : -4));
        }

        private void DrawMotes(int layer, int bodyOrder)
        {
            for (int i = 0; i < motes.Length; i++)
            {
                int arc = i % ArcCount;
                float seed = i * MoteSpacing;
                float life = 0.55f + (i % 7) * 0.10f;
                float age = Mathf.Repeat(elapsed / life + i * 0.618034f, 1f);
                float offset = i % 7 == 0 ? 2.55f : 0f;
                float phase = angle + ArcOffset(arc) - age * life * palette.Speed * 0.78f - offset;
                phase += Mathf.Sin(seed) * 0.36f;
                Vector2 position = Orbit(phase, arc, elapsed - age * life);
                float spread = Mathf.Sin(seed) * palette.Scatter;
                float lift = palette.Rise * (0.55f + 0.45f * Mathf.Cos(seed));
                position.x += age * spread + Mathf.Sin(elapsed * 6.4f + seed) * 0.027f * age;
                position.y += age * lift + Mathf.Sin(seed * 0.5f) * 0.12f;
                float opacity = Mathf.SmoothStep(0f, 1f, Mathf.Min(age * 7.5f, (1f - age) * 2.1f));
                float twinkle = 0.78f + Mathf.Sin(elapsed * palette.Flutter + seed) * 0.22f;
                float size = ((i % 3 == 0 ? 0.145f : 0.069f) + (i % 4) * 0.010f) *
                    (1f - age * 0.40f) * (0.84f + twinkle * 0.16f);
                Color color = Color.Lerp(palette.Core, palette.Wake, 0.20f + age * 0.68f);
                Draw(motes[i], position, new Vector2(size, size), seed * Mathf.Rad2Deg + elapsed * 29f,
                    Tint(color, opacity * twinkle), layer, DepthOrder(bodyOrder, phase) + 1);
            }
        }

        private void DrawAccents(int layer, int bodyOrder)
        {
            for (int i = 0; i < accents.Length; i++)
            {
                int arc = i % ArcCount;
                float seed = (i + 1) * MoteSpacing;
                float age = Mathf.Repeat(elapsed * (0.61f + (i % 4) * 0.13f) + seed, 1f);
                float phase = angle + ArcOffset(arc) - 0.10f - (i / ArcCount) * 0.47f - age * 0.44f;
                Vector2 tangent = OrbitTangent(phase, arc).normalized;
                Vector2 normal = new Vector2(-tangent.y, tangent.x);
                float side = i % 4 < 2 ? 1f : -1f;
                Vector2 point = Orbit(phase, arc, elapsed) + normal * side * (0.06f + age * 0.12f);
                float fade = Mathf.Sin(age * Mathf.PI);
                float rotation = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg;
                Color color = Color.Lerp(palette.Core, palette.Wake, age * 0.62f);
                float size = (0.19f + (i % 4) * 0.041f) * (0.85f + 0.28f * fade);
                Vector2 scale;
                switch (equipped.Element)
                {
                    case SpiritElement.Fire:
                        point.y += age * 0.25f;
                        rotation = Mathf.Sin(seed + elapsed * 8f) * 33f + tangent.y * 24f;
                        scale = new Vector2(size * 0.86f, size * 1.29f);
                        break;
                    case SpiritElement.Ice:
                        point.y -= age * 0.14f;
                        rotation = seed * Mathf.Rad2Deg + elapsed * 32f;
                        scale = Vector2.one * size;
                        break;
                    case SpiritElement.Lightning:
                        rotation += side * (16f + Mathf.Sin(seed) * 28f);
                        fade *= 0.37f + 0.63f * Mathf.Pow(0.5f + Mathf.Sin(seed + elapsed * 31f) * 0.5f, 2f);
                        scale = new Vector2(size * 1.74f, size * 1.37f);
                        break;
                    case SpiritElement.Nature:
                        rotation += 90f + side * (25f + Mathf.Sin(seed + elapsed * 3f) * 40f);
                        if (i % 3 == 0)
                            color = Color.Lerp(new Color(1f, 0.95f, 0.64f), new Color(1f, 0.66f, 0.32f), age);
                        scale = new Vector2(size * (0.78f + Mathf.Sin(seed + elapsed * 4f) * 0.21f), size * 1.12f);
                        break;
                    default:
                        rotation += side * (22f + elapsed * 38f);
                        point += normal * Mathf.Sin(seed + elapsed * 4f) * 0.12f;
                        scale = Vector2.one * size;
                        break;
                }
                Draw(accents[i], point, scale, rotation, Tint(color, fade * 0.95f),
                    layer, DepthOrder(bodyOrder, phase) + 1);
            }
        }

        private void CreateVisuals()
        {
            visuals = new GameObject("LinhTheOrbit");
            visuals.transform.SetParent(transform, false);
            trailMaterial = new Material(Shader.Find("Sprites/Default"))
            {
                name = "Linh Thể Trail",
                hideFlags = HideFlags.HideAndDontSave,
                mainTexture = Texture2D.whiteTexture
            };
            for (int i = 0; i < ArcCount; i++)
            {
                backTrails[i] = new TrailMesh(visuals.transform, "BackTrail" + i, trailMaterial);
                frontTrails[i] = new TrailMesh(visuals.transform, "FrontTrail" + i, trailMaterial);
                glows[i] = CreatePart("Glow" + i, RuntimeSpriteFactory.SoftGlowSprite);
                leads[i] = CreatePart("LeadSpark" + i, null);
            }

            for (int i = 0; i < motes.Length; i++)
                motes[i] = CreatePart("Mote" + i, null);
            for (int i = 0; i < accents.Length; i++)
                accents[i] = CreatePart("Accent" + i, null);
            ascension = new SpiritAscension(visuals.transform, playerSprite != null ? playerSprite.sharedMaterial : null);
        }

        private SpriteRenderer CreatePart(string partName, Sprite sprite)
        {
            var part = new GameObject(partName);
            part.transform.SetParent(visuals.transform, false);
            SpriteRenderer renderer = part.AddComponent<SpriteRenderer>();
            if (playerSprite != null)
                renderer.sharedMaterial = playerSprite.sharedMaterial;
            renderer.sprite = sprite;
            return renderer;
        }

        private static float ArcRadius(int arc) => arc == 0 ? 1.38f : 1.22f;
        private static float ArcOffset(int arc) => arc == 0 ? 0f : Mathf.PI + 0.44f;
        private static float ArcTilt(int arc) => arc == 0 ? 0.36f : -0.39f;
        private static float ArcDepth(int arc) => arc == 0 ? 0.65f : 0.68f;

        private static Vector2 Orbit(float phase, int arc, float time)
        {
            float sway = Mathf.Sin(time * 3.2f + arc * 1.6f) * 0.050f;
            float x = Mathf.Cos(phase);
            return new Vector2(x * ArcRadius(arc),
                -0.08f + arc * 0.14f + Mathf.Sin(phase) * ArcDepth(arc) + x * ArcTilt(arc) + sway);
        }

        private static Vector2 OrbitTangent(float phase, int arc)
        {
            float sin = Mathf.Sin(phase);
            return new Vector2(-sin * ArcRadius(arc), Mathf.Cos(phase) * ArcDepth(arc) - sin * ArcTilt(arc));
        }

        private static int DepthOrder(int bodyOrder, float phase) => bodyOrder + (Mathf.Sin(phase) >= 0f ? -3 : 1);

        private static void Draw(SpriteRenderer renderer, Vector2 position, Vector2 size, float rotation,
            Color color, int layer, int order)
        {
            Transform part = renderer.transform;
            part.localPosition = position;
            part.localScale = new Vector3(size.x, size.y, 1f);
            part.localRotation = Quaternion.Euler(0f, 0f, rotation);
            renderer.sortingLayerID = layer;
            renderer.sortingOrder = order;
            renderer.color = color;
        }

        private static Color Tint(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        private static SpiritParticleArt.Shape AccentFor(SpiritElement element) => element switch
        {
            SpiritElement.Fire => SpiritParticleArt.Shape.Flame,
            SpiritElement.Ice => SpiritParticleArt.Shape.FrostCrystal,
            SpiritElement.Lightning => SpiritParticleArt.Shape.Fork,
            SpiritElement.Nature => SpiritParticleArt.Shape.Blossom,
            _ => SpiritParticleArt.Shape.Crescent
        };

        private sealed class TrailMesh
        {
            private const int Segments = 36;
            private const int Columns = 7;
            private static readonly int[] Triangles = CreateTriangles();
            private readonly Vector3[] vertices = new Vector3[(Segments + 1) * Columns];
            private readonly Color32[] colors = new Color32[(Segments + 1) * Columns];
            private readonly Mesh mesh;
            private readonly MeshRenderer renderer;

            public TrailMesh(Transform parent, string name, Material material)
            {
                var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(parent, false);
                mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic();
                mesh.vertices = vertices;
                mesh.triangles = Triangles;
                part.GetComponent<MeshFilter>().sharedMesh = mesh;
                renderer = part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.enabled = false;
            }

            public void Draw(int arc, float phase, float span, float start, float end, float time, float pulse,
                Palette palette, SpiritElement element, int layer, int order)
            {
                renderer.enabled = end - start > 0.0001f;
                if (!renderer.enabled)
                    return;

                Color mantle = Color.Lerp(palette.Edge, palette.Wake, 0.16f);
                float sheenPhase = time * 0.63f + arc * 0.34f;
                for (int row = 0; row <= Segments; row++)
                {
                    float age = Mathf.Lerp(start, end, row / (float)Segments);
                    float sample = phase - span * age;
                    Vector2 center = Orbit(sample, arc, time);
                    Vector2 tangent = OrbitTangent(sample, arc).normalized;
                    Vector2 normal = new Vector2(-tangent.y, tangent.x);
                    float intensity = Mathf.Pow(1f - age, 1.10f) * (0.72f + pulse * 0.28f);
                    float wave = Mathf.Sin(sample * 13f - time * palette.Flutter);
                    float width = Mathf.Lerp(0.27f, 0.035f, age) * (arc == 0 ? 1f : 0.72f);
                    float brightness = arc == 0 ? intensity : intensity * 0.80f;
                    Color core = Color.Lerp(palette.Core, palette.Wake, age);
                    Color outer = palette.Wake;
                    float middle = 0.68f;
                    switch (element)
                    {
                        case SpiritElement.Fire:
                            width *= 1.06f + 0.37f * wave;
                            center.y += (0.062f + wave * 0.051f) * Mathf.Sin(age * Mathf.PI);
                            middle = 0.48f;
                            break;
                        case SpiritElement.Ice:
                            float frost = Mathf.Abs(Mathf.Sin(sample * 15f - time * 3.2f));
                            width *= 0.73f + frost * 0.28f;
                            brightness *= 0.62f + frost * 0.38f;
                            break;
                        case SpiritElement.Lightning:
                            float strike = Mathf.Repeat(sample * 5.2f + Mathf.Floor(time * 15f) * 0.37f, 1f);
                            float tooth = 1f - 4f * Mathf.Abs(strike - 0.5f);
                            center += normal * tooth * 0.085f * Mathf.Sin(age * Mathf.PI);
                            width *= 0.63f + Mathf.Abs(tooth) * 0.33f;
                            middle = 0.44f;
                            break;
                        case SpiritElement.Nature:
                            width *= 0.73f + wave * 0.21f;
                            center += normal * wave * 0.037f * Mathf.Sin(age * Mathf.PI);
                            outer = Color.Lerp(palette.Wake, palette.Core, 0.35f + wave * 0.25f);
                            middle = 0.54f;
                            break;
                        default:
                            width *= 1.16f + wave * 0.31f;
                            outer = Color.Lerp(palette.Wake, palette.Edge, 0.34f - wave * 0.26f);
                            break;
                    }
                    float passingLight = 0.5f + 0.5f * Mathf.Cos((age - sheenPhase) * FullTurn);
                    float sheen = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 1f, passingLight));
                    Color crest = Color.Lerp(core, Color.white, sheen * 0.76f);
                    int index = row * Columns;

                    vertices[index] = center - normal * width * 0.61f;
                    vertices[index + 1] = center - normal * width * 0.34f;
                    vertices[index + 2] = center - normal * width * 0.08f;
                    vertices[index + 3] = center + normal * width * 0.10f;
                    vertices[index + 4] = center + normal * width * 0.27f;
                    vertices[index + 5] = center + normal * width * 0.42f;
                    vertices[index + 6] = center + normal * width * 0.63f;
                    colors[index] = Tint(mantle, 0f);
                    colors[index + 1] = Tint(mantle, brightness * 0.96f);
                    colors[index + 2] = Tint(crest, brightness);
                    colors[index + 3] = Tint(mantle, brightness * middle);
                    colors[index + 4] = Tint(Color.Lerp(core, outer, 0.36f), brightness * 0.88f);
                    colors[index + 5] = Tint(outer, brightness * 0.52f);
                    colors[index + 6] = Tint(outer, 0f);
                }

                mesh.vertices = vertices;
                mesh.colors32 = colors;
                mesh.RecalculateBounds();
                renderer.sortingLayerID = layer;
                renderer.sortingOrder = order;
            }

            public void Release() => Object.Destroy(mesh);

            private static int[] CreateTriangles()
            {
                var triangles = new int[Segments * (Columns - 1) * 6];
                int index = 0;
                for (int row = 0; row < Segments; row++)
                {
                    for (int column = 0; column < Columns - 1; column++)
                    {
                        int vertex = row * Columns + column;
                        triangles[index++] = vertex;
                        triangles[index++] = vertex + Columns;
                        triangles[index++] = vertex + 1;
                        triangles[index++] = vertex + 1;
                        triangles[index++] = vertex + Columns;
                        triangles[index++] = vertex + Columns + 1;
                    }
                }
                return triangles;
            }
        }

        private static Palette AppearanceFor(SpiritElement element) => element switch
        {
            SpiritElement.Fire => new Palette(new Color(1f, 0.90f, 0.49f), new Color(1f, 0.31f, 0.035f),
                new Color(0.53f, 0.038f, 0.018f), 2.58f, 0.57f, 0.30f, 17f, SpiritParticleArt.Shape.Ember),
            SpiritElement.Ice => new Palette(new Color(0.80f, 0.99f, 1f), new Color(0.24f, 0.83f, 1f),
                new Color(0.10f, 0.43f, 0.93f), 1.82f, -0.12f, 0.21f, 6f, SpiritParticleArt.Shape.Shard),
            SpiritElement.Lightning => new Palette(new Color(1f, 0.98f, 0.74f), new Color(1f, 0.75f, 0.075f),
                new Color(0.40f, 0.21f, 0.62f), 3.16f, 0.33f, 0.41f, 28f, SpiritParticleArt.Shape.Bolt),
            SpiritElement.Nature => new Palette(new Color(0.89f, 1f, 0.54f), new Color(0.44f, 0.92f, 0.21f),
                new Color(0.12f, 0.56f, 0.25f), 1.95f, 0.38f, 0.36f, 8f, SpiritParticleArt.Shape.Leaf),
            _ => new Palette(new Color(1f, 0.81f, 1f), new Color(0.77f, 0.46f, 1f),
                new Color(0.48f, 0.16f, 0.92f), 2.10f, 0.24f, 0.19f, 12f, SpiritParticleArt.Shape.Star)
        };
    }
}
