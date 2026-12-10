# Nhạc hành động và âm thanh ra chiêu

[Nghe nhanh nhạc sáu vùng](../../Assets/Screenshots/Nhac_HanhDongVeThanRung.mp3) · [Nguồn âm thanh và giấy phép](../../Tools/GameAudio/README.md)

Nhạc menu dùng dàn dây mở đầu. Trạm nghỉ có koto và shakuhachi, rừng vào nhịp
dây gõ vĩ, còn Khe Nứt dùng dàn dây, kèn và timpani. Gió nền ở sảnh và rừng
pha nhẹ dưới nhạc. Boss và hang giữ bản nhạc dành cho hai khu này.

- Cầu lửa có tiếng lúc phóng và tiếng riêng khi chạm. Băng phát trên nhịp lao
  và lần chạm đầu. Sét phát ở nhịp đánh xuống. Thiên thạch có tiếng lao xuống
  khi xuất hiện dấu báo và một tiếng nện khi cụm đá chạm đất.
- Hồi máu, khiên và xung hư không dùng tiếng riêng. Đòn đá, dậm vó, nỏ và các
  nhịp vung của ba anh hùng bám vào hoạt động trong game.
- Kiếm xoay có tiếng vung và một tiếng trúng mỗi nhịp. Tiếng nỏ ở lúc bắn,
  tiếng cắm ở điểm va chạm. Quái phát tiếng gọi cung hoặc phép ở pha ra đòn.
- Bản thu nỏ/cung và vũ khí của Still North Media, hiệu ứng phép của JC Sounds,
  cùng các nguồn bổ sung đều có tên tác giả và giấy phép trong gói.

## Kiểm tra

- Unity builder hai lượt và Validator đạt. Đối chiếu 51 cue, gồm hai cue kiếm
  xoay, với 55 clip. Giải mã và kiểm tra điểm nối của 9 loop.
- EditMode đạt 107/107. PlayMode tập trung đạt 26/26, gồm thử đổi nhạc theo
  vùng, cầu lửa, thiên thạch, cung thủ, va chạm tên, kiếm xoay và bộ chiêu anh hùng.
- Hình trong clip lấy từ test PlayMode. Âm thanh ghép theo thời điểm các cue
  của test, với mẫu clip chuyển đúng về 48 kHz. [Clip kiếm xoay](../../Assets/Screenshots/KiemXoay_AmThanhDungNhip.mp4)
- Windows x64 dựng thành công. ZIP có đủ 55 clip đã được Unity đóng gói và tệp ghi công. Mở bản chơi và đo có tín hiệu nhạc menu từ tiến trình Windows. Tệp `Releases/VeThanRung-Windows-x64-AmThanhChienDau.zip` đã kiểm tra CRC và SHA-256.
