using System;
using Server.Gumps;
using Server.Items;
using Server.Mobiles;
using Server.Network;
using Server.Targeting;

namespace Server.Custom.Misc;

/// <summary>
/// Shard custom: player mail. [mail opens a form for the recipient's character name and a
/// short note, then you target an item in your backpack. The item is delivered to the
/// recipient's bank box, for a small fee, and they are told when they are online or next log in.
/// </summary>
public static class ShardMail
{
    public static int Fee => ServerConfiguration.GetSetting("shard.mail.fee", 100);

    public static void Initialize()
    {
        CommandSystem.Register("Mail", AccessLevel.Player, e =>
        {
            if (e.Mobile is PlayerMobile pm)
            {
                pm.SendGump(new MailGump());
            }
        });
    }

    public static PlayerMobile FindPlayer(string name)
    {
        foreach (var m in World.Mobiles.Values)
        {
            if (m is PlayerMobile pm && !pm.Deleted && pm.Name?.Equals(name, StringComparison.OrdinalIgnoreCase) == true)
            {
                return pm;
            }
        }

        return null;
    }

    public static void Send(PlayerMobile from, PlayerMobile to, Item item, string note)
    {
        if (to.BankBox == null)
        {
            from.SendMessage("That player cannot receive mail.");
            return;
        }

        if (!Banker.Withdraw(from, Fee))
        {
            from.SendMessage($"Postage costs {Fee:N0} gold from your bank.");
            return;
        }

        to.BankBox.DropItem(item);
        from.SendMessage(0x3F, $"Your package is on its way to {to.Name}'s bank box.");

        var message = $"Mail from {from.Name}: a package has arrived in your bank box." +
                      (string.IsNullOrWhiteSpace(note) ? "" : $" Note: \"{note}\"");

        if (to.NetState != null)
        {
            to.SendMessage(0x35, message);
        }
        else
        {
            ShardData.SetFlag(to, $"mail:{Core.Now.Ticks}:{message}");
        }
    }

    [ModernUO.CodeGeneratedEvents.OnEvent(nameof(PlayerMobile.PlayerLoginEvent))]
    public static void OnLogin(PlayerMobile pm)
    {
        foreach (var message in ShardData.TakeFlagsWithPrefix(pm, "mail:"))
        {
            var text = message.Split(':', 3);
            pm.SendMessage(0x35, text.Length == 3 ? text[2] : message);
        }
    }
}

public class MailGump : DynamicGump
{
    public MailGump() : base(150, 150)
    {
    }

    protected override void BuildLayout(ref DynamicGumpBuilder builder)
    {
        builder.AddPage();
        builder.AddBackground(0, 0, 340, 200, 9270);
        builder.AddAlphaRegion(10, 10, 320, 180);
        builder.AddHtml(20, 18, 300, 20, "<BASEFONT COLOR=#FFD700><CENTER><BIG>Send Mail</BIG></CENTER></BASEFONT>");

        builder.AddHtml(20, 50, 100, 20, "<BASEFONT COLOR=#FFFFFF>To (name):</BASEFONT>");
        builder.AddImageTiled(110, 50, 210, 20, 0xBBC);
        builder.AddTextEntry(112, 50, 206, 20, 0, 1, "");

        builder.AddHtml(20, 80, 100, 20, "<BASEFONT COLOR=#FFFFFF>Note:</BASEFONT>");
        builder.AddImageTiled(110, 80, 210, 20, 0xBBC);
        builder.AddTextEntry(112, 80, 206, 20, 0, 2, "");

        builder.AddHtml(20, 110, 300, 40, $"<BASEFONT COLOR=#AAAAAA>Then target the item to send. Postage: {ShardMail.Fee:N0} gold from your bank.</BASEFONT>");

        builder.AddButton(30, 160, 4005, 4007, 1);
        builder.AddHtml(65, 162, 100, 20, "<BASEFONT COLOR=#FFFFFF>Choose item</BASEFONT>");
        builder.AddButton(200, 160, 4017, 4019, 0);
        builder.AddHtml(235, 162, 80, 20, "<BASEFONT COLOR=#FFFFFF>Cancel</BASEFONT>");
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (info.ButtonID != 1 || state.Mobile is not PlayerMobile from)
        {
            return;
        }

        var name = info.GetTextEntry(1)?.Trim();
        var note = info.GetTextEntry(2)?.Trim() ?? "";
        if (note.Length > 120)
        {
            note = note[..120];
        }

        var to = string.IsNullOrEmpty(name) ? null : ShardMail.FindPlayer(name);
        if (to == null)
        {
            from.SendMessage("No character by that name was found.");
            return;
        }

        if (to == from)
        {
            from.SendMessage("You cannot mail yourself.");
            return;
        }

        from.SendMessage($"Target the item to send to {to.Name}.");
        from.Target = new MailTarget(to, note);
    }

    private class MailTarget : Target
    {
        private readonly PlayerMobile _to;
        private readonly string _note;

        public MailTarget(PlayerMobile to, string note) : base(-1, false, TargetFlags.None)
        {
            _to = to;
            _note = note;
        }

        protected override void OnTarget(Mobile from, object targeted)
        {
            if (from is not PlayerMobile pm)
            {
                return;
            }

            if (targeted is not Item item || !item.IsChildOf(from.Backpack) || !item.Movable ||
                item.LootType == LootType.Newbied || item is Container { Items.Count: > 0 })
            {
                from.SendMessage("You can only mail a movable item (or empty container) from your backpack.");
                return;
            }

            ShardMail.Send(pm, _to, item, _note);
        }
    }
}
