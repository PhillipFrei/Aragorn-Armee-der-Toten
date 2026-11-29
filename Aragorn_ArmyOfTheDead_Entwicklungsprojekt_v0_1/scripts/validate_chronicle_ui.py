#!/usr/bin/env python3
"""Static guardrails for mod-owned Chronicle UI entry points (not a runtime test)."""
from pathlib import Path
import re
import xml.etree.ElementTree as ET

mod = Path(__file__).resolve().parents[1] / "Aragorn_ArmyOfTheDead"
sources = {p.name: p.read_text(encoding="utf-8-sig") for p in (mod / "Source").glob("*.cs")}
notification = sources["AragornNotificationUI.cs"]
letter = sources["AragornChronicleWindow.cs"]
theme = sources["AragornUITheme.cs"]
settings = sources["AragornSettingsUI.cs"]

for name, text in sources.items():
    if name != "AragornNotificationUI.cs":
        assert not re.search(r"(?<![\w.])Messages\.Message\(", text), name + " bypasses message theme"
        assert not re.search(r"LetterStack\.ReceiveLetter\(", text), name + " bypasses letter theme"
        assert "QuestUtility.SendLetterQuestAvailable(" not in text, name + " bypasses quest-offer entry point"
    for m in re.finditer(r"defaultDesc\s*=\s*", text):
        assert text[m.end():].startswith("AragornNotificationUI.Tooltip("), name + " unthemed mod gizmo description"
    for m in re.finditer(r"\.Disable\(\s*", text):
        assert text[m.end():].startswith("AragornNotificationUI.Unavailable("), name + " unthemed mod gizmo reason"
assert "Messages.Message(FormatMessage(body, type), type)" in notification
assert "Messages.Message(FormatMessage(body, type), targets, type)" in notification
assert "QuestUtility.SendLetterQuestAvailable(quest)" in notification
for root in ("AR_RescueAragornQuest", "AR_ReforgeAndurilQuest", "AR_GhostTrialQuest", "AR_MechSilenceQuest"):
    assert 'case "' + root + '":' in notification
assert "typeof(StandardLetter)" in letter
assert "typeof(NewQuestLetter), nameof(NewQuestLetter.OpenLetter)" in letter
assert "AragornNotificationUI.OwnsQuest(letter.quest)" in letter
assert "Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Quests)" in letter
assert "?.Select(letter.quest)" in letter
assert "if (questOffer && Find.LetterStack.LettersListForReading.Contains(letter))" in letter
assert "quest.Accept(" not in letter
assert 'GetMethod("Label", new[] { typeof(Rect), typeof(string) })' in theme
assert "NativeLabel(rect, text)" in theme and "Prefs.UIScale" in theme
assert settings.count("Widgets.HorizontalSlider(") == 1
assert "DrawBoxSolid(sliderRect" not in settings
assert "GameFont.Medium" in settings and "AragornUITheme.LightHex" in settings
assert "AragornUITheme.Progress(" in sources["AragornChronicleStatusWindow.cs"]
assert "AragornUITheme.Gold" in sources["AndurilForgeProgressHUD.cs"]
for language in ("German", "English"):
    strings = ET.parse(mod / "Languages" / language / "Keyed" / "AragornArmy.xml").getroot()
    for key in ("AR_UI_QuestOffer", "AR_UI_Failure", "AR_Forge_QuestCancelled", "AR_Gizmo_StormDesc", "AR_Mech_StunDesc"):
        assert strings.findtext(key), (language, key)
    assert "{0}" in strings.findtext("AR_Gizmo_StormDesc")
    assert "{0}" in strings.findtext("AR_Mech_StunDesc")
print("Chronicle UI coverage and native rendering guardrails OK.")
