# Beschussfolgen am Hang von Serre

**Bei B bleibt der Weg durch die Bresche offen. Dort fehlt jetzt der
Grabenschutz.** Auf dem Feld daneben bietet die neu entstandene Mulde
Deckung. An den Enden des Abschnitts stehen noch Leitern. An diesen
drei Merkmalen lässt sich die Lage nach dem Abziehen des Rauchs lesen.

[Abnahme in Verdun](Abnahme.md#beschussfolgen-in-serre-und-verdun) ·
[Prüfprotokoll](Beschuss/Pruefung.txt) ·
[Aufgabe #288](https://github.com/dr-dimitri/redoubt/issues/288)

## Serre mit Startwert 1916

Öffne den [Bildvergleich](Beschuss/Serre.html) im lokalen Projekt mit
einem Browser. Er startet nach dem Abziehen des Rauchs. Wähle **Mit Beginn
vergleichen** und schiebe die Trennlinie über Graben und Trichter.
Die Pfeiltasten wechseln den Zeitpunkt. Beim Wechsel der Kamera bleibt
er erhalten. Im zweiten Bild der Hauptfolge ist der Vergleich wegen
des versetzten Ausschnitts ausgeschaltet.

Die Bildfolgen sind **zeilenweise von links nach rechts** zu lesen.
Jedes Einzelbild zeigt 1.024 × 640 Pixel aus dem Spiel. Die beiden
Kameras stehen sich gegenüber. In der Übersicht bezeichnet die 0 im
Dateinamen die Ansicht der ganzen Karte. Im zweiten Bild rückt der
Ausschnitt zum ausgetretenen Weg bei (38,18). Die übrigen sieben Bilder
haben dasselbe Ziel bei B.

| Folge | Blaue Seite | Goldene Seite |
| --- | --- | --- |
| Marsch und Beschuss | [Zoom 2](Beschuss/Bilder/Serre-Blue-2.webp) · [Zoom 10](Beschuss/Bilder/Serre-Blue-10.webp) · [Übersicht](Beschuss/Bilder/Serre-Blue-0.webp) | [Zoom 2](Beschuss/Bilder/Serre-Gold-2.webp) · [Zoom 10](Beschuss/Bilder/Serre-Gold-10.webp) · [Übersicht](Beschuss/Bilder/Serre-Gold-0.webp) |
| Regen und Trocknung | [Zoom 2](Beschuss/Bilder/Regen-Blue-2.webp) · [Zoom 10](Beschuss/Bilder/Regen-Blue-10.webp) | [Zoom 2](Beschuss/Bilder/Regen-Gold-2.webp) · [Zoom 10](Beschuss/Bilder/Regen-Gold-10.webp) |
| Geschütz und Gepäck | [Zoom 2](Beschuss/Bilder/Geraet-Blue-2.webp) · [Zoom 10](Beschuss/Bilder/Geraet-Blue-10.webp) | [Zoom 2](Beschuss/Bilder/Geraet-Gold-2.webp) · [Zoom 10](Beschuss/Bilder/Geraet-Gold-10.webp) |
| Verbindung zu B mit Anzeige | [Zoom 2](Beschuss/Bilder/Verbindung-Blue-2.webp) · [Zoom 10](Beschuss/Bilder/Verbindung-Blue-10.webp) | [Zoom 2](Beschuss/Bilder/Verbindung-Gold-2.webp) · [Zoom 10](Beschuss/Bilder/Verbindung-Gold-10.webp) |
| Dorfhaus in Pozières | [Zoom 2](Beschuss/Bilder/Pozieres-Blue-2.webp) · [Zoom 10](Beschuss/Bilder/Pozieres-Blue-10.webp) | [Zoom 2](Beschuss/Bilder/Pozieres-Gold-2.webp) · [Zoom 10](Beschuss/Bilder/Pozieres-Gold-10.webp) |
| Fort Douaumont | [Zoom 6](Beschuss/Bilder/Douaumont-Blue-6.webp) · [Zoom 10](Beschuss/Bilder/Douaumont-Blue-10.webp) | [Zoom 6](Beschuss/Bilder/Douaumont-Gold-6.webp) · [Zoom 10](Beschuss/Bilder/Douaumont-Gold-10.webp) |
| Schnee am Uschok-Pass | [Zoom 2](Beschuss/Bilder/Uschok-Blue-2.webp) · [Zoom 10](Beschuss/Bilder/Uschok-Blue-10.webp) | [Zoom 2](Beschuss/Bilder/Uschok-Gold-2.webp) · [Zoom 10](Beschuss/Bilder/Uschok-Gold-10.webp) |

Die [Prüfaufstellung](../Core/Practice.cs) hat je Seite einen
Infanterietrupp und eine Feldhaubitze.
[Dieselben Befehle](../Checks/DamageDrill.cs) laufen im Spielkern und
im [Bildtest](../Game/DamageCheck.cs). Vier Schritte ergeben eine Sekunde.

| Bild | Schritt | Was am Hang geschieht |
| ---: | ---: | --- |
| 1 | 0 | Der Graben und die Leiter bei (41,19) sind intakt. |
| 2 | 64 | Die Trupps sind zweimal hin und zurück marschiert. In Reihe 18 liegen die Wege von Spalte 37 bis 39 und von 45 bis 43. |
| 3 | 71 | Die britische Granate trifft die Leiter. Aus der Brustwehr fliegen Holzteile. Der Graben bricht ein. |
| 4 | 83 | Der erste deutsche Treffer bei (40,19) erzeugt einen Trichter und wirft Kreide auf. |
| 5 | 93 + ⅛ s | Der zweite Treffer auf dasselbe Feld verbreitert den Auswurf. Der Spielkern zählt weiterhin genau eine Mulde. |
| 6 | 105 | Drei Rauchwolken überlagern sich. Ihre Mittelpunkte ziehen mit dem Wind. |
| 7 | 144 | Der Rauch ist abgezogen. Trichter, eingestürzte Wand und die übrigen Ausstiege sind sichtbar. |
| 8 | 240 | Die dunkle Nässe am Rand ist zurückgegangen. Schutz und Ausstiege bleiben wie in Bild 7. |

![Acht Zeitpunkte aus britischer Sicht bei B. Die letzte Zeile zeigt die offene Bresche neben dem Trichter.](Beschuss/Bilder/Serre-Blue-2.webp)

## Taktische Folgen

Die Darstellung liest die Folgen aus `BattleView`. Die Tabelle nennt die
Schadensminderung für Fußtrupps. Bei direktem Beschuss gilt zusätzlich
die eigene [Prüfung auf Fehlschuss](Spielhandbuch.md#schutz-bei-direktem-beschuss).
Die bestehenden [Regeln für Artillerietreffer](../Core/Combat.cs)
berücksichtigen auch, ob ein Trupp beim Einschlag noch geschützt war.

| Stelle | Vorher | Nachher |
| --- | --- | --- |
| Trichter (40,19) | Offener Boden, normaler Schritt | 20 % Schutz. Das Verlassen dauert zwei Schritte länger, also ½ s. Der Saum gibt den Nachbarfeldern keinen Schutz. |
| Graben (41,19) | 25 % Schutz und Ausstieg über die Leiter | 0 % Grabenschutz. Der Ausstieg durch die Bresche ist frei. Die Leitern bei (41,16) und (40,22) bleiben benutzbar. |
| Rauch | Freie Sicht bei sonst freier Sichtlinie | Die Dichte entlang der Linie kann Beobachtung und automatische Zielwahl blockieren. Nachbarn bleiben erkennbar. Nach dem Abziehen entfällt die Sperre. |
| Dorfhaus (48,10) | 50 % Schutz bei intaktem Haus mit Besatzung | Bei Dach- und Wandverlust sinkt der Schutz auf 45, 40 und 30 %. Die Ruine bietet 20 % und lässt sich nicht mehr als Haus besetzen. |
| Werk in Verdun | Bei besetztem, angebundenem Zugang je nach Zustand 20, 15 oder 10 zusätzliche Schutzpunkte | Die Ruine bringt 0 Zusatzpunkte. Der Zugang bleibt eroberbar, die Mauer unpassierbar. Der Transport dauert je zerstörtem Werk auf dem Weg 10 s länger. |
| Verbindung zu B | Bei offenem Weg erreichen acht Schuss die Stellung nach 30 s. | Bei Bruch wartet die Lieferung. Mit rechtzeitiger Umleitung kommt sie nach 40 s. Nach der Reparatur gilt wieder der direkte Weg. |

[Rauch und Sicht](../Core/Explosions.cs) verwenden dieselben Werte für
Alter, Wind, Ausdehnung und Dichte wie die [Rauchdarstellung](../Game/Explosions.cs).
Die Wolke zieht je Sekunde 0,225 Felder in x- und −0,085 in y-Richtung.
Die Wirkung endet nach elf Sekunden, bei der Handgranate nach vier.
Die Sichtprüfung summiert auch dünne Schichten. In Bild 5 prüft der
Test eine halbe Sekunde Pause. Position, Größe und Farbe der Partikel,
die Zeit zwischen den Spielschritten und die Bodentextur bleiben gleich.

## Verbindung zu B

Die [Übung](Spielhandbuch.md#verbindung-zu-b) zeigt die Baustelle bei
(38,19) oder (44,19) mit Nachschubanzeige. Die Unterbrechung wird hier
durch den Übungsbefehl ausgelöst. Der [Regeltest](../Checks/ConnectionChecks.cs)
für die Leitung umfasst auch Beschuss.

| Bild | Zeit | Zustand und Lieferung |
| ---: | ---: | --- |
| 1 | 0 s | Drei Felder fehlen. Der Pionier beginnt für 30 Nachschub mit dem Ausbau. |
| 2 | 12 s | Die Verbindung ist offen. Die Anzeige nennt 30 s als Ankunft. |
| 3 | 12 s | Die Mitte bricht ein. Es gibt keinen Liefertermin. |
| 4 | 15 s | Die Umleitung läuft. Die Feldhaubitze hat zwei Schuss verbraucht. Im Vorrat liegen noch 22. |
| 5 | 30 s | Der reguläre Termin verstreicht. Der Vorrat bleibt bei 22. |
| 6 | 40 s | Die acht Schuss kommen an. Der Vorrat steigt auf 30. Die Reparatur kostet 10 Nachschub. |
| 7 | 44 s | Helle Stützen markieren die laufende Arbeit. Der direkte Weg ist noch unterbrochen. |
| 8 | 46 s | Verschalung und Deckung sind zurück. Der nächste direkte Termin liegt bei 60 s. |

Die getrennte Probe `--verbindung` vergleicht freie Leitung, Unterbrechung,
Umleitung und frühzeitige Reparatur bei beiden Seiten. Eine bei 15 s
erhobene Meldung trifft bei freier Leitung sofort ein, bei einer
Unterbrechung erst bei 23 s.

## Boden, Wetter und Ausrüstung

Die [Spurentextur](../Game/Scars.cs) speichert pro Feld 8 × 8 Punkte.
Größe, Richtung und Kante des Auswurfs variieren mit Geschoss und Treffer.
Der Grundradius auf der Oberfläche beträgt bei leichter, Feld- und schwerer
Artillerie 0,94, 1,38 und 1,81 Felder. Bei der Handgranate sind es
0,31 Felder. Weitere beobachtete Treffer vergrößern den jeweiligen
Fächer bis zur vierten Stufe. Die nächste Granate frischt nur die selbst
getroffenen Stellen auf. Die Nässe klingt in 32 Spielsekunden ab.
Die Grube bleibt. Überlappende Ränder flachen zur Nachbarmulde ab.
Gräser und Feldränder knicken um. An den Bäumen hängen erst Äste herab,
dann fallen Blätter weg und helles Bruchholz tritt hervor.
Sichtbare Flammen hinterlassen zusätzlich verkohlte Stellen.

**Regenprobe.** In der Wettervariante mit hoher Intensität laufen die
Trupps wiederholt dieselbe Strecke. Vor dem Regen (Schritt 315), bei
voller Nässe (339), beim Abtrocknen (442) und nach dem Aufklaren (491)
hat die Oberfläche die Sättigung 0,00 / 1,00 / 0,51 / 0,00.
Der geprüfte Marschschritt kostet 3 / 4 / 3 / 3 Spielschritte.
Der nasse Glanz bleibt nach dem Wetterwechsel noch kurz sichtbar.
Nach 24 Sekunden ohne weitere Tritte beginnt die Spur zu verblassen.

**Geräteprobe.** Für vergleichbare Verluste auf beiden Seiten gibt der
Bildtest zwei sichtbare Verlustmeldungen vor. Auf das intakte Geschütz
folgen der Zusammenbruch und die Zustände nach 1,6 und 3,2 Sekunden.
Das Rad liegt flach, die Lafette ist gebrochen. Daneben bleibt Gepäck
liegen. Ein solcher [Fundort](../Game/Remnants.cs) verändert weder
Bewegung noch Schutz. Pro Quadrat von 8 × 8 Feldern bleiben höchstens
vier Stellen erhalten. Ein neuer Einschlag am selben Ort kann sie entfernen.
Die gesondert vom Spielkern gemeldeten Gebäudetrümmer behalten ihre Regeln.

## Gebäude und Schnee

Die [Gegenproben](../Game/DamageSitesCheck.cs) setzen gezielt die
sichtbaren Zustände für beide Perspektiven. So lässt sich dieselbe
Schadensstufe vergleichen, auch wenn sie in der regulären Ausgangslage
fehlt. Diese Folgen zeigen die Darstellung. Die Ladetests und das Duell
prüfen die Auswirkungen von Treffern im laufenden Spiel.

- **Pozières.** Das Haus an der Biegung bei (48,10) hat nacheinander
  150, 120, 82, 41 und 0 Punkte. Das Nachbarhaus behält seinen Zustand.
  Das sechste Bild zeigt die Ruine nach dem Einsturz. Die
  [Schutzwerte](../Core/Buildings.cs) folgen dem Zustand des Hauses.
- **Douaumont.** Die Folge beginnt zum Vergleich mit einem unversehrten
  Werk. Im [Szenario](Verdun-1916.md#werke-und-zugänge) hat es bereits
  Schäden. Dachplatten sacken ab, Bögen brechen und Kuppeln versinken.
  Im Spiel kosten jeweils vier direkte Treffer eine Stufe. Die Flagge
  folgt bis zum letzten stehenden Zustand `Scenario.Ensign(side)`.
  Die Ruine hat keinen Mast. Der Test wechselt an allen fünf Werken
  Besitzer, Schadensstufe und Detailgrad und prüft auch den neutralen Fall.
  Zoom 6 erfasst die Breite des Werks.
- **Uschok-Pass.** Die Schritte 0, 5, 49 und 140 zeigen das Schneefeld,
  den Aufwurf kurz nach dem Treffer bei Schritt 4, den dunklen Grund nach
  Abzug des Rauchs und den gealterten Rand. Im [Materialvergleich](../Game/GroundEffects.cs)
  unterscheidet der Renderer Erde und Schlamm, Wasser, Kreide, Holz,
  Mauerwerk und Schnee. Kreidesplitter, Ziegel, Bretter und Schneekrusten
  haben eigene Formen und Flugbahnen.

## Sichtwechsel und lange Partien

- Der [Vergleich am Kartenrand](../Game/BorderCheck.cs) lässt einen
  verdeckten Trupp stehen oder 24 Schritte lang marschieren. In beiden
  Richtungen stimmen sichtbare Effekte, Bodentextur und Baumzustände
  überein. Für einen Weg müssen beide Endpunkte in aufeinanderfolgenden
  Schritten bekannt sein. Eine zeitweise unsichtbare Rauchwolke wird anhand
  von Kennung und Entstehungszeit wiedererkannt.
- F3 verwirft die persönlichen Spuren. Die spielwirksame Mulde bleibt.
  Beim Neustart ist auch der Graben wieder intakt. Beim Laden entsteht
  die Darstellung neu aus der eigenen Sicht. Persönliche Auswurfmuster,
  Fußspuren und Gepäck sind kein Teil von Spielstand oder Netzwerkprotokoll.
  Der [Ladetest](../Checks/VerdunSaveChecks.cs) prüft Trichter, Bresche und
  Ruine gemeinsam. Im [Duell](../Checks/DuelChecks.cs) erhalten beide
  Spielkerne dieselbe externe Feuerfolge. Nach jedem Zug müssen die
  Prüfsummen übereinstimmen, am Ende auch die drei Mengen beschädigter Felder.
- Die Geometrie ändert sich nur an betroffenen Geländestücken und
  ihren Nachbarn. Der Test trifft dieselbe Stelle nach der ersten Mulde
  weitere 257 Mal. Es bleibt bei einem Eintrag für das Feld. Die
  Geometrie bleibt gleich, die frischen Stellen trocknen ab. Nur bei
  geänderten Pixeln überträgt Godot die gemeinsame Textur als Ganzes.
- Zwei gemeinsame Zeichenaufträge mit je drei Detailstufen zeigen
  liegengebliebenes Gerät und Gepäck. Die Darstellung verwendet bis zu
  128 Staubwolken, 72 Gebäudeteile und 32 zerfallende Geschütze wieder.
  Unter Last oder bei mehr als zwölf Explosionen sinkt zuerst die Zahl
  der Erdklumpen und Randwolken. Im Test mit 128 gleichzeitigen
  Explosionen bleibt mindestens eine zentrale Wolke je Einschlag im
  Puffer. Von acht Verlusten im selben Quadrat bleiben vier Fundorte.

## Herkunft und Rechte

Modelle, Geometrie, Materialien und Aufnahmen sind eigene Arbeiten für
Redoubt, © 2026 dr-dimitri, [MIT](../LICENSE). Die Blender-Skripte
stehen wahlweise unter MIT oder GPL-3.0-or-later. Es wurde kein fremdes
Bild- oder Modellmaterial übernommen. Die Anordnung der Splitter und
die zeitliche Abfolge der Schäden dienen der Lesbarkeit. Historische
Grundlagen und Grenzen der Rekonstruktion stehen in den Dossiers zu
[Serre und Pozières](Somme-1916.md) und [Verdun](Verdun-1916.md).

| Quelle in Blender 5.3.1 | Export für Godot | Kontrolle mit Cycles |
| --- | --- | --- |
| [aftermath.py](../art/aftermath.py) | [Aftermath.glb](../Game/Workshop/Aftermath.glb) mit zwölf Modellen | [Leiter, Gerät, Gepäck, Abstützung und Splitter](Beschuss/Aftermath.png) |
| [forts.py](../art/forts.py) | [Forts.glb](../Game/Workshop/Forts.glb) mit fünf Werken, je stehend und als Ruine in drei Detailstufen | [Alle 30 Modelle](Beschuss/Forts.png) |

Die Zwischenstufen entstehen im [Shader](../Game/Field.gdshader) aus
den in Blender markierten Bauteilen. Die übrigen Bruchstücke und
Explosionskörper stammen aus dem [vorhandenen Bestand](Gelaende.md).

## Prüfung wiederholen

Im Projektstamm mit den [Werkzeugen für macOS](Erweiterungen.md#prüfen-auf-macos)
ausführen. Für Bildfolgen und Kartenvergleiche dient die
[fensterlose Metal-Vorlage](Abnahme.md#messung-wiederholen). Die
[Vollbildmessung](Abnahme.md#messdaten-zum-beschuss) nutzt den normalen
signierten Export.

```sh
blender=/Applications/Blender.app/Contents/MacOS/Blender
for quelle in aftermath forts; do
    "$blender" --background --factory-startup --python-exit-code 1 --python "art/$quelle.py"
done
for modell in Aftermath Forts; do
    "$blender" --background --factory-startup --python-exit-code 1 --python art/render.py -- "$modell"
done
"$GODOT" --headless --path Game --import
python3 build.py checks
python3 build.py debug
python3 build.py macos
checks=Checks/bin/Release/net10.0/Checks.dll
for probe in beschussfolge verbindung verdun-beschuss spielstand verdun-datei netzwerk varianten verdun-front mit-spielen; do
    DOTNET_TieredCompilation=0 dotnet "$checks" "--$probe"
done
python3 -B -m unittest discover -s Checks
spiel=build/Redoubt.app/Contents/MacOS/Redoubt
for probe in pakettest walzentest gefechtstest hangtest; do
    "$spiel" --headless -- "--$probe"
done
"$spiel" --headless -- --hangtest --beschussfolge
```

```sh
testapp=build/288/Test.app/Contents/MacOS/Redoubt
ziel="$HOME/Library/Containers/org.redoubt.game/Data/Pruefungen/Feld288"
mkdir -p "$ziel"
beschuss_metal() {
    local aufloesung="$1"
    shift
    "$testapp" --headless --rendering-method forward_plus --rendering-driver metal \
        --windowed --resolution "$aufloesung" -- "$@"
}
for probe in hangtest landkarten; do
    beschuss_metal 1536x960 "--$probe" --beschussfolge --alle-orte --bildtest --klein --aufnahme="$ziel"
done
beschuss_metal 1024x640 --hangtest --bildtest --klein
for probe in waffen effekte ausstattung; do
    beschuss_metal 1024x640 --benchmark "--$probe"
    beschuss_metal 1024x640 --benchmark "--$probe" --pozieres
done
beschuss_metal 1536x960 --landkarten --alle-orte --ebenen
for probe in qualitaetstest randprobe; do
    beschuss_metal 3456x2168 --landkarten --alle-orte "--$probe"
done
```
