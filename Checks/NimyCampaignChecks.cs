using Redoubt;

internal static class NimyCampaignChecks
{
    private static void Check(bool success,string detail)
    {
        if (!success) throw new Exception("Nimy · "+detail);
    }

    private const int Second=Battle.TicksPerSecond;
    private static CampaignMission Contact => CampaignMission.NimyChapters[0];
    private static CampaignMission Crossing => CampaignMission.NimyChapters[1];
    private static CampaignMission Retreat => CampaignMission.NimyChapters[2];

    public static void Run()
    {
        Check(CampaignMission.NimyChapters.Select(m=>m.Id).SequenceEqual(
            [Chapter.FirstContact,Chapter.Bridgehead,Chapter.MonsRetreat]),"Reihenfolge der Missionen");
        foreach (var m in CampaignMission.NimyChapters)
        foreach (var side in Enum.GetValues<Side>())
        {
            var session=new Session(()=>m.Create(side,1914),side,Difficulty.Normal);
            var battle=session.Match;
            NimyBattleChecks.StartingPlatoons(session.View);
            var run=battle.Campaign!;
            var blue=battle.Observe(Side.Blue);
            var gold=battle.Observe(Side.Gold);
            var units=blue.Own.Concat(gold.Own).ToArray();
            Check(m.IsNimy && m.Map==Nimy.Map && m.Chapters[m.Index]==m && m.Last==(m==Retreat) &&
                !m.OptionalOpponent && !session.SwitchSide() && battle.Rules is { Score:false,Computer:true } &&
                run.Player==side && run.Stars==0 && run.DecisionTick==null,"Szenarioregeln · "+m.Name);
            Check(units.Select(p=>p.Cell).Distinct().Count()==units.Length &&
                units.All(p=>m.Allows(p.Side,p.Kind) && (p.Kind==Kind.HQ || blue.Board.Open(p.Cell))) &&
                blue.Own.Count(p=>p.Kind==Kind.Nest)==(m==Contact ? 0 : 2) &&
                blue.Own.Any(p=>p.Kind==Kind.Pioneer) && gold.Own.Any(p=>p.Kind==Kind.Pioneer),"Aufstellung · "+m.Name);
            Check(blue.Mist==1-.5f*m.Index && gold.Mist==blue.Mist && blue.Bridges.Count==3 &&
                blue.Bridges[2].Open==(m==Retreat) && blue.Control.Length==4 &&
                blue.Control.All(owner=>owner==(m==Contact ? null : Side.Blue)),"Ausgangslage · "+m.Name);
            Check(run.ConvoyIds.Count==(m==Retreat ? 4 : 0) && run.ConvoyIds.All(id=>
                blue.Column![id]==ColumnGoal.Mons && run.Waypoint(id)==Retreat.Exit) &&
                gold.Column?.Values.All(goal=>goal==ColumnGoal.Unknown)!=false,"Rückzugsmarken");
            session.Step();
            Check(battle.Tick==1,"erster Schritt");
            session.Restart();
            Check(session.Match.Campaign is { Stars:0,Held:0,Arrivals:0,Lost:0 } restarted &&
                restarted!=run && restarted.Player==side && restarted.Mission==m &&
                restarted.ConvoyIds.SetEquals(run.ConvoyIds) && session.View.Bridges[2].Open==(m==Retreat),
                "Neustart · "+m.Name);
        }
        Majority();
        Supply();
        CrossingsByOrder();
        Evacuation();
        MixedPlatoon();
        Opponents();
        Console.WriteLine("NIMY OK · Drei Missionen, beide Seiten, Nachschub, Rückzug, Zugführung und Sterne");
    }

    private static void Majority()
    {
        var bridges=Contact.Create(Side.Blue,1914).Bridges;
        foreach (var side in Enum.GetValues<Side>())
        {
            var run=new CampaignRun(Contact,side);
            Side?[] control=[side.Other(),side,side,side.Other()];
            var captures=new CaptureState[4];
            int tick=0;
            bool Step() => run.EvaluateNimy(++tick,control,captures,bridges,[]);
            for (int i=1;i<12*Second;i++) Check(!Step(),"Mehrheit zu früh");
            captures[1]=new(null,0,true);
            Check(!Step() && run.Held==0,"Umkämpfter Kopf unterbricht Mehrheit");
            captures[1]=default;
            for (int i=1;i<12*Second;i++) Check(!Step(),"Mehrheit nach Unterbrechung");
            Check(Step() && run.Stars==3 && run.Winner==side && run.DecisionTick==tick,"Mehrheit 12 s");
            Check(Step() && run.DecisionTick==tick-1 && run.Stars==3,"Entscheidung bleibt gültig");
        }
        var tied=new CampaignRun(Contact,Side.Gold);
        Check(tied.EvaluateNimy(Contact.Limit*Second,[null,Side.Blue,Side.Gold,Side.Gold],new CaptureState[4],bridges,[])
            && tied.Winner==Side.Blue && tied.Stars==0,"Gleichstand ohne D");
    }

    private static void Supply()
    {
        var game=Crossing.Create(Side.Gold,1914);
        var bridges=game.Bridges.ToArray();
        var units=game.Observe(Side.Gold).Own;
        var run=new CampaignRun(Crossing,Side.Gold);
        Side?[] control=[Side.Blue,Side.Blue,Side.Gold,Side.Gold];
        var captures=new CaptureState[4];
        int tick=0;
        bool Step() => run.EvaluateNimy(++tick,control,captures,bridges,units);
        Check(!Step() && run.Held==0 && run.OpenLinks==0,"D ohne offene Brücke");
        control[1]=Side.Gold;
        Check(!Step() && run.Held==1 && run.OpenLinks==1,"Nachschub über B");
        captures[1]=new(Side.Blue,1,false);
        Check(!Step() && run.Held==0 && run.OpenLinks==0,"Rückeroberung unterbricht Nachschub");
        captures[1]=default;
        Check(!Step() && run.Held==1,"Nachschub wiederhergestellt");
        bridges[1]=new(false,true);
        Check(!Step() && run.Held==0,"Sprengung trennt D");
        bridges[2]=new(true);
        Check(!Step() && run.Held==1,"Drehbrücke geöffnet");
        captures[3]=new(null,0,true);
        Check(!Step() && run.Held==0 && run.OpenLinks==1,"Umkämpfte Kreuzung unterbricht Haltezeit");
        captures[3]=default;
        for (int i=1;i<20*Second;i++)
        {
            if (i==10*Second)
            {
                control[0]=Side.Gold;
                bridges[2]=new(false);
            }
            Check(!Step() && run.Held==i,"Lückenloser Wechsel von C zu A");
        }
        bridges[2]=new(true);
        Check(Step() && run.Stars==3 && run.Winner==Side.Gold && run.OpenLinks==2,"D mit Nachschub 20 s");
        var defence=new CampaignRun(Crossing,Side.Blue);
        Check(!defence.EvaluateNimy(1,control,captures,bridges,units),"D noch nicht gehalten");
        Array.Fill(control,Side.Blue);
        Check(defence.EvaluateNimy(Crossing.Limit*Second,control,captures,bridges,units) &&
            defence.Winner==Side.Blue && defence.Stars==2,"Stern für nie verlorenes D entfällt");
        var stopped=new CampaignRun(Crossing,Side.Blue);
        Check(stopped.EvaluateNimy(1,control,captures,bridges,[]) && stopped.Stars==3,"Angreifer ausgefallen");
    }

    // Split the force at the three crossings. The mobile reserve can push
    // south only after its engineer has turned C into the road alignment.
    private static void CrossingsByOrder()
    {
        var battle=Crossing.Create(Side.Gold,1914);
        var troops=battle.Observe(Side.Gold).Own.Where(p=>p.Kind.Captures()).ToArray();
        int[] Group(int i) => troops.Where(p=>p.Cell.Within(Nimy.Bank(i,Side.Gold),5)).Select(p=>p.Id).ToArray();
        int[] east=Group(2);
        battle.Order(Side.Gold,Group(0),OrderKind.Capture,0);
        battle.Order(Side.Gold,Group(1),OrderKind.Capture,1);
        int pioneer=troops.Single(p=>east.Contains(p.Id) && p.Kind==Kind.Pioneer).Id;
        Check(battle.WorkBridge(Side.Gold,pioneer,2,BridgeAction.Open),"Drehbrücke für den Vormarsch öffnen");
        int objective=-1;
        for (int i=0;!battle.Finished && i<Crossing.Limit*Second;i++)
        {
            var view=battle.Observe(Side.Gold);
            if (objective<0 && view.Bridges[2].Open)
                battle.Order(Side.Gold,east,OrderKind.Capture,objective=2);
            if (objective==2 && view.Control[2]==Side.Gold)
                battle.Order(Side.Gold,view.Members(3).Select(p=>p.Id),OrderKind.Capture,objective=3);
            BattlePlanner.Play(battle,Side.Blue,Difficulty.Leicht);
            battle.Advance();
        }
        Check(objective==3 && battle.Campaign is { Winner:Side.Gold, Stars:3, OpenLinks:>=2 },
            "Drei Sterne mit zwei Nachschubwegen über reguläre Befehle");
    }

    private static void Evacuation()
    {
        foreach (bool grouped in new[]{false,true})
        {
            var game=Retreat.Create(Side.Blue,1914);
            var run=game.Campaign!;
            if (grouped)
            {
                foreach (var group in game.Observe(Side.Blue).Platoons)
                    Check(game.Disband(Side.Blue,group.Number)==null,"Startzüge auflösen");
                Check(game.Enlist(Side.Blue,run.ConvoyIds)==null,"Rückzügler zu einem Zug vereinen");
            }
            game.Order(Side.Blue,run.ConvoyIds,OrderKind.Retreat);
            var column=game.Observe(Side.Blue).Own.Where(p=>run.ConvoyIds.Contains(p.Id));
            Check(column.All(p=>p.Target is Cell goal && Retreat.Exit!.Contains(goal)),"T führt alle vier R nach Mons");
            for (int i=0;!game.Finished && i<Retreat.Limit*Second;i++) game.Advance();
            Check(run.Winner==Side.Blue && run.Arrivals>=3 && run.Lost==0 &&
                !game.Observe(Side.Blue).Own.Any(p=>run.Evacuated.Contains(p.Id)),"Rückzug über die Straße nach Mons");
        }
        var battle=Retreat.Create(Side.Gold,1914);
        var units=battle.Observe(Side.Blue).Own;
        var ids=battle.Campaign!.ConvoyIds.Order().ToArray();
        CampaignRun Prepare()
        {
            var run=new CampaignRun(Retreat,Side.Gold);
            run.Register(units);
            return run;
        }
        var cut=Prepare();
        var saved=units.Select(p=>ids.Take(3).Contains(p.Id) ? p with { Cell=Nimy.Exit } : p).ToArray();
        Check(cut.EvaluateNimy(1,[null,null,null,Side.Gold],new CaptureState[4],battle.Bridges,saved) &&
            cut.Arrivals==3 && cut.Winner==Side.Gold && cut.Stars==2,"D vor gleichzeitiger dritter Ankunft");
        var lost=Prepare();
        var remnants=units.Where(p=>!ids.Take(2).Contains(p.Id)).Select(p=>p with { Cell=Nimy.Exit });
        Check(lost.EvaluateNimy(1,[null,null,null,Side.Blue],new CaptureState[4],battle.Bridges,remnants) &&
            lost.Lost==2 && lost.Arrivals==2 && lost.Winner==Side.Gold,"Nachhut ersetzt keine Rückzügler");
        var late=Prepare();
        Check(late.EvaluateNimy(Retreat.Limit*Second,[null,null,null,Side.Blue],new CaptureState[4],battle.Bridges,units) &&
            late.Winner==Side.Gold && late.Stars==2,"Ablauf der Rückzugsfrist");
    }

    private static void MixedPlatoon()
    {
        var battle=Retreat.Create(Side.Blue,1914);
        var run=battle.Campaign!;
        foreach (var start in battle.Observe(Side.Blue).Platoons)
            Check(battle.Disband(Side.Blue,start.Number)==null,"Startzüge auflösen");
        var troops=battle.Observe(Side.Blue).Own;
        var guard=troops.First(p=>p.Kind==Kind.Infantry && !run.ConvoyIds.Contains(p.Id) && p.Cell.X>=54);
        int[] near=troops.Where(p=>run.ConvoyIds.Contains(p.Id) && p.Cell.X>Nimy.LockX+10).Select(p=>p.Id).ToArray();
        int[] mixed=[..near,guard.Id];
        Check(near.Length==2 && battle.Enlist(Side.Blue,mixed)==null,"Gemischter Zug mit Nachhut");
        var group=battle.Observe(Side.Blue).Platoons.Single();
        Check(group.Leader is int id && near.Contains(id),"Ein Rückzügler führt den Zug");
        battle.Order(Side.Blue,mixed,OrderKind.Retreat);
        foreach (var member in battle.Observe(Side.Blue).Members(group.Number))
            Check(member.Target is Cell goal && Retreat.Exit!.Contains(goal)==near.Contains(member.Id),
                "Nur Rückzügler gehen nach Mons");
        for (int i=0;run.Arrivals<2 && i<60*Second;i++) battle.Advance();
        var view=battle.Observe(Side.Blue);
        Check(!battle.Finished && run.Arrivals==2 && run.Lost==0 && view.Platoons.Single().Leader==guard.Id &&
            view.Members(group.Number).Single().Id==guard.Id,"Nachhut übernimmt nach Abzug der Zugführung");
        Check(battle.DirectPlatoon(Side.Blue,group.Number,Mission.Capture,zone:3)==null,
            "Verbliebene Nachhut kann D verteidigen");
        battle.Order(Side.Blue,run.ConvoyIds.Except(near),OrderKind.Retreat);
        for (int i=0;!battle.Finished && i<Retreat.Limit*Second;i++) battle.Advance();
        Check(run.Winner==Side.Blue && run.Arrivals>=3,"Zweite Rückzugsgruppe erreicht Mons");
    }

    // Repeat the same seeds in each pairing. The British perspective is
    // fixed for scoring only, both planners get their own observations.
    internal static void Compare(int count)
    {
        if (count<=0) throw new ArgumentOutOfRangeException(nameof(count));
        foreach (var mission in CampaignMission.NimyChapters)
        foreach (var blue in Enum.GetValues<Difficulty>())
        foreach (var gold in Enum.GetValues<Difficulty>())
        {
            var results=Enumerable.Range(1914,count).AsParallel().WithDegreeOfParallelism(4).Select(seed=>
            {
                var game=mission.Create(Side.Blue,seed);
                for (int i=0;!game.Finished && i<mission.Limit*Second;i++)
                {
                    BattlePlanner.Play(game,Side.Blue,blue);
                    BattlePlanner.Play(game,Side.Gold,gold);
                    game.Advance();
                }
                var run=game.Campaign!;
                Check(game.Finished && run.Winner!=null,"Keine Entscheidung · "+seed);
                return (run.Winner,game.Tick);
            }).ToArray();
            int british=results.Count(r=>r.Winner==Side.Blue);
            int limit=results.Count(r=>r.Tick==mission.Limit*Second);
            Console.WriteLine($"{mission.Name} · {blue}/{gold} · GB {british}/{count} · " +
                $"DE {count-british}/{count} · Ø {results.Average(r=>r.Tick)/Second:F1} s · Frist {limit}");
        }
    }

    private static void Opponents()
    {
        foreach (var m in CampaignMission.NimyChapters)
        foreach (var side in Enum.GetValues<Side>())
        {
            (Side? winner,int tick,int stars,string result) Play(int seed)
            {
                var session=new Session(()=>m.Create(side,seed),side,Difficulty.Leicht);
                for (int i=0;!session.Ended && i<m.Limit*Second;i++)
                {
                    BattlePlanner.Play(session.Match,side,Difficulty.Normal);
                    session.Step();
                }
                var run=session.Match.Campaign!;
                Check(session.Ended && run.Winner!=null && run.DecisionTick==session.Match.Tick,"Frist · "+m.Name);
                return (run.Winner,session.Match.Tick,run.Stars,run.Result);
            }
            var trace=Play(1914);
            Check(Play(1914)==trace,"Gleicher Startwert · "+m.Name);
            Check(trace.stars>0 || Enumerable.Range(1915,5).Any(seed=>Play(seed).stars>0),"Sieg gegen KI · "+m.Name+" · "+side);
        }
    }
}
