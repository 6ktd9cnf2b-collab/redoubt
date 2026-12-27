namespace Redoubt;

// Separate Kopie des Spielkerns wie bei Gegenplaene.cs.
// Blau auf Schwer, Gold auf Normal. Nur die beiden Planmerkmale ändern.
public sealed partial class Battle
{
    private static string Trial(int seed,bool rush,int choice)
    {
        var rules=new MatchOptions(Sectors:true,Weather:Intensity.Low);
        var game=new Battle(Somme.Beaumont,seed).Configure(rules);
        var blue=OpeningPlan.Choose(game.Map,Side.Blue,Difficulty.Schwer,rules,roll:game.OpeningRoll(Side.Blue))!;
        var gold=OpeningPlan.Choose(game.Map,Side.Gold,Difficulty.Normal,rules,roll:choice==0 ? 0 : 99)!;
        if (!blue.ImmediateAttack || gold.Priority.WhenBThreatened!=(choice!=0))
            throw new InvalidOperationException("Andere Eröffnungen");
        game.openings[(int)Side.Blue]=new(blue with { ImmediateAttack=rush });
        game.openings[(int)Side.Gold]=new(choice==2 ? gold with { Priority=default } : gold);
        while (!game.Finished && game.Tick<14400)
        {
            BattlePlanner.Play(game,Side.Blue,Difficulty.Schwer);
            BattlePlanner.Play(game,Side.Gold,Difficulty.Normal);
            game.Advance();
        }
        if (!game.Finished) throw new InvalidOperationException($"Offene Partie {seed}");
        return $"{seed},{game.OpeningRoll(Side.Gold)},{rush},{choice},{game.Observe(Side.Blue).Outcome},{game.Tick}";
    }

    private static void Main()
    {
        Console.WriteLine("Start,Los_Gold,Vorstoss_Blau,Variante_Gold,Ergebnis_Blau,Endschritt");
        var games=from i in Enumerable.Range(0,300)
                  from rush in new[]{true,false}
                  from choice in Enumerable.Range(0,3)
                  select (seed:3000018+20*(i/2)+i%2,rush,choice);
        foreach (var row in games.AsParallel().AsOrdered().WithDegreeOfParallelism(8)
            .Select(g=>Trial(g.seed,g.rush,g.choice))) Console.WriteLine(row);
    }
}
