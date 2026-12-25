# Angriffsplan in Serre

**Blau gewann durch den frühen Einsatz der Reserve 23,25 Sekunden
bei der Einnahme von Graben B.** Gold war mit später Reserve
0,25 Sekunden schneller.
Diese Beobachtung stammt aus dem [automatischen Vergleich](Angriff/Serre.csv)
für [#289](https://github.com/dr-dimitri/redoubt/issues/289) mit dem
Startwert 1916 auf Normal. Die [Anleitung](Spielhandbuch.md#angriffsplan-in-serre)
beschreibt einen eigenen Versuch, der [Spieltest](Spieltest.md#serre--wege-reserve-und-rückkehrer)
die freiwillige Rückmeldung.

Der [Vergleich für #303](Angriff/Vielfalt.md) ändert jeweils eine
Entscheidung bei gleicher Ausgangslage. Er trennt die Übung von der
Kampagne und prüft außerdem, welche Befehle in ruhigen Phasen von
Verdun möglich waren.

![Wegvergleich in Serre](Angriff/Plan.png)

## Warnungen unter Zeitdruck

Bei [#300](https://github.com/dr-dimitri/redoubt/issues/300) gingen beide
Züge vor dem ersten Takt direkt auf B, Zug 1 sofort und Zug 2 nach 12 s.
Mit Walze nach 14 s, Startwert 1916 auf Normal, fehlte der Hinweis in
13 von 18 gefährdeten Schritten bei Blau und 5 von 11 bei Gold. Jetzt
warnt F6 in allen 18 bzw. 11 Schritten vor dem Geschoss im Flug. Den
ersten davon (57 bzw. 87) prüft der [Bedientest](../Game/AttackCheck.cs)
auch unmittelbar nach dem Feuerstopp. Die Walze feuert nicht weiter.
Bei Feuer nach 3 s und ohne Walze war kein Trupp durch einen eigenen
Einschlag gefährdet. Vormerkung und Vorschau tragen eigene Hinweise.

In der Kampagne prüft die [Grenzprobe](../Checks/SerreTrial.cs) mit
Startwert 1926 die Frist auf beiden Seiten. Bei umkämpftem B ohne
Fortschritt bleiben in Schritt 1061 noch 139 Schritte. Für Einnahme und
Halten braucht man mindestens 159. Der Zeithinweis ersetzt dann den
Reservetipp. Mit 39 von 40 Einnahmeschritten in Schritt 1080 reicht
die Zeit genau, mit 38 fehlt eine Viertelsekunde. Die Übernahme zählt
als erster Halteschritt. Die 28 Vergleichsgefechte aus `--angriffsplan`
und das Protokoll von `--mit-spielen` blieben gegenüber dem Ausgangsstand
2c5cc8e bytegleich.

## Drei Entscheidungen vor B

Beide Seiten beginnen mit fünf Trupps im ersten Zug, drei in Reserve
und zwei Feldgeschützen. Die Übung macht den [Westhang für beide Seiten
vergleichbar](Somme-1916.md). Die Batterie steht auf der jeweiligen
eigenen Seite von B. Der Gegner hat zwei Züge und einen Posten.

| Seite | Plan | Kontakt | In B | B erobert | Gefährdet | Ausfälle | B gehalten | Reserve übrig | Nächster Einsatz |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| Blau | Hang | 2 s | 30,25 s | 45 s | 0 s | 4 | 30 s | 3/3 | Ablösung |
| Blau | Mulde | 2 s | 45 s | 72 s | 0 s | 2 | 30 s | 2/3 | sofort |
| Blau | Finte | 2 s | 40,5 s | 50,25 s | 0 s | 1 | 30 s | 3/3 | sofort |
| Gold | Hang | 7,75 s | 25 s | 43 s | 0 s | 2 | 30 s | 3/3 | sofort |
| Gold | Mulde | 2 s | 32,25 s | 53 s | 0 s | 2 | 30 s | 2/3 | Ablösung |
| Gold | Finte | 2 s | 46,25 s | 56 s | 0 s | 2 | 30 s | 2/3 | Ablösung |

Der [Versuch](../Checks/AttackChecks.cs) misst den ersten für die
Infanterie sichtbaren gegnerischen Kampftrupp und das erste eigene
Betreten des Abschnitts. Die spätere Übernahme verlangt alleinigen
Besitz der Grabenfelder über die Einnahmefrist. **Gefährdet** summiert
Viertelsekunden, in denen mindestens ein eigener Trupp im Wirkungsbereich
eines eigenen, bereits fliegenden Geschosses steht. Ausfälle zählen
verlorene Trupps der acht ursprünglichen, die letzte Reserve zählt
Überlebende des zweiten Zuges. Ein Verwundeter unter einem Viertel der
vollen Stärke kann überleben und trotzdem für den Folgeeinsatz fehlen.
So kommen bei Gold trotz gleicher Zahl an Ausfällen andere Aufstellungen
zustande.

- **Hang.** Zug 1 geht sofort direkt auf B. Feuerbeginn nach drei Sekunden.
  Vor Kontakt zeigt die Planung 16,5 Sekunden bis zum Ziel für die
  Spitze und fünf gefährdete Felder.
- **Mulde.** Zug 1 läuft über den Knick im Gelände. Feuerbeginn nach
  acht Sekunden. Die Schätzung beträgt 23,5 Sekunden. Fünf Felder sind
  zunächst unbekannt. Das Fehlen bekannter Gefahren garantiert keinen
  freien Weg. Abwehr, Ausweichen und die eigene Begegnung mit dem Posten
  können die tatsächliche Ankunft verzögern.
- **Finte.** Zug 1 läuft zu A und wechselt bei Schritt 81 auf B. Die
  Batterie beginnt nach drei Sekunden. Der Verteidiger zog in allen
  acht Finten seine Reserve zeitweise nach Norden. Die Gegenprobe mit
  einem einzelnen Späher ließ die Reserve in der Mitte. Nach Abbruch
  läuft die Erinnerung nach acht Sekunden aus. Ein neuer starker Angriff
  an der anderen Flanke löst eine neue Entscheidung aus.

Die [Prüfung ohne Gegner und Begleiter](../Checks/TimedOrders.cs)
verglich auf beiden Seiten jedes betretene Feld der Spitze mit der
Vorschau. Hang und Mulde stimmten bis zum letzten Feld mit dem
geplanten Weg und der angezeigten Ankunft überein.

Alle drei Pläne schicken Zug 2 bei Sekunde 12 nach B. Die Walze feuert
mit normalem Abstand. Die [28 Zeilen](Angriff/Serre.csv) enthalten
zusätzlich zwei Kontrollen pro Seite sowie je drei Pläne für die neuen
Startwerte 5072891 auf Leicht, 5072892 auf Normal und 5072893 auf Schwer.
Alle 28 Versuche erreichten die Haltefrist. Diese Reihe unterscheidet
Verluste, Zeiten und Folgebesetzung. Für die Balance sind die gleichartigen
Siege nur begrenzt aussagekräftig. Startwert und Schwierigkeit variieren
gemeinsam. Die Reihe isoliert keinen Effekt der Schwierigkeitsstufe.

## Was aus der Reserveentscheidung folgt

Die [Wiederholungsprüfung](../Checks/AttackChecks.cs) spielt den Hang
mit identischen Eingaben bis Sekunde acht und vergleicht die bisherige
eigene Sicht. In dieser Pause ergeht der Auftrag für die Reserve.
Bei vier weiteren Sekunden Wartezeit erreichte Blau B bei 30,25 s und
übernahm es bei 45 s. Bei 28 weiteren Sekunden erreichte Blau B bei
54,25 s und übernahm es bei 68,25 s. Der gespeicherte Eintrag
**B erobert** gibt den jeweiligen Besitzwechsel wieder. Ein weiterer
Versuch mit denselben Befehlen erzeugte einen identischen Bericht.
Bei Gold betrat ein Trupp B in beiden Versuchen nach 25 s. Der Besitz
wechselte nach 43 s mit früher Reserve und nach 42,75 s mit später
Reserve. Beide Male fielen zwei Trupps aus.

**Spätes Feuer.** Verschiebt man ausschließlich die Walze beim direkten
Angriff von Sekunde 3 auf 14, gerät die eigene Infanterie bei Blau
3 Sekunden und bei Gold 2,75 Sekunden in den Gefahrenbereich. Bei Gold
steigen die Ausfälle von zwei auf fünf. Die geänderte Lage beeinflusst
auch den weiteren Kampf. Die Differenz ist keine Zählung direkter
Artillerietreffer.

![In der Zeitleiste angeklickter Besitzwechsel](Angriff/Rueckblick.png)

Die [Bedienprobe](../Game/AttackCheck.cs) verwendet einen weiteren Plan
mit [Mulde, Feuer nach fünf und Reserve nach zehn Sekunden](Angriff/Befehle.png). Daher zeigt
dieser Bericht eine andere Uhrzeit als die Tabelle. Der Wechsel zur
[eigenen Linie](Angriff/Linie.png) verschiebt B nach Westen.
Beim Öffnen des Angriffsberichts aus der Verteidigung zeigt die
Zeitleiste wieder die damalige Position von B. Lesen, Zurückblättern
und ein abgebrochener Neustart lassen die gespeicherten Berichte intakt.

## Verdun nach zwei Stunden

Der [Versuch](../Checks/VerdunReserve.cs) übernimmt Startwert, Seite,
Befehlsstufe und Reihenfolge der [acht Partien aus #251](Verdun-251.csv).
Der Gegner spielt weiterhin auf Normal. Pro Partie erzeugt der Test
mit der aktuellen Simulation genau einen Spielstand bei Schritt 28.800.
Derselbe gespeicherte Zustand wird für beide Entscheidungen geladen.
Es folgt ein Beobachtungsfenster von 120 Spielsekunden mit laufender
gegnerischer KI. Die eigene Seite erteilt genau einen neuen Auftrag.
So überschreibt kein eigener Planer sofort die Reserveentscheidung.
Die übrigen Aufträge bleiben bestehen.

Der stärkste verfügbare Zug nach Zahl der verfügbaren Trupps rückt an
einen umkämpften Abschnitt mit sichtbarem Druck oder an eine andere,
vorzugsweise eigene Stellung. Bei Gleichstand entscheidet die Reihenfolge
der Ziele. Die Buchstaben folgen der [Verdun-Karte](Verdun-1916.md).
Die Werte vor und nach dem Schrägstrich gehören jeweils zum ersten und
zweiten Ziel.

| Reihe | Seite, Zug | Ziele | Besitzwechsel | Ausfälle | Versorgung gesperrt in s | Eigene Stellungen am Ende |
| ---: | --- | --- | ---: | ---: | ---: | ---: |
| 1 | Blau 1 | E / A | 1 / 2 | 16 / 11 | 0 / 0 | 3 / 2 |
| 2 | Gold 3 | F / A | 1 / 1 | 7 / 7 | 0 / 0 | 6 / 6 |
| 3 | Blau 1 | E / A | 2 / 3 | 10 / 11 | 0 / 0 | 6 / 5 |
| 4 | Gold 1 | C / B | 3 / 2 | 18 / 7 | 0 / 0 | 2 / 3 |
| 5 | Blau 2 | E / G | 1 / 1 | 20 / 12 | 4,5 / 1,5 | 2 / 2 |
| 6 | Gold 1 | G / A | 3 / 4 | 12 / 9 | 0 / 0 | 5 / 4 |
| 7 | Blau 2 | C / G | 2 / 2 | 16 / 10 | 31,25 / 0 | 1 / 1 |
| 8 | Gold 1 | D / B | 6 / 3 | 15 / 20 | 0 / 0 | 4 / 3 |

Die [16 Ergebnisse](Angriff/Reserve.csv) blieben über drei Durchgänge
gleich. In Reihe 2 verbrauchten beide Zweige je acht Nachführungen,
in den übrigen Reihen jeweils zwölf. In Reihe 7 kostete
der Marsch auf Fleury sechs zusätzliche Ausfälle und 31,25 Sekunden
ohne Lieferung. Beide Pläne hielten am Ende eine Stellung. In Reihe 2
stimmen alle erfassten Werte überein. In Reihe 1 blieb nach dem
kostspieligeren Marsch eine Stellung mehr in eigener Hand.

**Leerlauf.** Die längste Phase ohne Besitzwechsel, Ausfall,
Nachführung oder Änderung der Versorgung betrug 59,75 Sekunden.
Eine zweite Messung zählt Zeit ohne sichtbaren Kampftrupp, umkämpfte
Zone, gemeldetes Gefecht oder Nachschubsperre. Ihr Maximum betrug
70,25 Sekunden in Reihe 7 auf dem Weg nach C. Es gibt also im letzten
Drittel längere Abschnitte ohne einen dieser Anlässe. Ob die betreffende
Person in dieser Zeit eine sinnvolle Wahl sah, bleibt in der
[Spielprobe](Spieltest.md) zu klären.

## Kosten der Spielregeln auf dem M2 Pro

[24 Messpunkte](Angriff/Profil.csv) aus acht getrennten .NET-Prozessen
in zwei Gruppen zu je vier Partien. Während der Reihe liefen weitere
lokale Prüfungen. Die Zeiten sind gemessene Prozessabläufe unter dieser
Last. Das Spiel lief im Kern ohne Renderer. Das Profil enthält je
40 Spielminuten einen Messpunkt. Die beiden Speicherspalten geben den
Median der acht Einzelwerte nach einer Speicherbereinigung wieder.

| Spielminute | Verwaltet in MiB | Prozess in MiB | Wegpaar in ms | KI-Entscheidung in ms | Ereignisprüfung in µs |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 40 | 9,49 | 83,03 | 0,907 | 0,500 | 2,06 |
| 80 | 9,29 | 70,38 | 0,855 | 0,459 | 1,17 |
| 120 | 9,32 | 72,22 | 0,696 | 0,463 | 1,01 |

384 Berechnungen des Wegpaars nach Fleury benötigten im Mittel 0,820 ms.
Bei unveränderter Auswahl, Lage und Ziel verwendet das Spiel das
berechnete Paar weiter. Die 61.200 fälligen Entscheidungen beider Seiten
kosteten im Mittel 0,474 ms einschließlich Lagebeobachtung. Die 230.408
Aufrufe der Ereignisprüfung kosteten im Mittel 1,41 µs. Bei der ersten
Messung löste die Abfrage der Serre-Aufstellung auch in Verdun das Laden
der Somme-Karten aus. Die Prüfung auf die Muldenvariante erfolgt nun
zuerst. Im [Vergleich der acht Partien](Angriff/Start.csv) sank die
Gesamtzeit für 9.601 Aufrufe im ersten Drittel im Median von 468,807
auf 20,120 ms. Die Werte enthalten die einmaligen Kosten des ersten
Aufrufs im jeweiligen Prozess.

Die Liste hat Platz für 128 Momentaufnahmen. Bei Platzbedarf werden
ältere Zwischenstände ausgedünnt. An den Messpunkten enthielt sie
höchstens 127 Einträge. Selbst das Kopieren der Liste dauerte höchstens
0,0312 ms. Diese Zahl misst die Datenbereitstellung ohne Zeichnen. Der
[Rückblick](../Game/FieldHistory.cs) greift direkt auf die ausgewählte
Aufnahme zu. Beim Öffnen läuft kein Simulationsschritt.

### Versuche wiederholen

Nach `python3 build.py checks` im Projektverzeichnis ausführen. Für eine
frische Messung einen neuen Ordner verwenden. In einem vorhandenen
Ordner liest die Prüfung bereits erzeugte Stände wieder ein.

```sh
checks=Checks/bin/Release/net10.0/Checks.dll
dotnet "$checks" --angriffsplan
mkdir -p build/289/Profil
for i in 1 2 3 4 5 6 7 8
do
    dotnet "$checks" --verdun-reserve "$i" build/289/Profil
done
build/Redoubt.app/Contents/MacOS/Redoubt --headless -- --zugbuchtest --angriffsplan
```

Die Zeilen mit `profile` und `branch` ergeben ohne das erste Feld
die beiden CSV-Dateien. Die [Abnahme](Abnahme.md#angriffsplan-in-serre-und-leistung-in-verdun) dokumentiert die
getrennte Messung der tatsächlichen Bildausgabe.
