# Hiệu ứng chiến đấu Vệ Thần Rừng

| Tác phẩm | Tác giả và giấy phép | Dùng trong game |
| --- | --- | --- |
| [Fantasy SFX Pack Vol 1](https://opengameart.org/content/jc-sounds-fantasy-sfx-pack-vol-1) | JC Sounds (@xjcsounds), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | Lửa, băng, điện, khiên, đạn năng lượng, tên trúng, kiếm xoay, đòn đồng và tiếng vung của quái |
| [Medieval sound effects - Weapon Textures](https://opengameart.org/content/medieval-sound-effects-weapon-textures) | Ben Jaszczak & Brian Nelson, [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | Nỏ, cung, kiếm và âm vật thể lao tới |
| [75 CC0 breaking / falling / hit sfx](https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx) | rubberduck, CC0 | Đá trúng đòn, vật rơi, thiên thạch và va vũ khí |
| [Magic Words + Healing Sound Effect](https://opengameart.org/content/magic-words-healing-sound-effect) | Julie Damsgaard (Spring Spring), CC0 | Hồi máu |
| [Earth Element Magic Spell](https://opengameart.org/content/earth-element-magic-spell) | Iwan Gabovitch (qubodup), CC0 | Đá trồi lên |
| [3 dark magic spells](https://opengameart.org/content/3-dark-magic-spells) | Iwan Gabovitch (qubodup), CC0 | Xung hư không |
| [Horse Gallop](https://bigsoundbank.com/horse-gallop-s0611.html) | Joseph Sardin, CC0 | Vó ngựa sắt |

Đã chọn từng tiếng từ các gói, cắt khoảng đầu và đuôi, cân âm lượng, lọc dải gắt
và chuyển sang WAV mono 48 kHz. Bản phát hành đính kèm credits của JC Sounds
trong tệp `AudioCredits.txt`.

## Tái tạo tệp

Đặt các tệp vào `Temp/SoundLibrary` với tên sau. Tên gốc của từng mục trong
gói và tên cue Unity nằm trong bảng `CUES` của `prepare_combat_library.py`.

- `jc-fantasy.7z` ([Fantasy SFX Pack Vol 1](https://opengameart.org/sites/default/files/fantasy_sfx_pack_vol_1.7z)).
- `medieval-weapons.7z` ([Weapon Textures phần 1](https://opengameart.org/sites/default/files/medieval_sfx_textures_1_of_2.7z)).
- `rocks.zip` ([rubberduck](https://opengameart.org/sites/default/files/sfx_breaking_and_falling.zip)).
- `heal.wav` ([Spring Spring](https://opengameart.org/sites/default/files/health_restore.wav)).
- `earth.ogg` ([Earth Element](https://opengameart.org/sites/default/files/Earth%20Element%20Magic%20Spell_3.ogg)).
- `dark.7z` ([Dark magic](https://opengameart.org/sites/default/files/dark_magic.7z)).
- `hoof.flac` ([Horse Gallop](https://bigsoundbank.com/UPLOAD/flac/0611.flac)).

Chạy với NumPy, FFmpeg và `tar` có hỗ trợ 7z.

```powershell
python Tools/GameAudio/prepare_combat_library.py Temp/SoundLibrary Temp/SoundLibrary/CombatPrepared
```
