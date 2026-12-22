namespace Redoubt;

// Same relative deployment and orders on the control and the large test map.
public static class LargeTrial
{
    public static Scenario Terrain()
    {
        var rows=Enumerable.Range(0,90).Select(_=>new string('.',180).ToCharArray()).ToArray();
        for (int y=1;y<89;y++)
        {
            rows[y][30]=rows[y][149]=y%4==0 ? 'L' : '~';
            if (y%12 is >=3 and <=9) rows[y][86]=rows[y][94]='T';
        }
        foreach (var (x,h,t) in new[]{(5,'H','A'),(174,'Q','D')})
        {
            rows[45][x]=h;
            for (int y=41;y<44;y++) rows[y][x]=t;
        }
        var zones=new List<Zone>();
        for (int y=9;y<=81;y+=12)
        {
            Cell[] path=[..Enumerable.Range(y-2,5).Select(r=>new Cell(90,r))];
            foreach (var c in path) rows[c.Y][c.X]=c.Y%2==1 ? 'L' : '~';
            zones.Add(new(new(90,y)) { Section=[..path] });
        }
        return new("Großversuch","1916","Synthetische Messkarte","West","Ost",
            rows.Select(r=>new string(r)).ToArray(),zones.ToArray(),extended:true);
    }

    public static Battle Create(Scenario map,int count)
    {
        if (count is not (8 or 24 or 48)) throw new ArgumentOutOfRangeException(nameof(count));
        var battle=new Battle(map,1916,BattleRules.FreePractice,map.Starts.Where(s=>s.Kind==Kind.HQ));
        Wave(battle,count,0);
        return battle;
    }

    internal static void Wave(Battle battle,int count,int round)
    {
        var map=battle.Map;
        int middle=map.Zones.Count/2;
        var center=map.Zones[middle].Cell;
        foreach (var side in Enum.GetValues<Side>())
        {
            int dx=side==Side.Blue ? -1 : 1;
            var view=battle.Observe(side);
            var busy=view.Own.Concat(battle.Observe(side.Other()).Own).OccupiedCells();
            Cell Place(int offset)
            {
                var origin=center with { X=center.X+dx*offset };
                return (from y in Enumerable.Range(origin.Y-7,15)
                    from x in Enumerable.Range(origin.X-7,15) select new Cell(x,y))
                    .Where(c=>c.Within(origin,7) && view.Board.Open(c) &&
                    !view.Board.Trenches.Contains(c) && !busy.Contains(c)).MinBy(c=>c.Distance(origin));
            }
            if (!view.Own.Any(p=>p.Kind==Kind.Field))
            {
                var cell=Place(14);
                battle.Add(side,Kind.Field,cell,0);
                busy.Add(cell);
            }
            for (int i=view.Own.Count(p=>p.Kind.GroundTroop());i<count;i++)
            {
                var cell=Place(6);
                battle.Add(side,Kind.Infantry,cell,0);
                busy.Add(cell);
            }
            var own=battle.Observe(side).Own;
            int flank=middle+(round%3-1);
            var troops=own.Where(p=>p.Kind.GroundTroop()).Select(p=>p.Id).ToArray();
            battle.Order(side,troops.Take(count/2),OrderKind.Capture,middle);
            battle.Order(side,troops.Skip(count/2),OrderKind.Capture,flank);
            battle.Order(side,own.Where(p=>p.Kind==Kind.Field).Select(p=>p.Id),OrderKind.Barrage,point:center);
        }
    }
}
