# Wand: Last Target (one press)
# Zaps your last target with the wand in your hand (lightning, mana drain, fireball...).
# If you are not holding a wand, it equips the first wand in your backpack.
WANDS = (0x0DF2, 0x0DF3, 0x0DF4, 0x0DF5)

def held_wand():
    item = Player.GetItemOnLayer("RightHand") or Player.GetItemOnLayer("LeftHand")
    if item is not None and item.ItemID in WANDS:
        return item
    return None

wand = held_wand()
if wand is None:
    for item_id in WANDS:
        found = Items.FindByID(item_id, -1, Player.Backpack.Serial, True)
        if found is not None:
            Player.EquipItem(found)
            Misc.Pause(800)
            wand = held_wand()
            break

if wand is None:
    Player.HeadMessage(33, "No wand found!")
else:
    target = Target.GetLast()
    Items.UseItem(wand)
    if Target.WaitForTarget(2000, True):
        if target:
            Target.TargetExecute(target)
        else:
            Player.HeadMessage(90, "Pick a target!")
