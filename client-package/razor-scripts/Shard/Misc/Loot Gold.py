# Loot Gold (loop)
# Opens monster corpses next to you and takes the gold (and gems, if you want them).
# It skips corpses of players so you don't get flagged a criminal for looting.
#
# Settings:
LOOT = [
    0x0EED,                             # gold
    # Gems: remove the "#" from the next line to loot them too.
    # 0x0F0F, 0x0F10, 0x0F11, 0x0F13, 0x0F15, 0x0F16, 0x0F18, 0x0F25, 0x0F26, 0x0F30,
]
RANGE = 2

def is_monster_corpse(corpse):
    # Monster corpses read "a corpse of an orc"; player corpses read "a corpse of Boss".
    name = (corpse.Name or "").lower()
    marker = "corpse of "
    if marker not in name:
        return True
    rest = (corpse.Name or "")[name.index(marker) + len(marker):]
    return rest[:1].islower()

done = []
Misc.SendMessage("Loot Gold: running.", 68)
while True:
    f = Items.Filter()
    f.IsCorpse = True
    f.RangeMax = RANGE
    f.OnGround = True
    for corpse in Items.ApplyFilter(f):
        if corpse.Serial in done or not is_monster_corpse(corpse):
            continue
        Items.WaitForContents(corpse, 1500)
        Misc.Pause(400)
        for item in corpse.Contains:
            if item.ItemID in LOOT:
                Items.Move(item, Player.Backpack, 0)
                Misc.Pause(700)
        done.append(corpse.Serial)
        if len(done) > 200:
            done = done[-100:]
    Misc.Pause(500)
