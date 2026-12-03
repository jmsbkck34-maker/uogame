import json
import math
import runpy
import struct
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageStat

root = Path(__file__).parent
temp = root.parent
source_reader = temp / "shardwalker-terrain-detail/preview.py"
reader = source_reader.read_text(encoding="utf-8-sig").split("available=")[0]
exec(compile(reader,str(source_reader),"exec"))
root = Path(__file__).parent
out = root / "land"
out.mkdir(exist_ok=True)
pack = runpy.run_path(str(repo/"tools/shardpack/shardpack.py"))
groups = {i:g for (kind,i),(_,g) in world["load_list"]().items() if kind=="land"}
materials = {"grass","forest"}
eligible = {i for i,g in groups.items() if g in materials and
            (i not in transitions or set(transitions[i]) <= materials)}
cache = {}

def current(tile):
    if tile not in cache:
        cache[tile] = Image.open(source/f"0x{tile:04X}.png").convert("RGB")
    return cache[tile]

def field(x,y,k,l,phase=0):
    return math.sin(math.tau*(k*x+l*y)/64+phase)

def eased(t):
    t = max(0,min(1,t))
    return t*t*(3-2*t)

def redraw(tile):
    original = current(tile)
    mean = ImageStat.Stat(original).mean
    forest = groups[tile]=="forest"
    center = (61,78,45) if forest else (68,87,49)
    common = (65,83,47)
    image = Image.new("RGB",(64,64))
    for y in range(64):
        for x in range(64):
            # Two low-frequency bands break up the border taper without marking tile corners.
            feather = 18 + 6*field(x,y,1,1,.7) + 3*field(x,y,2,-1,1.3)
            weight = eased((min(x,y,63-x,63-y)-1)/feather)
            mottling = (1.35*field(x,y,1,2,.3) + 1.0*field(x,y,3,-1,1.2)
                         + 0.7*field(x,y,4,3,.8))
            fleck = ((x*23+y*47+(x*y*11))%17-8)*.64
            pixel = original.getpixel((x,y))
            varied = []
            for k in range(3):
                detail = (pixel[k]-mean[k])*.78
                value = common[k] + mottling + fleck + weight*(center[k]-common[k]+detail)
                varied.append(round(max(0,min(255,value))))
            image.putpixel((x,y),tuple(varied))
    return image

new = {i:redraw(i) for i in sorted(eligible)}
for tile,image in new.items():
    image.save(out/f"0x{tile:04X}.png",optimize=True)
print(f"Redrew {len(new)} grass and forest-floor tiles")

matches = []
for attempt in range(50000):
    if attempt == 0:
        rng = random.Random(720)
    x,y = rng.randrange(120,3980),rng.randrange(120,3975)
    tiles = [[land_at(x+dx,y+dy) for dx in range(9)] for dy in range(9)]
    if not all(i in eligible for row in tiles for i in row):
        continue
    count = sum(groups[i]=="forest" for row in tiles for i in row)
    joins = [(i,j,axis) for dy,row in enumerate(tiles) for dx,i in enumerate(row)
             for j,axis in ([(row[dx+1],0)] if dx<8 else [])+
             ([(tiles[dy+1][dx],1)] if dy<8 else []) if groups[i]!=groups[j]]
    if 16<=count<=65 and len(joins)>=8 and all(abs(x-a)+abs(y-b)>15 for a,b,_,_ in matches):
        matches.append((x,y,tiles,joins))
        if len(matches)==2:
            break
assert len(matches)==2

def diamond(img):
    packed = iter(struct.unpack("<1012H",pack["land_tile"](img)))
    image = Image.new("RGBA",(44,44))
    for y in range(44):
        start = 21-y if y<22 else y-22
        for x in range(start,44-start):
            pixel = next(packed)
            image.putpixel((x,y),((pixel>>10&31)*8,(pixel>>5&31)*8,(pixel&31)*8,255))
    return image

board = Image.new("RGB",(820,854),(40,42,39))
draw = ImageDraw.Draw(board)
for index,(x,y,tiles,joins) in enumerate(matches):
    for revised in (False,True):
        def get(i): return new[i] if revised else current(i)
        left = 410*revised
        top = 427*index
        draw.text((left+10,top+9),f"{'Redrawn' if revised else 'Current'} ground at Felucca {x}, {y}",fill="white")
        for dy,row in enumerate(tiles):
            for dx,i in enumerate(row):
                tile = diamond(get(i))
                board.paste(tile,(left+7+176+22*(dx-dy),top+25+22*(dx+dy)),tile)
        total = 0
        for i,j,axis in joins:
            for step in range(64):
                p,q = ((63,step),(0,step)) if axis==0 else ((step,63),(step,0))
                total += sum(abs(a-b) for a,b in zip(get(i).getpixel(p),get(j).getpixel(q)))/3
        print(f"{x},{y} {'redraw' if revised else 'current'} mean edge difference: {total/(64*len(joins)):.2f}")
board.save(root/"forest-seams-preview.png")
