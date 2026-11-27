# Para Pouch Alert (loop, PvP)
# Pops a trap pouch automatically the moment you are paralyzed.
POUCH = 0x0E79

Misc.SendMessage("Para Pouch Alert: running.", 68)
while True:
    if Player.Paralized and not Player.IsGhost:
        pouch = Items.FindByID(POUCH, -1, Player.Backpack.Serial, False)
        if pouch is None:
            Player.HeadMessage(33, "Paralyzed - no trap pouches!")
            Misc.Pause(2000)
        else:
            Items.UseItem(pouch)
            Misc.Pause(800)
    Misc.Pause(100)
