using TopDownGame.Audio;
using TopDownGame.Core;
using TopDownGame.Enemies.Progression;
using TopDownGame.Equipment;
using TopDownGame.Player;
using TopDownGame.Save;
using UnityEngine;

namespace TopDownGame.Items
{
    /// <summary>
    /// Represents the complete reward from one defeated enemy as a visible
    /// world pickup. Rewards are granted only after the player walks over the
    /// drop, making hunting and collection part of the leveling loop.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class EnemyLootPickup : MonoBehaviour, IInteractable
    {
        [SerializeField, Min(0f)] private float attractionRadius = 2.2f;
        [SerializeField, Min(0f)] private float attractionSpeed = 5.5f;
        [SerializeField, Min(0.05f)] private float collectDistance = 0.45f;
        [SerializeField, Min(0f)] private float bobHeight = 0.1f;
        [SerializeField, Min(0f)] private float bobSpeed = 3.5f;

        private int experience;
        private int gold;
        private EquipmentData equipment;
        private Transform player;
        private SpriteRenderer icon;
        private SpriteRenderer groundGlow;
        private CircleCollider2D pickupArea;
        private bool collected;

        public int Experience => experience;
        public int Gold => gold;
        public EquipmentData Equipment => equipment;
        public bool IsCollected => collected;
        public bool CanInteract => !collected && !PlayerAutomationState.AutoPickupEnabled;
        public string InteractionPrompt => "E / Nhấp đúp: Nhặt " +
            (equipment != null ? equipment.DisplayName : "chiến lợi phẩm");

        public void Interact(PlayerInteraction collector)
        {
            if (!CanInteract || collector == null || pickupArea == null || !pickupArea.enabled) return;
            Rigidbody2D body = collector.GetComponent<Rigidbody2D>();
            Vector2 position = body != null ? body.position : (Vector2)collector.transform.position;
            if (Vector2.Distance(pickupArea.ClosestPoint(position), position) <= collector.InteractionRadius)
                Collect(collector.gameObject);
        }

        public static EnemyLootPickup Spawn(Vector3 position, int experience,
            int gold, EquipmentData equipment)
        {
            GameObject drop = new GameObject("EnemyLootPickup");
            drop.transform.position = position;
            CircleCollider2D trigger = drop.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.55f;
            EnemyLootPickup pickup = drop.AddComponent<EnemyLootPickup>();
            pickup.Initialize(experience, gold, equipment);
            return pickup;
        }

        private void Awake()
        {
            pickupArea = GetComponent<CircleCollider2D>();
            pickupArea.isTrigger = true;
        }

        public void Initialize(int experienceReward, int goldReward,
            EquipmentData equipmentReward)
        {
            experience = Mathf.Max(0, experienceReward);
            gold = Mathf.Max(0, goldReward);
            equipment = equipmentReward;
            collected = false;
            if (icon == null)
            {
                var glowObject = new GameObject("GroundGlow", typeof(SpriteRenderer));
                glowObject.transform.SetParent(transform, false);
                groundGlow = glowObject.GetComponent<SpriteRenderer>();
                groundGlow.sprite = RuntimeSpriteFactory.SoftGlowSprite;
                groundGlow.sortingOrder = 17;

                var iconObject = new GameObject("Icon", typeof(SpriteRenderer));
                iconObject.transform.SetParent(transform, false);
                icon = iconObject.GetComponent<SpriteRenderer>();
                icon.sortingOrder = 18;
            }

            Color accent = equipment != null ? equipment.RarityColor
                : gold > 0 ? new Color(1f, 0.78f, 0.23f) : new Color(0.49f, 1f, 0.73f);
            groundGlow.color = new Color(accent.r, accent.g, accent.b, 0.9f);
            groundGlow.transform.localScale = equipment != null
                ? new Vector3(1.18f, 0.68f, 1f)
                : new Vector3(0.82f, 0.48f, 1f);

            Sprite equipmentIcon = equipment != null ? equipment.Icon : null;
            icon.sprite = equipmentIcon != null ? equipmentIcon : RuntimeSpriteFactory.CircleSprite;
            icon.color = equipmentIcon != null ? Color.white : accent;
            float authoredSize = Mathf.Max(icon.sprite.bounds.size.x, icon.sprite.bounds.size.y);
            float targetWorldSize = equipment != null ? 0.9f : 0.42f;
            icon.transform.localScale = Vector3.one * (targetWorldSize / Mathf.Max(0.01f, authoredSize));
            icon.transform.localPosition = Vector3.up * 0.24f;
        }

        private void Update()
        {
            if (collected || icon == null) return;
            if (PlayerAutomationState.AutoPickupEnabled && player == null)
            {
                GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
                player = playerObject != null ? playerObject.transform : null;
            }

            if (player != null && PlayerAutomationState.AutoPickupEnabled &&
                PlayerAutomationState.CanCollect(player.gameObject))
            {
                float distance = Vector2.Distance(transform.position, player.position);
                if (distance <= collectDistance)
                {
                    Collect(player.gameObject);
                    return;
                }

                if (distance <= attractionRadius)
                {
                    transform.position = Vector3.MoveTowards(transform.position,
                        player.position, attractionSpeed * Time.deltaTime);
                }
            }

            float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            icon.transform.localPosition = Vector3.up * (0.24f + bob);
        }

        private void OnTriggerEnter2D(Collider2D other) => TryAutoCollect(other);
        private void OnTriggerStay2D(Collider2D other) => TryAutoCollect(other);

        private void TryAutoCollect(Collider2D other)
        {
            if (PlayerAutomationState.AutoPickupEnabled && other.CompareTag("Player"))
            {
                Collect(other.gameObject);
            }
        }

        public void Collect(GameObject collector)
        {
            if (collected || !PlayerAutomationState.CanCollect(collector))
            {
                return;
            }

            PlayerStats stats = collector.GetComponent<PlayerStats>();
            if (stats == null) return;
            collected = true;
            stats.AddGold(gold);
            stats.AddExperience(experience);

            EquipmentData collectedEquipment = null;
            EquipmentData salvagedEquipment = null;
            int hunterEssence = 0;
            GameProgressManager progress = GameProgressManager.Instance;
            if (equipment != null)
            {
                if (progress != null && progress.HasItem(equipment.ItemId))
                {
                    salvagedEquipment = equipment;
                    hunterEssence = equipment.DuplicateEssenceValue;
                    progress.AddHunterEssence(hunterEssence);
                }
                else
                {
                    collectedEquipment = equipment;
                    progress?.AddUniqueItem(equipment.ItemId);
                }
            }

            if (equipment != null)
                GameAudioManager.PlayCue("Pickup_Equipment", transform.position);
            else if (gold > 0 || experience > 0)
                GameAudioManager.PlayCue("Pickup_Gold", transform.position);

            HuntRewardEvents.PublishReward(new HuntRewardNotice(experience, gold,
                collectedEquipment, transform.position, hunterEssence,
                salvagedEquipment));
            progress?.CaptureActivePlayer();
            Destroy(gameObject);
        }
    }
}
