# Bandage Self (loop)
# Heals you with bandages whenever you are hurt or poisoned. Leave it running while you
# fight or train. Stop it from the Scripts tab (or its hotkey).
#
# Settings:
HEAL_BELOW_PERCENT = 90     # start a bandage when your hits drop below this
BANDAGE = 0x0E21            # clean bandages

def hurt():
    return Player.Poisoned or Player.Hits < Player.HitsMax * HEAL_BELOW_PERCENT / 100.0

Misc.SendMessage("Bandage Self: running.", 68)
while True:
    if Player.IsGhost or not hurt():
        Misc.Pause(500)
        continue

    bandage = Items.FindByID(BANDAGE, -1, Player.Backpack.Serial, True)
    if bandage is None:
        Player.HeadMessage(33, "Out of bandages!")
        Misc.Pause(5000)
        continue

    Journal.Clear()
    Items.UseItem(bandage)
    if Target.WaitForTarget(2000, True):
        Target.Self()
        # Wait until the bandage finishes (or fails), at most 20 seconds.
        Journal.WaitJournal("You finish applying", 20000)
        Misc.Pause(300)
    else:
        Misc.Pause(1000)
