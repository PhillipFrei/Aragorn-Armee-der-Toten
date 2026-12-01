using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace AragornArmy
{
    public sealed class AragornMod : Mod
    {
        public static AragornSettings Config;
        public AragornMod(ModContentPack content) : base(content)
        {
            Config = GetSettings<AragornSettings>();
            var harmony = new Harmony("aragorn.armyofthedead.patch");
            harmony.PatchAll();
            GhostDefinitions.InstallQuestAuraPatch(harmony);
            Log.Message("[Aragorn] v0.39.9-dev16 loaded (package 1: native notification policy and structured reports).");
        }

        public override string SettingsCategory() => AragornText.T("AR_Mod_Name");

        private readonly AragornSettingsUI settingsUI = new AragornSettingsUI();

        public override void DoSettingsWindowContents(Rect rect)
        {
            settingsUI.Draw(rect, Config);
        }
    }

    public sealed class AragornSettings : ModSettings
    {
        public float questDangerMultiplier = 2f;
        public int summonHours = 6;
        public bool questArmorEnabled = true;
        public int profanedCount = 20; // legacy save setting; all trials now use a fixed baseline
        public float kingBuff = 2f;
        public float empDamage = 100f;
        public float kingLightningDamage = 20f;
        public bool notifyOffers = true;
        public bool notifyProgress = true;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref questDangerMultiplier, "questDangerMultiplier", 2f);
            Scribe_Values.Look(ref summonHours, "summonHours", 6);
            Scribe_Values.Look(ref questArmorEnabled, "questArmorEnabled", true);
            Scribe_Values.Look(ref profanedCount, "profanedCount", 20);
            Scribe_Values.Look(ref kingBuff, "kingBuff", 2f);
            Scribe_Values.Look(ref empDamage, "empDamage", 100f);
            Scribe_Values.Look(ref kingLightningDamage, "kingLightningDamage", 20f);
            Scribe_Values.Look(ref notifyOffers, "notifyOffers", true);
            Scribe_Values.Look(ref notifyProgress, "notifyProgress", true);
            base.ExposeData();
        }

        // Fixed armor bonus; the only option is whether it is enabled.
        public const float FixedGhostArmorPercent = 1000f;
    }
}
