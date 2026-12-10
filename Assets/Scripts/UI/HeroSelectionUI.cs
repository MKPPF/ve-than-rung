using TMPro;
using TopDownGame.Core;
using TopDownGame.Player;
using TopDownGame.Save;
using TopDownGame.Skills;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using F = TopDownGame.UI.FantasyEquipmentUI;

namespace TopDownGame.UI
{
    /// <summary>
    /// Lets the player inspect abilities and change the active hero.
    /// Can be opened from the Lobby Hero Shrine (E / double-click) or with the H shortcut.
    /// </summary>
    public sealed class HeroSelectionUI : MonoBehaviour
    {
        private static readonly string[] SkillKeys = { "Q", "E", "R", "F" };

        [SerializeField] private Sprite forestWarriorPortrait;

        private GameObject panel;
        private ThanhGiongHeroController heroController;
        private SkillManager skillManager;
        private HeroCharacterId previewHero = HeroCharacterId.ForestWarrior;
        private Button anDuongVuongCardButton;
        private Button sonTinhCardButton;
        private Button thanhGiongCardButton;
        private Button forestCardButton;
        private Button confirmButton;
        private Button closeButton;
        private Image heroPortrait;
        private readonly Image[] skillPreviewIcons = new Image[4];
        private readonly TMP_Text[] skillPreviewLabels = new TMP_Text[4];
        private TMP_Text heroHeading;
        private TMP_Text heroSubheading;
        private TMP_Text movesDescription;
        private TMP_Text confirmLabel;
        private TMP_Text statusLabel;
        private readonly MenuModalFocus focus = new MenuModalFocus();

        public bool IsOpen => panel != null && panel.activeSelf;

        public static HeroSelectionUI Ensure(Canvas canvas)
        {
            if (canvas == null)
            {
                return null;
            }

            HeroSelectionUI existing = canvas.GetComponentInChildren<HeroSelectionUI>(true);
            if (existing != null)
            {
                return existing;
            }

            Transform hud = canvas.transform.Find("HUD");
            GameObject host = hud != null ? hud.gameObject : canvas.gameObject;
            return host.AddComponent<HeroSelectionUI>();
        }

        private void Start()
        {
            ResolveHeroController();
            EnsurePanel();
            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.hKey.wasPressedThisFrame)
            {
                if (IsOpen)
                {
                    Close();
                }
                else
                {
                    Open();
                }

                return;
            }

            if (!IsOpen)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
        }

        public void Open()
        {
            ResolveHeroController();
            EnsurePanel();
            if (!isActiveAndEnabled || IsOpen || panel == null || Time.timeScale <= 0f ||
                GameplayState.IsBlockedByOther(this))
            {
                return;
            }

            previewHero = heroController != null
                ? heroController.CurrentHero
                : HeroCharacterId.ForestWarrior;

            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            focus.Capture(panel.transform);
            GameplayState.EnterModal(this);
            RefreshView();

            SetStatus("Chọn chân dung để xem kỹ năng và điều kiện mở khóa.");

            if (confirmButton != null && confirmButton.interactable)
            {
                confirmButton.Select();
            }
            else if (sonTinhCardButton != null)
            {
                sonTinhCardButton.Select();
            }
        }

        public void Close()
        {
            if (panel != null)
            {
                panel.SetActive(false);
            }

            GameplayState.ExitModal(this);
            focus.Release();
        }

        public void SelectHeroImmediate(HeroCharacterId hero)
        {
            if (!ThanhGiongHeroController.IsSupportedHero(hero))
                return;

            ResolveHeroController();
            if (heroController == null)
            {
                return;
            }

            if (!ThanhGiongHeroController.IsHeroUnlocked(hero))
            {
                previewHero = hero;
                RefreshView();
                SetStatus(ThanhGiongHeroController.UnlockHint(hero) + " để mở khóa.");
                return;
            }

            previewHero = hero;
            bool switchedHero = heroController.CurrentHero != hero;
            heroController.SelectHero(hero, true);
            var progress = GameProgressManager.Instance;
            if (switchedHero && heroController.gameObject.scene.name == "Lobby" && progress?.HasSavedGame == true)
                progress.CaptureActivePlayer();
            RefreshView();

            string statusMsg = hero switch
            {
                HeroCharacterId.AnDuongVuong => "Đã chọn An Dương Vương.",
                HeroCharacterId.SonTinh => "Đã chọn Sơn Tinh.",
                HeroCharacterId.ThanhGiong => "Đã chọn Thánh Gióng.",
                _ => "Đã chuyển về Chiến Binh Rừng (Mặc định)."
            };
            SetStatus(statusMsg);
        }

        private void ChooseCard(HeroCharacterId hero)
        {
            if (MobileInputState.Enabled)
            {
                previewHero = hero;
                RefreshView();
                SetStatus(ThanhGiongHeroController.IsHeroUnlocked(hero)
                    ? "Dùng nút bên dưới để xác nhận đổi."
                    : ThanhGiongHeroController.UnlockHint(hero) + " để mở khóa.");
            }
            else SelectHeroImmediate(hero);
        }

        private void ConfirmPreviewedHero()
        {
            SelectHeroImmediate(previewHero);
        }

        private void ResolveHeroController()
        {
            if (heroController != null && skillManager != null)
            {
                return;
            }

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                heroController = ThanhGiongHeroController.Ensure(player);
                skillManager = player.GetComponent<SkillManager>();
            }
        }

        private Sprite ForestWarriorPortrait => forestWarriorPortrait != null
            ? forestWarriorPortrait
            : ForestWarriorVisualFactory.GetHeroPortraitSprite();

        private void RefreshView()
        {
            if (panel == null)
            {
                return;
            }

            HeroCharacterId activeHero = heroController != null
                ? heroController.CurrentHero
                : HeroCharacterId.ForestWarrior;

            UpdateHeroCard(
                anDuongVuongCardButton,
                HeroCharacterId.AnDuongVuong,
                activeHero,
                AnDuongVuongVisualFactory.GetHeroPortraitSprite(),
                "Nỏ Thần • Nhất Tiễn • Tam Tiễn • Hô Thiên",
                ThanhGiongHeroController.UnlockHint(HeroCharacterId.AnDuongVuong));

            UpdateHeroCard(
                sonTinhCardButton,
                HeroCharacterId.SonTinh,
                activeHero,
                SonTinhVisualFactory.GetHeroPortraitSprite(),
                "Đại Thạch • Dâng Núi • Quần Sơn",
                ThanhGiongHeroController.UnlockHint(HeroCharacterId.SonTinh));

            UpdateHeroCard(
                thanhGiongCardButton,
                HeroCharacterId.ThanhGiong,
                activeHero,
                ThanhGiongVisualFactory.GetHeroPortraitSprite(),
                "Ngựa Sắt • Kiếm Sắt • Tre Ngà",
                ThanhGiongHeroController.UnlockHint(HeroCharacterId.ThanhGiong));

            UpdateHeroCard(
                forestCardButton,
                HeroCharacterId.ForestWarrior,
                activeHero,
                ForestWarriorPortrait,
                "Kiếm Pháp • Kỹ Năng Tự Do",
                "Nhân vật mặc định");

            bool isPreviewUnlocked = ThanhGiongHeroController.IsHeroUnlocked(previewHero);

            if (previewHero == HeroCharacterId.AnDuongVuong)
            {
                ShowCombatKit(AnDuongVuongVisualFactory.GetHeroPortraitSprite(), isPreviewUnlocked,
                    "AN DƯƠNG VƯƠNG — NỎ THẦN LIÊN CHÂU", "[KHÓA] AN DƯƠNG VƯƠNG (CHƯA MỞ KHÓA)",
                    "Xạ thủ Cổ Loa • Giữ tầm bắn, lùi khi bị áp sát", ThanhGiongHeroController.UnlockHint(HeroCharacterId.AnDuongVuong),
                    "<b>Chuột phải / J · Nỏ Thần:</b> Tên đồng chạm mục tiêu đầu tiên hoặc địa hình.");
            }
            else if (previewHero == HeroCharacterId.SonTinh)
            {
                ShowCombatKit(SonTinhVisualFactory.GetHeroPortraitSprite(), isPreviewUnlocked,
                    "SƠN TINH — TẢN VIÊN SƠN THÁNH", "[KHÓA] SƠN TINH (CHƯA MỞ KHÓA)",
                    "Thần núi Tản Viên • Làm chậm, gom địch và trấn giữ một vùng", ThanhGiongHeroController.UnlockHint(HeroCharacterId.SonTinh),
                    "<b>Chuột phải / J · Quyền Đá:</b> Đấm nặng, làm chậm mục tiêu trúng đòn.");
            }
            else if (previewHero == HeroCharacterId.ThanhGiong)
            {
                ShowCombatKit(ThanhGiongVisualFactory.GetHeroPortraitSprite(), isPreviewUnlocked,
                    "THÁNH GIÓNG — PHÙ ĐỔNG THIÊN VƯƠNG", "[KHÓA] THÁNH GIÓNG (CHƯA MỞ KHÓA)",
                    "Kỵ binh Phù Đổng • Quét cận chiến rồi dùng ngựa sắt để đổi vị trí", ThanhGiongHeroController.UnlockHint(HeroCharacterId.ThanhGiong),
                    "<b>Chuột phải / J · Tre Ngà:</b> Đòn trúng mở nhịp quét thứ hai rộng và mạnh hơn.");
            }
            else
            {
                Sprite portrait = ForestWarriorPortrait;
                heroPortrait.sprite = portrait;
                heroPortrait.enabled = portrait != null;
                heroPortrait.color = Color.white;
                heroHeading.text = "CHIẾN BINH RỪNG (MẶC ĐỊNH)";
                heroSubheading.text = MobileInputState.Enabled ? "Kiếm thủ Tán Rừng • Đổi chiêu ở mục Kỹ năng" :
                    "Kiếm thủ Tán Rừng • Đổi kỹ năng bằng phím K";
                var details = new System.Text.StringBuilder(
                    "<b>" + NormalAttackHint + " · Kiếm Tán Rừng:</b> Quét kiếm theo vòng cung trước mặt.");
                for (int slot = 0; slot < SkillKeys.Length; slot++)
                    UpdateSkillPreview(slot, skillManager?.GetEquippedSkillData(slot), details);
                movesDescription.text = details.ToString();
            }

            bool alreadyActive = activeHero == previewHero;
            if (confirmButton != null)
            {
                confirmButton.interactable = isPreviewUnlocked && !alreadyActive;
            }

            if (confirmLabel != null)
            {
                if (!isPreviewUnlocked)
                {
                    confirmLabel.text = "[CHƯA MỞ KHÓA] — CẦN VƯỢT QUA CÁC MAP";
                }
                else if (alreadyActive)
                {
                    confirmLabel.text = "ĐANG SỬ DỤNG NHÂN VẬT NÀY";
                }
                else
                {
                    confirmLabel.text = previewHero switch
                    {
                        HeroCharacterId.AnDuongVuong => "CHỌN AN DƯƠNG VƯƠNG",
                        HeroCharacterId.SonTinh => "CHỌN NHÂN VẬT SƠN TINH",
                        HeroCharacterId.ThanhGiong => "CHỌN NHÂN VẬT THÁNH GIÓNG",
                        _ => "CHUYỂN VỀ CHIẾN BINH RỪNG"
                    };
                }
            }
        }

        private void ShowCombatKit(Sprite portrait, bool unlocked, string title, string lockedTitle,
            string summary, string unlockHint, string normalAttack)
        {
            heroPortrait.sprite = portrait;
            heroPortrait.enabled = portrait != null;
            heroPortrait.color = unlocked ? Color.white : new Color(0.7f, 0.7f, 0.7f, 0.85f);
            heroHeading.text = unlocked ? title : lockedTitle;
            heroSubheading.text = unlocked ? summary : unlockHint;

            var details = new System.Text.StringBuilder(normalAttack.Replace("Chuột phải / J", NormalAttackHint));
            for (int slot = 0; slot < SkillKeys.Length; slot++)
                UpdateSkillPreview(slot, heroController?.GetHeroSkillData(previewHero, slot), details);
            movesDescription.text = details.ToString();
        }

        private void UpdateSkillPreview(int slot, SkillData skill, System.Text.StringBuilder details)
        {
            string key = MobileInputState.Enabled ? $"Ô {slot + 1}" : SkillKeys[slot];
            if (skill != null)
                details.Append("\n<b>").Append(key).Append(" · ").Append(skill.DisplayName)
                    .Append(":</b> ").Append(skill.Description);

            Image icon = skillPreviewIcons[slot];
            icon.sprite = skill != null ? skill.Icon : null;
            icon.enabled = icon.sprite != null;
            skillPreviewLabels[slot].text = key + " · " + (skill != null ? skill.DisplayName : "Ô trống");
        }

        private static string NormalAttackHint => MobileInputState.Enabled ? "Nút ĐÁNH" : "Chuột phải / J";

        private void UpdateHeroCard(Button cardButton, HeroCharacterId heroId, HeroCharacterId activeHero,
            Sprite portrait, string unlockedDesc, string lockedDesc)
        {
            if (cardButton == null)
            {
                return;
            }

            bool unlocked = ThanhGiongHeroController.IsHeroUnlocked(heroId);
            cardButton.transform.Find("Brass").GetComponent<Image>().color =
                previewHero == heroId ? F.Gold : F.Edge;

            TMP_Text stateText = cardButton.transform.Find("State").GetComponent<TMP_Text>();
            TMP_Text descText = cardButton.transform.Find("Desc")?.GetComponent<TMP_Text>();
            if (!unlocked)
            {
                stateText.text = "[CHƯA MỞ KHÓA]";
                stateText.color = F.Muted;
                if (descText != null)
                {
                    descText.text = lockedDesc;
                }
            }
            else
            {
                stateText.text = activeHero == heroId ? "ĐANG DÙNG" :
                    MobileInputState.Enabled ? "CHẠM ĐỂ XEM" : "NHẤN ĐỂ CHỌN";
                stateText.color = activeHero == heroId ? F.Gold : F.Green;
                if (descText != null)
                {
                    descText.text = unlockedDesc;
                }
            }

            Transform iconTr = cardButton.transform.Find("Icon");
            if (iconTr != null)
            {
                Image iconImg = iconTr.GetComponent<Image>();
                if (iconImg != null)
                {
                    iconImg.sprite = portrait;
                    iconImg.enabled = iconImg.sprite != null;
                    iconImg.color = unlocked ? Color.white : new Color(0.6f, 0.6f, 0.6f, 0.8f);
                    iconImg.transform.SetAsLastSibling();
                }
            }
        }

        private void SetStatus(string text)
        {
            if (statusLabel != null)
            {
                statusLabel.text = text;
            }
        }

        private void EnsurePanel()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null || panel != null)
            {
                return;
            }

            panel = new GameObject("HeroSelectionPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvas.transform, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            Transform window = F.Window(EquipmentPanelLayout.CreateSurface(panel),
                "ĐÀI ANH HÙNG", "Chọn anh hùng và xem kỹ năng", Close);
            TMP_Text hints = window.Find("KeyHints").GetComponent<TMP_Text>();
            hints.text = MobileInputState.Enabled ? "Chạm chân dung để xem • Bấm nút chọn để xác nhận đổi nhân vật" :
                "CHUỘT / ENTER  Chọn nhân vật   •   Q / E / R / F  4 Chiêu thức   •   H / ESC  Đóng";
            hints.rectTransform.sizeDelta = new Vector2(1272f, 26f);
            closeButton = window.Find("Close").GetComponent<Button>();

            Transform listFrame = F.Frame(window, "HeroList", 24f, 122f, 380f, 724f, F.Panel);
            F.Text(listFrame, "Heading", "DANH SÁCH NHÂN VẬT", 24f, 16f, 332f, 32f, 22f, F.Gold);

            anDuongVuongCardButton = F.Button(listFrame, "SelectAnDuongVuongCard", "", 22f, 52f, 336f, 96f,
                () => ChooseCard(HeroCharacterId.AnDuongVuong));
            F.Icon(anDuongVuongCardButton.transform, "Icon", AnDuongVuongVisualFactory.GetHeroPortraitSprite(), 10f, 8f, 76f, 76f);
            F.Text(anDuongVuongCardButton.transform, "Name", "AN DƯƠNG VƯƠNG", 98f, 8f, 228f, 28f, 20f, F.Gold);
            F.Text(anDuongVuongCardButton.transform, "Desc", "Nỏ Thần • Nhất Tiễn • Tam Tiễn", 98f, 36f, 228f, 24f, 13f, F.TextColor);
            F.Text(anDuongVuongCardButton.transform, "State", "NHẤN ĐỂ CHỌN", 98f, 62f, 228f, 22f, 14f, F.Green);

            sonTinhCardButton = F.Button(listFrame, "SelectSonTinhCard", "", 22f, 156f, 336f, 96f,
                () => ChooseCard(HeroCharacterId.SonTinh));
            F.Icon(sonTinhCardButton.transform, "Icon", SonTinhVisualFactory.GetHeroPortraitSprite(), 10f, 8f, 76f, 76f);
            F.Text(sonTinhCardButton.transform, "Name", "SƠN TINH", 98f, 8f, 228f, 28f, 20f, F.Gold);
            F.Text(sonTinhCardButton.transform, "Desc", "Đại Thạch • Dâng Núi • Quần Sơn", 98f, 36f, 228f, 24f, 13f, F.TextColor);
            F.Text(sonTinhCardButton.transform, "State", "NHẤN ĐỂ CHỌN", 98f, 62f, 228f, 22f, 14f, F.Green);

            thanhGiongCardButton = F.Button(listFrame, "SelectThanhGiongCard", "", 22f, 260f, 336f, 96f,
                () => ChooseCard(HeroCharacterId.ThanhGiong));
            F.Icon(thanhGiongCardButton.transform, "Icon", ThanhGiongVisualFactory.GetHeroPortraitSprite(), 10f, 8f, 76f, 76f);
            F.Text(thanhGiongCardButton.transform, "Name", "THÁNH GIÓNG", 98f, 8f, 228f, 28f, 20f, F.Gold);
            F.Text(thanhGiongCardButton.transform, "Desc", "Ngựa Sắt • Kiếm Sắt • Tre Ngà", 98f, 36f, 228f, 24f, 13f, F.TextColor);
            F.Text(thanhGiongCardButton.transform, "State", "NHẤN ĐỂ CHỌN", 98f, 62f, 228f, 22f, 14f, F.Green);

            forestCardButton = F.Button(listFrame, "SelectForestWarriorCard", "", 22f, 364f, 336f, 96f,
                () => ChooseCard(HeroCharacterId.ForestWarrior));
            F.Icon(forestCardButton.transform, "Icon", ForestWarriorPortrait, 10f, 8f, 76f, 76f);
            F.Text(forestCardButton.transform, "Name", "CHIẾN BINH RỪNG", 98f, 8f, 228f, 28f, 20f, F.Gold);
            F.Text(forestCardButton.transform, "Desc", "Kiếm Pháp • Kỹ Năng Tự Do", 98f, 36f, 228f, 24f, 13f, F.TextColor);
            F.Text(forestCardButton.transform, "State", "ĐANG DÙNG", 98f, 62f, 228f, 22f, 14f, F.Green);

            if (!MobileInputState.Enabled && ThanhGiongHeroController.UnlockAllHeroesForTesting)
            {
                TMP_Text testModeNote = F.Text(listFrame, "TestModeHint",
                    "Chế độ trình diễn đang mở khóa toàn bộ nhân vật.",
                    24f, 480f, 332f, 100f, 14f, F.Muted);
                testModeNote.alignment = TextAlignmentOptions.TopLeft;
            }

            Transform detailFrame = F.Frame(window, "HeroDetails", 424f, 122f, 888f, 724f, F.Panel);
            F.Medallion(detailFrame, 26f, 24f, 180f, F.Gold);
            heroPortrait = F.Icon(detailFrame, "HeroPortrait", SonTinhVisualFactory.GetHeroPortraitSprite(), 38f, 36f, 156f, 156f);
            heroHeading = F.Text(detailFrame, "HeroHeading", "", 224f, 26f, 640f, 44f, 30f, F.Gold);
            heroSubheading = F.Text(detailFrame, "HeroSubheading", "", 224f, 74f, 640f, 32f, 20f, F.Green);

            for (int i = 0; i < 4; i++)
            {
                Transform badge = F.Frame(detailFrame, "SkillBadge_" + i, 224f + i * 160f, 118f, 150f, 86f, F.Ink);
                skillPreviewIcons[i] = F.Icon(badge, "Icon", SonTinhVisualFactory.GetSkillIcon(i), 8f, 14f, 54f, 54f);
                skillPreviewLabels[i] = F.Text(badge, "Label", SkillKeys[i], 66f, 10f, 78f, 66f, 15f, F.TextColor);
            }

            movesDescription = F.Text(detailFrame, "MovesDescription", "", 28f, 224f, 832f, 380f, 21f, F.TextColor);
            movesDescription.alignment = TextAlignmentOptions.TopLeft;

            confirmButton = F.Button(detailFrame, "ConfirmHeroButton", "CHỌN NHÂN VẬT SƠN TINH",
                28f, 632f, 832f, 64f, ConfirmPreviewedHero, true);
            confirmLabel = confirmButton.GetComponentInChildren<TMP_Text>();

            statusLabel = F.Text(window, "Status", "", 32f, 910f, 1272f, 26f, 17f, F.Gold);
            panel.GetComponent<EquipmentPanelLayout>().ConfigureWindow(window, true, null, statusLabel);
        }

        private void OnDisable()
        {
            Close();
        }

        private void OnDestroy()
        {
            focus.Release();
            GameplayState.ExitModal(this);
            if (panel != null)
            {
                Destroy(panel);
            }
        }
    }
}
