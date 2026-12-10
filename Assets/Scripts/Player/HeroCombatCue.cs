using UnityEngine;
using UnityEngine.SceneManagement;

namespace TopDownGame.Player
{
    /// <summary>Draws the committed hit geometry and short impact accents in the fight's scene.</summary>
    internal sealed class HeroCombatCue : MonoBehaviour
    {
        internal static readonly Color Forest = new Color(0.47f, 0.95f, 0.75f);
        internal static readonly Color Bronze = new Color(1f, 0.74f, 0.33f);
        internal static readonly Color Jade = new Color(0.52f, 0.96f, 0.57f);
        internal static readonly Color Ember = new Color(1f, 0.49f, 0.25f);
        private static Material lineMaterial;

        private LineRenderer line;
        private float elapsed, duration, expansion;
        private Color color;
        private bool warning;

        internal static void Ring(GameObject owner, Vector2 center, float radius, Color color, float duration)
            => CreateArc(owner, center, Vector2.right, radius, 360f, color, duration, true, 0f);

        internal static void Sector(GameObject owner, Vector2 center, Vector2 facing, float radius, float arc,
            Color color, float duration)
            => CreateArc(owner, center, facing, radius, arc, color, duration, true, 0f);

        internal static void Burst(GameObject owner, Vector2 center, float radius, Color color, float duration = 0.24f)
            => CreateArc(owner, center, Vector2.right, radius, 360f, color, duration, false, 0.52f);

        internal static GameObject Guard(GameObject owner, Color color, float duration)
        {
            HeroCombatCue cue = CreateArc(owner, owner.transform.position, Vector2.right, 0.77f,
                360f, color, duration, false, 0f);
            cue.transform.SetParent(owner.transform, true);
            cue.line.sortingOrder = 6;
            cue.line.widthMultiplier = 0.05f;
            return cue.gameObject;
        }

        internal static void Sweep(GameObject owner, Vector2 center, Vector2 direction, float range, float arc,
            Color color, float duration = 0.20f)
            => CreateArc(owner, center, direction, range, arc, color, duration, false, 0.18f);

        internal static void Lane(GameObject owner, Vector2 origin, Vector2 direction, float length, float width,
            Color color, float duration)
        {
            Vector2 side = new Vector2(-direction.y, direction.x) * (width * 0.5f);
            Vector2 end = direction * length;
            HeroCombatCue cue = Create(owner, origin, color, duration, true, 0f);
            cue.line.positionCount = 4;
            cue.line.loop = true;
            cue.line.SetPosition(0, side);
            cue.line.SetPosition(1, end + side);
            cue.line.SetPosition(2, end - side);
            cue.line.SetPosition(3, -side);
        }

        private static HeroCombatCue CreateArc(GameObject owner, Vector2 center, Vector2 direction, float radius,
            float arc, Color color, float duration, bool warning, float expansion)
        {
            HeroCombatCue cue = Create(owner, center, color, duration, warning, expansion);
            bool circle = arc >= 359f;
            int count = circle ? 48 : 20;
            bool closeSector = warning && !circle;
            cue.line.positionCount = closeSector ? count + 1 : count;
            cue.line.loop = circle || closeSector;
            float heading = Mathf.Atan2(direction.y, direction.x);
            int intervals = circle ? count : count - 1;
            for (int i = 0; i < count; i++)
            {
                float angle = heading + (-arc * 0.5f + arc * i / intervals) * Mathf.Deg2Rad;
                cue.line.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
            }

            if (closeSector)
                cue.line.SetPosition(count, Vector3.zero);
            if (!circle && !warning)
                cue.line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.15f), new Keyframe(0.45f, 1f),
                    new Keyframe(1f, 0.08f));
            return cue;
        }

        private static HeroCombatCue Create(GameObject owner, Vector2 center, Color color, float duration,
            bool warning, float expansion)
        {
            GameObject host = new GameObject(warning ? "Hero Skill Footprint" : "Hero Impact Arc", typeof(LineRenderer));
            SceneManager.MoveGameObjectToScene(host, owner.scene);
            host.transform.position = center;
            HeroCombatCue cue = host.AddComponent<HeroCombatCue>();
            cue.warning = warning;
            cue.expansion = expansion;
            cue.color = color;
            cue.duration = Mathf.Max(0.03f, duration);
            cue.line = host.GetComponent<LineRenderer>();
            if (lineMaterial == null)
                lineMaterial = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };

            cue.line.sharedMaterial = lineMaterial;
            cue.line.useWorldSpace = false;
            cue.line.sortingOrder = warning ? 5 : 19;
            cue.line.widthMultiplier = warning ? 0.023f : 0.085f;
            cue.line.numCornerVertices = 2;
            cue.Present(0f);
            return cue;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            Present(Mathf.Clamp01(elapsed / duration));
            if (elapsed >= duration)
                Destroy(gameObject);
        }

        private void Present(float progress)
        {
            transform.localScale = Vector3.one * Mathf.Lerp(1f - expansion, 1f, Mathf.Sqrt(progress));
            Color tint = color;
            tint.a = warning ? Mathf.Lerp(0.24f, 0.50f, progress) * color.a :
                Mathf.Pow(1f - progress, 1.35f) * 0.88f;
            line.startColor = line.endColor = tint;
        }
    }
}
