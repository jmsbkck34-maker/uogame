# Melee Trainer (loop)
# Trains your weapon skill and Tactics on a training dummy (works to about 30 skill), and
# bandages you when hurt so you can also train on a tame pet or a weak monster you pick.
#
# How to use: stand next to a training dummy (or your sparring target) and start the
# script. Click the dummy/target when it asks.
#
# Settings:
import sys
BANDAGE_BELOW_PERCENT = 70
BANDAGE = 0x0E21
DUMMIES = (0x1070, 0x1074)

target = Target.PromptTarget("Click the training dummy or sparring target", 68)
dummy = Items.FindBySerial(target) if target and target > 0 else None
mobile = Mobiles.FindBySerial(target) if target and target > 0 and dummy is None else None
if dummy is None and mobile is None:
    Misc.SendMessage("Melee Trainer: nothing picked, stopping.", 33)
    sys.exit()

def maybe_bandage():
    if Player.Hits >= Player.HitsMax * BANDAGE_BELOW_PERCENT / 100.0:
        return
    bandage = Items.FindByID(BANDAGE, -1, Player.Backpack.Serial, True)
    if bandage is None:
        return
    Items.UseItem(bandage)
    if Target.WaitForTarget(2000, True):
        Target.Self()

Misc.SendMessage("Melee Trainer: running.", 68)
while True:
    if Player.IsGhost:
        break
    if dummy is not None:
        Items.UseItem(dummy)
        Misc.Pause(3200)
    else:
        if Mobiles.FindBySerial(target) is None:
            Misc.SendMessage("Melee Trainer: the target is gone.", 33)
            break
        Player.Attack(target)
        maybe_bandage()
        Misc.Pause(4000)
