using Server.Mobiles;

namespace Server.Custom.Creatures;

/// <summary>
/// Shard custom: cats, dogs and chickens come in a spread of real coat colours (the stock animal hues are all near
/// the same brown). Hue 0 keeps the model's own painted colours. Existing wild ones get re-rolled at start.
/// </summary>
public static class PetCoats
{
    // Checked against hues.mul shades: black, charcoal, grey, white, cream, ginger, brown, tan, red-brown.
    private static readonly int[] _cat =
    {
        0, 0, 0, 1109, 1175, 948, 946, 1102, 1153, 46, 44, 1502, 1502, 1117, 1850, 1810
    };

    private static readonly int[] _dog =
    {
        0, 0, 0, 1109, 1175, 948, 946, 1153, 46, 50, 1850, 1810, 1854, 1845, 1117, 1141
    };

    // White, black, grey, cream, ginger, red-brown, browns (hue 0: the model's own colours).
    private static readonly int[] _chicken =
    {
        0, 0, 0, 1153, 1153, 1109, 1175, 946, 1502, 46, 44, 1850, 1810
    };

    public static int ChickenHue() => _chicken[Utility.Random(_chicken.Length)];

    public static int CatHue() => _cat[Utility.Random(_cat.Length)];

    public static int DogHue() => _dog[Utility.Random(_dog.Length)];

    public static void Initialize()
    {
        var n = 0;
        foreach (var m in World.Mobiles.Values)
        {
            // Wild ones with the stock animal hues (2301-2318) or none (the model swap cleared it); never a tamed pet.
            if (m is BaseCreature { Controlled: false } bc && (bc.Hue is >= 2301 and <= 2318 || bc.Hue == 0))
            {
                if (bc is Cat)
                {
                    bc.Hue = CatHue();
                    n++;
                }
                else if (bc is Dog)
                {
                    bc.Hue = DogHue();
                    n++;
                }
                else if (bc is Chicken)
                {
                    bc.Hue = ChickenHue();
                    n++;
                }
            }
        }

        if (n > 0)
        {
            Logger.Information("Pet coats: {Count} cats, dogs and chickens recoloured", n);
        }
    }

    private static readonly Server.Logging.ILogger Logger = Server.Logging.LogFactory.GetLogger(typeof(PetCoats));
}
