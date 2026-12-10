using UnityEngine;
using Verse;

namespace Suplex
{
    public class ModSettings : Verse.ModSettings
    {
        public const float DefaultRaiderSuplexChance = 0.05f;
        public const int DefaultStunTicks = 5 * GenTicks.TicksPerRealSecond;
        internal const int MinStunTicks = GenTicks.TicksPerRealSecond / 2;
        internal const int MaxStunTicks = 10 * GenTicks.TicksPerRealSecond;

        public static bool RaiderSuplexEnabled = true;
        public static float RaiderSuplexChance = DefaultRaiderSuplexChance;
        public static int StunTicks = DefaultStunTicks;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref RaiderSuplexEnabled, "raiderSuplexEnabled", true);
            Scribe_Values.Look(ref RaiderSuplexChance, "raiderSuplexChance", DefaultRaiderSuplexChance);
            RaiderSuplexChance = float.IsNaN(RaiderSuplexChance)
                ? DefaultRaiderSuplexChance
                : Mathf.Clamp01(RaiderSuplexChance);
            Scribe_Values.Look(ref StunTicks, "stunTicks", DefaultStunTicks);
            StunTicks = Mathf.Clamp(StunTicks, MinStunTicks, MaxStunTicks);
        }
    }
}
