# Save Outfit (one press)
# Remembers everything you are wearing right now as your outfit. Use "Wear Outfit" to put
# it all back on (after dying, or after changing for PvP).
import os, json

SAVE = os.path.join(Misc.DataDirectory(), "shard-scripts.json")
LAYERS = ["RightHand", "LeftHand", "Shoes", "Pants", "Shirt", "Head", "Gloves", "Ring",
          "Neck", "Waist", "InnerTorso", "Bracelet", "MiddleTorso", "Earrings", "Arms",
          "Cloak", "OuterTorso", "OuterLegs", "InnerLegs"]

try:
    with open(SAVE) as f:
        data = json.load(f)
except Exception:
    data = {}

outfit = []
for layer in LAYERS:
    item = Player.GetItemOnLayer(layer)
    if item is not None:
        outfit.append(item.Serial)

data[str(Player.Serial) + ".outfit"] = outfit
with open(SAVE, "w") as f:
    json.dump(data, f)
Player.HeadMessage(68, "Outfit saved (" + str(len(outfit)) + " items).")
