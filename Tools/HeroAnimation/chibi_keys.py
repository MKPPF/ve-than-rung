"""Register the original chibi key art on the game's feet-anchored sprite grid."""

from pathlib import Path

from PIL import Image


CELL = 128
BODY_HEIGHT = 94
FOOT_LINE = 110
HEROES = ("AnDuongVuong", "SonTinh", "ThanhGiong")
DIRECTIONS = ("Down", "Side", "Up")


def visible_mask(alpha):
    """Use hard pixel edges so the game never blends the costume into the floor."""
    return alpha.point([0] * 144 + [255] * 112)


def normalize_key(image):
    opaque = visible_mask(image.getchannel("A"))
    left, top, right, bottom = opaque.getbbox()
    foot_left, _, foot_right, _ = opaque.crop((left, bottom - 20, right, bottom)).getbbox()
    foot_center = (foot_left + foot_right) / 2
    scale = BODY_HEIGHT / (bottom - top)

    # Work in premultiplied alpha during downsampling. A hard threshold afterwards
    # retains the dark authored contour and discards the low-alpha model noise.
    frame = image.crop((left, top, right, bottom))
    width = round(frame.width * scale)
    sprite = frame.resize((width, BODY_HEIGHT), Image.Resampling.LANCZOS)
    alpha = visible_mask(sprite.getchannel("A"))
    visible_bottom = alpha.getbbox()[3]
    sprite.putalpha(alpha)
    key = Image.new("RGBA", (CELL, CELL))
    key.paste(sprite, (round(CELL / 2 - foot_center * width / frame.width), FOOT_LINE - visible_bottom))
    return key


def load_keys():
    path = Path(__file__).with_name("ChibiHeroKeys.png")
    with Image.open(path) as original:
        sheet = original.convert("RGBA")

    width, height = sheet.width // len(DIRECTIONS), sheet.height // len(HEROES)
    return {
        hero: tuple(
            normalize_key(sheet.crop((column * width, row * height,
                                      (column + 1) * width, (row + 1) * height)))
            for column in range(len(DIRECTIONS))
        )
        for row, hero in enumerate(HEROES)
    }
