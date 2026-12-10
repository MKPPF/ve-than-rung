using System;
using System.Collections.Generic;
using TMPro;
using TopDownGame.Core;
using TopDownGame.Player;
using TopDownGame.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TopDownGame.Online
{
    /// <summary>Presents remote players in the rest area without spawning a second gameplay player or physics body.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class OnlineLobbyWorld : MonoBehaviour
    {
        private const float InterpolationSpeed = 14f;
        private const float PresenceTimeout = 3f;
        private const float OverlapDistance = 0.52f;
        private const float PeerSpacing = 1.2f;
        private readonly Dictionary<string, PeerView> peers = new(StringComparer.Ordinal);
        private readonly HashSet<string> present = new(StringComparer.Ordinal);
        private readonly List<string> departed = new();
        private readonly List<RaycastResult> pointerHits = new();
        private OnlineSession session;
        private PlayerCharacterAnimator localAnimator;
        private Camera worldCamera;
        private OnlineLobbyUI lobbyUI;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= AddToLobby;
            SceneManager.sceneLoaded += AddToLobby;
        }

        private static void AddToLobby(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != OnlineSession.LobbyScene) return;
            var world = new GameObject(nameof(OnlineLobbyWorld));
            SceneManager.MoveGameObjectToScene(world, scene);
            world.AddComponent<OnlineLobbyWorld>();
        }

        private void OnEnable() => BindSession();

        private void BindSession()
        {
            session = OnlineSession.Instance;
            if (session == null) return;
            session.Changed += Synchronize;
            Synchronize();
        }

        private void OnDisable()
        {
            if (session != null) session.Changed -= Synchronize;
            session = null;
            ClearPeers();
        }

        private void Synchronize()
        {
            if (!session.IsAuthenticated || session.LastContactAge >= PresenceTimeout)
            {
                ClearPeers();
                return;
            }

            if (localAnimator == null)
                localAnimator = GameObject.FindWithTag("Player")?.GetComponent<PlayerCharacterAnimator>();

            present.Clear();
            foreach (OnlineLobbyPlayer player in session.State.lobbyPlayers)
            {
                if (player == null || string.IsNullOrEmpty(player.username) || player.username == session.Username)
                    continue;
                if (!peers.TryGetValue(player.username, out PeerView peer))
                {
                    peer = new PeerView(transform, player.username, localAnimator);
                    peers.Add(player.username, peer);
                }
                peer.Accept(player);
                present.Add(player.username);
            }

            departed.Clear();
            foreach (string username in peers.Keys)
                if (!present.Contains(username)) departed.Add(username);
            foreach (string username in departed)
            {
                peers[username].Remove();
                peers.Remove(username);
            }
        }

        private void ClearPeers()
        {
            foreach (PeerView peer in peers.Values) peer.Remove();
            peers.Clear();
        }

        private void Update()
        {
            if (session == null) BindSession();
            if (peers.Count == 0 || session == null) return;
            if (session.LastContactAge >= PresenceTimeout)
            {
                ClearPeers();
                return;
            }

            float delta = Time.unscaledDeltaTime;
            float blend = 1f - Mathf.Exp(-InterpolationSpeed * delta);
            foreach (PeerView peer in peers.Values)
                peer.Present(blend, FindPresentationOffset(peer));

            if (GameplayState.IsInputBlocked || GameplayState.ModalClosedThisFrame) return;
            if (Touchscreen.current != null && MobileInputState.Enabled)
            {
                foreach (var touch in Touchscreen.current.touches)
                    if (touch.press.wasPressedThisFrame && TryOpenConversationAt(touch.position.ReadValue()))
                        return;
            }
            else if (Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                TryOpenConversationAt(Mouse.current.position.ReadValue());
            }
        }

        private Vector2 FindPresentationOffset(PeerView peer)
        {
            const float overlapDistanceSquared = OverlapDistance * OverlapDistance;
            int slot = localAnimator != null &&
                ((Vector2)localAnimator.transform.position - peer.Target).sqrMagnitude < overlapDistanceSquared ? 1 : 0;
            foreach (PeerView other in peers.Values)
            {
                if (string.CompareOrdinal(other.Username, peer.Username) < 0 &&
                    (other.Target - peer.Target).sqrMagnitude < overlapDistanceSquared)
                    slot++;
            }

            if (slot == 0) return Vector2.zero;
            // Leave room around the shared spawn without moving the peer's synced root.
            int row = (slot - 1) / 6;
            int side = slot % 2 == 0 ? -1 : 1;
            int column = ((slot - 1) / 2) % 3 + 1;
            return new Vector2(side * column * PeerSpacing, -row * PeerSpacing);
        }

        /// <summary>Opens the tapped peer's conversation if world input is available at that point.</summary>
        public bool TryOpenConversationAt(Vector2 screenPosition)
        {
            if (peers.Count == 0 || session == null || !session.DirectChatAvailable ||
                GameplayState.IsInputBlocked || GameplayState.ModalClosedThisFrame || IsOverInterface(screenPosition))
                return false;

            if (worldCamera == null) worldCamera = Camera.main;
            if (worldCamera == null || !worldCamera.pixelRect.Contains(screenPosition)) return false;

            Vector3 screen = new Vector3(screenPosition.x, screenPosition.y,
                worldCamera.WorldToScreenPoint(Vector3.zero).z);
            Vector2 point = worldCamera.ScreenToWorldPoint(screen);
            PeerView selected = null;
            float nearest = float.PositiveInfinity;
            foreach (PeerView peer in peers.Values)
            {
                if (!peer.Contains(point, screenPosition, worldCamera)) continue;
                float distance = (point - peer.BodyCenter).sqrMagnitude;
                if (distance >= nearest) continue;
                selected = peer;
                nearest = distance;
            }

            if (selected == null) return false;
            if (lobbyUI == null) lobbyUI = FindAnyObjectByType<OnlineLobbyUI>();
            if (lobbyUI == null) return false;
            lobbyUI.OpenConversation(selected.Username);
            return lobbyUI.IsOpen;
        }

        private bool IsOverInterface(Vector2 position)
        {
            EventSystem events = EventSystem.current;
            if (events == null) return false;
            pointerHits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = position }, pointerHits);
            return pointerHits.Count > 0;
        }

        private sealed class PeerView
        {
            private const float TeleportDistanceSquared = 16f;
            private const float AvatarScale = 0.8f;
            private readonly Transform actor;
            private readonly Transform presentation;
            private readonly SpriteRenderer body;
            private readonly RectTransform nameplate;
            private readonly PlayerCharacterAnimator forestArt;
            private readonly Sprite forestIdle;
            private HumanHeroArt heroArt;
            private string heroId;
            private Vector2 facing = Vector2.down;
            private bool moving;
            private bool hasSnapshot;
            private bool hasPresentation;
            private float gaitPhase;

            public string Username { get; }
            public Vector2 Target { get; private set; }
            public Vector2 BodyCenter => body.bounds.center;

            public PeerView(Transform parent, string username, PlayerCharacterAnimator localAnimator)
            {
                Username = username;
                forestArt = localAnimator;
                forestIdle = localAnimator != null ? localAnimator.IdleSprite :
                    ForestWarriorVisualFactory.GetHeroPortraitSprite();
                actor = new GameObject("LobbyPeer:" + username).transform;
                actor.SetParent(parent, false);
                presentation = new GameObject("Presentation").transform;
                presentation.SetParent(actor, false);

                var ring = new GameObject("OnlineRing").AddComponent<SpriteRenderer>();
                ring.transform.SetParent(presentation, false);
                ring.transform.localPosition = new Vector3(0f, -0.59f);
                ring.transform.localScale = new Vector3(0.95f, 0.32f, 1f);
                ring.sprite = RuntimeSpriteFactory.RingSprite;
                ring.color = new Color(0.35f, 0.89f, 0.76f, 0.86f);
                ring.sortingOrder = 9;

                body = new GameObject("Body").AddComponent<SpriteRenderer>();
                body.transform.SetParent(presentation, false);
                body.transform.localScale = Vector3.one * AvatarScale;
                body.sortingOrder = 10;
                body.sprite = forestIdle;
                nameplate = CreateNameplate(presentation, username);
            }

            private static RectTransform CreateNameplate(Transform parent, string username)
            {
                const float width = 242f;
                const float height = 36f;
                var obj = new GameObject("Nameplate", typeof(RectTransform), typeof(Canvas));
                var rect = (RectTransform)obj.transform;
                rect.SetParent(parent, false);
                rect.localScale = Vector3.one * 0.01f;
                rect.localPosition = new Vector3(0f, 0.77f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.sizeDelta = new Vector2(width, height);
                Canvas canvas = obj.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.overrideSorting = true;
                canvas.sortingOrder = 29;

                Transform frame = FantasyEquipmentUI.Frame(rect, "PeerLabel", 0, 0, width, height,
                    new Color(0.055f, 0.09f, 0.10f, 0.93f));
                FantasyEquipmentUI.Box(frame, "Accent", 4f, 5f, 3f, height - 10f, FantasyEquipmentUI.Accent);
                TMP_Text text = FantasyEquipmentUI.Text(frame, "Username", username, 12f, 2f, width - 24f, height - 4f,
                    20f, FantasyEquipmentUI.TextColor, TextAlignmentOptions.Center);
                text.richText = false;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Ellipsis;
                float nameplateWidth = Mathf.Clamp(text.preferredWidth + 26f, 90f, width);
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, nameplateWidth);
                foreach (RectTransform item in frame.GetComponentsInChildren<RectTransform>())
                    item.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                        Mathf.Max(3f, item.rect.width - (item.name == "Accent" ? 0f : width - nameplateWidth)));
                return rect;
            }

            public void Accept(OnlineLobbyPlayer player)
            {
                Target = new Vector2(player.x, player.y);
                if (!hasSnapshot || (Target - (Vector2)actor.position).sqrMagnitude > TeleportDistanceSquared)
                    actor.position = Target;
                hasSnapshot = true;
                moving = player.moving;
                Vector2 direction = new Vector2(player.facingX, player.facingY);
                if (direction.sqrMagnitude > 0.001f) facing = direction;
                if (heroId == player.hero) return;
                heroId = player.hero;
                heroArt = Enum.TryParse(heroId, out HeroCharacterId hero) ? HumanHeroArt.Get(hero) : null;
            }

            public void Present(float blend, Vector2 separation)
            {
                Vector2 old = actor.position;
                Vector2 next = Vector2.Lerp(old, Target, blend);
                actor.position = (next - Target).sqrMagnitude < 0.000001f ? Target : next;
                presentation.localPosition = hasPresentation
                    ? Vector2.Lerp(presentation.localPosition, separation, blend)
                    : separation;
                hasPresentation = true;

                float traveled = Vector2.Distance(old, next);
                bool walking = moving || (next - Target).sqrMagnitude >= 0.0025f;
                if (walking) gaitPhase = Mathf.Repeat(gaitPhase + traveled * PlayerMovement.DefaultGaitCyclesPerUnit, 1f);
                bool mirror = facing.x < 0f && Mathf.Abs(facing.x) >= Mathf.Abs(facing.y);
                Sprite sprite = heroArt != null ? heroArt.Locomotion(facing, gaitPhase, walking, out mirror) :
                    forestArt != null ? forestArt.SampleForestWarriorLobbySprite(facing, gaitPhase, walking, out mirror) :
                    forestIdle;
                body.sprite = sprite != null ? sprite : forestIdle;
                body.flipX = mirror;
            }

            public bool Contains(Vector2 point, Vector2 screenPosition, Camera camera)
            {
                Bounds bounds = body.bounds;
                if (point.x >= bounds.min.x && point.x <= bounds.max.x &&
                    point.y >= bounds.min.y && point.y <= bounds.max.y)
                    return true;
                return RectTransformUtility.RectangleContainsScreenPoint(nameplate, screenPosition, camera);
            }

            public void Remove()
            {
                actor.gameObject.SetActive(false);
                Destroy(actor.gameObject);
            }
        }
    }
}
