# Identify With Wand (loop)
# Uses the identification wand in your hand on every unidentified item in a bag you pick.
# Hold the wand first.
WANDS = (0x0DF2, 0x0DF3, 0x0DF4, 0x0DF5)

wand = Player.GetItemOnLayer("RightHand") or Player.GetItemOnLayer("LeftHand")
if wand is None or wand.ItemID not in WANDS:
    Player.HeadMessage(33, "Hold an identification wand first!")
else:
    bag_serial = Target.PromptTarget("Click the bag of items to identify", 68)
    bag = Items.FindBySerial(bag_serial) if bag_serial and bag_serial > 0 else None
    if bag is None:
        Misc.SendMessage("Identify: no bag picked.", 33)
    else:
        Items.WaitForContents(bag, 1500)
        for item in list(bag.Contains):
            Journal.Clear()
            Items.UseItem(wand)
            if not Target.WaitForTarget(2000, True):
                break
            Target.TargetExecute(item)
            Misc.Pause(1200)
            if Journal.Search("no charges") or Journal.Search("out of charges"):
                Player.HeadMessage(33, "The wand is out of charges.")
                break
        Misc.SendMessage("Identify: done.", 68)
