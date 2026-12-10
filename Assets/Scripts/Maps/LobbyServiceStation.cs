using TopDownGame.Core;
using TopDownGame.Player;
using TopDownGame.UI;
using UnityEngine;

namespace TopDownGame.Maps
{
    /// <summary>Opens a service from the same interaction range used by the lobby's other stations.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class LobbyServiceStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private LobbyServicesUI services;
        [SerializeField] private bool rewardWheel;
        [SerializeField] private bool mountStable;
        private Collider2D trigger;

        public LobbyServicesUI Services => services;
        public bool IsRewardWheel => rewardWheel;
        public bool IsMountStable => mountStable;
        public bool CanInteract => isActiveAndEnabled && services != null && services.isActiveAndEnabled && !services.IsOpen;

        public string InteractionPrompt => rewardWheel
            ? "E / Nhấp đúp - Vòng quay của Lisa"
            : mountStable ? "E / Nhấp đúp - Chuồng ngựa" : "E / Nhấp đúp - Gian hàng Lisa";

        private void Awake()
        {
            trigger = GetComponent<Collider2D>();
            trigger.isTrigger = true;
        }

        public void Interact(PlayerInteraction player)
        {
            if (!CanInteract || player == null || !player.isActiveAndEnabled ||
                player.gameObject.scene != gameObject.scene || trigger == null || !trigger.enabled ||
                GameplayState.IsInputBlocked || GameplayState.ModalClosedThisFrame) return;

            Vector2 position = player.transform.position;
            if (Vector2.Distance(position, trigger.ClosestPoint(position)) > player.InteractionRadius) return;
            services.Open(player, rewardWheel, mountStable);
        }
    }
}
