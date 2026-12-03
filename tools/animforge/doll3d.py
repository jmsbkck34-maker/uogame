"""The 3D pre-class paperdoll: the body, every 3D armour piece, the robe and every 3D weapon, rendered front-on at
paperdoll size (one standing frame each, the doll's 170 x 216 canvas) instead of scaling up the small in-game frames.
Same steps as the in-game layers: armour sized by the body's bones, the plate in steel, the robe in dye-neutral grey
with its collar closed. shardpack.py packs them as the paperdoll pictures (gump 0xE000 + body - 1000).

    C:/Users/jmsbl/.cache/spritecast/venv/Scripts/python.exe tools/animforge/doll3d.py [--char preclass-male] [--only base,plate,robe,weapons]
"""
import argparse, json, shutil, sys, tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import build3d as B  # noqa: E402
import steel  # noqa: E402
import weapons3d as W3  # noqa: E402
from PIL import Image  # noqa: E402

DOLL = HERE / "doll"
CANVAS = [170, 216, 85, 211]  # w, h, anchor x, anchor y (the feet)
PX, PITCH = 186, 12           # figure height for 1.75 m; a low camera, nearly front-on
CHIN = 0.15  # the chin, as a share of the figure height from the top of the head
BASE = {"preclass-male": "preclass-human", "preclass-female": "preclass-human-female"}


def spec(ch, src, moves, out, layer=None, cloth=False):
    morph = ch.get("morph") or (ch.get("layer_morph") if layer else None)
    fit = HERE / "3d" / ch["fit_ref"] if ch.get("fit_ref") and layer else None
    s = B.spec_for(src, moves, out, layer=layer, height=ch["height"], morph=morph, px=PX, fit_ref=fit, cloth=cloth,
                   skin=(HERE / "3d" / ch["skin"]) if ch.get("skin") and not layer else None)
    s.update(canvas=CANVAS, pitch=PITCH)
    return s


def frame_of(folder):
    return folder / "stand" / "down" / "01.png"


def keep(tmp, md, pick):
    """The standing, front-facing frame (the doll only shows that one)."""
    (md / "stand" / "down").mkdir(parents=True, exist_ok=True)
    pick(tmp / "stand" / "down").save(frame_of(md))


def cowl(robe, body, chin):
    """Below the chin, where the body still shows above the robe (neck, shirt, shoulders), the robe's cloth: the
    shade of the robe just below in that column, a little darker (the inside of the cowl), outlined under the chin."""
    rp, bp = robe.load(), body.load()
    w, h = robe.size
    first = next(y for y in range(chin, h) if any(rp[x, y][3] for x in range(w)))
    cloth = sorted(rp[x, y][0] for y in range(first, first + 12) for x in range(w)
                   if rp[x, y][3] and rp[x, y][0] > 60)
    v = cloth[len(cloth) // 2] if cloth else 150
    xs = [x for x in range(w) if bp[x, chin][3]]
    cx, half = (xs[0] + xs[-1]) / 2 if xs else w / 2, max(1, (xs[-1] - xs[0]) / 2 + 6) if xs else w / 4
    for x in range(w):
        ys = [y for y in range(chin, h) if bp[x, y][3] and not rp[x, y][3]]
        below = next((y for y in range(chin, h) if rp[x, y][3]), None)
        if not ys or below is None:
            continue
        for y in ys:
            if y >= below:
                break
            # one cloth shade: darker deep in the cowl (top, middle), lighter toward the shoulders
            t = 0.62 + 0.25 * (y - chin) / max(1, below - chin) + 0.18 * min(1.0, abs(x - cx) / half)
            c = (v, v, v)
            rp[x, y] = (int(c[0] * t), int(c[1] * t), int(c[2] * t), 255)
        if ys[0] < below:
            rp[x, ys[0]] = (24, 20, 18, 255)


def close_neck(robe, body):
    """The robe's open V-neck showed the bright shirt, which read as a bare chest: below the chin, fill the gap
    between the robe's two sides with the robe's shadowed inside (a darker shade of the cloth beside it)."""
    rp, bp = robe.load(), body.load()
    w, h = robe.size
    rows = [y for y in range(h) if any(bp[x, y][3] for x in range(w))]
    top, bottom = rows[0], rows[-1]
    chin = top + int((bottom - top) * 0.16)
    for y in range(chin, top + int((bottom - top) * 0.45)):
        xs = [x for x in range(w) if rp[x, y][3]]
        if not xs:
            continue
        for x in range(xs[0], xs[-1]):
            if not rp[x, y][3] and bp[x, y][3]:
                left = next(rp[xx, y] for xx in range(x, -1, -1) if rp[xx, y][3])
                v = int(left[0] * 0.55)
                rp[x, y] = (v, v, v, 255)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--char", default="both")
    ap.add_argument("--only")
    a = ap.parse_args()
    only = set(a.only.split(",")) if a.only else None
    want = lambda k: not only or k in only
    for char in (["preclass-male", "preclass-female"] if a.char == "both" else [a.char]):
        ch = B.CHARS[char]
        src = HERE / "3d" / ch.get("rigs_from", char) / "mixamo"
        moves = {k: v for k, v in B.find_moves(HERE / "3d" / ch["moves"] / "mixamo").items() if k == "stand"}
        base = DOLL / BASE[char]
        body_rig = HERE / "3d" / ch["base_rig"] if ch.get("base_rig") else src / ch["rig"]
        if want("base"):
            tmp = Path(tempfile.mkdtemp())
            B.render(spec(ch, body_rig, moves, tmp))
            if (base / "stand").exists():
                shutil.rmtree(base / "stand")
            shutil.copytree(tmp / "stand", base / "stand")  # every facing: the layers are cut against it
            shutil.rmtree(tmp)
            print(char, "body")
        for mat in B.MATERIALS:
            if not want(mat) or not (src / f"{mat}.fbx").exists():
                continue
            tmp = Path(tempfile.mkdtemp())
            B.render(spec(ch, src / f"{mat}.fbx", moves, tmp, layer=base))
            for slot in B.SLOTS:
                md = DOLL / f"armor3d-{char}-{mat}-{slot}"
                keep(tmp, md, lambda d: Image.open(d / f"01-{slot}.png").convert("RGBA"))
                if mat == "plate":
                    steel.steel(Image.open(frame_of(md)).convert("RGBA")).save(frame_of(md))
            shutil.rmtree(tmp)
            print(char, mat)
        # clothing: shirt, trousers, boots (only the grey cloth, made dye-neutral)
        for name, file in (B.CLOTH if ch.get("cloth") and (want("cloth") or want("base")) else []):
            if not (src / file).exists():
                continue
            tmp = Path(tempfile.mkdtemp())
            B.render(spec(ch, src / file, moves, tmp, layer=base, cloth=True))
            keep(tmp, DOLL / f"cloth3d-{char}-{name}", lambda d: steel.cloth_grey(Image.open(d / "01.png").convert("RGBA")))
            shutil.rmtree(tmp)
            print(char, name)
        # a whole robed body (build3d "robed-*"): the robe swaps the body
        whole = src / "robe-closed.fbx" if char == "preclass-male" else HERE / "3d" / "preclass-female" / "robe-hooded-female.fbx"
        if want("robe") and whole.exists():
            ch = dict(ch, skin=None, morph=None)  # the robed model is its own person: no reshape, no skin swap
            tmp = Path(tempfile.mkdtemp())
            B.render(spec(ch, whole, moves, tmp))
            md = DOLL / f"robe3d-{char}"
            keep(tmp, md, lambda d: steel.cloth_grey(Image.open(d / "01.png").convert("RGBA")))
            shutil.rmtree(tmp)
            print(char, "robed body (whole)")
        elif want("robe") and (src / "robe.fbx").exists():
            tmp = Path(tempfile.mkdtemp())
            B.render(spec(ch, src / "robe.fbx", moves, tmp, layer=base))

            def robe(d):
                im = None
                bb = Image.open(frame_of(base)).getbbox()
                chin = bb[1] + int((bb[3] - bb[1]) * CHIN)
                for slot in B.SLOTS:
                    if slot != "head":  # the robe model's own head is bowed lower than the body's: left out
                        part = Image.open(d / f"01-{slot}.png").convert("RGBA")
                        im = part if im is None else Image.alpha_composite(im, part)
                cowl(im, Image.open(frame_of(base)).convert("RGBA"), chin)
                return im
            md = DOLL / f"robe3d-{char}"
            keep(tmp, md, robe)
            steel.grey(Image.open(frame_of(md)).convert("RGBA")).save(frame_of(md))
            shutil.rmtree(tmp)
            print(char, "robe")
        if want("weapons"):
            for kind in W3.KINDS:
                s = spec(ch, body_rig, moves, "")
                s.pop("texture", None)
                if s.get("morph"):
                    s["morph"].pop("chest", None)
                s["weapon"] = [dict(W3.KINDS[kind], only=True)]
                tmp = Path(tempfile.mkdtemp())
                s["out"] = tmp.as_posix()
                B.render(s)
                keep(tmp, DOLL / f"weapon3d-{char}-{kind}", lambda d: Image.open(d / "01.png"))
                shutil.rmtree(tmp)
            print(char, "weapons")


if __name__ == "__main__":
    main()
