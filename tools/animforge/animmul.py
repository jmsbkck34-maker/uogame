"""Reads and writes UO animation files (anim*.idx / anim*.mul) in the classic MUL format.

Layout (the same rules the ClassicUO client uses):
  * anim.idx is a list of 12-byte entries (offset, length, extra). One entry is one
    "block": one action of one body in one direction. Offset -1 means empty.
  * Bodies below 200 are "high detail" monsters: 22 actions x 5 directions = 110 blocks.
    Bodies 200-399 are animals: 13 actions x 5 = 65 blocks, starting at block 22000.
    Bodies 400+ are people: 35 actions x 5 = 175 blocks, starting at block 35000.
  * A block holds a 256-colour palette (16-bit, 1-5-5-5), a frame count, frame offsets,
    then each frame: centerX, centerY, width, height and run-length rows that end with
    0x7FFF7FFF. Every pixel in a run is drawn; anything outside a run is transparent.

The five stored directions face (on screen): down, down-left, left, up-left, up.
The client mirrors them for down-right, right and up-right.
"""
import struct

DIRECTIONS = ["down", "downleft", "left", "upleft", "up"]

# Action names per animation group, in file order.
MONSTER_ACTIONS = [
    "walk", "stand", "die1", "die2", "attack1", "attack2", "attack3", "misc1", "misc2", "misc3",
    "stumble", "slapground", "cast", "gethit1", "misc4", "gethit2", "gethit3", "fidget1", "fidget2",
    "fly", "land", "dieinflight",
]
ANIMAL_ACTIONS = [
    "walk", "run", "stand", "eat", "alert", "attack1", "attack2", "gethit", "die1", "fidget1",
    "fidget2", "liedown", "die2",
]
PEOPLE_ACTIONS = [
    "walk_unarmed", "walk_armed", "run_unarmed", "run_armed", "stand", "fidget1", "fidget2",
    "stand_onehanded", "stand_twohanded", "attack_onehanded", "attack_unarmed1", "attack_unarmed2",
    "attack_twohanded_down", "attack_twohanded_wide", "attack_twohanded_jab", "walk_warmode",
    "cast_directed", "cast_area", "attack_bow", "attack_crossbow", "gethit", "die1", "die2",
    "onmount_ride_slow", "onmount_ride_fast", "onmount_stand", "onmount_attack", "onmount_attack_bow",
    "onmount_attack_crossbow", "onmount_slap_horse", "turn", "attack_unarmed_walk", "emote_bow",
    "emote_salute", "fidget3",
]

GROUPS = {
    "monster": (MONSTER_ACTIONS, lambda slot: slot * 110, range(0, 200)),
    "animal": (ANIMAL_ACTIONS, lambda slot: 22000 + (slot - 200) * 65, range(200, 400)),
    "people": (PEOPLE_ACTIONS, lambda slot: 35000 + (slot - 400) * 175, range(400, 2048)),
}

END_OF_FRAME = 0x7FFF7FFF


def group_of(slot):
    for name, (_, _, slots) in GROUPS.items():
        if slot in slots:
            return name
    raise ValueError(f"slot {slot} is out of range")


def first_block(slot):
    return GROUPS[group_of(slot)][1](slot)


def actions_of(slot):
    return GROUPS[group_of(slot)][0]


# ---------------------------------------------------------------- colours

def rgb_to_1555(r, g, b):
    value = ((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3)
    # Pure black is treated as "no colour" by some UO tools; use the darkest real colour instead.
    return value or 0x0421


def c1555_to_rgb(value):
    r = (value >> 10) & 0x1F
    g = (value >> 5) & 0x1F
    b = value & 0x1F
    return (r << 3 | r >> 2, g << 3 | g >> 2, b << 3 | b >> 2)


# ---------------------------------------------------------------- frames

class Frame:
    """One picture. pixels is a list of rows; each row holds palette indexes or None."""

    def __init__(self, center_x, center_y, width, height, pixels):
        self.center_x, self.center_y = center_x, center_y
        self.width, self.height = width, height
        self.pixels = pixels

    @property
    def anchor(self):
        """Where the creature stands (its tile point), in picture coordinates."""
        return self.center_x, self.center_y + self.height


def decode_block(data):
    """Returns (palette as 256 RGB tuples, list of Frame)."""
    palette = [c1555_to_rgb(v) for v in struct.unpack_from("<256H", data, 0)]
    start = 512
    count = struct.unpack_from("<I", data, start)[0]
    offsets = struct.unpack_from(f"<{count}I", data, start + 4)
    frames = []
    for off in offsets:
        p = start + off
        cx, cy, w, h = struct.unpack_from("<hhhh", data, p)
        p += 8
        pixels = [[None] * max(w, 0) for _ in range(max(h, 0))]
        if w > 0 and h > 0:
            while p + 4 <= len(data):
                header = struct.unpack_from("<I", data, p)[0]
                p += 4
                if header == END_OF_FRAME:
                    break
                run = header & 0xFFF
                x = (header >> 22) & 0x3FF
                y = (header >> 12) & 0x3FF
                if x & 0x200:
                    x -= 0x400
                if y & 0x200:
                    y -= 0x400
                x += cx
                y += cy + h
                for k in range(run):
                    if 0 <= y < h and 0 <= x + k < w:
                        pixels[y][x + k] = data[p + k]
                p += run
        frames.append(Frame(cx, cy, w, h, pixels))
    return palette, frames


def encode_block(palette_rgb, frames):
    """palette_rgb: up to 256 RGB tuples. frames: list of Frame. Returns the block bytes."""
    pal = [rgb_to_1555(*c) for c in palette_rgb] + [0] * (256 - len(palette_rgb))
    out = bytearray(struct.pack("<256H", *pal))

    bodies = []
    for f in frames:
        b = bytearray(struct.pack("<hhhh", f.center_x, f.center_y, f.width, f.height))
        for y, row in enumerate(f.pixels):
            x = 0
            while x < f.width:
                if row[x] is None:
                    x += 1
                    continue
                run_start = x
                while x < f.width and row[x] is not None and x - run_start < 0xFFF:
                    x += 1
                sx = run_start - f.center_x
                sy = y - f.center_y - f.height
                if not (-512 <= sx < 512 and -512 <= sy < 512):
                    raise ValueError("frame is too large (keep frames under 500x500 pixels)")
                header = ((sx & 0x3FF) << 22) | ((sy & 0x3FF) << 12) | (x - run_start)
                b += struct.pack("<I", header)
                b += bytes(row[run_start:x])
        b += struct.pack("<I", END_OF_FRAME)
        bodies.append(b)

    count = len(frames)
    header_size = 4 + 4 * count
    offsets, pos = [], header_size
    for b in bodies:
        offsets.append(pos)
        pos += len(b)
    out += struct.pack("<I", count) + struct.pack(f"<{count}I", *offsets)
    for b in bodies:
        out += b
    return bytes(out)


# ---------------------------------------------------------------- files

class AnimFile:
    """An anim*.idx + anim*.mul pair held in memory."""

    def __init__(self, idx=b"", mul=b""):
        self.entries = [struct.unpack_from("<iii", idx, i) for i in range(0, len(idx) - 11, 12)]
        self.mul = bytearray(mul)

    @classmethod
    def open(cls, idx_path, mul_path):
        return cls(open(idx_path, "rb").read(), open(mul_path, "rb").read())

    def read_block(self, block):
        if block >= len(self.entries):
            return None
        off, length, _ = self.entries[block]
        if off < 0 or length <= 0:
            return None
        return bytes(self.mul[off:off + length])

    def ensure(self, count):
        while len(self.entries) < count:
            self.entries.append((-1, -1, -1))

    def append_block(self, block, data):
        self.ensure(block + 1)
        self.entries[block] = (len(self.mul), len(data), 0)
        self.mul += data

    def alias_block(self, block, source_block):
        """Points a block at another block's data (no extra bytes)."""
        self.ensure(max(block, source_block) + 1)
        self.entries[block] = self.entries[source_block]

    def idx_bytes(self):
        return b"".join(struct.pack("<iii", *e) for e in self.entries)
