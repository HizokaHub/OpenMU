// <copyright file="AreaSkillAttackAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Skills;

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.PlugIns.Moba;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Views.World;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Action to attack with a skill which inflicts damage to an area of the current map of the player.
/// </summary>
public class AreaSkillAttackAction
{
    private const int UndefinedTarget = 0xFFFF;
    private const short ElectricSpikeSkillId = 65;

    private static readonly ConcurrentDictionary<AreaSkillSettings, FrustumBasedTargetFilter> FrustumFilters = new();

    /// <summary>
    /// Performs the skill by the player at the specified area. Additionally, to the target area, a target object can be specified.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="extraTargetId">The extra target identifier.</param>
    /// <param name="skillId">The skill identifier.</param>
    /// <param name="targetAreaCenter">The coordinates of the center of the target area.</param>
    /// <param name="rotation">The rotation in which the player is looking. It's not really relevant for the hitted objects yet, but for some directed skills in the future it might be.</param>
    /// <param name="hitImplicitlyForExplicitSkill">If set to <c>true</c>, hit implicitly for <see cref="SkillType.AreaSkillExplicitHits"/>.</param>
    public async ValueTask AttackAsync(Player player, ushort extraTargetId, ushort skillId, Point targetAreaCenter, byte rotation, bool hitImplicitlyForExplicitSkill = false)
    {
        var skillEntry = player.SkillList?.GetSkill(skillId);
        if (skillEntry?.Skill is not { } skill || skill.SkillType == SkillType.PassiveBoost)
        {
            return;
        }

        if (skill.SkillType != SkillType.Buff && skill.SkillType != SkillType.Regeneration)
        {
            if (player.GameContext.PlugInManager.GetPlugInPoint<ISpeedHackCheatCheckPlugIn>() is { } speedCheck)
            {
                var eventArgs = new SpeedHackCheckEventArgs();
                await speedCheck.AttackCheatCheckAsync(player, eventArgs).ConfigureAwait(false);
                if (eventArgs.IsCheatDetected)
                {
                    return;
                }
            }
        }

        if (!await player.TryConsumeForSkillAsync(skillEntry).ConfigureAwait(false))
        {
            return;
        }

        if (skill.SkillType is SkillType.AreaSkillAutomaticHits or SkillType.AreaSkillExplicitTarget or SkillType.Buff
            || (skill.SkillType is SkillType.AreaSkillExplicitHits && hitImplicitlyForExplicitSkill))
        {
            // todo: delayed automatic hits, like evil spirit, flame, triple shot... when hitImplicitlyForExplicitSkill = true.
            await this.PerformAutomaticHitsAsync(player, extraTargetId, targetAreaCenter, skillEntry!, skill, rotation).ConfigureAwait(false);
        }

        await player.ForEachWorldObserverAsync<IShowAreaSkillAnimationPlugIn>(p => p.ShowAreaSkillAnimationAsync(player, skill, targetAreaCenter, rotation), true).ConfigureAwait(false);
    }

    /// <summary>
    /// Hits like <see cref="AttackAsync"/> for a MOBA champion whose area skill arrived as a targeted skill and is already paid (the Rage Fighter's
    /// Dragon Roar and Phoenix Shot): the same hits as the area packet, which is what the duel bots use.
    /// </summary>
    /// <param name="player">The champion.</param>
    /// <param name="target">The aimed target.</param>
    /// <param name="skillEntry">The skill.</param>
    internal ValueTask PerformChampionHitsAsync(Player player, IAttackable target, SkillEntry skillEntry)
    {
        var targetId = target is IIdentifiable identifiable ? identifiable.GetId(player) : (ushort)UndefinedTarget;
        var rotation = (byte)(player.Position.GetAngleDegreeTo(target.Position) / 360.0 * 255.0);
        return this.PerformAutomaticHitsAsync(player, targetId, target.Position, skillEntry, skillEntry.Skill!, rotation);
    }

    private static bool AreaSkillSettingsAreDefault([NotNullWhen(true)] AreaSkillSettings? settings)
    {
        if (settings is null)
        {
            return true;
        }

        return !settings.UseDeferredHits
               && settings.DelayPerOneDistance <= TimeSpan.Zero
               && settings.MinimumNumberOfHitsPerTarget == 1
               && settings.MaximumNumberOfHitsPerTarget == 1
               && settings.MinimumNumberOfHitsPerAttack == 0
               && settings.MaximumNumberOfHitsPerAttack == 0
               && Math.Abs(settings.HitChancePerDistanceMultiplier - 1.0) <= 0.00001f;
    }

    private static IEnumerable<IAttackable> GetTargets(Player player, Point targetAreaCenter, Skill skill, byte rotation, ushort extraTargetId)
    {
        var isExtraTargetDefined = extraTargetId != UndefinedTarget;
        var extraTarget = isExtraTargetDefined ? player.GetObject(extraTargetId) as IAttackable : null;
        if (extraTarget is not null && IsChampionAttack(player, skill) && !MobaAreaTargets.CanHitAimed(player, extraTarget))
        {
            extraTarget = null;
        }

        // Aiming at an ally doesn't get around it: the areas of MU normal pass over allies.
        if (extraTarget is not null && MuNormal.MuNormalPvp.IsSparedAlly(player, extraTarget))
        {
            extraTarget = null;
        }

        player.Logger.LogDebug(
            "GetTargets: skill={Skill}, extraTargetId={ExtraTargetId}, extraTarget={ExtraTarget}", skill.Name, extraTargetId, extraTarget?.ToString() ?? "null");

        if (skill.SkillType == SkillType.AreaSkillExplicitTarget)
        {
            if (extraTarget?.CheckSkillTargetRestrictions(player, skill) is true
                && player.IsInRange(extraTarget.Position, skill.Range + 2)
                && !extraTarget.IsAtSafezone())
            {
                yield return extraTarget;
            }

            yield break;
        }

        // Include the explicit extra target if it's valid and in range
        if (extraTarget is not null
            && extraTarget.CheckSkillTargetRestrictions(player, skill)
            && player.IsInRange(extraTarget.Position, skill.Range + 2)
            && !extraTarget.IsAtSafezone())
        {
            yield return extraTarget;
        }

        foreach (var target in GetTargetsInRange(player, targetAreaCenter, skill, rotation))
        {
            // Skip the extra target if we already yielded it
            if (target.Id == extraTargetId)
            {
                continue;
            }

            yield return target;
        }
    }

    private static bool IsChampionAttack(Player player, Skill skill)
        => player.IsMobaClone && skill.SkillType is not (SkillType.Buff or SkillType.Regeneration);

    private static IEnumerable<IAttackable> GetTargetsInRange(Player player, Point targetAreaCenter, Skill skill, byte rotation)
    {
        var range = skill.AreaSkillSettings?.EffectRange > 0 ? skill.AreaSkillSettings.EffectRange : skill.Range;
        var isChampionAttack = IsChampionAttack(player, skill);
        var center = isChampionAttack && MobaAreaTargets.StartsAtCaster(skill) ? player.Position : targetAreaCenter;
        var targetsInRange = player.CurrentMap?
                    .GetAttackablesInRange(center, range)
                    .Where(a => a != player)
                    .Where(a => !a.IsAtSafezone())
                    .Where(a => a.IsActive())
            ?? [];

        if (skill.AreaSkillSettings is { UseFrustumFilter: true } areaSkillSettings)
        {
            var filter = FrustumFilters.GetOrAdd(areaSkillSettings, static s => new FrustumBasedTargetFilter(s.FrustumStartWidth, s.FrustumEndWidth, s.FrustumDistance, s.ProjectileCount > 0 ? s.ProjectileCount : 1));
            targetsInRange = targetsInRange.Where(a => filter.IsTargetWithinBounds(player, a, rotation));
        }

        if (skill.AreaSkillSettings is { UseTargetAreaFilter: true })
        {
            targetsInRange = targetsInRange.Where(a => a.GetDistanceTo(center) < skill.AreaSkillSettings.TargetAreaDiameter * 0.5f);
        }

        if (isChampionAttack)
        {
            // MOBA: every enemy inside the area, champions and summons included, and never an ally (see MobaAreaTargets).
            targetsInRange = targetsInRange.Where(a => MobaAreaTargets.CanHit(player, a) && MobaAreaTargets.IsInReach(player, skill, a));
        }
        else
        {
            if (!player.GameContext.Configuration.AreaSkillHitsPlayer)
            {
                targetsInRange = targetsInRange.Where(a => a is not Player);
            }

            targetsInRange = targetsInRange.Where(a => !MuNormal.MuNormalPvp.IsSparedAlly(player, a));

            // Exclude summoned monsters from implicit area attacks
            targetsInRange = targetsInRange.Where(target => target is not Monster { SummonedBy: not null });
        }

        targetsInRange = targetsInRange.Where(target => target.CheckSkillTargetRestrictions(player, skill));

        return targetsInRange;
    }

    private async ValueTask PerformAutomaticHitsAsync(Player player, ushort extraTargetId, Point targetAreaCenter, SkillEntry skillEntry, Skill skill, byte rotation)
    {
        if (player.Attributes is not { } attributes)
        {
            return;
        }

        if (attributes[Stats.IsStunned] > 0)
        {
            player.Logger.LogWarning("Probably Hacker - player {player} is attacking in stunned state", player);
            return;
        }

        if (attributes[Stats.IsAsleep] > 0)
        {
            player.Logger.LogWarning("Probably Hacker - player {player} is attacking in sleep state", player);
            return;
        }

        if (player.IsAtSafezone())
        {
            player.Logger.LogWarning("Probably Hacker - player {player} is attacking from safezone", player);
            return;
        }

        // Skills that move attacker to target (e.g., Twisting Slash, Death Stab) require a weapon
        if (skill.MovesToTarget && player.Attributes[Stats.EquippedWeaponCount] == 0)
        {
            return;
        }

        if (player.Attributes[Stats.AmmunitionConsumptionRate] > player.Attributes[Stats.AmmunitionAmount])
        {
            return;
        }

        bool isCombo = false;
        if (player.ComboState is { } comboState)
        {
            isCombo = await comboState.RegisterSkillAsync(skill).ConfigureAwait(false);
        }

        IAttackable? extraTarget = null;
        var targets = GetTargets(player, targetAreaCenter, skill, rotation, extraTargetId);
        Player? primaryChampion = null;
        if (IsChampionAttack(player, skill))
        {
            var found = targets.ToList();
            var aimed = extraTargetId != UndefinedTarget ? player.GetObject(extraTargetId) as IAttackable : null;
            primaryChampion = MobaAreaTargets.PrimaryChampionOf(found, aimed, targetAreaCenter);
            targets = found;
        }

        if (skill.AreaSkillSettings is not { } areaSkillSettings
            || AreaSkillSettingsAreDefault(areaSkillSettings))
        {
            // Just hit all targets once.
            foreach (var target in targets)
            {
                if (target.Id == extraTargetId)
                {
                    extraTarget = target;
                }

                await this.ApplySkillAsync(player, skillEntry, target, targetAreaCenter, isCombo, primaryChampion).ConfigureAwait(false);
            }
        }
        else
        {
            extraTarget = await this.AttackTargetsAsync(player, extraTargetId, targetAreaCenter, skillEntry, areaSkillSettings, targets, rotation, isCombo, primaryChampion).ConfigureAwait(false);
        }

        if (isCombo)
        {
            await player.ForEachWorldObserverAsync<IShowSkillAnimationPlugIn>(p => p.ShowComboAnimationAsync(player, extraTarget), true).ConfigureAwait(false);
        }
    }

    private async Task<IAttackable?> AttackTargetsAsync(Player player, ushort extraTargetId, Point targetAreaCenter, SkillEntry skillEntry, AreaSkillSettings areaSkillSettings, IEnumerable<IAttackable> targets, byte rotation, bool isCombo, Player? primaryChampion)
    {
        IAttackable? extraTarget = null;
        var attackCount = 0;
        var maxAttacks = areaSkillSettings.MaximumNumberOfHitsPerAttack == 0 ? int.MaxValue : areaSkillSettings.MaximumNumberOfHitsPerAttack;
        var minAttacks = areaSkillSettings.MinimumNumberOfHitsPerAttack == 0 ? maxAttacks : areaSkillSettings.MinimumNumberOfHitsPerAttack;
        var currentDelay = TimeSpan.Zero;

        var orderedTargets = targets.ToList();
        FrustumBasedTargetFilter? filter = null;
        var extraProjectiles = 0;
        var projectileCount = 1;
        var attackRounds = areaSkillSettings.MaximumNumberOfHitsPerTarget;

        if (areaSkillSettings is { UseFrustumFilter: true, ProjectileCount: > 1 })
        {
            // Order targets by distance to process nearest targets first
            orderedTargets.Sort((a, b) => player.GetDistanceTo(a).CompareTo(player.GetDistanceTo(b)));
            filter = FrustumFilters.GetOrAdd(areaSkillSettings, static s => new FrustumBasedTargetFilter(s.FrustumStartWidth, s.FrustumEndWidth, s.FrustumDistance, s.ProjectileCount));
            extraProjectiles += (int)player.Attributes![Stats.ExtraProjectiles];
            projectileCount = areaSkillSettings.ProjectileCount + extraProjectiles;
            attackRounds = 1; // One attack round per projectile
            maxAttacks = projectileCount;
            minAttacks = projectileCount;

            extraTarget = orderedTargets.FirstOrDefault(t => t.Id == extraTargetId);
            if (extraTarget is not null)
            {
                // In this case we just calculate the angle on server side, so that lags
                // or desynced positions may not have such a big impact
                var angle = (float)player.Position.GetAngleDegreeTo(extraTarget.Position);
                rotation = (byte)((angle / 360.0f) * 256.0f);
            }
        }

        // MU normal with the new formulas: a cast does the damage of one hit to each target, so that the skills can be compared.
        // The skills which hit several times still do, and share that damage between their hits.
        var shares = 1;
        var hitOnce = MuNormal.MuNormalBuffs.GetRules(player) is not null ? new HashSet<IAttackable>() : null;
        if (hitOnce is not null)
        {
            attackRounds = 1;
            shares = Math.Max(1, Math.Max(areaSkillSettings.MaximumNumberOfHitsPerTarget, areaSkillSettings.ProjectileCount));
        }

        // Process each projectile separately
        for (int projectileIndex = 0; projectileIndex < projectileCount; projectileIndex++)
        {
            if (attackCount >= maxAttacks)
            {
                break;
            }

            for (int attackRound = 0; attackRound < attackRounds; attackRound++)
            {
                if (attackCount >= maxAttacks)
                {
                    break;
                }

                foreach (var target in orderedTargets)
                {
                    if (attackCount >= maxAttacks)
                    {
                        break;
                    }

                    if (target.Id == extraTargetId)
                    {
                        extraTarget = target;
                    }

                    // Skip targets that have died in previous rounds
                    if (!target.IsAlive)
                    {
                        continue;
                    }

                    // For multiple projectiles, check if this specific projectile can hit the target
                    if (filter != null && !filter.IsTargetWithinBounds(player, target, rotation, projectileIndex, extraProjectiles))
                    {
                        continue; // This projectile cannot hit this target
                    }

                    if (hitOnce is not null && !hitOnce.Add(target))
                    {
                        continue;
                    }

                    double hitChance;
                    if (hitOnce is not null)
                    {
                        hitChance = 1.0;
                    }
                    else if (attackRound >= areaSkillSettings.MinimumNumberOfHitsPerTarget)
                    {
                        hitChance = Math.Pow(areaSkillSettings.HitChancePerDistanceMultiplier, player.GetDistanceTo(target));
                    }
                    else if (attackCount >= minAttacks)
                    {
                        hitChance = 0.5;
                    }
                    else
                    {
                        hitChance = 1.0;
                    }

                    if (hitChance < 1.0 && !Rand.NextRandomBool(hitChance))
                    {
                        continue;
                    }

                    var distanceDelay = areaSkillSettings.DelayPerOneDistance * player.GetDistanceTo(target);
                    var attackDelay = currentDelay + distanceDelay;
                    attackCount++;

                    if (attackDelay == TimeSpan.Zero)
                    {
                        // Check if target is still alive and in valid state before attacking
                        if (!target.IsAtSafezone() && target.IsActive())
                        {
                            await this.ApplySkillAsync(player, skillEntry, target, targetAreaCenter, isCombo, primaryChampion, 1.0 / shares).ConfigureAwait(false);
                            this.ApplyFurtherShares(player, skillEntry, target, targetAreaCenter, isCombo, primaryChampion, shares, areaSkillSettings.DelayBetweenHits);
                        }
                    }
                    else
                    {
                        // The most pragmatic approach is just spawning a Task for each hit.
                        // We have to see, how this works out in terms of performance.
                        _ = Task.Run(async () =>
                        {
                            await Task.Delay(attackDelay).ConfigureAwait(false);
                            if (!target.IsAtSafezone() && target.IsActive())
                            {
                                await this.ApplySkillAsync(player, skillEntry, target, targetAreaCenter, isCombo, primaryChampion, 1.0 / shares).ConfigureAwait(false);
                                this.ApplyFurtherShares(player, skillEntry, target, targetAreaCenter, isCombo, primaryChampion, shares, areaSkillSettings.DelayBetweenHits);
                            }
                        });
                    }

                    if (filter != null)
                    {
                        break;  // This projectile has hit, so we move on to the next projectile
                    }
                }

                currentDelay += areaSkillSettings.DelayBetweenHits;
            }
        }

        if (skillEntry.Skill?.Number == ElectricSpikeSkillId && attackCount > 0 && player.Attributes![Stats.NearbyPartyMemberCount] > 0
            && MuNormal.MuNormalBuffs.GetRules(player) is null)
        {
            foreach (var partyMember in player.Party?.PartyList.OfType<Player>().Where(m => m.Observers.Contains(player)) ?? [])
            {
                if (partyMember.Attributes is { } memberAttributes)
                {
                    memberAttributes[Stats.CurrentHealth] *= 0.8f;
                    memberAttributes[Stats.CurrentMana] *= 0.95f;
                }
            }
        }

        return extraTarget;
    }

    /// <summary>
    /// MU normal: the second and further hits of a skill which shares its damage between them. They only do damage;
    /// the effects of the skill come with the first one.
    /// </summary>
    private void ApplyFurtherShares(Player player, SkillEntry skillEntry, IAttackable target, Point targetAreaCenter, bool isCombo, Player? primaryChampion, int shares, TimeSpan delayBetweenHits)
    {
        if (shares <= 1)
        {
            return;
        }

        var interval = delayBetweenHits > TimeSpan.Zero ? delayBetweenHits : TimeSpan.FromMilliseconds(150);
        _ = Task.Run(async () =>
        {
            for (var hit = 1; hit < shares; hit++)
            {
                await Task.Delay(interval).ConfigureAwait(false);
                if (!target.IsAlive || target.IsAtSafezone() || !target.IsActive())
                {
                    return;
                }

                await this.ApplySkillAsync(player, skillEntry, target, targetAreaCenter, isCombo, primaryChampion, 1.0 / shares, false).ConfigureAwait(false);
            }
        });
    }

    private async ValueTask ApplySkillAsync(Player player, SkillEntry skillEntry, IAttackable target, Point targetAreaCenter, bool isCombo, Player? primaryChampion, double part = 1.0, bool withEffects = true)
    {
        skillEntry.ThrowNotInitializedProperty(skillEntry.Skill is null, nameof(skillEntry.Skill));
        var skill = skillEntry.Skill;

        if (skill.SkillType == SkillType.Buff)
        {
            await target.ApplyMagicEffectAsync(player, skillEntry).ConfigureAwait(false);
            return;
        }

        var share = MobaAreaTargets.ShareOf(target, primaryChampion);
        using var areaShare = MobaAreaTargets.UseShare(share);
        var hitInfo = await target.AttackByAsync(player, skillEntry, isCombo, share * part, skill.NumberOfHitsPerAttack > 1 ? false : null).ConfigureAwait(false);
        if (withEffects)
        {
            await target.TryApplyElementalEffectsAsync(player, skillEntry, hitInfo).ConfigureAwait(false);
        }

        for (int hit = 2; hit <= skill.NumberOfHitsPerAttack; hit++)
        {
            await target.AttackByAsync(player, skillEntry, isCombo, share * part, hit == skill.NumberOfHitsPerAttack).ConfigureAwait(false);
        }

        if (!withEffects)
        {
            return;
        }

        if (player.GameContext.PlugInManager.GetStrategy<short, IAreaSkillPlugIn>(skillEntry.Skill.Number) is { } strategy)
        {
            await strategy.AfterTargetGotAttackedAsync(player, target, skillEntry, targetAreaCenter, hitInfo).ConfigureAwait(false);
            return;
        }

        var baseSkill = skillEntry.GetBaseSkill();
        if (player.GameContext.PlugInManager.GetStrategy<short, IAreaSkillPlugIn>(baseSkill.Number) is { } baseSkillStrategy)
        {
            await baseSkillStrategy.AfterTargetGotAttackedAsync(player, target, skillEntry, targetAreaCenter, hitInfo).ConfigureAwait(false);
        }
    }
}