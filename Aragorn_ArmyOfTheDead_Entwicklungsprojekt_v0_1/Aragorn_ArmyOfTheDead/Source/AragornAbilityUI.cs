using System;
using UnityEngine;
using Verse;

namespace AragornArmy
{
    // Presentation only. All timing is read from existing gameplay counters.
    internal static class AragornAbilityUI
    {
        internal static string Duration(int ticks)
        {
            ticks = Math.Max(0, ticks);
            return AragornText.F("AR_Ability_Time", (ticks / 2500f).ToString("0.##"),
                (ticks / 60f).ToString("0.##"));
        }

        internal static string Remaining(int ticks)
        {
            if (ticks <= 0) return AragornText.T("AR_Ability_Ready");
            // Round upwards: a remaining delay must never appear as zero.
            return AragornText.F("AR_Ability_Time", (Mathf.Ceil(ticks / 25f) / 100f).ToString("0.##"),
                Mathf.CeilToInt(ticks / 60f).ToString());
        }

        internal static string CooldownReason(int ticks) =>
            AragornText.F("AR_Ability_CooldownReason", Remaining(ticks));

        internal static string CompactRemaining(int ticks) =>
            ticks <= 0 ? null : ticks >= 2500 ?
                (Mathf.Ceil(ticks / 250f) / 10f).ToString("0.#") + " h" :
                Mathf.CeilToInt(ticks / 60f) + " s";

        internal static string Tooltip(string descriptionKey, params string[] rows) =>
            AragornNotificationUI.Body(AragornText.T(descriptionKey),
                AragornNotificationUI.Section(AragornText.T("AR_Ability_Details"), string.Join("\n", rows)));

        internal static string Value(string labelKey, string value) =>
            AragornNotificationUI.Value(AragornText.T(labelKey), value);

        internal static string CooldownRows(int total, int remaining) =>
            Value("AR_Ability_Cooldown", Duration(total)) + "\n" +
            Value("AR_Ability_CooldownLeft", Remaining(remaining));

        internal static string SummonTooltip(AragornGame game) => Tooltip("AR_Ability_SummonIntro",
            Value("AR_Ability_Unlocked", game.Unlocked + "/13"),
            Value("AR_Ability_Duration", Duration((AragornMod.Config?.summonHours ?? 6) * 2500)),
            CooldownRows(32500, game.SummonCooldownRemaining),
            AragornText.T("AR_Ability_SummonEnd"));

        internal static string RecallTooltip(AragornGame game) => Tooltip("AR_Ability_RecallIntro",
            Value("AR_Ability_Present", game.ActiveSpiritCount.ToString()),
            Value("AR_Ability_CombatReady", game.CombatReadySpiritCount.ToString()),
            Value("AR_Ability_DurationLeft", RemainingDuration(game.SummonDurationRemaining)),
            Value("AR_Ability_CooldownLeft", Remaining(game.SummonCooldownRemaining)),
            AragornText.T("AR_Ability_RecallNote"));

        internal static string RemainingDuration(int ticks) =>
            ticks <= 0 ? Duration(0) : Remaining(ticks);

        internal static string SpinTooltip(AragornGame game) => Tooltip("AR_Ability_SpinIntro",
            Value("AR_Ability_Radius", AragornText.F("AR_Ability_Cells", 3)),
            Value("AR_Ability_Cut", "60"),
            Value("AR_Ability_Penetration", "150%"),
            CooldownRows(1500, game.SpinCooldownRemaining),
            AragornText.T("AR_Ability_SpinNote"));

        internal static string LightningTooltip(AragornGame game) => Tooltip("AR_Ability_LightningIntro",
            Value("AR_Ability_Bolts", "5"),
            Value("AR_Ability_Burn", (AragornMod.Config?.kingLightningDamage ?? 20f).ToString("0")),
            Value("AR_Ability_Range", AragornText.F("AR_Ability_Cells", 15)),
            Value("AR_Ability_Radius", AragornText.F("AR_Ability_Cells", 6)),
            CooldownRows(3750, game.LightningCooldownRemaining),
            AragornText.T("AR_Ability_LightningNote"));

        internal static string EmpTooltip(AragornMechQuestGame game) => Tooltip("AR_Ability_EmpIntro",
            Value("AR_Ability_Burn", (AragornMod.Config?.empDamage ?? 100f).ToString("0")),
            Value("AR_Ability_StunRequest", Duration(600)),
            Value("AR_Ability_Range", AragornText.F("AR_Ability_Cells", 30)),
            Value("AR_Ability_Radius", AragornText.F("AR_Ability_Cells", 6)),
            CooldownRows(3600, game.CooldownRemaining),
            AragornText.T("AR_Ability_EmpNote"));
    }
}
