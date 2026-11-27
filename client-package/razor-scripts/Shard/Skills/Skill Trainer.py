# Skill Trainer (loop)
# Uses one skill over and over. Change SKILL to the one you want to train.
#
#   No target:     "Hiding", "Stealth" (needs Hiding 30+), "Detecting Hidden",
#                  "Spirit Speak", "Meditation"
#   On yourself:   "Anatomy", "Evaluating Intelligence"
#   On a target:   "Animal Lore", "Arms Lore", "Item Identification", "Forensic Evaluation",
#                  "Taste Identification" (you click the target once when it starts)
#
# Shard tips: skills don't gain inside the West Britain Bank, and gain 50% faster in
# dungeons. A Skill Gain boost scroll speeds it up even more ([boosts).
#
# Settings:
import sys
SKILL = "Hiding"

NO_TARGET = {"Hiding": 10500, "Stealth": 10500, "Detecting Hidden": 10500,
             "Spirit Speak": 4500, "Meditation": 10500}
ON_SELF = {"Anatomy": 1200, "Evaluating Intelligence": 1200}
ON_TARGET = {"Animal Lore": 1200, "Arms Lore": 1200, "Item Identification": 1200,
             "Forensic Evaluation": 1200, "Taste Identification": 1200}

target = None
if SKILL in ON_TARGET:
    target = Target.PromptTarget("Click what to use " + SKILL + " on", 68)
    if not target or target <= 0:
        Misc.SendMessage("Skill Trainer: no target picked, stopping.", 33)
        sys.exit()
elif SKILL not in NO_TARGET and SKILL not in ON_SELF:
    Misc.SendMessage("Skill Trainer: unknown skill '" + SKILL + "'. Check the spelling.", 33)
    sys.exit()

Misc.SendMessage("Skill Trainer: training " + SKILL + ".", 68)
while True:
    if Player.IsGhost:
        Misc.Pause(1000)
        continue
    if SKILL == "Stealth" and Player.Visible:
        Player.UseSkill("Hiding")
        Misc.Pause(10500)
        continue
    if SKILL == "Meditation" and Player.Mana >= Player.ManaMax:
        # Meditation only gains while you are missing mana: spend some first.
        Spells.CastMagery("Night Sight")
        if Target.WaitForTarget(3000, True):
            Target.Self()
        Misc.Pause(1500)
        continue

    Player.UseSkill(SKILL)
    if SKILL in ON_SELF:
        if Target.WaitForTarget(2000, True):
            Target.Self()
        Misc.Pause(ON_SELF[SKILL])
    elif SKILL in ON_TARGET:
        if Target.WaitForTarget(2000, True):
            Target.TargetExecute(target)
        Misc.Pause(ON_TARGET[SKILL])
    else:
        Misc.Pause(NO_TARGET[SKILL])
