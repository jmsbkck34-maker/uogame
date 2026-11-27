# Forget Home Rune (one press)
# Clears the saved home rune so Recall Home / Gate Home ask for a new one.
import os, json

SAVE = os.path.join(Misc.DataDirectory(), "shard-scripts.json")
try:
    with open(SAVE) as f:
        data = json.load(f)
except Exception:
    data = {}
data.pop(str(Player.Serial) + ".homeRune", None)
with open(SAVE, "w") as f:
    json.dump(data, f)
Player.HeadMessage(68, "Home rune forgotten.")
