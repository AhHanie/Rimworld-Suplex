using System.Collections.Generic;
using Verse;

namespace Suplex;

public class GameComponent_Suplex : GameComponent
{
    private Dictionary<int, int> recovery = new();
    private Dictionary<int, Streak> streaks = new();
    private List<int> streakKeys;
    private List<Streak> streakValues;
    private int nextSweepTick;

    public GameComponent_Suplex(Game game)
    {
    }

    public override void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            ExpireEntries(GenTicks.TicksGame);
        }
        Scribe_Collections.Look(ref recovery, "suplexRecovery", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref streaks, "suplexStreaks", LookMode.Value, LookMode.Deep,
            ref streakKeys, ref streakValues);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            recovery ??= new();
            streaks ??= new();
        }
    }

    public override void LoadedGame()
    {
        ExpireEntries(GenTicks.TicksGame);
    }

    internal bool IsRecovering(Pawn pawn, int tick)
    {
        int id = pawn.thingIDNumber;
        if (!recovery.TryGetValue(id, out int expiry))
        {
            return false;
        }
        if (tick < expiry)
        {
            return true;
        }
        recovery.Remove(id);
        return false;
    }

    internal void RecordLanding(Pawn attacker, Pawn victim, int tick, int stunTicks)
    {
        if (tick >= nextSweepTick)
        {
            ExpireEntries(tick);
        }
        recovery[victim.thingIDNumber] = tick + stunTicks + SuplexUtility.RecoveryTicks;
        int id = attacker.thingIDNumber;
        if (!streaks.TryGetValue(id, out Streak streak) || streak.ExpiredAt(tick))
        {
            streak = new Streak { Threshold = Rand.RangeInclusive(SuplexUtility.MinStreakThreshold,
                SuplexUtility.MaxStreakThreshold) };
            streaks[id] = streak;
        }
        streak.LastSuccessTick = tick;
        streak.Count++;
        if (streak.Count >= streak.Threshold)
        {
            streaks.Remove(id);
            Hediff pain = attacker.health.hediffSet.GetFirstHediffOfDef(SuplexDefOf.Suplex_BackPain);
            if (pain == null)
            {
                attacker.health.AddHediff(SuplexDefOf.Suplex_BackPain);
            }
            else
            {
                pain.TryGetComp<HediffComp_Disappears>()?.ResetElapsedTicks();
            }
        }
    }

    private void ExpireEntries(int tick)
    {
        nextSweepTick = tick + SuplexUtility.StreakExpiryTicks;
        foreach (var entry in recovery)
        {
            if (tick >= entry.Value)
            {
                recovery.Remove(entry.Key);
            }
        }
        foreach (var entry in streaks)
        {
            if (entry.Value == null || entry.Value.ExpiredAt(tick))
            {
                streaks.Remove(entry.Key);
            }
        }
    }

    private sealed class Streak : IExposable
    {
        internal int Count;
        internal int Threshold;
        internal int LastSuccessTick;

        internal bool ExpiredAt(int tick) => tick >= LastSuccessTick + SuplexUtility.StreakExpiryTicks;

        public void ExposeData()
        {
            Scribe_Values.Look(ref Count, "count");
            Scribe_Values.Look(ref Threshold, "threshold");
            Scribe_Values.Look(ref LastSuccessTick, "lastSuccessTick");
        }
    }
}
