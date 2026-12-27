# Redoubt · Drittes Spielreview vom 27. Dezember 2026

**Zuerst die Reaktion auf die gegnerische Eröffnung in Beaumont-Hamel
verbessern.** Auf Normal verliert Blau mit einer der beiden Eröffnungen
gegen Golds Infanterie in Richtung B alle 300 Partien. Ändert nur Blau
seinen Plan, gewinnt es 261 davon. Eine Reaktion auf sichtbare Kontakte
könnte die Entscheidung im laufenden Gefecht wichtiger machen. Die
Gesamtquote über die ausgelosten Eröffnungen verdeckt den Unterschied.

[Redoubt Game Review](../../skills/redoubt-game-review/SKILL.md) auf
`fe0b2b9`. Vergleich mit der [vorigen Prüfung](Folgepruefung.md) und
den vier dort vorgeschlagenen Zielen. Die Untersuchungen betreffen
Computergegner, vorgegebene Befehle und die Darstellung auf Apple Silicon.

## Die vier bisherigen Empfehlungen

| Aufgabe | Ergebnis und Grenze |
| --- | --- |
| Schwierigkeit bei MG-Sektoren und schwachem Wetter | **Erfüllt.** Im HQ-Gefecht von Beaumont-Hamel steigt Gold auf Normal gegen Leicht bei identischen Starts von 158 auf 288 Siege, Blau bleibt bei 289. Auf neuen Starts gewinnt Normal als Blau 280 und als Gold 293 von je 300 Partien, zusammen 95,5 %. [Vergleiche bei gleicher Stufe und gegen die klassische KI](Beaumont.md#kontrolle-mit-reservierten-starts) bestehen. Gold auf Normal gegen klassisch liegt mit 91 % nahe der Grenze. |
| Besitz von B während der Planung | **Erfüllt.** „In Gegnerhand“ steht jetzt links vom Marker, wenn F6 rechts den Platz braucht. Auf [Blau](Serre-F6-Blau.png) und [Gold](Serre-F6-Gold.png) sind Ziel, Weggefahr und Geschosswarnung lesbar. Beide Seiten wurden bei 1.280 × 800 und 1.024 × 640 getestet. Erneutes Öffnen erhält auch das freie Ziel und die Startzeit. |
| Gleichmäßige Kamerafahrt | **Teilweise.** Alle 30 Abstände an den fünf früheren Problemstellen liegen unter 25 ms. Die 1.002 Prüfsummen stimmen überein. Das [Gesamtziel je Fahrt](Wege.md#vollbild-mit-metal) erfüllen drei von sechs Läufen der ersten Serie und alle sechs der Wiederholung. |
| Reihenfolge der Planung | **Erfüllt** für die geforderte Diagnose. Bei [1200019](Beaumont.md#startwert-1200019) führen vertauschte Kasernenkennungen über die Ausbildung bis zur Zuteilung der Granatenwürfe. Der isolierte Tausch der Werfer in Schritt 191 kehrt Sieger und Endschritt um. Alle 400 regulären Vergleichsläufe stimmen mit dem Archiv überein. Nur der Tausch während des Kaufs erklärt in beiden Richtungen 43 von 47 Siegerwechseln. Die Reihenfolge im Spiel blieb erhalten. |

## Acht Bereiche

| Bereich | Urteil, Maßstab und Beleg | Grenze |
| --- | --- | --- |
| Spielspaß | **Offen.** Ein Zielwechsel und ein erneuter Angriff sind möglich. Die [automatischen Versuche](../../Checks/AttackSeries.cs) lösen sie zu festgelegten Zeitpunkten aus. | Gründe für Warten, Abbrechen oder einen neuen Versuch bleiben offen. Wie vereinbart fand keine [Spielprobe mit Menschen](../Spieltest.md) statt. |
| Taktische Tiefe | **Erfüllt** für Entscheidungen mit Folgekosten. In [72 Paaren](../Angriff/Vielfalt/Uebung.csv) fällt B über den Hang 68-mal früher. Die Mulde erspart 17-mal eine Ablösung. Zweimal ist es umgekehrt. | Die symmetrische Übung unterscheidet sich von der Kampagne. Ein schnellerer Sieg kann mehr Ausfälle kosten. |
| Historische Authentizität | **Erfüllt** für die [örtliche Stichprobe](#gelände-und-übungsannahmen). Der Anstieg und die Gehölze sind belegt. | Die genaue Sichtlinie und die beidseitige Übungsaufstellung sind gestaltet. Andere Schlachten und Ausrüstung wurden hier nicht neu bewertet. |
| KI-Qualität | **Teilweise.** Der [Stufenvergleich](Beaumont.md) besteht. Bei gleicher Stufe schwankt die Stärke stark mit der [Eröffnung](#vier-paarungen-auf-normal). | Die Werte gelten für festgelegte Gegner. Die [Autonomie](../../Core/Autonomy.cs) eigener Trupps und [lokal trainierte Modelle](../KI-Training.md) sind getrennt zu beurteilen. |
| Grafik und Atmosphäre | **Teilweise** für Orientierung. In Serre zeigt Zoom 2 Graben, Leiter und Uniformen, Zoom 10 die Einnahme von B und den wartenden Trupp in Zug 3. In der Übersicht sind alle drei Zugstärken und beide HQs lesbar. Die [Wegtafel](Serre-F6-Blau.png) verdeckt einen Teil der Batterieangabe. | Die Zoomprobe zeigt dieselbe Lage beim Infanteriemassenangriff. F6 stammt aus dem Angriffsplan. Bildzeiten und Pakettest belegen keinen subjektiven Eindruck von Bewegung oder Ton. |
| Bedienbarkeit | **Teilweise.** Empfänger, Rücknahme und Feuerstopp funktionieren auf beiden Seiten. Die [Vorschau](#wann-eigene-trupps-in-gefahr-geraten) zeigt bei zwölf Feuerzeiten dieselbe Warnstufe. | Die Warnung ist vorsichtig. Die tatsächliche Gefährdung kann sich erst während des Marsches ergeben. |
| Performance | **Verfehlt** für durchgängig eingehaltene [Grenzwerte](../Abnahme.md#messung-und-grenzwerte). Drei Läufe überschreiten 72 lange Abstände bei 7.200 Bildern. Die Wiederholung bleibt bei maximal 39. | Adaptive Dauerläufe mit 48 Trupps in Verdun. Keine neue Zeitmessung nativer oder kurzer Läufe. Der [Spielkern](Wege.md#gleicher-spielverlauf) wurde separat schneller. |
| Codequalität | **Erfüllt** für die geprüfte Befehlsbindung und Wegsuche. [Zeitaufträge](../../Checks/TimedOrders.cs) prüfen beide Seiten, gemischte Auswahl, blockierten Weg und Wechsel der Spitze. [Wegtests](../../Checks/TargetChecks.cs) vergleichen vollständige Routen auch über die Kostengrenze hinweg. | Die Prüfsummen gelten für die festgelegten Abläufe. Spielstand und Duellprotokoll wurden separat geprüft. |

## Vom Pausenbefehl zum Folgeeinsatz

Im [Angriffsplan in Serre](../Spielhandbuch.md#angriffsplan-in-serre)
steht die Uhr beim Start. Der Spieler sieht Ziel, Zeit der Spitze, bekannte
Gefahren und unbekannte Abschnitte. Der Klick auf „Mulde“ führt vom
[Planfenster](../../Game/AttackPanel.cs) über `Session.PlanMarch` zum
Wegvergleich aus der aktuellen `BattleView`. Die Sitzung verlangt genau
einen vollständigen Zug und meldet weitere ausgewählte Einheiten zurück.
Beim Wechsel zur Batterie bleibt der Marsch an Zug, Spitze, Start und
Strecke gebunden. Bei Fälligkeit ruft [RunSteps](../../Core/OrderPlan.cs)
für die ausstellende Seite [DispatchNow](../../Core/TimedOrders.cs) auf.
Ein blockierter Weg lässt den Auftrag mit Rückmeldung entfallen.

Der [Bedienversuch](../../Game/AttackCheck.cs) folgt dem Handbuch mit
Feuer nach fünf und Reserve nach zehn Sekunden. Die [Vergleichsserie](../../Checks/AttackSeries.cs)
setzt drei und zwölf Sekunden. In der Serie gewinnen Hang und Mulde je
72-mal. Die erste Einnahme dauert im Mittel 39,74 bzw. 49,50 Sekunden.
83 bzw. 66 Trupps fallen insgesamt aus. In 18 bzw. drei Fällen beginnen
drei Wachen die Verteidigung, weil weniger als sechs der acht Trupps
einsatzbereit sind. Nach zwölf Sekunden kommen die Rückkehrer.
Bei Blau auf Leicht, Startwert 1916, braucht gerade die Mulde die Wache.

In der [Kampagnenprobe](../Angriff/Vielfalt/Aufholen.csv) mit Startwert
1916 auf Normal erhält Zug 1 nach Verlusten erneut den Auftrag oder wird
abgelöst. Mit Ablösung und Hilfe hält Blau B 120 Schritte und gewinnt.
Gold erreicht in seiner Lage nur 86 Schritte am Stück. Allein der
Planwechsel gewährleistet somit keinen Sieg.

## Wann eigene Trupps in Gefahr geraten

Die [neue Reihe](Feuerzeiten.csv) variiert beim direkten Angriff nur
den Feuerbeginn. Zug 1 startet sofort, Zug 2 nach zwölf Sekunden.
Zwölf Startwerte, zwei Seiten und drei Stufen ergeben 72 Partien je
Zeitpunkt. Die Vorschau vor dem Feuerauftrag und die Anzeige nach
Einplanung der Reserve warnen in allen 864 Fällen. Während der Partie
zählt jeder Schritt mit mindestens einem eigenen Trupp im Gefahrenbereich
eines eigenen fliegenden Geschosses. Ein solcher Schritt bedeutet noch
keinen Treffer. Die Meldung „Geschoss im Flug“ stimmt durchgängig mit
[OwnBlastRisk](../../Core/RollingFire.cs) überein.

| Beginn der Walze | +3 s | +4 s | +5 s | +6 s | +7 s | +8 s | +9 s | +10 s | +11 s | +12 s | +13 s | +14 s |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Blau, gefährdete Partien von 36 | 0 | 24 | 36 | 36 | 36 | 36 | 36 | 36 | 36 | 36 | 36 | 36 |
| Gold, gefährdete Partien von 36 | 0 | 0 | 0 | 0 | 0 | 0 | 23 | 35 | 35 | 35 | 36 | 36 |

[OwnRisk](../../Core/TimedOrders.cs) berücksichtigt aktuelle Positionen,
den erwarteten Weg der Spitzen und die ganze Feuerlinie. Kampfpausen,
Folgetrupps und Streuung können die Lage ändern. Ein brauchbarer Hinweis
wäre, welcher Zug mit welcher Linie in Konflikt geraten könnte.
Eine Entwarnung allein aufgrund einer festen Startzeit wäre riskant.

Bei der [Feuerprobe auf Blau](Serre-F6-Blau.png) zeigt die Vorschau
für Zug 2 direkt zwölf Sekunden und sechs gefährdete Felder, mit
Deckung 13,5 Sekunden und drei. Die Tafel „Direkt“ überdeckt die Stärke
von B1 auf der Karte. Links stehen weiterhin 2/3. [RouteLabel](../../Game/AttackPanel.cs)
prüft Kartenrand und Planfenster. Die [Batteriebeschriftung](../../Game/BatteryPanel.cs)
wird separat platziert. Auf [Gold](Serre-F6-Gold.png) gibt es in
diesem Moment nur einen Weg. Die Geschosswarnung bleibt nach dem Stopp
der Walze bestehen, bis die aktuelle Gefahr vorbei ist.

## Vier Paarungen auf Normal

In der [regulären Serie](Beaumont/Balance-2400018.csv) im HQ-Gefecht mit
MG-Sektoren und schwachem Wetter gewinnt Blau gegen Gold 133-mal,
Gold 166-mal, bei einem Remis. In 139 der 300 Partien traf Blau mit
sechs Flammenwerfertrupps Richtung A auf Gold mit zwölf Infanterietrupps
Richtung B. Gold gewann alle 139. Um die Auswahl der Startwerte als
Erklärung zu prüfen, spielte die [Gegenprobe](Beaumont/Gegenplaene.csv)
jede Eröffnung gegen jede andere auf denselben 300 Starts ab 2400018.

| Fokus und erster Zug Blau | Fokus und erster Zug Gold | Siege Blau | Siege Gold | Remis |
| --- | --- | ---: | ---: | ---: |
| A · 6 Flammenwerfer | B · 12 Infanterie | 0 | 300 | 0 |
| HQ · 12 Infanterie | B · 12 Infanterie | 261 | 38 | 1 |
| A · 6 Flammenwerfer | HQ · 6 Flammenwerfer | 209 | 91 | 0 |
| HQ · 12 Infanterie | HQ · 6 Flammenwerfer | 289 | 11 | 0 |

Die Spalten `Los_Blau` und `Los_Gold` nennen den regulär gezogenen
Plan, `Blau` und `Gold` den tatsächlich geprüften Plan im
[Format der Auswahl](Beaumont.md#erster-kauf-und-erstes-ziel).
Bei Übereinstimmung mit der Auslosung stimmen alle 300 Ergebnisse und
Endschritte mit der regulären Serie überein. Das belegt einen starken
Einfluss der Kombination aus Standort und Besetzung. Welcher Anteil
an Standort, Truppart oder späterer Reaktion liegt, ist offen.
Die Gegenprobe bleibt außerhalb des Spiels. Diese Starts sind für die
nächste Auswahl bereits bekannt und eignen sich nur noch zur Kontrolle
früherer Ergebnisse.

## Gelände und Übungsannahmen

[John Masefield, *The Old Front Line*, S. 31–32](https://www.gutenberg.org/cache/epub/20616/pg20616-images.html)
nennt John, Luke, Mark und Matthew und beschreibt den Anstieg zur
Gegenstellung. Die [Serre-Karte](../../Core/Landscapes.cs) enthält
die vier Gehölze. [Andrew Jacksons Geländegang vom Sheffield Memorial Park zum Railway Hollow Cemetery](https://www.pals.org.uk/visit.htm)
beschreibt das Gefälle und den offenen Hang vor Erreichen der britischen
Linie. Diese Angaben stützen die Geländeform. Die [versetzte Kante](../Somme-1916.md#mulde-und-sicht-am-gegenhang),
der [Posten auf (33,16)](../../Core/Scenario.cs) und der Angriff
[beider Seiten vom Westhang](../../Core/Coordinated.cs) dienen dem
Wegvergleich. Der genaue Sichtbereich am 1. Juli 1916 bleibt unbekannt.

## Nächste Schritte

Die [vierte Prüfung](ViertePruefung.md#die-vier-bisherigen-empfehlungen)
dokumentiert die Umsetzung und die Gegenproben zu diesen vier Punkten.

Die geprüften Abläufe blieben spielbar. Es gab keinen beobachteten
Datenverlust. Aufwände sind Schätzungen, zusätzliche Grenzwerte Vorschläge.

| Rang und Wirkung | Kleinster nächster Schritt | Aufwand | Erfolg und Gegenprobe |
| --- | --- | --- | --- |
| 1 · Mehr Gegenwehr bei ungünstiger Eröffnung | In Beaumont-Hamel auf Normal zunächst Standort und ersten Zug getrennt tauschen. Ab dem ersten sichtbaren Kontakt eine Reaktion auf die Bedrohung von B prüfen. | 1–2 Tage | Vorschlag für vier feste Paarungen mit je 300 neuen, getrennt reservierten Starts nach Auswahl auf Trainings- und Validierungsdaten. Beide Seiten gewinnen in jeder Paarung mindestens 10 %. Die bisherigen Ziele bei freier Auslosung, gegen Leicht, Schwer und die klassische KI bleiben erfüllt. Ohne Sichtkontakt darf die KI den anderen Plan nicht kennen. |
| 2 · Gleichmäßigere Kamerafahrt | In Verdun bei Bild 282 und den folgenden 14 entsprechenden Übergängen die Kosten für [Figurenwechsel](../../Game/Troops.cs), übrigen Bildaufbau und Wartezeit getrennt messen. Prüfen, ob ein vorübergehend fester [Detailgrad](../../Game/FigureMesh.cs) den Ausschlag verändert. | ½–1 Tag | Getrennte Zählung mit und ohne Stufenwechsel. Danach sechs adaptive Läufe mit jeweils höchstens 72 langen Abständen und 58,8–61,2 FPS. Vorschlag für die Gegenprobe bei normaler Detailwahl. Keine dreifache Spitze an Bild 282 oder den fünf alten Positionen, gleiche Prüfsummen und Bildqualität. |
| 3 · Feuerwalze besser abstimmen | Bei einer erwarteten Überschneidung in F6 zuerst den betroffenen Zug und die erste gefährliche Linie aus der bestehenden Vorschau nennen. Eine bereits fliegende Granate hat weiterhin Vorrang. | ½–1 Tag | Für +3, +8 und +14 s muss sich der Hinweis aus sichtbaren Positionen oder dem geplanten Weg erklären lassen. Beim Verschieben und Streichen neu prüfen. In den 864 Wiederholungen darf keine aktuelle Gefahr fehlen. Gegenprobe ohne Feuerauftrag und nach Feuerstopp. |
| 4 · Batteriestärke neben dem Weg lesen | Die Wegtafel in Serre bei einer Überschneidung mit B1 oder einem Zug an einer freien Stelle platzieren. Falls nötig die doppelte Tafel weglassen und den Wegvergleich in F6 erhalten. | ½ Tag | Bei 1.280 × 800 und 1.024 × 640 auf beiden Seiten bleiben sichtbare Batteriestärken, Ziel B, Risiko und Warnung lesbar. Ein Klick darf keine verdeckte Einheit auswählen. Auch mit nur einem Weg und nach erneutem Öffnen prüfen. |

## Prüfprotokoll und Grenzen

- Lokal auf Apple M2 Pro, macOS 27.3 arm64, .NET SDK 10.0.405 und
  Godot 4.8 .NET. `./pruefen.sh`, 27 Python-Tests und die Einzelprüfungen
  für Zielwahl, Feld-KI, Züge, Befehlsfolgen, Angriffsplan, Spielstände,
  Verdun, Karten, Übungsheft und Netzwerk bestanden. Der signierte Export
  bestand Paket-, Gefechts-, Serre-, Zugbuch- und Angriffsprobe. Die
  fensterlose Metal-Kopie hatte identische `Redoubt.pck`, `Redoubt.dll`
  und `Core.dll`. Die Dauerläufe verwendeten die reguläre App.
- Nach dem Code-Review auf `fe0b2b9` liefen `--zugbuch`, `--serre-aufholen`
  und zweimal `--serre-vergleich`. Alle 576 Übungsläufe und acht
  Kampagnenverzweigungen stimmen bis auf die Revision mit den
  [archivierten Reihen](../Angriff/Vielfalt.md) überein.
  `python3 -B Checks/vielfalt.py docs/Angriff/Vielfalt` reproduziert den
  [Paarvergleich](../Angriff/Vielfalt/Vergleich.csv).
- Die 2.100 direkten und 1.800 klassischen neuen KI-Partien in
  [Beaumont-Hamel](Beaumont.md) sind bei Wiederholung identisch.
  Die breite Altserie wurde gezielt ergänzt und stichprobenartig geprüft.
  Die [Gegenpläne](Beaumont/Gegenplaene.cs) und [Feuerzeiten](Feuerzeiten.cs)
  sind eigene Diagnoseprogramme. Beide Reihen ließen sich reproduzieren.
  Die 144 Randfälle bei +3 und +14 s stimmen bei Gefährdungsdauer,
  Endschritt und Prüfsumme mit Direkt und Feuer14 überein.
- Die Diagnoseprogramme laufen getrennt in Kopien des Spielkerns.
  Der erste Versuch setzt die Eröffnungen nur in dieser Kopie fest.
  Im Projektstamm mit dem geprüften .NET SDK ausführen.

```sh
set -e
for probe in Beaumont/Gegenplaene Feuerzeiten
do
    ziel=$(mktemp -d build/spielprobe.XXXXXX)
    cp -R Core/*.cs Core/Network Core/Core.csproj "$ziel"
    cp "docs/Spielreview/$probe.cs" "$ziel"
    dotnet build "$ziel/Core.csproj" -c Release -p:OutputType=Exe
    DOTNET_TieredCompilation=0 dotnet "$ziel/bin/Release/net10.0/Core.dll" > "$ziel/Ergebnis.csv"
    cmp "docs/Spielreview/$probe.csv" "$ziel/Ergebnis.csv"
done
```

Gegenüber dem zweiten Review ist der Seitenunterschied gegen Leicht
auf den ursprünglichen Starts von 131 auf einen Sieg gesunken.
Der Besitztext von B ist lesbar. Die fünf alten Zeitspitzen treten
in den geprüften neuen Fahrten nicht mehr auf. Offen sind die Ursache
der übrigen Schwankungen, die Übertragbarkeit der KI-Ergebnisse auf
andere Regeln und die Wahrnehmung durch Spieler.
