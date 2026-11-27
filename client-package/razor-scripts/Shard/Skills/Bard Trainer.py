# Bard Trainer (loop)
# Trains Musicianship, Peacemaking or Provocation with an instrument from your backpack.
#
#   "Musicianship": plays your instrument over and over.
#   "Peacemaking":  calms the area (stand near some creatures).
#   "Provocation":  click two creatures when it starts; it makes the first fight the second.
#                   Pick creatures that won't kill you if it fails!
#
# Settings:
import sys
SKILL = "Musicianship"
INSTRUMENTS = (0x0E9C, 0x0E9D, 0x0E9E, 0x0EB1, 0x0EB2, 0x0EB3, 0x0EB4, 0x2805)

def instrument():
    for item_id in INSTRUMENTS:
        found = Items.FindByID(item_id, -1, Player.Backpack.Serial, True)
        if found is not None:
            return found
    return None

if instrument() is None:
    Misc.SendMessage("Bard Trainer: put an instrument in your backpack.", 33)
    sys.exit()

first = second = None
if SKILL == "Provocation":
    first = Target.PromptTarget("Click the creature to provoke", 68)
    second = Target.PromptTarget("Click the creature it should attack", 68)

Misc.SendMessage("Bard Trainer: training " + SKILL + ".", 68)
while True:
    if Player.IsGhost:
        break
    tool = instrument()
    if tool is None:
        Misc.SendMessage("Bard Trainer: your instrument broke.", 33)
        break
    if SKILL == "Musicianship":
        Items.UseItem(tool)
        Misc.Pause(1700)
    elif SKILL == "Peacemaking":
        Player.UseSkill("Peacemaking")
        if Target.WaitForTarget(2000, True):
            Target.Self()
        Misc.Pause(5500)
    elif SKILL == "Provocation":
        Player.UseSkill("Provocation")
        if Target.WaitForTarget(2000, True):
            Target.TargetExecute(first)
            if Target.WaitForTarget(2000, True):
                Target.TargetExecute(second)
        Misc.Pause(5500)
    else:
        Misc.SendMessage("Bard Trainer: SKILL must be Musicianship, Peacemaking or Provocation.", 33)
        break
