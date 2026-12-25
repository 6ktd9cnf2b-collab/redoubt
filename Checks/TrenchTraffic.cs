using Redoubt;

internal static partial class TrafficChecks
{
    private static void LadderUnderFire(Side side)
    {
        var map=Somme.Pozieres;
        var game=new Battle(map,1916,true,map.Starts.Where(p=>p.Kind==Kind.HQ));
        var s=new Session(()=>game,side,Difficulty.Normal);
        foreach (var army in Enum.GetValues<Side>()) game.SetAutonomy(army,Autonomy.Manual);
        var line=map.Lines[(int)side];
        var ladder=line.Front.Single(c=>c.Y==20);
        Cell Ahead(int distance,int row)=>line.Behind(ladder,-distance) with { Y=row };
        int guard=Place(game,side,ladder);
        int outwards=Place(game,side,line.Front.Single(c=>c.Y==19));
        int[] back=[Place(game,side,Ahead(7,20)),Place(game,side,Ahead(8,21)),Place(game,side,Ahead(8,22))];
        Piece Read(int id)=>Unit(game,side,id);
        Cell goal=Ahead(6,20);
        string Trace()=>$"{map.Name} {side} {game.Seed} Schritt {game.Tick} · Halt {guard} {ladder}, "+
            $"Marsch {outwards} → {goal}, Rückzug · "+string.Join(" ",back.Select(i=>$"{i}:{Read(i).Cell}>{Read(i).Target}"));
        s.Order([guard],OrderKind.Stop);
        s.Order([outwards],OrderKind.Advance,point:goal);
        s.Order(back,OrderKind.Retreat);
        var seats=back.Select(i=>Read(i).Target!.Value).ToArray();
        Check(seats.Distinct().Count()==back.Length && seats.All(line.Front.Contains),Trace());
        int gun=Place(game,side,Ahead(10,20),Kind.Field);
        s.Order([gun],OrderKind.Salvo,point:seats[0]);
        int rival=Place(game,side.Other(),seats[1],Kind.Medic);
        var enemy=new Session(()=>game,side.Other(),Difficulty.Normal);
        enemy.Order([rival],OrderKind.Hold);
        bool passed=false;
        void Advance()
        {
            s.Step();
            passed|=Read(outwards).Cell==ladder;
            Check(Read(guard).Halted && Read(guard).Cell==ladder && SeparateStops(s.View.Own,game.Tick),Trace());
        }
        for (int i=0;i<=Battle.WarningTicks;i++) Advance();
        Check(passed && s.View.Breaches.Contains(seats[0]) && enemy.View.Own.Any(p=>p.Id==rival),Trace());
        enemy.Order([rival],OrderKind.Advance,point:Ahead(12,23));
        // Even a single-file queue gets a full crossing per squad and a post check per second.
        int crossing=back.Append(outwards).Max(i=>Battle.ArrivalTicks(s.View,Read(i),
            map.Board.Route(Read(i).Cell,i==outwards ? goal : ladder,breaches:s.View.Breaches)!));
        int limit=(back.Length+1)*(crossing+Battle.TicksPerSecond);
        for (int i=0;i<limit;i++) Advance();
        Check(Read(outwards).Cell==goal && back.All(i=>Read(i).Automatic is { AfterRetreat:true,Trench:true } &&
            !s.View.Breaches.Contains(Read(i).Cell)) && back.Select(i=>Read(i).Cell).Distinct().Count()==back.Length &&
            !enemy.View.Own.Any(p=>p.Cell==seats[1]),Trace()+$" · Frist {limit} Schritte");
    }

    private static Battle NarrowTrench(Side side) => Course(side,rows=>
    {
        for (int x=3;x<=26;x++) rows[6][x]='~';
    });

    private static void TrenchContact(Side side)
    {
        foreach (bool formation in new[]{false,true})
        {
            var game=NarrowTrench(side);
            var session=new Session(()=>game,side,Difficulty.Normal);
            int troop=Place(game,side,new(7,6));
            if (formation) Check(game.Enlist(side,[troop])==null,"Zug im Graben bilden");
            int enemy=Place(game,side.Other(),new(17,6),Kind.Pioneer);
            game.Order(side.Other(),[enemy],OrderKind.Hold);
            Cell goal=new(26,6);
            session.Order([troop],OrderKind.Advance,point:goal);
            Step(game,side,18);
            var first=Unit(game,side,troop);
            Check(first.Cell==new Cell(12,6) && session.View.Contacts.Any(p=>p.Id==enemy) &&
                !first.Stats.Reaches(first.Cell,new(17,6)),"Sichtkontakt vor der Schussweite");
            Step(game,side,130);
            Check(Unit(game,side,troop).Cell==goal && !game.Observe(side.Other()).Own.Any(p=>p.Id==enemy),
                "Marsch hält vor der Waffenreichweite am einzigen Grabenweg an");
        }
    }

    private static void TrenchStations(Side side)
    {
        var game=NarrowTrench(side);
        var ids=new[]{3,5,6,7}.Select(x=>Place(game,side,new(x,6))).ToArray();
        Cell goal=new(26,6);
        Check(game.Enlist(side,ids)==null && game.DirectPlatoon(side,1,Mission.Position,goal)==null,
            "Zugmarsch im Graben");
        Step(game,side,180);
        var view=game.Observe(side);
        Check(view.Platoons.Single().AtPosition && view.Members(1).All(p=>p.Cell.Within(goal,Platoon.Radius)),
            "Unerreichbarer Posten jenseits der Grabenwand hält den Zug auf");
    }

    private static void TrenchDetour(Side side)
    {
        var game=new Battle(Verdun.Map,162,true,Verdun.Map.Starts.Where(s=>s.Kind==Kind.HQ));
        game.SetAutonomy(side,Autonomy.Support);
        game.SetAutonomy(side.Other(),Autonomy.Manual);
        int troop=Place(game,side,new(63,22));
        int enemy=Place(game,side.Other(),new(57,22));
        Cell goal=new(54,22);
        game.Order(side.Other(),[enemy],OrderKind.Hold);
        game.Order(side,[troop],OrderKind.Advance,point:goal);
        Step(game,side,60);
        Check(game.Observe(side).Own.Any(p=>p.Id==troop && p.Cell==goal),
            "Kurzer freier Umweg neben dem Verteidiger in Verdun fehlt");
    }

    private static void TrenchExchange(Side side)
    {
        foreach (bool stop in new[]{false,true})
        {
            var game=NarrowTrench(side);
            int east=Place(game,side,new(11,6)), west=Place(game,side,new(17,6));
            var guards=new[]{13,14,15}.Select(x=>Place(game,side,new(x,6))).ToArray();
            game.Order(side,guards,OrderKind.Hold);
            Cell left=new(12,6), right=new(16,6);
            game.Order(side,[east],OrderKind.Advance,point:right);
            game.Order(side,[west],OrderKind.Advance,point:left);
            Step(game,side);
            Check(Unit(game,side,east).Cell==left && Unit(game,side,west).Cell==right,"Vor den Posten aufschließen");
            if (stop)
            {
                game.Order(side,[west],OrderKind.Stop);
                Step(game,side,30);
                Check(Unit(game,side,east).WaitFor==right && Unit(game,side,west).Halted,"Warten vor dem Halt");
                game.Order(side,[west],OrderKind.Advance,point:left);
            }
            bool crossed=false;
            for (int t=0;t<80;t++)
            {
                var before=game.Observe(side);
                Step(game,side);
                var view=game.Observe(side);
                foreach (var old in before.Own.Where(p=>p.Kind.GroundTroop()))
                {
                    var current=view.Own.Single(p=>p.Id==old.Id);
                    if (current.Cell==old.Cell) continue;
                    Check(!guards.Contains(old.Id) && old.MoveAt<=game.Tick && old.Cell.Distance(current.Cell)==1 &&
                        view.Board.Trenches.Contains(current.Cell),"Unerlaubter Schritt im Gegenverkehr");
                }
                if (crossed || Unit(game,side,east).Passage==null) continue;
                crossed=true;
                Check(Unit(game,side,east).StopCell==right && Unit(game,side,west).StopCell==left,
                    "Ausgänge der Gegenrichtung nicht gesichert");
                if (stop) game.Order(side,[east],OrderKind.Stop);
            }
            Check(crossed && Unit(game,side,east) is { Passage:null } a && a.Cell==right && a.Halted==stop &&
                Unit(game,side,west) is { Passage:null } b && b.Cell==left,
                "Gegenverkehr vor den Grabenposten kommt nicht weiter");
        }
    }

    private static void TrenchExit(Side side)
    {
        var game=NarrowTrench(side);
        int mover=Place(game,side,new(9,6)), guard=Place(game,side,new(10,6));
        game.Order(side,[guard],OrderKind.Hold);
        Cell goal=new(11,6);
        game.Order(side,[mover],OrderKind.Advance,point:goal);
        int late=Place(game,side,goal);
        Step(game,side,64);
        Check(Unit(game,side,mover).Cell==goal && Unit(game,side,guard).Cell==new Cell(10,6) &&
            Unit(game,side,late).Cell==new Cell(12,6),"Freier Trupp blockiert den Ausgang hinter der Wache");
    }

    private static void TrenchProtected(Side side)
    {
        var game=NarrowTrench(side);
        Cell start=new(9,6), crossing=new(10,6), goal=new(11,6);
        int mover=Place(game,side,start), guard=Place(game,side,crossing);
        game.Order(side,[guard],OrderKind.Hold);
        game.Order(side,[mover],OrderKind.Advance,point:goal);
        int late=Place(game,side,goal);
        game.Order(side,[late],OrderKind.Stop);
        Step(game,side,30);
        Check(Unit(game,side,late).Cell==goal && Unit(game,side,late).Halted &&
            Unit(game,side,guard).Cell==crossing && Unit(game,side,mover).Cell==start,
            "Halt am Ausgang übergangen");
        game.Command(side,[late],new(14,6));
        Step(game,side,40);
        Check(Unit(game,side,mover).Cell==goal,"Marsch nach Freigabe des Grabenendes");
    }

    private static void TrenchWaypoints(Side side)
    {
        var map=Somme.SerreHollow;
        var game=new Battle(map,522,true,map.Starts.Where(s=>s.Kind==Kind.HQ));
        game.SetAutonomy(side,Autonomy.Support);
        game.SetAutonomy(side.Other(),Autonomy.Manual);
        var session=new Session(()=>game,side,Difficulty.Normal);
        Cell start=new(62,28), turn=new(65,36);
        int troop=Place(game,side,start);
        int enemy=Place(game,side.Other(),new(61,32),Kind.Pioneer);
        game.Order(side.Other(),[enemy],OrderKind.Hold);
        session.Select([troop],false);
        session.Order([troop],OrderKind.Advance,point:turn);
        session.Order([troop],OrderKind.Advance,point:start,append:true);
        Check(session.Waypoints.Contains(start),"Rückweg fehlt");
        bool reached=false;
        for (int tick=0;tick<220;tick++)
        {
            session.Step();
            var view=session.View;
            Check(SeparateStops(view.Own,view.Tick),"Doppelbelegung am Wegpunkt");
            var current=view.Own.Single(p=>p.Id==troop);
            if (current.Cell==turn) reached=true;
            if (reached && current.Cell==start && !session.Waypoints.Any()) return;
        }
        Check(false,"Rückmarsch nach Feindkontakt in der Mulde von Serre");
    }

    private static void TrenchSight(Side side)
    {
        void March(Scenario map,Cell start,Cell block,Cell end,bool formation)
        {
            var game=new Battle(map,4,true,map.Starts.Where(s=>s.Kind==Kind.HQ));
            game.SetAutonomy(side,Autonomy.Manual);
            game.SetAutonomy(side.Other(),Autonomy.Manual);
            int troop=Place(game,side,start);
            if (formation) Check(game.Enlist(side,[troop])==null,"Zug für Sichtgrenze");
            int enemy=Place(game,side.Other(),block,Kind.Pioneer);
            game.Order(side.Other(),[enemy],OrderKind.Hold);
            game.Order(side,[troop],OrderKind.Advance,point:end);
            Step(game,side,180);
            Check(Unit(game,side,troop).Cell==end,"Pendeln an der Sichtgrenze in "+map.Name);
        }
        March(Somme.TrenchMaps[0],new(15,10),new(13,14),new(12,24),true);
        March(Somme.SerreHollow,new(20,32),new(21,27),new(22,24),false);
    }

    private static void TrenchScout(Side side)
    {
        var map=Somme.Pozieres;
        var game=new Battle(map,693,true,map.Starts.Where(s=>s.Kind==Kind.HQ));
        game.SetAutonomy(side,Autonomy.Protection);
        game.SetAutonomy(side.Other(),Autonomy.Manual);
        int guide=Place(game,side,new(10,14),Kind.Flame);
        int[] ids=[guide,Place(game,side,new(11,13),Kind.Pioneer),Place(game,side,new(10,15),Kind.Sniper)];
        Check(game.Enlist(side,ids)==null,"Gemischter Zug an der Leiter");
        int enemy=Place(game,side.Other(),new(8,8),Kind.Pioneer);
        game.Order(side.Other(),[enemy],OrderKind.Hold);
        game.Order(side,ids,OrderKind.Advance,point:new(10,6));
        Step(game,side,220);
        Check(game.Observe(side).Platoons.Single().AtPosition,"Wechselnder Sichtkontakt der Begleiter hält die Spitze auf");
    }

    private static void TrenchDeparture(Side side)
    {
        foreach (bool planned in new[]{false,true})
        {
            var map=planned ? Somme.TrenchMaps[1] : Somme.SerreHollow;
            var game=new Battle(map,planned ? 227 : 218,true,map.Starts.Where(s=>s.Kind==Kind.HQ));
            game.SetAutonomy(side,planned ? Autonomy.Independent : Autonomy.Support);
            game.SetAutonomy(side.Other(),Autonomy.Manual);
            var session=new Session(()=>game,side,Difficulty.Normal);
            Cell[] start=planned ? [new(63,10)] : [new(18,20),new(21,23),new(19,21),new(20,22),new(19,18)];
            Cell goal=planned ? new(67,25) : new(20,12);
            var ids=start.Select(c=>Place(game,side,c)).ToArray();
            Check(game.Enlist(side,ids)==null,"Abmarsch nach Feindkontakt");
            int enemy=Place(game,side.Other(),planned ? new(68,16) : new(19,12),Kind.Pioneer);
            game.Order(side.Other(),[enemy],OrderKind.Hold);
            session.Select(ids,false);
            if (planned)
            {
                session.BeginPlan();
                Check(session.PlanMarch(goal,false,0)==null,"Vorgegebenen Grabenweg planen");
                session.FinishPlan(true);
                session.Step();
            }
            else session.Order(ids,OrderKind.Advance,point:goal);
            Step(game,side,200);
            Check(session.View.Platoons.Single().Leader is int leader && Unit(game,side,leader).Cell==goal,planned
                ? "Zugspitze bleibt nach dem Feuerwechsel im Haus" : "Zugspitze kehrt zur Leiter zurück");
        }
    }

    private static void TrenchRelief(Side side)
    {
        var map=Somme.Longueval;
        var game=new Battle(map,559,true,map.Starts.Where(s=>s.Kind==Kind.HQ));
        game.SetAutonomy(side,Autonomy.Independent);
        game.SetAutonomy(side.Other(),Autonomy.Manual);
        Cell[] start=[new(58,28),new(60,30),new(58,27)];
        Cell goal=new(61,35);
        var ids=start.Select(c=>Place(game,side,c)).ToArray();
        Check(game.Enlist(side,ids)==null,"Zug in Longueval");
        int enemy=Place(game,side.Other(),new(61,34),Kind.Pioneer);
        game.Order(side.Other(),[enemy],OrderKind.Hold);
        game.Order(side,ids,OrderKind.Advance,point:goal);
        Step(game,side,24);
        if (game.Observe(side.Other()).Own.Any(p=>p.Id==enemy))
            game.Command(side.Other(),[enemy],goal);
        Step(game,side,200);
        var group=game.Observe(side).Platoons.Single();
        Check(group.AtPosition && group.Leader is int leader && Unit(game,side,leader).Cell==goal,
            "Spitze bleibt nach dem Gefecht vor dem Grabenende stehen");
    }

    private static void TrenchBypass(Side side)
    {
        var map=Somme.Pozieres;
        var game=new Battle(map,101,true,map.Starts.Where(s=>s.Kind==Kind.HQ));
        game.SetAutonomy(side,Autonomy.Protection);
        game.SetAutonomy(side.Other(),Autonomy.Manual);
        Cell[] start=[new(10,14),new(12,17),new(11,16),new(11,13),new(10,15)];
        var ids=start.Select(c=>Place(game,side,c)).ToArray();
        Check(game.Enlist(side,ids)==null,"Zug in Pozières");
        int enemy=Place(game,side.Other(),new(9,10),Kind.Pioneer);
        game.Order(side.Other(),[enemy],OrderKind.Hold);
        game.Order(side,ids,OrderKind.Advance,point:new(8,0));
        Step(game,side,220);
        Check(game.Observe(side).Platoons.Single().AtPosition,"Umgehung bleibt hinter dem eigenen Begleittrupp stecken");
    }

    private static void TrenchColumn(Side side)
    {
        var game=NarrowTrench(side);
        Cell[] starts=[new(6,6),new(8,6),new(10,6),new(12,6)];
        var ids=starts.Select(c=>Place(game,side,c)).ToArray();
        var guards=new[]{7,9,11}.Select(x=>Place(game,side,new(x,6))).ToArray();
        game.Order(side,guards,OrderKind.Hold);
        var goals=starts.Reverse().ToArray();
        for (int i=0;i<ids.Length;i++)
            Check(game.Command(side,[ids[i]],goals[i])==null,"Gegenverkehr in voller Kolonne");
        Step(game,side,150);
        Check(ids.Select(id=>Unit(game,side,id).Cell).SequenceEqual(goals) &&
            guards.Select(id=>Unit(game,side,id).Cell.X).SequenceEqual([7,9,11]),
            "Kolonnen können die Reihenfolge zwischen festen Posten nicht wechseln");
    }

    private static void TrenchPatrol(Side side)
    {
        var map=Somme.TrenchMaps[1];
        var game=new Battle(map,144,true,map.Starts.Where(s=>s.Kind==Kind.HQ));
        game.SetAutonomy(side,Autonomy.Manual);
        Cell[] start=[new(12,25),new(13,27),new(14,23),new(15,29),new(12,26)];
        var ids=start.Select(c=>Place(game,side,c)).ToArray();
        Cell turn=new(10,11);
        Check(game.Enlist(side,ids)==null && game.DirectPlatoon(side,1,Mission.Patrol,turn,start[0])==null,
            "Patrouille in Pozières");
        bool outbound=true;
        for (int tick=0;tick<280;tick++)
        {
            Step(game,side);
            var position=Unit(game,side,ids[0]).Cell;
            if (position==turn) outbound=false;
            if (!outbound && position==start[0]) return;
        }
        Check(false,"Patrouille pendelt in der eigenen Kolonne");
    }
}
