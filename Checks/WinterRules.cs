using Redoubt;

internal static class WinterRules
{
    private static void Check(bool valid,string name)
    {
        if (!valid) throw new Exception($"Uschok · {name}");
    }

    private static Scenario Map => Uschok.Map;
    private static Battle Solo(Side side,Cell from,Kind kind=Kind.Infantry) =>
        new(Map,1915,BattleRules.Regular with { Score=false },[new(side,from,kind)]);

    public static void Run()
    {
        Check(Map.Ensign(Side.Blue)==Flag.AustriaHungary && Map.Ensign(Side.Gold)==Flag.Russia,"Hoheitszeichen");
        foreach(var side in Enum.GetValues<Side>())
        {
            foreach(var mission in CampaignMission.Winter)
            {
                var game=mission.Create(side,1915);
                var own=game.Observe(side).Own;
                var hq=own.Single(p=>p.Kind==Kind.HQ);
                Check(own.All(p=>mission.Allows(side,p.Kind)),"Freigabe");
                foreach(var kind in Roster.Menu)
                    Check(game.Build(side,kind,new(4,23))!=null && game.Train(side,hq.Id,kind)!=null,"fester Bestand");
                Check(game.PlanOfficer(side,hq.Id,new PlatoonPlan([Kind.Flame]))!=null &&
                    game.SetBayonet(side,[own.Last().Id],true)!=null,"Somme-Vorlage oder Bajonett");
                var occupied=own.OccupiedCells();
                foreach(var zone in Map.Zones.Append(Uschok.Ungtal).Append(Uschok.Sianki))
                    Check(Map.Board.Route(hq.Cell,zone.Cell)!=null &&
                        Map.Board.Route(hq.Cell,zone.Cell,occupied,reach:1)!=null,"Zugang mit Belegung");
            }
            Walk(side,new(12,25),new(42,16));
            Walk(side,new(42,16),new(12,25));
            Walk(side,new(26,7),new(35,12));
            Weather(side);
            Recovery(side);
        }
        foreach(var level in Enum.GetValues<Autonomy>())
        {
            var match=CampaignMission.Winter[0].Create(Side.Blue,1915);
            var unit=match.Observe(Side.Blue).Own.First(p=>p.Kind==Kind.Infantry);
            match.SetAutonomy(Side.Blue,level);
            match.Command(Side.Blue,[unit.Id],new(23,26));
            for(int i=0;i<Battle.TicksPerSecond*2;i++) match.Advance();
            Check(match.Observe(Side.Blue).Own.Single(p=>p.Id==unit.Id).Target==new Cell(23,26),"Vorrang bei "+level);
        }
        var a=new Cell(22,24);
        var b=new Cell(44,16);
        var route=Map.Board.Route(a,b)!;
        Check(route.Length>22 &&
            Map.Board.Route(a,b,new HashSet<Cell>{route[1]}) is {Length:>0} detour &&
            !detour.Contains(route[1]),"Kehre und Sperre");
        Check(Map.Board.Cells().Any(c=>Map.Board.Open(c) && Board.Cardinal(c).Any(d=>Map.Board.Open(d) &&
            Map.TravelTicks(c,d)>Map.TravelTicks(d,c) && Map.Terrain(d)==Map.Terrain(c))),"Anstieg");
        var pairs=Map.Board.Cells().Where(c=>c.X<65 && Map.Board.Open(c))
            .Select(c=>(Cell:c,Far:new Cell(c.X+6,c.Y))).Where(pair=>Map.Board.Open(pair.Far));
        var ridge=pairs.First(pair=>!WinterWeather.OpenSlope(pair.Cell,pair.Far));
        Check(!WinterWeather.OpenSlope(ridge.Far,ridge.Cell),"beidseits verdeckender Rücken");
        var lookout=pairs.First(pair=>Uschok.Rise(pair.Cell,pair.Far)<=-32 &&
            WinterWeather.OpenSlope(pair.Cell,pair.Far));
        var sky=new WinterWeather(1915,Chapter.PassAttack);
        Check(sky.Sees(lookout.Cell,lookout.Far,5,0) && !sky.Sees(lookout.Far,lookout.Cell,5,0) &&
            !Kind.Infantry.Info().Reaches(lookout.Cell,lookout.Far),"Sichtgewinn ohne Schussbonus");
        Check(!Battle.SmokeClear(new Dictionary<Cell,float>{{lookout.Cell,1}},lookout.Cell,lookout.Far),"Rauch");
        Check(Map.Board.Open(new(9,6)) && Map.Board.Open(new(10,7)) &&
            !Map.Board.Adjacent(new(9,6),new(10,7)) && !Map.Board.Open(new(10,6)),
            "keine Diagonale durch Steilhang");
        foreach(var mission in CampaignMission.Winter) Replan(mission);
        Gun();
        Console.WriteLine("USCHOK OK · Sicht, Wetter, Rast, Gefechtsstand, Bergwege und Transport");
    }

    private static void Walk(Side side,Cell from,Cell to)
    {
        var battle=Solo(side,from);
        var before=battle.Observe(side);
        var preview=Battle.PreviewWalk(before,before.Own[0],to)!;
        Check(preview.Path.SequenceEqual(Map.Board.Route(from,to)!) && before.Tracks.Count==0,"Vorschau");
        Check(battle.Command(side,[0],to)==null,"Marschauftrag");
        int walked=0;
        var last=from;
        bool footprints=false;
        while(!battle.Finished && battle.Tick<preview.Ticks+5 && last!=to)
        {
            battle.Advance();
            var view=battle.Observe(side);
            var piece=view.Own.Single();
            if (piece.Cell!=last)
            {
                Check(walked<preview.Path.Length && preview.Path[walked++]==piece.Cell,"reale Schritte");
                last=piece.Cell;
            }
            footprints|=view.Tracks.Count>0;
            Check(view.Tracks.All(t=>view.Visible(t.Cell) && view.Visible(t.From) && Map.Terrain(t.Cell)!='p') &&
                battle.Observe(side.Other()).Tracks.Count==0 && piece.Fatigue is >=0 and <=100,"Spurenschutz");
        }
        Check(last==to && preview.Ticks==battle.Tick && walked==preview.Path.Length,"Ankunft");
        Check(footprints || preview.Path.All(c=>Map.Terrain(c)=='p'),"Abdrücke");
        for(int i=0;i<130;i++) battle.Advance();
        Check(battle.Observe(side).Tracks.Count==0,"Überdeckung");
    }

    private static void Weather(Side side)
    {
        var battle=Solo(side,new(55,16));
        battle.Add(side.Other(),Kind.Infantry,new(59,16),0);
        BattleView View()=>battle.Observe(side);
        var clear=View();
        Check(clear.Contacts.Length==1 && clear.Visible(new(59,16)),"freie Sicht");
        while(!battle.Finished && battle.Tick<160 && !View().Whiteout) battle.Advance();
        var storm=View();
        Check(storm.Whiteout && storm.Contacts.Length==0 && !storm.SameObservers(clear),"Sichtverlust");
        int tick=battle.Tick;
        battle.Paused=true;
        battle.Advance();
        Check(tick==battle.Tick && View().Whiteout,"angehaltenes Wetter");
        battle.Paused=false;
        while(!battle.Finished && battle.Tick<220 && View().Whiteout) battle.Advance();
        var after=View();
        Check(!after.Whiteout && after.Contacts.Length==1,"Wiederentdeckung");
        foreach(var view in new[]{clear,storm,after})
        {
            var mask=new bool[Map.Board.Width*Map.Board.Height];
            view.FillVisibility(mask);
            Check(Map.Board.Cells().All(c=>mask[c.Y*Map.Board.Width+c.X]==view.Visible(c)),"Sichtmaske");
        }
    }

    private static void Recovery(Side side)
    {
        var battle=Solo(side,new(11,21));
        Cell hut=new(20,22);
        Check(battle.Command(side,[0],hut,true)==null,"Unterkunft");
        Piece Unit()=>battle.Observe(side).Own[0];
        while(!battle.Finished && battle.Tick<160 && !Unit().Garrisoned) battle.Advance();
        Check(Unit().Garrisoned && Unit().Fatigue>0,"Schutzplatz");
        while(!battle.Finished && battle.Tick<Unit().MoveAt) battle.Advance();
        int fatigue=Unit().Fatigue;
        for(int i=0;i<4;i++) battle.Advance();
        Check(Unit().Fatigue==Math.Max(0,fatigue-12),"warme Rast");
    }

    private static void Replan(CampaignMission mission)
    {
        const Side side=Side.Gold;
        var battle=Solo(side,new(51,16));
        battle.BeginCampaign(mission,side);
        BattleView View()=>battle.Observe(side);
        var objective=Map.Zones[mission.Id==Chapter.Withdrawal ? 0 : 1];
        Cell? Plan(BattleView snapshot)
        {
            battle.WinterPlan(snapshot,Difficulty.Schwer,false);
            return View().Own.Single(p=>p.Id==snapshot.Own[0].Id).Target;
        }
        // Feed successive observations to the real planner. The test removes
        // a contact and later the lead squad from the observed set.
        var first=Plan(View());
        Check(first.HasValue && objective.Contains(first.Value),mission.Name+" · Ausgangsplan");
        var enemy=Solo(Side.Blue,new(55,16)).Observe(Side.Blue).Own[0] with { Id=100 };
        var intercept=Plan(View() with { Contacts=[enemy] });
        Check(intercept.HasValue && (mission.Id==Chapter.Withdrawal
            ? objective.Contains(intercept.Value) : intercept.Value.Within(enemy.Cell,1)),
            mission.Name+" · Kontakt oder Vorrang der Kehre");
        Check(Plan(View())==first,mission.Name+" · nach Kontaktverlust zurück zum Auftrag");
        battle.Add(side,Kind.Infantry,first!.Value,0);
        var alternate=Plan(View());
        Check(alternate.HasValue && alternate!=first && objective.Contains(alternate.Value),
            mission.Name+" · besetzter Zugang");
        battle.Add(side,Kind.Infantry,new(52,16),0);
        var survivors=View().Own.Skip(1).Reverse().ToArray();
        Check(Plan(View() with { Own=survivors }) is Cell next && objective.Contains(next) && next!=first,
            mission.Name+" · Neuverteilung nach Ausfall");
    }

    private static void Gun()
    {
        const Side side=Side.Blue;
        var battle=Solo(side,new(14,25),Kind.Light);
        BattleView View()=>battle.Observe(side);
        Piece Gun()=>View().Own.Single(p=>p.Kind.Artillery());
        Cell target=new(30,24);
        Check(Battle.GunDestinationError(View(),new HashSet<int>{0},new(16,26))!=null,"Tiefschnee");
        var plan=Battle.PreviewWalk(View(),Gun(),target)!;
        Check(plan.Path.All(c=>Map.Terrain(c) is 'p' or '='),"Transportweg");
        battle.Relocate(side,[0],target);
        Check(Gun().Packed && !Battle.CanBombard(Gun(),Map,new(20,20)),"Abbau");
        for(int i=0;i<plan.Ticks;i++) battle.Advance();
        Check(!Gun().Packed && Gun().Cell==target && !Gun().InTransit(battle.Tick),"Aufbauzeit");
        Check(!(View() with { Ammunition=0 }).HasAmmunition(Gun()),"Munitionsmangel");
        battle.Relocate(side,[0],new(22,24));
        battle.Command(side,[0],null);
        for(int i=0;i<=Battle.RollTicks;i++) battle.Advance();
        Check(!Gun().Packed && Gun().Cell==target && Gun().Assignment==null,"Abbruch");

        // A scout can spot a target beyond the gun's own sight and the Somme light gun's range.
        var aim=new Cell(20,24);
        battle.Add(side.Other(),Kind.Infantry,aim,0);
        Check(!battle.HasArtilleryTarget(View(),[Gun()]),"Kein verdecktes Angriffsziel");
        battle.Add(side,Kind.Infantry,new(21,24),0);
        Check(battle.HasArtilleryTarget(View(),[Gun()]),"Aufgeklärtes Angriffsziel");
        battle.Order(side,[Gun().Id],OrderKind.Attack);
        battle.Advance();
        Check(Gun().LastAim==aim,"Gebirgskanone feuert auf Sichtmeldung");
    }
}
