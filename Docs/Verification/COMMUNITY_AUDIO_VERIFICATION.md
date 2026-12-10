# Thay nhạc và hiệu ứng bằng thư viện CC0

## Nghe thử

- [Phối thử 38 giây](../../Assets/Screenshots/NgheThu_NhacVaHieuUng.mp3) theo thứ tự menu, trạm nghỉ, rừng và boss. Bản phối có tiếng chim, bước chân, kiếm, nỏ, nhặt vàng, mở rương và lên cấp.
- [Trích đoạn đủ sáu bản nhạc](../../Assets/Screenshots/NhacNen_ThuVienMienPhi.ogg) theo thứ tự menu, trạm nghỉ, rừng, boss, hang và Khe Nứt.

## Âm thanh trong game

- Sáu bản nhạc dài khoảng 84–278 giây, với harp và sáo ở sảnh, đàn dây và sáo trong rừng, và tiết tấu dồn hơn ở khu vực boss.
- Ba lớp âm nền dùng tiếng chim thu ngoài trời, tiếng nước nhỏ trong hang và tiếng gió trầm ở Khe Nứt.
- Thay 32 hiệu ứng, gồm hai tiếng của kiếm xoay vốn được builder sinh riêng.
- Giảm âm lượng của các cue thường lặp như bước chân, UI, tiếng quái và nhặt vàng. Các cue này dùng tối đa một hoặc hai nguồn phát đồng thời. Nhạc và môi trường chuyển dần trong khoảng hai giây.

[Nguồn tải, tác giả và giấy phép CC0](../../Tools/GameAudio/README.md)

## Kiểm tra

- Giải mã đủ 9 tệp OGG và 32 tệp WAV. Cả 41 tệp có tín hiệu và mức đỉnh dưới 0 dBFS. Kiểm tra các điểm nối của chín loop sau khi mã hóa.
- Unity 6000.5.6f1 chạy builder hai lượt rồi validator báo đạt. Đối chiếu 37 cue do Unity sinh với GUID của đủ 41 clip.
- EditMode đạt 106/107. Ca kết nối Unity với dịch vụ sao lưu cục bộ hết thời gian chờ. Dịch vụ trả phản hồi health và 3/3 bài Node của dịch vụ đạt.
- PlayMode tập trung đạt 9/9, gồm tám bài kiểm tra bộ phát và đổi vùng qua các scene thật, cùng bài kiếm xoay phát cue đúng nhịp. [Ảnh từ PlayMode](../../Assets/Screenshots/AmThanh_KiemXoay.png).
- Bản Windows x64 dựng thành công, báo cáo build có đủ 41 clip và ZIP có credits. Đã mở bản chơi và đo thấy tín hiệu nhạc menu từ phiên âm thanh Windows của đúng tiến trình. Tệp phát hành thử nằm ở `Releases/VeThanRung-Windows-x64-NhacMoi.zip`.
