# Drink Agility (one press)
potion = Items.FindByID(0x0F08, -1, Player.Backpack.Serial, True)
if potion is None:
    Player.HeadMessage(33, "No agility potions!")
else:
    Items.UseItem(potion)
