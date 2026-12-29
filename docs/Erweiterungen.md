# Redoubt erweitern

Dieser Leitfaden richtet sich an Entwickler und LLMs. Lies zuerst
[AGENTS.md](../AGENTS.md), die [Spielregeln](Spielhandbuch.md) und die zum
Auftrag gehörenden lokalen Unterlagen. Die Dossiers zu [Nimy](Mons-1914.md), zur [Somme](Somme-1916.md), zu [Verdun](Verdun-1916.md) und zum [Karpatenwinter](Karpatenwinter-1915.md) enthalten
die historischen Belege und die Entscheidungen des Auftraggebers.
Für die Bewegung gelten die Regeln zum [gemeinsamen Marsch](Somme-1916.md#gemeinsamer-marsch--17-dezember-2026)
und zum [Feindkontakt auf dem Marsch](Somme-1916.md#feindkontakt-und-zugstärke--17-dezember-2026).

## Wo Änderungen hingehören

| Aufgabe | Einstieg | Gegenprobe |
| --- | --- | --- |
| Gesamtbewertung und nächste Verbesserungen | [Skill `redoubt-game-review`](../skills/redoubt-game-review/SKILL.md) | [Aktuelles Spielreview](Spielreview/ViertePruefung.md) · [Dritte Prüfung](Spielreview/Nachpruefung.md) · [Zweite Prüfung](Spielreview/Folgepruefung.md) · [Erste Prüfung](Spielreview.md) · [Freiwillige Spielproben](Spieltest.md) |
| macOS-Export | [Exportprofile](../Game/export_presets.cfg), [lokaler Build](../build.py), [Metal-Bibliothek](../Inference/Inference.csproj) | [Prüfen auf macOS](#prüfen-auf-macos) |
| [Nimy 1914](Mons-1914.md) | [Kanal](../Core/Nimy.cs), [Pioniere](../Core/Bridges.cs), [Missionen](../Core/NimyCampaign.cs), [Brückenherrschaft](../Core/NimyBattle.cs), [KI](../Core/NimyPlanner.cs), [Bedienung](../Game/NimyPanel.cs), [Darstellung](../Game/NimyCanal.cs) | [Regeln](../Checks/NimyChecks.cs), [Wertung](../Checks/NimyCampaignChecks.cs), [Gefecht](../Checks/NimyBattleChecks.cs), [Bedienung](../Game/NimyCheck.cs), [Metal](../Game/NimyCanalCheck.cs) |
| Kampagnensterne und Lesefehler | [CampaignProgress](../Game/CampaignMenu.cs), [AtomicFile](../Game/VerdunFiles.cs) | [Somme und Winter](../Game/SommeCheck.cs), `--gefechtstest` |
| Entwurf verwerfen und Gefecht wiederholen | [Bestätigung](../Game/RestartDialog.cs), [Main](../Game/Main.cs), [Session](../Core/Session.cs) | [Gleiche Lage](../Checks/Scenarios.cs), [Neustart](../Game/CommandCheck.cs), [Entwurf](../Game/RollingCheck.cs), [F6](../Game/AttackCheck.cs) |
| Simulationsschritt und Bewegung | [Battle.cs](../Core/Battle.cs), [Movement.cs](../Core/Movement.cs), [Session.cs](../Core/Session.cs) | [Scenarios.cs](../Checks/Scenarios.cs), [Traffic.cs](../Checks/Traffic.cs) |
| Sicht, Zielwahl und Gefechte | [Observation.cs](../Core/Observation.cs), [Combat.cs](../Core/Combat.cs) | [Combat.cs](../Checks/Combat.cs), [Pozieres.cs](../Checks/Pozieres.cs) |
| Eingabe, Empfänger und Befehlsfolgen | [PlayerCommand.cs](../Core/PlayerCommand.cs), [SessionCommands.cs](../Core/SessionCommands.cs), [CommandTarget.cs](../Core/CommandTarget.cs), [OrderPlan.cs](../Core/OrderPlan.cs), [FollowupPreview.cs](../Core/FollowupPreview.cs) | [OrderPlan.cs](../Checks/OrderPlan.cs), [DuelChecks.cs](../Checks/DuelChecks.cs) |
| Marsch, Warteplätze und Grabenangriff | [Traffic.cs](../Core/Traffic.cs), [Movement.cs](../Core/Movement.cs), [Formation.cs](../Core/Formation.cs), [WaitingPlaces.cs](../Core/WaitingPlaces.cs), [Assault.cs](../Core/Assault.cs), [TrenchSweep.cs](../Core/TrenchSweep.cs) | [Traffic.cs](../Checks/Traffic.cs), [TrenchTraffic.cs](../Checks/TrenchTraffic.cs), [MarchCombat.cs](../Checks/MarchCombat.cs), [Assaults.cs](../Checks/Assaults.cs), [TrenchSweep.cs](../Checks/TrenchSweep.cs) |
| Übungsaufstellung und Seitenwechsel | [Practice.cs](../Core/Practice.cs), [Session.cs](../Core/Session.cs), [Main.cs](../Game/Main.cs) | [Practice.cs](../Checks/Practice.cs), [ExerciseCheck.cs](../Game/ExerciseCheck.cs) |
| Feuerwalze in der freien Übung | [RollingFire.cs](../Core/RollingFire.cs), [Suppression.cs](../Core/Suppression.cs), [RollingPanel.cs](../Game/RollingPanel.cs) | [Spielkern](../Checks/RollingFire.cs), [Bedienung](../Game/RollingCheck.cs) |
| [Freie Regeln](Spielhandbuch.md#freie-regeln) | [Standorte](../Core/RuleSites.cs), [Zeitablauf](../Core/Pozieres.cs), [Häuser](../Core/Facilities.cs), [MG](../Core/MachineGuns.cs), [Pioniere](../Core/Passages.cs), [KI](../Core/PozieresPlanner.cs) | [Karten und Spielweisen](../Checks/VariantChecks.cs), [Pozières](../Checks/Pozieres.cs), [Vergleich](../Checks/PozieresComparison.cs), [Metal](../Game/PozieresCheck.cs) |
| Angriffsplan, Wege und Zeitaufträge | [MarchRoutes](../Core/MarchRoutes.cs), [TimedOrders](../Core/TimedOrders.cs), [Formation](../Core/Formation.cs), [AttackPanel](../Game/AttackPanel.cs), [Zugschilder](../Game/PlatoonMarkers.cs), [Batteriestärke](../Game/BatteryPanel.cs), [Zielbeschriftung](../Game/Objectives.cs) | [Zeitaufträge](../Checks/TimedOrders.cs), [Feuerwarnungen](../Checks/AttackChecks.cs), [Bedienung](../Game/AttackCheck.cs) |
| Reserve, Zwischenziele und Zuggeschichte | [Coordinated](../Core/Coordinated.cs), [FieldLog](../Core/FieldLog.cs), [SerreJournal](../Core/SerreJournal.cs), [Gefechtsbericht](../Game/Journal.cs), [FieldHistory](../Game/FieldHistory.cs) | [Serre](../Checks/AttackChecks.cs), [Zugbuch](../Checks/SerreJournal.cs), [Folgeaufstellung](../Game/JournalCheck.cs), [Verdun](../Checks/VerdunReserve.cs) |
| Taktische Vergleiche | [Angriffsvarianten](../Checks/AttackSeries.cs), [Kampagne](../Checks/SerreBalance.cs), [Verdun](../Checks/VerdunReserve.cs) | [Paarvergleich](../Checks/vielfalt.py), [Messreihen](Angriff/Vielfalt.md) |
| Wege und Versorgung in Serre | [Hollow.cs](../Core/Hollow.cs), [Connection.cs](../Core/Connection.cs), [DrillPanel.cs](../Game/DrillPanel.cs) | [Mulde](../Checks/HollowChecks.cs), [Verbindung](../Checks/ConnectionChecks.cs), [Bedienung](../Game/DrillCheck.cs) |
| Übungsheft und Auswertung | [Lessons.cs](../Core/Lessons.cs), [Attempt.cs](../Core/Attempt.cs), [LessonMenu.cs](../Game/LessonMenu.cs), [LessonPanel.cs](../Game/LessonPanel.cs) | [Kernprüfung](../Checks/Lessons.cs), [Exportprüfung](../Game/LessonCheck.cs) |
| Bajonett und Nahkampf | [Bayonets.cs](../Core/Bayonets.cs), [Combat.cs](../Core/Combat.cs), [FigureMesh.cs](../Game/FigureMesh.cs) | [Initiative.cs](../Checks/Initiative.cs), [BlastCheck.cs](../Game/BlastCheck.cs) |
| Hinterhalt und Tarnung | [Ambush.cs](../Core/Ambush.cs), [Observation.cs](../Core/Observation.cs), [Waypoints.cs](../Game/Waypoints.cs) | [Ambush.cs](../Checks/Ambush.cs), [ExerciseCheck.cs](../Game/ExerciseCheck.cs) |
| Explosionsvarianten | [effects.py](../art/effects.py), [Explosions.cs](../Game/Explosions.cs), [Burst.gdshader](../Game/Burst.gdshader) | [Kernprüfung](../Checks/Explosions.cs), [Import](../Game/DetailCheck.cs), [Spielansichten](../Game/BlastCheck.cs) |
| Feueraufträge, Munition und Flugbahn | [FireOrders.cs](../Core/FireOrders.cs), [Ammunition.cs](../Core/Ammunition.cs), [Artillery.cs](../Core/Artillery.cs), [Waypoints.cs](../Game/Waypoints.cs), [Explosions.cs](../Game/Explosions.cs) | [FireOrders.cs](../Checks/FireOrders.cs), [ExportCheck.cs](../Game/ExportCheck.cs), [ExerciseCheck.cs](../Game/ExerciseCheck.cs), [BlastCheck.cs](../Game/BlastCheck.cs) |
| Befehle und Priorität | [UnitCommands.cs](../Core/UnitCommands.cs), [Orders.cs](../Core/Orders.cs), [PositionOrders.cs](../Core/PositionOrders.cs), [March.cs](../Core/March.cs) | [Autonomy.cs](../Checks/Autonomy.cs), [PositionOrders.cs](../Checks/PositionOrders.cs), [CommandChanges.cs](../Checks/CommandChanges.cs) |
| Startzüge und gemeinsame Tasten | [FormStartingPlatoon](../Core/Platoons.cs), [Gefecht](../Core/Session.cs), [Kampagne](../Core/Campaign.cs), [Duell](../Core/Network/DuelSettings.cs), [Tasten](../Game/Tasten.txt) | [Freie Übung](../Checks/FreePractice.cs), [Neustart](../Checks/Scenarios.cs), [Tasten und Zugmenü](../Game/CommandCheck.cs), [Netzwerk](../Game/NetworkCheck.cs) |
| Zugführung, Ersatz und Versorgung | [Platoons.cs](../Core/Platoons.cs), [Formation.cs](../Core/Formation.cs), [Defence.cs](../Core/Defence.cs), [Medics.cs](../Core/Medics.cs), [PlatoonPanel.cs](../Game/PlatoonPanel.cs), [PlatoonMarkers.cs](../Game/PlatoonMarkers.cs) | [Platoons.cs](../Checks/Platoons.cs), [Defence.cs](../Checks/Defence.cs), [TrainingCheck.cs](../Game/TrainingCheck.cs) |
| Zugangriff und automatisches Nachrücken | [PlatoonCommands.cs](../Core/PlatoonCommands.cs), [PlatoonSupport.cs](../Core/PlatoonSupport.cs), [Medics.cs](../Core/Medics.cs), [Orders.cs](../Core/Orders.cs), [Movement.cs](../Core/Movement.cs) | [Zugbefehle](../Checks/PlatoonCommands.cs), [Duell](../Checks/DuelChecks.cs) |
| Umgehen, Binden und Wiederanschluss | [MarchDecision.cs](../Core/MarchDecision.cs), [MarchTactics.cs](../Core/MarchTactics.cs), [Formation.cs](../Core/Formation.cs) | [Abwägung](../Checks/MarchDecision.cs), [Marschtests](../Checks/MarchTactics.cs), [Vergleich](../Checks/Exercises.cs), [Übungsheft](../Game/ExerciseBookCheck.cs) |
| Überschlagendes Vorgehen | [Bounding.cs](../Core/Bounding.cs), [MarchDecision.cs](../Core/MarchDecision.cs), [Formation.cs](../Core/Formation.cs), [Initiative.cs](../Core/Initiative.cs) | [Gruppenwechsel](../Checks/Bounding.cs), [Lagebeurteilung](../Checks/MarchReview.cs), [Abwägung](../Checks/MarchDecision.cs), [Marschaufträge](../Checks/MarchExercise.cs), [Sprungwechsel](../Checks/BoundingExercise.cs), [Übungsheft](../Game/ExerciseBookCheck.cs) |
| Verhalten freier Trupps | [Autonomy.cs](../Core/Autonomy.cs), [Initiative.cs](../Core/Initiative.cs), [Posting.cs](../Core/Posting.cs) | [Reaction.cs](../Checks/Reaction.cs), [Posting.cs](../Checks/Posting.cs) |
| Waffenfabrik, Flugplatz und Baulinien | [Training.cs](../Core/Training.cs), [GunMovement.cs](../Core/GunMovement.cs), [Flight.cs](../Core/Flight.cs), [Construction.cs](../Core/Construction.cs) | [Produktion](../Checks/Production.cs), [Flugplätze](../Checks/Airfields.cs), [Ausfahrten](../Game/AirCheck.cs) |
| Ausbildung in der Kaserne | [Training.cs](../Core/Training.cs), [TrainingPanel.cs](../Game/TrainingPanel.cs) | [Posting.cs](../Checks/Posting.cs), [TrainingCheck.cs](../Game/TrainingCheck.cs) |
| Belastungstest an der Front | [FrontDeployment.cs](../Checks/FrontDeployment.cs), [FrontCheck.cs](../Game/FrontCheck.cs) | [Posting.cs](../Checks/Posting.cs), `--benchmark --front --vergleich` |
| Computergegner | [BattlePlanner.cs](../Core/BattlePlanner.cs), [Eröffnungen](../Core/Opening.cs), [Lagebeurteilung](../Core/FieldPlanner.cs), [Strategy.cs](../Core/Strategy.cs), [Hinterhalt](../Core/AmbushPlanner.cs) | [Eröffnungen](../Checks/OpeningChecks.cs), [Feste und freie Lose](KI-Balance.md#feste-und-freie-eröffnungen-nachprüfen), [Planungsreihenfolge](../Checks/OrderProbe.cs), [Gegenangriffe](../Checks/FieldPlannerChecks.cs), [Partieserie](../Checks/OpeningSeries.cs), [Balance](../Checks/balance.py), [Siegquoten](../Checks/eroeffnungen.py), [League.cs](../Checks/League.cs), [Control.cs](../Checks/Control.cs), [Hinterhalt](../Checks/AmbushPlanner.cs) |
| Zielwahl und [lokales KI-Training](KI-Training.md) | [TargetChoice.cs](../Core/TargetChoice.cs), [SelfPlay.cs](../Checks/SelfPlay.cs), [Trainer](../Training/run.py) | [Zielwahl](../Checks/TargetChecks.cs), [Serien und Wiederaufnahme](../Training/test_series.py) |
| [48 Eingaben für die Zielwahl](KI-Training.md#eingabeschema-3) und Netzgrößen | [Merkmale](../Core/TargetChoice.cs), [Training](../Training/study.py), [Größenvergleich](../Training/targets.py), [Metal](../Inference/MetalNetwork.cs) | [Sicht und Reichweiten](../Checks/TargetChecks.cs), [Vergleich](../Training/test_study.py), [CPU und Metal](../InferenceChecks/Program.cs) |
| [Lernziele und gemischte Trainingslagen](KI-Training.md#rollenspezifische-lernziele-und-gemischte-szenarien) | [Eröffnung](../Checks/League.cs), [Varianten und Zähler](../Checks/SelfPlay.cs), [Paarung](../Training/series.py), [Lernziele](../Training/study.py) | [Eingaben](../Checks/TargetChecks.cs), [Rollenziele und Vergleich](../Training/test_study.py) |
| Karten, Wertung und Wege | [Scenario.cs](../Core/Scenario.cs), [Control.cs](../Core/Control.cs), [Board.cs](../Core/Board.cs) | [Control.cs](../Checks/Control.cs), [Wegkosten und Gleichstände](../Checks/TargetChecks.cs) |
| Direktes 1 gegen 1 | [Netzwerkprotokoll](Netzwerk.md), [Duel.cs](../Core/Network/Duel.cs), [NetworkMenu.cs](../Game/NetworkMenu.cs) | [Protokoll](../Checks/DuelChecks.cs), [Verbindung](../Checks/DuelNetwork.cs), [Bedienung](../Game/NetworkCheck.cs) |
| Menü, Tastatur und Maus | [Lobby.cs](../Game/Lobby.cs), [Main.cs](../Game/Main.cs), [OrderBar.cs](../Game/OrderBar.cs) | [ExportCheck.cs](../Game/ExportCheck.cs) |
| Fenstergröße, Vollbild und Beenden | [DisplayMode.cs](../Game/DisplayMode.cs), [Lobby.cs](../Game/Lobby.cs) | [Anzeigetest](../Game/ExportCheck.cs), [Befehlsmenü](../Game/ControlsCheck.cs) |
| Übergabe von Grafikressourcen an Godot | [Gelände](../Game/Landscape.cs), [Materialien](../Game/Workshop.cs), [Menüflächen](../Game/Lobby.cs) | [Speichertest](../Checks/godot_memory.py) |
| [Hauptmenü und Kartenwahl](Startbilder.md) | [Navigation und Einstellungen](../Game/MenuNavigation.cs), [Darstellung](../Game/TitleScreen.cs), [Druckstruktur](../Game/Letterpress.gdshader), [Geländefoto](../Game/FieldPhoto.gdshader) | [TitleCheck.cs](../Game/TitleCheck.cs) |
| F2, Zielanzeigen, Punktestand | [AutonomyPanel.cs](../Game/AutonomyPanel.cs), [Objectives.cs](../Game/Objectives.cs), [Hud.cs](../Game/Hud.cs) | [AutonomyCheck.cs](../Game/AutonomyCheck.cs) |
| Gesamtansicht in Verdun | [FieldViewport.cs](../Game/FieldViewport.cs), [Overview.cs](../Game/Overview.cs), [Overview.gdshader](../Game/Overview.gdshader) | [Bildvergleich](../Game/FieldViewportCheck.cs), [Frontmessung](../Game/FrontCheck.cs), [Abnahme](Abnahme.md#verdun-in-der-gesamtansicht) |
| Adaptive 3D-Auflösung und Schwenks | [FieldQuality.cs](../Game/FieldQuality.cs), [GroundRelief.cs](../Game/GroundRelief.cs), [Landscape.cs](../Game/Landscape.cs) | [Qualitätsprüfung](../Game/QualityCheck.cs), [Serre und Verdun](Abnahme.md#kamerafahrt-und-bildqualität) |
| Bildzeiten und späte Verdun-Partie | [Main.cs](../Game/Main.cs), [FrontTrace.cs](../Game/FrontTrace.cs), [VerdunLoad.cs](../Checks/VerdunLoad.cs), [Wegsuche](../Core/Board.cs) | [Messreihe](../Checks/verdun_frames.py), [Nahsicht](Abnahme.md#nahsicht-in-verdun), [Dauerläufe](Spielreview/Verdun.md), [Wege nach Fleury](Spielreview/Wege.md), `--rundfahrt`, `--spaetlast`, `--dauerlauf`, `--verdun-schritte` |
| [Beschussfolgen](Beschuss.md) | [Scars.cs](../Game/Scars.cs), [GroundEffects.cs](../Game/GroundEffects.cs), [Explosions.cs](../Game/Explosions.cs), [Trenchwork.cs](../Game/Trenchwork.cs), [Remnants.cs](../Game/Remnants.cs), [aftermath.py](../art/aftermath.py), [forts.py](../art/forts.py) | [Serre](../Checks/DamageDrill.cs), [Spuren und Last](../Game/DamageCheck.cs), [Gegenproben](../Game/DamageSitesCheck.cs), [Messreihen](../Checks/verdun_frames.py), `--beschussfolge` |
| [Truppbewegungen in Serre](Trupps.md) | [SquadMotion.cs](../Game/SquadMotion.cs), [Troops.cs](../Game/Troops.cs), [Uniform.gdshader](../Game/Uniform.gdshader), [drill.py](../art/drill.py) | [Befehle](../Checks/SquadDrill.cs), [Regeln](../Checks/SquadChecks.cs), [Bildfolgen](../Game/SquadCheck.cs), `--hangtest --truppfolge` |
| [Kartenprofile und Abnahme](Landkarten.md) | [Scenery.cs](../Core/Scenery.cs), [Landscapes.cs](../Core/Landscapes.cs), [Fields.cs](../Game/Fields.cs) | [LandscapeChecks.cs](../Checks/LandscapeChecks.cs), [LandscapeCheck.cs](../Game/LandscapeCheck.cs) |
| [Bewuchs, Hinterland und Detailstufen](Gelaende.md#gehölze-grasnarbe-und-hinterland) | [canopy.py](../art/canopy.py), [TerrainModels.cs](../Game/TerrainModels.cs), [Hinterland.cs](../Game/Hinterland.cs), [Ground.gdshader](../Game/Ground.gdshader) | [BorderCheck.cs](../Game/BorderCheck.cs), [ReliefCheck.cs](../Game/ReliefCheck.cs), [DetailCheck.cs](../Game/DetailCheck.cs) |
| Lagekarte, Sicht, Beschusswarnung und Nachschub | [Topography.cs](../Game/Topography.cs), [MapLayers.cs](../Game/MapLayers.cs), [Artillery.cs](../Core/Artillery.cs), [VerdunFront.cs](../Core/VerdunFront.cs), [VerdunPanel.cs](../Game/VerdunPanel.cs), [Delivery.cs](../Game/Delivery.cs) | [LayerCheck.cs](../Game/LayerCheck.cs), [DrillCheck.cs](../Game/DrillCheck.cs), [FrontChecks.cs](../Checks/FrontChecks.cs), [Reaction.cs](../Checks/Reaction.cs) |
| Gelände, Licht und Vegetation | [Landscape.cs](../Game/Landscape.cs), [TerrainModels.cs](../Game/TerrainModels.cs), [Trenchwork.cs](../Game/Trenchwork.cs), [Main.cs](../Game/Main.cs) | [Benchmark.cs](../Game/Benchmark.cs), [Herkunft der Texturen](Gelaende.md) |
| Blender-Modelle und Oberflächen | [workshop.py](../art/workshop.py), [scenery.py](../art/scenery.py), [works.py](../art/works.py), [landscape.py](../art/landscape.py), [bake.py](../art/bake.py), [Workshop.cs](../Game/Workshop.cs) | [DetailCheck.cs](../Game/DetailCheck.cs), [WorksCheck.cs](../Game/WorksCheck.cs), [Bildvergleich](Abnahme.md) |
| MG- und Artilleriemodelle | [ordnance.py](../art/ordnance.py), [Ordnance.cs](../Game/Ordnance.cs), [Animation](../Game/Ordnance.gdshaderinc), [Schussgeräusche](../art/reports.py) | [Modellprüfung](../Game/ModelCheck.cs), [Tonprüfung](../Game/AudioCheck.cs) |

### Vom Klick zum Simulationsschritt

1. `BattleView.PlanCommand` bestimmt die Aktion anhand der sichtbaren Lage.
   Die Oberfläche erteilt den Befehl über `Session.Command`, `Session.Order`
   oder `Session.Submit`. Die Empfänger stehen im Befehl.
2. `PlayerCommand.Valid` prüft die Eingaben, `Battle.Owns` die Zugehörigkeit.
   `Session.Execute` führt direkte, geplante und übertragene `PlayerCommand`-Befehle aus.
   `ChangedRecipients` ermittelt für Folgeaufträge und Übungswertung, welche
   Trupps einen Auftrag angenommen haben.
3. Lokal ruft `Main._Process` je `Session.StepSeconds` einmal `Session.Step` auf.
   Im [Netzwerkspiel](Netzwerk.md) verarbeitet `Duel` beide Befehlslisten vor
   `Session.AdvanceTurn`. Die Reihenfolge der Simulation steht in `Battle.Advance`.
   Pro Spielsekunde laufen `Battle.TicksPerSecond` Schritte, unabhängig von der Bildrate.

Kosten und Zeiten stehen in [Roster.cs](../Core/Roster.cs). Für feste
Aufstellungen gilt `Scenario.FixedRosterReason`.

Bei einer offenen Bestätigung verarbeitet `ConfirmationInput` die Eingabe
vor Hilfe und Karte. Esc schließt in der Planung zunächst die Zielwahl
oder den Angriffsplan. Ein gefüllter Entwurf bleibt bis zur Zustimmung
erhalten. `ConfirmLeave` schützt ihn auch beim Schließen des Fensters.
`--walzentest` prüft auch bestehende Folgeaufträge. Mit
`--zugbuchtest --angriffsplan` prüfst du Zug und Batterie in derselben Pause.

Nur der Konstruktor für freie Einzelgefechte setzt `Session.CanRepeatBattle`.
Bei `Restart` rekonstruiert der Spielkern Karte, Modus und Regeln mit
dem übergebenen Startwert. `Main` liefert für **Gleiche Lage** den
Startwert der laufenden Partie, auch nach dem Laden in Verdun.
`--wiederholen` in Checks vergleicht den Verlauf mit denselben Befehlen,
`--verdun-datei` prüft den Neustart nach dem Laden. Freie Übungen,
Kampagnen und Zugbuch behalten ihre eigenen Startfunktionen.

## Eine Aufgabe ins Übungsheft aufnehmen

Trage in `LessonBook.Entries` eine dauerhafte Kennung, die Version und
eine Funktion ein, die aus `LessonStart` eine `Lesson` erzeugt. Erhöhe die
Version, wenn sich Aufstellung, Regeln, Zeit oder Auswertung ändern.
Menü und Prüfläufe laden die Definition über `LessonBook.Open`. Die
Beispielaufgabe „Zwei Abschnitte“ verwendet die bestehende Grabenkarte
von Beaumont-Hamel und eine für die Bedienübung gewählte Aufstellung.

| Teil der Definition | Bedeutung |
| --- | --- |
| `LessonStart` | Kennung, Version, Startseite, ganzzahliger Startwert, Übungsart, optionales Gegnerprofil, eigene Autonomie, erstes Teilziel ab null und Herkunft des Laufs |
| `Map` und `Rules` | Die Karte bestimmt Zonen und Siegmodus. `BattleRules` steuert Computergegner, Seitenwechsel, unbegrenzten Nachschub und Siegwertung einzeln. Ein aktiver Gegner schließt den Seitenwechsel aus. |
| `Units` und `Sections` | Die Reihenfolge der fertigen Einheiten und Gebäude legt ihre IDs ab null fest. Die Grabenkarte kann je Abschnitt Besitz und Punkte beider Seiten vorgeben. Eine leere Liste behält die Ausgangswerte der Karte. |
| `Events` | Ein `TimedOrder` erteilt vor dem angegebenen Schritt einen regulären Einnahmeauftrag für Seite, Einheiten-ID und Zonenindex. Ein ausgefallener Trupp entfällt. |
| `Goals` und `Limit` | Jedes `LessonGoal` hat Titel, Hinweis und eine Bedingung für die Sicht der Startseite. `SectionGoal` prüft Besitz, `VictoryGoal` den regulären Sieg. Erreichte Ziele bleiben vermerkt. Nach dem letzten erlaubten Schritt zählt zuerst die Zielerfüllung, dann der Ablauf der Zeit. |
| `Plan` | Optionales Lernziel mit Bezugspunkten. Die elf Aufgaben aus [Exercises.cs](../Core/Exercises.cs) verbinden die Ansicht der Startseite mit tatsächlich bestätigten Eingaben. `Milestone` kann wieder offen werden, etwa bei Verlust von B. |
| `Partition` | Standard ist `Regression`. Nur ausdrücklich zugewiesene Varianten kommen für automatische Serien infrage. |

`new Session(lesson)` prüft unter anderem die Grundflächen, die Wege zu
den Zielen, Zeitpunkte und Teilnehmer, die Regeln und die Punktestände.
Die Sitzung führt die normale `Battle`. Nach jedem Schritt bewertet
`Attempt` die Sicht der Startseite. Ein F3-Wechsel ändert nur die
Bedienperspektive. `Restart()` erzeugt die Lage erneut, `Abort()` beendet
einen offenen Versuch. Für eine Teilaufgabe erzeugt die Funktion den
zugehörigen Startzustand neu. In Version 1 beginnt `Part=1` mit B in
eigenem Besitz. Die Uhr läuft dann 180 Schritte.

Diese beiden Befehle dienen als Referenz für die Spielansicht.

```csharp
var start = new LessonStart("beaumont-abschnitte", 1, Side.Blue, 1916,
    LessonMode.Guided, Source: RunSource.Check);
var session = new Session(LessonBook.Open(start));
session.Order([2], OrderKind.Capture, 1);
for (int i = 0; i < 120; i++) session.Step();
session.Order([3], OrderKind.Capture, 0);
while (!session.Ended) session.Step();
var result = session.Result!;
```

### Übungen mit mehreren Schritten

[ExerciseSetup.cs](../Core/ExerciseSetup.cs) baut die Startzustände
über die üblichen Zug- und Auftragsregeln auf. Die Aufstellung beginnt
mit den beiden Hauptquartieren und der ersten beteiligten Einheit.
Die festen IDs beziehen sich nur auf diese Version der Aufstellung.
Die gemeinsame Karte bleibt unverändert. `Unbound` schaltet beim
Infanteriemassenangriff die anfängliche Zugbildung aus und erhält einen
eigenen Bestzeitschlüssel. Im selbstständigen Sanitätsdienst dienen
die Startstufen 1 und 3 als Vergleich.

Für [Feindkontakt auf dem Marsch](Spielhandbuch.md#zugvergleich-in-serre)
verwendet das Heft Version 5. Die Versionen 2 bis 4 behalten dieselben
Startlagen und getrennte Bestzeiten. Version 1 bleibt mit ihren zehn bisherigen
Aufstellungen und eigenem Bestzeitschlüssel abrufbar. Die 40 Startwerte
der Herausforderung verteilen sich ab 10000 reihum auf Flankenposten,
Pionier am Weg, MG-Stellung und verteidigtes Ziel. Je Gruppe gibt es
fünf Marschbahnen mit je zwei Stellungen für den zweiten Kontakt.

Die Übung [Überschlagendes Vorgehen](Spielhandbuch.md#sprungwechsel-in-serre)
hat die Kennung `sprungwechsel` und Version 4. Die alten Bestzeiten aus
den Versionen 1 bis 3 bleiben getrennt. Je fünf aufeinanderfolgende
Startwerte ab 10000 bilden eine Reihe aus früher Sicht, Doppelposten,
freiem Weg, MG am Wegrand und spätem Kontakt. Vier Bahnen mit je zwei
Flanken ergeben acht Reihen. `OtherBalloonSetup` verbindet die erste
mit der letzten Lage jeder Reihe. Die geführte Übung verwendet die
Aufstellung von 10000. Der Ballon steht am Ende der Einheitenliste,
damit die IDs der Trupps und der beiden Posten gleich bleiben.
Der Zug erhält ausschließlich die regulären Beobachtungen.

[`MarchReport.Reference`](../Core/MarchExercise.cs) startet für jede
Taktik eine eigene Sitzung mit der Aufstellung, Startseite, Startstufe
und dem Startwert des Spielers. Die Auswertung beim Feindkontakt
vergleicht Geschlossen und Flexibel, beim Sprungwechsel alle vier
Taktiken. Jede Referenz erhält vor dem ersten Schritt genau einen
Positionsauftrag. Das Ergebnisfenster behält die Ergebnisse bis
zum Neustart oder Lagewechsel. Die Referenzen laufen als `Check`.
Sie setzen keine Bestzeiten und liefern keine Trainingsdaten.

`Battle.RecordMarch` vergleicht die Sicherung vor und nach dem Aufstellen
der Formation innerhalb desselben Schritts. Verlässt ein Trupp dabei
die Sicherung, ist er zum Zug zurückgekehrt.
Einzelbefehle zwischen den Schritten und Verluste im anschließenden
Gefecht zählen dabei nicht als Rückkehr. `OrderTicks` läuft ab dem
ersten Positionsauftrag für Punkt 1 und bleibt ohne Auftrag leer.
`Health` summiert die Lebenspunkte der ursprünglichen acht Trupps,
`Strength` teilt sie durch ihre gemeinsame Anfangsstärke. Alle acht Trupps zählen gleich.

Die [Vergleichsserie](../Checks/Exercises.cs) mit `--zugtaktik` nutzt
dieselben Referenzen sowie auftragsorientiertes und überschlagendes
Vorgehen. Die 40 Aufstellungen ergeben mit zwei Seiten, vier F2-Stufen
und vier Taktiken 1.280 Läufe.
Jede Zeile enthält auch Startwert, Auftragssekunden, Lebenspunkte,
Kampfkraft in Prozent, Szenario, Sprünge und Wechsel. `RecordMarch`
zählt einen Sprung einmal beim Start. Ein Wechsel setzt voraus, dass
eine Gruppe die andere ablöst. Der erste Sprung nach einer Unterbrechung
zählt deshalb nur als Sprung. Bei Fehlschlägen endet die Messung
mit dem Versuch. Für einen [Zeitvergleich](Abnahme.md#zugvergleich-in-serre--17-dezember-2026)
je Startwert, Seite und F2-Stufe nur beidseitig erfüllte Aufträge paaren.

Mit `--zugtaktik --sprungwechsel` entstehen weitere 1.280 Läufe. Die
CSV enthält zusätzlich die Zahl automatischer und abgeschlossener
Sprünge, die Spielschritte in der Sprungformation und den Grund für
den ersten automatischen Sprung. `MarchBound.AtPosts` prüft nach der
Bewegung die Plätze der vorrückenden Gruppe und des Bezugstrupps.
`MarchPast` zählt jede Ankunft nur einmal, auch beim Warten auf die
Lageprüfung. Die abschließende Ankunft kann ohne Ablösung bleiben.

[ExerciseProgress.cs](../Core/ExerciseProgress.cs) prüft den Zustand
unmittelbar vor und nach einem Befehl sowie nach jedem Spielschritt.
Abbruch der Vorschau, angenommener Modus und tatsächlich übernommene
Felder bleiben getrennt. Der Vergleich in
`InputCounts` folgt dem [Spieltest](Spieltest.md#vergleich-mit-und-ohne-zugführung-für-41).
Ein automatischer Durchlauf misst keine menschliche Entlastung.

[Predictions.cs](../Core/Predictions.cs) hält die Uhr bis zur einmaligen
Antwort an. Die Prognose der Punkte folgt dem ursprünglichen Besitz
einschließlich der gleichzeitigen letzten Wertung. Die tatsächliche
Wertung verbleibt in `Battle.UpdateControl`. Beim Wegevergleich gibt
der Spieler das Mittelfeld vor. Zwei frische Partien prüfen es mit
demselben Trupp ab demselben Start. Die reguläre Zielwahl der KI darf
jedes Feld der Zone belegen. Beim Seitenwechsel bleibt das Heft an
die Startseite gebunden.

### Abgrenzung zum KI-Training

- `BattlePlanner.Play` und `DelegateOrders` rufen `Battle.PlanTargets` auf.
  `Strategy` bestimmt die Reihenfolge der Trupps und die klassische
  Referenz. `SetTargetEvaluator` setzt einen Bewerter je Seite. Im Spiel
  unterscheidet `Policy` anhand von `TargetChoice.Delegated` die beiden
  Rollen. Fehlt eine davon, gilt für sie die klassische Wahl. Bei neuen
  Merkmalen oder geänderter Bedeutung
  `TargetChoice.Version` erhöhen und [Eingabe, Tests und Export](KI-Training.md)
  gemeinsam anpassen.
- `Strategy.ReviewZone` prüft für den ausgewählten freien Trupp den
  bisherigen Auftrag und die Wegzeit zu noch verfügbaren Plätzen.
  `Reference` und das Merkmal `reference` bezeichnen die so geprüfte
  klassische Wahl. Die interne `RankedZone` hält nur für den Vergleich
  die ursprüngliche Zuteilung fest. Sie fehlt in den Modelldaten.
  Bei der Grabenherrschaft nutzen die Regel und das Merkmal
  `before_deadline` dieselbe Berechnung der verbleibenden Zeit.
- [`--regelvergleich`](../Checks/RuleComparison.cs) spielt jeden Fall
  zweimal gegen die ursprüngliche Zuteilung. Nur die untersuchte Seite
  wechselt zur neuen Regel. Der erste Startwert muss mindestens 20000
  betragen und bei Division durch 20 den Rest 16 für die Validierung
  oder 18 für den Abschlusstest haben. Die Anzahl der Startwerte muss
  gerade sein. Auf 960018 und 960019 folgen 960038 und 960039.
  Der [Vergleich](Abnahme.md#klassische-zielwahl--15-dezember-2026)
  verwendet 100 Startwerte und schreibt 9.600 JSON-Zeilen. Die
  [Auswertung](../Training/rules.py) erwartet alle 100 Startwerte
  in derselben Reihenfolge und nutzt die [Python-Umgebung](KI-Training.md#einrichtung-auf-macos).

  ```sh
  mkdir -p build/regelvergleich
  dotnet build -c Release Checks
  dotnet Checks/bin/Release/net10.0/Checks.dll --regelvergleich 960018 100 > build/regelvergleich/partien.jsonl
  build/ki-venv/bin/python Training/rules.py build/regelvergleich/partien.jsonl 960018 build/regelvergleich/vergleich.csv
  ```

- Für #23 und #24 liefert `lesson.Choices(view, busy)` erreichbare
  Zonen je freiem Trupp in fester Reihenfolge. Übergib nur die
  `BattleView` der handelnden Seite und bereits gebundene IDs. Auf der
  Spielerseite gilt Stufe 4. Direkte Aufträge, Zugmitglieder
  und Sanitäter bleiben ausgenommen. Hinweise, nächste Ereignisse und
  `LessonResult` gehören weder in die Eingabe noch in die Zielbewertung.
- `Player` gehört immer zu `Human`. `Check` setzt `Regression` voraus.
  Diese Läufe bleiben außerhalb von Training und Modellauswahl.
  `Simulation` setzt eine freigegebene vollständige Herausforderung
  mit mindestens einem freien Trupp und zwei erreichbaren Zielen voraus.
  Der Beispielaufruf für #25 und #26 nutzt die klassische Planung auf
  beiden Seiten. Er trainiert kein Modell.
- Bei „Zwei Abschnitte“ in Version 1 sind 1916 und 10000 bis 10007 für feste Prüfungen
  reserviert. Ab 10008 wiederholt sich die Aufteilung nach 32 Werten.
  Die ersten 24 gehören zum Training, die nächsten vier zur Validierung
  und die letzten vier zum Abschlusstest. Dieselbe Aufstellung bleibt
  über Seiten, Eröffnungen und Gegnerprofile in derselben Teilmenge.
  Der Abschlusstest bleibt bis zur Endauswertung zurückgehalten.
- [`--spielserie 10008`](../Checks/ExerciseDecisions.cs) liefert sechs
  JSON-Zeilen für die freien Varianten des Infanteriemassenangriffs,
  den Wettlauf und den Wegevergleich, jeweils mit beiden Seiten.
  Startwerte 10000–10007 und 1916 bleiben feste Gegenproben, 10008–10031
  dienen dem Training, 10032–10035 der Validierung und 10036–10039 dem
  Abschlusstest. Die Prüfung kontrolliert, dass sich Ausgangslagen
  nicht über die Grenzen hinweg wiederholen. Die Ausgabe enthält
  zulässige Zielpaare beim Start, Wechsel, Schritte ohne Zuweisung,
  beibehaltene Ziele und die erste Ankunft je Trupp. Der klassische
  Planer liefert die Referenz. `ModelDecisions` bleibt in diesem
  Prüflauf null. Für Modellvergleiche `Training/run.py collect --lesson`
  mit Laufverzeichnis, Kennung und `--model` verwenden.
- Die zweite [Übungsserie für #84](KI-Studie.md) verwendet nur für
  `Simulation` die Version 2 und neue Aufstellungen. 11000–11023,
  11024–11027 und 11028–11031 gehören zum Training, zur Validierung
  und zum Abschlusstest. Diese drei Simulationsvarianten bleiben vom
  Übungsheft getrennt.
- Die weiteren Aufgaben dienen Regeltests und dem Zugvergleich. Für den Sichtvergleich
  erhält der Planer dieselbe Beobachtung mit und ohne verborgenen
  Trupp. Für die beiden Linienaufgaben ergänzt nur die Gegenprobe
  freie Trupps und ein terminiertes Ereignis. Ein alter Vorschlag
  braucht beim Einlösen erneut die aktuelle Sitzung und die zulässigen
  Alternativen. [InferenceChecks](../InferenceChecks/Program.cs) prüft
  zusätzlich Abschalten, Gerätewechsel und ungültige Antworten.
- `--uebungslauf` gibt je Seite eine JSON-Zeile mit Startdaten, Karte,
  Regelwerk, Eröffnung, Teilmenge, Zielergebnis und Spielstand aus.
  `State` beschreibt die Übung. `Outcome` bleibt bis zum regulären
  Partieende leer. Die Zählung dieser Läufe bleibt von den 100.000
  vollständigen Partien in #30 getrennt. Im Spiel bleiben
  Modellwahl, klassischer Gegner und F2 unabhängig.

## Einen Befehl hinzufügen

1. Beschreibe Start, erlaubte Teilnehmer, Ziel, Fehlschlag, Abschluss und
   Abbruch. Prüfe vor dem Ersetzen eines bestehenden Auftrags die Gültigkeit
   des neuen. Eine abgebrochene Vorschau darf keinen Auftrag löschen.
   Für Wege per Rechtsklick und den Einzug in ein Haus berücksichtigt
   `FixedSites` alle Felder eigener fester Bauten und das geschützte HQ
   in der Grabenherrschaft. Mobile Trupps können den Weg wieder freigeben.
   Beim Einzug zählt der kürzeste erreichbare Weg der ausgewählten Trupps.
2. Ergänze `OrderKind` und `Battle.Order`. Für mehrstufige Aufträge lässt
   sich `Assignment` erweitern. Eine einfache Zielvorgabe kann allein durch
   `Piece.Target` gebunden sein. Prüfe `Piece.Directed`, wenn du neue
   Zustände einführst. Auch Einzug und gezielte Reparatur zählen.
3. Ein erfolgreicher direkter Befehl beendet die bisherige Reaktion
   (`Response`), Verteilung (`Automatic`) und selbst gewählte Aufgabe
   (`Duty`). Ein Warnsignal darf bestehen bleiben. Der öffentliche Aufruf
   `Battle.Command(..., null)` setzt Halt. Interne Übergänge verwenden
   `ApplyCommand`, wenn sie ein Ziel löschen, ohne Halt zu befehlen.
4. **Persönliche Befehle S und V gelten bis J oder bis zu einem gültigen Folgebefehl.**
   `Release` darf bei gemischten Gruppen keine Märsche oder Patrouillen
   abbrechen. Ein erreichtes Deckungs- oder Einnahmeziel ist von einem
   expliziten V zu unterscheiden. Dafür gibt es `SecuredPosition`.
   `Posting.AfterRetreat` erhält die Sonderregel für T auch bei einem
   Haltungswechsel und wenn später eine Kaserne als Warteort gewählt wird.
5. Verbinde Tastenkürzel, Schaltfläche, Vorschau, Zeigertext und Status
   der Auswahl. Die Liste `Orders` in [OrderBar.cs](../Game/OrderBar.cs)
   verknüpft Beschriftung, Kürzel und Hinweis. [ContextOrders.cs](../Game/ContextOrders.cs)
   ordnet die direkten Befehle und Menüeinträge je Auswahl den Bereichen
   **Allgemein**, **Spezialfähigkeiten** und **Zug** zu. Ordne M, U,
   D, F, V, Z und T nach `Battle.SelectedGroundPlatoon` ein. Die Zielbuchstaben
   gehören in das Menü des jeweiligen Einnahmebefehls.
   [OrderLayout.cs](../Game/OrderLayout.cs) berechnet die Flächen für
   Zeichnung, Mausklick und Hinweis aus demselben Auswahlstand und der
   Fenstergröße. Halte den unteren Rand bei 130 und die Seitenleiste bei
   176 logischen Pixeln. Prüfe Beschriftungen, Menüs und Mischgruppen
   mit [ControlsCheck.cs](../Game/ControlsCheck.cs) und
   [ExerciseCheck.cs](../Game/ExerciseCheck.cs) bei 1024 × 640 und im Vollbild.
   [CommandCursor.cs](../Game/CommandCursor.cs) und der Rechtsklick verwenden
   dieselbe Zielzelle und [PlanCommand](../Core/CommandTarget.cs). Die Vorschau
   sieht nur die eigene `BattleView` und verändert keine Aufträge.
   Prüfe Mischgruppen, den Abbruch und die erneute Zielprüfung beim Klick.
   [Session.cs](../Core/Session.cs) erweitert die Auswahl vor dem Umschalten
   um alle Geschütze der getroffenen Batterien. B und Z lösen ihren
   Einzelbefehl erst beim Loslassen ohne vorherige Ziffer aus.
   Aktualisiere [Tasten.txt](../Game/Tasten.txt) für die F1-Hilfe und
   erzeuge die Druckfassung mit `python3 docs/tasten.py` und ReportLab.
   Prüfe Mindestgröße, F1, F2, Neustart und einen ungültigen Gegenbefehl.

## Zieleingabe und Befehlsfolgen

[FieldOrders.cs](../Game/FieldOrders.cs) unterscheidet den kurzen Rechtsklick
vom gehaltenen Kreismenü. Beim Doppelklick auf ein Feld liefert Godot zuerst
einen vollständigen Einzelklick. Er kann die Auswahl leeren oder die Kamera
auf eine Zielraute richten. Bewahre die Empfänger für den zweiten Klick.
Ein Doppelklick auf einen eigenen Trupp wählt seinen Zug.

[OrderPlan.cs](../Core/OrderPlan.cs) hält Entwürfe und Folgeaufträge lokal
in der Sitzung. Nur das Einzelspiel unterstützt diese Planung. Prüfe bei
neuen Auftragsarten die Abschlussbedingung in `Busy` und die erneute
Zielprüfung. Für gemeinsame Wegpunkte zählen die verbliebenen Empfänger.
Ermittle die Züge über ihre Identität, da ihre Nummer neu vergeben werden
kann. Prüfe nach dem Wegfall des letzten Zugs auch bei einem persönlichen
Marsch oder einer Verlegung, ob das Ziel noch zum Auftrag passt. Beim
Warten auf frühere Befehle zählen für einen Zug nur Mitglieder, die
den nächsten Auftrag antreten können. Für die Ausführung ermittelt
`ExecuteStep` alle Mitglieder des Zugs unabhängig von der aktuellen Auswahl.
Ist kein Zugmitglied frei, prüft `Busy` mit `CanStartMission`, ob der
neue Auftrag einen Trupp aus seinem Einzelposten lösen darf.
Bei `GroundOrder` nimmt `Schedule` nur die Fußtrupps der Auswahl auf.
So verzögert ein laufender Feuerauftrag keinen Fußmarsch.
Beim Rückzug ausgewählter Einheiten zählen nur Fußtrupps und Flugzeuge. Für einen
Durchgang bindet die Planung den Pionier aus `Battle.PreviewPassage`.
Nur bei erfolgreicher Zuweisung verliert er seine früheren Folgeziele.

Führe `dotnet run --project Checks -- --befehlsfolgen`, `--pozieres` sowie
`--headless -- --walzentest` für die Klickfolge beider Seiten aus.
[CommandCheck.cs](../Game/CommandCheck.cs) prüft dabei gemischte Auswahlen,
Zughalt, Einzelhalt und die Kasernenvorschau in den Gefechten sowie die
feste Aufstellung am Pass. [RollingCheck.cs](../Game/RollingCheck.cs)
vergleicht in Serre die Vorschau mit den ausgeführten Befehlen.
`--bedienung --klein` testet Kreismenü und Planungsleiste einschließlich
Vollbildwechsel.

Mit der [fensterlosen Metal-Testvorlage](Abnahme.md#messung-wiederholen)
laufen auch die Abnahme und der Vergleich der Kontextleisten ohne
sichtbares Fenster. `testapp` bezeichnet die ausführbare Datei der Testkopie.
Die Bildgröße kommt in diesem Modus direkt von `--resolution`.
Die normale Godot-Vorlage liefert headless keine Metal-Bilder.

```sh
set -- --headless --rendering-method forward_plus --rendering-driver metal --windowed --resolution 1024x640
"$testapp" "$@" -- --abnahme
"$testapp" "$@" -- --benchmark --kontextleiste --alle-karten
"$testapp" "$@" -- --benchmark --kontextleiste --alle-karten --deutsch
```

## Gemeinsame Wege

`ReservePlaces` erfasst Ziele eigener Trupps, auch die beiden Enden
einer Patrouille. `HoldsPlace` kennzeichnet die Plätze, vor denen ein
ausdrücklicher Marsch auf einem Nachbarfeld warten soll. `Piece.WaitFor`
behält dabei das ursprüngliche Ziel. `Target` zeigt während des Anmarschs
auf den Warteplatz. Ein neuer Auftrag löst die Bindung in `ApplyCommand`.
Bei einem gemeinsamen Marsch rückt nach der Freigabe ein Trupp auf
das Zielfeld nach. `KeepWaitingPlaces` übernimmt für die anderen Trupps
die schon verteilten Plätze als Marschziele. Hauszugänge und Wendepunkte
von Patrouillen bleiben Einzelziele.

`Battle.Move` führt begonnene Durchgänge fort und sammelt die nächsten
Schritte der übrigen Einheiten.
`MoveColumn` entscheidet bei Konkurrenz nach Befehlsvorrang, Wartebeginn
und ID. Die Wegsuche darf einen vorübergehend belegten Durchgang einplanen.
Vor jedem Schritt gelten die tatsächliche Belegung, die Eckregel und die
reguläre Schrittzeit. Tauschen und Platzmachen sind nur zwischen eigenen
Trupps möglich. Verborgen gebliebene Gegner und deren Pläne bleiben aus
der Vorschau und der Auftragsvergabe ausgeschlossen.

`StartPassage` prüft für eigene Fußtrupps den Weg über besetzte Felder
bis zum ersten freien Feld. `TroopPassage` reserviert diesen Ausgang, die
Zwischenfelder und die benötigten diagonalen Ecken auch gegenüber Bau
und Ausbildung. Mehrere Trupps dürfen dasselbe Feld passieren, wenn jeder
einen eigenen Ausgang hat. `ContinuePassages` geht pro fälligem Schritt
ein Feld weiter, auch nach Halt oder Befehlswechsel. Der Verteidiger
bleibt stehen. Prüfe mit `--marsch` auch Gegenverkehr und geschützte Ziele.

`Stalled` prüft anhand von `queue`, ob eine Einheit seit mindestens zwei
Sekunden vor demselben Feld wartet. Kann ein freier Trupp am Ende eines
besetzten Durchgangs Platz machen, sucht der ankommende Trupp einen Weg
um die Wache herum.
Im Graben darf der freie Trupp am Ausgang selbst einen sicheren
Nachbarschritt machen. Bei Gegenverkehr prüft `Opposite` den gesamten
gemeinsamen Grabenweg in beiden Richtungen. Nur wenn beide Trupps
jetzt aufbrechen dürfen und der Abschnitt frei von Reservierungen ist,
sichern sie sich gegenseitig ihre Startfelder als Ausgänge.
Warten nach einem aufgehobenen Halt beide auf das Feld des jeweils
anderen, aktiviert `UpdateWaitingPlaces` beide Marschziele zusammen.

Geschütze können um einen Stau herumfahren. Bei direktem Gegenverkehr
lässt `GiveWay` eines der beiden auf ein freies Feld ausweichen. Die
reguläre Fahrzeit und die Geländeregeln gelten auch für diesen Schritt.

Bei `FormationRoute` darf ein Verwundeter den Platz seines mitlaufenden
Sanitäters passieren. Sonst können beide einander bei jedem Schritt
ausweichen. Sobald der Zug seine **Position** erreicht hat,
gewichtet die Wegsuche für Nachzügler den Abstand zu Kameraden
geringer. Die Prüfung auf bekannte Gefahren und die Abstände am Ziel
bleiben erhalten. Die Posten müssen innerhalb des Zugradius erreichbar
sein. Ein Umweg nach außen würde erneut das Sammeln auslösen.
Bei einer wartenden Kolonne prüft `ArrangeFormations`, ob die Trupps
ihre Posten von der Grabensohle aus erreichen können. Für die Zugspitze
verwendet `FormationRoute` am Graben und an besetzten Leitern die
Wegkosten des Geländes. So kehrt die Spitze beim Aufschließen der
Begleiter nicht zur Leiter zurück.

Bei der Suche nach dem nächsten von mehreren Posten verwendet
[`Board.Search`](../Core/Board.cs) Dijkstra. Bei festen Kosten von 20 für
gerade und 28 für diagonale Schritte genügt pro Schrittart eine Warteschlange.
Bei gleichen Gesamtkosten kam der diagonale Schritt vom günstigeren
Vorgänger und damit zuerst in die Warteschlange. Diese Reihenfolge
entscheidet auch über gleich weit entfernte Feuerstellungen.
Bei variablen Geländekosten ohne Zusatzstrafe fasst die Suche gleiche
Prioritäten unter 4096 zusammen. Bei A* gehört die geschätzte Reststrecke
zur Priorität. Innerhalb einer Gruppe entscheiden Linienabstand und
Einfügereihenfolge. Höhere Werte bleiben in der allgemeinen Warteschlange.
`--zielwahl` vergleicht die vollständigen Wege auch über diese Grenze hinweg.
Der [Trainingsvergleich](KI-Training.md#durchsatz-auf-dem-m2-pro)
prüft auch vollständige Partien.

In Verdun können Stab und Zugführung einen Anmarsch wiederverwenden.
[`PlanningRoutes`](../Core/Strategy.cs) vergleicht Seite, Brett, feste
Hindernisse und Breschen. Startfeld, Ziel, Reichweite und Hausausgang
gehören zum einzelnen Weg. Ein Umweg unter Feindkontakt bleibt eine
eigene Suche. Ist schon das Ziel bedroht, gibt es keinen durchgehend
sicheren Weg dorthin. Die Bewegung prüft weiterhin den nächsten Schritt.

`TrenchRoute` nutzt die sichtbaren Kontakte der eigenen Seite. Steht ein
Gegner direkt im Weg, reicht der Marschweg zunächst nur bis vor dessen
Feld. In Waffenreichweite darf ein freier Umweg bis zu zwei Schritte
länger sein. Das reicht für den Ausstieg und den Wiedereinstieg.
Die nächste Wegsuche berücksichtigt erneut die tatsächliche Belegung.
Bei einer angeordneten Umgehung bleibt der sichere Korridor verbindlich.
`PlanContact` lässt einen reinen Umweg bei Sichtverlust bis zu drei
Sekunden weiterlaufen. Für eine Sicherung bleibt es bei einer Sekunde.
Die Fälle stehen in [Traffic.cs](../Checks/Traffic.cs) und
[TrenchTraffic.cs](../Checks/TrenchTraffic.cs).

`FightOnMarch` prüft Sicht und Waffenreichweite vor dem Schritt zu
`Target` oder `Station`. Vor der Wegsuche steht für alle Trupps in
`FightingOnMarch` fest, wer zum Kampf anhält. Nachfolgende Trupps können
um sie herumgehen. Beim Grabenangriff warten sie am zugeteilten Zugang.
`PassingContact` begrenzt den gewöhnlichen Halt auf eine Salve. Der
Zustand bleibt beim Zielwechsel unter Feuer erhalten und endet bei
freiem Weg ohne Kontakt. `CoveredStep` in [MarchCover.cs](../Core/MarchCover.cs)
prüft einen Schritt mit Anschluss an die ersten beiden Wegfelder.
`--marschkontakt` schreibt die [120 Einzelversuche](../Checks/ContactCourse.cs)
als CSV. Zeiten zählen Spielschritte, null bedeutet kein Ereignis.
Das Gefecht läuft über `ResolveCombat`. Auftrag und Schusstakt bleiben
erhalten. Prüfe Rückzug, Artillerie und den Übergang zum Nahkampf mit
`--marsch` und dem Standardlauf.

## Grabenangriff

`AssaultSelection` trennt je Zug den vollständigen
Zug von Einzelaufträgen. Rechtsklick oder Doppelklick übergibt das Grabenfeld.
Nach ausdrücklicher Zielwahl übernimmt der Linksklick diese Aufgabe. Ohne
Ziel wählt `G` die nächste erreichbare Linie. `Umschalt + G` übergibt
alle Zugführer. Die Feueraufträge der Artillerie bleiben getrennt.

Einzelne Sturmtrupps erhalten einen `TrenchOrder`. Bei `Mission.Assault`
weist der Zug den freien Mitgliedern über `Station` die Einstiege,
Suchziele und Feuerstellungen zu. Beide Wege nutzen `AssaultPlace`,
`MatchTrenchPositions` und `AssaultPath`. Gegen ein sichtbares MG
setzt der Zug eine Sicherung über `MarchContact` ein. Damit greifen
die Zielpriorität aus `ResolveCombat` und die Ausnahme für den Hauptteil
aus `PassContact`.

`TrenchSweep` speichert am Zugauftrag die verbundene Linie und die noch
zu prüfenden Felder. Für die Suche zählen eigene Beobachter im Graben
und die sichtbaren Kontakte der Seite. Ein neuer Verteidiger öffnet
sein Feld wieder. Nach Verlusten setzt der übrige Zug die Suche fort. Der Rückzug
ersetzt sie und beendet auch den Einsatz am MG. Der Gesamtrückzug
löscht den Suchauftrag auch ohne Zug.

## Hinterhalt

`Battle.AmbushSites` ermittelt aus der eigenen `BattleView` für Vorschau
und Befehl denselben Trupp je Ziel. `Board.CostsTo` sammelt die Wegkosten
in einer Suche je Trupp. Ein Haus ist nur als Ziel oder Ausgangspunkt
begehbar. Bei gleichen Kosten gewinnt die kleinere Trupp-ID.

Während des Anmarschs bleibt `Target` gesetzt. Am Ziel beginnt der
Spielkern nach der Bewegung mit der Sichtprüfung. Zwölf unbeobachtete
Schritte schalten `Piece.Concealed` ein. Die Tarnung filtert Kontakte
und direkte Zielwahl. Die tatsächliche Belegung zählt weiterhin für
Kollisionen und Flächenschaden. Für die Auslösung verwenden Anzeige und
Simulation `AmbushFields`. Der einmalige Angriff hat einen eigenen
Zufallsstrom und geht in die gemeinsame Schadensliste ein.
`AfterAmbush` ist ein Haltebefehl mit Zeitstempel für die kurze Meldung.

Nur `BattlePlanner.Play` ruft `PlanAmbush` auf. Die Auswahl liest die
eigene `BattleView` und berücksichtigt die im selben Durchlauf bereits
vergebenen Aufgaben. Ein Trupp auf einem Zielfeld oder auf dem Weg zu
einer noch zu erobernden Zone bleibt bei seiner Aufgabe. Dasselbe gilt
für Zugmitglieder und Aufträge an beiden Hauptquartieren.

Für jede gesicherte Zone schätzt `AmbushPlan.Choose` den Zugang aus den
letzten sechs Wegfeldern eines nahen sichtbaren Kontakts zur Zonenmitte.
Fehlt ein solcher Kontakt, dient das bekannte gegnerische HQ als Start.
Jedes benachbarte Zonenfeld zählt sechs, jedes Wegfeld vier gerade
Schritte. Davon gehen die tatsächlichen Wegkosten des Trupps ab.
`Battle.AmbushCosts` teilt die Regeln für Belegung und Reservierungen
mit der Spielervorschau. Das Wegbudget entspricht auf Leicht, Normal
und Schwer vier, sechs und acht geraden Schritten.

Die KI erteilt den normalen Befehl `OrderKind.Ambush`. Sie merkt sich pro
Partie und Seite höchstens einen Plan. Ab Auftragserteilung hat der Trupp
zwölf Spielsekunden für Weg und Tarnung, insgesamt höchstens 32 Sekunden.
Ein neuer Versuch ist frühestens 48 Sekunden nach dem letzten Befehl
möglich. Die Grenzen gelten nur für die KI. Die [Planungsprüfung](../Checks/AmbushPlanner.cs)
deckt auch blockierte Ziele, Beobachtung, den Vorrang anderer Aufgaben
und Eröffnungen mit den regulären Starttrupps ab.

## Produktion und Bewegung

Die [Seitenleiste](../Game/CommandPanel.cs) zeigt je eine Zeile
pro Zug und Batterie, das eigene HQ sowie Kasernen und Waffenfabriken. `VisibleRail`
endet bei kurzen Listen unter der letzten Zeile. Verwende dieses Rechteck
für den Rahmen, die Trefferprüfung und den Platz für Zugschilder. Die
Kamera zentriert weiterhin auf `FieldArea`. Unter der Liste nimmt die
Karte bis zum linken Fensterrand Befehle an. Fehlt eine
Kaserne oder Waffenfabrik, öffnet ein Klick die Bauvorschau. Bei HQ und
fertigen Produktionsgebäuden öffnet das Überfahren der gesamten Zeile
das Menü. `PreviewProduction` verwendet dieselben Zeilen wie die
Klickauswahl. Der Übergang ins Menü bleibt offen und das Überfahren
erhält die bisherige Auswahl. Führt der Mausweg diagonal auf das offene
Menü zu, wartet die Vorschau beim Kreuzen einer anderen Zeile bis zu
120 Millisekunden. So bleiben auch die äußeren Angebote erreichbar.

[ScrollEdge](../Game/CameraMotion.cs) misst links, oben und unten die
äußersten vier logischen Pixel des Fensters. Der Knopf der eingeklappten
Leiste bleibt davon ausgenommen. Rechts gilt weiterhin der allmähliche
Geschwindigkeitsanstieg.

Im macOS-Vollbild kann oberhalb des Fensters ein Streifen bis zum
Bildschirmrand frei bleiben. Nach `MouseExited` liest die Kamera dort
die Bildschirmposition des Zeigers, solange das Spiel den Fokus hat und
keine Maustaste gedrückt ist. `TopEdgePoint` rechnet die Position für den
Schwenk auf die obere Kante der Spielansicht um. Die Trefferflächen der
Bedienung bleiben unverändert. Die [Kameraprüfung](../Game/PositionOrderCheck.cs)
deckt auch versetzte Bildschirme und die Rückkehr zur Kopfleiste ab.

Die Anzeige für die laufende Einheit verwendet in beiden Leisten `Progress` aus
[TrainingPanel.cs](../Game/TrainingPanel.cs). `Batch.Stats` liefert Name
und Dauer des Auftrags, `ReadyAt - view.Tick` die Restzeit. `--abnahme` prüft den Wechsel
zwischen Gebäuden und zählt die Neuzeichnungen bei laufender Produktion.
Mit `--benchmark --front --vergleich --hudtest` lässt sich die Zeichenlast
im Gefecht messen.

Für die kleinen Truppsymbole zeichnet [Emblems.cs](../Game/Emblems.cs)
jede mobile Einheit und den Ballon einmal pro Partie in beiden Farben
in eine gemeinsame Textur. Bei Bewegung ändern sich die Position und der
Lebensbalken. Neue Symbole brauchen eine freie Pixelreihe an jedem Rand
für die Filterung. Der Benchmark liest die Textur vor der Zeitmessung aus
und prüft die Ränder und beide Farben mit `CheckBadges`.

Das [Baumenü](../Game/BuildMenu.cs) öffnet sich neben der Gebäudezeile.
`BuildMenuLayout` liefert die Flächen für Darstellung und Eingabe.
`OnMap` spart auch den schmalen Übergang zwischen Zeile und Menü aus.
Für die Platzierung verschwindet das Menü. Ein Doppelklick auf die
Baukarte darf keinen Bau unter der verschwundenen Karte auslösen.
Der Schließknopf lässt die Auswahl und die Warteschlange bestehen.
Die Baukarten kommen aus `Roster.Construction`. Die Gebäudeauswahl
begrenzt Karten und Kurztasten. Der Spielkern prüft
Gebäudetyp, Besitz und Fertigstellung zusätzlich. Die direkte Bestellung
beim Zug nutzt weiterhin die Kasernen. Für jedes Geschütz prüft
`DeployGun` die freien Felder vor dem Tor. Die Fahrwege schließen
`Scenario.RoughGround` auch an diagonalen Ecken aus. Ein Rechtsklick in
`Session.Command` verlegt die Geschütze. Marschieren Fußtrupps mit,
reserviert `Relocate` das gemeinsame Ziel für sie. Weitere Zugspitzen
halten die mit `GunPost` ermittelten Geschützstellungen frei.
Nur ein `FireOrder` kann im Stand einen Schuss auslösen.
`InTransit` sperrt auch den Bauradius bis zum Ende
des letzten Schritts. Das gilt bereits während der animierten Ausfahrt.

`Flight.Field` bleibt vom Bau bis zum Verlust derselbe Platz. Kontakte
enthalten diese Zuordnung nicht. `BattleView.Aircraft` erfasst bei der
eigenen Seite auch Maschinen im Bau und im Flug. `ConstructionPath`
liefert für die Vorschau und den Auftrag dieselben kantenzusammenhängenden
Felder. Vor jedem Baubeginn prüft `StartSection` die Belegung, das Gebiet
und den Nachschub erneut. Jede Seite sieht nur ihre eigene Warteschlange.

## Artilleriebatterien

[Batteries.cs](../Core/Batteries.cs) vergibt Nummern je Seite. Eine Nummer
bleibt belegt, solange ein Geschütz oder eine Bestellung dafür existiert.
Bei der Aufstellung bündelt `OrganizeGuns` vorhandene Geschütze nach Seite
und Typ. Die Waffenfabrik reserviert je Batterie einen eigenen `Batch` und
rechnet bei Baubeginn jedes Geschütz einzeln ab. `Battery.Missing` zieht
auch offene Lieferungen ab. [BatteryPanel.cs](../Game/BatteryPanel.cs)
zeigt die Verbände und ruft vor dem Zusammenführen dieselbe Prüfung wie
der Spielkern auf. Erst nach vollständiger Wegeprüfung wechseln alle
übernommenen Geschütze die Nummer. Beim Eintreffen dürfen sie sich einem
laufenden Feuerauftrag anschließen. Ein Feuerstoß bleibt auf die beim
Erteilen bestimmten Teilnehmer begrenzt.

`dotnet run -c Release --project Checks -- --batterien` prüft Auswahl,
Teilreichweite, Ersatz, Ablehnungen, Folgebefehle und die Übertragung im Duell.
Der Godot-Lauf `--walzentest` prüft auch die Tastenkürzel und die
Bestätigung über die Befehlsleiste.

## Feueraufträge

Bei **Angreifen** für Geschütze prüft `HasArtilleryTarget` mit denselben
Kontakten und Regeln wie `AttackNearest`, ob ein Ziel erreichbar ist.
Fehlt es, öffnet die Leiste die Feldwahl für Trommelfeuer. Erst der gültige
Klick erteilt den Auftrag. Das gilt auch für **Angriff · Artillerie**
in einer gemischten Auswahl. Der gemeinsame Angriff bleibt unverändert.
`Session.Command` setzt **Alt + Rechtsklick** bei markierten Geschützen
über `PlanCommand` in einen Feldauftrag für diese Geschütze um. Wie bei
**Umschalt + F** benötigt das Feld keinen Sichtkontakt. Der Auftrag
geht im Duell als `OrderKind.Barrage` an die Gegenseite.
`--freie-uebung` und `--sommetest --karpaten` prüfen am Pass den Abschuss
über die Leiste, die Minikarte mit F, den Abbruch und den Transport.

`Battle.AssignFire` übernimmt nur die Stellungen, für die nach der Prüfung
mit `CanBombard` mindestens ein Zielfeld bleibt. Bei der Zielwahl
entfallen Häuser mit eigener Besatzung. Die Zielvorschau und der
Spielkern verwenden dieselbe Rasterlinie einschließlich der Endpunkte.
`FireOrder.Mode` unterscheidet Trommelfeuer auf ein Feld (`Barrage`)
oder einen Grabenabschnitt (`Assault`), Sperrfeuer (`FireLine`) und den
Feuerstoß (`Salvo`). Übernimmt eine Batterie den Auftrag, verlieren auch
die Geschütze außer Reichweite ihren alten Auftrag. Bei einem Feuerstoß
endet der Auftrag pro Geschütz nach dem Abschuss. Alle Feuerbefehle
teilen sich den Stoppbefehl. Die zufällige Feldwahl beim
Sperrfeuer hat einen eigenen, aus dem Startwert abgeleiteten Zufallsstrom.

Eigene, gegnerische und zufällige Granaten durchlaufen beim Einschlag
denselben Pfad in [Combat.cs](../Core/Combat.cs). Für Fußtrupps bestimmt
[ArtilleryEffect](../Core/ArtilleryEffect.cs) den Schaden und die Dauer der
Niederhaltung. Nutze für Gefahrenprüfungen `Shell.Threatens` und für die
klassenabhängige Fläche bei Bauten und Deckung `Explosion.Contains`.
Die Zielwahl der Zufallsbatterie bleibt unabhängig vom Truppstandort.
[ExplosionChecks](../Checks/Explosions.cs) prüft beide Seiten, alle drei
Geschützklassen und die Zufallsbatterie. Mit `--artillerievergleich` laufen
[800 vollständige KI-Gefechte](../Checks/ArtilleryComparison.cs) als CSV.

`Scheduled` setzt den Beginn des Auftrags. Erst ein tatsächlicher Schuss
ändert `FireAt`. Bei einem Zielwechsel mit denselben Teilnehmern bleiben
die Termine erhalten. Bei Verlust oder Teilstopp berechnet der Kern die
Abstände vor dem nächsten Kampfschritt neu. Die kürzeren Perioden von
5 und 10 Schritten teilen die längeren ohne Rest. Prüfe diese Annahme,
wenn sich die Werte ändern. Die kleinste Zeitstufe ist eine Viertelsekunde.
Bei mehr Schüssen als Zeitschritten sind Gleichstände unvermeidbar.

`FireReadyGuns` berücksichtigt zuerst den frühesten fälligen Schuss,
dann den am längsten zurückliegenden Abschuss und die ID. Erst wenn
`SpendAmmunition` den Klassenpreis aus `Stats.AmmunitionCost` abbuchen
kann, wählt `Barrage` das Feld und löst den Schuss aus. So bleiben bei
Mangel auch der Zielindex und die Zufallsfolge erhalten.

Nach Kampf und Besitzwechsel liefert `DeliverAmmunition` alle 120 Schritte
an beide Seiten. Überfällige Gruppen werden ab dem nächsten Schritt
wieder gestaffelt. `BattleView` zeigt nur den eigenen Vorrat.
`ReserveSeconds` schätzt die Reichdauer aus der Auswahl und den laufenden
Aufträgen bei voller Feuergeschwindigkeit ohne weitere Lieferungen.
`UnlimitedSupply` gilt in der freien Übung auch für Artilleriemunition.
Die [Spielwerte](Spielhandbuch.md#artilleriemunition) gelten ebenso für die KI.

`BattleView.Shots` liefert die sichtbaren Positionen zwischen zwei
Spielschritten. Die Zeit bis zum Einschlag und dessen Ort stammen aus
dem laufenden Spiel. Das Fluglicht aus `Effects.glb` bewegt sich auf
einem für die Draufsicht gezeichneten Bogen. Prüfe den vollständigen
Flug mit `--benchmark --explosion --aufnahme="$ausgabe/bilder"`.
Setze `ausgabe` für den macOS-Export auf einen Ordner im App-Container,
etwa `$HOME/Library/Containers/org.redoubt.game/Data/Pruefungen`.

### Feuerwalze bei Railway Hollow

Die dritte Serre-Variante der freien Übung startet mit
`Battle.RailwayHollow` auf `Somme.SerreSections`. Sie nutzt die normale
Wirtschaft mit Seitenwechsel, ohne Wertung oder Computergegner.
`Practice.Variants` zählt weiterhin die Geländevarianten für das Duell.
Bei einem zusätzlichen Aufbau auch Hauptmenü, Detailansicht und
`FreePracticeLayouts` im Exporttest prüfen.

`StartRolling` prüft beide Geschütze, alle vier Linien, Starttakt und
Vorrat. `AssignFire` vergibt die Gruppe. `ScheduleLine` legt die beiden
Schüsse auf den Beginn und die halbe Ladezeit. Erst nach dem zweiten
Schuss bereitet `AfterSalvo` die nächste Linie vor. Fällt ein Geschütz
aus oder wechselt es den Auftrag, endet der Plan vor der nächsten
Kampfauflösung. Ein verpasster Schuss wird bei Munitionsmangel nicht
nachgeholt. Der Widerruf entfernt nur Aufträge der ursprünglichen Gruppe.

`UpdatePressure` wertet die gemeinsame Salve vor dem Entfernen gefallener
Trupps aus. Es liest Beschuss, Einschläge, Schäden, nahe Verluste und
Deckung. Der Wert beeinflusst ausschließlich den Schussabstand. Kein
Weg, Befehl, Zufallsstrom oder Kontakt wird dort geändert. Das Wörterbuch
existiert nur im Versuch. Prüfe Zeitfolge, Faktoren, Erholung, Sicht und
Eingriffe mit [den Serre-Versuchen](Abnahme.md#serre-versuche-ohne-fenster-wiederholen).

### Freie Regeln und Karten mit festen Regeln

`MatchOptions` gilt für eine Partie. Das gemeinsame [Regelmenü](../Game/PozieresMenu.cs)
legt die Auswahl für Somme, Verdun und Uschok fest. In Nimy ist es ausgeblendet.
Dort akzeptieren `Battle.Configure` und `DuelSettings` nur die Standardwerte.
[MapMenu](../Game/MenuNavigation.cs)
platziert den Eintrag je nach Hintergrund in der Liste oder in der Fußzeile.
Der Menüwert bleibt beim Kartenwechsel erhalten. Nur die reguläre freie
Übung bietet zusätzlich den Probeschuss an. `Battle.Configure` übernimmt
die Auswahl vor dem ersten Takt.
Beim Duell liefert sie das bestätigte [Angebot](Netzwerk.md). Eine
`Lesson` trägt die Auswahl für Neustarts, Vergleichsläufe und Bestzeiten.
Die Einstellungen der Standardpartie behalten ihren bisherigen Schlüssel.
Bei aktivem Zufallsbeschuss enthält der Bestzeitschlüssel zusätzlich den
Schussabstand. So bleiben Bestzeiten aus den alten Zeitfenstern getrennt.

`MatchOptions.FixedShellIntervalSeconds` liefert den festen Abstand für
Menü und Simulation. Bei Trommelfeuer ist der Wert `null`.
`OffMapBattery.Next` lost dann mit einem separaten Zufallsgenerator
für jeden Einschlag zwei bis vier Takte aus. `AdvanceConditions` stellt
alle Geschosse innerhalb der nächsten `Battle.WarningTicks` für die
Schutzreaktion bereit. Das können schon im ersten Takt mehrere sein.
Beim einmaligen Probeschuss bleibt die Batterie ausgeschaltet.

Lege für jedes neue Gelände die Standorte in [RuleSites](../Core/RuleSites.cs)
fest und ordne sie in `Scenario.Sites` dem Höhenprofil zu. Alle Ableitungen
derselben Karte verwenden identische Koordinaten. Die Besetzung eines
Feldes darf keine Rückschlüsse auf verdeckte Gegner erlauben. Die Häuser
und Sperren gehören zum Spielstand. Die gemeinsame Kartenvorlage bleibt
unangetastet. Auf Karten mit `Scenario.FixedRoster` ergänzt die Partie
fehlende Spezialisten erst nach dem Erfassen der ursprünglichen Aufstellung.
Die gemeinsamen Prüfungen durchlaufen `Practice.Maps` unabhängig davon,
welche Orte zusätzliche Kartenübungen anbieten.

- `dotnet run -c Release --project Checks -- --varianten` prüft die
  Erreichbarkeit, beide Seiten, Übungsziele, Zugbuch, Winterkolonne,
  MG-Ausrichtung, Durchgänge, alle vier Marschtaktiken und
  Trommelfeuer bei verdecktem Ziel. Der Lauf ist Teil von `./pruefen.sh`.
- `--variantentest --fensterstart --aufnahme=<Ordner>` prüft in Godot
  die Menüs und rendert die Grundkarten mit freien Regeln bei Zoom 2, 10
  und in der Übersicht. Für Nimy prüft der Lauf die festen Regeln in der
  Übung, im Gefecht und in der Einladung. Die [Detailprüfung für Pozières](Pozieres.md)
  enthält zusätzliche Zeitmessungen, Seitenwechsel und Schadenszustände.

### Startzüge

Rufe `FormStartingPlatoon` nach dem Festlegen der Missionsrollen für
jede spielbare Seite auf. In der freien Übung und im Duell sind das beide
Seiten. Einfache Gefechte und Kampagnen behalten die eigene Aufstellung
des Computergegners. Vorgegebene Züge bleiben erhalten. Träger, markierte
Erschöpfte und Missionsspezialisten bleiben frei. Einzelaufgaben im
Übungsheft bestimmen ihre Aufstellung selbst.

`CheckPlatoonControls` prüft die Tasten aus [Tasten.txt](../Game/Tasten.txt),
die Zugzeile und alle vier Marschtaktiken. Nutze `--gefechtstest`,
`--freie-uebung` einschließlich F3 und `--netzwerktest` für beide Rollen.
Prüfe bei einer geänderten Startaufstellung auch die
[Angebotsversion](Netzwerk.md) und die Prüfsummen in `--netzwerk`.

### Übungen an der Somme und am Uschok-Pass

[FieldExercises.All](../Core/FieldExercises.cs) ordnet den fünf Somme-Karten
und dem Uschok-Pass jeweils drei Zielgräben, einen Beobachtungsposten,
eine Verbindungsstellung und einen dauerhaften Schlüssel für das Zugbuch zu.
Die [freie Übung](../Core/Practice.cs) bietet zusätzlich Verdun an.
Die historischen Grundlagen für die sechs Schauplätze
stehen bei [der Somme](Somme-1916.md) und [dem Uschok-Pass](Karpatenwinter-1915.md).
Zusätzliche Gräben, die Geländefalte am Übungsposten und die Aufstellungen
sind Spielannahmen. Das gilt auch für die aus dem Somme-Bestand entliehenen
Geschütze und das MG in den Passübungen. Die drei Wintermissionen, die
historischen Truppenlisten und die Duellkennungen bleiben unverändert.

Der Wettkampf übernimmt die Regeln der Serre-Mission. `Training` trennt
ihn von der Sternvergabe im Feldzug. Für beide Varianten gilt Startwert
1916. Im freiwilligen Spielprotokoll steht A für den festen Plan und B
für den adaptiven Gegner. Vergleiche nur dieselbe Karte, Seite, Gegnerstärke
und Autonomie. Diese automatischen Läufe messen keine Spielerentscheidungen.

- `dotnet run -c Release --project Checks -- --kartenuebungen` prüft beide
  Seiten, beide Pläne, Feuerlinien, Wegzeiten, Sicht, Ausbau, Unterbrechung,
  Reparatur und beide Fortsetzungen im Zugbuch.
- `--kartenvergleich` spielt die drei Zugbefehle auf B für beide Seiten
  auf Normal durch. Mit `--kartenvergleich alle` kommen Leicht und Schwer dazu.
- `build/Redoubt.app/Contents/MacOS/Redoubt --headless -- --kartentest`
  prüft den Start über das Menü und die getrennten Berichte. Vergleiche die
  zwölf Zeilen mit Präfix `KARTEN-LAUF` mit dem Spielkern. Für Bilder
  zusätzlich `--bildtest` und `--aufnahme=…` mit der
  [fensterlosen Metal-Vorlage](Abnahme.md#serre-versuche-ohne-fenster-wiederholen) nutzen.

### Mulde und Verbindung zu B

**Üben → Serre** bietet zwei weitere Aufstellungen. Die Karten
`Somme.SerreHollow` und `Somme.SerreConnection` erben die drei
Zielabschnitte. Sie bleiben außerhalb des Duells und der Kampagne.
[DrillPanel.cs](../Game/DrillPanel.cs) zeigt Plan, Strecke und Zeiten
aus der Sicht der gewählten Seite.

- [Hollow.cs](../Core/Hollow.cs) verwendet dieselbe Oberfläche für Netz,
  Wege und Sicht. `Board` bewertet die Schritte schon beim Aufbau aus
  `Scenario.TravelTicks`. Ab 0,05 Anstieg kommen zwei Viertelsekunden
  hinzu, ab 0,12 drei. Ab 0,05 Gefälle kostet der Abstieg eine zusätzliche
  Viertelsekunde. Das Verlassen eines Grabens kostet weiterhin fünf
  Schritte der Spieluhr zuzüglich Hangzuschlag. Keine Winterwerte setzen.
- `HollowSight` prüft Zwischenfelder entlang der längeren Achse und
  lässt eine Tangente frei. Die Höhen sind auf Hundertstel gerundet.
  Bei einem Hauseinsturz behält ein älterer Blick auf das Feld sein
  bisheriges `Board`. Bodensicht, Zielwahl und Sichtmaske verwenden
  dieselbe Prüfung. Ballon und fliegender Doppeldecker überblicken das
  Bodenprofil. Artillerie darf gemeldete Koordinaten beschießen.
- `HollowRoute.Preview` nutzt `PreviewWalk` und `ArrivalTicks`. Der
  Zwischenhalt gehört zum Marschauftrag und verschwindet mit ihm.
  Für die Übungs-KI zählen allein Wegzeit und Sicht vom öffentlichen
  Bezugspunkt. Die normale Zugplanung bleibt unberührt.
- [Connection.cs](../Core/Connection.cs) hält die Lücken im selben
  Zustand wie eingestürzte Gräben. Dadurch ändern sich Deckung, Ausstieg
  und Darstellung gemeinsam. Ein `TrenchWork` gehört genau einem Pionier.
  Der Spielkern prüft vor der Abbuchung die aktuelle Baustelle erneut.
  Ein neuer Auftrag ersetzt die Arbeit dauerhaft.
- `SupplyLine` gilt pro Seite. Eine fällige Lieferung wartet bis zur
  Freigabe oder Ankunft über die Umleitung. `DeliverAmmunition` berechnet
  die Menge beim Eingang und ordnet wartende Feueraufträge der versorgten
  Seite neu. Berichte mit Truppenzahl bleiben bis zum Empfang im Spielkern.
  Die direkte Befehlsverarbeitung läuft unabhängig von der Meldezeit.

[Vergleichsläufe und Aufrufe](Abnahme.md#wege-durch-railway-hollow)
prüfen beide Startseiten. Die [Quellen und zeitlichen Grenzen](Somme-1916.md#verbindungsgräben-munition-und-nachrichten)
gehören zur Beurteilung einer weiteren Karte.

## Baugebiet und Granattrichter

`BattleView.InTerritory` prüft gehaltene Zonen, intakte eigene Grabenfelder
und die Radien fertiger Bauten. `TrenchLine` ordnet jedem möglichen Bauplatz
die nahen Grabenfelder zu. Erst die jeweilige Ansicht kennt die Einstürze.
`Piece.BuildRadius` gilt ab dem nächsten Feld der Grundfläche. Der Ballon
erweitert nur die Sicht. Die Radien für Rückzug und Übungsstart bleiben
vom Bauradius des HQ unabhängig.

`BattleView.ShellCraters` enthält die zusätzlichen Trichter einer Partie.
Prüfe Deckung über `view.Crater`, Bewegung über `view.TravelTicks` und
Höhen über `view.Ground`. Die unveränderte Karte enthält nur das ursprüngliche
Gelände. Die Treffer einer Salve verwenden den Schutz vor dem Einschlag.
`Landscape.UpdateCraters` verwendet dieselben Blender-Formen und Randmodelle
wie die ursprünglichen Trichter und aktualisiert die betroffenen Bodenflächen.
`--benchmark --landschaft` prüft die Höhen nach Einschlag und Neustart.

## Züge und Sanitätsdienst

- [Platoons.cs](../Core/Platoons.cs) trennt die fortlaufende `Identity`
  von der wiederverwendbaren Zugnummer. Nur `Identity` verbindet Folgebefehle
  mit ihrer Formation. `Leader` verweist auf einen realen Bezugstrupp.
  `WithAnchor` bevorzugt den Hauptteil und wechselt bei Ausfall oder
  persönlicher Bindung. Der Bezugstrupp erhält keine zusätzlichen Spielwerte.
- [PlatoonPlans.cs](../Core/PlatoonPlans.cs) prüft Vorlagen mit einem bis
  zwölf Trupps. `PlanPlatoon` reserviert einen der zehn Plätze.
  `Batch.Preparation` dauert acht Sekunden und kostet 100 Nachschub.
  Nach der Vorbereitung ersetzt `StartPlatoon` den Plan durch seine
  Truppaufträge. Erreichbare freie Infanterie kann sofort beitreten.
  Bis zum ersten Mitglied zählt `Forming` den reservierten Platz mit,
  die Formation bleibt aus der sichtbaren Liste ausgeblendet.
- [Training.cs](../Core/Training.cs) lässt jede Kaserne unabhängig
  arbeiten. Freie Pioniere und Sanitäter folgen der laufenden Einheit,
  dann der angefangene Zug, Ersatz und neue Züge. `TrainForPlatoon`
  bestellt einzelne Trupps. `Reinforce` bestellt nur noch offene Stellen.
  `Missing` berücksichtigt ausgebildete und vorgemerkte Mitglieder.
  `Batch.NewSlots` zählt den Teil am Ende der Bestellung, der das Soll
  erhöht. Zuerst wird Ersatz ausgeliefert. Ein Storno beginnt am Ende.
  Beim Verlust der Kaserne entfallen nur die noch offenen neuen Plätze.
- [Consolidation.cs](../Core/Consolidation.cs) prüft alle eigenen Züge
  bei `PlayerAction.Consolidate`. Die kleinste zulässige Quelle wechselt
  geschlossen zum größten passenden Ziel. Bei Gleichstand bleibt die
  niedrigere Nummer bestehen. Die abgebende `Identity` entfällt auch in
  gemeinsamen Folgebefehlen. Der Zielzug behält seine eigenen Befehle.
  `WithRecruits` füllt passende Lücken. Nur wenn das Soll sonst über zwölf
  läge, werden unreservierte Lücken anderer Trupptypen umgewidmet.
  `CanJoin` beachtet die eigene Sicht einschließlich angekündigter
  Einschläge. `Assemble` prüft den sicheren Wiederanschluss erneut.
  Die Gegnerplanung prüft alle acht Spielsekunden die Zusammenlegung,
  wenn ein Zug mit höchstens sechs Trupps offene Sollstellen hat.
  `--zuege` prüft Auswahl, Bindungen, Reservierungen und Kosten beider
  Seiten. `--abnahme` prüft die Aktion in der Zugliste.
- `ArrangeDefence` plant innerhalb des festen Kreises um `Order.Goal`.
  Es gelten die bekannten Hindernisse aus der eigenen `BattleView`.
  `DefenceHouse` kennzeichnet bei Zugmitgliedern einen vorübergehenden
  Aufenthalt zur Gebietsverteidigung, nach D oder einer Schutzreaktion.
  Gezieltes Besetzen und Hinterhalt binden das Mitglied weiter.
  Die Routenvorschau nutzt dieselbe Türregel wie der Bewegungsschritt.
  Reserviere erreichbare Deckung vor der Vergabe freier Plätze. Für
  Standortwahl, Bewegung und Vorschau gilt derselbe Kreis. Ein Umweg
  außerhalb würde den Wiederanschluss auslösen und den Platz freigeben.
  Bei kreuzenden Wegen berücksichtigt jeder Trupp die bereits ausgeführten
  Schritte der eigenen Seite. Ohne freie Deckung bleiben ausreichend
  getrennte Trupps an Ort und Stelle, sofern die Zone gesichert ist.
- `ProtectedFrom` prüft die Deckung pro direktem Angriff vor `Hit`. Der
  eigene Zufallsstrom lässt Flächeneffekte und Sanitätskontakte unabhängig.
  Auf der Karte zählt der Abstand zwischen den Zellmitten. Zwei Felder
  im Graben reichen für den zusätzlichen Schutz noch nicht aus.
- Nur die manuelle Bajonettwahl wird am Trupp gespeichert. Die Automatik
  ergibt sich aus Grabenfeld, Sturmauftrag oder aktivierter Tarnung. Verwende
  im HUD `BattleView.BayonetActive`. Für Schüsse gibt es einen getrennten
  Zufallsstrom. Nahkampfverluste gehen vor der Granatenprüfung in dieselbe
  Schadensliste wie alle anderen Verluste des Schritts.
- `Platoon.Progress` unterscheidet den Teilstau von einer Blockade. Nur
  mitmarschierende Trupps zählen dafür. Karte und Seitenleiste lesen
  dasselbe Ergebnis aus `MissionProgress`, einschließlich Pause,
  Feuergefecht und Ankunftsschätzung. Die Detailzeile zählt zusätzlich
  wartende Trupps mit eigenem Auftrag. `--zuege` prüft beide Seiten
  bei 40 Startwerten im Infanteriemassenangriff.
- `SelectedPlatoon` erkennt genau den ganzen Zug, auch mit einem letzten Mitglied.
  Für M, U, D, F, V, Z und T verwenden Befehlsleiste, Spielkern und Übungsauswertung
  `PlatoonOrder.MissionFor` und `SelectedGroundPlatoon`. Bei T erhalten auch
  ausgewählte Flugzeuge ihren Rückflug. Der Rechtsklick bleibt kontextabhängig
  und wird in `PlanCommand` aufgelöst. Auf freiem Gelände bleiben
  unbeteiligte feste Stellungen bei der Zugauswahl außen vor.
  `TargetAction.Position` läuft wie **M** über `Battle.Order`.
- Bei `Mission.Cover` reserviert `ArrangeCover` einzelne Plätze über
  `Piece.Station`. Der Zug hält diese Plätze ohne erneutes Sammeln beim
  Zug. Nur ein einzelnes D endet über `UpdatePositionOrder`. Prüfe
  in `--zuege` die zwölf Trupps vor dem deutschen HQ auf Serre und mit
  `--headless -- --walzentest` die Schaltfläche und das Tastenkürzel.
- [PlatoonCommands.cs](../Core/PlatoonCommands.cs) trennt `PlatoonAttack`
  und `PlatoonPause` von persönlichen Befehlen. Beim Zugangriff genügt
  zum Nachrücken die Sicht eines Zugmitglieds. F bevorzugt nach
  Flammenwerfern in Reichweite die Kontakte des eigenen Zugs. Ein
  Rechtsklick gibt das Ziel vor. Nach dem letzten Kontakt folgt `Mission.Hold`.
  V hält jeden freien Trupp am Ort. S pausiert den Zugauftrag oder
  das Sammeln vor dem ersten Auftrag. J prüft beim Fortsetzen des
  Angriffs die Sicht erneut. Ein abgelehnter
  Folgebefehl muss auch die Pause oder die Verfolgung erhalten.
  Die [Zugtests](../Checks/PlatoonCommands.cs) laufen mit `--zuege`.
- Beim Angriff folgen freie Sanitäter auf allen Stufen der kämpfenden
  Spitze. [Medics.cs](../Core/Medics.cs) bestimmt sie über die Entfernung
  jedes Angreifers zu seinem Ziel. `PrepareAid` wählt einen Patienten oder
  einen freien Platz möglichst nahe an der Spitze. Die vier Felder
  Suchradius begrenzen die Patientenwahl. Für den Anmarsch aus größerer
  Entfernung nutzen Platzwahl und `FormationRoute` dieselben
  Gefahrenbereiche aus `SafeSupportRoute`.
- [PlatoonSupport.cs](../Core/PlatoonSupport.cs) prüft beim Sammeln und
  im Marschauftrag die Kontakte der eigenen Zugmitglieder. Auf Wunsch
  des Auftraggebers rücken freie Kampftrupps und Sanitäter auch ohne F
  nach. Kontakte anderer Züge allein lösen keine Hilfe aus. Unter Beschuss
  stehende Mitglieder haben Vorrang. `SupportContact` ermittelt den Gegner
  für die Kampftrupps und den Standort des meldenden Trupps für den
  Sanitätsdienst getrennt. Auch unterwegs kann ein Sanitäter aufschließen,
  wenn die Kampftrupps ihren Marsch fortsetzen. `AidContact` gilt für einen
  Takt. `PrepareAid` und `FormationRoute` nutzen dieselben Regeln wie beim
  Zugangriff. `Station` hält die Feuerstellung nur für die
  Dauer des Kontakts fest. Die Prüfung von Reichweite und Schusslinie
  in `CanEngage` gilt auch für das Nachrücken hinter Sichtschutz.
- [Einzelauftrag vor Zugauftrag vor örtlicher Unterstützung vor freier
  Zielwahl](Taktik.md#wenn-zwei-aufträge-zusammentreffen). `CanFollowPlatoon`
  prüft, wer der bestehenden Formation folgt. `Battle.Advance` merkt sich
  laufende Einzelaufträge vor Bewegung und Kampf. Wird ein Zugmitglied
  dabei bis zum Ende von `UpdateAssignments` frei, hält es den erreichten
  Platz. Auch ein sofort erledigtes M, D oder Z muss den Platz sichern.
  `CanStartMission` zählt für einen neuen Zugauftrag auch persönliche
  Posten einschließlich Halt und abgeschlossener Rückzüge. Laufende
  Einzelaufträge und ausdrücklich angeordnete Hausbesatzungen bleiben
  gebunden. Bei Ablehnung stellt `DirectPlatoon` die Posten und den
  bisherigen Bezugstrupp wieder her. Beim Verteilen der Posten wartet
  `Available` zusätzlich eine örtliche Reaktion ab. Der einmalige Rückzug muss diese
  Mitglieder sofort erreichen. Eine automatische Reparatur weicht dem
  Abmarsch und der Verteidigung des Postens. Prüfe beides mit
  [OrderPriority.cs](../Checks/OrderPriority.cs) und `--zuege`.
  [Umschalt + T](../Core/Retreat.cs) erteilt allen einsatzbereiten
  Fußtrupps der Spielseite einen direkten Befehl. Die Auswahl bleibt
  unverändert. `WithdrawPlatoon` koordiniert jeden Zug einzeln.
  `Piece.PlatoonRetreat` unterscheidet den Zugrückzug vom persönlichen T.
  Die Zuordnung gilt auch beim Nachrücken, nach S und J sowie im Bunker.
  `CanTakeMission` zählt diese Trupps für den nächsten Zugauftrag.
  `DirectPlatoon` hebt ihre Bindung für die Prüfung auf und stellt sie bei
  Ablehnung wieder her. Prüfe mit `--zuege` auch den Abmarsch aus der
  voll besetzten Linie in Pozières und den Vorrang eines persönlichen T.
  `Platoon.Guard` hält die Sicherung und die Ausgangsfelder der
  absetzenden Trupps fest. `FightOnMarch` unterbricht nur die Bewegung,
  damit die Rückzugsziele reserviert bleiben. `ChoosePost` legt beim
  Rückzugsbefehl und beim späteren Nachrücken die Plätze nach denselben
  Regeln fest. `RetreatToPost` reserviert das Ziel während des Marsches.
  Sind alle Wege zu freien Grabenplätzen durch sichtbare gegnerische
  Fußtrupps gesperrt, reserviert `WithdrawToPost` trotzdem sofort einen
  freien Platz. Nur für diese Suche darf `ChoosePost` die gegnerischen
  Trupps auf dem Weg ausblenden. Der Zielplatz selbst muss frei sein.
  `Waiting` hält den Trupp bis zur nächsten erfolgreichen Wegprüfung
  durch `KeepReservation` zurück. Die Reserve darf den Platz erst nach
  Freigabe übernehmen. Prüfe beide Seiten mit `--zuege`.
  [Retreat.cs](../Core/Retreat.cs) bündelt Zielwahl, Wegprüfung und
  Ausweichen für Einzelauftrag, Zug und Gesamtrückzug. Nutze die
  vorhandenen Linien, Stellungen und das HQ. Nur die Mission kann
  einzelnen Trupps über `RetreatExit` einen Ausgang vorgeben.
  `RetreatDanger` berücksichtigt Zufallstreffer ab F2-Stufe 2, auch bei
  der Nachhut. Ein Ausweichschritt darf weder Auftrag noch Reservierung
  ersetzen. Die Schüsse bleiben außerhalb von `BattleView.Incoming`.
  Bei verlegten Zielen und zusätzlichen Verbindungsgängen übernimmt
  `TrenchLine` die eigenen Gräben von der Ausgangskarte und schließt
  aktuelle Ziele aus. Ein früheres Ziel bleibt als Deckung erhalten.
  Prüfe alle Karten und beide Seiten mit `--rueckzug-beschuss`.
  `RetreatPath` gilt für Bewegung und Vorschau. `ReturnToLine` vergibt
  Grabenplätze zuerst an Infanterie, Scharfschützen und Flammenwerfer,
  danach an Sanitäter und Pioniere. Alle nutzen auch die
  hinteren Gräben. Erst danach sucht [ReservePosition](../Core/RetreatCover.cs)
  freie Bunker, Trichter und stehende Häuser nach Abstand zum eigenen
  Graben. Fehlt jede Deckung, hält der Trupp die Stellung im Liegen.
  `ReservedBunker` zählt Anmarsch, Rückzugsreserve und vorübergehenden
  Schutz bei Beschuss zusammen. Nur der Schutz bei Beschuss läuft nach
  zehn Sekunden ab. Bei aktivem Außenfeuer kann `Underground` in der
  Spieleransicht auch ohne sichtbaren Weg zum Bunker gelten. Verwende
  für Änderungen am Zug die Trupps aus `PlatoonMembers`, damit die
  Schutzdauer erhalten bleibt. [Bunkers.cs](../Checks/Bunkers.cs) prüft
  den Ausstieg und den anschließenden Marsch auf beiden Seiten.
  Prüfe auch während des Marsches, ob eine Reservierung
  durch einen Verlust frei wird. [RetreatCover.cs](../Checks/RetreatCover.cs)
  prüft das Nachrücken, den Durchgang zur Haustür und den Einsturz von
  Gebäuden und Bunkern. `MedicPost` sichert den Platz während der
  automatischen Versorgung. Prüfe Platzwahl, Wechsel der
  Sicherung, Einschläge und Zugsicht mit [Retreat.cs](../Checks/Retreat.cs).
  Der Zug besitzt einen Auftrag, jedes Mitglied ein
  eigenes Feld in `Station`. Das lässt `Target` und `Assignment` für
  Einzelbefehle frei. Bei Verlusten bleiben Auftrag und Folgebefehle am Zug.
- Beim Infanteriemassenangriff in Serre treten drei Züge zu je zwölf
  Trupps an. Der Vergleich ohne Zugbindung nutzt dieselbe Aufstellung.
- Die Ankunftszeit am Zeiger kommt aus `Battle.PreviewWalk`. Zeige vor
  und nach dem Befehl keine gestrichelten Wege an. Die Markierungen der
  Ziele bleiben sichtbar. Prüfe Karte und Minikarte mit `--la-boisselle`.
- Der Wiederanschluss verwendet `FormationRoute`. Die Suche
  beschränkt jeden Schritt anhand der eigenen `BattleView`. Bei einem
  gesperrten Weg darf kein zweiter Versuch diese Beschränkung aufheben.
- `PlanContact` bewertet die eigene Sicht vor dem Verteilen der Zugplätze.
  `Platoon.Contact` enthält den Gegner eines Umwegs oder einer Sicherung.
  Eine leere Mitgliederliste steht für den Umweg. `Returning` bleibt bis
  zum Wiederanschluss getrennt, damit ein weiterer Umweg möglich bleibt.
  `PassContact` hebt den Marschhalt nur für den zugewiesenen Gegner auf.
  Die Sicherung setzt keinen persönlichen Angriffsbefehl. Entferne
  Mitglieder nach einem gültigen Einzelbefehl, Verlust oder Herauslösen
  mit `LeaveDetail`. Persönliche Befehle und Zugzugehörigkeit bleiben
  voneinander unabhängig.
- [ArrangeBound](../Core/Bounding.cs) führt den ausdrücklichen Befehl
  `MarchTactic.Bounding` und die Entscheidung `MarchAction.Bounding`
  mit derselben Formation aus. Nach der Rückkehr einer etwaigen
  Sicherung bilden mindestens vier freie Kampftrupps zwei Gruppen.
  `Platoon.Bound` hält die beiden ID-Listen,
  den Beginn, die Nummer und die beiden Bezugspunkte des Sprungs fest.
  Der vordere Bezugspunkt liegt zwei Schritte auf der Route zum Ziel.
  Die erste Aufteilung folgt der seitlichen Lage der Trupps. Die Seite
  mit mehr schussbereiten Trupps sichert zuerst.
- Die vorgehende Gruppe erhält erst dann neue `Station`-Felder, wenn
  für alle verschiedene erreichbare Plätze gefunden sind. Die Mitte
  bleibt für den Zug frei. `BoundStep` begrenzt Wegsuche und
  Vorschau auf sechs Felder um den hinteren Bezugspunkt und schließt
  Gräben und angekündigte Einschläge aus. Die stehende Gruppe behält
  ihre Plätze und die normale Zielwahl. `PassContact` gilt hier nicht.
- Erst nach Ankunft der vorgehenden Gruppe und des Bezugstrupps tauscht
  `ArrangeBound` die Rollen. Bleibt ein Sprung acht Sekunden lang
  unvollständig, fällt der Zug auf die normale Formation zurück und
  prüft frühestens drei Sekunden später einen neuen Sprung. Einzelbefehle,
  der Ausfall des Bezugstrupps und Herauslösen beenden einen betroffenen Sprung sofort.
  Bei Annäherung an eine Kontrollzone übernimmt wieder die Zielwache.
- `PrepareAid` reserviert Patienten vor der Bewegung. `Heal` kontrolliert
  die tatsächliche Entfernung danach. Die Entscheidung je Sichtkontakt
  und der kosmetische Rang verbrauchen keine Zufallswerte der bestehenden
  Gefechtsregeln. Der Schutz bei der Zielwahl hat keine Wirkung auf
  bereits ausgelösten Flächenschaden.
- **Schnittstelle zum Training.** Für #24 bis #26 bleiben zulässige
  Entscheidungen, Simulation und Beobachtung in C# reproduzierbar.
  `Strategy.CanDirect` schließt gebundene Trupps und freie Unterstützer
  aus der allgemeinen Zielvergabe aus. [Policy](../Inference/Policy.cs)
  hängt an der aktuellen Partie. Bei Neustart, Kartenwechsel oder neuer
  Variante die Bindung wechseln. `PlanTargets` verwirft veraltete Antworten
  anhand von Schritt, Revision, Auftrag und Sicht. Die Auswertung läuft
  synchron im Planungstakt. Das Bildtempo entscheidet nie über das Ziel.
  Die [Prüfung im Export](KI-Training.md#modell-im-spiel-prüfen) muss
  auch ohne Modell funktionieren. Für #30 beide Teilnehmer mit derselben
  Spielregel und demselben Startwert messen.

### Entscheidung bei Feindkontakt

`AssessContact` ermittelt aus der eigenen Sicht, welche Handlungen
zulässig sind. Ein freier Weg erlaubt den Weitermarsch. Bei Gefahr
für die Route kommt ein Umweg infrage. Liegen bereits Zugmitglieder
in gegnerischer Reichweite, prüft der Zug stattdessen eine
Sicherung. Die Obergrenzen von drei bzw. sieben zusätzlichen Schritten,
die Mindeststärke, die freie Rückroute und die Sperre einer zweiten
Sicherung gelten vor der Bewertung. Bei mehreren Gegnern, unmittelbar
am Ziel oder bei einem gefährdeten Zug entfällt die Sicherung.

[`MarchDecision.Compare`](../Core/MarchDecision.cs) vergleicht den
gemeinsamen Kampf mit der zulässigen Alternative. Die kleinere Punktzahl
gewinnt. Bei Gleichstand darf der gesamte Zug ausweichen, eine Aufteilung
unterbleibt. Die Werte dienen dem Spielabgleich.

Für `Flexible` und `Objective` prüft der Zug bei einem vorgesehenen
Kampfhalt mit oder ohne Deckung zusätzlich einen ersten Sprung. Solange
ein Umweg, eine Sicherung oder deren Rückkehr läuft, entfällt der Sprung.
Die direkte Route muss noch mindestens fünf Schritte lang sein. Bei
Einnahmen bleibt der Bereich von sechs Feldern um die Zone der Zielwache
vorbehalten. Mindestens ein sichtbarer Gegner muss einen der nächsten
zwölf Wegschritte bedrohen. Dafür zählt die Sicht der ganzen Seite.
Der Führungsradius für die eigenen Trupps bleibt bei sechs Feldern.
Eine reine Flankengefahr löst keinen Sprung aus.

`ArrangeBound` sucht die tatsächlichen Plätze und Wege zunächst ohne
Reservierungen zu verändern. Muss auch nur ein Trupp voraussichtlich
länger als acht Sekunden gehen, entfällt der Vorschlag. `BoundEstimate`
enthält die Zahl der Gegner am Weg, die Gefährdung des Ziels, gedeckte
Plätze und die Wartezeit. Letztere ist die zusätzliche Zeit bis zur
Ankunft des langsamsten Trupps gegenüber zwei direkten Schritten des
Bezugstrupps. `CompareBound` verlangt einen kleineren Aufwand als beim
Kampfhalt. Das Zugmenü zeigt die Wahl und die günstigste Alternative.

| Möglichkeit | Aufwand |
| --- | --- |
| Gemeinsam kämpfen oder Deckung bevorzugen | 10 Grundpunkte plus gegnerische Feuerkraft, 3 für gegnerische Deckung, bis zu 4 Punkte Abzug für eigene Überlegenheit. Auftragsorientiert erhöht die Kosten des Kampfhalts um 6, eine dringende Einnahme um weitere 8. |
| Umgehen | Ein Punkt je zusätzlichem Zeitschritt gegenüber dem direkten Weg. Beide Wege verwenden `ArrivalTicks` einschließlich Gelände und Diagonalen. |
| Binden | Umwegkosten plus 3 je Trupp, 2 je fehlendem kampffähigen Trupp bis acht, 4 je unersetztem Ausfall, 1 je vier fehlenden Prozentpunkten mittlerer Gesundheit, 6 bei höchstens acht Wegschritten zum Ziel, 10 für gegnerische Deckung und die halbe längste Rückwegzeit in Schritten. Hinzu kommt das Risiko der gewählten Trupps, abzüglich 2 je gedecktem Standort. |
| Überschlagend | 12 Grundpunkte plus halbe Wartezeit in Schritten (beim Gruppenwechsel gegen mehrere Gegner zuvor bis zu vier Schritte abziehen), 4 je Ausfall, 1 je vier fehlenden Prozentpunkten Gesundheit, 2 je fehlendem Kampftrupp bis sechs. 10 zusätzlich, wenn der Zug bereits alle Gegner am Weg bekämpfen kann. Auftragsorientiert kommen 10 hinzu, bei einer eiligen Einnahme weitere 18. Abzüge von 2 je gedecktem Platz (höchstens 4), 6 für ein verteidigtes Ziel und 4 je weiterem Gegner auf der Route (höchstens 8). Mindestens 1 Punkt. |

`BoundEstimate.Engaged` setzt für jeden sichtbaren Gegner, der die
betrachtete Strecke bedroht, mindestens einen freien, einsatzbereiten
Kampftrupp im Führungsradius mit Reichweite und freier Sicht voraus.
Ein einzelner erreichbarer Posten genügt bei mehreren Gegnern nicht.
Die Vorgaben **Geschlossen** und **Überschlagend** umgehen diese Wertung.

Bei **Flexibel** und **Auftragsorientiert** prüft `PlanContact` auch
laufende Umwege und Sicherungen. Für einen zweiten Gegner zählt der
tatsächliche Weg des Zugs aus `FormationRoute`. Bei blockierter
Bewegung dient die geplante Route um den ersten Kontakt als Ersatz.
Bedroht der zweite Gegner den Weg, endet der Umweg oder die Sicherung
kehrt zurück. `AssessContact` berücksichtigt dabei beide Wege. Bei
mehreren Kontakten hat der Gegner am Ziel für die Eskorte Vorrang,
außer bei unmittelbarer Gefahr von vorn. Beim gemeinsamen Kampf vor
einem verteidigten Ziel wartet der Zug auch bei schrägem Anmarsch.
Nach der Zielwache darf ein weiterer freier, kampffähiger Trupp zuerst
einen Platz in der Formation wählen. Plätze außerhalb der Reichweite
zum Posten kosten ihn 24 zusätzliche Punkte. Diese Hilfe bei der
Platzwahl entfällt bei einer eiligen Einnahme und während einer Sicherung.

Bei zurückkehrender Sicherung kann `Regroup` den Zug vor einer
bedrohten Strecke warten lassen. Voraussetzung sind mehr als vier
Wegschritte, ein sicherer Standort und mehrere Gegner oder ein
verteidigtes Ziel. Eine dringende Einnahme hat Vorrang. `WaitUntil`
gehört zur zurückkehrenden Sicherung. Die Frist beginnt pro Sicherung
nur einmal. Sie beträgt fünf Sekunden bei **Flexibel** und drei bei
**Auftragsorientiert**. Während der Rückkehr darf der Zug keine
zweite Sicherung abstellen.

Während des Sprungs hält `ReviewBound` die Rollen fest. Eine unmittelbare
Gefahr für den Zug oder seinen Platz sowie ein angekündigter
Einschlag auf die Gruppe oder ihre Plätze brechen den automatischen
Sprung ab. Bei Ankunft prüft der Zug erneut alle Möglichkeiten.
Für die Ablösung berechnet `ArrangeBound` Plätze, Wege, Verzögerung
und Aufwand neu. Hier zählt der Weg des Zugs bis zur bisherigen
vorderen Linie. Erst nach der Entscheidung tauschen die Gruppen ihre
Rollen. Bei freiem Weg sichert der Zug noch eine Sekunde ab
(`MarchBound.ClearSince`). Ein neuer Kontakt beendet diese Wartezeit.
Auftrag und `Platoon.Tactic` überdauern die Wechsel.

Feuerkraft ist die mit der Restgesundheit gewichtete Waffenleistung je
Spielsekunde. Ab der Leistung von sieben gesunden Infanterietrupps
sinkt der Aufwand für den Kampf pro weiterem vollen Infanterietrupp um
einen Punkt. Die Reserve umfasst einsatzfähige Kampftrupps im
Führungsradius. Neue Ausbildungsplätze zählen nicht als Ausfälle.
`ScreenCandidates` prüft den Weg zum ersten sicheren Wegpunkt des
Bezugstrupps. Je zehn fehlende Prozentpunkte Gesundheit erhöhen das Risiko
um einen Punkt. Pioniere erhalten sieben Zusatzpunkte, Scharfschützen
ohne Deckung oder in gegnerischer Reichweite fünf. Die Auswahl bewertet
je Trupp das Risiko, die halbe Rückwegzeit und den Deckungsabzug.
Bei gleichem Wert hat Infanterie Vorrang, danach die kleinere ID.
Eine begonnene Sicherung behält ihre Besetzung. Neue Gefahr kann sie
beenden. Der tatsächliche Rückweg richtet sich immer nach dem Zug.

`Platoon.Decision` speichert die Bewertung zum Entscheidungszeitpunkt.
Sie ist nur der eigenen Seite zugänglich. Die unveränderliche
`MarchSituation` enthält keine Trupp-IDs, Gegenspielerbefehle oder
Verweise auf die Simulation. `--zugtaktik --entscheidungen` gibt bei
geänderter Bewertung und bei jeder automatischen Ablösung eine JSON-Zeile
mit Übung, Sprungnummer, Lage, Wahl, ggf. Alternative und Grund aus.
Für spätere Lernversuche die Eingabedaten von Ergebnis,
Grund, Seitenkennung und Übungsaufstellung getrennt halten. Die
Modellübergabe der freien Trupps bleibt unverändert.

## Autonomie und Gegner trennen

- Die Stufen sind aufsteigend geordnet. Die Seitenvorgabe gilt auch für
  Neuzugänge. `SetAutonomy` ohne Auswahl ändert die Vorgabe. Bei einer
  Auswahl entfernt die Stufe `null` nur deren Ausnahmen. `Session.Restart`
  übernimmt die Vorgabe und löst die Bindung an alte Trupp-IDs.
- `Deploy` übergibt die bestellten Zugmitglieder ihrem Zug.
  Die Verteilung freier Spezialisten und der Rückzug über `Posting`
  bleiben davon unabhängig.
- Nur freie eigene Bodentrupps der höchsten Stufe dürfen delegierte Ziele
  erhalten. Prüfe `Strategy.CanDirect`. Hausbesatzungen, Rückzugsposten,
  Reparaturen und direkte Aufträge bleiben geschützt. Eine Herabstufung
  beendet entfallene automatische Aufgaben. Die Haltungswahl ist unabhängig.
- `Strategy` erhält ausschließlich eine `BattleView`. Mit `delegated=true`
  sind Zonen und Schutz des eigenen HQ erlaubt. **Bauen und Ausbilden
  bleiben beim Menschen.** Nur die Gegenseite nutzt `BattlePlanner.Play`
  für Wirtschaft, weitere Einheitenarten und den Angriff auf das HQ.
- Neue private Felder in `Piece` in `Battle.Observe` bei Kontakten entfernen.
  Bereits ausgegebene Ansichten dürfen sich nach einem Schritt nicht
  verändern. Kontrollstatus, Punkte und HQs sind öffentlich. Ein versteckter
  Trupp darf allein durch seine Anwesenheit keine Kaufentscheidung ändern.
  Vergleiche dafür zwei äußerlich gleiche Situationen mit unterschiedlichem
  verborgenem Zustand. Sichere Gleichstände durch eine feste Reihenfolge.
- In regulären HQ- und Grabengefechten in Beaumont-Hamel und Pozières
  wählt `OpeningPlan.Choose` pro Computerseite beim ersten Planungsschritt
  nach Karte, Modus, Seite, Stufe und öffentlichen Zusatzregeln. Die
  [24 Kombinationen mit je vier Regelvarianten](KI-Training.md#prüfung-je-kombination)
  verwenden die üblichen Kauftermine, `Battle.Build` und `Battle.PlanPlatoon`.
  `Focus` sortiert die zulässigen Kasernenstandorte. `OpeningPriority`
  verstärkt einzelne Zonen für 40, 60 oder 100 Sekunden. Auf Normal
  beim HQ-Gefecht in Beaumont-Hamel mit MG-Sektoren und schwachem Wetter
  verlangt der gemischte Gold-Zug dazu einen sichtbaren, einsatzbereiten
  Gegner, der B einnehmen kann und höchstens sechs Felder von B entfernt
  ist. Die zusätzliche Gewichtung endet mit dem Sichtkontakt, spätestens
  nach einer Minute. Addiere die Werte
  einmal pro Planung zur frischen Lagebeurteilung der Computerseite.
  Sie gehören weder zur gegnerischen Sicht noch zur Spielerautonomie.
  Bei einem abgelehnten Kauf, einer verlorenen Kaserne oder einem bestehenden
  Auftrag übernimmt wieder die klassische Einkaufsplanung. Diese nutzt für
  `EarlySpecialists` weiterhin das niedrigste Bit des Startwerts. Beide
  Verfahren lassen die Zufallsfolgen der Simulation unberührt.
- Unter Standardregeln und bei den drei geprüften Kombinationen mit
  [MG-Sektoren](KI-Balance.md#eröffnungen-mit-mg-sektoren) darf
  `OpeningPlan` je Seite mehrere Pläne anbieten.
  `Battle.OpeningRoll` liefert Blau und Gold je eine eigene Ziehung aus
  einem separaten Zufallsstrom. Beide Positionen sind fest, auch wenn
  nur eine Seite vom Computer geführt wird. Der Planer erhält weder den
  Startwert noch die Wahl der anderen Seite. Für die Grabenherrschaft
  wertet `FieldPlanner.ReinforceFlank` denselben Sichtbericht wie die
  übrige Planung aus. Der zeitweise Schwerpunkt beeinflusst die reguläre
  Verteilung von Zügen und freien Trupps. Bei der klassischen Referenz,
  in älteren Aufzeichnungen und bei Zusatzregeln bleibt er aus.

## Angriffsplan und Zeitaufträge

Die Serre-Aufstellung hat die zusätzliche Übungsnummer 5 nach den
Kartenvarianten. Die bisherigen Nummern bleiben erhalten. Die
[Spielanleitung](Spielhandbuch.md#angriffsplan-in-serre) erklärt den Ablauf.
Für einen Marsch vergleicht `Battle.Compare` die eigene Sicht. Zur
Ausführung bindet `Session` die Entscheidung an Zugidentität, Spitze,
Ausgangspunkt und Weg. `OnCourse` prüft die diagonalen Ecken bis zum
ersten freien Feld, auch hinter einer eigenen Wache. Bei einer belegten
Ecke sucht die Spitze einen Umweg bis zu diesem Feld. Die Marschregeln
bleiben für Begleiter und neue Gefechtslagen zuständig.
Feuer auf einen beobachteten Kontakt entfällt bei
Zielverlust. Frei gewählte Feldziele erlauben weiterhin Feuer ohne Sicht.
`Session.Edit` erwartet den aktuellen `Dispatch` aus `ScheduleFor` oder
`Agenda`. Zwei Batterien können wertgleiche Feueraufträge haben. Im
Entwurf eines Zeitauftrags kennzeichnet `Append` eine Verschiebung. `ApplyTimed`
ersetzt den bisherigen Eintrag derselben Empfänger in der Vorschau und
beim Bestätigen an Ort und Stelle. Angehängte Wegpunkte bleiben dahinter.
Zum fälligen Zeitpunkt prüft `DispatchNow` den Marsch auch dann, wenn
ein Mitglied des Zugs noch persönliche Folgeaufträge hat.

`ReserveWatch` liest die eigene Beobachtung der verteidigenden Seite
und die acht Sekunden lang gültigen Meldungen des Serre-Beobachters.
Zwischenziele lesen ausschließlich den eigenen Lagebericht und öffentliche
Fristen. Sie ändern weder die Aufträge noch die Siegprüfung.

Der erste Gefechtsbericht zeigt die einsatzbereiten Kennungen über
`JournalUnit.Available`. `JournalReport.NeedsRelief` entscheidet über
die Ablösung. Bei alten Berichten bleibt die gespeicherte Ausnahme gültig.
`--zugbuch` prüft die tatsächliche Besetzung bis `JournalRun.JoinAt`
und `--zugbuchtest --angriffsplan` die Anzeige und den Übergang in Godot.
Die [freiwillige Spielprobe](Spieltest.md#serre--die-aufstellung-aus-dem-bericht-vorhersagen)
prüft getrennt, wie gut sich die Aufstellung vorhersagen lässt.

Das Zugbuch schreibt mit Zeitleiste **Version 3**. Die älteren Versionen
1 und 2 behalten ihre frühere Ersatzberechnung. Für alte Berichte werden
keine Beobachtungen erfunden. Die beiden zusätzlichen Dateien heißen
`serre-angriff-Blue-zugbuch.json` und `serre-angriff-Gold-zugbuch.json`.
Die Grenze beträgt 2 MiB. Verdun liest die bisherigen Spielstände 1 und 2
und schreibt bei Zeitaufträgen, einem gespeicherten Marschweg oder
Momentaufnahmen Version 3. Pro Seite und Einsatz hält die Sitzung
höchstens 128 Einträge in eigener Sicht. F3 beginnt eine neue Sicht.
Die Zeitleiste speichert keine fremden Aufträge. `FieldMoment.KeyAfter`
wertet die eingefrorenen Beobachtungen aus. Beim Kürzen entfallen
Wegpunkte vor Wendepunkten. In Serre bleibt die erste Übernahme von B
im Angriff erhalten. `JournalReport.FirstCaptureB` unterscheidet fehlende
Angaben von einem Durchgang ohne Einnahme. In älteren, möglicherweise
gekürzten Berichten lässt sich eine Rückeroberung nicht sicher von der
ersten Einnahme unterscheiden. Neue Berichte kennzeichnen die erste
Einnahme und den Abschluss ohne Einnahme im Ereignistext.
`PlanEntry` ermittelt den Empfänger und das Ziel eines Sofortbefehls vor
der Ausführung. Der Rückblick zeigt den Weg danach und meldet eine
Ablehnung beim betroffenen Befehl. Bei Zeitaufträgen und Wegpunkten zählen
nur die zuletzt bestätigten Termine und verbleibenden Empfänger.
Für den Vergleich in F7 hält die Oberfläche
die Abschlusswerte des vorigen Versuchs vor dem Überschreiben des
Berichts fest. Das ändert keine Dateiformate. Aufzeichnungsbefehle,
Duellkennung und Protokoll bleiben gleich.

Prüfe `--mulde`, `--feuerwalze`, `--verbindung`, `--serre-abnahme`,
`--zugbuch`, `--verdun-datei`, `--spielstand` und `--netzwerk` in Checks.
`--angriffsplan` gibt nur den neuen Serre-Vergleich als CSV aus.
`--serre-vergleich` bestätigt alle Zeitaufträge vor dem ersten Schritt.
`--serre-aufholen` prüft die Lage bei gegnerischem Besitz von B nach Verlusten.
Für die [vollständige Reihe](Angriff/Vielfalt.md) prüft
`Checks/vielfalt.py` zusätzlich die Wiederholung der Kampagne und der
späten Verdun-Befehle. Spielstände liegen je Revision getrennt.
Der Export spielt mit `--headless -- --zugbuchtest --angriffsplan`
beide Seiten über die Bedienoberfläche bis zur Folgeaufstellung.
Für die Gegenprobe in F7 spielt er erst den direkten Weg, dann die Mulde.
Der Feuerbeginn bei fünf Sekunden und der Einsatz der Reserve bei zehn
Sekunden bleiben gleich. Die beiden Zeiten der ersten Einnahme von B
werden beim Spielen getrennt mitgezählt.
Prüfe einmal bei 1280 × 800 und mit zusätzlichem `--klein` bei 1024 × 640.
Beim Aus- und Einblenden mit F6 bleiben Ziel und Startzeit der laufenden
Pause erhalten. [HudLayers](../Game/HudLayers.cs) berücksichtigt das
Planfenster auch bei ruhender Kamera. Die Bildprobe zeigt B und die
Warnung vor eigenen Geschossen [vor dem Feuerstopp](Spielreview/Serre-F6-Blau.png)
und [danach](Spielreview/Serre-F6-Gold.png).

`Session.Danger` liefert bei einer erwarteten Überschneidung mit der
Feuerwalze den ersten Konflikt in Schussreihenfolge. Dieselbe Prüfung
versorgt `OwnRisk`. Beim Verlegen eines Zeitauftrags die aktuelle
`ScheduleFor` verwenden. Ein aktueller Einschlag hat Vorrang. Teste mit
`--feuerwalze` die direkte Strecke nach B und mit `--bildtest` in der
fensterlosen Metal-Kopie die beschrifteten Wege. Ein Klick auf eine
Wegtafel muss Auswahl, Entwürfe und Ziel erhalten.

## Zugbuch und Bildvergleich in Serre

[SerreJournal](../Core/SerreJournal.cs) trennt den dauerhaften Bericht
vom laufenden Gefecht. `JournalUnit.Number` bezeichnet einen fiktiven
Trupp. Die interne `Piece.Id` gilt immer nur für einen
Einsatz. `Roster` leitet Rückkehrer, Ersatz und Ablösung in fester
Reihenfolge aus dem ersten Abschluss ab. Diese Reihenfolge und die
Schwellenwerte gehören zum Speicherformat. Bei Änderungen Version
erhöhen und eine Migration für vorhandene Berichte prüfen.

[Journal.cs](../Game/Journal.cs) ersetzt pro Karte `user://<Schlüssel>-zugbuch.json`
(in Serre weiterhin `user://serre-zugbuch.json`)
über eine temporäre Datei erst bei Abschluss. Ein unlesbarer Stand bleibt
erhalten. Brich den neuen Versuch ab, lade das Ergebnis erneut und prüfe,
ob beide Sternlisten gleich geblieben sind. Der Test benutzt eine eigene
Datei. Das [Protokoll für Testpersonen](Spieltest.md#warum-steht-mein-zug-hier)
bleibt eine gesonderte Prüfung.

```sh
dotnet run -c Release --project Checks -- --zugbuch
app=build/Redoubt.app/Contents/MacOS/Redoubt
"$app" --headless -- --zugbuchtest
"$app" --headless -- --hangtest
```

Der [Hangtest](../Game/AscentCheck.cs) startet auf der Grabenkarte
mit Startwert 1916, drei Zügen und einem Feldgeschütz je Seite. Das
Zusatzgeschütz steht nur im Prüfaufbau bereit. Die automatische
Zeitsteuerung bleibt ausgeschaltet. Auf jeden Takt entfallen im
Messfenster acht Bilder. Der Test prüft Auswahl, Schaltflächen, beide
Treffer, Grabenbruch, Trichter und Spuren nach dem Rauch.

Für Bilder und Ton die [fensterlose Metal-Vorlage](Abnahme.md#messung-wiederholen)
in einer separaten Kopie der App verwenden. Für den Hangtest ist keine
weitere Instrumentierung erforderlich. `testapp` bezeichnet darin die
ausführbare Datei, `bilder` ein leeres Verzeichnis im App-Container,
`stand` ein eigenes Protokollverzeichnis je Stand. Diagnoseausgabe und
Messwerte getrennt schreiben. Prüfe auch die Fehlerprotokolle.

```sh
mkdir -p "$stand" "$bilder"
set -- --headless --rendering-method forward_plus --rendering-driver metal
"$testapp" "$@" --windowed --resolution 1024x640 -- --hangtest --klein --bildtest --aufnahme="$bilder" > "$stand/klein.log" 2> "$stand/klein.err"
"$testapp" "$@" --fullscreen --resolution 3456x2168 -- --hangtest --bildtest --aufnahme="$bilder" > "$stand/gross.log" 2> "$stand/gross.err"
"$testapp" "$@" --windowed --resolution 1024x640 -- --zugbuchtest --bildtest --aufnahme="$bilder"
"$testapp" "$@" --windowed --resolution 1280x800 -- --hangtest --klangprobe
python3 Checks/serre_ascent.py "$vorher" "$nachher" > "$stand/Bildzeiten.csv"
```

Die Klangprobe läuft auf dem Dummy-Ausgabegerät. Für neue Richtungsangaben
ausschließlich die eigene Beobachtung nutzen. Die Markierungen bei
mittlerem Zoom liegen auf der Zeichenebene. Sie dürfen keine Klicks
abfangen oder über die Ziele und Warnungen gezeichnet werden.

## Adaptive KI in Gefechten und Kampagnen

[FieldPlanner](../Core/FieldPlanner.cs) verwendet pro Partie und Seite
einen eigenen `SerreObserver` und auf Schwer zusätzlich `SerreHistory`.
Für Zonen ohne Grabenabschnitt zählt die Entfernung zum nächsten der
fünf Zielfelder. Grundlage sind `BattleView` und der öffentliche Auftrag.
Die Rückeroberung in Beaumont-Hamel, das angekündigte Rundenziel, die
Wegsperren und die Winterreserve haben jeweils eigene Prioritäten.
Die beiden Straßenmissionen lassen sich mit `Unopposed` in der ursprünglichen
Fassung starten. Sie behalten ihre Schlüssel, Zeiten und Sternziele.

[BattlePlanner](../Core/BattlePlanner.cs) verteilt einsatzbereite Züge bei
Bedarf neu. `PlanningRoutes.EntryTicks` zählt den Weg bis zum ersten Feld
des Ziels. [Strategy](../Core/Strategy.cs) prüft für einzelne Trupps die
erreichbaren Plätze und die Marschzeit. Die KI greift nur auf die eigene
Kolonne zu. Der Gegner kennt die öffentliche Straße. F2 und die Aufgaben
im Übungsheft behalten ihre eigene Zielwahl.

Die Gefechtswahl folgt der Reihenfolge von `Practice.Maps` und verwendet die
Abschnitte aus `FieldExercises`. Am Uschok-Pass starten drei feste Züge pro
Seite ohne Bau und Nachbestellung. Die Netzwerkauswahl bleibt in `DuelSettings`.
`Checks --feldki` prüft alle Gefechtsarten und Missionen für beide Seiten und
drei Stufen. `--headless -- --gefechtstest` prüft die Auswahl im Spiel, den
Partiestart und beide Wegübungen ohne Gegner.

## Lagebewertung in Serre

In der Kampagnenmission aktualisiert `BattlePlanner.Play` die
[Einschätzung](../Core/SerreAssessment.cs) vor der Auftragsvergabe
bei jedem Planungstermin. `CampaignRun` hält die Beobachtungen je
Seite getrennt. Beim Neustart entsteht eine neue Partie ohne alte
Meldungen. `SerreReport(side)` liefert den letzten unveränderlichen
Stand für die Gegnerplanung und die Prüfungen. Er bleibt außerhalb
des Spielkerns unsichtbar.

1. Jeder einsatzbereite, zur Einnahme befähigte Trupp zählt für den
   nächstgelegenen Abschnitt innerhalb von zwölf Feldern. Maßgeblich
   ist die kleinste Summe aus horizontalem und vertikalem Abstand zu
   einem der sieben Grabenfelder. Bei Gleichstand gilt A vor B vor C.
2. Der Grundwert beträgt zweimal `13 − Abstand`. Eigene Trupps zählen
   im Abschnitt oder wenn sie einem Zug folgen können und gerade nicht
   ausweichen. Für Feindkontakte zählen ausschließlich die Sichtungen
   aus der eigenen `BattleView`. Bei zwei aufeinanderfolgenden Sichtungen
   erhöht eine Annäherung den Grundwert um die Hälfte, ein Abmarsch
   halbiert ihn.
3. Pro Kontakt-ID bleibt eine Meldung. Ihr Gewicht sinkt linear auf
   null nach acht Sekunden, auf ganze Punkte aufgerundet. Die Frist
   umfasst zwei Planungsintervalle auf Leicht. Eine neue Sichtung nach
   einer Lücke ersetzt die Meldung ohne Annahme einer Bewegungsrichtung.
4. Zum gegnerischen Druck zählen die gewichteten Meldungen und bei
   Gegenwehr oder gegnerischer Einnahme weitere 13 Punkte. Eine laufende
   gegnerische Einnahme erhöht den Wert um den abgerundeten Anteil
   von 26 Punkten entsprechend ihrem Fortschritt.
5. Für den Unterstützungsbedarf den eigenen Grundwert und den Fortschritt
   der eigenen Einnahme abziehen. Ein gegnerisch gehaltener Graben
   erhöht den Bedarf um 26 Punkte. Schwerpunkt ist der Abschnitt mit
   dem höchsten positiven Druck. Bei Gleichstand entscheiden der höhere
   Bedarf, danach die Abschnittsfolge. Ohne Druck gibt es keinen Schwerpunkt.

### Zugaufträge und Reserve

Die Kampagnenmission Serre und die adaptiven Übungen um B verwenden
die spezielle [Zugplanung](../Core/SerrePlanner.cs). Sie erhält die eigene Sicht,
die öffentliche Haltezeit und die verbleibenden Missionstakte. Die
Planungstermine von `BattlePlanner.Play` bleiben erhalten.

- B hat Vorrang. Die KI prüft den Weg des Zugs bis zur Grabenmitte.
  Für die Ankunft zählt das erste wertende Feld auf dieser Route.
  `Battle.ArrivalTicks` berücksichtigt die nächste mögliche Bewegung und
  das Gelände. Sichtbare feste Hindernisse sperren Wege. Gefechte und
  Gedränge können die tatsächliche Ankunft verzögern.
- Ein Zug bleibt bis zum letzten Trupp handlungsfähig. Die Kampfkraft berücksichtigt
  Gesundheit und Waffentyp. Nachrückende Zugmitglieder zählen zur Hälfte.
  Rekruten zählen erst nach Abschluss ihrer Ausbildung.
- Vorrang haben Züge, die eine laufende Einnahme noch stören können.
  In ruhiger Lage löst ein stärkerer Zug eine Sicherung unter der
  Kampfkraft von vier gesunden Infanterietrupps ab. Sonst bleiben
  laufende Aufträge für B bevorzugt. Bei Gleichstand entscheiden Wegzeit,
  Kampfkraft, Abstand und Zugnummer. Ein schnellerer freier Trupp darf
  eine Lücke schließen. Seine Aufgabe bleibt für die weitere Zielwahl
  in diesem Planungsschritt gesperrt.
- Ein weiterer Zug sammelt sich drei bis sechs Felder hinter B, sofern
  der Rückweg höchstens zehn Sekunden dauert. Ein freier Zug kann
  A oder C decken, wenn er von dort noch rechtzeitig nach B käme.
  Bereits anrückende Kräfte zählen mit. Bei hoher Übermacht können alle
  Züge eingreifen. Nach acht ruhigen Sekunden kann sich die Reserve
  neu sammeln. Eine verfügbare Reserve behält bei schwankender Stärke
  ihren Auftrag. Unveränderte Befehle werden nicht erneut erteilt.

| Stufe | Planung alle | Wann kommt ein zweiter Zug nach B? |
| --- | ---: | --- |
| Leicht | 4 s | Bei Verlust von B. Die gewöhnliche Ablösung schwacher Züge bleibt möglich. |
| Normal | 2 s | Auch bei gegnerischer Einnahme, Gegenwehr oder mindestens vier Sichtkontakten mit zusammen mindestens 100 Punkten Druck. |
| Schwer | 1 s | Schon bei drei Kontakten oder zwei mit Annäherung. Bei einem erwarteten Folgeangriff aus derselben Richtung oder im letzten Zeitfenster reichen zwei Kontakte. |

Auf Normal und Schwer kann der Reserveposten zwei Felder seitlich
liegen, wenn der Zug von außen kommt. Auf Schwer liegt er gewöhnlich
vier Felder hinter B, sonst sechs. Ein blockierter Posten oder ein zu
langer Rückweg führt zur Suche nach einer Alternative. Normal kann die
Flankensicherung bei einer gegnerischen Einnahme verlegen. Schwer
berücksichtigt auch drei sichtbare Kontakte oder einen erwarteten
Angriff. Der bisherige Abschnitt muss dafür ohne Druck sein.

### Wiederholte Vorstöße auf Schwer

Die [Vorgeschichte](../Core/SerreHistory.cs) gilt für eine Seite in
einer Partie. Ein Vorstoß beginnt mit mindestens zwei sichtbaren Trupps,
von denen sich mindestens einer nähert. Die Richtung ergibt sich aus
der zuletzt beobachteten Ausgangsposition relativ zur Grabenmitte.
Vorrückende Kontakte haben Vorrang, danach entscheiden Gewicht und bei
Gleichstand die feste Reihenfolge Nord, Süd, Ost, West. Pro Abschnitt
bleiben Beginn, letzte Sichtung, Richtung und höchste gleichzeitige
Kontaktzahl erhalten. Erst acht Sekunden ohne Sichtung schließen den
Vorstoß ab. Eine kurze Sichtlücke beginnt keine neue Angriffswelle.

Die beiden letzten abgeschlossenen Vorstöße müssen aus derselben
Richtung gekommen sein, jeweils mindestens drei Trupps umfasst haben
und mit ihren letzten Sichtungen höchstens 90 Sekunden auseinanderliegen.
Dann erwartet die KI bis 32 Sekunden nach der letzten Sichtung eine
Wiederholung. Für B rückt der Sammelpunkt auf drei Felder vor.
Zwei Kontakte aus anderer Richtung, zwei Kontakte an einem anderen
Abschnitt oder dessen laufende gegnerische Einnahme verwerfen die
Erwartung. Ein einzelner Späher bindet die Reserve nicht.

Hat der Spieler für Einnahme und Haltezeit weniger als zehn Sekunden
Spielraum, verzichtet Schwer auf neue Flankenaufträge und zieht die
Reserve vor. Eine laufende gegnerische Einnahme oder der Verlust von B
hat ebenfalls Vorrang vor früheren Angriffen. Die Beobachtungen
verändern weder die F2-Autonomie noch die Gewichte der optionalen KI.

Vor der Übernahme kann eine Ankunft im 40. Einnahmetakt den Wechsel
noch verhindern. Nach der Übernahme reichen Gegenwehr und Leerstand
allein nicht mehr. Die Rückeroberung benötigt 40 ununterbrochene Takte
alleiniger Besetzung. Bei einem neuen Versuch zählt der Ankunftstakt
mit. Bei einem laufenden Versuch berücksichtigt die KI den bisherigen
Fortschritt. `UpdateControl` läuft vor der Missionswertung. Darum kann
die vollständige Rückeroberung noch im letzten der 120 Haltetakte den
Sieg verhindern. Reicht die Missionszeit für einen Spielersieg ohnehin
nicht mehr, bleiben die Zugaufträge bestehen.

`--serre` prüft beide Seiten und die Grenzfälle. `--serre-einsatz`
protokolliert [fünf Vergleichslagen](Abnahme.md#zugaufträge-im-vergleich)
je Seite. Die [Referenzserie](Abnahme.md#messreihe-wiederholen) vergleicht
zwei Eröffnungen mit den Kampagnenregeln ohne Godot-Fenster.
`--serre-stufen probe` spielt vier Entwicklungsstartwerte durch. Die
Zahlen in `KIPlan` bezeichnen dabei dauerhafte Zugkennungen. Nur der
historische Paarvergleich in `Checks/serre.py` verwendet für beide
Stände die damaligen Zugnummern, die nach Verlusten neu vergeben werden.
Mit `--serre-reaktion` lassen sich [Sichtkontakt und Zielwechsel](Angriff/Reaktionen.md)
für beide Seiten auf allen Stufen wiederholen. Optional vergleicht
`--modell <weights.json>` die klassische und die gelernte Zielwahl.
Die [unabhängige Serie](Abnahme.md#stufenvergleich-wiederholen)
verwendet feste Git-Stände mit demselben Prüfprogramm.

### Vergleich mit der festen Zugverteilung

Nur der gesonderte [Spieltest](Spieltest.md#planwechsel-in-serre) verwendet
die frühere Serre-Eröffnung. Der Schalter `--serre-paar=A` wählt dafür
`BattlePlanner.FixedSerre`. `B` behält die normale Planung. Beide Wege
gehen durch dieselbe Mission und dasselbe Eingabesystem. Bei Änderungen
an den Siegbedingungen auch `docs/spieltest.py` und die Grenzfälle in
[`test_spieltest.py`](../Checks/test_spieltest.py) aktualisieren.

## Ein Ziel oder eine Karte ergänzen

### Ein Motiv auf eine andere Karte übernehmen

Erfasse zuerst Zeitraum und Ort mit der [Quellenvorlage](Landkarten.md).
In [Landscapes.cs](../Core/Landscapes.cs) kombiniert Longueval dieselben
Wiesen, Gehölze, Raine und Baumgruppen wie Serre. Es genügen andere
Koordinaten, Dichten, Lücken und das Licht `Village`. Das folgende
[ausführbare Beispiel](../Checks/LandscapeSample.cs) bleibt außerhalb
des Katalogs. `LandscapeSample.Example(LandscapeSample.Sample)` erzeugt
den Hof mit einer Weide, einem unterbrochenen Feldrain und zwei Bäumen.

```csharp
using Redoubt;
using static Redoubt.Motif;
using static Redoubt.GroundCover;

// A rendering fixture only. Kept out of Practice.Maps and all duel IDs.
internal static class LandscapeSample
{
    internal static Scenario Example(Scenery profile) => new("Hof","1916","Testfeld","Blau","Gold",
        ".A......................D.",
        ".A......................D.",
        ".............#............",
        "..H........L##.........Q..",
        "............p.............",
        "..........................",
        "........*.......*.........",
        ".A......................D.") { Landscape=profile };

    internal static readonly Scenery Sample=new(MapLight.Dawn,
    [
        Area("Weide",Pasture,4,0,9,4),
        Line("Rain",Margin,new(5,1),new(5,4)) with { Gaps=[new(5,2)] },
        Group("Obst",Tree,new(6,1),new(8,3))
    ]) { Sections=[Group("Ast",Snag,new Cell(18,3))] };
}
```

- Die Koordinaten zählen ab der linken oberen Zellmitte (0,0). Die
  Rechtecke schließen beide Ecken ein. Linien verbinden Stützpunkte.
  `Gaps` nimmt einzelne Felder aus einer Linie oder Parzelle heraus.
  `Label` setzt einen priorisierten Ortsnamen auf die Lagekarte.
- Halte die Kennung stabil. Sie bestimmt mit der Zellposition die
  Streuung des Eintrags unabhängig vom Zufall der Partie. Über
  `with { Angle=.35f, Density=.7f, Scale=1.2f }` änderst du Ausrichtung
  im Bogenmaß, Dichte und Größe. `Width` steuert die Breite eines Saums.
  Die Zuordnung zu den [Blender-Modellen](Gelaende.md) und ihren
  Detailstufen erfolgt in [Fields.cs](../Game/Fields.cs).
- `Items` gilt für Grundkarte und Ableitungen. `Sections` ergänzt die
  Karten mit Grabenabschnitten, auch in Übungen und im Zugbuch.
  `Connections` ergänzt nur den aushebbaren Verbindungsgang. Für
  einen abweichenden Standort gib der Variante eine Kopie mit geänderten
  `Items`. Ohne Profil gilt `Scenery.Empty`. Eine Änderung der Grafik
  berührt weder die Kartenkennung noch die Wegfindung.
- Flächen liegen unter Linien und Einzelobjekten. Vermeide doppelte
  Parzellen, Baumgruppen auf derselben Zelle, überlagerte Zäune oder
  zwei Ausstattungen desselben Grabenfelds. Bei sich kreuzenden Säumen
  bestimmt der letzte die Bodenfarbe. `Scenery.Free` hält unter anderem
  Leitern, Türen, Hauptquartiere und Ziele frei. Eine Sperre gehört
  ins Spielraster. Die Grafik allein ändert weder Schutz noch Bauplätze.
- `dotnet run -c Release --project Checks -- --landkarten` prüft auch
  die Grabenvariante, die Übergänge und ungültige Einträge.
  `--landkarten --muster` zeigt im [Metal-Test](Landkarten.md) nacheinander
  den leeren Hof, den Hof mit weiteren Feldtypen und wieder den leeren Hof.
  `--landkarten --alle-orte --ebenen` prüft die Bedienung und die
  sichtbaren Zustände aller Karten.
- Mit `Crown` wählen Gehölzparzellen eine Kronenform. `Gaps` nimmt
  Zellen aus der Parzelle aus. Das Brett behält seine festen Hindernisse.
  `ChalkExposure` gewichtet die sichtbare Kreide zwischen 0 und 1.
  In der [Bildprüfung](Landkarten.md#serre-im-spielzoom) erzeugt
  `--landkarten --blickpunkte --nativ-3d` die festen Vergleichsansichten.
  `--landkarten --randprobe --alle-orte` kontrolliert auch die Rückprojektion
  der äußeren Felder und die Trennung von Spielfeld und Hintergrund.

### Eintrag in den Spielkatalog

Die freie Übung und das 1 gegen 1 verwenden den gemeinsamen Katalog
[`Practice.Maps`](../Core/Practice.cs). Er enthält die fünf Einträge
aus `Somme.PracticeMaps`, den Uschok-Pass, Verdun und Nimy. Füge neue Orte dort und
bei den Vorschaubildern in [Lobby.cs](../Game/Lobby.cs) am Ende ein.
Die Position ist zugleich die Ortsnummer im [Netzwerkangebot](Netzwerk.md).
Prüfe für neue Orte die zulässigen Spielarten in
[`DuelSettings.Modes`](../Core/Network/DuelSettings.cs), die beiden
Menübilder und die Referenzläufe in [DuelChecks.cs](../Checks/DuelChecks.cs).
[PracticeMenu.cs](../Game/PracticeMenu.cs) übernimmt beim Wechsel zu
**Üben** den Ort und die Variante aus der bisherigen Auswahl.
`Practice.Variants` ordnet der Grundkarte gegebenenfalls die Variante
mit Grabenabschnitten zu. `Somme.Maps` und `Somme.TrenchMaps`
bestimmen die regulären Gefechte und die Vergleichsreihen aus #30.
Das Heft verwendet für Übungsvarianten desselben Orts die Vorschau
der Grundkarte. [Longueval und Serre](../Core/PracticeMaps.cs)
verwenden `p` für einen Weg mit den normalen Straßenzeiten. Die
Mittellinien entstehen aus den benachbarten Wegfeldern. Bei Longueval
beschreibt `ClosePassage` für den Zeitvergleich eine neue Instanz,
bei Serre ergänzt `WithObjectives` die drei Grabenabschnitte.
Aufstellung, Schäden durch Übungsereignisse, Hinweise und Auswertung
gehören zur jeweiligen Aufgabe. In den Grundaufstellungen an der Somme
erzeugt `DeployPlatoons` drei vollständige Züge je Seite.
`Practice.Create` verwendet am Uschok-Pass den gewählten Index
in `CampaignMission.Winter` für Trupps, Wetter und Anfangszustand.
Die Regeln bleiben `BattleRules.FreePractice`. Es entsteht kein
`CampaignRun`. Dadurch bleiben Trupps an beiden Ausgängen steuerbar.
Die eigenständige Zielwahl lässt die unbewaffneten Lasttrupps aus.

In La Boisselle steht `C` für die Mitte des Großkraters. Halte den
gesamten Umriss in der Karte frei. Der Konstruktor weist Überschneidungen
mit anderen Geländezeichen, Zonenmitten oder Startplätzen zurück.
`r` legt eine begehbare neutrale Hausruine an, `#` ein stehendes Haus.
Die [Kernprüfung](../Checks/LaBoisselle.cs) zeigt, wie #55 einen
Grabenabschnitt, #56 eine Rasterlinie mit teilweise ausgelassenen
Feldern und #62 drei freie Trupps über das Szenariosystem aus #51
prüfen können. Die Testaufstellung ist kein Eintrag in `LessonBook`.

Das normale Szenario bleibt erhalten. `Scenario.WithObjectives` ersetzt
für die Grabenherrschaft die alten Zonen und legt auf freien Feldern
drei zusammenhängende Abschnitte an. Vor C in Pozières kommen die
beiden Trichter aus `Somme.PozieresForefield` hinzu. Sie belegen freie
Felder mit `O` und unterliegen damit den normalen Regeln für Deckung,
Ausstiegszeit und Geschütze. Die beiden Gartenbäume aus
`Somme.PozieresGardenTrees` belegen je ein Feld mit `T`. Diese Felder
sind gesperrt. [Defence.cs](../Core/Defence.cs) entscheidet anhand
der Schussrichtung, ob der nächste Stamm Deckung gibt. Ein neues
Geländemerkmal darf auf der Ausgangskarte nur ein freies Feld belegen.
Die Spaltenfolge der Abschnitte folgt jeweils
aufeinanderfolgenden Zeilen. Auch `Contest` in `PositionOrders.cs`
verwendet diese Reihenfolge. Prüfe bei anderen Formen alle Wege, die
Zugänge der beiden Seiten und die Konturen aus jeder Kamerarichtung.

- `Zone.Contains` und `Sites` definieren die Wertungsfläche. Ein Warteplatz
  daneben zählt nicht. Kontrollgräben bleiben von Heimatlinien, deren
  Reichweitenberechnung, Bunkern und automatischer Verteilung getrennt.
- `UpdateControl` wertet nach der Bewegung und den Verlusten aus.
  Zehn Sekunden exklusive Präsenz entsprechen 40 Schritten. Leerstand
  oder Gegnerkontakt löschen den Fortschritt. Der Eigentümer bleibt bis
  zur Übernahme bestehen. Erst beide Seiten werten, dann über den Sieg
  entscheiden. Beim HQ-Schutz sowohl Zielprüfung als auch Schaden testen.
- Ermittle die Anzahl der Anzeigen über `Zones.Count`. Bei einem neuen
  Modus gehören Lobby, Einweisung, Zielknöpfe, Minikarte, Ergebnis,
  Rückkehr und Neustart zusammen. In der freien Übung führt ein Spieler
  beide Seiten ohne Gegner-KI und Siegwertung. Die Startseite gehört zur
  Sitzung. Die Simulation stellt auf jeder Seite drei Züge auf. Beim
  Wechsel bleiben Sicht, Auswahlgruppen und Vorgaben seitengebunden.
- Die Spielkarten sind verdichtet. Ergänze neue Orts- und Zeitangaben
  samt Fundstelle und Unsicherheiten im Schlachtdossier. Dokumentiere
  Herkunft und Weitergaberechte neuer Assets. Vorschauen lassen sich
  direkt mit dem Spiel erzeugen.

## Kampagne, Front und Ton

[Campaign.cs](../Core/Campaign.cs) legt die Missionen fest. Die Wertung
läuft in `Battle.Advance`. [MovingFront.cs](../Core/MovingFront.cs) zählt
Besitzzeiten in Spielschritten. Die öffentliche Momentaufnahme in
`BattleView.Front` versorgt Anzeige und Computergegner. Die Wegzeit der
[Vorschau](../Core/TravelPreview.cs) verwendet dieselben Wartezeiten wie
die Zielwahl. Beim Testen führt `--sommetest` im Spiel alle fünf Missionen
mit Eingaben im Fenster durch. Die Ton- und Kampagnentests schreiben nur
in eigene Testdateien.

`CampaignProgress` liest beim Start und vor dem Speichern die Sternedatei.
Fehlende Kapitel sind erlaubt. Vorhandene Bestwerte bleiben erhalten.
Ein Lesefehler sperrt das Schreiben für die betroffene Kampagne bis zum
nächsten Start. Vor dem erneuten Lesen zum Speichern öffnet das Spiel
eine leere Begleitdatei mit der Endung `.lock` exklusiv. Die Sperre gilt
bis zum Abschluss des Schreibens und endet auch bei einem Prozessabbruch.
`AtomicFile.Write` schreibt in dasselbe Verzeichnis und tauscht die Datei
erst nach dem Leeren des Schreibpuffers aus.
`--gefechtstest` prüft alle drei Kampagnen mit eigenen temporären Dateien.

### Nimy und veränderliche Übergänge

[Die Karte](../Core/Nimy.cs) enthält im statischen `Scenario.Board` alle
möglichen Brückenfelder. `Battle.RefreshBoard` übernimmt nach jedem Wechsel
die offenen Wege und die verbliebenen Häuser. Vorschau, KI und Anzeige
verwenden `BattleView.Board` und `BattleView.Bridges` derselben Beobachtung.
Die Brückenleiste sendet `PlayerAction.Bridge` über `Session.Submit`.
Der Wert bezeichnet die Arbeit, die Option den Übergang von 0 bis 2.
`Battle.PreviewBridge` ermittelt den Empfänger und einen Arbeitsplatz.
Die Planung hält die Kennung fest. Bei der Ausführung prüft der Spielkern
Zugang und Brückenzustand erneut. Vor dem Sperren oder Sprengen prüft
er auch laufende Durchmärsche und den letzten offenen Weg.

Die drei neuen `Chapter`-Werte stehen hinter den bisherigen Einträgen.
`nimy-1914.cfg` verwendet dieselbe Sternespeicherung wie die anderen
Kampagnen. Nur die Einzelspielerkampagne schreibt Sterne.

In der [Brückenherrschaft](../Core/NimyBattle.cs) steuert `Rules.Score`
die Wertung ohne `CampaignRun`. Spielkern und Kopfzeile verwenden
`ScoringBridge` für die drei Übergänge. D bleibt ein angreifbares Ziel.
Die lokale `Session` unterstützt „Gleiche Lage“. Im Duell entfällt
der Computergegner. [Practice.Create](../Core/Practice.cs) übernimmt
für 0 bis 2 Aufstellung, Dunst und Brückenzustand des jeweiligen
Kapitels. Index 3 verwendet die neutralen Ziele der Brückenherrschaft.
Alle vier Aufstellungen lassen sich in der freien Übung ohne Wertung
und mit Seitenwechsel erkunden. Feuerwalze, Grabenübungen und Zugbuch
verwenden weiter ihren eigenen Katalog `FieldExercises.All`.

[PrepareNimy](../Core/NimyCampaign.cs) ordnet auf beiden Seiten die
Infanterie über `Enlist` dem nächsten Übergang zu. Alle Spielarten
verwenden dieselben drei Zugnummern, die Zugauswahl und die Marschtaktiken
der Somme. Pioniere bleiben frei. Nur der [Computergegner](../Core/NimyPlanner.cs)
löst beim ersten Planen die eigenen Startzüge für seine Posten auf.
F2 verändert die Zugzugehörigkeit nicht.

Im [Netzwerk](Netzwerk.md) ist Nimy Ort 7 mit den Spielarten 7 bis 10.
Angebote für den Kanal enthalten immer die Standardregeln und verwenden
seit der geänderten Startaufstellung die Angebotsversion 24.
Die Somme und der Uschok-Pass verwenden Version 25, Verdun weiterhin
Version 23. Kennungen, Befehlsformate und Verdun-Spielstände bleiben
unverändert.

- `dotnet run --project Checks -c Release -- --nimy` prüft Regeln,
  Befehle, beide Seiten, Zeitgrenzen und wiederholte Partien.
  Mit `--nimy-vergleich 96` spielen alle neun Stufenpaare jede Mission
  mit denselben Startwerten 1914 bis 2009. Die erste Stufe gehört
  Großbritannien, die zweite Deutschland. `--nimy-gefechte 96` wiederholt
  diesen Vergleich für die freie Brückenherrschaft.
- `dotnet run --project Checks -c Release -- --netzwerk` prüft auch
  Duelle mit Pionieraufträgen und das Ergebnis über eine lokale Verbindung.
  `godot --headless --path Game -- --netzwerktest --nimy` prüft im
  Debug-Build Einladung, Beitritt, Zugauswahl, Taktikwechsel und F8 von beiden Seiten.
- `godot --headless --path Game -- --nimytest` prüft Bedienung, Planung,
  Starts und Neustarts. `--gefechtstest` und `--startbildtest` prüfen
  zusätzlich Freischaltung, Kartenauswahl und Menübilder.
- Für `--nimytest --kanaltest` und die Bildprüfung im Startmenü die
  [Metal-Prüffassung](Gelaende.md#kanal-von-nimy) verwenden.

### Winterkarte und Missionsdaten

[Uschok.cs](../Core/Uschok.cs) liefert den gemeinsamen Kartensatz mit
drei Kontrollzonen und zwei Ausgängen. Der Modus benutzt den vorhandenen
zehnsekündigen Besitzwechsel und schützt die Hauptquartiere. `Rules.Score`
bleibt aus. Die Ausgänge sind Richtungsmarken. Ihre Felder zählen nur für
die beim Start registrierten Trupps in [WinterCampaign.cs](../Core/WinterCampaign.cs).
[WinterBriefing.cs](../Core/WinterBriefing.cs) enthält Ziele und Zeitgrenzen.
Die Kampagnen verwenden die Namen der `Chapter`-Einträge als
persistente Schlüssel und getrennte ConfigFile-Dateien.

- Die gerichteten Kanten des `Board` tragen die zehnfachen Schrittzeiten
  für die Wegsuche. Die unveränderte Heuristik unterschätzt die Restzeit.
  Die Passstraße kostet zwei Takte, der Pfad drei und tiefer Schnee fünf.
  Die diagonale Grundzeit wird mit 1,4 multipliziert und gerundet. Pro
  0,16 Spieleinheiten Anstieg kommt etwa ein Takt hinzu. Ein Takt
  entspricht 0,25 s. Der Trupp erreicht das erste Feld mit seinem nächsten
  freien Schritt. Die Schrittkosten bestimmen die Wartezeit bis zum nächsten.
- [Winter.cs](../Core/Winter.cs) prüft den Sichtstrahl 0,12 Spieleinheiten
  über beiden Feldmitten. Auf der längeren Achse zählt jeder ganzzahlige
  Zwischenpunkt, auf der kürzeren die nächstgelegene Feldmitte.
  Erst ein höherer Rücken verdeckt das Ziel. Liegt es mindestens 0,32
  Einheiten tiefer, kommen zwei Sichtfelder hinzu. Schussweite und
  indirektes Feuer folgen weiterhin den Waffendaten.
- Die Wetterphase ergibt sich aus ganzen Spielsekunden plus den drei
  niederwertigsten Bits des Startwerts, modulo 60. Die Sicht sinkt
  im Passangriff von Sekunde 28 bis vor 40 auf zwei Felder, beim Nachschub
  von 20 bis vor 38, im Rückzug von 12 bis vor 26. Pro Feld bleibt nur
  der letzte Abdruck für bis zu 32 Sekunden, während eines Schauers
  höchstens sechs. Beide Enden müssen für die beobachtende Seite sichtbar
  sein. Die Aufnahme enthält weder Besitzer noch Einheitenkennung.
- Die Belastung pro Schritt entspricht der Grundzeit einschließlich
  Steigung abzüglich eines Takts. Im Schauer kommt ein Punkt hinzu.
  Die Zusatzzeit für Erschöpfung und Traglast erhöht die Belastung
  nicht weiter. [Wegvorschau](../Core/TravelPreview.cs) und Simulation
  verwenden dieselbe Funktion. Stehende Trupps erholen sich ohne Feuer.
- [WinterPlanner.cs](../Core/WinterPlanner.cs) verwendet die Sicht der
  eigenen Seite, die eigenen Transporte und öffentliche Kontrollziele.
  Er plant auf Leicht, Normal und Schwer alle vier, zwei bzw. jede
  Sekunde neu. Auf Stufe 4 der eigenen Autonomie nimmt er ausschließlich
  freie Trupps an. Das gelernte Somme-Modell bleibt in der Winterkampagne
  ungebunden. Die Winterpartien gehen in keine Trainingsreihe ein.

Alle Faktoren und Schwellen sind Spielwerte. [Quellen](Karpatenwinter-1915.md)
und [Abnahme](Abnahme.md#karpatenwinter-1915) führen die Belege und Prüfbefehle.

### Räumliche Wiedergabe

[SpatialAudio.cs](../Game/SpatialAudio.cs) führt den `AudioListener3D`
über der Mitte des sichtbaren Spielfelds. Seine Achsen folgen der
Kamera, die Höhe folgt der orthografischen Zoomstufe. Für die Wiedergabe
nutzt jede örtliche Quelle einen `AudioStreamPlayer3D` mit einer
Monoaufnahme. Mehrere Ereignisse können gleichzeitig aus verschiedenen
Richtungen erklingen. [Soundscape.cs](../Game/Soundscape.cs) wertet nur
die Sicht der Spielseite aus. Eigene Artillerie ist beim Abschuss an
ihrer Position zu hören. Für Einschläge außerhalb der Sicht verwendet
`BattleView.BlastSounds` die eigenen Geschosse aus dem vorherigen
Spielschritt. Gegner, Treffer und Rauch bleiben dort verborgen.
Das Spiel gibt eine Explosion nur im Entstehungsschritt wieder.
Für einen gleichzeitig gemeldeten Treffer am
selben Ort spielt es keinen zweiten Klang ab. Bei vielen gleichzeitigen
Ereignissen haben nahe Quellen Vorrang. Bis zu acht Explosionen können
gleichzeitig ausklingen.

[SoundBank.cs](../Game/SoundBank.cs) mischt die Reihenfolge der Varianten einer Gruppe
und vermeidet direkte Wiederholungen auch am Ende eines Durchlaufs.
Jede der zehn Spuren hat einen eigenen Audiobus. Die Lautstärke wird nach
der Entfernungsdämpfung angewendet. Der Spitzenbegrenzer liegt am Ausgang.
Zwei Stereospieler blenden die Klavierstücke über zwei Sekunden ineinander.
Die sechs Schrittgruppen teilen sich einen Regler. [GroundEffects.cs](../Game/GroundEffects.cs)
ordnet Gelände, begehbare Bohlen, Wetter und bekannte Schäden dem gleichen
Material für Schritte, Erdauswurf und Einschlag zu. Wasser nutzt für
Schritte den Schlammklang, Kreide den normalen Schritt auf offenem Boden.
Außer Sicht bleibt der Einschlag akustisch neutral. [atmosphere.py](../art/atmosphere.py)
mischt Knall und Material vorab. Die Geräuschbänder für die Bearbeitung
liegen lokal unter `build/klang`. Der Export nutzt nur die fertigen Dateien.
`Front.ogg` spielt über den Bus für Gefechtsgeräusche fünf ferne Schüsse
in 31 Sekunden. Dazwischen und am Schleifenübergang ist die Spur still.
Die Musik orientiert sich an eigenen Angriffsaufträgen, sichtbaren Treffern und
umkämpften Zielen. Rufe und Pfiffe senken die Hintergrundlautstärke kurz ab.

MG, Artillerie und die Gewehre an der Westfront und am Uschok-Pass
verwenden je nach Modell ein eigenes synthetisches Geräusch
auf dem Bus für Gefechtsgeräusche. `python3 art/reports.py` erzeugt die
15 Monodateien ohne externe Aufnahmen. [Soundscape.cs](../Game/Soundscape.cs)
nimmt die Schussposition nur aus den eigenen und den aufgeklärten Einheiten.
Bei verdecktem MG bleibt der unbestimmte Trefferklang am sichtbaren Ziel.
Für das Granatpfeifen verwendet `Flybys` nur die bereits in `BattleView.Shots`
sichtbaren, sinkenden Geschosse. Ein Vorbeiflug einer Kugel setzt eine
sichtbare Leuchtspur und eine nahe Passage am Hörpunkt voraus. Bei
Kameragröße 22 und darüber oder auf der taktischen Karte entfallen beide
Geräusche. Im Gefecht bleiben zwei der fünf Tonquellen für Abschüsse frei.

Die nächste betroffene Einheit bestätigt einen geänderten Befehl. Bei
einem Zugauftrag spricht der Zug. Bewegungsziele, Vorrücken,
Patrouille, Rückzug und der Weg zur Deckung oder zur Zone nutzen die
Bewegungsrufe. Die übrigen Befehle nutzen Bestätigungen. `Scenario.Ensign`
wählt die Sprache auch in der Hörprobe. Deutschland und Österreich-Ungarn
verwenden sechs Bewegungsrufe und fünf Bestätigungen auf Deutsch.
Französisch, Englisch und Russisch haben je zwei Aufnahmen pro Gruppe.
Die australische Seite hat zwei eigene Bestätigungen und teilt die
englischen Bewegungsrufe mit der britischen Seite. Alle Stimmen sind
vorhandene, frei lizenzierte Aufnahmen.
Beide Spuren teilen sich die Sprechpause, damit sie sich nicht überlagern.
Beim ersten Laden eines älteren Profils übernimmt `Move` den Pegel
und den Schalter von `Order`.

Die fertigen [Aufnahmen](../Game/Workshop/Ton) liegen im Projekt.
Für die optionale Neuerstellung verwendet [art/ton.py](../art/ton.py)
Python mit NumPy, SciPy und SoundFile. Der [Sprachschnitt](../art/stimmen.py)
benötigt zusätzlich FFmpeg. Er beschleunigt die fünf deutschen Bestätigungen der
Hörprobe mit WSOLA um 30 Prozent bei gleicher Tonhöhe. Die Bewegungsrufe
behalten ihr ursprüngliches Tempo. `python3 art/ton.py --fetch`
lädt fehlende Quelldateien nach `build/klang` und vergleicht die
SHA-256-Werte mit der [Liste](../art/tonquellen.csv) vor dem Schnitt.
Danach Godot importieren und die neuen Dateien einschließlich der
Importeinstellungen prüfen. Die [Quellen und Rechte](../Game/Tonquellen.txt)
werden im Lizenzfenster mitgeliefert.

[SpatialAudio.cs](../Game/SpatialAudio.cs) erzeugt für die Doppeldecker
eine eigene zweisekündige Monoschleife aus Sinusschwingungen. Die Tonhöhe
folgt dem Gashebel. Der Regler für Gefechtsgeräusche gilt auch für Motoren.
Ein gegnerisches Flugzeug hat nur während des Sichtkontakts eine Tonquelle.

Mit `--sommetest` misst [AudioCheck.cs](../Game/AudioCheck.cs) beide Kanäle
im Spiel, prüft Kameradrehung, Draufsicht, Zoom, Pegel, Pause und die
Überblendung. Bei zusätzlichem `--hoerprobe` und `--aufnahme=<Ordner>`
schreibt das Spiel `Raumklang.wav` aus seinem eigenen Ausgang in den
vorhandenen Ordner. Dafür braucht es ein Stereogerät und ein Spielfenster.

## Prüfen auf macOS

`./pruefen.sh` baut das Spiel in Debug und führt die Release-Prüfungen
mit `--mit-spielen` aus. Das verbindet den Standardlauf mit Startwert 1916
und `--spiele`. Für gezielte Prüfungen verwende etwa `--befehlsfolgen`,
`--uebungsheft` oder `--zuege`. `--netzwerk` prüft zusätzlich echte Verbindungen.

Nach Änderungen an [SelfPlay.cs](../Checks/SelfPlay.cs) prüft
`python Training/test_series.py -v` mit der [Trainingsumgebung](KI-Training.md)
die Datenübergabe an Python, die Auswertung und die Wiederaufnahme einer Serie.

Die [Abnahme](Abnahme.md) hält Messwerte, Auflösungen und Grenzen fest.
Aus dem Projektstamm mit Godot 4.8 .NET, passenden Exportvorlagen und SDK 10
lassen sich die folgenden Prüfungen reproduzieren. `godot` steht dabei für
die ausführbare Datei der .NET-Ausgabe.

```sh
./pruefen.sh
checks=Checks/bin/Release/net10.0/Checks.dll
dotnet "$checks" --marsch
dotnet "$checks" --marschkontakt > build/marschkontakt.csv
dotnet "$checks" --zugtaktik > build/zugtaktik.csv
dotnet "$checks" --zugtaktik --entscheidungen > build/zugentscheidungen.jsonl
dotnet "$checks" --zugtaktik --sprungwechsel > build/sprungwechsel.csv
dotnet "$checks" --zugtaktik --sprungwechsel --entscheidungen > build/sprungwechsel.jsonl
dotnet "$checks" --grabenangriff
dotnet "$checks" --sommetest
dotnet "$checks" --serre
dotnet "$checks" --serre-einsatz > build/serre-einsatz.csv
dotnet "$checks" --serre-serie > build/serre.csv
dotnet "$checks" --zielwahl
dotnet "$checks" --spielserie 10008
dotnet "$checks" --uebungslauf 10008 Normal
dotnet "$checks" --kasernen
dotnet "$checks" --wechsel 12
dotnet "$checks" --liga 10
dotnet "$checks" --spiegel 40
dotnet "$checks" --autonomie 20
dotnet "$checks" --eingriffe 10
godot --headless --path Game --import
python3 build.py macos
app="$PWD/build/Redoubt.app/Contents/MacOS/Redoubt"
"$app" --headless -- --pakettest
python3 Checks/godot_memory.py "$app"
"$app" --windowed -- --beendentest --fensterstart --menue --wechsel
"$app" --fullscreen -- --beendentest --menue
"$app" --fullscreen -- --beendentest
"$app" --fullscreen -- --beendentest --uebung
"$app" --fullscreen -- --beendentest --uebung --pozieres
"$app" --windowed -- --beendentest --fensterstart --uebung
ausgabe="$HOME/Library/Containers/org.redoubt.game/Data/Pruefungen"
mkdir -p "$ausgabe/abnahme" "$ausgabe/bilder" "$ausgabe/ausfahrten" "$ausgabe/effekte"
"$app" --windowed -- --startbildtest --fensterstart --klein --aufnahme="$ausgabe/abnahme"
"$app" --windowed -- --startbildtest --fensterstart --randlos=1600x900
"$app" --fullscreen -- --startbildtest --aufnahme="$ausgabe/bilder"
"$app" --windowed -- --sommetest --fensterstart --klein --aufnahme="$ausgabe/abnahme"
"$app" --fullscreen -- --freie-uebung --klein --aufnahme="$ausgabe/abnahme"
"$app" --fullscreen -- --bedienung --klein --aufnahme="$ausgabe/abnahme"
"$app" --fullscreen -- --bedienung --aufnahme="$ausgabe/bilder"
"$app" --fullscreen -- --spiele --klein --aufnahme="$ausgabe/abnahme"
"$app" --fullscreen -- --abnahme --klein --aufnahme="$ausgabe/abnahme"
"$app" --fullscreen -- --abnahme --macbook --kompakt
"$app" --fullscreen -- --abnahme --bestzeit-pruefen
"$app" --fullscreen -- --benchmark --macbook --kompakt --graeben --aufnahme="$ausgabe/bilder"
"$app" --fullscreen -- --benchmark --macbook --kompakt --front
"$app" --fullscreen -- --benchmark --macbook --kompakt --produktion --aufnahme="$ausgabe/ausfahrten"
"$app" --disable-vsync --fullscreen -- --benchmark --macbook --kompakt --front --vergleich --zuege
"$app" --disable-vsync --fullscreen -- --benchmark --macbook --kompakt --front --vergleich --zuege --pozieres
"$app" --fullscreen -- --benchmark --graeben --zoomfahrt --aufnahme="$ausgabe/bilder"
"$app" --fullscreen -- --anzeigetest --aufnahme="$ausgabe/abnahme"
python3 -B -m unittest Checks/test_front.py Checks/test_verdun_frames.py
python3 -B docs/front.py build/Redoubt.app --nativ 3456x2168 > build/front.csv
python3 -B docs/front.py build/Redoubt.app --profil --laeufe 1 > build/profil.csv
```

Der Standardlauf enthält auch die Marsch- und Grabenprüfungen. Der
Einzelaufruf `--grabenangriff` prüft elf statt zwei Abbruchzeitpunkte
im freien Üben. Er nennt je Aufstellung die Ankunft, die Verluste und
die Zahl der Trupps im Graben. Bei geführten Angriffen nennt er den
Zeitpunkt des Rückzugs und die Zahl der Heimkehrer.

Der Standardlauf prüft die Regelvarianten auf sieben Karten und die festen Regeln in Nimy. Das frühere zeitbegrenzte
Punktespiel dient noch als Vergleichstest. Mit
`dotnet run --project Checks -- 1916 Schwer Gold` wählst du dafür
Startwert, Gegnerprofil und Seite. `--uebungsheft` prüft die vorbereiteten
Aufgaben, `--uebungslauf` liefert eine JSON-Zeile je Startseite
derselben Variante. Siehe auch [Szenarien und Datenaufteilung](#eine-aufgabe-ins-übungsheft-aufnehmen).

`--bedienung` führt vom Hauptmenü durch die Einstiegsübung und beide
Gefechtsarten. Der Test sendet Eingaben an den Viewport, liest nach dem
Zeichnen die Hinweise und prüft parallel Auswahl, Aufträge und Uhr.
`--spiele` vergleicht in Serre die Übersicht mit Zoom 10. Für die
Aufnahmen in Graustufen verwendet die App denselben Bildpuffer wie für
die Farbaufnahme und setzt die Sättigung auf null. Mit `--spieltest=…`
schreibt die Grabenherrschaft zusätzlich [lokale Protokolle](Spieltest.md).

Bei der Übergabe einer neuen Ressource an Godot 4.8 kann der native
Aufruf nur noch den Zeiger sehen. Falls das C#-Objekt sonst keinen
Besitzer mehr hat, halte es mit `GC.KeepAlive` unmittelbar nach der
Übergabe bis zum Ende des Aufrufs am Leben. Der Speichertest startet
den Pakettest mit häufigen Speicherbereinigungen und wertet die gesamte
Prozessausgabe aus. Ein Godot-Fehler lässt ihn auch bei Exitcode 0
scheitern. Für den zweiten Durchlauf mit allen freien Übungen verwende
`python3 Checks/godot_memory.py "$testapp" --practice` mit der
[fensterlosen Metal-Testvorlage](Abnahme.md#messung-wiederholen).

F11, die Godot-Kürzel und die Größenwahl verwenden `RequestDisplay`.
Unter macOS wechselt das native Fenster seinen Stil bereits am Anfang
der Animation. Nach dem direkten Aufruf von `toggleFullScreen:` bestätigt
Godot den Modus erst am Ende. Bis dahin merkt sich Redoubt die letzte
Anforderung. `--anzeigetest` kehrt die Richtung während des Wechsels
aus beiden Ausgangsmodi um und prüft anschließend die Pause im Gefecht.

Der reguläre Vollbildtest erwartet die native sichere Fläche. Zeigt
macOS eine abweichende Bildfläche an, prüft `--vollbild=BreitexHöhe`
die ausdrücklich angegebene Größe im Vollbildmodus. Für einen reinen
Größenvergleich startet etwa `--fensterstart --randlos=3456x2168` ein
randloses Fenster. Die Ausgabe `ANZEIGE` nennt Modus, tatsächliche
Pixelmaße und Wartezeit. Die Fensteraufnahme getrennt vom Vollbild ausweisen.

`--beendentest` klickt in der Pause auf „Beenden“, mit `--menue` im
Hauptmenü. Mit `--wechsel` klickt er während des Wechsels ins Vollbild.
Mit `--uebung` lässt der Test in der freien Übung fünf
zusätzliche Züge ausbilden. Acht eigene Züge mit 104 Trupps greifen an.
Erst nach Feindkontakt öffnet der Test die Pause.
Prüfe im macOS-Vollbild die Meldung
`VOLLBILD VERLASSEN`, den Exitcode 0 und die Rückkehr zum Schreibtisch.
Der Prozess kann bereits beendet sein, während macOS das letzte Bild
noch in einem eigenen Vollbildbereich anzeigt.

`--kasernen` setzt im isolierten Aufbau `Drill` mit drei freien Starttrupps
und unbegrenztem Nachschub fertige Kasernen jeweils ein oder zwei Felder
vor die eigene Linie sowie in die Baubereiche der Kartenziele. Der Test
bildet an jedem Standort je einen Zug mit fünf und mit zehn
Infanterietrupps aus. Er prüft die abgeschlossene Ausbildung, Zugbindung
und getrennte Halteplätze.

`--wechsel 12` löst in 96 Durchläufen gemischte Befehle und Stufenwechsel
aus. Die Startwerte beginnen bei 810. Jeder Lauf endet nach höchstens
300 Spielsekunden. Prüfe bei einem Fehler die protokollierte Seite, den
Startwert, Schritt und die letzte Eingabe. Übernimm gefundene Grenzfälle
als kleine, gezielte Tests in die Standardprüfung.

`--eroeffnungen` vergleicht eine Seite mit der klassischen KI gleicher Stufe.
Mit [`--alle-varianten`](KI-Training.md#prüfung-je-kombination) spielt jede
der vier Regelvarianten auf denselben Startwerten. Prüfe mit
`Checks/eroeffnungen.py` die Vollständigkeit und die Mindestquote
für jede der 96 Kombinationen. Für die isolierte Zielwahl in
`--selfplay` und `--regelvergleich` behalten beide Seiten die bisherige
Eröffnung. Ein sofortiger HQ-Vorstoß kann jede freie Zielwahl überspringen.

`--balance` stellt unter Standardregeln identische und benachbarte
Stufen in beiden Seitenzuweisungen gegenüber. Die [Auswertung](../Checks/balance.py)
prüft die Siegquoten je Ort und Modus, bei `--alle-varianten` zusätzlich
für jeden Regelsatz getrennt. Die [Messreihe](KI-Balance.md) enthält
die Aufrufe, Startwerte und Grenzen des Vergleichs.

`--liga` stellt verschiedene Gegnerprofile auf beiden Seiten gegenüber.
`--spiegel` vergleicht identische Profile auf den Grabenvarianten aus Sicht
der Alliierten. `--autonomie` spielt jedes Gegnerprofil gegen eine
fest vorgegebene Spielereröffnung auf beiden Seiten. Die Bilanz bezieht
sich dabei auf den Computergegner. Der Spielertest bestellt in einer
Kaserne zwei Züge mit je acht Trupps und löst die Züge nach
der Ausbildung für die Bewegung auf Stufe 4 auf. Die Zahl gibt
jeweils die Anzahl der Startwerte ab 1916 an. Die gezeigten Aufrufe
`--liga 10`, `--spiegel 40` und `--autonomie 20` spielen je 240 Partien.
Die Grenze von 15 Minuten gehört ausschließlich zur Diagnose. Der
ältere kleine Test in `Checks/Planner.cs` bildet die neuen Spielmodi
nicht ab. Vergleiche geänderte KI daher mit der echten `Battle`.

`--eingriffe` prüft alle vier Vorgaben mit zwei festen Befehlsfolgen je
Startwert, Ort, Seite und Gegner. Erfasst werden die erste Einnahme und
die erste eigene in Schritten, Besitzwechsel, bestätigte und versuchte
Aufträge sowie Punkte je Abschnitt. Für [interaktive Protokolle](Spieltest.md)
ist die Quelle getrennt auszuwerten.

Bei Grafikänderungen beide Orte mit und ohne `--graeben` messen.
`--pozieres` wählt den zweiten Ort. Nutze getrennte Bildverzeichnisse.
Kontrolliere die Nahaufnahme, die übliche Spielhöhe 10, die Übersicht und
eine bewegte Szene. Die Kamera zoomt orthografisch. Detailstufen folgen
der Kameragröße. Behalte beim Ändern der Bodenkacheln die Diagonale von
`FloorAt` bei und prüfe an den Rändern die Beleuchtung beider Nachbarn.
Erzeuge Bodenspuren immer aus zwei aufeinanderfolgenden Ansichten derselben
Seite. Prüfe in `CheckTrails` in [Benchmark.cs](../Game/Benchmark.cs)
auch den Verlust des Sichtkontakts.

[FieldViewport.cs](../Game/FieldViewport.cs) beschränkt die 3D-Ausgabe
im laufenden Spiel auf `RenderArea` mit einem Rand für Umgebungsverdeckung
und Kantenglättung. Das Gelände reicht hinter die getrennten Felder der
Kopfzeile und die einklappbare Seitenleiste. Die Kamera im `SubViewport`
teilt sich die Welt mit der Fensterkamera. Bei orthografischer Projektion
bleibt die Höhe pro physischem Pixel gleich. Der Versatz der Bildmitten
verschiebt die Kamera entlang ihrer lokalen Achsen. Das Fenster zeichnet
die Textur in den Ausschnitt und darüber die Bedienelemente. Eingaben,
Truppmarkierungen, Sichtmaske und Detailstufen verwenden weiterhin
die Projektion des ganzen Fensters.

Bei der nativen Kontrolle (`--nativ-3d`) richtet sich die Randbreite nach dem
Radius im [WorldEnvironment](../Game/Main.cs) und der kleinsten
orthografischen Größe im jeweiligen Zoombereich ab 5, 10 und 20.
Für die Kantenglättung kommen 21 physische Pixel hinzu. Dadurch bleiben
die Puffer beim Schwenken und innerhalb eines Zoombereichs gleich groß.
Bei der nativen Kontrolle unter Zoom 5, bei Pause, auf der taktischen Karte, bei ausgeblendeter
Oberfläche oder während eines Fensterwechsels übernimmt die Fensterkamera.
Prüfe bei Änderungen an den Leisten auch `RenderArea`, `InField` und die
Bedingungen für den Ausschnitt.

Mit 30, 40 oder 60 FPS bleibt der Ausschnitt über die Zoomstufen hinweg
gleich groß. Ein Rand von 48 Ausgabepixeln schützt die untere Kante.
Die interne Breite folgt der kleineren Vorgabe von Fenster und
[Lastregelung](../Game/FieldQuality.cs). Für die Höhe gilt das
Seitenverhältnis der ganzzahlig gerundeten logischen Fensterfläche,
die Godot auch für Klicks und Zielmarken verwendet. Dadurch bleibt die
Projektion an den Rändern selbst bei gebrochener Skalierung deckungsgleich.

Die Regelung wertet jeweils acht gültige GPU-Zeiten des Spielfelds aus.
Oberhalb von 72 % des Bildbudgets blendet sie entfernte Halme und
Steine mit ihren Schatten früher aus. In Verdun verwendet sie ab Zoom 38
größere Kacheln mit jedem zweiten Höhenpunkt und ohne eigenen
Schattenwurf. Die Normalen stammen aus dem feinen Raster. Einschläge
erneuern in beiden Netzen nur die betroffenen Kacheln samt Rand.
Bleibt die Last hoch, fällt die Auflösung in Zwölfteln bis auf 8/12.
Nach einem Wechsel überspringt die Regelung fünf verzögerte GPU-Werte.
Sobald die ruhende Verdun-Übersicht erstmals beide Beleuchtungsbilder
mischt, beginnt ein neues Messfenster. So senken die einmaligen Kosten
der beiden Aufnahmen die Auflösung einer danach günstigen Ansicht
nicht. Die Frontmessung protokolliert diese Bilder weiterhin.
Während die vorberechnete Übersicht bei festem Winkel und Zoom aktiv
ist, wechselt die Darstellung erst oberhalb von 84 % zur vereinfachten
Geometrie. Ein früherer Wechsel würde auch den günstigen Hintergrund
verwerfen. Bei reduzierten Details sinken in Verdun die einzelnen
Erdschollen am Trichterrand zwischen 60 und 90 Feldern Bildhöhe in den
Boden. Die Trichter samt Wall und Wassermulde bleiben im Geländenetz.
Der gerichtete Schattenwurf läuft zwischen 70 und 90 Feldern Bildhöhe
weich aus. Die Verschattung durch benachbarte Flächen bleibt erhalten.
Der Spielzoom und die native Kontrolle behalten die gerichteten Schatten.
Erst zwölf Messfenster unter 42 % bei gleichbleibendem Winkel und Zoom
geben wieder eine Stufe frei. Das Spieltempo bestimmt weiter `Session`.

Bei voller Detailstufe übernimmt [Overview.cs](../Game/Overview.cs) in Verdun ab Kameragröße 90
die ruhende Gesamtansicht bei trockenem, klarem Wetter. Nach drei ruhigen
Bildern zeichnen zwei zusätzliche Kameras einmalig die Landschaft im
Wolkenschatten und im Sonnenlicht. Beide verwenden das vollständige
Geländenetz, dieselbe Projektion, Pixelzahl und Kantenglättung wie das
Spielfeld. Das Relief liefert hier Höhe und Wasserfläche. Der
[Shader](../Game/Overview.gdshader) berechnet die wandernden
Wolkenschatten und die Wasserreflexe in jedem Bild. Bei Bewegung,
Seitenwechsel oder geänderten Anzeigeeinstellungen verwirft der Renderer
die bisherige Projektion.

Registriere feste Geländeteile mit `RegisterRegion`. Ebene 1 bleibt der
laufenden Szene vorbehalten. Die Aufnahmen auf den Ebenen 2 und 4 dürfen
keine Trupps oder Effekte enthalten. Das unveränderliche Hinterland
liegt auf beiden Aufnahmeebenen. Die Randmaske verhindert, dass die
Neuzeichnung der letzten Spielzelle den Hintergrund ausblendet.
Markiere für neue bewegliche Objekte
auch ihre sichtbaren Schatten, Flugbahnen und Nachwirkungen in `Refresh`.
Verwende dazu die gefilterte `BattleView` und die tatsächlich gezeigten
Modelle. Die Markierung steuert nur die Darstellung. Prüfe beide Seiten
mit `--verdun --front --vergleich --uebersicht --feldtest` im Benchmark.
`--alles-3d` schaltet die Wiederverwendung des Hintergrunds für die
Gegenprobe ab und lässt den 3D-Ausschnitt bestehen.

Bei ruhender Kamera berechnet [GroundRelief.cs](../Game/GroundRelief.cs)
nach zwölf Bildern (bei reduzierten Details nach 40 Bildern) die Helligkeiten beider Bodentexturen, die feine
Erdstruktur und die Geländehöhe einmal für den aktuellen Bildausschnitt.
Die Kacheln teilen sich das vorhandene Geländenetz und eine RGBA16F-Textur
in voller Auflösung der aktiven Kamera. Bei 3456 × 2168 braucht die
Textur rund 57 MiB, bei 3236 × 2028 rund 50 MiB.
Die Farbtexturen, Wolken, Pfützen und Spuren bleiben dynamisch. Prüfe
beim Vergleich besonders steile Kraterränder und Grabenseiten. Beim
Schwenk liefert der Abstand zur Aufnahmekamera entlang ihrer beiden
Bildachsen die Verschiebung der Textur. Neu aufgedeckte Streifen und
Punkte mit abweichender Höhe berechnet [Ground.gdshader](../Game/Ground.gdshader)
direkt. Bei Drehung, Zoom, Seiten- und Wetterwechsel, MSAA, ungültiger
Projektion oder über 80 MiB Texturgröße entfällt die Wiederverwendung.
Der Uschok-Pass verwendet durchgehend den eigenen Schneeshader.

Bei Änderungen am Relief die Achsen, Ausgangshöhen, Datierung, Rechte
und die Überhöhung wie in den [Somme-Profilen](Hoehenprofile.md)
belegen. Der Kernlauf prüft die Stützpunkte, die Zwischenwerte und
beide Spielmodi. [ReliefCheck.cs](../Game/ReliefCheck.cs) prüft in
`--benchmark` die Projektion aller Feldmitten, Bauecken und Ufer.
Mit `--aufnahme` entstehen zusätzlich drei Ansichten der Schlucht bzw.
der Dorfstraße aus einer zweiten Kamerarichtung.

`--benchmark --landschaft` prüft die importierten Modelle, die
Höhen aller platzierten Gräser bei Windstille und in beiden Auslenkungen sowie die Projektion der Karte.
Mit `--aufnahme` speichert der Test zusätzlich Nahansichten von Baum,
Trichter, Böschung und Infanterie auf der Wiese sowie die Umgebung
bei Zoom 5. Für die zweite Karte `--pozieres` ergänzen.

Für [`--front`](../Game/FrontCheck.cs) bildet jede Seite zusätzlich zu
drei Bodentrupps zwei Züge mit je zehn Trupps aus. `--frontaufstellung`
prüft die [Aufstellung](../Checks/FrontDeployment.cs) mit insgesamt
46 Trupps in Beaumont-Hamel und Pozières ohne Grafik. Die Messung folgt dem ersten
umkämpften Abschnitt und protokolliert die Bildzeiten für 480 Bilder.
Erfasst werden auch die Anzahl der gleichzeitig sichtbaren Trupps und
die Bildzeiten beim Fortschalten der Simulation. Mit `--aufnahme` entstehen
eine Spielansicht und eine Nahaufnahme ohne Bedienleiste.

## Hauptquartier und Kartenraster

`H` bzw. `Q` ist der Anker des Gebäudes. Drei benachbarte `h` bzw. `q`
vervollständigen ein Quadrat. Für kleine Testkarten bleibt ein einzelner
Anker gültig. [Footprint](../Core/Footprint.cs) beschreibt die gesamte
Fläche eines Gebäudes. Verwende `Occupies` für Zellabfragen, `Nearest`
für Abstände und `OccupiedCells` für gesperrte Wege und freie Bauplätze.
Entferne ein zerstörtes Gebäude nur einmal. Die Renderer setzen Gebäude
und Trümmer in die Mitte der Fläche. [HQ-Prüfungen](../Checks/Headquarters.cs)
und [Grabenabstände](../Checks/Trenches.cs) laufen im Standardtest.

## Modelle und Texturen aus Blender erneuern

Modelliere und rendere jedes neue Spielobjekt in Blender. Die
Blender-Quellen und die fertigen [Grafikdateien](../Game/Workshop) gehören zum Projekt.
[workshop.py](../art/workshop.py) zeigt, wie die Skripte Urheberschaft und
[Lizenzwahl](../THIRD_PARTY_NOTICES.md#blender-skripte) im SPDX-Kopf angeben.
Die eigenen Grafikdateien bleiben unter MIT.

Der normale Export braucht kein Blender. Für Änderungen an den
[Modellen oder Oberflächen](Gelaende.md#modelle-und-oberflächen-aus-blender)
im Projektstamm das jeweilige Skript starten (getestet mit Blender 5.3.1).

```sh
blender --background --factory-startup --python-exit-code 1 --python art/workshop.py
blender --background --factory-startup --python-exit-code 1 --python art/service.py
blender --background --factory-startup --python-exit-code 1 --python art/drill.py
blender --background --factory-startup --python-exit-code 1 --python art/effects.py
blender --background --factory-startup --python-exit-code 1 --python art/scenery.py
blender --background --factory-startup --python-exit-code 1 --python art/ordnance.py
blender --background --factory-startup --python-exit-code 1 --python art/works.py
blender --background --factory-startup --python-exit-code 1 --python art/landscape.py
blender --background --factory-startup --python-exit-code 1 --python art/nimy.py
blender --background --factory-startup --python-exit-code 1 --python art/nimy_troops.py
blender --background --factory-startup --python-exit-code 1 --python art/nimy_menu.py
blender --background --factory-startup --python-exit-code 1 --python art/lochnagar.py
blender --background --factory-startup --python-exit-code 1 --python art/copse.py
blender --background --factory-startup --python-exit-code 1 --python art/bake.py
blender --background --factory-startup --python-exit-code 1 --python art/render.py -- Works Models Scenery Ordnance Landscape Lochnagar Copse Service Dressing Effects
```

[render.py](../art/render.py) lädt die angegebenen GLB-Dateien und rendert
alle Varianten mit Cycles unter `build/blender/`. Die Übersicht zeigt Formen
und Grundfarben. Jede Form füllt ihr eigenes Bildfeld. Prüfe Maßstab,
Flaggenfarben, Schatten und Bewegung anschließend in Godot.

[service.py](../art/service.py) erzeugt für `Service.glb` in drei
Detailstufen die sechs Uniformvarianten, Tasche, Armbinde und die
Requisite des Bezugstrupps. `--benchmark --ausstattung` zeigt die Varianten
beider Seiten. Bei `--front --vergleich --zuege` bleibt die Zugführung
erhalten. Jede Seite erhält anstelle eines Infanterietrupps einen
Sanitäter und schickt beide Züge nach B.

In `Effects.glb` folgen die drei Bajonettmodelle der Animation der
getragenen Requisite. Der Schlüssel für den Oberkörper enthält den
sichtbaren Zustand. Ein sichtbarer Kontakt zeigt dieselbe Geometrie,
sein Auftrag und seine manuelle Einstellung bleiben verborgen.

Für jede Explosion wählt der Spielkern beim Einschlag einmalig
`Explosion.Variant` über einen getrennten Zufallsgenerator. Beide
Ansichten verwenden denselben Wert. Die UV-Koordinaten der 40
Explosionsmodelle kodieren die Bewegungsschicht und die Phasenverschiebung.
Der horizontale Radius ist auf eins normiert. `Troops.BurstSize` gibt
ihn in Feldern vor. Die Uhr der Simulation bestimmt auch die Animation.
Prüfe mit `--benchmark --effekte` beide Seiten, die drei Detailstufen
der Infanterie und die beiden der Explosionen. Mit
`--aufnahme="$ausgabe/effekte"` speichert die App Vergleichsbilder.
Mit `--effektfilm` kommen 330 Bilder bei 24 Bildern pro Sekunde hinzu.

Für die Figuren auf beiden Karten prüft `--benchmark --effekte` auch
Haltung, Blick, Atmung, Rückstoß und die Rückkehr aus Haus und Unterstand.
Wiederhole den Test mit `--pozieres`. `Troops.SoldierPose` merkt sich die
zuletzt an Körper und Gelenke übertragenen Werte. Feld und Fenster
verwenden dieselben Knoten. Führe Änderungen an ihnen über diesen
gemeinsamen Pfad aus. Nach einem Meshwechsel oder beim Wiedererscheinen
schreibt er die Pose samt Handziel vollständig neu. Bei angelegter Waffe
hält die Figur den Atem an. Beim Absetzen setzt die Atmung weich wieder ein.
Nur der Test liest zum Vergleich die Shaderwerte aus Godot zurück.

[SquadMotion.cs](../Game/SquadMotion.cs) wertet neue Ansichten aus
`BattleView` aus. Die [Stützstellen](../Game/Workshop/DrillClips.cs)
entstehen zusammen mit `Dressing.glb` aus [drill.py](../art/drill.py).
Das Vorzeichen von `gesture.w` unterscheidet die freie Hand vom
beidhändigen Verbinden. Prüfe neue Gesten mit
[`--hangtest --truppfolge`](Trupps.md#prüfung-wiederholen). Beim
Seitenwechsel dürfen weder die alte Sicherung noch der Patient als
Auftrag des Gegners sichtbar bleiben.

In `Models.glb` hat jede Variante genau ein Mesh mit identischer
Transformation. Der ganzzahlige Teil der ersten UV-Koordinate wählt
das Material. Kleidungsstücke sind in Zentimetern modelliert, die
Kaserne in Spielfeldern und der Sandsack für die Skalierung je Instanz.
In `Scenery.glb` und `Works.glb` kodieren die UV-Koordinaten die Oberfläche
und die Bewegungsgruppe als ganze Zahlen. Die Grabenhölzer verwenden
die Materialnummern aus [Banks.gdshader](../Game/Banks.gdshader).
Die Verbindungsformen folgen den vier Bits von `BattleView.Links`,
beginnend bei +X im Uhrzeigersinn.

In `Ordnance.glb` folgt auf den Einheitentyp die Seite, bei Trümmern
das Wort `Ruin` und zuletzt die Detailstufe 0 bis 2. `UV.y` trennt den
festen Wall, die drehbare Stellung, die Räder und die Bewegungsgruppen
10 bis 26. Der Alphakanal der Scheitelpunktfarbe gewichtet die Bewegung
des Ladeschützen und beider MG-Bediener. Das Instanzattribut `crew`
folgt der Zeit seit dem letzten Schuss. Nach einem Meshwechsel setzt
`Operate` es neu.
Material 25 kennzeichnet die australischen Ärmelabzeichen.
Halte die Maße in `GUNS` mit [Ordnance.cs](../Game/Ordnance.cs) synchron.
Nach Änderungen auch die [Einheitenbilder](#bilder-für-die-bedienleisten)
erneuern.

`--benchmark --waffen` prüft die nationalen Modelle, Uniformen und
Bewegungsphasen und misst bei Zoom 5 und 10 mit acht Waffen und
32 Infanterietrupps. Mit `--pozieres` wechselt die Vergleichskarte.
`--aufnahme=…` speichert die Ansichten in einem bestehenden Verzeichnis.

Jedes neue Gebäude einer Seite bekommt die Flagge seines HQs. Verwende
`Model.banner` für das Tuch in allen Detailstufen bis zum Ruinenzustand.
Rot und Grün speichern den Abstand vom Mast und von der Oberkante.
Übergebe `Scenario.Ensign(side)` und die Bewegung pro Instanz wie in
[Troops.cs](../Game/Troops.cs) an [Ensign.gdshaderinc](../Game/Ensign.gdshaderinc).
Der Ruinenzustand bleibt ohne Mast und Tuch.

In `Landscape.glb` verwenden die Grasgruppen, die Blühpflanzen und die
drei Detailstufen von `ScrubL` Zentimeter. Baumformen, Trichterränder,
Steine und die [Gartenmodelle](../art/gardens.py) verwenden Spielfelder.
Das Skript `art/landscape.py` exportiert auch die vier Mauerformen
und drei Trümmergruppen in je drei Detailstufen. Die Prüfung mit
`--benchmark --pozieres --graeben --ausstattung` kontrolliert die
Verdrängung der Modelle durch Baumaßnahmen, Ruinen und Trichter sowie
die Tiefe der beiden Fahrspuren.
Die fünf Trichterraster kodieren die Tiefe relativ zu `Scenario.CraterDepth`.
Die Formen 0 bis 2 sind auch für neue Einschläge vorgesehen. 3 und 4
gehören in der Reihenfolge von `PozieresForefield` zu den beiden breiten
Trichtern vor C. Die beiden Wandmodelle `Lining` und `LiningPatch` aus
[`art/works.py`](../art/works.py) verwenden die gleiche Orientierung wie
`Revetment`. Ihre lokale Z-Achse zeigt in die Böschung.
`TrenchCrate` sitzt auf den Laufbrettern. Die Kisten verwenden wie die
Verschalung die Befestigungspunkte des jeweiligen Grabenfelds. Bei
`--ausstattung` prüft das Spiel die Kisten an der Biegung gegen den
Laufweg und die Leitern sowie die Standorte der Gartenbäume.
`Tree5L` und `Tree6L` gehören in dieser Reihenfolge zu den Feldern
aus `PozieresGardenTrees`. Der Test mit `--benchmark --graeben --pozieres --effekte`
prüft den Rauch über dem Garten für beide Seiten bei wechselnder Sicht,
Schadensstufe, Pause und Kameragröße. Der Dorfdunst bleibt dabei von
Sicht und Hauszustand unabhängig. Für alle drei Stufen von `VillageHaze`
muss die Blender-Hülle die Einheitskugel vollständig umschließen. Die
Dichteberechnung in [VillageHaze.gdshader](../Game/VillageHaze.gdshader)
endet an der ersten undurchsichtigen Oberfläche im Blickstrahl.
`Spoil0L` und `Spoil1L` verteilen Grasnarben und Lehm vor dem Graben.
Bei `Spoil2L` verläuft die lokale X-Achse entlang der Böschung und
die positive Z-Achse zeigt vom Graben weg. `--ausstattung` prüft alle
drei Gruppen auf Bodenhöhe und Abstand zu Graben, Leitern und Fahrspuren.
Ein neuer Einschlag verdrängt die Gruppe am betroffenen Ort.
Die Importdateien halten Godots automatische Detailstufen für diese
Modelle ausgeschaltet. Die Materialbilder brauchen Mipmaps und lineare
Farbwerte. Danach wie oben neu importieren und exportieren.

### Gefechtsbild prüfen

`--benchmark --effekte` prüft in Beaumont-Hamel und mit
`--pozieres --graeben` in Pozières beide Seiten. Die künstlichen Testlagen
in [BlastCheck.cs](../Game/BlastCheck.cs) stellen MG-Salve, Einsturz,
Splitter, Tiefflug und Aufstieg am Graben für die Kamera nach.
`--aufnahme=<Ordner>` schreibt Vergleichsbilder. Das Flugzeug wirft seinen
Schatten im Licht der jeweiligen Karte. `--startbildtest` prüft das
Abschalten des Kamerabebens vor dem Einstieg.

Die Leuchtspuren und das Feuer verwenden die Blender-Modelle aus
[effects.py](../art/effects.py), Erde und Splitter die aus
[works.py](../art/works.py). Beim Einsturz sinkt das zuvor sichtbare
Gebäude 0,74 Sekunden lang in die Ruine. Der gemeinsame Shader
[Subsidence.gdshaderinc](../Game/Subsidence.gdshaderinc) blendet dabei die
Flagge sofort aus. Nur ein beobachteter Verlust löst den Einsturz aus.
Dachrauch übernimmt die Windrichtung der Explosionen. Er fließt nicht
in die Sichtberechnung ein.

Der Benchmark prüft den Import aller Varianten und die Ausdehnung
der Kasernen. `--benchmark --ausstattung` prüft zusätzlich die Positionen
der Leitern, den Einsturz und Wiederaufbau der Gräben beim Zoomwechsel
sowie die Flaggen beider Seiten. Führe die Prüfung auch mit `--pozieres`
und jeweils mit und ohne `--graeben` aus. Mit `--aufnahme` speichert der
Test Nahansichten zum Prüfen der Modellübergänge.

Für sechs feste Ansichten in Beaumont-Hamel und die
zehn Kontrollbilder der Schadensstufen beider Seiten verwende
die folgenden Aufrufe. Lass für die frühere Fassung `--schaden` weg.

```sh
app="$PWD/build/Redoubt.app/Contents/MacOS/Redoubt"
"$app" --headless -- --pakettest
ausgabe="$HOME/Library/Containers/org.redoubt.game/Data/Pruefungen"
mkdir -p "$ausgabe/werkstatt"
"$app" --disable-vsync --fixed-fps 60 --fullscreen -- --benchmark --werkstatt --macbook --kompakt --schaden --aufnahme="$ausgabe/werkstatt"
"$app" --disable-vsync --fullscreen -- --benchmark --front --vergleich --aufnahme="$ausgabe/werkstatt"
"$app" --disable-vsync --fullscreen -- --benchmark --front --vergleich --pozieres --aufnahme="$ausgabe/werkstatt"
```

Für den Ausbau kommen 15 Ansichten in Beaumont-Hamel und das
australische HQ in Pozières hinzu. Der Vergleichsstand vor der Umstellung
enthält ebenfalls beide Aufrufe.

```sh
"$app" --disable-vsync --fixed-fps 60 --fullscreen -- --benchmark --werkstatt --ausbau --macbook --kompakt --aufnahme="$ausgabe/werkstatt"
"$app" --disable-vsync --fixed-fps 60 --fullscreen -- --benchmark --werkstatt --ausbau --pozieres --macbook --kompakt --aufnahme="$ausgabe/werkstatt"
```

Die [Werkstatt](../Game/DetailCheck.cs) hält Kamera, Trupps und
Zeitschritt fest. Nach 60 Bildern Vorlauf misst sie für jedes Motiv
240 Bildabstände an der realen Uhr. `--fixed-fps 60` gibt den Animationen
einen festen Zeitschritt. Die Ausgabe `DETAIL` enthält den tatsächlichen
Durchsatz und die Bildzeiten. Für die Vollbildwerte bei Zoom 10 zählt
der Test `--front --vergleich` mit laufender Simulation. Beide Tests
schreiben Aufnahmen außerhalb der Messzeit.

## Bilder für die Bedienleisten

[RenderUnitPictures.cs](../art/RenderUnitPictures.cs) rendert die feinste
Detailstufe mit Godot und den Materialien der Spielwelt. Bei Gebäuden
wählt `Scenario.Ensign(side)` die passende der drei Flaggen. Für eine
neue Einheit den Eintrag in [UnitPictures.cs](../Game/UnitPictures.cs)
ergänzen und den Bildausschnitt im Renderskript prüfen.

```sh
dotnet build Game/Redoubt.csproj
godot --headless --path Game --import
godot --windowed --path Game --fixed-fps 60 -- --einheitenbilder
godot --headless --path Game --import
```

Der dritte Aufruf braucht die Metal-Ausgabe. Er erzeugt
[Units.png](../Game/Workshop/Units.png) mit 128 × 128 Pixeln je Bild.
Die Leisten verwenden die inneren 112 × 112 Pixel. Der Rand hält beim
Verkleinern die Nachbarbilder getrennt. Der Export lädt die fertige
Textur mit Mipmaps. `--bedienung` prüft die Bilder beider Seiten, die
Abmessungen des Spielfelds und die Klickflächen.

## Kontextleiste auf allen Karten prüfen

[FieldInstruments.cs](../Game/FieldInstruments.cs) zeichnet die Kopfzeile
für alle Karten und Spielweisen. Die erste Reihe belegt 62 logische Pixel.
In der Mitte stehen je nach Regeln die HQ-Balken, Punkte, gehaltenen
Gräben oder Rundensiege. [Objectives.cs](../Game/Objectives.cs) legt die
Zielbuchstaben und ihre Klickflächen fest. Die zweite Reihe erhöht die
Kopfzeile bei wechselnder Front und in der Kampagne auf 104, im Übungsheft
auf 118 Pixel. Halte den Seitenwechsel und die Zeitlupe darin frei.

[ContextOrders.cs](../Game/ContextOrders.cs) wählt die Leiste anhand der
gesamten Auswahl. Alle markierten Einheiten müssen einsatzbereite Fußtrupps
oder Geschütze sein. Mit MG-Nestern, Flugzeugen oder Gebäuden bleiben
die bisherigen Bedienelemente erhalten. Der untere Rand belegt überall
130 logische Pixel.

[FieldInstruments.cs](../Game/FieldInstruments.cs) zeichnet das Seitenporträt
mit den Symbolen aus [Emblems.cs](../Game/Emblems.cs).
Ist die Ausbildung sichtbar, hält [OrderLayout.cs](../Game/OrderLayout.cs)
Platz für die zusätzliche Reihe frei. Die Zielwahl kann die Ausbildung
zwischen zwei Simulationsschritten ausblenden. Prüfe deshalb auch nach
dem Abbruch die Flächen für Klicks und Hinweise.

```sh
app="$PWD/build/Redoubt.app/Contents/MacOS/Redoubt"
bilder="$HOME/Library/Containers/org.redoubt.game/Data/Pruefungen/Instrumente"
mkdir -p "$bilder/alliierte" "$bilder/deutsch"
"$app" --fullscreen -- --benchmark --kontextleiste --alle-karten --klein --aufnahme="$bilder/alliierte"
"$app" --fullscreen -- --benchmark --kontextleiste --alle-karten --klein --deutsch --aufnahme="$bilder/deutsch"
"$app" --fullscreen -- --benchmark --kontextleiste --alle-karten
"$app" --fullscreen -- --benchmark --kontextleiste --alle-karten --deutsch
```

[ControlsCheck.cs](../Game/ControlsCheck.cs) beginnt mit der Grabenherrschaft
in Pozières. Bei jedem Start prüft `CheckInstruments` die Rahmen und
Klickflächen der Kopfzeile, die Hinweise für Ort, Nachschub und Munition
sowie die Zeilen der Seitenleiste und das freie Gelände darunter.
Für jede der 511 nichtleeren Kombinationen aus sechs
Fußtrupparten und drei Geschützklassen speichert der Test die Beschriftung,
Taste und Klickfläche jedes Direktbefehls und Menüs. Er vergleicht damit
Beaumont-Hamel, beide HQ-Gefechte, beide Partien mit wechselnder Front
und die fünf Somme-Grundkarten im freien Üben. Der Test fasst gleichartige Zugmitglieder
zusammen. In der freien Übung baut er nur die fehlende Artillerie.

Die fünf Kampagnenmissionen und alle zwölf Aufgaben des Übungshefts
verwenden ihre eigenen Aufstellungen. Der Test öffnet jede Aufgabe geführt,
selbstständig und als Herausforderung mit Startwert 10001. Er prüft die
Zielbuchstaben der jeweiligen Karte einschließlich beider Varianten von Serre.
Der [lokale Netzwerktest](Netzwerk.md#prüfungen-wiederholen) prüft alle
drei Leisten im 1 gegen 1.

[`Checks.dll --uebungskarten`](../Checks/FreePractice.cs) prüft den
gesamten Katalog auf beiden Seiten, einschließlich der Ausgabe von
Befehlen, des Wetters und der Neustarts. [`--freie-uebung`](../Game/ExportCheck.cs)
prüft die sechs Kartenbilder, elf Grundaufstellungen und je sechs
Feuerwalzen, Mulden und Verbindungen auf beiden Startseiten. Der Lauf
wechselt durch Kampagne, Übungsheft und HQ-Gefecht.
Prüfe für die Somme-Orte zusätzlich `--la-boisselle` und `--uebungskarten`.
[LaBoisselleCheck.cs](../Game/LaBoisselleCheck.cs) klickt das gleiche Ziel
auf dem Gelände und auf der Minikarte an. Der gezeichnete Weg muss mit
der [Vorschau des Spielkerns](../Core/TravelPreview.cs) vor dem Auftrag
übereinstimmen. Das gilt auch bei dicht stehenden eigenen Fußtrupps.

Für eine Einzelaufnahme lasse `--alle-karten` weg. Ohne weitere Optionen
startet das HQ-Gefecht in Beaumont-Hamel. Mit `--pozieres` wechselst du
den Ort, mit `--graeben`, `--wechselnde-front` oder `--uebung` die Spielweise.
Der Referenzaufruf bleibt `--benchmark --pozieres --graeben --kontextleiste`.
Ohne `--aufnahme` läuft die Prüfung ohne Bilddateien.

## Leistung im Leerlauf messen

Im Vordergrund gilt bei Eingaben, Kamerafahrten und sichtbarer Aktion
die im Hauptmenü gewählte Obergrenze von 30, 40 oder 60 Bildern pro
Sekunde. Der Standard ist 30. Die App speichert die Wahl in
`user://anzeige.cfg`. Tests verwenden die Vorgabe unabhängig von der
gespeicherten Wahl. Nach 0,6 Sekunden Ruhe
fragt die App weiterhin 30-mal pro Sekunde Eingaben ab. Sie zeichnet
jeden neuen Simulationsstand und spätestens nach einer halben Sekunde
ein neues Bild. So laufen Uhr und Ton weiter. Das Menü und eine
pausierte Partie benötigen in Ruhe nur etwa zwei Bilder pro Sekunde.
Reine Umgebungsanimationen wie wehende Flaggen laufen im langsameren
Bildtakt. Auflösung, Kantenglättung, Schatten und Detailstufen bleiben
unverändert. Ohne Fensterfokus gilt weiter die Grenze von 12 Hz.

Die Vorgabe für den Leerlauf ist eine Halbierung des Rechenaufwands.
Vergleiche CPU-Zeit aller Prozess-Threads und GPU-Zeit des Spielfensters
getrennt in Millisekunden je realer Sekunde. Beide können sich zeitlich
überschneiden. Für die elektrische Leistungsaufnahme wäre eine eigene
Messung erforderlich.

```sh
app=build/Redoubt.app/Contents/MacOS/Redoubt
"$app" --fullscreen -- --benchmark --leerlauf
"$app" --fullscreen -- --benchmark --leerlauf --uebung
"$app" --fullscreen -- --benchmark --uebung
"$app" --fullscreen -- --anzeigetest
```

Wiederhole die ersten drei Aufrufe mit `--pozieres`. Lass Fenster und
Maus während der Messung in Ruhe. Der erste Lauf misst Menü, Übersicht
im HQ-Gefecht, HQ bei Zoom 10 und Pause. Der zweite hält die Züge beider
Seiten in der freien Übung an. Der dritte lässt sie zur Kontrolle in
Formation gehen. Nach einer Sekunde Vorlauf zählt jede Phase fünf Sekunden
lang die tatsächlich gezeichneten Bilder und die Simulationsschritte.
Bei Fokusverlust, Kameraverschiebung oder falschem Spieltakt schlägt
der Lauf fehl. `--anzeigetest` prüft den Wechsel aus dem Leerlauf bei
Mausbewegung, Kamerasprung und einem Trupp, der ohne Eingabe losläuft.

## Licht und Bewegung

[Main.cs](../Game/Main.cs) legt Lichtfarbe, Dunst und Kontrast je Schauplatz
fest. Änderungen an Schnee und Wetter bleiben davon unabhängig.
[Weather.gdshaderinc](../Game/Weather.gdshaderinc) gibt Gras, Zweigen
und Flaggen eine gemeinsame Böe in Richtung der Rauchdrift. Bei einer
Drehung der Kamera bleibt die Richtung auf der Karte erhalten.
[Uniform.gdshader](../Game/Uniform.gdshader) berechnet die Abnutzung
in den ursprünglichen Modellkoordinaten. Mauerwerk bekommt je Standort
einen festen Versatz für Putzschäden, Ruß und Feuchtigkeit.

Ab 256 vorgegebenen Trichtern bündelt [TerrainModels.cs](../Game/TerrainModels.cs)
die Ränder für die Übersicht ab Kameragröße 60 in Regionen von 48 statt
8 Feldern pro Achse. Beide Gruppen enthalten dieselben Modelle und
Transformationen. Spätere Einschläge bleiben in den veränderlichen Gruppen.
`--benchmark --front --verdun` prüft das Umschalten in beide Richtungen.
Das kurze Mündungsfeuer der Gewehre teilt sich die vorhandene Darstellung
mit den Leuchtspuren. `--benchmark --effekte` prüft Blitz, Leuchtspur
und Sichtschutz. `--benchmark --waffen` prüft die Geschütze und MG.

## Bildzeiten vergleichen

In Verdun wechseln die Fußtrupps und Geländeteile in vier Gruppen
zwischen den Detailstufen. `FigureMesh.GroupSpan` verteilt die
Umschaltpunkte auf die letzten rund zehn Prozent des jeweiligen
Zoombereichs. Die Gruppe eines Trupps ergibt sich aus seiner Kennung,
die einer Geländegruppe aus ihrer Position in der Liste der
`MultiMesh`-Objekte eines Modells. Das gilt auch für neue Trichterränder.
Bei einem Kamerasprung wird die passende Stufe sofort eingestellt.
`--gefechtstest` prüft die Übergänge, Richtungswechsel und die
ursprünglichen Modelle bei 2, 6, 9, 10, 12 und 19. Der
[Messbericht](Spielreview/Zoomwechsel.md) trennt CPU-Proben,
fensterlose Langläufe und kurze Vollbildfahrten.

Für Verdun prüfe die [Vollbildreihe](Abnahme.md#nahsicht-in-verdun)
und die einzelnen Bildabstände. Die erste Verdun-Partie im Prozess
bereitet während des Ladens die KI und den Beschuss in einer eigenen
Sitzung vor. Die Zeit dafür gehört zur Ladezeit. Miss jeden Lauf in
einem frischen Prozess und behalte auch die langsamen Einzelwerte.

Für den Dauervergleich mit `Checks/verdun_frames.py` wähle bei
`messen lang` die Optionen `--scenes lang --rounds 1 2 3 --alternate`.
So beginnt die zweite Runde mit Gold. `Abschnitte.csv` enthält je Lauf
15 einzelne Fahrten und zusätzlich drei Summenzeilen für die Fahrten
1–5, 6–10 und 11–15. Zähle die beiden Auswertungen getrennt. Für die
Perzentile der Drittel zählen jeweils alle 2.400 Bildabstände.
`Spitzen.csv` stellt für jede Bildposition mit mindestens einem Abstand
ab 25 ms sämtliche Wiederholungen derselben Seite nebeneinander.
`Treffer` zählt die langsamen Wiederholungen dieser Position.
`Gleiche_Aufloesung` ist 1, wenn Breite, Höhe und 3D-Faktor übereinstimmen.
Der Vorlauf bleibt außen vor.

Für die Ursachenprüfung zwei eigene Vollbildläufe mit Blau starten.
Nur der zweite setzt die Fußtruppen auf die mittlere Detailstufe.

```sh
app=build/Redoubt.app/Contents/MacOS/Redoubt
set -- --fullscreen --max-fps 60 -- --benchmark --verdun --front --vergleich --spielrate --bildfolge --rundfahrt --verdun-feuer --dauerlauf --detailprobe
"$app" "$@" > "$ordner/wechsel.log" 2>&1
"$app" "$@" --feste-figuren > "$ordner/fest.log" 2>&1
python3 -B Checks/verdun_frames.py detailprobe "$ordner/wechsel.log" "$ordner/fest.log" --dest "$ordner/Wechsel.csv"
```

Die Auswertung prüft alle Bildnummern, Zeitanteile, Kamerapositionen
und Explosionszahlen und schreibt 15 Übergänge je Lauf ab Bild 282.
Die CPU-Zeit des Hauptthreads trennt den Modellwechsel bestehender
Trupps, den Detailwechsel der Landschaft und die übrige Arbeit.
Die Differenz zum Bildabstand enthält Wartezeiten und Unterbrechungen.
Die parallel gemessene GPU-Zeit darf man nicht addieren.
Beide Diagnoseprotokolle sind von der regulären Serie ausgeschlossen.

Mit `--verdun-schritte` spielt der Spielkern dieselbe Eröffnung ohne
Grafik nach. Vergleiche je Seite und Schritt die Explosionszahl mit
`Bilder.csv.gz`. Die Zeit in `Board.Search` ist Teil der Schrittzeit.
Die Prüfsumme und die Zahl der Aufrufe müssen für alle Wiederholungen
übereinstimmen. Miss den Spielkern getrennt vom Vollbildlauf.

Der Serre-Bildtest `--serretest --bildtest` prüft die Kampagne in der
Übersicht und bei Zoom 10. Die ersten beiden Züge gehen nach einer und
zwei Sekunden auf B. Für Blau folgt der dritte Zug bei Sekunde sieben,
damit die laufende Rückeroberung im Bild ist. Für Gold folgt er bei
Sekunde drei. Für Vergleiche der Spielstärke verwende die gleichen
Befehle aus `SerreTrial.Play` auf beiden Seiten.

Mit `--qualitaetstest` vergleicht der Metal-Export in Serre und Verdun
bei Zoom 2 und 10 das statische Bodenrelief mit einer zweiten Aufnahme
aller Geländeteile. Die Zeilen `RELIEF` nennen die Anzahl der gezeichneten
Teile. Beide HDR-Puffer müssen vor der Beleuchtung bytegleich sein.
Die Projektion nutzt die aktuellen Grenzen der Geländeteile nach
Einschlägen. Die Übersicht zeichnet weiterhin die gesamte Fläche.

Für den Bildvergleich an Graben C in Pozières prüft der Lauf zuerst,
ob bei maximalem Zoomabstand alle Feldmitten sichtbar sind. Er speichert
die Startansicht als `Pozieres-Start.png` und setzt anschließend zwei
reguläre Einnahmebefehle ab. Pro Simulationsschritt läuft die Animation in
16 Teilschritten. Der Test prüft die Beinbewegung und vergleicht die Haltung
des vorderen Soldaten und den Winkel seines linken Stiefels beim Zoomen.
Sobald sechs Sekunden bis zur Einnahme bleiben,
speichert er den sichtbaren Spielzustand bei den Kameragrößen 2, 5, 9,
10, 16 und 25 sowie die zehn Nahaufnahmen `Graben-C-Dorf.png`,
`Graben-C-Garten.png`, `Graben-C-Strasse.png`, `Graben-C-Trichter.png`,
`Graben-C-Graben.png`, `Graben-C-Kisten.png`, `Graben-C-Erde.png`,
`Graben-C-Boeschung.png`, `Graben-C-Dunst.png` und `Graben-C-Trupp.png`.
Bei 9, 10, 16 und 25 vergleicht der Test die mittlere Helligkeit von 81
Bildpunkten auf dem Feld (37,28). Die Toleranz von 0,18 gegenüber Zoom 9
auf der Skala von 0 bis 1 lässt Änderungen durch die Grasmodelle zu und
erkennt das Aufhellen des Bodens durch die frühere Papierkarte.
Bei einer einzeln gewählten Infanteriegruppe außerhalb eines Zuges prüft
er auch die Reihenfolge der Befehle in der unteren Leiste. Auf Vorrücken
folgen Angreifen, Deckung, Halten und Rückzug. Der zweite
Aufruf führt beide Seiten mit insgesamt 46 Bodentrupps auf C zu und
wartet auf sichtbaren Feindkontakt im Umkreis von sechs Feldern.
Nach 55 Bildern Vorlauf beginnt die Messung.

```sh
app="$PWD/build/Redoubt.app/Contents/MacOS/Redoubt"
bilder="$HOME/Library/Containers/org.redoubt.game/Data/Pruefungen/Graben-C"
mkdir -p "$bilder"
"$app" --fullscreen --fixed-fps 60 -- --benchmark --pozieres --graeben --graben-c --aufnahme="$bilder"
"$app" --fullscreen --max-fps 60 -- --benchmark --pozieres --front --vergleich --graben-c --kamerafahrt --spielrate
```

`--zoomfahrt` schwenkt beim Zoomen über die Übergänge der Baum-,
Trichter- und Grasmodelle bei 3,8, 10 und 25. Auf der Grabenkarte
von Pozières prüft sie zusätzlich bei 18 den Bewuchs um C.
Die Ausgabe vergleicht den quadratischen Mittelwert der Pixeldifferenzen
am Wechsel mit dem Median und dem Maximum der 16 Bildpaare. Für die
Bildprüfung werden pro Übergang drei Ansichten gespeichert. Wiederhole
den Test mit `--pozieres`. `--anzeigetest` prüft F11 im Menü sowie in
einer pausierten Partie, die Kantenglättung und den Takt nach dem Fortsetzen.

Lasse für einen einzelnen Lauf im nativen Vollbild `--macbook --kompakt`
weg. Ohne weitere Optionen läuft die Spieluhr in Echtzeit. Für einen
Vergleich mit identischem Verlauf führt `--vergleich` pro Bild genau
1/60 Spielsekunde durch die normale Aktualisierung. Nach 55 Bildern
Vorlauf folgen 480 Bilder mit 32 Simulationsschritten. Die Zeit zwischen
den fertigen Bildern misst der Test weiterhin an der realen Uhr.
Die beiden Aufnahmen liegen außerhalb des Messintervalls.

Verwende für Serien [front.py](front.py) mit Python 3. Das Skript startet
den Export einzeln für beide Orte im Fenster mit 2880 × 1800 und im
Vollbild, standardmäßig dreimal pro Kombination. Gib bei `--nativ` die
tatsächliche Bildfläche des Zielgeräts an. Auf dem Testgerät sind das
3456 × 2168 bei 3456 × 2234 Displaypixeln. Die App prüft vorab Modus,
stabile Fenstergröße und das ausgelesene Bild. Das Skript prüft zusätzlich
die Zeile `FRONT`, die maschinenlesbaren Messwerte und die Szene.

Ohne Begrenzung misst das Skript den maximalen Durchsatz. `--60fps`
erhält den bisherigen Referenzlauf. Mit `--spielrate 30`, `--spielrate 40`
oder `--spielrate 60` ändern sich Bildlimit und Zeitschritt gemeinsam.
Der Vorlauf bleibt gleich. Für acht Sekunden Spielzeit und 32 Schritte
misst der Test dann 240, 320 oder 480 Bilder. Weicht die tatsächliche
Bildrate um mehr als zwei Prozent ab, verwirft das Skript den Lauf.
Mit `--kamerafahrt` schwenkt die Kamera zweimal um zwei Felder nach links
und rechts. Vergleiche beide Varianten jeweils mit genau derselben Fahrt,
Karte und Auflösung. Der aktuelle Ausgangsstand verwendet Graben A in
Beaumont-Hamel und Graben C in Pozières.

```sh
python3 docs/front.py build/Redoubt.app --spielrate 30 > build/standard.csv
python3 docs/front.py build/Redoubt.app --spielrate 30 --kamerafahrt > build/standard-fahrt.csv
python3 docs/front.py build/Redoubt.app --60fps > build/front.csv
python3 docs/front.py build/Redoubt.app --60fps --kamerafahrt > build/fahrt.csv
python3 docs/front.py build/Redoubt.app --60fps --vollbild-3d > build/referenz.csv
python3 docs/front.py build/Redoubt.app --60fps --vollbild-3d --kamerafahrt > build/referenz-fahrt.csv
"$app" --fullscreen --max-fps 60 -- --benchmark --front --vergleich --hudtest
"$app" --fullscreen --max-fps 60 -- --benchmark --front --vergleich --hudtest --pozieres
```

Mit `--vollbild-3d` zeichnet die App die 3D-Welt auch unter den Leisten.
Das funktioniert mit dem offiziellen Godot-Export im Fenster und im
Vollbild. `fieldX`, `fieldY`, `fieldWidth` und `fieldHeight` beschreiben
den Ausschnitt in physischen Pixeln. Bei direkter Ausgabe im Fenster
sind die vier Werte null. Ältere Exporte lassen die Spalten leer.

Werte die CPU-Zeit des gesamten Prozesses und die GPU-Zeit in
Millisekunden pro Bild getrennt aus. `gpu` und `renderCpu` enthalten
bereits die Summe aus Spielfeld und Fenster einschließlich der Ausgabe
der Textur. `fieldGpu` und `fieldCpu` geben die jeweiligen Anteile des
Spielfelds an. `bytes` zählt den während der Messung auf dem Hauptthread
angeforderten verwalteten Speicher pro Bild.

Vergleiche bei verschiedenen Bildraten auch die Zeiten je realer Sekunde
(`cpuMsPerSec`, `gpuMsPerSec`). Unter macOS erfasst der Fronttest mit
[`proc_pid_rusage`](https://github.com/apple-oss-distributions/xnu/blob/main/osfmk/kern/bsd_kern.c#L1187-L1206)
zusätzlich den Energiezähler des Prozesses in Millijoule pro Sekunde
(`energyMjPerSec`) sowie Millionen Instruktionen und Taktzyklen pro Sekunde
(`mInstructionsPerSec`, `mCyclesPerSec`). Nicht verfügbare Zähler bleiben
leer. Die Zeit allein gibt bei wechselndem CPU-Takt keinen Aufschluss über
die Energie. Die GPU-Zeit enthält keine Angabe in Watt.

Für das Ziel aus #97
müssen die Mediane beider Zeiten auf jeder Karte auf höchstens 70 % des
Ausgangswerts sinken. Wechsle zwischen beiden Exporten ab und prüfe auch
P95, P99 und die Bilder mit Simulationsschritt.

Für den [Bildvergleich](../Game/FieldViewportCheck.cs) zusätzlich
denselben Spielstand mit beiden Kameras zeichnen. Wiederhole den Aufruf
mit `--pozieres` und beide Karten mit `--klein` für 1024 × 640 und
2× MSAA. Verwende je Fenstergröße einen eigenen
Ausgabeordner. Die Prüfung umfasst das erste Bild nach dem Wechsel,
das ruhende Gelände und die Ränder an den Leisten. Der Test hält die
Shaderzeit an. Verwende diese Läufe ausschließlich für die Bildprüfung.

```sh
mkdir -p "$ausgabe/feldtest"
"$app" --fullscreen --fixed-fps 60 --disable-vsync --time-scale 0 -- \
  --benchmark --front --vergleich --feldtest --aufnahme="$ausgabe/feldtest"
```

Der gesonderte `--hudtest` zählt die Neuzeichnungen und die pro
[Anzeigeebene](../Game/HudLayers.cs) im C#-Zeichenaufruf angeforderten
Bytes über alle 480 Bilder. Bei unverändertem Gelände bleiben der
Untergrund der Minikarte und das Geländenetz der Sichtmaske erhalten.
In Verdun muss die Minikarte ihren Untergrund für jeden Spielschritt
mit neuen Grabenausstiegen oder Trichtern genau einmal neu zeichnen.
Das prüft der Lauf auch mit `--verdun --verdun-feuer --spielrate`.
Die Sichttextur folgt den Beobachtern. Bei Kameraänderungen
projiziert [Fog.gdshader](../Game/Fog.gdshader) dasselbe Netz neu.
Truppmarkierungen und Effekte können sich zwischen Spielschritten bewegen.
Prüfe bei Änderungen an den Ebenen außerdem die Trefferflächen mit
`--bedienung --klein`, den Seitenwechsel, die taktische Karte und F11.

Mit `--canvas=normal` erfasst der Fronttest zusätzlich die CPU-Zeit des
Hauptthreads und seiner Zeichenfunktionen sowie die Zeichenaufrufe der
Oberfläche und der sichtbaren 3D-Szene. `--canvas=neu` baut jede sichtbare
Zeichenliste für jedes Bild neu auf. `--canvas=statisch` behält die
Zeichenlisten nach dem Vorlauf bei. `--canvas=leer` blendet alle
Zeichenebenen aus, während das Bodenmaterial dieselbe Fläche ausspart.
Diese vier Diagnosen verwenden die Fensterkamera für alle Varianten,
damit auch die leere Oberfläche dieselbe 3D-Fläche hat. Sie benötigen
`--vergleich` und laufen getrennt vom
`--hudtest` und von der Zeitmessung für #97. Die [Metal-Versuche](Renderer.md)
beschreiben die zusätzlichen Zähler im Godot-Fork und den Bildvergleich.

```sh
python3 docs/front.py build/Redoubt.app --60fps --canvas=normal > build/canvas.csv
"$app" --fullscreen --max-fps 60 -- --benchmark --front --vergleich --canvas=neu
```

Bleibt beim Start vier Sekunden lang die erwartete Vollbildfläche aus,
fordert die App einmal ein Fenster an. Manchmal schließt macOS dadurch
bereits den Wechsel ins Vollbild ab. Öffnet sich das Fenster, geht es
mit F11 zurück. Der Test meldet den Versuch als `ANZEIGE WIEDERHOLUNG`.
Für jeden Wechsel bleiben höchstens 12 Sekunden. Die App bricht den Fronttest nach
60 Sekunden in Echtzeit ab, auch bei festem Simulationstakt mit `--fixed-fps`.
Falls schon der Start der Engine oder die
Bildausgabe blockiert, beendet das Skript den betreffenden Prozess nach
70 Sekunden (`--zeitlimit`). Ein Fehler beendet die Serie mit Fehlercode.
Verwirf eine unvollständige CSV und wiederhole die Serie nach der Korrektur.

Für `--profil` startet das Skript die Vollbildszene vollständig und dann
jeweils mit genau einer Änderung. `--ohne=vegetation` blendet Gräser und
Bäume aus. `--ohne=boden` ersetzt das Bodenmaterial bei unveränderter
Geometrie durch ein einfaches Material. `--ohne=schatten`, `--ohne=ssao`
und `--ohne=aa` schalten die jeweilige Funktion ab. Diese Schalter
gelten ausschließlich für die Messszene. Wegen gemeinsamer Renderpässe
und gegenseitiger Verdeckung sind die Zeitunterschiede nicht additiv.

## Verdun und lokale Spielstände

[Verdun 1916](Verdun-1916.md) beschreibt den Ausschnitt, die sieben Ziele,
den historischen Hintergrund, die Abweichungen und die Messreihen. Der
Einstieg über `Verdun.Map` verwendet dieselben freien Regeln wie jede andere
Karte. Die Verstärkung läuft weiterhin über die Forts.
Die Reihenfolge der Ziele ist Teil des Befehls- und Speicherformats.

`BattleView.FrontReport` liefert die sieben Abschnitte mit den eigenen
Versorgungswegen. Auf dieser Grundlage liefern `Session.PlannedRoute` und
`Session.PlannedDepot` den Entwurf mit Zeitaufschlag. Der laufende Weg
und die Lieferung ändern sich erst nach der Bestätigung. Für die
Beschusswarnungen auf Minikarte und Tab gilt wie im Gelände
`BattleView.ArtilleryWarning`. Gruppiere die Zeichen im Maßstab der
jeweiligen Karte anhand der eigenen Trupps. Die Metal-Bildprobe mit
`--landkarten --alle-orte --ebenen --nachschub` prüft beide Seiten.

`SupportSector` und `Divert` übergeben den nullbasierten
Abschnitt in `Value`. `Relieve` trägt die Zugnummer in `Value` und den
Abschnitt in `Option`. `CancelRelief` beendet die Anforderung. Alle vier
Befehle laufen über `Session.Submit` und werden außerhalb Verduns abgewiesen.
Neue Befehlsaufzeichnungen mit `RecordedBattle` verwenden für Beaumont-Hamel
und Pozières Regelversion 12. Das Nachspielen rekonstruiert die Eröffnung
und Gegenangriffe aus Startwert und Eingaben. Regelversion 11 behält mit
`OpeningSet.Fixed` die festen Pläne und die früheren Schwerpunkte.
Für Regelversion 10 erhält `OpeningSet.Original` die ursprünglichen Kasernenstandorte und Züge
ohne zusätzliche Gewichtung der Gräben. Bis einschließlich Regelversion 9
bleibt dort die klassische Eröffnung aktiv. Serre und Verdun verwenden
Version 9. In Verdun prüft die Sitzung damit schon im Entwurf,
ob der Nachschubweg nach den vorgemerkten Wechseln frei ist. `LegacySupplyDrafts` erhält bis Version 8 den alten
Verlauf beim Widerruf abgewiesener Umleitungen. Seit Verdun 8 und
Somme 9 folgt Ersatz auch während
eines Rückzugs dem aktuellen Bezugstrupp. Für frühere Aufzeichnungen
bewahrt `LegacyReplacements` die alte Aufstellung.
Seit Verdun 7 und Somme 8 prüft die Planung
Marschziele und Patrouillen vor der Aufnahme in den Entwurf. Dadurch
verdeckt ein abgelehntes Ziel keine Folgewege und belegt keinen Schritt
beim Rückgängigmachen. `LegacyDrafts` erhält die frühere Reihenfolge
bis Verdun 6 und Somme 7. `LegacyTrenches`
erhält bis Verdun 5 und Somme 6 die früheren Regeln für Grabenwege,
Umgehungen, Posten und Durchgänge. `LegacyMovement`
erhält in Verdun 3 und 4 sowie an der Somme 4 und 5 die bisherige
Behandlung von Marschzielen, Gegenverkehr und Folgeaufträgen.
Für Verdun 3 und Somme 4 erhält `LegacyRoutes` zusätzlich die damaligen
Regeln für gemeinsame Wegpunkte und gemischte Rückzüge. Beim erneuten
Speichern bleibt die Regelversion erhalten. Das Dateiformat der
Aufzeichnungen bleibt bei Version 1.

Die App nutzt für lange Einzelpartien einen eigenen direkten Zwischenstand
in `user://Verdun/`. Partien mit ausgeschalteten Optionen behalten Format 1.
Format 2 ergänzt die gewählten Regeln, Zufallsfolgen für Wetter und Beschuss,
fliegende Granaten, Hauszustände und Besatzungen, Hindernisse, MG-Druck,
Sanitäterkontakte und Trümmer. `Session.SaveVerdun` erfasst
Simulation, Auswahl, Planung und Kamera. `Session.LoadVerdun` erzeugt eine
pausierte Sitzung. Die SHA-256-Prüfsumme erkennt beschädigte Daten.
`VerdunFiles` schreibt zuerst eine neue Datei im selben Verzeichnis,
synchronisiert sie und ersetzt danach den gewählten Platz. Die Plätze
0 und 1 sind manuell, 2 ist automatisch. Tests verwenden `user://Verdun-Test/`.

Bei neuen Befehlen die zugelassenen Typen in `Battle.SaveContract` prüfen.
Veränderliche Simulationsdaten in `Snapshot` und `Restore` gemeinsam ergänzen.
Für inkompatible Änderungen die Formatversion erhöhen. Die Zufallsströme
für Verdun verwenden nur ganzzahlige Ziehungen mit einer Stichprobe.
Eine Änderung an diesem Vertrag benötigt einen neuen Fortsetzungstest.
Prüfe auch Zustände zwischen zwei Schritten, etwa nach dem Widerruf einer
Ablösung. Das Laden darf die Auswertung im nächsten Schritt nicht vorziehen.

Mit `dotnet run -c Release --project Checks --` und jeweils einem Argument
die folgenden Prüfungen starten.

| Argument | Umfang |
| --- | --- |
| `--verdun-datei` | Direkte Zwischenstände, Planung, Sicht, Ablösung und defekte Dateien |
| `--verdun-bilanz 1916 Blue Normal` | Eine automatisierte Partie aus französischer Sicht, Ausgabe als CSV |
| `--verdun-spaet 1916 Blue` | Vergleich zweier Fortsetzungen nach 100 Minuten |
| `--verdun-front` | Zugang, Gegenangriff, Nachschub, Ablösung, Sicht und KI |
| `--spielstand` | Wiedergabe einschließlich Trichtern, Fortschäden und KI-Gedächtnis |
| `--verdun-beschuss` | Drei Stunden auf drei Feldern, CSV-Ausgabe |
| `--verdun-taktik` | Fünf Minuten Entscheidungen beider Seiten, CSV-Ausgabe |

Der Godot-Test `--gefechtstest` prüft zusätzlich die Befehlsfolgen in der
Lagekarte. Den Metal-Fronttest für Verdun mit `--klein` ergänzen, um die
physische Ausgabe von 1024 × 640 Pixeln zu erzwingen.

`RecordedBattle` kapselt eine neue lokale Einzelpartie ab Schritt null.
Die Simulation akzeptiert auf diesem Pfad ausschließlich Eingaben über
`Send`, Auswahl über `Select` und Zeitschritte über `Step`. Befehle
tragen ihre Einheitenkennungen selbst. Für geplante Folgen zuerst
`BeginPlan`, dann `Command` und ggf. `Append`, abschließend `Apply` oder
`Discard` verwenden. Innerhalb desselben Schritts gilt die Aufrufreihenfolge.

```csharp
var game = new RecordedBattle(RecordedBattle.Site.Verdun, Side.Blue, Difficulty.Normal, 23061916);
game.Step();
byte[] data = game.SaveGame();
var loaded = RecordedBattle.Load(data);
loaded.Step();
```

Die ersten 32 Bytes sind eine SHA-256-Prüfsumme der nachfolgenden
UTF-8-JSON-Daten. Sie dient dem Erkennen beschädigter Dateien.
Format 1 enthält Regelversion, Karte, Seite, Gegnerstärke, Startwert,
Schritt, Eingaben und aktuelle Auswahl. Laden spielt den Verlauf in einer
neuen Sitzung bis zur Schrittgrenze nach. Damit werden auch die Zustände
aller Zufallsfolgen, Kennungen, Befehlslisten, laufenden Arbeiten,
Geschosse, Sichtwissen und der Computergegner rekonstruiert. Je länger die
Partie, desto länger dauert das Laden. Der Aufrufer kann es mit einem
`CancellationToken` abbrechen und die bisherige Sitzung behalten.

Bei Änderungen am Ablauf, Zufallsverbrauch, Kartenaufbau oder der KI
`Rules` erhöhen und `Checks/RecordedChecks.cs` um Vergleiche der neuen
Zustände ergänzen. Schemaänderungen erfordern eine neue Formatversion.
Unterstützt werden Verdun sowie die regulären Grabengefechte von
Beaumont-Hamel, Pozières und Serre. Es gibt keine nachträgliche Übernahme
einer beliebigen Sitzung, keine externe KI-Auswertung, Kampagnen- oder
Übungsdaten und keine Netzwerkverbindung auf diesem Pfad. Die App
verwendet für #249 die oben beschriebenen direkten Zwischenstände.
Beide Formate werden unabhängig geprüft.
