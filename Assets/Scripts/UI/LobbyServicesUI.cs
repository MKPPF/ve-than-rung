using TMPro;
using TopDownGame.Core;
using TopDownGame.Player;
using TopDownGame.Save;
using TopDownGame.Skills;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TopDownGame.UI
{
    /// <summary>Keeps Lisa's shop and wheel in the same conversation while progress owns transactions.</summary>
    [RequireComponent(typeof(Canvas))]
    public sealed partial class LobbyServicesUI : MonoBehaviour
    {
        private enum Service { Shop, Wheel, Stable }

        private const float SpinDuration = 2.75f;
        private const float PanelWidth = 1020f;
        private const float PanelHeight = 620f;

        [SerializeField] private Sprite potionMerchantSprite;
        [SerializeField] private Sprite travelMountSprite;

        private readonly MenuModalFocus focus = new MenuModalFocus();
        private GameObject overlay;
        private Transform surface;
        private GameObject currentPanel;
        private GameProgressManager progress;
        private PlayerStats stats;
        private PlayerHealth health;
        private SkillInventory skills;
        private Service service;

        private TMP_Text balanceText, stockText, statusText;
        private Button primaryButton;
        private int lastActionFrame = -1;

        private LobbyServicesWheelGraphic wheelView;
        private Image[] prizeRows;
        private int[] weights;
        private float[] sectorEnds;
        private int totalWeight;
        private int previewedPrize = -1, lastPrizeGold;
        private bool spinning, lastPrizeConverted;
        private float spinStartedAt, spinFrom, spinTo, wheelAngle;

        public bool IsOpen => overlay != null && overlay.activeSelf;
        public bool ShowingRewardWheel => IsOpen && service == Service.Wheel;
        public bool IsSpinning => IsOpen && spinning;
        public int LastPrizeIndex { get; private set; } = -1;

        internal void Open(PlayerInteraction player, bool rewardWheel, bool mountStable)
        {
            if (!isActiveAndEnabled || IsOpen || player == null ||
                GameplayState.IsBlockedByOther(this) || GameplayState.ModalClosedThisFrame) return;

            GameProgressManager manager = GameProgressManager.Instance;
            if (manager == null || !player.TryGetComponent(out PlayerStats playerStats) ||
                !player.TryGetComponent(out PlayerHealth playerHealth) || !playerHealth.IsAlive ||
                !player.TryGetComponent(out SkillInventory playerSkills)) return;

            progress = manager;
            stats = playerStats;
            health = playerHealth;
            skills = playerSkills;
            overlay = new GameObject("LobbyServicesOverlay", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(transform, false);
            overlay.transform.SetAsLastSibling();
            var rect = (RectTransform)overlay.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            surface = EquipmentPanelLayout.CreateSurface(overlay, new Vector2(1120, 700));
            overlay.GetComponent<Image>().color = new Color(0.014f, 0.02f, 0.035f, 0.79f);
            stats.GoldChanged += OnGoldChanged;
            stats.ManaChanged += OnVitalsChanged;
            health.HealthChanged += OnVitalsChanged;
            focus.Capture(overlay.transform);
            GameplayState.EnterModal(this);
            BuildPanel(rewardWheel ? Service.Wheel : mountStable ? Service.Stable : Service.Shop);
        }

        private void BuildPanel(Service next)
        {
            if (currentPanel != null)
            {
                currentPanel.SetActive(false);
                Destroy(currentPanel);
            }
            service = next;
            spinning = false;
            wheelAngle = 0f;
            previewedPrize = -1;
            wheelView = null;

            string panelName = service switch
            {
                Service.Wheel => "RewardWheelPanel",
                Service.Stable => "MountStablePanel",
                _ => "LisaShopPanel"
            };
            string heading = service switch
            {
                Service.Wheel => "Vòng quay Lisa",
                Service.Stable => "Chuồng ngựa",
                _ => "Gian hàng Lisa"
            };
            Transform panel = FantasyEquipmentUI.Frame(surface, panelName, 450, 230, PanelWidth, PanelHeight,
                FantasyEquipmentUI.Ink);
            currentPanel = panel.gameObject;
            FantasyEquipmentUI.Box(panel, "HeaderBand", 6, 6, 1008, 92, FantasyEquipmentUI.Hex("272B37"));
            FantasyEquipmentUI.Text(panel, "Title", heading, 34, 24, 322, 60, 40, FantasyEquipmentUI.Gold);
            balanceText = FantasyEquipmentUI.Text(panel, "GoldBalance", "", 746, 31, 234, 46, 26,
                FantasyEquipmentUI.Gold, TextAlignmentOptions.Right);
            if (service != Service.Stable)
            {
                AddTab(panel, "LisaShopTab", "Hàng hóa", 374f, Service.Shop);
                AddTab(panel, "LisaWheelTab", "Vòng quay", 551f, Service.Wheel);
            }
            FantasyEquipmentUI.Line(panel, 35, 100, 950);
            statusText = FantasyEquipmentUI.Text(panel, "ServiceStatus", "", 38, 494, 944, 42, 23);

            switch (service)
            {
                case Service.Wheel: BuildWheelPanel(panel); break;
                case Service.Stable: BuildStablePanel(panel); break;
                default: BuildShopPanel(panel); break;
            }

            GameObject owner = currentPanel;
            Button close = FantasyEquipmentUI.Button(panel, "CloseLobbyService",
                MobileInputState.Enabled ? "Đóng" : "Đóng  •  Esc", 756, 546, 226, 49,
                () => { if (CanActInPanel(owner)) Close(); });
            EquipmentPanelLayout.StyleText(close.GetComponentInChildren<TMP_Text>(), 23);
            Refresh();
            close.Select();
        }

        private void AddTab(Transform panel, string name, string title, float x, Service destination)
        {
            GameObject owner = currentPanel;
            bool active = service == destination;
            Button tab = FantasyEquipmentUI.Button(panel, name, title, x, 28, 164, 50, () =>
            {
                if (CanActInPanel(owner) && service != destination) BuildPanel(destination);
            }, active);
            EquipmentPanelLayout.StyleText(tab.GetComponentInChildren<TMP_Text>(), 22);
        }

        private void BuildStablePanel(Transform panel)
        {
            Transform card = FantasyEquipmentUI.Frame(panel, "HorseCard", 38, 127, 292, 342,
                FantasyEquipmentUI.Hex("252834"));
            FantasyEquipmentUI.Medallion(card, 38, 15, 216, FantasyEquipmentUI.Gold);
            if (travelMountSprite != null)
                FantasyEquipmentUI.Icon(card, "TravelHorse", travelMountSprite, 36, 17, 220, 217);
            else
                FantasyEquipmentUI.Text(card, "TravelHorseLabel", "+25%", 36, 20, 220, 205, 67,
                    FantasyEquipmentUI.Green, TextAlignmentOptions.Center);
            FantasyEquipmentUI.Text(card, "MountName", "Ngựa Đường Rừng", 16, 242, 260, 47, 28,
                FantasyEquipmentUI.Gold, TextAlignmentOptions.Center);
            FantasyEquipmentUI.Text(card, "MountPrice", $"{LobbyServiceRules.MountPrice} vàng", 16, 293, 260, 29, 22,
                FantasyEquipmentUI.Muted, TextAlignmentOptions.Center);

            FantasyEquipmentUI.Text(panel, "MountSpeed", "+25% tốc độ chạy thường", 376, 136, 599, 49, 32,
                FantasyEquipmentUI.Green);
            stockText = FantasyEquipmentUI.Text(panel, "MountOwned", "", 376, 198, 599, 48, 27);
            FantasyEquipmentUI.Text(panel, "MountInput",
                MobileInputState.Enabled ? "Dùng nút thú cưỡi để lên hoặc xuống ngựa." : "Bấm M để lên hoặc xuống ngựa.",
                376, 275, 599, 53, 25, FantasyEquipmentUI.Muted);
            FantasyEquipmentUI.Text(panel, "DismountHint",
                "Tự xuống ngựa khi đánh, dùng kỹ năng, né hoặc bị trúng đòn.",
                376, 349, 599, 68, 25, FantasyEquipmentUI.Muted);

            primaryButton = AddAction(panel, "BuyTravelMount", $"Mua ngựa  •  {LobbyServiceRules.MountPrice} vàng",
                38, 510, BuyMount, true);
        }

        private void BuildWheelPanel(Transform panel)
        {
            var prizes = LobbyServiceRules.WheelPrizes;
            weights = new int[prizes.Count];
            sectorEnds = new float[prizes.Count];
            prizeRows = new Image[prizes.Count];
            totalWeight = 0;
            for (int i = 0; i < prizes.Count; i++)
            {
                weights[i] = prizes[i].Weight;
                totalWeight += weights[i];
            }

            float sectorEnd = 0f;
            for (int i = 0; i < prizes.Count; i++)
            {
                sectorEnd += 360f * weights[i] / totalWeight;
                sectorEnds[i] = sectorEnd;
            }
            wheelView = new LobbyServicesWheelGraphic(panel, 228f, 309f, 306f, weights);

            FantasyEquipmentUI.Text(panel, "OddsHeading", "Phần thưởng", 432, 135, 356, 42, 29);
            FantasyEquipmentUI.Text(panel, "OddsLabel", "Tỷ lệ", 852, 137, 110, 42, 24, FantasyEquipmentUI.Muted,
                TextAlignmentOptions.Right);
            float rowHeight = Mathf.Min(47f, 236f / Mathf.Max(1, prizes.Count));
            for (int i = 0; i < prizes.Count; i++)
            {
                float y = 183 + i * rowHeight;
                prizeRows[i] = FantasyEquipmentUI.Box(panel, "RewardRow" + i, 431, y, 541, rowHeight - 3,
                    FantasyEquipmentUI.Panel);
                FantasyEquipmentUI.Box(panel, "PrizeSwatch" + i, 440, y + 8, 28, rowHeight - 19,
                    LobbyServicesWheelGraphic.SectorColor(i));
                FantasyEquipmentUI.Text(panel, "Prize" + i, $"{i + 1}. {prizes[i].Label}",
                    480, y, 368, rowHeight - 3, 23);
                float chance = totalWeight > 0 ? 100f * prizes[i].Weight / totalWeight : 0f;
                FantasyEquipmentUI.Text(panel, "Chance" + i, $"{chance:0.#}%",
                    858, y, 98, rowHeight - 3, 23, FantasyEquipmentUI.Gold, TextAlignmentOptions.Right);
            }
            FantasyEquipmentUI.Text(panel, "FullPotionConversion",
                $"Nếu túi thuốc đầy, phần thưởng thuốc đổi thành {LobbyServiceRules.PotionPrice} vàng.",
                433, 423, 539, 58, 21, FantasyEquipmentUI.Muted);

            primaryButton = AddAction(panel, "SpinRewardWheel", $"Quay  •  {LobbyServiceRules.WheelPrice} vàng", 38, 522, SpinWheel, true);
            if (LastPrizeIndex >= 0 && LastPrizeIndex < prizes.Count)
            {
                RotateWheel(CenterAngle(LastPrizeIndex));
                HighlightPrize(LastPrizeIndex);
                wheelView.ShowResult(LastPrizeIndex, false);
                ShowPrize();
            }
        }

        private Button AddAction(Transform panel, string name, string label, float x, float width,
            System.Action action, bool primary = false)
        {
            GameObject owner = currentPanel;
            Button button = FantasyEquipmentUI.Button(panel, name, label, x, 546, width, 49,
                () => { if (CanActInPanel(owner)) action.Invoke(); }, primary);
            EquipmentPanelLayout.StyleText(button.GetComponentInChildren<TMP_Text>(), 23);
            return button;
        }

        private bool CanActIn(GameObject owner) => isActiveAndEnabled && IsOpen && overlay == owner &&
            !GameplayState.IsBlockedByOther(this);

        private bool CanActInPanel(GameObject owner) => owner == currentPanel && CanActIn(overlay);

        private bool BeginAction()
        {
            if (lastActionFrame == Time.frameCount || spinning || progress == null || health == null || !health.IsAlive) return false;
            lastActionFrame = Time.frameCount;
            return true;
        }

        private void BuyMount()
        {
            if (!BeginAction()) return;
            bool bought = progress.TryBuyTravelMount(stats, health, skills);
            SetStatus(bought ? "Đã mua Ngựa Đường Rừng." : "Chưa mua được ngựa.", bought);
            Refresh();
        }

        private void SpinWheel()
        {
            if (!BeginAction()) return;
            spinning = true;
            int balanceBeforeSpin = stats.Gold;
            bool bagWasFull = progress.HealingPotions >= LobbyServiceRules.PotionCapacity;
            int prize = progress.TrySpinRewardWheel(stats, health, skills);
            if (prize < 0 || prize >= weights.Length)
            {
                spinning = false;
                SetStatus("Chưa thể quay.", false);
                Refresh();
                return;
            }

            LastPrizeIndex = prize;
            lastPrizeConverted = bagWasFull && LobbyServiceRules.WheelPrizes[prize].GivesPotion;
            lastPrizeGold = stats.Gold - (balanceBeforeSpin - LobbyServiceRules.WheelPrice);
            spinFrom = wheelAngle;
            spinTo = spinFrom + 1080f + Mathf.Repeat(CenterAngle(prize) - spinFrom, 360f);
            spinStartedAt = Time.unscaledTime;
            wheelView.BeginSpin(spinFrom);
            SetStatus("Đang quay…", true);
            Refresh();
        }

        private float CenterAngle(int index)
        {
            float start = index > 0 ? sectorEnds[index - 1] : 0f;
            return (start + sectorEnds[index]) * 0.5f;
        }

        private void RotateWheel(float angle)
        {
            wheelAngle = Mathf.Repeat(angle, 360f);
            wheelView.SetAngle(angle);
        }

        private void HighlightPrize(int index)
        {
            if (index == previewedPrize) return;
            if (previewedPrize >= 0) prizeRows[previewedPrize].color = FantasyEquipmentUI.Panel;
            previewedPrize = index;
            if (index >= 0) prizeRows[index].color = Color.Lerp(FantasyEquipmentUI.Panel,
                LobbyServicesWheelGraphic.SectorColor(index), 0.55f);
        }

        private void ShowPrize()
        {
            var prize = LobbyServiceRules.WheelPrizes[LastPrizeIndex];
            string label = lastPrizeConverted
                ? $"{lastPrizeGold} vàng thay cho thuốc (túi đã đầy)"
                : prize.GivesPotion || lastPrizeGold == prize.Gold ? prize.Label : $"{lastPrizeGold} vàng";
            SetStatus($"Nhận được {label}.", true);
        }

        private void SetStatus(string message, bool success)
        {
            if (statusText == null) return;
            statusText.text = message;
            statusText.color = success ? FantasyEquipmentUI.Green : FantasyEquipmentUI.Gold;
        }

        private void Refresh()
        {
            if (!IsOpen || progress == null || stats == null || health == null) return;
            if (!spinning) balanceText.text = $"{stats.Gold:N0} vàng";
            bool canPurchase = health.IsAlive && progress.HasSavedGame;
            switch (service)
            {
                case Service.Wheel:
                    primaryButton.interactable = !spinning && canPurchase && stats.Gold >= LobbyServiceRules.WheelPrice;
                    break;
                case Service.Stable:
                    stockText.text = progress.OwnsTravelMount ? "Đã sở hữu" : "Chưa sở hữu";
                    primaryButton.GetComponentInChildren<TMP_Text>().text = progress.OwnsTravelMount
                        ? "Đã sở hữu" : $"Mua ngựa  •  {LobbyServiceRules.MountPrice} vàng";
                    primaryButton.interactable = canPurchase && !progress.OwnsTravelMount && stats.Gold >= LobbyServiceRules.MountPrice;
                    break;
                default:
                    RefreshShop();
                    break;
            }
        }

        private void OnGoldChanged(int _) => Refresh();
        private void OnVitalsChanged(float _, float __) => Refresh();

        private void Update()
        {
            if (!IsOpen) return;
            if (health == null || !health.IsAlive || (CanActIn(overlay) &&
                (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                 Gamepad.current?.buttonEast.wasPressedThisFrame == true)))
            {
                Close();
                return;
            }
            if (!spinning) return;
            float time = Mathf.Clamp01((Time.unscaledTime - spinStartedAt) / SpinDuration);
            const float windup = 0.12f;
            const float pullback = 12f;
            float spinProgress = Mathf.InverseLerp(windup, 1f, time);
            float angle = time < windup
                ? Mathf.SmoothStep(spinFrom, spinFrom - pullback, time / windup)
                : Mathf.Lerp(spinFrom - pullback, spinTo, 1f - Mathf.Pow(1f - spinProgress, 3f));
            RotateWheel(angle);
            wheelView.UpdateSpin(angle, time);
            if (time < 1f)
            {
                int visible = 0;
                while (visible < sectorEnds.Length - 1 && wheelAngle >= sectorEnds[visible]) visible++;
                HighlightPrize(visible);
                return;
            }

            spinning = false;
            RotateWheel(CenterAngle(LastPrizeIndex));
            HighlightPrize(LastPrizeIndex);
            wheelView.ShowResult(LastPrizeIndex, true,
                itemReward: LobbyServiceRules.WheelPrizes[LastPrizeIndex].GivesPotion && !lastPrizeConverted);
            ShowPrize();
            Refresh();
        }

        public void Close()
        {
            if (overlay == null) return;
            GameObject ownedOverlay = overlay;
            overlay = null;
            ownedOverlay.SetActive(false);
            currentPanel = null;
            surface = null;
            wheelView = null;
            if (stats != null)
            {
                stats.GoldChanged -= OnGoldChanged;
                stats.ManaChanged -= OnVitalsChanged;
            }
            if (health != null) health.HealthChanged -= OnVitalsChanged;
            stats = null;
            health = null;
            skills = null;
            progress = null;
            spinning = false;
            wheelAngle = 0f;
            previewedPrize = -1;
            GameplayState.ExitModal(this);
            focus.Release();
            Destroy(ownedOverlay);
        }

        private void OnDisable() => Close();
    }
}
