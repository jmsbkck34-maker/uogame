# Swap Weapon (one press)
# Swaps between two saved weapons (for example a slayer and a vanquishing weapon).
# The first time, it asks you to click weapon 1 and weapon 2 in your backpack.
# Run "Forget Swap Weapons" to choose new ones.
import os, json

SAVE = os.path.join(Misc.DataDirectory(), "shard-scripts.json")
SHIELDS = set(range(0x1B72, 0x1B7C)) | set(range(0x1BC3, 0x1BC6))

def load():
    try:
        with open(SAVE) as f:
            return json.load(f)
    except Exception:
        return {}

data = load()
key = str(Player.Serial) + ".swapWeapons"
weapons = data.get(key)
if not weapons:
    first = Target.PromptTarget("Click weapon 1", 68)
    second = Target.PromptTarget("Click weapon 2", 68)
    if first > 0 and second > 0:
        weapons = [first, second]
        data[key] = weapons
        with open(SAVE, "w") as f:
            json.dump(data, f)

if weapons:
    one_hand = Player.GetItemOnLayer("RightHand")
    two_hand = Player.GetItemOnLayer("LeftHand")
    held = one_hand or (two_hand if two_hand is not None and two_hand.ItemID not in SHIELDS else None)
    next_serial = weapons[1] if held is not None and held.Serial == weapons[0] else weapons[0]
    if held is not None:
        Player.UnEquipItemByLayer("RightHand" if held is one_hand else "LeftHand", True)
        Misc.Pause(700)
    if Items.FindBySerial(next_serial) is None:
        Player.HeadMessage(33, "That weapon is gone. Run Forget Swap Weapons.")
    else:
        Player.EquipItem(next_serial)
