"""Round A (everyday sounds): which preset and seed each sound is made from. Run it again after changing a
preset to remake them all; a recipe edited by hand is kept unless --force."""
import os
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))

ROUND_A = {
    # walking, riding, clicks (the client's own)
    0x012B: ("footstep", 1), 0x012C: ("footstep", 2), 0x0129: ("hoofstep", 1), 0x012A: ("hoofstep", 2),
    0x0051: ("click", 1), 0x0055: ("page", 1),
    # weapons: swings, hits, bows, throws
    0x0238: ("swing", 1), 0x0239: ("swing", 2), 0x023A: ("swing", 3), 0x0237: ("swing", 4), 0x0232: ("swing", 5),
    0x02A1: ("swing", 7), 0x0236: ("swing", 8), 0x03B9: ("swing", 9), 0x03BB: ("swing", 10),
    0x023B: ("hit", 1), 0x023C: ("hit", 2), 0x0233: ("hit", 3), 0x011C: ("hit", 4), 0x0133: ("hit", 5),
    0x0140: ("hit", 6), 0x0308: ("hit", 7), 0x0535: ("hit", 8), 0x0536: ("hit", 9),
    0x0234: ("bow", 1), 0x0223: ("dart", 1), 0x05D3: ("dart", 2), 0x05D4: ("dart", 3), 0x0056: ("unsheath", 1),
    # travel and healing
    0x01FE: ("teleport", 1), 0x020E: ("teleport", 4), 0x03C4: ("teleport", 5), 0x01F2: ("heal", 1),
    0x0214: ("heal", 7), 0x01E0: ("heal", 2),
    # blessings and buffs
    0x01E9: ("bless", 1), 0x01ED: ("bless", 2), 0x01EE: ("bless", 3), 0x01E7: ("bless", 4), 0x028E: ("bless", 5),
    0x01E3: ("bless", 6), 0x01EB: ("bless", 7),
    # dark magic, curses, drains
    0x01F8: ("dark", 1), 0x01E1: ("dark", 2), 0x01F1: ("dark", 3), 0x0213: ("dark", 4), 0x00FC: ("dark", 5),
    0x044D: ("dark", 6), 0x01BB: ("dark", 7), 0x0482: ("dark", 8),
    # other magic
    0x01F5: ("magic", 2), 0x064A: ("magic", 5), 0x0201: ("energy", 1), 0x0204: ("energy", 2), 0x0211: ("energy", 3),
    # fire and explosions
    0x0208: ("flame", 1), 0x01E5: ("flame", 2), 0x015E: ("flame", 3), 0x015F: ("flame", 4), 0x01F3: ("flame", 5),
    0x0225: ("fire", 1), 0x018A: ("fire", 2), 0x0307: ("explosion", 1), 0x0207: ("explosion", 3),
    0x0028: ("thunder", 1),
    # liquids, gas, poison
    0x004E: ("pour", 1), 0x02D6: ("drink", 1), 0x0240: ("bubble", 1), 0x023E: ("bubble", 2), 0x020C: ("bubble", 3),
    0x0474: ("bubble", 4), 0x0364: ("splash", 1), 0x022F: ("hiss", 1), 0x0231: ("hiss", 2), 0x00DD: ("hiss", 3),
    # crafting, tools, things
    0x002A: ("metal", 2), 0x0241: ("clank", 1), 0x03B3: ("clank", 2), 0x004A: ("clank", 3), 0x01F4: ("clank", 4),
    0x03A4: ("clank", 5), 0x0248: ("snip", 1), 0x0057: ("rustle", 1), 0x03E3: ("rustle", 2), 0x0040: ("glass", 1),
}

# Fitted to the moment they play in (the preset alone came out too short or long).
EXTRA = {
    0x011C: {"stretch": 2.0},             # crushing blow: a bigger impact
    0x015F: {"stretch": 2.5},             # fire horn blast
    0x018A: {"stretch": 0.35},            # a short flare, not a campfire
    0x01F3: {"stretch": 3.0},             # a big, slow fireball
    0x022F: {"stretch": 2.5},             # gas cloud lingers
    0x0474: {"stretch": 2.5},             # poison bubbling
    0x03E3: {"stretch": 2.5, "volume": 0.7},  # rummaging through a corpse
    0x0241: {"repeat": [5, 0.45]},        # picking a lock
    0x0248: {"repeat": [3, 0.9]},         # cutting cloth
    0x02A1: {"repeat": [3, 0.4]},         # whirlwind: spinning blades
}

if __name__ == "__main__":
    import json

    force = "--force" in sys.argv
    made = 0
    for sid, (preset, seed) in sorted(ROUND_A.items()):
        path = os.path.join(HERE, "recipes", f"0x{sid:04X}.json")
        if not force and os.path.exists(path) and (sid not in EXTRA or all(
                json.load(open(path, encoding="utf-8")).get(k) == v for k, v in EXTRA[sid].items())):
            continue
        subprocess.run([sys.executable, os.path.join(HERE, "soundforge.py"), "make", preset, f"0x{sid:04X}",
                        "--seed", str(seed)], check=True, stdout=subprocess.DEVNULL)
        if sid in EXTRA:
            recipe = json.load(open(path, encoding="utf-8"))
            recipe.update(EXTRA[sid])
            json.dump(recipe, open(path, "w", encoding="utf-8"), indent=1)
            subprocess.run([sys.executable, os.path.join(HERE, "soundforge.py"), "render", f"0x{sid:04X}"],
                           check=True, stdout=subprocess.DEVNULL)
        made += 1
    print(f"round A: made {made}, {len(ROUND_A)} assigned")
