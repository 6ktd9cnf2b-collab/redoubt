using Redoubt;

internal static class OpeningChecks
{
    private static void Check(bool ok,string message)
    {
        if (!ok) throw new InvalidOperationException("Eröffnung · "+message);
    }

    internal static void Run()
    {
        // The published trial is the reference, independent of the planner.
        using var csv=new StreamReader(typeof(OpeningChecks).Assembly.GetManifestResourceStream("KI-Eroeffnungen.csv")!);
        csv.ReadLine();
        var seen=new HashSet<(Scenario,Side,Difficulty)>();
        int changes=0;
        while (csv.ReadLine() is string line)
        {
            var row=line.Split(',');
            var map=(row[1]=="HQ" ? Somme.Maps : Somme.TrenchMaps).Single(m=>m.Name==row[0]);
            var side=Enum.Parse<Side>(row[2]);
            var level=Enum.Parse<Difficulty>(row[3]);
            OpeningPlan? plan=row[4]=="klassisch" ? null : new(row[4]=="HQ" ? null : row[4][0]-'A',
                int.Parse(row[5]),int.Parse(row[6]),int.Parse(row[7]),row[8]=="sofort");
            Check(seen.Add((map,side,level)) && OpeningPlan.Choose(map,side,level,default)==plan,line);
            foreach (var options in new MatchOptions[]{default,new(Sectors:true),
                new(Sectors:true,Weather:Intensity.Low),new(Sectors:true,Passages:true)})
            {
                var selected=OpeningPlan.Choose(map,side,level,options);
                if (selected!=plan) changes++;
                if (selected==null) continue;
                var session=new Session(()=>new Battle(map).Configure(options),side.Other(),level);
                FirstOrder(session,selected);
            }
        }
        Check(seen.Count==24 && changes==13,"Anzahl der Standardpläne und Anpassungen");
        var weather=new MatchOptions(Sectors:true,Weather:Intensity.Low);
        var attack=new OpeningPlan(1,12,ImmediateAttack:true);
        Check(OpeningPlan.Choose(Somme.Pozieres,Side.Gold,Difficulty.Normal,weather)==attack &&
            OpeningPlan.Choose(Somme.TrenchMaps[1],Side.Gold,Difficulty.Normal,weather)==new OpeningPlan(0,12),
            "Wetter in Pozières");
        Check(OpeningPlan.Choose(Somme.Pozieres,Side.Gold,Difficulty.Normal,weather with { Passages=true })==null &&
            OpeningPlan.Choose(Somme.Serre,Side.Blue,Difficulty.Schwer,default)==null &&
            !new Battle(Somme.Beaumont,1916,false,Somme.Beaumont.Starts).UseOpenings,
            "Andere Regeln, Karten und Aufstellungen");
        var replay=new Session(()=>new Battle(Somme.Pozieres).Configure(weather),Side.Blue,Difficulty.Normal);
        FirstOrder(replay,attack);
        replay.Restart();
        FirstOrder(replay,attack);
        InterruptedPurchase();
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
                var focus=plan.Zone is int zone ? view.Map.Zones[zone].Cell : view.Map.Base(side);
                Check(post.Cell==BattlePlanner.BuildingSite(before,Kind.Barracks,focus),$"Standort {plan}");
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
        var blue=new OpponentOpening(new(1,12));
        var gold=new OpponentOpening(new(0,6));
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
