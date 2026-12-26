using Redoubt;

internal static class OpeningSeries
{
    public static void Run(string[] args)
    {
        if (args is not ([_,_,_] or [_,_,_,"--varianten" or "--alle-varianten"]) ||
            !int.TryParse(args[1],out int first) || first<20000 || first%20 is not (16 or 18) ||
            !int.TryParse(args[2],out int count) || count<1 ||
            first+20L*((count-1)/2)+(count-1)%2>int.MaxValue)
            throw new ArgumentException("--eroeffnungen <erster Startwert mit Rest 16 oder 18 modulo 20> <Anzahl> [--varianten | --alle-varianten]");

        // Rotate by pairs as before, or repeat every seed with all four rule sets.
        bool rotate=args[^1]=="--varianten";
        int variants=args[^1]=="--alle-varianten" ? 4 : 1;
        var games=from map in Enumerable.Range(0,Somme.Maps.Count)
                  from trenches in new[]{false,true}
                  from profile in Enum.GetValues<Difficulty>()
                  from side in Enum.GetValues<Side>()
                  from i in Enumerable.Range(0,count)
                  let seed=first+20*(i/2)+i%2
                  from variant in Enumerable.Range(rotate ? 1+((int)profile+i/2)%3 : 0,variants)
                  select (map,trenches,side,profile,seed,variant);

        Console.WriteLine("map,trenches,side,profile,seed,variant,outcome,tick,zone_delta60,combatants60");
        var rows=games.AsParallel().AsOrdered().WithDegreeOfParallelism(8)
            .Select(g=>Play(g.map,g.trenches,g.side,g.profile,g.seed,g.variant));
        foreach (var row in rows) Console.WriteLine(row);
    }

    private static string Play(int map,bool trenches,Side side,Difficulty profile,int seed,int variant)
    {
        var game=new Battle((trenches ? Somme.TrenchMaps : Somme.Maps)[map],seed);
        if (variant!=0)
            game.Configure(new(Sectors:true,Passages:variant==3,Weather:variant==2 ? Intensity.Low : Intensity.Off));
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
