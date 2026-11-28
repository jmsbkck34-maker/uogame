# Potion Maker (keeps running)
# Opens a small window that shows how many of each potion you carry, your empty
# bottles and reagents, and a "Make" button next to each potion.
# Click a batch size (5 / 10 / 25 / 50), then "Make" on a potion: the script uses
# your mortar and pestle and keeps crafting until the batch is done or you run
# out of bottles, reagents or mortars.
#
# Needs: Alchemy, a mortar and pestle, empty bottles and reagents in your backpack.
# Stop it with the "Close" button (or stop the script in Razor Enhanced).
#
# Change which strength is made for each potion in the POTIONS list below:
#   (label, potion item ID, craft group, item in that group, reagent, reagents per potion)
# The counts are for all strengths of that potion together (they look alike).

GUMP_ID = 0x5A11CE01
BATCHES = [5, 10, 25, 50]
MAKE_LAST = 21          # "Make last" button in the crafting window
MORTAR = 0x0E9B
BOTTLE = 0x0F0E

BLACK_PEARL, BLOODMOSS, GARLIC, GINSENG = 0x0F7A, 0x0F7B, 0x0F84, 0x0F85
MANDRAKE, NIGHTSHADE, SULFUR, SPIDER_SILK = 0x0F86, 0x0F88, 0x0F8C, 0x0F8D

POTIONS = [
    ("Greater Heal",      0x0F0C, 3, 2, GINSENG,     7),
    ("Greater Cure",      0x0F07, 6, 2, GARLIC,      6),
    ("Total Refresh",     0x0F0B, 0, 1, BLACK_PEARL, 5),
    ("Greater Strength",  0x0F09, 4, 1, MANDRAKE,    5),
    ("Greater Agility",   0x0F08, 1, 1, BLOODMOSS,   3),
    ("Greater Explosion", 0x0F0D, 7, 2, SULFUR,      10),
    ("Greater Poison",    0x0F0A, 5, 2, NIGHTSHADE,  4),
    ("Night Sight",       0x0F06, 2, 0, SPIDER_SILK, 1),
]

REAGENTS = [
    ("Pearl", BLACK_PEARL), ("Moss", BLOODMOSS), ("Garlic", GARLIC), ("Ginseng", GINSENG),
    ("Root", MANDRAKE), ("Shade", NIGHTSHADE), ("Ash", SULFUR), ("Silk", SPIDER_SILK),
]

WHITE, YELLOW, GREEN, RED, GREY = 1152, 53, 68, 33, 946

batch = 10
status = "Ready."


def count(item_id):
    return Items.BackpackCount(item_id, -1)


def craft_button(group):
    return 1 + 7 * group          # "show group" buttons


def item_button(index):
    return 2 + 7 * index          # "create item" buttons


def find_mortar():
    return Items.FindByID(MORTAR, -1, Player.Backpack.Serial, True)


def show():
    gd = Gumps.CreateGump(True, True, False, False)
    gd.gumpId = GUMP_ID
    gd.serial = Player.Serial
    width, height = 380, 120 + len(POTIONS) * 28 + 70
    Gumps.AddPage(gd, 0)
    Gumps.AddBackground(gd, 0, 0, width, height, 9270)
    Gumps.AddAlphaRegion(gd, 10, 10, width - 20, height - 20)
    Gumps.AddLabel(gd, 135, 16, YELLOW, "Potion Maker")

    # Batch size
    Gumps.AddLabel(gd, 20, 42, WHITE, "Batch:")
    x = 70
    for i, size in enumerate(BATCHES):
        Gumps.AddButton(gd, x, 40, 4005 if size != batch else 4006, 4007, 10 + i, 1, 0)
        Gumps.AddLabel(gd, x + 34, 42, GREEN if size == batch else GREY, str(size))
        x += 70

    # Potions
    y = 72
    for i, (label, pid, group, index, reg, per) in enumerate(POTIONS):
        have = count(pid)
        regs = count(reg)
        can = regs // per
        Gumps.AddItem(gd, 18, y - 2, pid)
        Gumps.AddLabel(gd, 55, y, WHITE, label)
        Gumps.AddLabel(gd, 195, y, YELLOW if have > 0 else RED, str(have))
        Gumps.AddLabel(gd, 235, y, GREY, "(regs for %d)" % can)
        Gumps.AddButton(gd, 330, y, 4023, 4025, 100 + i, 1, 0)
        y += 28

    # Supplies
    bottles = count(BOTTLE)
    mortar = find_mortar()
    y += 6
    Gumps.AddLabel(gd, 20, y, WHITE if bottles else RED, "Empty bottles: %d" % bottles)
    Gumps.AddLabel(gd, 200, y, WHITE if mortar else RED, "Mortar: %s" % ("yes" if mortar else "NONE"))
    y += 22
    line = "  ".join(["%s %d" % (name, count(rid)) for name, rid in REAGENTS])
    Gumps.AddLabel(gd, 20, y, GREY, line)
    y += 24
    Gumps.AddLabel(gd, 20, y, GREEN, status)

    Gumps.AddButton(gd, 20, height - 34, 4014, 4016, 2, 1, 0)
    Gumps.AddLabel(gd, 55, height - 32, WHITE, "Refresh")
    Gumps.AddButton(gd, 280, height - 34, 4017, 4019, 1, 1, 0)
    Gumps.AddLabel(gd, 315, height - 32, WHITE, "Close")

    Gumps.CloseGump(GUMP_ID)
    Gumps.SendGump(gd, 150, 150)


def wait_click(timeout_ms):
    """Returns the button pressed on our window, 0 if it was closed, or None on timeout."""
    waited = 0
    while waited < timeout_ms:
        gd = Gumps.GetGumpData(GUMP_ID)
        if gd is not None and gd.hasResponse:
            return gd.buttonid
        Misc.Pause(200)
        waited += 200
    return None


def make(potion, amount):
    label, pid, group, index, reg, per = potion
    made = 0
    craft_gump = 0
    stalls = 0
    Gumps.CloseGump(GUMP_ID)

    while made < amount:
        if count(BOTTLE) < 1:
            return "Out of empty bottles. Made %d %s." % (made, label)
        if count(reg) < per:
            return "Out of reagents. Made %d %s." % (made, label)
        mortar = find_mortar()
        if mortar is None:
            return "No mortar and pestle left. Made %d %s." % (made, label)

        before = count(pid)
        bottles_before = count(BOTTLE)

        if craft_gump == 0 or not Gumps.HasGump(craft_gump):
            # Open the crafting window and pick the potion (first time, or after a mortar broke).
            Items.UseItem(mortar)
            if not Gumps.WaitForGump(0, 3000):
                return "The crafting window did not open."
            craft_gump = Gumps.CurrentGump()
            Gumps.SendAction(craft_gump, craft_button(group))
            Gumps.WaitForGump(craft_gump, 3000)
            Gumps.SendAction(craft_gump, item_button(index))
        else:
            Gumps.SendAction(craft_gump, MAKE_LAST)

        # The crafting window comes back after each attempt.
        Gumps.WaitForGump(craft_gump, 6000)
        Misc.Pause(300)

        if count(pid) > before:
            made += 1
            stalls = 0
            Player.HeadMessage(GREEN, "%s %d/%d" % (label, made, amount))
        elif count(BOTTLE) == bottles_before:
            # Nothing used up: maybe the window was lost. Try again from scratch, but not forever.
            stalls += 1
            craft_gump = 0
            if stalls >= 2:
                return "Crafting stopped (skill too low or missing supplies?). Made %d %s." % (made, label)
        # A failed attempt uses reagents but keeps the bottle: just try again.

    if craft_gump:
        Gumps.CloseGump(craft_gump)
    return "Done: made %d %s." % (made, label)


while True:
    show()
    button = wait_click(8000)
    if button is None:
        continue            # no click: redraw so the counts stay current
    if button in (0, 1):
        Gumps.CloseGump(GUMP_ID)
        break
    if 10 <= button < 10 + len(BATCHES):
        batch = BATCHES[button - 10]
        status = "Batch size: %d." % batch
    elif 100 <= button < 100 + len(POTIONS):
        potion = POTIONS[button - 100]
        status = "Making %d %s..." % (batch, potion[0])
        status = make(potion, batch)
        Player.HeadMessage(YELLOW, status)
    else:
        status = "Ready."
