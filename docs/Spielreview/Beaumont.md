# Beaumont-Hamel · Eröffnung und Reihenfolge

**Der Seitenwechsel verändert die Siegquote von Normal gegen Leicht
mit MG-Sektoren und schwachem Wetter jetzt um 4,3 Prozentpunkte.**
Blau gewinnt 280 und Gold 293 von je 300 neuen Partien. Eine zweite,
getrennte Prüfung untersucht die Planung auf Schwer ohne Wetter.
Beide Reihen betreffen das HQ-Gefecht mit Computergegnern.

## Erster Kauf und erstes Ziel

In der [Auswahl](Beaumont/Auswahl.csv) traten die Pläne auf identischen
Starts ab 2200000 gegen bestimmte Eröffnungen an. Blau auf Leicht
baut in Richtung B, bestellt sechs Flammenwerfertrupps und bevorzugt B
für die ersten 40 Sekunden. Auf Normal wählt Blau zwischen sechs
Flammenwerfertrupps in Richtung A und zwölf Infanterietrupps am HQ.
Die Tabelle zählt Gold-Siege in je 48 Trainingspartien.

| Kaserne Gold | Infanterie / Flammenwerfer | Zusatzgewicht | Blau Leicht | Blau Normal mit A | Blau Normal am HQ |
| --- | ---: | --- | ---: | ---: | ---: |
| A | 4 / 2 | keines | 14 | 21 | 0 |
| A | 2 / 4 | keines | 41 | 44 | 0 |
| A | 0 / 6 | keines | 48 | 46 | 0 |
| A | 4 / 2 | A | 2 | 44 | 1 |
| A | 4 / 2 | B | 0 | 21 | 0 |
| A | 12 / 0 | keines | 14 | 47 | 2 |
| B | 12 / 0 | keines | 46 | 48 | 4 |

Die ersten drei Zeilen ändern nur den ersten Zug. Die vierte und
fünfte ändern gegenüber der ersten nur die Zielpriorität. Eine stärkere
Bindung an B schadet gegen Leicht. Der Standort der Kaserne hat einen
eigenen Effekt, wie die letzten beiden Zeilen zeigen. Ein Plan, der
gegen eine Eröffnung zuverlässig gewinnt, kann gegen die andere
fast immer verlieren.

Nur [Gold auf Normal](../../Core/Opening.cs) ändert sich. Bei einem
Los von 0 bis 29 baut Gold am HQ und bestellt sechs Flammenwerfertrupps,
sonst in Richtung B mit zwölf Infanterietrupps. Der sofortige Vorstoß
entfällt. Die sichtbare Lage bestimmt weiter die Zielwahl. Der Gegner
erhält weder das Los der anderen Seite noch zusätzliche Sicht.
Die [Prüfung](../../Checks/OpeningChecks.cs) deckt beide Grenzen ab.

Die Auswahl umfasst 10.320 Trainingspartien mit Rest 0 bis 15 modulo
20 und 14.080 Validierungspartien mit Rest 16 oder 17. Ab 2330016
gewann Gold jeweils von 480 Partien 463 gegen
Leicht, 262 gegen Normal, 22 gegen Schwer und 437 gegen die klassische
KI auf Normal. Besonders die letzte Quote liegt mit 91,0 % nahe der
bisherigen Grenze. In der Auswahldatei steht die erste Ziffer für
Leicht (0), Normal (1) oder Schwer (2). Danach bezeichnen `v` die
bisherige Planung und `-` die klassische KI. `A`, `B` und `H` stehen
für den Kasernenfokus, ein vorangestelltes `R` für sofortigen Angriff.
`4f2` steht für vier Infanterie- und zwei Flammenwerfertrupps,
`_B_60` für 60 zusätzlich gewichtete Punkte auf B während 40 Sekunden.
`130/H_0f6/B_12` ist die gewählte Aufteilung auf Normal.

## Kontrolle mit reservierten Starts

Die [direkte Serie](Beaumont/Balance-2400018.csv) spielt alle sieben
Paarungen, die [klassische Gegenprobe](Beaumont/Referenz-2400018.csv)
alle sechs Kombinationen von Seite und Stufe. Die 300 Starts folgen
dem Schema `2400018 + 20 × (i div 2) + (i mod 2)` für i von 0 bis 299.

| Vergleich | Siege Blau | Siege Gold | Remis | Maßstab |
| --- | ---: | ---: | ---: | --- |
| Leicht gegen Leicht | 129 | 171 | 0 | Beide 40–60 % |
| Normal gegen Normal | 133 | 166 | 1 | Beide 40–60 % |
| Schwer gegen Schwer | 161 | 139 | 0 | Beide 40–60 % |
| Normal gegen Leicht | 280 | 293 | 0 | Je Seite mindestens 60 %, zusammen 573/600 |
| Schwer gegen Normal | 284 | 253 | 0 | Zusammen 537/600, Ziel mindestens 70 % |
| Leicht gegen klassisch | 299 | 299 | 0 | Je Seite mindestens 90 % |
| Normal gegen klassisch | 279 | 273 | 0 | Je Seite mindestens 90 % |
| Schwer gegen klassisch | 288 | 300 | 0 | Je Seite mindestens 90 % |

Bei gleichen Stufen zählen 300 gemeinsame Partien. In allen anderen
Zeilen spielt die erstgenannte KI je 300 Partien pro Seite.
Für die Wiederholung die [beiden Serien](../KI-Balance.md#eröffnungen-mit-mg-sektoren)
mit `2400018 300 --alle-varianten` ausführen und die Zeilen mit
`map=0`, `trenches=False`, `variant=2` vergleichen.

Auf den [früheren 300 Starts ab 1700018](Balance-1700018.csv) steigt
Gold gegen Leicht von 158 auf 288 Siege, Blau bleibt bei 289. Ein Spiel
endet unentschieden. Bei gleicher Stufe gewinnt Blau 141 und Gold 159
Partien. Schwer gegen Normal erreicht 291 und 260 Siege. Gegen die
[klassische KI ab 1000018](Referenz-MG.csv) fällt Gold auf Normal von
196 auf 191 Siege in 200 Partien. Diese Gegenprobe tauscht 900 direkte
und 200 klassische Partien in den archivierten Reihen aus. Die übrigen
Zeilen stammen aus der vorherigen Prüfung. In einer zusätzlichen Stichprobe
mit den ersten 20 Starts aller Orte, Modi und Regelvarianten stimmen
alle 2.240 direkten und 1.920 klassischen Ergebnisse einschließlich der
Endschritte mit den so ergänzten Reihen überein.

## Was die Reihenfolge ändert

Auf Schwer mit MG-Sektoren **ohne Wetter** gewinnt Blau bei eigener
erster Planung 101 von 200 Partien. Plant Gold zuerst, sind es 98.
Alle 400 Ergebnisse und Endschritte stimmen mit dem
[Archiv](Beaumont-HQ.csv) überein. Die [neue Spur](Beaumont/Planfolge.csv)
zeigt 155 Paare mit verändertem Sieger oder Endschritt, darunter
47 Siegerwechsel. Zwei unabhängige Durchläufe liefern dieselbe Datei.

### Startwert 1200019

1. Bis einschließlich Schritt 19 stimmen die Gefechtsprüfsummen überein.
   Vor Schritt 20 bestellen beide Seiten ihre Kaserne. Der erste
   [Bau](../../Core/Battle.cs) erhält Kennung 8, der zweite 9.
   Die Standorte (6,6) und (60,7) sowie die Lose 77 und 93 bleiben gleich.
2. Beide Aufstellungen sind in Schritt 91 fällig. In Schritt 107
   treffen die ersten Infanterietrupps ein. Bei gleichzeitigem Abschluss
   verarbeitet [UpdateTraining](../../Core/Training.cs) die Kasernen
   nach aufsteigender Kennung. Der Trupp mit Kennung 11 gehört
   dadurch einmal Blau und einmal Gold, für Kennung 12 gilt das Gegenteil.
3. Beide werfen in Schritt 191. [ResolveCombat](../../Core/Combat.cs)
   verarbeitet die Trupps nacheinander. [TryGrenade](../../Core/Grenades.cs)
   nutzt eine gemeinsame Folge von Zufallswerten. Beginnt Blau, fliegt
   seine Granate von (31,8) nach (33,8), die goldene von (32,8) nach
   (31,8). Beginnt Gold, lauten die Landefelder für Blau (32,8) und
   für Gold (31,9). In Schritt 193 hat Gold bei (32,8) noch 110 bzw.
   87 Stärke. Die ersten unterschiedlichen Marschaufträge folgen
   erst in Schritt 316. Blau verliert in Schritt 687 bzw. gewinnt in 655.
4. **Gegenprobe nur für die Werfer.** In einer lokalen Kopie von
   `5650d3a` durchlief die Angreiferschleife ausschließlich in Schritt
   191 eine Kopie der Truppliste mit vertauschten Einträgen 11 und 12.
   Zielsuche und Schadensverteilung nutzten die unveränderte Liste.
   Damit tauschten sich die Landefelder, die Stärken 110 und 87 sowie
   beide Sieger und Endschritte. Im Spiel bleibt die Reihenfolge erhalten.

### Alle 47 Siegerwechsel

Der Kauf und beide Gleichstände treten in allen 47 Paaren in denselben
Schritten auf. Der erste Unterschied in der Stärke geht überall der ersten
erfassten Abweichung im Marschauftrag voraus. In elf Paaren weichen
zwei Schritte zuvor die Granatenwürfe ab. In 34 weiteren Paaren fallen
unterschiedliche sichtbare Schusstreffer und Stärkeänderung im selben
Schritt an. Bei 1300359 und 1300539 ändern sich Schusstreffer schon
vorher. Die zeitliche Zuordnung allein belegt keine gemeinsame Ursache.

Wird nur die Planung vor Schritt 20 getauscht, kommt in 44 von 47 Paaren
derselbe Sieger heraus wie beim vollständigen Tausch, in 43 auch derselbe
Endschritt. Bei umgekehrter Planung außer in Schritt 20 stimmen 44 Sieger
und 41 Endschritte samt Sieger mit dem normalen Ablauf überein.
In beiden Richtungen zugleich passen 43 Sieger und 41 vollständige
Ergebnisse. Bei 1300239, 1300359, 1300878 und 1300898 hängt der Sieger
auch von späteren Entscheidungen ab.

### Spur wiederholen

Nach dem Release-Bau der Prüfungen im Projektstamm ausführen.

```sh
ordner=$(mktemp -d build/planfolge.XXXXXX)
DOTNET_TieredCompilation=0 dotnet Checks/bin/Release/net10.0/Checks.dll --planfolge > "$ordner/Planfolge.csv"
cmp docs/Spielreview/Beaumont/Planfolge.csv "$ordner/Planfolge.csv"
```

Die [Prüfung](../../Checks/OrderProbe.cs) betrachtet die beiden Sichten
erst nach der Planung. Ergebnis und Endschritt beziehen sich auf Blau.
Die zusätzlichen Spalten bleiben bei gleichem Sieger leer. Bei einer
Abweichung steht links vom Schrägstrich die normale, rechts die umgekehrte
Reihenfolge. `x:y` bezeichnet ein Feld, `#` die Kennung und `>` ein Ziel.
Die Spur vergleicht neue oder geänderte Ziele, Aufgaben und Zugaufträge,
sichtbare Würfe und Schusstreffer mit erkennbarer Herkunft. Die erste
Stärkeabweichung zählt je Seite und Truppart unabhängig von der Position
und der Kennung. Die Detailspalte zeigt dazu auch die Felder.
