"""Character-creation pictures: the large pre-class figures (drawn with Scenario from the pre-class model,
source/*.png) cut to the figure and scaled for the creation screen's paperdoll area.

Output: client-package/client-data/creation-doll/{male,female}.png, loaded by the client
(ShardCreationDoll.cs) from ClassicUO/Data/Client/creation-doll.

    tools/.venv/Scripts/python.exe tools/predoll/make.py
"""
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
OUT = HERE.parents[1] / "client-package" / "client-data" / "creation-doll"
HEIGHT = 205  # the old doll stood about 205 px tall, feet at y 224 of the 237 px area


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for name in ("male", "female"):
        im = Image.open(HERE / "source" / f"{name}.png").convert("RGBA")
        box = im.getchannel("A").point(lambda v: 255 if v > 16 else 0).getbbox()
        fig = im.crop(box)
        w = round(fig.width * HEIGHT / fig.height)
        fig = fig.resize((w, HEIGHT), Image.LANCZOS)
        fig.save(OUT / f"{name}.png")
        print(name, fig.size)


if __name__ == "__main__":
    main()
