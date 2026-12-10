# Nhận diện cử chỉ tay cho Unity

Trên Windows, bấm hình bàn tay ở thanh dưới sảnh rồi chọn **Bật camera**.
Lần đầu trong phiên chơi, chọn **Cho phép** để game dùng camera nhận cử chỉ,
hoặc **Để sau** để giữ camera tắt.
Có thể mở cùng bảng ở menu chính. Webcam xem trước nằm trong Unity và phiên
nhận diện được giữ khi chuyển vùng. Sau khi đồng ý, dùng F8 để bật hoặc tắt camera.
Bảng báo tên camera và chỉ hiện nút đổi khi Unity nhận nhiều thiết bị.
Hãy chọn **Cho phép** nếu Windows hiển thị yêu cầu quyền. Khi Windows từ chối,
bấm **Cài đặt quyền**, kiểm tra quyền truy cập camera cho ứng dụng máy tính,
rồi quay lại và bấm **Bật camera**.
Để dùng notebook riêng, bật bộ nhận ngoài bằng Shift + F8 khi camera đang tắt.

Bản game Windows x64 mang theo Python nhúng, thư viện nhận diện và hai model
trong thư mục `HandGestures` cạnh `VeThanRung.exe`. Giải nén cả thư mục rồi
mở game và bật camera. Người chơi dùng được camera ngoại tuyến sau khi Windows
cấp quyền. Khi build trên Unity, máy làm build cần chạy `setup` một lần và có
`models/gesture_mlp.npz`. Unity tự đóng gói môi trường nhận diện khi build.

Mã thu dữ liệu, huấn luyện MLP từ khởi tạo ngẫu nhiên, đánh giá và chạy webcam.
Tài liệu đầy đủ: [Docs/Design/HAND_GESTURE_CONTROL.md](../../Docs/Design/HAND_GESTURE_CONTROL.md).

**Mở [HandGestureControl.ipynb](HandGestureControl.ipynb) để kiểm soát toàn bộ
code trong từng ô.** Chọn kernel `.venv/Scripts/python.exe`, chạy theo các mục
1–9. Đổi các cấu hình ngay trong notebook. Ô thu dữ liệu mặc định tắt;
ô 8.2 mở camera ngay khi chạy. Để test với model đã có, chỉ chạy 8.1 → 8.2.
Notebook là nguồn code Python duy nhất của pipeline. `run_pipeline.py` chỉ
đọc các ô định nghĩa để cung cấp lệnh terminal/test, không chứa bản code ML thứ hai.

Chạy trong PowerShell tại thư mục dự án:

```powershell
& .\Tools\HandGestures\Run.ps1 -Action setup
& .\Tools\HandGestures\Run.ps1 -Action prepare
& .\Tools\HandGestures\Run.ps1 -Action train
& .\Tools\HandGestures\Run.ps1 -Action play
```

Nếu đã có `data/hagrid.csv`, bỏ bước `prepare`. Nếu đã có model thì có thể chạy
`play` ngay. Đọc báo cáo kiểm tra để biết model đã được kiểm thử đến đâu.

Thu thêm dữ liệu của bạn, rồi chạy lại `train`:

```powershell
& .\Tools\HandGestures\Run.ps1 -Action collect -Subject p01 -Hand Right
```

Trong cửa sổ thu: **1 nghỉ, 2 nắm tay, 3 chữ V, 4 ngón cái, 5 xòe tay**;
**Space** bắt đầu/dừng ghi, **Esc** thoát. Đổi nhãn sẽ tự dừng ghi để bạn đổi
tư thế. Mỗi người dùng ID riêng; giữ ID đó qua các buổi. Thu cả hai tay bằng
`-Hand Left` và `-Hand Right`. Không có tay sẽ không được ghi thành mẫu nghỉ.

## Chơi bằng hai tay — V2

1. Unity: Play, vào game, nhấn **Shift + F8** trong Game View, click Game View.
2. Notebook: dừng camera cũ bằng Esc/Interrupt, reload file từ ổ đĩa rồi chạy
   **8.1 — Nạp model** → **8.2 — Chạy model trên camera**. Ô 8.1 tự đọc lại
   các hàm trong notebook, in file NPZ, kiến trúc, nhãn và SHA256; chạy được
   ngay sau Restart Kernel. Ô 8.2 dùng đúng trọng số vừa nạp. Không cần train
   lại model. Camera mới có tiêu đề **V2**.
3. Mặc định `MOVE_HAND = "Auto"`: đưa tay muốn dùng để di chuyển lên trước.
   Tay đó được khóa vai di chuyển; tay còn lại dùng chiêu. **H** trong camera
   đổi vai; có thể chọn cố định `"Left"`/`"Right"` trong notebook.
4. Di chuyển bằng **chỉ ngón trỏ lên/xuống/trái/phải**, gập ba ngón còn lại;
   hoặc **xòe tay giữ yên 0,6 giây** để tự đặt tâm rồi dịch tay bốn hướng.
   **C** đặt lại tâm; đưa về tâm/khép tay/mất tay thì dừng.
5. Tay dùng chiêu: **nắm = Q, V = E, ngón cái = R, xòe = F**. V2.1 giữ dấu
   ổn định **0,35 giây** là gửi chiêu, kể cả dấu đầu tiên. Đổi dấu để dùng
   chiêu khác. Muốn lặp cùng chiêu: **chỉ một ngón trỏ bằng tay dùng chiêu
   0,2 giây**, rồi tạo lại dấu. `none` hoặc Space cũng cho phép lặp lại.
   Giữ nguyên dấu không spam; mất tay không cho phép lặp cùng chiêu.
   Camera hiện `last sent`/`sent=N`, notebook in từng lệnh Q/E/R/F đã gửi;
   Unity vẫn kiểm tra cooldown và mana.
6. Camera phải báo **UNITY READY**. `NO UNITY REPLY`: kiểm tra game đang Play
   và nút TAY đã bật. `click Unity Game View`: click game. `unpause`: đóng bảng
   đang mở. Trên HUD cũng có trạng thái kết nối, không chỉ F8 ẩn.

Khi TAY bật, game nhận cả lệnh mới khi camera đang được chọn (hiện
`UNITY READY (background)`). Tắt TAY/F8 để ngừng điều khiển; mở pause/hành trang
vẫn khóa thao tác. Chuyển focus không xếp hàng chiêu cũ để tung sau đó.

Nhãn Left/Right là nhãn camera sau phản chiếu; Auto/H giúp tránh chọn nhầm.
Hướng ngón trỏ dùng hình học landmark, không phải bốn lớp mới được train.
MLP tự train vẫn nhận năm tư thế; xòe tay làm cần điều khiển và dùng chiêu vẫn
dùng đầu ra MLP. Hướng chiêu theo hướng di chuyển gần nhất, ban đầu hướng phải.

Terminal tương đương (đọc code trực tiếp từ notebook):

```powershell
& .\Tools\HandGestures\Run.ps1 -Action play -MoveHand Auto -MovementStyle both
```

Trọng số đã huấn luyện nằm ở `models/gesture_mlp.npz` và đi kèm mã nguồn.
SHA-256 của trọng số đi kèm là
`94478dfd4fbdca7bafd15a7d495ea2077c7d1547ef6a706e838036ff3faa7cdf`.
Dữ liệu, báo cáo cục bộ, model lấy landmark và môi trường `.venv` được bỏ qua bởi Git.
Bộ kiểm tra landmark tĩnh có 2.500 mẫu thuộc năm lớp, chia theo người với tập huấn
luyện. Trọng số đi kèm phân loại đúng 2.478 mẫu (99,12%). Chất lượng và độ trễ khi
chơi qua webcam cần đo riêng.

Sau khi chạy `setup`, có thể kiểm tra pipeline bằng lệnh sau.

```powershell
& ./Tools/HandGestures/.venv/Scripts/python.exe ./Tools/HandGestures/run_pipeline.py doctor
```

`doctor` kiểm tra việc nạp model và chạy nhận diện trên khung hình thử mà không mở camera.

Hàm `prepare_data` trong notebook tải **tọa độ đã gán nhãn** từ HaGRID, không tải ảnh; đây là dữ liệu
công khai thật, không phải dữ liệu giả. Model MediaPipe lấy điểm bàn tay là model
đã train sẵn của Google, còn MLP phân loại năm cử chỉ được train bằng mã này.
