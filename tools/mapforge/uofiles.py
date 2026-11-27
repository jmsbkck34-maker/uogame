"""Readers/writers for the Ultima Online map files MapForge edits.

Land:    map0LegacyMUL.uop  (UOP container of fixed 0xC4000-byte chunks, 4096 blocks each)
Statics: staidx0.mul / statics0.mul (index of 12-byte entries per 8x8 block, 7-byte records)

Block order is column-major: block = (x // 8) * (height // 8) + (y // 8).
"""
import struct

MASK = 0xFFFFFFFF
LAND_BLOCK = 196          # 4-byte header + 64 tiles * (ushort id, sbyte z)
BLOCKS_PER_CHUNK = 4096


def _rot(x, k):
    return ((x << k) | (x >> (32 - k))) & MASK


def hash_little2(s: str) -> int:
    """Port of ModernUO's UOPFiles.HashLittle2 (Jenkins lookup3)."""
    length = len(s)
    a = b = c = (0xDEADBEEF + length) & MASK
    k = 0
    o = [ord(ch) for ch in s]
    while length > 12:
        a = (a + o[k] + (o[k + 1] << 8) + (o[k + 2] << 16) + (o[k + 3] << 24)) & MASK
        b = (b + o[k + 4] + (o[k + 5] << 8) + (o[k + 6] << 16) + (o[k + 7] << 24)) & MASK
        c = (c + o[k + 8] + (o[k + 9] << 8) + (o[k + 10] << 16) + (o[k + 11] << 24)) & MASK
        a = (a - c) & MASK; a ^= _rot(c, 4); c = (c + b) & MASK
        b = (b - a) & MASK; b ^= _rot(a, 6); a = (a + c) & MASK
        c = (c - b) & MASK; c ^= _rot(b, 8); b = (b + a) & MASK
        a = (a - c) & MASK; a ^= _rot(c, 16); c = (c + b) & MASK
        b = (b - a) & MASK; b ^= _rot(a, 19); a = (a + c) & MASK
        c = (c - b) & MASK; c ^= _rot(b, 4); b = (b + a) & MASK
        length -= 12
        k += 12
    if length:
        tail = o[k:k + length] + [0] * (12 - length)
        if length > 8:
            c = (c + tail[8] + (tail[9] << 8) + (tail[10] << 16) + (tail[11] << 24)) & MASK
        if length > 4:
            b = (b + tail[4] + (tail[5] << 8) + (tail[6] << 16) + (tail[7] << 24)) & MASK
        a = (a + tail[0] + (tail[1] << 8) + (tail[2] << 16) + (tail[3] << 24)) & MASK
        c ^= b; c = (c - _rot(b, 14)) & MASK
        a ^= c; a = (a - _rot(c, 11)) & MASK
        b ^= a; b = (b - _rot(a, 25)) & MASK
        c ^= b; c = (c - _rot(b, 16)) & MASK
        a ^= c; a = (a - _rot(c, 4)) & MASK
        b ^= a; b = (b - _rot(a, 14)) & MASK
        c ^= b; c = (c - _rot(b, 24)) & MASK
    return (b << 32) | c


def read_uop_chunks(data: bytes, root: str, ext: str = ".dat", precision: int = 8, max_entries: int = 0x14000):
    """Returns {chunk index: (data offset, size)} for an uncompressed UOP map file."""
    if struct.unpack_from("<I", data, 0)[0] != 0x50594D:
        raise ValueError("not a UOP file")
    next_block = struct.unpack_from("<q", data, 12)[0]
    table = {}
    while next_block:
        count, next_block_new = struct.unpack_from("<iq", data, next_block)
        pos = next_block + 12
        for _ in range(count):
            offset, header_len, comp_len, decomp_len, name_hash, _adler, flag = struct.unpack_from("<qiiiQIh", data, pos)
            pos += 34
            if offset and comp_len > 0:
                if flag != 0:
                    raise ValueError("compressed UOP map entries are not supported")
                table[name_hash] = (offset + header_len, decomp_len)
        next_block = next_block_new
    chunks = {}
    for i in range(max_entries):
        if not table:
            break
        h = hash_little2(f"build/{root}/{i:0{precision}d}{ext}")
        if h in table:
            chunks[i] = table.pop(h)
    return chunks


class LandMap:
    """Land tiles of one facet, edited in place inside a bytearray copy of the UOP file."""

    def __init__(self, data: bytearray, root: str, width: int, height: int):
        self.data = data
        self.width = width
        self.height = height
        self.bh = height // 8
        self.chunks = read_uop_chunks(bytes(data), root)

    def _offset(self, x, y):
        block = (x // 8) * self.bh + (y // 8)
        chunk, in_chunk = divmod(block, BLOCKS_PER_CHUNK)
        base, size = self.chunks[chunk]
        if (in_chunk + 1) * LAND_BLOCK > size:
            raise IndexError("block outside chunk")
        return base + in_chunk * LAND_BLOCK + 4 + ((y % 8) * 8 + (x % 8)) * 3

    def get(self, x, y):
        off = self._offset(x, y)
        tile_id, z = struct.unpack_from("<Hb", self.data, off)
        return tile_id, z

    def set(self, x, y, tile_id, z):
        struct.pack_into("<Hb", self.data, self._offset(x, y), tile_id, z)


class Statics:
    """Static tiles of one facet. Edited blocks are appended to the statics file."""

    def __init__(self, idx: bytes, mul: bytes, height: int):
        self.idx = bytearray(idx)
        self.mul = bytearray(mul)
        self.bh = height // 8

    def block_entries(self, bx, by):
        lookup, length, _extra = struct.unpack_from("<iii", self.idx, (bx * self.bh + by) * 12)
        if lookup < 0 or length <= 0:
            return []
        out = []
        for i in range(length // 7):
            tile_id, x, y, z, hue = struct.unpack_from("<HBBbH", self.mul, lookup + i * 7)
            out.append((tile_id, x, y, z, hue))
        return out

    def set_block(self, bx, by, entries):
        pos = (bx * self.bh + by) * 12
        extra = struct.unpack_from("<i", self.idx, pos + 8)[0]
        if not entries:
            struct.pack_into("<iii", self.idx, pos, -1, 0, extra)
            return
        lookup = len(self.mul)
        for tile_id, x, y, z, hue in entries:
            self.mul += struct.pack("<HBBbH", tile_id, x, y, z, hue)
        struct.pack_into("<iii", self.idx, pos, lookup, len(entries) * 7, extra)
