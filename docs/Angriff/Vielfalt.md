# Wann lohnt sich ein anderer Plan?

In der Übung war der direkte Angriff auf B im Mittel **9,76 Sekunden
schneller** als der Weg durch die Mulde. Beide Pläne gewannen alle 72
Partien. Der Unterschied zeigte sich im nächsten Einsatz. Nach dem
direkten Angriff brauchten 18 Gruppen eine Ablösung, nach dem Weg
durch die Mulde nur drei. In der Kampagne gewann Gold mit einem
Flankenwechsel vier Partien, die beim sofortigen Angriff verloren
gingen. In die andere Richtung kippte das Ergebnis dreimal bei Blau
und zweimal bei Gold.

[Issue #303](https://github.com/dr-dimitri/redoubt/issues/303) untersucht
diese Entscheidungen mit festen Eingaben. Die Proben liefen auf Apple
Silicon auf [Stand 6e82a1c](https://github.com/dr-dimitri/redoubt/commit/6e82a1c677f0bd96bb867553f69d16965e5b0e90bc77fb8d0d929aac8bc16cd4).
Die [Paarvergleiche](Vielfalt/Vergleich.csv) zeigen für jede Seite und
Stufe, wie oft eine Änderung bei gleichem Startwert besser, gleich oder
schlechter abschnitt. Jede Größe wird einzeln gewertet. Eine frühere
Einnahme, weniger Risiko, weniger Ausfälle, geringerer Ersatzwert und
kürzere Sperren gelten als günstiger. Ausbleibende Einnahmen kommen
hinter jeder tatsächlichen Einnahme. Zweimal keine Einnahme ergibt
Gleichstand. Zeiten in den Rohdaten sind Schritte zu 0,25 Sekunden,
außer bei ausdrücklich in Sekunden angegebenen Aufträgen.

## Übung „Angriffsplan“

Je Plan zwölf Startwerte (1916 bis 1924 und 5072891 bis 5072893),
beide Seiten und alle drei Stufen. Die [576 Läufe](Vielfalt/Uebung.csv)
verwenden „Unterstützt“ und klassische Zielwahl. In der ersten Pause
erhält Zug 1 den Direktmarsch nach B in Schritt 0. Die ersten vier
Zeilen variieren die normale Feuerwalze auf B und den direkten Marsch
von Zug 2 nach B. Alle Zeitaufträge werden gemeinsam vor dem ersten
Schritt bestätigt. Danach bleibt die Eingabe bis zum Ende unverändert,
außer beim Zielwechsel der Finte.

| Plan | Feuer | Zug 2 | Siege | B erobert nach Ø | Längster Besitz Ø | Verluste Ø | Sofort dabei Ø | Ablösung nötig |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Allein | – | – | 51 | 48,63 s | 21,46 s | 3,07 | 1,50 | 54 |
| Feuer | +3 s | – | 66 | 43,66 s | 27,50 s | 1,69 | 3,67 | 32 |
| Reserve | – | +12 s | 70 | 43,23 s | 29,17 s | 2,49 | 2,31 | 45 |
| Direkt | +3 s | +12 s | 72 | 39,74 s | 30,00 s | 1,15 | 5,15 | 18 |
| Mulde | +3 s | +12 s | 72 | 49,50 s | 30,00 s | 0,92 | 6,46 | 3 |
| Finte | +3 s | +12 s | 66 | 47,98 s | 27,50 s | 2,67 | 3,67 | 35 |
| Reserve36 | +3 s | +36 s | 71 | 45,39 s | 29,58 s | 1,74 | 3,67 | 32 |
| Feuer14 | +14 s | +12 s | 72 | 42,96 s | 30,00 s | 2,57 | 1,89 | 51 |

Die ersten 288 Partien bestätigen die Siegzahlen und die auf zwei
Stellen gerundeten mittleren Verluste der
[Ausgangsmessung](https://github.com/dr-dimitri/redoubt/issues/303).
Die Gesamtverluste betragen 221, 122, 179 und 83 der jeweils 576
ursprünglichen Trupps. Die Einnahmezeit umfasst nur Fälle mit Einnahme.
Blau auf Leicht, Startwert 1919, eroberte B im Alleingang in Schritt
187 und hielt den Graben nur 15 Sekunden. Die Besitzdauer enthält auch
Nullen. Bei einem Sieg endet die Messung nach 30 Sekunden Besitz.

`Bereit` zählt die ursprünglichen Trupps mit mindestens einem Viertel
ihrer Gesundheit. `Sofort` zählt davon die beim Start der tatsächlichen
Verteidigung schon anwesenden Trupps. Sind weniger als sechs bereit,
beginnen drei Wachen und die Gruppe kommt nach zwölf Sekunden.
Der [kurze Vergleich](../Angriff.md) plant die Reserve erst in der
zweiten Pause und feuert bei der Mulde erst nach acht Sekunden. Hier
bleibt das Feuer beim Wegvergleich auf +3 Sekunden.

**Empfehlungen aus den Paaren**

- Beide Wege beibehalten. Die Mulde war in 68 Paaren langsamer, zweimal
  gleich schnell und zweimal schneller. Sie kostete 28-mal weniger und
  26-mal mehr Trupps. Bei Blau auf Leicht mit 1917 erreichten auf dem
  Umweg alle acht den Folgeeinsatz sofort. Auf dem direkten Weg musste
  die Wache übernehmen. Die Einsatzbereitschaft gehört deshalb neben
  die Zeit in den Rückblick.
- Die Finte schickt Zug 1 erst nach A und direkt nach Schritt 81 nach B.
  Der erste Auftrag der gegnerischen Reserve nach A (`ReserveKIbeiA`)
  trat vor dem Wechsel in allen 72 Fällen auf, ebenso bei allen 72
  Direktangriffen. Der Hang führt zunächst am nördlichen Abschnitt vorbei.
  Die Mulde löste diesen Auftrag nie aus. Eine erfolgreiche Täuschung
  lässt sich besser am zeitlichen Vorteil bei B erkennen. Die Finte
  sparte fünfmal Zeit und verlor sechsmal die Partie.
- Die späte Reserve war sechsmal schneller und kostete achtmal weniger
  Trupps. Bei Gold auf Schwer mit 1921 gewannen die frühe Reserve ohne
  Feuer und der vollständige Direktangriff. Mit Feuer allein oder
  später Reserve blieb B unerobert. Ein fester Zeitpunkt als allgemeiner
  Tipp würde diese Abhängigkeit verbergen.
- Spätes Feuer gefährdete eigene Trupps in allen 72 Fällen, insgesamt
  1.147 Schritte oder im Mittel 3,98 Sekunden. In den übrigen 504 Fällen
  gab es keine Eigengefährdung. 48-mal gingen mehr Trupps verloren als
  beim Direktangriff. Die Warnung bleibt wichtig, auch wenn am Ende
  ein Sieg steht. Die Siegzahlen allein liefern keinen Anlass, die
  Übung schwerer zu machen.

## Reguläre Kampagne in Serre

Die [240 Partien](Vielfalt/Kampagne.csv) verwenden drei Züge mit je
zwölf Trupps und die Startwerte 1916, 1917, 1924 und 1931. Pro Feld
stehen vier Versuche. Die Zahlen je Seite nennen Siege auf Leicht,
Normal und Schwer in dieser Reihenfolge.

| Eingaben | Blau | Gold | Siege von 24 |
| --- | --- | --- | ---: |
| Alle sofort nach B | 4 / 4 / 4 | 2 / 2 / 2 | 18 |
| Nach B nach 1, 2 und 3 s | 4 / 4 / 4 | 4 / 3 / 2 | 21 |
| Nach B nach 2, 4 und 6 s | 1 / 4 / 4 | 3 / 2 / 1 | 15 |
| Nach B nach 3, 6 und 9 s | 4 / 3 / 3 | 3 / 1 / 1 | 15 |
| Nach B nach 5, 10 und 15 s | 3 / 3 / 1 | 4 / 0 / 0 | 11 |
| Nach B nach 8, 16 und 24 s | 4 / 0 / 1 | 1 / 0 / 0 | 6 |
| Je einer nach A, B und C nach 1, 2 und 3 s | 0 / 0 / 0 | 0 / 0 / 0 | 0 |
| Zwei sofort nach B, Reserve nach 16 s | 3 / 4 / 3 | 0 / 0 / 2 | 12 |
| Zug 1 nach A, Rest nach B, Wechsel nach 16 s | 4 / 3 / 2 | 2 / 3 / 3 | 17 |
| Zwei sofort nach B, Reserve bei Widerstand | 2 / 2 / 0 | 0 / 0 / 0 | 4 |

Mit dem Flankenwechsel gewann Gold auf Schwer mit 1916 und 1924, verlor aber
mit 1917 den Vergleich zum sofortigen Angriff. Der Konter wartet auf den
eigenen Einmarsch und sichtbaren Widerstand. Bei Blau auf Schwer mit
1917 und 1924 blieb der Einmarsch aus. Der dritte Auftrag wurde in
beiden Fällen gar nicht ausgelöst. Eine Ausweichentscheidung bei
ausbleibender Ankunft ist für eine weitere Probe interessanter als eine
stärkere Reserve.

Blau gewann 78 von 120, Gold 41 von 120 Partien. Eine Verteilung auf
alle Ziele verfehlte den Hauptauftrag stets. Den Vorrang von B im
Briefing deutlich lassen. Den Unterschied zwischen den Seiten vor
einer Balanceänderung mit weiteren Startwerten und frei gewählten
Eröffnungen prüfen. Die zehn Abläufe je Seite und Stufe verwenden
dieselben vier Ausgangslagen.

## Aufholen nach Verlusten

In den [acht Verläufen](Vielfalt/Aufholen.csv) mit 1916 auf Normal
erhielt Zug 1 in Schritt 100 den Auftrag, B zu nehmen. Zum
Verzweigungszeitpunkt gehörte B dem Gegner. Sechs von zwölf Trupps
des ersten Zuges lebten, beide anderen Züge waren vollständig verfügbar.
Die vier Läufe je Seite begannen mit derselben Eingabe und identischer
Prüfsumme an dieser Stelle. Blau hatte in Schritt 223 noch 244,25 s,
Gold in Schritt 207 noch 248,25 s.

Beim erneuten Angriff erhält Zug 1 sofort wieder B. Bei der Ablösung
bekommt er den Rückzugsbefehl und Zug 2 übernimmt. Die zweite Paarung
erteilt zusätzlich in beiden Fällen Zug 3 am selben Schritt den
Auftrag B. `Überlebt` zählt die Überlebenden aller 36 ursprünglichen
Trupps. Der Ersatzwert summiert die Ausbildungskosten der ausgefallenen
Trupps nach Art. Tatsächlich wurde in allen acht Läufen kein Ersatz
bestellt und kein Vorrat dafür ausgegeben.

| Seite | Entscheidung | B zurück in Schritt | Am längsten gehalten | Überlebt, davon Zug 1 | Ersatzwert | Entscheidung der Partie |
| --- | --- | ---: | ---: | ---: | ---: | --- |
| Blau | Erneut | – | 0 s | 24 / 0 | 653 | Frist verstrichen |
| Blau | Ablösen | – | 0 s | 15 / 2 | 1138 | Frist verstrichen |
| Blau | Erneut mit Zug 3 | – | 0 s | 12 / 0 | 1306 | Frist verstrichen |
| Blau | Ablösen mit Zug 3 | 418 | 30 s | 3 / 2 | 1791 | Sieg in Schritt 537 |
| Gold | Erneut | – | 0 s | 25 / 1 | 583 | Frist verstrichen |
| Gold | Ablösen | – | 0 s | 15 / 3 | 1076 | Frist verstrichen |
| Gold | Erneut mit Zug 3 | – | 0 s | 14 / 1 | 1166 | Frist verstrichen |
| Gold | Ablösen mit Zug 3 | 395 | 21,5 s | 5 / 3 | 1589 | Frist verstrichen |

Die Ablösung rettete in jedem Paar zwei zusätzliche Trupps des ersten
Zuges. Insgesamt forderte der Einsatz der Reserve mehr Opfer. Mit Zug 3
kamen beide Seiten wieder an B. Gold fehlten noch 8,5 Sekunden
ununterbrochener Besitz. Die Haltezeit und die verfügbaren Kräfte
sollten beim Gegenangriff sichtbar bleiben. Eine automatische Ablösung
würde den Spielern diese Abwägung nehmen.

## Verdun nach 120 Minuten

Die [acht Referenzpartien](../Verdun-251.csv) geben Startwert,
Spielerseite und Befehlsstufe bis Schritt 28.800 vor. Der Gegner spielt
durchgehend auf Normal. Pro Reihe lädt der Test denselben Spielstand
und schickt denselben Zug zu zwei verschiedenen erreichbaren Zielen.
Die eigene Seite erteilt in den folgenden 480 Schritten keinen weiteren
Auftrag. Alle übrigen Aufträge und die gegnerische KI laufen weiter.
Die Werte links und rechts des Schrägstrichs gehören zu den beiden
Zielen in der angegebenen Reihenfolge.

| Reihe | Seite, Zug | Ziele | Wechsel | Ausfälle | Sperre in s | Eigene Stellungen am Ende | Ohne Kampfsignal in s |
| ---: | --- | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | Blau 1 | C / A | 3 / 3 | 9 / 5 | 0 / 0 | 2 / 2 | 42,25 / 18,5 |
| 2 | Gold 2 | F / C | 3 / 3 | 16 / 15 | 0 / 0 | 2 / 4 | 9,25 / 13 |
| 3 | Blau 2 | E / C | 2 / 2 | 15 / 13 | 84 / 71,75 | 2 / 2 | 1,25 / 1,75 |
| 4 | Gold 1 | C / D | 2 / 2 | 6 / 8 | 0 / 0 | 5 / 5 | 17,75 / 12,75 |
| 5 | Blau 3 | C / A | 1 / 2 | 9 / 8 | 0 / 0 | 6 / 5 | 44,5 / 29,25 |
| 6 | Gold 2 | D / E | 4 / 5 | 21 / 20 | 1,25 / 3 | 3 / 2 | 4,75 / 11,5 |
| 7 | Blau 2 | E / D | 3 / 3 | 17 / 12 | 0 / 0 | 3 / 3 | 7,5 / 18,75 |
| 8 | Gold 1 | C / E | 3 / 4 | 17 / 10 | 30,5 / 0 | 4 / 3 | 25 / 14,75 |

In den [16 Fortsetzungen](Vielfalt/Verdun.csv) zählt `Ruhig` die
längste Phase ohne Besitzwechsel, Ausfall, Nachführung oder Änderung
der Versorgung. Ihr Maximum war 49 Sekunden. `OhneSignal` zählt wie
im [früheren Versuch](../Angriff.md#verdun-nach-zwei-stunden) die
Schritte in Folge ohne sichtbaren Kampftrupp, umkämpftes Ziel,
gemeldeten Kampf oder Sperre. Die letzte Spalte (`Pause`) berücksichtigt
zusätzlich alle sichtbaren Gegner außer dem stets bekannten Hauptquartier,
Einschläge, Geschosse, Würfe und Explosionen. Die Spieluhr läuft
dabei weiter. Die älteren Ergebnisse stammen aus einer
anderen Revision. Ziele und Zugnummern werden aus der jeweiligen
Spielersicht neu bestimmt.

**Längster Abschnitt.** In Reihe 5 auf dem Weg nach C blieb die Lage
von Schritt 29.060 bis einschließlich 29.237 für 44,5 Sekunden ohne
Kampfsignal. Blau hielt sechs der sieben Stellungen. Die Versorgung
hatte Fleury (C) im Fokus. In 54 dieser 178 Schritte wechselten eigene
Einheiten das Feld. Aus der damaligen Sicht war unter anderem ein
Marsch von Zug 8 zum gegnerischen Douaumont (E) möglich. Die
Wegvorschau nannte 139 Schritte, also 34,75 Sekunden. Die gemessene
Ruhe und die dafür nötige Marschzeit sind unterschiedliche Größen.

**Gegenprobe.** In jeder Fortsetzung bis zum ersten Schritt der
längsten Ruhephase erneut spielen, die Prüfsumme abgleichen und dann
den kürzesten angebotenen Direktmarsch zu einem gegnerischen Ziel
erteilen, das der Zug noch nicht ansteuert. `Wege` enthält Zugnummer,
Ziel und prognostizierte Dauer in Schritten. `Besitz` gibt für A bis G
eigene (+), gegnerische (x) und neutrale (–) Stellungen an. `Option`
bezeichnet den zusätzlichen Auftrag. Die Ausfälle und eigenen
Stellungen mit diesem Auftrag werden wieder bis Schritt 29.280
gemessen. Der Zeitpunkt der Probe ist rückblickend gewählt. Für die
Zielwahl zählt nur die damalige eigene Sicht.

- Alle 16 Zusatzbefehle wurden angenommen. Fünf brachten mehr eigene
  Stellungen, neun gleich viele und zwei weniger. In Reihe 5 bei C
  blieben es sechs, mit zwölf statt neun Ausfällen. In Reihe 1 bei C
  brachte der Marsch nach D eine zusätzliche Stellung ohne Mehrverluste.
- Die Simulation rückte bei jedem Aufruf um genau einen Schritt vor.
  In sechs der 16 längsten Abschnitte bewegte sich kein eigener Trupp.
  Auch dann kam ein neuer Auftrag an. Das spricht gegen einen Stillstand
  der Simulation. Bildruckler lassen sich mit diesem Test nicht beurteilen.
- In Reihe 3 war die Versorgung bei beiden Zielen lange gesperrt.
  Der Wechsel zu C verkürzte die Sperre um 12,25 Sekunden. In Reihe 8
  vermied der Marsch nach E die Sperre, kostete aber eine Stellung.
  Die Übersicht sollte deshalb den Versorgungszustand und erreichbare
  Wege gemeinsam zeigen. Ruhige Phasen können vorerst
  bestehen bleiben. Ob Menschen bewusst abwarten oder keine
  gute Möglichkeit sehen, bleibt in der [Spielprobe](../Spieltest.md)
  offen.

## Einordnung und Wiederholung

- [#299](https://github.com/dr-dimitri/redoubt/issues/299) betrifft die
  Annahme der Befehle. Alle 1.512 Aufträge der Übung und 742 tatsächlich
  erteilten Aufträge der Kampagnenprobe wurden bestätigt. Der Test bricht
  bei einer unerwarteten Ablehnung ab.
- [#300](https://github.com/dr-dimitri/redoubt/issues/300) betrifft die
  Anzeige. In jedem gefährdeten Schritt meldete die von F6 verwendete
  Prüffunktion einen bevorstehenden Einschlag. Der feste Ablauf reagiert
  weder auf Warnungen noch auf den Hinweis zur verbleibenden Zeit.
- [#301](https://github.com/dr-dimitri/redoubt/issues/301) betrifft die
  Zugstärke. Ausfälle, überlebende Verwundete, sofort einsatzbereite
  Trupps und der Preis für möglichen Ersatz sind getrennte Größen.
- [#302](Reaktionen.md) prüft den Wissensstand der KI. Die Aufzeichnung
  gegnerischer Aufträge wirkt nicht auf die Eingaben zurück. In der
  Kampagne zählt die dauerhafte Zugkennung bei einem Zielwechsel.

Die Wiederholungen ergaben identische CSV-Zeilen. Die Messung ändert
keine Spielregel. Die vier Reihen und die Vergleiche lassen sich aus
dem Projektverzeichnis mit dem lokalen .NET-SDK und Python 3 erzeugen.
Das [Prüfprogramm](../../Checks/vielfalt.py) spielt jede Serie zweimal,
trennt die Verdun-Spielstände nach Revision und prüft die Paare.
Zum Lesen der hinterlegten Daten genügt der letzte Aufruf.

```sh
dotnet build -c Release Checks
checks=Checks/bin/Release/net10.0/Checks.dll
mkdir -p build/vielfalt
DOTNET_TieredCompilation=0 python3 -B Checks/vielfalt.py build/vielfalt --checks "$checks" > build/vielfalt/Vergleich.csv
python3 -B Checks/vielfalt.py docs/Angriff/Vielfalt
```
