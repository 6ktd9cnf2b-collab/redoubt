using System.Collections.Immutable;

namespace Redoubt;

// Paths refer to public objectives and terrain only. The destination is
// the sector being supported, so it need not already belong to the side.
public sealed record Approach(ImmutableArray<int> Via,ImmutableArray<Cell> Trail)
{
    internal static Approach Trace(params int[] via)
    {
        var map=Verdun.Map;
        var from=map.Zones[via[0]].Cell;
        var cells=new List<Cell> { from };
        foreach (int i in via.Skip(1))
        {
            var to=map.Zones[i].Cell;
            cells.AddRange(map.Board.Route(from,to) ?? throw new InvalidOperationException("Nachschubweg fehlt"));
            from=to;
        }
        return new([..via],[..cells]);
    }
}

public sealed record Sector(int Zone,Condition? Damage,int Hits,Approach Route,bool Detour,
    bool Open,bool Alternative,int Delay,int Guard,int Protection,int ClosedUntil,bool Fighting,int Changed,string Message);

public sealed record FrontReport(ImmutableArray<Sector> Sectors,int Focus,int? Arrival,
    int? Dispatch,int? Relief)
{
    public Sector Line => Sectors[Focus];
}

public partial record BattleView
{
    public FrontReport? FrontReport { get; init; }
}

internal sealed class VerdunFront(Side side)
{
    // One common magazine per side, one consignment at a time. Two routes
    // per sector, with their actual walkable trails shared by all sessions.
    private static readonly Approach[][] roads=Build();
    private static Approach[][] Build()
    {
        int[][] paths=[
            [6,2,0],[6,1,0], [6,2,1],[6,0,1], [6,2],[6,3,2], [6,3],[6,2,3],
            [6,2,4],[6,1,4], [6,3,5],[6,2,5], [6],[6],
            [4,1,0],[5,2,0], [4,1],[5,2,1], [4,2],[5,3,2], [5,3],[4,2,3],
            [4],[5,2,4], [5],[4,2,5], [4,2,6],[5,3,6]
        ];
        return paths.Select(Approach.Trace).Chunk(2).ToArray();
    }

    internal Approach Path(int zone,bool alternate) => roads[(int)side*7+zone][alternate ? 1 : 0];
    internal readonly bool[] Alternate=new bool[7];
    internal readonly int[,] ClosedUntil=new int[7,2];
    internal readonly Side?[] Owners=new Side?[7];
    internal int Focus=2,Sent,Switched;
    internal int? Dispatch,Relief;
    internal Cell Home;
    internal FrontReport Report=null!;
    internal readonly VerdunPlan Plan=new();

}

public sealed partial class Battle
{
    private readonly VerdunFront[]? fronts;
    private readonly int[] workHits=new int[7];
    private readonly List<Cell> landed=[];
    private const int Extra=SupplyLine.ExtraSeconds*TicksPerSecond;

    private Condition? DamageAt(int i)
    {
        foreach (var work in Verdun.Forts)
            if (work.Zone==i) return (Condition)Math.Min((int)Condition.Ruin,(int)work.Damage+workHits[i]/4);
        return null;
    }

    // Only the visible trench positions at the gorge are occupied. No
    // teleport, hidden occupant, remote spotting or extra exit queue.
    private int WorkProtection(Side side,Cell at)
    {
        foreach (var work in Verdun.Forts)
        {
            int i=work.Zone;
            if (control[i]==side && Map.Zones[i].Contains(at) && !breaches.Contains(at))
                return fronts![(int)side].Report.Sectors[i].Protection;
        }
        return 0;
    }

    private void RegisterImpact(Cell at)
    {
        landed.Add(at);
        if (Map.Terrain(at)!='p') return;
        foreach (var front in fronts!)
        for (int i=0;i<7;i++)
        for (int k=0;k<2;k++)
            if (front.Path(i,k!=0).Trail.Contains(at))
                front.ClosedUntil[i,k]=Tick+DeliveryTicks;
    }

    // Commit a whole salvo once, after all damage used the previous cover.
    private void ApplyVerdunDamage(ImmutableHashSet<Cell> craters)
    {
        if (landed.Count==0) return;
        var ruins=board.RuinedWorks;
        foreach (var at in landed)
        foreach (var work in Verdun.Forts)
        {
            int i=work.Zone;
            var gate=Map.Zones[i];
            int row=gate.Cell.Y-at.Y-1;
            if (!gate.Contains(at) && (row<0 || row>=work.Widths.Length ||
                Math.Abs(gate.Cell.X-at.X)>work.Widths[row])) continue;
            if (DamageAt(i)==Condition.Ruin) continue;
            workHits[i]++;
            if (DamageAt(i)!=Condition.Ruin) continue;
            var sites=new HashSet<Cell>(ruins);
            for (int y=0;y<work.Widths.Length;y++)
                for (int dx=-work.Widths[y];dx<=work.Widths[y];dx++)
                    sites.Add(new(gate.Cell.X+dx,gate.Cell.Y-y-1));
            ruins=sites;
        }
        if (ruins!=board.RuinedWorks || craters!=shellCraters)
        {
            var map=Map;
            board=board.Reprice(landed,(a,b)=>map.TravelTicks(a,b,craters),ruins);
            foreach (var p in pieces.Values)
                pieces[p.Id]=p with { SightGround=new(map,board) };
        }
        landed.Clear();
    }

    private void UpdateFronts()
    {
        RefreshFront(Side.Blue);
        RefreshFront(Side.Gold);
    }

    private void RefreshFront(Side side)
    {
        var front=fronts![(int)side];
        var previous=front.Report;
        if (front.Relief is int id && !platoons[(int)side].Values.Any(g=>g.Identity==id &&
            g.Order is {Task:Mission.Position} order && front.Home==order.Goal))
            front.Relief=null;
        if (front.Relief!=null && !Entrances(side).Any(i=>Map.Zones[i].Cell==front.Home))
            front.Relief=null;
        var sectors=ImmutableArray.CreateBuilder<Sector>(7);
        for (int i=0;i<7;i++)
        {
            bool Free(bool bypass)
            {
                var route=front.Path(i,bypass);
                if (control[route.Via[0]]!=side || front.ClosedUntil[i,bypass ? 1 : 0]>Tick) return false;
                for (int j=0;j<route.Via.Length-1;j++)
                {
                    int via=route.Via[j];
                    if (control[via]!=side || captures[via].Contested || captures[via].Claimant!=null) return false;
                }
                return true;
            }
            bool alternate=front.Alternate[i];
            var path=front.Path(i,alternate);
            bool open=Free(alternate);
            bool other=Free(!alternate) && !path.Via.SequenceEqual(front.Path(i,!alternate).Via);
            var damage=DamageAt(i);
            int delay=(alternate ? Extra : 0)+path.Via.Count(z=>DamageAt(z)==Condition.Ruin)*Extra;
            int guard=0;
            if (damage!=null)
                foreach (var unit in pieces.Values)
                    if (unit.Side==side && unit.Kind.Captures() && unit.Ready(Tick) && !unit.Underground(Tick) &&
                        Map.Zones[i].Contains(unit.Cell) && !breaches.Contains(unit.Cell)) guard++;
            int protection=!open || control[i]!=side || Map.Zones[i].Section.All(breaches.Contains) ? 0 : damage switch
            {
                Condition.Damaged => 20, Condition.Broken => 15, Condition.Gutted => 10, _ => 0
            };
            bool fighting=captures[i].Claimant!=null || captures[i].Contested;
            var old=previous?.Sectors[i];
            string? change=Tick==0 || old==null ? null :
                front.Owners[i]!=control[i] ? control[i]==side ? "Eingenommen" : "Verloren" :
                old.Damage!=damage ? damage==Condition.Ruin ? "Werk zerstört" : "Werk getroffen" :
                old.Fighting!=fighting ? fighting ? "Angriff" : "Kampf beendet" :
                old.Open!=open ? open ? "Weg frei" : "Weg gesperrt" : null;
            sectors.Add(new(i,damage,workHits[i],path,alternate,open,other,delay,guard,protection,
                front.ClosedUntil[i,alternate ? 1 : 0],fighting,
                change!=null ? Tick : old?.Changed ?? 0,change ?? old?.Message ?? ""));
            front.Owners[i]=control[i];
        }
        var line=sectors[front.Focus];
        int? arrival=line.Open ? Math.Max(front.Sent+DeliveryTicks,front.Switched)+line.Delay : null;
        front.Report=new(sectors.MoveToImmutable(),front.Focus,arrival,front.Dispatch,front.Relief);
    }

    public string? SupportSector(Side side,int zone,bool divert)
    {
        if (fronts==null || zone is <0 or >=7 || Paused || Finished) return "Kein Nachschubauftrag möglich";
        var front=fronts[(int)side];
        var sector=front.Report.Sectors[zone];
        if (divert)
        {
            if (!sector.Alternative) return "Kein freier Alternativweg";
            front.Alternate[zone]=!sector.Detour;
        }
        else if (!sector.Open) return "Weg gesperrt";
        if (zone<4)
        {
            if (front.Focus!=zone || divert) front.Switched=Tick;
            front.Focus=zone;
        }
        else if (!divert) return "Depot nur in den Abschnitten A–D";
        RefreshFront(side);
        return null;
    }
}
