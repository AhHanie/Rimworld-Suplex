using Verse;

namespace Suplex;

public class Stance_SuplexHold : Stance_Busy
{
    private Stance_Cooldown previousCooldown;
    internal Pawn Attacker;

    public Stance_SuplexHold()
    {
    }

    internal Stance_SuplexHold(int ticks, Pawn attacker, LocalTargetInfo focus, Stance previous)
        : base(ticks, focus, null)
    {
        Attacker = attacker;
        neverAimWeapon = true;
        if (previous?.GetType() == typeof(Stance_Cooldown))
        {
            previousCooldown = (Stance_Cooldown)previous;
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref Attacker, "suplexAttacker");
        Scribe_Deep.Look(ref previousCooldown, "suplexPreviousCooldown");
    }

    public override void StanceTick()
    {
        if (previousCooldown != null && !stanceTracker.stunner.Stunned)
        {
            previousCooldown.ticksLeft--;
        }
        if (--ticksLeft <= 0)
        {
            Expire();
        }
    }

    protected override void Expire()
    {
        if (stanceTracker.curStance == this)
        {
            stanceTracker.SetStance(previousCooldown is { ticksLeft: > 0 } ? previousCooldown : new Stance_Mobile());
        }
    }

    internal void Release() => Expire();
}

public class Stance_SuplexCooldown : Stance_Cooldown
{
    public Stance_SuplexCooldown()
    {
    }

    internal Stance_SuplexCooldown(int ticks, Pawn victim) : base(ticks, victim, null)
    {
        neverAimWeapon = true;
    }
}
