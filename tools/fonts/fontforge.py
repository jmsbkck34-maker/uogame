"""FontForge (ours, not the font editor): the game's fonts from free fonts, in the client's own font files.

    python fontforge.py [--out ../../Distribution/ClientArt/ShardPack] [--preview]

Writes fonts.mul (the 10 ASCII fonts) and unifont.mul .. unifont12.mul (the Unicode fonts). The launcher points
the client at them (shard-files.txt), so EA's fonts aren't used at all. Sizes and colours follow the fonts they
replace so every window keeps its layout. --preview writes out/preview.png with a line of every font.

Source fonts: ttf/ (Jersey 10, SIL OFL 1.1: ttf/Jersey10-OFL.txt; Pixel Operator by Jayvee Enaguas, CC0 1.0: ttf/LICENSE.txt). They're pixel fonts, used
only at sizes on their own pixel grid (16 px, or 8 px fonts at 16 and 24), so every letter stays crisp.

File formats (as the client reads them):
  fonts.mul     10 x [1 header byte, 224 glyphs (characters 32-255) x (width, height, 0, width*height 16-bit
                ARGB1555 pixels, 0 = clear)]. Glyphs hang from the line top; the client drops lowercase letters and
                symbols by a few rows per font (_offsetCharTable / _offsetSymbolTable), so each glyph is cut from a
                shared cell from that row down.
  unifontN.mul  65,536 int32 offsets (0 = no glyph), then per glyph: sbyte x offset, y offset, width, height,
                and 1-bit rows (high bit first, rows padded to whole bytes). Advance = x offset + width + 1.
"""
import argparse
import os
import struct

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
TTF = os.path.join(HERE, "ttf")
TOOLS = os.path.dirname(HERE)

REG, BOLD, R8, B8 = "PixelOperator.ttf", "PixelOperator-Bold.ttf", "PixelOperator8.ttf", "PixelOperator8-Bold.ttf"
# The game's font: Jersey 10 (The Soft Type Project, SIL OFL 1.1: ttf/Jersey10-OFL.txt), drawn on its own pixel grid at
# 20 px; Jersey 15 at 15 px (the size the game's windows were laid out for) and 30 px. Pixel Operator fills in letters Jersey 10 doesn't have (Greek, Cyrillic).
J = "Jersey10-Regular.ttf"
J15 = "Jersey15-Regular.ttf"  # Jersey 15 (same project and licence: ttf/Jersey15-OFL.txt), drawn at 15 px
FALLBACK_ALL = True
FALLBACK = {J: REG, J15: REG}


def c16(rgb):
    r, g, b = (v >> 3 for v in rgb)
    return (r << 10) | (g << 5) | b or 1


# ASCII fonts 0-9: (ttf, px, body colour, top colour (shading) or None, outline colour or None)
# The client tints hued text by each pixel's brightness, so the bodies are kept bright: mid-grey bodies came out
# dim on the login, server list and character creation screens.
ASCII = [
    (BOLD, 16, (208, 208, 208), (248, 248, 248), (32, 24, 32)),   # 0 big bold (titles, names)
    (BOLD, 16, (232, 236, 236), None, None),                      # 1 small
    (BOLD, 16, (204, 204, 204), (248, 244, 248), None),           # 2 normal, shaded
    (BOLD, 16, (208, 208, 208), (248, 248, 248), (16, 16, 32)),   # 3 normal with outline (most used)
    (BOLD, 16, (40, 200, 200), (120, 240, 240), (24, 24, 104)),   # 4 cyan
    (BOLD, 16, (208, 188, 140), (248, 228, 170), (48, 48, 48)),   # 5 gold, big
    (BOLD, 16, (216, 216, 216), None, (0, 16, 80)),               # 6
    (BOLD, 16, (204, 204, 204), (244, 244, 248), None),           # 7
    (BOLD, 16, (204, 204, 204), (252, 252, 248), None),           # 8
    (BOLD, 16, (224, 224, 224), None, None),                      # 9 small
]
CHAR_OFFSET = [2, 0, 2, 2, 0, 0, 2, 2, 0, 0]     # the client's _offsetCharTable (lowercase a-z)
SYMBOL_OFFSET = [1, 0, 1, 1, -1, 0, 1, 1, 0, 0]  # _offsetSymbolTable (everything else but capitals)

# Unicode fonts 0-12: (ttf, px). 0-2 are the classic small fonts (1 is speech); 3-12 the larger ones.
UNICODE = [(BOLD, 16), (BOLD, 16), (BOLD, 16), (BOLD, 16), (BOLD, 16), (BOLD, 16), (BOLD, 16), (BOLD, 16), (BOLD, 16),
           (J, 20), (BOLD, 16), (J, 20), (J15, 30)]

# Characters to include in the Unicode fonts (the source fonts cover Latin, Greek and Cyrillic).
RANGES = [(0x21, 0x7E), (0xA0, 0x24F), (0x370, 0x3FF), (0x400, 0x4FF), (0x2010, 0x2027), (0x2030, 0x203A),
          (0x20AC, 0x20AC), (0x2122, 0x2122), (0x2190, 0x2193)]


def font(ttf, px):
    return ImageFont.truetype(os.path.join(TTF, ttf), px)


def mask(f, ch):
    """The letter as a 1-bit image in a cell (ascent + descent tall), and its advance."""
    asc, desc = f.getmetrics()
    w = int(f.getlength(ch)) + 4
    im = Image.new("L", (w + 4, asc + desc + 2))
    ImageDraw.Draw(im).text((0, asc), ch, font=f, fill=255, anchor="ls")
    return im.point(lambda v: 255 if v >= 128 else 0), int(round(f.getlength(ch))), asc


def missing(f, ch, notdef):
    m = mask(f, ch)[0]
    return m.tobytes() == notdef or m.getbbox() is None


# ------------------------------------------------------------------ ASCII (fonts.mul)

def ascii_font(idx):
    ttf, px, body, top, outline = ASCII[idx]
    f = font(ttf, px)
    asc, desc = f.getmetrics()
    pad = 2 + (1 if outline else 0)                  # room for the client's drops, and the outline
    cell_h = pad + asc + desc + (1 if outline else 0)
    out = bytearray([1])
    for code in range(32, 256):
        ch = bytes([code]).decode("cp1252", "replace")
        adv = max(1, int(round(f.getlength(ch)))) if ch.strip() else max(3, px // 3)
        w = adv + (1 if outline else 0)  # the font's own advance already includes the gap between letters
        cell = Image.new("RGBA", (w, cell_h + 1))
        if ch.strip() and ch != "�":
            m, _, _ = mask(f, ch)
            ink = Image.new("L", cell.size)
            ink.paste(m, (1 if outline else 0, pad - 0))
            ink = ink.crop((0, 0) + cell.size)
            px_ = ink.load()
            cp = cell.load()
            ys = [y for y in range(cell.size[1]) for x in range(cell.size[0]) if px_[x, y]]
            top_y = min(ys) if ys else 0
            for y in range(cell.size[1]):
                for x in range(cell.size[0]):
                    if px_[x, y]:
                        cp[x, y] = (top if top and y - top_y < max(2, px // 6) else body) + (255,)
            if outline:
                for y in range(cell.size[1]):
                    for x in range(cell.size[0]):
                        if not px_[x, y] and any(0 <= x + dx < cell.size[0] and 0 <= y + dy < cell.size[1]
                                                 and px_[x + dx, y + dy]
                                                 for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                            cp[x, y] = outline + (255,)
        # The client drops lowercase and symbols by a few rows: cut the glyph from that row of the cell.
        if 0x41 <= code <= 0x5A or 0xC0 <= code <= 0xDF or code == 0xA8:
            drop = 0
        elif code == 0xB8:
            drop = 1
        elif 0x61 <= code <= 0x7A:
            drop = CHAR_OFFSET[idx]
        else:
            drop = SYMBOL_OFFSET[idx]
        if drop < 0:
            grown = Image.new("RGBA", (cell.size[0], cell.size[1] - drop))
            grown.paste(cell, (0, -drop))
            glyph = grown
        else:
            glyph = cell.crop((0, drop, cell.size[0], cell.size[1]))
        gw, gh = glyph.size
        out += bytes([gw, gh, 0])
        gp = glyph.load()
        for y in range(gh):
            for x in range(gw):
                r, g, b, a = gp[x, y]
                out += struct.pack("<H", c16((r, g, b)) if a else 0)
    return bytes(out)


# ------------------------------------------------------------------ Unicode (unifontN.mul)

def unicode_font(idx):
    ttf, px = UNICODE[idx]
    f = font(ttf, px)
    notdef = mask(f, "")[0].tobytes()
    # Letters the font does not have come from Pixel Operator at the matching size.
    fb = font(FALLBACK[ttf], 16 if px < 24 else 32) if ttf in FALLBACK else None
    fb_notdef = mask(fb, "")[0].tobytes() if fb else None
    table = [0] * 0x10000
    body = bytearray()
    base = 0x10000 * 4
    # The space: one blank pixel placed so the advance (x offset + width + 1) is the font's own word gap;
    # without it the client uses a fixed 8 pixels, too wide for these fonts.
    for code in (0x20, 0xA0):
        gap = max(2, int(round(f.getlength(" "))))
        table[code] = base + len(body)
        body += struct.pack("<bbbb", gap - 2, 0, 1, 1) + b"\0"
    for lo, hi in RANGES:
        for code in range(lo, hi + 1):
            ch = chr(code)
            if table[code]:
                continue
            use = f
            if missing(f, ch, notdef):
                if not fb or missing(fb, ch, fb_notdef):
                    continue
                use = fb
            m, adv, asc = mask(use, ch)
            bb = m.getbbox()
            if not bb:
                continue
            g = m.crop(bb)
            w, h = g.size
            ox, oy = bb[0], bb[1]
            # keep the font's own spacing: advance = ox + w + 1
            ox = max(0, min(ox, 127))
            if ox + w + 1 < adv:
                ox = max(0, adv - 1 - w)
            table[code] = base + len(body)
            body += struct.pack("<bbbb", ox, oy, w, h)
            row = (w - 1) // 8 + 1
            gp = g.load()
            for y in range(h):
                bits = bytearray(row)
                for x in range(w):
                    if gp[x, y]:
                        bits[x // 8] |= 0x80 >> (x % 8)
                body += bits
    return struct.pack("<65536i", *table) + bytes(body)


def build(out, preview=False):
    os.makedirs(out, exist_ok=True)
    fonts = b"".join(ascii_font(i) for i in range(len(ASCII)))
    open(os.path.join(out, "fonts.mul"), "wb").write(fonts)
    for i in range(len(UNICODE)):
        name = "unifont" + ("" if i == 0 else str(i)) + ".mul"
        open(os.path.join(out, name), "wb").write(unicode_font(i))
    print(f"Fonts: fonts.mul ({len(ASCII)} fonts), unifont.mul-unifont{len(UNICODE) - 1}.mul -> {out}")
    if preview:
        write_preview(out)


def write_preview(out):
    """A picture of every font as the client would draw it (read back from the files just written)."""
    text = "The Shardwalker draws 1,250 gold & a Vanq Katana!"
    rows = []
    data = open(os.path.join(out, "fonts.mul"), "rb").read()
    p = 0
    for i in range(len(ASCII)):
        p += 1
        glyphs = []
        for _ in range(224):
            w, h = data[p], data[p + 1]
            px = struct.unpack_from(f"<{w * h}H", data, p + 3)
            glyphs.append((w, h, px))
            p += 3 + w * h * 2
        line = Image.new("RGB", (sum(glyphs[ord(c) - 32][0] for c in text) + 20, 40), (30, 26, 20))
        x = 10
        for c in text:
            w, h, px = glyphs[ord(c) - 32]
            code = ord(c)
            drop = 0 if 0x41 <= code <= 0x5A else CHAR_OFFSET[i] if 0x61 <= code <= 0x7A else SYMBOL_OFFSET[i]
            for yy in range(h):
                for xx in range(w):
                    v = px[yy * w + xx]
                    if v:
                        line.putpixel((x + xx, 4 + drop + yy), ((v >> 10 & 31) * 8, (v >> 5 & 31) * 8, (v & 31) * 8))
            x += w
        rows.append((f"ascii {i}", line))
    for i in range(len(UNICODE)):
        name = "unifont" + ("" if i == 0 else str(i)) + ".mul"
        u = open(os.path.join(out, name), "rb").read()
        line = Image.new("RGB", (len(text) * 40 + 20, 60), (30, 26, 20))
        x = 10
        for c in text:
            off = struct.unpack_from("<i", u, ord(c) * 4)[0]
            if not off:
                x += 8
                continue
            ox, oy, w, h = struct.unpack_from("<bbbb", u, off)
            row = (w - 1) // 8 + 1
            for yy in range(h):
                for xx in range(w):
                    if u[off + 4 + yy * row + xx // 8] & (0x80 >> (xx % 8)):
                        line.putpixel((x + ox + xx, 4 + oy + yy), (240, 220, 170))
            x += ox + w + 1
        rows.append((f"unicode {i}", line.crop((0, 0, x + 10, 40))))
    width = max(l.size[0] for _, l in rows) + 90
    sheet = Image.new("RGB", (width, sum(l.size[1] for _, l in rows)), (18, 15, 11))
    y = 0
    d = ImageDraw.Draw(sheet)
    for label, l in rows:
        d.text((4, y + 10), label, fill=(150, 140, 120))
        sheet.paste(l, (86, y))
        y += l.size[1]
    os.makedirs(os.path.join(HERE, "out"), exist_ok=True)
    path = os.path.join(HERE, "out", "preview.png")
    sheet.resize((sheet.size[0] * 2, sheet.size[1] * 2), Image.NEAREST).save(path)
    print(path)


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=os.path.join(TOOLS, "..", "Distribution", "ClientArt", "ShardPack"))
    ap.add_argument("--preview", action="store_true")
    a = ap.parse_args()
    build(os.path.abspath(a.out), a.preview)
