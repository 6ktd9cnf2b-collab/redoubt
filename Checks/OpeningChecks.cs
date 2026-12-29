using Redoubt;

internal static class OpeningChecks
{
    private static void Check(bool ok,string message)
    {
        if (!ok) throw new InvalidOperationException("Eröffnung · "+message);
    }

    internal static void Run()
    {
        // The first trial is the independent reference for rule 10 saves.
        using var csv=new StreamReader(typeof(OpeningChecks).Assembly.GetManifestResourceStream("KI-Eroeffnungen.csv")!);
        csv.ReadLine();
        var seen=new HashSet<(Scenario,Side,Difficulty)>();
        int cases=0, standard=0, sectors=0;
        while (csv.ReadLine() is string line)
        {
            var row=line.Split(',');
            var map=(row[1]=="HQ" ? Somme.Maps : Somme.TrenchMaps).Single(m=>m.Name==row[0]);
            var side=Enum.Parse<Side>(row[2]);
            var level=Enum.Parse<Difficulty>(row[3]);
            Check(seen.Add((map,side,level)),line);
            if (map.TrenchVictory)
            {
                var previous=new OpeningPlan(map.Zones[row[4][0]-'A'].Cell,
                    int.Parse(row[5]),int.Parse(row[6]),int.Parse(row[7]));
                Check(OpeningPlan.Choose(map,side,level,default,OpeningSet.Original)==previous,line);
            }
            foreach (var options in new MatchOptions[]{default,new(Sectors:true),
                new(Sectors:true,Weather:Intensity.Low),new(Sectors:true,Passages:true)})
            {
                OpeningPlan Plan(int roll) => OpeningPlan.Choose(map,side,level,options,roll:roll) ??
                    throw new Exception(line);
                var plans=Enumerable.Range(0,100).Select(Plan).ToHashSet();
                foreach (var plan in plans)
                    Check(plan.GuardGap==(map==Somme.Beaumont && side==Side.Gold && level==Difficulty.Normal &&
                        options==new MatchOptions(Sectors:true,Weather:Intensity.Low)),"Einsatzbereich der HQ-Wache · "+line);
                Check(plans.Count<=2,"Mehr als zwei Startpläne · "+line);
                if (plans.Count>1)
                {
                    if (options==default) standard++;
                    else sectors++;
                }
                for (int seed=1916;seed<2044 && plans.Count>0;seed++)
                {
                    var game=new Battle(map,seed).Configure(options);
                    var selected=Plan(game.OpeningRoll(side));
                    if (!plans.Remove(selected)) continue;
                    Check(!map.TrenchVictory || !selected.ImmediateAttack,"HQ-Vorstoß im Punktespiel");
                    FirstOrder(new Session(()=>game,side.Other(),level),selected);
                }
                Check(plans.Count==0,"Unerreichbarer Plan "+line);
                cases++;
            }
        }
        Check(seen.Count==24 && cases==96 && standard==13 && sectors>0,
            $"{seen.Count} Paarungen, {cases} Regelfälle, {standard} bzw. {sectors} mit wechselnder Eröffnung");
        var sectorRules=new MatchOptions(Sectors:true);
        var site=Somme.Beaumont;
        foreach (bool passages in new[]{false,true})
        {
            var rules=sectorRules with { Passages=passages };
            var trench=Somme.TrenchMaps[0];
            var b=trench.Zones[1].Cell;
            Check(OpeningPlan.Choose(trench,Side.Gold,Difficulty.Leicht,rules,roll:49)==new OpeningPlan(b,4,Snipers:2) &&
                OpeningPlan.Choose(trench,Side.Gold,Difficulty.Leicht,rules,roll:50)==new OpeningPlan(b,8,Snipers:4),
                $"Zugstärke mit MG-Sektoren · Durchgänge {passages}");
            foreach (int roll in new[]{0,24,25,99})
            {
                var blue=passages && roll<25 ?
                    new OpeningPlan(site.Zones[0].Cell,2,Flames:4,Priority:new(40,A:60)) :
                    new OpeningPlan(new(7,6),4,Flames:2,Priority:new(40,A:60));
                Check(OpeningPlan.Choose(site,Side.Blue,Difficulty.Schwer,rules,roll:roll)==blue &&
                    OpeningPlan.Choose(site,Side.Gold,Difficulty.Schwer,rules,roll:roll)==
                    new OpeningPlan(site.Zones[0].Cell,12,Priority:new(40,A:60)),
                    $"MG-Eröffnung · Durchgänge {passages} · Los {roll}");
            }
        }
        var weather=new MatchOptions(Sectors:true,Weather:Intensity.Low);
        foreach (int roll in new[]{0,49,50,79,80,99})
        {
            var b=site.Zones[1].Cell;
            var home=site.Base(Side.Blue);
            var gold=roll<50 ? new OpeningPlan(b,12,GuardGap:true) :
                new OpeningPlan(b,8,Snipers:4,Priority:new(60,B:60,WhenBThreatened:true),GuardGap:true);
            Check(OpeningPlan.Choose(site,Side.Gold,Difficulty.Normal,weather,roll:roll)==gold &&
                OpeningPlan.Choose(site,Side.Blue,Difficulty.Normal,weather,roll:roll)==
                (roll<80 ? new OpeningPlan(home,8,Snipers:4) : new OpeningPlan(home,0,Flames:6)),
                $"Wetter in Beaumont-Hamel · Los {roll}");
        }
        var attack=new OpeningPlan(Somme.Pozieres.Zones[0].Cell,12,ImmediateAttack:true);
        var trenches=Somme.TrenchMaps[1];
        Check(OpeningPlan.Choose(trenches,Side.Blue,Difficulty.Leicht,weather,roll:39)==
                new OpeningPlan(trenches.Zones[1].Cell,12,Priority:new(100,B:30)) &&
            OpeningPlan.Choose(trenches,Side.Blue,Difficulty.Leicht,weather,roll:40)==
                new OpeningPlan(trenches.Base(Side.Blue),6,Snipers:6,Priority:new(100,B:100,C:100)) &&
            OpeningPlan.Choose(trenches,Side.Blue,Difficulty.Leicht,default,roll:40)==
                new OpeningPlan(trenches.Zones[1].Cell,12,Priority:new(100,B:30)),
            "Losgrenze in Pozières auf Leicht nur bei MG und schwachem Wetter");
        Check(OpeningPlan.Choose(Somme.Pozieres,Side.Gold,Difficulty.Normal,weather)==attack &&
            OpeningPlan.Choose(trenches,Side.Gold,Difficulty.Normal,weather)==
                new OpeningPlan(trenches.Zones[0].Cell,12,Priority:new(100,B:30,C:30)) &&
            OpeningPlan.Choose(trenches,Side.Gold,Difficulty.Normal,weather,roll:80)==
                new OpeningPlan(trenches.Zones[0].Cell,12,Priority:new(100,B:55)) &&
            OpeningPlan.Choose(trenches,Side.Gold,Difficulty.Schwer,weather,roll:29)==
                new OpeningPlan(trenches.Zones[0].Cell,12,Priority:new(100,B:30)) &&
            OpeningPlan.Choose(trenches,Side.Gold,Difficulty.Schwer,weather,roll:30)==
                new OpeningPlan(trenches.Zones[0].Cell,12,Priority:new(100,B:55)),
            "Wetter in Pozières");
        Check(OpeningPlan.Choose(Somme.Pozieres,Side.Gold,Difficulty.Normal,weather with { Passages=true })==null &&
            OpeningPlan.Choose(Somme.Serre,Side.Blue,Difficulty.Schwer,default)==null &&
            !new Battle(Somme.Beaumont,1916,false,Somme.Beaumont.Starts).UseOpenings,
            "Andere Regeln, Karten und Aufstellungen");
        var replay=new Session(()=>new Battle(Somme.Pozieres).Configure(weather),Side.Blue,Difficulty.Normal);
        FirstOrder(replay,attack);
        replay.Restart();
        FirstOrder(replay,attack);
        PriorityWindow();
        HeadquartersWatch(weather);
        BothPlansContested(Somme.Beaumont,default,Difficulty.Normal,[3530000,3530001,3530003,3530012]);
        BothPlansContested(trenches,weather,Difficulty.Leicht,[3560001,3560007,3650003,3650005]);
        InterruptedPurchase();
    }

    // Both sides must be able to win with either regular draw. These
    // short regression cases complement the larger fixed-plan series.
    private static void BothPlansContested(Scenario map,MatchOptions rules,Difficulty level,int[] seeds)
    {
        var outcomes=new HashSet<(OpeningPlan,string)>();
        foreach (int seed in seeds)
        {
            var game=new Battle(map,seed).Configure(rules);
            var plan=OpeningPlan.Choose(map,Side.Blue,level,rules,roll:game.OpeningRoll(Side.Blue))!;
            while (!game.Finished && game.Tick<14400)
            {
                BattlePlanner.Play(game,Side.Blue,level);
                BattlePlanner.Play(game,Side.Gold,level);
                game.Advance();
            }
            Check(game.Finished,$"Offene Partie · {map.Name} · {seed}");
            outcomes.Add((plan,game.Observe(Side.Blue).Outcome));
        }
        Check(outcomes.Count==4,$"Zwei verschiedene Eröffnungen mit beiden Ausgängen · {map.Name}");
        foreach (int roll in new[]{0,99})
        {
            var plan=OpeningPlan.Choose(map,Side.Blue,level,rules,roll:roll)!;
            Check(outcomes.Contains((plan,"Sieg")) && outcomes.Contains((plan,"Niederlage")),
                $"Bei derselben Eröffnung müssen beide Seiten gewinnen können · {map.Name} · {plan}");
        }
    }

    private static void HeadquartersWatch(MatchOptions weather)
    {
        var map=Somme.Beaumont;
        var view=new Battle(map,1916).Configure(weather).Observe(Side.Gold);
        var b=map.Zones[1].Cell;
        var gap=new Cell(b.X+1,map.Base(Side.Gold).Y-1);
        var contact=new Piece(42,Side.Blue,Kind.Infantry,gap,1);
        foreach (int roll in new[]{0,99})
        {
            var plan=OpeningPlan.Choose(map,Side.Gold,Difficulty.Normal,weather,roll:roll)!;
            var opening=new OpponentOpening(plan);
            FieldPlan Assess(int tick,params Piece[] contacts) =>
                opening.Prioritize(new([0,0],null,null),view with { Tick=tick, Contacts=contacts });
            Check(Assess(0).HomeThreat==null &&
                Assess(0,contact with { Cell=b }).HomeThreat==null &&
                Assess(0,contact with { Cell=b with { Y=b.Y-6 } }).HomeThreat==null &&
                Assess(0,contact with { Cell=gap with { X=b.X-1 } }).HomeThreat==null &&
                Assess(0,contact with { Kind=Kind.Medic }).HomeThreat==null &&
                Assess(0,contact with { ReadyAt=1 }).HomeThreat==null,"Keine HQ-Wache ohne sichtbaren Durchbruch");
            int last=40*Battle.TicksPerSecond-1, expiry=last+20*Battle.TicksPerSecond;
            Check(Assess(last,contact) is {HomeReserve:2} warning && warning.HomeThreat==gap &&
                Assess(expiry-1).HomeReserve==2,"Wache bleibt für den Rückmarsch");
            var nearer=map.Base(Side.Gold);
            Check(opening.Prioritize(new([0,0],null,nearer),view with {Tick=expiry-1,Contacts=[]}).HomeThreat==nearer,
                "Nähere Bedrohung bleibt maßgeblich");
            Check(Assess(expiry,contact).HomeReserve==0,"Keine Verlängerung nach der Eröffnung");
        }

        foreach (int seed in new[]{3100000,3100002})
        {
            var game=new Battle(map,seed).Configure(weather);
            bool defended=false;
            while (game.Tick<60*Battle.TicksPerSecond && !game.Finished)
            {
                BattlePlanner.Play(game,Side.Blue,Difficulty.Schwer);
                BattlePlanner.Play(game,Side.Gold,Difficulty.Normal);
                var gold=game.Observe(Side.Gold);
                var hq=gold.Own.Single(p=>p.Kind==Kind.HQ);
                if (hq.Health<hq.Stats.Health) break;
                defended|=gold.Own.Any(p=>p.Duty?.Kind==DutyKind.Defence && p.Ready(gold.Tick) &&
                    !p.Underground(gold.Tick) && hq.Area.Within(p.Cell,4));
                game.Advance();
            }
            Check(defended,$"Wache vor dem ersten HQ-Schaden · {seed}");
        }
    }

    private static void PriorityWindow()
    {
        var weather=new MatchOptions(Sectors:true,Weather:Intensity.Low);
        var view=new Battle(Somme.Beaumont,1916).Configure(weather).Observe(Side.Gold);
        var plan=OpeningPlan.Choose(Somme.Beaumont,Side.Blue,Difficulty.Schwer,default)!;
        Check(plan==new OpeningPlan(new(9,8),0,Flames:6,Priority:new(40,A:60)),"Vorstoß über A");
        var opening=new OpponentOpening(plan);
        int deadline=40*Battle.TicksPerSecond;
        FieldPlan Assess(int tick,params Piece[] contacts) =>
            opening.Prioritize(new([10,55],null,null),view with { Tick=tick, Contacts=contacts });
        Check(Assess(0).Weight is [70,55] && Assess(deadline-1).Weight is [70,55] &&
            Assess(deadline).Weight is [10,55],"Sichtmeldungen und Ende des Schwerpunkts");
        opening=new(OpeningPlan.Choose(view.Map,view.Side,Difficulty.Normal,weather,roll:50)!);
        var b=view.Map.Zones[1].Cell;
        var contact=new Piece(42,Side.Blue,Kind.Infantry,b with { X=b.X+6 },1);
        deadline=60*Battle.TicksPerSecond;
        Check(Assess(0).Weight is [10,55] &&
            Assess(0,contact with { Cell=b with { X=b.X+7 } }).Weight is [10,55] &&
            Assess(0,contact with { Kind=Kind.Medic }).Weight is [10,55] &&
            Assess(0,contact with { ReadyAt=1 }).Weight is [10,55] &&
            Assess(0,contact).Weight is [10,115] && Assess(1).Weight is [10,55] &&
            Assess(deadline-1,contact,contact with { Id=43 }).Weight is [10,115] &&
            Assess(deadline,contact).Weight is [10,55],
            "B nur einmal bei sichtbarer Bedrohung und nur in der ersten Minute verstärken");
    }

    private static void FirstOrder(Session session,OpeningPlan plan)
    {
        var game=session.Match;
        var side=session.Computer;
        var view=game.Observe(side);
        while (game.Tick<40*Battle.TicksPerSecond && !session.Ended)
        {
            var before=view;
            session.Step();
            view=game.Observe(side);
            if (!before.Own.Any(p=>p.Kind==Kind.Barracks) && view.Own.FirstOrDefault(p=>p.Kind==Kind.Barracks) is { } post)
            {
                Check(post.Cell==BattlePlanner.BuildingSite(before,Kind.Barracks,plan.Focus),$"Standort {plan}");
            }
            if (view.Training.Count==0) continue;
            var school=view.Own.Single(p=>p.Kind==Kind.Barracks);
            var order=view.Training[school.Id].Batches.Single().Plan;
            Check(order is { Valid:true, TakeFree:false } && order.Roster.Length is 6 or 12 &&
                order.Roster.Count(k=>k==Kind.Infantry)==plan.Infantry &&
                order.Roster.Count(k=>k==Kind.Sniper)==plan.Snipers &&
                order.Roster.Count(k=>k==Kind.Flame)==plan.Flames &&
                !session.View.Own.Any(p=>p.Kind==Kind.Barracks),$"Erster Zug {plan}");
            return;
        }
        throw new Exception($"Erster Zug fehlt · {game.Map.Name} {side} {session.Difficulty} {plan}");
    }

    private static void InterruptedPurchase()
    {
        var game=new Battle(Somme.Beaumont);
        var blue=new OpponentOpening(new(game.Map.Zones[1].Cell,12));
        var gold=new OpponentOpening(new(game.Map.Zones[0].Cell,6));
        Check(blue.Purchase(game,game.Observe(Side.Blue)) && gold.Purchase(game,game.Observe(Side.Gold)),
            "Kasernen beider Seiten");
        int School(Side side) => game.Observe(side).Own.Single(p=>p.Kind==Kind.Barracks).Id;
        Check(game.Dismantle(Side.Blue,School(Side.Blue))==null &&
            !blue.Purchase(game,game.Observe(Side.Blue)) && !blue.Purchase(game,game.Observe(Side.Blue)),
            "Nach Verlust der Kaserne keine erneute Eröffnung");
        while (game.Tick<Kind.Barracks.Info().BuildTicks) game.Advance();
        int school=School(Side.Gold);
        Check(game.PlanPlatoon(Side.Gold,school,new([Kind.Infantry]))==null &&
            !gold.Purchase(game,game.Observe(Side.Gold)) &&
            game.Observe(Side.Gold).Training[school].PlannedPlatoons==1,"Bestehender Zugplan bleibt erhalten");
    }
}
