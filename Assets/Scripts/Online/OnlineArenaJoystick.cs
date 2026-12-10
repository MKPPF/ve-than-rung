using UnityEngine;
using UnityEngine.EventSystems;

namespace TopDownGame.Online
{
    /// <summary>Tracks one arena touch independently from the finger tapping the attack button.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class OnlineArenaJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private RectTransform pad;
        private RectTransform thumb;
        private int? pointerId;

        public Vector2 Direction { get; private set; }

        public void Configure(RectTransform handle)
        {
            pad = (RectTransform)transform;
            thumb = handle;
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (pointerId.HasValue || data.button != PointerEventData.InputButton.Left) return;
            pointerId = data.pointerId;
            OnDrag(data);
        }

        public void OnDrag(PointerEventData data)
        {
            if (pointerId != data.pointerId || pad == null || thumb == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(pad, data.position,
                    data.pressEventCamera, out Vector2 point)) return;
            float radius = Mathf.Max(1f, pad.rect.width * 0.32f);
            Vector2 direction = Vector2.ClampMagnitude(point / radius, 1f);
            Direction = direction.sqrMagnitude >= 0.0256f ? direction : Vector2.zero;
            thumb.anchoredPosition = direction * radius;
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (pointerId == data.pointerId) Release();
        }

        public void Release()
        {
            pointerId = null;
            Direction = Vector2.zero;
            if (thumb != null) thumb.anchoredPosition = Vector2.zero;
        }

        private void OnDisable() => Release();
    }
}
