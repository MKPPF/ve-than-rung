using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using TMPro;
using TopDownGame.Core;
using TopDownGame.Online;
using TopDownGame.Save;
using TopDownGame.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TopDownGame.Tests.PlayMode
{
    /// <summary>Exercises shared world presence, chat and duels with two identities against the same service.</summary>
    public sealed class OnlineDuelFlowTests
    {
        private string endpoint;
        private string peerToken;
        private string preferenceKey;
        private string originalPreference;
        private bool previousMobilePreview;

        [UnityTest]
        public IEnumerator TwoAccountsChatAcceptAndReturnWithoutSavingArenaProgress()
        {
            ConfigureTest(mobilePreview: true);
            MainMenuController.SkipSplashOnce = true;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            MenuDialog dialog = Object.FindAnyObjectByType<MenuDialog>();
            if (dialog != null && dialog.IsOpen)
            {
                Click("CloseDialog");
                yield return null;
            }
            OnlineSession session = OnlineSession.Instance;
            Assert.That(session, Is.Not.Null);
            string previousRevision = GameProgressManager.Instance.LocalSaveRevision;
            string unique = Guid.NewGuid().ToString("N").Substring(0, 10);
            string first = "Unity_" + unique, peer = "Peer_" + unique, password = "PlayTest_" + unique;

            yield return Post("/register", $"{{\"username\":\"{peer}\",\"password\":\"{password}\"}}", null,
                response => peerToken = JsonUtility.FromJson<PeerIdentity>(response).token);
            Assert.That(peerToken, Is.Not.Null.And.Not.Empty);
            yield return PublishPeerPresence();

            Click("OnlineButton");
            Assert.That(Object.FindAnyObjectByType<OnlineLobbyUI>().IsOpen, Is.True,
                $"Menu should open online play. Input blocked: {GameplayState.IsInputBlocked}.");
            Assert.That(GameObject.Find("OnlineSafeArea"), Is.Not.Null);
            Input("OnlineEndpoint", endpoint);
            Input("OnlineUsername", first);
            Input("OnlinePassword", password);
            Click("OnlineRegister");
            yield return Until(() => session.IsAuthenticated && session.State.players.Any(player => player.username == peer),
                "Both accounts should be present in the same online hub.");
            Assert.That(GameObject.Find("OnlineHubPanel"), Is.Not.Null);

            string greeting = "Chào từ Unity " + unique;
            Input("OnlineChatInput", greeting);
            Click("OnlineSendChat");
            yield return Until(() => session.State.chat.Any(message => message.username == first && message.text == greeting),
                "The server should broadcast the Unity player's message.");
            yield return Post("/state", "{\"inLobby\":true,\"afterChat\":0}", peerToken, response =>
                Assert.That(JsonUtility.FromJson<OnlineState>(response).chat.Any(message => message.text == greeting), Is.True));

            Assert.That(session.ServerLabel, Is.Not.Empty);
            Assert.That(session.DirectChatAvailable, Is.True);
            Click("OnlineDirectChat");
            string privateMessage = "Chào riêng " + unique;
            Input("OnlineChatInput", privateMessage);
            Click("OnlineSendChat");
            yield return Until(() => session.State.chat.Any(message =>
                    message.username == first && message.target == peer && message.text == privateMessage),
                "Selecting a player should send to their private conversation.");
            yield return Post("/state", "{\"inLobby\":true,\"includeDirect\":true}", peerToken, response =>
            {
                OnlineState view = JsonUtility.FromJson<OnlineState>(response);
                Assert.That(view.serverId, Is.EqualTo(session.State.serverId));
                Assert.That(view.players.Any(player => player.username == first), Is.True);
                Assert.That(view.chat.Any(message => message.target == peer && message.text == privateMessage), Is.True);
            });
            yield return Post("/state", "{\"inLobby\":true}", peerToken, response =>
                Assert.That(JsonUtility.FromJson<OnlineState>(response).chat.Any(message => message.text == privateMessage), Is.False));
            string reply = "Nhận được rồi " + unique;
            yield return Post("/chat", $"{{\"target\":\"{first}\",\"text\":\"{reply}\"}}", peerToken, _ => { });
            yield return Until(() => session.State.chat.Any(message =>
                    message.username == peer && message.target == first && message.text == reply),
                "The selected contact should be able to answer privately.");
            Click("OnlinePublicChat");

            yield return Post("/challenge", $"{{\"target\":\"{first}\"}}", peerToken, _ => { });
            yield return Until(() => session.State.incoming.Any(request => request.username == peer),
                "The Unity client should receive the invite.");
            Assert.That(session.State.incoming.Single(request => request.username == peer).id, Is.Not.Empty);
            Click("OnlineAcceptChallenge");
            yield return Until(() => SceneManager.GetActiveScene().name == OnlineSession.ArenaScene && session.State.arena != null,
                "Accepting an invite should load the duel arena.");
            Assert.That(Object.FindAnyObjectByType<OnlineArenaController>(), Is.Not.Null);
            Assert.That(GameObject.FindWithTag("Player"), Is.Null);
            string arenaId = session.State.arena.id;
            yield return Post("/state", "{\"inLobby\":false,\"afterChat\":0}", peerToken, response =>
            {
                OnlineArenaState arena = JsonUtility.FromJson<OnlineState>(response).arena;
                Assert.That(arena.id, Is.EqualTo(arenaId));
                Assert.That(arena.you.username, Is.EqualTo(peer));
                Assert.That(arena.opponent.username, Is.EqualTo(first));
            });

            yield return Post("/arena/input", "{\"dx\":0,\"dy\":0,\"attack\":false,\"skill\":0}", peerToken, _ => { });
            yield return Until(() => session.State.arena.started, "Both players should be ready before the fight starts.");
            CaptureArena();
            yield return VerifyTouchControls(session);
            yield return VerifyArenaSkills(session);
            float peerStart = session.State.arena.opponent.x;
            yield return Post("/arena/input", "{\"dx\":-1,\"dy\":0,\"attack\":false}", peerToken, _ => { });
            yield return Until(() => session.State.arena?.opponent.x < peerStart - 0.08f,
                "The Unity client should receive the second fighter's movement.");
            yield return Post("/arena/leave", "{}", peerToken, _ => { });
            yield return Until(() => session.State.arena?.status == "finished",
                "The duel should finish for the remaining fighter after a forfeit.");
            Assert.That(session.State.arena.winner, Is.EqualTo(first));
            Assert.That(session.State.arena.reason, Is.EqualTo("forfeit"));
            session.LeaveArena();
            yield return Until(() => SceneManager.GetActiveScene().name == "MainMenu",
                "Leaving should return to the source hub.");
            Assert.That(GameProgressManager.Instance.LocalSaveRevision, Is.EqualTo(previousRevision));
        }

        [UnityTest]
        public IEnumerator PlayersSeeAndSelectMovingAvatarsAtTheRestCamp()
        {
            ConfigureTest(mobilePreview: false);
            yield return SceneManager.LoadSceneAsync("Lobby");
            yield return null;

            var tutorial = GameObject.Find("FirstEntryTutorial")?.GetComponent<MenuDialog>();
            if (tutorial != null && tutorial.IsOpen)
            {
                tutorial.Close();
                yield return null;
            }

            OnlineSession session = OnlineSession.Instance;
            var lobbyUI = Object.FindAnyObjectByType<OnlineLobbyUI>();
            var localPlayer = GameObject.FindWithTag("Player");
            Assert.That(session, Is.Not.Null);
            Assert.That(lobbyUI, Is.Not.Null);
            Assert.That(localPlayer, Is.Not.Null);
            Assert.That(lobbyUI.IsOpen, Is.False);

            Vector3 spawn = GameObject.Find("PlayerSpawnPoint").transform.position;
            localPlayer.GetComponent<Rigidbody2D>().position = spawn;
            localPlayer.transform.position = spawn;
            Physics2D.SyncTransforms();
            yield return null;

            string unique = Guid.NewGuid().ToString("N").Substring(0, 10);
            string first = "Camp_" + unique, peer = "Guest_" + unique, password = "PlayTest_" + unique;
            yield return Post("/register", $"{{\"username\":\"{peer}\",\"password\":\"{password}\"}}", null,
                response => peerToken = JsonUtility.FromJson<PeerIdentity>(response).token);
            Assert.That(peerToken, Is.Not.Null.And.Not.Empty);
            yield return PublishPeerPresence();

            bool signedIn = false;
            string signInError = null;
            session.Authenticate(endpoint, first, password, register: true, result =>
            {
                signInError = result;
                signedIn = true;
            });
            yield return Until(() => signedIn, "Sign-in for the physical rest camp should complete.");
            Assert.That(signInError, Is.Null);
            yield return Until(() => session.State.players.Any(player => player.username == peer),
                "The text-only peer should join the roster.");
            Assert.That(session.State.lobbyPlayers, Is.Empty, "A chat-only account must not create a world avatar.");

            Vector2 peerStart = (Vector2)spawn + new Vector2(1.5f, 0.6f);
            string stationaryPose = PeerPose(peerStart, moving: false);
            yield return Post("/state", stationaryPose, peerToken, response =>
            {
                OnlineState view = JsonUtility.FromJson<OnlineState>(response);
                Assert.That(view.serverId, Is.EqualTo(session.State.serverId));
                Assert.That(view.lobbyPlayers.Any(player => player.username == first), Is.True,
                    "The local avatar should have been published with the chat overlay closed.");
            });
            yield return Until(() => FindCampAvatar(peer) != null, "The remote avatar should appear in the rest camp.");
            var avatar = FindCampAvatar(peer);
            Assert.That(avatar.GetComponentInChildren<TMP_Text>()?.text, Is.EqualTo(peer));
            var appearance = avatar.transform.Find("Presentation/Body")?.GetComponent<SpriteRenderer>();
            Assert.That(appearance, Is.Not.Null);
            Assert.That(appearance.enabled && appearance.sprite != null, Is.True,
                "The peer should have a visible character sprite.");
            Assert.That(Vector2.Distance(avatar.transform.position, peerStart), Is.LessThan(0.1f));
            Assert.That(lobbyUI.IsOpen, Is.False, "Publishing and rendering poses should not open chat.");

            Vector2 peerEnd = peerStart + Vector2.right * 1.1f;
            string movingPose = PeerPose(peerEnd, moving: true);
            yield return Post("/state", movingPose, peerToken, _ => { });
            yield return Until(() => avatar != null && Vector2.Distance(avatar.transform.position, peerEnd) < 0.16f,
                "The existing avatar should move to the peer's new position.");
            var world = Object.FindAnyObjectByType<OnlineLobbyWorld>();
            Assert.That(world.TryOpenConversationAt(Camera.main.WorldToScreenPoint(appearance.bounds.center)), Is.True,
                "Selecting the visible guest should open its private conversation.");
            Assert.That(lobbyUI.IsOpen, Is.True);
            Assert.That(GameObject.Find("OnlineChatTitle")?.GetComponent<TMP_Text>().text, Does.Contain(peer));

            lobbyUI.Close();
            yield return PublishPeerPresence();
            yield return Until(() => FindCampAvatar(peer) == null,
                "A peer that returns to chat-only presence should disappear from the rest camp.");
            yield return Post("/state", movingPose, peerToken, response =>
                Assert.That(JsonUtility.FromJson<OnlineState>(response).lobbyPlayers.Any(player => player.username == first),
                    Is.True, "The local player should remain in the rest camp."));
            yield return Until(() => FindCampAvatar(peer) != null, "The avatar should reappear when the peer rejoins the camp.");
            MainMenuController.SkipSplashOnce = true;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            Assert.That(FindCampAvatar(peer), Is.Null, "Leaving the rest camp should destroy its avatars.");
            bool localStillInCamp = true;
            double deadline = Time.realtimeSinceStartupAsDouble + 2.0;
            while (localStillInCamp && Time.realtimeSinceStartupAsDouble < deadline)
            {
                yield return Post("/state", movingPose, peerToken, response =>
                    localStillInCamp = JsonUtility.FromJson<OnlineState>(response).lobbyPlayers
                        .Any(player => player.username == first));
                if (localStillInCamp) yield return new WaitForSecondsRealtime(0.15f);
            }
            Assert.That(localStillInCamp, Is.False, "The peer should stop seeing the local avatar after it leaves the scene.");
        }

        private void ConfigureTest(bool mobilePreview)
        {
            previousMobilePreview = MobileInputState.PreviewInEditor;
            peerToken = null;
            preferenceKey = null;
            endpoint = Environment.GetEnvironmentVariable("TOPDOWN_TEST_ONLINE_URL");
            if (string.IsNullOrWhiteSpace(endpoint)) Assert.Ignore("TOPDOWN_TEST_ONLINE_URL is not configured.");
            Assert.That(GamePreferences.IsAutomatedTestRun, Is.True);
            MobileInputState.PreviewInEditor = mobilePreview;
            preferenceKey = GamePreferences.Key("TopDownGame.MultiplayerUrl");
            originalPreference = PlayerPrefs.HasKey(preferenceKey) ? PlayerPrefs.GetString(preferenceKey) : null;
        }

        private static string PeerPose(Vector2 position, bool moving) => FormattableString.Invariant(
            $"{{\"inLobby\":true,\"lobbyPose\":{{\"x\":{position.x},\"y\":{position.y},\"hero\":\"ThanhGiong\",\"facingX\":1,\"facingY\":0,\"moving\":{(moving ? "true" : "false")}}}}}");

        private static GameObject FindCampAvatar(string username) =>
            GameObject.Find("OnlineLobbyWorld")?.transform.Find("LobbyPeer:" + username)?.gameObject;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            MobileInputState.PreviewInEditor = previousMobilePreview;
            if (preferenceKey == null) yield break;
            if (!string.IsNullOrEmpty(peerToken))
                yield return Post("/logout", "{}", peerToken, _ => { });
            OnlineSession session = OnlineSession.Instance;
            if (session != null && session.IsAuthenticated)
            {
                bool signedOut = false;
                session.Logout(_ => signedOut = true);
                yield return Until(() => signedOut, "Logout should complete.");
            }
            if (originalPreference == null) PlayerPrefs.DeleteKey(preferenceKey);
            else PlayerPrefs.SetString(preferenceKey, originalPreference);
        }

        private IEnumerator PublishPeerPresence() =>
            Post("/state", "{\"inLobby\":true,\"afterChat\":0}", peerToken, _ => { });

        private static IEnumerator VerifyTouchControls(OnlineSession session)
        {
            bool previousPreview = MobileInputState.PreviewInEditor;
            MobileInputState.PreviewInEditor = true;
            OnlineArenaJoystick joystick = null;
            try
            {
                yield return Until(() => GameObject.Find("DuelTouchControls") != null, "Touch controls should appear.");
                joystick = GameObject.Find("DuelJoystick").GetComponent<OnlineArenaJoystick>();
                var rect = (RectTransform)joystick.transform;
                Canvas.ForceUpdateCanvases();
                Vector3 right = rect.TransformPoint(Vector3.right * rect.rect.width * 0.31f);
                joystick.OnPointerDown(new PointerEventData(EventSystem.current)
                {
                    pointerId = 1,
                    button = PointerEventData.InputButton.Left,
                    position = RectTransformUtility.WorldToScreenPoint(null, right)
                });
                Assert.That(joystick.Direction.x, Is.GreaterThan(0.8f));
                float previousX = session.State.arena.you.x;
                int previousAttack = session.State.arena.you.attackSeq;
                Click("DuelAttack");
                yield return Until(() => session.State.arena?.you.x > previousX + 0.1f &&
                    session.State.arena?.you.attackSeq > previousAttack,
                    "The server should receive movement and attacks from the touch controls.");
            }
            finally
            {
                if (joystick != null) joystick.Release();
                MobileInputState.PreviewInEditor = previousPreview;
            }
        }

        private IEnumerator VerifyArenaSkills(OnlineSession session)
        {
            Assert.That(GameObject.Find("DuelSkillQ"), Is.Not.Null);
            Assert.That(GameObject.Find("DuelSkillE"), Is.Not.Null);
            Assert.That(GameObject.Find("DuelSkillR").GetComponent<Button>().interactable, Is.False);
            Assert.That(GameObject.Find("DuelMana"), Is.Not.Null);
            var fireball = GameObject.Find("DuelLocalFighterFireballGlow").GetComponent<SpriteRenderer>();
            Assert.That(fireball.enabled, Is.False, "The arena should start with no visible projectile.");
            Click("DuelSkillF");
            yield return Until(() => session.State.arena?.you.lastSkill == ArenaSkill.Shield &&
                session.State.arena.you.shieldRemaining > 0, "Touch should activate the shield on the server.");
            Assert.That(session.State.arena.you.mana, Is.LessThan(100));
            Assert.That(session.State.arena.you.cooldowns[3], Is.GreaterThan(0f));
            Assert.That(GameObject.Find("DuelLocalFighterShieldAura").GetComponent<SpriteRenderer>().enabled, Is.True);
            yield return Post("/state", "{\"inLobby\":false}", peerToken, response =>
                Assert.That(JsonUtility.FromJson<OnlineState>(response).arena.opponent.shieldRemaining, Is.GreaterThan(0f)));

            yield return Until(() => GameObject.Find("DuelSkillQ").GetComponent<Button>().interactable,
                "The cast lock should clear on the skill bar.");
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Until(() => session.State.arena?.you.lastSkill == ArenaSkill.Fireball && fireball.enabled,
                    "The keyboard shortcut should launch a visible server fireball.");
                Assert.That(session.State.arena.you.cooldowns[0], Is.GreaterThan(0f));
                CaptureArena();
                yield return Until(() => !fireball.enabled, "The projectile should disappear after impact or expiry.");
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        private IEnumerator Post(string path, string json, string bearer, Action<string> completed)
        {
            using var request = new UnityWebRequest(endpoint.TrimEnd('/') + "/v1" + path, "POST",
                new DownloadHandlerBuffer(), new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)));
            request.timeout = 10;
            request.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(bearer)) request.SetRequestHeader("Authorization", "Bearer " + bearer);
            yield return request.SendWebRequest();
            Assert.That(request.result, Is.EqualTo(UnityWebRequest.Result.Success),
                $"{path} {request.error} {request.downloadHandler.text}");
            completed(request.downloadHandler.text);
        }

        private static IEnumerator Until(Func<bool> condition, string context)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 12;
            while (!condition() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(condition(), Is.True, context);
        }

        private static void Input(string name, string text)
        {
            var field = GameObject.Find(name)?.GetComponent<TMP_InputField>();
            Assert.That(field, Is.Not.Null, name);
            field.text = text;
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, name);
            Assert.That(button.interactable, Is.True, name);
            button.onClick.Invoke();
        }

        private static void CaptureArena()
        {
#if UNITY_EDITOR
            const int width = 1280, height = 800;
            Camera camera = Camera.main;
            var canvas = GameObject.Find("DuelHud").GetComponent<Canvas>();
            var target = new RenderTexture(width, height, 24);
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture previousTarget = camera.targetTexture, previousActive = RenderTexture.active;
            RenderMode previousMode = canvas.renderMode;
            Camera previousCamera = canvas.worldCamera;
            float previousPlane = canvas.planeDistance;
            try
            {
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                Directory.CreateDirectory("Assets/Screenshots");
                File.WriteAllBytes("Assets/Screenshots/TrucTuyen_DauTruong.png", image.EncodeToPNG());
            }
            finally
            {
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
                canvas.planeDistance = previousPlane;
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                target.Release();
                Object.Destroy(target);
                Object.Destroy(image);
            }
#endif
        }

        [Serializable] private sealed class PeerIdentity { public string token; }
    }
}
