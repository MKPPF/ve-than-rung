using System.Collections;
using TMPro;
using TopDownGame.Core;
using TopDownGame.Online;
using TopDownGame.Player;
using TopDownGame.Save;
using UnityEngine;
using UnityEngine.UI;

namespace TopDownGame.UI
{
    /// <summary>The safe hub needs location, resources and interaction hints, not oversized combat skill cards.</summary>
    public sealed class LobbyHUD : MonoBehaviour
    {
        private PlayerStats stats;
        private PlayerInteraction interaction;
        private TMP_Text resources, prompt;
        private TMP_Text onlineLabel;
        private GameObject root;
        private float nextRefresh;

        private IEnumerator Start()
        {
            PlayerAutomationUI.Ensure(gameObject);
            HeroSelectionUI heroPicker = HeroSelectionUI.Ensure(GetComponentInParent<Canvas>());
            GameObject player = GameObject.FindWithTag("Player");
            stats = player != null ? player.GetComponent<PlayerStats>() : null;
            interaction = player != null ? player.GetComponent<PlayerInteraction>() : null;
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) yield break;
            root = new GameObject("LobbyHUDRoot", typeof(RectTransform));
            root.transform.SetParent(canvas.transform, false);
            root.transform.SetAsFirstSibling();
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            bool phone = MobileInputState.Enabled;
            if (phone) MobileSafeArea.Fit(rect);
            else
            {
                Transform pauseFrame = FantasyEquipmentUI.Frame(rect, "TopLeftPauseButton", 22, 22, 56, 56, FantasyEquipmentUI.Ink);
                Button pauseBtn = pauseFrame.gameObject.AddComponent<Button>();
                Image pauseFace = pauseFrame.Find("Inset").GetComponent<Image>();
                pauseFrame.GetComponent<Image>().raycastTarget = true;
                pauseBtn.targetGraphic = pauseFace;
                EquipmentPanelLayout.StyleButton(pauseBtn);
                pauseBtn.onClick.AddListener(() =>
                {
                    PauseMenu pauseMenu = Object.FindAnyObjectByType<PauseMenu>();
                    if (pauseMenu != null) pauseMenu.Toggle();
                });
                MainMenuArtwork.AddLobbyIllustration(pauseFrame, 7, 7, 7, 42);
            }

            float left = phone ? 22 : 86;
            Transform card = FantasyEquipmentUI.Frame(rect, "LocationCard", left, 22, 320, 122,
                new Color(0.08f,0.12f,0.13f,0.94f));
            FantasyEquipmentUI.Text(card, "Location", "TRẠM NGHỈ TÁN RỪNG", 16, 12, 288, 32, 24, FantasyEquipmentUI.Gold).enableAutoSizing = false;
            resources = FantasyEquipmentUI.Text(card, "Resources", "", 16, 49, 288, 62, 22);
            resources.enableAutoSizing = false;
            var online = canvas.GetComponent<OnlineLobbyUI>();
            if (online != null)
            {
                Button button = FantasyEquipmentUI.Button(rect, "OnlineButton", phone ? "TÀI KHOẢN ONLINE" : "TRỰC TUYẾN",
                    left, 154, phone ? 320 : 258, 52, online.Open);
                onlineLabel = button.GetComponentInChildren<TMP_Text>();
            }
            if (phone && heroPicker != null)
                FantasyEquipmentUI.Button(rect, "PickLobbyHero", "ĐỔI NHÂN VẬT", left, 214, 320, 52, heroPicker.Open);
            var promptRect = FantasyEquipmentUI.Rect(rect, "Prompt", 0,0,700,76);
            promptRect.anchorMin = promptRect.anchorMax = promptRect.pivot = new Vector2(0.5f,0);
            promptRect.anchoredPosition = new Vector2(0,28);
            var backdrop = promptRect.gameObject.AddComponent<Image>();
            backdrop.color = new Color(0.04f,0.08f,0.09f,0.82f);
            backdrop.raycastTarget = false;
            prompt = FantasyEquipmentUI.Text(promptRect, "Label", "", 10,6,680,64,22,
                Color.white, TextAlignmentOptions.Center);
            prompt.enableAutoSizing = false;
        }

        private void Update()
        {
            if (resources == null || prompt == null) return;
            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 0.25f;
                resources.text = "Cấp " + (stats != null ? stats.Level : 1) +
                    "   •   " + (stats != null ? stats.Gold.ToString("N0") : "0") +
                    " vàng\nTinh hoa: " + (GameProgressManager.Instance != null ? GameProgressManager.Instance.HunterEssence : 0);
                if (onlineLabel != null)
                {
                    int invites = OnlineSession.Instance?.State.incoming.Length ?? 0;
                    string label = invites > 0 ? $"TRỰC TUYẾN  ({invites})" :
                        MobileInputState.Enabled && OnlineSession.Instance?.IsAuthenticated != true ? "TÀI KHOẢN ONLINE" : "TRỰC TUYẾN";
                    if (onlineLabel.text != label) onlineLabel.text = label;
                }
            }
            bool hasTarget = interaction != null && interaction.HasTarget;
            prompt.transform.parent.gameObject.SetActive(!MobileInputState.Enabled || hasTarget);
            prompt.text = hasTarget ? interaction.CurrentPrompt :
                "WASD / Chuột trái: di chuyển\nE: tương tác  •  H: Nhân vật  •  G: Dùng nhanh  •  M: Ngựa";
        }

        private void LateUpdate()
        {
            if (root != null && MobileInputState.Enabled) MobileSafeArea.Fit((RectTransform)root.transform);
        }

        private void OnDestroy()
        {
            if (root != null) Destroy(root);
        }
    }
}
