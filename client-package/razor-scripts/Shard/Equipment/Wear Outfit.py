# Wear Outfit (one press)
# Puts on every item of the outfit saved with "Save Outfit" that is in your backpack.
import os, json

SAVE = os.path.join(Misc.DataDirectory(), "shard-scripts.json")
try:
    with open(SAVE) as f:
        data = json.load(f)
except Exception:
    data = {}

outfit = data.get(str(Player.Serial) + ".outfit")
if not outfit:
    Player.HeadMessage(33, "No outfit saved yet. Run Save Outfit first.")
else:
    worn = 0
    for serial in outfit:
        item = Items.FindBySerial(serial)
        if item is not None and item.Container == Player.Backpack.Serial:
            Player.EquipItem(item)
            worn += 1
            Misc.Pause(700)
    Player.HeadMessage(68, "Outfit on (" + str(worn) + " items).")
