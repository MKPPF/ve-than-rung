# Sao lưu tiến trình trên Adafruit IO

Từ màn hình chính của Vệ Thần Rừng, người chơi có thể gửi bản lưu lên một feed
Adafruit IO hoặc khôi phục bản đã gửi. Tiến trình bao gồm cấp, vàng, trang bị,
kỹ năng và vùng đã mở. Game dùng bản lưu trên thiết bị để chơi và tự lưu theo luồng
bình thường. Người chơi chủ động chọn thời điểm sao lưu hoặc khôi phục qua mạng.

## Chuẩn bị và chạy

1. Mở terminal ở thư mục dự án. Cài Docker có Compose và Node.js 24 để dùng lệnh
   chuẩn bị feed bên dưới.
2. Chép `.env.example` thành `.env` nếu chưa có cấu hình. Điền tên tài khoản
   `ADAFRUIT_IO_USER` và khóa `ADAFRUIT_IO_KEY` từ [Adafruit IO](https://io.adafruit.com/).
   Giữ `CLOUD_STORAGE=adafruit`. Đặt `CLOUD_SAVE_TOKEN` bằng kết quả của lệnh tạo
   mã ở dưới. Chỉ nhập khóa Adafruit trong `.env` phía dịch vụ. Unity dùng riêng
   mã `CLOUD_SAVE_TOKEN`. Cả hai cấu hình đều nằm ngoài Git.
3. Chạy lệnh chuẩn bị feed. Nếu feed chưa có, lệnh tạo feed riêng tư và tắt lịch
   sử. Nếu feed đã có, lệnh kiểm tra cấu hình. Chọn một feed riêng cho dự án.
4. Build và chạy Docker Compose.

```powershell
node -e "console.log(require('node:crypto').randomBytes(32).toString('hex'))"
node --env-file=.env CloudSave/prepare-adafruit.mjs
docker compose up --build --wait
docker compose ps
Invoke-RestMethod http://127.0.0.1:8080/healthz
```

`/healthz` báo tiến trình dịch vụ đang chạy và chế độ lưu đã được chọn. Gửi và
nhận bản sao ở bước dưới mới xác nhận dữ liệu qua Adafruit IO. Feed cần **Private**
và **Feed History OFF** để chứa bản lưu đầy đủ. Xem
[tài liệu HTTP của Adafruit IO](https://io.adafruit.com/api/docs/).

## Trình diễn trong Unity

1. Mở MainMenu và chạy game trong Editor. Chọn **Chơi mới** nếu dùng máy trình diễn
   chưa có tiến trình. Trong game, chọn **Về màn hình chính** để tạo bản lưu mới nhất.
2. Chọn **Đám mây**, nhập `http://127.0.0.1:8080` và mã `CLOUD_SAVE_TOKEN`.
   Chọn **Sao lưu lên máy chủ**. Nếu feed đã có bản sao khác, xem cấp và vàng rồi
   xác nhận **Thay bản sao**. Trạng thái thành công sẽ hiện tên **Adafruit IO**.
3. Mở feed trên trang Adafruit IO để đối chiếu thời điểm và dữ liệu. Lưu thêm
   tiến trình trên máy, quay lại **Đám mây**, chọn **Kiểm tra bản sao** và kiểm tra
   cấp, vàng, giờ lưu hiện trên màn hình. Chọn **Khôi phục về máy** rồi **Tiếp tục**.
   Bản lưu hợp lệ trước khi khôi phục được giữ trong bản dự phòng của game.

`HTTP` trên loopback dành cho Editor và development build. Khi dùng bản phát
hành hoặc truy cập từ máy khác, đặt dịch vụ sau reverse proxy HTTPS và dùng URL
HTTPS đó trong Unity. Mỗi dịch vụ quản lý một feed và một bản lưu. Chạy một
instance ghi trên mỗi feed để kiểm tra phiên bản trước khi thay bản sao.

## Kiểm thử với dữ liệu cục bộ

Chế độ `file` chạy cùng API với một Docker volume. Chọn cổng riêng để giữ dịch
vụ trình diễn ở cổng mặc định. Khi làm xong, xoá biến môi trường của phiên terminal
để cấu hình Adafruit IO từ `.env` có hiệu lực lần sau.

```powershell
node --test CloudSave/server.test.mjs
$env:CLOUD_STORAGE = 'file'
$env:CLOUD_SAVE_PORT = '18080'
$env:CLOUD_SAVE_TOKEN = node -e "process.stdout.write(require('node:crypto').randomBytes(32).toString('hex'))"
docker compose -p ve-than-rung-cloud-smoke up --build --wait
Invoke-RestMethod http://127.0.0.1:18080/healthz
$env:CLOUD_TEST_ENDPOINT = 'http://127.0.0.1:18080'
$env:CLOUD_TEST_TOKEN = $env:CLOUD_SAVE_TOKEN
# Chạy test Unity từ terminal này.
docker compose -p ve-than-rung-cloud-smoke down
Remove-Item Env:CLOUD_STORAGE, Env:CLOUD_SAVE_PORT, Env:CLOUD_SAVE_TOKEN
Remove-Item Env:CLOUD_TEST_ENDPOINT, Env:CLOUD_TEST_TOKEN
```

Test EditMode `CloudSaveClientTests` kiểm tra HTTP trực tiếp. Test PlayMode
`CloudMenuUploadsAndRestoresWhenTestServiceIsConfigured` kiểm tra thao tác trong menu.
Cả hai dùng `CLOUD_TEST_ENDPOINT` và `CLOUD_TEST_TOKEN`. Chạy test với container ở chế độ
`file` hoặc feed dành riêng cho test. Test tự tải lên và khôi phục tiến trình mẫu.
