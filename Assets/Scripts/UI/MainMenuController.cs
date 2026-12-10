using TMPro;
using TopDownGame.Core;
using TopDownGame.Online;
using TopDownGame.Player;
using TopDownGame.Save;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TopDownGame.UI
{
    /// <summary>Composes a readable entry screen and protects progress before starting over.</summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private Sprite forestWarriorPortrait;

        [Header("Campaign Prologue")]
        [SerializeField] private Texture2D prologueWaystation;
        [SerializeField] private Texture2D prologueSwamp;
        [SerializeField] private Sprite prologueForgeKeeper;
        [SerializeField] private Sprite prologueLisa;

        private MenuDialog dialog;
        private Button firstButton;
        private Button continueButton;
        private Button startButton;
        private TMP_Text saveSummary;
        private TMP_Text onlineLabel;
        private bool leaving;
        private bool recoveryPromptPending;

        public const float SplashLoadingDuration = 5f;
        public const string GameHeaderTitle = "GAME PHIÊU LƯU 2D";
        public const string GameMainTitle = "VỆ THẦN RỪNG";
        public const string GameSloganText = "Chinh phục mọi khu rừng\nTưng bừng mọi thắng lợi !";
        public const string ContinuePromptText = "Nhấn phím hay chuột bất kì để tiếp tục";

        public static bool SkipSplashOnce { get; set; } = false;
        internal static bool OpenOnlineOnNextMenu { get; set; }
        private static bool hasShownInitialSplash = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            SkipSplashOnce = false;
            OpenOnlineOnNextMenu = false;
            hasShownInitialSplash = false;
        }

        private GameObject splashPanel;
        private Transform menuSurface;
        private Button splashClickCatcher;
        private bool inSplash = true;
        private bool splashReadyToContinue;
        private bool splashTickStarted;
        private float splashElapsedSeconds;
        private float splashLoadProgress;
        private int splashProgressPercent = 1;
        private RectTransform splashFillRect;
        private TMP_Text splashPercentText;
        private TMP_Text splashPromptText;
        private TMP_Text splashStatusText;

        public bool IsInSplash => inSplash;
        public bool IsSplashReadyToContinue => splashReadyToContinue;
        public int SplashProgressPercent => splashProgressPercent;

        private void Awake()
        {
            dialog = gameObject.AddComponent<MenuDialog>();
            SettingsPanel settings = gameObject.AddComponent<SettingsPanel>();
            CloudSavePanel cloud = gameObject.AddComponent<CloudSavePanel>();
            Transform menu = transform.Find("MenuPanel");
            if (menu == null) return;
            FantasyEquipmentUI.Clear(menu);
            RectTransform rect = menu.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            MainMenuArtwork.SetBackground(transform.Find("Background"));
            menuSurface = EquipmentPanelLayout.CreateSurface(menu.gameObject, new Vector2(900, 1080));
            menu.GetComponent<Image>().color = new Color(0.012f, 0.016f, 0.027f, 0.36f);
            Transform frame = FantasyEquipmentUI.Frame(menuSurface, "MainMenuWindow", 590, 80, 740, 920, FantasyEquipmentUI.Ink);
            FantasyEquipmentUI.Text(frame, "Eyebrow", GameHeaderTitle, 55, 30, 630, 32, 22,
                FantasyEquipmentUI.Green, TextAlignmentOptions.Center);
            FantasyEquipmentUI.Text(frame, "Title", GameMainTitle, 40, 66, 660, 78, 52,
                FantasyEquipmentUI.Gold, TextAlignmentOptions.Center);
            FantasyEquipmentUI.Text(frame, "Slogan", GameSloganText, 55, 148, 630, 62, 21,
                FantasyEquipmentUI.TextColor, TextAlignmentOptions.Center);
            FantasyEquipmentUI.Line(frame, 70, 224, 600);
            GameProgressManager progress = GameProgressManager.Instance;
            bool hasSave = progress != null && progress.HasSavedGame;
            saveSummary = FantasyEquipmentUI.Text(frame, "SaveSummary", hasSave
                ? "Đã có tiến trình  •  Cấp " + progress.PlayerLevel + "\nTiếp tục từ sảnh để chuẩn bị chuyến đi."
                : "Hành trình mới đang chờ bạn.\nBắt đầu ở sảnh, chuẩn bị trang bị rồi khám phá khu rừng.",
                65, 240, 610, 70, 20, FantasyEquipmentUI.Muted, TextAlignmentOptions.Center);
            continueButton = FantasyEquipmentUI.Button(frame, "ContinueButton", hasSave ? "TIẾP TỤC" : "TIẾP TỤC  •  CHƯA CÓ TIẾN TRÌNH", 70, 332, 600, 72, ContinueGame, hasSave || progress != null && progress.NeedsSaveRecovery);
            continueButton.interactable = hasSave;
            Button start = FantasyEquipmentUI.Button(frame, "StartButton", "CHƠI MỚI", 70, 422, 600, 72, StartNewGame, !hasSave);
            startButton = start;
            bool phone = MobileInputState.Enabled;
            float settingsY = phone ? 598f : 518f;
            float otherY = phone ? 678f : 598f;
            FantasyEquipmentUI.Button(frame, "SettingsButton", "CÀI ĐẶT", 70, settingsY, 290, 62, () => settings.Open(dialog));
            FantasyEquipmentUI.Button(frame, "HelpButton", "HƯỚNG DẪN", 380, settingsY, 290, 62, dialog.ShowHelp);
            FantasyEquipmentUI.Button(frame, "CloudSaveButton", "ĐÁM MÂY", 70, otherY, 290, 62,
                () => cloud.Open(dialog, RefreshProgressView));
            FantasyEquipmentUI.Button(frame, "QuitButton", "THOÁT GAME", 380, otherY, 290, 62, QuitGame);
            var online = GetComponent<OnlineLobbyUI>();
            if (online != null)
            {
                Button onlineButton = FantasyEquipmentUI.Button(frame, "OnlineButton", OnlineButtonLabel(phone),
                    70, phone ? 518 : 682, 600, 62, () =>
                {
                    if (!inSplash && !leaving) online.Open();
                });
                onlineLabel = onlineButton.GetComponentInChildren<TMP_Text>();
            }
            if (GestureCameraSession.IsSupported)
                MainMenuArtwork.Action(frame, "GestureCameraButton", "ĐIỀU KHIỂN TAY",
                    MainMenuArtwork.Icon.Hand, 70, 762, 600, 62, OpenGestureCamera, compact: true);
            string controls = phone
                ? "Kéo cần trái để di chuyển  •  Giữ ĐÁNH để đánh\nChạm ô kỹ năng để sử dụng\nĐến gần NPC, cửa hoặc rương rồi chạm TƯƠNG TÁC"
                : "WASD / Chuột trái: di chuyển  •  J / Chuột phải: đánh\nI: hành trang  •  P: tiềm năng  •  K: kỹ năng\nE ưu tiên tương tác khi ở gần đối tượng";
            FantasyEquipmentUI.Text(frame, "Controls", controls,
                55, GestureCameraSession.IsSupported ? 824 : 755, 630, 85, 20, FantasyEquipmentUI.Muted, TextAlignmentOptions.Center);
            if (phone)
                FantasyEquipmentUI.Text(frame, "Version", "Phiên bản " + Application.version, 55, 854, 630, 28,
                    18, FantasyEquipmentUI.Muted, TextAlignmentOptions.Center);
            firstButton = hasSave ? continueButton : start;
            foreach (Button button in frame.GetComponentsInChildren<Button>())
            {
                TMP_Text label = button.GetComponentInChildren<TMP_Text>();
                EquipmentPanelLayout.StyleText(label, 24);
            }
            RefreshProgressView();
            recoveryPromptPending = progress != null && progress.NeedsSaveRecovery;

            bool shouldShowSplash = !SkipSplashOnce && !hasShownInitialSplash && !GamePreferences.IsAutomatedTestRun;
            SkipSplashOnce = false;

            if (shouldShowSplash)
            {
                hasShownInitialSplash = true;
                ShowSplashScreen();
            }
            else
            {
                inSplash = false;
                splashReadyToContinue = false;
                if (menuSurface != null)
                {
                    menuSurface.gameObject.SetActive(true);
                }
            }
        }

        private void OpenGestureCamera()
        {
            if (inSplash || leaving || GameplayState.IsInputBlocked) return;
            var receiver = GestureInputReceiver.GetOrCreate();
            GestureCameraPanel.Show(dialog, receiver.GetComponent<GestureCameraSession>());
        }

        /// <summary>
        /// Displays or restarts the initial 5-second Loading screen (1% -> 100%),
        /// then waits for any keyboard key or mouse button press to enter the Main Menu.
        /// </summary>
        public void ShowSplashScreen()
        {
            Transform menu = transform.Find("MenuPanel");
            if (menu == null)
            {
                return;
            }

            if (splashPanel != null)
            {
                Destroy(splashPanel);
            }

            inSplash = true;
            splashReadyToContinue = false;
            splashTickStarted = false;
            splashElapsedSeconds = 0f;
            splashLoadProgress = 0.01f;
            splashProgressPercent = 1;
            BuildSplashScreen(menu);
            ApplySplashProgressVisual(1, 0.01f);
        }

        private void BuildSplashScreen(Transform parent)
        {
            splashPanel = new GameObject("SplashScreenRoot", typeof(RectTransform), typeof(CanvasGroup));
            splashPanel.transform.SetParent(parent, false);
            RectTransform splashRect = splashPanel.GetComponent<RectTransform>();
            splashRect.anchorMin = Vector2.zero;
            splashRect.anchorMax = Vector2.one;
            splashRect.offsetMin = splashRect.offsetMax = Vector2.zero;

            // Fullscreen click catcher (only transitions once loading has reached 100%)
            splashClickCatcher = splashPanel.AddComponent<Button>();
            splashClickCatcher.transition = Selectable.Transition.None;
            splashClickCatcher.onClick.AddListener(OnSplashClickCatcherPressed);
            Image bg = splashPanel.AddComponent<Image>();
            bg.color = new Color(0.015f, 0.02f, 0.035f, 0.98f);
            splashClickCatcher.targetGraphic = bg;
            splashClickCatcher.interactable = false;

            Transform surface = EquipmentPanelLayout.CreateSurface(splashPanel, new Vector2(1000, 1080));

            // Title & Slogan Banner (fits cleanly within 1000x1080 safe design bounds)
            FantasyEquipmentUI.Text(surface, "SplashEyebrow", GameHeaderTitle,
                460, 200, 1000, 44, 28, FantasyEquipmentUI.Green, TextAlignmentOptions.Center);
            FantasyEquipmentUI.Text(surface, "SplashTitle", GameMainTitle,
                460, 250, 1000, 106, 72, FantasyEquipmentUI.Gold, TextAlignmentOptions.Center);
            FantasyEquipmentUI.Text(surface, "SplashSubtitle", GameSloganText,
                460, 368, 1000, 82, 26, FantasyEquipmentUI.TextColor, TextAlignmentOptions.Center);

            FantasyEquipmentUI.Line(surface, 660, 474, 600);

            // Loading Progress Section (1% -> 100% over 5 seconds)
            FantasyEquipmentUI.Text(surface, "LoadingHeader", "LOADING",
                660, 616, 360, 34, 22, FantasyEquipmentUI.Gold, TextAlignmentOptions.MidlineLeft);
            splashPercentText = FantasyEquipmentUI.Text(surface, "LoadingPercent", "1%",
                1020, 616, 240, 34, 24, FantasyEquipmentUI.Gold, TextAlignmentOptions.MidlineRight);
            splashPercentText.fontStyle = FontStyles.Bold;

            Transform track = FantasyEquipmentUI.Frame(surface, "LoadingTrack", 660, 656, 600, 26, FantasyEquipmentUI.Ink);
            Image fillImage = FantasyEquipmentUI.Box(track, "LoadingFill", 3, 3, 5.94f, 20, FantasyEquipmentUI.Gold);
            splashFillRect = fillImage.rectTransform;

            splashStatusText = FantasyEquipmentUI.Text(surface, "LoadingStatus", "Đang tải tài nguyên... 1%",
                460, 694, 1000, 36, 20, FantasyEquipmentUI.Muted, TextAlignmentOptions.Center);

            // Press Any Key / Mouse Prompt (hidden until 5s loading completes at 100%)
            string prompt = MobileInputState.Enabled ? "Chạm màn hình để tiếp tục" : ContinuePromptText;
            splashPromptText = FantasyEquipmentUI.Text(surface, "PressPrompt", prompt,
                460, 746, 1000, 52, 26, FantasyEquipmentUI.Gold, TextAlignmentOptions.Center);
            splashPromptText.fontStyle = FontStyles.Bold;
            splashPromptText.gameObject.SetActive(false);

            if (menuSurface != null)
            {
                menuSurface.gameObject.SetActive(false);
            }
        }

        private void OnSplashClickCatcherPressed()
        {
            if (splashReadyToContinue)
            {
                DismissSplash();
            }
        }

        private void Start()
        {
            if (!inSplash)
            {
                firstButton?.Select();
            }
        }

        private void Update()
        {
            if (inSplash)
            {
                UpdateSplashScreen();
                return;
            }

            TryShowPendingRecovery();
            if (OpenOnlineOnNextMenu && !GameplayState.IsInputBlocked && !GameplayState.ModalClosedThisFrame)
            {
                OpenOnlineOnNextMenu = false;
                GetComponent<OnlineLobbyUI>()?.Open();
            }
            if (onlineLabel != null)
            {
                string label = OnlineButtonLabel(MobileInputState.Enabled);
                if (onlineLabel.text != label) onlineLabel.text = label;
            }
        }

        private static string OnlineButtonLabel(bool phone)
        {
            OnlineSession session = OnlineSession.Instance;
            int invites = session?.State.incoming.Length ?? 0;
            if (invites > 0) return $"CHƠI TRỰC TUYẾN  ({invites})";
            return phone && session?.IsAuthenticated != true ? "ĐĂNG NHẬP / TẠO TÀI KHOẢN ONLINE" : "CHƠI TRỰC TUYẾN";
        }

        private void UpdateSplashScreen()
        {
            if (!splashReadyToContinue)
            {
                if (!splashTickStarted)
                {
                    // Absorb initial PlayMode/scene-load startup frame hitch so the bar visibly starts at 1%
                    splashTickStarted = true;
                    ApplySplashProgressVisual(1, 0.01f);
                    return;
                }

                splashElapsedSeconds = Mathf.Min(
                    SplashLoadingDuration,
                    splashElapsedSeconds + Mathf.Max(0f, Time.unscaledDeltaTime));

                float normalized = Mathf.Clamp01(splashElapsedSeconds / SplashLoadingDuration);
                int percent = splashElapsedSeconds >= SplashLoadingDuration
                    ? 100
                    : Mathf.Clamp(1 + Mathf.FloorToInt(normalized * 99f), 1, 99);
                float fillRatio = Mathf.Lerp(0.01f, 1f, normalized);
                ApplySplashProgressVisual(percent, fillRatio);

                if (splashElapsedSeconds >= SplashLoadingDuration)
                {
                    CompleteSplashLoading();
                }
            }
            else
            {
                // Pulsing highlight animation on "Nhấn phím hay chuột bất kì để tiếp tục"
                if (splashPromptText != null)
                {
                    float alpha = 0.42f + Mathf.PingPong(Time.unscaledTime * 1.4f, 0.58f);
                    Color c = FantasyEquipmentUI.Gold;
                    c.a = alpha;
                    splashPromptText.color = c;
                }

                if (WasAnyKeyOrMousePressedThisFrame())
                {
                    DismissSplash();
                }
            }
        }

        private void ApplySplashProgressVisual(int percent, float fillRatio)
        {
            splashProgressPercent = Mathf.Clamp(percent, 1, 100);
            splashLoadProgress = Mathf.Clamp01(fillRatio);

            if (splashFillRect != null)
            {
                splashFillRect.sizeDelta = new Vector2(splashLoadProgress * 594f, 20f);
            }

            if (splashPercentText != null)
            {
                splashPercentText.text = splashProgressPercent + "%";
            }

            if (splashStatusText != null)
            {
                splashStatusText.text = splashProgressPercent < 35
                    ? "Đang khởi tạo tài nguyên đại ngàn... " + splashProgressPercent + "%"
                    : splashProgressPercent < 75
                        ? "Đang nạp bản đồ, kỹ năng và anh hùng... " + splashProgressPercent + "%"
                        : splashProgressPercent < 100
                            ? "Đang hoàn tất chuẩn bị phiêu lưu... " + splashProgressPercent + "%"
                            : "Hoàn tất tải 100%!";
            }
        }

        private void CompleteSplashLoading()
        {
            splashReadyToContinue = true;
            ApplySplashProgressVisual(100, 1f);
            if (splashClickCatcher != null)
            {
                splashClickCatcher.interactable = true;
            }
            if (splashPromptText != null)
            {
                splashPromptText.gameObject.SetActive(true);
            }
        }

        private static bool WasAnyKeyOrMousePressedThisFrame()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            {
                return true;
            }

            if (Mouse.current != null &&
                (Mouse.current.leftButton.wasPressedThisFrame ||
                 Mouse.current.rightButton.wasPressedThisFrame ||
                 Mouse.current.middleButton.wasPressedThisFrame ||
                 Mouse.current.forwardButton.wasPressedThisFrame ||
                 Mouse.current.backButton.wasPressedThisFrame))
            {
                return true;
            }

            if (Touchscreen.current != null &&
                Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                return true;
            }

            if (Gamepad.current != null &&
                (Gamepad.current.buttonSouth.wasPressedThisFrame ||
                 Gamepad.current.buttonNorth.wasPressedThisFrame ||
                 Gamepad.current.buttonEast.wasPressedThisFrame ||
                 Gamepad.current.buttonWest.wasPressedThisFrame ||
                 Gamepad.current.startButton.wasPressedThisFrame ||
                 Gamepad.current.selectButton.wasPressedThisFrame ||
                 Gamepad.current.leftShoulder.wasPressedThisFrame ||
                 Gamepad.current.rightShoulder.wasPressedThisFrame))
            {
                return true;
            }

            return false;
        }

        public void DismissSplash()
        {
            if (!inSplash) return;
            inSplash = false;
            splashReadyToContinue = false;
            if (splashPanel != null)
            {
                splashPanel.SetActive(false);
            }
            if (menuSurface != null)
            {
                menuSurface.gameObject.SetActive(true);
            }
            firstButton?.Select();
            TryShowPendingRecovery();
        }

        private void TryShowPendingRecovery()
        {
            if (!recoveryPromptPending || GameplayState.IsInputBlocked) return;
            recoveryPromptPending = false;
            ShowSaveRecovery();
        }

        private void RefreshProgressView()
        {
            if (saveSummary == null || continueButton == null) return;
            var progress = GameProgressManager.Instance;
            bool needsRecovery = progress != null && progress.NeedsSaveRecovery;
            bool hasSave = progress != null && progress.HasSavedGame;
            saveSummary.text = needsRecovery
                ? "Tiến trình hiện tại chưa đọc được.\nKiểm tra phương án khôi phục trước khi tiếp tục."
                : hasSave ? (progress.LoadStatus == ProgressLoadStatus.Recovered ? "Đã khôi phục tiến trình" : "Đã có tiến trình") +
                    "  •  Cấp " + progress.PlayerLevel + "\nTiếp tục từ sảnh để chuẩn bị chuyến đi."
                : "Hành trình mới đang chờ bạn.\nBắt đầu ở sảnh, chuẩn bị trang bị rồi khám phá khu rừng.";
            saveSummary.color = needsRecovery ? FantasyEquipmentUI.Gold : FantasyEquipmentUI.Muted;
            continueButton.GetComponentInChildren<TMP_Text>().text = needsRecovery ? "KIỂM TRA TIẾN TRÌNH"
                : hasSave ? "TIẾP TỤC" : "TIẾP TỤC  •  CHƯA CÓ TIẾN TRÌNH";
            continueButton.interactable = hasSave || needsRecovery;
            firstButton = hasSave || needsRecovery ? continueButton : startButton;
        }

        public void ContinueGame()
        {
            if (!isActiveAndEnabled || leaving || GameplayState.IsInputBlocked) return;
            GameProgressManager progress = GameProgressManager.Instance;
            if (progress == null) return;
            if (!progress.LoadProgress())
            {
                RefreshProgressView();
                ShowSaveRecovery();
                return;
            }
            leaving = true;
            SceneManager.LoadScene("Lobby");
        }

        public void StartNewGame()
        {
            if (!isActiveAndEnabled || leaving || GameplayState.IsInputBlocked) return;
            if (GameProgressManager.Instance != null && GameProgressManager.Instance.HasStoredProgress)
            {
                string body = GameProgressManager.Instance.NeedsSaveRecovery
                    ? "Tiến trình hiện tại chưa đọc được. Bạn có thể hủy và kiểm tra phương án khôi phục.\n\nChơi mới bắt đầu lại từ cấp 1 với 2.500 vàng; bản dự phòng cũng sẽ bắt đầu theo hành trình mới.\n\nBản dữ liệu lỗi gần nhất được giữ riêng để kiểm tra, nhưng game không đảm bảo đọc lại được. Chọn Hủy hoặc nhấn Esc để giữ nguyên mọi dữ liệu."
                    : "Bạn đang có tiến trình đã lưu.\n\nChơi mới sẽ thay thế cấp độ, vàng, trang bị, kỹ năng và các vùng đã mở khóa.\n\nKhông thể hoàn tác trong game. Chọn Hủy hoặc nhấn Esc để giữ nguyên tiến trình.";
                dialog.Show("BẮT ĐẦU LẠI?", body,
                    "CHỌN NHÂN VẬT", ShowNewGameHeroPicker);
                return;
            }
            ShowNewGameHeroPicker();
        }

        private void ShowNewGameHeroPicker()
        {
            if (!isActiveAndEnabled || leaving || GameplayState.IsInputBlocked) return;
            HeroCharacterId? selectedHero = null;
            Button firstCard = null;
            dialog.ShowContent("CHỌN NHÂN VẬT", frame =>
            {
                FantasyEquipmentUI.Text(frame, "HeroPickerGuide",
                    "Chọn nhân vật khởi đầu và xem phong cách chiến đấu của họ.",
                    55, 120, 950, 50, 23, FantasyEquipmentUI.Muted, TextAlignmentOptions.Center);
                TMP_Text selection = FantasyEquipmentUI.Text(frame, "HeroPickerSelection",
                    "Chạm hoặc nhấp vào một chân dung để chọn.",
                    55, 645, 950, 46, 23, FantasyEquipmentUI.Gold, TextAlignmentOptions.Center);
                Button begin = FantasyEquipmentUI.Button(frame, "BeginHeroAdventure", "VÀO HÀNH TRÌNH",
                    545, 750, 460, 60, () =>
                    {
                        if (!frame.gameObject.activeInHierarchy || !selectedHero.HasValue ||
                            !ThanhGiongHeroController.CanStartNewGameWith(selectedHero.Value) || GameplayState.IsBlockedByOther(dialog)) return;
                        HeroCharacterId hero = selectedHero.Value;
                        dialog.Close();
                        CampaignPrologue.Show(dialog, prologueWaystation, prologueSwamp, prologueForgeKeeper,
                            prologueLisa, () => ConfirmNewGame(hero));
                    }, true);
                begin.interactable = false;

                Image activeBorder = null;
                Button AddHeroCard(HeroCharacterId hero, string name, string style, Sprite sprite, float left)
                {
                    Image border = null;
                    bool available = ThanhGiongHeroController.CanStartNewGameWith(hero);
                    Button card = FantasyEquipmentUI.Button(frame, "Pick" + hero, name,
                        left, 202, 182, 402, () =>
                        {
                            if (!frame.gameObject.activeInHierarchy || GameplayState.IsBlockedByOther(dialog)) return;
                            if (activeBorder != null) activeBorder.color = FantasyEquipmentUI.Edge;
                            activeBorder = border;
                            activeBorder.color = FantasyEquipmentUI.Gold;
                            selectedHero = available ? hero : null;
                            selection.text = available ? "Đã chọn " + name :
                                "Mở khóa " + name + " · " + ThanhGiongHeroController.UnlockHint(hero);
                            begin.interactable = available;
                        });
                    border = card.transform.Find("Brass").GetComponent<Image>();
                    var label = card.GetComponentInChildren<TMP_Text>();
                    label.rectTransform.anchoredPosition = new Vector2(8f, -257f);
                    label.rectTransform.sizeDelta = new Vector2(166f, 68f);
                    Image portrait = FantasyEquipmentUI.Icon(card.transform, "Portrait", sprite, 8, 12, 166, 238);
                    if (!available)
                        portrait.color = FantasyEquipmentUI.Muted;
                    FantasyEquipmentUI.Text(card.transform, "CombatStyle", available ? style : "Chưa mở khóa",
                        8, 331, 166, 59, 19, FantasyEquipmentUI.Muted, TextAlignmentOptions.Center);
                    return card;
                }

                firstCard = AddHeroCard(HeroCharacterId.ForestWarrior, "Chiến Binh Rừng",
                    "Kiếm thuật linh hoạt", forestWarriorPortrait != null
                        ? forestWarriorPortrait
                        : ForestWarriorVisualFactory.GetHeroPortraitSprite(), 146);
                AddHeroCard(HeroCharacterId.ThanhGiong, "Thánh Gióng",
                    "Kiếm sắt và xung phong", ThanhGiongVisualFactory.GetHeroPortraitSprite(), 338);
                AddHeroCard(HeroCharacterId.SonTinh, "Sơn Tinh",
                    "Quyền đá và địa chấn", SonTinhVisualFactory.GetHeroPortraitSprite(), 530);
                AddHeroCard(HeroCharacterId.AnDuongVuong, "An Dương Vương",
                    "Nỏ thần tầm xa", AnDuongVuongVisualFactory.GetHeroPortraitSprite(), 722);
            }, "HỦY", hasConfirmation: true);
            firstCard?.Select();
        }

        private void ConfirmNewGame(HeroCharacterId hero)
        {
            GameProgressManager progress = GameProgressManager.Instance;
            if (!isActiveAndEnabled || leaving || GameplayState.IsInputBlocked || progress == null ||
                !ThanhGiongHeroController.CanStartNewGameWith(hero)) return;
            progress.BeginNewGame(hero);
            leaving = true;
            SceneManager.LoadScene("Lobby");
        }

        private void ShowSaveRecovery()
        {
            var progress = GameProgressManager.Instance;
            if (!isActiveAndEnabled || leaving || GameplayState.IsInputBlocked || progress == null || !progress.NeedsSaveRecovery) return;
            bool canRecover = progress.TryGetBackupSummary(out int level, out int savedGold, out string revision);
            string body = "Game không đọc được tiến trình hiện tại. Dữ liệu gốc vẫn được giữ nguyên; chưa có thay đổi nào được ghi đè.\n\n" +
                (canRecover ? "Có bản dự phòng hợp lệ: Cấp " + level + "  •  " + savedGold.ToString("N0") + " vàng.\nKhôi phục có thể lùi về lần lưu trước và bỏ phần tiến trình mới hơn.\n\nSau khi khôi phục, chọn Tiếp tục để trở về sảnh. Bản dữ liệu lỗi gần nhất được giữ riêng để kiểm tra."
                : "Hiện không có bản dự phòng đọc được. Bạn có thể để sau để giữ nguyên dữ liệu, hoặc quay lại menu chọn Chơi mới và xác nhận bắt đầu lại.\n\nGame không tự tạo hành trình mới hoặc xóa tiến trình lỗi.");
            dialog.Show("KHÔNG ĐỌC ĐƯỢC TIẾN TRÌNH", body,
                canRecover ? "KHÔI PHỤC BẢN DỰ PHÒNG" : null,
                canRecover ? (UnityEngine.Events.UnityAction)(() => RestoreSave(revision)) : null, "ĐỂ SAU — GIỮ NGUYÊN");
        }

        private void RestoreSave(string expectedRevision)
        {
            if (!isActiveAndEnabled || leaving || GameplayState.IsInputBlocked) return;
            var progress = GameProgressManager.Instance;
            if (progress == null) return;
            bool restored = progress.TryRestoreBackup(expectedRevision);
            RefreshProgressView();
            firstButton?.Select();
            if (!restored) ShowSaveRecovery();
        }

        private void OnDisable()
        {
            recoveryPromptPending = false;
            dialog?.Close();
        }

        public void QuitGame()
        {
            if (!isActiveAndEnabled || leaving || GameplayState.IsInputBlocked) return;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
