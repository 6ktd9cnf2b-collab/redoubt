# Boden und Vegetation in Redoubt

[Game/Soil.png](../Game/Soil.png) wurde am 13. Dezember 2026 mit dem integrierten ImageGen-Werkzeug für Redoubt erzeugt. Die Datei enthält eine generierte Bodenoberfläche mit 1254 × 1254 Pixeln. Es wurden keine fremden Bilder oder Texturen als Eingabe verwendet. Die Datei wird mit Redoubt unter der [MIT-Lizenz](../LICENSE) weitergegeben.

Die ergänzende [Wiesentextur](../Game/Meadow.png) entstand am 14. Dezember 2026 mit ImageGen aus dem unten dokumentierten Text ohne Bildvorlage. Die Datei enthält 1254 × 1254 Pixel. Beide Texturen, die selbst modellierten Pflanzen und die Vorschaubilder aus dem Spiel werden mit Redoubt unter der [MIT-Lizenz](../LICENSE) weitergegeben.

## Gehölze, Grasnarbe und Hinterland

Alle neuen Geometrien und Oberflächen für #286
sind eigene Arbeiten für Redoubt (dr-dimitri, 2026). Für die folgenden Dateien,
ihre Godot-Importe und die [Spielaufnahmen](Landkarten.md#serre-im-spielzoom)
gilt die [MIT-Lizenz](../LICENSE). Die Blender-Skripte können gemäß ihrem
Dateikopf auch unter GPL-3.0-or-later verwendet werden. Historische Bilder
dienten nur zur Recherche. Weder Texturfotos noch Fremdmodelle flossen in
die neuen Dateien ein.

| Quelle und Ausgabe | Inhalt und Verwendung |
| --- | --- |
| [canopy.py](../art/canopy.py) → [Canopy.glb](../Game/Workshop/Canopy.glb) | Fünf Baumformen von `Tree9L` bis `Tree13L`, gebogene Gräser `RushL` und ein normierter Geländestreifen `Hinterland`. In den drei Detailstufen teilen die Bäume Stamm, Gabeln und Ansatzpunkte. Blattfalten, Randlicht und der Schatten am Stiel sind im Netz und den Vertexfarben angelegt. |
| [bake.py](../art/bake.py) → [CutSod.png](../Game/Workshop/CutSod.png) | Cycles projiziert das Relief von Erdschollen, Wurzeln und Bruchkanten auf 1.024 × 1.024 Pixel. Rot und Grün speichern vorzeichenbehaftete Neigungen, Blau die Höhe. Der Boden nutzt dieselbe Struktur für Farbe, Glanz und Normalen. |

Die [Geländemodelle](../Game/TerrainModels.cs) teilen sich je Modell und
Region ein MultiMesh. Bei orthografischer Projektion bestimmt die
Bildhöhe in Feldern die sichtbare Größe. Kronen, Leitern, Verschalung,
Unterstände, Gartenmauern und Häuser behalten die mittlere Stufe bei
Zoom 10. Für sie gelten die bisherigen Schaltschwellen geteilt durch 0,65.
Einzelne Halme und Trichterränder wechseln weiter bei 3,8 und 10.
Der Aushub folgt der jeweiligen Grabenlinie. Schräg gestreckte Trichter
verwenden dieselbe Transformation für Boden und Rand.

Vier [Randstreifen](../Game/Hinterland.cs) schließen an das Höhenfeld an.
Die äußeren Bäume werfen keine Schatten. In der ruhenden Verdun-Übersicht
genügen die beiden vorberechneten Lichtansichten für das Hinterland.
Der [Shader](../Game/Outskirts.gdshaderinc) mischt den äußeren Boden
bereits vor der Naht in die dichte Oberfläche. Die feine Grenzlinie liegt
eine halbe Zelle jenseits der letzten spielbaren Feldmitte.

Die folgenden Befehle laufen vom Projektverzeichnis aus. Der zweite
erzeugt die Modellansicht in `build/blender/Canopy.png`. Der dritte
berechnet nur die hier beschriebene Kachel.

```sh
blender -b --factory-startup --python-exit-code 1 --python art/canopy.py
blender -b --factory-startup --python-exit-code 1 --python art/render.py -- Canopy
blender -b --factory-startup --python-exit-code 1 --python-expr "import sys; sys.path.insert(0,'art'); sys.dont_write_bytecode=True; from bake import bake; bake('CutSod',1024)"
```

## Kanal von Nimy

Auf der [Karte von Nimy](../Core/Nimy.cs) folgt der Kanal der Zeile 21
und ist fünf Felder breit. Die [Quellen und die Vereinfachungen der
Ortslage](Mons-1914.md) beschreiben den Stand vom 23. August 1914.
Die Felder, Obstgärten und Feldgehölze liegen im
[Geländeprofil](../Core/Landscapes.cs).

[nimy.py](../art/nimy.py) erzeugt die 109 eigenen Netze in
[Nimy.glb](../Game/Workshop/Nimy.glb). Dazu gehören die sommerlichen
Obstbäume und Alleebäume `Tree14L` und `Tree15L`. Das Skript verwendet die
[Blender-Lizenzwahl](../THIRD_PARTY_NOTICES.md#blender-skripte).
Für die Modelle und Shader gilt die [MIT-Lizenz](../LICENSE).
Die Option `--proof` rendert zusätzlich alle Varianten mit Cycles
nach `build/Nimy-Modelle.png`.

```sh
blender -b --factory-startup --python-exit-code 1 --python art/nimy.py -- --proof
```

In [NimyCanal.cs](../Game/NimyCanal.cs) liegt die Wasserfläche 0,37
Felder unter den Brückendecks. Das Gelände fällt darunter bis auf
−0,72 ab. Figuren und Markierungen folgen der begehbaren Oberfläche.
Die Zugbrücke bei A hat zwei gespiegelte Flügel. Bei B liegen zwei
feste Gleisträger nebeneinander. Das Deck bei C schwenkt um den
südlichen Pfeiler. Der [Spielkern](../Core/Bridges.cs) bestimmt
die Durchgängigkeit und den Öffnungsgrad. Die Darstellung interpoliert
zwischen aufeinanderfolgenden Beobachtungen. Ein Ausrufezeichen auf
rotem Grund am Ufer kennzeichnet eine angebrachte Ladung. Nach einer Sprengung
bleiben die Widerlager und gebrochene Deckteile im Wasser stehen.

Die [Wasseroberfläche](../Game/NimyWater.gdshader) bildet Wellen,
Uferlicht und den Umriss der öffentlich sichtbaren Brücken ab. So kann
kein verborgener Trupp in einer Spiegelung erscheinen. Strömung und
[Lokdampf](../Game/NimySteam.gdshader) folgen der Simulationszeit.
Im Dunst verändern sich Licht und Tiefennebel mit dem Wert aus
`BattleView.Mist`. Brücken, Lastkähne, Lok und Häuser nutzen die drei
Detailstufen für markante Bauwerke. Die Ufer und Schwellen wechseln
mit der übrigen Bodenauflösung. Das Schleusenhaus und die Werkstätten
haben jeweils fünf Schadensstufen und sind unbeflaggte Zivilgebäude.

Der [Kanaltest](../Game/NimyCanalCheck.cs) läuft mit
`--headless --rendering-method forward_plus --rendering-driver metal`
und den Spielargumenten `--nimytest --kanaltest --nativ-3d`.
`--aufnahme=<Verzeichnis>` speichert die Ansichten. Der Test wechselt
die Brückenzustände nur in der beobachteten Ansicht und vergleicht
die RGB-Werte bei gleicher Kamera. Er prüft beide Blickrichtungen,
die Modelle, den Dunst und den bündigen Anschluss an die Gleise.
Die Lastprobe am Bahndamm stellt die Feldeinheiten der zweiten
Mission in zwei Reihen je Ufer auf.

Die Messungen stammen aus einer eigenen, signierten Kopie des Exports
mit der [fensterlosen Metal-Testvorlage](Abnahme.md#getrennte-kontrolle-ohne-fenster).
Die reguläre App verwendet die offizielle Godot-Vorlage. Der Prüflauf auf
einem Apple M2 Pro nutzte Godot 4.8 .NET, Metal 4.0 und Forward+ bei
1.440 × 900 Pixeln mit nativer 3D-Auflösung. Je Ansicht folgten auf
24 Bilder zum Aufwärmen 96 Messbilder mit langsam drehender Kamera und
ausgeblendeter Oberfläche. Die Simulation stand währenddessen still.
Median und 95. Perzentil messen die Zeit bis zur Bildausgabe.
CPU und GPU zeigen Godots mittlere Renderzeit der beteiligten Viewports.

| Ansicht | Zoom | Median in ms | 95. Perzentil in ms | CPU in ms | GPU in ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Übersicht | 58,84 | 15,51 | 16,57 | 0,24 | 14,72 |
| Rangierlok am Kartenrand | 7 | 6,32 | 8,58 | 0,15 | 5,80 |
| Gleisträger im Detail | 3 | 4,71 | 6,55 | 0,18 | 3,88 |
| Drehbrücke | 10 | 6,34 | 7,62 | 0,14 | 5,89 |
| Bahndamm mit 26 Feldeinheiten | 9 | 7,94 | 9,07 | 0,26 | 7,20 |

Bei 1.920 × 1.200 Pixeln und denselben Kamerafahrten lag der Median
am Bahndamm bei 11,06 ms und das 95. Perzentil bei 12,44 ms. In der
Gesamtübersicht waren es 17,90 ms und 19,43 ms. Damit überschritt die
Übersicht bei dieser festen Auflösung die 16,67 ms pro Bild für 60 FPS.
Die Werte beschreiben die Grafiklast im Testaufbau. Im Spiel kommen
Simulation und Oberfläche hinzu, die 3D-Auflösung kann sich anpassen.

## Graben C in Pozières

Die [Startansicht](screenshots/spiel/pozieres-start.webp) zeigt das ganze
Schlachtfeld. Die Aufnahmen bei [Zoom 9](screenshots/spiel/graben-c.webp)
und [Zoom 25](screenshots/spiel/graben-c-fern.webp) zeigen denselben Moment
der Grabenherrschaft im macOS-Export vom 20. Dezember 2026. Die Bilder
aus [Benchmark.cs](../Game/Benchmark.cs) wurden von 3456 × 2168 auf
1600 Pixel Breite verkleinert. Die Nahaufnahmen von [Granattrichter](screenshots/spiel/graben-c-trichter.webp),
[Holzverschalung](screenshots/spiel/graben-c-verschalung.webp),
[Gartenbäumen](screenshots/spiel/graben-c-garten.webp),
[Dachrauch](screenshots/spiel/graben-c-rauch.webp),
[Kisten](screenshots/spiel/graben-c-kisten.webp),
[aufgewühlter Erde](screenshots/spiel/graben-c-erde.webp),
[Grabenrand](screenshots/spiel/graben-c-boeschung.webp),
[Dorfdunst](screenshots/spiel/graben-c-dunst.webp)
und [Fahrspuren](screenshots/spiel/graben-c-strasse.webp) zeigen denselben
Spielstand bei 1360 Pixeln Bildbreite. Die Bilder und die für Redoubt gezeichneten
Porträts der [alliierten](../Game/Workshop/AlliedProfile.svg) und
[deutschen Infanterie](../Game/Workshop/GermanProfile.svg) stehen unter
der [MIT-Lizenz](../LICENSE). Die Titelschrift lädt das Spiel aus macOS.

Der [Vergleich der Kontextleisten](screenshots/spiel/kontextleiste.webp)
zeigt die unteren 280 Pixel aus vier eigenen Aufnahmen des macOS-Exports
vom 20. Dezember 2026 in halber Größe. Der [Prüflauf](Erweiterungen.md#kontextleiste-auf-allen-karten-prüfen)
lieferte von oben nach unten `Medic.png` der Alliierten, `Dauerfeuer.png`
und `Zug.png` der deutschen Seite sowie `Gemischt.png` der Alliierten.
Die Abzeichen stammen aus [Emblems.cs](../Game/Emblems.cs). Für die
Aufnahmen und die Symbole gilt die [MIT-Lizenz](../LICENSE).

Beim Herauszoomen bleibt die 3D-Landschaft bis zum bisherigen maximalen
Bildausschnitt sichtbar. Der automatische Wechsel zur Papierkarte mit
Höhenlinien entfällt. Die Minikarte und die taktische Karte auf **Tab**
bleiben unverändert. Das interpolierte [Höhenprofil](Hoehenprofile.md)
aus heutigen Messwerten von © IGN, RGE ALTI® bestimmt weiterhin die Form
des Geländes. Über den zweiten UV-Kanal erhält der [Bodenshader](../Game/Ground.gdshader)
die Dichte des zusätzlichen Bewuchses bei C. So bleiben die dunklen
Grasansätze sichtbar, wenn in der Ferne die einzelnen Halme verschwinden.

Die [Grabenbauteile](../art/works.py) und [Dorfhäuser](../art/scenery.py)
verwenden die vorhandenen Materialtexturen. Beide Modellgruppen sind
gemeinsame Bestandteile mehrerer Karten. Von den drei schwelenden Dächern
in Pozières erhält nur das Haus bei (41,21) auf der Grabenkarte die dichte
Rauchfahne `RoofPlume` aus [effects.py](../art/effects.py). Die beiden
anderen Dächer und die HQ-Variante behalten die dünnen Rauchfäden.
[RoofSmoke.cs](../Game/RoofSmoke.cs) zeigt den Rauch bei sichtbarem Haus
in den Schadensstufen `Broken` und `Gutted`. Beim Herauszoomen verblasst
er zwischen den Kameragrößen 11 und 15. [RoofPlume.gdshader](../Game/RoofPlume.gdshader)
bewegt die Schwaden und die Glut im Takt der Spielzeit. In der Pause
stehen beide still.

Über den Gärten liegt eine dünne Schicht Staub. Für jeden Bildpunkt
berechnet [VillageHaze.gdshader](../Game/VillageHaze.gdshader), wie weit
der Blick durch den Dunst bis zum ersten Dach, Baum oder Bodenstück reicht.
Die drei Blender-Modelle umschließen denselben Raum. So bleibt die Schicht
beim Drehen und Zoomen am Dorf. Die Farbe reicht vom warmen Streiflicht
über den Gärten bis zum kühleren Schatten hinter den Häusern. Wie der
Dachrauch verblasst der Dunst zwischen Zoom 11 und 15.

Die beiden Gartenbäume aus [landscape.py](../art/landscape.py) haben
niedrige Astgabeln und unterschiedlich stark ausgebrochene Kronen.
[TerrainModels.cs](../Game/TerrainModels.cs) setzt die Stämme mittig
auf die gesperrten Felder der Grabenkarte. Beim Wechsel der Detailstufe
bleiben die Ansatzpunkte der Zweige erhalten. In der Nähe sind die
einzelnen Blätter entlang der Mittelrippe gefaltet.

Die beiden tiefen Granattrichter vor C stammen aus [landscape.py](../art/landscape.py).
Die Raster `Bowl3` und `Bowl4` geben die unregelmäßige Form des Aushubs,
den feuchten Rand und die Wasserlinie vor. [TerrainModels.cs](../Game/TerrainModels.cs)
dreht und streckt die Erdklumpen aus `Rim3L` und `Rim4L` zusammen mit dem
jeweiligen Raster. Beim Zoomen bleibt so der Rand an derselben Stelle.

Im Vorfeld setzt [Gardens.cs](../Game/Gardens.cs) abgerissene Grasnarben
und ausgeworfene Lehmschollen in lockeren Gruppen. Der Bodenshader mischt
die feuchten Furchen mit der Wiese. Die Pfützen und Radspuren bleiben
ausgespart. Der [Shader der Erdschollen](../Game/Rim.gdshader) legt die
einzelnen Bruchstücke auf die Dreiecke des aktuellen Geländes. Neue
Trichter, sichtbare Bauten und Ruinen verdrängen die Gruppen am jeweiligen Ort.

An den Böschungen bestimmt dieselbe Funktion `Slump` die Höhe und Breite
des Erdwalls, die Verteilung der Kreide und die Lage der Sandsäcke.
In den Lücken an der Brustwehr tritt die Verschalung hervor. Der Graben
behält seine Mittellinie, die Höhe des Laufwegs und die Leiteröffnungen.

Nur Graben C in Pozières erhält die beiden Wandvarianten `Lining` und
`LiningPatch` aus Blender. [Trenchwork.cs](../Game/Trenchwork.cs) ordnet
die Bretter und Querstreben auch an den runden Grabenenden an und lässt
die Leitern frei. Die Laufbretter folgen dort der Breite der Rundung.
Eine einzelne Kiste und ein Stapel aus zwei Kisten stehen seitlich
auf den Bohlen. [Banks.gdshader](../Game/Banks.gdshader) unterscheidet
die feuchten Kufen von den helleren Deckelbrettern. Stürzt ein Feld ein,
verschwinden die Kisten dort zusammen mit der Verschalung.
Die Modelle stehen unter der [MIT-Lizenz](../LICENSE).

Auf der gesamten Grabenkarte von Pozières steht die [Sonne](../Game/Main.cs)
21 Grad über dem Horizont. [Weather.gdshaderinc](../Game/Weather.gdshaderinc)
lässt schmale Lücken in der Wolkendecke über die Landschaft ziehen.
Boden, Pflanzen und Uniformen wechseln an denselben Stellen vom kühlen
Schatten ins warme Licht. Die [historischen Bezüge und gestalterischen
Entscheidungen](Somme-1916.md) sind für die Schlacht festgehalten.

Auf der Grabenkarte von Pozières wachsen zwischen den Gräsern der Grundschicht
gebogene Halme, Blattrosetten und einzelne Blütenstände. Die [Verteilung](../Game/Landscape.cs)
folgt der Bodenbedeckung und spart Spuren und steile Grabenränder aus.
Der zweite UV-Kanal speichert neben der Höhe das Gewicht der Pflanzengruppen.
Damit bleibt die dunklere Bodenfarbe beim Herauszoomen erhalten. Die kleinen
Gruppen verschwinden bis Zoom 18, die niedrigen Sträucher bis Zoom 25.
Alle Formen stammen aus [landscape.py](../art/landscape.py).

Die [Gartenmauern und Schutthaufen](../art/gardens.py) bestehen aus vier
Mauerformen und drei Gruppen von Bruchstücken. [Gardens.cs](../Game/Gardens.cs)
setzt die Mauern entlang der Feldgrenzen. Die Trümmer folgen dem Höhenprofil
über denselben Shader wie die Trichterränder. Sichtbare Bauten, Ruinen
und neue Trichter verdrängen die betroffenen Stücke. Die Modelle wurden
für Redoubt in Blender erstellt und stehen wie die übrige Landschaft
unter der [MIT-Lizenz](../LICENSE).

Auf dem Seitenweg neben C vertieft [Landscape.cs](../Game/Landscape.cs)
beide Radspuren im Höhenraster. Der Bodenshader verwendet den Abstand
zur selben gebogenen Mittellinie für feuchten Lehm, die Wasserflächen
und ihre trüben Ränder. Die Pfützen bleiben beim Schwenken an Ort und
Stelle. Nur die Lichtreflexe bewegen sich.

Die vier Dorfhaustypen zeigen je nach Schaden gebrochene Ziegelreihen,
aufgesplitterte Sparren, beschädigte Schornsteine und abgelösten Putz.
Die Fenster bleiben bei Besetzung nutzbar. Größe und Verteilung der
Schutthaufen sind Teil des Modells und ändern weder Wegfindung noch Deckung.

## Modelle und Oberflächen aus Blender

Für den [Grafikvergleich](Abnahme.md) vom 14. Dezember 2026 entstanden
alle neuen Formen und Texturen im Projekt. Die Python-Skripte
verwenden keine externen Modelle oder Bildvorlagen. Für die Blender-Skripte
gilt die [Lizenzwahl zwischen MIT und GPL ab Version 3](../THIRD_PARTY_NOTICES.md#blender-skripte).
Die [Modelle und Texturen](../Game/Workshop) sowie die Spielaufnahmen des
[Prototyps](screenshots/blender) und des [Ausbaus](screenshots/ausbau)
stehen unter der [MIT-Lizenz](../LICENSE).

* [copse.py](../art/copse.py) erzeugt für
  [Copse.glb](../Game/Workshop/Copse.glb) das niedrige Laubgehölz der
  neuen Übungskarten. Die zehn Triebe behalten ihre Ansatzpunkte über
  alle drei Detailstufen. Es verwendet das vorhandene Rindenmaterial.
  Die [Vorschau von Longueval](../Game/Longueval.png) und die
  [Vorschau von Serre](../Game/Serre.png) stammen aus dem eigenen
  Echtzeitbild ohne Bedienleiste. Modell und Bilder sind eigene
  Arbeiten für Redoubt unter der [MIT-Lizenz](../LICENSE).

  ```sh
  blender -b --factory-startup --python-exit-code 1 --python art/copse.py
  blender -b --factory-startup --python-exit-code 1 --python art/render.py -- Copse
  ```

* [lochnagar.py](../art/lochnagar.py) erzeugt für
  [Lochnagar.glb](../Game/Workshop/Lochnagar.glb) die Kreidebrocken
  und Erdschollen des Großkraters in drei Detailstufen. Alle Stufen
  behalten dieselben großen Bruchstücke. [Rim.gdshader](../Game/Rim.gdshader)
  setzt ihre Unterseiten auf das Geländeraster. Die Mulde und der
  Wall folgen in allen Stufen dem [Profil im Spielkern](../Core/LaBoisselle.cs).
  Modell, Profil und [Vorschau](../Game/LaBoisselle.png) sind eigene
  Arbeiten für Redoubt unter der [MIT-Lizenz](../LICENSE).
* [workshop.py](../art/workshop.py) baut die Kaserne in fünf
  Schadensstufen, einen verformten Sandsack und die Uniformröcke,
  Helme und Gepäckstücke aller vier Bodentrupparten beider Seiten.
  Jedes Modell liegt in drei Detailstufen
  in [Models.glb](../Game/Workshop/Models.glb). Bei einer Kameragröße
  unter 3,8 nutzt Godot die feinen Modelle, ab 10 die einfachsten.
  Die Kleidung folgt den bisherigen Bewegungen der Figuren.
* [aftermath.py](../art/aftermath.py) liefert zwölf Modelle in
  [Aftermath.glb](../Game/Workshop/Aftermath.glb). Lafette, Gepäck und
  gebrochene Leiter haben je drei Detailstufen. Dazu kommen eine Abstützung,
  ein Kreidesplitter und ein Stück Schneekruste. Die nach einem Treffer
  absinkenden Bauteile der [Verduner Werke](Verdun-1916.md#werke-und-zugänge)
  stammen aus [forts.py](../art/forts.py). Die [Bildfolgen und der
  Rechtenachweis](Beschuss.md#herkunft-und-rechte) gehören zur Abnahme von #288.
* [effects.py](../art/effects.py) erzeugt 50 Modelle für
  [Effects.glb](../Game/Workshop/Effects.glb). Dazu gehören je drei
  Detailstufen von Bajonett, Dachrauch und Dunst sowie je vier Explosionsformen
  für Handgranaten, leichte Artillerie, Feldartillerie, schwere Artillerie
  und Flammenwerfer. Jede Form hat zwei Detailstufen mit identischer
  Anordnung der Wolken. Godot wechselt bei Kameragröße 10 zur gröberen
  Form. [Burst.gdshader](../Game/Burst.gdshader) bewegt den Staubring,
  die aufsteigenden Wolken, Erdauswurf, Lichtkern und Funken. Die
  länger sichtbare Rauchwolke folgt weiterhin der Sichtberechnung.
  Das Fluglicht `Tracer` hat eine helle Spitze und einen schmal
  auslaufenden Schweif. Es folgt der Bewegungsrichtung. Bei großem
  Kartenausschnitt wächst das Modell mit der Kameragröße, damit die
  Spitze sichtbar bleibt. [Blast.gdshader](../Game/Blast.gdshader)
  zeichnet einen weichen Lichtschein um die Spitze.
* [scenery.py](../art/scenery.py) erzeugt 114 Varianten in
  [Scenery.glb](../Game/Workshop/Scenery.glb). Dazu gehören das HQ,
  vier Haustypen, die Flugzeughalle, der Grabenunterstand, die
  Waffenfabrik und beide Doppeldecker. Die
  [Flaggen](Somme-1916.md#flaggen-der-hauptquartiere) am HQ und
  an den Kasernen teilen sich das Tuch aus Blender. Die
  [Shaderfunktionen](../Game/Ensign.gdshaderinc) zeichnen die Farben
  und Sterne und bewegen das Tuch im Wind.
* [ordnance.py](../art/ordnance.py) erzeugt die 48 Modelle in
  [Ordnance.glb](../Game/Workshop/Ordnance.glb). Für jedes der acht
  [Waffenvorbilder](Somme-1916.md#mg-und-artillerie-im-juli-1916)
  gibt es eine bemannte und eine zerstörte Fassung in drei Detailstufen.
  Räder und Helme nutzen dieselben Blender-Funktionen wie die übrigen Modelle.
  Die Gewichte im Alphakanal unterscheiden Schulter, Ellbogen und Hand.
* [drill.py](../art/drill.py) erzeugt die drei Stufen des Verbandpäckchens in
  [Dressing.glb](../Game/Workshop/Dressing.glb). Blender tastet fünf
  Bewegungen mit je 25 Stützstellen ab. [DrillClips.cs](../Game/Workshop/DrillClips.cs)
  enthält die Werte für Handzeichen, Abstützen, Verbinden, Laden und Gurtzufuhr.
  Die [Serre-Folgen](Trupps.md) zeigen das Zusammenspiel mit den Figuren.
* [works.py](../art/works.py) erzeugt 135 Modelle in
  [Works.glb](../Game/Workshop/Works.glb). Bohlenwege, Kisten, Wandsegmente
  und Leitern folgen der Mittellinie des Grabens. Beim Einsturz
  ersetzt ein Haufen aus Erde und gebrochenen Brettern die Teile des
  betroffenen Feldes. Für Stacheldraht und Sandsackwälle gibt es je
  16 Verbindungsformen in drei Detailstufen. Hinzu kommen beide
  Beobachtungsballone mit Bodenstation, Trümmer und einzelne Bruchstücke.
* [landscape.py](../art/landscape.py) erzeugt 77 Modelle in
  [Landscape.glb](../Game/Workshop/Landscape.glb). Sechs Baumformen,
  fünf Trichterränder, vier Gartenmauern, drei Trümmergruppen, drei
  Gruppen aus Grasnarben, Lehm und Kreide sowie ein Strauch haben jeweils
  drei Detailstufen. Hinzu kommen fünf Höhenraster,
  ein Stein und fünf Pflanzengruppen.
  Alle Formen und Materialien sind eigene Entwürfe. Der beschädigte
  Baumbestand und einzelne belaubte Bäume in Pozières folgen den
  [Kartenbeschreibungen](Somme-1916.md). Die Anordnung einzelner Äste,
  Erdbrocken und Pfützen ist gestalterisch gewählt.
* [bake.py](../art/bake.py) erzeugt Reliefs und überträgt sie mit
  Cycles auf flache Texturen. [Timber](../Game/Workshop/Timber.png)
  liefert Holzmaserung für die Baracke. [Planks](../Game/Workshop/Planks.png)
  zeigt ausgewaschene Fasern und Risse an den Grabenwänden, Laufbrettern
  und Leitern. [Loam](../Game/Workshop/Loam.png)
  modelliert die Oberfläche der Erde. [Sward](../Game/Workshop/Sward.png)
  gibt dem liegenden Gras Struktur, [Bark](../Game/Workshop/Bark.png)
  bildet die Furchen in der Rinde ab. Alle fünf haben 1024 × 1024 Pixel.
  [Linen](../Game/Workshop/Linen.png) ergänzt Gewebestruktur auf
  Sandsäcken und Kleidung mit 512 × 512 Pixeln. Rot und Grün speichern
  die beiden seitlichen Komponenten der Normalen, Blau die Höhe.
  Die Bilder enthalten keine feste Beleuchtung. Godot berechnet Licht,
  Feuchtigkeit und Schatten für die aktuelle Ansicht.

## Vom Höhenfeld zum Spielbild

[Relief.cs](../Core/Relief.cs) interpoliert die [Höhenprofile des IGN](Hoehenprofile.md).
Die Grundfläche trägt das Bauraster und die Sichtmaske. Die Kamera
berücksichtigt beim Drehen die Höhe über und unter dem Kartenmittelpunkt.
Für Marschbefehle schneidet der Mausstrahl die verfeinerte Oberfläche mit
Trichtern, Gräben und der Y-Schlucht. Ein Klick direkt auf eine projizierte
Feldmitte trifft diese auch hinter einer Böschung. Für Bauaufträge
entscheidet die sichtbare Rasterfläche.

[Landscape.cs](../Game/Landscape.cs) erzeugt das Gelände mit acht Unterteilungen pro Achse und Spielfeld. Das Höhenfeld stützt auch Trupps und Markierungen. Eine gemeinsame Verteilung bestimmt, wo Wiesentextur, Halme und Fruchtstände erscheinen. Der Shader [Ground.gdshader](../Game/Ground.gdshader) mischt je zwei unterschiedlich gedrehte und skalierte Ausschnitte. Mipmaps und anisotrope Filterung reduzieren das Flimmern in der schrägen Ansicht. Fahrspuren, Auswurf, feuchte und trockene Trichter setzen sich von den Flächen dazwischen ab.

Das Gelände besteht aus Kacheln mit höchstens 12 × 12 Spielfeldern. So kann Godot beim Heranzoomen ganze Abschnitte außerhalb des Bildes auslassen. Benachbarte Kacheln lesen Höhe und Oberflächennormale am gemeinsamen Rand aus demselben Höhenfeld. Die Dreiecke verlaufen entlang derselben Diagonale, die auch `FloorAt` für die Position der Figuren verwendet.

Die Farbkanäle der Geländepunkte halten in der Reihenfolge RGBA Weg, aufgewühlten Boden, Wasser und Bewuchs fest. Die UV-Koordinaten speichern den Abstand zur nächsten Straßenachse und die Stärke des Aushubs. Damit folgen die Fahrspuren auch auf den Nebenstraßen dem Gelände.

[TerrainModels.cs](../Game/TerrainModels.cs) liest die drei Mulden als
Raster mit je 33 × 33 Punkten aus Blender. Die Höhe beschreibt die Form
relativ zur Trichtertiefe im Spielkern. Rot, Grün und Blau markieren
Schlamm, Auswurf und Wasser. Lage, Drehung und Größe jedes Trichters
bestimmen zugleich die Verteilung der Erdbrocken am Rand.
[Rim.gdshader](../Game/Rim.gdshader) legt diese auf dieselben
Bodendreiecke, auf denen die Trupps stehen. So liegen die Ränder auch
bei benachbarten Trichtern am Hang auf. Die Höhenprofile, Feldmitten,
Deckung und Ausstiegszeiten bleiben erhalten.

[Scars.cs](../Game/Scars.cs) schreibt Spuren in eine Textur mit acht
Bildpunkten pro Feld und Achse. Rot hält die Überlagerung der Auswurfzonen
fest, Grün die Schritte, Blau Brandspuren und Alpha die Frische der Erde.
In Verdun beanspruchen die vier Kanäle zusammen 4.147.200 Byte je Kopie.
Die Ränder benachbarter Mulden teilen sich den höheren der beiden Wälle.
Zur Nachbarmulde hin sinkt er ab. Neue Mulden verändern nur die umliegenden
Geländestücke und ihre Normalen. Bei einem zweiten Treffer bleibt das
Höhenfeld erhalten. Die Oberfläche verändert sich weiter.

Wiederholte Märsche treten das Gras nieder. Regen füllt die ausgetretenen
Rinnen. Ein Wegstück erscheint nur, wenn derselbe Trupp in zwei unmittelbar
aufeinanderfolgenden Schritten sichtbar war. Ein im Nebel verschwundener
Trupp hinterlässt also keinen Weg bis zum nächsten Sichtkontakt. Bei F3 und
Neustart löscht das Spiel die persönlichen Spuren. Welche Schäden tatsächlich
Deckung bieten, zeigt der [Vergleich am Hang](Beschuss.md#taktische-folgen).

Gras und Figuren teilen sich den Zentimetermaßstab
`Troops.Centimetre`. Als Obergrenzen für die Darstellung gelten 20 cm
für Halme und 28 cm für einzelne Ähren. An Böschungen wachsen die
Büschel kürzer. An steilen Kanten lässt das Spiel sie weg.
[Meadow.gdshader](../Game/Meadow.gdshader) bewegt die Spitzen seitlich
im Wind. Bei Zoom 2 und 5 besteht jedes Büschel aus 14 Halmen.
Zwischen 5,5 und 10 schrumpfen neun Halme und die Ähren bis auf ihren
Ursprung. Die übrigen fünf folgen zwischen 13,75 und 25. Erst am Ende
dieser Übergänge blendet Godot die ganze Gruppe aus. Das Flächenmuster
bleibt sichtbar.

Für Erde, Staub und Rauch erzeugt das Spiel pro Karte ein gemeinsames Raster mit 512 × 512 Zufallswerten. [Grain.gdshaderinc](../Game/Grain.gdshaderinc) interpoliert die vier Nachbarwerte über den Texturfilter. Das Zufallsraster hat den festen Startwert 1916. Für Bäume und Trichter leitet das Spiel separate Startwerte aus den Feldkoordinaten ab. Damit bleiben ihre Formen beim Wechsel der Spielart erhalten. Für die breiteren Muster der Straßen, Erdflächen und Wolkenschatten genügen die Geländepunkte als Stützstellen.

[Explosions.cs](../Game/Explosions.cs) blendet bei Rauch zwischen Zoom 6 und 10 drei der elf überlagerten Schichten aus, zwischen 14 und 20 zwei weitere. Sechs Schichten bleiben in allen Ansichten sichtbar. Kleine Erdklumpen schrumpfen zwischen 14 und 22. Die Sichtprüfung im Spielkern verwendet über alle Detailstufen denselben Radius und dieselbe Dauer.

Unter den undurchsichtigen Bedienleisten spart der Bodenshader die Materialberechnung aus. Er lässt sechs logische Bildpunkte Abstand zur sichtbaren Fläche. Die Geometrie und die Tiefenwerte bleiben erhalten. Klappt man die Liste ein, wird der frei werdende Streifen wieder vollständig gezeichnet. Ohne Bedienleiste und in der Ansicht nach Spielende gilt das für das ganze Bild.

Ab vier Millionen Bildpunkten nutzt die 3D-Ansicht FXAA und eine niedrigere Stufe der Umgebungsverdeckung mit einem Glättungsdurchgang. Kleinere Fenster nutzen weiterhin zweifaches MSAA und zwei Durchgänge. Maßgeblich ist die Fenstergröße. Beim Zoomen bleibt die Einstellung konstant. Alle Stufen rendern die volle Bildfläche. Die Bedienoberfläche liegt über dem 3D-Bild und behält ihre eigene Skalierung.

Die zwei Beleuchtungen, vorbeiziehende Wolkenschatten, Wind und Bodennässe sind gestalterische Entscheidungen. [Weather.gdshaderinc](../Game/Weather.gdshaderinc) berechnet die Wolkenschatten aus den Weltkoordinaten. Boden, Bäume, Gräben, Gebäude und Trupps werden unter derselben Wolke gemeinsam dunkler. Die Rindenstruktur in [Bark.gdshader](../Game/Bark.gdshader) folgt der Biegung der Äste. Bruchflächen und Blätter erhalten eigene Farben.

Am Spielfeldrand blendet [`UpdateFog`](../Game/Hud.cs) das Gelände jenseits
der bespielbaren Fläche in den Hintergrund aus. Bei Änderungen an Kontrast,
Sättigung oder Hintergrundfarbe in [Main.cs](../Game/Main.cs) die Randfarbe
der Sichtmaske erneut mit dem gerenderten Hintergrund abgleichen. Die
Sichtprüfung auf den Spielfeldern bleibt davon unabhängig.

Für den helleren Aushub in Pozières war die [Beschreibung der Luftaufnahme J00275, Australian War Memorial](https://www.awm.gov.au/collection/C1756) ausschlaggebend. Das Foto diente ausschließlich als Quelle für die Interpretation. Die Datenlage und die Abweichungen sind im [Schlachtdossier](Somme-1916.md) festgehalten.

## Eigene Vorschaubilder

Die [38 Bilder für die Bedienleisten](../Game/Workshop/Units.png) entstehen
mit Godot aus den eigenen [Modellen](../Game/Workshop), den
[Figuren](../Game/FigureMesh.cs) und der [Gesichtstextur](Gesichter.md).
Das [Renderskript](../art/RenderUnitPictures.cs) verwendet dieselben
Materialien und Flaggen wie die Spielwelt. Die Bilder stehen unter der
[MIT-Lizenz](../LICENSE). Der [Leitfaden](Erweiterungen.md#bilder-für-die-bedienleisten)
beschreibt, wie sie sich neu rendern lassen.

Die [Vergleichsbilder zum Vollbild](screenshots/vollbild) sind verkleinerte Aufnahmen der eigenen macOS-App vom 14. Dezember 2026. Sie zeigen in beiden Ständen das Gelände aus den [Höhenprofilen](Hoehenprofile.md). Die Bilder unterliegen der MIT-Lizenz dieses Projekts. Die Quellenangabe für die abgeleiteten Geländedaten gilt auch hier.

Der [Wegvergleich im Übungsheft](Wegvergleich.png) ist eine eigene,
unveränderte Aufnahme der macOS-App vom 15. Dezember 2026 bei
1024 × 640 Pixeln. `--spiele --klein --aufnahme=…` erzeugt sie als
`umweg-Blue-Start.png`. Für die Aufnahme gilt die MIT-Lizenz dieses Projekts.

Die folgenden Bilder sind eigene, unveränderte Aufnahmen der macOS-App
bei 1024 × 640 Pixeln. Sie stehen unter der MIT-Lizenz dieses Projekts.

| Aufnahme | Datum | Prüflauf mit `--klein --aufnahme=…` | Dateiname im Prüflauf |
| --- | --- | --- | --- |
| [Grabenherrschaft](Grabenherrschaft.png) | 18. Dezember 2026 | `--abnahme` | `Pozières-Einnahme.png` |
| [HQ-Gefecht in Pozières](screenshots/spiel/kopf-hq.png) | 20. Dezember 2026 | `--benchmark --kontextleiste --alle-karten` | `HQ-Gefecht-Pozières-Infantry.png` |
| [Wechselnde Front in Beaumont-Hamel](screenshots/spiel/kopf-front.png) | 20. Dezember 2026 | `--sommetest` | `Wechsel.png` |
| [Kaserne und Warteschlange](screenshots/spiel/kaserne.png) | 20. Dezember 2026 | `--abnahme` | `Beaumont-Hamel-Kaserne.png` |
| [Laufende Produktion](screenshots/spiel/produktion.png) | 20. Dezember 2026 | `--abnahme` | `Beaumont-Hamel-Produktion.png` |
| [Waffenfabrik bei fehlendem Nachschub](screenshots/spiel/waffenfabrik.png) | 20. Dezember 2026 | `--abnahme` | `Beaumont-Hamel-Waffenfabrik.png` |
| [Befehlsliste vor der Änderung](Infanterie-vorher.png) | 14. Dezember 2026 | `--abnahme` | `Beaumont-Hamel-Grabenauswahl.png` |
| [Befehlsliste nach der Änderung](Infanterie-nachher.png) | 15. Dezember 2026 | `--abnahme` | `Beaumont-Hamel-Grabenauswahl.png` |
| [Kontextleiste in Pozières](screenshots/spiel/kontext-pozieres.png) | 20. Dezember 2026 | `--benchmark --kontextleiste --alle-karten` | `Grabenherrschaft-Pozières-Infantry.png` |
| [Kontextleiste in Beaumont-Hamel](screenshots/spiel/kontext-beaumont.png) | 20. Dezember 2026 | `--benchmark --kontextleiste --alle-karten` | `Grabenherrschaft-Beaumont-Hamel-Infantry.png` |
| [Kontextleiste in La Boisselle](screenshots/spiel/kontext-la-boisselle.png) | 20. Dezember 2026 | `--benchmark --kontextleiste --alle-karten` | `Üben-La Boisselle-Infantry.png` |
| [Kontextleiste in Longueval](screenshots/spiel/kontext-longueval.png) | 20. Dezember 2026 | `--benchmark --kontextleiste --alle-karten` | `Üben-Longueval-Infantry.png` |
| [Kontextleiste in Serre](screenshots/spiel/kontext-serre.png) | 20. Dezember 2026 | `--benchmark --kontextleiste --alle-karten` | `Kampagne-Serre-Infantry.png` |
| [Marken für das Sperrfeuer](screenshots/spiel/kontext-uebungsheft.png) | 20. Dezember 2026 | `--benchmark --kontextleiste --alle-karten` | `sperrfeuer-Guided-Field.png` |
| [Deutsche Feldhaubitze mit unbegrenzter Munition](screenshots/spiel/kontext-unbegrenzt.png) | 20. Dezember 2026 | `--benchmark --kontextleiste --alle-karten --deutsch` | `Üben-Serre-Unbegrenzt.png` |
| [Feuerpause in der Kontextleiste](screenshots/spiel/kontext-feuerpause.png) | 20. Dezember 2026 | `--abnahme` | `Pozières-Feuerpause.png` |
| [Befehlsleiste mit gemischter Auswahl](screenshots/spiel/befehlsleiste.png) | 20. Dezember 2026 | `--abnahme` | `Sperrfeuer-Aktiv.png` |
| [Spezialfähigkeiten eines ganzen Zugs](screenshots/spiel/spezialfaehigkeiten.png) | 20. Dezember 2026 | `--abnahme` | `Spezialfähigkeiten-Beaumont-Hamel.png` |
| [Feldartillerie wartet auf Munition](screenshots/spiel/feuerpause.png) | 17. Dezember 2026 | `--abnahme` | `Pozières-Feuerpause.png` |
| [Mauszeiger beim Versorgen](screenshots/spiel/versorgen.png) | 20. Dezember 2026 | `--spiele` | `sanitaetsdienst-Blue-Versorgen.png` |
| [Zugauswahl in Serre](Serre-Auswahl.png) | 20. Dezember 2026 | `--spiele` | `infanteriemassenangriff-Blue-Zug.png` |
| [Zugvorlage in der Kaserne](screenshots/spiel/zugvorlage.png) | 22. Dezember 2026 | `--abnahme` | `Beaumont-Hamel-Zugvorlage.png` |
| [Zusammengelegter Zug](screenshots/spiel/zug-zusammengelegt.png) | 22. Dezember 2026 | `--abnahme` | `Zusammengelegt.png` |
| [Ersatz in der Zugzeile](screenshots/spiel/zug-ersatz.png) | 22. Dezember 2026 | `--spiele` | `fuehrungswechsel-Blue-Weiterführen.png` |
| [Sprungwechsel in Serre](screenshots/spiel/ueberschlagend.png) | 22. Dezember 2026 | `--spiele` | `sprungwechsel-Blue-Beginn.png` |
| [Spielauswahl](screenshots/spiel/spielauswahl.png) | 16. Dezember 2026 | `--sommetest` | `Start.png` |
| [Tonregler](screenshots/spiel/ton.png) | 16. Dezember 2026 | `--sommetest` | `Ton.png` |
| [Taktische Karte](screenshots/spiel/taktische-karte.png) | 17. Dezember 2026 | `--sommetest` | `Karte.png` |
| [Zwei Abschnitte](screenshots/spiel/zwei-abschnitte.png) | 20. Dezember 2026 | `--bedienung` | `Unterwegs-Blue.png` |
| [La Boisselle](screenshots/spiel/la-boisselle.png) | 20. Dezember 2026 | `--la-boisselle` | `LaBoisselle-Blue-10.png` |
| [Longueval](screenshots/spiel/longueval.png) | 20. Dezember 2026 | `--spiele` | `sanitaetsdienst-Blue-Spiel.png` |
| [Serre](screenshots/spiel/serre.png) | 20. Dezember 2026 | `--spiele` | `infanteriemassenangriff-Gold-Großgefecht.png` |
| [Wettlauf um 300](screenshots/spiel/wettlauf.png) | 20. Dezember 2026 | `--spiele` | `wettlauf-Blue-Ende.png` |

Die drei JPEGs in [der Spielgalerie](screenshots/spiel) entstanden am
15. Dezember 2026 mit Godot 4.8 .NET und Metal. Für die eigenen Aufnahmen
gilt die MIT-Lizenz des Projekts. Die [Quellenangabe für die Höhenraster](Hoehenprofile.md#messwerte-und-rechte)
gilt auch hier. [Beaumont-Hamel](screenshots/spiel/beaumont-hamel.jpg)
und [Pozières](screenshots/spiel/pozieres.jpg) zeigen die Grabenherrschaft
ohne Bedienleiste. Die [Aufnahmefunktion](../Game/FrontCheck.cs) im
macOS-Export lieferte mit `--benchmark --front --grabenfilm --aufnahme=…`
und `--zuege` das Bild `Front-0084.jpg`, mit `--pozieres` anstelle von
`--zuege` das Bild `Front-0226.jpg`.

Für das [Titelbild](screenshots/spiel/redoubt.jpg) folgte die Kamera
in einer separaten Projektkopie dem alliierten Doppeldecker über
Beaumont-Hamel. Die Flugszene nutzt die Simulation aus der
[Flugprüfung](../Game/AirCheck.cs). Der Schriftzug, die drei Zielrauten
und die Höhenlinien sind für die README gestaltet. Das Bild verwendet
die Schrift des [Hauptmenüs](../Game/Lobby.cs) und greift dessen Farben auf.

Godot rendert die Menübilder mit derselben Kamera, denselben Materialien und derselben Geometrie wie in einer Partie. `--benchmark --macbook --kompakt --aufnahme=…` erzeugt die Ansicht für Beaumont-Hamel. Mit `--pozieres` wechselt der Ort, mit `--graeben` die Variante. Die [Kartenprüfung](../Game/LaBoisselleCheck.cs) erzeugt mit `--la-boisselle --aufnahme=…` im Vollbild `LaBoisselle.png`. [Benchmark.cs](../Game/Benchmark.cs) schneidet die Ansichten für das Menü auf bis zu 1524 × 450 Pixel zu. `--uebungskarten --aufnahme=…` erzeugt entsprechend `Longueval.png` und `Serre.png`. Alle sieben Dateien liegen unter `Game`.

## Prompt für Meadow.png

```text
Square, seamless tileable, high-resolution PBR diffuse albedo texture for a historical 3D game. True orthographic top-down photographic scan of approximately three by three metres of a worn northern French summer meadow, full bleed. Dense small patches of tangled slender field grass, flattened hay, short bent stems, small clover and narrow weeds in muted olive, sage, and dry flax, interwoven with 20 percent exposed dark brown loamy earth and occasional tiny pale chalk chips. Mixed natural blades of living and dry grass, irregular weathered tufts, intricate realistic microdetail across the entire frame. Flat cross-polarized overcast illumination, even average lightness at all edges, no cast shadows. Seamless borders. No large focal objects, no patterns, no large rocks, no people, no equipment, no flowers, no trees, no horizon, no lettering or graphics.
```

## Prompt für Soil.png

```text
Square seamless tileable PBR terrain texture, high resolution, realistic muddy European field churned up by days of wet weather and foot traffic. This is a material scan for a historical 3D game. Perfect orthographic overhead view of an approximately four-metre patch of ground. Flat diffuse cross-polarized overcast illumination without directional light or cast shadows. Surface albedo only. Dark warm umber and cool desaturated grey loam with moist compacted clay, small clumps of chalk, ochre gritty soil, scattered broken stems, shallow impressions in the dirt, fine splintered twigs, patches of flattened dull olive and straw-coloured grass at most 18 percent of surface. Very rich intricate detail on several scales with gentle irregular variations, no isolated focal point, no strong contrast changes at the edges. Fills the whole frame edge to edge, tileable on both axes with continuous borders. No recognizable objects, no people, no equipment, no buildings, no horizon, no path or regular pattern, no large craters, no water pools, no lettering. Photographic natural tones.
```

## Fluren, Gräben und Nachschub

Alle neuen Formen und Texturen sind eigene Arbeiten für Redoubt.
Die [historischen Nachweise](Landkarten.md) dienen der Einordnung.
Die Skripte stehen wahlweise unter MIT oder GPL-3.0-or-later, die
exportierten Modelle, Oberflächen und eigenen Spielaufnahmen unter
[MIT](../LICENSE). Es sind keine fremden Bilddateien, Scans, Modelle
oder neuen Schriftdateien eingeflossen. Die Ortsnamen verwenden
`ThemeDB.FallbackFont` von Godot mit einer leichten Neigung.

| Blender-Quelle | Ausgabe in [Workshop](../Game/Workshop/) | Verwendung |
| --- | --- | --- |
| [parcels.py](../art/parcels.py) | `Parcels.glb`, `Furrows.png` | Hafer, Weizen, Zaunreste und Splitter in drei Detailstufen. Die prozedurale Datentextur mit 1024 × 1024 Pixeln enthält Furchen, Farbvariation und Saatreihen. |
| [fittings.py](../art/fittings.py) | `Fittings.glb` | Feldtelefon mit aufgerolltem Kabel, Beobachtungsperiskop und Munitionsnische. Verschalung, Flicken, Kisten, Unterstände und Bohlen stammen aus dem vorhandenen Bestand. |
| [transport.py](../art/transport.py) | `Transport.glb` | Trägerpaar mit Kiste und bespannter Wagen. Die zweite UV-Komponente kennzeichnet bewegliche Teile für [Delivery.gdshader](../Game/Delivery.gdshader). |

Mit Blender 5.3.1 aus dem Projektordner neu erzeugen und prüfen.

```sh
blender -b --factory-startup --python-exit-code 1 --python art/parcels.py -- --proof
blender -b --factory-startup --python-exit-code 1 --python art/fittings.py -- --proof
blender -b --factory-startup --python-exit-code 1 --python art/transport.py -- --proof
```

`--proof` rendert die Vergleichstafeln `Parcels.png`, `Fittings.png` und
`Transport.png` unter `build/`. Nach dem Godot-Import prüft
`--landkarten --muster` das Testfeld. Instanzen mit gleichem Modell und
Material teilen sich die Zeichenaufrufe. Jenseits von Zoom 25 übernehmen
bei den Feldfrüchten die aus den Flächen berechneten Bodenmuster.
Gehölze nutzen die vorhandenen Baumstufen und im Schnee die Wintermodelle.
