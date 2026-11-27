# Toggle Weapon (one press)
# Puts your weapon away (to cast spells) or takes your last weapon back out.
# Shields stay where they are.
SHIELDS = set(range(0x1B72, 0x1B7C)) | set(range(0x1BC3, 0x1BC6))

one_hand = Player.GetItemOnLayer("RightHand")
two_hand = Player.GetItemOnLayer("LeftHand")

if one_hand is not None:
    Player.UnEquipItemByLayer("RightHand", True)
    Player.HeadMessage(68, "Weapon away")
elif two_hand is not None and two_hand.ItemID not in SHIELDS:
    Player.UnEquipItemByLayer("LeftHand", True)
    Player.HeadMessage(68, "Weapon away")
else:
    Player.EquipLastWeapon()
    Player.HeadMessage(68, "Weapon out")
