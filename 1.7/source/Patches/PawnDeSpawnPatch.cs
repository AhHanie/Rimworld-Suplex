using HarmonyLib;
using Verse;

namespace Suplex.Patches;

[HarmonyPatch(typeof(Pawn), nameof(Pawn.DeSpawn), typeof(DestroyMode))]
internal static class PawnDeSpawnPatch
{
    private static void Prefix(Pawn __instance)
    {
        if (__instance.RaceProps.Humanlike && __instance.Spawned)
        {
            __instance.Map.GetComponent<MapComponent_Suplex>()?.NotifyDespawned(__instance);
        }
    }
}
