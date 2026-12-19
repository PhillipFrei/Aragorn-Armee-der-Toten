# Aktueller Testplan – v0.39.9-dev31

Der vollständige verbindliche [Abnahmeplan für alle fünf Designpakete](Aragorn_ArmyOfTheDead/Design/ABNAHME_DE.md) wird mit der installierbaren Mod ausgeliefert. Der alte v0.1-Testplan ist historisch und bleibt in der Git-History erhalten.

GitHub Actions: vorhandene statische Validatoren und Klassen-/Save-Migrations-Harness, Dokumentationsprüfung, Kompilierung und ZIP-Integrität. Laufzeittests in einer Spielstandkopie auf Mac M3 und RimWorld 1.6 / 1.7 separat durchführen. Keine automatisierte Prüfung als Ingame-Abnahme ausgeben.


Dev23-Zusatzabnahme: siehe Aragorn_ArmyOfTheDead/Design/ABNAHME_DE.md. Automatisierte Harness-Tests sind keine Ingame-Prüfung.

Dev27: Brückenlager auf neuen und alten Rettungskarten, normale Transportjobs, unterbrochene Bauarbeit und migrierter Altfortschritt im Spiel prüfen.

Dev28: alle neun individuellen Beleuchtungspläne, native Brennstoffkapazität, Schutz von Laufwegen und Zonen, Save/Load, tatsächliche Beleuchtung im Spiel prüfen.


Dev29: AP 1–6 gemäß Abnahmeplan prüfen (Rüstung, Schaden, Genauigkeit, Waffenanzeige, Weltkartenmarker, Festungsbedrohung). Paketprüfung für beide Frameworks, neun WorldSites-Texturen, ZIP-CRC und unveränderte Mod-Identität. Ingame-Abnahme bleibt offen.


Dev30: QuestThreatPolicy-Harness und native Input-Limiter, dynamische Cap-Grenzen, Altspielstände und beide Spielversionen prüfen.


## Dev31
- [ ] Native Händler/Waffen- und Beutegenerierung, andere Questbelohnungen und Relikte: kein Andúril oder Königsstab. Schmiede und Wiederherstellung nach Questabschluss unverändert. Altspielstände mit Stab nur als Sicherungskopie testen.
