using System.Collections.Generic;
using TMPro;
using TopDownGame.Core;
using TopDownGame.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TopDownGame.UI
{
    /// <summary>Groups combat actions without taking ownership of their gameplay callbacks or modal focus.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-700)]
    public sealed class HudUtilityLayout : MonoBehaviour
    {
        private static readonly string[] LauncherNames =
            { "InventoryLauncher", "PotentialLauncher", "SkillLauncher", "ForgeLauncher" };
        private static readonly string[] AutomationNames =
            { "AutoAttackToggle", "AutoPickupToggle", "GestureToggle" };
        private enum Section { Closed, Character, Assistance }

        internal const float Margin = 22f;
        internal const float CombatColumnWidth = 390f;
        private const float Gap = 8f;
        private const float ButtonHeight = 60f;
        private const float ActionWidth = (CombatColumnWidth - Gap) / 2f;
        private readonly List<Button> controls = new List<Button>(8);
        private readonly Button[] header = new Button[3];
        private readonly Button[] characterFirstRow = new Button[2];
        private readonly Button[] characterSecondRow = new Button[2];
        private readonly Button[] assistFirstRow = new Button[2];
        private readonly Button[] assistSecondRow = new Button[2];
        private Canvas canvas;
        private LobbyActionDock lobbyDock;
        private RectTransform drawerRoot, automation;
        private TMP_Text characterBadge, gestureStatus;
        private RectTransform gestureBacking;
        private GestureInputReceiver gestureReceiver;
        private PlayerStats playerStats;
        private RectTransform dodgeCard;
        private Section section;
        private float scale;
        public bool IsExpanded => section != Section.Closed;

        private void Awake()
        {
            canvas = GetComponentInParent<Canvas>();
            if (canvas != null && GetComponent<LobbyHUD>() != null)
                lobbyDock = new LobbyActionDock(canvas);
        }

        private void Update()
        {
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool ownsSelection = false;
            foreach (Button button in controls)
                if (button != null && button.gameObject == selected) { ownsSelection = true; break; }
            if (GameplayState.IsBlockedByOther(this)) return;
            if ((IsExpanded || (lobbyDock != null && ownsSelection)) &&
                (keyboard != null && keyboard.escapeKey.wasPressedThisFrame || pad != null && pad.buttonEast.wasPressedThisFrame))
            {
                if (lobbyDock == null) SetSection(Section.Closed);
                EventSystem.current?.SetSelectedGameObject(null);
                GameplayState.ConsumeNavigationInput();
                return;
            }
            if ((keyboard != null && keyboard.tabKey.wasPressedThisFrame || pad != null && pad.selectButton.wasPressedThisFrame) &&
                !GameplayState.IsBlockedByOther(this) && controls.Count > 0 && EventSystem.current != null)
            {
                if (lobbyDock == null)
                    SetSection(ownsSelection ? Section.Closed : IsExpanded ? section : Section.Character);
                Button entry = lobbyDock != null ? controls[0] : header[section == Section.Assistance ? 1 : 0];
                EventSystem.current.SetSelectedGameObject(ownsSelection ? null : entry.gameObject);
                GameplayState.ConsumeNavigationInput();
                return;
            }
            if (!ownsSelection) return;
            var module = EventSystem.current.currentInputModule as InputSystemUIInputModule;
            if (module == null) return;
            // Read the actual UI actions so WASD, alternate sticks and Submit
            // bindings stay in sync with the generated Input System asset.
            bool navigation = module.move != null && module.move.action != null && module.move.action.ReadValue<Vector2>().sqrMagnitude > 0.01f;
            navigation |= module.submit != null && module.submit.action != null && module.submit.action.IsPressed();
            if (navigation) GameplayState.ConsumeNavigationInput();
        }

        private void LateUpdate()
        {
            if (canvas == null) return;
            scale = Mathf.Max(1f, 0.7f / Mathf.Max(0.01f, canvas.scaleFactor));
            controls.Clear();
            if (lobbyDock != null)
            {
                LayoutLobbyStatus();
                lobbyDock.Layout(scale, LauncherNames, AutomationNames, controls);
                return;
            }

            if (drawerRoot == null) BuildCombatDock();
            if (drawerRoot == null) return;
            LayoutCombatDock();
        }

        private void BuildCombatDock()
        {
            automation = canvas.transform.Find("AutomationControls") as RectTransform;
            if (automation == null) return;
            for (int i = 0; i < LauncherNames.Length; i++)
            {
                if (canvas.transform.Find(LauncherNames[i]) is not RectTransform launcher) return;
                FitButton(launcher, ActionWidth);
                (i < 2 ? characterFirstRow : characterSecondRow)[i % 2] = launcher.GetComponent<Button>();
            }

            drawerRoot = FantasyEquipmentUI.Rect(canvas.transform, "CharacterDrawer", 0, 0, CombatColumnWidth, ButtonHeight);
            header[0] = FantasyEquipmentUI.Button(drawerRoot, "Toggle", "NHÂN VẬT", 0, 0, 150, ButtonHeight,
                () => ToggleSection(Section.Character));
            header[1] = FantasyEquipmentUI.Button(drawerRoot, "Assistance", "HỖ TRỢ", 158, 0, 124, ButtonHeight,
                () => ToggleSection(Section.Assistance));
            PauseMenu pause = canvas.GetComponentInChildren<PauseMenu>();
            header[2] = FantasyEquipmentUI.Button(drawerRoot, "Pause", "ESC", 290, 0, 100, ButtonHeight, pause.Toggle);
            foreach (Button button in header) FitButton((RectTransform)button.transform, ((RectTransform)button.transform).rect.width);

            TMP_Text pauseLabel = header[2].transform.Find("Label").GetComponent<TMP_Text>();
            pauseLabel.rectTransform.anchoredPosition = new Vector2(40, -4);
            pauseLabel.rectTransform.sizeDelta = new Vector2(50, ButtonHeight - 8);
            FantasyEquipmentUI.Box(header[2].transform, "PauseLeft", 22, 20, 5, 20, FantasyEquipmentUI.Gold);
            FantasyEquipmentUI.Box(header[2].transform, "PauseRight", 31, 20, 5, 20, FantasyEquipmentUI.Gold);

            characterBadge = FantasyEquipmentUI.Text(header[0].transform, "PotentialBadge", "+", 125, 5, 18, 24,
                21, FantasyEquipmentUI.Gold, TextAlignmentOptions.Center);
            characterBadge.enableAutoSizing = false;
            gestureReceiver = FindAnyObjectByType<GestureInputReceiver>();
            playerStats = GameObject.FindWithTag("Player")?.GetComponent<PlayerStats>();
            for (int i = 0; i < AutomationNames.Length; i++)
            {
                var action = (RectTransform)automation.Find(AutomationNames[i]);
                action.anchoredPosition = new Vector2(i % 2 * (ActionWidth + Gap), i < 2 ? 0 : -ButtonHeight - Gap);
                FitButton(action, ActionWidth);
                (i < 2 ? assistFirstRow : assistSecondRow)[i % 2] = action.GetComponent<Button>();
            }

            MenuDialog help = gameObject.AddComponent<MenuDialog>();
            assistSecondRow[1] = FantasyEquipmentUI.Button(automation, "Help", "PHÍM TẮT",
                ActionWidth + Gap, ButtonHeight + Gap, ActionWidth, ButtonHeight, () => help.Show("PHÍM TẮT",
                    "<b>DI CHUYỂN VÀ CHIẾN ĐẤU</b>\nWASD / mũi tên / chuột trái • Di chuyển\nJ / chuột phải • Đánh   |   T • Tự đánh\nSpace / nút dưới gamepad • Né   |   Q / E / R / F • Kỹ năng\nE • Tương tác   |   G • Dùng nhanh   |   M • Ngựa\n\n" +
                    "<b>NHÂN VẬT VÀ GIAO DIỆN</b>\nI • Hành trang   |   P • Tiềm năng   |   K • Kỹ năng   |   N • Cường hóa\nTab / View • Vào hoặc rời HUD\nMũi tên / D-pad • Chọn nút   |   Enter / A • Xác nhận\nEsc / B • Thu gọn nhóm đang mở   |   Esc • Tạm dừng"));
            FitButton((RectTransform)assistSecondRow[1].transform, ActionWidth);

            gestureStatus = automation.Find("GestureStatus").GetComponent<TMP_Text>();
            gestureStatus.rectTransform.anchoredPosition = new Vector2(12, -124);
            gestureStatus.enableAutoSizing = false;
            gestureStatus.fontSize = 21;
            gestureStatus.alignment = TextAlignmentOptions.MidlineLeft;
            gestureStatus.overflowMode = TextOverflowModes.Ellipsis;
            gestureBacking = (RectTransform)automation.Find("GestureHintBacking");
            gestureBacking.anchoredPosition = new Vector2(0, -116);
            automation.Find("NavigationHint").gameObject.SetActive(false);
            automation.Find("NavigationHintBacking").gameObject.SetActive(false);
            LayoutCombatDodge();
        }

        private void ToggleSection(Section target)
        {
            if (GameplayState.IsBlockedByOther(this)) return;
            SetSection(section == target ? Section.Closed : target);
            GameplayState.ConsumeNavigationInput();
        }

        private void SetSection(Section target)
        {
            if (section == target) return;
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected != null)
            {
                bool selectedInHeader = selected.transform.IsChildOf(drawerRoot);
                foreach (Button button in controls)
                    if (button.gameObject == selected && (target == Section.Closed || !selectedInHeader))
                    {
                        EventSystem.current.SetSelectedGameObject(null);
                        break;
                    }
            }
            section = target;

            // Apply before EventSystem processes navigation or Submit in this frame.
            if (drawerRoot != null) LayoutCombatDock();
        }

        private void LayoutCombatDock()
        {
            PlaceFromRight(drawerRoot, 0, Margin, scale);
            float contentTop = Margin + (ButtonHeight + Gap) * scale;

            LayoutCharacterRow(characterFirstRow, contentTop);
            LayoutCharacterRow(characterSecondRow, contentTop + (ButtonHeight + Gap) * scale);
            PlaceFromRight(automation, 0, contentTop, scale);
            ApplyVisibility(automation, section == Section.Assistance);
            UpdateGestureStatus();
            characterBadge.gameObject.SetActive(playerStats != null && playerStats.AvailablePotentialPoints > 0);

            bool allowed = !GameplayState.IsBlockedByOther(this);
            foreach (Button button in header) button.interactable = allowed;
            SetTabStyle(header[0], section == Section.Character, false);
            SetTabStyle(header[1], section == Section.Assistance, gestureReceiver != null && gestureReceiver.ControlEnabled);

            if (dodgeCard != null)
            {
                dodgeCard.localScale = Vector3.one * scale;
                dodgeCard.anchoredPosition = new Vector2(Margin, -Margin - (GameplayHUD.CompactStatusHeight + 6) * scale);
            }

            Button[] firstRow = section == Section.Character ? characterFirstRow : section == Section.Assistance ? assistFirstRow : null;
            Button[] secondRow = section == Section.Character ? characterSecondRow : section == Section.Assistance ? assistSecondRow : null;
            controls.Clear();
            ConnectRow(header, null, firstRow);
            ConnectRow(firstRow, header, secondRow);
            ConnectRow(secondRow, firstRow, null);
        }

        private void LayoutCharacterRow(Button[] row, float top)
        {
            for (int column = 0; column < row.Length; column++)
            {
                var rect = (RectTransform)row[column].transform;
                PlaceFromRight(rect, (1 - column) * (ActionWidth + Gap), top, scale);
                ApplyVisibility(rect, section == Section.Character);
            }
        }

        private static void PlaceFromRight(RectTransform rect, float offset, float top, float scale)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.localScale = Vector3.one * scale;
            rect.anchoredPosition = new Vector2(-Margin - offset * scale, -top);
        }

        private static void ApplyVisibility(RectTransform rect, bool visible)
        {
            CanvasGroup group = rect.GetComponent<CanvasGroup>();
            if (group == null) group = rect.gameObject.AddComponent<CanvasGroup>();
            group.alpha = visible ? 1 : 0;
            // Modal focus temporarily owns these flags.
            if (GameplayState.IsInputBlocked && GameplayState.IsPaused) return;
            group.interactable = group.blocksRaycasts = visible;
        }

        private void UpdateGestureStatus()
        {
            GestureCameraSession session = gestureReceiver != null ? gestureReceiver.GetComponent<GestureCameraSession>() : null;
            bool show = section == Section.Assistance && gestureReceiver != null &&
                (gestureReceiver.ControlEnabled || (session != null && session.HasError));
            // Keep the status host registered while compact so the legacy overlay stays hidden.
            gestureStatus.enabled = show;
            gestureBacking.gameObject.SetActive(show);
            float height = 2 * ButtonHeight + Gap;
            if (show)
            {
                const float textWidth = CombatColumnWidth - 24;
                float statusHeight = Mathf.Min(96, Mathf.Ceil(gestureStatus.GetPreferredValues(gestureStatus.text, textWidth, 0).y));
                gestureStatus.rectTransform.sizeDelta = new Vector2(textWidth, statusHeight);
                FitFrame(gestureBacking, CombatColumnWidth, statusHeight + 16);
                height += Gap + statusHeight + 16;
            }
            automation.sizeDelta = new Vector2(CombatColumnWidth, height);
        }

        private static void SetTabStyle(Button button, bool selected, bool enabled)
        {
            button.transform.Find("Brass").GetComponent<Image>().color = selected ? FantasyEquipmentUI.Gold :
                enabled ? FantasyEquipmentUI.Green : FantasyEquipmentUI.Edge;
        }

        private void ConnectRow(Button[] row, Button[] above, Button[] below)
        {
            if (row == null) return;
            for (int i = 0; i < row.Length; i++)
            {
                Button button = row[i];
                if (!button.IsActive() || !button.IsInteractable()) continue;
                controls.Add(button);
                button.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = Available(row, i - 1),
                    selectOnRight = Available(row, i + 1),
                    selectOnUp = Nearest(above, i),
                    selectOnDown = Nearest(below, i)
                };
            }
        }

        private static Button Available(Button[] row, int index) =>
            index >= 0 && index < row.Length && row[index].IsActive() && row[index].IsInteractable() ? row[index] : null;

        private static Button Nearest(Button[] row, int index)
        {
            if (row == null) return null;
            index = Mathf.Min(index, row.Length - 1);
            return Available(row, index) ?? Available(row, 1 - index);
        }

        private void LayoutCombatDodge()
        {
            dodgeCard = canvas.transform.Find("DodgeCard") as RectTransform;
            if (dodgeCard == null) return;
            const float width = GameplayHUD.CompactStatusWidth;
            FitFrame(dodgeCard, width, 48);
            dodgeCard.Find("DodgeKey").GetComponent<TMP_Text>().text = "NÉ [SPACE]";
            FitDodgeText(dodgeCard, "DodgeKey", 12, 136, 21, TextAlignmentOptions.MidlineLeft);
            FitDodgeText(dodgeCard, "DodgeStatus", 148, width - 160, 22, TextAlignmentOptions.MidlineRight);
            SetDodgeTrack(dodgeCard, width - 24, 38);
        }

        private void LayoutLobbyStatus()
        {
            Transform lobby = canvas.transform.Find("LobbyHUDRoot");
            if (lobby == null) return;
            if (lobby.Find("LocationCard") is RectTransform location) location.localScale = Vector3.one * scale;
            if (lobby.Find("Prompt") is RectTransform prompt) prompt.localScale = Vector3.one * scale;
            if (canvas.transform.Find("DodgeCard") is not RectTransform dodge) return;
            dodge.localScale = Vector3.one * scale;
            dodge.anchoredPosition = new Vector2(Margin, -Margin - 134 * scale);
            FitFrame(dodge, 300, 78);
            FitDodgeText(dodge, "DodgeKey", 12, 276, 22, TextAlignmentOptions.MidlineLeft);
            FitDodgeText(dodge, "DodgeStatus", 12, 276, 22, TextAlignmentOptions.MidlineLeft, 32);
            SetDodgeTrack(dodge, 276, 66);
        }

        private static void FitDodgeText(RectTransform rect, string name, float x, float width, float size,
            TextAlignmentOptions alignment, float y = 4)
        {
            TMP_Text text = rect.Find(name).GetComponent<TMP_Text>();
            text.rectTransform.anchoredPosition = new Vector2(x, -y);
            text.rectTransform.sizeDelta = new Vector2(width, 28);
            text.enableAutoSizing = false;
            text.fontSize = size;
            text.alignment = alignment;
        }

        private static void SetDodgeTrack(RectTransform rect, float width, float top)
        {
            foreach (string name in new[] { "Track", "Cooldown" })
            {
                if (rect.Find(name) is not RectTransform bar) continue;
                bar.anchoredPosition = new Vector2(12, -top);
                bar.sizeDelta = new Vector2(width, 4);
            }
        }

        private static void FitButton(RectTransform rect, float width)
        {
            FitFrame(rect, width, ButtonHeight);
            TMP_Text label = rect.Find("Label").GetComponent<TMP_Text>();
            label.rectTransform.sizeDelta = new Vector2(width - 16, ButtonHeight - 8);
            label.enableAutoSizing = false;
            label.fontSize = 21;
            label.fontStyle = FontStyles.Normal;
            label.textWrappingMode = TextWrappingModes.Normal;
        }

        private static void FitFrame(RectTransform rect, float width, float height)
        {
            rect.sizeDelta = new Vector2(width, height);
            Resize(rect, "Brass", width - 4, height - 4);
            Resize(rect, "Inset", width - 8, height - 8);
            Resize(rect, "Highlight", width - 10, 1);
        }

        private static void Resize(Transform parent, string name, float width, float height)
        {
            if (parent.Find(name) is RectTransform layer) layer.sizeDelta = new Vector2(width, height);
        }

        private void OnDestroy()
        {
            if (drawerRoot != null) Destroy(drawerRoot.gameObject);
        }
    }
}
