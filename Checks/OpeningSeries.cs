using Redoubt;

internal static class OpeningSeries
{
    public static void Run(string[] args)
    {
        bool balance=args[0]=="--balance";
        if (args is not ([_,_,_] or [_,_,_,"--alle-varianten"] or ["--eroeffnungen",_,_,"--varianten"]) ||
            !int.TryParse(args[1],out int first) || first<20000 || first%20 is not (16 or 18) ||
            !int.TryParse(args[2],out int count) || count<1 ||
            first+20L*((count-1)/2)+(count-1)%2>int.MaxValue)
            throw new ArgumentException($"{args[0]} <erster Startwert mit Rest 16 oder 18 modulo 20> <Anzahl> "+
                (balance ? "[--alle-varianten]" : "[--varianten | --alle-varianten]"));

        // Keep both comparisons on the same maps, seeds and rules.
        bool rotate=args[^1]=="--varianten";
        int variants=args[^1]=="--alle-varianten" ? 4 : 1;
        var profiles=Enum.GetValues<Difficulty>();
        var cases=from map in Enumerable.Range(0,Somme.Maps.Count)
                  from trenches in new[]{false,true}
                  from profile in profiles
                  select (map,trenches,profile);
        int Seed(int i) => first+20*(i/2)+i%2;
        if (balance)
        {
            var matches=from c in cases
                        from gold in profiles
                        where Math.Abs((int)c.profile-(int)gold)<=1
                        from i in Enumerable.Range(0,count)
                        from variant in Enumerable.Range(0,variants)
                        select (c.map,c.trenches,blue:c.profile,gold,seed:Seed(i),variant);
            Console.WriteLine("map,trenches,blue,gold,seed,variant,outcome_blue,tick");
            var scores=matches.AsParallel().AsOrdered().WithDegreeOfParallelism(8)
                .Select(g=>Balance(g.map,g.trenches,g.blue,g.gold,g.seed,g.variant));
            foreach (var row in scores) Console.WriteLine(row);
            return;
        }

        var games=from c in cases
                  from side in Enum.GetValues<Side>()
                  from i in Enumerable.Range(0,count)
                  from variant in Enumerable.Range(rotate ? 1+((int)c.profile+i/2)%3 : 0,variants)
                  select (c.map,c.trenches,side,c.profile,seed:Seed(i),variant);

        Console.WriteLine("map,trenches,side,profile,seed,variant,outcome,tick,zone_delta60,combatants60");
        var rows=games.AsParallel().AsOrdered().WithDegreeOfParallelism(8)
            .Select(g=>Play(g.map,g.trenches,g.side,g.profile,g.seed,g.variant));
        foreach (var row in rows) Console.WriteLine(row);
    }

    private static Battle Start(int map,bool trenches,int seed,int variant)
    {
        var game=new Battle((trenches ? Somme.TrenchMaps : Somme.Maps)[map],seed);
        if (variant!=0)
            game.Configure(new(Sectors:true,Passages:variant==3,Weather:variant==2 ? Intensity.Low : Intensity.Off));
        return game;
    }

    private static string Balance(int map,bool trenches,Difficulty blue,Difficulty gold,int seed,int variant)
    {
        var game=Start(map,trenches,seed,variant);
        while (!game.Finished && game.Tick<14400)
        {
            BattlePlanner.Play(game,Side.Blue,blue);
            BattlePlanner.Play(game,Side.Gold,gold);
            game.Advance();
        }
        string key=$"{map},{trenches},{blue},{gold},{seed},{variant}";
        if (!game.Finished) throw new InvalidOperationException($"Offene Partie nach {game.Tick} Schritten ({key}).");
        return $"{key},{game.Observe(Side.Blue).Outcome},{game.Tick}";
    }

    private static string Play(int map,bool trenches,Side side,Difficulty profile,int seed,int variant)
    {
        var game=Start(map,trenches,seed,variant);
        void Plan(Side actor)
        {
            if (actor==side) BattlePlanner.Play(game,actor,profile);
            else BattlePlanner.PlayClassic(game,actor,profile);
        }

        int delta60=0,units60=0;
        while (!game.Finished && game.Tick<14400)
        {
            Plan(Side.Blue);
            Plan(Side.Gold);
            game.Advance();
            if (game.Tick!=60*Battle.TicksPerSecond) continue;
            var view=game.Observe(side);
            delta60=view.Control.Count(x=>x==side)-view.Control.Count(x=>x==side.Other());
            units60=view.Own.Count(p=>p.Kind.Captures());
        }
        string key=$"{map},{trenches},{side},{profile},{seed},{variant}";
        if (!game.Finished) throw new InvalidOperationException($"Offene Partie nach {game.Tick} Schritten ({key}).");
        return $"{key},{game.Observe(side).Outcome},{game.Tick},{delta60},{units60}";
    }
}
