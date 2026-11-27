# Drink Strength (one press)
potion = Items.FindByID(0x0F09, -1, Player.Backpack.Serial, True)
if potion is None:
    Player.HeadMessage(33, "No strength potions!")
else:
    Items.UseItem(potion)
