# Aragorn – Army of the Dead | Aktueller Modstand
**v0.39.9-dev31 · RimWorld 1.6 / 1.7 · Deutsch / Englisch**

Diese neutrale Übersicht beschreibt den implementierten Stand, nicht eine Garantie der Spielbarkeit. Die aktuellen Quellen und Definitionen haben bei Abweichungen Vorrang. Spieltests auf Mac M3 stehen aus.

## Kampagne
| Nr. | Mission | Ziele / Freischaltung |
|---|---|---|
| 1 | The Lost Heir | Aragorn aus der Profaned-Festung befreien. 500 Holz zum automatisch angelegten Holzlager neben der Brückenbaustelle am Südufer (oder innerhalb von fünf Feldern), 20.000 Arbeit bei Baugeschwindigkeit 100 % (acht Spielstunden). Wachen überwinden; Aragorn schließt sich an. |
| 2 | The Blade Reforged | Goldene Schmiede der Divine Order. 6 Ritter und 4 Scharfschützen verteidigen einmalig ohne Nachbesetzung. Aragorn bewacht, Schmied arbeitet, sechs aktive Spielstunden, sieben ausgelöste Wellen. Unterbrechung pausiert Arbeit und weitere Wellen. Bei erfolgreicher Übergabe Andúril und Zugang zu den Prüfungen. |
| 3 | The Three Graves of the Oath | Profaned besiegen, drei Sarkophage öffnen, drei Schwertgeister besiegen. |
| 4 | The Shadowed Battlements | Profaned besiegen, drei Sarkophage öffnen, drei Bogenschützen besiegen. |
| 5 | The Fires of the Curse | Profaned besiegen, zwei Sarkophage öffnen, zwei Bombardiere besiegen. |
| 6 | The Axes of the Forsworn | Profaned besiegen, zwei Sarkophage öffnen, zwei Axtgeister besiegen. |
| 7 | The Banners of the Lost | Wachen und drei zusätzliche Wellen besiegen, zwei Sarkophage öffnen, zwei Hauptleute besiegen. |
| 8 | The Final Oath | Leibgarde und drei zusätzliche Wellen besiegen, Sarkophag des Königs öffnen und den König besiegen. |
| 9 | The Silence of Iron | Maschinenfestung nach allen 13 Geistern, feindliche Mechanoiden besiegen, EMP-Sturm freischalten. |

Sarkophage werden aus höchstens drei Feldern Entfernung per Kolonistenaktion geöffnet, nicht zerstört. In den heutigen sechs Klassenprüfungen sind die erwachten Geister sofort verletzbar und alle Kämpfer dürfen helfen; normale Rüstung und Fremdmodeffekte bleiben wirksam. Kein erzwungenes Einzelduell oder zusätzlicher Ritualschutz für erwachte Geister. Aragorn muss zur Verbuchung einer Klassenprüfung lebend auf der Missionskarte sein. Alte Einzelprüfungen und gespeicherte Migrationszustände bleiben unterstützt. Geschlossene Kryptenräume, Fog, individuelle Karten, offene Schmiederuine und Brückenlogik bleiben erhalten.

## Geister und Fähigkeiten
13 Geister: 3 Schwert, 3 Bogen, 2 Bombardiere, 2 Axt, 2 Hauptleute, 1 König. Die bestehenden 13 PawnKind-IDs, Waffen und 39 Originaltexturen bleiben bestehen. Der König ist unbewaffnet; der alte Geisterstab bleibt nur als Legacy-Def und Textur erhalten. Beschwörung mit ausgerüstetem Andúril; 6–13 Spielstunden, 13 Spielstunden Abklingzeit ab Einsatz, Rückruf über geladene Karten. Die Fähigkeitstooltips zeigen Grundwerte und verbleibende Zeit; Berichte zeigen beobachtete Ergebnisse statt garantierter Wirkung.

Andúrils Rundumschlag: Radius 3, 60 Grund-Schnittschaden, 150 % AP, 25 Sekunden Abklingzeit bei Normaltempo. Königliche Blitze: fünf, Zielreichweite 15, Radius 6, konfigurierter Grund-Brandschaden 5–100 (Standard 20), 62,5 s Abklingzeit. EMP: feindliche Mechanoiden, Reichweite 30, Radius 6, Grund-Brandschaden 0–300 (Standard 100), angeforderte 10 s Betäubung, 60 s Abklingzeit. Königlicher Befehl: Faktor 1,5–3 (Standard 2) für die anderen beschworenen Geister, solange der König kampffähig ist. Schadensresistenzen und tatsächliche Betäubungsdauer können abweichen.

## Einstellungen und Bedienung
Vier Bereiche: Kampagne (Questgefahr 0,5–3, Standard 1, Schritt 0,25), Geisterarmee (Dauer, Geisterrüstung an/aus, Klassenfaktor, Profaned-Quest-Rüstung an/aus und eigener Faktor, Königsbuff), Fähigkeiten (EMP- und Blitzschaden), Benachrichtigungen (Angebote und freiwilliger Fortschritt standardmäßig an). Geister: Gesundheitsskalierung 1,0; eigener Rüstungszusatz Bogen/Bombardier 450, Schwert 512, Axt 555, Hauptleute 575, König 600 Prozentpunkte bei Faktor 100 %. Faktor 50–200 %, Schritt 5; Standard an. Separat +500 bis +2000 Prozentpunkte für markierte Profaned (100 % = +1000); aus = kein eigener Zusatzbonus. Keine allgemeine Begrenzung normaler Raids. Entwicklerwerkzeuge nur im Entwicklermodus.

Native Briefe, Kurznachrichten, Entscheidungsdialoge, Zielaktionen und Questbuch; kein eigenes Nachrichtenfenster. Das Questbuch zeigt aktuelle Zielzustände; optionale Meldungen verändern keine Spielmechanik. Der Schmiedebalken verwendet native GUI-Widgets und tatsächlichen Arbeitsfortschritt.

## Abhängigkeiten, Installation, Identität
About.xml deklariert Harmony, The Profaned, The Divine Order und Vanilla Expanded Framework; RimWorld 1.6 / 1.7. Biotech-Genzuweisung ist im Code bedingt; der unbewaffnete König benötigt für seine Fähigkeiten kein Royalty. Keine zusätzliche DLC-Pflicht aus alten Dokumenten ableiten; Test ohne DLCs und mit Fremdmod-Kombinationen steht aus.
Ordner `Aragorn_ArmyOfTheDead`, Package-ID `aragorn.armyofthedead`, Workshop-ID `3841061855`, Titel `ARAGORN – ARMY OF THE DEAD`. Vollständige kompilierte ZIP per GitHub Actions, keine Referenz-DLLs im öffentlichen Paket. Installation und Workshop-Update siehe README. Designregeln siehe DESIGN_LEITFADEN.md; verbleibende Abnahme siehe ABNAHME_DE.md.

## Versionsabhängige Assemblies
Seit dev22 beide Spielversionen in About.xml, separate DLLs per LoadFolders.xml. Technische Kompilierung und neue Laufzeitabnahme unterscheiden. Pflichtmods unverändert; deren Versionskennzeichnungen sind unabhängig.

Dev25: Der König der Toten führt keine Waffe. Die zehn Divine-Order-Wachen verteidigen individuelle Posten um die goldene Schmiede.

Dev26: Divine-Order-Wachen verteidigen die Goldschmiede von außen. Verbliebene natürliche Dächer und Nebelfelder im offenen Bereich werden nach der Generierung korrigiert.

Dev28: Missionskarten erhalten zusätzliche originalgetreue Profaned-Laternen; neu erzeugte Kohlebecken starten voll befüllt und verbrauchen anschließend regulär Brennstoff.


Dev29 (AP 1–6): Klassenrüstung über native Hediff-Stufen (unabhängiger Schalter, 50–200 %); die drei Rüstungsarten erhalten die vorgesehenen Klassenwerte. Normale Geisterangriffe mit Faktor 3, ohne zusätzlichen Durchdringungsfaktor; Nahkampf-Grundwert 95 %, Fernkampf-Grundziel 99 %, keine erzwungene Streuung. Deckung, Wetter, Rauch, Ausweichen und Fremdmod-Effekte bleiben relevant. Waffenanzeige bevorzugt den nativen Renderpfad und unterdrückt doppelte Zeichnung im selben Renderaufruf. Neun individuelle Weltkartenmarker, Migration alter verfolgter Prüfungsorte ohne Kartenreset. Nur die Maschinenfestung erhält vierfache native Bedrohungspunkte und eine Mindestanzahl von 24 × Regler (50 %: Ziel 12 Verteidiger bei funktionierender Generierung; maximal 100). Begonnene Kämpfe bleiben unverändert. Technische Prüfungen ersetzen keine Spielabnahme.


Dev30: Questgefahr 50–300 %, Standard 100 %, Schritt 25 %. Gespeicherte Werte über 300 % werden begrenzt. Native Bedrohungspunkte nur für Aragorn mit Erzähler-Wohlstand bis 1 Mio. und Erzähler-Gefahrenstufe bis 220 % berechnen; Budget = native Punkte × Questgefahr × Missionsfaktor. Gegnerobergrenze: 50 bei 50 %, 100 bei 100 %, 150 bei 200 %, 200 bis 300 bei 300 %; Bonus ab 200 % abhängig vom Wohlstand und Erzähler (100–220 %). Bestehende kampffähige Gegner derselben Fraktion zählen mit. Maschinenfestung behält Faktor 4, Mindestziel 24 × Regler und bei 50 % maximal 12 neue Verteidiger; Budget und Cap bei Site-Erstellung gespeichert. Bestehende Kämpfe werden nicht zurückgesetzt. Normale Überfälle unverändert; Laufzeitprüfung offen.


Dev31: Andúril bleibt eine exklusive Questwaffe. Der alte Königsstab ist vollständig entfernt.
