# Freie Regeln in Pozières

[Bedienung](Spielhandbuch.md#freie-regeln) · [Taktiken](Taktik.md#vor-dem-garten-in-pozières) · [Historische Einordnung](Somme-1916.md#pozières--23-juli-1916-tagesverlauf)

## Prüfstand vom 21. Dezember 2026

Alle Koordinaten zählen ab null, unabhängig von der Kameradrehung. Vier
Schritte der Spieluhr ergeben eine Sekunde. Die Versuche verwenden die
Grabenkarte, soweit keine andere Variante angegeben ist. Die Optionen
sind auf beiden Karten von Pozières in der Grundeinstellung ausgeschaltet.

```sh
./pruefen.sh
dotnet Checks/bin/Release/net10.0/Checks.dll --pozieres
dotnet Checks/bin/Release/net10.0/Checks.dll --pozieres-vergleich
dotnet Checks/bin/Release/net10.0/Checks.dll --zugtaktik
dotnet Checks/bin/Release/net10.0/Checks.dll --zugtaktik --sprungwechsel
dotnet Checks/bin/Release/net10.0/Checks.dll --netzwerk
```

Der [Regeltest](../Checks/Pozieres.cs) läuft auch mit der vollständigen
Prüfung. Der [Vergleich](../Checks/PozieresComparison.cs) läuft separat.
Die Serien zu Feindkontakt und Sprungwechsel verwenden beide Seiten, alle
vier F2-Stufen und je 40 Aufstellungen pro Taktik.

## Beschuss und Wetter

1. In der freien Übung **Probeschuss** und F2-Stufe 2 wählen. Einen der
   beiden Trupps vor C mit **V** festhalten oder kurz vor dem Einschlag
   einen Marschbefehl geben. Den anderen frei lassen. Bei 18,5 s darf
   der freie Trupp reagieren. Auf der Karte, Minikarte und in der Auswahl
   gibt es weder Warnung noch Flugbahn oder Warnlaut. Mit F3 wechseln.
2. Nach 20 s liegt der Einschlag auf (36,27). Der bestehende Trichter
   bei (34,27) bleibt erhalten. Der neue Trichter, Rauch und der Ton setzen
   beim Einschlag ein. **Alle Geschütze · Feuer aus** stoppt diese Probe
   nicht. Einen regulären Schuss gleichzeitig ankommen lassen und die
   Warnung für das reguläre Geschoss kontrollieren.
3. Für die Verteilungsprobe je 216 Einschläge mit den Startwerten 0 bis 31
   auswerten. Von 6.912 Granaten kamen 3.474 aus Westen und 3.438 aus Osten.
   Die Probe traf 1.633 verschiedene Felder zwischen den Fronten.
   Der [Kartentest](../Checks/VariantChecks.cs) zählt die ersten vier
   Einschläge jeder aktiven Stufe im Spiel. Ab Spielbeginn liegen je nach
   Stufe 40, 28, 16 oder 8 Takte zwischen den Einschlägen. Bei Trommelfeuer
   wechselt der Abstand zufällig zwischen 2, 3 und 4 Takten. Bei gleichem
   Startwert bleiben Ziel und Herkunft in derselben Reihenfolge.
   Nur der beim Aufschlag erzeugte Effekt enthält die Herkunft.
4. Bei intensivem Wetter einen Scharfschützen bei (30,12) ohne weitere
   Beobachter stehen lassen. Ein Gegner bei (35,12) verschwindet im Nebel.
   (33,12) bleibt sichtbar. Beim Aufklaren kehrt der Kontakt zurück, bei
   dichtem Rauch erst nach dessen Abzug. Mit **Umschalt + F** das verdeckte
   Feld (35,14) beschießen. Im Export reichen die Geschütze von (25,27)
   bis zum Testziel (46,27). Auch **Alt + Rechtsklick** auf (45,28) löst
   Trommelfeuer auf das Einzelfeld aus.
5. Die beiden geraden Strecken mit freier Bahn prüfen. Über die Straße
   (28,15) bis (32,15) kosten vier Schritte bei beiden Wetterlagen 8 Takte.
   Auf offenem Boden von (30,12) bis (34,12) steigen die Kosten von 12 auf
   16 Takte. Bleibt beim Wetterwechsel ein laufender Schritt mit zwei
   Resttakten, erreicht der Trupp das Ziel nach den angezeigten 10 Takten.
   Das Spiel setzt die Figur zu Beginn des Schritts aufs nächste Feld.
   Die Ankunftszeit endet daher vor Ablauf der letzten Schrittverzögerung.

## Häuser und Versorgung

Die kürzeste Vorschau eines einnahmefähigen Starttrupps bis zum Haus
ergab folgende Zeiten. Die anschließenden fünf Sekunden zur Übernahme
kommen jeweils hinzu.

| Haus | Alliierte | Deutsches Reich |
| --- | ---: | ---: |
| Beobachtungsposten (33,6) | 20,5 s | 23,25 s |
| Munitionsdepot (39,16) | 18,25 s | 21,5 s |
| Feldlazarett (41,22) | 17,75 s | 20,75 s |

Sechs Paare mit KI gegen KI auf Normal, Startwerte 1916 bis 1921.
Alle übrigen Optionen blieben aus. Ohne Einrichtungen betrug die mittlere
Partiedauer 199,5 s, mit Einrichtungen 184,5 s. In beiden Serien siegten
die Alliierten viermal und das Deutsche Reich zweimal. Bei 1917 und 1918
wechselte der Sieger. Die Stichprobe erlaubt keine allgemeine Balanceaussage.

| Haus und Seite | Besetzt ohne Regel | Besetzt mit Regel | Davon Bonus aktiv | Beobachtete Nutzung |
| --- | ---: | ---: | ---: | --- |
| Posten, Alliierte | 0 s | 453,75 s | 418,75 s | 44,25 s zusätzliche Sichtkontakte |
| Posten, Deutsches Reich | 0 s | 315,5 s | 270,5 s | 12,25 s zusätzliche Sichtkontakte |
| Depot, Alliierte | 108,5 s | 0 s | 0 s | keine zusätzliche Munition |
| Depot, Deutsches Reich | 12,75 s | 36 s | 31 s | keine zusätzliche Munition |
| Lazarett, Alliierte | 0 s | 7,5 s | 2,5 s | keine Behandlung im Radius |
| Lazarett, Deutsches Reich | 0 s | 0 s | 0 s | keine Behandlung im Radius |

Die Tabelle summiert die sechs Partien je Einstellung. Bei der Sicht zählt
ein Takt einmal, sobald mindestens ein Kontakt ohne die erhöhte Sichtweite
verloren ginge. Die KI nutzte den Posten am häufigsten. Für Depot und
Lazarett reichen diese Spiele zur Beurteilung des Nutzens nicht aus.

Die Einzelproben ergänzen die Serie. Bei geleertem Lager liefert das Depot
ohne Graben 10 statt 8 Einheiten, bei vollem Lager bleibt es bei 32.
Die gesonderte Probe über die Verbindungsübung aus #195 hält die Lieferung
bei Takt 120 zurück. Nach dem Ausheben trifft bei Takt 168 genau eine
Lieferung mit 8 bzw. 10 ein. Das verändert die freie Karte nicht.
Der Patient bei (44,22) bleibt ohne Sanitäter bei 50 LP. Mit Sanitäter
bei (43,22) und aktivem Lazarett hat er nach einer Sekunde 58 LP.

**Frage für einen menschlichen Spieltest.** In welcher Lage hat sich der
Abzug eines Trupps vom Graben für ein Haus gelohnt? Die Messreihe enthält
keine Befragung menschlicher Spieler.

## Taktikprüfung

| Taktik | Feindkontakt gelöst | Ausfälle | Sprungwechsel gelöst | Ausfälle |
| --- | ---: | ---: | ---: | ---: |
| Geschlossen | 296/320 | 68 | 192/320 | 132 |
| Flexibel | 320/320 | 8 | 320/320 | 7 |
| Auftragsorientiert | 320/320 | 8 | 320/320 | 7 |
| Überschlagend | 320/320 | 22 | 320/320 | 48 |

Die Erfolgszahlen beziehen sich auf die jeweilige Übungsaufgabe.
Ein Kampfhalt im geschlossenen Zug kann das Zeitlimit kosten. Ein
erzwungener Sprungwechsel kostet auf freier Strecke Zeit. Flexibel und
auftragsorientiert dürfen auf einen Sprung verzichten. Beim Wechsel
wird die alte Entscheidung verworfen, die Sicherung kehrt zurück und
der Zug kann den Gegner nach der neuen Vorgabe erneut beurteilen.
Ein persönlicher Befehl, etwa das Öffnen des Drahts, behält Vorrang.

### Feuerbereich vor C

Ein automatisches MG bei (39,26) trifft nach Westen die Achse bei (35,26)
und den Rand bei (37,24). (38,24) und (39,23) liegen daneben, (34,26)
liegt zu weit entfernt. Bei **Richtung halten** bleibt die Flanke frei.
Nach Freigabe und ohne weiteres Ziel schwenkt das MG in acht Takten.
Die Gegenprobe spiegelt den Versuch für die andere Seite.

Für den Frontalversuch marschieren acht Trupps bei
Startwert 1916 nach (39,25). Gezählt wird bis zum ersten Trupp auf dem
Zielfeld oder bis 40 s. Druckzeit ist die Summe der Truppsekunden ab
8 Punkten. Bei der Flankenprobe bindet ein zusätzlicher Trupp auf der
Achse. Die übrigen kommen bereits von Norden aus dem Garten.

| Angriff | Ankunft Alliierte / Deutsches Reich | Ausfälle | Druckzeit | Vollendete Schwenks |
| --- | --- | --- | --- | --- |
| Geschlossen | beide ohne Ankunft | 4 / 3 | 34,25 / 34,25 s | 0 / 0 |
| Flexibel | 6 / 6 s | 0 / 0 | 1,5 / 1 s | 1 / 1 |
| Auftragsorientiert | 6 / 6 s | 0 / 0 | 1,5 / 1 s | 1 / 1 |
| Überschlagend | 20,75 / 30 s | 1 / 1 | 18,75 / 21,75 s | 0 / 0 |
| Flanke, alle vier Taktiken | 1 / 1 s | 0 / 0 | 1 / 1 s | 0 / 0 |

Die Flankenprobe beginnt näher am Ziel. Sie prüft die Reaktion des
Verteidigers. Der Anmarsch zum Garten ist darin nicht enthalten.

### Garten und Verbindungsgang

Ohne Hindernisregel bleibt der Garten wie bisher frei. Mit Hindernissen
blockieren Draht (39,22) und Mauer (40,22) zwischen Baum und Lazarett.
Die lokale Vorschau von (39,21) nach (39,23) vergleicht den Umweg mit
der späteren direkten Querung. Sie rechnet Anmarsch und Arbeitsdauer
getrennt aus. Die Messung beginnt ein Feld weiter zurück bei (39,20).
Der Gegenstoß beginnt bei (39,24). Das gegnerische MG bleibt bei (39,26).

| Öffnungen | Arbeit vorab | Marsch nach Süden | LP-Verlust ohne / mit Sektoren |
| --- | ---: | ---: | ---: |
| Keine | 0 s | 4,75 s | 43 / 9 |
| Draht | 4 s | 1,75 s | 18 / 0 |
| Draht und Mauer parallel | 8 s | 1,75 s | 18 / 0 |

Der erste Trupp spart allein die Arbeitszeit nicht ein. Spätere Trupps
nutzen die bereits offene Lücke. Von Süden gerät der Gegenstoß direkt
neben das MG. In fünf der sechs Versuche fiel der Trupp aus. Mit beiden
Öffnungen und ohne Sektoren gelang die Querung in einer Sekunde.
Ohne Beschuss erreicht ein vollständiger Zug mit 13 Mitgliedern in
allen sechs Kombinationen aus Richtung und Öffnungen den Zielraum.

Der getrennte Versuch bei (29,9) öffnet einen kurzen Verbindungsgang
mit Grabendeckung und Ausstieg. Der Regeltest prüft außerdem Abbruch,
Verlust des Pioniers, gleichzeitigen Einschlag, neu errichteten Draht,
Anschluss der Nachbarstücke sowie die unveränderte Kartenvorlage.

## Prüfung des lokalen Exports

```sh
python3 build.py macos
app="$PWD/build/Redoubt.app/Contents/MacOS/Redoubt"
"$app" --headless -- --pakettest
bilder="$HOME/Library/Containers/org.redoubt.game/Data/Pruefungen/pozieres-206"
mkdir -p "$bilder"
"$app" --windowed --audio-driver Dummy --rendering-driver metal -- \
  --pozierestest --fensterstart --aufnahme="$bilder"
```

Der [Metal-Test](../Game/PozieresCheck.cs) verwendet eine feste Aufstellung,
wechselt per F3 die Seite und dreht die Kamera. Er prüft die Regeln,
den Pionierauftrag, beide MG-Modelle, die beiden Flaggen, Wetterwechsel,
Trommelfeuer und die Ruine. Er prüft beim Einschlag, ob das Spiel
den Ton abspielt. Der Dummy-Treiber erlaubt keine Aussage zur akustischen
Mischung über Lautsprecher. Die Bildzeitmessung läuft im Regen bei 88
Einheiten und Gebäuden, 16 Bildern Vorlauf und 64 Messbildern je Stufe.
Bei dieser Probe ist die Leerlaufdrosselung ausgeschaltet. Es gilt die
Spielvorgabe von 30 Bildern pro Sekunde.

Für die geprüfte Universal-App auf dem Mac mit M2 Pro, Metal 4,
Forward+ und 3456 × 2168 Pixeln ergaben sich folgende Bildzeiten.

| Zoom | Median | 95. Perzentil |
| --- | ---: | ---: |
| 2 | 33,34 ms | 36,41 ms |
| 10 | 33,33 ms | 37,14 ms |
| Übersicht | 33,33 ms | 35,48 ms |

Beide Duellinstanzen mit allen fünf Regeln hatten in 520 Schritten
denselben Spielstand. Der Pionier öffnete den Draht auf beiden Seiten
bei Takt 16. Die Einladung verwendet [Protokollversion 8](Netzwerk.md).
