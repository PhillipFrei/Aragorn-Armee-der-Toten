#!/usr/bin/env python3
"""Static guardrails for native mod-owned notifications, not a runtime UI test."""
from pathlib import Path
import re
import xml.etree.ElementTree as ET
mod = Path(__file__).resolve().parents[1] / "Aragorn_ArmyOfTheDead"
sources = {p.name: p.read_text(encoding="utf-8-sig") for p in (mod / "Source").glob("*.cs")}
notification = sources["AragornNotificationUI.cs"]
status = sources["AragornChronicleStatusWindow.cs"]
theme = sources["AragornUITheme.cs"]
settings = sources["AragornSettingsUI.cs"]
forge = sources["AndurilForgeProgressHUD.cs"]
for name, text in sources.items():
    if name != "AragornNotificationUI.cs":
        assert not re.search(r"(?<![\w.])Messages\.Message\(", text), name + " bypasses message theme"
        assert not re.search(r"LetterStack\.ReceiveLetter\(", text), name + " bypasses letter theme"
        assert "QuestUtility.SendLetterQuestAvailable(" not in text, name + " bypasses quest-offer entry point"
        assert not re.search(r"AragornNotificationUI\.(Message|Letter)\(", text), name + " raw category bypass"
    assert not re.search(r"class Aragorn\w+\s*:\s*Window\b", text), name + " custom overlay"
    assert "nameof(ChoiceLetter.OpenLetter)" not in text
    assert "nameof(NewQuestLetter.OpenLetter)" not in text
    for m in re.finditer(r"defaultDesc\s*=\s*", text):
        assert text[m.end():].startswith("AragornNotificationUI.Tooltip("), name
    for m in re.finditer(r"\.Disable\(\s*", text):
        assert text[m.end():].startswith("AragornNotificationUI.Unavailable("), name
assert "Messages.Message(FormatMessage(body, category), MessageType(category))" in notification
assert "Messages.Message(FormatMessage(body, category), valid, MessageType(category))" in notification
assert "target != null && target.IsValid" in notification
assert "ValidTarget(target), quest: quest" in notification
assert "private enum Category" in notification
assert "private static void Message(" in notification and "private static void Report(" in notification
assert "Array.FindAll(paragraphs" in notification
assert "manual || AragornMod.Config?.notifyOffers != false" in notification
for method in ("Feedback", "SuccessFeedback", "Warn", "Reject", "CombatFeedback", "Success", "Failure", "Technical", "Attack", "Encounter", "Sanction", "Confirm"):
    assert "public static void " + method + "(" in notification
assert notification.count("notifyProgress == false") == 2
assert "AragornNotificationUI.Technical(" in sources["AragornGame.cs"]
assert "QueueTrialRetry(technical: true)" in sources["AragornClassTrials.cs"]
assert "AR_Notify_AwakeningFailed" in sources["AragornClassTrials.cs"]
assert "RescueCompleted != true" in sources["AragornGame.cs"]
assert "QuestUtility.SendLetterQuestAvailable(quest)" in notification
assert "notifyOffers != false" in notification
assert "notifyProgress == false) return;" in notification
assert 'Scribe_Values.Look(ref notifyOffers, "notifyOffers", true)' in sources["AragornMod.cs"]
assert 'Scribe_Values.Look(ref notifyProgress, "notifyProgress", true)' in sources["AragornMod.cs"]
assert "Dialog_MessageBox" in notification
ledger = sources["AragornNotificationLedger.cs"]
assert "GroupTicks = 2500" in ledger and "Scribe_Collections.Look" in ledger
assert "b.repeats" in ledger and "b.quest.Historical" in ledger
assert "GoodwillWith(Faction.OfPlayer)" in sources["AragornForgeQuest.cs"]
assert "int delta = after - before;" in sources["AragornForgeQuest.cs"]
assert "AragornNotificationUI.Sanction(" in sources["AragornForgeQuest.cs"]
assert "delta < 0 ? AragornNotificationUI.Negative" in sources["AragornForgeQuest.cs"]
assert "canSendHostilityLetter: true" in sources["AragornForgeQuest.cs"]
assert "LetterDefOf.ThreatBig" in notification
assert "AragornNotificationUI.Confirm(" in sources["AragornForgeQuest.cs"]
for root in ("AR_RescueAragornQuest", "AR_ReforgeAndurilQuest", "AR_GhostTrialQuest", "AR_MechSilenceQuest"):
    assert 'case "' + root + '":' in notification
assert "AragornNotificationUI.OwnsQuest(status.Quest)" in status
assert "MainTabWindow_Quests.DoWindowContents" in status
assert "Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Quests)" in status
assert "?.Select(selected.Quest)" in status
assert "pair.Key.description = pair.Value" in status and "Finalizer(" in status
assert "AragornQuestBook.Open(pawn)" in sources["CombatOnlyPatches.cs"]
assert "quest.Accept(" not in status
assert "ChronicleStatus.Step" in sources["AragornRescueQuest.cs"]
assert "ForgePauseHint()" in sources["AragornForgeQuest.cs"]
assert "AR_Book_WavesTriggered" in sources["AragornForgeQuest.cs"]
assert "AR_Book_WavesCleared" in sources["AragornGame.cs"]
assert "AR_Book_WavesArrived" in sources["AragornGame.cs"]
assert "AR_Book_RewardMech" in sources["AragornMechQuest.cs"]
assert "Unlocked - previousUnlocked" in sources["AragornClassTrials.cs"]
assert "AR_Book_Reward" in status and "AR_Book_Objectives" in status
assert "AragornQuestBook.FocusFor(site)" in sources["AragornRescueQuest.cs"]
assert "focus.Map == site.Map && !focus.Position.Fogged(site.Map)" in status
assert "status.Brief ?? quest.description" in status
ability = sources["AragornAbilityUI.cs"]
game = sources["AragornGame.cs"]
mech = sources["AragornMechQuest.cs"]
gizmos = sources["CombatOnlyPatches.cs"]
for method in ("SummonTooltip", "RecallTooltip", "SpinTooltip", "LightningTooltip", "EmpTooltip"):
    assert method + "(" in ability and "AragornAbilityUI." + method + "(" in gizmos
assert 'icon = Icon("EmpStorm")' in gizmos
assert (mod / "Textures/Aragorn/Gizmos/EmpStorm.png").read_bytes().startswith(b"\x89PNG\r\n\x1a\n")
assert "RecallTargetPresent(ghost, corpseBefore)" in game and "presentBefore - removed" in game
assert "p.Spawned && !p.Dead && !p.Destroyed" in game
assert "victim.Position != beforePush" in game
assert "damagedVictims.Add(victim)" in game
assert "DamageDefOf.Cut, 60f, 1.5f, -1f, aragorn" in game
assert "lastSummonTick + 32500" in game and "lastSpinTick + 1500" in game and "lastKingLightning + 3750" in game
assert "lastPulseTick + 3600" in mech and "StunFor(600, aragorn)" in mech
assert "bool wasStunned = p.stances.stunner.Stunned" in mech
assert "if (p.stances.stunner.Stunned)" in mech and "else newlyStunned++" in mech
assert "result.totalDamageDealt" in game and "result.totalDamageDealt" in mech
assert "AR_Ability_EmpResult" in mech
assert 'GetMethod("Label", new[] { typeof(Rect), typeof(string) })' in theme
assert "NativeLabel(rect, text)" in theme and "Prefs.UIScale" in theme
assert settings.count("Widgets.HorizontalSlider(") == 1
assert "DrawBoxSolid(sliderRect" not in settings
assert "GameFont.Medium" in settings and "AragornUITheme.LightHex" in settings
assert "ref c.notifyOffers" in settings and "ref c.notifyProgress" in settings
for name, value in (("Inset", 16), ("RowGap", 6), ("ParagraphGap", 12), ("SectionGap", 24), ("ButtonGap", 8)):
    assert f"const float {name} = {value}f;" in theme
    assert "AragornUITheme." + name in settings
assert 'LightHex = "#E5E9EF"' in theme
assert "scroll.x = 0f" in settings and "Text.Font = oldFont" in settings and "Text.WordWrap = oldWrap" in settings
assert "Text.Font = previousFont" in forge and "Text.WordWrap = previousWrap" in forge
assert "Text.Anchor =" not in settings and "Text.Anchor =" not in forge
assert "AragornUITheme.LabelHeight" in settings and "AragornUITheme.LabelHeight" in forge
assert "UI.screenWidth - pad - width" in forge
assert "Find.CameraDriver.CellSizePixels" in forge and "Mathf.InverseLerp(10f, 40f, cellSize)" in forge
assert "GameFont.Small" in forge and "Text.WordWrap = false" in forge
assert "forge.ForgeHudLabel(false)" in forge and "forge.ForgeHudLabel(true)" in forge
assert "Mathf.Lerp(76f, 156f, zoom)" in forge and "Mathf.Lerp(4f, 6f, zoom)" in forge
assert "TooltipHandler.TipRegion(outer, forge.ForgeProgressLabel)" in forge
assert "float.IsNaN(fraction)" in theme and "Mathf.Clamp01(fraction)" in theme
assert "AragornUITheme.Icon(name)" in gizmos
assert 'Icon("QuestBook") ?? TexButton.Info' in gizmos
for icon in ("QuestBook", "Notifications"):
    assert (mod / f"Textures/Aragorn/Gizmos/{icon}.png").read_bytes().startswith(b"\x89PNG\r\n\x1a\n")
    assert '"' + icon + '"' in settings
assert "MapComponentOnGUI()" in forge and "AragornUITheme.Progress(" in forge
assert "forge.ForgeProgressFraction" in forge and "forge.ForgeProgressLabel" in forge
assert "SimpleSolidColorMaterial" not in forge and "GenDraw.DrawFillableBar" not in forge
for language in ("German", "English"):
    strings = ET.parse(mod / "Languages" / language / "Keyed" / "AragornArmy.xml").getroot()
    for key in ("AR_Notify_Accepted", "AR_Notify_Attack", "AR_Notify_CurrentStatus", "AR_Notify_ProgressPercent",
                "AR_Settings_NotifyOffers", "AR_Settings_NotifyProgress", "AR_UI_StatusTitle"):
        assert strings.findtext(key), (language, key)
print("Native notification, quest-book, optional settings, and forge-rendering guardrails OK.")
