using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Suplex;

public class JobDriver_Suplex : JobDriver
{
    private enum Result
    {
        Approaching,
        InProgress,
        Landed,
        Canceled
    }

    private Result result;

    private Pawn Victim => TargetA.Pawn;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref result, "suplexResult");
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        AddEndCondition(() =>
        {
            if (result == Result.Approaching && (!pawn.IsPlayerControlled
                || SuplexUtility.Check(pawn, Victim, Map?.GetComponent<MapComponent_Suplex>()) != SuplexFailure.None))
            {
                return JobCondition.Incompletable;
            }
            return JobCondition.Ongoing;
        });
        AddFinishAction(condition =>
        {
            if (result == Result.InProgress)
            {
                Map?.GetComponent<MapComponent_Suplex>()?.CancelPlayerMove(pawn, job.loadID);
            }
            if (result != Result.Landed && condition != JobCondition.Succeeded && pawn.IsPlayerControlled
                && Current.ProgramState == ProgramState.Playing)
            {
                Messages.Message("Suplex.Interrupted".Translate(pawn.LabelShort, pawn), pawn,
                    MessageTypeDefOf.RejectInput, historical: false);
            }
        });

        Toil approach = Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        Toil perform = ToilMaker.MakeToil("PerformSuplex");
        perform.defaultCompleteMode = ToilCompleteMode.Never;
        perform.handlingFacing = true;
        perform.initAction = () =>
        {
            if (!SuplexUtility.CanTouch(pawn, Victim))
            {
                JumpToToil(approach);
                return;
            }
            result = Result.InProgress;
            if (!Map.GetComponent<MapComponent_Suplex>().TryStart(pawn, Victim, job.loadID))
            {
                result = Result.Canceled;
                EndJobWith(JobCondition.Incompletable);
            }
        };
        perform.tickAction = () =>
        {
            if (result == Result.Landed)
            {
                EndJobWith(JobCondition.Succeeded);
            }
            else if (result != Result.InProgress
                || !Map.GetComponent<MapComponent_Suplex>().OwnsPlayerMove(pawn, job.loadID))
            {
                EndJobWith(JobCondition.Incompletable);
            }
        };

        yield return Toils_Jump.JumpIf(perform, () => SuplexUtility.CanTouch(pawn, Victim));
        yield return approach;
        yield return perform;
    }

    internal void ResolveMove(bool landed)
    {
        if (result == Result.InProgress)
        {
            result = landed ? Result.Landed : Result.Canceled;
        }
    }
}
