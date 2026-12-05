// <copyright file="MobaHuntersMarkPassive.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;

/// <summary>
/// Elf passive "Marca del cazador": any hit of the Elf (a skill or a basic attack, since 2026-12-02) marks an enemy for
/// <see cref="Duration"/>; while marked, every champion on the Elf's team that hits it
/// deals <see cref="BonusFraction"/> extra damage (applied as a small follow-up hit).
/// </summary>
/// <remarks>
/// The bonus is a follow-up <c>ApplyPoisonDamageAsync</c> rather than a true damage
/// multiplier (cosmetically a small extra tick). Magnitudes are first-pass.
/// </remarks>
public static class MobaHuntersMarkPassive
{
    /// <summary>Extra fraction of the hit's damage (life + shield) dealt to a marked target.</summary>
    private const float BonusFraction = 0.08f;

    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(4);

    private static readonly ConditionalWeakTable<IAttackable, Mark> Marks = new();

    /// <summary>Marks an enemy hit by the Elf (a skill or a basic attack).</summary>
    /// <param name="elf">The Elf champion.</param>
    /// <param name="victim">The enemy that got hit.</param>
    public static void OnHit(Player elf, IAttackable victim)
    {
        var team = MobaTeams.GetTeam(elf);
        if (team == MobaTeam.None || ReferenceEquals(elf, victim) || MobaTeams.AreAllies(elf, victim) || !victim.IsAlive)
        {
            return;
        }

        var mark = Marks.GetOrCreateValue(victim);
        var renewed = mark.ExpiresUtc > DateTime.UtcNow;
        mark.Team = team;
        mark.ExpiresUtc = DateTime.UtcNow + Duration;
        if (elf is not MobaBotPlayer)
        {
            elf.Logger.LogInformation("[MOBA-PASIVA] Marca del cazador: \"{Elf}\" {Action} a \"{Victim}\" por {Seconds} s (+{Percent} % de dano del equipo).", elf.SelectedCharacter?.Name, renewed ? "renueva la marca" : "marca", (victim as Player)?.SelectedCharacter?.Name ?? victim.GetType().Name, Duration.TotalSeconds, BonusFraction * 100);
        }
    }

    /// <summary>
    /// Applies the marked-target bonus for any champion on the marking team. Call for
    /// every champion hit, regardless of class.
    /// </summary>
    /// <param name="attacker">The attacking champion.</param>
    /// <param name="victim">The victim.</param>
    /// <param name="hit">The hit info.</param>
    public static void OnAnyChampionHit(Player attacker, IAttackable victim, HitInfo hit)
    {
        var dealt = hit.HealthDamage + hit.ShieldDamage;   // 2026-12-04: the bonus follows the whole hit (life + shield), not only the part which reaches the life
        if (dealt == 0 || !victim.IsAlive)
        {
            return;
        }

        if (!Marks.TryGetValue(victim, out var mark)
            || mark.ExpiresUtc <= DateTime.UtcNow
            || MobaTeams.GetTeam(attacker) != mark.Team)
        {
            return;
        }

        var bonus = (uint)Math.Max(1, dealt * BonusFraction);
        if (attacker is not MobaBotPlayer)
        {
            attacker.Logger.LogInformation("[MOBA-PASIVA] Marca del cazador: golpe de \"{Attacker}\" de {Damage} + {Bonus} extra sobre el marcado.", attacker.SelectedCharacter?.Name, dealt, bonus);
        }

        _ = victim.ApplyPoisonDamageAsync(attacker, bonus);
    }

    private sealed class Mark
    {
        public MobaTeam Team;

        public DateTime ExpiresUtc;
    }
}
