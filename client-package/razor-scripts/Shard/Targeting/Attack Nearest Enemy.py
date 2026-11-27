# Attack Nearest Enemy (one press)
# Attacks the nearest monster or attackable player and makes it your last target.
# Never picks blue (innocent) players or your own pets.
#
# Settings:
RANGE = 12
# Notoriety: 3 = attackable (grey monsters), 4 = criminal, 5 = enemy (factions/guild war),
# 6 = murderer (red). Add 1 (innocent) only if you really mean it.
NOTORIETY = [3, 4, 5, 6]

from System.Collections.Generic import List
from System import Byte

f = Mobiles.Filter()
f.Enabled = True
f.RangeMax = RANGE
f.Notorieties = List[Byte]([Byte(n) for n in NOTORIETY])

pets = set(p.Serial for p in (Player.Pets or []))
enemies = [m for m in Mobiles.ApplyFilter(f)
           if m.Serial not in pets and m.Serial != Player.Serial and not m.IsGhost]
if not enemies:
    Player.HeadMessage(90, "No enemies nearby.")
else:
    nearest = min(enemies, key=lambda m: Player.DistanceTo(m))
    Target.SetLast(nearest)
    Player.Attack(nearest)
    Mobiles.Message(nearest, 33, "*target*")
