# Poisoning Trainer (loop)
# Applies poison potions to the weapon in your hand until you run out. Lesser and regular
# poison are best early on; greater and deadly later.
import sys
POISON = 0x0F0A

weapon = Player.GetItemOnLayer("RightHand") or Player.GetItemOnLayer("LeftHand")
if weapon is None:
    Misc.SendMessage("Poisoning Trainer: hold a dagger or other edged weapon.", 33)
    sys.exit()

Misc.SendMessage("Poisoning Trainer: running.", 68)
while True:
    potion = Items.FindByID(POISON, -1, Player.Backpack.Serial, True)
    if potion is None:
        Misc.SendMessage("Poisoning Trainer: out of poison potions.", 68)
        break
    Player.UseSkill("Poisoning")
    if Target.WaitForTarget(2000, True):
        Target.TargetExecute(potion)
        if Target.WaitForTarget(2000, True):
            Target.TargetExecute(weapon)
    Misc.Pause(10500)
