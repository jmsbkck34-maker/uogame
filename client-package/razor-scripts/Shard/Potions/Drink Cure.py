# Drink Cure (one press)
potion = Items.FindByID(0x0F07, -1, Player.Backpack.Serial, True)
if potion is None:
    Player.HeadMessage(33, "No cure potions!")
else:
    Items.UseItem(potion)
