# Tracking (one press)
# Opens Tracking straight to the kind of creature you choose (also a quick way to train it).
# Settings: "Animals", "Monsters", "Humans" (NPCs) or "Players"
KIND = "Players"

BUTTONS = {"Animals": 1, "Monsters": 2, "Humans": 3, "Players": 4}

Gumps.ResetGump()
Player.UseSkill("Tracking")
if Gumps.WaitForGump(0, 2000):
    Gumps.SendAction(Gumps.CurrentGump(), BUTTONS.get(KIND, 4))
