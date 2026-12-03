using ModernUO.Serialization;
using Server.Targeting;

namespace Server.Custom.Talismans;

/// <summary>
/// Shard custom: a sigil stone. Double-click it and target your talisman of the matching kind
/// to add the sigil (or raise its level cap). The stone is used up.
/// </summary>
[SerializationGenerator(0, false)]
public partial class SigilStone : Item
{
    [SerializableField(0)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private SigilKind _sigil;

    [SerializableField(1)]
    [SerializedCommandProperty(AccessLevel.GameMaster)]
    private SigilQuality _quality;

    [Constructible(AccessLevel.GameMaster)]
    public SigilStone(SigilKind sigil = SigilKind.Flurry, SigilQuality quality = SigilQuality.Faint) : base(0x1F1C)
    {
        _sigil = sigil;
        _quality = quality;
        Hue = TalismanDefs.QualityHue(quality);
        Weight = 0.1;
    }

    public SigilInfo Info => TalismanDefs.Get(_sigil);

    public override string DefaultName =>
        $"a {TalismanDefs.QualityName(_quality)} sigil of {Info.Name} ({TalismanDefs.Get(Info.Talisman).Name})";

    public static SigilStone CreateRandom(SigilQuality quality, TalismanKind? prefer = null)
    {
        SigilKind kind;
        if (prefer != null && Utility.Random(100) < 60)
        {
            var options = new System.Collections.Generic.List<SigilKind>();
            foreach (var s in TalismanDefs.Sigils)
            {
                if (s.Talisman == prefer.Value && s.Kind != SigilKind.BearForm) // every Shapeshifter starts with it
                {
                    options.Add(s.Kind);
                }
            }

            kind = options.RandomElement();
        }
        else
        {
            do
            {
                kind = TalismanDefs.Sigils.RandomElement().Kind;
            }
            while (!Server.Custom.Classes.ShardClasses.IsSelectable(TalismanDefs.Get(kind).Talisman) || kind == SigilKind.BearForm);
        }

        return new SigilStone(kind, quality);
    }

    public override void OnSingleClick(Mobile from)
    {
        LabelTo(from, DefaultName);
    }

    public override void GetProperties(IPropertyList list)
    {
        base.GetProperties(list);
        list.Add(Info.Description);
    }

    public override void OnDoubleClick(Mobile from)
    {
        if (!IsChildOf(from.Backpack))
        {
            from.SendLocalizedMessage(1042001); // That must be in your pack for you to use it.
            return;
        }

        from.SendMessage(0x8A5, $"{Info.Name}: {Info.Description}");
        from.SendMessage("Target the talisman to apply this sigil to.");
        from.Target = new ApplyTarget(this);
    }

    private class ApplyTarget : Target
    {
        private readonly SigilStone _stone;

        public ApplyTarget(SigilStone stone) : base(2, false, TargetFlags.None) => _stone = stone;

        protected override void OnTarget(Mobile from, object targeted)
        {
            if (_stone.Deleted || !_stone.IsChildOf(from.Backpack))
            {
                return;
            }

            // Targeting a codex picks the talisman in it that this sigil belongs to.
            if (targeted is TalismanCodex codex && codex.IsOwnedBy(from))
            {
                var kind = TalismanDefs.Get(_stone.Sigil).Talisman;
                targeted = codex.Active is { } a && a.Kind == kind
                    ? a
                    : codex.FindKind(kind);
                if (targeted == null)
                {
                    from.SendMessage($"Your codex holds no {TalismanDefs.Get(kind).Name} for that sigil.");
                    return;
                }
            }

            if (targeted is not AscendantTalisman talisman || !talisman.IsOwnedBy(from))
            {
                from.SendMessage("Target one of your own talismans (worn or in your backpack).");
                return;
            }

            var error = talisman.ApplySigil(_stone.Sigil, _stone.Quality);
            if (error != null)
            {
                from.SendMessage(0x22, error);
                return;
            }

            var state = talisman.FindSigil(_stone.Sigil);
            from.SendMessage(0x8A5,
                $"The sigil sinks into your talisman. {state.Info.Name}: level {state.Level} of {TalismanDefs.MaxSigilLevel}" +
                (state.Active ? ". It grows stronger each time it triggers." : " (inactive: turn it on in the talisman's window)."));
            from.PlaySound(0x1F5);
            _stone.Delete();
        }
    }
}
