# Drei Startbilder für Redoubt

Drücke in der Spielauswahl **1**, **2** oder **3**. Mit denselben Tasten
wechselst du direkt zwischen den Entwürfen. Wähle mit der Maus oder mit
den Pfeiltasten und **Enter**. **Esc** bringt dich zur Spielauswahl zurück.
Beim nächsten Start öffnet Redoubt wieder die bisherige Auswahl.

## 1 · An der Somme

![Ein Soldat blickt aus dem Graben ins Morgenlicht. Eine Mohnblüte markiert links die Auswahl.](screenshots/startbilder/somme.webp)

Der Schatten der Grabenwand lässt Platz für die Schrift. Der Blick
über den offenen Hang und der zersplitterte Baum greifen Motive aus
[Beaumont-Hamel im Juli 1916](Somme-1916.md#beaumont-hamel--1-juli-1916-vormittag)
auf. Die Figur steht für einen Infanteristen an der Somme. Das Bild
zeigt keine bestimmte Person.

## 2 · Meldeblock

![Auf dem Kartentisch liegt ein Blatt mit dem Menü. Ein roter Stift hat die Auswahl eingekreist.](screenshots/startbilder/meldeblock.webp)

Die Schrift folgt der Drehung des Blatts. Der rote Stift verbindet
die Linien auf der Karte mit der Markierung im Menü. Die Karte und das
Gruppenbild sind frei gestaltet. Als historischer Anhaltspunkt für die
Darstellung von Stellungen dient die [Lagekarte von Pozières vom 23. Juli
1916, Blatt 38](https://www.awm.gov.au/collection/C3416751).

## 3 · Karpatenwinter

![Auf einem Plakat ziehen Soldaten durch den Schnee. Die Spielweisen stehen nebeneinander unter der Kolonne.](screenshots/startbilder/karpaten.webp)

Die Kolonne bestimmt die Leserichtung. Feldkappen, Mäntel und Gepäck
orientieren sich an der [Ausrüstung am Uschok-Pass](Uschok-Truppen.md)
im Winter 1915. Die rote Sonne und der Schriftzug sind Gestaltungsmittel
des Plakats. Die Größe der Kolonne ist frei gewählt.

## Motiv beim Start festlegen

Aus dem Projektordner öffnet der folgende Aufruf direkt den Meldeblock.
Für die anderen Motive ersetze die **2** durch **1** oder **3**.

```sh
build/Redoubt.app/Contents/MacOS/Redoubt -- --startbild=2
```

In allen Varianten öffnet **Gefecht** die Einstellungen für die Partie.
**1 gegen 1** übernimmt Karte, Seite und Regeln eines eingerichteten
Gefechts. Aus einer Übung oder Kampagne wechselst du damit zum
[HQ-Gefecht im Netzwerk](Spielhandbuch.md#1-gegen-1-im-netzwerk).
**Steuerung lernen** führt direkt zur ersten Übung. Das Bild legt
weder den Schauplatz noch die Spielseite fest.

## Bilder und Schrift

Die drei [Hintergründe](../Game/Workshop/Start) entstanden für Redoubt
mit dem integrierten ImageGen-Werkzeug aus [Textvorgaben](../art/Startbilder.txt)
ohne fremde Bildvorlagen. Das Gruppenbild auf dem Schreibtisch ist Teil
der Illustration. Es stammt aus keinem Archiv. Die Mohnblüte und der
Schriftzug des Plakats sind eigene SVG-Zeichnungen. [Godot](../Game/TitleScreen.cs)
setzt die übrige Schrift mit den auf dem Mac installierten Schriften
und zeichnet die Auswahlmarkierungen. Für die eigenen Grafiken und
Aufnahmen gilt die [Projektlizenz](../LICENSE).
