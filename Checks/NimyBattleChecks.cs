using Redoubt;

internal static class NimyBattleChecks
{
    private const int Second=Battle.TicksPerSecond;
    private static void Check(bool ok,string detail)
    {
        if (!ok) throw new InvalidOperationException("Brückenherrschaft · "+detail);
    }

    public static void Run()
    {
        foreach (var side in Enum.GetValues<Side>())
        {
            Points(side);
            PracticeOrders(side);
            March(side);
            Restart(side);
        }
        Decisions();
        foreach (var level in Enum.GetValues<Difficulty>())
            Check(Play(1914,level,level)==Play(1914,level,level),"Reproduzierbare Partie "+level);
        Console.WriteLine("NIMY OK · Brückenherrschaft, Punkte, vier Übungsaufstellungen und Seitenwechsel");
    }

    private static Battle Fixture(params Deployment[] units) =>
        new(Nimy.Map,1914,BattleRules.Regular with { Computer=false },Nimy.Map.Starts.Concat(units));

    private static void Advance(Battle game,int ticks)
    {
        for (int i=0;i<ticks && !game.Finished;i++) game.Advance();
    }

    private static void Points(Side side)
    {
        var enemy=side.Other();
        var game=Fixture(new(side,new(12,25),Kind.Infantry),new(side,new(37,25),Kind.Infantry),
            new(side,new(60,25),Kind.Infantry),new(side,new(60,34),Kind.Infantry),
            new(side,Nimy.Bank(2,side),Kind.Pioneer),new(enemy,new(15,8),Kind.Pioneer));
        Advance(game,6*Second-1);
        Check(game.Observe(side).Score==0,"Keine Punkte vor Übernahme");
        game.Advance();
        var view=game.Observe(side);
        Check(view.Control.All(c=>c==side) && view.BridgeBattle && view.Points.SequenceEqual([1,1,0,0]) &&
            view.BridgeRate(side)==2 && view.BridgeRate(enemy)==0 && !view.BridgeScores(3),
            "Nur die offenen Übergänge A und B zählen");
        int id=view.Own.Single(p=>p.Kind==Kind.Pioneer).Id;
        Check(game.WorkBridge(side,id,2,BridgeAction.Open),"Öffnen");
        Advance(game,BridgeWork.Duration(BridgeAction.Open));
        view=game.Observe(side);
        Check(view.Points.SequenceEqual([5,5,1,0]) && view.BridgeRate(side)==3 &&
            game.Observe(enemy).RivalPoints.SequenceEqual(view.Points),"C zählt ab der Öffnung für beide Ansichten");
        Check(game.WorkBridge(side,id,2,BridgeAction.Prepare),"Ladung");
        Advance(game,BridgeWork.Duration(BridgeAction.Prepare));
        Check(game.WorkBridge(side,id,2,BridgeAction.Detonate),"Zünden");
        Advance(game,BridgeWork.Duration(BridgeAction.Detonate));
        view=game.Observe(side);
        Check(view.Control[2]==side && view.Bridges[2].Destroyed && view.Points[2]==8 && !view.BridgeScores(2),
            "Sprengung stoppt Punkte vor der Abrechnung");
        int a=view.Points[0];
        game.Add(enemy,Kind.Infantry,new(13,25),0);
        Advance(game,Second);
        view=game.Observe(side);
        Check(view.Captures[0].Contested && view.Control[0]==side && view.Points[0]==a && view.BridgeRate(side)==1,
            "Umkämpfter Übergang bleibt im Besitz und zählt nicht");
    }

    private static void Decisions()
    {
        var british=new Deployment(Side.Blue,new(12,25),Kind.Pioneer);
        var german=new Deployment(Side.Gold,new(37,25),Kind.Infantry);
        var game=Fixture(british,german);
        Advance(game,(Battle.VictoryScore+5)*Second-1);
        Check(!game.Finished && game.Observe(Side.Blue).Score==Battle.VictoryScore-1,"Beide knapp vor dem Ziel");
        game.Advance();
        Check(game.Observe(Side.Gold) is { Outcome:"Unentschieden", BridgeElimination:false,
            Score:Battle.VictoryScore,RivalScore:Battle.VictoryScore },"Gleichzeitige Wertung");
        game=Fixture(british,german with { Cell=new(60,34) });
        Advance(game,(Battle.VictoryScore+5)*Second);
        Check(game.Observe(Side.Blue) is { Outcome:"Sieg",BridgeElimination:false,Score:Battle.VictoryScore } &&
            game.Observe(Side.Gold).Outcome=="Niederlage","Punktsieg");
        var nest=new Deployment(Side.Blue,new(34,26),Kind.Nest);
        game=Fixture(nest,german);
        game.Advance();
        Check(game.Observe(Side.Gold) is { Outcome:"Sieg",BridgeElimination:true,Score:0 },
            "Ein MG allein verhindert keine Niederlage");
        game=Fixture();
        game.Advance();
        Check(game.Observe(Side.Blue) is { Outcome:"Unentschieden",BridgeElimination:true },"Beide ohne Bodentrupps");
    }

    internal static void StartingPlatoons(BattleView view)
    {
        Check(view.Platoons.Select(g=>g.Number).SequenceEqual([1,2,3]) &&
            view.Platoons.All(g=>g.Tactic==MarchTactic.Flexible && g.Order==null &&
                g.Leader!=null && view.Members(g.Number).Any()),"Drei einsatzbereite Züge · "+view.Side);
        foreach (var unit in view.Own)
        {
            int? number=unit.Kind!=Kind.Infantry ? null : unit.Cell.X<25 ? 1 : unit.Cell.X<49 ? 2 : 3;
            Check(unit.PlatoonNumber==number,"Aufstellung von A bis C · "+unit.Cell);
        }
    }

    private static void PracticeOrders(Side side)
    {
        for (int i=0;i<=CampaignMission.NimyChapters.Count;i++)
        {
            var session=new Session(()=>Practice.Create(Nimy.Map,1914,i),side,Difficulty.Schwer);
            var start=session.View;
            StartingPlatoons(start);
            foreach (var tactic in Enum.GetValues<MarchTactic>())
                Check(session.Submit(new(PlayerAction.Tactic,2,(int)tactic))==null &&
                    session.View.Platoons[1].Tactic==tactic &&
                    session.View.Platoons[0].Tactic==MarchTactic.Flexible,"Zugtaktik · "+tactic);
            Check(session.Submit(new(PlayerAction.Tactic,4,(int)MarchTactic.Closed))!=null,"Nicht aufgestellter Zug");
            Check(start.Column==null && start.BridgeRate(side)==0,"Keine Abzugs- oder Siegbedingung");
            var crew=start.Own.First(p=>p.Kind==Kind.Pioneer);
            Check(session.Submit(new(PlayerAction.Bridge,(int)BridgeAction.Prepare,1,[crew.Id]))==null,
                "Pionier im Übungsmodus");
            session.Select([crew.Id],false);
            Check(session.SwitchSide() && session.Player==side.Other() && session.Selection.Count==0 &&
                session.View.Bridges[1].Work==null,"Seitenwechsel verbirgt gegnerische Arbeit");
            StartingPlatoons(session.View);
            Check(session.Match.Observe(side).Platoons[1].Tactic==MarchTactic.Bounding,"F3 behält die Zugtaktik");
            Advance(session.Match,220*Second);
            Check(!session.Ended && session.View.Score==0 && session.View.RivalScore==0 &&
                session.View.Bridges[1].Charge==side,"Keine Wertung oder Frist, Ladung bleibt erhalten");
            session.Restart();
            StartingPlatoons(session.View);
            Check(session.Player==side && session.View.Mist==start.Mist &&
                session.View.Bridges.SequenceEqual(start.Bridges),"Neustart der gewählten Aufstellung");
        }
    }

    private static void March(Side side)
    {
        var session=new Session(()=>Practice.Create(Nimy.Map,1914,3),side,Difficulty.Normal);
        var start=session.View;
        int[] third=[..start.Members(3).Select(p=>p.Id)];
        int pioneer=start.Own.First(p=>p.Kind==Kind.Pioneer).Id;
        Check(session.Submit(new(PlayerAction.Enlist,Units:[third[0],start.Members(1).First().Id,pioneer]))!=null &&
            session.View.Own.Single(p=>p.Id==pioneer).PlatoonNumber==null,"Keine Zuordnung zu zwei Zügen");
        Check(session.Submit(new(PlayerAction.Autonomy,1+(int)Autonomy.Independent))==null &&
            session.Submit(new(PlayerAction.Tactic,3,(int)MarchTactic.Bounding))==null,"Eigenständig und überschlagend");
        session.Order(third,OrderKind.Capture,1);
        for (int i=0;i<15*Second && session.View.Platoons[2].Bound==null;i++) session.Step();
        var group=session.View.Platoons[2];
        Check(group is { Order.Task:Mission.Capture,Order.Zone:1,Bound.Moving.Length:>0,Bound.Covering.Length:>0 },
            "Dritter Zug rückt mit Sicherung zur Bahnbrücke vor · "+side);
        Check(session.Submit(new(PlayerAction.Tactic,3,(int)MarchTactic.Closed))==null &&
            session.View.Platoons[2] is { Bound:null,Tactic:MarchTactic.Closed } next && next.Order==group.Order,
            "Taktikwechsel im Marsch behält das Ziel");
    }

    private static void Restart(Side side)
    {
        var session=new Session(Nimy.Map,1914,side,Difficulty.Normal,default);
        var start=session.View;
        StartingPlatoons(start);
        Check(session.CanRepeatBattle && session.Match.Campaign==null && session.Match.Rules==BattleRules.Regular &&
            start.BridgeBattle && !session.SwitchSide() && start.Control.All(c=>c==null),"Reguläres freies Gefecht");
        var enemyHq=Nimy.Map.Base(side.Other());
        int[] group=[..start.Own.Where(p=>p.Kind.Captures()).Select(p=>p.Id)];
        Check(session.Match.Command(side,group,enemyHq)==Battle.ProtectedHeadquarters &&
            !Battle.ProtectedHeadquarters.Contains("Grabenherrschaft") &&
            session.Match.Observe(side).Own.All(p=>p.Target==null),"Geschützter Gefechtsstand am Kanal");
        for (int i=0;i<10*Second;i++) session.Step();
        session.Restart(1915);
        StartingPlatoons(session.View);
        Check(session.Match.Seed==1915 && session.View is { BridgeBattle:true,Score:0,RivalScore:0,Tick:0 } &&
            session.View.Bridges.SequenceEqual(start.Bridges),"Neue Lage");
    }

    private static (string Result,int Tick,int Blue,int Gold,bool Eliminated) Play(int seed,Difficulty blue,Difficulty gold)
    {
        var match=Battle.CreateNimyBattle(seed);
        bool opened=false;
        // The game has no deadline. Bound the test to catch stalled planners.
        for (int i=0;i<450*Second && !match.Finished;i++)
        {
            BattlePlanner.Play(match,Side.Blue,blue);
            BattlePlanner.Play(match,Side.Gold,gold);
            match.Advance();
            if (!opened && match.Bridges[2].Open) opened=true;
        }
        var v=match.Observe(Side.Blue);
        Check(match.Finished && opened && v.Score+v.RivalScore>0,$"KI-Entscheidung {blue}/{gold}, Startwert {seed}");
        return (v.Outcome,v.Tick,v.Score,v.RivalScore,v.BridgeElimination);
    }

    internal static void Compare(int count)
    {
        if (count<=0) throw new ArgumentOutOfRangeException(nameof(count));
        foreach (var blue in Enum.GetValues<Difficulty>())
        foreach (var gold in Enum.GetValues<Difficulty>())
        {
            var results=Enumerable.Range(1914,count).AsParallel().WithDegreeOfParallelism(4)
                .Select(seed=>Play(seed,blue,gold)).ToArray();
            int british=results.Count(r=>r.Result=="Sieg"), german=results.Count(r=>r.Result=="Niederlage");
            Console.WriteLine($"Brückenherrschaft · {blue}/{gold} · GB {british}/{count} · DE {german}/{count} · " +
                $"Ausgeschaltet {results.Count(r=>r.Eliminated)} · Ø {results.Average(r=>r.Tick)/Second:F1} s · " +
                $"Max. {results.Max(r=>r.Tick)/(double)Second:0.##} s");
        }
    }
}
