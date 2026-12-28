// <copyright file="TestBotControl.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MuNormal;

using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Pet;
using MUnique.OpenMU.GameLogic.PlayerActions;
using MUnique.OpenMU.GameLogic.PlayerActions.Guild;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.GameLogic.PlayerActions.Party;
using MUnique.OpenMU.GameLogic.PlayerActions.Skills;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Orders for test bots through files, so that tests don't need a second client, the chat or the mouse.
/// It only works while the folder "bots" exists next to the server: who can write there already owns the server.
/// An order file "bots/*.orden" holds one order per line; the answers are written to the same name with ".resp".
/// Only test bots act, and they only aim at other bots or at game masters.
/// </summary>
public sealed class TestBotControl
{
    private const string TemplateAccount = "testgm";

    private const short DarkSideSkillNumber = 263;

    private readonly IGameContext _context;

    private readonly Dictionary<string, TestCompanion> _bots = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new instance of the <see cref="TestBotControl"/> class.
    /// </summary>
    /// <param name="context">The game.</param>
    public TestBotControl(IGameContext context) => this._context = context;

    /// <summary>Gets the folder of the orders.</summary>
    public static string Folder => Path.Combine(AppContext.BaseDirectory, "bots");

    /// <summary>Reads and executes order files until the game ends.</summary>
    /// <returns>A task.</returns>
    public async Task RunAsync()
    {
        while (true)
        {
            await Task.Delay(Directory.Exists(Folder) ? 100 : 2000).ConfigureAwait(false);
            try
            {
                if (!Directory.Exists(Folder))
                {
                    continue;
                }

                foreach (var file in Directory.GetFiles(Folder, "*.orden").OrderBy(f => f, StringComparer.Ordinal))
                {
                    var lines = await File.ReadAllLinesAsync(file, Encoding.UTF8).ConfigureAwait(false);
                    File.Delete(file);
                    var answer = new StringBuilder();
                    foreach (var line in lines.Where(l => !string.IsNullOrWhiteSpace(l)))
                    {
                        answer.Append("> ").AppendLine(line.Trim());
                        try
                        {
                            await this.ExecuteAsync(line.Split(' ', StringSplitOptions.RemoveEmptyEntries), answer).ConfigureAwait(false);
                        }
                        catch (Exception ex)
                        {
                            answer.Append("ERROR ").AppendLine(ex.Message);
                        }
                    }

                    var temporary = Path.ChangeExtension(file, ".tmp");
                    await File.WriteAllTextAsync(temporary, answer.ToString(), new UTF8Encoding(false)).ConfigureAwait(false);
                    File.Move(temporary, Path.ChangeExtension(file, ".resp"), true);
                }
            }
            catch (Exception ex)
            {
                this._context.LoggerFactory.CreateLogger<TestBotControl>().LogError(ex, "The bot orders failed.");
            }
        }
    }

    private static string Describe(IAttackable target)
    {
        var a = target.Attributes;
        if (a is null)
        {
            return "sin datos";
        }

        var text = string.Create(CultureInfo.InvariantCulture, $"vida {a[Stats.CurrentHealth]:0}/{a[Stats.MaximumHealth]:0} sd {a[Stats.CurrentShield]:0}/{a[Stats.MaximumShield]:0}");
        if (target is Player player)
        {
            var effects = string.Join(',', player.MagicEffectList.ActiveEffects.Keys.ToArray());
            var party = player.Party is { } p ? string.Join(',', p.PartyList.ToArray().Select(m => m.Name)) : "-";
            text += string.Create(CultureInfo.InvariantCulture, $" mana {a[Stats.CurrentMana]:0} ag {a[Stats.CurrentAbility]:0} mapa {player.CurrentMap?.Definition.Number} ({player.Position.X},{player.Position.Y}) efectos [{effects}] grupo [{party}]{(player.IsAlive ? string.Empty : " MUERTO")}");

            if (player.GameContext.GetMuNormalRules() is { } rules)
            {
                // What the MU normal combat takes from the chance to be hit, Increase Block included.
                var dodge = MuNormalCombat.GetDodgeChance(rules, a[Stats.TotalAgility]) * (1 + MuNormalBuffs.ValueOn(player, MuNormalBuffs.IncreaseBlock));
                text += string.Create(CultureInfo.InvariantCulture, $" esquiva {dodge * 100:0.00}%");
            }
        }

        return text;
    }

    private static void Refill(Player player)
    {
        if (player.Attributes is { } a)
        {
            a[Stats.CurrentMana] = a[Stats.MaximumMana];
            a[Stats.CurrentAbility] = a[Stats.MaximumAbility];
        }
    }

    private static async ValueTask CastAsync(TestCompanion bot, IAttackable target, Skill skill)
    {
        Refill(bot);
        bot.Rotation = bot.GetDirectionTo(target);
        if (skill.Number == DarkSideSkillNumber)
        {
            await new RageSkillAttackAction().AttackAsync(bot, target.Id, (ushort)skill.Number).ConfigureAwait(false);
            // A real client also sends this second request; it is what makes the others see the animation.
            await bot.ForEachWorldObserverAsync<IShowRageAttackPlugIn>(p => p.ShowAttackAsync(bot, target, (ushort)skill.Number), true).ConfigureAwait(false);
            return;
        }

        if (skill.SkillType is SkillType.AreaSkillAutomaticHits or SkillType.AreaSkillExplicitTarget or SkillType.AreaSkillExplicitHits)
        {
            var angle = (byte)(bot.Position.GetAngleDegreeTo(target.Position) / 360.0 * 255.0);
            await new AreaSkillAttackAction().AttackAsync(bot, target.Id, (ushort)skill.Number, target.Position, angle, true).ConfigureAwait(false);

            // Here it's the client which says whom the area hit.
            if (skill.SkillType == SkillType.AreaSkillExplicitHits && bot.SkillList?.GetSkill((ushort)skill.Number) is { } entry)
            {
                await new AreaSkillHitAction().AttackTargetAsync(bot, target, entry).ConfigureAwait(false);
            }

            return;
        }

        var strategy = bot.GameContext.PlugInManager.GetStrategy<short, ITargetedSkillPlugin>(skill.Number) ?? new TargetedSkillDefaultPlugin();
        await strategy.PerformSkillAsync(bot, target, (ushort)skill.Number).ConfigureAwait(false);
    }

    private static int Number(string[] words, int index, int missing, int minimum, int maximum)
        => words.Length > index ? Math.Clamp(int.Parse(words[index], CultureInfo.InvariantCulture), minimum, maximum) : missing;

    private static double Total(IAttackable target) => target.Attributes![Stats.CurrentHealth] + target.Attributes[Stats.CurrentShield];

    private static async ValueTask MeasureAsync(TestCompanion bot, IAttackable target, int times, int every, StringBuilder answer, Func<ValueTask> action)
    {
        answer.AppendLine($"antes  {bot.Name}: {Describe(bot)}");
        answer.AppendLine($"antes  objetivo: {Describe(target)}");
        for (var i = 0; i < times; i++)
        {
            var before = Total(target);
            await action().ConfigureAwait(false);
            await Task.Delay(every).ConfigureAwait(false);
            answer.AppendLine(string.Create(CultureInfo.InvariantCulture, $"golpe {i + 1}: pierde {before - Total(target):0}{(target.IsAlive ? string.Empty : " y muere")}"));
            if (!target.IsAlive)
            {
                break;
            }
        }

        answer.AppendLine($"después {bot.Name}: {Describe(bot)}");
        answer.AppendLine($"después objetivo: {Describe(target)}");
    }

    private async ValueTask SequenceAsync(string[] w, StringBuilder answer)
    {
        var bot = this.Bot(w[1]);
        var target = await this.TargetAsync(bot, w[2]).ConfigureAwait(false);
        var every = Number(w, 3, 500, 100, 10000);
        var skills = w.Skip(4).Select(n => this.Skill(bot, n)).ToList();
        var next = 0;
        await MeasureAsync(bot, target, skills.Count, every, answer, () => CastAsync(bot, target, skills[next++])).ConfigureAwait(false);
    }

    private async ValueTask RavenAsync(string[] w, StringBuilder answer)
    {
        var bot = this.Bot(w[1]);
        var target = await this.TargetAsync(bot, w[2]).ConfigureAwait(false);
        if (bot.PetCommandManager is not { } raven)
        {
            answer.AppendLine($"{bot.Name} no tiene cuervo equipado");
            return;
        }

        await raven.SetBehaviourAsync(PetBehaviour.AttackTarget, target).ConfigureAwait(false);
        await MeasureAsync(bot, target, Number(w, 3, 5, 1, 60), 1000, answer, () => ValueTask.CompletedTask).ConfigureAwait(false);
        await raven.SetBehaviourAsync(PetBehaviour.Idle, null).ConfigureAwait(false);
    }

    private async ValueTask WalkAsync(string[] w, StringBuilder answer)
    {
        var bot = this.Bot(w[1]);
        var goal = new Point(byte.Parse(w[2], CultureInfo.InvariantCulture), byte.Parse(w[3], CultureInfo.InvariantCulture));
        var pathFinder = await this._context.PathFinderPool.GetAsync().ConfigureAwait(false);
        try
        {
            pathFinder.ResetPathFinder();
            var path = pathFinder.FindPath(bot.Position, goal, bot.CurrentMap!.Terrain.AIgrid, false);
            if (path is null || path.Count == 0)
            {
                answer.AppendLine("no hay camino (como mucho se camina unas pocas casillas por vez)");
                return;
            }

            var steps = new WalkingStep[Math.Min(path.Count, 16)];
            for (var i = 0; i < steps.Length; i++)
            {
                var from = i == 0 ? bot.Position : steps[i - 1].To;
                steps[i] = new WalkingStep(from, path[i].Point, from.GetDirectionTo(path[i].Point));
            }

            await bot.WalkToAsync(steps[^1].To, steps).ConfigureAwait(false);
        }
        finally
        {
            this._context.PathFinderPool.Return(pathFinder);
        }

        await Task.Delay(4000).ConfigureAwait(false);
        answer.AppendLine(Describe(bot));
    }

    // "monstruo" aims at the strongest monster around the bot (a boss, in its room); anything else is a player's name.
    private async ValueTask<IAttackable> TargetAsync(TestCompanion bot, string name)
    {
        if (!name.Equals("monstruo", StringComparison.OrdinalIgnoreCase))
        {
            return await this.PlayerAsync(name).ConfigureAwait(false);
        }

        return bot.CurrentMap?.GetAttackablesInRange(bot.Position, 20)
                .OfType<NPC.Monster>()
                .Where(m => m.IsAlive && m.SummonedBy is null && m.Definition.ObjectKind == NpcObjectKind.Monster)
                .OrderByDescending(m => m.Attributes[Stats.MaximumHealth])
                .FirstOrDefault()
            ?? throw new ArgumentException("no hay ningún monstruo cerca");
    }

    private TestCompanion Bot(string name) => this._bots.GetValueOrDefault(name) ?? throw new ArgumentException($"no existe el bot {name}");

    private async ValueTask<Player> PlayerAsync(string name)
    {
        if (this._bots.TryGetValue(name, out var bot))
        {
            return bot;
        }

        var players = await this._context.GetPlayersAsync().ConfigureAwait(false);
        return players.FirstOrDefault(p => p.SelectedCharacter?.Name.Equals(name, StringComparison.OrdinalIgnoreCase) is true
                                           && p.SelectedCharacter.CharacterStatus == CharacterStatus.GameMaster)
            ?? throw new ArgumentException($"{name} no es un bot ni un GM conectado");
    }

    private async ValueTask<(GameMap Map, Point Point)> PlaceAsync(string[] words, int index)
    {
        // Either "junto <name>" or "<map> <x> <y>".
        if (words[index].Equals("junto", StringComparison.OrdinalIgnoreCase))
        {
            var other = await this.PlayerAsync(words[index + 1]).ConfigureAwait(false);
            return (other.CurrentMap!, other.Position);
        }

        var map = await this._context.GetMapAsync(ushort.Parse(words[index], CultureInfo.InvariantCulture)).ConfigureAwait(false)
            ?? throw new ArgumentException("no existe ese mapa");
        return (map, new Point(byte.Parse(words[index + 1], CultureInfo.InvariantCulture), byte.Parse(words[index + 2], CultureInfo.InvariantCulture)));
    }

    private async ValueTask ExecuteAsync(string[] w, StringBuilder answer)
    {
        switch (w[0].ToLowerInvariant())
        {
            case "crear":
                // crear <bot> <personaje de testgm> <mapa x y | junto nombre>
                if (w[1].Length > 6 || !w[1].All(char.IsAsciiLetterOrDigit))
                {
                    throw new ArgumentException("nombre de bot: 1 a 6 letras o números");
                }

                if (this._bots.Remove(w[1], out var old))
                {
                    await old.LeaveAsync().ConfigureAwait(false);
                }

                var (map, point) = await this.PlaceAsync(w, 3).ConfigureAwait(false);
                var created = await TestCompanion.SpawnControlledAsync(this._context, w[1], TemplateAccount, w[2], map, point).ConfigureAwait(false);
                this._bots[w[1]] = created;
                answer.AppendLine(Describe(created));
                break;
            case "mover":
                var moved = this.Bot(w[1]);
                var (toMap, toPoint) = await this.PlaceAsync(w, 2).ConfigureAwait(false);
                await moved.PlaceAsync(toMap, toPoint).ConfigureAwait(false);
                answer.AppendLine(Describe(moved));
                break;
            case "fuera":
                foreach (var name in this._bots.Keys.Where(k => w[1] == "todos" || k.Equals(w[1], StringComparison.OrdinalIgnoreCase)).ToList())
                {
                    if (this._bots.Remove(name, out var leaving))
                    {
                        await leaving.LeaveAsync().ConfigureAwait(false);
                        answer.AppendLine($"{name} fuera");
                    }
                }

                break;
            case "grupo":
                // grupo <bot que invita> <bot o GM>; los bots aceptan solos.
                var inviter = this.Bot(w[1]);
                var invited = await this.PlayerAsync(w[2]).ConfigureAwait(false);
                await new PartyRequestAction().HandlePartyRequestAsync(inviter, invited).ConfigureAwait(false);
                if (invited is TestCompanion)
                {
                    await new PartyResponseAction().HandleResponseAsync(invited, true).ConfigureAwait(false);
                }

                await Task.Delay(300).ConfigureAwait(false);
                answer.AppendLine(Describe(inviter));
                break;
            case "gremio":
                // gremio <bot> <maestro (bot o GM)>: el bot pide entrar; un GM contesta en su ventana, un bot acepta solo.
                var applicant = this.Bot(w[1]);
                var master = await this.PlayerAsync(w[2]).ConfigureAwait(false);
                await new GuildRequestAction().RequestGuildAsync(applicant, master.Id).ConfigureAwait(false);
                await Task.Delay(500).ConfigureAwait(false);
                answer.AppendLine(Describe(applicant));
                break;
            case "salirgremio":
                // salirgremio <bot>: el bot deja su gremio.
                var guildless = this.Bot(w[1]);
                const string code = "1111";
                guildless.Account!.SecurityCode = code;
                await new GuildKickPlayerAction().KickPlayerAsync(guildless, guildless.SelectedCharacter!.Name, code).ConfigureAwait(false);
                guildless.Account!.SecurityCode = string.Empty;
                answer.AppendLine(guildless.GuildStatus is null ? $"{w[1]} sin gremio" : $"{w[1]} sigue en el gremio");
                break;
            case "salir":
                var quitter = this.Bot(w[1]);
                if (quitter.Party is { } party)
                {
                    await party.KickMySelfAsync(quitter).ConfigureAwait(false);
                }

                answer.AppendLine(Describe(quitter));
                break;
            case "curar":
                var healed = await this.PlayerAsync(w[1]).ConfigureAwait(false);
                var attributes = healed.Attributes!;
                attributes[Stats.CurrentHealth] = attributes[Stats.MaximumHealth];
                attributes[Stats.CurrentShield] = attributes[Stats.MaximumShield];
                Refill(healed);
                answer.AppendLine(Describe(healed));
                break;
            case "estado":
                foreach (var name in w.Length > 1 ? w.Skip(1) : this._bots.Keys)
                {
                    answer.Append(name).Append(": ").AppendLine(Describe(await this.PlayerAsync(name).ConfigureAwait(false)));
                }

                break;
            case "skills":
                foreach (var entry in this.Bot(w[1]).SelectedCharacter!.LearnedSkills.Where(s => s.Skill is not null).OrderBy(s => s.Skill!.Number))
                {
                    answer.AppendLine($"{entry.Skill!.Number} {entry.Skill.Name}");
                }

                break;
            case "usar":
                // usar <bot> <habilidad> <objetivo> [veces] [cada ms]
                await this.UseAsync(w, answer).ConfigureAwait(false);
                break;
            case "golpe":
                // golpe <bot> <objetivo> [veces] [cada ms]: el golpe básico.
                var striker = this.Bot(w[1]);
                var struck = await this.TargetAsync(striker, w[2]).ConfigureAwait(false);
                await MeasureAsync(striker, struck, Number(w, 3, 1, 1, 100), Number(w, 4, 800, 100, 10000), answer, () => new HitAction().HitAsync(striker, struck, 0x78, striker.GetDirectionTo(struck))).ConfigureAwait(false);
                break;
            case "secuencia":
                // secuencia <bot> <objetivo> <cada ms> <habilidad> <habilidad> ...: por ejemplo un combo.
                await this.SequenceAsync(w, answer).ConfigureAwait(false);
                break;
            case "cuervo":
                // cuervo <bot> <objetivo> [segundos]
                await this.RavenAsync(w, answer).ConfigureAwait(false);
                break;
            case "caminar":
                // caminar <bot> <x> <y>
                await this.WalkAsync(w, answer).ConfigureAwait(false);
                break;
            case "invocacion":
                var summoner = this.Bot(w[1]);
                answer.AppendLine(summoner.Summon is { } summon
                    ? $"{summon.Item1.Definition.Designation} ({summon.Item1.Position.X},{summon.Item1.Position.Y}) {Describe(summon.Item1)}"
                    : "sin invocación");
                break;
            case "jefe":
                // jefe <bot>: entra a la sala abierta, como al apretar el banner.
                var fighter = this.Bot(w[1]);
                await MuNormalBossPlugIn.JoinAsync(fighter).ConfigureAwait(false);
                await Task.Delay(300).ConfigureAwait(false);
                await fighter.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);
                answer.AppendLine(Describe(fighter));
                break;
            case "pelea":
                // pelea <botA> <habilidad> <botB> <habilidad> [segundos]
                await this.FightAsync(w, answer).ConfigureAwait(false);
                break;
            case "esperar":
                await Task.Delay(Math.Min(int.Parse(w[1], CultureInfo.InvariantCulture), 60000)).ConfigureAwait(false);
                break;
            default:
                answer.AppendLine("órdenes: crear, mover, caminar, fuera, grupo, salir, curar, estado, skills, usar, secuencia, golpe, cuervo, invocacion, pelea, esperar");
                break;
        }
    }

    private Skill Skill(TestCompanion bot, string number)
        => bot.SelectedCharacter!.LearnedSkills.FirstOrDefault(s => s.Skill?.Number == short.Parse(number, CultureInfo.InvariantCulture))?.Skill
            ?? throw new ArgumentException($"{bot.Name} no tiene la habilidad {number}");

    private async ValueTask UseAsync(string[] w, StringBuilder answer)
    {
        var bot = this.Bot(w[1]);
        var skill = this.Skill(bot, w[2]);
        var target = await this.TargetAsync(bot, w[3]).ConfigureAwait(false);
        await MeasureAsync(bot, target, Number(w, 4, 1, 1, 100), Number(w, 5, 800, 100, 10000), answer, () => CastAsync(bot, target, skill)).ConfigureAwait(false);
    }

    private async ValueTask FightAsync(string[] w, StringBuilder answer)
    {
        var one = this.Bot(w[1]);
        var two = this.Bot(w[3]);
        var skillOne = this.Skill(one, w[2]);
        var skillTwo = this.Skill(two, w[4]);
        var limit = TimeSpan.FromSeconds(w.Length > 5 ? Math.Min(int.Parse(w[5], CultureInfo.InvariantCulture), 120) : 60);
        var clock = Stopwatch.StartNew();
        while (one.IsAlive && two.IsAlive && clock.Elapsed < limit)
        {
            await CastAsync(one, two, skillOne).ConfigureAwait(false);
            await CastAsync(two, one, skillTwo).ConfigureAwait(false);
            await Task.Delay(830).ConfigureAwait(false);
        }

        answer.AppendLine(string.Create(CultureInfo.InvariantCulture, $"{clock.Elapsed.TotalSeconds:0.0} s; {one.Name}: {Describe(one)}"));
        answer.AppendLine($"{two.Name}: {Describe(two)}");
    }
}
