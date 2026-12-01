using System;
using System.Collections.Generic;
using Server.Mobiles;

namespace Server.Custom.Pets;

/// <summary>
/// Flavour: when all is calm, a companion now and then runs off to play with a small animal nearby
/// (cats: rats, birds, rabbits, squirrels, frogs; dogs: chickens, rabbits, squirrels, rats, sheep, stray cats;
/// chickens: frogs, rats, birds, rabbits, squirrels).
/// It runs over, plays (nobody gets hurt: the critter scampers off), then trots back to you.
/// Cats also hiss at other cats, dogs bark at other dogs, and chickens squawk at other chickens, when they meet.
/// </summary>
public static class CompanionPlay
{
    private const int RollEveryMs = 6000;     // a chance every 6 seconds...
    private const double Chance = 0.08;       // ...of 8% (about once every minute or two when there's something around)
    private const int CooldownMs = 90000;     // then at least a minute and a half before the next
    private const int ChaseMaxMs = 9000;      // gives up after 9 seconds
    private const int LookRange = 8;

    private sealed class Play
    {
        public Mobile Target;
        public long Until;
    }

    private static readonly Dictionary<BaseCreature, Play> _playing = new();
    private static readonly Dictionary<BaseCreature, long> _next = new();
    private static readonly Dictionary<BaseCreature, long> _nextRival = new();
    private const int RivalRange = 5;
    private const int RivalCooldownMs = 45000;

    private static readonly Type[] CatPrey =
        { typeof(Rat), typeof(SewerRat), typeof(Bird), typeof(Rabbit), typeof(JackRabbit), typeof(Squirrel), typeof(BullFrog), typeof(Ferret) };

    private static readonly Type[] DogPrey =
    {
        typeof(Chicken), typeof(Rabbit), typeof(JackRabbit), typeof(Squirrel), typeof(Rat), typeof(SewerRat), typeof(Sheep),
        typeof(Goat), typeof(Pig), typeof(Cat)
    };

    private static readonly Type[] ChickenPrey =
        { typeof(BullFrog), typeof(Rat), typeof(SewerRat), typeof(Bird), typeof(Rabbit), typeof(Squirrel) };

    public static bool IsPlaying(BaseCreature c) => _playing.ContainsKey(c);

    /// <summary>Called from the companion's AI tick. True while it is off playing (the tick is spent).</summary>
    public static bool Tick(BaseCreature c, Mobile owner, long now, Func<Direction, bool, bool> step)
    {
        if (_playing.TryGetValue(c, out var p))
        {
            var t = p.Target;
            if (!Calm(c, owner) || now >= p.Until || t == null || t.Deleted || !t.Alive || t.Map != c.Map || !c.InRange(t, 14))
            {
                Stop(c, now);
                return false;
            }

            if (c.InRange(t, 1))
            {
                PlayWith(c, t);
                Stop(c, now);
                Timer.DelayCall(TimeSpan.FromSeconds(2.5), () =>
                {
                    if (!c.Deleted && c.Map != Map.Internal && !c.IsDeadPet && c.Combatant == null)
                    {
                        c.PublicOverheadMessage(MessageType.Emote, 0x3B2, false,
                            Utility.RandomList($"*{c.Name} trots back, very pleased with itself*",
                                $"*{c.Name} comes back to you, head held high*",
                                $"*{c.Name} returns, looking innocent*"));
                    }
                });
                return false;
            }

            step(c.GetDirectionTo(t), true);
            return true;
        }

        if (now < _next.GetValueOrDefault(c))
        {
            return false;
        }

        _next[c] = now + RollEveryMs;
        if (!Calm(c, owner) || !c.InRange(owner, 6))
        {
            return false;
        }

        // Another cat (for a cat) or dog (for a dog) close by: a hiss or a bark, often.
        if (now >= _nextRival.GetValueOrDefault(c) && FindRival(c) is { } rival && Utility.RandomDouble() < 0.4)
        {
            _nextRival[c] = now + RivalCooldownMs;
            Confront(c, rival);
            return false;
        }

        if (Utility.RandomDouble() >= Chance)
        {
            return false;
        }

        var target = FindPrey(c);
        if (target == null)
        {
            return false;
        }

        _playing[c] = new Play { Target = target, Until = now + ChaseMaxMs };
        var what = Short(target);
        c.PublicOverheadMessage(MessageType.Emote, 0x3B2, false, c switch
        {
            Dog => Utility.RandomList($"*{c.Name} runs to play with {what}*", $"*{c.Name} bounds after {what}, barking happily!*",
                $"*{c.Name} spots {what} and is off like a shot!*"),
            Chicken => Utility.RandomList($"*{c.Name} flaps off after {what}*", $"*{c.Name} charges {what}, wings out!*",
                $"*{c.Name} spots {what} and runs at it, clucking*"),
            _ => Utility.RandomList($"*{c.Name} runs to play with {what}*", $"*{c.Name}'s tail twitches... it stalks {what}*",
                $"*{c.Name} spots {what} and gives chase!*")
        });
        return true;
    }

    // Following you, nothing fighting, you not at war.
    private static bool Calm(BaseCreature c, Mobile owner) =>
        c.ControlOrder == OrderType.Follow && c.ControlTarget == owner && c.Combatant == null && !c.Warmode &&
        owner.Combatant == null && !owner.Warmode && owner.Alive && owner.Map == c.Map && c.InRange(owner, 14) &&
        !CompanionMovement.IsFleeing(c) && c.Hits >= c.HitsMax / 2;

    private static Mobile FindPrey(BaseCreature c)
    {
        var types = c switch { Cat => CatPrey, Chicken => ChickenPrey, _ => DogPrey };
        Mobile best = null;
        var bestDist = int.MaxValue;
        foreach (var m in c.GetMobilesInRange(LookRange))
        {
            if (m is not BaseCreature bc || bc == c || bc.Controlled || bc.Summoned || !bc.Alive || bc.Blessed ||
                Array.IndexOf(types, bc.GetType()) < 0 || !c.InLOS(bc))
            {
                continue;
            }

            var d = (int)c.GetDistanceToSqrt(bc);
            if (d < bestDist)
            {
                best = bc;
                bestDist = d;
            }
        }

        return best;
    }

    private static BaseCreature FindRival(BaseCreature c)
    {
        foreach (var m in c.GetMobilesInRange(RivalRange))
        {
            if (m is BaseCreature bc && bc != c && bc.Alive && !bc.IsDeadPet && bc.GetType() == c.GetType() &&
                bc.ControlMaster != c.ControlMaster && c.InLOS(bc))
            {
                return bc;
            }
        }

        return null;
    }

    private static void Confront(BaseCreature c, BaseCreature rival)
    {
        var what = Short(rival);
        c.Direction = c.GetDirectionTo(rival);
        c.PlaySound(c.GetAngerSound());
        c.PublicOverheadMessage(MessageType.Emote, 0x3B2, false, c switch
        {
            Cat => Utility.RandomList($"*{c.Name} hisses at {what}*", $"*{c.Name} arches its back and hisses at {what}*",
                $"*{c.Name} flattens its ears at {what}*"),
            Chicken => Utility.RandomList($"*{c.Name} squawks at {what}*", $"*{c.Name} fluffs up and squawks at {what}*",
                $"*{c.Name} lowers its head and glares at {what}*"),
            _ => Utility.RandomList($"*{c.Name} barks at {what}*", $"*{c.Name} growls and barks at {what}*",
                $"*{c.Name} stiffens and barks at {what}*")
        });

        // Half the time the other one answers back.
        if (Utility.RandomBool())
        {
            Timer.DelayCall(TimeSpan.FromSeconds(1.2), () =>
            {
                if (rival.Deleted || !rival.Alive || c.Deleted || rival.Map != c.Map)
                {
                    return;
                }

                rival.Direction = rival.GetDirectionTo(c);
                rival.PlaySound(rival.GetAngerSound());
                rival.PublicOverheadMessage(MessageType.Emote, 0x3B2, false, rival switch
                {
                    Cat => Utility.RandomList("*hisses back*", "*spits and puffs up its tail*"),
                    Chicken => Utility.RandomList("*squawks back*", "*flaps its wings and squawks back*"),
                    _ => Utility.RandomList("*barks back*", "*barks back even louder*")
                });
            });
        }
    }

    private static void PlayWith(BaseCreature c, Mobile t)
    {
        var what = Short(t);
        c.Direction = c.GetDirectionTo(t);
        c.PublicOverheadMessage(MessageType.Emote, 0x3B2, false, c switch
        {
            Dog => Utility.RandomList($"*sniffs {what} excitedly*", $"*barks at {what}, tail wagging*", $"*play-bows at {what}*"),
            Chicken => Utility.RandomList($"*pecks at {what}*", $"*chases {what} in a circle, clucking*", $"*flaps at {what}*"),
            _ => Utility.RandomList($"*bats at {what}*", $"*pounces on {what}... and lets it go*", $"*chatters at {what}*")
        });

        t.PublicOverheadMessage(MessageType.Emote, 0x3B2, false, t switch
        {
            Chicken => "*flaps away, clucking*",
            Rat or SewerRat => "*squeaks and scurries away*",
            Bird => "*flutters off*",
            BullFrog => "*croaks and hops away*",
            Sheep or Goat => "*bleats indignantly*",
            Pig => "*oinks and trots off*",
            Cat => "*hisses and bolts*",
            _ => "*scampers away*"
        });

        // The critter runs off a few steps.
        var away = c.GetDirectionTo(t) & Direction.Mask;
        for (var i = 0; i < 3; i++)
        {
            Timer.DelayCall(TimeSpan.FromMilliseconds(250 + 300 * i), () =>
            {
                if (!t.Deleted && t.Alive)
                {
                    t.Move(away | Direction.Running);
                }
            });
        }
    }

    private static void Stop(BaseCreature c, long now)
    {
        _playing.Remove(c);
        _next[c] = now + CooldownMs;
    }

    // "a rat" -> "a rat"; names like "Whiskers" stay as they are.
    private static string Short(Mobile m) => string.IsNullOrEmpty(m.Name) ? "something" : m.Name;
}
