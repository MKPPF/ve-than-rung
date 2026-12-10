# Bốn nhân vật Đài Anh Hùng

Ngày 07/12/2026, worktree `ve-than-rung-github/ve-than-rung`.

## Thay đổi

- Chiến Binh Rừng dùng áo choàng xanh rêu và kiếm cong. Đòn thường ra theo
  vòng cung. Kỹ năng đang trang bị dùng tư thế tụ lực và giải phóng mới.
  Kiếm Luân có nhịp chém theo từng lần ra đòn.
- An Dương Vương mặc giáp đồng Cổ Loa và dùng nỏ chạm mục tiêu thật trên đường
  bay. Q xuyên địch, E tỏa ba hướng, R và F đánh theo vùng đã báo.
- Sơn Tinh dùng quyền đá và giáp tay ngọc. Ném đá có điểm rơi, dựng núi có dư
  chấn, sống đá lan theo hướng cố định và Quần Sơn phát ba nhịp quanh người.
- Thánh Gióng dùng tre ngà khi đi bộ và ngựa sắt khi thi triển các chiêu cưỡi
  ngựa. Cú lao dừng khi bị cản rồi kết thúc tại vị trí thực tế.
- Bộ điều khiển hủy chiêu đang thi triển khi đổi nhân vật hoặc gục. Kiểu
  sát thương, khóa di chuyển và thời điểm hiện hiệu ứng được kiểm tra riêng
  theo từng chiêu đặc trưng.

## Sprite và lời nhắc tạo ảnh

Dùng công cụ ImageGen tích hợp. Các atlas trong
`Assets/Art/Generated/Characters/Resources/HumanHeroes` có nền alpha.
Unity đọc mỗi ô 96 × 96, căn cùng độ cao bàn chân và dùng lọc điểm.

- Bốn atlas nhân vật dùng cùng lời nhắc về sprite pixel-art fantasy Việt,
  góc 3/4 từ trên, lưới 4 × 4, ba hướng chạy trước/phải/sau và bốn tư thế
  sẵn sàng, lấy đà, ra đòn, thu đòn. Các hình mẫu là người giữ rừng áo xanh
  rêu và kiếm cong, vua Âu Lạc giáp đồng và nỏ, thần núi áo xanh ngọc và
  quyền đá, kỵ binh giáp sắt khăn đỏ cầm tre ngà.
- Atlas `HumanStances` yêu cầu một hàng mỗi nhân vật, gồm tư thế nghỉ nhìn
  trước, nghỉ nhìn sau, tụ lực và giải phóng chiêu.
- Atlas `ThanhGiongMounted` yêu cầu kỵ sĩ giáp sắt viền đồng, khăn đỏ, cưỡi
  ngựa sắt, với ba hướng phi và một hàng tư thế đánh trên yên.

## Kiểm tra

### Lần làm mới chuyển động và động tác ra chiêu

- An Dương Vương giữ nỏ ngang ngực và đi bước ngắn. Sơn Tinh bước dậm
  thấp và giữ trọng lượng lâu trên chân trụ. Thánh Gióng bước sải dài,
  vác tre trên vai. Nhịp chân và tư thế phanh dựa vào chuyển động đã qua
  va chạm. Tốc độ tối đa tương ứng là 92%, 86% và 112% mức của Chiến Binh
  Rừng khi dùng cùng chỉ số trang bị. Click-to-move vẫn kết thúc ở điểm đích.
- Mười hai chiêu của ba nhân vật có khung chuẩn bị, dồn lực, ra đòn và thu
  đòn theo chiêu. Nỏ bắn quạt ba nhịp. Đại Thạch xuất hiện trên tay rồi bay
  đến vùng đã báo. Ngựa sắt phi theo quãng đường thật và dậm vó tại nơi dừng.
- ImageGen tích hợp tạo chín bảng tư thế mới theo lưới 4 × 4. Mỗi bảng
  `Motion` yêu cầu ba hướng chuyển động và một hàng tư thế phanh, dùng lần
  lượt dáng giữ nỏ, dáng dậm chân và dáng vác tre. Mỗi bảng `Techniques`
  yêu cầu một hàng cho mỗi chiêu Q/E/R/F, mỗi hàng bốn giai đoạn. Các bảng
  `Vertical` dành riêng hai khung chuẩn bị và ra chiêu cho mỗi hướng nhìn
  trước và sau. Khung hình mới nằm cùng thư mục atlas ở trên.
- Unity Test Runner được phép dùng scene khởi tạo của chính nó khi chạy tự động.
  Nút Play của Editor trong luồng chơi thường vẫn khởi động qua Main Menu.

### Kết quả

- Ở lượt hoàn thiện chuyển động đã kiểm tra 144 ô RGBA trong chín atlas.
  Mỗi ô có sprite riêng, nằm trong biên an toàn và căn chân ở 74–75 px.
- Hai lượt Build Complete MVP và Project Validator đều hoàn thành. Các
  scene và prefab chỉ đổi trong lúc dựng đã được trả về tệp ban đầu để giữ
  nguyên mã liên kết ngoài phần nhân vật.
- Lượt PlayMode toàn dự án trên bản trung gian đạt 172/203. Các lỗi gồm thư
  mục ảnh vắng mặt trong bản thử, HUD, luồng nhập và một số fixture chọn
  anh hùng trước khi Start áp dụng save. Kết quả lượt đó không đại diện
  cho bản chốt của các bài kiểm tra anh hùng đã sửa.
- EditMode bản chốt đạt 100/100. Đã xem ba ảnh game ở Map01 trong thư mục
  Assets/Screenshots, gồm An Dương Vương bắn lên, Sơn Tinh đấm đất và Thánh
  Gióng dừng ngựa. Bản GIF DaiAnhHung_ChuyenDongVaKyNang.gif đối chiếu các
  khung bước ngang và các tư thế Q/E/R/F từ atlas đã tích hợp.
- Nhóm PlayMode bản chốt đạt 12/13 trong lượt chung. Bài kiểm tra đổi anh
  hùng giữa cú lao dùng giới hạn 60 khung hình, có thể hết trước tiết tấu
  lấy đà khi Unity chạy không giới hạn tốc độ khung hình. Sau khi đổi giới
  hạn đó sang thời gian thực, bài kiểm tra đạt khi chạy lặp ba lần. Mã
  gameplay giống nhau ở hai lần chạy. Các kết quả lần lượt nằm trong
  Logs/HumanHeroes-Rework-Final.xml, Logs/HumanHeroes-Rework-Final-Swap.xml
  và Logs/HumanHeroes-Rework-Final-Edit.xml.

### Khôi phục Chiến Binh Rừng gốc

- Chiến Binh Rừng mặc định và thẻ Đài Anh Hùng dùng lại hình chibi
  Assets/Art/Generated/Characters/PlayerV2/Idle_00.png cùng animation gốc
  trên prefab. Lữ khách áo xanh lá trong Lobby vẫn dùng bộ hình đó qua
  material đổi màu riêng của NPC.
- PlayMode đạt 3/3, gồm đổi anh hùng rồi lấy lại đúng sprite gốc, kiểm tra
  bước đi và ảnh chạy thật trong Lobby. EditMode đạt 2/2, gồm chân dung gốc
  và validator. Ảnh tại Assets/Screenshots/ChienBinhRung_BanGoc.png.

### Chu kỳ đi bộ từ Blender — 08/12/2026

- Tách thân và hai chân từ hình đã dùng trong game, tạo tư thế đặt chân,
  chuyển trọng tâm và nhấc chân bằng keyframe. Blender xuất 16 tư thế mỗi
  hướng cho ba độ dài bước và thêm một tư thế đứng theo hướng. Hướng trái
  dùng sprite ngang lật gương.
- Cả ba bảng có 147 ô RGBA hữu dụng, với hình riêng cho từng khung trong
  mỗi chu kỳ và khoảng trống an toàn giữa các ô. Unity lấy pha bước liên tục
  từ quãng đường đi qua bộ xử lý va chạm. Khi vận tốc giảm, animator thu ngắn
  bước theo cùng pha và về tư thế đứng. Đòn đánh, né và cưỡi ngựa dùng bộ
  tư thế riêng đã có.
- Nguồn xuất atlas nằm ở `Tools/HeroAnimation/bake_walk.py`. Lệnh xuất
  chạy từ thư mục gốc của dự án với Blender 5.2.5 LTS. Unity dùng sẵn các
  PNG đã xuất trong thư mục HumanHeroes.
- Đã chạy Build Complete MVP hai lần và Validate Project trên bản thử
  Unity 6000.5.6f1. Validator báo không có lỗi dự án và toàn bộ 100 bài
  EditMode đều đạt.
- PlayMode đạt 16/17, trong đó cả bốn bài kiểm tra đi bộ và bài quay Map01
  đều đạt. Các bài thử kiểm tra tư thế trung gian, đổi hướng, lật ngang,
  đứng yên sau khi đến đúng đích và đổi về Chiến Binh Rừng gốc. Bài
  `AutoCombatRandomlyPicksOneNearbyEnemyAndCommitsWithoutOscillating` của
  Chiến Binh Rừng vẫn báo lỗi sát thương như ở
  `Logs/HumanHeroes-Rework-Play-Retry.xml` trước lần chỉnh bước đi.
- Clip `Assets/Screenshots/DaiAnhHung_DiBoBlender.gif` quay ba nhân vật
  bắt đầu bước, rẽ lên và dừng trong Map01 theo mức zoom của camera game.

### Làm lại bộ chiến đấu của bốn anh hùng

Chiến Binh Rừng tiếp tục dùng bộ chibi, đánh thường và catalog kỹ năng
trang bị hiện có. Các bộ bên dưới dùng nhân vật, vũ khí và màu hiệu ứng
riêng của Đài Anh Hùng.

| Anh hùng | Q | E | R | F |
| --- | --- | --- | --- | --- |
| Thánh Gióng | Hai nhịp quét tre | Ngựa sắt đột phá và dừng ở vật cản | Lùi rồi chém trả | Quét quanh yên và dậm vó |
| Sơn Tinh | Cú đấm mở quạt đá | Trụ đá khóa vùng rồi sập | Tảng đá kéo địch vào tâm trước khi vỡ | Giáp đá và đẩy lùi quanh người |
| An Dương Vương | Hai tên nối tiếp | Ba đường tên hình quạt | Lùi rồi bắn tên xuyên | Thần tiễn rơi vào vùng có tâm sát thương mạnh |
| Koalaoke | Quét micro và nhịp vang | Vùng âm kéo địch rồi phát hai sóng | Lướt ngắn và phát sóng ở điểm dừng | Hộ vệ giảm sát thương và đẩy lùi |

- Đài Anh Hùng, HUD, tự đánh và bộ thực thi cùng đọc dữ liệu bộ chiêu.
  Đổi nhân vật giữ hồi chiêu đã bắt đầu. Chiêu mới có thể tiếp nối sau
  khi đòn thường đã chạm, còn lúc lấy đà các hành động chờ nhau.
- Đòn thường của Thánh Gióng nối hai nhịp tre, Sơn Tinh làm chậm mục tiêu,
  An Dương Vương dùng đường tên có va chạm và Koalaoke ưu tiên đòn gần nhanh.
  Tự đánh ưu tiên khoảng cách của mỗi bộ chiêu, với thoái bộ cho xạ thủ bị
  áp sát và giáp hộ thân khi Sơn Tinh hay Koalaoke còn ít máu.
- Vòng, quạt và hành lang báo trước xuất phát từ cùng thông số với vùng
  trúng. Các nhịp dùng lại sprite và đạo cụ theo đúng tư thế, như ngựa sắt
  lúc cưỡi, giáp đá khi phòng thủ và dấu đồng quanh điểm thần tiễn rơi.

### Hiệu ứng vẽ tay cho 16 chiêu

- ImageGen tích hợp tạo atlas RGBA 4 × 4 cho lượt thử này. Bản trong game sau
  lần chỉnh kế tiếp là atlas 12 biểu tượng `HeroSkillIcons.png`.
- Sprite xuất hiện khi quét, phi, chạm đất hoặc nhả đạn theo từng chiêu.
  Cột đá trồi từ chân cột, mũi thần tiễn có đường rơi trước khi dấu đồng lóe,
  và nhịp hút âm thu về trước hai nhịp lan. Đài Anh Hùng và HUD dùng cùng
  bộ hình của các chiêu.
- Nguồn chỉ dẫn tạo ảnh nằm ở [lời nhắc tạo atlas](../Prompts/REQUESTS.md#hiệu-ứng-vẽ-tay-đài-anh-hùng).
- Build Complete MVP đã chạy hai lần trên bản kiểm tra và Validate Project
  báo không có lỗi.
- EditMode đạt 100/100. PlayMode đạt 15/16, gồm kiểm tra bộ chiêu, vùng
  trúng, hồi chiêu và hiển thị đủ 16 hiệu ứng trong Map01. Bài tự đánh
  của Chiến Binh Rừng báo cùng lỗi đã có trong lần kiểm tra trước.
- Ảnh tổng hợp và clip quay Unity nằm ở
  `Assets/Screenshots/DaiAnhHung_HieuUngVeTay_Map01.png` và
  `Assets/Screenshots/DaiAnhHung_HieuUngVeTay_Map01.gif`.
- Sau khi bỏ hình tảng đá cũ lưu lại ở giữa vụ vỡ, hai bài kiểm tra chạm
  đúng điểm và quay lại đủ 16 chiêu đều đạt. Ảnh cuối hiện rõ nền đất ở
  tâm vòng đá của Sơn Tinh.

### Nhịp ra đòn và danh sách anh hùng

- Gỡ Koalaoke khỏi chọn nhân vật, điều khiển, HUD và dữ liệu kỹ năng. Mã cũ
  4 chuyển thành Chiến Binh Rừng. Dữ liệu tiến trình của bản lưu và các mã
  nhân vật 0–3 tiếp tục được dùng.
- Thánh Gióng vung hai nhịp tre ngược chiều, tung bụi tại các điểm ngựa đi qua,
  chém trả từ nơi lùi thực tế và dậm vó sau một nhịp xoay. Sơn Tinh có khe
  nứt lan theo hướng đấm, trụ đá mọc rồi vỡ, đá bay theo cung và bụi kéo vào
  tâm trước khi nứt ra. An Dương Vương bắn ở độ cao nỏ, có tia lửa tại điểm
  chạm, đổi vị trí khi phản tiễn và thả thần tiễn từ trên cao.
- Mesh có dải màu, mảnh vụn và độ trong suốt thay đổi qua từng khung. Khi
  nhắm, đường và vùng báo trước dùng cùng tầm với phần xử lý chiêu. Atlas
  chỉ còn dùng cho biểu tượng của ba anh hùng.
- Build Complete MVP đạt hai lượt và Project Validator báo không lỗi.
  EditMode đạt 101/101, gồm kiểm tra di chuyển dữ liệu khỏi mã nhân vật 4.
  Nhóm PlayMode đạt 15/16. Bài tự đánh của Chiến Binh Rừng vẫn có lỗi cũ.
- Lượt cuối quay đủ 12 chiêu trong Map01, xác nhận từng hiệu ứng nhìn thấy
  được sau khi chỉnh mặt đá. Ảnh tại `Assets/Screenshots/DaiAnhHung_ChieuThuc_Map01.png`
  và video 30 fps tại `Assets/Screenshots/DaiAnhHung_ChieuThuc_Map01.mp4`.

### Căn tỉ lệ, bước đi và Đài Anh Hùng — 08/12/2026

- Lấy Chiến Binh Rừng áo xanh làm mốc cho chiều cao trên màn hình, vị trí chân
  và quãng đường mỗi chu kỳ bước. An Dương Vương, Sơn Tinh và Thánh Gióng dùng
  atlas đã xuất lại với sải ngắn hơn. Vị trí lóe sáng và đường tên của An Dương
  Vương đi theo độ cao nỏ mới. Blender xuất 441 ô có hình cho ba atlas.
- Màn hình Chơi mới và Đài Anh Hùng tham chiếu sprite gốc của Chiến Binh Rừng.
  Bốn ô Q/E/R/F trong Đài Anh Hùng hiển thị tên và biểu tượng từ bộ kỹ năng
  thực tế, kể cả khi người chơi đã đổi kỹ năng hoặc để trống một ô.
- Tư thế niệm phép và Kiếm Luân căn chân theo hình đứng. Động tác phát phép
  bắt đầu tại thời điểm kỹ năng thực thi. Đổi anh hùng kết thúc lượt tung
  chiêu của Chiến Binh Rừng và giữ chi phí cùng hồi chiêu đã tính.
- Unity 6000.5.6f1 dựng hai lượt Build Complete MVP và Validate Project đạt.
  EditMode đạt 103 bài và PlayMode toàn dự án đạt 216 bài. Mỗi nhóm bỏ qua
  một bài tích hợp do thiếu dịch vụ đám mây dùng thử. PlayMode trọng tâm đạt
  37/37, gồm kiểm tra bước đi, đổi hướng, đổi chiêu, bỏ trống ô, đổi nhân vật
  lúc tung chiêu và kiểm tra hình thực tế trong Sảnh.
- File chạy Windows x64 mới nằm tại `Builds/Windows-Heroes/VeThanRung.exe`.
  Đã mở ứng dụng với Direct3D 11 đến màn hình chính. Ảnh đối chiếu gồm
  [Đài Anh Hùng](../../Assets/Screenshots/DaiAnhHung_ChienBinhRung_DaXacMinh.png)
  và [Chiến Binh Rừng dùng Cầu Lửa](../../Assets/Screenshots/ChienBinhRung_CauLua_Sanh.png).

### Làm lại đồ họa và dáng đi theo Chiến Binh Rừng — 08/12/2026

- Hình đứng trước chỉ có khoảng 11–23% pixel thuộc nhân vật đạt alpha 255.
  Phần thân trên gần như cố định lúc bước. Lần này lấy hình đứng, bước
  ngang và nhìn lưng của Chiến Binh Rừng làm mẫu đầu, thân, tay và ủng.
  Chân dung Đài Anh Hùng lấy hình đứng của từng anh hùng trong bản đồ.
- Khi đo pixel có hình trước khi áp tỉ lệ của prefab, hình gốc cao khoảng
  1,33 đơn vị và ba hình mới cao 94 px ở 72 pixel/đơn vị, tức 1,31 đơn vị.
  Đo trong Sảnh với cùng prefab cho kết quả 1,055 và 1,044 đơn vị. Cả bốn
  nhân vật có mốc chân tại Y = −0,606 so với gốc hiển thị.
  Mỗi atlas đi bộ có 195 tư thế gồm
  16 khung theo một chu kỳ, bốn độ dài bước, ba hướng và ba tư thế đứng.
  Unity lật gương hàng nhìn ngang cho hướng trái.
- An Dương Vương giữ nỏ bằng hai tay, nhún vai và nỏ theo thân, áo đỏ theo
  sau một nhịp. Sơn Tinh vung hai tay đá đối pha và lắc tà áo cùng đuôi khăn.
  Thánh Gióng đánh tay theo bước, khăn đỏ và đuôi tóc chậm hơn thân người.
  Mỗi chân có đoạn đặt, nhấc và chuyển trọng tâm. Rìa sprite dùng alpha
  0 hoặc 255 và lấy mẫu điểm ở độ phân giải game.
- Dùng ImageGen tích hợp cho bảng hình gốc `Tools/HeroAnimation/ChibiHeroKeys.png`.
  Lời nhắc dùng ba hình của Chiến Binh Rừng làm chuẩn, tạo bảng 3 × 3 nền
  alpha cho An Dương Vương giáp đồng áo đỏ, Sơn Tinh áo xanh với quyền đá
  và Thánh Gióng giáp sắt khăn đỏ mang tre. Mỗi hàng có hình trước, ngang,
  sau với chân và tay rõ nét. Chạy `python Tools/HeroAnimation/bake_chibi_walk.py`
  để sinh lại các atlas bước đi. So sánh cùng tỉ lệ tại
  [chu kỳ bước của bốn nhân vật](../../Assets/Screenshots/DangDiChibi_CungTiLe.gif).
- Tư thế đánh thường và tung chiêu lấy cùng bảng hình đứng làm nền, có
  khung lấy đà và ra đòn theo hướng. Thánh Gióng lên ngựa có bộ hình riêng
  cho trước, ngang và sau. Lời nhắc ImageGen cho bảng hình ngựa dùng cùng
  mẫu chibi, Thánh Gióng khăn đỏ cưỡi ngựa sắt, với tư thế chờ, duỗi và co
  chân khi phi, cùng tư thế nhấc vó. Bảng gốc nằm ở
  `Tools/HeroAnimation/ChibiThanhGiongMountedKeys.png`. Chạy
  `python Tools/HeroAnimation/bake_chibi_actions.py` để sinh atlas chiến đấu.
- Unity dựng lại hai lần và Validate Project đạt. Bài kiểm tra trực quan
  trong Sảnh và 36 bài PlayMode về nhân vật đều đạt. EditMode đạt 106 bài,
  PlayMode toàn dự án đạt 216 bài. Mỗi nhóm bỏ qua 1 bài tích hợp đám mây.
  [Bản Windows x64](../../Builds/Windows-Heroes-Chibi/VeThanRung.exe) mở
  đến màn hình chính với Direct3D 11. Xem
  [ảnh đối chiếu 16 tư thế](../../Assets/Screenshots/SoSanh_BuocDi_Chibi.png),
  [đoạn quay bước đi](../../Assets/Screenshots/SoSanh_BuocDi_Chibi.mp4)
  và [Đài Anh Hùng với hình Sơn Tinh mới](../../Assets/Screenshots/DaiAnhHung_Chibi_SonTinh.png).

### Nhân vật hiện lại khi Play lần hai — 09/12/2026

- Tái hiện trong Unity với Domain Reload tắt. Tiếp tục cùng bản lưu Sơn Tinh,
  dừng Play rồi Play và Tiếp tục lần nữa. Trước khi sửa, Player vẫn dùng
  Sơn Tinh và renderer vẫn bật, nhưng sprite ở lần hai đã bị Unity giải phóng.
- Bộ nhớ đệm ảnh anh hùng và ngựa được đặt lại khi bắt đầu phiên chơi.
  Khi đọc bộ nhớ đệm, game kiểm tra sprite và texture còn tồn tại. Bài
  hồi quy chạy hai phiên Play Mode liên tiếp với cùng bản lưu thử và kiểm
  tra hình Sơn Tinh trong cả hai lần vào Sảnh.
- Validate Project và bài hồi quy đạt. EditMode có 107 bài đạt và PlayMode
  có 216 bài đạt. Mỗi nhóm bỏ qua một bài tích hợp đám mây.
  [Ảnh Sơn Tinh vào Sảnh lần hai](../../Assets/Screenshots/SonTinh_VaoSanhLanHai.png).

### Nâng cấp hiệu ứng chiêu riêng

- Thánh Gióng có dải tre hai lớp và tia lửa theo cung vung. Thiết Mã để
  lại dấu vó và hai vệt than hồng dọc quãng lao. Chiêu phản kích có vệt
  lùi và lưỡi chém ánh thép. Hỏa Kỵ phát sóng sáng ở cả nhịp quét và dậm vó.
- Sơn Tinh có vết nứt ngọc mở theo hình quạt, cột đá có vân sáng và
  mảnh đá bốc lên. Đại Thạch phát sáng khi nhấc và khi bay, sau đó luồng
  sáng cuộn vào tâm. Sơn Thành dựng các mảng giáp đá quanh người.
- An Dương Vương có lóe sáng hình cánh tại đầu nỏ. Tên đồng có đuôi hai
  lớp, dài và rõ hơn với tên xuyên. Thiên Tiễn kéo vệt sáng từ trên cao,
  hiện hoa văn trống đồng và tỏa tàn sáng ở điểm chạm.
- Hiệu ứng sáng rút dần sau nhịp va chạm. Vị trí va chạm, sát thương,
  thời gian hồi, mana và nhịp hành động dùng cùng logic bộ chiêu hiện có.
- PlayMode trọng tâm đạt 14 bài, gồm kiểm tra ba bộ chiêu, tên xuyên bị
  địa hình chặn, nhịp bắn quạt và kiểm tra đồ họa đủ 12 chiêu trong Map01.
  Clip phát chậm để dễ nhìn vệt sáng và hạt bốc lên.
  [Video ba bộ chiêu](../../Assets/Screenshots/DaiAnhHung_HieuUngNangCap_Map01.mp4)
  · [Ảnh 12 chiêu](../../Assets/Screenshots/DaiAnhHung_HieuUngNangCap_Map01.png)
  · [Góc nhìn chơi thường](../../Assets/Screenshots/DaiAnhHung_HieuUngNangCap_GocChoi.png).
- Validate Project đạt. EditMode có 110 bài đạt và 1 bài tích hợp đám mây
  bỏ qua vì chưa cấu hình dịch vụ kiểm thử.

### Dấu chân và độ nét khi đi trong Sảnh — 10/12/2026

- Tái hiện vệt ngang thân của An Dương Vương và chụp hai lần ở cùng một
  khung hình, có và không có renderer của dấu chân. Vệt thay đổi theo
  renderer của dấu chân, vốn lấy tâm Rigidbody làm mốc hiển thị.
- Điểm hiện dấu chân lấy theo đường đế ủng của sprite và tỉ lệ của nhân vật.
  Dấu chân thu nhỏ, có viền gọn và tan trong 0,18 giây. Âm thanh vẫn phát
  tại các nhịp đặt chân.
- Đối chiếu 20 cặp khung hình khi bốn nhân vật chạy trong Sảnh. Dấu chân
  chỉ thay đổi pixel ở phần gần mặt đất. Cả 9 bài PlayMode trọng tâm đạt,
  gồm nhịp bước, đổi hướng, dừng đúng đích và luồng cưỡi ngựa.
  [Ảnh trước và sau](../../Assets/Screenshots/BuocDi_Sanh_TruocSau.png).
- Validate Project đạt. EditMode có 110 bài đạt và bỏ qua một bài tích hợp
  đám mây vì dịch vụ kiểm thử chưa được cấu hình.

### Gỡ vệt dấu chân khi di chuyển thường

- Bỏ phần vẽ dấu chân của người chơi sau phản hồi rằng dấu còn mờ phía sau.
  Nhịp chân vẫn sinh âm thanh theo quãng đường đi được, kể cả nhịp vó khi cưỡi.
- Bài hồi quy bốn nhân vật kiểm tra lượt đi thực tế không sinh đối tượng vệt
  chân, đồng thời kiểm tra khung bước, hướng nhìn và điểm dừng.
- Cảnh quay trong Sảnh theo dõi cả đoạn chạy lẫn lúc đứng lại. Bài quay thử
  xác nhận tiếng bước phát trên cả bốn nhân vật.
  [Video An Dương Vương chạy rồi dừng](../../Assets/Screenshots/BuocDi_Sanh_KhongVetChan.mp4).
- PlayMode trọng tâm đạt 9/9 sau khi chuyển bài quay xuống cuối nhóm để
  scene Sảnh không ảnh hưởng đến bài phanh. Validate Project đạt. EditMode
  có 110 bài đạt và 1 bài tích hợp đám mây được bỏ qua.

### Đối chiếu đốm tối cạnh gót trong Sảnh

- Khớp cụm đá trong ảnh người chơi với nền `WoodlandWaystation_RestoredV1`.
  Bài PlayMode cho An Dương Vương chạy ngang đúng vị trí. Đốm tối giữ
  cùng màu và vị trí khi tạm ẩn hình nhân vật trong cùng khung, rồi khi
  nhân vật đã chạy qua. Cả 68 khung di chuyển và dừng đều qua kiểm tra
  đối tượng dấu chân.
  [Ảnh cùng khung hình](../../Assets/Screenshots/BuocDi_DoiChieuNenDa.png)
  · [Video chạy ngang điểm đã đánh dấu](../../Assets/Screenshots/BuocDi_DoiChieuNenDa.mp4).

### Sửa biến dạng ủng trong vòng bước

- Khi cô lập khung cuối của bước ngang An Dương Vương, phần uốn từ cẳng
  chân xuống đế kéo ủng thành mũi nhọn. Các khung của Sơn Tinh và Thánh Gióng
  dùng cùng cách dựng bước.
- Điểm uốn dừng tại khớp cổ chân. Phần ủng bên dưới dịch chuyển nguyên hình
  trên lưới pixel. Điều chỉnh biên độ và độ nhấc chân để hai bước luân phiên
  qua cùng tâm như nhịp bước ngang của Chiến Binh Rừng.
- Đã dựng lại ba atlas. So sánh 1.152 lớp ủng trong 576 khung ở ba hướng và
  bốn độ dài bước. Pixel của mỗi ủng khớp với mẫu sau phép tịnh tiến. Các ô
  đứng yên đạt so sánh byte với atlas trước sửa.
- PlayMode trọng tâm đạt 18/18. Bài quay thấy đủ 16 khung bước ngang về
  mỗi phía của cả ba anh hùng và tám khung mỗi phía của Chiến Binh Rừng.
  Hình trước/sau dùng cùng một tư thế và nền trong Unity. Video phát chậm
  theo từng khung để dễ đối chiếu cổ chân.
  [Ảnh khung cuối](../../Assets/Screenshots/AnDuongVuong_BuocChan_Khung16.png)
  · [Video 16 khung bước](../../Assets/Screenshots/AnDuongVuong_BuocChan_TruocSau.mp4).
- Validate Project đạt. EditMode có 110 bài đạt và 1 bài tích hợp đám mây
  bỏ qua vì dịch vụ kiểm thử chưa được cấu hình.

### Thu dáng chân khi đi lên và xuống

- Hai hướng dọc dùng hình đứng có khoảng cách ủng rộng. Khi đi, hai chân
  thu vào dưới hông và bước theo chiều sâu. Giảm độ nhấc chân và đưa một
  ủng về mốc nền trong tư thế hai chân đi qua nhau.
- Soi 384 khung dọc ở bốn độ dài bước của An Dương Vương, Sơn Tinh và
  Thánh Gióng. Ở bước dài, khoảng cách lớn nhất giữa tâm hai ủng giảm còn
  khoảng 17–20 px so với mốc hình đứng 27–30 px. Cả 768 lớp ủng khớp
  từng pixel sau phép tịnh tiến. Các ô bước ngang và đứng yên khớp từng
  pixel với bản đã nghiệm thu trước đó.
- PlayMode đạt 16/16 bài trọng tâm. Lượt đi trong bản sao Sảnh của Unity
  ghi đủ 16 tư thế bước dài mỗi hướng cho từng anh hùng và 8 tư thế mỗi
  hướng của Chiến Binh Rừng để đối chiếu. Video phát chậm cả chu kỳ trước
  và sau khi sửa ở từng hướng.
  [Video ba nhân vật](../../Assets/Screenshots/BuocDi_LenXuong_DoiChieu.mp4)
  · [Ảnh cận cảnh](../../Assets/Screenshots/BuocDi_LenXuong_DoiChieu.png).
- Validate Project đạt. EditMode có 110 bài đạt và 1 bài tích hợp đám mây
  bỏ qua vì dịch vụ kiểm thử chưa được cấu hình.

## Mở khóa qua hành trình

Hành trình mới bắt đầu với Chiến Binh Rừng. Các ô còn lại hiện mốc mở khóa
ngay tại bảng chọn. Thánh Gióng mở khi đến Lãnh Địa Vệ Thần. Sơn Tinh mở khi
đến Hang Pha Lê. An Dương Vương mở khi hạ Vệ Thần Rừng hoặc đến Hang Pha Lê.
Bản lưu cũ giữ nhân vật khởi đầu đã chọn được hỗ trợ, kể cả sau khi đổi sang
nhân vật khác rồi lưu lại. Mỗi hành trình mới dùng mốc mở khóa của chính nó.

Để trình diễn đủ bộ chiêu trên Unity Editor hoặc bản Development, đặt biến
môi trường `TOPDOWN_DEMO_UNLOCK_HEROES=1` trước khi mở game. Bản phát hành
dùng mốc hành trình. Validator kiểm tra bộ điều khiển trên prefab player,
bảng chọn trên canvas và liên kết tới đài tương tác tại Lobby.
