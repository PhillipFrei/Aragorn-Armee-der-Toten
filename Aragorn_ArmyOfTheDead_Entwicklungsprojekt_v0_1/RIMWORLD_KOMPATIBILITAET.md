# Standardprozess: RimWorld 1.6 / 1.7
Stand 07.12.2026 · Prüfbasis Aragorn v0.39.9-dev21 (ebc5a3c4772af69447218b4d2ab4b463b2fa0438)

## Freigaberegel
1. Exakte Spielversion, Modversion/Git-SHA, Betriebssystem, DLCs, Abhängigkeiten und deren Versionen erfassen.
2. XML-Defs, Patches, Scribe-Keys, Harmony-Zielmethoden (auch Reflection), Unity-/Waylith-Aufrufe und Fremdmod-IDs prüfen. Nur nachgewiesene Inkompatibilitäten ändern. Bei XML-only Mods entfällt die C#-Kompilierung.
3. Bestehenden 1.6-Build unverändert testen; getrennten 1.7-Compile-Probe aus identischen Quellen laufen lassen. Referenzversionen und SHA protokollieren. Kein Build-Artefakt ist allein eine Freigabe.
4. Beide Versionen im Spiel prüfen, zuerst mit Pflichtabhängigkeiten, anschließend mit der üblichen Modliste. Player.log, Version und konkrete Testfälle dokumentieren. Auf Mac M3 auch UI, Grafik und Kamerazoom prüfen.
5. Kopie eines 1.6-Spielstands unter 1.7 laden, speichern, erneut laden; neue Spielstände prüfen. Keine Originalspielstände überschreiben. Bestehende IDs und Save-Keys erhalten.
6. Erst nach bestandener technischer und relevanter Laufzeitprüfung supportedVersions um 1.7 ergänzen. Gemeinsame Defs/Textures/Languages beibehalten, getrennte Assemblies und LoadFolders.xml nur bei Bedarf bzw. eigenem 1.7-Build. Prüfen, dass genau die beabsichtigte Mod-DLL geladen wird. Package-ID, Ordnername, PublishedFileId und Titelbild unverändert. Workshop-Update durch Eigentümer nach Freigabe.
7. Bei Fehlern: Reproduktion, konkreten Logauszug, Zielmethode/API, minimalen Fix, erneuten 1.6- und 1.7-Test. Bei fehlenden Referenzen oder Testfällen Status offen, keine vorgetäuschte Freigabe.

## GitHub-Ablauf
Separater Audit-Workflow .github/workflows/rimworld-compatibility.yml; die 1.6-Produktionspipeline bleibt unverändert. Zwei unabhängige Compile-Jobs, 1.6 mit vorhandener Projektdatei und 1.7 mit isoliertem net10.0-Projekt. Python-Skript sammelt Quelle- und DLL-Hashes, Buildlog, Git-SHA und Prüfstatus. Keine Spiel-DLLs, Logs des Nutzers, Referenzpakete oder Mod-ZIPs im Audit-Artefakt. Für andere Mods sind Projektpfad und Referenzversionen Eingaben; zusätzliche Compile-Abhängigkeiten/Projektflags müssen modbezogen ergänzt werden. Reusable workflow bei Nutzung aus anderem Repo benötigt dieses Skript im Checkout; keine automatische Migration aller Repos.

Initiale 1.7-Probe: RimRef 1.7.5026-unstable (vorläufig; nicht als exakte aktuelle Stable-Referenz bezeichnen), Harmony 3.0.0-rc.7 entsprechend HarmonyRimWorld v3.0.4.0. Für endgültige Freigabe exakten installierten Build und Harmony-Bibliothek abgleichen. Abweichungen dokumentieren. 1.6: vorhandene net472-Referenzen und Harmony 2.3.3, keine vorsorgliche Änderung.

## Aragorn – erster Test
Nutzer meldet am 07.12.2026 keine auffälligen Modfehler im Fehlerlog beim 1.7-Test. Logdatei, exakter Spiel-Build, aktive Modliste und getestete Funktionen noch nicht vorgelegt. Status: erster Laufzeithinweis, keine vollständige Abnahme.
Pflichtmods: Harmony, The Profaned, The Divine Order, Vanilla Expanded Framework; reale Versionen/1.7-Kennzeichnungen offen.
Prüfplan: Start und Einstellungen; Questangebote/Briefe/Questbuch; Rettung und Brücke; Andúril-Schmiede (Zoom, Fortschritt, Wellen, Pause); alle sechs Geisterklassen, insbesondere Bogenschützen-Treffer; Beschwörung/Rückruf, Rundumschlag, Blitze, EMP, Königsbuff; Maschinenfestung; Save/Load in mehreren Questphasen. 1.6-Regression. Keine Kennzeichnung als 1.7-kompatibel ohne Abnahme.
Aktuelle IDs: aragorn.armyofthedead, Workshop 3841061855, Aragorn_ArmyOfTheDead.

## Quellen
- Ludeon/Steam: https://store.steampowered.com/news/app/294100/view/672887440046817633
- RimWorld Wiki: https://rimworldwiki.com/wiki/Modding_Tutorials/RimWorld_1.7_Mod_Updates
- RimRef: https://github.com/krafs/RimRef/discussions/108
- Vorläufiges Referenzpaket: https://packages.nuget.org/packages/Krafs.Rimworld.Ref/1.7.5026-unstable
- HarmonyRimWorld: https://github.com/pardeike/HarmonyRimWorld/releases/tag/v3.0.4.0
