# Drink Refresh (one press)
potion = Items.FindByID(0x0F0B, -1, Player.Backpack.Serial, True)
if potion is None:
    Player.HeadMessage(33, "No refresh potions!")
else:
    Items.UseItem(potion)
