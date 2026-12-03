import json,random,runpy,struct,sys,zlib
from collections import Counter
from pathlib import Path
from PIL import Image,ImageDraw
r=Path(__file__).parent.parent/"shardwalker-terrain-fixes"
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
from collections import defaultdict
wanted={int(p.stem[2:],16) for p in source.glob("*.png")}
neighbors=defaultdict(Counter)
randomizer=random.Random(151)
# Scan a regular sample and a dispersed sample on the actual map grid.
samples=((x,y) for x in range(1,7167,3) for y in range(1,4095,3))
for x,y in samples:
    tile=land_at(x,y)
    if tile not in transitions:
        continue
    for dx,dy,name in ((-1,0,"left"),(1,0,"right"),(0,-1,"top"),(0,1,"bottom")):
        other=land_at(x+dx,y+dy)
        if other in wanted:
            neighbors[(tile,name)][other]+=1
result={f"{tile}:{name}":dict(counts.most_common(18)) for (tile,name),counts in neighbors.items()}
Path(__file__).with_name("map-neighbors.json").write_text(json.dumps(result))
print(f"Measured {len(result)} transition tile sides in Felucca")
