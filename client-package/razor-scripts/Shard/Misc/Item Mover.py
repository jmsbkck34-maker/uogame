# Item Mover (one press)
# Moves items from one container to another: click the source bag, the destination
# (a chest, bank box or bag), then an example item to move only that kind - or press Esc
# at the last step to move everything.

source_serial = Target.PromptTarget("Click the container to move FROM", 68)
dest_serial = Target.PromptTarget("Click the container to move TO", 68)
example_serial = Target.PromptTarget("Click an example item (Esc = move everything)", 68)

source = Items.FindBySerial(source_serial) if source_serial and source_serial > 0 else None
dest = Items.FindBySerial(dest_serial) if dest_serial and dest_serial > 0 else None
example = Items.FindBySerial(example_serial) if example_serial and example_serial > 0 else None

if source is None or dest is None:
    Misc.SendMessage("Item Mover: pick two containers.", 33)
else:
    Items.WaitForContents(source, 1500)
    moved = 0
    for item in list(source.Contains):
        if example is not None and (item.ItemID != example.ItemID or item.Hue != example.Hue):
            continue
        Items.Move(item, dest, 0)
        moved += 1
        Misc.Pause(650)
    Misc.SendMessage("Item Mover: moved " + str(moved) + " item stacks.", 68)
