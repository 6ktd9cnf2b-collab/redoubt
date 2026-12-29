using Redoubt;

internal static class FreePracticeChecks
{
    private const int Seed=1915;

    private static void Check(bool ok,string detail)
    {
        if (!ok) throw new Exception("Freie Übung · "+detail);
    }

    public static void Run()
    {
        Check(Somme.PracticeMaps.Count==5 &&
            Practice.Maps.SequenceEqual(Somme.PracticeMaps.Append(Uschok.Map).Append(Verdun.Map).Append(Nimy.Map)),"Orte");
        var layout=Practice.Maps.SelectMany(Practice.Variants).ToArray();
        Check(layout.SequenceEqual([Somme.Beaumont,Somme.TrenchMaps[0],Somme.Pozieres,Somme.TrenchMaps[1],
            Somme.LaBoisselle,Somme.Longueval,Somme.Serre,Somme.SerreSections,Uschok.Map,Verdun.Map,Nimy.Map]),"Grundkarten und Varianten");
        foreach (var map in layout)
        {
            var variants=Practice.Variants(map);
            Check(Practice.Maps.Contains(variants[0]) && variants.Contains(map),"Variantenwahl "+map.Name);
            foreach (int setup in Enumerable.Range(0,map.IsNimy ? 4 : map.IsWinter ? 3 : 1))
            foreach (var side in Enum.GetValues<Side>())
                Start(map,setup,side);
        }

        var standard=new Battle(Uschok.Map,Seed,practice:true);
        Check(standard.Campaign==null && standard.Rules==BattleRules.FreePractice &&
            standard.Observe(Side.Blue).Own.SequenceEqual(Practice.Create(Uschok.Map,Seed).Observe(Side.Blue).Own),
            "Konstruktor beginnt am Uschok mit Passangriff");
        foreach (var map in new[]{Uschok.Map,Nimy.Map})
        foreach (int invalid in new[]{-1,map.IsNimy ? 4 : 3})
        {
            try
            {
                Practice.Create(map,Seed,invalid);
                throw new Exception("Ungültige Aufstellung akzeptiert · "+map.Name);
            }
            catch (ArgumentOutOfRangeException error) when (error.ParamName=="setup") { }
        }
        foreach (int setup in new[]{1,2}) Exit(setup);
        Console.WriteLine("ÜBUNGSKARTEN OK · 8 Orte, 3 Grabenvarianten, 3 Winteraufstellungen, 4 Aufstellungen am Kanal, F2, F3 und Neustart");
    }

    private static void Start(Scenario map,int setup,Side initial)
    {
        // A retained winter setup must not change the resolved Somme terrain.
        Battle Create()=>Practice.Create(map,Seed,map.IsWinter || map.IsNimy ? setup : 2);
        var session=new Session(Create,initial,Difficulty.Schwer);
        var match=session.Match;
        string label=$"{map.Name} {setup} {initial}";
        Check(match.Map==map && match.Rules==BattleRules.FreePractice && match.Campaign==null &&
            !session.Ended && session.Attempt==null && session.View.Front==null,"Regeln "+label);
        var before=session.View;
        // The visibility cache holds a reference to the battle's own board.
        Piece Deployment(Piece p) => map.IsNimy ? p with { SightGround=null } : p;
        var unit=before.Own.First(p=>p.Kind==Kind.Infantry && !p.Carrier);
        if (map.IsWinter)
        {
            var mission=CampaignMission.Winter[setup];
            var reference=mission.Create(initial,Seed).Observe(initial);
            var expected=reference.Own.Select(p=>p.Carrier
                ? p with { Stats=p.Stats with { Description="Unbewaffnet   ·   Trägt Nachschub" } } : p);
            Check(before.Own.SequenceEqual(expected) && before.Control.SequenceEqual(reference.Control) &&
                before.Own.All(p=>mission.Allows(p.Side,p.Kind) && p.Weather?.Chapter==mission.Id) &&
                before.Platoons is [{ Number:1,Tactic:MarchTactic.Flexible }] &&
                before.Own.All(p=>p.PlatoonNumber==(p.Kind==Kind.Infantry && !p.Carrier && !p.Exhausted ? 1 : (int?)null)),
                "Winteraufstellung "+label);
            Check(session.SwitchSide() && session.View.Platoons is [{ Number:1 }] && session.SwitchSide(),
                "Zug der Gegenseite "+label);
            Check(match.SetAutonomy(initial,Autonomy.Independent)==null,"Stufe 4");
            session.Step();
            Check(session.View.Members(1).All(p=>p.Duty==null && !p.Directed),"F2 achtet den Zug "+label);
            Check(match.Disband(initial,1)==null,"Trupps für Stufe 4 freigeben "+label);
            while (match.Tick<Battle.TicksPerSecond) session.Step();
        }
        else if (map.IsNimy)
        {
            var reference=(setup==3 ? Battle.CreateNimyBattle(Seed) : CampaignMission.NimyChapters[setup].Create(initial,Seed))
                .Observe(initial);
            Check(before.Bridges.SequenceEqual(reference.Bridges) && before.Mist==reference.Mist,"Zustand am Kanal "+label);
            Check(before.Control.SequenceEqual(reference.Control) && !before.BridgeBattle,"Kontrolle am Kanal "+label);
            Check(before.Own.Select(Deployment).SequenceEqual(reference.Own.Select(Deployment)),"Trupps am Kanal "+label);
        }
        else if (map.IsVerdun) Check(before.Platoons.Length==4 && before.VerdunStatus!=null,"Festungsfront "+label);
        else Check(before.Own.Length==37 && before.Platoons.Length==3,"drei Züge "+label);
        session.Select([unit.Id],false);
        Check(session.SwitchSide() && session.Player==initial.Other() &&
            session.Selection.Count==0,"getrennte Auswahl "+label);
        session.Step();
        Check(!session.Ended && session.View.Own.All(p=>p.Duty==null && p.Target==null),
            "kein Computergegner "+label);
        Check(session.SwitchSide() && session.Selection.Count==0,
            "zurück zur eigenen Seite "+label);
        if (map.IsWinter)
        {
            var own=session.View.Own;
            Check(own.Where(p=>p.Duty!=null).Select(p=>p.Duty!.Zone).Distinct().Count()>=2 &&
                own.Where(p=>p.Carrier).All(p=>p.Duty==null && p.Target==null),"freie Trupps verteilen "+label);
            int id=own.FirstOrDefault(p=>p.Carrier)?.Id ?? unit.Id;
            var target=map.Zones[2].Cell;
            Check(match.Command(initial,[id],target)==null,"Direktbefehl "+label);
            for (int i=0;i<2*Battle.TicksPerSecond;i++) session.Step();
            Check(session.View.Own.Single(p=>p.Id==id) is { Duty:null } ordered && ordered.Target==target,
                "Vorrang vor Stufe 4 "+label);
        }
        Check(session.SwitchSide(),"Gegenseite zum Neustart "+label);
        match.Paused=true;
        Check(!session.SwitchSide(),"F3 während Pause "+label);
        session.Restart();
        Check(session.Player==initial && session.Match!=match && session.Match.Tick==0 && session.Match.Map==map &&
            session.Match.Campaign==null && session.Selection.Count==0 &&
            session.View.Own.Select(Deployment).SequenceEqual(before.Own.Select(Deployment)) && session.SwitchSide(),"Neustart "+label);
    }

    private static void Exit(int setup)
    {
        var match=Practice.Create(Uschok.Map,Seed,setup);
        var mission=CampaignMission.Winter[setup];
        var weather=new WinterWeather(Seed,mission.Id);
        foreach (var side in Enum.GetValues<Side>()) match.SetAutonomy(side,Autonomy.Manual);
        // Keep the road clear for a real crossing in an otherwise normal game.
        var guards=match.Observe(Side.Gold).Own.Where(p=>p.Kind==Kind.Infantry).Select(p=>p.Id);
        Check(match.Command(Side.Gold,guards,new(38,2))==null,"Straße räumen");
        var ids=match.Observe(Side.Blue).Own.Where(p=>p.Carrier || p.Exhausted).Select(p=>p.Id).Take(2).ToArray();
        Check(ids.Length==2,"markierte Trupps");
        if (mission.Id==Chapter.Supply)
            foreach (int i in new[]{0,1})
            {
                match.Order(Side.Blue,ids,OrderKind.Capture,i);
                bool Passed()=>match.Observe(Side.Blue).Own.Count(p=>ids.Contains(p.Id) && match.Map.Zones[i].Contains(p.Cell))==2;
                while (!Passed() && match.Tick<120*Battle.TicksPerSecond && !match.Finished) match.Advance();
                Check(Passed(),"Kolonne durch A und B führen");
            }
        var exit=mission.Exit!;
        var destinations=exit.Sites().Take(2).ToArray();
        Check(match.Command(Side.Blue,[ids[0]],destinations[0])==null &&
            match.Command(Side.Blue,[ids[1]],destinations[1])==null,"Marsch zum Ausgang");
        for (int tick=match.Tick+1;tick<=301*Battle.TicksPerSecond;tick++)
        {
            match.Advance();
            if (tick%Battle.TicksPerSecond!=0) continue;
            var view=match.Observe(Side.Blue);
            Check(match.Tick==tick && !match.Finished && view.Outcome=="" && view.Score==0 && view.RivalScore==0,
                "keine Frist oder Wertung");
            Check(view.Whiteout==weather.Storm(tick),"Wetter der Aufstellung");
        }
        Check(match.Observe(Side.Blue).Own.Count(p=>ids.Contains(p.Id) && exit.Contains(p.Cell))==2,
            "beide Trupps bleiben am Ausgang "+mission.ExitName+" · "+
            string.Join(", ",match.Observe(Side.Blue).Own.Where(p=>ids.Contains(p.Id)).Select(p=>p.Cell)));
    }
}
