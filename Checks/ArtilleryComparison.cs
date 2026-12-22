using Redoubt;

// Run exactly the same matches on both revisions. Count each squad once,
// including reinforcements, and keep unfinished matches in the report.
internal static class ArtilleryComparison
{
    internal static void Run()
    {
        var cases=from batteries in new[]{false,true}
                  from map in Somme.Maps.Concat(Somme.TrenchMaps)
                  from level in new[]{Intensity.Off,Intensity.Drumfire}
                  from seed in Enumerable.Range(1916,50)
                  select (map,level,seed,batteries);
        Console.WriteLine("Karte;Grabenherrschaft;Batterien;Beschuss;Startwert;Takte;Ergebnis West;Trupps;Ausfälle;Leicht;Feld;Schwer");
        var rows=cases.AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(test=>
        {
            var (map,level,seed,batteries)=test;
            var battle=new Battle(map,seed).Configure(new(Artillery:level));
            var sides=new[]{Side.Blue,Side.Gold};
            if (batteries)
                foreach (var side in sides)
                {
                    var line=map.Lines[(int)side];
                    foreach (var (kind,y) in new[]{(Kind.Light,7),(Kind.Field,16),(Kind.Heavy,25)})
                    {
                        var front=line.Front.MinBy(c=>Math.Abs(c.Y-y));
                        var view=battle.Observe(side);
                        var selected=new HashSet<int>();
                        var position=map.Board.Cells().Where(c=>!line.BeyondFront(c) &&
                            Battle.GunDestinationError(view,selected,c)==null)
                            .OrderBy(c=>c.Distance(line.Behind(front,1))).First();
                        battle.Add(side,kind,position,0);
                    }
                }
            var troops=new HashSet<int>();
            int light=0,field=0,heavy=0,alive=0;
            void Count()
            {
                alive=0;
                foreach (var side in sides)
                foreach (var p in battle.OwnState(side).Own)
                {
                    if (p.Kind.GroundTroop()) { troops.Add(p.Id); alive++; }
                    if (battle.Tick==0 || p.LastAttack!=battle.Tick) continue;
                    if (p.Kind==Kind.Light) light++;
                    if (p.Kind==Kind.Field) field++;
                    if (p.Kind==Kind.Heavy) heavy++;
                }
            }
            Count();
            while (!battle.Finished && battle.Tick<14400)
            {
                BattlePlanner.Play(battle,Side.Blue,Difficulty.Normal);
                BattlePlanner.Play(battle,Side.Gold,Difficulty.Normal);
                battle.Advance();
                Count();
            }
            string outcome=battle.Finished ? battle.Observe(Side.Blue).Outcome : "Offen";
            return $"{map.Name};{map.TrenchVictory};{batteries};{level};{seed};{battle.Tick};{outcome};"+
                $"{troops.Count};{troops.Count-alive};{light};{field};{heavy}";
        });
        foreach (var row in rows) Console.WriteLine(row);
    }
}
