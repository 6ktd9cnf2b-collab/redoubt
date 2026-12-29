namespace Redoubt;

public static class Practice
{
    public static IReadOnlyList<Scenario> Maps { get; } = [..Somme.PracticeMaps,Uschok.Map,Verdun.Map,Nimy.Map];

    private static readonly IReadOnlyList<Scenario>[] trenches =
    [
        [Somme.Beaumont,Somme.TrenchMaps[0]],
        [Somme.Pozieres,Somme.TrenchMaps[1]],
        [Somme.Serre,Somme.SerreSections]
    ];

    public static IReadOnlyList<Scenario> Variants(Scenario map) =>
        trenches.FirstOrDefault(pair=>pair.Contains(map)) ?? [map];

    // At Uschok and Nimy the layout changes the starting forces and visibility.
    public static Battle Create(Scenario map,int seed,int setup=0) =>
        new(map,seed,practice:true,setup);

    // Repeatable rendering and audio check. Leave the normal practice roster alone.
    public static Battle PozieresTrial(MatchOptions options)
    {
        var battle=Create(Somme.TrenchMaps[1],1916).Configure(options);
        battle.Add(Side.Blue,Kind.Field,new(25,27),0);
        battle.Add(Side.Blue,Kind.Nest,new(26,12),0);
        battle.Add(Side.Gold,Kind.Nest,new(39,26),0);
        battle.Add(Side.Blue,Kind.Pioneer,new(39,21),0);
        battle.Add(Side.Blue,Kind.Infantry,new(32,6),0);
        battle.Add(Side.Gold,Kind.Infantry,new(40,16),0);
        battle.Add(Side.Blue,Kind.Sniper,new(30,12),0);
        return battle;
    }

    public static Battle SerreAscent()
    {
        var battle=Create(Somme.SerreSections,1916);
        battle.Add(Side.Blue,Kind.Field,new(31,18),0);
        battle.Add(Side.Gold,Kind.Field,new(51,18),0);
        return battle;
    }

    // Isolated views on the same board as the ascent. Keep these out of
    // Starts so the player, network and lesson deployments never change.
    private static Battle SerreDetail() => new(Somme.SerreSections,1916,BattleRules.FreePractice,
        Somme.SerreSections.Starts.Where(p=>p.Kind==Kind.HQ));

    public static Battle SerreScars()
    {
        var battle=SerreDetail();
        foreach (var side in Enum.GetValues<Side>())
        {
            int x=side==Side.Blue ? 37 : 45;
            battle.Add(side,Kind.Field,new(x,19),0);
            battle.Add(side,Kind.Infantry,new(x,18),0);
        }
        return battle;
    }

    public static Battle SerreAid(Side side)
    {
        var battle=SerreDetail();
        int x=side==Side.Blue ? 31 : 51, back=side==Side.Blue ? -1 : 1;
        battle.Add(side,Kind.Infantry,new(x,15),0,health:84);
        battle.Add(side,Kind.Infantry,new(x+back,14),0);
        battle.Add(side,Kind.Medic,new(x+3*back,15),0);
        if (battle.Enlist(side,battle.Observe(side).Own.Where(p=>p.Kind.GroundTroop()).Select(p=>p.Id)) is string error)
            throw new InvalidOperationException(error);
        return battle;
    }

    public static Battle SerreCrossing(Side side)
    {
        var battle=SerreDetail();
        battle.Add(side,Kind.Infantry,new(35,16),0);
        battle.Add(side,Kind.Sandbags,new(37,17),0);
        return battle;
    }

    public static Battle SerreGuns(Side side)
    {
        var battle=SerreDetail();
        int x=side==Side.Blue ? 32 : 50, forward=side==Side.Blue ? 1 : -1;
        battle.Add(side,Kind.Field,new(x,15),0);
        battle.Add(side,Kind.Nest,new(x+forward,15),0);
        battle.Add(side.Other(),Kind.Infantry,new(x+5*forward,15),0);
        return battle;
    }

    internal static IEnumerable<Deployment> Starts(Scenario map,int setup)
    {
        if (map.IsNimy)
        {
            var chapters=CampaignMission.NimyChapters;
            if (setup<0 || setup>chapters.Count) throw new ArgumentOutOfRangeException(nameof(setup));
            return setup==chapters.Count ? Battle.BridgeStarts() : chapters[setup].NimyStarts();
        }
        if (!map.IsWinter) return map.Starts.Where(p=>p.Kind==Kind.HQ);
        if (setup<0 || setup>=CampaignMission.Winter.Count)
            throw new ArgumentOutOfRangeException(nameof(setup));
        return CampaignMission.Winter[setup].WinterStarts();
    }
}

public sealed partial class Battle
{
    private static readonly Kind[] practicePlatoon =
    [
        Kind.Infantry, Kind.Infantry, Kind.Infantry, Kind.Infantry, Kind.Infantry, Kind.Infantry,
        Kind.Flame, Kind.Flame, Kind.Sniper, Kind.Sniper, Kind.Pioneer, Kind.Medic
    ];

    private void DeployPlatoons()
    {
        const int stagingRadius=5;
        var occupied = pieces.Values.OccupiedCells();
        foreach (var side in Enum.GetValues<Side>())
        {
            var line = Map.Lines[(int)side];
            var home = Map.Headquarters(side);
            int back = Math.Sign(home.Anchor.X-Map.Base(side.Other()).X);
            // Spread three groups along the Somme front, leaving the HQ free for construction.
            for (int i=0;i<3;i++)
            {
                int row = (2*i+1)*board.Height/6;
                var front = line.Front.Count==0 ? new Cell(home.Anchor.X-10*back,row) :
                    line.Front.MinBy(c=>(Math.Abs(c.Y-row),c.Y));
                var centre = new Cell(front.X+3*back,row);
                // An open clearing can still be cut off by trees, as at Serre.
                bool Free(Cell c) => board.Open(c) && !occupied.Contains(c) && !line.BeyondFront(c) &&
                    !board.Trenches.Contains(c) && !home.Within(c,2) && board.Route(c,front)!=null;
                var leader = Nearby(centre,Platoon.Radius).Where(Free)
                    .OrderBy(c=>home.Within(c,stagingRadius)).ThenBy(c=>c.Distance(centre))
                    .First(c=>Nearby(c,4).Count(Free)>=practicePlatoon.Length);
                var sites = Nearby(leader,4).Where(Free).ToList();
                int first = nextId;
                foreach (var kind in practicePlatoon)
                {
                    int Cost(Cell c)
                    {
                        int crowd = pieces.Values.Where(p=>p.Id>=first).Sum(p=>Crowding(kind,c,p.Kind,p.Cell));
                        return 8*crowd + Math.Abs(c.Distance(leader)-3) + (home.Within(c,stagingRadius) ? 5 : 0);
                    }
                    var cell = nextId==first ? leader : sites.MinBy(c=>(Cost(c),Map.Crater(c)));
                    sites.Remove(cell);
                    occupied.Add(cell);
                    Add(side,Map.Allows(side,kind) ? kind : Kind.Infantry,cell,0);
                }
                if (Enlist(side,Enumerable.Range(first,practicePlatoon.Length)) is string error)
                    throw new InvalidOperationException(error);
            }
        }
        UpdateControl();
    }
}
