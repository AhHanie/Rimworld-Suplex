using RimWorld;
using Verse;

namespace Suplex;

[DefOf]
public static class SuplexDefOf
{
    public static JobDef Suplex_Throw;
    public static AnimationDef Suplex_Attacker;
    public static AnimationDef Suplex_Victim;
    public static HediffDef Suplex_BackPain;
    public static FleckDef GroundCrack;

    static SuplexDefOf()
    {
        DefOfHelper.EnsureInitializedInCtor(typeof(SuplexDefOf));
    }
}
