# Top-Down Game C# Source

Toàn bộ gameplay của dự án được viết bằng C# và nằm trong thư mục này.

## Chạy và chỉnh sửa

- Chọn `Top Down Game > Open Main Menu` để mở màn hình bắt đầu.
- Nếu Unity mở `Untitled` với nền xanh, đó là scene trống, không có nghĩa mất
  dữ liệu game. `TopDownEditorStartup` tự mở MainMenu một lần mỗi phiên khi chỉ
  có một scene tạm sạch. Không tự đóng scene có thay đổi chưa lưu, scene thật,
  phiên nhiều scene hoặc batch test. Với `Untitled*`, dùng `Open Main Menu` và
  kiểm tra hộp thoại lưu trước khi quyết định bỏ scene tạm. Không cần build lại.
- Chọn `Top Down Game > Edit Map01` để mở map chính và tự căn Scene View.
- Chọn `Top Down Game > Validate Project` để kiểm tra scene đích, Build Settings,
  catalog và reference bắt buộc trước khi playtest/build.
- Trong game: WASD/phím mũi tên hoặc chuột trái để di chuyển,
  chuột phải/J đánh cận chiến. Đã khôi phục tự đánh mặc định và tương tác nhấp đúp.
  Click bắn thử nghiệm đã tắt trong builder; không thay đổi bộ bước đi V11.
  Space/nút dưới gamepad để né đòn; Q/E/R/F dùng kỹ năng, E tương tác, I mở hành trang và Esc tạm dừng.

## Sinh lực và mana

- Chiến dịch bắt đầu với 100 HP, 100 mana và hồi 8 mana mỗi giây. Tiếp tục và
  chuyển vùng giữ HP/mana đã lưu. Sau khi gục, lần vào lại hồi đầy HP và mana.
- Bản lưu thử nghiệm cũ được chuyển một lần về mức chiến dịch và giữ vàng,
  XP, trang bị, kỹ năng và vùng đã mở. Bản ghi gốc được giữ ở bản sao lưu khi chuyển.
- Để trình diễn với 50.000 HP, 25.000 mana và hồi 400 mana mỗi giây, khởi động
  Unity Editor hoặc bản Development với đối số `-topDownDemoVitals`. Chế độ này
  dùng nhóm PlayerPrefs riêng `TopDownGame.Demo.*`.

## Chuẩn bị trình diễn đồ án (10/09/2026)

- Sửa mất chữ sau build: builder tạo sẵn toàn bộ dấu tiếng Việt trong font chính
  dạng static. `Prepare Vietnamese Font` có thể tạo lại riêng font; build guard
  ngăn đóng gói nếu thiếu ký tự. Xem `Docs/Verification/VIETNAMESE_FONT_VERIFICATION.md`.

- Menu chính có hướng dẫn tiếng Việt; menu tạm dừng mở lại cùng bảng hướng dẫn.
- Chơi mới khi đã có save phải xác nhận; Hủy/Esc giữ nguyên tiến trình.
- Bỏ tự cấp 2.000.000 vàng lúc khởi động. Không trừ vàng trong save cũ;
  lần mở đầu không tự tạo save, Chơi mới vẫn bắt đầu với 2.500 vàng.
- Pause, hướng dẫn và màn thua quản lý khóa input bằng GameplayState;
  đóng hướng dẫn từ Pause không tự tiếp tục game.
- Những bảng này được ghép bởi controller runtime, giống UI trang bị hiện có;
  không sửa tay scene và không cần chạy builder vì không đổi content/builder.
- Đợt chuẩn bị này giữ cấu hình HP/mana thử nghiệm của bản demo. Xem mục
  Sinh lực và mana để biết cấu hình chiến dịch hiện tại.

## Rà soát giao diện và luồng chơi (22/10/2026)

- `HudUtilityLayout` giữ launcher ở canvas root, chuẩn hóa nút 300×54 và cỡ
  chữ 24; tăng local scale khi CanvasScaler nhỏ hơn 0,7. Controller cũ tiếp tục
  sở hữu callback và bộ đếm. Lobby không còn thu launcher xuống 76%.
- Tab / View vào hoặc rời nhóm nút HUD. Navigate/Submit dùng action của UI module;
  `GameplayState.ConsumeNavigationInput` chặn world input đúng frame đã dùng cho
  HUD, không tạo PauseOwner và không đổi timeScale. Bảng modal vẫn khóa nền và
  trả focus như cũ. Tự đánh/tự nhặt/cử chỉ giữ trạng thái riêng.
- Thẻ Lobby, hướng dẫn tương tác và né được tăng cỡ chữ. Minimap có tên vùng
  hai dòng, tên Lobby tiếng Việt và bốn chú giải marker; graphics không nhận click.
  Trạng thái camera cử chỉ nằm trong HUD; overlay dự phòng chỉ hiện khi thiếu HUD.
- Kiểm chứng và giới hạn của đợt này: `Docs/Verification/HUD_UTILITY_VERIFICATION.md`.

- Menu chính, Pause và màn thua dùng khung tối viền đồng, tự vừa màn hình.
- Cài đặt dùng chung từ menu/Pause: bốn âm lượng tiếng Việt, phần trăm,
  chế độ màn hình và độ phân giải. Đổi hiển thị cần xác nhận trong 15 giây;
  đóng hoặc hết hạn sẽ hoàn tác. Editor không đổi kích thước cửa sổ Game.
- Menu con khóa navigation nền và trả focus khi đóng; đóng từ Pause không resume.
- Kho dùng GameplayState, có cuộn và chỉ rõ thao tác tháo/cất đồ đang mặc.
- Nhận kỹ năng thưởng dùng modal chung, bỏ lựa chọn đã tối đa, chặn submit lặp
  và lưu ngay. Builder/validator bảo vệ catalog kỹ năng phần thưởng trong scene.
- Cường hóa cũng đóng bằng Esc. Cài đặt tách khỏi progress; test dùng key riêng.
- Đợt menu/kho/phần thưởng đạt 77/77 EditMode, 93/93 PlayMode và validator
  sau hai lượt builder; đã kiểm tra ảnh 16:9, 16:10 và 4:3.
- Trạng thái test/ảnh và backlog còn thiếu: `Docs/Verification/UI_FLOW_REVIEW_2026-10-22.md`.

## Khôi phục save không đọc được (U5)

- `ProgressSnapshot` parse/validate/migrate v1 vào DTO độc lập rồi mới áp dụng.
  Primary rỗng/lỗi không bị xóa hoặc ghi đè bằng autosave. `.Backup` giữ lần lưu
  hợp lệ khác gần nhất, không bị đẩy mất bởi save giống hệt.
- Menu tự thông báo và xem trước cấp/vàng nếu backup hợp lệ. Để sau/Esc giữ dữ liệu;
  khôi phục cần xác nhận, kiểm tra lại revision và ở lại menu cho người chơi Tiếp tục.
  Primary mới hợp lệ được ưu tiên; backup thay đổi phải xem/xác nhận lại.
- Chơi mới khi có primary/backup cần xác nhận, reset cả hai về campaign mới.
  `.Unreadable` giữ nguyên raw primary lỗi của sự cố gần nhất đã giải quyết.
  Backup vẫn nằm trong PlayerPrefs, không phải bản sao ngoài máy/chống mất điện.
- Chặn callback nền/lặp/panel cũ, trả focus khi đóng; menu tăng chữ phụ/hướng dẫn
  lên 20 để đủ 14 pixel trong ba tỷ lệ đã kiểm tra. Không đổi builder/content.
- Bằng chứng và giới hạn: `Docs/Verification/SAVE_RECOVERY_FLOW_VERIFICATION.md`.

## Vệ Thần Rừng và đạn qua map (23/10/2026)

- Boss hủy routine/signature/quán tính/vòng báo/tư thế cũ khi chết, disable hoặc
  reset; giữ Dead và cho phép bắt đầu windup mới sau reenable.
- Slam/radial khóa tâm/gốc phóng theo vòng báo, animation dùng đúng mốc windup.
  Slam hất lùi ra xa tâm impact đã báo dù caster bị dời. Có nhịp hồi phục trước
  khi đuổi lại. Charge chốt vòng báo điểm đáp theo collider từ Rigidbody,
  di chuyển bằng FixedUpdate/MovePosition và hủy nổ khi bị cản/hất lệch; giữ
  quãng đường nominal của impulse cũ. Marker giữ tới khi đáp/hủy, ưu tiên không
  bị impact VFX thu hồi khi pool đầy. Chi tiết:
  `Docs/Verification/FOREST_GUARDIAN_CHARGE_VERIFICATION.md`.
- VFX vòng báo có owner tùy chọn, reset khi dùng lại; biên vùng giữ nguyên trong
  windup. Ancient Quake không tạo nhịp echo/hazard mới sau khi boss chết.
- Pool đạn thu hồi shot theo Scene lúc Launch khi scene đó unload. Đạn/hazard
  đã phóng trong cùng scene kiểm tra Unity null trước khi truy cập caster.
- PlayMode dùng bản sao cấu hình input và tạm tắt thiết bị native trong từng
  bài để phím mô phỏng không lệ thuộc focus Game View; callback khôi phục cả
  settings/flags/thiết bị sau test. Không đổi thiết lập input khi chơi thường.
- Kiểm chứng và phần boss/cảnh vật còn mở:
  `Docs/Verification/FOREST_GUARDIAN_FLOW_VERIFICATION.md`.

## Đền Kỹ Năng Map03 (23/10/2026)

- Builder đầy đủ tạo 8 Cung Thủ và 4 Pháp Sư làm seed cho population; spawner
  bổ sung tới 18 con bằng pool 26. Dùng 21 anchor đặt trong hành lang, không
  mở rộng hướng tâm qua tường. Điểm seed không trùng rương hoặc sát mép tường.
- `additionalSpawnPoints` mặc định rỗng cho map khác; giữ guard ngoài camera,
  cách người chơi ít nhất 7 đơn vị và kiểm tra overlap khi hồi sinh.
- Validator từ chối vùng săn thiếu/tắt spawner hoặc không có seed hoạt động
  với EnemyData/EnemyHealth hợp lệ. Map boss giữ quy tắc riêng.
- Tên quái, biến thể và di vật hiển thị tiếng Việt; id lưu/catalog giữ nguyên.
- Thanh máu tái sử dụng child runtime đã clone khi prewarm pool, tránh tạo hai
  thanh/nhãn chồng nhau; bật lại luôn cập nhật tên/cấp từ profile của chính quái.
- Kiểm chứng đường đi, loot, hồi sinh, rương và cửa boss:
  `Docs/Verification/MAP03_HUNTING_FLOW_VERIFICATION.md`.

## Cửa chuyển vùng (U5)

- Builder gắn MapData đích cho cửa chiến đấu; biển và lời nhắc dùng cùng tên/cấp
  tiếng Việt. Cửa về Lobby hiển thị Trạm nghỉ Tán Rừng. Validator chặn metadata
  thiếu hoặc sai id; các cửa vẫn mở theo thiết kế săn quái, không cần dọn map.
- MapDoor kiểm tra khoảng cách vật lý, nhân vật sống/hoạt động, trạng thái cửa,
  scene và modal trước khi TryLoadScene chụp tiến trình. Mở vùng mới khi đến nơi
  qua SetSafeRespawn hiện có; hủy fade không mở vùng sớm.
- Fade giữ quyền input/pause bằng GameplayState, chặn chuyến lặp; disable dọn
  coroutine/độ mờ/loading. Lobby bàn giao input sau nghi thức và phục hồi nếu fade
  bị ngắt. Lời nhắc có nền tối, không nhận click và chỉ hiện khi có nội dung.
- Kiểm chứng, ảnh ba tỷ lệ và giới hạn: `Docs/Verification/MAP_TRANSITION_FLOW_VERIFICATION.md`.

## Hồi phục sau thất bại (U5)

- `GameOverUI` nhận lần gục thật, khóa gameplay và gọi
  `GameProgressManager.CaptureDefeatedPlayer`. API chụp cấp/XP/vàng/tiềm năng,
  loadout, kỹ năng và trạng thái manager hiện tại; lưu HP/mana hồi đầy cho lần
  vào tiếp theo. Avatar đang gục vẫn chết; không hồi sinh ngay trong scene cũ.
- Ba lựa chọn: thử lại khu vực ở điểm xuất phát; về thẳng Lobby chuẩn bị; về
  MainMenu rồi Tiếp tục ở Lobby. Cả ba cùng dùng checkpoint mới, giữ tiến trình
  đã nhận. Schema/key save và thông số combat không thay đổi.
- Callback chỉ chạy khi màn thua đang mở, component hoạt động và không bị modal
  khác chặn; mỗi lần rời chỉ lên lịch một scene load. Disable dọn focus/pause;
  enable lại khi avatar còn chết khôi phục màn thua.
- Bằng chứng, ảnh và giới hạn: `Docs/Verification/RECOVERY_FLOW_VERIFICATION.md`.

## Hướng dẫn lần đầu (U4, đã kiểm chứng binding hiện tại)

- Chơi mới tự mở sáu bước ở Lobby; không tự chuyển bước hoặc ẩn theo thời gian.
- Quay lại/Tiếp theo/Bỏ qua bằng chuột hoặc navigation; Esc tương đương Bỏ qua.
- Bỏ qua/hoàn tất lưu ngay `tutorialCompleted`; Chơi mới đặt lại, Tiếp tục giữ.
- Save v1 cũ chưa có trạng thái tutorial được migrate là đã xem, giữ tiến trình.
- Hướng dẫn ở MainMenu/Pause có nút xem lại từng bước; xem lại không sửa save.
- Đóng scene/disable panel giữa chừng không được tính là người chơi bỏ qua.
- Builder tạo `FirstEntryTutorial` cùng reference; validator kiểm tra reference.
- Đã dựng hai lượt, validator đạt, 77/77 EditMode và 105/105 PlayMode đạt,
  có 18 ảnh cho sáu bước × ba tỷ lệ. Bước 2 đã được cập nhật và kiểm tra lại cùng G1: Space/nút dưới gamepad để né, miễn đòn trực tiếp 0,18 giây đầu.

## Âm thanh (U1)

- Builder gắn nhạc dàn nhạc theo scene, tiếng gió nền cho trạm và rừng.
  Map01–03 giữ nhạc đang phát. Music và Ambient chuyển dần khi đổi cảnh.
- Kỹ năng thường và chiêu riêng phát từ thời điểm vung, phóng, chạm hoặc
  áp dụng hiệu ứng. Đổi ô Q/E/R/F vẫn giữ tiếng của kỹ năng.
- Kiếm xoay phát một tiếng va mỗi nhịp trúng. Nỏ phát ở nòng, tiếng cắm ở
  điểm tiếp xúc. Quái phát tiếng ra đòn sau windup và tách riêng cung, phép.
- Tác phẩm, giấy phép và cách biên tập nằm trong
  [danh mục âm thanh](../../Tools/GameAudio/README.md).

## Chọn vùng truyền tống (U5)

- Tên/cấp đề nghị lấy từ MapData do builder gắn vào LobbyPortal; validator kiểm
  tra catalog null/trùng/thiếu. Tên vùng hiển thị tiếng Việt, giữ nguyên scene id.
- Mỗi thẻ có ba dòng tên/cấp/trạng thái; mở vùng mới qua cửa ra vùng trước.
- Mặc định chọn Ở lại sảnh, khóa navigation mọi canvas nền và trả focus khi đóng.
- Hai lượt builder + validator đạt; toàn bộ 107/107 PlayMode đạt, gồm hai bài
  chọn vùng và bộ regression menu/tutorial/audio. Sáu ảnh khóa/đã mở ở ba tỷ lệ.
- EditMode trên source cuối đạt 77/77; Editor trả về MainMenu, không ở Play.

## Lò rèn (U5, đã kiểm chứng)

- Chọn đồ không dựng lại card hoặc làm mất focus; navigation chỉ ở trong lò rèn,
  Esc trả focus về Lobby. Card ngoài viewport tự cuộn vào khi nhận focus.
- Đổi ưu đãi chuyển sang món khác khi còn lựa chọn, lưu phí 100 vàng ngay;
  không thu phí khi mỗi nhóm còn tối đa một món chưa sở hữu.
- Vàng thay đổi cập nhật nút/giá ngay; mua tự trang bị, trang bị món đã có miễn
  phí. Cửa hàng đóng không nhận lệnh mua/đổi lượt.
- Màn hình hẹp dưới tỷ lệ 1,5 dùng hai cột hàng hóa/chi tiết để tăng cỡ hiển thị;
  màn hình rộng giữ chân dung thợ rèn. Tên dài trên thẻ được chia hai dòng.
- Năm test tập trung đạt, gồm kiểm tra từng món của cả năm nhóm và ảnh 14 trạng
  thái/tỷ lệ. Toàn bộ 77/77 EditMode, 111/111 PlayMode và validator đạt;
  kết quả/giới hạn ở báo cáo UI 22/10/2026.

## Hành trang và cường hóa (U5, đã kiểm chứng)

- Hành trang giữ ô đồ/focus khi chọn, lọc, sắp xếp hoặc equip/unequip; nhóm trống
  xóa chi tiết. Ô có focus được cuộn vào vùng nhìn thấy, kể cả sau sắp xếp.
- Màn hình hẹp có Túi đồ / Nhân vật & Chỉ số, chi tiết đồ ở bên phải; màn rộng
  giữ ba cột. Bảng chỉ số đủ sáu dòng, giữ các số chiến đấu hiện có.
- Cường hóa có năm thẻ chọn bằng chuột, navigation hoặc 1–5; xem trước chỉ số,
  sức mạnh, phí và Tinh hoa còn lại/thiếu. +20 và ô trống có thông báo riêng.
- U/nút nâng cấp chỉ thực hiện một lần mỗi frame; kết quả được lưu qua API sẵn
  có. I/nút Mở hành trang chuyển từ cường hóa sang túi đồ khi cần trang bị món.
- Hai bảng khóa navigation nền, trả focus khi đóng, dọn panel/launcher và khóa
  modal khi disable/destroy; controller tắt không được tự mở lại.
- Sáu test mới đã đạt; 77/77 EditMode, 117/117 PlayMode và validator đạt trên
  source của đợt hành trang/cường hóa. Có 23 ảnh ba tỷ lệ, xem báo cáo UI.

## Kỹ năng và tiềm năng (U5, đã kiểm chứng)

- Hai bảng có focus mặc định, khóa navigation nền, trả focus và cleanup theo
  vòng đời; thẻ kỹ năng giữ nguyên khi trang bị/tháo/nâng cấp.
- Mũi tên/Enter dùng navigation/Submit; 1–4 chọn ô, U nâng kỹ năng, Backspace
  tháo. Nâng cấp/cộng điểm chỉ thực hiện một giao dịch mỗi frame, giữ API save.
- Khung gọn 1440×1080 tăng cỡ hiển thị ở 4:3; tiềm năng có bốn thẻ 2×2.
- Sửa tutorial: mua ở lò rèn tự trang bị, I để đổi/tháo. Source cuối đạt 77/77
  EditMode, 122/122 PlayMode và validator; Console 0 lỗi. Có 15 ảnh mới và 18
  ảnh tutorial được render lại. Chưa nghiệm thu đầy đủ bản Windows/accessibility.

## Né đòn (G1, đã kiểm chứng kỹ thuật)

- Space/nút dưới gamepad né tám hướng; đứng yên dùng hướng nhìn cuối, đang đi
  theo click dùng hướng di chuyển. Né hủy đường click, nhận điểm đi mới sau đó.
- 0,28 giây, 0,18 giây đầu miễn sát thương trực tiếp, hồi 1 giây; độc đang có
  vẫn tick. Dùng MovePosition/cast-and-slide, giữ collider; pause đóng băng đồng hồ.
- Khóa đánh/cast/tương tác trong né; không né khi đang attack/cast, nhập chữ,
  chết hoặc modal. Nút gamepad Submit ưu tiên UI khi focus launcher.
- HUD hiển thị Sẵn sàng/Đang né/Hồi; builder gắn reference, validator kiểm binding.
- Builder hai lượt, validator 0 lỗi, 78/78 EditMode và 130/130 PlayMode đạt;
  Console 0 error, 18 ảnh Lobby/Map01 ở ba tỷ lệ. Test dùng save key riêng.
- Còn đánh giá cảm giác/tư thế trong combat thật; xem
  `Docs/Verification/DODGE_FLOW_VERIFICATION.md`. HUD chiến đấu đã được thu gọn và bổ sung số HP/mana trong đợt U5 bên dưới.

## HUD chiến đấu (U5, đã kiểm chứng)

- Tên vùng tách cấp đề nghị/số quái; hiển thị số máu/mana trên thanh, cấp/XP và
  vàng/Tinh hoa bằng tiếng Việt. Khung boss giữa cạnh trên có số máu.
- Thanh bốn skill giữa cạnh dưới gọn 596×180, mỗi ô có icon/phím/tên hai dòng,
  hồi chiêu bằng số, thiếu mana, sẵn sàng hoặc ô trống nhắc K để trang bị.
- Các graphic hiển thị không ăn click đi, modal vẫn vẽ phía trên và sở hữu focus.
- Bốn bài tập trung đã đạt, gồm 30 ảnh sáu map/ba tỷ lệ và các trạng thái skill;
  78/78 EditMode, 134/134 PlayMode, validator đạt và Console 0 lỗi. Chi tiết ở
  `Docs/Verification/COMBAT_HUD_VERIFICATION.md`.
- Đây là UI runtime, không thay builder, scene, save hoặc cân bằng combat.

## Phản hồi combat và cài đặt (U3 đã kiểm chứng; U2 còn Windows)

- Đòn player trúng enemy trong khung hình dừng nhịp 35 ms (chí mạng 55 ms),
  mỗi đợt tối đa 65 ms và có recovery; không để multi-hit đứng game liên tục.
- Camera follow giữ vị trí gốc riêng, chỉ cộng offset rung nhỏ khi đòn nặng,
  direct hit vào player, dậm/lao boss và AoE thiên thạch/sét. Pause, cinematic,
  mất target, disable hoặc tắt rung trả offset về zero; vẫn kẹp bounds map.
- Settings từ MainMenu/Pause có Rung camera và Dừng nhẹ khi trúng độc lập,
  lưu ngay bằng key Feedback riêng. Chơi mới không reset; test dùng key Tests.
- GameplayState cùng quản lý pause/hitstop. Mở menu hủy hitstop; tắt service
  hoặc hết timer không resume sau lưng một modal khác. UI dùng unscaled time.
- Poison/periodic damage, hit bị né và damage ngoài màn hình không hitstop.
- Bảy test tập trung đạt, 78/78 EditMode, 141/141 PlayMode và validator đạt;
  Console 0 error/timeScale=1. Có 12 ảnh cài đặt ba tỷ lệ; giới hạn ở
  `Docs/Verification/COMBAT_FEEDBACK_VERIFICATION.md`. Không đổi builder/save/balance.

## Điều khiển cử chỉ tay (AI1, đang kiểm tra)

Tool Python ở `Tools/HandGestures`: tải tọa độ HaGRID, thu webcam, train MLP và
chạy suy luận. Unity nhận UDP localhost khi bật nút TAY [F8] trên HUD. Camera
V2 tự chọn tay di chuyển; ngón trỏ chỉ bốn hướng hoặc xòe tay dịch khỏi tâm
(tự hiệu chỉnh sau 0,6 giây). Tay còn lại dùng Q/E/R/F; H trong camera đổi vai.
ACK từ Unity hiển thị đã kết nối/mất focus/menu/chưa vào game trên camera/HUD.
Không cần sửa scene/prefab hay chạy builder để gắn bridge.
Xem `Docs/Design/HAND_GESTURE_CONTROL.md` để cài đặt, train và hiệu chỉnh camera.

## Bật/tắt tự đánh và tự nhặt

- HUD tại Lobby và map chiến đấu có hai nút dưới nhóm hành trang/kỹ năng:
  **TỰ ĐÁNH [T]: BẬT/TẮT** và **TỰ NHẶT: BẬT/TẮT**.
- Tắt tự đánh ngăn các lượt đánh/kỹ năng tự động tiếp theo; vẫn dùng J/chuột
  phải, Q/E/R/F và cử chỉ tay bình thường. Phím T đồng bộ với nút trên HUD.
- Tắt tự nhặt ngừng hút và tự nhận chiến lợi phẩm/vật phẩm, kể cả khi chạm
  vào đồ. Đứng gần và nhấn E hoặc nhấp đúp để nhặt thủ công.
- Hai lựa chọn giữ qua chuyển map trong phiên chơi; bắt đầu phiên Play/game
  mới trở về mặc định bật. Không ghi thêm vào save tiến trình.
- Nút được tạo bằng runtime UI như các launcher hiện có; không cần chạy lại
  builder cho scene đã tạo. Kiểm tra: `Docs/Verification/AUTOMATION_CONTROLS_VERIFICATION.md`.

## Chạy kiểm thử

- Mở `Window > General > Test Runner` để chạy EditMode và PlayMode test.
- Test nằm trong `Assets/Tests/EditMode` và `Assets/Tests/PlayMode`.
- Chạy command line bằng Unity với `-runTests -testPlatform EditMode` hoặc
  `-runTests -testPlatform PlayMode`; thêm `-testResults <path.xml>` để lưu báo cáo.
- Test command line tự dùng PlayerPrefs key `TopDownGame.Tests.*` và dọn sau khi
  chạy, không đọc/ghi save `TopDownGame.Progress.v1` của người chơi.
- Khi builder thay đổi, chạy `Build Complete MVP` hai lần rồi chạy validator và
  cả hai test suite để kiểm tra idempotence/regression.

## Trang bị

- Hành trang có 6 ô. Ô Linh Thể dành cho hiệu ứng ngoại hình, đeo cùng dây chuyền.
- Nhấn vật phẩm trong túi để mở khung chi tiết, sau đó dùng nút `TRANG BỊ`;
  chọn món đang mặc và nhấn `THÁO TRANG BỊ` để gỡ ra.
- Màn nhân vật chia ba cột: trang bị đang dùng, túi đồ có bộ lọc và khung
  chi tiết/so sánh chỉ số.
- Trang bị có độ hiếm, màu nhận diện và Điểm Sức Mạnh. Khung nhân vật hiển thị
  tổng Máu, Sát thương, Giáp, Tốc chạy, Chí mạng và Hồi chiêu.
- Lò rèn bán 40 trang bị và 5 Linh Thể thuộc các hệ Lửa, Băng, Sét, Mộc, Hư Không.
  Mua ở nhóm LINH THỂ, đổi hoặc tháo trong Hành trang (I) > Phụ kiện.
  Mỗi người đeo một Linh Thể để hiện hiệu ứng xoay quanh mình.
  Rương đồ cho phép cất/lấy vật phẩm.
- Mua, trang bị, tháo và chuyển đồ qua rương đều được lưu ngay.
- Hành trang/lò rèn dùng khung 1920×1080 tự thu vừa canvas, giữ toàn bộ nút
  trong màn hình 16:9, 16:10 và 4:3; danh sách có thanh cuộn kéo được.
- Lò rèn chia 6 nhóm, ghi rõ giá ưu đãi, đồ đang dùng và trạng thái thiếu vàng;
  không đổi ưu đãi khi đã sở hữu toàn bộ catalog.
- Chi tiết hành trang và chỉ số ở lò rèn tính cả cấp cường hóa. Tổng tốc độ
  hồi chiêu hiển thị theo phần trăm (100% là tốc độ cơ bản).
- Khi mở hành trang/lò rèn, game tạm dừng và khóa đánh/kỹ năng/tương tác;
  Esc chỉ đóng cửa sổ, không đồng thời mở menu tạm dừng.

## Vòng chơi hiện tại

Wildlife Detail V2: cá Lobby/Map02 thêm mang, mắt đôi, vây ngực, mảng màu và
vảy sáng; chim Lobby có chân/mỏ/lông rõ hơn, gập cánh lúc đậu và xòe lúc bay.
Giữ số lượng, vùng bơi và save. Đây là hình nhiều lớp theo phong cách wildlife
hiện có, không phải bộ sprite vẽ tay mới. Xem `Docs/Verification/WILDLIFE_DETAIL_V2_VERIFICATION.md`.

Truyền tống V10: tia sáng song song thẳng đứng, không thu vào tâm ở phía trên;
hạt sáng bay theo đường thẳng thay xoắn vào trong. Giữ màu, vòng sáng và thời
gian chuyển map. Kiểm thử: `Docs/Verification/TELEPORT_STRAIGHT_V10_VERIFICATION.md`.

Sân Lobby V1: thêm ba lữ khách áo xanh lá/đỏ đất/tím đi theo vòng ngắn, tăng
giảm tốc và nghỉ lệch nhịp, nhường người chơi ở phía trước. Dùng lại hình bước
chân hiện có, không phải NPC vẽ mới. Không chiến đấu/tương tác/save/collider.
Hai cụm thùng hàng–đèn trang trí mép sân có footprint nhỏ. Xem
`Docs/Verification/LOBBY_VISITORS_V1_VERIFICATION.md` cho kiểm thử và giới hạn.

Tiềm năng/Kỹ năng V2: bảng tối viền đồng giống Hành trang, tự thu vừa màn hình.
Tiềm năng có bốn thẻ chỉ số; Kỹ năng có danh sách hình, hình lớn và icon ở bốn
ô Q/E/R/F, chọn/trang bị/tháo/nâng cấp bằng chuột hoặc phím cũ. P/K/Esc đóng;
pause/input qua GameplayState, giữ chi phí và save API. Không tự mở khóa chiêu.
Xem `Docs/Verification/PROGRESSION_UI_V2_VERIFICATION.md` cho ảnh và kiểm thử.

Map02 Clarity V2: tăng tương phản chi tiết độ sáng có giới hạn, chỉ trên tranh
Map02, không đổi ảnh/camera/quái/save. Không phải thêm độ phân giải hoặc vẽ lại.
Kiểm thử và ảnh so sánh: `Docs/Verification/MAP02_CLARITY_V2_VERIFICATION.md`.

Vườn dưới Lobby: `LobbyGardenWildlife` bổ sung 6 bướm xanh/tím/hồng và 3 chim
nhỏ bay–đậu giữa các vị trí do builder khai báo. Giữ cá và bướm vàng cũ;
không collider/thưởng/save, dừng khi pause. Trạng thái kiểm tra ở
`Docs/Verification/LOWER_GARDEN_WILDLIFE_VERIFICATION.md`.

Restored V1 (10/09/2026): Lobby và Map02 chuyển sang tranh phục hồi Real-ESRGAN
đã được người dùng duyệt, lần lượt 6476×3884 và 6144×4096. Builder giữ nguyên
pixel với cap 8192, không nén/mipmap/CPU copy; nước Lobby lấy cùng ảnh mới.
Giữ world bounds, collider, camera, tương tác, quái và cá. Map02 giữ màu V5,
bỏ sharpen phụ. Tranh gốc vẫn được lưu; các tên V7/V4 dưới đây là lịch sử bố cục.
Xem `Docs/Verification/SCENERY_RESTORED_V1_VERIFICATION.md` cho trạng thái kiểm thử thực tế.

Sảnh dùng cảnh Trạm nghỉ Tán Rừng, dựng bởi builder từ
`Art/Generated/Lobby/WoodlandWaystationV7_GardenPond.png`. Sân đá là vùng đi lại;
nhà, bờ suối và hàng cây phía ngoài bị chặn bằng 18 đoạn collider. Camera được
giới hạn trong ảnh nền 26×15,6 đơn vị, không ảnh hưởng camera các combat map.
Thợ rèn là nhân vật tĩnh vẽ trong nền, có đối tượng tương tác riêng. Lò rèn,
kho đồ, cổng Map01 vẫn hoạt động như cũ. HUD gọn riêng chỉ dùng tại Lobby.

Hiệu ứng sảnh V4: LobbyWaterFlow phủ lớp nước biến dạng nhẹ đúng lòng suối/thác,
bọt trôi và giọt nước ở chân thác; LobbyFireEffects thêm ngọn lửa mềm, tàn lửa
và khói ở lò rèn/lửa trại. Dùng thời gian gameplay nên đứng yên khi pause.
Hiệu ứng có số object cố định, không collider; mesh/material/texture riêng được
dọn khi rời scene. Tranh gốc và đường đi vẫn giữ nguyên.
LobbyWildlife có 10 cá lớn hơn với 5 màu, nhảy luân phiên kèm vòng nước,
6 bướm và 7 lá rơi nhẹ. V7 mở rộng ao và căn lại bờ chặn/nước/vùng cá bơi;
loại 5 cư dân của V6, chỉ giữ thợ rèn, thay bằng vườn hoa rực rỡ và cây ven ao.
Lửa trại cũ được thay bằng vườn, hiệu ứng lửa chỉ còn ở lò rèn.
Các sinh vật là chi tiết trang trí, không collider, không phần thưởng hay tương tác.
Chuyển động được giới hạn theo vùng builder khai báo và dừng khi pause.

Truyền tống trận: bỏ sprite cổng đứng tại Lobby, dùng vòng đá sẵn trong tranh.
Đứng trong tâm trận khoảng 1,15 giây để mở bảng chọn 6 vùng, chỉ vùng đã mở khóa
mới chọn được. Esc/Ở lại sảnh đóng bảng; E mở lại hoặc bước ra rồi vào lại.
Khi chưa chọn vùng, ánh mặt đất/rune nằm dưới nhân vật. Khi chọn nơi đến,
V9 đóng bảng chọn, khóa input nhưng không pause, camera lùi ra 18% trong
giới hạn tranh, tia sáng và hạt sáng bốc lên quanh nhân vật trong 3 giây.
Sau đó mới capture save và gọi chuyển scene/fade có sẵn. Chọn lặp bị chặn;
nhân vật chết, ra ngoài trận hoặc portal bị tắt sẽ hủy và trả camera/input.
V8 căn tâm trận theo tranh V7 tại (8,73; -0,20), vòng khắc elip bán kính
(1,22; 0,87), viền ngoài (1,95; 1,44). V9 bật lại toàn bộ vòng ngoài,
cả hai vành có vệt sáng chạy, sáng mạnh hơn khi chuẩn bị rời sảnh.
Không đổi thời gian mở bảng chọn, điều kiện mở khóa vùng hay schema save.
Bước ra trước khi đủ thời gian sẽ hủy; pause/menu dừng tiến độ. Tranh V3 gốc
vẫn được giữ; V7 chỉ chỉnh bờ trái theo ao lớn, các trạm giữ nguyên.

Map01 V8 bỏ lớp tranh toàn-map EmeraldSanctuary. Nền đất rêu dùng ô ảnh
Map01_MossSoilV8 lặp theo tọa độ thế giới mỗi 6 đơn vị, pha lớp thứ hai để
giảm lặp; không phóng ảnh nhỏ phủ cả map. Đường đi sáng hơn nền rừng, ranh giới
đá rêu thấp xen cây và cụm cây lớn ngoài vùng đi. Giữ graph, collider, địch,
rương, cửa Map02, nest slime và tiến trình. Mọi nội dung do builder tạo.

Chất lượng nền: Lobby/Environment dùng Bilinear thay Point để giảm ô pixel
khi phóng. Tranh toàn Map01 dùng Clamp/cap 4096, nền lát vẫn Repeat.
Đây là cải thiện lấy mẫu, chưa phải ảnh 4K: ảnh gốc vẫn Lobby 1619×971,
Map01 1484×1060. Không đổi zoom/collider hoặc upscale file giả.

Map02 V4 — Tàn Tích Suối Ngọc thay bản V3 người dùng không ưng ý. Tranh
`Map02_AncientWoodlandV4` phủ vùng 36×24, có trại Goblin, đền cổ, hồ thác và
cầu qua suối. Va chạm được vẽ theo đường đi trên tranh trong phần builder
`TopDownGameBuilder.Map02.cs`; không còn viền đá/cây lát kiểu mê cung.
Camera giới hạn trong tranh, lửa trại và nước có hiệu ứng chạy theo thời gian
gameplay. Vị trí cũ ngoài vùng hợp lệ được đưa về cửa vào, không reset save.

Goblin dùng Vòng Sườn Truy Kích + Ảnh Bộ Song Trảm: vòng sườn, truy đuổi vị
trí vừa thấy, lao bằng vật lý, hai nhịp chém có cảnh báo riêng rồi rút lui.
Cung thủ dùng Đổi Chốt Né Bắn + Vũ Tiễn Phong Tỏa: chọn vị trí bắn có tầm
nhìn, bật lùi khi bị áp sát, mưa tên khóa vùng rơi 0,95 giây trước sát thương.
Hai bộ AI tự quản lý hành động, không cộng thêm chiêu signature cũ lên cùng
chu kỳ. `ForestNavigation` chia sẻ lưới tránh vật cản, `ForestPathAgent` lưu
góc đường riêng cho từng quái. Giữ 8 Goblin + 4 cung thủ đặt sẵn, mục tiêu
quần thể 16, cấp 8–20 và 12 điểm hồi sinh có kiểm tra. Không có sprite bước
chân bốn hướng mới; animator hiện tại vẫn sở hữu hình và hướng nhân vật.
Kết quả kiểm thử/nguồn tranh/giới hạn xem `Docs/Verification/MAP02_V4_VERIFICATION.md`.

Map02 Color V5: material `Map02ColorV5` chỉnh riêng màu tranh nền (giảm vàng
ở cây/đất, bóng rừng sâu hơn, bảo vệ màu hồ). Không đổi bitmap/camera/UI hay
màu quái. Viền báo đòn đỏ cam có lớp tối bên ngoài, giữ đúng phạm vi và thời
gian chiêu. Độ nét tăng nhẹ qua shader, không phải ảnh độ phân giải cao mới.
Ảnh so sánh và kết quả kiểm tra: `Docs/Verification/MAP02_COLOR_V5_VERIFICATION.md`.

Living V6 theo phản hồi ảnh chụp: bỏ viền đen dày V5 và cạnh tam giác nối
tâm vùng chém. Cung/vòng báo đòn mảnh màu hổ phách nằm dưới actor, không
đổi sát thương hay thời gian né. `ForestFishSchool` thêm 8 cá hồ + 12 cá
sông trong 8 vùng nước do builder khai báo, tránh cầu/đá/bờ. Cá có thân,
vây, quẫy đuôi và gợn nước, dừng khi pause, không collider/loot/save. Không
thay tranh hoặc màu V5. Kiểm thử: `Docs/Verification/MAP02_LIVING_V6_VERIFICATION.md`.

Người chơi bắt đầu ở Lobby, mua/trang bị vật phẩm, đi qua các map chiến đấu,
tiêu diệt quái để nhận vàng và XP, mở rương hồi phục/lấy thưởng, học hoặc nâng
cấp kỹ năng rồi đối đầu Forest Guardian. Tiến trình, trang bị, kỹ năng, vàng,
Level và XP được lưu để dùng với nút Continue.

Sau Hang Pha Lê là `RiftMap01` — Tàn Tích Nhật Thực (Lv.50–75), gồm Rift Storm
có telegraph, Đao Phủ Hư Không, Pháp Sư Khe Nứt và Vệ Binh Hắc Diện. Catalog có
thêm Sét Liên Hoàn, Mưa Thiên Thạch và Xung Kích Hư Không. Lò rèn hiển thị ưu
đãi luân phiên -20% cho từng nhóm và cho phép đổi lượt bằng 100 vàng.

## File thường cần chỉnh

### Tung chiêu và hiệu ứng

V4 mở rộng phong cách vẽ tay cho tám chiêu ngoài Kiếm Luân: bảy sheet nguyên tố
(Thiên Lôi/Sét Liên Hoàn dùng chung nét sét), mỗi sheet 6 frame; icon atlas 3×3
thay đủ chín biểu tượng. SkillPresentationProfile giữ frame/material/pose giải phóng.
SpellVfx chọn nhánh painted khi có profile, giữ shader V2 làm fallback/gather/warning.
Thiên Lôi bỏ bolt hình học cũ khi có painted art; sét liên hoàn dùng painted link.
Nhân vật có 6 pose niệm phép mới trên nền magenta khóa màu, trái/phải mirror;
chưa phải animation đủ bốn hướng. Kiếm Luân V3 giữ nguyên.

Kiếm Luân mẫu V3: SwordComboProfile do builder tạo chứa sáu pose mới,
sáu frame vệt chém vẽ tay và cue âm thanh. Chỉ chiêu này thay vòng V2 bằng
SwordComboVisual đồng bộ từng damage beat, mirrored trái/phải; chưa có sheet
riêng trên/dưới. Actor dùng shader chroma-key nền magenta vì ảnh nguồn không
có alpha thật, slash blend cộng trên nền đen. Âm thanh tổng hợp qua SFX manager.
Chặn chiêu khác trong đủ 1,2 giây chuỗi chém; giữ sát thương/bán kính/sáu hit.
Các chiêu khác vẫn V2, không coi là hoàn thiện theo chất lượng của mẫu này.

V2: SkillManager chỉ nhận lệnh/kiểm tra tài nguyên, SkillCastController sở hữu
Ready→Windup→Release→Recovery và khóa context, các SkillBase giữ tác dụng,
SkillPresentationProfile do builder tạo định nghĩa hệ/màu/thời gian,
SpellVfx + ElementalSpell shader chỉ vẽ hiệu ứng và tự dọn material.
Chín profile được gắn trực tiếp vào SkillData. Chiêu lướt lấy đà 0,08s,
thiên thạch 0,25s, các chiêu còn lại 0,18s. Animator có chuyển trọng tâm nhỏ
trong lúc tung chiêu; không đổi thân vật lý hay hướng di chuyển.
Hiệu ứng V2 thay lớp chính của lửa, kiếm, khiên, hồi phục, thiên thạch,
hư không; băng/sét bổ sung tinh thể và đường điện. Không dùng icon UI làm VFX.
Các ghi chú ngay dưới là lịch sử V1; thông số V2 lấy từ profile.

- SkillManager khóa hướng/điểm ngắm khi bấm; lấy đà 0,12 giây trước khi gọi
  Cast, rồi thu chiêu (tổng 0,42 giây; lướt băng 0,25 giây). Không thay damage,
  range, mana cost hay cooldown trong SkillData. Mana/cooldown bắt đầu ngay khi
  nhận lệnh; chết/vô hiệu hóa trước lúc phát sẽ hủy, không hoàn lại chi phí.
- Không cho chồng chiêu hoặc đánh thường trong nhịp tung chiêu. Modal/pause dừng
  lấy đà. Animator dùng ba pose hiện có theo nhịp lấy đà/phát/thu, quay đúng hướng
  ngắm tự động thay vì luôn hướng về chuột. Không tạo thêm sprite/rig bốn hướng.
- SpellPresentation dùng sprite nhỏ: ánh tụ, vòng sóng mặt đất và tia văng thay
  đĩa sáng đặc; dư ảnh băng; vòng bảo vệ; thiên thạch bay vào trước va chạm.
  Cầu lửa có lõi nóng thay icon, sét có tia va chạm, VoidPulse co vào theo lực hút.
- Kiếm xoay giữ kích thước đã tính từ bán kính khi animation thay scale.

### Chuyển động nhân vật V11

- Prefab bật tăng tốc 60 và giảm tốc 90 đơn vị/giây²: vẫn đi bốn hướng, không
  phanh lại ở mỗi góc đường chuột và dừng chính xác tại đích.
- Animation đi lấy quãng đường hiển thị ở LateUpdate, không lấy ý định nhả phím
  làm lý do đổi sang idle trước khi bước vật lý hiển thị xong.
- Khi dừng, kết thúc chuyển tiếp ngắn khoảng 0,1 giây rồi trở về Idle_00 trung tính;
  không giữ hình bước chân làm tư thế đứng. Hiện chưa có idle riêng bốn hướng,
  nên dừng đi lên/xuống sẽ dùng hình đứng nhìn trước.
- Bộ hình V10 ngang / V6 lên xuống vẫn có 8 pose. Sửa này không tạo thêm hình
  trung gian, không tăng tốc phát giả và không crossfade hai sprite.
- Có video so sánh Captures/WalkContinuity_Comparison.mp4 (trước trái / sau phải).

- `Player/PlayerMovement.cs`: di chuyển WASD, phím mũi tên và click chuột trái.
- `Player/PlayerCombat.cs`: tấn công thường bằng chuột phải hoặc phím J.
- `Player/PlayerHealth.cs`: HP và trạng thái chết của nhân vật.
- `Enemies/EnemyHealth.cs`: HP, nhận sát thương và chết của quái.
- `Enemies/EnemyMovement.cs`: di chuyển của quái.
- `Skills/SkillManager.cs`: đọc Q/E/R/F, mana và cooldown.
- `Skills/FireballSkill.cs`: Fireball.
- `Skills/IceDashSkill.cs`: Ice Dash.
- `Skills/SwordSpinSkill.cs`: Sword Spin.
- `Skills/LightningStrikeSkill.cs`: Lightning Strike.
- `Skills/Lightning/ChainLightningSkill.cs`: Sét Liên Hoàn.
- `Skills/Fireball/MeteorShowerSkill.cs`: Mưa Thiên Thạch.
- `Skills/Void/VoidPulseSkill.cs`: Xung Kích Hư Không.
- `Skills/HealingSkill.cs`: Healing.
- `Skills/ShieldSkill.cs`: Shield.
- `Skills/SkillEffect.cs`: hiệu ứng hình ảnh khi dùng skill.
- `UI/GameplayHUD.cs`: HP, mana, Level/XP, số quái và bốn ô skill.
- `../Editor/TopDownProjectValidator.cs`: kiểm tra graph scene, Build Settings,
  catalog, prefab và reference bắt buộc.

## Thư mục

- `Bosses`: boss.
- `Combat`: damage, hitbox và hurtbox.
- `Core`: interface và sprite runtime dùng chung.
- `Enemies`: AI, HP và các archetype quái, gồm Crystal Scorpion ở CaveMap01.
- `Items`: item nhặt được.
- `Maps`: cửa, rương, chuyển scene và quản lý map.
- `Player`: di chuyển, HP, stats và combat của người chơi.
- `Save`: lưu tiến trình.
- `Skills`: dữ liệu và logic skill.
- `UI`: HUD và menu.
- `Utilities`: camera và tiện ích nhỏ.

Khi thử trong Editor, dữ liệu chỉ được lưu khi bắt đầu game mới, chuyển scene
hoặc quay về Main Menu; dữ liệu thử tạm thời không bị ghi chỉ vì bấm Stop.
