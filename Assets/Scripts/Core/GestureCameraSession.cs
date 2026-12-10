using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace TopDownGame.Core
{
    /// <summary>Owns the local webcam worker and delivers its preview to the current Unity scene.</summary>
    [RequireComponent(typeof(GestureInputReceiver))]
    public sealed class GestureCameraSession : MonoBehaviour
    {
        private const int CameraUnavailable = 20;
        private const int WindowsCameraPermissionDenied = 21;
        private const int MaximumPreviewBytes = 48 * 1024;
        private const float StartupTimeout = 60f;
        private const float PreviewTimeout = 15f;
        private GestureInputReceiver receiver;
        private Process worker;
        private UdpClient previewSocket;
        private byte[] previewSession;
        private Texture2D previewTexture;
        private float startTime;
        private float lastPreviewTime = float.NegativeInfinity;
        private bool showInGame = true;
        private WebCamDevice[] cameras = Array.Empty<WebCamDevice>();
        private int cameraIndex;
        private string error;

        public static bool IsSupported => Application.platform == RuntimePlatform.WindowsEditor ||
            Application.platform == RuntimePlatform.WindowsPlayer;
        public bool IsRunning => worker != null;
        public bool HasError => error != null;
        public bool HasCameraConsent { get; private set; }
        public bool ShowInGame => showInGame;
        public int CameraCount => cameras.Length;
        public string CameraName => cameras.Length == 0 ? "Camera mặc định" : cameras[cameraIndex].name;
        public Texture Preview => Time.realtimeSinceStartup - lastPreviewTime < 1.25f ? previewTexture : null;
        public string StatusText
        {
            get
            {
                if (error != null) return error;
                if (!IsRunning) return "Camera đang tắt.";
                if (Preview == null) return "Đang mở camera và nạp model…";
                if (!receiver.HasRecentPacket) return "Đang chờ lệnh từ bộ nhận diện.";
                return "Đã kết nối camera.";
            }
        }

        private void Awake() => receiver = GetComponent<GestureInputReceiver>();

        public void SetShowInGame(bool value) => showInGame = value;

        public void RefreshCameras()
        {
            if (!IsSupported || IsRunning) return;
            string previous = cameras.Length > 0 ? cameras[cameraIndex].name : null;
            cameras = WebCamTexture.devices;
            int match = Array.FindIndex(cameras, camera => camera.name == previous);
            cameraIndex = Mathf.Max(0, match);
        }

        public void SelectNextCamera()
        {
            if (IsRunning || cameras.Length < 2) return;
            cameraIndex = (cameraIndex + 1) % cameras.Length;
            error = null;
        }

        public void OpenCameraPrivacySettings()
        {
            if (!IsSupported) return;
            try
            {
                using var settings = Process.Start(new ProcessStartInfo("ms-settings:privacy-webcam")
                {
                    UseShellExecute = true
                });
            }
            catch (Exception exception) when (exception is Win32Exception || exception is InvalidOperationException)
            {
                error = "Mở Cài đặt Windows, chọn Quyền riêng tư và bảo mật, rồi chọn Camera.";
            }
        }

        public void AllowAndStartCamera()
        {
            HasCameraConsent = true;
            StartCamera();
        }

        public void StartCamera()
        {
            if (!IsSupported || !isActiveAndEnabled || IsRunning) return;
            if (!HasCameraConsent)
            {
                error = "Mở bảng Điều khiển tay để cho phép game dùng camera.";
                return;
            }
            RefreshCameras();
            error = null;
            string playerRoot = Directory.GetParent(Application.dataPath).FullName;
            string folder = Application.isEditor
                ? Path.Combine(playerRoot, "Tools", "HandGestures")
                : Path.Combine(playerRoot, "HandGestures");
            string python = Application.isEditor
                ? Path.Combine(folder, ".venv", "Scripts", "python.exe")
                : Path.Combine(folder, "Runtime", "python.exe");
            if (!File.Exists(python) || !File.Exists(Path.Combine(folder, "run_pipeline.py")) ||
                !File.Exists(Path.Combine(folder, "models", "gesture_mlp.npz")) ||
                !File.Exists(Path.Combine(folder, "models", "hand_landmarker.task")))
            {
                error = Application.isEditor
                    ? "Thiếu bộ nhận diện hoặc model trong thư mục dự án."
                    : "Thiếu bộ nhận diện. Hãy giải nén đầy đủ thư mục game rồi thử lại.";
                return;
            }

            string session = Guid.NewGuid().ToString("N");
            receiver.SetControlEnabled(true, session);
            if (!receiver.ControlEnabled)
            {
                error = receiver.StatusText;
                return;
            }

            try
            {
                previewSocket = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
                previewSocket.Client.Blocking = false;
                int previewPort = ((IPEndPoint)previewSocket.Client.LocalEndPoint).Port;
                previewSession = Encoding.ASCII.GetBytes(session);
                worker = Process.Start(new ProcessStartInfo
                {
                    FileName = python,
                    WorkingDirectory = folder,
                    Arguments = $"-B -u run_pipeline.py play --camera {cameraIndex} --port {receiver.Port} " +
                        $"--preview-port {previewPort} --session {session}",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true
                });
                if (worker == null) throw new InvalidOperationException();
                startTime = Time.realtimeSinceStartup;
            }
            catch (Exception exception) when (exception is Win32Exception || exception is InvalidOperationException || exception is SocketException)
            {
                Fail("Không khởi động được bộ nhận diện tay. Kiểm tra thư mục game rồi thử lại.");
            }
        }

        public void StopCamera()
        {
            CloseWorker();
            receiver.SetControlEnabled(false);
            error = null;
        }

        private void Update()
        {
            if (worker == null) return;
            if (!receiver.ControlEnabled || worker.HasExited)
            {
                Fail(!receiver.ControlEnabled ? receiver.StatusText : worker.ExitCode switch
                {
                    WindowsCameraPermissionDenied => "Chưa có quyền camera. Mở Cài đặt quyền, cho phép ứng dụng máy tính dùng camera rồi thử lại.",
                    CameraUnavailable => "Không mở được webcam. Đóng ứng dụng khác đang dùng camera hoặc kiểm tra Cài đặt quyền.",
                    _ => "Bộ nhận diện đã dừng. Hãy thử bật lại camera."
                });
                return;
            }
            ReadPreview();
            bool waitingForFirstFrame = float.IsNegativeInfinity(lastPreviewTime);
            float lastFrameOrStart = waitingForFirstFrame ? startTime : lastPreviewTime;
            if (Time.realtimeSinceStartup - lastFrameOrStart > (waitingForFirstFrame ? StartupTimeout : PreviewTimeout))
                Fail("Camera không gửi hình. Kiểm tra kết nối rồi bật lại.");
        }

        private void ReadPreview()
        {
            byte[] latest = null;
            try
            {
                var endpoint = new IPEndPoint(IPAddress.Loopback, 0);
                // Bound work during a slow frame and only decode the newest image.
                for (int i = 0; i < 8 && previewSocket.Available > 0; i++)
                {
                    byte[] packet = previewSocket.Receive(ref endpoint);
                    if (packet.Length <= previewSession.Length || packet.Length > MaximumPreviewBytes) continue;
                    if (packet.AsSpan(0, previewSession.Length).SequenceEqual(previewSession)) latest = packet;
                }
            }
            catch (SocketException)
            {
                return;
            }
            if (latest == null) return;
            if (previewTexture == null) previewTexture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (previewTexture.LoadImage(latest.AsSpan(previewSession.Length).ToArray()))
                lastPreviewTime = Time.realtimeSinceStartup;
        }

        private void Fail(string message)
        {
            StopCamera();
            error = message;
        }

        private void CloseWorker()
        {
            if (worker != null)
            {
                // Closing the pipe also stops the real interpreter behind a Windows venv redirector.
                try { worker.StandardInput.Close(); }
                catch (Exception exception) when (exception is IOException || exception is InvalidOperationException) { }
                worker.Dispose();
                worker = null;
            }
            previewSocket?.Close();
            previewSocket = null;
            previewSession = null;
            if (previewTexture != null) Destroy(previewTexture);
            previewTexture = null;
            lastPreviewTime = float.NegativeInfinity;
        }

        private void OnDisable()
        {
            if (IsRunning) StopCamera();
        }
    }
}
