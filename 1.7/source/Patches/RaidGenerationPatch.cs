using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Suplex.Patches;

[HarmonyPatch(typeof(IncidentWorker_Raid), nameof(IncidentWorker_Raid.TryGenerateRaidInfo))]
internal static class RaidGenerationPatch
{
    private static void Postfix(IncidentWorker_Raid __instance, bool __result, IncidentParms parms,
        List<Pawn> pawns, bool debugTest)
    {
        if (__result && !debugTest && __instance is IncidentWorker_RaidEnemy && parms.target is Map map)
        {
            map.GetComponent<MapComponent_Suplex>().RegisterRaiders(pawns);
        }
    }
}
