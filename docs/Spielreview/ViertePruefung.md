# Redoubt · Viertes Spielreview vom 27. Dezember 2026

**Zeige die erste gefährliche Feuerlinie schon vor dem Klick auf
„Walze auf B“.** Im [Pausenbild](Serre/Vorschau.png) warnt F6 vor
Linie 1 für Zug 1. Die Karte zeigt gerade den Weg von Zug 2. Erst
[nach dem Einplanen](Serre/Geplant.png) sieht man, wo die vier Linien
liegen. Eine Markierung in der Vorschau würde helfen, die Startzeit
direkt auf der Karte zu prüfen.

[Redoubt Game Review](../../skills/redoubt-game-review/SKILL.md) auf
`1c63747` nach Umsetzung und Code-Review. Ausgangspunkt sind die
[vier Empfehlungen der dritten Prüfung](Nachpruefung.md#nächste-schritte)
auf `fe0b2b9`. Untersucht wurden vorgegebene Befehle in Serre,
Computergegner in Beaumont-Hamel und die Darstellung auf Apple Silicon.

## Die vier bisherigen Empfehlungen

| Aufgabe | Ergebnis |
| --- | --- |
| Mehr Gegenwehr auf Normal | **Erfüllt.** In den [vier getrennt geprüften Paarungen](Gegenwehr.md#vier-getrennte-prüfungen) gewinnt die schwächere Seite 141, 127, 73 und 70 von je 300 Partien. Ziel waren mindestens 30. Kein Remis. Auch die Vergleiche bei freier Auslosung und gegen die klassische KI bestehen. |
| Bildzeiten in Verdun | **Erfüllt** für die geforderte Diagnose und die [sechs regulären Läufe](#sechs-reguläre-läufe). Alle bestehen. An den sechs benannten Stellen tritt keine dreifache Spitze auf. An vier anderen Kombinationen aus Seite und Bild bleiben wiederkehrende Spitzen. |
| Zug und Linie bei eigener Feuerwalze | **Erfüllt.** Die [864 Partien](Gegenwehr/Feuerlinien.csv) zeigen Zug, Linie und Grund der möglichen Überschneidung. In allen 7.755 Schritten mit akuter Gefahr hat die Geschosswarnung Vorrang. |
| Lesbare Batteriestärke | **Erfüllt.** [Bei zwei Wegen](Serre/Einschlag.png) weicht die Tafel „Deckung“ aus, „Direkt“ steht weiter in F6. [Bei nur einem Weg](Serre/Stopp.png) entfällt das zweite Schild. Die Taste zeigt auch bei verdeckter Batterie „B1 · 2/3“. Geprüft für beide Seiten bei 1.280 × 800 und 1.024 × 640. |

## Acht Bereiche

| Bereich | Urteil und Maßstab | Grenze |
| --- | --- | --- |
| Spielspaß | **Offen.** Im [Übungsversuch](../../Checks/AttackSeries.cs) lässt sich die Reserve zurückhalten, in der [Kampagne](../Angriff/Vielfalt/Aufholen.csv) ein festgefahrener Angriff ablösen. | Ob Warten als bewusste Entscheidung, fehlende Möglichkeit oder Stillstand erlebt wird, bleibt offen. Wie vereinbart fand keine [menschliche Spielprobe](../Spieltest.md) statt. |
| Taktische Tiefe | **Erfüllt** für Planwechsel mit Folgekosten. [72 Paare](#was-die-startzeit-kostet) zeigen Unterschiede bei Einnahme, Ausfällen und Ablösung. | Beide direkten Pläne gewinnen die Übung immer. Die Kampagnenprobe verläuft je Seite anders. |
| Historische Authentizität | **Erfüllt** für den [Anstieg und die Gehölze bei Serre](#welcher-teil-des-hangs-belegt-ist). | Der genaue Sichtbereich des Postens ist eine Spielannahme. Truppen und Material anderer Karten wurden hier nicht untersucht. |
| KI-Qualität | **Teilweise.** Die [vorgegebenen Quoten](Gegenwehr.md#freie-auslosung-und-vergleichsgegner) bestehen. Gegen den [sofortigen HQ-Angriff](#warum-gold-auf-normal-gegen-blau-auf-schwer-kaum-gewinnt) bleibt Gold mit zwölf Infanterietrupps ohne Sieg. | Das ist ein Befund zu unterschiedlichen Stufen im HQ-Gefecht mit MG-Sektoren und schwachem Wetter. Er gilt weder für die [Autonomie](../../Core/Autonomy.cs) eigener Trupps noch für [lokale Trainingskandidaten](../KI-Training.md). |
| Grafik und Atmosphäre | **Teilweise.** Bei gleicher Lage bleiben Auftrag und Seite in drei Zoomstufen erkennbar. Beim [Einschlag](Serre/Einschlag.png) sind B, die Batteriestärke und die Gefahr lesbar. | Der räumliche Bezug zur ersten Linie fehlt in der Vorschau. Standbilder belegen keinen Eindruck von Bewegung oder Ton. |
| Bedienbarkeit | **Teilweise.** Die [Bedienprobe](../../Game/AttackCheck.cs) bestätigt Auswahl, Korrektur und Feuerstopp. Ein Klick auf eine Wegtafel erteilt keinen Befehl. | „0 Risiko“ beim ausgewählten Zug und die Warnung für einen anderen Zug beziehen sich auf verschiedene Gefahren. Im [Bildpaar](#vom-pausenbild-zum-feuerstopp) fehlt zunächst die zugehörige Linie. |
| Performance | **Erfüllt** für die [Vollbildgrenzen](#verdun-im-vollbild). Je Lauf traten 15 bis 56 lange Abstände auf. 134 von 187 langen Abständen fallen auf einen Wechsel der Detailstufe. | Adaptive Langläufe in Verdun. Keine neue Zeitreihe für kurze oder native Vollbildläufe. |
| Codequalität | **Erfüllt** für die geprüfte Trennung von Vorschau und Ausführung. [Zeitaufträge](../../Checks/TimedOrders.cs) und [Angriffsplan](../../Checks/AttackChecks.cs) decken Ablehnung, Empfängerwechsel und beide Seiten ab. | Gespeicherte Partien und Duellprotokoll wurden separat geprüft. Die Gleichheit der Prüfsummen gilt für die getesteten Abläufe. |

## Vom Pausenbild zum Feuerstopp

Im [Angriffsplan in Serre](../Spielhandbuch.md#angriffsplan-in-serre)
steht die Uhr. Der Spieler kennt das Ziel, die geschätzte Ankunft
der Spitze, bekannte Gefahren und Lücken in der Sicht. Nach dem Klick
auf „Mulde“ vergleicht [Session.PlanMarch](../../Core/TimedOrders.cs)
die Wege anhand der aktuellen `BattleView`. Die Sitzung verlangt genau
einen vollständigen Zug. Bei zusätzlich ausgewähltem Geschütz meldet
sie, dass es keinen Auftrag erhält. Der Zug behält Spitze, Ziel, Weg
und Zeit auch beim Wechsel zur Batterie. Bei
Fälligkeit ruft [RunSteps](../../Core/OrderPlan.cs) für die ausstellende
Seite `DispatchNow` auf. Ein inzwischen blockierter Marsch entfällt
mit Rückmeldung.

Die [Vorschau](Serre/Vorschau.png) bei +14 s zeigt für Zug 2
„0 Risiko“ und drei unbekannte Felder. [MarchRoute.Danger](../../Core/MarchRoutes.cs)
zählt die bekannten Gefahren auf diesem Weg. Die Warnung darunter
bezieht sich auf den bereits geplanten Marsch von Zug 1 und die
eigene Feuerwalze. [AttackPanel](../../Game/AttackPanel.cs) zeichnet
die Nummern nur für [vorgemerkte Aufträge](Serre/Geplant.png).
Der Wechsel der Auswahl erklärt den unterschiedlichen Empfänger.
Die fehlenden Linien vor dem Klick bleiben ein eigenes Problem.

Beim [Einschlag auf Blau](Serre/Einschlag.png) bietet der direkte Weg
zwölf Sekunden bei sechs gefährdeten Feldern. Der gedeckte Weg kostet
1,5 Sekunden mehr und halbiert die Zahl der bekannten Gefahrenfelder.
Beim [Stopp auf Gold](Serre/Stopp.png) bleibt „Geschoss im Flug“
sichtbar, bis die aktuelle Gefahr vorbei ist. Der Test erfasst auch
erneutes Öffnen, Links-, Umschalt- und Rechtsklick sowie die Vorschau
unter dem Mauszeiger.

Die [Feuerprobe](Feuerzeiten.cs) setzt Zug 1 sofort und die Reserve
nach zwölf Sekunden in Marsch. Je Startzeit prüft sie zwölf Startwerte
auf beiden Seiten und drei Stufen. Die Tabelle zeigt die erste
erwartete Überschneidung auf dem Weg von Zug 1 vor und nach dem
Einplanen sowie die Zahl der Partien mit tatsächlich beobachteter
Gefährdung durch eigene fliegende Geschosse.

| Start | Blau, erste Linie | Blau, Gefahr | Gold, erste Linie | Gold, Gefahr |
| --- | ---: | ---: | ---: | ---: |
| +3 s | 4 | 0/36 | 4 | 0/36 |
| +8 s | 1 | 36/36 | 3 | 0/36 |
| +14 s | 1 | 36/36 | 2 | 36/36 |

Über alle zwölf Startzeiten von +3 bis +14 s waren in 584 von 864
Partien eigene Trupps gefährdet. Das ist keine Trefferzählung.
In 254.796 Schritten stimmte die akute Warnung mit
[OwnBlastRisk](../../Core/RollingFire.cs) überein. Die
Wegprognose bleibt vorsichtig. Sie berücksichtigt die gesamte Linie
und kennt künftige Pausen der Trupps und die Streuung noch nicht.
Die [Grenzfälle](../../Checks/AttackChecks.cs) prüfen auch Standort,
Verschieben, Rücknahme, Streichen und eine Lage ohne Feuerauftrag.

## Was die Startzeit kostet

Die drei Pläne aus der [Übungsreihe](../Angriff/Vielfalt/Uebung.csv)
nutzen jeweils dieselben Startwerte, Seiten und Stufen. Die Reserve
startet nach zwölf Sekunden. In allen drei Varianten gelingt der
Auftrag 72-mal. Gezählt sind die erste Einnahme im Mittel,
die Summe der Ausfälle und die Fälle mit nötiger Ablösung.

| Weg und Feuerbeginn | Einnahme | Ausfälle | Ablösung |
| --- | ---: | ---: | ---: |
| Hang +3 s | 39,74 s | 83 | 18 |
| Hang +14 s | 42,96 s | 185 | 51 |
| Mulde +3 s | 49,50 s | 66 | 3 |

Die spätere Walze führt in 28 von 72 Paaren am Hang zu einer früheren
Einnahme und in zehn zu weniger Ausfällen. In 40 Paaren braucht nur
der spätere Plan die Wache, in sieben nur der frühere. Bei Blau auf
Leicht mit Startwert 1916 fällt in beiden Plänen ein Trupp aus. Mit
+3 s sind sechs Trupps einsatzbereit, mit +14 s fünf. Damit müssen im
zweiten Fall T20 bis T22 die ersten zwölf Sekunden übernehmen.

In 265 der 576 Übungspartien ist mindestens ein geretteter Trupp
vorerst nicht einsatzbereit. Das ergibt sich aus acht ursprünglichen
Trupps abzüglich Ausfällen und Einsatzbereiten. In 82 Partien muss
die Wache trotz höchstens zweier Ausfälle beginnen.

Im [Zugbuch](../../Core/SerreJournal.cs) ist ein Trupp mit mindestens
einem Viertel seiner Stärke einsatzbereit. Unter der Hälfte gilt ein
überlebender Trupp zugleich als verwundet. Der [Rückblick](Serre/Rueckblick.png)
nennt Rückkehrer und Verwundete nebeneinander. In der abgebildeten
Partie fehlt T04 bei den Rückkehrern. In anderen Lagen kann eine
Kennung in beiden Listen stehen. Beim [Beginn der Verteidigung](../../Game/Journal.cs)
ist „Verwundet zurück“ bereits ausdrücklich ausgewiesen.

In der [Kampagne](../Angriff/Vielfalt/Aufholen.csv) mit Startwert
1916 auf Normal hält Blau nach Ablösung und Hilfe B 120 Schritte
und gewinnt. Gold erreicht mit derselben Entscheidung in seiner Lage
nur 86 Schritte am Stück. Die Wache des Zugbuchs gehört zur Übung.

## Warum Gold auf Normal gegen Blau auf Schwer kaum gewinnt

Mit [frei gezogenen Eröffnungen](Gegenwehr.md#freie-auslosung-und-vergleichsgegner)
auf den 300 Starts ab 3000018 liegt Normal gegen Normal bei 147 zu
153 Siegen. Normal gewinnt gegen Leicht als Blau 232-mal und als Gold
283-mal bei einem Remis in den 600 Partien. Gegen die klassische KI
erreicht Normal 299 bzw. 300 Siege. Schwer gewinnt gegen Normal als
Blau 290-mal, als Gold 241-mal, ohne Remis. Das Stufenziel von
mindestens 70 % über beide Seiten ist erfüllt.

Die [Gegenprobe](Gegenwehr/Vorstoss.cs) ändert in einer Kopie des
Spielkerns zwei Merkmale. Blau spielt immer auf Schwer, Gold auf
Normal. Jeder der 300 Starts läuft mit und ohne sofortigen Vorstoß
von Blau gegen drei fest gewählte Gold-Pläne. Der gemischte Zug
besteht aus acht Infanterie- und vier Scharfschützentrupps. Der
[Kontaktzuschlag](Gegenwehr.md#was-der-erste-kontakt-ändert) erhöht
die Priorität von B nur bei einer sichtbaren Bedrohung.

| Plan von Gold | Siege Blau mit Vorstoß | Siege Blau ohne Vorstoß | Remis mit / ohne |
| --- | ---: | ---: | ---: |
| 0 · Zwölf Infanterietrupps | 300 | 278 | 0 / 1 |
| 1 · Gemischter Zug mit Kontaktzuschlag | 276 | 145 | 0 / 0 |
| 2 · Gemischter Zug ohne Kontaktzuschlag | 276 | 288 | 0 / 0 |
| Gemäß Los aus 0 und 1 | 290 | 211 | 0 / 1 |

Die letzte Zeile ist eine Auswahl aus den [1.800 Partien](Gegenwehr/Vorstoss.csv).
Bei `Los_Gold` unter 50 gilt Plan 0, sonst Plan 1. Mit Vorstoß
stimmen alle 300 Sieger und Endschritte mit der
[regulären Serie](Gegenwehr/Balance-3000018.csv) überein.
Mit Vorstoß ändern sich beim Tausch zwischen 1 und 2 weder Ausgang
noch Endschritt. Ohne Vorstoß ändert sich der Sieger 155-mal.
Damit hängt die Wirkung des Zuschlags vom Vorgehen des Gegners ab.
Ob und wann Gold die Gefahr am HQ erkennen kann, ist noch offen.

`ImmediateAttack` überspringt die erste [Zuteilung zu den Gräben](../../Core/Strategy.cs)
und erlaubt [einigen Trupparten](../../Core/BattlePlanner.cs) das
frühe HQ-Ziel. Die Probe ändert beides zusammen. Sie belegt keine
einzelne Ursache für den Unterschied zwischen den Seiten.
Die ausgelieferte KI behält den Vorstoß. Die 300 Starts sind jetzt
bekannt und eignen sich nur noch für Vergleiche.

## Welcher Teil des Hangs belegt ist

Das [Ortsdossier zu Serre](../Somme-1916.md#mulde-und-sicht-am-gegenhang)
trennt die Geländeform von der Übungsregel. [John Masefield, *The Old Front Line*, S. 31–32](https://www.gutenberg.org/cache/epub/20616/pg20616-images.html)
nennt John, Luke, Mark und Matthew und beschreibt den Anstieg zur
gegnerischen Stellung. Auf der [Karte](../../Core/Landscapes.cs)
stehen die vier Gehölze in dieser Folge. [Andrew Jacksons Geländegang vom Sheffield Memorial Park zum Railway Hollow Cemetery](https://www.pals.org.uk/visit.htm)
beschreibt den offenen Hang für nachfolgende Angriffswellen.
Beide Fundstellen wurden erneut eingesehen. Die genaue Sicht am
1. Juli 1916 lässt sich daraus nicht ableiten. Die [Lage des Postens](../../Core/Scenario.cs)
auf (33,16) und der [Angriff beider Seiten vom Westhang](../../Core/Coordinated.cs)
machen die beiden Wege für die Übung vergleichbar.

## Verdun im Vollbild

Apple M2 Pro, macOS 27.3 arm64, Godot 4.8 .NET, Metal Forward+,
3.456 × 2.168, Startwert 23061916, 48 Trupps bei C.
Nach 55 Bildern Vorlauf folgen je Prozess 15 Kamerafahrten mit
480 Bildabständen. Die [Projektgrenzen](../Abnahme.md#messung-und-grenzwerte)
sind 58,8 bis 61,2 FPS und höchstens 72 Abstände ab 25 ms je Lauf.

### Was bei Bild 282 Zeit kostet

Zwei getrennte [Diagnoseläufe auf Blau](Fahrten/Wechsel.csv) messen
die Zeit des Hauptthreads. Im zweiten Lauf bleibt die Detailstufe der
Fußtruppen auf der mittleren Stufe. Die übrige Darstellung passt
sich weiter an. Bei Bild 282 wechseln im ersten Lauf 27 Trupps.
Die Restzeit enthält Wartezeiten und Unterbrechungen. Die GPU kann
gleichzeitig arbeiten, ihre Zeit wird nicht hinzugezählt.

| Bild 282, ms | Figurenwechsel | Geländewechsel | Übrige CPU | Rest | Abstand |
| --- | ---: | ---: | ---: | ---: | ---: |
| Normal | 0,865 | 0,313 | 12,018 | 10,501 | 23,696 |
| Feste Figuren | 0 | 0,385 | 14,932 | 11,431 | 26,748 |

Bei den 15 Übergängen ab Bild 282 im Abstand von 480 Bildern liegt
der Median bei 16,747 ms, mit festen Figuren bei 22,734 ms. Kein
Übergang im ersten und drei im zweiten Lauf erreichen 25 ms.
Über jeweils 7.200 Bilder sind es 16 bzw. 17 lange Abstände.

In beiden Läufen liegt die übrige CPU-Zeit bei allen 15 Übergängen
über der Zeit beider [Nachbarbilder](Fahrten/Umfeld.csv). Spielschritt
und Zahl der Explosionen bleiben innerhalb jedes Dreiervergleichs
gleich. Bei normaler Detailwahl liegen die drei Mediane bei 7,101,
14,748 und 4,867 ms. Bei festen Figuren sind es 6,204, 13,429 und
5,142 ms. Die Ursache liegt noch nicht fest. Ein einzelnes Paar
trennt den Einfluss der Reihenfolge und der Systemlast nicht.
Ein Vorteil fester Figuren lässt sich daraus nicht ableiten.

### Sechs reguläre Läufe

Alle sechs [Einzelmessungen](Fahrten/Laeufe.csv) erfüllen die Grenzwerte.
Die Tabelle nennt die drei Werte je Seite in Rundenfolge. Runde 2
begann mit Gold. Die 3D-Auflösung lag zwischen zwei Dritteln und
drei Vierteln der nativen Auflösung.

| Seite | FPS | 99. Perzentil in ms | Abstände ab 25 ms | Maximum in ms |
| --- | --- | --- | --- | --- |
| Blau | 59,999 / 60,001 / 60,000 | 23,98 / 23,69 / 23,51 | 35 / 25 / 25 | 40,41 / 39,84 / 41,09 |
| Gold | 59,997 / 60,000 / 60,000 | 20,60 / 24,33 / 23,61 | 15 / 56 / 31 | 34,84 / 40,18 / 41,77 |

Die [43.530 Bilder](Fahrten/Bilder.csv.gz) einschließlich Vorlauf
stimmen mit dem [vorigen Archiv](Wege/Wiederholung/Bilder.csv.gz)
bei Schritt, Zoom, Winkel, Detailstufe und Explosionszahl überein.
Die [Mediane](Fahrten/Mediane.csv) und [Abschnitte](Fahrten/Abschnitte.csv)
ergänzen die Einzelläufe.

Bei Blau liegen alle 15 Abstände an den fünf [alten Problemstellen](Wege.md#welche-spitzen-bleiben)
unter 25 ms. Bei Bild 282 sind es 27,27 / 29,10 / 22,82 ms.
Bei 134 der 360 Detailwechsel beträgt der Bildabstand mindestens
25 ms. Ohne Wechsel gilt das für 53 von 42.840 Abständen.
Die [Spitzen](Fahrten/Spitzen.csv) treten in allen drei Läufen auf bei
Blau in Bild 1.722 und bei Gold in den Bildern 1.440, 1.722 und
4.602. Alle vier Fälle fallen auf einen Wechsel der Detailstufe.
1.722 und 4.602 liegen an derselben Stelle der Kamerafahrt wie
282, drei bzw. neun Runden später. Bei Gold in Bild 4.602 ist
kein Trupp im Bild und es gibt keine Explosion. Die sichtbare
Truppzahl allein erklärt die langen Abstände daher nicht.

Die [Spielschritte](Fahrten/Schritte.csv) stimmen bei Prüfsumme,
Explosionen und Anzahl der Wegsuchen in allen 1.002 Zeilen mit
[der vorigen Fassung](Wege/Schritte.csv) und der Wiederholung
überein. Ohne Bildausgabe dauern die Schritte 22 bis 501 im Median
0,919 ms auf Blau und 0,662 ms auf Gold. Das sind Zeiten des
Spielkerns. Sie lassen sich nicht mit einem Bildabstand gleichsetzen.

### Sichtprüfung

In der Serre-Probe mit 36 Trupps sind in Nahsicht bei Zoom 2 die
Grabenwand, Leiter und Helme zu erkennen. Bei Zoom 10 erkennt man die
laufende Einnahme von B und bei Zug 3 einen wartenden Trupp. In der Übersicht
sind alle drei Zugstärken und beide Hauptquartiere sichtbar.
Die [Qualitätsprüfung](../../Game/QualityCheck.cs) verglich Serre
und Verdun auf beiden Seiten, je drei Ansichten in nativer, adaptiver
und halber Auflösung. Pro Vergleich stimmten 35.292 Punkte der
Bedienoberfläche überein, bei Zoom 2 und 10 auch die Reliefprobe.
Die mittlere absolute Abweichung der [36 Bilder zur Vorfassung](Fahrten/Bildvergleich.csv)
betrug je Bild in Serre höchstens 0,662 und in Verdun 0,030 auf
der Skala 0 bis 255. Diese Bilder stammen aus der fensterlosen
Metal-Probe vor der letzten Platzkorrektur für F6. Die gesonderten
F6-Bilder zeigen den endgültigen Stand.

## Nächste Schritte

Kein geprüfter Ablauf war blockiert. Es gab keinen beobachteten
Datenverlust. Aufwände sind Schätzungen. Zusätzliche Zielwerte sind
Vorschläge.

| Rang und Nutzen | Kleinster nächster Schritt | Aufwand | Erfolg und Gegenprobe |
| --- | --- | --- | --- |
| 1 · Feuer vor dem Einplanen verorten | Bei einer gültigen Walzenvorschau in F6 die erste betroffene Linie und den gefährdeten Zug auf der Karte hervorheben. Den Feldzähler beim gewählten Zug als Weggefahr beschriften. | ½–1 Tag | Bei +3, +8 und +14 s stimmen Text und Markierung auf beiden Seiten vor und nach dem Einplanen überein. Zielwechsel und Streichen aktualisieren die Markierung. Bei ungültigem Ziel verschwindet sie. Akute Warnungen, B1 und beide Wegangaben bleiben bei beiden Fenstergrößen lesbar. |
| 2 · Gegenwehr am Hauptquartier ermöglichen | Für Gold auf Normal beim ersten sichtbaren HQ-Angreifer Zeitpunkt, eigene freie Trupps und Abwehrbefehl prüfen. Dann eine örtliche Reserve gegen die heutige Zuteilung testen. | 1–2 Tage | Nach Training und Validierung gewinnt Gold in Beaumont-Hamel gegen den unveränderten Vorstoß auf Schwer in beiden festen Eröffnungen je mindestens 15 von 300 neuen, getrennt reservierten Starts. Schwer bleibt über beide Seiten bei mindestens 70 %. Auf Normal gewinnen beide Seiten in jeder Paarung mindestens 10 %. Ohne Sichtkontakt oder bei einem Angriff nur auf B darf die neue HQ-Abwehr nicht auslösen. |
| 3 · Restliche Bildspitzen eingrenzen | In Verdun auf beiden Seiten die Zeit für [Forts, Gebäude und Effekte](../../Game/Troops.cs) von der übrigen CPU-Zeit trennen. Die zwei Diagnosevarianten in umgekehrter Reihenfolge wiederholen. | ½–1 Tag | Für die 15 Übergänge ab Bild 282, insbesondere 1.722 und 4.602, sowie den Rückwechsel bei 1.440 die Zeitanteile mit beiden Nachbarbildern vergleichen. Eine Änderung erst übernehmen, wenn derselbe Anteil in beiden Reihenfolgen sinkt, die sechs regulären Läufe die Grenzwerte erfüllen und Prüfsummen sowie Bildqualität erhalten bleiben. |
| 4 · Ausfälle im Folgeeinsatz erklären | Im Gefechtsbericht und in [F7](../../Game/FieldHistory.cs) verwundete Rückkehrer und vorerst fehlende Verwundete getrennt ausweisen. | ½ Tag | Bei gleicher Zahl an Ausfällen lassen sich fünf und sechs Einsatzbereite direkt unterscheiden. Pro Trupp die Grenzen knapp unter einem Viertel, genau ein Viertel und die Hälfte der Stärke prüfen. Alte Berichte laden, Wache und Einsatzbeginn unverändert lassen. |

## Prüfprotokoll und Grenzen

- Lokal auf macOS arm64 mit .NET SDK 10.0.405. Zweimal
  `./pruefen.sh`, 28 Python-Tests und die Einzelprüfungen für Zielwahl,
  Feld-KI, Feuerwalze, Angriffsplan, Mulde, Züge, Befehlsfolgen,
  Spielstand, Verdun-Datei, Netzwerk, Verdun, Übungsheft und Landkarten
  bestanden. Der signierte Export bestand die Paketprüfung.
  Die Bildproben nutzten die fensterlose Metal-Vorlage. Die Vollbildläufe
  nutzten die reguläre App.
- Nach dem Code-Review liefen `--zugbuch`, `--serre-aufholen`,
  zweimal `--serre-vergleich` und
  `python3 -B Checks/vielfalt.py docs/Angriff/Vielfalt`. Die 576
  Übungsabläufe und acht Kampagnenverzweigungen stimmen bis auf die
  Revision mit den [Archivdaten](../Angriff/Vielfalt.md) überein.
  Die 864 Feuerproben ließen sich bytegleich wiederholen. Die ersten
  neun Spalten stimmen mit der [vorigen Serie](Feuerzeiten.csv) überein.
  Bei +3 und +14 s stimmen Risiko, Endschritt und Prüfsumme in allen
  144 Fällen auch mit den Übungen überein.
- Die [Auswahl und Prüfung der Eröffnungen](Gegenwehr.md) trennt
  Training, Validierung und reservierte Starts. Die 1.200 getrennten
  Partien und die 3.900 regulären Vergleiche ab 3000018 sind je
  bytegleich wiederholt. In der breiten Archivreihe wurden 1.900
  betroffene Partien neu berechnet. Die Kontrollen
  `--balance 1700018 20 --alle-varianten` und
  `--eroeffnungen 1000018 20 --alle-varianten` bestätigten 2.240
  bzw. 1.920 Einträge. Die 1.800 Vorstoßvergleiche waren bei
  Wiederholung identisch.
- Für die Diagnoseprogramme je eine eigene [Prüfkopie des Spielkerns](Gegenwehr.md#nachprüfen)
  mit [Vorstoss.cs](Gegenwehr/Vorstoss.cs) oder
  [Feuerzeiten.cs](Feuerzeiten.cs) kompilieren. Ersteres ohne Argumente,
  letzteres mit `--linien` ausführen. Für die zeitlichen Messungen
  zweimal `--verdun-schritte` und die
  [Vollbildmessung](Verdun.md#vergleichsgrenze-und-wiederholung)
  mit `--scenes lang --rounds 1 2 3 --alternate` verwenden. Die
  [Detailprobe](../Erweiterungen.md#bildzeiten-vergleichen) separat ausführen. Für das
  Umfeld jeweils die unmittelbar vorhergehende und nachfolgende
  Bildnummer aus `detail_rows` ergänzen.

Gegenüber der dritten Prüfung ist die schwächste feste Paarung auf
Normal von null auf 70 Siege gestiegen. Dafür sinkt auf den alten
Starts ab 1700018 die Zahl der Siege von Normal gegen Leicht von
289 auf 230 bei Blau und von 288 auf 279 bei Gold. Beide bleiben
über dem Ziel. Neu sind Zug und Linie in F6 sowie der freie Blick auf
B1. In Verdun bestehen diesmal sechs von sechs Läufen. In der vorigen
Prüfung waren es neun von zwölf. Eine allgemeine Beschleunigung lässt
sich daraus nicht ableiten. Offen bleiben der erste für Gold erkennbare
Angriff aufs HQ, die Ursache der zusätzlichen CPU-Zeit und die Wahrnehmung
durch Spieler.
