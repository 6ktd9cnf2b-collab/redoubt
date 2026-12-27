# Redoubt · Spielreview vom 27. Dezember 2026

Die [dritte Prüfung](Nachpruefung.md) zeigt die Wirkung der vier
Empfehlungen und prüft zusätzlich Eröffnungspaare und Feuerzeiten.

**Als Nächstes die Schwierigkeit je Spielseite prüfen.** Wer in
Beaumont-Hamel das HQ-Gefecht mit MG-Sektoren und schwachem Wetter
spielt, könnte je nach Seite einen sehr unterschiedlichen Sprung
von Leicht zu Normal erleben. In zwei unabhängigen Stichproben
gewann Normal als Blau fast immer, als Gold nur gut die Hälfte
der Partien gegen Leicht. Der gemeinsame Zielwert wird erreicht.
Eine Änderung am Gegner sollte beide Seiten getrennt absichern.

Zweiter Durchgang mit [`redoubt-game-review`](../../skills/redoubt-game-review/SKILL.md)
auf `7f51610`. Gegenstand sind die vier Empfehlungen aus dem
[ersten Bericht](../Spielreview.md), der Weg durch Serre vom Marsch
bis zur Verteidigung, die Gegner an der Somme und die Bildzeiten in Verdun.

## Was aus den vier Empfehlungen wurde

| Bereich | Ergebnis | Grenze |
| --- | --- | --- |
| Zugmeldung | **Erfüllt.** Karte und Leiste greifen auf dieselbe Meldung zu. In allen 80 Testlagen ist der Teilstau erkennbar. Alle 2.560 Prüfsummen stimmen mit dem Ausgangsstand überein. | Geprüft wurde der gemeinsame Status je Schritt. Ein [Bild bei Zoom 10](Serre-Zug.jpg) belegt die gleichzeitige Anzeige bei Zug 3. |
| MG-Eröffnungen | **Erfüllt** nach den vorgeschlagenen Zielen. Im HQ-Gefecht auf Schwer gewinnt Blau auf den ursprünglichen Starts 101/200 statt 0/200. Auf 300 neuen Kontrollstarts gewinnen Blau 166 und Gold 133 Partien bei einem Remis. Schwer erreicht gegen Normal 430/600. | [Beide Seiten und weitere Kontrollen](../KI-Balance.md#eröffnungen-mit-mg-sektoren) gelten für die geprüften Regeln und Computergegner. |
| Folgeeinsatz | **Teilweise.** Die Einweisung erklärt die Regel, der Bericht nennt die einsatzbereiten Trupps. Die beiden Grenzfälle und der Wechsel in die Verteidigung sind geprüft. | Die [freiwillige Probe](../Spieltest.md#serre--die-aufstellung-aus-dem-bericht-vorhersagen) ist vorbereitet. Wie gewünscht fand keine Spielprobe mit Menschen statt. Das Ziel von vier richtigen Vorhersagen in fünf Versuchen bleibt offen. |
| Bildzeiten | **Erfüllt** für sechs neue [Verdun-Dauerläufe](Verdun.md). 59,91–60,00 FPS, höchstens 37 von 7.200 Abständen ab 25 ms pro Lauf. Im ersten, mittleren und letzten Drittel zusammen 71, 46 und 49 lange Abstände. | Gegenüber der älteren Reihe variiert die Gefechtslast. Die fünf wiederholt langsamen Bildpositionen auf Blau sind einzeln untersucht. |

## Acht Bereiche

| Bereich | Urteil, Maßstab und Beleg | Was offen bleibt |
| --- | --- | --- |
| Spielspaß | **Offen.** Die [automatischen Durchgänge](../../Checks/AttackSeries.cs) lösen Planwechsel und Wiederholungen vorgegeben aus. | Gründe für Warten, Planwechsel oder freiwilligen Neustart erfordern Rückmeldungen. |
| Taktische Tiefe | **Erfüllt** für die Wahl zwischen Tempo und Stärke in der Verteidigung. Der Hang ist in 68/72 Paaren schneller, die Mulde erspart in 17 Paaren eine Ablösung. [Vergleich](../Angriff/Vielfalt/Uebung.csv) | Die beiden Wege gewinnen sämtliche Testpartien. Wie wertvoll die Zeitersparnis im freien Spiel ist, bleibt offen. |
| Historische Authentizität | **Erfüllt** für die Landschaft bei Serre und die Trennung von belegtem Gelände und [Übungsannahmen](../Somme-1916.md#mulde-und-sicht-am-gegenhang). | Die genaue Sicht eines Postens ist rekonstruiert. Andere Schauplätze und Ausrüstung wurden hier nicht erneut recherchiert. |
| KI-Qualität | **Teilweise** für einen gleichmäßigen Schwierigkeitsanstieg. Die [80 Vergleiche](Balance-1700018.csv) bestehen, doch die größte Differenz zwischen den Seiten beträgt 131 Siege bei je 300 Versuchen. | Die Analyse betrifft die Gegnerplanung. Eigene Autonomie und lokale Trainingsmodelle haben andere Aufgaben. |
| Grafik und Atmosphäre | **Teilweise** für Orientierung im Gefecht. In der Nahsicht sind Trupps und Grabenausbau erkennbar, bei Zoom 10 Marsch, Ziel und Zeit, in der Übersicht die Zugstärken. Das [Planfenster](Serre-Feuer.png) verdeckt einen Teil der Besitzanzeige. | Die Standbilder auf beiden Seiten belegen keine Bewegungsqualität und keinen Klangeindruck. |
| Bedienbarkeit | **Erfüllt** für Zugstatus, Planänderung und Übergang in die Verteidigung. Die [Godot-Probe](../../Game/AttackCheck.cs) prüft beide Seiten, Rücknahme, Streichen und ausbleibende Kartenbefehle hinter dem Fenster. | Ein längerer Text benötigt Platz. Bei Zug 2 fehlt im [dichten Feld](Serre-Zug.jpg) der Kartenhinweis, die Leiste bleibt lesbar. |
| Performance | **Erfüllt** für adaptive Dauerläufe mit HUD bei 48 Bodentrupps zu Beginn. [Alle sechs Läufe](Verdun/Laeufe.csv) erreichen beide Grenzwerte. | Die früheren Kurzläufe und festen nativen Kontrollläufe wurden nicht wiederholt. |
| Codequalität | **Erfüllt** für Zuständigkeit und Befehlsbindung. [Spielkern](../../Core/Platoons.cs), [Leiste](../../Game/PlatoonPanel.cs) und [Karte](../../Game/PlatoonMarkers.cs) verwenden eine gemeinsame Fortschrittsmeldung. [Zeitaufträge](../../Checks/TimedOrders.cs) prüfen ausgefallene Spitzen und gemischte Auswahl. | Der Platz für eine Meldung und die Überlagerung mit anderen Anzeigen erfordern weiterhin Bildproben. |

## Vom ersten Befehl zur eigenen Linie

**Anmarsch auf B.** Beim Infanteriemassenangriff mit drei Zügen meldet
die Leiste wie die Karte „Rückt vor · 1 wartet“. Ein angehaltener Trupp
mit Einzelauftrag zählt für diesen Teilstau nicht mit. „Weg blockiert“
bleibt erkennbar, wenn niemand mehr vorankommt. Die [Prüfung](../../Checks/Platoons.cs)
mit 40 Startwerten ab 10000 je Seite hatte vor der Korrektur bei Blau
im zweiten Schritt des ersten Starts versagt. Die unveränderten
Gefechtsprüfsummen bei gleichem Start sprechen für einen Anzeigefehler.

**Plan ändern.** Unter [Üben → Serre → Variante → Angriffsplan](../Spielhandbuch.md#angriffsplan-in-serre)
stehen Uhr und Zug 1 zunächst still. Die Vorschau zeigt Ankunft der Spitze,
bekannte Risiken und ungesehene Abschnitte. Der Klick auf die Mulde geht
über [das Planfenster](../../Game/AttackPanel.cs) an
[`Session.PlanMarch`](../../Core/TimedOrders.cs). Die Sitzung vergleicht
die sichtbaren Wege und bindet Zug, Spitze, Ausgangsfeld und Strecke.
Bei Fälligkeit ruft [`RunSteps`](../../Core/OrderPlan.cs) die Ausführung
für die richtige Seite auf. `DispatchNow` prüft Spitze und Weg erneut.
Ein inzwischen blockierter Weg führt zur Meldung, dass der Auftrag entfällt.
Durch den Auswahlwechsel zur Reserve bleibt der erste Auftrag erhalten.

**Rechtzeitig stoppen.** Der [Feuerhinweis](Serre-Feuer.png) meldet die
Gefahr eigener fliegender Geschosse auch nach dem Stopp der Feuerwalze.
Das Bild bei 1.280 × 800 zeigt daneben nur den Anfang von „In Gegnerhand“.
[`ObjectiveLabel`](../../Game/Objectives.cs) berücksichtigt den Fensterrand.
Das später gezeichnete F6-Fenster liegt über dem rechten Teil des Texts.
Oben bleibt „Gegner hält Graben B“ sichtbar. Das erklärt den verkürzten
Text ohne Annahme eines fehlerhaften Besitzwechsels.

**Gleicher Sieg, andere Kosten.** In der [festen Serie](../../Checks/AttackSeries.cs)
beginnt die Feuerwalze nach drei Sekunden und die Reserve marschiert
nach zwölf Sekunden. Die Bedienprobe folgt dem Handbuch mit fünf und
zehn Sekunden. Beide Reihen getrennt beurteilen.

| Weg von Zug 1 in der Serie | Siege | Erste Einnahme im Mittel | Ausgefallene Trupps insgesamt | Ablösung nötig |
| --- | ---: | ---: | ---: | ---: |
| Hang | 72/72 | 39,74 s | 83 | 18/72 |
| Mulde | 72/72 | 49,50 s | 66 | 3/72 |

In 17 Paaren beginnt nur der Hang mit Wachen, in zwei nur die Mulde.
Bei Blau auf Normal und Startwert 1917 nimmt der direkte Zug B nach
42 s, über die Mulde nach 47,5 s. Dafür sind vier bzw. acht Trupps
einsatzbereit. Beim normalen Übungsstart 1916 bleiben beide Wege bei
vier. Die Finte bringt in diesem Fall sieben zurück, gewinnt insgesamt
aber nur 66/72 Mal. Diese Werte betreffen die Übung. Die Kampagne in
Serre hat eigene Ziele und eine eigene [Prüfreihe](../../Checks/SerreBalance.cs).

**Übergang.** Die [erste Aufnahme](Serre-Sofort.png) zeigt sieben
Gerettete, davon sechs einsatzbereit. T03 ist verwundet und fehlt in
der Startgruppe. Im [anderen Bericht](Serre-Ablösung.png) reichen sechs
Gerettete nur für fünf Einsatzbereite. T20 bis T22 halten zunächst B.
Der [Grenztest](../../Checks/SerreJournal.cs) prüft beide Seiten mit
34 und 35 von 140 Stärkepunkten sowie die Kennungen in jedem Schritt
bis zur Ankunft nach zwölf Sekunden.

**Historische Stichprobe.** Die Gehölze John, Luke, Mark und Matthew
und den Anstieg zur Gegenstellung beschreibt
[John Masefield, *The Old Front Line*, S. 31–33](https://www.gutenberg.org/cache/epub/20616/pg20616-images.html).
Die vier Gehölze sind in [`Landscapes.Serre`](../../Core/Landscapes.cs)
eingetragen. [Andrew Jacksons Geländegang, Sheffield Memorial Park bis Railway Hollow Cemetery](https://www.pals.org.uk/visit.htm)
beschreibt das Gefälle und den offenen Hang. Das [Dossier](../Somme-1916.md#mulde-und-sicht-am-gegenhang)
kennzeichnet die versetzte Kante, den [Posten bei (33,16)](../../Core/Scenario.cs)
und den [Angriff beider Seiten vom Westhang](../../Core/Coordinated.cs)
als Spielentscheidungen. Die Quellen stützen das Gelände. Die genaue
Wirkung des Wegs und der spätere Folgeeinsatz gehören zur Übung.

## Wo der Gegner noch schwankt

Die [erste und zweite Stichprobe](../Spielreview.md#was-die-ki-vergleiche-messen)
umfassten zusammen 200 Starts pro Paarung. Mit MG-Sektoren erreichten
damals 2 von 36 Seitenvergleichen und 13 von 24 Stufenvergleichen das
Ziel. In der [neuen Gesamtprüfung](Balance-1700018.csv) mit 300 Starts
ab 1700018 sind es 36/36 und 24/24. Auch die 12 und 8 Standardfälle
bestehen. Insgesamt gab es 24 Remis in 33.600 Partien. Die neuen Starts
und die größere Stichprobe schließen einen direkten Paarvergleich mit
dem ersten Bericht aus. Eine gesonderte Gegenprobe verwendet daher
dieselben 200 Starts wie damals.

**Beaumont-Hamel, HQ, Schwer gegen Schwer, nur MG-Sektoren.**
Blau hatte auf den alten Starts selbst gegen die klassische Gold-KI
eine gute Bilanz. Die [Wiederholung](Beaumont-HQ.csv) trennt diese
Frage von der Seitenbalance. Jede Zeile verwendet dieselben 200
Startwerte, je 100 ab 1200018 und 1300018. Es gab keine Remis.

| Blau | Gold | Zuerst geplant | Siege Blau vorher | Siege Blau jetzt |
| --- | --- | --- | ---: | ---: |
| Aktuell | Aktuell | Blau | 0 | 101 |
| Aktuell | Aktuell | Gold | 0 | 98 |
| Klassisch | Aktuell | Blau | 9 | 4 |
| Aktuell | Klassisch | Blau | 194 | 194 |
| Klassisch | Klassisch | Blau | 45 | 45 |

Beim Tausch der Planungsreihenfolge verändern sich in 155 von 200
Partien Sieger oder Endschritt, in 47 der Sieger. Bei 1200019 bleiben
die Ziehungen für die Eröffnungen 77 und 93. Die blaue Kaserne bei
(6,6) hat in Schritt 20 unterschiedliche Kennungen. In Schritt 193
weicht die Stärke eines goldenen Infanterietrupps bei (32,8) ab
(110 bzw. 87). Blau verliert in Schritt 687 bzw. gewinnt in Schritt
655. Die Beobachtung belegt eine Abhängigkeit von der Reihenfolge.
Ob die Kennungen dafür ausschlaggebend sind, bleibt offen.

**Stufen getrennt betrachten.** Auf 300 weiteren Starts ab 1800018
gewinnt Schwer gegen Normal als Blau 181-mal und als Gold 249-mal.
Das reicht zusammen für 71,67 %. Der größte Abstand zwischen den
Seiten liegt in der Gesamtprüfung bei MG und Wetter auf Normal gegen
Leicht (289 zu 158, zwei Remis). Auf weiteren 300 Starts ab 2000018
bestätigt er sich mit 296 zu 157 und zwei Remis. In beiden Fällen
steht die höhere Stufe einmal auf jeder Seite.

Die [klassische Referenz](Referenz-MG.csv) ergibt insgesamt 18.955
von 19.200 Siegen mit neun Remis, 105 Siege weniger als vor der Änderung.
Alle 96 Fälle erreichen mindestens 92 %. Die [Versuchsbeschreibung](../KI-Balance.md#eröffnungen-mit-mg-sektoren)
trennt Training, Validierung, nachgeprüfte Paarungen und unabhängige
Kontrollen. Der Gegner nutzt die eingebaute Planung ohne trainiertes
Modell. Die [lokalen Trainingsreihen](../KI-Training.md) und die
Autonomie eigener Trupps sind gesonderte Fragen.

## Nächste Schritte

Bei den geprüften Abläufen gab es weder einen Spielabbruch durch einen
Fehler noch einen verlorenen Spielstand. Die Aufwände sind Schätzungen
für die erste Untersuchung. Neue Grenzwerte sind Vorschläge.

| Rang und Wirkung | Kleinster nächster Schritt | Aufwand | Erfolg und Gegenprobe |
| --- | --- | --- | --- |
| 1 · Vergleichbare Schwierigkeit auf beiden Seiten | In Beaumont-Hamel bei MG und Wetter den ersten Kauf und das erste Ziel von Normal gegen Leicht getrennt variieren. Zuerst die Reaktion auf die gegnerische Eröffnung vergleichen. | 1–2 Tage | Vorschlag für 300 neue Starts je Seite nach Auswahl auf Trainings- und Validierungsdaten. Normal gewinnt auf jeder Seite mindestens 60 %, zusammen mindestens 70 %. Die bisherigen Ziele bei gleicher Stufe und gegen die klassische KI bleiben erfüllt. |
| 2 · Eindeutige Anzeige in der Angriffspause | Bei geöffnetem F6-Fenster den Besitztext von B auf der freien Seite des Markers platzieren. Die Vorschau und die Warnung vor eigenen Geschossen mitprüfen. | ½ Tag | Bei 1.280 × 800 und 1.024 × 640 sind Besitzer, Risiko und Ziel auf beiden Seiten lesbar. Nach Schließen und erneutem Öffnen bleiben die Befehle erhalten. |
| 3 · Gleichmäßige Kamerafahrt | Für die fünf [wiederkehrenden Stellen](Verdun.md#wo-sich-die-spitzen-wiederholen) Suchziel, Aufrufer und besuchte Felder mit dem Nachbarschritt vergleichen. Erst danach doppelte Arbeit reduzieren. | ½–1 Tag | Vorschlag für die Wiederholung der sechs Läufe. Keine dieser Positionen liegt dreimal bei mindestens 25 ms. Die 1.002 Prüfsummen, die Bildqualität und alle bisherigen Grenzwerte bleiben erhalten. |
| 4 · Einfluss der Planungsreihenfolge verstehen | Ab Startwert 1200019 den ersten abweichenden Befehl, Gleichstand und Treffer aufzeichnen. Anschließend die anderen 46 Siegerwechsel prüfen. | ½–1 Tag | Den ersten ursächlichen Unterschied an einem gleich gestarteten Paar reproduzieren. In der unveränderten Reihenfolge müssen Gewinner und Endschritte wieder exakt stimmen. |

## Prüfprotokoll und offene Fragen

- Lokal auf macOS 27.3 arm64, Apple M2 Pro, .NET SDK 10.0.405 und
  Godot 4.8 .NET. `./pruefen.sh`, die erneute Release-Suite mit
  `--mit-spielen`, 27 Python-Tests und die Einzelprüfungen für Züge,
  Zugbuch, Befehlsfolgen, Angriffsplan, Zielwahl, Feld-KI, Spielstände,
  Verdun-Dateien, Karten, Übungsheft und Netzwerk bestanden. Für das
  flüchtige TLS-Testzertifikat lief die Netzwerkprobe außerhalb der Sandbox.
- Debug-Spiel und Export bestanden Gefechts-, Zugbuch- und Angriffsprobe.
  Der signierte arm64-Export bestand zudem Paket- und Serre-Test.
  Die fensterlose Metal-Kopie enthielt dieselben `Redoubt.pck`,
  `Redoubt.dll` und `Core.dll` wie die geprüfte App. Geprüft wurden
  Zoom 2, Zoom 10 und Übersicht für beide Seiten sowie die Kampagne
  bei 1.024 × 640 und 3.456 × 2.168. Für die Vollbildmessung lief die
  reguläre App. Der Export entstand vor dem Commit im Arbeitsbaum.
  Danach änderten sich nur Prüfungen und Dokumentation.
- Auf `7f51610` liefert `--serre-vergleich` zweimal dieselben 576
  Zeilen. Bis auf die Revision stimmen sie mit der alten Serie überein.
  `python3 -B Checks/vielfalt.py docs/Angriff/Vielfalt` reproduziert den
  [Paarvergleich](../Angriff/Vielfalt/Vergleich.csv). Die 1.000
  HQ-Gegenproben nach dem [früheren Verfahren](../Spielreview.md#warum-der-vergleichsgegner-zählt)
  stimmen in allen Wiederholungen in Sieger und Endschritt überein.
  [KI-Reihen](../KI-Balance.md#eröffnungen-mit-mg-sektoren) und
  [Bildzeiten](Verdun.md#vergleichsgrenze-und-wiederholung) haben
  eigene Wiederholungsanleitungen.

Seit der ersten Prüfung sind der Widerspruch beim Marsch und die
einseitige Serie auf Schwer behoben. Die Folgen eines Angriffs sind vor
dem Wechsel in die Verteidigung sichtbar. Ob Menschen die Aufstellung
vorhersagen, bewusst warten oder freiwillig neu beginnen, bleibt offen.
Für die älteren und neuen Bildzeiten ist wegen der unterschiedlichen
Gefechtsverläufe kein direkter Geschwindigkeitsvergleich möglich.
