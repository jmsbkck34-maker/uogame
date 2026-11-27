# Shard Quick Info (one shot)
# Shows your boosts, open rifts and murder penalty in one go. Good on a hotkey.
for command in ("[boosts", "[rifts", "[statloss"):
    Player.ChatSay(0, command)
    Misc.Pause(600)
