import json,math,random,runpy,sys
from collections import Counter
from pathlib import Path
from statistics import mean, median
from PIL import Image,ImageDraw,ImageFilter

root=Path(__file__).parent
repo=Path(sys.argv[1])
ground=repo/"tools/worldart/land"
static=repo/"tools/worldart/static"
data={int(i):v for i,v in json.loads((root/"terrain-grid.json").read_text()).items()}
out=root/"art-final"
land=out/"land"
objects=out/"static"
land.mkdir(parents=True,exist_ok=True)
objects.mkdir(parents=True,exist_ok=True)
def ids(text):
    for part in text.split():
        x,_,y=part.partition("-")
        yield from range(int(x,16),int(y or x,16)+1)
def material(*values):
    return tuple(values)
refs={
 "grass":(0x03,0x04,0x05,0x06), "forest":(0xC4,0xC5,0xC6,0xC7),
 "jungle":(0xAC,0xAD,0xAE,0xAF), "sand":(0x16,0x17,0x18,0x19),
 "dirt":(0x75,0x76,0x77,0x78), "rock":(0xE4,0xE5,0xE6,0xE7),
 "cave":(0x245,0x246,0x247,0x248), "snow":(0x11A,0x11B,0x11C,0x11D),
 "void":(1,), "furrows":(9,0xE,0x150), "embank":(0x98C,0x98D,0x98E,0x98F),
 "sand stone":(0x446,0x447,0x448,0x449), "obsidian":(0x3FB5,0x3FB6,0x3FB7),
 "water":(0xA8,0xA9,0xAA,0xAB), "tree":(0x2E73,0x2EC3,0x2EDA),
 "acid":(0x2E1D,0x2E2B,0x2E31), "cobblestones":(0x3E9,0x3EA,0x3EB), "leaves":(0x3AF0,0x3AF1,0x3AF2), "lava":(0x1F4,0x1F5,0x1F6,0x1F7),
}
ranges=[
 ("grass","sand","003B-003E 03C0-03C1 03C3-03C6"),
 ("grass","rock","0231-0234 0239-0243 067D-0680 06D2-06D6 06D8-06D9"),
 ("grass","dirt","036F-0376 03CB-03CE 0681-0684"),
 ("grass","forest","06B5-06BA"),
 ("forest","rock","00ED-00F3 0709-070C 0715-071C"),
 ("forest","dirt","015D-0168 054F-0552"),
 ("forest","sand","0653 0655"),
 ("sand","grass","001D-003A 0044-0046 0048-004B 01A8-01AB 0282-0285 028A-028D 03B9 03BB-03BE 064B-064D 0650 0652 0659"),
 ("sand","rock","011E-0121 0126-0129"),
 ("sand","dirt","0335-033C 0342-0344 034D 034F-0354"),
 ("dirt","grass","0079-007C 0082-0083 0085-00A7 02E5-02FF 0367-036E 0777-0791"),
 ("dirt","forest","014C-014F 0169-0174 0547-054E 0597 0599-059C 059E"),
 ("dirt","rock","00DC-00E3 0141-0144 03A5-03A8 03F6-03F7 03F9-0405 06F3-06FA"),
 ("dirt","cave","01DC-01E7 01EC-01EF 0623-0627 0629-062D 062F-0631 0633-0635"),
 ("dirt","sand","02D0 02D2 02D4 02D6 033D-0340 0345-0349 034B-034C"),
 ("dirt","snow","0309-030B 0312 038D-0390 0396-039C"),
 ("jungle","rock","00EC 00FC-0103"),
 ("jungle","dirt","01F0-01F1 026E-0271"),
 ("jungle","sand","0286-0289"),
 ("jungle","forest","05F5-05F8"),
 ("snow","rock","010C-010F 0114-0117 012E-0131 0745 0747 0751 0755 0757-0758"),
 ("snow","dirt","0385-038C 0391-0392 0394 03A1-03A3 03A9-03AC"),
 ("rock","forest","00F4-00F7 0104-0107 070F 0714"),
 ("rock","grass","0235-0238 06CD 06CF-06D1"),
 ("rock","sand","0122-0125"),
 ("rock","snow","0110-0113 074A"),
 ("rock","void","01D3-01DA 09EC-09F7"),
 ("cave","void","024A-0259 0262-0265 02BC-02BE 02C0-02C1"),
 ("cave","void","07EC-07F1 0833-0838"),
 ("furrows","grass","000A-000D 000F-0015 0151-0159"),
 ("embank","grass","098C-099F"),
 ("embank","forest","09AC-09BF"),
 ("sand stone","grass","0456-0479"),
 ("obsidian","rock","3FC1-3FC3 3FC5-3FC8"),
 ("acid","rock","2E3B"),
]
pairs={}
for a,b,rng in ranges:
    for i in ids(rng):
        if i in data:
            assert i not in pairs,(i,a,b,pairs.get(i))
            pairs[i]=(a,b)
# The later desert terrain family includes both warm sand/dirt and saturated green corners.
for a,b,rng in [
    ("sand","grass","001C 0032"),
    ("furrows","grass","0013"),
    ("cave","void","0834 0839 2738 2745"),
    ("cobblestones","grass","0685-0688 0694"),
    ("jungle","forest","05A1-05A2 05A6"),
    ("dirt","jungle","0272-0275"),
    ("sand","dirt","2E69 2E6A 2E6B 2E6F-2E72 2E75-2E76 2E78 2E7B 2E7E 2E7F 2E81 2E84 2E85 2E8A 2E8F 2E92 2E94 2E95 2E97 2E98 2E9D-2EA2 2EA4-2EA9 2EAC 2EAF 2EB1 2EB5 2EB6 2EB8 2EBA 2EBF 2EC1 2ECC 2ECF 2ED0 2ED2 2ED3 2ED4 2ED5 2ED6 2ED9 2EE3-2EE8 2EEB-2EED 2EEF-2EF1 2EF7-2EFB 2EFD 2F00 2F02 2F03 2F06 2F08-2F09 2F0C-2F0E"),
]:
    for i in ids(rng):
        if i in data:
            pairs[i]=(a,b)
for i,row in data.items():
    if row["group"]!="tree": continue
    q=row["grid"]
    rich_green=sum(g>r*.93 and g>b*1.13 and r<115 for r,g,b in q)
    tan=sum(r>144 and r>g*1.09 and g>b*1.11 for r,g,b in q)
    dark=sum(r<127 and r>g*1.10 for r,g,b in q)
    if rich_green>=7 and rich_green<=132:
        pairs[i]=("dirt","grass")
    elif tan>=9 and dark>=9:
        pairs[i]=("sand","dirt")

# Pick up shoreline land only when the original has a coherent blue region beside a land material.
for i,row in data.items():
    if row["group"] not in {"sand","grass","forest","dirt","rock","jungle","leaves"}:
        continue
    wet=[b>g+12 and g>r+7 for r,g,b in row["grid"]]
    if 7<=sum(wet)<=134 and any(wet[j] for j in range(144) if j%12 in (0,11) or j//12 in (0,11)):
        pairs[i]=(row["group"],"water")
def source(i):
    return Image.open(ground/f"0x{i:04X}.png").convert("RGB")
water_ids=refs["water"]
old=source(water_ids[0])
base=tuple(round(mean(pixel[k] for pixel in old.get_flattened_data())) for k in range(3))
colors=[tuple(max(0,min(255,base[k]+offset*(k+4))) for k in range(3)) for offset in (-2,-1,0,1,2)]
common=Image.new("RGB",(64,64))
for y in range(64):
    for x in range(64):
        u,v=x*math.tau/64,y*math.tau/64
        t=.68*math.sin(u+4*v+math.sin(2*u+v)*.6)+.27*math.sin(2*u-3*v+.35*math.cos(2*v))
        common.putpixel((x,y),colors[0 if t<-.62 else 1 if t<-.30 else 4 if t>.78 else 3 if t>.48 else 2])
water=[]
for i,(dx,dy) in zip(water_ids,((0,0),(11,5),(25,9),(39,14))):
    frame=Image.new("RGB",(64,64))
    frame.putdata([common.getpixel(((x+dx)%64,(y+dy)%64)) for y in range(64) for x in range(64)])
    frame.save(land/f"0x{i:04X}.png",optimize=True)
    water.append(frame)
assert all(im.histogram()==water[0].histogram() for im in water)

base_art={name:[source(i) for i in values] for name,values in refs.items()}
base_art["water"]=water
def prototype(name):
    if name=="void": return (1,2,4)
    p=[cell for i in refs[name] for cell in data[i]["grid"]]
    return tuple(median(c[k] for c in p) for k in range(3))
protos={g:prototype(g) for g in refs}
def score(c,a,b):
    r,g,blue=c
    if b=="water": return (blue-g)*1.2+(g-r)*.87
    if b=="grass" and a in {"dirt","embank","furrows","cobblestones"}:
        return (g-r)+.22*(g-blue)
    if b in {"grass","forest"} and a in {"dirt","embank","furrows","sand","sand stone"}:
        return (g-r)*1.04 + g*.16 - blue*.37
    if a in {"grass","forest"} and b in {"dirt","embank","furrows"}:
        return (r-g)*1.04 - g*.16 + blue*.37
    if a=="grass" and b=="forest": return r-g+blue*.06
    if a=="jungle" and b=="forest": return r-g
    if a in {"grass","forest","jungle"} and b=="rock": return blue*.9 + (r-g)*.20
    if a=="rock" and b in {"grass","forest"}: return -(blue*.9+(r-g)*.20)
    ra,ga,ba=protos[a]
    rb,gb,bb=protos[b]
    return (rb-ra)*r+(gb-ga)*g+(bb-ba)*blue

def alpha(i,a,b):
    grid=data[i]["grid"]
    series=[score(c,a,b) for c in grid]
    order=sorted(series)
    low,high=order[4],order[-5]
    contrast=high-low
    div=math.dist(protos[a],protos[b])
    # Distinguish small corners from texture noise with a visible difference and a contiguous edge.
    if contrast<max(3,div*.10): return None
    best=None
    for n in range(5,139):
        if order[n]==order[n-1]: continue
        p=mean(order[:n]);q=mean(order[n:])
        variance=n*(144-n)*(q-p)**2
        if best is None or variance>best[0]:
            best=(variance,(order[n]+order[n-1])*.5,p,q)
    if best is None: return None
    _,cut,p,q=best
    if b=="grass" and a in {"dirt","embank","furrows","cobblestones"} and high>13 and low<1:
        cut=max(3,min(10,cut))
        p=mean([z for z in series if z<=cut])
        q=mean([z for z in series if z>cut])
    if a=="sand" and b=="dirt" and data[i]["group"]=="tree" and contrast<25*div:
        return None
    boundary=[n for n in range(144) if n%12 in (0,11) or n//12 in (0,11)]
    bits=[v>cut for v in series]
    if not (any(bits[n] for n in boundary) and not all(bits[n] for n in boundary)) and not (a,b)==("acid","rock"):
        return None
    def biggest(state):
        remain={k for k,v in enumerate(bits) if v==state}
        most=0
        while remain:
            queue=[remain.pop()]
            count=0
            while queue:
                n=queue.pop();count+=1
                x,y=n%12,n//12
                for xx,yy in ((x+1,y),(x-1,y),(x,y+1),(x,y-1)):
                    if 0<=xx<12 and 0<=yy<12 and yy*12+xx in remain:
                        remain.remove(yy*12+xx);queue.append(yy*12+xx)
            most=max(count,most)
        return most
    minority=min(sum(bits),144-sum(bits))
    if not minority or min(biggest(True),biggest(False))<max(3,minority*.43): return None
    width=(q-p)*(.90 if {a,b}=={"grass","forest"} else .83 if "sand" in (a,b) else .62)
    edge=Image.new("L",(12,12))
    values=[]
    for n,v in enumerate(series):
        x,y=n%12,n//12
        neighbors=[series[yy*12+xx] for xx,yy in ((x+1,y),(x-1,y),(x,y+1),(x,y-1)) if 0<=xx<12 and 0<=yy<12]
        t=((v*.8+mean(neighbors)*.2)-cut)/max(1,width)+.5
        t=min(1,max(0,t))
        values.append(round(255*t*t*(3-2*t)))
    edge.putdata(values)
    return edge.resize((64,64),Image.Resampling.BICUBIC).filter(ImageFilter.GaussianBlur(.55))

accepted={}
rejected={}
for i,(a,b) in sorted(pairs.items()):
    mask=alpha(i,a,b)
    if mask is None:
        rejected[i]=(a,b)
        continue
    texture_a=base_art[a][i%len(base_art[a])]
    texture_b=base_art[b][(i//3)%len(base_art[b])]
    result=Image.composite(texture_b,texture_a,mask)
    result.save(land/f"0x{i:04X}.png",optimize=True)
    accepted[i]=[a,b]
for i in range(0x1797,0x179D):
    path=static/f"0x{i:04X}.png"
    body=Image.open(path).convert("RGBA")
    clean=body.copy()
    w,h=body.size
    changed=0
    def luma(p): return p[0]*.21+p[1]*.72+p[2]*.07
    for y in range(h):
        for x in range(w):
            pix=body.getpixel((x,y))
            if pix[3]==0: continue
            nbr=tuple((x+dx,y+dy) for dx,dy in ((-1,0),(1,0),(0,-1),(0,1)))
            if all(0<=a<w and 0<=b<h and body.getpixel((a,b))[3] for a,b in nbr): continue
            samples=[body.getpixel((a,b)) for a in range(max(0,x-3),min(w,x+4)) for b in range(max(0,y-3),min(h,y+4)) if body.getpixel((a,b))[3]]
            if not samples: continue
            reference=sorted(samples,key=luma)[len(samples)//2]
            if luma(pix)<luma(reference)-9:
                clean.putpixel((x,y),reference)
                changed+=1
    assert clean.getchannel("A").tobytes()==body.getchannel("A").tobytes()
    if changed: clean.save(objects/path.name,optimize=True)
    print(path.name,changed,"dark rim pixels corrected")

for index,(first,last) in enumerate(((0,140),(140,280),(280,420),(420,560),(560,700))):
    group=list(accepted)[first:last]
    if not group: continue
    board=Image.new("RGB",(16*66,((len(group)+15)//16)*68),"#2d292a")
    note=ImageDraw.Draw(board)
    for j,i in enumerate(group):
        x,y=(j%16)*66,(j//16)*68
        orig=Image.new("RGB",(12,12))
        orig.putdata([tuple(map(round,q)) for q in data[i]["grid"]])
        board.paste(orig.resize((28,28),Image.Resampling.NEAREST),(x+2,y))
        rep=Image.open(land/f"0x{i:04X}.png").resize((30,30),Image.Resampling.NEAREST)
        board.paste(rep,(x+30,y))
        note.text((x+6,y+34),f"{i:04X}",fill="white")
    board.save(root/f"transition-review-{index}.png")
(root/"transition-map.json").write_text(json.dumps({"accepted":accepted,"rejected":rejected},indent=2))
print("transition textures",len(accepted),"candidates left unchanged",len(rejected))
print("examples unchanged",[(f"{i:04X}",a,b) for i,(a,b) in list(rejected.items())[:45]])

