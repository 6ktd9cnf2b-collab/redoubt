# Beaumont-Hamel · Gegenwehr bei ungünstiger Eröffnung

Auf Normal gewinnt die schwächere Seite in jeder der vier festen
Paarungen mindestens **70 von 300** Partien. Im [vorigen Vergleich](Nachpruefung.md#vier-paarungen-auf-normal)
blieb Blau einmal ohne Sieg. Die neue Auswahl betrifft ausschließlich
das HQ-Gefecht mit MG-Sektoren und schwachem Wetter.

## Standort und erster Zug

Bei 64 gleichen Trainingsstarts ab 2500000 spielt Gold mit zwölf
Infanterietrupps und Kasernenfokus B. Die [Stichprobe](Gegenwehr/Auswahl.csv)
zeigt die Siege von Blau. Der Fokus ordnet die zulässigen Bauplätze.

| Erster Zug von Blau | Fokus A | Fokus HQ |
| --- | ---: | ---: |
| Sechs Flammenwerfertrupps | 0 | 16 |
| Zwölf Infanterietrupps | 0 | 57 |

Ein Wechsel des ersten Zuges allein reicht bei A nicht aus. Am HQ
bringt er 41 zusätzliche Siege. Die beiden Einflüsse hängen zusammen.
Die [neue Auswahl](../../Core/Opening.cs) nutzt bei Blau den Fokus HQ.
Bei Los 0–79 bestellt Blau acht Infanterie- und vier Scharfschützentrupps,
sonst sechs Flammenwerfertrupps. Gold baut in Richtung B. Bei Los 0–49
bestellt es zwölf Infanterietrupps, sonst acht und vier Scharfschützentrupps.
Die beiden Lose behalten ihre eigenen festen Positionen im Zufallsstrom.

## Was der erste Kontakt ändert

Beim gemischten Gold-Zug erhält B in der ersten Minute 60 zusätzliche
Punkte, sobald die eigene [Lagebeurteilung](../../Core/BattlePlanner.cs)
einen sichtbaren, einsatzbereiten Gegner mit Einnahmefähigkeit im
Radius von sechs Feldern um B enthält. Die Erhöhung gilt nur bei dieser
Planung, einmal unabhängig von der Anzahl der Gegner. Der
[Test](../../Checks/OpeningChecks.cs) entfernt den Kontakt, verschiebt
ihn über die Grenze, ersetzt ihn durch einen Sanitäter und prüft das
Ende der ersten Minute. Der Zuschlag greift auf `BattleView.Contacts` zu.
Klassische KI, eigene Truppautonomie und die Beobachter der
[Feldplanung](../../Core/FieldPlanner.cs) behalten ihre Regeln.

Bei 160 Validierungsstarts ab 2620016 gewinnt Gold gegen Leicht mit
dieser Reaktion 154 statt 152 Partien. Gegen Schwer bleibt es bei acht
Siegen. Auf Blau würde dieselbe Reaktion des gemischten Zuges die Siege
gegen Leicht von 131 auf 115 und gegen die klassische KI von 157 auf
150 verringern. Die kleine Differenz auf Gold allein belegt keine
allgemeine Verbesserung der Spielstärke. Entscheidend für die Auswahl
waren die vier Paarungen und die übrigen Mindestquoten.

Die Auswahl umfasst 20.584 Trainingspartien und 7.320 Validierungspartien.
Jede Zeile in der [Auswahldatei](Gegenwehr/Auswahl.csv) nennt den ersten
Startwert. Im Training laufen die Reste 0 bis 15 modulo 20, bei der
Validierung 16 und 17. Die erste Ziffer steht für Leicht (0), Normal (1)
oder Schwer (2). `v` bezeichnet die reguläre Planung des Ausgangsstands,
`-` die klassische KI. `H` bedeutet HQ. Die Zahl nach dem Unterstrich
zählt Infanterietrupps, `s` ergänzt Scharfschützen und `f` Flammenwerfer.
`+60` bedeutet den beschriebenen Kontaktzuschlag von 60 Punkten.
Bei `180/H_8s4/H_0f6` trennt die Losgrenze 80 die beiden Pläne auf
Normal. Die gewählte Kombination erreicht ab 2640016 bei freier
Auslosung 98 zu 102 Siege. Die schwächere Seite gewinnt bei den
einzelnen Paarungen 84, 87, 54 und 50 von jeweils 200 Partien.

## Vier getrennte Prüfungen

Die [reservierten Reihen](Gegenwehr/Getrennt.csv) nutzen je Paarung
einen eigenen Startblock. Je Block gelten für i von 0 bis 299 die Werte
`Start + 20 × (i div 2) + (i mod 2)`. Damit bleiben die Reste 18 und 19
auf die Prüfung beschränkt. Eine Wiederholung lieferte dieselbe Datei.
Der Vorschlag aus dem letzten Review verlangt je Seite mindestens 30
Siege. Es gab in diesen 1.200 Partien kein Remis.

| Blau | Gold | Start | Siege Blau | Siege Gold |
| --- | --- | ---: | ---: | ---: |
| 8 + 4 Scharfschützen | 12 Infanterie | 2900018 | 159 | 141 |
| 8 + 4 Scharfschützen | 8 + 4 Scharfschützen | 2910018 | 173 | 127 |
| 6 Flammenwerfer | 12 Infanterie | 2920018 | 73 | 227 |
| 6 Flammenwerfer | 8 + 4 Scharfschützen | 2930018 | 70 | 230 |

Als Gegenprobe spielen [alle vier Paarungen](Gegenwehr/Gemeinsam.csv)
auch auf denselben 300 Starts ab 3000018. Hier gewinnt Blau in der
Reihenfolge der Tabelle 163, 166, 77 und 69 Partien. Die Unterschiede
bleiben auch bei gleichen Startwerten bestehen. Für alle 300 tatsächlich
ausgelosten Kombinationen stimmen Sieger und Endschritt mit der
[regulären Serie](Gegenwehr/Balance-3000018.csv) überein.

## Freie Auslosung und Vergleichsgegner

Die Tabelle verwendet die 300 Starts ab 3000018. Bei gleichen Stufen
spielen beide Seiten dieselben 300 Partien. In den übrigen Zeilen spielt
die zuerst genannte Stufe je 300 Partien auf jeder Seite. Die
[klassische Gegenprobe](Gegenwehr/Referenz-3000018.csv) nutzt dieselbe
Stufe auf beiden Seiten. Die 3.900 Partien wurden bytegleich wiederholt.

| Vergleich | Siege als Blau | Siege als Gold | Remis | Ziel |
| --- | ---: | ---: | ---: | --- |
| Leicht gegen Leicht | 143 | 157 | 0 | je 40–60 % |
| Normal gegen Normal | 147 | 153 | 0 | je 40–60 % |
| Schwer gegen Schwer | 158 | 142 | 0 | je 40–60 % |
| Normal gegen Leicht | 232 | 283 | 1 | je ≥ 60 %, zusammen ≥ 70 % |
| Schwer gegen Normal | 290 | 241 | 0 | zusammen ≥ 70 % |
| Leicht gegen klassisch | 300 | 299 | 0 | je ≥ 90 % |
| Normal gegen klassisch | 299 | 300 | 0 | je ≥ 90 % |
| Schwer gegen klassisch | 288 | 300 | 0 | je ≥ 90 % |

Der Vergleich auf den früheren Startwerten trennt den Planwechsel vom
Wechsel der Stichprobe. [Ab 1700018](Gegenwehr/Balance-1700018.csv)
fällt Normal gegen Leicht bei Blau von 289 auf 230 Siege und bei Gold
von 288 auf 279. Normal gegen Normal endet mit 139 zu 161 Siegen.
[Gegen die klassische KI ab 1000018](Gegenwehr/Referenz-1000018.csv)
gewinnt Normal 198 und 200 von je 200 Partien. Die ergänzten
[Archivserien](../KI-Balance.md#eröffnungen-mit-mg-sektoren) bestehen
[48 von 48 Seitenvergleichen und 32 von 32 Stufenvergleichen](Gegenwehr/Stufen.csv)
sowie [96 von 96 Vergleichen mit der klassischen KI](Gegenwehr/Klassisch.csv).
Neu berechnet sind hier die 1.500
direkten und 400 klassischen Partien mit Beteiligung von Normal im
betroffenen Regelsatz. Die übrigen Zeilen stammen aus dem Archiv.

## Nachprüfen

Für die isolierte Gegenprobe [Gegenplaene.cs](Beaumont/Gegenplaene.cs)
in einer eigenen Kopie von `Core` mit `Core.csproj`, allen Quelldateien
und dem Unterordner `Network` kompilieren. Nur diese Kopie setzt die
gezogenen Pläne für die Prüfung fest.

```sh
dotnet build Core.csproj -c Release -p:OutputType=Exe
dotnet bin/Release/net10.0/Core.dll 2900018 --getrennt > Getrennt.csv
dotnet bin/Release/net10.0/Core.dll 3000018 > Gemeinsam.csv
```

Zur vollständigen Wiederholung mit [OpeningSeries](../../Checks/OpeningSeries.cs)
`--balance 3000018 300 --alle-varianten` und
`--eroeffnungen 3000018 300 --alle-varianten` ausführen. Für den
Vergleich die Zeilen mit `map=0`, `trenches=False`, `variant=2` wählen.
Die Messung hier rief für diese Teilmenge die beiden Serienfunktionen
in einer lokalen Prüfkopie direkt auf. Für die früheren Startwerte
gelten die Befehle in [KI-Balance](../KI-Balance.md).
