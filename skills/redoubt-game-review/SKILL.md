---
name: redoubt-game-review
description: "Bewerte Redoubt, das Godot-Taktikspiel für macOS, insgesamt oder in ausgewählten Bereichen. Nutze diesen Skill für Spielkritik, erneute Qualitätsprüfungen und die Priorisierung von Verbesserungen mit Belegen, Aufwand und Erfolgskriterien. Ein gewöhnliches Code-Review eines einzelnen Patches braucht diese Gesamtprüfung nicht."
---

# Redoubt Game Review

Liefere eine Entscheidungshilfe für die nächste Verbesserung. Bleibe beim Review,
solange der Auftrag keine Umsetzung umfasst. Antworte in der Sprache des Auftraggebers.
Alle Projektpfade gelten ab dem Stamm von Redoubt.

## Prüfrahmen

1. Lies `AGENTS.md` und die Zuordnung in `docs/Erweiterungen.md`. Ermittle mit
   `git status -sb` und `git log` den Stand, lokale Abweichungen und letzte Änderungen.
   Prüfe, ob ein früherer Bericht vorliegt. Trenne dessen offene Punkte von neuen Befunden.
2. Wähle anhand von `docs/Spielhandbuch.md` einen konkreten Weg durch das Spiel.
   Verfolge etwa eine erste Zielwahl bis zur sichtbaren Rückmeldung und eine spätere
   Entscheidung mit Kosten im Folgeeinsatz. Halte fest, was der Spieler vor und nach
   dem Befehl wissen kann. Prüfe mindestens eine alternative Erklärung für Probleme.
3. Decke bei einem Gesamtreview alle acht Bereiche ab. Bei einem Teilauftrag beschränke
   dich auf die betroffenen Bereiche und ihre Wechselwirkungen.

| Bereich | Leitfrage und geeignete Gegenprobe |
| --- | --- |
| Spielspaß | Wann lohnt sich ein Planwechsel oder ein neuer Versuch? Trenne bewusstes Warten, fehlende Möglichkeiten und Stillstand. Nur freiwillige Rückmeldungen gemäß `docs/Spieltest.md` belegen Erleben. Keine Aufzeichnung ohne Einwilligung. |
| Taktische Tiefe | Tausche bei gleichem Startwert einen Plan aus. Vergleiche Zeit, Verluste und Folgekosten getrennt, etwa in `docs/Angriff/Vielfalt.md` und mit `Checks/vielfalt.py`. Unterscheide Übung und Kampagne. |
| Historische Authentizität | Verfolge ein konkretes Detail vom Ortsdossier unter `docs/` über die Fundstelle bis zu Karte, Truppen oder Regel. Unterscheide Beleg, Rekonstruktion und bewusste Abweichung. Markiere extern ungeprüfte Angaben. |
| KI-Qualität | Trenne Gegner, Autonomie eigener Trupps und lokale Trainingskandidaten. Zerlege Siegquoten nach Karte, Modus, Regeln, Seite und Stufe. Prüfe den Vergleichsgegner, Remis, Fallzahlen und reservierte Startwerte anhand von `docs/KI-Balance.md` und `docs/KI-Training.md`. |
| Grafik und Atmosphäre | Betrachte dieselbe Lage in Nahsicht, Spielzoom und Übersicht. Bleiben Seite, Auftrag und Gefahr bei Effekten erkennbar? Trenne Standbild, Bewegung und hörbaren Ton. Verwende etwa Bildpaare aus `docs/Abnahme.md`. |
| Bedienbarkeit | Vergleiche Einstieg, Handbuch und tatsächliche Eingabe. Werden Empfänger, Ablehnung, Korrektur und Wirkung auch in Pause und bei gemischter Auswahl klar? Prüfe die passende Godot-Bedienprobe und die Regeln in `Checks/`. |
| Performance | Vergleiche bei gleicher Hardware, Szene, Truppzahl, Kamera und Auflösung Bildzeiten, Ausreißer und Spielschritte mit den jeweiligen Zielen aus `docs/Abnahme.md`. Trenne adaptiv und nativ, kurze und lange Läufe sowie Simulation und Metal-Ausgabe. |
| Codequalität | Verfolge einen Befehl über `BattleView`, `Session` und den Godot-freien Kern bis zur Ausführung. Prüfe Ablehnung, Auswahlwechsel und beide Seiten. Beziehe bei Zustandsänderungen Spielstand und Duellprotokoll ein. |

## Belege erheben

- Prüfe lokal auf macOS arm64. Nutze für den breiten Einstieg `./pruefen.sh`
  und für gezielte Tests die in `Checks/Program.cs` unterstützten Argumente,
  etwa `dotnet Checks/bin/Release/net10.0/Checks.dll --befehlsfolgen` nach dem Build.
  Wähle ergänzend die passenden Prüfungen aus dem Abschnitt „Prüfen auf macOS“.
  Achte auf den Stand des Exports. Ein fensterloser Pakettest belegt keine Bildqualität.
- Bei Fragen zur Somme-KI prüft `--balance` die aktuelle Planung gegen sich selbst,
  `--eroeffnungen` gegen die klassische KI. Ergänze für Zusatzregeln bei beiden
  Simulationen `--alle-varianten`. Bei der Auswertung braucht nur `Checks/balance.py`
  dieses Argument. `Checks/eroeffnungen.py` erwartet alle vier Regelsätze.
  Unterscheide verfehlte Ziele (Status 1) von ungültigen Daten (Status 2).
- Nutze für neue Messungen ein eigenes Ausgabeverzeichnis. Halte Startwerte,
  Version, Befehle und Stichprobe fest. Wiederhole entscheidende Vergleiche mit
  identischen Eingaben. Prüfe Fehlermeldungen und unvollständige Läufe auch bei Exitcode 0.
  Beurteile Leistungsgewinne nur bei gleicher Spielwirkung und vergleichbarer Bildqualität.
- Unterscheide selbst ausgeführte Prüfungen, ältere Messreihen mit Stand,
  Codebefunde und Hypothesen. Benenne bei Lücken die nächste aussagekräftige Probe.
  Übertrage Ergebnisse weder auf andere Schauplätze noch auf menschliche Gegner.

## Bericht

Beginne mit der wichtigsten Empfehlung und ihrer Wirkung im Spiel. Führe für jeden
geprüften Bereich Urteil, konkreten Beleg mit Fundstelle und Grenze der Aussage an.
Verwende **erfüllt** für erreichte Kriterien, **teilweise** für gemischte Ergebnisse,
**verfehlt** für nachweislich verletzte Kriterien und **offen** für fehlende Evidenz.
Gib den jeweiligen Maßstab an. Vermeide eine Gesamtnote über ungleiche Belege.

Sortiere Maßnahmen zuerst nach blockierten Spielabläufen oder Datenverlust,
dann nach Nutzen für Spieler, Belegsicherheit und Aufwand. Gib pro Maßnahme
Priorität, betroffene Situation, kleinsten nächsten Schritt, grobe Aufwandsschätzung
und überprüfbares Erfolgskriterium samt Gegenprobe an. Kennzeichne neue Zielwerte
als Vorschlag. Bei unklarer Ursache priorisiere die Prüfung vor dem Umbau.
Schließe mit einem kurzen Prüfprotokoll, offenen Fragen und bei Wiederholung
mit den nachweisbaren Änderungen zur letzten vergleichbaren Prüfung.
