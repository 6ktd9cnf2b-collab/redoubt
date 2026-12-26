# Spielreview für Redoubt · 26. Dezember 2026

Die [Folgeprüfung vom 27. Dezember](Spielreview/Folgepruefung.md)
zeigt die Ergebnisse der vier Empfehlungen und die nächsten Schritte.
Dieser erste Bericht beschreibt den Stand vor der Umsetzung.

**Zuerst die Zugmeldungen vereinheitlichen.** In Serre meldet die Seitenleiste
für den 3. Zug „Weg blockiert“, während auf der Karte „Rückt vor“ steht.
Wer jetzt einen anderen Weg befiehlt, unterbricht womöglich einen laufenden
Marsch. Der [Bildbeleg bei Zoom 10](Nahsicht/Serre/Blue-10-adaptiv.jpg)
und die Gegenprobe im aktuellen Spielkern sprechen für eine Korrektur der
Anzeige. Die Wegfindung würde ich vorerst beibehalten.

**Die größte Schieflage liegt bei den optionalen MG-Sektoren.** In
Beaumont-Hamel gewann Blau im HQ-Gefecht auf Schwer **0 von 200** Partien
gegen einen Computergegner derselben Stufe. Gegen die klassische Gold-KI
gewann dieselbe blaue KI **194 von 200**. Das erklärt, warum eine sehr hohe
Siegquote gegen die bisherige KI und eine schlechte Seitenbalance zusammen
auftreten können.

Erster Durchgang mit [`$redoubt-game-review`](../skills/redoubt-game-review/SKILL.md)
auf `b1482c8`. Schwerpunkt sind Befehle in Serre und die letzten Änderungen
am Computergegner an der Somme. Für die Bildzeiten dient die letzte dokumentierte
Verdun-Reihe. Dies ist eine Stichprobe des Spiels.

## Was sich als Nächstes lohnt

Die Reihenfolge berücksichtigt Wirkung, Reichweite, Belege und Aufwand.
Die Aufwände sind Schätzungen für einen ersten Durchgang einschließlich Prüfung.
Die neuen Abnahmekriterien sind Vorschläge.

| Rang | Nächster Schritt | Aufwand | Woran wir Erfolg erkennen |
| --- | --- | --- | --- |
| 1 · Zugstatus | Für den Marsch aus derselben `BattleView` bestimmen, ob alle feststecken oder nur einzelne Trupps warten. Bei gemischtem Fortschritt etwa „Rückt vor · 1 wartet“ anzeigen. | ½–1 Tag | Für beide Seiten stimmen Leiste und Kartenmeldung in allen 80 Testlagen überein. Vollständige Blockade, laufender Marsch und Teilstau bleiben unterscheidbar. Bei gleichem Startwert bleibt der Gefechtsverlauf gleich. |
| 2 · KI mit MG | Zuerst in Beaumont-Hamel auf Schwer die Eröffnungen beider Seiten gegeneinander testen. Standort der Kaserne und Zusammensetzung des ersten Zugs einzeln variieren. Nur Trainings- und Validierungsstarts zur Auswahl nutzen. | 2–4 Tage für diesen Fall | Auf 300 neuen Prüfstarts gewinnt jede Seite 40–60 % bei gleicher Stufe. Schwer gewinnt gegen Normal über beide Seiten mindestens 70 %. Die bisherigen Standard- und Referenzziele bleiben erfüllt. Danach die weiteren auffälligen Kombinationen prüfen. |
| 3 · Spielprobe | Freiwillige in Serre vom ersten Befehl bis zum Folgeeinsatz beobachten. Die Vorhersage vor der Aufstellung abfragen. | ½–1 Tag zuzüglich Teilnehmersuche | In einer ersten Runde können mindestens 4 von 5 Personen ohne Hilfe sagen, wer sofort eintrifft und warum. Planwechsel, Wartezeiten und freiwilligen Neustart mit Begründung getrennt erfassen. Bei Missverständnissen den betreffenden Hinweis erneut testen. |
| 4 · Bildzeiten | In Verdun zuerst die letzten fünf Kamerafahrten mit den ersten fünf vergleichen. Drei Durchgänge je Seite bei gleicher Last, mit wechselnder Startseite. | ½–1 Tag | Je Durchgang die bestehenden Vorgaben prüfen und die Zahl der Abstände ab 25 ms je Fahrt ausweisen. Bei wiederholter Häufung die betroffenen Bilder mit identischen Spielschritten und Grafikstufen untersuchen. |

## Acht Bereiche im Überblick

| Bereich | Urteil und Maßstab | Beleg und Grenze |
| --- | --- | --- |
| Spielspaß | **Offen** für selbst gewählte Planwechsel und Wiederholungen | Für die [Spielprobe #303](Spieltest.md) fehlen Rückmeldungen. Die frühere einzelne Antwort „unklar“ bezog sich auf andere Standbilder. |
| Taktische Tiefe | **Erfüllt** für die Wahl zwischen Tempo und Stärke im Folgeeinsatz | In [Serre](Angriff/Vielfalt.md) gewinnen beide Wege 72 von 72 Versuchen. Der direkte Weg ist im Mittel 9,76 s schneller, verlangt aber 18-mal statt 3-mal eine Ablösung. Das gilt für die Übung mit festen Befehlen. |
| Historische Authentizität | **Erfüllt** für die belegte Landschaft und die Kennzeichnung fiktiver Übungsbedingungen in Serre | Vier Gehölze und der Hang sind nachvollziehbar. Die genaue Sicht eines Postens bleibt eine Annahme. Andere Orte und Uniformen wurden hier nicht neu geprüft. |
| KI-Qualität | **Teilweise** für Seitenbalance und Stufenabstand | Die [bestehende Standardreihe](KI-Balance.md) erfüllt beide Ziele. Bei den Zusatzregeln brechen sie in mehreren Paarungen ein. Die Tests messen Computer gegen Computer. |
| Grafik und Atmosphäre | **Teilweise** für die Lesbarkeit des Gefechts | In [Nahsicht](Nahsicht/Serre/Blue-2-adaptiv.jpg) sind Grabenausbau und eigene Trupps erkennbar, bei [Zoom 10](Nahsicht/Serre/Blue-10-adaptiv.jpg) die Einnahmezeit und in der [Übersicht](Nahsicht/Serre/Blue-Karte-adaptiv.jpg) die Zugstärken. Die widersprüchliche Meldung stört die Orientierung. Bewegung, Explosionen und Klangeindruck sind damit nicht beurteilt. |
| Bedienbarkeit | **Verfehlt** für eine eindeutige Marschmeldung | Die Anzeigen widersprechen sich im selben Bild. Ob das zu Fehlbefehlen führt, ist offen. Die Eingaben zum [Angriffsplan](../Game/AttackCheck.cs) funktionieren auf beiden Seiten. |
| Performance | **Erfüllt** für die archivierte adaptive Verdun-Reihe | [48 von 48 Kurzläufen](Nahsicht/Laeufe.csv) erreichen ihr jeweiliges Ziel. Die Dauerläufe bestehen ebenfalls. Keine neue Vollbildmessung auf dem aktuellen Commit. |
| Codequalität | **Teilweise** für eindeutige Zuständigkeiten | Der [Befehlsweg](../Core/OrderPlan.cs) schützt Empfänger und prüft das Ziel erneut. Die Entscheidung über blockierte Züge ist zwischen Spielkern und Oberfläche aufgeteilt. |

## Was der Spieler in Serre sieht

### Der Zug marschiert und wartet zugleich

In der Herausforderung „Infanteriemassenangriff“ gehen alle drei Züge auf
Graben B. Bei mittlerem Zoom soll der Spieler erkennen, ob er eingreifen
muss. Das [Handbuch](Spielhandbuch.md#serre--bewegung-am-hang) empfiehlt
bei „Weg blockiert“, das Gelände vor dem Zug zu prüfen.

- [`Platoon.Status`](../Core/Platoons.cs#L126) meldet im normalen Marschfall
  bereits bei einem wartenden Mitglied eine Blockade. Die
  [Seitenleiste](../Game/PlatoonPanel.cs#L19) übernimmt den Text. Erst die
  Detailansicht nennt die Zahl der wartenden Trupps.
- [`DrawMarchLabels`](../Game/PlatoonMarkers.cs#L145) betrachtet nur die
  mitmarschierenden oder zurückweichenden Mitglieder. Sobald eines davon
  in Bewegung ist, entfällt dort die Blockademeldung. Ein Teil des Zugs
  kann tatsächlich warten, während der Rest vorrückt.

Die [Diagnose](Spielreview/Zugstatus.cs) prüft in den ersten acht Sekunden
jeweils 32 Schritte bei „Eigenständig“, ohne Computergegner. Alle 40
Startwerte von 10000 bis 10039 zeigen auf **beiden** Seiten mindestens
einmal diese Konstellation. In 629 von 1.280 Schritten bei Blau und 615
von 1.280 bei Gold trifft sie auf mindestens einen Zug zu. Bei 10000,
Blau, Schritt 2 wartet im 1. Zug ein Trupp und elf sind in Bewegung.

Gezählt sind die Bedingungen für die Texte im Spielkern und in der
Oberfläche von `b1482c8`. Ob der Marker ins Bild passt, hängt von Kamera
und freien Plätzen ab. Nur die [Aufnahme](Nahsicht/Serre/Blue-10-adaptiv.jpg)
belegt die gleichzeitige Anzeige. Die Diagnose ist eine Momentaufnahme der
damaligen Logik. Eine spätere Korrektur direkt an beiden Anzeigen prüfen.

### Den Preis eines schnellen Angriffs erkennen

Über **Üben → Serre → Variante → Angriffsplan** startet die Übung in der
Pause. Im [Plan für Zug 1](Angriff/Plan.png) sieht man vor der Bestätigung
den Unterschied zwischen Hang und Mulde. Die Spitze braucht für den Umweg
sieben Sekunden mehr. Am Hang sind fünf gefährdete Felder bekannt, in der
Mulde keines. Die gestrichelten Abschnitte markieren Wissenslücken.

Beim [Wegvergleich](../Checks/AttackSeries.cs) beginnt das Feuer bei +3 s
und die Reserve marschiert bei +12 s los. Die Vorschau schätzt die erste
Ankunft. Bis zur tatsächlichen Einnahme dauert es am Hang im Mittel 39,74 s,
in der Mulde 49,50 s. Für den Folgeeinsatz zählt, wie viele Trupps sofort
verfügbar sind. Bei weniger als sechs Einsatzbereiten beginnen drei Wachen.
Die Gruppe folgt zwölf Sekunden später.

**Gegenprobe für den Spieltest.** In der [festen Ausgangslage](../Game/Main.cs#L131)
mit Startwert 1916 auf Normal führen beide Wege in dieser Serie für Blau
zu vier Einsatzbereiten und einer Ablösung. Bei Gold sind jeweils sieben
sofort da. Wer nur diese beiden Wege nachspielt, bekommt also keinen
Unterschied der Aufstellung zu sehen. Für die Auswertung nach dem freien
Versuch eignet sich bei Blau die Finte als Kontrast. Sie bringt sieben
sofort verfügbare Trupps. Die [Rohdaten](Angriff/Vielfalt/Uebung.csv)
stimmen bis auf die Revision mit beiden neuen Durchgängen überein.
Für die [freiwillige Probe](Spieltest.md) die Ergebnisse vorab nicht verraten.

### Belegtes Gelände und freie Übung

Für den Morgen des 1. Juli 1916 westlich von Serre beschreibt
[John Masefield, *The Old Front Line*, S. 31–33](https://www.gutenberg.org/cache/epub/20616/pg20616-images.html)
die Gehölze John, Luke, Mark und Matthew und den Anstieg zur Gegenstellung.
[Andrew Jacksons Geländegang](https://www.pals.org.uk/visit.htm) beschreibt
das Gefälle von den Gräben zum heutigen Railway Hollow Cemetery.
Die [Landschaft](../Core/Landscapes.cs#L10) enthält alle vier Gehölze.
Das [Dossier](Somme-1916.md#mulde-und-sicht-am-gegenhang) trennt davon die
versetzte Geländekante und den [Übungsposten auf Feld (33,16)](../Core/Scenario.cs#L486).
Die [gleiche Aufstellung](../Core/Coordinated.cs#L30) für beide Angriffsseiten
erlaubt einen Wegvergleich. Sie belegt keine historische Marschroute.

## Was die KI-Vergleiche messen

Die [bisherige Prüfung](KI-Balance.md#was-die-reihen-prüfen) verwendet drei
verschiedene Maßstäbe. Unter Standardregeln sollen bei gleicher Stufe beide
Seiten 40–60 % gewinnen. Bei Nachbarstufen soll die höhere Stufe über beide
Seiten mindestens 70 % erreichen. Für die Zusatzregeln gilt das bisherige
90-%-Ziel gegen die klassische KI. Alle 96 Referenzfälle bestehen bei erneuter
Auswertung. Für die folgende Diagnose wende ich die ersten beiden Maßstäbe
probeweise auch auf die Zusatzregeln an.

Die beiden neuen Reihen [A](Spielreview/Balance-1200018.csv) und
[B](Spielreview/Balance-1300018.csv) verwenden je 100 Startwerte
mit Rest 18 oder 19 modulo 20. Die Reihen überschneiden sich nicht.
Jede Reihe prüft zwei Orte, zwei Modi,
vier Regelsätze und sieben Stufenpaarungen einschließlich Seitenwechsel.
Alle **22.400 Partien** endeten regulär. Die 18 Remis zählen als Partien
ohne Sieg. Die Tabelle zählt Paarungen im Zielbereich, berechnet aus
den summierten Siegen beider Reihen. Bei gleicher Stufe sind es je 200,
bei benachbarten Stufen je 400 Partien pro Paarung.

| Regeln | Paarungen mit 40–60 % Siegen je Seite | Höhere Stufe gewinnt mindestens 70 % |
| --- | ---: | ---: |
| Standard | 12/12 | 8/8 |
| MG-Sektoren | 1/12 | 5/8 |
| MG-Sektoren und schwaches Wetter | 0/12 | 3/8 |
| MG-Sektoren und Durchgänge | 1/12 | 5/8 |

Kurze Reihen schwanken. Unter Standardregeln liegen in A zwei
Seitenvergleiche außerhalb des Zielbereichs, in B keiner. Bei den drei
Zusatzregeln liegen **30 von 36** Paarungen sowohl in A als auch in B
außerhalb des Zielbereichs. Fasst man die Ergebnisse beider Reihen
zusammen, sind es **34 von 36**. Auch die Stufenfolge kann sich umkehren. Mit
MG-Sektoren und schwachem Wetter gewinnt Schwer gegen Normal in der
Grabenherrschaft von Beaumont-Hamel nur **67 von 400** Partien
(28 als Blau, 39 als Gold). Die Ergebnisse gelten für die zwei
[Karten der Messroutine](../Checks/OpeningSeries.cs), nicht für alle
freien Kombinationen und Schauplätze.

### Warum der Vergleichsgegner zählt

Gegenprobe im HQ-Gefecht Beaumont-Hamel auf Schwer, nur MG-Sektoren.
Je Zeile spielten beide Seiten dieselben 200 Startwerte wie oben.
Die erste Zeile wiederholt den betreffenden Ausschnitt der Hauptreihe.

| Blau | Gold | Plant zuerst | Siege Blau in A | Siege Blau in B | Siege Gold gesamt |
| --- | --- | --- | ---: | ---: | ---: |
| Aktuell | Aktuell | Blau | 0 | 0 | 200 |
| Aktuell | Aktuell | Gold | 0 | 0 | 200 |
| Klassisch | Aktuell | Blau | 5 | 4 | 191 |
| Aktuell | Klassisch | Blau | 96 | 98 | 6 |
| Klassisch | Klassisch | Blau | 25 | 20 | 155 |

Bei vertauschter Reihenfolge blieben Sieger und Endschritt in allen 200
Partien gleich. Schon ohne die neuen Eröffnungen hat Gold einen Vorteil.
Deshalb zuerst die [festen Pläne](../Core/Opening.cs#L70) im direkten
Vergleich anpassen und die restliche Asymmetrie gesondert untersuchen.
Der Einfluss von Gelände und Waffen bleibt offen.

Zur Wiederholung den Ablauf von [`OpeningSeries.Balance`](../Checks/OpeningSeries.cs#L59)
für Karte 0, HQ und Variante 1 im Prüfprojekt verwenden. Je nach Tabellenzeile
die beiden Planungsaufrufe vor `Advance()` tauschen oder auf der angegebenen
Seite [`PlayClassic`](../Core/BattlePlanner.cs#L12) statt `Play` aufrufen.
Nach spätestens 14.400 Schritten auf offene Partien prüfen. Kein Remis in
diesen fünf Vergleichen. Die Tests betreffen die Gegnerplanung ohne
trainiertes Modell. Aussagen über die Autonomie eigener Trupps oder lokale
Trainingskandidaten lassen sich daraus nicht ableiten.

## Bildzeiten und Befehlsweg

**Verdun.** Die archivierten [Metal-Messungen](Abnahme.md#nahsicht-in-verdun)
vom 25. Dezember auf einem M2 Pro bei 3.456 × 2.168 Pixeln beginnen im
regulären Szenario mit 48 Bodentrupps. Bei Zoom 10 in Fleury erreicht die
adaptive Ausgabe im Median je Seite 60,05 und 60,02 FPS. Mit fester nativer
Auflösung bestehen nur 2 von 6 Kontrollläufen. Die adaptive Auflösung beibehalten.

Eine neue Auswertung der [einzelnen Fahrten](Nahsicht/Abschnitte.csv) zeigt,
wo sich die längeren Bildabstände häufen. Zusammen dauern auf beiden Seiten
im ersten Drittel 2, im zweiten 8 und im letzten **42 von jeweils 4.800**
Abständen mindestens 25 ms. In der [Vorgängerreihe](Angriff/Verdun/Abschnitte.csv)
waren es 3, 2 und 10. Bei Gold fällt besonders die 13. Fahrt mit 10 von 480
auf, trotz 59,98 FPS. Die Gefechtslage verändert sich. Ein Dauerlauf je
Seite reicht nicht, um die Ursache oder eine Verschlechterung auf dem
aktuellen Stand nachzuweisen.

**Befehle.** Bei einem Ziel in der Pause übergibt [`Session.Command`](../Core/Session.cs#L134)
die Auswahl an [`Schedule`](../Core/OrderPlan.cs#L112). Die Planung bestimmt
die Empfänger anhand der sichtbaren Lage und speichert Einheiten und
Zugkennungen. [`ExecuteStep`](../Core/OrderPlan.cs#L274) prüft beim Ausführen
verbliebene Empfänger, Zielaktion und gegebenenfalls Kontakt erneut.
Der [Test für Befehlsfolgen](../Checks/OrderPlan.cs) deckt gemischte
Empfänger, Ablehnungen und Auswahlwechsel ab. Diese Trennung bei der
Korrektur der Zuganzeige beibehalten.

## Prüfprotokoll

Geprüft auf einem Apple M2 Pro mit macOS 27.3 arm64, .NET SDK 10.0.405
und Godot 4.8 .NET.

- Spielkern in Release mit `--mit-spielen` und zusätzlichen Läufen für
  `--befehlsfolgen`, `--angriffsplan`, `--feldki`, `--spielstand`,
  `--verdun-datei`, `--landkarten`, `--uebungsheft` und `--netzwerk` bestanden.
  Die zwei Läufe von `--serre-vergleich` liefern jeweils 576 identische Ergebniszeilen.
  25 Python-Tests der fünf Module `Checks/test_*.py` bestanden.
- Godot mit aktuellem Debug-Build und vorhandenem signiertem arm64-Export
  jeweils fensterlos mit `--gefechtstest` und `--zugbuchtest --angriffsplan`
  bestanden. Am Export zusätzlich `verify_mac` und `--pakettest` bestanden.
  Die exportierte `Core.dll` trägt die Versionskennung `c1b2130`.
  Der genaue Quellstand des Exports ist damit offen. Alle neuen KI-Daten
  stammen aus dem Spielkern von `b1482c8`.
- Die lokale Rohdatenauswertung mit `Checks/balance.py` und
  `Checks/eroeffnungen.py` reproduziert die bisherigen [Standardwerte](KI-Balance.csv)
  und [Referenzquoten](KI-Balance-Referenz.csv). Der
  [Paarvergleich](Angriff/Vielfalt/Vergleich.csv) aus `Checks/vielfalt.py`
  stimmt ebenfalls bytegenau mit dem Archiv überein.

Die neuen Reihen lassen sich aus dem Projektstamm wiederholen.
Für beide KI-Reihen meldet die Auswertung Status 1 wegen verfehlter
Vergleichswerte. Status 2 würde auf ungültige Daten hinweisen.

```sh
set -e
./pruefen.sh
checks=Checks/bin/Release/net10.0/Checks.dll
mkdir -p build
ausgabe=$(mktemp -d build/spielreview.XXXXXX)
dotnet run --file docs/Spielreview/Zugstatus.cs -c Release > "$ausgabe/zugstatus.csv"
export DOTNET_TieredCompilation=0
dotnet "$checks" --serre-vergleich > "$ausgabe/serre.csv"
for start in 1200018 1300018; do
    dotnet "$checks" --balance "$start" 100 --alle-varianten > "$ausgabe/$start.csv" || exit 2
    python3 -B Checks/balance.py "$ausgabe/$start.csv" "$start" 100 --alle-varianten || test "$?" -eq 1 || exit 2
done
```

**Offen bleibt**, ob Spieler bei einem Teilstau unnötig neu befehlen,
wie gut sie die Aufstellung im Folgeeinsatz vorhersagen und ob sich die
langen Bildabstände auch im aktuellen Export am Ende der Fahrt häufen.
