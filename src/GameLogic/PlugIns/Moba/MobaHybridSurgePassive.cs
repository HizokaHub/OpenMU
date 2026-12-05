// <copyright file="MobaHybridSurgePassive.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;

/// <summary>
/// Magic Gladiator passive "Impulso híbrido": chaining different spells feeds them (2026-12-02, user decision; until then it needed basic attacks, which the
/// bots of the balance do not use). After a spell hit, a DIFFERENT spell cast within <see cref="Window"/> costs <see cref="SpellManaMultiplier"/> of its mana
/// and deals <see cref="ChainBonus"/> extra damage. Repeating the same spell gives neither.
/// </summary>
/// <remarks>Magnitudes are first-pass (balance pass).</remarks>
public static class MobaHybridSurgePassive
{
    /// <summary>Extra fraction of the damage (life + shield) on the spell which follows a different one.</summary>
    private const float ChainBonus = 0.10f;

    /// <summary>Mana-cost multiplier for the discounted spell (0.70 = -30%).</summary>
    private const float SpellManaMultiplier = 0.70f;

    private static readonly TimeSpan Window = TimeSpan.FromSeconds(3);

    private static readonly ConditionalWeakTable<Player, State> States = new();

    /// <summary>Applies the chain bonus if the spell follows a different one, and opens the window for the next.</summary>
    /// <param name="gladiator">The Magic Gladiator champion.</param>
    /// <param name="victim">The victim of the spell.</param>
    /// <param name="hit">The hit info.</param>
    /// <param name="spellNumber">The number of the spell which hit.</param>
    public static void OnSpellHit(Player gladiator, IAttackable victim, HitInfo hit, short spellNumber)
    {
        if (!gladiator.IsMobaClone)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var state = States.GetOrCreateValue(gladiator);

        var dealt = hit.HealthDamage + hit.ShieldDamage;   // 2026-12-04: the bonus follows the whole hit (life + shield)
        if (dealt > 0
            && now < state.ChainUntil
            && state.LastSpell != spellNumber
            && victim.IsAlive
            && !MobaTeams.AreAllies(gladiator, victim))
        {
            var bonus = (uint)Math.Max(1, dealt * ChainBonus);
            if (gladiator is not MobaBotPlayer)
            {
                gladiator.Logger.LogInformation("[MOBA-PASIVA] Impulso hibrido: hechizo {Spell} tras {Last}: {Damage} + {Bonus} extra (y -30 % de mana si el siguiente es distinto).", spellNumber, state.LastSpell, dealt, bonus);
            }

            _ = victim.ApplyPoisonDamageAsync(gladiator, bonus);
        }

        if (gladiator is not MobaBotPlayer && state.LastSpell != spellNumber)
        {
            gladiator.Logger.LogInformation("[MOBA-PASIVA] Impulso hibrido: ventana de 3 s abierta con el hechizo {Spell}; uno distinto cuesta -30 % de mana.", spellNumber);
        }

        state.LastSpell = spellNumber;
        state.ChainUntil = now + Window;
    }

    /// <summary>Returns the mana-cost multiplier for a spell the champion is about to cast: 0.70 if it follows a different spell within the window, otherwise 1.0.</summary>
    /// <param name="champion">The champion about to cast.</param>
    /// <param name="spellNumber">The number of the spell.</param>
    /// <returns>The multiplier.</returns>
    public static float SpellManaMultiplierFor(Player champion, short spellNumber)
        => States.TryGetValue(champion, out var state) && DateTime.UtcNow < state.ChainUntil && state.LastSpell != spellNumber ? SpellManaMultiplier : 1f;

    private sealed class State
    {
        public short LastSpell;

        public DateTime ChainUntil;
    }
}
