using TopDownGame.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TopDownGame.UI
{
    /// <summary>Tracks one finger independently so the other thumb can attack or cast while the player moves.</summary>
    public sealed class MobileJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField, Range(0f, 0.5f)] private float deadZone = 0.16f;
        private RectTransform rect, handle;
        private int? pointer;
        public bool IsHeld => pointer.HasValue;

        public void Configure(RectTransform thumb) { rect = (RectTransform)transform; handle = thumb; }

        public void OnPointerDown(PointerEventData data)
        {
            if (pointer.HasValue || GameplayState.IsInputBlocked || GameplayState.ModalClosedThisFrame) return;
            pointer = data.pointerId;
            OnDrag(data);
        }

        public void OnDrag(PointerEventData data)
        {
            if (pointer != data.pointerId || rect == null || handle == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position, data.pressEventCamera, out Vector2 point)) return;
            float radius = rect.rect.width * 0.34f;
            Vector2 input = Vector2.ClampMagnitude(point / radius, 1f);
            handle.anchoredPosition = input * radius;
            MobileInputState.SetMovement(input.magnitude >= deadZone ? input : Vector2.zero);
        }

        public void OnPointerUp(PointerEventData data) { if (pointer == data.pointerId) Release(); }
        public void Release()
        {
            pointer = null;
            MobileInputState.SetMovement(Vector2.zero);
            if (handle != null) handle.anchoredPosition = Vector2.zero;
        }
        private void OnDisable() => Release();
    }
}
