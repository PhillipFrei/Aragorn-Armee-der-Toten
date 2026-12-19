# Aragorn – Army of the Dead | Entwicklungsprojekt
Aktueller Stand: v0.39.9-dev31 (RimWorld 1.6 / 1.7), fünf Designpakete und AP 1–6 technisch umgesetzt; Ingame-Abnahme ausstehend.

- [Aktuelle neutrale Modbeschreibung](Aragorn_ArmyOfTheDead/Design/MOD_BESCHREIBUNG.md)
- [Verbindlicher Design-Leitfaden](Aragorn_ArmyOfTheDead/Design/DESIGN_LEITFADEN.md)
- [Versionshistorie](Aragorn_ArmyOfTheDead/Design/CHANGELOG.md)
- [Abnahmeplan](Aragorn_ArmyOfTheDead/Design/ABNAHME_DE.md)
- [Workshop-Texte und Präsentation](Aragorn_ArmyOfTheDead/Design/WORKSHOP_EN.md)
- [Installation](Aragorn_ArmyOfTheDead/README_v0.39_DE.txt)

## Build
GitHub Actions → Build Aragorn Army of the Dead. Der Workflow validiert Lokalisierung, UI, Karten und Questlogik, prüft den Klassen-/Migrations-Harness, kompiliert gegen die versionsspezifischen RimWorld-Referenzpakete und erstellt die vollständige ZIP. Den erfolgreichen Workflow-Artifact mit dem Namen `Aragorn_Armee_der_Toten_v0.39.9-dev31_Komplettmod` herunterladen und darin die installierbare ZIP entpacken. Originalordner `Aragorn_ArmyOfTheDead` beibehalten. Keine Referenz-DLLs, Fremdmod-Archive oder privaten Logs in der öffentlichen Mod. Das getrennte Workshop-Paket enthält englische Informationsgrafiken, nicht die Mod. Veröffentlichung erst über Steam-Eigentümerkonto.

## Historische Unterlagen
Die frühere README v0.1 und Testcheckliste stehen in Git-History (dev19 und ältere Commits). Alle Dateien unter QuestDesign sind historische Entwurfs-/Architekturreferenzen; die genehmigte Schwertkrypta-Textkarte bleibt als unveränderte Geometriequelle erhalten, ihre alten Gegnerzahlen sind nicht aktuell. Aktuelle Quellen sind C#/Defs, die Übersetzungen und Design/MOD_BESCHREIBUNG.md. Kein Rückgriff auf alte Rüstungsstufen, Klassenfaktoren, Einzelduelle, Ritualschutz, Royalty-Eltex-Stab oder eigene Chronik-Fenster als aktuelle Vorgaben.

## Dual-Build seit dev22
Die produktive Pipeline baut beide Assemblies, prüft Frameworks und packt eine ZIP. Kompatibilitätsprozess: [RIMWORLD_KOMPATIBILITAET.md](RIMWORLD_KOMPATIBILITAET.md). Keine 1.7-Referenz-DLLs im öffentlichen Paket. Laufzeitabnahme vor Steam-Update.



Dev29 (AP 1–6): Klassenrüstung über native Hediff-Stufen (unabhängiger Schalter, 50–200 %); die drei Rüstungsarten erhalten die vorgesehenen Klassenwerte. Normale Geisterangriffe mit Faktor 3, ohne zusätzlichen Durchdringungsfaktor; Nahkampf-Grundwert 95 %, Fernkampf-Grundziel 99 %, keine erzwungene Streuung. Deckung, Wetter, Rauch, Ausweichen und Fremdmod-Effekte bleiben relevant. Waffenanzeige bevorzugt den nativen Renderpfad und unterdrückt doppelte Zeichnung im selben Renderaufruf. Neun individuelle Weltkartenmarker, Migration alter verfolgter Prüfungsorte ohne Kartenreset. Nur die Maschinenfestung erhält vierfache native Bedrohungspunkte und eine Mindestanzahl von 24 × Regler (50 %: Ziel 12 Verteidiger bei funktionierender Generierung; maximal 100). Begonnene Kämpfe bleiben unverändert. Technische Prüfungen ersetzen keine Spielabnahme.


Dev30: Questgefahr 50–300 %, Standard 100 %, Schritt 25 %. Gespeicherte Werte über 300 % werden begrenzt. Native Bedrohungspunkte nur für Aragorn mit Erzähler-Wohlstand bis 1 Mio. und Erzähler-Gefahrenstufe bis 220 % berechnen; Budget = native Punkte × Questgefahr × Missionsfaktor. Gegnerobergrenze: 50 bei 50 %, 100 bei 100 %, 150 bei 200 %, 200 bis 300 bei 300 %; Bonus ab 200 % abhängig vom Wohlstand und Erzähler (100–220 %). Bestehende kampffähige Gegner derselben Fraktion zählen mit. Maschinenfestung behält Faktor 4, Mindestziel 24 × Regler und bei 50 % maximal 12 neue Verteidiger; Budget und Cap bei Site-Erstellung gespeichert. Bestehende Kämpfe werden nicht zurückgesetzt. Normale Überfälle unverändert; Laufzeitprüfung offen.
