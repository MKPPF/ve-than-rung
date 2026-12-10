using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TopDownGame.UI
{
    /// <summary>Shares a palette and icon style across the illustrated menu and the game HUD.</summary>
    internal static class MainMenuArtwork
    {
        internal enum Icon { Play, Add, Hand, Settings, Book, Exit, Camera }

        private static readonly Sprite[] Icons = new Sprite[(int)Icon.Camera + 1];
        private static readonly Sprite[] LobbyIllustrations = new Sprite[8];
        internal static readonly Color Parchment = FantasyEquipmentUI.Hex("F6E6BF");
        internal static readonly Color DeepGreen = FantasyEquipmentUI.Hex("142721");
        internal static readonly Color Sage = FantasyEquipmentUI.Hex("A6C4AC");

        internal static void SetBackground(Transform background)
        {
            Texture2D art = Resources.Load<Texture2D>("MainMenu/ForestGuardianTitle");
            if (background == null || art == null) return;
            background.GetComponent<Image>().enabled = false;
            var picture = new GameObject("TitleArtwork", typeof(RectTransform), typeof(RawImage))
                .GetComponent<RawImage>();
            picture.transform.SetParent(background, false);
            picture.texture = art;
            picture.raycastTarget = false;
            var crop = picture.gameObject.AddComponent<AspectRatioFitter>();
            crop.aspectRatio = (float)art.width / art.height;
            crop.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        }

        internal static Image AddIcon(Transform parent, Icon icon, float x, float y, float size, Color tint)
        {
            int index = (int)icon;
            if (Icons[index] == null)
            {
                Texture2D atlas = Resources.Load<Texture2D>("MainMenu/MenuIcons");
                if (atlas != null)
                {
                    int tileSize = atlas.height;
                    Icons[index] = Sprite.Create(atlas, new Rect(tileSize * index, 0, tileSize, atlas.height),
                        new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                }
            }
            Image image = FantasyEquipmentUI.Icon(parent, "Icon", Icons[index], x, y, size, size);
            image.color = tint;
            return image;
        }

        internal static void AddLobbyIllustration(Transform parent, int index, float x, float y, float size)
        {
            if (LobbyIllustrations[index] == null)
            {
                Texture2D atlas = Resources.Load<Texture2D>("MainMenu/LobbyActionArt");
                if (atlas != null)
                {
                    int tile = atlas.width / 4;
                    var area = new Rect(index % 4 * tile, (1 - index / 4) * tile, tile, tile);
                    LobbyIllustrations[index] = Sprite.Create(atlas, area, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                }
            }
            FantasyEquipmentUI.Icon(parent, "Icon", LobbyIllustrations[index], x, y, size, size);
        }

        internal static Button Action(Transform parent, string name, string label, Icon icon,
            float x, float y, float width, float height, UnityAction pressed, bool primary = false,
            bool compact = false)
        {
            var button = FantasyEquipmentUI.Button(parent, name, label, x, y, width, height, pressed, primary);
            SetEmphasis(button, primary);
            float iconSize = compact ? 27 : 34;
            AddIcon(button.transform, icon, compact ? 12 : 24, (height - iconSize) * 0.5f, iconSize, Parchment);
            var text = button.GetComponentInChildren<TMP_Text>();
            float inset = compact ? 47 : 80;
            text.rectTransform.anchoredPosition = new Vector2(inset, -4);
            text.rectTransform.sizeDelta = new Vector2(width - inset - 10, height - 8);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = Parchment;
            EquipmentPanelLayout.StyleText(text, compact ? 21 : 29);
            return button;
        }

        internal static void SetEmphasis(Button button, bool primary)
        {
            button.targetGraphic.color = primary ? FantasyEquipmentUI.Hex("7E552B") : DeepGreen;
            button.transform.Find("Brass").GetComponent<Image>().color = primary
                ? FantasyEquipmentUI.Hex("CCA567") : FantasyEquipmentUI.Hex("536F58");
            button.transform.Find("Highlight").GetComponent<Image>().color = primary
                ? FantasyEquipmentUI.Hex("E4C38A") : FantasyEquipmentUI.Hex("617B63");
        }
    }
}
