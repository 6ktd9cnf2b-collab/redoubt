using Redoubt;

internal static class WinterCampaignChecks
{
    private static void Check(bool success,string detail)
    {
        if (!success) throw new Exception("Karpatenwinter · "+detail);
    }

    private const int Second=Battle.TicksPerSecond;
    private static CampaignMission Attack => CampaignMission.Winter[0];
    private static CampaignMission Supply => CampaignMission.Winter[1];
    private static CampaignMission Withdrawal => CampaignMission.Winter[2];

    public static void Run()
    {
        Check(CampaignMission.All.Count==5 && CampaignMission.Winter.Select(m=>m.Id)
            .SequenceEqual([Chapter.PassAttack,Chapter.Supply,Chapter.Withdrawal]),"Kampagnenfolge");
        foreach (var m in CampaignMission.Winter)
        foreach (var side in Enum.GetValues<Side>())
        {
            var session=new Session(()=>m.Create(side,1915),side,Difficulty.Normal);
            var battle=session.Match;
            var run=battle.Campaign!;
            var blue=battle.Observe(Side.Blue);
            var gold=battle.Observe(Side.Gold);
            var units=blue.Own.Concat(gold.Own).ToArray();
            Check(!battle.Rules.Score && battle.Rules.Computer && !battle.Rules.SwitchSides &&
                run.Player==side && run.Stars==0 && run.DecisionTick==null,"Szenarioregeln");
            Check(units.Select(p=>p.Cell).Distinct().Count()==units.Length &&
                units.Where(p=>p.Kind!=Kind.HQ).All(p=>m.Map.Board.Open(p.Cell)),"freie Startplätze "+m.Name);
            Check(blue.Own.Count(p=>p.Kind==Kind.Light)==(m==Attack ? 1 : 0) &&
                gold.Own.All(p=>p.Kind is Kind.HQ or Kind.Infantry),"Waffen "+m.Name);
            Check(run.ConvoyIds.Count==(m==Supply ? 3 : m==Withdrawal ? 2 : 0) &&
                blue.Own.Count(p=>p.Carrier && p.Stats.Power==0)==(m==Supply ? 3 : 0) &&
                blue.Own.Count(p=>p.Exhausted)==(m==Withdrawal ? 2 : 0),"Startrollen "+m.Name);
            Check(m!=Withdrawal || blue.Control[0]==Side.Blue,"Nachhut hält A");
            Check(m!=Attack || blue.Control[1]==Side.Gold,"Russland hält B");
            battle.Paused=true;
            battle.Advance();
            Check(battle.Tick==0 && run.Held==0 && run.Arrivals==0,"Pause");
            session.Restart();
            Check(session.Match.Campaign is { Stars:0,Held:0,Arrivals:0,Lost:0 } restarted &&
                restarted!=run && run.ConvoyIds.SetEquals(restarted.ConvoyIds),"Neustart");
        }
        Pass();
        DelegatedConvoy();
        Deliveries();
        Rescue();
        Marches();
        Console.WriteLine("KARPATENWINTER OK · Freigaben, Rollen, Wertung und Wege");
    }

    private static void Pass()
    {
        int limit=Attack.Limit*Second, duration=30*Second;
        foreach (var side in Enum.GetValues<Side>())
        foreach (int delay in new[]{0,1})
        {
            var run=new CampaignRun(Attack,side);
            Side?[] control=[null,Side.Blue,side];
            for (int tick=1;tick<duration;tick++)
                Check(!run.Evaluate(tick,control,[],true),"keine vorzeitige oder fremde Wertung");
            control[1]=Side.Gold;
            Check(!run.Evaluate(duration,control,[],false) && run.Held==0,"Übernahme nach 29,75 s");
            control[1]=Side.Blue;
            for (int tick=limit-duration+1+delay;tick<=limit;tick++)
                Check(run.Evaluate(tick,control,[],false)==(tick==limit),"Entscheidung exakt zum Ablauf");
            bool blueWins=delay==0;
            Check(run.Held==duration-delay && run.Stars==((side==Side.Blue)==blueWins ? 2 : 0),
                "letzter Schritt und verpasste Frist");
            int stars=run.Stars;
            run.Evaluate(limit+1,[null,Side.Gold,null],[],false);
            Check(run.Stars==stars && run.DecisionTick==limit,"nur eine Entscheidung");
        }
        var defence=new CampaignRun(Attack,Side.Gold);
        Check(defence.Evaluate(limit,[null,Side.Gold,Side.Gold],[],false) && defence.Stars==3,
            "beide Verteidigungssterne ohne Tempoprämie");

        var top=Attack.Map.Zones[1].Cell;
        var battle=new Battle(Attack.Map,1915,BattleRules.Regular with { Score=false },
            [new(Side.Blue,top,Kind.Infantry)]);
        battle.BeginCampaign(Attack,Side.Blue);
        for (int i=1;i<Battle.CaptureTicks;i++) battle.Advance();
        Check(battle.Campaign!.Held==0,"Einnahmezeit zählt noch nicht");
        battle.Advance();
        Check(battle.Campaign.Held==1,"erster Besitzschritt");
        battle.Command(Side.Blue,[battle.Observe(Side.Blue).Own.Single().Id],new(55,16));
        for (int i=0;i<50;i++) battle.Advance();
        Check(battle.Campaign.Held==51 && !Attack.Map.Zones[1].Contains(battle.Observe(Side.Blue).Own.Single().Cell),
            "Leerstand unterbricht Besitz nicht");
        battle.Add(Side.Gold,Kind.Infantry,top,0);
        for (int i=1;i<Battle.CaptureTicks;i++) battle.Advance();
        Check(battle.Campaign.Held>51,"Übernahme noch im Gang");
        battle.Advance();
        Check(battle.Campaign.Held==0 && battle.Observe(Side.Blue).Control[1]==Side.Gold,"Rückeroberung");
    }

    private static void DelegatedConvoy()
    {
        var battle=Supply.Create(Side.Blue,1915);
        Check(battle.SetAutonomy(Side.Blue,Autonomy.Independent)==null &&
            battle.DirectPlatoon(Side.Blue,1,Mission.Hold)==null,"Geleitzug hält auf Stufe 4");
        battle.Advance();
        var view=battle.Observe(Side.Blue);
        Check(view.Platoons.Single().Order?.Task==Mission.Hold &&
            view.Members(1).All(p=>!p.Directed && p.Duty==null && p.Target==null) &&
            view.Own.Any(p=>p.Carrier && p.PlatoonNumber==null && p.Duty!=null),
            "Nur die freien Träger erhalten selbstständige Marschziele");
    }

    private static void Deliveries()
    {
        var battle=Supply.Create(Side.Blue,1915);
        var troops=battle.Observe(Side.Blue).Own;
        var marked=troops.Where(p=>p.Carrier).ToArray();
        var (p,q,r)=(marked[0],marked[1],marked[2]);
        var start=battle.Observe(Side.Blue);
        Check(start.Column is { Count:3 } && marked.All(u=>start.Column[u.Id]==ColumnGoal.A) &&
            battle.Observe(Side.Gold).Column!.Values.All(goal=>goal==ColumnGoal.Unknown),
            "Nur die eigene Seite sieht die nächsten Lieferziele");
        var escort=troops.First(u=>u.Kind==Kind.Infantry && !u.Carrier);
        Cell a=Supply.Map.Zones[0].Cell, b=Supply.Map.Zones[1].Cell, exit=Uschok.Sianki.Cell;
        CampaignRun Prepare(Side side)
        {
            var run=new CampaignRun(Supply,side);
            run.Register(troops);
            return run;
        }
        Side?[] control=[null,Side.Gold,null];
        int limit=Supply.Limit*Second;
        var run=Prepare(Side.Blue);
        run.Evaluate(1,control,[p with { Cell=b },q,r,escort with { Cell=a }],false);
        run.Evaluate(2,control,[p with { Cell=exit },q,r,escort with { Cell=b }],false);
        run.Evaluate(3,control,[p with { Cell=Uschok.Ungtal.Cell },q,r,escort with { Cell=exit }],false);
        Check(run.Arrivals==0 && run.Waypoint(p.Id)?.Cell==a,"Reihenfolge, Eskorte und falscher Ausgang");
        run.Evaluate(4,control,[p with { Cell=a },q with { Cell=a,Waiting=true },r],false);
        run.Evaluate(5,control,[q with { Cell=b },p with { Cell=a },r],false);
        var before=run.VisibleColumn(Side.Blue,marked);
        Check(before[p.Id]==ColumnGoal.B && before[q.Id]==ColumnGoal.Sianki && before[r.Id]==ColumnGoal.A &&
            run.VisibleColumn(Side.Gold,[p]) is { Count:1 } other && other[p.Id]==ColumnGoal.Unknown,
            "Individuelle Ziele für drei verschiedene Etappen und verdecktes Ziel beim Feind");
        run.Evaluate(6,control,[p with { Cell=b },q with { Cell=exit },r],false);
        Check(before[p.Id]==ColumnGoal.B && !run.VisibleColumn(Side.Blue,marked).ContainsKey(q.Id),
            "Alte Ansicht bleibt stabil, angelieferte Last verschwindet");
        Check(!run.Evaluate(7,control,[p,q with { Cell=exit },r],false) && run.Arrivals==1,
            "Überholen, Warten und Wiederbetreten");
        Check(run.Evaluate(limit,control,[p with { Cell=exit },r],false) && run.Arrivals==2 && run.Stars==2,
            "letzte Lieferung bei Ablauf");
        run=Prepare(Side.Blue);
        run.Evaluate(1,control,[p with { Cell=a },q with { Cell=a },r],false);
        run.Evaluate(2,control,[p with { Cell=b },q with { Cell=b },r],false);
        Check(run.Evaluate(3,control,[q with { Cell=exit },p with { Cell=exit },r],false) &&
            run.Arrivals==2 && run.Stars==3,"gleichzeitige Ankünfte");
        run=Prepare(Side.Gold);
        run.Evaluate(1,control,[q with { Cell=a },r],false);
        run.Evaluate(2,control,[q with { Cell=b },r],false);
        Check(run.Evaluate(3,control,[r,escort with { Id=100,Cell=exit,Carrier=true }],false) &&
            run.Lost==2 && run.Stars==3,"Ausfall vor dem Ausgang, Ersatz zählt nicht");
        run=Prepare(Side.Gold);
        Check(run.Evaluate(limit,control,troops,false) && run.Stars==3 && run.Lost==0,"Lieferfrist");
    }

    private static void Rescue()
    {
        var troops=Withdrawal.Create(Side.Blue,1915).Observe(Side.Blue).Own;
        var marked=troops.Where(p=>p.Exhausted).ToArray();
        var (p,q)=(marked[0],marked[1]);
        var escort=troops.First(u=>u.Kind==Kind.Infantry && !u.Exhausted);
        Cell exit=Uschok.Ungtal.Cell;
        int limit=Withdrawal.Limit*Second;
        Side?[] control=[Side.Blue,null,null];
        foreach (var side in Enum.GetValues<Side>())
        foreach (var captures in new[]{false,true})
        {
            var run=new CampaignRun(Withdrawal,side);
            run.Register(troops);
            Check(!run.Evaluate(1,control,[p with { Cell=Uschok.Sianki.Cell },q,escort with { Cell=exit }],false)
                && run.Arrivals==0,"falscher Ausgang und Nachhut");
            Check(!run.Evaluate(2,control,[p with { Cell=exit },q],false) && run.Arrivals==1,"erste Rettung");
            Check(run.Evaluate(limit,[captures ? Side.Gold : Side.Blue,null,null],[q with { Cell=exit }],false)
                && run.Arrivals==2 && (run.Stars>0)==(captures==(side==Side.Gold)),"gleichzeitige Übernahme");
        }
        var loss=new CampaignRun(Withdrawal,Side.Blue);
        loss.Register(troops);
        Check(loss.Evaluate(1,control,[p],false) && loss.Lost==1 && loss.Stars==0,"ein Ausfall genügt");
        var enemy=new CampaignRun(Withdrawal,Side.Gold);
        enemy.Register(troops);
        Check(enemy.Evaluate(1,[Side.Gold,null,null],troops,false) && enemy.Stars==3,"Nachhut abgeschnitten");
        var late=new CampaignRun(Withdrawal,Side.Blue);
        late.Register(troops);
        Check(late.Evaluate(limit,control,troops,false) && late.Stars==0,"Rückzugsfrist");
    }

    private static void Marches()
    {
        Battle Isolated(CampaignMission m)
        {
            var starters=m.Create(Side.Blue,1915).Observe(Side.Blue).Own;
            var battle=new Battle(m.Map,1915,BattleRules.Regular with { Score=false },
                starters.Select(p=>new Deployment(p.Side,p.Cell,p.Kind)));
            battle.BeginCampaign(m,Side.Blue);
            battle.SetAutonomy(Side.Blue,Autonomy.Manual);
            return battle;
        }
        foreach (int via in new[]{0,2})
        {
            var battle=Isolated(Attack);
            int id=battle.Observe(Side.Blue).Own.First(u=>u.Kind==Kind.Infantry).Id;
            battle.Order(Side.Blue,[id],OrderKind.Capture,via);
            while (!battle.Finished && battle.Observe(Side.Blue).Control[via]!=Side.Blue) battle.Advance();
            battle.Order(Side.Blue,[id],OrderKind.Capture,1);
            while (!battle.Finished) battle.Advance();
            Check(battle.Campaign!.Held==30*Second && battle.Campaign.Stars>=2,"Passweg über "+via);
            Console.WriteLine($"Pass über {(char)('A'+via)} · {battle.Tick*Session.StepSeconds} s");
        }
        var supply=Isolated(Supply);
        var run=supply.Campaign!;
        foreach (int zone in new[]{0,1})
        {
            supply.Order(Side.Blue,run.ConvoyIds,OrderKind.Capture,zone);
            while (!supply.Finished && run.ConvoyIds.Any(id=>run.Waypoint(id)==Supply.Map.Zones[zone]))
                supply.Advance();
        }
        supply.Command(Side.Blue,run.ConvoyIds,Uschok.Sianki.Cell);
        while (!supply.Finished) supply.Advance();
        Check(run.Arrivals>=2 && run.Stars==3,"Durchfahrt "+run.Status);
        Console.WriteLine("Kolonne · "+run.Result);
        foreach (bool all in new[]{false,true})
        {
            var battle=Isolated(Withdrawal);
            run=battle.Campaign!;
            if (all) battle.RetreatAll(Side.Blue);
            else battle.Order(Side.Blue,run.ConvoyIds,OrderKind.Retreat);
            while (!battle.Finished) battle.Advance();
            Check(run.Arrivals==2 && run.Stars==3,"Rückzugsziel "+run.Status);
            Console.WriteLine($"Rückzug {(all ? "aller" : "einzeln")} · {run.Result}");
        }

        var column=Isolated(Withdrawal);
        run=column.Campaign!;
        Check(column.Enlist(Side.Blue,run.ConvoyIds)==null,"Rückzugszug bilden");
        column.Order(Side.Blue,run.ConvoyIds,OrderKind.Retreat);
        Check(column.Observe(Side.Blue).Members(1).All(p=>p.Target is Cell goal && Withdrawal.Exit!.Contains(goal)),
            "Auch der Zugführer nutzt den Ausgang der Mission");
        while (!column.Finished) column.Advance();
        Check(run.Arrivals==2,"Geschlossener Rückzug ins Tal");

        var blocked=Isolated(Withdrawal);
        run=blocked.Campaign!;
        foreach (var cell in Uschok.Ungtal.Sites()) blocked.Add(Side.Blue,Kind.Infantry,cell,0);
        var posts=blocked.Observe(Side.Blue).Own.Where(p=>Uschok.Ungtal.Contains(p.Cell)).Select(p=>p.Id).ToArray();
        blocked.Order(Side.Blue,posts,OrderKind.Hold);
        blocked.Order(Side.Blue,run.ConvoyIds,OrderKind.Retreat);
        for (int i=0;i<3*Second;i++) blocked.Advance();
        Check(run.Waiting==2 && run.Arrivals==0,"gesperrter Talausgang");
        blocked.Command(Side.Blue,posts,new(12,21));
        while (!blocked.Finished) blocked.Advance();
        Check(run.Arrivals==2,"nach Freigabe den Rückzug fortsetzen");
    }
}
