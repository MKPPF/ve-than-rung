using System;
using System.Collections.Generic;

namespace TopDownGame.Save
{
    /// <summary>Defines service prices and the exact odds shown in the trạm nghỉ.</summary>
    public static class LobbyServiceRules
    {
        public const int PotionPrice = 75;
        public const int PotionCapacity = 20;
        public const float PotionHealFraction = 0.35f;
        public const int WheelPrice = 125;
        public const int MountPrice = 750;

        public readonly struct WheelPrize
        {
            public string Label { get; }
            public int Weight { get; }
            public int Gold { get; }
            public bool GivesPotion { get; }

            internal WheelPrize(string label, int weight, int gold, bool givesPotion = false)
            {
                Label = label;
                Weight = weight;
                Gold = gold;
                GivesPotion = givesPotion;
            }
        }

        public static IReadOnlyList<WheelPrize> WheelPrizes { get; } = Array.AsReadOnly(new[]
        {
            new WheelPrize("30 vàng", 35, 30),
            new WheelPrize("80 vàng", 30, 80),
            new WheelPrize("1 thuốc HP", 20, 0, true),
            new WheelPrize("200 vàng", 12, 200),
            new WheelPrize("450 vàng", 3, 450)
        });

        public static int ResolveWheelPrize(int roll)
        {
            if (roll < 0 || roll >= 100) throw new ArgumentOutOfRangeException(nameof(roll));
            for (int i = 0; i < WheelPrizes.Count; i++)
            {
                roll -= WheelPrizes[i].Weight;
                if (roll < 0) return i;
            }
            throw new InvalidOperationException("Wheel prizes must cover 100 rolls.");
        }
    }
}
