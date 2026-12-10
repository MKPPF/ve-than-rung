# Mở rộng Trạm nghỉ Tán Rừng

## Trong game

| Hạng mục | Cách sử dụng |
| --- | --- |
| Gian hàng Lisa | Đến gần Lisa và bấm E hoặc nhấp đúp. Chọn Đồ đi đường để mua, dùng ngay hoặc gán ô dùng nhanh. Mục Quặng & đá cho mua, trữ và tinh luyện nguyên liệu. |
| Vòng quay Lisa | Mở mục Vòng quay từ gian hàng hoặc tương tác bàn quay cạnh Lisa. Mỗi lượt giá 125 vàng. Nếu đã đầy túi, phần thưởng thuốc đổi thành 75 vàng. Vàng và thuốc sau khi nhận thưởng được lưu ngay khi bấm quay. |
| Ngựa Đường Rừng | Mua một lần với 750 vàng. Bấm M để lên hoặc xuống ngựa. Ngựa tăng 25% tốc độ chạy thường và tự xuống khi đánh, dùng chiêu, né hoặc mất HP. Quyền sở hữu theo bản lưu. |

| Mặt hàng | Giá | Tác dụng |
| --- | --- | --- |
| Thuốc hồi HP | 75 vàng | Hồi 35% HP tối đa. |
| Nước linh lực | 90 vàng | Hồi 40% mana tối đa. |
| Lương khô | 145 vàng | Hồi 30% HP và 30% mana tối đa. |
| Bùa hộ thân | 160 vàng | Giảm 30% sát thương trong 25 giây. Hiệu ứng mạnh hơn được ưu tiên khi chồng với khiên. |
| Quặng đồng | 95 vàng | Tinh luyện thành 2 Tinh hoa. |
| Quặng pha lê | 235 vàng | Tinh luyện thành 5 Tinh hoa. |
| Thạch anh tím | 415 vàng | Tinh luyện thành 8 Tinh hoa. |
| Hổ phách | 138 vàng | Tinh luyện thành 3 Tinh hoa. |

Bấm G để dùng món đã gán. Trên màn hình cảm ứng, dùng nút TƯƠNG TÁC tại các
quầy và nút hiển thị món dùng nhanh. Số lượng của từng món và lựa chọn dùng nhanh
theo bản lưu.

Tinh luyện ở quầy Lisa rồi dùng Tinh hoa trong mục Cường hóa trang bị.
Hình của tám mặt hàng nằm trong hai mục của bảng mua hàng. Hai khách đi theo
tuyến riêng, dừng gần quầy, ghé Lisa rồi rời đi.
Giao dịch của khách mô phỏng sinh hoạt trong sảnh. Vàng và túi đồ của người chơi
chỉ thay đổi qua giao dịch do người chơi thực hiện.

Lisa nâng lọ, nhìn ngang tầm mắt, rồi đưa tay ra cho khách xem. Thợ rèn
kẹp thanh thép nung trên đe bằng một tay và đập búa bằng tay kia.
Mỗi lượt có hai nhịp đập; tia lửa văng từ đầu búa lúc chạm thanh thép. Cả hai dùng
sprite đổi tư thế với mốc chân cố định. Một mảng nền tĩnh lấp chỗ nhân vật
thợ rèn cũ trong tranh sảnh. Cả hai rao hàng theo lượt khi người chơi đến
gần. Bong bóng lời rao ẩn khi mở bảng.

Bản lưu từng chọn Mỵ Châu chuyển sang Chiến Binh Rừng khi tải. Tiến trình, vàng,
vật phẩm và các kỹ năng đã trang bị được giữ.

## Tích hợp

- Builder sinh quầy Lisa, bàn quay cạnh Lisa và chuồng ngựa. Builder gắn bảng dịch vụ và cài component cưỡi
  ngựa, dùng thuốc trên prefab nhân vật. Validator kiểm tra cả ba trạm, sprite,
  trigger và liên kết UI.
- Giao dịch dùng tiến trình hiện có. Vật phẩm và ngựa được thêm dưới dạng field
  tùy chọn để save cũ vẫn đọc được. Cưỡi dùng hệ thống chuyển động và va chạm
  hiện có. Nhân vật bắt đầu ở trạng thái đi bộ sau khi chuyển cảnh hoặc tải lại.
- Builder sinh biểu tượng trong bảng mua hàng và các điểm dừng của khách.

## Tham khảo thiết kế

- Moonlighter ghép trưng bán chiến lợi phẩm với vòng lặp khám phá và đặt giá.
  Gian hàng Lisa trình bày hai nhóm hàng có hình và giá trong bảng mua hàng. [Moonlighter trên Steam](https://store.steampowered.com/app/606150/Moonlighter/)
- Travellers Rest dùng các bước khách đến, gọi món và rời đi. Lisa áp dụng nhịp
  ghé xem, giao dịch và rời quầy. [Travellers Rest Encyclopedia](https://travellersrest.wiki.gg/wiki/Encyclopedia)
- Lò rèn Stardew Valley cho khoáng sản vai trò trong chế tạo và nâng cấp công cụ.
  Lisa đưa quặng vào chính hệ Tinh hoa và cường hóa sẵn có. [Stardew Valley Wiki](https://stardewvalleywiki.com/Blacksmith)

## Kiểm thử

- Unity 6000.5.6f1 sinh nội dung hai lượt bằng `Build Complete MVP` và
  `Validate Project` đạt.
- Sau khi cất hàng vào bảng mua, cả 9 bài EditMode liên quan đến sảnh và dịch vụ
  Lisa đều đạt. Lượt EditMode toàn dự án trước đó đạt 111 bài, lỗi 1 bài và bỏ
  qua 1 bài trên tổng số 113. Bài kiểm tra
  tải lại hình Sơn Tinh ở phiên PlayMode thứ hai phát sinh lỗi khi Unity chuyển
  giữa EditMode và PlayMode. Chạy riêng cũng gặp lỗi và log ghi nhận Unity nạp
  lại assembly sau phiên đầu. Bài tích hợp cloud được bỏ qua vì môi trường
  kiểm thử chưa cấu hình dịch vụ.
- PlayMode tập trung đạt 21/21 bài. Kiểm tra mua đủ tám mặt hàng, lưu và
  tinh luyện nguyên liệu, dùng Tinh hoa tinh luyện để nâng vũ khí lên +1,
  gán và dùng nhanh, hiệu lực bùa qua chuyển cảnh, vòng quay, ngựa và lời rao.
  Các bài kiểm tra cũng xác nhận ảnh khoáng sản chỉ nằm trong bảng mua hàng
  và sảnh đã bỏ kệ mẫu, rương, đồ bày và biểu tượng món mua của khách.
- Hai khách hoàn tất tối thiểu hai lượt. Bài kiểm thử cho người chơi đứng chắn
  đường rồi rời đi, đo bước di chuyển và khoảng cách giữa hai khách, dò va
  chạm với các vật cản và cho người chơi nhấp chuột đến quầy để mở bảng mua hàng.
- Ảnh 1280 × 800 lấy từ PlayMode
  [gian hàng Lisa](../../Assets/Screenshots/Lisa_GianHangBonMon.png),
  [mục Quặng & đá](../../Assets/Screenshots/Lisa_NguyenLieuPhaLe.png),
  [quầy Lisa khi có khách](../../Assets/Screenshots/Lisa_QuayGon.png),
  [vòng quay Lisa](../../Assets/Screenshots/Lisa_VongQuayNhanThuong.png) và
  [Lisa cùng thợ rèn rao hàng](../../Assets/Screenshots/Sanh_LisaVaThoRen_RaoHang.png).

## Hình Lisa

Tạo sprite bằng ImageGen tích hợp và dùng cùng hình cho NPC và bảng giao dịch.
[LisaMerchant.png](../../Assets/Art/Generated/Characters/LisaMerchant.png)

```text
Use case: stylized concept, production game sprite. Generate one isolated full-body NPC for an original top-down 2D painterly fantasy game set in a Vietnamese woodland waystation. Lisa, an adult Vietnamese herbalist merchant, friendly alert face, dark hair gathered into a bun with a small jade pin, ivory wrap blouse, teal-green cloth apron with a modest bronze clasp and ochre sash, long rust-red skirt, carrying one small amber potion bottle at chest height and a row of tiny vials at her belt. Idle standing, both feet visible, facing viewer at a slight 3/4 angle seen from above (top-down action RPG camera about 25 degrees downward). Hand-painted cozy detailed game illustration with simplified readable silhouette and moderately chibi proportions, warm ambient lighting and grounded cloth textures. A civilian merchant with hands close to silhouette. Use real transparent alpha around the figure, no floor, shade outside the silhouette, additional scene, text, frame or watermark. Center a single sprite, small even transparent margins.
```

ImageGen tích hợp cũng tạo atlas ảnh vật phẩm. Builder cắt bốn hình theo thứ tự
thuốc HP, nước linh lực, lương khô và bùa. [Atlas hàng Lisa](../../Assets/Art/Generated/Props/LisaGoodsAtlas.png)

```text
Use case: stylized concept, production icon atlas for an original Vietnamese hand-painted top-down 2D fantasy game. Create exactly four separate hand-painted inventory item sprites in a precisely even two rows by two columns atlas on real transparent alpha. Each item centered independently within its own equal square cell with generous clear margins and no contact across cell midlines. Top left: rounded red health-potion bottle with brass shoulder band and cork. Top right: slimmer blue/turquoise spirit-tonic bottle with bamboo wrapping and stopper. Bottom left: tied leaf parcel of travel rations with a few toasted grains visible at the opening. Bottom right: flat jade protective charm with gold engraved cloud motifs, vermilion tassel and braided cord. Warm gold highlights and dark readable contours, coherent scale and brushwork, clear at 48 pixels. Ancient Vietnamese fantasy shop items, strictly no characters, props outside their own silhouettes, shadows on surrounding transparency, letters, digits, labels, UI frames, grid lines or watermark. Square atlas.
```

Bộ hình khoáng sản và đạo cụ được tạo bằng ImageGen tích hợp. [Atlas quặng và kệ hàng](../../Assets/Art/Generated/Props/LisaMineralsAtlas.png)

```text
Production Sprite Atlas for an original hand-painted cozy Vietnamese fantasy 2D top-down game. Exact equal 3-column by 2-row atlas with 6 isolated transparent cutout sprites, no dividing lines, centered with clear padding in their own cells, on genuine transparent alpha. Read left to right, top to bottom. Row 1: (1) dark bluish rock with a short copper ore seam and copper flecks, (2) striking luminous icy teal crystal ore cluster on deep rock matrix, (3) purple faceted amethyst cluster with lilac facets. Row 2: (4) honey-gold irregular amber resin nuggets with tiny botanical veins, (5) low wooden apothecary display counter with clean unobstructed flat top behind which merchandise can be staged, indigo cloth runner and bronze corners, top-down 3/4 orthographic at 35 degrees, (6) small open wood-and-brass merchant strongbox with folded cloth and a few restrained coins, also at 35 degrees. Distinct readable painterly silhouettes, muted warm outlines and material textures, detailed but simplified at small size. Each subject fills about 65 to 82 percent of its cell, artwork fully contained. No captions, lettering, atmosphere, ground, shadows outside silhouette, people, symbols, watermarks, or extra sprites. Landscape aspect ratio 3:2.
```

## Hình chuyển động quầy hàng

Các hình dưới đây được tạo bằng ImageGen tích hợp, bám theo tạo hình đang có.

- [Tư thế Lisa](../../Assets/Art/Generated/Characters/LisaMerchantPosesV1.png).
  Yêu cầu ảnh gồm bốn ô 2×2 nền trong suốt, cùng góc nhìn và mốc chân. Giữ tóc
  búi cài trâm ngọc, áo kem, tạp dề xanh và váy đỏ. Tay phải giữ lọ hổ phách
  trước ngực, nâng tới cằm, nhìn lọ ngang mắt, rồi đưa lọ ra phía khách.
- [Tư thế thợ rèn](../../Assets/Art/Generated/Characters/LobbySmithPosesV1.png).
  Yêu cầu ảnh gồm bốn ô 2×2 nền trong suốt theo nhân vật râu cam, áo xanh sẫm
  và tạp dề da trong tranh sảnh. Dùng ba khung cùng tay cầm búa cho các tư thế
  chuẩn bị, giơ búa ngang trán và đập xuống. Giữ vị trí giày và góc nhìn nhất quán.
- [Mảng nền lò rèn](../../Assets/Art/Generated/Lobby/LobbyForgeCleanPlateV1.png).
  Yêu cầu xóa người và bóng đổ trong ảnh cắt, nối lại bậc đá, rêu và nền lát.
  Giữ khung ảnh và các đồ vật xung quanh.
- [Đe nhỏ](../../Assets/Art/Generated/Props/LobbyForgeAnvilV1.png).
  Yêu cầu một đe sắt thấp trên đôn gỗ, có miếng kim loại nung màu cam.
  Dùng góc nhìn từ trên chếch trước, ánh sáng ấm và nền trong suốt.

Đã dựng lại dự án hai lượt. Validate Project đạt. EditMode đạt 123 bài
và bỏ qua một bài cần dịch vụ đám mây. PlayMode đạt cả bảy bài về chuyển
động và dịch vụ của hai quầy. Bài kiểm toàn cảnh Lobby riêng vẫn báo
lỗi zoom khi rời qua trận truyền tống.

- [Lisa đưa lọ thuốc](../../Assets/Screenshots/Lisa_HienLoThuoc.png).
- [Thợ rèn giơ búa](../../Assets/Screenshots/ThoRen_GioBua.png).
- [Thợ rèn chạm đe](../../Assets/Screenshots/ThoRen_ChamDe.png).

### Thợ rèn dùng kìm và búa

- [Bốn tư thế cầm kìm và búa](../../Assets/Art/Generated/Characters/LobbySmithTongsV2.png).
  Prompt ImageGen tích hợp yêu cầu giữ thợ rèn râu cam, áo xanh sẫm,
  tạp dề da, góc nhìn và mốc chân từ ảnh tham chiếu. Vẽ bốn ô nền trong suốt
  theo nhịp chờ, giơ búa, vung xuống và chạm thép. Tay trái giữ thanh thép
  nung bằng kìm, tay phải vung búa. Thanh thép gần như giữ nguyên vị trí,
  với đầu búa chạm mặt trên ở tư thế cuối.
- [Đe trống](../../Assets/Art/Generated/Props/LobbyForgeAnvilV2.png).
  Prompt chỉnh sửa yêu cầu chỉ xóa miếng thép màu cam đã vẽ sẵn trên đe,
  giữ hình dáng, phối cảnh, đôn gỗ và nền trong suốt.

Đã dựng hai lượt và chạy Validate Project. EditMode đạt 123 bài, bỏ qua một
bài cần dịch vụ đám mây. PlayMode đạt cả bảy bài về hai quầy. Bài kiểm hoạt
ảnh xác nhận bốn tư thế, mốc chân cố định và hai lượt tia lửa tách biệt,
cùng vị trí phát tại điểm chạm búa.

- [Giơ búa trong khi giữ thép](../../Assets/Screenshots/ThoRen_KeoThep_GioBua.png).
- [Đập thép và văng tia lửa](../../Assets/Screenshots/ThoRen_KeoThep_TiaLua.png).
