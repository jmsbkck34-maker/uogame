"""Draws the Gloom Wisp, a simple original placeholder model used to test the art pipeline.

It writes a model folder (model.json + action/direction/frame PNGs) that animforge.py builds.
Real models will come from an artist; this only proves the files load in the game.

    python placeholder_wisp.py models/gloom-wisp
"""
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFilter

W, H = 96, 116          # canvas
FOOT = (48, 96)         # where it stands
SS = 4                  # supersampling for smooth edges

# Screen direction each stored facing looks toward (x right, y down).
FACING = {"down": (0, 1), "downleft": (-0.7, 0.7), "left": (-1, 0), "upleft": (-0.7, -0.7), "up": (0, -1)}

BODY_DARK = (18, 70, 78)
BODY_LIGHT = (90, 230, 210)
CORE = (220, 255, 245)
EYE = (255, 240, 120)


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def draw(facing, squash=0.0, lift=0.0, stretch=0.0, glow=1.0, melt=0.0, flash=0.0):
    """One frame. squash/lift/stretch/melt are 0..1 style deformations."""
    big = Image.new("RGBA", (W * SS, H * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    fx, fy = FACING[facing]

    rx = 22 * (1 + 0.18 * squash + 0.25 * melt) * SS
    ry = 26 * (1 - 0.2 * squash + 0.25 * stretch - 0.7 * melt) * SS
    cx = FOOT[0] * SS + fx * 10 * stretch * SS
    bottom = (FOOT[1] - lift * 10) * SS
    cy = bottom - ry

    # Soft dark rim, then lighter layers toward the core: a simple radial gradient.
    steps = 14
    for i in range(steps):
        t = i / (steps - 1)
        col = lerp(BODY_DARK, BODY_LIGHT, t * glow)
        if flash:
            col = lerp(col, (255, 255, 255), flash)
        k = 1 - 0.75 * t
        ox = -fx * 4 * t * SS
        oy = -6 * t * SS
        d.ellipse([cx - rx * k + ox, cy - ry * k + oy, cx + rx * k + ox, cy + ry * k + oy], fill=col + (255,))

    # Dripping skirt at the base.
    for j in range(-3, 4):
        dx = j * rx / 3.6
        drip = (6 + 3 * math.sin(j * 1.7 + squash * 3)) * SS * (1 + melt)
        d.ellipse([cx + dx - 5 * SS, bottom - 10 * SS, cx + dx + 5 * SS, bottom - 10 * SS + drip + 6 * SS],
                  fill=lerp(BODY_DARK, BODY_LIGHT, 0.35) + (255,))

    # Glowing core.
    core_r = (6 + 2 * glow) * SS * (1 - melt)
    if core_r > 0:
        d.ellipse([cx - core_r, cy - core_r - 4 * SS, cx + core_r, cy + core_r - 4 * SS], fill=CORE + (255,))

    # Eyes: only on the side facing the viewer.
    if fy > -0.5 and melt < 0.6:
        for side in (-1, 1):
            ex = cx + (side * 8 + fx * 11) * SS
            ey = cy - 8 * SS + fy * 2 * SS
            if fx and side == (1 if fx < 0 else -1) and abs(fx) > 0.9:
                continue  # side view: the far eye is hidden
            d.ellipse([ex - 3 * SS, ey - 4 * SS, ex + 3 * SS, ey + 4 * SS], fill=EYE + (255,))
            d.ellipse([ex - 1 * SS + fx * SS, ey - 1 * SS, ex + 1 * SS + fx * SS, ey + 2 * SS], fill=(40, 20, 10, 255))

    small = big.resize((W, H), Image.LANCZOS)
    # Hard alpha edge (the format has no partial transparency) with a 1px dark outline.
    alpha = small.getchannel("A").point(lambda a: 255 if a >= 110 else 0)
    outline = alpha.filter(ImageFilter.MaxFilter(3))
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    out.paste((10, 30, 34, 255), (0, 0), outline)
    solid = small.copy()
    solid.putalpha(alpha)
    out.alpha_composite(solid)
    return out


ACTIONS = {
    # action: list of frame parameter dicts
    "walk": [dict(squash=0.5 + 0.5 * math.sin(i / 6 * 2 * math.pi), lift=max(0, math.sin(i / 6 * 2 * math.pi)) * 0.6)
             for i in range(6)],
    "stand": [dict(squash=0.15 * math.sin(i / 4 * 2 * math.pi), glow=0.85 + 0.15 * math.sin(i / 4 * 2 * math.pi))
              for i in range(4)],
    "attack1": [dict(squash=s, stretch=t, glow=g) for s, t, g in
                [(0.6, 0, 1), (0.9, 0, 1.1), (0.2, 0.6, 1.2), (0, 1.0, 1.3), (0.1, 0.6, 1.1), (0.4, 0.1, 1)]],
    "gethit1": [dict(flash=0.8, squash=0.6), dict(flash=0.4, squash=0.3), dict(flash=0.1)],
    "die1": [dict(melt=m, glow=1 - m * 0.7) for m in (0.1, 0.3, 0.5, 0.7, 0.85, 1.0)],
}


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else "models/gloom-wisp"
    for action, frames in ACTIONS.items():
        for facing in FACING:
            folder = os.path.join(out, action, facing)
            os.makedirs(folder, exist_ok=True)
            for f in os.listdir(folder):
                os.remove(os.path.join(folder, f))
            for i, params in enumerate(frames, 1):
                draw(facing, **params).save(os.path.join(folder, f"{i:02d}.png"))
    with open(os.path.join(out, "model.json"), "w") as f:
        f.write('{\n  "name": "Gloom Wisp",\n  "body": 1000,\n  "kind": "monster",\n'
                f'  "anchor": [{FOOT[0]}, {FOOT[1]}],\n  "note": "Original placeholder drawn by placeholder_wisp.py"\n}}\n')
    print(f"Drew the Gloom Wisp into {out}")


if __name__ == "__main__":
    main()
