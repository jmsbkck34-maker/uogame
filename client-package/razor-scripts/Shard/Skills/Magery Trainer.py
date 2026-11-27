# Magery Trainer (loop)
# Casts the right spell for your Magery skill, heals itself after self-damaging spells and
# meditates when mana runs out (training Meditation too). Bring plenty of reagents.
# Start at 30+ Magery (buy the first points from a mage NPC). Train somewhere safe.
#
# (skill below, spell, mana, needs a target)
SPELLS = [
    (37.0, "Bless", 9, True),
    (51.0, "Greater Heal", 11, True),
    (65.0, "Mind Blast", 14, True),
    (80.0, "Invisibility", 20, True),
    (120.0, "Mana Vampire", 40, True),
]

def pick():
    skill = Player.GetSkillValue("Magery")
    for below, spell, mana, target in SPELLS:
        if skill < below:
            return spell, mana, target
    return SPELLS[-1][1], SPELLS[-1][2], SPELLS[-1][3]

def cast_on_self(spell):
    Spells.CastMagery(spell)
    if Target.WaitForTarget(4000, True):
        Target.Self()

def meditate():
    while Player.Mana < Player.ManaMax and not Player.IsGhost:
        if not Player.BuffsExist("Meditation"):
            Player.UseSkill("Meditation")
        Misc.Pause(2500)

Misc.SendMessage("Magery Trainer: running.", 68)
while True:
    if Player.IsGhost:
        Misc.SendMessage("Magery Trainer: you died, stopping.", 33)
        break
    if Player.Hits < Player.HitsMax * 0.6 and Player.Mana >= 11:
        cast_on_self("Greater Heal")
        Misc.Pause(1500)
        continue
    spell, mana, target = pick()
    if Player.Mana < mana:
        meditate()
        continue
    if target:
        cast_on_self(spell)
    else:
        Spells.CastMagery(spell)
    Misc.Pause(2000)
