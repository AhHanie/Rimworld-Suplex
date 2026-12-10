using UnityEngine;
using Verse;

namespace Suplex
{
    public static class ModSettingsWindow
    {
        public static void Draw(Rect parent)
        {
            var listing = new Listing_Standard();
            float endpointLabelSpace = Text.LineHeightOf(GameFont.Small);
            listing.Begin(parent);
            listing.CheckboxLabeled("Suplex.RaiderEnabled".Translate(), ref ModSettings.RaiderSuplexEnabled);
            listing.Label("Suplex.RaiderChance".Translate(ModSettings.RaiderSuplexChance.ToStringPercent()));
            listing.Gap(endpointLabelSpace);
            float chance = Widgets.HorizontalSlider(listing.GetRect(30f), ModSettings.RaiderSuplexChance,
                0f, 1f, leftAlignedLabel: "0%", rightAlignedLabel: "100%", roundTo: 0.01f);
            ModSettings.RaiderSuplexChance = chance;
            listing.Gap();
            listing.Label("Suplex.StunDuration".Translate(ModSettings.StunTicks.ToStringSecondsFromTicks("0.#")));
            listing.Gap(endpointLabelSpace);
            ModSettings.StunTicks = Mathf.RoundToInt(Widgets.HorizontalSlider(listing.GetRect(30f), ModSettings.StunTicks,
                ModSettings.MinStunTicks, ModSettings.MaxStunTicks,
                leftAlignedLabel: ModSettings.MinStunTicks.ToStringSecondsFromTicks("0.#"),
                rightAlignedLabel: ModSettings.MaxStunTicks.ToStringSecondsFromTicks("0.#"),
                roundTo: ModSettings.MinStunTicks));
            listing.End();
        }
    }
}
