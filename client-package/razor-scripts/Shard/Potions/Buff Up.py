# Buff Up (one press)
# Drinks a Strength and an Agility potion, then a Refresh potion if you are tired.
STRENGTH, AGILITY, REFRESH = 0x0F09, 0x0F08, 0x0F0B

for item_id, label in ((STRENGTH, "strength"), (AGILITY, "agility")):
    potion = Items.FindByID(item_id, -1, Player.Backpack.Serial, True)
    if potion is None:
        Player.HeadMessage(33, "No " + label + " potions!")
        continue
    Items.UseItem(potion)
    Misc.Pause(1200)

if Player.Stam < Player.StamMax:
    potion = Items.FindByID(REFRESH, -1, Player.Backpack.Serial, True)
    if potion is not None:
        Items.UseItem(potion)
