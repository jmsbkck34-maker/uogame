"""Apply the approved material palettes after steel.py and finish2d.py.

Run this again after a fresh armor render. Full layer renders replace the
directory, including its palette marker.
"""

from pathlib import Path

from PIL import Image


RAMPS = {
    "leather": ((32, 23, 20), (100, 63, 39), (182, 126, 80), (225, 177, 116)),
    "studded": ((24, 22, 27), (63, 53, 65), (137, 109, 112), (218, 192, 163)),
    "chain": ((26, 29, 33), (78, 87, 90), (143, 156, 152), (196, 207, 194)),
    "plate": ((18, 28, 38), (54, 77, 95), (112, 146, 167), (207, 224, 224)),
    "bone": ((38, 30, 22), (106, 87, 57), (172, 151, 103), (223, 211, 167)),
}
MODELS = Path(__file__).resolve().parent / "models"


def blend(low, high, fraction):
    return tuple(round(a + (b - a) * fraction) for a, b in zip(low, high))


def recolour(im, material, slot):
    ramp = RAMPS[material]
    pixels = im.load()
    bounds = im.getbbox()
    if bounds is None:
        return im
    left, top, right, bottom = bounds
    for y in range(top, bottom):
        for x in range(left, right):
            red, green, blue, alpha = pixels[x, y]
            luminance = (3 * red + 6 * green + blue) / 10
            if alpha == 0 or luminance < 33:
                continue
            span = 195 if material == "bone" else 216
            position = max(0, min(2.999, (luminance - 25) * 3 / span))
            step = int(position)
            colour = blend(ramp[step], ramp[step + 1], position - step)
            if material == "studded" and red > 1.25 * green and luminance > 106:
                colour = blend(colour, (185, 170, 148), 0.55)
            if material in ("chain", "bone") and slot == "legs" and y >= 79 and red > 1.26 * green:
                colour = blend(colour, (87, 61, 42), 0.3)
            pixels[x, y] = (*colour, alpha)
    return im


def main():
    total = 0
    for material in RAMPS:
        for folder in sorted(MODELS.glob(f"armor3d-preclass-*-{material}-*")):
            marker = folder / ".armor-palette-v1"
            if marker.exists():
                continue
            slot = folder.name.rsplit("-", 1)[1]
            frames = sorted(folder.rglob("*.png"))
            for path in frames:
                with Image.open(path) as source:
                    result = recolour(source.convert("RGBA"), material, slot)
                result.save(path)
            marker.touch()
            total += len(frames)
    print(f"Recoloured {total} armor frames.")


if __name__ == "__main__":
    main()
