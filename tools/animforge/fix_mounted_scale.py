"""Scales a people model's riding frames up to full rider size (first-pass fix).

UO draws a rider at about the same height as when standing (legs hang down the horse's sides). Some of
our people models had their onmount_* frames drawn about 20% too small and too low. This scales every
onmount_* frame of a model so the rider's height matches the standing pose (x0.97, like the official
human), pivoting at the saddle point (anchor x, rider's lowest pixel). Nearest-neighbour, alpha kept.

Usage:  python fix_mounted_scale.py <model folder> [<model folder> ...] [--dry-run] [--preview out.png]
"""
import glob
import os
import sys

from PIL import Image

MOUNT_ACTIONS = ["onmount_ride_slow", "onmount_ride_fast", "onmount_stand", "onmount_attack",
                 "onmount_attack_bow", "onmount_attack_crossbow", "onmount_slap_horse"]
TARGET_RATIO = 0.97  # official human: riding height / standing height


def bbox(img):
    return img.split()[3].point(lambda v: 255 if v >= 128 else 0).getbbox()


def first_frame(folder, action, direction="downleft"):
    files = sorted(glob.glob(os.path.join(folder, action, direction, "*.png")))
    return Image.open(files[0]).convert("RGBA") if files else None


def scale_factor(folder):
    stand, ride = first_frame(folder, "stand"), first_frame(folder, "onmount_stand")
    if stand is None or ride is None:
        return None
    sb, rb = bbox(stand), bbox(ride)
    return (sb[3] - sb[1]) * TARGET_RATIO / (rb[3] - rb[1])


def scale_frame(path, factor, pivot):
    img = Image.open(path).convert("RGBA")
    w, h = img.size
    px, py = pivot
    big = img.resize((round(w * factor), round(h * factor)), Image.NEAREST)
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ox, oy = round(px - px * factor), round(py - py * factor)
    out.paste(big, (ox, oy), big)
    # keep the hard alpha rule (>= 50% solid, else clear)
    a = out.split()[3].point(lambda v: 255 if v >= 128 else 0)
    out.putalpha(a)
    return out


def fix(folder, dry_run=False):
    factor = scale_factor(folder)
    if factor is None or factor <= 1.02:
        print(f"{folder}: no change (factor {factor})")
        return 0
    import json
    anchor_x = json.load(open(os.path.join(folder, "model.json")))["anchor"][0]
    ride = first_frame(folder, "onmount_stand")
    pivot = (anchor_x, bbox(ride)[3])
    count = 0
    for action in MOUNT_ACTIONS:
        for path in glob.glob(os.path.join(folder, action, "*", "*.png")):
            if not dry_run:
                scale_frame(path, factor, pivot).save(path)
            count += 1
    print(f"{folder}: scaled {count} riding frames x{factor:.2f} about {pivot}")
    return count


if __name__ == "__main__":
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    dry = "--dry-run" in sys.argv
    for f in args:
        fix(f, dry)
