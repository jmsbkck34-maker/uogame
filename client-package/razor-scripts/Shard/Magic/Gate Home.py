# Gate Home (one press)
# Opens a gate to your home rune (the same rune Recall Home uses). Needs 7th circle magery.
import os, json

SAVE = os.path.join(Misc.DataDirectory(), "shard-scripts.json")

def load():
    try:
        with open(SAVE) as f:
            return json.load(f)
    except Exception:
        return {}

data = load()
key = str(Player.Serial) + ".homeRune"
rune = data.get(key)
if not rune or Items.FindBySerial(rune) is None:
    rune = Target.PromptTarget("Click your home rune", 68)
    if rune and rune > 0:
        data[key] = rune
        with open(SAVE, "w") as f:
            json.dump(data, f)
    else:
        rune = None

if rune:
    if Player.Mana < 40:
        Player.HeadMessage(33, "Not enough mana!")
    else:
        Spells.CastMagery("Gate Travel")
        if Target.WaitForTarget(5000, True):
            Target.TargetExecute(rune)
