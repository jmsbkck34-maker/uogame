"""Joins the previews in pieces/ into out/pieces-sheet.png (half size, side by side). Reads only our own preview PNGs."""
import os
import struct
import sys
import zlib

from overview import write_png


def read_png(path):
    data = open(path, "rb").read()
    width, height = struct.unpack(">II", data[16:24])
    pos, idat = 8, b""
    while pos < len(data):
        length = struct.unpack(">I", data[pos:pos + 4])[0]
        if data[pos + 4:pos + 8] == b"IDAT":
            idat += data[pos + 8:pos + 8 + length]
        pos += 12 + length
    raw = zlib.decompress(idat)
    stride = width * 3 + 1
    return width, height, [raw[y * stride + 1:(y + 1) * stride] for y in range(height)]  # filter type 0 rows


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    names = sys.argv[1:] or sorted(os.listdir(os.path.join(here, "pieces")))
    sheets = [read_png(os.path.join(here, "pieces", name, "preview.png")) for name in names]
    rows = []
    for y in range(0, min(s[1] for s in sheets), 2):
        row = bytearray()
        for width, _h, lines in sheets:
            line = lines[y]
            for x in range(0, width, 2):
                row += line[x * 3:x * 3 + 3]
            row += b"\xff\xff\xff" * 2
        rows.append(row)
    out = os.path.join(here, "out", "pieces-sheet.png")
    write_png(out, len(rows[0]) // 3, len(rows), rows)
    print(out, ", ".join(names))


if __name__ == "__main__":
    main()
