"""Gallery page of the gear art: the helper's ground pictures beside our paperdoll pictures, plus each armour set
assembled. Writes out/gallery/index.html and out/gallery/img/*.png (enlarged 3x, hard pixels)."""
import html, os, re, subprocess
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__)); os.chdir(HERE)
REPO = os.path.dirname(os.path.dirname(HERE))
STATIC = os.path.join(REPO, "tools", "worldart", "static"); GUMPS = os.path.join(REPO, "tools", "shardpack", "gumps")
OUT = os.path.join(HERE, "out", "gallery"); IMG = os.path.join(OUT, "img"); os.makedirs(IMG, exist_ok=True)


def author(path):
    r = subprocess.run(["git", "log", "-1", "--format=%an", "--", path], cwd=REPO, capture_output=True, text=True)
    return r.stdout.strip()


def enlarge(src, name, scale=3, crop=True):
    im = Image.open(src).convert("RGBA")
    if crop and im.getchannel("A").getbbox():
        b = im.getchannel("A").getbbox(); im = im.crop((max(0, b[0] - 1), max(0, b[1] - 1), b[2] + 1, b[3] + 1))
    im.resize((im.width * scale, im.height * scale), Image.NEAREST).save(os.path.join(IMG, name))
    return f"img/{name}", im.width * scale, im.height * scale


rows, section = [], None
for line in open(os.path.join(REPO, "tools", "worldart", "GEAR-ART-LIST.md"), encoding="utf-8"):
    if line.startswith("## "):
        section = line[3:].strip(); rows.append(("section", section)); continue
    m = re.match(r"\| (.+?) \(`(\w+)`\) \| (.+?) \| 0x(\w+) \(\d+\)(?: done)? \| 0x(\w+) \(\d+\)(?: done)? \|", line)
    if m:
        name, cls, ground, male, female = m.groups()
        rows.append(("piece", name, cls, re.findall(r"0x[0-9A-F]{4}", ground), male, female))

body = []
for r in rows:
    if r[0] == "section":
        body.append(f'<tr class="sec"><th colspan="4">{html.escape(r[1])}</th></tr>'); continue
    _, name, cls, statics, male, female = r
    g = []
    for s in statics:
        p = os.path.join(STATIC, f"{s}.png")
        if os.path.exists(p):
            src, w, h = enlarge(p, f"s_{s}.png", crop=False)
            who = "helper" if author(os.path.relpath(p, REPO)) == "Codex" else "new"
            g.append(f'<figure class="{who}"><img src="{src}" width="{w}" height="{h}" alt="{html.escape(name)} {s}"><figcaption>{s}</figcaption></figure>')
    pd = []
    for gid, who in ((male, "male"), (female, "female")):
        p = os.path.join(GUMPS, f"0x{gid}.png")
        if os.path.exists(p):
            src, w, h = enlarge(p, f"g_{gid}.png", scale=2)
            pd.append(f'<figure><img src="{src}" width="{w}" height="{h}" alt="{html.escape(name)} {who}"><figcaption>{who}</figcaption></figure>')
    body.append(f'<tr><td class="nm">{html.escape(name)}</td><td><div class="pics">{"".join(g)}</div></td>'
                f'<td colspan="2"><div class="pics">{"".join(pd)}</div></td></tr>')

# Each armour set assembled from its own paperdoll pieces (no body drawn).
SETS = [("Leather", ["Legs", "Chest", "Arms", "Gloves", "Gorget", "Cap"], "Leather"), ("Studded leather", ["Legs", "Chest", "Arms", "Gloves", "Gorget"], "Studded"),
        ("Chainmail", ["ChainLegs", "ChainChest", "RingmailArms", "ChainCoif"], ""), ("Plate", ["Legs", "Chest", "Arms", "Gloves", "Gorget", "Helm"], "Plate")]
ids = {r[2]: (r[4], r[5]) for r in rows if r[0] == "piece"}
sets = []
for title, parts, prefix in SETS:
    for k, label in ((0, "male"), (1, "female")):
        canvas = Image.new("RGBA", (260, 237), (0, 0, 0, 0))
        for p in parts:
            cls = prefix + p if prefix else p
            f = os.path.join(GUMPS, f"0x{ids[cls][k]}.png")
            if os.path.exists(f):
                canvas.alpha_composite(Image.open(f).convert("RGBA"))
        name = f"set_{title.split()[0].lower()}_{label}.png"; canvas.save(os.path.join(IMG, "raw_" + name))
        src, w, h = enlarge(os.path.join(IMG, "raw_" + name), name, scale=2)
        sets.append(f'<figure><img src="{src}" width="{w}" height="{h}" alt="{title} {label}"><figcaption>{title}, {label}</figcaption></figure>')

page = f"""<title>Shard gear art</title>
<meta name="claude:viewport-fit-sides" content="cover">
<link rel="preconnect" href="https://fonts.googleapis.com"><link href="https://fonts.googleapis.com/css2?family=Cinzel:wght@600&family=Inter:wght@400;600&display=swap" rel="stylesheet">
<style>
/* VOICE everyday: a review sheet for the game's art
   IDEA a blacksmith's pattern board: every piece pinned up on parchment, grouped by kind
   PICTURE the assembled armour sets across the top, then every piece on its row
   COLOUR parchment ground, iron ink, a muted green marking the helper's work and a warm brass marking new work
   TYPE Cinzel for titles (the game's engraved feel) + Inter
   LAYOUT sets in a wrapping row under the title; then a table: piece | ground | paperdoll; stacks on phones */
:root{{color-scheme:light dark;--bg:light-dark(#efe6d2,#1b1914);--card:light-dark(#f8f2e4,#26231c);--ink:light-dark(#1f1c17,#ece4d2);--mute:light-dark(#6b6252,#a99f8c);--line:light-dark(#d8ccb2,#3b362c);--helper:light-dark(#2f6b4f,#7cc3a0);--new:light-dark(#a0631a,#e3a65a)}}
:root[data-theme=light]{{color-scheme:light}}:root[data-theme=dark]{{color-scheme:dark}}
*{{box-sizing:border-box;min-width:0}}
body{{background:var(--bg);color:var(--ink);font:16px/1.5 Inter,system-ui,sans-serif;overflow-x:clip}}
.band{{padding-block:clamp(24px,4vw,48px);padding-left:max(5vw,16px,env(safe-area-inset-left,0px));padding-right:max(5vw,16px,env(safe-area-inset-right,0px));max-width:1240px;margin:0 auto}}
h1{{font:600 clamp(32px,5vw,46px)/1.05 Cinzel,Georgia,serif;letter-spacing:-.01em;margin:0 0 8px}}
h2{{font:600 24px/1.1 Cinzel,Georgia,serif;margin:28px 0 12px}}
p{{margin:0 0 6px;max-width:70ch;color:var(--mute)}}
.key{{display:flex;gap:18px;flex-wrap:wrap;margin:10px 0 0;font-size:14px}}
.key span::before{{content:"";display:inline-block;width:12px;height:12px;border-radius:2px;margin-right:6px;vertical-align:-1px;background:var(--c)}}
.sets{{display:flex;flex-wrap:wrap;gap:10px;margin-top:18px}}
.sets figure{{background:var(--card);border:1px solid var(--line);border-radius:6px;padding:8px}}
img{{image-rendering:pixelated;display:block;height:auto}}
figure{{margin:0}}figcaption{{font-size:13px;color:var(--mute);margin-top:4px;white-space:nowrap}}
.scroll{{overflow-x:auto}}
table{{border-collapse:collapse;width:100%}}
th,td{{text-align:left;vertical-align:middle;border-bottom:1px solid var(--line);padding:10px 8px}}
thead th{{font-size:14px;color:var(--mute);font-weight:600}}
tr.sec th{{font:600 20px/1.2 Cinzel,Georgia,serif;padding-top:26px;color:var(--ink);border-bottom:2px solid var(--ink)}}
td.nm{{font-weight:600;width:22%}}
.pics{{display:flex;flex-wrap:wrap;gap:10px;align-items:flex-end}}
.pics figure{{background:var(--card);border-radius:4px;padding:6px;border:1px solid var(--line)}}
.pics figure.helper{{border-color:var(--helper);box-shadow:inset 0 -3px 0 var(--helper)}}
.pics figure.new{{border-color:var(--new);box-shadow:inset 0 -3px 0 var(--new)}}
.pics img{{max-width:100%}}
@media(max-width:600px){{thead{{display:none}}tr{{display:grid}}td.nm{{width:auto;border:0;padding-bottom:0}}td{{border:0}}tr:not(.sec){{border-bottom:1px solid var(--line);padding-block:6px}}}}
</style>
<div class="band">
<h1>Shard gear art</h1>
<p>Every weapon, armour piece and shield in the game. The ground pictures in green are the helper's (Codex); the ones in brass and all paperdoll pictures are new, made today from Scenario art. Pictures are enlarged with hard pixels so you see exactly what the game draws.</p>
<div class="key"><span style="--c:var(--helper)">Helper's ground picture</span><span style="--c:var(--new)">New ground picture</span></div>
<h2>Armour sets, as worn</h2>
<div class="sets">{''.join(sets)}</div>
<h2>Every piece</h2>
<div class="scroll"><table><thead><tr><th>Piece</th><th>Ground / pack (both facings)</th><th colspan="2">Paperdoll (male, female)</th></tr></thead>
<tbody>{''.join(body)}</tbody></table></div>
</div>
"""
open(os.path.join(OUT, "index.html"), "w", encoding="utf-8").write(page)
for f in os.listdir(IMG):
    if f.startswith("raw_"):
        os.remove(os.path.join(IMG, f))
print(len(os.listdir(IMG)), "images")
