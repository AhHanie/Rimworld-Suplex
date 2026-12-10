using Verse;

namespace Suplex;

internal sealed class SuplexMove : IExposable
{
    private const int ImpactDelayTicks = 34;

    internal Pawn Attacker;
    internal Pawn Victim;
    internal int PlayerJobId = -1;
    internal Verb RaiderVerb;
    internal IntVec3 AttackerCell;
    internal IntVec3 VictimCell;
    internal IntVec3 LandingCell = IntVec3.Invalid;
    internal Rot4 AttackerFacing;
    internal Rot4 VictimFacing;
    internal int StartTick;
    internal bool Landed;
    internal bool CheckedRaiderCooldown;
    internal int RaiderCooldownExtension;

    internal bool IsPlayerMove => PlayerJobId >= 0;
    internal int ImpactTick => StartTick + ImpactDelayTicks;
    internal int EndTick => StartTick + SuplexDefOf.Suplex_Attacker.durationTicks;

    public void ExposeData()
    {
        Scribe_References.Look(ref Attacker, "attacker");
        Scribe_References.Look(ref Victim, "victim");
        Scribe_Values.Look(ref PlayerJobId, "playerJobId", -1);
        Scribe_References.Look(ref RaiderVerb, "raiderVerb");
        Scribe_Values.Look(ref AttackerCell, "attackerCell");
        Scribe_Values.Look(ref VictimCell, "victimCell");
        Scribe_Values.Look(ref LandingCell, "landingCell", IntVec3.Invalid);
        Scribe_Values.Look(ref AttackerFacing, "attackerFacing");
        Scribe_Values.Look(ref VictimFacing, "victimFacing");
        Scribe_Values.Look(ref StartTick, "startTick");
        Scribe_Values.Look(ref Landed, "landed");
        Scribe_Values.Look(ref CheckedRaiderCooldown, "checkedRaiderCooldown");
        Scribe_Values.Look(ref RaiderCooldownExtension, "raiderCooldownExtension");
    }
}
