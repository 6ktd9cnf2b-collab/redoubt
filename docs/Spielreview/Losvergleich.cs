namespace Redoubt;

// Nur in einer eigenen Kopie von Core kompilieren. Die feste Auswahl
// ersetzt ein Los vor dem ersten Schritt. Beide Planer behalten ihre Sicht.
public sealed partial class Battle
{
    private static string CompareDraws(bool trenches,int seed,string pair)
    {
        var map=trenches ? Somme.TrenchMaps[1] : Somme.Beaumont;
        var rules=trenches ? new MatchOptions(Sectors:true,Weather:Intensity.Low) : default;
        var game=new Battle(map,seed).Configure(rules);
        var level=trenches ? Difficulty.Leicht : Difficulty.Normal;
        int roll=game.OpeningRoll(Side.Blue);
        if (pair[0] is '0' or '1')
        {
            var plan=OpeningPlan.Choose(map,Side.Blue,level,rules,roll:pair[0]=='0' ? 0 : 99)!;
            game.openings[(int)Side.Blue]=new(plan);
        }

        void Plan(Side side,char code)
        {
            if (code=='c') BattlePlanner.PlayClassic(game,side,level);
            else BattlePlanner.Play(game,side,code switch
            {
                's'=>Difficulty.Schwer,'n'=>Difficulty.Normal,'l'=>Difficulty.Leicht,_=>level
            });
        }
        while (!game.Finished && game.Tick<14400)
        {
            Plan(Side.Blue,pair[0]);
            Plan(Side.Gold,pair[1]);
            game.Advance();
        }
        if (!game.Finished) throw new InvalidOperationException($"Offene Partie · {seed} · {pair}");
        return $"{seed},{pair},{roll},{game.Observe(Side.Blue).Outcome},{game.Tick}";
    }

    private static void Main(string[] args)
    {
        if (args is not ["beaumont" or "pozieres",_,_] || !int.TryParse(args[1],out int start) ||
            start<20000 || start%20 is not (16 or 18) || !int.TryParse(args[2],out int count) ||
            count is <1 or >1000 || start>int.MaxValue-count*10)
            throw new ArgumentException("beaumont|pozieres <Start mit Rest 16 oder 18 modulo 20> <Anzahl 1–1000>");
        bool trenches=args[0]=="pozieres";
        string[] pairs=trenches ? ["0l","1l","ll","ln","nl","cl","lc"] :
            ["0n","1n","nn","nl","ln","sn","ns","cn","nc"];
        var games=from pair in pairs
                  from i in Enumerable.Range(0,count)
                  select (seed:start+20*(i/2)+i%2,pair);
        Console.WriteLine("Start,Paarung,Los_Blau,Ergebnis_Blau,Endschritt");
        foreach (var row in games.AsParallel().AsOrdered().WithDegreeOfParallelism(5)
            .Select(g=>CompareDraws(trenches,g.seed,g.pair))) Console.WriteLine(row);
    }
}
