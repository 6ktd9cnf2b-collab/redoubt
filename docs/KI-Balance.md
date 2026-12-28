# Seitenbalance und Spielstärke an der Somme

## Beaumont-Hamel bei schwachem Wetter

Im HQ-Gefecht mit MG-Sektoren und schwachem Wetter erkennt Gold auf
Normal den direkten Vorstoß durch die Lücke zwischen A und B früher.
In [600 Partien gegen Blau auf Schwer](Spielreview/HQWache-Fest.csv)
stand jedes Mal vor dem ersten Schaden am HQ mindestens ein
einsatzbereiter Wachtrupp innerhalb von vier Feldern um das Gebäude.
Auf denselben Startwerten ohne diese Reaktion gelang das kein einziges Mal.
In 558 Fällen kam sogar der erste Wachauftrag erst nach dem ersten Schaden.

Die beiden [Eröffnungen](../Core/Opening.cs) von Gold reagieren in den
ersten 40 Sekunden auf einen sichtbaren, einsatzbereiten Gegner mit
Einnahmefähigkeit. Er muss mindestens bis zur Spalte von B vorgedrungen
sein und sich im fünf Felder breiten Korridor vor dem HQ befinden.
Kontakte im Umkreis von sechs Feldern um B zählen dafür nicht.
Die [Verteidigung](../Core/Strategy.cs) besetzt mit freien Trupps bis zu
zwei Wachplätze einschließlich bereits anwesender Kräfte. Der Rückweg
dauert länger als der Sichtkontakt. Daher gilt der letzte beobachtete
Durchbruch für 20 Sekunden. Eine unmittelbar gemeldete Bedrohung des HQ
hat Vorrang. Startaufstellung, eigene Truppautonomie, klassische KI,
Kampagnen, Grabengefechte und Duelle bleiben unverändert.

### Gegenprobe mit zwei festen Eröffnungen

| Gold auf Normal gegen den Vorstoß auf Schwer | Erster Startwert | Siege ohne frühe Wache | Siege mit früher Wache |
| --- | ---: | ---: | ---: |
| Zwölf Infanterietrupps | 3300018 | 0 / 300 | 112 / 300 |
| Acht Infanterie- und vier Scharfschützentrupps | 3310018 | 27 / 300 | 36 / 300 |

Auf den [Teststarts](../Checks/OpeningChecks.cs) 3100000 und 3100002
sieht Gold den blauen Scharfschützentrupp in Schritt 124 bei (41,12).
Er verschwindet und ist ab Schritt 133 bei (44,12) hinter der Spalte
von B wieder sichtbar. Von den drei frei einsetzbaren Trupps gehen
Infanterie und Scharfschützen zurück zum HQ. Der Flammenwerfertrupp
setzt seinen Angriff fort.

In den 600 Partien erfolgt der erste Wachauftrag in Schritt 135 statt
215. Die Wache erreicht das HQ zwischen Schritt 219 und 227. Der erste
Schaden tritt frühestens in Schritt 243 auf. Beide Eröffnungen
erreichen das [vorgeschlagene Ziel](Spielreview/ViertePruefung.md#nächste-schritte)
von mindestens 15 Siegen je 300 Versuchen. Es gab kein Remis. Beim
gemischten Zug ist der Unterschied mit neun zusätzlichen Siegen gering.

Auf Normal gegen Normal gewinnt Blau in den vier getrennten Paarungen
151, 164, 67 und 53 von je 300 Partien. In der zweiten Paarung
gab es ein Remis. Beide Seiten bleiben über dem Ziel von 10 % je Paarung.

Bei [freier Auslosung](Spielreview/HQWache-Los.csv) gewinnt Gold auf
Normal gegen Blau auf Schwer 75 von 300 Partien. Ohne die frühe Wache
waren es auf denselben Starts 19. Schwer gewinnt gegen Normal als Blau
225 und als Gold 243 Partien. Das ergibt 78 % über beide Seiten.
Normal gewinnt gegen Leicht als Blau 214 und als Gold 285 Partien
(83,2 % insgesamt). Auf Normal gegen Normal stehen 133 Siege von Blau
und 167 von Gold. Gold auf Normal gewinnt gegen die klassische KI
derselben Stufe alle 300 Partien. Diese Messungen gelten für die
genannten Computergegner.

### HQ-Wache nachprüfen

Für die Auswahl liefen kleine Vergleiche ab 3100000 mit Resten 0 bis 15
modulo 20. Blieb die Warnung 15 Sekunden gültig, traf die Wache in
26 von 64 Partien vor dem ersten Schaden ein. Bei 20 Sekunden waren es alle 64,
bei 25 Sekunden 60. Bei der Validierung ab 3200016 mit Resten 16 und
17 gewann Gold gegen Schwer 41 und 14 von je 120 Partien. Beim ersten
Plan gab es ein Remis. Die Schlussprüfung nutzt pro Paarung einen
eigenen Block mit den Resten 18 und 19.

Das erste Zeichen bezeichnet Blau, das zweite Gold. `s`, `n` und `l`
bezeichnen Schwer, Normal und Leicht mit regulärem Los, `c` die klassische
Planung auf Normal. `0` und `1` wählen auf Normal das Los 0 bzw. 99.
Die letzten drei Spalten der CSV zählen bei Blau auf Schwer die Schritte
bis zum ersten HQ-Schaden, Wachauftrag und Eintreffen einer Wache.
Ein Schritt entspricht 0,25 Sekunden. −1 bedeutet fehlende Beobachtung.

[HQWache.cs](Spielreview/HQWache.cs) in eine eigene Kopie von `Core`
mit Projektdatei und `Network` legen. `--vorher` schaltet allein die
frühe Reaktion aus. In dieser Kopie ausführen.

```sh
dotnet build Core.csproj -c Release -p:OutputType=Exe
dotnet bin/Release/net10.0/Core.dll 3200016 120 s0 > Validierung-0.csv
dotnet bin/Release/net10.0/Core.dll 3200016 120 s1 > Validierung-1.csv
dotnet bin/Release/net10.0/Core.dll 3300018 300 s0,s1,00,01,10,11 > HQWache-Fest.csv
dotnet bin/Release/net10.0/Core.dll 3300018 300 s0,s1 --vorher > Fest-Vorher.csv
dotnet bin/Release/net10.0/Core.dll 3400018 300 sn,ns,nn,ln,cn,nl > HQWache-Los.csv
dotnet bin/Release/net10.0/Core.dll 3400018 300 sn --vorher > Los-Vorher.csv
```

### Frühere Messungen vor der HQ-Wache

Im HQ-Gefecht mit MG-Sektoren gewinnen auf Normal die beiden Seiten bei
frei ausgelosten Eröffnungen 147 und 153 von 300 Partien ab 3000018.
Bei [vier festen Paarungen](Spielreview/Gegenwehr.md) gewinnt die jeweils
schwächere Seite mindestens 70 von 300 Partien. Gegen Leicht erreicht
Normal als Blau 232 Siege und als Gold 283. Der Seitenwechsel macht
hier weiterhin einen Unterschied. Die neuen Pläne betreffen nur diese
eine Kombination aus Ort, Modus, Regeln und Stufe.

**Stand vor der Prüfung der vier Paarungen.** Im HQ-Gefecht mit
MG-Sektoren gewinnt Normal auf den 300 Starts ab
1700018 gegen Leicht als Gold jetzt 288 statt 158 Partien. Blau bleibt
bei 289 Siegen. Auf 300 neuen Starts ab 2400018 erreicht Normal als
Blau 280 und als Gold 293 Siege. Die [Auswahl und Gegenproben](Spielreview/Beaumont.md)
zeigen die getrennte Wirkung von Zugbesetzung, Kasernenstandort und
Zielgewicht sowie die geringere Siegquote gegen die klassische KI.
Für die Ergebnisse des vorigen Stands gelten die folgenden Abschnitte.

Für den getrennten Versuch auf Schwer mit MG-Sektoren ohne Wetter
vergleicht `--planfolge` 200 Partien in beiden Planungsreihenfolgen.
Die [Spur der 47 Siegerwechsel](Spielreview/Beaumont.md#alle-47-siegerwechsel)
erklärt, wie bei gleichzeitigem Kasernenbau die Reihenfolge der
Ausbildung und später die Verteilung von Zufallswerten wechseln kann.

## Eröffnungen mit MG-Sektoren

Das [erste Spielreview](Spielreview.md#was-die-ki-vergleiche-messen)
zeigte in Beaumont-Hamel auf Schwer eine Lücke im HQ-Gefecht. Blau
gewann mit MG-Sektoren 194 von 200 Partien gegen die klassische Gold-KI
und keine gegen die aktuelle. Deshalb vergleichen wir die neuen
[Eröffnungen](../Core/Opening.cs) für alle drei Regelsätze mit MG-Sektoren
sowohl untereinander als auch mit der klassischen Referenz.

**Ergebnis.** Auf 300 Startwerten ab 1700018 gewann Blau in diesem
HQ-Gefecht 156 Partien und Gold 144. Gegen Normal gewann Schwer
440 von 600 Partien, davon 180 als Blau und 260 als Gold. In der
[gesamten Reihe](Spielreview/Balance-1700018.csv) mit 33.600 Partien
und 24 Remis erreichten beide Seiten in allen 48 Paarungen auf
gleicher Stufe 40 bis 60 %. In allen 32 Vergleichen benachbarter
Stufen erreichte die höhere Stufe über beide Seiten mindestens 70 %.
Davon entfallen 36 bzw. 24 Vergleiche auf die drei MG-Varianten.

Die [klassische Gegenprobe](Spielreview/Referenz-MG.csv) ergibt
18.955 von 19.200 Siegen (98,72 %), 105 weniger als zuvor.
Alle 96 Einzelquoten bleiben bei mindestens 92 %. Unter Standardregeln
stimmen Ergebnis und Endschritt auf den früheren Startwerten ab
1000018 in 8.400 direkten Vergleichen und 4.800 Partien gegen die
klassische KI mit dem Archiv überein.

Der Stufenvergleich kann große Seitenunterschiede verdecken. In
Beaumont-Hamel im HQ-Gefecht mit MG und Wetter gewann Normal gegen
Leicht 289 von 300 Partien als Blau und 158 als Gold. In einer zweiten
Reihe ab 2000018 waren es 296 und 157. Die hohe Gesamtquote gilt für
einen Seitenwechsel.

**Standort und Besetzung getrennt prüfen.** Im HQ-Gefecht mit MG-Sektoren
auf Schwer legt Gold den Schwerpunkt zunächst auf A und bestellt zwölf
Infanterietrupps. Bei unveränderten sechs Flammenwerfertrupps auf Blau
gewann Blau mit Kasernenfokus (7,6) keine der 80 Trainingspartien, mit
Fokus B alle 80. Eine gleichmäßige Mischung ergab 40 Siege. Die gewählte
Eröffnung sagte in dieser Stichprobe bereits den Sieger voraus.

Deshalb bleibt der Fokus für Blau in diesem Fall bei (7,6).
Mit derselben Priorität für A und denselben 64 Trainingsstarts ab
1720000 brachten drei Infanterie- und drei Flammenwerfertrupps 28 Siege,
vier und zwei brachten 33, fünf und einer 26. Der mittlere Plan gewann
auch alle 64 Partien gegen die klassische KI. Auf 240 Validierungsstarts
ab 1730016 und 1740016 gewann er 121 Partien gegen die aktuelle KI
derselben Stufe, bei einem Remis. Mit Durchgängen kommt in einem Viertel
der Ziehungen ein zweiter Plan mit Fokus A, zwei Infanterie- und vier
Flammenwerfertrupps hinzu.

Die Versuche unter `build/review-58667fe/` verwenden für die Auswahl
Reste 0 bis 15 und für die Validierung 16 und 17 modulo 20.
Die Kontrollreihen heißen `einfluss` (ab 1690000), `kampf2`,
`pruef46`, `pruef46b` und `gegencheck`. Die erste Spalte der lokalen
Versuchsdateien kennzeichnet Karte, Modus und Regeln. Für die Schlussprüfung
gelten die regulären Befehle mit den reservierten Resten 18 und 19.

Die Reihe ab 1700018 diente auch der Fehlersuche. Für drei Änderungen
an den Plänen wurden alle betroffenen Paarungen neu gespielt. Das
waren 3.000 Partien im direkten Vergleich und 1.000 gegen die klassische
KI. Die Wiederholungen verwenden die Spiellogik aus
[`OpeningSeries`](../Checks/OpeningSeries.cs). Karte, Modus, Stufen
bzw. Seite, Startwert und Regeln ordnen jede Partie eindeutig zu.
Nach jedem Stand bestätigte der vollständige Aufruf mit den ersten 20
Startwerten Ergebnis und Endschritt aller 2.240 direkten Vergleiche.
Für die nachgebesserten Fälle folgen unten unabhängige Kontrollen.

**Grabenherrschaft auf Leicht.** In Beaumont-Hamel bestellt Gold bei
MG-Sektoren allein und mit Durchgängen entweder vier Infanterie- und
zwei Scharfschützentrupps oder jeweils die doppelte Zahl. Bei gleicher
Stufe gewann Blau mit dieser Mischung in der Validierung 57 bzw. 54
von 120 Partien ab 1820016. Die Wettervariante behält den kleineren Zug.

**Pozières auf Schwer mit MG-Sektoren und schwachem Wetter.**
In der Grabenherrschaft erreichte Gold im ersten Entwurf genau 120
Siege in 300 Partien, bei einer zusätzlichen Kontrolle nur 113.
Ein Versuch ab 2010000 hielt Standort und Trupps konstant und änderte
für Gold nur die Priorität von B. Mit einem Zuschlag von 30 gewann Blau
20 von 64 Partien, mit 55 waren es 34. Gold nutzt den kleineren Zuschlag
jetzt in 30 % der Ziehungen. In der Validierung ab 2030016 gewann Blau
47 von 96 Partien. Gold gewann 85 von 96 gegen Normal und 96 von 96
gegen die klassische KI.

**Unabhängige Kontrollen.** Jeder Satz enthält
300 neue Startwerte. Bei gleicher Stufe zählen Siege von Blau und Gold.
Im Stufenvergleich stehen erst die Siege der höheren Stufe als Blau,
dann als Gold. Remis zählen zum Umfang.

| Ort, Modus und Startwert | Regeln | Gleiche Stufe | Blau / Gold / Remis | Höhere Stufe | Siege über beide Seiten |
| --- | --- | --- | ---: | --- | ---: |
| Beaumont-Hamel · HQ ab 1800018 | MG | Schwer | 166 / 133 / 1 | Schwer gegen Normal | 181 + 249 = 430/600 |
| Beaumont-Hamel · HQ ab 1800018 | MG und Durchgänge | Schwer | 164 / 136 / 0 | Schwer gegen Normal | 217 + 261 = 478/600 |
| Beaumont-Hamel · Graben ab 1900018 | MG | Leicht | 166 / 134 / 0 | Normal gegen Leicht | 289 + 300 = 589/600 |
| Beaumont-Hamel · Graben ab 1900018 | MG und Durchgänge | Leicht | 163 / 137 / 0 | Normal gegen Leicht | 296 + 300 = 596/600 |
| Pozières · Graben ab 2100018 | MG und Wetter | Schwer | 149 / 148 / 3 | Schwer gegen Normal | 204 + 259 = 463/600 |

Die Kontrolle verwendete `OpeningSeries.Balance` für die genannten
Regelsätze. Die Tabelle zeigt einen Ausschnitt aus 4.200 HQ-Partien
und 2.700 Grabengefechten. Für die Wiederholung der Ausschnitte mit
dem gesamten Kartensatz jeweils den Startwert nach `--balance` und
nach dem Dateinamen der Auswertung ersetzen.

```sh
dotnet build -c Release Checks
checks=Checks/bin/Release/net10.0/Checks.dll
mkdir -p build
ordner=$(mktemp -d build/mg.XXXXXX)
export DOTNET_TieredCompilation=0
dotnet "$checks" --balance 1700018 300 --alle-varianten > "$ordner/balance.csv"
python3 -B Checks/balance.py "$ordner/balance.csv" 1700018 300 --alle-varianten
dotnet "$checks" --eroeffnungen 1000018 200 --alle-varianten > "$ordner/klassisch.csv"
python3 -B Checks/eroeffnungen.py "$ordner/klassisch.csv" 1000018 200
```

Die folgenden Ergebnisse zu den Standardregeln und zur früheren
Referenzserie stammen aus der Prüfung vor der Änderung der MG-Pläne.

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

Vor der Anpassung der MG-Pläne gewann die KI **19.060 von 19.200 Partien (99,27 %)**. Alle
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
