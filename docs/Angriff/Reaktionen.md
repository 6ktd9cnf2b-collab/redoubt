# Wann reagiert die Reserve?

Bei [#302](https://github.com/dr-dimitri/redoubt/issues/302) blieb die
Reserve in der Übung bei B, solange nur ein Späher sichtbar war. Die
zweite Sichtung bei A in Schritt 8 löste den Marsch aus. Ohne neue
Meldung hielt der Auftrag bis Schritt 39. In Schritt 40 kehrte die
Reserve zu B zurück. Zwei sichtbare Trupps an C in Schritt 24 lösten
stattdessen sofort den Flankenwechsel aus. Der erste Zug sicherte B
durchgehend. Der [Versuch](../../Checks/AttackChecks.cs) speist für diese
Grenzen gezielt Sichtmeldungen in die Auftragsvergabe ein. Die
Entscheidungsintervalle im laufenden Spiel sind stufenabhängig.

## Gleiche Eröffnung auf beiden Seiten

Die [36 Läufe](Reaktionen.csv) mit dem [Prüfprogramm](../../Checks/SerreReactions.cs)
auf dem Spielkern `c06347e` liefen je zweimal mit Startwert 1916 auf Apple
Silicon. Zug 1 erhielt in Schritt 0 das Ziel A und in Schritt 64 das Ziel
B. Zug 2 folgte in Schritt 68, in der Kampagne Zug 3 in Schritt 72.
Das freie Grabengefecht verwendet die drei einzelnen Starttrupps.
Autonomie war „Unterstützt“. Gemessen wurden die ersten 240 Schritte
oder die Zeit bis zum Ende. Die Wiederholungen ergaben je Paar dieselben
Befehle, Wege, Messwerte und dieselbe abschließende Prüfsumme.

Die Tabelle zeigt **erste Feindsichtung / erster Zielwechsel / Zahl der
Wechsel** in Schritten zu 0,25 s. Der erste Zielwechsel zählt ab der
ersten Sichtung oder dem ersten öffentlichen Einnahmeversuch. Die erste
Zuweisung eines Ziels zählt nicht. Ein Strich bedeutet, dass es im
Messfenster keinen solchen Wechsel gab. Die Seite bezeichnet den Spieler.

| Lage | Seite | Leicht | Normal | Schwer |
| --- | --- | --- | --- | --- |
| Übung | Blau | 8 / 48 / 1 | 8 / 40 / 2 | 8 / 36 / 1 |
| Übung | Gold | 8 / 48 / 1 | 8 / 40 / 2 | 8 / 36 / 2 |
| Kampagne | Blau | 90 / 192 / 3 | 90 / 72 / 3 | 90 / 72 / 3 |
| Kampagne | Gold | 81 / – / 0 | 84 / 96 / 2 | 84 / 96 / 2 |
| Frei, klassisch | Blau | 103 / – / 0 | 103 / 136 / 4 | 103 / 140 / 2 |
| Frei, Modell | Blau | 103 / – / 0 | 103 / 144 / 2 | 103 / – / 0 |
| Frei, klassisch | Gold | 104 / – / 0 | 104 / 152 / 3 | 107 / 180 / 1 |
| Frei, Modell | Gold | 104 / – / 0 | 104 / 160 / 1 | 107 / – / 0 |

Die frühe Reaktion gegen Blau in Schritt 72 folgt auf den öffentlichen
Einnahmeversuch ab Schritt 69. Der Gegner sah dabei noch keinen Trupp.
In der Übung und der Kampagne blieben die beiden Reihen mit und ohne
Modell gleich. Ihre Zugplaner brauchten in diesem Ausschnitt keine
gelernte Einzelzielwahl. Im freien Gefecht gab es pro Seite 38 bzw. 76
Modellaufrufe auf Leicht bzw. Normal, auf Schwer 149 gegen Blau und
160 gegen Gold. Nur im freien klassischen Lauf gegen Blau auf Normal
kehrte ein Zug binnen acht Sekunden zum vorigen Ziel zurück. Zwischen
Schritt 160 und 176 fiel A an die KI, drei Gegner wurden sichtbar.

`Z` bezeichnet die dauerhafte Zugkennung, `T` die Truppkennung.
`Weg` listet die Schritte und Koordinaten der Spitze der anfänglichen
Reserve bei jedem Ortswechsel. `Lage` nennt bei jeder Auftragsänderung
die Zahl sichtbarer gegnerischer Kampftrupps und die Zustände A/B/C.
`S` und `K` stehen für Spieler- und KI-Besitz, `+` und `-` für deren
Einnahmefortschritt, `*` für umkämpft und `.` für neutral.

## Gegenproben und Messfehler

- In der [Kampagne](../../Checks/Serre.cs) blieben verdeckte Märsche
  nach A und C bis zum ersten sichtbaren Unterschied ohne Einfluss auf
  Einschätzung und Aufträge. Dasselbe galt für ein geändertes geheimes
  Ziel eines sichtbaren Trupps. Die sichtbare Verstärkung erhöhte den
  Druck. Alle Stufen starteten mit gleichen Kräften, Sichtwerten und
  Vorräten. Die Käufe im freien Gefecht kosteten den regulären Betrag.
- [Auf Schwer](../../Checks/SerreHistory.cs) ist die letzte Sichtung
  nach 32 Schritten vergessen. Zwei getrennte Vorstöße mit mindestens
  drei Angreifern aus gleicher Richtung begründen eine Erwartung bis
  128 Schritte nach der letzten Welle. Ein Flankenwechsel hebt sie auf.
  Kurze Lücken verdoppeln keine Welle. Nach einem Neustart entspricht
  der erste Plan dem einer frischen Partie.
- In [Beaumont-Hamel](../../Checks/FieldPlannerChecks.cs) gilt bei
  bereits entschiedener erster Runde bis Schritt 239 das Ziel B. Mit
  der Ankündigung in Schritt 240 läuft der neue Auftrag auf A, das in
  Schritt 300 aktiv wird. Bei stabiler Lage ohne neue Sichtung in
  Serre gab es in 40 Sekunden keine unnötigen Befehle.
- In 82 der 240 Kampagnenproben verfälschten neu vergebene Zugnummern
  die Zählung. Bei Gold auf Normal, Startwert 1924 und drei Märschen
  nach B im Abstand von acht Sekunden, erhielten nacheinander die Züge
  mit Kennung 7 und 8 die Nummer 2. Die neue Auswertung trennt sie.
  Insgesamt bleiben 719 statt 847 Wechsel und 27 statt 40 kurzfristige
  Rückwechsel. Alle 240 Ergebnisse, Verluste, Zeiten und Besitzwechsel
  blieben gleich. Die einzige Lücke bei B (Gold, Schwer, 1917, sofort)
  begann in Schritt 276 nach dem Ausfall der letzten Formation. Der
  nächste Zug konnte den Abschnitt nicht mehr rechtzeitig erreichen.

## Wiederholen

`--serre-reaktion` läuft ohne Gewichte klassisch. Die Vergleichsreihe
verwendet den eingefrorenen [Trainingsstand](../KI-Training.md)
`langlauf/block-0003125` mit SHA-256
`a06acd6a04fe6bc5019b8e7ea09f1845be330a43b691f36ee35f03fa94917bfd`.
Die erste Zeile mit der Prüfsumme steht vor der CSV-Kopfzeile.

```sh
dotnet "$checks" --serre-reaktion --modell build/langlauf/block-0003125/weights.json
dotnet "$checks" --verbindung
dotnet "$checks" --serre
dotnet "$checks" --serre-einsatz
dotnet "$checks" --feldki
dotnet "$checks" --serre-stufen probe
```
