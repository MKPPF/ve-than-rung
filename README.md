# Vệ Thần Rừng — game hành động 2D

Kho mã nguồn công khai tại [MKPPF/ve-than-rung](https://github.com/MKPPF/ve-than-rung).
Thành viên có quyền ghi làm trên nhánh riêng và gửi Pull Request theo
[hướng dẫn phát triển cùng nhóm](CONTRIBUTING.md).

Game top-down bằng Unity: khám phá vùng săn, chiến đấu, học kỹ năng, thu thập
và cường hóa trang bị. Đây là bản demo đồ án đang phát triển, không phải release
đã cân bằng hoàn chỉnh.

Bản 5.3.0 hỗ trợ Android và Windows gặp nhau trong Trạm nghỉ Tán Rừng qua
máy chủ Docker. Người chơi thấy nhân vật của nhau, nhắn riêng và thách đấu.
[Hướng dẫn trình diễn](Docs/DEMO-ANDROID-WINDOWS.md) · [Hồ sơ kiểm tra đồ án](Docs/Verification/SUBMISSION_VERIFICATION.md)

## Tải về để tiếp tục phát triển

Nên **clone bằng Git**, không dùng ZIP, để giữ lịch sử và gửi thay đổi lại nhóm:

```powershell
git clone https://github.com/MKPPF/ve-than-rung.git
cd ve-than-rung
```

Cài Unity **6000.5.6f1**, thêm thư mục vừa clone vào Unity Hub và chờ import xong.
Mở **Top Down Game → Open Main Menu**, Play để chạy; chọn **Validate Project**
để kiểm tra nội dung. Mã nguồn C# ở `Assets/Scripts`, công cụ sinh content ở
`Assets/Editor`. Tạo nhánh riêng trước khi sửa; xem [CONTRIBUTING.md](CONTRIBUTING.md)
cho quy trình cập nhật, commit và Pull Request. Không cần có bản EXE hay GitHub
Release để tiếp tục phát triển.

## Chỉ muốn chơi, không cài Unity

Bộ nộp 5.2.1 dùng `TanTichNhatThuc-5.2.1-Windows-x64.zip` cho Windows và
`TanTichNhatThuc-5.2.1-Android.apk` cho Android. Mở hướng dẫn để xem yêu cầu và
cách cài trên điện thoại. [Bản Android](Docs/PLAY-ANDROID.md)

1. Giải nén toàn bộ ZIP vào một thư mục.
2. Mở `VeThanRung/VeThanRung.exe`.
3. Giữ `VeThanRung_Data`, `UnityPlayer.dll`, `MonoBleedingEdge` và các file còn lại
   cạnh file EXE. Không chạy ngay trong cửa sổ xem ZIP, không chỉ chép riêng EXE.

Yêu cầu: Windows 64-bit và card đồ họa hỗ trợ DirectX 11. Chưa đo cấu hình RAM/GPU
tối thiểu. Game chơi đơn; không cần tài khoản GitHub, Unity hoặc máy chủ game.
Nếu Windows hỏi quyền truy cập mạng, không cần cấp quyền cho việc chơi offline.
Không tắt phần mềm bảo mật để chạy game.

## Tải mã nguồn và mở Unity

- Unity **6000.5.6f1** (xem `ProjectSettings/ProjectVersion.txt`). Cài qua Unity Hub,
  kèm Windows Build Support nếu muốn xuất bản Windows.
- Cài Git và đảm bảo Git có trong PATH: Unity dùng Git để tải dependency Unity MCP.
- Có kết nối mạng ở lần mở đầu để Unity khôi phục các package trong
  `Packages/manifest.json` và `Packages/packages-lock.json`.

Trên trang kho, chọn **Code → Download ZIP**, giải nén rồi vào Unity Hub → Add
project from disk và chọn thư mục có `Assets`, `Packages`, `ProjectSettings`.
Hoặc chọn **Code → HTTPS**, sao chép URL và chạy `git clone` với URL đó.

Nếu dùng Git để cập nhật bản đã clone, lưu/commit thay đổi của mình trước, rồi
chạy `git pull --ff-only` trên nhánh `main`. Không chép đè thư mục dự án đang sửa
bằng ZIP mới; ZIP không giữ quy trình cập nhật và lịch sử Git.

Kho hiện không dùng Git LFS: file ảnh thật được lưu trong Git, không phải pointer.
Không chép `Library`, `Temp` hoặc `UserSettings` từ máy người khác. Lần import đầu
có thể mất nhiều phút; chờ Unity hoàn tất biên dịch.

Chọn **Top Down Game → Open Main Menu**, rồi nhấn Play. Các scene/prefab đã được
đưa vào kho, không cần dựng lại chỉ để chơi. Không cần chạy MCP/AI để chơi hoặc
build game; các package hỗ trợ Editor hiện vẫn giữ theo cấu hình dự án gốc.

### Nếu máy khác chưa mở được

- Trang GitHub báo 404 hoặc clone báo `Repository not found`: kiểm tra tài khoản
  và đường dẫn kho. Thành viên cần quyền ghi riêng để push vào kho nhóm.
- Unity báo thiếu Editor: cài đúng phiên bản trong `ProjectVersion.txt`, không
  chọn nâng/hạ phiên bản dự án chỉ để bỏ qua thông báo.
- Package Manager báo không tìm thấy Git: cài Git, đóng rồi mở lại Unity Hub và
  Unity để cập nhật PATH. Lần đầu cần truy cập GitHub và kho package Unity.
- Unity mở scene trống: dùng **Top Down Game → Open Main Menu**.
- Có lỗi đỏ: đợi import hoàn tất, mở Console, gửi lỗi đầu tiên cùng phiên bản
  Unity cho nhóm. Không xóa `.meta` hoặc chạy builder chỉ để che lỗi import.
- Git báo `dubious ownership`: thường gặp khi chép cả `.git` từ tài khoản khác.
  Ưu tiên clone bằng chính tài khoản Windows của mình vào thư mục mới; không
  tắt kiểm tra quyền sở hữu cho tất cả thư mục bằng `safe.directory=*`.

Kết quả và giới hạn kiểm tra bản tải mới: [DOWNLOAD_READINESS.md](Docs/DOWNLOAD_READINESS.md).

## Điều khiển

| Thao tác | Phím |
|---|---|
| Di chuyển | WASD, phím mũi tên hoặc chuột trái |
| Đánh thường | Chuột phải hoặc J |
| Kỹ năng | Q / E / R / F |
| Tương tác | E gần đối tượng; ưu tiên tương tác thay kỹ năng E |
| Hành trang / tiềm năng / kỹ năng | I / P / K |
| Đóng bảng, tạm dừng | Esc |

Mở **Hướng dẫn** trong menu chính hoặc Pause. **Tiếp tục** khôi phục tiến trình
từ trạm nghỉ. Với **Chơi mới**, chọn nhân vật rồi bấm **Vào hành trình** để bắt đầu
bản lưu mới. Trong vùng săn, dùng **Về trạm nghỉ** gần điểm xuất phát để lưu và
quay lại sảnh. Bản lưu trên từng máy dùng PlayerPrefs.

## Dựng nội dung và kiểm thử

`Assets/Editor/TopDownGameBuilder.cs` và các partial của nó là nguồn sinh nội dung.
Không chỉnh tay scene rồi kỳ vọng thay đổi được giữ khi chạy builder.

1. Lưu thay đổi và dừng Play Mode.
2. Nếu sửa builder, chạy **Top Down Game → Build Complete MVP** hai lần.
3. Chạy **Top Down Game → Validate Project**.
4. Mở **Window → General → Test Runner** để chạy EditMode và PlayMode.

Test dùng save key `TopDownGame.Tests.*`; không dùng `PlayerPrefs.DeleteAll()`.
Ảnh kiểm tra được tạo cục bộ trong `Assets/Screenshots`, không đưa vào Git.
Chạy `Prepare Vietnamese Font` nếu build guard báo thiếu glyph tiếng Việt.

## Xuất và đóng gói Windows

Trong Build Profiles chọn Windows x64, sử dụng đủ các scene đã có trong Build
Settings (MainMenu đầu tiên), rồi Build. Không chuyển sang Android/WebGL nếu chưa
kiểm tra tương thích. Sau khi build, chạy PowerShell từ thư mục dự án:

```powershell
./Tools/Package-Windows.ps1 -BuildDirectory ./Builds/GraduationDemo_FontFixed
```

Script tạo `Releases/VeThanRung-Windows-x64.zip` cùng checksum SHA-256, kiểm tra các
file thiết yếu và không đưa log, ký hiệu debug hoặc thư mục DoNotShip vào ZIP.
Chỉ package một bản đã build xong và chơi thử. Script không build hoặc tự đăng GitHub.
Đăng ZIP và checksum lên **Releases**, không commit các file build vào Git.

## Giới hạn và quyền sử dụng

- Chiến dịch dùng chỉ số cơ bản. Cần thêm lượt chơi xuyên chiến dịch để cân
  bằng độ khó, tài nguyên và tiến trình.
- Windows build có cảnh báo từ package/shader; chưa cam kết hết warning hoặc
  chạy tốt trên mọi máy. Nên chơi thử trên máy trình diễn.
- Thư mục ảnh tham chiếu, backup, cache và công cụ upscale cục bộ không cần để chạy
  và không được chia sẻ trong Git.
- Giữ các thông báo bản quyền đi kèm TextMesh Pro/Liberation Sans và
  `Assets/ThirdParty`. Tài nguyên game gồm hình ảnh AI và nội dung tự tạo;
  cần rà soát quyền phân phối trước khi công khai hoặc dùng thương mại.
- Chưa chỉ định giấy phép mã nguồn mở cho toàn dự án. Công khai kho không tự động
  cấp quyền tái phân phối mọi tài nguyên. Xem `THIRD_PARTY_NOTICES.md`.

## Tài liệu dự án

- [Phát triển cùng nhóm](CONTRIBUTING.md).
- [Mục lục tài liệu](Docs/README.md): lộ trình, thiết kế và báo cáo kiểm tra.
- [Hướng dẫn kiến trúc và quy ước](AGENTS.md).
- [Mã nguồn gameplay](Assets/Scripts/README.md).
