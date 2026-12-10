using System;
using TMPro;
using TopDownGame.Core;
using TopDownGame.Online;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TopDownGame.UI
{
    /// <summary>Connects the menu and lobby to shared chat, private conversations and duel invitations.</summary>
    [RequireComponent(typeof(Canvas))]
    public sealed partial class OnlineLobbyUI : MonoBehaviour
    {
        private const float PanelWidth = 1400f;
        private const float PanelHeight = 810f;

        private readonly MenuModalFocus focus = new MenuModalFocus();
        private OnlineSession session;
        private GameObject overlay;
        private Transform surface;
        private Transform panel;
        private TMP_InputField endpoint;
        private TMP_InputField username;
        private TMP_InputField password;
        private TMP_InputField composer;
        private TMP_Text status;
        private TMP_Text accountStatus;
        private TMP_Text serverStatus;
        private Button loginButton;
        private Button registerButton;
        private Button sendButton;
        private Button logoutButton;
        private bool showingHub;
        private bool actionPending;
        private bool wasEditing;
        private bool phoneLayout;
        private int viewRevision;

        public bool IsOpen => overlay != null && overlay.activeSelf;

        public void OpenConversation(string target)
        {
            OnlineSession online = OnlineSession.Instance;
            if (string.IsNullOrEmpty(target) || online == null || !online.IsAuthenticated || !online.DirectChatAvailable ||
                !Array.Exists(online.State.lobbyPlayers, player => player.username == target)) return;

            Open();
            SelectConversation(target);
        }

        public void Open()
        {
            if (!isActiveAndEnabled || IsOpen || GameplayState.IsBlockedByOther(this) ||
                GameplayState.ModalClosedThisFrame) return;

            session = OnlineSession.Instance;
            if (session == null) return;

            overlay = new GameObject("OnlineLobbyOverlay", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(transform, false);
            overlay.transform.SetAsLastSibling();
            var rect = (RectTransform)overlay.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            phoneLayout = MobileInputState.Enabled;
            surface = phoneLayout ? CreatePhoneSurface(rect) :
                EquipmentPanelLayout.CreateSurface(overlay, new Vector2(1480f, 900f));
            focus.Capture(overlay.transform);
            GameplayState.EnterModal(this, pauseGameplay: false);
            session.Changed += Refresh;
            Build(session.IsAuthenticated);
        }

        public void Close()
        {
            if (!IsOpen) return;
            if (session != null) session.Changed -= Refresh;
            if (password != null) password.SetTextWithoutNotify("");
            overlay.SetActive(false);
            Destroy(overlay);
            overlay = null;
            panel = null;
            actionPending = false;
            wasEditing = false;
            selectedTarget = "";
            activePrivateNotice = null;
            seenPrivateMessages.Clear();
            conversationDrafts.Clear();
            viewRevision++;
            focus.Release();
            GameplayState.ExitModal(this);
        }

        private void OnDisable() => Close();

        private void Update()
        {
            if (!IsOpen || GameplayState.IsBlockedByOther(this)) return;
            bool editing = IsEditing(endpoint) || IsEditing(username) || IsEditing(password) || IsEditing(composer);
            bool cancel = Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                          Gamepad.current?.buttonEast.wasPressedThisFrame == true;
            if (cancel && !editing && !wasEditing)
            {
                Close();
                return;
            }
            wasEditing = editing;

            if (showingHub && accountStatus != null)
            {
                bool connected = session.LastContactAge < 8d && string.IsNullOrEmpty(session.LastError);
                accountStatus.color = connected ? FantasyEquipmentUI.Green : FantasyEquipmentUI.Gold;
                string accountLabel = "Bạn • " + session.Username +
                    (connected ? "  •  Đã kết nối" : "  •  Đang kết nối lại");
                if (accountStatus.text != accountLabel) accountStatus.text = accountLabel;
                string linkedServer = session.ServerUrl + (string.IsNullOrEmpty(session.ServerLabel) ? "" : "  •  " + session.ServerLabel);
                if (serverStatus != null && serverStatus.text != linkedServer) serverStatus.text = linkedServer;
            }
        }

        private static bool IsEditing(TMP_InputField field) => field != null && field.isFocused;

        private void Refresh()
        {
            if (!IsOpen) return;
            if (showingHub != session.IsAuthenticated)
            {
                Build(session.IsAuthenticated);
                return;
            }

            if (showingHub) RefreshHub();
        }

        private void Build(bool authenticated)
        {
            if (panel != null)
            {
                if (password != null) password.SetTextWithoutNotify("");
                panel.gameObject.SetActive(false);
                Destroy(panel.gameObject);
            }
            endpoint = username = password = composer = null;
            loginButton = registerButton = sendButton = logoutButton = null;
            accountStatus = serverStatus = null;

            showingHub = authenticated;
            float panelWidth = phoneLayout ? PhoneWidth : PanelWidth;
            panel = FantasyEquipmentUI.Frame(surface, authenticated ? "OnlineHubPanel" : "OnlineAccountPanel",
                phoneLayout ? 0f : 260f, phoneLayout ? 0f : 135f,
                panelWidth, phoneLayout ? 520f : PanelHeight, FantasyEquipmentUI.Ink);
            FantasyEquipmentUI.Box(panel, "Header", 6f, 6f, panelWidth - 12f,
                phoneLayout ? 73f : 100f, FantasyEquipmentUI.Panel);
            FantasyEquipmentUI.Text(panel, "Title", authenticated ? "Sảnh trực tuyến" : "Tài khoản trực tuyến",
                32f, phoneLayout ? 16f : 28f, 540f, 56f, phoneLayout ? 39f : 44f, FantasyEquipmentUI.Gold);
            Button close = MakeButton(panel, "CloseOnlineLobby", "Đóng", panelWidth - 192f,
                phoneLayout ? 14f : 27f, 158f, 56f, Close);
            FantasyEquipmentUI.Line(panel, 32f, phoneLayout ? 84f : 110f, panelWidth - 64f);
            statusLine = FantasyEquipmentUI.Box(panel, "StatusDivider", 32f, phoneLayout ? 453f : 719f,
                panelWidth - 64f, 1f, FantasyEquipmentUI.Edge).rectTransform;
            status = PlainText(panel, "OnlineStatus", "", 36f, phoneLayout ? 462f : 735f, panelWidth - 362f,
                46f, 25f, FantasyEquipmentUI.Muted);
            if (authenticated)
            {
                BuildHub();
                RefreshHub();
                close.Select();
            }
            else
            {
                selectedTarget = "";
                seenPrivateMessages.Clear();
                conversationDrafts.Clear();
                BuildAccount();
                if (!string.IsNullOrEmpty(session.LastError)) SetStatus(session.LastError, true);
                close.Select();
            }
            if (phoneLayout) ResizePhone();
        }

        private void BuildAccount()
        {
            float margin = phoneLayout ? 44f : 86f;
            float width = (phoneLayout ? PhoneWidth : PanelWidth) - margin * 2f;
            float firstFieldWidth = (width - 48f) * 0.5f;
            float secondColumn = margin + firstFieldWidth + 48f;
            if (!phoneLayout)
                FantasyEquipmentUI.Text(panel, "AccountNote", "Tài khoản riêng để trò chuyện và thách đấu.",
                    margin, 142f, width, 46f, 30f);
            FantasyEquipmentUI.Text(panel, "OnlineEndpointLabel", "Địa chỉ máy chủ", margin,
                phoneLayout ? 97f : 217f, width, 38f, 27f,
                FantasyEquipmentUI.Gold);
            endpoint = MakeField(panel, "OnlineEndpoint", "https://may-chu-cua-ban", margin,
                phoneLayout ? 137f : 263f, width, 66f, 300);
            endpoint.keyboardType = TouchScreenKeyboardType.URL;
            endpoint.SetTextWithoutNotify(string.IsNullOrEmpty(session.ServerUrl) ? OnlineSession.DefaultServerUrl : session.ServerUrl);
            FantasyEquipmentUI.Text(panel, "OnlineEndpointHint",
                "Cùng máy chủ, hai tài khoản khác nhau. Dùng địa chỉ HTTPS khi chơi qua Internet.",
                margin, phoneLayout ? 208f : 341f, width, 36f, 24f, FantasyEquipmentUI.Muted);

            float labelY = phoneLayout ? 251f : 409f;
            float rowY = phoneLayout ? 291f : 456f;
            float buttonY = phoneLayout ? 378f : 582f;
            FantasyEquipmentUI.Text(panel, "OnlineUsernameLabel", "Tên tài khoản", margin, labelY, firstFieldWidth, 38f, 27f,
                FantasyEquipmentUI.Gold);
            FantasyEquipmentUI.Text(panel, "OnlinePasswordLabel", "Mật khẩu", secondColumn, labelY, firstFieldWidth, 38f, 27f,
                FantasyEquipmentUI.Gold);
            username = MakeField(panel, "OnlineUsername", "3–24 ký tự, chữ, số và dấu gạch dưới",
                margin, rowY, firstFieldWidth, 66f, 24);
            username.keyboardType = TouchScreenKeyboardType.ASCIICapable;
            password = MakeField(panel, "OnlinePassword", "Ít nhất 8 ký tự",
                secondColumn, rowY, firstFieldWidth, 66f, 128, true);
            if (!phoneLayout)
                password.onSubmit.AddListener(_ =>
                {
                    if (password.isFocused) Authenticate(false);
                });
            loginButton = MakeButton(panel, "OnlineLogin", "Đăng nhập", margin, buttonY, 304f, 66f,
                () => Authenticate(false), true);
            registerButton = MakeButton(panel, "OnlineRegister", "Tạo tài khoản", margin + 327f, buttonY, 304f, 66f,
                () => Authenticate(true));
            SetAccountControls();
        }

        private void Authenticate(bool register)
        {
            if (!CanTakeAction() || showingHub) return;
            if (string.IsNullOrWhiteSpace(username.text) || string.IsNullOrEmpty(password.text))
            {
                SetStatus("Nhập tên tài khoản và mật khẩu.", true);
                return;
            }

            string address = endpoint.text;
            string account = username.text;
            string secret = password.text;
            password.SetTextWithoutNotify("");
            BeginAction(register ? "Đang tạo tài khoản…" : "Đang đăng nhập…",
                complete => session.Authenticate(address, account, secret, register, complete));
        }

        private void SetAccountControls()
        {
            if (loginButton == null) return;
            bool enabled = !actionPending;
            endpoint.interactable = username.interactable = password.interactable = enabled;
            loginButton.interactable = registerButton.interactable = enabled;
        }

        private bool CanTakeAction() => IsOpen && !actionPending && !GameplayState.IsBlockedByOther(this);

        private void BeginAction(string pending, Action<Action<string>> submit, Action succeeded = null)
        {
            if (!CanTakeAction()) return;
            int revision = viewRevision;
            actionPending = true;
            SetStatus(pending);
            SetAccountControls();
            SetHubControls();
            submit(error =>
            {
                if (!IsOpen || revision != viewRevision) return;
                actionPending = false;
                Refresh();
                SetStatus(error ?? "", !string.IsNullOrEmpty(error));
                SetAccountControls();
                SetHubControls();
                if (string.IsNullOrEmpty(error)) succeeded?.Invoke();
            });
        }

        private void SetStatus(string value, bool error = false)
        {
            if (status == null) return;
            status.text = value;
            status.color = error ? FantasyEquipmentUI.Gold : FantasyEquipmentUI.Muted;
        }

        private static TMP_Text PlainText(Transform parent, string name, string value, float x, float y, float w, float h,
            float size, Color? color = null, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
        {
            TMP_Text text = FantasyEquipmentUI.Text(parent, name, value, x, y, w, h, size, color, alignment);
            text.richText = false;
            return text;
        }

        private static Button MakeButton(Transform parent, string name, string label, float x, float y, float w, float h,
            UnityAction action, bool primary = false, float fontSize = 26f)
        {
            Button button = FantasyEquipmentUI.Button(parent, name, label, x, y, w, h, action, primary);
            EquipmentPanelLayout.StyleText(button.GetComponentInChildren<TMP_Text>(), fontSize);
            return button;
        }

        private static TMP_InputField MakeField(Transform parent, string name, string hint, float x, float y,
            float w, float h, int limit, bool secret = false)
        {
            Transform frame = FantasyEquipmentUI.Frame(parent, name, x, y, w, h, FantasyEquipmentUI.Panel);
            var background = frame.GetComponent<Image>();
            background.raycastTarget = true;
            RectTransform viewport = FantasyEquipmentUI.Rect(frame, "Viewport", 14f, 6f, w - 28f, h - 12f);
            viewport.gameObject.AddComponent<RectMask2D>();
            TMP_Text value = PlainText(viewport, "Value", "", 0f, 0f, w - 28f, h - 12f, 27f);
            TMP_Text placeholder = PlainText(viewport, "Placeholder", hint, 0f, 0f, w - 28f, h - 12f, 27f,
                FantasyEquipmentUI.Muted);
            value.overflowMode = TextOverflowModes.Overflow;
            var field = frame.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = frame.Find("Inset").GetComponent<Image>();
            field.textViewport = viewport;
            field.textComponent = value;
            field.placeholder = placeholder;
            field.characterLimit = limit;
            field.richText = false;
            field.contentType = secret ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
            field.lineType = TMP_InputField.LineType.SingleLine;
            return field;
        }
    }
}
