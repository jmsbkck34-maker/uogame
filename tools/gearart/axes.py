import os
HERE = os.path.dirname(os.path.abspath(__file__))
LOCAL = os.path.join(HERE, "local")
os.makedirs(LOCAL, exist_ok=True)
os.chdir(HERE)
import json, math
from measure import mask
P = {r["cls"]: r for r in json.load(open(os.path.join(LOCAL, "pieces.json")))}
out = {}
for cls in ["Katana","Broadsword","DoubleAxe","QuarterStaff","Mace","WarHammer","Dagger","Kryss","Spear","Bow","Crossbow","HeavyCrossbow","Buckler","MetalKiteShield","HeaterShield"]:
    gid = P[cls]["male"] if cls != "Katana" else 50627
    w, h, m = mask(gid)
    pts = [(x, y) for y in range(h) for x in range(w) if m[y][x]]
    n = len(pts); cx = sum(p[0] for p in pts)/n; cy = sum(p[1] for p in pts)/n
    sxx = sum((p[0]-cx)**2 for p in pts)/n; syy = sum((p[1]-cy)**2 for p in pts)/n; sxy = sum((p[0]-cx)*(p[1]-cy) for p in pts)/n
    ang = 0.5*math.atan2(2*sxy, sxx-syy)  # major axis angle from x axis
    ux, uy = math.cos(ang), math.sin(ang)
    if uy < 0: ux, uy = -ux, -uy   # point "down" the screen
    proj = [ (p[0]-cx)*ux + (p[1]-cy)*uy for p in pts ]
    perp = [ -(p[0]-cx)*uy + (p[1]-cy)*ux for p in pts ]
    lo, hi = min(proj), max(proj)
    out[cls] = dict(cx=cx, cy=cy, ux=ux, uy=uy, lo=lo, hi=hi, wlo=min(perp), whi=max(perp), deg=math.degrees(math.atan2(ux, uy)))
    print(f"{cls:16s} centre ({cx:.0f},{cy:.0f}) tilt {out[cls]['deg']:+.0f}deg from vertical  length {hi-lo:.0f} width {max(perp)-min(perp):.0f}")
json.dump(out, open(os.path.join(LOCAL, "axes.json"), "w"), indent=1)
