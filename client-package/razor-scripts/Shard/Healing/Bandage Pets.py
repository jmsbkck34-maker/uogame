# Bandage Pets (loop)
# Keeps your pets bandaged: heals the most hurt pet standing next to you (or cures it if
# poisoned). Needs Veterinary and Animal Lore for the best results.
#
# Settings:
HEAL_BELOW_PERCENT = 90
BANDAGE = 0x0E21

def my_hurt_pets():
    pets = []
    for pet in Player.Pets or []:
        if pet is None or pet.Deleted or not Player.InRangeMobile(pet, 1):
            continue
        if pet.Poisoned or pet.Hits < pet.HitsMax * HEAL_BELOW_PERCENT / 100.0:
            pets.append(pet)
    pets.sort(key=lambda m: m.Hits * 1.0 / max(1, m.HitsMax))
    return pets

Misc.SendMessage("Bandage Pets: running.", 68)
while True:
    pets = my_hurt_pets()
    if Player.IsGhost or not pets:
        Misc.Pause(600)
        continue
    bandage = Items.FindByID(BANDAGE, -1, Player.Backpack.Serial, True)
    if bandage is None:
        Player.HeadMessage(33, "Out of bandages!")
        Misc.Pause(5000)
        continue
    pet = pets[0]
    Journal.Clear()
    Items.UseItem(bandage)
    if Target.WaitForTarget(2000, True):
        Target.TargetExecute(pet)
        Journal.WaitJournal("You finish applying", 12000)
        Misc.Pause(300)
    else:
        Misc.Pause(1000)
