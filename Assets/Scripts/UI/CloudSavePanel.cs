using System;
using System.Collections;
using System.Globalization;
using System.Text;
using TMPro;
using TopDownGame.Core;
using TopDownGame.Save;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace TopDownGame.UI
{
    /// <summary>Lets the player preview a remote save before replacing progress on either device.</summary>
    public sealed class CloudSavePanel : MonoBehaviour
    {
        private const string EndpointKey = "TopDownGame.CloudSave.Endpoint";
        private const string DefaultEndpoint = "http://127.0.0.1:8080";

        private TMP_InputField endpoint;
        private TMP_InputField token;
        private TMP_Text status;
        private Button upload;
        private Button download;
        private Button confirm;
        private Action confirmation;
        private Action refreshed;
        private UnityWebRequest activeRequest;

        public void Open(MenuDialog dialog, Action refreshProgress)
        {
            if (dialog.IsOpen) return;
            refreshed = refreshProgress;
            dialog.ShowContent("TIẾN TRÌNH ĐÁM MÂY", frame =>
            {
                FantasyEquipmentUI.Text(frame, "EndpointLabel", "Địa chỉ dịch vụ", 55, 126, 950, 34, 25);
                endpoint = Field(frame, "CloudEndpoint", "https://may-chu-cua-ban", 170, 512, false);
                endpoint.text = PlayerPrefs.GetString(GamePreferences.Key(EndpointKey), DefaultEndpoint);
                FantasyEquipmentUI.Text(frame, "TokenLabel", "Mã truy cập dịch vụ", 55, 256, 950, 34, 25);
                token = Field(frame, "CloudToken", "Nhập mã CLOUD_SAVE_TOKEN", 300, 64, true);

                upload = FantasyEquipmentUI.Button(frame, "UploadCloudSave", "SAO LƯU LÊN MÁY CHỦ",
                    55, 406, 460, 62, () => BeginTransfer(true), true);
                download = FantasyEquipmentUI.Button(frame, "DownloadCloudSave", "KIỂM TRA BẢN SAO",
                    545, 406, 460, 62, () => BeginTransfer(false));
                status = FantasyEquipmentUI.Text(frame, "CloudStatus", "Xem cấp độ và vàng trước khi khôi phục.",
                    55, 500, 950, 120, 24);
                confirm = FantasyEquipmentUI.Button(frame, "ConfirmCloudSave", "XÁC NHẬN",
                    295, 646, 470, 62, Confirm, true);
                confirm.gameObject.SetActive(false);
            }, onClose: Close);
        }

        private static TMP_InputField Field(Transform parent, string name, string hint, float y, int limit, bool secret)
        {
            Image background = FantasyEquipmentUI.Box(parent, name, 55, y, 950, 60, FantasyEquipmentUI.Edge);
            background.raycastTarget = true;
            RectTransform viewport = FantasyEquipmentUI.Rect(background.transform, "Viewport", 12, 6, 926, 48);
            viewport.gameObject.AddComponent<RectMask2D>();
            TMP_Text text = FantasyEquipmentUI.Text(viewport, "Value", "", 0, 0, 926, 48, 24,
                FantasyEquipmentUI.TextColor, TextAlignmentOptions.MidlineLeft);
            TMP_Text placeholder = FantasyEquipmentUI.Text(viewport, "Placeholder", hint, 0, 0, 926, 48, 24,
                FantasyEquipmentUI.Muted, TextAlignmentOptions.MidlineLeft);

            var field = background.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = background;
            field.textViewport = viewport;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.characterLimit = limit;
            field.contentType = secret ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
            text.richText = false;
            return field;
        }

        private void BeginTransfer(bool sending)
        {
            if (activeRequest != null) return;
            SetConfirmation(null);
            if (!CloudSaveClient.TryCreate(endpoint.text, token.text, out CloudSaveClient client))
            {
                status.text = "Kiểm tra địa chỉ HTTPS và mã truy cập gồm 64 ký tự. Bản phát triển có thể dùng HTTP trên máy này.";
                return;
            }
            GameProgressManager progress = GameProgressManager.Instance;
            if (progress == null)
            {
                status.text = "Chưa mở được dữ liệu tiến trình.";
                return;
            }
            string local = progress.LocalSaveRevision;
            if (sending && !ProgressSnapshot.TryDeserialize(local, out _))
            {
                status.text = "Máy này chưa có bản lưu hợp lệ để sao lưu.";
                return;
            }
            if (sending && Encoding.UTF8.GetByteCount(local) > CloudSaveClient.MaxSaveBytes)
            {
                status.text = "Bản lưu vượt quá dung lượng hỗ trợ.";
                return;
            }
            PlayerPrefs.SetString(GamePreferences.Key(EndpointKey), endpoint.text.Trim());
            PlayerPrefs.Save();
            StartCoroutine(Preview(client, progress, local, sending));
        }

        private IEnumerator Preview(CloudSaveClient client, GameProgressManager progress, string local, bool sending)
        {
            SetBusy(true);
            status.text = "Đang kiểm tra bản sao trên máy chủ…";
            using (var request = client.Download())
            {
                activeRequest = request;
                yield return request.SendWebRequest();
                activeRequest = null;
                SetBusy(false);
                if (request.responseCode == 404)
                {
                    if (sending) yield return Send(client, progress, local, null);
                    else status.text = "Máy chủ chưa có bản sao tiến trình.";
                    yield break;
                }
                if (!CloudSaveClient.TryRead(request, out CloudSaveClient.Record remote, out ProgressSnapshot preview))
                {
                    status.text = ErrorMessage(request);
                    yield break;
                }

                status.text = "Bản sao trên " + remote.StorageLabel + "  •  Cấp " + preview.playerLevel + "  •  " +
                    preview.gold.ToString("N0") + " vàng\n" +
                    DateTimeOffset.Parse(remote.savedAtUtc, CultureInfo.InvariantCulture).ToLocalTime().ToString("g");
                if (string.Equals(local, remote.snapshot, StringComparison.Ordinal))
                {
                    status.text += "\nBản trên máy này trùng với bản trên máy chủ.";
                    yield break;
                }

                if (sending)
                {
                    status.text += "\nXác nhận để thay bản sao trên máy chủ bằng tiến trình ở máy này.";
                    SetConfirmation(() => StartCoroutine(Send(client, progress, local, remote)), "THAY BẢN SAO");
                }
                else
                {
                    status.text += "\nXác nhận để dùng bản sao này trên máy hiện tại.";
                    SetConfirmation(() => Restore(progress, local, remote.snapshot), "KHÔI PHỤC VỀ MÁY");
                }
            }
        }

        private IEnumerator Send(CloudSaveClient client, GameProgressManager progress, string local, CloudSaveClient.Record remote)
        {
            if (progress == null || !string.Equals(progress.LocalSaveRevision, local, StringComparison.Ordinal))
            {
                status.text = "Tiến trình trên máy đã thay đổi. Hãy kiểm tra lại trước khi sao lưu.";
                yield break;
            }

            SetBusy(true);
            status.text = "Đang gửi bản sao…";
            using (var request = client.Upload(local, remote))
            {
                activeRequest = request;
                yield return request.SendWebRequest();
                activeRequest = null;
                SetBusy(false);
                status.text = CloudSaveClient.TryRead(request, out CloudSaveClient.Record uploaded, out _)
                    ? "Đã lưu tiến trình lên " + uploaded.StorageLabel + "."
                    : ErrorMessage(request);
            }
        }

        private void Restore(GameProgressManager progress, string expectedLocal, string snapshot)
        {
            if (progress != null && progress.TryRestoreCloudSave(snapshot, expectedLocal))
            {
                refreshed?.Invoke();
                status.text = "Đã khôi phục tiến trình. Đóng bảng và chọn Tiếp tục.";
                return;
            }
            status.text = "Tiến trình trên máy đã thay đổi hoặc bản sao không hợp lệ. Hãy kiểm tra lại.";
        }

        private static string ErrorMessage(UnityWebRequest request) => request.responseCode switch
        {
            401 => "Mã truy cập dịch vụ không hợp lệ.",
            412 => "Bản sao trên máy chủ đã đổi. Hãy kiểm tra lại trước khi gửi.",
            413 => "Bản lưu vượt quá dung lượng hỗ trợ.",
            502 => "Dịch vụ lưu trữ chưa phản hồi. Hãy kiểm tra cấu hình máy chủ.",
            _ => request.result == UnityWebRequest.Result.ConnectionError
                ? "Chưa kết nối được với dịch vụ. Hãy kiểm tra địa chỉ."
                : "Dịch vụ trả về bản sao không đọc được."
        };

        private void Confirm()
        {
            Action pending = confirmation;
            SetConfirmation(null);
            pending?.Invoke();
        }

        private void SetConfirmation(Action action, string label = "")
        {
            confirmation = action;
            confirm.gameObject.SetActive(action != null);
            if (action != null) confirm.GetComponentInChildren<TMP_Text>().text = label;
        }

        private void SetBusy(bool busy)
        {
            endpoint.interactable = !busy;
            token.interactable = !busy;
            upload.interactable = !busy;
            download.interactable = !busy;
        }

        private void Close()
        {
            activeRequest?.Abort();
            activeRequest?.Dispose();
            activeRequest = null;
            StopAllCoroutines();
            confirmation = null;
            refreshed = null;
            if (token != null) token.SetTextWithoutNotify("");
        }
    }
}
