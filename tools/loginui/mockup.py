"""Renders mockups of the shard front-end screens from the built shard-ui pieces, with the same 9-slice and
font-atlas rules the client uses (Data/Client/shard-ui). Output: tools/loginui/out/mock-*.png"""
from __future__ import annotations

from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
UI = HERE.parent.parent / "client-package" / "client-data" / "shard-ui"
OUT = HERE / "out"
_tex: dict[str, Image.Image] = {}
_fonts: dict[str, tuple] = {}
BORDERS = {l.split()[0]: int(l.split()[1]) for l in (UI / "ui.txt").read_text().splitlines() if l and not l.startswith("#")}


def tex(name):
    if name not in _tex:
        _tex[name] = Image.open(UI / f"{name}.png").convert("RGBA")
    return _tex[name]


def font(name):
    if name not in _fonts:
        lines = (UI / f"font-{name}.txt").read_text().splitlines()
        lh, asc = map(int, lines[0].split())
        glyphs = {}
        for l in lines[1:]:
            p = l.split()
            glyphs[chr(int(p[0]))] = (int(p[1]), int(p[2]), int(p[3]), int(p[4]), int(p[5]), int(p[6]), float(p[7]))
        _fonts[name] = (tex(f"font-{name}"), glyphs, lh, asc)
    return _fonts[name]


def measure(text, f):
    _, g, _, _ = font(f)
    return int(sum(g.get(c, g["?"])[6] for c in text))


def text(canvas, s, f, x, y, align="left", width=0):
    atlas, g, lh, asc = font(f)
    if align == "center":
        x += (width - measure(s, f)) // 2
    elif align == "right":
        x += width - measure(s, f)
    cx = float(x)
    for c in s:
        gx, gy, gw, gh, xo, yo, adv = g.get(c, g["?"])
        canvas.alpha_composite(atlas.crop((gx, gy, gx + gw, gy + gh)), (int(cx + xo), y + yo))
        cx += adv


def nine(canvas, name, x, y, w, h):
    t = tex(name)
    b = BORDERS.get(name, 8)
    tw, th = t.size
    src = [0, b, tw - b, tw]
    srcy = [0, b, th - b, th]
    dst = [x, x + b, x + w - b, x + w]
    dsty = [y, y + b, y + h - b, y + h]
    for i in range(3):
        for j in range(3):
            piece = t.crop((src[i], srcy[j], src[i + 1], srcy[j + 1]))
            dw, dh = dst[i + 1] - dst[i], dsty[j + 1] - dsty[j]
            if dw > 0 and dh > 0:
                canvas.alpha_composite(piece.resize((dw, dh), Image.BILINEAR), (dst[i], dsty[j]))


def cover(name, w, h):
    im = tex(name)
    s = max(w / im.width, h / im.height)
    im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
    return im.crop(((im.width - w) // 2, (im.height - h) // 2, (im.width - w) // 2 + w, (im.height - h) // 2 + h))


def button(c, label, x, y, w, h=44, primary=False, state=""):
    nine(c, ("primary" if primary else "button") + (f"-{state}" if state else ""), x, y, w, h)
    f = "button-dark" if primary else "button"
    _, _, lh, asc = font(f)
    text(c, label, f, x, y + (h - asc) // 2 - 3, "center", w)


def field(c, label, value, x, y, w, focus=False):
    text(c, label.upper(), "label", x + 2, y)
    nine(c, "field-focus" if focus else "field", x, y + 22, w, 44)
    text(c, value, "input", x + 14, y + 22 + 10)


def checkbox(c, label, x, y, on):
    c.alpha_composite(tex("check-on" if on else "check-off"), (x, y))
    text(c, label, "body-dim", x + 32, y + 1)


def login(W=960, H=720):
    c = cover("backdrop-login", W, H).convert("RGBA")
    c.alpha_composite(tex("shade").resize((560, H)), (0, 0))
    c.alpha_composite(tex("vignette").resize((W, H)), (0, 0))
    pw, ph = 380, 470
    px, py = 70, (H - ph) // 2 + 40
    nine(c, "panel", px, py, pw, ph)
    em = tex("emblem").resize((132, 132), Image.LANCZOS)
    c.alpha_composite(em, (px + (pw - 132) // 2, py - 92))
    text(c, "Shardwalker", "title", px, py + 48, "center", pw)
    c.alpha_composite(tex("divider").resize((220, 9)), (px + (pw - 220) // 2, py + 108))
    field(c, "Account", "hero", px + 36, py + 130, pw - 72)
    field(c, "Password", "•" * 8, px + 36, py + 208, pw - 72, focus=True)
    checkbox(c, "Remember me", px + 38, py + 292, True)
    checkbox(c, "Music", px + 220, py + 292, True)
    button(c, "Enter the World", px + 36, py + 336, pw - 72, 48, primary=True)
    button(c, "Quit", px + 36, py + 396, pw - 72, 40)
    text(c, "Client 7.0.108  •  ClassicUO 1.1.0", "small", W - 330, H - 30, "right", 310)
    return c


def charselect(W=960, H=720):
    c = cover("backdrop-login", W, H).convert("RGBA")
    c.alpha_composite(tex("vignette").resize((W, H)), (0, 0))
    pw, ph = 460, 520
    px, py = (W - pw) // 2, (H - ph) // 2
    nine(c, "panel", px, py, pw, ph)
    text(c, "Your Characters", "heading", px, py + 34, "center", pw)
    c.alpha_composite(tex("divider").resize((240, 9)), (px + (pw - 240) // 2, py + 76))
    names = ["Boss", "Leo", "", "", "", "", ""]
    ry = py + 100
    for i, n in enumerate(names):
        if i == 0:
            nine(c, "row-selected", px + 30, ry, pw - 60, 40)
        text(c, n or "Empty slot", "body-gold" if i == 0 else ("body" if n else "body-dim"), px + 50, ry + 8)
        ry += 44
    button(c, "Play", px + 30, py + ph - 76, 190, 46, primary=True)
    button(c, "New Character", px + 236, py + ph - 76, 194, 46)
    text(c, "Back", "body-dim", px + 30, py + ph + 14)
    text(c, "Delete", "body-dim", px + pw - 90, py + ph + 14)
    return c


def loading(W=960, H=720):
    c = cover("backdrop-login", W, H).convert("RGBA")
    c.alpha_composite(Image.new("RGBA", (W, H), (0, 0, 0, 120)))
    pw, ph = 420, 170
    px, py = (W - pw) // 2, (H - ph) // 2
    nine(c, "panel", px, py, pw, ph)
    text(c, "Verifying account…", "body", px, py + 44, "center", pw)
    button(c, "Cancel", px + (pw - 160) // 2, py + 96, 160, 42)
    return c


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True)
    for name, fn in (("login", login), ("charselect", charselect), ("loading", loading)):
        fn().convert("RGB").save(OUT / f"mock-{name}.png")
    print("mockups in", OUT)
