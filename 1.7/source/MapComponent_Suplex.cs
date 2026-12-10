using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Suplex;

public class MapComponent_Suplex : MapComponent
{
    private List<SuplexMove> activeMoves = new();
    private readonly Dictionary<Pawn, SuplexMove> activeByPawn = new();
    private HashSet<Pawn> raidParticipants = new();

    internal Map Map => map;

    public MapComponent_Suplex(Map map) : base(map)
    {
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref activeMoves, "suplexActiveMoves", LookMode.Deep);
        Scribe_Collections.Look(ref raidParticipants, "suplexRaidParticipants", LookMode.Reference);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            activeMoves ??= new();
            raidParticipants ??= new();
        }
    }

    public override void FinalizeInit()
    {
        raidParticipants.RemoveWhere(pawn => pawn == null || pawn.Destroyed || pawn.Dead);
        activeByPawn.Clear();

        int tick = GenTicks.TicksGame;
        for (int i = activeMoves.Count - 1; i >= 0; i--)
        {
            SuplexMove move = activeMoves[i];
            if (move == null || HasOtherMove(move.Attacker) || HasOtherMove(move.Victim))
            {
                activeMoves.RemoveAt(i);
                continue;
            }
            if (!OnAnchors(move) || !StillOwned(move) || (move.Landed && tick >= move.EndTick)
                || (!move.Landed && !CanLand(move)))
            {
                FinishAt(i);
                continue;
            }
            IndexMove(move);
            StartClips(move);
        }
    }

    internal void RegisterRaiders(List<Pawn> pawns)
    {
        foreach (Pawn pawn in pawns)
        {
            if (pawn.RaceProps.Humanlike)
            {
                raidParticipants.Add(pawn);
            }
        }
    }

    internal bool IsRaidParticipant(Pawn pawn)
    {
        return raidParticipants.Contains(pawn) && SuplexUtility.IsHostileRaider(pawn);
    }

    internal bool HasOtherMove(Pawn pawn, SuplexMove ownMove = null)
    {
        return pawn != null && activeByPawn.TryGetValue(pawn, out SuplexMove move) && move != ownMove;
    }

    internal bool OwnsPlayerMove(Pawn pawn, int jobId)
    {
        return activeByPawn.TryGetValue(pawn, out SuplexMove move) && move.Attacker == pawn
            && move.PlayerJobId == jobId;
    }

    internal bool IsSameCellPair(Pawn pawn, Pawn other)
    {
        return activeByPawn.TryGetValue(pawn, out SuplexMove move) && move.AttackerCell == move.VictimCell
            && pawn.Position == move.AttackerCell && other.Position == move.AttackerCell
            && (move.Attacker == other || move.Victim == other);
    }

    internal bool TryStart(Pawn attacker, Pawn victim, int playerJobId = -1, Verb raiderVerb = null,
        float chance = 1f)
    {
        if (SuplexUtility.Check(attacker, victim, this) != SuplexFailure.None
            || !SuplexUtility.CanAct(attacker, victim, raiderVerb) || !SuplexUtility.CanTouch(attacker, victim))
        {
            return false;
        }
        IntVec3 landingCell = SuplexUtility.FindLandingCell(attacker, victim);
        if (!landingCell.IsValid)
        {
            return false;
        }
        if (raiderVerb != null && (!raiderVerb.CanHitTarget(victim) || (chance < 1f && !Rand.Chance(chance))))
        {
            return false;
        }

        IntVec3 delta = victim.Position - attacker.Position;
        Rot4 facing = delta == IntVec3.Zero ? attacker.Rotation
            : Pawn_RotationTracker.RotFromAngleBiased(delta.ToVector3().AngleFlat());
        var move = new SuplexMove
        {
            Attacker = attacker,
            Victim = victim,
            PlayerJobId = playerJobId,
            RaiderVerb = raiderVerb,
            AttackerCell = attacker.Position,
            VictimCell = victim.Position,
            LandingCell = landingCell,
            AttackerFacing = facing,
            VictimFacing = facing.Opposite,
            StartTick = GenTicks.TicksGame
        };
        activeMoves.Add(move);
        IndexMove(move);

        attacker.pather.StopDead();
        int holdTicks = SuplexDefOf.Suplex_Attacker.durationTicks + 1;
        if (move.IsPlayerMove)
        {
            attacker.stances.SetStance(new Stance_SuplexCooldown(holdTicks, victim));
        }
        LocalTargetInfo victimFocus = delta == IntVec3.Zero
            ? move.VictimCell + move.VictimFacing.FacingCell
            : attacker;
        Stance previousStance = victim.stances.curStance;
        victim.stances.SetStance(new Stance_SuplexHold(holdTicks, attacker, victimFocus, previousStance));
        if (previousStance is Stance_Warmup warmup)
        {
            warmup.Interrupt();
        }
        StartClips(move);
        return true;
    }

    public override void MapComponentTick()
    {
        if (activeMoves.Count == 0)
        {
            return;
        }

        int tick = GenTicks.TicksGame;
        for (int i = activeMoves.Count - 1; i >= 0; i--)
        {
            SuplexMove move = activeMoves[i];
            if (!OnAnchors(move) || !StillOwned(move) || !OwnsClips(move))
            {
                FinishAt(i);
                continue;
            }
            if (!move.Landed)
            {
                if (!CanLand(move))
                {
                    FinishAt(i);
                    continue;
                }
                if (!move.IsPlayerMove && !move.CheckedRaiderCooldown)
                {
                    ExtendRaiderCooldown(move, tick);
                }
                if (tick >= move.ImpactTick)
                {
                    ApplyImpact(move, tick);
                }
            }
            if (tick >= move.EndTick && i < activeMoves.Count && activeMoves[i] == move)
            {
                FinishAt(i);
            }
        }
    }

    internal void CancelPlayerMove(Pawn pawn, int jobId)
    {
        if (OwnsPlayerMove(pawn, jobId))
        {
            FinishAt(activeMoves.IndexOf(activeByPawn[pawn]));
        }
    }

    internal void NotifyDespawned(Pawn pawn)
    {
        raidParticipants?.Remove(pawn);
        if (activeByPawn.TryGetValue(pawn, out SuplexMove move))
        {
            FinishAt(activeMoves.IndexOf(move));
        }
    }

    private void IndexMove(SuplexMove move)
    {
        activeByPawn.Add(move.Attacker, move);
        activeByPawn.Add(move.Victim, move);
    }

    private bool OnAnchors(SuplexMove move)
    {
        return move.Attacker != move.Victim && SuplexUtility.StandingOnMap(move.Attacker, map)
            && SuplexUtility.StandingOnMap(move.Victim, map) && move.Attacker.Position == move.AttackerCell
            && move.Victim.Position == (move.Landed ? move.LandingCell : move.VictimCell);
    }

    private static bool StillOwned(SuplexMove move)
    {
        if (move.Attacker.stances?.stunner == null || move.Attacker.stances.stunner.Stunned)
        {
            return false;
        }
        if (move.IsPlayerMove)
        {
            return GetPlayerDriver(move) != null && move.Attacker.IsPlayerControlled && PlayerCooldown(move) != null;
        }
        return RaiderCooldown(move) != null;
    }

    private bool CanLand(SuplexMove move)
    {
        return VictimHold(move) != null
            && (move.IsPlayerMove || IsRaidParticipant(move.Attacker))
            && SuplexUtility.Check(move.Attacker, move.Victim, this, move) == SuplexFailure.None
            && SuplexUtility.CanTouch(move.Attacker, move.Victim)
            && SuplexUtility.CanLandAt(move.Victim, move.AttackerCell, move.LandingCell);
    }

    private static JobDriver_Suplex GetPlayerDriver(SuplexMove move)
    {
        return move.IsPlayerMove && move.Attacker?.CurJob?.loadID == move.PlayerJobId
            ? move.Attacker.jobs.curDriver as JobDriver_Suplex
            : null;
    }

    private static Stance_SuplexCooldown PlayerCooldown(SuplexMove move)
    {
        return move.Attacker?.stances?.curStance is Stance_SuplexCooldown cooldown
            && cooldown.startedTick == move.StartTick && cooldown.focusTarg.Thing == move.Victim ? cooldown : null;
    }

    private static Stance_Cooldown RaiderCooldown(SuplexMove move)
    {
        return move.RaiderVerb != null && move.Attacker?.stances?.curStance is Stance_Cooldown cooldown
            && cooldown.verb == move.RaiderVerb && cooldown.startedTick == move.StartTick
            && cooldown.focusTarg == RaiderCooldownFocus(move) ? cooldown : null;
    }

    private static LocalTargetInfo RaiderCooldownFocus(SuplexMove move)
    {
        return move.Landed ? move.AttackerCell + move.AttackerFacing.FacingCell : move.Victim;
    }

    private static Stance_SuplexHold VictimHold(SuplexMove move)
    {
        return move.Victim?.stances?.curStance is Stance_SuplexHold hold
            && hold.startedTick == move.StartTick && hold.Attacker == move.Attacker ? hold : null;
    }

    private static void ExtendRaiderCooldown(SuplexMove move, int tick)
    {
        Stance_Cooldown cooldown = RaiderCooldown(move);
        move.RaiderCooldownExtension = Math.Max(0, move.EndTick - tick + 1 - cooldown.ticksLeft);
        cooldown.ticksLeft += move.RaiderCooldownExtension;
        move.CheckedRaiderCooldown = true;
    }

    private void ApplyImpact(SuplexMove move, int tick)
    {
        Stance_Cooldown raiderCooldown = RaiderCooldown(move);
        move.Landed = true;
        Pawn victim = move.Victim;
        var stunner = victim.stances.stunner;
        stunner.StunFor(ModSettings.StunTicks, move.Attacker, disableRotation: true);
        if (raiderCooldown != null)
        {
            raiderCooldown.focusTarg = RaiderCooldownFocus(move);
        }
        victim.Position = move.LandingCell;
        victim.pather.ResetToCurrentPosition();
        victim.Drawer.tweener.ResetTweenedPosToRoot();
        victim.Rotation = move.VictimFacing;
        VictimHold(move)?.Release();
        Current.Game.GetComponent<GameComponent_Suplex>().RecordLanding(move.Attacker, victim, tick, stunner.StunTicksLeft);
        FleckMaker.Static(move.LandingCell, map, SuplexDefOf.GroundCrack, SuplexUtility.GroundCrackScale);
    }

    private static void StartClips(SuplexMove move)
    {
        Vector3 delta = (move.VictimCell - move.AttackerCell).ToVector3();
        if (move.AttackerCell == move.VictimCell)
        {
            delta = move.AttackerFacing.FacingCell.ToVector3() * 0.32f;
        }
        Vector3 victimTravel = (move.LandingCell - move.VictimCell).ToVector3();
        float angleSign = victimTravel.x < 0f ? -1f : 1f;
        StartClip(move.Attacker, SuplexDefOf.Suplex_Attacker, move.StartTick, move.AttackerFacing, delta, angleSign);
        StartClip(move.Victim, SuplexDefOf.Suplex_Victim, move.StartTick, move.VictimFacing, victimTravel, angleSign,
            move.VictimCell);
    }

    private static void StartClip(Pawn pawn, AnimationDef clip, int tick, Rot4 facing, Vector3 travel,
        float angleSign, IntVec3? origin = null)
    {
        pawn.Rotation = facing;
        AnimationWorker_Suplex.SetGeometry(pawn, travel, facing, angleSign, origin);
        PawnRenderer renderer = pawn.Drawer.renderer;
        renderer.SetAnimation(clip);
        renderer.renderTree.animationStartTick = tick;
    }

    private static bool OwnsClips(SuplexMove move)
    {
        return OwnsClip(move.Attacker, SuplexDefOf.Suplex_Attacker, move.StartTick)
            && OwnsClip(move.Victim, SuplexDefOf.Suplex_Victim, move.StartTick);
    }

    private static bool OwnsClip(Pawn pawn, AnimationDef clip, int tick)
    {
        PawnRenderer renderer = pawn?.Drawer?.renderer;
        return renderer?.renderTree != null && renderer.CurAnimation == clip
            && renderer.renderTree.animationStartTick == tick;
    }

    private static void ClearClip(Pawn pawn, AnimationDef clip, int tick)
    {
        if (OwnsClip(pawn, clip, tick))
        {
            pawn.Drawer.renderer.SetAnimation(null);
        }
        if (pawn != null)
        {
            AnimationWorker_Suplex.ClearGeometry(pawn);
        }
    }

    private void FinishAt(int index)
    {
        SuplexMove move = activeMoves[index];
        activeMoves.RemoveAt(index);
        if (move.Attacker != null)
        {
            activeByPawn.Remove(move.Attacker);
        }
        if (move.Victim != null)
        {
            activeByPawn.Remove(move.Victim);
        }
        ClearClip(move.Attacker, SuplexDefOf.Suplex_Attacker, move.StartTick);
        ClearClip(move.Victim, SuplexDefOf.Suplex_Victim, move.StartTick);
        VictimHold(move)?.Release();
        if (move.IsPlayerMove && PlayerCooldown(move) != null)
        {
            move.Attacker.stances.SetStance(new Stance_Mobile());
        }
        else if (RaiderCooldown(move) is Stance_Cooldown cooldown)
        {
            cooldown.focusTarg = move.Victim;
            cooldown.ticksLeft -= move.RaiderCooldownExtension;
            if (cooldown.ticksLeft <= 0)
            {
                move.Attacker.stances.SetStance(new Stance_Mobile());
            }
        }
        GetPlayerDriver(move)?.ResolveMove(move.Landed);
    }
}
