using Redoubt;

internal static partial class TrafficChecks
{
    private static void Check(bool ok,string detail)
    {
        if (!ok) throw new InvalidOperationException("Marsch · "+detail);
    }

    private static Battle Course(Side side,Action<char[][]>? terrain=null)
    {
        var rows=Enumerable.Range(0,13).Select(_=>new string('.',31).ToCharArray()).ToArray();
        rows[0][0]='H';
        rows[0][30]='Q';
        for (int i=1;i<=3;i++) rows[0][i]='A';
        for (int i=27;i<=29;i++) rows[0][i]='D';
        rows[11][4]=rows[11][26]='*';
        terrain?.Invoke(rows);
        var map=new Scenario("Marsch","1916","Übung","Blau","Gold",rows.Select(r=>new string(r)).ToArray());
        var game=new Battle(map,1916,true,map.Starts.Where(s=>s.Kind==Kind.HQ));
        game.SetAutonomy(side,Autonomy.Manual);
        return game;
    }

    private static int Place(Battle game,Side side,Cell at,Kind kind=Kind.Infantry)
    {
        game.Add(side,kind,at,0);
        return game.Observe(side).Own.Single(p=>p.Cell==at).Id;
    }

    private static Piece Unit(Battle game,Side side,int id) => game.Observe(side).Own.Single(p=>p.Id==id);

    // Each squad has its own stopping place. A shared cell is legal
    // only while walking to a distinct, reserved exit.
    internal static bool SeparateStops(IEnumerable<Piece> units,int tick)
    {
        var stops=new HashSet<Cell>();
        var exits=new HashSet<Cell>();
        foreach (var unit in units)
        {
            if (unit.Kind==Kind.Biplane) continue;
            if (unit.Passage is not { } pass)
            {
                if (!stops.Add(unit.Cell)) return false;
            }
            else if (!unit.Kind.GroundTroop() || unit.MoveAt<=tick ||
                pass.Steps.IsEmpty || !exits.Add(pass.Steps[^1])) return false;
        }
        return exits.Count==0 || !units.Any(p=>p.Kind!=Kind.Biplane && exits.Contains(p.Cell));
    }

    private static void Step(Battle game,Side side,int count=1)
    {
        for (int i=0;i<count;i++)
        {
            game.Advance();
            var group=game.Observe(side).Own;
            Check(SeparateStops(group,game.Tick),"Doppelbelegung in Schritt "+game.Tick);
        }
    }

    internal static void Run()
    {
        foreach (var side in Enum.GetValues<Side>())
        {
            foreach (bool reversed in new[]{false,true}) Ladder(side,reversed);
            Passing(side);
            SharedCrossing(side);
            FullPassage(side);
            BlockedExit(side);
            OccupiedExit(side);
            TrenchContact(side);
            TrenchStations(side);
            TrenchExchange(side);
            TrenchExit(side);
            TrenchSight(side);
            TrenchScout(side);
            TrenchDeparture(side);
            TrenchDetour(side);
            TrenchPatrol(side);
            LadderUnderFire(side);
            TrenchRelief(side);
            TrenchBypass(side);
            TrenchColumn(side);
            TrenchWaypoints(side);
            TrenchProtected(side);
            OncomingGuns(side);
            PlannedCorner(side);
            SharedStop(side);
            Priority(side);
            Clearing(side);
            Enemy(side);
            MarchCombat(side);
            Tactics(side);
            Bounding(side);
            MarchReview(side);
            Decisions(side);
            House(side);
            Doorway(side);
            Crossroads(side);
            Circle(side);
            GroupMove(side);
            LateHold(side);
            Patrol(side);
            Guide(side);
            PlatoonMarch(side);
            MarchWithMedic(side);
            CatchUp(side);
            ReachablePost(side);
            OccupiedDestination(side);
            BesideGun(side);
            RejoinThroughGuard(side);
            GroupApproach(side);
            IndependentCover(side);
            foreach (var order in new[]{OrderKind.Stop,OrderKind.Hold,OrderKind.Cover})
                Protected(side,order);
        }
        ContactCourse(false);
        Console.WriteLine("Marsch · Leitern, Durchgang, Platzmachen, Feindkontakt und geschützte Ziele bestanden.");
    }

    private static void OccupiedExit(Side side)
    {
        var game=Course(side);
        Cell start=new(9,6), crossing=new(10,6), goal=new(11,6);
        int walker=Place(game,side,start), guard=Place(game,side,crossing);
        game.Order(side,[guard],OrderKind.Stop);
        game.Command(side,[walker],goal);
        int idle=Place(game,side,goal);
        Step(game,side,48);
        Check(Unit(game,side,walker).Cell==goal && Unit(game,side,guard).Cell==crossing &&
            Unit(game,side,idle).Cell.Distance(goal)==1,"Kein Umweg zum belegten Ausgang");
    }

    private static void OncomingGuns(Side side)
    {
        foreach (bool narrow in new[]{false,true})
        {
            var game=Course(side);
            int east=Place(game,side,new(10,6),Kind.Field), west=Place(game,side,new(13,6),Kind.Field);
            Cell a=narrow ? new(12,6) : new(15,6), b=new(8,6);
            game.Relocate(side,[east],a);
            game.Relocate(side,[west],b);
            Step(game,side);
            Check(Unit(game,side,east).Cell==new Cell(11,6) && Unit(game,side,west).Cell==new Cell(12,6),
                "Geschütze im Gegenverkehr aufstellen");
            int earliest=Unit(game,side,east).MoveAt+2*Battle.TicksPerSecond;
            if (narrow)
                foreach (var post in new Cell[]{new(12,5),new(12,7),new(13,6)})
                    game.Order(side,[Place(game,side,post)],OrderKind.Hold);
            bool detour=false;
            for (int i=0;i<96;i++)
            {
                var previous=Unit(game,side,east);
                var other=Unit(game,side,west);
                Step(game,side);
                foreach (var gun in new[]{previous,other})
                {
                    var now=Unit(game,side,gun.Id);
                    detour|=now.Cell.Y!=6;
                    if (gun.Cell==now.Cell) continue;
                    Check(game.Tick>=earliest && gun.MoveAt<=game.Tick && game.Map.Board.Adjacent(gun.Cell,now.Cell) &&
                        now.MoveAt==game.Tick+2*game.Map.TravelTicks(gun.Cell,now.Cell),"Fahrzeit beim Ausweichen");
                }
            }
            Check(detour && Unit(game,side,east).Cell==a && Unit(game,side,west).Cell==b,
                "Entgegenkommende Geschütze blockieren sich");
        }
    }

    private static void PlannedCorner(Side side)
    {
        foreach (bool throughGuard in new[]{false,true})
        {
            var game=Course(side);
            var run=new Session(()=>game,side,Difficulty.Normal);
            Cell start=new(6,3), goal=new(12,9);
            int guide=Place(game,side,start);
            Check(game.Enlist(side,[guide])==null,"Zug für den Zeitauftrag");
            run.Select([guide],false);
            run.BeginPlan();
            Check(run.PlanMarch(goal,false,0)==null,"Diagonalen Marsch planen");
            var course=run.Agenda.Single().Course;
            run.FinishPlan(true);
            // A corner can also be blocked at the exit of a shared cell.
            if (throughGuard) game.Order(side,[Place(game,side,course[1])],OrderKind.Hold);
            Cell corner=throughGuard ? new(8,4) : new(7,3);
            int guard=Place(game,side,corner);
            game.Order(side,[guard],OrderKind.Hold);
            var previous=start;
            for (int tick=0;tick<64 && previous!=goal;tick++)
            {
                run.Step();
                var now=Unit(game,side,guide).Cell;
                Check(game.Map.Board.CornerClear(previous,now,new HashSet<Cell>{corner}) &&
                    SeparateStops(run.View.Own,game.Tick),"Gesperrte Ecke überquert");
                previous=now;
            }
            Check(previous==goal && Unit(game,side,guard).Cell==corner,
                "Zeitauftrag bleibt trotz Umweg an einer besetzten Ecke stehen");
        }

        var field=Course(side);
        var march=new Session(()=>field,side,Difficulty.Normal);
        int leader=Place(field,side,new(9,5));
        Check(field.Enlist(side,[leader])==null,"Zug vor dem Durchgang");
        Cell[] posts=[new(13,4),new(13,6),new(14,5),new(15,5)];
        foreach (var post in posts) field.Order(side,[Place(field,side,post)],OrderKind.Hold);
        march.Select([leader],false);
        march.BeginPlan();
        Cell end=new(20,6);
        Check(march.PlanMarch(end,false,0)==null,"Weg durch die Wachen");
        march.FinishPlan(true);
        for (int i=0;i<64;i++)
        {
            march.Step();
            Check(SeparateStops(march.View.Own,field.Tick),"Besetzter Ausgang des Umwegs");
        }
        Check(Unit(field,side,leader).Cell==end,"Zug pendelt vor der besetzten Ecke");
    }

    private static void SharedStop(Side side)
    {
        foreach (bool advance in new[]{false,true})
        {
            var game=Course(side);
            var run=new Session(()=>game,side,Difficulty.Normal);
            Cell first=new(12,9), last=new(20,9);
            int guard=Place(game,side,first);
            game.Order(side,[guard],OrderKind.Hold);
            int[] ids=[Place(game,side,new(6,3)),Place(game,side,new(5,5))];
            run.Select(ids,false);
            if (advance) run.Order(ids,OrderKind.Advance,point:first);
            else run.Command(first);
            run.Command(last,append:true);
            for (int i=0;i<48;i++) run.Step();
            Check(ids.All(id=>Unit(game,side,id) is { Waiting:true } p && p.WaitFor==first) &&
                run.Waypoints.SequenceEqual([last]),"Gemeinsamen Wartepunkt übersprungen");
            Check(run.FollowupPreview.Single().Reason.Contains("Weg blockiert"),"Besetztes Marschziel im Folgeauftrag");
            game.Command(side,[guard],new(14,11));
            bool visited=false;
            for (int i=0;i<80;i++)
            {
                run.Step();
                visited|=ids.Any(id=>Unit(game,side,id).Cell==first);
                Check(SeparateStops(run.View.Own,game.Tick),"Doppelbelegung nach Freigabe");
            }
            Check(visited && !run.Waypoints.Any() && ids.All(id=>Unit(game,side,id) is
                { Target:null,WaitFor:null,Waiting:false,Assignment:null } p && p.Cell.Within(last,2)),
                "Nachrücker blockieren den gemeinsamen Folgeauftrag");
            Check(!run.FollowupPreview.Any(),"Meldung nach Freigabe und Weitermarsch");
        }
    }

    private static void Ladder(Side side,bool reversed)
    {
        // The free ladder behind the column must never tempt a follower to
        // turn back while the head is still climbing out of the near one.
        var game=Course(side,rows=>
        {
            for (int y=1;y<=10;y++) rows[y][10]='~';
            rows[1][10]=rows[9][10]='L';
        });
        int[] ids=new int[4];
        foreach (int i in reversed ? new[]{3,2,1,0} : [0,1,2,3])
            ids[i]=Place(game,side,new(10,8-i));
        Cell Goal(int i)=>new(20-i,9);
        for (int i=0;i<ids.Length;i++)
            Check(game.Command(side,[ids[i]],Goal(i))==null,"Kolonne aufstellen");
        var exits=new List<(int Id,int Tick)>();
        for (int t=1;t<=60;t++)
        {
            var before=ids.Select(id=>Unit(game,side,id)).ToArray();
            Step(game,side);
            for (int i=0;i<ids.Length;i++)
            {
                var member=Unit(game,side,ids[i]);
                var from=before[i].Cell;
                if (from==member.Cell) continue;
                Check(before[i].MoveAt<=t && member.MoveAt==t+game.Map.TravelTicks(from,member.Cell),
                    "Schritttempo verändert");
                Check(member.Cell.Y>=from.Y && member.Cell.X>=from.X,$"Umkehr {from} → {member.Cell} bei {t}");
                if (from.X==10 && member.Cell.X!=10) exits.Add((i,t));
            }
        }
        Check(exits.SequenceEqual([(0,5),(1,10),(2,15),(3,20)]) &&
            ids.Select((id,i)=>Unit(game,side,id).Cell==Goal(i)).All(x=>x),
            "Reihenfolge, Tempo oder Ankunft an der Leiter "+string.Join(" ",exits));
    }

    private static void Priority(Side side)
    {
        var game=Course(side,rows=>
        {
            rows[5][10]=rows[7][10]='~';
            rows[6][10]='L';
        });
        var exit=new Cell(10,6);
        int automatic=Place(game,side,new(10,5)), direct=Place(game,side,new(10,7));
        game.AssignDuty(side,new(automatic,new(15,6),new(DutyKind.Defence)));
        game.Command(side,[direct],new(16,6));
        Step(game,side);
        Check(Unit(game,side,direct).Cell==exit && Unit(game,side,automatic).Cell==new Cell(10,5),
            "Freie Zielwahl vor Einzelauftrag");
        Step(game,side,4);
        Check(Unit(game,side,automatic).Cell==exit,"Kein Nachrücken am selben Spielschritt");
        game.Order(side,[automatic],OrderKind.Stop);
        int late=Place(game,side,new(10,5));
        game.Command(side,[late],new(17,6));
        Step(game,side,12);
        Check(Unit(game,side,automatic).Cell==exit && Unit(game,side,automatic).Halted &&
            Unit(game,side,late).Cell.X>10,"Leiter trotz Halt des Verteidigers passieren");
        game.Command(side,[automatic],new(8,6));
        Step(game,side,45);
        Check(Unit(game,side,late).Cell==new Cell(17,6),"Freigegebene Leiter nicht genutzt");
    }

    private static void Crossroads(Side side)
    {
        var game=Course(side);
        var a=Place(game,side,new(8,6));
        var b=Place(game,side,new(13,6));
        var c=Place(game,side,new(10,2));
        game.Command(side,[a],new(16,6));
        game.Command(side,[b],new(6,6));
        game.Command(side,[c],new(10,9));
        Step(game,side,36);
        Check(Unit(game,side,a).Cell==new Cell(16,6) && Unit(game,side,b).Cell==new Cell(6,6) &&
            Unit(game,side,c).Cell==new Cell(10,9),"Gegenverkehr oder Kreuzung blockiert");
    }

    private static void Clearing(Side side)
    {
        var game=Course(side,rows=>
        {
            rows[5][10]=rows[7][10]='~';
            rows[6][10]='L';
        });
        Cell ladder=new(10,6);
        int front=Place(game,side,new(10,5)), back=Place(game,side,new(10,7));
        game.Command(side,[front],new(15,6));
        Step(game,side);
        game.Order(side,[back],OrderKind.Advance,point:ladder);
        Step(game,side,4);
        Check(Unit(game,side,back).Cell==ladder && Unit(game,side,front).Cell==new Cell(11,6),
            "Vorübergehend belegter Ausstieg als Marschziel abgelehnt");
    }

    private static void Enemy(Side side)
    {
        foreach (bool approaching in new[]{false,true})
        {
            var game=Course(side,rows=>
            {
                rows[5][10]=rows[7][10]='~';
                rows[6][10]='L';
            });
            Cell start=new(10,5), ladder=new(10,6), end=new(17,6);
            int attacker=Place(game,side,start);
            int opponent=Place(game,side.Other(),ladder,Kind.Pioneer);
            game.Command(side,[attacker],end);
            if (approaching) game.Command(side.Other(),[opponent],start);
            Step(game,side);
            var view=game.Observe(side);
            Check(Unit(game,side,attacker).Cell==start &&
                view.Impacts.Any(i=>i.Melee && i.From==start && i.At==ladder) &&
                game.Observe(side.Other()).Own.All(p=>p.Id!=opponent),
                "Feind auf der Leiter muss bekämpft werden");
            Step(game,side);
            Check(Unit(game,side,attacker).Cell==ladder,"Leiter nach Nahkampf frei");
            Step(game,side,36);
            Check(Unit(game,side,attacker).Cell==end,"Marsch nach Feindkontakt abgebrochen");
        }
    }

    private static void Circle(Side side)
    {
        var game=Course(side);
        Cell[] corners=[new(10,5),new(11,5),new(11,6),new(10,6)];
        var group=corners.Select(c=>Place(game,side,c)).ToArray();
        for (int i=0;i<group.Length;i++) game.Command(side,[group[i]],corners[(i+1)%group.Length]);
        Step(game,side);
        Check(group.Select((id,i)=>Unit(game,side,id).Cell==corners[(i+1)%group.Length]).All(x=>x),
            "Vier Trupps warten im Kreis aufeinander");
    }

    private static void Doorway(Side side)
    {
        var game=Course(side,rows=>
        {
            rows[6][12]='#';
            rows[5][12]=rows[7][12]=rows[6][13]='T';
        });
        Cell site=new(12,6);
        int owner=Place(game,side,new(5,6)), other=Place(game,side,new(11,6));
        game.Order(side,[owner],OrderKind.Cover);
        Check(game.Command(side,[other],site,occupy:true)==null,"Warten neben der einzigen Tür");
        Step(game,side,36);
        Check(Unit(game,side,owner).Garrisoned && Unit(game,side,other).Waiting &&
            Unit(game,side,other).Cell!=new Cell(11,6),"Warteplatz versperrt den einzigen Hauseingang");
        game.Command(side,[owner],new(5,6));
        Step(game,side,36);
        Check(Unit(game,side,owner).Cell==new Cell(5,6) && Unit(game,side,other).Garrisoned,
            "Auszug und Nachrücken an der einzigen Tür");
    }

    private static void House(Side side)
    {
        var game=Course(side,rows=>rows[6][12]='#');
        var site=new Cell(12,6);
        int owner=Place(game,side,new(5,6));
        int second=Place(game,side,new(14,6));
        int third=Place(game,side,new(12,9));
        game.Order(side,[owner],OrderKind.Cover);
        var first=Unit(game,side,owner);
        Check(first.Entering && first.Target==site && !Battle.AmbushSites(game.Observe(side),[second]).ContainsKey(site),
            "Haus für zwei Aufträge freigegeben");
        game.Order(side,[second],OrderKind.Cover);
        Check(Unit(game,side,second).Target==null,"Deckung im reservierten Haus gewählt");
        Check(game.Observe(side).PlanCommand(new HashSet<int>{second},site).Action==TargetAction.Wait &&
            game.Command(side,[second],site,occupy:true)==null && Unit(game,side,owner)==first,
            "Näheres Mitglied übernimmt reservierten Einzug");
        Step(game,side,45);
        var waiting=Unit(game,side,second);
        Check(Unit(game,side,owner).Garrisoned && waiting is { Entering:false,Target:null,Waiting:true } &&
            waiting.Cell.Distance(site)==1 && waiting.WaitFor==site,"Warten vor dem Haus");
        Check(game.Command(side,[third],site,occupy:true)==null && Unit(game,side,third).Target!=site,
            "Weg in besetztes Haus");
        game.Command(side,[third],null);
        var observer=Place(game,side.Other(),new(15,6),Kind.Balloon);
        Check(game.Observe(side.Other()).Contacts.Single(p=>p.Id==second) is
            { WaitFor:null, Target:null, Waiting:false },"Warteziel verraten");
        game.Dismantle(side.Other(),observer);
        game.Paused=true;
        game.Advance();
        Check(Unit(game,side,second)==waiting,"Warteplatz in Pause verändert");
        game.Paused=false;
        game.Command(side,[owner],new(8,6));
        Step(game,side,20);
        Check(Unit(game,side,second) is { Garrisoned:true,WaitFor:null,Waiting:false } &&
            Unit(game,side,third) is { Halted:true,WaitFor:null },"Nachrücken nach Auszug oder Abbruch");
    }

    private static void GroupMove(Side side)
    {
        var game=Course(side);
        Cell goal=new(18,6);
        int[] group=[.. Enumerable.Range(2,9).Select(y=>Place(game,side,new(5,y)))];
        Check(game.Command(side,group,goal)==null,"Gemeinsamer Marsch");
        Step(game,side);
        var places=group.Select(id=>Unit(game,side,id).Target).ToHashSet();
        Check(places.Count==group.Length && !places.Contains(null) && places.Contains(goal),
            "Gemeinsames Ziel nicht verteilt");
        Step(game,side,82);
        Check(group.All(id=>Unit(game,side,id) is { Target:null } p && places.Contains(p.Cell)),
            "Gruppe schiebt sich am Ziel weiter "+string.Join(" ",places)+" → "+
                string.Join(" ",group.Select(id=>Unit(game,side,id)).Select(p=>$"{p.Cell}/{p.Target}")));
    }

    private static void LateHold(Side side)
    {
        var game=Course(side);
        Cell goal=new(18,6);
        int walker=Place(game,side,new(5,6)), guard=Place(game,side,goal);
        game.Command(side,[walker],goal);
        Step(game,side,3);
        game.Order(side,[guard],OrderKind.Hold);
        Step(game,side,50);
        var waiting=Unit(game,side,walker);
        Check(waiting.WaitFor==goal && waiting.Waiting && waiting.Cell.Distance(goal)==1 &&
            Unit(game,side,guard).Cell==goal,"Neue Stellung auf bisherigem Marschziel");
        game.Command(side,[guard],new(23,6));
        Step(game,side,10);
        Check(Unit(game,side,walker).Cell==goal,"Freigabe der Stellung übersehen");
    }

    private static void Guide(Side side)
    {
        var game=Course(side);
        Cell goal=new(18,6);
        int guide=Place(game,side,new(6,6),Kind.Infantry), member=Place(game,side,new(6,3));
        int guard=Place(game,side,goal);
        game.Order(side,[guard],OrderKind.Hold);
        Check(game.Enlist(side,[guide,member])==null,"Zug bilden");
        game.Order(side,game.Observe(side).Members(1).Select(p=>p.Id),OrderKind.Advance,point:goal);
        Step(game,side,65);
        Check(Unit(game,side,guide).Cell.Distance(goal)==1 && Unit(game,side,guard).Cell==goal,
            "Zug wartet am falschen Ort");
        game.Command(side,[guard],new(23,6));
        Step(game,side,16);
        Check(Unit(game,side,guide).Cell==goal,"Zugziel bei Freigabe vergessen");
    }

    private static void PlatoonMarch(Side side)
    {
        var goal=new Cell(22,6);
        foreach (bool click in new[]{true,false})
        {
            var game=Course(side);
            var session=new Session(()=>game,side,Difficulty.Normal);
            int guide=Place(game,side,new(5,6),Kind.Infantry);
            int troop=Place(game,side,new(5,9));
            int guard=Place(game,side,new(5,3));
            int nest=Place(game,side,new(2,7),Kind.Nest);
            Check(game.Enlist(side,[guide,troop,guard])==null,"Zug aufstellen");
            session.Select([guide,troop,guard],false);
            session.Order(session.Selection,OrderKind.Stop);
            Step(game,side,4);
            Check(session.View.Members(1).All(p=>p.Halted),"Zughalt beim Sammeln");
            session.Command(new(-1,6));
            Check(session.View.Members(1).All(p=>p.Halted),"Ungültiges Ziel löst Zughalt");
            session.Order([guard],OrderKind.Hold);
            session.Select([guide,troop,guard,nest],false);
            string result=click ? session.Command(goal) : session.Order(session.Selection,OrderKind.Advance,point:goal);
            Check(result=="1. Zug · Position" && session.View.Platoons.Single().Order?.Goal==goal,
                "Mitgewählte Stellung verhindert Zugauftrag");
            Step(game,side,95);
            Check(Unit(game,side,guide).Cell==goal && Unit(game,side,troop).Cell.Within(goal,Platoon.Radius) &&
                Unit(game,side,guard).Cell.Within(goal,Platoon.Radius) && Unit(game,side,nest).Target==null,
                "Zugmarsch löst gemeinsamen Halt und persönliche Stellung");
        }
    }

    private static void MarchWithMedic(Side side)
    {
        var game=Course(side);
        game.SetAutonomy(side,Autonomy.Support);
        game.Add(side,Kind.Infantry,new(16,4),0,60);
        int guide=game.Observe(side).Own.Single(p=>p.Kind==Kind.Infantry).Id;
        int medic=Place(game,side,new(16,5),Kind.Medic);
        Check(game.Enlist(side,[guide,medic])==null,"Verwundeten Zug aufstellen");
        var session=new Session(()=>game,side,Difficulty.Normal);
        session.Select([guide,medic],false);
        var goal=new Cell(15,8);
        session.Command(goal);
        Step(game,side);
        Check(Unit(game,side,medic).Treating==guide,"Sanitäter folgt dem Zug");
        Step(game,side,60);
        var leader=Unit(game,side,guide);
        Check(leader.Cell==goal && leader.Health==leader.Stats.Health,
            "Zug und Sanitäter pendeln auf freier Fläche");
    }

    private static void CatchUp(Side side)
    {
        var game=Course(side);
        var goal=new Cell(15,6);
        int guide=Place(game,side,goal,Kind.Infantry);
        int troop=Place(game,side,new(9,4),Kind.Flame);
        Check(game.Enlist(side,[guide,troop])==null,"Nachzügler aufstellen");
        // The guide moves in and out of the squad's local search
        // window as it alternates between (9,4) and (8,5).
        Cell[] posts=[new(12,6),new(13,4),new(13,9),new(17,7),new(10,6),new(11,8),new(16,3)];
        foreach (var post in posts)
        {
            int guard=Place(game,side,post,post==posts[^1] ? Kind.Flame : Kind.Infantry);
            game.Order(side,[guard],OrderKind.Hold);
        }
        var session=new Session(()=>game,side,Difficulty.Normal);
        session.Select([guide,troop],false);
        session.Command(goal);
        Step(game,side,90);
        Check(Unit(game,side,troop).Cell.Within(goal,Platoon.Radius) && !Unit(game,side,troop).Joining,
            "Nachzügler kehrt auf freiem Feld bei jedem Schritt um");
    }

    private static void ReachablePost(Side side)
    {
        var game=Course(side,rows=>
        {
            foreach (var cell in Board.Cardinal(new(15,3))) rows[cell.Y][cell.X]='T';
        });
        var goal=new Cell(15,6);
        int guide=Place(game,side,goal,Kind.Infantry);
        int troop=Place(game,side,new(15,1));
        Check(game.Enlist(side,[guide,troop])==null,"Zug am Ziel aufstellen");
        game.Order(side,game.Observe(side).Members(1).Select(p=>p.Id),OrderKind.Advance,point:goal);
        Step(game,side,50);
        var member=Unit(game,side,troop);
        Check(!member.Waiting && member.Station==member.Cell && member.Cell.Within(goal,Platoon.Radius),
            "Unzugänglicher Platz blockiert die Aufstellung am Ziel");
    }

    private static void BesideGun(Side side)
    {
        foreach (var start in new Cell[]{new(6,9),new(6,3)})
        {
            var game=Course(side);
            var run=new Session(()=>game,side,Difficulty.Normal);
            Cell goal=new(12,9), last=new(18,9);
            int troop=Place(game,side,start), gun=Place(game,side,goal,Kind.Field);
            run.Select([troop],false);
            run.Command(goal);
            run.Command(last,append:true);
            bool beside=false;
            for (int i=0;i<80;i++)
            {
                run.Step();
                beside|=game.Map.Board.Adjacent(Unit(game,side,troop).Cell,goal);
                Check(SeparateStops(run.View.Own,game.Tick),"Trupp und Geschütz auf demselben Feld");
            }
            Check(beside && Unit(game,side,gun).Cell==goal && Unit(game,side,troop).Cell==last &&
                !run.Waypoints.Any(),"Einzelmarsch endet am eigenen Geschütz vor dem Folgeauftrag");
        }
    }

    private static void OccupiedDestination(Side side)
    {
        var game=Course(side);
        var session=new Session(()=>game,side,Difficulty.Normal);
        int guide=Place(game,side,new(6,6),Kind.Infantry);
        int troop=Place(game,side,new(6,3));
        Check(game.Enlist(side,[guide,troop])==null,"Zug vor belegtem Ziel aufstellen");
        session.Select([guide,troop],false);
        var goal=new Cell(22,6);
        int gun=Place(game,side,goal,Kind.Field);
        session.Command(goal);
        Step(game,side,78);
        Check(Unit(game,side,guide).Cell.Within(goal,2) && Unit(game,side,gun).Cell==goal,
            "Belegtes Marschziel hält den Zug schon am Start auf");
        game.Relocate(side,[gun],new(26,6));
        Step(game,side,32);
        Check(Unit(game,side,guide).Cell==goal,"Freigewordenes Ziel nicht erreicht");
        var hq=game.Map.Base(side.Other());
        session.Command(hq);
        Step(game,side,120);
        Check(session.View.Contacts.Single(p=>p.Kind==Kind.HQ).Health<Kind.HQ.Info().Health,
            "Zug nähert sich dem gegnerischen Hauptquartier nicht");
    }

    private static void RejoinThroughGuard(Side side)
    {
        var game=Course(side,rows=>
        {
            for (int y=0;y<rows.Length;y++) if (y!=6) rows[y][13]='T';
        });
        int guide=Place(game,side,new(11,6),Kind.Infantry);
        int troop=Place(game,side,new(3,6));
        int guard=Place(game,side,new(13,6));
        game.Order(side,[guard],OrderKind.Hold);
        Check(game.Enlist(side,[guide,troop])==null,"Zug vor Engstelle aufstellen");
        var session=new Session(()=>game,side,Difficulty.Normal);
        var goal=new Cell(24,6);
        session.Select([guide,troop],false);
        session.Command(goal);
        Step(game,side,120);
        Check(Unit(game,side,guide).Cell==goal && Unit(game,side,troop).Cell.Within(goal,Platoon.Radius) &&
            Unit(game,side,guard).Cell==new Cell(13,6),"Nachzügler bleibt vor eigener Wache stehen");
    }

    private static void GroupApproach(Side side)
    {
        var game=Course(side);
        var session=new Session(()=>game,side,Difficulty.Normal);
        var goal=new Cell(22,6);
        int guard=Place(game,side,goal);
        game.Order(side,[guard],OrderKind.Hold);
        // More squads than immediate neighbours, as with a leaderless platoon.
        var ids=column.Skip(1).Select(c=>Place(game,side,c)).ToArray();
        session.Select(ids,false);
        session.Command(goal);
        var places=session.View.Own.Where(p=>session.Selection.Contains(p.Id)).ToArray();
        Check(places.All(p=>p.WaitFor==goal && p.Target!=null) &&
            places.Select(p=>p.Target).Distinct().Count()==ids.Length,"Zu wenige Warteplätze stoppen die ganze Auswahl");
        Step(game,side,140);
        Check(ids.All(id=>Unit(game,side,id).Cell.Within(goal,3)) && Unit(game,side,guard).Cell==goal,
            "Gruppe erreicht belegtes Ziel nicht gemeinsam");
    }

    private static void Patrol(Side side)
    {
        var game=Course(side);
        Cell start=new(8,6), end=new(14,6);
        int walker=Place(game,side,start), guard=Place(game,side,end);
        game.Order(side,[guard],OrderKind.Stop);
        game.Order(side,[walker],OrderKind.Patrol,point:start,end:end);
        Step(game,side,26);
        Check(Unit(game,side,walker) is { Waiting:true,Assignment:MarchOrder } p && p.WaitFor==end &&
            p.Cell.Distance(end)==1,"Patrouille am gehaltenen Wendepunkt");
        game.Command(side,[guard],new(20,6));
        Step(game,side,4);
        Check(Unit(game,side,walker).Target==start,"Rückweg der Patrouille vergessen");
    }

    private static void IndependentCover(Side side)
    {
        var game=Course(side,rows=>rows[6][12]='O');
        Cell goal=new(12,6);
        int owner=Place(game,side,goal), other=Place(game,side,new(11,6));
        Step(game,side);
        game.SetAutonomy(side,Autonomy.Independent,[owner]);
        game.Order(side,[owner],OrderKind.Cover);
        game.Command(side,[other],goal);
        Step(game,side);
        Check(Unit(game,side,owner).Cell==goal && Unit(game,side,other).Waiting,
            "Verkehr verdrängt Stufe 4 aus erreichter Deckung");
        Step(game,side,Battle.TicksPerSecond);
        Check(Unit(game,side,owner).Duty!=null,"Erreichte Deckung blockiert Stufe 4");
    }

    private static void Passing(Side side)
    {
        var game=Course(side);
        int guard=Place(game,side,new(10,6));
        int walker=Place(game,side,new(9,6));
        game.Command(side,[walker],new(15,6));
        Step(game,side);
        var passing=Unit(game,side,walker);
        Check(Unit(game,side,guard).Cell==new Cell(10,6) && passing.Cell==new Cell(10,6) &&
            passing.Passage?.Steps[^1]==new Cell(11,6),"Gemeinsames Feld beim Passieren");
        Step(game,side,25);
        Check(Unit(game,side,guard).Cell==new Cell(10,6) && Unit(game,side,walker).Cell==new Cell(15,6),
            "Durchmarsch verschiebt den Posten");
    }

    private static void SharedCrossing(Side side)
    {
        var game=Course(side);
        Cell centre=new(10,6);
        int guard=Place(game,side,centre);
        int east=Place(game,side,new(9,6),Kind.Infantry);
        int south=Place(game,side,new(10,5),Kind.Pioneer);
        game.Order(side,[guard],OrderKind.Hold);
        game.Command(side,[east],new(14,6));
        game.Command(side,[south],new(10,9));
        Step(game,side);
        Check(game.Observe(side).Own.Count(p=>p.Cell==centre)==3 &&
            Unit(game,side,east).Passage?.Steps[^1]==new Cell(11,6) &&
            Unit(game,side,south).Passage?.Steps[^1]==new Cell(10,7),
            "Zwei Marschwege kreuzen auf einem gehaltenen Feld");
        int observer=Place(game,side.Other(),new(15,6),Kind.Balloon);
        var seen=game.Observe(side.Other()).Contacts.Where(p=>p.Cell==centre).ToArray();
        Check(seen.Length==3 && seen.All(p=>p.Passage==null && p.Target==null),
            "Durchgang verrät Ziele oder reservierte Schritte");
        game.Dismantle(side.Other(),observer);
        game.Order(side,[east],OrderKind.Stop);
        Check(Battle.HoldsPlace(Unit(game,side,east),new(11,6)) && !Battle.HoldsPlace(Unit(game,side,east),centre),
            "Halt sichert den Ausgang statt des Durchgangs");
        game.Command(side,[south],new(15,7));
        Step(game,side,35);
        Check(Unit(game,side,guard).Cell==centre && Unit(game,side,east) is { Halted:true, Passage:null } stopped &&
            stopped.Cell==new Cell(11,6) && Unit(game,side,south).Cell==new Cell(15,7),
            "Halt und Zielwechsel räumen das gemeinsame Feld");
    }

    private static void BlockedExit(Side side)
    {
        var game=Course(side);
        Cell start=new(9,6), crossing=new(10,6), end=new(11,6);
        int walker=Place(game,side,start), guard=Place(game,side,crossing);
        game.Order(side,[guard],OrderKind.Stop);
        game.Command(side,[walker],end);
        int late=Place(game,side,end);
        Step(game,side,8);
        Check(Unit(game,side,walker).Cell==start && Unit(game,side,guard).Cell==crossing &&
            Unit(game,side,late).Cell==end,"Durchgang ohne freien Ausgang");
        game.Command(side,[late],new(14,6));
        Step(game,side,16);
        Check(Unit(game,side,walker).Cell==end && Unit(game,side,guard).Cell==crossing,
            "Durchgang nach Freigabe des Ausgangs");
    }

    private static void FullPassage(Side side)
    {
        int X(int x)=>side==Side.Blue ? x : 30-x;
        var game=Course(side);
        Cell exit=new(X(5),3);
        int first=Place(game,side,new(X(3),3)), second=Place(game,side,new(X(4),3),Kind.Pioneer);
        int medic=Place(game,side,new(X(2),3),Kind.Medic);
        game.Order(side,[first,second],OrderKind.Stop);
        game.Command(side,[medic],new(X(7),3));
        Step(game,side);
        Check(Unit(game,side,medic).Passage is { Steps.Length:2 } pass && pass.Steps[^1]==exit &&
            Battle.PlacementError(game.Observe(side),Kind.Sandbags,exit)==Battle.OccupiedSite,
            "Ausgang hinter zwei Posten bleibt frei");
        game.Order(side,[medic],OrderKind.Stop);
        Step(game,side,20);
        Check(Unit(game,side,medic) is { Halted:true, Passage:null } stopped && stopped.Cell==exit &&
            Unit(game,side,first).Cell==new Cell(X(3),3) && Unit(game,side,second).Cell==new Cell(X(4),3),
            "Halt nach mehreren belegten Feldern");
    }

    private static void Protected(Side side,OrderKind order)
    {
        var game=Course(side,rows=>rows[6][12]='O');
        Cell goal=new(12,6);
        int owner=Place(game,side,order==OrderKind.Cover ? new(12,3) : goal);
        int a=Place(game,side,new(7,6)), b=Place(game,side,new(18,6));
        game.Order(side,[owner],order);
        var view=game.Observe(side);
        var preview=Battle.PreviewWalk(view,Unit(game,side,a),goal);
        Check(preview is {Waiting:true,Path.Length:>0} && preview.Path[^1].Distance(goal)==1 &&
            view.Own.SequenceEqual(game.Observe(side).Own),"Vorschau des Warteplatzes für "+order);
        game.Command(side,[a],goal);
        game.Order(side,[b],OrderKind.Advance,point:goal);
        Check(Unit(game,side,a).Target==preview!.Path[^1] && Unit(game,side,b).Target is Cell other &&
            other!=preview.Path[^1] && other.Distance(goal)==1,"Warteplätze nicht reserviert");
        Step(game,side,40);
        var first=Unit(game,side,a);
        var second=Unit(game,side,b);
        Check(first.Cell==preview.Path[^1] && second.Cell.Distance(goal)==1 &&
            Unit(game,side,owner).Cell==goal,"Geschütztes Ziel verfehlt");
        Step(game,side,20);
        Check(Unit(game,side,a).Cell==first.Cell && Unit(game,side,b).Cell==second.Cell &&
            Unit(game,side,owner).Cell==goal,"Unruhiger Warteplatz");
    }
}
