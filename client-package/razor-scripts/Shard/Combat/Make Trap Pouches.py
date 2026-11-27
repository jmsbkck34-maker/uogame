# Make Trap Pouches (loop)
# Casts Magic Trap on every empty pouch directly in your backpack so "Pop Trap Pouch" can
# break paralyze. Needs Magery and reagents (garlic, spider's silk, sulfurous ash).
POUCH = 0x0E79

pouches = [i for i in Player.Backpack.Contains if i.ItemID == POUCH]
if not pouches:
    Player.HeadMessage(33, "Put some empty pouches in your backpack first.")
for pouch in pouches:
    while Player.Mana < 9:
        if not Player.BuffsExist("Meditation"):
            Player.UseSkill("Meditation")
        Misc.Pause(2500)
    Spells.CastMagery("Magic Trap")
    if Target.WaitForTarget(4000, True):
        Target.TargetExecute(pouch)
    Misc.Pause(1800)
Misc.SendMessage("Make Trap Pouches: done.", 68)
