# Tàn Tích Nhật Thực — kiểm tra bản đồ án

## Demo Android–Windows ngày 10/12/2026

- Gói `Builds/Demo-Android-Windows` có APK LAN 5.2.2, bản Windows, Compose cho máy chủ sảnh và các ảnh nghiệm thu. [Kịch bản trình diễn](../DEMO-ANDROID-WINDOWS.md)
- Hai bản thật vào cùng sảnh Docker qua USB, thấy tài khoản kia, nhắn riêng hai chiều và chuyển vào cùng đấu trường sau khi lời mời được chấp nhận. Đòn đánh từ Android làm HP trên Windows giảm và đồng bộ lại trên cả hai thiết bị. [Nghiệm thu online và kết quả thử Wi‑Fi](../ONLINE_PLAY.md#kiểm-thử)
- Màn chọn nhân vật hiển thị đủ bốn anh hùng trên thiết bị thật. Kiểm thử HUD đạt ở ba tỷ lệ màn hình ngang, trong Trạm nghỉ và Map01. [Ảnh bốn anh hùng](../../Assets/Screenshots/Android522_ChonNhanVat.png) · [Nghiệm thu Android](../PLAY-ANDROID.md#nghiệm-thu-android-522)

Các tiêu chí trong bảng bên dưới vẫn cần được đối chiếu riêng khi nộp đồ án, gồm cảnh hoặc tính năng 3D và phần AR.

## Bản 5.2.1 — Nhạc và hoàn thiện bản nộp

- Có sáu bản nhạc nền cho menu, trạm nghỉ, vùng rừng, boss, hang và Khe Nứt. Ba lớp âm môi trường đi theo vùng. Khi chuyển cảnh, nhạc cũ nhỏ dần và nhạc mới tăng dần. Map01, Map02 và Map03 dùng chung bản nhạc rừng nên chuyển giữa ba vùng này giữ nguyên nhịp đang phát.
- Có 30 clip hiệu ứng gốc. Game phát theo bước chân thực, vũ khí, kỹ năng, đòn quái, nhặt đồ, lên cấp, mở rương, dịch chuyển và thao tác giao diện. Menu **Cài đặt** có bốn mức riêng gồm **Âm lượng tổng**, **Nhạc nền**, **Âm thanh môi trường** và **Hiệu ứng**.
- Bộ âm thanh được soạn và tổng hợp cho dự án. Mã dùng sóng âm và nhiễu định hình phổ, với seed cố định để xuất lại clip. [Nguồn gốc và cách tái tạo](../../Tools/GameAudio/README.md)
- Các gói nộp nằm trong `Releases/` và dùng chung phiên bản 5.2.1. Chọn `TanTichNhatThuc-5.2.1-Windows-x64.zip` để chơi trên Windows, `TanTichNhatThuc-5.2.1-Android.apk` để cài Android, và `TanTichNhatThuc-5.2.1-Source.zip` để mở dự án Unity. Mỗi gói đi kèm SHA-256.
- Unity 6000.5.6f1 chạy builder hai lượt và validator đạt. Báo cáo build Windows và Android đều liệt kê các clip gốc trong gói. Đã giải mã và kiểm tra tín hiệu của cả 39 clip, gồm 9 loop OGG và 30 hiệu ứng WAV.
- Windows chạy DirectX 11, mở được màn hình chính và bảng Cài đặt, chọn Thánh Gióng rồi vào Trạm Nghỉ Tán Rừng với hướng dẫn lần đầu. Tín hiệu đầu ra riêng của game về 0 khi thanh Nhạc nền ở 0% và xuất hiện lại ở 75%. [Cài đặt âm thanh](../../Assets/Screenshots/AmThanh_CaiDat_Windows521.jpg) · [Chơi mới ở sảnh](../../Assets/Screenshots/ChoiMoi_Sanh_Windows521.jpg)
- Android xuất thành công với 0 lỗi và 350 cảnh báo build. Đã xác minh chữ ký APK v2, căn chỉnh trang 16 KB, package `com.topdowngame.eclipse.trial`, phiên bản 5.2.1 (mã 3), min API 26, target API 36 và hai kiến trúc ARM64/ARMv7. [Cài đặt và checksum](../PLAY-ANDROID.md)
- EditMode trên snapshot 5.2.1 đạt 101 bài ở lượt chạy lại sau khi sửa khởi tạo âm thanh trong Editor. Bài tích hợp Unity gửi và đọc bản lưu đã đạt riêng ở lượt có dịch vụ Docker cục bộ.
- PlayMode trên snapshot 5.2.1 đạt 214/215 trong lượt toàn bộ. Bài kiểm tra đường đi và cảnh vật sảnh vượt mốc 180 giây khi ghi chuỗi ảnh, sau đó đạt khi chạy riêng trong 66,8 giây. Lượt tập trung cuối đạt 8/8 bài âm thanh sau khi đổi bài kiểm tra chuyển nhạc sang đợi bộ phát kết thúc crossfade với thời hạn 10 giây. Hai thay đổi cuối nằm trong fixture kiểm thử. Bộ nộp dùng snapshot đã dựng hai bản cài.
- Dịch vụ sao lưu đạt 3/3 test Node, Docker báo `healthy`. Nhận diện tay đạt 16/16 test Python và chạy suy luận thử bằng MediaPipe.
- [Nghe thử sáu bản nhạc](../../Assets/Screenshots/NhacNen_TanTichNhatThuc.ogg)

## Kiểm tra bản 5.2.0 ngày 08/12/2026

- Unity 6000.5.6f1 chạy builder hai lượt. Validator đạt và đã đồng bộ kết quả sinh scene, prefab, dữ liệu quái vào dự án.
- EditMode đạt 102/102, gồm kiểm tra cổng và bản lưu, cùng lượt gửi/đọc bản lưu từ Unity qua Docker ở chế độ `file`.
- PlayMode đã chụp màn chọn nhân vật ở 1920×1080, 1280×800 và 1024×768. Lượt ghi hình Map01 kiểm tra nhân vật bắt đầu đi, chuyển hướng và dừng tại đích. Ảnh và clip nằm trong `Assets/Screenshots` của bản làm việc.
- PlayMode chạy toàn bộ 213 bài, lượt đầu đạt 197. Sau khi sửa, hai lượt chạy lại nhóm liên quan đạt 58/64 và 7/7. Đối chiếu theo tên bài cho thấy cả 16 bài từng trượt đều đạt ở lần chạy lại mới nhất. Kết quả này tổng hợp từ ba lượt riêng.
- Pipeline nhận diện tay đạt 16/16 bài Python. Lệnh `doctor` nạp MediaPipe và chạy suy luận với khung hình thử. Điểm trên bộ landmark bên dưới được tính lại từ chính trọng số đi kèm.
- Dịch vụ cloud đạt 3/3 bài Node và Docker báo `healthy`. Unity đã gửi, đọc và khôi phục qua Docker ở chế độ `file`. Mã dịch vụ, Dockerfile và Compose trùng checksum với bản đã từng kiểm tra gửi/đọc trên Adafruit IO thật. Lượt 5.2.0 dùng dữ liệu cục bộ.
- APK 5.2.0 đã xuất thành công, 0 lỗi và 350 cảnh báo build. Gói `com.topdowngame.eclipse.trial`, mã phiên bản 2, min API 26. Đã kiểm tra chữ ký APK và hai kiến trúc ARM64/ARMv7.
- Windows x64 đã build và kiểm tra cấu trúc ZIP. File thực thi mở được cửa sổ với DirectX 11. Hướng dẫn và giấy phép đi kèm trong thư mục giải nén. [Hướng dẫn Windows](../PLAY-WINDOWS.txt)

## Luồng trình diễn

1. Từ **Chơi mới**, chọn một trong bốn nhân vật rồi bấm **Vào hành trình**. Nếu máy đã có tiến trình, game hiện xác nhận trước khi mở bảng chọn. **Hủy** hoặc **Esc** giữ bản lưu cũ.
2. Ở Trạm Nghỉ Tán Rừng, dùng lò rèn nếu cần và mở trận truyền tống để vào vùng săn. Map01 là khu vực bắt đầu.
3. Trong vùng săn, đánh quái và nhặt chiến lợi phẩm. HUD gộp lượng XP, vàng và tinh hoa vừa nhặt. **Tự nhặt** có thể bật hoặc tắt độc lập với **Tự đánh**.
4. Dùng **Về trạm nghỉ** ở gần điểm xuất phát. Cổng có ở Map01, Map02, Map03, BossMap01, CaveMap01 và RiftMap01. Trở về sẽ lưu những gì đã thu và giữ các vùng đã mở.
5. Chọn **Lưu và về màn hình chính**, rồi **Tiếp tục** để kiểm tra cấp, đồ và nhân vật đã lưu.

## Nhân vật và chiến đấu

- Chiến Binh Rừng dùng bộ hình và chiêu hiện có. An Dương Vương, Sơn Tinh và Thánh Gióng có bộ bước đi 2D dựng bằng Blender với bốn độ dài bước. Unity chọn tư thế theo quãng đường đã đi, tốc độ và hướng nhìn.
- An Dương Vương dùng nỏ tầm xa. Sơn Tinh dùng quyền đá và đòn vùng. Thánh Gióng đánh kiếm và xung phong. Mã bản lưu của bốn nhân vật giữ nguyên. Bản lưu Koalaoke cũ chuyển về Chiến Binh Rừng.
- Pháp Sư Khe Nứt có **Song Ấn Khe Nứt** và lùi giữ tầm. Vệ Binh Hắc Diện có **Địa Liệt Hắc Diện** và áp sát chậm hơn. Đao Phủ Hư Không báo vùng đáp trước khi lao và dừng đòn đang niệm khi chết. Bước chân quái theo quãng đường nhìn thấy trên màn hình.
- Vùng tương tác của chiến lợi phẩm giữ kích cỡ khi hình nổi lên xuống. Tự nhặt và nhặt bằng phím tương tác dùng cùng collider. Giao diện gộp các lần nhặt liên tiếp để người chơi đọc tổng thưởng.
- Ô kỹ năng đã tháo giữ trống khi mở bảng và khi tải lại. Hành trình mới bắt đầu với bộ kỹ năng tương ứng của nhân vật đã chọn.

## Các mục trình diễn theo bảng chấm

| Mục trong bảng chấm | Minh chứng và phần còn thiếu |
| --- | --- |
| Unity 2D and 3D implementation | Game URP 2D có bốn nhân vật, trạm nghỉ và sáu vùng săn. Hồ sơ hiện thiếu một cảnh hoặc tính năng 3D có thể trình diễn trực tiếp trong Unity. |
| AR implementation and deep learning model | MLP `42–128–64–5` tự huấn luyện để nhận diện cử chỉ tay. Có notebook, trọng số NPZ và luồng điều khiển Unity qua webcam. Hồ sơ hiện thiếu tính năng AR và lượt kiểm thử riêng cho AR. [Mô hình và notebook](../../Tools/HandGestures/README.md) |
| Mobile deployment | Đã xuất và cài APK LAN trên điện thoại Android thật, dùng giao diện và gửi nhận tin riêng qua USB với máy chủ thử nghiệm. [Minh chứng Android](../ONLINE_PLAY.md#kiểm-thử) |
| IO cloud integration | Có màn hình **Đám mây** và tích hợp Adafruit IO. Các bài kiểm thử cục bộ đạt 3/3. Khi chấm, thực hiện sao lưu và khôi phục ở chế độ `adafruit`, rồi đối chiếu dữ liệu trên feed. [Cấu hình và trình diễn](../CLOUD_SAVE.md) |
| Docker use | Đã chạy dịch vụ lưu và máy chủ sảnh bằng Docker Compose. Dùng `compose.yaml` cho cloud và `compose.multiplayer.yaml` cho sảnh. Khi chấm, mở container, kiểm tra trạng thái và thao tác trong game. Chạy sảnh bằng Python là tùy chọn cho lượt chơi LAN. [Hướng dẫn Docker](../ONLINE_PLAY.md#máy-chủ-docker-và-bản-android) |

Trọng số NPZ đi kèm phân loại đúng **2.478/2.500** mẫu kiểm tra HaGRID, đạt **99,12%** với macro F1 **0,9912**. Các tập huấn luyện, xác thực và kiểm tra chia theo người, lần lượt gồm 9.858, 2.231 và 2.500 mẫu landmark. Bảng dưới ghi nhãn thật theo hàng và nhãn dự đoán theo cột. Kết quả đo trên landmark tĩnh. [Notebook và hướng dẫn chạy](../../Tools/HandGestures/README.md)

| Nhãn thật | Nghỉ | Nắm tay | Chữ V | Ngón cái | Xòe tay |
| --- | ---: | ---: | ---: | ---: | ---: |
| Nghỉ | 483 | 4 | 1 | 8 | 4 |
| Nắm tay | 0 | 500 | 0 | 0 | 0 |
| Chữ V | 3 | 0 | 497 | 0 | 0 |
| Ngón cái | 2 | 0 | 0 | 498 | 0 |
| Xòe tay | 0 | 0 | 0 | 0 | 500 |

Hồ sơ đi kèm gồm mã Unity, script sinh asset và xuất Android, notebook, hướng dẫn cloud, bộ test và báo cáo này. Bảng chấm trong ảnh chưa mô tả tiêu chí trừ điểm tài liệu hỗ trợ.

## Phạm vi kiểm tra

Unity Editor ghi đủ kết quả 8/8 của lượt test âm thanh cuối trước khi gặp lỗi native lúc đóng tiến trình nhập asset. Lỗi xảy ra trong bước thoát Editor sau khi test hoàn thành.

Log Windows ghi một lỗi xác minh chứng chỉ TLS của Unity sau khi vào sảnh; luồng chơi mới và đo nhạc ở menu vẫn hoàn thành. ADB chưa thấy điện thoại kết nối trong lượt 5.2.1. Kiểm tra sao lưu của lượt này dùng Docker cục bộ.

Builder vẫn dùng cấu hình sinh lực thử nghiệm 50.000 HP và 25.000 mana của bản demo trước. Việc chơi qua mọi vùng để cân bằng độ khó cần một lượt riêng. Độ chính xác khi chơi thực tế bằng webcam, FPS và thao tác cảm ứng trên điện thoại thật cần đo trên thiết bị trình diễn.

Hai bản cài **5.2.0** được xuất trước lượt chỉnh cỡ chữ HUD và fixture cuối của phiên bản đó. Bản 5.2.1 đã xuất lại cho Windows và Android.
