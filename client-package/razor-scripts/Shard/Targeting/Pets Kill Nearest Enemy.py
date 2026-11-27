# Pets Kill Nearest Enemy (one press, for tamers)
# Tells all your pets to attack the nearest monster or attackable player.
RANGE = 12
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
    Player.ChatSay(0, "all kill")
    if Target.WaitForTarget(2000, True):
        Target.TargetExecute(nearest)
        Mobiles.Message(nearest, 33, "*sic 'em*")
