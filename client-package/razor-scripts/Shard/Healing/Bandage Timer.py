# Bandage Timer (loop)
# Shows a countdown over your head while a bandage is being applied, and "Bandage done"
# when it finishes. Runs alongside your own bandaging (by hand or by script).

Misc.SendMessage("Bandage Timer: running.", 68)
while True:
    Journal.Clear()
    if not Journal.WaitJournal("You begin applying", 600000):
        continue
    started = 0
    while started < 20000:
        if (Journal.Search("You finish applying") or Journal.Search("You heal") or
                Journal.Search("You have cured") or Journal.Search("barely help") or
                Journal.Search("stop applying") or Journal.Search("did not stay close")):
            break
        if started % 1000 == 0:
            Player.HeadMessage(90, str(started // 1000))
        Misc.Pause(250)
        started += 250
    Player.HeadMessage(68, "Bandage done")
