using TMPro;
using TopDownGame.Core;
using TopDownGame.UI;
using UnityEngine;

namespace TopDownGame.Maps
{
    /// <summary>Keeps shopkeepers active and delivers short nearby calls without intercepting world input.</summary>
    [DisallowMultipleComponent]
    public sealed class LobbyMerchantActivity : MonoBehaviour
    {
        [Header("Merchant artwork")]
        [SerializeField] private SpriteRenderer merchantVisual;
        [SerializeField] private Sprite[] actionFrames;
        [SerializeField] private Transform forgeImpact;

        [Header("Nearby calls")]
        [SerializeField] private Vector2 bubbleOffset = new Vector2(0f, 1.85f);
        [SerializeField, Min(0f)] private float firstCallDelay = 0.5f;
        [SerializeField, Min(1f)] private float callRadius = 3.8f;
        [SerializeField] private Color accent = Color.white;
        [SerializeField] private string[] calls;

        private const float CallDuration = 3.4f;
        private const float CallInterval = 8.5f;
        private const float CallFade = 0.18f;
        private const float ForgeCycle = 5.6f;
        private const float FirstContact = 1.37f;
        private const float SecondContact = 2.49f;
        private const float ContactHold = 0.17f;
        private const float SparkGravity = 6f;
        private const int SparkCount = 13;

        private Transform player;
        private GameObject propsRoot;
        private CanvasGroup bubble;
        private TMP_Text bubbleLabel;
        private float animationTime;
        private float callTime;
        private float sparkAge = 1f;
        private int lastStrike = -2;
        private int callIndex;
        private bool nearby;

        private SpriteRenderer[] sparks;
        private SpriteRenderer contactFlash;

        public bool IsSpeaking => bubble != null && bubble.alpha > 0f;
        public float AnimationTime => animationTime;
        public bool HasActionFrames => merchantVisual != null && actionFrames != null &&
            actionFrames.Length == 4 && System.Array.TrueForAll(actionFrames, frame => frame != null);

        private void Awake()
        {
            if (forgeImpact != null)
            {
                propsRoot = new GameObject("ForgeSparks");
                propsRoot.transform.SetParent(forgeImpact, false);
                contactFlash = CreateSprite(propsRoot.transform, "ForgeContactFlash", RuntimeSpriteFactory.SoftGlowSprite, 13);
                contactFlash.enabled = false;
                sparks = new SpriteRenderer[SparkCount];
                for (int i = 0; i < sparks.Length; i++)
                {
                    sparks[i] = CreateSprite(propsRoot.transform, "ForgeSpark", RuntimeSpriteFactory.CircleSprite, 14);
                    sparks[i].enabled = false;
                }
            }
            if (calls != null && calls.Length > 0) CreateBubble();
        }

        private void OnEnable()
        {
            if (propsRoot != null) propsRoot.SetActive(true);
        }

        private void OnDisable()
        {
            sparkAge = 1f;
            lastStrike = -2;
            if (propsRoot != null)
            {
                AnimateSparks();
                propsRoot.SetActive(false);
            }
            if (bubble != null) bubble.alpha = 0f;
            animationTime = 0f;
            ShowFrame(0);
            nearby = false;
        }

        private void OnDestroy()
        {
            if (propsRoot != null) Destroy(propsRoot);
            if (bubble != null) Destroy(bubble.gameObject);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            animationTime += dt;
            if (forgeImpact != null) AnimateSmith(dt);
            else AnimateShopkeeper();
            UpdateBubble(dt);
        }

        private void AnimateShopkeeper()
        {
            float phase = Mathf.Repeat(animationTime + 0.45f, 5.4f);
            int frame = phase < 1.28f ? 0 : phase < 1.50f ? 1 : phase < 2.20f ? 2 :
                phase < 2.85f ? 3 : phase < 3.05f ? 2 : phase < 3.25f ? 1 : 0;
            ShowFrame(frame);
        }

        private void AnimateSmith(float dt)
        {
            if (dt <= 0f) return;
            // Count crossed contact times so a slow frame still displays the impact and starts a full burst.
            int strike = Mathf.FloorToInt((animationTime - FirstContact) / ForgeCycle) +
                Mathf.FloorToInt((animationTime - SecondContact) / ForgeCycle);
            sparkAge = strike != lastStrike ? 0f : sparkAge + dt;
            lastStrike = strike;

            float phase = Mathf.Repeat(animationTime, ForgeCycle);
            float contact = phase >= FirstContact + 0.30f ? SecondContact : FirstContact;
            float fromContact = phase - contact;
            bool hasFourPoses = actionFrames != null && actionFrames.Length == 4;
            int frame = sparkAge < ContactHold ? (hasFourPoses ? 3 : 2) :
                fromContact >= -0.14f && fromContact < 0f && hasFourPoses ? 2 :
                fromContact >= -0.42f && fromContact < 0f ? 1 : 0;
            ShowFrame(frame);
            AnimateSparks();
        }

        private void ShowFrame(int frame)
        {
            if (merchantVisual == null || actionFrames == null || frame >= actionFrames.Length) return;
            if (merchantVisual.sprite != actionFrames[frame]) merchantVisual.sprite = actionFrames[frame];
        }

        private void AnimateSparks()
        {
            contactFlash.enabled = sparkAge < 0.10f;
            if (contactFlash.enabled)
            {
                float flare = 1f - sparkAge / 0.10f;
                contactFlash.transform.localScale = new Vector3(0.28f, 0.23f, 1f);
                contactFlash.color = new Color(1f, 0.73f, 0.25f, 0.85f * flare);
            }

            for (int i = 0; i < sparks.Length; i++)
            {
                SpriteRenderer spark = sparks[i];
                float lifetime = 0.21f + (i % 5) * 0.044f;
                spark.enabled = sparkAge < lifetime;
                if (!spark.enabled) continue;

                // Interleave several speeds through the fan so the trails do not travel as a solid sheet.
                float angle = Mathf.Lerp(0.19f, 2.77f, (i * 5 % SparkCount) / (float)(SparkCount - 1));
                float speed = 1.75f + (i % 4) * 0.47f;
                Vector2 launch = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                Vector2 travel = launch * sparkAge;
                travel.y -= 0.5f * SparkGravity * sparkAge * sparkAge;
                Vector2 velocity = launch - Vector2.up * (SparkGravity * sparkAge);
                float strength = 1f - sparkAge / lifetime;
                Transform effect = spark.transform;
                effect.localPosition = travel;
                effect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
                effect.localScale = new Vector3(0.055f + velocity.magnitude * 0.033f, 0.014f, 1f) * Mathf.Lerp(0.38f, 1f, strength);
                spark.color = new Color(1f, Mathf.Lerp(0.32f, 0.94f, strength), Mathf.Lerp(0.05f, 0.58f, strength), strength);
            }
        }

        private void CreateBubble()
        {
            const int width = 326;
            const int height = 59;
            var bubbleObject = new GameObject("MerchantSpeech", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            RectTransform rect = bubbleObject.GetComponent<RectTransform>();
            rect.SetParent(transform, false);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(width, height);
            // Give the signs for Lisa's shelves and wheel room below her speech.
            Vector3 signClearance = forgeImpact == null ? Vector3.up * 0.55f : Vector3.zero;
            rect.position = transform.position + (Vector3)bubbleOffset + signClearance;
            rect.localScale = Vector3.one * (0.01f / transform.lossyScale.x);
            Canvas canvas = bubbleObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 30;

            bubble = bubbleObject.GetComponent<CanvasGroup>();
            bubble.blocksRaycasts = false;
            bubble.interactable = false;
            bubble.alpha = 0f;
            Color fill = new Color(0.065f, 0.074f, 0.09f, 0.96f);
            float tailX = width / 2f - bubbleOffset.x * 100f;
            PlaceBubbleTail(FantasyEquipmentUI.Box(rect, "Tail", 0, 0, 16, 16, accent).rectTransform,
                tailX, height);
            PlaceBubbleTail(FantasyEquipmentUI.Box(rect, "TailInset", 0, 0, 12, 12, fill).rectTransform,
                tailX, height - 1f);
            Transform frame = FantasyEquipmentUI.Frame(rect, "CallCard", 0f, 0f, width, height, fill);
            frame.Find("Brass").GetComponent<UnityEngine.UI.Image>().color = accent;
            bubbleLabel = FantasyEquipmentUI.Text(frame, "Call", calls[0], 13f, 4f, width - 26f,
                height - 8f, 23f, FantasyEquipmentUI.TextColor, TextAlignmentOptions.Center);
        }

        private static void PlaceBubbleTail(RectTransform tail, float x, float y)
        {
            tail.pivot = new Vector2(0.5f, 0.5f);
            tail.anchoredPosition = new Vector2(x, -y);
            tail.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        private void UpdateBubble(float dt)
        {
            if (bubble == null) return;
            if (player == null) player = GameObject.FindWithTag("Player")?.transform;
            if (player == null || GameplayState.IsInputBlocked || Time.timeScale <= 0f ||
                ((Vector2)(player.position - transform.position)).sqrMagnitude > callRadius * callRadius)
            {
                if (nearby && callTime >= 0f) callIndex = (callIndex + 1) % calls.Length;
                nearby = false;
                bubble.alpha = 0f;
                return;
            }
            if (!nearby)
            {
                nearby = true;
                callTime = -firstCallDelay;
                bubbleLabel.text = calls[callIndex];
            }
            callTime += dt;
            if (callTime >= CallInterval)
            {
                callTime -= CallInterval;
                callIndex = (callIndex + 1) % calls.Length;
                bubbleLabel.text = calls[callIndex];
            }
            bubble.alpha = Mathf.Clamp01(Mathf.Min(callTime, CallDuration - callTime) / CallFade);
        }

        private static SpriteRenderer CreateSprite(Transform parent, string name, Sprite sprite, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.sortingOrder = order;
            renderer.sprite = sprite;
            return renderer;
        }
    }
}
