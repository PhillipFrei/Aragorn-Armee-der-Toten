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
            harmony.PatchAll(typeof(AragornMod).Assembly);
            GhostDefinitions.InstallQuestAuraPatch(harmony);
            Log.Message("[Aragorn] v0.39.9-dev31 loaded (RimWorld 1.6 / 1.7 dual build).");
            Log.Message("[Aragorn] Ghost class armor enabled=" + Config.ghostArmorEnabled +
                ", multiplier=" + (Config.ghostArmorMultiplier * 100f).ToString("0") + "% (native stages/AP1).");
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
        public float questDangerMultiplier = 1f;
        public int summonHours = 6;
        public bool questArmorEnabled = true;
        public float questArmorMultiplier = 1f;
        public bool ghostArmorEnabled = true;
        public float ghostArmorMultiplier = 1f;
        public int profanedCount = 20; // legacy save setting; all trials now use a fixed baseline
        public float kingBuff = 2f;
        public float empDamage = 100f;
        public float kingLightningDamage = 20f;
        public bool notifyOffers = true;
        public bool notifyProgress = true;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref questDangerMultiplier, "questDangerMultiplier", 1f);
            questDangerMultiplier = QuestThreatPolicy.Danger(questDangerMultiplier);
            Scribe_Values.Look(ref summonHours, "summonHours", 6);
            Scribe_Values.Look(ref questArmorEnabled, "questArmorEnabled", true);
            Scribe_Values.Look(ref questArmorMultiplier, "questArmorMultiplier", 1f);
            questArmorMultiplier = GhostArmorRules.NormalizeMultiplier(questArmorMultiplier);
            // A missing independent switch must not silently inherit a disabled
            // Profaned quest armor setting. Explicit ghost settings are preserved.
            Scribe_Values.Look(ref ghostArmorEnabled, "ghostArmorEnabled", true, forceSave: true);
            Scribe_Values.Look(ref ghostArmorMultiplier, "ghostArmorMultiplier", 1f);
            ghostArmorMultiplier = GhostArmorRules.NormalizeMultiplier(ghostArmorMultiplier);
            Scribe_Values.Look(ref profanedCount, "profanedCount", 20);
            Scribe_Values.Look(ref kingBuff, "kingBuff", 2f);
            Scribe_Values.Look(ref empDamage, "empDamage", 100f);
            Scribe_Values.Look(ref kingLightningDamage, "kingLightningDamage", 20f);
            Scribe_Values.Look(ref notifyOffers, "notifyOffers", true);
            Scribe_Values.Look(ref notifyProgress, "notifyProgress", true);
            base.ExposeData();
        }

        // Baseline at 100%; the independent multiplier scales only this own bonus.
        public const float FixedQuestArmorPercent = 1000f;
    }
}
