# Throw Explosion Potion (one press)
# Arms an explosion potion and throws it at the creature you are fighting (your last
# attack target; otherwise your last target).
EXPLOSION = 0x0F0D

potion = Items.FindByID(EXPLOSION, -1, Player.Backpack.Serial, True)
if potion is None:
    Player.HeadMessage(33, "No explosion potions!")
else:
    target = Target.GetLastAttack() or Target.GetLast()
    Items.UseItem(potion)
    if Target.WaitForTarget(2000, True):
        if target:
            Target.TargetExecute(target)
        else:
            Player.HeadMessage(90, "Pick a target!")
