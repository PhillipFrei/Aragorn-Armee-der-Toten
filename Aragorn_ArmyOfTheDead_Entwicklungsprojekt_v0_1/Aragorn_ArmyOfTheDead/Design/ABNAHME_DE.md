# Abschlussprüfung der fünf Designpakete
**Prüfziel v0.39.9-dev31 · RimWorld 1.6 / 1.7 · Mac M3**

## Technischer Nachweis und Grenze
Die bisherige dev19-Komplettmod wurde aus dem gelieferten ZIP geprüft: 118 Dateien, CRC ohne Fehler, 24 XML, 55 PNG, 27 C#-Dateien, 450 Keyed-Einträge je Sprache, eine kompilierte Mod-DLL. GitHub-Basis: f2656279844898da5e02f8e8beee81c217431f1d, Build 46712868359. Die neue dev20-Version erhält erneut sämtliche vorhandenen Validatoren, den Klassen-/Migrations-Harness, eine Dokumentationsprüfung, Kompilierung und Paketprüfung. Den tatsächlichen Laufstatus im zugehörigen GitHub Actions Run nachsehen. Keine dieser Prüfungen ist ein RimWorld-Spieltest.

## Abnahme vor öffentlicher Freigabe
Alle Kästchen sind offen, bis der jeweilige Laufzeittest tatsächlich durchgeführt wurde. Verwende eine Kopie des Spielstands, sichere den alten Modordner und erhalte die vorhandenen Workshop- und Package-IDs.

### Start, Einstellungen und Integration
- [ ] Start mit Harmony, Profaned, Divine Order und VEF; keine neuen roten Fehler in Player.log. Test mit üblicher Modliste; DLC-Varianten und Fremdmod-Rüstungseffekte separat prüfen.
- [ ] Deutsch und Englisch, UI-Skalierung 100 % und weitere auf dem Mac tatsächlich angebotene Skalierungen; keine verschwommene Schrift, abgeschnittene Werte, Überlagerungen oder unbedienbare Slider.
- [ ] Alle fünf Regler an Min/Max und Zwischenwerten testen, drei Checkboxen, Einstellungen schließen, Spiel neu starten; gespeicherte Werte stimmen. Rüstung an/aus bei geladenen markierten Pawns, keine Änderung unbeteiligter Pawns.
- [ ] Beide Meldungseinstellungen separat an/aus: Questangebote bleiben im Questbuch annehmbar; Angriff, Entscheidung, Sanktion und Abschluss bleiben sichtbar. Wiederholte Wachaufträge innerhalb einer Spielstunde und Save/Load prüfen.
- [ ] Native Briefe, Zielaktionen, Questannahme, Archiv und Fremdmodbriefe unverändert. Schmiededialog annehmen/abbrechen.
- [ ] Questbuch bei Angebot, Anreise, laufender Mission, Abschluss, historischem Eintrag öffnen; Text und Sprungziele aktuell, nur gültige sichtbare Ziele, keine Veränderung anderer Quests.

### Alle neun Missionen
- [ ] Rettung: 500 Holz und tatsächlicher Brückenfortschritt, Unterbrechung/Save/Load, Rettung einmal gemeldet; Fehlschlag nachvollziehbar.
- [ ] Schmiede: Balken beginnt leer, steigt goldfarben bei aktiver Arbeit, kein rosa Material, pausiert bei Unterbrechung, bleibt nach Laden korrekt; Prozent und Wellen stimmen. Fertiges Andúril ausrüsten, Abschluss genau einmal. Goldschaden: tatsächliche Gunst vorher/nachher und Differenz, keine doppelte Sanktion.
- [ ] Schwert: Wachen besiegen, alle drei Sarkophage öffnen, Geister unmittelbar verletzbar, Freischaltung 3.
- [ ] Bogenschützen: dieselbe Prüfung für alle drei echten Geister; vorher/nachher Treffer, HP, Hediffs und Ausrüstung dokumentieren. Frühere Ingame-Meldung unsterblicher Bogenschützen ist durch automatisierte Tests allein NICHT widerlegt. Mit Rüstung an/aus und ggf. Fremdmod-Rüstungseffekten in einer Testkopie getrennt prüfen.
- [ ] Bombardiere und Axtgeister: alle Wachen zuerst, je zwei Sarkophage, beide Geister normal angreifbar; keine alte Ritual- oder Duellbeschränkung.
- [ ] Hauptleute und König: Wellen innerhalb des Komplexes, eingetroffen/besiegt unterscheiden, alle drei Wellen vor Sarkophagen abschließen; tatsächliche Freischaltung 2 bzw. 1. Save/Load mitten in der Wellenphase und nach Öffnen eines Sargs.
- [ ] Maschinenfestung: tatsächliche Verteidiger, einmaliger Abschluss, EMP erst nach Freischaltung.
- [ ] Alte gespeicherte Karten, Legacy-Einzelprüfung und Abbruch/Wiederangebot testen; keine zerstörerische Regeneration.

### Fähigkeiten, Datenintegrität, Grafik
- [ ] Beschwörung: erschienene Geister zählen, Waffen, Auswahl und Dauer korrekt; Tod/Down/Timeout/Rückruf und Rest-Cooldown. Keine falsche Erfolgsmeldung bei Teilfehler.
- [ ] Rundumschlag, königliche Blitze und EMP: Bericht mit tatsächlichen HP-/Schadensresultaten und beobachtetem Betäubungszustand vergleichen; keine garantierte EMP-Wirkdauer behaupten. Königsbuff und abgeleitete Vergleichswerte kontrollieren.
- [ ] Alle eigenen Symbole, 39 Geistertexturen, Andúril und den unbewaffneten König bei Spielzoom prüfen. Architektur, Fog, Dächer, Wasser und sichtbare Gegnerpositionen kontrollieren.
- [ ] Echte englische Aufnahmen: Questangebot/Questbuch, Angriffsbrief, Schmiedefortschritt (laufend/pausiert), Einstellungen (alle Bereiche), Fähigkeiten. Keine alte Chronik-Konzeptgrafik als Screenshot verwenden.
- [ ] Workshop-Update erst nach Zustimmung/Abnahme über Eigentümerkonto. Bestehende ID 3841061855 und Titelbild prüfen; englischen Beschreibungstext und neue Galeriebilder übernehmen.

## Fehlerbericht
Version, Spielversion, Sprache, UI-Skalierung, aktive Mods, Questphase, genaue Schritte, erwartetes/angezeigtes Ergebnis, Screenshot und frischen Player.log angeben. Auf Mac: `~/Library/Logs/Ludeon Studios/RimWorld/Player.log`. Beim Geisterschaden zusätzlich PawnKind-ID, Fraktion, geöffneten Sarkophag, HP/Hediffs, Rüstungseinstellung und Trefferergebnis vor/nach dem Schlag notieren.

## Bewusste Grenzen
Native RimWorld-Container bestimmen Briefabstände, Buttons, Scrollen und Questnavigation. Nur eigener Inhalt wird gestaltet. Textuelle Zielzeilen statt eigener Questbuch-Balken. Historische Nachrichten/Übersetzungs- und Save-Schlüssel bleiben zur Kompatibilität erhalten; abgeschaffte Mechaniken dürfen nicht als aktuelle Anforderungen gelesen werden. Technische Tests belegen keine vollständige Fremdmodkompatibilität, keine tatsächliche Schärfe und keine erfolgreiche Steam-Aktualisierung.

- [ ] Dev21: Schmiede bei naher, mittlerer und maximal entfernter Kamera prüfen. Anzeige belegt beim Herauszoomen weniger Platz; Prozent, Wellen und Tooltip stimmen.

## Dev22: 1.7-Freigabekandidat
- [ ] Je Spielversion genau die passende DLL geladen; keine neue eigene Warnung zur unterstützten Version.
- [ ] Auf 1.7.5028 alle relevanten Missionen, Fähigkeiten, UI, Speichern und Laden in einer Testkopie prüfen.
- [ ] Auf 1.6 Regression mit bisherigem Referenzstand prüfen.
- [ ] Fremdmod-Warnungen und doppelte Objekt-IDs aus dem dev21-Log separat prüfen; keine pauschale Kompatibilitätszusage für Abhängigkeiten.

## Dev23 – zusätzliche Laufzeitabnahme (offen)
- [ ] 13 + Legacy-Geister: 50/100/150/200 %, aus, alte deaktivierte Einstellungen, Tooltip, sofortige Änderung.
- [ ] Alte gespeicherte/enthaltene/Welt-Geister ohne +1000-Doppelbonus; keine Heilung. Verletzte Save-Kopie mit geringerer Gesundheit prüfen.
- [ ] Armor Integrity an/aus, echter Treffer und sichtbarer Verschleiß, Save/Load ohne Reset.
- [ ] Neue/alte aktive Schmiede: 6 Ritter + 4 Scharfschützen, Partial-Spawn/Retry/SaveLoad, keine Wiederbesetzung nach Tod; 7 Wellen/6 aktive Stunden unverändert.
- [ ] Tunika/Hose und Flowy sichtbar; bestehende Ausrüstung bewahrt; manuelle Haar-/Kleidungsänderung bleibt nach Save/Load.

Referenzprüfung: aktuelles main dev22 9a31bbb493637e487385485e4f58523532b80227. Armor-Integrity-Quellcode 3977833f8cb1ec4f696245c09035cd1fafcd0ee8: native Hediff-statOffsets vor StatPart_ArmorCondition; keine Verschleißänderung durch Aragorn. Das ist eine Codeprüfung, kein Laufzeitbeleg. Lokales Spiel 1.7.5028 rev893. Divine Order lokal mit 1.6-Defs; keine eigenständige 1.7-Def-Fassung bestätigt. Flowy/Long sind in Core-Defs vorhanden; die deutlich längere sichtbare Darstellung ist noch nicht bestätigt. Alte Crusader-Rüstung wird wegen fehlender Herkunftsmarkierung erhalten.

Technischer Zwischenstand: GitHub-Run 48544555894 (Commit b4f947893d0511af9d3a5c0efb0cab9c7e966d5b) bestand die bisherigen 12 Prüfungen, 650 zusätzliche Produktionslogik-Assertions mit Engine-Doubles und beide Kompilierungen. Save/Load-Tests im Harness prüfen die eigenen gespeicherten Zustände, keine vollständige RimWorld-Serialisierung. Dieser dev23-Zwischenstand ist historisch; die aktuelle Gesamtprüfung und die erweiterten Regler stehen im Branch codex/dev24. Die endgültige ZIP stammt ausschließlich aus einem erfolgreichen GitHub-Run.

Originaltexturen 1.7 liegen lokal in RimWorld.app/Contents/MacOS/Assets.zip als DDS-split-Daten vor. Direkte DDS-Dekodierung liefert kein verlässlich interpretierbares Bild; daraus wird keine visuelle Bestätigung für die Haarlänge abgeleitet. Flowy bleibt eine belegte Core-HairLong-Auswahl mit offener Ingame-Sichtprüfung.

## Dev24 – zusätzliche Prüfpunkte
- [ ] Beide Rüstungsfaktoren 50–200 %, alle 5-%-Schritte, unabhängige Schalter und Faktoren.
- [ ] Markierte Profaned: 100 % = +1000 Prozentpunkte, 50 % = +500, 200 % = +2000; normale unmarkierte Profaned bleiben unverändert.
- [ ] Reglerwechsel im bestehenden Save mit Armor Integrity: keine Heilung, kein Verschleißreset, sofortige Health-/Stat-Anzeige.

## Dev25
- [ ] König in Klassenprüfung, Beschwörung und geladenem dev24-Spielstand ohne Stab; Blitze und Befehlsbuff weiterhin wirksam.
- [ ] Zehn Wachen um die Goldschmiede verteilt, Posten und Wege frei, greifen Profaned an und kehren zum Posten zurück; keine neuen Einheiten nach Save/Load oder Verlusten.

## Dev26
- [ ] Neue Goldschmiede auf einer Karte mit Berg: kein natürliches Dach oder grauer Nebelstreifen auf der freigelegten Fläche; intakte Berge außerhalb bleiben erhalten.
- [ ] Sechs Ritter und vier Scharfschützen stehen vor der ersten Angriffswelle außerhalb der Außenmauern, kehren nach Kampf an ihre Posten zurück.
- [ ] Dev25-Schmiedekarte laden: Dachreparatur und Außenposten ohne doppelte Wachen; errichtete Dächer, Wachenverluste und Questfortschritt bleiben erhalten.

## Dev27
- [ ] Neue Rettungskarte: Holzlager neben dem Schild, nur Holz, kritische Priorität, 500 Holz mit ausreichendem Platz; normales automatisches Einlagern bei Transportarbeit, Brückenachse bleibt frei.
- [ ] Altes Rettungsgebiet: geeignete Spielerzone bleibt erhalten, kein doppeltes Holzlager nach Save/Load, absichtlich gelöschtes Lager wird nicht neu erzeugt.
- [ ] Bau bei 100 % Baugeschwindigkeit benötigt 20.000 Arbeit (acht Spielstunden), verbraucht genau 500 Holz. Teilfortschritt aus dev26 und bereits bezahltes Holz bleiben erhalten.

## Dev28
- [ ] Alle neun neu erzeugten Karten bei Nacht prüfen: geschlossene Räume und offene Höfe ausreichend beleuchtet, Wege, Särge, Arbeitsposten, Wachen und Lager frei.
- [ ] Neu erzeugte normale und Darklight-Kohlebecken unmittelbar nach Generierung vollständig befüllt; normale Verbrauchsmechanik, Licht/Heizwirkung prüfen.
- [ ] Save/Load: keine zusätzlichen Laternen, kein erneutes Befüllen; alte bereits generierte Karten unverändert.


## Dev29 – AP 7: offene Laufzeitabnahme
- [ ] Alle Klassen bei 50/100/200 %: drei Rüstungsarten Bogen/Bombardier 225/450/900, Schwert 256/512/1024, Axt 277,5/555/1110, Hauptleute 287,5/575/1150, König 300/600/1200 Prozentpunkte vor Fremdmodeffekten. Schalter, Profaned unabhängig, Verletzbarkeit, Armor Integrity und Altspielstände prüfen.
- [ ] Nahkampf und Fernkampf: dreifacher Schaden, keine doppelte Explosion/ExtraDamage, Sonder-Verbs prüfen; Durchdringung, Königsblitz, Aragorn und Königsbuff unverändert.
- [ ] 95 % Nahkampf-Grundwert / 99 % Fernkampf-Grundziel, Bombardier-Streuung, Deckung, Wetter und Ausweichen prüfen.
- [ ] Waffen im Stand, Bewegung und Angriff in allen Richtungen; König unbewaffnet; Anime Combat/Yayo separat testen.
- [ ] Neun Weltkartenmarker bei verschiedenen Zoomstufen, auch Das Schweigen des Eisens; Migration alter Sites ohne Kartenreset.
- [ ] Finale bei 50 % mit Ziel 12 neuen Verteidigern bei funktionierender Generierung, höhere Regler, Obergrenze 100, unbesuchte Alt-Site und begonnene Schlacht; unvollständige Generierung und Warnungen prüfen.
- [ ] Frischen Player.log, Screenshots und ggf. Testspielstand sichern; beide Spielversionen separat prüfen. Keine öffentliche Freigabe vor Abnahme.


## Dev30 – Questgefahr
- [ ] 50–300 %, Altwert 500 % auf 300 %, Standard 100 %; native Punkte bei 220/300/500 % und 1/40 Mio. vergleichen. Andere Überfälle unverändert.
- [ ] Kleine Kolonien, Wellen, Fraktionscap, alte/unbesuchte Festung, Save/Load, 12 Mechs bei 50 % und bis 300 Gegner nur unter Maximalbedingungen; Performance auf Mac M3 separat prüfen.


## Dev31 – Questexklusive Waffe
- [ ] Neue Händler (Karawane, Siedlung, Orbit), zufällige Beute und fremde Questbelohnungen ohne Andúril und Königsstab prüfen.
- [ ] Zufällige Pawn-Ausrüstung, Reliktauswahl, Schmiedeerfolg und Wiederherstellung von Andúril nach Questabschluss prüfen.
- [ ] Altspielstand ohne Königsstab laden; Altspielstand mit ihm nur als Kopie testen (Def ist bewusst entfernt).
