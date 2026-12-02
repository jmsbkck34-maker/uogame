"""3D weapons and shields for the 3D pre-class bodies: each shape (render3d.py WEAPONS) on the hand bone, rendered alone
for every move (the body only hides what's behind it), as its own layer body - the client draws it on top of the body
and armour for whatever is equipped (player-armor/weapons3d.json, keyed by the held-item names in bulwark pilot.json).

    C:/Users/jmsbl/.cache/spritecast/venv/Scripts/python.exe tools/animforge/weapons3d.py [--only katana,sword] [--char preclass-male]
"""
import argparse, json, shutil, subprocess, sys, tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
sys.path.insert(0, str(HERE))
import animmul as am  # noqa: E402
import build3d as B  # noqa: E402

RIGHT, LEFT = {}, {"hand": "left"}
SHIELD = {"hand": "left", "rot": [180, 0, 90], "offset": [0, 0.05, -0.05]}  # upright on the forearm, face out
KINDS = {  # kind -> the weapon spec on the hand
    "katana": {"kind": "katana"}, "sword": {"kind": "sword"}, "dagger": {"kind": "dagger"}, "mace": {"kind": "mace"},
    "hammer": {"kind": "hammer"}, "axe2": {"kind": "axe:2"}, "staff": {"kind": "staff"}, "spear": {"kind": "spear"},
    "bow": {"kind": "bow", **LEFT}, "crossbow": {"kind": "crossbow"},
    "shield_round": {"kind": "shield_round", **SHIELD}, "shield_kite": {"kind": "shield_kite", **SHIELD},
}
ITEMS = {  # the pilot's held-item names -> kind
    "Katana": "katana", "Broadsword": "sword", "Dagger": "dagger", "Kryss": "dagger", "Mace": "mace", "WarHammer": "hammer",
    "DoubleAxe": "axe2", "QuarterStaff": "staff", "Spear": "spear", "Bow": "bow", "Crossbow": "crossbow",
    "HeavyCrossbow": "crossbow", "Buckler": "shield_round", "HeaterShield": "shield_kite", "MetalKiteShield": "shield_kite",
}
SHAPES = {  # every other common weapon or shield graphic -> the held-item name whose 3D shape stands in for it
    "Broadsword": "0F61 0F60 13B9 13BA 1441 1440 13B6 13B5 0F5E 0F5F",  # longsword, viking sword, cutlass, scimitar
    "Katana": "13FF 13FE", "Dagger": "0F52 0F51", "Kryss": "1401 1400",
    "Mace": "0F5C 0F5D 1407 1406 13B4 13B3 143D 143C 143B 143A",  # war mace, club, hammer pick, maul
    "WarHammer": "1439 1438",
    "DoubleAxe": "0F49 0F4A 0F47 0F48 0F4B 0F4C 0F45 0F46 13FB 13FA 1443 1442 13B0 13AF",
    "QuarterStaff": "0E89 0E8A 13F8 13F9 0DF0 0DF1 0E81 0E82",
    "Spear": "0F62 0F63 1403 1402 0E87 0E88 1405 1404 143E 143F 0F4D 0F4E",  # polearms too
    "Bow": "13B2 13B1 26C2 26CC", "Crossbow": "0F50 0F4F 26C3 26CD", "HeavyCrossbow": "13FD 13FC",
    "Buckler": "1B73 1B72 1B7A 1B7B",  # bronze, wooden, metal: round
    "HeaterShield": "1B76 1B74 1B78 1B79 1BC4 1BC3 1B75 1B77",  # kites, order, chaos
}
FIRST = {"preclass-male": 1974, "preclass-female": 1986}  # 12 bodies each


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--only")
    ap.add_argument("--char", default="both")
    ap.add_argument("--actions")
    a = ap.parse_args()
    chars = ["preclass-male", "preclass-female"] if a.char == "both" else [a.char]
    kinds = a.only.split(",") if a.only else list(KINDS)
    mapping = {}
    for char in chars:
        ch = B.CHARS[char]
        src = HERE / "3d" / ch.get("rigs_from", char) / "mixamo"
        moves = B.find_moves(HERE / "3d" / ch["moves"] / "mixamo")
        if a.actions:
            moves = {k: v for k, v in moves.items() if k in a.actions.split(",")}
        body = ch["body"]
        for ki, kind in enumerate(KINDS):
            n = FIRST[char] + ki
            mapping.setdefault(str(body), {}).update({item: n for item, k in ITEMS.items() if k == kind})
            if kind not in kinds:
                continue
            spec = B.spec_for(src / ch["rig"], moves, "", height=ch["height"], morph=ch.get("morph"), px=ch.get("px", 62))
            spec.pop("texture", None)
            if spec.get("morph"):
                spec["morph"].pop("chest", None)
            spec["weapon"] = [dict(KINDS[kind], only=True)]
            tmp = Path(tempfile.mkdtemp())
            spec["out"] = str(tmp).replace("\\", "/")
            with tempfile.NamedTemporaryFile("w", suffix=".json", delete=False) as f:
                json.dump(spec, f)
            subprocess.run([B.PY, str(HERE / "render3d.py"), f.name], check=True)
            md = HERE / "models" / f"weapon3d-{char}-{kind}"
            if md.exists() and not a.actions:
                shutil.rmtree(md)
            for action in moves:
                for d in am.DIRECTIONS:
                    o = md / action / d
                    if o.exists():
                        shutil.rmtree(o)
                    o.mkdir(parents=True, exist_ok=True)
                    for p in sorted((tmp / action / d).glob("[0-9][0-9].png")):
                        shutil.copy(p, o / p.name)
            (md / "model.json").write_text(json.dumps({"name": f"{char} {kind} (3D weapon layer)", "body": n,
                                                       "kind": "people", "anchor": [72, 82]}, indent=2))
            shutil.rmtree(tmp)
            print(f"{char} {kind}: body {n}")
    out = REPO / "client-package" / "classicuo-patches" / "requests" / "player-armor" / "weapons3d.json"
    data = json.loads(out.read_text()) if out.exists() else {}
    data["note"] = "3D weapon/shield layer bodies per body and held item (tools/animforge/weapons3d.py)"
    data.setdefault("bodies", {}).update(mapping)
    data["graphics"] = {f"0x{g}": name for name, gs in SHAPES.items() for g in gs.split()}
    out.write_text(json.dumps(data, indent=1))


if __name__ == "__main__":
    main()
