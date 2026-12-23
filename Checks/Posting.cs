using Redoubt;

internal static class PostingChecks
{
    private static void Check(bool ok,string detail)
    {
        if (!ok) throw new Exception("Verteilung · "+detail);
    }

    private static void Step(Battle game,int count)
    {
        for (int i=0;i<count;i++) game.Advance();
    }

    private static int Place(Battle game,Side side,Kind kind,Cell at)
    {
        game.Add(side,kind,at,0);
        return game.Observe(side).Own.Single(p=>p.Cell==at).Id;
    }

    public static void Run()
    {
        CheckFront();
        foreach (var side in Enum.GetValues<Side>())
        {
            foreach (var map in Somme.Maps)
                Spread(map,side);
            // Corners, trench bends and a narrow passage next to objective A.
            NarrowExit(Somme.Beaumont,side,side==Side.Blue ? new(13,1) : new(63,31));
            NarrowExit(Somme.Pozieres,side,side==Side.Blue ? new(9,9) : new(63,12));
            NarrowExit(Somme.TrenchMaps[1],side,new(35,6));
            LongQueue(side);
            Capacity(side);
            Control(side);
            Access(side);
            Damage(side);
        }
        Console.WriteLine("Zugausbildung, Grabenverteilung, Abstand, Reserve, Nachrücken und Rückzug bestanden.");
    }

    internal static void CheckFront()
    {
        foreach (var map in Somme.TrenchMaps)
        foreach (bool platoons in new[]{false,true})
        {
            var game=new Battle(map,1916);
            Check(FrontDeployment.Prepare(game,Side.Blue,platoons)==46,map.Name+" · Stärke der Frontmessung");
            foreach (var side in Enum.GetValues<Side>())
            {
                var view=game.Observe(side);
                Check(view.Platoons.Length==(platoons ? 2 : 0) &&
                    view.Platoons.All(g=>view.Members(g.Number).Count()==10 && g.Order?.Task==Mission.Capture),
                    $"{map.Name} · {side} · Frontmessung mit Zugführung {platoons}");
            }
        }
    }

    public static void CheckExits()
    {
        int tested = 0;
        foreach (var map in Somme.Maps.Concat(Somme.TrenchMaps))
        foreach (var side in Enum.GetValues<Side>())
        {
            int step = Math.Sign(map.Base(side.Other()).X-map.Base(side).X);
            var front = map.Lines[(int)side].Front;
            foreach (var site in map.Board.Cells())
            {
                if (map.Terrain(site) is not ('.' or '=') || map.Zones.Any(z=>z.Cell==site))
                    continue;
                bool nearFront = front.Contains(site with { X=site.X-step }) || front.Contains(site with { X=site.X-2*step });
                if (!nearFront && !map.Zones.Any(z=>site.Within(z.Cell,Battle.ZoneRadius)))
                    continue;
                if (map.Headquarters(side).Within(site,Battle.BaseRadius))
                    continue;
                NarrowExit(map,side,site,5);
                NarrowExit(map,side,site,10);
                tested++;
            }
        }
        Check(tested>0,"Keine Standorte geprüft");
        Console.WriteLine($"Ausgänge an {tested} Standorten mit je 5 und 10 Trupps bestanden.");
    }

    private static void NarrowExit(Scenario map,Side side,Cell site,int count = 10)
    {
        var game = map.Drill(side);
        int id = Place(game,side,Kind.Barracks,site);
        string location = $"{map.Name} Grabenherrschaft={map.TrenchVictory} {side} {site} ×{count}";
        Check(game.PlanPlatoon(side,id,new([..Enumerable.Repeat(Kind.Infantry,count)]))==null,"Bestellung "+location);
        Step(game,Batch.Preparation.BuildTicks+count*Kind.Infantry.Info().BuildTicks+17*Battle.TicksPerSecond);
        var view=game.Observe(side);
        var recruits=view.Members(1).ToArray();
        Check(!view.Training.ContainsKey(id) && recruits.Length==count &&
            recruits.Count(p=>p.Kind==Kind.Infantry)==count && recruits.All(p=>p.Automatic==null) &&
            TrafficChecks.SeparateStops(recruits,view.Tick),"Ausgang blockiert "+location);
    }

    private static void Spread(Scenario map,Side side)
    {
        var game=map.Drill(side);
        BattleView View()=>game.Observe(side);
        var school=FrontDeployment.BarracksSite(View());
        int id=Place(game,side,Kind.Barracks,school);
        var plan=new PlatoonPlan([..Enumerable.Repeat(Kind.Infantry,5),
            Kind.Sniper,Kind.Sniper,Kind.Sniper,Kind.Flame,Kind.Flame,Kind.Flame]);
        Check(game.PlanPlatoon(side,id,plan)==null && game.Train(side,id,Kind.Pioneer,2)==null,"Ausbildung");
        Step(game,550);
        var view=View();
        Check(view.Training.Count==0 && view.Members(1).Count()==11 &&
            view.Members(1).All(p=>p.Automatic==null) && view.Own.Count(p=>p.Kind==Kind.Pioneer &&
            p.PlatoonNumber==null && p.Automatic?.BarracksId==id)==2,"Zugbindung und Pioniere "+map.Name);
        var fighters=view.Members(1).Where(p=>p.Kind.PlatoonOnly()).Select(p=>p.Id).ToArray();
        Check(game.Disband(side,1)==null,"Zug auflösen");
        game.Order(side,fighters,OrderKind.Retreat);
        Step(game,550);
        var posted=View().Own.Where(p=>fighters.Contains(p.Id)).ToArray();
        Check(posted.Length==11 && posted.All(p=>p.Automatic is {AfterRetreat:true,Trench:true} &&
            p.Target==null && map.Lines[(int)side].Front.Contains(p.Cell)) &&
            posted.Select(p=>p.Cell.Y/8).Distinct().Count()==4,"Verteilung nach Rückzug "+map.Name);
        foreach (var flame in posted.Where(p=>p.Kind==Kind.Flame))
            Check(posted.All(p=>p.Id==flame.Id || Math.Abs(p.Cell.X-flame.Cell.X)>1 ||
                Math.Abs(p.Cell.Y-flame.Cell.Y)>1),"Abstand "+map.Name);
        Step(game,80);
        Check(View().Own.Where(p=>fighters.Contains(p.Id)).Select(p=>p.Cell)
            .SequenceEqual(posted.Select(p=>p.Cell)),"Unruhe "+map.Name);
    }

    // Three front positions, one support position and an opposing line.
    private static Battle Field(Side side)
    {
        var grid = Enumerable.Range(0,15).Select(_=>new string('.',31).ToCharArray()).ToArray();
        grid[7][2]='H';
        grid[7][28]='Q';
        grid[0][1]=grid[1][1]=grid[2][1]='A';
        grid[0][29]=grid[1][29]=grid[2][29]='D';
        grid[2][15]=grid[12][15]='*';
        grid[7][6]=grid[3][10]=grid[7][10]=grid[11][10]=grid[7][20]='L';
        grid[5][7]='#';
        if (side==Side.Gold)
            foreach (var row in grid)
                for (int x=0;x<row.Length;x++)
                    row[x]=row[x] switch {'A'=>'D','D'=>'A','H'=>'Q','Q'=>'H',_=>row[x]};
        return new Scenario("Verteilung","1916","Übung","Blau","Gold",
            grid.Select(row=>new string(row)).ToArray()).Drill(side);
    }

    private static void LongQueue(Side side)
    {
        var map = Somme.Beaumont;
        var game = map.Drill(side);
        var home = map.Base(side);
        var barracks = Place(game,side,Kind.Barracks,home with {Y=home.Y+2});
        var free=map.Board.Cells().Where(c=>map.Board.Open(c) && !map.Board.Trenches.Contains(c) &&
            !game.Observe(side).Own.Any(p=>p.Occupies(c))).OrderBy(c=>c.Distance(home)).Take(38).ToArray();
        var ids=free.Select(c=>Place(game,side,Kind.Infantry,c)).ToArray();
        game.Order(side,ids,OrderKind.Retreat);
        Step(game,900);
        var group = game.Observe(side).Own.Where(p=>p.Id>barracks).ToArray();
        int front = group.Count(p=>map.Lines[(int)side].Front.Contains(p.Cell));
        int rear = group.Count(p=>map.Lines[(int)side].Rear.Contains(p.Cell));
        Check(group.Length==38 && front==32 && rear==(side==Side.Blue ? 6 : 0) &&
            group.Where(p=>p.Automatic?.Trench==true).All(p=>p.Target==null),$"Lange Reihe {side} {front} / {rear} "+string.Join(" ",group.Select(p=>$"{p.Cell}>{p.Target}")));
        if (side==Side.Gold)
        {
            // The whole line is occupied. A commanded squad still needs to
            // reach a ladder to leave and may only pass automatic guards.
            int id = group.Single(p=>p.Cell.Y==11 && p.Automatic is {Trench:true}).Id;
            Piece Squad()=>game.Observe(side).Own.Single(p=>p.Id==id);
            Check(!map.Board.Ladders.Contains(Squad().Cell),"Leitertest");
            game.Command(side,[id],new(map.Board.Width-8,11));
            for (int i=0;i<100;i++)
            {
                var cell = Squad().Cell;
                game.Advance();
                var own = game.Observe(side).Own;
                Check(TrafficChecks.SeparateStops(own,game.Tick),"Doppelbelegung am Ausstieg");
                if (map.Board.Trenches.Contains(cell) && !map.Board.Trenches.Contains(Squad().Cell))
                    Check(map.Board.Ladders.Contains(cell),"Graben ohne Leiter verlassen");
            }
            Check(Squad().Cell==new Cell(map.Board.Width-8,11) && Squad().Automatic==null,"Befehl im vollen Graben");
            var returning = game.Observe(side).Own.Single(p=>p.Cell.Y==22 && map.Board.Trenches.Contains(p.Cell));
            Piece Returning()=>game.Observe(side).Own.Single(p=>p.Id==returning.Id);
            var message = game.Order(side,[returning.Id],OrderKind.Retreat);
            Check(Returning().Withdrawing && map.Lines[(int)side].Front.Contains(Returning().Target ?? Returning().Cell),
                $"Rückzug im vollen Graben {message} {returning}");
            Step(game,210);
            Check(Returning().Automatic!=null && Returning().Assignment==null,"Rückzug abgeschlossen");
        }
    }

    private static void Access(Side side)
    {
        var game = Field(side);
        var school = Place(game,side,Kind.Barracks,new(3,5));
        int gap = -1;
        for (int y=0;y<game.Map.Board.Height;y++)
        {
            int id = Place(game,side,Kind.Wire,new(8,y));
            if (y==7) gap=id;
        }
        int soldier=Place(game,side,Kind.Infantry,new(3,6));
        game.Order(side,[soldier],OrderKind.Retreat);
        Step(game,70);
        Piece Guard()=>game.Observe(side).Own.Single(p=>p.Automatic!=null);
        Check(Guard().Cell==new Cell(6,7),"Hintere Linie bei gesperrtem Weg");
        Check(game.Dismantle(side,gap)==null,"Öffnung der Sperre");
        Step(game,70);
        Check(Guard().Cell==new Cell(10,7),"Vordere Linie nach Öffnung");
        int observer = Place(game,side.Other(),Kind.Balloon,new(14,7));
        Check(game.Observe(side.Other()).Contacts.Single(p=>p.Id==Guard().Id) is
            {Automatic:null,Target:null},"Fremde Reservierung sichtbar");
        game.Dismantle(side.Other(),observer);
        int guard = Guard().Id;
        game.Order(side,[guard],OrderKind.Advance,point:new(13,9));
        Step(game,100);
        Check(game.Observe(side).Own.Single(p=>p.Id==guard) is {Automatic:null,Target:null,
            Assignment:null,Cell.X:13,Cell.Y:9},"Kein Nachrücken nach beendetem Befehl");
    }

    private static void Damage(Side side)
    {
        var game = Field(side);
        var school = Place(game,side,Kind.Barracks,new(3,5));
        var post = Place(game,side,Kind.Field,new(5,7));
        int soldier=Place(game,side,Kind.Infantry,new(3,6));
        game.Order(side,[soldier],OrderKind.Retreat);
        game.Train(side,school,Kind.Pioneer);
        Step(game,80);
        Piece Guard()=>game.Observe(side).Own.Single(p=>p.Id>post && p.Kind==Kind.Infantry);
        Piece Pioneer()=>game.Observe(side).Own.Single(p=>p.Kind==Kind.Pioneer);
        Cell site = Guard().Cell;
        Check(site==new Cell(10,7) && game.Command(side,[post],site)==null,"Grabenbruch vorbereiten");
        Step(game,80);
        Check(game.Observe(side).Breaches.Contains(site) && Guard().Cell!=site &&
            Guard().Cell.X==10 && Guard().Automatic is {Trench:true},"Zerstörter Abschnitt");
        game.Command(side,[Pioneer().Id],new(13,9));
        Step(game,100);
        Check(Pioneer().Automatic==null && Pioneer().Cell==new Cell(13,9),"Pionierauftrag");
        game.Order(side,[Pioneer().Id],OrderKind.Retreat);
        Step(game,120);
        Check(Pioneer().Automatic is {AfterRetreat:true,Trench:true} && Pioneer().Target==null &&
            Pioneer().Cell.X==10 && !game.Observe(side).Breaches.Contains(Pioneer().Cell),
            "Pionier zieht sich trotz Kaserne in den intakten Frontgraben zurück");
    }

    private static void Capacity(Side side)
    {
        var game = Field(side);
        var a = Place(game,side,Kind.Barracks,new(3,5));
        var b = Place(game,side,Kind.Barracks,new(3,9));
        Piece[] Group()=>game.Observe(side).Own.Where(p=>p.Id>b).ToArray();
        void SendPair(int x) => game.Order(side,[Place(game,side,Kind.Infantry,new(x,5)),
            Place(game,side,Kind.Infantry,new(x,9))],OrderKind.Retreat);
        SendPair(4);
        Check(Group().Length==2 && Group().All(p=>p.Target?.X==10) &&
            Group().Select(p=>p.Target).Distinct().Count()==2,"Gleichzeitige Reservierung");
        SendPair(5);
        SendPair(6);
        Step(game,135);
        Check(Group().Count(p=>p.Cell.X==10)==3 && Group().Count(p=>p.Cell==new Cell(6,7))==1 &&
            Group().Count(p=>p.Automatic is {Trench:false,AfterRetreat:true} && p.Target==null)==2,"Volle Gräben");
        var freed = Group().First(p=>p.Cell.X==10);
        game.Command(side,[freed.Id],new(12,7));
        Step(game,100);
        Check(Group().Any(p=>p.Cell==freed.Cell && p.Id!=freed.Id) &&
            Group().Count(p=>p.Automatic is {Trench:true})==4 &&
            Group().Single(p=>p.Id==freed.Id) is {Automatic:null,Cell.X:12},"Lücke und manueller Befehl");
        Check(Group().All(p=>p.Cell.X!=20),"Fremden Graben besetzt");
        Check(game.Train(side,a,Kind.Pioneer)==null,"Freier Pionier");
        Step(game,80);
        game.Dismantle(side,a);
        Step(game,80);
        Check(Group().Single(p=>p.Kind==Kind.Pioneer).Automatic?.BarracksId==b,"Ersatzkaserne");
    }

    private static void Control(Side side)
    {
        var game = Field(side);
        var anchor = new Cell(6,10);
        Place(game,side,Kind.Sandbags,anchor);
        Place(game,side,Kind.Barracks,new(3,5));
        int id=Place(game,side,Kind.Sniper,new(3,6));
        Piece Squad()=>game.Observe(side).Own.Single(p=>p.Id==id);
        var original = Squad();
        game.Paused=true;
        game.Order(side,[id],OrderKind.Stop);
        Step(game,12);
        game.Paused=false;
        Check(Squad()==original && game.Command(side,[id],new(-1,5))!=null && Squad()==original,"Abgelehnter Befehl");
        game.Order(side,[id],OrderKind.Stop);
        Step(game,50);
        Check(Squad() is {Automatic:null,Target:null} && Squad().Cell==original.Cell,"Halt bleibt aktiv");
        game.Order(side,[id],OrderKind.Retreat);
        var destination = Squad().Target;
        Check(destination==new Cell(10,7) && Squad().Automatic==null && Squad().Assignment?.Kind==OrderKind.Retreat,
            "Direkt zur vorderen Linie trotz näherer Sandsäcke");
        for (int i=0;i<80 && Squad().Automatic==null;i++) game.Advance();
        Check(Squad().Cell==destination && Squad().Automatic is {Trench:true},"Verteilung nach Rückzug");
        Step(game,100);
        Check(Squad().Cell==new Cell(10,7),"Rückkehr");
        game.Order(side,[id],OrderKind.Hold);
        Check(Squad().Automatic==null && Squad().Assignment?.Kind==OrderKind.Hold,"Halten");
        game.Order(side,[id],OrderKind.Retreat);
        game.Command(side,[id],new(7,5),occupy:true);
        Step(game,80);
        Check(Squad() is {Garrisoned:true,Automatic:null},"Abgebrochener Rückzug");
        game.Order(side,[id],OrderKind.Retreat);
        Step(game,100);
        Check(Squad().Automatic is {Trench:true} && !Squad().Garrisoned,"Rückzug aus dem Haus");
        var station=Squad().Cell;
        foreach (var posture in new[]{Posture.Prone,Posture.Kneel,Posture.Auto})
        {
            game.SetPosture(side,[id],posture);
            Step(game,12);
            Check(Squad().Automatic is { AfterRetreat:true } && Squad().Cell==station &&
                Squad().Preference==posture,"Haltungswechsel löst Rückzugsposten");
        }
    }
}
