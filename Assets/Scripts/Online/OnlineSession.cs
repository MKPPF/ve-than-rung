using System;
using System.Collections;
using System.IO;
using System.Net;
using System.Text;
using TopDownGame.Core;
using TopDownGame.Maps;
using TopDownGame.Player;
using TopDownGame.Save;
using TopDownGame.Skills;
using TopDownGame.UI;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace TopDownGame.Online
{
    /// <summary>Owns the online identity, shared rest-area presence and server-assigned duels.</summary>
    public sealed class OnlineSession : MonoBehaviour
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        public const string DefaultServerUrl = "http://127.0.0.1:8765";
#else
        public const string DefaultServerUrl = "http://127.0.0.1:18765";
#endif
        public const string ArenaScene = "DuelArena";
        internal const string LobbyScene = "Lobby";
        private const string ServerPreference = "TopDownGame.MultiplayerUrl";
        private const string ConnectionError = "Không kết nối được với máy chủ.";
        private const string InvalidResponse = "Máy chủ trả về dữ liệu không hợp lệ.";
        private const string SignInRequired = "Vui lòng đăng nhập lại.";
        private const float LobbyPollInterval = 0.55f;
        private const float LobbyWorldPollInterval = 0.18f;
        private const float ArenaPollInterval = 1f / 12f;

        private string token;
        private int generation;
        private bool authenticating;
        private bool polling;
        private bool leavingArena;
        private string dismissedArena;
        private string returnScene = "MainMenu";
        private AsyncOperation sceneLoad;
        private double nextPoll;
        private double lastContact = double.NegativeInfinity;
        private Vector2 movement;
        private bool attackQueued;
        private ArenaSkill skillQueued;
        private PlayerMovement lobbyMovement;
        private PlayerCharacterAnimator lobbyAnimator;
        private ThanhGiongHeroController lobbyHero;
        private readonly LobbyStateRequest lobbyRequest = new LobbyStateRequest
        {
            inLobby = true,
            lobbyPose = new OnlineLobbyPose()
        };

        public static OnlineSession Instance { get; private set; }
        public bool IsAuthenticated => !string.IsNullOrEmpty(token);
        public string Username { get; private set; } = "";
        public string ServerUrl { get; private set; } = DefaultServerUrl;
        public OnlineState State { get; private set; } = new OnlineState().WithArrays();
        public string ServerLabel => string.IsNullOrEmpty(State.serverId) ? "" :
            State.serverId.Substring(0, Math.Min(8, State.serverId.Length));
        public bool DirectChatAvailable => State.directChat;
        public double LastContactAge => Time.realtimeSinceStartupAsDouble - lastContact;
        public string LastError { get; private set; } = "";
        public event Action Changed;
        public event Action<string> ArenaRequested;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureInstance()
        {
            if (Instance == null)
                new GameObject(nameof(OnlineSession)).AddComponent<OnlineSession>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            string configured = Environment.GetEnvironmentVariable("TOPDOWN_MULTIPLAYER_URL");
            string saved = PlayerPrefs.GetString(GamePreferences.Key(ServerPreference), DefaultServerUrl);
            if (TryNormalizeServerUrl(configured, out string address) || TryNormalizeServerUrl(saved, out address))
                ServerUrl = address;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }

        public static bool TryNormalizeServerUrl(string value, out string normalized)
        {
            normalized = null;
            if (string.IsNullOrWhiteSpace(value) || value.Length > 300 ||
                !Uri.TryCreate(value.Trim(), UriKind.Absolute, out Uri uri) ||
                string.IsNullOrEmpty(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo) ||
                !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment)) return false;

            bool allowed = uri.Scheme == Uri.UriSchemeHttps;
#if UNITY_EDITOR || DEVELOPMENT_BUILD || TOPDOWN_LAN_BUILD
            allowed |= uri.Scheme == Uri.UriSchemeHttp && IsPrivateHost(uri);
#endif
            if (!allowed) return false;
            normalized = uri.AbsoluteUri.TrimEnd('/');
            return true;
        }

        private static bool IsPrivateHost(Uri uri)
        {
            if (uri.IsLoopback) return true;
            if (!IPAddress.TryParse(uri.Host, out IPAddress address)) return false;
            byte[] bytes = address.GetAddressBytes();
            return bytes.Length == 4 && (bytes[0] == 10 ||
                (bytes[0] == 192 && bytes[1] == 168) ||
                (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31));
        }

        public void Authenticate(string serverUrl, string username, string password, bool register, Action<string> completed)
        {
            if (authenticating || IsAuthenticated)
            {
                completed?.Invoke("Hãy đăng xuất trước khi đổi tài khoản.");
                return;
            }
            if (!TryNormalizeServerUrl(serverUrl, out string address))
            {
                completed?.Invoke("Nhập địa chỉ HTTPS hợp lệ. Bản LAN cho phép HTTP trong mạng riêng.");
                return;
            }
            username = username?.Trim() ?? "";
            if (username.Length < 3 || username.Length > 24)
            {
                completed?.Invoke("Tên tài khoản phải có từ 3 đến 24 ký tự.");
                return;
            }
            if (password == null || password.Length < 8 || password.Length > 128)
            {
                completed?.Invoke("Mật khẩu phải có từ 8 đến 128 ký tự.");
                return;
            }
            authenticating = true;
            StartCoroutine(SignIn(address, new Credentials { username = username, password = password }, register, completed));
        }

        public void Logout(Action<string> completed = null)
        {
            if (authenticating)
            {
                completed?.Invoke("Đang xử lý đăng nhập.");
                return;
            }
            string previousToken = token;
            string address = ServerUrl;
            ResetIdentity("");
            if (SceneManager.GetActiveScene().name == ArenaScene) ReturnFromArena();
            if (string.IsNullOrEmpty(previousToken)) completed?.Invoke(null);
            else StartCoroutine(Post(address, "/logout", "{}", previousToken, 3,
                (_, error, status) => completed?.Invoke(status == 401 ? null : error)));
        }

        public void Chat(string text, Action<string> completed = null) =>
            Command("/chat", new ChatBody { text = text }, completed);

        public void ChatTo(string target, string text, Action<string> completed = null)
        {
            if (!DirectChatAvailable || string.IsNullOrWhiteSpace(target))
            {
                completed?.Invoke("Chưa thể gửi tin nhắn riêng. Hãy thử lại khi đã vào sảnh.");
                return;
            }
            Command("/chat", new ChatBody { text = text, target = target }, completed);
        }

        public void Challenge(string target, Action<string> completed = null) =>
            Command("/challenge", new ChallengeBody { target = target }, completed);

        public void Respond(string id, bool accept, Action<string> completed = null) =>
            Command("/respond", new RespondBody { id = id, accept = accept }, completed);

        public void SetArenaInput(float dx, float dy, bool attack, ArenaSkill skill = ArenaSkill.None)
        {
            if (leavingArena || SceneManager.GetActiveScene().name != ArenaScene || State.arena?.status != "active") return;
            movement = Vector2.ClampMagnitude(new Vector2(dx, dy), 1f);
            attackQueued |= attack;
            if (skillQueued == ArenaSkill.None) skillQueued = skill;
        }

        internal void ClearArenaInput()
        {
            movement = Vector2.zero;
            attackQueued = false;
            skillQueued = ArenaSkill.None;
        }

        public void LeaveArena(Action<string> completed = null)
        {
            if (leavingArena || SceneManager.GetActiveScene().name != ArenaScene) return;
            leavingArena = true;
            dismissedArena = State.arena?.id ?? dismissedArena;
            ClearArenaInput();
            if (IsAuthenticated)
                StartCoroutine(Post(ServerUrl, "/arena/leave", "{}", token, 3, (_, error, status) =>
                {
                    if (status == 401) ResetIdentity(SignInRequired);
                    FinishArenaExit(error, completed);
                }));
            else FinishArenaExit(null, completed);
        }

        private void Update()
        {
            if (!IsAuthenticated || polling || leavingArena || Time.realtimeSinceStartupAsDouble < nextPoll) return;
            string scene = SceneManager.GetActiveScene().name;
            bool arena = scene == ArenaScene && State.arena != null;
            float pollInterval = scene switch
            {
                ArenaScene when arena => ArenaPollInterval,
                LobbyScene => LobbyWorldPollInterval,
                "MainMenu" => LobbyPollInterval,
                _ => 2f
            };
            nextPoll = Time.realtimeSinceStartupAsDouble + pollInterval;
            polling = true;
            int revision = generation;
            if (arena)
            {
                string body = JsonUtility.ToJson(new ArenaInput
                {
                    dx = movement.x, dy = movement.y, attack = attackQueued, skill = (int)skillQueued
                });
                attackQueued = false;
                skillQueued = ArenaSkill.None;
                StartCoroutine(Post(ServerUrl, "/arena/input", body, token, 3,
                    (json, error, status) => ReadArena(json, error, status, revision)));
            }
            else
            {
                string body = scene == LobbyScene && TrySampleLobbyPose()
                    ? JsonUtility.ToJson(lobbyRequest)
                    : JsonUtility.ToJson(new StateRequest { inLobby = IsHub(scene) });
                StartCoroutine(Post(ServerUrl, "/state", body, token, 4,
                    (json, error, status) => ReadState(json, error, status, revision, scene)));
            }
        }

        private bool TrySampleLobbyPose()
        {
            if (lobbyMovement == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player == null || !player.TryGetComponent(out lobbyMovement)) return false;
                lobbyAnimator = player.GetComponent<PlayerCharacterAnimator>();
                lobbyHero = player.GetComponent<ThanhGiongHeroController>();
            }

            Vector3 position = lobbyMovement.transform.position;
            Vector2 facing = lobbyAnimator != null ? lobbyAnimator.FacingDirection : Vector2.down;
            OnlineLobbyPose pose = lobbyRequest.lobbyPose;
            pose.x = position.x;
            pose.y = position.y;
            pose.hero = (lobbyHero != null ? lobbyHero.CurrentHero : HeroCharacterId.ForestWarrior).ToString();
            pose.facingX = facing.x;
            pose.facingY = facing.y;
            pose.moving = lobbyMovement.CurrentVelocity.sqrMagnitude > 0.01f;
            return true;
        }

        private IEnumerator SignIn(string address, Credentials credentials, bool register, Action<string> completed)
        {
            string body = JsonUtility.ToJson(credentials);
            credentials.password = null;
            yield return Post(address, register ? "/register" : "/login", body, null, 7, (json, error, _) =>
            {
                authenticating = false;
                if (error == null)
                {
                    Identity identity = Parse<Identity>(json);
                    if (string.IsNullOrWhiteSpace(identity?.token) || string.IsNullOrWhiteSpace(identity.username))
                        error = InvalidResponse;
                    else
                    {
                        generation++;
                        token = identity.token;
                        Username = identity.username;
                        ServerUrl = address;
                        PlayerPrefs.SetString(GamePreferences.Key(ServerPreference), address);
                        MarkContact();
                        nextPoll = 0;
                        Changed?.Invoke();
                    }
                }
                completed?.Invoke(error);
            });
        }

        private void Command(string path, object payload, Action<string> completed)
        {
            if (!IsAuthenticated)
            {
                completed?.Invoke(SignInRequired);
                return;
            }
            int revision = generation;
            StartCoroutine(Post(ServerUrl, path, JsonUtility.ToJson(payload), token, 4, (json, error, status) =>
            {
                if (revision != generation) return;
                if (status == 401) ResetIdentity(SignInRequired);
                else if (error == null)
                {
                    if (Parse<CommandResult>(json)?.ok != true) error = InvalidResponse;
                    else
                    {
                        MarkContact();
                        nextPoll = 0;
                    }
                }
                completed?.Invoke(error);
            }));
        }

        private void ReadState(string json, string error, long status, int revision, string requestedScene)
        {
            if (!FinishPoll(error, status, revision) || leavingArena ||
                requestedScene != SceneManager.GetActiveScene().name) return;
            OnlineState snapshot = Parse<OnlineState>(json);
            if (snapshot == null)
            {
                SetError(InvalidResponse);
                return;
            }
            MarkContact();
            State = snapshot.WithArrays();
            TryEnterArena();
            Changed?.Invoke();
        }

        private void ReadArena(string json, string error, long status, int revision)
        {
            if (!FinishPoll(error, status, revision) || leavingArena ||
                SceneManager.GetActiveScene().name != ArenaScene) return;
            OnlineArenaState snapshot = Parse<CommandResult>(json)?.arena;
            if (snapshot == null || snapshot.id != State.arena?.id)
            {
                State.arena = null;
                SetError("Trận đấu đã kết thúc hoặc không còn trên máy chủ.");
                return;
            }
            State.arena = snapshot;
            MarkContact();
            Changed?.Invoke();
        }

        private bool FinishPoll(string error, long status, int revision)
        {
            if (revision != generation) return false;
            polling = false;
            if (error == null) return true;
            if (status == 401)
                ResetIdentity(SignInRequired);
            else
            {
                if (status == 409 && SceneManager.GetActiveScene().name == ArenaScene) State.arena = null;
                nextPoll = Time.realtimeSinceStartupAsDouble + 0.8;
                SetError(error);
            }
            return false;
        }

        private void TryEnterArena()
        {
            OnlineArenaState arena = State.arena;
            string scene = SceneManager.GetActiveScene().name;
            if (leavingArena || sceneLoad != null || !IsHub(scene) || SceneTransition.IsLoading ||
                arena?.status != "active" || string.IsNullOrEmpty(arena.id) || arena.id == dismissedArena) return;
            if (!Application.CanStreamedLevelBeLoaded(ArenaScene))
            {
                SetError("Bản game này chưa có khu đấu trường.");
                return;
            }
            returnScene = scene;
            if (scene == LobbyScene) CaptureLobbyProgress();
            ArenaRequested?.Invoke(arena.id);
            sceneLoad = SceneManager.LoadSceneAsync(ArenaScene, LoadSceneMode.Single);
        }

        private static void CaptureLobbyProgress()
        {
            GameObject player = GameObject.FindWithTag("Player");
            GameProgressManager progress = GameProgressManager.Instance;
            if (player != null && progress != null && progress.HasSavedGame)
                progress.RememberLobbyBeforeDuel(player.GetComponent<PlayerStats>(), player.GetComponent<PlayerHealth>(),
                    player.GetComponent<SkillInventory>());
        }

        private void FinishArenaExit(string error, Action<string> completed)
        {
            State.arena = null;
            if (!string.IsNullOrEmpty(error)) SetError(error);
            ReturnFromArena();
            completed?.Invoke(error);
        }

        private void ReturnFromArena()
        {
            if (sceneLoad != null) return;
            if (returnScene == "MainMenu") MainMenuController.SkipSplashOnce = true;
            sceneLoad = SceneManager.LoadSceneAsync(returnScene, LoadSceneMode.Single);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            sceneLoad = null;
            leavingArena = false;
            ClearArenaInput();
            lobbyMovement = null;
            lobbyAnimator = null;
            lobbyHero = null;
            State.lobbyPlayers = Array.Empty<OnlineLobbyPlayer>();
            nextPoll = 0;
        }

        private void ResetIdentity(string error)
        {
            generation++;
            token = null;
            ClearArenaInput();
            Username = "";
            polling = false;
            lastContact = double.NegativeInfinity;
            State = new OnlineState().WithArrays();
            LastError = error;
            Changed?.Invoke();
        }

        private void MarkContact()
        {
            lastContact = Time.realtimeSinceStartupAsDouble;
            LastError = "";
        }

        private void SetError(string error)
        {
            if (LastError == error) return;
            LastError = error;
            Changed?.Invoke();
        }

        private static bool IsHub(string scene) => scene == "MainMenu" || scene == LobbyScene;

        private static T Parse<T>(string json) where T : class
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<T>(json); }
            catch (ArgumentException) { return null; }
        }

        private static IEnumerator Post(string address, string path, string body, string authorization,
            int timeout, Action<string, string, long> completed)
        {
            using var request = new UnityWebRequest(address + "/v1" + path, UnityWebRequest.kHttpVerbPOST,
                new BoundedDownload(), new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)));
            request.timeout = timeout;
            request.redirectLimit = 0;
            request.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(authorization)) request.SetRequestHeader("Authorization", "Bearer " + authorization);
            UnityWebRequestAsyncOperation operation;
            try { operation = request.SendWebRequest(); }
            catch (InvalidOperationException)
            {
                completed(null, ConnectionError, 0);
                yield break;
            }
            yield return operation;
            string response = request.downloadHandler.text;
            string error = request.result == UnityWebRequest.Result.Success
                ? null : Parse<ServerError>(response)?.error ?? ConnectionError;
            completed(response, error, request.responseCode);
        }

        private sealed class BoundedDownload : DownloadHandlerScript
        {
            private readonly MemoryStream response = new MemoryStream();
            internal BoundedDownload() : base(new byte[4096]) { }

            protected override bool ReceiveData(byte[] data, int count)
            {
                if (count == 0) return true;
                if (data == null || response.Length + count > 256 * 1024) return false;
                response.Write(data, 0, count);
                return true;
            }

            protected override string GetText() => Encoding.UTF8.GetString(response.GetBuffer(), 0, (int)response.Length);
        }

        [Serializable] private sealed class Credentials { public string username; public string password; }
        [Serializable] private sealed class Identity { public string username; public string token; }
        [Serializable] private sealed class ChatBody { public string text; public string target; }
        [Serializable] private sealed class ChallengeBody { public string target; }
        [Serializable] private sealed class RespondBody { public string id; public bool accept; }
        [Serializable] private class StateRequest
        {
            public bool inLobby;
            public long afterChat = 0;
            public bool includeDirect = true;
        }
        [Serializable] private sealed class LobbyStateRequest : StateRequest { public OnlineLobbyPose lobbyPose; }
        [Serializable] private sealed class ArenaInput { public float dx; public float dy; public bool attack; public int skill; }
        [Serializable] private sealed class CommandResult { public bool ok; public OnlineArenaState arena; }
        [Serializable] private sealed class ServerError { public string error; }
    }
}
