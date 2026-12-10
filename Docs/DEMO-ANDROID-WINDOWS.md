# Trình diễn Vệ Thần Rừng trên Android và Windows

Gói `Builds/Demo-Android-Windows` gồm hai bản chơi 5.3.1, máy chủ sảnh Docker và hướng dẫn này. Khi gửi gói, gửi cả thư mục để giữ đủ các tệp Windows và máy chủ. Nếu chỉ gửi bản điện thoại, gửi tệp `Android/TanTichNhatThuc-Android-LAN.apk`.

## Khởi động

1. Trên PC, mở Docker Desktop và mở PowerShell trong thư mục demo. Chạy:

   ```powershell
   docker compose -f compose.multiplayer.yaml up -d --build --wait
   docker compose -f compose.multiplayer.yaml ps
   ```

2. Chạy `Windows/VeThanRung.exe`. Chọn **Chơi trực tuyến** và nhập `http://127.0.0.1:18765` nếu đang chơi trên máy chạy Docker.
3. Cài APK trên Android 8.0 trở lên. Trong game, chọn **Đăng nhập / Tạo tài khoản online** hoặc **Chơi trực tuyến**. Dùng một trong hai cách kết nối bên dưới.

### Kết nối qua USB

Cắm điện thoại, bật USB debugging và chạy lệnh sau. Nếu `adb` chưa có trong PATH, truyền `-AdbPath` với đường dẫn tới `adb.exe` trong Android SDK.

```powershell
./Tools/Multiplayer/Connect-AndroidUsb.ps1
```

Android nhập `http://127.0.0.1:8765`. Mã máy chủ do script hiển thị phải trùng với mã trong sảnh của cả hai bản.

### Kết nối qua Wi‑Fi

Cho hai thiết bị vào cùng mạng nội bộ. Nếu chưa xuất cổng Docker ra Wi‑Fi, thay IP dưới đây bằng IPv4 Wi‑Fi của PC, rồi chạy Compose lại.

```powershell
$env:MULTIPLAYER_BIND = '192.168.1.2'
$env:MULTIPLAYER_PORT = '8766'
docker compose -f compose.multiplayer.yaml up -d --build --wait
```

Trên điện thoại, mở `http://192.168.1.2:8766/health` với IP và cổng đã chọn. Khi thấy `ok` cùng mã máy chủ, nhập `http://192.168.1.2:8766` vào game. Nếu điện thoại ở mạng khách hoặc mạng con khác, đường kết nối này có thể bị chặn. Dùng USB để trình diễn nếu địa chỉ `/health` chưa mở được.

## Các bước trình diễn

1. Tạo hai tài khoản khác nhau và so mã máy chủ ở góc sảnh.
2. Vào **Trạm nghỉ Tán Rừng** trên cả hai máy và đóng bảng sảnh. Di chuyển một nhân vật để quan sát từ máy kia. Nhấp hoặc chạm nhân vật để mở **Nhắn riêng**, rồi gửi thử một tin từ mỗi máy.
3. Android gửi **Thách đấu**. Windows bấm **Chấp nhận**. Hai bản mở đấu trường riêng. Dùng cần ảo trên Android hoặc WASD trên Windows để di chuyển. Thử Cầu Lửa, Lướt Băng, Hồi Phục và Hộ Thuẫn bằng Q/E/R/F hoặc các ô cảm ứng. Cuối lượt chọn **Rời trận** để quay lại.
4. Trong phần chơi đơn, vào **Chơi mới** để xem bốn anh hùng. Ở Trạm nghỉ có **Đổi nhân vật**, cửa hàng Lisa, lò rèn, vòng quay và thú cưỡi. Trong bản đồ, **Tạm dừng → Lưu và mở tài khoản online** đưa người chơi trở lại sảnh trực tuyến.

Docker cần tiếp tục chạy trong lúc chơi online theo cấu hình demo. Tài khoản của máy chủ sảnh nằm trong volume `multiplayer-accounts`.
