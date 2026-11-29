using System.Collections.Generic;
using ModernUO.CodeGeneratedEvents;
using Server.Custom.Boosts;
using Server.Custom.Bosses;
using Server.Custom.Invasions;
using Server.Items;
using Server.Mobiles;
using Server.Regions;

namespace Server.Custom;

/// <summary>
/// Shard custom: one place that reacts to creature deaths for the custom systems
/// (wealth boost, summoning crystal drops, crystal bosses, invasions).
/// </summary>
public static class ShardDeathEvents
{
    private static int SkillScrollDropChancePerThousand =>
        ServerConfiguration.GetSetting("shard.skillScrolls.dropChancePerThousand", 5);

    private static int ContractDropChancePerThousand =>
        ServerConfiguration.GetSetting("shard.contracts.dropChancePerThousand", 10);

    [OnEvent(nameof(CreatureEvents.CreatureDeathEvent))]
    public static void OnCreatureDeath(BaseCreature bc)
    {
        if (bc.Controlled || bc.Summoned || bc.IsBonded)
        {
            return;
        }

        var rights = BaseCreature.GetLootingRights(bc.DamageEntries, bc.HitsMax) ?? new List<DamageStore>();
        var top = GetTopPlayer(bc, rights);

        if (top != null && bc.Corpse is { Deleted: false } corpse)
        {
            ApplyWealth(top, corpse);

            var bounty = ShardBoosts.IsActive(top, BoostType.PlentifulBounty);
            var crystalChance = BossCrystal.DropChancePercent * (bounty ? 2 : 1);

            if (bc.Region.IsPartOf<DungeonRegion>() && !Invasions.Invasions.IsInvader(bc) &&
                Utility.Random(100) < crystalChance)
            {
                corpse.DropItem(new BossCrystal());
            }

            // Plentiful Bounty: chance of a bonus gem
            if (bounty && Utility.Random(100) < ShardBoosts.PlentifulBountyPercent)
            {
                corpse.DropItem(Loot.RandomGem());
            }

            // Skill scrolls (+1.0) drop rarely from tougher creatures
            if (bc.Fame >= 3000 && Utility.Random(1000) < SkillScrollDropChancePerThousand)
            {
                corpse.DropItem(new Deeds.ShardSkillScroll());
            }

            // Monster contracts: count the kill, and rarely drop a new contract for this creature
            Contracts.MonsterContract.OnCreatureDeath(bc, top);
            if (bc.Fame >= 500 && Utility.Random(1000) < ContractDropChancePerThousand)
            {
                corpse.DropItem(Contracts.MonsterContract.CreateFor(bc));
            }
        }

        if (top != null)
        {
            Achievements.ShardAchievements.Add(top, Achievements.AchievementCounter.MonsterKills);
        }

        Pets.PetLeveling.OnCreatureDeath(bc);
        Pets.Companions.OnCreatureDeath(bc);
        Pets.HeroCompanion.OnCreatureDeath(bc);
        Prologue.VirtueErrands.OnCreatureDeath(bc, rights);
        Talismans.ClassTrials.OnCreatureDeath(bc, rights);
        KillTotem.OnCreatureDeath(bc);
        BossAltar.OnCreatureDeath(bc, rights);
        Invasions.Invasions.OnCreatureDeath(bc, rights);
        Events.DungeonAdventures.OnCreatureDeath(bc, rights);
        Dungeons.EventDungeons.OnCreatureDeath(bc, top, rights);
        Talismans.TalismanSystem.OnCreatureDeath(bc, top, rights);
        Prologue.StarterQuest.OnCreatureDeath(bc, rights);
        Prologue.StoryQuests.OnCreatureDeath(bc, rights);
    }

    private static PlayerMobile GetTopPlayer(BaseCreature bc, List<DamageStore> rights)
    {
        foreach (var ds in rights)
        {
            if (ds.m_HasRight && ds.m_Mobile is PlayerMobile pm)
            {
                return pm;
            }
        }

        var killer = bc.LastKiller is BaseCreature pet ? pet.GetMaster() : bc.LastKiller;
        return killer as PlayerMobile;
    }

    private static void ApplyWealth(PlayerMobile pm, Container corpse)
    {
        if (!ShardBoosts.IsActive(pm, BoostType.Wealth))
        {
            return;
        }

        foreach (var item in corpse.Items)
        {
            if (item is Gold gold)
            {
                gold.Amount = ShardBoosts.ApplyWealth(pm, gold.Amount);
            }
        }
    }
}
