// <copyright file="MuNormalQuestBosses.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The own bosses of the quest for the 3rd class: a character who needs the horn of Hell Maine or the feather of
/// the Dark Phoenix finds one on its map which only he can hit. It gives that item and nothing else. It comes
/// again when he enters the map again.
/// </summary>
public static class MuNormalQuestBosses
{
    private static readonly ConditionalWeakTable<IGameContext, Dictionary<Player, Monster>> Spawned = new();

    private static readonly QuestBoss[] Bosses =
    [
        new(MuNormalHellMaineRoom.Monster, MuNormalHellMaineRoom.MapNumber, "Tu Hell Maine te espera en Aida", [new(108, 147), new(112, 47), new(123, 103)]),
        new(MuNormalDarkPhoenixRoom.Monster, MuNormalDarkPhoenixRoom.MapNumber, "Tu F\u00e9nix Oscuro te espera en Icarus", [new(34, 238)]),
    ];

    /// <summary>
    /// Gets the requirement of the item of a boss which the player still misses.
    /// </summary>
    /// <param name="quests">The active quests of the character.</param>
    /// <param name="monsterNumber">The monster which drops the item.</param>
    /// <param name="hasItem">Says whether the character has an item already.</param>
    /// <returns>The requirement, or <c>null</c> if nothing of it is needed.</returns>
    public static QuestItemRequirement? GetMissingItem(IEnumerable<QuestDefinition> quests, short monsterNumber, Func<ItemDefinition, bool> hasItem)
        => quests
            .SelectMany(q => q.RequiredItems)
            .FirstOrDefault(r => r.DropItemGroup?.Monster?.Number == monsterNumber && r.Item is { } item && !hasItem(item));

    /// <summary>
    /// Brings the own monsters in and takes them away again. Called once per second.
    /// </summary>
    /// <param name="gameContext">The game.</param>
    /// <param name="rules">The rules.</param>
    /// <returns>A task.</returns>
    public static async ValueTask TickAsync(IGameContext gameContext, MuNormalConfiguration rules)
    {
        var spawned = Spawned.GetValue(gameContext, _ => new());
        var players = await gameContext.GetPlayersAsync().ConfigureAwait(false);
        foreach (var (player, monster) in spawned.ToList())
        {
            // A killed one stays in the list until the player leaves the map: only then the next one comes.
            var boss = Bosses.First(b => b.Monster == monster.Definition.Number);
            if (!players.Contains(player) || !IsOnMapOf(player, boss) || (monster.IsAlive && GetMissingItem(player, boss) is null))
            {
                await RemoveAsync(monster).ConfigureAwait(false);
                spawned.Remove(player);
            }
        }

        foreach (var player in players)
        {
            if (spawned.ContainsKey(player) || player.IsMobaClone || !player.IsAlive
                || Bosses.FirstOrDefault(b => IsOnMapOf(player, b)) is not { } boss
                || GetMissingItem(player, boss) is not { } requirement)
            {
                continue;
            }

            try
            {
                if (await SpawnAsync(gameContext, rules, player, boss, requirement).ConfigureAwait(false) is { } monster)
                {
                    spawned[player] = monster;
                    await player.ShowBlueMessageAsync($"{boss.Message} ({monster.Position.X}, {monster.Position.Y}).").ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                player.Logger.LogError(ex, "The own quest boss of {name} couldn't be spawned.", player.Name);
            }
        }
    }

    private static bool IsOnMapOf(Player player, QuestBoss boss)
        => player.CurrentMap is { } map && map.Definition.Number == boss.MapNumber && !map.IsInstance;

    private static QuestItemRequirement? GetMissingItem(Player player, QuestBoss boss)
        => player.SelectedCharacter is { } character && player.Inventory is { } inventory
            ? GetMissingItem(
                character.QuestStates.Select(s => s.ActiveQuest).OfType<QuestDefinition>(),
                boss.Monster,
                item => inventory.Items.Any(i => i.Definition is { } d && d.Group == item.Group && d.Number == item.Number))
            : null;

    private static async ValueTask<Monster?> SpawnAsync(IGameContext gameContext, MuNormalConfiguration rules, Player player, QuestBoss boss, QuestItemRequirement requirement)
    {
        var definition = gameContext.Configuration.Monsters.FirstOrDefault(m => m.Number == boss.Monster);
        if (definition is null || player.CurrentMap is not { } map || player.Attributes is not { } attributes)
        {
            return null;
        }

        var place = boss.Places[Rand.NextInt(0, boss.Places.Length)];
        var area = new MonsterSpawnArea
        {
            GameMap = map.Definition,
            MonsterDefinition = definition,
            SpawnTrigger = SpawnTrigger.OnceAtEventStart,
            Quantity = 1,
            X1 = place.X,
            X2 = place.X,
            Y1 = place.Y,
            Y2 = place.Y,
        };

        var monster = new Monster(area, definition, map, NullDropGenerator.Instance, new OwnerIntelligence(player), gameContext.PlugInManager, gameContext.PathFinderPool);
        monster.Initialize();

        // Strong enough for one player alone.
        var level = rules.GetBossLevel(Math.Max(1, MuNormalBossSchedule.GetRank((int)attributes[Stats.Resets], (int)attributes[Stats.Level])));
        var life = (int)Math.Max(1, MuNormalCombat.GetMonsterValues(rules, level).Life * rules.QuestBossLifeInMonsters);
        monster.Attributes.AddElement(new SimpleElement(level - monster.Attributes[Stats.Level], AggregateType.AddRaw), Stats.Level);
        monster.Attributes.AddElement(new SimpleElement(life - monster.Attributes[Stats.MaximumHealth], AggregateType.AddRaw), Stats.MaximumHealth);
        monster.Health = life;
        monster.MuNormalBossDamage = 1;
        monster.HasMuNormalLife = true;
        monster.QuestOwner = player;
        monster.Died += (_, _) => _ = DropItemAsync(monster, player, requirement);

        await map.AddAsync(monster).ConfigureAwait(false);
        monster.OnSpawn();
        return monster;
    }

    private static async Task DropItemAsync(Monster monster, Player owner, QuestItemRequirement requirement)
    {
        try
        {
            var map = monster.CurrentMap;
            var position = monster.Position;
            var item = new TemporaryItem
            {
                Definition = requirement.Item,
                Level = requirement.DropItemGroup?.ItemLevel ?? 0,
                Durability = 1,
            };
            var dropped = new DroppedItem(item, position, map, null, owner.GetAsEnumerable()) { IsOnlyForOwners = true };
            await map.AddAsync(dropped).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            owner.Logger.LogError(ex, "The quest item of the own boss of {name} couldn't be dropped.", owner.Name);
        }
    }

    private static async ValueTask RemoveAsync(Monster monster)
    {
        if (monster.IsAlive)
        {
            await monster.CurrentMap.RemoveAsync(monster).ConfigureAwait(false);
            monster.Dispose();
        }
    }

    private sealed record QuestBoss(short Monster, ushort MapNumber, string Message, Point[] Places);

    /// <summary>
    /// It only goes after its owner; the others can't hit it, so it leaves them alone.
    /// </summary>
    private sealed class OwnerIntelligence : BasicMonsterIntelligence
    {
        private readonly Player _owner;

        public OwnerIntelligence(Player owner) => this._owner = owner;

        protected override ValueTask<IAttackable?> SearchNextTargetAsync()
        {
            var owner = this._owner;
            var isTarget = owner.IsAlive
                && owner.CurrentMap == this.Monster.CurrentMap
                && !owner.IsAtSafezone()
                && owner.IsInRange(this.Monster.Position, this.Monster.Definition.ViewRange);
            return ValueTask.FromResult<IAttackable?>(isTarget ? owner : null);
        }
    }
}
