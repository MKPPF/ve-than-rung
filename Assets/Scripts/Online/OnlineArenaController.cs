using System;
using TMPro;
using TopDownGame.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TopDownGame.Online
{
    /// <summary>Renders an isolated duel and relays player input while the server decides movement and damage.</summary>
    [DisallowMultipleComponent]
    public sealed partial class OnlineArenaController : MonoBehaviour
    {
        private const double ReconnectThreshold = 2.5d;
        private const float FieldHalfWidthWithMargin = 7.2f;
        private const float FieldHalfHeightWithMargin = 4.7f;

        [Header("Arena presentation")]
        [SerializeField] private Camera arenaCamera;
        [SerializeField] private Sprite fighterIdle;
        [SerializeField] private Sprite[] fighterWalk;
        [SerializeField] private Sprite[] fighterAttack;

        private OnlineSession session;
        private FighterView localView;
        private FighterView opponentView;
        private RectTransform safeArea;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private TMP_Text connectionLabel;
        private Button leaveButton;
        private GameObject dialog;
        private TMP_Text dialogTitle;
        private TMP_Text dialogDetail;
        private Button dialogBack;
        private Button dialogAction;
        private TMP_Text dialogActionLabel;
        private GameObject touchControls;
        private OnlineArenaJoystick joystick;
        private Button touchAttack;
        private bool touchAttackQueued;
        private bool isFocused = true;
        private bool isPaused;
        private bool confirmingLeave;
        private bool leaving;
        private string leaveError;

        private void Awake()
        {
            if (arenaCamera == null) arenaCamera = Camera.main;
            session = OnlineSession.Instance;
            BuildHud();
            FitViewport();
            RenderSnapshot();
        }

        private void Update()
        {
            FitViewport();
            RenderSnapshot();
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                Gamepad.current?.buttonEast.wasPressedThisFrame == true)
            {
                if (confirmingLeave) CancelLeave();
                else RequestLeave();
                return;
            }

            OnlineArenaState arena = session.State?.arena;
            bool canAct = arena?.status == "active" && arena.started && session.IsAuthenticated &&
                          session.LastContactAge < ReconnectThreshold && !confirmingLeave && !leaving;
            bool showTouch = MobileInputState.Enabled || Touchscreen.current != null;
            touchControls.SetActive(showTouch && canAct);
            if (!canAct || !isFocused || isPaused)
            {
                ClearInput();
                return;
            }

            Vector2 direction = ReadDirection();
            bool attack = touchAttackQueued || Keyboard.current?.jKey.wasPressedThisFrame == true ||
                          Keyboard.current?.spaceKey.wasPressedThisFrame == true ||
                          Mouse.current?.rightButton.wasPressedThisFrame == true ||
                          Gamepad.current?.buttonSouth.wasPressedThisFrame == true;
            touchAttackQueued = false;
            ArenaSkill skill = ReadSkill(arena);
            session.SetArenaInput(direction.x, direction.y, attack, skill);
        }

        private void OnApplicationFocus(bool focused)
        {
            isFocused = focused;
            if (!focused) ClearInput();
        }

        private void OnApplicationPause(bool paused)
        {
            isPaused = paused;
            if (paused) ClearInput();
        }

        private void OnDisable() => ClearInput();

        private void ClearInput()
        {
            touchAttackQueued = false;
            touchSkill = ArenaSkill.None;
            if (joystick != null) joystick.Release();
            if (session != null) session.ClearArenaInput();
        }

        private Vector2 ReadDirection()
        {
            Keyboard keyboard = Keyboard.current;
            Vector2 movement = Vector2.zero;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) movement.x--;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) movement.x++;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) movement.y--;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) movement.y++;
            }
            if (movement == Vector2.zero && Gamepad.current != null)
            {
                movement = Gamepad.current.leftStick.ReadValue();
                if (movement.sqrMagnitude < 0.04f) movement = Gamepad.current.dpad.ReadValue();
            }
            if (movement.sqrMagnitude < 0.04f && joystick != null) movement = joystick.Direction;
            return Vector2.ClampMagnitude(movement, 1f);
        }

        private void FitViewport()
        {
            var dimensions = new Vector2Int(Screen.width, Screen.height);
            Rect screenSafeArea = Screen.safeArea;
            if (dimensions.x <= 0 || dimensions.y <= 0 ||
                (dimensions == lastScreenSize && screenSafeArea == lastSafeArea)) return;

            lastScreenSize = dimensions;
            lastSafeArea = screenSafeArea;
            if (screenSafeArea.width <= 0 || screenSafeArea.height <= 0)
                screenSafeArea = new Rect(0, 0, dimensions.x, dimensions.y);
            safeArea.anchorMin = new Vector2(screenSafeArea.xMin / dimensions.x, screenSafeArea.yMin / dimensions.y);
            safeArea.anchorMax = new Vector2(screenSafeArea.xMax / dimensions.x, screenSafeArea.yMax / dimensions.y);
            if (arenaCamera != null && arenaCamera.orthographic)
            {
                arenaCamera.orthographicSize = Mathf.Max(FieldHalfHeightWithMargin,
                    FieldHalfWidthWithMargin / Mathf.Max(0.1f, arenaCamera.aspect));
            }
        }

        private void RenderSnapshot()
        {
            OnlineArenaState arena = session.State?.arena;
            float delta = Time.unscaledDeltaTime;
            localView.Render(arena?.you, delta);
            opponentView.Render(arena?.opponent, delta);

            bool finished = arena?.status == "finished";
            if (finished) confirmingLeave = false;
            RenderSkillHud(arena);
            touchAttack.interactable = arena?.status == "active" && arena.started;
            leaveButton.interactable = !leaving && !confirmingLeave && !finished;
            leaveButton.gameObject.SetActive(!finished);

            string status = arena?.manaCosts?.Length == 4 ? "Dùng kỹ năng và di chuyển để né đòn" :
                "Di chuyển để áp sát rồi tấn công";
            if (!session.IsAuthenticated) status = "Phiên đăng nhập đã kết thúc";
            else if (arena == null) status = string.IsNullOrEmpty(session.LastError)
                ? "Đang chờ dữ liệu trận đấu…" : session.LastError;
            else if (session.LastContactAge >= ReconnectThreshold) status = "Đang kết nối lại với máy chủ…";
            else if (finished) status = "";
            else if (!arena.started) status = "Đang chờ đối thủ vào đấu trường…";
            if (!string.IsNullOrEmpty(leaveError)) status = leaveError;
            if (leaving) status = "Đang về sảnh…";
            if (connectionLabel.text != status) connectionLabel.text = status;

            bool showDialog = confirmingLeave || finished;
            if (dialog.activeSelf != showDialog) dialog.SetActive(showDialog);
            if (!showDialog) return;

            dialogBack.gameObject.SetActive(!finished);
            dialogBack.interactable = !leaving;
            dialogAction.interactable = !leaving;
            ((RectTransform)dialogAction.transform).anchoredPosition = new Vector2(finished ? 116f : 205f, -145f);
            dialogActionLabel.text = leaving ? "Đang về sảnh…" : finished ? "Về sảnh" : "Rời trận";
            if (!finished)
            {
                dialogTitle.text = "Rời trận đấu?";
                dialogDetail.text = "Rời trận đang diễn ra sẽ bị xử thua.";
                return;
            }

            bool won = string.Equals(arena.winner, session.Username, StringComparison.Ordinal);
            dialogTitle.text = string.IsNullOrEmpty(arena.winner) ? "Trận đấu kết thúc" : won ? "Chiến thắng" : "Thất bại";
            dialogDetail.text = !string.IsNullOrEmpty(leaveError) ? leaveError : arena.reason switch
            {
                "disconnect" => "Kết thúc do người chơi mất kết nối.",
                "forfeit" => "Kết thúc do người chơi rời trận.",
                "knockout" => won ? "Bạn đã hạ đối thủ." : "Đối thủ đã hạ bạn.",
                _ => "Bạn có thể quay về sảnh."
            };
        }

        private void RequestLeave()
        {
            if (leaving || confirmingLeave) return;
            if (session.State?.arena?.status == "active")
            {
                confirmingLeave = true;
                ClearInput();
                RenderSnapshot();
                return;
            }
            Leave();
        }

        private void CancelLeave()
        {
            if (!confirmingLeave || leaving) return;
            confirmingLeave = false;
            RenderSnapshot();
        }

        private void Leave()
        {
            if (leaving) return;
            leaving = true;
            ClearInput();
            RenderSnapshot();
            session.LeaveArena(error =>
            {
                if (this == null || string.IsNullOrEmpty(error)) return;
                leaving = false;
                confirmingLeave = false;
                leaveError = error;
                RenderSnapshot();
            });
        }
    }
}
