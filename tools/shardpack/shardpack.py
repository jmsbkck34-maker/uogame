"""ShardPack: builds the shard's own content pack for our client, and reports how much of the game is ours.

The client (our ClassicUO build) reads <pack>/<name>.mul + <name>.idx for each kind of file and uses every
entry found there instead of the official one; everything else still comes from the player's UO install.
Only our own art goes in. Nothing is copied from the official files.

    python shardpack.py build  [--out ../../Distribution/ClientArt/ShardPack] [--uo <UO folder>]
    python shardpack.py coverage

Sources:
  tools/worldart/land/0xNNNN.png    64x64 ground texture  -> art (diamond tile) and texmaps (hills)
  tools/worldart/static/0xNNNN.png  object                -> art (static)
  tools/shardpack/gumps/0xNNNN.png  interface art        -> gumpart
  tools/audio/recipes/0xNNNN.json   sound recipe          -> sound (rendered by tools/audio/soundforge.py)
  tools/audio/sounds/0xNNNN.wav     finished sound        -> sound
  world art RGB samples                               -> radarcol.bin

--uo reads tiledata.mul from your own UO install to find each ground tile's hill-texture number
(just numbers). Without it, ground pieces get their flat tile only.
"""
import argparse
import json
import os
import re
import struct
from collections import Counter
import sys

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
TOOLS = os.path.dirname(HERE)
WORLD = os.path.join(TOOLS, "worldart")
NAME = re.compile(r"^0x([0-9A-Fa-f]{4})\.png$")
STATIC_BASE = 0x4000


def c16(r, g, b):
    # 1555 colour; the top bit is set so pure black is never read as "nothing" in an object.
    return 0x8000 | ((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3)


def land_tile(tex):
    """64x64 texture -> the 1,012 pixels of a 44x44 diamond (the texture turned 45 degrees)."""
    tex = tex.convert("RGB")
    w, h = tex.size
    px = tex.load()
    out = bytearray()
    rows = [(21 - i, (i + 1) * 2) for i in range(22)] + [(i, (22 - i) * 2) for i in range(22)]
    for y, (start, width) in enumerate(rows):
        for x in range(start, start + width):
            cx, cy = x + 0.5, y + 0.5
            u = (cx - 22 + cy) / 44.0   # along the top-right edge
            v = (cy - cx + 22) / 44.0   # along the top-left edge
            r, g, b = px[min(w - 1, max(0, int(u * w))), min(h - 1, max(0, int(v * h)))]
            out += struct.pack("<H", c16(r, g, b) & 0x7FFF)
    assert len(out) == 2024
    return bytes(out)


def texmap(tex):
    tex = tex.convert("RGB").resize((64, 64), Image.LANCZOS)
    px = tex.load()
    return b"".join(struct.pack("<H", c16(*px[x, y]) & 0x7FFF) for y in range(64) for x in range(64))


def static_art(img):
    """RGBA image -> UO static: header, row lookup, then runs of solid pixels per row."""
    img = img.convert("RGBA")
    w, h = img.size
    px = img.load()
    rows = []
    for y in range(h):
        words, x, last = [], 0, 0
        while x < w:
            if px[x, y][3] < 128:
                x += 1
                continue
            start = x
            while x < w and px[x, y][3] >= 128:
                x += 1
            words += [start - last, x - start] + [c16(*px[i, y][:3]) for i in range(start, x)]
            last = x
        words += [0, 0]
        rows.append(words)
    lookup, pos = [], 0
    for r in rows:
        lookup.append(pos)
        pos += len(r)
    body = struct.pack(f"<{h}H", *lookup) + b"".join(struct.pack(f"<{len(r)}H", *r) for r in rows)
    return struct.pack("<IHH", 1234, w, h) + body


class Pack:
    """One <name>.mul + <name>.idx pair in the official MUL layout, only our entries filled in."""

    def __init__(self):
        self.entries = {}

    def add(self, index, data, extra=0):
        self.entries[index] = (data, extra)

    def write(self, out, name):
        if not self.entries:
            for ext in (".mul", ".idx"):
                p = os.path.join(out, name + ext)
                if os.path.exists(p):
                    os.remove(p)
            return 0
        count = max(self.entries) + 1
        mul, idx = bytearray(), bytearray()
        for i in range(count):
            if i in self.entries:
                data, extra = self.entries[i]
                idx += struct.pack("<Iii", len(mul), len(data), extra)
                mul += data + b"\0" * 8  # the client reads a few bytes past an object's end
            else:
                idx += struct.pack("<Iii", 0xFFFFFFFF, 0, 0)
        open(os.path.join(out, name + ".mul"), "wb").write(mul)
        open(os.path.join(out, name + ".idx"), "wb").write(idx)
        return len(self.entries)


# Paperdoll portraits: gump 0xE000 + (body - 1000) for every people-type model (bodies 1000-2047).
# The client shows it in place of the human doll for that body. Made from the model's own standing,
# front-facing frame, scaled up by a whole number so the pixel art stays crisp.
PORTRAIT_BASE = 0xE000
# Shapeshifter beast forms (wolf, bear, drake: the player's own body while in form) get a paperdoll picture too.
FORM_PORTRAITS = {1010, 1011, 1012, 1852, 1853, 1854}
# The doll area between the paperdoll's slot columns (left ends ~x14, right starts ~x154) and above the
# bottom slot row (~y219), in the doll's own coordinates.
PORTRAIT_SIZE = (170, 216)
PORTRAIT_CENTER_X = 84
PORTRAIT_MAX = (130, 196)     # largest figure (width, height); whole-number scale up to this




def doll_portraits(models):
    """The 3D pre-class doll (tools/animforge/doll, rendered by doll3d.py at the doll's own size): yields
    (body, image) for each body and each of its armour, robe and weapon pieces; the body numbers are the models'."""
    doll = os.path.join(TOOLS, "animforge", "doll")
    if not os.path.isdir(doll):
        return
    for name in sorted(os.listdir(doll)):
        frame = os.path.join(doll, name, "stand", "down", "01.png")
        cfg_path = os.path.join(models, name, "model.json")
        if os.path.isfile(frame) and os.path.isfile(cfg_path):
            img = Image.open(frame).convert("RGBA")
            if img.size != PORTRAIT_SIZE:
                continue
            yield json.load(open(cfg_path, encoding="utf-8"))["body"], img


def portraits():
    import json
    models = os.path.join(TOOLS, "animforge", "models")
    if not os.path.isdir(models):
        return
    doll = dict(doll_portraits(models))
    yield from doll.items()
    for name in sorted(os.listdir(models)):
        cfg_path = os.path.join(models, name, "model.json")
        if not os.path.isfile(cfg_path):
            continue
        cfg = json.load(open(cfg_path, encoding="utf-8"))
        form = cfg.get("body") in FORM_PORTRAITS
        if (cfg.get("kind") != "people" and not form) or not 1000 <= cfg.get("body", 0) <= 2047 or cfg["body"] in doll:
            continue
        frame = None
        for action, face in [(a, f) for a in ("stand", "stand_onehanded", "walk_unarmed")
                             for f in (("downleft", "down") if form else ("down",))]:
            folder = os.path.join(models, name, action, face)
            files = sorted(f for f in os.listdir(folder) if f.endswith(".png")) if os.path.isdir(folder) else []
            if files:
                frame = Image.open(os.path.join(folder, files[0])).convert("RGBA")
                break
        if frame is None:
            continue
        box = frame.split()[3].point(lambda v: 255 if v >= 128 else 0).getbbox()
        if not box:
            continue
        fig = frame.crop(box)
        scale = max(1, PORTRAIT_MAX[1] // fig.height)
        while scale > 1 and fig.width * scale > PORTRAIT_MAX[0]:
            scale -= 1
        if form:  # a beast is wider than tall: fill the picture's width instead
            k = min((PORTRAIT_SIZE[0] - 8) / fig.width, PORTRAIT_MAX[1] / fig.height)
            fig = fig.resize((round(fig.width * k), round(fig.height * k)), Image.NEAREST)
        else:
            fig = fig.resize((fig.width * scale, fig.height * scale), Image.NEAREST)
        canvas = Image.new("RGBA", PORTRAIT_SIZE, (0, 0, 0, 0))
        x = PORTRAIT_CENTER_X - fig.width // 2
        y = PORTRAIT_SIZE[1] - fig.height - 4
        canvas.alpha_composite(fig, (x, max(0, y)))
        yield cfg["body"], canvas


def gump(img):
    """RGBA image -> gump data: one 32-bit row offset per row, then (colour, run) pairs covering each row."""
    img = img.convert("RGBA")
    w, h = img.size
    px = img.load()
    rows = []
    for y in range(h):
        pairs, x = [], 0
        while x < w:
            r, g, b, a = px[x, y]
            v = c16(r, g, b) if a >= 128 else 0
            run = 1
            while x + run < w:
                r2, g2, b2, a2 = px[x + run, y]
                if (c16(r2, g2, b2) if a2 >= 128 else 0) != v:
                    break
                run += 1
            pairs.append((v, run))
            x += run
        rows.append(pairs)
    lookup, pos = [], h
    for p in rows:
        lookup.append(pos)
        pos += len(p)
    data = struct.pack(f"<{h}i", *lookup) + b"".join(struct.pack("<HH", v, n) for p in rows for v, n in p)
    return w, h, data


def land_texture_ids(uo):
    """Ground tile -> hill-texture number, from tiledata.mul (new format)."""
    t = open(os.path.join(uo, "tiledata.mul"), "rb").read()
    ids, p = {}, 0
    for g in range(512):
        p += 4
        for k in range(32):
            ids[g * 32 + k] = struct.unpack_from("<H", t, p + 8)[0]
            p += 30
    return ids


def pngs(folder):
    if not os.path.isdir(folder):
        return []
    return [(int(m.group(1), 16), os.path.join(folder, f)) for f in sorted(os.listdir(folder)) if (m := NAME.match(f))]


def radar_color(image):
    # Prefer opaque interior colors so a dark sprite outline does not dominate the map.
    colors = Counter(c16(r, g, b) for r, g, b, a in image.convert("RGBA").getdata() if a >= 128)
    if not colors:
        return None
    common = colors.most_common(12)
    total = sum(n for _, n in common)
    channels = [round(sum(((c >> shift) & 31) * n for c, n in common) / total) for shift in (10, 5, 0)]
    return channels[0] << 10 | channels[1] << 5 | channels[2]


def build(out, uo=None):
    os.makedirs(out, exist_ok=True)
    art, tex = Pack(), Pack()
    radar = {}
    tex_ids = land_texture_ids(uo) if uo else {}
    for i, path in pngs(os.path.join(WORLD, "land")):
        img = Image.open(path)
        art.add(i, land_tile(img))
        radar[i] = radar_color(img)
        t = tex_ids.get(i, 0)
        if t:
            tex.add(t, texmap(img))
    for i, path in pngs(os.path.join(WORLD, "static")):
        img = Image.open(path)
        art.add(STATIC_BASE + i, static_art(img))
        radar[STATIC_BASE + i] = radar_color(img)
    gumps = Pack()
    for body, img in portraits():
        w, h, data = gump(img)
        gumps.add(PORTRAIT_BASE + body - 1000, data, (w << 16) | h)
    for i, path in pngs(os.path.join(HERE, "gumps")):
        w, h, data = gump(Image.open(path))
        gumps.add(i, data, (w << 16) | h)
    # Sparse little-endian records preserve the player's palette for all other IDs.
    radar_path = os.path.join(out, "radarcol.bin")
    radar_records = b"".join(
        struct.pack("<HH", i, color)
        for i, color in sorted(radar.items())
        if 0 <= i <= 0xFFFF and color is not None
    )
    with open(radar_path, "wb") as f:
        f.write(radar_records)
    n_art = art.write(out, "art")
    n_tex = tex.write(out, "texmaps")
    n_gump = gumps.write(out, "gumpart")
    # Sounds: tools/audio (recipes rendered here, finished WAVs as they are). The client plays these first.
    sys.path.insert(0, os.path.join(TOOLS, "audio"))
    import soundforge  # noqa: E402
    sounds = Pack()
    for sid, data in soundforge.pack_entries():
        sounds.add(sid, data)
    n_snd = sounds.write(out, "sound")
    # Fonts: tools/fonts makes fonts.mul and unifont*.mul (the launcher points the client at them).
    sys.path.insert(0, os.path.join(TOOLS, "fonts"))
    import fontforge  # noqa: E402
    fontforge.build(out)
    # Game text in our own words (tools/text/Clilocs.txt): the launcher points the client at it.
    text = os.path.join(TOOLS, "text", "Clilocs.txt")
    if os.path.exists(text):
        import shutil
        shutil.copyfile(text, os.path.join(out, "Clilocs.txt"))
    # Music: our soundtrack (tools/audio/soundtrack-drafts/music/<client track name>.mp3) -> <out>/Music.
    # The client plays ShardPack/Music/<name>.mp3 before the player's own UO music.
    n_music = 0
    music_src = os.path.join(TOOLS, "audio", "soundtrack-drafts", "music")
    if os.path.isdir(music_src):
        import shutil
        music_out = os.path.join(out, "Music")
        os.makedirs(music_out, exist_ok=True)
        for f in sorted(os.listdir(music_src)):
            if f.lower().endswith(".mp3"):
                shutil.copyfile(os.path.join(music_src, f), os.path.join(music_out, f))
                n_music += 1
    print(f"ShardPack: {n_art} art, {n_tex} ground textures, {n_gump} interface sprites, {n_snd} sounds, "
          f"{n_music} music tracks -> {out}")
    if not uo and pngs(os.path.join(WORLD, "land")):
        print("  (no --uo: ground pieces have no hill textures yet)")


def coverage():
    sys.path.insert(0, WORLD)
    import worldart  # noqa: E402
    wanted = worldart.load_list()
    have = {("land", i) for i, _ in pngs(os.path.join(WORLD, "land"))} | \
           {("static", i) for i, _ in pngs(os.path.join(WORLD, "static"))} | \
           {("gump", i) for i, _ in pngs(os.path.join(HERE, "gumps"))}
    print("World and game art (1-4 world, 5-9 buildings, 10-11 spell effects, 12-13 interface, 14-15 gear and items)")
    for r in sorted({v[0] for v in wanted.values()}):
        total = [k for k, v in wanted.items() if v[0] == r]
        done = sum(1 for k in total if k in have)
        print(f"  round {r}: {done}/{len(total)} ({100 * done // max(1, len(total))}%)")

    models = os.path.join(TOOLS, "animforge", "models")
    built = set(os.listdir(models)) if os.path.isdir(models) else set()
    lst = os.path.join(TOOLS, "animforge", "RESKINS-FULL-LIST.md")
    print("Monsters")
    rnd, rounds = 0, {1: set(), 2: set(), 3: set()}
    batch1 = os.path.join(TOOLS, "animforge", "RESKINS-BATCH1.md")
    for line in open(batch1, encoding="utf-8"):
        cells = [c.strip() for c in line.strip().strip("|").split("|")]
        if len(cells) >= 3 and re.fullmatch(r"[a-z0-9-]+", cells[0]) and cells[1].isdigit():
            rounds[1].add(cells[0])
    for line in open(lst, encoding="utf-8"):
        m = re.match(r"## Round (\d)", line)
        if m:
            rnd = int(m.group(1))
            continue
        cells = [c.strip() for c in line.strip().strip("|").split("|")]
        if rnd >= 2 and len(cells) == 6 and cells[0].isdigit() and "skip" not in cells[3] and "done:" not in cells[3]:
            rounds[rnd].add(cells[1])
    for r in (1, 2, 3):
        done = len(rounds[r] & built)
        print(f"  round {r}: {done}/{len(rounds[r])} ({100 * done // max(1, len(rounds[r]))}%)")

    listing = os.path.join(TOOLS, "audio", "sound-list.json")
    if os.path.exists(listing):
        sys.path.insert(0, os.path.join(TOOLS, "audio"))
        import soundforge  # noqa: E402
        have_snd = set(soundforge.sources())
        rows = json.load(open(listing, encoding="utf-8"))["sounds"]
        print("Sounds (A everyday, B magic and skills, C creature voices, E the rest)")
        for r in "ABCE":
            ids = [s["id"] for s in rows if s["round"] == r]
            done = sum(1 for i in ids if i in have_snd)
            print(f"  round {r}: {done}/{len(ids)} ({100 * done // max(1, len(ids))}%)")

    print("Not started yet: music, fonts, game text, the map, names and lore")


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    sub = ap.add_subparsers(dest="cmd", required=True)
    b = sub.add_parser("build")
    b.add_argument("--out", default=os.path.join(TOOLS, "..", "Distribution", "ClientArt", "ShardPack"))
    b.add_argument("--uo")
    sub.add_parser("coverage")
    args = ap.parse_args()
    if args.cmd == "build":
        build(os.path.abspath(args.out), args.uo)
    else:
        coverage()
