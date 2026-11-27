# Drink Heal (one press)
potion = Items.FindByID(0x0F0C, -1, Player.Backpack.Serial, True)
if potion is None:
    Player.HeadMessage(33, "No heal potions!")
else:
    Items.UseItem(potion)
