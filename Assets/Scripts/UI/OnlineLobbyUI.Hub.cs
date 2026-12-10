using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using TopDownGame.Online;
using UnityEngine;
using UnityEngine.UI;

namespace TopDownGame.UI
{
    public sealed partial class OnlineLobbyUI
    {
        private const float ListGutter = 18f;
        private float ChatWidth => phoneLayout ? 968f : 850f;
        private float SidebarWidth => phoneLayout ? 538f : 438f;
        private ScrollRect chatScroll;
        private ScrollRect playersScroll;
        private ScrollRect invitationsScroll;
        private TMP_Text playersTitle;
        private TMP_Text chatTitle;
        private TMP_Text privateNoticeLabel;
        private Button publicChatButton;
        private Button privateNoticeButton;
        private string selectedTarget = "";
        private string activePrivateNotice;
        private long lastMessageId;
        private int displayedMessageCount;
        private string lastPlayerList;
        private string lastInvitationList;
        private bool revealLatestMessage;
        private readonly List<(Button button, bool available)> challengeButtons =
            new List<(Button button, bool available)>();
        private readonly List<Button> responseButtons = new List<Button>();
        private readonly Dictionary<string, long> seenPrivateMessages = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> conversationDrafts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private void BuildHub()
        {
            lastMessageId = -1;
            displayedMessageCount = -1;
            lastPlayerList = null;
            lastInvitationList = null;
            revealLatestMessage = true;
            challengeButtons.Clear();
            responseButtons.Clear();
            chatRowsHeight = playerRowsHeight = invitationRowsHeight = 0f;

            float titleY = phoneLayout ? 111f : 129f;
            float listY = phoneLayout ? PhoneListTop : 182f;
            float composerY = phoneLayout ? 365f : 624f;
            float composerHeight = phoneLayout ? PhoneComposerHeight : 65f;
            float sidebarX = phoneLayout ? 1028f : 924f;
            float labelX = phoneLayout ? 560f : 646f;
            float labelWidth = phoneLayout ? 820f : 534f;
            accountStatus = PlainText(panel, "OnlineAccountStatus", "Bạn • " + session.Username,
                labelX, phoneLayout ? 13f : 16f, labelWidth, 35f, 27f,
                FantasyEquipmentUI.Green, TextAlignmentOptions.Right);
            serverStatus = PlainText(panel, "OnlineServerStatus", session.ServerUrl,
                labelX, phoneLayout ? 46f : 53f, labelWidth, 28f, 21f,
                FantasyEquipmentUI.Muted, TextAlignmentOptions.Right);
            chatTitle = PlainText(panel, "OnlineChatTitle", "Trò chuyện chung", 36f, titleY, ChatWidth - 435f, 44f, 30f,
                FantasyEquipmentUI.Gold);
            publicChatButton = MakeButton(panel, "OnlinePublicChat", "Chat chung", 36f + ChatWidth - 157f,
                titleY, 157f, 44f, () => SelectConversation(""), fontSize: 23f);
            privateNoticeButton = MakeButton(panel, "OnlinePrivateNotice", "Tin riêng", 36f + ChatWidth - 417f,
                titleY, 247f, 44f, OpenLatestPrivate, true, 23f);
            privateNoticeLabel = privateNoticeButton.GetComponentInChildren<TMP_Text>();
            chatScroll = MakeList(panel, "OnlineChatHistory", 36f, listY, ChatWidth, 427f);
            composer = MakeField(panel, "OnlineChatInput", "Nhập tin nhắn…", 36f, composerY, ChatWidth - 156f,
                composerHeight, 240);
            composer.onSubmit.AddListener(_ =>
            {
                if (composer.isFocused) SendChat();
            });
            composer.onValueChanged.AddListener(_ => SetHubControls());
            sendButton = MakeButton(panel, "OnlineSendChat", "Gửi", 36f + ChatWidth - 144f,
                composerY, 144f, composerHeight, SendChat, true);

            playersTitle = FantasyEquipmentUI.Text(panel, "OnlinePlayersTitle", "Đang chờ", sidebarX, titleY,
                SidebarWidth, 44f, 30f, FantasyEquipmentUI.Gold);
            playersScroll = MakeList(panel, "OnlinePlayers", sidebarX, listY, SidebarWidth, 236f);
            invitationsHeading = FantasyEquipmentUI.Text(panel, "OnlineInvitationsTitle", "Lời thách đấu", sidebarX,
                436f, SidebarWidth, 40f, 30f, FantasyEquipmentUI.Gold).rectTransform;
            invitationsScroll = MakeList(panel, "OnlineInvitations", sidebarX, 484f, SidebarWidth, 205f);
            float panelWidth = phoneLayout ? PhoneWidth : PanelWidth;
            logoutButton = MakeButton(panel, "OnlineLogout", "Đăng xuất", panelWidth - 291f, 730f, 254f, 52f,
                () => BeginAction("Đang đăng xuất…", complete => session.Logout(complete)));
        }

        private void RefreshHub()
        {
            OnlineState state = session.State;
            if (state == null) return;
            RenderConversation(state.chat);
            RenderPlayers(state.players, state.outgoing);
            RenderInvitations(state.incoming, state.outgoing);
            SetHubControls();
        }

        private void SelectConversation(string target)
        {
            if (!IsOpen || !showingHub || actionPending || selectedTarget == target) return;
            if (composer.text.Length == 0) conversationDrafts.Remove(selectedTarget);
            else conversationDrafts[selectedTarget] = composer.text;
            selectedTarget = target;
            displayedMessageCount = -1;
            revealLatestMessage = true;
            conversationDrafts.TryGetValue(selectedTarget, out string draft);
            composer.SetTextWithoutNotify(draft ?? "");
            RefreshHub();
        }

        private void OpenLatestPrivate()
        {
            if (!string.IsNullOrEmpty(activePrivateNotice)) SelectConversation(activePrivateNotice);
        }

        private void RenderConversation(OnlineMessage[] messages)
        {
            bool isPublic = string.IsNullOrEmpty(selectedTarget);
            chatTitle.text = isPublic ? "Trò chuyện chung" : "Nhắn riêng • " + selectedTarget;
            publicChatButton.gameObject.SetActive(!isPublic);
            OnlineMessage latestPrivate = null;
            bool unreadPrivate = false;
            foreach (OnlineMessage message in messages)
            {
                if (string.IsNullOrEmpty(message.target)) continue;
                bool incoming = message.target == session.Username;
                string other = incoming ? message.username : message.target;
                if (other == selectedTarget) continue;
                seenPrivateMessages.TryGetValue(other, out long readId);
                bool unread = incoming && message.id > readId;
                if (latestPrivate == null || unread && !unreadPrivate || unread == unreadPrivate && message.id > latestPrivate.id)
                {
                    latestPrivate = message;
                    activePrivateNotice = other;
                    unreadPrivate = unread;
                }
            }
            if (latestPrivate == null) activePrivateNotice = null;
            privateNoticeButton.gameObject.SetActive(activePrivateNotice != null);
            if (activePrivateNotice != null)
                privateNoticeLabel.text = (unreadPrivate ? "Tin mới • " : "Tin riêng • ") + activePrivateNotice;

            var thread = new List<OnlineMessage>();
            foreach (OnlineMessage message in messages)
            {
                bool matches = isPublic ? string.IsNullOrEmpty(message.target) :
                    (message.username == selectedTarget && message.target == session.Username) ||
                    (message.username == session.Username && message.target == selectedTarget);
                if (matches) thread.Add(message);
            }
            if (!isPublic && thread.Count > 0)
                seenPrivateMessages[selectedTarget] = thread[thread.Count - 1].id;
            RenderChat(thread);
        }

        private void RenderChat(List<OnlineMessage> messages)
        {
            long lastId = messages.Count == 0 ? 0 : messages[messages.Count - 1].id;
            if (messages.Count == displayedMessageCount && lastId == lastMessageId) return;
            bool followLatest = revealLatestMessage || chatScroll.verticalNormalizedPosition <= 0.07f;
            float oldScroll = chatScroll.verticalNormalizedPosition;
            displayedMessageCount = messages.Count;
            lastMessageId = lastId;
            revealLatestMessage = false;

            Transform content = chatScroll.content;
            FantasyEquipmentUI.Clear(content);
            float width = ChatWidth - ListGutter - 16f;
            float y = 0f;
            foreach (OnlineMessage message in messages)
            {
                bool mine = message.username == session.Username;
                Transform row = FantasyEquipmentUI.Rect(content, "OnlineMessage", 8f, y, width, 1f);
                FantasyEquipmentUI.Box(row, "RowHighlight", 0f, 5f, 3f, 26f,
                    mine ? FantasyEquipmentUI.Green : FantasyEquipmentUI.Edge);
                PlainText(row, "Sender", message.username, 12f, 0f, width - 24f, 34f, 24f,
                    mine ? FantasyEquipmentUI.Green : FantasyEquipmentUI.Gold);
                TMP_Text body = PlainText(row, "Message", message.text, 12f, 34f, width - 24f, 44f, 25f);
                body.enableAutoSizing = false;
                body.textWrappingMode = TextWrappingModes.Normal;
                body.alignment = TextAlignmentOptions.TopLeft;
                body.overflowMode = TextOverflowModes.Overflow;
                float bodyHeight = Mathf.Max(32f, body.GetPreferredValues(message.text, width - 24f, float.PositiveInfinity).y + 3f);
                body.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, bodyHeight);
                float rowHeight = 43f + bodyHeight;
                ((RectTransform)row).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rowHeight);
                FantasyEquipmentUI.Line(row, 12f, rowHeight - 2f, width - 24f);
                y += rowHeight + 4f;
            }
            if (messages.Count == 0) ShowEmpty(content, string.IsNullOrEmpty(selectedTarget) ?
                "Tin nhắn chung hiển thị với cả sảnh." : "Chỉ bạn và " + selectedTarget + " thấy cuộc trò chuyện này.", width);
            chatRowsHeight = y;
            FinishList(chatScroll, chatRowsHeight, followLatest ? 0f : oldScroll);
        }

        private void RenderPlayers(OnlinePlayer[] players, OnlineInvite[] outgoing)
        {
            string pendingTarget = outgoing.Length == 0 ? "" : outgoing[0].username;
            string key = pendingTarget + "\n" + selectedTarget + "\n" + session.DirectChatAvailable + "\n" +
                         string.Join("\n", players.Select(player => player.username));
            if (lastPlayerList == key) return;
            lastPlayerList = key;
            float position = playersScroll.verticalNormalizedPosition;
            playersTitle.text = "Người khác trong sảnh  •  " + players.Length;
            Transform content = playersScroll.content;
            FantasyEquipmentUI.Clear(content);
            challengeButtons.Clear();
            float width = SidebarWidth - ListGutter - 12f;
            float rowHeight = phoneLayout ? 64f : 58f;
            float y = 0f;
            foreach (OnlinePlayer player in players)
            {
                string target = player.username;
                bool available = pendingTarget.Length == 0;
                bool chatting = selectedTarget == target;
                Transform row = FantasyEquipmentUI.Box(content, "OnlinePlayer", 6f, y, width, rowHeight,
                    chatting ? FantasyEquipmentUI.Hex("263B3A") : FantasyEquipmentUI.Panel).transform;
                PlainText(row, "PlayerName", target, 11f, 3f, width - 252f, rowHeight - 6f, 25f);
                Button direct = MakeButton(row, "OnlineDirectChat", "Nhắn riêng", width - 236f,
                    4f, 112f, rowHeight - 8f, () => SelectConversation(target), chatting, 22f);
                challengeButtons.Add((direct, session.DirectChatAvailable && !chatting));
                Button challenge = MakeButton(row, "OnlineChallenge", target == pendingTarget ? "Đã gửi" : "Thách đấu",
                    width - 118f, 4f, 112f, rowHeight - 8f, () => BeginAction("Đang gửi lời thách đấu…",
                        complete => session.Challenge(target, complete)), fontSize: 22f);
                challengeButtons.Add((challenge, available));
                y += rowHeight + 6f;
            }
            if (players.Length == 0)
            {
                TMP_Text empty = PlainText(content, "EmptyOnlineList",
                    "Đang chờ người chơi. Trên máy kia, mở sảnh và dùng đúng máy chủ ở trên với một tài khoản khác.",
                    12f, 4f, width - 24f, 76f, 24f, FantasyEquipmentUI.Muted, TextAlignmentOptions.TopLeft);
                empty.textWrappingMode = TextWrappingModes.Normal;
                y = 80f;
            }
            playerRowsHeight = y;
            FinishList(playersScroll, playerRowsHeight, position);
        }

        private void RenderInvitations(OnlineInvite[] incoming, OnlineInvite[] outgoing)
        {
            string key = string.Join("\n", incoming.Select(invite => invite.id)) + "|" +
                         string.Join("\n", outgoing.Select(invite => invite.id));
            if (lastInvitationList == key) return;
            lastInvitationList = key;
            Transform content = invitationsScroll.content;
            FantasyEquipmentUI.Clear(content);
            responseButtons.Clear();
            float width = SidebarWidth - ListGutter - 12f;
            float actionWidth = (width - 38f) / 2f;
            float y = 0f;
            foreach (OnlineInvite invite in incoming)
            {
                string invitationId = invite.id;
                Transform row = FantasyEquipmentUI.Box(content, "IncomingChallenge", 6f, y, width, 100f,
                    FantasyEquipmentUI.Panel).transform;
                PlainText(row, "ChallengeFrom", invite.username + " thách đấu bạn", 12f, 5f, width - 24f, 37f, 25f,
                    FantasyEquipmentUI.Gold);
                responseButtons.Add(MakeButton(row, "OnlineAcceptChallenge", "Chấp nhận", 12f, 47f, actionWidth, 46f,
                    () => BeginAction("Đang vào đấu trường…", complete => session.Respond(invitationId, true, complete)),
                    true, 23f));
                responseButtons.Add(MakeButton(row, "OnlineDeclineChallenge", "Từ chối", 26f + actionWidth, 47f, actionWidth, 46f,
                    () => BeginAction("Đang trả lời…", complete => session.Respond(invitationId, false, complete)),
                    fontSize: 23f));
                y += 106f;
            }
            foreach (OnlineInvite invite in outgoing)
            {
                Transform row = FantasyEquipmentUI.Box(content, "OutgoingChallenge", 6f, y, width, 58f,
                    FantasyEquipmentUI.Panel).transform;
                PlainText(row, "ChallengeTo", "Đợi " + invite.username + " trả lời", 12f, 3f, width - 24f, 52f, 24f,
                    FantasyEquipmentUI.Muted);
                y += 64f;
            }
            if (incoming.Length == 0 && outgoing.Length == 0) ShowEmpty(content, "Chưa có lời thách đấu.", width);
            invitationRowsHeight = y;
            FinishList(invitationsScroll, invitationRowsHeight, 1f);
        }

        private void SendChat()
        {
            if (!CanTakeAction() || composer == null) return;
            string message = composer.text.Trim();
            if (message.Length == 0) return;
            string recipient = selectedTarget;
            BeginAction("Đang gửi tin nhắn…", complete =>
            {
                if (string.IsNullOrEmpty(recipient)) session.Chat(message, complete);
                else session.ChatTo(recipient, message, complete);
            }, () =>
            {
                if (composer == null) return;
                composer.SetTextWithoutNotify("");
                conversationDrafts.Remove(recipient);
                revealLatestMessage = true;
                chatScroll.verticalNormalizedPosition = 0f;
                SetHubControls();
            });
        }

        private void SetHubControls()
        {
            if (sendButton == null) return;
            composer.interactable = !actionPending;
            sendButton.interactable = !actionPending && !string.IsNullOrWhiteSpace(composer.text);
            logoutButton.interactable = !actionPending;
            foreach (var action in challengeButtons)
                action.button.interactable = !actionPending && action.available;
            foreach (Button response in responseButtons)
                response.interactable = !actionPending;
        }

        private static ScrollRect MakeList(Transform parent, string name, float x, float y, float w, float h)
        {
            Image frame = FantasyEquipmentUI.Box(parent, name, x, y, w, h, FantasyEquipmentUI.Hex("121620"));
            frame.raycastTarget = true;
            RectTransform viewport = FantasyEquipmentUI.Rect(frame.transform, "Viewport", 1f, 6f, w - ListGutter, h - 12f);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = FantasyEquipmentUI.Rect(viewport, "Items", 0f, 0f, w - ListGutter, h - 12f);
            var scroll = frame.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 42f;
            EquipmentPanelLayout.AddScrollbar(scroll);
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return scroll;
        }

        private static void ShowEmpty(Transform content, string message, float width)
        {
            PlainText(content, "EmptyOnlineList", message, 15f, 9f, width - 20f, 48f, 25f,
                FantasyEquipmentUI.Muted);
        }

        private static void FinishList(ScrollRect scroll, float rowsHeight, float position)
        {
            scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(rowsHeight, scroll.viewport.rect.height));
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = position;
        }
    }
}
