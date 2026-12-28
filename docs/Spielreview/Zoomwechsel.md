# Verdun · Detailwechsel beim Zoomen

Die [auffällige Stelle der vierten Prüfung](ViertePruefung.md#was-bei-bild-282-zeit-kostet)
liegt beim Übergang von der Übersicht zur mittleren Detailstufe.
In Verdun wechseln die Fußtrupps und die Geländeteile nun in
[vier Gruppen](../Erweiterungen.md#bildzeiten-vergleichen).
Von 850 Geländepaketen der normalen Größenklasse wechseln 216 im
ersten Schritt. Die Verteilung hängt nur von Kameragröße und Gruppe
ab. Ein plötzlicher Sprung auf Zoom 2 oder 10 zeigt die ursprünglichen
Modelle ohne Wartezeit.

## Fensterlose Messung am 28. Dezember 2026

Apple M2 Pro, macOS arm64, Godot 4.8 .NET, Metal Forward+,
3.456 × 2.168 mit adaptiver Auflösung. Der Vergleich verwendet
die signierte fensterlose Metal-Testvorlage. Die Vollbildabnahme
ist eine getrennte Messung. Je Stand und Seite gab es einen
Prozess mit 55 Bildern Vorlauf und 15 Fahrten zu je 480 Bildern.
Startwert 23061916, 48 Trupps, Graben C unter Beschuss. Die beiden
Stände stimmen je Seite in Spielschritt, Zoom, Drehung, Grundstufe
und Zahl der Explosionen für alle 7.255 Bilder überein.

Die [Messwerte je Fahrt](Zoomwechsel.csv) enthalten die längsten
Bildabstände in acht Zeitfenstern. Jedes Fenster reicht vom ersten
bis zum letzten Gruppenwechsel einer Größenklasse. Die Grenzen
gelten auch für die Ausgangsversion. Dadurch zählt eine verschobene
Spitze weiterhin mit. Die Spalte „Spitze“ gibt den Median der 120
Maxima in Millisekunden an. Für die Stelle um Bild 282 steht daneben
der Median der 15 Maxima aus Bild 282 bis 285. FPS, GPU-Zeit und die
Zahl langer Abstände beziehen sich auf alle 7.200 Bilder je Lauf.

| Stand | Seite | Spitze | 282–285 | FPS | GPU in ms | Ab 25 ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Vorher | Blau | 21,41 | 22,58 | 52,38 | 13,39 | 595 |
| Vier Gruppen | Blau | 19,93 | 19,49 | 45,01 | 16,39 | 1.528 |
| Vorher | Gold | 21,33 | 22,24 | 42,89 | 17,76 | 1.805 |
| Vier Gruppen | Gold | 19,98 | 19,56 | 47,30 | 15,31 | 1.132 |

Die typische Spitze beim Umschalten fällt auf beiden Seiten kleiner
aus. Die langen Abstände ab 25 ms nehmen auf Blau zu und auf Gold ab.
Auch die mittlere GPU-Zeit schwankt stark. Aus dieser Stichprobe
lässt sich keine generelle Steigerung der Bildrate ableiten.
Das Auswertungsprogramm meldet für alle vier fensterlosen Langläufe
ein verfehltes Ziel. Es prüft 58,8 bis 61,2 FPS und höchstens 72
lange Abstände in 7.200 Bildern.

## Zwei kurze Vollbildfahrten

Der signierte macOS-Export lief zusätzlich im Vollbild mit 3.456 × 2.168
Pixeln und derselben Ausgangslage. Mit `--scenes fahrt --rounds 1` fährt
die Kamera pro Seite eine Runde. Beide Läufe erfüllen die Kurzvorgabe
von 58,8 bis 61,2 FPS und höchstens vier langen Abständen in 480 Bildern.
Daraus lässt sich keine Aussage über 15 Runden im Vollbild ableiten.

| Seite | FPS | 95. Perzentil in ms | 99. Perzentil in ms | Ab 25 ms |
| --- | ---: | ---: | ---: | ---: |
| Blau | 59,99 | 18,90 | 23,52 | 3 |
| Gold | 60,04 | 17,60 | 24,75 | 4 |

## Welche Arbeit sich verteilt

Vier separate Kurzfahrten auf Blau liefen mit `--detailprobe`.
Für die Bilder 282–285 zählt die Spalte „Modellwechsel“ nur das
Umschalten von Figuren und Geländeteilen. „Hauptthread“ erfasst
die gesamte Rechenzeit dieses Threads. Alle Zeiten sind Maxima
je Spalte in Millisekunden. Sie können in verschiedene Bilder fallen.

| Reihenfolge | Gewechselte Trupps je Bild | Modellwechsel | Hauptthread | Bildabstand |
| --- | --- | ---: | ---: | ---: |
| Vorher 1 | 27, 0, 0, 0 | 1,002 | 10,339 | 22,541 |
| Vier Gruppen 1 | 6, 8, 7, 6 | 0,525 | 12,359 | 24,371 |
| Vier Gruppen 2 | 6, 8, 7, 6 | 0,543 | 8,061 | 19,793 |
| Vorher 2 | 27, 0, 0, 0 | 0,898 | 9,397 | 22,978 |

Die eigentlichen Modellwechsel kosten in der Spitze weniger CPU-Zeit.
Der ganze Hauptthread hat im ersten neuen Lauf seine längste Zeit
bei Bild 284. Auch außerhalb der Modellwechsel bleibt dort Arbeit.

## Nachprüfen

Die [Messanleitung](../Erweiterungen.md#bildzeiten-vergleichen)
beschreibt die signierten Testkopien. Für die beiden Stände
`basis` und `neu` jeweils `Checks/verdun_frames.py` mit
`messen <Stand> --app <Testkopie> --offscreen --scenes lang --rounds 1`
ausführen. Für die Diagnose den Aufruf aus der Messanleitung auf Blau
mit der fensterlosen Vorlage ohne `--dauerlauf` und ohne
`--feste-figuren` wiederholen.
Der Vergleich von `--verdun-schritte` mit der
[aufgezeichneten Partie](Fahrten/Schritte.csv) ergibt bei allen
1.002 Schritten identische Prüfsummen, Explosions- und Wegsuchzahlen.
