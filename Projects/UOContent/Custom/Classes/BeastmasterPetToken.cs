using System;
using System.Collections.Generic;
using ModernUO.Serialization;
using Server.Gumps;
using Server.Mobiles;
using Server.Network;

namespace Server.Custom.Classes;

/// <summary>
/// Shard custom: every Beastmaster starts with one. Double-click to pick any creature that needs less than 50 Taming;
/// it arrives already tamed and following you, and the token is used up.
/// </summary>
[SerializationGenerator(0, false)]
public partial class BeastmasterPetToken : Item
{
    public const double MaxTaming = 50.0;
    private const string GivenFlag = "pettoken:given";

    [Constructible]
    public BeastmasterPetToken() : base(0x14F0)
    {
        Hue = 0x1BB;
        LootType = LootType.Blessed;
    }

    public override string DefaultName => "a beast-bond token";

    public override void OnDoubleClick(Mobile from)
    {
        if (from is not PlayerMobile pm || !IsChildOf(pm.Backpack))
        {
            from.SendMessage("The token must be in your backpack.");
            return;
        }

        pm.SendGump(new PetTokenGump(pm, this, 0));
    }

    /// <summary>Gives a Beastmaster their token once (on choosing the class, or at login for older characters).</summary>
    public static void GiveOnce(PlayerMobile pm)
    {
        if (ShardData.HasFlag(pm, GivenFlag) || ShardClasses.GetClass(pm) != Talismans.TalismanKind.Beastmaster)
        {
            return;
        }

        ShardData.SetFlag(pm, GivenFlag);
        pm.AddToBackpack(new BeastmasterPetToken());
        pm.SendMessage(0x1BB, "A beast-bond token is in your backpack: use it to choose your first companion beast.");
    }

    // ------------------------------------------------------------------ the creatures on offer

    public record Choice(Type Type, string Name, double Taming, int Slots);

    private static List<Choice> _choices;

    /// <summary>Every tameable creature under 50 Taming, read from the creatures themselves once (built on first use).</summary>
    public static List<Choice> Choices
    {
        get
        {
            if (_choices != null)
            {
                return _choices;
            }

            var list = new List<Choice>();
            var seen = new HashSet<string>();
            foreach (var type in typeof(BaseCreature).Assembly.GetTypes())
            {
                if (type.IsAbstract || !typeof(BaseCreature).IsAssignableFrom(type) || type.GetConstructor(Type.EmptyTypes) == null ||
                    type.GetCustomAttributes(typeof(ConstructibleAttribute), false).Length == 0 &&
                    type.GetConstructor(Type.EmptyTypes)?.GetCustomAttributes(typeof(ConstructibleAttribute), false).Length == 0)
                {
                    continue;
                }

                BaseCreature c = null;
                try
                {
                    c = Activator.CreateInstance(type) as BaseCreature;
                    if (c is { Tamable: true } && c.MinTameSkill < MaxTaming && c.ControlSlots <= 5 && !string.IsNullOrEmpty(c.Name) &&
                        seen.Add(c.Name))
                    {
                        list.Add(new Choice(type, c.Name, Math.Max(0, c.MinTameSkill), c.ControlSlots));
                    }
                }
                catch
                {
                    // a creature that can't be made on its own: not on offer
                }
                finally
                {
                    c?.Delete();
                }
            }

            list.Sort((a, b) => a.Taming != b.Taming ? a.Taming.CompareTo(b.Taming) : string.CompareOrdinal(a.Name, b.Name));
            return _choices = list;
        }
    }
}

public class PetTokenGump : DynamicGump
{
    private const int PerPage = 20;
    private readonly PlayerMobile _pm;
    private readonly BeastmasterPetToken _token;
    private readonly int _page;

    public override bool Singleton => true;

    public PetTokenGump(PlayerMobile pm, BeastmasterPetToken token, int page) : base(80, 60)
    {
        _pm = pm;
        _token = token;
        _page = page;
    }

    protected override void BuildLayout(ref DynamicGumpBuilder b)
    {
        var all = BeastmasterPetToken.Choices;
        var pages = Math.Max(1, (all.Count + PerPage - 1) / PerPage);
        b.AddPage();
        b.AddBackground(0, 0, 460, 120 + PerPage / 2 * 26, 9270);
        b.AddAlphaRegion(10, 10, 440, 100 + PerPage / 2 * 26);
        b.AddHtml(20, 20, 420, 26, "<BASEFONT COLOR=#FFD700><CENTER><BIG><B>Choose Your Beast</B></BIG></CENTER></BASEFONT>");
        b.AddHtml(20, 46, 420, 20,
            $"<BASEFONT COLOR=#AAAAAA><CENTER>Any creature under {BeastmasterPetToken.MaxTaming:0} Taming. Page {_page + 1} of {pages}.</CENTER></BASEFONT>");

        for (var i = 0; i < PerPage && _page * PerPage + i < all.Count; i++)
        {
            var c = all[_page * PerPage + i];
            var x = 25 + i % 2 * 215;
            var y = 72 + i / 2 * 26;
            b.AddButton(x, y, 4005, 4007, 100 + _page * PerPage + i);
            b.AddHtml(x + 35, y + 2, 175, 20, $"<BASEFONT COLOR=#FFFFFF>{c.Name}</BASEFONT> <BASEFONT COLOR=#888888>{c.Taming:0}</BASEFONT>");
        }

        var by = 80 + PerPage / 2 * 26;
        if (_page > 0)
        {
            b.AddButton(25, by, 4014, 4016, 1);
            b.AddHtml(60, by + 2, 80, 20, "<BASEFONT COLOR=#FFFFFF>Back</BASEFONT>");
        }

        if (_page < pages - 1)
        {
            b.AddButton(400, by, 4005, 4007, 2);
            b.AddHtml(340, by + 2, 60, 20, "<BASEFONT COLOR=#FFFFFF>More</BASEFONT>");
        }
    }

    public override void OnResponse(NetState state, in RelayInfo info)
    {
        if (_token.Deleted || !_token.IsChildOf(_pm.Backpack) || !_pm.Alive)
        {
            return;
        }

        var id = info.ButtonID;
        if (id == 1 || id == 2)
        {
            _pm.SendGump(new PetTokenGump(_pm, _token, _page + (id == 2 ? 1 : -1)));
            return;
        }

        var all = BeastmasterPetToken.Choices;
        if (id < 100 || id - 100 >= all.Count)
        {
            return;
        }

        var choice = all[id - 100];
        if (_pm.Followers + choice.Slots > _pm.FollowersMax)
        {
            _pm.SendMessage(0x22, "You have too many followers to bond with another creature.");
            return;
        }

        if (Activator.CreateInstance(choice.Type) is not BaseCreature pet)
        {
            return;
        }

        pet.SetControlMaster(_pm);
        pet.ControlTarget = _pm;
        pet.ControlOrder = OrderType.Follow;
        pet.MoveToWorld(_pm.Location, _pm.Map);
        pet.FixedParticles(0x373A, 10, 15, 5018, 0x1BB, 0, EffectLayer.Waist);
        _pm.SendMessage(0x1BB, $"{pet.Name} answers your bond and follows you.");
        _token.Delete();
    }
}
