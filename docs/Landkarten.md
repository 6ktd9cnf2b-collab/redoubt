# Landkarten gestalten und vergleichen

## Serre im Spielzoom

[Auftrag #286](https://github.com/dr-dimitri/redoubt/issues/286) ·
[Quellen und Rekonstruktion](Somme-1916.md#serre-und-railway-hollow--1-juli-1916-morgens) ·
[Modelle und Rechte](Gelaende.md#gehölze-grasnarbe-und-hinterland) ·
[Messungen in Verdun](Abnahme.md#landschaften-in-serre-und-verdun)

Am Morgen des 1. Juli 1916 blickt man vom westlichen Weg durch die
Gehölzlücken zur britischen Front. Dahinter wechselt die feuchtere
Grasnarbe zu einer offenen Steigung mit hellen Abbrüchen und dunklen
Einschlägen. Der kurze, mit Holz verkleidete Graben B liegt bei (41,19).
Das Dorf Serre bleibt außerhalb des Bildes. Die höhere Geländekante bei
(22,16) gilt weiterhin nur in der Übung „Mulde“.

| Blick durch die Gehölze vor der Änderung | Derselbe Blick bei Zoom 10 nach der Änderung |
| --- | --- |
| ![Luke und Mark vor der Änderung](Landschaft/vorher/Gehoelze-Blue-10-Feld.webp) | ![Freier Durchgang zwischen Luke und Mark](Landschaft/nachher/Gehoelze-Blue-10-Feld.webp) |

Die vier Formen helfen beim Orientieren. Die Größe einzelner Bäume und
die genaue Lage einer Kronenlücke sind gestalterische Entscheidungen.
Im Norden stehen die hohen Stämme von John
([vorher](Landschaft/vorher/John-Blue-10-Feld.webp) · [nachher](Landschaft/nachher/John-Blue-10-Feld.webp)).
Im Bild oben stehen links die breiten Kronen von Luke, rechts die lichten
Gabeln von Mark. Das niedrigere Gehölz Matthew liegt am abknickenden
Südweg ([vorher](Landschaft/vorher/Matthew-Blue-10-Feld.webp) · [nachher](Landschaft/nachher/Matthew-Blue-10-Feld.webp)).
Am [westlichen Rand](Landschaft/nachher/Grenze-Blue-10-Feld.webp) bleibt
die Grenze als feine Linie sichtbar. Im [Ausgangsbild](Landschaft/vorher/Grenze-Blue-10-Feld.webp)
endet die dichte Bodenfläche hinter dem Hauptquartier.

### 48 Bildpaare

[Ausgangsstand mit Aufnahmefunktion](https://github.com/dr-dimitri/redoubt/commit/0c2fdeb774dae200b1cd74b9f5e2c9802ae26ef8315d098c24f4832735ceeedd)
und [neuer Stand](https://github.com/dr-dimitri/redoubt/commit/7c0c8bb9096ffa9c8a525f8abaa106562c06164d2d1bb384c36a980b35c83eae)
verwenden dieselbe freie Übung mit Grabenherrschaft,
Unterstützung, Startwert 1916 und Schritt 0. Jede Seite hat ein
Hauptquartier und drei Züge zu zwölf Trupps. Das gegnerische Hauptquartier
ist bekannt. Es gibt keine Marschbefehle. Die Zeit steht während der
Aufnahme still. Das Morgenlicht fällt in beiden Fassungen von Osten ein.
Für den flacheren Einfall ändert sich die X-Drehung von −28° auf −24°,
die Y-Drehung bleibt bei 77°. Die Lichtenergie steigt von 2,08 auf 2,82,
das Umgebungslicht sinkt von 0,64 auf 0,54. Der [Lichtaufbau](../Game/Main.cs)
gehört zum Bildvergleich.

| Blick | Feldmitte | Britischer Winkel in rad | Deutscher Winkel in rad | Bildhöhe der Übersicht in Feldern |
| --- | --- | ---: | ---: | ---: |
| Westweg über Railway Hollow | (13,17) | −1,3200 | 1,8216 | 84,22 |
| Gehölze am Anstieg | (17,17) | −1,4900 | 1,6516 | 80,49 |
| Zugang zu B | (41,19) | −0,1550 | 2,9866 | 63,72 |

Die Übersicht zentriert die ganze Karte bei (41,5 / 19,5).
Die [Kameradaten](Landschaft/Kameras.csv) enthalten die tatsächlichen
Werte je Aufnahme. Bei allen 58 gemeinsamen Kameraeinstellungen stimmen
Schritt, Blickpunkt, Winkel, Bildhöhe, Lichtprofil und Anzahl der
Einheiten und Kontakte vor und nach der Änderung überein. „Ohne HUD“
entfernt die Ortsnamen und die Bedienflächen. Die im 3D-Raum gezeichneten
Truppringe bleiben erhalten.

| Blick | Zoom | Britisch mit HUD | Britisch ohne HUD | Deutsch mit HUD | Deutsch ohne HUD |
| --- | ---: | --- | --- | --- | --- |
| Westweg | 2 | [vorher](Landschaft/vorher/Westweg-Blue-2-Spiel.webp) · [nachher](Landschaft/nachher/Westweg-Blue-2-Spiel.webp) | [vorher](Landschaft/vorher/Westweg-Blue-2-Feld.webp) · [nachher](Landschaft/nachher/Westweg-Blue-2-Feld.webp) | [vorher](Landschaft/vorher/Westweg-Gold-2-Spiel.webp) · [nachher](Landschaft/nachher/Westweg-Gold-2-Spiel.webp) | [vorher](Landschaft/vorher/Westweg-Gold-2-Feld.webp) · [nachher](Landschaft/nachher/Westweg-Gold-2-Feld.webp) |
| Westweg | 9 | [vorher](Landschaft/vorher/Westweg-Blue-9-Spiel.webp) · [nachher](Landschaft/nachher/Westweg-Blue-9-Spiel.webp) | [vorher](Landschaft/vorher/Westweg-Blue-9-Feld.webp) · [nachher](Landschaft/nachher/Westweg-Blue-9-Feld.webp) | [vorher](Landschaft/vorher/Westweg-Gold-9-Spiel.webp) · [nachher](Landschaft/nachher/Westweg-Gold-9-Spiel.webp) | [vorher](Landschaft/vorher/Westweg-Gold-9-Feld.webp) · [nachher](Landschaft/nachher/Westweg-Gold-9-Feld.webp) |
| Westweg | 10 | [vorher](Landschaft/vorher/Westweg-Blue-10-Spiel.webp) · [nachher](Landschaft/nachher/Westweg-Blue-10-Spiel.webp) | [vorher](Landschaft/vorher/Westweg-Blue-10-Feld.webp) · [nachher](Landschaft/nachher/Westweg-Blue-10-Feld.webp) | [vorher](Landschaft/vorher/Westweg-Gold-10-Spiel.webp) · [nachher](Landschaft/nachher/Westweg-Gold-10-Spiel.webp) | [vorher](Landschaft/vorher/Westweg-Gold-10-Feld.webp) · [nachher](Landschaft/nachher/Westweg-Gold-10-Feld.webp) |
| Westweg | Übersicht | [vorher](Landschaft/vorher/Westweg-Blue-0-Spiel.webp) · [nachher](Landschaft/nachher/Westweg-Blue-0-Spiel.webp) | [vorher](Landschaft/vorher/Westweg-Blue-0-Feld.webp) · [nachher](Landschaft/nachher/Westweg-Blue-0-Feld.webp) | [vorher](Landschaft/vorher/Westweg-Gold-0-Spiel.webp) · [nachher](Landschaft/nachher/Westweg-Gold-0-Spiel.webp) | [vorher](Landschaft/vorher/Westweg-Gold-0-Feld.webp) · [nachher](Landschaft/nachher/Westweg-Gold-0-Feld.webp) |
| Gehölze | 2 | [vorher](Landschaft/vorher/Gehoelze-Blue-2-Spiel.webp) · [nachher](Landschaft/nachher/Gehoelze-Blue-2-Spiel.webp) | [vorher](Landschaft/vorher/Gehoelze-Blue-2-Feld.webp) · [nachher](Landschaft/nachher/Gehoelze-Blue-2-Feld.webp) | [vorher](Landschaft/vorher/Gehoelze-Gold-2-Spiel.webp) · [nachher](Landschaft/nachher/Gehoelze-Gold-2-Spiel.webp) | [vorher](Landschaft/vorher/Gehoelze-Gold-2-Feld.webp) · [nachher](Landschaft/nachher/Gehoelze-Gold-2-Feld.webp) |
| Gehölze | 9 | [vorher](Landschaft/vorher/Gehoelze-Blue-9-Spiel.webp) · [nachher](Landschaft/nachher/Gehoelze-Blue-9-Spiel.webp) | [vorher](Landschaft/vorher/Gehoelze-Blue-9-Feld.webp) · [nachher](Landschaft/nachher/Gehoelze-Blue-9-Feld.webp) | [vorher](Landschaft/vorher/Gehoelze-Gold-9-Spiel.webp) · [nachher](Landschaft/nachher/Gehoelze-Gold-9-Spiel.webp) | [vorher](Landschaft/vorher/Gehoelze-Gold-9-Feld.webp) · [nachher](Landschaft/nachher/Gehoelze-Gold-9-Feld.webp) |
| Gehölze | 10 | [vorher](Landschaft/vorher/Gehoelze-Blue-10-Spiel.webp) · [nachher](Landschaft/nachher/Gehoelze-Blue-10-Spiel.webp) | [vorher](Landschaft/vorher/Gehoelze-Blue-10-Feld.webp) · [nachher](Landschaft/nachher/Gehoelze-Blue-10-Feld.webp) | [vorher](Landschaft/vorher/Gehoelze-Gold-10-Spiel.webp) · [nachher](Landschaft/nachher/Gehoelze-Gold-10-Spiel.webp) | [vorher](Landschaft/vorher/Gehoelze-Gold-10-Feld.webp) · [nachher](Landschaft/nachher/Gehoelze-Gold-10-Feld.webp) |
| Gehölze | Übersicht | [vorher](Landschaft/vorher/Gehoelze-Blue-0-Spiel.webp) · [nachher](Landschaft/nachher/Gehoelze-Blue-0-Spiel.webp) | [vorher](Landschaft/vorher/Gehoelze-Blue-0-Feld.webp) · [nachher](Landschaft/nachher/Gehoelze-Blue-0-Feld.webp) | [vorher](Landschaft/vorher/Gehoelze-Gold-0-Spiel.webp) · [nachher](Landschaft/nachher/Gehoelze-Gold-0-Spiel.webp) | [vorher](Landschaft/vorher/Gehoelze-Gold-0-Feld.webp) · [nachher](Landschaft/nachher/Gehoelze-Gold-0-Feld.webp) |
| Graben B | 2 | [vorher](Landschaft/vorher/GrabenB-Blue-2-Spiel.webp) · [nachher](Landschaft/nachher/GrabenB-Blue-2-Spiel.webp) | [vorher](Landschaft/vorher/GrabenB-Blue-2-Feld.webp) · [nachher](Landschaft/nachher/GrabenB-Blue-2-Feld.webp) | [vorher](Landschaft/vorher/GrabenB-Gold-2-Spiel.webp) · [nachher](Landschaft/nachher/GrabenB-Gold-2-Spiel.webp) | [vorher](Landschaft/vorher/GrabenB-Gold-2-Feld.webp) · [nachher](Landschaft/nachher/GrabenB-Gold-2-Feld.webp) |
| Graben B | 9 | [vorher](Landschaft/vorher/GrabenB-Blue-9-Spiel.webp) · [nachher](Landschaft/nachher/GrabenB-Blue-9-Spiel.webp) | [vorher](Landschaft/vorher/GrabenB-Blue-9-Feld.webp) · [nachher](Landschaft/nachher/GrabenB-Blue-9-Feld.webp) | [vorher](Landschaft/vorher/GrabenB-Gold-9-Spiel.webp) · [nachher](Landschaft/nachher/GrabenB-Gold-9-Spiel.webp) | [vorher](Landschaft/vorher/GrabenB-Gold-9-Feld.webp) · [nachher](Landschaft/nachher/GrabenB-Gold-9-Feld.webp) |
| Graben B | 10 | [vorher](Landschaft/vorher/GrabenB-Blue-10-Spiel.webp) · [nachher](Landschaft/nachher/GrabenB-Blue-10-Spiel.webp) | [vorher](Landschaft/vorher/GrabenB-Blue-10-Feld.webp) · [nachher](Landschaft/nachher/GrabenB-Blue-10-Feld.webp) | [vorher](Landschaft/vorher/GrabenB-Gold-10-Spiel.webp) · [nachher](Landschaft/nachher/GrabenB-Gold-10-Spiel.webp) | [vorher](Landschaft/vorher/GrabenB-Gold-10-Feld.webp) · [nachher](Landschaft/nachher/GrabenB-Gold-10-Feld.webp) |
| Graben B | Übersicht | [vorher](Landschaft/vorher/GrabenB-Blue-0-Spiel.webp) · [nachher](Landschaft/nachher/GrabenB-Blue-0-Spiel.webp) | [vorher](Landschaft/vorher/GrabenB-Blue-0-Feld.webp) · [nachher](Landschaft/nachher/GrabenB-Blue-0-Feld.webp) | [vorher](Landschaft/vorher/GrabenB-Gold-0-Spiel.webp) · [nachher](Landschaft/nachher/GrabenB-Gold-0-Spiel.webp) | [vorher](Landschaft/vorher/GrabenB-Gold-0-Feld.webp) · [nachher](Landschaft/nachher/GrabenB-Gold-0-Feld.webp) |

### Spielprobe ohne Ortsnamen

Die [Aufnahmefunktion](../Game/LandscapeCheck.cs) mischt je Seite drei
Ausschnitte bei Zoom 10. Gesucht sind die Mulde, die offene Steigung
und der Zugang zu B. Für die eigene Sichtprüfung wurden die Bilder vor
dem Abgleich mit den protokollierten Koordinaten betrachtet.

| Seite | Bild 1 | Bild 2 | Bild 3 |
| --- | --- | --- | --- |
| Britisch | [Aufnahme 1](Landschaft/nachher/Probe1-Blue-10-Feld.webp) | [Aufnahme 2](Landschaft/nachher/Probe2-Blue-10-Feld.webp) | [Aufnahme 3](Landschaft/nachher/Probe3-Blue-10-Feld.webp) |
| Deutsch | [Aufnahme 1](Landschaft/nachher/Probe1-Gold-10-Feld.webp) | [Aufnahme 2](Landschaft/nachher/Probe2-Gold-10-Feld.webp) | [Aufnahme 3](Landschaft/nachher/Probe3-Gold-10-Feld.webp) |

<details>
<summary>Zuordnung und mögliche Verwechslungen</summary>

Britisch ergab sich die Reihenfolge B, Anstieg, Mulde. Deutsch war es
Mulde, Anstieg, B. Keine der sechs Zuordnungen musste nach dem Abgleich
geändert werden. Die Mulde (18,16) liegt zwischen den Gehölzen am langen
Graben. Am Anstieg (28,18) läuft das Grün zwischen den Trichtern aus.
Die einzelne Leiter am unteren Rand des zweiten deutschen Bildes kann
zu einer Verwechslung mit B führen. Erst der kurze Knick mit
durchgehender Verschalung und Leitern an beiden Enden kennzeichnet B.
Die Probe mit Kenntnis der Karte sagt wenig darüber aus, wie schnell
neue Spieler die Stellung finden. Eine unabhängige Testperson war
nicht beteiligt.

</details>

### Übertragung auf die anderen sechs Orte

Die Aufnahmen zeigen in der freien Übung jeweils die alliierte Seite bei
Schritt 0, Startwert 1916 und −0,155 rad. Für Pozières und den Uschok-Pass
gilt Aufstellung 1, sonst Aufstellung 0. Die [Quellen zu Serre und Longueval](#ausgangslage-für-serre-und-longueval)
und die [Belege für die übrigen Orte](#zeitfenster-und-gestaltung-der-übrigen-ausschnitte)
grenzen das Zeitfenster und die belegten Geländeformen ein. Einzelne
Schäden, Feldgrenzen und die Verteilung der Halme sind Rekonstruktionen.

| Ort, Blick und Beleg | Vergleich im Spiel |
| --- | --- |
| [Longueval](Somme-1916.md#longueval-und-delville-wood--15-juli-1916-morgens), Kreuzung (50,18), Zoom 10. Die Divisionsgeschichte S. 120–124 und der Delville Wood Trust beschreiben die Schneisen. | Zwischen den ausladenden nördlichen und den höheren südlichen Kronen bleibt die Kreuzung offen ([vorher](Landschaft/vorher/Longueval-Blue-10-Feld.webp) · [nachher](Landschaft/nachher/Longueval-Blue-10-Feld.webp)). |
| [Pozières](Somme-1916.md#pozières--23-juli-1916-tagesverlauf), Graben C (40,22), Zoom 10. Der Hofvergleich bei (18,6) verwendet Zoom 9. AWM Blatt 38 und EZ0095 zeigen unterschiedliche Zeitstände. | Der erste Hof grenzt an Verschalung und Fahrspuren ([vorher](Landschaft/vorher/Pozieres-Blue-10-Feld.webp) · [nachher](Landschaft/nachher/Pozieres-Blue-10-Feld.webp)). Der zweite zeigt aufgerissene Dächer, Zaun und Mauerreste ([vorher](Landschaft/vorher/Hof-Blue-9-Feld.webp) · [nachher](Landschaft/nachher/Hof-Blue-9-Feld.webp)). Die vorhandenen vier Hausformen variieren in Dachneigung, Traufhöhe, Ziegeln, hellen Putzflächen, Läden und Scheunentoren. |
| [Beaumont-Hamel](Somme-1916.md#beaumont-hamel--1-juli-1916-vormittag), offene Schulter (55,16), Zoom 10. Regimentsmuseum, Topografie und Karte vom 30. Juli. | Der Helligkeitswechsel setzt die Kreidefläche von der Senke ab ([vorher](Landschaft/vorher/Beaumont-Blue-10-Feld.webp) · [nachher](Landschaft/nachher/Beaumont-Blue-10-Feld.webp)). |
| [La Boisselle](Somme-1916.md#la-boisselle--1-juli-1916-vormittag), Lochnagar (42,20), Zoom 10. Lochnagar Crater Foundation, Auswurf und Detonation. | Der große Auswurfring hebt sich von den unregelmäßigen kleinen Granattrichtern ab ([vorher](Landschaft/vorher/Lochnagar-Blue-10-Feld.webp) · [nachher](Landschaft/nachher/Lochnagar-Blue-10-Feld.webp)). |
| [Uschok-Pass](Uschok-Gelaende.md), Sattel (41,16), Zoom 10. Österreichisches Staatsarchiv, KA BS Galizien 1114 und 767. | Der Schnee läuft über den Rand hinaus. Dunkle Fahrspuren und der Waldsaum begrenzen die Passage ([vorher](Landschaft/vorher/Uschok-Blue-10-Feld.webp) · [nachher](Landschaft/nachher/Uschok-Blue-10-Feld.webp)). |
| [Verdun](Verdun-1916.md), Fleury (76,57), Zoom 10 und Waldreste (104,50), Zoom 9. Michelin S. 78–79 und Forzy bei Vaux-Chapitre. | In Fleury sind Mauerreste, Radspuren und Grabenwände zu sehen ([vorher](Landschaft/vorher/Verdun-Blue-10-Feld.webp) · [nachher](Landschaft/nachher/Verdun-Blue-10-Feld.webp)). Östlich stehen die gebrochenen Stämme aus `Tree13L1` neben dem Trichterfeld ([vorher](Landschaft/vorher/Waldreste-Blue-9-Feld.webp) · [nachher](Landschaft/nachher/Waldreste-Blue-9-Feld.webp)). Die Dichte folgt dem Profil. |

Die Übersichten am [Uschok-Pass](Landschaft/nachher/Uschok-Blue-0-Feld.webp)
und in [Verdun mit Minikarte](Landschaft/nachher/Verdun-Blue-0-Spiel.webp)
zeigen den Übergang von der letzten Spielzelle zum Gelände außerhalb
der Karte. Die Bäume jenseits der Linie sind reine Kulisse.

### Bildvergleich wiederholen

`SPIEL` bezeichnet den [fensterlosen Metal-Export](Abnahme.md#messung-wiederholen).
Für jede Fassung ein leeres Zielverzeichnis verwenden. Die WebP-Dateien
kommen direkt aus dem Spiel bei 1.440 × 900 und voller 3D-Auflösung.
Alle drei Hauptblicke werden mit und ohne HUD gespeichert.

```sh
bilder="$HOME/Library/Containers/org.redoubt.game/Data/Pruefungen/Feld286/nachher"
mkdir -p "$bilder"
"$SPIEL" --headless --rendering-method forward_plus --rendering-driver metal \
    --windowed --resolution 1440x900 -- --landkarten --blickpunkte --nativ-3d \
    --alle-orte --aufnahme="$bilder"
"$SPIEL" --headless --rendering-method forward_plus --rendering-driver metal \
    --windowed --resolution 1440x900 -- --landkarten --alle-orte --randprobe
```

## Ausgangslage für Serre und Longueval

Ergänzung zum [Dossier der Somme](Somme-1916.md) für #261.
Koordinaten beziehen sich auf die Zellmitten des Spielrasters ab (0,0) links oben.
Die Befunde dienen zur Orientierung. Für alle Zeilen gilt, dass wir nur
Sachangaben auswerten. Kein Foto, Kartenbild oder Ausschnitt geht in ein
Modell, eine Textur oder das Spiel ein.

| Motiv und Zeitraum | Beleg und Grenze | Rekonstruktion im Raster und Spielwirkung |
| --- | --- | --- |
| Serre, 1. Juli 1916 gegen 7.30 Uhr, John bis Matthew | [Luftbild vom 29. Juni, IWM Box 205A, Neg. 464](https://www.pals.org.uk/popups/aerial4.htm), [Kriegstagebuch des 11th East Lancashire, 1. Juli](https://pals.org.uk/pals_diary.htm) und [Masefield, The Old Front Line, S. 32–33](https://www.gutenberg.org/cache/epub/20616/pg20616-images.html). Das Luftbild erfasst einen Teil der Front. | Vier getrennte Gruppen westlich der vorderen Linie, x 13–21. Nur T sperrt. Die Zwischenräume und die Leiter (20,17) bleiben frei. |
| Railway Hollow und Anstieg | [Geländegang bis zum Friedhof](https://www.pals.org.uk/visit.htm) und Masefield, S. 32–33. Die heutige Anlage entstand später. Die Beschreibung der Grube im Süden lässt keine sichere Wasserfläche zu. | Weg im Westen und Südrand auf den vorhandenen p-Feldern. Senke bei x 18–21, hellere Kreide an der östlichen Schulter. Offenes Trichterfeld vor B. Nutzflächen am Rand sind Annäherungen. Das Dorf liegt außerhalb. |
| Übung Mulde | [Übungsprofil](../Core/Hollow.cs), keine vermessene Geländekante | Nur diese Übung hebt (22,16) zusätzlich an. Vergleich zwischen (26,10) und (26,21), Umweg über (19,16). Die Schraffur bezieht sich ausschließlich auf den bekannten Posten (25,16). |
| Longueval, 15. Juli gegen 5 bis 12 Uhr | [Delville Wood Trust, Ortsbeschreibung vor dem 14. Juli und Verlauf am 15.](https://delvillewoodtrust.org.za/the-battle-of-delville-wood/), [Divisionsgeschichte, S. 120–124](https://electricscotland.com/history/scotreg/9thScottishDivision19141919.pdf#page=158). Die Augustkarte und spätere Aufnahmen des zertrümmerten Waldes bilden einen anderen Zustand ab. | Dorf im Westen, Gartenstreifen und dichter Unterwuchs ostwärts ab etwa x 43. Princes Street bei y 18, Abzweige bei x 50 und 61. Breitere Schneisen lassen Trupps erkennen. Haus (32,14), Durchlässe (36,13) und (40,23) und Trichter (41,17) folgen der jeweiligen Aufstellung. |

Für beide Ausschnitte sind Sorte, Reife, einzelne Feldgrenzen, Hecken und
Gräben zur Entwässerung offen. Kleine Nutzflächen sind gestalterische
Rekonstruktionen. Wir übernehmen keine ungesicherten Wasserläufe.
Der alte Boden zeigte beim Herauszoomen sehr ähnliche Grasfarben auf
Kuppe und Hang. Die sichtbare Breite eines Wegs oder einer Krone wich
schon bisher von der einzelnen Regelzelle ab. Insbesondere zählt ein
Gehölzsaum weder als Deckung noch als Sperre.

## Vorlage für weitere Orte

| Ort und Zeitfenster | Ausschnitt und Blick | Motiv, Quelle und Fundstelle | Unsicherheit, Rechte und Vereinfachung | Rasterverlauf und vorhandene Regel | Ansicht zur Abnahme |
| --- | --- | --- | --- | --- | --- |
| … | … | … | … | … | Ziel, Seite, Aufstellung, Startwert, Tick, Zoom |

## Reproduzierbare Aufnahmen

Die [fensterlose Metal-Vorlage](Abnahme.md) verwendet dieselben Spielressourcen
wie der signierte Export. Die Referenz ist `9e972d2` mit dem zusätzlichen
[Messlauf](../Game/LandscapeCheck.cs). Auf Apple M2 Pro, Forward+, 1280 × 800,
freie Übung, Unterstützung, Startwert 1916, zunächst Blau mit −0,155 rad,
danach Gold mit einer zusätzlichen halben Umdrehung. Pro Ansicht 12 Bilder
Vorlauf, Bild mit und ohne HUD, 8 weitere Bilder, dann 48 Messungen ohne
Simulationsfortschritt. Zoom 0 steht im Protokoll für die Übersicht.

```sh
"$SPIEL" --headless --rendering-method forward_plus --rendering-driver metal --windowed --resolution 1280x800 -- --landkarten --alle-orte --aufnahme="$BILDER"
"$SPIEL" --headless --rendering-method forward_plus --rendering-driver metal -- --muldenprobe --klein --bildtest --aufnahme="$BILDER"
"$SPIEL" --headless --rendering-method forward_plus --rendering-driver metal -- --hangtest --klein --bildtest --aufnahme="$BILDER"
```

Der erste Lauf stellt die Mulde bei (23,16) im Startzustand dar. In
Serre gehen die Züge auf B (41,19) zu, in Longueval führt der Marsch vom
Dorf zur Kreuzung (50,18). Die Kamera zeigt Tick 60. Der zweite Lauf
vergleicht die Übungswege und die Wegvorschau, der dritte die Gefechtsfolge
mit drei Zügen je Seite und wechselnder Auswahl. Die Kameraziele für die
weiteren Orte stehen in der Tabelle im Messlauf. Der Krater bleibt Kameraziel,
die Trupps erhalten das nächstgelegene begehbare Ziel.

## Zeitfenster und Gestaltung der übrigen Ausschnitte

Die folgenden Zuordnungen ergänzen die Dossiers. Für jeden Eintrag sind
Grundriss, Dichte und Abmessungen im Spielraster eigene Rekonstruktionen.
Die verlinkten Quellen dienen ausschließlich der Recherche. Für die
[Modelle und Oberflächen](Gelaende.md) verwenden wir eigene Entwürfe.

| Ort, Blick und Zeitpunkt | Befund und zeitliche Grenze | Übertragung in die Karte |
| --- | --- | --- |
| [Beaumont-Hamel](Somme-1916.md#beaumont-hamel--1-juli-1916-vormittag), 1. Juli 1916 vormittags | [Regimentsmuseum, Abschnitt zur Topografie und Karte vom 30. Juli](https://rnfldrmuseum.ca/history/regimental-history/first-world-war-1914-1918/beaumont-hamel-july-1-1916/). Die [heutige Orientierung am Danger Tree](https://www.heritage.nf.ca/first-world-war/articles/beaumont-hamel-guide-map-key.php) hilft bei der Zuordnung. Der Gedenkpark entstand später. | Vom Graben St. John’s Road zur Y-Schlucht, Baumrest bei (23,17), offene Fläche vor zwei hellen Schultern bei x 57–65. Nur die beiden vorhandenen Arme der Senke vertiefen das Gelände. Das Dorf liegt außerhalb. |
| [Pozières](Somme-1916.md#pozières--23-juli-1916-tagesverlauf), 23. Juli | [Australian War Memorial, Blatt 38](https://www.awm.gov.au/collection/C3416751), [Ansicht von 1914](https://www.awm.gov.au/learn/schools/resources/1916/pozieres) und [EZ0095 vom 28. August](https://www.awm.gov.au/collection/EZ0095) grenzen den Zustand von Straße, Häusern und Gärten ein. | Hofgrundrisse ab (34,20) und (15,4) in der Grabenvariante, Nebenwege bei x 37 und 45, offener Rücken im Osten. Lücken, Schäden und Rauch sind angenähert. Nur echte Durchgänge, Bauten und Hindernisse ändern den Weg. |
| [La Boisselle](Somme-1916.md#la-boisselle--1-juli-1916-vormittag), nach 7.30 Uhr am 1. Juli | [Lochnagar Crater Foundation, Detonation um 7.28 Uhr und Auswurf](https://www.lochnagarcrater.org/history/statistics/). Der genaue Rand des Auswurfs und die Zerstörung jedes einzelnen Hauses sind offen. | Am südlichen Ortsrand bilden Trümmer und Kreide den Übergang zum Sporn über Sausage Valley. `LargeCrater` bestimmt Kessel und Ring. Der Ring ist begehbar, bietet keinen Trichterschutz und bleibt als Bauplatz gesperrt. |
| [Verdun](Verdun-1916.md), 23. Juni gegen 7 Uhr | [Michelin, Plan auf S. 78, Munition vor Souville auf S. 79](https://www.gutenberg.org/files/48185/48185-h/48185-h.htm). Das Augustbild von Vaux auf S. 75 zeigt spätere Zerstörung. [A. Forzy bei Vaux-Chapitre](https://memorial-verdun.fr/fr/ressources/ressources-historiques/destins-de-verdun/alcide-forzy) beschreibt die Lage unter Beschuss. | Froideterre und Thiaumont, Dorftrümmer bei Fleury (76,57), Waldreste um (119,54), Zugänge zu Douaumont, Vaux und Souville. Vorhandene Schäden stehen im Startzustand. Besitzer, Einbrüche, Mauern und spätere Trichter folgen der Partie. |
| [Uschok-Pass](Uschok-Gelaende.md), 26. Januar bis 2. Februar 1915 | [Österreichisches Staatsarchiv, KA BS Galizien 1114 und 767](https://wk1.staatsarchiv.at/operative-kriegsfuehrung/1915-karpatenschlachten/index.html) und [Schneller, Tagebuch vom 1. Februar](https://wk1.staatsarchiv.at/tagebuch/karl-schneller/1915/februar/121915/). Das Dossier vergleicht auch die späteren Aufnahmen bei Sianki. Exakte Schneehöhen fehlen. | Vom Ungtal nach rechts in Richtung Sianki. Kehre, Sattel und Kamm bleiben die Ziele. Hütten, Säume und Verwehungen sind Entwürfe. Der verdichtete Schnee folgt dem Wegraster. Eisglanz wirkt sich nicht auf Marschzeiten aus. |

### Einbauten und Lieferung

Für Serre berichtet [Rickman, 1. Juli ab 7.39 Uhr](https://www.pals.org.uk/rickman.htm)
vom Ausfall der Telefonverbindung. [Jackson, Arbeitstrupps im April](https://www.pals.org.uk/trenches.htm)
beschreibt unter anderem das Tragen der Munition. Das [Filmverzeichnis
des IWM, S. 8, 00:17:36 und 00:18:28](https://www.iwm.org.uk/sites/default/files/copy_of_battle_of_ancre_guide_book_revised.pdf#page=8)
zeigt Kabel, Fernsprecher und Periskop später an der Ancre. Das erklärt
die Bauformen. Der genaue Standort in Serre und an Graben C in Pozières
ist frei gewählt. Das Kabel ist aufgerollt. Es gibt keinen durchgehend
markierten Draht, aus dem man eine intakte Leitung ableiten könnte.
Kisten, Nischen und Verschalung geben keine Munition oder zusätzliche Sicht.

Für den Raum Verdun dienen [französische Aufzeichnungen über die Träger
im Winter, S. 110](https://www.loire.fr/upload/docs/application/pdf/2014-11/tome_3_-_1916.pdf#page=110)
und die [Einträge zu deutschen Arbeitskolonnen am 16. September in
Douaumont](https://www.fortifsere.fr/fortiffsere/verdun/index_fichiers/Page11436.html)
als zeitlich getrennte Vergleiche. [Chemins de mémoire, Pferde im
Krieg](https://www.cheminsdememoire.gouv.fr/fr/revue/les-animaux-dans-la-guerre)
ordnet den tierischen Transport ein. Weder für den Morgen des 23. Juni
noch für B in Serre gibt es eine lückenlose Zuordnung einzelner
Fuhrwerke oder Träger beider Seiten zu den Rasterfeldern.

Daher steht eine beschriftete kurze Bewegung auf einem eigenen sichtbaren
Abschnitt für eine laufende Lieferung. Auf zwei zusammenhängenden
Straßenfeldern kann ein Gespann erscheinen, sonst ein Trägerpaar mit
einer Kiste. Grundlage sind ausschließlich die eigenen Meldungen, der
bekannte Weg und die Lieferzeit. Ohne freien, sichtbaren Abschnitt
entfällt das Symbol. Für einen Verwundetentransport fehlt eine passende
Meldung. Der Nachschub zeigt deshalb keine Sanitätskolonne. Die Modelle
sind weder Einheiten noch auswählbare Ziele. Beim Ansehen eines anderen
Abschnitts bleibt die laufende Lieferung am bisherigen Weg.

## Abnahme auf dem Mac

Alle Bilder stammen aus dem Spiel. Die Feldansichten und die
Spielansichten zeigen jeweils denselben Zeitpunkt, die Übersicht hat
im Messlauf die Kennzahl 0. Die Vorschau in der letzten Spalte ist die
Lagekarte. Bei Gold ist die Kamera um eine halbe Umdrehung gedreht.
Die Lagekarte behält ihre Orientierung. Weitere Ansichten lassen
sich mit den obigen Befehlen erzeugen.

| Schauplatz, Seite und Zoom | Ausgangsstand ohne HUD | Neues Gelände ohne HUD | Im Spiel | Lagekarte |
| --- | --- | --- | --- | --- |
| Übung Mulde · Blau 10 | [Vorher](Landkarten/Mulde-Alt.webp) | [Nachher](Landkarten/Mulde-Feld.webp) | [Zum Posten](Landkarten/Mulde-Spiel.webp) | [Beide Wege](Landkarten/Mulde-Tab.webp) |
| Serre · Gold 0 | [Vorher](Landkarten/Serre-Alt.webp) | [Nachher](Landkarten/Serre-Feld.webp) | [Vier Gehölze](Landkarten/Serre-Spiel.webp) | [Anstieg](Landkarten/Serre-Tab.webp) |
| Longueval · Blau 10 | [Vorher](Landkarten/Longueval-Alt.webp) | [Nachher](Landkarten/Longueval-Feld.webp) | [Kreuzung](Landkarten/Longueval-Spiel.webp) | [Waldsaum](Landkarten/Longueval-Tab.webp) |
| Beaumont-Hamel · Blau 10 | [Vorher](Landkarten/Beaumont-Alt.webp) | [Nachher](Landkarten/Beaumont-Feld.webp) | [Schulter](Landkarten/Beaumont-Spiel.webp) | [Schlucht](Landkarten/Beaumont-Tab.webp) |
| Pozières · Gold 10 | [Vorher](Landkarten/Pozieres-Alt.webp) | [Nachher](Landkarten/Pozieres-Feld.webp) | [Hof](Landkarten/Pozieres-Spiel.webp) | [Dorfachse](Landkarten/Pozieres-Tab.webp) |
| La Boisselle · Blau 10 | [Vorher](Landkarten/Lochnagar-Alt.webp) | [Nachher](Landkarten/Lochnagar-Feld.webp) | [Kreide](Landkarten/Lochnagar-Spiel.webp) | [Ring](Landkarten/Lochnagar-Tab.webp) |
| Uschok-Pass · Blau 0 | [Vorher](Landkarten/Uschok-Alt.webp) | [Nachher](Landkarten/Uschok-Feld.webp) | [Kamm und Pass](Landkarten/Uschok-Spiel.webp) | [Kehre](Landkarten/Uschok-Tab.webp) |
| Verdun · Gold 0 | [Vorher](Landkarten/Verdun-Alt.webp) | [Nachher](Landkarten/Verdun-Feld.webp) | [Trichtergürtel](Landkarten/Verdun-Spiel.webp) | [Sieben Ziele](Landkarten/Verdun-Tab.webp) |

![Die beiden Wege vom Start zum Ziel und die Schraffur des Postens](Landkarten/Posten.webp)

### Spielverlauf und Sicht

- In Serre liefern beide Seiten mit Startwert 1916 auf dem Hang 31
  Schritte zu 0,25 s, also 7,75 s. Der Posten sieht 9 von 11 Feldern
  und den Läufer nach einer Sekunde. Durch die Mulde sind es 82 Schritte,
  20,5 s, 4 von 19 Feldern und erster Kontakt nach 15 s. Die Gegenprobe
  mit verborgenem Gegner ändert die Planung nicht. [Wegvorschau in
  3D](Landkarten/Vorschau.webp) und [Postensicht](Landkarten/Posten.webp)
  verwenden dieselbe Berechnung.
- Beim [Einschlag an B](Landkarten/Einschlag.webp) und [nach dem Rauch](Landkarten/Erde.webp)
  bleiben Trichter und Einbruch im Spielzustand erhalten. Der Hangtest
  sammelt die je Seite gemeldeten Einschläge über die Folge. Ein einzelner
  Beobachter muss nicht beide Granaten in demselben Bild sehen.
- Die Verbindungsübung liefert bei freiem Weg nach 30 s, im geprüften
  Unterbrechungsfall nach 46 s, bei Umleitung nach 40 s und bei rechtzeitiger
  Reparatur nach 30 s. [Träger an der Umleitung](Landkarten/Traeger.webp)
  und [Gespann vor Souville](Landkarten/Gespann.webp) zeigen die eigene
  verbleibende Zeit. Für den Sichttest der deutschen Straße bei Douaumont
  erhält ausschließlich die Testansicht einen eigenen Beobachter am Weg.
  Ohne Beobachter fehlt das Symbol. [Graustufenprobe](Landkarten/Fleury.webp).
- Die folgenden Nahaufnahmen verwenden kontrollierte, an die Darstellung
  übergebene Zustände. Die Aufnahmen zeigen die Reaktion des Bodens.
  Der Spielkern erzeugt die tatsächliche Wetterfolge. Für diese Probe
  bleiben die eingeblendeten Regentropfen und die Bedienoberfläche aus.

| Ort | Ausgangslage | Sechs Durchgänge | Erster Treffer | Zweiter Treffer und Regen | Nebel | Klar |
| --- | --- | --- | --- | --- | --- | --- |
| Serre | [Feld](Landkarten/Serre-Unberührt.webp) | [Spur](Landkarten/Serre-Marsch.webp) | [Trichter](Landkarten/Serre-Treffer.webp) | [Regen](Landkarten/Serre-Rain.webp) | [Senke](Landkarten/Serre-Fog.webp) | [Trocken](Landkarten/Serre-Clear.webp) |
| Longueval | [Feld](Landkarten/Longueval-Unberührt.webp) | [Spur](Landkarten/Longueval-Marsch.webp) | [Trichter](Landkarten/Longueval-Treffer.webp) | [Regen](Landkarten/Longueval-Rain.webp) | [Senke](Landkarten/Longueval-Fog.webp) | [Trocken](Landkarten/Longueval-Clear.webp) |

Die [Musterkarte Hof](Landkarten/Hof.webp) misst 26 × 8 Felder. Sie
prüft die Übernahme ohne neuen Renderer und ohne Eintrag in der Kartenwahl.
Das [Beispiel im Leitfaden](Erweiterungen.md#ein-ziel-oder-eine-karte-ergänzen)
zeigt die zugehörigen Daten. Auf dem Hof stimmen in 120 Schritten
Positionen, Gesundheit, Ziele, Kontakte und die komplette Sichtmaske
beider Parteien mit und ohne Profil überein. Das Protokoll von
`--mit-spielen` ist in allen 406 Zeilen bytegleich zu `9e972d2`.
Auch `--mulde` liefert alle zwölf Zeilen unverändert.

### Prüfungen wiederholen

```sh
dotnet build Checks -c Release
for test in landkarten mulde verbindung kartenuebungen varianten la-boisselle verdun verdun-front verdun-datei verdun-beschuss spielstand netzwerk mit-spielen
do
    dotnet run --no-build -c Release --project Checks -- "--$test"
done

app="$PWD/build/Redoubt.app/Contents/MacOS/Redoubt"
"$app" --headless -- --pakettest
"$app" --headless -- --gefechtstest
"$app" --fullscreen -- --anzeigetest
"$GODOT" --headless --path Game -- --netzwerktest

bilderlauf() {
    "$SPIEL" --headless --rendering-method forward_plus --rendering-driver metal \
        --windowed --resolution 1280x800 -- "$@" --aufnahme="$BILDER"
}
bilderlauf --landkarten --muster
bilderlauf --landkarten --alle-orte --ebenen
bilderlauf --landkarten --alle-orte --ebenen --klein
bilderlauf --benchmark --ausstattung
bilderlauf --benchmark --pozieres --graeben --ausstattung
bilderlauf --benchmark --pozieres --graeben --graben-c
bilderlauf --uebungskarten --vollbild=1280x800
bilderlauf --la-boisselle --vollbild=1280x800
bilderlauf --wintertest --klein --vollbild=1280x800
bilderlauf --variantentest --klein --vollbild=1280x800
bilderlauf --benchmark --front --vergleich --zuege
bilderlauf --benchmark --front --vergleich --verdun
bilderlauf --benchmark --front --vergleich --verdun --verdun-feuer
bilderlauf --benchmark --verdun --verdun-lang
bilderlauf --benchmark --verdun --verdun-lang --verdun-neustart
```

`SPIEL` ist die fensterlose Metal-Testvorlage aus der
[Abnahme](Abnahme.md#messung-wiederholen). `BILDER` ist jeweils ein
eigenes leeres Ausgabeverzeichnis im Container. Für den Spielstandtest
bleiben die beiden Verdun-Läufe im selben Testcontainer. Er verwendet
`Verdun-Test`. `GODOT` bezeichnet den Godot-Editor mit .NET.

### Bildzeiten

Die Rohdaten [vorher](Landkarten/Vorher.txt) und [nachher](Landkarten/Nachher.txt)
enthalten die Zeit bis zum ersten Bild in ms (`START`) sowie je
Ansicht Ort und Seite, Zoom, Tick, CPU-Zeit des Renderers, GPU-Zeit,
Median und 95. Perzentil der Bildzeit in ms sowie RSS in MiB (`KARTE`).
Die Tabelle zeigt jeweils den Median der einzelnen Messwerte beider
Seiten. Die ersten drei Zeilen fassen alle 16 Ansichten pro Zoom
zusammen. Die Pfeile führen vom Ausgangsstand zur neuen Fassung.

| Ort · Zoom | Renderer-CPU | GPU | Bildzeit | P95 | RSS |
| --- | ---: | ---: | ---: | ---: | ---: |
| Alle · 2 | 0,21 → 0,25 | 3,45 → 3,71 | 4,28 → 4,48 | 4,90 → 5,58 | 767,50 → 927,00 |
| Alle · 10 | 0,27 → 0,31 | 4,37 → 4,70 | 5,08 → 5,71 | 5,68 → 6,48 | 767,50 → 911,00 |
| Alle · Übersicht | 0,41 → 0,46 | 8,83 → 9,96 | 10,75 → 12,13 | 11,56 → 12,83 | 760,50 → 908,00 |
| Mulde · 2 | 0,16 → 0,20 | 3,33 → 3,61 | 3,87 → 4,23 | 4,11 → 4,82 | 800,50 → 834,00 |
| Mulde · 10 | 0,27 → 0,35 | 4,37 → 4,66 | 5,08 → 5,72 | 5,50 → 6,51 | 801,00 → 834,50 |
| Mulde · Übersicht | 0,34 → 0,49 | 9,25 → 10,59 | 10,17 → 12,28 | 10,57 → 12,98 | 801,50 → 834,50 |
| Serre · 2 | 0,22 → 0,29 | 3,65 → 3,65 | 4,35 → 4,48 | 5,20 → 5,40 | 840,50 → 927,00 |
| Serre · 10 | 0,22 → 0,28 | 4,41 → 4,53 | 5,21 → 5,48 | 5,62 → 6,29 | 840,50 → 927,50 |
| Serre · Übersicht | 0,38 → 0,47 | 9,42 → 11,00 | 11,42 → 13,19 | 12,00 → 14,11 | 840,50 → 928,00 |
| Longueval · 2 | 0,21 → 0,25 | 4,17 → 5,54 | 4,86 → 6,32 | 5,29 → 6,97 | 784,00 → 952,00 |
| Longueval · 10 | 0,22 → 0,26 | 4,59 → 5,08 | 5,36 → 5,91 | 5,80 → 6,75 | 759,00 → 952,00 |
| Longueval · Übersicht | 0,41 → 0,39 | 8,89 → 10,11 | 10,91 → 12,02 | 11,72 → 12,50 | 732,50 → 952,00 |
| Verdun · 2 | 0,25 → 0,30 | 3,19 → 3,58 | 3,91 → 4,27 | 4,70 → 5,31 | 1122,50 → 1126,00 |
| Verdun · 10 | 0,32 → 0,38 | 4,12 → 4,38 | 4,95 → 5,47 | 5,84 → 6,25 | 1122,50 → 1126,50 |
| Verdun · Übersicht | 0,81 → 0,86 | 19,71 → 21,24 | 21,90 → 23,43 | 23,49 → 25,01 | 1123,50 → 1126,50 |

Start bis zum ersten Bild über alle Szenen im Median 526,40 → 563,05 ms.
Der erste Start umfasst die Initialisierung gemeinsamer Ressourcen.
Bei wiederholten Kartenstarts lag das Maximum des gemessenen RSS bei 1221,00 → 1299,00 MiB.
RSS erfasst den ganzen Prozess einschließlich zwischengespeicherter Ressourcen.

#### Bewegte Front

Jeder Frontlauf enthält 480 Bilder mit festem Zeitschritt bei Zoom 10.
CPU umfasst hier die Spiellogik, die Spalte Renderer deren getrennt gemessene Renderzeit.
Die Werte sind in ms angegeben, der Speicher in MiB.

| Abschnitt | Trupps | CPU | Renderer | GPU | Bildzeit | P95 | P99 | RSS |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Beaumont-Hamel | 46 | 1,87 → 2,14 | 0,28 → 0,33 | 4,18 → 4,50 | 5,85 → 6,31 | 10,61 → 11,19 | 14,73 → 15,37 | 791,92 → 790,95 |
| Verdun | 48 | 4,40 → 3,30 | 0,72 → 0,53 | 5,29 → 5,47 | 8,68 → 8,00 | 16,63 → 15,72 | 23,94 → 20,52 | 659,50 → 1134,84 |
| Verdun unter Feuer | 48 | 3,01 → 2,62 | 0,44 → 0,37 | 5,23 → 5,04 | 7,47 → 7,13 | 17,02 → 15,07 | 20,95 → 19,89 | 1123,88 → 1215,61 |

#### Anstieg zum Abschnitt B

Serre bei 1024 × 640 mit drei Zügen je Seite. Je Zoom 384 Bilder
mit und ohne ausgewählten Zug über die Ticks 94 bis 106. Die Kamera
zeigt die gleiche Feuerfolge aus beiden Blickrichtungen. CPU und GPU
sind Mittelwerte, Bildzeit und P95 beziehen sich auf alle Bilder.

| Zoom | CPU | Renderer | GPU | Bildzeit | P95 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 2 | 1,27 → 1,24 | 0,65 → 0,71 | 10,31 → 8,95 | 5,84 → 6,42 | 16,57 → 16,16 |
| 10 | 1,33 → 1,29 | 0,39 → 0,46 | 3,92 → 5,63 | 6,05 → 8,35 | 16,79 → 18,13 |
| Übersicht | 1,58 → 1,24 | 0,74 → 0,67 | 9,22 → 10,22 | 12,72 → 13,84 | 23,71 → 23,16 |

#### Einordnung und Grenzen

- Über alle 16 Aufstellungen stieg die Bildzeit bei Zoom 10
  im Median um 0,63 ms und in der Übersicht um 1,38 ms. Bei den
  Bodenmaterialien werden Furchen nur auf den betreffenden Parzellen
  abgetastet. Mipmaps begrenzen das Flimmern in der Ferne. Die
  Sichtbarkeit der Feldobjekte wird für geänderte Bau- und Schadensflächen
  neu gesetzt. In dieser Messreihe war die Verdun-Übersicht mit 23,43 ms
  die teuerste Ansicht. Die [Folgemessung](Abnahme.md#verdun-in-der-gesamtansicht)
  prüft die optimierte Fassung auch im laufenden Gefecht und im nativen
  Vollbild bei 60 Bildern pro Sekunde.
- Die bewegte Front ist ein eigener Test mit laufender Simulation.
  Vergleiche einzelne Messreihen nur bei gleicher Kamera, Aufstellung
  und Auflösung. Der Messlauf für den Hang enthält gezielt teure
  Schritte mit Beschuss. Die zusätzliche Darstellung kostet hier
  bei Zoom 10 mehr als in der angehaltenen Szene. Einzelne CPU- und
  Speicherwerte schwanken mit der Systemlast und der Speicherbereinigung.
- Der Verdun-Langlauf auf 180 × 90 Feldern endete nach 9.288,5 s
  Spielzeit mit zehn automatischen Speicherungen. Bei Minute 5, 75 und
  140 lagen die Ladezeiten bei 79,44, 2,59 und 3,26 ms, der RSS bei
  1.060,4, 669,3 und 462,8 MiB. Beim ersten Zugriff fällt auch die
  Initialisierung der Ladefunktionen an. Die Prüfroutine vergleicht
  gespeicherte Lage, Blickrichtung, sichtbare Kontakte und Fortsetzung
  nach acht Schritten. Der Neustart bei Minute 140 bestand den Vergleich.
  Der getrennte Beschusstest lief über 43.200 Schritte.
- Der Langlauf prüft den Spielstand und die Kamera. Kurzlebige
  Marschspuren sowie persönliche Treffer- und Brandspuren werden beim
  Laden und Seitenwechsel verworfen. Dauerhafte Trichter, Einbrüche
  und Ruinen stammen aus dem Spielstand. Die Regeneration der Halme
  beginnt nach 24 Spielsekunden. Schnee verwendet dieselben 6 oder
  32 Sekunden wie der Spielkern. Die Oberflächen reagieren innerhalb
  von 6 Sekunden auf Regen und trocknen über 24 Sekunden ab.
- Die gewöhnliche Wegwahl trifft die sichtbare Oberfläche. Die
  Bauvorschau und die zugehörige Auswahl verwenden beide das ungeschnittene
  Profil. An steilen Ufern könnte die Vorderkante sonst über das
  angrenzende Baufeld ragen. Der Test in Beaumont-Hamel prüft
  12.480 Feldmitten und 2.080 Bauecken.
- Die Messreihen entstanden während der Entwicklung nach dem Einbau
  der kartenspezifischen Gestaltung. Die letzte Änderung an der
  Beschriftung der Tab-Karte betrifft keine der gemessenen 3D-Ansichten.
  Die Bilder sind eigene Aufnahmen aus dem Spiel und für die Dokumentation
  als WebP gespeichert. Die statischen Aufnahmen ersetzen keine
  Bedienprüfung.
