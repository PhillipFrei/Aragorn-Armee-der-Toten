# Aragorn – Army of the Dead | Entwicklungsprojekt
Aktueller Stand: v0.39.9-dev23 (RimWorld 1.6 / 1.7), fünf Designpakete technisch umgesetzt; Ingame-Abnahme ausstehend.

- [Aktuelle neutrale Modbeschreibung](Aragorn_ArmyOfTheDead/Design/MOD_BESCHREIBUNG.md)
- [Verbindlicher Design-Leitfaden](Aragorn_ArmyOfTheDead/Design/DESIGN_LEITFADEN.md)
- [Versionshistorie](Aragorn_ArmyOfTheDead/Design/CHANGELOG.md)
- [Abnahmeplan](Aragorn_ArmyOfTheDead/Design/ABNAHME_DE.md)
- [Workshop-Texte und Präsentation](Aragorn_ArmyOfTheDead/Design/WORKSHOP_EN.md)
- [Installation](Aragorn_ArmyOfTheDead/README_v0.39_DE.txt)

## Build
GitHub Actions → Build Aragorn Army of the Dead. Der Workflow validiert Lokalisierung, UI, Karten und Questlogik, prüft den Klassen-/Migrations-Harness, kompiliert gegen die privaten RimWorld-/Unity-Referenzen und erstellt die vollständige ZIP. Den erfolgreichen Workflow-Artifact mit dem Namen `Aragorn_Armee_der_Toten_v0.39.9-dev23_Komplettmod` herunterladen und darin die installierbare ZIP entpacken. Originalordner `Aragorn_ArmyOfTheDead` beibehalten. Keine Referenz-DLLs, Fremdmod-Archive oder privaten Logs in der öffentlichen Mod. Das getrennte Workshop-Paket enthält englische Informationsgrafiken, nicht die Mod. Veröffentlichung erst über Steam-Eigentümerkonto.

## Historische Unterlagen
Die frühere README v0.1 und Testcheckliste stehen in Git-History (dev19 und ältere Commits). Alle Dateien unter QuestDesign sind historische Entwurfs-/Architekturreferenzen; die genehmigte Schwertkrypta-Textkarte bleibt als unveränderte Geometriequelle erhalten, ihre alten Gegnerzahlen sind nicht aktuell. Aktuelle Quellen sind C#/Defs, die Übersetzungen und Design/MOD_BESCHREIBUNG.md. Kein Rückgriff auf alte Rüstungsstufen, Klassenfaktoren, Einzelduelle, Ritualschutz, Royalty-Eltex-Stab oder eigene Chronik-Fenster als aktuelle Vorgaben.

## Dual-Build seit dev22
Die produktive Pipeline baut beide Assemblies, prüft Frameworks und packt eine ZIP. Kompatibilitätsprozess: [RIMWORLD_KOMPATIBILITAET.md](RIMWORLD_KOMPATIBILITAET.md). Keine 1.7-Referenz-DLLs im öffentlichen Paket. Laufzeitabnahme vor Steam-Update.

