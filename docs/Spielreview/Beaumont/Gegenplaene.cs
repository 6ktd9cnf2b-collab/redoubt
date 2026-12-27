namespace Redoubt;

// Nur zusammen mit einer separaten Kopie des Spielkerns kompilieren.
// Pro Startwert die vier Kombinationen der beiden normalen Eröffnungen prüfen.
public sealed partial class Battle
{
    private static string CompareOpenings(int seed,int blueRoll,int goldRoll)
    {
        var rules=new MatchOptions(Sectors:true,Weather:Intensity.Low);
        var game=new Battle(Somme.Beaumont,seed).Configure(rules);
        OpeningPlan Choose(Side side,int roll) =>
            OpeningPlan.Choose(game.Map,side,Difficulty.Normal,rules,roll:roll)
            ?? throw new InvalidOperationException("Eröffnung fehlt");
        string Name(Side side,OpeningPlan plan)
        {
            string place=plan.Focus==game.Map.Base(side) ? "H" :
                plan.Focus==game.Map.Zones[0].Cell ? "A" :
                plan.Focus==game.Map.Zones[1].Cell ? "B" : throw new InvalidOperationException("Anderer Bauort");
            return $"1{place}_{plan.Infantry}"+(plan.Snipers>0 ? $"s{plan.Snipers}" : "")+
                (plan.Flames>0 ? $"f{plan.Flames}" : "");
        }
        string Draw(Side side) => Name(side,Choose(side,game.OpeningRoll(side)));

        var blue=Choose(Side.Blue,blueRoll);
        var gold=Choose(Side.Gold,goldRoll);
        game.openings[(int)Side.Blue]=new(blue);
        game.openings[(int)Side.Gold]=new(gold);
        while (!game.Finished && game.Tick<14400)
        {
            BattlePlanner.Play(game,Side.Blue,Difficulty.Normal);
            BattlePlanner.Play(game,Side.Gold,Difficulty.Normal);
            game.Advance();
        }
        if (!game.Finished) throw new InvalidOperationException($"Offene Partie {seed}");
        return $"{seed},{Draw(Side.Blue)},{Draw(Side.Gold)},{Name(Side.Blue,blue)},{Name(Side.Gold,gold)},"+
            $"{game.Observe(Side.Blue).Outcome},{game.Tick}";
    }

    private static void Main(string[] args)
    {
        int start=args.Length==0 ? 2400018 : int.Parse(args[0]);
        bool separate=args.Length==2 && args[1]=="--getrennt";
        if (start%20!=18 || args.Length>1 && !separate)
            throw new ArgumentException("Start mit Rest 18 und optional --getrennt");
        Console.WriteLine("Start,Los_Blau,Los_Gold,Blau,Gold,Ergebnis_Blau,Endschritt");
        var pairs=from i in Enumerable.Range(0,300)
                  from blue in new[]{0,99}
                  from gold in new[]{99,0}
                  let block=(blue==0 ? 0 : 2)+(gold==0 ? 0 : 1)
                  select (seed:start+(separate ? block*10000 : 0)+20*(i/2)+i%2,blue,gold);
        foreach (var row in pairs.AsParallel().AsOrdered().WithDegreeOfParallelism(8)
            .Select(p=>CompareOpenings(p.seed,p.blue,p.gold))) Console.WriteLine(row);
    }
}
