"""Pulls the combat data out of the server code: every weapon, every creature (stats, AI, damage, skills) and how
many of each the world spawns. Writes tools/design/weapons.csv, creatures.csv and data.json (for the design page).

    python extract_combat.py

Numbers are the pre-AOS ("Old") values, the ones this shard uses (UOR-era rules).
"""
import csv
import json
import os
import re
from collections import Counter, defaultdict

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
CONTENT = os.path.join(REPO, "Projects", "UOContent")
WEAPONS = os.path.join(CONTENT, "Items", "Weapons")
MOBILES = os.path.join(CONTENT, "Mobiles")
SPAWNS = os.path.join(REPO, "Distribution", "Data", "Spawns")

NUM = r"(-?\d+(?:\.\d+)?)"


def num(v):
    return float(v) if "." in v else int(v)


def read(path):
    return open(path, encoding="utf-8", errors="replace").read()


# ------------------------------------------------------------------ spawns

def spawn_counts():
    counts = Counter()
    places = defaultdict(set)
    for root, _, files in os.walk(SPAWNS):
        for f in files:
            if not f.endswith(".json"):
                continue
            try:
                data = json.load(open(os.path.join(root, f), encoding="utf-8"))
            except Exception:
                continue
            for sp in data:
                for e in sp.get("entries", []):
                    name = e.get("name", "").split()[0]
                    counts[name.lower()] += e.get("maxCount", 1)
                    places[name.lower()].add(os.path.splitext(f)[0])
    return counts, places


# ------------------------------------------------------------------ weapons

BASES = {  # base class -> (skill, type, animation)
    "BaseSword": ("Swords", "Slashing", "Slash1H"), "BaseAxe": ("Swords", "Axe", "Slash2H"),
    "BaseKnife": ("Swords", "Slashing", "Slash1H"), "BasePoleArm": ("Swords", "Polearm", "Slash2H"),
    "BaseBashing": ("Macing", "Bashing", "Bash1H"), "BaseStaff": ("Macing", "Staff", "Bash2H"),
    "BaseSpear": ("Fencing", "Piercing", "Pierce2H"), "BaseRanged": ("Archery", "Ranged", "ShootXBow"),
    "BaseThrown": ("Throwing", "Thrown", "Throwing"),
}


def crafted():
    """Weapon types that a craft system makes (blacksmithy, bowcraft, carpentry...)."""
    out = defaultdict(set)
    for root, _, files in os.walk(os.path.join(CONTENT, "Engines", "Craft")):
        for f in files:
            if f.startswith("Def") and f.endswith(".cs"):
                for m in re.finditer(r"typeof\((\w+)\)", read(os.path.join(root, f))):
                    out[m.group(1)].add(f[3:-3])
    return out


def loot_types():
    """Weapon types named in the loot tables (what monsters can drop)."""
    text = ""
    for f in ("Loot.cs", "LootPack.cs"):
        for root, _, files in os.walk(os.path.join(CONTENT, "Misc")):
            if f in files:
                text += read(os.path.join(root, f))
    return set(re.findall(r"typeof\((\w+)\)", text))


def weapons():
    spawns, _ = spawn_counts()
    crafts = crafted()
    loot = loot_types()
    classes = {}
    for root, _, files in os.walk(WEAPONS):
        folder = os.path.relpath(root, WEAPONS).split(os.sep)[0]
        for f in files:
            if not f.endswith(".cs"):
                continue
            text = read(os.path.join(root, f))
            for m in re.finditer(r"class\s+(\w+)\s*:\s*(\w+)", text):
                classes[m.group(1)] = (m.group(2), text, folder)

    def base_info(cls, depth=0):
        if cls in BASES:
            return BASES[cls]
        parent = classes.get(cls, (None,))[0]
        return base_info(parent, depth + 1) if parent and depth < 6 else (None, None, None)

    rows = []
    for cls, (parent, text, folder) in sorted(classes.items()):
        if cls.startswith("Base") or folder in ("Abilities",) or "abstract" in text.split(f"class {cls}")[0][-40:]:
            continue
        skill, wtype, anim = base_info(cls)
        if not skill:
            continue

        def g(prop):
            m = re.search(prop + r"\s*=>\s*" + NUM, text)
            return num(m.group(1)) if m else ""

        m = re.search(r"DefSkill\s*=>\s*SkillName\.(\w+)", text)
        skill = m.group(1) if m else skill
        m = re.search(r"DefAnimation\s*=>\s*WeaponAnimation\.(\w+)", text)
        anim = m.group(1) if m else anim
        name = re.sub(r"(?<!^)(?=[A-Z])", " ", cls)
        two = "2H" in anim or skill == "Archery" or wtype in ("Staff", "Polearm")
        mn, mx, spd = g("OldMinDamage"), g("OldMaxDamage"), g("OldSpeed")
        rows.append({
            "weapon": name, "class": cls, "group": folder, "skill": skill, "type": wtype,
            "hands": 2 if two else 1, "str": g("OldStrengthReq"), "min": mn, "max": mx, "speed": spd,
            "avg_dmg": round((mn + mx) / 2, 1) if mn != "" and mx != "" else "",
            "dps_index": round((mn + mx) / 2 * spd / 100, 1) if mn != "" and mx != "" and spd != "" else "",
            "range": g("DefMaxRange") or (10 if skill in ("Archery",) else ""),
            "era": "SE" if folder == "SE Weapons" else "ML" if folder == "ML Weapons" else
                   "artifact" if folder == "Artifacts" else "classic",
            "crafted_by": ",".join(sorted(crafts.get(cls, []))), "in_loot": cls in loot,
            "spawned": spawns.get(cls.lower(), 0),
            "ability1": (re.search(r"PrimaryAbility\s*=>\s*WeaponAbility\.(\w+)", text) or [None, ""])[1],
            "ability2": (re.search(r"SecondaryAbility\s*=>\s*WeaponAbility\.(\w+)", text) or [None, ""])[1],
        })
    return rows


# ------------------------------------------------------------------ creatures

def creatures():
    spawns, places = spawn_counts()
    rows = []
    for root, _, files in os.walk(MOBILES):
        folder = os.path.relpath(root, MOBILES)
        if folder.startswith(("AI", "Vendors", "Townfolk", "Guards", "PlayerMobile")):
            continue
        for f in files:
            if not f.endswith(".cs"):
                continue
            text = read(os.path.join(root, f))
            for m in re.finditer(r"class\s+(\w+)\s*:\s*(\w+)", text):
                cls, parent = m.group(1), m.group(2)
                body = text[m.end():]
                nxt = re.search(r"\n\s*(public|internal)?\s*(partial\s+)?class\s+\w+\s*:", body)
                body = body[: nxt.start()] if nxt else body
                ai = re.search(r"AIType\.(\w+)", body)
                if not ai or cls.startswith("Base"):
                    continue
                fight = re.search(r"FightMode\.(\w+)", body)

                def rng(prop):
                    mm = re.search(prop + r"\(\s*" + NUM + r"(?:\s*,\s*" + NUM + r")?\s*\)", body)
                    if not mm:
                        return "", ""
                    a = num(mm.group(1))
                    return a, num(mm.group(2)) if mm.group(2) else a

                def val(prop):
                    mm = re.search(prop + r"\s*=\s*" + NUM, body)
                    return num(mm.group(1)) if mm else ""

                s, d, i, h, dmg = rng("SetStr"), rng("SetDex"), rng("SetInt"), rng("SetHits"), rng("SetDamage")
                skills = {sk: (num(a), num(b) if b else num(a)) for sk, a, b in
                          re.findall(r"SetSkill\(\s*SkillName\.(\w+)\s*,\s*" + NUM + r"(?:\s*,\s*" + NUM + r")?",
                                     body)}
                top = sorted(skills.items(), key=lambda kv: -kv[1][1])[:4]
                magic = "Magery" in skills and skills["Magery"][1] >= 50
                rows.append({
                    "creature": re.sub(r"(?<!^)(?=[A-Z])", " ", cls), "class": cls, "folder": folder,
                    "ai": ai.group(1).replace("AI_", ""), "fight": fight.group(1) if fight else "Closest (default)",
                    "str": "-".join(map(str, s)) if s[0] != "" else "", "hits_min": h[0], "hits_max": h[1],
                    "dmg_min": dmg[0], "dmg_max": dmg[1], "dex": "-".join(map(str, d)) if d[0] != "" else "",
                    "int": "-".join(map(str, i)) if i[0] != "" else "",
                    "armor": val("VirtualArmor"), "fame": val("Fame"), "karma": val("Karma"),
                    "magery": magic, "skills": " ".join(f"{k} {b}" for k, (_, b) in top),
                    "tamable": "Tamable = true" in body or "MinTameSkill" in body,
                    "spawned": spawns.get(cls.lower(), 0),
                    "where": ", ".join(sorted(places.get(cls.lower(), []))[:4]),
                })
    return rows


def write_csv(rows, path):
    with open(path, "w", newline="", encoding="utf-8") as fh:
        w = csv.DictWriter(fh, fieldnames=list(rows[0].keys()))
        w.writeheader()
        w.writerows(rows)


def write_page(w, c, path):
    """A page to look through the data: one sortable, filterable table per tab."""
    import html

    def table(rows, tid):
        cols = list(rows[0].keys())
        head = "".join(f"<th>{html.escape(k)}</th>" for k in cols)
        body = "".join("<tr>" + "".join(f"<td>{html.escape(str(r[k]))}</td>" for k in cols) + "</tr>" for r in rows)
        return f"<table id='{tid}'><thead><tr>{head}</tr></thead><tbody>{body}</tbody></table>"

    page = f"""<!doctype html><meta charset='utf-8'><title>Combat data</title>
<style>body{{font:13px system-ui;background:#15120d;color:#e8dcc6;margin:18px}}h1{{color:#f0d38a;margin:0 0 8px}}
table{{border-collapse:collapse;margin-top:8px}}th{{position:sticky;top:0;background:#2a2419;color:#d9b35b;cursor:pointer;
padding:5px 8px;text-align:left;white-space:nowrap}}td{{padding:3px 8px;border-bottom:1px solid #2f281d;white-space:nowrap}}
tr:hover td{{background:#211c14}}button{{background:#2a2419;color:#e8dcc6;border:1px solid #4a3f2c;padding:6px 14px;
margin-right:6px;cursor:pointer}}button.on{{background:#d9b35b;color:#1c1408}}input{{background:#1c1813;color:#e8dcc6;
border:1px solid #4a3f2c;padding:6px;width:280px;margin-left:12px}}</style>
<h1>Combat data</h1><p>Pulled from the server code by tools/design/extract_combat.py. Pre-AOS (UOR) values.
Click a column to sort; type to filter. <i>dps_index</i> = average damage x speed / 100 (higher hits harder over time).
<i>spawned</i> = how many the world's spawners can hold.</p>
<button class='on' data-t='weapons'>Weapons ({len(w)})</button><button data-t='creatures'>Creatures ({len(c)})</button>
<input id='f' placeholder='Filter rows...'>
<div id='weapons'>{table(w, 'tw')}</div><div id='creatures' style='display:none'>{table(c, 'tc')}</div>
<script>
document.querySelectorAll('button').forEach(b=>b.onclick=()=>{{document.querySelectorAll('button').forEach(x=>x.classList.remove('on'));
b.classList.add('on');['weapons','creatures'].forEach(t=>document.getElementById(t).style.display=t==b.dataset.t?'':'none')}});
document.querySelectorAll('th').forEach(th=>th.onclick=()=>{{const t=th.closest('table'),i=[...th.parentNode.children].indexOf(th),
d=th.dataset.d=th.dataset.d=='a'?'d':'a',rows=[...t.tBodies[0].rows];rows.sort((a,b)=>{{let x=a.cells[i].textContent,y=b.cells[i].textContent,
nx=parseFloat(x),ny=parseFloat(y);let r=(!isNaN(nx)&&!isNaN(ny))?nx-ny:x.localeCompare(y);return d=='a'?r:-r}});
rows.forEach(r=>t.tBodies[0].appendChild(r))}});
document.getElementById('f').oninput=e=>{{const q=e.target.value.toLowerCase();document.querySelectorAll('tbody tr').forEach(r=>
r.style.display=r.textContent.toLowerCase().includes(q)?'':'none')}};
</script>"""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    open(path, "w", encoding="utf-8").write(page)


if __name__ == "__main__":
    w = weapons()
    c = creatures()
    write_csv(w, os.path.join(HERE, "weapons.csv"))
    write_csv(c, os.path.join(HERE, "creatures.csv"))
    json.dump({"weapons": w, "creatures": c}, open(os.path.join(HERE, "data.json"), "w"), indent=0)
    write_page(w, c, os.path.join(HERE, "out", "combat-data.html"))
    eras = Counter(r["era"] for r in w)
    ais = Counter(r["ai"] for r in c)
    print(f"weapons: {len(w)} {dict(eras)}; creatures: {len(c)}, spawned in the world: "
          f"{sum(1 for r in c if r['spawned'])}; AI: {dict(ais.most_common())}")
