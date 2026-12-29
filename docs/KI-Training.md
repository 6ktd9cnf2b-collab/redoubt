# Die Zielwahl lokal trainieren

Das [Trainingswerkzeug](../Training/run.py) verwendet die reguläre C#-Simulation
ohne Godot-Fenster. Es lernt die Wahl eines erreichbaren Gebietes für einen
freien Trupp. Gegner und delegierte Trupps auf Stufe 4 nutzen dieselbe
Schnittstelle. Alle anderen Aufgaben bleiben bei den Spielregeln und dem
Spieler. [Messwerte und Grenzen](Abnahme.md) trennen den Spielbetrieb
vom Training. Das Spiel verwendet ausschließlich lokal eingebaute Gewichte.

Für die getrennten Modelle von Computergegner und freien eigenen Trupps
beschreibt die [Studie zu #84](KI-Studie.md) die Aufteilung der 300.000
Partien, Eingabeschema 2, Auswahl, Wiederanlauf und Abschlussprüfung.
Die [Abnahme](Abnahme.md#getrennte-zielwahl-nach-300000-trainingspartien--15-dezember-2026)
enthält die beiden Freigabeentscheidungen und die gemessenen Grenzen.
Die Aufrufe mit `run.py train` verwenden weiterhin Schema 1. Der
[Vergleich der Netzgrößen](#vergleich-mit-10000-partien-je-rolle-und-netzgröße)
verwendet 48 Eingaben aus der eigenen Sicht.

## Einrichtung auf macOS

Getestet mit .NET SDK 10 und Python 3.12 auf Apple Silicon. Im Projektstamm
einmalig die Release-Ausgabe und eine getrennte Python-Umgebung einrichten.
`collect` mit der klassischen KI benötigt nur Python und die Release-Ausgabe.

```sh
dotnet build -c Release Checks
python3.12 -m venv build/ki-venv
source build/ki-venv/bin/activate
python -m pip install -r Training/requirements.txt
```

Danach laufen Simulation, Optimierung und Auswertung offline. Es gibt keine
API-Schlüssel, Downloads im Trainingslauf oder fremden Modellgewichte.
Ergebnisse gehören unter `build/` und bleiben lokal. Für eine kurze Prüfung
mit zwei Blöcken und ein Selbstspiel über drei Generationen eignen sich
folgende Aufrufe.

```sh
python Training/run.py collect build/probe --games 8 --workers 4 --block 4 --checks
python Training/run.py train build/lernen --games 12 --workers 4 --block 4 --device cpu --keep --exercises umweg wettlauf
python Training/run.py train build/metal --games 12 --workers 4 --block 4 --device mps --keep --exercises umweg wettlauf
python Training/test_series.py -v
```

`--device mps` verwendet die Apple-GPU für die Lernschritte in Gruppen
von bis zu 1.024 Entscheidungen (`--batch`). Die Partien und die vielen
kleinen Modellabfragen darin laufen parallel auf der CPU. Bei fehlender
GPU protokolliert der Trainer den Grund und arbeitet auf der CPU. Bei
einem Laufzeitfehler im Metal-Lernschritt spielt er denselben Block mit
dem vorherigen Optimiererstand auf der CPU nach. Das tatsächliche Gerät,
die vom Metal-Treiber belegten Bytes und ein etwaiger Wechsel stehen
im Abschnitt `Training` der jeweiligen `result.json`.

## Vergleich mit 10.000 Partien je Rolle und Netzgröße

Auf Wunsch des Auftraggebers trainiert [targets.py](../Training/targets.py)
**vier unabhängige Modelle mit je 10.000 abgeschlossenen Partien**.
Computergegner und freie eigene Trupps auf Stufe 4 erhalten je ein kleines
und ein großes Netz. Für die Wiederholung im Projektstamm die obige
Umgebung aktivieren und ein neues Verzeichnis wählen.

```sh
DOTNET_TieredCompilation=0 python Training/targets.py build/vergleich-zielwahl
```

Ein erneuter Aufruf im selben Verzeichnis setzt einen unterbrochenen
Lauf mit unverändertem Programmstand am letzten vollständigen Block fort.
Der Vergleich nutzt die Vorversuchsbedingungen der [Studie](KI-Studie.md)
mit [Schema 3](#eingabeschema-3). Beide Größen lernen von Grund auf mit
denselben Paarungen ab 120000, gleicher Lernrate 0,006 und je einem
Zufallsstart pro Rolle (426 bzw. 427). Die Lernseite spielt gegen die
klassische Planung oder eine Kopie des eigenen Netzes vom Blockanfang.
Es gibt keine Zusatzaufgaben oder Zusatzbelohnungen. 312 Blöcke mit je
32 Partien und ein letzter mit 16 ergeben 313 Lernschritte. Bis zu acht
Partien laufen gleichzeitig auf der CPU. Die Zeitgrenze liegt bei 14.400
Simulationsschritten pro Partie.

Wie in der Studie gelten die Standardregeln der beiden Somme-Karten.
Die optionalen MG-Feuersektoren sind ausgeschaltet. Dadurch bleibt
`suppressed` in diesen Partien null. Die [Zielwahltests](../Checks/TargetChecks.cs)
prüfen diese Eingabe und das Drehen des Feuersektors getrennt.

Der Vergleich prüft alle Trainingsblöcke und rekonstruiert die Paarungen.
Er bricht bei ausgetauschten Paaren ab. Die vier Endstände
werden vor der Validierung in `models.json` festgehalten. Für jedes
Netz liegen `candidate.onnx`, `candidate.json` und die Zwischenstände im
Verzeichnis der Rolle (`opponent` oder `delegated`) unter `tactical` oder
`tactical-deep`. Die Gewichte in `block-0000313/weights.json` dienen
der Simulation. Die Modelle bleiben lokale Prüfkandidaten.

Die Validierung verwendet 40 Startwerte von 880016 bis 880397 mit den
Resten 16 und 17 bei Division durch 20. Jeder Wert durchläuft beide
Karten, Siegarten, Seiten und alle drei Profile. Je Rolle spielen die
klassische Planung und beide Modelle jeweils 960 Partien gegen die
klassische Gegenseite. Die beiden Gegnernetze treten außerdem in 960
Partien direkt gegeneinander an, mit dem großen Netz auf der gewerteten
Seite. Die eigene Stufe 4 hat eine separate Spieleröffnung. Die 6.720
Vergleichspartien liefern keine Lernbeispiele. Die reservierten
Abschlusstests der Studie bleiben unberührt.

`comparison.json` enthält die Ergebnisse insgesamt und je Kombination.
`InferenceUsPerChoice` ist die mittlere Rechenzeit der C#-Netzauswertung
in Mikrosekunden je eigener Zielwahl gegen die klassische Gegenseite.
`MinusClassic` und `MinusSmall` geben die Differenz und die Grenzen eines
gepaarten 95-%-Bootstrap-Intervalls an. Im direkten Duell erfasst
`WinMargin` die Siegquote des großen Netzes abzüglich der des kleinen
in Prozentpunkten. Jede der 10.000 Wiederholungen
zieht vollständige Startwerte mit Zurücklegen. Die 24 Partien eines
Werts bleiben zusammen. Das Intervall erfasst die Streuung über die
Validierungslagen bei festen Gewichten. Für die Streuung über neue
Trainingsstarts wären weitere Läufe nötig.
Die [Abnahme](Abnahme.md#zielwahl-mit-48-eingaben-und-40000-trainingspartien)
enthält die Messwerte und die zusätzliche Gegenprobe mit den archivierten
Modellen aus #84.

## Rollenspezifische Lernziele und gemischte Szenarien

Für den zweiten Größenvergleich bleiben Netzgrößen, 48 Eingaben,
Trainingsstarts, Lernrate und 10.000 Partien pro Rolle und Größe
gleich. `--mixed` ändert die Trainingslagen und die Rückmeldung. Für
einen direkten Vergleich mit den vier Vorgängern gibt `--previous`
deren Serienverzeichnis an. Ohne diesen Schalter entfällt die Gegenprobe.

```sh
DOTNET_TieredCompilation=0 python Training/targets.py build/vergleich-gemischt \
  --mixed --previous build/vergleich-zielwahl
```

### Trainingslagen

Die [Paarung](../Training/series.py) wechselt die Variante jeweils
nach einer frühen und einer späten Eröffnung pro Karte, Siegbedingung
und Profil. Blau und Gold erhalten stets dieselbe Lage. Wie im ersten
Vergleich trifft die frühe Eröffnung im Training auf die klassische
Planung, die späte auf den Spiegelgegner. Ihre Effekte lassen sich
daher im Training nicht getrennt schätzen.

| Variante | Partien pro Modell | Computergegner | Eigene Trupps auf Stufe 4 |
| --- | ---: | --- | --- |
| 0 | 5.000 | Standard | Standard |
| 1 | 1.666 | MG-Sektoren | MG-Sektoren |
| 2 | 1.666 | MG-Sektoren und Wetter auf niedriger Stufe | MG-Sektoren und Pioniere |
| 3 | 1.668 | MG-Sektoren und Durchgänge | MG-Sektoren, Pioniere und Durchgänge |

Die [Simulation](../Checks/SelfPlay.cs) verwendet die vorhandenen
[freien Regeln](Spielhandbuch.md#freie-regeln). Für die Varianten 2
und 3 auf Stufe 4 ersetzt die [Eröffnung](../Checks/League.cs) in
jedem der beiden Achterzüge einen Infanterietrupp durch einen Pionier.
Die Simulation löst die Züge wie bisher nach der Ausbildung auf.
In den Varianten 1 bis 3 zählen Beschussdruck, Pioniere und aktive
Pioniere je Entscheidung der gewerteten Seite einmal, unabhängig von
der Zahl der Optionen. Diese Zähler dienen ausschließlich der Kontrolle.

### Rückmeldung am Partieende

Die [Zielfunktion](../Training/study.py) verwendet den Ausgang
`R` (+1, 0 oder −1), die Zahl angekommener Trupps `Z`, die freien
Truppschritte `F` und den Leerlaufanteil `L` ab dem ersten freien
Schritt ohne Aufgabe und Ziel. Auf Stufe 4 zählen außerdem
[vermeidbare Wechsel](KI-Studie.md#zählweise-und-freigabe) `A` und
der Anteil `S` der Entscheidungen mit Festhalten ohne Fortschritt.
Die Nenner für Schritte und Entscheidungen betragen mindestens eins.

- Gegner erhalten `0,90 R + 0,06 min(1, Z/5) − 0,04 L`.
- Stufe 4 erhält `0,75 R + 0,07 min(1, Z/20) − 0,09 L − 0,07 A/(A + 0,05 F) − 0,02 min(1, 100 S)`.

Ein Sieg bleibt selbst mit allen Abzügen besser als ein Unentschieden.
Bei 50 vermeidbaren Wechseln je 1.000 freie Truppschritte greift der
halbe Wechselabzug. Er steigt auch darüber noch an. Rechtzeitige
Zielwechsel bleiben frei. Der Binärtrainer erhält die Differenz zu `R`
als `Adjustment`. Die Prüfung berechnet für jede Partie den Wert erneut.

### Vergleich mit dem Vorgänger

Die 40 neuen Validierungsstarts von 890016 bis 890397 mit den Resten
16 und 17 bei Division durch 20 werden je zweimal genutzt. Ein Durchgang
verwendet Standardregeln, der zweite rotiert die drei Zusatzvarianten.
Von den 24 Partien je Startwert entfallen im zweiten Durchgang je acht
auf jede Variante. Jede Kombination aus Karte, Siegbedingung, Seite und
Profil kommt über alle Startwerte je Variante 12- oder 14-mal vor.

Mit Vorgängern umfasst jeder Durchgang elf Reihen zu je 960 Partien.
Pro Rolle spielen die klassische Planung, beide Vorgänger und die
beiden neuen Netze gegen die klassische Gegenseite. Die neuen
Gegnernetze treten zusätzlich direkt gegeneinander an. Alle Reihen
verwenden denselben Simulator. Die alten Modellkennungen stehen in
`previous.json`. In `comparison.json` enthält `Results` die Standardwerte
und `Variants` die Zusatzlagen, aufgeschlüsselt unter `ByVariant`.
`MinusPrevious` vergleicht jeweils die gleiche Netzgröße mit dem
Vorgänger. Die gepaarten Intervalle halten je Startwert alle 24 bzw.
acht Partien zusammen. Beide Änderungen am Training wirken gemeinsam.
Die [Abnahme](Abnahme.md#rollenziele-und-zusätzliche-trainingslagen)
enthält die Ergebnisse und die Prüfung der Zwischenstände.

## Drei korrigierte Gewichte für eigene Trupps auf Stufe 4

**Der kleine Prüfkandidat bleibt lokal.** Die Korrektur behebt einen
Großteil der [späten Zielwechsel](Abnahme.md#späte-zielwechsel-beim-kleinen-netz-auf-stufe-4).
Gegenüber der klassischen Planung gibt es auf Gold noch zu viel Leerlauf.
Die [Freigabe](KI-Studie.md#zählweise-und-freigabe) verlangt für jede Karte
und Seite höchstens den klassischen Wert. Die Gegnernetze und die
[Eröffnungen](../Core/Opening.cs) blieben unverändert.

### Änderung am Modell

Ausgangspunkt war Block 313 des gemischten Laufs für `delegated/tactical`
(`b064df8565`). In 72 Grabengefechten mit sechs Validierungsstarts ab
930016 zählte die [Simulation](../Checks/SelfPlay.cs) 2.728 vermeidbare
Wechsel. Bei 83,4 % dieser Entscheidungen schlug der klassische Planer
das bisherige Ziel vor. Für die Auswahl dienten außerdem zwölf
Validierungsstarts ab 931016 mit beiden Siegarten und die Übungen
11024–11027. Mehrere Varianten mit weniger Wechseln verfehlten den
Infanteriemassenangriff auf Gold.

Die drei Änderungen betreffen das zweite Neuron der verdeckten Schicht
(`Hidden[1]`, Spalten ab null). Sein Gewicht für die Auswahl ist negativ
(−1,464). Die niedrigeren Eingangswerte für die bisherige Zone und den
klassischen Vorschlag erhöhen deren Bewertung. Der Zuschlag für
`inside` schwächt die Bindung an eine bereits erreichte Zone wieder ab.

| Merkmal | Spalte | Vorher | Änderung | Nachher |
| --- | ---: | ---: | ---: | ---: |
| `inside` | 17 | 0,085074 | +0,75 | 0,835074 |
| `same_zone` | 18 | 0,028780 | −1,00 | −0,971220 |
| `reference` | 21 | −0,019381 | −0,75 | −0,769381 |

Die Tabelle rundet die Gewichte. Zur Reproduktion die Änderungen zu den
ursprünglichen Werten addieren und einmal auf Float32 runden. Die übrigen
815 Parameter bleiben gleich. Die Modellkennung aus
[`weights`](../Training/learn.py) lautet
`b25472cee5cb4f00cf741d5311fe73a21c526d0a0b6e31a893471212a23c4c2f`.

### Gegenprobe auf 40 weiteren Startwerten

Auf Stand `c1b2130` spielte jede der vier Varianten dieselben 960 Lagen
je Regelsatz. Die [Paarung](../Training/targets.py) verwendete 940016
bis 940397 mit Rest 16 oder 17 modulo 20 und die klassische Gegenseite.
Alle 7.680 Partien endeten regulär. Die feste Spieleröffnung erteilt
keinen HQ-Angriff. Alle vier Varianten gewannen ihre Partien ausschließlich
in der Grabenherrschaft. Die Wechselrate zählt vermeidbare Wechsel je
1.000 freie Truppschritte über beide Siegarten.

| Planung | Siege Standard | Wechselrate | Leerlauf | Siege Zusatzregeln | Wechselrate | Leerlauf |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Klein vorher | 109 | 2,21691 | 10,02 % | 93 | 2,16509 | 10,38 % |
| Klein korrigiert | 232 | 0,00535 | 11,35 % | 223 | 0,00583 | 11,07 % |
| Klassisch | 231 | 0,09811 | 13,11 % | 222 | 0,13337 | 12,82 % |
| Groß | 243 | 0,03317 | 11,87 % | 239 | 0,04396 | 10,69 % |

Die Siegquote des kleinen Netzes stieg um 12,81 bzw. 13,54 Prozentpunkte
(gepaarte 95-%-Intervalle über ganze Startwerte von 11,25 bis 14,27
bzw. 11,98 bis 15,21). Gegenüber klassisch ist der zusätzliche Sieg je
Reihe statistisch nicht gesichert. Gegenüber dem ursprünglichen Netz
stieg der Leerlauf um 1,33 bzw. 0,69 Prozentpunkte. Gegenüber klassisch
stieg er auf Gold unter Standardregeln in Beaumont-Hamel um 0,049 und in
Pozières um 0,045 Prozentpunkte, mit Zusatzregeln in Beaumont-Hamel um
0,075 Prozentpunkte.

Mit den Eröffnungen aus `c1b2130` gewannen die eigenen Trupps in
[`--autonomie 20`](../Checks/League.cs) 47 von 240 Partien. Zuvor waren es
neun, klassisch 48 und mit dem großen Netz 39. Alle Siege gelangen
gegen Leicht. Die Konsolenausgabe zählt aus Sicht des Computers.
Im getrennten Gegnervergleich `--spiegel 20` gewann das kleine Gegnernetz
119 und das große 113 von je 240 Grabengefechten gegen die damalige
Planung derselben Stufe ohne Modell.

Der korrigierte Stand löste alle 24 bekannten Übungsfälle 10036–10039.
Im Wettlauf 10036 wechselte Trupp 2 von B nach A auf Blau in Schritt 52
und auf Gold in Schritt 56. Die Prüfung von ONNX auf CPU und Metal ergab
bei 32 Eingaben höchstens 0,00000072 absolute Abweichung. Gewichte,
Prüfexport, Auswertung und Protokolle liegen lokal unter
`build/ki-gewichte-c1b2130/`. Die folgenden Befehle benötigen das lokale
Skript `calibrate.py` aus diesem Verzeichnis und den archivierten
Trainingslauf. Sie erzeugen und prüfen den Kandidaten in einem neuen
Verzeichnis.

```sh
lauf=build/ki-gewichte-c1b2130
python "$lauf/calibrate.py" build/ki-lernziele-833df0f/serie "$lauf/wiederholung"
dotnet run -c Release --project InferenceChecks -- "$lauf/wiederholung" --metal
```

## Spielstärke des Computergegners

Ziel des Auftraggebers sind **mindestens 90 % Siege in jeder einzelnen
Kombination gegen die bisherige klassische KI auf derselben Schwierigkeitsstufe**.
Die [Prüfung je Kombination](#prüfung-je-kombination) wertet alle 96 Fälle
getrennt aus. Als Referenz dient der Spielkern von `3b04e82`.
Die eigene Truppautonomie auf Stufe 4 und
Partien gegen Menschen gehören nicht zu diesem Vergleich.

Die [aktuelle Messreihe](KI-Balance.md) prüft die Seitenbalance, den
Abstand der Schwierigkeitsstufen und die Siegquoten gegen die klassische
KI. Die folgenden Versuche dokumentieren den Weg zu den festen Eröffnungen
im Stand `c1b2130`.

Für den Anschluss an den [letzten Größenvergleich](Abnahme.md#rollenziele-und-zusätzliche-trainingslagen)
zählen Beaumont-Hamel und Pozières unter Standardregeln, jeweils mit
HQ-Sieg und Grabenherrschaft, beiden Seiten und allen drei Stufen.
Jeder Startwert liefert 24 gleich gewichtete Partien. Nur die gewertete
Seite wechselt den Planer. Ein Remis zählt nicht als Sieg. Die Ergebnisse
je Stufe und für die einzelnen Kombinationen zeigen, wo die Gesamtquote
Schwächen verdeckt.

Das große Gegnernetz gewann im letzten Standardvergleich 480 von 960
Partien. In den 480 HQ-Partien wich es bei keiner der 34.688 Entscheidungen
von der klassischen Zielwahl ab. Die [Modellschnittstelle](../Core/TargetChoice.cs)
bietet freien Trupps erreichbare Gebiete und Abwarten an. Über die erste
Kaserne, die Zugstärke und den Angriff auf das HQ entscheiden weiterhin
der [Computergegner](../Core/BattlePlanner.cs) und die [Strategie](../Core/Strategy.cs).

### Eröffnungen unter Standardregeln

Im lokalen Versuch auf Apple Silicon gewann der Versuchsgegner **2.280
von 2.400 Partien (95,0 %)**. Die klassische Referenz gewann 1.200.
Auf denselben Startwerten verwandelte die Auswahl 1.090 Niederlagen
in Siege und verlor zehn zuvor gewonnene Partien. Es gab keine Remis.

| Stufe gegen dieselbe Stufe | HQ | Grabenherrschaft | Beide Modi |
| --- | ---: | ---: | ---: |
| Leicht | 399/400 | 378/400 | 777/800 |
| Normal | 389/400 | 379/400 | 768/800 |
| Schwer | 343/400 | 392/400 | 735/800 |

Die [24 Pläne und Ergebnisse](KI-Eroeffnungen.csv) zeigen die Grenzen
des Mittelwerts. Auf Blau in Beaumont-Hamel stieg die Zahl der HQ-Siege
auf Schwer von einem auf 55 je 100 Partien. Damit entfielen auf diese
eine Kombination noch 45 der 120 Niederlagen.

Die Auswahl verwendet Karte, Modus, eigene Seite und eigene Stufe.
Sie kennt weder den Startwert noch verdeckte Informationen. Der Plan
bestimmt die ersten beiden Kaufentscheidungen und in einem Fall auch
den Zeitpunkt des HQ-Vorstoßes.

1. Beim ersten regulären Kauftermin baut die KI eine Kaserne. Sie
   sortiert die zulässigen Standorte wie in `BattlePlanner.Purchase`
   nach Abstand zum Bauziel und dann zum eigenen HQ. A, B und C
   bezeichnen die Zonen in Kartenreihenfolge. HQ steht für die eigene
   Basis. Die Kaserne muss außerhalb der Zonen stehen.
2. Bis die Kaserne bereit ist, wartet die KI mit weiteren Käufen.
   Beim nächsten Kauftermin bestellt sie den ersten Zug als Ganzes.
   Ausbildungszeiten, Kosten und verfügbare Mittel bleiben gleich.
   Danach übernimmt wieder die klassische Einkaufsplanung.
3. Bei „sofort“ entfällt für Zugkämpfer die Wartezeit bis zum ersten
   eigenen Gebiet oder bis Sekunde 90. Die freien Trupps erhalten nach
   der Heimverteidigung zuerst Aufträge gegen das HQ. Bei Bauziel
   „klassisch“ bleibt der gesamte Plan unverändert.

Die Vorauswahl verglich einschließlich der klassischen Planung 22
HQ- und 16 Grabenvarianten auf zwölf Trainingsstarts ab 650000.
Je Kombination spielten die vier erfolgreichsten Pläne auf 24 weiteren
Trainingsstarts ab 651000. Die Summe der Siege aus beiden Reihen
bestimmte den Plan. Die beiden Vorversuche mit sechs gemeinsamen
Validierungsstarts ab 893016 zählten dabei nicht mit.

Die Gegenprobe verwendete erst nach Festlegung der Pläne 100 neue
Startwerte von 895016 bis 895997 mit Rest 16 oder 17 bei Division
durch 20. Das 95-%-Intervall der Siegquote reicht von 94,17 bis 95,79 %
(10.000 Bootstrap-Stichproben über vollständige Startwerte, Zufallsstart
426). Eine Kontrolle mit 96 bekannten klassischen Partien reproduzierte
Ausgang und Endzeitpunkt in allen Fällen.

### Eröffnungen mit Zusatzregeln

Die unveränderten Standardpläne gewannen in einer ersten Gegenprobe
840 von 960 Partien (40 Startwerte ab 896016). In sechs Kombinationen
blieben sie unter 32 Siegen aus 40 Partien. Für diese Kombinationen
wurden die Eröffnungen je Regelvariante auf 16 Trainingsstarts ab
652000, 652020 bzw. 652040 verglichen. Nur bei mehr Siegen erhielt ein neuer
Plan den Vorzug. Die KI kann die gewählten Regeln bereits
vor dem ersten Befehl sehen.

Die Tabelle zeigt die Änderungen gegenüber der [Standardauswahl](KI-Eroeffnungen.csv).
Jede Spalte verwendet MG-Sektoren. Die Zellen geben Bauziel und ersten
Zug an. I steht für Infanterie und F für Flammenwerfer. „Sofort“ bedeutet
den oben beschriebenen frühen HQ-Vorstoß. Ein Strich behält den Standardplan bei.

| Ort, Modus, Seite und Stufe | Nur MG-Sektoren | Mit schwachem Wetter | Mit Durchgängen |
| --- | --- | --- | --- |
| Beaumont-Hamel, HQ, Blau, Normal | HQ, 3 I und 3 F | HQ, 6 F | – |
| Beaumont-Hamel, HQ, Blau, Schwer | HQ, 6 F | HQ, 6 F | – |
| Beaumont-Hamel, HQ, Gold, Normal | B, 6 F | – | B, 6 F |
| Pozières, HQ, Blau, Schwer | B, 12 I, sofort | B, 12 I, sofort | B, 12 I, sofort |
| Pozières, HQ, Gold, Normal | HQ, 12 I | B, 12 I, sofort | – |
| Pozières, Graben, Gold, Normal | – | A, 12 I | A, 12 I |

Die zweite Gegenprobe verwendete 60 neue Validierungsstarts ab
897016 mit beiden Seiten. Die Varianten wechselten wie im
[gemischten Vergleich](#vergleich-mit-dem-vorgänger). Pro Kombination
entfielen 20 Partien auf jede Variante. In den 18 Kombinationen mit
unveränderter Auswahl wurde jedes Ergebnis für beide Pläne gewertet.

| Siege je 480 Partien | Klassisch | Standardplan | An Regeln angepasst |
| --- | ---: | ---: | ---: |
| Nur MG-Sektoren | 240 | 433 | 447 |
| Mit schwachem Wetter | 240 | 392 | 448 |
| Mit Durchgängen | 240 | 435 | 452 |

Die angepassten Pläne gewannen **1.347 von 1.440 Partien (93,54 %)**.
Das 95-%-Intervall beträgt 92,36 bis 94,65 %. Gegen denselben klassischen
Gegner gewannen sie 87 Partien mehr als die Standardpläne. Der Zuwachs
beträgt 6,04 Prozentpunkte (gepaartes 95-%-Intervall von 4,86 bis 7,29).
Auf Leicht gab es 456 Siege, auf Normal 447 und auf Schwer 444 aus
jeweils 480 Partien.

### Integration und Gegenprobe

Mit `eee74bc` übernahm der [Spielkern](../Core/Opening.cs) die 24 Entscheidungen
aus der Standardauswahl und die 13 Anpassungen der Tabelle. Für Gold auf
Normal im HQ-Gefecht in Pozières blieb damals bei Standardregeln und bei
MG-Sektoren mit Durchgängen die klassische Eröffnung erhalten. Die
Auswahl gilt nur für die vier geprüften Regelkombinationen im regulären
Gefecht. Kampagnen, Übungen und Wechselnde Front behalten ihre Planung.
Die Zielwahlstudien mit `--selfplay` und `--regelvergleich` verwenden
weiterhin die klassische Eröffnung auf beiden Seiten. Ein unmittelbarer
HQ-Angriff kann die Partie ohne eine einzige Modellentscheidung beenden.

Der [Vergleich](../Checks/OpeningSeries.cs) plant immer zuerst für Blau,
dann für Gold. Nur die gewertete Seite verwendet die neue Eröffnung.
Mit den ursprünglichen Startwerten stimmten in **allen 3.840 Partien**
Ausgang und Endschritt mit den Versuchsprotokollen überein. Dasselbe galt
für die nach 60 Sekunden gemessene Gebietsdifferenz und die Zahl der
eigenen Trupps, die Gebiete einnehmen können.

Auf weiteren 100 Startwerten ab 910016 unter Standardregeln und 60 ab
911016 mit Zusatzregeln ergaben sich folgende Siege ohne Remis.

| Stufe gegen dieselbe Stufe | Standard | Mit Zusatzregeln |
| --- | ---: | ---: |
| Leicht | 783/800 (97,88 %) | 465/480 (96,88 %) |
| Normal | 766/800 (95,75 %) | 444/480 (92,50 %) |
| Schwer | 747/800 (93,38 %) | 437/480 (91,04 %) |
| **Gesamt** | **2.296/2.400 (95,67 %)** | **1.346/1.440 (93,47 %)** |
| 95-%-Intervall über ganze Startwerte | 94,87 bis 96,46 % | 92,36 bis 94,58 % |

Je 480 Partien mit MG-Sektoren ergaben 449 Siege ohne weitere Regeln,
446 mit schwachem Wetter und 451 mit Durchgängen. Je zwei aufeinanderfolgende
Startwerte bilden ein Paar. Die Variante wechselt nach jedem Paar, um eine
Stelle je Stufe versetzt. Die Intervalle verwenden wie im Versuch 10.000
Bootstrap-Stichproben mit Zufallsstart 426.

Die Gesamtquote beschreibt den Vergleich mit dem festen klassischen Gegner.
Unter Standardregeln gewann Blau in Beaumont-Hamel im HQ-Gefecht auf
Schwer 65 von 100 Partien. Gold gewann in Pozières in der Grabenherrschaft
auf Normal 79 von 100, bei MG-Sektoren mit schwachem Wetter 7 von 20.
Auch die neuen Pläne untereinander zeigen Seitenunterschiede. Bei
`--spiegel 40` gewann Blau auf Leicht in der Grabenherrschaft in
Beaumont-Hamel 0 von 40 und in Pozières 39 von 40 Partien. In
`--liga 10` gewann Schwer gegen Normal 29 von 40 HQ-Gefechten und
18 von 40 Grabengefechten. Die Messungen treffen keine Aussage über
die Siegquote gegen Menschen.

Auf Stand `eee74bc` wiederholen die folgenden Aufrufe die beiden
ursprünglichen Reihen und die erste Gegenprobe. Die zweite Zahl gibt
die Anzahl der Startwerte an.
Auf 910016 und 910017 folgen 910036 und 910037, jeweils mit Rest 16
und 17 modulo 20. Für einen separaten Abschlusstest ist auch der Beginn mit
Rest 18 möglich. Jede CSV-Zeile beschreibt eine Partie. Die Spalte
`variant` zählt ab 0 für Standard und von 1 bis 3 in der Reihenfolge
der Zusatzregeln oben. Offene Partien führen zum Abbruch.

```sh
dotnet build -c Release Checks
mkdir -p build
checks=Checks/bin/Release/net10.0/Checks.dll
dotnet "$checks" --eroeffnungen 895016 100 > build/standard-alt.csv
dotnet "$checks" --eroeffnungen 897016 60 --varianten > build/varianten-alt.csv
dotnet "$checks" --eroeffnungen 910016 100 > build/standard-neu.csv
dotnet "$checks" --eroeffnungen 911016 60 --varianten > build/varianten-neu.csv
```

Die lokalen Versuchsprogramme und Einzelergebnisse liegen unter
`build/ki-siegziel-3b04e82/`, die Gegenproben und Auswertungen unter
`build/ki-eroeffnungen-03b245f/`.

### Prüfung je Kombination

Die optimierte KI erreichte in **96 von 96 Kombinationen** mindestens
90 Siege aus 100 Partien. Mit den ersten Eröffnungsplänen waren es
75 von 96. Die niedrigste gemessene Siegquote stieg von 45 % auf 94 %.

| Regelsatz | Siege mit den ersten Plänen | Siege nach Optimierung | Niedrigste Quote nach Optimierung |
| --- | ---: | ---: | ---: |
| Standard | 2.268/2.400 | 2.385/2.400 | 94 % |
| Nur MG-Sektoren | 2.245/2.400 | 2.385/2.400 | 97 % |
| MG-Sektoren und schwaches Wetter | 2.199/2.400 | 2.382/2.400 | 94 % |
| MG-Sektoren und Durchgänge | 2.250/2.400 | 2.384/2.400 | 97 % |
| **Gesamt** | **8.962/9.600 (93,35 %)** | **9.536/9.600 (99,33 %)** | **94 %** |

Die Zahl der Siege stieg in 32 Kombinationen und blieb in 63 gleich.
Am stärksten verbesserte sich Gold auf Normal in der Grabenherrschaft
in Pozières mit MG-Sektoren und schwachem Wetter, von 45 auf 100 Siege.
Im HQ-Gefecht am selben Ort mit denselben Regeln fiel Blau auf Schwer
von 99 auf 94 Siege. Ebenfalls 94 Siege erzielte Blau auf Normal im
HQ-Gefecht in Beaumont-Hamel mit Standardregeln. Die Quoten beschreiben
diese Stichprobe. Andere Startwerte können zu anderen Ergebnissen führen.

Eine Kombination legt Ort, Siegbedingung, Seite der geprüften KI,
Schwierigkeitsstufe und Regelsatz fest. Auf beide Orte entfallen je
48 Fälle. Die vier Regelsätze sind Standard, nur MG-Sektoren,
MG-Sektoren mit schwachem Wetter und MG-Sektoren mit Durchgängen.
Jeder der 100 Startwerte von 925018 bis 925999 mit Rest 18 oder 19
modulo 20 kommt in allen 96 Fällen genau einmal vor. Ein Remis zählt
als gespielte Partie und bringt keinen Sieg.

Für die Auswahl der Pläne dienten separate Trainingsstarts mit Rest
0 bis 15 modulo 20 ab 670000, 680000 und 690000. Getestet wurden
verschiedene Bauziele, Zugzusammenstellungen, Zeitpunkte für den
HQ-Angriff und Schwerpunkte für die ersten Sekunden. Der Spielkern
kennt bei der Auswahl weder den Startwert noch die gegnerische Planung.
Sicht, Kosten, Ausbildungszeiten und Entscheidungstakte bleiben gleich.

- Im HQ-Gefecht in Beaumont-Hamel legt Blau auf Schwer in den ersten
  40 Sekunden mehr Gewicht auf A. Das Bauziel (9, 8) und sechs
  Flammenwerfertrupps ergänzen den Vorstoß. Mit schwachem Wetter nutzt Blau das Bauziel
  (3, 16) und zwölf Infanterietrupps mit sofortigem HQ-Vorstoß.
- In Pozières wählt Blau auf Schwer im HQ-Gefecht das Bauziel (16, 20),
  bei schwachem Wetter (17, 22). Gold auf Normal baut je nach Regeln
  am eigenen HQ oder nahe (68, 6). Maßgeblich ist immer der nächste
  zulässige Standort.
- In der Grabenherrschaft gewichtet Gold in Pozières B und C während
  der ersten 100 Sekunden stärker. Die Kaserne entsteht auf Leicht
  in Richtung C und sonst in Richtung A. Alle drei Stufen bestellen
  zwölf Infanterietrupps. Nach 100 Sekunden endet die zusätzliche
  Gewichtung automatisch.

Die [Serienprüfung](../Checks/OpeningSeries.cs) verglich die Pläne aus
`eee74bc` und die optimierten Pläne auf identischen Startwerten. In
beiden Reihen spielte die Gegenseite mit der klassischen Planung
derselben Stufe. Die Reihenfolge blieb Blau vor Gold. Die
[Ergebnistabelle](KI-Siegquoten.csv) enthält die Siege der optimierten
KI je 100 Partien.

Die Messung gilt für den festen klassischen Gegner. Bei Spielen mit
den festen Eröffnungen auf beiden Seiten blieben deutliche Unterschiede.
In Pozières gewann Blau in der Grabenherrschaft auf Leicht 39 von 40
Partien, auf Normal 9 von 40 und auf Schwer keine der 40 Partien
(`--spiegel 40`). Im direkten Stufenvergleich gewann Schwer gegen Normal
29 von 40 HQ-Gefechten und 18 von 40 Grabengefechten (`--liga 10`).

Die damalige Reihe lässt sich im Projektstamm mit Stand `c1b2130`
wiederholen. Mit dem aktuellen Spielkern prüfen dieselben Befehle
die neuen Eröffnungen auf den damaligen Startwerten.

```sh
dotnet build -c Release Checks
mkdir -p build
checks=Checks/bin/Release/net10.0/Checks.dll
dotnet "$checks" --eroeffnungen 925018 100 --alle-varianten > build/eroeffnungen.csv
python3 Checks/eroeffnungen.py build/eroeffnungen.csv 925018 100
```

Die [Auswertung](../Checks/eroeffnungen.py) prüft alle Startwerte und
weist doppelte, fehlende und offene Partien zurück. Sie schreibt die
Siegzahlen in `build/eroeffnungen.quoten.csv`. Der Rückgabewert beträgt
0 bei erfülltem Ziel, 1 bei mindestens einer Quote unter 90 % und 2
bei ungültigen Daten. Die lokalen Trainings- und Prüfprotokolle liegen
unter `build/ki-kombinationen-eee74bc/`.

## Eine Serie planen und fortsetzen

Der folgende Befehl zeigt die Aufteilung der 100.000 abgeschlossenen
Trainingspartien aus #30. Für #84 gilt die [Durchsatzmessung](#durchsatz-auf-dem-m2-pro).
Zuerst mit einer kleineren Zahl in
einem eigenen Verzeichnis Durchsatz und Platzbedarf messen. Die Schätzung
in `summary.json` rechnet den beobachteten Aufwand linear hoch.

```sh
python Training/run.py train build/langlauf --games 100000 --block 32 --workers 4 \
  --seed 20000 --last-seed 99999 --maps Beaumont Pozieres --modes HQ Graben \
  --profiles Leicht Normal Schwer --roles opponent delegated --device cpu
```

- **Fortsetzen** funktioniert durch denselben Aufruf im selben Verzeichnis.
  Strg+C unterbricht, `--stop-after 2` hält nach dem zweiten Block an.
  Zum Fortsetzen die Option weglassen. Parallelität, Speichergrenzen und
  Gerät sowie Startreihenfolge und Prozesslaufzeit dürfen wechseln.
  Programmdateien, Datenaufteilung, Blockgröße, Übergabeformat,
  Spielanzahl und Lernparameter bleiben fest. Ein Gerätewechsel kann
  Rundungsunterschiede verursachen.
- **Paarung** verwendet beide Seiten mit demselben Startwert, Ort, Profil,
  Modus und derselben Eröffnung. Gerade Startwerte bedeuten frühe
  Spezialisten. Beim zweiten Durchgang durch die Kombinationen wechselt
  die Eröffnung. `--side Blue` oder `--side Gold` erlaubt Einzelversuche.
  Sonst müssen Spielzahl und Blockgröße gerade sein. Der Standardgegner
  hat dasselbe Profil, `--rival-profile` kann ihn festlegen.
- **Rollen** wählt man mit `--roles`. Bei `opponent` spielt der reguläre
  Computerplaner. Bei `delegated` gilt die feste Spielereröffnung aus
  [League](../Checks/League.cs) und Stufe 4. Hier bezeichnet das Profil den Gegner.
  Die eigene Autonomie arbeitet wie im Spiel mit der bisherigen Priorisierung.
- **Speicher** begrenzen `--workers` (1–16), `--block` (1–256 Spiele),
  `--batch` und `--memory-mib` (Standard 3.072). Der C#-Prozess erhält
  ein Heap-Limit. Zusätzlich prüft der Lauf den Speicher während der
  Simulation sowie die Summe der beiden Prozesshöchstwerte vor Übernahme
  eines Blocks. Kurzfristige Spitzen und weitere Programme auf dem Mac
  benötigen Reserven. Die Beispiele werden blockweise von der Platte gelesen.
- **Plattenplatz** lässt sich mit `--disk-mib` begrenzen (Standard 4.096). Der Lauf reserviert
  Platz für Metadaten und lässt 128 MiB auf dem Volume frei. Der Rest
  begrenzt die temporären Dateien je Partie. `collect` behält die JSON-Protokolle
  standardmäßig, `--discard` löscht sie nach der Auswertung. `train` entfernt
  sie nach dem Lernschritt, außer bei `--keep`. Versuchsübersichten,
  Prüfsummen, Gewichte und Zwischenstände bleiben erhalten.
- **Abschluss** erfolgt durch Umbenennen von `.partial` in `block-0000001`
  usw. Beim Neustart entfällt nur der unvollständige Block. Pro Verzeichnis
  darf nur ein Prozess schreiben. `events.jsonl` protokolliert Start, Git-Stand,
  Unterbrechungen, Fehler und Zeitüberschreitungen. Die Konfiguration
  enthält zusätzlich SHA-256 der Programme. Bei einem Fehler bleibt der
  letzte gültige Stand erhalten. Bei Zeitüberschreitung (`--max-ticks`,
  Standard 7.200 Schritte für vollständige Partien) entfällt das ganze
  Paar. Der nächste Startplatz rückt nach. Nach fünf erfolglosen Runden
  bricht der Block mit einer Diagnose ab.

Die festen Startwerte der Spielprüfungen liegen außerhalb der Serie.
Ab 20000 entscheidet der Rest bei Division durch 20 vorab über die
Teilmenge. 0–15 gehören zum Training, 16–17 zur Validierung und 18–19
zum Abschlusstest. `--subset Validation` und `--subset Test` sind nur
für `collect` zulässig. Die Abschlusswerte bleiben bis zur Prüfung einer
vorher festgeschriebenen Version zurückgehalten.

## Durchsatz auf dem M2 Pro

`--workers` begrenzt die gleichzeitig laufenden Partien in
[`SelfPlay`](../Checks/SelfPlay.cs). Innerhalb einer Partie bleibt die
Reihenfolge der Simulationsschritte fest. Der Lernschritt beginnt erst,
wenn alle Partien des Blocks abgeschlossen sind. Deshalb für einen
Vergleich die Blockgröße beibehalten. Eine Änderung von `--block` kann
die gelernten Gewichte verändern.

Mit `--workers 8 --block 32` erreichte der Trainer nach der
[Optimierung der Wegsuche](Abnahme.md#wegsuche-in-trainingspartien)
34,40 Partien/s. In der Simulation brachten zehn Arbeiter gegenüber
acht bei den Trainingspartien 0,9 % mehr Durchsatz und mit den beiden
festen Modellen aus #84 zusammen 1,5 %. Wir behalten deshalb die acht
Arbeiter und 32 Partien pro Block der [Studie](../Training/study.py)
bei. Der einfache Aufruf von `run.py` verwendet vier Arbeiter und vier
Partien pro Block.

### Messung für die frühere Studie

**Für #84 wurden acht parallele Simulationen auf der CPU,
32 Partien pro Block, ein durchgehender C#-Prozess und die binäre
Übergabe gewählt.** Auf dem M2 Pro mit 16 GiB erreichte diese Einstellung
31,51 Partien/s und einen Median von 120,6 ms. Mit zwölf Arbeitern
waren es 31,72 Partien/s bei 158,7 ms. Die [Abnahme](Abnahme.md#durchsatz-des-ki-trainings)
enthält die Messreihe aus #83.
Die folgende Serie prüft die bisherige Zielwahl mit den ersten
3.072 Trainingspartien aus #30.
Sie gehört zu keiner der Trainingsphasen von #84.

```sh
offline_redoubt() {
  sandbox-exec -p '(version 1)(allow default)(deny network*)' "$@"
}
offline_redoubt dotnet build -c Release Checks -m:1 -p:UseSharedCompilation=false
for w in 8 12; do
  offline_redoubt /usr/bin/time -lp python Training/run.py train "build/83/lang-$w" \
    --games 3072 --block 32 --workers "$w" --seed 20000 --last-seed 99999 \
    --profiles Leicht Normal Schwer --device cpu
done
```

Der Prozess liest das Modell mit jedem Auftrag neu ein. Bei
`--schedule long-first` beginnen zuerst die HQ-Partien, innerhalb
beider Modi zuerst die Spiele mit zwei Computergegnern. Freie Arbeiter
übernehmen jeweils die nächste Partie. Dateinummern, Ergebnisliste,
Seitenpaare und Lernbeispiele folgen dem ursprünglichen Plan.
`--schedule ordered` vergibt auch die Arbeit in Planreihenfolge.
`--fresh-process` startet C# vor jedem Teilblock einschließlich
Ersatzpaaren und Zusatzübungen neu.

Beim Training schreibt C# standardmäßig nur die Beispiele des aktuellen
Modells als temporäre Binärdateien. Das Format `RDB1` beginnt mit diesen vier
ASCII-Zeichen. Jeder Satz enthält drei 32-Bit-Ganzzahlen für eigene Seite
(0 oder 1), Anzahl der Optionen und Auswahlindex. Es folgen der Lagewert,
fünf Wahrscheinlichkeiten und fünf Eingabezeilen mit je 24, 27 oder 48
Werten als `float32` gemäß dem Eingabeschema des Lerners. Alle Zahlen
verwenden Little Endian. Ungenutzte Plätze sind
null. Python liest höchstens eine Lerngruppe auf einmal und entfernt die
zusätzlichen Spalten bis zur größten tatsächlich angebotenen Auswahl
dieser Gruppe. Die abschließende JSON-Zeile mit dem Ergebnis wird gegen
den Blockbericht geprüft. Die Binärdateien benötigen vorübergehend mehr
Platz als komprimiertes JSON.

Für vollständige Diagnosen protokolliert `train --keep` wie `collect`
alle Beteiligten als komprimierte JSON-Zeilen. `train --transport json`
verwendet dasselbe Format und entfernt die Dateien nach dem Lernschritt.
Zum Nachspielen einzelner Fehlerfälle ein eigenes Diagnoseverzeichnis
anlegen und `series.simulate` die Aufträge aus `Games[].Result.Job` oder
`Skipped[].Job` sowie die zugehörigen Eingangsgewichte übergeben.
`Models` enthält die Kennungen zum Abgleich. Bei einem Trainingsblock
steht `current` vor dem Lernschritt unter `prior` in seiner `state.pt`,
`previous` entsprechend im vorangegangenen Block. Für `collect` gelten
die beim Aufruf angegebenen Gewichtedateien.

### Vergleich mit dem ursprünglichen Stand

Die folgenden Aufrufe verwenden die zuvor eingerichtete Python-Umgebung,
`offline_redoubt` und leere Zielverzeichnisse. `git archive` hält die
beiden Release-Ausgaben getrennt. Jeder Lauf startet mit Zufallswert 426
und den ersten 48 Seitenpaaren ab 20000. Beide Karten, Modi, Rollen,
Seiten, Eröffnungen und alle drei Profile kommen gleich häufig vor.

```sh
mkdir -p build/83/base
git archive bc6aeb8 Directory.Build.props Core Checks Training LICENSE | tar -xf - -C build/83/base
offline_redoubt dotnet build -c Release build/83/base/Checks -m:1 -p:UseSharedCompilation=false
train_redoubt_96() {
  local script=$1 folder=$2
  shift 2
  offline_redoubt /usr/bin/time -lp python "$script" train "build/83/$folder" \
    --games 96 --block 32 --profiles Leicht Normal Schwer --device cpu "$@"
}
for w in 1 4 8 12; do
  train_redoubt_96 build/83/base/Training/run.py "alt-$w" --workers "$w" --keep
done
for w in 1 4 8 12; do
  train_redoubt_96 Training/run.py "neu-$w" --workers "$w"
done
train_redoubt_96 Training/run.py diagnose --workers 8 --keep
train_redoubt_96 Training/run.py json --workers 8 --transport json
train_redoubt_96 Training/run.py reihenfolge --workers 8 --schedule ordered
train_redoubt_96 Training/run.py neustart --workers 8 --fresh-process
train_redoubt_96 Training/run.py neustart-plan --workers 8 --fresh-process --schedule ordered
offline_redoubt python Training/throughput.py build/83/diagnose \
  build/83/alt-{1,4,8,12} build/83/neu-{1,4,8,12} build/83/{json,reihenfolge,neustart,neustart-plan}
offline_redoubt python -m unittest discover -s Training -v
```

Die gesonderte Prüfung ohne Lernschritt verwendet den lokal vorhandenen
Stand aus Block 3.125 von #30. Sie dient nur der Laufzeitmessung.

```sh
offline_redoubt /usr/bin/time -lp python Training/run.py collect build/83/ohne-lernen \
  --discard --games 96 --block 32 --workers 8 --seed 20000 --profiles Leicht Normal Schwer \
  --model build/langlauf/block-0003125/weights.json
```

[throughput.py](../Training/throughput.py) verbindet beide Formate über
den neuen Diagnoselauf. Für ältere Läufe vergleicht es die SHA-256 der
komprimierten Protokolle, für binäre Läufe die `DecisionSHA256` aller
Entscheidungen einschließlich der klassischen und früheren Gegner.
Zusätzlich müssen die Aufträge, Ergebnisse mit `Trajectory`, übersprungenen
Paare, Modelle vor und nach jedem Block, Gewichtedateien und der
ONNX-Export übereinstimmen.

### Messwerte lesen

| Feld | Bedeutung |
| --- | --- |
| `Totals.Seconds` | Verstrichene Zeit der Trainingsblöcke einschließlich C#-Start, Datenaustausch, Lesen, Lernen, Sichern und Freigabe der Dateien. Die Fortschrittsanzeige teilt die abgeschlossenen Partien durch diesen Wert. |
| `WallSeconds` | Dauer des jeweiligen Aufrufs ab Initialisierung im Ereignisprotokoll. Bei Abschluss einschließlich Bericht und Export. `real` von `/usr/bin/time` umfasst auch Python-Start und Prozessende. |
| `SimulationWallSeconds` | Summe aus `StartupSeconds` bis zum Empfang des Schemas, `PlaySeconds` für die parallele Ausführung und `ExchangeSeconds` für Planung, Datenaustausch, Prüfsummen und übrige Koordination. Die erstmalige Übersetzung ausgeführter Methoden fällt in die jeweilige Phase. |
| `ReadSeconds`, `LearnSeconds`, `SaveSeconds` | Einlesen einschließlich Tensoraufbau, Lernschritt einschließlich Kontrollvergleich und Schreiben der Gewichte samt Optimiererstand. |
| `TotalMs` | Laufzeit einer Partie, im Bericht über die Partien summiert. `MedianMs` und `P95Ms` verwenden die vollständigen Partien und lineare Interpolation zwischen den sortierten Werten. |
| `SimulationMs`, `InferenceMs`, `WriteMs`, `AuditMs` | Anteile von `TotalMs` für Spielablauf, Modellbewertung, Entscheidungsprotokoll und Verlaufskontrolle. `PathsMs`, `ViewsMs` und `VisibilityMs` messen innerhalb der Simulation die Wegsuche, den Aufbau der Seitenansichten und die Sichtprüfung im gemeinsamen Gefechtsschritt. |
| `AllocatedBytes` | Insgesamt auf den beteiligten C#-Threads angeforderter verwalteter Speicher. `SimulationPeakBytes` und `TrainerPeakBytes` messen dagegen die jeweiligen Höchstwerte des residenten Speichers während der Blöcke. |
| `PeakDiskBytes`, `DiskBytes` | Größter gemessener Dateiumfang im Laufverzeichnis einschließlich temporärer Übergabe und verbleibende Dateigröße bei Abschluss. |

## Übungsheft und Vergleich

`--lesson` startet eine gesonderte Serie über `LessonBook.Open` und
`Session.Step` in der Herausforderung. Aufstellung, Spieltakt und Ende
stammen aus derselben Definition wie im Spiel. `umweg` hat keinen Gegner,
`infanteriemassenangriff` verwendet freie Trupps. Bei `wettlauf` und
`beaumont-abschnitte` sowie beim Massenangriff ist ein klassischer Gegner
voreingestellt. `--no-opponent` lässt ihn weg. Bei `train` fügt
`--exercises` pro Generation je ein Seitenpaar aus jeder angegebenen
Aufgabe hinzu. Die Varianten laufen ab 10008 durch die 24 Trainingswerte.

```sh
python Training/run.py collect build/wege --lesson umweg --version 1 --seed 10008 --side Blue --games 1
python Training/run.py collect build/wettlauf --lesson wettlauf --games 8 --subset Validation
python Training/run.py collect build/referenz --subset Validation --games 32 --block 16
python Training/run.py collect build/kandidat --subset Validation --games 32 --block 16 \
  --model build/lernen/block-0000003/weights.json
python Training/compare.py build/referenz build/kandidat --detail
```

Das Werkzeug verwendet für Übungen nur 10008–10031, 10032–10035 und
10036–10039 aus der [Aufteilung des Hefts](Erweiterungen.md#abgrenzung-zum-ki-training).
Weitere Wiederholungen einer Lage verbleiben in derselben Teilmenge.
`--checks` zählt die drei festen Prüfläufe `--zielwahl`, `--spiele` und
`--uebungsheft` gesondert. Menschliche Versuche und Bestzeiten werden
nirgends eingelesen. Übungsversuche zählen auch bei regulärem Sieg
getrennt von vollständigen Partien.

`compare.py` prüft jede Paarung gegen die klassische Referenz. Es wertet
die beobachtete Seite aus und verlangt einen unveränderten klassischen
Gegenpart. Für einen gesonderten Lauf gegen eine frühere Version kann
`collect` zusätzlich `--rival-model` erhalten. `summary.json` trennt
Ort bzw. Aufgabe, Siegmodus, Profile, Rolle, Seite und Modellgegner.
`Changes` zählt Änderungen der zuletzt beobachteten Zone je Trupp.
`IdleTicks` zählt freie Truppschritte ohne Ziel und ohne Aufgabe.
`Reached` zählt Trupps, die ihren zugewiesenen Abschnitt mindestens einmal
erreichten. `NoChoice` und `NoModel` weisen Läufe ohne zwei Zonenalternativen
bzw. ohne Modellentscheidung der untersuchten Seite aus.

## Eingabeschema 1

[TargetChoice](../Core/TargetChoice.cs) enthält Sichtseite, Rolle, Profil,
Schritt, Trupp-ID, Index der klassischen Wahl und unveränderliche Optionen.
An das Netz geht pro Option genau eine Zeile `float32[24]`. Die Optionen
folgen der Zonenreihenfolge. Falls nötig folgt der bisherige erreichbare
Zielplatz, zum Schluss Abwarten (`Zone = -1`). Abwarten lässt einen
bestehenden Auftrag weiterlaufen. Die Reihenfolge freier Trupps,
HQ-Aufgaben, Reservierungen und Sonderaufträge bleiben regelbasiert.

| Spalten ab 0 | Inhalt und Skalierung |
| --- | --- |
| 0–3 | Grabenherrschaft, delegiert, Profilindex / 2, eigene Gesundheit relativ zum Maximum |
| 4–7 | Eigene und fremde Siegpunkte / 300, dann Anzahl eigener und fremder Gebiete / 3 |
| 8–9 | Verbleibende Wertungssekunden bei konstantem Besitz, aufgerundet und durch 300 geteilt. Ohne laufende Punkteuhr gilt −1. |
| 10–11 | Geschätzte Wegzeit in Schritten / 300 und bereits vergebene Aufgaben der Zone / 10 |
| 12–15 | Eigener und fremder Besitz, aktueller Fortschritt / 40 mit Vorzeichen aus eigener Sicht, umkämpft |
| 16–19 | Sichtbare gegnerische Teilnehmer im Umkreis von fünf Feldern / 10, Trupp im Gebiet, gleiche Zone, genau bisheriger Zielplatz |
| 20–23 | Abwarten, klassische Wahl, klassische Zonenpriorität / 100, Übernahme bis zur gegnerischen Schlusswertung möglich |

Kennzeichen sind 0 oder 1. Die Wegzeit umfasst die erste mögliche Bewegung
und die Folgeschritte nach `Scenario.TravelTicks` auf dem erreichbaren Weg.
Die Schätzung berücksichtigt weder künftigen Verkehr noch Gefechtsereignisse.
Der Kern akzeptiert nur eine endliche Zahl je zulässiger Option. Bei
Gleichstand gewinnt die erste. Nach einer Änderung der Sicht, des Auftrags,
der Stufe oder des Bewerters während der Berechnung verfällt die Zuteilung.

## Eingabeschema 3

Die ersten 27 Spalten bleiben identisch mit
[Schema 2](KI-Studie.md#eingaben-und-lernschritt). Der C#-Prozess meldet
die Versionen 1, 2 und 3 beim Start getrennt. Bestehende Modelle lesen
weiter ihren bisherigen Ausschnitt. Die Versionsnummer der Übungsaufgabe
ist unabhängig vom Eingabeschema.

[TargetChoice](../Core/TargetChoice.cs) ergänzt für jede angebotene
Option folgende Werte. Kennzeichen sind 0 oder 1. Die Zählwerte für
Gefahren, Ziele und Unterstützung werden bei vier begrenzt und durch vier
geteilt. Als Bedrohung zählen sichtbare einsatzbereite Trupps, die Gebiete
einnehmen können, sowie einsatzbereite MG-Nester. Die Reichweitenprüfung
beachtet Feuersektor und Nebel. Sie schätzt die Lage bei der Planung,
ohne einen Treffer oder freie Sicht bei der Ankunft vorauszusetzen.

| Spalten ab 0 | Inhalt |
| --- | --- |
| 27–30 | Je ein Kennzeichen für Infanterie, Scharfschütze, Flammenwerfer und Pionier |
| 31–32 | Bodenreichweite geteilt durch fünf und verbleibende Zeit bis zum nächsten Schuss relativ zur Nachladezeit, begrenzt auf 0 bis 1 |
| 33–37 | Eignung zum Grabensturm, aktives Bajonett, abgelaufene Wartezeit für Handgranaten bei berechtigter Infanterie, aktiver Pionier und Verlangsamung durch Beschussdruck |
| 38–40 | Deckung am Standort, Deckung am Ziel und Anteil der Wegfelder mit Deckung |
| 41–43 | Anzahl der Bedrohungen in Reichweite des Standorts bzw. des Ziels und Ziel im Feuerbereich eines sichtbaren MG-Nests |
| 44 | Anzahl der sichtbaren Bedrohungen innerhalb der eigenen Bodenreichweite vom Ziel aus |
| 45–46 | Einsatzbereite eigene Kampftrupps oder MG-Nester, die das Ziel abdecken bzw. höchstens drei Felder entfernt stehen. Der betrachtete Trupp und Einheiten im Unterstand zählen nicht mit. |
| 47 | Anteil der Wegfelder in Reichweite mindestens einer sichtbaren Bedrohung |

Die Weganteile beziehen sich auf den bereits geprüften Weg einschließlich
Zielfeld und ohne Startfeld. Bei einem Ziel am Standort und bei Abwarten
gelten die aktuellen Standortwerte. Abwarten lässt einen laufenden Auftrag
bestehen. Die Merkmale beschreiben Fähigkeiten und die sichtbare Lage.
Die Zulässigkeit konkreter Spezialbefehle prüft weiterhin der Spielkern.

## Lernschritt und Export

Das kleine Netz verwendet eine vollständig verbundene Schicht mit
16 Tanh-Neuronen, das große zwei Schichten mit 64 und 32 Tanh-Neuronen.
Bei 48 Eingaben sind das einschließlich der beiden Ausgänge und aller
Bias-Werte 818 bzw. 5.282 lernbare Parameter.

Je Alternative ist `logit` der unnormierte Auswahlwert. Softmax
über die zulässigen Optionen liefert die Wahrscheinlichkeiten. `value`
liegt durch Tanh zwischen −1 und 1. Sein Mittel über dieselben Optionen
schätzt die Lage. Für die anfängliche Orientierung erhalten die Merkmale
klassische Wahl, Abwarten und Beibehalten Startgewichte, die mitlernen.

Bei `run.py train` spielt die aktuelle Version gegen sich selbst, die
klassische KI und ab der zweiten Generation auch gegen den vorherigen
Stand. Nur die aktuelle Version im Training zieht aus der Verteilung.
Ein eigener Startwert
`PolicySeed` je Partie trennt das Ziehen vom Spielzufall. Beim Vergleich
und bei älteren Gegnern gewinnt immer der größte Auswahlwert.
Im Diagnoseformat protokolliert das [C#-Werkzeug](../Checks/SelfPlay.cs) je Entscheidung die
projizierte Sicht samt Optionen, Auswahl und bei Modellaufrufen
Wahrscheinlichkeiten und Lagewert als komprimierte JSON-Zeilen. Erst die
letzte Zeile enthält den Ausgang. `Trajectory` ist die SHA-256 der
eigenen Positionen, Ziele, Zustände und Spielstände über die Schritte.

Sieg gibt +1, Niederlage −1 und Unentschieden 0 nach den jeweiligen
Siegregeln. Ohne reguläres Ergebnis zählt bei der Wegaufgabe die frühe
Ankunft (1 minus Anteil der verstrichenen Zeit, bei Ausbleiben −1).
Sonst zählt der Unterschied im Anteil besessener Gebiete. Heftpunkte,
Hinweise, zeitgesteuerte Befehle und Lösungen sind keine Lernsignale.
Übungen ohne tatsächliche Modellentscheidung oder Alternativen bleiben
aus dem Lernschritt heraus. Optional zieht `--switch-cost 0.05` beim
Wechsel von einem noch angebotenen Gebiet 0,05 von der Rückmeldung ab.
Standard ist 0.

[PyTorch](../Training/learn.py) gewichtet die Entscheidungen je lernender
Seite und Partie, multipliziert die negative Log-Wahrscheinlichkeit der
gewählten Aktion mit dem Vorteil gegenüber der Lageschätzung und ergänzt
den halben quadratischen Schätzfehler. Ein Adam-Schritt pro Block
aktualisiert alle Schichten. `state.pt` enthält Gewichte, Optimierer,
Zufallszustand, vorherige Version, Serienposition und den Verweis auf
die gesicherte Konfiguration samt Aufteilung. `weights.json` dient der
C#-Simulation. Das Werkzeug prüft Wahrscheinlichkeiten und Lagewerte
während des Lernens gegen die protokollierten C#-Werte.

`candidate.onnx` verwendet Opset 17 mit `options[N,24]` bei Schema 1
oder `options[N,27]` bei Schema 2 bzw. `options[N,48]` bei Schema 3 und zwei Ausgaben
der Länge N. `candidate.json` enthält Prüfsumme, Schema, Konfiguration,
Herkunft, Rechte und Vergleichswerte. `LICENSE` liegt daneben. Für 32
feste Eingabezeilen prüft ONNX Runtime auf der CPU beide Ausgaben gegen
PyTorch. Die absolute Fehlerschranke beträgt jeweils 0,00002. Diese Datei
ist ein Prüfkandidat. Die Freigabe erfordert die Vergleichsprüfung aus #30.

## Modell im Spiel prüfen

Die App braucht weder Python noch Internet. Der gewöhnliche Export enthält
kein Modell. Für eine lokale Prüfung die Variable `RedoubtModel` nur beim
Export setzen. Sie bezeichnet einen absoluten Pfad. MSBuild bettet daraus
ausschließlich `candidate.json` und `candidate.onnx` ein. Die zwei Ausgaben
gehören in getrennte Verzeichnisse. Auf macOS werden die Command Line Tools
für das Kompilieren der eigenen [Metal-Anbindung](../Inference/Metal.mm)
benötigt. Nach der ersten Paketinstallation genügen die lokalen Werkzeuge.

```sh
mkdir -p build/mit build/ohne
dotnet run -c Release --project InferenceChecks -- build/lernen --metal
RedoubtModel="$PWD/build/lernen" godot --headless --path Game --export-release macOS ../build/mit/Redoubt.app
godot --headless --path Game --export-release macOS ../build/ohne/Redoubt.app
codesign --verify --deep --strict build/mit/Redoubt.app
codesign --verify --deep --strict build/ohne/Redoubt.app
sandbox-exec -p '(version 1)(allow default)(deny network*)' build/mit/Redoubt.app/Contents/MacOS/Redoubt -- --ki-test --modell
sandbox-exec -p '(version 1)(allow default)(deny network*)' build/ohne/Redoubt.app/Contents/MacOS/Redoubt -- --ki-test
python3 InferenceChecks/measure.py build/mit/Redoubt.app build/bildzeiten
```

Für einen reinen CPU-Test in C# `--metal` weglassen. Der Exporttest nutzt
`user://ki-test.cfg` getrennt von den Spieleinstellungen in `user://ki.cfg`.
Für eine neue Messreihe ein leeres Verzeichnis verwenden. Das Skript startet
die App seriell mit `--benchmark --macbook --kompakt --front --vergleich`
und `--ki=aus`, `--ki=cpu` oder `--ki=gpu`. `--pozieres` wählt den zweiten Ort.
`--referenz` berechnet die Modellantwort, übernimmt aber immer die klassische
Wahl. So bleiben Kamera, Spielschritte und Entscheidungen gleich.
`--serre` misst den Massenangriff, `--frei` löst die Zugbindung.

Die [CPU-Sitzung](../Inference/OnnxCpu.cs) überprüft Namen, Datentypen,
Dimensionen und eingebettete Metadaten nach der Prüfung des Manifests
und der Dateiprüfsumme. Die CPU steht auch bei GPU-Wahl bereit.
[MetalNetwork](../Inference/MetalNetwork.cs) liest die vier oder sechs
Gewichtsfelder direkt aus demselben ONNX. Die SHA-256 des Graphen mit genullten Feldern
bindet die Bytepositionen an das mit PyTorch 2.6 exportierte Layout.
Ändert sich die Serialisierung, bleibt die CPU aktiv, bis Layout,
Rechenvorschrift und Vergleich geprüft sind. Der Selbsttest vergleicht
beide Ausgaben für 32 feste Eingaben einschließlich eines Gleichstands
bei höchstens 0,00002 absoluter Abweichung. Das Spiel wertet nacheinander
die aktuell reservierbaren Ziele aus. Bei Gleichstand zählt die erste Option.

Die [C#-Anbindung](https://onnxruntime.ai/docs/get-started/with-csharp.html)
und die nativen macOS-Bibliotheken stammen aus
[Microsoft.ML.OnnxRuntime 1.23.2](https://www.nuget.org/packages/Microsoft.ML.OnnxRuntime/1.23.2)
und dem zugehörigen Managed-Paket. Microsoft stellt sie unter MIT bereit.
`Inference.csproj` bettet die übereinstimmenden Lizenztexte und
Dritthinweise des Pakets aus `LICENSE` und `ThirdPartyNotices.txt` ein.
Im Hauptmenü stehen sie unter **Lizenzen**. Dort und in den
[Drittanbieterhinweisen](../THIRD_PARTY_NOTICES.md#quellcode-unter-der-mozilla-public-license-20)
findest du den Quellcode der eingebundenen Eigen-Version.
Die eigenen Quellen und lokalen Modellgewichte unterliegen der
[Projektlizenz](../LICENSE).

## Vorab festgelegte Prüfung für #30

Die 100.000 Spiele laufen mit dem oben dokumentierten CPU-Aufruf,
vier Arbeitern und 3.125 Blöcken. Die Partien im Probelauf und im
Übungsheft zählen separat. Die Blöcke 1.563 und 3.125 dienen als früherer
Stand und fest vorgesehener Kandidat. Vor der Abschlussprüfung die
Modellkennung und den SHA-256 festhalten. Keine Auswahl mit Testwerten.

- Pro Kombination aus Ort, Modus, Profil und Rolle die ersten 100 Testwerte
  ab 20018 mit beiden Seiten spielen. Nur die beobachtete Seite ersetzen.
  Den bisherigen Planer und den früheren Stand jeweils unter gleichen
  Bedingungen vergleichen. Siege, Dauer, Endstände und deren Streuung je
  Seite ausweisen. Als Unsicherheit das 95-%-Intervall der gepaarten
  Differenzen mit 10.000 Bootstrap-Stichproben über Startwerte angeben.
  Seitenpaare zusammenlassen, Startwert für die Stichproben ist 426.
- Beim Computergegner mindestens drei Prozentpunkte mehr Siege als
  klassisch und eine positive untere Intervallgrenze verlangen. Pro Ort,
  Modus, Profil und Seite höchstens fünf Prozentpunkte Verlust zulassen.
- Für freie eigene Trupps mindestens 10 % weniger Wechsel pro 1.000 freien
  Truppschritten bei gesicherter Verbesserung verlangen. Leerlauf darf
  höchstens einen Prozentpunkt steigen, Ankünfte höchstens 5 % sinken
  und die Siegquote höchstens zwei Prozentpunkte verlieren. Dieselben
  Grenzen je Karte und Seite prüfen. Manuelle Eingriffe aus menschlichen
  Versuchen getrennt ausweisen. Ohne Messung keine Aussage zur Entlastung.
- Die drei variablen Übungen `umweg`, `wettlauf` und
  `infanteriemassenangriff` ohne Zugbindung in Version 1 mit 10036–10039
  prüfen. Kein Rückgang gelöster Aufgaben pro Seite, höchstens 5 % mehr
  Zeit bei beidseits gelösten Aufgaben. Die sechs festen Schutz- und
  Sichtprüfungen bleiben verpflichtend. Ein übergangener Befehl, eine
  unzulässige Wahl oder ein Informationsvorteil schließt die Freigabe aus.
  Gleiches gilt bei fehlender Trennung der Schwierigkeitsstufen.
- Für jede Rolle getrennt entscheiden. Solange der Nachweis einschließlich
  der Exporttests mit der festgeschriebenen Datei fehlt, bleibt die
  klassische Planung die Vorgabe. Ein Prüfkandidat ist keine Freigabe.

## Abschlussprüfung wiederholen

Die [Abnahme](Abnahme.md#auswertung-von-100000-trainingspartien--15-dezember-2026)
enthält die Entscheidung für beide Rollen. Die Gewichte und Einzelprotokolle
bleiben lokal. Mit den gespeicherten Trainingsblöcken und der oben
eingerichteten Python-Umgebung lässt sich die komplette Prüfung in einem
eigenen Verzeichnis ausführen. Für den Originalvergleich stammten
`Training/run.py`, `Checks` und `Core` gemeinsam aus dem eingefrorenen
Stand `2c4b3bf`. Die folgenden Befehle verwenden den aktuellen Build
und ein neues Ausgabeverzeichnis.

```sh
dotnet build -c Release Checks
sandbox-exec -p '(version 1)(allow default)(deny network*)' python Training/evaluate.py \
  build/langlauf build/auswertung-neu --collect Training/run.py --decisions
python -m unittest discover -s Training -v
```

Ohne `--collect Training/run.py` liest [evaluate.py](../Training/evaluate.py)
die fertigen Läufe aus dem angegebenen Verzeichnis. Für die ursprüngliche
Messreihe lautet der Aufruf `python Training/evaluate.py build/langlauf build/auswertung-30`.
Der Vergleich prüft die Modellkennungen, die Versionen
der Simulation und die vollständige Reihenfolge aller Paarungen. Ein
ausgefallenes Paar darf in dieser Prüfung nicht nachrücken. Es gibt vier
Reihen zu je 4.800 Partien und sechs Übungsreihen zu je acht Versuchen.
Die zusätzlichen Einzelprotokolle für `--decisions` liefern die Zahl der
Wechsel bei weiterhin angebotener bisheriger Zone nach der Definition von
`--switch-cost`. Das ist ein Hinweis auf vermeidbare Wechsel. Ob die
bisherige Aufgabe noch sinnvoll war, lässt sich daraus allein nicht ablesen.

In [KI-Vergleich.csv](KI-Vergleich.csv) steht jede Zeile aus Sicht der
beobachteten Seite. `klassisch`, `frueher` (Block 1.563) und `kandidat`
(Block 3.125) spielen gegen die klassische KI. `direkt` setzt den
Kandidaten gegen Block 1.563 ein. `S` und `U` zählen Siege und
Unentschieden. `Eigen` und `Gegen` sind die mittleren verbleibenden
HQ-Lebenspunkte bzw. Siegpunkte. Zusammenfassungen über beide Modi lassen
diese Spalten frei. `SD` bezeichnet die Stichprobenstandardabweichung.

Die Differenzen beziehen sich auf die klassische Referenz. In der
Direktbegegnung ist nur die Differenz der Siegquoten beider Kontrahenten
angegeben. Siegquote und Leerlauf stehen in Prozentpunkten, Wechsel
je 1.000 freie Truppschritte, Ankünfte je Partie und Spielzeit in Sekunden.
`P025` und `P975` begrenzen das 95-%-Intervall. Je Stichprobe zieht NumPy 2.5.5
mit `default_rng(426)` 100 Startwerte mit Zurücklegen. Alle zugehörigen
Seiten, Karten, Profile und Vergleichsläufe erhalten dasselbe Gewicht.
Die Raten werden aus den Summen jeder Stichprobe neu berechnet.

Für die zusätzlichen Regeltests akzeptiert `Checks` nach `--liga 25`,
`--spiegel 50`, `--autonomie 20`, `--eingriffe 10`, `--wechsel 12` und
`--spiele` jeweils `--modell build/langlauf/block-0003125/weights.json`.
Ohne Zusatz gelten die bisherigen klassischen Aufrufe. In der Liga
wechselt nur das stärkere Profil, beim Spiegel je Durchgang eine Seite.
Der Modellspiegel spielt deshalb jede Lage zweimal. Bei Autonomie,
Eingriffen und Wechseln erhält nur die Spielerseite das Modell.
Die Bilanz von `--autonomie` zählt wie bisher die Siege des Computers.
