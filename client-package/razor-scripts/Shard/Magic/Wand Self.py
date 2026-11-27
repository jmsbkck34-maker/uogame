# Wand: Self (one press)
# Uses the wand in your hand on yourself (heal and greater heal wands).
# Hold the wand you want first.
WANDS = (0x0DF2, 0x0DF3, 0x0DF4, 0x0DF5)

wand = Player.GetItemOnLayer("RightHand") or Player.GetItemOnLayer("LeftHand")
if wand is None or wand.ItemID not in WANDS:
    Player.HeadMessage(33, "Hold a wand first!")
else:
    Items.UseItem(wand)
    if Target.WaitForTarget(2000, True):
        Target.Self()
