# Direktes 1 gegen 1

[Partie einrichten](Spielhandbuch.md#1-gegen-1-im-netzwerk) ·
Verbindungsaufbau (#134) ·
Simulation (#135) ·
Bedienung (#136) ·
Plattformen (#137)

Zwei Rechner simulieren dieselbe Partie. Der Einladende bestimmt Karte,
Modus, eigene Seite und freie Regeln. Den Startwert bilden beide gemeinsam. In die
Simulation übernehmen sie nur Spielerbefehle vom Gegenüber. Die gesamte Netzwerklogik in
[Core/Network](../Core/Network) läuft mit .NET 10 ohne Godot. Die App
benötigt weder ein Konto noch einen zentralen Dienst. Die Tests für das
Protokoll umfassen macOS, Windows und Linux. Das ist unabhängig davon,
für welche Systeme fertige Spielepakete vorliegen.

## Wer darf beitreten?

Eine IP-Adresse bezeichnet das Verbindungsziel. Die Berechtigung ergibt
sich aus dem Besitz einer frischen Einladung und der Zustimmung beider
Spieler. Das ist keine Zwei-Faktor-Anmeldung an einem Benutzerkonto.

- [NetworkMenu](../Game/NetworkMenu.cs) ermittelt erst beim Öffnen die
  lokalen Adressen. Nur **Einladung öffnen** bindet TCP 41916 an die
  gewählte Adresse. Der erste TCP-Verbindungsversuch schließt den Zugang
  für alle weiteren. Nach zwei Minuten ohne Gast läuft die Einladung ab.
  Nur **Verbindung anfragen** startet einen ausgehenden Versuch, mit
  numerischer IP und eingegebenem Code. Die App sucht keine Rechner,
  speichert keine Zugangsdaten und verbindet sich nie erneut.
- [DuelLink](../Core/Network/DuelLink.cs) erzeugt für jede Einladung ein
  eigenes P-256-Zertifikat. Der 43-stellige Base64url-Code enthält die
  ersten 16 Byte seines SHA-256-Fingerabdrucks und 16 unabhängige,
  kryptografisch zufällige Bytes. Eine kurze PIN wäre hier durch
  Ausprobieren anhand eines mitgeschnittenen Nachweises angreifbar.
  Der Einmalcode gehört ausschließlich in einen vertraulichen Kanal.
- Der Einladende sendet eine zufällige Herausforderung von 32 Byte.
  Der Gast antwortet mit HMAC-SHA-256 über das Versionsbyte, Phasenbyte 1 und die
  Herausforderung, mit dem geheimen Teil als Schlüssel. Erst nach
  konstantzeitlichem Vergleich beginnt auf der einladenden Seite TLS.
  Der Gast verlangt das Zertifikat mit dem vereinbarten Prüfwert. Erst
  innerhalb dieses Kanals wiederholt er den Nachweis mit Phasenbyte 2.
  Ältere Clients scheitern schon am ersten Nachweis.
  Eine weitergereichte erste Antwort genügt damit nicht für eine eigene
  Sitzung. Der Code selbst geht nie über die Spielverbindung.
- Die Implementierung nutzt [SslStream](https://learn.microsoft.com/en-us/dotnet/core/extensions/sslstream-best-practices)
  und prüft die ausgehandelte Cipher Suite. Zugelassen sind TLS 1.3 und
  TLS 1.2 mit ECDHE/ECDSA und authentifizierter Verschlüsselung, jeweils
  AES-GCM oder ChaCha20-Poly1305. Es gibt keinen Klartextmodus, keine
  Neuverhandlung und keine Wiederaufnahme. Die Zertifikatsprüfung ist auf
  genau diese Verbindung beschränkt. Es gibt keine Änderung am
  Vertrauensspeicher. Der temporäre Schlüsselcontainer unter Windows
  berücksichtigt die [Einschränkung von Schannel](https://learn.microsoft.com/en-us/dotnet/core/extensions/sslstream-troubleshooting#handshake-failed-with-ephemeral-keys).
  Der macOS-Export beschreibt den [lokalen Netzwerkzugriff](https://developer.apple.com/documentation/technotes/tn3179-understanding-local-network-privacy)
  im Systemdialog.
- Nach dem Verbindungsaufbau sehen beide die IP der Gegenstelle und die
  angebotene Partie. Jede Seite muss binnen zwei Minuten bestätigen und
  die Bestätigung der anderen Seite erhalten. Die Frist läuft ab Versand
  bzw. Empfang des Angebots. Ein Klick lässt nur die verbleibende Zeit.
  Abbruch schließt den Socket. Verbindungsaufbau nach Annahme, gemeinsame
  Startwertbildung und jeder vollständige Schritt haben jeweils höchstens
  zehn Sekunden Zeit.

## Wie werden Entscheidungen verbindlich?

Das [Protokoll](../Core/Network/DuelSettings.cs) verwendet Little Endian.
Beide Seiten brauchen für den gewählten Ort dieselbe Angebotsversion.
Zugaufträge beziehen sich auf die vollständige Auswahl. Die Prüfsumme
umfasst die dauerhafte Zugkennung, den aktuellen Bezugstrupp und den
Zähler für neue Züge.
Taktische Pause und Befehlsfolgen bleiben dem lokalen Spiel vorbehalten. Ein
neuer Zugauftrag löst den gemeinsamen Rückzug auch für die Trupps im
Graben und im Bunker ab. Ab Version 11 halten Zugmitglieder nach einem
Einzelauftrag ihre Position bis zur Freigabe oder zum nächsten Zugauftrag.
Version 12 reserviert beim Rückzug einen freien Grabenplatz auch dann,
wenn gegnerische Fußtrupps den Rückweg vorübergehend versperren.
Ab Version 13 berücksichtigen beide Rechner beim Rückzug ab F2-Stufe 2
auch die bevorstehenden Zufallstreffer. Die Spielansicht zeigt sie erst
beim Einschlag. Version 14 führt den kurzen Kampfhalt, Feuer aus der
Bewegung und die neue Deckungswahl ein. Die Prüfsumme erfasst auch
den laufenden Feindkontakt und die bezogene Deckung. Ab Version 15
schließen hintere Trupps zu freien Feuerstellungen auf. Version 16
vereinheitlicht die Wirkung regulärer und zufälliger Artillerie auf
Fußtrupps. Die Prüfsumme erfasst auch den letzten Takt der Niederhaltung.
Version 17 führt Batterien, Ersatzbestellungen, Zusammenführen und
Feuerstoß ein. Beide Seiten berücksichtigen beim Einheitenlimit jedes
bestellte Geschütz. Die Prüfsumme erfasst Batterienummern, die Fahrt zur
Batterie, Feueraufträge mit Schussterminen und reservierte Nummern.
Ab Version 18 rücken getrennte Zugmitglieder bei eigenem Feindkontakt
und auf Angriffsbefehl zur Unterstützung nach. Ab Version 19 folgen
Sanitäter beim Angriff der Zugspitze und behandeln dort Verwundete.
Ab Version 20 rücken sie auch ohne Angriffsbefehl zu einem Zugmitglied
mit Feindkontakt auf. Version 21 trennt die Zielplätze von Fußtrupps
und Geschützen, regelt das Nachrücken bei gemeinsamen Warteplätzen
und erlaubt das Ausweichen bei blockierten Durchgängen und Gegenverkehr.
Ab Version 22 gelten auf beiden Rechnern dieselben neuen Regeln für
den Marsch bei Sichtkontakt, die Postenwahl im Graben und den
gleichzeitigen Durchgang in entgegengesetzte Richtungen.
Ab Version 23 folgt während eines Rückzugs ausgebildeter Ersatz dem
aktuellen Bezugstrupp, sobald ein sicherer Weg frei ist. Ein Rechner
mit Version 22 würde ihn an der Kaserne stehen lassen.
Der Aufbau der Befehlspakete bleibt gleich.

Das Angebot enthält sieben Bytes. Auf Version, Ort, Spielweise und Gastgeberseite
folgen die Stufen für Beschuss (0 bis 5) und Wetter (0 bis 3) sowie ein Byte mit
den Schaltern für Häuser, MG-Sektoren und Durchgänge (Bits 0 bis 2).
Die Stufen 1 bis 4 lösen alle 10, 7, 4 bzw. 2 Spielsekunden einen
Einschlag aus. Auf Stufe 5 (Trommelfeuer) bestimmen beide Rechner mit
dem gemeinsamen Startwert für jede Granate einen Abstand von zwei,
drei oder vier Takten. Ziel und Herkunft verwenden eine eigene Zufallsfolge.
Alle Karten und Duellarten einschließlich der Zermürbung bei Verdun
verwenden diese drei Zusatzbytes. In Nimy sind alle drei null. Andere
Werte lehnt die Gegenstelle für diesen Ort ab.
Der feste Probeschuss bleibt der freien Übung vorbehalten. Beide Seiten
bestätigen die angezeigten Regeln und brauchen dieselbe Protokollversion. Ein Baubefehl für
ein MG kann ein Richtungsfeld enthalten. `AimNest` ohne Feld gibt die Richtung
frei. `OpenPassage` prüft die ausgewählten Pioniere und den Abschnitt erneut
beim Ausführen. Die Spielstände vergleichen auch Wetter, Einschläge,
Besetzungsfortschritt, MG-Richtungen und laufende Arbeiten.

Mit `Plan` bestellt oder ändert der Spieler eine Aufstellung von einem bis
zwölf Trupps. `Recruit` enthält die Zugnummer und kodiert Trupptyp und Anzahl
als `16 × Typindex + Anzahl`. `Reinforce` bestellt die offenen Sollstellen.
`Enlist` verbindet freie Trupps mit höchstens einem bestehenden Zug.
`Consolidate` übermittelt nur die Aktion. Der Befehl enthält weder
Einheiten noch Zugnummern oder Ziel. Beide Seiten berechnen nach jeder
Übernahme die möglichen Paare neu. Die Truppzahl bestimmt die Reihenfolge,
bei Gleichstand bleibt die niedrigere Nummer erhalten.
Entfallene Befehlsnummern bleiben frei. Beide Seiten prüfen die Form aller
Befehle und die Berechtigung bei der Ausführung.

Die Ortsnummern 0 bis 7 folgen der Reihenfolge von
[`Practice.Maps`](../Core/Practice.cs). Vor dem Öffnen und beim
Empfang prüft `DuelSettings` jede Kombination aus Ort, Spielart und Seite.
Frühere Ausgaben mit nur zwei Orten verwerfen die zusätzlichen Angebote.

| Ort | Zulässige Spielarten im Angebot |
| --- | --- |
| 0 Beaumont-Hamel, 1 Pozières, 4 Serre | 0 HQ-Gefecht, 1 Grabenherrschaft, 2 Wechselnde Front |
| 2 La Boisselle, 3 Longueval | 0 HQ-Gefecht |
| 5 Uschok-Pass | 3 Passangriff, 4 Nachschub, 5 Rückzug |
| 6 Verdun | 6 Zermürbung |
| 7 Die Brücken von Nimy | 7 Brückenherrschaft, 8 Der erste Kontakt, 9 Über den Kanal, 10 Der Rückzug nach Mons |

Die Verbindungsaufnahme bleibt bei Version 23. Das Angebot enthält die
zur Aufstellung passende Version. Weichen die Startzüge voneinander ab,
lehnen die Rechner die Partie vor der Zustimmung ab. Beide Teilnehmer
brauchen für die Somme und den Uschok-Pass die aktualisierte Ausgabe.

| Orte | Angebotsversion | Startaufstellung je Seite |
| --- | ---: | --- |
| 0 bis 4, Somme | 25 | Ein Zug aus den drei Kampftrupps |
| 5, Uschok-Pass | 25 | Ein Zug, die Missionsspezialisten bleiben separat |
| 6, Verdun | 23 | Vier Züge |
| 7, Nimy | 24 | Drei Züge und freie Pioniere |

Die Kennungen und die Befehlsformate einschließlich der vier
Marschtaktiken bleiben auf allen Karten gleich.

In Nimy bleiben die Kampagnensterne unverändert.
Für die drei Missionen berechnen beide Rechner denselben Verlauf aus
britischer Sicht, die Anzeige bezieht sich auf die eigene Seite.
`Bridge` übermittelt die ausgewählten Einheiten, den Pionierauftrag und
die Nummer des Übergangs. Beide Seiten prüfen Zugang, Empfänger und
Passierbarkeit bei der Ausführung erneut.

Am Uschok-Pass verwenden beide Rechner dieselbe Winteraufstellung und
werten den Auftrag aus Sicht Österreich-Ungarns aus. Die Anzeige zeigt
jeder Seite ihre eigenen Ziele und Hinweise. Der Sieger steht unabhängig
von Sternen fest. Das Duell speichert keinen Kampagnenfortschritt.

Die [Festlegung und Offenlegung](../Core/Network/DuelCommitment.cs) folgt
dem [Lockstep-Verfahren von Baughman, Liberatore und Levine](https://courses.cs.duke.edu/spring14/cps212/15-744/S07/papers/p1-baughman.pdf#page=4).
Beide senden zuerst nur eine SHA-256-Summe. Erst wenn die Summe der Gegenseite
vollständig vorliegt, geben sie die zugehörigen Daten frei. Die App prüft die
Bindung vor der Übernahme. Bei einer Abweichung endet die Verbindung.

1. Nach den beiden Bestätigungen zieht jeder Rechner 32 kryptografisch
   zufällige Bytes. Die Festlegung bindet den Beitrag an das Angebot,
   die Herausforderung und die eigene Seite. Aus den geprüften Beiträgen in
   der Reihenfolge Blau, Gold und dem Angebotskontext entsteht eine
   gemeinsame 32-Byte-Partiekennung. Die ersten vier Bytes bilden den
   Startwert der Simulation.
2. Für jeden Schritt bindet der Prüfwert die Partiekennung, die Seite,
   16 neue Zufallsbytes und den vollständigen Nachrichteninhalt einschließlich
   Schrittnummer und etwaiger Zustandsprüfsumme. Die Offenlegung besteht aus
   den Zufallsbytes, dem Längenfeld und dem Inhalt. Das gilt auch für leere
   Schritte und den Endstand mit invertierter Schrittnummer.
3. Beide Phasen teilen sich eine Frist. Die [Zeitmessung](../Core/Network/DuelTiming.cs)
   zählt je Austausch nur die Wartezeit oberhalb eines regulären Schritts
   von 250 ms. Für 120 aufeinanderfolgende Schritte, also 30 Spielsekunden,
   stehen insgesamt zwölf zusätzliche Sekunden zur Verfügung. Ab sechs
   Sekunden warnt die App. Bei Verbrauch der zwölf Sekunden bricht sie ab.
   Die [Spieluhr](../Game/Main.cs) rechnet bis zu 250 ms während des Austauschs
   auf den nächsten Schritt an. Die lokale Berechnung nach dem Empfang
   zählt nicht zum Wartebudget.

## Welche Daten betreten den Spielkern?

Nur die beiden festen
Karten und drei regulären Gefechtsarten sind zugelassen. Ressourcen,
Karten, KI-Modelle und Zugvorlagennamen bleiben lokal.

[Ein Schritt](../Core/Network/DuelFrame.cs) besteht aus zwei Byte Länge,
vier Byte Schrittnummer, gelegentlich acht Byte Prüfsumme und den
Befehlen. Es gibt keine Objekt-Deserialisierung, Kompression, RPCs,
Skripte, Dateinamen oder Freitexte. Das erste Befehlsbyte kodiert Aktion
und vorhandene Zielfelder. Es folgen zwei Argumentbytes und die Anzahl
variabel kodierter IDs. Koordinaten brauchen je ein Byte pro Achse. Nur
Zugpläne dürfen bis zu zwölf zusätzliche Trupptypen enthalten.

1. Das Lesen endet spätestens bei 1.536 Byte Nachrichteninhalt.
   Pro Seite ist nur ein Schritt unterwegs. Die Eingabeliste für den
   nächsten Schritt ist ebenfalls begrenzt.
2. [PlayerCommand](../Core/PlayerCommand.cs) prüft Aufbau,
   Pflichtfelder, Werte, Koordinaten, eindeutige IDs und zulässige Typen.
   Je Schritt sind acht Befehle mit zusammen 192 IDs erlaubt. Schon ein
   ungültiger Befehl verwirft die ganze Nachricht vor der ersten Änderung.
3. [Duel](../Core/Network/Duel.cs) prüft alle IDs gegen die lokal
   zugewiesene Seite. Eine Nachricht enthält kein Feld für die
   ausführende Seite. Die Spielregeln prüfen danach Kosten, Sicht,
   Verfügbarkeit, Bauflächen und Aufträge wie im lokalen Spiel. Eine
   inzwischen unmögliche Aktion kann regulär scheitern. Die Grenze von
   je 192 mobilen Einheiten und Bauten pro Seite schließt ausstehende
   Ausbildung, geplante Zugstärken und Baulinien ein.
4. Beide führen zuerst die Befehle von Blau (Alliierte oder Österreich-Ungarn),
   dann von Gold (Deutsches Reich oder Russland) und genau einen
   Simulationsschritt aus. Ohne Gegenpaket wartet die Uhr.
   Die Bedienung bleibt verfügbar. Computergegner, Seitenwechsel,
   lokale Neustarts und gelernte Zielwahl sind deaktiviert.
5. Alle 16 Schritte, einschließlich Schritt null, und vor Anzeige des
   Endergebnisses vergleichen beide acht Byte eines SHA-256-Prüfwerts.
   Darin stecken unter anderem Einheiten, Befehlsarten, Bauaufträge,
   Vorräte, Punkte und die Siegerseite in fester Reihenfolge. Im Winter
   zählen auch Auftrag, Haltezeit, Kolonnenfortschritt, Erschöpfung,
   Lasten und der Transportzustand der Gebirgskanone. In Nimy zählen
   die Zustände der Übergänge, Ladungen, Pionierarbeiten und im
   Missionsduell auch Haltezeit und Rückzugsfortschritt. Die
   Prüfsumme erkennt Abweichungen in diesen Daten stichprobenartig.
   Sie beweist weder einen identischen internen Zustand noch die
   Echtheit der anderen Software. Ein Unterschied beendet die Partie.

## Grenzen des Schutzes

Eine manipulierte App kann auf ihrem Rechner alle Truppen auslesen,
Befehle automatisieren und nach dem Start die Simulation vorausberechnen.
Sie kann nach der Offenlegung abbrechen, auch wenn ihr der Startwert
missfällt. Bei einem Abbruch während der Ergebnisprüfung bleibt das lokale
Ergebnis ausdrücklich unbestätigt. Eine absichtliche Trennung lässt sich
von einem Netzausfall nicht zuverlässig unterscheiden. Ein Fremder
kann eine offene Einladung durch einen einzigen Versuch verbrauchen.
Das begrenzt zugleich Rateversuche. Die Prüfung aller Nachrichten bleibt
auch für eingeladene Personen nötig. Betriebssystem und .NET-Laufzeit
müssen aktuell gehalten werden. Spielt mit vertrauten Personen im eigenen
Netz oder über ein privates VPN. Die Direktverbindung offenbart die IP-Adresse.

Die [macOS App Sandbox](https://developer.apple.com/documentation/security/app-sandbox)
begrenzt die Zugriffe des Prozesses. Das [Berechtigungsprofil](../Game/Redoubt.entitlements.plist)
erlaubt TCP-Verbindungen in beiden Richtungen. Die Ausnahmen der Hardened
Runtime beschränken sich auf den .NET-JIT und die Bibliotheksvalidierung
für Ad-hoc-Signaturen ohne gemeinsame Team-ID. Die [Exportprüfung](../build.py)
liest beide Signaturen der fertigen App aus. Das Spiel benötigt weder
zusätzliche Dateirechte noch eine Freigabe für DYLD-Umgebungsvariablen
oder beliebigen unsignierten ausführbaren Speicher.

## Messung und Review

Die Messung zählt beide Richtungen für 240 Schritte, also eine Spielminute.
Im aktiven Fall sendet jede Seite je Sekunde einen Zielbefehl für zwei
Einheiten mit den IDs 1 und 150. Die zweite ID benötigt zwei Bytes.
Die TLS-Spalte zeigt die tatsächlich an TCP geschriebenen Bytes unter
.NET 10.0.16 über Loopback auf einem Mac mit Apple Silicon. Version 2
ergänzt pro Seite und Schritt 32 Byte für die Festlegung und 16 Byte
für die zufällige Ergänzung. Der zweite Austausch erhöht die erforderliche
Netzlaufzeit. TCP/IP-Kopfzeilen, TCP-Bestätigungen,
Wiederholungen und die einmalige Einrichtung sind darin nicht enthalten.

| Verlauf | Spielprotokoll | TLS auf macOS |
| --- | ---: | ---: |
| Ohne Eingaben | 26.160 B | 54.000 B |
| Zwei Zielbefehle pro Sekunde | 27.240 B | 55.080 B |

Der Verbindungsaufbau einschließlich beider Bestätigungen und der
gemeinsamen Startwertbildung benötigte rund 1,36 kB auf macOS.
Je nach TLS-Version und Betriebssystem kann der Aufwand variieren.
Die Größe des Spielfelds und die Zahl der dargestellten Einheiten
beeinflussen die Leerlaufmenge nicht.

Im Review wurden unter anderem die Folgebestellungen aus Zugplänen,
das Veralten einer geöffneten Ausbildungsliste und die Zielwahl beim
Verteidigen geprüft. Reservierte Trupps zählen zum Limit. Ändert sich
ein bearbeiteter Auftrag, schließt die Ansicht. Auch eine bereits
vorgemerkte Stornierung oder Planänderung verfällt, wenn die Liste
inzwischen gewechselt hat. So trifft sie keinen nachgerückten Auftrag.
Zum Verteidigen ermittelt der Empfänger die aktuelle Position des
eigenen Zugs selbst.

## Prüfungen wiederholen

```sh
./pruefen.sh
dotnet run -c Release --project Checks -- --netzwerk
godot --headless --path Game -- --netzwerktest
python3 build.py macos
build/Redoubt.app/Contents/MacOS/Redoubt --headless -- --pakettest
build/Redoubt.app/Contents/MacOS/Redoubt --windowed -- --bedienung --fensterstart --klein
```

[Die Kernprüfung](../Checks/DuelChecks.cs) vergleicht feste Paketbytes,
elf Referenzverläufe an der Somme und die beiden Simulationen nach jedem
Schritt. Für jeden Winterauftrag spielt sie beide möglichen Sieger durch.
Sie prüft alle Aktionen, abgeschnittene, übergroße und zufällige Eingaben,
fremde IDs, Mengen, Wiederholungen und abweichende Prüfsummen. Feste
Referenzwerte prüfen die Bindung an Angebot, Partie, Seite und Schritt.
Bei einer absichtlichen Protokoll- oder Regeländerung Version und
Referenzen gemeinsam prüfen.

[Der Socket-Test](../Checks/DuelNetwork.cs) verwendet ausschließlich lokale
Testadressen, prüft falsche Codehälften, Abbruch, Ablauf, einen zweiten
Gast, Größenlimits und eine Partie bis zur gemeinsamen Ergebnisprüfung.
Eine steuerbare Uhr prüft die Restfrist und mehrere kurze Verzögerungen.
Die lokale Prüfung ersetzt keinen Test zwischen physischen Rechnern in unterschiedlichen Netzen.

[Der Godot-Test](../Game/NetworkCheck.cs) läuft im Editor und im
Debug-Export innerhalb der macOS App Sandbox. Er bedient beide Rollen
über das Menü gegen eine lokale Gegenstelle. Er prüft Kopfzeile,
Seitenleiste und Kontextleiste für alle 14 Kombinationen aus Ort und
Spielart. Am Pass spielt er jeden Auftrag von beiden Seiten an.
In der Grabenherrschaft wählt er Ziel C über die Leiste. Der Release-Export enthält
keinen Startparameter für diesen Netzwerktest. Für einen Test mit zwei Geräten die
[Anleitung](Spielhandbuch.md#1-gegen-1-im-netzwerk) befolgen und im zweiten
Durchlauf die Rollen tauschen.
