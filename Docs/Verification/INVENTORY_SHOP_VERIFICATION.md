# Hành trang và lò rèn — 05/09/2026

## Đã triển khai

- Hành trang ba cột có viền phân khu, trạng thái đang dùng, bộ lọc và thanh cuộn.
- Lò rèn có thẻ đồ với icon/chỉ số tách cột, giá/ưu đãi, sức mạnh chênh lệch,
  trạng thái sở hữu/đang dùng/thiếu vàng và thanh cuộn catalog.
- Khung thiết kế 1920×1080 thu vừa canvas theo tỉ lệ, không cắt nút ở 4:3 hoặc 16:10.
- Chỉ số và điểm sức mạnh tính cả cường hóa; chỉ số âm hiển thị đỏ.
- Hành trang/lò rèn dùng GameplayState để tạm dừng và khóa combat/skill/interaction.
- Esc không mở Pause cùng frame đóng modal; khôi phục trạng thái movement trước khi mở.
- Không thu tiền mua khi thiếu GameProgressManager; không đổi ưu đãi trả phí khi sở hữu hết.
- Giữ nguyên catalog, item id, schema save, scene và builder. Không cần rebuild content
  vì tất cả thay đổi giao diện này được dựng bởi runtime code hiện có.

## Xác minh

- EditMode: **44/44 đạt**, lần cuối job `c2412d057619498689e56d3b8c7c85b6`.
- PlayMode: **50/50 đạt**, lần cuối job `ac6beb304d2346afb860f032ea7bb102`.
- Validator: `ValidateProject(true)` trả `IsValid=true`, không có lỗi.
- Không có lỗi biên dịch C# được phát hiện sau refresh.
- Test mới kiểm tra mua giảm giá, không thu tiền lần hai, equip/unequip, modal
  độc quyền, Esc/Pause, disable cleanup và bảo toàn trạng thái movement.
- Test mới dùng save test riêng và khôi phục trạng thái manager dùng chung.
  Một lỗi cleanup trong fixture mới đã được sửa trước lần chạy 50/50 cuối cùng.
- Render runtime bằng camera của fixture, đã xem ảnh tại 1920×1080, 1280×800,
  1024×768 trong `Assets/Screenshots/HanhTrang_*_Verified.png` và
  `Assets/Screenshots/CuaHang_*_Verified.png`.
- Báo cáo PlayMode gốc: `Logs/InventoryShop_FullPlayMode.xml`.
- Bản sao code trước sửa: `Backups/InventoryShop_20260905/`.

## Giới hạn còn lại

- Chưa kiểm tra thủ công thao tác bàn phím/chuột xuyên suốt một lượt chơi thực tế;
  fixture gọi nút/UI API và render trong Unity Test Runner.
- Khung 4:3 giữ đủ nội dung nhưng chữ nhỏ hơn; chưa có tùy chọn cỡ chữ accessibility.
- Chưa thiết kế lại Storage, Settings, Tutorial hoặc toàn bộ HUD. U5 vẫn đang làm.
- Builder không thay đổi nên không chạy lại hai lần; validator kiểm tra content hiện có.
- Console có cảnh báo kết nối MCP khi tải lại domain và importer TMP fallback
  trong quá trình chạy lần đầu; đây không phải lỗi biên dịch giao diện.

## Linh Thể nguyên tố — 09/12/2026

- Linh Thể là ô trang bị ngoại hình riêng. Cửa hàng bán năm hệ Lửa, Băng,
  Sét, Mộc, Hư Không với giá gốc 320–480 vàng. Ô trang bị và bộ lọc
  Phụ kiện trong Hành trang cho phép đổi, tháo hoặc cất vào rương.
- Danh mục do Build Complete MVP sinh. Bản lưu giữ ID món đang đeo, cùng
  cơ chế lưu sở hữu và trang bị của lò rèn.
- Dùng ImageGen tích hợp tạo `Assets/Art/Generated/EquipmentIcons/ElementalSpiritAtlas.png`.
  Lời nhắc yêu cầu năm lõi phép 2D tách biệt trên nền alpha, theo bảng
  3 × 2. Nét chính là ngọn lửa vàng cam, tinh thể xanh lạnh, tia chớp vàng,
  mầm xanh cuốn lá và xoáy tím có đốm sao. Builder cắt hình cho thẻ đồ.

### Hiệu ứng bao quanh toàn thân

- Hai dải sáng nghiêng giao nhau và quét từ ngang chân lên trên vai. Mỗi
  dải chia tại điểm đổi chiều sâu để lướt sau lưng rồi đi qua phía trước
  nhân vật. Dải sáng có lõi màu rõ, mép mờ và đuôi thu nhỏ dần.
- Lửa có lưỡi lửa cuộn lên và dải đuôi lúc nở lúc thu. Băng có vệt lạnh
  lấp lánh, mảnh băng có mặt sáng tối và bông tuyết. Sét gấp khúc, rẽ nhánh
  vàng tím và lóe theo nhịp. Mộc có đường uốn như dây leo, lá có gân và
  hoa vàng. Hư Không có dải tím chuyển sắc, trăng lưỡi liềm quay và bụi sao.
- Bài PlayMode kiểm tra đầu dải đi qua hai bên, xuống ngang chân, lên ngang
  vai, và có đoạn nằm trước và sau nhân vật trong cùng một khung hình.
  Kiểm tra đổi đúng hạt chính và hình điểm nhấn của từng hệ, lưu khi tải lại
  Sảnh và tắt hiệu ứng khi tháo đồ.
- Validate Project đạt. EditMode có 110 bài đạt và 1 bài tích hợp đám mây
  bỏ qua vì chưa cấu hình dịch vụ kiểm thử. Cả 12 bài PlayMode trọng tâm đạt,
  gồm bài ghi hình đủ năm hệ.
- PlayMode toàn dự án có 224 bài đạt, 1 bài bỏ qua và 4 bài lỗi. Cả bốn lỗi
  trùng với lần chạy trước, khi dòng hướng dẫn điều khiển của HUD vượt khung
  trong các bài render HUD, Vệ Thần Rừng và Map03.
- So sánh trên nền đá sáng bằng camera chạy trong Sảnh. Video 3,5 giây ghép
  cùng tỉ lệ để thấy quỹ đạo và kiểu hạt của mỗi hệ. Ảnh góc nhìn bình thường
  giữ nguyên kích thước nhân vật trên màn hình và cắt phần giữa khung hình.
  Trong lượt quay, tạm ẩn lữ khách để dễ quan sát nhân vật đeo Linh Thể.
  [Video năm hệ](../../Assets/Screenshots/LinhThe_NamNguyenTo.mp4)
  · [Ảnh năm hệ](../../Assets/Screenshots/LinhThe_NamNguyenTo.png)
  · [Góc nhìn bình thường](../../Assets/Screenshots/LinhThe_NamNguyenTo_TrongSanh.png)
  · [Lò Rèn](../../Assets/Screenshots/LinhThe_LoRen.png).

### Luồng sáng bốc lên

- Lớp hạt mới đi từ gần chân, tách dần sang hai bên rồi tan trên đầu.
  Hạt sáng lóe ngắn ở các độ cao khác nhau. Vệt sáng trắng chạy dọc theo
  mép dải quỹ đạo, cùng với các hạt đặc trưng của từng nguyên tố.
- Bài kiểm thử trang bị theo dõi một hạt trong suốt nhiều nhịp sáng, kiểm
  tra hạt hiện từ dưới eo đến trên vai. Kiểm tra hiệu ứng xuất hiện khi
  tải lại Sảnh và biến mất khi tháo Linh Thể.
- Cả 12 bài PlayMode trọng tâm đạt. Cảnh quay kiểm tra điểm thấp, cao và
  lớp trước/sau của cả năm hệ. Đoạn nhân vật chạy giữ góc nhìn mặc định
  trong Sảnh để đối chiếu độ rõ khi chơi.
  [Video năm hệ và cảnh di chuyển](../../Assets/Screenshots/LinhThe_AnhSangBocLen.mp4)
  · [Ảnh năm hệ](../../Assets/Screenshots/LinhThe_AnhSangBocLen.png)
  · [Ảnh góc nhìn chơi thường](../../Assets/Screenshots/LinhThe_DiChuyen.png).
- Validate Project đạt. EditMode có 110 bài đạt và 1 bài tích hợp đám mây
  bỏ qua vì dịch vụ kiểm thử chưa được cấu hình.
