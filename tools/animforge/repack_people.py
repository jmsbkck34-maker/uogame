"""Re-packs monster-kind NPC models (vendors, artisans, mentors) as people-kind models.

The art doesn't change: action folders are renamed to their people equivalents and model.json's kind
becomes "people". AnimForge borrows every people action that isn't drawn. This moves the models out of
the scarce monster section of the art file (200 slots) into the people section (about 1,600 slots).

Usage:  python repack_people.py <models folder> [--except name,name] [--dry-run]
"""
import json
import os
import sys

RENAME = {
    "walk": "walk_unarmed",
    "attack1": "attack_onehanded",
    "attack2": "attack_unarmed1",
    "attack3": "attack_unarmed2",
    "gethit1": "gethit",
    "cast": "cast_directed",
    "misc1": "fidget2",  # blacksmith hammering (VendorModels plays people action 6, fidget2)
}


def repack(folder, dry_run=False):
    cfg_path = os.path.join(folder, "model.json")
    cfg = json.load(open(cfg_path, encoding="utf-8"))
    if cfg.get("kind", "monster") != "monster":
        return False
    for old, new in RENAME.items():
        src, dst = os.path.join(folder, old), os.path.join(folder, new)
        if os.path.isdir(src):
            if os.path.exists(dst):
                sys.exit(f"{folder}: both {old} and {new} exist")
            if not dry_run:
                os.rename(src, dst)
    cfg["kind"] = "people"
    if not dry_run:
        json.dump(cfg, open(cfg_path, "w", encoding="utf-8"), indent=2)
    return True


if __name__ == "__main__":
    root = sys.argv[1]
    skip = set()
    if "--except" in sys.argv:
        skip = set(sys.argv[sys.argv.index("--except") + 1].split(","))
    dry = "--dry-run" in sys.argv
    done = [m for m in sorted(os.listdir(root))
            if m not in skip and os.path.isfile(os.path.join(root, m, "model.json")) and repack(os.path.join(root, m), dry)]
    print(f"{'would re-pack' if dry else 're-packed'} {len(done)} models as people")
