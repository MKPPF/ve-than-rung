using TMPro;
using TopDownGame.Audio;
using TopDownGame.Core;
using TopDownGame.Save;
using UnityEngine;
using UnityEngine.UI;
using LobbyGood = TopDownGame.Save.LobbyGoods.LobbyGood;

namespace TopDownGame.UI
{
    public sealed partial class LobbyServicesUI
    {
        [SerializeField] private Sprite[] goodsIcons;

        private int selectedGoodIndex;
        private bool showingMaterials;
        private int FirstShownGood => showingMaterials ? LobbyGoods.ConsumableCount : 0;
        private int ShownGoodCount => showingMaterials ? LobbyGoods.MaterialCount : LobbyGoods.ConsumableCount;
        private Image[] goodFaces, goodBorders;
        private TMP_Text[] goodCounts;
        private TMP_Text goodName, itemStock, vitals, shortcut, buyGoodLabel, useGoodLabel, quickGoodLabel;
        private Button useGoodButton, quickGoodButton;

        private void BuildShopPanel(Transform panel)
        {
            var goods = LobbyGoods.Catalog;
            goodFaces = new Image[ShownGoodCount];
            goodBorders = new Image[ShownGoodCount];
            goodCounts = new TMP_Text[ShownGoodCount];
            GameObject owner = currentPanel;
            AddStockTab(panel, "LisaSupplies", "Đồ đi đường", 38, false);
            AddStockTab(panel, "LisaMaterials", "Quặng & đá", 344, true);

            for (int i = 0; i < ShownGoodCount; i++)
            {
                int index = FirstShownGood + i;
                LobbyGood good = goods[index];
                Button row = FantasyEquipmentUI.Button(panel, "LisaGood" + good.Id, "",
                    38, 168 + i * 77f, 600, 70, () =>
                    {
                        if (!CanActInPanel(owner) || selectedGoodIndex == index) return;
                        selectedGoodIndex = index;
                        SetStatus("", true);
                        RefreshShop();
                    });
                goodFaces[i] = (Image)row.targetGraphic;
                goodBorders[i] = row.transform.Find("Brass").GetComponent<Image>();
                FantasyEquipmentUI.Box(row.transform, "ItemTile", 8, 6, 61, 58, FantasyEquipmentUI.Ink);
                if (goodsIcons != null && index < goodsIcons.Length)
                    FantasyEquipmentUI.Icon(row.transform, "ItemIcon", goodsIcons[index], 10, 7, 57, 56);
                FantasyEquipmentUI.Text(row.transform, "ItemName", good.Name, 87, 7, 358, 29, 23);
                FantasyEquipmentUI.Text(row.transform, "ItemEffect", good.Description, 87, 38, 364, 27, 18,
                    FantasyEquipmentUI.Muted);
                FantasyEquipmentUI.Text(row.transform, "ItemPrice", $"{good.Price:N0} vàng", 465, 9, 114, 29, 21,
                    FantasyEquipmentUI.Gold, TextAlignmentOptions.Right);
                goodCounts[i] = FantasyEquipmentUI.Text(row.transform, "ItemOwned", "", 465, 38, 114, 25, 18,
                    FantasyEquipmentUI.Muted, TextAlignmentOptions.Right);
            }

            Transform profile = FantasyEquipmentUI.Frame(panel, "LisaAndPouch", 654, 122, 328, 347,
                FantasyEquipmentUI.Hex("262C36"));
            FantasyEquipmentUI.Icon(profile, "LisaPortrait", potionMerchantSprite, 4, 10, 143, 173);
            FantasyEquipmentUI.Text(profile, "Shopkeeper", "Lisa", 146, 19, 163, 34, 29, FantasyEquipmentUI.Gold);
            goodName = FantasyEquipmentUI.Text(profile, "SelectedGood", "", 146, 72, 164, 37, 21);
            itemStock = FantasyEquipmentUI.Text(profile, "SelectedStock", "", 146, 115, 164, 34, 19,
                FantasyEquipmentUI.Muted);
            FantasyEquipmentUI.Line(profile, 18, 173, 292);
            vitals = FantasyEquipmentUI.Text(profile, "PlayerVitals", "", 19, 185, 289, 58, 19);
            shortcut = FantasyEquipmentUI.Text(profile, "QuickGood", "", 19, 253, 289, 67, 19,
                FantasyEquipmentUI.Gold);

            primaryButton = AddAction(panel, "BuyLisaGood", "Mua 1", 38, 235, BuyGood, true);
            useGoodButton = AddAction(panel, "UseLisaGood", "Dùng ngay", 287, 207, UseGood);
            quickGoodButton = AddAction(panel, "AssignLisaGood", "Gán phím nhanh", 509, 232, AssignQuickGood);
            buyGoodLabel = primaryButton.GetComponentInChildren<TMP_Text>();
            useGoodLabel = useGoodButton.GetComponentInChildren<TMP_Text>();
            quickGoodLabel = quickGoodButton.GetComponentInChildren<TMP_Text>();
        }

        private void AddStockTab(Transform panel, string name, string label, float x, bool materials)
        {
            GameObject owner = currentPanel;
            var tab = FantasyEquipmentUI.Button(panel, name, label, x, 118, 294, 42, () =>
            {
                if (!CanActInPanel(owner) || showingMaterials == materials) return;
                showingMaterials = materials;
                selectedGoodIndex = FirstShownGood;
                BuildPanel(Service.Shop);
            }, showingMaterials == materials);
            EquipmentPanelLayout.StyleText(tab.GetComponentInChildren<TMP_Text>(), 20);
        }

        private void RefreshShop()
        {
            var goods = LobbyGoods.Catalog;
            LobbyGood selected = goods[selectedGoodIndex];
            LobbyGoodId quick = progress.QuickLobbyGood;
            LobbyGoods.TryGet(quick, out var quickGood);
            for (int i = 0; i < ShownGoodCount; i++)
            {
                int index = FirstShownGood + i;
                LobbyGood good = goods[index];
                bool active = index == selectedGoodIndex;
                goodFaces[i].color = active ? FantasyEquipmentUI.Hex("3A332D") : FantasyEquipmentUI.Hex("252B37");
                goodBorders[i].color = active ? FantasyEquipmentUI.Gold : FantasyEquipmentUI.Edge;
                goodCounts[i].text = $"Có {progress.GetLobbyGoodCount(good.Id)}";
            }

            goodName.text = selected.Name;
            itemStock.text = $"Trong túi  {progress.GetLobbyGoodCount(selected.Id)}/{selected.Capacity}";
            vitals.text = showingMaterials ? $"Tinh hoa hiện có  {progress.HunterEssence:N0}" :
                $"HP       {Mathf.CeilToInt(health.CurrentHealth):N0} / {Mathf.CeilToInt(stats.MaxHealth):N0}\n" +
                $"Mana  {Mathf.CeilToInt(stats.CurrentMana):N0} / {Mathf.CeilToInt(stats.MaxMana):N0}";
            shortcut.text = showingMaterials ? "Dùng Tinh hoa ở mục Cường hóa trang bị." :
                MobileInputState.Enabled ? $"Nút dùng nhanh\n{quickGood.Name}" : $"Phím G dùng nhanh\n{quickGood.Name}";
            buyGoodLabel.text = $"Mua 1  •  {selected.Price:N0} vàng";
            useGoodLabel.text = showingMaterials ? "Tinh luyện" : "Dùng ngay";
            primaryButton.interactable = progress.CanBuyLobbyGood(selected.Id, stats, health);
            useGoodButton.interactable = progress.CanUseLobbyGood(selected.Id, stats, health);
            quickGoodButton.gameObject.SetActive(!showingMaterials);
            quickGoodButton.interactable = quick != selected.Id && progress.HasSavedGame;
            quickGoodLabel.text = quick == selected.Id ? "Đang gán dùng nhanh" :
                MobileInputState.Enabled ? "Gán nút dùng nhanh" : "Gán cho phím G";
        }

        private void BuyGood()
        {
            if (!BeginAction()) return;
            LobbyGood item = LobbyGoods.Catalog[selectedGoodIndex];
            bool bought = progress.TryBuyLobbyGood(item.Id, stats, health, skills);
            SetStatus(bought ? $"Đã mua 1 {item.Name.ToLowerInvariant()}." : "Chưa mua được vật phẩm.", bought);
            Refresh();
        }

        private void UseGood()
        {
            if (!BeginAction()) return;
            LobbyGood item = LobbyGoods.Catalog[selectedGoodIndex];
            bool used = progress.TryUseLobbyGood(item.Id, stats, health, skills);
            string result = item.IsMaterial ? $"Đã tinh luyện và nhận {item.EssenceYield} Tinh hoa." :
                $"Đã dùng {item.Name.ToLowerInvariant()}.";
            SetStatus(used ? result : "Chưa thể dùng vật phẩm.", used);
            if (used)
                GameAudioManager.PlayCue(item.IsMaterial ? "Pickup_Equipment" :
                    item.Id == LobbyGoodId.WardCharm ? "Skill_Shield" : "Skill_Heal", health.transform.position);
            Refresh();
        }

        private void AssignQuickGood()
        {
            if (!BeginAction()) return;
            LobbyGood item = LobbyGoods.Catalog[selectedGoodIndex];
            if (progress.TrySelectQuickLobbyGood(item.Id, stats, health, skills))
                SetStatus($"Đã gán {item.Name.ToLowerInvariant()} vào ô dùng nhanh.", true);
            Refresh();
        }
    }
}
