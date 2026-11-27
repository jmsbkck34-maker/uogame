# Dye Bag Contents (one press)
# Dyes every item in a bag with your dye tub (set the tub's color first).
# Click the dye tub, then the bag.

tub_serial = Target.PromptTarget("Click your dye tub", 68)
bag_serial = Target.PromptTarget("Click the bag of items to dye", 68)
bag = Items.FindBySerial(bag_serial) if bag_serial and bag_serial > 0 else None

if not tub_serial or tub_serial <= 0 or bag is None:
    Misc.SendMessage("Dye Bag Contents: pick a dye tub and a bag.", 33)
else:
    Items.WaitForContents(bag, 1500)
    for item in list(bag.Contains):
        Items.UseItem(tub_serial)
        if Target.WaitForTarget(2000, True):
            Target.TargetExecute(item)
        Misc.Pause(900)
    Misc.SendMessage("Dye Bag Contents: done.", 68)
