# Aragorn – Armee der Toten | Design-Leitfaden

**Geltung:** v0.39.9-dev10 auf unveränderter dev7-Spielmechanik (RimWorld 1.6). Dieses Dokument ist die verbindliche Gestaltungsreferenz für künftige Erweiterungen, nicht der Nachweis eines Ingame-Tests. Bei Konflikten über tatsächliche Mechanik sind der aktuelle Code, die Defs und die Übersetzungen maßgeblich; Änderungen an Mechanik bedürfen eines eigenen Auftrags.

## 1. Leitidee

Eine zusammenhängende Fantasy-Kampagne mit Aragorn, Andúril und dreizehn türkis leuchtenden Eidbrechern. Das UI heißt „Die Chronik der Eide“ / „Chronicle of the Oaths“. Hochwertig, dunkel, ruhig, schlicht, lesbar und in RimWorld integriert. Atmosphäre in Geschichte und Bildsprache; Spielanweisungen eindeutig, kurz, konkret. Kein überladener Fantasy-Rahmen im Spiel, keine zusätzlichen Menüs ohne Bedarf. Die Workshop-Grafik darf dagegen ornamentales Gold, geisterhaften Nebel und Fantasy-Typografie verwenden.

## 2. Gemeinsame Farbpalette

| Rolle | Hex |
|---|---|
| Hintergrund | #192321 |
| Kopfbereich | #263832 |
| Rahmen und Trennlinien | #647C70 |
| Primäre Schaltflächen | #36594E |
| Sekundäre Schaltflächen | #293530 |
| Geisterakzent, aktive Werte und Regler | #97CFBB |
| Titel und Belohnungen | #E1CF9D |
| Heller Text | #E3EFE7 |
| Sekundärtext | #B1C2B9 |
| Warnung/Gefahr | #C77770 |

Quelle der UI-Farben: `Source/AragornUITheme.cs`. Neue UI-Komponenten greifen auf diese zentrale Klasse zu. Keine eigenen abweichenden Farbkonstanten; vorhandene Briefmarkierungen beim Ändern der Palette rückwärtskompatibel halten. Native RimWorld-Schrift (Small für Fließtext, Medium für Überschriften, Einstellungsnamen und Werte), klare Abstände, dezente Linien, verständliche Beschriftung. Die native Widgets.Label(Rect,string)-Methode übernimmt die Korrektur bei gebrochener UI-Skalierung; keine unnötigen verschachtelten Listing-Gruppen für Einzeltexte. Regler werden genau einmal nativ gezeichnet; die türkisen Werte und Bereichsakzente tragen das Design, keine übermalte zweite Schiene. Farbe nicht als alleinigen Statusindikator verwenden. Lange Texte bei DE/EN, kleinen Fenstern und UI-Skalierung umbrechen; bei Bedarf scrollen.

## 3. Nachrichten, Dialoge und Status

- Missionsbrief: Titel, kurzer erzählerischer Einstieg, Aufgaben, Voraussetzungen/Schutzmechanik, Belohnung und nächster Schritt. Gold für Titel/Belohnungen, Türkis für Aufgaben, Rot sparsam für Gefahren. Kontextbuttons nur bei gültigem Ziel: Ziel anzeigen, Quest öffnen, Später lesen, Schließen.
- Kampfmeldung: kurze native RimWorld-Meldung mit farbigem Aragorn-Präfix (Gold: Erfolg; Türkis: Hinweis; Warnrot: Gefahr/Fehler). Kein erzwungenes Pausieren durch zusätzliche Pop-ups. Native Meldungsart, Geräusch, Ziel und Archiv bleiben erhalten. Handlungsrelevante Hinweise, keine redundanten Meldungen.
- Erfolg: klar benennen, was freigeschaltet wurde, wie es weitergeht; doppelte Abschlussmeldungen vermeiden.
- Fehler: Grund und Lösung nennen, keine rohen technischen Begriffe ohne Erklärung. Diagnose bleibt im Log.
- Schmiedegespräch: explizite Bestätigung und Abbruch. Keine versehentliche Annahme mit Enter. Native Questannahme, Briefhistorie, Dringlichkeit und Zielverknüpfungen bleiben erhalten.
- Live-Chronik: freiwillig geöffnet, pausiert nicht; aktuelle Mission und Aufgabe, Brücken-/Schmiedefortschritt, Gegner, Siegel, Duelle, Wellen, aktive/freigeschaltete Geister, Restdauer und Abklingzeit aus dem tatsächlichen Spielzustand. Zielnavigation, Quest und Rückruf nur bei passenden Voraussetzungen.
- Gizmos: kurze eindeutige Namen, Originalsymbole, Tooltip mit Chronik-Kopf und Wirkung, Voraussetzungen, Dauer/Abklingzeit und verständlichem Sperrgrund in Warnrot. Einstellbare Schadenswerte von EMP und Königsblitzen werden aus den aktuellen Einstellungen gelesen. Beschwörungsablauf, manueller Rückruf und Aragorns Tod unterscheiden.
- Keine Änderung an Quests, Kampf, Balancing oder Speicherlogik allein aus UI-Gründen.

Implementierung: `AragornNotificationUI.cs`, `AragornChronicleWindow.cs`, `AragornChronicleStatusWindow.cs`, `CombatOnlyPatches.cs`, `AragornUITheme.cs` (unter `Source/`). Native Questangebote sind bewusst nicht durch eine eigene Annahmelogik ersetzt. Übersetzungen in `Languages/German/Keyed/AragornArmy.xml` und `Languages/English/Keyed/AragornArmy.xml` synchron halten; DefInjected ebenfalls paarig. Dynamische Werte nicht als feste Workshop-Beispielzahlen in den Code übernehmen.

## 4. Mod-Einstellungen

Eine gemeinsame scrollbare Seite mit Kopfzeile ARAGORN – ARMY OF THE DEAD / Campaign Settings (lokalisiert). Drei Bereiche, goldene Überschriften, Original-Gizmo-Symbole, native Regler mit türkisen Werten, aktueller Wert rechts, Grenzen darunter, kurze Erklärung, klare Checkbox. Keine zusätzlichen Speichern-, Anwenden- oder Zurücksetzen-Schaltflächen.

| Bereich | Einstellung / gespeicherter Schlüssel | Standard | Grenzen | Schritt |
|---|---|---:|---|---|
| Kampagne | Questgefahr / questDangerMultiplier | 2 | 0,5–5 | 0,25 |
| Geisterarmee | Beschwörungsdauer / summonHours | 6 h | 6–13 h | 1 h |
| Geisterarmee | Quest-Rüstung / questArmorEnabled | an | an/aus | Checkbox |
| Geisterarmee | Königlicher Befehl / kingBuff | 2 | 1,5–3 | 0,5 |
| Fähigkeiten | EMP-Schaden / empDamage | 100 | 0–300 | 10 |
| Fähigkeiten | Königlicher Blitzschaden / kingLightningDamage | 20 | 5–100 | 5 |

Quest-Rüstung: +1000 Prozentpunkte natürlicher Rüstung bei eigenen/feindlichen Geistern und explizit erzeugten Profaned-Missionsgegnern; native Rüstung, Verschleiß und Ritualschutz bleiben erhalten. Aus: inaktive Hediff-Markierung ohne Bonus. Sofortige Aktualisierung geladener markierter Pawns über bestehende Refresh-Routine. Beschwörungs-Cooldown 13 Spielstunden; Questgefahr-Limit 100 Gegner in den betroffenen Erzeugungsroutinen. Entwicklerwerkzeuge nur bei Prefs.DevMode; bestehende Voraussetzungen unverändert. Legacy-Feld profanedCount, Speicherschlüssel, Defaults und Schrittweiten erhalten.

Implementierung: `Source/AragornSettingsUI.cs` und `Source/AragornMod.cs`. Mess-/Layoutdurchlauf darf keine Werte schreiben oder Aktionen auslösen.

## 5. Kampagne und Gestaltung der Spielwelt

Neun Abschnitte, sechs Klassenprüfungen, 13 Geister. Keine Umstellung auf dreizehn unabhängige neue Prüfungen. Alte begonnene Legacy-Quests weiterhin unterstützen.

| Nr. | Mission (englische Workshop-Bezeichnung) | Spielziel / Belohnung |
|---|---|---|
| 01 | The Lost Heir | 500 Holz für den Übergang, Wachen überwinden, Aragorn befreien |
| 02 | The Blade Reforged | Goldene Schmiede bewachen, Andúril neu schmieden |
| 03 | The Three Graves of the Oath | Drei Gräber öffnen, 3 Schwertgeister |
| 04 | The Shadowed Battlements | Drei Stellungen entsiegeln, 3 Bogenschützen |
| 05 | The Fires of the Curse | Beide Ritualsiegel lösen, 2 Bombardiere |
| 06 | The Axes of the Forsworn | Zwei Einzelduelle, 2 Axtgeister |
| 07 | The Banners of the Lost | Drei Wellen, 2 Hauptleute |
| 08 | The Final Oath | Königliches Ritual brechen, König der Toten |
| 09 | The Silence of Iron | Mechanoiden besiegen, EMP-Sturm |

Für die Details sind die vorhandenen `QuestDesign/`-Dateien, aktuellen Generatoren und Validatoren maßgeblich. Historische Entwürfe nicht unbesehen als aktuelle Mechanik übernehmen. Rettung: Tiefwassergraben, südliche Brückenbaustelle (500 Holz, 3×7 Felder), verschachteltes Gefängnis; Schmiede bewusst offen, goldene Divine-Order-Ruine; Krypten individuell, taktische Deckung, überdachte geschlossene Räume, sichtbare Freiflächen. Pflichtwände/Türen vor optionaler Deckung, keine zerstörerische Erneuerung bestehender Karten. Sarkophage unzerstörbar, durch Aktion entsiegeln statt zerstören; individuelle Siegel, gemeinsamer Bombardier-Schutz und Duellregeln getrennt halten. Stabile Race-/PawnKind-/Def-IDs und gespeicherter Fortschritt bleiben erhalten.

## 6. Grafik und Assets

Geister: leuchtendes Türkis, klare Silhouetten je Klasse, König mit Krone, Schützen mit Kapuze, unterschiedliche Rüstungen; Original-Spielgrafiken verwenden. 13 Geister × east/north/south = 39 Texturen unter `Textures/Aragorn/Spirits/`. Waffen bleiben separate RimWorld-Assets, keine in Sprites eingebrannten Waffen. Andúril: `Textures/Aragorn/Weapons/Anduril_Reforged.png`, akzeptierte v0.26-Gestaltung rekonstruiert in dev3. Königsstab: `Textures/Things/Weapons/AR_KingSpectralStaff.png`. Gizmos unter `Textures/Aragorn/Gizmos/`; vorhandene Symbole wiederverwenden. `About/ModIcon.png` bleibt das kleine Menü-/Ladesymbol und wird nicht automatisch durch das Workshop-Titelbild ersetzt. Keine alten Grafiken ungeprüft über produktive Assets kopieren.

## 7. Steam Workshop und Titelbild

Alle Workshop-Präsentationen auf Englisch. Quadratisches Titelmotiv: goldener ARAGORN-Schriftzug, ARMY OF THE DEAD, goldener Rahmen, Aragorn vorne, türkis leuchtender König und Geister dahinter. Neues vom Nutzer geliefertes Motiv ersetzt das bisherige `About/Preview.png`. Kein Neuzeichnen, Verzerren oder Beschneiden des Motivs. Export: 800×800 RGB PNG, unter 1.000.000 Bytes. Quellbild 1254×1254, Dateiname `Aragorn und die Armee der Toten(3).png`.

Vorschau-SHA256: 5593d9007b333f79a6317ee07abdb903db486aae729768c8461752938242f88f
Original-SHA256: 7a9ff5b02cac81eb9694de582737c2e58209da14d718ae5b3f5bff051c881127

Workshop-Referenzen (Entwicklungsarchiv, nicht automatisch öffentliche Mod-Assets):
- The Campaign: 3×3 Missionskarten mit Nummer, Typ, Titel, Ziel, goldener Belohnung und Originalsymbol.
- Customizable Gameplay: drei Bereiche Kampagne, Geisterarmee, Fähigkeiten; tatsächliche Grenzen und Defaults. Endgültige Fassung mit echtem englischem Screenshot der neuen Einstellungen.
- Chronicle of Oaths UI Preview: Missionsbrief und Live-Fortschritt im gemeinsamen Stil. Konzeptgrafik, kein Nachweis echter Spieloberfläche.
- The Army of the Dead: alle 13 Originalgeister nach sechs Klassen; tatsächliche Anzahl korrekt.
- Originale Einstellungsanleitung IMPLEMENTIERUNG.md und Settings_UI_Entwurf.html: Entwurf als Referenz, nicht Spielcode.

RimWorld liest `About/Preview.png` als Mod-/Workshop-Vorschaubild; Steam verlangt unter 1 MB. Feste Workshop-ID `3841061855` in `About/PublishedFileId.txt` (https://steamcommunity.com/sharedfiles/filedetails/?id=3841061855; öffentlich gelisteter Autor phillipfrei). Package-ID bleibt `aragorn.armyofthedead`; stabiler öffentlicher Name `ARAGORN – ARMY OF THE DEAD`. Diese IDs bleiben in jedem GitHub-Build und jeder Komplettmod erhalten. Die englische Beschreibung in `About/About.xml` bleibt kurz und aktuell; Versionshistorie in `Design/CHANGELOG.md`, Versionsstand in `Design/VERSION.txt`. Keine ID eines anderen Workshop-Eintrags übernehmen. In Steam mit dem Eigentümerkonto über RimWorld-Entwicklermodus → Mods → lokale Mod → Erweitert → Upload/Update im Steam Workshop aktualisieren. Erst danach erscheint das neue Bild online. Quelle: https://rimworldwiki.com/wiki/Modding_Tutorials/Mod_Folder_Structure und https://rimworldwiki.com/wiki/Modding_Tutorials/Distribution. Weitere Workshop-Bilder bei Bedarf separat auf der Workshop-Seite verwalten.

## 8. Weiterentwicklung und Abnahme

- Aktuellen GitHub-Head und die neueste tatsächlich ausgelieferte Mod abgleichen. Repository: https://github.com/PhillipFrei/Aragorn-Armee-der-Toten; `Aragorn_ArmyOfTheDead_Entwicklungsprojekt_v0_1/Aragorn_ArmyOfTheDead/`.
- dev7-Spielbasis: Commit 8c21196778b8a9011aa3ca54c254390e8ef13b5e; erfolgreicher Build https://github.com/PhillipFrei/Aragorn-Armee-der-Toten/actions/runs/46213829653. dev8 ist ein reines Präsentationspaket ohne neue DLL; der Code-/Logstand bleibt dev7. Das neue Preview muss bei jeder späteren Paketierung erhalten bleiben. Das exakte dev8-Preview ist ab dev9 auf GitHub übernommen. Paketierung prüft seine SHA256 mit obiger Sollsumme, die feste Workshop-ID und die Beschreibung. Bei künftig genehmigter Titelbildänderung Sollsumme und Designleitfaden gemeinsam aktualisieren.
- Neue Designentscheidungen hier ergänzen, Datum und betroffene Dateien dokumentieren. Im Spiel werden nur tatsächliche Werte angezeigt; Workshop-Entwürfe sind keine technische Spezifikation.
- Alle Validatoren, DE/EN-Schlüssel und Platzhalter, DLL-Kompilierung, Paketstruktur, Versionskennung und PNG-Größe prüfen. Installierbare Komplettmod als ZIP mit unverändertem Ordner `Aragorn_ArmyOfTheDead`. Keine Referenz-DLLs, Fremdmods, private Logs, Arbeitsbilder oder historischen ZIPs in die öffentliche Mod packen.
- Ingame-Abnahme auf Mac M3 / RimWorld 1.6: UI-Fenster und Buttons, DE/EN, UI-Skalierung, Einstellungen speichern/neu öffnen, Quest-Rüstung und Dev-Bedingungen, Briefhistorie und laufende Missionen. Build-Erfolg ist kein Laufzeittest.

**Quellenbasis:** tatsächliche dev7-Moddateien, ursprüngliche neutrale Modbeschreibung dev3 und dortige Questdesign-/Build-Dokumente, freigegebene UI-Entscheidungen dev4–dev7, bereitgestellte Settings-UI-Anleitung und vier Workshop-Referenzbilder, aktuelles Titelbild. Ältere Unterlagen sind historische Referenzen, keine Garantie der Laufzeit.

## 9. Ergänzung dev10: vollständige modbezogene Benachrichtigungswege

- `AragornNotificationUI` ist der gemeinsame Einstieg für kurze Meldungen, eigene Briefe, Questangebote und Tooltips. Standardbriefe mit der bisherigen Chronik-Kennung oder einer der vier exakt benannten Mod-Questwurzeln sowie `NewQuestLetter.OpenLetter` für diese Questwurzeln öffnen die Chronik. Das native Questangebot wird über die Schaltfläche Quest öffnen an das normale Questmenü übergeben; es wird nicht automatisch angenommen. Standardbriefe anderer Mods und andere native Brieftypen werden nicht ersetzt.
- Native Abschluss-/Fehlerbriefe von `Quest.End` bleiben in ihrer nativen Briefklasse und tragen den Bezug zur Quest. Keine globale Änderung von Briefdefinitionen, Nachrichten, Questannahme, Tooltip-Hintergründen oder anderen Mods.
- Fortschritt (Chronik und Weltbalken der Schmiede) verwendet Gold auf dunklem Hintergrund. Modbezogene Inspektionszusätze und Sperrgründe verwenden dieselben Akzente. Standard-RimWorld-Menüs, Objektinspektion und Tooltip-Hintergründe bleiben native Container.
- `scripts/validate_chronicle_ui.py` kontrolliert bei jedem Build die zentralen modbezogenen Aufrufpfade, beide Briefarten, die native Schrift-/Reglerdarstellung und die gemeinsamen Farben. Die bestehende Spielmechanik und Workshop-ID bleiben unverändert. Tatsächliche Schärfe und Briefinteraktionen müssen ingame bei den verwendeten UI-Skalierungen auf Mac M3 geprüft werden.
