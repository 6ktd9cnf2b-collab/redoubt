using Redoubt;

internal static class PozieresChecks
{
    private const Side Blue=Side.Blue, Gold=Side.Gold;
    private static readonly Scenario Map=Somme.TrenchMaps[1];
    private static readonly MatchOptions All=new(Intensity.High,Intensity.High,true,true,true);

    private static void Check(bool ok,string message)
    {
        if (!ok) throw new Exception("Pozières · "+message);
    }

    private static Battle Field(MatchOptions rules,int seed=1916,Scenario? map=null)
    {
        map??=Map;
        var game=new Battle(map,seed,BattleRules.FreePractice,map.Starts.Where(p=>p.Kind==Kind.HQ)).Configure(rules);
        foreach (var side in Enum.GetValues<Side>()) game.SetAutonomy(side,Autonomy.Manual);
        return game;
    }

    private static Piece Add(Battle game,Side side,Kind kind,Cell at,int? health=null)
    {
        game.Add(side,kind,at,0,health);
        return game.Observe(side).Own.Last();
    }

    private static Piece Get(Battle game,Piece p) => game.Observe(p.Side).Own.Single(q=>q.Id==p.Id);
    private static void Step(Battle game,int n)
    {
        int start=game.Tick;
        for (int i=0;i<n;i++) game.Advance();
        Check(game.Tick==start+n,"Uhr");
    }

    internal static void Run()
    {
        Fire();
        Weather();
        Forecast();
        DeliveryComparison();
        foreach (var side in Enum.GetValues<Side>())
        {
            Facilities(side);
            RelieveAndSupply(side);
            MoveColumn(side);
            Sectors(side);
            Pressure(side);
            RebuiltWire(side);
            Passages(side);
            PassageOrders(side);
        }
        Network();
        Console.WriteLine("POZIÈRES OK · Beschuss, Wetter, Einrichtungen, Sektoren, Pioniere und Duell");
    }

    private static void Fire()
    {
        int west=0,total=0;
        var fields=new HashSet<Cell>();
        var intervals=new HashSet<int>();
        for (int seed=0;seed<32;seed++)
        {
            var stream=new OffMapBattery(Map,seed,All);
            var drumfire=new OffMapBattery(Map,seed,new(Intensity.Drumfire));
            int previous=0;
            for (int i=0;i<216;i++)
            {
                var shot=stream.Next();
                var rapid=drumfire.Next();
                intervals.Add(rapid.Tick-previous);
                previous=rapid.Tick;
                Check(rapid.At==shot.At && rapid.Origin==shot.Origin,"Trommelfeuer · unveränderte Zielwahl");
                Check(Map.Lines.All(l=>l.BeyondFront(shot.At)) && Map.Starts.All(s=>s.Cell!=shot.At),"Niemandsland");
                fields.Add(shot.At);
                if (shot.Origin==Blue) west++;
                total++;
            }
        }
        Check(intervals.SetEquals([2,3,4]),"Trommelfeuer · 0,5 bis 1 Sekunde");
        Check(Math.Abs(2*west-total)<total/20 && fields.Count>1400,"Verteilung");
        Console.WriteLine($"Außenfeuer · {total} Einschläge auf {fields.Count} Feldern · {west} von Westen");
        foreach (var level in Enum.GetValues<Autonomy>())
        {
            var game=Field(new(Trial:true));
            var team=game.Observe(Blue).Own.Where(p=>p.Kind==Kind.Infantry).ToArray();
            game.Order(Blue,[team[1].Id],OrderKind.Hold);
            Step(game,73);
            game.SetAutonomy(Blue,level);
            game.Paused=true;
            game.Advance();
            Check(game.Tick==73,"Pause");
            game.Paused=false;
            Step(game,1);
            var view=game.Observe(Blue);
            foreach (var side in Enum.GetValues<Side>())
            {
                var before=game.Observe(side);
                Check(!before.Shots(.5f).Any() && !before.FiringGuns().Any() && before.Explosions.Count==0 &&
                    before.Incoming.Length==0 && before.Own.All(p=>p.WarningUntil==0 && p.Response?.Shell!=true),"Vorwarnung");
            }
            Check((view.Stance(Get(game,team[0]))==Posture.Prone)==(level!=Autonomy.Manual),"Schutzreaktion "+level);
            var session=new Session(()=>game,Blue,Difficulty.Normal);
            session.Select([team[0].Id],false);
            var next=new Cell(37,27);
            session.Order(session.Selection,OrderKind.Advance,point:next,append:true);
            Check(session.Waypoints.SequenceEqual([next]),"Folgeauftrag vor Gegenbefehl");
            session.Order(session.Selection,OrderKind.Patrol);
            Check(session.Waypoints.SequenceEqual([next]),"Abgelehnter Befehl löscht Weg während Schutzreaktion · "+level);
            game.StopBarrage(Blue);
            Step(game,6);
            view=game.Observe(Blue);
            Check(view.Ammunition==Battle.StartingAmmunition && view.Crater(new(36,27)) &&
                view.Explosions.Single() is { Origin:Blue, Width:3 } && Get(game,team[1]).Cell==team[1].Cell &&
                Get(game,team[1]).Health<team[1].Health,"Wirkung und Halt");
            Step(game,80);
            Check(game.Observe(Blue).Explosions.Count==0,"Nur ein Probeschuss");
        }
        var regular=Field(new(Trial:true));
        var post=Add(regular,Gold,Kind.Field,new(49,27));
        Step(regular,73);
        regular.Order(Gold,[post.Id],OrderKind.Barrage,point:new(36,27));
        Step(regular,1);
        Check(regular.Observe(Blue).Own.Any(p=>p.WarningUntil==80) &&
            regular.Observe(Gold).Incoming.Length==1,"Gleichzeitige Warnung");
    }

    private static void Weather()
    {
        var clear=Field(new(Weather:Intensity.High));
        var other=Field(new(Artillery:Intensity.High,Weather:Intensity.High));
        var game=Field(new(Weather:Intensity.High));
        var sniper=Add(game,Blue,Kind.Sniper,new(30,12));
        var target=Add(game,Gold,Kind.Infantry,new(35,12),500);
        var gun=Add(game,Blue,Kind.Field,new(22,12));
        var seen=game.Observe(Blue);
        Check(seen.Contacts.Any(p=>p.Id==target.Id),"Sichtprobe bei klarem Wetter");
        int warnings=0;
        while (game.Observe(Blue).Weather!=Conditions.Fog)
        {
            if (game.Observe(Blue).Forecast==Conditions.Fog) warnings++;
            Step(game,1);
        }
        var fog=game.Observe(Blue);
        Check(warnings==20 && !fog.SameObservers(seen) && fog.Visible(new(33,12)) &&
            !fog.Visible(new(34,12)) && !fog.Contacts.Any(p=>p.Id==target.Id),"Nebel ohne Bewegung");
        bool[] mask=new bool[fog.Board.Width*fog.Board.Height];
        fog.FillVisibility(mask);
        Check(fog.Board.Cells().All(c=>mask[c.X+c.Y*fog.Board.Width]==fog.Visible(c)),"Sichtmaske");
        Check(!fog.Visible(new(35,14)) && game.Order(Blue,[gun.Id],OrderKind.Barrage,point:new(35,14)).Contains("Trommelfeuer"),
            "Verdecktes Feld");
        int last=Get(game,sniper).LastAttack;
        Step(game,79);
        Check(Get(game,sniper).LastAttack==last && Get(game,gun).LastAttack>last &&
            Get(game,gun).Assignment is FireOrder,"Kontaktverlust und Trommelfeuer");
        Step(game,1);
        Check(game.Observe(Blue).Contacts.Any(p=>p.Id==target.Id),"Aufklaren");
        int Cost(BattleView v,int x,int y) => Enumerable.Range(x,4).Sum(i=>v.TravelTicks(new(i,y),new(i+1,y)));
        for (int t=0;t<560;t++)
        {
            var a=clear.Observe(Blue);
            var b=other.Observe(Gold);
            Check((a.Weather,a.Forecast,a.ChangeIn)==(b.Weather,b.Forecast,b.ChangeIn),"Getrennte Zufallsfolgen");
            Check(Cost(a,28,15)==8 && Cost(a,30,12)==(a.Weather==Conditions.Rain ? 16 : 12),"Straße und Feld");
            if (a.Forecast==Conditions.Rain && a.ChangeIn==2)
            {
                var unit=Add(clear,Blue,Kind.Infantry,new(30,12));
                clear.Order(Blue,[unit.Id],OrderKind.Advance,point:new(34,12));
                Step(clear,1); Step(other,1); t++;
                int arrival=Get(clear,unit).MoveAt;
                Step(clear,1); Step(other,1); t++;
                var walk=Battle.PreviewWalk(clear.Observe(Blue),Get(clear,unit),new(34,12))!;
                Check(Get(clear,unit).MoveAt==arrival && walk.Ticks==10,"Begonnener Schritt im Regen");
                Step(clear,walk.Ticks); Step(other,walk.Ticks); t+=walk.Ticks;
                Check(Get(clear,unit).Cell==new Cell(34,12),"Ankunft wie Vorschau");
            }
            Step(clear,1); Step(other,1);
        }
    }

    private static void Forecast()
    {
        foreach (var (level,low,high) in new[]{(Intensity.Low,70,100),(Intensity.Medium,40,70),(Intensity.High,20,40)})
        {
            var game=Field(new(Weather:level));
            var balloon=Add(game,Gold,Kind.Balloon,new(35,12));
            var sky=Add(game,Blue,Kind.Balloon,new(17,15));
            int start=0;
            foreach (var phase in new[]{Conditions.Fog,Conditions.Rain})
            {
                while (game.Observe(Blue).Forecast==null && game.Tick<=start+high*4) Step(game,1);
                var seen=game.Observe(Gold);
                Check(seen.Forecast==phase && seen.ChangeIn==20 && seen.Tick+20-start>=low*4 &&
                    seen.Tick+20-start<=high*4,"Klarphase und Vorschau");
                Step(game,20);
                foreach (var observer in new[]{balloon,sky}) Check(Get(game,observer).Sight==
                    observer.Stats.Sight/(phase==Conditions.Fog ? 2 : 1),"Ballonsicht");
                Step(game,79);
                Check(game.Observe(Blue).Weather==phase && game.Observe(Gold).Forecast==Conditions.Clear,"Aufklaren");
                Step(game,1);
                start=game.Tick;
            }
        }
        foreach (var side in new[]{Blue,Gold})
        {
            var game=Field(new(Weather:Intensity.High));
            var sniper=Add(game,side,Kind.Sniper,new(30,12));
            while (game.Observe(side).Weather!=Conditions.Fog) Step(game,1);
            Check(Get(game,sniper).Sight==3 && !game.Observe(side).Visible(new(34,12)),"Bodensicht");
            var gun=Add(game,side,Kind.Field,new(21,12));
            Step(game,73);
            game.Order(side,[gun.Id],OrderKind.Barrage,point:new(33,12));
            Step(game,7);
            Check(game.Observe(side).Weather==Conditions.Clear && !game.Observe(side).Visible(new(35,12)),
                "Rauch bleibt beim Aufklaren");
            game.StopBarrage(side);
            Step(game,48);
            Check(game.Observe(side).Visible(new(35,12)),"Sicht nach Rauch");
        }
    }

    private static void RelieveAndSupply(Side side)
    {
        var game=Field(new(Facilities:true));
        Cell depot=new(39,16),door=new(40,16);
        var first=Add(game,side,Kind.Infantry,door);
        game.Command(side,[first.Id],depot,true);
        Step(game,22);
        var post=Add(game,side,Kind.Field,new(25,27));
        game.Order(side,[post.Id],OrderKind.Barrage,point:new(36,27));
        Step(game,88);
        game.StopBarrage(side);
        int stock=game.Observe(side).Ammunition;
        Step(game,10);
        Check(stock<=22 && game.Observe(side).Ammunition==stock+10,"Genau eine Lieferung mit Depot");
        game.Command(side,[first.Id],door);
        Step(game,1);
        Check(game.Observe(side).AmmunitionDelivery==8,"Depot verlassen");
        game.Command(side,[first.Id],new(46,15));
        Step(game,36);
        var replacement=Add(game,side.Other(),Kind.Infantry,door);
        Check(game.Command(replacement.Side,[replacement.Id],depot,true)==null,"Gegenseite übernimmt");
        Step(game,20);
        Check(!game.Observe(replacement.Side).Facilities[1].Active,"Übernahme beginnt bei null");
        Step(game,1);
        Check(game.Observe(replacement.Side).Facilities[1].Active && game.Observe(side).AmmunitionDelivery==8,
            $"Depot wechselt die Seite · {game.Observe(replacement.Side).Facilities[1]} · {Get(game,replacement).Cell}");
    }

    // Isolate #195 in its existing supply drill. A depot only augments a
    // real delivery, including a delayed one. No permanent fourth rule.
    private static void DeliveryComparison()
    {
        foreach (bool depot in new[]{false,true})
        {
            var game=Battle.ConnectionDrill(terrain:Map).Configure(new(Facilities:depot));
            game.SetAutonomy(Blue,Autonomy.Manual);
            var guard=Add(game,Blue,Kind.Infantry,new(40,16));
            game.Command(Blue,[guard.Id],new(39,16),true);
            var gun=game.Observe(Blue).Own.Single(p=>p.Kind==Kind.Field);
            game.Order(Blue,[gun.Id],OrderKind.Barrage,point:new(36,27));
            Step(game,110);
            game.StopBarrage(Blue);
            int stock=game.Observe(Blue).Ammunition;
            Step(game,10);
            Check(stock<=22 && game.Observe(Blue).Ammunition==stock,"Sperre hält Lieferung zurück");
            var work=SupplyLine.Preview(game.Observe(Blue));
            Check(work!=null && game.Dig(Blue,work)==null,"Gesperrte Verbindung ausheben");
            Step(game,48);
            Check(game.Observe(Blue).Ammunition==stock+(depot ? 10 : 8),"Depot bei Wiederöffnung");
        }
    }

    private static void MoveColumn(Side side)
    {
        for (int count=0;count<=2;count++)
        {
            var game=Field(new(Passages:true));
            int sign=side==Blue ? 1 : -1;
            for (int i=0;i<count;i++)
            {
                var engineer=Add(game,side,Kind.Pioneer,new(39+i,22-sign));
                Check(game.OpenPassage(side,[engineer.Id],new(39+i,22))==null,"Öffnen für Zug");
            }
            Step(game,32);
            foreach (var p in game.Observe(side).Own.Where(p=>p.Kind==Kind.Pioneer))
                game.Command(side,[p.Id],new(p.Cell.X==39 ? 36 : 43,22-sign));
            Step(game,16);
            var cells=Map.Board.Cells().Where(c=>Map.Board.Open(c) && !Map.Board.Trenches.Contains(c) &&
                (22-c.Y)*sign>=2 && (22-c.Y)*sign<=5 && Math.Abs(c.X-39)<=3)
                .OrderBy(c=>c.Distance(new(39,22-2*sign))).Take(12).ToArray();
            var ids=cells.Select((c,i)=>Add(game,side,Kind.Infantry,c).Id).ToArray();
            var target=new Cell(39,22+3*sign);
            Check(game.Enlist(side,ids)==null && game.DirectPlatoon(side,1,Mission.Position,target)==null,"Gartenmarsch");
            Step(game,180);
            var end=game.Observe(side).Members(1).ToArray();
            Check(end.Length==12 && end.All(p=>p.Cell.Within(target,Platoon.Radius)) &&
                end.Any(p=>p.Cell==target),$"Zug durch Garten {side} {count}");
        }
    }

    private static void Facilities(Side side)
    {
        foreach (var map in new[]{Map,Somme.Pozieres})
        foreach (var post in Field(new(Facilities:true),map:map).Observe(side).Facilities)
        {
            var game=Field(new(Facilities:true),map:map);
            var start=Board.Cardinal(post.Cell).First(c=>map.Board.Open(c) && !map.Board.Trenches.Contains(c));
            var unit=Add(game,side,Kind.Infantry,start);
            HousePost State() => game.Observe(side).Facilities.Single(p=>p.Cell==post.Cell);
            void Enter() => Check(game.Command(side,[unit.Id],post.Cell,true)==null,"Einziehen "+post);
            Enter();
            Step(game,20);
            Check(!State().Active && State().Progress==19,"Einnahmedauer");
            game.Command(side,[unit.Id],start);
            Step(game,1);
            Check(State().Progress==0,"Abbruch");
            Step(game,4);
            Enter();
            Step(game,21);
            var view=game.Observe(side);
            Check(State().Active && State().Side==side && view.Control.All(c=>c==null) && view.Score==0 &&
                view.Control.Length==(map.TrenchVictory ? 3 : 2),"Getrennte Wertung");
            Check(game.Observe(side.Other()).Facilities.All(p=>p.Side==null && p.Progress==0),"Verdeckte Besatzung");
            if (post.Function==Facility.Lookout)
            {
                Check(Get(game,unit).Sight==unit.Stats.Sight+2,"Beobachter");
                game.Order(side,[unit.Id],OrderKind.Ambush,point:post.Cell);
                Check(!Get(game,unit).Lookout && !State().Active,"Hinterhalt sofort ohne Beobachter");
                Step(game,Battle.AmbushTicks);
                Check(Get(game,unit).Concealed && !State().Active && Get(game,unit).Sight==unit.Stats.Sight,"Hinterhalt");
            }
            if (post.Function==Facility.Depot)
            {
                Check(view.AmmunitionDelivery==10 && view.Ammunition==24,"Keine Sofortlieferung");
                Step(game,Battle.DeliveryTicks-game.Tick);
                Check(game.Observe(side).Ammunition==32,"Kapazität");
            }
            if (post.Function==Facility.Hospital)
            {
                var patient=Add(game,side,Kind.Infantry,new(44,22),50);
                Step(game,4);
                Check(Get(game,patient).Health==50,"Keine Selbstheilung");
                var medic=Add(game,side,Kind.Medic,new(43,22));
                game.Command(side,[medic.Id],patient.Cell);
                Step(game,4);
                Check(Get(game,patient).Health==58,"Behandlung an der Grenze");
            }
        }
    }

    private static void Sectors(Side side)
    {
        var site=new Cell(39,26);
        int x=side==Gold ? -1 : 1;
        var forward=new Cell(39+4*x,26);
        var flank=new Cell(39,23);
        var game=Field(new(Sectors:true));
        var nest=Add(game,side,Kind.Nest,site);
        Check(nest.Threatens(forward) && nest.Threatens(new(39+2*x,24)) && !nest.Threatens(new(39+x,24)) &&
            !nest.Threatens(flank) && !nest.Threatens(new(39+5*x,26)),"90° und Reichweite");
        var victim=Add(game,side.Other(),Kind.Infantry,flank);
        Check(game.AimNest(side,nest.Id,forward)==null && game.AimNest(side.Other(),nest.Id,flank)!=null &&
            game.Command(side,[nest.Id],flank)!=null,"Festes MG");
        Step(game,10);
        Check(Get(game,nest).LastAttack<0,"Flanke frei");
        game.AimNest(side,nest.Id,null);
        Step(game,1);
        Check(Get(game,nest).Mount!.TurningTo is { X:0,Y:-3 } &&
            game.Observe(side.Other()).Contacts.Single(p=>p.Id==nest.Id).Mount!.TurningTo==null,"Schwenk geschützt");
        Step(game,7);
        Check(Get(game,nest).LastAttack<0,"Feuerpause");
        Step(game,1);
        Check(Get(game,nest).LastAttack==game.Tick && game.Pressure(victim).Level>0,"Feuer nach Schwenk");
        Step(game,2);
        Check(game.Pressure(victim).Slowed,"Niederhalten");
        game.AimNest(side,nest.Id,forward);
        Step(game,3);
        game.AimNest(side,nest.Id,new(39+x,27));
        Step(game,10);
        Check(Get(game,nest).Mount is { Fixed:true,Facing.Y:1 } && game.Pressure(victim).Level<8,"Schwenk ersetzt und Erholung");
        var priority=Field(new(Sectors:true));
        var gun=Add(priority,side,Kind.Nest,site);
        Add(priority,side.Other(),Kind.Infantry,forward);
        Add(priority,side.Other(),Kind.Infantry,flank);
        Step(priority,1);
        Check(Get(priority,gun).Mount==gun.Mount && priority.Observe(side).Impacts.Any(i=>i.At==forward),"Sektor halten");
    }

    private static void Pressure(Side side)
    {
        int Volley(bool cover,bool led,bool second=false)
        {
            var game=Field(new(Sectors:true));
            int dx=side==Blue ? 1 : -1;
            var at=cover ? new Cell(34,27) : new Cell(36,27);
            var victim=Add(game,side.Other(),Kind.Infantry,at);
            if (led) game.Enlist(victim.Side,[victim.Id,Add(game,victim.Side,Kind.Infantry,new(at.X,at.Y+2)).Id]);
            Add(game,side,Kind.Nest,new(at.X-3*dx,at.Y));
            if (second) Add(game,side,Kind.Nest,new(at.X-4*dx,at.Y));
            Step(game,1);
            return game.Pressure(victim).Level;
        }
        int exposed=Volley(false,false);
        Check(exposed>=6 && exposed==Volley(false,false,true) && Volley(true,false)<exposed &&
            Volley(false,true)<exposed && Volley(true,true)<Volley(true,false),"Druck und Deckung");
        var miss=default(Suppression).Step(1,true,false,false,false,false);
        Check(miss is { Level:6, Hit:false } && miss.Step(5,false,false,false,false,false)==miss &&
            miss.Step(6,false,false,false,false,false).Level==5,"Fehlschuss und Ruhezeit");
        var game=Field(new(Sectors:true));
        var site=game.Observe(side).Board.Cells().First(c=>Battle.PlacementError(game.Observe(side),Kind.Nest,c)==null);
        var aim=site with { Y=site.Y==0 ? 1 : site.Y-1 };
        Check(game.Build(side,Kind.Nest,site,aim)==null &&
            game.Observe(side).Own.Last().Mount is { Fixed:true,Facing.X:0 },"Vorgabe beim Bau");
        var automatic=Field(new(Sectors:true));
        var nest=Add(automatic,side,Kind.Nest,new(39,26));
        Add(automatic,side.Other(),Kind.Infantry,new(39,23));
        Step(automatic,3);
        Check(Get(automatic,nest).Mount!.TurningTo!=null &&
            automatic.AimNest(side,nest.Id,new(39,29))==null,"Automatik übersteuern");
        Step(automatic,8);
        Check(Get(automatic,nest).Mount is { Fixed:true,Facing.Y:3 } &&
            Get(automatic,nest).LastAttack<0,"Vorgabe überstimmt Automatik");
    }

    private static void RebuiltWire(Side side)
    {
        var game=Field(new(Passages:true));
        var view=game.Observe(side.Other());
        var line=(from site in view.Board.Cells()
                  where Battle.SectionError(view,Kind.Wire,site)==null
                  from end in Board.Cardinal(site)
                  where view.Board.Open(end) && Battle.SectionError(view,Kind.Wire,end)==null
                  from near in Board.Cardinal(site)
                  where near!=end && view.Board.Open(near) && !view.Own.Any(p=>p.Occupies(near))
                  select (site,end,near)).First();
        Check(game.OrderLine(side.Other(),Kind.Wire,line.site,line.end)==null,"Baulinie");
        Step(game,20);
        Check(!PassageWork.Known(game.Observe(side)).Contains(line.site),"Unsichtbarer Draht");
        var crew=Add(game,side,Kind.Pioneer,line.near);
        Check(game.OpenPassage(side,[crew.Id],line.site)==null,"Gegnerischer Draht");
        Step(game,16);
        var after=game.Observe(side.Other());
        var neighbour=after.Own.Single(p=>p.Kind==Kind.Wire);
        Check(neighbour.Cell==line.end && after.Links(side.Other(),Kind.Wire,line.end)==0 &&
            game.Dismantle(side.Other(),neighbour.Id)==null,"Anschlüsse und eigener Abbau");
    }

    private static void Passages(Side side)
    {
        var game=Field(new(Passages:true,Facilities:true));
        var start=new Cell(39,21);
        var end=new Cell(39,23);
        var p=Add(game,side,Kind.Pioneer,start);
        var q=Add(game,side,Kind.Pioneer,new(42,20));
        var first=game.Observe(side);
        var wire=Map.Sites.Wire;
        var wall=Map.Sites.Wall;
        var plan=Battle.PreviewPassage(first,new HashSet<int>{q.Id,p.Id},wire)!;
        Check(plan.Crew==p.Id && plan.Workplace==start && plan.Saving>0 &&
            first.Board.Route(start,end)!.Length>2 && !first.Board.Adjacent(start,new(40,22)),"Garten geschlossen");
        void Open() => Check(game.OpenPassage(side,[q.Id,p.Id],wire)==null,"Draht");
        Open();
        Check(game.OpenPassage(side,[q.Id],wire)!=null && Get(game,q).Assignment==null,"Doppelauftrag");
        Step(game,15);
        game.Command(side,[p.Id],null);
        Step(game,1);
        Check(!game.Observe(side).Board.Open(wire),"Abbruch");
        Open(); Step(game,16);
        var second=game.Observe(side);
        Check(second.Board.Route(start,end)!.SequenceEqual(new[]{wire,end}) && !second.Board.Open(wall) &&
            !first.Board.Open(wire) && Map.Board.Open(wire),"Ein Durchgang und unveränderte Vorlage");
        var other=Add(game,side,Kind.Pioneer,new(40,23));
        Check(game.OpenPassage(side,[other.Id],wall)==null,"Mauer");
        Step(game,32);
        var opened=game.Observe(side.Other());
        Check(opened.Board.Open(wall) && opened.Board.Route(end,start)!.Length==2 &&
            opened.Houses[new(41,22)]==first.Houses[new(41,22)],"Gegenangriff und Lazarett");
        var link=Map.Sites.Link;
        var work=Add(game,side,Kind.Pioneer,new(29,8));
        Check(game.OpenPassage(side,[work.Id],link)==null,"Verbindung");
        Step(game,24);
        Check(game.Observe(side).Shelter(link) && game.Observe(side).Board.Open(link),"Grabendeckung");
        var dead=Field(new(Passages:true));
        var doomed=Add(dead,side,Kind.Pioneer,start,1);
        dead.OpenPassage(side,[doomed.Id],wire);
        Step(dead,9);
        var battery=Add(dead,side.Other(),Kind.Field,new(26,22));
        dead.Order(side.Other(),[battery.Id],OrderKind.Barrage,point:start);
        Step(dead,7);
        Check(dead.Observe(side).Own.All(t=>t.Id!=doomed.Id) && !dead.Observe(side).Board.Open(wire),
            "Ausfall hat Vorrang vor Abschluss");
        var direct=Field(new(Passages:true));
        var worker=Add(direct,side,Kind.Pioneer,start);
        var gun=Add(direct,side,Kind.Field,new(26,22));
        direct.OpenPassage(side,[worker.Id],wire);
        Step(direct,9);
        direct.Order(side,[gun.Id],OrderKind.Barrage,point:wire);
        Step(direct,7);
        Check(direct.Observe(side).Board.Open(wire) && Get(direct,worker).Assignment==null,"Artillerie beendet Arbeit");
    }

    private static void PassageOrders(Side side)
    {
        foreach (bool planning in new[]{false,true})
        {
            var game=Field(new(Passages:true));
            int near=Add(game,side,Kind.Pioneer,new(39,21)).Id;
            int far=Add(game,side,Kind.Pioneer,new(42,20)).Id;
            int foot=Add(game,side,Kind.Infantry,new(43,20)).Id;
            var session=new Session(()=>game,side,Difficulty.Normal);
            var site=Map.Sites.Wire;
            Cell goal=new(39,23);
            int[] ids=[far,near,foot];
            session.Order(ids,OrderKind.Advance,point:goal,append:true);
            if (planning) session.BeginPlan();
            var command=new PlayerCommand(PlayerAction.OpenPassage,Units:ids,Point:site);
            session.Select([near],false);
            Check(session.Submit(command)==null,"Gemischter Auftrag für einen Durchgang");
            if (planning)
            {
                Check(session.Waypoints.SequenceEqual([site]),"Vorschau ersetzt nur den Weg des arbeitenden Pioniers");
                session.UndoDraft();
                Check(session.Waypoints.SequenceEqual([goal]),"Rücknahme stellt das Marschziel wieder her");
                session.Submit(command);
                session.Select([foot],false);
                session.FinishPlan(true);
            }
            session.Select([near],false);
            Check(!session.Waypoints.Any() && session.View.Own.Single(p=>p.Id==near).Assignment is PassageWork,
                "Der beauftragte Pionier hat sein früheres Folgeziel abgelegt");
            foreach (int id in new[]{far,foot})
            {
                session.Select([id],false);
                Check(session.Submit(command)!=null && session.Waypoints.SequenceEqual([goal]),
                    "Doppelauftrag abgewiesen, übrige Folgeziele bleiben erhalten");
            }
        }
    }

    private static void Network()
    {
        var setup=new DuelSettings(1,DuelMode.Front,Gold) { Options=All with { Artillery=Intensity.Drumfire } };
        var client=DuelSettings.Decode(setup.Encode());
        Check(client==setup,"Stufen");
        var a=new Duel(setup,Blue,1916);
        var b=new Duel(client,Gold,1916);
        foreach (var duel in new[]{a,b})
        {
            duel.Session.Match.Add(Blue,Kind.Pioneer,new(39,21),0);
            duel.Session.Match.Add(Gold,Kind.Nest,new(39,26),0);
        }
        var blue=a.Session.View.Own.Last();
        var gold=b.Session.View.Own.Last();
        var start=a.Session.View;
        var site=start.Board.Cells().First(c=>Battle.PlacementError(start,Kind.Nest,c)==null);
        var aim=site with { Y=site.Y==0 ? 1 : site.Y-1 };
        Check(a.Queue(new(PlayerAction.Build,(int)Kind.Nest,Point:site,End:aim))==null,"MG-Baurichtung im Duell");
        Check(a.Queue(new(PlayerAction.OpenPassage,Units:[blue.Id],Point:Map.Sites.Wire))==null &&
            b.Queue(new(PlayerAction.AimNest,Units:[gold.Id],Point:new(39,23)))==null,"Duellbefehle");
        for (int tick=1;tick<=520;tick++)
        {
            var frame=a.Seal();
            a.Complete(b.Seal()[2..]);
            b.Complete(frame[2..]);
            Check(a.Session.Match.Checksum()==b.Session.Match.Checksum(),"Synchronität");
            if (tick==1) Check(a.Session.View.Own.Any(p=>p.Cell==site && p.Mount is { Fixed:true,Facing.X:0 }),"Duell-Bau");
            if (tick<=16) Check(a.Session.View.Board.Open(Map.Sites.Wire)==(tick==16),"Öffnungszeit");
        }
    }
}
