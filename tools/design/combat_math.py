"""How long fights take with the current (UOR) combat rules: each of the 12 weapons against common creatures, and
how fast each creature kills a player. Writes COMBAT-MATH.md.

    python combat_math.py [--player-dmg 100] [--monster-dmg 100] [--speed 100] [--hit-min 0] [--hit-max 100]

The options try out the shard.combat.* settings before changing them in the game. Formulas mirror BaseWeapon.cs
(CheckHit, ScaleDamageOld, ComputeDamage, AbsorbDamage, GetDelay) for pre-AOS rules.
"""
import argparse
import json
import os
import re

HERE = os.path.dirname(os.path.abspath(__file__))
TWELVE = ["Katana", "Broadsword", "DoubleAxe", "QuarterStaff", "Mace", "WarHammer", "Dagger", "Kryss", "Spear",
          "Bow", "Crossbow", "HeavyCrossbow"]
CREATURES = ["Orc", "Lizardman", "Troll", "Ettin", "OgreLord", "Lich", "Wyvern", "Dragon", "Balron", "AncientWyrm"]
# average share of virtual armour a hit removes (hit location odds x scalar x mean of Random(from..to))
VA_SHARE = (0.07 * 0.14 + 0.14 * 0.14 + 0.15 * 0.15 + 0.22 * 0.22 + 0.35 * 0.35) * 0.75


def mid(v):
    if isinstance(v, (int, float)):
        return v
    parts = [float(x) for x in str(v).split("-") if x]
    return sum(parts) / len(parts) if parts else 0


def skill(c, name):
    m = re.search(name + r" (\d+(?:\.\d+)?)", c["skills"])
    return float(m.group(1)) if m else 0.0


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--player-dmg", type=float, default=100)
    ap.add_argument("--monster-dmg", type=float, default=100)
    ap.add_argument("--speed", type=float, default=100)
    ap.add_argument("--hit-min", type=float, default=0)
    ap.add_argument("--hit-max", type=float, default=100)
    a = ap.parse_args()
    data = json.load(open(os.path.join(HERE, "data.json")))
    weapons = {w["class"]: w for w in data["weapons"]}
    creatures = {c["class"]: c for c in data["creatures"]}

    # The player: GM in their weapon skill, Tactics, Anatomy (and Lumberjacking for axes), 100 Str/Dex/stamina.
    stam, strength = 100, 100

    def hit_chance(atk, dfn):
        c = (atk + 50) / (2 * (dfn + 50))
        return min(a.hit_max / 100, max(a.hit_min / 100, c))

    rows = []
    for cname in CREATURES:
        c = creatures[cname]
        hp = mid(f"{c['hits_min']}-{c['hits_max']}")
        va = c["armor"] or 0
        their_def = max(skill(c, "Wrestling"), skill(c, "Swords"), skill(c, "Macing"), skill(c, "Fencing"))
        line = {"creature": c["creature"], "hp": round(hp), "armor": va}
        for wn in TWELVE:
            w = weapons[wn]
            base = (w["min"] + w["max"]) / 2
            mods = strength / 500 + 100 / 500 + 0.1  # Str, Anatomy, GM anatomy bonus (UOTD+)
            if w["type"] == "Axe":
                mods += 100 / 500 + 0.1               # Lumberjacking
            dmg = base * 1.5 * (1 + mods)              # Tactics at GM = +50%
            dmg = max(0.0, dmg * a.player_dmg / 100 - va * VA_SHARE)
            delay = 15000 / ((stam + 100) * w["speed"] * a.speed / 100)
            p = hit_chance(100, their_def)
            dps = p * dmg / delay
            line[wn] = round(hp / dps) if dps > 0 else 9999
        # The creature hitting a GM player in decent armour (AR 40 -> ~40% of a hit absorbed on average).
        cm = mid(f"{c['dmg_min']}-{c['dmg_max']}")
        cstr = mid(c["str"])
        ctac, canat = skill(c, "Tactics"), skill(c, "Anatomy")
        cdmg = cm * (1 + (ctac - 50) / 100) * (1 + cstr / 500 + canat / 500) / 2  # monsters' swings are halved
        cdmg = max(0.0, cdmg * a.monster_dmg / 100 * 0.6)
        cdelay = 15000 / ((min(mid(c["dex"]) or 100, 150) + 100) * 50 * a.speed / 100)  # creature fists: speed 50
        cp = hit_chance(their_def or 50, 100)
        cdps = cp * cdmg / cdelay
        line["their_dps"] = round(cdps, 1)
        line["kills_you"] = round(100 / cdps) if cdps > 0 else 9999  # a 100-hp player
        line["magic"] = "casts" if c["magery"] else ""
        rows.append(line)

    md = ["# Combat maths: how long fights take", "",
          f"Settings tried: player damage {a.player_dmg:g}%, monster damage {a.monster_dmg:g}%, swing speed "
          f"{a.speed:g}%, hit chance {a.hit_min:g}-{a.hit_max:g}%. Made by `combat_math.py`.", "",
          "**Seconds for a GM fighter (100 Str/Dex, GM skill, Tactics, Anatomy) to kill the creature** with each weapon,",
          "counting misses and armour. Then how much damage per second the creature does to that player in decent",
          "armour, and the seconds it needs to kill a 100-hit-point player who doesn't heal. Spells are not counted",
          "(creatures marked *casts* hit harder than shown).", "",
          "| Creature | HP | Armour | " + " | ".join(TWELVE) + " | Its DPS | Kills you in | |",
          "|---|---|---|" + "---|" * len(TWELVE) + "---|---|---|"]
    for r in rows:
        md.append(f"| {r['creature']} | {r['hp']} | {r['armor']} | " + " | ".join(str(r[w]) for w in TWELVE) +
                  f" | {r['their_dps']} | {r['kills_you']} s | {r['magic']} |")
    open(os.path.join(HERE, "COMBAT-MATH.md"), "w", encoding="utf-8").write("\n".join(md) + "\n")
    for r in rows:
        print(f"{r['creature']:14} hp {r['hp']:5} | " + " ".join(f"{r[w]:5}" for w in TWELVE) +
              f" | dps {r['their_dps']:5} kills in {r['kills_you']:5}s {r['magic']}")


if __name__ == "__main__":
    main()
