# Cài và thử bản Android màn hình ngang

## Bản chơi trực tuyến qua Wi-Fi

APK LAN nằm ở `Builds/Android-LAN/TanTichNhatThuc-Android-LAN.apk` sau khi xuất
với `-LanDevelopment`. Bản 5.3.0 hiển thị số phiên bản ở menu chính. Từ menu,
chọn **Đăng nhập / Tạo tài khoản online**, nhập địa chỉ máy chủ, tên và mật khẩu,
rồi chọn **Tạo tài khoản** hoặc **Đăng nhập**. Trong lúc khám phá, vào
**Tạm dừng** → **Lưu và mở tài khoản online** để lưu lượt chơi và mở sảnh.
Hai thiết bị dùng cùng một máy chủ và hai tài khoản riêng.
[Cách gặp nhau ngay trong Trạm nghỉ](ONLINE_PLAY.md#gặp-nhau-trong-trạm-nghỉ-tán-rừng)
[Kịch bản demo Android–Windows](DEMO-ANDROID-WINDOWS.md) · [Cách chạy máy chủ, nhập IP và thách đấu](ONLINE_PLAY.md)

## Bản cài thử

- APK 5.2.1 (`versionCode 3`) nằm ở `Releases/TanTichNhatThuc-5.2.1-Android.apk`.
  Tệp có 322.560.336 byte và đi kèm tệp SHA-256.
- Android 8.0 trở lên (API 26), target API 36, hỗ trợ ARM64 và ARMv7.
- Mã gói `com.topdowngame.eclipse.trial`. Chữ ký debug v2 đã được xác minh và
  trùng chứng thư của APK thử trước đó.
- Giao diện xoay ngang trái hoặc phải với các nút điều khiển cảm ứng.

Build ngày 08/12/2026 có 0 lỗi, 350 cảnh báo theo Unity BuildReport. Đã kiểm tra
mã gói, phiên bản, kiến trúc, quyền Internet, chữ ký và căn chỉnh trang 16 KB.
SHA-256 của APK:

```text
3d9f56d473238eaa72cd3543f484aa4184a2d285459804697ae78a2f7f1ea92d
```

Gửi file APK sang điện thoại bằng USB, Drive hoặc ứng dụng gửi file. Mở APK từ
ứng dụng quản lý tệp, cho phép ứng dụng đó cài app từ nguồn này khi Android yêu
cầu, rồi chọn Cài đặt. Các lần cập nhật giữ nguyên package và chữ ký sẽ giữ save.
Gỡ ứng dụng hoặc xóa dữ liệu ứng dụng sẽ xóa save trên điện thoại.

## Điều khiển

- Cần trái: di chuyển; nhấc tay để dừng.
- Giữ ĐÁNH: đánh thường, tự chọn quái gần.
- NÉ: né theo hướng cần; đứng yên dùng hướng nhìn cuối.
- Bốn ô bên phải: dùng kỹ năng đã trang bị; hiện hồi chiêu và thiếu mana.
- TƯƠNG TÁC: đến gần NPC, cửa, rương hoặc vật nhặt rồi chạm nút.
- Các nút phía trên: túi đồ, kỹ năng, tiềm năng, nâng đồ và tạm dừng.
- Bản đồ nhỏ ở góc trên bên phải. Cụm kỹ năng và đánh nằm phía dưới.
- Ở Trạm nghỉ, chạm **Đổi nhân vật**, chọn chân dung để xem trước rồi dùng nút
  xác nhận để đổi anh hùng.
- TỰ ĐÁNH / TỰ NHẶT: bật/tắt độc lập. Kỹ năng trên mobile do người chơi chạm dùng.
- Rời game: TẠM DỪNG → LƯU VÀ VỀ MÀN HÌNH CHÍNH. App cũng ghi tiến trình khi
  chuyển ra nền.

## Tự xuất lại

1. Unity `6000.5.6f1`, Android Build Support, OpenJDK/SDK và NDK r27c.
2. Khi thay builder, chạy `Top Down Game > Build Complete Automated` hai lần,
   rồi `Top Down Game > Validate Project Automated`.
3. Chạy EditMode và PlayMode tests.
4. Chạy script PowerShell từ thư mục dự án.

   ```powershell
   & ./Tools/Build-Android.ps1 -UnityPath 'C:/duong-dan/Editor/Unity.exe'
   ```

   Script tạo bản sao tạm có đường dẫn ASCII, liên kết SDK/JDK/NDK/Gradle rồi
   chạy builder hai lần và validator trước khi xuất APK. Có thể truyền
   `-NdkPath` tới thư mục NDK r27c (`27.2.12479018`) nếu NDK cài riêng.
   `-ExportDirectory` nhận đường dẫn ASCII tới thư mục mới. Cache xuất tạm
   được giữ để chẩn đoán.
5. Theo dõi `Logs/AndroidBuildStatus.txt`. Kết quả `Succeeded` xác nhận build
   đã xuất APK mới.

## Nghiệm thu Android 5.2.2

APK LAN cài thành công trên điện thoại thật. Có 28 bài EditMode và 47 bài
PlayMode đạt. Một bài webcam được bỏ qua vì cần bật riêng. Bài bố cục chạy lại
sau khi rút ngắn nhãn **Nâng đồ** và đạt trên cả ba tỷ lệ màn hình ngang, ở sảnh
và Map01. [Ảnh sảnh](../Assets/Screenshots/Android_Lobby_2400x1080_Verified.png) · [Ảnh Map01](../Assets/Screenshots/Android_Map01_2400x1080_Verified.png)

Form tài khoản thu gọn vừa vùng còn trống khi bàn phím mở. Nút hoàn tất của
bàn phím giữ nguyên form. Tạo tài khoản từ nút **Tạo tài khoản** đã đưa tài
khoản thử vào sảnh Docker. [Form khi mở bàn phím](../Assets/Screenshots/Android522_BanPhimTaiKhoan.png) · [Sảnh sau khi tạo tài khoản](../Assets/Screenshots/Android522_TaoTaiKhoanThanhCong.png)

Windows và Android đã nhắn riêng hai chiều, vào cùng đấu trường, di chuyển và
đồng bộ HP qua USB tới Docker. [Chi tiết nghiệm thu online](ONLINE_PLAY.md#kiểm-thử)

APK 5.2.2 có mã phiên bản 4, 425.100.192 byte, hỗ trợ ARM64 và ARMv7. Đã xác
minh quyền Internet, chữ ký APK v2 và căn chỉnh 16 KB. Tệp SHA-256 nằm cạnh APK.
