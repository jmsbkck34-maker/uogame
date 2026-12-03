import ast,json,math,random,runpy,sys
from collections import Counter
from pathlib import Path
from statistics import mean,median
from PIL import Image,ImageDraw,ImageFilter

root=Path(__file__).parent
prior=root.parent/"shardwalker-terrain-fixes"
repo=Path(sys.argv[1])
src=repo/"tools/worldart/land"
out=root/"land"
out.mkdir(exist_ok=True)
data={int(i):v for i,v in json.loads((prior/"terrain-grid.json").read_text()).items()}
pairs={int(i):tuple(v) for i,v in json.loads((prior/"transition-map.json").read_text())["accepted"].items()}
neighbors=json.loads((root/"map-neighbors.json").read_text())
world=runpy.run_path(str(repo/"tools/worldart/worldart.py"))
groups={i:g for (kind,i),(_,g) in world["load_list"]().items() if kind=="land"}
script=ast.parse((prior/"build-transitions.py").read_text(encoding="utf-8-sig"))
for node in script.body:
    if isinstance(node,ast.Assign) and isinstance(node.targets[0],ast.Name) and node.targets[0].id=="refs":
        refs=ast.literal_eval(node.value)
functions=[node for node in script.body if isinstance(node,ast.FunctionDef) and node.name in ("prototype","score","alpha")]
exec(compile(ast.Module(body=functions,type_ignores=[]),"<previous transition classifier>","exec"))
protos={g:prototype(g) for g in refs}
targets={"grass","forest","jungle","sand","dirt","rock","cave","snow"}
known={i:p for i,p in pairs.items() if any(x in targets for x in p)}
image_cache={}
def original(i):
    if i not in image_cache:
        image_cache[i]=Image.open(src/f"0x{i:04X}.png").convert("RGB")
    return image_cache[i]

def palette(name,offset):
    # Midtones remain compatible with the deployed ground palette.
    bases={
      "grass":(69,93,51),"forest":(65,81,47),"jungle":(55,83,44),
      "dirt":(94,71,50),"sand":(166,141,98),"rock":(85,85,78),
      "cave":(58,55,59),"snow":(196,213,224),
    }
    base=bases[name]
    bias={
      "grass":(1.03,1.04,.69),"forest":(1.12,1,.68),"jungle":(.85,1.1,.71),
      "dirt":(1.15,.91,.62),"sand":(1.03,.92,.74),"rock":(.93,.95,.86),
      "cave":(.95,.95,1.06),"snow":(.86,.97,.92),
    }[name]
    return tuple(round(max(0,min(255,n+offset*k))) for n,k in zip(base,bias))
def wave(x,y,kx,ky,phase=0):
    return math.sin(math.tau*(kx*x+ky*y)/64+phase)
def point(image,x,y,color):
    if 0<=x<64 and 0<=y<64:
        image.putpixel((x,y),color)
def detail(image,name,i):
    rnd=random.Random(i*1187 + len(name)*47)
    draw=ImageDraw.Draw(image)
    def layout():
        return rnd.randrange(4,60),rnd.randrange(4,60)
    if name in ("grass","forest","jungle"):
        n=145 if name=="grass" else 110 if name=="forest" else 135
        for index in range(n):
            x,y=layout()
            if index%7==0 and name!="grass":
                leaf=(115,105,55) if name=="forest" else (112,107,47)
                draw.polygon([(x,y),(x+3,y-2),(x+4,y),(x+1,y+2)],fill=palette(name,-11))
                draw.line([(x,y),(x+3,y-1),(x+4,y)],fill=leaf)
                point(image,x+1,y,tuple(v-9 for v in leaf))
            else:
                bend=rnd.choice((-1,0,1))
                draw.line([(x-1,y+1),(x+1,y+1),(x+1,y)],fill=palette(name,rnd.randrange(-23,-11)))
                draw.line([(x,y),(x+bend,y-1),(x+bend,y-2)],fill=palette(name,rnd.randrange(11,25)))
                if index%3==0:
                    point(image,x+2,y,palette(name,6))
        if name=="forest":
            for _ in range(10):
                x,y=layout()
                draw.line([(x,y),(x+2,y-1),(x+5,y-1)],fill=(91,77,45))
                point(image,x+3,y-2,(113,91,52))
    elif name in ("rock","cave","dirt"):
        for j in range(84 if name=="dirt" else 119):
            x,y=layout()
            w=rnd.choice((1,2,2,3,4));h=rnd.choice((1,1,2))
            c=rnd.choice((5,8,11,13,17,23))
            draw.polygon([(x-w,y),(x-1,y-h),(x+w-1,y-h),(x+w,y),(x+1,y+1)],fill=palette(name,c-8))
            draw.line([(x-w,y),(x-1,y-h),(x+w-1,y-h)],fill=palette(name,c))
            point(image,x,y+1,palette(name,-12))
        if name in ("rock","cave"):
            for _ in range(7):
                x,y=layout()
                ex=x+rnd.choice((-4,-3,2,3,4))
                bend=rnd.randrange(2,5)
                path=[(x,y),(x+1,y-2),(ex,y-bend-1),(ex+1,y-bend-3)]
                draw.line(path,fill=palette(name,-20))
                for xx,yy in path:
                    point(image,xx+1,yy+1,palette(name,9))
    else:
        for j in range(126 if name=="sand" else 104):
            x,y=layout()
            point(image,x,y,palette(name,rnd.choice((-15,-10,-6,7,11,16,25))))
            if j%3==0:
                point(image,x+1,y,palette(name,rnd.choice((-9,4,13))))
        for _ in range(26):
            x,y=layout()
            w=rnd.randrange(3,8)
            draw.line([(x,y),(x+w//2,y-1),(x+w,y-1)],fill=palette(name,10))
            if name=="sand":
                draw.line([(x+1,y+1),(x+w//2,y),(x+w,y)],fill=palette(name,-9))
    return image

def blend(a,b,t):
    return tuple(round(a[k]+(b[k]-a[k])*t) for k in range(3))

surfaces={}
for name in targets:
    # Each variant fades into the same toroidal texture at the tile border.
    common=Image.new("RGB",(64,64))
    for y in range(64):
        for x in range(64):
            speck=random.Random((x%64)*229+(y%64)*1523).randrange(-6,7)
            waves=wave(x,y,1,2)*3.4+wave(x,y,2,-1)*2.1+wave(x,y,5,4)*2.6
            common.putpixel((x,y),palette(name,round(waves+speck)))
    for v in range(8):
        brushed=detail(common.copy(),name,v+37)
        for y in range(64):
            for x in range(64):
                depth=min(x,y,63-x,63-y)
                if depth<8:
                    t=min(1,depth/8)
                    brushed.putpixel((x,y),blend(common.getpixel((x,y)),brushed.getpixel((x,y)),t*t*(3-2*t)))
        surfaces[(name,v)]=brushed

def image_for(group,i):
    if group in targets: return surfaces[group,i%8]
    options=refs.get(group)
    return original(options[i%len(options)])

masks={i:alpha(i,*pair) for i,pair in pairs.items()}
assert all(masks.values()), "could not reconstruct a prior transition mask"
dirs=("left","right","top","bottom")
opposite={"left":"right","right":"left","top":"bottom","bottom":"top"}
def coord(side,step,depth):
    if side=="left": return depth,step
    if side=="right": return 63-depth,step
    if side=="top": return step,depth
    return step,63-depth
def side_mix(other,base,secondary,side,index):
    if other in pairs:
        a,b=pairs[other]
        if (a,b)==(base,secondary): return masks[other].getpixel(coord(side,index,1))/255
        if (b,a)==(base,secondary): return 1-masks[other].getpixel(coord(side,index,1))/255
        if base not in (a,b) and secondary not in (a,b): return None
        weight=masks[other].getpixel(coord(side,index,1))/255
        if secondary in (a,b):
            v=weight if b==secondary else 1-weight
            return 1.0 if v>.75 else None
        v=weight if b==base else 1-weight
        return 0.0 if v>.75 else None
    name=groups.get(other)
    if name==base: return 0.0
    if name==secondary: return 1.0
    return None

def better_mask(i,base,secondary):
    src_mask=masks[i]
    faded=src_mask.filter(ImageFilter.GaussianBlur(1.3))
    for side in dirs:
        counts={int(j):n for j,n in neighbors.get(f"{i}:{side}",{}).items()}
        total=sum(counts.values())
        if total<4: continue
        for step in range(64):
            samples=[]
            for j,count in counts.items():
                v=side_mix(j,base,secondary,opposite[side],step)
                if v is not None: samples.append((v,count))
            samples_total=sum(count for _,count in samples)
            if samples_total<4 or samples_total<total*.63: continue
            expect=sum(v*count for v,count in samples)/samples_total
            for depth in range(9):
                x,y=coord(side,step,depth)
                inherited=faded.getpixel((x,y))/255
                strength=(1-depth/9)**2 * min(.76,samples_total/42+.36)
                faded.putpixel((x,y),round(255*(inherited+(expect-inherited)*strength)))
    adjusted=faded.copy()
    for y in range(64):
        for x in range(64):
            t=faded.getpixel((x,y))/255
            if not 0<t<1: continue
            contour=(wave(x,y,7,4)*.041+wave(x,y,9,-6)*.022+wave(x,y,3,-4)*.025)
            near_edge=min(1,min(x,y,63-x,63-y)/7)
            t=max(0,min(1,t+contour*near_edge*math.sin(math.pi*t)))
            adjusted.putpixel((x,y),round(t*255))
    return adjusted

def repeats_as_floor(i):
    if pairs[i] != ("cave","void"):
        return False
    for side in dirs:
        counts=neighbors.get(f"{i}:{side}",{})
        total=sum(counts.values())
        if total<5 or counts.get(str(i),0)/total<.60:
            return False
    return True

stats=Counter()
for i,g in sorted(groups.items()):
    if i in known:
        a,b=known[i]
        if repeats_as_floor(i):
            img=image_for(a,i).copy()
            shade=masks[i]
            for y in range(64):
                for x in range(64):
                    depth=min(x,y,63-x,63-y)
                    weight=min(1,depth/12)*shade.getpixel((x,y))/255
                    color=img.getpixel((x,y))
                    img.putpixel((x,y),tuple(max(0,c-round(7*weight)) for c in color))
            stats["repeat floors"]+=1
        else:
            img=Image.composite(image_for(b,i//3),image_for(a,i),better_mask(i,a,b))
        stats["transition"]+=1
    elif i in pairs or i not in data or g not in targets:
        continue
    else:
        img=image_for(g,i)
        stats["base"]+=1
    img.save(out/f"0x{i:04X}.png",optimize=True)
(root/"summary.json").write_text(json.dumps(stats))
print(dict(stats))

