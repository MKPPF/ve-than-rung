# Đối chiếu mức sẵn sàng phát hành

Đối chiếu bản rà soát của nhánh cũ với worktree Vệ Thần Rừng đang dùng ngày 10/12/2026.

| Hạng mục | Hiện trạng |
| --- | --- |
| Scene, nhân vật và âm thanh | Build Settings có 9 scene, gồm 6 vùng chiến dịch và đấu trường PvP. Có 4 anh hùng đang hỗ trợ. Koalaoke và Mỵ Châu là lựa chọn cũ được chuyển về Chiến Binh Rừng khi tải. Đã kiểm tra 49 AudioCue và 53 tham chiếu clip; tất cả đều có đích hợp lệ. |
| Vitals chiến dịch | Chỉ số cơ bản 100 HP, 100 mana và hồi 8 mana/giây. Bản lưu từ chế độ thử nghiệm được chuyển đổi một lần và bản gốc được lưu dự phòng. Chế độ demo vitals cần cờ `-topDownDemoVitals` trên Editor/Development và dùng không gian bản lưu riêng. |
| Mở khóa anh hùng | Hành trình mới mặc định bắt đầu với Chiến Binh Rừng. Ba anh hùng còn lại mở theo các mốc sẵn có. Bản lưu cũ giữ quyền dùng anh hùng hợp lệ đã chọn. Kiểm tra wiring chọn anh hùng trong validator. |
| Kết chiến dịch | Hạ Vệ Thần Rừng và dùng cổng cuối ở Tàn Tích Nhật Thực. Màn tổng kết mở sau khi nhân vật về Trạm nghỉ, ghi dấu hoàn thành vào bản lưu và chỉ mở tự động lần đầu. |
| Pooling | DamagePopup tái sử dụng theo scene và loại prefab. Prefab được sinh hiện để trống tham chiếu popup. Pool đạn/VFX nhân vật và đo hiệu năng vẫn thuộc T1. |
| File tạm | Đưa ba scene Test Runner và một scene khôi phục cùng metadata ra khỏi thư mục Assets, giữ bản sao trong Backups. |

## Phần còn mở

- **T2**. Cần lượt chơi đo thời gian hạ quái/boss, lượng XP và vàng theo thời gian, độ khó và tài nguyên để chỉnh các bản đồ. Khoảng cấp đề nghị của Hang Pha Lê thấp hơn khoảng của Lãnh Địa Vệ Thần đứng trước nó.
- **T3**. Cần xuất lại Windows/Android từ mã nguồn đợt này và chơi xuyên chiến dịch với chỉ số cơ bản. Cần xác minh đổi độ phân giải/toàn màn hình trên Windows, tải lại bản lưu và chế độ webcam hai tay trên thiết bị thật. Tên sản phẩm, công ty và icon của bản Windows còn chờ xử lý với đường nâng cấp giúp tìm lại PlayerPrefs cũ.
- **G2 và G1**. Player đã có độc, địch đã có làm chậm. Còn thiếu status dùng chung và cấu hình kháng boss. Động tác né đang dùng lại khung có sẵn, cần bộ sprite né riêng.
- **C1–C3 và P1–P3**. Hang Băng, Ice Queen, Necromancer, nhiệm vụ, thành tựu và bộ Mythic vẫn nằm trên lộ trình. Rarity còn suy ra từ giá. Việc chuẩn hóa cần giữ độ hiếm của vật phẩm hiện hữu khi đọc lại save.

Minh chứng Android, Docker, Adafruit IO và mô hình cử chỉ nằm trong
[hồ sơ bản đồ án](SUBMISSION_VERIFICATION.md). Bản demo hiện dùng Unity 2D và
mô hình cử chỉ theo phạm vi của báo cáo học phần.
