// <copyright file="MobaBotPlayer.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Collections.Concurrent;
using System.Threading;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.Offline;
using MUnique.OpenMU.Interfaces;

// Player has a `long MobaExperience` property that shadows the MobaExperience class name
// inside this subclass, so alias the class.
using MobaXp = MUnique.OpenMU.GameLogic.PlugIns.Moba.MobaExperience;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// A server-driven champion bot for MOBA balance testing. It is an
/// <see cref="OfflinePlayer"/> that carries a MOBA clone character; instead of the
/// mob-hunting MU-Helper AI it runs a tiny "walk to the nearest enemy champion and
/// cycle the loadout" brain, so real champion combat (damage, cooldowns, passives,
/// visual effects) can be observed in the <c>[MOBA-DMG]</c> log.
/// </summary>
public sealed partial class MobaBotPlayer : OfflinePlayer
{
    /// <summary>How often the brain of the bot thinks. The blows do not wait for it: they follow <see cref="MobaAttackRhythm"/>.</summary>
    private static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(280);

    private const int AcquireRangeTiles = 25;
    private const int PreferredRangeTiles = 2;

    private static readonly ConcurrentDictionary<MobaBotPlayer, byte> ActiveBots = new();

    /// <summary>How close (tiles) counts as "reached" a lane waypoint.</summary>
    private const float WaypointReachedTiles = 3f;

    /// <summary>Within this many tiles of an enemy turret the bot won't dive without allied creeps.</summary>
    private const int TurretDangerTiles = 9;

    /// <summary>How far (Y tiles) short of a live enemy front turret a bot must stop when it has no allied wave tanking that turret.</summary>
    private const int LaneLimitMargin = 8;

    /// <summary>A destination within this many tiles of my lane counts as "on the lane" for the advance limit.</summary>
    private const int LaneAffinityTiles = 14;

    /// <summary>With an allied wave, how far (Y tiles) PAST a live enemy front turret a bot may go - just enough to body it, never a free run to the base.</summary>
    private const int TurretBodyMargin = 3;

    /// <summary>An allied wave within this many tiles of the enemy nexus is what lets the bots siege it (the turret needs the wave within <see cref="TurretDangerTiles"/> + 3).</summary>
    private const int NexusWaveSupportTiles = 26;

    /// <summary>A team this many champion levels ahead stops camping the respawning enemies and takes the objectives, wave or not.</summary>
    private const double DominanceLevels = 5;

    /// <summary>Team death surplus over the enemy that also counts as dominance.</summary>
    private const int DominanceDeaths = 6;

    /// <summary>
    /// After this long both teams push the objective with the wave even when the game is even (2026-10-04): the 7th test game ran
    /// 65 minutes with no structure down because bots only besieged when «dominant».
    /// </summary>
    private static readonly TimeSpan LatePushAfter = TimeSpan.FromMinutes(30);

    private bool IsLateGame => MobaArena.Of(this).Elapsed >= LatePushAfter;

    /// <summary>An ally this close to (or farther than) a fight is worth walking to instead of fighting 1v2.</summary>
    private const double RegroupMaxTiles = 60;

    private static readonly TimeSpan RegroupBudget = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan RegroupCooldown = TimeSpan.FromSeconds(25);

    /// <summary>A regroup taken up again within this time is the same episode (same budget).</summary>
    private static readonly TimeSpan RegroupResumeWindow = TimeSpan.FromSeconds(8);

    /// <summary>How far (Y tiles) short of the enemy nexus a bot stands to hit it.</summary>
    private const int NexusStandOffTiles = 1;

    /// <summary>Hard no-go radius around the enemy nexus / spawn - bots never path in here (no diving the fountain for respawn kills).</summary>
    private const int FountainExclusionTiles = 18;

    /// <summary>Fixed structure anchors on the arena (must match <see cref="MobaStructureSpawner"/>).</summary>
    /// <summary>Gets the arena the bot plays on.</summary>
    private MobaMapVariant Variant => MobaMapVariant.Of(this.CurrentMap?.MapId ?? (ushort?)this.SelectedCharacter?.CurrentMap?.Number ?? MobaMapVariant.ClassicNumber);

    /// <summary>Gets the geometry of the arena the bot plays on.</summary>
    private MobaLayout Layout => MobaLayout.Of(this.Variant.Number);

    private Point BlueNexusAnchor => this.Layout.NexusOf(MobaTeam.Blue);

    private Point RedNexusAnchor => this.Layout.NexusOf(MobaTeam.Red);

    /// <summary>After an enemy champion hits it, the bot stays "in combat" (hunts champions, ignores creeps) for this long.</summary>
    private static readonly TimeSpan CombatMemory = TimeSpan.FromSeconds(5);

    /// <summary>How often each bot writes a [MOBA-AI] position/intent heartbeat line.</summary>
    private static readonly TimeSpan AiHeartbeat = TimeSpan.FromSeconds(4);

    /// <summary>An enemy champion within this many tiles is a fight worth entering.</summary>
    private const int EngageTiles = 12;

    /// <summary>Within this many tiles a fight is "point blank" - turning your back just feeds.</summary>
    private const int PointBlankTiles = 6;

    /// <summary>Need at least this much clearance from the nearest enemy to safely disengage.</summary>
    private const int BreakawayTiles = 4;

    /// <summary>Farthest a bot will chase a champion in Fight state before dropping back to farming.</summary>
    private const int PursueTiles = 18;

    // --- macro thresholds ---
    private const float RecallHpPct = 0.15f;
    private const float FightBailPct = 0.18f;
    private const float DominantPushHpPct = 0.5f;
    private const float RetreatRecoverPct = 0.55f;
    private const int RecallSafeTiles = 18;
    private const int RecallCancelTiles = 13;
    private const double DefendBehindLevels = 8;
    private static readonly TimeSpan RecallChannel = TimeSpan.FromMilliseconds(3500);

    /// <summary>
    /// Max tiles a bot relocates per tick. Player.MoveAsync is an INSTANT teleport, so
    /// without a cap a bot marching to a waypoint 50 tiles away would blink straight into
    /// the enemy spawn. ~3 tiles / 700 ms tick reads as fast walking.
    /// </summary>
    private const int MaxStepTiles = 3;

    private readonly MobaTeam _team;
    private readonly bool _isDummy;
    private Timer? _brain;
    private int _ticking;
    private long _lastTickStartMs;

    // Tick health (2026-11-25): how late the brains of the bots run when the server is busy (many duels at once). The gap is the time between two ticks that really ran
    // (280 ms when the server keeps up); a tick that finds the previous one still running is skipped and counted.
    private static long _tickCount;
    private static long _tickGapSumMs;
    private static long _tickSkipped;
    private static readonly long[] TickBuckets = new long[4];   // gap <= 350 ms, <= 500 ms, <= 1000 ms, longer

    /// <summary>Returns and resets the tick statistics of the bots: how many ticks ran, their mean gap in ms, how many were skipped, and the gaps by size.</summary>
    /// <returns>The statistics.</returns>
    public static (long Count, double MeanGapMs, long Skipped, long[] Buckets) TakeTickStats()
    {
        var count = Interlocked.Exchange(ref _tickCount, 0);
        var sum = Interlocked.Exchange(ref _tickGapSumMs, 0);
        var skipped = Interlocked.Exchange(ref _tickSkipped, 0);
        var buckets = new long[TickBuckets.Length];
        for (var i = 0; i < buckets.Length; i++)
        {
            buckets[i] = Interlocked.Exchange(ref TickBuckets[i], 0);
        }

        return (count, count > 0 ? (double)sum / count : 0, skipped, buckets);
    }
    private int _skillCursor;
    private readonly Dictionary<short, DateTime> _lastSkillUseUtc = new();

    /// <summary>Until when each attack of the Blade Knight family cannot be cast again (<see cref="MobaCastPace"/>).</summary>
    private readonly Dictionary<short, DateTime> _pacedUntilUtc = new();
    private DateTime _nextKiteUtc;
    private DateTime _nextBlinkUtc;
    private DateTime _manaConserveUntilUtc;
    private DateTime _nextDevelopUtc;
    private DateTime _comboResetUtc;
    private DateTime _combatUntilUtc;
    private DateTime _recallStartUtc;
    private DateTime _holdUntilUtc;
    private bool _isDominant;
    private int _developSkillCursor;
    private int _comboStep;
    private short _lastComboSkill;
    private Player? _aggressor;
    private DateTime _nextUtilityUtc;
    private DateTime _nextWardUtc;
    private BotState _state = BotState.Lane;
    private Point _homeSpawn;
    private IReadOnlyList<Point> _lane = Array.Empty<Point>();
    private int _laneIndex;
    private int _laneNo = MobaLayout.MidLane;
    private int _laneOffset;
    private MobaBotRole _role = MobaBotRole.Lane;
    private DateTime _lastGankLogUtc;
    private MobaObjectiveCall? _objective;

    // --- [MOBA-AI] observability heartbeat ---
    private DateTime _nextAiHeartbeatUtc;
    private DateTime _lastCombatSeenUtc;
    private DateTime _stateEnteredUtc;
    private float _recallHpPctAtStart;
    private Point _lastHeartbeatPos;
    private string? _lastClampReason;
    private string? _lastEngageNote;

    /// <summary>Initializes a new instance of the <see cref="MobaBotPlayer"/> class.</summary>
    /// <param name="gameContext">The game context.</param>
    /// <param name="team">The team the bot fights for.</param>
    /// <param name="isDummy">
    /// When <c>true</c> the bot never moves and never attacks - it just stands at its spawn
    /// and keeps itself topped up, so a tester can pound on it and watch the damage log.
    /// </param>
    public MobaBotPlayer(IGameContext gameContext, MobaTeam team, bool isDummy = false)
        : base(gameContext)
    {
        this._team = team;
        this._isDummy = isDummy;
    }

    /// <inheritdoc />
    public override bool RespawnAndContinue => true;

    /// <summary>Gets a value indicating whether this bot is a stationary training dummy.</summary>
    public bool IsDummy => this._isDummy;

    /// <summary>Gets a snapshot of the currently active bots.</summary>
    public static IReadOnlyCollection<MobaBotPlayer> All => ActiveBots.Keys.ToList();

    /// <summary>
    /// Spawns the bot into the arena on its clone character and starts the brain.
    /// </summary>
    /// <param name="account">A shared throwaway account (persistence is suppressed).</param>
    /// <param name="clone">The clone character (built by <see cref="MobaCloneFactory.BuildForClassAsync"/>).</param>
    /// <param name="spawn">Where to place the bot.</param>
    /// <returns><c>true</c> on success.</returns>
    public async ValueTask<bool> StartMobaAsync(Account account, Character clone, Point spawn, int laneOffset = 0, int lane = MobaLayout.MidLane, MobaBotRole role = MobaBotRole.Lane)
    {
        try
        {
            this.Account = account;
            this.SuppressPersistence = true;
            this.IsMobaClone = true;
            this.MobaLevel = 1;
            this.MobaExperience = 0;
            this.MobaSkillPoints = 1;
            this.MobaBuffPoints = 0;
            this.MobaSkillCooldowns.Clear();
            this.MobaSkillGraceEnds.Clear();

            clone.PositionX = spawn.X;
            clone.PositionY = spawn.Y;

            await this.PlayerState.TryAdvanceToAsync(GameLogic.PlayerState.LoginScreen).ConfigureAwait(false);
            await this.PlayerState.TryAdvanceToAsync(GameLogic.PlayerState.Authenticated).ConfigureAwait(false);
            await this.PlayerState.TryAdvanceToAsync(GameLogic.PlayerState.CharacterSelection).ConfigureAwait(false);

            await this.GameContext.AddPlayerAsync(this).ConfigureAwait(false);
            await this.SetSelectedCharacterAsync(clone).ConfigureAwait(false);

            // Full HP/mana BEFORE entering the world: ClientReadyAfterMapChangeAsync adds
            // the bot to the map and marks it alive, and observers snapshot it then - a
            // 0-HP bot at that moment renders as a corpse / not at all.
            MobaCloneFactory.OnCloneAttached(this);

            if (this._isDummy && this.Attributes is { } dummyAttr)
            {
                // No shield on a training dummy: every hit lands fully on HP (classic PvP
                // split), so the tester reads the raw skill damage in the [MOBA-DMG] log.
                dummyAttr.AddElement(new SimpleElement(-dummyAttr[Stats.MaximumShield], AggregateType.AddRaw), Stats.MaximumShield);
                dummyAttr[Stats.CurrentShield] = 0;
            }

            await this.ClientReadyAfterMapChangeAsync().ConfigureAwait(false);

            MobaTeams.Set(this, this._team);
            this.HuntingOrigin = spawn;
            this._homeSpawn = spawn;
            this._laneNo = Math.Clamp(lane, 0, MobaLayout.LaneCount - 1);
            this._role = role;
            this._lane = MobaWaveSpawner.LaneWaypointsFor(this.Variant.Number, this._team, this._laneNo);
            this._laneIndex = 0;
            this._laneOffset = Math.Clamp(laneOffset, -3, 3);

            // Bots skip SelectCharacterAction, so wire the champion-death handler here
            // (kill / assist EXP + K/D/A counters). RespawnAtAsync already snaps the bot
            // back to its lane start.
            this.Died += this.OnBotChampionDied;

            ActiveBots.TryAdd(this, 0);
            this._brain = new Timer(_ => this.SafeTickAsync(), null, TickInterval, PulseInterval);
            this.Logger.LogInformation("[MOBA-BOT] '{Name}' ({Team}) spawned at {Pos}.", clone.Name, this._team, spawn);
            return true;
        }
        catch (Exception ex)
        {
            this.Logger.LogError(ex, "[MOBA-BOT] failed to start bot '{Name}'.", clone.Name);
            return false;
        }
    }

    /// <summary>
    /// Turns a started bot into the game master of the headless duel jobs: it stands where it is without a brain and no clean-up of the bots of the arena removes it.
    /// </summary>
    internal async ValueTask BecomeHostAsync()
    {
        ActiveBots.TryRemove(this, out _);
        if (this._brain is { } brain)
        {
            this._brain = null;
            await brain.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public override async ValueTask StopAsync()
    {
        ActiveBots.TryRemove(this, out _);
        if (this._brain is { } brain)
        {
            this._brain = null;
            await brain.DisposeAsync().ConfigureAwait(false);
        }

        MobaTeams.Clear(this);
        await base.StopAsync().ConfigureAwait(false);
    }

    /// <summary>Stops and removes every active bot of an arena.</summary>
    /// <param name="map">The arena map; bots which are on no map are removed too.</param>
    /// <returns>The number of bots removed.</returns>
    public static async ValueTask<int> ClearAllAsync(GameMap? map)
    {
        var bots = ActiveBots.Keys.Where(b => b.CurrentMap is null || ReferenceEquals(b.CurrentMap, map)).ToList();
        foreach (var bot in bots)
        {
            try
            {
                await bot.StopAsync().ConfigureAwait(false);
            }
            catch
            {
                // best effort
            }
        }

        return bots.Count;
    }

    /// <inheritdoc />
    protected override void StartIntelligence()
    {
        // The bot runs its own brain (StartMobaAsync); no mob-hunting MU-Helper.
    }

    /// <inheritdoc />
    public override async ValueTask RespawnAtAsync(MUnique.OpenMU.DataModel.Configuration.ExitGate gate)
    {
        // The engine respawns offline players at the map's spawn gate (far corner of the
        // arena). Snap the bot straight back to its brawl spot so the fight stays put.
        await base.RespawnAtAsync(gate).ConfigureAwait(false);
        try
        {
            this._laneIndex = 0; // restart the lane march from our creep spawn
            // Fresh start: drop any stale combat memory / target so the bot laves cleanly
            // instead of flip-flopping Fight<->Lane chasing a ghost from its last life.
            this._combatUntilUtc = default;
            this._aggressor = null;
            this._objective = null;
            this._state = BotState.Lane;
            this._recallStartUtc = default;
            this._comboStep = 0;
            await this.MoveAsync(this._homeSpawn).ConfigureAwait(false);
        }
        catch
        {
            // best effort
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "VSTHRD100:Avoid async void methods", Justification = "Timer callback.")]
    private async void SafeTickAsync()
    {
        if (Interlocked.Exchange(ref this._ticking, 1) == 1)
        {
            if (DateTime.UtcNow >= this._nextThinkUtc)
            {
                Interlocked.Increment(ref _tickSkipped);
            }

            return;
        }

        var now = DateTime.UtcNow;
        if (now < this._nextThinkUtc)
        {
            try
            {
                await this.PulseAttackAsync(now).ConfigureAwait(false);
                await this.PulseWalkAsync().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                this.Logger.LogWarning(ex, "[MOBA-BOT] attack pulse error.");
            }
            finally
            {
                Interlocked.Exchange(ref this._ticking, 0);
            }

            return;
        }

        // Like the attack clock, the thoughts are scheduled from the scheduled time of the last one: every 280 ms on average, whatever the timer does.
        this._nextThinkUtc = (now - this._nextThinkUtc > MobaAttackRhythm.MaxCarry ? now : this._nextThinkUtc) + TickInterval;
        this._engagedTarget = null;
        this._walkGoal = null;
        var nowMs = Environment.TickCount64;
        if (this._lastTickStartMs != 0)
        {
            var gap = nowMs - this._lastTickStartMs;
            Interlocked.Increment(ref _tickCount);
            Interlocked.Add(ref _tickGapSumMs, gap);
            Interlocked.Increment(ref TickBuckets[gap <= 350 ? 0 : gap <= 500 ? 1 : gap <= 1000 ? 2 : 3]);
        }

        this._lastTickStartMs = nowMs;
        try
        {
            await this.TickAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            this.Logger.LogWarning(ex, "[MOBA-BOT] tick error.");
        }
        finally
        {
            Interlocked.Exchange(ref this._ticking, 0);
        }
    }

    private async ValueTask TickAsync()
    {
        if (this.SelectedCharacter is null || this.CurrentMap is not { } map)
        {
            return;
        }

        // A duelist (MobaDuel) does nothing until it has an opponent, then runs only the fight logic (no macro brain, no pre-match wait).
        if (this.DuelMode)
        {
            if (this.DuelOpponent is not null)
            {
                await this.TickDuelAsync(map).ConfigureAwait(false);
            }

            return;
        }

        // The match has not started: bots stand still until the countdown is over.
        if (MobaArena.Of(map).IsPreMatch)
        {
            return;
        }

        // Spend earned points even while dead / respawning, so a bot on the losing team
        // that barely lives still keeps its level's worth of stats and skill ranks.
        if (!this._isDummy)
        {
            await this.DevelopIfDueAsync().ConfigureAwait(false);
        }

        if (!this.IsAlive)
        {
            return;
        }

        if (this._isDummy)
        {
            // Training dummy: never move, never attack. Keep HP/mana/shield full so it
            // survives an endless barrage and the tester can read sustained DPS.
            if (this.Attributes is { } a)
            {
                a[Stats.CurrentHealth] = a[Stats.MaximumHealth];
                a[Stats.CurrentMana] = a[Stats.MaximumMana];
                a[Stats.CurrentShield] = a[Stats.MaximumShield];
            }

            return;
        }

        if (this.Attributes?[Stats.IsStunned] > 0 || this.Attributes?[Stats.IsFrozen] > 0)
        {
            return;
        }

        var pos = this.Position;
        var now = DateTime.UtcNow;

        // Standing still for the teleport scroll channel (it breaks when the bot moves or is hit).
        if (now < this._holdUntilUtc && MobaRecall.IsChanneling(this))
        {
            return;
        }

        MobaBotObjectives.Tick(map);

        // A finish under a turret goes on while it pays off; otherwise getting out of a turret comes before anything else the bot could do.
        if (await this.TryContinueDiveAsync(map, now).ConfigureAwait(false)
            || await this.TryGetOutOfTurretAsync(map, now).ConfigureAwait(false))
        {
            return;
        }

        var ctx = this.BuildContext(map, pos, now);
        // Dominant by levels, or by a big death surplus (a team that keeps killing a respawning enemy without levelling past it).
        this._isDominant = ctx.AllyAvgLevel - ctx.EnemyAvgLevel >= DominanceLevels || ctx.DeathDeficit <= -DominanceDeaths || IsLateGame;
        if (await this.TickEconomyAsync(ctx).ConfigureAwait(false))
        {
            return;
        }

        await this.TickUtilityAsync(ctx).ConfigureAwait(false);

        // --- macro state machine ---------------------------------------------------------
        var prevState = this._state;
        this._state = this.DecideState(ctx);

        if (this._role == MobaBotRole.Jungle)
        {
            this.JungleTelemetry(ctx, prevState);
        }

        if (this._state != prevState)
        {
            var heldFor = this._stateEnteredUtc == default ? 0.0 : (now - this._stateEnteredUtc).TotalSeconds;
            this._stateEnteredUtc = now;
            MobaLog.Detail(this).LogInformation(
                "[MOBA-AI] {Name} {From}({Held:F1}s)->{To} @ {X},{Y} hp={Hp:P0} | enemyNear={En}(nearest {NearDist:F0}t) allyNear={Al} inCombat={Ic} allyPow={AllyPow:F0} enemyPow={EnemyPow:F0} allyLv={AllyLv:F1} enemyLv={EnemyLv:F1} deadAllies={Dead} frontStruct={Struct} waveFront={Wave} alliedCreeps={Creeps}",
                this.Name,
                prevState,
                heldFor,
                this._state,
                pos.X,
                pos.Y,
                ctx.HpPct,
                ctx.EnemyChampsNear.Count,
                ctx.EnemyChampsInRange.Count == 0 ? 999 : ctx.EnemyChampsInRange.Min(e => e.GetDistanceTo(pos)),
                ctx.AllyChampsNear.Count,
                ctx.InCombat,
                ctx.AllyPower,
                ctx.EnemyPower,
                ctx.AllyAvgLevel,
                ctx.EnemyAvgLevel,
                ctx.AllyDeadCount,
                ctx.FrontEnemyStructure is { } fs ? $"{fs.Position.X},{fs.Position.Y}" : "none",
                ctx.WaveAtFront,
                ctx.AlliedCreepsAtPos);
        }

        // Throttled heartbeat: where the bot is and what it intends, even when the state
        // is not changing (this is how "stands under the turret waiting" shows up).
        if (now >= this._nextAiHeartbeatUtc)
        {
            this._nextAiHeartbeatUtc = now + AiHeartbeat;
            var movedTiles = pos.EuclideanDistanceTo(this._lastHeartbeatPos);
            var idleFor = MobaCombatLog.InCombat(this, TimeSpan.FromSeconds(1)) || this._lastCombatSeenUtc == default ? 0.0 : (now - this._lastCombatSeenUtc).TotalSeconds;
            if (MobaCombatLog.InCombat(this, TimeSpan.FromSeconds(2)))
            {
                this._lastCombatSeenUtc = now;
            }

            // One-word intent derived from state (readable macro trace).
            var intent = this._state switch
            {
                BotState.Lane => "farm/hold-lane",
                BotState.Fight => "fight-champion",
                BotState.GroupPush => "push-objective",
                BotState.DefendBase => "defend-base",
                BotState.DefendNexus => "defend-nexus",
                BotState.Retreat => "retreat",
                BotState.Recalling => "recall",
                BotState.Regroup => "regroup",
                BotState.Objective => this._objective is { Engaged: false } ? "objective-gather" : "objective-fight",
                _ => "?",
            };

            // Overextension: sitting in the enemy half with no ally nearby and no vision cover.
            var myTeam = MobaTeams.GetTeam(this);
            var inEnemyHalf = myTeam == MobaTeam.Blue ? pos.Y > 134 : pos.Y < 122;
            var overextended = inEnemyHalf && ctx.AllyChampsNear.Count <= 1 && this._state is not BotState.Retreat and not BotState.Recalling;

            MobaLog.Detail(this).LogInformation(
                "[MOBA-AI] {Name} @ {X},{Y} state={State} intent={Intent} hp={Hp:P0} moved={Moved:F1}t/{Beat}s idle~{Idle:F0}s enemyNear={En} allyNear={Al}{Over}",
                this.Name,
                pos.X,
                pos.Y,
                this._state,
                intent,
                ctx.HpPct,
                movedTiles,
                (int)AiHeartbeat.TotalSeconds,
                idleFor,
                ctx.EnemyChampsNear.Count,
                ctx.AllyChampsNear.Count,
                overextended ? " OVEREXTENDED" : string.Empty);

            if (movedTiles < 1.0 && idleFor > 5.0 && this._captureIndex < 0 && this._state is BotState.Lane or BotState.GroupPush or BotState.Fight)
            {
                this.Logger.LogWarning(
                    "[MOBA-AI] {Name} IDLE {Idle:F0}s @ {X},{Y} state={State} - not moving, not fighting",
                    this.Name,
                    idleFor,
                    pos.X,
                    pos.Y,
                    this._state);
            }

            this._lastHeartbeatPos = pos;
        }

        // Every bot captures a totem or fountain it passes close to while it walks to a push, a gathering or an ally (not while it fights a boss).
        if ((this._state is BotState.GroupPush or BotState.Regroup || (this._state == BotState.Objective && this._objective is { Engaged: false }))
            && await this.TryCaptureAsync(ctx, CaptureDetourPassing).ConfigureAwait(false))
        {
            return;
        }

        switch (this._state)
        {
            case BotState.Recalling:
                await this.TickRecallAsync(ctx).ConfigureAwait(false);
                return;
            case BotState.Retreat:
                await this.TickRetreatAsync(ctx).ConfigureAwait(false);
                return;
            case BotState.DefendBase:
                await this.TickDefendAsync(ctx).ConfigureAwait(false);
                return;
            case BotState.DefendNexus:
                await this.TickDefendNexusAsync(ctx).ConfigureAwait(false);
                return;
            case BotState.Regroup:
                await this.WalkTowardAsync(this._regroupPoint).ConfigureAwait(false);
                return;
            case BotState.Objective:
                await this.TickObjectiveAsync(ctx).ConfigureAwait(false);
                return;
            case BotState.Fight:
                await this.TickFightAsync(ctx).ConfigureAwait(false);
                return;
            case BotState.GroupPush:
                await this.TickPushAsync(ctx).ConfigureAwait(false);
                return;
            default:
                await this.TickLaneAsync(ctx).ConfigureAwait(false);
                return;
        }
    }

    // ==================================================================================
    //  Macro brain
    // ==================================================================================
    private DateTime _nextAegisDiagUtc;

    private bool _losingTeam;

    private Point _regroupPoint;

    private DateTime _regroupStartUtc;

    private DateTime _regroupCooldownUtc;

    private DateTime _regroupLastUtc;

    /// <summary>The running regroup is a walk away from a larger group (not a walk to join an ally's fight).</summary>
    private bool _regroupOutnumbered;

    private IAttackable? _focus;

    private enum BotState
    {
        Objective,
        Lane,
        Fight,
        GroupPush,
        DefendBase,
        DefendNexus,
        Retreat,
        Recalling,
        Regroup,
    }

    private readonly record struct BotContext(
        GameMap Map,
        Point Pos,
        DateTime Now,
        float HpPct,
        List<Player> EnemyChampsInRange,
        List<Player> AllyChampsNear,
        List<Player> EnemyChampsNear,
        double AllyPower,
        double EnemyPower,
        double AllyAvgLevel,
        double EnemyAvgLevel,
        int AllyDeadCount,
        bool InCombat,
        Player? Aggressor,
        NPC.Monster? FrontEnemyStructure,
        bool AlliedCreepsAtPos,
        bool WaveAtFront,
        int DeathDeficit,
        List<Player> AllAllies,
        List<Player> AllEnemies);

    private BotContext BuildContext(GameMap map, Point pos, DateTime now)
    {
        var attackRange = Math.Max(2, this.GetMeleeAttackRange());

        var enemiesInAcquire = map.GetAttackablesInRange(pos, AcquireRangeTiles)
            .Where(a => a.IsAlive && !ReferenceEquals(a, this) && MobaTeams.AreEnemies(this, a) && !MobaCommanderBody.IsParked(a))
            .ToList();

        var enemyChampsInRange = enemiesInAcquire.OfType<Player>()
            .Where(p => p is not MobaBotPlayer { IsDummy: true })
            .ToList();

        // Everyone in the match, split by side and by "near me" (a local fight radius).
        var everyone = this.MapChampions(map)
            .Where(p => p is not MobaBotPlayer { IsDummy: true } && !MobaCommanderBody.IsParked(p))
            .ToList();
        var myTeam = MobaTeams.GetTeam(this);
        var allies = everyone.Where(p => !ReferenceEquals(p, this) && MobaTeams.GetTeam(p) == myTeam).ToList();
        var enemies = everyone.Where(p => MobaTeams.AreEnemies(this, p)).ToList();

        const double LocalFightTiles = 18;
        var allyNear = allies.Where(p => p.IsAlive && p.GetDistanceTo(pos) <= LocalFightTiles).Append(this).ToList();
        var enemyNear = enemies.Where(p => p.IsAlive && p.GetDistanceTo(pos) <= LocalFightTiles).ToList();

        var recentAttackers = MobaCombatLog.RecentAttackersOf(this, CombatMemory);
        var aggressor = recentAttackers.OfType<Player>()
            .FirstOrDefault(p => p.IsAlive && MobaTeams.AreEnemies(this, p) && p is not MobaBotPlayer { IsDummy: true });
        if (aggressor is not null)
        {
            this._combatUntilUtc = now + CombatMemory;
            this._aggressor = aggressor;
        }

        // The FRONT enemy objective: the live enemy structure nearest to mid (turret before
        // nexus), not just whatever the bot is standing next to.
        var frontEnemyStructure = this.FrontEnemyObjective(map);

        var alliedCreepsAtPos = map.GetAttackablesInRange(pos, TurretDangerTiles + 2)
            .OfType<NPC.Monster>()
            .Any(m => !MobaStructures.IsStructure(m) && MobaTeams.AreAllies(this, m));

        // A friendly wave is at the front objective (needed to actually push a turret).
        var waveAtFront = frontEnemyStructure is { } fs
            && map.GetAttackablesInRange(fs.Position, MobaStructures.GetStructureType(fs) == MobaStructureType.Nexus ? NexusWaveSupportTiles : TurretDangerTiles + 3)
                .OfType<NPC.Monster>()
                .Any(m => !MobaStructures.IsStructure(m) && MobaTeams.AreAllies(this, m));

        var a = this.Attributes;
        var hpPct = a is null ? 1f : Math.Clamp(a[Stats.CurrentHealth] / Math.Max(1f, a[Stats.MaximumHealth]), 0f, 1f);

        return new BotContext(
            map,
            pos,
            now,
            hpPct,
            enemyChampsInRange,
            allyNear,
            enemyNear,
            Power(allyNear),
            Power(enemyNear),
            allies.Append(this).Average(p => p.MobaLevel),
            enemies.Count > 0 ? enemies.Average(p => p.MobaLevel) : this.MobaLevel,
            allies.Count(p => !p.IsAlive),
            now < this._combatUntilUtc,
            this._aggressor,
            frontEnemyStructure,
            alliedCreepsAtPos,
            waveAtFront,
            allies.Append(this).Sum(p => p.MobaDeaths) - enemies.Sum(p => p.MobaDeaths),
            allies.Where(p => p.IsAlive).ToList(),
            enemies.Where(p => p.IsAlive).ToList());

        static double Power(IEnumerable<Player> champs) => champs.Sum(p =>
        {
            var aa = p.Attributes;
            var hp = aa is null ? 1f : Math.Clamp(aa[Stats.CurrentHealth] / Math.Max(1f, aa[Stats.MaximumHealth]), 0f, 1f);
            return Math.Max(1, p.MobaLevel) * (0.4 + (0.6 * hp));
        });
    }

    private BotState DecideState(BotContext c)
    {
        // Already channelling a recall: keep it unless an enemy champion gets close
        // (cancel -> retreat) or it is done.
        if (this._state == BotState.Recalling)
        {
            if (c.EnemyChampsNear.Any(e => e.GetDistanceTo(c.Pos) <= RecallCancelTiles) || this.IsHuntedByJungle(c))
            {
                MobaLog.Detail(this).LogInformation(
                    "[MOBA-AI] {Name} recall INTERRUPTED @ {X},{Y} - enemy within {Tiles}t, retreating",
                    this.Name,
                    c.Pos.X,
                    c.Pos.Y,
                    RecallCancelTiles);
                this._recallStartUtc = default;
                return BotState.Retreat;
            }

            return BotState.Recalling;
        }

        // The nearest enemy champion that actually matters right now.
        var nearestEnemyDist = c.EnemyChampsInRange.Count == 0
            ? double.MaxValue
            : c.EnemyChampsInRange.Min(e => e.GetDistanceTo(c.Pos));

        // "committed" = we are trading blows AND an enemy is close enough that turning our
        // back just feeds. You finish the trade / peel - you do not run while being hit.
        var committed = c.InCombat && nearestEnemyDist <= PointBlankTiles;

        // A fight worth entering: an enemy champ is genuinely in engage range, OR we are
        // already trading and one is still within reach. Stale combat memory with nobody
        // around does NOT count (that was the Fight<->Lane flip-flop).
        var forcedFight = nearestEnemyDist <= EngageTiles
            || (c.InCombat && nearestEnemyDist <= AcquireRangeTiles);

        // Critically low and able to break away -> get out. If already safe, recall.
        if (c.HpPct <= RecallHpPct && !committed)
        {
            return this.IsSafeSpot(c) && !this.IsHuntedByJungle(c) ? BotState.Recalling : BotState.Retreat;
        }

        // A jungler hurt by the camps goes home to heal before it dies to a monster (nobody is hunting it).
        if (this._role == MobaBotRole.Jungle && c.HpPct <= JungleRecallHpPct && !committed && !c.EnemyChampsNear.Any())
        {
            return this.IsSafeSpot(c) && !this.IsHuntedByJungle(c) ? BotState.Recalling : BotState.Retreat;
        }

        // Enough gold for the next upgrade and nobody around: recall to the shop.
        if (!committed && !c.InCombat && c.EnemyChampsNear.Count == 0 && !MobaBotEconomy.IsAtShop(this)
            && this.IsSafeSpot(c) && MobaBotEconomy.WantsShopTrip(this))
        {
            this.Logger.LogInformation("[MOBA-BOT-ECON] \"{Name}\" recalls to shop with {Gold} gold.", this.Name, this.Money);
            return BotState.Recalling;
        }

        // An enemy champion is hitting our nexus: whoever can get there (respawned, recalled, or still near the base) goes
        // and kills it instead of walking back to the lane. Losing the nexus loses the match, so this beats everything below.
        if (c.HpPct > RecallHpPct && this.NexusAttacker(c) is not null)
        {
            return BotState.DefendNexus;
        }

        // Team is being run over: play defence at our own turret, never walk out to feed.
        // Also when we are being farmed: 3+ more team deaths than the enemy (2+ with a level deficit) -> turtle at
        // our turret and farm the waves; leave it once the gap closes to 1 (hysteresis, no flip-flop).
        var levelDeficit = c.EnemyAvgLevel - c.AllyAvgLevel;
        this._losingTeam = this._losingTeam
            ? c.DeathDeficit > 1
            : c.DeathDeficit >= 3 || (c.DeathDeficit >= 2 && levelDeficit >= 1);
        if (!IsLateGame && (levelDeficit >= DefendBehindLevels || this._losingTeam))
        {
            // 2026-10-17: a losing team no longer waits under its turret all game (it spent 76 % of a 30 minute game there). It only falls back
            // to the turret when the enemy is coming (and fights if it is not outgunned there); with nobody around it keeps farming and
            // pushing its lane like any other team - the lane limit already keeps it short of a live enemy turret without a wave.
            if (forcedFight && c.HpPct > FightBailPct && c.EnemyPower <= c.AllyPower * 1.3)
            {
                return BotState.Fight;
            }

            if (this.EnemyComing(c))
            {
                return BotState.DefendBase;
            }
        }

        // Two-plus allies dead -> don't START anything new; but if we're already committed,
        // fight it out (running is worse).
        if (c.AllyDeadCount >= 2 && !committed)
        {
            return BotState.Lane;
        }

        if (committed)
        {
            // Only bail a committed fight if we're nearly dead AND can actually disengage
            // (no enemy in melee). Losing a team-mate / a bad power ratio is NOT a reason
            // to turn around mid-trade.
            if (c.HpPct <= FightBailPct && nearestEnemyDist > BreakawayTiles)
            {
                return BotState.Retreat;
            }

            return BotState.Fight;
        }

        // The team called a jungle objective (Kundun, Selupan, ...) and I am one of the bots that go. A fight with enemy champions
        // (forcedFight) comes first, like everything above.
        if (!forcedFight && c.HpPct >= ObjectiveMinHp && MobaBotObjectives.AssignmentOf(this) is { } call)
        {
            this._objective = call;
            return BotState.Objective;
        }

        // Far ahead: keep the pressure on the objective instead of trading with enemies that respawn right in front of it.
        if (this._isDominant && c.FrontEnemyStructure is not null && c.HpPct >= DominantPushHpPct && this._role != MobaBotRole.Jungle)
        {
            return BotState.GroupPush;
        }

        // Fight together: walk to an ally who is already in a fight, or wait for the ally instead of starting a 1v2.
        if (!committed && c.HpPct > FightBailPct + 0.2f && this.TryRegroup(c, forcedFight) is { } regroupAt)
        {
            this._regroupPoint = regroupAt;
            return BotState.Regroup;
        }

        if (forcedFight)
        {
            // Not yet locked in: we can still decline a clearly lost fight and keep farming.
            if (c.EnemyPower > c.AllyPower * 1.4 && c.HpPct < 0.6)
            {
                return BotState.Lane;
            }

            return BotState.Fight;
        }

        // Nobody to fight: push the front objective as long as we have creeps with us (at
        // an allied wave has actually reached the enemy structure (NOT just "creeps next to
        // me at my own spawn" - that sent bots marching across the map at match start), and
        // we are close enough to it to be part of that push, and not badly behind.
        if (c.FrontEnemyStructure is { } push
            && this._role != MobaBotRole.Jungle
            && c.WaveAtFront
            && push.GetDistanceTo(c.Pos) <= 28
            && c.AllyAvgLevel >= c.EnemyAvgLevel - 3
            && !c.EnemyChampsNear.Any())
        {
            return BotState.GroupPush;
        }

        return BotState.Lane;
    }

    /// <summary>
    /// Where to walk to fight together with an ally, or <see langword="null"/>: (a) an ally in a fight with an enemy champion
    /// that I am not part of yet -> join it; (b) I would start a fight with more enemies than allies near me while an ally is
    /// further away -> go to that ally first. Limited to <see cref="RegroupBudget"/> per episode, then a cooldown, so it can
    /// never stall a bot.
    /// </summary>
    private Point? TryRegroup(BotContext c, bool forcedFight)
    {
        var now = c.Now;
        if (now < this._regroupCooldownUtc)
        {
            return null;
        }

        // The jungler is the one that ganks: it comes from farther away and keeps walking longer (from level 3 on).
        var gank = this._role == MobaBotRole.Jungle && this.MobaLevel >= GankMinLevel;
        var maxTiles = gank ? GankMaxTiles : RegroupMaxTiles;
        var budget = gank ? GankBudget : RegroupBudget;
        var cooldown = gank ? GankCooldown : RegroupCooldown;
        if (this._role == MobaBotRole.Jungle && !gank)
        {
            return null;
        }

        Point? target = null;
        var joinable = c.AllAllies
            .Where(a => !ReferenceEquals(a, this) && !c.AllyChampsNear.Contains(a)
                        && a.GetDistanceTo(c.Pos) <= maxTiles
                        && MobaCombatLog.InCombat(a, TimeSpan.FromSeconds(2))
                        && c.AllEnemies.Any(e => e.GetDistanceTo(a.Position) <= 18))
            .OrderBy(a => a.GetDistanceTo(c.Pos))
            .FirstOrDefault();
        // A bot already walking away from a larger group keeps going while it stays outnumbered: a few tiles away the fight is no
        // longer "forced", and deciding on that alone sent it back to farm and away again every couple of seconds.
        var stillOutnumberedRetreat = this._state == BotState.Regroup && this._regroupOutnumbered;
        if (joinable is not null && !c.InCombat)
        {
            target = joinable.Position;
            this._regroupOutnumbered = false;
        }
        else if ((forcedFight || stillOutnumberedRetreat) && !c.InCombat && c.EnemyChampsNear.Count > c.AllyChampsNear.Count)
        {
            var ally = c.AllAllies
                .Where(a => !ReferenceEquals(a, this) && !c.AllyChampsNear.Contains(a) && a.GetDistanceTo(c.Pos) <= maxTiles)
                .OrderBy(a => a.GetDistanceTo(c.Pos))
                .FirstOrDefault();
            target = ally?.Position;
            this._regroupOutnumbered = true;
        }

        if (target is null)
        {
            return null;
        }

        // A regroup left a moment ago is the same episode: its budget keeps running, so going in and out of it also ends.
        var sameEpisode = this._state == BotState.Regroup || now - this._regroupLastUtc < RegroupResumeWindow;
        this._regroupLastUtc = now;
        if (!sameEpisode)
        {
            this._regroupStartUtc = now;
            if (this._role == MobaBotRole.Jungle && now - this._lastGankLogUtc > TimeSpan.FromSeconds(10))
            {
                this._lastGankLogUtc = now;
                var near = c.AllAllies.Where(a => !ReferenceEquals(a, this)).OrderBy(a => a.GetDistanceTo(target.Value)).FirstOrDefault();
                this.Logger.LogInformation(
                    "[MOBA-JGL] {Name} GANK start Lv{Lv} hp={Hp:P0}: to {X},{Y} ({Dist:F0} tiles), ally {Ally}, enemies there {En}.",
                    this.Name,
                    this.MobaLevel,
                    c.HpPct,
                    target.Value.X,
                    target.Value.Y,
                    c.Pos.EuclideanDistanceTo(target.Value),
                    near?.Name,
                    c.AllEnemies.Count(e => e.GetDistanceTo(target.Value) <= 18));
            }
        }
        else if (now - this._regroupStartUtc > budget)
        {
            this._regroupCooldownUtc = now + cooldown;
            return null;
        }

        return target;
    }

    /// <summary>An enemy champion is near me, or near the front turret of my lane that I would fall back to.</summary>
    private bool EnemyComing(BotContext c)
    {
        if (c.EnemyChampsNear.Count > 0)
        {
            return true;
        }

        var turret = this.OwnFrontTurret(c.Map);
        return turret is not null && c.AllEnemies.Any(e => e.GetDistanceTo(turret.Position) <= TurretDangerTiles + 12);
    }

    /// <summary>A spot is safe to start / continue a recall: our own half of the lane and no enemy champion nearby.</summary>
    private bool IsSafeSpot(BotContext c)
    {
        var ownHalf = MobaTeams.GetTeam(this) == MobaTeam.Blue ? c.Pos.Y < 122 : c.Pos.Y > 134;
        var noEnemyClose = !c.EnemyChampsNear.Any(e => e.GetDistanceTo(c.Pos) <= RecallSafeTiles);
        return ownHalf && noEnemyClose;
    }

    /// <summary>
    /// Shopping, potions, looting and the teleport scroll. Returns <see langword="true"/> when it used the
    /// bot's turn (walking to loot, standing for a teleport channel), so the macro brain skips this tick.
    /// </summary>
    /// <summary>
    /// What a human does with the buttons that are not attacks: raises the Aegis barrier of the shield when a fight turns
    /// against it, drops a ward on the lane and sweeps enemy wards next to it.
    /// </summary>
    private async ValueTask TickUtilityAsync(BotContext c)
    {
        if (c.Now < this._nextUtilityUtc)
        {
            return;
        }

        this._nextUtilityUtc = c.Now + TimeSpan.FromSeconds(1);

        // The class buffs: one cast per second at most.
        await this.TickBuffsAsync(c).ConfigureAwait(false);

        // Aegis (the skill of the equipped book, see MobaShieldSkills): in a fight, as soon as it is no longer healthy.
        if ((c.EnemyChampsInRange.Count > 0 || c.InCombat) && c.HpPct < 0.8f
            && this.SkillList?.GetSkill((ushort)MobaShieldSkills.ShieldSkillNumber) is { Skill: { } aegis } aegisEntry
            && MobaShieldSkills.IsEquippedOffhandSkill(this, aegis)
            && !MobaCooldowns.IsOnCooldown(this, aegis.Number, c.Now)
            && await this.TryConsumeForSkillAsync(aegisEntry).ConfigureAwait(false))
        {
            this.Logger.LogInformation("[MOBA-BOT-UTIL] \"{Name}\" raised the Aegis (hp {Hp:P0}).", this.Name, c.HpPct);
        }
        else if ((c.EnemyChampsInRange.Count > 0 || c.InCombat) && c.HpPct < 0.8f && c.Now >= this._nextAegisDiagUtc
                 && this.Inventory?.Items.FirstOrDefault(i => i.ItemSlot == InventoryConstants.RightHandSlot) is { } offhand
                 && (offhand.Definition?.Name.ToString() ?? string.Empty).Contains("Book", StringComparison.Ordinal))
        {
            // Diagnostic: it holds an off-hand item but did not raise the Aegis - say why (throttled).
            this._nextAegisDiagUtc = c.Now + TimeSpan.FromSeconds(20);
            var entry = this.SkillList?.GetSkill((ushort)MobaShieldSkills.ShieldSkillNumber);
            this.Logger.LogInformation(
                "[MOBA-BOT-UTIL] \"{Name}\" did NOT raise the Aegis: offhand={Item} hasSkill={HasSkill} defSkill={DefSkill} inSkillList={InList} cooldown={Cd} mana={Mana}",
                this.Name,
                offhand.Definition?.Name,
                offhand.HasSkill,
                offhand.Definition?.Skill?.Number,
                entry is not null,
                entry?.Skill is { } sk && MobaCooldowns.IsOnCooldown(this, sk.Number, c.Now),
                this.Attributes?[Stats.CurrentMana]);
        }

        // Sweeper: an enemy ward within its radius.
        if (MobaVision.EnemyWardNear(this, MobaVision.SweepRadius))
        {
            var sweepResult = MobaVision.TrySweep(this);
            if (!sweepResult.Contains("ready in", StringComparison.Ordinal))
            {
                this.Logger.LogInformation("[MOBA-BOT-UTIL] \"{Name}\" used the sweeper: {Result}", this.Name, sweepResult);
            }
        }

        // Ward: on the lane, out of a fight, with no ward of the team around and nothing better to spend the gold on.
        if (this._state == BotState.Lane && !c.InCombat && c.EnemyChampsNear.Count == 0 && c.Now >= this._nextWardUtc
            && !MobaBotEconomy.IsAtShop(this) && !MobaBotEconomy.WantsShopTrip(this)
            && MobaVision.ChargesOf(this).Ward > 0 && !MobaVision.OwnWardNear(this, MobaVision.WardRadius + 2))
        {
            this._nextWardUtc = c.Now + TimeSpan.FromSeconds(45);
            this.Logger.LogInformation("[MOBA-BOT-UTIL] \"{Name}\" {Result}", this.Name, MobaVision.TryPlaceWard(this));
        }
    }

    private async ValueTask<bool> TickEconomyAsync(BotContext c)
    {
        await MobaBotEconomy.DrinkPotionsAsync(this, c.InCombat).ConfigureAwait(false);

        if (MobaBotEconomy.IsAtShop(this))
        {
            await MobaBotEconomy.ShopAsync(this).ConfigureAwait(false);
            var channel = await MobaBotEconomy.TryTeleportAsync(this, this._laneNo).ConfigureAwait(false);
            if (channel > TimeSpan.Zero)
            {
                this._holdUntilUtc = c.Now + channel;
                return true;
            }
        }

        if (this._state is BotState.Recalling or BotState.Retreat)
        {
            return false;
        }

        // 7th/8th test games: 25 of 27 expired drops were an upgrade for an ally (several wore nothing in that slot) because the
        // bot never looted while a fight was on. In a fight it still grabs what lies within a few tiles; out of it it walks to the drop.
        var inFight = c.EnemyChampsNear.Count > 0 || c.InCombat;
        if (MobaBotEconomy.FindWantedDrop(this, inFight ? MobaBotEconomy.FightLootRadius : MobaBotEconomy.LootRadius) is not { } drop)
        {
            return false;
        }

        if (drop.GetDistanceTo(this) <= 2)
        {
            await MobaBotEconomy.PickUpAsync(this, drop).ConfigureAwait(false);
        }
        else
        {
            await this.WalkTowardAsync(drop.Position).ConfigureAwait(false);
        }

        return true;
    }

    private async ValueTask TickRecallAsync(BotContext c)
    {
        if (this._recallStartUtc == default)
        {
            this._recallStartUtc = c.Now;
            this._recallHpPctAtStart = c.HpPct;
            MobaLog.Detail(this).LogInformation(
                "[MOBA-AI] {Name} recall START @ {X},{Y} hp={Hp:P0} (safeSpot={Safe})",
                this.Name,
                c.Pos.X,
                c.Pos.Y,
                c.HpPct,
                this.IsSafeSpot(c));
        }

        // Stand still and channel. Done -> blink home, full heal, back to lane.
        if (c.Now - this._recallStartUtc >= RecallChannel)
        {
            MobaLog.Detail(this).LogInformation(
                "[MOBA-AI] {Name} recall DONE (channelled {Sec:F1}s, hp {Start:P0}->full)",
                this.Name,
                (c.Now - this._recallStartUtc).TotalSeconds,
                this._recallHpPctAtStart);
            this._recallStartUtc = default;
            this._laneIndex = 0;
            if (this.Attributes is { } a)
            {
                a[Stats.CurrentHealth] = a[Stats.MaximumHealth];
                a[Stats.CurrentMana] = a[Stats.MaximumMana];
                a[Stats.CurrentShield] = a[Stats.MaximumShield];
            }

            await this.MoveAsync(this._homeSpawn).ConfigureAwait(false);
            this._state = BotState.Lane;
        }
    }

    private async ValueTask TickRetreatAsync(BotContext c)
    {
        this._recallStartUtc = default;

        // Recovered enough and safe -> resume laning.
        if (c.HpPct >= RetreatRecoverPct && this.IsSafeSpot(c))
        {
            this._state = BotState.Lane;
            await this.TickLaneAsync(c).ConfigureAwait(false);
            return;
        }

        // Reached a safe spot while still hurt -> recall.
        if (c.HpPct < RecallHpPct * 2 && this.IsSafeSpot(c) && !this.IsHuntedByJungle(c))
        {
            this._state = BotState.Recalling;
            this._recallStartUtc = c.Now;
            return;
        }

        await this.WalkTowardAsync(this._homeSpawn).ConfigureAwait(false);
    }

    /// <summary>Enemy champions within this many tiles of our own nexus count as attacking it.</summary>
    private const double NexusThreatTiles = 22;

    /// <summary>A bot further than this from its own nexus keeps laning instead of running back (the teleport scroll covers the rest).</summary>
    private const double NexusDefendReachTiles = 70;

    /// <summary>The enemy champion closest to our nexus when it is within <see cref="NexusThreatTiles"/> and we are close enough to answer.</summary>
    private Player? NexusAttacker(BotContext c)
    {
        var nexus = this.Layout.NexusOf(MobaTeams.GetTeam(this));
        if (c.Pos.EuclideanDistanceTo(nexus) > NexusDefendReachTiles)
        {
            return null;
        }

        return c.AllEnemies
            .Where(e => e.IsAlive && e.Position.EuclideanDistanceTo(nexus) <= NexusThreatTiles)
            .OrderBy(e => e.Position.EuclideanDistanceTo(nexus))
            .FirstOrDefault();
    }

    private async ValueTask TickDefendNexusAsync(BotContext c)
    {
        if (this.NexusAttacker(c) is { } attacker)
        {
            await this.EngageAsync(c, attacker).ConfigureAwait(false);
        }
    }

    private async ValueTask TickDefendAsync(BotContext c)
    {
        var myTurret = this.OwnFrontTurret(c.Map) ?? (IAttackable?)null;
        var anchor = myTurret?.Position ?? this._homeSpawn;

        // Fight only what walks into our turret's shadow; never chase out.
        var target = c.EnemyChampsInRange
            .Where(e => e.GetDistanceTo(anchor) <= TurretDangerTiles + 4)
            .OrderBy(e => e.Attributes?[Stats.CurrentHealth] ?? float.MaxValue)
            .FirstOrDefault() as IAttackable
            ?? c.Map.GetAttackablesInRange(c.Pos, this.GetMeleeAttackRange() + 1)
                .OfType<NPC.Monster>().FirstOrDefault(m => !MobaStructures.IsStructure(m) && MobaTeams.AreEnemies(this, m));

        if (target is not null)
        {
            await this.EngageAsync(c, target).ConfigureAwait(false);
            return;
        }

        if (c.Pos.EuclideanDistanceTo(anchor) > 6)
        {
            await this.WalkTowardAsync(anchor).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Lowest-health enemy champion in range, but sticky: once a target is chosen the bot stays on it while it lives and
    /// stays in range, and only switches to a newcomer that is nearly dead (&lt; 30 %) while the target is still healthy
    /// (&gt; 50 %). Without this the whole team flips targets every time someone new enters the fight.
    /// </summary>
    private IAttackable? PickFocus(BotContext c)
    {
        static float Pct(Player p) => p.Attributes is { } a ? a[Stats.CurrentHealth] / Math.Max(1f, a[Stats.MaximumHealth]) : 1f;

        var lowest = c.EnemyChampsInRange
            .OrderBy(e => e.Attributes?[Stats.CurrentHealth] ?? float.MaxValue)
            .FirstOrDefault();
        if (this._focus is Player { IsAlive: true } current && c.EnemyChampsInRange.Contains(current))
        {
            if (lowest is null || ReferenceEquals(lowest, current) || !(Pct(lowest) < 0.30f && Pct(current) > 0.50f))
            {
                return current;
            }
        }

        this._focus = lowest;
        return lowest;
    }

    private async ValueTask TickFightAsync(BotContext c)
    {
        // Shared focus: everyone piles the lowest-effective-HP enemy champion in range,
        // falling back to the aggressor, then nearest.
        var focus = this.PickFocus(c)
            ?? (this._aggressor is { IsAlive: true } agg && agg.GetDistanceTo(c.Pos) <= AcquireRangeTiles ? agg : null)
            ?? c.EnemyChampsNear.OrderBy(e => e.GetDistanceTo(c.Pos)).FirstOrDefault();

        // Peel: if an allied carry near me is low and someone is on them, switch to that attacker.
        var alliedCarryUnderThreat = c.AllyChampsNear
            .Where(ally => !ReferenceEquals(ally, this)
                           && MobaPassives.FamilyOf(ally) is MobaFamily.Elf or MobaFamily.Wizard or MobaFamily.Summoner
                           && (ally.Attributes?[Stats.CurrentHealth] ?? 1f) / Math.Max(1f, ally.Attributes?[Stats.MaximumHealth] ?? 1f) < 0.4f)
            .SelectMany(ally => MobaCombatLog.RecentAttackersOf(ally, TimeSpan.FromSeconds(2)).OfType<Player>())
            .FirstOrDefault(atk => atk.IsAlive && MobaTeams.AreEnemies(this, atk) && atk.GetDistanceTo(c.Pos) <= AcquireRangeTiles);
        if (alliedCarryUnderThreat is not null)
        {
            focus = alliedCarryUnderThreat;
        }

        // Nothing worth chasing (no champion, or the only one is way out of reach) -> go
        // back to farming instead of walking blindly across the lane ignoring creeps.
        if (focus is null || focus.GetDistanceTo(c.Pos) > PursueTiles)
        {
            this._state = BotState.Lane;
            await this.TickLaneAsync(c).ConfigureAwait(false);
            return;
        }

        await this.EngageAsync(c, focus).ConfigureAwait(false);
    }

    private async ValueTask TickPushAsync(BotContext c)
    {
        var structure = c.FrontEnemyStructure;
        if (structure is null || !(c.WaveAtFront || this._isDominant) || (!this._isDominant && structure.GetDistanceTo(c.Pos) > 30))
        {
            this._state = BotState.Lane;
            await this.TickLaneAsync(c).ConfigureAwait(false);
            return;
        }

        // Any enemy champ shows up -> stop pushing, fight (unless the team is far ahead).
        if (c.EnemyChampsNear.Count > 0 && !this._isDominant)
        {
            this._state = BotState.Fight;
            await this.TickFightAsync(c).ConfigureAwait(false);
            return;
        }

        await this.EngageAsync(c, structure).ConfigureAwait(false);
    }

    private async ValueTask TickLaneAsync(BotContext c)
    {
        if (this._role == MobaBotRole.Jungle)
        {
            await this.TickJungleAsync(c).ConfigureAwait(false);
            return;
        }

        // A totem or fountain the bot passes next to is captured (vision and healing for the team).
        if (await this.TryCaptureAsync(c).ConfigureAwait(false))
        {
            return;
        }

        // Behind on levels -> hold at mid, don't push into the enemy half.
        var behind = c.AllyAvgLevel < c.EnemyAvgLevel - 3;

        var target = c.Map.GetAttackablesInRange(c.Pos, AcquireRangeTiles)
            .Where(a => a.IsAlive && !ReferenceEquals(a, this) && MobaTeams.AreEnemies(this, a))
            .OfType<NPC.Monster>()
            .Where(m => !MobaStructures.IsStructure(m))
            .OrderBy(m => m.GetDistanceTo(c.Pos))
            .FirstOrDefault() as IAttackable;

        if (target is null && !behind)
        {
            target = c.EnemyChampsInRange.OfType<MobaBotPlayer>().OrderBy(b => b.GetDistanceTo(c.Pos)).FirstOrDefault();
        }

        // No creeps / bots to hit, our WAVE has reached the enemy structure and we are right
        // there with it: chip the turret. (Requires WaveAtFront, not just creeps beside us -
        // otherwise bots march off to the enemy turret straight from their own spawn.)
        if (target is null && !behind
            && c.FrontEnemyStructure is { } frontStruct
            && c.WaveAtFront
            && frontStruct.GetDistanceTo(c.Pos) <= TurretDangerTiles + 6)
        {
            await this.EngageAsync(c, frontStruct).ConfigureAwait(false);
            return;
        }

        if (target is not null)
        {
            // Under an enemy turret without a wave -> back off.
            if (c.FrontEnemyStructure is { } t
                && t.GetDistanceTo(c.Pos) <= TurretDangerTiles
                && !c.AlliedCreepsAtPos)
            {
                await this.WalkTowardAsync(this._homeSpawn).ConfigureAwait(false);
                return;
            }

            await this.EngageAsync(c, target).ConfigureAwait(false);
            return;
        }

        // (Behind on levels the bot used to hold at its outer turret here; it now keeps marching and farming, see DecideState.)
        await this.MarchLaneAsync(c.Pos).ConfigureAwait(false);
    }

    /// <summary>Logs (deduped) what EngageAsync is doing / why it is not attacking - helps macro tuning.</summary>
    private void EngageNote(string note, IAttackable target)
    {
        if (this._lastEngageNote == note)
        {
            return;
        }

        this._lastEngageNote = note;
        MobaLog.Detail(this).LogInformation(
            "[MOBA-AI] {Name} engage: {Note} (target {Target} @ {Tx},{Ty})",
            this.Name,
            note,
            (target as Player)?.Name ?? (target as NPC.Monster)?.Definition?.Designation ?? "?",
            target.Position.X,
            target.Position.Y);
    }

    /// <summary>Approach to attack range (kiting for ranged classes) then cast / basic attack.</summary>
    private async ValueTask EngageAsync(BotContext c, IAttackable target)
    {
        if (target is NPC.Monster monster && await this.TryWaitForMinionsAsync(c, monster).ConfigureAwait(false))
        {
            return;
        }

        var pos = c.Pos;
        var dist = target.GetDistanceTo(pos);
        var range = Math.Max(2, this.GetMeleeAttackRange());
        var ranged = range >= 5;

        // A champion under a shooting turret is only chased when finishing it pays off (see MobaBotPlayer.Dive).
        if (target is Player champion && await this.TryHoldBackFromTurretAsync(c, champion).ConfigureAwait(false))
        {
            return;
        }

        // Don't tower-dive: if we're chasing a CHAMPION that is next to a live enemy
        // structure that does not shoot, and we don't have a wave + level lead to make it safe, hold at its
        // edge (or step out if we're already in its shadow) instead of walking in.
        if (target is Player && c.FrontEnemyStructure is { IsAlive: true } turret && !IsShootingTurret(turret))
        {
            var toTurret = turret.GetDistanceTo(pos);
            var targetUnderTurret = turret.GetDistanceTo(target.Position) <= TurretDangerTiles;
            var safeDive = c.WaveAtFront && c.AllyAvgLevel >= c.EnemyAvgLevel + 2 && c.AllyPower > c.EnemyPower * 1.3;
            if (targetUnderTurret && !safeDive)
            {
                if (toTurret <= TurretDangerTiles + 1)
                {
                    await this.WalkTowardAsync(StepAway(pos, turret.Position, 4)).ConfigureAwait(false);
                }
                else if (dist > range)
                {
                    // Hold: creep to the turret edge but no closer.
                    var edge = StepAway(target.Position, turret.Position, TurretDangerTiles + 2);
                    if (edge.EuclideanDistanceTo(pos) > 2)
                    {
                        await this.WalkTowardAsync(edge).ConfigureAwait(false);
                    }
                }

                if (dist > range)
                {
                    this.EngageNote("tower-dive hold at edge", target);
                    return;
                }
            }
        }

        if (dist > range && !(this.DuelStatic && dist <= range + 2))
        {
            // Rush (S21 skill 813): a melee champion closes the gap with a jump and a blow instead of walking in (off unless MobaRush.Enabled).
            if (target is Player && this.SkillList?.GetSkill((ushort)MobaRush.SkillNumber) is { Skill: not null } rush
                && !MobaCooldowns.IsOnCooldown(this, MobaRush.SkillNumber, this.MobaClockUtc)
                && await MobaRush.TryRushAsync(this, target, () => this.TryConsumeForSkillAsync(rush), jumpOnly: true).ConfigureAwait(false))
            {
                this.EngageNote("rush", target);
                return;
            }

            // Opportunistic last-hit: while closing on the real target, if an enemy creep
            // is already in our face, hit it instead of eating free creep damage. This is
            // what stops the "creeps beat on the bot and it never hits back" behaviour.
            // Not during a finish under a turret: every blow and every step there is counted.
            if (this._diveTarget is null
                && this._rhythm.IsDue(DateTime.UtcNow)
                && this.CurrentMap is { } m
                && m.GetAttackablesInRange(pos, range)
                    .OfType<NPC.Monster>()
                    .FirstOrDefault(x => x.IsAlive && !MobaStructures.IsStructure(x) && MobaTeams.AreEnemies(this, x)) is { } creep)
            {
                if (this._rhythm.TryTakeAction(DateTime.UtcNow, this.AttackSpeedFactor()) is { } lastHit)
                {
                    this.EngageNote("last-hit creep while closing", creep);
                    await this.CastOnClockAsync(creep, lastHit).ConfigureAwait(false);
                    return;
                }
            }

            this.EngageNote($"walking in (dist {dist:F0} > range {range})", target);
            // Stop 1 tile inside the range: with the exact range the destination of a target at
            // e.g. 6.3 tiles (range 6) lands < 1 tile away, which WalkTowardAsync ignores - the
            // ranged bot then stood frozen "walking in" forever.
            await this.WalkTowardAsync(StepShortOf(pos, target.Position, Math.Max(1, range - 1))).ConfigureAwait(false);
            return;
        }

        var nowT = DateTime.UtcNow;
        var speedFactor = this.AttackSpeedFactor();

        var targetHpPct = target is Player tp && tp.Attributes is { } ta
            ? Math.Clamp(ta[Stats.CurrentHealth] / Math.Max(1f, ta[Stats.MaximumHealth]), 0f, 1f)
            : 1f;

        if (this.DuelMode)
        {
            this.DuelCadence[0] += speedFactor;
            this.DuelCadence[1]++;
            if (this.Attributes is { } speed)
            {
                var parts = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{speed[Stats.TotalAgility]:F1}|{speed[Stats.AttackSpeedAny]:F3}|{speed[Stats.AttackSpeedByWeapon]:F3}|{speedFactor:F5}");
                this.DuelSpeedStates.AddOrUpdate(parts, 1, (_, count) => count + 1);
            }
        }

        // Proactive kite: a ranged carry that just landed (or is benefiting from) a slow/stun
        // on its target gets a free repositioning window - a good player cashes that in rather
        // than always trading blows on cooldown. Throttled so it's an occasional tactical step,
        // not a replacement for the attack rotation, and never while the bot itself is the one
        // slowed/CC'd: it couldn't out-run anything then, so standing and fighting is strictly
        // better than a kite attempt that can't actually create distance.
        if (ranged && !this.DuelStatic && target is Player && targetHpPct > 0.35 && dist <= range - 1
            && nowT >= this._nextKiteUtc
            && !IsHardControlled(this) && !IsSlowed(this)
            && (IsHardControlled(target) || IsSlowed(target)))
        {
            this._nextKiteUtc = nowT + TimeSpan.FromMilliseconds(900);
            var away = StepAway(pos, target.Position, 1);
            this.EngageNote("kiting back (target slowed/CC'd)", target);
            await this.WalkTowardAsync(away).ConfigureAwait(false);
            return;
        }

        // Teleport of the Soul Master (2026-11-24, duels): a champion that pays its jumps with the AG gauge flashes away when a rival is on top of it, to get its range
        // back, through the same path a player's jump takes (mana, AG, crowd control, base rules). Throttled: a jump every few seconds, never while controlled.
        if (this.DuelMode && !this.DuelStatic && target is Player && ranged && dist <= 2.5 && nowT >= this._nextBlinkUtc
            && MobaBlink.UsesGauge(this) && MobaBlink.HasGauge(this) && !IsHardControlled(this))
        {
            this._nextBlinkUtc = nowT + TimeSpan.FromSeconds(3);
            var gaugeBefore = this.Attributes?[Stats.CurrentAbility] ?? 0f;
            this.EngageNote("teleport away (rival on top of us)", target);
            await new MUnique.OpenMU.GameLogic.PlayerActions.WizardTeleportAction().TryTeleportWithSkillAsync(this, StepAway(pos, target.Position, 6)).ConfigureAwait(false);
            if ((this.Attributes?[Stats.CurrentAbility] ?? 0f) < gaugeBefore)
            {
                this.DuelCasts.AddOrUpdate(MobaBlink.SkillNumber, 1, (_, n) => n + 1);
                this._rhythm.Delay(nowT, TimeSpan.FromMilliseconds(500));
                return;
            }
        }

        // From here on the pulses between two thoughts may also land the blows on this target.
        this._engagedTarget = target;
        this._engagedRange = this.DuelStatic ? range + 2 : range;

        // A due blow of the attack clock: the skill/combo pick (falls back to a basic itself) or the basic woven between two of them.
        if (await this.TryBeatAsync(target, nowT, speedFactor).ConfigureAwait(false))
        {
            return;
        }

        // Everything on cooldown. A ranged carry uses the downtime to kite a healthy
        // target back toward safety; otherwise just hold (very briefly). Step just 1 tile,
        // not 2: a 2-tile step let a kiter re-open to max range every single cycle, which a
        // melee attacker (closing several tiles per walk commit) could never out-pace - a
        // live 1v1 test measured a Blade Knight landing zero hits for the first 14s of a
        // ~20s fight against a kiting Summoner. At 1 tile the melee side nets ground over
        // repeated cycles instead of orbiting at a permanent stalemate distance. Skipped
        // while the bot itself is slowed/CC'd - it can't actually create distance then.
        if (this._kiteReady && ranged && !this.DuelStatic && target is Player && targetHpPct > 0.35 && dist <= range - 1
            && !IsHardControlled(this) && !IsSlowed(this))
        {
            this._kiteReady = false;
            var away = StepAway(pos, target.Position, 1);
            this.EngageNote("kiting back between attacks", target);
            await this.WalkTowardAsync(away).ConfigureAwait(false);
            return;
        }

        this.EngageNote("brief hold (all actions on cooldown)", target);
    }

    private NPC.Monster? OwnFrontTurret(GameMap map)
    {
        var myTeam = MobaTeams.GetTeam(this);
        var turrets = this.MapStructures(map)
            .Where(m => m.IsAlive && MobaTeams.GetTeam(m) == myTeam)
            .ToList();

        // "Front" = the turret of MY lane closest to the enemy (it used to be the one with the highest Y of ANY lane, which sent
        // the top and bottom bots to defend under the mid turret). Without a turret left in my lane: any structure, nexus last.
        var inLane = turrets.Where(t => MobaStructures.GetStructureType(t) == MobaStructureType.Turret && MobaStructureSpawner.LaneOf(t) == this._laneNo)
            .OrderByDescending(t => this.Progress(t.Position.X, t.Position.Y))
            .FirstOrDefault();
        if (inLane is not null)
        {
            return inLane;
        }

        return turrets.OrderBy(t => MobaStructures.GetStructureType(t) == MobaStructureType.Nexus ? 1 : 0)
            .ThenBy(t => t.GetDistanceTo(this.Position))
            .FirstOrDefault();
    }

    private static Point StepAway(Point from, Point threat, int tiles)
    {
        var dx = from.X - threat.X;
        var dy = from.Y - threat.Y;
        var len = Math.Sqrt((dx * dx) + (dy * dy));
        if (len < 0.1)
        {
            return from;
        }

        var nx = (int)Math.Round(from.X + (dx / len * tiles));
        var ny = (int)Math.Round(from.Y + (dy / len * tiles));
        return new Point((byte)Math.Clamp(nx, 5, 250), (byte)Math.Clamp(ny, 5, 250));
    }

    /// <summary>
    /// A point on the line from <paramref name="mover"/> toward <paramref name="target"/>,
    /// stopping <paramref name="stopRange"/> tiles short of the target instead of walking onto
    /// its tile. <see cref="WalkTowardAsync"/> commits to whatever destination it's given and
    /// won't re-evaluate mid-walk (it no-ops while <see cref="IsWalking"/>), so approaching the
    /// target's raw position let two closing bots cross paths and overshoot each other before
    /// the next decision tick could react - this keeps the queued walk itself short of range.
    /// </summary>
    private static Point StepShortOf(Point mover, Point target, int stopRange)
    {
        var dx = mover.X - target.X;
        var dy = mover.Y - target.Y;
        var len = Math.Sqrt((dx * dx) + (dy * dy));
        if (len <= stopRange)
        {
            return mover;
        }

        var nx = (int)Math.Round(target.X + (dx / len * stopRange));
        var ny = (int)Math.Round(target.Y + (dy / len * stopRange));
        return new Point((byte)Math.Clamp(nx, 5, 250), (byte)Math.Clamp(ny, 5, 250));
    }

    /// <summary>Whether <paramref name="who"/> is under a hard CC (stun / freeze / sleep) - can't act, so trying to kite it away is pointless and trying to kite AWAY while under it is impossible.</summary>
    private static bool IsHardControlled(IAttackable who)
        => who is Player { Attributes: { } a } && (a[Stats.IsStunned] != 0f || a[Stats.IsFrozen] != 0f || a[Stats.IsAsleep] != 0f);

    /// <summary>Whether <paramref name="who"/> currently has a movement slow applied (speed factor knocked below its normal 1.0x).</summary>
    private static bool IsSlowed(IAttackable who)
        => who is Player { Attributes: { } a } && a[Stats.MovementSpeedFactor] < 0.9f;

    private void OnBotChampionDied(object? sender, DeathInformation death)
    {
        if (this._role == MobaBotRole.Jungle)
        {
            var killers = MobaCombatLog.RecentAttackersOf(this, TimeSpan.FromSeconds(8)).Select(k => (k as Player)?.Name ?? (k as NPC.Monster)?.Definition.Designation.ToString() ?? "?");
            this.Logger.LogInformation(
                "[MOBA-JGL] {Name} DIED Lv{Lv} state={State} @ {X},{Y} after {Secs:F0}s in that state; killers: {Killers}.",
                this.Name,
                this.MobaLevel,
                this._state,
                this.Position.X,
                this.Position.Y,
                this._stateEnteredUtc == default ? 0 : (DateTime.UtcNow - this._stateEnteredUtc).TotalSeconds,
                string.Join(", ", killers));
        }

        _ = MobaXp.HandleChampionDeathAsync(this, death);
    }

    /// <summary>Walks along the lane waypoints toward the enemy creep spawn, spread out by lane offset.</summary>
    /// <param name="pos">Current position.</param>
    private async ValueTask MarchLaneAsync(Point pos)
    {
        if (this._lane.Count == 0 || this.CurrentMap is not { } map)
        {
            return;
        }

        while (this._laneIndex < this._lane.Count - 1
               && this._lane[this._laneIndex].EuclideanDistanceTo(pos) <= WaypointReachedTiles)
        {
            this._laneIndex++;
        }

        var wp = this._lane[this._laneIndex];

        // Do not walk past a LIVE enemy turret without a friendly wave - hold just short of
        // it (this is what keeps a winning team from marching straight into the enemy base).
        var frontTurret = this.FrontEnemyTurret(map) ?? this.FrontEnemyInhibitor(map);
        if (frontTurret is not null)
        {
            var turretProgress = this.Progress(frontTurret.Position.X, frontTurret.Position.Y);
            var beyond = this.Progress(wp.X, wp.Y) > turretProgress - (TurretDangerTiles - 1);
            if (beyond && !this.IsCoveredByWave(map, frontTurret))
            {
                wp = this.AtProgress(turretProgress - (TurretDangerTiles + 1), 0);
            }
        }

        // Spread the bots across the lane width instead of all stacking on its centre line.
        var next = this.OffsetFromLane(wp, this._laneOffset);

        if (next.EuclideanDistanceTo(pos) > 1.5)
        {
            await this.WalkTowardAsync(next).ConfigureAwait(false);
        }
    }

    /// <summary>Distance (tiles) beyond which a bot walks along an A* path instead of a straight line.</summary>
    private const int NavigationDistanceTiles = 6;

    private List<Point>? _navPath;

    /// <summary>Consecutive A* searches without a path: the bot is probably inside a walled-off pocket of the map.</summary>
    private int _navFailures;

    private Point _navTarget;

    /// <summary>Straight-line steps toward <paramref name="target"/> (the old behaviour); false if it cannot advance.</summary>
    private bool TryGreedySteps(byte[,] grid, Point target, int maxSteps, List<WalkingStep> steps, ref Point cursor)
    {
        var pos = cursor;
        for (var i = 0; i < maxSteps && pos != target; i++)
        {
            var dx = Math.Sign(target.X - pos.X);
            var dy = Math.Sign(target.Y - pos.Y);
            var here = pos;
            Point? Try(int sx, int sy)
            {
                if (sx == 0 && sy == 0)
                {
                    return null;
                }

                var p = new Point((byte)(here.X + sx), (byte)(here.Y + sy));
                return grid[p.X, p.Y] != 0 ? p : (Point?)null;
            }

            var next = Try(dx, dy)
                ?? (dx != 0 && dy != 0 ? Try(dx, 0) ?? Try(0, dy) : null)
                ?? (dx == 0 ? Try(1, dy) ?? Try(-1, dy) : null)
                ?? (dy == 0 ? Try(dx, 1) ?? Try(dx, -1) : null);

            if (next is not { } step)
            {
                break;
            }

            steps.Add(new WalkingStep(pos, step, pos.GetDirectionTo(step)));
            pos = step;
        }

        cursor = pos;
        return steps.Count > 0;
    }

    /// <summary>Follows (and caches) the A* path to <paramref name="target"/>, re-planning when the target moved or the bot left the path.</summary>
    private void BuildPathSteps(byte[,] grid, Point target, int maxSteps, List<WalkingStep> steps, ref Point cursor)
    {
        var index = this._navPath?.IndexOf(this.Position) ?? -1;
        if (this._navPath is null || index < 0 || this._navTarget.EuclideanDistanceTo(target) > 3)
        {
            this._navPath = MobaNavigation.FindPath(this.Variant.Number, grid, this.Position, target);
            this._navTarget = target;
            index = this._navPath is null ? -1 : 0;
            this._navFailures = this._navPath is null ? this._navFailures + 1 : 0;
        }

        if (this._navPath is null || index < 0)
        {
            return;
        }

        var pos = this.Position;
        for (var i = index + 1; i < this._navPath.Count && steps.Count < maxSteps; i++)
        {
            var step = this._navPath[i];
            steps.Add(new WalkingStep(pos, step, pos.GetDirectionTo(step)));
            pos = step;
        }

        cursor = pos;
    }

    /// <summary>
    /// Starts an animated walk toward <paramref name="target"/> - a short chunk of 1-tile
    /// steps built straight toward it (same simple approach the lane creeps use, which is
    /// known to work on the arena map), NOT the instant MoveAsync teleport. No-op while
    /// already walking so the step plays out.
    /// </summary>
    private async ValueTask WalkTowardAsync(Point target)
    {
        this._walkGoal = target;
        if (this.IsWalking || this.CurrentMap is not { } map || this.Position.EuclideanDistanceTo(target) < 1.0)
        {
            return;
        }

        // Every bot movement is funnelled through here, so this is where the "respect
        // turrets and waves" rule lives: no bot ever paths past a live enemy front turret
        // without an allied wave tanking it, and no bot ever paths into the enemy fountain.
        target = this.ClampToLaneLimit(target, map);
        if (this.Position.EuclideanDistanceTo(target) < 1.0)
        {
            return;
        }

        if (map.Terrain?.AIgrid is not { } grid)
        {
            // No AI grid: fall back to an instant hop so the bot at least isn't frozen.
            await this.MoveAsync(target).ConfigureAwait(false);
            return;
        }

        const int maxSteps = 8;
        var steps = new List<WalkingStep>(maxSteps);
        var cursor = this.Position;

        // Far targets (and any target the straight line cannot reach) go through the A* path: walls between lanes
        // trap a bot that walks in a straight line.
        if (this.Position.EuclideanDistanceTo(target) > NavigationDistanceTiles
            || !this.TryGreedySteps(grid, target, maxSteps, steps, ref cursor))
        {
            steps.Clear();
            cursor = this.Position;
            this.BuildPathSteps(grid, target, maxSteps, steps, ref cursor);
        }

        if (steps.Count == 0)
        {
            if (this._navFailures >= 3)
            {
                // Sealed pocket (a teleport or a knock-back can land a bot behind the walls): put it back on its lane.
                this._navFailures = 0;
                this._navPath = null;
                var rescue = this.AtProgress(this.Progress(this.Position.X, this.Position.Y), 0);
                this.Logger.LogWarning("[MOBA-AI] {Name} has no path from {From} to {Target} (state {State}; walled-off pocket?), moved back onto its lane at {To}.", this.Name, this.Position, target, this._state, rescue);
                await this.MoveAsync(rescue).ConfigureAwait(false);
            }

            return;
        }

        var from = this.Position;
        await this.WalkToAsync(cursor, steps.ToArray()).ConfigureAwait(false);
        this._stretchStarted = this.IsWalking;

        // The trail of the stretches: a bot that goes back and forth is found by comparing the direction of consecutive lines.
        MobaLog.Detail(this).LogInformation(
            "[MOBA-WALK] {Name} {FromX},{FromY} -> {ToX},{ToY} state={State}",
            this.Name,
            from.X,
            from.Y,
            cursor.X,
            cursor.Y,
            this._state);
    }

    /// <summary>
    /// Stops a walk under way and tells the observers where the bot stayed: without it their clients keep walking to the end of the
    /// stretch and have to come back with the next one.
    /// </summary>
    private async ValueTask StopWalkingAndShowAsync()
    {
        if (!this.IsWalking)
        {
            return;
        }

        await this.StopWalkingAsync().ConfigureAwait(false);
        await this.ForEachWorldObserverAsync<Views.World.IObjectMovedPlugIn>(p => p.ObjectMovedAsync(this, Views.World.MoveType.Instant), false).ConfigureAwait(false);
    }

    /// <summary>Where the last thought wanted to walk to; <see langword="null"/> if it did not want to walk.</summary>
    private Point? _walkGoal;

    /// <summary>A stretch of steps was started and its end has not been handled yet.</summary>
    private bool _stretchStarted;

    /// <summary>
    /// A walk is a short stretch of steps. When it ends between two thoughts and the last one wanted to go further, the next stretch
    /// starts at once: waiting for the next thought left the bot standing for up to <see cref="TickInterval"/> every few tiles.
    /// One try per stretch, so a bot which cannot advance does not search a path on every pulse. Duelists keep the old way, which
    /// the balance of the duels was measured with.
    /// </summary>
    private async ValueTask PulseWalkAsync()
    {
        if (!this._stretchStarted || this.IsWalking)
        {
            return;
        }

        this._stretchStarted = false;
        if (this.DuelMode || this._walkGoal is not { } goal || !this.IsAlive || MobaRecall.IsChanneling(this))
        {
            return;
        }

        await this.WalkTowardAsync(goal).ConfigureAwait(false);
    }

    /// <summary>
    /// Pulls a desired destination back so the bot never over-extends. The hard rule: while a
    /// LIVE enemy front turret stands, a bot may approach it (to the turret edge without an
    /// allied wave, or just far enough past it to body it WITH a wave) but never run past it
    /// deeper into enemy territory. Only once that turret is dead does the front line advance,
    /// and the enemy fountain (nexus / spawn) is always off-limits. Moves toward the bot's OWN
    /// side are never clamped (retreat / recall / defend stay valid).
    /// </summary>
    private Point ClampToLaneLimit(Point target, GameMap map)
    {
        var team = MobaTeams.GetTeam(this);
        if (team == MobaTeam.None)
        {
            return target;
        }

        var enemyTeam = team == MobaTeam.Blue ? MobaTeam.Red : MobaTeam.Blue;
        var enemyNexus = this.Layout.NexusOf(enemyTeam);
        var length = MobaLayout.LengthOf(this.BlueToRed);

        var enemyStructures = this.MapStructures(map)
            .Where(m => m.IsAlive && MobaTeams.AreEnemies(this, m))
            .ToList();

        // Front enemy turret = the live turret of MY lane closest to my own base; once they are down, the inhibitor of my lane takes its place.
        var frontTurret = this.FrontEnemyTurret(map) ?? this.FrontEnemyInhibitor(map);
        var nexusProgress = this.Progress(enemyNexus.X, enemyNexus.Y);

        double limit;
        var siegingNexus = false;
        if (frontTurret is { } turret)
        {
            // Turret alive: the wave only decides whether we stop SHORT of it or may body it -
            // never a pass to run past.
            // A dominant bot may still press on a structure that does not shoot, never under a turret without cover.
            var mayClose = this.IsCoveredByWave(map, turret) || this._diveTarget is not null || (this._isDominant && !IsShootingTurret(turret));
            var margin = mayClose ? TurretBodyMargin : -LaneLimitMargin;
            limit = this.Progress(turret.Position.X, turret.Position.Y) + margin;
        }
        else
        {
            // My lane's turrets are down. Advance to just short of the enemy fountain, but only with
            // a wave past the old turret line.
            var ruin = this.Layout.Towers.Where(tw => tw.Team == enemyTeam && tw.Lane == this._laneNo)
                .Select(tw => this.Progress(tw.Position.X, tw.Position.Y))
                .DefaultIfEmpty(length / 2)
                .Max();
            var ruinPoint = this.AtProgress(ruin, 0);
            var wavePastRuin = map.GetAttackablesInRange(ruinPoint, TurretDangerTiles + 3)
                .OfType<NPC.Monster>()
                .Any(m => !MobaStructures.IsStructure(m) && MobaTeams.AreAllies(this, m));

            // The wave has reached the nexus: the bots go in with it and hit the nexus from just short of it.
            siegingNexus = enemyStructures.Any(m => MobaStructures.GetStructureType(m) == MobaStructureType.Nexus)
                && (this._isDominant
                    || map.GetAttackablesInRange(enemyNexus, NexusWaveSupportTiles)
                        .OfType<NPC.Monster>()
                        .Any(m => !MobaStructures.IsStructure(m) && MobaTeams.AreAllies(this, m)));
            limit = siegingNexus
                ? nexusProgress - NexusStandOffTiles
                : wavePastRuin
                    ? length - FountainExclusionTiles
                    : ruin - LaneLimitMargin;
        }

        // The enemy fountain (nexus + spawn) is ALWAYS off-limits - never dive it for respawn kills.
        if (!siegingNexus)
        {
            limit = Math.Min(limit, Math.Min(nexusProgress, length) - FountainExclusionTiles);
        }

        var laneDistance = MobaLayout.DistanceToPolyline(this.BlueToRed, target.X, target.Y);
        var targetProgress = this.Progress(target.X, target.Y);
        var nearLane = laneDistance <= LaneAffinityTiles;
        var nearFountain = !siegingNexus && target.EuclideanDistanceTo(enemyNexus) < FountainExclusionTiles;
        if ((nearLane && targetProgress > limit) || nearFountain)
        {
            var arc = MobaLayout.ArcOf(this.BlueToRed, target.X, target.Y);
            var projected = MobaLayout.PointAtArc(this.BlueToRed, arc);
            var lateralX = nearLane ? target.X - projected.X : 0;
            var lateralY = nearLane ? target.Y - projected.Y : 0;
            var anchor = this.AtProgress(Math.Min(limit, nearLane ? targetProgress : limit), 0);
            var clamped = this.Layout.NearestWalkable(anchor.X + lateralX, anchor.Y + lateralY);
            var reason = frontTurret is not null ? "front-turret" : "fountain/ruin";
            var key = $"{reason}:{(int)limit}";
            if (this._lastClampReason != key)
            {
                this._lastClampReason = key;
                MobaLog.Detail(this).LogInformation(
                    "[MOBA-AI] {Name} movement clamped {Tx},{Ty} -> {Cx},{Cy} (lane {Lane}, limit={Limit}, {Reason})",
                    this.Name,
                    target.X,
                    target.Y,
                    clamped.X,
                    clamped.Y,
                    this._laneNo,
                    (int)limit,
                    reason);
            }

            return clamped;
        }

        return target;
    }

    private IReadOnlyList<Point> BlueToRed => this.Layout.Lanes[this._laneNo].Waypoints;

    private int Forward => MobaTeams.GetTeam(this) == MobaTeam.Red ? -1 : 1;

    /// <summary>Distance walked along my lane in my marching direction (0 at my own base end).</summary>
    private double Progress(double x, double y)
    {
        var arc = MobaLayout.ArcOf(this.BlueToRed, x, y);
        return this.Forward > 0 ? arc : MobaLayout.LengthOf(this.BlueToRed) - arc;
    }

    /// <summary>The lane point at a progress, pushed sideways (across the lane) by an offset.</summary>
    private Point AtProgress(double progress, int offset)
    {
        var length = MobaLayout.LengthOf(this.BlueToRed);
        var arc = this.Forward > 0 ? progress : length - progress;
        var p = MobaLayout.PointAtArc(this.BlueToRed, arc);
        return this.Layout.NearestWalkable(p.X - (p.Dy * offset), p.Y + (p.Dx * offset));
    }

    private Point OffsetFromLane(Point waypoint, int offset)
    {
        if (offset == 0)
        {
            return waypoint;
        }

        var arc = MobaLayout.ArcOf(this.BlueToRed, waypoint.X, waypoint.Y);
        var p = MobaLayout.PointAtArc(this.BlueToRed, arc);
        return this.Layout.NearestWalkable(waypoint.X - (p.Dy * offset), waypoint.Y + (p.Dx * offset));
    }

    /// <summary>Progress of my own outer turrets in my lane (where a bot that must stay behind holds).</summary>
    private double OwnOuterTurretProgress()
    {
        var team = MobaTeams.GetTeam(this);
        var towers = this.Layout.Towers.Where(tw => tw.Team == team && tw.Lane == this._laneNo && tw.Tier == 0).ToArray();
        return towers.Length == 0 ? 20 : towers.Average(tw => this.Progress(tw.Position.X, tw.Position.Y));
    }

    /// <summary>
    /// The structures of the whole map, from the picture all bots share (<see cref="MobaMapSnapshot"/>). A duelist looks for
    /// itself, as it did when the balance of the duels was measured.
    /// </summary>
    private IEnumerable<NPC.Monster> MapStructures(GameMap map)
        => this.DuelMode
            ? map.GetAttackablesInRange(new Point(128, 128), 400).OfType<NPC.Monster>().Where(m => MobaStructures.IsStructure(m))
            : MobaMapSnapshot.Structures(map);

    /// <summary>The champions of the whole map; like <see cref="MapStructures"/>.</summary>
    private IEnumerable<Player> MapChampions(GameMap map)
        => this.DuelMode
            ? map.GetAttackablesInRange(new Point(128, 128), 400).OfType<Player>().Where(p => p.IsMobaClone)
            : MobaMapSnapshot.Champions(map).Where(p => p.IsMobaClone && ReferenceEquals(p.CurrentMap, map));

    /// <summary>The live enemy turret of my lane nearest to my own base (what I must beat next).</summary>
    private NPC.Monster? FrontEnemyTurret(GameMap map)
        => this.MapStructures(map)
            .Where(m => m.IsAlive && MobaTeams.AreEnemies(this, m)
                && MobaStructures.GetStructureType(m) == MobaStructureType.Turret && MobaStructureSpawner.LaneOf(m) == this._laneNo)
            .OrderBy(m => this.Progress(m.Position.X, m.Position.Y))
            .FirstOrDefault();

    /// <summary>The live enemy inhibitor of my lane (what I must beat after its turrets).</summary>
    private NPC.Monster? FrontEnemyInhibitor(GameMap map)
        => this.MapStructures(map)
            .FirstOrDefault(m => m.IsAlive && MobaTeams.AreEnemies(this, m)
                && MobaStructures.GetStructureType(m) == MobaStructureType.Inhibitor && MobaStructureSpawner.LaneOf(m) == this._laneNo);

    /// <summary>The front enemy objective of my lane: its nearest live turret, then its inhibitor, then the enemy nexus (once it can be attacked).</summary>
    private NPC.Monster? FrontEnemyObjective(GameMap map)
        => this.FrontEnemyTurret(map)
            ?? this.FrontEnemyInhibitor(map)
            ?? this.MapStructures(map)
                .FirstOrDefault(m => m.IsAlive && MobaTeams.AreEnemies(this, m)
                    && MobaStructures.GetStructureType(m) == MobaStructureType.Nexus && !MobaStructureSpawner.IsShielded(m));

    /// <summary>
    /// Spends the bot's accrued champion skill points and stat points as it levels, so a
    /// developed bot is a real "full build" opponent to fight against. Skill points rank
    /// the loadout abilities round-robin toward the cap; stat points dump into the class's
    /// primary stat (up to <see cref="MobaStatEconomy.MaxPerStat"/>).
    /// Since 2026-10-01 the bot plays the build a human would: stat points go 35 % primary / 35 % VIT
    /// (mitigation) / 30 % AGI (critical), each capped, and master points follow the fill plan of the tree
    /// (<see cref="MobaMasterTree.NextNodeToFill"/>).
    /// </summary>
    private async ValueTask DevelopIfDueAsync()
    {
        var now = DateTime.UtcNow;
        if (now < this._nextDevelopUtc)
        {
            return;
        }

        this._nextDevelopUtc = now + TimeSpan.FromSeconds(1.5);

        if (this.SelectedCharacter is not { } character || this.Attributes is not { } attributes)
        {
            return;
        }

        this._developSkillCursor = await SpendPointsAsync(this, this._developSkillCursor).ConfigureAwait(false);
    }

    /// <summary>
    /// Spends the skill, buff, stat and master points a champion has, the way the bots do (also used to ready the champion of a person for a practice fight).
    /// </summary>
    /// <param name="champion">The champion.</param>
    /// <param name="skillCursor">Where the round-robin of the skill ranks goes on.</param>
    /// <returns>The new position of the round-robin.</returns>
    internal static async ValueTask<int> SpendPointsAsync(Player champion, int skillCursor)
    {
        if (champion.SelectedCharacter is not { } character || champion.Attributes is not { } attributes)
        {
            return skillCursor;
        }

        // The rush comes first once the level allows it, with its master points, before the rest of the tree takes them. A person walks the tree instead.
        if (champion is MobaBotPlayer)
        {
            await MobaRush.GrantAsync(champion).ConfigureAwait(false);
        }

        // Rank up loadout skills round-robin.
        var learned = character.LearnedSkills
            .Where(s => s.Skill is { } sk && (int)sk.SkillType <= (int)SkillType.AreaSkillExplicitTarget && s.Level < MobaSkills.SkillLevelCap)
            .ToList();
        var guard = 0;
        while (champion.MobaSkillPoints > 0 && learned.Count > 0 && guard++ < 64)
        {
            var entry = learned[skillCursor % learned.Count];
            skillCursor++;
            if (MobaSkills.TryLevelUp(champion, entry.Skill!.Number) != MobaSkills.SkillUpResult.Ok)
            {
                learned.Remove(entry);
            }
        }

        // The buff points go into the buffs the same way.
        var buffs = character.LearnedSkills
            .Where(s => s.Skill is { } sk && MobaSkills.IsBuff((short)sk.Number) && s.Level < MobaSkills.SkillLevelCap)
            .ToList();
        guard = 0;
        while (champion.MobaBuffPoints > 0 && buffs.Count > 0 && guard++ < 64)
        {
            var entry = buffs[guard % buffs.Count];
            if (MobaSkills.TryLevelUp(champion, entry.Skill!.Number) != MobaSkills.SkillUpResult.Ok)
            {
                buffs.Remove(entry);
            }
        }

        // Spend stat points the way a human would: primary stat for damage, VIT for mitigation, AGI for crit.
        var available = (int)Math.Max(0, character.LevelUpPoints);
        if (available > 0)
        {
            var primary = MobaPassives.FamilyOf(champion) switch
            {
                MobaFamily.Knight or MobaFamily.RageFighter => Stats.BaseStrength,
                MobaFamily.Elf => Stats.BaseAgility,
                MobaFamily.DarkLord => Stats.BaseLeadership,
                _ => Stats.BaseEnergy,
            };

            // (stat, share of every batch). The primary of an Elf is AGI itself, so it gets AGI's share too.
            var plan = new List<(AttributeDefinition Stat, double Share)>
            {
                (primary, 0.35),
                (Stats.BaseVitality, 0.35),
                (Stats.BaseAgility, 0.30),
            };

            var batch = available;
            foreach (var (stat, share) in plan)
            {
                if (character.LevelUpPoints <= 0)
                {
                    break;
                }

                InvestStat(character, attributes, stat, (int)Math.Ceiling(batch * share));
            }

            // Whatever is left (a stat hit its cap): top up the planned stats, then the other stats of the class.
            foreach (var stat in plan.Select(p => p.Stat).Concat(new[] { Stats.BaseEnergy, Stats.BaseStrength }).Distinct())
            {
                if (character.LevelUpPoints <= 0)
                {
                    break;
                }

                InvestStat(character, attributes, stat, (int)character.LevelUpPoints);
            }
        }

        // Master tree: the fill plan of a player (offense / defense half-way, crit, then the rest, then health and mana).
        if (character.MasterLevelUpPoints > 0)
        {
            var action = new PlayerActions.Character.AddMasterPointAction();
            var guardPoints = 0;
            while (character.MasterLevelUpPoints > 0 && guardPoints++ < 200 && MobaMasterTree.NextNodeToFill(champion) is { } node)
            {
                var before = character.MasterLevelUpPoints;
                await action.AddMasterPointAsync(champion, (ushort)node.Number).ConfigureAwait(false);
                if (character.MasterLevelUpPoints >= before)
                {
                    break;
                }
            }
        }

        return skillCursor;
    }

    private static void InvestStat(DataModel.Entities.Character character, IAttributeSystem attributes, AttributeDefinition stat, int wanted)
    {
        if (character.CharacterClass?.GetStatAttribute(stat) is not { IncreasableByPlayer: true } || wanted <= 0)
        {
            return;
        }

        var invested = (int)Math.Round(attributes[stat] - MobaCloneFactory.BaselineStatValue);
        var room = Math.Max(0, MobaStatEconomy.MaxPerStat - invested);
        var applied = Math.Min(Math.Min(wanted, (int)Math.Max(0, character.LevelUpPoints)), room);
        if (applied > 0)
        {
            attributes[stat] += applied;
            character.LevelUpPoints -= applied;
        }
    }

    /// <summary>Skill numbers a family should reach for FIRST when off cooldown (its "core rotation"), highest impact first.</summary>
    private static readonly Dictionary<MobaFamily, short[]> CorePriority = new()
    {
        [MobaFamily.Knight] = new short[] { 232, 43, 42, 41, 22, 21 },
        [MobaFamily.RageFighter] = new short[] { 263, 262, 261, 55, 56, 60 },
        [MobaFamily.Elf] = new short[] { 51, 235, 52, 24, 67, 76 },
        [MobaFamily.Wizard] = new short[] { 39, 2, 3, 5, 9, 8 },
        [MobaFamily.Summoner] = new short[] { 238, 237, 214, 215, 230, 45 },
        [MobaFamily.DarkLord] = new short[] { 65, 64, 60, 62, 66, 3 },
    };

    /// <summary>How long a bot only auto-attacks after running dry, before it will spend mana on skills again.</summary>
    private static readonly TimeSpan ManaConserve = TimeSpan.FromSeconds(4);

    private DateTime LastUseOf(short skillNumber) => this._lastSkillUseUtc.TryGetValue(skillNumber, out var lastUse) ? lastUse : DateTime.MinValue;

    /// <summary>Whether the bot has used a skill and its window to keep firing it is still open.</summary>
    private bool HoldsSkill(short skillNumber, DateTime now)
        => this._lastSkillUseUtc.ContainsKey(skillNumber) && this.MobaSkillGraceEnds.TryGetValue(skillNumber, out var graceEnd) && graceEnd > now;

    private async ValueTask CastNextOrAttackAsync(IAttackable target)
    {
        var now = this.MobaClockUtc;
        var a = this.Attributes;
        var manaPct = a is null ? 1f : Math.Clamp(a[Stats.CurrentMana] / Math.Max(1f, a[Stats.MaximumMana]), 0f, 1f);

        // --- mana management: dump skills -> run dry -> auto-attack only for a few seconds ---
        if (now < this._manaConserveUntilUtc)
        {
            if (manaPct >= 0.45f)
            {
                // recovered early - resume casting
                this._manaConserveUntilUtc = default;
            }
            else
            {
                await target.AttackByAsync(this, null, false).ConfigureAwait(false);
                return;
            }
        }

        var skills = this.SelectedCharacter?.LearnedSkills
            .Where(s => s.Skill is { } sk && (int)sk.SkillType <= (int)SkillType.AreaSkillExplicitTarget && !MobaSkills.IsInactive(this, s)) // same rule as a player: a kit skill without rank cannot be cast
            .ToList() ?? new List<SkillEntry>();

        // The Earthshake comes with the Dark Horse (it is not a learned skill): the bot casts it like the player who has the horse switched on.
        if (MobaPets.IsHorseActive(this) && this.SkillList?.GetSkill((ushort)MobaPets.EarthshakeSkill) is { Skill: not null } quake)
        {
            skills.Add(quake);
        }

        // With the rush, the Cyclone leaves the attacks: the rush takes its place, also as the first step of the combo (2026-12-01).
        var hasRush = MobaRush.Has(this);
        if (hasRush)
        {
            skills.RemoveAll(s => s.Skill?.Number == MobaRush.ReplacedComboSkill);
        }

        // A combo class walks the steps of ITS combo definition (the server's, so the bot completes the same combo a player does: 2026-11-24 the stages were guessed and
        // stage 2 asked for skills that only count as a first step, so no combo was ever completed). Each step needs one of its skills, different from the one of the step
        // before; if a later step has nothing ready the combo is abandoned (skipping a step would break it) and the normal rotation goes on.
        // The definition of an earlier class counts too, like for a player: only the Blade Knight carries it, so a Blade Master bot never combined (2026-12-01).
        var comboDefinition = this.SelectedCharacter?.CharacterClass is null ? null : this.DetermineComboDefinition();
        if (skills.Count > 0 && this.ComboState is not null && comboDefinition is not null && manaPct > 0.15f && (!this.DuelMode || this.DuelCombos))
        {
            var orders = comboDefinition.Steps.Select(st => st.Order).Distinct().OrderBy(o => o).ToList();
            if (this._comboStep >= orders.Count || now > this._comboResetUtc)
            {
                this._comboStep = 0;
            }

            var order = orders[this._comboStep];
            var last = orders.Count - 1 == this._comboStep;
            var pool = comboDefinition.Steps.Where(st => st.Order == order && st.Skill is not null && (!last || st.IsFinalStep)).Select(st => MobaRush.InPlaceOf(hasRush, (short)st.Skill!.Number)).ToHashSet();
            var core = CorePriority.TryGetValue(MobaPassives.FamilyOf(this), out var comboCore) ? comboCore : Array.Empty<short>();
            var comboEntry = skills
                .Where(sk => pool.Contains((short)sk.Skill!.Number) && (this._comboStep == 0 || (short)sk.Skill.Number != this._lastComboSkill) && !MobaCooldowns.IsOnCooldown(this, sk.Skill.Number, now))
                .OrderBy(sk => Array.IndexOf(core, (short)sk.Skill!.Number) is var i && i >= 0 ? i : 100)
                .FirstOrDefault();

            if (comboEntry is not null && await this.TryUseSkillAsync(comboEntry, target).ConfigureAwait(false))
            {
                this._lastComboSkill = (short)comboEntry.Skill!.Number;
                this._comboStep = this._comboStep + 1 >= orders.Count ? 0 : this._comboStep + 1;
                this._comboResetUtc = now + TimeSpan.FromSeconds(3);
                if (this._comboStep == 0)
                {
                    this.DuelCasts.AddOrUpdate(-1, 1, (_, n) => n + 1);   // key -1: combos completed (the duel report counts them)
                }

                return;
            }

            if (this._comboStep > 0)
            {
                this._comboStep = 0;   // the next step has nothing ready: abandon the combo, go on with the rotation
            }
        }


        // Skill pick: core-rotation skills first (highest impact), then everything else
        // round-robin so the whole kit gets used, not just one button.
        if (skills.Count > 0 && manaPct > 0.10f)
        {
            var core = CorePriority.TryGetValue(MobaPassives.FamilyOf(this), out var pri) ? pri : Array.Empty<short>();
            // Duels: like a player, the duelist keeps throwing the SAME skill while its window is open (MobaCooldowns.GraceWindow, 3 s: "so a champion can keep firing it",
            // 2026-11-29) and then takes the one used LEAST recently, so it rotates through ALL its skills (2026-11-25: with the fixed priority two of the four were never
            // cast). Between 2026-11-25 and 11-29 it changed skill on every blow, so four skills were over in 2 to 4 seconds. Combos (above) still change on every step.
            var ordered = (this.DuelMode
                    ? skills
                        .OrderByDescending(s => this.HoldsSkill((short)s.Skill!.Number, now))
                        .ThenBy(s => this.HoldsSkill((short)s.Skill!.Number, now) ? DateTime.MaxValue - this.LastUseOf((short)s.Skill!.Number) : TimeSpan.Zero)
                        .ThenBy(s => this.LastUseOf((short)s.Skill!.Number))
                    : skills.OrderBy(s =>
                    {
                        var idx = Array.IndexOf(core, (short)s.Skill!.Number);
                        return idx >= 0 ? idx : 100 + ((this._skillCursor + s.Skill!.Number) % 50);
                    }))
                .ToList();

            foreach (var entry in ordered)
            {
                if (MobaCooldowns.IsOnCooldown(this, entry.Skill!.Number, now)
                    || (this._pacedUntilUtc.TryGetValue((short)entry.Skill!.Number, out var pacedUntil) && pacedUntil > DateTime.UtcNow))
                {
                    continue;
                }

                if (await this.TryUseSkillAsync(entry, target).ConfigureAwait(false))
                {
                    this._skillCursor++;
                    this._lastSkillUseUtc[(short)entry.Skill!.Number] = now;
                    return;
                }

                // Consume failed = not enough mana for this skill. If we're already low,
                // drop into conserve mode (auto-attack only) so it reads as a human running
                // out of mana mid-fight and backing off to basics.
                if (manaPct < 0.30f)
                {
                    this._manaConserveUntilUtc = now + ManaConserve;
                    MobaLog.Detail(this).LogInformation(
                        "[MOBA-AI] {Name} OUT OF MANA ({Pct:P0}) - auto-attacks only for {Sec}s",
                        this.Name,
                        manaPct,
                        (int)ManaConserve.TotalSeconds);
                    break;
                }
            }
        }
        else if (a is not null && manaPct <= 0.10f && this._manaConserveUntilUtc == default)
        {
            this._manaConserveUntilUtc = now + ManaConserve;
            MobaLog.Detail(this).LogInformation("[MOBA-AI] {Name} OUT OF MANA ({Pct:P0}) - auto-attacks only for {Sec}s", this.Name, manaPct, (int)ManaConserve.TotalSeconds);
        }

        // Nothing castable this tick: basic attack.
        await target.AttackByAsync(this, null, false).ConfigureAwait(false);
    }

    /// <summary>
    /// Applies a skill the bot already paid for: faces the target, registers it with the
    /// combo state machine (the bot bypasses the handlers that normally do this), deals the
    /// damage and broadcasts the cast animation.
    /// </summary>
    private async ValueTask FireSkillAsync(SkillEntry entry, IAttackable target)
    {
        if (entry.Skill is not { } skill)
        {
            return;
        }

        this.Rotation = this.Position.GetDirectionTo(target.Position);

        var isCombo = false;
        if (this.ComboState is { } combo)
        {
            isCombo = await combo.RegisterSkillAsync(skill).ConfigureAwait(false);
        }

        var mana = this.Attributes?[Stats.CurrentMana] ?? 0f;
        MobaLog.Detail(this).LogInformation(
            "[MOBA-AI] {Name} cast {Skill}#{Num}{Combo} -> {Target} @ {Tx},{Ty} (comboStep {Step}, mana {Mana:F0})",
            this.Name,
            skill.Name,
            skill.Number,
            isCombo ? " [combo]" : string.Empty,
            (target as Player)?.Name ?? (target as NPC.Monster)?.Definition?.Designation ?? "?",
            target.Position.X,
            target.Position.Y,
            this._comboStep,
            mana);

        var hit = await target.AttackByAsync(this, entry, isCombo).ConfigureAwait(false);
        var effectApplied = false;
        if (hit is { } h)
        {
            effectApplied = await target.TryApplyElementalEffectsAsync(this, entry, h).ConfigureAwait(false);
        }

        await this.ForEachWorldObserverAsync<Views.World.IShowSkillAnimationPlugIn>(
            p => p.ShowSkillAnimationAsync(this, target, skill, effectApplied), true).ConfigureAwait(false);

        // The same rule as a person (MobaCastPace): the same attack cannot be cast again before its pose is over; another one can follow at once (the combo).
        if (MobaCastPace.Of(this, (short)skill.Number) is { Ticks: > 0 } pace)
        {
            this._pacedUntilUtc[(short)skill.Number] = DateTime.UtcNow + pace;
        }
    }

    private int GetMeleeAttackRange()
        => MobaCombatStats.AttackRangeOf(MobaPassives.FamilyOf(this));

    private static Point StepToward(Point from, Point to, int stopShortBy)
    {
        var dx = to.X - from.X;
        var dy = to.Y - from.Y;
        var len = Math.Sqrt((dx * dx) + (dy * dy));
        if (len <= stopShortBy)
        {
            return from;
        }

        // Clamp the hop to MaxStepTiles - MoveAsync teleports, so an uncapped step blinks
        // the bot the whole way to `to`.
        var travel = Math.Min(len - stopShortBy, MaxStepTiles);
        var scale = travel / len;
        var nx = (int)Math.Round(from.X + (dx * scale));
        var ny = (int)Math.Round(from.Y + (dy * scale));
        return new Point((byte)Math.Clamp(nx, 0, 255), (byte)Math.Clamp(ny, 0, 255));
    }
}
