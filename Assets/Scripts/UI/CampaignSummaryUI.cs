using TMPro;
using TopDownGame.Core;
using TopDownGame.Save;
using UnityEngine;

namespace TopDownGame.UI
{
    /// <summary>Celebrates a completed campaign after the final gate returns the player safely to the Lobby.</summary>
    [DisallowMultipleComponent]
    public sealed class CampaignSummaryUI : MonoBehaviour
    {
        public const string FinalMap = "RiftMap01";

        private MenuDialog dialog;
        private bool pending;
        public bool IsOpen => dialog != null && dialog.IsOpen;

        internal void ShowOnArrival() => pending = true;

        private void Update()
        {
            if (!pending || GameplayState.IsInputBlocked) return;
            GameProgressManager progress = GameProgressManager.Instance;
            if (progress == null || !progress.CampaignCompleted) return;

            pending = false;
            if (dialog == null) dialog = gameObject.AddComponent<MenuDialog>();
            dialog.ShowContent("HOÀN THÀNH HÀNH TRÌNH", frame =>
            {
                FantasyEquipmentUI.Text(frame, "Victory", "VỆ THẦN RỪNG ĐÃ BỊ ĐÁNH BẠI", 55, 148, 950, 64,
                    31, FantasyEquipmentUI.Gold, TextAlignmentOptions.Center);
                FantasyEquipmentUI.Text(frame, "Epilogue",
                    "Bạn đã vượt qua Tàn Tích Nhật Thực và trở về Trạm nghỉ Tán Rừng.",
                    80, 257, 900, 110, 27, FantasyEquipmentUI.TextColor, TextAlignmentOptions.Center);
                string results = $"Cấp {progress.PlayerLevel}   •   {progress.Gold:N0} vàng   •   {progress.HunterEssence:N0} tinh hoa";
                FantasyEquipmentUI.Text(frame, "Progress", results, 55, 420, 950, 75,
                    28, FantasyEquipmentUI.TextColor, TextAlignmentOptions.Center);
                FantasyEquipmentUI.Text(frame, "Save", "Tiến trình đã được lưu.", 55, 563, 950, 52,
                    23, FantasyEquipmentUI.Muted, TextAlignmentOptions.Center);
            }, "TIẾP TỤC Ở TRẠM NGHỈ");
        }
    }
}
