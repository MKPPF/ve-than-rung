# Nhạc Vệ Thần Rừng

Các bản nhạc và lớp nền dưới đây được dùng theo [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).

| Cảnh | Tác phẩm và tác giả | Tệp nguồn |
| --- | --- | --- |
| Menu | Fantasy Orchestral Theme, Joth (2016). Nhạc mở đầu dàn dây, phát triển dần thành đoạn cao trào. [Trang tác giả](https://opengameart.org/content/fantasy-orchestral-theme) | [MP3](https://opengameart.org/sites/default/files/FantasyOrchestralTheme_1.mp3), đặt tên `menu.mp3` |
| Trạm Nghỉ Tán Rừng | Asianoriental1, Tozan (2015). Koto, shakuhachi và dàn dây đặt không khí cho trạm của các anh hùng. [Trang tác giả](https://opengameart.org/content/asianoriental1) | [OGG](https://opengameart.org/sites/default/files/asianoriental1_0.ogg), đặt tên `lobby.ogg` |
| Map01–03 | Col Legno, Vehicle (2016). Dàn nhạc hành động, nhịp dây gõ vĩ và tiếng trống tạo chuyển động. [Trang tác giả](https://opengameart.org/content/col-legno) | [WAV](https://opengameart.org/sites/default/files/Vehicle%20-%20OGA%20-%20Col%20Legno.wav), đặt tên `forest.wav` |
| Vệ Thần Rừng | Determined Pursuit, Emma_MA (2017). Vòng lặp dàn nhạc nhịp nhanh. [Trang tác giả](https://opengameart.org/content/determined-pursuit-epic-orchestra-loop) | [WAV](https://opengameart.org/sites/default/files/determined_pursuit_loop.wav) |
| Hang | Cave Theme, Brandon Morris (2010). Chủ đề hang động. [Trang tác giả](https://lpc.opengameart.org/content/cave-theme) | [OGG](https://opengameart.org/sites/default/files/cave%20themeb4.ogg) |
| Khe Nứt | Evil Approach, nene (2017). Dây và kèn đồng, trống timpani làm nền căng hơn. [Trang tác giả](https://opengameart.org/content/evil-approach) | [WAV](https://opengameart.org/sites/default/files/Evil%20Approach.wav), đặt tên `rift.wav` |
| Âm nền trạm và rừng | Mild Wind Background Noise, Bashar3A (2020). Lấy một đoạn gió, lọc chi tiết tần số cao và để mức nền thấp. [Trang tác giả](https://opengameart.org/content/mild-wind-background-noise) | [WAV](https://opengameart.org/sites/default/files/wind%20background%20noise%202.wav), đặt tên `forest-wind.wav` |
| Âm nền hang | Loopable Dungeon Ambience, JaggedStone (2014). Gió thấp và nước nhỏ giọt. [Trang tác giả](https://opengameart.org/content/loopable-dungeon-ambience) | [OGG](https://opengameart.org/sites/default/files/dungeon_ambient_1.ogg) |
| Âm nền Khe Nứt | wind1, Luke.RUSTLTD (2010). Gió trầm đã lọc. [Trang tác giả](https://opengameart.org/content/wind1) | [WAV](https://opengameart.org/sites/default/files/wind1.wav) |

Dùng Python với NumPy và FFmpeg có `libvorbis` để cắt đuôi, cân mức và nối vòng lặp năm tệp mới. Các tệp khác đã có trong dự án. Bản nghe thử thứ tự menu, trạm nghỉ, rừng, boss, hang, Khe Nứt.

```powershell
python Tools/GameAudio/score_library.py Temp/ActionScore Assets/Audio/Original --preview Assets/Screenshots/Nhac_HanhDongVeThanRung.ogg
```
