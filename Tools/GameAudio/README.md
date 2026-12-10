# Nhạc và âm thanh Tàn Tích Nhật Thực

Bộ hiện tại có nhạc dàn nhạc theo từng khu vực, âm nền gió và hang,
và cue chiến đấu phát theo nhịp riêng của từng hành động.

- [Nhạc và âm nền hiện tại](SCORE_CREDITS.md)
- [Vũ khí, kỹ năng và tiếng va chạm](COMBAT_CREDITS.md)
- [Thông tin ghi công đóng kèm game](../../Assets/StreamingAssets/AudioCredits.txt)

## Hiệu ứng bổ sung (CC0 1.0)

| Cue sử dụng | Tác phẩm và tác giả | Tệp cho công cụ chuẩn bị |
| --- | --- | --- |
| Bước trên cỏ và nền cứng, trúng đòn | [Impact Sounds, Kenney](https://kenney.nl/assets/impact-sounds) | ZIP tải từ trang tác giả, đặt tên `kenney-impact.zip` |
| Nút giao diện | [Interface Sounds, Kenney](https://kenney.nl/assets/interface-sounds) | ZIP tải từ trang tác giả, đặt tên `kenney-interface.zip` |
| Hai bước trên đất | [Different steps on wood, stone, leaves, gravel and mud, TinyWorlds](https://lpc.opengameart.org/node/5701) | [ZIP](https://lpc.opengameart.org/sites/default/files/%5Bkdd%5DDifferentSteps_0.zip), đặt tên `steps.zip` |
| Hai bước trong nước | [100 CC0 SFX #2, rubberduck](https://opengameart.org/content/100-cc0-sfx-2) | [ZIP](https://opengameart.org/sites/default/files/sfx_100_v2.zip), đặt tên `effects-v2.zip` |
| Né | [Battle Sound Effects, artisticdude](https://opengameart.org/content/battle-sound-effects) | [ZIP](https://opengameart.org/sites/default/files/battle_sound_effects_0.zip), đặt tên `bow.zip` |
| Nhặt vàng và nhặt đồ | [80 CC0 RPG SFX, rubberduck](https://opengameart.org/node/86018) | [ZIP](https://opengameart.org/sites/default/files/80-CC0-RPG-SFX_0.zip), đặt tên `rubberduck-rpg.zip` |
| Tiếng gầm của quái tinh anh và boss | [80 CC0 creature SFX, rubberduck](https://opengameart.org/content/80-cc0-creature-sfx) | [ZIP](https://opengameart.org/sites/default/files/80-CC0-creature-SFX_0.zip), đặt tên `rubberduck-creatures.zip` |
| Lên cấp | [Pleasing Bell Sound Effect, Julie Damsgaard (Spring Spring)](https://opengameart.org/content/pleasing-bell-sound-effect) | [WAV](https://opengameart.org/sites/default/files/pleasing-bell.wav), đặt tên `bell.wav` |
| Mở rương | [open chest SFX, Oiboo](https://opengameart.org/content/open-chest-sfx) | [WAV](https://opengameart.org/sites/default/files/open%20chest_0.wav), đặt tên `chest.wav` |
| Dịch chuyển | [Teleport Spell, Ogrebane](https://opengameart.org/content/teleport-spell) | [WAV](https://opengameart.org/sites/default/files/teleport.wav), giữ tên |
| Gục ngã | [Medieval: Defeat Theme, RandomMind](https://opengameart.org/content/medieval-defeat-theme) | [WAV](https://opengameart.org/sites/default/files/defeat.wav), giữ tên |

## Công cụ

`score_library.py` và `prepare_combat_library.py` xuất nhạc và hiệu ứng chiến đấu
hiện tại theo hai danh mục ở trên. Tái tạo các hiệu ứng bổ sung từ danh sách
`EFFECTS` trong `prepare_library.py`; chỉ chép các cue bổ sung đã chọn vào
`Assets/Audio/Original`. Hai clip kiếm xoay đặt ở `Assets/Audio`. Chạy Unity
builder sau khi cập nhật. Công cụ tổng hợp của bản 5.2.1 dùng thư mục
`Temp/LegacyGameAudio`.

Kho [Open Game SFX Index](https://github.com/Mcamento8/open-game-sfx-index/blob/main/SOURCES.md)
và [credits của Terrarium](https://github.com/BrenoBertucci/Terrarium/blob/main/assets/audio/CREDITS.md)
là danh mục tham khảo. Giấy phép của từng clip được đối chiếu tại trang nguồn.
