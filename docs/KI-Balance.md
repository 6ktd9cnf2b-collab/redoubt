# Seitenbalance und Spielstärke an der Somme

## Ergebnisse unter Standardregeln

Auf denselben 300 Startwerten hielten [vorher](KI-Balance-Vorher.csv)
2 von 12 Paarungen das Seitenziel ein und 4 von 8 das Stufenziel.
Mit der [neuen Planung](KI-Balance.csv) erreichen **12 von 12** und
**8 von 8** die jeweiligen Ziele. In Pozières gewann Blau auf Normal im
HQ-Gefecht zuvor keine der 300 Partien, jetzt 153. Auf Schwer in der
Grabenherrschaft am selben Ort stieg die Zahl von 8 auf 144.

Die ersten drei Spalten mit Quoten zeigen Siege von Blau bei gleicher
Stufe. Die beiden letzten zeigen die Siege der höheren Stufe über beide
Seiten. Für die Grenzen zählen die ungerundeten Werte.

| Ort und Modus | Leicht | Normal | Schwer | Normal gegen Leicht | Schwer gegen Normal |
| --- | ---: | ---: | ---: | ---: | ---: |
| Beaumont-Hamel · HQ | 50,3 % | 49,0 % | 55,7 % | 99,3 % | 80,3 % |
| Beaumont-Hamel · Graben | 47,0 % | 47,7 % | 52,7 % | 99,0 % | 84,2 % |
| Pozières · HQ | 50,0 % | 51,0 % | 49,3 % | 89,8 % | 93,3 % |
| Pozières · Graben | 47,0 % | 51,7 % | 48,0 % | 85,2 % | 81,5 % |

Beide Seiten gewinnen bei gleicher Stufe zwischen 44,3 und 55,7 %.
In den 3.600 Partien gab es drei Remis. Normal gewann 2.240 von 2.400
Partien gegen Leicht (93,3 %), Schwer 2.036 von 2.400 gegen Normal
(84,8 %). Der größte Unterschied zwischen den Seiten bleibt im HQ-Gefecht
in Beaumont-Hamel. Dort gewann Schwer gegen Normal als Blau 294 von 300
Partien und als Gold 188 von 300. Die 70-Prozent-Grenze bezieht sich
auf beide Seiten zusammen.

Die kürzeren Reihen aus der [bisherigen Prüfung](KI-Training.md#prüfung-je-kombination)
bestätigen die Richtung. In Pozières gewann Blau bei `--spiegel 40`
auf Leicht 17 statt 39, auf Normal 20 statt 9 und auf Schwer 23 statt 0
von 40 Grabengefechten. Bei `--liga 10` gewann Schwer gegen Normal
33 statt 29 von 40 HQ-Gefechten und 35 statt 18 von 40 Grabengefechten.
Diese Partien sind in der Tabelle nicht enthalten.

## Siege gegen die klassische KI

Die neue KI gewann **19.060 von 19.200 Partien (99,27 %)**. Alle
[96 Kombinationen](KI-Balance-Referenz.csv) erreichten die geforderten
90 %. Die niedrigste Quote lag bei **92 %**. Blau gewann in Pozières
auf Leicht unter Standardregeln 184 von 200 HQ-Gefechten. Sechs der
19.200 Partien endeten unentschieden.

| Regeln | Siege | Niedrigste Einzelquote |
| --- | ---: | ---: |
| Standard | 4.754/4.800 | 92,0 % |
| MG-Sektoren | 4.770/4.800 | 94,5 % |
| MG-Sektoren und schwaches Wetter | 4.771/4.800 | 96,0 % |
| MG-Sektoren und Durchgänge | 4.765/4.800 | 95,0 % |

Der direkte Vergleich auf den [früheren 100 Startwerten](KI-Training.md#prüfung-je-kombination)
ergab 9.528 von 9.600 Siegen (99,25 %), acht weniger als mit den festen
Eröffnungen (9.536). Auch in dieser zweiten Reihe lagen alle 96 Fälle
über der Grenze. Den niedrigsten Wert erzielte Blau auf Schwer in der
Grabenherrschaft in Pozières mit 92 von 100 Siegen. Bei den 7.200
Partien mit MG-Sektoren stimmten sämtliche aufgezeichneten Messwerte
mit der damaligen Reihe überein.

## Was die Reihen prüfen

Für den Stufenvergleich gelten die regulären Karten aus
[`Somme.Maps` und `Somme.TrenchMaps`](../Core/Scenario.cs).
Beaumont-Hamel und Pozières zählen getrennt, jeweils im HQ-Gefecht und
in der Grabenherrschaft. Alle Partien verwenden die normale Simulation.
Blau plant vor Gold. Unentschieden zählen als Partien ohne Sieg.

| Prüfung | Umfang | Ziel |
| --- | ---: | --- |
| Gleiche Stufen unter Standardregeln | 12 Paarungen mit je 300 Partien | Blau und Gold gewinnen jeweils 40 bis 60 % |
| Benachbarte Stufen unter Standardregeln | 8 Paarungen mit je 600 Partien | Die höhere Stufe gewinnt über beide Seiten mindestens 70 % |
| Gegen die klassische KI derselben Stufe | 96 Fälle mit je 200 Partien | Die neue KI gewinnt in jedem Fall mindestens 90 % |

Beim Vergleich der Stufen spielt das stärkere Profil auf jedem Startwert
einmal Blau und einmal Gold. Die [Einzelquoten nach Seite](KI-Balance.csv)
zeigen, wie sich die Siege verteilen. Gegen die [klassische Planung](KI-Training.md#spielstärke-des-computergegners)
zählen zusätzlich drei Regelsätze mit MG-Sektoren, allein, mit schwachem
Wetter oder mit Durchgängen. Für diesen Vergleich wechselt nur die
geprüfte Seite zur neuen Planung. Die [96 Einzelwerte](KI-Balance-Referenz.csv)
stehen in derselben Reihenfolge wie in der [früheren Messreihe](KI-Siegquoten.csv).

## Entscheidungen der KI

Für die [Eröffnung](../Core/Opening.cs) kamen unterschiedliche
Kasernenstandorte, Zugstärken und Trupparten, ein sofortiger HQ-Vorstoß
und vorübergehende Schwerpunkte an A, B oder C infrage. Unter Standardregeln
variiert die KI in 13 der 24 Kombinationen aus Ort, Modus, Seite und Stufe
zwischen zwei Plänen. Ein eigener Zufallsstrom liefert pro Seite
eine Ziehung. Die Auswahl der Eröffnung erhält weder den Startwert
noch die Wahl oder die Stufe des Gegners. Kosten, Sicht, Einheitenwerte, Entscheidungsabstände
und die Zufallsfolgen für Gefechte bleiben gleich.

In der Grabenherrschaft prüft der [Feldplaner](../Core/FieldPlanner.cs)
bei Standardregeln, wo ein Angriff feststeckt. Dafür müssen mindestens
zwei Verteidiger an einem gegnerischen Graben sichtbar sein. Eigene
Kräfte sind dort in der Nähe oder ein Zug hat den Auftrag, den Graben
einzunehmen. Sobald die eigene Einnahme vorankommt, setzt die KI
die Wartezeit zurück.

Nach sechs Sekunden auf Schwer oder zwölf Sekunden auf Normal sucht
die KI einen anderen Abschnitt mit weniger beobachteten Verteidigern.
Dabei zählen auch die bis zu acht Sekunden alten Sichtmeldungen.
Eine begonnene Einnahme und die Möglichkeit, dem Gegner einen Graben
abzunehmen, erhöhen den Wert des Ziels. Die normale Planung verteilt
freie Trupps und Züge und prüft dafür die Wege und bestehenden Aufträge.
Der Schwerpunkt endet nach spätestens 20 Sekunden, bei Erfolg, bei Gefahr
für einen eigenen Graben oder sobald am Ziel mindestens so viele Gegner
sichtbar sind wie ursprünglich an der festgelaufenen Front.

Diese Änderungen betreffen den Computergegner. Die Autonomie eigener
Trupps, Kampagnen, Übungen, Wechselnde Front und das direkte Duell
behalten ihren Ablauf. Für ältere lokale Aufzeichnungen gilt weiterhin
die gespeicherte [Regelversion](Erweiterungen.md#verdun-und-lokale-spielstände).

## Nachprüfen

Die Auswahl verwendete Trainingsstarts mit Rest 0 bis 15 modulo 20
und Validierungsstarts mit Rest 16 oder 17. Die folgenden Startwerte mit
Rest 18 oder 19 waren für die Abschlussprüfung reserviert. Auf 1000018
und 1000019 folgen 1000038 und 1000039. Jede Paarung erhält dieselben
Startwerte. Für den Vergleich mit den festen Eröffnungen diente der
Spielkern aus `c1b2130` mit der neuen Messroutine.
Eine Wiederholung der ersten 20 Startwerte über alle 28 Seiten- und
Stufenpaarungen reproduzierte in 560 von 560 Partien Ergebnis und
Endschritt.

Die lokalen Einzelpartien und Messprotokolle liegen unter
`build/ki-balance-c1b2130/`. Die Unterordner `hq/` und `lab/` enthalten
die Versuche zur Auswahl der Eröffnungen.

```sh
dotnet build -c Release Checks
checks=Checks/bin/Release/net10.0/Checks.dll
mkdir -p build
dotnet "$checks" --balance 1000018 300 > build/balance.csv
python3 Checks/balance.py build/balance.csv 1000018 300
dotnet "$checks" --eroeffnungen 1000018 200 --alle-varianten > build/klassisch.csv
python3 Checks/eroeffnungen.py build/klassisch.csv 1000018 200
python3 -m unittest Checks.test_balance Checks.test_eroeffnungen
```

Die Auswertungen prüfen die Vollständigkeit jeder Paarung und weisen
Duplikate und offene Partien zurück. Sie liefern Status 0 bei Erfüllung
aller Grenzen, 1 bei einem verfehlten Ziel und 2 bei ungültigen Daten.
Die Quoten beschreiben die gemessenen KI-Partien. Einzelne Startwerte
und kürzere Serien können abweichen. Die Reihen erlauben keine Aussage
über Siege gegen Menschen.
