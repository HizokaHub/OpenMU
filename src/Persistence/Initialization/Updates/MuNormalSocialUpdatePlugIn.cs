// <copyright file="MuNormalSocialUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The social rules of the "MU normal" game: what a death costs, alliance size, automatic
/// punishments, no offline leveling and fixed quest merchants.
/// </summary>
[Display(Name = PlugInName, Description = PlugInDescription)]
[PlugIn]
[Guid("9D4C7B20-6E15-4A8F-B3D2-17A05C86E4F9")]
public class MuNormalSocialUpdatePlugIn : UpdatePlugInBase, IOptionalConfigurationUpdatePlugIn
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "MU normal: social rules";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "A death only costs 3 % of the zen of the inventory, alliances of 3 guilds, no permanent ban by the speed check, no offline leveling and Marlon and Zyro stay in place. Only for the MU normal server.";

    private const short MarlonNumber = 229;
    private const short ZyroNumber = 568;
    private const short DeviasNumber = 2;
    private const int MaximumAllianceSize = 3;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.MuNormalSocial;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 16, 14, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var moneyLoss = new PlayerLosesMoneyAfterDeathPlugInConfiguration
        {
            LossesPerLevel =
            [
                new(1, false, 3, 0),
                new(0, true, 3, 0),
            ],
        };
        PlugInSettings.Configure<PlayerLosesMoneyAfterDeathPlugIn>(context, gameConfiguration, moneyLoss);
        PlugInSettings.SetActive<PlayerLosesExperienceAfterDeathPlugIn>(context, gameConfiguration, false);
        PlugInSettings.SetActive<OfflineLevelingChatCommandPlugIn>(context, gameConfiguration, false);

        // The speed check warns and disconnects, but it never bans an account by itself.
        PlugInSettings.Configure<SpeedHackDetectPlugIn>(context, gameConfiguration, new SpeedHackDetectConfiguration { AutoBan = false });

        if (gameConfiguration.Attributes.FirstOrDefault(a => a.Id == Stats.MaximumAllianceSize.Id) is { } allianceSize)
        {
            var previousValues = gameConfiguration.GlobalBaseAttributeValues.Where(v => v.Definition?.Id == allianceSize.Id).ToList();
            previousValues.ForEach(v => gameConfiguration.GlobalBaseAttributeValues.Remove(v));
            gameConfiguration.GlobalBaseAttributeValues.Add(context.CreateNew<ConstValueAttribute>((float)MaximumAllianceSize, allianceSize, AggregateType.AddRaw));
        }

        FixMerchant(gameConfiguration, MarlonNumber, DeviasNumber);
        FixMerchant(gameConfiguration, ZyroNumber, null);

        return ValueTask.CompletedTask;
    }

    private static void FixMerchant(GameConfiguration gameConfiguration, short monsterNumber, short? preferredMapNumber)
    {
        var spawns = gameConfiguration.Maps
            .SelectMany(map => map.MonsterSpawns
                .Where(s => s.SpawnTrigger == SpawnTrigger.Wandering && s.MonsterDefinition?.Number == monsterNumber)
                .Select(spawn => (Map: map, Spawn: spawn)))
            .OrderByDescending(entry => entry.Map.Number == preferredMapNumber)
            .ToList();
        if (spawns.Count == 0)
        {
            return;
        }

        spawns[0].Spawn.SpawnTrigger = SpawnTrigger.Automatic;
        foreach (var (map, spawn) in spawns.Skip(1))
        {
            map.MonsterSpawns.Remove(spawn);
        }
    }
}
