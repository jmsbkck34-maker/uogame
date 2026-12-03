import json,random,runpy,struct,sys,zlib
from collections import Counter
from pathlib import Path
from PIL import Image,ImageDraw
r=Path(__file__).parent
repo,uo=map(Path,sys.argv[1:])
world=runpy.run_path(str(repo/"tools/worldart/worldart.py"))
source=repo/"tools/worldart/land"
output=r/"art-final/land"
transitions={int(i):g for i,g in json.loads((r/"transition-map.json").read_text())["accepted"].items()}
land=(uo/"map0LegacyMUL.uop").read_bytes()
file_count=300
find={world["uop_hash"](f"build/map0legacymul/{i:08d}.dat"):i for i in range(file_count)}
chunks={}
p=struct.unpack_from("<q",land,12)[0]
while p:
    count,nxt=struct.unpack_from("<iq",land,p)
    for j in range(count):
        of,hl,cl,dl,key,flag=struct.unpack_from("<qiiiQH",land,p+12+34*j)
        if not of or key not in find: continue
        block=land[of+hl:of+hl+cl]
        chunks[find[key]]=zlib.decompress(block) if flag==1 else block
    p=nxt
assert chunks
def land_at(x,y):
    b=(x//8)*512+y//8
    data=chunks.get(b//4096)
    if data is None: return -1
    return struct.unpack_from("<H",data,(b%4096)*196+4+((y%8)*8+x%8)*3)[0]
seeds=random.Random(2811)
need={frozenset(x) for x in (("grass","sand"),("grass","rock"),("grass","dirt"),("forest","rock"),("dirt","snow"),("cave","void"))}
patches={}
for trial in range(11000):
    x=seeds.randrange(1,6130);y=seeds.randrange(1,4080)
    tile_ids=[[land_at(x+i,y+j) for i in range(7)] for j in range(7)]
    if any(not (source/f"0x{tile:04X}.png").is_file() for row in tile_ids for tile in row):
        continue
    matches=Counter(frozenset(transitions[i]) for row in tile_ids for i in row if i in transitions)
    for group in need:
        n=matches[group]
        if n>=4 and (group not in patches or patches[group][0]<n):
            patches[group]=(n,x,y,tile_ids)
    if len(patches)==len(need) and all(n>=7 for n,x,y,ids in patches.values()): break
assert patches
board=Image.new("RGB",(720,((len(patches)+1)//2)*241),"#272828")
caption=ImageDraw.Draw(board)
sz=21
for k,(pair,(n,x,y,tiles)) in enumerate(sorted(patches.items(),key=lambda e:sorted(e[0]))):
    ox=(k%2)*360
    oy=(k//2)*241
    caption.text((ox+9,oy+8),f"{' / '.join(sorted(pair))} at {x},{y}",fill="white")
    for panel in (0,1):
        x0=ox+9+panel*164
        y0=oy+42
        caption.text((x0,y0-16),"Before" if not panel else "Redraw",fill="white")
        for dy,row in enumerate(tiles):
            for dx,id in enumerate(row):
                name=f"0x{id:04X}.png"
                path=output/name if panel and (output/name).exists() else source/name
                tile=Image.open(path).convert("RGB").resize((sz,sz),Image.Resampling.NEAREST)
                board.paste(tile,(x0+dx*sz,y0+dy*sz))
board.save(r/"real-map-terrain-before-after.png")
print(f"Previewed {len(patches)} transition families at actual Felucca map coordinates.")
