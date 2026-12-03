import json,sys,runpy
from pathlib import Path
from collections import Counter
from PIL import ImageStat
p=Path(sys.argv.pop(1))
exec(compile(p.read_text(encoding="utf-8-sig").split("available=")[0],str(p),"exec"))
groups={i:g for (kind,i),(_,g) in world["load_list"]().items() if kind=="land"}
import math
import random
from PIL import ImageDraw
base=Path(__file__).parent/"britain-path"
base.mkdir(exist_ok=True)
ids=range(0x3ff8,0x3ffc)
pack=runpy.run_path(str(repo/"tools/shardpack/shardpack.py"))
for i in ids:
 rng=random.Random(i)
 img=Image.new("RGB",(64,64))
 for y in range(64):
  for x in range(64):
   wave=math.sin(math.tau*(x+2*y)/64)*1.6+math.cos(math.tau*(3*x-y)/64)
   noise=round(wave+rng.randrange(-6,7))
   img.putpixel((x,y),(94+noise,73+noise,50+noise))
 d=ImageDraw.Draw(img)
 for _ in range(95):
  x,y=rng.randrange(2,62),rng.randrange(2,62)
  n=rng.randrange(5,15)
  d.line((x,y-1,x+rng.randrange(1,4),y-1),fill=(94+n,73+n,50+n))
  d.point((x+1,y),fill=(84,64,44))
 img.save(base/f"0x{i:04X}.png")
installed=Path.home()/"uo-shard-client/My Shard Local Test/ClientArt/ShardPack"
idx=(installed/"art.idx").read_bytes()
mul=(installed/"art.mul").read_bytes()
def has(i):
 off,n,_=struct.unpack_from("<iii",idx,i*12)
 return mul[off:off+n] if off>=0 and n>0 else None
for i in (0x3e9,0x400,*ids):
 f=source/f"0x{i:04X}.png"
 asset=pack["land_tile"](Image.open(f)) if f.exists() else None
 print(f"{i:04X} installed override={has(i) is not None} matches repository={asset is not None and has(i)==asset}")
old={}
raw=(uo/"artLegacyMUL.uop").read_bytes()
keys={world["uop_hash"](f"build/artlegacymul/{i:08d}.tga"):i for i in ids}
p=struct.unpack_from("<q",raw,12)[0]
while p:
 n,nextp=struct.unpack_from("<iq",raw,p)
 for j in range(n):
  o,head,size,_,key,_,flag=struct.unpack_from("<qiiiQIH",raw,p+12+j*34)
  if o and key in keys:
   b=raw[o+head:o+head+size]
   old[keys[key]]=(zlib.decompress(b) if flag==1 else b)[:2024]
 p=nextp
def diamond(data):
 im=Image.new("RGBA",(44,44))
 values=iter(struct.unpack("<1012H",data))
 for y in range(44):
  start=21-y if y<22 else y-22
  for x in range(start,44-start):
   c=next(values)
   im.putpixel((x,y),((c>>10&31)*8,(c>>5&31)*8,(c&31)*8,255))
 return im
board=Image.new("RGB",(1040,550),(35,37,34))
d=ImageDraw.Draw(board)
for panel in range(2):
 d.text((panel*520+10,8),["Installed ground","Redrawn path and current road"][panel],fill="white")
 for dx in range(11):
  for dy in range(12):
   i=land_at(1430+dx,1529+dy)
   if panel:
    path=base/f"0x{i:04X}.png" if i in ids else source/f"0x{i:04X}.png"
    data=pack["land_tile"](Image.open(path)) if path.exists() else None
   else:
    data=old.get(i) or has(i)
   if data and len(data)==2024:
    tile=diamond(data)
    board.paste(tile,(panel*520+244+22*(dx-dy),25+22*(dx+dy)),tile)
board.save(base.parent/"britain-path-preview.png")