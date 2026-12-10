using UnityEngine;

namespace TopDownGame.Maps
{
    /// <summary>Tracks when a shopper approaches the stall and completes a visit.</summary>
    [RequireComponent(typeof(LobbyVisitor))]
    public sealed class LobbyShopCustomer : MonoBehaviour
    {
        [SerializeField, Min(0)] private int browseStop;
        [SerializeField, Min(0)] private int checkoutStop;
        private LobbyVisitor visitor;
        private bool wasCheckingOut;

        public int CompletedPurchases { get; private set; }
        public bool IsBrowsing => visitor != null && visitor.RestingAtIndex == browseStop;
        public bool IsCheckingOut => visitor != null && visitor.RestingAtIndex == checkoutStop;

        private void Awake()
        {
            visitor = GetComponent<LobbyVisitor>();
        }

        private void LateUpdate()
        {
            bool checkingOut = IsCheckingOut;
            if (checkingOut && !wasCheckingOut)
                CompletedPurchases++;
            wasCheckingOut = checkingOut;
        }
    }
}
