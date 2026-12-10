using TMPro;
using TopDownGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TopDownGame.UI
{
    /// <summary>Builds a brass wheel whose sector sizes use the same weights as the reward draw.</summary>
    internal sealed class LobbyServicesWheelGraphic
    {
        private static readonly Color[] Swatches =
        {
            FantasyEquipmentUI.Hex("32766B"),
            FantasyEquipmentUI.Hex("406984"),
            FantasyEquipmentUI.Hex("765B8E"),
            FantasyEquipmentUI.Hex("8D681F"),
            FantasyEquipmentUI.Hex("A1544B")
        };

        private readonly RectTransform rotor;
        private readonly Image[] sectors;
        private readonly TMP_Text[] numbers;
        private readonly LobbyServicesWheelEffects effects;
        private int winner = -1;

        public LobbyServicesWheelGraphic(Transform panel, float centerX, float centerY, float diameter, int[] weights)
        {
            float radius = diameter * 0.5f;
            var root = FantasyEquipmentUI.Rect(panel, "WheelPresentation", 0, 0, diameter + 72f, diameter + 72f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = new Vector2(centerX, -centerY);

            Disc(root, "WheelShadow", diameter + 68f, new Vector2(0f, -6f), new Color(0, 0, 0, 0.75f),
                RuntimeSpriteFactory.SoftGlowSprite);
            Image halo = Disc(root, "WheelHalo", diameter + 52f, Vector2.zero, Color.clear,
                RuntimeSpriteFactory.RingSprite);
            Disc(root, "WheelRim", diameter + 36f, Vector2.zero, FantasyEquipmentUI.Hex("2A2018"));
            Disc(root, "WheelBevel", diameter + 30f, Vector2.zero, FantasyEquipmentUI.Hex("B38C4E"));
            Disc(root, "WheelTrim", diameter + 24f, Vector2.zero, FantasyEquipmentUI.Hex("614328"));
            Disc(root, "WheelPlate", diameter + 14f, Vector2.zero, FantasyEquipmentUI.Hex("1C2028"));
            FantasyEquipmentUI.Medallion(root, 16f, 16f, diameter + 40f, FantasyEquipmentUI.Gold);

            rotor = FantasyEquipmentUI.Rect(root, "WheelRotor", 0f, 0f, diameter, diameter);
            Place(rotor, Vector2.zero);
            sectors = new Image[weights.Length];
            numbers = new TMP_Text[weights.Length];
            int totalWeight = 0;
            foreach (int weight in weights)
                totalWeight += weight;

            float start = 0f;
            for (int i = 0; i < weights.Length; i++)
            {
                float angle = 360f * weights[i] / totalWeight;
                sectors[i] = AddSector(rotor, i, start, angle, diameter);
                start += angle;
            }

            float dialDiameter = diameter * 0.73f;
            float dialInset = (diameter - dialDiameter) * 0.5f;
            FantasyEquipmentUI.Medallion(rotor, dialInset, dialInset, dialDiameter, FantasyEquipmentUI.Hex("D2B08A"));

            start = 0f;
            for (int i = 0; i < weights.Length; i++)
            {
                float angle = 360f * weights[i] / totalWeight;
                Vector2 position = Point(start + angle * 0.5f, radius * 0.79f);
                float badgeSize = angle < 18f ? 17f : 30f;
                Image border = Disc(rotor, "SectorBadge" + i, badgeSize, position, FantasyEquipmentUI.Hex("C4A572"));
                Disc(border.transform, "Inset", badgeSize - 3f, Vector2.zero, FantasyEquipmentUI.Hex("242129"));
                TMP_Text number = FantasyEquipmentUI.Text(rotor, "WheelSector" + i, (i + 1).ToString(),
                    0f, 0f, badgeSize + 4f, badgeSize + 4f, badgeSize * 0.63f,
                    FantasyEquipmentUI.Hex("FAE8CC"), TextAlignmentOptions.Center);
                number.fontStyle = FontStyles.Bold;
                Place(number.rectTransform, position);
                numbers[i] = number;
                start += angle;
            }

            var pegs = new Image[LobbyServicesWheelEffects.PegCount];
            for (int i = 0; i < pegs.Length; i++)
            {
                pegs[i] = Disc(rotor, "WheelPeg" + i, i % 4 == 0 ? 7f : 5f,
                    Point(360f * i / pegs.Length, radius + 9f), LobbyServicesWheelEffects.PegBrass);
            }

            BuildHub(root);
            RectTransform pointer = BuildPointer(root, radius);
            effects = root.gameObject.AddComponent<LobbyServicesWheelEffects>();
            effects.Initialize(root, pointer, halo, pegs, radius);
        }

        public static Color SectorColor(int index) => Swatches[index % Swatches.Length];

        public void SetAngle(float angle)
        {
            float turn = Mathf.Repeat(angle, 360f);
            rotor.localRotation = Quaternion.Euler(0f, 0f, turn);
            Quaternion upright = Quaternion.Euler(0f, 0f, -turn);
            foreach (TMP_Text text in numbers)
                text.rectTransform.localRotation = upright;
        }

        public void BeginSpin(float startingAngle)
        {
            SetWinner(-1);
            effects.BeginSpin(startingAngle);
        }

        public void UpdateSpin(float absoluteAngle, float progress) => effects.UpdateSpin(absoluteAngle, progress);

        public void ShowResult(int index, bool celebrate, bool itemReward = false)
        {
            SetWinner(index);
            effects.ShowResult(celebrate, itemReward);
        }

        private void SetWinner(int index)
        {
            if (winner >= 0)
                sectors[winner].color = SectorColor(winner);
            winner = index;
            if (winner >= 0)
                sectors[winner].color = Color.Lerp(SectorColor(winner), FantasyEquipmentUI.Gold, 0.24f);
        }

        private static Image AddSector(RectTransform parent, int index, float start, float angle, float diameter)
        {
            float gap = Mathf.Min(0.48f, angle * 0.1f);
            Image sector = Disc(parent, "SectorFill" + index, diameter, Vector2.zero, SectorColor(index));
            sector.type = Image.Type.Filled;
            sector.fillMethod = Image.FillMethod.Radial360;
            sector.fillOrigin = (int)Image.Origin360.Top;
            sector.fillClockwise = true;
            sector.fillAmount = (angle - 2f * gap) / 360f;
            sector.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -(start + gap));
            return sector;
        }

        private static void BuildHub(Transform root)
        {
            Disc(root, "HubShadow", 66f, Vector2.down * 2f, FantasyEquipmentUI.Hex("25212C"));
            Disc(root, "HubRim", 59f, Vector2.zero, FantasyEquipmentUI.Hex("C4A572"));
            Disc(root, "HubInset", 48f, Vector2.zero, FantasyEquipmentUI.Hex("42302B"));
            for (int i = 0; i < 8; i++)
            {
                Image tooth = Element(root, "HubPetal" + i, new Vector2(14f, 14f),
                    Point(45f * i, 15f), FantasyEquipmentUI.Hex("A77441"));
                tooth.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            Disc(root, "HubGemSetting", 32f, Vector2.zero, FantasyEquipmentUI.Hex("E5C28A"));
            Disc(root, "HubGem", 23f, Vector2.zero, FantasyEquipmentUI.Hex("287C79"));
            Disc(root, "HubGemHighlight", 7f, new Vector2(-4f, 4f), FantasyEquipmentUI.Hex("C6ECDD"));
        }

        private static RectTransform BuildPointer(Transform root, float radius)
        {
            RectTransform pointer = FantasyEquipmentUI.Rect(root, "WheelPointer", 0f, 0f, 32f, 32f);
            Place(pointer, Vector2.up * (radius + 25f));
            Image shadow = Element(pointer, "PointerShadow", new Vector2(31f, 31f), Vector2.down * 10f,
                FantasyEquipmentUI.Hex("2B2018"));
            shadow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image bevel = Element(pointer, "PointerBevel", new Vector2(25f, 25f), Vector2.down * 10f,
                FantasyEquipmentUI.Hex("A77837"));
            bevel.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image face = Element(pointer, "PointerFace", new Vector2(20f, 20f), Vector2.down * 9f,
                FantasyEquipmentUI.Hex("F0CC81"));
            face.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Disc(pointer, "PointerPin", 7f, Vector2.up * 2f, FantasyEquipmentUI.Hex("6E4C32"));
            return pointer;
        }

        internal static Vector2 Point(float clockwise, float radius)
        {
            float radians = clockwise * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(radians), Mathf.Cos(radians)) * radius;
        }

        internal static Image Element(Transform parent, string name, Vector2 size, Vector2 position,
            Color tint, Sprite sprite = null)
        {
            Image image = sprite == null
                ? FantasyEquipmentUI.Box(parent, name, 0f, 0f, size.x, size.y, tint)
                : FantasyEquipmentUI.Icon(parent, name, sprite, 0f, 0f, size.x, size.y);
            image.color = tint;
            Place(image.rectTransform, position);
            return image;
        }

        private static Image Disc(Transform parent, string name, float diameter, Vector2 position,
            Color tint, Sprite sprite = null) =>
            Element(parent, name, Vector2.one * diameter, position, tint, sprite ?? RuntimeSpriteFactory.CircleSprite);

        private static void Place(RectTransform rect, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
        }
    }
}
