# Chơi trực tuyến

1. Trên Android, chọn **Đăng nhập / Tạo tài khoản online** ở menu chính hoặc
   **Tài khoản online** ở Trạm nghỉ. Trong bản đồ đang chơi, chọn **Tạm dừng** →
   **Lưu và mở tài khoản online**. Trên Windows, chọn **Chơi trực tuyến** ở menu
   chính hoặc **Trực tuyến** ở Trạm nghỉ.
2. Mỗi người đăng nhập một tài khoản khác nhau. Cả hai cùng mở sảnh từ menu chính hoặc Trạm nghỉ. So khớp **mã máy chủ** trong sảnh. Hai địa chỉ USB và Windows có thể khác cổng nhưng cùng mã.
3. Dùng **Chat chung** để trò chuyện với sảnh. Ở danh sách người chơi, chọn **Nhắn riêng** hoặc **Thách đấu** cạnh tên. Tin nhắn riêng xuất hiện cho hai người trong cuộc trò chuyện. Trên điện thoại, khung chat thu gọn theo bàn phím để giữ ô nhập và nút **Gửi** trong tầm nhìn.
4. Khi người nhận bấm **Chấp nhận**, cả hai được đưa vào một đấu trường riêng. Trận bắt đầu sau khi cả hai tải xong. Mỗi người có cùng lượng HP, tốc độ và sát thương.
5. Di chuyển bằng WASD, phím mũi tên hoặc cần ảo. Đánh bằng J, Space, chuột phải hoặc nút **Đánh**. Chọn **Rời đấu trường** để về nơi đã mở sảnh trực tuyến.

### Kỹ năng đấu trường

Khi cả hai dùng bản 5.3.1 và máy chủ Docker đã cập nhật, đấu trường cấp cùng
bốn kỹ năng cho hai bên. Trên Windows dùng Q/E/R/F. Trên Android dùng bốn ô
kỹ năng bên phải. Cầu Lửa và Lướt Băng đi theo hướng nhân vật đang nhìn.

| Phím | Kỹ năng | Mana | Hồi chiêu |
| --- | --- | ---: | ---: |
| Q | Cầu Lửa. Bắn cầu lửa có thể né bằng di chuyển. | 18 | 3 giây |
| E | Lướt Băng. Lướt nhanh và gây sát thương nếu đối thủ ở trên đường lướt. | 24 | 5 giây |
| R | Hồi Phục. Hồi tối đa 22 HP đã mất. | 28 | 9 giây |
| F | Hộ Thuẫn. Giảm một nửa sát thương trong 2 giây. | 22 | 7 giây |

Mỗi người có 100 mana và hồi 8 mana mỗi giây. Máy chủ tính hồi chiêu, va
chạm, sát thương, hồi HP và khiên. Trận có bản cũ vẫn chơi được bằng đánh thường.

## Gặp nhau trong Trạm nghỉ Tán Rừng

Đăng nhập trên hai bản 5.3.0 trở lên bằng hai tài khoản cùng máy chủ. Sau khi đăng nhập
từ menu chính, đóng bảng sảnh rồi chọn **Tiếp tục** nếu lượt chơi đang ở Trạm nghỉ.
Nếu đăng nhập ngay trong Trạm nghỉ, chỉ cần đóng bảng sảnh. Khi cả hai cùng ở bản
đồ Trạm nghỉ, mỗi máy thấy nhân vật, tên tài khoản và hướng di chuyển của người kia.
Nhấp hoặc chạm lên nhân vật để mở cuộc trò chuyện riêng. Dùng nút **Thách đấu**
cạnh tên trong bảng sảnh để gửi lời mời vào đấu trường.

Máy chủ Docker cần được dựng lại với `--build` sau khi cập nhật. Hiện diện nhân
vật áp dụng ở Trạm nghỉ. Các vùng săn quái vẫn dùng tiến trình phiêu lưu riêng.

[Kịch bản và thư mục demo Android–Windows](DEMO-ANDROID-WINDOWS.md)

Trận PvP sử dụng nhân vật và chỉ số riêng. Vị trí, HP, mana và kết quả trận do máy chủ tính.

## Chơi LAN khi Docker Desktop tắt

Trên PC, chạy máy chủ trực tiếp bằng Python 3.11 trở lên. Thay IP trong ví dụ
bằng IPv4 Wi-Fi của PC. Để cửa sổ máy chủ mở trong khi chơi.

```powershell
python Tools/Multiplayer/server.py --host 192.168.1.50 --port 8765
```

Trên Windows và Android, cùng nhập `http://192.168.1.50:8765` trong **Chơi trực tuyến**.
Máy tính vẫn cần bật để điện thoại kết nối. Kiểm tra đường truyền từ điện thoại
bằng `http://192.168.1.50:8765/health` trước khi đăng nhập.

Python lưu tài khoản trong `Tools/Multiplayer/data/accounts.sqlite3`. Tài khoản
đã tạo bằng Docker nằm trong SQLite của volume Docker. Để mang tài khoản cũ sang,
xuất bản sao SQLite vào một tệp riêng rồi trỏ Python vào tệp đó bằng `--db`.

Khi trình diễn đồ án, dùng Compose ở mục kế tiếp để chứng minh Docker chạy dịch
vụ sảnh. Mục IO cloud trình diễn bằng dịch vụ sao lưu và đối chiếu bản lưu trên
Adafruit IO. [Hướng dẫn IO cloud](CLOUD_SAVE.md)

## Máy chủ Docker và bản Android

Mở Docker Desktop, rồi chạy lệnh sau tại thư mục dự án.

```powershell
docker compose -f compose.multiplayer.yaml up -d --build --wait
```

Máy chủ chạy trong container; tài khoản lưu trong volume `multiplayer-accounts`.
Windows hoặc Unity Editor trên máy chạy Docker dùng `http://127.0.0.1:18765`.
Bản Windows LAN xuất bằng **Top Down Game > Windows > Build Online LAN Client**. Bản này cho phép nhập địa chỉ HTTP trong mạng riêng và tắt kết nối Profiler của Unity.

Để thử với **điện thoại và máy tính cùng Wi-Fi**, cài APK LAN Development và
đặt `MULTIPLAYER_BIND` thành IP Wi-Fi của máy chạy Docker. Ví dụ này dùng cổng
8766 để tránh trùng cổng 8765 với máy chủ Python chạy trực tiếp.

```powershell
$env:MULTIPLAYER_BIND = '192.168.1.2'  # Thay bằng IP Wi-Fi của máy chạy Docker
$env:MULTIPLAYER_PORT = '8766'
docker compose -f compose.multiplayer.yaml up -d --build --wait
```

Trên điện thoại, mở `http://192.168.1.2:8766/health` bằng trình duyệt để kiểm
tra đường truyền. Khi thấy `ok` và mã máy chủ, mở **Đăng nhập / Tạo tài khoản online**
và nhập `http://192.168.1.2:8766`. Máy tính chạy Docker có thể tiếp tục dùng
`http://127.0.0.1:18765` với một tài khoản khác. Nếu trình duyệt điện thoại không mở được,
kiểm tra hai thiết bị ở cùng mạng nội bộ và cổng TCP đã chọn được phép trong LAN.

Nếu điện thoại không cùng Wi-Fi, có thể thử qua USB. Bật USB debugging rồi
chạy `./Tools/Multiplayer/Connect-AndroidUsb.ps1`. Script thiết lập lại đường
USB và xác nhận hai thiết bị thấy cùng mã máy chủ. Cổng 18765 trên máy tính
chỉ mở cho máy tính và trỏ vào cùng container. Điện thoại nhập
`http://127.0.0.1:8765`, Windows nhập `http://127.0.0.1:18765`. Chạy lại
script nếu rút cáp hoặc ADB khởi động lại. Có thể truyền `-AdbPath` để chọn
`adb.exe` trong Android SDK của Unity.

Xuất APK LAN từ thư mục dự án.

```powershell
& ./Tools/Build-Android.ps1 -LanDevelopment -UnityPath 'C:/duong-dan/Editor/Unity.exe'
```

Bản phát hành kết nối qua HTTPS. Khi cho người chơi ở mạng khác kết nối, đặt
máy chủ sau HTTPS reverse proxy với tên miền và chứng chỉ tin cậy rồi nhập
cùng URL HTTPS trên các thiết bị. Xem [cấu hình máy chủ, lưu tài khoản và API](../Tools/Multiplayer/README.md).

Sao lưu tiến trình qua Adafruit IO là dịch vụ riêng trong `compose.yaml`. Khi
trình diễn phần IO cloud, dùng cấu hình hiện có. [Hướng dẫn Adafruit IO](CLOUD_SAVE.md)

## Kiểm thử

### Kỹ năng đấu trường trên 5.3.1

Hai bài PlayMode chạy với Docker, 11 bài EditMode về địa chỉ máy chủ và chín bài
HTTP đã đạt. PlayMode xác nhận phím Q, nút cảm ứng Hộ Thuẫn, mana, hồi chiêu,
khiên hiển thị cho đối thủ và Cầu Lửa biến mất sau khi va chạm hoặc hết tầm.
[Ảnh kiểm thử đấu trường](../Assets/Screenshots/DauTruong531_KyNang_PlayMode.png)

APK 5.3.1 đã cài trên điện thoại thật và vào sảnh Docker qua Wi-Fi. Trong trận
với đối thủ thử nghiệm, chạm Cầu Lửa làm đối thủ từ 100 xuống 73 HP. Cả hai đầu
kết nối nhận cùng kết quả và quả cầu biến mất sau va chạm. Hồi Phục tăng 22 HP,
Hộ Thuẫn giảm đòn Cầu Lửa từ 27 xuống 13 sát thương và Lướt Băng đổi vị trí
nhân vật theo hướng nhìn.
[Cầu Lửa trên điện thoại](../Assets/Screenshots/DauTruong531_KyNang_Android.png) · [Sau va chạm](../Assets/Screenshots/DauTruong531_CauLuaTrung_Android.png)

### Trạm nghỉ dùng chung trên 5.3.0

Android thật và bản Windows cùng hiện nhân vật có tên tài khoản tại Trạm nghỉ
khi bảng chat đã đóng. Di chuyển bằng cần ảo trên Android hiện trên Windows.
Chạm bảng tên người chơi Windows từ Android mở đúng cuộc trò chuyện riêng.
Lượt này dùng USB tới Docker. [Android](../Assets/Screenshots/TramNghiChung_Android.png) · [Windows](../Assets/Screenshots/TramNghiChung_Windows.png) · [Sau khi di chuyển](../Assets/Screenshots/TramNghiChung_DiChuyen.png) · [Nhắn riêng](../Assets/Screenshots/TramNghiChung_NhanRieng.png)

Hai bài PlayMode về Trạm nghỉ và đấu trường, 11 bài EditMode về địa chỉ máy chủ
và tám bài HTTP đã đạt. Một tài khoản mô phỏng trong lượt thử Docker nhận được
vị trí của cả hai người chơi thật đang ở Trạm nghỉ.

### Các lượt kiểm tra trước

```powershell
python -m unittest discover -s Tools/Multiplayer -v
```

Bài Unity PlayMode `OnlineDuelFlowTests` chạy khi có biến `TOPDOWN_TEST_ONLINE_URL` trỏ tới một máy chủ thử nghiệm riêng. Bài kiểm thử mở giao diện sảnh ở chế độ mô phỏng điện thoại, kiểm tra mã máy chủ và danh sách người chơi từ hai tài khoản, chọn tên để nhắn riêng và nhận phản hồi. Bài kiểm thử cũng nhận lời thách đấu, kiểm tra đồng bộ vị trí và kết quả khi bỏ cuộc, rồi đối chiếu tiến trình phiêu lưu.

Ngày 10/12/2026, sáu bài kiểm thử HTTP và bài Unity PlayMode trực tuyến đều đạt. Ba tài khoản trong bài kiểm thử HTTP xác nhận tin nhắn riêng chỉ xuất hiện với người gửi và người nhận.

- Bản Windows và điện thoại Android thật vào cùng sảnh Docker qua USB. Hai tài khoản thấy tên nhau và nhắn riêng hai chiều. [Sảnh Android](../Assets/Screenshots/Android522_DockerChat_Android.png) · [Sảnh Windows](../Assets/Screenshots/Android522_DockerChat_Windows.png)
- Với APK bàn giao, Android gửi lời thách đấu và Windows chấp nhận. Cả hai vào cùng đấu trường. Di chuyển từ cần ảo xuất hiện trên Windows. Đòn đầu trúng đích giảm HP của Windows xuống 80/100 trên hai bản, sau đó cả hai nhận kết quả thắng thua và quay lại sảnh. [Đòn đánh trên Android](../Assets/Screenshots/Android522_DockerDuel_Android.png) · [HP đồng bộ trên Windows](../Assets/Screenshots/Android522_DockerDuel_Windows.png) · [Kết quả trên Android](../Assets/Screenshots/Android522_KetQua_Android.png) · [Kết quả trên Windows](../Assets/Screenshots/Android522_KetQua_Windows.png)
- APK bàn giao giữ ô nhập và nút **Gửi** trong vùng nhìn thấy khi bàn phím mở. Tin nhắn gửi trực tiếp từ trạng thái này xuất hiện trên bản Windows. [Khung nhập trên Android](../Assets/Screenshots/Android522_BanPhimChat.png) · [Tin nhận trên Windows](../Assets/Screenshots/Android522_BanPhimChat_Windows.png)
- Địa chỉ Docker trên PC qua loopback và cổng Wi‑Fi trả cùng mã máy chủ. Điện thoại thử ở mạng con `192.168.88.0/24` không tới được cổng Docker trên PC ở `192.168.1.0/24`. Lượt nghiệm thu hai bản dùng USB.

Unity Validator, 25 bài PlayMode và 15 bài EditMode liên quan đã qua. Khi chạy
lại trực tiếp với máy chủ Docker, bài PlayMode trực tuyến cũng kiểm tra cần
ảo và nút đánh bằng chế độ mô phỏng cảm ứng. Bài kiểm thử container xác nhận
đăng nhập được sau khi thay container và dùng lại volume cũ.
[Ảnh đấu trường chụp trong Unity](../Assets/Screenshots/TrucTuyen_DauTruong.png)

APK LAN 5.2.1 đã được cài và chạy trên điện thoại Android thật. Qua kết nối
USB tới Docker, điện thoại tạo tài khoản, nhận tin nhắn và lời thách đấu từ
ứng dụng khách mô phỏng trên máy tính, vào đấu trường, dùng cần ảo và nút đánh
để hạ đối thủ rồi về menu.
Thử Wi-Fi trực tiếp từ điện thoại hiện tại bị từ chối vì hai thiết bị ở hai
mạng con khác nhau. Bản Development có thể hiện console lỗi khởi tạo cảm ứng
lúc mở game. Có thể chọn **Close** và tiếp tục dùng cảm ứng bình thường.
[Lời mời trên điện thoại](../Assets/Screenshots/TrucTuyen_Android_LoiMoi.png)
· [Đánh và trừ HP](../Assets/Screenshots/TrucTuyen_Android_DauTruong.png)
· [Kết quả trận](../Assets/Screenshots/TrucTuyen_Android_ThangTran.png)
