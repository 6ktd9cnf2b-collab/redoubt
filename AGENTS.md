# Redoubt – Projektvorgaben

Der [Leitfaden für Erweiterungen](docs/Erweiterungen.md) beschreibt den Spielkern, die Priorität von Befehlen, die Kartenvarianten und die zugehörigen Prüfungen.

## Spiel und Technik

- Entwickle ein Echtzeit-Taktikspiel an historisch belegten Schauplätzen des Ersten Weltkriegs. Die Spieler steuern Einheiten aus einer schrägen, zoombaren 3D-Draufsicht.
- Verwende Godot 4 in der .NET-Ausgabe, C# und den Forward+-Renderer. Starte mit einer orthografischen Kamera. Halte Befehle, Wegfindung und Einheitenzustände so weit wie möglich in C#-Code, der sich ohne den Szenenbaum testen lässt.
- **macOS auf Apple Silicon (arm64) ist derzeit die einzige unterstützte Zielplattform.** Prüfe Spiel und Export lokal auf Apple Silicon.
- Führe Tests nach Möglichkeit headless aus. Verwende ein sichtbares Fenster nur für Prüfungen, die es benötigen, etwa für den Wechsel ins Vollbild.
- Lösche nach Abschluss der Prüfungen alle älteren lokalen Buildergebnisse einschließlich temporärer Vergleichskopien in Unterordnern. Behalte nur den jüngsten erfolgreich geprüften Build unter `build/Redoubt.app`. Erhalte dabei Werkzeuge, Quelldateien, Trainingsdaten und Messreihen in `build/`.
- Rendere die Spielwelt in Echtzeit. Verwende hochauflösende Landschaftstexturen und detailreiche Modelle für Waffen, Uniformen und Ausrüstung. Nutze entfernungsabhängige Detailstufen und prüfe Bildqualität und Leistung bei typischem Zoom und repräsentativer Einheitenzahl.
- Terrain3D kommt für den Höhenmodellimport und die Geländebearbeitung infrage. Prüfe bei Einsatz des Add-ons früh die Darstellung mit Metal und den Export auf macOS.

## Architektur und Wartbarkeit

- Beginne mit der [Zuordnung von Aufgabe, Quellcode und Test](docs/Erweiterungen.md#wo-änderungen-hingehören). Halte sie bei verschobenen Zuständigkeiten aktuell.
- Halte `Core` frei von Godot-Abhängigkeiten und definiere dort jede Spielregel einmal. Verwende für Vorschau, Bedienung und KI die sichtbaren Daten aus `BattleView`. Die Oberfläche erteilt Befehle über `Session`.
- Trenne Eingabeprüfung, Planung und Ausführung. Bewahre die Empfänger eines Befehls unabhängig von der aktuellen Auswahl. Prüfe vor dem Ausführen erneut, was sich seit der Planung geändert haben kann.
- Halte zusammengehörige Regeln und ihre Hilfsfunktionen in einer Datei. Gliedere große Klassen nach Aufgaben. Benenne Methoden nach ihrer Wirkung und kommentiere nur Gründe oder nicht offensichtliche Grenzen.
- Prüfe vor dem Löschen scheinbar ungenutzter Symbole auch Godot-Szenen, Signale, Serialisierung und Aufrufer in anderen Sprachen. Teste geänderte Schnittstellen mit ihren Verbrauchern.
- Sichere Fehler möglichst zuerst mit einem reproduzierbaren Test ab. Prüfe bei Befehlen auch Ablehnung, gemischte Auswahl und beide Seiten. Vergleiche bei Änderungen am Simulationsablauf Partien mit gleichem Startwert.
- Halte Kennungen und Formate für Spielstände und Netzwerk stabil. Prüfe beabsichtigte Änderungen mit gespeicherten Partien und dem Protokolltest und dokumentiere die betroffenen Versionen.

## Historische Recherche und Spielgestaltung

- Recherchiere **jede Schlacht gründlich**, bevor du ihre Karte und Einheiten ausarbeitest. Lege den dargestellten Ort, den Kartenausschnitt und den Zeitraum fest.
- Rekonstruiere Gelände, Gewässer, Wege, Bebauung, Vegetation und Befestigungen für den gewählten Zeitraum. Nutze historische Karten, Fotografien und andere zeitgenössische Quellen sowie belastbare Fachliteratur. Digitale Höhenmodelle können als Grundlage dienen.
- Recherchiere die beteiligten Truppen und Verbände, Uniformen, Waffen, Ausrüstung und Fahrzeuge. Prüfe, welche davon am gewählten Ort und zum gewählten Zeitpunkt belegt sind. Übertrage belegte Einsatzweisen in verständliche, abstrahierte Spielmechaniken.
- Dokumentiere die Quellen je Schlacht. Gib bei konkreten Angaben die Fundstelle an und vermerke widersprüchliche Angaben, Wissenslücken und plausible Rekonstruktionen.
- Gestalte die Schlacht als Taktikspiel mit verständlichen Regeln und einem lesbaren Spielfeld. Maßvolle künstlerische Freiheit ist zulässig, wenn sie Orientierung, Bedienbarkeit, Spieltempo oder Balance verbessert. Halte wesentliche Abweichungen und ihren spielerischen Zweck bei der Schlacht fest.

## Bilder, Assets und Lizenz

- Erstelle und rendere jedes neue Objekt der Spielwelt mit Blender. Lege die reproduzierbaren Blender-Quellen unter `art/` und die für Godot benötigten Modelle und Texturen unter `Game/Workshop/` ab. Prüfe das Ergebnis im Echtzeit-Renderer bei den vorgesehenen Zoomstufen.
- Gib jedem neuen Gebäude einer Spielseite die gleiche Flagge wie ihrem Hauptquartier. Verwende dafür `Scenario.Ensign(side)` und die gemeinsame Flaggendarstellung. Prüfe beide Seiten auf allen betroffenen Karten in allen Detailstufen und Schadenszuständen. Eine Ruine trägt keine Flagge.
- Redoubt steht unter der MIT-Lizenz. Erstelle Bilder, Modelle und Texturen vorzugsweise selbst. Rendere Standbilder und Vorschaubilder nach Möglichkeit in Blender vor oder erzeuge sie mit anderen eigenen Mitteln.
- Übernimm fremde Bilder, Modelle, Texturen, Karten und sonstige Assets nur mit nachweisbaren Rechten, die die vorgesehene Nutzung und Weitergabe der Dateien einschließlich kommerzieller Nutzung sowie geplante Bearbeitungen erlauben. Prüfe auch das Ausgangsmaterial eigener Renderings. Erstelle bei ungeklärten Rechten eine eigenständige Darstellung auf Grundlage nachweisbar nutzbarer Quellen.
- Dokumentiere bei übernommenen Assets Quelle, Urheberschaft und Lizenz oder Freigabe. Liefere erforderliche Lizenztexte und Namensnennungen mit und kennzeichne, für welche Dateien sie gelten.

## Offene Fragen

- Kläre offene Fragen, bevor du die davon betroffenen Entscheidungen umsetzt. Prüfe zuerst die Projektvorgaben, die lokale Projektdokumentation und bei historischen Fragen die Quellen.
- Bleibt eine Frage offen, frage den Auftraggeber gezielt nach und halte die Entscheidung in der lokalen Projektdokumentation fest. Arbeite an unabhängigen Aufgaben weiter.

## Entwicklung und Review

- Das private GitHub-Repository `6ktd9cnf2b-collab/redoubt` ist als `origin` eingerichtet. Keine CI-Pipeline einrichten. Prüfungen lokal ausführen.
- Erhöhe die Version und setze Release-Tags nur auf ausdrückliche Anfrage des Auftraggebers.

1. Prüfe den Arbeitsbaum und erhalte vorhandene Änderungen. Wechsle auf den lokalen Branch `main` und lege davon einen Arbeitsbranch mit dem Präfix `codex/` an.
2. Prüfe nach jeder Änderung den vollständigen Diff auf Fehler, unbeabsichtigte Änderungen und die Einhaltung dieser Vorgaben. Führe die für die Änderung relevanten Tests lokal aus. Prüfe bei Änderungen an Rendering oder Export auch den macOS-Build.
3. Behebe alle im Review festgestellten Fehler auf demselben Branch. Wiederhole die betroffenen Prüfungen und committe die geprüften Änderungen.
4. Wechsle zurück auf `main` und führe den Arbeitsbranch mit `git merge --ff-only <Arbeitsbranch>` zusammen. Prüfe den Stand und lösche anschließend den integrierten Arbeitsbranch mit `git branch -d <Arbeitsbranch>`.
