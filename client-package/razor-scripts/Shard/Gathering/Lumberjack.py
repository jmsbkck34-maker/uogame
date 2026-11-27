# Lumberjack (loop)
# Chops every tree within 2 tiles of you until the wood runs out, then tells you to move.
# Hold or carry an axe (hatchet, axe, battle axe...). Logs go to your backpack; it stops
# when you are too heavy.
#
# Settings:
REACH = 2
AXES = (0x0F43, 0x0F44, 0x0F45, 0x0F46, 0x0F47, 0x0F48, 0x0F49, 0x0F4A, 0x0F4B, 0x0F4C,
        0x13FA, 0x13FB, 0x13AF, 0x13B0, 0x1442, 0x1443)
TREES = set([
    0x0CCA, 0x0CCB, 0x0CCC, 0x0CCD, 0x0CCE, 0x0CCF, 0x0CD0, 0x0CD1, 0x0CD2, 0x0CD3,
    0x0CD4, 0x0CD5, 0x0CD6, 0x0CD7, 0x0CD8, 0x0CD9, 0x0CDA, 0x0CDB, 0x0CDC, 0x0CDD,
    0x0CDE, 0x0CDF, 0x0CE0, 0x0CE1, 0x0CE2, 0x0CE3, 0x0CE4, 0x0CE5, 0x0CE6, 0x0CE7,
    0x0CE8, 0x0CF8, 0x0CF9, 0x0CFA, 0x0CFB, 0x0CFC, 0x0CFD, 0x0CFE, 0x0CFF, 0x0D00,
    0x0D01, 0x0D02, 0x0D03, 0x0D41, 0x0D42, 0x0D43, 0x0D44, 0x0D45, 0x0D46, 0x0D47,
    0x0D48, 0x0D49, 0x0D4A, 0x0D4B, 0x0D4C, 0x0D4D, 0x0D4E, 0x0D4F, 0x0D50, 0x0D51,
    0x0D52, 0x0D53, 0x0D57, 0x0D58, 0x0D59, 0x0D5A, 0x0D5B, 0x0D5C, 0x0D5D, 0x0D5E,
    0x0D5F, 0x0D60, 0x0D61, 0x0D62, 0x0D63, 0x0D64, 0x0D65, 0x0D66, 0x0D67, 0x0D68,
    0x0D69, 0x0D6E, 0x0D6F, 0x0D70, 0x0D71, 0x0D72, 0x0D73, 0x0D74, 0x0D75, 0x0D76,
    0x0D77, 0x0D78, 0x0D79, 0x0D7A, 0x0D7B, 0x0D7C, 0x0D7D, 0x0D7E, 0x0D7F, 0x0D84,
    0x0D85, 0x0D86, 0x0D87, 0x0D88, 0x0D89, 0x0D8A, 0x0D8B, 0x0D8C, 0x0D8D, 0x0D8E,
    0x0D8F, 0x0D90, 0x0D95, 0x0D96, 0x0D97, 0x0D99, 0x0D9A, 0x0D9B, 0x0D9D, 0x0D9E,
    0x0D9F, 0x0DA1, 0x0DA2, 0x0DA3, 0x0DA5, 0x0DA6, 0x0DA7, 0x0DA9, 0x0DAA, 0x0DAB,
    0x12B5, 0x12B6, 0x12B7, 0x12B8, 0x12B9, 0x12BA, 0x12BB, 0x12BC, 0x12BD, 0x12BE,
    0x12BF, 0x12C0, 0x12C1, 0x12C2, 0x12C3, 0x12C4, 0x12C5, 0x12C6, 0x12C7,
])

def find_spots(land_ids, static_ids, reach):
    """Every tile within reach whose land or static graphic is harvestable, nearest first."""
    spots = []
    px, py = Player.Position.X, Player.Position.Y
    for dx in range(-reach, reach + 1):
        for dy in range(-reach, reach + 1):
            x, y = px + dx, py + dy
            for tile in Statics.GetStaticsTileInfo(x, y, Player.Map) or []:
                if tile.StaticID in static_ids:
                    spots.append((max(abs(dx), abs(dy)), x, y, tile.StaticZ, tile.StaticID))
            if land_ids:
                land = Statics.GetLandID(x, y, Player.Map)
                if land in land_ids:
                    spots.append((max(abs(dx), abs(dy)), x, y, Statics.GetLandZ(x, y, Player.Map), 0))
    spots.sort()
    return spots

def axe():
    for layer in ("LeftHand", "RightHand"):
        item = Player.GetItemOnLayer(layer)
        if item is not None and item.ItemID in AXES:
            return item
    for item_id in AXES:
        found = Items.FindByID(item_id, -1, Player.Backpack.Serial, True)
        if found is not None:
            Player.EquipItem(found)
            Misc.Pause(800)
            return found
    return None

Misc.SendMessage("Lumberjack: running.", 68)
done = set()
while True:
    if Player.IsGhost:
        break
    if Player.Weight >= Player.MaxWeight - 10:
        Player.HeadMessage(33, "Too heavy! Stopping.")
        break
    tool = axe()
    if tool is None:
        Player.HeadMessage(33, "No axe!")
        break
    spots = [s for s in find_spots(None, TREES, REACH) if (s[1], s[2]) not in done]
    if not spots:
        Player.HeadMessage(90, "No more wood here - move to new trees.")
        Misc.Pause(5000)
        done = set()
        continue
    _, x, y, z, graphic = spots[0]
    Journal.Clear()
    Items.UseItem(tool)
    if Target.WaitForTarget(2000, True):
        Target.TargetExecute(x, y, z, graphic)
        Misc.Pause(2500)
        if Journal.Search("not enough wood") or Journal.Search("too far away") or Journal.Search("can't use an axe"):
            done.add((x, y))
