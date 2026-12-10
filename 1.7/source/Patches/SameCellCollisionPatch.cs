using HarmonyLib;
using RimWorld;
using Verse;

namespace Suplex.Patches;

[HarmonyPatch(typeof(PawnUtility), nameof(PawnUtility.PawnBlockedBy))]
internal static class SameCellCollisionPatch
{
    private static bool Prefix(Pawn forPawn, Pawn other, bool useId, ref bool __result)
    {
        if (!useId || other == null || other == forPawn || forPawn.Position != other.Position
            || forPawn.Map?.GetComponent<MapComponent_Suplex>()?.IsSameCellPair(forPawn, other) != true)
        {
            return true;
        }
        __result = false;
        return false;
    }
}
