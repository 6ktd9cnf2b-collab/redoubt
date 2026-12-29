# Vollbild und Godot-Ressourcen · 29. Dezember 2026

## Was die Fehler ausgelöst hat

**Vollbild.** Mit Godot 4.8 .NET meldete `Window.Mode` den neuen Modus
schon beim Setzen. Im reproduzierten Fall traf der zweite F11-Druck nach
134 ms ein. AppKit bestätigte das Vollbild erst 541 ms später und die
Rückkehr ins Fenster blieb aus. Die [Fenstersteuerung](../Game/DisplayMode.cs)
ruft jetzt `toggleFullScreen:` direkt auf. Am Fensterstil erkennt sie den
Beginn und am von Godot bestätigten Modus das Ende der Animation. Sie merkt
sich die letzte Eingabe und übernimmt eine gewünschte Fenstergröße nach
dem Verlassen des Vollbilds. Das gilt auch beim Schließen des Spiels.

**Godot-Brücke.** Zwölf Paketläufe mit der alten Spielfassung in einer
Diagnosekopie blieben fehlerfrei. In zwei weiteren Läufen mit häufigen
Speicherbereinigungen trat der Fehler jeweils auf.
In `Landscape.Batch` wurde der C#-Verweis auf ein `MultiMesh`
während `MultiMeshInstance3D.SetMultimesh` ungültig. Als Godot den
schwachen Verweis in einen starken umwandeln wollte, konnte es das
Objekt nicht mehr erreichen. Beim Freigeben erhielt
`ScriptManagerBridge.SetGodotObjectPtr` anschließend ein leeres Handle.
Die Diagnose erfasste denselben Ablauf bei Menüflächen vom Typ
`StyleBoxFlat`. Die alten Protokolle enthalten keine Objektkennung.
Eine Zuordnung jedes früheren Einzelfalls ist daher nicht möglich.

Redoubt hält die betroffenen Ressourcen bis zum Ende der Übergabe fest
und verwendet identische Menüflächen mehrfach. Die Diagnoseänderungen
an Godot blieben auf die Testkopie beschränkt. Der reguläre Export
verwendet die unveränderte Godot-Vorlage. Der [Speichertest](../Checks/godot_memory.py)
prüft auch bei Exitcode 0 die gesamte Prozessausgabe.

## Lokale Prüfung auf dem Apple M2 Pro

- Die [Bedienprüfung](../Game/ControlsCheck.cs) wechselte bei geöffnetem
  Befehlsmenü von 1024 × 640 auf 3456 × 2168 Pixel und zurück. Die
  Rückkehr dauerte in drei Läufen 585, 632 und 629 ms. Beim Start im
  Vollbild dauerte der Wechsel auf 1280 × 800 Pixel 711 ms und zurück
  587 ms. Die Klickziele und die Auswahl stimmten in allen vier Läufen.
- Der [Anzeigetest](../Game/ExportCheck.cs) kehrte die Richtung direkt
  nach Beginn der Animation um, je zweimal aus dem Fenster und dem Vollbild.
  Vom zweiten Tastendruck bis zur Rückkehr vergingen 1230 bis 1338 ms.
  Alt + Eingabe, Ctrl + Cmd + F, die Größenwahl und F11 in der Pause
  funktionierten. Bildrate, Kantenglättung und Simulationstakt stimmten.
  Nur für die Leerlaufmessung löst der Test den Startzug vor seinem ersten
  Schritt auf. Sonst läuft der Scharfschütze auf seinen Platz im Zug.
- Beim Schließen während des Wechsels ins Vollbild bestätigte macOS
  die Rückkehr nach 1239 ms, beim Schließen aus der Pause nach 720 ms.
  Die zweite Schließanforderung löste keinen weiteren Wechsel aus.
- Unter Speicherlast startete der signierte Export zweimal je 45 Partien
  im Pakettest. Die signierte Testkopie mit fensterlosem Metal startete
  zweimal je 68 freie Übungen. In allen vier Läufen blieben die Protokolle
  bis zum Prozessende frei von Godot-Fehlern und Warnungen.
- `./pruefen.sh`, `--startbildtest`, `--abnahme`, `--netzwerktest`
  (38 Fälle), `--pakettest` und `--gefechtstest` (62 Starts und Verdun
  mit Speichern und Laden für beide Seiten) liefen fehlerfrei.
  Der ad hoc signierte macOS-Export enthält ausschließlich arm64-Code.

# Zugsteuerung auf acht Karten · 29. Dezember 2026

Die [gemeinsame Bedienprüfung](../Game/CommandCheck.cs) vergleicht die
F1-Hilfe mit der Tastenbelegung und wählt Züge mit **Z + Ziffer**,
**Umschalt + Z + Ziffer** und der Seitenleiste. Das Loslassen von Z
darf dabei keinen Einnahmeauftrag erteilen. Der Test wechselt über das
Zugmenü durch alle vier Marschtaktiken und prüft, dass die anderen Züge
ihre Taktik behalten.

| Prüfung auf dem Apple M2 Pro | Ergebnis |
| --- | --- |
| `--gefechtstest` | 62 Starts an der Somme, am Pass und in Nimy für beide Seiten. Zusätzlich Verdun mit Speichern und Laden für beide Seiten. |
| `--freie-uebung` | 68 Starts. Vor und nach F3 wählt der Test Züge, wechselt die Taktik und unterbricht mit S einen Einnahmeauftrag. J setzt ihn fort. |
| `--netzwerktest` | Alle 19 Duellvarianten jeweils als Gastgeber und Gast. Beide Instanzen auf demselben Mac bestätigten die gewählte Taktik in jedem Schritt. |
| `--abnahme` | Im Metal-Export bei 1024 × 640 Pixeln prüft der Test erst den Zugmarsch und nach dem Auflösen des Zugs drei getrennte Marschaufträge. Die F2-Vergleichspartien starten mit freigegebenen Trupps. |
| `--benchmark --kontextleiste --alle-karten` | 52 Durchläufe je Seite bei 1024 × 640 Pixeln, einschließlich der Einzelaufgaben im Übungsheft. |

Die fensterlose Metal-Messung mit 1440 × 900 Pixeln zeigt bei beiden
Karten 23 eigene Einheiten und Gebäude in der Übersicht. Bei Zoom 10
während des Marschs lag der Median in Beaumont-Hamel bei 8,09 ms und
in Pozières bei 8,93 ms pro Bild. Das 95. Perzentil betrug 9,27 ms
und 10,21 ms. Der Test prüfte zusätzlich die Nahansichten bei Zoom 5
und 2. Die Vergleichsaufstellung verwendet einen in der Kaserne
ausgebildeten Zug und drei Batterien. Dafür löst der Test den Startzug auf.

Im signierten Export blieb das Spiel beim ersten Lauf mit
`--bedienung --klein --fensterstart` nach dem zweiten Druck auf F11
länger als zwölf Sekunden im Vollbild. Mit derselben App gelang die
Wiederholung bei geöffnetem Befehlsmenü von 1024 × 640 auf 3456 × 2168
Pixel und zurück. Beide Fenstergrößen akzeptierten die vorgesehenen Mausklicks.

Bei `--pakettest` in der signierten App und bei `--freie-uebung` mit der
fensterlosen Metal-Vorlage meldete die Godot-Brücke jeweils einmal
`Handle is not initialized` in `ScriptManagerBridge.SetGodotObjectPtr`.
Beide Durchläufe erreichten alle Prüfziele. Je zwei vollständige
Wiederholungen mit demselben Build liefen ohne Meldung. Die
[spätere Diagnose](#was-die-fehler-ausgelöst-hat) reproduzierte
die Meldung unter Speicherlast. Bei 1440 × 900 Pixeln stimmten die
verglichenen Ausschnitte der zehn Zugmenüs, der zehn F1-Hilfen zur Zugwahl
und der zehn Einweisungen in beiden Wiederholungen pixelgenau mit dem
ersten Lauf überein.
Das [Zugmenü im Passangriff](screenshots/karpaten/Passangriff-Zugmenue.png)
zeigt die fünf Infanterietrupps und die separat geführte Gebirgskanone.

# Nahsicht in Verdun

Die [sechs neuen Vollbildläufe vom 27. Dezember](Spielreview/Verdun.md)
untersuchen die langen Bildabstände der Kamerafahrten. Die folgende
Abnahme dokumentiert weiterhin die Messung vom 25. Dezember.

**Alle 48 adaptiven Kurzläufe bestanden.** In der deutschen Nahsicht gab
es je Lauf 2, 3 und 0 Bildabstände ab 25 ms. Bei #289 waren es 3, 5 und 3.
Die Messung, die Grenzwerte und die Einstellungen der Grafik blieben
unverändert. Beide Dauerläufe erreichten 60,00 FPS, allerdings mit mehr
langen Bildabständen. Zwei der sechs zusätzlichen Kontrollläufe mit
fester nativer Auflösung bestanden.

Die Messreihe vom 25. Dezember 2026 vergleicht den
geprüften Stand (`76d27e657a27`)
mit dem [Angriffsplan aus #289](Angriff/Verdun/Mediane.csv) und der
[Referenz aus #285](Kamerafahrt/Mediane.csv). Auf dem MacBook Pro mit
M2 Pro, 19 GPU-Kernen, 16 GB und macOS 27.3 (26C62) lief der signierte
arm64-Export von Godot 4.8 .NET mit Metal, Forward+, Ton und HUD bei
3.456 × 2.168 Pixeln im Vollbild.

## Die drei deutschen Nahsichten

Jeweils 48 Bodentrupps zu Beginn, Graben C bei Zoom 2, Startwert 23061916.
Nach 55 Bildern Vorlauf zählen alle 480 Abstände. Für 60 FPS gelten
[±2 % Toleranz und mindestens 99 % der Abstände unter 25 ms](#messung-und-grenzwerte).
Das erlaubt vier Abstände ab 25 ms pro Lauf.

| Stand | Lauf | FPS | P95 in ms | P99 in ms | Maximum in ms | ≥ 25 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| #289 | 1 | 60,03 | 17,05 | 20,53 | 30,17 | 3 |
| #289 | 2 | 59,98 | 20,00 | 25,47 | 37,89 | 5 |
| #289 | 3 | 59,99 | 20,89 | 21,84 | 40,18 | 3 |
| Neu | 1 | 60,09 | 19,58 | 20,80 | 29,43 | 2 |
| Neu | 2 | 60,02 | 17,15 | 24,97 | 26,66 | 3 |
| Neu | 3 | 60,01 | 19,95 | 20,63 | 24,47 | 0 |

Im zweiten Lauf von #289 lagen die Bilder 2, 51, 141, 291 und 407 bei
mindestens 25 ms. Die ersten drei davon überschritten die Grenze in
allen drei Läufen. Jetzt bleiben Bild 2 und 141 in allen drei
Läufen unter 25 ms. Für Bild 51 bei Spielschritt 25 sank der Median
von 37,89 auf 25,88 ms. Zwei der drei Abstände liegen noch über 25 ms.

In einer separaten Diagnose des alten Stands dauerte der Aufruf von
`Session.Step()` bei Schritt 25 rund 23,79 ms. Währenddessen erfasste
`JitInfo.GetCompilationTime()` im Prozess 8,88 ms für die Übersetzung
von .NET-Code zur Laufzeit. In zwei Vorversuchen mit vorbereiteter KI
sank diese Übersetzungszeit bei Schritt 25 auf null. Die Diagnose lief
getrennt von der Vollbildreihe.

### Was sich im Spiel geändert hat

- Die [Wegsuche](../Core/Board.cs) prüft zuerst die tatsächlichen Kosten
  des nächsten Schritts. Kann er die bisher beste Verbindung zu diesem
  Feld schon ohne Zuschlag nicht verbessern, entfallen unter anderem
  Sicht- und Abstandsprüfungen. Der [Regressionstest](../Checks/Program.cs)
  prüft den gewählten Weg und zählt die Aufrufe für ein langsames Feld.
- Beim [ersten Laden von Verdun](../Game/Main.cs) spielen beide
  Computergegner einmal zehn simulierte Sekunden in einer getrennten
  Sitzung. So werden Codepfade für die erste Lagebeurteilung nach
  Feindkontakt, Feueraufträge und Einschläge schon beim Laden übersetzt.
  Weder Spielzeit noch Zufallsfolge der eigentlichen Partie ändern sich.
- Die [Anzeige](../Game/Hud.cs) prüft sichtbare Kontakte vor dem Vergleich
  ganzer Trupp- und Stellungslisten. In Nahsicht berechnet sie die
  [Plätze für Beschriftungen](../Game/PlatoonMarkers.cs) nur bei
  sichtbaren Geschützen.
- Für das [statische Bodenrelief](../Game/GroundRelief.cs) projiziert das
  Spiel die aktuellen räumlichen Grenzen der Geländeteile mit derselben
  Matrix wie der Shader. Die Aufnahme umfasst den Bildausschnitt mit
  einem Pixel Rand. Die Übersicht behält die vollständige Karte.

**Ladezeit und Auflösung.** Über die 42 adaptiven Kurzläufe ohne späte
Stellung stieg der Median der Ladezeit von 3.046 auf 3.170 ms. Jeder
Lauf startete das Spiel neu. In der deutschen Nahsicht wählte die
Automatik im Median der drei Laufmittel 71,09 % der nativen Auflösung
je Achse gegenüber 74,14 % bei #289. Die Untergrenze blieb bei 8/12.
Die gesamte Verbesserung lässt sich daher keiner einzelnen Änderung
zuschreiben.

## Verdun im Vollbild

Die kurzen Szenen zeigen den Median von drei Läufen je Seite. Pro Seite
gab es einen Dauerlauf mit 15 Fahrten. Frankreich steht jeweils vor
Deutschland. P95 und P99 geben Bildabstände an. Die letzten drei Spalten
betreffen den neuen Stand.

| Szene | FPS #285 | FPS #289 | FPS neu | P95 in ms | P99 in ms | ≥ 25 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Fleury, Zoom 10 | 60,03 / 60,01 | 60,01 / 60,02 | 60,05 / 60,02 | 19,66 / 21,40 | 22,39 / 22,71 | 1 / 2 |
| Beide Batterien | 60,04 / 60,04 | 60,03 / 60,03 | 60,03 / 60,01 | 21,40 / 21,50 | 22,48 / 22,05 | 3 / 2 |
| Übersicht | 60,02 / 60,00 | 60,01 / 60,01 | 60,04 / 60,02 | 18,35 / 18,24 | 21,49 / 18,84 | 2 / 0 |
| Schwenk | 60,05 / 60,01 | 60,01 / 60,01 | 60,02 / 60,02 | 19,14 / 19,16 | 21,00 / 20,94 | 0 / 0 |
| Fahrt mit Feuer | 60,03 / 59,97 | 59,96 / 59,98 | 59,98 / 59,97 | 18,02 / 17,74 | 20,74 / 20,65 | 0 / 1 |
| Nahsicht, Zoom 2 | 60,04 / 60,01 | 60,01 / 59,99 | 60,03 / 60,02 | 17,59 / 19,58 | 23,00 / 20,80 | 3 / 2 |
| Späte Stellung | 53,49 / 52,72 | 59,65 / 58,62 | 59,65 / 58,55 | 19,73 / 19,28 | 33,57 / 33,34 | 7 / 8 |
| Energiesparen | 30,02 / 30,01 | 30,01 / 30,01 | 30,01 / 30,02 | 34,42 / 36,58 | 37,12 / 37,70 | 240 / 240 |
| Dauerlauf | 59,99 / 59,99 | 60,00 / 60,00 | 60,00 / 60,00 | 17,46 / 16,98 | 21,11 / 22,65 | 21 / 31 |

**Standardbetrieb.** Die 36 Läufe erreichten 59,96 bis 60,09 FPS.
Von 17.280 Bildabständen dauerten 44 mindestens 25 ms (0,25 %).
Bei #289 waren es 66 (0,38 %). Der längste Abstand sank von 40,18
auf 33,15 ms. In Fleury lag die mittlere GPU-Zeit bei 8,46 bis 9,80 ms
je Bild und damit unter 13 ms.

**Hohe Last und Bildratenwahl.** Alle sechs späten Stellungen erreichten
58,00 bis 59,66 FPS bei einem Ziel von mindestens 40 FPS. Die sechs
Sparläufe lagen zwischen 29,99 und 30,04 FPS. Bei 30 FPS dauert ein
reguläres Bild schon 33,33 ms. Die zusätzliche 40-FPS-Probe erreichte
40,01 FPS. Bei allen drei Bildraten vergingen in Fleury 32 Spielschritte.

**Dauerlauf.** Beide Seiten bestanden. Von 14.400 Abständen dauerten
52 mindestens 25 ms (0,36 %), bei #289 waren es 15 (0,10 %).
Der längste Abstand lag bei 29,30 ms. Die erste und letzte Fahrt
erreichten in französischer Sicht jeweils 60,00 FPS, in deutscher
59,96 und 59,98 FPS. Die Speicherbelegung am Ende der jeweiligen Fahrt
stieg von 1.410,91 auf 1.412,31 MiB bzw. von 1.416,05 auf 1.417,36 MiB.

**Feste native Auflösung.** Wie bei #289 bestand die Übersicht auf beiden
Seiten. Fleury erreichte 58,05 / 57,52 FPS, die Fahrt mit Feuer
33,54 / 31,86 FPS. Für diese Szenen bleibt die adaptive Auflösung auf
diesem Mac wichtig.

**Vergleichbarkeit.** Bei 39 der 56 Starts meldete macOS nach vier
Sekunden 1.280 × 800 Pixel. Das Spiel wiederholte den Vollbildwechsel
vor dem Kartenaufbau. Alle 56 Läufe bestätigten 3.456 × 2.168 Pixel
am Anfang und Ende. Der gesonderte F11-Test wechselte zweimal zwischen
Fenster und Vollbild. Für alle 41.960 Bilder einschließlich Vorlauf
stimmten Spielschritt, Zoom, Drehung, Figurendetail und Zahl der
sichtbaren Explosionen mit den entsprechenden Bildern aus #285 und
#289 überein.

## Referenzbilder in Serre

Die [fensterlose Metal-Prüfung](Nahsicht/Bildtest.txt) vergleicht bei
Zoom 2 und 10 eine auf den Bildausschnitt begrenzte Aufnahme des
Bodenreliefs mit einem zweiten Durchgang über alle Geländeteile.
[Beide HDR-Puffer](../Game/QualityCheck.cs) waren bei 2.304 × 1.306 Pixeln
in allen acht Vergleichen auf Serre und Verdun bytegleich. In der deutschen
Nahsicht benötigte Serre 4 von 40 Geländeteilen und Verdun 4 von 1.248.
Der Test gilt für die statische Oberfläche vor Licht und Bewegung.
Ergänzend blieben in jedem Auflösungspaar alle 35.292 geprüften
HUD-Punkte gleich. Die beiden späten Verdun-Stände bestanden auch die
Prüfung des Spielfeldausschnitts nach Schwenk, Drehung und Pause.

| Seite | Zoom 2 | Zoom 10 | Übersicht |
| --- | --- | --- | --- |
| Britisch | [Nativ](Nahsicht/Serre/Blue-2-nativ.jpg) · [Adaptiv](Nahsicht/Serre/Blue-2-adaptiv.jpg) | [Nativ](Nahsicht/Serre/Blue-10-nativ.jpg) · [Adaptiv](Nahsicht/Serre/Blue-10-adaptiv.jpg) | [Nativ](Nahsicht/Serre/Blue-Karte-nativ.jpg) · [Adaptiv](Nahsicht/Serre/Blue-Karte-adaptiv.jpg) |
| Deutsch | [Nativ](Nahsicht/Serre/Gold-2-nativ.jpg) · [Adaptiv](Nahsicht/Serre/Gold-2-adaptiv.jpg) | [Nativ](Nahsicht/Serre/Gold-10-nativ.jpg) · [Adaptiv](Nahsicht/Serre/Gold-10-adaptiv.jpg) | [Nativ](Nahsicht/Serre/Gold-Karte-nativ.jpg) · [Adaptiv](Nahsicht/Serre/Gold-Karte-adaptiv.jpg) |

## Messdaten zur Nahsicht

- [Alle Läufe mit Einzelwertung](Nahsicht/Laeufe.csv) · [Mediane](Nahsicht/Mediane.csv) ·
  [Fahrten und Übergänge](Nahsicht/Abschnitte.csv) · [Alle Bilder einschließlich Vorlauf](Nahsicht/Bilder.csv.gz) ·
  [Differenzen zu #285 und #289](Nahsicht/Differenzen.csv) · [40 FPS](Nahsicht/40FPS.txt)
- Die [Befehle der vorherigen Messung](#messdaten-zum-angriffsplan)
  gelten mit `ordner=build/Nahsicht/Anzeige` und der zweiten Referenz
  `--reference docs/Angriff/Verdun/Mediane.csv`. Die neue
  [Bildprüfung](Erweiterungen.md#bildzeiten-vergleichen) für beide Seiten
  mit `--serre` und mit `--verdun` ausführen.
- [Paket und Spielregeln](Nahsicht/Pruefung.txt). Die 416 Zeilen aus
  `--mit-spielen`, die Ergebnisse der 28 Angriffspläne in Serre und
  die 16 Fortsetzungen der acht gespeicherten Verdun-Partien stimmen
  byteweise mit den Daten aus #289 überein.
- Die fensterlose Metal-Vorlage und der reguläre Export verwendeten
  dieselben Spieldateien. SHA-256 für `Redoubt.pck` war
  `168320db0cdeaa7612b3dfdd93b14afc7d528600ed7ec92015db02643b2368fc`,
  für `Redoubt.dll` `d9b9236a9819537ee64c94c122ca3ad9b757647e7e62edc1cba1a27dea506677`.

# Angriffsplan in Serre und Leistung in Verdun

**47 von 48 Kurzläufen bestanden.** Die Mediane aller acht Szenen für
beide Seiten und beide Dauerläufe erreichten die Ziele aus
#285. Eine deutsche
Nahsicht hatte bei 59,98 FPS fünf statt höchstens vier Bildabstände ab
25 ms. Bei fester nativer Auflösung erfüllten zwei der sechs Kontrollläufe
die Ziele.

Die [Spielanleitung](Spielhandbuch.md#angriffsplan-in-serre) führt durch
die beiden Einsätze. Die [Ergebnisse in Serre](Angriff.md) vergleichen
Hang, Mulde und Finte auf beiden Seiten. In der [späten Phase von Verdun](Angriff.md#verdun-nach-zwei-stunden)
ergeben sich aus acht gespeicherten Lagen 16 mögliche Verläufe.
Der [freiwillige Spieltest](Spieltest.md#serre--wege-reserve-und-rückkehrer)
und die automatischen Messungen beantworten unterschiedliche Fragen.

## Serre als Bildreferenz für den Angriff

Nach einer ersten Bildprobe mit der Rückmeldung „unklar“ nennen die
[Wege](Angriff/Plan.png) auf der Karte ihre Ankunftszeit und die bekannten
Gefahren. Der [Rückblick](Angriff/Rueckblick.png) zeigt, wie viele Trupps
einsatzbereit sind und wann eine Ablösung einspringt. Die [Bedienprobe](../Game/AttackCheck.cs)
startete für jede Seite die Übung, plante Marsch, Feuer und Reserve,
öffnete die Zeitleiste und wechselte mit den Rückkehrern zur eigenen Linie.
Die gespeicherten Berichte blieben beim Lesen gleich. Die Kampagnensterne
änderten sich durch den Abschluss der Übung nicht.

Die [Qualitätsprüfung](Angriff/Serre/Qualitaet.txt) lief ohne Fenster mit
Metal und 3.456 × 2.168 Ausgabepixeln. Sie vergleicht die gerenderten
Farben vor der JPEG-Kompression. Die Werte zeigen die mittlere Abweichung
je Farbkanal in Stufen von 0 bis 255. Bei jeder Aufnahme blieben alle
35.292 geprüften Punkte der Bedienoberfläche identisch. 8/12 ist die
adaptive Untergrenze der 3D-Auflösung pro Achse. 6/12 dient als Gegenprobe.

| Seite | Zoom | Volle Auflösung | Adaptive Untergrenze | RGB bei 8/12 | RGB bei 6/12 |
| --- | --- | --- | --- | ---: | ---: |
| Blau | 2 | [Nativ](Angriff/Serre/Blue-2-nativ.jpg) | [Adaptiv](Angriff/Serre/Blue-2-adaptiv.jpg) | 2,869 | 3,319 |
| Blau | 10 | [Nativ](Angriff/Serre/Blue-10-nativ.jpg) | [Adaptiv](Angriff/Serre/Blue-10-adaptiv.jpg) | 4,446 | 6,089 |
| Blau | Übersicht | [Nativ](Angriff/Serre/Blue-Karte-nativ.jpg) | [Adaptiv](Angriff/Serre/Blue-Karte-adaptiv.jpg) | 1,084 | 1,263 |
| Gold | 2 | [Nativ](Angriff/Serre/Gold-2-nativ.jpg) | [Adaptiv](Angriff/Serre/Gold-2-adaptiv.jpg) | 2,692 | 3,081 |
| Gold | 10 | [Nativ](Angriff/Serre/Gold-10-nativ.jpg) | [Adaptiv](Angriff/Serre/Gold-10-adaptiv.jpg) | 4,381 | 6,001 |
| Gold | Übersicht | [Nativ](Angriff/Serre/Gold-Karte-nativ.jpg) | [Adaptiv](Angriff/Serre/Gold-Karte-adaptiv.jpg) | 1,059 | 1,249 |

Der [Vergleich des Spielfeldausschnitts](Angriff/Verdun/Feldvergleich.txt)
prüfte zusätzlich die beiden späten Verdun-Stände mit Schwenk,
Größenwechsel, Übersicht, Nahsicht, Drehung und Pause. Die fensterlosen
Bildzeiten gehen in keine der folgenden FPS-Angaben ein.

## Verdun mit Angriffsplan und Zugbuch

Der geprüfte Stand (`3d238738379d`)
lief als signierter arm64-Export am 25. Dezember 2026 auf einem MacBook Pro
mit M2 Pro, 19 GPU-Kernen und 16 GB gemeinsamem Speicher unter macOS 27.3
(26C62). Godot 4.8 .NET verwendete Forward+ und Metal im Vollbild mit
3.456 × 2.168 Pixeln, Ton und regulärer Bedienoberfläche.
Bei neun der 56 Starts meldete das System nach vier Sekunden nur
1.280 × 800 Pixel. Der Export wiederholte den Vollbildwechsel vor dem
Kartenaufbau. Alle Läufe bestätigten die volle Größe am Anfang und Ende.
Der getrennte F11-Test wechselte zweimal zwischen Fenster und Vollbild.
Die neue Aufzeichnung lief in der Partie mit. Die gesonderte
[Messung im Spielkern](Angriff.md#kosten-der-spielregeln-auf-dem-m2-pro)
weist Wegberechnung, KI, Aufzeichnung und Speicher in jedem Drittel aus.

Der Vergleich umfasst die [Referenz #285](Kamerafahrt/Mediane.csv), den
[Vorgänger #288](Beschuss/Verdun/Mediane.csv) und [#289](Angriff/Verdun/Mediane.csv).
Für alle 41.960 Bilder einschließlich Vorlauf stimmten Spielschritt,
Zoom, Drehung, Figurendetail und Zahl der sichtbaren Explosionen überein. In jeder Zelle steht Frankreich vor Deutschland. Die kurzen
Szenen zeigen je Seite den Median aus drei Läufen. Die Dauerläufe
bestehen je Seite aus 7.200 Bildabständen. Die letzten drei Spalten
gelten für #289. Die [Grenzwerte](#messung-und-grenzwerte) gelten pro
Lauf. Beim 60-FPS-Ziel dürfen höchstens vier von 480 Abständen mindestens
25 ms dauern. Im Sparmodus dauert schon ein reguläres Bild 33,33 ms.

| Szene | FPS #285 | FPS #288 | FPS #289 | P95 in ms | P99 in ms | ≥ 25 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Fleury, Zoom 10 | 60,03 / 60,01 | 60,02 / 59,97 | 60,01 / 60,02 | 20,95 / 21,39 | 22,53 / 21,89 | 3 / 3 |
| Beide Batterien | 60,04 / 60,04 | 60,02 / 60,01 | 60,03 / 60,03 | 21,40 / 21,26 | 22,19 / 22,39 | 2 / 2 |
| Übersicht | 60,02 / 60,00 | 60,01 / 60,02 | 60,01 / 60,01 | 19,14 / 18,23 | 20,76 / 19,16 | 1 / 0 |
| Schwenk | 60,05 / 60,01 | 60,03 / 60,03 | 60,01 / 60,01 | 19,18 / 19,04 | 21,61 / 21,01 | 2 / 2 |
| Fahrt mit Feuer | 60,03 / 59,97 | 59,99 / 59,98 | 59,96 / 59,98 | 18,26 / 17,68 | 20,98 / 20,43 | 0 / 0 |
| Nahsicht, Zoom 2 | 60,04 / 60,01 | 60,01 / 59,97 | 60,01 / 59,99 | 21,02 / 20,00 | 22,03 / 21,84 | 2 / 3 |
| Späte Stellung | 53,49 / 52,72 | 59,39 / 58,65 | 59,65 / 58,62 | 20,70 / 20,41 | 30,70 / 26,64 | 9 / 5 |
| Energiesparen | 30,02 / 30,01 | 30,01 / 30,00 | 30,01 / 30,01 | 37,62 / 37,13 | 38,03 / 38,68 | 239 / 240 |
| Dauerlauf | 59,99 / 59,99 | 60,00 / 60,00 | 60,00 / 60,00 | 17,61 / 17,64 | 21,16 / 20,20 | 13 / 2 |

**Standardbetrieb.** Die 36 Läufe erreichten 59,95 bis 60,07 FPS. Von
17.280 Bildabständen dauerten 66 mindestens 25 ms (0,38 %). Bei #288
waren es 65. Der längste Abstand betrug 40,18 ms. In Fleury lag die
mittlere GPU-Zeit bei 8,54 bis 10,13 ms je Bild und damit unter 13 ms.
Alle sechs Kamerafahrten mit Feuer bestanden. In der deutschen Nahsicht
lagen in den drei Läufen 3, 5 und 3 Abstände bei mindestens 25 ms.
Im zweiten Lauf betraf das die Bilder 2, 51, 141, 291 und 407. Der längste
dieser Abstände betrug 37,89 ms. Eine eindeutige Ursache lässt sich
aus den Messwerten nicht bestimmen.

**Hohe Last und Bildratenwahl.** Die späte Stellung erreichte 58,25 bis
59,72 FPS bei einem Ziel von mindestens 40 FPS. Der zusätzliche Lauf
mit Begrenzung auf 40 FPS erreichte 40,01 FPS. Bei 30, 40 und 60 FPS
vergingen in Fleury jeweils 32 Spielschritte.

**Dauerlauf.** Die erste und letzte von 15 Fahrten erreichten in
Frankreichs Ansicht 59,98 und 60,00 FPS, in der deutschen 59,93 und
60,00 FPS. Der Prozess belegte jeweils am Ende dieser Fahrten
1.422,31 und 1.423,64 MiB bzw. 1.423,20 und 1.424,58 MiB. Insgesamt
dauerten 15 von 14.400 Abständen mindestens 25 ms. In diesem Zeitraum
zeigte sich kein fortlaufender Rückgang der Bildrate.

**Feste native Auflösung.** Die Übersicht bestand mit 60,01 FPS auf
beiden Seiten. Fleury erreichte nur 57,99 / 57,49 FPS und 16,75 / 16,92 ms
GPU-Zeit. Die Fahrt mit Feuer erreichte 33,49 / 31,84 FPS. Die adaptive
Auflösung bleibt auf diesem Mac besonders für die Kamerafahrt wichtig.

## Messdaten zum Angriffsplan

- [Alle Läufe mit Zielprüfung](Angriff/Verdun/Laeufe.csv) ·
  [Mediane](Angriff/Verdun/Mediane.csv) · [Abschnitte und Übergänge](Angriff/Verdun/Abschnitte.csv) ·
  [Einzelbilder samt Vorlauf](Angriff/Verdun/Bilder.csv.gz) ·
  [Differenzen zu #285 und #288](Angriff/Verdun/Differenzen.csv)
- [40-FPS-Probe](Angriff/Verdun/40FPS.txt) · [Prüfprotokoll](Angriff/Pruefung.txt) ·
  [Aufstellung und Befehle](Angriff.md#versuche-wiederholen)
- [Zugbuch und Spielstandversionen](Erweiterungen.md#angriffsplan-und-zeitaufträge).
  Die älteren Berichte und Spielstände blieben lesbar. Das Netzwerkprotokoll
  ist unverändert. Die 416 Zeilen der Vergleichspartien mit `--mit-spielen`
  stimmten byteweise mit #288 überein.
- Die fensterlose Metal-Testvorlage und der reguläre Export hatten dieselben
  Spieldaten. SHA-256 für `Redoubt.pck` war
  `b1077ec01005cfaa906aa34f879c3be42f211c962bd60af8cd5411724e2a8dbb`,
  für `Redoubt.dll` `0ad9622ef74e1abe15bd2d862fc221a1aabe01b2b56856ef60a62fcc9dc7a46b`.

Die [Anleitung zur Bildprüfung](#messung-wiederholen) beschreibt die
fensterlose Metal-Vorlage. Den [Serre-Vergleich](../Game/QualityCheck.cs)
mit `--benchmark --serre --front --vergleich --qualitaetstest --aufnahme=<Ordner>`
und einmal zusätzlich mit `--deutsch` aufrufen. Für die Vollbildmessung den geprüften Export
unter `build/Redoubt.app` und einen frischen Messordner verwenden.

```sh
ordner=build/289/Anzeige
python3 -B Checks/verdun_frames.py --logs "$ordner" messen adaptiv \
    --scenes gesamt fahrt fleury schwenk feuer nah spaet spar
python3 -B Checks/verdun_frames.py --logs "$ordner" messen lang --rounds 1 --scenes lang
python3 -B Checks/verdun_frames.py --logs "$ordner" messen nativ --native --rounds 1 --scenes fleury gesamt fahrt
spiel=build/Redoubt.app/Contents/MacOS/Redoubt
"$spiel" --fullscreen --max-fps 40 -- --benchmark --verdun --front --vergleich --spielrate --bildfolge > "$ordner/fps40.log"
"$spiel" --fullscreen -- --anzeigetest
python3 -B Checks/verdun_frames.py --logs "$ordner" auswerten adaptiv lang nativ \
    --figures --damage --dest "$ordner/Auswertung" --reference docs/Kamerafahrt/Mediane.csv \
    --reference docs/Beschuss/Verdun/Mediane.csv
```

# Beschussfolgen in Serre und Verdun

**48 von 48 Kurzproben in Verdun erreichten die Ziele aus
#285.**
In der späten Stellung stieg der Median gegenüber #287 von 52,89 auf
**59,39 FPS** für Frankreich und von 51,80 auf **58,65 FPS** für
Deutschland. Beide Dauerläufe erreichten 60,00 FPS. Bei fest erzwungener
nativer 3D-Auflösung bestanden nur die zwei Übersichtsläufe.

Die [Bildfolgen zu #288](Beschuss.md#serre-mit-startwert-1916) zeigen
aus beiden Blickrichtungen, wie der Beschuss den Hang bei B verändert.
Der [Bildvergleich für den lokalen Browser](Beschuss/Serre.html) legt die
Ausgangslage über den gewählten Zeitpunkt. Die [Folgen für Schutz, Sicht,
Marsch und Nachschub](Beschuss.md#taktische-folgen) ergeben sich aus den
bestehenden Spielregeln. [Messdaten und Befehle](#messdaten-zum-beschuss)
stehen unter den Ergebnissen.

## Verdun unter Beschuss

Der gemessene Stand (`fb258fa97e02`)
lief am 24. Dezember 2026 auf dem MacBook Pro mit M2 Pro, 19 GPU-Kernen und 16 GB
gemeinsamem Speicher unter macOS 27.3 (26C62). Die 56 Messläufe verwenden
den signierten arm64-Export mit Godot 4.8 .NET, Metal, Forward+, HUD und
Ton im Vollbild mit 3.456 × 2.168 Pixeln. Die Vergleiche mit
[#285](Kamerafahrt/Mediane.csv) und [#287](Trupps/Verdun/Mediane.csv)
umfassen 41.960 Bilder einschließlich Vorlauf. Spielschritt, Zoom,
Drehung, Figurendetail und Zahl der sichtbaren Explosionen stimmen in
jedem Bild überein.

Bei 26 Starts meldete macOS nach vier Sekunden Vollbild mit einer
Spielfläche von 1.280 × 800 Pixeln. Die [bestehende Wiederholung](../Game/ExportCheck.cs)
holte den Wechsel vor dem Kartenaufbau nach. Alle 56 Läufe bestätigten
zu Beginn und am Ende 3.456 × 2.168 Pixel. Der separate F11-Test
wechselte zweimal zwischen Fenster und Vollbild.

In jeder Zelle steht Frankreich vor Deutschland. Die kurzen Szenen
zeigen den Median aus drei Durchgängen je Seite, die beiden Dauerläufe
je eine Messung über 7.200 Abstände. P95 und P99 sind die Bildabstände
in Millisekunden, unter denen 95 bzw. 99 Prozent der Messwerte liegen.
Die letzten drei Spalten gelten für #288. Die [Grenzwerte](#messung-und-grenzwerte)
gelten je Lauf. Bei 60 FPS dürfen höchstens vier der 480 Abstände
mindestens 25 ms dauern. In der späten Stellung zählt das Ziel von
40 FPS, beim Energiesparen der Takt von 30 FPS mit 33,33 ms je Bild.

| Szene | FPS #285 | FPS #287 | FPS #288 | P95 in ms | P99 in ms | ≥ 25 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Fleury, Zoom 10 | 60,03 / 60,01 | 60,00 / 60,00 | 60,02 / 59,97 | 21,17 / 21,20 | 22,53 / 21,69 | 3 / 3 |
| Beide Batterien | 60,04 / 60,04 | 60,03 / 60,02 | 60,02 / 60,01 | 20,78 / 21,26 | 22,06 / 21,88 | 2 / 2 |
| Übersicht | 60,02 / 60,00 | 60,01 / 60,02 | 60,01 / 60,02 | 19,15 / 18,25 | 20,02 / 18,95 | 1 / 0 |
| Schwenk | 60,05 / 60,01 | 60,01 / 60,05 | 60,03 / 60,03 | 19,28 / 19,23 | 21,71 / 20,84 | 3 / 3 |
| Fahrt mit Feuer | 60,03 / 59,97 | 59,99 / 60,00 | 59,99 / 59,98 | 18,18 / 17,86 | 20,96 / 21,37 | 0 / 0 |
| Nahsicht, Zoom 2 | 60,04 / 60,01 | 60,03 / 59,97 | 60,01 / 59,97 | 20,91 / 20,73 | 22,44 / 22,41 | 2 / 2 |
| Späte Stellung | 53,49 / 52,72 | 52,89 / 51,80 | 59,39 / 58,65 | 20,41 / 20,29 | 32,27 / 26,85 | 9 / 6 |
| Energiesparen | 30,02 / 30,01 | 30,03 / 30,02 | 30,01 / 30,00 | 37,33 / 36,71 | 38,53 / 38,31 | 239 / 240 |
| Dauerlauf | 59,99 / 59,99 | 59,96 / 59,99 | 60,00 / 60,00 | 17,69 / 17,62 | 21,82 / 19,64 | 18 / 5 |

**Standardbetrieb.** Die 36 Läufe erreichten 59,94 bis 60,05 FPS.
Von 17.280 Bildabständen dauerten 65 mindestens 25 ms (0,38 %).
Bei #287 waren es 51 (0,30 %). Der längste Abstand betrug 42,59 ms.
In Fleury lag die mittlere GPU-Zeit je Lauf bei 8,50 bis 10,14 ms
und damit unter 13 ms. Die sechs Fahrten mit Beschuss hatten zusammen
einen Abstand ab 25 ms. Der zusätzliche 40-FPS-Lauf erreichte
40,02 FPS. In Fleury überdecken 240, 320 und 480 Bilder bei den drei
Taktraten jeweils dieselben 32 Spielschritte.

**Späte Stellung.** Alle sechs Läufe lagen zwischen 58,25 und 59,45 FPS.
Die adaptive 3D-Breite bewegte sich hier zwischen zwei Dritteln und
drei Vierteln der Ausgabebreite. Pro Lauf entstanden sechs weitere
Trichter. Für sie wurden bei Frankreich insgesamt 16 und bei Deutschland
18 feine Geländestücke neu aufgebaut, pro Schritt höchstens vier.

**Kontrolle mit fester nativer Auflösung.** Die Übersicht bestand mit
60,01 / 60,01 FPS. Fleury verfehlte mit 58,03 / 57,52 FPS und
16,76 / 16,90 ms GPU-Zeit beide Ziele für Tempo und GPU. Die Fahrt
mit Beschuss erreichte 33,44 / 31,82 FPS. Die adaptive Auflösung
bleibt für flüssige Kamerafahrten auf diesem Mac wichtig.

### Aktive Effekte, Oberflächen und Speicher

| Szene | Effekte | Fundorte | Texel | Abschnitte | Kleinste aktive Fläche | Spitze in MiB | Ende in MiB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Fleury, Zoom 10 | 127 / 58 | 2 / 1 | 5.541 / 4.617 | 0 / 0 | 16.200 / 16.200 | 1.421 / 1.423 | 1.421 / 1.423 |
| Beide Batterien | 198 / 127 | 2 / 0 | 10.248 / 9.253 | 0 / 0 | 16.200 / 16.200 | 1.425 / 1.429 | 1.425 / 1.429 |
| Übersicht | 186 / 89 | 2 / 1 | 5.541 / 4.617 | 0 / 0 | 1.189 / 1.154 | 1.447 / 1.424 | 1.447 / 1.424 |
| Schwenk | 127 / 58 | 2 / 1 | 5.541 / 4.617 | 0 / 0 | 16.200 / 16.200 | 1.420 / 1.423 | 1.420 / 1.423 |
| Fahrt mit Feuer | 197 / 129 | 2 / 0 | 10.248 / 9.253 | 0 / 0 | 16.200 / 16.200 | 1.423 / 1.424 | 1.423 / 1.424 |
| Nahsicht, Zoom 2 | 127 / 58 | 2 / 1 | 5.541 / 4.617 | 0 / 0 | 16.200 / 16.200 | 1.421 / 1.421 | 1.421 / 1.421 |
| Späte Stellung | 134 / 158 | 0 / 2 | 13.423 / 14.427 | 16 / 18 | 16.200 / 16.200 | 1.433 / 1.424 | 1.433 / 1.424 |
| Energiesparen | 265 / 138 | 2 / 1 | 5.541 / 4.617 | 0 / 0 | 16.200 / 16.200 | 1.425 / 1.422 | 1.425 / 1.422 |
| Dauerlauf | 197 / 152 | 13 / 13 | 70.692 / 81.554 | 0 / 0 | 16.200 / 16.200 | 1.426 / 1.453 | 1.426 / 1.453 |

Die [Messung](../Game/FrontTrace.cs) erfasst diese Größen je Bild.
Die Tabelle und die [Läufe](Beschuss/Verdun/Laeufe.csv) schließen den
Vorlauf aus. Bei drei Durchgängen zeigt die Tabelle den Median der
jeweiligen Laufwerte. Die Höchstwerte können in verschiedenen Bildern
auftreten.

- **Effekte** zählt gleichzeitig aktive Instanzen wie Geschosse, Rauch,
  Splitter, Feuer und zusammenbrechende Modelle. Ein Einschlag kann
  mehrere Instanzen belegen. **Fundorte** zählt die Stellen mit
  zurückgelassenem Gerät oder Gepäck. Beide Spalten zeigen den Höchststand
  für die eigene Sicht, auch außerhalb des Bildausschnitts.
- **Texel** und **Abschnitte** zeigen die Summen `TexelGesamt` und
  `AbschnitteGesamt`. Die [Spuren](../Game/Scars.cs) zählen Schreibvorgänge
  auch bei Überlagerung. Ein Feld umfasst 64 Texel. Ein feines
  [Geländestück](../Game/TerrainModels.cs) misst in Verdun 4 × 4 Felder.
  Ein Neuaufbau zählt je betroffenem Stück und Spielschritt einmal.
  Gröbere Modelle und die Übertragung der Texturen sind darin nicht
  enthalten. Die gleichnamigen kurzen Spalten der CSV-Laufdaten geben
  jeweils den größten Wert eines Bildes an.
- **Aktive Fläche** zählt Kartenfelder in der [Maske](../Game/Overview.cs)
  der ruhenden Übersicht. Ohne vorberechneten Hintergrund steht der
  Gesamtwert 16.200 für die vollständige 3D-Darstellung. Die Zahl gibt
  weder sichtbare Bildpunkte noch die Zahl der Zeichenaufrufe an.
- **Speicher** ist der residente Prozessspeicher, einmal je angefangener
  Spielsekunde abgefragt und bis zur nächsten Stichprobe fortgeschrieben.
  `SpeicherMiB` ist in den Laufdaten das Maximum, `EndeMiB` die letzte
  Stichprobe und `rssMiB` eine separate Messung am Ende des Tests.

**Verlauf über 15 Kamerafahrten.** In den beiden Dauerläufen endete die
erste Fahrt bei 1.424,98 / 1.451,64 MiB, die letzte bei
1.426,30 / 1.452,98 MiB. In der ersten Fahrt waren bis zu 197 / 129
Effekte gleichzeitig aktiv, in der letzten 12 / 12. Am Ende blieben
je 13 Fundorte. Die langsamsten Fahrten erreichten 59,98 / 59,97 FPS.
Über je 7.200 Abstände dauerten 18 / 5 mindestens 25 ms, bei #287
waren es 3 / 2.

### Übersicht und Kamerafahrt

Die [fensterlosen Bildvergleiche](Beschuss/Verdun/Feldvergleich.txt)
prüfen den ersten Angriff und den [gespeicherten Stand nach zwei Stunden](#verdun-reproduzieren)
auf beiden Seiten. Die späte Stellung startet in Zoom 2 bei 1.253
Trichtern. Erst nach der Zeitmessung wechselt der Bildtest in die
Übersicht. Nach 32 Schritten zählt er **1.259 Trichter und 15 Breschen**
je Seite. Beim Schwenk, mit eingeklappter Anzeige, in Ruhe und nach
Drehung liegt jede dieser Stellen in der aktiven Fläche. Auch die
beobachteten Spuren liegen darin.

In der späten Stellung erfasste die aktive Fläche 5.691 bzw. 5.509
Felder. Gegenüber dem vollständig gezeichneten Referenzbild betrug
die mittlere absolute Abweichung pro Farbkanal nach dem Schwenk und in
der Übersicht jeweils 0,7358 bzw. 0,7365 von 255. Der Grenzwert ist 1.
Die [Prüfung](../Game/FieldViewportCheck.cs) nimmt jeden siebten Pixel
in beiden Achsen. Sie läuft getrennt von der Vollbildmessung und
vergleicht den gleichen angehaltenen Zustand. Die Option
`--feldtest` schaltet die adaptive Auflösung aus. In der späten
Nahsicht erreichte diese fensterlose Kontrolle vor dem Bildvergleich
28,59 / 28,27 FPS.

### Drei Stunden im Spielkern

Die [sechs Messpunkte](Beschuss/Verdun/Dauerbeschuss.csv) betreffen
eine eigenständige Simulation ohne Grafik. Der [Belastungstest](../Checks/FrontChecks.cs)
trifft abwechselnd Straße, Graben und Werk. Nach 43.200 Einschlägen
in 180 simulierten Minuten blieben ein Trichter, eine Bresche und zwölf
angerechnete Treffer an der Ruine. Von Minute 60 bis 180 lag der
Prozessspeicher bei 76.218.368 Byte (72,7 MiB), der verwaltete Speicher
nach Bereinigung bei etwa 8,54 MiB. Das 95. Perzentil je Spielschritt
lag je 30-Minuten-Block bei 0,030 bis 0,032 ms. Das Maximum von 70,197 ms
fiel in den ersten Block. Diese Zeiten enthalten keinen Bildaufbau.

[Spielstand, beide Verdun-Dateien und Netzwerk](Beschuss/Pruefung.txt)
bestanden. Das Duell prüfte übereinstimmende Schäden nach derselben
Feuerfolge. Die 416 Zeilen der Vergleichspartien mit `--mit-spielen`
stimmen byteweise mit #287 überein. Speicherformat, Netzwerkprotokoll
und Regeln blieben unverändert.

### Messdaten zum Beschuss

- [Alle 56 Läufe](Beschuss/Verdun/Laeufe.csv) · [Mediane](Beschuss/Verdun/Mediane.csv) ·
  [Fahrtabschnitte](Beschuss/Verdun/Abschnitte.csv) · [Einzelbilder mit Vorlauf](Beschuss/Verdun/Bilder.csv.gz) ·
  [Differenzen](Beschuss/Verdun/Differenzen.csv) jeweils #288 abzüglich #285 bzw. #287.
- [Zusatzlauf bei 40 FPS](Beschuss/Verdun/40FPS.txt) ·
  [Prüfschritte für Bilder und Spielregeln](Beschuss.md#prüfung-wiederholen).
- Die fensterlose Metal-Vorlage und der Vollbildexport hatten
  bytegleiche Spieldaten und dieselbe .NET-Assembly. SHA-256 für
  `Redoubt.pck` war `aa4bf20d9da0222d5558a0df22a5b6d25ad4e8e34b1779a5cd9b822646d78e1f`,
  für `Redoubt.dll` `1604c5ef44e0bee473b5ee1c96dfe5cd414e3f7e4aaa5e36fa018a957dc60d62`.

Mit einem neuen Zielordner und den [Voraussetzungen für macOS](Erweiterungen.md#prüfen-auf-macos)
lassen sich die Reihen getrennt wiederholen. Die beiden späten Spielstände
legt das Skript beim ersten Durchlauf an.

```sh
ordner=build/288/Anzeige
python3 -B Checks/verdun_frames.py --logs "$ordner" messen adaptiv \
    --scenes gesamt fahrt fleury schwenk feuer nah spaet spar
python3 -B Checks/verdun_frames.py --logs "$ordner" messen lang --rounds 1 --scenes lang
python3 -B Checks/verdun_frames.py --logs "$ordner" messen nativ --native --rounds 1 --scenes fleury gesamt fahrt
spiel=build/Redoubt.app/Contents/MacOS/Redoubt
"$spiel" --fullscreen --max-fps 40 -- --benchmark --verdun --front --vergleich --spielrate --bildfolge > "$ordner/fps40.log"
"$spiel" --fullscreen -- --anzeigetest
python3 -B Checks/verdun_frames.py --logs "$ordner" auswerten adaptiv lang nativ \
    --figures --damage --dest "$ordner/Auswertung" --reference docs/Kamerafahrt/Mediane.csv \
    --reference docs/Trupps/Verdun/Mediane.csv
```

Der folgende Vergleich benötigt zusätzlich die [Metal-Testvorlage](#messung-wiederholen).
Er verwendet dieselben Spielstände wie die Vollbildläufe.

```sh
feldvergleich() {
    build/288/Test.app/Contents/MacOS/Redoubt --headless --rendering-method forward_plus \
        --rendering-driver metal --windowed --resolution 3456x2168 --max-fps 60 -- \
        --benchmark --verdun --front --vergleich --feldtest --spielrate "$@"
}
feldvergleich --uebersicht
feldvergleich --deutsch
feldvergleich --spaetlast --bildfolge
feldvergleich --spaetlast --bildfolge --deutsch
```

# Truppbewegungen in Serre und Verdun

**48 von 48 Kurzproben in Verdun erreichten die Ziele aus
#285.**
Die [Serre-Probe](Trupps.md) zu #287
zeigt Vorrücken, Sichern, Beschuss, Grabenwechsel, Behandlung und
Waffenbedienung auf beiden Seiten. Die Rückmeldung zur unbeschrifteten
Probe war „unklar“. Die [Überarbeitung](Trupps.md#lesbarkeit-ohne-beschriftung)
trennt die Gruppen räumlich deutlicher und macht die Sanitätstasche
heller. Die Lesbarkeit der neuen Fassung ist noch nicht durch eine
weitere Person bestätigt.

[60 Bildfolgen](Trupps.md#bildfolgen) · [Spielprobe für den lokalen Browser](Trupps/Serre.html) ·
[Serre-Prüfprotokoll](Trupps/Pruefung.txt) · [Messdaten](#messdaten-der-truppbewegungen)

## Verdun mit bewegten Trupps

Der gemessene Stand (`f57e6232391e`)
lief am 24. Dezember 2026 auf dem MacBook Pro mit M2 Pro, 19 GPU-Kernen
und 16 GB gemeinsamem Speicher. Der signierte arm64-Export mit
Godot 4.8 .NET, Metal und Forward+ lief in echtem Vollbild mit Ton,
HUD und 3.456 × 2.168 Ausgabepixeln. Für den Vergleich mit
[der Referenz #285](Kamerafahrt/Mediane.csv) und
[dem Vorgänger #286](Landschaft/Anzeige/Mediane.csv) prüft das Skript
41.960 Bilder einschließlich Vorlauf. Schritt, Zoom, Drehung,
Figurendetail und Zahl der sichtbaren Explosionen stimmen in allen
Wiederholungen mit beiden Referenzen überein.

Bei 40 der 56 Starts meldete Godot auf macOS nach vier Sekunden bereits
Vollbild, die Spielfläche hatte aber noch 1.280 × 800 Pixel. Die
[bestehende Wiederholung](../Game/ExportCheck.cs) holte den Wechsel
vor dem Kartenaufbau nach. Für alle 56 Läufe bestätigte der Test am
Anfang und Ende 3.456 × 2.168 Pixel.

In jeder Zelle steht Frankreich vor Deutschland. Die kurzen Szenen
zeigen den Median aus drei abwechselnden Durchgängen je Seite.
Die letzten drei Spalten gelten für #287. Die [Grenzwerte](#messung-und-grenzwerte)
gelten je Lauf. Bei 60 FPS dürfen höchstens vier von 480 Abständen
25 ms oder länger dauern. Die späte Stellung hat ein eigenes Ziel von
40 FPS. Bei 30 FPS im Energiesparmodus dauert ein reguläres Bild 33,33 ms.
Der Dauerlauf umfasst je Seite 7.200 Abstände.

| Szene | FPS #285 | FPS #286 | FPS #287 | P95 in ms | P99 in ms | ≥ 25 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Fleury, Zoom 10 | 60,03 / 60,01 | 60,02 / 59,99 | 60,00 / 60,00 | 21,23 / 21,30 | 22,22 / 22,77 | 2 / 2 |
| Beide Batterien | 60,04 / 60,04 | 60,01 / 60,03 | 60,03 / 60,02 | 21,25 / 21,34 | 22,35 / 21,84 | 2 / 2 |
| Übersicht | 60,02 / 60,00 | 60,01 / 60,02 | 60,01 / 60,02 | 19,22 / 18,32 | 20,63 / 19,14 | 1 / 1 |
| Schwenk | 60,05 / 60,01 | 60,03 / 60,02 | 60,01 / 60,05 | 19,05 / 18,95 | 21,25 / 20,89 | 1 / 1 |
| Fahrt mit Feuer | 60,03 / 59,97 | 60,00 / 59,98 | 59,99 / 60,00 | 18,06 / 18,25 | 20,69 / 20,93 | 1 / 0 |
| Nahsicht, Zoom 2 | 60,04 / 60,01 | 60,03 / 59,97 | 60,03 / 59,97 | 20,88 / 20,61 | 21,85 / 21,57 | 3 / 2 |
| Späte Stellung | 53,49 / 52,72 | 53,20 / 51,86 | 52,89 / 51,80 | 24,55 / 25,33 | 34,27 / 28,55 | 15 / 35 |
| Energiesparen | 30,02 / 30,01 | 30,01 / 30,02 | 30,03 / 30,02 | 35,62 / 36,85 | 39,20 / 37,85 | 239 / 240 |
| Dauerlauf | 59,99 / 59,99 | 59,97 / 59,98 | 59,96 / 59,99 | 16,86 / 17,64 | 18,49 / 19,85 | 3 / 2 |

**Standardläufe.** Die 36 Läufe lagen bei 59,95 bis 60,07 FPS.
Von 17.280 Abständen dauerten 51 mindestens 25 ms
(0,30 %), zuvor 59.
Der längste Abstand betrug 40,805 ms. In Fleury
verbrauchte die GPU im Mittel je Bild 10,26 bis 10,35 ms
bei einem Ziel unter 13 ms. Die späte Stellung erreichte
51,52 bis 52,95 FPS. Die [40-FPS-Probe](Trupps/Verdun/40FPS.txt)
ergab 40,03 FPS. Bei der festen Kamera in Fleury decken die
240, 320 und 480 Bilder der drei Taktraten jeweils dieselben
32 Spielschritte ab.

**Fahrt mit Beschuss.** Über sechs Fahrten dauerten 4 von 2.880
Abständen mindestens 25 ms, zuvor 2. Der Median der ersten Frontbilder
betrug 50,08 ms. Während der Drehung erreichte die Kamera
59,89 FPS. Beim Abstieg zur Nahsicht lag der Median der jeweils
längsten Abstände bei 25,26 ms.

### Sichtbare Figuren und Animationszeit

Die Spalten für Trupps, Figuren, gehende Trupps und Waffenstellungen
zeigen die jeweiligen Höchstwerte im Messfenster. Sie können zu
unterschiedlichen Zeitpunkten auftreten. Die letzten drei Spalten
zeigen die mittlere Zeit je Bild in ms, bei Kurzproben als
Median der drei Laufmittel.

| Szene | Trupps | Figuren | In Bewegung | Stellungen | Animation | CPU | GPU |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Fleury, Zoom 10 | 12 / 12 | 36 / 36 | 9 / 5 | 0 / 0 | 0,312 / 0,267 | 6,97 / 6,71 | 10,30 / 10,28 |
| Beide Batterien | 12 / 12 | 36 / 36 | 9 / 7 | 0 / 0 | 0,299 / 0,242 | 7,22 / 6,69 | 9,26 / 10,98 |
| Übersicht | 34 / 30 | 102 / 90 | 19 / 15 | 2 / 2 | 0,152 / 0,117 | 4,69 / 4,09 | 12,86 / 12,53 |
| Schwenk | 12 / 12 | 36 / 36 | 9 / 5 | 0 / 0 | 0,255 / 0,203 | 7,05 / 7,00 | 9,07 / 10,43 |
| Fahrt mit Feuer | 33 / 30 | 99 / 90 | 13 / 7 | 2 / 2 | 0,181 / 0,142 | 6,93 / 6,54 | 12,48 / 12,57 |
| Nahsicht, Zoom 2 | 4 / 4 | 10 / 6 | 3 / 2 | 0 / 0 | 0,336 / 0,316 | 6,33 / 6,87 | 10,91 / 9,27 |
| Späte Stellung | 4 / 2 | 9 / 6 | 2 / 2 | 0 / 0 | 0,327 / 0,296 | 6,39 / 6,09 | 16,41 / 17,13 |
| Energiesparen | 12 / 12 | 36 / 36 | 9 / 5 | 0 / 0 | 0,441 / 0,356 | 12,13 / 11,37 | 16,51 / 16,55 |
| Dauerlauf | 33 / 30 | 99 / 90 | 13 / 10 | 2 / 2 | 0,135 / 0,132 | 7,22 / 6,05 | 11,66 / 11,06 |

[Die Zählung](../Game/FrontTrace.cs) erfasst eigene Trupps und sichtbare
Kontakte. Mindestens eine Figur muss mit der Hüfte im Spielfeld liegen.
Die seitliche Bedienleiste und ausgeblendete Modelle zählen nicht mit.
Die Probe prüft keine Verdeckung einzelner Pixel durch Gelände, Rauch
oder Nachbarfiguren. „In Bewegung“ zählt Trupps mit aktiver Gehbewegung
einschließlich Anlauf und Abbremsen. Für MG und Geschütze zählt
der Mittelpunkt der Stellung. Ihre fest ins Waffenmodell eingebauten
Bediener zählen nicht zusätzlich als einzelne Infanteristen.
Die ältere Angabe `visible` prüft nur das Truppsymbol je Spielschritt.

`AnimationMs` misst die verstrichene Zeit im [C#-Teil der Darstellung](../Game/Troops.cs)
für alle bekannten Bodentrupps und Waffenstellungen, auch außerhalb
des Ausschnitts. Sie umfasst Aufstellung, Bodentests, Gelenke und
Übergabe an Godot. Die Zählung folgt danach. Die CPU-Spalte enthält
die gesamte Prozesszeit einschließlich Messung. Die GPU-Spalte enthält
auch die Arbeit der Shader. Die drei Werte sind daher nicht addierbar.
Die zusätzliche Zeitmessung ist nur bei `--bildfolge` aktiv.
Das 99. Perzentil der Animationszeit lag in Fleury bei
0,637 / 0,593 ms, in der Nahsicht bei 1,011 / 0,803 ms
und auf der Fahrt bei 0,446 / 0,410 ms.
In der langsamsten Einzelmessung der 36 Standardläufe dauerte
die Platzierung aller Trupps 3,434 ms.

### Aufbau, Dauerlauf und native Auflösung

Bei 42 Starts ohne geladenen Spielstand dauerte der Kartenaufbau bis
zum ersten Bild im Median 3.010 ms. Der residente Prozessspeicher
lag zu diesem Zeitpunkt bei 1.219 MiB, am Ende bei 1.422 MiB.
Im Vorgänger lagen die Werte bei 3.010 ms, 1.218 und 1.421 MiB.

In jeweils 120 simulierten Sekunden wiederholte die Kamera die Fahrt
15-mal. Von 14.400 Abständen dauerten 5 mindestens 25 ms.
Die langsamste Fahrt erreichte 59,46 / 59,87 FPS,
die letzte 60,00 / 60,00 FPS.
Am Ende belegte das Spiel 1.429 / 1.425 MiB.

Bei fester nativer Auflösung und vollen Ferndetails erreichten
2 von 6 Kontrollen die Standardziele. Die Übersicht
erreichte 60,01 / 60,01 FPS, Fleury
58,36 / 58,08 FPS und die Fahrt
32,23 / 32,06 FPS. Die automatische Regelung
ist besonders bei der Drehung wichtig. Während der adaptiven Fahrt lag der
mittlere 3D-Faktor bei 0,667 / 0,676. Das HUD bleibt in Ausgabeauflösung.

### Messdaten der Truppbewegungen

- **Vollbild mit Ton** · [56 Läufe](Trupps/Verdun/Laeufe.csv) ·
  [Mediane](Trupps/Verdun/Mediane.csv) · [Fahrtabschnitte](Trupps/Verdun/Abschnitte.csv) ·
  [Einzelbilder](Trupps/Verdun/Bilder.csv.gz) · [Differenzen zu #285 und #286](Trupps/Verdun/Differenzen.csv).
  Die Differenzen zeigen jeweils den Wert aus #287 abzüglich der Referenz.
  Für die neuen Figurenwerte gibt es keine älteren Vergleichszahlen.
- **Fensterlose Vorprobe** · [12 Läufe](Trupps/Vorprobe/Laeufe.csv) ·
  [Mediane](Trupps/Vorprobe/Mediane.csv) · [Abschnitte](Trupps/Vorprobe/Abschnitte.csv) ·
  [Einzelbilder](Trupps/Vorprobe/Bilder.csv.gz). Vor der Überarbeitung
  von Sicherung und Sanitäter erreichten vier der zwölf Läufe die Ziele.
  Die Messungen der gesonderten Metal-Vorlage bleiben vom Vollbild getrennt.
- **Fensterlose Kontrolle des Endstands** · [16 Läufe](Trupps/Fensterlos/Laeufe.csv) ·
  [Ergebnisse](Trupps/Fensterlos/Mediane.csv) · [Abschnitte](Trupps/Fensterlos/Abschnitte.csv) ·
  [Einzelbilder](Trupps/Fensterlos/Bilder.csv.gz) ·
  [Vergleich zur fensterlosen Reihe aus #286](Trupps/Fensterlos/Differenzen.csv).
  5 der 16 Läufe erreichten ihr jeweiliges Ziel. Für jede Kombination
  aus Seite und Szene gibt es hier nur einen Durchgang. Auf der Fahrt
  ergaben sich 54,27 / 55,07 FPS.
  Bei zwei Starts erkannte die [Symbolprüfung](../Game/Benchmark.cs)
  das Infanteriezeichen in der ersten Reihe der [gemeinsamen Textur](../Game/Emblems.cs)
  nicht. Betroffen waren „Beide Batterien“ auf deutscher Seite und die
  späte Stellung auf französischer Seite. Beide Tests brachen vor dem
  Messfenster ab. Die [Wiederholungen](Trupps/Pruefung.txt) mit derselben
  App bestanden die Symbolprüfung. Der deutsche Lauf ist mit 60,01 FPS
  und neun Abständen ab 25 ms als Zielverfehlung enthalten. Die Ursache
  der Fehlermeldungen bleibt offen. Alle 56 Vollbildläufe bestanden
  die Symbolprüfung.

Die [Serre-Prüfung](Trupps.md#prüfung-wiederholen) enthält die
Befehle für die Bildfolgen und den Vergleich bei 30, 40 und 60 Hz.
Im Vergleich der adaptiven Untergrenze mit voller Auflösung blieben
in 16 Karten- und Seitenkombinationen bei allen drei Zoomstufen
je 35.292 Prüfpunkte im HUD identisch. Die Randprobe bestand an allen
sieben Orten auf beiden Seiten. Die beiden Spielfeldkameras bestanden
`--feldtest` in Verdun. Die fensterlose Testvorlage bot im Größenmenü
keinen Eintrag für 1.024 × 640. Die Bedienprobe lief deshalb im regulären
Export mit echtem Größenwechsel. Dort bestanden auch F11 und Rückkehr
ins Vollbild. Die [Protokolle](Trupps/Pruefung.txt) halten die Prüfungen
und den Abgleich der beiden Exportpakete fest.

Zur Wiederholung der Messreihe die [Vollbildbefehle](#messreihe-wiederholen)
mit `ordner=build/287/Wiederholung` verwenden. Bei der Auswertung die
Messung der Figuren einschalten und die beiden Vollbildreihen angeben.

```sh
python3 -B Checks/verdun_frames.py --logs "$ordner" auswerten adaptiv lang nativ \
    --figures --dest "$ordner/Auswertung" --reference docs/Kamerafahrt/Mediane.csv \
    --reference docs/Landschaft/Anzeige/Mediane.csv
```

Für die getrennte fensterlose Kontrolle der acht kurzen Szenen
`--app "$testapp" --offscreen --rounds 1` an `messen adaptiv`
anhängen und `auswerten adaptiv --figures --offscreen` mit
`--reference docs/Landschaft/Verdun/Mediane.csv` verwenden.

---

# Landschaften in Serre und Verdun

**Verdun erreichte mit dem neuen Gelände auf diesem M2 Pro alle
48 Ziele im [Vollbild mit Ton](#vollbild-mit-ton).** Bei der Fahrt
mit Drehung und Beschuss dauerten zwei von 2.880 Bildabständen
mindestens 25 ms. Die [Kontrolle ohne Fenster](#getrennte-kontrolle-ohne-fenster)
erreichte 18 von 48 Zielen.

Für #286 zeigen die
[48 Bildpaare aus Serre](Landkarten.md#48-bildpaare) den Westweg, die
Gehölze und den Zugang zu B aus beiden Richtungen. Die
[Spielprobe ohne Ortsnamen](Landkarten.md#spielprobe-ohne-ortsnamen)
beschreibt die sechs Zuordnungen und die leicht zu verwechselnde Leiter.
Die [Übersichten und Ortsbelege](Landkarten.md#übertragung-auf-die-anderen-sechs-orte)
decken die Übertragung auf die anderen Karten ab.

| Verdun | Vorher | Nachher |
| --- | --- | --- |
| Fleury, Zoom 10 | ![Mauern und Gräben vor dem Umbau](Landschaft/vorher/Verdun-Blue-10-Feld.webp) | ![Feuchter Lehm, Fahrspuren und Mauerreste](Landschaft/nachher/Verdun-Blue-10-Feld.webp) |
| Waldreste bei (104,50), Zoom 9 | ![Alte Gehölzform](Landschaft/vorher/Waldreste-Blue-9-Feld.webp) | ![Gebrochene Stämme und unterschiedliche Trichterränder](Landschaft/nachher/Waldreste-Blue-9-Feld.webp) |

Diese Standbilder stammen aus der freien Übung bei Schritt 0. Die
Zeitmessung beginnt in einem laufenden Gefecht. In beiden Fällen wählt
das [Kartenprofil](../Core/Landscapes.cs) dieselben Bodenmaterialien,
zerschossenen Baumkronen und Stümpfe. Die bewegliche Kamera durchläuft
die [Detailstufen](Gelaende.md#gehölze-grasnarbe-und-hinterland)
automatisch.

## Bild und Spielregeln

[Prüfprotokoll](Landschaft/Pruefung.txt) · [Kameras](Landschaft/Kameras.csv) ·
[Serre wiederholen](Landkarten.md#bildvergleich-wiederholen)

Im lokalen Metal-Export mit 3.456 × 2.168 Pixeln wurden pro Vergleich
35.292 Punkte der unteren Bedienleiste geprüft. Sie waren jeweils
identisch. Die Tabelle zeigt den mittleren absoluten Abstand je
Farbkanal im Spielfeld vor der JPEG-Kompression. Zwei Drittel sind die
untere Grenze der automatischen Regelung. Die halbe Auflösung ist eine
zusätzliche Kontrolle.

| Seite | Zoom | Volle Auflösung | Adaptive Untergrenze | RGB-Abstand bei ⅔ | Gegenprobe bei ½ |
| --- | --- | --- | --- | ---: | ---: |
| Britisch | 2 | [Nativ](Landschaft/Qualitaet/Blue-2-nativ.jpg) | [Adaptiv](Landschaft/Qualitaet/Blue-2-adaptiv.jpg) | 2,867 | 3,321 |
| Britisch | 10 | [Nativ](Landschaft/Qualitaet/Blue-10-nativ.jpg) | [Adaptiv](Landschaft/Qualitaet/Blue-10-adaptiv.jpg) | 4,442 | 6,090 |
| Britisch | Übersicht | [Nativ](Landschaft/Qualitaet/Blue-Karte-nativ.jpg) | [Adaptiv](Landschaft/Qualitaet/Blue-Karte-adaptiv.jpg) | 1,084 | 1,261 |
| Deutsch | 2 | [Nativ](Landschaft/Qualitaet/Gold-2-nativ.jpg) | [Adaptiv](Landschaft/Qualitaet/Gold-2-adaptiv.jpg) | 2,686 | 3,071 |
| Deutsch | 10 | [Nativ](Landschaft/Qualitaet/Gold-10-nativ.jpg) | [Adaptiv](Landschaft/Qualitaet/Gold-10-adaptiv.jpg) | 4,373 | 5,999 |
| Deutsch | Übersicht | [Nativ](Landschaft/Qualitaet/Gold-Karte-nativ.jpg) | [Adaptiv](Landschaft/Qualitaet/Gold-Karte-adaptiv.jpg) | 1,060 | 1,248 |

- Alle 18 Karten- und Seitenkombinationen einschließlich der
  Serre-Varianten bestanden den Qualitätsvergleich. Die Prüfung umfasst
  Zielmarken, Rückprojektion, Kamerawechsel, Wetter und Pause.
- Die [Randprobe](../Game/BorderCheck.cs) prüft beide Seiten an allen
  sieben Orten. Das letzte Feld lässt sich anklicken und auf der Minikarte
  anwählen. Ein Klick drei Felder weiter liegt außerhalb. Randscrollen und
  die zentrierte Übersicht bleiben erhalten. Bei Serre durchläuft die
  Kamera an drei Stellen je Seite jeweils 65 Winkel und Bildhöhen
  zwischen 2 und 18. Die angeklickte Zelle bleibt unter dem Zielpunkt.
  Die Kontrolle erfasst 101 Grabenfelder und 34 Leitern. Die Flaggen der
  vier Gebäudetypen stimmen bei vier Schadensständen und drei Detailstufen
  mit der jeweiligen Seite überein. Das importierte Ruinenmodell hat
  kein Flaggentuch.
- Ein verdeckter Marsch über 24 Schritte und die Gegenprobe ohne Befehl
  ergeben für beide Beobachter identische Bodenspuren und Baumpositionen.
  Nur eigene und beobachtete Figuren gelangen in die Darstellung und
  können Schatten werfen. Bäume außerhalb der Karte werfen keine Schatten.
- Der [Vergleich im Spielkern](../Checks/LandscapeChecks.cs) entfernt
  in der Gegenprobe das gesamte Landschaftsprofil. Für beide Sieger
  stimmen Bewegung, Sichtmasken, Kontakte, Treffer, Punkte und Ergebnis
  bis zum Ende überein. Die Prüfung vergleicht Deckung und Begehbarkeit
  aller Zellen zu Beginn und bei Treffern.
- Gegenüber dem Ausgangsstand stimmen die Protokolle von
  `--landkarten`, `--mulde` und `--mit-spielen` byteweise überein,
  darunter 406 Zeilen des Spieltests. Alle zwölf Kombinationen aus
  Seite, Zoom und Auswahl in `--hangtest` ergeben dieselben Standorte
  und Treffer bei Schritt 106. Die gesonderte Geländekante bei (22,16)
  bleibt auf die Übung Mulde begrenzt.
- Die [beiden weiteren Fronttests](front.py) verwendeten noch alte
  Startschritte. In beiden Exporten begann die Messung mit 46 Trupps
  in Beaumont-Hamel bei B in Schritt 781 und in Pozières bei A in
  Schritt 771. Nach 480 Bildern endeten sie bei 813 und 803.
  Die [Tests des Messskripts](../Checks/test_front.py) prüfen diese
  Szenen einschließlich der aufsummierten CPU- und GPU-Zeit.

### Kartenwechsel

In zwei Läufen der fensterlosen Metal-Testvorlage brach Godot mit
`EXC_BAD_ACCESS` ab. Betroffen waren `--landkarten --alle-orte` und die
Bildserie mit `--blickpunkte` nach dem Uschok-Pass. Beide Stapelspuren
führten von `Window::_update_viewport_size` über `Viewport::_set_size`
zu `TextServerAdvanced::_unreference_oversampling_level`. Beim Wechsel
zwischen Menü und Spielfeld gibt Godot die Rasterdaten der alten
Schriftgröße frei. Die [Schriften des HUD](../Game/Hud.cs) bleiben
deshalb über die gesamte Folge von Partien erhalten. Die Schriftgrößen
und die Skalierung der Oberfläche bleiben gleich. Mit dem neuen
Export entstanden alle 128 Aufnahmen. Beide vollständigen Wiederholungen
der Kartenprobe sowie die Ebenen-, Qualitäts- und Randprüfungen liefen
ohne erneuten Absturz durch.

In der Ebenenprüfung meldete die .NET-Brücke einmal
`Handle is not initialized` in `ScriptManagerBridge.SetGodotObjectPtr`.
Alle 18 Fälle endeten mit `EBENEN OK`. Zwei vollständige Wiederholungen
derselben Prüfung mit demselben Export liefen ohne Meldung. Die Ursache
der einzelnen Meldung bleibt offen.

Die Vergleichsläufe für die beiden Spielfeldkameras in Verdun bestanden
mit ausgeklappter und eingeklappter Oberfläche, bei Drehung und in der
Nahsicht. Die größte mittlere Abweichung im eingeschwungenen Bild lag
bei 0,7464 Stufen je Farbkanal. Das erste Bild unmittelbar nach dem
Drehen wich auf französischer Seite um 2,2167 Stufen ab, auf deutscher
um 2,2241.

## Messreihe für das neue Gelände

Die Messungen vom 24. Dezember 2026 liefen auf dem MacBook Pro mit
M2 Pro, 19 GPU-Kernen und 16 GB gemeinsamem Speicher. Beide Stände
verwenden Godot 4.8 .NET, arm64, Forward+, Metal, die reguläre
Bedienoberfläche und 3.456 × 2.168 Ausgabepixel.

### Vollbild mit Ton

Die neue Landschaft (`7c0c8bb9096f`)
lief im regulären signierten macOS-Export mit Ton. Für den direkten
Vergleich gelten die [Vollbildwerte aus #285](Kamerafahrt/Mediane.csv).
Zwischen dessen gemessenem Stand (`b6083a75df0b`)
und dem Ausgangsstand von #286 (`d3bd4724d25d`)
blieben Spiel, Kern und Messcode unverändert. Damit sind die Referenz
und der unmittelbare Vorgänger dieselbe Fassung.

Je Zelle steht Frankreich vor Deutschland. Die kurzen Szenen zeigen
den Median von drei abwechselnden Durchgängen je Seite. GPU-Zeit, P95,
P99 und die Anzahl der Abstände ab 25 ms beziehen sich auf #286.
Die [Grenzwerte](#messung-und-grenzwerte) gelten pro Lauf und Seite.
Die 48 Kurzproben, zwei Dauerläufe und sechs nativen Kontrollen enthalten
mit dem Vorlauf 41.960 Bilder. Für alle stimmen Spielschritt, Zoom,
Winkel, Figurenstufe und sichtbare Explosionen mit der Referenz überein.

| Verdun | FPS #285 | FPS #286 | GPU in ms | P95 in ms | P99 in ms | ≥ 25 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Fleury, Zoom 10 | 60,03 / 60,01 | 60,02 / 59,99 | 10,12 / 10,15 | 21,19 / 21,46 | 21,96 / 22,18 | 3 / 3 |
| Beide Batterien | 60,04 / 60,04 | 60,01 / 60,03 | 10,84 / 10,82 | 20,86 / 21,29 | 21,95 / 22,56 | 2 / 3 |
| Übersicht | 60,02 / 60,00 | 60,01 / 60,02 | 12,72 / 12,45 | 19,13 / 18,25 | 20,56 / 19,41 | 1 / 0 |
| Schwenk | 60,05 / 60,01 | 60,03 / 60,02 | 10,34 / 10,39 | 19,02 / 19,01 | 20,78 / 20,94 | 2 / 1 |
| Fahrt mit Feuer | 60,03 / 59,97 | 60,00 / 59,98 | 12,42 / 12,55 | 18,17 / 17,68 | 20,43 / 21,21 | 0 / 0 |
| Nahsicht, Zoom 2 | 60,04 / 60,01 | 60,03 / 59,97 | 10,90 / 8,05 | 20,25 / 20,75 | 21,71 / 21,43 | 2 / 2 |
| Späte Stellung | 53,49 / 52,72 | 53,20 / 51,86 | 16,30 / 17,08 | 24,21 / 24,92 | 31,56 / 34,23 | 12 / 19 |
| Energiesparen | 30,02 / 30,01 | 30,01 / 30,02 | 16,41 / 16,62 | 34,52 / 34,36 | 36,73 / 36,28 | 240 / 239 |
| Dauerlauf | 59,99 / 59,99 | 59,97 / 59,98 | 11,62 / 10,92 | 16,81 / 17,70 | 18,35 / 19,92 | 0 / 1 |

**Alle 48 Kurzproben erreichten ihr Szenenziel.** Die 36 Standardläufe
lagen zwischen 59,97 und 60,05 FPS. Von 17.280 Bildabständen dauerten
59 mindestens 25 ms (0,34 %). Zuvor waren es 67 (0,39 %). Der längste
Abstand betrug 40,62 ms. In Fleury kostete die Darstellung im Mittel
je Lauf 10,12 bis 10,17 ms GPU-Zeit bei einem 3D-Faktor von 0,75.
Die Übersicht blieb bei voller Auflösung. Die späte Stellung erreichte
51,64 bis 53,26 FPS bei einem Ziel von 40. Im Energiesparmodus dauert
ein reguläres Bild bereits 33,33 ms. Die separate
[40-FPS-Probe](Landschaft/Anzeige/40FPS.txt) ergab 40,02 FPS und
erneut 32 Spielschritte in 320 Bildern.

**Kamerafahrt mit Beschuss.** Über alle sechs Fahrten dauerten zwei
von 2.880 Bildabständen mindestens 25 ms, zuvor 17. Bis zum ersten
Frontbild vergingen im Median 50,65 statt 44,70 ms. Während der
Drehung erreichte die Kamera 59,89 FPS, zuvor 60,00 FPS. Beim Abstieg
zur Nahsicht sank der Median der jeweils längsten Abstände von 31,95
auf 24,40 ms. Die CPU-Zeit je Bild sank über die ganze Fahrt von
7,71 bzw. 7,40 ms auf 6,74 bzw. 6,44 ms. Im Gegenzug brauchte die GPU
rund 0,7 ms mehr. Der mittlere 3D-Faktor lag bei rund 0,68.

**Kontrolle mit fester nativer Auflösung und vollen Ferndetails.**
Die Übersicht erreichte 59,99 bzw. 60,02 FPS. Fleury fiel von 59,97
bzw. 59,95 auf 58,47 bzw. 58,15 FPS, die Fahrt von 36,94 bzw.
36,71 auf 32,19 bzw. 32,00 FPS. Damit verfehlten vier der sechs
Kontrollen die Ziele. Besonders bei der Drehung braucht das neue
Gelände die automatische Anpassung der Auflösung und der Ferndetails.

**Aufbau und Speicher.** Bei 42 Starts ohne geladenen Spielstand stieg
die Zeit vom Beginn des Kartenaufbaus bis zum ersten Bild im Median
von 2.894 auf 3.010 ms. Der residente Prozessspeicher stieg dabei von
1.209 auf 1.218 MiB und am Ende der Läufe von 1.417 auf 1.421 MiB.

**Dauerlauf.** In jeweils 120 simulierten Sekunden wiederholte die
Kamera die Fahrt 15-mal. Von 14.400 Abständen dauerte einer mindestens 25 ms,
zuvor waren es 46. Die zweite Fahrt war mit 59,52 bzw. 59,77 FPS die
langsamste. Die letzte erreichte beidseits 60,00 FPS. Am Ende belegte
das Spiel 1.420 bzw. 1.419 MiB, zuvor jeweils 1.416 MiB. Die Messung
erlaubt keine Aussage über längere Sitzungen oder die Chiptemperatur.

Die [Einzelläufe](Landschaft/Anzeige/Laeufe.csv) und
[Mediane](Landschaft/Anzeige/Mediane.csv) enthalten auch CPU-Zeit,
Speicher, Ladezeit, 3D-Faktor und längsten Bildabstand. Die
[Fahrtabschnitte](Landschaft/Anzeige/Abschnitte.csv) zeigen den ersten
Aufbau, beide Drehungen und die einzelnen Wiederholungen im Dauerlauf.
Die [Bildfolge](Landschaft/Anzeige/Bilder.csv.gz) enthält die Rohwerte.
Die [Differenzen](Landschaft/Anzeige/Differenzen.csv) weisen die
Abweichungen zur Vollbildreferenz und zur getrennten fensterlosen
Kontrolle aus.

**Anzeigewechsel.** Der [Anzeigetest](../Game/ExportCheck.cs) prüfte
die Auswahl von 60, 40 und 30 FPS, Leerlauf und erneute Bewegung.
Mit F11 wechselte das pausierte Spiel zwischen dem Fenster mit
1.024 × 640 Pixeln und dem Vollbild. Die Kantenglättung wechselte
von MSAA 2× zu FXAA. Pause und Spielschritt blieben erhalten.
Nach dem Fortsetzen stimmten Simulationstakt und Rückprojektion.
Das [Prüfprotokoll](Landschaft/Pruefung.txt) endet mit `ANZEIGE OK`.

## Getrennte Kontrolle ohne Fenster

Während einer Bildschirmsperre meldete macOS 1.280 × 800 oder ein
maximiertes Fenster mit 3.456 × 1.922 Pixeln. Diese Starts gingen in
keine Reihe ein. Die folgenden Kontrollen liefen in signierten
Exportkopien mit Metal ohne Bildschirm- und Tonausgabe. Sie messen den
Abstand fertiger Bilder in Godot einschließlich aller Kamerabewegungen.
Der direkte Vergleich verwendet den
Vorgänger mit Aufnahmefunktion (`0c2fdeb774da`)
in derselben fensterlosen Testvorlage. Aus dem Vergleich zwischen den
beiden Ausgabearten lässt sich der Einfluss des Geländes allein nicht
bestimmen.

Je Zelle steht Frankreich vor Deutschland. Nur die erste Zahlenspalte
stammt aus dem Vollbild. Die übrigen Werte gelten für die fensterlosen
Läufe. GPU-Zeit, P99 und die Zahl der langen Abstände beziehen sich auf
das neue Gelände. Für jede kurze Szene liegen in beiden Fassungen drei
abwechselnde Läufe pro Seite vor. Die Tabelle zeigt jeweils den Median.
Der Dauerlauf umfasst 7.200 Bilder pro Seite, die Energiesparprobe 240
und die übrigen Kurzproben 480.

| Verdun | FPS #285 Vollbild | FPS Vorgänger | FPS neu | GPU in ms | P99 in ms | ≥ 25 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Fleury, Zoom 10 | 60,03 / 60,01 | 60,00 / 59,93 | 59,94 / 59,88 | 8,60 / 10,11 | 30,39 / 29,08 | 22 / 15 |
| Beide Batterien | 60,04 / 60,04 | 59,96 / 60,00 | 59,94 / 59,88 | 10,77 / 10,79 | 30,87 / 29,50 | 24 / 19 |
| Übersicht | 60,02 / 60,00 | 60,01 / 59,94 | 60,01 / 60,01 | 12,46 / 12,35 | 23,53 / 21,35 | 2 / 2 |
| Schwenk | 60,05 / 60,01 | 59,97 / 59,98 | 59,89 / 59,89 | 10,30 / 10,34 | 30,20 / 29,65 | 19 / 13 |
| Fahrt mit Feuer | 60,03 / 59,97 | 57,27 / 57,75 | 57,36 / 57,96 | 12,30 / 12,42 | 24,85 / 23,23 | 4 / 1 |
| Nahsicht, Zoom 2 | 60,04 / 60,01 | 59,88 / 59,97 | 59,90 / 59,86 | 11,08 / 10,40 | 31,70 / 29,81 | 19 / 23 |
| Späte Stellung | 53,49 / 52,72 | 47,93 / 46,85 | 49,64 / 48,70 | 16,27 / 16,96 | 42,06 / 36,23 | 57 / 78 |
| Energiesparen | 30,02 / 30,01 | 30,00 / 30,00 | 30,00 / 30,01 | 16,20 / 16,30 | 43,10 / 41,92 | 222 / 231 |
| Dauerlauf | 59,99 / 59,99 | 59,37 / 59,17 | 58,91 / 58,39 | 10,68 / 11,53 | 23,87 / 23,86 | 37 / 32 |

### Ziele und verbleibende Ruckler

Alle sechs Übersichten erfüllten beide Zeitziele bei voller Auflösung.
In Fleury, unter Beschuss, beim Schwenk und in der Nahsicht blieb die
Bildrate im Zielbereich. In jeder dieser Proben dauerten mehr als vier
Bildabstände mindestens 25 ms. Der GPU-Mittelwert in Fleury lag zwischen
8,41 und 10,12 ms. Die Fahrt mit Drehung und Beschuss blieb in allen
sechs Läufen unter 58,8 FPS.

Alle sechs späten Stellungen erreichten mindestens 40 FPS, alle sechs
Energiesparläufe 30 FPS innerhalb der Toleranz. Damit erfüllten
18 von 48 Kurzproben die [Grenzwerte](#messung-und-grenzwerte).
Der [40-FPS-Lauf](Landschaft/Verdun/40FPS.txt) ergab 40,01 FPS bei
denselben 32 Spielschritten in 320 Bildern.

Die längste Pause zwischen zwei fertigen Bildern im Standardtest betrug
101,66 ms beim ersten deutschen Schwenk in Bild 26. Der protokollierte
GPU-Wert dieses Bildes lag bei 3,89 ms. Die Ursache des langen Abstands
ist daraus nicht abzulesen. Von 17.280 Abständen in den 36 Standardläufen
waren 498 mindestens 25 ms lang (2,88 %). Beim Vorgänger
waren es 330 (1,91 %). Er bestand 23 der 48 Kurzproben.
Der erste Start des deutschen Schwenks brach vor dem Messfenster bei
der Prüfung des Infanteriesymbols ab. Der wiederholte Start bestand
die Prüfung. Sein langer Bildabstand ist in der Auswertung enthalten.

### Anpassung an die GPU-Last

Im [ersten Durchgang mit dem neuen Boden](Landschaft/Zwischenstand/Laeufe.csv)
ersetzte die Regelung nach einigen Sekunden die vorberechnete
Übersicht durch das vereinfachte 3D-Netz. Die GPU-Zeit stieg dabei von
rund 12 auf 16 ms. Die Bildrate sank im Mittel auf 56,83 bzw. 56,34 FPS.
Die Regelung lässt der ruhenden Ansicht jetzt mehr Zeit, solange
die beiden Beleuchtungsbilder gültig sind. Beim Drehen unter hoher Last
laufen die Schatten und die Modelle einzelner Erdschollen mit der
Entfernung aus. Die Bildrate der Fahrt stieg von 54,68 bzw. 54,74 FPS
auf 57,36 bzw. 57,96 FPS. Der Vorgänger erreichte unter denselben
Bedingungen 57,27 bzw. 57,75 FPS.

**Laden und Speicher.** Bei den 42 Starts ohne geladenen Spielstand
vergingen im Median 3.124 ms bis zum ersten Bild. Der Prozess belegte
dabei 1.138 MiB, am Ende 1.341 MiB. Beim Vorgänger waren es
3.137 ms, 1.129 und 1.334 MiB.
Die Vollbildreferenz aus #285 lag bei 2.894 ms, 1.209 und 1.417 MiB.
Die Messung beginnt in `Main._Ready` und schließt den Anwendungsstart
und den Wechsel ins Vollbild aus.

**Fahrt und native Kontrolle.** Das erste Frontbild der Fahrt dauerte
im Median 59,03 ms, beim Vorgänger 56,94 ms. Im Drehabschnitt
stieg die Bildrate von 52,28 auf 53,86 FPS. Beim Abstieg zur Nahsicht
sank der Median der jeweils längsten Abstände von 29,59 auf
23,65 ms. Mit fester voller Auflösung und allen Ferndetails
erreichte Fleury 52,30 bzw. 52,35 FPS, die Übersicht 60,01 bzw. 60,00 FPS
und die Fahrt 28,22 bzw. 28,32 FPS. Die adaptive Auflösung und die
Reduktion ferner Details helfen vor allem bei Bewegung.

**Dauerlauf.** Die französische Seite lag mit 58,91 FPS innerhalb der
Toleranz, die deutsche mit 58,39 FPS darunter. Von je 7.200 Bildabständen
dauerten 37 bzw. 32 mindestens 25 ms. Die jeweils zweite Fahrt war mit
55,16 bzw. 55,93 FPS die langsamste. Die letzte erreichte 59,43 bzw.
58,93 FPS. Über 15 Fahrten in 120 simulierten Sekunden war kein
anhaltender Einbruch zu erkennen. Am Ende belegte der Prozess 1.342
bzw. 1.345 MiB. Beim Vorgänger waren es 1.064 bzw. 917 MiB, jeweils
weniger als bei dessen erstem Bild. Die beiden Stichproben zum
residenten Speicher geben keinen Aufschluss über zwischenzeitliche
Freigaben oder Auslagerungen.

### Vergleichsdaten

- **Neues Gelände** mit [Einzelläufen](Landschaft/Verdun/Laeufe.csv),
  [Medianen](Landschaft/Verdun/Mediane.csv), [Fahrtabschnitten](Landschaft/Verdun/Abschnitte.csv),
  [Bildfolge](Landschaft/Verdun/Bilder.csv.gz) und den
  [Differenzen zu beiden Referenzen](Landschaft/Verdun/Differenzen.csv).
  Jede Differenz ist der neue Messwert abzüglich des angegebenen
  Vergleichswerts in derselben Einheit.
- **Vorgänger ohne Fenster** mit [56 Einzelläufen](Landschaft/Basis/Laeufe.csv),
  [Medianen](Landschaft/Basis/Mediane.csv), [Abschnitten](Landschaft/Basis/Abschnitte.csv),
  [Bildfolge](Landschaft/Basis/Bilder.csv.gz),
  [40-FPS-Probe](Landschaft/Basis/40FPS.txt) und
  [Vergleich zum Vollbild](Landschaft/Basis/Differenzen.csv).
  Ein Start der deutschen nativen Fleury-Kontrolle brach vor dem
  Messfenster bei der Prüfung des Infanteriesymbols ab. Der wiederholte
  Start bestand die Prüfung. Alle vollständigen Messungen blieben erhalten.
- **Zwischenstand vor der Lastanpassung** mit
  [Medianen](Landschaft/Zwischenstand/Mediane.csv),
  [Abschnitten](Landschaft/Zwischenstand/Abschnitte.csv),
  [Bildfolge](Landschaft/Zwischenstand/Bilder.csv.gz) und
  [Vergleich zum Vorgänger](Landschaft/Zwischenstand/Differenzen.csv).
- **Zwischenstand vor der Korrektur des Schriftwechsels** mit
  [Einzelläufen](Landschaft/VorSchriftwechsel/Laeufe.csv),
  [Medianen](Landschaft/VorSchriftwechsel/Mediane.csv),
  [Abschnitten](Landschaft/VorSchriftwechsel/Abschnitte.csv),
  [Bildfolge](Landschaft/VorSchriftwechsel/Bilder.csv.gz),
  [40-FPS-Probe](Landschaft/VorSchriftwechsel/40FPS.txt) und
  [Vergleich zum Vorgänger](Landschaft/VorSchriftwechsel/Differenzen.csv).
  In dieser Reihe erreichten 18 von 48 Kurzproben das Ziel. Die
  Bildrate betrug in der Übersicht
  zweimal 60,01 FPS und in der Fahrt 57,19 bzw. 57,64 FPS. Die Zeiten
  bleiben von der Messreihe des Endstands getrennt.
- **Frühe Vollbildprobe** vor der letzten Überarbeitung von Boden,
  Kartenrand und Lastregelung. Die
  [zehn Einzelläufe](Landschaft/Vollbild/Laeufe.csv) auf beiden Seiten
  bestanden ihre [Szenenziele](Landschaft/Vollbild/Mediane.csv). Die Fahrt lag bei 60,00 und 59,99 FPS.
  Diese [Abschnitte](Landschaft/Vollbild/Abschnitte.csv) und
  [Bildfolgen](Landschaft/Vollbild/Bilder.csv.gz) gehen nicht in die
  Mediane des Endstands ein.

## Messreihe wiederholen

Die [Testszene und die Grenzwerte](#messung-und-grenzwerte) bleiben
unverändert. Der signierte Export für den Bildschirm entsteht mit
`python3 build.py macos`. Die [Befehle aus #285](#verdun-reproduzieren)
gelten mit einem neuen Protokollordner und folgender Reihenfolge.
Ohne `--offscreen` verlangt das Skript zwei bestätigte Vollbildausgaben.

```sh
ordner=build/286/Wiederholung
app=build/Redoubt.app/Contents/MacOS/Redoubt
python3 Checks/verdun_frames.py --logs "$ordner" messen adaptiv --prepare \
    --scenes gesamt fahrt fleury schwenk feuer nah spaet spar
python3 Checks/verdun_frames.py --logs "$ordner" messen lang --rounds 1 --scenes lang
python3 Checks/verdun_frames.py --logs "$ordner" messen nativ --native --rounds 1 --scenes fleury gesamt fahrt
"$app" --fullscreen --max-fps 40 -- --benchmark --verdun --front --vergleich --spielrate --bildfolge \
    > "$ordner/fps40.log"
"$app" --fullscreen -- --anzeigetest
python3 Checks/verdun_frames.py --logs "$ordner" auswerten adaptiv lang nativ \
    --dest "$ordner/Auswertung" --reference docs/Kamerafahrt/Mediane.csv \
    --reference docs/Landschaft/Basis/Mediane.csv
```

Die separate [fensterlose Metal-Vorlage](#messung-wiederholen)
wird wie dort unter 1 und 3 beschrieben gebaut. Dafür die aktuelle App
kopieren und die Testvorlage einsetzen. Die Spielressourcen und die
.NET-Assembly der signierten Testkopie sind bytegleich mit dem regulären
Export. Beide enthalten bereits die Messfunktion.

```sh
ordner=build/286/Nachher
testapp=build/286/Test.app
python3 Checks/verdun_frames.py --logs "$ordner" messen adaptiv --prepare --app "$testapp" --offscreen \
    --scenes gesamt fahrt fleury schwenk feuer nah spaet spar
python3 Checks/verdun_frames.py --logs "$ordner" messen lang --rounds 1 --scenes lang --app "$testapp" --offscreen
python3 Checks/verdun_frames.py --logs "$ordner" messen nativ --native --rounds 1 --scenes fleury gesamt fahrt --app "$testapp" --offscreen
"$testapp/Contents/MacOS/Redoubt" --headless --rendering-method forward_plus --rendering-driver metal \
    --windowed --resolution 3456x2168 --max-fps 40 -- --benchmark --verdun --front --vergleich --spielrate --bildfolge \
    > "$ordner/fps40.log"
python3 Checks/verdun_frames.py --logs "$ordner" auswerten adaptiv lang nativ --offscreen \
    --dest build/286/Auswertung --reference docs/Kamerafahrt/Mediane.csv \
    --reference docs/Landschaft/Basis/Mediane.csv
```

Nach einem abgebrochenen Start das unvollständige Protokoll separat
aufbewahren. Bei unveränderter App und gleichen Startbedingungen prüft
`--resume` die vorhandenen Protokolle und überspringt vollständige Läufe.
Für eine andere App ein neues Verzeichnis verwenden.

Die [Auswertung](../Checks/verdun_frames.py) prüft die Kennzeichnung des
Ausgabemodus, die Auflösung, die Szenendaten und bei vorliegenden
Bildfolgen auch den gesamten Vorlauf. Für jedes Bild müssen Spielschritt,
Zoom, Winkel, Figurenstufe und Anzahl sichtbarer Explosionen mit der
Referenz übereinstimmen. Die Bildzeiten und der tatsächlich gewählte
3D-Faktor dürfen sich unterscheiden. Die
[Regressionstests](../Checks/test_verdun_frames.py) für falsche Ausgabemodi,
vertauschte Bilder, verkürzte Folgen und die native Kontrolle laufen mit
`python3 -B -m unittest Checks.test_verdun_frames`.

# Kamerafahrt und Bildqualität

Für #285 dient Serre als
Bildreferenz. Alle Zeitziele beziehen sich auf Verdun im lokalen signierten
arm64-Export auf dem MacBook Pro mit M2 Pro, 19 GPU-Kernen und 16 GB
gemeinsamem Speicher. Godot 4.8 .NET zeichnet mit Forward+ und Metal im
Vollbild mit 3.456 × 2.168 Pixeln, normaler Bedienoberfläche und Ton.

## Ergebnisse auf dem M2 Pro

**Alle 48 Einzelläufe des Endstands erreichten ihr Szenenziel.**
Der Ausgangsstand erreichte es in 21 von 48 Läufen. Die Tabelle zeigt
den Median von jeweils drei Läufen. Innerhalb der Zellen steht zuerst
Frankreich, dann Deutschland.

| Verdun | FPS vorher | FPS nachher | GPU nachher in ms | P99 nachher in ms | Abstände ≥ 25 ms nachher |
| --- | ---: | ---: | ---: | ---: | ---: |
| Fleury, Zoom 10 | 59,81 / 59,60 | 60,03 / 60,01 | 9,36 / 8,63 | 22,01 / 21,83 | 2 / 2 |
| Beide Batterien | 58,52 / 58,26 | 60,04 / 60,04 | 9,58 / 9,83 | 21,89 / 21,61 | 2 / 2 |
| Übersicht | 60,01 / 60,03 | 60,02 / 60,00 | 11,10 / 11,09 | 21,90 / 21,11 | 1 / 1 |
| Schwenk | 59,34 / 58,90 | 60,05 / 60,01 | 9,40 / 9,90 | 20,60 / 20,34 | 1 / 1 |
| Fahrt mit Drehung und Feuer | 37,07 / 36,76 | 60,03 / 59,97 | 11,69 / 11,91 | 22,41 / 20,67 | 3 / 3 |
| Nahsicht 2 | 45,98 / 59,99 | 60,04 / 60,01 | 11,65 / 9,98 | 21,44 / 21,76 | 2 / 3 |
| Späte Stellung, Ziel ≥ 40 FPS | 30,15 / 29,43 | 53,49 / 52,72 | 15,95 / 16,59 | 35,13 / 25,91 | 13 / 15 |
| Energiesparen, Ziel 30 FPS | 30,01 / 30,01 | 30,02 / 30,01 | 15,01 / 14,96 | 38,27 / 38,16 | 239 / 239 |

Bei der Fahrt sank die Zahl der Abstände ab 25 ms von 233 bzw. 240
auf jeweils drei pro 480 Bilder. Über alle 36 Standardläufe lagen
die Bildraten zwischen 59,93 und 60,06 FPS. Der längste einzelne
Bildabstand betrug 40,76 ms. Einzelne Ruckler bleiben also möglich.
Bei Fleury sank die GPU-Zeit von 15,41 bzw. 15,49 ms auf unter
10 ms. Die ruhende Übersicht und der 30-FPS-Modus erreichten
ihre Ziele mit dem nativen Faktor 1. Beim 30-FPS-Limit dauert ein
reguläres Bild bereits 33,33 ms.

**Erster Aufruf und Übergänge.** Bei der Rundfahrt vergingen vom Beginn
des Vorlaufs bis zum ersten Frontbild im Median der sechs Läufe 44,70 ms
gegenüber 54,28 ms zuvor. Während der Drehung in der Übersicht stieg die
Bildrate von 25,69 auf 60,00 FPS. Beim Abstieg zur Nahsicht sank der
Median des jeweils längsten Bildabstands von 91,50 auf 31,95 ms. Die
verbleibenden Spitzen sind in den Rohdaten enthalten.

**Aufbau und Speicher.** Bei den 42 Starts ohne geladenen Spielstand
stieg die Zeit bis zum ersten Bild im Median von 2.812 auf 2.894 ms,
der Speicher von 1.176 auf 1.209 MiB. Am Ende dieser Läufe waren es
1.367 bzw. 1.417 MiB. Der Vergleich enthält sowohl die Vorarbeit für
Figuren, Geschütze und Effekte als auch das zweite Geländenetz.
Bei der Fahrt sank die CPU-Zeit im Median beider Seiten von 9,00 auf
7,55 ms je Bild. Bei Fleury stieg sie von 6,49 auf 7,06 ms.

**Kontrollen.** Im selben Export mit fest eingestellter nativer
Auflösung und vollen Ferndetails (`nativ`, ein Lauf je Seite) kostete
Fleury 15,39 bzw. 15,47 ms GPU-Zeit. Die Übersicht blieb bei rund
60 FPS. Die Fahrt fiel auf 36,94 bzw. 36,71 FPS. Für das Ergebnis
bei Bewegung sind die angepassten Ferndetails und die niedrigere
interne Auflösung also entscheidend. Im zusätzlichen
[40-FPS-Lauf](Kamerafahrt/40FPS.txt) mit `--max-fps 40` erreichte
Fleury auf französischer Seite 40,03 FPS und dieselben 32 Schritte
in 320 Bildern.

**Dauerlauf.** Die Kamera wiederholte die Fahrt je Seite 15-mal in
derselben laufenden Partie, insgesamt 120 Sekunden und 480 Spielschritte.
Beide Läufe erreichten 59,99 FPS. Von jeweils 7.200 Bildabständen
dauerten 22 bzw. 24 mindestens 25 ms. Der P99 lag bei 19,82 bzw.
21,31 ms. Die erste Fahrt erreichte auf beiden Seiten 60,03 FPS,
die letzte jeweils rund 60,00 FPS. In diesem Zeitraum war kein
anhaltender Einbruch zu erkennen. Einzelne Abschnitte überschritten
die Grenze für eine isolierte Kurzprobe. Im zwölften Durchlauf waren
es fünf bzw. sechs längere Abstände, im vierzehnten auf deutscher
Seite noch einmal fünf. Die Gefechtslage ändert sich während der Fahrt.
Die Messung erfasst weder die Chiptemperatur noch längere Spielsitzungen.

## Messung und Grenzwerte

Der Ausgangsstand (`3f2a94376067`)
ergänzt den Renderer von `dae20ed` um die Messinstrumente. Er läuft
mit nativer 3D-Auflösung. Die [Einzelläufe](Kamerafahrt/Laeufe.csv)
enthalten auch die Zielverfehlungen. Die [Mediane](Kamerafahrt/Mediane.csv)
gelten je Szene, Stand und Seite. `Blue` spielt in Verdun Frankreich,
in Serre Großbritannien. `Gold` spielt jeweils Deutschland.

Die drei Läufe je Seite und Szene stehen unter `vorher` und
`adaptiv` (`b6083a75df0b`).
In jeder Runde wechseln sich die Seiten ab. Der `zwischenstand`
zeigt einen zusätzlichen Durchgang vor der Korrektur der Lastregelung
in der ruhenden Übersicht. Dort kostete der Wechsel von den vorberechneten
Beleuchtungsbildern zum vereinfachten 3D-Gelände selbst bei zwei Dritteln
der Auflösung 13,10 bzw. 13,04 ms. Die beiden einmaligen Aufnahmen gehen
jetzt nur in die Zeitmessung ein. Für die Regelung beginnt beim ersten
zusammengesetzten Bild ein neues Messfenster.

- `StartMs` misst den Aufbau von `Main._Ready` bis zum ersten gezeichneten
  Bild. `StartMiB` und `rssMiB` messen den residenten Prozessspeicher
  dort und am Ende. Die Zeit für den Menüstart und den macOS-Wechsel ins
  Vollbild liegt vor diesem Messpunkt.
- [Abschnitte](Kamerafahrt/Abschnitte.csv) zeigen das erste Frontbild,
  den gesamten Vorlauf von 55 Bildern und die einzelnen Fahrtabschnitte.
  Die [komprimierte Bildfolge](Kamerafahrt/Bilder.csv.gz) enthält die
  Rohdaten. Bild −54 bis 0 gehört zum Vorlauf. Ab Bild 1 zählen sämtliche
  Abstände zwischen zwei `FramePostDraw`-Signalen, auch beim Umschalten.
  Das misst die Fertigstellung in Godot. Die physische Ausgabe des
  Displays wird dabei nicht separat abgegriffen.
- Alle Zeiten sind Millisekunden. `cpu` ist die Prozesszeit je Bild.
  `renderCpu` und `gpu` addieren die Godot-Messwerte für Fenster und
  aktiven Spielfeldausschnitt. GPU-Messwerte können verzögert eintreffen.
  Die Bildfolge enthält die Renderer-CPU, die interne 3D-Breite und
  -Höhe sowie den Breitenfaktor. Die Figurenstufen 0, 1, 2 stehen für
  Fernansicht, Standard und Nahsicht.
- Bei 60 FPS gelten 58,8 bis 61,2 FPS und höchstens vier Abstände ab
  25 ms unter 480 Bildern. Fleury bei Zoom 10 verlangt außerdem weniger
  als 13 ms GPU-Zeit im Mittel. Die normale Nahsicht bleibt eine
  Standardszene. Die späte Stellung hat ein eigenes Ziel von mindestens
  40 FPS. Bei 30 FPS zählen 240 Bilder. Jede Kurzprobe umfasst 32
  Spielschritte in acht simulierten Sekunden.

## Verdun reproduzieren

Die normalen Läufe starten mit 48 Bodentrupps und Startwert 23061916.
Zug 3 beider Seiten erhält den Auftrag, Fleury einzunehmen. Nach 18
Schritten feuern für `feuer` und `fahrt` beide Batterien auf das Ziel.
Der Schwenk bei Zoom 10 durchläuft zweimal zwei Felder nach links und
rechts. Die [Rundfahrt](../Game/FrontTrace.cs) startet bei Zoom 10,
erreicht nach 1,75 s die Übersicht und dreht um 0,52 Radiant. Nach
einer halben Sekunde Halt fährt die Kamera bei 3,25 s wieder an, dreht
zurück und erreicht bei 5,75 s Zoom 2. Von 6,25 bis 8 s kehrt sie zum
Ausgangspunkt zurück.

Die [Extremprobe](../Checks/VerdunLoad.cs) verwendet je Seite die
gespeicherte Stellung nach 120 Spielminuten mit Startwert 1916,
hoher Intensität und 1.253 Trichtern. Für das Gebiet um die dichteste
sichtbare eigene Gruppe sind 16 zusätzliche Einschläge im Abstand
von zwei Schritten geplant. Das Messfenster von Schritt 28.803 bis
28.835 umfasst die ersten 15. Der letzte folgt bei 28.836. Die
gleichzeitig sichtbaren Explosionen schließen auch den regulären
Beschuss ein. Im französischen Lauf liegt das
Zentrum bei (63,30), im deutschen bei (103,52). Zoom 2 und die Stellung
bleiben für alle Wiederholungen gleich. Die beiden Dateien
`Verdun-Test/Front-*.save` liegen getrennt von den Speicherplätzen.

```sh
python3 build.py checks
python3 build.py macos
app="$PWD/build/Redoubt.app/Contents/MacOS/Redoubt"
"$app" --fullscreen --max-fps 60 -- --benchmark --verdun --front --vergleich --spielrate --rundfahrt --verdun-feuer --bildfolge
python3 Checks/verdun_frames.py messen adaptiv --prepare
python3 Checks/verdun_frames.py messen lang --rounds 1 --scenes lang
python3 Checks/verdun_frames.py messen nativ --native --rounds 1 --scenes fleury gesamt fahrt
python3 Checks/verdun_frames.py auswerten adaptiv lang nativ --dest build/285/Auswertung
```

Das [Skript](../Checks/verdun_frames.py) wechselt zwischen den Seiten
und startet jede Einzelmessung in einem neuen Prozess. Mit
`--app build/285/Referenz.app` lässt sich ein zweiter Export als
`vorher` messen. `--native` übergibt `--nativ-3d` für die Kontrolle mit
voller Auflösung und allen Ferndetails. `--rounds 1` beschränkt den
Aufruf auf den ersten Durchgang.
Für weitere Versuche ein frisches Verzeichnis mit `--logs` vor dem
Unterbefehl angeben. Die Auswertung vergleicht Startwert, Spielschritte,
Zoom, Winkel, Detailstufen und sichtbare Explosionen bildweise.

Für #286 bis #289 dieselben Szenen und beide Seiten messen. Bei
`auswerten` zusätzlich `--reference docs/Kamerafahrt/Mediane.csv` und
`--reference <Mediane.csv des unmittelbaren Vorgängers>` angeben.
`Differenzen.csv` zeigt die Abweichung des neuen Stands zu jeder Referenz
in den ursprünglichen Einheiten.

## Serre reproduzieren

| Seite | Zoom | Volle Auflösung | Adaptive Untergrenze | RGB-Abstand bei ⅔ | Gegenprobe bei ½ |
| --- | --- | --- | --- | ---: | ---: |
| Britisch | 2 | [Nativ](Kamerafahrt/Blue-2-nativ.jpg) | [Adaptiv](Kamerafahrt/Blue-2-adaptiv.jpg) | 2,646 | 3,157 |
| Britisch | 10 | [Nativ](Kamerafahrt/Blue-10-nativ.jpg) | [Adaptiv](Kamerafahrt/Blue-10-adaptiv.jpg) | 2,893 | 3,725 |
| Britisch | Übersicht | [Nativ](Kamerafahrt/Blue-Karte-nativ.jpg) | [Adaptiv](Kamerafahrt/Blue-Karte-adaptiv.jpg) | 0,804 | 0,931 |
| Deutsch | 2 | [Nativ](Kamerafahrt/Gold-2-nativ.jpg) | [Adaptiv](Kamerafahrt/Gold-2-adaptiv.jpg) | 2,530 | 2,998 |
| Deutsch | 10 | [Nativ](Kamerafahrt/Gold-10-nativ.jpg) | [Adaptiv](Kamerafahrt/Gold-10-adaptiv.jpg) | 2,854 | 3,663 |
| Deutsch | Übersicht | [Nativ](Kamerafahrt/Gold-Karte-nativ.jpg) | [Adaptiv](Kamerafahrt/Gold-Karte-adaptiv.jpg) | 0,779 | 0,915 |

Die [Prüfung](../Game/QualityCheck.cs) vergleicht vor der JPEG-Kompression
alle fünf Pixel pro Achse den mittleren absoluten Abstand je Farbkanal
auf einer Skala von 0 bis 255. Bei halber Auflösung verschwimmen
Helmränder, Tornisterriemen und die Fugen der Grabenbretter deutlicher.
Zwei Drittel bleiben erkennbar weicher als die native Ausgabe, erhalten
aber diese Konturen. Die Obergrenze ist 1, die Untergrenze ⅔.
Alle 35.292 geprüften Punkte der unteren Bedienleiste waren pro Vergleich
identisch. Die Zielmarken bleiben auf der Fensterfläche. Die direkt auf
dem Gelände liegenden Truppringe gehören zur 3D-Szene.

Das [Prüfprotokoll](Kamerafahrt/Qualitaet.txt) trennt die fensterlosen
Bildtests mit Metal vom echten F11-Wechsel. Auf beiden Seiten aller sieben
Schauplätze einschließlich der Verbindungs- und Muldenvarianten von Serre
bestanden 18 Durchgänge. Sie prüfen bis zu 48 sichtbare Feldmitten pro
Ansicht auf höchstens einen Ausgabepixel Versatz und die Rückzuordnung
beim Anklicken. Die Modellliste darf nur eigene Trupps und bekannte
Kontakte enthalten. Auch Schwenk, Wetterwechsel, Drehung, Pause und
ein Fensterfaktor von 0,75 zusammen mit dem Ausschnitt sind abgedeckt.
Im Fenster und Vollbild blieb die Pause beim Umschalten erhalten.
Nach dem Fortsetzen ergab eine Spielsekunde wieder vier Schritte.

Bei `./pruefen.sh` waren alle 406 Zeilen des Spielkernprotokolls
bytegleich zum Ausgangsstand. Spielstand-, Netzwerk-, Verdun-Datei- und
Kartenprüfung sowie die Exporttests `--pakettest`, `--gefechtstest`,
`--walzentest` und `--hangtest` liefen lokal ohne Fehler durch.

Für die Bildprüfung die [fensterlose Metal-Vorlage](#messung-wiederholen)
als `SPIEL` einsetzen. Diese Aufnahmen liefern keine Vollbildmesswerte.
Die Zeit steht bei der Aufnahme still. Das Prüfprogramm hält die adaptive
Regelung am unteren Schaltpunkt fest. So lässt sich dieselbe Stellung auch
bei wechselnder Last exakt vergleichen.

```sh
bilder="$HOME/Library/Containers/org.redoubt.game/Data/Pruefungen/Fahrt285"
mkdir -p "$bilder"
serre_bildvergleich() {
    "$SPIEL" --headless --rendering-method forward_plus --rendering-driver metal \
        --windowed --resolution 3456x2168 --max-fps 60 -- --benchmark --serre \
        --front --vergleich --qualitaetstest --aufnahme="$bilder" "$@"
}
serre_bildvergleich
serre_bildvergleich --deutsch
"$SPIEL" --headless --rendering-method forward_plus --rendering-driver metal \
    --windowed --resolution 3456x2168 -- --landkarten --alle-orte --ebenen --qualitaetstest
"$app" --fullscreen -- --anzeigetest
```

# macOS-Export für Apple Silicon · 24. Dezember 2026

Seit der Umstellung auf arm64 enthält die App eine .NET-Laufzeit.
[`verify_mac`](../build.py) lehnte den bisherigen Universal-Export ab.
Beim neuen Export auf dem M2 Pro meldete `lipo -archs` für die ausführbare
Datei und alle 15 dynamischen Bibliotheken jeweils nur `arm64`. Auch die
Architekturliste in `Info.plist` enthält ausschließlich `arm64`.

Bei unverändertem Spielkern sank der Platzbedarf der App auf dem Mac
von 560 auf 345 MiB (`du -sk`, gerundet). Das ZIP umfasste 213.015.270
Bytes. Signatur und Rechte stimmten vor und nach dem Verpacken.
Die entpackte App bestand den Pakettest mit .NET 10.0.16.
Frühere Angaben zu Universal-Exporten beziehen sich auf die damals
geprüften Versionen.

# Verdun in der Gesamtansicht

## Volle Auflösung auf dem Mac

Am 24. Dezember 2026 lief der signierte macOS-Export auf einem Apple M2 Pro
in 3456 × 2168 mit Forward+ und Metal. Beide Seiten schickten ihren dritten
Zug nach Fleury. Zu Beginn standen 48 Bodentrupps auf der Karte. Beim
Trommelfeuer schossen zusätzlich beide Batterien auf das Dorf. Der Test
verwendet die normale Spielaktualisierung mit einem festen Zeitschritt
von 1/60 s. Nach 55 Bildern Vorlauf misst er die tatsächliche Zeit für
480 Bilder und 32 Simulationsschritte von Tick 21 bis 53.

Die [Einzelwerte](Verdun-Uebersicht.csv) enthalten den Vergleich mit
`ea394c9`. GPU ist die mittlere Renderzeit von Spielfeld und Fenster.
P95 und P99 geben die Bildabstände an, die 95 und 99 Prozent der Bilder
einhalten. Die letzte Spalte zählt Abstände über 25 ms.

| Stand und Blickrichtung | Bilder/s | GPU ms | Median ms | P95 ms | P99 ms | Über 25 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Vorher, Frankreich | 26,44 | 37,53 | 37,82 | 38,45 | 38,94 | nicht erfasst |
| Frankreich | 60,03 | 10,98 | 16,67 | 19,65 | 21,75 | 2 |
| Deutschland | 60,03 | 11,14 | 16,66 | 18,59 | 20,72 | 3 |
| Frankreich unter Trommelfeuer | 60,01 | 11,25 | 16,64 | 19,96 | 21,13 | 0 |
| Deutschland unter Trommelfeuer | 60,02 | 11,53 | 16,67 | 18,43 | 19,79 | 1 |

Bei identischer französischer Ausgangslage sank die mittlere GPU-Zeit
um 71 Prozent. In den vier neuen Läufen überschritten sechs von 1.920 Bildern
die Marke von 25 ms. Der längste Abstand betrug 36,07 ms. Das Ziel von
60 Bildern pro Sekunde wurde im Mittel erreicht. Einzelne Bilder
überschreiten weiterhin das Zeitbudget von 16,67 ms.

Der Zeitgewinn gilt für die ruhende Kamera. Die ersten fünf Bilder nach
einem Wechsel der Projektion umfassen das Einrichten der beiden
Lichtzustände und liegen außerhalb der Messung. Bei einer Drehung oder
beim Zoomen zeichnet die Kamera die Landschaft wieder vollständig.
Die Bildrate bleibt konfigurierbar. Für den Vergleich ist das Limit auf
60 Bilder pro Sekunde gesetzt.

## Ruhende Karte bei 1280 × 800

Die getrennte [Kartenprüfung](Landkarten.md#bildzeiten) verwendet
48 Bilder bei Tick 0 pro Seite. Die Bildzeit der Verdun-Gesamtansicht
sank im Median beider Seiten von 23,43 auf 8,56 ms. Aus französischer
Sicht waren es 8,52 ms mit P95 9,35 ms, aus deutscher Sicht 8,60 ms
mit P95 9,71 ms. Dieser Vergleich enthält keine Simulationsschritte.

## Bildvergleich und Spielregeln

Der [Feldtest](../Game/FieldViewportCheck.cs) hält die Simulation an und
vergleicht den sichtbaren Kartenausschnitt mit der kompletten 3D-Ausgabe
des Fensters. Bei 3456 × 2168 beträgt die mittlere absolute Abweichung
je Farbkanal 0,43 von 255 Stufen, mit eingeklappter Leiste 0,53.
Nach einer Drehung und einem Sprung der Wolkenzeit um 113 Sekunden
liegt sie bei 0,41. Ein unverändertes Bild hätte hier 1,45 ergeben.
Die Zwischenwerte der Beleuchtung und der Reflexe können sich geringfügig
unterscheiden. Pixelzahl, Geländedichte, Texturen, Modelle, Schatten,
Umgebungsverdeckung und Kantenglättung bleiben erhalten.

Die Höhen für Sicht und Bewegung stimmen auf allen Feldern von Verdun
und der Mulde in Serre mit der direkten Berechnung überein. Das Protokoll
von `--mit-spielen` ist mit der vorherigen Fassung bytegleich. Bei einem
Treffer aktualisiert der Renderer die betroffenen Bodenpunkte sowie die
benachbarten Normalen. Der macOS-Export übersetzt Spiel und Kern mit
ReadyToRun vor, um Spitzen im ersten Gefecht zu verringern.

## Vergleich in Verdun wiederholen

```sh
app="$PWD/build/Redoubt.app/Contents/MacOS/Redoubt"
"$app" --fullscreen --max-fps 60 -- --benchmark --verdun --front --vergleich --uebersicht --spielrate --feldtest
"$app" --fullscreen --max-fps 60 -- --benchmark --verdun --front --vergleich --uebersicht --spielrate --deutsch
```

Ergänze für das Trommelfeuer jeweils `--verdun-feuer`. Der Feldtest läuft
erst nach dem Zeitvergleich. Die fensterlosen Durchsatzmessungen in der
CSV verwenden die [Metal-Testvorlage](Landkarten.md#prüfungen-wiederholen)
ohne Bildlimit. Sie messen eine andere Art der Bildausgabe. Vergleiche
nur Zeilen mit gleicher Auflösung, Kameragröße und Ausgabeart.

# Bild und Ton · sechs Ausbauschritte

Für jeden Schritt gilt dieselbe Obergrenze von zehn Prozent mehr CPU-Zeit
und zehn Prozent mehr GPU-Zeit gegenüber `2431c74`. Alle Schritte bauen
aufeinander auf. Die erste Tabelle nennt die größte relative Änderung des
Medians unter vier Verdun-Szenen. Bei einem negativen Wert sank die Zeit
in allen vier Szenen. Einzelne Läufe können deutlich abweichen.

| Schritt | Stand | CPU je Bild | GPU je Bild | CPU je Sekunde | GPU je Sekunde |
| ---: | --- | ---: | ---: | ---: | ---: |
| 1 | Frontgeräusche, Waffen, Musik | +1,38 % | +1,34 % | +1,44 % | +1,46 % |
| 2 | Boden, Einschläge, Schritte und Trichterränder | +5,73 % | −0,16 % | +5,71 % | +0,10 % |
| 3 | Licht und Dunst | +5,54 % | +1,27 % | +5,53 % | +1,29 % |
| 4 | Sprachaufnahmen | +7,07 % | +0,97 % | +7,06 % | +1,01 % |
| 5 | Ausrüstung, Gebäude und Ruinen | +5,52 % | +0,08 % | +5,51 % | +0,19 % |
| 6 | Wind, Markierungen, Mündungsfeuer und Fluggeräusche | +6,41 % | +0,12 % | +6,40 % | +0,27 % |

## Endstand je Szene

CPU und GPU in Millisekunden pro Bild, die beiden folgenden Spalten als
relative Änderung der Zeit je Sekunde. Die Bildrate bezieht sich auf den
Endstand.

| Szene | CPU vorher → nachher | GPU vorher → nachher | CPU je Sekunde | GPU je Sekunde | Bilder/s |
| --- | ---: | ---: | ---: | ---: | ---: |
| Spielzoom 10 | 12,050 → 12,055 | 14,356 → 14,374 | −0,04 % | +0,13 % | 30,018 |
| Beide Batterien auf Fleury | 11,673 → 12,422 | 15,412 → 15,392 | +6,40 % | −0,11 % | 30,018 |
| Nahsicht 2 | 9,867 → 9,991 | 19,060 → 19,012 | +1,31 % | −0,26 % | 30,013 |
| Übersicht | 9,075 → 6,167 | 34,624 → 34,280 | −31,78 % | +0,27 % | 28,903 |

**Zusatzvergleich in Serre.** Beim Spielzoom 10 standen 36 Trupps am
Abschnitt B. Die Messung lief mit `--serre` anstelle von `--verdun`
zwischen Schritt 3 und 35. Nach drei Starts je App lag die CPU-Zeit pro
Sekunde bei +9,17 %. Bei insgesamt sieben Starts je App mit wechselnder
Reihenfolge stieg die CPU-Zeit von 10,029 auf 10,837 ms pro Bild (+8,06 %),
die GPU-Zeit von 14,718 auf 14,760 ms (+0,29 %). Pro Sekunde ergab das
+8,06 % CPU und +0,34 % GPU. Dieser zusätzliche Vergleich betrifft nur
Original und Endstand.

## Aufbau und Auswertung

Die 118 Läufe verteilen sich auf die Original-App (Schritt 0) und
die Stände `1848e05`, `d8de2ee`, `69189dc`, `7436798`, `6a9e503` und
`22459ac` in dieser Reihenfolge.

Auf dem Apple M2 Pro lief die signierte macOS-App mit Godot 4.8 .NET,
Forward+, Metal, FXAA, 3D-Faktor 1 und aktiver Tonausgabe bei 3456 × 2168
Pixeln im Vollbild. In Verdun greifen beide Seiten mit zusammen
48 Trupps an. Der Bildausschnitt bleibt fest auf Fleury.
Ein Lauf umfasst nach 55 Bildern Vorlauf 240 Bilder und 32 Schritte bei
Spielgeschwindigkeit (Schritt 21 bis 53). Die reguläre Obergrenze liegt
hier bei 30 Bildern pro Sekunde. In der Übersicht erreicht schon das
Original diesen Wert nicht durchgehend.

```sh
app=build/Redoubt.app/Contents/MacOS/Redoubt
"$app" --fullscreen --max-fps 30 -- --benchmark --front --vergleich --spielrate --verdun
python3 docs/atmosphaere.py
```

Der Aufruf ohne Zusatz misst den Spielzoom. Für die drei weiteren Szenen
jeweils einzeln `--verdun-feuer`, `--nahsicht` oder `--uebersicht`
anhängen. Der Vergleich benutzt den Mittelwert pro Lauf aus
`FRONTDATEN`. CPU erfasst die Prozesszeit aller Threads der App,
GPU die Renderzeiten von Spielfenster und 3D-Ausschnitt zusammen.
Für die Zeit pro Sekunde wird jeder Lauf zuerst mit seiner gemessenen
Bildrate multipliziert. Dann wird für jede Szene, jeden Stand und jede
Messgröße der Median bestimmt. Eine Überschreitung in einer Szene
reicht für das Scheitern. Die [Auswertung](atmosphaere.py) prüft
die [Einzelwerte](Atmosphaere-Metal.csv) unabhängig voneinander.
Die Ergebnisse gelten für die geprüften Abläufe auf diesem Rechner.
Spitzenlasten, die Gesamtauslastung des Mac und andere Spielsituationen
können abweichen.

Jede Szene wurde mindestens dreimal gestartet. Bei stark schwankenden
CPU-Zeiten kamen weitere Durchgänge hinzu. In der Nahsicht von Schritt 1
und der Übersicht des ersten Entwurfs von Schritt 2 wechselte die
Startreihenfolge mit der Original-App. In der Nahsicht von Schritt 5 lag
der erste CPU-Median pro Sekunde bei +9,74 %. Mit sieben Läufen wie beim
Original ergaben sich +2,68 %. Beim Endstand mit Artillerie lag ein einzelner CPU-Lauf pro Bild
11,00 % über der Referenz. Der Median nach drei Läufen und der nach
sieben betrugen jeweils +6,41 %. Alle gültigen Läufe des jeweiligen Stands
zählen, einschließlich der Einzelwerte über zehn Prozent.

Die [verworfenen Messreihen](Atmosphaere-Verworfen.csv) halten zwei
Zwischenstände von Schritt 2 fest. In der Übersicht stieg die CPU-Zeit
pro Bild bei 2a um 15,59 %, bei 2b um 20,97 %. Die reduzierte Häufigkeit
kleiner Körperbewegungen aus 2b wurde wieder entfernt. Der übernommene
Stand übergibt die Materialfarbe über die vorhandenen Rauchdaten und
fasst die unveränderten Trichterränder in der Übersicht zusammen.
Der Test vergleicht Modelle und Transformationen in beiden Richtungen.

## Funktion und Sichtprüfung

- `./pruefen.sh` mit Übungsspielen, `--walzentest`, `--pakettest` und
  die Signaturprüfung für beide macOS-Architekturen bestanden.
  Bei einem Pakettest meldete die Godot-Brücke einmal
  `Handle is not initialized`. Zwei Wiederholungen mit derselben App
  liefen fehlerfrei. Die Ursache bleibt offen.
- `--sommetest` prüfte Richtungswechsel, Entfernung, stumme Spuren,
  Überblendungen, Vorbeiflug und Sprechpausen. Der Pakettest prüfte
  Gelände, Sprachzuordnung und Lizenzen. Die zusätzlichen Stimmen
  stammen ausschließlich aus [frei lizenzierten oder gemeinfreien
  Aufnahmen](../Game/Tonquellen.txt).
- `--abnahme --klein`, `--benchmark --effekte` für Beaumont-Hamel und
  Pozières sowie `--benchmark --waffen` prüften unter anderem
  Auswahl, Warnungen, Sichtschutz, Mündungsfeuer und Einschläge.
  Im Belastungstest mit acht Geschütz- und MG-Besatzungen und 32
  Infanterietrupps liefen Zoom 5 und 10 mit je 30 Bildern pro Sekunde.
- In Pozières zeigte auch die Referenz bei `--benchmark --graeben
  --pozieres --graben-c` einen Sprung der Fußhaltung von der Übersicht
  zu Zoom 9. Die Bodenkorrektur an den Sohlen gilt jetzt in jeder
  Entfernung. Der unveränderte Test bestand mit 2, 5, 9, 10, 16 und
  25 sowie in den Detailansichten.
- Die zusätzliche Rekrutierungsprobe mit `--front --pozieres` kam
  bereits beim Original nur auf 42 der erwarteten 46 Trupps.
  Sie lieferte keinen vergleichbaren Messwert. Die Bildprüfung nutzte
  daneben die laufenden Gefechte in Serre und Verdun sowie die Vorschau
  `--wintertest --vorschau` am Uschok-Pass.

# Verdun · Abschluss

## Schauplatz und Spielarten

Abgleich für #236 und #249–252 auf dem Apple M2 Pro, Godot 4.8 .NET,
Forward+ und Metal. Die sieben Ziele A–G entsprechen der Reihenfolge
und den Koordinaten im [Dossier](Verdun-1916.md). Die vier vorderen
Stellungen und Souville beginnen französisch, Douaumont und Vaux deutsch.
Die Einweisung setzt am 23. Juni 1916 um 7 Uhr ein. Das Spiel fasst
unterschiedliche Verbände zu vier Zügen und einer Batterie je Seite
zusammen. Die Zuordnung des 407e RI und der Jäger sowie des Alpenkorps
und der 103. Division folgt den Abschnitten im Dossier. Der einheitliche
Beginn, die Größe der Werke und die 900 Ersatztrupps sind Vereinfachungen
für einen lesbaren, offenen Spielverlauf. Die Ersatzfolge rekonstruiert
keine historische Truppenliste.

Die eigenen Blender-Modelle, die beiden Seitenbilder und das Kartenfoto
verwenden keine fremden Karten oder Fotografien als Textur. Die Quellen
im Dossier dienen der Orts- und Formbestimmung. Der Metal-Test
`CheckForts` wechselt an allen fünf Werken durch beide Besitzer und
herrenlose Stellungen, alle Schadensstufen und drei Detailstufen. Er
prüft die Modelle und die gemeinsame Flagge der jeweiligen Seite.
Ruinen tragen keine Flagge. Die Tests im Spielkern prüfen Besetzung,
Weg, Schutz, Lieferung und Rückeroberung.

## Dauer und Gegenangriff

Vor den Läufen festgelegt waren frühe Entscheidungen vor Minute 60
und Stillstand ab 15 Minuten ohne Besitzwechsel, Verlust oder
Reserveverbrauch. Typisch ist eine beendete Partie ab Minute 60 mit
mindestens sieben Besitzwechseln ohne Stillstand. Nur der Test bricht
nach 210 Minuten ab. Die [Einzelwerte](Verdun-251.csv) enthalten acht
beendete, typische Partien, keine frühe und keine festgefahrene.
Die Spielzeit ergibt sich aus den Simulationsschritten zu 250 ms.
Pausen und Ladevorgänge gab es in dieser Messreihe keine.

| Startwerte | Partien | Kürzeste / Median / längste in Minuten | Siege FR / DE |
| --- | ---: | --- | ---: |
| Abstimmung 1916 und 23061916 | 4 | 153,75 / 154,61 / 156,48 | 3 / 1 |
| Gegenprobe 251 bis 254 | 4 | 153,05 / 154,57 / 158,39 | 2 / 2 |
| Alle und typische | 8 | 153,05 / 154,61 / 158,39 | 5 / 3 |

`Blue` führt Frankreich, `Gold` das Deutsche Reich. Der Prüflauf steuert
die angegebene Seite über den Planer auf der Stufe `orders`. Der reguläre
Gegner spielt auf Normal. Die Stufen ändern die Abstände der Entscheidungen.
`outcome` bezieht sich auf die geführte Seite. Die Zahlen zu Verlusten,
Reserveverbrauch und Ausfällen des aktiven Munitionswegs sind für beide
Seiten getrennt. Zeitangaben stehen in Sekunden, Schrittzeiten einschließlich
beider Planer in Millisekunden. Der erste Sichtkontakt mit gegnerischer
Infanterie erfolgte stets nach 3 Sekunden. Die längste ruhige Phase je
Partie lag zwischen 42,75 und 89,25 Sekunden. Der Median betrug 53,38 Sekunden.

Bei 1916/Gold/Schwer gewann Frankreich durch Besitz aller sieben Orte.
Es verbrauchte 868 Ersatztrupps. Bei den übrigen sieben Partien
entschied Erschöpfung nach vollständigem Verbrauch beider Reserven.
Die kürzeste Partie war 254/Gold/Leicht. Die längste, 252/Gold/Normal,
hatte mit 388 die meisten Besitzwechsel. Alle acht lagen im Zielbereich.
Es gab keine Anpassung der Regeln nach Blick auf die Gegenprobe.
Die Verteilung ist ungewöhnlich eng. Aussagen zum empfundenen Tempo
bleiben [offen](Spieltest.md#verdun--entscheidungen-im-letzten-drittel).

Bei Minute 100 entstand ein 49 941 Byte großer Vergleichsstand. Bei
unveränderten Befehlen blieben die Daten bis zum Ende in den minütlichen
Vergleichen gleich. Der alternative Vorstoß auf Fleury ab Minute 102
veränderte die Zahl der Wechsel von 307 auf 284 und die französischen
Verluste von 910 auf 894. Frankreich gewann durch Besitz aller Ziele
statt durch Erschöpfung. Beide Läufe enthalten dieselben ersten 100 Minuten.

## Fortsetzen auf dem Mac

Zwei vollständige Durchläufe der exportierten App mit Startwert 1916
und Normal, einmal je Seite. Der Test beschleunigt die Partie, indem er
jeden Schritt berechnet und nach jeweils 24 Schritten die 3D-Szene
aktualisiert. Er prüft an zehn automatischen und drei manuellen
Ständen je Seite Pause, Simulationsdaten und sichtbare Gegner. Die
manuellen Sicherungen stammen aus dem laufenden Gefecht und in Minute
75 aus der Pause. Eine beschädigte Testdatei blieb gesperrt. Die
Dateizeiten umfassen Lesen und Wiederherstellen der Sitzung, ohne
App-Start, Menüs und Aufbau der 3D-Szene.

| Seite | Minute | Byte | Schreiben in ms | Laden in ms | Prozessspeicher in MiB |
| --- | ---: | ---: | ---: | ---: | ---: |
| FR | 5 | 54 975 | 267,81 | 78,51 | 1166,9 |
| FR | 75 | 56 845 | 5,44 | 2,38 | 1159,8 |
| FR | 140 | 75 092 | 6,68 | 3,22 | 1091,1 |
| DE | 5 | 54 978 | 261,19 | 75,10 | 1173,8 |
| DE | 75 | 56 864 | 5,56 | 2,76 | 991,5 |
| DE | 140 | 75 096 | 5,58 | 3,10 | 985,2 |

Nach Ende und neuem Prozess lud die App den jeweiligen Stand von
Minute 140. Eine Sekunde in der Pause ließ den Zähler unverändert.
Nach Freigabe und acht Schritten stimmten die serialisierten Zustände
bei vereinheitlichtem Zeitstempel bytegenau mit dem ununterbrochenen
Lauf überein. Beide Perspektiven ergaben nach 9288,5 Spielsekunden
307 Besitzwechsel und 910 bzw. 924 Verluste, den französischen Sieg
und die deutsche Niederlage. Diese Wiederholungen zählen in der
Balanceauswertung nicht als weitere unabhängige Partien.

Das erste Schreiben benötigte in der Ausgangsmessung mehr als eine
Viertelsekunde. Die App bereitet deshalb die Serialisierung schon beim
Aufbau der Einweisung vor. Im erneuten vollständigen französischen
Durchlauf sank die Schreibzeit in Minute 5 auf 39,45 ms. In Minute 75
und 140 waren es 5,22 und 6,25 ms. Das Laden dauerte 74,62, 2,37 und
3,06 ms. Dateigrößen, alle zehn automatischen Sicherungen, der Vergleich
nach dem Neustart und der Spielausgang blieben gleich. Das erstmalige
Speichern kann noch einen Bildabstand über 33 ms verursachen.

## Technische Messungen

Die acht Läufe im Spielkern erreichten P95-Werte von 7,33 bis 8,22 ms
pro Schritt bei 250 ms Schrittweite. Die höchsten Einzelwerte lagen
bei 126,11 bis 128,26 ms. Der dreistündige separate Beschusstest
mit 43 200 Einschlägen auf drei Feldern ergab einen Trichter, eine
Bresche und zwölf gezählte Werkstreffer. Nach 60 Minuten blieb der
Prozessspeicher zwischen 75,42 und 75,44 MB. Die P95-Zeit des isolierten
Schadensschritts lag unter 0,04 ms, das Maximum im ersten Intervall
bei 71,11 ms.

Die [Messreihe mit Metal](Verdun-252-Metal.csv) lief mit 48 Trupps und
30 Bildern/s als Obergrenze. Jeweils 240 Bilder am ersten Kampf um
Fleury mit 32 Schritten bei Spielgeschwindigkeit. Zum Vergleich dienen
die [vorherige Fassung](Verdun-1916.md#messung-nach-243248) und der
[neutrale Großversuch](Verdun-238-Metal.csv). Die CPU-Zeit enthält den
Renderer. P95 und P99 beziehen sich auf die tatsächlichen Bildabstände.
`step95` berücksichtigt nur Bilder mit Simulationsschritt.

| Ansicht | Bilder/s | CPU ms | GPU ms | P95 ms | P99 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Spielzoom FR | 30,02 | 11,32 | 14,31 | 33,79 | 37,68 |
| Spielzoom DE | 30,02 | 11,56 | 14,37 | 33,63 | 34,74 |
| Übersicht FR | 28,61 | 10,42 | 34,54 | 35,98 | 36,69 |
| Übersicht DE | 28,60 | 8,41 | 34,63 | 35,67 | 36,11 |
| Beide Batterien auf Fleury, FR | 30,04 | 11,73 | 15,45 | 35,32 | 36,91 |
| Nahsicht FR | 30,02 | 10,01 | 19,06 | 38,04 | 46,19 |
| Fenster 1024 × 640, DE | 29,73 | 10,58 | 6,87 | 36,15 | 42,30 |

Im Vollbild mit 3456 × 2168 Pixeln bleibt die Übersicht durch die GPU
begrenzt. Der vorherige Stand erreichte dort 28,49 bis 28,75 Bilder/s
und 34,45 bis 34,75 ms GPU-Zeit. Am üblichen Spielzoom lagen die
früheren GPU-Werte bei 14,29 und 14,44 ms, der neutrale Großversuch
mit 48 Trupps bei 15,96 ms. Beide Batterien erhöhen die GPU-Zeit um
rund 1,1 ms gegenüber dem französischen Spielzoom. Der langsamste
P95-Wert der Bilder mit Simulationsschritt betrug 49,42 ms. Ein
durchgehender Takt von 30 Bildern/s ist damit nicht garantiert.

## Gegenproben

Der vollständige Lauf mit Übungsspielen und der separate Test der
Kampagnenstände bestanden. Die Verdun-Prüfung deckt auch beschädigte
Daten und eine unbekannte Formatversion ab. Ein Rückzugsbefehl
unmittelbar vor dem Speichern deckte einen Fehler auf. Beim Laden
löste die Neuberechnung der Wege eine vorgemerkte Ablösung einen
Schritt zu früh auf. Die gespeicherte Ablösung bleibt jetzt bis zum
regulären Schritt erhalten.

Die Godot-Prüfungen für Gefechte und Duelle bestanden für beide
Verdun-Seiten. Sie prüfen unter anderem F5, Überschreiben, die Warnung
vor ungesicherten Änderungen und den ersten Schritt nach dem Laden.
Im exportierten Spiel zeigte die Menüprüfung bei 1024 × 640 Pixeln die
Kartenwahl, die Einweisung, das Speichern aus der Pause und das erneute
Laden. Nach der freien Übung auf Verdun blieb die Karte beim Wechsel zu
„Wechselnde Front“ fälschlich aktiv. Der Wechsel führt jetzt wieder zu
einer passenden Karte. Am Uschok-Pass fehlte die Reichweite der
Gebirgskanone beim Öffnen der Zielwahl. Die Anzeige nennt jetzt sofort
die erlaubten 4–12 Felder.

Die Wiederholung mit dem korrigierten Export bestand alle 60 Starts
der freien Übung mit Seitenwechsel, den Übergang zum Übungsheft und
zum HQ-Gefecht. Paket- und Walzentest bestanden ebenfalls. Die
Kampagnenstände blieben unverändert.

## Prüfwege

Die Befehle setzen das lokale .NET-SDK und die Godot-.NET-Ausgabe
des Projekts voraus. Die Netzwerkprüfung verwendet zwei Gegenstellen
auf demselben Mac. Sie deckt Einladung, Bestätigung, Befehle und
Verbindungsabbruch ab. Die Langläufe sind Einzelpartien.

```sh
dotnet run -c Release --project Checks -- --mit-spielen
dotnet run -c Release --project Checks -- --netzwerk
dotnet run -c Release --project Checks -- --spielstand
dotnet run -c Release --project Checks -- --verdun-datei
dotnet run -c Release --project Checks -- --verdun-beschuss
dotnet run -c Release --project Checks -- --verdun-bilanz 1916 Blue Normal
dotnet run -c Release --project Checks -- --verdun-spaet 1916 Blue
dotnet build Game/Redoubt.csproj
"$GODOT" --headless --path Game -- --gefechtstest
"$GODOT" --headless --path Game -- --netzwerktest
python3 build.py macos
app=build/Redoubt.app/Contents/MacOS/Redoubt
"$app" --headless -- --pakettest
"$app" --headless -- --walzentest
"$app" --fullscreen --max-fps 30 -- --startbildtest --klein
"$app" --fullscreen --max-fps 30 -- --freie-uebung --klein
"$app" --fullscreen --max-fps 30 -- --benchmark --verdun --verdun-lang
"$app" --fullscreen --max-fps 30 -- --benchmark --verdun --verdun-lang --verdun-neustart
"$app" --fullscreen --max-fps 30 -- --benchmark --front --vergleich --spielrate --verdun
```

Für die anderen sieben Partien die ersten drei Spalten der CSV als
Argumente von `--verdun-bilanz` einsetzen. Für die deutsche Sicht an
beide Aufrufe des Langlaufs `--deutsch` anhängen. Den Fronttest mit
`--deutsch`, `--uebersicht`, `--uebersicht --deutsch`, `--verdun-feuer`,
`--nahsicht` und `--klein --deutsch` wiederholen. Die beiden
Langlaufbefehle lesen und schreiben ausschließlich in `user://Verdun-Test/`.

# Artilleriebatterien · 22. Dezember 2026

Auf dem Mac mit Apple M2 Pro liefen die Bildprüfungen in der fensterlosen
Metal-Testkopie mit Forward+. Der reguläre Export durchlief die
Paketprüfung und den Walzentest ohne Fenster.

| Prüfung | Beobachtung |
| --- | --- |
| Auswahl und Befehlsplanung | **B + 1**, **B + 2** und **B + 0** wählen die Batterie. Umschalt schaltet die Auswahl um. Bei freier Nummer bleibt die Auswahl auch in der Waffenfabrik erhalten. Nur **B** allein öffnet beim Loslassen die Ballonkarte. |
| [Waffenfabrik](screenshots/spiel/batterien-fabrik.png) | Die drei Zeilen zeigen Geschützzahl, Gesamtpreis und Bauzeit. Die Warteschlange zählt die noch ausstehenden Geschütze je Batterie. |
| Zusammenführen | Aus 2/3 und 1/3 wird eine Feldbatterie mit 3/3. Falscher Typ, Überstärke, blockierter Weg und ausstehender Ersatz der abgebenden Batterie verhindern die Übernahme. |
| Feuerstoß über die Minikarte | Bei 1024 × 640 erreichen auf beiden Seiten zwei von drei Feldhaubitzen das Ziel. Die Vorschau nennt zwei bereite Geschütze und vier Munition. Die Batterie gibt genau zwei Schüsse ab und verbraucht vier Munition. |
| [Trommelfeuer in Pozières](screenshots/spiel/batterien-feuerpause.png) | B2 behält das Zielfeld bei leerem Vorrat. Die Leiste zeigt die 16 Sekunden bis zur Lieferung. Danach setzt der Beschuss wieder ein. |
| Übungen | Beide Seiten haben die Feuerwalze in Serre und das Trommelfeuer in La Boisselle durchlaufen. |

Die Spielkernprüfungen stehen in [Batteries.cs](../Checks/Batteries.cs).
Die Bedienfälle laufen mit `--walzentest`, `--abnahme`, `--spiele` und
`--benchmark --kontextleiste --alle-karten`, für die deutsche Seite der
Kontextprüfung zusätzlich mit `--deutsch`.

# Artillerie gegen Fußtrupps · 22. Dezember 2026

## Drei Züge im Niemandsland

Je 50 Startwerte von 1916 bis 1965 pro Seite in Beaumont-Hamel und Pozières,
F2-Stufe 3, zufälliges Trommelfeuer. Drei Züge aus der freien Übung mit
je zwölf Trupps und insgesamt 4.290 Lebenspunkten marschieren gleichzeitig
zu drei Leitern der gegenüberliegenden Front. Die Gegenseite hat nur ihr HQ.
Die Ziele liegen jeweils nahe der Mitte des oberen, mittleren und unteren
Kartendrittels. Die Kampfkraft berücksichtigt die Versorgung durch Sanitäter.

| Nach 60 Spielsekunden | Vorher (`b1307c9`) | Jetzt |
| --- | ---: | ---: |
| Mittlerer Verlust an Kampfkraft | 3,95 % | 8,50 % |
| Läufe mit mindestens einem ausgefallenen Trupp | 0/200 | 21/200 |
| Läufe, in denen alle drei Züge Schaden nahmen | 189/200 | 200/200 |
| Zugführer, die ihr Ziel erreicht hatten | 599/600 | 561/600 |

Jetzt fielen in 20 Läufen je ein Trupp und in einem Lauf zwei Trupps aus.
In 162 Läufen erreichten alle drei Zugführer das Ziel binnen einer Minute,
in 198 binnen 90 Sekunden und in allen 200 binnen 97,5 Sekunden.
Die automatische Deckungssuche bezieht den äußeren Ring ein. Das mildert
die Wirkung gegenüber dem ersten Entwurf ohne erweiterte Reaktion.

## Vollständige Gefechte

[ArtilleryComparison](../Checks/ArtilleryComparison.cs) mit
`dotnet run -c Release --project Checks -- --artillerievergleich` startet
zwei normale KIs auf beiden Karten mit HQ-Sieg oder Grabenherrschaft.
Pro Zeile und Stand laufen 200 Partien mit denselben Startwerten wie beim
Marsch. In der Standardaufstellung setzen die KIs selten Geschütze ein.
Für die zweite Aufstellung erhält deshalb jede Seite ab Beginn je ein
leichtes, ein Feld- und ein schweres Geschütz hinter der eigenen Front.
Zielwahl, Munition, Produktion und Siegbedingungen bleiben im Spiel aktiv.

| Aufstellung | Zufallsfeuer | Mittlere Dauer vorher → jetzt | Ausgefallene Fußtrupps je Partie vorher → jetzt | Direkter Artillerieschaden in Lebenspunkten je Partie vorher → jetzt |
| --- | --- | ---: | ---: | ---: |
| Standard | Aus | 162,9 → 162,9 s | 20,81 → 20,81 | 0 → 0 |
| Standard | Trommelfeuer | 170,9 → 171,6 s | 21,10 → 20,24 | 133,5 → 212,6 |
| Mit Batterien | Aus | 190,8 → 192,1 s | 23,93 → 23,66 | 340,1 → 454,9 |
| Mit Batterien | Trommelfeuer | 196,7 → 198,1 s | 23,25 → 23,06 | 432,9 → 601,8 |

Die Ausfälle zählen beide Seiten und alle Ursachen einschließlich der
Verluste unter Verstärkungen. Für die letzte Spalte zählte eine separate
Messung im gemeinsamen Trefferpfad den Schaden an Fußtrupps bis zur
jeweiligen Reststärke. Bereits im selben Takt verbuchter Schaden zählt
kein zweites Mal. Gebäudeeinstürze und Folgeexplosionen sind ausgenommen.
Alle regulären CSV-Spalten stimmten mit den Läufen ohne Messung überein.

Alle 1.600 Gefechte endeten vor dem Zeitlimit. Die 200 Kontrollpartien
ohne Artillerie lieferten identische Ergebnisse. Mit Batterien und
Trommelfeuer stieg der Artillerieschaden um 39 %, die mittlere Dauer um
1,35 Sekunden. West gewann hier 96 und Ost 104 Partien. Diese Summe
verdeckt Unterschiede zwischen den Karten. Im HQ-Gefecht in Beaumont-Hamel
gewann West nur 13 von 50 Partien, zuvor 15 bei einem Unentschieden.
Die Serie belegt die stärkere Wirkung auf Fußtrupps bei ähnlicher
Gesamtdauer. Sie ersetzt keinen Spieltest mit menschlichen Spielern.

# Sanitäter bei Feindkontakt ohne Angriffsbefehl · 24. Dezember 2026

Im Test [`AidOnContact`](../Checks/PlatoonCommands.cs) sieht nur der neun
Felder entfernte Einzelposten den Gegner. Vor der Änderung bekam der
Sanitäter beim Sammeln keinen Platz am Posten. Jetzt wählt er schon im
ersten Takt einen Platz im Umkreis von zwei Feldern. Er erreicht den
Posten und heilt den Verwundeten in allen 16 Fällen auf beiden Seiten,
beim Sammeln und auf dem Marsch sowie auf allen vier Autonomiestufen.
Der Zugauftrag und die Einzelpatrouille des zweiten Sanitäters bleiben
erhalten.

`AidContactEnds` prüft den Wechsel des Beobachters zwischen Zügen,
persönlichen Halt, Stellung und eine Sichtung durch den Sanitäter
selbst. Beim [Duell in Beaumont-Hamel](../Checks/DuelChecks.cs) erreicht
der Sanitäter die Spitze auch ohne F. Die Prüfsummen stimmen in allen
32 Takten überein. Im Vergleich mit `a6245e7` liefern die 120 Fälle von
`--marschkontakt` und je 1.280 Läufe von `--zugtaktik` mit und ohne
`--sprungwechsel` bei gleichen Startwerten unveränderte Ergebnisse.

# Sanitäter beim Zugangriff · 24. Dezember 2026

Vor der Änderung blieb der Sanitäter beim ersten Versuch mit **F** auf
seinem Ausgangsfeld. Jetzt rückt er in allen 16 Fällen von
[`AidOnAttack`](../Checks/PlatoonCommands.cs) innerhalb von vier Takten
auf. Nach **S** und **J** erreicht er den anfangs neun Felder entfernten
Trupp und heilt ihn vom Nachbarfeld aus.
Geprüft sind beide Seiten, alle vier Autonomiestufen und die Zielwahl
mit **F** oder Rechtsklick. Die Einzelpatrouille läuft weiter.
Bei einem Angriff auf Sandsäcke folgt der Sanitäter auch ohne Verwundete.
`AidPosts` prüft zwei Behandlungen gleichzeitig und getrennte Plätze
außerhalb der Reichweite eines MG-Nests.

Im [Duell](../Checks/DuelChecks.cs) in Beaumont-Hamel erreicht der
Sanitäter die kämpfende Spitze. Beide Spieler haben in jedem der 32
Takte dieselbe Prüfsumme. Im Vergleich mit `18e5f10` blieben bei
gleichen Startwerten alle 120 Versuche mit `--marschkontakt` und jeweils
1.280 Läufe mit `--zugtaktik` und `--zugtaktik --sprungwechsel` unverändert.

# Hilfe für getrennte Zugmitglieder · 24. Dezember 2026

[`SupportSeparatedSquads`](../Checks/PlatoonCommands.cs) prüft in
`--zuege` beide Seiten und alle vier F2-Stufen. Nur die Spitze sieht
den Gegner. Zwei Infanterietrupps stehen acht Felder weiter hinten.
In allen 32 Fällen rücken beide innerhalb von fünf Takten nach und
feuern erst später. Nach 35 Takten haben beide geschossen. Die vier
Fälle sind F, Rechtsklick, Sammeln und Marsch. Die Einzelpatrouille
läuft jeweils weiter. Ein zusätzlicher Versuch prüft den Stellungswechsel
eines Scharfschützen hinter einem Baum. [Im Duell](../Checks/DuelChecks.cs)
stimmen die Prüfsummen beider Spieler in jedem der 32 Takte überein.

| Serie in Serre | Erfüllt | Mittlere Dauer vorher → jetzt | Ausfälle vorher → jetzt | Mittlere Kampfkraft vorher → jetzt |
| --- | ---: | ---: | ---: | ---: |
| Zugtaktik | 1.280 von 1.280 | 24,54 → 24,68 s | 28 → 12 | 87,23 → 87,08 % |
| Sprungwechsel | 1.280 von 1.280 | 21,37 → 21,36 s | 52 → 40 | 89,68 → 89,64 % |

Der Vergleich mit `6c31883` verwendet dieselben Startwerte. Alle 120
Einzelversuche mit `--marschkontakt` lieferten unveränderte Ergebnisse.

# Aufschließen bei Feindkontakt · 22. Dezember 2026

[`ReinforceFront`](../Checks/PlatoonCommands.cs) prüft mit `--zuege`
sechs Infanterietrupps vor einer MG-Stellung. Zwei können sofort feuern,
vier stehen zunächst außer Reichweite. Der Vergleich mit `5f7b562` umfasst
beide Seiten, alle vier F2-Stufen und die Taktiken Geschlossen, Flexibel
und Auftragsorientiert. Beim überschlagenden Vorgehen sichert eine Gruppe
absichtlich und wird im Sprungwechsel gesondert geprüft.

| Auftrag | Läufe | Trupps mit mindestens einem Schuss nach fünf Spielsekunden vorher → jetzt |
| --- | ---: | ---: |
| Position | 24 | 2 → 6 |
| Einnahme | 24 | 3–4 → 5–6 |
| Direkter Angriff | 24 | 3 → 5 |

In allen 72 Läufen rücken die vier hinteren Trupps innerhalb von
1,25 Spielsekunden vor. Das MG fällt nach 4,50 bis 4,75 Spielsekunden.
Ein direkter Angriff geht danach in Stellung halten über. Die anderen
beiden Aufträge bleiben bestehen.

| Serie in Serre | Erfüllt | Mittlere Dauer vorher → jetzt | Ausfälle vorher → jetzt | Mittlere Kampfkraft vorher → jetzt |
| --- | ---: | ---: | ---: | ---: |
| Zugtaktik | 1.280 von 1.280 | 24,01 → 24,54 s | 42 → 28 | 86,65 → 87,23 % |
| Sprungwechsel | 1.280 von 1.280 | 21,15 → 21,37 s | 60 → 52 | 90,09 → 89,68 % |

Geschlossen und Überschlagend verloren weniger Trupps. Bei Flexibel und
Auftragsorientiert stiegen die Ausfälle jeweils von 5 auf 9 im Zugvergleich
und von 10 auf 16 beim Sprungwechsel. Die 120 Einzelversuche mit
`--marschkontakt` lieferten gegenüber `5f7b562` eine bytegleiche CSV-Datei.

# Feindkontakt auf dem Marsch · 22. Dezember 2026

Verglichen wurden der Stand `0a3e3404` und die neuen Marschregeln mit
gleichen Aufstellungen und Startwerten. Ein Spielschritt dauert 0,25 Sekunden.

## Einzeltrupp

[`--marschkontakt`](../Checks/ContactCourse.cs) prüft 15 Lagen auf beiden
Seiten mit allen vier F2-Stufen. Alle 120 Prüfungen bestehen. Auf der
freien Strecke von (10,6) nach (19,6) braucht die Infanterie unverändert
6,25 Spielsekunden. Bei seitlichem Kontakt mit einem oder zwei Pionieren
oder einer MG-Stellung feuert sie einmal und erreicht das Ziel, während
noch ein Gegner lebt.

| Lage | Messgröße | Vorher | Jetzt |
| --- | --- | ---: | ---: |
| Ein Pionier | Ankunft | 15,50 s | 6,50 s |
| Zwei Pioniere | Ankunft | 25,50 s | 6,50 s |
| MG-Stellung | Ankunft | 8 von 8 ausgefallen | 8 von 8 nach 6,50 s |
| Sanitäter | Ankunft | 12,50 s | 6,25 s |
| Sandsäcke bei Vorrücken mit M | Ankunft | 22,50 s | 6,25 s |
| Gegenbefehl im fünften Schritt | Ankunft ab Beginn | 15,50 s | 8,00 s |
| Angriff mit F bei Flankenfeuer | Erster Schritt zum Angriffsziel | 9,50 s | 0,25 s |
| Deckung neben dem Start | Ankunft | 9,50 s | 0,25 s |
| Deckung neben dem Start unter Beschuss | Ankunft | 9,00 s | 0,25 s |

In allen 32 Stellungsversuchen mit bereits bezogener Deckung, Trichter,
Graben oder Haus blieb der Trupp wie zuvor am Platz und feuerte in drei
Spielsekunden dreimal selbstständig.

## Zugvergleich in Serre

`--zugtaktik` kombiniert 40 Startlagen, beide Seiten, vier F2-Stufen und
vier Taktiken. In beiden Durchläufen wurden alle 1.280 Aufträge innerhalb
von 90 Spielsekunden erfüllt. Die Tabelle zeigt je 320 Läufe pro Taktik,
jeweils vorher → jetzt.

| Taktik | Mittlere Dauer in s | Ausgefallene Trupps | Mittlere Kampfkraft bei Abschluss |
| --- | ---: | ---: | ---: |
| Geschlossen | 22,03 → 16,95 | 60 → 6 | 86,41 % → 85,12 % |
| Flexibel | 21,15 → 19,49 | 14 → 5 | 90,20 % → 88,10 % |
| Auftragsorientiert | 21,09 → 19,45 | 8 → 5 | 90,26 % → 88,19 % |
| Überschlagend | 45,27 → 40,14 | 55 → 26 | 87,04 % → 85,19 % |
| **Gesamt** | **27,39 → 24,01** | **137 → 42** | **88,48 % → 86,65 %** |

Der Zug erfüllt den Auftrag im Mittel 12,3 % schneller und verliert
69,3 % weniger ganze Trupps. Die Kampfkraft sinkt dabei um 1,83
Prozentpunkte. Sie misst die Summe der verbleibenden Lebenspunkte aller
acht ursprünglichen Trupps im Verhältnis zu 1.120 Startpunkten. Auch
Verwundungen der überlebenden Trupps zählen mit.

Beim zusätzlichen Lauf mit `--zugtaktik --sprungwechsel` wurden ebenfalls
alle 1.280 Aufträge erfüllt. Bei einer Wiederholung aller drei Prüfungen
mit den neuen Regeln waren die jeweiligen CSV-Dateien bytegleich.

# Rückzug unter zufälligem Trommelfeuer

[`--rueckzug-beschuss`](../Checks/RetreatFire.cs) prüft beide Seiten
in Beaumont-Hamel, Pozières, La Boisselle, Longueval, Serre und am
Uschok-Pass. Die Batterie feuert fortlaufend alle zwei bis vier Takte.
Alle Prüfungen laufen ohne Fenster mit festen Startwerten.

| Prüfung | Umfang | Erfolgskriterium |
| --- | ---: | --- |
| Einzelner Trupp | 288 | Am Rand des Einschlags entspricht der Schritt auf Stufe 1 dem Vergleichslauf ohne Beschuss. Ab Stufe 2 weicht der Trupp aus. Er erreicht sein ursprüngliches Ziel ohne sichtbare Vorwarnung. |
| Zug mit zwölf Trupps | 288 | Eigene Plätze für alle Trupps, keine Doppelbelegung auf dem Weg, stabile Rückkehr der Überlebenden. |
| Gesamtrückzug im freien Üben | 88 | Rückruf nach 40, 65, 160 und 205 Takten, einschließlich aller drei Aufstellungen am Pass. |
| Gesamtrückzug in „Verbindung zu B“ | 12 | Die Trupps erreichen die eigene Linie oder den zugewiesenen Sammelpunkt. |
| Sonderfälle | 8 | Sicher warten, nach dem Einschlag weitergehen, bei gesperrter Leiter ausweichen und die Nachhut nach F2-Stufe prüfen. |

Einzel- und Zugtests nutzen pro Ort sechs Geländevarianten und alle vier
F2-Stufen. Die Übung mit verlegtem Ziel B prüft zusätzlich, dass der frühere
Zielgraben und die Verbindungsgänge keine eigenen Rückzugsplätze werden.

Die Rückkehr gilt nach 16 aufeinanderfolgenden Takten in Stellung als
stabil. Neue Verwundete können Sanitäter erneut binden. Unter anhaltendem
Beschuss bleiben dafür bis zu acht Spielminuten zuzüglich der vier
Sekunden für die Schlussprüfung. Ein vollständiger Verlust zählt als
Fehlschlag.

# Zugführung nach Verlusten · #220 und #221

`--zugtaktik` vergleicht 40 Lagen in Serre, beide Seiten, vier F2-Stufen
und vier Taktiken. Je Lauf gibt es einen Positionsauftrag. Der Vergleich
zwischen `f8b9610` und `0bfbccf` ergab 1.280 identische Ergebniszeilen.
Nach dem Umbau der Aufstellung marschieren acht Trupps. Die separate
Führungsfigur entfällt. Die folgenden Mittelwerte enthalten auch
fehlgeschlagene Versuche. Die Dauer misst die Zeit ab dem Auftrag.

| Aufstellung | Gelöst | Sekunden | Ausfälle | Trupps am Ziel | Kampfkraft |
| --- | ---: | ---: | ---: | ---: | ---: |
| Vorher und nach #220 | 1.256 / 1.280 | 28,01 | 0,083 | 6,89 | 89,23 % |
| Nach #221 | 1.280 / 1.280 | 27,39 | 0,107 | 7,00 | 88,48 % |

Bei **Überschlagend** stiegen die mittleren Verluste von 0,069 auf
0,172, bei **Flexibel** von 0,025 auf 0,044. **Geschlossen** löste
alle 320 Lagen gegenüber 296 zuvor. Die Reserve in Serre reagierte
im ersten Folgeangriff mit Vorgeschichte acht Schritte früher. Bei
Spielerseite Blau traf sie einen Schritt später ein (17 gegenüber 16),
bei Gold drei Schritte früher (24 gegenüber 27). Die Abnahme erlaubt
eine Abweichung um einen Schritt bei der Ankunft und verlangt weiterhin
die frühere Reaktion und Ankunft innerhalb der Einnahmefrist.

Die Kosten für den Schützenzug bleiben bei 629 Nachschub und 62 Sekunden.
Im MG-Feuer mildert ein weiteres einsatzbereites Mitglied desselben Zugs
im Umkreis von drei Feldern den Druck pro Salve um einen Punkt.
Mehrere Nachbarn addieren den Effekt nicht. Einzelne Überlebende haben
diesen Schutz nicht. Ein Sanitäter kann weiterhin weder schießen noch
einnehmen. Die Marschserie misst das Gesamtergebnis der Umstellung.
Sie isoliert den Effekt der Druckminderung nicht.

Die [fensterlose Metal-Prüfung](#messung-wiederholen) auf dem Apple M2 Pro
lief mit 1.024 × 640 Pixeln. `--hangtest --klein --bildtest` prüfte beide
Seiten bei Zoom 2, Zoom 10 und in der Übersicht mit und ohne Zugauswahl.
Die Messung in `--spiele` erfasste je 120 Bilder mit drei Zügen zu zwölf
Trupps. Bei Zoom 10 lagen die Mediane bei 5,55 und 5,54 ms (Blau und Gold),
in der Übersicht bei 8,60 und 8,67 ms. Die Werte enthalten keine Ausgabe
auf einem Monitor. `--zugbuchtest` prüfte beide Einsätze einschließlich
Speichern, Laden und Wiederholen.

## Reorganisation nach Verlusten · #222

`--zuege` wiederholt den [Vergleich](../Checks/Consolidation.cs) mit
Startwert 1916 auf einem Testfeld für beide Seiten. Zwei Züge mit je
sechs Infanterietrupps verlieren im ersten Schritt je einen Trupp durch
MG-Feuer. Danach entfällt der Beschuss. Ein Organisationsbefehl und
ein Positionsauftrag genügen in jedem Lauf. Die Zeiten laufen ab dem
Verlust und enthalten die Wege. Vier Simulationsschritte entsprechen
einer Sekunde.

| Entscheidung | Nachschub | Einsatzbereit | Am Ziel | Überlebende | Aufträge erfüllt |
| --- | ---: | ---: | ---: | ---: | ---: |
| Einen Trupp für Zug 1 ersetzen | 28 | 7 s | 19,5 s | 10/10 | 2/2 |
| Zug 2 automatisch in Zug 1 eingliedern | 0 | 1,25 s | 10,75 s | 10/10 | 2/2 |
| Sechs Trupps als Zug 3 aufstellen | 268 | 32 s | 54,75 s | 10/10 | 2/2 |

Einsatzbereit bedeutet hier mindestens sechs angeschlossene Trupps eines
Zugs im Radius von sechs Feldern um seinen Sammelpunkt. Am Ziel muss
auch der Bezugstrupp das Feld (22, 8) erreicht haben. Bei den Überlebenden
zählen nur die zehn Trupps nach dem ersten Beschuss. Beide Seiten lieferten
dieselben Werte. Beim Zusammenlegen wurde ein Zugplatz frei, beim Neubau
einer zusätzlich belegt. Die 1.280 Marschläufe blieben gegenüber #221
unverändert.

Der kurze freie Weg begünstigt hier die Zusammenlegung. Bei weiteren
Angriffen oder blockierten Wegen können andere Entscheidungen sinnvoll
sein. Wie häufig Spieler ihre Züge retten, bleibt in der
[Spielprobe](Spieltest.md#züge-nach-verlusten) zu erheben.

Die folgenden älteren Abnahmen beschreiben den jeweiligen damaligen Stand.

# Einheitensteuerung und Zugschilder · 22. Dezember 2026

**Eingabe.** Der [Walzentest](../Game/RollingCheck.cs) prüft für beide Seiten
einen Trupp und einen vollständigen Zug. Auf dem freien Feld ergeben
Rechtsklick und die beiden Klicks eines Doppelklicks jeweils genau einen
identischen Wegpunkt. Die Auswahl bleibt erhalten. Der Bedienungstest
prüft das [Kreismenü](screenshots/spiel/kreismenue.png), den Abbruch mit
Esc, Halten und Fortsetzen sowie die [Planung](screenshots/spiel/taktische-pause.png)
mit Rücknahme und Folgeauftrag. Der Wechsel vom Fenster mit 1024 × 640
ins Vollbild mit 3456 × 2168 und zurück gelang am Mac.

**Darstellung.** Die [Zugschilder](screenshots/spiel/zugschilder.png) zeigen
Nummer und Stärke. Der Vergleich der Befehlsleisten umfasste 104 Starts
über beide Seiten mit bis zu 511 Auswahlen pro Aufbau. Bei der Kamerafahrt
über Graben C in Pozières starteten 46 Trupps. Bei Zoom 10 waren bis zu 23
gleichzeitig sichtbar. Auf dem M2 Pro mit Metal und 1920 × 1200 erreichte
der fensterlose Test bei einem Limit von 60 Bildern pro Sekunde über 480
Bilder einen Median von 16,70 ms und ein 95. Perzentil von 18,33 ms.

**Wiederholung.** In einem Lauf der [fensterlosen Abnahme](Erweiterungen.md#zieleingabe-und-befehlsfolgen)
erschien einmal `Handle is not initialized` in der Godot-Brücke. Die
Meldung trat bei zwei Wiederholungen und im abschließenden Lauf nicht
wieder auf. Der Test lässt dem virtuellen Tonkanal vor dem Beenden
150 ms zum Freigeben der letzten Audiostreams. Die abschließende Abnahme
endete ohne Warnungen und Fehler.

# Gefechtsbild auf dem Mac

Die exportierte App hat mit `--benchmark --effekte` für beide Spielseiten
in Beaumont-Hamel und Pozières die [Prüfszenen](../Game/BlastCheck.cs)
durchlaufen. Die Aufnahmen zeigen die Leuchtspur vor dem brennenden Haus,
die einstürzende Dachpartie, den Einschlag, den Aufstieg am Graben und
den Doppeldecker mit Bodenschatten. Die Szenen stellen diese Ereignisse
gezielt nach. Die Prüfung umfasst auch Pause, Sichtverlust und die
Zerstörung der vier Gebäudetypen beider Seiten bei Zoom 3, 7 und 12.

`--startbildtest` prüft das Abschalten des Kamerabebens und die Übernahme
in die Partie. Bei `--sommetest` war der Motor einer rechts fliegenden
Maschine im rechten Kanal lauter als im linken. Er pausierte mit der
Partie und verstummte nach Kontaktverlust.

Der Frontvergleich lief auf einem M2 Pro mit Metal und Forward+ bei
3456 × 2168 Pixeln, Zoom 10 und einer Begrenzung auf 60 Bilder/s.
Jede Zeile umfasst einen Lauf über 480 Bilder und 32 Simulationsschritte.

| Szene | Trupps zu Beginn | Im Bild, maximal | Bilder/s | Median | P95 | P99 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Pozières, Graben C, vorher | 46 | 10 | 59,69 | 16,59 ms | 17,27 ms | 19,55 ms |
| Pozières, Graben C, nachher | 46 | 10 | 59,80 | 16,52 ms | 17,32 ms | 23,13 ms |
| Serre, Graben B, mit Zügen, nachher | 39 | 33 | 60,01 | 16,65 ms | 17,85 ms | 18,27 ms |

In Pozières lag der Median dicht am Ausgangswert. Die langsamsten
Bilder dauerten im zweiten Lauf länger. Die Einzelmessungen erlauben
keine Aussage über die Ursache oder die Kosten einzelner Effekte.

# Adaptive KI in Gefechten und Kampagnen

[Die Feldprüfung](../Checks/FieldPlannerChecks.cs) mit `--feldki` startet
17 Gefechtsvarianten und acht Missionen mit beiden Spielerseiten auf
Leicht, Normal und Schwer. Bei allen 150 Starts erhielt der Gegner
Aufträge, während die manuell geführten Spielertrupps frei blieben.
Weitere Prüfungen vergleichen Sichtkontakt und Sichtverlust, wiederholte
Vorstöße, den Wechsel des Rundenziels, eine laufende Rückeroberung,
die HQ-Wache und die Winterreserve. In beiden Wegmissionen konnten die
drei Starttrupps auf Leicht von beiden Seiten aus gewinnen.

`--feldki-partien` spielt mit Startwert 1916 jede Gefechtsvariante zweimal.
Leicht erteilt als Erstes Befehle und wechselt für den zweiten Lauf die
Seite. Normal führt jeweils die Gegenseite. Alle 34 Partien endeten
innerhalb von 600 Spielsekunden.

| Spielart | Partien | Siege Leicht | Siege Normal |
| --- | ---: | ---: | ---: |
| HQ-Gefecht | 10 | 3 | 7 |
| Grabenherrschaft | 12 | 3 | 9 |
| Wechselnde Front | 12 | 1 | 11 |

Die Läufe prüfen, ob der Gegner die Partie zu Ende spielen kann. Die
Ergebnisse mit nur einem Startwert lassen keine allgemeine Aussage über
die Balance oder die Schwierigkeit für menschliche Spieler zu.

Der [Menütest](../Game/BattleCheck.cs) im macOS-Export läuft mit
`--headless -- --gefechtstest`. Er startet die 17 Gefechtsvarianten,
alle acht Kampagnenmissionen und beide optionalen Fassungen ohne Gegner.
Dabei prüft er die zugeordnete Karte, die Spielregeln und den Start nach
der Einweisung. Bestwerte und Freischaltungen bleiben im Spielerprofil
unverändert.

# Übungen und Zugbuch auf sechs Karten

Der [Kartenvergleich](Erweiterungen.md#übungen-an-der-somme-und-am-uschok-pass)
startet mit dem Wert 1916 und der Autonomie **Unterstützt**. Zum Start erhält
jeder der drei Züge einmal den Befehl, B einzunehmen. Danach gibt es keine
weiteren Eingaben. Die Tabelle nennt die Spielerseiten, die mit dieser
Eröffnung gegen den adaptiven Gegner gewonnen haben.

| Karte | Leicht | Normal | Schwer |
| --- | --- | --- | --- |
| Beaumont-Hamel | Blau | Beide | Keine |
| Pozières | Beide | Gold | Gold |
| La Boisselle | Beide | Blau | Blau |
| Longueval | Gold | Gold | Gold |
| Serre | Beide | Beide | Gold |
| Uschok-Pass | Beide | Gold | Gold |
| Siege je zwölf Versuche | 10 | 8 | 5 |

Die zwölf Protokolle auf Normal stimmten im Spielkern, im signierten
macOS-Export und im fensterlosen Metal-Lauf überein. Verglichen wurden
Zugaufträge, Besitzwechsel, Endzeit, Ergebnis, Sterne, längste Haltezeit
und Verluste. Die Zahlen gelten nur für diese Eröffnung. Insbesondere
in Longueval unterscheidet sich das Ergebnis durchgehend nach Startseite.
Ob die Spielenden ihre Strategie ändern und die Rückmeldungen verstehen,
bleibt Gegenstand der Tests mit Personen.

# Serre · Zugbuch und Gefecht am Hang

Die Prüfungen zu #196
und #197 liefen
fensterlos. Der [historische Abschnitt](Somme-1916.md#zugbuch-und-gefechtsbild-am-hang)
und das [Spielhandbuch](Spielhandbuch.md#zugbuch-an-der-somme-und-am-uschok-pass) trennen den
belegten Einsatz des Bataillons von der fiktiven Zuggeschichte.

## Folgen des ersten Einsatzes

In der Regelprüfung führt F01 sieben Infanterietrupps. Nach dem ersten
Befehl an den Zug gibt es im Angriff keine weiteren Eingaben. Im
zweiten Einsatz erhält der Zug den Auftrag zur Einnahme von B bei
seinem Eintreffen. Die Ablösung bleibt im Graben.

| Erster Abschluss | Besetzung zu Beginn der Verteidigung | Verteidigung gewonnen nach |
| --- | --- | --- |
| Rückzug nach 14 s, alle acht gerettet | Zug sofort verfügbar | 40,5 s |
| B nach 63,25 s genommen, fünf gerettet | T20 bis T22 lösen ab, vier Rückkehrer und T10 folgen | 39,75 s |
| Zeit nach 90 s abgelaufen, alle acht gerettet | Zug sofort verfügbar | 40,5 s |
| Prüfstand mit ausgefallener Führung und zwei Rückkehrern | Ablösung, dann F09 und ergänzter Zug | 39,75 s |
| Prüfstand ohne Überlebende | Ablösung, dann F09 und vier Ersatztrupps | 39,75 s |

Die beiden letzten Reihen verwenden absichtlich gesetzte Verluststände.
Im regulär gewonnenen Angriff fallen T04, T06 und T08 aus. T02 kehrt
verwundet zurück, T05 bleibt zurück. Bei den verzögerten Aufstellungen
trifft der Zug nach 12 s ein. In beiden Varianten ist ein Sieg ohne
Wiederholung des Angriffs möglich.

Über echte Menüeingaben wurden Rückzug und Einnahme, Übergang nach
einem Fehlschlag, Wiederholen, Abbrechen und Laden nach beiden Berichten
geprüft. Ein beschädigter Teststand blieb beim neuen Abschluss erhalten.
Die Sternlisten beider Kampagnen blieben gleich. Die [Spielprobe mit
Testpersonen](Spieltest.md#warum-steht-mein-zug-hier) steht aus.
Ob die Spielenden die Folgen selbst richtig erklären können, bleibt offen.

## Gefechtsbild am Anstieg

[Vorher](screenshots/spiel/serre-hang-vorher.png) und
[nachher](screenshots/spiel/serre-hang-nachher.png) zeigen denselben
Marsch in der achten Sekunde mit dem vollständig markierten zweiten Zug.
Die [Anleitung zur Wiederholung](Erweiterungen.md#zugbuch-und-bildvergleich-in-serre)
beschreibt die Testvorlage. Der Vergleichsstand `0791989` enthält bereits
das Zugbuch und den Prüfablauf.

| Takt | Ablauf für beide Seiten |
| --- | --- |
| 0, 32 | Je drei Züge marschieren auf A, B und C. Aufnahme am zweiten Zug. |
| 60, 68, 76 | Deckung, Aufnahme, erneuter Marsch auf die drei Abschnitte. |
| 94, 96, 97 | Blick auf B, Feuer auf Graben (41,19) und Feld (40,19), Feuer einstellen. |
| 106, 121 | Zwei Einschläge, danach abziehender Rauch. |
| 124, 132 | Nach 180° Kameradrehung Rückzug und Blick auf die Führung. |
| 152 | Zurück zu B. Der Rauch ist abgezogen. Trichter, Erdsaum und eingebrochener Rand bleiben. |

Die Gegenprobe enthält für beide Seiten jeweils Zoom 2, Zoom 10 und
Übersicht, mit und ohne ausgewählten Zug. Bei Zoom 2 kommen die
Haltungswechsel hinzu. Beim Hinlegen weicht der vordere Mann vor den
Sandsäcken zurück. Die Gruppe schließt beim Grabenwechsel auf. Bei Zoom
10 folgt der Hinweis der eigenen Führung, die Zielbuchstaben und die
Befehlsleiste bleiben bedienbar. In der Übersicht gelten weiterhin die
anklickbaren Zugschilder. Die Licht- und Materialänderungen verwenden
die vorhandenen Modelle und Texturen. Die zwölf Referenzpartien von
[#191](Serre-191-Partien.csv) hatten identische Verlaufsprotokolle.

## Ton und Bildzeiten auf dem Mac

Im Stereoausgang des Spiels lagen die Effektivwerte für den Einschlag
rechts bei 0,040 links und 0,106 rechts. Nach der halben Drehung
vertauschten sich die beiden Werte. Der Zuruf von links ergab 0,081 und
0,031. Beim selben Geschütz sank die Länge des Wertepaares von 0,031
auf 0,007, als die Entfernung von sechs auf 24 Felder stieg. Ein verdeckter
Abschuss blieb an der gegnerischen Stellung stumm. Während eines Zurufs
sinken die Pegelgrenzen für Beschuss um 6 dB und für Explosionen um 4 dB.
Die Messung am Dummy-Ausgang prüft Richtung, Abstand, Pegel und Pausen.
Sie enthält kein subjektives Hörurteil.

Godot 4.8 .NET, Metal 4.0 mit Forward+ auf einem Apple M2 Pro unter
macOS 27.3 (26C62). Die Renderziele hatten Fenster- und Vollbildgröße,
ohne sichtbare Ausgabefläche. Je Stand 152 Bilder in 24 Kombinationen.
Alle 152 Bildpaare wurden auf Dateizuordnung und Größe geprüft. Die
Sichtprüfung umfasste Stichproben aus beiden Seiten und allen Zoomstufen.

[4.608 Einzelbilder](Serre-197-Bildzeiten.csv) nach je 32 Aufwärmbildern,
96 Messbilder je Kombination, Takt 94 bis 106. Die Tabelle zeigt je
384 Bilder in Millisekunden. Pro Spalte steht der Vergleich vorher →
nachher. Spiel misst die CPU-Zeit in `_Process`. Render und GPU sind
die Summen der Messwerte von Godot für Hauptansicht und gegebenenfalls
Spielfeld. Sie können sich zeitlich überlagern und lassen sich nicht
zur Bildzeit addieren. Bild misst den Abstand zweier fertiger Bilder.
Die ersten vier Messspalten sind Mediane. P95 gibt die Grenze für die
schnellsten 95 Prozent der Bilder an.

| Größe | Zoom | Spiel | Render | GPU | Bild | P95 | Maximum | Über 33,33 ms |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1024 × 640 | 2 | 0,21 → 0,20 | 0,61 → 0,62 | 9,51 → 8,59 | 5,22 → 5,14 | 17,73 → 17,51 | 29,10 → 31,28 | 0 → 0 |
| 1024 × 640 | 10 | 0,19 → 0,21 | 0,42 → 0,43 | 3,46 → 3,61 | 5,76 → 6,10 | 16,99 → 17,47 | 41,44 → 39,18 | 2 → 2 |
| 1024 × 640 | Übersicht | 0,23 → 0,29 | 0,54 → 0,57 | 8,99 → 9,50 | 12,16 → 12,83 | 24,32 → 26,03 | 33,46 → 36,56 | 1 → 5 |
| 3456 × 2168 | 2 | 0,26 → 0,34 | 0,63 → 0,74 | 46,09 → 50,25 | 15,77 → 16,04 | 33,55 → 34,47 | 40,17 → 39,31 | 22 → 24 |
| 3456 × 2168 | 10 | 0,25 → 0,27 | 0,47 → 0,45 | 15,26 → 14,55 | 17,80 → 17,25 | 29,86 → 29,61 | 55,56 → 51,79 | 15 → 14 |
| 3456 × 2168 | Übersicht | 0,25 → 0,29 | 0,59 → 0,60 | 16,24 → 16,57 | 19,69 → 19,99 | 31,60 → 32,62 | 41,42 → 63,42 | 15 → 17 |

Die längste Spitze im neuen Vollbildlauf fiel auf Bild 23 in Takt 97
mit ausgewähltem britischem Zug in der Übersicht. Davon entfielen
30,92 ms auf die Spiellogik und Darstellung in `_Process`. Das längste
Bild bei Zoom 10 dauerte im Vollbild 51,79 ms. Die Nahansicht ist
weiterhin aufwendig. Einzelne Läufe erlauben keine allgemeine
Leistungsaussage.

Beim Beenden der Vollbildprobe des Vergleichsstands meldete Godot noch
ausklingende Tonspuren. Die wiederholte Messung trennte die Ausgabe der
Bildzeiten vom Fehlerprotokoll. Der aktuelle Test kehrt zuerst ins Menü
zurück und wartet auf den Audiomischer. Beide endgültigen Bildläufe
endeten ohne Fehler oder Warnung.

# Wege durch Railway Hollow

**Technische Abnahme vom 21. Dezember 2026.** Die Versuche zu
#194 und
#195 liefen
fensterlos. [Schauplatz und Quellen](Somme-1916.md#mulde-und-sicht-am-gegenhang),
[Höhenraster](Hoehenprofile.md#sichtversuch-in-serre) und
[Bedienung](Spielhandbuch.md#durch-die-mulde) beschreiben den Umfang.

## Hang oder Mulde

Startwert 1916, vier Schritte der Spieluhr je Sekunde. Für die Zeitmessung
marschiert nur der Sanitäter. Für den Sichtvergleich steht ein zweiter
unbewaffneter Sanitäter bei (25,16). Erster Kontakt ist der erste Eintrag
des Marschierenden in der gegnerischen Sicht. Start (26,10) und Ziel
(26,21) bleiben beim Seitenwechsel gleich.

| Startseite | Weg | Felder, davon einsehbar | Prognose ohne Kontakt | Ankunft ohne Kontakt | Erster Kontakt mit Posten |
|---|---|---:|---:|---:|---:|
| Alliierte | Hang | 11 / 9 | 7,75 s | 7,75 s | 1 s |
| Alliierte | Mulde über (19,16) | 19 / 4 | 20,5 s | 20,5 s | 15 s |
| Deutsches Reich | Hang | 11 / 9 | 7,75 s | 7,75 s | 1 s |
| Deutsches Reich | Mulde über (19,16) | 19 / 4 | 20,5 s | 20,5 s | 15 s |

Bei **KI wählt** gingen beide Seiten mit und ohne Posten durch die Mulde.
Fünf eingesparte Sichtfelder wiegen mit je drei Sekunden den Umweg von
12,75 s auf. Der feste Vergleichspunkt ist öffentlich. Ein zusätzlicher
verborgener Gegner am Zwischenziel änderte die Vorschau nicht. Das ist
eine Wegentscheidung für diese Übung. Die zwölf Referenzläufe für die
adaptive Zugplanung blieben unverändert.

Der Gegenhang unterbricht die Sicht in beiden Richtungen. Auch bei
Ballonaufklärung kann der Scharfschütze nicht durch die Kante feuern.
Die entfernte schwere Artillerie konnte nach der Aufklärung einen
Zielauftrag annehmen. Sichtmaske und Einzelabfragen stimmten überein.
Ein gesonderter flacher Testausschnitt prüft Baum, Haus und Ruine.
Schneespuren, Sturm und Ermüdung blieben aus. Vor einem Einsatz auf
anderen Karten gelten die [Grenzen der Übertragung](Hoehenprofile.md#grenzen-der-übertragung).

## Verbindung und Lieferung

Je Seite ein Pionier, ein Infanterietrupp und ein Feldgeschütz. In allen
vier Vergleichen bleibt B neutral. Nach 12 s ist der Graben offen. In
drei Läufen folgt sofort der Einsturz. Ein Schuss kostet in jedem Fall
zwei der 24 vorhandenen Einheiten. Die reguläre Lieferung bringt bei
neutralen Zonen acht Einheiten bis höchstens 32.

| Verlauf, auf beiden Seiten gleich | Eingang | Vorrat bei 30 s | Vorrat nach Eingang | Beobachtung / Eingang der ersten Meldung |
|---|---:|---:|---:|---:|
| Frei | 30 s | 30 | 30 | 15 / 15 s |
| Unterbrochen, Reparatur ab 40 s | 46 s | 22 | 30 | 15 / 23 s |
| Umleitung | 40 s | 22 | 30 | 15 / 23 s |
| Reparatur ab 23 s | 30 s | 30 | 30 | 15 / 23 s |

Die Sperre verhindert keine Schüsse aus dem Vorrat. Bei einer offenen
Strecke gilt die [übliche Munitionsregel](Spielhandbuch.md#artilleriemunition).
In einem zusätzlichen Lauf verschüttete eine Granate die mittlere Stelle.
Eine nach Fälligkeit gewählte Umleitung brauchte ab dem Befehl zehn
Sekunden. Eine inzwischen eroberte Zone zählte bei Eingang mit.

Ein direkter Befehl an den arbeitenden Pionier wurde bestätigt und
brachte ihn trotz Seitenwechsel nach B. Der abgebrochene Aushub endete
ohne nachträgliche Freigabe. Ein veralteter Plan wurde abgewiesen.
Eine fremde Einheit außerhalb der Sicht änderte weder Baustellen noch
Umleitungsweg.

## Wege und Verbindung ohne Fenster prüfen

```sh
./pruefen.sh
dotnet Checks/bin/Release/net10.0/Checks.dll --mulde
dotnet Checks/bin/Release/net10.0/Checks.dll --verbindung
python3 build.py macos
app=build/Redoubt.app/Contents/MacOS/Redoubt
"$app" --headless -- --muldenprobe
"$app" --headless -- --walzentest
"$app" --headless -- --pakettest
"$app" --headless -- --serretest
```

Der normale Export prüft Bedienung und Spielzustand mit dem
Standardtreiber für den fensterlosen Betrieb. Für die Bildkontrolle
auf dem M2 Pro lief eine [separate Metal-Testkopie](#messung-wiederholen)
mit den gleichen Spieldaten und Forward+. In Schritt 4 `--serretest`
durch `--muldenprobe` ersetzen. Die Bilder bei 1024 × 640 und 3456 × 2168
zeigen in der Übersicht und bei Zoom 10 den gelben Hangweg, den
türkisfarbenen Umweg, die rote Sichtgrenze und beide Endpunkte.
Geprüft wurden auch die Anschlüsse vor Bestätigung und die Meldung
während der Umleitung. Bei 1280 × 800 liefen `--startbildtest`,
`--freie-uebung` (28 Starts) und `--sommetest` (11 von 15 Sternen).
Ein sichtbarer Fensterwechsel und eine Befragung waren nicht Teil der Prüfung.

# Serre im Spieltest und Feuerwalze

**Technische Abnahme vom 21. Dezember 2026.** Alle folgenden Läufe wurden
ohne sichtbares Fenster gesteuert. Die [freiwilligen Partien und Interviews](Spieltest.md#planwechsel-in-serre)
zu #192 und der Verständlichkeitstest
zu #193 stehen aus.

## Gleiche Eröffnung im KI-Vergleich

Im selben Mac-Export gehen alle drei Züge zum Start auf B. Schwer,
Startwert 1916, F2 „Unterstützt“, gelernte Zielwahl aus. A verwendet
die feste Zugverteilung aus `9e9e389`, B die adaptive Planung.
Jede Kombination lief zweimal einschließlich Neustart. Jede Wiederholung
stimmte mit ihrem ersten Lauf in Befehlen, Besitzwechseln, Zeiten und
Verlusten überein. Alle acht JSON-Protokolle aus dem Mac-Export waren
inhaltlich gleich mit denen aus dem Godot-Projekt.

| Startseite | KI | B erstmals selbst gehalten | Längste Haltezeit | Ausfälle von 39 | Ergebnis | Sterne |
| --- | --- | ---: | ---: | ---: | --- | ---: |
| Britisch | A | 49,25 s | 30 s | 14 | Sieg nach 79 s | 2 |
| Britisch | B | nie | 0 s | 33 | Niederlage nach 300 s | 0 |
| Deutsch | A | 28,25 s | 30 s | 8 | Sieg nach 58 s | 2 |
| Deutsch | B | 45,75 s | 30 s | 17 | Sieg nach 75,5 s | 2 |

Es traf kein Ersatz ein. Die CSV-Prüfung konnte alle acht Ergebnisse
aus den öffentlichen Wechseln nachvollziehen. 20 vorhandene Aufzeichnungen
der Grabenherrschaft ergeben dieselbe CSV wie zuvor. Der reguläre
`--serretest` ergab dieselben zwölf Zeilen wie [#191](#besitz-und-abrechnung).
Die Unterschiede oben betreffen eine einzige programmierte Eröffnung.
Sie sagen nichts darüber aus, ob jemand eine Änderung erkannt oder
bewusst auf einen neuen Befehl verzichtet hat.

## Railway Hollow mit einem Zug

Der [freie Versuch](Spielhandbuch.md#feuerwalze-in-serre) verwendet je
Startseite dieselbe Aufstellung für drei Wege. Acht Fußtrupps einschließlich
Offizier gegen drei im Graben und ein MG. Die Startseite erteilt dem
ganzen Zug einmal „B einnehmen“. Direkt geschieht das bei 0 s ohne
Artillerie. In den anderen Läufen feuern zwei Feldhaubitzen ab 5 s
alle 2,5 s auf die nächste Linie in Richtung B. Der Zug folgt bei
7,5 s oder wartet hinter den Sandsäcken bis 15,5 s, einen Takt nach
dem letzten Einschlag. Bei 45 s folgt für alle verbliebenen Angreifer
der Rückzugsbefehl. Beobachtungsende ist bei 60 s. Jeder Lauf wurde
mit Startwert 1916 wiederholt.

| Angriff | Vorgehen | Erste Ankunft in B | Ausfälle | Artilleriemunition | Erholung |
| --- | --- | ---: | ---: | ---: | ---: |
| Britisch | Direkt | 12 s | 7 / 1 | 0 / 0 | 2 / 6 s |
| Britisch | Abwarten | keine | 3 / 1 | 16 / 0 | 6 / 6 s |
| Britisch | Folgen | 17,5 s | 4 / 3 | 16 / 0 | 6 s / entfällt |
| Deutsch | Direkt | keine | 5 / 2 | 0 / 0 | 6 / 3,25 s |
| Deutsch | Abwarten | 24,5 s | 4 / 1 | 16 / 0 | 6 / 6 s |
| Deutsch | Folgen | 14,5 s | 2 / 3 | 16 / 0 | 6 s / entfällt |

Paare nennen zuerst die Angreifer, dann die Verteidiger. Letztere sind
ab 0 s in B. Ankunft bedeutet das erste Betreten durch einen lebenden
Trupp. Der Besitz erfordert danach noch die reguläre Einnahme.
Ausfälle betreffen nur Fußtrupps. Die Munitionsspalte summiert die Schüsse
vor der Nachlieferung. Erholung misst unter den betroffenen Überlebenden
die längste Zeit vom jeweils letzten Druckereignis bis null. Bei beiden
Folgeläufen überlebte kein verteidigender Fußtrupp. Allein schneller
anzukommen half im britischen Direktlauf wenig. Sieben von acht Trupps
fielen aus. Eine allgemeine Empfehlung lässt sich daraus nicht ableiten.

**Getrennte Einflüsse.** Im isolierten Test erzeugt eine Salve ohne
Treffer 6 Druckpunkte auf freiem Feld, 4 in Deckung, 5 beim eigenen
Offizier und 3 mit beidem. Im Freien ergeben sich bei einem Treffer 8,
bei einem nahen Ausfall ohne eigenen Treffer 10. Zwei nahe Salven ohne Treffer ergeben 12. Nach
2,25 s Ruhe ist der Wert unter 8, nach 4 s bei null. Unter anhaltendem
Feuer schießt ein Infanterietrupp nach Takt 1 wieder in Takt 9,
in der gewöhnlichen Übung in Takt 5. Weitere Prüfungen decken Treffer
durch eigene Artillerie, Druck ohne Verwundung, Rauch, Widerruf vor
Feuerbeginn, laufende Geschosse, Richtungswechsel, Munitionsmangel,
Feuerstopp, Einzelbefehl und Rückzug ab.

**Getrennter Blick auf die Gegnerplanung aus #183.**
Der Prüfer übergibt jede Spielsekunde nur die sichtbaren Kontakte der
Verteidigung an den Planer auf Schwer. Die drei eigenen Kampagnenzüge
bleiben an ihren Startpositionen, alle Gräben neutral. Kein empfohlener
Befehl wird ausgeführt. Damit entfällt das öffentliche Einnahmesignal.
Gemessen wird der erste sichtbare Angriffskontakt bei B und der erste
Vorschlag für mindestens zwei Züge nach B, jeweils ab Partiebeginn.

| Angriff | Direkt | Abwarten | Folgen |
| --- | ---: | ---: | ---: |
| Britisch | 4 / 5 s | 21 / 22 s | 18 / 22 s |
| Deutsch | 4 / 4 s | 21 / 24 s | 12 / 13 s |

Beim britischen Folgen vergingen ab Marschbeginn 10,5 s bis zur
ersten Sichtmeldung, beim deutschen 4,5 s. Rauch, Laufwege und
Ausfälle wirken zusammen. Für eine Kampagnenentscheidung fehlen noch
die Rückwirkungen tatsächlich entsandter Züge und das Spielerurteil.
Die Kampagne selbst verwendet weder Feuerwalze noch Niederhalten.

## Serre-Versuche ohne Fenster wiederholen

Nach `./pruefen.sh` und dem macOS-Export einen leeren Ordner im
App-Container verwenden.

```sh
dotnet Checks/bin/Release/net10.0/Checks.dll --feuerwalze
python3 -B -m unittest Checks.test_spieltest
app=build/Redoubt.app/Contents/MacOS/Redoubt
ziel="$HOME/Library/Containers/org.redoubt.game/Data/Pruefungen/Automatik"
"$app" --headless -- --serre-probe --spieltest="$ziel"
python3 docs/spieltest.py --abnahme --serre "$ziel"
"$app" --headless -- --walzentest
"$app" --headless -- --pakettest
"$app" --headless -- --serretest
```

Zusätzlich lief `--walzentest --bildtest` auf der
[fensterlosen Metal-Testkopie](#messung-wiederholen) mit Forward+
bei 1024 × 640 (`--klein`) und 3456 × 2168. Beide Seiten durchliefen
Vorschau, Countdown, Abbruch, Marsch auf B, F3 und Neustart.
Bei 1280 × 800 erreichte `--startbildtest` die Feuerwalze über das
Hauptmenü. `--freie-uebung` bestand mit 24 Starts einschließlich
beider Angriffsrichtungen. `--sommetest` erreichte 11 von 15 Sternen.
Ein echter macOS-Fensterwechsel war kein Teil des Versuchs.

# Serre · Haltezeit und macOS-Export · 21. Dezember 2026

**In allen zwölf Partien stimmten Spielkern und Export überein.**
Die [Partieprotokolle](Serre-191-Partien.csv) enthalten fünf Siege und
sieben Niederlagen. Die Prüfung zu #190
und #191 lief ohne Fenster.
Zum Einsatz kamen ein Apple M2 Pro mit macOS 27.3 (26C62), Godot 4.8 .NET
(`6b1d9928d`) und das .NET SDK 10.0.405. Die reguläre signierte App lief
mit `--headless`. Für die Bilder und Zeitmessungen renderte eine getrennte
Testkopie mit Metal 4.0 und Forward+ in den Bildspeicher. Die Präsentation
am Bildschirm, VSync und der Wechsel zwischen macOS-Schreibtischen sind
damit nicht geprüft.

## Besitz und Abrechnung

`--serre` und der Export mit `--serretest` bewegen auf beiden Seiten
Infanterie an den Enden des Grabens. In diesen festen Lagen ruht der
Gegnerplaner. Bewegung, Besetzung und Wertung laufen im normalen Spielkern.
Ein Takt dauert 0,25 Sekunden. Die Einnahme zählt als erster Haltetakt.

| Lage | Beobachtung auf beiden Seiten |
| --- | --- |
| Referenz mit Startwert 1926 | B gehört dem Spieler ab 153,75 s. Ab 159,25 s ist B leer. Der 120. Haltetakt bringt bei 183,5 s den Sieg. |
| Gegenwehr und Abbruch | Beide Seiten im Graben blockieren die Einnahme. Nach dem eigenen Abzug beginnt der Gegner. Bricht er nach 15 Takten ab, läuft die Haltezeit weiter. |
| Rückeroberung | Nach 39 Takten fehlen dem Gegner 0,25 s. Erst der 40. Takt beendet den Besitz. Die längste eigene Serie bleibt mit 15,25 s erhalten. |
| Beide Uhren enden gleichzeitig | Bei 119 Haltetakten und 39 gegnerischen Einnahmetakten wechselt zuerst der Besitz. Die Partie geht weiter. |
| 300-Sekunden-Frist | Übernahme bei 270,25 s reicht zum Sieg im letzten Takt. Bei 270,5 s bleiben nur 119 Takte. |

Die Verlustrechnung folgt den Kennungen der 39 eigenen Starteinheiten
und ihrer ursprünglichen Zugzuordnung. Eine Zugauflösung kostet keine
Einheit. Der Test lässt beide Seiten Pioniere ausbilden und prüft mit
gezielt entfernten Einträgen in der eigenen Sicht den Verlust eines
Starttrupps und eines Ersatztrupps. Nur ausgelieferter eigener Ersatz zählt.
Die Missionsleiste liest den öffentlichen Besitz, die öffentliche Einnahme
und eigene Trupps. Das Entfernen aller gegnerischen Kontakte ändert den
Text in keiner Prüflage.

## Export und Bedienung

Startwert 1916, F2 „Unterstützt“, klassische Zielwahl. In Takt null gehen
die Züge 1, 2 und 3 über ihre Offiziere nach B. Der Export bekommt
Rechtsklicks auf die Raute. Der Kern bekommt den entsprechenden
Einnahmeauftrag. Nach „Neu starten“ läuft jede Kombination ohne Befehle
bis zur Niederlage bei 300 s. Gespeicherte Bestwerte der ersten drei
Missionen, die Freischaltung von Pozières und die Serre-Sterne blieben
beim erneuten Laden erhalten. Dafür nutzt der Test eine eigene, temporäre
Kampagnendatei.

| Spielerseite | Gegner | Entscheidung mit Angriff | Sterne | Verluste von 39 |
| --- | --- | ---: | ---: | ---: |
| Alliierte | Leicht | Sieg nach 69,5 s | 2 | 12 |
| Alliierte | Normal | Sieg nach 68,5 s | 2 | 19 |
| Alliierte | Schwer | Niederlage nach 300 s | 0 | 33 |
| Deutsches Reich | Leicht | Sieg nach 79,25 s | 2 | 19 |
| Deutsches Reich | Normal | Sieg nach 58 s | 2 | 17 |
| Deutsches Reich | Schwer | Sieg nach 75,5 s | 2 | 17 |

Die zwölf Zeilen mit `SERRE-LAUF` waren bytegleich. Die CSV nennt die
Befehle mit Takt und Zugnummer. `84:1B` schickt Zug 1 in Takt 84 nach B,
`0:1R45/17` weist ihm zu Beginn die Position (45, 17) zu. Der Prüfer
liest geänderte KI-Zugaufträge nach dem Schritt aus der Gegensicht.
Diese Daten bleiben im Prüfprotokoll. Die Spalte „Besitzwechsel“ erfasst
alle drei Gräben nach jedem Takt.

```sh
./pruefen.sh
python3 build.py macos
app=build/Redoubt.app/Contents/MacOS/Redoubt
"$app" --headless -- --pakettest
dotnet Checks/bin/Release/net10.0/Checks.dll --serre-abnahme > kern.log
"$app" --headless -- --serretest > export.log
grep '^SERRE-LAUF ' export.log | diff -u kern.log -
```

- Auf beiden Seiten ließen sich alle F2-Stufen über das Menü einstellen.
  In 16 Kombinationen aus Seite, Stufe und Modelloption überstand der
  Einzelhalt einen Zugauftrag. Die beiden anderen eigenen Züge blieben
  ohne Befehl. Nur auf Stufe 4 erhielt ein abgetrennter eigener Trupp
  selbstständig ein Ziel.
- Die ausgelieferte App enthält keine Gewichte. Mit eingeschalteter Option
  meldete sie „Kein Modell enthalten“ und spielte auf allen Stufen identisch
  zur klassischen KI. Eine separate Testkopie enthielt die lokalen
  CPU-Modelle `f9580b28` für den Gegner und `993dc782` für Stufe 4.
  Mit einem freien Trupp je Seite gab es bei eingeschalteter Option
  pro Seite vier Auswertungen auf den Stufen 1 bis 3 und acht auf Stufe 4.
- Bilder und Eingaben bei 1024 × 640 und im Vollbildformat 3456 × 2168,
  jeweils mit beiden Seiten auf Schwer, bei Zoom 10 und in der Übersicht.
  Alle 24 Rechtsklicks auf B in Kopfzeile, Spielfeld und Minikarte führten
  zum richtigen Zugauftrag. Bei der gestaffelten Eröffnung nach 1, 2 und
  3 Sekunden zeigten die [beiden Uhren](screenshots/spiel/serre-haltezeit.png)
  8,5 s eigenen Besitz und 9,75 s bis zum Verlust. Karte und Leiste zeigen
  nun dieselbe Restzeit. Die alliierte Niederlage nannte 18 s als längste
  Haltezeit und 33 Verluste. Der deutsche Sieg brachte drei Sterne bei
  15 Verlusten.
- Der zusätzliche Somme-Bedientest erreichte 11 von 15 Sternen über
  alle fünf Missionen. Im ersten Versuch fehlten die Audioquellen, weil
  das Spiel sie im Headless-Modus ausspart. Für `--sommetest` mit einem
  aktiven Renderer mischt der stumme Treiber jetzt auch den Raumklang.
  Stereorichtung, Entfernung, Stimmen und Kampagnenablauf bestanden.

## Vergleich der anderen Spielarten mit `9e9e389`

| Prüfung | Ergebnis |
| --- | --- |
| `--sommetest` | Nur Serre änderte sich. Alliierte von 78 s und zwei Sternen auf 99,25 s und drei Sterne. Deutsches Reich von 57,75 s auf 74,75 s bei zwei Sternen. |
| `--wechsel 12` | Identisch über 96 Durchläufe, 13.447 Eingaben und 67.136 Schritte. |
| `--liga 10`, `--spiegel 40`, `--autonomie 20` | Nach der unten beschriebenen Korrektur je 240 abgeschlossene Partien. Jede Zeile stimmt mit der korrigierten Kontrolle überein. |
| `--winter-serie`, `--netzwerk` | Identische Ausgaben für 144 Winterpartien und den Netzwerktest einschließlich aller drei Serre-Spielarten. |
| `--uebungsheft`, `--zuege` | Identische Ausgaben. Zusätzlich prüft `--serre` Führungswechsel, freie Übung und Grabenduell mit beiden Seiten ohne Kampagnenplaner. |

Die unveränderte Ausgangsversion brach in allen drei langen Serien mit
„Zu wenig Nachschub“ ab. Bei Beaumont-Hamel mit Gräben, Startwert 1917,
Normal gegen Leicht, bezahlte Gold in Takt 480 einen Ersatzoffizier.
Der Planer hielt noch 182 Punkte für verfügbar und versuchte, für 150
einen Flugplatz zu bauen. Tatsächlich blieben 82. Nach einer erfolgreichen
Ersatzbestellung liest er jetzt den Bestand neu. Ein fester Test wiederholt
diesen Ablauf. Für den Vergleich erhielt eine getrennte Kopie von
`9e9e389` ausschließlich diese Korrektur.

## Zeitmessung mit Metal und Forward+

[Alle 2.880 Bilder](Serre-191-Bildzeiten.csv) bei 1920 × 1200, Alliierte
auf Schwer, Startwert 1916, je 39 Einheiten. Die Züge 1 bis 3 erhalten
in den Takten 4, 8 und 12 den Auftrag für B. Die protokollierten
Kameratransformationen stimmten für jedes Paar überein. Start zeigt
Zug 2 bei Zoom 10, Karte die Übersicht bei 63,72, B den Kampf bei Zoom 10.
Start und Karte laufen von Takt 0 bis 120, B von 96 bis 216.

Alle Zeiten in Millisekunden als **Median / P95 / P99** nach 60
Aufwärmbildern ohne Zeitschritt. Ein Prozess je Szene und Stand, vier
Bilder pro Viertelsekundenschritt. Die Planung umfasst 30 Aufrufe von
`BattlePlanner.Play`, der Schritt 120 Aufrufe von `AdvanceTurn` einschließlich
Planung. Die Nullen der jeweils übrigen Bilder sind ausgelassen. Bei 30
Planungen ist P99 der Höchstwert. Die Bildzeit umfasst 480 Intervalle bis
`FramePostDraw`. Die GPU-Spalte summiert die von Godot gemessenen
Viewport-Zeiten. Sie ist getrennt von der Bildzeit zu lesen.

| Kamera | Stand | KI-Planung | Schritt | Bild | GPU |
| --- | --- | ---: | ---: | ---: | ---: |
| Start | 9e9e389 | 0,30 / 5,74 / 26,13 | 5,91 / 8,76 / 11,66 | 8,88 / 18,40 / 23,23 | 6,95 / 7,81 / 7,91 |
| Start | Neu | 0,46 / 6,91 / 7,30 | 6,33 / 9,39 / 14,12 | 9,26 / 19,60 / 25,32 | 7,00 / 7,89 / 8,12 |
| Karte | 9e9e389 | 0,31 / 6,01 / 25,42 | 5,86 / 8,96 / 12,62 | 14,19 / 23,71 / 28,71 | 11,13 / 12,06 / 12,41 |
| Karte | Neu | 0,47 / 7,31 / 7,57 | 6,40 / 9,57 / 17,67 | 14,87 / 26,18 / 31,64 | 11,86 / 12,96 / 13,39 |
| B | 9e9e389 | 0,36 / 5,69 / 8,44 | 3,45 / 6,81 / 10,02 | 9,52 / 17,21 / 21,06 | 7,44 / 8,37 / 8,50 |
| B | Neu | 0,41 / 7,18 / 12,18 | 3,51 / 8,71 / 13,65 | 10,67 / 19,96 / 25,33 | 7,95 / 8,93 / 9,35 |

Der erste Schritt kostete im Zwischenstand bei Zoom 10 ein Bild von
121,23 ms. Jetzt laufen zwei Schritte in einer getrennten Partie beim
ersten Laden von Serre. Die Einweisung zeigt die Befehlsleiste eines
Offiziers. „Losspielen“ entfernt diese Auswahl. Die Vorbereitung verlagert
Arbeit in die Ladezeit. Beim ersten Schritt sank die Bildzeit von 97,65 ms
in der Ausgangsversion auf 46,12 ms, beim ersten gezeichneten Zugauftrag
von 73,40 auf 25,32 ms. Im Kampf bei B stieg P99 der Bildzeit um 4,27 ms.
Der teuerste Planungstakt dort benötigte 12,18 ms, das längste Bild
31,29 ms. In der Übersicht dauerte Bild 343 einmal 63,47 ms. In diesem
Schritt lief keine KI-Planung. In einem weiteren Durchlauf mit derselben Kamera
und denselben Befehlen dauerte das Bild 29,93 ms. Die einzelne Spitze
bleibt in der Messreihe. Die Ergebnisse gelten für diese Folge und dieses Gerät.

### Messung wiederholen

1. Godot `6b1d9928d` mit `git archive` in ein eigenes Verzeichnis entpacken.
   `python3 Checks/serre_metal.py <Godot-Kopie>` ergänzt den fensterlosen
   Display-Server um Metal ohne Ausgabefläche. Die Testvorlage mit
   `scons platform=macos target=template_release arch=arm64 module_mono_enabled=yes metal=yes vulkan=no opengl3=no angle=no accesskit=no lto=none optimize=speed -j8`
   bauen.
2. Für den Bildtest die reguläre App kopieren. Für die Zeitmessung je
   Stand ein separates Archiv von Redoubt mit `python3 Checks/serre_profile.py <Redoubt-Kopie>`
   instrumentieren und darin `python3 build.py macos` ausführen. Die
   Instrumentierung ersetzt nur in diesen Kopien den Aufruf des Pakettests.
3. In jeder Testkopie ausschließlich `Contents/MacOS/Redoubt` durch
   `godot.macos.template_release.arm64.mono` ersetzen. Mit
   `codesign --force --sign - --options runtime --entitlements Game/Redoubt.entitlements.plist <Test.app>`
   signieren. Alle Aufrufe beginnen mit `--headless --rendering-method forward_plus --rendering-driver metal`.
4. Bildtest mit `--resolution 1024x640 -- --serretest --bildtest --klein`
   oder `--fullscreen --resolution 3456x2168 -- --serretest --bildtest`.
   Optional legt `--aufnahme=<Ordner>` die Bilder im App-Container ab.
   Der Somme-Bedientest läuft mit `--resolution 1280x800 -- --sommetest --fensterstart --randlos=1280x800`.
   Für die Messung je Kamera `--windowed --resolution 1920x1200 -- --pakettest --kamera=Start`
   ausführen und für `Karte` und `B` wiederholen.

# Serre · Folgeangriffe und Gegnerstufen · 21. Dezember 2026

**Mit der gestaffelten B-Eröffnung auf Schwer gewann die Spielerseite
83 von 200 Referenzpartien und 78 von 200 unabhängigen Partien.**
Mit der festen Zugverteilung aus [#184](Serre-184.csv)
waren es 189 und 186. Das Prüfziel aus #189
ist für beide Seiten gegenüber dieser Ausgangslage erreicht.
Die Ergebnisse messen die angegebenen Befehlsfolgen. Eine menschliche
Siegquote lässt sich daraus nicht ableiten.

| Serie und Spielerseite | Spielersiege fest | Nach #187 | Jetzt | Zuwachs an KI-Siegen gegenüber fest in Prozentpunkten mit 95-%-Intervall |
| --- | ---: | ---: | ---: | ---: |
| Referenz · Alliierte | 89/100 | 2/100 | 26/100 | +63 [56, 69] |
| Referenz · Deutsches Reich | 100/100 | 62/100 | 57/100 | +43 [36, 50] |
| Unabhängig · Alliierte | 86/100 | 3/100 | 25/100 | +61 [55, 68] |
| Unabhängig · Deutsches Reich | 100/100 | 65/100 | 53/100 | +47 [40, 54] |

**Gegenüber dem Zwischenstand #187 verschiebt sich die Stärke.**
In der unabhängigen Serie gewinnt die deutsche KI gegen die Alliierten
22 Prozentpunkte seltener [−27, −17], die alliierte KI gegen das Deutsche
Reich 12 Punkte häufiger [4, 21]. Der Abstand der Spielerseiten sinkt
von 62 auf 28 Punkte. Über alle sechs Pläne auf Schwer gewinnen Spieler
bei beiden Ständen jeweils 175 von 400 Partien. Der große Fortschritt
gegenüber der festen Verteilung umfasst auch die Zugplanung aus #186
und #187. Die Wirkung der Vorgeschichte prüft ein [getrennter Versuch](#wiederholte-angriffe-und-finte).

Der Zeitvorsprung an B erklärt einen Teil des Unterschieds. In den
100 unabhängigen BBB-Partien der Alliierten erreichte die deutsche KI
B jedes Mal zuerst und übernahm den Graben 82-mal zuerst. Bei deutscher
Spielerseite kam die alliierte KI 49-mal zuerst an und übernahm 51-mal
zuerst. Der erste Einmarsch der KI lag im Median bei Takt 76 bzw. 102.
Die deutsche Spielerseite gewann 47 der 49 Partien mit eigener erster
Übernahme. Bei acht Sekunden Befehlsabstand gelangen ihr keine Siege,
bei einer und zwei Sekunden je 18 von 20.

## Andere Angriffspläne

Spielersiege in der unabhängigen Serie. Pro Zeile entfallen 100 Partien
auf BBB und je 20 auf die anderen fünf Pläne. Die [Bilanz](Serre-189-Bilanz.csv)
enthält für jeden Stand, jede Seite, Stufe und Befehlsfolge zusätzlich
die Verteilung der Sterne, Dauer, Verluste und Befehlswechsel.

| Spielerseite | Stufe | BBB | ABC | Sofort | Reserve | Flanke | Konter | Siege / 200 | Davon drei Sterne |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Alliierte | Leicht | 71 | 3 | 20 | 16 | 20 | 18 | 148 | 16 |
| Alliierte | Normal | 28 | 0 | 20 | 11 | 20 | 9 | 88 | 17 |
| Alliierte | Schwer | 25 | 0 | 11 | 0 | 14 | 0 | 50 | 10 |
| Deutsches Reich | Leicht | 79 | 3 | 20 | 20 | 20 | 16 | 158 | 22 |
| Deutsches Reich | Normal | 74 | 1 | 19 | 15 | 17 | 15 | 141 | 9 |
| Deutsches Reich | Schwer | 53 | 2 | 20 | 16 | 20 | 14 | 125 | 19 |

Auch ohne BBB verteidigt Schwer häufiger erfolgreich als Leicht.
Gegen die Alliierten hält die KI 75 statt 23 von 100 Partien, gegen das
Deutsche Reich 28 statt 21. Eine offene Balancefrage bleibt der deutsche
Sofortangriff. Er gewinnt auf Schwer alle 20 Partien, ebenso der Wechsel
von A nach B. Auf Normal gewinnt das Deutsche Reich bei den fünf
Varianten zusammen 67 Partien, auf Schwer 72.

Die [Protokolle](Serre-189-abschluss-neu.csv) zeigen beim deutschen
Flankenwechsel drei Siege auf Schwer, die auf Normal ausbleiben
(1840019, 1840099, 1840179). In allen drei Fällen schickt Schwer die
Reserve in Takt 76, Normal erst in Takt 80. Dennoch kommt die erste
alliierte Einheit auf Normal jeweils in Takt 111 an, auf Schwer in
112, 120 bzw. 112. Bei 1840099 beginnt der deutsche Einmarsch in Takt
74. Auf Normal stört der alliierte Einmarsch die Einnahme noch, auf
Schwer gehört B ab Takt 113 dem Deutschen Reich. Ein früherer Befehl
garantiert bei geänderter Aufstellung und laufendem Gefecht keine
frühere Ankunft. Die Serie wurde für diese Beobachtung nicht nachjustiert.

**Nachspielbare Siege auf Schwer** mit drei Sternen gelingen den
Alliierten mit Flanke bei 1840038 (Takt 313, 14 Verluste) und Sofort
bei 1840078 (325, 20). Das Deutsche Reich schafft sie mit ABC bei
1840178 (304, 17) und BBB mit einer Sekunde Abstand bei 1840018
(293, 16). Drei Sterne erfordern einen Sieg bis einschließlich Takt
420 und am Ende zusätzlich A oder C.

## Wiederholte Angriffe und Finte

[Der kontrollierte Test](../Checks/SerreHistory.cs) vergleicht denselben
Planer auf Schwer mit und ohne Auswertung abgeschlossener Vorstöße.
Beide erhalten dieselben künstlichen Sichtmeldungen bei Startwert 1916.
Die Züge bewegen sich nach regulären Aufträgen im Spielkern. Die gemeldeten
Angreifer sind keine zusätzlichen Einheiten. Die Messung isoliert die
Bereitschaft der Reserve und erlaubt keine Aussage über gewonnene Gefechte.

Zwei Wellen mit je vier Kontakten nähern sich B in den Takten 0 und 4
sowie 40 und 44. Beim dritten Signal sind zunächst zwei Trupps in
derselben Richtung zu sehen. Nach acht Takten rücken vier vor. Eine
zweite Versuchsreihe verwendet die Takte 100 bis 112 und 180 bis 192
mit längerem Abstand zum dritten Signal. Vor der ersten unterschiedlichen
Reserveentscheidung sind die Positionen beider Läufe gleich.

| Spielerseite | Drittes Signal in Takt | Erster Reservetrupp in B ohne Vorgeschichte | Mit Vorgeschichte |
| --- | --- | --- | --- |
| Alliierte | 80, 88, 96, 104, 276 | 11, 3, 0, 0, 0 | 5, 0, 0, 4, 0 |
| Deutsches Reich | 80, 88, 96, 104, 276 | 27, 34, 29, 20, 0 | 23, 22, 15, 7, 0 |

Die Werte zählen Takte ab Signal. Vier Takte ergeben eine Sekunde.
Null bedeutet, dass bereits ein einsatzfähiger Trupp in B steht.
Der Test gibt zusätzlich die erste Ankunft eines beim Signal noch
außerhalb stehenden Trupps aus. Ein leeres Feld bedeutet keine solche
Ankunft im 48-Takte-Fenster. Bei 276 waren auf beiden Seiten schon
Trupps vor Ort. Nur ohne Auswertung der Vorgeschichte gegen die
Alliierten kam noch ein weiterer Trupp nach neun Takten an.

- Mit Vorgeschichte rückt der Posten von vier auf drei Felder hinter B.
  Der Auftrag für B kommt in allen zehn Vergleichen sofort statt nach
  zwei Sekunden. Beide Varianten decken B stets innerhalb von 40 Takten.
  Bei Signal 104 gegen die Alliierten braucht die vorgezogene Reserve
  vier Takte länger bis zur ersten Präsenz.
- Bei der Finte in Takt 276 folgt einem einzelnen Späher an B ab 280
  ein Angriff mit vier Kontakten auf die freie Flanke. In allen vier
  Läufen deckt ein Zug die neue Flanke. Es gibt keinen Fehlalarm
  (zusätzlicher Einnahmeauftrag für B) und keinen kurzen Rückwechsel.
  Das vorsorgliche Vorziehen des Sammelpunkts kostet trotzdem einen Weg.
- In den vier frühen Versuchen je Seite gibt es ohne Vorgeschichte
  sieben, mit ihr acht Rückwechsel binnen acht Sekunden. Jeder fällt
  auf eine neue Angriffsmeldung für B. Ohne neuen Anlass gab es keinen.
  In den späten Versuchen gab es keine kurzen Rückwechsel.
- Bei identischer aktueller Sicht lösen zwei abgeschlossene Anmärsche
  eine andere Entscheidung aus als einer. Unterschiede in verborgenen
  Zielen ändern den Auftrag nicht. Kurze Sichtlücken, Richtung, Stärke,
  Verfall, Seitenwechsel, Neustart und Zeitdruck prüft `--serre` getrennt.
  Bei drei stehenden Kontakten schickt nur Schwer einen zweiten Zug.
  Bei laufender gegnerischer Einnahme tun das Normal und Schwer.

Der [Führungsausfall](../Checks/SerreEngagement.cs) wird jetzt mit
Startwert 1916 geprüft. Bei 1917 überlebte der erste zur Sicherung von B
entsandte deutsche Offizier. Mit 1916 fiel er in Takt 149, der alliierte
in 130. Der historische Vergleich aus #187 bleibt bei 1917.

## Stufenvergleich wiederholen

Der [Prüflauf](../Checks/SerreBalance.cs) verwendet dieselben
Kampagnenregeln, 39 Starteinheiten pro Seite, klassische Zielwahl,
F2 Unterstützt und Flexibel. B muss innerhalb von 300 Sekunden für
30 Sekunden gehalten werden. Sicht, Startaufstellung, Ressourcen,
Trefferwerte und Wertung bleiben gleich. Nur die KI der Kampagnenmission
Serre erhält die [neuen Regeln](Erweiterungen.md#wiederholte-vorstöße-auf-schwer).
Die Planung läuft weiter alle 16, 8 bzw. 4 Takte auf Leicht, Normal
bzw. Schwer.

| Plan | Befehle in Simulationstakten |
| --- | --- |
| BBB | Zug 1, 2 und 3 bei d, 2d und 3d nach B. Für d gelten 4, 8, 12, 20 und 32 Takte. |
| ABC | Zug 1 bei 4 nach A, 2 bei 8 nach B, 3 bei 12 nach C. |
| Sofort | Alle drei Züge bei 0 nach B. |
| Reserve | Züge 1 und 2 bei 0 nach B, Zug 3 bei 64 nach B. |
| Flanke | Zug 1 bei 0 nach A, Züge 2 und 3 bei 0 nach B. Zug 1 bei 64 nach B umleiten. |
| Konter | Züge 1 und 2 bei 0 nach B. Nach dem eigenen Einmarsch Zug 3 nach B schicken, sobald der Gegner die Einnahme beginnt, B umkämpft ist oder zwei sichtbare einnahmefähige Gegner höchstens sechs Felder von der Mitte entfernt sind. |

Konter verwendet nur die Spielersicht. Die Bedingung für Zug 3 blieb
beim neuen Stand zehnmal aus. In diesen zehn alliierten Partien auf
Schwer erreichte die Spitze B nie. Alle Partien zählen, die Simulation
bricht bei einem abgelehnten Befehl ab.

| Spielkern | 200 Referenzpartien | 1.200 unabhängige Partien |
| --- | --- | --- |
| Fest mit Beobachter aus #185 (`b6f7ab79b3c2`) | [CSV](Serre-189-referenz-fest.csv) | [CSV](Serre-189-abschluss-fest.csv) |
| Zwischenstand #187 (`3ee013151075`) | [CSV](Serre-189-referenz-187.csv) | [CSV](Serre-189-abschluss-187.csv) |
| Neu, vor dem Abschlusstest festgeschrieben (`564a0d1f0dd7`) | [CSV](Serre-189-referenz-neu.csv) | [CSV](Serre-189-abschluss-neu.csv) |

Die Referenz enthält nur BBB auf Schwer mit den Startwerten 1916 bis
1935. Auf dem festen Stand entsprechen Sterne, Verluste und Endtakt
aller 200 Partien der [alten Messreihe](Serre-184.csv). Dasselbe gilt
für [#187](Serre-187-Serie.csv) und den Zwischenstand. Die Abstimmung
verwendete in der Stufenprobe 1916, 1917, 1924 und 1931. Erst nach
Festlegung der KI und Befehlsfolgen wurden die für #189 reservierten
Paare `1840018 + 20*k` und `1840019 + 20*k` mit k von 0 bis 9 gespielt.
Pro Startwert ergeben zwei Spielerseiten, drei Stufen und zehn Abläufe
60 Partien je Stand. Ein zweiter Durchlauf mit dem neuen Spielkern
ergab für alle 1.400 Partien bytegleiche CSV-Dateien.

- `Blue` sind die Alliierten, `Gold` das Deutsche Reich. `Abstand` steht
  in Sekunden, die übrigen Zeitpunkte der Rohdaten in Takten.
  `SpielerInB` und `KIInB` sind der erste Einmarsch laut öffentlicher
  Einnahme oder Gegenwehr. Leere Felder bedeuten kein Ereignis.
  `BesitzB` nennt die vollständigen Übernahmen. Die Mittelwerte für
  Zeit und Verluste der 39 eigenen Starteinheiten schließen Niederlagen ein.
- `KIPlan` erfasst die Zugaufträge nach dem Planungsschritt. Etwa
  `80:2B:1/35/7` bedeutet in Takt 80 Zug 2 nach B bei einem sichtbaren
  Trupp, 35 Punkten Druck und sieben Einnahmetakten an B. R bezeichnet
  den Reserveposten mit Koordinaten. `KIWechsel` zählt Änderungen je
  Zugnummer einschließlich Ortswechsel der Reserve, ohne Erstauftrag.
- Als Hinweise auf Fehlentscheidungen zählen Rückwechsel zum vorigen
  Ziel innerhalb von acht Sekunden (`KurzZurueck`) und beginnende
  Phasen einer Spielereinnahme ohne geführten Zugauftrag, freien
  Truppauftrag oder anwesenden Trupp der KI an B (`OhneSchutz`).
  Das sind Summen. Ausfälle können eine Lücke unvermeidbar machen.
  Beim einzigen kurzen Rückwechsel der neuen KI auf Schwer in der
  unabhängigen Serie (1840119, Gold, BBB, 5 s) lagen in Takt 800 drei
  frische Kontakte vor. In Takt 788 waren es null.
- In der Bilanz geben die Zeilen `fest` und `187` jeweils den Gewinn
  der neuen KI gegenüber diesem Stand in Prozentpunkten an. Für das
  gepaarte 95-%-Intervall werden je Serie 10.000-mal 20 Startwerte mit
  Zurücklegen gezogen (`random.Random(426)`). Jeder Startwert behält
  beide Seiten, alle Stufen, Stände und Befehlsabstände. Die sortierten
  Differenzen an Rang 250 und 9.750 ergeben die Grenzen. Das Prüfziel
  gilt für BBB auf Schwer gegenüber der festen KI je Spielerseite.
  Weitere Intervalle sind beschreibend.

Auf macOS mit .NET 10, Python 3 und der Git-Historie im Projektordner
ausführen. Das [Skript](../Checks/serre.py) baut den jeweiligen Spielkern
mit demselben Prüfprogramm in einem temporären Verzeichnis und räumt
es danach auf. `compare` prüft die gespeicherten Reihen auch ohne neue
Simulation mit `python3 Checks/serre.py compare docs`.

```sh
dotnet build -c Release Checks
dotnet Checks/bin/Release/net10.0/Checks.dll --serre
export DOTNET_TieredCompilation=0
out=build/serre-189
mkdir -p "$out"
for serie in referenz abschluss; do
    python3 Checks/serre.py run fest "$serie" "$out/Serre-189-$serie-fest.csv"
    python3 Checks/serre.py run 3ee013151075d23263449f810c0d139a1148c4985ffa5594ba18600a40ac0548 "$serie" "$out/Serre-189-$serie-187.csv"
    python3 Checks/serre.py run 564a0d1f0dd790853abaf2b2c86ac582748ce6521aa59deaba41e3163e8af404 "$serie" "$out/Serre-189-$serie-neu.csv"
done
python3 Checks/serre.py compare "$out" > "$out/Serre-189-Bilanz.csv"
cmp docs/Serre-189-Bilanz.csv "$out/Serre-189-Bilanz.csv"
```

# Serre · Zugverteilung und Reserve · 21. Dezember 2026

Auf Stand 47b9e9d
gewann die Spielerseite mit drei gestaffelten Aufträgen auf B **64 von
200 Partien** auf Schwer. Mit der festen Verteilung waren es 189.
Die [neue Messreihe](Serre-187-Serie.csv) wiederholt die
[Referenz aus #184](Serre-184.csv) mit denselben Startwerten,
Aufstellungen, Zeitabständen und Wertungsregeln. Alle 1.200 Befehle
pro Serie wurden bestätigt. Beide Durchläufe der neuen Serie ergaben
bytegleiche CSV-Dateien mit jeweils 400 abgeschlossenen Partien.

| Spielerseite | Ziele | Siege vorher | Siege jetzt | Drei Sterne vorher | Drei Sterne jetzt |
| --- | --- | ---: | ---: | ---: | ---: |
| Alliierte | B, B, B | 89/100 | 2/100 | 0 | 0 |
| Deutsches Reich | B, B, B | 100/100 | 62/100 | 0 | 22 |
| Alliierte | A, B, C | 0/100 | 0/100 | 0 | 0 |
| Deutsches Reich | A, B, C | 42/100 | 2/100 | 21 | 2 |

**Der Seitenunterschied ist groß.** Bei der B-Eröffnung nahm der deutsche
Computergegner B in allen 100 Partien zuerst ein, der alliierte in 41.
Auch die Verzögerung zählt. Mit zwei oder drei Sekunden Abstand gewann
die deutsche Spielerseite jeweils 20 von 20 Partien, bei acht Sekunden
keine. Eine erfolgreiche Rückeroberung durch die alliierte KI zeigt die
verteilte Eröffnung mit Startwert 1924 und einer Sekunde Abstand. Das
Deutsche Reich übernahm B in Takt 308, die KI holte B in Takt 391 nach
83 Haltetakten zurück.

Das sind feste Befehlsfolgen. Die Abstimmung in #189
muss die frühen Ankünfte und die Erfolgsaussichten beider Seiten getrennt
untersuchen. Die dafür zurückgelegten Startwerte blieben unberührt.

## Zugaufträge im Vergleich

Der Prüfstand b6f7ab7
enthält die fünf Tests mit der bisherigen KI. Der [neue Lauf](../Checks/SerreEngagement.cs)
verwendet dieselben Spielerbefehle auf Schwer. Alle Zahlen für die
Befehlszeitpunkte sind Simulationstakte, vier Takte ergeben eine Sekunde.
Die Ergebnisspalten nennen die Sterne der Spielerseite vor und nach der
Änderung. Null Sterne bedeuten eine Niederlage.

| Lage | Spielerbefehle und Testaufbau | Alliierte | Deutsches Reich |
| --- | --- | ---: | ---: |
| Früh | Züge 1, 2 und 3 bei 4, 8 und 12 nach B | 2 → 0 | 2 → 2 |
| Verzögert | Zug 1 bei 4 nach A, Züge 2 und 3 bei 88 und 96 nach B | 1 → 0 | 0 → 0 |
| Finte | Zug 1 bei 4 nach A und bei 80 nach B, Züge 2 und 3 bei 84 und 88 nach B | 1 → 0 | 1 → 0 |
| Sperre | Wie Früh, nur im Test sperrt eigener Draht den mittleren KI-Zug ein | 2 → 0 | 2 → 3 |
| Führung | Alle drei Züge bei 0 nach B, Startwert 1917 statt 1916 | 2 → 3 | 2 → 2 |

Das [Befehlsprotokoll](Serre-187.csv) vergleicht die feste und die
adaptive Planung. Jede Zeile nennt einen bestätigten Auftrag der KI.
`Erwartet` ist der geschätzte Ankunftstakt bei Auftragserteilung.
`Ankunft` zählt den ersten einsatzbereiten, zur Einnahme befähigten
Trupp des Zugs im Abschnitt, bei der Reserve den Offizier am Sammelpunkt.
Ein leeres Feld bedeutet, dass bis zum nächsten Auftrag oder dem Ende
der Partie keine Ankunft beobachtet wurde. `AusfallSpitze` dokumentiert
den Verlust des Offiziers, der zuerst den Auftrag für B erhielt. Bei
der festen Verteilung war das Zug 2. `BesitzB` enthält die Wechsel mit
Takt und neuer Seite. Das Endergebnis wiederholt sich je Partie.

- Beim frühen Angriff erreichte die deutsche KI B in Takt 78. Sie
  schickte die Reserve in Takt 92 los, der erste Trupp kam in Takt 101
  an. Die alliierte KI erreichte B in Takt 117. Ihre in Takt 84
  entsandte Reserve kam im Gefecht nicht bis in den Graben.
- Bei der Finte gegen die deutsche KI wechselte Zug 3 in Takt 88 von
  C nach A. In Takt 148 erhielt er den Auftrag für B, wo bereits ein
  Trupp des Zugs stand. Zug 1 folgte aus der Reserve in Takt 168.
- Bei der Sperre blieb B früher ohne Zugauftrag. Jetzt übernahmen
  der deutsche Zug 1 und der alliierte Zug 3 diese Aufgabe. Im Test Führung fiel
  der zuerst für B eingeteilte Offizier im regulären Gefecht auf beiden
  Seiten. Die Spielerseite gewann hier weiterhin beide Partien.

Die [Grenztests](../Checks/SerrePlan.cs) prüfen beide Seiten mit der
regulären Bewegung und Wertung. Ein Einmarsch im 40. Takt störte die
Einnahme. Nach der Übernahme in Takt 40 reichte ein Einmarsch in Takt
120 für die vollständige Rückeroberung in Takt 159. Beim Einmarsch in
Takt 121 gewann die Spielerseite in Takt 159. Dem Computergegner fehlte
ein Takt für die Rückeroberung.

### Vergleich ohne Spielfenster wiederholen

Auf dem jeweiligen Stand im Projektordner ausführen. Die feste Variante
bezeichnet den Ausfall der Spitze in der CSV noch als `Ausfall2`.
Die [Anleitung zur Referenzserie](#messreihe-wiederholen) beschreibt
die Spalten für die 400 Partien.

```sh
mkdir -p build
dotnet build -c Release Checks
checks=Checks/bin/Release/net10.0/Checks.dll
dotnet "$checks" --serre
dotnet "$checks" --serre-einsatz > build/serre-einsatz.csv
dotnet "$checks" --serre-serie > build/serre-serie.csv
```

# Serre · Angriff auf Graben B · 21. Dezember 2026

Auf Stand 9e9e389
gewann die Spielerseite **189 von 200 Partien** mit drei Zugbefehlen auf B.
Mit je einem Zug auf A, B und C gewann sie **42 von 200 Partien**. Alle
42 Siege der verteilten Eröffnung entfielen auf das Deutsche Reich.
Für die spätere Abstimmung der Gegnerstufen beide Seiten getrennt betrachten.
Das sind Simulationen zweier fester Eröffnungen in der Kampagnenmission.
Sie messen keine menschliche Spielstärke.

| Abstand | Alle auf B · Alliierte | Alle auf B · Deutsches Reich | A, B, C · Alliierte | A, B, C · Deutsches Reich |
| --- | ---: | ---: | ---: | ---: |
| 1 s | 20 | 20 | 0 | 15 |
| 2 s | 20 | 20 | 0 | 20 |
| 3 s | 20 | 20 | 0 | 1 |
| 5 s | 20 | 20 | 0 | 3 |
| 8 s | 9 | 20 | 0 | 3 |

Jede Zahl zählt Spielersiege in 20 Partien mit den Startwerten 1916 bis
1935. Auf beiden Seiten beginnen drei Züge mit je 13 Einheiten. Gegner
**Schwer**, klassische Zielwahl, F2 **Unterstützt**, Marschtaktik **Flexibel**.
Für einen Abstand von 2 s erhält der erste Offizier bei Sekunde 2 seinen
Auftrag, der zweite bei 4 und der dritte bei 6. Danach spielt die
[Simulation](../Checks/SerreSeries.cs) ohne weitere Eingabe bis zur
Entscheidung. Alle 1.200 Aufträge wurden bestätigt. Alle Partien endeten
regulär. Bei BBB gab es keinen Sieg mit drei Sternen, bei ABC waren es 21.

## Messreihe wiederholen

Auf macOS mit .NET 10 im Projektordner ausführen. Die Befehle öffnen
kein Fenster. `--serre` prüft zwei Wiederholungen und die Lagebewertung.
`--serre-serie` schreibt nur die CSV auf die Standardausgabe. Die Bilanz
und etwaige Ablehnungsgründe erscheinen auf dem Fehlerkanal.

```sh
mkdir -p build
dotnet build -c Release Checks
checks=Checks/bin/Release/net10.0/Checks.dll
dotnet "$checks" --serre
dotnet "$checks" --serre-serie > build/serre-1.csv
dotnet "$checks" --serre-serie > build/serre-2.csv
cmp build/serre-1.csv build/serre-2.csv
dotnet "$checks" --sommetest
```

In der [CSV zu #184](Serre-184.csv) bezeichnet `Stand` den Git-Stand
beim Kompilieren von Core. Für die Referenz wurde die neue Prüfroutine
mit dem unveränderten Spielkern von 9e9e389 ausgeführt. Bei einem
späteren Build für den Vergleich mit der Referenz die erste Spalte
auslassen. Zwei Durchläufe desselben Builds müssen bytegleich sein.
Die Siegquoten sind Vergleichswerte und bleiben veränderlich.

- `Blue` steht für die Alliierten, `Gold` für das Deutsche Reich.
  Die drei Buchstaben des Plans geben die Ziele der Züge 1, 2 und 3 an.
  Vier Takte ergeben eine Sekunde. Eine leere Befehlsspalte bedeutet
  fehlende Bestätigung. Abgelehnte Aufträge und Partien mit Ergebnis
  `offen` werden gesondert gezählt und führen zu einem Fehlerstatus.
- `103:C=Gold` bedeutet, dass C ab Takt 103 dem Deutschen Reich gehört.
  Die Besitzfolge enthält auch die ersten Einnahmen. Die Wechselspalten
  zählen nur Übernahmen von der Gegenseite. Die längste eigene Besitzzeit
  von B schließt den Takt der Übernahme ein. Die Wertung läuft bei
  Leerstand oder Gegenwehr bis zur vollendeten Rückeroberung weiter.
- Die Verluste zählen nur fehlende IDs der 39 eigenen Starteinheiten.
  Ersatz ändert diese Zahl nicht.

Für den unabhängigen Abschlusstest in #189 bleiben 20 weitere Startwerte
reserviert. Für jedes ganze `k` von 0 bis 9 das Paar `1840018 + 20*k`
und `1840019 + 20*k` verwenden. Die Reste 18 und 19 bei Division
durch 20 entsprechen der [Aufteilung der Testdaten](KI-Training.md#eine-serie-planen-und-fortsetzen).
Diese Werte kamen in der Serie und bei der Abstimmung nicht zum Einsatz.

## Lagebewertung ohne neue Aufträge

Mit der [Auswertung für #185](../Core/SerreAssessment.cs) blieb die
Messreihe aller 400 Partien unverändert. Im [Sichttest](../Checks/Serre.cs)
erkennen beide Seiten zunächst einen Posten an A, dann drei vorrückende
Trupps vor B und schließlich vier Kontakte bei C. Bei einem zweiten
Versuch sehen beide Gegner denselben Trupp bei B. Die verdeckten Wege
nach A und C ergeben identische Meldungen. Erst eine sichtbare Verstärkung
erhöht den gemeldeten Druck. Die [Bewertung](Erweiterungen.md#lagebewertung-in-serre)
blieb in diesem Schritt rein beobachtend. [#186 und #187](#zugaufträge-im-vergleich)
nutzen sie für die Vergabe der Zugaufträge.

# 1 gegen 1 und freie Übung · 21. Dezember 2026

Auf dem M2 Pro mit Godot 4.8 .NET, Metal und Forward+ bestand der
[Menütest](../Game/TitleCheck.cs) bei 1600 × 900 und 1600 × 1004 sowie
im signierten macOS-Export bei 1024 × 640. Die [Aufnahmen](Startbilder.md)
zeigen die Kartenwahl, die Seitenbilder und den Wechsel zur Übung.

| Prüfung | Beobachtung |
| --- | --- |
| Spielkern | `./pruefen.sh` und die Netzwerkprüfung bestanden. Alle elf Somme-Duelle erreichten nach 240 Schritten ihren Referenzwert. Bei allen drei Winteraufträgen stimmten beide Simulationen bis zur Entscheidung für jede der beiden Seiten überein. Die Duelle vergaben keine Sterne. |
| Netzwerkmenü | 17 Starts mit einer lokalen Gegenstelle deckten alle 14 Kombinationen aus Ort und Spielart ab, am Uschok-Pass jeweils beide Seiten. Eine Partie zwischen zwei physischen Macs wurde nicht geprüft. |
| macOS-Export | Pakettest, alle 22 Übungsstarts, Übungsheft, HQ-Gefecht und die Tests beider Kampagnen bestanden. Die Signaturprüfung war erfolgreich. |

[Netzwerkprüfung wiederholen](Netzwerk.md#prüfungen-wiederholen) · [Spielarten je Ort](Spielhandbuch.md#1-gegen-1-im-netzwerk)

# Freie Übung auf allen Karten · 20. Dezember 2026

Im signierten macOS-Export auf dem M2 Pro mit Godot 4.8 .NET, Metal 4.0
und Forward+ bestand der Lauf `--freie-uebung` im Vollbild mit 3456 × 2168
und mit `--klein` bei 1024 × 640. Je Lauf starteten alle elf Aufstellungen
von beiden Seiten. Die [Auswahl](screenshots/spiel/freie-uebung.png)
zeigt die sechs Orte. In der [Grabenübung](screenshots/spiel/serre-uebung.png)
liegen A, B und C links vom Seitenwechsel.

| Prüfung | Beobachtung |
| --- | --- |
| Kartenwahl | Pozières behielt beim Wechsel aus der Grabenherrschaft seine Abschnitte. Ein Klick auf das Vorschaubild öffnete die Grundkarte. Aus der Winterkampagne blieb die gewählte Nachschubaufstellung erhalten. |
| 22 Starts je Fenstergröße | Die fünf Somme-Grundkarten und drei Grabenvarianten starteten mit drei Zügen je Seite. Am Uschok-Pass stimmten Trupparten, Positionen, Lasten und Erschöpfung mit der jeweiligen Kampagnenlage überein. |
| Getrennte Befehle | Die erste Seite hielt Stellung, die zweite kniete. F3 und die Schaltfläche wechselten die Seite ohne Zeitfortschritt oder Übernahme der Auswahl. R stellte den Ausgangszustand einschließlich Startseite wieder her. |
| Fortschritt | Der Winterspielstand und die Sterne blieben unverändert. Übungsheft und HQ-Gefecht öffneten mit ihren eigenen Regeln. Die separaten Menütests beider Kampagnen bestanden ebenfalls. |
| Kern und Paket | `./pruefen.sh`, lokale Netzwerkprobe und `--headless -- --pakettest` bestanden. Im Kern blieben je zwei Trupps an beiden Ausgängen bis Sekunde 301 ohne Wertung im Spiel. |

[Prüfbefehle und Testumfang](Erweiterungen.md) · [Spielanleitung](Spielhandbuch.md#freie-übung)

# Karpatenwinter 1915

**20. Dezember 2026** · macOS 27.3, Apple M2 Pro, Godot 4.8 .NET,
Forward+, Metal 4.0. Geprüft wurde der signierte lokale Export für #158.
Die automatisierte Abnahme ist für diesen Stand vereinbart.
**Menschliche Proberunden auf beiden Seiten stehen noch aus.**
Insbesondere die tatsächliche Schwierigkeit und die Lesbarkeit unter
Zeitdruck sollen dabei nachgeprüft werden.

## Drei Missionen, sechs Rollen

Die [Messreihe mit 144 Partien](karpatenwinter-1915.csv) umfasst die
Startwerte 1912 bis 1919. Die klassische KI vertritt die gewählte Seite
auf Normal. Der Gegner spielt auf Leicht, Normal oder Schwer. Blue steht
für Österreich-Ungarn, Gold für Russland. Zwei Perspektiven derselben
Normal-Partie sind bewusst enthalten. Die Häufigkeiten beschreiben
diese Versuchsreihe und erlauben keine Prognose für menschliche Spieler.

| Mission | Siege Österreich-Ungarn / Russland | Laufzeit in s | Feldwechsel | Zielwechsel | längste Wartezeit |
| --- | ---: | ---: | ---: | ---: | ---: |
| Passangriff | 23 / 25 | 81,25–180 | 251–525 | 26–224 | 0 s |
| Nachschub | 23 / 25 | 35–89,25 | 268–484 | 78–191 | 1,75 s |
| Rückzug | 21 / 27 | 40–66,25 | 210–240 | 8–16 | 0 s |

Ein Takt dauert 0,25 s. [WinterMatrix](../Checks/WinterMatrix.cs) zählt
Feld- und Zieländerungen aller eigenen Einheiten beider Seiten, inklusive
Setzen und Löschen eines Ziels. Als Wartezeit zählt die längste
ununterbrochene Folge mit `Waiting` oder `WaitFor` je Einheit. Ein
befohlener Halt geht dabei nicht in die Wartezeit ein. Alle
Partien endeten regulär. Die volle Frist ist beim Passangriff ein
Verteidigungssieg. In einer ersten Serie gewann der Angreifer 47 von
48 Partien. Eine sechste russische Infanteriegruppe und eine nach
Schwierigkeit gestaffelte Sicherung der Passstraße begrenzen jetzt
die Wirkung der Gebirgskanone. Beim Nachschub hält eine koordinierte
Sicherung die Höhe, während ein früher Gegenstoß die Straße freigeben kann.

[Regelprüfungen](../Checks/WinterRules.cs) spielen für jede Lage den
Verlust eines Kontakts, einen belegten Zugang und den Ausfall der Spitze
mit aufeinanderfolgenden Beobachtungen durch. Bei direktem Befehl bleiben
alle vier Autonomiestufen auf Kurs. Die [Auftragsprüfungen](../Checks/WinterCampaign.cs)
decken u. a. den letzten zulässigen Takt, die Rückeroberung, falsche
Reihenfolge der Kontrollpunkte, gleichzeitige Ankünfte und die gesperrte
Talsohle ab. Ohne Gegenwehr dauerte der Passangriff über A 74,5 s,
über C 94,25 s. Die zweite Lieferung kam nach 66 s an. Beide Arten des
Rückzugsbefehls brachten die Trupps nach 59,5 s ins Tal.

## Bildkontrolle im Export

[Gesamte Karte](screenshots/karpaten/PassAttack-Blue-Uebersicht.jpg) ·
[Waldkamm C](screenshots/karpaten/PassAttack-Blue-Kamm.jpg) ·
[Schutzplatz an der Kehre A](screenshots/karpaten/PassAttack-Blue-Quartier.jpg) ·
[Schneeschauer aus der Nähe](screenshots/karpaten/PassAttack-Blue-Schnee-Nah.jpg)

| Lage und Abgleich mit den [Einsatzlisten](Uschok-Truppen.md) | Vergleichsbilder |
| --- | --- |
| Passangriff · fünf k.u.k. Infanterietrupps, eine Gebirgskanone und sechs russische Trupps. Ö1, T, P, R und B belegen den Abschnitt und die Winterausstattung unterschiedlich genau. | [Kappe, Mantel und Geschütz](screenshots/karpaten/PassAttack-Blue-Stand.jpg) · [Transport auf der Rodel](screenshots/karpaten/PassAttack-Blue-Rodel.jpg) · [Fellmützen an B](screenshots/karpaten/PassAttack-Gold-Stand.jpg) |
| Nachschub · drei unbewaffnete Lasttrupps, vier Begleittrupps und fünf russische Trupps. Ö2, S und R. Die Lasten stehen für den Train. | [Marschbeginn](screenshots/karpaten/Supply-Blue-Start.jpg) · [Sichtverlust](screenshots/karpaten/Supply-Blue-Schnee.jpg) · [1024 × 640](screenshots/karpaten/Fenster.jpg) |
| Rückzug · zwei erschöpfte Trupps, drei Trupps der Nachhut und vier Verfolger. Ö2, S, T und R. Der Marsch ins Ungtal ist ein Spielauftrag. | [Erschöpfung und Gruppenauswahl](screenshots/karpaten/Withdrawal-Blue-Start.jpg) · [k.u.k. HQ](screenshots/karpaten/PassAttack-Blue-HQ.jpg) · [russisches HQ](screenshots/karpaten/PassAttack-Gold-HQ.jpg) |

Alle drei Lagen haben je ein HQ pro Seite. Es gibt keine Verstärkungen,
Bauaufträge oder KI-Nachbestellungen. Die Tests prüfen die Startplätze,
die erlaubten Typen und die Sperre von Ausbildung und Bau. Wintermodelle,
Porträts und Bedienleiste unterscheiden die Infanterie und die Lasttrupps.
Mannlicher M.95, Mosin M1891 und die 7 cm Gebirgskanone M.99 samt Rodel
sind vereinbarte zeittypische Rekonstruktionen. Lokale Ausgabebelege
für diese Varianten fehlen. Das [Dossier](Karpatenwinter-1915.md) grenzt
Auftrag und belegten Verlauf voneinander ab.

[WinterCheck](../Game/WinterCheck.cs) erzeugte je 51 Aufnahmen im Vollbild
und im kleinen Fenster. Die Auswahl oben zeigt die Bewegung auf Schnee,
Waffenhaltung, Kennzeichen, Straßenränder, Sichtmaske und Wegvorschau.
Die Vollbildaufnahmen sind für den Bildvergleich auf 1920 Pixel Breite
verkleinert. Die Rückprojektion traf auf beiden Seiten alle 2448 Feldmitten
bei Zoom 2, Zoom 10 und Übersicht mit unterschiedlichen Kamerawinkeln.
Die HQ-Prüfung verglich bei 100, 80, 50 und 20 Prozent Gesundheit die
Flagge mit `Scenario.Ensign`. Ruinen verwenden das gemeinsame Modell
ohne Flagge. Die Detailprüfung vergleicht auf drei Stufen beide Armeen,
Träger, aufgebaute und verpackte Kanone.

## Bildzeiten am Uschok-Pass

3456 × 2168, Vollbild, Zoom 10, FXAA, 3D-Faktor 1, VSync aus.
Jeweils 24 Bilder Vorlauf und 120 Messbilder bei einer Kameradrehung um
0,002 Radiant je Bild. Das normale Motiv folgt der Position des ersten
eigenen Fußtrupps beim Passangriff. Die Zahl umfasst eigene Einheiten und
Kontakte einschließlich HQ. Für den direkten Vergleich an der Kehre
standen zwölf Trupps je Seite um Feld (22,24). Sichtmaske, Schatten,
Gelände, Figurenanimationen und Bedienleiste blieben aktiv. Im Schauer
kamen Schneefall und Sichtbegrenzung hinzu. Die Messung hält die taktische
Lage fest, damit die Kamera denselben Weg durchläuft. Sie erfasst die
Darstellung ohne gleichzeitig fortschreitende Gefechtssimulation.

| Ansicht | Wetter | Anzahl | Median ms | P95 ms | P99 ms | CPU ms | GPU ms | RSS MiB |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Österreich-Ungarn | klar | 8 | 10,80 | 10,86 | 10,88 | 1,49 | 10,44 | 768 |
| Österreich-Ungarn | Schnee | 12 | 11,42 | 11,53 | 11,54 | 1,70 | 11,03 | 773 |
| Russland | klar | 8 | 11,05 | 11,17 | 11,19 | 1,25 | 10,69 | 807 |
| Russland | Schnee | 8 | 12,35 | 12,46 | 12,51 | 1,60 | 11,96 | 808 |
| Kehre | klar | 24 | 11,72 | 11,84 | 11,86 | 1,44 | 11,34 | 770 |
| Kehre | Schnee | 24 | 11,91 | 12,03 | 12,06 | 1,46 | 11,54 | 770 |

CPU ist die mittlere Prozesszeit je Bild, GPU die mittlere Summe der
von Godot gemessenen Viewport-Zeiten. RSS gibt den residenten Speicher
am Ende des Laufs an. Alle P99-Werte lagen auf diesem Gerät unter dem
Zeitbudget von 16,67 ms für 60 Bilder pro Sekunde.

## Reproduktion und Rückwärtskompatibilität

Mit den [Projektwerkzeugen](Erweiterungen.md) im Suchpfad im Projektordner
ausführen. Für die App-Läufe ist eine grafische macOS-Sitzung erforderlich.
Die Bildläufe schreiben in das Godot-Benutzerverzeichnis. Für Vergleiche
die Dateien zwischen den Läufen sichern oder mit `--aufnahme=` getrennte,
bereits angelegte Ausgabeordner wählen.

```sh
./pruefen.sh
checks=Checks/bin/Release/net10.0/Checks.dll
dotnet "$checks" --netzwerk
dotnet "$checks" --winter-serie
python3 build.py macos
app=build/Redoubt.app/Contents/MacOS/Redoubt
"$app" --fullscreen --disable-vsync -- --wintertest --messen
"$app" --fullscreen --disable-vsync -- --wintertest --klein
"$app" --fullscreen --disable-vsync -- --sommetest --karpaten --klein
"$app" --fullscreen --disable-vsync -- --sommetest --klein
"$app" --fullscreen --disable-vsync -- --pakettest
```

Die 18 Zeilen mit Präfix `WINTER ` zum Startwert 1915 stimmten im Kern
und im Export vollständig überein. Zwölf zusätzliche Durchläufe mit einer
zurückgenommenen Gegenseite prüften Sieg und Niederlage jeder Rolle.
Der Menütest prüfte alle 18 Auswahlen, Einweisungen beider Seiten,
Abbruch, Neustart, Weiter, Abschluss, Verlust und getrennte Spielstände.
Die Somme erreichte im bisherigen Menütest 11 von 15 Sternen. Die übrigen
Gefechte, freie Übung, Übungsheft und lokale Netzwerkprobe einschließlich
Einladung, Zustimmung und Abbruch bestanden ebenfalls.

# Zugaufträge und Verluste · 20. Dezember 2026

| Prüfablauf | Ergebnis |
| --- | --- |
| Zwei Zugpläne an eine Kaserne geben, einen dritten an die zweite. | Auf beiden Seiten arbeiteten die Kasernen parallel. Auch bei einer freien zweiten Kaserne blieb jeder Zug bis zum letzten Trupp am ursprünglichen Standort. |
| Während einer Infanterieserie einen freien Pionier und einen freien Sanitäter bestellen. | Termin und Kosten der laufenden Einheit blieben gleich. Danach folgten Pionier, Sanitäter und die restlichen Trupps des begonnenen Zugs. Auch nach einer Wartezeit auf Nachschub setzte die Kaserne den Zug fort. |
| Bei zwei Zugplänen den gefallenen Offizier und einen Trupp eines anderen Zugs ersetzen. | Der erste Zug wurde fertig. Danach kamen der fehlende Offizier, der Trupp und der nächste Zugplan. Nach einem Einzelstorno ließ sich allein der noch fehlende Offizier nachbestellen. |
| Bei intakter Führung zwei Infanterietrupps verlieren. | **Verluste ersetzen** bestellte genau zwei Trupps. Wiederholte Befehle erzeugten keine Doppelbestellungen. |

Im signierten macOS-Export bei 1024 × 640 Pixeln zeigte die
[Kaserne](screenshots/spiel/kaserne.png) die freien Spezialisten vor
der Offiziersserie. In Serre bestellte die alliierte Seite den Ersatz
über das [Zugmenü](screenshots/spiel/verluste-ersetzen.png), die deutsche
Seite über den [Führungswechsel](screenshots/spiel/fuehrungswechsel.png).
Beide Übergaben gelangen. Das Plus beim bestehenden Zug und die Karte
zum Auffüllen aus der Prüfung vom 18. Dezember entfallen.
Einzelbestellungen beim Offizier und die Planung mit einem freien
Offizier bestanden die Bedienprüfung.

Die Abnahme umfasste zwölf HQ-Gefechte und zwölf Grabenpartien.
Alle 22 Übungsläufe, der Pakettest und die sechs Netzwerkpartien mit
Version 4 bestanden. Der Ausgangstest prüfte 934 Kasernenstandorte mit
je fünf und zehn Trupps. Im Großgefecht mit 39 sichtbaren Trupps bei
Zoom 10 und 29 lag der Median der Bildzeit auf dem M2 Pro ohne VSync
zwischen 8,32 und 8,37 ms.

Ein früher Fensterlauf blieb beim Großgefecht stehen. Je ein Lauf
brach bei der Prüfung des HQ-Menüs und bei „Sprung nach Rückkehr“ ab.
Die Ursachen blieben offen. Die Wiederholungen mit `--always-on-top`
und `--disable-vsync` bestanden.

# Kopfzeile und Seitenleiste auf allen Karten · 20. Dezember 2026

Die Grabenherrschaft in [Pozières](screenshots/spiel/kontext-pozieres.png)
war die Vorlage. Im signierten macOS-Export blieben Ort und Datum,
Autonomie, Ziele, Nachschub, Munition, Hilfe und Menü in allen
Spielweisen an derselben Stelle. Die folgenden Aufnahmen zeigen,
wie sich der Inhalt je nach Spielregel ändert.

| Spielaufnahme | Kopfzeile | Seitenleiste |
| --- | --- | --- |
| [HQ-Gefecht in Pozières](screenshots/spiel/kopf-hq.png) | Beide HQ-Balken und die Ziele A und B | Ein Mitglied des ersten Zugs ist ausgewählt. |
| [Grabenherrschaft in Beaumont-Hamel](screenshots/spiel/kontext-beaumont.png) | Punkte, Zuwachs je Sekunde und drei Gräben | Unter der Waffenfabrik bleibt Gelände frei. |
| [Wechselnde Front in Beaumont-Hamel](screenshots/spiel/kopf-front.png) | Der weiße Ring um B liegt im Rahmen. Nach 15 Sekunden folgt A. | Der Rahmen endet nach den drei Gebäudezeilen. |
| [Kampagne in Serre](screenshots/spiel/kontext-serre.png) | Gehaltene Gräben, Auftrag und Haltezeit für B | Alle drei Züge und Gebäude sind erreichbar. |
| [Freie Übung in La Boisselle](screenshots/spiel/la-boisselle.png) | Seitenwechsel mit F3 und unbegrenzte Vorräte | Alle sechs Gruppenplätze sind frei. |
| [Zwei Abschnitte im Übungsheft](screenshots/spiel/zwei-abschnitte.png) | Ziel und Hinweis lassen Platz für Zeitlupe und Seitenwechsel. | Die Kaserne ist einsatzbereit. |

Beim [Vergleich](Erweiterungen.md#kontextleiste-auf-allen-karten-prüfen)
mit ausgewählter Infanterie bei 1024 × 640 Pixeln war die Mitte der
Kopfzeile (362 × 32 ab 331, 7) für jede Gefechtsart auf beiden Karten
pixelgleich. Das galt je Seite auch für die fünf freien Übungen. Die
Gruppenplätze (112 × 122 ab 6, 57 bzw. ab 6, 87 bei wechselnder Front)
stimmten beim Vergleich der Karten überein. Die Aufnahmen zur
Kontextleiste unten zeigen nun auch die gemeinsame Kopf- und Seitenleiste.

Die Prüfung lief für beide Seiten bei 1024 × 640 und 3456 × 2168 Pixeln.
Insgesamt prüfte sie 208 Spielstarts mit 23.112 Auswahlen. Jeder der vier
Läufe umfasste sechs Gefechte, fünf freie Übungen, die fünf Missionen
und die zwölf Aufgaben in den drei Varianten des Übungshefts. Die
Herausforderungen verwendeten den Startwert 10001.

Ein alliierter Vollbildlauf brach mit `EXC_BAD_ACCESS` im Hauptthread
ab. Die Ursache ist offen. Zwei Wiederholungen mit `--always-on-top`
und `--disable-vsync` sowie ein Lauf mit den dokumentierten
Standardeinstellungen bestanden mit derselben App. Alle drei Protokolle
stimmten für die 52 Spielstarts überein.

Im Fenster und im Vollbild hatten zwölf HQ-Gefechte, zwölf Grabenpartien
und 22 Übungsläufe jeweils dieselben Ergebnisse. F1, F2, F3, Zeitlupe,
Minikarte, das Ein- und Ausklappen und die [laufende Produktion](screenshots/spiel/produktion.png)
blieben bedienbar. Der Kampagnentest erreichte 11 von 15 Sternen.
Im lokalen Netzwerktest auf einem Mac liefen die sechs Partien als
Gastgeber in Beaumont-Hamel und als Gast in Pozières.

In der freien Übung in Serre behandelte der bisherige Test eigene
Fußtrupps als dauerhafte Hindernisse. Die Wegprüfung vergleicht nun die
gezeichnete Route mit der Vorschau des Spielkerns vor dem Befehl. In
Serre, Longueval und La Boisselle stimmten auf beiden Seiten Ziel und
Weg nach Klicks auf das Gelände und die Minikarte überein.

Die Aufnahme in Pozières zeigte gleichzeitig die gegnerische Einnahme
von A, das Ausrufezeichen am umkämpften Graben B und den eigenen Graben C.
Die Fortschrittsbögen und das Ausrufezeichen blieben innerhalb des Rahmens.
In Beaumont-Hamel waren bei eingeklappter Seitenleiste alle drei
Restzeiten unter den Zielbuchstaben lesbar.

Die vier [Kameravergleiche](../Game/FieldViewportCheck.cs) in Beaumont-Hamel
und Pozières bestanden bei beiden Fenstergrößen. Beim Schwenken, nach dem
Einklappen sowie in der Übersicht und aus der Nähe blieb der mittlere
Fehler am Bildrand unter einer RGB-Stufe je Farbkanal. Im Vollbild mit
46 Trupps und Zoom 10 zeichneten sich Kopf- und Seitenleiste je 32-mal in
480 Bildern neu, einmal je Simulationsschritt.

Im Großgefecht in Serre waren alle 39 Trupps sichtbar. Bei Zoom 10 lag
der Median der Bildzeit im Vollbild auf dem M2 Pro bei 14,94 ms für die
Alliierten und 14,83 ms für das Deutsche Reich. In der Übersicht bei
Zoom 29 waren es 16,32 und 16,58 ms.

# Kontextleiste auf allen Karten · 20. Dezember 2026

Im signierten macOS-Export auf dem M2 Pro blieb die Kontextleiste auf
allen fünf Karten 130 logische Pixel hoch. Der [Vergleich](Erweiterungen.md#kontextleiste-auf-allen-karten-prüfen)
begann mit der Grabenherrschaft in Pozières und Beaumont-Hamel. Die
folgenden Spielaufnahmen zeigen jeweils einen alliierten Infanterietrupp
aus dem ersten Zug bei 1024 × 640 Pixeln.

| Spielaufnahme | Spielweise | Ziele | Was sich oberhalb der Leiste ändert |
| --- | --- | --- | --- |
| [Pozières](screenshots/spiel/kontext-pozieres.png) | Grabenherrschaft | A, B, C | Die Referenz zeigt den Punktestand über dem Gelände. |
| [Beaumont-Hamel](screenshots/spiel/kontext-beaumont.png) | Grabenherrschaft | A, B, C | Die Gruppenleiste endet unter der Waffenfabrik. |
| [La Boisselle](screenshots/spiel/kontext-la-boisselle.png) | Freie Übung | A, B | F3 wechselt die Seite. |
| [Longueval](screenshots/spiel/kontext-longueval.png) | Freie Übung | A, B | Beide Seiten verfügen über unbegrenzten Nachschub. |
| [Serre](screenshots/spiel/kontext-serre.png) | Kampagne | A, B, C | Die Missionszeile zeigt die Haltezeit für B. |

Der Bildausschnitt ab (137, 553) mit 873 × 50 Pixeln enthält Porträt,
Abzeichen, Gesundheitsbalken und Befehlsreihe. Er war in den fünf
Aufnahmen pixelgleich. Dasselbe galt je Seite in allen sechs Gefechten
für Infanterie, Sanitäter, Pionier, Batterie und gemischte Gruppe.
Beim Offizier und beim ganzen Zug stimmte auch die Ausbildungsreihe
überein (873 × 78 Pixel ab 137, 554). Aktive Befehle folgten der Lage.
In der freien Übung in Pozières stand der deutsche Trupp bereits im
Graben, daher leuchtete **Bajonett Auto** auf.

Der Test lief für beide Seiten im Fenster bei 1024 × 640 und im Vollbild
bei 3456 × 2168 Pixeln. Jeder der vier Durchläufe umfasste 52 Spielstarts
und insgesamt 5.778 Auswahlen. Für Grabenherrschaft,
HQ-Gefecht und Wechselnde Front auf beiden Karten sowie für fünf freie
Übungen stimmten bei allen 511 Kombinationen der neun Trupparten die
Direktbefehle, Tasten und Klickflächen mit Pozières überein. Der Test
prüfte die Zielbuchstaben und Hinweise je Szenario. Die fünf
Kampagnenmissionen und zwölf Aufgaben im Übungsheft liefen mit den
vorgegebenen Einheiten. Jede Aufgabe lief geführt, selbstständig und als
Herausforderung mit Startwert 10001.

In [La Boisselle](screenshots/spiel/kontext-uebungsheft.png) blieben die
beiden Marken für das Sperrfeuer sichtbar. In der [freien Übung in Serre](screenshots/spiel/kontext-unbegrenzt.png)
zeigte die Feldhaubitze bei zwei Zonen **Munition unbegrenzt**. Nach dem
Seitenwechsel verschwand die alte Auswahl. Im HQ-Gefecht begann die
[Feuerpause](screenshots/spiel/kontext-feuerpause.png) in Schritt 296.
In Schritt 360 traf die Lieferung ein. Einen Schritt später schoss
das Geschütz selbstständig weiter. In der [gemischten Auswahl](screenshots/spiel/befehlsleiste.png)
blieben alle vier Feuerbefehle direkt erreichbar.

Nach Abbruch der Zielwahl ließ sich über die Leiste ein weiterer
Infanterietrupp bestellen. Der Zug übernahm das anschließend bestätigte
Ziel. **Stellung** und **Freigeben** funktionierten beim einzelnen
Zugmitglied. Beim [Versorgen](screenshots/spiel/versorgen.png) und Reparieren erschienen
die passenden Hinweise am verwundeten Trupp und am beschädigten Ballon.
Menüs, Haltung und Ausbildung ließen die Minikarte frei. MG-Nester,
Flugzeuge und Gebäude behielten ihre bisherige Bedienung.
Der [lokale Netzwerktest](Netzwerk.md#prüfungen-wiederholen) bestand in
allen drei Spielweisen auf beiden Karten mit einer Gegenstelle auf
demselben Mac.

`./pruefen.sh`, Export, Paketprüfung, Bedienprüfung, Kampagne, Abnahme
und Übungsspiele bestanden. Zwei Fensterprüfungen brauchten einen
zweiten Lauf. Mit den dokumentierten Startoptionen zeichnete die
Produktionsanzeige genau fünfmal in fünf Schritten und das Zugmenü
zeigte nach Rückkehr der Sicherung **Sprung 1**. Die Ergebnisse der
zwölf HQ-Gefechte und die Endstände der zwölf Grabenpartien waren
im Fenster und im Vollbild identisch.

Mit 46 Trupps an Graben C und Zoom 10 erreichte der Export im Vollbild
bei fester Kamera 54,12 Bilder/s und beim Schwenken 52,21 Bilder/s
über jeweils 480 Bilder. Das 95. Perzentil der Bildzeit lag bei
19,37 und 20,12 ms.

# Kontextleiste für Fußtrupps und Artillerie in Pozières · 20. Dezember 2026

In der Grabenherrschaft verwenden einzelne Trupps, Zugmitglieder,
Offiziere, Geschütze, ganze Züge und gemischte Gruppen dieselbe
[Kontextleiste](screenshots/spiel/kontextleiste.webp). Der Gesundheitsbalken
bezieht sich auf alle markierten Einheiten. Die Ausbildung bleibt beim
Offizier und seinem Zug innerhalb der 130 logischen Pixel am unteren Rand.
MG-Nester, Flugzeuge und Gebäude behalten ihre bisherigen Bedienelemente.

Der [Prüflauf](Erweiterungen.md#kontextleiste-auf-allen-karten-prüfen) im
signierten macOS-Export erfasste je Spielseite und Fenstergröße alle
511 Kombinationen der neun Einheitentypen. Bei 1024 × 640 und
3456 × 2168 Pixeln passten Beschriftungen, Menüs und Klickflächen.
Nach dem Abbruch der Zielwahl ließ sich ein zusätzlicher Infanterietrupp
bestellen. Bei gemischter Auswahl blieben alle vier Feuerbefehle sichtbar.
Die schwere Haubitze beendete das Dauerfeuer per Schaltfläche. Die
Feldhaubitze zeigte bei Munitionsmangel die Zeit bis zur Lieferung.

Paketprüfung, Bedienprüfung, Übungsheft und Kampagne bestanden. Die Abnahme im
Fenster und im Vollbild ergab auf beiden Grabenkarten in allen zwölf
Partien dieselben Sieger und Endstände. Bei 46 Trupps an Graben C
und Zoom 10 lieferten die beiden Messungen über je 480 Bilder auf dem
M2 Pro im Vollbild 58,66 Bilder/s mit fester Kamera und 56,50 Bilder/s
beim Schwenken. Das 95. Perzentil der Bildzeit lag bei 17,46 und 18,22 ms.

# Pozières in 3D bei jeder Zoomstufe · 20. Dezember 2026

Der signierte macOS-Export zeigte beim [Start der Grabenherrschaft](screenshots/spiel/pozieres-start.webp)
beide Hauptquartiere und die drei Ziele. Die Kamera erfasste alle 2.432
Feldmitten im Vollbild und im kleinen Fenster. Bei der Einnahme von C
blieben Boden, Straßen und Trichter von der [Nahansicht](screenshots/spiel/graben-c.webp)
bis zur [Fernansicht](screenshots/spiel/graben-c-fern.webp) in 3D sichtbar.
Die blaue Markierung des ausgewählten Trupps und der helle Marschweg
zur Leiter waren in beiden Ansichten erkennbar.

Die [Bildprüfung](Erweiterungen.md#bildzeiten-vergleichen) verglich die
mittlere Helligkeit des Vorfelds in Schritt 99 bei angehaltener Spielzeit.
Die größte Abweichung gegenüber Zoom 9 betrug 0,030 auf der Skala von 0 bis 1.

| Bildgröße | Zoom beim Start | Zoom 9 | Zoom 10 | Zoom 16 | Zoom 25 |
|---|---:|---:|---:|---:|---:|
| 3456 × 2168 | 57,5 | 0,386 | 0,382 | 0,379 | 0,369 |
| 1024 × 640 | 58,6 | 0,381 | 0,370 | 0,375 | 0,351 |

Beim Wechsel der Detailstufe auf Zoom 25 betrug die Bilddifferenz 9,40.
Der Median aller 16 Bildpaare dieser Zoomfahrt lag bei 9,38.

Im Vollbild mit 3456 × 2168 Pixeln auf dem M2 Pro betrug der Median der
Bildzeit beim größten Bildausschnitt 14,22 ms. Alle 18 eigenen Einheiten
und Gebäude waren sichtbar. Der Belastungstest an C lief mit 46 Trupps bei Zoom 10
über je 480 Bilder von Schritt 727 bis 759. Beim ersten Versuch mit
fester Kamera blieb die Bildausgabe unvollständig. Die Tabelle enthält
die vollständigen Messungen im aktiven Spielfenster.

| Kamera | Trupps im Bild, höchstens | Bilder/s | Median | 95. Perzentil |
|---|---:|---:|---:|---:|
| Fest | 27 | 57,96 | 17,19 ms | 17,93 ms |
| Schwenk | 26 | 56,77 | 17,57 ms | 18,16 ms |

Die Abnahme bestand im Vollbild und im Fenster mit 1024 × 640 Pixeln.
In zwei früheren Fensterläufen schlug die Prüfung der HQ-Vorschau beim
Überfahren mit der Maus fehl. Der separate Fensterlauf bestand mit
demselben Export. Die Kameraprüfung umfasste Minikarte, Drehung und
Draufsicht. Der Somme-Test bestätigte den Sprung über die taktische
Karte mit unverändertem Zoom und unveränderter Auswahl. In allen zwölf
Partien der Grabenherrschaft stimmten Sieger und Endstand auf beiden
Karten mit dem vorigen Export überein.

# Aufgewühlte Erde, Grabenränder und Dorfdunst bei C · 20. Dezember 2026

Die [Spielaufnahme](screenshots/spiel/graben-c.webp) und die
[damalige Reliefkarte](screenshots/spiel/reliefkarte.webp) zeigen die Einnahme von C
in Schritt 99 mit sechs Sekunden Restzeit. Der Trupp auf (38,27) rückt
nach (41,27) vor. Alle drei Nahaufnahmen stammen aus demselben Spielstand.
Im signierten macOS-Export waren der markierte Trupp, der Weg zur Leiter
und die untere Einheitenleiste bei Zoom 9 sowohl im Vollbild als auch im
Fenster mit 1024 × 640 Pixeln sichtbar.
In allen zwölf Vergleichspartien der Grabenherrschaft auf beiden Karten
stimmten Sieger und Endstand mit dem vorigen Prüflauf überein.

* **[Vorfeld](screenshots/spiel/graben-c-erde.webp).** Die Grabenkarte
  von Pozières enthält 45 Gruppen aufgerissener Grasnarben und 45 Gruppen
  Lehmschollen. Bei einem neuen Trichter verschwanden die betroffenen
  Gruppen und beim Zurücksetzen kehrten sie an ihre Ausgangsorte zurück.
* **[Böschung](screenshots/spiel/graben-c-boeschung.webp).** Weitere
  44 Gruppen liegen außen am Wall. Die Prüfung kontrollierte Bodenhöhe
  und Abstand zu Graben, Leitern und Radspuren. Sie umfasste auch den
  Einsturz und Wiederaufbau der 85 Grabenfelder mit 30 Leitern. Die
  Projektion stimmte an 12.160 Feldmitten und 2.080 Bauecken.
* **[Dunst](screenshots/spiel/graben-c-dunst.webp).** Der Export prüfte
  beide Seiten bei Zoom 2, 9, 12, 16 und 25. Bei Sichtverlust verschwand
  der Dachrauch. Der Dunst blieb bei gleicher Kameragröße unverändert.
  In der Pause stand die Bewegung still. Ab Zoom 15 war der Dunst
  ausgeblendet. Die drei Hüllen aus Blender umschließen das gesamte
  Staubvolumen mit 140, 396 und 1.020 Dreiecken.

Bei der Zoomfahrt lag die Bilddifferenz an den Übergängen 3,8, 10, 18
und 25 bei 20,02, 15,00, 7,80 und 11,96. Die Mediane der jeweiligen
Bildfolgen betrugen 19,90, 14,69, 7,80 und 11,94.

Der [Belastungstest](Erweiterungen.md#bildzeiten-vergleichen) auf dem M2 Pro
lief mit 46 Trupps bei Zoom 10 und 3456 × 2168 Pixeln. Beide Messungen
umfassten 480 Bilder von Schritt 727 bis 759 mit einer Obergrenze von 60 Bildern/s.

| Kamera | Trupps im Bild, höchstens | Bilder/s | Median | 95. Perzentil | 99. Perzentil | GPU pro Bild im Mittel |
|---|---:|---:|---:|---:|---:|---:|
| Fest | 27 | 57,15 | 17,40 ms | 17,95 ms | 19,01 ms | 17,13 ms |
| Schwenk | 26 | 55,19 | 18,08 ms | 18,66 ms | 19,84 ms | 17,76 ms |

Im Vergleich zum vorigen Durchlauf sank die Bildrate bei fester Kamera
um 2,78 Bilder/s und beim Schwenk um 2,22 Bilder/s. Die mittlere GPU-Zeit
pro Bild stieg um 0,80 ms bzw. 0,72 ms. Das 95. Perzentil der Bildzeiten
mit Simulationsschritt betrug 28,52 ms bzw. 28,71 ms.

# Gartenbäume, Dachrauch und Kisten an Graben C · 20. Dezember 2026

Im früheren Prüflauf mit den Gartenbäumen blieben bei Schritt 99 ebenfalls
sechs Sekunden bis zur Einnahme. Die untere Einheitenleiste war bei Zoom 9
im Vollbild und bei 1024 × 640 Pixeln vollständig sichtbar.

* **[Gärten](screenshots/spiel/graben-c-garten.webp).** Die Stämme stehen
  auf den gesperrten Feldern (38,22) und (36,21). Für jeden Baum und jede
  Seite ergaben 100 Schüsse mit denselben Startwerten genauso viele
  Fehlschüsse wie hinter dem Vergleichsbaum. Der Weg vom Gartentor
  (39,22) zum Graben bleibt offen. Auf der HQ-Karte bleiben beide Felder frei.
* **[Rauch über den Häusern](screenshots/spiel/graben-c-rauch.webp).**
  Für beide Seiten prüfte der Export fünf Schadensstufen des Hauses auf
  (41,21), den Sichtverlust und die Kameragrößen 2, 9, 12 und 16.
  Die Bewegung hielt in der Pause an und setzte beim Weiterspielen wieder ein.
* **[Kisten](screenshots/spiel/graben-c-kisten.webp).** Eine Kiste steht an
  der Biegung, zwei weitere sind an der
  [Verschalung](screenshots/spiel/graben-c-verschalung.webp) gestapelt.
  Der Test prüfte den Abstand zu Laufweg und Leitern einschließlich der
  Seilgriffe. Beim Einsturz und Wiederherstellen der Grabenfelder wechselten
  Kisten und Wandteile bei Zoom 2, 6 und 12 gemeinsam.

Die Nahaufnahmen von [Trichter](screenshots/spiel/graben-c-trichter.webp)
und [Fahrspuren](screenshots/spiel/graben-c-strasse.webp) zeigen denselben
Spielstand. Die Prüfungen erfassten 12.160 Feldmitten, 2.080 Bauecken,
85 Grabenfelder, 30 Leitern und 136 Gruppen von Mauern und Trümmern.
Bei der Zoomfahrt lag die Bilddifferenz an den Übergängen 3,8, 10, 18
und 25 bei 20,02, 15,40, 7,64 und 11,80. Die Mediane der jeweiligen
Bildfolgen betrugen 19,90, 15,07, 7,63 und 11,77.

Der [Belastungstest](Erweiterungen.md#bildzeiten-vergleichen) auf dem M2 Pro
lief mit 46 Trupps bei Zoom 10 und 3456 × 2168 Pixeln. Beide Messungen
umfassten 480 Bilder von Schritt 727 bis 759 mit einer Obergrenze von 60 Bildern/s.

| Kamera | Trupps im Bild, höchstens | Bilder/s | Median | 95. Perzentil | 99. Perzentil | GPU pro Bild im Mittel |
|---|---:|---:|---:|---:|---:|---:|
| Fest | 27 | 59,93 | 16,64 ms | 17,17 ms | 18,23 ms | 16,33 ms |
| Schwenk | 26 | 57,41 | 17,34 ms | 17,98 ms | 19,04 ms | 17,04 ms |

Gegenüber dem vorigen Durchlauf blieb die Höchstzahl sichtbarer Trupps
gleich. Die GPU brauchte im Mittel 0,08 ms mehr pro Bild bei fester Kamera
und 0,12 ms mehr beim Schwenk. Das 95. Perzentil der Bildzeiten mit
Simulationsschritt betrug 20,70 ms bzw. 27,41 ms.

# Trichter, Verschalung und Streiflicht an Graben C · 20. Dezember 2026

Schon im Prüflauf mit den zusätzlichen Trichtern blieben in Schritt 99
sechs Sekunden bis zur Einnahme. Bei Zoom 9 waren beide neuen Trichter
und die untere Einheitenleiste im Vollbild und bei 1024 × 640 Pixeln sichtbar.

Der Spielkerntest prüft für beide Seiten die Deckung, die Tiefe und die
zusätzliche halbe Sekunde beim Verlassen der Trichter auf (34,27) und
(40,28). In der HQ-Variante bleiben beide Felder frei. Die Höhenprüfung
in Pozières umfasste 12.160 Feldmitten und 2.080 Bauecken. Auf der
Grabenkarte prüfte der Export 85 Grabenfelder mit 30 Leitern. An allen
sieben Feldern von C bleiben die Zugänge zwischen den Brettern offen.
Bei Einsturz und Wiederherstellung wechselten die Bauteile in allen drei
Detailstufen wie vorgesehen. Die Prüfungen für 136 Gruppen von Mauern
und Trümmern sowie für die Tiefe der Fahrspuren bestanden ebenfalls.

Bei der Zoomfahrt betrug die Bilddifferenz an den Übergängen bei
3,8, 10, 18 und 25 jeweils 20,02, 15,14, 7,63 und 11,69. Die Mediane
der zugehörigen Bildfolgen lagen bei 19,90, 14,81, 7,62 und 11,66.

Der [Belastungstest](Erweiterungen.md#bildzeiten-vergleichen) auf dem M2 Pro
lief mit 46 Trupps bei Zoom 10 und 3456 × 2168 Pixeln. Beide Messungen
umfassten 480 Bilder von Schritt 727 bis 759 mit einer Obergrenze von 60 Bildern/s.

| Kamera | Trupps im Bild, höchstens | Bilder/s | Median | 95. Perzentil | 99. Perzentil | GPU pro Bild im Mittel |
|---|---:|---:|---:|---:|---:|---:|
| Fest | 27 | 60,02 | 16,62 ms | 17,07 ms | 19,66 ms | 16,25 ms |
| Schwenk | 26 | 57,77 | 17,23 ms | 17,84 ms | 18,98 ms | 16,92 ms |

Gegenüber dem vorigen Durchlauf war jeweils ein Trupp mehr gleichzeitig
sichtbar. Die mittlere GPU-Zeit pro Bild stieg um 0,02 ms bei fester Kamera
und um 0,26 ms beim Schwenk. Das 95. Perzentil der Bildzeiten mit
Simulationsschritt betrug 21,05 ms bzw. 27,03 ms.

# Gärten und Seitenweg an Graben C · 20. Dezember 2026

Der damalige Prüflauf erreichte sechs Sekunden Restzeit in Schritt 97
der Grabenherrschaft. Bei der Auswahl eines
einzelnen Infanterietrupps außerhalb eines Zuges stehen Vorrücken, Deckung,
Stellung und Halt als erste Gruppe neben dem Porträt. Freigeben bleibt
über J erreichbar. Die Leiste war im Vollbild und im 1024 × 640 Pixel
großen Fenster vollständig sichtbar.

Die Grabenkarte von Pozières enthält 14 Mauerabschnitte und 122 Gruppen
von Trümmern. Die Prüfung am Gartentor umfasst den Wechsel zwischen
freiem Feld, Trichter, eigenem und gesichtetem Gebäude, Ruine und
Infanterie. Neben C liegen beide Radspuren tiefer als der Mittelstreifen.
Alle 12.160 Messungen an Feldmitten und 2.080 an Bauecken bestanden
die Höhenprüfung. Die Graben- und Flaggenprüfungen liefen für beide
Seiten in Pozières und Beaumont-Hamel jeweils mit und ohne Grabenherrschaft.

Bei der Zoomfahrt betrug die Bilddifferenz an den Übergängen bei
3,8, 10, 18 und 25 jeweils 25,87, 17,56, 7,80 und 11,85. Die Mediane
der zugehörigen Bildfolgen lagen bei 25,73, 17,13, 7,79 und 11,81.

Der [Belastungstest](Erweiterungen.md#bildzeiten-vergleichen) auf dem M2 Pro
lief mit 46 Trupps bei Zoom 10 und 3456 × 2168 Pixeln. Beide Messungen
umfassten 480 Bilder von Schritt 727 bis 759 mit einer Obergrenze von 60 Bildern/s.

| Kamera | Trupps im Bild, höchstens | Bilder/s | Median | 95. Perzentil | 99. Perzentil | GPU pro Bild im Mittel |
|---|---:|---:|---:|---:|---:|---:|
| Fest | 26 | 59,88 | 16,59 ms | 17,20 ms | 18,51 ms | 16,23 ms |
| Schwenk | 25 | 58,59 | 16,94 ms | 17,57 ms | 19,28 ms | 16,66 ms |

Gegenüber dem vorherigen Durchlauf stieg die mittlere GPU-Zeit pro
Bild um 0,55 ms bei fester Kamera und um 0,24 ms beim Schwenk.
Das 95. Perzentil der Bildzeiten mit Simulationsschritt betrug
30,57 ms bzw. 28,71 ms.

# Bewuchs, Gebäudeschäden und Infanterie an Graben C · 20. Dezember 2026

Auch der vorherige Durchlauf hielt Schritt 97 der Grabenherrschaft fest.
Die Infanterie bewegt sich über (38,27) auf (41,27)
zu. Sechs Sekunden bleiben bis zur Einnahme. Der [Prüflauf](Erweiterungen.md#bildzeiten-vergleichen)
aktualisiert die Animation 16-mal pro Spielschritt und hält sie für die
Aufnahmen an. Beinhaltung und Fußwinkel blieben über alle Kameragrößen
hinweg erhalten.

Im Radius von fünf Feldern um C stehen 1.083 zusätzliche Grasbüschel und
Blühpflanzen, auf der gesamten Grabenkarte 32.323. Die Sträucher sind
dabei ausgenommen. Die höchsten Halme maßen 18,6 cm, die Ähren
23,4 cm. Beim Ausblenden der neuen Gräser um Zoom 18 betrug die
Bilddifferenz 7,73 bei einem Median von 7,73 über die Fahrt. Die übrigen
Übergänge bei 3,8, 10 und 25 lagen bei 25,90, 17,00 und 11,55 gegenüber
den Medianen von 25,76, 16,58 und 11,53.

Alle vier Hausformen bestanden die Modellprüfung in fünf Schadensstufen
und drei Detailstufen. Die Nahaufnahmen zeigen unter anderem die
Fensterbesatzung hinter dem abgesplitterten Putz. Graben- und
Flaggenprüfung liefen in Pozières und Beaumont-Hamel jeweils im
HQ-Gefecht und in der Grabenherrschaft.

Beim Belastungstest an C erhielten 46 Trupps Einnahmeaufträge. Die Messung
umfasste wie im vorherigen Lauf je 480 Bilder von Schritt 727 bis 759 bei
Zoom 10 auf dem M2 Pro mit 3456 × 2168 Pixeln und einer Obergrenze von 60
Bildern pro Sekunde.

| Kamera | Trupps im Bild, höchstens | Bilder/s | Median | 95. Perzentil | 99. Perzentil | GPU pro Bild im Mittel |
|---|---:|---:|---:|---:|---:|---:|
| Fest | 26 | 59,98 | 16,64 ms | 17,23 ms | 24,97 ms | 15,68 ms |
| Schwenk | 25 | 59,27 | 16,70 ms | 17,25 ms | 25,24 ms | 16,42 ms |

Die GPU brauchte bei fester Kamera im Mittel 1,14 ms mehr pro Bild, beim
Schwenk 1,16 ms mehr. Bei den 32 Bildern mit Simulationsschritt lag das
95. Perzentil der Bildzeit bei 34,24 bzw. 34,58 ms.

# Graben C vor der Überarbeitung von Wiese, Dorf und Trupp · 20. Dezember 2026

Für den getrennten Belastungstest an C bestätigten beide Seiten je 23
Einnahmeaufträge. Je ein Lauf mit fester und bewegter Kamera auf dem
Apple M2 Pro, macOS-Export von Godot 4.8 .NET, Metal 4, Forward+, FXAA,
3456 × 2168 Pixel, Zoom 10, klassische KI und 60 FPS als Obergrenze.
Die Messung umfasst jeweils 480 Bilder von Schritt 727 bis 759.

| Kamera | Höchstens sichtbare Bodentrupps | Median | 95. Perzentil | 99. Perzentil | GPU pro Bild im Mittel |
|---|---:|---:|---:|---:|---:|
| Fest | 26 | 16,65 ms | 17,26 ms | 20,07 ms | 14,54 ms |
| Schwenk | 25 | 16,60 ms | 18,71 ms | 25,20 ms | 15,26 ms |

Im Mittel erreichten beide Läufe rund 60 Bilder pro Sekunde. Bei den
32 Bildern mit Simulationsschritt lag das 95. Perzentil bei 30,20 bzw.
29,59 ms. Die frühere Frontmessung wartet auf den ersten umkämpften
Abschnitt und führt in dieser Version zu B. Ihre Bildzeiten sind daher
kein direkter Vorher-nachher-Vergleich für C.

Die Prüfungen für Gebäude, Flaggen, Gräben und Detailwechsel liefen auf
beiden Karten. In Pozières prüfte die App 85 Grabenfelder und 30 Leitern.
Bei der Zoomfahrt an den drei Detailgrenzen 3,8, 10 und 25 lagen die
Bilddifferenzen bei 25,80, 16,72 und 11,56 gegenüber den Medianen von
25,70, 16,39 und 11,53 der jeweiligen Fahrt. Auch Pakettest, Bedienung,
Spielabnahme und der Bildvergleich des 3D-Ausschnitts bestanden.

# Oberer Bildschirmrand im macOS-Vollbild · 19. Dezember 2026

Auf dem MacBook mit 3456 × 2234 Pixeln beginnt das Vollbildfenster
bei Y = 66 und ist 2168 Pixel hoch. Beim Verlassen der Spielfläche nach
oben meldete Godot `MouseExited`. Vor der Korrektur stand die Karte bei
Y = 64 und Y = 0 still. Der bisherige Test erreichte nur den Rand
innerhalb des Fensters.

Für die Vergleichsmessung in der laufenden Partie bewegte ein temporärer
Test den Systemzeiger dreimal an den oberen Bildschirmrand. Bei jedem
Anlauf schwenkte die Kamera nach oben. Sie bewegte sich auch beim Halten
am Rand weiter. Zurück über der Kopfleiste blieb die Karte stehen.
Im Fenstermodus löste die Titelleiste keinen Schwenk aus.

Die [automatische Prüfung](../Game/PositionOrderCheck.cs) verwendet dieselben
Maße mit versetztem Bildschirmursprung. Sie prüft zusätzlich, dass Zeiger
auf Nachbarbildschirmen den Schwenk nicht auslösen.

# Baumenü, Kartenrand und Abwahl · 19. Dezember 2026

Der macOS-Export bestand `--abnahme --fensterstart --klein` mit zwölf
HQ-Gefechten und zwölf Partien Grabenherrschaft. In Beaumont-Hamel und
Pozières prüfte der Lauf für beide Seiten die folgenden Eingaben.

- [Gebäudemenüs](../Game/TrainingCheck.cs) öffnen sich beim Überfahren
  der Zeile von HQ, Kaserne und Waffenfabrik. Die Prüfung wartet auf das
  gezeichnete Menü, fährt diagonal zum ersten **+1** und prüft nach dem
  Scrollen die Bestellung in der letzten Kaserne. Ein leerer Bauplatz
  und ein Gebäude im Bau öffnen kein Menü.
- Der [Kameratest](../Game/PositionOrderCheck.cs) misst links, oben und
  unten Stillstand am inneren Spielfeldrand und noch sechs logische Pixel
  vor dem Fensterrand. Zwei Pixel vor dem Rand bewegt sich die Karte.
  Rechts betrug die Strecke bei Zoom 10 weiter 112,7 Pixel in 0,25 Sekunden.
- [Esc](../Game/ExportCheck.cs) hebt die Auswahl beim Marsch auf und
  lässt den Auftrag bestehen. Erst ein zweites **Esc** pausiert.
  Der [Bedienungstest](../Game/ControlsCheck.cs) prüft zusätzlich die
  Mehrfachauswahl und den Abbruch einer Zielwahl.

Der erste F11-Lauf im Debug-Build blieb beim Rückweg ins Fenster im
Vollbild. Die Wiederholung im Debug-Build und beide Startmodi der
exportierten App bestanden den Test. Alle 22 Übungsläufe bestanden.
In Serre blieben bei Zoom 10 auf beiden Seiten alle 39 Trupps sichtbar.
Der Median betrug 8,30 bis 8,33 ms pro Bild.

Im [Kampagnentest](../Game/SommeCheck.cs) lösen die Testbefehle in
Beaumont-Hamel und Pozières die Verstärkungszüge nach der vollständigen
Ausbildung auf. So kämpfen die Trupps wie im Vergleichslauf des Spielkerns
selbstständig. Im normalen Spiel bleiben Züge beim Offizier.

# Zugausbildung, Baugebiet und Granattrichter · 19. Dezember 2026

Der App-Export lief auf dem M2 Pro mit Godot 4.8, Metal und Forward+.
Die Signaturprüfung umfasste beide Architekturen. Der Pakettest startete
alle Karten und Spielmodi. `--abnahme --fensterstart --klein` schloss
zwölf HQ-Gefechte und zwölf Partien Grabenherrschaft ab.

- Für beide Karten und Seiten prüft die [Gebäudebedienung](../Game/TrainingCheck.cs)
  den Weg vom Bild über den Zwischenraum zur Bestellung, die Auswahl
  des Gebäudes, das mehrfache Bestellen in Pause und die Wiederwahl einer
  eigenen Vorlage. Die F11-Prüfung bestand bei Vollbild- und Fensterstart.
  Im ersten Fensterlauf blieb der zweite Wechsel innerhalb der zwölf
  Sekunden aus. Der erneute Lauf mit denselben Parametern bestand.
- `--kasernen` prüfte 936 Standorte mit je fünf und zehn Trupps plus Offizier.
  Der Spielkern prüft zusätzlich den Storno über mehrere Kasernen, die
  Erstattung bezahlter Aufträge und die Freigabe ausgebildeter Trupps.
- [Trefferprüfungen](../Checks/Explosions.cs) betreffen beide Seiten,
  Nachbarfelder, Eigenbeschuss, Zielwahl, Gebäudeflächen und Deckung beim
  Folgetreffer. Auf beiden Karten stimmten die Bodenhöhen nach einem
  Einschlag und nach dem Neustart mit dem Spielkern überein.
- Die Netzwerkprüfungen mit `--netzwerk` und der lokale Godot-Test
  `--netzwerktest` im Debug-Build liefen mit Protokollversion 3.

Bei 1024 × 640 und Zoom 10 zeigte der Fronttest mit `--vergleich --serre`
bis zu 32 Trupps gleichzeitig. Über 480 Bilder lag der Median bei 8,28 ms
und das 95. Perzentil bei 9,46 ms. In Pozières mit 46 Trupps zu Beginn und
bis zu 16 im Bild lagen die entsprechenden Zeiten bei 8,28 und 9,37 ms.
Die Aufstellung des Fronttests enthält nun die für die Ausbildung
erforderlichen Offiziere.

# Beenden nach einer großen Übung · 18. Dezember 2026

Nach „Beenden“ in der Pause von Beaumont-Hamel blieb das letzte Bild
der freien Übung sichtbar. Laut macOS-Protokoll endete der Prozess mit
Status 0. Der Fensterserver ersetzte das Spielfenster durch ein Standbild
und entfernte den Vollbildbereich erst rund 206 Sekunden später.

[Redoubt](../Game/Lobby.cs) fordert jetzt zuerst das Verlassen des
Vollbilds bei macOS an. [Godot 4.8](https://github.com/godotengine/godot/blob/4.8-stable/platform/macos/display_server_macos.mm#L2194-L2199)
setzt beim Zuweisen des Fenstermodus das Vollbildkennzeichen sofort zurück.
Beim direkten Aufruf von `toggleFullScreen:` aktualisiert Godot es erst
[nach dem Wechsel](https://github.com/godotengine/godot/blob/4.8-stable/platform/macos/godot_window_delegate.mm#L157-L168).
Währenddessen bleiben die Simulation und weitere Eingaben gesperrt.
Bleibt die Bestätigung aus, beendet Redoubt das Warten nach 2,5 Sekunden
mit einer Warnung und schließt das Spiel.

Der [Beendentest](Erweiterungen.md#prüfen-auf-macos) lief im signierten
macOS-Export auf einem M2 Pro mit Metal und Forward+. Die Zeit vom Klick
bis zum Prozessende umfasst den Wechsel zurück zum Schreibtisch.

| Ausgangslage | Auflösung | Läufe | Zeit bis zum Prozessende |
| --- | --- | ---: | ---: |
| Freie Übung in Beaumont-Hamel, 104 eigene Trupps beim Angriff | 3456 × 2168 | 3 | 0,727–0,731 s |
| Freie Übung in Pozières, 104 eigene Trupps beim Angriff | 3456 × 2168 | 3 | 0,732–0,805 s |
| Pause kurz nach Gefechtsbeginn | 3456 × 2168 | 1 | 0,730 s |
| Hauptmenü | 3456 × 2168 | 1 | 0,743 s |
| Freie Übung in Beaumont-Hamel im Fenster | 1280 × 800 | 1 | 0,184 s |

Alle neun Prozesse endeten mit Status 0. In allen acht Vollbildläufen
entfernte macOS den jeweiligen Vollbildbereich vor dem Beenden der App.
Eine zweite Schließanforderung während des Wechsels blieb ohne Wirkung.
Auch beim separaten Test mit ⌘Q im Hauptmenü entfernte macOS den
Vollbildbereich, bevor Redoubt das Fenster schloss.

# Leistungsaufnahme im Gefecht · 18. Dezember 2026

Der macOS-Export bietet **30, 40 und 60 FPS**. Die neue Vorgabe von
30 FPS halbiert die Zahl der zu zeichnenden Bilder. Der
Abstand zwischen zwei Bildern steigt dadurch von 16,7 auf 33,3 ms.
Die Spieluhr läuft mit vier Schritten pro Sekunde weiter. Kleine
Truppsymbole kommen aus einer gemeinsamen Textur. Bei unveränderter
Beinhaltung entfällt die erneute Berechnung beider Knie und Hüften.
Die .NET-Laufzeit optimiert Methoden beim ersten Aufruf. Das kann Arbeit
aus dem Gefecht zum Start der Partie verschieben.

## Vergleich der Standardeinstellungen

Apple M2 Pro, macOS, Godot 4.8 .NET, Metal 4, Forward+, 3456 × 2168
Pixel, Zoom 10, FXAA, SSAO, Schatten und alle Effekte. Als Referenz
diente `1d2136e` mit der erweiterten Zeitmessung. Pro Karte wechselten
sich zunächst drei Starts der Referenz bei 60 FPS mit drei Starts der
optimierten Fassung bei 40 FPS ab. Danach folgte eine eigene Messreihe
mit drei Starts pro Karte bei 30 FPS. In Beaumont-Hamel lag die GPU nahe
an der Zielmarke. Zwei weitere Paare mit 60 und 30 FPS erweitern dort die
Stichprobe auf fünf Läufe pro Stand. Der Benchmark setzte das Bildlimit
bei jedem Start explizit. Für die letzten beiden Paare kam der fertige
Export mit 30 FPS als neuer Voreinstellung zum Einsatz.

Die Tabelle vergleicht die Mediane der alten und neuen Vorgabe
(60 → 30 FPS). Bei bewegter Kamera gab es jeweils einen Durchlauf
pro Ort, Bildrate und Fassung. Die [einzelnen Messwerte](Energie-macOS.csv)
enthalten auch die Bildabstände P95, P99 und P95 bei Simulationsschritten.

Alle Läufe starteten mit 46 Trupps und dem klassischen Gegner.
Nach 55 Bildern Vorlauf folgten acht Spielsekunden mit 32 Schritten
in Beaumont-Hamel an A (582–614) und Pozières an C (569–601).
Die feste Kamera zeigte bis zu 15 beziehungsweise 12 Trupps.

| Ort und Kamera | CPU des Spiels (mW) | GPU gesamt (W) | CPU-Zeit (ms/s) | GPU-Zeit (ms/s) |
| --- | ---: | ---: | ---: | ---: |
| Beaumont-Hamel, fest | 309,5 → 74,1 (-76,1 %) | 9,76 → 6,33 (-35,2 %) | 359,5 → 335,0 (-6,8 %) | 745,7 → 368,6 (-50,6 %) |
| Pozières, fest | 235,5 → 75,5 (-67,9 %) | 9,67 → 4,80 (-50,4 %) | 453,2 → 325,2 (-28,2 %) | 714,5 → 356,8 (-50,1 %) |
| Beaumont-Hamel, Fahrt | 549,2 → 102,2 (-81,4 %) | 14,28 → 6,32 (-55,7 %) | 319,8 → 328,8 (+2,8 %) | 774,3 → 384,7 (-50,3 %) |
| Pozières, Fahrt | 393,4 → 99,8 (-74,6 %) | 10,09 → 6,60 (-34,6 %) | 410,8 → 335,0 (-18,4 %) | 749,7 → 369,8 (-50,7 %) |

In beiden Szenen sank die geschätzte Leistungsaufnahme von CPU und GPU
jeweils um mehr als 30 %. Die CPU-Zeit des Prozesses pro Sekunde sank
bei fester Kamera um 6,8 % und 28,2 %. Bei der Kamerafahrt in Beaumont-Hamel
stieg sie um 2,8 %. Der Energiegewinn lässt sich daher nicht direkt auf
die CPU-Auslastung übertragen.

Im ersten Vergleich mit drei Läufen pro Karte und fester Kamera sank
die Leistungsaufnahme der GPU bei 40 FPS in Beaumont-Hamel um 20,2 %
und in Pozières um 43,3 %. Deshalb sind 30 FPS voreingestellt. Je ein
zusätzlicher Durchlauf der neuen Fassung mit unveränderten 60 FPS
ergab gegenüber den ersten drei Referenzläufen pro Karte 37,9 %
beziehungsweise 33,2 % weniger CPU-Instruktionen pro Sekunde.
Die GPU-Zeit blieb bei 60 FPS nahezu gleich, der Schätzwert für die
Leistungsaufnahme der GPU lag in beiden Einzelläufen höher.
Die GPU-Ersparnis hängt damit wesentlich von der Bildrate ab. Das frühere Ziel aus
#97, bei 60 FPS beide
Zeiten je Bild um 30 % zu senken, bleibt offen.

## Messverfahren

- Der [Fronttest](Erweiterungen.md#bildzeiten-vergleichen) liest den
  macOS-Zähler `ri_energy_nj` für den Prozess am Anfang und Ende der
  Messung aus. Die Differenz in Millijoule geteilt durch die verstrichene
  Zeit in Sekunden ergibt den Schätzwert in Milliwatt.
- Ein separater Messprozess las am Testgerät den Kanal `GPU Energy`
  der Gruppe `Energy Model` mit IOReport aus. Die Differenz der Zählerstände
  in Nanajoule zwischen den Messpunkten etwa sieben und eine Sekunde vor
  Ausgabe von `FRONTDATEN` ergibt die Energie für rund sechs Sekunden
  innerhalb des Gefechts. Die CSV enthält Zeit, Joule und mittlere Watt.
  Der Kanal umfasst die gesamte GPU einschließlich anderer Anwendungen.
  Der Wert schwankt mit der Systemlast. Die Messung erfasst weder die
  Leistungsaufnahme des gesamten Macs noch die Akkulaufzeit.

## Funktionsprüfung

`./pruefen.sh`, macOS-Universal-Export, Signaturprüfung und Pakettest
bestanden. Die Abnahme umfasste außerdem `--anzeigetest`,
`--bedienung --klein`, `--abnahme --klein`, `--hudtest`, `--feldtest`
und den Leerlauf. Die Bildkontrolle erfasste den Kartennamen im kleinen
Fenster, beide Farben der Truppsymbole, die Gruppenleiste, Kamerafahrt,
Übersicht und Nahansicht. Die Zeitmessungen liefen ohne Bildaufnahmen.

# Geführter Grabenangriff und Rückzug · 18. Dezember 2026

Die [Prüfung mit `--grabenangriff`](../Checks/TrenchSweep.cs) umfasst
beide Spielseiten. Auf einer verzweigten Linie mit nur einem Ausstieg
folgen die Angreifer mit und ohne versteckten Verteidiger bis zum
Sichtkontakt denselben Wegen. Sie überprüfen alle 20 Felder, bekämpfen
den Verteidiger im Seitenast und reagieren auf spätere Verstärkung.
Der nächste Zugrückzug nimmt auch die zuvor einzeln angehaltenen Trupps mit.

| Prüfablauf | Ergebnis |
| --- | --- |
| Offizier mit einem Infanterietrupp auf fünf Übungskarten und zwei Varianten mit Grabenherrschaft | Der Trupp durchsucht die gewählte Linie in allen 14 Fällen. |
| MG vor dem Graben, persönlicher Halt für einen der beiden Angreifer | Ein anderer Trupp übernimmt. Der Hauptteil passiert das MG noch während des Kampfes. Der Zug erkennt auch eine zweite Stellung am gesicherten Graben. |
| Führungsausfall mit und ohne Gesamtrückzug | Der Ersatzoffizier übernimmt die unterbrochene Suche. Nach dem Gesamtrückzug bleibt sie beendet. |
| Drei volle Züge gegen die Gegenseite im freien Üben, elf Abbruchzeitpunkte je Seite und Kartenvariante | 154 Gesamtrückzüge bestanden. Nach dem Abbruch bei Schritt 20 folgten 14 zweite Angriffswellen mit erneutem Rückzug. |
| Drei volle Züge gegen zwei Verteidiger an den Grabenenden und ein MG auf Beaumont-Hamel und Pozières | 32 Gesamtrückzüge mit den vier Marschtaktiken bestanden, je zur Hälfte bei MG-Kontakt und nach erfolgreicher Suche. |

Der Test prüft die Reservierungen sofort beim Befehl und die getrennten
Halteplätze in jedem Schritt. Nach der Versorgung kehren die überlebenden
Trupps in die eigenen Gräben oder bei voller Linie in die Bunker zurück.
Die reguläre Prüfung enthält auch die drei Fälle aus dem Belastungstest.
In Serre und Beaumont-Hamel mit Grabenherrschaft blockieren bei
Schritt 205 sichtbare Gegner den Ausstieg. Der eingeschlossene Trupp
reserviert sofort einen eigenen Platz. In Longueval beginnt der Rückzug
bei Schritt 160. Ein Sanitäter verlässt seinen Posten noch einmal, um
einen Verwundeten zu versorgen. Erst wenn alle Überlebenden 16 Takte
in Folge ihre Posten halten, gilt die Rückkehr als abgeschlossen.

Die 32 bisherigen Angriffe mit 32 bis 64 einzeln befehligten Trupps
bestanden ebenfalls. Die beiden Vergleichsserien mit `--zugtaktik`
und `--zugtaktik --sprungwechsel` lieferten in allen 2.560 Fällen
dieselben Ergebnisse wie vor der Änderung.

Der [Eingabetest](../Game/ExerciseCheck.cs) prüft Linksklick, **G**,
**Umschalt + G** und den anschließenden Gesamtrückzug per **Umschalt + T**.
Der signierte macOS-Export bestand die Abnahme bei 1024 × 640 im Fenster,
den Pakettest, den Somme-Test und die Übungsspiele. Die Bedienungstests
bestanden bei 3456 × 2168 im randlosen Fenster und im nativen Vollbild
sowie bei 1024 × 640 im Fenster. Mehrere Vollbildwechsel überschritten
zunächst das Zeitlimit. Ein Lauf mit Aufnahmen stürzte beim Beenden
ab. Die Wiederholungen mit und ohne Aufnahmen einschließlich F11 und
die separaten Beendentests aus Hauptmenü und Pause verliefen fehlerfrei.
Die Ursache des einmaligen Absturzes ist offen.

# MG-Nester und Geschütze · 18. Dezember 2026

Die [Vergleichsbilder und historischen Vorbilder](Somme-1916.md#mg-und-artillerie-im-juli-1916)
zeigen die vier Paare in der Spielansicht. Der macOS-Export wurde auf
Beaumont-Hamel und Pozières mit `--benchmark --waffen --macbook --kompakt`
geprüft, für Pozières zusätzlich mit `--pozieres`. Die Prüfung umfasst
beide Seiten, alle drei Detailstufen, Feuer, Pause, Laden, Verlegung
und die Trümmer nach der Zerstörung.

Die Messung verwendet eine feste Szene mit acht feuernden Waffen und
32 Infanterietrupps. Nach 60 Bildern zum Aufwärmen folgen je 180 Messbilder.
KI und Wegfindung laufen in dieser Szene nicht mit. Die Bildraten gelten
für den M2 Pro mit Metal 4, Forward+, FXAA und 2880 × 1800 im Fenster.

| Karte | Zoom | Bilder pro Sekunde im Mittel | Bildzeit im 95. Perzentil |
| --- | ---: | ---: | ---: |
| Beaumont-Hamel | 5 | 79,0 | 12,9 ms |
| Beaumont-Hamel | 10 | 89,4 | 11,6 ms |
| Pozières | 5 | 79,7 | 12,8 ms |
| Pozières | 10 | 89,8 | 11,4 ms |

`./pruefen.sh`, Signaturprüfung, Pakettest, Somme-Test mit Raumklang,
Bedienung, Spiele und Abnahme bestanden. Beim ersten Bedienungstest
überschritt ein F11-Wechsel das Zeitlimit. Beide Wiederholungen mit
Start im Fenster und im Vollbild schlossen alle Wechsel erfolgreich ab.
Die Spielwerte und die Regeln in `Core` blieben unverändert.

# Geordneter Rückzug und gemeinsame Wege · 18. Dezember 2026

[Die Zugprüfungen](../Checks/Retreat.cs) laufen mit `--zuege` für beide
Spielseiten auf den fünf Übungskarten und den beiden Varianten mit
Grabenherrschaft. In 28 Durchläufen starten drei vollständige Züge
aus der Übungsaufstellung oder aus dem Niemandsland. Ab dem Befehl
prüft der Test 360 Spielschritte lang die Ziele aller 39 Fußtrupps.
Infanterie, Scharfschützen und Flammenwerfer erhalten sofort 30 verschiedene
Frontplätze. Nach spätestens 90 Spielsekunden verteidigen sie diese Plätze.
Offiziere, Sanitäter und Pioniere nutzen die übrigen Grabenplätze.
Jeder der 39 Trupps hat ein eigenes Ziel. Auch für die Reserve im Bunker
bleibt je ein eigenes Feld für den Ausstieg frei. Die
[Prüfungen zur Reserve](../Checks/RetreatCover.cs) laufen für beide Seiten.

| Prüfablauf | Ergebnis |
| --- | --- |
| Dieselben Trupps in derselben Reihenfolge mit und ohne Zugführung zurückschicken. | Jeder Trupp besetzt dasselbe Grabenfeld. Ein erneuter Gesamtrückzug lässt die besetzte Linie und die Unterstützung vor Ort. |
| Sechs Trupps an eine Front mit vier Plätzen zurückrufen. Danach einen Frontplatz räumen. | Die ersten vier Ziele liegen vorne, zwei im zweiten Graben. Ein Trupp rückt in die Lücke nach. |
| Sieben weitere Trupps bei voller Linie zurückrufen. Ein Bunker, ein Haus und ein Trichter sind frei. | Drei Trupps belegen den Bunker länger als zehn Sekunden. Das Haus liegt näher am Graben und wird vor dem Trichter vergeben. Die letzten beiden Trupps halten die Stellung im Liegen. |
| Der Trupp mit dem letzten Grabenplatz fällt auf dem Rückweg unter MG-Feuer. | Der Pionier ändert innerhalb einer Spielsekunde sein Marschziel vom Haus zum freien Grabenplatz und besetzt ihn. |
| Den Rückzugsbunker zum Einsturz bringen. In einem weiteren Versuch das Zielhaus während des Anmarschs zerstören. | Der Sanitäter verlässt den Bunker. Der Pionier gibt das Haus als Ziel auf. Beide erreichen jeweils den freien Trichter. |
| Einen Offizier durch eine besetzte Leiter direkt in ein Haus schicken. Danach einen Pionier zurückrufen. | Die Wache bleibt stehen, der Offizier bezieht das Haus und der Pionier nutzt den nächsten Trichter. |
| In der Übung sechs Kampftrupps mehr zurückrufen, als an der Front Platz haben, sofern im zweiten Graben mindestens sechs Felder frei sind. | Die Front ist vollständig besetzt. Sechs Kampftrupps und je nach Platz bis zu neun weitere Fußtrupps stehen im zweiten Graben. |
| Bei voller Front einen Nachzügler durch die einzige besetzte Leiter schicken. | Er erreicht den zweiten Graben. Alle Verteidiger bleiben durchgehend auf ihren ursprünglichen Plätzen. |
| Beide Leitern eines vollen Grabens besetzen und außerhalb einen Verwundeten platzieren. Nach der Versorgung den Sanitäter per Einzelbefehl abziehen. | Der Sanitäter passiert den Posten und kehrt nach der Behandlung auf seinen Platz zurück. Erst nach dem Einzelbefehl rückt ein Pionier nach. |
| Alle vier Taktiken unter MG-Feuer einsetzen. | Die Sicherung feuert beim Absetzen. Bei wechselseitiger Sicherung übernimmt die zweite Gruppe erst nach Ankunft in Schussweite. Kontaktverlust, Einschlagwarnung und Einzelbefehl lösen die Nachhut. |
| Einen Sanitäter mit einem leicht verwundeten Kameraden und einem schwerer verwundeten Trupp außerhalb des Zuges einsetzen. | Der Kamerad kommt zuerst. Ein entfernter Verwundeter bleibt unversorgt, bis ihn ein Zugmitglied sieht. Ballonsicht allein genügt nicht. Der Sanitäter kehrt zum Zug zurück. |
| Mit **Umschalt + T** einen Offizier aus dem Haus und einen Pionier von der Reparatur zurückrufen. Einen zweiten Versuch mit gesperrtem Rückweg durchführen. | Beide brechen ihren Einzelauftrag ab. Bei gesperrtem Weg bleibt der Befehl bestehen und der Zug marschiert nach Öffnen des Durchgangs weiter. |

Der [Eingabetest im macOS-Export](../Game/ExerciseCheck.cs) prüft
**Umschalt + T** mit ausgewähltem Offizier und ohne Auswahl. In beiden
Fällen erhalten alle drei Züge den Befehl und die Auswahl bleibt erhalten.
Er prüft die Belegung beim Befehl und nach 90 Spielsekunden. In
Beaumont-Hamel stehen auf der blauen Seite 32 Trupps vorne und sieben
im hinteren Graben. In Pozières stehen 32 Trupps im Graben, sieben weitere
sind in Bunkern geschützt.

Die [Marschprüfung](../Checks/Traffic.cs) mit `--marsch` lässt einen
Offizier und einen Pionier gleichzeitig den Posten eines Verteidigers
kreuzen. Bei Halt und Zielwechsel gehen beide bis zu ihrem jeweils
reservierten Ausgang weiter. Ein zweiter Test führt einen Sanitäter
an zwei Posten vorbei. Sein Ausgang bleibt für Bauten gesperrt.
Ohne freien Ausgang wartet der Trupp vor dem besetzten Feld.

Der Wechseltest umfasste 96 Durchläufe mit 17.541 Eingaben und 87.640
Spielschritten. Die macOS-Abnahme lief auf dem M2 Pro bei 3456 × 2168
Pixeln, die Bedienprüfung bei 1024 × 640 Pixeln. Im Fronttest mit Zügen
starteten jeweils 46 Trupps. Bei Zoom 10 und 2880 × 1800 Pixeln ergaben
480 Messbilder pro Karte ohne VSync folgende Werte.

| Karte | Bilder/s | Bildzeit im Median | 95. Perzentil |
| --- | ---: | ---: | ---: |
| Beaumont-Hamel | 108,0 | 9,02 ms | 10,12 ms |
| Pozières | 106,0 | 9,13 ms | 10,16 ms |

Mit der erweiterten Platzwahl erreichte derselbe Fronttest in
Beaumont-Hamel 106,2 Bilder/s (Median 9,14 ms, 95. Perzentil 10,56 ms)
und in Pozières 103,3 Bilder/s (Median 9,38 ms, 95. Perzentil 10,87 ms).
Die macOS-Abnahme bestand bei 3456 × 2168 und 1024 × 640 Pixeln.
Beim ersten Test im kleinen Fenster fehlte der Hinweis zur Munition.
Bei der vollständigen Wiederholung erschien er wie erwartet. Auch die
separate Bedienprüfung bestand.

# Zugvorlagen und Führungswechsel · 18. Dezember 2026

## Nachprüfung nach Verlusten und bei laufender Ausbildung

| Prüfablauf | Erwartetes Ergebnis |
| --- | --- |
| Nach dem Verlust von zwei Infanterietrupps einen Infanterietrupp und einen Sanitäter bestellen. Danach stornieren oder die Kaserne abreißen. | Der Ersatzplatz für die Infanterie bleibt erhalten. Nur der zusätzliche Sanitäterplatz entfällt. |
| Eine Offiziersserie ohne Änderung bestätigen. | Anzahl, Gruppierung und Fertigstellungstermin bleiben gleich. |
| Einen Offizier am einzigen Kasernenausgang anhalten und mit **J** freigeben. | Er macht nach der Freigabe Platz. Alle drei bestellten Trupps rücken aus. |
| Bei einem bestehenden Zug in einer neuen Vorlage Infanterie und Scharfschützen hinzufügen und wieder abziehen. | Der Entwurf ist leer. Die Zugmitglieder und die laufenden Aufträge sind unverändert. |
| Den vorgeschlagenen Offizier anhalten, den Dialog öffnen, schließen und nach Freigabe erneut öffnen. | Der Vorschlag verschwindet und kehrt ohne weiteren Spielschritt zurück. Nach Bestätigung entfällt er bei anderen Zügen. |
| Einen freien Offizier neben den Überlebenden unter Beschuss einsetzen. | Die Übergabe vor Ort gelingt. Ein vollständig abgeschnittener Offizier wird weiterhin ausgeschlossen. |
| Einen Verteidiger aus automatischer Hausdeckung einem anderen Zug anschließen und diesen verlegen. | Der Trupp verlässt das Haus und folgt dem neuen Offizier. |
| Nach Verlusten das letzte Mitglied eines führungslosen Zugs herauslösen. | Die Zugnummer wird frei. Bereits bezahlter Ersatz bleibt mit bisherigem Fertigstellungstermin in der Kaserne. |

## Bedienung und Leistung

Im macOS-Export prüft `--abnahme` die [Zugplanung](screenshots/spiel/zugvorlage.png)
auf beiden Spielseiten in Beaumont-Hamel und Pozières bei
1024 × 640 und 2880 × 1800 Pixeln.
Im geöffneten Planer steht die Spielzeit still. Der Test beginnt mit
einer leeren Aufstellung, fügt Spezialisten hinzu, füllt mit Infanterie
auf und speichert die Vorlage. Er ändert den Auftrag in der Warteschlange
und storniert ihn per Rechtsklick. Die Einstellung unter **F2** beginnt
bei **Anschluss vorschlagen** und lässt sich durch alle drei Modi schalten.

| Prüfablauf | Ergebnis |
| --- | --- |
| Den laufenden Offiziersauftrag auf **Ohne Vorlage** mit **Freie Infanterie übernehmen** setzen. | Der Fertigstellungstermin bleibt gleich. Fünf Infanterietrupps schließen sich an. Die Kaserne bestellt keine weiteren Trupps. |
| Über **+** beim vierten Zug den [Schützenzug auffüllen](screenshots/spiel/zug-auffuellen.png). | Die Kaserne bestellt drei Infanterietrupps, zwei Scharfschützen, einen Pionier und einen Sanitäter. |
| In Serre mit einem freien Offizier in Sichtweite marschieren und den [Vorschlag](screenshots/spiel/fuehrungswechsel.png) bestätigen. | Nach seiner Ankunft führt der Offizier den Positionsauftrag fort. Der persönliche Halt eines Trupps bleibt bestehen. |

`--zuege` prüft zusätzlich blockierte Wege, ausstehenden Ersatz,
reservierte Plätze, konkurrierende Züge und den gemeinsamen Anschluss
an einen anderen Zug. In `--spiele` nutzt die alliierte Seite den
Vorschlag, die deutsche Seite weist den freien Offizier manuell zu.
Beim Infanteriemassenangriff mit 39 sichtbaren Trupps auf dem M2 Pro
lag die Bildzeit bei 1024 × 640 Pixeln und Zoom 10 oder 29 auf beiden
Seiten im Median zwischen 16,63 und 16,69 ms. Das 95. Perzentil lag
zwischen 17,52 und 17,98 ms bei einer Begrenzung auf 60 Bilder pro Sekunde.

Mit geschlossenem Planer ergaben die beiden Fronttests im Vollbild
bei 3456 × 2168 Pixeln und anfänglich 46 Trupps jeweils 32 Aufrufe
für die Seitenleiste in 480 Bildern. Die Ebenen für Baukarten und
Dialoge blieben in beiden Läufen bei null Aufrufen.

# Baumenü neben dem Gebäude · 18. Dezember 2026

Im macOS-Export prüft `--abnahme` die Baukarten am
[HQ](screenshots/spiel/produktion.png), die sechs Truppentypen der
[Kaserne](screenshots/spiel/kaserne.png), die Geschütze der
[Waffenfabrik](screenshots/spiel/waffenfabrik.png) und den Flugplatz.
Bei zwei laufenden Aufträgen und geöffnetem HQ-Menü zeichneten sich
Seitenleiste und Baumenü in 80 Bildern jeweils fünfmal neu. In dieser
Zeit vergingen fünf Spielschritte. Die Abnahme lief bei 1024 × 640
und 2880 × 1800 Pixeln auf beiden Seiten in Beaumont-Hamel und Pozières.

Mit geschlossenem Menü zeichnete Godot in den beiden Fronttests
(`--benchmark --front --vergleich --hudtest`) keine Baukarten.
Bei Zoom 10 und anfangs 46 Trupps entfielen auf 480 Bilder jeweils
32 Neuzeichnungen der Seitenleiste. Die mittlere Bildzeit (Median)
lag auf dem M2 Pro bei 3456 × 2168 Pixeln in Beaumont-Hamel bei
16,67 ms und in Pozières bei 16,66 ms.

| Prüfablauf | Erwartetes Ergebnis |
| --- | --- |
| HQ auswählen, Seitenleiste einklappen und wieder öffnen. | Das Menü bleibt im Spielfeld. Der Pfeil zum Einblenden der Leiste ist frei. |
| Auf die Baukarte der Kaserne doppelklicken. | Das Menü gibt die Karte frei. Erst ein weiterer Klick legt den Bauplatz fest. |
| Über dem Fabrikmenü das Mausrad drehen, rechts auf **+5** klicken und unten auf die frühere Baufläche klicken. | Zoom, Auswahl und Warteschlange bleiben unverändert. |
| Schwere Artillerie ohne ausreichenden Nachschub bestellen, das Menü oben mit **×** schließen und den Auftrag unten per Rechtsklick stornieren. | Die Fabrik bleibt ausgewählt. Der Auftrag verschwindet aus der Warteschlange. |
| In der Kaserne 22 Trupps bestellen, rechts auf den Pionierauftrag klicken und beim Scharfschützenauftrag auf **×** klicken. | Zunächst bleiben 21, dann 16 Trupps in der Warteschlange. Der Löschhinweis bleibt sichtbar. |

# Seitenleiste und Randscrollen · 18. Dezember 2026

Im macOS-Export prüft `--abnahme` in Beaumont-Hamel und Pozières für
beide Seiten die Auswahl von HQ, Kaserne und Waffenfabrik. Der Test
platziert Gebäude, bestellt Trupps und Geschütze und prüft Bauzeit,
fehlenden Nachschub, Pause, den Wechsel zur nächsten Einheit, Abbruch
und Neubau. Mit zehn Zügen und mehreren Kasernen erreicht das Mausrad
auch die letzte Kaserne, ohne die Karte zu zoomen.

Die folgenden Prüfungen decken schnelle Eingaben und einen
Führungswechsel unter Verlusten ab.

| Prüfablauf | Erwartetes Ergebnis |
| --- | --- |
| In der Zeile **Waffenfabrik** zweimal schnell auf **+ Bauen** klicken, dann den Bauplatz wählen. | Die Vorschau bleibt nach dem zweiten Klick aktiv. Genau eine Waffenfabrik entsteht. |
| Abwechselnd Infanterie und Scharfschützen bestellen, danach abwechselnd leichte und Feldartillerie. Sobald beide Warteschlangen mehrere Seiten füllen, die Kaserne auf der Karte anklicken und den ersten sichtbaren Auftrag per Rechtsklick stornieren. | Der erste Infanterietrupp entfällt. Der Scharfschütze rückt nach. Die Fabrik behält alle Aufträge. |
| Bei gewählter Kaserne **Ctrl + 1**, **⌘ + O**, **⌥ + P** und **⌘ + Rückschritt** an die Spielansicht senden. | Warteschlange, Nachschub, Gebäude und Auswahl bleiben erhalten. |
| Während einer Minikartenfahrt den Zeiger zum oberen Fensterrand bewegen. Im zweiten Durchlauf den Rand vor dem Ende der Fahrt wieder verlassen. | Nur im ersten Durchlauf schwenkt die Kamera nach der Fahrt weiter. |
| In `--zuege` auf beiden Seiten den letzten Trupp verlieren, während sein Ersatzoffizier unterwegs ist. | Der Offizier übernimmt den Verteidigungsauftrag und kann den freien Platz wieder besetzen lassen. |

Bei [zwei laufenden Aufträgen](screenshots/spiel/produktion.png) und
ausgewähltem HQ zeichnete Godot die Seitenleiste in 80 Bildern fünfmal
neu, einmal pro simuliertem Spielschritt. Die Anzeige verwendet die
vorhandenen Fertigstellungszeiten. Sie fordert keine zusätzlichen Bilder an.

Der Kameratest bewegt den Zeiger sechs logische Pixel vor jeden
Fensterrand. Bei Zoom 10 legte die Kamera rechts in 15 Schritten zu
je 1/60 s **112,7 Pixel** zurück. Mit der bisherigen Geschwindigkeit
ergibt dieselbe Beschleunigungskurve am äußeren Rand 86,7 Pixel. Auch
in der Ecke bleibt der Betrag der Geschwindigkeit begrenzt. Über der
Minikarte, im Inneren der Leiste und außerhalb des Fensters hält die
Kamera an.

Der Fronttest mit `--benchmark --front --vergleich --hudtest` lief auf
dem M2 Pro mit Metal bei 3456 × 2168 Pixeln, Zoom 10 und 46 Trupps.
Pro Lauf waren es 480 Bilder mit 32 Spielschritten und 32 Neuzeichnungen
der Seitenleiste. Die letzte Spalte zählt die dabei in C# für die
Seitenleiste reservierten Bytes.

| Karte und Stand | Läufe | Bildzeit im Median | CPU pro Bild | GPU pro Bild | Bytes pro Lauf |
| --- | ---: | ---: | ---: | ---: | ---: |
| Beaumont-Hamel vor der Änderung | 1 | 16,66 ms | 6,20 ms | 12,23 ms | 276 688 |
| Beaumont-Hamel mit Gebäudezeilen | 3 | 16,66 ms | 6,33–7,62 ms | 12,13–12,23 ms | 15 872 |
| Pozières mit Gebäudezeilen | 1 | 16,67 ms | 7,64 ms | 12,25 ms | 15 872 |

Die Bildzeiten schwankten. In Beaumont-Hamel lag das 95. Perzentil zuvor
bei 17,26 ms, danach zwischen 17,39 und 19,24 ms. CPU und GPU erfassen
das gesamte Gefecht. Der Anteil des Balkens lässt sich daraus nicht
einzeln bestimmen.

# Befehlsleiste im macOS-Export · 17. Dezember 2026

Die [Befehlsleiste](Spielhandbuch.md#befehlsleiste) nutzt 16 logische
Pixel der bisherigen Bau- und Ausbildungskarten für die Überschriften.
Der untere Rand bleibt insgesamt 130 Pixel hoch. Minikarte und
Einheitenliste behalten ihren Platz. Bei ausgewählter Kaserne,
Waffenfabrik oder ausgewähltem Flugplatz bleibt die Warteschlange
in voller Höhe erhalten.

Die Abnahme kombiniert die sechs Bodentruppentypen des ersten Übungszugs
in Beaumont-Hamel und drei schwere Geschütze als siebte Gruppe. Für alle
127 nicht leeren Auswahlen prüft sie die Zuordnung der Befehle, die Breite
der Überschriften und Schaltflächen sowie die Abstände zur Minikarte und
zu den benachbarten Schaltflächen. Die folgenden Klicktests ergänzen diese Prüfung.

| Auswahl | Prüfschritt |
| --- | --- |
| Infanterie | **Mehr** öffnen, mit F11 das Fenster wechseln, Patrouille und Zielbuchstaben prüfen. |
| [Ganzer Zug](screenshots/spiel/spezialfaehigkeiten.png) | Fünf Zugaufträge rechts prüfen. Unter **Weitere** einen Hinterhalt starten und die Vorschau abbrechen. |
| Führender Offizier | Ein Mitglied mit **Stellung** binden. Zwölf von dreizehn Mitgliedern können folgen. Unter **Zug** Ziel B anklicken. Nach **Halt** an der bisherigen Stelle auf **Freigeben** klicken und die Fortsetzung prüfen. |
| [Geschütze und Fußtrupps](screenshots/spiel/befehlsleiste.png) | Alle vier Feuerbefehle bleiben erreichbar. **Stellung** lässt das Artilleriefeuer weiterlaufen. **Freigeben** und **Feuer einstellen** bleiben am selben Platz. Der Feuerstopp lässt die Stellung der Fußtrupps bestehen. |
| Zug mit Geschützen | **Position** bleibt rechts sichtbar. Das Menü **Zug** enthält die weiteren Zugaufträge und passt ins Spielfeld. |

`./pruefen.sh`, Pakettest, Abnahme im kleinen Fenster und 22 Übungsläufe
bestanden. Die Bedienungsprüfung im randlosen Fenster maß im normalen
Gefecht 1232 × 688 logische Pixel Spielfeld bei 1024 × 640 Bildpunkten
und 1488 × 851 bei 3456 × 2168. Das Übungsheft belegt oben zusätzlich
56 logische Pixel. Bei der Messung in Serre waren bei 1024 × 640 auf
beiden Seiten und bei Zoom 29 und 10 alle 39 Trupps sichtbar. Auf dem
Apple M2 Pro lag der Median der Bildzeiten zwischen 8,16 und 8,47 ms,
das 95. Perzentil zwischen 9,24 und 9,34 ms.

Die Abnahme bestand auch im nativen Vollbild mit 3456 × 2168 Pixeln.
Bei mehreren Starts meldete macOS zunächst Vollbild in Fenstergröße.
Die Abnahme lief mit `--fullscreen --resolution 3456x2168`. Beide
Bedienungstests bestanden anschließend ohne vorgegebene Auflösung.
F11 wechselte mit offenem Menü von 1024 × 640 ins Vollbild und zurück
sowie vom Vollbild zu 1280 × 800 und zurück. Nach dem Wechsel stimmten
Hinweis, angeklickter Buchstabe und Zielauftrag überein.

# Befehlsvorrang und Marschtaktiken

Am 17. Dezember 2026 wurden die [Taktiken der Trupps und Offiziere](Taktik.md)
mit dem Stand `fb76efb` verglichen. In Serre liefern **Feindkontakt** und
**Sprungwechsel** je 40 Aufstellungen auf zwei Seiten mit vier F2-Stufen.
Das ergibt je 320 Versuche pro Taktik und Übung. Die Verluste zählen alle
Versuche einschließlich Fehlschlägen und Verlusten des Offiziers.

| Marschtaktik | Feindkontakt erfüllt | Verluste | Sprungwechsel erfüllt | Verluste |
| --- | ---: | ---: | ---: | ---: |
| Geschlossen | 284/320 | 72 | 192/320 | 132 |
| Flexibel | 320/320 | 8 | 320/320 | 9 |
| Auftragsorientiert | 320/320 | 8 | 320/320 | 6 |
| Überschlagend | 320/320 | 45 | 288/320 | 77 |

**Flexibel und Auftragsorientiert bleiben getrennt.** Bei gleicher Seite,
Aufstellung, F2-Stufe und gleichem Startwert unterscheiden sich die
Messwerte in 33 der 320 Paare bei Feindkontakt und 52 der 320 Paare
beim Sprungwechsel. In 77 dieser insgesamt 85 Fälle weicht die Dauer ab.
Beim Sprungwechsel verlor der auftragsorientierte Zug dreimal einen
Trupp weniger. Die beiden Übungen bilden nur einen Teil der Spielsituationen ab.

**Deckung während eines Sprungs bleibt möglich.** Eine Variante, die
den Deckungswechsel der vorrückenden Gruppe bei direktem Beschuss
unterband, verlängerte 15 Märsche. In sechs davon blieben je 45 Lebenspunkte
weniger übrig. Eine zweite Variante mit eingeschränkter Deckungssuche und
festen Sprungplätzen verlängerte ebenfalls 15 Märsche. Drei Züge behielten
je 27 Lebenspunkte mehr, sechs verloren je 88 zusätzliche Lebenspunkte.
Beide Varianten wurden verworfen. Ein Trupp kann weiter Deckung suchen
und dabei den Sprung unterbrechen. Der Zug behält sein Marschziel.

Die beiden CSV-Dateien aus den folgenden Läufen stimmen für alle 2.560
Versuche jeweils bytegenau mit der Ausgangsversion überein. Die gezielt
geänderten Fälle wie Rückzug während einer Reparatur oder Hausdeckung
prüft [OrderPriority.cs](../Checks/OrderPriority.cs) für beide Seiten.

**Doppelte Einträge.** Bei Auswahl des Offiziers oder des ganzen Zugs
steht **Verteidigen** direkt in der Leiste. Der zweite Eintrag **Gebiet
verteidigen** im Zugmenü entfällt dort. Bei einem Untergebenen bleibt er über das Menü
zugänglich. Ein Teilangriff erscheint nur, wenn mindestens zwei Gruppen
der Auswahl angreifen können. Die Zielbuchstaben für **Einnehmen**
stehen bei Einzelbefehlen unter **Mehr** und bei Zugaufträgen unter **Zug**.
**Halt** und **Stellung** bleiben getrennt. Nur bei Stellung versorgt ein
Sanitäter am Platz weiter.

**Weitere Prüfungen.** `--wechsel 12` prüfte 17.411 Eingaben in 96 Läufen.
Die Protokolle von `--eingriffe 10` sind für alle 960 Partien unverändert.
Von 13.863 Aufträgen wurden 13.834 angenommen. In 29 Fällen fehlte ein
freier Platz an der Zone. Pakettest, Abnahme, Bedienung und 22 Übungsläufe
bestanden im macOS-Export. In Serre waren bei 1024 × 640 auf beiden Seiten
in Zoom 29 und 10 jeweils alle 39 Trupps sichtbar. Der Median der
Bildzeit lag auf dem M2 Pro zwischen 8,28 und 8,31 ms.

```sh
dotnet run -c Release --project Checks -- --zuege
dotnet run -c Release --no-build --project Checks -- --zugtaktik > build/marsch.csv
dotnet run -c Release --no-build --project Checks -- --zugtaktik --sprungwechsel > build/spruenge.csv
```

# Übung und Balance beim Sprungwechsel · 17. Dezember 2026

Für die neue [Übung in Serre](Spielhandbuch.md#sprungwechsel-in-serre)
wurden dieselben 40 Aufstellungen mit der Zugführung aus Schritt 2
und nach dem Abgleich gespielt. Jede Taktik erhielt bei Spielbeginn
einen Marschbefehl zu Punkt 1. Beide Seiten und alle vier F2-Stufen
ergeben je 320 Versuche. Verluste schließen den Offizier und alle
Fehlversuche ein. Sprünge und Wechsel beziehen sich auf den neuen Stand.

| Vorgabe | Erfüllt vorher | Erfüllt jetzt | Verluste vorher | Verluste jetzt | Sprünge abgeschlossen / begonnen | Wechsel |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Geschlossen | 192/320 | 192/320 | 132 | 132 | 0/0 | 0 |
| Flexibel | 316/320 | 320/320 | 43 | 9 | 493/651 | 442 |
| Auftragsorientiert | 316/320 | 320/320 | 44 | 6 | 484/603 | 411 |
| Überschlagend | 288/320 | 288/320 | 77 | 77 | 1.841/2.119 | 1.547 |

Die vier früheren Fehlschläge je automatischer Vorgabe betrafen Gold
bei spätem Kontakt mit Startwert 10034. Beim schrägen Anmarsch wartet
der Offizier jetzt vor einer unmittelbaren Bedrohung. Ein weiterer
Trupp unterstützt die Eskorte aus der Formation. Sind alle Posten
am Weg bereits für die eigenen Trupps erreichbar, kostet ein weiterer
Sprung [zehn Punkte mehr](Erweiterungen.md#entscheidung-bei-feindkontakt).
Die Zahl der begonnenen Sprünge sank bei beiden automatischen Vorgaben,
die Zahl der Ablösungen blieb gleich.

Für die **Dauer** zählen je automatischer Vorgabe die 316 Aufträge,
die vor und nach dem Abgleich gelangen. Der Mittelwert sank bei Flexibel von 24,85 auf
24,23 Sekunden und bei Auftragsorientiert von 24,01 auf 23,31 Sekunden.
Die mittlere verbleibende Kampfkraft änderte sich von 91,93 auf 91,90 %
bzw. von 92,31 auf 92,45 %. Weniger Ausfälle können also mit mehr
Verwundungen bei den übrigen Trupps einhergehen.

| Lage | Märsche mit automatischem Sprung je Vorgabe | Davon mit Ablösung | Verluste flexibel | Verluste auftragsorientiert |
| --- | ---: | ---: | ---: | ---: |
| Frühe Sicht | 64/64 | 64 | 3 | 3 |
| Doppelposten | 64/64 | 64 | 3 | 0 |
| Freier Weg | 0/64 | 0 | 0 | 0 |
| MG am Wegrand | 0/64 | 0 | 0 | 0 |
| Später Kontakt | 64/64 | 0 | 3 | 3 |

Im [geführten Versuch](screenshots/spiel/sprungvergleich.png) mit Blau
und F2-Stufe 3 lösten sich die Gruppen viermal ab. Nach 37,25 Sekunden
standen alle acht Trupps im Zielradius. Über **Ohne Ballon** erreichte
der Offizier dieselbe Position nach einem Umweg und einem Sprung in
23 Sekunden mit sieben Trupps im Radius. Beide Versuche blieben
verlustfrei. Die Aufstellungen teilen Marschbahn und Posten, haben
aber eigene Startwerte. Ein früher Sichtkontakt kann den Marsch
verlängern. Die Ergebnisse gelten für die festen Übungsgegner.

Beim bisherigen **Feindkontakt auf dem Marsch** lösten beide
automatischen Vorgaben wieder alle 320 Aufträge. Die Verluste sanken
von 18 bzw. 21 auf je acht. Alle acht entfielen auf die MG-Stellung.
Sämtliche 280 bzw. 284 abgestellten Trupps kehrten zurück. Bei beiden
Übungen stimmten die bisherigen Messfelder für Geschlossen und
Überschlagend vor und nach dem Abgleich zeilenweise überein.

Die [Vergleichsserien](Erweiterungen.md#übungen-mit-mehreren-schritten)
ergaben je 1.280 Ergebnisse. Das Entscheidungsprotokoll enthält 7.533
Einträge beim Sprungwechsel und 5.281 beim Feindkontakt. Beide CSV-Dateien und
beide JSONL-Dateien waren bei Wiederholung bytegleich. In den
480 Partien von `--liga 10` und `--spiegel 40` änderten sich gegenüber
Schritt 2 insgesamt 149 Verläufe und zehn Sieger. Bei `--autonomie 20`
wechselte in einer von 240 Partien der Sieger. Bei `--eingriffe 10`
gewann in allen 960 Partien dieselbe Seite wie vorher. Alle vier
Wiederholungen waren bytegleich.

Die vollständige Kernprüfung, 96 Befehlswechseltests, 32 Grabenangriffe,
Zielwahl, Zugführung und Somme bestanden. Der signierte macOS-Export
bestand Pakettest, Übungsheft mit beiden Ballonvarianten auf beiden
Seiten, Bedienung, Gefechtsabnahme und Kampagne. Bei 2880 × 1800,
Zoom 10 und 46 Trupps mit Zugführung lag das 95. Perzentil der
Bildzeiten unter Metal bei 11,25 ms in Beaumont-Hamel und 10,51 ms
in Pozières. Davon waren bis zu sieben bzw. sechs Trupps sichtbar.
In Serre mit allen 39 Trupps im Bild bei 1024 × 640 und Zoom 10
waren es 11,17 ms auf Blau und 11,59 ms auf Gold.

# Dynamische Lagebeurteilung · 17. Dezember 2026

Im [Zugvergleich in Serre](Spielhandbuch.md#zugvergleich-in-serre)
erhielt jeder Zug genau einen Auftrag zu Punkt 1. Mit **Flexibel** und
**Auftragsorientiert** erreichten jetzt jeweils alle 320 Züge das Ziel.
Die 40 früheren Fehlschläge je Vorgabe betrafen ein verteidigtes Ziel.
Die Ergebnisse für **Geschlossen** und **Überschlagend** blieben
zeilenweise gleich.

| Vorgabe | Erfüllt vorher | Erfüllt jetzt | Verluste vorher | Verluste jetzt | Sprünge jetzt |
| --- | ---: | ---: | ---: | ---: | ---: |
| Geschlossen | 284/320 | 284/320 | 72 | 72 | 0 |
| Flexibel | 280/320 | 320/320 | 52 | 18 | 97 |
| Auftragsorientiert | 280/320 | 320/320 | 52 | 21 | 77 |
| Überschlagend | 320/320 | 320/320 | 45 | 45 | 2.853 |

Die Verluste enthalten den Offizier und zählen auch bei Fehlschlägen.
Bei beiden automatischen Vorgaben schlossen alle 280 abgestellten
Trupps wieder auf. Am verteidigten Ziel wählte der Offizier in 76 von
80 flexiblen und 70 von 80 auftragsorientierten Märschen mindestens
einen Sprung. In dieser kurzen Annäherung kam es bei beiden Vorgaben
zu keinem Rollenwechsel. Weitere Sprünge begannen nach einer Pause.

Für den **Zeitvergleich** zählen pro Vorgabe nur die 280 Aufträge,
die vor und nach der Änderung gelangen. Die mittlere Dauer stieg
von 21,07 auf 21,13 Sekunden bei flexibler und auf 21,28 Sekunden
bei auftragsorientierter Führung. In den 40 schon zuvor gelösten
Märschen zum verteidigten Ziel gab es zuvor keine Verluste, jetzt
fünf bzw. sechs. Die höhere Erfolgsquote gilt für diese Übungsserie.

Bei Startwert 10003, Blau und F2-Stufe 3 befahl der Offizier in
Schritt 10 eine Sicherung und in Schritt 39 einen Umweg. In Schritt
52 [wartete er auf die Sicherung](screenshots/spiel/sammeln.png).
In Schritt 62 begann der Sprung. Alle acht Trupps erreichten mit
dem Offizier nach 30,25 Sekunden das Ziel. Der [Test im Export](../Game/ExerciseBookCheck.cs)
prüft den Ablauf für beide Seiten. Die [Marschtests](../Checks/MarchReview.cs)
prüfen außerdem eine nur am Umweg gefährliche Stellung, die Ablösung
mit neuer Bedrohung, Sichtverlust, Einschlagwarnung und Wartefristen.

Zwei Läufe von `--zugtaktik` und `--zugtaktik --entscheidungen`
ergaben je 1.280 Ergebnisse und 5.285 Protokolleinträge. Die Dateien
beider Durchläufe waren bytegleich.
In 480 Partien von `--liga 10` und `--spiegel 40` änderten sich gegenüber
dem vorherigen Stand 85 Verläufe und zwei Sieger. Bei `--autonomie 20`
wechselte in einer von 240 Partien der Sieger. Bei `--eingriffe 10`
gewann in allen 960 Partien dieselbe Seite wie vorher.
Die Wiederholung aller vier Serien war bytegleich.

Die vollständige Kernprüfung, 96 Befehlswechseltests, 32 Grabenangriffe,
Zielwahl, Zugführung und Somme bestanden. Der signierte macOS-Export
bestand Pakettest, Übungsheft, Bedienung, Gefechtsabnahme und Kampagne.
Bei 2880 × 1800, Zoom 10 und 46 Trupps mit Zugführung lag das 95.
Perzentil der Bildzeiten unter Metal bei 10,21 ms in Beaumont-Hamel
und 10,11 ms in Pozières.

# Automatische Wahl des überschlagenden Vorgehens · 17. Dezember 2026

Im [geführten Marsch in Serre](Spielhandbuch.md#überschlagendes-vorgehen)
erhält derselbe Zug mit **Flexibel** zwei verschiedene Aufträge aus
derselben Startlage. Beim direkten Marsch zu Punkt 1 stellt der
Offizier eine Sicherung ab. Liegt das befohlene Zwischenziel drei
Felder hinter dem Infanterieposten in Marschrichtung, wählt er auf
beiden Seiten **Überschlagend · Verteidigtes Ziel**. Die
[Aufnahme aus dem Export](screenshots/spiel/automatischer-sprung.png)
zeigt die unveränderte Vorgabe, die beiden Gruppen und den Aufwand.

Die [Marschtests](../Checks/Bounding.cs) prüfen beide automatischen
Vorgaben bis zur Ablösung und Ankunft. Sie prüfen außerdem Patrouille,
Einnahme, eine nicht sichtbare Stellung, fehlende Plätze, Einzelhalt
und den Wechsel zu **Geschlossen**. Der [Kostenvergleich](../Checks/MarchDecision.cs)
prüft Deckung, Verluste, Zeitdruck und Gleichstand.

Die beiden Durchläufe von `--zugtaktik` und die Entscheidungsprotokolle
waren mit dem Stand vor dieser Änderung bytegleich. In den 640 Märschen
mit **Flexibel** und **Auftragsorientiert** zum festen Punkt 1 begann
kein automatischer Sprung. Die [1.280 Ergebnisse der bisherigen Serie](#überschlagendes-vorgehen--17-dezember-2026)
belegen damit keine Verbesserung der Erfolgsquote. Laufende Umwege und
zurückkehrende Sicherungen behalten in diesem Schritt Vorrang.

In den 480 simulierten Partien von `--liga 10` und `--spiegel 40`
begann der Offizier zweimal selbstständig einen Sprung. In beiden
Fällen ging es um die Einnahme eines verteidigten Ziels. In Pozières
mit Startwert 1923 entschied sich der blaue Zug in Schritt 570 dafür,
in Beaumont-Hamel mit Startwert 1955 in Schritt 549. Dauer und
Punktedifferenz dieser beiden Partien änderten sich. Alle Sieger
blieben gleich. Eine Wiederholung lieferte dieselben Ergebnisse.

Die vollständige Kernprüfung, 96 Befehlswechseltests und 32
Grabenangriffe bestanden. Der signierte macOS-Export bestand
Pakettest, Übungsheft mit beiden Seiten, Bedienung, Gefechtsabnahme
und Kampagne. Bei 2880 × 1800, Zoom 10 und 46 Trupps mit Zugführung
lag das 95. Perzentil der Bildzeiten unter Metal bei 10,79 ms in
Beaumont-Hamel und 11,21 ms in Pozières.

# Überschlagendes Vorgehen · 17. Dezember 2026

Die [Serie in Serre](../Checks/Exercises.cs) prüft 40 Aufstellungen,
zwei Spielseiten und vier F2-Stufen. Jeder Zug erhielt nur den ersten
Positionsauftrag. **Überschlagend erreichte der Zug in allen 320 Fällen
das Ziel.** Am verteidigten Ziel kamen damit 80 von 80 Zügen an, bei
geschlossener Führung 44 und bei flexibler 40. An der MG-Stellung
verlor der überschlagend geführte Zug über 80 Läufe dagegen 32 Trupps,
der geschlossene 24 und der flexible 12.

| Lage bei überschlagendem Vorgehen | Erfüllt | Mittlere Dauer | Verluste gesamt | Wechsel im Mittel |
| --- | ---: | ---: | ---: | ---: |
| Flankenposten | 80/80 | 44,98 s | 0 | 7,74 |
| Pionier am Weg | 80/80 | 50,70 s | 0 | 7,33 |
| MG-Stellung | 80/80 | 41,08 s | 32 | 5,10 |
| Verteidigtes Ziel | 80/80 | 51,20 s | 13 | 6,85 |
| **Gesamt** | **320/320** | **46,99 s** | **45** | **6,75** |

Für den direkten Zeitvergleich zählen nur die 244 Fälle, in denen
alle vier Taktiken den Auftrag erfüllten. Überschlagend standen im
Mittel über sieben der acht Trupps am Ziel. Der Marsch dauerte mehr
als doppelt so lange wie bei den anderen Taktiken.

| Zugführung | Mittlere Dauer | Verluste gesamt | Mittlere Kampfkraft | Trupps am Ziel im Mittel |
| --- | ---: | ---: | ---: | ---: |
| Geschlossen | 18,80 s | 24 | 89,79 % | 6,31 |
| Flexibel | 19,92 s | 12 | 91,86 % | 6,54 |
| Auftragsorientiert | 19,92 s | 12 | 91,86 % | 6,54 |
| Überschlagend | 45,60 s | 32 | 89,65 % | 7,60 |

Zwei Läufe mit `--zugtaktik` ergaben bytegleiche CSV-Dateien mit je
1.280 Ergebnissen. Alle bisherigen Messwerte der 960 früheren Fälle
blieben gleich. Die beiden neuen Spalten zählen 2.853 begonnene
Sprünge und 2.161 tatsächliche Rollenwechsel. Beide Protokolle mit
`--zugtaktik --entscheidungen` entsprechen den bisherigen 3.520 Einträgen.
Beim überschlagenden Vorgehen gibt es keine Abwägung zwischen Umweg
und Binden.

Die [Marschtests](../Checks/Bounding.cs) prüfen beide Seiten mit drei
bis zwölf Trupps, das Feuer der stehenden Gruppe, den Wechsel nach
Ankunft, Einzelhalt, Herauslösen, Engstellen und Führungsverlust.
Die [Übung im Export](../Game/ExerciseBookCheck.cs) prüft auf beiden
Seiten die [Gruppenanzeige](screenshots/spiel/ueberschlagend.png) und
die Ergebniswerte nach einem Neustart.

Der signierte macOS-Build bestand Pakettest, Übungsheft, Bedienung,
Gefechtsabnahme und Kampagne. Alle 96 Befehlswechseltests und 32
Grabenangriffe bestanden. Unter Metal bei 2880 × 1800, Zoom 10 und
46 Trupps zu Beginn mit Zugführung lag das 95. Perzentil der
Bildzeiten in Beaumont-Hamel bei 11,99 ms und in Pozières bei 11,76 ms.

# Zugvergleich in Serre · 17. Dezember 2026

Die [Marschübung](Spielhandbuch.md#zugvergleich-in-serre) verwendet
in Version 2 vier Gruppen mit je zehn Aufstellungen. Die [Vergleichsserie](../Checks/Exercises.cs)
prüfte jede Aufstellung mit beiden Seiten, allen vier F2-Stufen und
drei Taktiken. Die beiden Durchläufe von `--zugtaktik` lieferten
bytegleiche CSV-Dateien mit jeweils 960 Ergebnissen. Auch die beiden
Entscheidungsprotokolle mit je 3.520 Einträgen stimmten überein.

**244 von 320 Aufträgen gelangen beiden Zugführungen.** In diesen
direkt vergleichbaren Fällen war der geschlossene Zug im Mittel
1,12 Sekunden schneller. Der flexibel geführte Zug verlor halb so
viele Trupps und behielt im Mittel 2,07 Prozentpunkte mehr Kampfkraft.
Geschlossen war 195-mal schneller, flexibel 38-mal. Elf Läufe endeten
zeitgleich.

| Beide erfolgreich | Mittlere Dauer | Verluste gesamt | Mittlere Kampfkraft | Trupps am Ziel im Mittel |
| --- | ---: | ---: | ---: | ---: |
| Geschlossen | 18,80 s | 24 | 89,79 % | 6,31 |
| Flexibel | 19,92 s | 12 | 91,86 % | 6,54 |

Die folgende Auswertung schließt alle Fehlschläge ein. Die Verluste
umfassen auch den Offizier. Die letzte Spalte zählt die bis zum
Versuchsende wieder angeschlossenen Trupps unter allen abgestellten
Trupps. Bei geschlossener Führung gab es keine Sicherung.

| Lage | Geschlossen erfüllt | Flexibel erfüllt | Verluste geschlossen | Verluste flexibel | Zurück / abgestellt |
| --- | ---: | ---: | ---: | ---: | ---: |
| Flankenposten | 80/80 | 80/80 | 0 | 0 | 80/80 |
| Pionier am Weg | 80/80 | 80/80 | 0 | 0 | 40/40 |
| MG-Stellung | 80/80 | 80/80 | 24 | 12 | 80/80 |
| Verteidigtes Ziel | 44/80 | 40/80 | 48 | 40 | 48/80 |
| **Gesamt** | **284/320** | **280/320** | **72** | **52** | **248/280** |

Am verteidigten Ziel gelangen 40 Aufträge nur geschlossen, 36 nur
flexibel und vier mit beiden Taktiken. Auf britischer Seite mit
F2-Stufe 3 gelingt Startwert 10003 geschlossen in 26,75 Sekunden,
Startwert 10027 flexibel in 27 Sekunden. Bei den erfolgreichen
flexiblen Märschen insgesamt schlossen alle 240 abgestellten Trupps
wieder auf. Die 32 offenen Rückwege bei Fehlschlägen sind keine
zusätzlichen Verluste.

Im ersten Entwurf verteidigten zwei Infanterietrupps und ein
Scharfschütze das Ziel. Alle 80 geschlossenen Märsche scheiterten.
Nach dem Wegfall des Scharfschützen und der Anpassung der Stellungen
lässt sich jede Lage mit wenigstens einer der beiden Taktiken lösen.
Die Gewichte des Offiziers blieben unverändert. Auftragsorientiert
und flexibel ergaben hier dieselben Werte. Die Unterschiede bei längeren
Umwegen prüft der [Marschtest](../Checks/MarchTactics.cs) gesondert.

Die [Kernprüfung](../Checks/MarchExercise.cs) prüft unter anderem die
Zeitmessung bei erneutem Befehl, den Taktikwechsel und den direkten
Halt eines abgestellten Trupps. Die 96 Befehlswechseltests und 32
Grabenangriffe bestanden. Der signierte macOS-Export bestand Pakettest,
Übungsheft mit beiden Seiten, Bedienung, Gefechtsabnahme und Kampagne.
Bei 1024 × 640 zeigte das [Ergebnisfenster](screenshots/spiel/zugvergleich.png)
alle drei Zeilen auch nach einem Zeitablauf ohne Befehl. Unter Metal
bei 2880 × 1800, Zoom 10 und 46 aktiven Einheiten mit Zugführung lag
das 95. Perzentil der Bildzeiten in Beaumont-Hamel bei 11,13 ms und
in Pozières bei 11,76 ms. Die Messung umfasst 32 Schritte je Karte.

# Entscheidung des Offiziers · 17. Dezember 2026

Die [Vergleichstests](../Checks/MarchDecision.cs) spielen dieselbe
Flanke für beide Seiten. Von acht gesunden Infanterietrupps binden
zwei den Gegner, wenn der Rückweg frei ist. Bei 80 von 140 Lebenspunkten pro Trupp
bleibt der Zug beisammen und bevorzugt Deckung. Mit dringender
Einnahme oder auftragsorientierter Taktik übernimmt wieder eine
Sicherung. Die Tests prüfen außerdem vier frühere Ausfälle, neu
bestellte Plätze, Zielnähe, gegnerische Deckung, Rollenwahl,
Gleichstand und einen Graben ohne Rückweg. Die [Marschtests](../Checks/MarchTactics.cs)
prüfen zusätzlich einen kurzen, durch Trichter verlangsamten Umweg,
eine zweite Gefahr sowie eine während der Sicherung sinkende Zugstärke.
Ein verborgener Gegner verändert weder die Wahl noch die Bewertung.

Zwei Wiederholungen des [Vergleichs in Serre](#zugtaktik-bei-feindkontakt--17-dezember-2026)
lieferten für die 240 Fälle dieselben CSV-Daten wie vor der Erweiterung.
Auch die beiden Protokolle mit `--zugtaktik --entscheidungen` stimmten
überein. Sie enthalten jeweils 560 Einträge, davon 240 für freien Marsch,
160 für Binden und 160 für Umgehen. Ein Eintrag erfasst eine veränderte
Bewertung. Ein einzelner Kontakt kann mehrere Einträge erzeugen.
Für die erste blaue Aufstellung nennt die Entscheidung in Schritt 10
acht Punkte für Binden und 19 für gemeinsames Kämpfen.

Die 96 Läufe mit Befehlswechseln und die 32 gemeinsamen Grabenangriffe
bestanden. Die 720 Partien aus `--liga 10`, `--spiegel 40` und
`--autonomie 20` endeten alle. Die Sieg-, Unentschieden- und
Niederlagenzahlen jeder Vergleichsgruppe stimmten mit der ersten
Zugtaktik überein. Einzelne Verläufe und Spielzeiten änderten sich.

Der signierte macOS-Export bestand Pakettest, Bedienung einschließlich
Vollbildwechsel, Übungsheft für beide Seiten, Gefechtsabnahme und
Somme-Kampagne. Die Bildmessung der 39 Einheiten blieb im ersten
Fensterlauf stehen. Die Wiederholung mit `--always-on-top` lief durch.
Unter Metal bei 2880 × 1800, Zoom 10 und 46 aktiven Einheiten mit
Zugführung lag das 95. Perzentil der Bildzeiten in Beaumont-Hamel bei
10,56 ms und in Pozières bei 10,34 ms. Die Messung umfasst 32
Simulationsschritte je Karte.

# Zugtaktik bei Feindkontakt · 17. Dezember 2026

In Version 1 führte der [Vergleich in Serre](../Checks/Exercises.cs) mit
`--zugtaktik` zehn Aufstellungen je Seite mit allen vier Autonomiestufen
und drei Zugtaktiken aus. Der einzige Marschauftrag gilt Punkt 1. Die Zeit endet,
wenn der Offizier am Ziel steht, mindestens sechs der acht Infanterietrupps
im Umkreis von sechs Feldern sind und keine Sicherung mehr aussteht.

| Taktik | Ziel erreicht | Mittlere Spielzeit | Trupps am Ziel im Mittel | Umwege | Sicherungen | Wieder angeschlossen |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Geschlossen | 80/80 | 18,65 s | 6,45 | 0 | 0 | – |
| Flexibel | 80/80 | 19,88 s | 7,00 | 80 | 80 | 80/80 |
| Auftragsorientiert | 80/80 | 19,88 s | 7,00 | 80 | 80 | 80/80 |

Alle Durchläufe blieben ohne eigene Verluste. Ein zweiter Lauf erzeugte
dieselbe CSV-Datei. In dieser Lage war der geschlossene Zug im Mittel
1,23 Sekunden früher fertig. Bei den beiden anderen Taktiken erreichten
mehr Trupps gemeinsam das Ziel. Der Umweg war hier kurz genug für beide
Taktiken. Ihre unterschiedlichen Grenzen prüft ein eigener Lauf mit
einem längeren Weg um ein MG-Nest. Die Messreihe gilt für die
Übungsaufstellung mit zwei festen Gegnern.

Die [Marschtests](../Checks/MarchTactics.cs) prüfen beide Seiten,
die Grenzen bei fünf bis zwölf Kampftrupps, einen zweiten Kontakt,
direkte Befehle, einen abziehenden Gegner, gesperrte Rückwege und den
Verlust des Offiziers. Der [Bedientest](../Game/ExerciseBookCheck.cs)
wechselt im Zugmenü durch alle drei Taktiken. Auf einer Seite erfolgt
der Wiederanschluss automatisch, auf der anderen per Rückruf.

# Artilleriemunition · 17. Dezember 2026

Im [Test der Feueraufträge](../Checks/FireOrders.cs) verbrauchten
drei Feldgeschütze die 24 Einheiten des Startvorrats mit zwölf Schüssen.
Das galt für Dauerfeuer, Trommelfeuer und Sperrfeuer. Ohne gehaltene
Zone reichte die nächste Lieferung für die Schüsse in den Schritten
121, 124, 127 und 131. Der Stopp während der anschließenden Feuerpause
verhinderte den automatischen Wiederbeginn.

Sechs schwere Geschütze begannen mit 32 Einheiten auf einer Linie.
In fünf aufeinanderfolgenden Zeiträumen von je 30 Spielsekunden fielen
6, 4, 2, 2 und 2 Schüsse. Ab dem dritten Zeitraum lagen zwischen den
beiden Schüssen 5 Sekunden, bis zum nächsten Paar blieben 25 Sekunden.
Alle sechs Geschütze kamen dabei zum Zug.

Die [Besitzprüfung](../Checks/Control.cs) erfasst drei gehaltene Gräben
und den Bonus während der Rückeroberung. Im HQ-Gefecht übernahm eine
Seite im Lieferschritt eine Zone und erhielt 9 statt 8 Einheiten.
Im [macOS-Export](../Game/ExportCheck.cs) war bei beiden Seiten in
Beaumont-Hamel und Pozières der Vorrat in Schritt 295 aufgebraucht.
Die [Anzeige](screenshots/spiel/feuerpause.png) meldete 17 Sekunden
Wartezeit. Die Lieferung kam in Schritt 360. Ohne weiteren Befehl
folgte in Schritt 361 der nächste Schuss.

In `--liga 10`, `--spiegel 40` und `--autonomie 20` endeten jeweils
alle 240 Partien innerhalb des Testlimits von 15 Spielminuten.
Gegenüber dem Ausgangsstand `62ad022` wechselte der Sieger in vier
Ligapartien und zwei Partien mit identischen KI-Profilen. In Pozières
gewann bei zwei schweren KI-Profilen in beiden Ständen jeweils Gold
alle 40 Partien der Grabenherrschaft. Die Seiten sind in dieser
Testreihe weiterhin ungleich stark.

Die signierte macOS-App bestand `--abnahme` bei 1024 × 640 und
2880 × 1800 Pixeln mit jeweils 24 Partien sowie die Prüfungen
`--bedienung` und `--sommetest` im kleinen Fenster. Auf dem Apple M2 Pro
liefen bei `--front --vergleich --zuege` auf jeder Karte 46 Trupps.
Bei Zoom 10 und 2880 × 1800 Pixeln betrug die Bildzeit über 480 Bilder
in Beaumont-Hamel 9,42 ms im Median und 9,95 ms im 95. Perzentil,
in Pozières 9,33 ms und 9,86 ms. Beide Läufe nutzten Metal und Forward+.

# Feindkontakt auf dem Marsch und Zugauswahl · 17. Dezember 2026

[`--marsch`](../Checks/MarchCombat.cs) prüft beide Seiten. Die fünf
bewaffneten Fußtruppentypen halten unter MG-Feuer an und setzen ihren
Weg nach dem Gefecht fort. Die Infanterie marschiert auf einen sichtbaren
Pionier zu und eröffnet bei drei Feldern Abstand das Feuer. Beim Rückzug
mit T schießt sie im Gehen. Ein entfernter Scharfschütze und ein Treffer
der Feldartillerie lenken sie nicht vom Ziel ab.

Bei den 32 erneuten Grabenangriffen erreichten alle 1.121 Überlebenden
von 1.152 Trupps ihren Abschnitt. In `--liga 10`, `--spiegel 40` und
`--autonomie 20` endeten jeweils alle 240 Partien innerhalb von
15 Spielminuten. In `--wechsel 12` bestanden 96 Durchläufe mit
17.359 Eingaben und 86.712 Schritten.

[`--zuege`](../Checks/Platoons.cs) prüft zwölf Trupps plus Offizier,
die Grenze von zehn Zügen auf beiden Seiten und die erneute Vergabe
einer Nummer bei laufenden Bestellungen. Die App prüft Z allein,
Z + 1, Z + 2 und Z + 0, das Hinzufügen und Abwählen mit Umschalt und
eine unbelegte Zugnummer. Z + 2 bei ausgewählter Kaserne ließ die
Warteschlange leer. In der [Übersicht von Serre](Serre-Auswahl.png)
sind alle 13 Mitglieder des zweiten Zugs ausgewählt.

In der exportierten App endete die längste der zwölf HQ-Partien in
Schritt 2.842, nach 11 Minuten und 50,5 Sekunden Spielzeit
(Beaumont-Hamel, Gold, Normal). Die frühere Abnahme brach den
anhaltenden Angriff in Schritt 2.516 ab. `--abnahme` prüft jetzt
zusätzlich, dass die Spieluhr weiterläuft. Der Test bricht nach zehn
Minuten ohne weiteren HQ-Schaden oder nach insgesamt zwanzig Minuten
Angriff ab. Für Spieler gilt weiterhin kein Zeitlimit im HQ-Gefecht.

In der macOS-App blieben mit `--spiele --fensterstart --klein` auf
beiden Seiten bei Zoom 29 und 10 alle 39 Trupps im Bild. Bei 1024 × 640
Pixeln lagen die Mediane der vier Messungen zwischen 8,30 und 8,32 ms,
die 95. Perzentile zwischen 9,04 und 9,83 ms. Gemessen wurden je
120 Bilder nach 20 Bildern Vorlauf mit Godot 4.8 .NET, Metal und
Forward+ auf einem Apple M2 Pro.

Mit `--front --vergleich --zuege` begannen auf beiden Karten je
46 Trupps, davon je ein voller Zug pro Seite. Bei 2880 × 1800 Pixeln
und Zoom 10 lag die Bildzeit in Beaumont-Hamel bei 8,91 ms im Median
und 10,02 ms im 95. Perzentil, in Pozières bei 8,90 und 9,78 ms.

# Gemeinsamer Marsch und Grabenangriff · 17. Dezember 2026

Bei 32 Angriffen erreichten alle 1.101 überlebenden Infanterietrupps
den befohlenen Grabenabschnitt. 51 der 1.152 eingesetzten Trupps fielen
im Kampf. In den Läufen ohne Verteidiger kamen alle Angreifer an.

Die [Prüfung](../Checks/Assaults.cs) verwendet den Startwert 1916,
beide Seiten und beide Gefechtsarten in Beaumont-Hamel und Pozières.
In jeder Partie erhalten alle Angreifer vor dem ersten Spielschritt
gemeinsam den Befehl für die Mitte der gegnerischen Linie. Sie beginnen
entweder entlang der eigenen Front oder dicht dahinter. Die Blockgröße
richtet sich nach den erreichbaren Plätzen im zusammenhängenden Zielgraben,
bis zu 64 Trupps. Vier gegnerische Infanterietrupps mit **Stellung halten**
verteidigen in jedem zweiten Lauf den Zielgraben.

| Aufstellung | Verteidiger | Läufe | Angekommen / gestartet | Letzter Auftrag beendet in Schritt |
|---|---:|---:|---:|---:|
| 32 an der Front | 0 | 8 | 256 / 256 | 185–226 |
| 32 an der Front | 4 | 8 | 232 / 256 | 185–226 |
| 32 dicht dahinter | 0 | 6 | 192 / 192 | 241–255 |
| 32 dicht dahinter | 4 | 6 | 171 / 192 | 246–281 |
| 64 dicht dahinter | 0 | 2 | 128 / 128 | 298–307 |
| 64 dicht dahinter | 4 | 2 | 122 / 128 | 297–323 |

`--grabenangriff` prüft eindeutige Sturmziele, Schrittdauer, Grabenränder,
Doppelbelegungen und unmittelbare Umkehr vor dem Zielgraben. Jeder
Verteidiger blieb bis zu seinem Ausfall auf seinem Feld. Die Angreifer
hielten nach Abschluss des letzten Auftrags ihre Plätze für die weiteren
20 geprüften Schritte.

In `--marsch` verlassen vier Trupps den eigenen Graben über dieselbe
Leiter in den Schritten 5, 10, 15 und 20. Das gilt auch bei umgekehrter
Reihenfolge der Einheiten-IDs. Ein Gegner auf der einzigen Leiter wird
im Nahkampf bekämpft. Weitere Prüfungen decken Gegenverkehr, freie
Trupps auf Stufe 1, feste Stellungen, Hausbesatzungen, Zugführung und
die erneute Zielwahl auf Stufe 4 ab.

# Spielfeld mit dem offiziellen Godot-Export · 17. Dezember 2026

**Mit dem offiziellen Godot spart Redoubt seit Beginn der Messreihe
4,5 bis 10,4 % GPU-Zeit. Die CPU-Zeit reicht von 4,4 % weniger bis
0,8 % mehr. Keine Szene erreicht 30 % Einsparung.** Das Ziel aus #97
gilt für CPU und GPU getrennt auf beiden Karten.

## Welche Fläche die Engine zeichnet

Das aktive Gefecht verwendet einen [SubViewport](../Game/FieldViewport.cs)
mit derselben Welt und derselben Pixeldichte wie das Fenster. Die
Fensterkamera bleibt für Eingabe und Markierungen verfügbar. Die Engine
rendert die 3D-Welt pro Bild einmal. Das Fenster setzt die Textur und
die Oberfläche zusammen. Die Bodenberechnung folgt der aktiven Kamera.
Spielregeln, Simulation, Modelle, Animationen und Detailstufen bleiben
unverändert.

Im Vollbild mit 3456 × 2168 Pixeln und ausgeklappter Seitenleiste
ergeben sich auf beiden Karten folgende 3D-Flächen.

| Ansicht | Ab Pixel (x, y) | Größe | Eingesparte Pixel |
|---|---:|---:|---:|
| Übersicht | 280, 40 | 3176 × 1936 | 17,9 % |
| Zoom 10 | 220, 0 | 3236 × 2028 | 12,4 % |
| Zoom 5 | 120, 0 | 3336 × 2132 | 5,1 % |

Bei Zoom 10 bleiben 128 Pixel Reserve für Umgebungsverdeckung und FXAA,
zuzüglich der Rundung am Abtastraster. Dadurch wird der obere Streifen
hier vollständig mitberechnet. Das vermeidet abgeschnittene Abtastungen
an den Leisten. Mit eingeklappter Seitenleiste entfallen noch 6,5 % der
Pixel. Unter Zoom 5, während der Größenänderung und für Ansichten wie
Pause oder taktische Karte übernimmt die volle Fensterfläche. Die
3D-Effekte einschließlich SSAO laufen mit den normalen Godot-Einstellungen.
Die [Versuche mit dem Godot-Fork](Renderer.md) bleiben separat.

## Zeiten im laufenden Spiel

Die [52 Einzelmessungen](Spielfeld.csv) vergleichen den bisherigen
macOS-Export von `c3adb9a` (#107) mit dem neuen Export auf demselben
Apple M2 Pro. Beide verwenden das offizielle Godot 4.8 .NET
(`6b1d9928d`), Metal 4, Forward+, 3D-Faktor 1, FXAA, SSAO und
Sonnenschatten. Die [Frontmessung](Erweiterungen.md#bildzeiten-vergleichen)
lief mit einer Grenze von 60 FPS ohne Aufnahmen oder Profiler.

Je Szene liefen fünf Paare bei 3456 × 2168 mit wechselnder Reihenfolge.
Die klassische KI, Startwert 1916, 46 Bodentrupps und Zoom 10 waren
fest vorgegeben. Nach 55 Bildern Vorlauf folgten 480 Bilder mit
32 Spielschritten. In Beaumont-Hamel waren an Graben B bis zu elf Trupps
im Bild (Schritte 582–614), in Pozières an Graben C bis zu zwölf
(569–601). Die Kamera blieb fest oder schwenkte zweimal um zwei Felder
in beide Richtungen. In 37 der 40 Vollbildläufe musste
die App den anfänglichen Wechsel aus 1280 × 800 wiederholen.
Der Test prüfte die Bildgröße vor und nach jedem Messintervall.

Die Tabelle zeigt die Mediane der Laufmittel in ms pro Bild.
Die CPU-Zeit umfasst alle Threads des Prozesses. Die GPU-Zeit enthält
die getrennt gemessenen Zeiten des Spielfelds und des Fensters. Beide
Zeitwerte überlappen sich und erlauben keine Aussage über den Verbrauch
in Watt. Die Spalte **ab #107** isoliert die Änderung gegenüber dem
direkt davor oder danach gemessenen Vorgänger. **Ab #97** vergleicht den neuen Stand
mit der [Ausgangsmessung](Gefecht-97.csv) von `1d3c453` am selben Tag
bei gleicher Kamerabewegung (fünf Läufe fest, drei bei Fahrt).
Negative Werte bedeuten kürzere Zeiten. Das Ziel liegt bei 70 % dieser
Referenz. Der Rest gibt die noch einzusparende Zeit in ms an.

| Szene | Zeit | #97 | #107 | Neu | Ab #107 | Ab #97 | Ziel | Rest |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| Beaumont-Hamel fest | CPU | 7,490 | 6,225 | 7,341 | +17,9 % | −2,0 % | 5,243 | 2,098 |
| Beaumont-Hamel fest | GPU | 14,097 | 13,705 | 12,630 | −7,8 % | −10,4 % | 9,868 | 2,763 |
| Pozières fest | CPU | 7,395 | 7,570 | 7,454 | −1,5 % | +0,8 % | 5,177 | 2,278 |
| Pozières fest | GPU | 13,153 | 12,828 | 12,067 | −5,9 % | −8,3 % | 9,207 | 2,860 |
| Beaumont-Hamel Fahrt | CPU | 7,529 | 7,178 | 7,270 | +1,3 % | −3,4 % | 5,271 | 2,000 |
| Beaumont-Hamel Fahrt | GPU | 14,032 | 14,215 | 13,140 | −7,6 % | −6,4 % | 9,823 | 3,317 |
| Pozières Fahrt | CPU | 7,603 | 7,296 | 7,269 | −0,4 % | −4,4 % | 5,322 | 1,946 |
| Pozières Fahrt | GPU | 13,223 | 13,346 | 12,627 | −5,4 % | −4,5 % | 9,256 | 3,371 |

Auch die im Issue zuerst festgelegten Grenzwerte bei fester Kamera
von 5,307 / 9,842 ms CPU / GPU in Beaumont-Hamel und 5,249 / 9,227 ms
in Pozières bleiben unerreicht.

**Direkte Paare.** Bei allen 20 Paaren sinkt die GPU-Zeit, im Median
um 0,941 ms bzw. 6,8 %. Der Fensterdurchgang einschließlich Oberfläche
und Texturausgabe kostet dabei je nach Szene 0,440 bis 0,446 ms.
Die CPU-Zeit ist in neun Paaren niedriger. Im Median steigt sie um
0,099 ms bzw. 1,4 %. Die folgende Tabelle zählt die Verbesserungen
von jeweils fünf Paaren und gibt die Mediane der paarweisen Änderungen
an. Diese können von den Änderungen der Szenenmediane oben abweichen.

| Szene | CPU kürzer | CPU in ms | CPU in % | GPU kürzer | GPU in ms | GPU in % |
|---|---:|---:|---:|---:|---:|---:|
| Beaumont-Hamel fest | 1 | 0,524 | +10,6 % | 5 | −1,054 | −7,7 % |
| Pozières fest | 4 | −0,246 | −3,2 % | 5 | −0,839 | −6,5 % |
| Beaumont-Hamel Fahrt | 2 | 0,115 | +1,6 % | 5 | −1,100 | −7,8 % |
| Pozières Fahrt | 2 | 0,082 | +1,1 % | 5 | −0,744 | −5,6 % |

**Streuung.** Die Spannweiten zeigen Minimum und Maximum der
fünf Laufmittel je Variante in ms pro Bild.

| Szene | Zeit | #107 | Neu |
|---|---|---:|---:|
| Beaumont-Hamel fest | CPU | 4,584–8,292 | 5,070–7,817 |
| Beaumont-Hamel fest | GPU | 13,674–13,965 | 12,620–12,859 |
| Pozières fest | CPU | 7,132–7,700 | 6,081–7,914 |
| Pozières fest | GPU | 12,777–13,089 | 11,897–12,357 |
| Beaumont-Hamel Fahrt | CPU | 6,910–7,311 | 6,119–7,426 |
| Beaumont-Hamel Fahrt | GPU | 14,142–14,539 | 13,057–13,452 |
| Pozières Fahrt | CPU | 4,508–7,670 | 4,645–7,446 |
| Pozières Fahrt | GPU | 13,312–13,641 | 12,436–12,746 |

**Bildabstände und Speicher.** Je Spalte steht #107 links und
der SubViewport rechts. P95 und P99 betreffen die realen Bildabstände,
Schritt-P95 nur die Bilder mit Simulationsschritt. Die Bytes je Bild
betreffen die verwalteten Allokationen des Hauptthreads, RSS den
residenten Speicher des Prozesses.

| Szene | FPS | P95 ms | P99 ms | Schritt-P95 ms | Bytes/Bild | RSS MiB |
|---|---:|---:|---:|---:|---:|---:|
| Beaumont-Hamel fest | 60,00 → 60,00 | 17,56 → 18,32 | 21,23 → 20,32 | 20,26 → 21,64 | 13117 → 13118 | 877 → 877 |
| Pozières fest | 60,01 → 60,00 | 17,20 → 17,38 | 19,24 → 17,54 | 20,99 → 18,01 | 14938 → 15938 | 863 → 863 |
| Beaumont-Hamel Fahrt | 60,01 → 60,00 | 16,96 → 17,38 | 18,53 → 20,47 | 21,45 → 21,78 | 25979 → 25977 | 876 → 874 |
| Pozières Fahrt | 60,01 → 60,01 | 17,17 → 16,84 | 17,54 → 17,56 | 17,77 → 19,15 | 25068 → 25057 | 868 → 868 |

Die mittlere Bildrate liegt in allen Vollbildläufen zwischen 59,96
und 60,06 FPS. Bei der Fahrt durch Beaumont-Hamel steigt P99 in
vier von fünf Paaren. Der Median steigt um 1,94 ms, der höchste
P99-Einzelwert liegt bei 24,97 ms. In Pozières ändert sich der
P99-Median bei der Fahrt nur um 0,02 ms. Die kürzere GPU-Zeit
garantiert also keine gleichmäßigeren Bildabstände. Bei fester Kamera
in Pozières steigen die verwalteten Allokationen im Median um rund
1000 Bytes pro Bild. Der mediane RSS ändert sich dort um weniger als
1 MiB.

**Gegenprobe in Beaumont-Hamel.** Bei fester Kamera liegt der
CPU-Median der neuen App im ersten Vergleich 17,9 % über #107.
Schon #107 streut hier zwischen 4,584 und 8,292 ms. In
[fünf weiteren Paaren](Spielfeld-Schalter.csv) lief jeweils dieselbe
neue App mit und ohne `--vollbild-3d`. Diese Gegenprobe bleibt
getrennt vom Vergleich mit dem Vorgänger.

| Ausgabe | CPU ms (Spanne) | GPU ms (Spanne) | FPS | P95 ms | P99 ms | Schritt-P95 ms |
|---|---:|---:|---:|---:|---:|---:|
| Ganze Fensterfläche | 7,057 (6,835–7,933) | 13,699 (13,669–13,715) | 60,00 | 17,29 | 20,70 | 21,65 |
| SubViewport | 7,078 (4,826–7,663) | 12,734 (12,619–12,788) | 60,03 | 17,73 | 20,24 | 21,44 |

Mit dem SubViewport sinkt die GPU-Zeit in jedem Paar, im Median
um 7,0 %. Die CPU-Mediane weichen hier um +0,3 % voneinander ab.
Nur in zwei von fünf Paaren sinkt die CPU-Zeit. Die Größe des ersten
CPU-Anstiegs ließ sich nicht bestätigen. Eine CPU-Einsparung ist
ebenfalls nicht belegt.

## Bildqualität und weitere Prüfungen

Der [Feldtest](../Game/FieldViewportCheck.cs) hat die Kamera bei
identischem Spielstand und angehaltener Shaderzeit umgeschaltet.
Je Karte und Auflösung entstanden fünf Paare bei Zoom 10, nach einem
Schwenk, mit eingeklappter Leiste, in der Übersicht und bei Zoom 5.
Der Test prüft außerdem das erste Bild nach dem Wechsel, die Projektion
und die Rückkehr zur Fensterkamera bei Zoom 2, taktischer Karte,
ausgeblendeter Oberfläche und Pause sowie den Wechsel zurück nach dem
Fortsetzen. Für diese Prüfungen liefen eigene Prozesse.

Mittlere absolute Abweichung pro Farbkanal auf der Skala 0 bis 255,
aus den vollständigen PNG-Paaren im sichtbaren Feld. Der Rand umfasst
24 Pixel entlang der Leisten. Die Spalten zeigen die jeweils größte
mittlere Abweichung der fünf Motive.

| Karte | 3456 × 2168 FXAA | Rand | 1024 × 640 2× MSAA | Rand |
|---|---:|---:|---:|---:|
| Beaumont-Hamel | 0,93 | 1,01 | 0,77 | 0,37 |
| Pozières | 0,58 | 0,72 | 0,41 | 0,23 |

Die Bilder sind nicht pixelgleich. Im direkten Vergleich waren kleine Unterschiede
an Schattenkanten und in der Schattierung des Bodens zu sehen. Bei
der Sichtprüfung blieben Grabenränder, Figuren, Rauch, Einschläge,
Sichtgrenzen und Markierungen scharf und an denselben Positionen.
Es gab keine sichtbaren Lücken an den Leisten. Die vollständig deckenden
Leisten stimmen im Inneren pixelgenau überein.

**Kontrollmessung bei 2880 × 1800.** Drei Paare je Karte bei
fester Kamera. Jede Spalte nennt die Mediane von CPU-Zeit, GPU-Zeit
und P99 in ms. Die 3D-Fläche maß 2700 × 1688 Pixel.

| Karte | #107 | Neu |
|---|---:|---:|
| Beaumont-Hamel | 6,616 / 11,292 / 18,074 | 6,650 / 11,295 / 18,096 |
| Pozières | 6,573 / 10,408 / 20,625 | 6,718 / 10,914 / 18,163 |

Der im nativen Vollbild beobachtete GPU-Vorteil ist hier nicht
nachweisbar. Der GPU-Median bleibt in Beaumont-Hamel praktisch
unverändert und liegt in Pozières um 4,9 % höher. Dort reichen die
drei Laufmittel von 10,350 bis 11,356 ms bei #107 und von 10,864
bis 11,250 ms mit SubViewport. Für einen Vergleich auf anderen
Geräten oder bei anderen Fenstergrößen gibt es `--vollbild-3d`.

**Funktionsprüfung.** `./pruefen.sh`, die elf Tests von
`Checks/test_front.py`, der macOS-Export und die Prüfung der
Ad-hoc-Signatur bestanden. Auf dem M2 Pro liefen `--anzeigetest`
einschließlich F11, `--bedienung --klein`, `--sommetest --klein`,
`--abnahme --macbook --kompakt` und der HUD-Test auf beiden Karten
erfolgreich. Modelle mit und ohne Grabenmodus sowie die Effekte
bestanden auf beiden Karten. Die gesonderte Zoomfahrt prüft bei
ausgeblendeter Oberfläche die Modellwechsel über die Fensterkamera.
Ein Start in Pozières lieferte innerhalb von 140 Sekunden kein Bild.
Die Wiederholung bestand wie der Lauf in Beaumont-Hamel. Der
abgebrochene Start enthält keine Zeitmessung und gehört zu keiner
der Vergleichsserien.

In beiden HQ-Partien blieb der Leerlauf bei 5,0 FPS mit
20 Simulationsschritten in fünf Sekunden. In der Pause liefen 2,2 FPS
ohne Simulationsschritt. Die bewegte Übersicht der freien Übung erreichte auf
beiden Karten 60,1 FPS mit je 20 Spielschritten in rund fünf Sekunden.
Mit angehaltenen Trupps waren es 4,0 FPS bei unverändertem Spieltakt.
Diese Einzelstarts dienen zur Funktionsprüfung.

# Figuren im Gefecht · 17. Dezember 2026

**Das Ziel aus #97
bleibt in allen vier Szenen offen.** Mit allen Änderungen seit Beginn
der Messreihe spart der Standardexport bei fester Kamera in
Beaumont-Hamel 5,4 % CPU- und 2,9 % GPU-Zeit. In Pozières steigt
die CPU-Zeit um 5,1 % und die GPU-Zeit sinkt um 2,3 %.
Bei der Fahrt sinkt die CPU-Zeit auf
beiden Karten um rund 5 %, während die GPU-Zeit leicht steigt.
Der optionale Fork spart über alle Szenen 9,7 bis 13,4 % GPU-Zeit
gegenüber der ursprünglichen Referenz. Auch mit ihm wird die
Schwelle von 30 % auf keiner Karte erreicht.

Für #102 speichert
jede Figur die zuletzt übertragenen Werte für Körper, Hüften und Knie.
Der Vergleich erfolgt in C# ohne Toleranz. Bei einer neuen Detailstufe,
geänderter Ausrüstung, beim Eintritt ins Haus und beim Wiedererscheinen
wird die Pose vollständig gesetzt. Beim Seitenwechsel entstehen neue
Modelle. Die normale Aktualisierung liest für den Vergleich keine
zusätzlichen Werte aus Godot. Die Lesezugriffe auf die lokale Position
und Größe pro Körper entfallen.

## Was die Figuren einsparen

Die Tabelle zählt die Schreibzugriffe für alle dargestellten Bodentrupps
einschließlich derjenigen außerhalb des Kameraausschnitts. Je Karte
liefen die bisherigen und die neuen Figuren mit denselben Spielzuständen
über 480 Bilder. Die Zahlen waren bei fester Kamera und bei der Fahrt
gleich. Jede Spalte zeigt **#106 → #102**.

| Schreibzugriff | Beaumont-Hamel | Pozières |
|---|---:|---:|
| `motion` für Knien, Liegen, Anlegen und Rückstoß | 36.835 → 7.915 | 40.970 → 5.525 |
| `posture` für Schritt, Blick und Neigung | 36.835 → 28.433 | 40.970 → 33.399 |
| Hüftrotation | 73.670 → 50.104 | 81.940 → 56.184 |
| Knierotation | 73.670 → 50.103 | 81.940 → 56.183 |
| Position | 36.858 → 25.200 | 41.031 → 28.156 |
| Drehung | 36.858 → 24.327 | 41.031 → 27.039 |
| Größe | 23 → 65 | 61 → 85 |
| **Summe** | **294.749 → 186.147 (−36,8 %)** | **327.943 → 206.571 (−37,0 %)** |

Die Größe wird bei der erneuten Initialisierung mitgesetzt. Die Summe
enthält die Aufstellung der Trupps und die Werte der einzelnen Figuren.
Transformationen des gesamten Trupps, Meshwechsel und sonstige
Engine-Aufrufe sind darin nicht enthalten. Die Zahl der Aufrufe sagt
nichts über die Größe der von Metal übertragenen Puffer aus.

**Atmung beim Zielen.** Mit unveränderter Atmung blieben 35.485 bzw.
37.792 Übertragungen von `posture`. Ohne Atmung waren es 28.433 bzw.
33.399. Genau diese Anzahl erreicht auch die gewählte Variante.
Die Figuren halten beim Zielen den Atem an. Beim Absetzen kehrt
die Atembewegung zurück. Im Stand bewegt sich der Blick ohnehin,
sodass der Shader dort bereits einen neuen Wert erhält.

Die Messkopie hat in einem eigenen Durchgang nach jeder Aktualisierung
die Knoten und Shaderwerte ausgelesen. Ohne Änderung an der Atmung
stimmten alle 77.805 Körperposen mit #106 überein. Mit der Änderung
stimmten bei fester Kamera und Fahrt weiterhin Sichtbarkeit, Schritt,
Transformationen von Trupp, Körper und beiden Beinen, Blick und `motion`
exakt überein. Ausschließlich die Oberkörperneigung beim Anlegen und
Absetzen sowie bei angelegter Waffe durfte sich ändern. Die geprüfte
Grenze entspricht der bisherigen Amplitude von 0,012 rad im Feld bzw.
0,022 rad am Fenster, gewichtet mit dem Fortschritt beim Anlegen.

## CPU-Zeit für die Figuren

Zur Messung von `Troops.Update` liefen pro Bild drei getrennte
Gruppen von Figuren im selben Szenenbaum mit demselben Spielzustand.
Die Reihenfolge wechselte über alle sechs Permutationen. Die Messung
verwendete die CPU-Zeit des aufrufenden Threads unter macOS
(`CLOCK_THREAD_CPUTIME_ID`). Sie enthielt die Vergleiche und synchronen
Godot-Aufrufe. Die nachgelagerte Rendererarbeit erfasst erst der
gesonderte Vergleich der regulären Exporte. Die Messkopie für Zeiten
enthielt keine Schreibzähler oder zusätzlichen Knotenabfragen.

Die [Einzelwerte](Figuren-102.csv) enthalten pro Karte und Serie drei
Läufe mit fester Kamera und zwei mit Fahrt. `cpu_ns` ist die mittlere
Zeit je Aktualisierung in Nanosekunden, `median_ns` und `p95_ns` sind
die entsprechenden Perzentile. `alloc` zählt die verwalteten Bytes pro
Aufruf. Die Serie „Vollständig“ verglich #106, die Zwischenspeicherung
allein (`Cache`) und den vollständigen Verzicht auf die Atmung zusätzlich
zum Cache. „Zielen“ verglich #106, die endgültige Fassung #102 und
`Cache`. Die Tabelle zeigt für diese zweite Serie die Mediane der fünf
paarweisen Differenzen bzw. der fünf relativen Einsparungen.

| Karte | Ersparnis #102 gegenüber #106 pro Bild | Relativ in `Troops.Update` | Davon gegenüber `Cache` | Bytes #106 → #102 |
|---|---:|---:|---:|---:|
| Beaumont-Hamel | 26,8 µs | 14,1 % | 3,7 µs | 1.729 → 1.731 |
| Pozières | 42,8 µs | 17,6 % | 0,4 µs | 2.429 → 2.433 |

In allen zehn Vergleichen mit #106 war die Aktualisierung schneller.
Der zusätzliche Vorteil der ruhigeren Haltung beim Zielen zeigte sich
in acht von zehn Läufen. Er ist klein und schwankt. Die wenigen
zusätzlichen Bytes fallen über das gesamte Intervall mit neu erscheinenden
Figuren an. Ein Vergleich typgleicher Vektoren im Godot-Fork wurde nicht
ergänzt. Für einen verbleibenden Engpass durch gleiche Uniformwerte gibt
es nach der Filterung in C# keinen Nachweis.

## Messverfahren für das gesamte Gefecht

- **#106** ist der vor der Änderung gesicherte Export von `203aabf`.
- **#102** enthält die geänderte Animation und verwendet wie #106 das
  offizielle Godot 4.8 .NET. Dieser Export bleibt der Standard.
- **#102 Fork** enthält denselben neuen Spielcode mit dem bisherigen
  [ARM64-Versuch](Renderer.md) aus #106. Aktiv waren `--scissor`,
  `--kompakt-ao` und `--join-outlines`.

Die [Einzelmessungen](Animation-102.csv) stammen von einem Apple M2 Pro
unter macOS mit Metal 4 und Forward+. Alle drei Exporte liefen bei
3456 × 2168 Pixeln, 3D-Faktor 1, FXAA, SSAO, Sonnenschatten und mit
einer Obergrenze von 60 FPS. Die Messung des eigentlichen Spiels
enthielt keine Profiler, zusätzlichen Zähler oder Bildaufnahmen.

Der [Fronttest](Erweiterungen.md#bildzeiten-vergleichen) verwendete den
klassischen Gegner, Startwert 1916, 46 Bodentrupps zu Beginn und Zoom 10.
Nach 55 Bildern Vorlauf folgten bei jedem Start 480 Bilder mit 32
Simulationsschritten. Der Kampf lief in Beaumont-Hamel an Graben B
von Schritt 582 bis 614 mit bis zu elf sichtbaren Trupps. In Pozières
waren es an Graben C die Schritte 569 bis 601 mit bis zu zwölf Trupps.
Die Kamerafahrt schwenkte zweimal um zwei Felder nach links und rechts.
Die Reihenfolge der Exporte wechselte von Lauf zu Lauf.

Für die folgenden Werte zählt jeweils der Median aus fünf Starts pro
Szene und Export. Die Prozesszeit aller CPU-Threads und die GPU-Zeit
des Spielfensters sind in Millisekunden pro Bild angegeben. Sie
überlappen sich und erlauben keine Aussage über den Verbrauch in Watt.
Für das Gesamtziel zählt wie in #106 die [Referenz vor den Optimierungen](Gefecht-97.csv)
mit `1d3c453` vom selben Tag auf demselben Gerät, jeweils bei gleicher
Kamerabewegung. Die Prozentangaben beziehen sich auf diese Referenz
in der Spalte #97. Positive Änderungen bedeuten höhere Last. Das Ziel
liegt bei 70 % der Referenzzeit. Die letzte Spalte nennt die noch
einzusparende Zeit für **#102 / #102 Fork**.

| Szene | Zeit | #97 | #106 | #102 | #102 Fork | Ziel | Rest |
|---|---|---:|---:|---:|---:|---:|---:|
| Beaumont-Hamel fest | CPU | 7,490 | 6,991 | 7,082 (−5,4 %) | 7,542 (+0,7 %) | 5,243 | 1,839 / 2,300 |
| Beaumont-Hamel fest | GPU | 14,097 | 13,708 | 13,692 (−2,9 %) | 12,213 (−13,4 %) | 9,868 | 3,825 / 2,345 |
| Pozières fest | CPU | 7,395 | 8,030 | 7,769 (+5,1 %) | 7,424 (+0,4 %) | 5,177 | 2,592 / 2,248 |
| Pozières fest | GPU | 13,153 | 12,843 | 12,848 (−2,3 %) | 11,728 (−10,8 %) | 9,207 | 3,641 / 2,521 |
| Beaumont-Hamel Fahrt | CPU | 7,529 | 7,301 | 7,118 (−5,5 %) | 6,018 (−20,1 %) | 5,271 | 1,848 / 0,747 |
| Beaumont-Hamel Fahrt | GPU | 14,032 | 14,187 | 14,223 (+1,4 %) | 12,678 (−9,7 %) | 9,823 | 4,400 / 2,855 |
| Pozières Fahrt | CPU | 7,603 | 7,227 | 7,230 (−4,9 %) | 7,354 (−3,3 %) | 5,322 | 1,908 / 2,032 |
| Pozières Fahrt | GPU | 13,223 | 13,351 | 13,330 (+0,8 %) | 11,941 (−9,7 %) | 9,256 | 4,074 / 2,685 |

Auch die ursprünglich in #97 genannten festen Grenzen von
5,307 / 9,842 ms in Beaumont-Hamel und 5,249 / 9,227 ms in Pozières
für CPU / GPU bleiben außer Reichweite.

**Direkter Vergleich mit #106.** Die CPU-Mediane ändern sich bei
fester Kamera um +1,3 % in Beaumont-Hamel und −3,3 % in Pozières.
Bei der Fahrt sind es −2,5 % und gerundet 0,0 %. In acht der 20 Paare
ist die Prozesszeit mit #102 niedriger. Der Median aller paarweisen
Änderungen liegt bei +0,7 % für die CPU und +0,02 % für die GPU.
Die zusätzliche Speicherung bleibt wegen des in allen zehn Einzelvergleichen
gemessenen Nettovorteils in `Troops.Update` erhalten. Eine verlässliche
Entlastung des Gesamtprozesses durch #102 ist nicht nachgewiesen.

Der Fork verkürzt gegenüber #102 mit offiziellem Godot die GPU-Zeit
in allen 20 Paaren, im Median um 10,3 %. Die CPU-Zeit sinkt in elf
Paaren. Der große Unterschied der CPU-Mediane bei der Fahrt durch
Beaumont-Hamel ist mit Vorsicht zu lesen. Die Messwerte des Forks
streuen von 4,86 bis 7,46 ms. Im Median der fünf direkten Paare
liegt der Fork hier nur 0,043 ms unter dem offiziellen Export.

### Schwankungen und Bildabstände

Spannweite der fünf Mittelwerte pro Szene und Export in ms je Bild.

| Szene | Zeit | #106 | #102 | #102 Fork |
|---|---|---:|---:|---:|
| Beaumont-Hamel fest | CPU | 3,791–7,941 | 4,717–8,020 | 4,950–7,962 |
| Beaumont-Hamel fest | GPU | 13,637–13,862 | 13,669–13,741 | 12,176–12,337 |
| Pozières fest | CPU | 7,156–8,440 | 5,027–8,122 | 6,490–8,388 |
| Pozières fest | GPU | 12,781–13,035 | 12,785–12,921 | 11,420–11,929 |
| Beaumont-Hamel Fahrt | CPU | 7,051–7,505 | 5,054–7,407 | 4,860–7,456 |
| Beaumont-Hamel Fahrt | GPU | 14,169–14,242 | 14,185–14,324 | 12,623–13,439 |
| Pozières Fahrt | CPU | 7,128–7,775 | 7,178–7,739 | 7,187–7,799 |
| Pozières Fahrt | GPU | 13,312–13,470 | 13,321–13,557 | 11,901–12,284 |

Die Werte stehen jeweils für **#106 → #102 → #102 Fork**.
P95 und P99 betreffen den Abstand zwischen fertigen Bildern in
Millisekunden. „Mit Schritt“ wertet nur die 32 Bilder mit
Simulationsschritt aus. Die Bytes zählen den auf dem Hauptthread
angeforderten verwalteten Speicher je Bild. RSS steht für den
residenten Speicher des Prozesses in MiB.

| Szene | FPS | P95 | P99 | P95 mit Schritt | Bytes je Bild | RSS |
|---|---|---|---|---|---|---|
| Beaumont-Hamel fest | 60,01 → 60,00 → 60,00 | 17,17 → 17,35 → 17,35 | 18,67 → 18,48 → 19,24 | 19,97 → 19,86 → 19,82 | 13113 → 13115 → 13661 | 876 → 878 → 864 |
| Pozières fest | 60,01 → 60,01 → 60,01 | 17,29 → 17,22 → 17,36 | 17,50 → 18,32 → 19,21 | 17,48 → 19,13 → 20,58 | 14935 → 14941 → 15484 | 862 → 869 → 851 |
| Beaumont-Hamel Fahrt | 59,99 → 59,99 → 60,00 | 18,94 → 18,27 → 17,47 | 21,00 → 20,85 → 18,48 | 23,85 → 23,38 → 20,04 | 25986 → 25982 → 26521 | 874 → 875 → 860 |
| Pozières Fahrt | 60,02 → 60,01 → 60,01 | 17,31 → 16,93 → 17,09 | 17,56 → 17,54 → 17,52 | 19,29 → 17,61 → 19,64 | 25053 → 25062 → 25600 | 860 → 864 → 849 |

Alle 60 Vollbildläufe erreichten durchschnittlich 59,97 bis 60,06 FPS.
In 30 Fällen war vor dem Vorlauf ein erneuter Wechsel ins Vollbild
nötig (`retry`). Während der Messung blieben Modus und Auflösung stabil.
Einzelne Bildabstände überschritten das Budget von 16,67 ms.
In Pozières stieg P99 bei fester Kamera von 17,50 auf
18,32 ms. Der höchste P99-Wert eines Laufs mit #102 lag bei
22,83 ms gegenüber 23,71 ms mit #106. Auf beiden Fahrten sank der
Median von P99 leicht. Die Allokationen pro Bild änderten sich
gegenüber #106 im Median der Paare um zwei Bytes.

Bei 2880 × 1800 im Fenster lief pro Karte und Export ein Kontrolllauf
mit fester Kamera. Jede Zelle enthält **CPU / GPU / P99** in ms.

| Karte | #106 | #102 | #102 Fork |
|---|---|---|---|
| Beaumont-Hamel | 6,362 / 11,045 / 20,052 | 6,256 / 11,033 / 19,445 | 6,479 / 10,882 / 18,645 |
| Pozières | 6,746 / 11,078 / 18,036 | 6,775 / 11,292 / 17,828 | 6,570 / 10,205 / 19,901 |

## Kontrollen

`./pruefen.sh`, die zehn Tests von `Checks/test_front.py`, der macOS-Export
und die Signaturprüfung bestanden. Gleiches gilt für `--anzeigetest`,
`--bedienung --klein`, `--sommetest --klein`, `--abnahme --macbook --kompakt`
und den HUD-Test auf beiden Karten. Die Frontmessungen wurden mit
`docs/front.py` aus den Protokollen nachgeprüft.

In der freien Übung mit 33 Trupps je Seite erreichte die bewegte
Übersicht in Beaumont-Hamel 60,0 und in Pozières 60,1 FPS.
Im Leerlauf waren es 5,0 und 5,2 FPS. Beide Modi lieferten
20 Schritte in rund fünf Sekunden. In der Pause zeichneten beide
Karten 2,0 Bilder pro Sekunde, die Simulation hielt an.
Die Übung dient als Funktionskontrolle. Ein Einzelstart je Variante
und Karte reicht nicht aus, um die CPU-Änderung zu beziffern.

Die Modelltests liefen auf beiden Karten mit und ohne `--graeben`.
`--benchmark --effekte` prüfte beide Seiten, den Bajonettwechsel,
Blick, Atmung, Anlegen und Absetzen der Waffe und den Rückstoß.
Nach simuliertem Verlust von Shaderwerten bei einem Detailwechsel
und nach dem Auftauchen aus einem Unterstand waren die erwarteten
Werte wieder gesetzt. Nach dem Verlassen eines Hauses stimmten
Formation, Größe und Gelenkstellungen wieder mit dem Feldmodell überein.

## Bildvergleich

Die regulären Aufnahmen mit laufenden Effekten wurden auf beiden
Karten durch einen Vergleich mit angehaltener Shaderzeit ergänzt
(`--fixed-fps 60 --disable-vsync --time-scale 0`). So veränderten
Wolken, Wasser und Wind die Vergleichsbilder nicht fortlaufend.
Die Animationsfolge und der Fronttest treiben die Figuren unabhängig
davon mit ihren vorgegebenen Zeitschritten an.

Bei Zoom 2, 5, 10 und Übersicht unterschieden sich in den acht
Kartenansichten höchstens 503 von 7.492.608 Pixeln pro Bild.
Die größte mittlere absolute Abweichung pro RGB-Kanal betrug
0,000058 auf der Skala von 0 bis 255. Bei den Zoomfahrten stimmten
die gemeldeten RMS-Werte an den Übergängen 3,8, 10 und 25 auf beiden
Karten auf vier Nachkommastellen überein. Texturdetails, Schatten,
Sichtgrenzen und Markierungen blieben in der Sichtprüfung erhalten.

Beim Gefecht mit zielenden Soldaten waren die Unterschiede größer.
Die mittlere absolute Abweichung pro RGB-Kanal lag bei Zoom 10 unter
0,008 und in der Nahaufnahme bei Zoom 5 unter 0,048. Für die Bewegung
lieferten beide Exporte mit `--bewegung` je 360 Bilder in Beaumont-Hamel.
Die Stichproben zeigen dieselbe Schrittlänge und denselben Bodenkontakt.
Beim Anlegen ist die geänderte Neigung des Oberkörpers mit zugehörigem
Schatten in der Nahansicht erkennbar. Beim Laufen und im Liegen waren
in den geprüften Aufnahmen keine sichtbaren Abweichungen zu erkennen.

Der zusätzliche Bildtest im optionalen Fork verglich Gefecht, Auswahl,
eingeklappte Leisten, Pause und die Umgebungsverdeckung jeweils im selben
Prozess mit und ohne Rendereroptionen für Ausschnitt und SSAO.
Die mittlere absolute Abweichung im normalen Bild lag auf beiden Karten
unter 0,0025 je RGB-Kanal. In der SSAO-Ansicht unterschied sich ein Kanal
um höchstens eine Stufe. Die Prüfung aller vier Puffergrößen bestand.

# Oberfläche und Metal-Renderer · 17. Dezember 2026

Für #98,
#101 und
#104 wurden drei
signierte macOS-Exporte in wechselnder Reihenfolge gestartet.

- **#105** ist die bisherige App aus `dd1f65b`.
- **HUD** ist die neue App mit dem offiziellen Godot 4.8 .NET. Sie bündelt
  die getrennten Flächen der Einheitenliste und der Baukarten. Die Liste
  verwendet dieselbe sortierte Truppenauswahl wie die Gruppentasten.
  Kompakte Truppensymbole, die vollständig unter den Leisten liegen,
  entfallen mit einer Reserve von 40 logischen Punkten.
- **Fork** verwendet denselben Spielcode mit dem [ARM64-Versuch](Renderer.md),
  begrenzt den opaken Farbdurchgang, setzt die Umgebungsverdeckung in der
  Auflösung ihrer vier Schichten zusammen und verbindet die drei Streifen
  geglätteter Linien.

Alle drei liefen auf dem Apple M2 Pro mit Metal 4 und Forward+ bei
3456 × 2168, 3D-Faktor 1, FXAA, SSAO und Sonnenschatten. Es blieben
46 Trupps zu Beginn, Zoom 10, Startwert 1916 und der klassische Gegner.
Auf 55 Bilder Vorlauf folgten 480 Messbilder mit 32 Schritten. Der Kampf
in Beaumont-Hamel lief an Graben B von Schritt 582 bis 614, in Pozières
an Graben C von 569 bis 601. Bei der Fahrt schwenkte die Kamera zweimal
um zwei Felder nach links und rechts. Die Obergrenze war 60 FPS.
Die Zeitläufe enthalten weder Profiler noch Bildaufnahmen.

## Vergleich mit dem 30-Prozent-Ziel

Die [Einzelmessungen](Renderer-97.csv) enthalten die Startreihenfolge,
die Bildabstände und den Speicher. Die CPU-Zeit zählt alle Threads,
die GPU-Zeit nur das Spielfenster. Beide sind in Millisekunden pro Bild
angegeben und überlappen sich. Das Ziel aus
#97 ist jeweils
70 % des Medians der [Referenzläufe mit `1d3c453`](Gefecht-97.csv)
bei gleicher Kamerabewegung. Diese Referenz stammt aus der vorigen Serie
auf demselben Gerät. Der Vergleich mit den ursprünglich in #97 genannten
festen Grenzwerten 5,307 / 9,842 ms und 5,249 / 9,227 ms führt zum
gleichen Ergebnis.

**Das Ziel bleibt auf beiden Karten offen.** Die Tabellen zeigen pro
Stand und Szene den Median aus fünf Läufen. Negative Änderungen bedeuten
kürzere Zeiten. Die letzte Spalte gibt an, wie viel der Fork noch
einsparen müsste.

- Die erste Serie (`end` und `extra`, 60 Läufe) verglich #105, HUD und
  einen ersten Versuch mit sechs logischen Punkten Rand (`Alle 6 Pt`).
  Sie liefert die Werte für #105. Gegenüber #105 änderten sich die Mediane
  mit der neuen Oberfläche in dieser Serie um −1,0 bis +0,4 % auf der CPU
  und −0,1 bis +0,2 % auf der GPU.
- Die zweite Serie (`rand`, 40 Läufe) verglich die endgültigen Exporte
  HUD und Fork (`Alle`) unmittelbar nacheinander in wechselnder Reihenfolge.
  Sie liefert die Werte für HUD und Fork. Beide enthalten die Korrektur
  beim Laden der Geländenetze. Der Fork spart mit 21 physischen Pixeln
  Filterrand 24,7 % der Fläche des opaken Durchgangs aus.

| Szene | Zeit | #97 | #105 | HUD | Fork | HUD ggü. #97 | Fork ggü. #97 | Rest in ms |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| Beaumont-Hamel fest | CPU | 7,490 | 7,459 | 7,536 | 7,474 | +0,6 % | −0,2 % | 2,231 |
| Beaumont-Hamel fest | GPU | 14,097 | 13,680 | 13,694 | 12,291 | −2,9 % | −12,8 % | 2,424 |
| Beaumont-Hamel Fahrt | CPU | 7,529 | 7,323 | 7,340 | 7,558 | −2,5 % | +0,4 % | 2,287 |
| Beaumont-Hamel Fahrt | GPU | 14,032 | 14,220 | 14,219 | 12,631 | +1,3 % | −10,0 % | 2,808 |
| Pozières fest | CPU | 7,395 | 7,518 | 7,585 | 7,737 | +2,6 % | +4,6 % | 2,560 |
| Pozières fest | GPU | 13,153 | 12,858 | 12,890 | 11,836 | −2,0 % | −10,0 % | 2,629 |
| Pozières Fahrt | CPU | 7,603 | 7,135 | 7,254 | 7,533 | −4,6 % | −0,9 % | 2,211 |
| Pozières Fahrt | GPU | 13,223 | 13,357 | 13,366 | 12,068 | +1,1 % | −8,7 % | 2,812 |

Im direkten Vergleich mit HUD sank die GPU-Zeit im endgültigen Fork
in allen 20 Paaren. Bei fester Kamera betrug die Ersparnis 10,2 % und
8,2 %, bei den Fahrten 11,2 % und 9,7 %. Die CPU-Zeit sank in neun
Paaren. Beim Schwenken stieg ihr Median in Beaumont-Hamel um 3,0 %
und in Pozières um 3,8 %. Im ersten Versuch mit sechs Punkten Rand
sank die GPU-Zeit gegenüber #105 ebenfalls in allen 20 Paaren. Wegen
der im Bildtest gefundenen Randabweichungen wurde dieser Ausschnitt
verworfen.

| Szene | CPU-Spannweite #105 → HUD → Fork | GPU-Spannweite #105 → HUD → Fork |
|---|---|---|
| Beaumont-Hamel fest | 4,510–7,679 → 4,972–8,425 → 5,547–8,323 | 13,658–13,846 → 13,662–13,974 → 12,136–12,341 |
| Beaumont-Hamel Fahrt | 6,848–7,417 → 7,100–7,550 → 6,293–7,692 | 14,156–14,546 → 14,135–14,537 → 12,585–12,665 |
| Pozières fest | 4,047–8,037 → 7,230–8,287 → 6,618–8,028 | 12,803–12,924 → 12,784–13,015 → 11,714–12,186 |
| Pozières Fahrt | 6,846–7,296 → 7,126–7,865 → 7,172–8,045 | 13,324–13,417 → 13,311–13,629 → 11,950–12,145 |

## Bildabstände und Speicher

Die 100 Hauptläufe erreichten durchschnittlich 59,97 bis 60,08 FPS. In 73 Fällen
war vor dem Vorlauf ein erneuter Vollbildwechsel nötig (`retry`).
Die Prüfung bestätigte bei allen Läufen durchgehend 3456 × 2168 während
des Gefechts. Die folgenden Werte stehen jeweils für **#105 → HUD → Fork**.
P95 und P99 beziehen sich auf die tatsächlichen Bildabstände in ms.
Der Schrittwert berücksichtigt nur die 32 Bilder mit Simulationsschritt.
Die Bytes zählen verwaltete Anfragen des Hauptthreads pro Bild. RSS ist
der residente Prozessspeicher am Ende des Messintervalls in MiB.

| Szene | P95 | P99 | P95 mit Schritt | Bytes pro Bild | RSS |
|---|---|---|---|---|---|
| Beaumont-Hamel fest | 17,35 → 17,27 → 17,33 | 17,61 → 20,74 → 18,56 | 17,29 → 21,40 → 20,68 | 13591 → 13116 → 13659 | 874 → 873 → 862 |
| Beaumont-Hamel Fahrt | 17,39 → 17,05 → 16,97 | 20,75 → 17,74 → 17,50 | 21,29 → 20,79 → 17,53 | 26451 → 25980 → 26518 | 877 → 877 → 865 |
| Pozières fest | 17,29 → 17,29 → 17,28 | 17,47 → 17,59 → 18,26 | 17,31 → 18,32 → 20,52 | 15133 → 14942 → 15485 | 864 → 867 → 854 |
| Pozières Fahrt | 16,89 → 17,38 → 17,36 | 17,56 → 19,54 → 17,59 | 17,64 → 20,00 → 17,68 | 25245 → 25065 → 25598 | 867 → 866 → 850 |

Trotz 60 FPS im Mittel überschritten einzelne Bilder das Budget von
16,67 ms. In Beaumont-Hamel bei fester Kamera lag P99 mit dem offiziellen
Export bei 20,74 ms gegenüber 17,61 ms in #105. In der ersten Serie waren
es 17,97 ms. Bei den Fahrten schnitt der Fork bei P99 besser ab als HUD.
Die schwankenden CPU-Werte und der Aufwand für den Eigenbau sprechen
gegen einen Wechsel des Standardexports. Die Spieländerungen sparen auf
allen vier Strecken verwaltete Speicheranforderungen. Der zusätzliche
Aufruf des Compositors im Versuch kostet rund 540 Bytes pro Bild.

## Zeichenlisten

Die [Canvas-Messungen](Canvas-104.csv) sind unabhängig vom Zeitvergleich.
Für die Diagnose vor der Bündelung lief der Spielstand aus #105 mit
ergänzten Zählern pro Modus und Karte zweimal in umgekehrter Reihenfolge.
Die Tabelle zeigt das Mittel der beiden Laufwerte. `drawCpu` umfasst
die C#-Zeichenfunktionen einschließlich synchroner Godot-Aufrufe.
Diese Zeit ist in Hauptthread und Prozess enthalten. Die letzten drei
Zeitspalten sind Millisekunden pro Bild.

| Karte | Zeichenliste | Aufrufe der C#-Ebenen in 480 Bildern | 2D pro Bild | 3D sichtbar | Zeichenfunktionen | Hauptthread | Prozess |
|---|---|---:|---:|---:|---:|---:|---:|
| Beaumont-Hamel | Immer neu | 5760 | 526,9 | 129,5 | 2,553 | 4,741 | 7,098 |
| Beaumont-Hamel | Regulär | 1192 | 526,9 | 129,5 | 0,656 | 3,049 | 5,043 |
| Beaumont-Hamel | Statisch | 0 | 550,0 | 129,5 | 0 | 3,421 | 5,774 |
| Beaumont-Hamel | Leer | 0 | 0 | 129,5 | 0 | 1,621 | 3,604 |
| Pozières | Immer neu | 5760 | 457,8 | 95,5 | 2,703 | 4,950 | 7,646 |
| Pozières | Regulär | 1192 | 457,8 | 95,5 | 0,608 | 3,611 | 6,238 |
| Pozières | Statisch | 0 | 409,0 | 95,5 | 0 | 3,022 | 5,519 |
| Pozières | Leer | 0 | 0 | 95,5 | 0 | 3,897 | 6,915 |

Die statische Liste hält den Inhalt am Ende des Vorlaufs fest.
Eine leere Liste entfernt auch die Sichtmaske. Beides dient allein
der Diagnose. Die sichtbare 3D-Arbeit blieb in allen vier Fällen gleich.
Das reguläre Wiederverwenden der Listen spart gegenüber dem kompletten
Neuaufbau rund zwei Millisekunden pro Bild in den Zeichenfunktionen.
Dieser Vorteil war bereits in #105 enthalten.

Die neuen Zeichenlisten reduzieren im offiziellen Export die 2D-Aufrufe
in Beaumont-Hamel von 526,9 auf 431,6 (−18,1 %) und in Pozières von
457,8 auf 388,4 (−15,2 %). Der Fork mit verbundenen Linien kommt auf
311,6 und 277,7. Die Zahl der sichtbaren 3D-Aufrufe bleibt gleich.
Ein Diagnoselauf mit neun unerwarteten Zeichenfunktionen bei eingefrorener
Liste wurde verworfen und wiederholt.

Die folgenden Werte stammen aus je einem separaten Lauf mit Zählern im
[Renderer](Renderer.md#vergleich-wiederholen). `frueh` zeigt den Stand vor
der Bündelung mit Ausschnitt und kompakter SSAO, `profil` den neuen Stand
ohne und mit allen drei Optionen. Die ersten drei Zahlenspalten zählen
die häufigsten Ursachen neuer Gruppen pro Bild. Hinzu kommen eine erste
Gruppe und ein Materialwechsel. Die letzten beiden Spalten sind verstrichene
Mikrosekunden in Godot pro Bild, einschließlich möglicher Wartezeiten.

| Karte | Stand | Polygon | Befehlstyp | Textur | Aufzeichnen | Ausgeben |
|---|---|---:|---:|---:|---:|---:|
| Beaumont-Hamel | Vorher | 260,7 | 144,3 | 119,9 | 157 | 160 |
| Beaumont-Hamel | HUD | 231,8 | 111,5 | 86,2 | 158 | 148 |
| Beaumont-Hamel | Alle | 111,9 | 111,5 | 86,2 | 157 | 129 |
| Pozières | Vorher | 214,7 | 120,5 | 120,6 | 151 | 155 |
| Pozières | HUD | 204,1 | 95,7 | 86,6 | 160 | 153 |
| Pozières | Alle | 93,4 | 95,7 | 86,6 | 135 | 98 |

Nach dem Verbinden der Linien bleiben höchstens 26,4 bzw. 21,0 direkt
benachbarte Polygone mit gleichem Grundzustand pro Bild übrig. Für eine
weitere Zusammenfassung über Befehlsgrenzen hinweg oder einen zusätzlichen
Texturspeicher ist der mögliche Gewinn zu klein. Die zwischen 0,23 und
0,31 ms gemessene Verarbeitung beider Schleifen erklärt allein keinen
großen Anteil der Prozesszeit. Auch die deutlich geringere Zahl von
Zeichenaufrufen brachte keinen belastbaren CPU-Gewinn.

## Einzelversuche und GPU-Profil

Je zwei weitere Läufe bei fester Kamera grenzen die Beiträge ein
(`single`). Alle enthalten dieselbe neue Oberfläche. Der unveränderte
Eigenbau und der Fork verwenden dieselben ARM64-Bauoptionen. Die zweite
Serie begann in umgekehrter Reihenfolge. Die Läufe mit korrigiertem
Ausschnitt wurden anschließend auf beiden Karten wiederholt. Angegeben
ist das Mittel der beiden Laufwerte je Karte in ms pro Bild, jeweils
**Beaumont-Hamel / Pozières**. Die kleine Stichprobe dient der Diagnose.
Für den Gesamtgewinn zählt die gemeinsame Messung oben.

| Eigenbau | CPU | GPU | P99 | RSS in MiB |
|---|---:|---:|---:|---:|
| Godot 4.8 unverändert | 8,134 / 7,939 | 13,681 / 12,768 | 19,22 / 17,49 | 857 / 849 |
| Fork, alles aus | 7,233 / 7,632 | 13,861 / 12,862 | 20,22 / 18,36 | 869 / 850 |
| Nur Ausschnitt | 5,845 / 7,364 | 12,727 / 12,060 | 19,77 / 17,95 | 871 / 851 |
| Nur kompakte SSAO | 7,758 / 7,766 | 13,290 / 12,472 | 18,79 / 17,45 | 864 / 859 |
| Nur verbundene Linien | 6,248 / 8,166 | 13,756 / 12,959 | 20,20 / 17,61 | 862 / 851 |

Das Aussparen der verdeckten Fläche im opaken Durchgang hatte den
größten Effekt. Die kompakte SSAO sparte in beiden Szenen ebenfalls
GPU-Zeit. Die Wirkung der Linien auf die CPU wechselte je nach Karte
das Vorzeichen.

Separate Profile mit `--gpu-profile -- --ssao-profile` trennen die
SSAO-Arbeit in drei Schritte. Die Tabelle zeigt den Median der letzten
fünf Profilausgaben eines Laufs in ms pro Bild. Die zusätzlichen
Zeitstempel und getrennten Befehlslisten kosten selbst Zeit.

| Karte | Fork | Gather | Blur | Interleave | Opak | Tiefenvorlauf |
|---|---|---:|---:|---:|---:|---:|
| Beaumont-Hamel | Aus | 0,703 | 0,102 | 0,336 | 7,419 | 1,589 |
| Beaumont-Hamel | Alle | 0,708 | 0,102 | 0,032 | 6,123 | 1,591 |
| Pozières | Aus | 0,707 | 0,102 | 0,335 | 6,835 | 1,775 |
| Pozières | Alle | 0,708 | 0,100 | 0,031 | 5,865 | 1,460 |

Bei 2880 × 1800 im Fenster (`fenster`, je ein Lauf) änderte sich die
GPU-Zeit vom offiziellen Export zum Fork in Beaumont-Hamel von 11,229
auf 10,195 ms, in Pozières von 11,179 auf 11,108 ms. Die CPU benötigte
7,049 → 6,140 und 7,060 → 6,394 ms. Wegen der Einzelmessung und der
kleinen GPU-Differenz in Pozières lässt sich der Gewinn bei nativer
Auflösung nicht auf alle Fenstergrößen übertragen.

## Bildvergleich und Bedienung

Für den [Bildtest](Renderer.md#vergleich-wiederholen) liefen beide Karten
in nativer Auflösung mit eingefrorener Spiel- und Shader-Zeit. Pro Karte
und Variante entstanden fünf Paare mit und ohne Kameraoptionen. Die
Linienoption blieb innerhalb eines Paares gleich.

- Mit sechs logischen Punkten Reserve unterschieden sich am Rand von
  Pozières noch 50 Pixel um mehr als eine Farbstufe. Die Ursache war die
  Suche von FXAA entlang langer Kanten. Mit 21 physischen Pixeln Reserve
  waren die zehn Paare für den Ausschnitt allein zunächst bytegleich.
  Im abschließenden Test nach der Änderung am Laden der Netze unterschieden
  sich neun Paare gar nicht und im Gefechtsbild von Beaumont-Hamel genau
  ein Pixel (366, 1646) um eine Stufe je Kanal. Geprüft wurden Gefecht,
  Auswahl, eingeklappte Leiste, Pause und SSAO-Ansicht. Einen Lauf mit
  verschobener Kamera hat der Test verworfen. Er wurde wiederholt.
- Mit zusätzlicher kompakter SSAO wich die SSAO-Ansicht höchstens um
  eine von 255 Stufen ab. Im fertigen Gefechtsbild betrug die mittlere
  absolute Abweichung je Farbkanal 0,00254 bzw. 0,00231 Stufen. Einzelne
  Kanten wichen um bis zu 73 bzw. 57 Stufen ab. Mehr als vier Stufen
  betrafen 0,00396 % bzw. 0,00386 % der Kanalwerte. Es waren keine Lücken
  oder versetzten Schatten erkennbar. Die Bilder sind nicht pixelgleich.
- Auf beiden Karten wechselte der SSAO-Puffer bei 2049 × 1201 Pixeln
  korrekt von 513 × 301 auf volle Größe, zurück und wieder auf volle
  Größe beim Wechsel von Low auf Medium, Low und Widerruf der Anforderung.
- Bei getrennten Starts können sich Wind, Wolken und Gewässer unterscheiden.
  Geprüft wurden Zoom 2, 5, 10 und Übersicht. Kopfzeile, Listenbereich und
  untere Leiste stimmten im Frontbild des offiziellen Exports mit #105
  pixelgenau überein. Pro Karte und Export erfasste `--zoomfahrt` je 17
  Bilder mit Zoom, Schwenk und Drehung an den Übergängen 3,8, 10 und 25.
  Die Bildänderung am Wechsel lag jeweils höchstens 2 % vom Median der
  zugehörigen Fahrt entfernt.

Bei der ersten Abnahme meldete Godot beim erneuten Auslesen von
`MeshInstance3D.Mesh` in `BuildRelief` einmal `Handle is not initialized`.
Die Eingabeprüfungen liefen trotzdem bis zum Ende. Die Geländeerstellung
reicht die Netze jetzt direkt an die Reliefdarstellung weiter. Beide
Exporte bestanden anschließend `--anzeigetest`, `--bedienung --klein`,
`--sommetest --klein` und `--abnahme --macbook --kompakt` ohne Fehler. Die
Kameratests für beide Seiten und Karten ergaben gleiche Maus-, Trackpad-
und Zoomwerte. Geprüft wurden auch die Treffpunkte nach F11, das
Randscrollen vor und nach Klick und Zoom, die taktische Karte, die
Schlachtfeldansicht und die Rückkehr aus dem Leerlauf.

Der reguläre Export bestand außerdem die Grabenprüfung und den
Leerlauftest. Die ruhende Kamera am Hauptquartier
erreichte auf beiden Karten 5,0 FPS bei 20 Schritten in fünf Sekunden.
In Beaumont-Hamel liefen Übersicht und Pause beim ersten Mal mit 12,0
und 14,4 FPS. Bei der Wiederholung waren es wie in Pozières 5,0 und
2,0 FPS. Die Ursache des einmalig höheren Werts blieb offen.
In der freien Übung mit bewegten Trupps erreichten die Übersichten
60,0 und 60,1 FPS, in der Pause jeweils 2,0 FPS ohne Simulationsschritt.

# Rechenzeit im laufenden Gefecht · 17. Dezember 2026

Für #97 liefen der
Ausgangsstand `1d3c453` und der gemeinsame Stand von #100, #103 und #99
abwechselnd als signierte macOS-Exporte auf einem Apple M2 Pro. Für die
Referenz wurde nur der Fronttest um Kamerafahrt und Allokationsmessung
ergänzt. Beide verwenden Godot 4.8 .NET, Metal 4, Forward+,
3456 × 2168 Pixel, 3D-Faktor 1, FXAA, SSAO und Sonnenschatten.

## Gefecht bei fester Kamera

[Fronttest](Erweiterungen.md#bildzeiten-vergleichen) mit Startwert 1916,
klassischem Gegner, Zoom 10 und 46 Bodentrupps zu Beginn. Nach 55 Bildern
Vorlauf folgten jeweils 480 Bilder mit 32 Simulationsschritten. In
Beaumont-Hamel war Graben B umkämpft, Schritte 582 bis 614 mit bis zu
11 sichtbaren Trupps. In Pozières war es Graben C, Schritte 569 bis 601
mit bis zu 12 sichtbaren Trupps. Die Bildrate war auf 60 FPS begrenzt.

Jeder Lauf liefert eine mittlere Zeit in ms pro Bild. Die Tabelle zeigt
Median und Spannweite aus fünf Läufen je Stand und Karte. Für das Ziel
zählt pro Karte und Messgröße das 0,7-Fache des neu gemessenen Ausgangswerts.
Die Zeiten aller CPU-Threads und die von Godot gemessene GPU-Zeit des
Spielfensters überlappen sich. Sie geben keinen Verbrauch in Watt an.
Die [36 Einzelmessungen](Gefecht-97.csv)
enthalten auch Kamerafahrt und Fenster. Die Spalte `pan` kennzeichnet die Fahrt.

| Karte | Zeit | Vorher → nachher | Änderung | Ziel | Noch einzusparen | Spannweite vorher → nachher |
|---|---|---:|---:|---:|---:|---|
| Beaumont-Hamel | CPU | 7,490 → 7,286 | −2,7 % | 5,243 | 2,043 | 6,957–7,533 → 5,587–7,532 |
| Beaumont-Hamel | GPU | 14,097 → 13,729 | −2,6 % | 9,868 | 3,861 | 13,981–14,229 → 13,672–13,967 |
| Pozières | CPU | 7,395 → 7,139 | −3,5 % | 5,177 | 1,963 | 6,914–7,651 → 6,761–7,444 |
| Pozières | GPU | 13,153 → 12,828 | −2,5 % | 9,207 | 3,622 | 13,086–13,199 → 12,766–13,042 |

Die folgenden Perzentile beziehen sich auf die tatsächlichen Bildabstände.
Die letzte Zeitspalte berücksichtigt nur die 32 Bilder mit Simulationsschritt.
Die Bytes zählen die verwalteten Speicheranforderungen des Hauptthreads
pro Bild im gesamten Messintervall.

| Karte | P95 ms | P99 ms | P95 mit Schritt ms | Bytes je Bild | Änderung |
|---|---:|---:|---:|---:|---:|
| Beaumont-Hamel | 16,76 → 17,56 | 16,88 → 19,73 | 17,33 → 20,69 | 52928 → 13592 | −74,3 % |
| Pozières | 16,75 → 18,83 | 17,23 → 19,67 | 17,34 → 22,42 | 51501 → 15141 | −70,6 % |

Beide Karten erreichen im Median 60,0 FPS. Die GPU-Zeit sank in allen
zehn Messpaaren. Die CPU-Zeit sank in drei von fünf Paaren in
Beaumont-Hamel und vier von fünf in Pozières. Ihre Spannweiten überlappen
sich. Der Hauptthread fordert deutlich weniger Speicher an, während
die Prozesszeit nur wenig sinkt. Die längeren Bildabstände bei den
langsamsten Bildern, besonders bei Simulationsschritten, bleiben ein Nachteil.
Das Ziel von je 30 % ist auf beiden Karten offen.

## Kamerafahrt und Fenster

Bei der Kamerafahrt schwenkte die Kamera in derselben Szene zweimal um zwei Felder
nach links und rechts. Die GPU-Zeit stieg im Median, obwohl die CPU-Zeit
sank. Die Einsparung bei fester Kamera lässt sich deshalb nicht auf
andauerndes Schwenken übertragen. Die folgende Tabelle zeigt die Mediane aus
drei Läufen je Stand und Karte in ms pro Bild.

| Karte | CPU | Änderung | GPU | Änderung | P95 | P99 | P95 mit Schritt |
|---|---:|---:|---:|---:|---:|---:|---:|
| Beaumont-Hamel | 7,529 → 7,308 | −2,9 % | 14,032 → 14,214 | +1,3 % | 17,00 → 17,10 | 17,16 → 19,49 | 17,73 → 20,01 |
| Pozières | 7,603 → 7,062 | −7,1 % | 13,223 → 13,634 | +3,1 % | 16,75 → 17,05 | 17,21 → 17,75 | 17,79 → 17,31 |

In einer separaten Messkopie wurde bei identischer Kamerafahrt und
festgehaltenem Spielstand zwischen aktuellem und altem Bodenshader
gewechselt. Drei Abschnitte mit je 180 Bildern pro Variante ergaben im
Median 14,394 bzw. 14,008 ms GPU-Zeit in Beaumont-Hamel und 13,173 bzw.
13,289 ms in Pozières. Der Wechsel zum alten Shader brachte also nur
in Beaumont-Hamel einen Vorteil. Das Spiel behält einen gemeinsamen
Shader mit direkter Berechnung während des Schwenkens.

Im Fenster mit 2880 × 1800 bei fester Kamera ergab je ein Kontrollpaar
in Beaumont-Hamel 7,374 → 6,557 ms CPU und 11,392 → 11,352 ms GPU.
Für Pozières waren es 7,121 → 6,365 ms CPU und 10,751 → 10,679 ms GPU.

## Anzeige und Gelände

Der separate `--hudtest` zählt die Neuzeichnungen und die pro Ebene
in den C#-Zeichenaufrufen angeforderten Bytes über die gesamten 480 Bilder.
Die Anzahl der Aufrufe war auf beiden Karten gleich.

| Ebene | Aufrufe | Bytes Beaumont-Hamel | Bytes Pozières |
|---|---:|---:|---:|
| Aufteilung und Sichttextur | 32 | 21504 | 24200 |
| Stellungen | 32 | 103168 | 89088 |
| Trupps | 480 | 869696 | 742672 |
| Ziele | 32 | 221656 | 147920 |
| Effekte | 480 | 194176 | 195072 |
| Kopfzeile | 32 | 37280 | 39360 |
| Gruppen | 32 | 292944 | 306768 |
| Befehle, Minikartengrund und Dialoge | je 0 | 0 | 0 |
| Minikartenzeichen | 32 | 48640 | 48640 |
| Hinweise | 32 | 28160 | 28984 |
| Baukarten | 8 | 2688 | 2688 |

Das Sichtnetz blieb im gesamten Messintervall erhalten. Der Sichttest
vergleicht jedes Feld mit `BattleView.Visible`, auch bei leerer Karte,
Bunkerwechsel, Flugzeugstart und mehrfeldrigen Gebäuden am Kartenrand.

Der Boden verwendet bei ruhender Kamera eine zusätzliche Textur mit
rund 57 MiB Nutzdaten und vier zusätzliche Bytes je Geländepunkt.
Die Textur entsteht zur Laufzeit ohne zusätzliche Importdateien. Bewegung,
MSAA und überlappende Flächen mit abweichender Höhe verwenden die direkte
Berechnung. Wetter, Spuren, Einschläge und Wasser bleiben beweglich.

Mit `--gpu-profile` lag die Zeit im Tiefen- und Normalendurchgang in
Beaumont-Hamel bei 2,273 → 1,588 ms, in Pozières bei 2,082 → 1,443 ms.
Der Farbdurchgang für deckende Flächen stieg von 7,143 auf 7,362 ms bzw.
von 6,622 auf 6,831 ms. Das sind die Mediane der letzten sechs Ausgaben
je eines gesonderten Profillaufs. Die Einsparung eines einzelnen
Durchgangs lässt sich nicht auf das gesamte Bild übertragen.

## Bildvergleich und Tests

Die Vergleichsbilder entstanden mit `--fixed-fps 60 --disable-vsync`
außerhalb der Zeitmessungen. In den Frontbildern stimmen die obere und
untere Leiste einschließlich Minikarte pixelgenau überein. Die mittlere
absolute Abweichung im Gesamtbild beträgt je RGB-Kanal 0,60 in
Beaumont-Hamel und 0,30 in Pozières auf der Skala von 0 bis 255.
Die Bilder sind nicht identisch. Bei Zoom 2, 5, 10 und in der Übersicht
waren keine neuen Kachelnähte oder unschärferen Texturen erkennbar.
Geprüft wurden auch Grabenkanten, Geländeübergänge im Nebel, Spuren,
Pfützen und Schatten. Die Zoomfahrten über 3,8, 10 und 25 zeigten
auf beiden Karten keine auffälligen Sprünge. Der quadratische Mittelwert
der Pixeldifferenz beim Wechsel lag jeweils höchstens 2 % über dem
Median der benachbarten Bildpaare.

Bei einer Aufnahme in Pozières blieb der Vollbildwechsel zunächst
unvollständig. Die Wiederholung lieferte das erwartete Format. Alle
Zeitmessungen liefen ohne Bildaufnahmen.

Bestanden haben `./pruefen.sh`, die acht Tests für `docs/front.py`, Export
und Signaturprüfung, `--anzeigetest`, `--bedienung --klein`,
`--sommetest --klein` und `--abnahme --macbook --kompakt`. Die Tests
umfassen unter anderem F3, F11, taktische Karte, Minikartensprung,
Befehle, Ausbildung, Pause und Neustart. Die Geländetests liefen mit
und ohne `--graeben`. Im Leerlauf am HQ blieben beide Karten bei
5,0 FPS und 20 Schritten in fünf Sekunden. In der freien Übung mit
bewegten Trupps erreichten beide Übersichten 60,1 FPS, in der Pause
2,0 FPS und null Schritte.

# Rechenzeit im Leerlauf · 16. Dezember 2026

Der [Leerlauftest](Erweiterungen.md#leistung-im-leerlauf-messen) lief im
signierten macOS-Export auf einem Apple M2 Pro mit Godot 4.8 .NET, Metal 4
und Forward+. Das native Vollbild hatte 3456 × 2168 Pixel, 3D-Faktor 1
und FXAA. Verglichen wurden der Stand `bc9f848` mit der bisherigen
Bildsteuerung und der optimierte Export. Beide verwenden dieselbe Messung,
Startwert 1916 und die regulären Bildgrenzen des jeweiligen Spiels.

Jede Zelle zeigt den Median aus drei Läufen je Stand. Pro Ansicht folgten
auf eine Sekunde Vorlauf fünf Sekunden Messzeit. Die CPU-Spalte umfasst
alle Threads des Prozesses, die GPU-Spalte die von Godot für das
Spielfenster gemeldete Renderzeit. Die Einsparung bezieht sich jeweils
auf den bisherigen Median. Die Zeiten sind keine Messung der elektrischen
Leistungsaufnahme.

| Karte | Ansicht | Bilder/s | CPU ms/s | CPU gespart | GPU ms/s | GPU gespart |
|---|---|---:|---:|---:|---:|---:|
| Beaumont-Hamel | Menü | 30,0 → 2,0 | 235,9 → 27,2 | 88,5 % | 34,7 → 2,5 | 92,8 % |
| Beaumont-Hamel | HQ-Gefecht · Übersicht | 60,2 → 5,0 | 315,5 → 128,6 | 59,2 % | 716,4 → 81,2 | 88,7 % |
| Beaumont-Hamel | HQ-Gefecht · HQ | 60,0 → 5,0 | 320,3 → 101,1 | 68,4 % | 764,8 → 83,9 | 89,0 % |
| Beaumont-Hamel | HQ-Gefecht · Pause | 12,0 → 2,0 | 98,2 → 36,4 | 62,9 % | 196,5 → 35,8 | 81,8 % |
| Pozières | Menü | 30,0 → 1,8 | 217,1 → 25,7 | 88,2 % | 37,2 → 2,3 | 93,8 % |
| Pozières | HQ-Gefecht · Übersicht | 60,1 → 5,0 | 334,3 → 119,7 | 64,2 % | 723,3 → 78,4 | 89,2 % |
| Pozières | HQ-Gefecht · HQ | 60,0 → 5,0 | 321,9 → 105,6 | 67,2 % | 765,8 → 86,6 | 88,7 % |
| Pozières | HQ-Gefecht · Pause | 12,0 → 2,0 | 100,1 → 40,4 | 59,6 % | 205,4 → 35,5 | 82,7 % |
| Beaumont-Hamel | Freie Übung · Übersicht | 30,0 → 4,0 | 312,7 → 116,3 | 62,8 % | 362,3 → 72,6 | 80,0 % |
| Beaumont-Hamel | Freie Übung · HQ | 30,0 → 4,0 | 280,7 → 79,1 | 71,8 % | 384,9 → 70,5 | 81,7 % |
| Beaumont-Hamel | Freie Übung · Pause | 12,0 → 1,8 | 110,4 → 36,2 | 67,2 % | 205,8 → 36,1 | 82,5 % |
| Pozières | Freie Übung · Übersicht | 30,0 → 4,0 | 298,0 → 118,6 | 60,2 % | 366,3 → 66,3 | 81,9 % |
| Pozières | Freie Übung · HQ | 30,0 → 4,0 | 287,4 → 77,5 | 73,0 % | 390,6 → 71,3 | 81,7 % |
| Pozières | Freie Übung · Pause | 12,0 → 2,0 | 113,7 → 36,2 | 68,2 % | 193,0 → 36,3 | 81,2 % |

Im HQ-Gefecht läuft der Computergegner weiter. In der freien Übung stehen
drei Züge mit zusammen 33 Trupps je Seite. Die Übersicht hat Zoom 58,9
in Beaumont-Hamel und 57,5 in Pozières. HQ und Pause verwenden Zoom 10.
In allen 48 laufenden Messphasen machte die Spieluhr jeweils genau
20 Schritte, in allen 36 Menü- und Pausenmessungen keinen. Im Median
sank die CPU-Zeit je Szene um 59,2 bis 88,5 %, die GPU-Zeit um 80,0 bis
93,8 %. Im ersten optimierten Übungslauf am HQ in Beaumont-Hamel gab
es einen Ausreißer mit 25,2 Bildern/s, 160,4 ms/s CPU und 339,6 ms/s
GPU. Er ist in der Auswertung enthalten. Die beiden Wiederholungen
lieferten jeweils 4,0 Bilder/s.

Während der Aufstellung in der freien Übung erreichten beide Karten in
der Übersicht 60,1 Bilder/s. Bei Zoom 10 am HQ waren es in Beaumont-Hamel
4,8 und in Pozières 60,0 Bilder/s. Der Anzeigetest prüfte die sofortige
Rückkehr zur 60-FPS-Grenze bei Mausbewegung und Kamerasprung sowie die
Reaktion auf sichtbare Truppbewegung ohne Eingabe.

Der separate Fronttest mit `--vergleich` und 46 Trupps zu Beginn lief
ohne Bildgrenze. In jeweils 480 Bildern gab es 32 Simulationsschritte.
Der Median lag in Beaumont-Hamel bei 14,37 ms pro Bild und in Pozières
bei 13,43 ms. Die Aufnahmen bei Zoom 10 und 5 zeigten in beiden Szenen
die Geländeoberflächen, die Einheiten und ihre Markierungen.

# Randbewegung und Artillerieton · 16. Dezember 2026

Die macOS-App bestand `--abnahme` im Fenster mit 1024 × 640 und im
Vollbild mit 3456 × 2168. Auf beiden Seiten in Beaumont-Hamel und Pozières
verschoben die über den Viewport gesendeten Mausbewegungen die Karte
an allen vier Fensterrändern in einer Viertelsekunde um mehr als
60 Bildpunkte der Spieloberfläche. Der Test prüfte auch die diagonale
Bewegung an der unteren rechten Ecke und den Stopp über Minikarte und
Einheitenliste.

Der Bedienungstest `--bedienung --klein` bestand beim Start im Fenster
ohne Bildschirmaufnahmen und beim Start im Vollbild mit Aufnahmen.
Beim Wechsel zu „Nur Ziel 2“ und bei der Rückkehr zur Spielauswahl
wartet der Test, bis Godot die neuen Schaltflächen gezeichnet hat.

In der freien Übung blieb die Artillerie neben den Zugschildern auswählbar.
Bei einem Ziel außerhalb der Sicht spielte die App den Abschuss an der
eigenen Stellung und die Explosion am Einschlagort ab. Der Spielkern
lieferte dafür weder eine zusätzliche Treffermeldung noch sichtbaren Rauch.
Der Tontest prüfte zehn Spuren sowie die Überblendung der Musik.
Alle 58 Tondateien ließen sich aus 30 geprüften Quellen mit identischen
Audiodaten neu erzeugen.

# Befehlsbestätigungen und Bewegungsrufe · 16. Dezember 2026

Die fünf Bestätigungen entsprechen der um 30 Prozent beschleunigten Hörprobe.
„Los, los, los!“ und „Schnell!“ liegen in jeweils drei Aufnahmen mit
ursprünglichem Sprechtempo vor. Beim erneuten Schnitt aus 33 geprüften
Quelldateien stimmten die Audiodaten aller 64 Spielklänge mit den Dateien
im Projekt überein.

Die entpackte macOS-Universal-App bestand den Pakettest mit 16 Starts
sowie die Bedienungs- und Abnahmetests. Im [Tontest](../Game/AudioCheck.cs)
lösten ein direktes Bewegungsziel, Vorrücken und Patrouillieren einen
Bewegungsruf aus. „Stellung halten“ löste eine Bestätigung aus. Ein
ungültiges Ziel blieb stumm. Auch bei rasch folgenden Aufträgen sprach
nur eine Einheit zur selben Zeit. Die Wiedergabe startete am Ort der
Einheit mit dem Tonhöhenfaktor 1.

Das [Tonmenü](Spielhandbuch.md#ton-und-lautstärke) zeigte bei 1024 × 640
alle zwölf Spuren. Der Test prüfte das getrennte Abschalten und Speichern
der beiden Stimmenregler und die Übernahme eines stummgeschalteten
älteren Profils. Vier Durchläufe je Gruppe blieben ohne unmittelbare
Wiederholung derselben Aufnahme.

# Räumlicher Ton · 16. Dezember 2026

Die Messung verwendet den Stereoausgang der entpackten macOS-App auf
dem Apple M2 Pro. Der Test in [AudioCheck.cs](../Game/AudioCheck.cs)
spielte dieselbe Aufnahme an derselben Stelle auf der Karte ab und
maß pro Durchlauf rund 320 Millisekunden. Die Werte zeigen den Effektivwert
jedes Kanals bezogen auf die Vollaussteuerung.

| Lage im Bild | Links | Rechts |
| --- | ---: | ---: |
| Rechts | 0,0282 | 0,0729 |
| Nach 180 Grad Drehung links | 0,0699 | 0,0271 |

In der Draufsicht fiel der gemeinsame Pegel beim Herauszoomen von
0,0742 auf 0,0301. Beim Halbieren des Reglers blieb der Pegel innerhalb
der Prüftoleranz von 39 bis 61 Prozent des Ausgangswerts. Die Prüfung
erfasst den Spielton vor der Ausgabe am Gerät. Lautsprecher und
Raumakustik beeinflussen den persönlichen Höreindruck.

Die Prüfungen erfassten außerdem zwei gleichzeitige Quellen, getrennte
Schalter für Schritte und Ausrüstung, Stummschalten, Pause, Fortsetzen
und das Überblenden von Wind. Der damalige Test im Tonmenü prüfte elf Spuren
und die Übernahme älterer Einstellungen. Alle 57 Tondateien waren
verschieden. Vier vollständige Durchläufe je Aufnahmegruppe blieben
ohne direkte Wiederholung. Die [Aufnahmeanleitung](Erweiterungen.md#räumliche-wiedergabe)
beschreibt die optionale Stereo-Hörprobe.

# Die Somme, Wechselnde Front und Bedienung · 16. Dezember 2026

Der Test lief mit Godot 4.8 .NET, Metal und Forward+ auf einem Apple
M2 Pro. Die entpackte macOS-App enthält die Versionen für arm64 und
x86_64. Die Signaturprüfung war vor und nach dem Verpacken erfolgreich.
Die Spieltests liefen auf Apple Silicon.

| Prüfung | Beobachtung |
| --- | --- |
| `./pruefen.sh` | Der Spielkern schloss alle fünf Missionen auf beiden Seiten auf Leicht ab. Die Wegzeit stimmte auf beiden Gefechtskarten beim ersten Eintreffen mit der Vorschau überein. Bei einem Gleichstand blieb die Runde ohne Punkt. |
| `--pakettest` | Alle 16 Kombinationen aus Spielweise und Karte starteten aus dem entpackten ZIP. |
| `--sommetest` | Die automatisierte Bedienung im Spielfenster erreichte 13 von 15 Sternen. Freischalten, Weiterspielen und erneutes Laden des Fortschritts gelangen. |
| `--bedienung` und `--sommetest` | Klick, Umschalt-Klick und Doppelklick auf Zugschilder funktionierten. Der Kartensprung erhielt Auswahl und Zoom. Ohne Klick blieb der Ausschnitt unverändert. |
| `--abnahme` und `--spiele` | 24 Gefechte und 18 Übungsspiele bestanden die bisherigen Prüfungen. |

Der erste Tontest vor dem Einbau des Raumklangs prüfte die damals zehn
Schalter, ihre Regler, das Probehören, den Gesamtregler und das Speichern. Nach dem Schließen des
Tonfensters lief eine aktive Partie weiter und eine pausierte blieb
stehen. Der Durchlauf im Spiel nutzte den Ersatzton für Befehle.
Eine separate Probe mit `SoundBank` auf demselben Mac bestätigte den
Start und das Ende der deutschen Sprachausgabe bei 20 Prozent Pegel.
Bei abgeschalteter Befehlsbestätigung startete keine Ausgabe.

Die [Prüfbefehle](Erweiterungen.md) lassen sich mit einem neuen Export
wiederholen. Die Ergebnisse stammen aus automatisierten Partien. Wie
sich Schwierigkeit und Klangmischung für Spieler anfühlen, bleibt offen.

# Spielbuild und Tests · 15. Dezember 2026

Auf einem Apple M2 Pro mit zwölf CPU-Kernen unter macOS 27.2.1
und .NET SDK 10.0.405 dauerte der gewöhnliche Lauf mit
`./pruefen.sh` rund 4,5 Sekunden. Die Tabelle zeigt den Median aus
je drei Läufen in Sekunden.

| Ausgangslage | Bisher | Neu | Zeit gespart |
| --- | ---: | ---: | ---: |
| Ohne Änderung am Quellcode | 15,47 | 4,53 | 70,7 % |
| Nach `touch Core/Session.cs` | 17,95 | 5,94 | 66,9 % |
| Frisches Quellverzeichnis | 16,97 | 5,18 | 69,5 % |

Die Vergleichsmessung auf `126fdc3` erfasst die verstrichene Zeit
für `dotnet build Game/Redoubt.csproj` und danach drei Aufrufe von
`dotnet run -c Release --project Checks --` mit `1916`, `--uebungsheft`
und `--spiele`. Im frischen Verzeichnis fehlten alle lokalen
Build-Ergebnisse. SDK, Paketcache und Compiler-Dienst standen beiden
Fassungen zur Verfügung. Godot-Import und App-Export sind separat.

Der Standardlauf prüft das Übungsheft bereits. Der gemeinsame Lauf
spart die Wiederholung und führt unabhängige Partien parallel aus.
Die drei Einzelprotokolle stimmen bytegenau mit dem Ausgangsstand
überein. Das kombinierte Protokoll enthält den Übungsheftbericht
einmal und die Erfolgsmeldung nach den Übungsspielen.

# Klassische Zielwahl · 15. Dezember 2026

Der **Computergegner** gewann gegen die bisherige Planung 1.388 von
2.400 Partien. Das sind 188 zusätzliche Siege. Bei den **eigenen Trupps
auf Stufe 4** sank die Wechselrate in der Grabenherrschaft um 42,8 %.
Dabei erreichten im Mittel 16,12 statt 15,74 Trupps je Partie ihr Ziel.

| Untersuchte Seite | Partien je Fassung | Siegquote alt | Siegquote neu | Änderung in Prozentpunkten | 95-%-Intervall |
| --- | ---: | ---: | ---: | ---: | ---: |
| Gegner insgesamt | 2.400 | 50,00 % | 57,83 % | +7,83 | +6,63 bis +9,04 |
| Gegner in Beaumont-Hamel | 1.200 | 50,00 % | 61,75 % | +11,75 | +10,25 bis +13,25 |
| Gegner in Pozières | 1.200 | 50,00 % | 53,92 % | +3,92 | +2,17 bis +5,75 |
| Stufe 4 in der Grabenherrschaft | 1.200 | 38,83 % | 40,83 % | +2,00 | +0,58 bis +3,42 |

Der Gegner gewann in 16 von 24 Gruppen häufiger. Der größte Rückgang
im Abschlusstest betraf Blau in Pozières bei der Grabenherrschaft auf
Normal mit 70 statt 76 Siegen. Gold auf Leicht gewann dort sechs statt
elf Partien. Schon im ersten Vergleich waren es drei statt elf.
Die Wechselrate des Gegners sank insgesamt von 1,55 auf 1,12 je 1.000
freie Truppschritte. Im HQ-Gefecht stieg sie von 0,52 auf 0,61.

Auf Stufe 4 gewannen die eigenen Trupps in der Grabenherrschaft 490
statt 466 Partien. Die Wechselrate sank von 1,93 auf 1,10 je 1.000 freie
Truppschritte. Beide Fassungen hatten dort null Leerlauf.
Der größte Gewinn entfiel auf Blau in Pozières gegen Normal mit
33 statt zwei Siegen. Gold in Beaumont-Hamel gewann gegen Normal
40 statt 37 Partien, gegen Schwer aber nur zehn statt 19.
Alle 1.200 HQ-Verläufe blieben paarweise identisch. Bei zusammengefassten
Spielmodi verändern sich die Leerlaufquoten durch unterschiedliche
Partiedauern. Auf Gold steigen sie je Karte um weniger als 0,04
Prozentpunkte. Die Zahl der Leerlaufschritte bleibt gleich.

Die [Freigabegrenzen für die Netze](KI-Studie.md#zählweise-und-freigabe)
aus #84 werden auch mit diesen Regeln nicht durchgehend erreicht.
Unter anderem liegt die Siegquote des Gegners unter 60 %. Beide
Prüfmodelle bleiben außerhalb des Standardexports.

## Von der Modellbeobachtung zur Regel

Die beiden [Prüfmodelle aus #84](KI-84-Pruefstand.json) bewerteten
je 480 klassische Partien, ohne Befehle zu geben. Bei 1.972 von 2.276
[vermeidbaren Wechseln](KI-Studie.md#zählweise-und-freigabe) des Gegners
und 2.146 von 2.302 auf Stufe 4 bevorzugten sie den bisherigen Abschnitt.
War die bisherige Zone keine Option, wich das Gegnernetz in 2.423 Fällen
von der klassischen Zielzone ab. Davon entfielen 2.279 auf eine eigene
Zone. Auf Stufe 4 wählte das Netz bei allen 9.334 neuen Zuteilungen
dieselbe Zone wie die klassische KI.

Daraus entstanden zwei Regeln für freie Trupps. Sie verfolgen einen
erreichbaren Auftrag länger und dürfen bei ausbleibendem Fortschritt
oder dringendem Bedarf umplanen. Nur der Computergegner prüft bei
neuen Zuteilungen, ob eine eigene Zone schneller erreichbar ist.
Entscheidend ist der Weg zu einem verfügbaren Platz. Die Regeln gelten
auf beiden Karten und Seiten. Das Spiel benötigt dafür keine Gewichte.

Ein erster Vergleich ab 920018 ergab 1.375 statt 1.200 Siege für den
Gegner. Auf Stufe 4 fiel Gold in Beaumont-Hamel bei der Grabenherrschaft
gegen Normal von 40 auf 22 Siege je 100 Partien. Daraufhin verglichen
wir weitere Regeln auf 60 getrennten Validierungswerten ab 940016.
Am besten schnitt für eigene Trupps der Wechsel zu einem noch zu
erobernden Abschnitt ab, sobald der bisherige der eigenen Seite gehört.
Er brachte 292 statt 270 Siege in 720 Partien bei null Leerlauf.
Beim Gegner blieb die bereits geprüfte Variante mit 419 statt 358 Siegen.
In keiner der zwölf Gruppen sank ihre Zahl der Siege um mehr als drei
je 60 Partien.

## Prüfverfahren

Der [Prüflauf](Erweiterungen.md#abgrenzung-zum-ki-training) vergleicht
die Regeln auf 100 weiteren Startwerten von 960018, 960019 bis 960998,
960999. Pro Rolle gibt es 2.400 Paare aus zwei Karten, zwei Spielmodi,
drei Profilen und zwei Seiten. Nur die beobachtete Seite ändert ihre
Zielwahl. Die Gegenseite behält die ursprüngliche Zuteilung. Für die
eigenen Trupps gilt die feste Spieleröffnung auf Stufe 4.
192 Referenzpartien stimmten mit dem Spielkern von `a5295a1` in den
Verlaufsprüfsummen und den verglichenen Zählern überein. Bei erneuter
Ausführung der ersten 384 Partien waren die JSON-Zeilen bytegleich.
Alle 9.600 Partien endeten innerhalb der 14.400 erlaubten Schritte.
65 davon dauerten länger als 15 Spielminuten. Für die Liga gilt eine
eigene, kürzere Grenze.

Die [Tabelle](KI-Regelvergleich.csv) zeigt Siege und Remis je Variante.
Siegquote und Leerlauf sind Prozentwerte. Die Differenz der Siegquoten
und ihre 95-%-Grenzen stehen in Prozentpunkten. Die [Auswertung](../Training/rules.py)
zieht 10.000 gepaarte Stichproben über Startwerte mit Zufallsstart 426.
Alle zugehörigen Partien bleiben zusammen. Wechsel und vermeidbare Wechsel
zählen je 1.000 freie Truppschritte. Ankünfte erfassen je Partie jeden
Trupp, der mindestens einmal sein Ziel erreicht. Die Simulation enthält
keine menschlichen Vergleichspartien.

## Übungen und Schwierigkeit

In der Liga mit den Startwerten 1916–1940 endeten alle 600
Partien innerhalb von 15 Spielminuten. Das höhere Profil gewann in
jeder Paarung die Mehrheit. Im HQ-Gefecht verringert sich der Abstand
zu Leicht. Die alte Vergleichsreihe ließ eine HQ-Partie offen.

| Siege des höheren Profils je 100 | HQ alt | HQ neu | Graben alt | Graben neu |
| --- | ---: | ---: | ---: | ---: |
| Normal gegen Leicht | 88 | 79 | 100 | 100 |
| Schwer gegen Leicht | 93 | 74 | 100 | 100 |
| Schwer gegen Normal | 100 | 99 | 73 | 80 |

Wenn beide Rollen die neuen Regeln verwenden, gewinnt die feste
Spieleröffnung auf Stufe 4 in der Grabenherrschaft 80 von 80 Partien
gegen Leicht, 14 gegen Normal und eine gegen Schwer. Die entsprechende
alte Reihe ergab 80, sieben und vier Siege.

In allen vier Kombinationen aus alter und neuer Zielwahl beider Rollen
blieben die 48 Fälle der Übungsserien 10036–10039 und 11028–11031 lösbar.
Den Wettlauf 10036 gewinnt Blau mit 301 zu 293, Gold mit 300 zu 294.
In der reinen Simulationsvariante 11028 brauchte Gold für die Aufgabe
mit freien Trupps 296,5 statt 102 Sekunden. Allein der neue Gegner
erhöhte die Zeit auf 292,25 Sekunden. Allein die neue Stufe 4 blieb
bei 102 Sekunden.

Im Test der Spielerbefehle auf Stufe 4 bestätigte das Spiel 2.280 von
2.280 Aufträgen bei einzelnen Befehlen an jeden Trupp. Bei Eingriffen
alle 20 Sekunden waren es 1.078 von 1.107. In den übrigen Fällen war
kein Platz in der gewählten Zone frei. Kein bestätigter Auftrag wurde
von der KI überschrieben.

# Kompakte Bedienleisten · 15. Dezember 2026

Die linke Leiste ist jetzt 176 statt 216 Einheiten breit, die untere
130 statt 168 Einheiten hoch. Die Tabelle vergleicht die freie Kartenfläche
in logischen Bildpunkten bei ausgeklappter Liste und ohne Übungszeile.

| macOS-Ausgabe | Spielfeld vorher | Spielfeld jetzt | Flächengewinn | Sichtbare Zeilen vorher → jetzt |
| --- | ---: | ---: | ---: | ---: |
| Fenster 1024 × 640 | 1192 × 650 | 1232 × 688 | 9,4 % | 7 → 11 |
| Vollbild 3456 × 2168 | 1448 × 813 | 1488 × 851 | 7,6 % | 10 → 15 |

Im macOS-Export prüfte `--bedienung` die [35 Bilder](../Game/Workshop/Units.png),
die Klickflächen und den Wechsel mit F11. In beiden Größen bestand
`--abnahme` einschließlich Blättern, Gruppen und [Kaserne](screenshots/spiel/kaserne.png).
Alle 24 Gefechte endeten in beiden Größen mit denselben Ergebnissen.
Im kleinen Fenster bestanden außerdem alle 18 Übungsspiele.

Bei 2880 × 1800, Zoom 10 und anfangs 46 Trupps erreichte der M2 Pro
mit Metal und Forward+ in Beaumont-Hamel 77,2 Bilder/s und in Pozières
98,7 Bilder/s. Die Bildzeiten im 95. Perzentil lagen bei 13,56 und
10,95 ms. Pro Karte lief ein Durchgang mit 480 Bildern und aktiven Zügen.

# Getrennte Zielwahl nach 300.000 Trainingspartien · 15. Dezember 2026

**Beide Rollen bleiben klassisch.** Der [Computergegner](#computergegner-im-abschlusstest)
gewinnt mit der vorab gewählten Kombination 58,625 % der Partien statt
50 %. Er verfehlt die geforderten 60 % und verliert in einer Teilgruppe
sechs Prozentpunkte. Auf [Stufe 4](#freie-eigene-trupps-auf-stufe-4)
sinken die vermeidbaren Wechsel um 95,98 %. Der Leerlauf steigt jedoch
insgesamt und auf Blau auf beiden Karten. Gold verliert in Beaumont-Hamel
3,17 Prozentpunkte bei den Siegen. Kein Prüfmodell gehört zum
Standardexport.

## Training und Auswahl für #84

Der [vor dem Lauf festgelegte Plan](KI-Studie.md) teilt alle Phasen
gleichmäßig zwischen Gegner und freien eigenen Trupps auf. Je Rolle
liefen 5.000 Partien in den Vorversuchen, 25.000 Grundlagenpartien, je 50.000 zur
Spezialisierung und im Selbstspiel sowie 20.000 zur Feinabstimmung.
Die [Blockprüfung](../Training/exam.py) kontrollierte alle 9.406 Blöcke,
einschließlich der Übergänge zwischen Trainingsabschnitten, der
Gewichte, Optimierer, Rollen und Seitenpaare. Sieben Zeitüberschreitungen
im Gegnertraining führten zum Ausschluss von sieben vollständigen
Seitenpaaren. Sie sind in den 300.000 abgeschlossenen Trainingspartien
nicht enthalten.

| Messung | Gegner | Stufe 4 |
| --- | ---: | ---: |
| Trainingspartien | 150.000 | 150.000 |
| Davon Pozières / Grabenmodus / frühe Eröffnung | 74.916 / 74.950 / 75.004 | 74.904 / 74.942 / 75.000 |
| Klassische Gegenseite / Spiegel / Archiv / bisher bester Stand | 33.814 / 40.952 / 36.786 / 38.448 | 33.816 / 40.958 / 36.780 / 38.446 |
| Doppelt gewichtete Partien | 14.580 | 14.588 |
| Zusätzliche Trainingsübungen | 96 | 9.182 |
| Einzelentscheidungen im Training einschließlich Übungen | 78.621.017 | 347.385.930 |
| Validierung in vollständigen Partien | 22.656 | 5.856 |
| Zusätzliche Validierungsübungen | 744 | 744 |
| Blockzeit in Sekunden | 5.027,61 | 5.876,63 |
| Trainingspartien je Sekunde Blockzeit | 29,84 | 25,52 |

Auf dem M2 Pro mit 16 GiB unter macOS 27.2.1 dauerten Training und
reguläre Validierung offline 3 h 14 min 37 s. Während eines Teils
dieser Zeit lief die zusätzliche Gegenprobe parallel. Die Konfiguration
aus [#83](#durchsatz-des-ki-trainings) verwendete acht Arbeiter, 32
Partien je vollem Block und binäre Übergabe an PyTorch 2.6.0 auf der
CPU. Die getrennten Spitzenwerte betrugen 306,2 MiB beim Trainer und
124,7 MiB bei der Simulation. Die Serie belegte rund 1 GiB, die
Gegenprobe zusätzlich 35 MiB. Bei einem gesonderten Test mit 96
Partien unterbrach SIGINT den zweiten Block. Die Fortsetzung mit acht
statt einem Arbeiter verwarf den angefangenen Block. Entscheidungen,
Verläufe, Rückmeldungen, Gewichte und ONNX waren identisch mit dem
durchgehenden Lauf.

### Vergleich der Ansätze

Die [Validierungstabelle](KI-84-Validierung.csv) enthält die Ergebnisse
jedes Versuchs. Je Ansatz wurden 500 ganze Partien trainiert und 96
andere ausgewertet. Die Spalten für die drei Aufgaben zählen je acht
Validierungsversuche. Die vier Zusatzsignale und drei Übungsarten
wurden einzeln zum Netz mit 27 Eingaben und 16 Neuronen hinzugefügt.
Alle Ansätze verwendeten dieselben 250 Seitenpaare. Die Übungsansätze
enthalten jeweils 32 weitere Versuche. Die kleinen Stichproben erlauben
eine Vorauswahl. Kleine Unterschiede sind damit kaum belastbar.

| Ansatz | Gegner, Siege in % | Stufe 4, vermeidbar je 1.000 | Stufe 4, Leerlauf in % | Stufe 4, Ankünfte |
| --- | ---: | ---: | ---: | ---: |
| Schema 1 mit 16 Neuronen | 50,00 | 0,121 | 11,50 | 17,28 |
| Schema 2 mit 16 Neuronen | 53,13 | 0,040 | 11,46 | 17,34 |
| Schema 2 mit 64 und 32 Neuronen | 50,00 | 0,496 | 10,97 | 17,13 |
| Ankunft | 50,00 | 0,036 | 11,44 | 17,38 |
| Längerer Leerlauf | 47,92 | 0,036 | 11,45 | 17,39 |
| Vermeidbarer Wechsel | 51,04 | 0,015 | 11,42 | 17,40 |
| Erfolgloses Festhalten | 48,96 | 0,030 | 11,45 | 17,40 |
| Umweg | 50,00 | 0,015 | 11,43 | 17,43 |
| Wettlauf | 54,17 | 0,015 | 11,42 | 17,40 |
| Freie Trupps aus #58 | 46,88 | 0,015 | 11,42 | 17,40 |

Beim Gegner lagen das kleine Netz mit Verlauf und die Variante mit
Wettlauf nach Abzug der Teilgruppenverluste gleichauf. Der frühere
Versuch mit Verlauf gewann. Auf Stufe 4 gewann der Umweg. Die
Siegquote von Stufe 4 lag in allen zehn Vorversuchen bei 17,71 %.

Die [Rangfolge](KI-Studie.md#rangfolge-auf-der-validierung) erfasst
auch Fehlanreize. Im dritten Abschnitt der Spezialisierung wählte
Stufe 4 immer Abwarten, erreichte kein Ziel und gewann keine der 240
Validierungspartien. Im vierten Selbstspielabschnitt wechselte sie
3,04-mal je 1.000 freie Schritte gegenüber 0,77 klassisch. Beide
Stände schieden aus. Die zweite Feinabstimmung gewann mit 0,022
vermeidbaren Wechseln je 1.000 Schritte und 17,50 Ankünften pro Partie.
Beim Gegner gewann der dritte Selbstspielabschnitt mit 60,42 % Siegen
auf den 240 Validierungspartien.

Die [zusätzliche Validierung](KI-Studie.md#festgelegte-gegnerwahl-nach-der-gegenprobe)
legte für drei Gruppen die klassische Planung fest. In der Gegenprobe
erzielte diese Variante 31 Siege mehr als das reine Netz. Die
[Festlegung beider Kandidaten](KI-84-Pruefstand.json) enthält Kennungen,
Schemata und Prüfsummen vor dem Abschlusstest. Der Git-Stand dafür
ist `072155a`.

## Unabhängiger Abschlusstest für #84

Die 100 neuen Startwerte mit den Resten 18 und 19 zwischen 900018
und 900999 liefen jeweils auf beiden Karten, in beiden Modi, für
alle drei Profile und beide Seiten. Nur eine Seite wechselte die
Planung. Die jeweils andere Seite blieb für die ganze Vergleichsreihe
klassisch oder verwendete durchgehend Block 3.125 aus #30. Alle
28.800 Partien in zwölf Reihen wurden vollständig gespielt. Kein
Ersatzpaar rückte nach. Die Abschlussprüfung dauerte 19 min 43 s und
belegte mit den Einzelprotokollen 4,2 GiB. Bei der Wiederholung
der Auswertung blieben alle sechs CSV- und drei JSON-Dateien bytegleich.
Die 95-%-Intervalle beruhen auf 10.000 gepaarten Bootstrap-Stichproben
über Startwerte. Alle Partien beider Seiten mit demselben Startwert
bleiben in derselben Stichprobe.

Die Tabellen für [den kombinierten Gegner](KI-84-Gegner.csv),
[das reine Gegnernetz](KI-84-Gegnernetz.csv) und [Stufe 4](KI-84-Stufe4.csv)
zeigen alle Einzelgruppen. Die beiden Gegnerauswertungen teilen sich
die drei Kontrollreihen. `Bezug` bezeichnet den Vergleichsplaner.
Die Zeilen für den Kandidaten mit zwei Bezugsgrößen beruhen auf
denselben Partien. `S` und `U` zählen Siege und Unentschieden. `Eigen`
und `Gegen` bezeichnen die verbleibenden HQ-Lebenspunkte bzw. die
Siegpunkte. Daher fehlen sie bei Zusammenfassungen über beide Modi.
`SD` ist die Stichprobenstandardabweichung. `Delta`, `P025` und `P975`
geben Differenz und Intervallgrenzen an. Die Wechselraten beziehen
sich auf 1.000 freie Truppschritte. Abwarten und Festhalten sind
Prozentanteile aller Zielwahlen der untersuchten Seite.

### Computergegner im Abschlusstest

| Planung | Gegenseite | Siege | Unentschieden | Niederlagen | Sekunden ± SD |
| --- | --- | ---: | ---: | ---: | ---: |
| Klassisch | Klassisch | 1.200 | 0 | 1.200 | 333,20 ± 191,81 |
| #30 | Klassisch | 1.359 | 1 | 1.040 | 332,68 ± 189,96 |
| Reines Netz | Klassisch | 1.371 | 4 | 1.025 | 336,32 ± 197,10 |
| Kombiniert | Klassisch | 1.407 | 4 | 989 | 337,42 ± 197,14 |
| Klassisch | #30 | 1.040 | 1 | 1.359 | 332,68 ± 189,96 |
| Reines Netz | #30 | 1.218 | 0 | 1.182 | 309,72 ± 154,77 |
| Kombiniert | #30 | 1.190 | 1 | 1.209 | 310,96 ± 154,43 |

Gegen die klassische KI gewinnt die vorab gewählte Kombination **58,625 %**.
Der Zuwachs beträgt 8,625 Prozentpunkte mit einem 95-%-Intervall von
+7,375 bis +9,917. Gegenüber dem Einsatz des alten Netzes auf derselben
Seite sind es +2,000 Punkte (+0,667 bis +3,375). Das reine neue Netz
erreicht 57,125 % und verbessert die klassische Referenz um 7,125 Punkte
(+5,875 bis +8,375). Der Rückfall gewinnt hier 36 zusätzliche Partien
oder 1,500 Punkte (+0,916 bis +2,125).

Spielt die Gegenseite mit #30, verbessert die Kombination die klassische
Planung von 43,33 auf 49,58 % (+6,250 Punkte, +4,625 bis +7,875).
Das reine Netz erreicht in dieser Reihe 50,75 %. Der Rückfall kostet
hier 28 Siege oder 1,167 Punkte (−2,000 bis −0,292). Die Auswahl bleibt
für beide Vergleichsgegner unverändert.

| Pozières auf Blau, Siege je 100 gegen klassisch | Klassisch | #30 | Netz | Kombiniert |
| --- | ---: | ---: | ---: | ---: |
| HQ, Normal | 32 | 4 | 13 | 32 |
| Graben, Normal | 75 | 61 | 63 | 75 |
| Graben, Schwer | 94 | 88 | 89 | 94 |
| Graben, Leicht | 91 | 81 | 85 | 85 |

**Keine Freigabe.** Zur geforderten Siegquote von 60 % fehlen 33 Siege.
Die Kombination verliert in einer von 24 Teilgruppen mehr als fünf
Prozentpunkte, das reine Netz in drei. Der Rückgang auf Leicht beträgt
sechs Punkte (−15 bis +3). Das Intervall lässt die Richtung offen. Für
die vorab festgelegte Grenze zählt der beobachtete Wert. In der ersten
Validierungsreihe hatte diese Gruppe die Bedingung für den klassischen
Rückfall nicht erfüllt. Eine nachträgliche Änderung anhand der Testwerte
würde die Unabhängigkeit der Prüfung aufheben.

### Freie eigene Trupps auf Stufe 4

Alle Reihen verwenden dieselbe Spielereröffnung. Nur die Zielwahl
der freien eigenen Trupps ist ausgetauscht. Keine menschliche Eingabe
floss in das Training oder die Bewertung ein.

| Planung | Gegenseite | Siege | Unentschieden | Niederlagen | Sekunden ± SD |
| --- | --- | ---: | ---: | ---: | ---: |
| Klassisch | Klassisch | 457 | 0 | 1.943 | 302,71 ± 151,38 |
| #30 | Klassisch | 462 | 0 | 1.938 | 302,79 ± 138,06 |
| Stufe 4 aus #84 | Klassisch | 440 | 0 | 1.960 | 313,43 ± 150,56 |
| Klassisch | #30 | 481 | 0 | 1.919 | 304,27 ± 155,70 |
| Stufe 4 aus #84 | #30 | 472 | 1 | 1.927 | 307,67 ± 149,91 |

Gegen die klassische KI sinkt die Rate der vermeidbaren Wechsel von
0,527 auf 0,021 je 1.000 freie Truppschritte. Der Rückgang beträgt
**95,98 %** (95-%-Intervall 95,67 bis 96,29 %). Alle beobachteten
Zonenwechsel sinken von 0,809 auf 0,105. Auch die gesondert gezählten
Wechsel bei geänderter Lage gehen von 0,156 auf 0,011 zurück. Diese
Zählregel allein weist die Zweckmäßigkeit einer Entscheidung nicht
nach. Der Anteil erfolglosen Festhaltens sinkt von 4,80 auf 3,05 %
aller Entscheidungen. Der ausgewählte Stand wählt kein Abwarten.

| Gruppe | Vermeidbar je 1.000, klassisch → Modell | Leerlauf in %, klassisch → Modell | Ankünfte je Partie, klassisch → Modell | Siege, Änderung in Prozentpunkten |
| --- | ---: | ---: | ---: | ---: |
| Beaumont-Hamel, Blau | 0,513 → 0,015 | 11,73 → 12,71 | 16,19 → 17,09 | 0,00 |
| Beaumont-Hamel, Gold | 0,343 → 0,016 | 10,15 → 9,67 | 17,85 → 18,00 | −3,17 |
| Pozières, Blau | 0,967 → 0,050 | 9,71 → 10,94 | 16,99 → 17,56 | +0,33 |
| Pozières, Gold | 0,379 → 0,008 | 14,06 → 13,68 | 17,56 → 17,76 | 0,00 |
| Gesamt | 0,527 → 0,021 | 11,59 → 11,85 | 17,15 → 17,60 | −0,71 |

**Keine Freigabe.** Bei 0,452 zusätzlichen Ankünften pro Partie
(+0,400 bis +0,506) steigt der Leerlauf um 0,265 Prozentpunkte
(+0,102 bis +0,429). Auf Blau sind es in Beaumont-Hamel +0,984
(+0,638 bis +1,329), in Pozières +1,228 (+0,942 bis +1,517).
Die Siegquote sinkt insgesamt um 0,708 Punkte (−1,333 bis −0,125).
Auf Gold in Beaumont-Hamel geht sie von 25,50 auf 22,33 % zurück
(−5,50 bis −1,00 Punkte). Der beobachtete Verlust übersteigt
die zulässigen zwei Punkte.

Gegen dieselbe klassische Gegenseite liefert das Modell aus #84
gegenüber #30 pro 1.000 Schritten 0,014 weniger vermeidbare Wechsel
(−0,016 bis −0,011), aber 0,275 Punkte mehr Leerlauf (+0,111 bis
+0,447). Spielt #30 auf der Gegenseite, steigt der Leerlauf gegenüber
der klassischen eigenen Planung um 0,433 Punkte (+0,249 bis +0,615).
Die Siegquote ändert sich um −0,375 Punkte (−1,167 bis +0,417).

## Neue Übungen und Regression

Der [Übungsvergleich](KI-84-Uebungen.csv) umfasst 144 neue Versuche
und 144 Wiederholungen mit bekannten Varianten. Je Netz wurden beide
Versionen mit der klassischen Wahl und #30 verglichen. Jede Aufgabe
lief für vier Startwerte je Seite. Die Zeiten sind Mittelwerte der
jeweils gemeinsam gelösten Fälle. In Longueval gab es keinen Gegner,
in Serre spielte die klassische KI auf Normal.

| Version 2, 11028–11031 | Seite | Klassisch in s | Stufe 4 in s | Gegnernetz als Vergleich in s |
| --- | --- | ---: | ---: | ---: |
| Umweg | Blau | 10,125 | 10,125 | 10,125 |
| Umweg | Gold | 10,125 | 10,125 | 10,125 |
| Wettlauf | Blau | 17,00 | 17,00 | 17,00 |
| Wettlauf | Gold | 17,25 | 17,25 | 17,25 |
| Freie Trupps aus #58 | Blau | 101,19 | 102,06 | 99,81 |
| Freie Trupps aus #58 | Gold | 103,44 | 103,44 | 103,44 |

Die klassische Wahl und beide neuen Netze lösten in Version 2 alle
24 Aufgaben je Reihe. Der größte Anstieg der mittleren Dauer betrug
0,86 % bei den freien Trupps auf Blau. In Version 1 mit 10036–10039
lösten die klassische Planung und das Stufe-4-Netz alle 24 Fälle.
Beim Gegnernetz als Vergleich und bei #30 fehlte je eine Lösung im
Wettlauf auf beiden Seiten.

**Wettlauf 10036.** Klassisch wechselt Trupp 2 von B nach A bei
Schritt 52 auf Blau bzw. 56 auf Gold. Das Netz für Stufe 4 wählt
gleich B und bleibt dort. Es gewinnt wie klassisch mit 301 zu 293
bzw. 300 zu 294. #30 und das neue Gegnernetz wählen A und enden
jeweils bei 300 zu 300. Die neue Stufe 4 gewinnt den bekannten Fall
somit ohne den klassischen Wechsel. Ob sie in jeder Lage rechtzeitig
wechselt, bleibt offen. Die [Auswertung](../Training/exam.py) liest
die Aufträge aus den Protokollen in `v1-wettlauf` und hält sie in
`Race10036` fest. Keine dieser Varianten diente der Auswahl.

## Schutzfälle und Schwierigkeitsstufen

Die Ausgaben der 15 festen Reihen mit klassischer Planung und dem
Kandidaten aus #30 blieben bytegleich zum archivierten Vergleich.
`1916`, `--zielwahl`, `--uebungsheft` und `--spiele` bestanden. Die sechs
Schutzfälle aus #55, #56, #57, #61, #62 und #63 bestanden auch mit den
beiden neuen Netzen. Die Prüfungen meldeten weder eine unzulässige Wahl
noch einen übergangenen Auftrag oder einen Informationsvorteil. 192
zusätzlich wiederholte Validierungspartien mit dem zuletzt gebauten
Prüfprogramm ergaben dieselben Entscheidungen, Rückmeldungen, Verläufe
und komprimierten Protokolle wie die eingefrorene Simulation.

| Feste Reihe | Klassisch | #30 | Gegner #84 | Stufe 4 #84 |
| --- | ---: | ---: | ---: | ---: |
| Liga HQ, Siege Normal/Leicht, Schwer/Leicht, Schwer/Normal je 100 | 88, 93, 100 | 78, 89, 96 | 88, 88, 100 | 86, 94, 100 |
| Liga Graben in derselben Reihenfolge | 100, 100, 73 | 100, 100, 81 | 100, 100, 78 | 100, 100, 73 |
| Spiegel im Graben, Siege / Partien | 154 / 300 | 332 / 600 | 343 / 600 | 251 / 600 |
| Stufe 4, Siege gegen Leicht, Normal, Schwer je 80 | 80, 7, 4 | 80, 5, 1 | 80, 12, 1 | 80, 6, 4 |
| Eingriffe alle 20 s, bestätigt / versucht | 1.072 / 1.116 | 1.101 / 1.136 | 1.088 / 1.127 | 1.112 / 1.133 |
| Eingriffe alle 20 s, Siege | 54 | 50 | 48 | 45 |
| Eingriffe bei jedem Trupp, Siege | 52 | 49 | 48 | 49 |
| Wechsel, Eingaben / Schritte in 96 Läufen | 16.950 / 84.688 | 16.956 / 84.717 | 17.079 / 85.332 | 16.973 / 84.800 |

Bei Eingriffen an jedem Trupp wurden in allen Reihen 2.280 von 2.280
Aufträgen bestätigt. Die 720 Partien auf den Stufen 1 bis 3 verliefen
jeweils identisch. Der Spiegel zählt klassisch nur Blau, mit Modell
beide Seiten. Die Übertragung des Stufe-4-Netzes auf den Gegner und
des Gegnernetzes auf freie eigene Trupps dient nur der Gegenprobe. Die
Spielversion bindet beide Modelle an ihre jeweilige Rolle.

**Zeitgrenze der Liga.** Der gewählte Gegner entschied alle 600 Partien
innerhalb von 3.600 Schritten. Das jeweils höhere Profil gewann in jeder
Paarung die Mehrheit. Klassisch meldet `--liga 25` weiterhin den offenen
Fall 1931 in Beaumont-Hamel, HQ, Blau, Normal gegen Leicht. Der Gegner
aus #84 gewinnt dort nach 2.412 Schritten. Beim zusätzlichen Einsatz
des Stufe-4-Netzes als Computergegner blieben 1919 und 1931 offen.
Ein separater Lauf mit verlängerter Zeit entschied 1919 nach 3.932
Schritten für Blau und 1931 nach 3.713 für Gold, letzteres auch
klassisch. Die beiden ursprünglichen Ligafehler bleiben in der Wertung.

**Menschliche Versuche.** Für #41 und #58 sind jeweils keine menschlichen
Vergleichspaare dokumentiert. Die festen Abläufe prüfen den Vorrang
direkter Befehle. Eine Entlastung menschlicher Spieler ist damit
nicht belegt.

## Geräte, Modellwechsel und Auslieferung

Die beiden Prüfexporte verwenden die vorab festgehaltenen Manifeste
einschließlich der Gegnergruppen. CPU und Metal verglichen für jedes
Netz beide Ausgaben auf 32 Eingabezeilen. Die zulässige absolute
Abweichung betrug 0,00002. Die Tests schlossen Schema 1 mit 16 Neuronen
und Schema 2 mit 16 sowie mit 64 und 32 Neuronen ein.

| Ausgewählte Rolle | Größte Abweichung PyTorch zu ONNX auf CPU | Größte Abweichung CPU zu Metal |
| --- | ---: | ---: |
| Gegner | 7,15 × 10⁻⁷ | 9,54 × 10⁻⁷ |
| Stufe 4 | 2,38 × 10⁻⁷ | 7,15 × 10⁻⁷ |

Die [Sitzungsprüfungen](../InferenceChecks/Program.cs) bestätigten den
Rückfall bei nicht verfügbarer oder ausgefallener GPU auf die CPU und
bei ungültiger CPU-Antwort auf die klassische Planung. Beim Ausfall
einer Rolle blieb die andere aktiv. Ein Start mit ausgeschalteter KI
öffnete keine Modelle. Pause, F2, Halt, Wechsel der Übung, Deaktivierung
und Neustart während einer Berechnung verwarfen die veraltete Antwort.
Der gemeinsame Ausschalter trennte beide Rollen.

Godot 4.8 .NET exportierte vier universelle macOS-Pakete. Alle bestanden
`codesign --verify --deep --strict` und den automatisierten Spieltest mit
Forward+ und Metal auf dem M2 Pro. Die Bibliotheken beider Architekturen
enthielten jeweils genau die erwarteten Manifest- und Modellbytes. Der
Intel-Anteil wurde nur im Paket geprüft.

| Prüfexport | Modellbewertungen im ersten Spielschritt |
| --- | ---: |
| Standard ohne Modell | 0 |
| Nur Gegner | 3 |
| Nur Stufe 4 | 3 |
| Beide Rollen | 6 |

Die Simulation, der Lernlauf und die Spieltests liefen mit gesperrtem
Netzwerk. Beim Export durfte der Editor lokal mit dem .NET-Build
kommunizieren. Der Spieltest lief anschließend wieder ohne Netzwerk.
Die Release-Builds von `Checks`, `InferenceChecks` und dem Spiel liefen
ohne Warnungen. Alle 16 Python-Tests bestanden. Die [Aufrufe](KI-Studie.md#reproduktion-auf-macos)
trennen die lokale Prüfung von der Auslieferung.

# Rollenziele und zusätzliche Trainingslagen

**Das große Netz für eigene Trupps ist der aussichtsreichste Kandidat.**
Es verbessert die Siegquote gegenüber seinem gleich großen Vorgänger
unter beiden Regelwerken. Die Leerlaufgrenze auf Gold bleibt verletzt.
Das kleine Netz für eigene Trupps verschlechtert sich deutlich. Die
Gegnernetze erreichen das Ziel von 60 % Siegen gegen die klassische KI
weiterhin nicht. Daher bleibt die klassische Planung aktiv.

## Umfang und Kontrolle

Am 25. und 26. Dezember 2026 liefen auf dem M2 Pro vier Trainingsreihen
mit Stand `8ed05a1`. Der [Versuchsaufbau](KI-Training.md#rollenspezifische-lernziele-und-gemischte-szenarien)
erklärt die getrennten Lernziele, die vier Varianten und die Paarung.
Alle 40.000 Partien endeten regulär. Die Prüfung aller 1.252 Blöcke
bestätigte die vorgesehenen Startwerte, Seiten und Rückmeldungen.

| Rolle | Parameter | Modellkennung gekürzt | Lernentscheidungen | Mit Beschussdruck | Von Pionieren | Davon Pionier aktiv |
| --- | ---: | --- | ---: | ---: | ---: | ---: |
| Gegner | 818 | `044e1d2a64` | 820.358 | 2.403 | 29.649 | 5.307 |
| Gegner | 5.282 | `b49fc979c9` | 798.414 | 1.352 | 26.280 | 5.456 |
| Stufe 4 | 818 | `b064df8565` | 20.327.515 | 50.978 | 793.674 | 227.129 |
| Stufe 4 | 5.282 | `cd2e3084e4` | 19.572.703 | 46.909 | 784.531 | 432.086 |

Die drei letzten Spalten zählen nur die 5.000 Partien mit Zusatzregeln
je Modell. Bei jedem Netz änderten sich die Eingangsgewichte aller 21
zuletzt ergänzten Merkmale. Die Blöcke 2, 83, 166 und 250 ergaben beim
Nachspielen dieselben Entscheidungen, Rückmeldungen und binären Beispiele.
In diesen 512 Partien mit 576.866 Entscheidungen kamen bei allen vier
Netzen alle 21 Merkmale vor. Das belegt die Abdeckung der Trainingslagen.
Die Spielstärke muss sich gesondert im Vergleich zeigen.

In 672 wiederholten Standardpartien des vorherigen Vergleichs blieben
Verläufe, Rückmeldungen, Entscheidungen und komprimierte Protokolle
identisch. Die Spielkernprüfungen mit Partien, die Zielwahl und alle
22 Python-Tests bestanden. Bei allen vier neuen Netzen betrug die
maximale absolute Abweichung zwischen ONNX auf der CPU und Metal
weniger als 0,000002.

## Vergleich der vier Endstände mit ihren Vorgängern

Die 21.120 Vergleichspartien verteilen sich auf 22 Reihen zu je 960
Partien. Jede Reihe nutzt dieselben 40 neuen Startwerte. Die Vorgänger
aus dem [ersten Größenvergleich](#zielwahl-mit-48-eingaben-und-40000-trainingspartien)
spielten erneut auf diesen Startwerten. Alle Angaben in der Tabelle
zählen Siege gegen die klassische Gegenseite. Die eigene Seite auf
Stufe 4 verwendet eine feste Spieleröffnung. Die Quoten beider Rollen
sind daher getrennt zu lesen.

| Rolle und Regeln | Klassisch | Klein vorher | Klein neu | Groß vorher | Groß neu |
| --- | ---: | ---: | ---: | ---: | ---: |
| Gegner, Standard | 479 | 468 | 466 | 482 | 480 |
| Gegner, Zusatzvarianten | 480 | 477 | 465 | 477 | 482 |
| Stufe 4, Standard | 223 | 217 | 102 | 214 | 240 |
| Stufe 4, Zusatzvarianten | 219 | 206 | 98 | 192 | 222 |

**Computergegner.** Im direkten Duell der neuen Netze gewann das
große unter Standardregeln 497 Partien, das kleine 461. Zwei endeten
unentschieden. Die Differenz betrug +3,75 Prozentpunkte mit einem
gepaarten 95-%-Intervall von +1,25 bis +6,46. Mit Zusatzregeln lautete
die Bilanz 485 zu 475 (+1,04 Punkte, Intervall −2,08 bis +3,96).
Gegen die klassische KI lag das große Netz in beiden Durchgängen
innerhalb von 0,21 Prozentpunkten der klassischen Referenz.

**Stufe 4, großes Netz.** Gegenüber dem Vorgänger stieg die Siegquote
unter Standardregeln um 2,71 Prozentpunkte (Intervall +0,94 bis +4,38),
mit Zusatzregeln um 3,13 (+1,46 bis +4,79). In Pozières auf Blau im
Grabenmodus gegen Schwer gewann das neue Netz 34 von 40 Standardpartien,
der Vorgänger 11 und die klassische KI 19. Diese einzelne Teilgruppe
erklärt 23 der 26 zusätzlichen Siege gegenüber dem Vorgänger.

| Stufe 4 | Leerlauf | Ankünfte je Partie | Vermeidbare Wechsel je 1.000 freie Truppschritte |
| --- | ---: | ---: | ---: |
| Standard, klassisch | 12,90 % | 15,55 | 0,1025 |
| Standard, groß vorher | 11,72 % | 15,54 | 0,0033 |
| Standard, groß neu | 11,88 % | 15,91 | 0,0349 |
| Standard, klein neu | 10,19 % | 15,91 | 2,2337 |
| Zusatzvarianten, klassisch | 12,25 % | 15,12 | 0,1334 |
| Zusatzvarianten, groß vorher | 11,08 % | 15,11 | 0,0084 |
| Zusatzvarianten, groß neu | 10,68 % | 15,28 | 0,0465 |
| Zusatzvarianten, klein neu | 10,29 % | 15,50 | 2,1843 |

Gegenüber der klassischen Planung vermied das große Netz 66,0 % bzw.
65,2 % der vermeidbaren Wechsel je 1.000 freie Truppschritte. Sein
Vorgänger wechselte noch seltener. Auf Gold nahm der Leerlauf unter
Standardregeln gegenüber klassisch in Beaumont-Hamel um 0,84 und in
Pozières um 0,35 Prozentpunkte zu. In Beaumont-Hamel auf Gold waren
es mit Zusatzregeln +1,24 Punkte. Die [Freigabekriterien](KI-Studie.md#zählweise-und-freigabe)
verlangen auf jeder Karte für jede Seite höchstens so viel Leerlauf
wie bei klassischer Planung.

## Späte Zielwechsel beim kleinen Netz auf Stufe 4

Nach dem auffälligen Endergebnis folgte eine separate Diagnose an
zehn weiteren Validierungsstarts von 892016 bis 892097. In den
2.160 Partien unter Standardregeln wurden sieben gespeicherte Stände,
der kleine Vorgänger und die klassische Planung jeweils in den
gleichen 240 Lagen geprüft. Der Hauptvergleich verwendet weiterhin
den Stand nach genau 10.000 Partien.

| Trainingspartien | Siege aus 240 | Vermeidbare Wechsel je 1.000 freie Truppschritte |
| --- | ---: | ---: |
| 1.600 | 41 | 0,083 |
| 3.200 | 46 | 0,025 |
| 4.800 | 49 | 0,013 |
| 6.400 | 47 | 0,302 |
| 8.000 | 8 | 6,135 |
| 9.600 | 26 | 3,325 |
| 10.000 | 28 | 2,095 |
| Kleiner Vorgänger | 53 | 0,037 |
| Klassisch | 60 | 0,100 |

Der Einbruch zwischen 6.400 und 8.000 Partien fällt mit stark
zunehmenden Wechseln zusammen. Für weitere Läufe empfiehlt sich,
Zwischenstände regelmäßig anhand eigener Validierungslagen zu prüfen
und neben der Siegquote die Wechselrate je Seite zu beobachten.
Je Rolle und Größe gab es hier nur einen Trainingsstart. Die Intervalle
erfassen die Streuung der geprüften Lagen bei festen Gewichten. Wie
viel die Lernziele und wie viel die neuen Szenarien jeweils beitragen,
bleibt wegen der gemeinsamen Änderung offen.

# Zielwahl mit 48 Eingaben und 40.000 Trainingspartien

**Die klassische Planung bleibt aktiv.** Das größere Gegnernetz gewinnt
das direkte Duell gegen das kleine. Gegen die klassische KI erreicht es
fast genau deren Ergebnis. Auf Stufe 4 gewinnt das kleine Netz häufiger
als das große, das große wechselt seltener unnötig das Ziel. Keine der
vier Varianten erfüllt alle [Kriterien der jeweiligen Rolle](KI-Studie.md#zählweise-und-freigabe).

## Training und Abdeckung

Am 25. Dezember 2026 liefen auf dem M2 Pro vier unabhängige
[Trainingsreihen](KI-Training.md#vergleich-mit-10000-partien-je-rolle-und-netzgröße)
mit dem Spielkern aus `b589f63`. Beide Größen erhielten je Rolle die
gleichen 5.000 Seitenpaare. Je 5.000 Partien gingen gegen die klassische
Planung und 5.000 gegen eine Kopie des eigenen Netzes. Alle 1.252
Blöcke bestanden die Paarungsprüfung. Keine Partie musste ersetzt werden.

| Rolle | Parameter | Modellkennung gekürzt | Partien | Lernentscheidungen | Blockzeit in s |
| --- | ---: | --- | ---: | ---: | ---: |
| Gegner | 818 | `c8e7daba6e` | 10.000 | 819.539 | 245,7 |
| Gegner | 5.282 | `e72607001c` | 10.000 | 812.194 | 253,7 |
| Stufe 4 | 818 | `0f8ed0702d` | 10.000 | 21.361.583 | 359,1 |
| Stufe 4 | 5.282 | `569cdd34be` | 10.000 | 21.069.731 | 397,3 |

Die Blockzeiten enthalten Simulation, Lernen und Sichern mit acht
parallelen Partien. Während eines Teils der Läufe liefen weitere
Prüfungen. Auch die Zahl der Entscheidungen hängt vom Spielverlauf ab.

Beim Nachspielen der Blöcke 2, 83, 166 und 250 aller vier Modelle
stimmten Ergebnisse, Entscheidungen und binäre Lernbeispiele überein.
Die 512 Partien umfassten 579.177 Entscheidungen mit 1.780.804 Optionen.
Alle 21 [neuen Eingaben](KI-Training.md#eingabeschema-3) lagen zwischen
0 und 1. Bei den Gegnern änderten sich die Eingangsgewichte von 20,
auf Stufe 4 von 18 dieser Merkmale. Die Standardpartien verwenden
keinen Beschussdruck durch optionale MG-Feuersektoren. Die feste
[Spielereröffnung](../Checks/League.cs) auf Stufe 4 bildet außerdem keine
Pioniere aus. Die Gewichte für diese drei Eingaben blieben dort über
alle 313 Lernschritte auf ihren Startwerten.

## Vergleich auf 40 getrennten Startwerten

Jede Zeile umfasst dieselben 960 Lagen der jeweiligen Rolle gegen die
klassische Gegenseite. Die Spieleröffnung von Stufe 4 unterscheidet
sich vom Spiel zweier Computergegner. Die Siegquoten sind daher
innerhalb einer Rolle zu vergleichen. Bei den Gegnern endeten je zwei
Partien unentschieden, auf Stufe 4 keine.

| Rolle | Zielwahl | Siege | Siegquote | Leerlauf | Ankünfte je Partie | Vermeidbare Wechsel je 1.000 freie Truppschritte |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Gegner | Klassisch | 479 | 49,90 % | 2,15 % | 2,83 | 0,6829 |
| Gegner | Archiv #84 | 429 | 44,69 % | 2,08 % | 2,85 | 0,2748 |
| Gegner | Klein | 467 | 48,65 % | 2,00 % | 2,86 | 0,0548 |
| Gegner | Groß | 478 | 49,79 % | 2,15 % | 2,83 | 0,6620 |
| Stufe 4 | Klassisch | 225 | 23,44 % | 13,17 % | 15,53 | 0,1002 |
| Stufe 4 | Archiv #84 | 237 | 24,69 % | 12,01 % | 15,74 | 0,0029 |
| Stufe 4 | Klein | 229 | 23,85 % | 12,26 % | 15,62 | 0,0328 |
| Stufe 4 | Groß | 214 | 22,29 % | 11,67 % | 15,48 | 0,0035 |

Der [Größenvergleich](../Training/targets.py) umfasst 6.720 Partien
einschließlich des direkten Duells. Die Gegenprobe mit den archivierten
Modellen aus #84 umfasste weitere 2.880. Sie verwendete die gleichen
Startwerte und die aktuellen Spielregeln. Das Gegnernetz aus #84
spielte einmal mit den [drei festgelegten Ausnahmen](KI-Studie.md#festgelegte-gegnerwahl-nach-der-gegenprobe)
wie in der Tabelle und einmal ohne Ausnahmen (439 Siege). Die
Auswertung prüfte jede der 960 Partien mit Ausnahmen gegen den jeweils
zuständigen Einzellauf. Keine der 9.600 Partien überschritt die Zeitgrenze.

**Computergegner.** Im direkten Duell gewann das große Netz 491-mal,
das kleine 467-mal. Zwei Partien endeten unentschieden. Die Differenz
der Siegquoten betrug +2,50 Prozentpunkte mit einem 95-%-Intervall von
+0,63 bis +4,38. Gegen die klassische Planung lagen die Netze
1,15 Prozentpunkte auseinander (+0,21 bis +2,08 zugunsten des großen).
Das große Netz wich in nur 24 von 74.542 Entscheidungen von der
klassischen Wahl ab. 946 Verläufe waren identisch, nur eine Partie
wechselte von Sieg zu Niederlage. Beide Netze verfehlten die geforderten
60 % Siege. Das kleine verlor in vier der 24 Teilgruppen mehr als fünf
Prozentpunkte gegenüber der klassischen Planung.

**Stufe 4.** Gegenüber dem kleinen Netz verlor das große 1,56
Prozentpunkte Siegquote (−2,92 bis −0,10). Der Leerlauf sank um 0,59
Prozentpunkte (−0,88 bis −0,31) und je Partie erreichten 0,14 Trupps
weniger ihr Ziel (−0,23 bis −0,05). Gegenüber klassisch lag die Rate
vermeidbarer Wechsel beim kleinen Netz um 67,3 %, beim großen um 96,5 %
niedriger. Auf Gold nahm der Leerlauf gegenüber klassisch in
Beaumont-Hamel um 2,80 bzw. 1,01 Prozentpunkte zu, in Pozières um
1,95 bzw. 0,72. Im Grabenmodus von Pozières gegen Schwer auf Blau
gewannen beide Netze nur 14 von 40 Partien, klassisch 28. Diese
Teilgruppe ist ein Ansatzpunkt für eine gezielte Nachprüfung.

**Rechenaufwand.** Die C#-Simulation benötigte gegen die klassische
Gegenseite im Mittel 3,04 bzw. 16,30 µs je Zielwahl des kleinen und
großen Gegnernetzes. Bei Stufe 4 waren es 1,85 bzw. 12,18 µs. Das
betrifft die Auswertung der Optionen im Simulator. Die Spielzeit und
die Bildrate lassen sich daraus allein nicht ableiten.

Die Intervalle beruhen auf 10.000 gepaarten Ziehungen ganzer Startwerte.
Je Rolle und Größe gab es nur einen Trainingslauf. Andere Trainingsstarts
können zu anderen Ergebnissen führen. Auch der Einfluss der 21 neuen
Eingaben allein bleibt offen. Gegenüber #84 unterscheiden sich
Trainingsumfang, Lernziel und Auswahl des Endstands. Die für die
Abschlussprüfung reservierten Partien wurden nicht verwendet.

## Kompatibilität und Export

1.152 gespeicherte Vergleichspartien mit klassischer Planung und den
Modellen aus #84 ergaben dieselben Entscheidungen, Rückmeldungen,
Verläufe und komprimierten Protokolle wie vor der Erweiterung.
Alle vier neuen ONNX-Dateien bestanden die Rollen- und Geräteprüfungen.
Die größte absolute Abweichung lag beim Vergleich von PyTorch und ONNX
unter 0,000001 und zwischen CPU und Metal unter 0,000002. Die Dateien
umfassen 4.721 bzw. 22.828 Bytes. Alle 19 Python-Tests, der Spielkern
mit Partien, Spielstände, Netzwerk und Zielwahl bestanden. Der signierte
arm64-Export ohne eingebettetes Modell bestand den Paket-, Gefechts-
und Zugbuchtest ohne Fenster.

# Wegsuche in Trainingspartien

**Acht parallele Partien bleiben auf dem M2 Pro eine gute Wahl.**
Am 25. Dezember 2026 erreichte die neue Wegsuche damit 49,29 statt
37,93 Partien/s in der Simulation. Zehn parallele Partien brachten
weitere 0,9 %. Der Rechner hatte acht Leistungs- und vier Effizienzkerne
sowie 16 GiB RAM und lief unter macOS 27.3.

## Parallelität und Simulation

Für den direkten Vergleich spielten beide Fassungen dieselben Aufträge
mit denselben Eingangsgewichten nach. Nach vier Aufwärmblöcken folgten
die Blöcke 7 bis 26 der ersten Trainingsreihe. Die Reihenfolge der fünf
Varianten wechselte pro Block. Gemessen wurde die Zeit in C# für je
640 Partien einschließlich der Ausgabe der Lernbeispiele (`PlaySeconds`).

| Fassung | Maximal parallele Partien | Sekunden | Partien/s |
| --- | ---: | ---: | ---: |
| `172cc70` | 8 | 16,87 | 37,93 |
| Neue Wegsuche | 8 | 12,98 | 49,29 |
| Neue Wegsuche | 10 | 12,87 | 49,75 |
| Neue Wegsuche | 12 | 12,90 | 49,61 |
| Neue Wegsuche | 16 | 13,19 | 48,53 |

Bei acht Arbeitern war jeder der 20 Blöcke mit der neuen Wegsuche
schneller. Zusammen brauchten sie 23 % weniger Zeit.

In kürzeren Trainingsläufen mit je 384 Partien einschließlich Lernen
und Sichern stieg der Durchsatz von 10,70 Partien/s mit einem Arbeiter
auf 23,58 mit vier und 27,36 mit sechs. Die beiden Läufe mit acht
Arbeitern erreichten 27,11 und 30,11 Partien/s, die mit zehn 30,31 und
30,51. Die Streuung ist bereits größer als der kleine Vorsprung von
zehn Arbeitern im direkten Vergleich.

## Vergleich mit den trainierten Modellen aus #84

Eine zweite Messung nutzte die eingefrorenen Modelle aus der
[Studie](KI-Studie.md) und die aktuellen Spielregeln. Je Rolle liefen
zwei Aufwärmblöcke und neun Messblöcke zu je 32 Partien. Die drei
Varianten wechselten die Reihenfolge pro Block. Die Werte sind Partien/s
einschließlich der JSON-Protokolle, ohne Lernschritt.

| Rolle | `172cc70`, 8 Arbeiter | Neue Wegsuche, 8 Arbeiter | Neue Wegsuche, 10 Arbeiter |
| --- | ---: | ---: | ---: |
| Gegner mit den drei klassischen Ausnahmen | 32,60 | 49,38 | 50,19 |
| Freie eigene Trupps auf Stufe 4 | 33,52 | 38,99 | 39,52 |
| Beide Rollen zusammen | 33,05 | 43,57 | 44,22 |

Die 576 Partien der beiden Modelle und 576 weitere Partien mit
klassischer Zielwahl verwendeten die zwölf Validierungsstartwerte
von 860016 bis 860117. Ergebnisse, Verläufe, Rückmeldungen und
Entscheidungsprotokolle entsprachen in jedem Fall der gespeicherten
Partie vor der Änderung. Die Modellgewichte blieben unverändert.

## Training mit acht parallelen Partien

Über je zwei längere Läufe pro Fassung stieg der Durchsatz von
**22,66 auf 34,40 Partien/s**. Gemessen wurde die Blockzeit einschließlich
Lernen und Sichern in der Reihenfolge alt, neu, neu, alt. Python-Start
und abschließender ONNX-Export liegen außerhalb dieser Zeit. Die
Laufzeiten schwanken mit der Systemlast und der Anlaufzeit von C#.

| Fassung | Partien | Blockzeit in s | Partien/s | Median je Partie in ms | P95 in ms | Wegsuche je Partie in ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `172cc70`, erster Lauf | 1.152 | 51,02 | 22,58 | 240,6 | 669,7 | 173,5 |
| Neue Wegsuche, erster Lauf | 1.152 | 33,78 | 34,10 | 155,4 | 472,3 | 93,9 |
| Neue Wegsuche, zweiter Lauf | 1.152 | 33,20 | 34,69 | 164,6 | 432,5 | 95,4 |
| `172cc70`, zweiter Lauf | 1.152 | 50,64 | 22,75 | 243,2 | 695,1 | 174,1 |

Alle vier Läufe verwendeten dieselben 1.152 Partien mit insgesamt
6.466.934 Wegsuchen. Die Suche nach Sammelplätzen und Feuerstellungen
verwendet bei festen Schrittpreisen zwei bereits sortierte Warteschlangen.
Ziele, Hindernisse und belegte Ecken werden je Suche auf dem Raster
markiert. Bei der Prüfung auf Feindfeuer und Einschläge entfallen
kurzlebige Funktionen pro Feld. Die mittlere Speicheranforderung pro
Partie sank von 79,4 auf 71,9 MiB. Das ist die Summe der Zuteilungen
über die Partie.

Die 1.349.452 protokollierten Entscheidungen pro Lauf, die Verläufe,
Ergebnisse und binären Lernbeispiele stimmten in allen vier Reihen
überein. Das galt auch für die Gewichte nach jedem der 36 Blöcke und
für die ONNX-Datei. Keine Partie überschritt das Zeitlimit.

Für die Wiederholung die [Trainingsumgebung](KI-Training.md#einrichtung-auf-macos)
und pro Lauf ein neues Verzeichnis verwenden. Die Zeiten gelten für
Schema 1 mit beiden Rollen, Seiten, Eröffnungen und Siegarten auf
Beaumont-Hamel und Pozières.

```sh
python Training/run.py train build/wege-1152 --games 1152 --block 32 --workers 8 \
  --seed 20000 --last-seed 99999 --profiles Leicht Normal Schwer --device cpu
```

## Spiel und Export

`./pruefen.sh`, die 17 Python-Tests und der lokale Netzwerkvergleich
bestanden. Das Protokoll von `--serre-reaktion` mit dem Gegnermodell
stimmte mit dem alten Stand überein. Im signierten arm64-Export liefen
Gefechts- und Zugbuchtest fehlerfrei. Beim ersten Pakettest meldete die
Godot-Brücke einmal `Handle is not initialized`. Alle 41 Fälle liefen
bis zum Ende. Zwei Wiederholungen mit derselben App blieben ohne
Meldung. Die Ursache ist offen.

# Durchsatz des KI-Trainings

**Für #84 empfehlen sich acht parallele Simulationen auf der CPU und
32 Partien pro Block.** Der C#-Prozess läuft durch, beginnt mit den
HQ-Partien und übergibt die Lernbeispiele binär. In 3.072 Partien erreichte der Trainer damit
**31,51 Partien/s**. Über den gesamten Aufruf einschließlich Start und
Export waren es 31,03 Partien/s, also 11,03 mehr als die obere Marke
des Richtwerts von 10 bis 20. Der Wert gilt für das bisherige Netz.

## Vergleich für #83 am 15. Dezember 2026

Der Vergleich lief unter Netzsperre auf einem Apple M2 Pro mit zwölf
CPU-Kernen und 16 GiB RAM unter macOS 27.2.1. Beide Release-Builds
verwendeten .NET SDK 10.0.405, Python 3.12.16 und PyTorch 2.6.0 auf
der CPU. [Aufrufe und Messgrößen](KI-Training.md#durchsatz-auf-dem-m2-pro)
sind für den Ausgangsstand `bc6aeb8` und die Änderungen aus #83 angegeben.
Das Modell und die Spielregeln bleiben unverändert.

### Dieselben 96 Partien mit Lernen

Jede Zeile umfasst drei Blöcke zu 32 Partien ab Startwert 20000,
Zufallsstart 426. Jede Kombination aus Karte, Modus, Rolle, Profil,
Seite und Eröffnung kommt genau einmal vor. Der Ausgangsstand behielt
die komprimierten Protokolle zum Vergleich. Der neue Stand verwendete
temporäre Binärdateien und begann mit den HQ-Partien.

| Stand | Parallel | Blockzeit gesamt in s | Partien/s | Mittel in ms | Median in ms | P95 in ms | Ganzer Aufruf in s |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Vorher | 1 | 31,82 | 3,02 | 296,5 | 204,3 | 843,5 | 33,10 |
| Vorher | 4 | 20,35 | 4,72 | 597,2 | 410,9 | 1.708,8 | 21,56 |
| Vorher | 8 | 17,71 | 5,42 | 938,2 | 673,5 | 2.339,3 | 18,98 |
| Vorher | 12 | 15,89 | 6,04 | 1.341,9 | 1.030,5 | 3.146,8 | 17,24 |
| Nachher | 1 | 14,90 | 6,44 | 152,0 | 88,5 | 369,7 | 16,12 |
| Nachher | 4 | 7,86 | 12,21 | 310,6 | 144,2 | 1.287,9 | 9,07 |
| Nachher | 8 | 7,12 | 13,48 | 545,3 | 314,2 | 1.738,9 | 8,33 |
| Nachher | 12 | 6,83 | 14,05 | 771,4 | 410,8 | 3.456,5 | 8,07 |

Die Rate bezieht sich auf die verstrichene Blockzeit einschließlich
Übergabe, Lernschritt und Sicherung. Die letzte Spalte misst mit
`/usr/bin/time -lp` auch Python-Start, Einrichtung, Bericht und ONNX-Export.
Mittel, Median und 95. Perzentil beziehen sich auf die einzelnen C#-Partien.
Bei zwölf Arbeitern stieg das P95 im Kurzlauf. Der erste Block
beanspruchte dort 4,68 der 6,66 Sekunden Simulationszeit.

Im separaten Einzelversuch mit Messzählern vor der Optimierung kosteten
893.140 Wegsuchen 17,64 von 29,09 Sekunden der summierten Partiedauer.
Nachher waren es 757.652 Suchen und 9,50 von 14,59 Sekunden. Der Kern
berechnet Nachbarindizes und Diagonalecken beim Kartenaufbau. Jede Suche
füllt die Belegung neu und verwendet den Speicher ihrer Arbeitswarteschlange
wieder. Die Zielplanung merkt sich höchstens 512 Wege pro Seite, solange
Karte, sichtbare feste Hindernisse und Grabendurchbrüche übereinstimmen.
Start, Ziel, Reichweite und Hausausgang gehören zum Schlüssel.
Die Verlaufskontrolle liest direkt die eigenen Einheiten und Punktestände.
Die Zahl der vollständigen Seitenansichten sank von 434.789 auf 304.747,
der insgesamt angeforderte verwaltete Speicher pro Partie von 123,4 auf
64,2 MiB.

### Prozess, Startreihenfolge und Übergabe

| Acht Arbeiter, 96 Partien | Startzeit C# in s | Spielen in s | Einlesen in s | Partien/s |
| --- | ---: | ---: | ---: | ---: |
| Neustart je Block, Planreihenfolge, binär | 0,166 | 9,759 | 0,039 | 9,39 |
| Neustart je Block, HQ zuerst, binär | 0,167 | 10,166 | 0,039 | 9,02 |
| Durchgehend, Planreihenfolge, binär | 0,053 | 6,842 | 0,038 | 13,44 |
| Durchgehend, HQ zuerst, binär | 0,051 | 6,828 | 0,037 | 13,48 |
| Durchgehend, HQ zuerst, JSON mit Gzip | 0,054 | 6,398 | 3,151 | 9,79 |

Die Startzeit reicht bis zur ersten Antwort des Prozesses. Die
Laufzeitoptimierung von C# während der Partien fällt in die Spielzeit.
Die Startreihenfolge allein zeigte in diesen Einzelläufen keinen
belastbaren Vorteil. Die Binärübergabe sparte vor allem beim Aufbau der
Lerngruppen Zeit. Dafür stieg die temporäre Plattenspitze von 8,67 auf
35,20 MiB. Beide Läufe entfernten die Dateien nach dem Lernschritt.
Mit aufbewahrten JSON-Protokollen erreichte die neue Fassung 9,73 Partien/s.

Der [Abgleich](../Training/throughput.py) ergab in allen Kurzläufen
identische 196.105 Entscheidungen, 173.968 Lernbeispiele, Verlaufshashes,
Endstände und Gewichte in jeder Generation. Die SHA-256 der JSON-Protokolle
stimmten mit dem neuen Diagnoselauf überein. Dessen Entscheidungshashes
stimmten mit allen binären Läufen überein. Die SHA-256 der exportierten
ONNX-Datei war jeweils
`40a49f98cf179196db5e2c09c774c879092c265d31d72201443268f5700bb1ab`.

### Bestätigung mit je 3.072 Trainingspartien

| Parallel | Blockzeit gesamt in s | Partien/s | Mittel in ms | Median in ms | P95 in ms | Ganzer Aufruf in s |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 8 | 97,50 | 31,51 | 209,5 | 120,6 | 576,0 | 99,00 |
| 12 | 96,85 | 31,72 | 282,1 | 158,7 | 740,5 | 98,45 |

Zwölf Arbeiter erzielten im Einzelvergleich den höchsten Durchsatz.
Für die zusätzlichen 0,7 % stieg die mittlere Partiedauer um 35 %.
Bei acht Arbeitern dauerte eine HQ-Partie im Mittel 341,9 ms, eine
Grabenpartie 77,1 ms. Die ersten 3.072 Partien des ursprünglichen
Langlaufs aus #30 mit vier Arbeitern hatten 828,61 s Blockzeit benötigt.

Beide Läufe spielten jede der 96 Kombinationen 32-mal. Sie ergaben
je 5.582.719 Entscheidungen und 4.635.329 Lernbeispiele. Alle
Entscheidungshashes stimmten zwischen den Läufen überein. Sämtliche
Verlaufshashes, Endstände, Eingangsversionen und 96 Gewichtedateien
stimmten auch mit den gespeicherten Blöcken aus #30 überein.
Es gab kein Ersatzpaar. Die Modell-ID von Block 96 lautet
`99d146e4b134ed5e65cd98ea7e33c00132f03ddd96d6bd0b83256bcf15b730a0`.

Mit acht Arbeitern benötigte der Prozessstart 0,053 s, das parallele
Spielen 91,64 s, die Koordination samt Datenaustausch 1,39 s, das
Einlesen 1,05 s, der Lernschritt 2,96 s und die Sicherung 0,125 s.
Außerhalb der Blockzeit benötigte der Bericht 0,062 s, der Export 0,139 s.
Die einzelnen Partien summierten sich auf 643,68 s. Davon entfielen
619,01 s auf die Simulation, 6,80 s auf die Modellabfragen, 12,28 s
auf die Protokolle und 5,59 s auf die Verlaufskontrolle.
Der größte verbleibende Aufwand liegt mit 461,66 s bei der Wegsuche.
Die Seitenansichten beanspruchten 27,22 s und die gemeinsame Sichtprüfung
im Gefecht 6,53 s. Diese drei Zeiten sind in der Simulation enthalten.

| Parallel | Spitze C# in MiB | Spitze Python während der Blöcke in MiB | Python einschließlich Export in MiB | Plattenspitze in MiB | Verbleibend in MiB |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 8 | 115,39 | 253,05 | 293,25 | 36,64 | 8,83 |
| 12 | 119,33 | 252,61 | 293,02 | 36,64 | 8,83 |

Die Speicherwerte sind getrennte Prozesshöchststände. Vor dem Export
endet der C#-Prozess. Die temporären Binärdateien summierten sich über
96 Blöcke auf 2.283,16 MiB je Lauf und entfielen jeweils nach dem Lernen.

Ein weiterer 96er-Lauf begann mit einem Arbeiter. Nach `SIGINT` im
zweiten Block verwarf der Neustart mit acht Arbeitern nur `.partial`
und setzte nach Block 1 fort. Die 48 vollständigen Seitenpaare,
Entscheidungen, Verläufe, Gewichte und der Export stimmten mit dem
ununterbrochenen Lauf überein. Alle zehn Python-Tests bestanden,
darunter die Trennung der Datenmengen, Zeitgrenzen mit Ersatzpaaren,
Übungsläufe und der Vergleich beider Formate mit Wechselkosten.

### Gesonderte Prüfungen ohne Lernen

Der kurze `collect`-Lauf mit acht Arbeitern und Block 3.125 aus #30
spielte 96 Partien mit festem Modell und klassischem Gegenpart in
6,74 s Blockzeit (14,24 Partien/s, 6,80 s für den ganzen Aufruf).
Die gesonderten [Regelprüfungen aus #30](KI-Training.md#abschlussprüfung-wiederholen)
lieferten in allen 15 Aufrufen bytegleiche Standardausgaben.
Das umfasst `1916`, Zielwahl und Übungsheft sowie jeweils klassisch
und mit Modell die Spiele, Wechsel, Autonomie, Spiegelpartien,
Ligapartien und Eingriffe. Die CPU- und Metal-Prüfung bestand mit
maximal 0,000001431 Abweichung bei 32 Eingaben.

**Bekannter Ligafall 1931.** Der klassische Aufruf `--liga 25` endet
weiterhin mit Fehlercode 134. In Beaumont-Hamel, HQ, Blau, Normal
gegen Leicht bleibt genau diese Partie nach 3.600 Schritten offen.
Mit Modell gewinnt Blau nach 2.591 Schritten. Die übrigen 14 Aufrufe
enden erfolgreich. Die erneute Einzelprüfung des Wettlaufs 10036
und des Zeitlimits 21722 reproduzierte alle sechs Ergebnisse und
Verlaufshashes. Beim Zeitlimit entfiel wie bisher das ganze Paar.

# Auswertung von 100.000 Trainingspartien · 15. Dezember 2026

**Für beide Rollen bleibt die klassische Planung aktiv.** Block 3.125
gewinnt als Computergegner insgesamt 7,25 Prozentpunkte hinzu. In fünf
von 24 Teilgruppen überschreitet der Verlust jedoch die zulässigen fünf
Prozentpunkte. Auf Stufe 4 wechseln eigene Trupps 89,75 % seltener die
Zone. Gegen die Freigabe sprechen der zusätzliche Leerlauf der blauen
Seite in Beaumont-Hamel und die zwei verfehlten Aufgaben im Wettlauf.
Der Standardexport enthält weiterhin kein Modell.

## Langlauf und Prüfstand für #30

Die [vorab festgelegten Kriterien](KI-Training.md#vorab-festgelegte-prüfung-für-30)
und der [Probelauf](#probelauf-für-30) blieben unverändert. Trainiert
wurde offline unter Netzsperre auf einem Apple M2 Pro mit 12 CPU-Kernen
und 16 GiB RAM unter macOS 27.2.1, mit .NET 10 und PyTorch 2.6.0.
Alle 3.125 Blöcke zu 32 Partien verwendeten vier Arbeiter und die CPU.
Der [Trainingsaufruf](KI-Training.md#eine-serie-planen-und-fortsetzen)
verwendete Stand `2c4b3bf`, Zufallsstart 426, Spielwerte 20000–99999
mit Rest 0–15 bei Division durch 20 und alle drei Profile.

| Ort | HQ-Gefecht | Grabenherrschaft |
| --- | ---: | ---: |
| Beaumont-Hamel | 25.006 | 25.002 |
| Pozières | 24.996 | 24.996 |

Die Prüfung aller Zwischenstände ergab 50.000 verschiedene Seitenpaare,
50.002 Partien als Computergegner und 49.998 mit delegierten Trupps.
Keine Übung oder Prüfpartie floss ins Training ein. Beim Wiederanlauf
nach Block 2 wurde der unfertige dritte Block verworfen. In Block 2.068
erreichte Gold bei 21722 in Beaumont-Hamel (HQ, Schwer, Selbstspiel)
die Grenze von 7.200 Schritten. Auch Blau mit regulärem Ende nach
1.769 Schritten wurde ausgeschlossen. Ein Ersatzpaar rückte nach.
Die Wiederholung mit den Gewichten aus Block 2.067, den beiden
`Skipped`-Aufträgen und einem Arbeiter ergab dieselben Verlaufshashes.

Von 01:31:00 bis 09:01:22 MEZ vergingen 7 h 30 min 22 s einschließlich
Wiederanlauf. Die abgeschlossenen Blöcke benötigten 27.001,88 s bei
3,70 Partien/s. Die Simulation beanspruchte 24.308,70 s, Lesen 1.776,80 s,
Lernen aus 145.971.534 Beispielen 903,01 s und Sichern 4,55 s.
Die summierten 359,43 s für Modellabfragen und 3.493,42 s für das
Schreiben der Protokolle liegen innerhalb der parallelen Simulation.
Der Bericht benötigte 2,47 s, der Export mit Gegenprüfung 0,25 s.
Spitzenwerte waren 95,44 MiB für die Simulation und 256,59 MiB für
den Trainer. Über den Lauf entstanden 13,99 GiB komprimierte
Einzelprotokolle, die jeweils nach dem Lernschritt entfielen. Der
verbleibende Datenbestand umfasste 239,58 MiB, auf dem Volume 256 MiB.

Vor der ersten Prüfpartie standen folgende Kennungen fest. Die
Auswertung verwendet den eingefrorenen Simulationsstand des Trainings.
Die Testwerte dienten weder dem Lernen noch der Auswahl eines Blocks.

| Datei oder Stand | Kennung |
| --- | --- |
| Modell-ID nach 50.016 Partien, Block 1.563 | `4a278566600538e158c8c72b0d92f3a4c11ee7450ba104d4373750225497a246` |
| Modell-ID nach 100.000 Partien, Block 3.125 | `55b7a4d148c403e26cf543798f1bb796ea6854b4931d40d2e40bf1a2651a620f` |
| SHA-256 von `candidate.onnx` | `396938cf59d3ca5ccc2e9112453a88fef6dd03b4185f047739f5b60e0d3a2b6f` |
| SHA-256 von `weights.json` in Block 3.125 | `a06acd6a04fe6bc5019b8e7ea09f1845be330a43b691f36ee35f03fa94917bfd` |

## Vier Prüfserien

Die 100 Prüfwerte sind 20018, 20019, 20038, 20039 bis 20998, 20999.
Jede Kombination aus Ort, Modus, Profil und Rolle spielt alle Werte
mit vertauschten Seiten. Die Eröffnung bleibt innerhalb eines Paares
gleich. Mit acht Arbeitern liefen die **19.200 Prüfpartien** unter
Netzsperre in 20 min 24 s ohne Ausfälle oder Ersatzpaare. Jede
Modellpartie enthielt mindestens eine Entscheidung der untersuchten
Seite. Die [vollständige Tabelle](KI-Vergleich.csv) enthält auch
Spieldauer, Endstände, Streuung und gepaarte 95-%-Intervalle.
Die [Auswertung](KI-Training.md#abschlussprüfung-wiederholen) zieht
10.000 Bootstrap-Stichproben über Startwerte und lässt Seitenpaare
zusammen. Die Intervalle gelten je Vergleich ohne Korrektur für
Mehrfachvergleiche.

| Rolle und Planer der beobachteten Seite | Gegenseite | Siege | Unentschieden | Niederlagen | Dauer in s, Mittel ± SD |
| --- | --- | ---: | ---: | ---: | ---: |
| Gegner klassisch | Klassisch | 1.200 | 0 | 1.200 | 335,65 ± 194,68 |
| Gegner Block 1.563 | Klassisch | 1.190 | 1 | 1.209 | 336,82 ± 192,52 |
| Gegner Block 3.125 | Klassisch | 1.374 | 4 | 1.022 | 331,78 ± 187,98 |
| Gegner Block 3.125 | Block 1.563 | 1.378 | 3 | 1.019 | 325,17 ± 178,40 |
| Stufe 4 klassisch | Klassisch | 446 | 0 | 1.954 | 304,29 ± 152,13 |
| Stufe 4 Block 1.563 | Klassisch | 435 | 0 | 1.965 | 305,74 ± 147,85 |
| Stufe 4 Block 3.125 | Klassisch | 463 | 0 | 1.937 | 302,33 ± 137,04 |
| Stufe 4 Block 3.125 | Block 1.563 | 475 | 0 | 1.925 | 301,38 ± 135,11 |

Im direkten Duell der Computergegner hat Block 3.125 einen Vorsprung
von 14,96 Prozentpunkten [12,21 bis 17,67] gegenüber Block 1.563.
Bei Stufe 4 spielt eine feste Spielereröffnung gegen die vollständige
Computerplanung. Für die Wirkung auf die eigenen Trupps sind die
Zeilen mit derselben klassischen Gegenseite maßgeblich.

## Computergegner

Gegen die klassische KI gewinnt der Kandidat 1.374 von 2.400 Partien
(57,25 %, vier Unentschieden). Die klassische Referenz gewinnt 1.200
(50,00 %). Der Zuwachs von 7,25 Prozentpunkten hat ein 95-%-Intervall
von +5,71 bis +8,79. Die geforderten drei Punkte und die positive
Untergrenze sind erreicht. Der größte Gewinn liegt bei Blau in
Beaumont-Hamel im leichten HQ-Gefecht mit 83 statt 35 Siegen.
Folgende fünf Teilgruppen verfehlen die Verlustgrenze.

| Ort und Modus | Profil und Seite | Siege klassisch → Modell je 100 | Differenz in Prozentpunkten [95 %] |
| --- | --- | ---: | ---: |
| Pozières, HQ | Normal, Blau | 32 → 9 | −23 [−33, −12] |
| Pozières, Graben | Schwer, Blau | 97 → 80 | −17 [−26, −9] |
| Pozières, Graben | Normal, Blau | 72 → 59 | −13 [−25, −1] |
| Pozières, Graben | Leicht, Gold | 18 → 7 | −11 [−20, −2] |
| Beaumont-Hamel, HQ | Schwer, Gold | 91 → 85 | −6 [−15, +3] |

**Wiederholung.** In Pozières bei 20079 gewinnt Blau klassisch nach
1.398 Schritten mit 552 verbleibenden HQ-Lebenspunkten. Mit Modell
verliert Blau nach 1.415 Schritten. In Beaumont-Hamel bei 20018
(HQ, Leicht, Blau) wird eine Niederlage zum Sieg. Beide Beispiele
ergaben auch mit der aktuellen Prüfausgabe und einem einzelnen Arbeiter
dieselben vier Verlaufshashes. Für den ersten Fall folgenden Aufruf
einmal ohne Modell und einmal mit eigenem Zielordner und
`--model build/langlauf/block-0003125/weights.json` wiederholen.

```sh
python Training/run.py collect build/klassisch-20079 --games 1 --block 1 --workers 1 \
  --seed 20079 --last-seed 20079 --subset Test --maps Pozieres --profiles Normal \
  --side Blue --modes HQ --roles opponent
```

## Eigene Trupps auf Stufe 4

Bei identischer Spielereröffnung gegen den klassischen Computer sinkt
die Wechselrate von 0,794 auf 0,081 je 1.000 freie Truppschritte. Die
relative Abnahme von 89,75 % [89,31 bis 90,18 %] übertrifft die geforderten
10 %. Das Protokoll zählt alle beobachteten Zonenwechsel, auch sinnvolle.
Von 17.921 bzw. 1.876 Wechseln zu unterscheiden sind die Entscheidungen
für eine andere Zone, obwohl die bisherige erreichbar blieb. Diese Zahl
sinkt von 17.361 auf 1.553. Das Beispiel aus Serre zeigt, wie ein sinnvoller
Wechsel dabei entfallen kann.

| Je 600 Spiele, klassisch → Modell | Wechsel je 1.000 | Leerlauf | Ankünfte je Partie | Siege |
| --- | ---: | ---: | ---: | ---: |
| Beaumont-Hamel, Blau | 0,700 → 0,057 | 11,72 → 13,21 % | 16,36 → 16,37 | 100 → 103 |
| Beaumont-Hamel, Gold | 0,632 → 0,108 | 10,00 → 9,29 % | 17,79 → 17,86 | 145 → 139 |
| Pozières, Blau | 1,352 → 0,123 | 10,14 → 10,93 % | 17,05 → 17,62 | 100 → 120 |
| Pozières, Gold | 0,605 → 0,044 | 14,12 → 12,63 % | 17,56 → 17,68 | 101 → 101 |

Der Leerlauf der blauen Seite in Beaumont-Hamel steigt um **1,49 Prozentpunkte**
[+1,09 bis +1,90]. Erlaubt ist höchstens ein Prozentpunkt. Über alle 2.400 Partien
sinkt der Leerlauf leicht von 11,64 % auf 11,56 % (Differenz −0,08
Prozentpunkte [−0,27 bis +0,11]). Pro Partie erreichen 17,38 statt 17,19
Trupps mindestens einmal ihren Abschnitt. Die Siegquote steigt von
18,58 % auf 19,29 % (+0,71 Prozentpunkte [0,00 bis +1,42]).
Die Grenzen für Ankünfte und Siege werden auch pro Karte und Seite
eingehalten. Nach der Eröffnung gibt es hier keine manuellen Befehle.

## Getrennte Übungen und Eingriffe

Alle drei Aufgaben aus #51 liefen in Version 1, Herausforderung, mit
10036–10039 auf beiden Seiten. Nur die eigene Seite wechselt den Planer.
Für den Weg in Longueval gibt es keinen Gegner, in Serre spielt die
Gegenseite klassisch auf Normal. Die 48 Versuche zählen gesondert.
Die Zeit ist das Mittel der gemeinsam gelösten Varianten. Leerlauf und
Zonenwechsel berücksichtigen alle vier Varianten pro Seite.

| Aufgabe, klassisch → Modell | Seite | Gelöst | Sekunden | Leerlauf | Wechsel gesamt |
| --- | --- | ---: | ---: | ---: | ---: |
| #60 `umweg` | Blau | 4 → 4 | 10,25 → 10,25 | 0 → 0 % | 0 → 0 |
| #60 `umweg` | Gold | 4 → 4 | 10,25 → 10,25 | 0 → 0 % | 0 → 0 |
| #59 `wettlauf` | Blau | 4 → 3 | 13,00 → 13,33 | 0 → 0 % | 2 → 0 |
| #59 `wettlauf` | Gold | 4 → 3 | 13,00 → 13,33 | 0 → 0 % | 2 → 0 |
| #58 `infanteriemassenangriff`, frei | Blau | 4 → 4 | 98,81 → 93,88 | 25,80 → 26,55 % | 5 → 1 |
| #58 `infanteriemassenangriff`, frei | Gold | 4 → 4 | 99,94 → 99,94 | 26,86 → 26,86 % | 3 → 0 |

Beim Wettlauf 10036 weist der Kandidat Trupp 2 sofort A zu.
Klassisch geht er zuerst nach B und wechselt bei Schritt 52 auf Blau
bzw. 56 auf Gold nach A. Klassisch gewinnt Blau mit 301 zu 293 und
Gold mit 300 zu 294. Mit Modell enden beide Partien 300 zu 300. Die
Einzelprotokolle unter `wettlauf-{klassisch,kandidat}/block-0000001/part-0`
(`0000.jsonl.gz` und `0001.jsonl.gz`) blieben bei Wiederholung mit
einem Arbeiter bytegleich. Bei 10038 benötigen beide Seiten jeweils
17 statt 16 Sekunden. Der Anstieg von 6,25 % überschreitet im Einzelfall
die 5-%-Grenze, im Mittel der drei gemeinsamen Lösungen beträgt er 2,56 %.
Vier Varianten je Seite erlauben nur Aussagen über diese Fälle.

**Feste Prüfungen.** `--spiele` bestand mit und ohne Modell auf beiden
Seiten. #55 und #56 schützten die laufenden Aufträge, #57 ergab mit und
ohne verborgenen Trupp dieselben Eingaben und Entscheidungen. #61, #62
und #63 schützten Zugbindung, direkte Aufträge und Sanitätsdienst.
Alle sechs Fälle sind vorhanden. `1916`, `--zielwahl` und `--uebungsheft`
bestanden. Die klassischen Ausgaben aller Reihen blieben bytegleich
zur Gegenprobe vor der Erweiterung der Prüfprogramme.

| Feste Reihe | Klassisch | Mit Kandidat |
| --- | --- | --- |
| `--liga 25`, Siege des höheren Profils bei HQ, je 100 | Normal/Leicht 88, Schwer/Leicht 93, Schwer/Normal 100 | 78, 89, 96 |
| `--liga 25`, gleiche Reihenfolge im Graben | 100, 100, 73 | 100, 100, 81 |
| `--spiegel 50`, Graben | 300 Spiele aus Sicht von Blau, 154 Siege | 600 Spiele mit Seitenwechsel, 332 Siege der Modellseite |
| `--autonomie 20`, Siege der eigenen Trupps gegen Leicht, Normal, Schwer je 80 | 80, 7, 4 | 80, 5, 1 |
| `--eingriffe 10`, Stufe 4, alle 20 s | 1.072 von 1.116 bestätigt, 54 Siege | 1.101 von 1.136 bestätigt, 50 Siege |
| `--eingriffe 10`, Stufe 4, jeder Trupp | 2.280 von 2.280 bestätigt, 52 Siege | 2.280 von 2.280 bestätigt, 49 Siege |
| `--wechsel 12`, 96 Läufe | 16.950 Eingaben, 84.688 Schritte | 16.956 Eingaben, 84.717 Schritte |

Die klassische Liga endet weiterhin mit einem Fehler. Bei 1931 in
Beaumont-Hamel, HQ, Blau, Normal gegen Leicht steht nach 3.600 Schritten
kein Sieger fest. Der Modelllauf entscheidet diesen Fall nach 2.591
Schritten für Blau und beendet alle 600 Partien innerhalb des Limits.
Das höhere Profil gewinnt in jeder Paarung die Mehrheit. Beim Spiegel
entsprechen die 300 klassischen Verläufe aus beiden Perspektiven 300
Siegen in 600 Wertungen. Die zusätzlichen Reihen haben eigene Startwerte
und zählen getrennt von der Abschlussprüfung.

Von den 960 Eingriffspartien je Durchgang blieben die 720 auf Stufe 1–3
identisch. Fehlte ein freier Platz, blieb der bestehende Auftrag erhalten.
Kein bestätigter direkter Befehl wurde übergangen. Die Prüfungen meldeten
keine unzulässige Wahl und keinen Informationsvorteil.

**Menschliche Versuche.** Für #41 und #58 sind keine menschlichen
Vergleichspaare dokumentiert. Die festen Befehlsfolgen messen, ob die
Trupps Eingaben befolgen. Ob Menschen seltener eingreifen müssen, bleibt
offen.

## macOS und Rückkehr zur klassischen Planung

Auf Grundlage von `defe9e0` entstanden zwei signierte Universal-Exporte
mit Godot 4.8 .NET, Metal 4 und Forward+. Die strenge Signaturprüfung
bestand bei beiden. Der Testexport enthält in arm64 und x86_64 jeweils
genau einmal die geprüfte ONNX-Datei samt Manifest. Die Standardausgabe
enthält beide Dateien in keiner Architektur. Ausgeführt wurde auf dem
M2 Pro. Ein Intel-Mac wurde nicht getestet.

Die [Geräte- und Fehlerprüfungen](../InferenceChecks/Program.cs) bestanden
auf CPU und Metal. Die größte absolute Abweichung der beiden Ausgaben
bei 32 Eingaben betrug 0,00000143, zulässig sind 0,00002. Bei Ausfall
der GPU übernahm die CPU. Fehlendes Modell, unpassende Prüfsumme,
Schemafehler, fehlende Bibliothek, ungültige Zahlen und Ausfall der
CPU-Auswertung führten zur klassischen Planung. In zwölf vollständigen
Vergleichsverläufen mit ausgeschaltetem Modell gab es keinen Modellzugriff.
Pause, F2, Halt, Aus/Ein, Neustart und Variantenwechsel verwarfen
überholte Antworten.

Unter Netzsperre meldete `--ki-test --modell` bei 1024 × 640 zunächst
drei CPU-Bewertungen für `55b7a4d1`. Das Abschalten in der Pause
erhielt Auswahl, Halt, Uhr und Punkte. Nach dem Fortsetzen kamen keine
Bewertungen hinzu. Anschließend bestand `--ki-test` im Standardexport
mit „Kein Modell enthalten“ und null Bewertungen. Damit ist der Rückweg
zur letzten freigegebenen Planung erprobt. Es gibt keine freigegebene
Gewichtsversion. Der Kandidat bleibt mit `Release=false` lokal.

**Bildzeiten.** Das [Messskript](../InferenceChecks/measure.py) führte
nach Abschluss der Simulation 30 Durchläufe unter Netzsperre aus.
Jeder Lauf umfasste 480 Bilder und 32 Simulationsschritte bei
2880 × 1800 und Zoom 10. Die Referenz verwendet bei aktiver Auswertung
weiterhin die klassische Wahl, damit der Verlauf gleich bleibt.
Die beiden Referenzzeilen zeigen je Spalte den Median aus drei
Durchläufen mit wechselnder Gerätereihenfolge. Alle weiteren Zeilen
beruhen auf einem Durchlauf je Einstellung.

| Szene | Modellabfragen je aktivem Gerät | Gesamte Auswertungszeit CPU / Metal in ms | Bildzeit P99 Aus / CPU / Metal in ms |
| --- | ---: | ---: | ---: |
| Beaumont-Hamel, Referenz | 261 | 2,41 / 45,77 | 11,77 / 11,59 / 14,43 |
| Pozières, Referenz | 324 | 2,87 / 59,28 | 10,97 / 11,74 / 18,76 |
| Serre, gebunden | 0 | 0 / 0 | 17,47 / 23,16 / 23,42 |
| Serre, frei | 168 | 2,41 / 32,26 | 19,13 / 18,73 / 17,05 |
| Beaumont-Hamel, aktive Zielwahl | 255 | 2,29 / 45,89 | 17,02 / 17,43 / 20,76 |
| Pozières, aktive Zielwahl | 324 | 2,61 / 57,72 | 11,75 / 19,96 / 16,48 |

Die Automatik verwendet weiterhin die CPU. In der Pozières-Referenz
entfielen von 59,28 ms Auswertungszeit auf Metal nur 6,90 ms auf die
GPU-Rechnung selbst. Bei aktiver Zielwahl können sich die Spielverläufe
ändern. Aus einzelnen Bildzeitspitzen lässt sich deshalb kein
Geschwindigkeitsvorteil für den Spielbetrieb ableiten.

# Einstieg und Befehle im macOS-Export · 15. Dezember 2026

Grundlage war `2c4b3bf`. Die signierte App lief offline auf dem M2 Pro
mit Godot 4.8 .NET, Metal 4 und Forward+. Die [Prüfbefehle](Erweiterungen.md#prüfen-auf-macos)
verwenden denselben Eingabeweg und dieselbe Spieluhr wie die App.
Die Prüfpartien liefen getrennt vom damaligen KI-Training. Die 24 Endstände
aus je zwölf HQ- und Grabengefechten waren im kleinen Fenster und im
Vollbild identisch. Die Kernprüfungen `1916`, `--spiele`, `--uebungsheft`
und `--zuege` bestanden ebenfalls.

## Erster Auftrag und Hilfen

Der automatische Durchlauf `--bedienung` beginnt im sichtbaren Hauptmenü.
Er öffnet **Steuerung lernen**, wartet auf **Losspielen**, klickt links
die erste Truppzeile an und beauftragt B per Rechtsklick. Die Zeit endet
nach dem Zeichnen von „Graben B · 1 von 1 bestätigt“. Die Prüfung liest
auch den Auftrag im Spielkern und die Zahl der Eingaben aus.

| Automatischer Erstversuch | Einstieg | Bis zur Bestätigung einschließlich Laden | Falsche Menüwechsel |
| --- | --- | ---: | ---: |
| Fenster 1024 × 640 | Maus | 1,13 s | 0 |
| Vollbild 3456 × 1922 | ↑ und Eingabe, dann Maus | 1,17 s | 0 |
| Randloses Fenster 3456 × 2168 | ↑ und Eingabe, dann Maus | 1,19 s | 0 |

**Menschliche Erstversuche** stehen noch aus. Der automatisierte Ablauf
kennt den richtigen Weg. Eine [eigene Erhebung](Spieltest.md#erster-einstieg-ohne-einweisung)
ist für die Beurteilung der Auffindbarkeit vorgesehen.

Auf beiden Startseiten blieb die Uhr in der Einweisung bei null. Der
zweite Trupp erhielt A fünf Spielsekunden nach dem Auftrag für B. Die
Anleitung erkannte A beim Zielwechsel und die Aufgabe endete nach genau
zwei Aufträgen. Zeitlupe schloss eine Bestzeit aus. Geprüft wurden auch
Halt, Wiederholung, „Nur Ziel 2“, F3 und die selbstständige Variante.
Nach der Rückkehr blieben Ort, Seite, Gegner, Spielweise und Autonomie
der regulären Partie erhalten.

F1, Tab, Klick und Esc wechselten zwischen Kurzhilfe, vollständiger Liste
und Spiel. Während der Zielwahl blieben Vorschau, Auswahl, Auftrag und
Uhr erhalten. Aus der Pause führte F1 in die Pause zurück. Die vollständige
Liste und der Druck nutzen weiterhin `Game/Tasten.txt`.

## Befehlsleiste und Neustart

Beide Bilder zeigen dieselbe Auswahl in Beaumont-Hamel bei 1024 × 640.
Die Infanterie hat den Auftrag für A, die beiden anderen Trupps sind
automatisch unterwegs. Das aufgeklappte Menü beginnt jetzt sechs
logische Einheiten rechts von der Leiste. Vorher überdeckte es 92.

| Vorher | Nachher |
| --- | --- |
| ![Teilweise verdeckte Truppzeilen](Infanterie-vorher.png) | ![Alle drei Zeilen und die zehn Befehle sichtbar](Infanterie-nachher.png) |

Die Prüfung umfasst beide Gefechtsarten und die höhere Kopfzeile im Heft.
Nach dem Falten und nach F11 wurden die sichtbaren Schaltflächen, der
Hinweis zum Ziel und der erteilte Auftrag geprüft. Die letzte Zeile
startet die Zielwahl, Esc beendet sie. Ein Rechtsklick im Menü löste
keinen Auftrag auf der Karte aus.

M, D und V verwenden denselben Ausführungspfad wie die Direktknöpfe.
In der gemischten Gruppe behielt die Artillerie ihren Auftrag. In „Halt
und Freigabe“ lösten Knopf und J jeweils zwei Bindungen. Der dritte Trupp
setzte seinen Marsch fort. In Serre ließ ein abgebrochenes Vorrücken den
gesamten Zug unverändert.

Bei R und „Neu starten“ blieben Zeit, Auswahl, Gruppen, Kamera und
Aufträge bis zur Bestätigung erhalten. Erneutes R, F1 sowie Kombinationen
mit ⌘, Ctrl, ⌥ und Umschalt bestätigten nichts. Esc, Eingabe auf dem
Anfangsfokus und Klick auf „Abbrechen“ kehrten zum vorherigen Zustand
zurück. Die Bestätigung im laufenden HQ-Gefecht erfolgte per Tastatur,
im pausierten Grabengefecht per Maus. Im getrennten Protokollordner
jedes Bedienlaufs entstand genau ein Neustart bei Schritt 4.

## Rauten und Einnahme

Rechtsklick und Ctrl-Klick an Kopfzeile, Spielfeld und Minikarte
ergaben je eine Eingabe. Bei ruhendem Zeiger war die Korrektur nach
2,75 Sekunden noch sichtbar. Nach drei Sekunden erschien wieder der
Hinweis zum Zentrieren. Der nächste Auftrag ersetzte die Meldung direkt.
Ein Sanitäter allein erhielt eine Korrektur. Mit einem Infanterietrupp
zusammen erschien „1 von 2 bestätigt“. Nur der Infanterietrupp hatte
den Auftrag.

In Pozières zeigten die Vergleichsbilder in Farbe und Graustufen
gleichzeitig „Gegner 10 s“ bei A und „Du 6 s“ bei C. In der Nahansicht
stimmten Ring, Kopfzeile und [Detailtext](Grabenherrschaft.png) überein.
Punkt und Kreuz blieben dem bisherigen Besitzer zugeordnet. Leere und
umkämpfte Abschnitte hatten keine Restzeit. Der Kerntest unterbricht
die Einnahme nach 39 von 40 Schritten und prüft den vollständigen
Neubeginn sowie die spätere Rückeroberung. Im HQ-Gefecht blieb die
Zeitanzeige leer.

Der automatische Spieltest verglich beide Orte, beide Seiten und drei
Stufen. In zwölf beendeten Grabengefechten je Größe stimmten alle 43
Besitzmeldungen einschließlich sieben Übernahmen mit Abschnitt
und Seite in `Captures` überein. Bei Abtastung einmal pro Spielsekunde
lag die Erkennung null bis drei Schritte hinter dem protokollierten
Wechsel. `docs/spieltest.py --abnahme` prüfte die Punktestände.
Zur Wahrnehmung durch Menschen gibt es keine Messung.

## Drei Züge in Serre

Die damalige Übersicht zeigte je elf Mitglieder einschließlich
Offizier. Eine Teilauswahl zeigt einen Bruch auf dunklem Hintergrund,
ein vollständiger Zug ein helles Schild. Rahmenwahl, gespeicherte Gruppe,
Truppzeile und Zugzeile wurden auf beiden Seiten geprüft. Beim Wechsel
zu Zoom 10 verschwanden die Sammelmarken. Ohne Zugbindung blieben alle
33 Einzeltrupps erhalten. Die freie Übung prüfte den Sichtwechsel per F3.

Der Lauf `--spiele` startet jede Messung mit frischen Formationen.
Je 20 Bilder Vorlauf und 120 Messbilder mit 1/60 Spielsekunde je Bild,
35 aktive Einheiten, keine Modellentscheidungen. Nebenher liefen bis zu
vier Trainingspartien parallel auf der CPU. Angaben in Millisekunden.

| Modus | Seite | Übersicht Zoom 29 Median | P95 | Zoom 10 Median | P95 |
| --- | --- | ---: | ---: | ---: | ---: |
| 1024 × 640 | Alliierte | 8,62 | 9,29 | 8,32 | 9,39 |
| 1024 × 640 | Deutsches Reich | 8,49 | 8,99 | 8,50 | 8,87 |
| 3456 × 1922 | Alliierte | 14,16 | 14,92 | 12,66 | 13,62 |
| 3456 × 1922 | Deutsches Reich | 14,13 | 14,91 | 12,64 | 14,90 |

Bei Zoom 10 waren im kleinen Fenster während der Bewegung 32 bis 33
Trupps im Bild, sonst alle 33. Der Bildschirm war gesperrt. macOS
meldete nach F11 den Moduswechsel bei gleichbleibenden 1024 × 640.
Der separate Vollbildstart mit `--resolution 3456x2168 --fullscreen`
lieferte 3456 × 1922. Der zusätzliche Bedienlauf bei 3456 × 2168
fand in einem randlosen Fenster statt. Die reguläre macOS-Animation
in die native Vollbildfläche ließ sich in dieser Sitzung nicht prüfen.

# Gelernte KI im macOS-Export · 15. Dezember 2026

**Automatisch verwendet die CPU.** Der kleine Prüfkandidat benötigte in
Pozières auf der CPU zusammen 2,48 ms für 324 Bewertungen, mit Metal
59,25 ms. Der GPU-Pfad überschritt beim 99. Perzentil mit 18,49 ms das
Budget von 16,67 ms bei 60 FPS. Eine höhere Bildrate oder bessere
Spielstärke ist damit nicht belegt. Der Standardexport enthält bis zur
[Freigabe](KI-Training.md#vorab-festgelegte-prüfung-für-30) kein Modell.

## Lokale Prüfung und Gerätewechsel

Ausgangspunkt war `589ba7f`. Im [Testexport](KI-Training.md#modell-im-spiel-prüfen)
lief der unten beschriebene Versuch mit Übungen, Generation 8, Modell
`e258fba0`, ONNX SHA-256 `4167d656eba849189f43f276333a6242277e140ca98545edcec16d0b6bc91e47`.
Beide Universal-Exporte bestanden die strenge Signaturprüfung einschließlich
der eingebetteten Bibliotheken. Für ONNX Runtime 1.23.2 wurde je ein
arm64- und x86_64-Binary geprüft, für die Metal-Brücke beide Architekturen.
Ausgeführt wurde die App auf dem M2 Pro. Ein Intel-Mac wurde nicht getestet.

Mit Netzsperre bestand `--ki-test` bei 1024 × 640 in beiden Apps.
Ohne Modell meldete der Schalter nach Aktivierung den Grund und null
Bewertungen. Mit Modell liefen im ersten Schritt drei CPU-Bewertungen.
Abschalten, Fortsetzen, Auswahl, Halt, Wertung, Uhr, Neustart, Menü,
gespeicherte Wahl und Kartenwechsel bestanden. Der C#-Lauf verglich
auf beiden Seiten zwölf vollständige Verläufe bei ausgeschaltetem Modell
über alle Profile, Stufen und individuelle Ausnahmen. Auch nach den drei
Heftvarianten und der freien Übung mit Seitenwechsel blieben die Zähler
für Modellzugriff, Sitzung, GPU-Start und Bewertung auf null.

Die [Gegenproben](../InferenceChecks/Program.cs) unterbrachen die Auswertung
durch Pause, F2, Halt, Neustart, Variantenwechsel und Aus/Ein. Alte Vorschläge
wurden verworfen. Die Freigabe in La Boisselle ließ den laufenden Auftrag
unverändert. Geprüft wurden auch fehlende Datei und Bibliothek, falsche
Prüfsumme, Schemafehler, NaN, Geräte- und Laufzeitausfall. Die 32 festen
Eingaben ergaben maximal 3,58 × 10⁻⁷ absolute Abweichung zwischen CPU
und Metal bei stabiler erster Wahl im Gleichstand.

`--spiele`, `--uebungsheft`, `--zielwahl`, `--eingriffe 10` und fünf
Trainingstests bestanden. Die Ausgaben von `1916`, `--wechsel 12`,
`--spiegel 50`, `--autonomie 20` und `--liga 25` blieben bytegleich.
Die Liga meldet weiterhin den unten dokumentierten offenen Fall 1931.

## Bildzeiten, Modellzeit und Speicher

Godot 4.8 .NET, Metal 4, Forward+, Apple M2 Pro, macOS 27.2.1, signierter
Export ohne Netz. [Messskript](../InferenceChecks/measure.py) mit
2880 × 1800, Zoom 10, 480 Bildern und 32 Simulationsschritten je Lauf.
Beaumont-Hamel und Pozières starteten mit 46 Bodentrupps. Die ersten
sechs Zeilen zeigen pro Spalte den Median aus drei Läufen mit wechselnder
Gerätereihenfolge. Für diese und die gebundenen Serre-Züge blieb der
Verlauf klassisch, auch wenn das Netz rechnete. Die weiteren Zeilen
sind Einzelmessungen. Bei der freien Variante und den beiden letzten
Kartenvergleichen gelten die tatsächlichen Entscheidungen des gewählten
Planers. Andere lokale Prozesse und kurze Läufe begrenzen die Aussagekraft.

Aktiv/sichtbar zählt zu Messbeginn aktive und maximal im Bild sichtbare
Bodentrupps. Alle Zeiten in ms. Schritt ist P95 der Bilder mit Spielschritt.
Bewertung umfasst alle Modellaufrufe der Messphase einschließlich Übergabe
und Warten. Metal misst darin ausschließlich GPU-Zeit des Zielwahl-Kernels
über `GPUStartTime` und `GPUEndTime` erfolgreich abgeschlossener
Metal-Befehlspuffer. Die Zahl der GPU-Aufträge stimmte dort mit den
Aufrufen überein. Sicht, Wegwahl, Eingaben, Ansteuerung und Auswahl
verblieben auf der CPU. Laden umfasst die Sitzung und gegebenenfalls den
Metal-Selbsttest. RSS bezeichnet den gesamten Prozess am Ende der Messung.

| Karte | Wahl | Aktiv/sichtbar | Aufrufe | Median | P95 | P99 | Schritt | Bewertung | Metal | Laden | RSS MiB |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Beaumont-Hamel | Aus | 44/11 | 0 | 10,54 | 10,97 | 11,40 | 11,61 | 0,00 | 0,00 | 0,00 | 853 |
| Beaumont-Hamel | CPU | 44/11 | 261 | 10,52 | 10,96 | 11,41 | 13,65 | 2,43 | 0,00 | 31,72 | 878 |
| Beaumont-Hamel | GPU | 44/11 | 261 | 10,57 | 11,04 | 15,14 | 18,65 | 44,63 | 5,95 | 35,51 | 875 |
| Pozières | Aus | 46/12 | 0 | 9,83 | 10,16 | 10,68 | 10,68 | 0,00 | 0,00 | 0,00 | 829 |
| Pozières | CPU | 46/12 | 324 | 9,85 | 10,28 | 11,06 | 12,72 | 2,48 | 0,00 | 31,41 | 853 |
| Pozières | GPU | 46/12 | 324 | 9,84 | 10,31 | 18,49 | 19,98 | 59,25 | 6,99 | 35,66 | 850 |
| Serre | Aus | 33/28 | 0 | 10,41 | 10,85 | 12,00 | 14,48 | 0,00 | 0,00 | 0,00 | 877 |
| Serre | CPU | 33/28 | 0 | 10,39 | 10,89 | 12,21 | 13,73 | 0,00 | 0,00 | 31,91 | 894 |
| Serre | GPU | 33/28 | 0 | 10,40 | 10,78 | 11,90 | 12,12 | 0,00 | 0,00 | 35,31 | 895 |
| Serre frei | Aus | 33/15 | 0 | 10,33 | 10,90 | 11,68 | 12,98 | 0,00 | 0,00 | 0,00 | 884 |
| Serre frei | CPU | 33/15 | 167 | 10,40 | 10,77 | 11,10 | 11,43 | 1,75 | 0,00 | 31,82 | 906 |
| Serre frei | GPU | 33/15 | 167 | 10,39 | 10,87 | 13,43 | 14,95 | 27,79 | 4,97 | 37,60 | 762 |
| Beaumont-Hamel mit Zielwahl | Aus | 44/11 | 0 | 10,59 | 11,02 | 11,40 | 12,65 | 0,00 | 0,00 | 0,00 | 791 |
| Beaumont-Hamel mit Zielwahl | CPU | 44/10 | 240 | 10,41 | 11,22 | 11,95 | 12,13 | 2,32 | 0,00 | 75,96 | 882 |
| Beaumont-Hamel mit Zielwahl | GPU | 44/10 | 240 | 10,50 | 11,16 | 13,06 | 21,94 | 41,10 | 5,69 | 36,88 | 874 |
| Pozières mit Zielwahl | Aus | 46/12 | 0 | 9,87 | 10,28 | 10,86 | 12,99 | 0,00 | 0,00 | 0,00 | 837 |
| Pozières mit Zielwahl | CPU | 46/11 | 329 | 9,80 | 10,37 | 11,38 | 17,62 | 2,48 | 0,00 | 31,85 | 853 |
| Pozières mit Zielwahl | GPU | 46/11 | 329 | 9,80 | 10,31 | 19,17 | 21,00 | 60,15 | 7,19 | 35,70 | 853 |

Bei den 33 Trupps in drei Zügen in Serre gab es keine freien Teilnehmer.
Diese Zeilen messen ausschließlich den Spiel- und Darstellungsaufwand.
Auf Stufe 4 ohne Zugbindung liefen 167 Bewertungen je aktivem Modell.

## Probelauf für #30

Die [Kriterien und Aufteilung](KI-Training.md#vorab-festgelegte-prüfung-für-30)
stehen vor dem Langlauf fest. Ein eigenständiger CPU-Block mit vier
Arbeitern und allen drei Profilen lieferte 32 abgeschlossene Trainingsspiele
in 8,02 s ohne Zeitüberschreitung. Davon entfielen 7,00 s auf die Simulation
einschließlich der Protokolle, 0,589 s auf Lesen, 0,419 s auf Lernen mit
50.976 Entscheidungen und 0,002 s auf die Sicherung. Summiert über die
parallelen Partien dauerten die Modellabfragen 131 ms und das Schreiben
1.393 ms. Beides ist bereits in der Simulationszeit enthalten. Der Bericht
benötigte 0,8 ms, der ONNX-Export mit Ausgabevergleich 78 ms. Die Spitzen
lagen bei 89 MiB für die Simulation und 250 MiB für den Trainer.
Die Hochrechnung aus einem Block ergibt rund sieben Stunden. Sie sagt
wenig über spätere Gewichte, Auslastung und Zeitüberschreitungen aus.

# Lokales KI-Training · 15. Dezember 2026

**Die klassische KI bleibt im Spiel aktiv.** Das neue Entwicklungswerkzeug
für #24–#26 verändert durch Selbstspiel die Zielwahl. In der kleinen
Validierung gewann kein Kandidat häufiger als die Referenz. Die nachfolgende
Voruntersuchung belegt noch keine Freigabe für #30.
Alle folgenden Zahlen stammen aus automatischen Partien. Sie erlauben
keine Aussage über die Entlastung menschlicher Spieler.

## Prüfung des Spielkerns und der Fortsetzung

Ausgangspunkt war `1cdf0ea`. Die vollständigen Standardausgaben von
`1916`, `--wechsel 12`, `--liga 25`, `--spiegel 50` und `--autonomie 20`
waren vor und nach dem Umbau bytegleich. **`--liga 25` meldet auf beiden
Ständen einen Fehler.** In einer von 600 Partien blieb beim Diagnoselimit
von 3.600 Schritten das Ergebnis offen (Beaumont-Hamel, HQ, Startwert 1931,
Blue Normal gegen Leicht, Differenz −172). Das Zeitlimit blieb unverändert.
Die anderen vier Aufrufe bestanden. `--eingriffe 10`, `--spiele`,
`--uebungsheft`, `--spielserie 10008` und `--uebungslauf 10008 Normal`
liefen ebenfalls durch. Der Godot-4.8-.NET-Export für macOS bestand
`codesign --verify --deep --strict` ohne Modell oder Trainingsumgebung im Paket.

`--zielwahl` vergleicht bei beiden Eröffnungen und Seiten jeden Schritt
mit einem Bewerter, der die klassische Wahl zurückgibt. Eine erste Fassung
behandelte Sonderaufgaben beim Zuschalten anders. Jetzt bleibt die
Reihenfolge der Teilnehmer gleich und nur freie Trupps erreichen das
Netz. Die Prüfungen umfassen einen festen Umweg, Longueval, verändertes
Punktetempo in Serre, verdeckte Trupps, geheime Aufträge, gebundene
Einheiten, ungültige Antworten und einen Halt während der Auswertung.

[Die fünf Integrationstests](../Training/test_series.py) prüfen unter
anderem die **Planung** von 50.000 eindeutigen Paaren, die Trennung der
Startwerte, den Ersatz eines Paares nach Zeitüberschreitung und die
Wiederaufnahme mit anderer Parallelität. Einzel-, Parallel- und
fortgesetzte Läufe lieferten bei vollständigen Partien, Wettlauf und
Umweg identische Protokolle. Zusätzlich wurde der CPU-Trainer im zweiten
Block mit SIGINT unterbrochen. Nach Wiederaufnahme stimmten die Prüfsummen
aller 24 Protokolle und die ONNX-Datei mit dem durchgehenden Lauf überein.

## CPU und Metal im Entwicklungswerkzeug

Apple Silicon, macOS 27.2.1, Python 3.12.16, PyTorch 2.6.0, vier parallele
Partien, Blockgröße vier, Lernschritte mit bis zu 1.024 Beispielen.
Die [kurzen Aufrufe](KI-Training.md#einrichtung-auf-macos) verwendeten je
zwölf vollständige Partien und zwölf Übungen aus Umweg und Wettlauf.
Für den Metal-Lauf sperrte `sandbox-exec` mit `(deny network*)` den
Netzzugriff einschließlich der C#-Kindprozesse. Bei ausgeblendeter GPU
meldete das Werkzeug die fehlende Verfügbarkeit und wählte die CPU.

| Tatsächliches Gerät | Simulation inkl. Protokoll | Lesen | Lernen | Stand sichern | Blockzeit gesamt | Spitzenwerte Simulation / Trainer |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| CPU nach Rückfall | 7,33 s | 0,32 s | 0,14 s | 0,005 s | 7,80 s | 84 / 248 MiB |
| Metal `mps:0` | 6,91 s | 0,33 s | 0,90 s | 0,021 s | 8,21 s | 83 / 456 MiB |

Die maximal gemeldete Metal-Treiberbelegung betrug 31,4 MiB. Beide
Läufe verarbeiteten 22.876 Entscheidungen. Die drei Updates änderten
die bevorzugte Aktion bei 7, 46 und 0 der jeweils 1.024 ersten identischen
Beobachtungen vor und nach dem Schritt. Die 24 Verläufe stimmten über
beide Geräte überein. Die Gewichte unterschieden sich numerisch.
Die maximale absolute Abweichung zwischen C# und PyTorch betrug 1,79 × 10⁻⁷,
zwischen PyTorch und ONNX Runtime 2,68 × 10⁻⁷ bei einer Grenze von
2 × 10⁻⁵. Parallele Prüfläufe, kurze Messdauer und Initialisierung
begrenzen die Aussagekraft des Zeitvergleichs.

## Wirkung zusätzlicher Übungen und Wechselkosten

Die drei CPU-Reihen nutzten dieselbe Initialisierung (426), Normal, beide
Orte, Siegmodi und Seiten sowie beide Eröffnungen (20000 und 20001).
Jede Reihe trainierte acht Generationen mit je vier vollständigen
Partien. Zwölf Partien waren Selbstspiel, zehn gegen die Referenz und
zehn gegen frühere Stände. Mit Übungen kamen 48 gesonderte Versuche
in den drei freigegebenen Aufgaben hinzu (Version 1, 10008–10015).
Jeder Versuch enthielt Modellentscheidungen zwischen erreichbaren Zonen.
In der dritten Reihe kam zum Spielergebnis ein Abzug von 0,05
für einen Wechsel hinzu. Er bleibt standardmäßig deaktiviert.

```sh
python Training/run.py train build/basis --games 32
python Training/run.py train build/uebungen --games 32 --exercises umweg wettlauf infanteriemassenangriff
python Training/run.py train build/wechsel --games 32 --switch-cost 0.05
python Training/run.py collect build/klassisch --subset Validation --games 32 --block 16
for lauf in basis uebungen wechsel; do
  python Training/run.py collect "build/vergleich-$lauf" --subset Validation --games 32 --block 16 \
    --model "build/$lauf/block-0000008/weights.json"
done
python Training/compare.py build/klassisch build/vergleich-basis build/vergleich-uebungen build/vergleich-wechsel
```

Die Basisreihe brauchte für 53.894 Lernbeispiele 14,06 s, davon
13,01 s für die Simulation und 0,37 s für das Lernen. Die einzelnen
Partien meldeten zusammen 170 ms Modellabfrage und 1.521 ms Schreiben
der Entscheidungszeilen. Diese Zeiten überlappen sich bei vier parallelen Partien.
Es entstanden 6,43 MiB komprimierte Protokolle vor dem Löschen.
Die lineare Schätzung für 100.000 Partien unter denselben Bedingungen
beträgt 12,2 Stunden und rund 958 MiB bleibende Dateien. Der dokumentierte
[Befehl für 100.000 Spiele](KI-Training.md#eine-serie-planen-und-fortsetzen)
verwendet größere Blöcke und alle drei Profile. Als Funktionsprüfung
lief mit `--stop-after 1` nur der erste Block mit 32 Partien in 6,58 s
ohne Zeitüberschreitung. Der vollständige Langlauf und die abschließende
Prüfung stehen aus.

Die Validierung setzte jeweils nur auf der betrachteten Seite die letzte
Generation ein. Für jeden Lauf galten dieselben 32 Partien mit 20016
und 20017. Der klassische Gegenpart blieb unverändert. Leerlauf ist der
Anteil der freien Truppschritte ohne Ziel oder Aufgabe. Ankünfte zählen
je Trupp nur einmal. Die letzte Spalte zählt gegenüber der klassischen
Referenz geänderte Verläufe. `--detail` schlüsselt nach Karte, Modus,
Profil und Seite auf.

| Rolle | Reihe | Siege / 16 | Wechsel | Leerlauf | Ankünfte | Andere Verläufe |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Gegner | Klassisch | 8 | 125 | 0,45 % | 251 | 0 |
| Gegner | Basis | 8 | 125 | 0,45 % | 251 | 1 |
| Gegner | Mit Übungen | 7 | 49 | 0,43 % | 258 | 13 |
| Gegner | Mit Wechselkosten | 7 | 129 | 0,43 % | 259 | 7 |
| Stufe 4 | Klassisch | 1 | 142 | 11,73 % | 268 | 0 |
| Stufe 4 | Basis | 1 | 142 | 11,73 % | 268 | 0 |
| Stufe 4 | Mit Übungen | 1 | 34 | 12,14 % | 280 | 16 |
| Stufe 4 | Mit Wechselkosten | 1 | 126 | 11,65 % | 259 | 12 |

Bei Wechselkosten erzielte der Gegner außerdem ein Unentschieden.
Kein Kandidat wählte in der Validierung ausdrücklich Abwarten. Trotzdem
stieg bei der Reihe mit Übungen der Leerlauf auf Stufe 4. In der
Grabenherrschaft gewann dieser Gegner in Beaumont-Hamel drei von vier
Partien gegenüber zwei der Referenz, in Pozières keine gegenüber zwei.
Für belastbare Aussagen zur Spielstärke sind zwei Startwerte zu wenig.

Zusätzlich liefen die zurückgehaltenen Übungen 10032–10035 je Seite
einmal klassisch und einmal mit dem Übungsmodell. Pro Aufgabe dient
`collect --subset Validation --games 8 --block 8 --lesson <Kennung>`
mit und ohne `--model build/uebungen/block-0000008/weights.json` als
Gegenprobe. Alle Modellversuche enthielten mehrere erreichbare Zonen.

| Aufgabe | Gelöst klassisch / Modell | Mittlere Spielzeit Blue klassisch / Modell | Mittlere Spielzeit Gold klassisch / Modell |
| --- | ---: | ---: | ---: |
| Wettlauf | 8 / 4 | 14,50 / 14,00 s | 14,50 / 13,25 s |
| Umweg | 8 / 8 | 10,00 / 10,00 s | 10,00 / 10,00 s |
| Massenangriff mit freien Trupps | 8 / 8 | 79,50 / 87,50 s | 100,38 / 101,81 s |

Damit genügt die seltenere Neuzuweisung allein nicht für eine Freigabe.
Der Wettlauf verschlechterte sich auf beiden Seiten. Die endgültigen
Testwerte bleiben zurückgehalten. Kein Kandidat wird ausgeliefert.

# Übungsspiele, Longueval und Serre · 15. Dezember 2026

Die neun Aufgaben #55 bis #63 verwenden das Heft aus #51 und die
Karten #52 bis #54. In beiden Durchläufen der [Bedienprüfung](../Game/ExerciseBookCheck.cs)
startete jede Aufgabe über das Übungsheft auf beiden Seiten. Die Tests
nutzen die normalen Menüs, Maus- und Tastatureingaben, prüfen das
Ergebnis und starten dieselbe Lage erneut. Für die automatisierten
Versuche verwendet das Heft eine eigene Bestzeitdatei.

## Reproduktion

Nach dem [macOS-Build](Erweiterungen.md#prüfen-auf-macos) im Projektstamm
folgende Prüfungen ausführen. Für das kleine Fenster nach dem
Trenner `--` jeweils `--klein` ergänzen. Für die Eingabeprüfung bei einem
ausbleibenden Vollbildwechsel gibt es zusätzlich `--windowed` vor
und `--fensterstart --klein` hinter dem Trenner. Die normale
Vollbildprüfung verlangt weiterhin die native Zeichenfläche.
Während der Entwicklung blieb der Vollbildwechsel anfangs mehrfach
bei 1280 × 800 hängen. Die abschließenden Prüfungen beider Karten
und des Hefts erreichten 3456 × 2168 mit dem normalen Start.
Der zusätzliche Fensterstart bestand die Prüfung für La Boisselle.
Auch die bisherige Abnahme mit der ersten Heftaufgabe, freier
Übung und allen 24 regulären Gefechten bestand bei 1024 × 640.

```sh
dotnet run -c Release --project Checks -- --spiele
dotnet run -c Release --project Checks -- --spielserie 10008
dotnet run -c Release --project Checks -- --uebungsheft
dotnet run -c Release --project Checks -- --la-boisselle
dotnet run -c Release --project Checks -- 1916
codesign --verify --deep --strict build/Redoubt.app
app="$PWD/build/Redoubt.app/Contents/MacOS/Redoubt"
mkdir -p build/spiele-pruefung
"$app" --fullscreen --disable-vsync -- --spiele --aufnahme="$PWD/build/spiele-pruefung"
"$app" --fullscreen --disable-vsync -- --uebungskarten --aufnahme="$PWD/build/spiele-pruefung"
"$app" --fullscreen -- --abnahme --klein
```

## Kern und Übungsziele

[Checks/Exercises.cs](../Checks/Exercises.cs) prüft 54 Kombinationen
aus Aufgabe, Übungsart und Seite mit Erfolg, gezieltem Fehler und
Wiederholung. Die 40 Startwerte der Herausforderung ergeben außerdem
720 geprüfte Startaufstellungen. Diese Startprüfung kontrolliert die
Gültigkeit der jeweiligen Aufstellung. Sie spielt die 720 Varianten
nicht vollständig bis zum Ergebnis durch.

| Aufgabe | Geprüfte Beobachtung |
| --- | --- |
| #55 Trommelfeuer | Beide Seiten erkennen eine Linie aus 36 Feldern, auch mit Einbruch. Vorschau, falscher Modus, verfrühter Halt, fremder Auftrag und gemeinsamer Stopp werden unterschieden. Im Export erscheint das Signal nach fünf Spielsekunden. |
| #56 Sperrfeuer | Die Referenz umfasst 21 Felder, davon acht angenommen und 13 ausgelassen. Die Gegenrichtung zählt. Im Export bleiben nach ungültigem Endpunkt und zweiter Vorschau mit Esc bzw. Rechtsklick die bestätigten Felder erhalten. |
| #57 Hinterhalt | Trichter und stehendes Haus durchlaufen die Zustandsanzeige. Prognose vor F3, Vergleich mit der wirklichen Gegensicht, Rückkehr und Halt. Mit allen drei Gegnerprofilen bleibt F3 gesperrt. |
| #58 Infanteriemassenangriff | Drei Offiziere mit je zehn Mitgliedern. B muss 120 Schritte ohne Verlust gehalten werden. Verlust und erneute Einnahme starten die Frist neu. Erst danach zählt der Eintritt in C. Der Vergleich nutzt dieselben 33 Einheiten. |
| #59 Wettlauf um 300 | Aus 288 zu 280 wird nach zehn Wertungen 298 zu 300. Die Prognose bleibt bei abweichendem Verlauf erhalten. Eine Übernahme zählt ab Schritt 40, ein Gleichstand nach gleichzeitiger Wertung bleibt unentschieden. |
| #60 Der längere Weg | Ab (38,18) liegen beide Zielmitten 9,22 Felder entfernt. In beiden Perspektiven dauern A und B bei geschlossenem Norddurchgang 52 und 27 Schritte, nach Tausch 27 und 66. Die Vorschau zeigt Wegfelder. Diagonalen und Straßenzeiten gehen in die tatsächliche Bewegung ein. Bei blockiertem A bleibt der Auftrag für B erhalten. |
| #61 Führungswechsel | Zuweisung und Übernahme sind getrennt. Kaserne mit freiem Ausgang, Doppelbestellung, Storno, Neubestellung und Auflösung geprüft. Persönlicher Halt und gespeicherter Zugauftrag bleiben bei der Übergabe erhalten. |
| #62 Halt und Freigabe | Halt und Stellung enden gemeinsam, der dritte Auftrag bleibt erhalten. Der Sonderfall prüft Stufenwechsel, Rückkehr zur Vorgabe und den abgelehnten Gegenbefehl. |
| #63 Sanitätsdienst | Drei Verwundete, Vergleich der Stufen 1 und 3 und zweiter Sanitäter mit anfänglich blockiertem Zugang. Der erste Gesundheitszuwachs bestimmt die Wartezeit. Eine gleichzeitige doppelte Zuweisung würde die Prüfung abbrechen. |

## Trennung der KI-Versuche

[Checks/ExerciseDecisions.cs](../Checks/ExerciseDecisions.cs) prüft
die freien Alternativen im Sichtvergleich, die feste Änderung bei
den Linienaufgaben und den Ausschluss gebundener Trupps. Bei gleichem
Verlauf bleiben die erlaubten Alternativen und die klassische Wahl
mit und ohne verborgenen Trupp gleich. Für die Linienaufgaben sinkt
die Zahl der freien Trupp-Ziel-Paare mit dem Ereignis von vier auf
zwei. Auf beiden Seiten wechselt der freie Trupp sein Ziel und
erreicht eine Zone.

Für 10008, 10032 und 10036 entstanden je sechs Ausgaben der
klassischen Referenz in den getrennten Teilmengen. Der zweite Lauf
mit 10008 war bytegleich. Die Prüfung kontrolliert die Trennung,
ohne ein Modell zu trainieren oder auszuwählen. Die [Aufteilung](Erweiterungen.md#abgrenzung-zum-ki-training)
bleibt unabhängig von menschlichen Versuchen. Die 96 Befehlswechsel
aus `--wechsel 12` und die 1.680 Partien aus `--liga 10`,
`--spiegel 40`, `--autonomie 20` und `--eingriffe 10` blieben
gegenüber #52 (a14459d) bytegleich.

## Karten und Bildzeiten

Godot 4.8 .NET mit Metal 4 und Forward+ auf dem Apple M2 Pro.
Beide Karten bestanden im signierten Export die [Kartenprüfung](../Game/LaBoisselleCheck.cs)
in beiden Größen und Perspektiven. Auf Longueval stimmten 13.680
Feldmitten und 2.340 Bauecken, auf Serre 16.800 Feldmitten und
2.800 Bauecken in den geprüften Kamerastellungen. Alle Minikartenfelder
ließen sich zurückübersetzen. Spielfeld und Minikarte lieferten
denselben Weg wie der C#-Kern. Die Detailwechsel bei 3,8 und 10
wurden in beiden Richtungen geprüft. In Longueval sind stehende
Gebäude und Ruinen zwischen den Schneisen unterscheidbar. Auf Serre
geben die vier kleinen Baumgruppen und die beiden Grabenlinien
Orientierung. Vorhandene Gebäude der Seiten behalten ihre gemeinsame
Flagge. Die neuen Gehölze sind neutral.

Die folgenden Angaben sind Median / 95. Perzentil der Bildabstände in
Millisekunden. Pro Messung liefen 20 Bilder zum Aufwärmen und 120
Messbilder ohne VSync und ohne Bildratenlimit. Natives Vollbild mit
FXAA, kleines Fenster mit zweifacher MSAA. In der freien Übung sind
68 Einheiten aktiv, davon 34 eigene einschließlich HQ. Je nach Seite
und Karte waren bei Zoom 2 ein oder zwei, bei Zoom 10 elf bis dreizehn
und in der Übersicht alle 34 eigenen Einheiten im Bild.

| Karte und Seite | Auflösung | Zoom 2 | Zoom 10 | Übersicht |
| --- | --- | --- | --- | --- |
| Longueval britisch | 3456 × 2168 | 11,77 / 11,93 | 13,76 / 13,87 | 13,41 / 13,52 |
| Longueval deutsch | 3456 × 2168 | 14,02 / 14,80 | 14,12 / 14,38 | 13,41 / 13,47 |
| Serre britisch | 3456 × 2168 | 13,29 / 13,45 | 13,87 / 14,01 | 14,68 / 16,18 |
| Serre deutsch | 3456 × 2168 | 12,82 / 13,06 | 14,07 / 14,22 | 13,60 / 13,69 |
| Longueval britisch | 1024 × 640 | 8,20 / 14,84 | 4,01 / 11,20 | 6,40 / 8,18 |
| Longueval deutsch | 1024 × 640 | 3,58 / 13,07 | 4,56 / 13,79 | 6,93 / 11,24 |
| Serre britisch | 1024 × 640 | 7,54 / 12,54 | 3,98 / 12,87 | 7,39 / 10,56 |
| Serre deutsch | 1024 × 640 | 3,85 / 14,88 | 4,02 / 12,57 | 7,54 / 10,42 |

### Großgefecht auf Serre

`--spiele` startet die geführte Lage 1916 mit drei Zügen, Stufe 3
und ohne Computergegner. Die Kamera blickt bei Zoom 10 ohne Drehung
auf den mittleren Zug. Alle drei Zugzeilen sind sichtbar, die Auswahl
per Zeile umfasst jeweils elf Einheiten. Beide Hauptquartiere und die
33 Bodeneinheiten ergeben 35 aktive Einheiten. Die Formation bewegt
sich während der Messung. Die sichtbare Anzahl zählt die Positionen
der Truppmarken im Spielfeld. Im kleinen Fenster verlässt zeitweise
eine Marke den sichtbaren Bereich.

| Seite | Auflösung | Sichtbare Trupps | Median / P95 in ms |
| --- | --- | --- | --- |
| Britisch | 3456 × 2168 | 33 | 13,95 / 14,72 |
| Deutsch | 3456 × 2168 | 33 | 13,89 / 14,02 |
| Britisch | 1024 × 640 | 32–33 | 8,34 / 12,71 |
| Deutsch | 1024 × 640 | 32–33 | 5,25 / 12,28 |

Die Messung ergänzt #29 mit **null Modellentscheidungen**. Der
anschließende Vergleichslauf löst die Aufgabe ohne Zugbindung.
Das [Prüfziel für #41](Spieltest.md#vergleich-mit-und-ohne-zugführung-für-41)
erfordert weiterhin menschliche Vergleichspaare.

# Übungskarte La Boisselle · 14. Dezember 2026

Für #52 wurden beide
Startseiten im [C#-Kern](../Checks/LaBoisselle.cs) und im
[signierten macOS-Export](../Game/LaBoisselleCheck.cs) geprüft.
Nach dem [Bauen](Erweiterungen.md#prüfen-auf-macos) im Projektstamm
lassen sich die Prüfungen wie folgt wiederholen.

```sh
dotnet run -c Release --project Checks -- --la-boisselle
codesign --verify --deep --strict build/Redoubt.app
app="$PWD/build/Redoubt.app/Contents/MacOS/Redoubt"
mkdir -p build/bois build/bois-klein
"$app" --fullscreen --disable-vsync -- --la-boisselle --aufnahme="$PWD/build/bois"
"$app" --fullscreen --disable-vsync -- --la-boisselle --klein --aufnahme="$PWD/build/bois-klein"
"$app" --fullscreen -- --abnahme --klein
```

## Kartenmerkmale für die Folgeübungen

| Aufgabe | Geprüfte Voraussetzung auf beiden Seiten |
| --- | --- |
| #55 Trommelfeuer | Jede der beiden Linien hat 36 Felder und mehrere Ausstiege. Von jedem Feld derselben Linie liefert `TrenchSection` dieselbe Feldmenge. Zu Beginn gibt es keine eingebrochenen Abschnitte. |
| #56 Sperrfeuer | Die freie Strecke von (24,30) bis (44,30) umfasst in beiden Richtungen dieselben 21 Felder. Die Testaufstellung ergibt eine zusammenhängende Teilmenge mit ausgelassenen Feldern. |
| #62 Halt und Freigabe | Drei freie Trupps erreichen beide Zonen bei belegten Startplätzen. Beim Wechsel auf Stufe 4 und gemeinsamer Freigabe entfallen zwei Bindungen. Der dritte Trupp erreicht sein Bewegungsziel. |

Die Beispielaufstellungen verwenden `Lesson` mit `RunSource.Check` aus
#51. In der Mulde wird kein Bodentrupp als Start akzeptiert und am
Kraterrand kein Bau. Die Tests erzeugen weder Heftaufgaben noch
Trainingsdaten. Der vollständige Kernlauf `1916` bestand. Die Protokolle
von `--wechsel 12` (96 Wechsel) und den 1.680 Partien aus `--liga 10`,
`--spiegel 40`, `--autonomie 20` und `--eingriffe 10` blieben gegenüber
dem Stand mit #51 bytegleich.
Die bestehende Exportabnahme bei 1024 × 640 bestand für das
Übungsheft, die freie Übung auf den bisherigen Karten und alle
24 regulären Gefechte.

## Bild und Eingabe

Godot 4.8 .NET, Metal 4 und Forward+ auf dem Apple M2 Pro. Die freie
Übung startete je Seite mit einem HQ und drei Zügen zu je elf Einheiten.
Geprüft wurden der Wechsel zum Heft und zurück, Start, F3 und die
Rückkehr zur regulären Auswahl. Je Seite und Fenstergröße stimmten
13.680 Feldmitten in fünf Kameraeinstellungen, 2.340 Bauecken und
alle 2.736 Minikartenfelder mit dem Raster überein. Nach getrennten
Rechtsklicks auf Spielfeld und Minikarte entsprach der gezeichnete
Weg der Route im Kern. Beide Wege verliefen über den Rand um die Mulde.

Die Aufnahmen zeigen die neutralen Hausreste, den kleinteiligen
Trichtergürtel, die zusammenhängenden Gräben und den breiten
Kreidering. Der Ring bleibt auch in der Übersicht und auf der
Minikarte zu erkennen. Die Modellprüfung kontrolliert die drei
Blender-Netze und den Wechsel beim Überqueren von Zoom 3,8 und 10
in beiden Richtungen. Die [Vorschau](../Game/LaBoisselle.png) stammt
aus der Spielansicht ohne Bedienoberfläche bei Zoom 17.

**Bildzeiten in Millisekunden, Median / 95. Perzentil.** Je 20 Bilder
Vorlauf und 120 gemessene Abstände zwischen gerenderten Bildern.
Die Simulation erhält pro Bild 1/60 s. VSync und das übliche
Bildratenlimit der freien Übung sind für diesen Vergleich aus.
Gemessen wurden Nahansicht am Trupp, Krater bei Zoom 10 und Übersicht
(Zoom 59,5 im Vollbild, 61 im Fenster). Der 3D-Faktor war jeweils 1.

| Auflösung und Glättung | Startseite | Zoom 2 | Zoom 10 | Übersicht |
| --- | --- | ---: | ---: | ---: |
| 3456 × 2168, FXAA | Alliierte | 11,93 / 12,12 | 13,01 / 13,14 | 12,95 / 13,03 |
| 3456 × 2168, FXAA | Deutsches Reich | 14,04 / 14,78 | 13,21 / 13,48 | 12,95 / 13,04 |
| 1024 × 640, MSAA 2× | Alliierte | 6,57 / 12,68 | 8,09 / 16,50 | 7,53 / 12,85 |
| 1024 × 640, MSAA 2× | Deutsches Reich | 8,25 / 13,28 | 4,36 / 12,23 | 6,15 / 7,96 |

Die Werte gelten für die Startbelegung der freien Übung. Die
späteren Abläufe der drei Aufgaben benötigen eigene Messungen.

# Gemeinsames Szenariosystem und Übungsheft · 14. Dezember 2026

Die Aufgabe „Zwei Abschnitte“ auf der Grabenkarte von Beaumont-Hamel
prüft das [Szenarioformat](Erweiterungen.md#eine-aufgabe-ins-übungsheft-aufnehmen).
Nach dem [macOS-Export](Erweiterungen.md#prüfen-auf-macos) lassen sich
die Läufe im Projektstamm wiederholen.

```sh
dotnet run -c Release --project Checks -- --uebungsheft
dotnet run -c Release --project Checks -- --uebungslauf 10008 Normal
codesign --verify --deep --strict build/Redoubt.app
app="$PWD/build/Redoubt.app/Contents/MacOS/Redoubt"
"$app" --fullscreen -- --abnahme --klein
"$app" --fullscreen -- --abnahme --bestzeit-pruefen
```

Bei Startwert 1916 mit „Unterstützt“ wählt die
[Exportprüfung](../Game/LessonCheck.cs) in der Spielansicht einen
Trupp und gibt per Rechtsklick das Ziel B vor. Nach 120 Schritten
ist B gesichert. Der zweite Trupp erhält dann das Ziel A. Eine
zweite Sitzung verarbeitet dieselben Aufträge direkt im C#-Kern.
Nach jedem Abschnitt vergleicht der Test Einheiten, Besitz,
Punkte und das vollständige Übungsergebnis.

| Startseite im Export | Übungsart | Schritte | Spielzeit | Ziele | Punkte | Eingriffe |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Alliierte | Geführt | 187 | 46,75 s | 2 von 2 | 29 | 2 |
| Deutsches Reich | Selbstständig | 185 | 46,25 s | 2 von 2 | 29 | 2 |

Die [Kernprüfung](../Checks/Lessons.cs) spielt beide Übungsarten mit
beiden Startseiten. Sie lädt die 40 Startwerte aus dem Menü jeweils
als Gesamt- und Teilaufgabe und prüft versperrte Wege, widersprüchliche
Aufträge, Zeitablauf mit und ohne Teilerfolg, Abbruch, Neustart sowie
Sieg und Gleichstand bei vorbereiteten 299 Punkten. Ein verdeckter
gegnerischer Auftrag lässt die eigene Zielauswahl unverändert. Die
Startwerte 10008 und 10009 ergeben je zwei Trainingsläufe mit
unterschiedlichen Eröffnungen, 10032 ein Validierungspaar und 10036
ein Testpaar. `--uebungslauf 1916 Normal` weist die feste Lage mit
Rückgabewert 2 zurück. Es wurden keine Modellgewichte erzeugt.

Der signierte Export bestand die Abnahme mit Godot 4.8 .NET, Metal 4
und Forward+ auf dem M2 Pro bei 1024 × 640 und im Vollbild mit
3456 × 2168 Pixeln. In beiden Läufen stimmten die Ergebnisse im Heft
und in allen 24 regulären Gefechten überein. Auch die freie Übung
bestand auf beiden Karten. Die Prüfung umfasst F1, Änderungen über F2, F3,
Zeitlupe, Pause, Neustart, Teilwiederholung und Rückkehr ins Heft.
In der Herausforderung prüft sie die Lage ohne Gegner und mit allen
drei Gegnerprofilen. Der zweite App-Start liest vor dem ersten Versuch
die gespeicherte Bestzeit von 187 Schritten. Die Abnahme verwendet
dafür `user://uebungsheft-test.cfg`. Die persönlichen Zeiten bleiben
in `user://uebungsheft.cfg`. Mit `--nur-heft` endet die Abnahme vor der
freien Übung und den 24 regulären Gefechten.

Die Standardprüfung `1916` und `--wechsel 12` bestanden. Die Protokolle
der 96 Wechseltests und 1.680 Partien aus `--liga 10`, `--spiegel 40`,
`--autonomie 20` und `--eingriffe 10` blieben beim erneuten Lauf nach
der Anpassung der Zielauswahl bytegleich.

# Produktion, mobile Geschütze und Baulinien · 14. Dezember 2026

Die [Produktionsprüfung](../Checks/Production.cs) prüft auf beiden Karten
für beide Seiten und Siegmodi die vier Baufelder, die Produktionsfolge
und die Verteilung der drei Klassen hinter dem eigenen Graben.
Weitere Fälle prüfen blockierte Ausfahrten, halbes Bewegungstempo,
unpassierbare Gräben und Trichter, Bauradius und Feuerpause während
der Fahrt, Wiederaufbau auf einer Teilfläche und den Verlust des
Heimatflugplatzes im Flug. Die [Flugprüfung](../Checks/Airfields.cs)
prüft auch das Warten auf den ersten Auftrag und die Rückkehr bei
zwei eigenen Flugplätzen. Die Baulinien warten bei Nachschubmangel
und überspringen später belegte oder verlorene Felder.

Die Serien `--liga 10`, `--spiegel 40`, `--autonomie 20` und
`--eingriffe 10` endeten in allen 1.680 Partien innerhalb des Zeitlimits.
Die 96 Durchläufe von `--wechsel 12` umfassten 16.950 Eingaben und 84.688
Schritte. Die Ausgänge der Kasernen blieben an 962 Standorten für beide
Bestellmengen nutzbar. Die bekannten Unterschiede zwischen den Seiten
blieben in der Grabenherrschaft bestehen. Bei gleichen KI-Profilen
gewannen die Alliierten in Beaumont-Hamel auf Leicht, Normal und Schwer
20, 0 und 3 von jeweils 40 Partien, in Pozières 30, 33 und 35.

Der signierte macOS-Export bestand die Abnahme auf dem M2 Pro mit Metal
und Forward+ bei 1024 × 640, 2880 × 1800 und im Vollbild mit 3456 × 2168.
Jeder Durchlauf umfasste 24 Gefechte und die Übung. Die Eingabetests
prüften unter anderem alle vier Felder der Fabrik, Rechtsklick und Halt,
den Startauftrag am Flugplatz sowie das Ziehen und Anklicken von Baulinien.

Die Prüfung `--produktion` zeichnete beide Ausfahrten in 156 Bildern
auf. Die Modellprüfung erfasste beide Seiten, Flaggen, Detailstufen
und Schadenszustände bis zur Ruine. Die Messung
`--front --vergleich --zuege` lief mit 46 Trupps bei Zoom 10 und
2880 × 1800 Pixeln über je 480 Bilder.

| Karte | Bilder pro Sekunde | Median | 95. Perzentil |
| --- | ---: | ---: | ---: |
| Beaumont-Hamel | 96,4 | 10,15 ms | 11,50 ms |
| Pozières | 99,2 | 9,77 ms | 11,91 ms |

# Hinterhalt beim Computergegner · 14. Dezember 2026

Die [Planungsprüfung](../Checks/AmbushPlanner.cs) spielt 48 Aufstellungen
mit beiden Seiten, Karten, Siegmodi und Eröffnungen auf allen drei Stufen.
In jeder Aufstellung erreichte ein Infanterietrupp das Versteck,
tarnte sich und löste den Hinterhalt aus.
In sechs regulären Eröffnungen der Grabenherrschaft in Beaumont-Hamel
stellte der Computer auf jeder Stufe und Seite selbst einen Hinterhalt
auf. Die Spielerseite gab dabei keine Befehle.

Die Gegenproben betreffen fehlende Reserven, Aufträge an anderen Zonen,
Zugmitglieder, reservierte Felder, blockierte Wege und Sichtgrenzen.
Ein unsichtbarer Ballon änderte die Zielwahl nicht. Verhinderte er die
Tarnung, beendete der Computer den Versuch nach zwölf Spielsekunden.
Die Prüfung erfasst auch die Rückkehr zur normalen Planung nach Zeitablauf,
Verlust der Zone oder Gefahr für das HQ.

Die Serien `--liga 10`, `--spiegel 40`, `--autonomie 20` und
`--eingriffe 10` endeten in allen 1.680 Partien innerhalb des Zeitlimits.
Die 96 Durchläufe von `--wechsel 12` umfassten 16.720 Eingaben und 83.533
Schritte. Die bekannten Seitenunterschiede blieben bestehen. Bei gleichen
Profilen gewannen die Alliierten in der Grabenherrschaft in Beaumont-Hamel
auf Leicht, Normal und Schwer 17, 0 und 0 von jeweils 40 Partien, in
Pozières 31, 37 und 22.

Ein zusätzlicher Durchlauf der 240 Ligapartien erfasste nach jedem
Simulationsschritt auf beiden Seiten den Übergang zu `AfterAmbush`.
Von 26 Auslösungen entfielen 19 auf Trichter und sieben auf Häuser.
Auf Normal waren es sechs, auf Schwer 20. Leicht löste in dieser Serie
keinen Hinterhalt aus. Die Zahl der Auslösungen sagt nichts über die
Trefferquote aus.

Der signierte macOS-Export bestand die Abnahme bei 1024 × 640 mit
Metal und Forward+ auf dem M2 Pro. Die 24 Gefechte umfassten beide
Karten, Seiten und Siegmodi auf allen drei Stufen. Die Übung mit
Seitenwechsel und manuellem Hinterhalt bestand auf beiden Karten.

# Hinterhalt · 14. Dezember 2026

[Die Kernprüfung](../Checks/Ambush.cs) prüft beide Seiten auf beiden
Karten mit und ohne Zielgräben. Sie deckt die Auswahl des nächsten
erreichbaren Infanterietrupps, ungültige Ziele, den Vorrang vor
Zugaufträgen, unterbrochene Vorbereitung, Tarnung, Aufdeckung,
Flächenschaden und Hauseinsturz ab. In 500 Fällen mit einem geschützten
Ziel ergab der einmalige Schuss 448 vollständige Truppverluste und
52 Fehlschüsse. Die Wiederholung lieferte dieselbe Folge.

Der Wechseltest mit `--wechsel 12` umfasste 96 Durchläufe, 16.656
Eingaben und 83.212 Schritte. Die jeweils 240 Partien von `--liga 10`
und `--autonomie 20` endeten innerhalb des Testzeitraums. In dieser
ersten Fassung erteilte nur der Spieler den neuen Befehl.

Die macOS-Abnahme mit Godot 4.8 .NET lief bei 1024 × 640, 2880 × 1800
und 3456 × 2168 mit jeweils 24 Gefechten und der beidseitigen Übung.
[Der Eingabetest](../Game/ExerciseCheck.cs) prüft Umschalt + H,
Infanteriemenü, Esc, F2, F3, Halt und das erneute Erteilen. In
Beaumont-Hamel löste der Test den Hinterhalt in einem Granattrichter
aus, in Pozières in einem beschädigten Haus. Die Aufnahmen der Gegenseite
zeigen das einsehbare Feld ohne Markierung des verborgenen Trupps.

Die Standardmessung mit `--front --vergleich --zuege` auf dem M2 Pro
verwendete Metal und Forward+ bei 2880 × 1800, Kameragröße 10 und
46 Trupps. Pro Karte waren bis zu fünf gleichzeitig sichtbar. Die
480 Bilder je Karte liefen ohne Bildratenbegrenzung und ohne aktive
Zielvorschau.

| Karte | Bilder pro Sekunde | Median | P95 | P99 |
| --- | ---: | ---: | ---: | ---: |
| Beaumont-Hamel | 101,3 | 9,53 ms | 11,18 ms | 13,25 ms |
| Pozières | 100,3 | 9,70 ms | 11,42 ms | 13,43 ms |

# Staffelung, Sperrfeuer und Flugbahn · 14. Dezember 2026

[FireOrders.cs](../Checks/FireOrders.cs) prüft drei schwere Stellungen bei
Dauerfeuer, Trommelfeuer und Sperrfeuer. Die ersten sieben Schüsse fielen
in den Schritten 1, 41, 81, 121, 161, 201 und 241. Bei sieben Stellungen
wechselten die Abstände zwischen 17 und 18 Schritten. Eine Gruppe mit
einem Geschütz jeder Klasse kam in 120 Schritten auf 37 verschiedene
Schusszeitpunkte. Eine dichtere Gruppe mit drei
leichten und drei Feldartilleriestellungen erreichte 27 verschiedene
Zeitpunkte in 30 Schritten.

Geprüft sind auch Zielwechsel, Rückbau, Teilstopp, Stopp je Seite,
Teilreichweite, eigene Hausbesatzung, gesperrte HQ-Felder und ungültige
Gegenbefehle. Die zufällige Feldfolge ließ sich mit demselben Startwert
wiederholen. Beim Wechsel des Startwerts änderte sie sich.

Die macOS-Abnahme mit Godot 4.8 .NET lief bei 1024 × 640, 2880 × 1800 und
3456 × 2168. Alle drei Durchläufe prüften jeweils 24 Gefechte und die
Übung mit drei schweren Geschützen. Die Eingaben umfassten das Ziehen
auf der Karte, zwei Klicks auf der Minikarte, die Taste I, Esc und die
getrennte Steuerung von Bodentrupps und Artillerie. Der Wechseltest mit
`--wechsel 12` umfasste 96 Durchläufe, 16.711 Eingaben und 83.498 Schritte.
Die Vergleichsreihen mit `--liga 10`, `--spiegel 40`, `--autonomie 20`
und `--eingriffe 10` umfassten 1.680 Partien.

Blender 5.3.1 und Cycles renderten die 44 Modelle aus `Effects.glb`.
Bei den 43 bisherigen Modellen blieben die Geometrie und die
Vertexattribute unverändert. Die [Aufnahme](#kaserne-flächenschaden-und-rauch)
zeigt das Fluglicht in allen 36 Bildern vor dem Einschlag. Der Spielkern
prüft, dass es bei Pausen stehen bleibt, nach Rückbau weiterfliegt und
am tatsächlichen Einschlag endet. Außerhalb der Sicht wird der
gegnerische Flug ausgeblendet.

Die Frontmessung mit Metal und Forward+ auf dem M2 Pro verwendete
`--benchmark --macbook --kompakt --front --vergleich --zuege`, für
Pozières zusätzlich `--pozieres`. Bei 2880 × 1800, Kameragröße 10 und
46 Trupps einschließlich zweier voller Züge waren bis zu fünf gleichzeitig
im Bild. Pro Karte wurden 480 Bilder ohne Bildratenbegrenzung gemessen.

| Karte | Bilder pro Sekunde | Median | P95 | P99 |
| --- | ---: | ---: | ---: | ---: |
| Beaumont-Hamel | 100,8 | 9,63 ms | 11,23 ms | 13,48 ms |
| Pozières | 100,5 | 9,70 ms | 11,22 ms | 13,36 ms |

# Sichtbares Bajonett und Explosionen aus Blender · 14. Dezember 2026

Blender 5.3.1 und Cycles haben alle 43 Modelle aus `Effects.glb`
gerendert. Der macOS-Export prüfte in Beaumont-Hamel und Pozières
bei 2880 × 1800 die Infanterie beider Seiten. Bei Kameragröße 0,92,
6 und 12 wechselte die Figur ohne Simulationsschritt zwischen beiden
Zuständen. Im Graben erschien automatisch dasselbe Modell wie bei
manueller Aktivierung. Die Tests im Spielkern prüfen zusätzlich den
sichtbaren Zustand für die Gegenseite beim Grabenangriff und nach dem Abbruch.

Für Handgranaten, leichte Artillerie, Feldartillerie, schwere Artillerie
und Flammenwerfer prüft `--benchmark --effekte` je vier Formen bei
Kameragröße 4,2 und 13,5. Alle haben fünf Bewegungsschichten. Die
Modellradien in Feldern betragen in dieser Reihenfolge 0,52, 1, 1,5,
2 und 0,88. Im Spielkern erschienen über 32 Startwerte alle vier
Varianten. Bei gleichem Startwert und bei beiden Seiten stimmten sie
überein. Für die [Einzelaufnahme](#kaserne-flächenschaden-und-rauch)
wählt der Test einen freien Bauplatz außerhalb der HQ-Fläche.

Die Messung mit Metal und Forward+ auf dem M2 Pro lief bei 2880 × 1800
mit `--benchmark --macbook --kompakt --front --vergleich --zuege`
und für Pozières zusätzlich mit `--pozieres`. Bei Zoom 10 waren von
46 Trupps einschließlich zweier voller Züge bis zu fünf gleichzeitig
im Bild. Gemessen wurden je 480 Bilder ohne Begrenzung der Bildrate.

| Karte | Bilder pro Sekunde | Median | P95 | P99 |
| --- | ---: | ---: | ---: | ---: |
| Beaumont-Hamel | 103,4 | 9,60 ms | 10,10 ms | 10,51 ms |
| Pozières | 103,6 | 9,52 ms | 10,23 ms | 11,21 ms |

# Beidseitige Übung und Bajonett · 14. Dezember 2026

Der signierte macOS-Export bestand die Prüfung mit Metal und Forward+
bei 1024 × 640. Die Übung startete in Beaumont-Hamel auf alliierter und
in Pozières auf deutscher Seite. Geprüft wurden beide Richtungen des
Seitenwechsels per F3 und Schaltfläche, Aufträge beider Seiten, Neustart,
die vier Infanterietrupps im ausgewählten Zug und die Automatik beim
Grabenangriff. Auch alle 24 Partien im HQ-Gefecht und in der
Grabenherrschaft liefen bis zum Ende. Auf „Leicht“ prüft die App in
beiden Spielweisen zusätzlich X und die Schaltfläche sowie die Sperre
des Seitenwechsels.

Auf dem M2 Pro erreichte die Übung bei 2880 × 1800 mit ruhender Kamera
auf beiden Karten 30,1 Bilder pro Sekunde in der Übersicht und bei
Zoom 10 am HQ. Das Spiel begrenzt diese Ansichten auf 30 Bilder pro
Sekunde. Gemessen wurde mit `--benchmark --uebung --macbook --kompakt`,
für Pozières zusätzlich mit `--pozieres`.

Die Kernprüfung in `Checks/Initiative.cs` ermittelte bei jeweils 500
Startwerten pro Seite 49 Fehlschüsse ohne Deckung. Sie prüft auch
Eintritt und Austritt am Graben, manuelle Wahl, Auftragsabbruch,
gegnerische Sicht, den Angriff auf ein besetztes Grabenfeld und
gleichzeitige Verluste an einer diagonalen Grabenverbindung.

Die Vergleichsreihen umfassten 1.680 Partien mit `--liga 10`,
`--spiegel 40`, `--autonomie 20` und `--eingriffe 10`. Die bekannten
Seitenunterschiede in der Grabenherrschaft bleiben deutlich. Bei gleichen
KI-Stufen gewannen die Alliierten in Beaumont-Hamel auf Leicht, Normal
und Schwer jeweils 17, 0 und 0 von 40 Partien. In Pozières waren es
32, 37 und 20 von 40.

# Gebietsverteidigung und Ausbildung beim Offizier · 14. Dezember 2026

**Gebiet A in Beaumont-Hamel.** Der Test in der macOS-App bildet einen
Zug mit zehn Mitgliedern plus Offizier. Ein Teil der Trupps kommt per
Bestellung, zwei vorhandene Trupps per Umschalt und Rechtsklick auf die
Zugzeile und auf den Offizier auf der Karte. Nach dem Marsch nach A und
dem Befehl **Gebiet verteidigen** belegt der Zug sieben der neun Trichter
im Radius von sechs Feldern. Die beiden übrigen liegen unmittelbar neben
besetzten Trichtern. Alle elf Einheiten stehen getrennt und A bleibt
unter eigener Kontrolle. Die gegnerischen Übungszüge bleiben an ihrer Linie.
Die Aufnahmen heißen `Offiziersauftrag`, `Verteidigung` und `Verteidigung-A`.

**Stellungen am südlichen Kartenrand.** Nach dem Marsch von A zum Feld
(37, 29) und dem erneuten Verteidigungsbefehl besetzt der Zug alle vier
Trichter im Kreis. Die macOS-Abnahme prüft in jedem der folgenden 80
Schritte (20 Spielsekunden), dass alle elf Einheiten ihren Platz halten.
Die Aufnahme heißt `Verteidigung-Kartenrand`.

`--zuege` prüft drei Startaufstellungen am Kartenrand und einen Fall mit
zwei Trupps und nur einem freien Trichter. Ein Trupp bezieht den Trichter,
der andere kniet an Ort und Stelle. Erst als der erste Trupp auf
Einzelbefehl abzieht, übernimmt der zweite den Platz. Eine zusätzliche
Stichprobe ohne Gegner umfasste 1.000 Aufstellungen am Kartenrand und
1.500 an wechselnden Punkten auf beiden Karten. Vom 101. bis zum 160.
Schritt wechselte kein Trupp seinen Standort oder sein Ziel.

**Simulation.** `1916` und `--zuege` prüfen zusätzlich den Abstand auch
diagonal, die Rückkehr eines Sanitäters nach der Behandlung, manuelle
und automatische Hausbesetzung, die Abrechnung von Ersatzplätzen und
Stornos. Je 100 Startwerte pro Fall und Seite prüfen die Trefferregel
hinter einem Baum, von der Seite, im Haus, im Trichter und im intakten
Graben. In 25 weiteren Fällen blieb der Flächenschaden im Nachbartrichter
erhalten. Am eingestürzten Graben entfiel der Schutz.

`--wechsel 12` bestand in 96 Durchläufen mit 16.923 Eingaben und 84.568
Schritten. `--kasernen` prüfte 962 Standorte mit je fünf und zehn Trupps.
`--eingriffe 10` absolvierte 960 Partien mit 13.895 Eingaben. Bei elf
Eingaben war kein Platz an der Kontrollzone frei. Der bisherige Befehl
blieb jeweils bestehen. Auch die sechs Python-Tests für die Messauswertung
bestanden.

**Vergleich mit `d69b8f2`.** Alle 1.140 Partien der Liga, Spiegelspiele
und Autonomievergleiche endeten im Zeitlimit. Bei `--liga 25` gewann
Schwer gegen Normal 99 statt 97 von 100 HQ-Gefechten und 81 statt 78
Partien in der Grabenherrschaft. In `--autonomie 20` gewannen Leicht,
Normal und Schwer gegen Stufe 4 jeweils 0, 62 und 72 von 80 Partien.
Die Referenzwerte waren 0, 56 und 79.

Die Seitenunterschiede bleiben deutlich. Die Tabelle zeigt alliierte
Siege in der Grabenherrschaft bei `--spiegel 50` je 50 Partien vor und
nach der Änderung.

| Karte | Leicht | Normal | Schwer |
| --- | ---: | ---: | ---: |
| Beaumont-Hamel | 7 → 14 | 4 → 4 | 17 → 9 |
| Pozières | 28 → 26 | 38 → 42 | 29 → 23 |

**macOS.** Der Universal-Export bestand die Signaturprüfung und die
automatisierte Bedienprüfung bei 1024 × 640 sowie 2880 × 1800 Pixeln
auf dem M2 Pro mit Metal und Forward+. Beide Durchläufe meldeten sieben
besetzte Trichter in A. Die gedruckte Tastenübersicht passt auf eine
A4-Seite. Die Bildzeiten wurden bei 2880 × 1800 mit 46 Bodeneinheiten
einschließlich zweier voller Züge über je 480 Bilder gemessen.

| Karte | Maximal im Bild | FPS | Median | P95 | P99 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Beaumont-Hamel | 10 | 95,6 | 10,28 ms | 11,55 ms | 13,76 ms |
| Pozières | 5 | 100,4 | 9,66 ms | 11,10 ms | 12,37 ms |

Die automatisierten Prüfungen messen weiterhin keine Bedienzeit von
Spielern. Der [Vergleich mit Testpersonen](Spieltest.md#vergleich-mit-und-ohne-zugführung-für-41)
für #41 steht noch aus.

# Offiziere, Züge und Sanitäter · 14. Dezember 2026

**Stand für #35 bis #41.** Die klassische Simulation und die Bedienung
laufen ohne gelerntes Modell. Als Referenz diente der vorangehende
`main`-Stand `30d70d3`. Für den Vergleich wurden die damaligen Projekte
`Core` und `Checks` unverändert mit .NET 10 neu gebaut. Beide Serien
beginnen mit Startwert 1916 und wechseln die Eröffnung nach dem Startwert.
Die Ergebnisse messen die jeweilige gesamte Spielversion.

## Befehle und Versorgung

- `1916` und der separat aufrufbare Test `--zuege` bestanden. Volle Züge
  mit zehn Mitgliedern plus Offizier erreichten A auf beiden Karten, in
  beiden Siegvarianten, für beide Seiten und auf jeder der vier Stufen.
  Diese 32 Wege wurden in der Simulation ohne Gegenseite geprüft.
- Weitere Fälle prüfen Abstand, Patrouille, Rückzug, Einzelauftrag, Pause,
  Freigabe und Neustart. Bei einer sichtbaren Gefahr im Weg wartet der
  getrennte Trupp oder läuft außen herum. Ein vollständig verdeckter
  Kontakt änderte die ersten Schritte nicht. Bei Verlust des Offiziers
  blieben Zugnummer, Mitglieder und letzter Auftrag erhalten. Ein
  vorhandener Ersatz übernahm erst vor Ort. Geprüft wurden auch Storno,
  blockierte Tür, Gebäudeverlust und Auflösung während der Ausbildung.
- Zwei Patienten erhielten trotz dreier Sanitäter jeweils sechs Punkte
  in einer Spielsekunde. Die Versuche prüfen auch einen Patienten,
  der den Suchbereich verlässt, Sichtverlust, beide Kontaktentscheidungen, die ursprüngliche
  Frontlinie, die Zonenwertung und Flächenschaden auf beiden Seiten.
- `--wechsel 12` bestand in 96 Durchläufen mit 16.870 Eingaben und 84.293
  Schritten. `--kasernen` prüfte 962 Standorte mit je fünf und zehn Trupps.
  `--eingriffe 10` absolvierte 960 Partien mit festem Eingabeplan.

## Vergleich der Gegnerprofile

Alle 1.140 Partien aus Liga, Spiegel und Autonomie endeten innerhalb der
15 Minuten des Tests. Die Liga zeigt Siege des zuerst genannten Profils
aus jeweils 100 Partien. Links steht der Referenzwert, rechts der neue Wert.

| `--liga 25` | HQ-Gefecht | Grabenherrschaft |
| --- | ---: | ---: |
| Normal gegen Leicht | 93 → 93 | 100 → 100 |
| Schwer gegen Leicht | 100 → 97 | 100 → 100 |
| Schwer gegen Normal | 100 → 97 | 75 → 78 |

In `--spiegel 50` spielen gleiche Profile gegeneinander. Angegeben sind
alliierte Siege je 50 Partien in der Grabenherrschaft.

| Ort | Leicht | Normal | Schwer |
| --- | ---: | ---: | ---: |
| Beaumont-Hamel | 2 → 7 | 3 → 4 | 15 → 17 |
| Pozières | 24 → 28 | 30 → 38 | 29 → 29 |

Die Startseite beeinflusst den Ausgang weiterhin stark. In einer
Zwischenfassung mit Unterstützung ab Sekunde 40 gewannen die Alliierten
auf Normal in Pozières alle 50 Partien. In der Grabenherrschaft bestellt
der Computergegner die neuen Rollen deshalb frühestens ab Sekunde 90.
Im HQ-Gefecht bleibt es bei 40 Sekunden. Bei `--autonomie 20` gegen die
feste Eröffnung auf Stufe 4 blieben die Siege der Computerprofile in
beiden Versionen bei 0, 56 und 79 von jeweils 80.

## macOS und offene Abnahme

Godot 4.8 .NET, Metal 4.0, Forward+ auf Apple M2 Pro. Die Signatur des
Universal-Exports für arm64 und x86_64 wurde mit
`codesign --verify --deep --strict` geprüft. Die App lief auf Apple Silicon. Im Fenster mit
1024 × 640 prüfte `--abnahme --klein` die Übung, Hilfe, Kasernen,
Zugbildung, Einnahmeauftrag, Auflösung, Neustart und 24 Gefechte.
`--benchmark --ausstattung` prüfte beide Seiten an beiden Orten mit den
drei Dienstgraden und dem Sanitäter bei Zoom 10, 5 und 2.

Bei `--front --vergleich --zuege` starteten insgesamt 46 Bodeneinheiten,
davon zwei volle Züge. Das Fenster maß 2880 × 1800 Pixel. Gemessen wurden
je 480 Bilder mit 32 Simulationsschritten bei ausgeschalteter Bildbegrenzung.

| Karte | Maximal im Bild | FPS | Median | P95 | P99 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Beaumont-Hamel | 10 | 96,9 | 10,15 ms | 11,49 ms | 12,37 ms |
| Pozières | 5 | 101,5 | 9,58 ms | 10,69 ms | 11,77 ms |

In einem Durchlauf von `--abnahme --klein` erschien einmal die Meldung
`Handle is not initialized` in `Godot.Bridge.ScriptManagerBridge.SetGodotObjectPtr`.
Alle Eingabeprüfungen liefen bis zum Ende. Zwei unmittelbar wiederholte
Durchläufe desselben Exports mit Bildschirmaufnahmen endeten jeweils mit
`ZUGMENÜ OK` und `ABNAHME OK` ohne Warnung oder Fehler. Die Ursache der
einzelnen Meldung ist offen.

**Offen in #41.**
Die [paarweisen Spieltests mit Personen](Spieltest.md#vergleich-mit-und-ohne-zugführung-für-41)
stehen aus. Aus den automatischen Befehlsfolgen lässt sich die angestrebte
Einsparung von mindestens 40 Prozent der manuellen Einzelbefehle bei
vergleichbarer Aufgabenerfüllung nicht ableiten.

# Blender-Ausbau · 14. Dezember 2026

Im laufenden Gefecht erreicht das Spiel auf dem Apple M2 Pro
**66,2 FPS in Beaumont-Hamel** und **72,4 FPS in Pozières**.
Bei den Hauptquartieren sind vor allem die vergrößerte Grundfläche und
die [Flaggen des Jahres 1916](Somme-1916.md#flaggen-der-hauptquartiere)
zu sehen. Die Dorfhäuser haben neue Fenster und Dächer. Bei der Infanterie
sind die Helme von vorn und das Gepäck von hinten am besten zu vergleichen.

Die FPS in der Tabelle öffnen das jeweilige Bild. Die
[Galerie mit Schieberegler](Blendervergleich.html) lässt sich lokal im
Browser öffnen. Die [CSV](screenshots/ausbau/werte.csv) enthält alle
172 Einzelmessungen einschließlich der Bildzeiten.

| Motiv | Zoom | Vorher (FPS) | Nachher (FPS) | Differenz (FPS) |
| --- | ---: | ---: | ---: | ---: |
| Gefecht · Beaumont-Hamel | 10 | [66,8](screenshots/ausbau/beaumont-vorher.jpg) | [66,2](screenshots/ausbau/beaumont-nachher.jpg) | −0,6 |
| Gefecht · Pozières | 10 | [72,5](screenshots/ausbau/pozieres-vorher.jpg) | [72,4](screenshots/ausbau/pozieres-nachher.jpg) | −0,1 |
| HQ · Beaumont-Hamel | 2,18 | [103,5](screenshots/ausbau/hauptquartier-vorher.jpg) | [103,4](screenshots/ausbau/hauptquartier-nachher.jpg) | −0,1 |
| HQ · Deutsches Reich | 2,18 | [106,3](screenshots/ausbau/stab-vorher.jpg) | [105,5](screenshots/ausbau/stab-nachher.jpg) | −0,8 |
| HQ · Pozières | 2,18 | [103,6](screenshots/ausbau/australien-vorher.jpg) | [98,1](screenshots/ausbau/australien-nachher.jpg) | −5,5 |
| Dorf | 3,22 | [96,9](screenshots/ausbau/dorf-vorher.jpg) | [96,6](screenshots/ausbau/dorf-nachher.jpg) | −0,3 |
| Wohnhaus | 1,25 | [102,7](screenshots/ausbau/dorfhaus-vorher.jpg) | [100,0](screenshots/ausbau/dorfhaus-nachher.jpg) | −2,7 |
| Flugplatz | 1,04 | [107,9](screenshots/ausbau/flugplatz-vorher.jpg) | [108,8](screenshots/ausbau/flugplatz-nachher.jpg) | +1,0 |
| Doppeldecker · Alliiert | 1,68 | [110,3](screenshots/ausbau/doppeldecker-vorher.jpg) | [92,5](screenshots/ausbau/doppeldecker-nachher.jpg) | −17,8 |
| Doppeldecker · Deutsch | 1,68 | [109,5](screenshots/ausbau/flieger-vorher.jpg) | [90,2](screenshots/ausbau/flieger-nachher.jpg) | −19,4 |
| Leichte Artillerie | 1,06 | [111,3](screenshots/ausbau/leicht-vorher.jpg) | [92,0](screenshots/ausbau/leicht-nachher.jpg) | −19,4 |
| Feldartillerie | 1,1 | [109,9](screenshots/ausbau/feld-vorher.jpg) | [91,7](screenshots/ausbau/feld-nachher.jpg) | −18,2 |
| Schwere Artillerie | 1,22 | [108,9](screenshots/ausbau/schwer-vorher.jpg) | [90,0](screenshots/ausbau/schwer-nachher.jpg) | −18,9 |
| MG-Nest | 1,09 | [110,6](screenshots/ausbau/nest-vorher.jpg) | [91,1](screenshots/ausbau/nest-nachher.jpg) | −19,6 |
| Unterstand | 1,37 | [121,1](screenshots/ausbau/unterstand-vorher.jpg) | [98,2](screenshots/ausbau/unterstand-nachher.jpg) | −22,9 |
| Infanterie · Khaki | 0,75 | [107,2](screenshots/ausbau/infanterie-vorher.jpg) | [88,4](screenshots/ausbau/infanterie-nachher.jpg) | −18,9 |
| Infanterie · Feldgrau | 0,75 | [110,4](screenshots/ausbau/feldgrau-vorher.jpg) | [91,5](screenshots/ausbau/feldgrau-nachher.jpg) | −18,9 |
| Gepäck | 0,76 | [110,7](screenshots/ausbau/gepaeck-vorher.jpg) | [94,4](screenshots/ausbau/gepaeck-nachher.jpg) | −16,3 |

## Vergleichsbedingungen

Der Vergleichsstand (`ba6f76970903`)
enthält die Grafik des ersten Prototyps und die erweiterte Messroutine.
Beide macOS-Exporte verwenden Godot 4.8 .NET, Forward+, Metal 4.0, FXAA
und volle 3D-Auflösung. Die [Testaufrufe](Erweiterungen.md#modelle-und-texturen-aus-blender-erneuern)
schalten die Bildbegrenzung aus. Ein reguläres Gefecht im Vordergrund ist
auf 60 FPS begrenzt. Angegeben ist der Median der gemessenen Durchsätze.
Die Differenz entsteht vor dem Runden.

* **Gefecht im Vollbild mit 3456 × 2168 Pixeln.** Drei Läufe je Karte und
  Fassung mit je 46 Bodentrupps zu Beginn, 480 Bildern und 32 Schritten
  in acht Spielsekunden. Gemessen wird ab dem ersten umkämpften Graben.
  In Beaumont-Hamel beginnt die Messung an A in Schritt 911 bzw. 905
  mit bis zu 13 bzw. 15 gleichzeitig sichtbaren Trupps. In Pozières an C
  in Schritt 902 bzw. 893 sind es jeweils bis zu 12. Das höchste P99 der
  neuen Fassung liegt bei 15,95 bzw. 14,93 ms. Durch die kürzeren
  Karten ändern sich Gefechtsverlauf, Geländeausschnitt und Auslastung.
  Die Differenzen beschreiben den gesamten Umbau.
* **Nahaufnahmen mit 2880 × 1800 Pixeln.** Je Fassung und Motiv gab es
  fünf Läufe mit jeweils 60 Bildern Vorlauf und 240 gemessenen Bildern.
  Für die Modelle sind Kamerawinkel, Zoom und Pose vorgegeben.
  Bewegungen laufen mit festem Zeitschritt, die Messung verwendet die
  tatsächlich verstrichene Zeit. Die kontrollierten Aufbauten stehen in
  Beaumont-Hamel, nur die australische Flagge wird in Pozières gezeigt.
  Der geänderte Kartenmaßstab verschiebt Geländedetails im Hintergrund.
* **Streuung.** Die Aufnahmen stammen aus dem ersten vollständigen Lauf
  für jedes Motiv. Die zusätzlichen zwei Nahmessungen je Fassung liefen
  mit wechselnder Reihenfolge. Bei wiederholten Starts schwankt die Bildrate auch
  bei gleicher Kamera. Die einzelnen Werte in der CSV erlauben einen
  Vergleich der Streuung. Bei der Infanterie in Khaki reicht die neue
  Fassung von 82,5 bis 108,9 FPS. Im Median sinkt der Durchsatz hier um
  rund 18 Prozent. Bei Flugzeugen und Artillerie ist der Rückgang in
  der Nahansicht ähnlich. Die Messung trennt die Kosten einzelner
  Modelle und die wechselnde Last auf dem Mac nicht voneinander.
  Der erste Vollbildstart für Pozières im neuen
  Stand erreichte die Zeitgrenze, bevor eine vollständige Messung vorlag.
  Der Ersatzlauf bestätigte die Zielauflösung.

## Prüfung des Ausbaus

Godot prüft 141 Blender-Meshes auf gültige Geometrie,
Farbwerte und Materialkanäle sowie die drei Detailstufen. Für beide HQs
und alle Dorfgebäude gibt es je ein intaktes Modell, drei Stufen mit
Schäden und eine Ruine.
Der Exporttest wählt das HQ auf allen vier Feldern aus und prüft Baugrenzen
und Trümmer. Die Regeltests decken die gemeinsame Lebensleiste,
Bauplätze, den HQ-Schutz und die unterschiedlichen Flaggen in beiden
Spielarten ab. Der Wechseltest deckte in Pozières einen verlorenen
Patrouillenauftrag beim Hauseinsturz auf. Der [Regressionstest](../Checks/Garrison.cs)
prüft den Befehl und die Fortsetzung der Patrouille nach dem Einsturz.

Der geprüfte macOS-Export spielte bei 1024 × 640, 2880 × 1800 und
3456 × 2168 Pixeln je 24 Partien zu Ende. Die 72 automatisierten
Partien decken beide Karten, Spielarten und Seiten sowie alle drei
Schwierigkeitsgrade ab. Auch der Flugtest, die Hausbesetzung, die
Zoomfahrten beider Karten und alle 96 Durchläufe des Wechseltests
bestanden. Die Prüfung der Kasernenausgänge umfasste 962 Standorte
mit jeweils fünf und zehn Trupps.

# Blender-Prototyp · 14. Dezember 2026

Die Bildrate im Vollbild erreichte mit dem Prototyp **66,8 FPS
in Beaumont-Hamel** und **72,4 FPS in Pozières**. In der näheren
Spielansicht bei Zoom 5 sank der Durchsatz um 4,6 Prozent.
Am sichtbarsten sind die Fenster und das Blechdach der Kaserne sowie
die Bohlen und Sandsäcke im Graben. Bei den Figuren fallen vor allem die
zusätzlichen Taschen auf. Das HQ hat sein bisheriges Modell behalten.

Die verlinkten FPS öffnen das zugehörige Bild. Für den direkten Vergleich
mit Schieberegler die [Galerie](Blendervergleich.html?reihe=prototyp) lokal im Browser öffnen.
Die [CSV](screenshots/blender/werte.csv) enthält alle 72 Einzelmessungen.

| Szene | Zoom | Vorher (FPS) | Nachher (FPS) | Differenz (FPS) |
| --- | ---: | ---: | ---: | ---: |
| Beaumont-Hamel | 10 | [67,8](screenshots/blender/beaumont-vorher.jpg) | [66,8](screenshots/blender/beaumont-nachher.jpg) | -1,1 |
| Pozières | 10 | [73,6](screenshots/blender/pozieres-vorher.jpg) | [72,4](screenshots/blender/pozieres-nachher.jpg) | -1,2 |
| Kaserne | 1,08 | [110,2](screenshots/blender/kaserne-vorher.jpg) | [118,5](screenshots/blender/kaserne-nachher.jpg) | +8,4 |
| Schützengraben | 2,45 | [109,6](screenshots/blender/graben-vorher.jpg) | [110,5](screenshots/blender/graben-nachher.jpg) | +0,8 |
| Infanterie | 0,74 | [109,8](screenshots/blender/infanterie-vorher.jpg) | [108,6](screenshots/blender/infanterie-nachher.jpg) | -1,2 |
| Gepäck | 0,73 | [118,1](screenshots/blender/gepaeck-vorher.jpg) | [116,7](screenshots/blender/gepaeck-nachher.jpg) | -1,4 |
| Boden | 2,55 | [111,0](screenshots/blender/boden-vorher.jpg) | [109,6](screenshots/blender/boden-nachher.jpg) | -1,3 |
| Spielansicht | 5 | [102,6](screenshots/blender/spielansicht-vorher.jpg) | [97,9](screenshots/blender/spielansicht-nachher.jpg) | -4,7 |

## Messung auf dem M2 Pro

Beide Fassungen liefen als macOS-Release in Godot 4.8 .NET mit Metal 4.0,
Forward+, FXAA und voller 3D-Auflösung. Der Vergleichsstand (`b616968eb18b`)
ergänzt die Messung am bisherigen Renderer. Die
[Startbefehle](Erweiterungen.md#modelle-und-texturen-aus-blender-erneuern)
schalten die Bildbegrenzung für den Test aus. Ein reguläres laufendes
Gefecht im Vordergrund ist auf 60 FPS begrenzt.

* **Vollbild mit 3456 × 2168 Pixeln.** Die ersten beiden Zeilen zeigen
  den ersten umkämpften Graben in der Grabenherrschaft. In beiden
  Fassungen starteten 46 Bodentrupps. In Beaumont-Hamel waren bis zu 13
  gleichzeitig im Bild, in Pozières bis zu 12. Je Lauf wurden über
  acht Spielsekunden 480 Bilder mit 32 Simulationsschritten gemessen.
  Das höchste P99 der drei Läufe mit der neuen Grafik lag bei
  16,02 bzw. 14,78 ms.
* **Fenster mit 2880 × 1800 Pixeln.** Die übrigen sechs Zeilen zeigen
  feste Kameras in Beaumont-Hamel mit drei Infanterietrupps, einer
  Kaserne und ausgeblendeter Bedienleiste. Die Figuren sind animiert.
  Die Schlachtsimulation steht. Jede Ansicht hat 60 Bilder Vorlauf
  und 240 gemessene Bilder.
* **Auswertung.** Die reale Zeit zwischen fertigen Bildern bestimmt
  den Durchsatz. Die Tabelle zeigt je Motiv den Median der jeweils gemessenen
  Durchsätze. Die Differenzen sind vor dem Runden berechnet.
  Die beiden Fassungen liefen abwechselnd zuerst. Die Gefechte wurden
  dreimal pro Fassung gemessen, die kleineren Ansichten fünfmal.
  Die verkleinerten Aufnahmen stammen aus dem ersten Durchgang.
  Speichern und Verkleinern der Bilder fließen nicht in die Messung ein.
  Andere Kamerapositionen und Last auf dem Mac können die Werte ändern.

Im dritten Durchlauf fielen mehrere Werte der neuen Fassung ab. Die
Spielansicht bei Zoom 5 erreichte einmal nur 80,9 FPS. Deshalb liefen
für alle sechs festen Ansichten zwei zusätzliche Vergleiche je Fassung.
Die Spielansicht erreichte dabei 97,8 und 98,3 FPS. Die Ursache des
Einbruchs ist offen. Der Median berücksichtigt alle fünf Durchläufe.

Die Prüfung im Export umfasst alle 24 Modellvarianten und die drei
Materialbilder mit ihren verkleinerten Auflösungen. Die intakte Kaserne
hat je nach Zoom 2.788, 5.800 oder 11.940 Dreiecke. Alle Schadensstufen
bleiben innerhalb eines Feldes. Beim Bildreview war das Seitenzeichen
der Kaserne durch das Vordach verdeckt. Es sitzt jetzt an der Vorderkante.
Die Kontrollbilder zeigen beide Seiten und alle fünf Schadensstufen.

Die automatische Abnahme bei 1024 × 640, 2880 × 1800 und 3456 × 2168
lieferte identische Protokolle wie vor dem Grafikumbau. Beide Karten
bestanden die Zoomfahrten bei 10 und 25. Auch die Standardprüfung,
`--kasernen`, `--wechsel 12` und `--eingriffe 10` blieben unverändert.

## Aufnahmen aus dem Spiel

| Vorher | Mit Blender-Modellen und Texturen |
| --- | --- |
| ![Kaserne vorher](screenshots/blender/kaserne-vorher.jpg) | ![Kaserne nachher](screenshots/blender/kaserne-nachher.jpg) |
| Kaserne · 110,2 FPS | Kaserne · 118,5 FPS |
| ![Schützengraben vorher](screenshots/blender/graben-vorher.jpg) | ![Schützengraben nachher](screenshots/blender/graben-nachher.jpg) |
| Schützengraben · 109,6 FPS | Schützengraben · 110,5 FPS |
| ![Infanterie vorher](screenshots/blender/infanterie-vorher.jpg) | ![Infanterie nachher](screenshots/blender/infanterie-nachher.jpg) |
| Infanterie · 109,8 FPS | Infanterie · 108,6 FPS |
| ![Gepäck vorher](screenshots/blender/gepaeck-vorher.jpg) | ![Gepäck nachher](screenshots/blender/gepaeck-nachher.jpg) |
| Gepäck · 118,1 FPS | Gepäck · 116,7 FPS |
| ![Boden vorher](screenshots/blender/boden-vorher.jpg) | ![Boden nachher](screenshots/blender/boden-nachher.jpg) |
| Boden · 111,0 FPS | Boden · 109,6 FPS |
| ![Spielansicht vorher](screenshots/blender/spielansicht-vorher.jpg) | ![Spielansicht nachher](screenshots/blender/spielansicht-nachher.jpg) |
| Spielansicht · 102,6 FPS | Spielansicht · 97,9 FPS |
| ![Beaumont-Hamel vorher](screenshots/blender/beaumont-vorher.jpg) | ![Beaumont-Hamel nachher](screenshots/blender/beaumont-nachher.jpg) |
| Beaumont-Hamel · 67,8 FPS | Beaumont-Hamel · 66,8 FPS |
| ![Pozières vorher](screenshots/blender/pozieres-vorher.jpg) | ![Pozières nachher](screenshots/blender/pozieres-nachher.jpg) |
| Pozières · 73,6 FPS | Pozières · 72,4 FPS |

# Ausrücken aus der Kaserne · 14. Dezember 2026

Auf dem M2 Pro bestand der signierte macOS-Export die automatische
Abnahme bei 1024 × 640, 2880 × 1800 und im Vollbild bei 3456 × 2168.
Die Übung in Beaumont-Hamel prüft die Kaserne am eroberten Punkt A.
Fünf Infanterietrupps verteidigen den Ort. Nach der Umstellung während
der nächsten Ausbildung geht nur der neue Scharfschütze in den Graben.
Die Tests am HQ prüfen auf beiden Karten und Seiten die Wahl per Klick
und G sowie die erneute Auswahl. Die 24 Partien je Größe endeten jeweils
mit denselben Ergebnissen.

Der [Test mit `--kasernen`](Erweiterungen.md#prüfen-auf-macos) bestand
für 962 Kombinationen aus Karte, Modus, Seite und Standort mit je fünf
und zehn Infanterietrupps. In diesen 1.924 Bestellungen ohne Gegner
ging kein Trupp in den Graben oder hinter die eigene Linie. Alle
Ausgänge waren am Ende frei. Beim Review fielen Umwege über Leitern
und blockierte Durchgänge auf. Die Wegsuche bleibt jetzt im Umkreis
der Kaserne. An Engstellen belegen die Trupps äußere Plätze zuerst.

Die Standardprüfung, `--wechsel 12` mit 16.779 Eingaben in 83.834
Schritten und `--eingriffe 10` bestanden. In den 1.140 Vergleichspartien
aus `--liga 25`, `--spiegel 50` und `--autonomie 20` änderte sich gegenüber
dem Stand nach #14 einmal der Sieger. In Beaumont-Hamel gewann Gold das
HQ-Gefecht mit Startwert 1918 auf Schwer gegen Leicht. Damit sind es
93 von 100 Siegen in dieser Paarung. Mit der bisherigen Grabenwahl
für alle Kasernen waren die Protokolle aller drei Serien wieder identisch.

# Große Gefechte im Vollbild · 14. Dezember 2026

Auf dem M2 Pro sank die Bildzeit bei **3456 × 2168** in Beaumont-Hamel
von **22,94 auf 15,05 ms** und in Pozières von **20,99 auf 13,85 ms**
(Median der drei Mediane). Das P99 lag nach der Änderung in allen sechs
Vollbildläufen unter dem Budget von 16,67 ms für 60 Bilder pro Sekunde.
Das höchste P99 erreichte Beaumont-Hamel im zweiten Lauf mit 16,11 ms.
Das sind Stichproben auf einem Gerät bei fester Kamera. Einzelne längere
Bilder, andere Ansichten und Last durch weitere Programme bleiben möglich.

Die vier Startbefehle aus dem Issue liefen zusätzlich einmal mit
normaler Spieluhr. Im Vollbild ergaben sich **15,10 / 15,90 / 16,11 ms**
in Beaumont-Hamel und **13,77 / 14,43 / 15,38 ms** in Pozières
(Median / P95 / P99). Im Fenster mit 2880 × 1800 waren es
10,89 / 11,44 / 11,92 und 9,95 / 10,32 / 10,54 ms. Wegen des
unterschiedlichen Durchsatzes fallen bei 480 Bildern im Vollbild 29 bzw. 27
und im Fenster 20 bzw. 19 Simulationsschritte an.

## Messaufbau für #14

Mac mit Apple M2 Pro, Godot 4.8 .NET, Metal 4.0, Forward+, macOS-Release.
Der Vergleichsstand (`7421f2a090c1`)
enthält das Relief aus #13, die Startkontrolle und die Messinstrumente.
Die [Testbefehle](Erweiterungen.md#bildzeiten-vergleichen) starten die
App für jede Probe neu. Die Bildrate ist für den Durchsatztest unbegrenzt.

Die Kamera bleibt bei Zoom 10 auf dem ersten umkämpften Abschnitt.
Startwert 1916, Grabenherrschaft, Spielerseite Blau mit Autonomiestufe 4,
Gegner Schwer. Beide Seiten stellen zusammen 46 Bodentrupps auf. Nach
55 Bildern Vorlauf folgen in Beaumont-Hamel die Schritte 911 bis 943
über Graben A, in Pozières 902 bis 934 über Graben C. Höchstens 13 bzw.
12 Trupps sind gleichzeitig im Bild. `--vergleich` spielt in 480 Bildern
immer acht Spielsekunden ab. Damit decken langsamere und schnellere
Durchläufe die gleiche Phase des Gefechts ab. Die Bildzeiten stammen
aus den Abständen zwischen den `FramePostDraw`-Signalen.

**Median / P95 / P99 pro Lauf in ms**. Die Perzentile beziehen sich
auf die Positionen 456 und 476 der 480 sortierten Bildzeiten. Der
Median ist das Mittel der beiden mittleren Werte.

| Karte und Ausgabe | Stand | Lauf 1 | Lauf 2 | Lauf 3 |
| --- | --- | --- | --- | --- |
| Beaumont-Hamel · 2880 × 1800 | vorher | 17,09 / 18,02 / 18,38 | 17,14 / 17,88 / 18,23 | 17,15 / 17,92 / 18,17 |
| Beaumont-Hamel · 2880 × 1800 | nachher | 11,05 / 11,67 / 11,92 | 11,02 / 11,57 / 11,72 | 11,04 / 11,57 / 11,76 |
| Pozières · 2880 × 1800 | vorher | 15,59 / 16,43 / 17,06 | 15,62 / 16,34 / 16,65 | 15,73 / 16,36 / 16,93 |
| Pozières · 2880 × 1800 | nachher | 10,22 / 10,98 / 11,47 | 10,08 / 10,53 / 10,84 | 10,11 / 10,57 / 10,84 |
| Beaumont-Hamel · 3456 × 2168 | vorher | 22,97 / 24,12 / 24,53 | 22,93 / 24,11 / 24,52 | 22,94 / 24,25 / 24,82 |
| Beaumont-Hamel · 3456 × 2168 | nachher | 15,05 / 15,78 / 16,06 | 15,08 / 15,76 / 16,11 | 15,05 / 15,84 / 16,09 |
| Pozières · 3456 × 2168 | vorher | 20,98 / 22,05 / 22,24 | 21,00 / 22,07 / 22,25 | 20,99 / 22,05 / 22,25 |
| Pozières · 3456 × 2168 | nachher | 13,83 / 14,56 / 14,71 | 13,92 / 14,64 / 14,88 | 13,85 / 14,59 / 14,88 |

### CPU, GPU und Simulation

Für jede Spalte steht der mittlere der drei Laufwerte in ms pro Bild,
**vorher → nachher**. Die Prozesszeit zählt alle CPU-Threads der App.
Die Rendererzeit auf der CPU und die GPU-Zeit sind die von Godot
gemeldeten Mittelwerte für den Spiel-Viewport. Die Zeiten überlappen
sich. Die letzte Spalte betrachtet nur die 32 Bilder je Lauf, in denen
die Simulation fortschaltet.

| Karte und Ausgabe | CPU Prozess | CPU Renderer | GPU | P95 mit Schritt |
| --- | --- | --- | --- | --- |
| Beaumont-Hamel · 2880 × 1800 | 5,52 → 5,57 | 0,43 → 0,40 | 16,81 → 10,82 | 17,78 → 11,57 |
| Pozières · 2880 × 1800 | 5,40 → 5,42 | 0,43 → 0,39 | 15,40 → 9,89 | 16,21 → 10,53 |
| Beaumont-Hamel · 3456 × 2168 | 6,80 → 5,15 | 0,43 → 0,38 | 22,47 → 14,71 | 23,79 → 15,61 |
| Pozières · 3456 × 2168 | 6,40 → 4,81 | 0,42 → 0,35 | 20,70 → 13,56 | 21,94 → 14,60 |

### Anteil der Effekte

Für beide Stände je ein zusätzlicher Lauf pro Variante bei 3456 × 2168.
Die Skripte und Schalter gehören jeweils zum getesteten Stand.
Die Variante ohne Kantenglättung heißt im alten Stand `--ohne=msaa`
und im neuen `--ohne=aa`.
Die erste Zeile zeigt die vollständige Szene. Jede weitere Zeile
verändert gegenüber diesem Aufbau genau einen Teil der Darstellung.
Pro Spalte stehen **Bildzeit im Median / CPU im Mittel / GPU im Mittel**
in ms. Die Differenzen hängen von Verdeckung und gemeinsamen Renderpässen
ab und lassen sich nicht summieren.

| Darstellung | Beaumont-Hamel alt | Beaumont-Hamel neu | Pozières alt | Pozières neu |
| --- | --- | --- | --- | --- |
| Alle Effekte aktiv | 22,94 / 6,59 / 22,50 | 15,07 / 5,18 / 14,73 | 20,98 / 6,27 / 20,68 | 13,86 / 4,78 / 13,56 |
| Ohne Vegetation | 21,05 / 6,20 / 20,52 | 13,86 / 4,84 / 13,51 | 19,94 / 6,01 / 19,63 | 13,18 / 4,81 / 12,88 |
| Einfaches Bodenmaterial | 15,38 / 5,22 / 14,92 | 11,61 / 4,95 / 11,29 | 13,51 / 4,77 / 13,14 | 10,59 / 4,73 / 10,32 |
| Ohne Sonnenschatten | 20,51 / 6,11 / 20,08 | 13,26 / 5,02 / 12,88 | 18,78 / 5,69 / 18,47 | 12,24 / 4,73 / 11,93 |
| Ohne Umgebungsverdeckung | 17,69 / 5,44 / 17,25 | 12,28 / 4,81 / 11,91 | 15,91 / 5,02 / 15,59 | 11,12 / 4,71 / 10,79 |
| Ohne Kantenglättung | 18,87 / 5,69 / 18,36 | 14,04 / 4,98 / 13,68 | 17,07 / 5,38 / 16,77 | 13,00 / 4,81 / 12,66 |

Im alten Stand spart das einfache Bodenmaterial bei gleichem Höhenfeld rund 7,5 ms
GPU-Zeit. Die Umgebungsverdeckung kostet hier etwa 5 ms, die zweifache
Kantenglättung etwa 4 ms. Die Unterschiede bei den Sonnenschatten liegen
bei etwa 2,2 bis 2,4 ms und bei der Vegetation bei 1 bis 2 ms.

Mit dem neuen Stand beträgt der Unterschied beim Bodenmaterial noch
3,2 bis 3,4 ms GPU-Zeit, bei der Umgebungsverdeckung rund 2,8 ms und
bei der Kantenglättung rund 1 ms.

Die hohe GPU-Zeit gab den Ausschlag, zuerst das Bodenmaterial und
die bildschirmfüllenden Effekte zu überarbeiten. Die [Dokumentation zum Gelände](Gelaende.md)
beschreibt die verwendeten Detailstufen. Das Höhenfeld, die Texturauflösung
und die Sonnenschatten bleiben erhalten. Breite Muster entstehen an den
Geländepunkten, feinere Muster aus einem gemeinsamen Rauschfeld. Unter
den blickdichten Leisten entfallen teure Materialabfragen. Gräser und
Rauch wechseln ihre Detailstufen mit fließenden Übergängen. Ab vier
Millionen Bildpunkten nutzt die App FXAA und eine niedrigere Stufe
der Umgebungsverdeckung.
Bei allen geprüften Größen blieb der 3D-Auflösungsfaktor bei 1.

## Vollbild und Bedienung

Bei einem wiederholten Start blieb das Fenster trotz Vollbildmeldung
zwölf Sekunden bei 1280 × 800. Eine Anforderung des Fenstermodus
brachte es in einem zweiten Versuch direkt auf 3456 × 2168. Bleibt
es dagegen im Fenster, schaltet der Test mit F11 zurück. In beiden
Fällen muss die Größe eine Sekunde stabil bleiben. Warum macOS den ersten Wechsel
gelegentlich verzögert, bleibt offen. Der Bildschirm meldet 3456 × 2234,
die sichere Fläche 3456 × 2170. Die tatsächlich ausgelesenen Bilder
messen 3456 × 2168 im Vollbild und 2880 × 1800 im Fenster.

Von je 24 Starts für Vergleich und Effekte brauchten im alten Stand vier
und im neuen Stand 14 den zweiten Anlauf. Die Verzögerung trat
vor Beginn der Zeitmessung auf. Jede Messung bestätigte die
vorgesehene Ausgabegröße. Ein separater Fotolauf in Pozières erreichte
die interne Grenze von 60 Sekunden. Seine gepufferte Messzeile wurde
verworfen und die Aufnahme wiederholt. Die App meldet den Erfolg jetzt
erst nach der letzten Aufnahme und Bildprüfung. Auch der Auswerter lehnt
die Ausgabe eines abgebrochenen Laufs ab.

Mit `--zeitlimit 1` beendete das Skript einen echten Testprozess nach einer
Sekunde mit einer Fehlermeldung. Sechs [Regressionstests](../Checks/test_front.py)
prüfen u. a. ausbleibende Messungen, eine Zeitüberschreitung mit gepufferter
Ausgabe sowie 1280 × 800 und 3456 × 1922. Die zweite falsche Größe war in
dieser Serie nur als synthetischer Testfall nötig.

- Der macOS-Release bestand `codesign --verify --deep --strict`.
  Die Bedienprüfung lief bei 1024 × 640, 2880 × 1800 und 3456 × 2168
  durch. Jeweils 24 Partien ergaben identische Ausgänge. Geprüft wurden
  unter anderem Übung, Gruppen, Marsch, Stellungen, Autonomie mit
  F2, 0 und J, Kameradrehung sowie die Auswahl auf der Karte.
  Mit eingeklappter Liste blieb der linke Bildstreifen auf beiden
  Karten vollständig sichtbar.
- F11 wechselte im Menü und in der Pause zwischen 1024 × 640 und
  Vollbild. Die Pause hielt die Spieluhr an, nach dem Fortsetzen ergab
  eine Spielsekunde wieder vier Schritte. Die App ließ sich im Vollbild
  sowohl aus dem Menü als auch aus der Pause beenden.
- In der Übung mit ruhender Kamera bei 2880 × 1800 lag die Bildrate in
  beiden Übersichten bei 29,9 Bildern/s, bei Zoom 10 über den HQs bei
  30,2 bzw. 30,0 und in der Pause jeweils bei 12,2. Hier war die
  Bildratenbegrenzung des normalen Spiels aktiv.
- Die Protokolle von `1916`, `--wechsel 12`, `--eingriffe 10`, `--liga 25`,
  `--autonomie 20` und `--spiegel 50` stimmen bytegenau mit den früheren
  Ausgaben aus #13 bzw. #12 überein. Das schließt die Prüfungen von
  Befehlsvorrang, Sichtregeln und 16.787 Eingaben im Wechseltest ein.

## Bildvergleich bei 3456 × 2168

Die Links zeigen verkleinerte Aufnahmen der Grabenherrschaft. In der
Übersicht beträgt die vertikale Bildspanne 64,1 bzw. 63,4 Felder.
Die letzte Spalte zeigt das größere Gefecht bei Zoom 10 mit den Bedienleisten.

| Karte | Zoom 2 | Zoom 5 | Zoom 10 | Übersicht | Gefecht |
| --- | --- | --- | --- | --- | --- |
| Beaumont-Hamel | [alt](screenshots/vollbild/beaumont-vorher-2.jpg) → [neu](screenshots/vollbild/beaumont-nachher-2.jpg) | [alt](screenshots/vollbild/beaumont-vorher-5.jpg) → [neu](screenshots/vollbild/beaumont-nachher-5.jpg) | [alt](screenshots/vollbild/beaumont-vorher-10.jpg) → [neu](screenshots/vollbild/beaumont-nachher-10.jpg) | [alt](screenshots/vollbild/beaumont-vorher-karte.jpg) → [neu](screenshots/vollbild/beaumont-nachher-karte.jpg) | [alt](screenshots/vollbild/beaumont-vorher-front.jpg) → [neu](screenshots/vollbild/beaumont-nachher-front.jpg) |
| Pozières | [alt](screenshots/vollbild/pozieres-vorher-2.jpg) → [neu](screenshots/vollbild/pozieres-nachher-2.jpg) | [alt](screenshots/vollbild/pozieres-vorher-5.jpg) → [neu](screenshots/vollbild/pozieres-nachher-5.jpg) | [alt](screenshots/vollbild/pozieres-vorher-10.jpg) → [neu](screenshots/vollbild/pozieres-nachher-10.jpg) | [alt](screenshots/vollbild/pozieres-vorher-karte.jpg) → [neu](screenshots/vollbild/pozieres-nachher-karte.jpg) | [alt](screenshots/vollbild/pozieres-vorher-front.jpg) → [neu](screenshots/vollbild/pozieres-nachher-front.jpg) |

Bei Zoom 2 und 5 bleiben Oberflächen und einzelne Grashalme erkennbar.
Bei Zoom 10 ist das Gras dünner. Die weichen Schatten an Bodenkontakten
sind dezenter. FXAA glättet auf den großen Flächen auch einzelne feine
Kanten der Modelle. Auswahlringe, Markierungen, Grabenränder und die
Kartenkontur bleiben lesbar. Die Schrift wird separat gezeichnet.

Beim Drehen, Verschieben und Zoomen über die beiden Grasgrenzen
zeichnete `--zoomfahrt` je 17 Bilder auf. Der quadratische Mittelwert
der Pixeldifferenzen des Bildpaars am Übergang lag nahe beim Median
aller 16 benachbarten Paare. Die Differenzen beziehen sich auf die
auf 960 Pixel Breite verkleinerten Bilder und enthalten auch die
Kamerabewegung. In den drei Aufnahmen je Wechsel war kein abrupter
Wechsel der Grasfläche erkennbar.

| Übergang | Beaumont-Hamel am Wechsel / Median | Pozières am Wechsel / Median |
| --- | --- | --- |
| Zoom 10 | 12,40 / 12,41 | 13,53 / 13,29 |
| Zoom 25 | 7,98 / 7,98 | 8,88 / 8,87 |

Bei 2880 × 1800 deckte die kürzere Stichprobe zusätzlich das HQ-Gefecht
ab. Über beide Orte und Spielweisen lag das P95 im Marsch bei Zoom 10
vorher zwischen 14,95 und 15,85 ms und nachher zwischen 10,42 und
10,85 ms (jeweils 180 Bilder).

# Höhenprofile · 14. Dezember 2026

[Belege, Messwerte, Rechte und Grenzen der Rekonstruktion](Hoehenprofile.md)
für #13.

## Grafikvergleich

Release der macOS-App auf dem M2 Pro, Godot 4.8 .NET, Metal 4.0,
Forward+, 2880 × 1800. `--benchmark --macbook --kompakt --aufnahme=…`
jeweils mit und ohne `--pozieres` und `--graeben`. Ein Durchlauf pro
Variante vor und nach der Umstellung, pro Ansicht 20 Bilder Vorlauf,
dann 60 Bilder im Stand bzw. 180 im Marsch. Jede Zelle enthält
**Median / P95 in ms** vor → nach der Änderung. Die Übersicht entspricht
Zoom 63,9 bzw. 63,2. Der Marsch läuft bei Zoom 10.

| Karte und Modus | Übersicht | 10 | 5 | 2 | Marsch |
| --- | --- | --- | --- | --- | --- |
| Beaumont-Hamel · HQ | 16,24 / 16,33 → 16,52 / 16,69 | 14,52 / 14,65 → 14,65 / 15,27 | 12,96 / 13,00 → 13,16 / 13,29 | 12,28 / 12,76 → 12,31 / 12,79 | 14,87 / 14,98 → 14,79 / 15,28 |
| Beaumont-Hamel · Gräben | 16,39 / 16,46 → 16,71 / 16,83 | 14,59 / 14,64 → 14,93 / 15,26 | 13,03 / 13,06 → 13,29 / 13,37 | 12,20 / 12,79 → 12,44 / 12,75 | 14,94 / 15,05 → 14,86 / 14,95 |
| Pozières · HQ | 16,94 / 17,07 → 17,07 / 17,15 | 14,78 / 14,82 → 14,98 / 15,03 | 13,87 / 13,95 → 13,84 / 13,91 | 11,77 / 11,81 → 11,90 / 11,93 | 15,02 / 15,23 → 15,32 / 15,78 |
| Pozières · Gräben | 17,11 / 17,19 → 17,29 / 17,51 | 14,83 / 14,90 → 15,05 / 15,09 | 13,93 / 13,96 → 13,91 / 14,16 | 11,76 / 11,79 → 11,90 / 11,93 | 15,05 / 15,28 → 15,37 / 15,85 |

Die kurzen Stichproben zeigen bei Zoom 10 und im Marsch weiterhin
Bildzeiten unter 16,67 ms im 95. Perzentil. In der Übersicht wird dieser
Wert teils überschritten. Der separate Fronttest prüft größere Gefechte.

Die Vergleichsbilder zeigen den Grabenmodus aus demselben Blickwinkel
in der Reihenfolge **vorher → nachher**. Die Links führen zu verkleinerten
Spielaufnahmen. Die zusätzlichen Ansichten bei Zoom 10 zeigen die
[Y-Schlucht](screenshots/relief/beaumont-profil.jpg) und die
[Dorfstraße](screenshots/relief/pozieres-profil.jpg) ohne Bedienleiste.

| Ort | Nahansicht | Zoom 5 | Spielhöhe | Übersicht |
| --- | --- | --- | --- | --- |
| Beaumont-Hamel | [alt](screenshots/relief/beaumont-vorher-2.jpg) → [neu](screenshots/relief/beaumont-nachher-2.jpg) | [alt](screenshots/relief/beaumont-vorher-5.jpg) → [neu](screenshots/relief/beaumont-nachher-5.jpg) | [alt](screenshots/relief/beaumont-vorher-10.jpg) → [neu](screenshots/relief/beaumont-nachher-10.jpg) | [alt](screenshots/relief/beaumont-vorher-karte.jpg) → [neu](screenshots/relief/beaumont-nachher-karte.jpg) |
| Pozières | [alt](screenshots/relief/pozieres-vorher-2.jpg) → [neu](screenshots/relief/pozieres-nachher-2.jpg) | [alt](screenshots/relief/pozieres-vorher-5.jpg) → [neu](screenshots/relief/pozieres-nachher-5.jpg) | [alt](screenshots/relief/pozieres-vorher-10.jpg) → [neu](screenshots/relief/pozieres-nachher-10.jpg) | [alt](screenshots/relief/pozieres-vorher-karte.jpg) → [neu](screenshots/relief/pozieres-nachher-karte.jpg) |

- In Beaumont-Hamel fällt der Boden hinter der helleren Kuppe zur
  verzweigten Senke ab. Die Nahansicht zeigt die Standfläche im Gras.
  In der ersten Fassung entstanden an schrägen Ufern einzelne Spitzen.
  Das gemeinsame Böschungsprofil beseitigt sie auch zwischen den Feldmitten.
- In Pozières folgen die Fahrspuren dem wechselnden Anstieg. Am Übergang
  von der Fassade zur Straße ist kein Spalt unter dem Sockel zu sehen.
  Die Übersicht zeigt die Wölbung der Karte auch an der Sichtgrenze.
- In beiden Varianten bleiben die Grabenränder bei Zoom 5 durchgängig.
  In der gedrehten Übersicht schnitt der untere Bildrand anfangs Teile
  der Karte ab. Die Kamera berücksichtigt jetzt die Höhenspanne.

## Zuordnung und Bedienung

- `Checks -- 1916` prüft die Interpolation in 80 Rasterrechtecken und
  die Wege zu allen drei Abschnitten von beiden Startseiten und zurück.
  Alle 18 Zugänge an A, B und C lassen sich von beiden Seiten in einem
  Schritt betreten und verlassen.
- Im Export stimmen die Höhen aller Feldmitten mit dem Spielkern überein.
  Bei fünf Ansichten je Variante folgten 52.800 erfolgreiche Klicktests
  auf projizierte Feldmitten und 8.960 auf die Ecken des Baurasters.
  Die Uferprüfung tastet die Böschungen alle Achtelfelder ab.
- `--abnahme --klein` bestand mit Übung, Drehung in 45°-Schritten,
  Draufsicht, Bewegungs- und Stellungsbefehlen und 24 Partien auf
  beiden Seiten. `--wechsel 12` bestand mit 96 Durchläufen. Bei
  `--eingriffe 10` stimmt die gesamte Ausgabe der 960 Partien mit
  dem Stand vor der Umstellung überein.

# Spieltests zur Grabenherrschaft · 14. Dezember 2026

Auf Wunsch des Auftraggebers entfällt am 14. Dezember 2026 für
#12 die Anforderung,
Testpersonen einzubeziehen. Alle Ergebnisse stammen aus der Simulation
und dem Eingabetest am Mac. Zur Orientierung unter Zeitdruck gibt es
keine menschlichen Beobachtungen. Die [lokale Aufzeichnung](Spieltest.md)
ist optional und trennt interaktive von automatisierten Partien.

## Wie oft brauchen neue Trupps einen Auftrag?

`--eingriffe 10` spielt 960 Partien mit Startwerten von 1916 bis 1925.
Pro Zeile und Spalte zählen die **Siege der Spielerseite** in 40 Partien
auf beiden Karten und Startseiten. Stets werden eine Kaserne und 16 Trupps
bestellt. Die Starttrupps bekommen A, B und C in der Reihenfolge ihrer
Nummern. Danach erhält im ersten Durchlauf alle 20 Sekunden bis Sekunde 140
der jüngste noch nicht beauftragte Neuzugang ein Ziel. Im zweiten Durchlauf
bekommt jeder Neuzugang sofort einen Auftrag. Beide Folgen wiederholen
A, B, C ohne Rücksicht auf den Besitz.

| Vorgabe | Leicht, alle 20 s / jeder | Normal, alle 20 s / jeder | Schwer, alle 20 s / jeder |
| --- | ---: | ---: | ---: |
| Manuell | 0 / 40 | 0 / 10 | 0 / 3 |
| Schutz | 0 / 40 | 0 / 10 | 0 / 3 |
| Unterstützt | 0 / 40 | 0 / 10 | 0 / 3 |
| Eigenständig | 40 / 40 | 11 / 13 | 0 / 7 |

Auf den Stufen 1 bis 3 bleibt ein Teil der Verstärkung ohne Grabenauftrag,
wenn nur alle 20 Sekunden ein Trupp ein Ziel erhält. Die Einweisung und
Pause erklären daher abhängig von der Vorgabe, wer die Ziele neuer Trupps
wählt. Auf Stufe 4 bleiben Bau und Ausbildung in der Hand des Spielers.
Die drei Gegnerstufen unterscheiden sich in beiden Versuchen mit Stufe 4.
Zielbewertung, Nachschubplanung, Sicht, Kosten und Einheitenwerte blieben
unverändert. Gleich viele Siege belegen kein identisches Verhalten. Gegen
Leicht bei sofortigen Aufträgen gab es auf Stufe 1 zwölf Übernahmen,
auf Stufe 2 und 3 je dreißig.

Die Simulation bestätigte 13.884 von 13.895 direkten Aufträgen. Elfmal
war kein Platz frei und der bisherige Auftrag blieb erhalten. Kein gültiger
Einnahmeauftrag eines überlebenden Trupps ging vor der Kontrolle des Ziels
verloren. Die folgenden Einzelpartien verwenden Startwert 1916, Normal,
Stufe 3 und 19 direkte Aufträge. Punkte jeweils eigene zu gegnerischen.

| Ort und Seite | Erste Einnahme / erste eigene, s | Übernahmen | A | B | C |
| --- | ---: | ---: | --- | --- | --- |
| Beaumont-Hamel, Alliierte | 65,75 / 65,75 | 0 | 107 zu 0 | 97 zu 0 | 98 zu 0 |
| Beaumont-Hamel, Deutsches Reich | 74 / 74,75 | 3 | 34 zu 82 | 0 zu 136 | 52 zu 83 |
| Pozières, Alliierte | 27,25 / 27,25 | 4 | 60 zu 73 | 37 zu 92 | 47 zu 135 |
| Pozières, Deutsches Reich | 27,25 / 57,25 | 2 | 76 zu 83 | 120 zu 29 | 0 zu 189 |

## Automatisierte Gegenprobe

Die Standardprüfung mit Startwert 1916 und `--wechsel 12` bestanden
(96 Läufe, 16.787 Eingaben, 83.875 Schritte). Alle 1.140 Vergleichspartien
endeten vor der Diagnosegrenze, ohne Unentschieden. Startwert jeweils ab 1916.

| `--liga 25`, Siege des ersten Profils | HQ | Grabenherrschaft |
| --- | ---: | ---: |
| Normal gegen Leicht | 93/100 | 100/100 |
| Schwer gegen Leicht | 92/100 | 100/100 |
| Schwer gegen Normal | 100/100 | 62/100 |

| Ort | `--spiegel 50`, alliierte Siege Leicht / Normal / Schwer | `--autonomie 20`, Siege des Computers als Alliierte | Als Deutsches Reich |
| --- | --- | --- | --- |
| Beaumont-Hamel | 23 / 31 / 31 | 0 / 9 / 20 | 0 / 9 / 20 |
| Pozières | 23 / 23 / 27 | 0 / 7 / 20 | 0 / 11 / 20 |

Bei der festen Eröffnung mit 16 bestellten Trupps und Stufe 4 gewinnt Normal
36 von 80 Partien. In Pozières trennen die Startseiten vier Siege bei
je 20 Versuchen. Leicht gewinnt keine der 80 Partien, Schwer alle 80.
Das beschreibt genau diese Eröffnung. Die größere frühere Serie folgt unten.

Der signierte Universal-Export auf M2 Pro mit Metal 4.0 bestand
`--abnahme --klein` bei 1024 × 640 einschließlich Übung und 24 Partien.
Die Kopfleiste kennzeichnet eine eigene Stufe auch bei eingeklappter
Liste. F2 zeigt, wie viele Ausnahmen 0 entfernt und wie viele Trupps J
freigibt. In vier gemischten Auswahlen blieben bei J der Auftrag für B
und alle drei Ausnahmen erhalten. 0 entfernte die Ausnahmen und ließ
den Auftrag bestehen. Es gab keinen übergangenen gültigen Befehl.

`--spieltest` lieferte zwölf vollständige Grabenprotokolle und vier
getrennte Neustarts. Die Auswertung bestätigte alle Punktestände aus
den Besitzfolgen. Zwei Beispiele aus dem Eingabetest gegen Leicht mit
einer Kaserne und acht Bestellungen, jeweils eigene zu gegnerischen Punkten.

| Spielerseite | Erste Einnahme / erste eigene, s | Übernahmen | A | B | C |
| --- | ---: | ---: | --- | --- | --- |
| Beaumont-Hamel, Alliierte | 50,75 / 50,75 | 0 | 100 zu 0 | 107 zu 0 | 94 zu 0 |
| Pozières, Deutsches Reich | 27,25 / 50,00 | 1 | 106 zu 0 | 101 zu 0 | 93 zu 35 |

---

# Abnahme von Grabenherrschaft, Autonomie und Gelände am 14. Dezember 2026

Geprüft wurde der Stand auf `codex/realismus-ki-autonomie` mit Godot
4.8 .NET, dem SDK 10.0.405 und .NET 10.0.16. Der MacBook Pro mit
Apple M2 Pro lief unter macOS 27.2.1 mit Metal 4.0 und Forward+.
Der lokale Release-Export liegt in `build/realismus/Redoubt.app`.
`codesign --verify --deep --strict` bestand. Die App enthält arm64 und
x86_64. Die tatsächliche Ausführung wurde auf Apple Silicon geprüft.
Der [Leitfaden](Erweiterungen.md#prüfen-auf-macos) enthält die Befehle
zum Nachstellen mit einem frischen Export.

## Spielkern und Befehlsvorrang

Die Standardprüfung `dotnet run -c Release --project Checks -- 1916`
bestand. Geprüft wurden unter anderem die Wege zu den sechs neuen
Grabenabschnitten, die beidseitigen Zugänge aller 18 Ausstiege und der
Schutz der Hauptquartiere. [Control.cs](../Checks/Control.cs) prüft
den Abbruch nach 39 von 40 Schritten, die Rückeroberung, die Wertung
nach Abzug, den Gleichstand und unveränderliche Zwischenstände.
[Autonomy.cs](../Checks/Autonomy.cs) prüft unter anderem die vier Stufen,
die Ausnahmen, abgelehnte Befehle, den Rückzug und die Verteidigung
des eigenen HQ bei gebundenen Trupps.

Mit `--wechsel 60` wurden auf beiden Karten, beiden Seiten und in beiden
Siegmodi 480 Läufe mit 84.376 Eingaben und 421.649 Simulationsschritten
geprüft. Der Test mischt Aufträge an wechselnde Gruppen mit Änderungen
der Vorgabe, Ausnahmen und Freigaben. Kein erteilter Halt und keine
explizit gehaltene Stellung wurden automatisch aufgehoben. Die Dauer
dieser Prüfung ist auf fünf Spielminuten pro Lauf begrenzt.

## Vergleich der Gegnerprofile

Alle **3.600 Partien** der drei folgenden Serien erreichten eine
Entscheidung vor der Diagnosegrenze von 15 Spielminuten. Im Spiel gibt
es keine solche Grenze. Die Ergebnisse beziehen sich auf automatisierte
Partien, die denselben Simulationskern wie das Spiel verwenden.

**Verschiedene Profile.** `--liga 100` verwendet die Startwerte 1916 bis
2015. Jede Paarung spielt pro Spielweise auf beiden Karten und wechselt
die Seiten. Die Tabelle zählt die Siege des zuerst genannten Profils.

| Paarung | HQ-Gefecht | Grabenherrschaft |
| --- | ---: | ---: |
| Normal gegen Leicht | 372 / 400 | 400 / 400 |
| Schwer gegen Leicht | 376 / 400 | 400 / 400 |
| Schwer gegen Normal | 397 / 400 | 263 / 400 |

Der Median der Dauer über alle Paarungen lag bei knapp 309 Spielsekunden
für das HQ-Gefecht und bei 158 für die Grabenherrschaft.

**Gleiche Profile.** Bei `--spiegel 100` in der Grabenherrschaft gewann
die alliierte Seite in Beaumont-Hamel 148 von 300 und in Pozières 147 von
300 Partien. Einzelne Profile weichen stärker ab. In Beaumont-Hamel
gewann dieselbe Seite mit Normal 42 von 100 und mit Schwer 59 von 100.

**Feste Spielereröffnung.** Bei `--autonomie 50` baut die Spielerseite
eine Kaserne, bestellt 16 Trupps und überlässt die Bewegung Stufe 4.
Weitere Eingriffe entfallen. Gegen diese Eröffnung gewann Leicht 0,
Normal 95 und Schwer 199 von je 200 Partien in der Grabenherrschaft.
Der Abstand zeigt, wie stark die Schwierigkeit bei dieser Eröffnung
anspringt. Die [ergänzende Prüfung](#wie-oft-brauchen-neue-trupps-einen-auftrag)
untersucht die Wirkung direkter Befehle auf allen vier Stufen.

## Bedienung im macOS-Export

Der Lauf mit `--abnahme` bestand in 1024 × 640, 2880 × 1800 und im
Vollbild mit 3456 × 2168 Pixeln. Je Auflösung wurden beide Orte, beide
Seiten und alle drei Gegnerstufen in beiden Siegmodi gespielt. Das sind
72 abgeschlossene Partien zuzüglich Übung und Eingabetests. Dazu gehören
Tastenhilfe, Kartenwechsel, Kameradrehung, F2 mit angehaltener Spielzeit,
gemischte Auswahl, Übernahme der Vorgabe, Freigabe mit J, Aufträge über
Kopfleiste, Spielfeld, Befehlsliste und Minikarte, Neustart und Auswertung.

Ein weiterer Durchlauf mit 24 Partien bestätigte die Ergebnisse.
Trotz der Startoptionen `--windowed --resolution 1280x800` meldete
dieser Lauf 3456 × 2168. Er wird daher als Wiederholung gezählt.
Insgesamt stimmten die protokollierten Ergebnisse aller vier Serien
für den fest gewählten Startwert 1916 überein.

Im HQ-Gefecht gewann der Computer in allen zwölf Konstellationen gegen
die vorgegebenen Eingaben. Die drei Spalten unter HQ geben den letzten
Simulationsschritt an. Für die Gräben stehen die eigenen Punkte links
und die des Computers rechts.

| Ort und Spielerseite | HQ Leicht | HQ Normal | HQ Schwer | Gräben Leicht | Gräben Normal | Gräben Schwer |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Beaumont-Hamel, Alliierte | 722 | 491 | 396 | 301 / 0 | 0 / 301 | 0 / 300 |
| Beaumont-Hamel, Deutsches Reich | 614 | 700 | 438 | 301 / 0 | 0 / 301 | 0 / 301 |
| Pozières, Alliierte | 565 | 657 | 504 | 302 / 0 | 33 / 302 | 33 / 302 |
| Pozières, Deutsches Reich | 611 | 760 | 435 | 300 / 35 | 17 / 301 | 13 / 301 |

Der Test bestellt gegen Leicht über die angeklickte Kaserne 16 Trupps.
Gegen Normal und Schwer spielt er in der Grabenherrschaft nur mit den
Starttrupps. Die vier Spiele mit Bestellungen endeten je Auflösung mit einem
Sieg. Ohne Bestellungen verlor die Spielerseite achtmal. Beide HQs blieben
immer unbeschädigt. Die Endstände von 300 bis 302 Punkten entstehen,
weil alle Gräben einer Sekunde zusammen gewertet werden.

## Bildqualität und Leistung

Die Messung verwendet `--benchmark --macbook --kompakt` mit 2880 × 1800
Pixeln. Sie hebt die normale Begrenzung der Bildrate auf. Jede ruhende
Sicht enthält 60 ausgewertete Bilder, der anschließende Marsch 180.
Von 18 eigenen Einheiten und Bauten liegen bei Zoom 10 in Beaumont-Hamel
14 und in Pozières 15 im Bild. Alle Werte sind Bildzeiten in Millisekunden.
Kleinere Werte sind besser. P95 gibt an, welche Zeit 95 Prozent der Bilder
höchstens benötigen.

| Ort und Spielweise | Übersicht | Zoom 10 | Zoom 5 | Zoom 2 | Marsch bei Zoom 10 | Marsch P95 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Beaumont-Hamel, HQ | 16,38 | 14,65 | 13,11 | 12,39 | 15,14 | 15,60 |
| Pozières, HQ | 17,13 | 15,02 | 13,98 | 11,88 | 15,21 | 15,55 |
| Beaumont-Hamel, Gräben | 16,51 | 14,75 | 13,18 | 12,64 | 15,15 | 15,72 |
| Pozières, Gräben | 17,20 | 15,00 | 14,09 | 11,88 | 15,26 | 15,59 |

Bis auf die letzte Spalte zeigt die Tabelle den Median. In der zusätzlichen
Prüfung mit `--front` beginnen beide Seiten zusammen mit 46 Bodentrupps.
Die Kamera steht bei Zoom 10 über dem ersten umkämpften Graben. Der
Computer spielt auf Schwer, die Spielerseite auf Autonomiestufe 4.
Pro Aufnahme werden 480 Bilder mit laufender Simulation vermessen.

| Ort | Graben | Maximal im Bild | Median | P95 | P99 | P95 der Bilder mit Simulationsschritt |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Beaumont-Hamel | A | 15 | 17,34 | 18,13 | 18,63 | 17,95 |
| Pozières | C | 11 | 15,69 | 16,62 | 16,90 | 16,34 |

Bei 60 Bildern pro Sekunde stehen 16,67 ms pro Bild zur Verfügung.
In Beaumont-Hamel überschreitet das große Gefecht diese Zeit bereits
im Median. Die Ergebnisse hängen von Auflösung, Gerät und Bildausschnitt ab.
Die [Geländedokumentation](Gelaende.md) erläutert die Detailstufen,
die Abweichungen vom historischen Gelände und die Herkunft der Texturen.

### Natives Vollbild

Für dieselben Szenen der Grabenherrschaft wurden `--macbook` und
`--kompakt` weggelassen. Bei bestätigten 3456 × 2168 Pixeln ergaben sich
folgende Bildzeiten in Millisekunden. Der Marsch verwendet den Aufbau
mit 18 eigenen Einheiten und Bauten, das Gefecht wieder 46 Bodentrupps
beider Seiten zu Beginn.

| Ort | Marsch | Marsch P95 | Gefecht | Gefecht P95 | Gefecht P99 | Maximal im Bild beim Gefecht |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Beaumont-Hamel | 20,14 | 20,35 | 22,77 | 24,00 | 24,54 | 15 |
| Pozières | 20,44 | 20,60 | 21,11 | 22,18 | 22,72 | 12 |

Die Mediane im Gefecht entsprechen rund 44 bzw. 47 Bildern pro Sekunde.
Die Stichprobe umfasst je einen vollständigen Lauf pro Ansicht. Die
Simulationszeit für 480 Bilder hängt von der Bildrate ab. Die sichtbare
Truppzahl kann deshalb auch bei gleichem Startaufbau etwas abweichen.

Bei wiederholten Teststarts meldete das Vollbild vereinzelt 1280 × 800.
Der Versuch mit `--resolution 3456x2168` ergab 3456 × 1922. Zwei weitere
Vollbildtests wurden ohne Bildausgabe abgebrochen. Nach einem Fensterlauf
gelang die Wiederholung im nativen Vollbild. Die Ursache ist offen.
In die Tabelle gingen nur Läufe mit der angegebenen Auflösung ein.
Die weitere Messung und Optimierung ist in
Issue #14 beschrieben.

### Weitere Sicht- und Bedienprüfungen

Der Übungsmodus erreichte bei 2880 × 1800 in der Übersicht 30,0 bzw.
29,9 Bilder pro Sekunde, über dem HQ bei Zoom 10 auf beiden Karten
30,0 und in der Pause 12,1. Diese Werte wurden bei ruhender Kamera mit
der normalen Bildratenbegrenzung gemessen. Der Wechsel über das Menü
ins Fenster und mit F11 zurück ins Vollbild sowie das Beenden aus
Hauptmenü und Pause bestanden die gesonderten Prüfungen.

Der Lauf mit `--benchmark --explosion` und `--aufnahme` überprüfte in
312 Bildern den zeitlichen Ablauf eines Einschlags. Nach dem Auflösen
des Rauchs blieb die Bodenveränderung sichtbar. Die Prüfung
`CheckTrails` bestätigte, dass bei unterbrochenem Sichtkontakt keine
neuen Bewegungsspuren entstehen und ein Neustart die Spuren löscht.

## Aufnahme der Grabenherrschaft

Die beiden Aufnahmeläufe schreiben Bilder aus dem Spiel mit 30 Bildern
pro Spielsekunde. Die Simulation wartet beim Speichern. Der erste Lauf
ersetzt die Zeitmessung durch eine achtsekündige Kamerafahrt über
Beaumont-Hamel. Der zweite zeigt in 18 Sekunden das Öffnen von F2, den
Schwenk per Minikarte und den ersten Punktgewinn in Pozières. Er prüft
auch den Stillstand der Einnahme bei geöffnetem Menü. Alle Figuren,
Bewegungen und Effekte kommen aus dem Spiel.

```sh
app="$PWD/build/realismus/Redoubt.app/Contents/MacOS/Redoubt"
mkdir -p build/realismus/beaumontFilm build/realismus/pozieresFilm
"$app" --fullscreen -- --benchmark --macbook --kompakt --front --grabenfilm --aufnahme="$PWD/build/realismus/beaumontFilm"
"$app" --fullscreen -- --abnahme --macbook --kompakt --grabenfilm --aufnahme="$PWD/build/realismus/pozieresFilm"
```

Zur Vorschau wurden die beiden Folgen mit FFmpeg ohne Ton verbunden.
Die lokale Datei `build/realismus/Redoubt-Grabenherrschaft.mp4` enthält
780 Bilder in H.264, 1920 × 1200 Pixel, 26 Sekunden. Die Datei ließ
sich vollständig dekodieren. Für die Abnahme reicht die Prüfung der
Einzelbilder in `beaumontFilm/Front` und `pozieresFilm/Einnahme`.

---

# Abnahme von Reichweiten, Bewegung und Flugplatzbau am 13. Dezember 2026

Geprüft wurde der lokale Release-Export aus dem Arbeitsbranch
`codex/reichweiten-wege-flugplatz` auf einem MacBook Pro mit Apple M2 Pro,
Metal 4.0 und Forward+. Godot 4.8 .NET, .NET SDK 10.0.405 und die Laufzeit
10.0.16 kamen zum Einsatz. Die Signaturprüfung mit `codesign` bestand.
Die App enthält arm64 und x86_64. Die Ausführung wurde auf Apple Silicon geprüft.
Der Vergleich zur Last im Übungsmodus und die Bildzeiten im nativen
Vollbild stammen vom vorherigen Stand `codex/kamera-auswahl-uebungsmodus`.

## Reproduktion

Nach dem [Build](../README.md#eigene-app-exportieren) im Projektstamm ausführen.

```sh
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --abnahme
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --abnahme --klein
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --anzeigetest
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --beendentest
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --beendentest --menue
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --abnahme --macbook --kompakt
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --benchmark
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --benchmark --pozieres
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --benchmark --macbook --kompakt
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --benchmark --macbook --kompakt --pozieres
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --benchmark --macbook --kompakt --uebung
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --benchmark --macbook --kompakt --uebung --pozieres
```

Optional schreibt `--aufnahme="$PWD/build"` hinter den Testoptionen
Aufnahmen in den Build-Ordner. Im Grafiktest entstehen außerdem die beiden
Menübilder jeweils beim Lauf für den betreffenden Ort. Beaumont-Hamel
liefert zusätzlich `Khaki.png` und `Feldgrau.png` mit der höchsten Detailstufe
der Spielmodelle. Die Inspektionskamera vergrößert stärker als der Spielzoom.
Die Dateien `Khaki-Modell.png` und `Feldgrau-Modell.png` zeigen je eine
Figur von vorn und hinten vor einer neutralen Fläche in Godot. Die Figur
rechts ist für den Vergleich auf 86 Prozent verkleinert. Die drei
[Gesichter](Gesichter.md) teilen sich eine Textur.

Die beiden Aufnahmen mit der Endung `-Haltungen.png` zeigen Stehen, Knien
und Liegen bei angehobenen Armen. `Granattrichter.png` und `Grabendeckung.png`
zeigen die automatische Haltung in beiden Deckungsarten. Die Aufnahmen
lassen sich separat erzeugen.

```sh
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --benchmark --figuren --aufnahme="$PWD/build"
```

Mit `--bewegung` erzeugt die App 360 Einzelbilder für eine zwölfsekündige
Sequenz bei 30 Bildern pro Sekunde. Eine feste Folge von Zuständen steuert
die Spielmodelle und die Kamera für die Aufnahme. Die Animation berechnet
der reguläre Renderer. Die Sequenz zeigt die Übergänge beim Gehen, Knien,
Liegen, beim Schulteranschlag und beim Betreten und Verlassen von Deckung.

```sh
mkdir -p build/Sequenz
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --benchmark --bewegung --aufnahme="$PWD/build/Sequenz"
```

Der Grafiktest prüft die Geometrie aller vier Bodentruppentypen für beide
Seiten in den drei Detailstufen. Er kontrolliert die Koordinaten, die
Normalen, die Dreiecksindizes, die Körperhöhe und die Zunahme der
Dreieckszahl pro Stufe. Beide Läufe meldeten `FIGUREN OK`. Die visuelle
Prüfung der Nahaufnahmen bezieht sich auf die reguläre Infanterie.

## Stellungen und Ballone

Der Grafiktest prüft außerdem für beide Seiten die drei Artilleriemodelle,
das MG-Nest und den Beobachtungsballon. Pro Modell durchläuft er drei
Detailstufen. Er kontrolliert die Netzgeometrie, die Normalen, die Höhe
und die zunehmende Dreieckszahl. Beide Karten meldeten im Export
`STELLUNGEN UND BALLONE OK`.

Die folgenden Befehle erzeugen jeweils eine Nahaufnahme pro Modell und
Seite, zwei Ansichten mit Bodenstation und eine Kamerafahrt als Bildfolge.
Für die Kamerafahrt steuert ein Skript die Spielmodelle und löst beim
zweiten Ballon die Absturzanimation aus. Der Regeltest für den Abschuss
läuft separat in `Checks/Balloons.cs`.

```sh
mkdir -p build/Film5
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --benchmark --modelle --aufnahme="$PWD/build"
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --benchmark --modellfilm --aufnahme="$PWD/build/Film5"
```

## Flüge und Befestigungen

Der Grafiktest kontrolliert auch die Geometrie der Flugplätze und
Doppeldecker beider Seiten sowie der einzelnen Draht- und Sandsackabschnitte
in drei Detailstufen. Beide Karten meldeten `FLUGMODELLE UND BEFESTIGUNGEN OK`.
Die folgenden Läufe stellen eine Inspektionskamera auf den ersten Flug
zur nächsten Kontrollzone ein. Flugbahn und Landung stammen aus der
normalen Simulation ohne weitere KI-Befehle. Die Nahaufnahmen zeigen
auch eine eigens angeordnete Gruppe von Befestigungen mit Abzweigungen.
Die Filmoption zeichnet sechs Bilder pro Simulationsschritt auf, also
24 Bilder je Spielsekunde.

```sh
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --benchmark --flugmodelle --aufnahme="$PWD/build"
mkdir -p build/Film6
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --benchmark --flugmodelle --flugfilm --aufnahme="$PWD/build/Film6"
```

## Hauptquartiere, Dorfgebäude und Ruinen

Der Grafiktest prüft die beiden Hauptquartiere und vier Fassadenvarianten
in fünf Schadensstufen und drei Detailstufen. Für alle 90 Kombinationen
prüft er Koordinaten, Normalen, Indizes, Abmessungen und die Zunahme der
Dreieckszahl bei näherem Zoom. Hinzu kommen die Abmessungen der
beschädigten Hangars und der Überreste aller baubaren festen Anlagen.
Beide Karten meldeten im Export `GEBÄUDE UND RUINEN OK`.

Die folgenden Läufe zeigen die regulären Spielmodelle mit einer separaten
Kamera. Der erste Lauf liefert 20 Standbilder für beide Seiten und zwei
Wohnhäuser. Der zweite erzeugt eine Bildfolge mit 468 Bildern bei
24 Bildern pro Sekunde. Die Aufnahmen zeigen das alliierte Hauptquartier,
ein Dorfhaus und das deutsche Hauptquartier. Der Test gibt die Lebenspunkte
für jede Stufe vor. Staub, fallende Teile und die Bewegung der Fahnen
berechnet der Spielrenderer.

```sh
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --benchmark --gebaeude --aufnahme="$PWD/build"
mkdir -p build/Film7
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --benchmark --gebaeude --hausfilm --aufnahme="$PWD/build/Film7"
```

Der Spieltest erzeugt unabhängig davon `Pozières-Deckung.png` und je eine
Aufnahme der HQ-Ruine pro Karte, wenn `--abnahme` mit der Option
`--aufnahme="$PWD/build"` läuft. Er wählt die Einheiten über die
Spieloberfläche aus. In Pozières lässt er auf Leicht je Seite ein
Dorfhaus einstürzen, schickt einen Trupp in Deckung und prüft nach einem
Neustart den direkten Auftrag an einen Bodentrupp und den Neubau über
den Trümmern. In jeder Partie muss das verlorene Hauptquartier als Ruine
erhalten bleiben. Auf Leicht öffnet der Test außerdem „Schlachtfeld“,
prüft den unveränderten Endschritt und kehrt zur Auswertung zurück.

## Besetzte Dorfgebäude

Der Grafiktest kontrolliert zusätzlich 48 Kombinationen mit geöffneten
Fenstern und Scheunentoren. Vier Fassaden, vier Zustände bis zum Einsturz
und drei Detailstufen durchlaufen dieselben Geometrieprüfungen wie die
leeren Häuser. Der folgende Aufruf liefert je fünf Nahaufnahmen der
beiden Seiten und der Scheune. Der zweite Aufruf erzeugt 360 Einzelbilder
für eine Sequenz von 15 Sekunden bei 24 Bildern pro Sekunde.

```sh
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --benchmark --besetzung --aufnahme="$PWD/build"
mkdir -p build/Film8
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --benchmark --besetzung --besetzungsfilm --aufnahme="$PWD/build/Film8"
```

Die Inspektionskamera zeigt die regulären Spielmodelle auf einem
separaten Ausschnitt mit vorgegebenen Zuständen. Die Aufnahme zeigt
Deckung, Feuer aus einem Fenster, Schaden am Dach, Einsturz und
Überlebende in den Trümmern. Die Schadensberechnung prüfen die
Regeltests unabhängig von dieser Bildfolge.

Bei der Abnahme in Pozières besetzt auf Leicht jede Seite per Rechtsklick
ein Dorfgebäude und wählt die Besatzung über die Fassade erneut aus.
Auf alliierter Seite folgt ein Bewegungsauftrag ins Freie, auf deutscher
Seite ein Klick auf „Gebäude verlassen“. Nach dem Neustart prüft der
Test den direkten Angriff mit Alt und Rechtsklick. Mit der Aufnahmeoption
entsteht auch `Pozières-Besetzung.png` mit der normalen Spielkamera.

## Kartenbreite, Reichweite und Schutz

`Checks/Trenches.cs` zählt die Felder zwischen den beiden vordersten
Grabenlinien je Zeile. Die 20 Prozent werden über alle 32 Zeilen gemittelt
und auf ganze Spalten gerundet, damit beide Linien ihre Form behalten.

| Ort | Kartengröße | Mittlerer Abstand vorher | Mittlerer Abstand jetzt | Verkürzung |
| --- | ---: | ---: | ---: | ---: |
| Beaumont-Hamel | 83 × 32 | 66,19 Felder | 53,19 Felder | 19,64 % |
| Pozières | 82 × 32 | 71,88 Felder | 57,88 Felder | 19,48 % |

Für die leichte Artillerie und die Feldartillerie kommt zum gerundeten
Anteil von 30 bzw. 50 Prozent der mittleren Lücke ein Feld hinter der
eigenen Front hinzu. `Checks/Trenches.cs` prüft auf beiden Seiten
die Karte, die Anzeige und die Befehlsannahme an der unteren und
oberen Grenze sowie jeweils ein Feld außerhalb. Die Radien betragen
17 und 28 Felder in Beaumont-Hamel sowie 18 und 30 in Pozières.
Auf kleinen Testfeldern ohne zwei gegenüberliegende Fronten gelten die
Grundwerte aus `Roster`.

`Checks/Bunkers.cs` prüft auf beiden Karten für beide Seiten
die Verteilung der Eingänge und die Erreichbarkeit jedes gegnerischen
Grabenfelds von mindestens einem legalen Bauplatz beim eigenen HQ.
Auf dem Testfeld ist das gegnerische HQ innerhalb der Reichweite. Der Test
prüft die Sperre bei direkten Zielbefehlen, Dauerfeuer und automatischer Zielwahl.
Kontrollierte Zufallswerte prüfen getrennt einen Treffer durch Streuung und
den Schaden eines benachbarten Einschlags. Die schwere Artillerie feuert
in den Schritten 1 und 121. Der Preis beträgt 630 Nachschub.

Vier bedrohte Trupps teilen sich einen Bunker mit drei Plätzen. Geprüft
werden Sichtbarkeit, Schutz, zehn Sekunden ab dem jeweiligen Eintritt,
Rückkehr zur gehaltenen Stellung und der sofortige Ausstieg bei zehn
Feldern Abstand zu einem anderen Teil derselben Grabenlinie. Die Prüfung
zählt fünf direkte Treffer und einen benachbarten Einschlag vor dem
Einsturz beim sechsten direkten Treffer. Das Dauerfeuer läuft anschließend
weiter. Der Neustart setzt den Schaden zurück. Im Export zeigt
`Bunker.png` den belegten Unterstand im Übungsmodus.

## Gruppen und Befehlsleiste

`Game/ExerciseCheck.cs` öffnet mit derselben Auswahl nacheinander die Listen
für Artillerie und Infanterie. Zwei Stellungen erhalten ein unbekanntes
Zielfeld. Beide Bodentrupps erhalten „Stellung halten“ über den linken
Rand des Menüs. „Feuer einstellen“ lässt den Haltebefehl bestehen.
Bei einer reinen Artillerieauswahl muss die Zielwahl auch nach einer
Spielsekunde noch funktionieren. Die Bilder heißen `Artilleriebefehle.png`
und `Infanteriebefehle.png`.

Für den ersten Spieltest gibt es sechs frei belegbare Gruppen. Die
Ziffern bleiben für die Baukarten verfügbar. Die Gruppen werden mit der
Maus sowie über Cmd und Wahltaste bedient. Der erste Angriffsbefehl
berücksichtigt nur sichtbare Gegner. Die Rückzugsziele sind fertige
eigene Stellungen und ersatzweise der Bereich am eigenen Hauptquartier.

`Game/CommandCheck.cs` prüft auf Leicht je Karte und Seite die Auswahl
über die Liste, Mehrfachauswahl mit Umschalt, Speichern, Kombinieren,
Ersetzen und Auflösen. Der Test ruft eine Gruppe auch bei eingeklappter
Liste ab. Er prüft Angriff vor und nach Sichtkontakt, Rückzug, Halt,
Pause und Neustart. Anschließend bestellt er zwölf weitere Trupps
und kontrolliert, dass das Scrollen in der Liste die Karte unverändert lässt.
Die Eingaben werden im Spiel über Godots Viewport zugestellt.
Die Aufnahmen mit den Endungen `-Angriff.png` und `-Gruppen.png`
zeigen die aktive Auswahl während dieser Abläufe.

`Checks/Orders.cs` prüft die Spielregeln beider Seiten ohne Grafik.
Zu den Fällen gehören überlappende Gruppen, verlorene Einheiten,
Rückbau, gemischte Auswahl mit festen Stellungen, Verfolgung, Sichtverlust
und der Schutz fremder Befehlsdaten. Die Rückzugstests prüfen Baustellen,
blockierte Wege, den Verlust der Stellung während des Marsches, getrennte
Ziele für zehn Trupps am Hauptquartier und die Rückkehr zum Flugplatz.

## Stellung halten, Deckung und Kontrollzonen

Mit „Stellung halten“ bleibt die Einheit bis zum nächsten Auftrag
an ihrem Platz. Weicht sie vor einem Einschlag aus, kehrt sie danach zurück. Sie verteidigt sich selbstständig
und folgt keinem Gegner. Für „Kontrollzone einnehmen“ gilt die nächste
erreichbare, noch nicht eigene Zone. Die Schaltflächen A und B in der aufgeklappten Liste erlauben die
direkte Zielwahl. Bei Gruppen erhält die Zone mit den meisten möglichen
Teilnehmern Vorrang, danach zählt die Summe der Weglängen. Bei Gleichstand
entscheidet die Reihenfolge der Zonen auf der Karte.

`Checks/PositionOrders.cs` prüft beide Seiten ohne Grafik. Zu den
Fällen gehören die Verteidigung durch Pioniere während einer Reparatur,
besetzte und einstürzende Häuser, getrennte Ziele für Gruppen, gesperrte
Kontrollbereiche und die direkte Verstärkung eigener Zonen. `Game/PositionOrderCheck.cs` bedient auf beiden Karten
für jede Seite die Leiste über den Viewport, prüft die Tasten V, D und Z
und verfolgt alle drei Starttrupps bis zur Ankunft in Deckung. Die
Regeltests mit Startwert 1916 lieferten in Debug und Release dieselbe
Ausgabe. Die Eingabetests gelangen im Vollbild und im kleinen Fenster.

## Kamerabewegung

Bei einem Testzug von 100 Bildpunkten mit der mittleren Maustaste
verschiebt sich die Karte nach dem ersten Schritt bei 60 Hz um 13 und
insgesamt um 55 Bildpunkte. Der Test prüft auch den weichen Übergang
über die Minikarte, Trackpad-Verschiebung, den sofortigen Stopp per
Klick sowie das Ein- und Auszoomen mit festem Punkt unter dem Mauszeiger.
Die Kamera läuft unabhängig von den vier Simulationsschritten pro Sekunde.
Der Test bewegt den Zeiger nacheinander an alle vier Ränder der sichtbaren
Spielfläche. Nach einer Viertelsekunde muss der Ausschnitt in die passende
Richtung gewandert sein. Der Test wiederholt das an jedem Rand nach
einem Klick und nach dem Zoomen. Über der Liste muss die Bewegung sofort stoppen.

Mit einem synthetischen Trackpad-Ereignis von drei Einheiten verschiebt sich
die Karte bei Kameragröße 10 um 11,3 statt 30 Bildpunkte. In der Nahansicht
bei Größe 2 sind es rund 8,4 Bildpunkte. Die Prüfung deckt den ersten
Bewegungsschritt, den Auslauf und eine sehr schnelle Wischgeste ab.
Die Eingaben kommen über Godots Viewport. Das Bediengefühl am physischen
Trackpad wurde nicht bewertet.

Auf beiden Karten dreht der Test für jede Seite die Übersicht in acht
Schritten einmal vollständig, jeweils schräg und senkrecht. Alle Feldmitten
müssen im sichtbaren Bereich bleiben. Nach dem Heranzoomen und einer
weiteren Drehung prüft er den Drehpunkt, gleiche Achsenlängen und rechte
Winkel in der Draufsicht, Auswahl und Ziel per Mausklick sowie die Rückkehr
mit Tab und den Neustart. Die Minikarte behält ihre Orientierung.

Die Nahaufnahmen `-Ring`, `-Auswahl` und `-Draufsicht` zeigen die vier
blauen Bögen eigener Trupps. Bei Auswahl zeigen vier helle Pfeilspitzen
zur Mitte. Nach der Kameradrehung prüft die Abnahme in der Draufsicht
die Farbe aller vier Bögen und das Erscheinen der Spitzen in den Lücken.
[UnitRing.gdshader](../Game/UnitRing.gdshader) hebt die Markierung entlang
der Blickrichtung über den Boden. So bleiben die Spitzen auch am Grabenrand
ausgerichtet. Warnungen färben die Bögen rot. Gegner und Gebäude behalten
ihre geschlossenen Ringe.

Pro Ausstiegsfeld ist eine Leiter vereinbart. Auf geraden Stücken und
Kurven bleibt die gegenüberliegende Wand geschlossen. An Verzweigungen
steht die Leiter in der größten Lücke. Die Ausstiegsfelder behalten ihren Platz im
jeweiligen Graben. Der Ausstieg bleibt an Leitern und Einbrüche gebunden.

Die Option `--aufnahme` speichert unter anderem die Bilder mit den
Endungen `-Kontrollzone.png` und `-Schutzsuche.png`. Für eine zwölfsekündige
Sequenz in Pozières mit 30 Bildern pro Sekunde schreibt der folgende
Aufruf 360 Einzelbilder nach `build/Befehlsfilm`. Eingaben und Zeitschritte
sind für die Aufnahme vorgegeben.

```sh
build/Redoubt.app/Contents/MacOS/Redoubt --resolution 3456x2168 --fullscreen -- --abnahme --befehlsfilm --aufnahme="$PWD/build"
```

## Vorrücken und Patrouillieren

Auf freiem Gelände gibt es acht Laufrichtungen. Eine Diagonale über eine
Ecke setzt zwei freie Nachbarfelder voraus. `Checks/March.cs` prüft die
direkte Route und den tatsächlichen Marsch aller vier Bodentruppentypen
mit vier statt drei Schritten der Spieluhr pro Feld auf offenem Boden.
Die Tests decken blockierte Ecken, Grabenkanten und Hauseingänge ab.
Die normale und die gewichtete Suche verwenden denselben Graphen.

Beim Vorrücken hält jeder Trupp an, sobald er einen sichtbaren Gegner
in Reichweite angreifen kann. Das Marschziel bleibt gespeichert. Sobald
kein solcher Gegner mehr in Reichweite ist, setzt der Trupp seinen Weg fort.
Für die Patrouille werden zwei frei gewählte Punkte nacheinander
angeklickt. Der zweite Klick schließt den Auftrag ab. Die Prüfung umfasst
auch den Rückweg, da Gräben nur an bestimmten Stellen verlassen werden
können. Bei Gruppen liegen die Wendepunkte der einzelnen Trupps leicht
versetzt. Der tatsächliche Weg richtet sich nach dem Gelände.

`Checks/March.cs` prüft für beide Seiten die Unterbrechung und Fortsetzung
des Marsches, den Schutz vor Einsicht in gegnerische Aufträge, mehrere
Umläufe, ungültige Punkte, eine fehlende Ausstiegsmöglichkeit, Pause,
Abbruch und Befehlswechsel. Der Gruppentest lässt zwei Trupps auf die
jeweils andere Position zulaufen und prüft, dass alle drei Trupps
wiederholt umkehren, ohne ein Feld gleichzeitig zu belegen.

`Game/MarchCheck.cs` steuert die Schaltflächen und Tasten M und U im
Export. Auf Leicht durchläuft jede Seite beide Karten. Die Prüfung
umfasst Abbruch mit Esc und Rechtsklick, die beiden Wendepunkte, Halt,
Ankunft am Marschziel und einen gemeinsamen Vorstoß der drei Starttrupps.
Mit `--aufnahme` entstehen die Bilder `-Patrouille.png` und `-Vorruecken.png`.
Der folgende Lauf zeichnet zusätzlich 480 Bilder unter `build/Marschfilm`
auf. Die Sequenz zeigt bei 24 Bildern pro Sekunde 40 Spielsekunden
in 20 Sekunden. Die Eingaben sind vorgegeben, die Simulation läuft mit
der regulären KI.

```sh
build/Redoubt.app/Contents/MacOS/Redoubt --resolution 3456x2168 --fullscreen -- --abnahme --marschfilm --aufnahme="$PWD/build"
```

## Übungsmodus und Tastenbelegung

`Checks/Practice.cs` prüft auf beiden Karten mit beiden Startseiten
sechs vollständige Züge, freie Startplätze, getrennte Gruppen und
Autonomievorgaben sowie Aufträge auf beiden Seiten. `Checks/Reaction.cs`
prüft Bau, Ausbildung und Nachschub im Übungsmodus. Die Kaserne
lässt sich nur im eigenen Gebiet bauen. Vor dem letzten Bauschritt lässt
sich kein Trupp ausbilden. Nach acht zusätzlichen Scharfschützentrupps und
600 Simulationsschritten ist der Nachschub unverändert. Die Übung läuft
weiter. Beim Neustart erhält jede Seite erneut ihr HQ und drei Züge.

`Game/ExerciseCheck.cs` startet die Übung im Export über das Menü.
F1 öffnet die Hilfe vor der Partie und in der Einweisung. Im Spiel öffnet
ein Klick auf F1 in der Kopfzeile dieselbe Hilfe. Die Prüfung kontrolliert
die Pause während des Nachschlagens, die Fortsetzung, das Schließen per
Maus, Esc und F1 sowie die Rückkehr aus der Übung ins Menü. Mit
`--aufnahme` entstehen `Tasten.png`, `Übung-Menü.png`, `Übung.png` und
`Vorwarnung.png`.

Die [A4-Druckfassung](../output/pdf/Redoubt-Tastenbelegung.pdf) wurde
gerendert und als einzelne Seite geprüft. Der extrahierte Text enthält
alle Überschriften, Tastenkürzel und Beschreibungen aus `Game/Tasten.txt`.

## Grabenangriff und Truppverhalten

Der Eingabetest in `Game/ExerciseCheck.cs` wählt Infanterie, einen
Flammenwerfer und zwei schwere Artilleriestellungen zusammen aus. Er prüft,
dass das Überfahren der gegnerischen Linie keinen Befehl auslöst,
ein Linksklick zwei Sturmaufträge und zwei Feueraufträge vergibt und der
Stoppknopf nach der Auswahl eines Scharfschützen nur das Trommelfeuer
beendet. Die Aufnahmen heißen `Grabenangriff.png` und `Trommelfeuer.png`.

`Checks/Initiative.cs` prüft für beide Seiten getrennte Grabenlinien,
Abzweigungen, diagonale Verbindungen, Abstände und die Wegwahl bei
sichtbaren und verdeckten MG-Nestern. Die Fälle umfassen auch den einzigen
verfügbaren Weg, die Mindestreichweite, eine Pause, den Wechsel der
Zielfelder, die Fortsetzung nach einem Einbruch, das Ende per Einzelbefehl
sowie die Ankunft der Trupps im Graben. Die Computersteuerung vergibt
den Grabenauftrag im Test selbstständig. Ein weiterer Test schickt
auf beiden Karten von beiden Seiten je acht Trupps vom Hauptquartier
zur gegnerischen Linie. Nach 400 Schritten im Übungsmodus haben sie
acht unterschiedliche Grabenfelder erreicht.

Bei den Startwerten 0 bis 499 landeten auf jeder Seite 350 von 500
Handgranaten auf dem Zielfeld. Der Test prüft die tatsächliche
Schadensfläche, die Abklingzeit, den Verzicht auf den Wurf bei einem
eigenen Nachbartrupp im Wirkungsbereich und die Vertraulichkeit der
Abklingzeit. Weitere Fälle prüfen die Priorität gegnerischer Flammenwerfer,
die geschützte Position eines Scharfschützen und den Abstand zu eigenen
Trupps bei gleichzeitiger Gegenwehr.

## Automatische Truppenverteilung

`Checks/Posting.cs` bildet auf beiden Karten für beide Seiten fünf
Infanterietrupps, drei Scharfschützentrupps, drei Flammenwerfertrupps
und zwei Pioniertrupps aus. Die Prüfung umfasst den ersten Platz auf
Höhe des Hauptquartiers, die Verteilung über alle vier Viertel der
vorderen Linie, freie Nachbarfelder um die Flammenwerfer und die
Warteplätze der Pioniere. Die Starttrupps bleiben unverändert.

In Beaumont-Hamel kommen pro Seite 38 neue Infanterietrupps hinzu.
Die ersten 32 Plätze der vorderen Linie sind anschließend belegt.
Auf alliierter Seite stehen sechs weitere Trupps im rückwärtigen Graben,
auf deutscher Seite warten sechs bei der Kaserne. Ein direkter Auftrag
und ein Rückzug aus dem vollen Graben prüfen das Passieren der anderen
Trupps. Bei der Bewegung kontrolliert der Test in jedem Schritt die
eindeutige Feldbelegung und den Ausstieg über eine Leiter.

Ein kleineres Testfeld prüft gleichzeitige Ausbildungen, reservierte
Plätze, das Nachrücken aus der Reserve, den Verlust einer Kaserne,
zerstörte Abschnitte und die Rückkehr eines Pioniers. Eine Sperre
erzwingt zunächst einen rückwärtigen Platz. Nach dem Öffnen wechselt
der Trupp von selbst nach vorne. Die gegnerische Ansicht enthält keine
Reservierung. Ein abgeschlossener Marschbefehl bleibt wirksam. Weitere Fälle
prüfen Pause, abgelehnte Ziele, Halt, Stellung halten, Haltungswahl,
Abbruch durch einen Gebäudebefehl und die Ankunft an einer Befestigung,
bevor die Verteilung wieder beginnt.

`Game/ExerciseCheck.cs` bestellt im Übungsmodus über die Bauleiste und
die Tastatur neun neue Trupps. Der Test wählt die neuen Trupps aus,
zentriert die Kamera, prüft die Positionen und bedient **S** und **T**
über den Viewport. Mit `--aufnahme` zeigt `Grabenverteilung.png` die
acht Trupps in der vorderen Linie und den Pionier bei der Kaserne.

## Vorwarnung und Deckung

`Checks/Reaction.cs` prüft direkte und automatische Zielwahl an beiden
Reichweitengrenzen und außerhalb. Für jede Artillerieklasse liefen 256
Startwerte. Nur die schwere Artillerie verteilte sich über alle 25 Felder.
Bereits ausgelöste Einschläge erfolgen auch nach dem Abbau der Stellung.

Alle vier Bodentruppentypen beider Seiten erreichen im Test vor dem
Einschlag ein Haus, einen Graben oder einen Trichter und erhalten dort
weniger Schaden. Ohne Auftrag bleiben sie in Deckung. Die Tests prüfen
die Wiederaufnahme einer Patrouille, das Erreichen eines Wegpunkts
während des Ausweichens, die Rückkehr zur gehaltenen Stellung und das
Weiterkämpfen bei Infanteriebeschuss. Im Export prüft der Übungslauf,
dass die Tonwiedergabe startet und der Graben erst sechs Schritte nach
der Warnung einstürzt. Die Lautstärke wurde nicht nach Gehör bewertet.

## Kaserne, Flächenschaden und Rauch

`Game/TrainingCheck.cs` baut mit **N** auf beiden Karten für beide Seiten
eine Kaserne. Der Test bestellt 10 Infanterie-, 5 Scharfschützen-,
5 Flammenwerfer- und 2 Pioniertrupps über die Kasernenleiste. Er prüft
die erste Abbuchung, entfernt einen einzelnen Trupp und einen ganzen
Auftrag und bestellt über die Taste 2 einen weiteren Scharfschützentrupp. Die Aufnahmen enden
auf `-Kaserne.png`. Der Grafiktest prüft die Kaserne in drei Detailstufen
vom intakten Gebäude bis zur Ruine.

`Checks/Training.cs` verfolgt zuerst eine Folge von 10, 5 und 2 Trupps,
danach fünf weitere Scharfschützentrupps bis zum Austritt neben der Kaserne. Die Prüfung umfasst die Reihenfolge, die automatische Pause bei
Nachschubmangel, die Fortsetzung, verdeckte gegnerische Aufträge, Rückbau,
zwei unabhängige Kasernen und eine blockierte Tür. Die bestehenden Tests
für Pioniere, Häuser und Deckung nutzen feste Startpositionen über eine nur
für das Prüfprojekt freigegebene Aufstellung.

`Checks/Explosions.cs` prüft die Quadrate von 2 × 2, 3 × 3 und 4 × 4
Feldern aus entgegengesetzten Richtungen sowie die Wirkung auf eigene
und fremde Bauten. Ein weiterer Fall prüft den Wegfall der Ausbildung
bei Zerstörung. Bei 100 festen Startwerten von 0 bis 99 lösten 83 Verluste
eine Explosion aus. Die Regel zieht pro Verlust einmal mit einer
Wahrscheinlichkeit von 4/5. Weitere Fälle prüfen Kettenreaktionen ohne
doppelte Explosion eines Trupps. Die Tests prüfen außerdem Wind, die gegenseitige
Sicht, die Zielerfassung, die Freigabe nach Abzug der Wolke und den
Schutz eines verdeckten Trupps vor einer Doppelbelegung durch Neubau.

Der folgende Aufruf zeichnet einen einzelnen Einschlag in Beaumont-Hamel
mit der normalen Simulation auf. Für 13,75 Sekunden bei 24 Bildern pro Sekunde
entstehen 330 Einzelbilder in `build/Einschlag`. Die Bildfolge zeigt
den Flug ab dem Start, Lichtblitz, Erdauswurf, Grabenbruch, Ausbreitung
und Abklingen des Rauchs.

```sh
build/Redoubt.app/Contents/MacOS/Redoubt --fullscreen -- --benchmark --explosion --aufnahme="$PWD/build"
```

## Flugplatz mit Taste 9

Im Ausgangsstand gelang der Bau über H, 9 und einen Klick auf die Mitte
eines freien Nachbarfelds des HQ auf beiden Karten und Seiten. Eine
generelle Sperre ließ sich dabei nicht reproduzieren. An den Ecken
gedrehter Baufelder konnte die nächstgelegene Feldmitte jedoch zu einem
anderen Feld außerhalb des Baugebiets gehören. Die Auswahl für Gebäude
folgt jetzt den projizierten Feldgrenzen.

`Game/ExportCheck.cs` prüft den Aufruf aus der Kartenmitte, die
Bestätigung eines sichtbaren Vorschlags per Eingabe und die Kosten.
Der zweite Test klickt zuerst auf das belegte HQ und dann auf ein
freies Nachbarfeld. Der dritte dreht die Ansicht und klickt erst
außerhalb des Radius und dann knapp innerhalb einer Ecke des äußersten
erlaubten Felds. Die beiden Karten laufen jeweils mit beiden Seiten,
zusätzlich prüft die Übung in Beaumont-Hamel den kostenlosen Bau.
Die Aufnahmen enden auf `-Flugplatz.png`.

## Partien im Export

Der Export lief bei **3456 × 2168** im Vollbild sowie bei **2880 × 1800**
und **1024 × 640** im Fenster. Die zwölf Kombinationen aus Karte, Seite
und Profil lieferten bei jeder Größe dieselben Ergebnisse. Mit geöffneter
Seitenleiste belegt das Spielfeld bei 2880 × 1800 rund 68 Prozent der
Fensterfläche, zuvor rund 55 Prozent. Die Rechnung verwendet die
Abmessungen der Bedienleisten im logischen Koordinatensystem des Spiels.
Die Pop-up-Menüs werden nur während der Befehlswahl eingeblendet.

Ein vorheriger Godot-Entwicklungslauf mit **3024 × 1964** auf dem
6K-Bildschirm bestand ebenfalls. Beim anschließenden Exporttest auf
dem kleineren Bildschirm begrenzte macOS die Fensterhöhe auf 1922 Pixel.
Beim zweiten Start bot das Spiel die zu große Fensterstufe nicht mehr an.
Die Startoption `--windowed` allein beließ die App im Vollbild. Mit
`--macbook --kompakt` wählt der Test im Menü ausdrücklich 2880 × 1800
und prüft die tatsächliche Fenstergröße. Der separate Anzeigetest wechselt
per Menü ins kleine Fenster und mit F11 ins Vollbild.

Der separate Test `--beendentest` klickt im Vollbild auf „Beenden“ in der Pause.
Mit `--menue` prüft er denselben Knopf im Hauptmenü. Bleibt die App nach
dem Klick geöffnet, schlägt der jeweilige Lauf fehl. Beide Läufe waren im aktuellen Export erfolgreich.

Der Test wählt Ort, Seite und Profil über die Oberfläche. Er prüft die
Einweisung, Truppauswahl, Bewegung, Pause, Bauabbruch, Kamerasprung,
Flugplatzbau, Flugzeugstart, Zoom, Auswertung, Neustart und Rückkehr ins
Menü. Auf Leicht bildet er auf beiden Seiten über P einen Pionier in der Kaserne aus.
Er prüft die Haltungsbefehle A, K und L sowie alle drei Schaltflächen.
Der Test baut mit B einen Ballon, wählt ihn an der Hülle und an der
Bodenstation aus, baut ihn wieder ab und bestellt ihn über die Baukarte
an derselben Stelle erneut.

Auf der alliierten Seite in Beaumont-Hamel wird ein beschädigter Ballon
durch Rechtsklick auf die Hülle einem Pionier außerhalb des Radius zugewiesen.
Der Test prüft den Auftrag und den Beginn der Reparatur. Für beide Seiten
und Karten prüft ein separater Flug auf Leicht die Zieländerung nach dem
Start, die automatische Landung, die Auswahl auf dem Vorfeld und den
erneuten Start per Rechtsklick. Das freie Zielfeld trennt die
Landungsprüfung vom Ausgang des Gefechts an der umkämpften Zone.

Anschließend baut er auf beiden Seiten Stacheldraht über W
und löst per Rechtsklick einen Grabeneinsturz aus. Ein Neustart muss
anschließend den intakten Verlauf wiederherstellen. Die Simulation läuft
mit vier Schritten pro Spielsekunde. Die Abnahme kann mehrere Schritte pro Bild ausführen. Die Obergrenzen der Testschleifen
schützen vor hängenden Tests. Ein Gefecht endet ausschließlich durch
den Verlust mindestens eines Hauptquartiers. Im Übungsmodus entfällt dieses Ziel.

| Ort | Spielerseite | Geladenes Profil | Letzter Schritt | Ergebnis |
| --- | --- | --- | ---: | --- |
| Beaumont-Hamel | Alliierte | Leicht | 454 | Sieg |
| Beaumont-Hamel | Alliierte | Normal | 815 | Niederlage |
| Beaumont-Hamel | Alliierte | Schwer | 539 | Niederlage |
| Beaumont-Hamel | Deutsches Reich | Leicht | 507 | Niederlage |
| Beaumont-Hamel | Deutsches Reich | Normal | 622 | Niederlage |
| Beaumont-Hamel | Deutsches Reich | Schwer | 456 | Niederlage |
| Pozières | Alliierte | Leicht | 605 | Sieg |
| Pozières | Alliierte | Normal | 715 | Niederlage |
| Pozières | Alliierte | Schwer | 452 | Niederlage |
| Pozières | Deutsches Reich | Leicht | 873 | Niederlage |
| Pozières | Deutsches Reich | Normal | 810 | Niederlage |
| Pozières | Deutsches Reich | Schwer | 473 | Niederlage |

Die Eingabefolge schickt die drei Starttrupps zu den Zonen, baut einen
Flugplatz und startet einen Doppeldecker. Auf Leicht und Normal kauft sie
danach eine Kaserne und weitere Trupps. Sie schickt die mobilen Einheiten zum gegnerischen
Hauptquartier. Auf Schwer lässt sie den Gegner gegen die bisherige
Aufstellung spielen. Diese unterschiedlichen Abläufe testen die Bedienung
und die möglichen Ausgänge. Die Balance für menschliche Spieler bleibt offen.

## CPU und GPU im Übungsmodus

Im Ausgangsstand zeichnete die App auch bei ruhender Kamera und in der
Pause mehr als 65 Bilder pro Sekunde. Im neuen Export sind es im Spiel
höchstens 60, im Menü und im Übungsmodus mit ruhender Kamera 30, in der
Pause und bei inaktivem Fenster 12. Bei Kamerabewegungen steigt die Grenze
im Übungsmodus sofort auf 60 und sinkt nach 0,6 Sekunden Ruhe wieder.
Die Simulation läuft weiterhin mit vier Schritten pro Spielsekunde.
Godot kann Geländeobjekte und Grabenwände in Abschnitten von 12 × 12
Feldern außerhalb des Bilds ausblenden. Bei ruhenden Markierungen
verwendet die Oberfläche zwischen Änderungen ihre Zeichenbefehle erneut.

Der Lauf mit `--benchmark --uebung` misst je Ansicht nach einer Sekunde
Vorlauf fünf Sekunden bei 2880 × 1800. CPU erfasst die Rechenzeit aller
Threads der App, GPU die von Godot gemeldete Renderzeit des Spielbilds.
Beide Angaben sind Millisekunden pro Sekunde. Verglichen werden der
Ausgangsstand auf den 96 Spalten breiten Karten mit derselben Messung
und der neue Export mit verkürztem Zwischenraum. Am HQ und in der
Pause ist die Kameragröße in beiden Läufen 10.

| Ort | Ansicht | Bilder/s vorher → jetzt | CPU ms/s vorher → jetzt | GPU ms/s vorher → jetzt |
| --- | --- | ---: | ---: | ---: |
| Beaumont-Hamel | Übersicht | 65,6 → 29,7 | 305,8 → 216,7 | 989,9 → 462,3 |
| Beaumont-Hamel | HQ | 66,6 → 30,1 | 315,3 → 200,3 | 988,5 → 373,8 |
| Beaumont-Hamel | Pause | 67,5 → 12,2 | 253,0 → 71,9 | 988,3 → 155,7 |
| Pozières | Übersicht | 65,4 → 29,8 | 299,6 → 209,9 | 990,0 → 468,7 |
| Pozières | HQ | 69,2 → 29,9 | 291,3 → 193,1 | 988,6 → 382,6 |
| Pozières | Pause | 67,4 → 12,2 | 246,1 → 74,0 | 988,0 → 267,9 |

Zur Kontrolle lief die optimierte Fassung auch vor der Kartenkürzung.
Am HQ lagen die GPU-Zeiten bereits bei 375,7 und 386,3 ms/s. Die
Stichproben erlauben keine Aussage zur Temperatur oder Leistungsaufnahme
des MacBooks und erfassen die Auslastung anderer Programme nicht.

## Grafik und Bildzeiten

Der Grafiktest läuft im Release-Export bei 2880 × 1800 ohne Bildratenlimit.
Nach 20 Aufwärmbildern wurden pro Kameragröße 60 Bilder mit pausierter
Simulation gemessen. Die Messung zählt eigene Spielobjekte im sichtbaren
Kartenbereich. Ein Trupp zählt als ein Objekt, auch wenn mehrere Figuren
zu sehen sind. Der Aufbau umfasst
18 eigene Objekte einschließlich aller Baukarten und des Hauptquartiers.
In Pozières besetzt ein Infanterietrupp vor der Messung ein Dorfhaus.
Für die Gesamtansicht mit geöffneter Gruppenliste und Befehlsleiste
beträgt die Kameragröße 63,9 in Beaumont-Hamel und 63,2 in Pozières.
Die Karte bleibt zwischen den Leisten sichtbar.
Die Nahaufnahme mit Kameragröße 2 prüft zusätzlich, dass der ausgewählte
Testtrupp im Bild liegt.

| Ort | Kameragröße | Sichtbar | Median | 95. Perzentil |
| --- | ---: | ---: | ---: | ---: |
| Beaumont-Hamel | 63,9 | 18/18 | 15,69 ms | 15,89 ms |
| Beaumont-Hamel | 10 | 14/18 | 12,56 ms | 12,65 ms |
| Beaumont-Hamel | 5 | 11/18 | 11,57 ms | 11,76 ms |
| Beaumont-Hamel | 2 | 1/18 | 10,71 ms | 10,81 ms |
| Pozières | 63,2 | 18/18 | 16,06 ms | 17,30 ms |
| Pozières | 10 | 15/18 | 12,75 ms | 13,80 ms |
| Pozières | 5 | 11/18 | 12,16 ms | 12,36 ms |
| Pozières | 2 | 1/18 | 10,65 ms | 11,15 ms |

Bei Kameragröße 10 folgte ein Lauf mit aktiver KI und Bewegungsauftrag
für alle acht mobilen Einheiten. Über 180 Bilder nach 20 Aufwärmbildern
lagen Median und 95. Perzentil bei 12,77 und 13,01 ms in Beaumont-Hamel
sowie 12,81 und 13,06 ms in Pozières. Das ist eine kurze Stichprobe.

Beim vorherigen Stand lag im nativen Vollbild bei 3456 × 2168 der
Median in Bewegung bei
17,10 ms für Beaumont-Hamel und 17,20 ms für Pozières. Bei unmittelbar
aufeinanderfolgenden Starts meldete macOS einmal 1280 × 800 für den
Grafiktest in Pozières. Für den Vergleich zählt der separat wiederholte
Lauf mit bestätigten 3456 × 2168. Die Messung
erfasst eine Truppe in Bewegung ohne Serie gleichzeitiger Einschläge.
Der Test mit 38 nachrückenden Trupps läuft ohne Grafik. Bildzeiten
für große Armeen im späten Spiel wurden nicht gemessen.

## Regeltests und Lizenzen

`dotnet run --project Checks -- 1916` prüft unter anderem Sichtgrenzen,
Auswahl, Kartenwechsel, Nachschub, Bauzeiten, Rückbau, Deckung, Abbruch
der Produktion bei Verlust des Flugplatzes, Wiederaufbau, gleichzeitigen
HQ-Verlust und eine ruhige Partie jenseits der alten Zeitgrenze.

Die Grabenprüfungen kontrollieren die Abmessungen, die Erreichbarkeit
eines Ausgangs von jedem Abschnitt, den Einstieg über die Kante und
den Umweg zur Leiter. Sie prüfen alle drei Artillerieklassen auf beiden
Seiten und Karten, automatische Treffer, die Deckungswirkung und die
Trennung des Schadenszustands zwischen Partien. Weitere Prüfungen decken
Bau, Umgehung, Rückbau und Zerstörung von Stacheldraht ab.

Der Test `Fieldcraft` prüft die neuen Bauradien, die Fertigstellung von
Stellungen, den Verlust durch Rückbau oder Zerstörung und den Standortwechsel
eines Pioniers auf beiden Seiten. Er prüft die Freigabe der Baukarten,
die automatische und manuelle Haltung, den Schutz im Granattrichter und
die zusätzlichen zwei Simulationsschritte beim Ausstieg.

Die Ballonprüfungen kontrollieren auf beiden Seiten Bauplatz und Bauzeit,
den genauen Sichtbereich und den Sichtverlust bei Rückbau und Abschuss.
Sie prüfen die zulässigen Einheiten, automatische Treffer, Gruppenbefehle
und den Ausschluss von Flächenschaden am Ballon. Der Pioniertest baut eine
Bodenstation außerhalb des regulären Baugebiets.

`Checks/Airfields.cs` prüft beide Seiten, die einzelnen Flugphasen, den
Rückruf und Neustart, die Warteschleife bei Verlust des Platzes im
Landeanflug, den Wechsel auf einen Ersatzplatz sowie mehrere Maschinen
auf einer Bahn. Hinzu kommen automatische und beauftragte Reparaturen
aller fünf erlaubten Zieltypen, Abbruch, Priorität und die Obergrenze
für zwei Pioniere am selben Ziel. Die Tests für Befestigungen prüfen
Kreuzung, Kurve, Rückbau und eine durch Zerstörung entstandene Lücke.

`Checks/Buildings.cs` prüft die neuen Hausaufträge mit allen neun
kampffähigen Einheitentypen beider Seiten, den Schaden an Nachbarhäusern
und die automatische Rückkehr des Flugzeugs. Weitere Fälle prüfen Pause,
Wegfindung durch die Ruine, automatische Haltung, verminderten Schaden
und die Unterschiede zwischen Truppenausbildung, Neubau und Rückbau.
Der Test prüft auch den Erhalt älterer Ansichten, den Zustand nach
Neustart und den Verlust beider Hauptquartiere in getrennten Partien.

`Checks/Garrison.cs` prüft auf beiden Seiten den Einzug aller vier
Bodentruppentypen, Gruppenauswahl, Pause, Abbruch, Auszug und Neustart.
Weitere Fälle prüfen Sichtgrenzen, gleichzeitige Einzugsbefehle,
den Umweg zur Leiter und die KI. Die Gefechtstests prüfen selbstständiges
Feuer, Schutz in allen vier Gebäudezuständen, den Verbleib nach dem
Verlust eines Ziels, Fassadenschäden,
einen tödlichen Einsturz und den einmaligen Schaden bei direktem und
benachbartem Einschlag.

Alle zwölf Szenarioläufe mit fest vorgegebenen Zielen ergaben bei
Wiederholung denselben Ausgang und Endschritt. In acht zusätzlichen
Partien bauten beide KI-Seiten selbstständig. Alle endeten durch
HQ-Verlust. Auf Schwer zieht die KI den Flugplatzbau nach 45 Sekunden vor,
sofern die Grundversorgung steht. Sie wartet mit dem Kauf schwerer Artillerie,
bis genug Nachschub da ist, und kann davor weitere Trupps bestellen.
Normal und Schwer
können auch einen Ballon beschaffen und Dorfhäuser besetzen. Schwer
gewann je vier von vier Partien gegen Leicht und gegen Normal.
Die längste dieser Partien dauerte 1612 Schritte. Die Obergrenze von
3600 Schritten gilt nur für den automatischen KI-Test.
Das ältere Testfeld für Zonenpunkte läuft weiterhin separat
mit den Startwerten 1916 bis 1925 auf beiden Seiten.

Der Lauf mit `--abnahme` öffnet im Hauptmenü **Lizenzen**. Er prüft die
Hinweise zu Redoubt, IGN, Godot, .NET und ONNX Runtime sowie die beiden
[MPL-Quellcodeverweise](../THIRD_PARTY_NOTICES.md#quellcode-unter-der-mozilla-public-license-20)
für Eigen und die CA-Zertifikate. Die Adressen müssen als sichtbare Links
und als kopierbarer Text vorliegen. Die Prüfung öffnet keinen Browser.
Mit `--aufnahme=…` entsteht zusätzlich `Lizenzen.png`.

Bei einem Versionswechsel die [Drittanbieterhinweise](../THIRD_PARTY_NOTICES.md),
die Quellstände im [Lizenzfenster](../Game/Lobby.cs) und die
[Exportprüfung](../Game/ExportCheck.cs) mit den ausgelieferten Paketen abgleichen.
[`Game/DotnetNotices.txt`](../Game/DotnetNotices.txt) stammt aus LICENSE.TXT und
THIRD-PARTY-NOTICES.TXT des verwendeten Microsoft.NETCore.App.Runtime-Pakets.

## Landkarten und taktische Karte · 23. Dezember 2026

[Vorher und nachher auf allen sieben Karten](Landkarten.md#abnahme-auf-dem-mac)
enthält die Aufnahmen mit und ohne HUD, die Schalter für Relief, Sicht,
Wege, Nachschub und Übungsposten sowie die Befehle zum Wiederholen.
[Messwerte](Landkarten.md#bildzeiten) vergleichen den Stand `9e972d2`
und die gemeinsame Darstellung bei gleicher Aufstellung. Die
[Anleitung für einen weiteren Ort](Erweiterungen.md#ein-ziel-oder-eine-karte-ergänzen)
enthält die getestete Musterkarte außerhalb des veröffentlichten Katalogs.

Die Prüfungen umfassen beide Spielrichtungen, Kameradrehung, Zoom 2 und
10, Übersicht, Einbruch und Wiederaufbau der Grabenausstattung,
Fortschäden und Flaggen, freie Regeln, die drei Winteraufstellungen,
Seitenwechsel, gespeicherte Verdun-Partien und das lokale 1 gegen 1.
Der signierte Universalexport wurde mit dem Paket- und Gefechtstest
sowie dem Wechsel zwischen dem 1024 × 640 großen Fenster und dem
Vollbild mit 3456 × 2168 geprüft. Beim ersten Leerlauftest unter
gleichzeitiger Last blieb ein erwartetes ausgelassenes Bild aus.
Die isolierte Wiederholung einschließlich Bewegung und Pause bestand.

Beim schnellen Wechsel zwischen Lagekarte und Menü stürzte die
fensterlose Metal-Vorlage einmal ab. Der letzte Aufruf lag in Godots
Schriftverwaltung beim Wechsel der Fenstergröße. Die genaue Ursache
ließ sich nicht reproduzieren. Ortsnamen verwenden jetzt die gemeinsame
Schrift und erhalten die Neigung beim Zeichnen. Der Test lässt vor der
Rückkehr ins Menü ein Bild abschließen. Danach bestanden drei vollständige
Durchläufe mit `--landkarten --alle-orte --ebenen` für beide Seiten
in den Fenstergrößen 1024 × 640 und 1280 × 800.
