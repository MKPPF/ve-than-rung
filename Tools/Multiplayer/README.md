# Máy chủ sảnh và đấu trường

## Chạy bằng Docker

Mở Docker Desktop ở chế độ Linux containers. Tại thư mục gốc dự án, chạy:

```powershell
docker compose -f compose.multiplayer.yaml up -d --build multiplayer
docker compose -f compose.multiplayer.yaml ps
```

Compose mặc định mở `http://127.0.0.1:8765` và kiểm tra `GET /health`. Để
hai điện thoại trong cùng mạng Wi-Fi truy cập máy chủ, đặt `MULTIPLAYER_BIND`
thành địa chỉ IPv4 Wi-Fi của máy chủ rồi chạy lại Compose, ví dụ:

```powershell
$env:MULTIPLAYER_BIND = '192.168.1.50'
docker compose -f compose.multiplayer.yaml up -d --build multiplayer
```

Nhập `http://192.168.1.50:8765` trong bản Android Development, thay IP ví dụ
bằng IP Wi-Fi của máy chủ. `MULTIPLAYER_PORT` có thể đổi cổng công bố khi cần.
Tài khoản SQLite được giữ trong volume `multiplayer-accounts` tại `/data`, kể cả
khi thay container. `docker compose -f compose.multiplayer.yaml down` dừng
dịch vụ và giữ volume.

## Chạy bằng Python

Chạy bằng Python 3.11 trở lên. Máy chủ dùng thư viện chuẩn và SQLite.

```powershell
python Tools/Multiplayer/server.py
```

Trong Unity Editor hoặc bản Development Build, hai bản game trên cùng một máy
dùng địa chỉ `http://127.0.0.1:8765` và đăng nhập bằng hai tài khoản khác nhau.
Có thể kiểm tra máy chủ qua `GET /health`.

Để hai máy trong cùng mạng LAN kết nối, chạy máy chủ trên một máy bằng lệnh sau.

```powershell
python Tools/Multiplayer/server.py --host 0.0.0.0 --port 8765
```

Trong bản Development Build, cả hai người dùng địa chỉ IP LAN của máy chủ và
cùng cổng, ví dụ `http://192.168.1.50:8765`. Tường lửa của máy chủ cần cho phép
TCP 8765 trên mạng nội bộ. Bản phát hành yêu cầu URL HTTPS. Để phục vụ qua
Internet, cấu hình HTTPS hợp lệ ở reverse proxy hoặc truyền `--certfile` và
`--keyfile` khi chạy trực tiếp bằng Python. Container phục vụ HTTP để reverse
proxy kết thúc TLS. Cho game kết nối URL HTTPS của proxy.

SQLite giữ danh sách tài khoản ở `Tools/Multiplayer/data/accounts.sqlite3`.
Có thể dùng `--db <đường-dẫn>` nếu chạy máy chủ như dịch vụ. Mỗi mật khẩu lưu
dưới dạng băm PBKDF2-HMAC-SHA256 với muối ngẫu nhiên riêng. Tài khoản dùng được
sau khi khởi động lại máy chủ. Người chơi đăng nhập lại sau khi khởi động lại.
Tin nhắn, lời mời và trận đang diễn ra được giữ trong bộ nhớ.

## Kiểm thử

```powershell
python -m unittest discover -s Tools/Multiplayer -v
```

Bộ kiểm thử tạo cơ sở dữ liệu tạm, mở kết nối HTTP độc lập cho các tài khoản và
kiểm tra đăng ký, đăng nhập lại, chat chung và chat riêng, từ chối thách đấu,
nhận lời, đấu đến hết HP, rời trận và mất kết nối.

## Giao tiếp với game

Các đường dẫn dưới đây dùng `POST` và JSON. Sau đăng nhập, game gửi `Authorization`
với giá trị `Bearer <token>`. Khi trả lỗi, máy chủ gửi mã HTTP tương ứng cùng
`code` và `error` tiếng Việt.

| Đường dẫn | Dữ liệu | Phản hồi |
| --- | --- | --- |
| `/v1/register`, `/v1/login` | `username`, `password` | `username`, `token` |
| `/v1/logout` | `{}` | `ok` |
| `/v1/state` | `inLobby`, `afterChat`, `includeDirect` tùy chọn | `players`, `chat`, `incoming`, `outgoing`, `arena`, `serverId`, `directChat` |
| `/v1/chat` | `text`, `target` tùy chọn | `ok` |
| `/v1/challenge` | `target` | `ok` |
| `/v1/respond` | `id`, `accept` | `ok` |
| `/v1/arena/input` | `dx`, `dy`, `attack` | `ok`, `arena` |
| `/v1/arena/leave` | `{}` | `ok` |

Tin nhắn không chỉ định `target` đi vào chat chung. Nếu chỉ định người chơi
đang trong sảnh, chỉ người gửi và người nhận có thể tải tin nhắn qua `/v1/state`
khi bật `includeDirect: true`. Tin riêng trả thêm `target` là tên người nhận.
Các bản cũ tiếp tục nhận chat chung. `serverId` định danh cùng một máy chủ qua
các địa chỉ kết nối khác nhau và được giữ cùng dữ liệu SQLite khi khởi động lại.
Cả hai kiểu tin nhắn lưu trong bộ nhớ phiên máy chủ.

`arena` chứa `id`, `status`, `started`, `winner`, `reason`, `you` và `opponent`. Mỗi đấu thủ
có `username`, `x`, `y`, `hp`, `maxHp`, `facingX`, `facingY` và `attackSeq`.
Máy chủ chờ yêu cầu điều khiển đầu tiên của cả hai người rồi cho bắt đầu trận.
Game gửi hướng và yêu cầu tấn công. Máy chủ tính vị trí, va chạm, sát thương và
kết quả trên cùng một mô phỏng. Hết trận, mỗi người có thể xem kết quả trong
đấu trường của mình trước khi quay lại sảnh.
