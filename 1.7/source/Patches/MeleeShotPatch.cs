using HarmonyLib;
using RimWorld;
using Verse;

namespace Suplex.Patches;

[HarmonyPatch(typeof(Verb_MeleeAttack), "TryCastShot")]
internal static class MeleeShotPatch
{
    private static bool Prefix(Verb_MeleeAttack __instance, ref bool __result)
    {
        float chance = ModSettings.RaiderSuplexChance;
        if (!ModSettings.RaiderSuplexEnabled || chance <= 0f)
        {
            return true;
        }
        Pawn caster = __instance.CasterPawn;
        Pawn target = __instance.CurrentTarget.Pawn;
        if (caster == null || target == null || !caster.Spawned || !caster.RaceProps.Humanlike
            || !target.RaceProps.Humanlike)
        {
            return true;
        }
        MapComponent_Suplex component = caster.Map.GetComponent<MapComponent_Suplex>();
        if (!component.IsRaidParticipant(caster) || caster.MentalStateDef == MentalStateDefOf.SocialFighting
            || __instance.NonInterruptingSelfCast
            || !component.TryStart(caster, target, raiderVerb: __instance, chance: chance))
        {
            return true;
        }

        __result = true;
        return false;
    }
}
