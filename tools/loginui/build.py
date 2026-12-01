"""Builds the shard's front-end look (every screen before you're in the game) for our ClassicUO build.

Output: client-package/client-data/shard-ui/ (build-game.ps1 copies it to ClassicUO/Data/Client/shard-ui):
  backdrop-login.png, backdrop-chars.png   full-window paintings (cover-fit by the client)
  emblem.png                               the crest over the sign-in panel (Scenario)
  panel.png, button*.png, field*.png, ...  interface pieces, drawn here (9-slice, sizes in ui.txt)
  font-<style>.png + .txt                  pre-rendered text in our fonts (Cinzel, Alegreya Sans; both OFL)

Sources: source/ (Scenario pictures and the backdrop), fonts/ (TTF + licences).
Run with the art tools Python:  tools\\.venv\\Scripts\\python.exe tools\\loginui\\build.py
"""
from __future__ import annotations

import math
import shutil
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = Path(__file__).resolve().parent
REPO = HERE.parent.parent
OUT = REPO / "client-package" / "client-data" / "shard-ui"
SRC = HERE / "source"
FONTS = HERE / "fonts"

# Palette
GOLD = (214, 180, 106)
GOLD_BRIGHT = (240, 210, 140)
GOLD_DIM = (150, 122, 70)
CREAM = (238, 230, 212)
DIM = (168, 160, 142)
INK = (24, 18, 10)
ERROR = (232, 140, 122)
NAVY = (12, 18, 30)

# Text styles: name -> (font file, size, colour, variable-font weight or None, letter spacing)
STYLES = {
    "title": ("Cinzel.ttf", 46, GOLD_BRIGHT, 700, 2),
    "heading": ("Cinzel.ttf", 26, GOLD, 600, 1),
    "label": ("Cinzel.ttf", 15, GOLD_DIM, 600, 2),
    "button": ("Cinzel.ttf", 19, CREAM, 700, 1),
    "button-dark": ("Cinzel.ttf", 19, INK, 700, 1),
    "body": ("AlegreyaSans-Medium.ttf", 21, CREAM, None, 0),
    "body-gold": ("AlegreyaSans-Bold.ttf", 21, GOLD_BRIGHT, None, 0),
    "body-dim": ("AlegreyaSans-Regular.ttf", 19, DIM, None, 0),
    "small": ("AlegreyaSans-Regular.ttf", 16, DIM, None, 0),
    "error": ("AlegreyaSans-Bold.ttf", 19, ERROR, None, 0),
    "input": ("AlegreyaSans-Medium.ttf", 22, CREAM, None, 0),
}
CHARS = [chr(c) for c in range(32, 127)] + [chr(c) for c in range(160, 256)] + ["•", "–", "—", "’", "“", "”", "…"]


def load_font(file: str, size: int, weight: int | None) -> ImageFont.FreeTypeFont:
    font = ImageFont.truetype(str(FONTS / file), size)
    if weight is not None:
        try:
            font.set_variation_by_axes([weight])
        except Exception:
            pass
    return font


def build_font(name: str) -> None:
    """Atlas of every glyph, coloured, with a soft dark shadow baked in. Metrics file:
    line 1: lineHeight ascent; then one line per glyph: code x y w h xoff yoff advance."""
    file, size, colour, weight, spacing = STYLES[name]
    font = load_font(file, size, weight)
    ascent, descent = font.getmetrics()
    pad = 3
    cells = []
    for ch in CHARS:
        box = font.getbbox(ch)
        adv = font.getlength(ch) + spacing
        w = max(1, box[2] - box[0]) + pad * 2
        h = max(1, box[3] - box[1]) + pad * 2
        cells.append((ch, box, adv, w, h))
    # pack in rows
    width = 1024
    x = y = row_h = 0
    places = []
    for ch, box, adv, w, h in cells:
        if x + w > width:
            x, y, row_h = 0, y + row_h + 1, 0
        places.append((x, y))
        x += w + 1
        row_h = max(row_h, h)
    height = y + row_h + 1
    glyphs = Image.new("L", (width, height), 0)
    d = ImageDraw.Draw(glyphs)
    for (ch, box, adv, w, h), (px, py) in zip(cells, places):
        d.text((px + pad - box[0], py + pad - box[1]), ch, font=font, fill=255)
    shadow = glyphs.filter(ImageFilter.GaussianBlur(1.2)).point(lambda v: min(255, int(v * 0.85)))
    atlas = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    sh = Image.new("RGBA", (width, height), (0, 0, 0, 255))
    sh.putalpha(shadow)
    atlas.alpha_composite(sh, (1, 2))
    fill = Image.new("RGBA", (width, height), colour + (255,))
    fill.putalpha(glyphs)
    atlas.alpha_composite(fill)
    atlas.save(OUT / f"font-{name}.png")
    lines = [f"{ascent + descent} {ascent}"]
    for (ch, box, adv, w, h), (px, py) in zip(cells, places):
        lines.append(f"{ord(ch)} {px} {py} {w} {h} {box[0] - pad} {box[1] - pad} {adv:.2f}")
    (OUT / f"font-{name}.txt").write_text("\n".join(lines) + "\n", encoding="ascii")


# ---------------------------------------------------------------- interface pieces (supersampled for smooth edges)
S = 4  # supersampling


def rounded(size, radius, fill, outline=None, width=0, inset=0):
    w, h = size
    im = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([inset * S, inset * S, (w - inset) * S - 1, (h - inset) * S - 1], radius * S, fill=fill,
                        outline=outline, width=width * S)
    return im.resize((w, h), Image.LANCZOS)


def gradient(size, top, bottom):
    w, h = size
    im = Image.new("RGBA", (w, h))
    for yy in range(h):
        t = yy / max(1, h - 1)
        c = tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(4))
        ImageDraw.Draw(im).line([(0, yy), (w, yy)], fill=c)
    return im


def shape_fill(size, radius, top, bottom, inset=0):
    """A rounded shape filled with a vertical gradient (alpha = gradient alpha x shape coverage)."""
    m = rounded(size, radius, (255, 255, 255, 255), inset=inset).getchannel("A")
    g = gradient(size, top, bottom)
    a = g.getchannel("A")
    g.putalpha(Image.frombytes("L", size, bytes(x * y // 255 for x, y in zip(a.tobytes(), m.tobytes()))))
    return g


def panel():
    size = (96, 96)
    im = Image.new("RGBA", size, (0, 0, 0, 0))
    # soft outer shadow
    sh = rounded(size, 14, (0, 0, 0, 150), inset=2).filter(ImageFilter.GaussianBlur(3))
    im.alpha_composite(sh)
    im.alpha_composite(shape_fill(size, 12, (16, 24, 40, 236), (8, 12, 22, 240), inset=6))
    im.alpha_composite(rounded(size, 12, None, GOLD + (255,), 2, inset=6))
    im.alpha_composite(rounded(size, 8, None, GOLD + (60,), 1, inset=11))
    # corner gems
    d = ImageDraw.Draw(im)
    for cx, cy in ((6, 6), (89, 6), (6, 89), (89, 89)):
        d.polygon([(cx, cy - 4), (cx + 4, cy), (cx, cy + 4), (cx - 4, cy)], fill=GOLD_BRIGHT + (255,))
    im.save(OUT / "panel.png")


def button(name, top, bottom, border, glow=0):
    size = (64, 48)
    im = Image.new("RGBA", size, (0, 0, 0, 0))
    if glow:
        g = rounded(size, 10, GOLD_BRIGHT + (glow,), inset=1).filter(ImageFilter.GaussianBlur(2.5))
        im.alpha_composite(g)
    im.alpha_composite(shape_fill(size, 8, top, bottom, inset=3))
    im.alpha_composite(rounded(size, 8, None, border, 2, inset=3))
    # top highlight
    hl = Image.new("RGBA", size, (0, 0, 0, 0))
    ImageDraw.Draw(hl).line([(10, 6), (54, 6)], fill=(255, 255, 255, 40), width=1)
    im.alpha_composite(hl)
    im.save(OUT / f"{name}.png")


def field(name, border, fill_a=150):
    size = (48, 44)
    im = Image.new("RGBA", size, (0, 0, 0, 0))
    im.alpha_composite(shape_fill(size, 6, (0, 0, 0, fill_a), (6, 10, 18, fill_a), inset=1))
    im.alpha_composite(rounded(size, 6, None, border, 1, inset=1))
    im.save(OUT / f"{name}.png")


def check(name, on, hover=False):
    size = (24, 24)
    im = Image.new("RGBA", size, (0, 0, 0, 0))
    im.alpha_composite(shape_fill(size, 4, (0, 0, 0, 160), (6, 10, 18, 170), inset=1))
    im.alpha_composite(rounded(size, 4, None, (GOLD if (on or hover) else GOLD_DIM) + (255,), 1, inset=1))
    if on:
        big = Image.new("RGBA", (24 * S, 24 * S), (0, 0, 0, 0))
        ImageDraw.Draw(big).line([(6 * S, 12 * S), (10 * S, 17 * S), (18 * S, 7 * S)], fill=GOLD_BRIGHT + (255,), width=3 * S, joint="curve")
        im.alpha_composite(big.resize(size, Image.LANCZOS))
    im.save(OUT / f"{name}.png")


def row(name, fill, bar):
    size = (48, 40)
    im = Image.new("RGBA", size, (0, 0, 0, 0))
    if fill:
        im.alpha_composite(rounded(size, 5, fill))
    if bar:
        d = ImageDraw.Draw(im)
        d.rectangle([0, 6, 2, 33], fill=GOLD_BRIGHT + (255,))
    im.save(OUT / f"{name}.png")


def arrow(name, left, colour):
    size = (28, 28)
    big = Image.new("RGBA", (28 * S, 28 * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    pts = [(18, 7), (9, 14), (18, 21)] if left else [(10, 7), (19, 14), (10, 21)]
    d.line([(x * S, y * S) for x, y in pts], fill=colour + (255,), width=3 * S, joint="curve")
    big.resize(size, Image.LANCZOS).save(OUT / f"{name}.png")


def divider():
    w, h = 256, 9
    big = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    for xx in range(w * S):
        t = 1 - abs(xx / (w * S) - 0.5) * 2
        d.point((xx, 4 * S), fill=GOLD + (int(200 * t ** 0.7),))
        d.point((xx, 4 * S + 1), fill=GOLD + (int(200 * t ** 0.7),))
    cx, cy = w * S // 2, 4 * S
    d.polygon([(cx, cy - 4 * S), (cx + 4 * S, cy), (cx, cy + 4 * S), (cx - 4 * S, cy)], fill=GOLD_BRIGHT + (255,))
    big.resize((w, h), Image.LANCZOS).save(OUT / "divider.png")


def vignette():
    w, h = 320, 240
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()
    for yy in range(h):
        for xx in range(w):
            dx = (xx / (w - 1) - 0.5) * 2
            dy = (yy / (h - 1) - 0.5) * 2
            r = math.sqrt(dx * dx * 0.8 + dy * dy)
            a = int(max(0.0, min(1.0, (r - 0.55) / 0.75)) ** 1.6 * 200)
            px[xx, yy] = (0, 0, 0, a)
    im.save(OUT / "vignette.png")


def shade():
    """Left-to-right dark wash behind the sign-in panel."""
    w, h = 256, 4
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for xx in range(w):
        a = int(170 * (1 - xx / (w - 1)) ** 1.4)
        ImageDraw.Draw(im).line([(xx, 0), (xx, h)], fill=(4, 8, 16, a))
    im.save(OUT / "shade.png")


def pictures():
    emblem = Image.open(SRC / "emblem-a.png").convert("RGBA")
    emblem = emblem.crop(emblem.getbbox()).resize((220, 220), Image.LANCZOS)
    emblem.save(OUT / "emblem.png")
    # The game's logo (user-supplied, transparent). The client stretches it into 440x220 on sign-in, so pad it to
    # exactly 2:1 (centred) and keep it at 2x for sharpness.
    logo_src = SRC / "logo.png"
    if logo_src.exists():
        logo = Image.open(logo_src).convert("RGBA")
        logo = logo.crop(logo.getbbox())
        cw = max(logo.width, logo.height * 2)
        canvas = Image.new("RGBA", (cw, cw // 2), (0, 0, 0, 0))
        canvas.paste(logo, ((cw - logo.width) // 2, (cw // 2 - logo.height) // 2))
        canvas.resize((880, 440), Image.LANCZOS).save(OUT / "logo.png")
    for name in ("backdrop-login", "backdrop-chars"):
        src = SRC / f"{name}.png"
        if src.exists():
            im = Image.open(src).convert("RGB")
            if im.height < 720:  # the helper's 640x480 painting: scale up once here, smoothly
                scale = 720 / im.height
                im = im.resize((round(im.width * scale), 720), Image.LANCZOS).filter(ImageFilter.UnsharpMask(1.2, 40, 2))
            im.save(OUT / f"{name}.png")


def main():
    if OUT.exists():
        shutil.rmtree(OUT)
    OUT.mkdir(parents=True)
    pictures()
    panel()
    button("button", (40, 52, 74, 255), (22, 30, 46, 255), GOLD_DIM + (255,))
    button("button-hover", (56, 70, 98, 255), (30, 40, 60, 255), GOLD + (255,), glow=70)
    button("button-down", (18, 24, 36, 255), (30, 40, 58, 255), GOLD + (255,))
    button("primary", (226, 190, 114, 255), (168, 130, 62, 255), GOLD_BRIGHT + (255,))
    button("primary-hover", (242, 210, 140, 255), (186, 148, 76, 255), (255, 236, 180, 255), glow=110)
    button("primary-down", (168, 130, 62, 255), (204, 168, 96, 255), GOLD_BRIGHT + (255,))
    button("button-off", (34, 38, 46, 200), (24, 28, 34, 200), (90, 90, 90, 255))
    field("field", (110, 100, 80, 255))
    field("field-focus", GOLD + (255,), 175)
    check("check-off", False)
    check("check-off-hover", False, True)
    check("check-on", True)
    row("row-hover", GOLD + (30,), False)
    row("row-selected", GOLD + (56,), True)
    arrow("arrow-left", True, GOLD)
    arrow("arrow-right", False, GOLD)
    arrow("arrow-left-hover", True, GOLD_BRIGHT)
    arrow("arrow-right-hover", False, GOLD_BRIGHT)
    divider()
    Image.new("RGBA", (16, 16), (2, 4, 10, 140)).save(OUT / "dim.png")  # behind messages
    vignette()
    shade()
    for name in STYLES:
        build_font(name)
    for lic in FONTS.glob("OFL-*.txt"):
        shutil.copy(lic, OUT / lic.name)
    # 9-slice borders the client uses for each piece
    (OUT / "ui.txt").write_text(
        "# piece border (pixels kept unstretched at each edge)\n"
        "panel 24\nbutton 12\nbutton-hover 12\nbutton-down 12\nprimary 12\nprimary-hover 12\nprimary-down 12\n"
        "button-off 12\nfield 10\nfield-focus 10\nrow-hover 8\nrow-selected 8\n",
        encoding="ascii")
    print("shard-ui:", len(list(OUT.iterdir())), "files in", OUT)


if __name__ == "__main__":
    main()
