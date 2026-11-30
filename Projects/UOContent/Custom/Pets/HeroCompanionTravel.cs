using System;
using Server.Items;
using Server.Mobiles;
using Server.Spells.Fourth;
using Server.Spells.Seventh;
using Server.Spells.Sixth;
using Server.Targeting;

namespace Server.Custom.Pets;

public partial class HeroCompanion
{
    private long _nextTravelSpell;

    private static void OnTravelSpeech(SpeechEventArgs e)
    {
        if (e.Blocked || e.Handled || e.Mobile is not PlayerMobile owner ||
            Of(owner) is not { _role: HeroRole.Healer or HeroRole.Mage } hero)
        {
            return;
        }

        var text = e.Speech.Trim();
        var mark = text.Equals("mark this", StringComparison.OrdinalIgnoreCase);
        var recall = text.Equals("recall to", StringComparison.OrdinalIgnoreCase) ||
                     text.StartsWith("recall to ", StringComparison.OrdinalIgnoreCase);
        var gate = text.Equals("gate to", StringComparison.OrdinalIgnoreCase) ||
                   text.StartsWith("gate to ", StringComparison.OrdinalIgnoreCase);
        if (!mark && !recall && !gate)
        {
            return;
        }

        e.Handled = true;
        if (!hero.CanAssistTravel(owner))
        {
            owner.SendMessage("Your healer or mage companion needs to be alive and nearby.");
            return;
        }

        if (mark)
        {
            var location = owner.Location;
            var map = owner.Map;
            hero.Say("Which rune should I mark? Target one in your backpack.");
            owner.BeginTarget(-1, false, TargetFlags.None, (_, target) =>
            {
                if (owner.Location != location || owner.Map != map)
                {
                    owner.SendMessage("You moved. Say 'mark this' again at the new spot.");
                }
                else if (target is not RecallRune rune || owner.Backpack == null || !rune.IsChildOf(owner.Backpack))
                {
                    owner.SendMessage("Target a rune in your own backpack.");
                }
                else
                {
                    new AssistedMark(owner, hero).Target(rune);
                }
            });
            return;
        }

        var destination = text[(recall ? 9 : 7)..].Trim();
        if (destination.Length == 0)
        {
            hero.Say("Tell me the rune's name, as written in your runebook.");
            return;
        }

        RunebookEntry entry = null;
        if (owner.Backpack != null)
        {
            foreach (var book in owner.Backpack.FindItemsByType<Runebook>())
            {
                foreach (var candidate in book.Entries)
                {
                    if (!string.Equals(candidate.Description?.Trim(), destination, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (entry != null && (entry.Location != candidate.Location || entry.Map != candidate.Map))
                    {
                        hero.Say("More than one place has that name. Give the runes distinct names first.");
                        return;
                    }

                    entry = candidate;
                }
            }
        }

        if (entry == null)
        {
            hero.Say("I couldn't find that name in the runebooks you're carrying.");
        }
        else if (recall)
        {
            new AssistedRecall(owner, hero).Effect(entry.Location, entry.Map, true);
        }
        else
        {
            new AssistedGate(owner, hero).Effect(entry.Location, entry.Map, true);
        }
    }

    private bool CanAssistTravel(PlayerMobile owner) =>
        !Deleted && Alive && !IsDeadPet && owner.Alive && _owner == owner &&
        Controlled && ControlMaster == owner && Map != null && Map != Map.Internal &&
        Map == owner.Map && owner.InRange(Location, 8) && owner.InLOS(this);

    // The owner is the travel subject. The existing spell validates that player's
    // source and destination before this callback charges the companion's mana.
    private bool PayForTravelSpell(PlayerMobile owner, int mana, string words)
    {
        if (!CanAssistTravel(owner))
        {
            owner.SendMessage("Your healer or mage companion needs to be alive and nearby.");
            return false;
        }

        if (owner.Spell != null || Spell != null || Core.TickCount < _nextTravelSpell)
        {
            owner.SendMessage("Wait for the current spell to finish before asking again.");
            return false;
        }

        if (Mana < mana)
        {
            Say("I need more mana to cast that.");
            return false;
        }

        Mana -= mana;
        _nextTravelSpell = Core.TickCount + 5000;
        Say(words);
        Animate(16, 7, 1, true, false, 0);
        return true;
    }

    private sealed class AssistedMark(PlayerMobile owner, HeroCompanion hero) : MarkSpell(owner)
    {
        public override bool CheckSequence() => hero.PayForTravelSpell(owner, GetMana(), "Kal Por Ylem");
    }

    private sealed class AssistedRecall(PlayerMobile owner, HeroCompanion hero) : RecallSpell(owner)
    {
        public override bool CheckSequence() => hero.PayForTravelSpell(owner, GetMana(), "Kal Ort Por");
    }

    private sealed class AssistedGate(PlayerMobile owner, HeroCompanion hero) : GateTravelSpell(owner)
    {
        public override bool CheckSequence() => hero.PayForTravelSpell(owner, GetMana(), "Vas Rel Por");
    }
}
