"""Plate armour layers rendered pale beige; this turns them into dark-to-bright steel (contrast up, cool ramp).

    tools/.venv/Scripts/python.exe tools/animforge/steel.py

Runs on models/armor3d-*-plate-*; a .steel marker in each folder stops it being applied twice (a fresh render of
the layer deletes the folder, and the marker with it).
"""
from pathlib import Path
from PIL import Image

HERE = Path(__file__).resolve().parent
LO, MID, HI = (30, 33, 42), (96, 104, 118), (200, 207, 218)


def steel(im):
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a == 0 or (r < 40 and g < 30 and b < 30):  # empty, or the dark outline
                continue
            lum = (0.3 * r + 0.59 * g + 0.11 * b) / 255
            lum = max(0.0, min(1.0, (lum - 0.5) * 2.0 + 0.5))
            if lum < 0.6:
                t, c0, c1 = lum / 0.6, LO, MID
            else:
                t, c0, c1 = (lum - 0.6) / 0.4, MID, HI
            px[x, y] = tuple(int(c0[i] + (c1[i] - c0[i]) * t) for i in range(3)) + (a,)
    return im


def grey(im):
    """The robe: a dyeable item, hued in game by brightness. Rendered cream it sat at the white end of every dye
    (a grey robe came out a glowing white ghost); neutral mid-grey shading puts dyes in the middle of their ramp."""
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a == 0 or (r < 40 and g < 30 and b < 30):
                continue
            lum = (0.3 * r + 0.59 * g + 0.11 * b) / 255
            v = int(255 * max(0.08, min(0.8, 0.45 + (lum - 0.76) * 1.2)))
            px[x, y] = (v, v, v, a)
    return im


def main():
    for md in sorted((HERE / "models").glob("robe3d-*")):
        mark = md / ".grey"
        if mark.exists():
            continue
        for p in md.rglob("*.png"):
            grey(Image.open(p).convert("RGBA")).save(p)
        mark.write_text("dye-neutral grey applied" + chr(10))
        print("grey:", md.name)
    for md in sorted((HERE / "models").glob("armor3d-*-plate-*")):
        mark = md / ".steel"
        if mark.exists():
            continue
        for p in md.rglob("*.png"):
            steel(Image.open(p).convert("RGBA")).save(p)
        mark.write_text("steel ramp applied\n")
        print("steel:", md.name)


if __name__ == "__main__":
    main()
