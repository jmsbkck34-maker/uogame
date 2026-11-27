# Poison Weapon (one press)
# Coats the weapon in your hand with your strongest poison potion. Needs Poisoning, and
# a dagger, kryss, fencing or other edged weapon.
POISON = 0x0F0A

weapon = Player.GetItemOnLayer("RightHand") or Player.GetItemOnLayer("LeftHand")
potion = Items.FindByID(POISON, -1, Player.Backpack.Serial, True)
if weapon is None:
    Player.HeadMessage(33, "Hold a weapon first!")
elif potion is None:
    Player.HeadMessage(33, "No poison potions!")
else:
    Player.UseSkill("Poisoning")
    if Target.WaitForTarget(2000, True):
        Target.TargetExecute(potion)
        if Target.WaitForTarget(2000, True):
            Target.TargetExecute(weapon)
