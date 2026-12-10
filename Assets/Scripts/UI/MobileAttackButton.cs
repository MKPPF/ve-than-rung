using TopDownGame.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TopDownGame.UI
{
    /// <summary>A held attack belongs to its original finger and is always cancelled when a modal or app pause takes over.</summary>
    public sealed class MobileAttackButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private int? pointer;
        public void OnPointerDown(PointerEventData data)
        {
            if (pointer.HasValue || GameplayState.IsInputBlocked || GameplayState.ModalClosedThisFrame) return;
            pointer = data.pointerId;
            MobileInputState.SetAttackHeld(true);
        }
        public void OnPointerUp(PointerEventData data) { if (pointer == data.pointerId) Release(); }
        public void OnPointerExit(PointerEventData data) { if (pointer == data.pointerId) Release(); }
        public void Release() { pointer = null; MobileInputState.SetAttackHeld(false); }
        private void OnDisable() => Release();
    }
}
