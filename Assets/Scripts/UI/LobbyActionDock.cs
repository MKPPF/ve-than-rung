using System.Collections.Generic;
using TMPro;
using TopDownGame.Core;
using TopDownGame.Player;
using TopDownGame.Save;
using TopDownGame.Skills;
using UnityEngine;
using UnityEngine.UI;

namespace TopDownGame.UI
{
    /// <summary>Places the lobby's existing actions on an illustrated quickbar within the clear space beside the minimap.</summary>
    internal sealed class LobbyActionDock
    {
        private const float TileWidth = 124f;
        private const float TileHeight = 110f;
        private const float Step = 132f;
        private const int PartyActions = 4;
        private const int ActionCount = 7;
        private const float BottomMargin = 22f;
        private static readonly string[] Labels =
            { "Túi đồ", "Tiềm năng", "Kỹ năng", "Nâng đồ", "Tự đánh", "Tự nhặt", "Cử chỉ tay" };

        private readonly Canvas canvas;
        private readonly Button[] buttons = new Button[ActionCount];
        private readonly TMP_Text[] badges = new TMP_Text[ActionCount];
        private readonly PlayerStats stats;
        private readonly PlayerCombat combat;
        private readonly SkillInventory skills;
        private readonly MiniMapController minimap;
        private RectTransform automation;
        private RectTransform statusBacking;
        private TMP_Text status;
        private GestureInputReceiver receiver;
        private GestureCameraSession cameraSession;

        public LobbyActionDock(Canvas canvas)
        {
            this.canvas = canvas;
            minimap = canvas.GetComponent<MiniMapController>();
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                stats = player.GetComponent<PlayerStats>();
                combat = player.GetComponent<PlayerCombat>();
                skills = player.GetComponent<SkillInventory>();
            }
        }

        public void Layout(float preferredScale, string[] playerActions, string[] automaticActions, List<Button> navigation)
        {
            var canvasRect = (RectTransform)canvas.transform;
            Rect client = canvasRect.rect;
            float width = (ActionCount - 1) * Step + TileWidth;
            float mapLeft = client.xMax - 340f * preferredScale;
            if (minimap != null && minimap.Panel != null)
            {
                var map = minimap.Panel;
                float mapRight = canvasRect.InverseTransformPoint(map.position).x;
                // The minimap scales later in the frame, so reserve its final width now.
                mapLeft = mapRight - map.rect.width * Mathf.Max(map.localScale.x, preferredScale);
            }
            const float rightGap = 42f;
            float scale = Mathf.Clamp((mapLeft - rightGap - client.xMin - 22f) / width, 0.42f, preferredScale);
            float halfWidth = width * scale / 2;
            float center = Mathf.Clamp(client.center.x, client.xMin + 22f + halfWidth, mapLeft - rightGap - halfWidth);
            float centerOffset = center - client.center.x;
            float left = centerOffset - halfWidth;
            float top = BottomMargin + TileHeight * scale;
            Vector2 bottomCenter = new Vector2(0.5f, 0);

            for (int i = 0; i < playerActions.Length; i++)
            {
                var rect = canvas.transform.Find(playerActions[i]) as RectTransform;
                if (rect == null) continue;
                rect.anchorMin = rect.anchorMax = bottomCenter;
                rect.pivot = new Vector2(0, 1);
                rect.localScale = Vector3.one * scale;
                rect.anchoredPosition = new Vector2(left + i * Step * scale, top);
                Bind(rect, i);
            }

            float statusHeight = 0;
            if (automation == null && canvas.transform.Find("AutomationControls") is RectTransform found)
            {
                automation = found;
                status = automation.Find("GestureStatus").GetComponent<TMP_Text>();
                statusBacking = (RectTransform)automation.Find("GestureHintBacking");
                automation.Find("NavigationHint").gameObject.SetActive(false);
                automation.Find("NavigationHintBacking").gameObject.SetActive(false);
                receiver = Object.FindAnyObjectByType<GestureInputReceiver>();
                cameraSession = receiver != null ? receiver.GetComponent<GestureCameraSession>() : null;
            }

            if (automation != null)
            {
                automation.anchorMin = automation.anchorMax = bottomCenter;
                automation.pivot = new Vector2(0, 1);
                automation.localScale = Vector3.one * scale;
                automation.anchoredPosition = new Vector2(left + PartyActions * Step * scale, top);
                automation.sizeDelta = new Vector2(2 * Step + TileWidth, TileHeight);
                for (int i = 0; i < automaticActions.Length; i++)
                {
                    var rect = (RectTransform)automation.Find(automaticActions[i]);
                    rect.anchoredPosition = new Vector2(i * Step, 0);
                    Bind(rect, PartyActions + i);
                }
                statusHeight = LayoutStatus(width);
            }

            if (canvas.transform.Find("LobbyHUDRoot/Prompt") is RectTransform prompt)
            {
                prompt.anchoredPosition = new Vector2(centerOffset, top + (statusHeight + 12) * scale);
                prompt.localScale = Vector3.one * Mathf.Min(preferredScale, (mapLeft - 20 - center) / 350f);
            }

            RefreshBadges();
            foreach (Button button in buttons)
                if (button != null && button.IsActive() && button.IsInteractable()) navigation.Add(button);

            for (int i = 0; i < navigation.Count; i++)
            {
                navigation[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = i > 0 ? navigation[i - 1] : null,
                    selectOnRight = i + 1 < navigation.Count ? navigation[i + 1] : null
                };
            }
        }

        private void Bind(RectTransform rect, int index)
        {
            Button button = rect.GetComponent<Button>();
            if (button == null || buttons[index] == button) return;
            buttons[index] = button;
            rect.sizeDelta = new Vector2(TileWidth, TileHeight);
            if (index < PartyActions) MainMenuArtwork.SetEmphasis(button, false);
            Resize(rect.Find("Brass"), TileWidth - 4, TileHeight - 4);
            Resize(rect.Find("Inset"), TileWidth - 8, TileHeight - 8);
            Resize(rect.Find("Highlight"), TileWidth - 10, 1);
            rect.Find("Label").gameObject.SetActive(false);
            MainMenuArtwork.AddLobbyIllustration(rect, index, (TileWidth - 62f) / 2, 9, 62);
            TMP_Text label = FantasyEquipmentUI.Text(rect, "ActionCaption", Labels[index], 3, 72, TileWidth - 6, 36, 21,
                MainMenuArtwork.Parchment, TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = false;
            if (index == 0) return;
            TMP_Text badge = FantasyEquipmentUI.Text(rect, "ActionBadge", "", 60, 4, 57, 32, 21,
                FantasyEquipmentUI.Gold, TextAlignmentOptions.MidlineRight);
            badge.enableAutoSizing = false;
            badges[index] = badge;
        }

        private float LayoutStatus(float width)
        {
            bool show = receiver != null && (receiver.ControlEnabled || (cameraSession != null && cameraSession.HasError));
            status.gameObject.SetActive(show);
            statusBacking.gameObject.SetActive(show);
            if (!show) return 0;

            status.fontSize = 22;
            status.enableAutoSizing = false;
            status.alignment = TextAlignmentOptions.TopLeft;
            float dockWidth = width;
            width = Mathf.Min(600f, width);
            float height = Mathf.Max(43, status.GetPreferredValues(status.text, width - 24, 0).y + 16);
            float left = dockWidth - width - PartyActions * Step;
            statusBacking.anchoredPosition = new Vector2(left, height + 8);
            statusBacking.sizeDelta = new Vector2(width, height);
            Resize(statusBacking.Find("Brass"), width - 4, height - 4);
            Resize(statusBacking.Find("Inset"), width - 8, height - 8);
            Resize(statusBacking.Find("Highlight"), width - 10, 1);
            status.rectTransform.anchoredPosition = new Vector2(left + 12, height);
            status.rectTransform.sizeDelta = new Vector2(width - 24, height - 16);
            return height + 8;
        }

        private void RefreshBadges()
        {
            int points = stats != null ? stats.AvailablePotentialPoints : 0;
            SetBadge(1, points > 0 ? "+" + FormatCount(points) : "", FantasyEquipmentUI.Gold);
            SetBadge(2, skills != null ? FormatCount(skills.OwnedSkills.Count) : "", FantasyEquipmentUI.Gold);
            var progress = GameProgressManager.Instance;
            SetBadge(3, progress != null ? FormatCount(progress.HunterEssence) : "", FantasyEquipmentUI.Gold);
            SetToggle(4, combat != null && combat.AutoAttackEnabled);
            SetToggle(5, PlayerAutomationState.AutoPickupEnabled);
            SetToggle(6, receiver != null && receiver.ControlEnabled);
        }

        private static string FormatCount(int count) => count > 9999 ? "10k+" : count.ToString();

        private void SetToggle(int index, bool on) =>
            SetBadge(index, on ? "BẬT" : "TẮT", on ? FantasyEquipmentUI.Green : FantasyEquipmentUI.Muted);

        private void SetBadge(int index, string value, Color tint)
        {
            TMP_Text badge = badges[index];
            if (badge == null) return;
            if (badge.text != value) badge.text = value;
            if (badge.color != tint) badge.color = tint;
        }

        private static void Resize(Transform layer, float width, float height)
        {
            if (layer is RectTransform rect) rect.sizeDelta = new Vector2(width, height);
        }
    }
}
