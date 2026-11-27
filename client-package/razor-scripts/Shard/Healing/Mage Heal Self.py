# Mage Heal Self (loop)
# Cures poison with Cure and heals with Greater Heal (Heal when only lightly hurt).
# Needs Magery and the reagents.
#
# Settings:
GREATER_HEAL_BELOW = 70     # percent of max hits
HEAL_BELOW = 90

def cast_on_self(spell):
    Spells.CastMagery(spell)
    if Target.WaitForTarget(4000, True):
        Target.Self()
    Misc.Pause(600)

Misc.SendMessage("Mage Heal Self: running.", 68)
while True:
    if Player.IsGhost:
        Misc.Pause(1000)
        continue

    percent = Player.Hits * 100.0 / max(1, Player.HitsMax)
    if Player.Poisoned and Player.Mana >= 6:
        cast_on_self("Cure")
    elif percent < GREATER_HEAL_BELOW and Player.Mana >= 11:
        cast_on_self("Greater Heal")
    elif percent < HEAL_BELOW and Player.Mana >= 4:
        cast_on_self("Heal")
    else:
        Misc.Pause(400)
