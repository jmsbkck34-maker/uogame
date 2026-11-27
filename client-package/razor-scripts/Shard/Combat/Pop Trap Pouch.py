# Pop Trap Pouch (one press, PvP)
# Opens a trapped pouch from your backpack to break a paralyze. Make trapped pouches with
# "Make Trap Pouches". It only pops one when you are actually paralyzed, unless you set
# ONLY_WHEN_PARALYZED = False.
ONLY_WHEN_PARALYZED = True
POUCH = 0x0E79

if ONLY_WHEN_PARALYZED and not Player.Paralized:
    Player.HeadMessage(90, "You're not paralyzed.")
else:
    pouch = Items.FindByID(POUCH, -1, Player.Backpack.Serial, False)
    if pouch is None:
        Player.HeadMessage(33, "No trap pouches left!")
    else:
        Items.UseItem(pouch)
