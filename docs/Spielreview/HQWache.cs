namespace Redoubt;

// Separate Kopie des Spielkerns wie bei Gegenplaene.cs. Für einzelne
// Paarungen die reguläre Auslosung durch einen fest gewählten Plan ersetzen.
public sealed partial class Battle
{
    private static string Trial(int seed,string pair,bool baseline)
    {
        var rules=new MatchOptions(Sectors:true,Weather:Intensity.Low);
        var game=new Battle(Somme.Beaumont,seed).Configure(rules);
        static Difficulty Level(char plan) => plan switch
        {
            's'=>Difficulty.Schwer, 'l'=>Difficulty.Leicht,
            '0' or '1' or 'n' or 'c'=>Difficulty.Normal,
            _=>throw new ArgumentException("Unbekannte Stufe")
        };
        var blue=Level(pair[0]);
        var gold=Level(pair[1]);
        foreach (var side in new[]{Side.Blue,Side.Gold})
        {
            var code=pair[(int)side];
            if (code is '0' or '1' || baseline && side==Side.Gold)
            {
                int roll=code switch { '0'=>0, '1'=>99, _=>game.OpeningRoll(side) };
                var plan=OpeningPlan.Choose(game.Map,side,Level(code),rules,roll:roll)!;
                game.openings[(int)side]=new(baseline ? plan with { GuardGap=false } : plan);
            }
        }
        int hit=-1,watch=-1,here=-1;
        while (!game.Finished && game.Tick<14400)
        {
            if (pair[0]=='c') BattlePlanner.PlayClassic(game,Side.Blue,blue);
            else BattlePlanner.Play(game,Side.Blue,blue);
            BattlePlanner.Play(game,Side.Gold,gold);
            if (pair[0]=='s')
            {
                var view=game.Observe(Side.Gold);
                var hq=view.Own.Single(p=>p.Kind==Kind.HQ);
                if (hit<0 && hq.Health<hq.Stats.Health) hit=game.Tick;
                if (watch<0 && view.Own.Any(p=>p.Duty?.Kind==DutyKind.Defence)) watch=game.Tick;
                if (here<0 && view.Own.Any(p=>p.Duty?.Kind==DutyKind.Defence && p.Ready(view.Tick) &&
                    !p.Underground(view.Tick) && hq.Area.Within(p.Cell,4))) here=game.Tick;
            }
            game.Advance();
        }
        if (!game.Finished) throw new Exception($"Offene Partie {seed}");
        return $"{seed},{pair},{game.Observe(Side.Gold).Outcome},{game.Tick},{hit},{watch},{here}";
    }

    private static void Main(string[] args)
    {
        if (args is not ([_,_,_] or [_,_,_,"--vorher"])) throw new ArgumentException();
        int start=int.Parse(args[0]), count=int.Parse(args[1]);
        var pairs=args[2].Split(',');
        if (start%20 is not (16 or 18) || count is <=0 or >1000 ||
            pairs.Any(p=>p.Length!=2 || p[1]=='c')) throw new ArgumentException();
        var games=from pair in pairs.Select((pair,i)=>(pair,i))
                  from i in Enumerable.Range(0,count)
                  select (seed:start+pair.i*10000+20*(i/2)+i%2,pair.pair);
        Console.WriteLine("Start,Paarung,Gold,Ende,Schaden,Auftrag,Wache");
        foreach (var row in games.AsParallel().AsOrdered().WithDegreeOfParallelism(4)
            .Select(g=>Trial(g.seed,g.pair,args.Contains("--vorher")))) Console.WriteLine(row);
    }
}
