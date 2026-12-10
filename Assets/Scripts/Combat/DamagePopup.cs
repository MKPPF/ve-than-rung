using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TopDownGame.Combat
{
    /// <summary>Reuses damage labels in their gameplay scene while preserving each template's styling.</summary>
    public sealed class DamagePopup : MonoBehaviour
    {
        private const int MaxRetainedPerTemplate = 32;
        private static readonly Dictionary<Scene, ScenePool> pools = new Dictionary<Scene, ScenePool>();

        [SerializeField] private TMP_Text label;
        [SerializeField, Min(0.1f)] private float lifetime = 0.7f;
        [SerializeField] private float riseSpeed = 1.2f;

        private Stack<DamagePopup> inactivePopups;
        private float remainingLifetime;

        private void Awake()
        {
            if (label == null)
            {
                label = GetComponent<TMP_Text>();
            }

            remainingLifetime = lifetime;
        }

        private void Update()
        {
            transform.position += Vector3.up * (riseSpeed * Time.deltaTime);
            remainingLifetime -= Time.deltaTime;

            if (label != null)
            {
                Color color = label.color;
                color.a = Mathf.Clamp01(remainingLifetime / lifetime);
                label.color = color;
            }

            if (remainingLifetime <= 0f)
            {
                if (inactivePopups == null || inactivePopups.Count >= MaxRetainedPerTemplate)
                {
                    Destroy(gameObject);
                    return;
                }

                gameObject.SetActive(false);
                inactivePopups.Push(this);
            }
        }

        public void Initialize(float amount, bool critical)
        {
            if (label == null)
            {
                label = GetComponent<TMP_Text>();
            }

            if (label != null)
            {
                label.text = Mathf.CeilToInt(amount).ToString();
                label.color = critical ? new Color(1f, 0.75f, 0.1f) : Color.white;
                label.fontSize = critical ? 5f : 4f;
            }
        }

        public static void Spawn(Vector3 position, float amount, bool critical, DamagePopup prefab)
        {
            if (prefab == null)
            {
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (!pools.TryGetValue(scene, out ScenePool pool) || pool.Root == null)
            {
                pool = new ScenePool();
                pools[scene] = pool;
            }

            DamagePopup popup = pool.Acquire(prefab, position);
            popup.remainingLifetime = popup.lifetime;
            popup.Initialize(amount, critical);
            popup.gameObject.SetActive(true);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetScenePools()
        {
            pools.Clear();
            SceneManager.sceneUnloaded -= RemoveScenePool;
            SceneManager.sceneUnloaded += RemoveScenePool;
        }

        private static void RemoveScenePool(Scene scene) => pools.Remove(scene);

        private sealed class ScenePool
        {
            private readonly Dictionary<DamagePopup, Stack<DamagePopup>> templates =
                new Dictionary<DamagePopup, Stack<DamagePopup>>();

            public Transform Root { get; } = new GameObject("DamagePopupPool").transform;

            public DamagePopup Acquire(DamagePopup prefab, Vector3 position)
            {
                if (!templates.TryGetValue(prefab, out Stack<DamagePopup> recycled))
                {
                    recycled = new Stack<DamagePopup>();
                    templates.Add(prefab, recycled);
                }

                while (recycled.Count > 0)
                {
                    DamagePopup candidate = recycled.Pop();
                    if (candidate == null) continue;
                    candidate.transform.SetPositionAndRotation(position, Quaternion.identity);
                    return candidate;
                }

                DamagePopup popup = Object.Instantiate(prefab, position, Quaternion.identity, Root);
                popup.inactivePopups = recycled;
                return popup;
            }
        }
    }
}
