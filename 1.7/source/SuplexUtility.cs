using System;
using RimWorld;
using Verse;
using Verse.AI;

namespace Suplex;

internal enum SuplexFailure
{
    None,
    Unavailable,
    CannotFight,
    Busy,
    Recovering,
    MeleeSkill,
    NoPath,
    NoLandingSpace
}

internal static class SuplexUtility
{
    internal const int RecoveryTicks = 120;
    internal const int StreakExpiryTicks = 600;
    internal const int MinStreakThreshold = 2;
    internal const int MaxStreakThreshold = 3;
    internal const float GroundCrackScale = 1.5f;

    internal static bool StandingOnMap(Pawn pawn, Map map)
    {
        return pawn != null && pawn.Spawned && pawn.Map == map && !pawn.Dead && !pawn.Downed
            && pawn.GetPosture() == PawnPosture.Standing;
    }

    internal static SuplexFailure Check(Pawn attacker, Pawn victim, MapComponent_Suplex component,
        SuplexMove ownMove = null)
    {
        if (component == null || attacker == victim || !StandingOnMap(attacker, component.Map)
            || !StandingOnMap(victim, component.Map) || !attacker.RaceProps.Humanlike
            || !victim.RaceProps.Humanlike || !attacker.HostileTo(victim)
            || attacker.stances?.stunner == null || attacker.stances.curStance == null
            || victim.stances?.stunner == null || victim.stances.curStance == null
            || attacker.Drawer?.renderer?.renderTree == null || victim.Drawer?.renderer?.renderTree == null)
        {
            return SuplexFailure.Unavailable;
        }
        if (!attacker.kindDef.canMeleeAttack || attacker.meleeVerbs == null
            || attacker.WorkTagIsDisabled(WorkTags.Violent)
            || !attacker.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))
        {
            return SuplexFailure.CannotFight;
        }
        if (component.HasOtherMove(attacker, ownMove) || component.HasOtherMove(victim, ownMove))
        {
            return SuplexFailure.Busy;
        }
        if (Current.Game.GetComponent<GameComponent_Suplex>().IsRecovering(victim, GenTicks.TicksGame))
        {
            return SuplexFailure.Recovering;
        }
        SkillRecord attackerMelee = attacker.skills?.GetSkill(SkillDefOf.Melee);
        SkillRecord victimMelee = victim.skills?.GetSkill(SkillDefOf.Melee);
        if (attackerMelee == null || victimMelee == null || attackerMelee.TotallyDisabled
            || attackerMelee.Level <= victimMelee.Level)
        {
            return SuplexFailure.MeleeSkill;
        }
        return SuplexFailure.None;
    }

    internal static bool CanTouch(Pawn attacker, Pawn victim)
    {
        return attacker.CanReachImmediate(victim, PathEndMode.Touch);
    }

    internal static IntVec3 FindLandingCell(Pawn attacker, Pawn victim)
    {
        IntVec3 origin = attacker.Position;
        IntVec3 gap = victim.Position - origin;
        IntVec3 rear = gap == IntVec3.Zero
            ? attacker.Rotation.Opposite.FacingCell
            : new IntVec3(-Math.Sign(gap.x), 0, -Math.Sign(gap.z));
        IntVec3 landing = origin + rear;
        if (CanLandAt(victim, origin, landing))
        {
            return landing;
        }

        IntVec3 first;
        IntVec3 second;
        if (rear.x != 0 && rear.z != 0)
        {
            first = origin + new IntVec3(rear.x, 0, 0);
            second = origin + new IntVec3(0, 0, rear.z);
        }
        else
        {
            IntVec3 side = new(rear.z, 0, -rear.x);
            first = landing + side;
            second = landing - side;
        }
        if (CanLandAt(victim, origin, first))
        {
            return first;
        }
        return CanLandAt(victim, origin, second) ? second : IntVec3.Invalid;
    }

    internal static bool CanLandAt(Pawn victim, IntVec3 attackerCell, IntVec3 landingCell)
    {
        Map map = victim.Map;
        return landingCell != attackerCell && landingCell.InBounds(map) && landingCell.StandableBy(map, victim)
            && landingCell.GetDoor(map) is not { Open: false } && landingCell.GetFirstPawn(map) == null
            && TouchPathEndModeUtility.IsAdjacentOrInsideAndAllowedToTouch(attackerCell, landingCell, map.pathing.For(victim));
    }

    internal static bool CanAct(Pawn attacker, Pawn victim, Verb raiderVerb)
    {
        Pawn_StanceTracker stances = attacker.stances;
        return !stances.stunner.Stunned && (!stances.curStance.StanceBusy
            || (raiderVerb != null && stances.curStance is Stance_Warmup { ticksLeft: <= 0 } warmup
                && warmup.verb == raiderVerb && warmup.focusTarg.Thing == victim));
    }

    internal static bool IsHostileRaider(Pawn pawn)
    {
        return !pawn.IsPrisoner && pawn.Faction != Faction.OfPlayer && pawn.HostileTo(Faction.OfPlayer);
    }
}
