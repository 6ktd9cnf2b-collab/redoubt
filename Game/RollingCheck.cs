using Godot;
using Redoubt;
using System;
using System.Linq;
using System.Threading.Tasks;
using Side = Redoubt.Side;

public partial class Lobby
{
    private async Task CheckRolling()
    {
        try
        {
            await Frame();
            var args=OS.GetCmdlineUserArgs();
            bool pictures=args.Contains("--bildtest");
            if (pictures)
            {
                Require(RenderingServer.GetRenderingDevice()!=null,"Bildtest braucht einen Renderer");
                await CheckStartSize();
                if (args.Contains("--klein")) await TestWindow();
            }
            else GetWindow().Size=new(1280,800);
            await Frame();
            async Task Picture(string name)
            {
                if (!pictures) return;
                await Drawn();
                await Capture($"Walze-{side}-{name}");
            }
            SetMode(2);
            Choose(Practice.Maps.ToList().IndexOf(Somme.Serre));
            void Pick(Button b) => Click(b.GetGlobalRect().GetCenter());
            foreach (var army in Enum.GetValues<Side>())
            {
                Pick(sides[(int)army]);
                Pick(practiceSetups[2]);
                await Frame();
                Require(RollingSetup && Map==Somme.SerreSections && side==army,"Übungsvariante");
                await Picture("Auswahl");
                Pick(start);
                var active=game ?? throw new Exception("Übung nicht gestartet");
                active.SetProcess(false);
                var session=active.Current;
                var match=session.Match;
                await Frame();
                await Picture("Einweisung");
                Press(Key.Enter);
                Require(match.DrillAttacker==army && !match.Paused && !match.Rules.UnlimitedSupply &&
                    match.Campaign==null && session.View.Platoons.Length==1,"Aufstellung");
                CheckDoubleTarget(active);
                var battery=session.View.Batteries.Single();
                Require(battery.Guns.Length==2,"Feuerwalze als eine Batterie");
                PickByNumber(Key.Key1,prefix:Key.B);
                Require(session.Selection.SetEquals(battery.Guns.Select(p=>p.Id)) && active.SelectedBlueprint==null,
                    "B1 wählt beide Haubitzen");
                Click(active.SidebarRow(1).GetCenter(),shift:true);
                Require(session.Selection.Count==0,"Batterie über die Seitenleiste abwählen");
                Click(active.Marker(battery.Guns[0]));
                Require(session.Selection.Count==2,"Modell wählt gesamte Batterie");
                active.CheckStripSelection();
                var label=active.BatteryMarker(1);
                Click(label);
                Click(label,twice:true);
                Require(session.Selection.SetEquals(battery.Guns.Select(p=>p.Id)) && session.View.Own
                    .Where(p=>p.Kind.Artillery()).SequenceEqual(battery.Guns),"Doppelklick auf Batterieschild");
                Press(Key.F,shift:true);
                Click(active.ExercisePoint(Map.Zones[1].Cell));
                Require(session.View.Batteries.Single().Guns.All(g=>g.Assignment is FireOrder
                    { Mode:OrderKind.Barrage,Section.Length:1 }),"Umschalt + F auf ein Grabenfeld");
                Press(Key.S);
                Click(active.Special("Feuerstoß").GetCenter());
                Click(active.ExercisePoint(Map.Zones[1].Cell));
                Require(session.View.Batteries.Single().Guns.All(g=>g.Assignment is FireOrder
                    { Mode:OrderKind.Salvo }),"Feuerstoß auf ein Feld");
                Press(Key.S);
                Press(Key.Escape);
                void Button(int i) => Click(active.FireButton(i).GetCenter());
                Button(0); Button(1); Button(2); Button(3);
                Require(match.Rolling is { Start:40,Slow:true,Reverse:true },"Vorplanung");
                Require(session.BeginPlan(),"Planung während des Countdowns");
                Button(3);
                session.FinishPlan(false);
                Require(match.Rolling!=null && session.View.Batteries.Single().Guns.All(p=>p.Assignment is FireOrder),
                    "Verwerfen erhält Feuerwalze");
                Button(3);
                Require(match.Rolling==null && session.View.Own.All(p=>p.Assignment is not FireOrder),"Widerruf");
                Button(0); Button(0); Button(0); Button(1); Button(2);
                await Picture("Vorschau");
                Button(3);
                Require(match.Rolling is { Start:20,Slow:false,Reverse:false },"Start");
                void Until(int tick)
                {
                    for (int i=match.Tick;i<tick;i++) active._Process(Session.StepSeconds);
                    Require(match.Tick==tick,"Spieluhr");
                }
                Until(30);
                session.Select(session.View.Members(1).Select(p=>p.Id),false);
                Click(active.ZoneBadge(1),MouseButton.Right);
                Require(session.View.Platoons.Single().Order?.Zone==1,"Anmarsch auf B");
                Until(51);
                await Picture("Vormarsch");
                Press(Key.F3);
                Require(active.Player==army.Other() && match.Rolling!=null,"Seitenwechsel");
                await Picture("Gegenüber");
                Press(Key.F3);
                Button(3);
                Require(match.Rolling==null && session.View.Ammunition==Battle.StartingAmmunition-14,"Abbruch");
                Until(80);
                Require(session.View.Ammunition==10,"Kein weiterer Schuss");
                Press(Key.R);
                Require(session.Match!=match && session.Match.Rolling==null && session.Match.Tick==0 &&
                    session.View.Ammunition==Battle.StartingAmmunition,"Neustart");
                if (session.Match.Paused) Press(Key.Enter);
                var troops=session.View.Members(1).ToArray();
                session.Select(troops.Select(p=>p.Id),false);
                active._Process(0);
                active.CheckMissionButtons(troops.Length);
                active.CheckOrderLayout();
                Press(Key.S);
                Press(Key.C);
                var anchor=troops.Single(p=>p.Id==session.View.Platoons.Single().Leader);
                var point=anchor.Cell with { Y=anchor.Cell.Y-4 };
                Click(active.ListButton(Main.OrderMenu.Platoon).GetCenter());
                Require(active.CommandsOpen,"Zugmenü vor dem Marsch");
                CheckPointer(active,active.Screen(point),"Position");
                Click(active.Screen(point),MouseButton.Right);
                Require(!active.CommandsOpen && session.View.Platoons.Single().Order?.Goal==point &&
                    session.View.Members(1).All(p=>!p.Halted),"Rechtsklick neben dem Zugmenü nach Halt");
                active._Process(Session.StepSeconds);
                Require(session.View.Own.Single(p=>p.Id==anchor.Id).Cell!=anchor.Cell,"Zug marschiert nicht los");
                Press(Key.M);
                Click(active.Screen(anchor.Cell));
                Require(session.View.Platoons.Single().Order?.Goal==anchor.Cell,"M ändert das Zugziel nicht");
                Click(active.Screen(point),ctrl:true);
                Require(session.View.Platoons.Single().Order?.Goal==point,"Ctrl-Klick ändert das Zugziel nicht");
                Click(active.DirectButton(Key.D).GetCenter());
                Require(active.ActiveOrder(Key.D) && session.View.Platoons.Single().Order?.Task==Mission.Cover,
                    "Deckung über die Zugauswahl");
                session.Select(session.View.Members(1).Select(p=>p.Id),false);
                Click(active.ZoneBadge(1),MouseButton.Right);
                Require(!active.ActiveOrder(Key.D) && session.View.Platoons.Single().Order?.Zone==1,
                    "Einnahme ersetzt Deckung");
                Press(Key.D);
                active._Process(Session.StepSeconds);
                Require(active.ActiveOrder(Key.D) && session.View.Platoons.Single().Order?.Task==Mission.Cover,
                    "Deckung per Tastatur");
                Press(Key.V);
                Press(Key.J);
                Require(active.ActiveOrder(Key.V) && session.View.Platoons.Single().Order?.Task==Mission.Hold &&
                    !active.ActiveOrder(Key.D),"J darf die Zugstellung nicht öffnen");
                Click(active.ZoneBadge(1),MouseButton.Right);
                var release=active.DirectButton(Key.S);
                Require(active.OrderRecipients(Key.S)==troops.Length,"Empfänger beim Zughalt");
                Press(Key.S);
                active._Process(Session.StepSeconds);
                Require(active.ActiveOrder(Key.S) && !active.ActiveOrder(Key.Z) &&
                    session.View.Members(1).All(p=>p.Halted) && active.OrderRecipients(Key.J)==troops.Length &&
                    release==active.DirectButton(Key.J),"Zughalt in der Zugzeile");
                Press(Key.F1);
                Require(reference.Visible,"Tastenhilfe während des Halts");
                Press(Key.F1);
                Press(Key.F2);
                Require(active.AutonomyOpen && active.OrderRecipients(Key.J)==troops.Length,"Freigabe unter F2");
                Press(Key.F2);
                Press(Key.J);
                Require(active.ActiveOrder(Key.Z) && session.View.Members(1).All(p=>!p.Halted),
                    "Zugauftrag nach Freigabe");
                for (int tick=0;tick<100 && !session.View.Contacts.Any(p=>p.Kind.GroundTroop());tick++)
                    active._Process(Session.StepSeconds);
                session.Select(session.View.Members(1).Select(p=>p.Id),false);
                Press(Key.F);
                Require(active.ActiveOrder(Key.F) && session.View.Platoons.Single().Order?.Task==Mission.Attack,
                    "Angriff bei Sichtkontakt");
                Click(InfantryOrder(active,OrderKind.Hold));
                Require(active.ActiveOrder(Key.V) && !active.ActiveOrder(Key.F) &&
                    session.View.Members(1).All(p=>p.Target==null),"Stellung ersetzt laufenden Angriff");
                Return();
                await Frame();
                Pick(practiceSetups[1]);
                Require(!RollingSetup && Map==Somme.SerreSections,"Freie Übung");
            }
            Pick(start);
            await Frame();
            var free=game ?? throw new Exception("Freie Übung nicht gestartet");
            free.SetProcess(false);
            if (free.Current.Match.Paused) Press(Key.Enter);
            CheckBatteryKeys(free);
            GD.Print($"WALZENTEST OK · {GetWindow().Size} · {GetWindow().Mode} · {DisplayServer.GetName()}");
            GetTree().Quit();
        }
        catch (Exception e) { GD.PrintErr(e); GetTree().Quit(1); }
    }
}

public partial class Main
{
    internal Vector2 BatteryMarker(int number)
    {
        GroupMarkers();
        return batteryLabels.Single(b=>b.Unit.Number==number).Box.GetCenter();
    }
    internal Rect2 BatteryManagement(bool merge) => Entry(Array.IndexOf(OpenList,merge ? mergeBatteries : refillBattery));
}

public partial class Lobby
{
    private void CheckBatteryKeys(Main active)
    {
        var session=active.Current;
        var match=session.Match;
        var faction=session.Player;
        var view=session.View;
        var site=view.Board.Cells().Where(c=>Battle.PlacementError(view,Kind.Factory,c)==null &&
            Battle.Exits(Footprint.Site(Kind.Factory,c)).All(n=>Battle.PlacementError(view,Kind.Nest,n)==null))
            .MinBy(c=>c.Distance(view.Map.Base(faction)));
        Require(match.Build(faction,Kind.Factory,site)==null,"Batterietest · Fabrik errichten");
        active._Process(Kind.Factory.Info().Seconds);
        int factory=session.View.Own.Single(p=>p.Kind==Kind.Factory).Id;
        session.Select([factory],false);
        Press(Key.Key1,meta:true);
        Press(Key.Key6,alt:true);
        PickByNumber(Key.Key7,prefix:Key.B);
        Require(session.Selection.SetEquals([factory]) && session.View.Training.Count==0 && active.SelectedBlueprint==null,
            "Freies B7 oder ehemalige Gruppenbefehle starten keine Produktion");
        Press(Key.B);
        Require(active.SelectedBlueprint==Kind.Balloon,"B allein öffnet die Ballonkarte");
        Press(Key.Escape);
        for (int i=1;i<=2;i++)
        {
            session.Select([factory],false);
            Press(Key.Key8);
            active._Process(Kind.Heavy.Info().Seconds);
            Require(session.View.Training[factory].Batches[0] is {Count:1} job && job.BatteryNumber==i &&
                match.CancelTraining(faction,factory,0,true),"Geschwächte Batterie vorbereiten");
        }
        active._Process(65);
        void SelectPair()
        {
            session.Select([factory],false);
            PickByNumber(Key.Key2,prefix:Key.B);
            Require(session.Selection.SetEquals(session.View.Batteries[1].Guns.Select(p=>p.Id)) &&
                active.SelectedBlueprint==null,"B2 trotz ausgewählter Fabrik");
            PickByNumber(Key.Key1,true,Key.B);
            Require(session.Selection.Count==2,"Umschalt + B1");
            PickByNumber(Key.Key0,prefix:Key.B);
            Require(session.Selection.Count==2 && active.SelectedBlueprint==null,"Freies B0");
        }
        SelectPair();
        Require(session.BeginPlan(),"Batterieplanung");
        SelectPair();
        session.FinishPlan(false);
        void Management(bool merge)
        {
            if (!active.CommandsOpen) Click(active.ListButton(Main.OrderMenu.General).GetCenter());
            Click(active.BatteryManagement(merge).GetCenter());
        }
        PickByNumber(Key.Key1,prefix:Key.B);
        Management(false);
        Require(session.View.Batteries[0].Pending==1 && match.CancelTraining(faction,factory,0,true),
            "Ersatz über das Batteriemenü");
        active._Process(0);
        SelectPair();
        Management(true);
        Require(session.View.Batteries.Length==2,"Vorschau verändert keine Batterie");
        Management(true);
        Require(session.View.Batteries is [{ Number:1,Guns.Length:2 }],"B1 übernimmt B2");
        session.Select([],false);
        PickByNumber(Key.Key2,prefix:Key.B);
        Require(session.Selection.Count==0,"B2 ist wieder frei");
        PickByNumber(Key.Key1,prefix:Key.B);
        Require(session.Selection.Count==2,"B1 nach Zusammenführung");
        Require(match.Train(faction,factory,Kind.Heavy,9)==null,"Neun weitere Batterien");
        active._Process(230);
        foreach (bool planning in new[]{false,true})
        {
            if (planning) Require(session.BeginPlan(),"Zehnte Batterie planen");
            PickByNumber(Key.Key0,prefix:Key.B);
            Require(session.View.Batteries.Length==10 && session.Selection.SetEquals(
                session.View.Batteries[9].Guns.Select(p=>p.Id)) && active.SelectedBlueprint==null,"B0 wählt Batterie 10");
            if (planning) session.FinishPlan(false);
        }
        GD.Print("BATTERIEN OK · B1, B2, B0, Planung, Fabrik, Zusammenführung, Ballon");
    }
}
