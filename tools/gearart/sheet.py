import sys
from PIL import Image
files = sys.argv[2:]; out = sys.argv[1]
tiles = []
for f in files:
    im = Image.open(f).convert("RGBA"); bb = im.getchannel("A").getbbox() or (0, 0, 1, 1)
    c = im.crop((bb[0]-2, bb[1]-2, bb[2]+2, bb[3]+2)); t = Image.new("RGBA", c.size, (120, 140, 120, 255)); t.alpha_composite(c); tiles.append(t)
H = max(t.height for t in tiles); W = sum(t.width + 4 for t in tiles)
s = Image.new("RGBA", (W, H), (255, 255, 255, 255)); x = 0
for t in tiles: s.paste(t, (x, 0)); x += t.width + 4
s.resize((s.width * 3, s.height * 3), Image.NEAREST).save(out)
