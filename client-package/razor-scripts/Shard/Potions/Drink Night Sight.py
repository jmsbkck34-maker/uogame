# Drink Night Sight (one press)
potion = Items.FindByID(0x0F06, -1, Player.Backpack.Serial, True)
if potion is None:
    Player.HeadMessage(33, "No night sight potions!")
else:
    Items.UseItem(potion)
