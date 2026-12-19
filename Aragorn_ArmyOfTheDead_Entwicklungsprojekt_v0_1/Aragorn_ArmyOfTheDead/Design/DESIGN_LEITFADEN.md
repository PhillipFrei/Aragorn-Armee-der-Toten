# Aragorn – Armee der Toten | Design-Leitfaden

**Geltung:** v0.39.9-dev31 (RimWorld 1.6 / 1.7), auf der dev14-Spielbasis mit den Designpaketen dev15–20. Verbindliche Gestaltungsreferenz; aktuelle Spielmechanik ergibt sich aus Code, Defs und Übersetzungen. Die Nachrichtenvorgaben des Nutzers vom 01.12.2026 ersetzen frühere Regeln zu eigenen Chronik-Fenstern.

## 1. Leitidee

Eine zusammenhängende Fantasy-Kampagne mit Aragorn, Andúril und dreizehn türkis leuchtenden Eidbrechern. Die frühere „Chronik der Eide“ war ein Konzeptname für eigene Fenster; seit dev15 ist das native RimWorld-Questbuch die zentrale Oberfläche. Kein eigenes Chronik-Nachrichtenfenster. Hochwertig, dunkel, ruhig, schlicht, lesbar und in RimWorld integriert. Atmosphäre in Geschichte und Bildsprache; Spielanweisungen eindeutig, kurz, konkret. Kein überladener Fantasy-Rahmen im Spiel, keine zusätzlichen Menüs ohne Bedarf. Die Workshop-Grafik darf dagegen ornamentales Gold, geisterhaften Nebel und Fantasy-Typografie verwenden.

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
| Heller Text | #E5E9EF |
| Sekundärtext | #B1C2B9 |
| Positive Auswirkung | #A9E9B9 |
| Warnung | #FFE09A |
| Negative Auswirkung | #FFC0C3 |
| Historischer dunkler Warnakzent (nicht für wesentliche Textmeldungen) | #C77770 |

Quelle der UI-Farben: `Source/AragornUITheme.cs`; semantische Nachrichtenfarben in `Source/AragornNotificationUI.cs`. Neue UI-Komponenten greifen auf diese zentrale Klasse zu. Keine eigenen abweichenden Farbkonstanten; vorhandene Briefmarkierungen beim Ändern der Palette rückwärtskompatibel halten. Native RimWorld-Schrift (Small für Fließtext, Medium für Fenstertitel, Einstellungsnamen und Werte; Small für Abschnittsüberschriften), klare Abstände, dezente Linien, verständliche Beschriftung. Die native Widgets.Label(Rect,string)-Methode übernimmt die Korrektur bei gebrochener UI-Skalierung; keine unnötigen verschachtelten Listing-Gruppen für Einzeltexte. Regler werden genau einmal nativ gezeichnet; die türkisen Werte und Bereichsakzente tragen das Design, keine übermalte zweite Schiene. Farbe nicht als alleinigen Statusindikator verwenden. Lange Texte bei DE/EN, kleinen Fenstern und UI-Skalierung umbrechen; bei Bedarf scrollen.

## 3. Nachrichten, Dialoge und Status (verbindlicher Standard ab dev15)

**Native RimWorld-Bedienung mit mod-eigener visueller Identität.** Ausschließlich native Nachrichtenleiste, Briefsymbole, Briefe, Entscheidungsdialoge und Kurznachrichten. Keine eigenen überlagernden Nachrichtenfenster, kein Austausch der nativen Brieföffnung. Nur mod-eigene Nachrichten formatieren. Andere Mods und Vanilla bleiben unverändert.

| Kategorie | Native Darstellung |
|---|---|
| Information | Kurznachricht für gewöhnliche Fortschritte; optionales natives Angebot für dauerhaft verfügbare Quests |
| Erfolg | Positiver Brief oder kurze Erfolgsmeldung, tatsächliche Freischaltung/Belohnung |
| Warnung | Negativer/neutraler Brief oder kurzer Hinweis je nach Anlass |
| Kritisch | Dringlicher Brief bei Angriffswellen, schwerwiegenden Ereignissen; Sanktionen mit tatsächlich verbuchter Gunständerung und nativer Feindseligkeitsmeldung |
| Entscheidung | Nativer Entscheidungsbrief oder Dialog mit tatsächlichen Aktionen |

Ausführlicher Brief: aussagekräftiger Ereignistitel, kurze Beschreibung, Ursache und Betroffene, tatsächliche Auswirkungen, nur relevante Belohnungen/Verluste/Fristen, nächster Schritt, native gültige Zielaktionen. Kein redundanter Chronik-Kopf. Fristen in Briefen als Momentaufnahme kennzeichnen. Fehlerdiagnose ins Log, technische Fehler nicht als reguläre Niederlage ausgeben.

Die native Fensterschale, Schriftgrößen, dynamische Texthöhen, Scrollbereiche und Buttons bleiben RimWorld überlassen. Mod-Farben im Inhalt: Türkis #97CFBB für Abschnittsüberschriften, Gold #E1CF9D für Titel/Werte, helle positive #A9E9B9, Warnung #FFE09A, negative #FFC0C3. Referenz UN Peacekeepers: #253646, #354B60, #9DD6FF, #E5E9EF, #FFFFFF, #A9E9B9, #FFE09A, #FFC0C3; Aragorn behält seine eigene Farbidentität. Für eigene Nicht-Nachrichten-UI: Medium für Titel/Werte, Small für Abschnittsüberschriften/Text; Innenabstand 16, Zeilenabstand zusätzlich 6, Absätze 12, Abschnitte 24, Buttons 8. Native Container nicht künstlich durch eigene Fenster ersetzen.

Native Aktionen und Ziele erhalten: springen, betroffene Person/Ort, Questbuch, Belohnung, annehmen, ablehnen, später entscheiden, schließen, ausschließlich wenn die native Aktion gültig ist. Schmiedegespräch ist ein nativer Dialog mit expliziter Bestätigung/Abbruch. Die Mission selbst wird niemals durch ein Benachrichtigungselement verändert.

Questbuch ist zentral: bei Annahme eine kurze native Meldung statt wiederholtem Brief. Nur beim Zeichnen des nativen Questbuchs wird für eigene aktive Quests der aktuelle Status aus den vorhandenen Komponenten ergänzt. Originalbeschreibung sofort wiederherstellen (auch bei Fehler). Keine Speicherung von transienten UI-Texten. Native Questziele und Fristen bleiben erhalten. Fortschritte, Gegner und nächste Schritte anhand der echten Zustände. Gizmo öffnet das native Questbuch; Beschwörung/Rückruf bleiben eigenständige vorhandene Fähigkeiten. Keine alte Live-Chronik als überlagerndes Fenster.

Spam vermeiden: pro real erzeugter Angriffswelle ein Bericht mit tatsächlicher Anzahl statt Einzelmeldungen, vorhandene gespeicherte Angebots-/Wellen-/Questzustände verhindern erneute Meldungen nach Laden. Doppelte Annahme-/Abschlussberichte entfernen. Freiwilliger Fortschritt: erster Hinweis sofort; weitere gleichartige Ereignisse pro Auftrag und Ereignistyp innerhalb einer Spielstunde (2500 Ticks) speichern und als Anzahl mit letztem Ereignisstand gesammelt melden. Nach Missionsabschluss keine veralteten optionalen Zusammenfassungen. Die bestehende gespeicherte Ein-Stunden-Sperre für Gunstsanktionen bleibt unverändert; tatsächliche Gunst vorher/nachher und Differenz ausgeben, native Feindseligkeitsmeldung erhalten; kritische Entscheidungen und Abschlüsse nie durch optionale Einstellungen verlieren. Optionales Angebot und gewöhnlicher Fortschritt separat speicherbar, unabhängig von Gameplay.

Zentrale Klasse `AragornNotificationUI.cs` verwaltet Typ, Priorität, Texte und native Zielverknüpfungen. `AragornChronicleStatusWindow.cs` enthält nur Statusdaten und native Questbuch-Integration, keine Window-Klasse. `AndurilForgeProgressHUD.cs` zeichnet den tatsächlichen gespeicherten Arbeitsfortschritt mit nativen GUI-Widgets, nicht mit Weltshadern. Alle Spieltexte DE/EN lokalisieren. Keine erfundenen Belohnungen oder Werte; Gunständerungen nur tatsächlich verbucht melden. Keine Änderung von Schaden, Belohnungen, Diplomatie, Questzuständen oder gespeicherten Gameplay-IDs durch UI.

## 4. Mod-Einstellungen

Eine gemeinsame scrollbare Seite mit Kopfzeile ARAGORN – ARMY OF THE DEAD / Campaign Settings (lokalisiert). Vier Bereiche (Kampagne, Geisterarmee, Fähigkeiten, Benachrichtigungen), goldene Überschriften in Small, einheitliche Gizmo-Symbole, native Regler mit türkisen Werten, aktueller Wert rechts, Grenzen darunter, kurze Erklärung, klare Checkbox. Keine zusätzlichen Speichern-, Anwenden- oder Zurücksetzen-Schaltflächen.

| Bereich | Einstellung / gespeicherter Schlüssel | Standard | Grenzen | Schritt |
|---|---|---:|---|---|
| Kampagne | Questgefahr / questDangerMultiplier | 1 | 0,5–3 | 0,25 |
| Geisterarmee | Beschwörungsdauer / summonHours | 6 h | 6–13 h | 1 h |
| Geisterarmee | Geisterrüstung / ghostArmorEnabled | an | an/aus | Checkbox |
| Geisterarmee | Klassenfaktor / ghostArmorMultiplier | 1 | 0,5–2,0 | Schritt 0,05 |
| Geisterarmee | Profaned-Rüstung / questArmorEnabled | an | an/aus | Checkbox |
| Geisterarmee | Profaned-Faktor / questArmorMultiplier | 1 | 0,5–2,0 | Schritt 0,05 |
| Geisterarmee | Königlicher Befehl / kingBuff | 2 | 1,5–3 | 0,5 |
| Fähigkeiten | EMP-Schaden / empDamage | 100 | 0–300 | 10 |
| Fähigkeiten | Königlicher Blitzschaden / kingLightningDamage | 20 | 5–100 | 5 |
| Benachrichtigungen | Auftragsangebote / notifyOffers | an | an/aus | Checkbox |
| Benachrichtigungen | Freiwilliger Fortschritt / notifyProgress | an | an/aus | Checkbox |

Geisterrüstung: separater Schalter, Klassenfaktor 50–200 % in 5er-Schritten (Standard 100 %). Basis Bogen/Bombardier 450, Schwert 512, Axt 555, Hauptleute 575, König 600 Prozentpunkte. Gesundheitsskalierung 1,0. Profaned-Quest-Rüstung: eigener Faktor 50–200 % in 5er-Schritten, Standard 100 % = +1000 Prozentpunkte nur bei explizit erzeugten Profaned-Missionsgegnern; native Rüstung und Verschleiß bleiben erhalten. Die heutigen Klassenprüfungen haben keinen zusätzlichen Ritualschutz für erwachte Geister. Aus: inaktive Hediff-Markierung ohne Bonus. Sofortige Aktualisierung geladener markierter Pawns über bestehende Refresh-Routine. Beschwörungs-Cooldown 13 Spielstunden; Questgefahr: die betreffenden mod-eigenen Erzeugungsroutinen berücksichtigen bis zu 300 kampffähige Gegner pro Karte und Fraktion; kein globales Limit für normale Überfälle. Entwicklerwerkzeuge nur bei Prefs.DevMode; bestehende Voraussetzungen unverändert. Legacy-Feld profanedCount, Speicherschlüssel, Defaults und Schrittweiten erhalten.

Implementierung: `Source/AragornSettingsUI.cs` und `Source/AragornMod.cs`. Mess-/Layoutdurchlauf darf keine Werte schreiben oder Aktionen auslösen.

## 5. Kampagne und Gestaltung der Spielwelt

Neun Abschnitte, sechs Klassenprüfungen, 13 Geister. Keine Umstellung auf dreizehn unabhängige neue Prüfungen. Alte begonnene Legacy-Quests weiterhin unterstützen.

| Nr. | Mission (englische Workshop-Bezeichnung) | Spielziel / Belohnung |
|---|---|---|
| 01 | The Lost Heir | 500 Holz für den Übergang, Wachen überwinden, Aragorn befreien |
| 02 | The Blade Reforged | Goldene Schmiede bewachen, Andúril neu schmieden |
| 03 | The Three Graves of the Oath | Profaned besiegen, 3 Sarkophage öffnen und Geister besiegen, 3 Schwertgeister |
| 04 | The Shadowed Battlements | Profaned besiegen, 3 Sarkophage öffnen und Geister besiegen, 3 Bogenschützen |
| 05 | The Fires of the Curse | Profaned besiegen, 2 Sarkophage öffnen, 2 Bombardiere besiegen |
| 06 | The Axes of the Forsworn | Profaned besiegen, 2 Sarkophage öffnen, 2 Axtgeister besiegen |
| 07 | The Banners of the Lost | Wachen und 3 Wellen besiegen, 2 Sarkophage öffnen und Geister besiegen, 2 Hauptleute |
| 08 | The Final Oath | Leibgarde und 3 Wellen besiegen, König erwecken und besiegen |
| 09 | The Silence of Iron | Mechanoiden besiegen, EMP-Sturm |

Für aktuelle Details sind C#, Defs, Übersetzungen und Validatoren maßgeblich. `MOD_BESCHREIBUNG.md` ist die neutrale aktuelle Übersicht. `QuestDesign/` ist historisches Architektur- und Entwurfsarchiv; auch der genehmigte 52×32-Kernplan der Schwertkrypta beschreibt einen früheren Gegnerstand. Den Grundriss als Layoutreferenz erhalten, nicht alte Gegnerzahlen übernehmen. Rettung: Tiefwassergraben, südliche Brückenbaustelle (500 Holz, 3×7 Felder), verschachteltes Gefängnis; Schmiede bewusst offen, goldene Divine-Order-Ruine; Krypten individuell, taktische Deckung, überdachte geschlossene Räume, sichtbare Freiflächen. Pflichtwände/Türen vor optionaler Deckung, keine zerstörerische Erneuerung bestehender Karten. Sarkophage unzerstörbar, durch Aktion entsiegeln statt zerstören; seit dev11–14 gemeinsame Vorbedingungen: Profaned besiegen, bei Hauptleuten/König die vorgesehenen Wellen vollständig besiegen, dann den jeweiligen Geist durch Öffnen des Sarkophags erzeugen; keine zusätzliche Unverwundbarkeit von Geistern, normale Rüstung bleibt wirksam. Stabile Race-/PawnKind-/Def-IDs und gespeicherter Fortschritt bleiben erhalten.

## 6. Grafik und Assets

Geister: leuchtendes Türkis, klare Silhouetten je Klasse, König mit Krone, Schützen mit Kapuze, unterschiedliche Rüstungen; Original-Spielgrafiken verwenden. 13 Geister × east/north/south = 39 Texturen unter `Textures/Aragorn/Spirits/`. Waffen bleiben separate RimWorld-Assets, keine in Sprites eingebrannten Waffen. Andúril: `Textures/Aragorn/Weapons/Anduril_Reforged.png`, akzeptierte v0.26-Gestaltung rekonstruiert in dev3. König seit dev25 unbewaffnet; der alte Königsstab einschließlich Def, Textur und Übersetzungen ist seit dev31 vollständig entfernt. Gizmos unter `Textures/Aragorn/Gizmos/`; vorhandene Symbole wiederverwenden. `About/ModIcon.png` bleibt das kleine Menü-/Ladesymbol und wird nicht automatisch durch das Workshop-Titelbild ersetzt. Keine alten Grafiken ungeprüft über produktive Assets kopieren.

## 7. Steam Workshop und Titelbild

Alle Workshop-Präsentationen auf Englisch. Quadratisches Titelmotiv: goldener ARAGORN-Schriftzug, ARMY OF THE DEAD, goldener Rahmen, Aragorn vorne, türkis leuchtender König und Geister dahinter. Neues vom Nutzer geliefertes Motiv ersetzt das bisherige `About/Preview.png`. Kein Neuzeichnen, Verzerren oder Beschneiden des Motivs. Export: 800×800 RGB PNG, unter 1.000.000 Bytes. Quellbild 1254×1254, Dateiname `Aragorn und die Armee der Toten(3).png`.

Vorschau-SHA256: 5593d9007b333f79a6317ee07abdb903db486aae729768c8461752938242f88f
Original-SHA256: 7a9ff5b02cac81eb9694de582737c2e58209da14d718ae5b3f5bff051c881127

Workshop-Referenzen (Entwicklungsarchiv, nicht automatisch öffentliche Mod-Assets):
- The Campaign: 3×3 Missionskarten mit Nummer, Typ, Titel, Ziel, goldener Belohnung und Originalsymbol.
- Customizable Gameplay: vier Bereiche Kampagne, Geisterarmee, Fähigkeiten, Benachrichtigungen; tatsächliche Grenzen und Defaults. Neue englische Informationsgrafik als eigenständige Präsentation, nicht als UI-Screenshot.
- Chronicle of Oaths UI Preview: **historisch und zu ersetzen**. Zeigt entfernte eigene Fenster. Neue UI-Präsentation ausschließlich mit echten englischen Ingame-Aufnahmen nach der Abnahme; kein Nachbau als angeblicher Screenshot.
- The Army of the Dead: alle 13 Originalgeister nach sechs Klassen; tatsächliche Anzahl korrekt.
- Originale Einstellungsanleitung IMPLEMENTIERUNG.md und Settings_UI_Entwurf.html: Entwurf als Referenz, nicht Spielcode.

RimWorld liest `About/Preview.png` als Mod-/Workshop-Vorschaubild; Steam verlangt unter 1 MB. Feste Workshop-ID `3841061855` in `About/PublishedFileId.txt` (https://steamcommunity.com/sharedfiles/filedetails/?id=3841061855; öffentlich gelisteter Autor phillipfrei). Package-ID bleibt `aragorn.armyofthedead`; stabiler öffentlicher Name `ARAGORN – ARMY OF THE DEAD`. Diese IDs bleiben in jedem GitHub-Build und jeder Komplettmod erhalten. Die englische Beschreibung in `About/About.xml` bleibt kurz und aktuell; Versionshistorie in `Design/CHANGELOG.md`, Versionsstand in `Design/VERSION.txt`. Keine ID eines anderen Workshop-Eintrags übernehmen. In Steam mit dem Eigentümerkonto über RimWorld-Entwicklermodus → Mods → lokale Mod → Erweitert → Upload/Update im Steam Workshop aktualisieren. Erst danach erscheint das neue Bild online. Quelle: https://rimworldwiki.com/wiki/Modding_Tutorials/Mod_Folder_Structure und https://rimworldwiki.com/wiki/Modding_Tutorials/Distribution. Weitere Workshop-Bilder bei Bedarf separat auf der Workshop-Seite verwalten.

## 8. Weiterentwicklung und Abnahme

- Aktuellen GitHub-Head und die neueste tatsächlich ausgelieferte Mod abgleichen. Repository: https://github.com/PhillipFrei/Aragorn-Armee-der-Toten; `Aragorn_ArmyOfTheDead_Entwicklungsprojekt_v0_1/Aragorn_ArmyOfTheDead/`.
- dev7-Spielbasis: Commit 8c21196778b8a9011aa3ca54c254390e8ef13b5e; erfolgreicher Build https://github.com/PhillipFrei/Aragorn-Armee-der-Toten/actions/runs/46213829653. dev8 ist ein reines Präsentationspaket ohne neue DLL; der Code-/Logstand bleibt dev7. Das neue Preview muss bei jeder späteren Paketierung erhalten bleiben. Das exakte dev8-Preview ist ab dev9 auf GitHub übernommen. Paketierung prüft seine SHA256 mit obiger Sollsumme, die feste Workshop-ID und die Beschreibung. Bei künftig genehmigter Titelbildänderung Sollsumme und Designleitfaden gemeinsam aktualisieren.
- Neue Designentscheidungen hier ergänzen, Datum und betroffene Dateien dokumentieren. Im Spiel werden nur tatsächliche Werte angezeigt; Workshop-Entwürfe sind keine technische Spezifikation.
- Alle Validatoren, DE/EN-Schlüssel und Platzhalter, DLL-Kompilierung, Paketstruktur, Versionskennung und PNG-Größe prüfen. Installierbare Komplettmod als ZIP mit unverändertem Ordner `Aragorn_ArmyOfTheDead`. Keine Referenz-DLLs, Fremdmods, private Logs, Arbeitsbilder oder historischen ZIPs in die öffentliche Mod packen.
- Ingame-Abnahme auf Mac M3 / RimWorld 1.6: UI-Fenster und Buttons, DE/EN, UI-Skalierung, Einstellungen speichern/neu öffnen, Quest-Rüstung und Dev-Bedingungen, Briefhistorie und laufende Missionen. Build-Erfolg ist kein Laufzeittest.

**Quellenbasis:** tatsächlicher dev19-Quellcode und installierbare dev19-Komplettmod, aktuelle C#/XML/DE-EN-Übersetzungen, freigegebene Designregeln und Pakete 1–5. Die bisherigen Workshop-Referenzbilder und ältere Entwürfe sind historische Referenzen; die freigegebene Vorschaugrafik bleibt unverändert. Technische Abnahme: `ABNAHME_DE.md`. Englische Workshop-Texte: `WORKSHOP_EN.md`.

## 9. Versionsabgrenzung

Die früheren dev5–dev10-Entwürfe eigener Chronik-Briefe und Live-Fenster sind historisch, seit dev15 nicht mehr die Gestaltungsgrundlage. Workshop-UI-Mockups müssen vor Verwendung gegen echte Screenshots der nativen Oberfläche ausgetauscht werden.

## 10. Paket 1 – verbindliche Ereigniswege (dev16)

Gameplay übergibt Fakten über die semantischen Methoden von `AragornNotificationUI`: `Offer` (automatisches optionales Dauerangebot; bewusst angefordertes Dev-Angebot bleibt möglich), `Accepted` (kurze Annahmebestätigung), `Progress` (optional), `Feedback`/`SuccessFeedback` (direkte Spieler-Rückmeldung), `Warn`/`Reject` (immer sichtbare Warnung/Aktionsfehler), `CombatFeedback` (bereits sichtbares, unmittelbar ausgelöstes Kampfereignis), `Encounter`/`Attack` (dringlicher nativer Brief), `Success`/`Failure` (Abschluss), `Technical` (technischer Abbruch, keine fälschliche Kampf-Niederlage), `Sanction` (tatsächliche Auswirkung) und `Confirm` (nativer Entscheidungsdialog). Keine frei gewählte LetterDef/MessageTypeDef außerhalb des zentralen Zustellwegs. Native End- und Gunstzustände unverändert; für einen bereits gemeldeten Questabschluss keine zweite Abbruchmeldung. Zielvalidierung vor Zustellung, native Brief- und Questaktionen unverändert.

Struktur: `Body` verbindet ausschließlich nichtleere Absätze; `Section` setzt türkisfarbene Abschnittsüberschriften; `Value` hebt tatsächliche Werte goldfarben hervor, negative/positive Gunständerungen je nach Vorzeichen rot/grün; `Next` zeigt den nächsten Handlungsschritt. Titel mit Bezug zum konkreten Auftrag. Keine eigene Fensterschale und kein zusätzlicher Chronik-Kopf. Status in Angriffsmeldungen ist die Momentaufnahme bei Erzeugung. Bereits vorhandene Abschnitte in DE/EN bleiben unterstützt. Historische native Briefe werden nicht umgeschrieben.

Gespeicherte Bündelung: nur gewöhnliche freiwillige Questfortschritte (Schmiede bereit / Wachauftrag erteilt) werden je Quest und Ereignisschlüssel innerhalb 2500 Ticks zusammengefasst. Einmalige Initialisierung eines anderweitig rekrutierten Aragorn optional; keine doppelte Rettungsmeldung nach Questabschluss. Brückenerfolg, ausgelöste Fähigkeiten, Erwecken von Gegnern und direkte Aktionsfehler bleiben unmittelbare Rückmeldungen. Angebote, Angriffswellen, Abschluss- und Sanktionsereignisse verwenden ihre vorhandenen gespeicherten Zustände statt einer globalen Zeitunterdrückung. Alte gespeicherte Fortschrittsbündel bleiben lesbar. Keine Benachrichtigungseinstellung verändert den Spielablauf.

Dieses Paket betrifft nur den Nachrichtenweg und die strukturelle Gestaltung. Vollständige inhaltliche Überarbeitung jeder Mission, Questbuch, Fähigkeitswerte/-symbole, Einstellungen-Layout und Workshop-Assets folgen separat. Ingame-Abnahme und tatsächliche native Aktionsverfügbarkeit offen.

## 11. Paket 2 – Kampagne und natives Questbuch (dev17)

Aktive eigene Quests zeigen während des nativen Zeichnens eine aktuelle, lokalisierte Aufgabenübersicht statt einer doppelten statischen Beschreibung. Vor Anreise bleibt die vollständige aktuelle Missionsbeschreibung mit Belohnung erhalten. Historische und fremde Quests bleiben unverändert; die Originalbeschreibung wird im Harmony-Finalizer wiederhergestellt. Ziele sind textuelle Statuszeilen in nativer Schrift (offen/erledigt, Zähler), keine künstlichen Fensterelemente. Belohnung als erwartete Freischaltung kennzeichnen; Abschlussbrief der Klassenprüfung nennt die tatsächlich neu freigeschaltete Anzahl. Wellen der Schmiede sind ausgelöste Wellen, keine behaupteten besiegten Angriffe. Bei Hauptleuten und König werden eingetroffene und besiegte Wellen anhand der bestehenden sequenziellen Vorbereitung getrennt. Bei alten bereits freigegebenen Prüfungen mit unvollständiger Wellenhistorie keine erfundene Wellenbilanz. Alte Einzelprüfungen behalten ihre eigene Aufgabe. Nächster Schritt folgt dem tatsächlichen Zustand, einschließlich Pausengründen an der Schmiede. Der bestehende eigene QuestPart liefert zusätzlich zum Weltort ein gültiges sichtbares lokales Ziel (Brücke, Gegner, Sarkophag oder Schmiede); native RimWorld-Zielaktionen bestimmen die Darstellung. Kein neuer Gameplay-Zustand, keine Änderung von Kampfregeln, Belohnungen, Zeitwerten oder Save-Keys. Tatsächliche Darstellung der Rich-Text-Zeilen und Sprungziele noch ingame prüfen.

## 12. Paket 3 – Fähigkeiten und Datenintegrität (dev18)

Native Fähigkeitstooltips verwenden `AragornAbilityUI` mit einheitlichen Wertezeilen, goldenen tatsächlichen/eingestellten Werten, Reichweite, Grundschaden, Wirkungsradius, Abklingzeit und Restzeit. Zeitangaben basieren auf den vorhandenen Ticks (2500 je Spielstunde, 60 pro Sekunde bei Normaltempo); Restzeiten werden nach oben gerundet, auf dem Gizmo kompakt. Keine Änderungen der Timer. Vorhandene Sperrbedingungen und native Zielwahl bleiben bestehen. EMP erhält ein eigenes Originalsymbol `Textures/Aragorn/Gizmos/EmpStorm.png` (mechanischer Helm und Impulsringe, 128×128, in der bestehenden Grün-Gold-Palette); alle anderen Grafiken bleiben unverändert.

Beschwörungsbericht: tatsächlich anwesende, lebende Geister statt angenommener Anzahl; unvollständiges Ergebnis als Warnung. Rückruf: vor dem vorhandenen Cleanup erfassen, ob Geist/Leichnam anwesend war; danach tatsächliches Verschwinden prüfen, verbleibende Anzahl und Grund melden. Kein neuer Cleanup-Mechanismus oder veränderter Speicherzustand. Rundumschlag: `DamageResult.totalDamageDealt`, Anzahl geschädigter Ziele und tatsächliche Positionsänderungen. Königliche Blitze: wirksame gezielte Treffer, unterschiedliche geschädigte Gegner und Summe der direkten Schadensresultate; Wettereffekte nicht zugerechnet. EMP: Betäubungszustand vor und unmittelbar nach dem unveränderten `StunFor`-Aufruf beobachten; neue und bestehende Betäubung trennen, keine Wirkdauer/Verlängerung garantieren; wirklichen Schaden aus `DamageResult` berichten. Anzeige des Königsbuffs kennzeichnet zurückgerechnete Vergleichswerte als Näherungen. Alle Gameplay-Konstanten und Aufrufe unverändert; keine Prüfung der tatsächlichen Grafik, Tooltip-Umbrüche oder Fremdmod-Interaktionen im laufenden Spiel. Paket 4 übernimmt Layout und Schrift.

## 13. Paket 4 – visuelles Design (dev19)

`AragornUITheme` definiert die verbindlichen logischen GUI-Abstände: Inset 16, RowGap 6, ParagraphGap 12, SectionGap 24, ButtonGap 8. Normale Textfarbe #E5E9EF, Gold und Türkis sowie dunkelgrüne Panel-Palette bleiben erhalten. Native Textdarstellung ohne zusätzliche Texturen oder GUI-Transformationen, Medium für Fenstertitel/Einstellungsnamen/Werte, Small für Abschnittsüberschriften und Erklärung. Text wird in beiden Layoutdurchläufen mit der gleichen Schrift und Breite gemessen. Bei schmalen Fenstern Wert unter Bezeichnung; vertikaler Scrollbereich, reservierte Scrollbarbreite; keine doppelt gezeichneten Regler. Checkboxzustände stehen zusätzlich als Text da. Font und WordWrap werden nach dem Zeichnen wiederhergestellt. Die native Textausrichtung wird nicht verändert. Einstellungen, Grenzen, Schritte, Defaults, Scribe-Keys und Quest-Rüstungsaktualisierung unverändert. Beschreibungen präzisieren die modbezogene Gegnerberechnung, die Quest-Rüstung ohne abgeschafften Ritualschutz und die Grundwerte/Resistenzen der Fähigkeiten.

Die Schmiedefortschrittsanzeige bleibt ein natives GUI-Element (keine Weltmaterialien). Dynamische Texthöhe, Goldbalken mit exakt geklemmtem tatsächlichem Fortschritt, Panel an sichtbare Bildschirmgrenzen angepasst. Native Job-Fortschrittsanzeige für Brückenbau und natives Questbuch bleiben unverändert; keine zusätzlichen Overlays oder eigenen Nachrichtenfenster. Einheitliche Symbolauflösung über `AragornUITheme.Icon`; `QuestBook.png` (offenes Buch) für Kampagnenbereich und Questbuch-Gizmo, `Notifications.png` (Glocke) für Benachrichtigungseinstellungen. Beide 128×128, grün-goldene geometrische Originalsymbole; vorhandene Geister-, Waffen- und Fähigkeitstexturen bleiben unverändert. Workshop-ID und Titelbild unverändert. Mac-M3-Ingame-Abnahme von Schrift, Scrollbarkeit, Reglern, Symbolen und HUD bei mehreren UI-Skalierungen bleibt erforderlich.

## 14. Paket 5 – Dokumentation, Workshop und Abschlussprüfung (dev20)

Aktuelle Übersicht `MOD_BESCHREIBUNG.md`, Installationshinweise `README_v0.39_DE.txt` (historischer Dateiname, aktueller Inhalt), `WORKSHOP_EN.md` und `ABNAHME_DE.md`. Frühere Konzeptdokumente ausdrücklich archiviert bzw. markiert. Priorität: aktuelle Spielregeln in C#/Defs und bestätigte Nutzeranforderungen, nicht alte Werbegrafiken. Der englische About-Text verweist auf das native Questbuch. `scripts/render_workshop.py` erstellt separate englische Infografiken aus den unveränderten produktiven PNGs und aktuellen Kampagnen-/Einstellungsdaten. Kein gerendertes Konzept als Ingame-Screenshot ausgeben. Das neue Workshop-Paket enthält keine Spiel-DLL oder privaten Referenzen; echte Screenshots und Veröffentlichung mit dem Steam-Eigentümerkonto bleiben offen. `scripts/validate_release_docs.py` prüft Version, Identität, Dokumente, aktuelle Workshop-Aussagen, historische Kennzeichnung und unveränderte Quellreferenzen der Grafik. Abschluss der fünf Entwicklungspakete ist kein Nachweis einer Ingame-Abnahme und kein stabiler Release. Abnahmeplan gilt vor öffentlicher Freigabe.

## 15. Schmiedefortschritt auf der Karte (dev21)

Kompakte Ausnahme von den allgemeinen Panelabständen: native Small-Schrift, einzeilig, 3–5 GUI-Einheiten Innenabstand, 2 Abstand zum 4–6 Einheiten hohen Goldbalken. Die projizierte Zellgröße steuert die Abmessungen; bei weitem Zoom kürzere Beschriftung mit Prozent und Wellenzähler statt langem Titel. Mindestbreite nur für lesbaren Text. Kein GUI-Scaling, keine Weltshader, keine Änderungen an Arbeit, Wellen, Belohnung oder Save-Keys. Vollständiger Status (laufend/pausiert/Übergabe) im nativen Tooltip und Questbuch. Bei verschiedenen Kamera- und UI-Skalierungen im Spiel prüfen.

## 16. RimWorld 1.6 / 1.7 (dev22)

Gemeinsame Inhalte im Mod-Root. LoadFolders.xml lädt pro Spielversion nur den passenden Assembly-Ordner zusätzlich. Dieselben C#-Quellen, 1.6 net472 mit bisherigen Referenzen und Harmony 2.3.3; 1.7 net10.0 mit RimRef 1.7.5028 und Harmony 3.0.0-rc.7. Kein Gameplay-Rebalance. Die frühere 1.7-Initialisierung mit dev21 belegt nicht die vollständige Laufzeitkompatibilität der neuen DLL. Ingame-Abnahme, alte Spielstände und Fremdmods weiter prüfen. Workshop-ID und Titelbild unverändert.

## Dev25 – König und Schmiedeposten
König ohne ausgerüstete Waffe (auch Altspielstände und Klassenprüfung), natürliche Nahkampfangriffe, Blitz und Königsbuff bleiben. Zehn separate, gespeicherte Verteidigungsposten um die Schmiede; sechs Ritter, vier Scharfschützen. Postenabstand mindestens zwei Felder, begehbare erreichbare Felder, keine Arbeitspositionen. Alte Einzel-Lords migrieren ohne Teleportation oder neue Einheiten. Keine Änderung der Rüstungsregler, Wellen, Fraktionen oder Arbeitszeit.

## Dev26 – Außenverteidigung und offener Himmel
Die zehn Posten liegen mindestens drei Felder außerhalb der 25 × 21 Außenmauern, auch beim kleineren Notlayout. Bezugspunkt Kartenmitte, nicht Werkbank; sechs Ritter an den vier Seiten und vier Scharfschützen an den Ecken. Begehbare, erreichbare, dachfreie Posten mit Mindestabstand; keine neuen Einheiten bei Migration oder Verlust. Gemeinsame Geometrie in ForgeExteriorLayout. Im vorbereiteten 35 × 31 Bereich werden verbliebene natürliche Felsdächer über geräumten Feldern und Nebel auf offenen Flächen nach Bau und einmalig nach Kartengenerierung bzw. bei alten Spielständen repariert. Intakter Fels, konstruierte Dächer und Kartenbereiche außerhalb bleiben unberührt. Keine Änderung der Wellen, Rüstungswerte oder Fähigkeiten. Laufzeitprüfung noch offen.

## Dev27 – Brückenversorgung
Automatisch beim Erzeugen der Baustelle (und einmalig auf aktiven Altkarten) angelegtes natives Holzlager: ausschließlich Holz, höchste Priorität, mindestens neun zusammenhängende begehbare erreichbare freie Uferfelder innerhalb fünf Feldern zur Baustelle, mehr bei kleinen Holzstapeln soweit Platz vorhanden. Keine Überschneidung mit bestehenden Zonen, keine Blockade der Brückenachse; geeignete vorhandene Lager werden unverändert akzeptiert. Normale Transportarbeit, kein Holzspawning oder Teleportieren. Spieleränderungen nach erfolgreicher Anlage werden nicht überschrieben; bei fehlendem Platz wird die Anlage später erneut versucht. Holzbedarf unverändert 500, Arbeitsbedarf 20.000 statt 10.000, acht Spielstunden bei 100 % Baugeschwindigkeit. Alte bezahlte Baustellen behalten Bezahlstatus und prozentualen Fortschritt, fertige Brücken bleiben fertig.

## Dev28 – Missionsbeleuchtung
Neun individuelle Beleuchtungspläne in AragornQuestLighting.cs, Zielobergrenzen 40/20/32/30/30/26/32/34/20 Laternen in Kampagnenreihenfolge. Wandnahe Räume, Ecken, Vorhöfe, Torflanken. Originale Profaned-Laterne (1.6-Referenz Buildings_Profaned.xml: Radius 4, kein Brennstoff); keine Änderung der Defs. Mindestens 3,5 Felder Abstand; belegte Felder, Zonen, Wasser, Türen, enge Durchgänge, Särge und reservierte Arbeits-/Wachposten ausschließen. Bei Konflikten Laterne auslassen statt Architektur ändern. Neue originale Profaned-Braziers unmittelbar nach Spawn mit CompRefuelable.Refuel bis zur tatsächlich geladenen Kapazität befüllen (1.6-Referenz: 30, Startwert 0). Kein periodisches Nachfüllen oder Eingriff in Spielerbauten. Nur neue Kartengenerierung, keine nachträgliche Überbauung aktiver Karten. 1.7-Fremdmod-Def und tatsächliche Lichtwirkung noch im Spiel prüfen.


## Dev29 – Geisterkampf, Weltkartenmarker und Finale

Dev29 (AP 1–6): Klassenrüstung über native Hediff-Stufen (unabhängiger Schalter, 50–200 %); die drei Rüstungsarten erhalten die vorgesehenen Klassenwerte. Normale Geisterangriffe mit Faktor 3, ohne zusätzlichen Durchdringungsfaktor; Nahkampf-Grundwert 95 %, Fernkampf-Grundziel 99 %, keine erzwungene Streuung. Deckung, Wetter, Rauch, Ausweichen und Fremdmod-Effekte bleiben relevant. Waffenanzeige bevorzugt den nativen Renderpfad und unterdrückt doppelte Zeichnung im selben Renderaufruf. Neun individuelle Weltkartenmarker, Migration alter verfolgter Prüfungsorte ohne Kartenreset. Nur die Maschinenfestung erhält vierfache native Bedrohungspunkte und eine Mindestanzahl von 24 × Regler (50 %: Ziel 12 Verteidiger bei funktionierender Generierung; maximal 100). Begonnene Kämpfe bleiben unverändert. Technische Prüfungen ersetzen keine Spielabnahme.


## Dev30 – Questgefahr
Dev30: Questgefahr 50–300 %, Standard 100 %, Schritt 25 %. Gespeicherte Werte über 300 % werden begrenzt. Native Bedrohungspunkte nur für Aragorn mit Erzähler-Wohlstand bis 1 Mio. und Erzähler-Gefahrenstufe bis 220 % berechnen; Budget = native Punkte × Questgefahr × Missionsfaktor. Gegnerobergrenze: 50 bei 50 %, 100 bei 100 %, 150 bei 200 %, 200 bis 300 bei 300 %; Bonus ab 200 % abhängig vom Wohlstand und Erzähler (100–220 %). Bestehende kampffähige Gegner derselben Fraktion zählen mit. Maschinenfestung behält Faktor 4, Mindestziel 24 × Regler und bei 50 % maximal 12 neue Verteidiger; Budget und Cap bei Site-Erstellung gespeichert. Bestehende Kämpfe werden nicht zurückgesetzt. Normale Überfälle unverändert; Laufzeitprüfung offen.


## Dev31 – Exklusive Questwaffe
Andúril wird ausschließlich durch die Schmiedequest, die Wiederherstellung nach abgeschlossener Quest oder die ausdrückliche Dev-Abkürzung erzeugt. Handel, automatische Ausrüstung, allgemeine Beute/Belohnungen und Relikte werden über native Def-Felder ausgeschlossen; ThingSetMakerUtility.CanGenerate und ThingSetMaker.Generate sind zusätzlich nur für AR_Anduril abgesichert. Andere Mods, die direkt ThingMaker aufrufen, sind nicht durch allgemeine Generatorfilter kontrollierbar. Der Königsstab ist entfernt; bei Altspielständen mit dem Stab vor dem Update ein Backup anlegen und vorhandene Exemplare möglichst vorher entfernen.
