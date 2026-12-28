// <copyright file="BotQuestSimulationTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests.Simulation;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;

/// <summary>
/// Bots which start and complete every quest of the game.
/// </summary>
[TestFixture]
public class BotQuestSimulationTest
{
    /// <summary>
    /// Each quest of each class can be started at its NPC and completed, and gives its reward.
    /// </summary>
    [Test]
    public async Task EveryQuestCanBeCompletedAsync()
    {
        await using var world = await BotWorld.CreateAsync().ConfigureAwait(false);
        var configuration = world.Configuration;
        var problems = new List<string>();
        var done = 0;
        var evolutions = 0;
        string Where(MonsterDefinition monster)
            => string.Join(", ", configuration.Maps.Where(m => m.MonsterSpawns.Any(s => s.MonsterDefinition == monster)).Select(m => m.Name.ToString()).Distinct());

        foreach (var giver in configuration.Monsters.Where(m => m.Quests.Count > 0))
        {
            var npcMaps = Where(giver);
            TestContext.Out.WriteLine($"== {giver.Designation}: {giver.Quests.Count} misiones; está en: {(npcMaps.Length == 0 ? "NINGÚN MAPA" : npcMaps)}");
            foreach (var quest in giver.Quests.OrderBy(q => q.Group).ThenBy(q => q.Number))
            {
                var label = $"{giver.Designation} {quest.Group}/{quest.Number} '{quest.Name}' ({quest.QualifiedCharacter?.Name.ToString() ?? "todas"})";
                try
                {
                    var level = quest.MaximumCharacterLevel > 0 ? Math.Min(400, quest.MaximumCharacterLevel) : 400;
                    var bot = await world.AddBotAsync("Q" + done + "_" + problems.Count, level: level, classNumber: quest.QualifiedCharacter?.Number ?? 4).ConfigureAwait(false);
                    var player = bot.Player;
                    player.TryAddMoney(100_000_000);
                    player.OpenedNpc = new NonPlayerCharacter(new MonsterSpawnArea(), giver, player.CurrentMap!);

                    await new QuestStartAction().StartQuestAsync(player, quest.Group, quest.Number).ConfigureAwait(false);
                    var state = player.GetQuestState(quest.Group);
                    if (state?.ActiveQuest != quest)
                    {
                        problems.Add($"{label}: no empieza");
                        await player.DisconnectAsync().ConfigureAwait(false);
                        continue;
                    }

                    byte slot = 20;
                    foreach (var required in quest.RequiredItems)
                    {
                        for (var i = 0; i < required.MinimumNumber; i++)
                        {
                            var item = player.PersistenceContext.CreateNew<Item>();
                            item.Definition = required.Item;
                            item.Level = required.DropItemGroup?.ItemLevel ?? 0;
                            item.Durability = 1;
                            while (slot < 76 && !await player.Inventory!.AddItemAsync(slot, item).ConfigureAwait(false))
                            {
                                slot++;
                            }
                        }
                    }

                    foreach (var kill in quest.RequiredMonsterKills)
                    {
                        var progress = player.PersistenceContext.CreateNew<QuestMonsterKillRequirementState>();
                        progress.Requirement = kill;
                        progress.KillCount = kill.MinimumNumber;
                        state.RequirementStates.Add(progress);
                    }

                    if (quest.RequiresClientAction)
                    {
                        state.ClientActionPerformed = true;
                    }

                    var classBefore = player.SelectedCharacter!.CharacterClass;
                    await new QuestCompletionAction().CompleteQuestAsync(player, quest.Group, quest.Number).ConfigureAwait(false);
                    if (state.LastFinishedQuest != quest)
                    {
                        problems.Add($"{label}: no se completa");
                    }

                    var evolves = quest.Rewards.Any(r => r.RewardType is QuestRewardType.CharacterEvolutionFirstToSecond or QuestRewardType.CharacterEvolutionSecondToThird);
                    if (evolves)
                    {
                        evolutions++;
                        TestContext.Out.WriteLine($"  {classBefore!.Name} -> {player.SelectedCharacter.CharacterClass!.Name}; pide: {string.Join(", ", quest.RequiredItems.Select(i => i.Item!.Name.ToString()).Concat(quest.RequiredMonsterKills.Select(k => $"{k.MinimumNumber} {k.Monster!.Designation} [{Where(k.Monster)}]")))}");
                        if (player.SelectedCharacter.CharacterClass == classBefore)
                        {
                            problems.Add($"{label}: no cambia de clase");
                        }
                    }

                    done++;
                    await player.DisconnectAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    problems.Add($"{label}: {ex.GetType().Name} {ex.Message}");
                }
            }
        }

        TestContext.Out.WriteLine($"completadas {done}, cambios de clase {evolutions}, problemas {problems.Count}");
        Assert.That(problems, Is.Empty, string.Join(Environment.NewLine, problems));
    }
}
