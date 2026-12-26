# Verdun · Sechs Dauerläufe vom 27. Dezember 2026

**Alle sechs Läufe bestehen.** Eine Häufung langer Bildabstände am Ende
wie in der [früheren Messung](../Spielreview.md#bildzeiten-und-befehlsweg)
zeigte sich über beide Seiten und alle Wiederholungen hinweg diesmal
nicht. Fünf Bildpositionen auf Blau fallen in jeder Wiederholung auf.
Hier lohnt eine genauere Prüfung der Wegsuche.

## Gleiche Belastung je Seite

Signierter arm64-Export auf einem Apple M2 Pro, macOS 27.3, Godot 4.8 .NET,
Metal und Forward+ bei 3.456 × 2.168 im Vollbild mit adaptiver Auflösung.
Startwert 23061916, 48 Bodentrupps, beide dritten Züge nach Fleury und
nach 18 Schritten beidseitiges Trommelfeuer. Je Prozess folgen auf 55
Bilder Vorlauf 15 Fahrten zu je 480 Bildabständen. Das Ziel je Lauf sind
58,8 bis 61,2 FPS und höchstens 72 von 7.200 Abständen ab 25 ms.

Die Tabelle zeigt die [Läufe](Verdun/Laeufe.csv) in Startreihenfolge.
Die drei mittleren Spalten zählen lange Abstände je 2.400 Bilder.
Bei Gold 2 musste das Fenster wieder in den Vordergrund. Das gemessene
Intervall umfasst 120,008 s, der längste Abstand im Vorlauf 60,38 ms.
Der zusätzliche Zeitbedarf lag außerhalb dieser beiden Abschnitte.

| Seite und Lauf | FPS | 1–5 | 6–10 | 11–15 | Summe | P99 in ms | Maximum in ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Blau 1 | 59,96 | 22 | 9 | 6 | 37 | 23,41 | 43,58 |
| Gold 1 | 59,91 | 12 | 5 | 9 | 26 | 21,11 | 70,86 |
| Gold 2 | 60,00 | 7 | 13 | 14 | 34 | 23,38 | 42,37 |
| Blau 2 | 60,00 | 9 | 8 | 14 | 31 | 22,61 | 36,76 |
| Blau 3 | 59,99 | 13 | 10 | 6 | 29 | 22,17 | 36,68 |
| Gold 3 | 60,00 | 8 | 1 | 0 | 9 | 19,61 | 32,55 |
| Zusammen | | **71** | **46** | **49** | **166** | | |

Die [einzelnen Fahrten](Verdun/Abschnitte.csv) zeigen Streuung. Fahrt 15
hat mit 23 langen Abständen die höchste Summe, davon neun in Gold 1 und
keinen in Gold 3. Bei Gold lag Bild 2787 einmal bei 70,86 ms, dann bei
16,64 und 16,61 ms. Die [Mediane](Verdun/Mediane.csv) allein zeigen
solche Unterschiede nicht.

## Wo sich die Spitzen wiederholen

Für jede Seite stimmen Spielschritt, Zoom, Drehung, Detailstufe und
Explosionszahl in den drei [Bildfolgen](Verdun/Bilder.csv.gz) überein.
Von 145 [auffälligen Positionen](Verdun/Spitzen.csv) waren 129 einmal,
elf zweimal und fünf dreimal langsam. Die fünf wiederholbaren Fälle
liegen jeweils im ersten Bild eines neuen Simulationsschritts.
Die 3D-Auflösung beträgt dort in allen Läufen 2.304 × 1.306 Pixel.

| Bild Blau | Schritt | Detail | Explosionen | Abstände in ms | Wegsuchen | Wegsuche in ms | Schritt in ms |
| ---: | ---: | ---: | ---: | --- | ---: | ---: | ---: |
| 1671 | 133 | 0 | 3 | 25,89 / 26,15 / 26,94 | 25 | 5,98 | 6,25 |
| 1686 | 134 | 0 | 3 | 30,60 / 27,30 / 27,55 | 24 | 5,32 | 5,61 |
| 1716 | 136 | 0 | 1 | 28,27 / 29,62 / 28,88 | 31 | 6,50 | 6,80 |
| 3291 | 241 | 2 | 0 | 30,71 / 29,97 / 29,16 | 36 | 8,11 | 8,48 |
| 6891 | 481 | 0 | 0 | 28,71 / 36,76 / 35,53 | 39 | 9,56 | 9,99 |

Über alle drei Läufe auf Blau überschritten 21 von 1.440 ersten Bildern
eines Schritts die Grenze (1,46 %). Bei den übrigen Bildern waren es
76 von 20.160 (0,38 %). Bei Gold lagen die Anteile nahe beieinander
(5 von 1.440 bzw. 0,35 % und 64 von 20.160 bzw. 0,32 %).

Die letzten drei Spalten stammen aus [separaten Messungen im Spielkern](Verdun/Schritte.csv).
Nach einem Vorlauf zählt der Median aus fünf Wiederholungen. Die fünf
Stellen gehören auf Blau zu den sechs längsten Schritten. Der Median
über die Schritte 22 bis 501 beträgt 1,93 ms. Bei Schritt 481 braucht
Gold für 32 Wegsuchen 4,37 ms. Im Vollbild meldet der Renderer bei
Blau in diesem Bild 13,54 bis 13,93 ms GPU-Zeit. Die Zeitwerte aus
verschiedenen Läufen lassen sich nicht zu einem Bildabstand addieren.
Als Nächstes lohnt ein Vergleich der Suchziele und besuchten Felder
in [Board.Search](../../Core/Board.cs). Die Messung belegt keinen
einzelnen Verursacher. Die Grafikeinstellungen bleiben unverändert.

## Vergleichsgrenze und Wiederholung

Gegenüber dem [Archiv vom 25. Dezember](../Nahsicht/Mediane.csv)
stimmen Takt, Kamera und Detailstufe überein. Bei 4.740 der 14.400
Bildpositionen beider Seiten weicht die Explosionszahl ab. Der direkte
Vergleich mit `--reference` bricht daher korrekt bei Blau, Bild 921,
Schritt 83 ab (21 gegenüber 23 Explosionen). Wir leiten aus diesen
beiden Reihen keine Beschleunigung oder Verlangsamung ab.

Eine Gegenprobe mit dem Spielkern des Archiv-Commits `5a4ff6e` liefert
die dortigen Explosionszahlen. Bereits mit dem Stand vor dieser Änderung
(`58667fe`) ergeben sich die aktuellen Zahlen. Zwischen diesem Stand
und dem neuen stimmen alle 1.002 Prüfsummen beider Seiten überein.
Der neue Spielkerntest reproduziert auch die Explosionszahlen aller
43.530 protokollierten Bilder einschließlich Vorlauf.

Nach dem [lokalen Export](../Erweiterungen.md#prüfen-auf-macos) im
Projektstamm ausführen. Die letzte Zeile prüft die aktuelle Bildfolge
gegen die hier abgelegte Reihe.

```sh
set -e
dotnet build -c Release Checks
ziel=$(mktemp -d build/verdun.XXXXXX)
DOTNET_TieredCompilation=0 dotnet Checks/bin/Release/net10.0/Checks.dll --verdun-schritte > "$ziel/Schritte.csv"
python3 -B Checks/verdun_frames.py --logs "$ziel" messen lang --scenes lang --rounds 1 2 3 --alternate
python3 -B Checks/verdun_frames.py --logs "$ziel" auswerten lang --figures --damage --dest "$ziel" --reference docs/Spielreview/Verdun/Mediane.csv
```
