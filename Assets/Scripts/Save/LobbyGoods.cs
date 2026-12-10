using System;
using System.Collections.Generic;

namespace TopDownGame.Save
{
    public enum LobbyGoodId
    {
        HealingPotion = 0,
        ManaTonic = 1,
        TravelRation = 2,
        WardCharm = 3,
        CopperOre = 4,
        CrystalOre = 5,
        Amethyst = 6,
        AmberResin = 7
    }

    /// <summary>Shares Lisa's catalog between the counter, field shortcut and saved quantities.</summary>
    public static class LobbyGoods
    {
        public const float ManaTonicFraction = 0.40f;
        public const float TravelRationFraction = 0.30f;
        public const float WardReduction = 0.30f;
        public const float WardSeconds = 25f;
        public const int ManaTonicCapacity = 12;
        public const int TravelRationCapacity = 10;
        public const int WardCharmCapacity = 6;
        public const int ConsumableCount = 4;
        public const int MaterialCount = 4;
        public const int MaterialCapacity = 12;

        public readonly struct LobbyGood
        {
            public LobbyGoodId Id { get; }
            public string Name { get; }
            public string Description { get; }
            public int Price { get; }
            public int Capacity { get; }
            public string Glyph { get; }
            public int EssenceYield { get; }
            public bool IsMaterial => EssenceYield > 0;

            internal LobbyGood(LobbyGoodId id, string name, string description, int price, int capacity, string glyph,
                int essenceYield = 0)
            {
                Id = id;
                Name = name;
                Description = description;
                Price = price;
                Capacity = capacity;
                Glyph = glyph;
                EssenceYield = essenceYield;
            }
        }

        private static readonly LobbyGood[] Goods =
        {
            new LobbyGood(LobbyGoodId.HealingPotion, "Thuốc hồi HP", "Hồi 35% HP tối đa.",
                LobbyServiceRules.PotionPrice, LobbyServiceRules.PotionCapacity, "HP"),
            new LobbyGood(LobbyGoodId.ManaTonic, "Nước linh lực", "Hồi 40% mana tối đa.", 90, ManaTonicCapacity, "MP"),
            new LobbyGood(LobbyGoodId.TravelRation, "Lương khô", "Hồi 30% HP và 30% mana tối đa.", 145, TravelRationCapacity, "LM"),
            new LobbyGood(LobbyGoodId.WardCharm, "Bùa hộ thân", "Giảm 30% sát thương trong 25 giây.", 160, WardCharmCapacity, "BÙA"),
            Material(LobbyGoodId.CopperOre, "Quặng đồng", 95, 2),
            Material(LobbyGoodId.CrystalOre, "Quặng pha lê", 235, 5),
            Material(LobbyGoodId.Amethyst, "Thạch anh tím", 415, 8),
            Material(LobbyGoodId.AmberResin, "Hổ phách", 138, 3)
        };

        private static LobbyGood Material(LobbyGoodId id, string name, int price, int essence)
            => new LobbyGood(id, name, $"Tinh luyện thành {essence} Tinh hoa.", price, MaterialCapacity, "", essence);

        public static IReadOnlyList<LobbyGood> Catalog { get; } = Array.AsReadOnly(Goods);

        public static bool TryGet(LobbyGoodId id, out LobbyGood good)
        {
            int index = (int)id;
            if (index < 0 || index >= Goods.Length)
            {
                good = default;
                return false;
            }

            good = Goods[index];
            return true;
        }
    }
}
