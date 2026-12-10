using TopDownGame.Audio;
using TopDownGame.Core;
using TopDownGame.Player;
using TopDownGame.Save;
using TopDownGame.UI;
using UnityEngine;

namespace TopDownGame.Items
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class ItemPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private ItemData item;
        private bool collected;
        public bool CanInteract => !collected && item != null && !PlayerAutomationState.AutoPickupEnabled;
        public string InteractionPrompt => "E / Nhấp đúp: Nhặt " + (item != null ? item.DisplayName : "vật phẩm");

        public void Interact(PlayerInteraction collector)
        {
            if (!CanInteract || collector == null) return;
            Collider2D area = GetComponent<Collider2D>();
            Rigidbody2D body = collector.GetComponent<Rigidbody2D>();
            Vector2 position = body != null ? body.position : (Vector2)collector.transform.position;
            if (area.enabled && Vector2.Distance(area.ClosestPoint(position), position) <= collector.InteractionRadius)
                Collect(collector.gameObject);
        }

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryAutoCollect(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryAutoCollect(other);
        }

        private void TryAutoCollect(Collider2D other)
        {
            if (PlayerAutomationState.AutoPickupEnabled && other.CompareTag("Player"))
                Collect(other.gameObject);
        }

        private void Collect(GameObject collector)
        {
            GameProgressManager progress = GameProgressManager.Instance;
            if (collected || item == null || !PlayerAutomationState.CanCollect(collector) || progress == null) return;

            collected = true;
            GameAudioManager.PlayCue("Pickup_Equipment", transform.position);
            progress.AddItem(item.ItemId);
            progress.CaptureActivePlayer();
            GameplayHUD.ShowNotice("Đã nhặt " + item.DisplayName, FantasyEquipmentUI.Gold);
            Destroy(gameObject);
        }
    }
}
