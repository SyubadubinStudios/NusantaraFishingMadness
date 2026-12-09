"""Builds Android launcher icons and Google Play listing graphics from the game's own art.

Outputs:
  src/NusantaraFishing.Android/Resources/mipmap-*/       launcher icons (legacy, round, adaptive layers)
  assets/store/play/icon-512.png                         Play listing icon (512 x 512, no alpha)
  assets/store/play/feature-graphic-1024x500.png         Play feature graphic
  assets/store/play/screenshots/phone-*.png              16:9 crops of the tablet device captures

Run from the repository root:  python tools/android/make-store-assets.py
The tablet-*.png screenshots are real device captures (adb exec-out screencap -p, status strip
cropped) and are kept as they are; see docs/en/android.md.

Ariana Mischa Fadhila, Syubadubin Studios
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "assets" / "art"
RES = ROOT / "src" / "NusantaraFishing.Android" / "Resources"
STORE = ROOT / "assets" / "store" / "play"
BACKGROUND = (14, 70, 61)  # Sampled from the icon's own teal scales.
INK = (16, 46, 59)
ACCENT = (241, 187, 112)

DENSITIES = {"mdpi": 1, "hdpi": 1.5, "xhdpi": 2, "xxhdpi": 3, "xxxhdpi": 4}


def icon_art() -> Image.Image:
    """The source icon has baked rounded corners on white; crop them away for full-bleed use."""
    image = Image.open(ART / "game-icon.png").convert("RGB")
    margin = round(image.width * 0.07)
    return image.crop((margin, margin, image.width - margin, image.height - margin))


def rounded(image: Image.Image, radius_ratio: float) -> Image.Image:
    mask = Image.new("L", image.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, image.width - 1, image.height - 1), round(image.width * radius_ratio), fill=255)
    out = Image.new("RGBA", image.size, (0, 0, 0, 0))
    out.paste(image, (0, 0), mask)
    return out


def circle(image: Image.Image) -> Image.Image:
    mask = Image.new("L", image.size, 0)
    ImageDraw.Draw(mask).ellipse((0, 0, image.width - 1, image.height - 1), fill=255)
    out = Image.new("RGBA", image.size, (0, 0, 0, 0))
    out.paste(image, (0, 0), mask)
    return out


def launcher_icons(art: Image.Image) -> None:
    for name, scale in DENSITIES.items():
        folder = RES / f"mipmap-{name}"
        folder.mkdir(parents=True, exist_ok=True)
        legacy = round(48 * scale)
        square = art.resize((legacy, legacy), Image.LANCZOS)
        rounded(square, 0.18).save(folder / "ic_launcher.png", optimize=True)
        circle(square).save(folder / "ic_launcher_round.png", optimize=True)
        # Adaptive layers are 108 dp; launchers show at most the central 72 dp, so art drawn at
        # 90 dp keeps its own edges hidden while showing most of the fish.
        layer = round(108 * scale)
        inner = round(90 * scale)
        foreground = Image.new("RGBA", (layer, layer), BACKGROUND + (255,))
        offset = (layer - inner) // 2
        foreground.paste(art.resize((inner, inner), Image.LANCZOS), (offset, offset))
        foreground.save(folder / "ic_launcher_foreground.png", optimize=True)
    adaptive = RES / "mipmap-anydpi-v26"
    adaptive.mkdir(parents=True, exist_ok=True)
    xml = ('<?xml version="1.0" encoding="utf-8"?>\n'
           '<adaptive-icon xmlns:android="http://schemas.android.com/apk/res/android">\n'
           '  <background android:drawable="@color/ic_launcher_background" />\n'
           '  <foreground android:drawable="@mipmap/ic_launcher_foreground" />\n'
           '  <monochrome android:drawable="@mipmap/ic_launcher_foreground" />\n'
           '</adaptive-icon>\n')
    for name in ("ic_launcher.xml", "ic_launcher_round.xml"):
        (adaptive / name).write_text(xml, encoding="utf-8", newline="\n")
    colors = RES / "values" / "colors.xml"
    text = colors.read_text(encoding="utf-8")
    hex_color = "#%02X%02X%02X" % BACKGROUND
    import re
    colors.write_text(re.sub(r'(<color name="ic_launcher_background">)[^<]*', r"\g<1>" + hex_color, text), encoding="utf-8", newline="\n")


def font(size: int, bold: bool = True) -> ImageFont.FreeTypeFont:
    for candidate in (["segoeuib.ttf", "arialbd.ttf", "DejaVuSans-Bold.ttf"] if bold else ["segoeui.ttf", "arial.ttf", "DejaVuSans.ttf"]):
        try:
            return ImageFont.truetype(candidate, size)
        except OSError:
            continue
    return ImageFont.load_default(size)


def cover(image: Image.Image, size: tuple[int, int], focus_x: float = 0.5) -> Image.Image:
    scale = max(size[0] / image.width, size[1] / image.height)
    resized = image.resize((round(image.width * scale), round(image.height * scale)), Image.LANCZOS)
    left = round((resized.width - size[0]) * focus_x)
    top = (resized.height - size[1]) // 2
    return resized.crop((left, top, left + size[0], top + size[1]))


def feature_graphic(art: Image.Image) -> None:
    size = (1024, 500)
    canvas = cover(Image.open(ART / "launch-voyage.jpg").convert("RGB"), size, 0.65).convert("RGBA")
    # Left-to-right ink gradient keeps the title readable, as on the in-game loading screen.
    shade = Image.new("RGBA", size)
    draw = ImageDraw.Draw(shade)
    for x in range(size[0]):
        alpha = max(0, 230 - int(x * 0.42))
        draw.line([(x, 0), (x, size[1])], fill=(9, 34, 43, alpha))
    canvas = Image.alpha_composite(canvas, shade)
    badge = rounded(art.resize((150, 150), Image.LANCZOS), 0.2)
    glow = Image.new("RGBA", size, (0, 0, 0, 0))
    glow.paste((0, 0, 0, 140), (56, 66, 56 + 150, 66 + 150), badge)
    canvas = Image.alpha_composite(canvas, glow.filter(ImageFilter.GaussianBlur(10)))
    canvas.paste(badge, (52, 60), badge)
    draw = ImageDraw.Draw(canvas)
    draw.text((52, 238), "NUSANTARA", font=font(68), fill="white")
    draw.text((55, 314), "FISHING MADNESS", font=font(40), fill=ACCENT)
    draw.text((56, 372), "Satu lemparan. Seribu kemungkinan.", font=font(24, False), fill=(232, 240, 240))
    draw.text((56, 446), "Syubadubin Studios", font=font(16, False), fill=(200, 215, 218))
    STORE.mkdir(parents=True, exist_ok=True)
    canvas.convert("RGB").save(STORE / "feature-graphic-1024x500.png", optimize=True)


def store_icon(art: Image.Image) -> None:
    STORE.mkdir(parents=True, exist_ok=True)
    art.resize((512, 512), Image.LANCZOS).save(STORE / "icon-512.png", optimize=True)


def screenshots() -> None:
    """Play wants phone screenshots too: 16:9 centre crops of the tablet device captures."""
    folder = STORE / "screenshots"
    for source in sorted(folder.glob("tablet-*.png")):
        image = Image.open(source).convert("RGB")
        cover(image, (1920, 1080)).save(folder / source.name.replace("tablet-", "phone-"), optimize=True)

if __name__ == "__main__":
    art = icon_art()
    launcher_icons(art)
    store_icon(art)
    feature_graphic(art)
    screenshots()
    print("STORE_ASSETS_OK:", STORE)
