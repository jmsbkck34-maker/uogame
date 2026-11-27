# Mount Toggle (one press)
# Gets off your mount, or back on it. It remembers the mount you last rode; if it can't
# find it, it asks you to click your mount.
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
key = str(Player.Serial) + ".mount"

if Player.Mount is not None:
    # Dismount, then find the animal we were riding so we can get back on later.
    Mobiles.UseMobile(Player.Serial)
    Misc.Pause(800)
    pets = [p for p in (Player.Pets or []) if Player.InRangeMobile(p, 2)]
    if pets:
        data[key] = min(pets, key=lambda p: Player.DistanceTo(p)).Serial
        save(data)
else:
    mount = data.get(key)
    mobile = Mobiles.FindBySerial(mount) if mount else None
    if mobile is None or not Player.InRangeMobile(mobile, 2):
        mount = Target.PromptTarget("Click your mount", 68)
        mobile = Mobiles.FindBySerial(mount) if mount and mount > 0 else None
        if mobile is not None:
            data[key] = mount
            save(data)
    if mobile is not None:
        Mobiles.UseMobile(mobile)
