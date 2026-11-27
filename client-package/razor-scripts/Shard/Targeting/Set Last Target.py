# Set Last Target (one press)
# Click someone to make them your last target (for spells, wands and potions scripts).
serial = Target.PromptTarget("Click your new target", 68)
if serial and serial > 0:
    mobile = Mobiles.FindBySerial(serial)
    if mobile is not None:
        Target.SetLast(mobile)
        Mobiles.Message(mobile, 33, "*target*")
    else:
        Target.SetLast(serial, False)
