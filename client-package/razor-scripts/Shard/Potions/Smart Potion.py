# Smart Potion (one press)
# Drinks the potion you need most right now:
#   poisoned -> Cure, hurt -> Heal, tired -> Refresh.
# Put it on one hotkey and press it in a fight.
CURE, HEAL, REFRESH = 0x0F07, 0x0F0C, 0x0F0B

def drink(item_id, label):
    potion = Items.FindByID(item_id, -1, Player.Backpack.Serial, True)
    if potion is None:
        Player.HeadMessage(33, "No " + label + " potions!")
        return False
    Items.UseItem(potion)
    return True

if Player.Poisoned:
    drink(CURE, "cure")
elif Player.Hits < Player.HitsMax * 0.85:
    drink(HEAL, "heal")
elif Player.Stam < Player.StamMax * 0.6:
    drink(REFRESH, "refresh")
else:
    Player.HeadMessage(68, "You don't need a potion.")
