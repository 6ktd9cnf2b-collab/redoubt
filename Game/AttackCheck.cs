using Godot;
using Redoubt;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

public partial class Main
{
    internal Rect2 AttackStatus(int zone) => ObjectiveLabel(MapBadge(zone),ZoneStatus(zone));
    internal (Cell Goal,int Delay,int Entry,bool Slow,bool Open) AttackSettings => (attackTarget,startDelay,agendaIndex,slowLine,attackOpen);

    internal void CheckFireMarkers(int line,int leader,bool shown)
    {
        var target=Location.Zones[1].Cell;
        var barrage=new RollingFire(Player,1,false,false) { Target=target };
        var start=Screen(new(barrage.Column(line-1),target.Y-1));
        var end=Screen(new(barrage.Column(line-1),target.Y+2));
        var guide=Marker(view.Own.Single(p=>p.Id==leader));
        if (OnMap(start) && OnMap(end) && routeSymbols.Contains(new Rect2(start,Vector2.Zero).Expand(end).Grow(11))!=shown ||
            OnMap(guide) && routeSymbols.Contains(new Rect2(guide,Vector2.Zero).Grow(17))!=shown)
            throw new Exception($"Feuerlinie {line} oder Zugspitze falsch markiert · {Player} · {Size}");
    }

    internal Vector2[] CheckRouteLabels()
    {
        var target=Screen(attackTarget);
        if (choices?.Sheltered==null && routeLabels.Count>0 ||
            routeLabels.Any(r=>!FieldArea.Encloses(r) || AttackBox.Intersects(r) || r.HasPoint(target) ||
                r.Intersects(AttackStatus(1)) || Markers.Any(m=>r.Intersects(m.Label)) ||
                batteryLabels.Any(b=>r.Intersects(b.Box)) || occupiedLabels.Any(o=>r.Intersects(o)) ||
                routeSymbols.Any(symbol=>r.Intersects(symbol))) ||
            routeLabels.Count==2 && routeLabels[0].Intersects(routeLabels[1]))
            throw new Exception($"Wegtafel verdeckt eine Anzeige · {Player} · {Size} · {view.Tick}");
        if (BatteryRows is not [{Number:1} battery] ||
            !AttackBattery.StartsWith($"B1 · {battery.Strength}") ||
            battery.Guns.Any(g=>OnMap(Marker(g))) && batteryLabels.All(b=>b.Unit.Number!=1))
            throw new Exception($"Stärke von B1 fehlt · {Player} · {Size} · {view.Tick}");
        return routeLabels.Select(r=>r.GetCenter()).ToArray();
    }
}

public partial class Lobby
{
    private async Task CheckAttack()
    {
        try
        {
            await Frame();
            var args=OS.GetCmdlineUserArgs();
            bool pictures=args.Contains("--bildtest");
            Require(sounds.IsTest && DisplayServer.GetName()=="headless" &&
                (!pictures || RenderingServer.GetRenderingDevice()!=null),"Fensterloser Angriffstest");
            var size=args.Contains("--klein") ? new Vector2I(1024,640) : new Vector2I(1280,800);
            GetWindow().Size=size;
            await Frame();
            Require(GetWindow().Size==size,"Fenstergröße im Angriffstest");
            async Task Picture(string name)
            {
                if (!pictures) return;
                await Drawn();
                await Capture($"Angriff-{side}-{name}");
            }
            var stars=sommeStars.Concat(winterStars).ToArray();
            foreach (var army in Enum.GetValues<Side>())
            {
                SetMode(2);
                Choose(Practice.Maps.ToList().IndexOf(Somme.Serre));
                side=army;
                defaultAutonomy=Autonomy.Support;
                difficulty=Difficulty.Normal;
                practiceSetup=Layouts+5;
                Refresh();
                ShowPage(Page.Setup);
                await Frame();
                Require(AttackSetup && practiceSetups[practiceSetup].Text=="Angriffsplan","Serre · Aufstellung");
                var start=title.FindChildren("*","TextureButton",owned:false).Cast<TextureButton>()
                    .Single(b=>b.Visible && b.AccessibilityName=="Übung starten");
                Click(start.GetGlobalTransform()*(start.Size*.5f));
                var active=game ?? throw new Exception("Start");
                active.SetProcess(false);
                var s=active.Current;
                await Frame();
                foreach (int fit in new[]{5,6})
                {
                    var report=new JournalReport(true,false,[..SerreJournal.Roster(null)
                        .Select((unit,i)=>i<fit ? unit : unit with { Health=0 })]);
                    string text=Main.NextDuty(report);
                    Require(text.StartsWith($"{fit} von 8 einsatzbereit",StringComparison.Ordinal) &&
                        (fit==5 ? text.Contains("T20–22") && text.Contains("nach 12 s") :
                            text.Contains("sofort") && !text.Contains("T20")) &&
                        active.Fonts.Interface.GetStringSize(text,fontSize:17).X<=665,"Folgeeinsatz · "+text);
                }
                Require(active.Fonts.Platoon.GetStringSize("Rückt vor · 11 warten",fontSize:11).X<=
                    active.SidebarRow(0).Size.X-40,"Teilstau neben dem Ersatzknopf abgeschnitten");
                await Picture("Auftrag");
                Press(Key.Enter);
                Require(s.Planning && s.Player==army && s.Match.Map==Battle.AttackGround,"Angriff in Pause");
                void Tap(int x,int y) => Click(active.AttackBox.Position+new Vector2(x,y));
                void AdvanceTo(int tick)
                {
                    for (int i=s.Match.Tick;i<tick;i++) active._Process(Session.StepSeconds);
                    Require(s.Match.Tick==tick,"Angriff · Schritt "+tick);
                }
                var b=s.View.Map.Zones[1].Cell;
                void CheckLabels()
                {
                    if (!pictures) return;
                    var selected=s.Selection.ToArray();
                    var settings=active.AttackSettings;
                    int count=s.DraftCount;
                    var points=active.CheckRouteLabels();
                    if (s.Match.Tick==0 && s.Agenda.Length==0 && settings.Goal==b)
                        Require(points.Length>0,"Wegvergleich bei freier Fläche");
                    foreach (var point in points)
                    {
                        PointOrder(point);
                        Require(active.PointerOrder==null,"Befehlsvorschau durch Wegtafel");
                        Click(point);
                        Click(point,shift:true);
                        Click(point,MouseButton.Right);
                        Require(s.Selection.SequenceEqual(selected) && active.AttackSettings==settings &&
                            s.DraftCount==count,"Klick durch Wegtafel");
                    }
                    GD.Print($"WEGTAFEL {army} {size} {s.Match.Tick} {points.Length}");
                }
                void CheckShell()
                {
                    var v=s.View;
                    var warning=s.Danger(v,s.ScheduleFor(v),s.FirePreview(v,b,0,true));
                    Require(s.Planning && v.Own.Any(v.OwnBlastRisk) && Main.FireNotice(warning).Contains("im Flug"),
                        $"F6 · {army} · Schritt {v.Tick} · {warning}");
                    var label=active.AttackStatus(1);
                    Require(active.FieldArea.Encloses(label) && !active.AttackBox.Intersects(label) &&
                        active.FieldArea.HasPoint(active.Screen(b)) && !active.AttackBox.HasPoint(active.Screen(b)) &&
                        active.Fonts.Interface.GetStringSize(Main.FireNotice(warning),fontSize:13).X<=329,
                        $"F6 verdeckt B oder Warnung · {army} · {size} · {label} · {active.AttackBox}");
                }
                void CheckLine(FireDanger stage)
                {
                    var preview=s.FirePreview(s.View,b,active.AttackSettings.Delay,true);
                    var warning=s.Danger(s.View,s.Agenda,preview,out var hit);
                    var notice=Main.FireNotice(warning,hit);
                    int line=active.AttackSettings.Delay switch
                    {
                        3=>4,
                        8 when army==Side.Gold=>3,
                        _=>army==Side.Blue ? 1 : 2
                    };
                    Require(warning==stage && notice.StartsWith($"Zug 1 · Linie {line} · Weg") &&
                        active.Fonts.Interface.GetStringSize(notice,fontSize:13).X<=329,
                        $"Feuerwalze · {army} · {size} · {notice}");
                    if (pictures) active.CheckFireMarkers(line,s.Agenda.First().Leader,true);
                }
                Tap(53,155);
                Tap(62,55);
                for (int i=0;i<3;i++) Tap(269,110);
                await Picture("Vorschau-3");
                CheckLine(FireDanger.Preview);
                Tap(309,110);
                await Picture("Vorschau-8");
                CheckLine(FireDanger.Preview);
                for (int i=0;i<11;i++) Tap(309,110);
                Require(active.AttackSettings.Delay==60,"Grenze der Startzeit");
                await Picture("Vorschau-Ungueltig");
                if (pictures) active.CheckFireMarkers(army==Side.Blue ? 1 : 3,s.Agenda.Single().Leader,false);
                for (int i=0;i<12;i++) Tap(33,110);
                Tap(309,110);
                Tap(309,110);
                Tap(269,110);
                Tap(269,110);
                Tap(53,155);
                Tap(269,110);
                Tap(269,110);
                await Picture("Vorschau");
                CheckLine(FireDanger.Preview);
                Tap(55,266);
                Require(s.Agenda is [{Number:1,Due:0},{Number:2,Due:48},{Rolling:true,Due:56}],
                    "Direktmarsch mit Reserve und Walze");
                await Picture("Walze");
                CheckLine(FireDanger.Planned);
                Tap(307,388);
                AdvanceTo(army==Side.Blue ? 57 : 87);
                Press(Key.F6);
                CheckShell();
                await Picture("Einschlag");
                CheckLabels();
                Tap(55,266);
                Tap(307,388);
                Press(Key.F7);
                string cease=s.History.Moments[active.HistoryIndex].Event;
                Require(cease.StartsWith("Planwechsel · Alle Geschütze · Feuerstopp") && !cease.EndsWith(" · Feuer"),
                    "Feuerstopp nach Auswahlwechsel im Rückblick");
                Require(active.HistoryLabel(cease)=="Alle Geschütze · Feuerstopp …",
                    "Feuerstopp vollständig in der Ereignisliste");
                await Picture("Feuerstopp-F7");
                Press(Key.F7);
                Press(Key.F6);
                CheckShell();
                Require(s.Match.ActiveBarrage(army)==null,"Feuerstopp übernommen");
                await Picture("Stopp");
                CheckLabels();
                Tap(307,388);
                AdvanceTo(s.Match.Tick+Battle.WarningTicks);
                Require(s.Danger(s.View,s.Agenda,s.FirePreview(s.View,b,0,true))==FireDanger.None,
                    "Entwarnung nach letztem Einschlag");
                active.ResetSerreTest();
                Press(Key.Enter);
                Tap(307,388);
                AdvanceTo(1061);
                Require(s.Opportunity(s.View)?.Contains("reicht nicht mehr")==true,"Haltefrist");
                await Picture("Frist");
                AdvanceTo(1200);
                Require(s.Ended && journal.Attack is { Won:false } timeout && timeout.FirstCaptureB(army)==(true,null),
                    "Zeitablauf ohne Einnahme von B");
                void PlanRoute(bool hollow)
                {
                    Tap(47,hollow ? 188 : 155);
                    Tap(309,110);
                    Tap(55,266);
                    Tap(62,55);
                    Tap(309,110);
                    Tap(53,155);
                    Require(s.Agenda is [{Number:1,Due:0},{Rolling:true,Due:20},{Number:2,Due:40}] &&
                        s.Agenda[0].Sheltered==hollow,"Drei Zeitaufträge für den Wegvergleich");
                }
                async Task<int?> CompleteAttack(bool captureFire)
                {
                    Tap(307,388);
                    Require(!s.Planning && !s.Match.Paused,"Plan starten");
                    int? first=null;
                    for (int i=0;i<1201 && !s.Ended;i++)
                    {
                        active._Process(Session.StepSeconds);
                        if (s.View.Control[1]==army) first??=s.Match.Tick;
                        if (captureFire && i==32) await Picture("Feuer");
                    }
                    Require(s.Ended && s.Match.Journal!.Report!=null && File.Exists(JournalPath),"Einsatz abgeschlossen");
                    return first;
                }
                // Change only the first platoon's route between the two runs.
                active.ResetSerreTest();
                Press(Key.Enter);
                PlanRoute(false);
                int? directB=await CompleteAttack(false);
                var previous=journal.Attack!;
                Press(Key.F7);
                Require(s.Ended && directB!=null && previous.FirstCaptureB(army)==(true,directB) &&
                    active.HistoryComparison?.Contains("B nicht eingenommen")==true,"Direkter Weg nach Zeitablauf");
                Press(Key.F7);
                active.ResetSerreTest();
                Press(Key.Enter);
                var behind=s.View.Board.Cells().Select(active.Screen).First(p=>
                    active.AttackBox.Grow(-16).HasPoint(p) && active.FieldArea.HasPoint(p));
                PointOrder(behind);
                Click(behind,MouseButton.Right);
                Click(behind,ctrl:true);
                Require(s.DraftCount==0 && active.PointerOrder==null,"Keine Kartenbefehle durch das Planfenster");
                var free=ClearFields(active,s.View.Members(1).First())
                    .Select(active.Screen).First(p=>!active.AttackBox.HasPoint(p));
                Click(free,shift:true);
                Click(free,shift:true,twice:true);
                Require(s.DraftCount==0,"Umschalt-Doppelklick wählt nur das Planziel");
                var target=active.AttackSettings.Goal;
                Press(Key.F6);
                Press(Key.M);
                Press(Key.F6);
                Require(active.AttackSettings.Goal==target,"Freies Ziel beim Einblenden verloren");
                Click(active.Screen(b),shift:true);
                Require(active.AttackSettings.Goal==b,"Ziel B auf der Karte wählen");
                PointOrder(free);
                Require(active.PointerOrder!=null,"F6 beendet die vorherige Zielwahl");
                await Picture("Plan");
                CheckLabels();
                PlanRoute(true);
                var planned=s.Agenda.ToArray();
                var settings=active.AttackSettings;
                Press(Key.F6);
                await Frame();
                Require(s.Planning && s.Agenda.SequenceEqual(planned),"F6 schließt nur das Planfenster");
                Press(Key.F6);
                await Frame();
                Require(s.Planning && s.Agenda.SequenceEqual(planned) && active.AttackSettings==settings,
                    "F6 behält Ziel, Startzeit, Reihenfolge und Empfänger");
                await Picture("Befehle");
                CheckLabels();
                var selection=s.Selection.ToArray();
                Click(active.PlanControl(2));
                Require(active.ConfirmingDiscard && s.Match.Paused,"Bestätigung bei Verwerfen per Klick");
                await Picture("Verwerfen");
                bool left=false;
                active.ConfirmLeave(()=>left=true);
                Require(!left,"Fenster schließen schützt den Entwurf");
                var exit=active.GetChildren().OfType<ConfirmationDialog>().Single(d=>d.Visible);
                exit.GetCancelButton().EmitSignal(BaseButton.SignalName.Pressed);
                await Frame();
                Require(!left && active.ConfirmingDiscard && s.Agenda.SequenceEqual(planned),
                    "Abgebrochenes Schließen erhält die vorherige Rückfrage und den Entwurf");
                Click(active.ConfirmationButton(0).GetCenter());
                Require(!active.ConfirmingDiscard && active.AttackSettings==settings && s.Agenda.SequenceEqual(planned),
                    "Abbrechen erhält den geöffneten Plan");
                Press(Key.Escape);
                Require(!active.AttackSettings.Open && s.Selection.SetEquals(selection) && s.Agenda.SequenceEqual(planned),
                    "Esc schließt zunächst nur F6");
                Press(Key.Escape);
                Require(s.Selection.Count==0 && !active.ConfirmingDiscard && s.Planning,"Esc hebt die Auswahl auf");
                foreach (var key in new[]{Key.Enter,Key.Escape})
                {
                    Press(Key.Escape);
                    Require(active.ConfirmingDiscard && s.Match.Paused,"Entwurf vor dem Verwerfen schützen");
                    Press(key);
                    Require(!active.ConfirmingDiscard && s.Planning && s.Match.Paused && s.Agenda.SequenceEqual(planned),
                        "Eingabe oder Esc erhält alle Zeitaufträge");
                }
                Press(Key.F6);
                Require(active.AttackSettings==settings && s.Agenda.SequenceEqual(planned),"Entwurf nach Abbruch wieder öffnen");
                Tap(309,110);
                Tap(55,389);
                Require(s.Agenda is [{Rolling:true},{Number:2},{Number:1}],"Zug 1 nach hinten verschieben");
                Tap(201,389);
                Require(s.Agenda is [{Rolling:true},{Number:2}],"Streichen bleibt beim verschobenen Zug");
                Click(active.PlanControl(1));
                Click(active.PlanControl(1));
                Require(s.Agenda is [{Number:1,Due:0},{Rolling:true},{Number:2}],"Zeitänderungen zurücknehmen");
                int? firstB=await CompleteAttack(true);
                string saved=File.ReadAllText(JournalPath);
                Require(SerreJournal.Decode(saved)?.Attack?.Moments.Length>0,"Zugbuch");
                await Frame();
                await Picture("Ende");
                Press(Key.F7);
                bool Shows(string line,JournalReport report) => line.Contains($"{report.Lost} gefallen") &&
                    line.Contains($"{report.ReadyCount} einsatzbereit") &&
                    line.Contains(report.NeedsRelief ? "Wache für 12 s" : "Zug sofort") &&
                    active.Fonts.Interface.GetStringSize(line,fontSize:15).X<=932;
                Require(active.HistoryComparison?.Split('\n') is [var current,var old] &&
                    firstB is {} acquired && current.Contains($"B erstmals nach {LessonRecords.Time(acquired)}") &&
                    directB is {} direct && old.Contains($"B erstmals nach {LessonRecords.Time(direct)}") &&
                    Shows(current,journal.Attack!) && Shows(old,previous),
                    $"Serre · {army} · {size} · {active.HistoryComparison}");
                var capture=s.History.Moments.ToList().FindIndex(m=>m.Event.Contains("B erobert"));
                if (capture>=0)
                    Click(active.HistoryBox.Position+new Vector2(24+562f*capture/(s.History.Moments.Count-1),380));
                else Click(active.HistoryBox.Position+new Vector2(700,107));
                await Picture("Rueckblick");
                Press(Key.F7);
                Require(saved==File.ReadAllText(JournalPath),"Betrachten ändert den Bericht");
                var next=active.FindChildren("*","Button",owned:false).Cast<Button>()
                    .Single(b=>b.IsVisibleInTree() && b.Text=="Zur Verteidigung");
                await Frame();
                Click(next.GetGlobalTransform()*(next.Size*.5f));
                await Frame();
                Require(game!=active && game!.Current.Player==army &&
                    game.Current.Match.Journal is { Defending:true } run &&
                    run.Team.SequenceEqual(SerreJournal.Roster(journal.Attack)),"Folgeaufstellung");
                await Picture("Linie");
                Press(Key.F7);
                Require(game!.HistoryMap.Zones[1].Cell==Battle.AttackGround.Zones[1].Cell &&
                    game.HistoryMap.Zones[1].Cell!=game.Location.Zones[1].Cell,"Historische Position von B");
                Press(Key.F7);
                Return();
                await Frame();
                Require(stars.SequenceEqual(sommeStars.Concat(winterStars)),"Sterne unverändert");
                GD.Print($"ANGRIFF {army} OK");
            }
            GetTree().Quit();
        }
        catch (Exception e) { GD.PrintErr(e); GetTree().Quit(1); }
        finally
        {
            if (sounds.IsTest)
                foreach (var army in Enum.GetValues<Side>())
                    File.Delete(ProjectSettings.GlobalizePath($"{journalTestFile}.serre-angriff-{army}"));
        }
    }
}
