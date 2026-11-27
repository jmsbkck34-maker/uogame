# Recall Home (one press)
# Recalls to your home rune. The first time, it asks you to click the rune you want; it
# remembers it for this character. Run "Forget Home Rune" to pick a different one.
import os, json

SAVE = os.path.join(Misc.DataDirectory(), "shard-scripts.json")

def load():
    try:
        with open(SAVE) as f:
            return json.load(f)
    except Exception:
        return {}

def save(data):
    with open(SAVE, "w") as f:
        json.dump(data, f)

data = load()
key = str(Player.Serial) + ".homeRune"
rune = data.get(key)
if not rune or Items.FindBySerial(rune) is None:
    rune = Target.PromptTarget("Click your home rune", 68)
    if rune and rune > 0:
        data[key] = rune
        save(data)
    else:
        rune = None

if rune:
    if Player.Mana < 11:
        Player.HeadMessage(33, "Not enough mana!")
    else:
        Spells.CastMagery("Recall")
        if Target.WaitForTarget(4000, True):
            Target.TargetExecute(rune)
