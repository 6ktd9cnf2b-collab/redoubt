# Verdun · Wege nach Fleury und Bildzeiten

**Die fünf wiederholt langsamen Stellen bleiben in beiden neuen Serien
unter 25 ms.** Über die ganze Fahrt schwanken die Bildzeiten. Neun von
zwölf Läufen bestehen alle Vorgaben.

## Was die Wegsuche wiederholt hat

Ausgangspunkt sind die [fünf wiederholt langen Bildabstände](Verdun.md#wo-sich-die-spitzen-wiederholen)
beim Wechsel des Spielschritts auf Blau. Für die [Spur vor](Wege/Suchen-vorher.csv)
und [nach der Änderung](Wege/Suchen-nachher.csv) liefen getrennte lokale
Messkopien von [Board.Search](../../Core/Board.cs). Pro Aufruf zählt ein
Besuch, sobald der entnommene Eintrag gültig und im Kostenrahmen ist.
Bei mehreren Zielen steht die Anzahl in der Spalte Zielmenge. Weglänge
−1 bedeutet, dass die Suche keinen Weg geliefert hat. Die Zeiten stammen
aus eigenen Durchgängen ohne diese Protokollierung.

Bei der Kontaktprüfung in den Schritten 133 bis 136 sollte der
Zug von (54,38) oder (55,38) nach Fleury (119,54) gelangen. Der
[Umweg](../../Core/MarchTactics.cs) muss auf jedem Feld sicher sein.
Schon das Ziel ist bedroht. Die Suche prüfte dafür jeweils über
15.900 Felder vergeblich. In den Schritten 132 und 137 fehlt dieser
Aufruf. Die Kontaktprüfung beurteilt jetzt das Ziel vor der Suche.
Für ein freies Ziel prüft sie weiter den gesamten Weg.

Bei der Neubeurteilung in Schritt 241 und 481 prüfen
[Stab](../../Core/VerdunPlanner.cs) und [Zugführung](../../Core/Formation.cs)
teilweise dieselben Wege. Der Stab schätzt die Ankunft, die Führung
prüft den Befehl und ordnet die Formation. Der gemeinsame
[Wegspeicher](../../Core/Strategy.cs) spart erneute Suchen bei gleicher
sichtbarer Lage. Gefahrenprüfungen, wechselnde Startfelder, Belegung,
Breschen und Hausausgänge bleiben getrennt. Auch bei einer neuen Suche
spart die [Gruppierung nach Wegkosten](../Erweiterungen.md) Arbeit,
ohne die Entscheidung bei Gleichstand zu ändern.

In Schritt 241 wurde der Weg von (94,5) nach (76,57) mit je 1.058
Besuchen dreimal berechnet, in Schritt 481 der Weg von (95,5) nach
(95,85) mit je 4.237 Besuchen ebenfalls dreimal. Jetzt genügt für diese
drei Anfragen jeweils eine Suche. Die anschließende Bewegung mit ihren
eigenen Hindernissen prüft den Weg separat.

| Schritt Blau | Bild bei wiederkehrender Spitze | Aufrufe vorher → jetzt | Besuche vorher → jetzt | Schritt in ms vorher → jetzt |
| ---: | ---: | ---: | ---: | ---: |
| 132 | | 18 → 11 | 9.104 → 1.724 | 1,65 → 0,47 |
| 133 | 1671 | 25 → 18 | 31.484 → 10.342 | 6,25 → 1,69 |
| 134 | 1686 | 24 → 17 | 28.690 → 7.641 | 5,61 → 1,07 |
| 135 | | 24 → 16 | 27.450 → 3.687 | 5,56 → 0,67 |
| 136 | 1716 | 31 → 22 | 35.169 → 10.855 | 6,80 → 1,80 |
| 137 | | 15 → 12 | 5.591 → 1.820 | 1,09 → 0,47 |
| 240 | | 13 → 11 | 9.026 → 4.943 | 1,61 → 0,79 |
| 241 | 3291 | 36 → 28 | 49.723 → 33.457 | 8,48 → 4,14 |
| 242 | | 13 → 11 | 21.137 → 17.054 | 3,42 → 1,90 |
| 480 | | 12 → 9 | 12.844 → 7.356 | 2,46 → 1,47 |
| 481 | 6891 | 39 → 30 | 57.607 → 36.749 | 9,99 → 4,76 |
| 482 | | 16 → 14 | 13.354 → 12.574 | 2,41 → 1,50 |

## Gleicher Spielverlauf

Die [neuen Schritte](Wege/Schritte.csv) stimmen bei allen 1.002
Prüfsummen und Explosionszahlen mit dem [Vorgänger](Verdun/Schritte.csv)
überein. Nach einem Vorlauf zählt je Schritt der Median aus fünf
Wiederholungen. Für die Schritte 22 bis 501 sinkt auf Blau die Zahl
der Wegsuchen von 7.990 auf 6.279, die mittlere Schrittzeit (Median)
von 1,93 auf 0,97 ms und das Maximum von 9,99 auf 4,76 ms.
Auf Gold sinkt die Zahl von 8.449 auf 6.954, der Median von 1,01
auf 0,71 ms und das Maximum von 5,28 auf 2,82 ms.
Das sind Zeiten des Spielkerns ohne Bildausgabe.

## Vollbild mit Metal

Apple M2 Pro, macOS 27.3, signierter arm64-Export mit Godot 4.8 .NET,
Forward+, 3.456 × 2.168 im Vollbild, adaptive 3D-Auflösung. Gleicher
[Versuchsaufbau](Verdun.md#gleiche-belastung-je-seite) mit 48 Trupps,
Startwert 23061916, 55 Bildern Vorlauf und 15 Fahrten zu je 480
Bildabständen. Pro Lauf gelten 58,8 bis 61,2 FPS und höchstens
72 Abstände von mindestens 25 ms.

Zuerst lief der neue Export sechsmal, dann der gesicherte Vorgänger
einmal pro Seite und anschließend der **unveränderte** neue Export
erneut sechsmal. Pro Sechserreihe war die Reihenfolge Blau, Gold,
Gold, Blau, Blau, Gold. Die Tabelle zählt lange Abstände. Alle 14
neuen Fahrten erfüllen das FPS-Ziel. Das Projektziel für lange
Abstände verfehlen drei der zwölf Fahrten der neuen Fassung.

| Reihe | Blau 1 / 2 / 3 | Gold 1 / 2 / 3 | Summe | FPS | Längster Abstand | Bestanden |
| --- | --- | --- | ---: | --- | ---: | ---: |
| [Archiv](Verdun/Laeufe.csv) | 37 / 31 / 29 | 26 / 34 / 9 | 166 | 59,91–60,00 | 70,86 ms | 6/6 |
| [Erste Serie](Wege/Erste/Laeufe.csv) | 143 / 128 / 26 | 195 / 69 / 12 | 573 | 59,09–59,80 | 180,26 ms | 3/6 |
| [Vorgänger zur Kontrolle](Wege/Kontrolle/Laeufe.csv) | 29 | 9 | 38 | 59,90–59,96 | 44,12 ms | 2/2 |
| [Wiederholung](Wege/Wiederholung/Laeufe.csv) | 6 / 38 / 4 | 39 / 39 / 5 | 131 | 59,99–60,00 | 42,18 ms | 6/6 |

Die [erste Serie](Wege/Erste/Bilder.csv.gz), die [Kontrolle](Wege/Kontrolle/Bilder.csv.gz)
und die [Wiederholung](Wege/Wiederholung/Bilder.csv.gz) stimmen über
alle 101.570 Bilder einschließlich Vorlauf mit dem Archiv bei Kamera,
Spielschritt, Detailstufe, Zahl der Explosionen, Figuren und Effekte überein.
Die adaptive 3D-Auflösung darf wechseln. Die [Bildprüfung](../../Game/QualityCheck.cs)
lief getrennt auf beiden Seiten in Verdun und Serre. Bei Zoom 2, 10 und
Übersicht blieben jeweils 35.292 Prüfpunkte der Bedienoberfläche gegenüber
nativer Auflösung gleich. Der mittlere RGB-Abstand im Prüfraster bei
8/12 lag in Verdun zwischen 1,20 und 2,87, in Serre zwischen 1,06 und
4,44 bei einem Grenzwert von 12. Das prüft Standbilder.

## Welche Spitzen bleiben

**Keiner der 30 Abstände** an den fünf früheren Problemstellen
erreicht 25 ms. Die Zahlen beziehen sich jeweils auf Blau.

| Bild | Erste Serie in ms | Kontrolle in ms | Wiederholung in ms |
| ---: | --- | ---: | --- |
| 1671 | 14,14 / 16,74 / 16,69 | 25,36 | 17,15 / 17,74 / 17,40 |
| 1686 | 11,93 / 16,60 / 16,19 | 17,25 | 17,41 / 17,22 / 18,41 |
| 1716 | 16,65 / 9,58 / 17,66 | 17,02 | 16,71 / 23,34 / 17,98 |
| 3291 | 17,70 / 16,74 / 17,07 | 23,12 | 21,24 / 18,81 / 21,42 |
| 6891 | 16,26 / 16,70 / 15,40 | 17,31 | 22,38 / 16,70 / 22,36 |

In der [ersten Serie](Wege/Erste/Spitzen.csv) waren sieben Positionen
zweimal langsam, keine dreimal. Bei 559 der 573 langen Abstände bleibt
die Detailstufe gleich. 85 Abstände erreichen 50 ms, acht davon sogar
100 ms. Die Kontrollfahrten liegen zeitlich dazwischen und prüfen
nur je einen Lauf pro Seite. Die Ursache der starken Streuung ist offen.
Eine durchgehend schnellere Bildausgabe ist damit nicht belegt.

In der [Wiederholung](Wege/Wiederholung/Spitzen.csv) fallen dagegen
105 von 360 Wechseln der Detailstufe und nur 26 der übrigen 42.840
Abstände auf. Sämtliche 26 mehrfach langsamen Bildpositionen liegen
auf einem Wechsel. In Blau bei Bild 282 wechselt die Stufe von 0 auf 1.
Die Abstände liegen bei 37,19 / 30,34 / 29,27 ms. In den Bildern 281
bis 283 bleiben Spielschritt 40, fünf sichtbare Trupps und 136 Effekte
gleich. Auch im Archiv war Bild 282 zweimal langsam. Die nächste Probe
sollte den ersten Wechsel und dieselbe Position der späteren Fahrten
getrennt messen. Der zeitliche Zusammenhang allein erklärt die Kosten
des Wechsels noch nicht.

## Wiederholen

Für jede Serie die [Befehle der Ausgangsmessung](Verdun.md#vergleichsgrenze-und-wiederholung)
in einem neuen Ordner ausführen. Für die Kontrolle den Vorgänger als
`--app` angeben und `--rounds 1` verwenden. Der Vergleich mit
`--reference docs/Spielreview/Verdun/Mediane.csv` prüft die komplette
Kamerafolge. Die Spalte `Ziel` in `Laeufe.csv` für jeden Lauf lesen.
Für die Zuordnung je Seite und Lauf `Detail` mit dem vorherigen Bild
vergleichen, ab Bild 1 zählen und erst dann nach Bildnummer gruppieren.
Die Aufrufer in den beiden Suchspuren wurden separat im Spielkern
ermittelt. Die Zeitmessung `--verdun-schritte` selbst zählt die
Aufrufe und misst die Dauer ohne die zusätzliche Ausgabe der Felder.
