using TMPro;
using TopDownGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TopDownGame.UI
{
    /// <summary>Opens the webcam only on request and previews it without taking focus away from the game.</summary>
    public sealed class GestureCameraPanel : MonoBehaviour
    {
        private MenuDialog dialog;
        private GestureCameraSession session;
        private GestureCameraPreview preview;
        private TMP_Text status, toggleLabel, permissionLabel, sourceLabel, hudLabel;
        private Button sourceButton;
        private bool askingConsent;

        public static void Show(MenuDialog dialog, GestureCameraSession session)
        {
            if (session == null || dialog.IsOpen) return;
            session.RefreshCameras();
            dialog.ShowContent("ĐIỀU KHIỂN TAY", frame =>
            {
                var panel = frame.gameObject.AddComponent<GestureCameraPanel>();
                panel.dialog = dialog;
                panel.session = session;
                panel.Build(frame);
            });
        }

        private void Build(Transform frame)
        {
            const int left = 54, right = 645, rightWidth = 356;
            preview = GestureCameraPreview.Create(frame, left, 124, 552, 330);
            status = FantasyEquipmentUI.Text(frame, "CameraStatus", "", left, 468, 552, 76, 23, MainMenuArtwork.Sage,
                TextAlignmentOptions.TopLeft);
            sourceLabel = FantasyEquipmentUI.Text(frame, "CameraName", "", left, 550, 380, 42, 22,
                MainMenuArtwork.Parchment);
            sourceLabel.textWrappingMode = TextWrappingModes.NoWrap;
            sourceButton = FantasyEquipmentUI.Button(frame, "CameraSource", "ĐỔI CAMERA",
                445, 551, 161, 41, SelectCamera);
            toggleLabel = MainMenuArtwork.Action(frame, "CameraPower", "", MainMenuArtwork.Icon.Hand,
                left, 614, 247, 62, ToggleCamera, primary: true, compact: true).GetComponentInChildren<TMP_Text>();
            permissionLabel = MainMenuArtwork.Action(frame, "CameraPermissions", "", MainMenuArtwork.Icon.Settings,
                315, 614, 291, 62, OpenCameraPermissions, compact: true).GetComponentInChildren<TMP_Text>();

            FantasyEquipmentUI.Text(frame, "MoveTitle", "DI CHUYỂN", right, 130, rightWidth, 42, 25, MainMenuArtwork.Parchment);
            FantasyEquipmentUI.Text(frame, "MoveHint",
                "Đưa tay di chuyển lên trước. Chỉ ngón trỏ theo hướng muốn đi, hoặc xòe và dịch tay.",
                right, 182, rightWidth, 124, 23, null, TextAlignmentOptions.TopLeft);
            FantasyEquipmentUI.Line(frame, right, 323, rightWidth);
            FantasyEquipmentUI.Text(frame, "CastTitle", "DÙNG KỸ NĂNG", right, 342, rightWidth, 42, 25, MainMenuArtwork.Parchment);
            FantasyEquipmentUI.Text(frame, "CastHint", "Giữ dấu bằng tay còn lại.", right, 388, rightWidth, 38, 23);
            FantasyEquipmentUI.Text(frame, "CastKeys", "Q   Nắm tay\nE   Chữ V\nR   Ngón cái\nF   Xòe tay",
                right, 438, rightWidth, 148, 24, MainMenuArtwork.Sage, TextAlignmentOptions.TopLeft);
            hudLabel = FantasyEquipmentUI.Button(frame, "CameraHudPreview", "", right, 614, rightWidth, 62, ToggleHud)
                .GetComponentInChildren<TMP_Text>();
            Refresh();
        }

        private bool OwnsInput => isActiveAndEnabled && dialog.IsOpen && !GameplayState.IsBlockedByOther(dialog);

        private void SelectCamera()
        {
            if (!OwnsInput) return;
            session.SelectNextCamera();
            Refresh();
        }

        private void ToggleCamera()
        {
            if (!OwnsInput) return;
            if (session.IsRunning) session.StopCamera();
            else if (askingConsent)
            {
                askingConsent = false;
                session.AllowAndStartCamera();
            }
            else if (session.HasCameraConsent) session.StartCamera();
            else askingConsent = true;
            Refresh();
        }

        private void OpenCameraPermissions()
        {
            if (!OwnsInput) return;
            if (askingConsent)
            {
                askingConsent = false;
                Refresh();
                return;
            }
            session.OpenCameraPrivacySettings();
        }

        private void ToggleHud()
        {
            if (!OwnsInput) return;
            session.SetShowInGame(!session.ShowInGame);
            Refresh();
        }

        private void Update() => Refresh();

        private void Refresh()
        {
            preview.Show(session.Preview);
            SetText(status, askingConsent
                ? "Cho phép game dùng camera để nhận cử chỉ tay? Hình ảnh được xử lý ngay trên máy."
                : session.StatusText);
            SetText(sourceLabel, "Nguồn: " + session.CameraName);
            sourceButton.gameObject.SetActive(session.CameraCount > 1);
            SetText(toggleLabel, askingConsent ? "CHO PHÉP" : session.IsRunning ? "TẮT CAMERA" : "BẬT CAMERA");
            SetText(permissionLabel, askingConsent ? "ĐỂ SAU" : "CÀI ĐẶT QUYỀN");
            SetText(hudLabel, session.ShowInGame ? "HÌNH KHI CHƠI: BẬT" : "HÌNH KHI CHƠI: TẮT");
            sourceButton.interactable = !session.IsRunning && !askingConsent;
        }

        private static void SetText(TMP_Text label, string value)
        {
            if (label.text != value) label.text = value;
        }
    }

    internal sealed class GestureCameraPreview
    {
        private readonly RawImage picture;
        private readonly AspectRatioFitter fit;
        private readonly GameObject placeholder;

        internal GameObject Root { get; }

        private GestureCameraPreview(Transform parent, float x, float y, float width, float height)
        {
            var frame = FantasyEquipmentUI.Frame(parent, "CameraPreview", x, y, width, height, MainMenuArtwork.DeepGreen);
            Root = frame.gameObject;
            var viewport = FantasyEquipmentUI.Box(frame, "Viewfinder", 8, 8, width - 16, height - 16,
                FantasyEquipmentUI.Hex("081711"));
            var center = FantasyEquipmentUI.Rect(viewport.transform, "CameraPlaceholder", 0, 0, 76, 76);
            center.anchorMin = center.anchorMax = center.pivot = new Vector2(0.5f, 0.5f);
            MainMenuArtwork.AddIcon(center, MainMenuArtwork.Icon.Camera, 0, 0, 76, MainMenuArtwork.Sage);
            placeholder = center.gameObject;
            picture = new GameObject("LiveImage", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            picture.transform.SetParent(viewport.transform, false);
            picture.raycastTarget = false;
            fit = picture.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9f;
            picture.enabled = false;
        }

        internal static GestureCameraPreview Create(Transform parent, float x, float y, float width, float height) =>
            new GestureCameraPreview(parent, x, y, width, height);

        internal void Show(Texture texture)
        {
            picture.texture = texture;
            picture.enabled = texture != null;
            placeholder.SetActive(texture == null);
            if (texture != null) fit.aspectRatio = (float)texture.width / texture.height;
        }
    }
}
