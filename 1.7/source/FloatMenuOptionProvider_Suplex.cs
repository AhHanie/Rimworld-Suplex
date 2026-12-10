using RimWorld;
using Verse;
using Verse.AI;

namespace Suplex;

public class FloatMenuOptionProvider_Suplex : FloatMenuOptionProvider
{
    protected override bool Drafted => true;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;

    public override bool SelectedPawnValid(Pawn pawn, FloatMenuContext context)
    {
        return pawn.IsPlayerControlled && pawn.RaceProps.Humanlike && base.SelectedPawnValid(pawn, context);
    }

    protected override FloatMenuOption GetSingleOptionFor(Pawn clickedPawn, FloatMenuContext context)
    {
        Pawn pawn = context.FirstSelectedPawn;
        if (!clickedPawn.RaceProps.Humanlike || !pawn.HostileTo(clickedPawn))
        {
            return null;
        }

        string label = "Suplex.Order".Translate(clickedPawn.LabelShort, clickedPawn);
        SuplexFailure failure = CheckOrder(pawn, clickedPawn);
        if (failure != SuplexFailure.None)
        {
            return new FloatMenuOption(label + ": " + FailureText(failure), null, MenuOptionPriority.AttackEnemy);
        }

        return new FloatMenuOption(label, () =>
        {
            SuplexFailure clickFailure = CheckOrder(pawn, clickedPawn);
            if (clickFailure == SuplexFailure.None)
            {
                pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(SuplexDefOf.Suplex_Throw, clickedPawn));
            }
            else
            {
                Messages.Message(label + ": " + FailureText(clickFailure), clickedPawn,
                    MessageTypeDefOf.RejectInput, historical: false);
            }
        }, MenuOptionPriority.AttackEnemy);
    }

    private static SuplexFailure CheckOrder(Pawn pawn, Pawn target)
    {
        if (!pawn.IsPlayerControlled)
        {
            return SuplexFailure.Unavailable;
        }
        SuplexFailure failure = SuplexUtility.Check(pawn, target, pawn.Map?.GetComponent<MapComponent_Suplex>());
        if (failure != SuplexFailure.None)
        {
            return failure;
        }
        if (SuplexUtility.CanTouch(pawn, target))
        {
            return SuplexUtility.FindLandingCell(pawn, target).IsValid ? SuplexFailure.None : SuplexFailure.NoLandingSpace;
        }
        return pawn.CanReach(target, PathEndMode.Touch, Danger.Deadly) ? SuplexFailure.None : SuplexFailure.NoPath;
    }

    private static TaggedString FailureText(SuplexFailure failure)
    {
        return failure switch
        {
            SuplexFailure.MeleeSkill => "Suplex.NeedHigherMelee".Translate(),
            SuplexFailure.Recovering => "Suplex.TargetRecovering".Translate(),
            SuplexFailure.Busy => "Suplex.Busy".Translate(),
            SuplexFailure.CannotFight => "Suplex.CannotFight".Translate(),
            SuplexFailure.NoPath => "NoPath".Translate(),
            SuplexFailure.NoLandingSpace => "Suplex.NoLandingSpace".Translate(),
            _ => "Suplex.Unavailable".Translate()
        };
    }
}
