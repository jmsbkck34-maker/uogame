# Forget Swap Weapons (one press)
# Clears the two saved weapons so Swap Weapon asks again.
import os, json

SAVE = os.path.join(Misc.DataDirectory(), "shard-scripts.json")
try:
    with open(SAVE) as f:
        data = json.load(f)
except Exception:
    data = {}
data.pop(str(Player.Serial) + ".swapWeapons", None)
with open(SAVE, "w") as f:
    json.dump(data, f)
Player.HeadMessage(68, "Swap weapons forgotten.")
