using UnityEngine;

namespace TopDownGame.UI
{
    /// <summary>Keeps interactive UI in the usable screen area while the game renders under cutouts.</summary>
    internal static class MobileSafeArea
    {
        public static Rect Normalized
        {
            get
            {
                Rect area = Screen.safeArea;
                if (Screen.width <= 0 || Screen.height <= 0 || area.width <= 0 || area.height <= 0)
                    return new Rect(0f, 0f, 1f, 1f);

                Vector2 pixels = new Vector2(Screen.width, Screen.height);
                Vector2 min = Vector2.Max(Vector2.zero, area.min / pixels);
                Vector2 max = Vector2.Min(Vector2.one, area.max / pixels);
                return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }
        }

        public static void Fit(RectTransform rect)
        {
            Rect area = Normalized;
            if (rect.anchorMin == area.min && rect.anchorMax == area.max) return;
            rect.anchorMin = area.min;
            rect.anchorMax = area.max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
