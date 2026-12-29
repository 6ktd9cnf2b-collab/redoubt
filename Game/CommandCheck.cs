using Godot;
using Redoubt;
using System;
using System.Linq;
using System.Threading.Tasks;

public partial class Lobby
{
    private Vector2 InfantryOrder(Main active,OrderKind? kind,int? zone=null)
    {
        if (zone!=null || !active.OrderRect(kind).HasArea())
            Click(active.MenuFor(kind).GetCenter());
        return zone is int index ? active.ZoneButton(index).GetCenter() : active.OrderRect(kind).GetCenter();
    }

    private async Task CheckCommandPanel(Main active, Piece[] units, bool capture)
    {
        var match = active.Current;
        var ids = units.Select(p => p.Id).ToArray();
        Vector2 Unit(int index) => active.Marker(units[index]);
        Vector2 Action(OrderKind? kind) => InfantryOrder(active,kind);
        void Check(bool ok,string detail)
        {
            if (!ok)
                throw new Exception($"Auswahl {active.Location.Name} {match.Player} · {detail}");
        }

        DisbandStartingPlatoon(active);
        Click(Unit(0));
        Click(Unit(1),shift:true);
        Check(match.Selection.SetEquals(ids[..2]),"Mausauswahl");
        Press(Key.Key3,meta:true);
        Press(Key.Key2,alt:true);
        Check(match.Selection.SetEquals(ids[..2]) && active.SelectedBlueprint==null,"Keine Gruppen- oder Baukürzel");
        Press(Key.Q);
        Check(match.Selection.SetEquals(ids),"Mobile Auswahl");
        if (capture) await Capture($"{active.Location.Name}-Auswahl");
        Click(active.FoldButton.GetCenter());
        Press(Key.Key3,alt:true);
        Check(match.Selection.SetEquals(ids),"Auswahl bei ausgeblendeter Liste");
        if (capture) await Capture($"{active.Location.Name}-OhneListe");
        Click(active.FoldButton.GetCenter());

        Click(Action(OrderKind.Attack));
        Check(match.View.Own.All(p=>p.Target==null),"Verdecktes Ziel");
        Click(Action(OrderKind.Retreat));
        Check(match.View.Own.Any(p=>p.Assignment?.Kind==OrderKind.Retreat),"Rückzug");
        Click(Action(OrderKind.Stop));
        Check(match.View.Own.All(p=>p.Target==null && p.Assignment==null),"Halt");
        Press(Key.T);
        Press(Key.Space);
        Press(Key.S);
        Check(match.Match.Paused && match.View.Own.Any(p=>p.Assignment!=null),"Auftrag in Pause");
        Press(Key.Space);
        Press(Key.S);
        Check(match.View.Own.All(p=>p.Target==null),"Halt nach Pause");

        // Make contact through normal play. The HQ marker alone must not count.
        Click(Unit(0));
        Click(Unit(1),shift:true);
        Click(active.Screen(active.Location.Base(match.Computer)),MouseButton.Right);
        for (int tick=0; tick<400 && !match.View.Contacts.Any(p=>match.View.Visible(p.Cell)); tick++)
            active._Process(.25);
        Click(Action(OrderKind.Attack));
        Check(match.View.Own.Any(p=>p.Assignment?.Kind==OrderKind.Attack),"Feind angreifen");
        Press(Key.S);
        Press(Key.F);
        Check(match.View.Own.Any(p=>p.Assignment?.Kind==OrderKind.Attack),"Angriff per Taste");
        Click(Action(null));
        Press(Key.F);
        if (capture)
        {
            for (int i=0; i<8; i++)
                active._Process(.06);
            await Capture($"{active.Location.Name}-Angriff");
        }
        Press(Key.C);
        RestartGame();
        Check(match.Selection.Count==0,
            "Neustart");
        await CheckBuildings(active,capture);
        RestartGame();
        GD.Print($"AUSWAHL OK {active.Location.Name} {match.Player}");
    }
}

public partial class Main
{
    internal string OrderMessage => message;
    internal string ReleaseLabel => Caption(release);
    internal string BladeLabel => BayonetLabel();
    internal string? PointerOrder => CursorOrder(out _,out _,out _);
    internal string? BatteryStatus => GunStatus(SelectedGuns());
    internal string SelectedActivity => Activity(Commands.Units.Single(),view.Tick);
    internal bool OffersAssault => Commands.All.Contains(assault) || CanPlot(OrderKind.Assault,UnitScope.Ground);
    internal bool OffersRecruits => TrainingAnchor()!=null || Commands.All.Any(o=>o.Action==Management.Reinforce);
    internal string OrderPrompt => PlotHint();
    internal string WheelCaption(int index) => WheelLabel(WheelChoices(heldOrder!.Target)[index]!,heldOrder.Target);
    internal Vector2 WheelPoint(int index) => WheelCenter+Vector2.FromAngle(index*Mathf.Pi/4)*70;
}

public partial class Lobby
{
    private void PointOrder(Vector2 at,bool alt=false,bool shift=false)
    {
        using var motion=new InputEventMouseMotion { Position=at,GlobalPosition=at,AltPressed=alt,ShiftPressed=shift };
        GetViewport().PushInput(motion,true);
    }

    private static Cell[] ClearFields(Main active,Piece troop)
    {
        var view=active.Current.View;
        return view.Board.Cells().Where(c=>view.Board.Open(c) && !view.Shelter(c) &&
            active.FieldArea.Grow(-36).HasPoint(active.Screen(c)) && view.Own.All(p=>p.Cell.Distance(c)>2) &&
            view.Map.Zones.All(z=>z.Cell.Distance(c)>3) && view.Board.Route(troop.Cell,c)!=null)
            .OrderBy(c=>c.Distance(troop.Cell)).Take(3).ToArray();
    }

    private int PickStartingPlatoon(Main active)
    {
        var session=active.Current;
        var start=session.View;
        string label=$"{start.Map.Name} · {active.Stage?.Name} · {session.Player}";
        Require(start.Platoons.Length>0 && start.Platoons.All(g=>g.Tactic==MarchTactic.Flexible) &&
            (!start.Map.IsNimy || start.Platoons.Length==3),label+" · Startzüge mit flexibler Marschtaktik");
        var keys=KeySheet();
        void CheckKeys(int section,params string[] names)
        {
            foreach (var name in names)
            {
                var line=bindings[section].Single(row=>row.StartsWith(name+"|"));
                Require(keys[section].Contains(line),label+" · F1 · "+name);
            }
        }
        CheckKeys(0,"Z","S","J","M","U","D","V");
        CheckKeys(1,"Z + Ziffer","Shift + Z + Nr.","Zugmenü","Doppelklick","Shift + Rechtsklick");
        Require(keys[5].Any(row=>row.StartsWith("F3|"))==session.Match.Rules.SwitchSides,
            label+" · F3 nur bei freiem Seitenwechsel");
        PickByNumber(Key.Key1);
        Require(session.Selection.SetEquals(start.Members(1).Select(p=>p.Id)) && session.Selection.Count>0,
            label+" · Z + 1");
        PickByNumber(Key.Key0);
        Require(session.Selection.SetEquals(start.Members(1).Select(p=>p.Id)) &&
            session.View.Platoons.SequenceEqual(start.Platoons),label+" · freie Zugnummer 10");
        PickByNumber(Key.Key1,shift:true);
        Require(session.Selection.Count==0,label+" · Umschalt + Z + 1 abwählen");
        PickByNumber(Key.Key1,shift:true);
        if (start.Platoons.Length>1) PickByNumber(Key.Key2,shift:true);
        Require(session.Selection.SetEquals(start.Members(1).Concat(start.Members(2)).Select(p=>p.Id)),
            label+" · Umschalt + Z + Ziffer");
        int number=Math.Min(start.Platoons.Length,3);
        Click(active.SidebarRow(number-1).GetCenter());
        Require(session.Selection.SetEquals(start.Members(number).Select(p=>p.Id)) &&
            session.View.Platoons.SequenceEqual(start.Platoons),label+" · Zugzeile ohne versehentlichen Z-Auftrag");
        active.CheckSection(Main.OrderMenu.General,"Vorrücken","Angreifen","Deckung","Halten","Rückzug");
        Click(active.ListButton(Main.OrderMenu.Platoon).GetCenter());
        Require(active.MenuFits(Main.OrderMenu.Platoon) && active.OffersRecruits!=start.Map.FixedRoster,
            label+" · Zugmenü und Nachbestellung");
        return number;
    }

    private async Task CheckPlatoonControls(Main active,string? picture=null)
    {
        int number=PickStartingPlatoon(active);
        var session=active.Current;
        foreach (var (tactic,caption) in new[]{(MarchTactic.Objective,"Auftragsorientiert"),
            (MarchTactic.Bounding,"Überschlagend"),(MarchTactic.Closed,"Geschlossen"),(MarchTactic.Flexible,"Flexibel")})
        {
            Click(active.ManagementEntry(Main.Management.Tactic).GetCenter());
            var selected=session.View.Platoons.Single(g=>g.Number==number);
            Require(selected.Tactic==tactic && selected.TacticLabel==caption &&
                session.View.Platoons.Where(g=>g.Number!=number).All(g=>g.Tactic==MarchTactic.Flexible),
                active.Location.Name+" · Taktik · "+caption);
            if (picture!=null && tactic==MarchTactic.Bounding) await Capture(picture);
        }
        Press(Key.Escape);
        Require(!active.CommandsOpen && session.Selection.Count>0,"Esc schließt zuerst das Zugmenü");
        if (active.NimyButtons) Press(Key.Escape);
        Press(Key.Escape);
        Require(session.Selection.Count==0 && !session.Match.Paused,"Nach der Zugwahl weiterspielen");
    }

    private void CheckPlatoonHalt(Main active)
    {
        var session=active.Current;
        PickByNumber(Key.Key1);
        if (session.View.Control.Any(side=>side!=session.Player)) Press(Key.Z);
        else Click(active.ZoneBadge(0),MouseButton.Right);
        var order=session.View.Platoons[0].Order;
        Require(order is { Task:Mission.Capture },active.Location.Name+" · Ziel einnehmen");
        Press(Key.S);
        Require(active.ReleaseLabel=="Fortsetzen" && session.View.Members(1).All(p=>p.Halted),
            active.Location.Name+" · S hält den Zug");
        Press(Key.J);
        Require(session.View.Platoons[0].Order==order && session.View.Members(1).All(p=>!p.Halted),
            active.Location.Name+" · J setzt den Zugauftrag fort");
    }

    private async Task CheckOrderInputs()
    {
        foreach (var army in Enum.GetValues<Redoubt.Side>())
        foreach (var map in new[]{Somme.Beaumont,Somme.Pozieres,Uschok.Map})
        {
            SetMode(map.IsWinter ? 2 : map==Somme.Beaumont ? 0 : 1);
            Choose(Practice.Maps.ToList().IndexOf(map));
            if (map.IsWinter) practiceSetup=Layouts;
            SetSide(army);
            Start();
            var active=game ?? throw new Exception("Befehlsprüfung nicht gestartet");
            active.SetProcess(false);
            await Frame();
            var session=active.Current;
            Require(session.Player==army,"Spielseite");
            if (session.Match.Paused) Press(Key.Enter);
            if (map.IsWinter)
            {
                Require(!active.CanRepeatBattle,"Keine Neuauslosung in der freien Übung");
                Require(RollingSetup && active.Location.WinterExercise,"Feuerwalze am Pass");
                PickByNumber(Key.Key1);
                Require(session.Selection.Count==8 && !active.OffersAssault && !active.OffersRecruits,
                    "Keine Sturmziele oder Nachbestellungen am Pass");
                Press(Key.G);
                Require(active.OrderMessage.Contains("nicht verfügbar") && session.View.Platoons.Single().Order==null,
                    "Grabenangriff am Pass");
                Press(Key.Key1);
                Require(active.OrderMessage.Contains("fest vorgegeben") && session.View.Training.Count==0,
                    "Feste Aufstellung am Pass");
            }
            else
            {
                Require(active.Location==(map==Somme.Beaumont ? map : Somme.TrenchMaps[1]),"Gefechtskarte");
                CheckBattleRestart(active);
                CheckMixedOrders(active);
                if (map==Somme.Beaumont) CheckBarracksPreview(active);
            }
            GD.Print($"BEFEHLE OK · {active.Location.Name} · {army}");
            Return();
            await Frame();
        }
        // The normal restart here uses the same draw as a non-scripted game.
        SetMode(3);
        Choose(Practice.Maps.ToList().IndexOf(Somme.Beaumont));
        Start();
        var front=game!;
        front.SetProcess(false);
        await Frame();
        Press(Key.Enter);
        void Finish()
        {
            for (int round=0;round<6 && !front.Current.Ended;round++) front._Process(75);
            Require(front.Current.Ended,"Frontvergleich · "+front.Current.Match.Seed);
        }
        Finish();
        int seed=front.Current.Match.Seed;
        Press(Key.R);
        Require(front.Current.Match.Seed!=seed && front.Current.Match.Tick==0,"Neue Lage nach Partieende");
        Finish();
        Press(Key.F7);
        Require(front.HistoryComparison?.Contains("Neue Lage")==true,"Neuauslosung in F7 erkennen");
        Press(Key.Escape);
        Return();
        await Frame();
    }

    private void CheckBattleRestart(Main active)
    {
        var session=active.Current;
        var original=session.Match;
        var options=session.View.Options;
        var player=session.Player;
        Require(active.CanRepeatBattle,"Gleiche Lage im Einzelgefecht");
        active._Process(1);
        Press(Key.R);
        Require(active.ConfirmingRestart,"Neustart noch nicht bestätigt");
        if (player==Redoubt.Side.Blue)
            Click(active.ConfirmationButton(2).GetCenter());
        else
        {
            Press(Key.Tab,shift:true);
            Press(Key.Enter);
        }
        Require(!active.ConfirmingRestart && session.Match!=original && session.Match.Seed==original.Seed &&
            session.Match.Tick==0 && session.Player==player && session.View.Options==options,"Gleiche Lage wiederholen");
        RestartGame();
        Require(session.Match.Tick==0 && session.Match.Seed!=original.Seed &&
            session.Player==player && session.View.Options==options,"Neustart mit anderer Lage");
    }

    private void DisbandStartingPlatoon(Main active)
    {
        var session=active.Current;
        var units=session.View.Own.Where(p=>p.Kind.GroundTroop()).ToArray();
        PickByNumber(Key.Key1);
        Require(session.Selection.SetEquals(units.Select(p=>p.Id)),"Startzug nach Neustart");
        Click(active.ListButton(Main.OrderMenu.Platoon).GetCenter());
        Click(active.ManagementEntry(Main.Management.Disband).GetCenter());
        Require(session.View.Platoons.Length==0,"Startzug für Einzelbefehle auflösen");
    }

    private void CheckMixedOrders(Main active)
    {
        DisbandStartingPlatoon(active);
        var session=active.Current;
        var units=session.View.Own.Where(p=>p.Kind.GroundTroop()).ToArray();
        var troop=units[2];
        Piece Single() => session.View.Own.Single(p=>p.Id==troop.Id);
        session.Select([troop.Id],false);
        var goal=ClearFields(active,troop).First();
        var point=active.Screen(goal);
        CheckPointer(active,point,"Vorrücken");
        Click(point,MouseButton.Right);
        Require(Single().Target==goal && active.ActiveOrder(Key.M) && active.SelectedActivity=="Rückt vor",
            "Rechtsklick zeigt Vorrücken");
        Press(Key.M);
        Click(point);
        Require(Single().Target==goal && Single().Assignment is MarchOrder && active.ActiveOrder(Key.M) &&
            active.SelectedActivity=="Rückt vor","M zeigt Vorrücken");
        foreach (bool mouse in new[]{false,true})
        {
            if (mouse) { Press(Key.M); Click(point); }
            Press(Key.S);
            Require(Single().Halted && active.ReleaseLabel=="Freigeben","Einzelhalt beendet das Ziel");
            if (mouse) Click(active.DirectButton(Key.J).GetCenter());
            else Press(Key.J);
            Require(!Single().Halted && Single().Target==null && active.OrderMessage.Contains("Freigegeben"),
                "Einzelhalt freigeben");
        }

        session.Select(units.Take(2).Select(p=>p.Id),false);
        Click(active.ListButton(Main.OrderMenu.Platoon).GetCenter());
        Click(active.ManagementEntry(Main.Management.Enlist).GetCenter());
        PickByNumber(Key.Key1);
        Click(active.ZoneBadge(0),MouseButton.Right);
        Require(session.View.Platoons.Single().Order?.Zone==0,"Zugauftrag A");
        session.Select([troop.Id],true);
        Press(Key.M);
        Require(active.OrderPrompt.Contains("1 Zug") && active.OrderPrompt.Contains("1 Einzelmarsch"),
            "Zug und Einzelmarsch vor dem Klick");
        Click(point);
        Require(session.View.Platoons.Single().Order is {Task:Mission.Position} job && job.Goal==goal &&
            session.View.Members(1).All(p=>!p.Directed) && Single().Assignment is MarchOrder march &&
            march.First!=goal && march.First.Within(goal,2) && active.OrderMessage.Contains("1. Zug") && active.OrderMessage.Contains("1 von 1"),
            $"Zug und freier Trupp · {active.OrderMessage}");
        active.BeginPlan();
        Press(Key.Key1,meta:true);
        Press(Key.Key1,alt:true);
        Require(session.Selection.Count==3 && session.DraftCount==0 && active.SelectedBlueprint==null,
            "Entfallene Gruppenkürzel in der Planung");
        PickByNumber(Key.Key1);
        Require(session.Selection.Count==2,"Zugwahl in der Planung");
        Click(active.PlanControl(2));
        foreach (bool mouse in new[]{true,false})
        {
            Press(Key.S);
            Require(active.ReleaseLabel=="Fortsetzen" && session.View.Members(1).All(p=>p.Halted),
                "Zughalt mit gespeichertem Ziel");
            if (mouse) Click(active.DirectButton(Key.J).GetCenter());
            else Press(Key.J);
            Require(session.View.Members(1).All(p=>!p.Halted) && session.View.Platoons.Single().Order?.Goal==goal &&
                active.OrderMessage.Contains("fortgesetzt"),"Zug setzt Marsch fort");
        }
    }

    private void CheckBarracksPreview(Main active)
    {
        var session=active.Current;
        var match=session.Match;
        for (int i=0;i<2;i++)
        {
            var view=session.View;
            var at=view.Board.Cells().Where(c=>Battle.PlacementError(view,Kind.Barracks,c)==null)
                .MinBy(c=>c.Distance(view.Map.Base(view.Side)));
            Require(match.Build(view.Side,Kind.Barracks,at)==null,"Kasernen errichten");
        }
        active._Process(Kind.Barracks.Info().Seconds);
        var posts=session.View.Own.Where(p=>p.Kind==Kind.Barracks).OrderBy(p=>p.Id).ToArray();
        Click(active.BuildingSlot(1).GetCenter());
        Require(active.MenuKey(posts[0],Kind.Pioneer)=="P","Kürzel an ausgewählter Kaserne");
        PointOrder(active.BuildingSlot(2).GetCenter());
        var menu=active.CheckBuildMenu(Kind.Barracks);
        Require(menu.Site.Id==posts[1].Id && active.MenuKey(menu.Site,Kind.Pioneer)=="","Vorschau ohne fremdes P");
        Press(Key.P);
        Require(session.View.Training[posts[0].Id].Current==Kind.Pioneer &&
            !session.View.Training.ContainsKey(posts[1].Id),"P bestellt in der Auswahl");
        PointOrder(active.BuildingSlot(2).GetCenter());
        Click(active.CheckBuildMenu(Kind.Barracks).Button(0,0).GetCenter());
        Require(session.View.Training[posts[1].Id].Current==Kind.Pioneer,"+1 bestellt in der Vorschau");
    }
}
