using TMPro;
using TopDownGame.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TopDownGame.UI
{
    /// <summary>Introduces a new campaign before the player commits the save and enters the waystation.</summary>
    internal static class CampaignPrologue
    {
        private static readonly (string Speaker, string Text)[] Pages =
        {
            ("TRẠM NGHỈ TÁN RỪNG",
                "Sáng hôm nhật thực, nước suối đục đen. Đoàn tuần đã quá giờ về. Lisa tìm thấy thẻ gỗ của người dẫn đường mắc bên bậc đá."),
            ("THỢ RÈN",
                "“Kiếm của cậu đây. Tìm họ ở Đầm Lầy Dịch Xanh trước. Gặp nước sâu thì men theo bờ, đừng cắt ngang đầm.”"),
            ("LISA",
                "“Mang ít thuốc theo. Thấy họ thì đánh dấu đường, tôi sẽ dẫn người tới đón. Tôi để đèn cạnh cổng chờ cậu về.”")
        };

        private const float ArtWidth = 946f;
        private const float ArtHeight = 396f;

        public static void Show(MenuDialog dialog, Texture2D waystation, Texture2D swamp,
            Sprite forgeKeeper, Sprite lisa, UnityAction begin)
        {
            int index = 0;
            RawImage art = null;
            Image portrait = null;
            TMP_Text speaker = null, story = null, count = null;
            Button next = null;

            void Refresh()
            {
                (speaker.text, story.text) = Pages[index];
                count.text = $"{index + 1} / {Pages.Length}";
                next.GetComponentInChildren<TMP_Text>().text = index == Pages.Length - 1
                    ? "VÀO TRẠM NGHỈ" : "TIẾP THEO";

                Texture2D picture = index == 2 ? swamp : waystation;
                art.texture = picture;
                art.enabled = picture != null;
                if (picture != null)
                {
                    float aspect = (float)picture.width / picture.height;
                    float zoom = index == 1 ? 1.72f : 1f;
                    float width = Mathf.Min(1f, ArtWidth / ArtHeight / aspect) / zoom;
                    float height = Mathf.Min(1f, aspect * ArtHeight / ArtWidth) / zoom;
                    float verticalFocus = index == 1 ? 0.76f : 0.60f;
                    art.uvRect = new Rect((1f - width) * 0.5f, (1f - height) * verticalFocus, width, height);
                    art.color = index == 0 ? FantasyEquipmentUI.Hex("D6D9CE") : FantasyEquipmentUI.Hex("A4A99C");
                    art.canvasRenderer.SetAlpha(0.3f);
                    art.CrossFadeAlpha(1f, 0.28f, true);
                }

                portrait.sprite = index == 1 ? forgeKeeper : index == 2 ? lisa : null;
                portrait.enabled = portrait.sprite != null;
                if (portrait.enabled)
                {
                    portrait.canvasRenderer.SetAlpha(0.3f);
                    portrait.CrossFadeAlpha(1f, 0.28f, true);
                }

                next.Select();
            }

            dialog.ShowContent("TÀN TÍCH NHẬT THỰC", frame =>
            {
                Transform panel = FantasyEquipmentUI.Frame(frame, "PrologueIllustration", 53, 109,
                    ArtWidth + 8f, ArtHeight + 8f, MainMenuArtwork.DeepGreen);
                art = FantasyEquipmentUI.Rect(panel, "PrologueArt", 4, 4, ArtWidth, ArtHeight)
                    .gameObject.AddComponent<RawImage>();
                art.raycastTarget = false;
                portrait = FantasyEquipmentUI.Icon(panel, "ProloguePortrait", null,
                    555, 17, 352, 374);

                speaker = FantasyEquipmentUI.Text(frame, "PrologueSpeaker", "", 55, 541, 770, 38,
                    23, FantasyEquipmentUI.Gold);
                count = FantasyEquipmentUI.Text(frame, "ProloguePage", "", 860, 541, 145, 38,
                    20, FantasyEquipmentUI.Muted, TextAlignmentOptions.MidlineRight);
                story = FantasyEquipmentUI.Text(frame, "PrologueStory", "", 55, 590, 950, 115,
                    29, FantasyEquipmentUI.TextColor, TextAlignmentOptions.TopLeft);

                next = FantasyEquipmentUI.Button(frame, "NextPrologue", "", 545, 750, 460, 60, () =>
                {
                    if (!frame.gameObject.activeInHierarchy || GameplayState.IsBlockedByOther(dialog)) return;
                    if (index == Pages.Length - 1)
                    {
                        dialog.Dismiss();
                        return;
                    }

                    index++;
                    Refresh();
                }, true);
                MainMenuArtwork.SetEmphasis(next, true);
            }, "BỎ QUA TRUYỆN", hasConfirmation: true, onDismiss: begin);

            if (next != null) Refresh();
        }
    }
}
